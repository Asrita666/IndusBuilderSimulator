using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace IndusBuilder.VoxelWorld
{
    public struct VoxelOpResult
    {
        public int RawClayHarvested;
        public int ModifiedVoxels;
        public int PlasteredVoxels;
        public int FiredVoxels;
    }
    [ExecuteAlways]
    public class VoxelWorldManager : MonoBehaviour
    {
        [SerializeField] private Vector3Int _gridChunks = new Vector3Int(6, 2, 6);
        [SerializeField] private Material _terrainMaterial;
        private readonly Dictionary<Vector3Int, VoxelChunk> _chunks = new Dictionary<Vector3Int, VoxelChunk>();
        private NativeArray<int> _edgeTable;
        private NativeArray<int> _triTable;
        private Vector3 _worldOrigin;
        private bool _initialized;
        public Material TerrainMaterial
        {
            get => _terrainMaterial;
            set => _terrainMaterial = value;
        }
        public Vector3 WorldOrigin => _worldOrigin;
        public Vector3 WorldSize => new Vector3(
            _gridChunks.x * VoxelChunk.Size * VoxelChunk.VoxelSize,
            _gridChunks.y * VoxelChunk.Size * VoxelChunk.VoxelSize,
            _gridChunks.z * VoxelChunk.Size * VoxelChunk.VoxelSize);
        private void OnEnable()
        {
            InitializeWorld();
        }
        private void OnDisable()
        {
            DisposeWorld();
        }
        private void OnDestroy()
        {
            DisposeWorld();
        }
        public void DisposeWorld()
        {
            foreach (var kv in _chunks)
            {
                if (kv.Value != null)
                {
                    if (Application.isPlaying) Destroy(kv.Value.gameObject);
                    else DestroyImmediate(kv.Value.gameObject);
                }
            }
            _chunks.Clear();
            if (_edgeTable.IsCreated) _edgeTable.Dispose();
            if (_triTable.IsCreated) _triTable.Dispose();
            _initialized = false;
        }
        public void InitializeWorld()
        {
            if (_initialized) return;
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
            _edgeTable = MarchingCubesTables.CreateEdgeTableNative(Allocator.Persistent);
            _triTable = MarchingCubesTables.CreateTriTableNative(Allocator.Persistent);
            float chunkWorld = VoxelChunk.Size * VoxelChunk.VoxelSize;
            _worldOrigin = new Vector3(
                -_gridChunks.x * chunkWorld * 0.5f,
                -_gridChunks.y * chunkWorld * 0.5f,
                -_gridChunks.z * chunkWorld * 0.5f);
            for (int cz = 0; cz < _gridChunks.z; cz++)
            {
                for (int cy = 0; cy < _gridChunks.y; cy++)
                {
                    for (int cx = 0; cx < _gridChunks.x; cx++)
                    {
                        var coord = new Vector3Int(cx, cy, cz);
                        var go = new GameObject($"Chunk_{cx}_{cy}_{cz}");
                        if (!Application.isPlaying) go.hideFlags = HideFlags.DontSave;
                        go.transform.SetParent(transform, false);
                        go.transform.position = _worldOrigin + new Vector3(cx, cy, cz) * chunkWorld;
                        go.layer = gameObject.layer;
                        var chunk = go.AddComponent<VoxelChunk>();
                        chunk.Initialize(coord, _terrainMaterial, _edgeTable, _triTable);
                        PopulateChunk(chunk);
                        chunk.RebuildMesh();
                        _chunks[coord] = chunk;
                    }
                }
            }
            _initialized = true;
        }
        private void PopulateChunk(VoxelChunk chunk)
        {
            float chunkWorld = VoxelChunk.Size * VoxelChunk.VoxelSize;
            Vector3 chunkBase = _worldOrigin + new Vector3(chunk.ChunkCoord.x, chunk.ChunkCoord.y, chunk.ChunkCoord.z) * chunkWorld;
            for (int z = 0; z < VoxelChunk.Stride; z++)
            {
                for (int y = 0; y < VoxelChunk.Stride; y++)
                {
                    for (int x = 0; x < VoxelChunk.Stride; x++)
                    {
                        Vector3 wp = chunkBase + new Vector3(x, y, z) * VoxelChunk.VoxelSize;
                        float surfY = EvaluateValleyHeight(wp.x, wp.z);
                        float density = surfY - wp.y;
                        if (Mathf.Abs(density) < 0.002f) density = density >= 0f ? 0.002f : -0.002f;
                        VoxelMaterialType mat = VoxelMaterialType.Air;
                        if (density > 0f)
                        {
                            float depth = surfY - wp.y;
                            if (wp.y < -3.2f) mat = VoxelMaterialType.Bedrock;
                            else if (depth < 0.36f && Mathf.Abs(wp.z - 8.2f) > 1.3f) mat = VoxelMaterialType.Topsoil;
                            else if (depth < 2.9f) mat = VoxelMaterialType.RawClay;
                            else mat = VoxelMaterialType.Bedrock;
                        }
                        chunk.SetVoxel(x, y, z, Mathf.Clamp(density, -1.5f, 1.5f), mat);
                    }
                }
            }
        }
        public static float EvaluateValleyHeight(float x, float z)
        {
            float terraceBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.0f, 5.2f, z));
            float baseH = terraceBlend * 1.85f;
            float micro = Mathf.Sin(x * 0.28f) * Mathf.Cos(z * 0.24f) * 0.14f;
            float creekDist = Mathf.Abs(z - 8.2f + Mathf.Sin(x * 0.25f) * 0.7f);
            float creekCut = creekDist < 1.35f ? -0.55f * (1f - creekDist / 1.35f) : 0f;
            return baseH + micro * (1f - 0.5f * (1f - terraceBlend)) + creekCut;
        }
        public float SampleDensity(Vector3 worldPos)
        {
            if (!_initialized) return -1f;
            if (!TryWorldToVoxel(worldPos, out var coord, out var lx, out var ly, out var lz)) return -1f;
            if (!_chunks.TryGetValue(coord, out var chunk)) return -1f;
            return chunk.GetDensity(lx, ly, lz);
        }
        public VoxelMaterialType GetMaterialAt(Vector3 worldPos)
        {
            if (!_initialized) return VoxelMaterialType.Air;
            if (!TryWorldToVoxel(worldPos, out var coord, out var lx, out var ly, out var lz)) return VoxelMaterialType.Air;
            if (!_chunks.TryGetValue(coord, out var chunk)) return VoxelMaterialType.Air;
            return chunk.GetMaterial(lx, ly, lz);
        }
        public float SampleSurfaceY(float x, float z)
        {
            float maxH = _worldOrigin.y + _gridChunks.y * VoxelChunk.Size * VoxelChunk.VoxelSize - 0.25f;
            float minH = _worldOrigin.y + 0.25f;
            for (float y = maxH; y >= minH; y -= VoxelChunk.VoxelSize * 0.5f)
            {
                if (SampleDensity(new Vector3(x, y, z)) > 0f) return y;
            }
            return EvaluateValleyHeight(x, z);
        }
        private bool TryWorldToVoxel(Vector3 worldPos, out Vector3Int coord, out int lx, out int ly, out int lz)
        {
            Vector3 rel = worldPos - _worldOrigin;
            int gx = Mathf.RoundToInt(rel.x / VoxelChunk.VoxelSize);
            int gy = Mathf.RoundToInt(rel.y / VoxelChunk.VoxelSize);
            int gz = Mathf.RoundToInt(rel.z / VoxelChunk.VoxelSize);
            int maxX = _gridChunks.x * VoxelChunk.Size;
            int maxY = _gridChunks.y * VoxelChunk.Size;
            int maxZ = _gridChunks.z * VoxelChunk.Size;
            if (gx < 0 || gy < 0 || gz < 0 || gx > maxX || gy > maxY || gz > maxZ)
            {
                coord = default; lx = ly = lz = 0;
                return false;
            }
            int cx = Mathf.Min(gx / VoxelChunk.Size, _gridChunks.x - 1);
            int cy = Mathf.Min(gy / VoxelChunk.Size, _gridChunks.y - 1);
            int cz = Mathf.Min(gz / VoxelChunk.Size, _gridChunks.z - 1);
            coord = new Vector3Int(cx, cy, cz);
            lx = gx - cx * VoxelChunk.Size;
            ly = gy - cy * VoxelChunk.Size;
            lz = gz - cz * VoxelChunk.Size;
            return true;
        }
        public VoxelOpResult ApplyOp(VoxelOp op)
        {
            var result = new VoxelOpResult();
            if (!_initialized) InitializeWorld();
            float r = Mathf.Max(op.Radius, 0.2f);
            float chunkWorld = VoxelChunk.Size * VoxelChunk.VoxelSize;
            var touched = new HashSet<VoxelChunk>();
            Vector3 minB = op.Position - Vector3.one * (r + VoxelChunk.VoxelSize);
            Vector3 maxB = op.Position + Vector3.one * (r + VoxelChunk.VoxelSize);
            foreach (var kv in _chunks)
            {
                var chunk = kv.Value;
                Vector3 cMin = chunk.transform.position;
                Vector3 cMax = cMin + Vector3.one * chunkWorld;
                if (cMax.x < minB.x || cMin.x > maxB.x || cMax.y < minB.y || cMin.y > maxB.y || cMax.z < minB.z || cMin.z > maxB.z) continue;
                bool chunkChanged = false;
                for (int z = 0; z < VoxelChunk.Stride; z++)
                {
                    for (int y = 0; y < VoxelChunk.Stride; y++)
                    {
                        for (int x = 0; x < VoxelChunk.Stride; x++)
                        {
                            Vector3 wp = cMin + new Vector3(x, y, z) * VoxelChunk.VoxelSize;
                            float dist = Vector3.Distance(wp, op.Position);
                            if (dist > r) continue;
                            if (wp.y < _worldOrigin.y + 0.5f && op.Mode == VoxelOpMode.Dig) continue;
                            float falloff = 1f - dist / r;
                            float curD = chunk.GetDensity(x, y, z);
                            VoxelMaterialType curMat = chunk.GetMaterial(x, y, z);
                            bool isOwnedCell = x < VoxelChunk.Size && y < VoxelChunk.Size && z < VoxelChunk.Size;
                            if (op.Mode == VoxelOpMode.Dig)
                            {
                                if (curMat == VoxelMaterialType.Bedrock) continue;
                                float nextD = Mathf.Clamp(curD - op.Strength * falloff, -1.5f, 1.5f);
                                if (Mathf.Abs(nextD) < 0.002f) nextD = -0.002f;
                                VoxelMaterialType nextMat = nextD <= 0f ? VoxelMaterialType.Air : curMat;
                                if (isOwnedCell && curD > 0f && nextD <= 0f && curMat == VoxelMaterialType.RawClay) result.RawClayHarvested++;
                                if (!Mathf.Approximately(nextD, curD) || nextMat != curMat)
                                {
                                    chunk.SetVoxel(x, y, z, nextD, nextMat);
                                    chunkChanged = true;
                                    if (isOwnedCell) result.ModifiedVoxels++;
                                }
                            }
                            else if (op.Mode == VoxelOpMode.AddClay)
                            {
                                float nextD = Mathf.Clamp(curD + op.Strength * falloff, -1.5f, 1.5f);
                                if (Mathf.Abs(nextD) < 0.002f) nextD = 0.002f;
                                VoxelMaterialType nextMat = nextD > 0f ? (op.Material == VoxelMaterialType.Air ? VoxelMaterialType.RawClay : op.Material) : curMat;
                                if (!Mathf.Approximately(nextD, curD) || nextMat != curMat)
                                {
                                    chunk.SetVoxel(x, y, z, nextD, nextMat);
                                    chunkChanged = true;
                                    if (isOwnedCell) result.ModifiedVoxels++;
                                }
                            }
                            else if (op.Mode == VoxelOpMode.Plaster)
                            {
                                if (curD > -0.25f && curMat != VoxelMaterialType.Bedrock && curMat != VoxelMaterialType.FiredClay)
                                {
                                    if (curMat != VoxelMaterialType.PlasteredClay)
                                    {
                                        float nextD = curD > 0f ? Mathf.Lerp(curD, Mathf.Clamp(curD, 0.05f, 0.6f), 0.35f) : curD;
                                        chunk.SetVoxel(x, y, z, nextD, curD > 0f ? VoxelMaterialType.PlasteredClay : curMat);
                                        chunkChanged = true;
                                        if (isOwnedCell && curD > 0f) result.PlasteredVoxels++;
                                    }
                                }
                            }
                            else if (op.Mode == VoxelOpMode.Fire)
                            {
                                if (curD > 0f && (curMat == VoxelMaterialType.PlasteredClay || curMat == VoxelMaterialType.RawClay))
                                {
                                    chunk.SetVoxel(x, y, z, curD, VoxelMaterialType.FiredClay);
                                    chunkChanged = true;
                                    if (isOwnedCell) result.FiredVoxels++;
                                }
                            }
                        }
                    }
                }
                if (chunkChanged) touched.Add(chunk);
            }
            foreach (var c in touched) c.RebuildMesh();
            return result;
        }
        public int GetTotalVertexCount()
        {
            int sum = 0;
            foreach (var kv in _chunks) sum += kv.Value.VertexCount;
            return sum;
        }
    }
}
