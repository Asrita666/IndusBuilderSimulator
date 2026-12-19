using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace IndusBuilder.VoxelWorld
{
    public enum DigPermission
    {
        Allowed = 0,
        HardBedrock = 1,
        OutOfBounds = 2
    }
    public struct VoxelOpResult
    {
        public int DirtHarvested;
        public int RawClayHarvested;
        public int SandHarvested;
        public int ModifiedVoxels;
        public int PlasteredVoxels;
        public int FiredVoxels;
    }
    [ExecuteAlways]
    public class VoxelWorldManager : MonoBehaviour
    {
        private sealed class SavedChunkData
        {
            public float[] Densities;
            public byte[] Materials;
            public SavedChunkData(float[] densities, byte[] materials)
            {
                Densities = densities;
                Materials = materials;
            }
        }
        [SerializeField] private int _streamRadiusChunks = 4;
        [SerializeField] private int _verticalChunksPerColumn = 3;
        [SerializeField] private Material _terrainMaterial;
        [SerializeField] private Transform _streamAnchor;
        private readonly Dictionary<Vector3Int, VoxelChunk> _chunks = new Dictionary<Vector3Int, VoxelChunk>();
        private readonly Dictionary<Vector3Int, SavedChunkData> _savedChunks = new Dictionary<Vector3Int, SavedChunkData>();
        private readonly List<Vector3Int> _toRemove = new List<Vector3Int>();
        private readonly List<Vector3Int> _neededCoords = new List<Vector3Int>();
        private NativeArray<int> _edgeTable;
        private NativeArray<int> _triTable;
        private Vector3Int _currentAnchorChunk = new Vector3Int(int.MinValue, 0, int.MinValue);
        private bool _initialized;
        public event Action<Vector3, float> OnTerrainModified;
        public Material TerrainMaterial
        {
            get => _terrainMaterial;
            set => _terrainMaterial = value;
        }
        public int StreamRadiusChunks => _streamRadiusChunks;
        public void SetStreamAnchor(Transform anchor)
        {
            _streamAnchor = anchor;
        }
        public void SetGridChunks(Vector3Int gridChunks)
        {
            _streamRadiusChunks = Mathf.Clamp(Mathf.Max(gridChunks.x, gridChunks.z) / 2, 3, 6);
        }
        public void SetTreeRootPositions(List<Vector3> roots)
        {
        }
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
            _savedChunks.Clear();
            if (_edgeTable.IsCreated) _edgeTable.Dispose();
            if (_triTable.IsCreated) _triTable.Dispose();
            _currentAnchorChunk = new Vector3Int(int.MinValue, 0, int.MinValue);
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
            _initialized = true;
            Vector3 anchorPos = _streamAnchor != null ? _streamAnchor.position : Vector3.zero;
            ForceLoadAround(anchorPos);
        }
        private void Update()
        {
            if (!_initialized) return;
            if (!Application.isPlaying) return;
            if (_streamAnchor == null && Camera.main != null) _streamAnchor = Camera.main.transform;
            Vector3 anchorPos = _streamAnchor != null ? _streamAnchor.position : Vector3.zero;
            UpdateStreaming(anchorPos, 6);
        }
        public void ForceLoadAround(Vector3 anchorPos)
        {
            if (!_initialized) InitializeWorld();
            UpdateStreaming(anchorPos, 1024);
        }
        public void UpdateStreaming(Vector3 anchorPos, int maxNewChunksPerFrame)
        {
            float chunkWorld = VoxelChunk.Size * VoxelChunk.VoxelSize;
            int acx = Mathf.FloorToInt(anchorPos.x / chunkWorld);
            int acz = Mathf.FloorToInt(anchorPos.z / chunkWorld);
            if (acx != _currentAnchorChunk.x || acz != _currentAnchorChunk.z)
            {
                _currentAnchorChunk = new Vector3Int(acx, 0, acz);
                UnloadDistantChunks(acx, acz, _streamRadiusChunks + 1);
            }
            _neededCoords.Clear();
            int created = 0;
            for (int dz = -_streamRadiusChunks; dz <= _streamRadiusChunks; dz++)
            {
                for (int dx = -_streamRadiusChunks; dx <= _streamRadiusChunks; dx++)
                {
                    int cx = acx + dx;
                    int cz = acz + dz;
                    float colCenterX = (cx + 0.5f) * chunkWorld;
                    float colCenterZ = (cz + 0.5f) * chunkWorld;
                    float minH = EstimateColumnMinHeight(colCenterX, colCenterZ, chunkWorld);
                    int baseCy = Mathf.FloorToInt((minH - 4.2f) / chunkWorld);
                    for (int dy = 0; dy < _verticalChunksPerColumn; dy++)
                    {
                        var coord = new Vector3Int(cx, baseCy + dy, cz);
                        if (_chunks.ContainsKey(coord)) continue;
                        if (created < maxNewChunksPerFrame)
                        {
                            CreateChunk(coord);
                            created++;
                        }
                    }
                }
            }
            UpdateGlobalClipRect(acx, acz, chunkWorld);
        }
        private void UpdateGlobalClipRect(int acx, int acz, float chunkWorld)
        {
            int fullRadius = _streamRadiusChunks;
            for (int r = _streamRadiusChunks; r >= 1; r--)
            {
                bool allPresent = true;
                for (int dz = -r; dz <= r && allPresent; dz++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int cx = acx + dx;
                        int cz = acz + dz;
                        float colCenterX = (cx + 0.5f) * chunkWorld;
                        float colCenterZ = (cz + 0.5f) * chunkWorld;
                        float minH = EstimateColumnMinHeight(colCenterX, colCenterZ, chunkWorld);
                        int baseCy = Mathf.FloorToInt((minH - 4.2f) / chunkWorld);
                        if (!_chunks.ContainsKey(new Vector3Int(cx, baseCy, cz)) || !_chunks.ContainsKey(new Vector3Int(cx, baseCy + 1, cz)))
                        {
                            allPresent = false;
                            break;
                        }
                    }
                }
                if (allPresent)
                {
                    fullRadius = r;
                    break;
                }
                fullRadius = r - 1;
            }
            if (fullRadius <= 0)
            {
                Shader.SetGlobalVector("_VoxelClipRect", new Vector4(0f, 0f, 0f, 0f));
                return;
            }
            float minX = (acx - fullRadius) * chunkWorld + 0.35f;
            float maxX = (acx + fullRadius + 1) * chunkWorld - 0.35f;
            float minZ = (acz - fullRadius) * chunkWorld + 0.35f;
            float maxZ = (acz + fullRadius + 1) * chunkWorld - 0.35f;
            Shader.SetGlobalVector("_VoxelClipRect", new Vector4(minX, minZ, maxX, maxZ));
        }
        private void UnloadDistantChunks(int acx, int acz, int keepRadius)
        {
            _toRemove.Clear();
            foreach (var kv in _chunks)
            {
                var c = kv.Key;
                if (Mathf.Abs(c.x - acx) > keepRadius || Mathf.Abs(c.z - acz) > keepRadius)
                {
                    _toRemove.Add(c);
                }
            }
            for (int i = 0; i < _toRemove.Count; i++)
            {
                var coord = _toRemove[i];
                var chunk = _chunks[coord];
                if (chunk != null)
                {
                    if (chunk.IsDirtyModified)
                    {
                        chunk.CopyData(out float[] d, out byte[] m);
                        _savedChunks[coord] = new SavedChunkData(d, m);
                    }
                    if (Application.isPlaying) Destroy(chunk.gameObject);
                    else DestroyImmediate(chunk.gameObject);
                }
                _chunks.Remove(coord);
            }
        }
        private void CreateChunk(Vector3Int coord)
        {
            float chunkWorld = VoxelChunk.Size * VoxelChunk.VoxelSize;
            var go = new GameObject($"Chunk_{coord.x}_{coord.y}_{coord.z}");
            if (!Application.isPlaying) go.hideFlags = HideFlags.DontSave;
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(coord.x, coord.y, coord.z) * chunkWorld;
            go.layer = gameObject.layer;
            var chunk = go.AddComponent<VoxelChunk>();
            chunk.Initialize(coord, _terrainMaterial, _edgeTable, _triTable);
            if (_savedChunks.TryGetValue(coord, out var saved))
            {
                chunk.LoadData(saved.Densities, saved.Materials);
            }
            else
            {
                PopulateChunk(chunk);
            }
            chunk.RebuildMesh();
            _chunks[coord] = chunk;
        }
        private static float EstimateColumnMinHeight(float cx, float cz, float chunkWorld)
        {
            float h = chunkWorld * 0.5f;
            float m = EvaluateTerrainHeight(cx, cz);
            m = Mathf.Min(m, EvaluateTerrainHeight(cx - h, cz - h));
            m = Mathf.Min(m, EvaluateTerrainHeight(cx + h, cz - h));
            m = Mathf.Min(m, EvaluateTerrainHeight(cx - h, cz + h));
            m = Mathf.Min(m, EvaluateTerrainHeight(cx + h, cz + h));
            return m;
        }
        private void PopulateChunk(VoxelChunk chunk)
        {
            float chunkWorld = VoxelChunk.Size * VoxelChunk.VoxelSize;
            Vector3 chunkBase = new Vector3(chunk.ChunkCoord.x, chunk.ChunkCoord.y, chunk.ChunkCoord.z) * chunkWorld;
            for (int z = 0; z < VoxelChunk.Stride; z++)
            {
                for (int y = 0; y < VoxelChunk.Stride; y++)
                {
                    for (int x = 0; x < VoxelChunk.Stride; x++)
                    {
                        Vector3 wp = chunkBase + new Vector3(x, y, z) * VoxelChunk.VoxelSize;
                        float surfY = EvaluateTerrainHeight(wp.x, wp.z);
                        float density = surfY - wp.y;
                        if (Mathf.Abs(density) < 0.002f) density = density >= 0f ? 0.002f : -0.002f;
                        VoxelMaterialType mat = VoxelMaterialType.Air;
                        if (density > 0f)
                        {
                            float depth = surfY - wp.y;
                            if (depth >= 4.4f)
                            {
                                mat = VoxelMaterialType.Bedrock;
                            }
                            else if (IsRockyRidgeZone(wp.x, wp.z) && depth < 1.8f)
                            {
                                mat = VoxelMaterialType.Bedrock;
                            }
                            else if (IsSandyZone(wp.x, wp.z) && depth < 1.15f)
                            {
                                mat = VoxelMaterialType.Sand;
                            }
                            else if (IsClayQuarryZone(wp.x, wp.z) && depth < 2.8f)
                            {
                                mat = VoxelMaterialType.RawClay;
                            }
                            else if (depth < 0.30f)
                            {
                                mat = VoxelMaterialType.Topsoil;
                            }
                            else
                            {
                                mat = VoxelMaterialType.RawClay;
                            }
                        }
                        chunk.SetVoxel(x, y, z, Mathf.Clamp(density, -1.5f, 1.5f), mat);
                    }
                }
            }
        }
        public static float EvaluateCreekCenterZ(float x)
        {
            return 12.0f - Mathf.Sin(x * 0.14f) * 2.1f;
        }
        public static bool IsSandyZone(float x, float z)
        {
            float creekDist = Mathf.Abs(z - EvaluateCreekCenterZ(x));
            if (creekDist < 3.4f) return true;
            float n = Mathf.PerlinNoise(x * 0.065f + 13.7f, z * 0.065f + 5.3f);
            return n > 0.72f && !IsClayQuarryZone(x, z);
        }
        public static bool IsClayQuarryZone(float x, float z)
        {
            float dx = (x - 16.5f) / 7.5f;
            float dz = (z + 2.0f) / 6.5f;
            return dx * dx + dz * dz < 1.0f;
        }
        public static bool IsRockyRidgeZone(float x, float z)
        {
            if (z > 25.0f && Mathf.PerlinNoise(x * 0.08f + 3.2f, z * 0.08f + 1.9f) > 0.42f) return true;
            float d = Vector2.Distance(new Vector2(x, z), new Vector2(-18.0f, 18.0f));
            return d < 5.5f;
        }
        public static float EvaluateTerrainHeight(float x, float z)
        {
            float terraceBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.5f, 7.5f, z));
            float baseH = terraceBlend * 2.2f;
            float dist = Mathf.Sqrt(x * x + z * z);
            float farBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(18f, 44f, dist));
            float rolling = (Mathf.PerlinNoise(x * 0.028f + 4.1f, z * 0.028f + 9.2f) - 0.35f) * 10.5f
                          + (Mathf.PerlinNoise(x * 0.085f + 1.3f, z * 0.085f + 7.7f) - 0.5f) * 2.4f;
            float micro = (Mathf.PerlinNoise(x * 0.18f + 2.5f, z * 0.18f + 6.1f) - 0.5f) * 0.38f;
            float creekDist = Mathf.Abs(z - EvaluateCreekCenterZ(x));
            float creekCut = creekDist < 1.85f ? -0.78f * (1f - creekDist / 1.85f) : 0f;
            float qdx = (x - 16.5f) / 7.5f;
            float qdz = (z + 2.0f) / 6.5f;
            float qd2 = qdx * qdx + qdz * qdz;
            float quarryDip = qd2 < 1.2f ? -1.15f * Mathf.SmoothStep(1f, 0f, qd2 / 1.2f) : 0f;
            float ridgeLift = z > 22.0f ? Mathf.SmoothStep(0f, 1f, (z - 22.0f) / 14.0f) * 5.2f : 0f;
            float clearKeep = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.5f, 10.0f, dist)) * 0.35f;
            return baseH + rolling * farBlend + micro * clearKeep + creekCut + quarryDip + ridgeLift;
        }
        public static float EvaluateValleyHeight(float x, float z)
        {
            return EvaluateTerrainHeight(x, z);
        }
        public static bool IsRockyOutcrop(float x, float z)
        {
            return false;
        }
        public DigPermission CheckDigPermission(Vector3 worldPos, out string reason)
        {
            float surfY = EvaluateTerrainHeight(worldPos.x, worldPos.z);
            if (worldPos.y < surfY - 4.35f)
            {
                reason = "Твёрдая скальная порода на глубине";
                return DigPermission.HardBedrock;
            }
            VoxelMaterialType mat = GetMaterialAt(worldPos);
            if (mat == VoxelMaterialType.Bedrock)
            {
                reason = "Твёрдая скальная порода на глубине";
                return DigPermission.HardBedrock;
            }
            reason = string.Empty;
            return DigPermission.Allowed;
        }
        public string GetSurfaceLabel(Vector3 worldPos)
        {
            if (CheckDigPermission(worldPos, out string reason) != DigPermission.Allowed)
            {
                return reason;
            }
            VoxelMaterialType mat = GetMaterialAt(worldPos);
            return mat switch
            {
                VoxelMaterialType.Topsoil => "Почва и дёрн",
                VoxelMaterialType.RawClay => "Сырая глина",
                VoxelMaterialType.Sand => "Речной песок",
                VoxelMaterialType.PlasteredClay => "Глиняная обмазка",
                VoxelMaterialType.FiredClay => "Обожжённая глина",
                _ => "Грунт"
            };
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
            float baseH = EvaluateTerrainHeight(x, z);
            for (float y = baseH + 3.0f; y >= baseH - 4.5f; y -= VoxelChunk.VoxelSize * 0.5f)
            {
                if (SampleDensity(new Vector3(x, y, z)) > 0f) return y;
            }
            return baseH;
        }
        private bool TryWorldToVoxel(Vector3 worldPos, out Vector3Int coord, out int lx, out int ly, out int lz)
        {
            float inv = 1f / VoxelChunk.VoxelSize;
            int gx = Mathf.RoundToInt(worldPos.x * inv);
            int gy = Mathf.RoundToInt(worldPos.y * inv);
            int gz = Mathf.RoundToInt(worldPos.z * inv);
            int cx = FloorDiv(gx, VoxelChunk.Size);
            int cy = FloorDiv(gy, VoxelChunk.Size);
            int cz = FloorDiv(gz, VoxelChunk.Size);
            coord = new Vector3Int(cx, cy, cz);
            lx = gx - cx * VoxelChunk.Size;
            ly = gy - cy * VoxelChunk.Size;
            lz = gz - cz * VoxelChunk.Size;
            return _chunks.ContainsKey(coord);
        }
        private static int FloorDiv(int a, int b)
        {
            int q = a / b;
            int r = a % b;
            if (r != 0 && ((a < 0) ^ (b < 0))) q--;
            return q;
        }
        public VoxelOpResult ApplyOp(VoxelOp op)
        {
            var result = new VoxelOpResult();
            if (!_initialized) InitializeWorld();
            if (op.Mode == VoxelOpMode.Dig && CheckDigPermission(op.Position, out _) != DigPermission.Allowed)
            {
                return result;
            }
            float r = Mathf.Max(op.Radius, 0.2f);
            float maxCheckR = r * 1.25f;
            float chunkWorld = VoxelChunk.Size * VoxelChunk.VoxelSize;
            var touched = new HashSet<VoxelChunk>();
            Vector3 minB = op.Position - Vector3.one * (maxCheckR + VoxelChunk.VoxelSize);
            Vector3 maxB = op.Position + Vector3.one * (maxCheckR + VoxelChunk.VoxelSize);
            foreach (var kv in _chunks)
            {
                var chunk = kv.Value;
                if (chunk == null) continue;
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
                            if (dist > maxCheckR) continue;
                            float surfY = EvaluateTerrainHeight(wp.x, wp.z);
                            if (wp.y < surfY - 4.35f && op.Mode == VoxelOpMode.Dig) continue;
                            float n = Mathf.PerlinNoise(wp.x * 2.85f + wp.y * 1.65f + 11.3f, wp.z * 2.85f - wp.y * 1.55f + 7.1f) - 0.5f;
                            float effR = r * (1f + n * 0.36f);
                            if (dist > effR) continue;
                            float falloff = 1f - dist / effR;
                            float curD = chunk.GetDensity(x, y, z);
                            VoxelMaterialType curMat = chunk.GetMaterial(x, y, z);
                            bool isOwnedCell = x < VoxelChunk.Size && y < VoxelChunk.Size && z < VoxelChunk.Size;
                            if (op.Mode == VoxelOpMode.Dig)
                            {
                                if (curMat == VoxelMaterialType.Bedrock) continue;
                                float nextD = Mathf.Clamp(curD - op.Strength * falloff, -1.5f, 1.5f);
                                if (Mathf.Abs(nextD) < 0.002f) nextD = -0.002f;
                                VoxelMaterialType nextMat = nextD <= 0f ? VoxelMaterialType.Air : curMat;
                                if (isOwnedCell && curD > 0f && nextD <= 0f)
                                {
                                    if (curMat == VoxelMaterialType.RawClay) result.RawClayHarvested++;
                                    else if (curMat == VoxelMaterialType.Sand) result.SandHarvested++;
                                    else if (curMat == VoxelMaterialType.Topsoil) result.DirtHarvested++;
                                }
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
                if (chunkChanged)
                {
                    chunk.IsDirtyModified = true;
                    touched.Add(chunk);
                }
            }
            foreach (var c in touched) c.RebuildMesh();
            if (touched.Count > 0) OnTerrainModified?.Invoke(op.Position, r);
            return result;
        }
        public int GetTotalVertexCount()
        {
            int sum = 0;
            foreach (var kv in _chunks)
            {
                if (kv.Value != null) sum += kv.Value.VertexCount;
            }
            return sum;
        }
        public int GetLoadedChunkCount()
        {
            return _chunks.Count;
        }
    }
}