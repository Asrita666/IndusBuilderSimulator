using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace IndusBuilder.VoxelWorld
{
    public enum WorldBiomeType
    {
        Jungle = 0,
        Desert = 1,
        Taiga = 2
    }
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
    public struct LakeSpec
    {
        public Vector2 Center;
        public float Radius;
        public float Depth;
    }
    [ExecuteAlways]
    public class VoxelWorldManager : MonoBehaviour
    {
        public const float WaterLevelY = 0.0f;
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
        [SerializeField] private int _worldSeed = 42069;
        [SerializeField] private int _islandSize = 1024;
        [SerializeField] private int _streamRadiusChunks = 7;
        [SerializeField] private float _distantSkirtHalfSize = 950f;
        [SerializeField] private int _verticalChunksPerColumn = 4;
        [SerializeField] private Material _terrainMaterial;
        [SerializeField] private Material _distantTerrainMaterial;
        [SerializeField] private Transform _streamAnchor;
        private static int _activeSeed = int.MinValue;
        private static int _activeIslandSize = 1024;
        private static float _offX;
        private static float _offZ;
        private static float _riverBaseZ = 10.5f;
        private static float _riverAmp = 4.2f;
        private static float _riverFreq = 0.075f;
        private static float _riverPhase;
        private static float _riverPhase2;
        private static float _riverWidthBase = 5.6f;
        private static Vector2 _quarryCenter = new Vector2(16.5f, -5.0f);
        private static Vector2 _rockyCenter = new Vector2(-18.0f, 18.0f);
        private static float _biomeAngle;
        private static LakeSpec[] _lakes = Array.Empty<LakeSpec>();
        private static readonly Vector2 SpawnCenter = new Vector2(0.0f, -6.5f);
        private readonly Dictionary<Vector3Int, VoxelChunk> _chunks = new Dictionary<Vector3Int, VoxelChunk>();
        private readonly Dictionary<Vector3Int, SavedChunkData> _savedChunks = new Dictionary<Vector3Int, SavedChunkData>();
        private readonly List<Vector3Int> _toRemove = new List<Vector3Int>();
        private readonly List<Vector3Int> _neededCoords = new List<Vector3Int>();
        private NativeArray<int> _edgeTable;
        private NativeArray<int> _triTable;
        private Vector3Int _currentAnchorChunk = new Vector3Int(int.MinValue, 0, int.MinValue);
        private Vector2 _lastSkirtCenter = new Vector2(99999f, 99999f);
        private Transform _waterPlane;
        private bool _initialized;
        public event Action<Vector3, float> OnTerrainModified;
        public event Action<int> OnWorldRegenerated;
        public static int ActiveWorldSeed
        {
            get
            {
                if (_activeSeed == int.MinValue) EnsureSeedData(42069);
                return _activeSeed;
            }
        }
        public static int ActiveIslandSize
        {
            get
            {
                if (_activeSeed == int.MinValue) EnsureSeedData(42069);
                return _activeIslandSize;
            }
        }
        public static float ActiveIslandRadius => ActiveIslandSize * 0.5f;
        public static Vector2 ClayQuarryCenter
        {
            get
            {
                if (_activeSeed == int.MinValue) EnsureSeedData(42069);
                return _quarryCenter;
            }
        }
        public static LakeSpec[] GetLakes()
        {
            if (_activeSeed == int.MinValue) EnsureSeedData(42069);
            return _lakes;
        }
        public int WorldSeed => _worldSeed;
        public int IslandSize => _islandSize;
        public Vector2 LastSkirtCenter => _lastSkirtCenter;
        public Material TerrainMaterial
        {
            get => _terrainMaterial;
            set => _terrainMaterial = value;
        }
        public Material DistantTerrainMaterial
        {
            get => _distantTerrainMaterial;
            set => _distantTerrainMaterial = value;
        }
        private static float SmoothStep01(float edge0, float edge1, float x)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(edge0, edge1, x));
        }
        public int StreamRadiusChunks => _streamRadiusChunks;
        public float DistantSkirtHalfSize => _distantSkirtHalfSize;
        public static void EnsureSeedData(int seed, int islandSize = -1)
        {
            int targetSize = islandSize > 0 ? Mathf.Clamp(islandSize, 384, 2560) : (_activeIslandSize > 0 ? _activeIslandSize : 1024);
            if (_activeSeed == seed && _activeIslandSize == targetSize && _lakes != null && _lakes.Length > 0) return;
            _activeSeed = seed;
            _activeIslandSize = targetSize;
            var rng = new System.Random(seed);
            _offX = (float)(rng.NextDouble() * 400.0 - 200.0);
            _offZ = (float)(rng.NextDouble() * 400.0 - 200.0);
            _riverBaseZ = 8.5f + (float)rng.NextDouble() * 5.0f;
            _riverAmp = 3.2f + (float)rng.NextDouble() * 3.8f;
            _riverFreq = 0.048f + (float)rng.NextDouble() * 0.036f;
            _riverPhase = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            _riverPhase2 = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            _riverWidthBase = 4.6f + (float)rng.NextDouble() * 2.6f;
            float qAng = (float)(rng.NextDouble() * Mathf.PI * 0.65 - Mathf.PI * 0.32);
            float qDist = 15.5f + (float)rng.NextDouble() * 5.5f;
            _quarryCenter = SpawnCenter + new Vector2(Mathf.Cos(qAng) * qDist, Mathf.Sin(qAng) * qDist * 0.55f);
            float rAng = (float)(Mathf.PI * 0.65 + rng.NextDouble() * Mathf.PI * 0.5);
            _rockyCenter = new Vector2(Mathf.Cos(rAng) * 26.0f, 18.0f + Mathf.Sin(rAng) * 14.0f);
            _biomeAngle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            int lakeCount = Mathf.Clamp(_activeIslandSize / 150, 4, 14);
            _lakes = new LakeSpec[lakeCount];
            float islandR = _activeIslandSize * 0.5f;
            for (int i = 0; i < lakeCount; i++)
            {
                if (i == 0)
                {
                    float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                    float ang = side < 0f ? Mathf.PI + (float)(rng.NextDouble() * 0.9 - 0.45) : (float)(rng.NextDouble() * 0.85 - 0.45);
                    float d = 26.0f + (float)rng.NextDouble() * 10.0f;
                    float rad = 11.5f + (float)rng.NextDouble() * 4.5f;
                    Vector2 c = SpawnCenter + new Vector2(Mathf.Cos(ang) * d, Mathf.Sin(ang) * d);
                    if (Mathf.Abs(c.y - _riverBaseZ) < 6.0f) c.y = _riverBaseZ - 14.0f;
                    if (Vector2.Distance(c, _quarryCenter) < rad + 7.5f) c.x = -Mathf.Abs(c.x) - 10.0f;
                    _lakes[i] = new LakeSpec { Center = c, Radius = rad, Depth = 1.95f + (float)rng.NextDouble() * 0.75f };
                }
                else
                {
                    float ang = (i / (float)lakeCount) * Mathf.PI * 2.0f + (float)(rng.NextDouble() * 0.7 - 0.35);
                    float d = Mathf.Lerp(islandR * 0.22f, islandR * 0.64f, (float)rng.NextDouble());
                    float rad = 12.0f + (float)rng.NextDouble() * 12.0f;
                    Vector2 c = new Vector2(Mathf.Cos(ang) * d, Mathf.Sin(ang) * d);
                    if (Vector2.Distance(c, SpawnCenter) < rad + 18.0f) c += (c - SpawnCenter).normalized * 20.0f;
                    if (Vector2.Distance(c, _quarryCenter) < rad + 10.0f) c += (c - _quarryCenter).normalized * 12.0f;
                    _lakes[i] = new LakeSpec { Center = c, Radius = rad, Depth = 1.85f + (float)rng.NextDouble() * 1.1f };
                }
            }
        }
        public void ConfigureWorldSeed(int seed, int islandSize = -1)
        {
            _worldSeed = seed;
            if (islandSize > 0) _islandSize = Mathf.Clamp(islandSize, 384, 2560);
            EnsureSeedData(_worldSeed, _islandSize);
        }
        public void RegenerateWorld(int newSeed, int islandSize = -1)
        {
            _worldSeed = newSeed;
            if (islandSize > 0) _islandSize = Mathf.Clamp(islandSize, 384, 2560);
            _activeSeed = int.MinValue;
            _lastSkirtCenter = new Vector2(99999f, 99999f);
            EnsureSeedData(_worldSeed, _islandSize);
            DisposeWorld();
            InitializeWorld();
            Vector3 spawnPos = new Vector3(SpawnCenter.x, 0f, SpawnCenter.y);
            RebuildDistantTerrainMesh(spawnPos);
            SyncWaterPlane(spawnPos);
            OnWorldRegenerated?.Invoke(_worldSeed);
        }
        public void RebuildDistantTerrainMesh()
        {
            Vector3 center = _streamAnchor != null ? _streamAnchor.position : new Vector3(SpawnCenter.x, 0f, SpawnCenter.y);
            RebuildDistantTerrainMesh(center);
        }
        public void RebuildDistantTerrainMesh(Vector3 centerPos)
        {
            var legacy = GameObject.Find("SurroundingJungleTerrain");
            if (legacy != null)
            {
                if (Application.isPlaying) Destroy(legacy);
                else DestroyImmediate(legacy);
            }
            var go = GameObject.Find("SurroundingJungleMesh");
            if (go == null)
            {
                go = new GameObject("SurroundingJungleMesh");
                go.AddComponent<MeshFilter>();
                go.AddComponent<MeshRenderer>();
            }
            var mf = go.GetComponent<MeshFilter>();
            var mr = go.GetComponent<MeshRenderer>();
            if (_distantTerrainMaterial == null && _terrainMaterial != null)
            {
                _distantTerrainMaterial = new Material(_terrainMaterial);
                _distantTerrainMaterial.name = "DistantSkirtMat";
            }
            if (_distantTerrainMaterial != null)
            {
                _distantTerrainMaterial.SetFloat("_UseVoxelClip", 1f);
                mr.sharedMaterial = _distantTerrainMaterial;
            }
            float cx = Mathf.Round(centerPos.x / 16f) * 16f;
            float cz = Mathf.Round(centerPos.z / 16f) * 16f;
            _lastSkirtCenter = new Vector2(cx, cz);
            int segs = 200;
            int vCount = (segs + 1) * (segs + 1);
            var verts = new Vector3[vCount];
            var uvs = new Vector2[vCount];
            var cols = new Color[vCount];
            var tris = new int[segs * segs * 6];
            for (int z = 0; z <= segs; z++)
            {
                float uz = (z / (float)segs) * 2f - 1f;
                float wz = cz + Mathf.Sign(uz) * (0.32f * Mathf.Abs(uz) + 0.68f * uz * uz) * _distantSkirtHalfSize;
                for (int x = 0; x <= segs; x++)
                {
                    float ux = (x / (float)segs) * 2f - 1f;
                    float wx = cx + Mathf.Sign(ux) * (0.32f * Mathf.Abs(ux) + 0.68f * ux * ux) * _distantSkirtHalfSize;
                    float wy = EvaluateTerrainHeight(wx, wz) - 0.03f;
                    int idx = z * (segs + 1) + x;
                    verts[idx] = new Vector3(wx, wy, wz);
                    bool isRock = IsRockyRidgeZone(wx, wz);
                    bool isSand = !isRock && IsSandyZone(wx, wz);
                    bool isClay = !isRock && !isSand && IsClayQuarryZone(wx, wz);
                    bool isTop = !isRock && !isSand && !isClay;
                    cols[idx] = new Color(isTop ? 1f : 0f, isClay ? 1f : 0f, 0f, 0f);
                    uvs[idx] = new Vector2(isSand ? 1f : 0f, isRock ? 1f : 0f);
                }
            }
            int ti = 0;
            for (int z = 0; z < segs; z++)
            {
                for (int x = 0; x < segs; x++)
                {
                    int a = z * (segs + 1) + x;
                    int b = a + segs + 1;
                    tris[ti++] = a;
                    tris[ti++] = b;
                    tris[ti++] = a + 1;
                    tris[ti++] = a + 1;
                    tris[ti++] = b;
                    tris[ti++] = b + 1;
                }
            }
            var mesh = new Mesh();
            mesh.name = "SurroundingJungleMeshData";
            if (vCount > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (mf.sharedMesh != null && !Application.isPlaying) DestroyImmediate(mf.sharedMesh);
            else if (mf.sharedMesh != null) Destroy(mf.sharedMesh);
            mf.sharedMesh = mesh;
        }
        private void SyncWaterPlane(Vector3 anchorPos)
        {
            if (_waterPlane == null)
            {
                var waterGo = GameObject.Find("WorldWaterPlane");
                if (waterGo != null) _waterPlane = waterGo.transform;
            }
            if (_waterPlane == null) return;
            float wx = Mathf.Round(anchorPos.x / 32f) * 32f;
            float wz = Mathf.Round(anchorPos.z / 32f) * 32f;
            _waterPlane.position = new Vector3(wx, WaterLevelY, wz);
            var mr = _waterPlane.GetComponent<MeshRenderer>();
            if (mr != null && mr.bounds.size.x < 2400f)
            {
                Vector3 ls = _waterPlane.localScale;
                float mult = 2800f / Mathf.Max(1f, mr.bounds.size.x);
                _waterPlane.localScale = new Vector3(ls.x * mult, ls.y, ls.z * mult);
            }
        }
        public void SetStreamAnchor(Transform anchor)
        {
            _streamAnchor = anchor;
        }
        public void SetGridChunks(Vector3Int gridChunks)
        {
            _streamRadiusChunks = Mathf.Clamp(Mathf.Max(gridChunks.x, gridChunks.z) / 2, 3, 8);
        }
        public void SetStreamRadius(int radius)
        {
            int clamped = Mathf.Clamp(radius, 3, 8);
            if (_streamRadiusChunks == clamped) return;
            _streamRadiusChunks = clamped;
            if (_initialized)
            {
                _currentAnchorChunk = new Vector3Int(int.MinValue, 0, int.MinValue);
                Vector3 anchorPos = _streamAnchor != null ? _streamAnchor.position : new Vector3(SpawnCenter.x, 2f, SpawnCenter.y);
                ForceLoadAround(anchorPos);
            }
        }
        public void SetViewDistanceProfile(int radiusChunks, float skirtHalfSize)
        {
            float clampedSkirt = Mathf.Clamp(skirtHalfSize, 384f, 1250f);
            bool skirtChanged = Mathf.Abs(_distantSkirtHalfSize - clampedSkirt) > 1f;
            _distantSkirtHalfSize = clampedSkirt;
            SetStreamRadius(radiusChunks);
            if (_initialized && skirtChanged)
            {
                RebuildDistantTerrainMesh();
            }
        }
        public bool HasLoadedChunkAt(float wx, float wy, float wz)
        {
            return TryWorldToVoxel(new Vector3(wx, wy, wz), out _, out _, out _, out _);
        }
        public void SetTreeRootPositions(List<Vector3> roots)
        {
        }
        private void OnEnable()
        {
            EnsureSeedData(_worldSeed, _islandSize);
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
            EnsureSeedData(_worldSeed, _islandSize);
            var legacy = GameObject.Find("SurroundingJungleTerrain");
            if (legacy != null)
            {
                if (Application.isPlaying) Destroy(legacy);
                else DestroyImmediate(legacy);
            }
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
            _edgeTable = MarchingCubesTables.CreateEdgeTableNative(Allocator.Persistent);
            _triTable = MarchingCubesTables.CreateTriTableNative(Allocator.Persistent);
            _initialized = true;
            Vector3 anchorPos = _streamAnchor != null ? _streamAnchor.position : new Vector3(SpawnCenter.x, 2f, SpawnCenter.y);
            ForceLoadAround(anchorPos);
            if (Application.isPlaying || GameObject.Find("SurroundingJungleMesh") == null)
            {
                RebuildDistantTerrainMesh();
            }
        }
        private void Update()
        {
            if (!_initialized) return;
            if (!Application.isPlaying) return;
            if (_streamAnchor == null && Camera.main != null) _streamAnchor = Camera.main.transform;
            Vector3 anchorPos = _streamAnchor != null ? _streamAnchor.position : Vector3.zero;
            UpdateStreaming(anchorPos, 4);
            SyncWaterPlane(anchorPos);
            Vector2 p2 = new Vector2(anchorPos.x, anchorPos.z);
            if ((p2 - _lastSkirtCenter).sqrMagnitude > 80f * 80f)
            {
                RebuildDistantTerrainMesh(anchorPos);
            }
        }
        public void ForceLoadAround(Vector3 anchorPos)
        {
            if (!_initialized) InitializeWorld();
            UpdateStreaming(anchorPos, 2048);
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
            for (int dz = -_streamRadiusChunks; dz <= _streamRadiusChunks; dz++)
            {
                for (int dx = -_streamRadiusChunks; dx <= _streamRadiusChunks; dx++)
                {
                    int cx = acx + dx;
                    int cz = acz + dz;
                    float colCenterX = (cx + 0.5f) * chunkWorld;
                    float colCenterZ = (cz + 0.5f) * chunkWorld;
                    EstimateColumnHeightRange(colCenterX, colCenterZ, chunkWorld, out float minH, out float maxH);
                    int baseCy = Mathf.FloorToInt((minH - 3.6f) / chunkWorld);
                    int topCy = Mathf.FloorToInt((maxH + 1.8f) / chunkWorld);
                    int vCount = Mathf.Clamp(topCy - baseCy + 1, _verticalChunksPerColumn, 6);
                    for (int dy = 0; dy < vCount; dy++)
                    {
                        var coord = new Vector3Int(cx, baseCy + dy, cz);
                        if (!_chunks.ContainsKey(coord)) _neededCoords.Add(coord);
                    }
                }
            }
            _neededCoords.Sort((a, b) =>
            {
                int da = (a.x - acx) * (a.x - acx) + (a.z - acz) * (a.z - acz);
                int db = (b.x - acx) * (b.x - acx) + (b.z - acz) * (b.z - acz);
                if (da != db) return da.CompareTo(db);
                return a.y.CompareTo(b.y);
            });
            int toCreate = Mathf.Min(maxNewChunksPerFrame, _neededCoords.Count);
            for (int i = 0; i < toCreate; i++)
            {
                CreateChunk(_neededCoords[i]);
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
                        EstimateColumnHeightRange(colCenterX, colCenterZ, chunkWorld, out float minH, out float maxH);
                        int baseCy = Mathf.FloorToInt((minH - 3.6f) / chunkWorld);
                        int topCy = Mathf.FloorToInt((maxH + 1.8f) / chunkWorld);
                        int vCount = Mathf.Clamp(topCy - baseCy + 1, _verticalChunksPerColumn, 6);
                        for (int dy = 0; dy < vCount; dy++)
                        {
                            if (!_chunks.ContainsKey(new Vector3Int(cx, baseCy + dy, cz)))
                            {
                                allPresent = false;
                                break;
                            }
                        }
                        if (!allPresent) break;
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
            float minX = (acx - fullRadius) * chunkWorld + 0.85f;
            float maxX = (acx + fullRadius + 1) * chunkWorld - 0.85f;
            float minZ = (acz - fullRadius) * chunkWorld + 0.85f;
            float maxZ = (acz + fullRadius + 1) * chunkWorld - 0.85f;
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
        private static void EstimateColumnHeightRange(float cx, float cz, float chunkWorld, out float minH, out float maxH)
        {
            float h = chunkWorld * 0.5f;
            minH = float.MaxValue;
            maxH = float.MinValue;
            for (int iz = -1; iz <= 1; iz++)
            {
                for (int ix = -1; ix <= 1; ix++)
                {
                    float y = EvaluateTerrainHeight(cx + ix * h, cz + iz * h);
                    if (y < minH) minH = y;
                    if (y > maxH) maxH = y;
                }
            }
        }
        private void PopulateChunk(VoxelChunk chunk)
        {
            float chunkWorld = VoxelChunk.Size * VoxelChunk.VoxelSize;
            Vector3 chunkBase = new Vector3(chunk.ChunkCoord.x, chunk.ChunkCoord.y, chunk.ChunkCoord.z) * chunkWorld;
            int stride = VoxelChunk.Stride;
            float[] surfYs = new float[stride * stride];
            byte[] biomeFlags = new byte[stride * stride];
            for (int z = 0; z < stride; z++)
            {
                float wz = chunkBase.z + z * VoxelChunk.VoxelSize;
                for (int x = 0; x < stride; x++)
                {
                    float wx = chunkBase.x + x * VoxelChunk.VoxelSize;
                    int ci = x + z * stride;
                    surfYs[ci] = EvaluateTerrainHeight(wx, wz);
                    if (IsRockyRidgeZone(wx, wz)) biomeFlags[ci] = 3;
                    else if (IsSandyZone(wx, wz)) biomeFlags[ci] = 2;
                    else if (IsClayQuarryZone(wx, wz)) biomeFlags[ci] = 1;
                    else biomeFlags[ci] = 0;
                }
            }
            for (int z = 0; z < stride; z++)
            {
                for (int y = 0; y < stride; y++)
                {
                    float wy = chunkBase.y + y * VoxelChunk.VoxelSize;
                    for (int x = 0; x < stride; x++)
                    {
                        int ci = x + z * stride;
                        float surfY = surfYs[ci];
                        float density = surfY - wy;
                        if (Mathf.Abs(density) < 0.002f) density = density >= 0f ? 0.002f : -0.002f;
                        VoxelMaterialType mat = VoxelMaterialType.Air;
                        if (density > 0f)
                        {
                            float depth = surfY - wy;
                            byte bf = biomeFlags[ci];
                            if (depth >= 5.2f) mat = VoxelMaterialType.Bedrock;
                            else if (bf == 3 && depth < 1.8f) mat = VoxelMaterialType.Bedrock;
                            else if (bf == 2 && depth < 1.15f) mat = VoxelMaterialType.Sand;
                            else if (bf == 1 && depth < 2.8f) mat = VoxelMaterialType.RawClay;
                            else if (depth < 0.30f) mat = VoxelMaterialType.Topsoil;
                            else mat = VoxelMaterialType.RawClay;
                        }
                        chunk.SetVoxel(x, y, z, Mathf.Clamp(density, -1.5f, 1.5f), mat);
                    }
                }
            }
        }
        public static float EvaluateCreekCenterZ(float x)
        {
            if (_activeSeed == int.MinValue) EnsureSeedData(42069);
            return _riverBaseZ + Mathf.Sin(x * _riverFreq + _riverPhase) * _riverAmp + Mathf.Sin(x * 0.032f + _riverPhase2) * 2.1f;
        }
        public static float EvaluateRiverHalfWidth(float x)
        {
            if (_activeSeed == int.MinValue) EnsureSeedData(42069);
            float w = _riverWidthBase + Mathf.Sin(x * 0.09f + _riverPhase2) * 1.45f;
            return Mathf.Clamp(w, 4.5f, 8.5f) * 0.5f;
        }
        public static float EvaluateIslandMask(float x, float z)
        {
            if (_activeSeed == int.MinValue) EnsureSeedData(42069);
            float islandR = ActiveIslandRadius;
            float ang = Mathf.Atan2(z, x);
            float coastWarp = (Mathf.PerlinNoise(Mathf.Cos(ang) * 1.35f + _offX * 0.04f, Mathf.Sin(ang) * 1.35f + _offZ * 0.04f) - 0.5f) * 0.26f
                            + (Mathf.PerlinNoise(x * 0.006f + _offX, z * 0.006f + _offZ) - 0.5f) * 0.14f;
            float effectiveR = islandR * (0.88f + coastWarp);
            float rNorm = Mathf.Sqrt(x * x + z * z) / Mathf.Max(96f, effectiveR);
            return 1.0f - SmoothStep01(0.66f, 1.00f, rNorm);
        }
        public static bool IsBambooBiome(float x, float z)
        {
            if (_activeSeed == int.MinValue) EnsureSeedData(42069);
            return Mathf.PerlinNoise(x * 0.014f + _offX - 27.5f, z * 0.014f + _offZ + 51.2f) > 0.57f;
        }
        public static bool IsUnderwater(float x, float z)
        {
            return EvaluateTerrainHeight(x, z) < WaterLevelY - 0.05f;
        }
        public static WorldBiomeType GetBiomeAt(float x, float z)
        {
            if (_activeSeed == int.MinValue) EnsureSeedData(42069);
            float dist = Mathf.Sqrt(x * x + (z + 6.5f) * (z + 6.5f));
            if (dist < 42f) return WorldBiomeType.Jungle;
            float ang = Mathf.Atan2(z, x) - _biomeAngle;
            float warp = (Mathf.PerlinNoise(x * 0.0085f + _offX + 19.3f, z * 0.0085f + _offZ - 31.7f) - 0.5f) * 0.72f;
            float a = Mathf.Repeat(ang + warp, Mathf.PI * 2f);
            float t = a / (Mathf.PI * 2f);
            if (t < 0.42f) return WorldBiomeType.Jungle;
            if (t < 0.72f) return WorldBiomeType.Desert;
            return WorldBiomeType.Taiga;
        }
        public static string GetBiomeLabelRu(WorldBiomeType biome)
        {
            return biome switch
            {
                WorldBiomeType.Desert => "Пустыня",
                WorldBiomeType.Taiga => "Тайга",
                _ => "Джунгли"
            };
        }
        public static float GetBiomeTemperatureOffset(WorldBiomeType biome)
        {
            return biome switch
            {
                WorldBiomeType.Desert => 13f,
                WorldBiomeType.Taiga => -15f,
                _ => 2f
            };
        }
        public static Vector3 FindBiomeSamplePoint(WorldBiomeType target)
        {
            if (_activeSeed == int.MinValue) EnsureSeedData(42069);
            float islandR = ActiveIslandRadius;
            float baseDist = Mathf.Clamp(islandR * 0.36f, 95f, 220f);
            for (int rStep = 0; rStep < 5; rStep++)
            {
                float d = baseDist + rStep * 28f;
                for (int i = 0; i < 36; i++)
                {
                    float a = (i / 36f) * Mathf.PI * 2f;
                    float x = Mathf.Cos(a) * d;
                    float z = Mathf.Sin(a) * d;
                    if (GetBiomeAt(x, z) != target) continue;
                    float h = EvaluateTerrainHeight(x, z);
                    if (h > 1.2f && EvaluateIslandMask(x, z) > 0.45f) return new Vector3(x, h, z);
                }
            }
            return new Vector3(SpawnCenter.x, EvaluateTerrainHeight(SpawnCenter.x, SpawnCenter.y), SpawnCenter.y);
        }
        public static bool IsSandyZone(float x, float z)
        {
            float h = EvaluateTerrainHeight(x, z);
            if (h < WaterLevelY + 0.85f) return true;
            if (_activeSeed == int.MinValue) EnsureSeedData(42069);
            var biome = GetBiomeAt(x, z);
            if (biome == WorldBiomeType.Desert) return !IsRockyRidgeZone(x, z);
            if (biome == WorldBiomeType.Taiga) return false;
            float n = Mathf.PerlinNoise(x * 0.045f + _offX + 13.7f, z * 0.045f + _offZ + 5.3f);
            return n > 0.78f && !IsClayQuarryZone(x, z);
        }
        public static bool IsClayQuarryZone(float x, float z)
        {
            if (_activeSeed == int.MinValue) EnsureSeedData(42069);
            float dx = (x - _quarryCenter.x) / 6.8f;
            float dz = (z - _quarryCenter.y) / 6.0f;
            if (dx * dx + dz * dz < 1.0f) return true;
            return EvaluateIslandMask(x, z) > 0.38f && Mathf.PerlinNoise(x * 0.016f + _offX + 41.3f, z * 0.016f + _offZ - 19.7f) > 0.72f;
        }
        public static bool IsRockyRidgeZone(float x, float z)
        {
            if (_activeSeed == int.MinValue) EnsureSeedData(42069);
            if (Vector2.Distance(new Vector2(x, z), SpawnCenter) < 22.0f) return false;
            if (Vector2.Distance(new Vector2(x, z), _rockyCenter) < 5.0f) return true;
            return EvaluateIslandMask(x, z) > 0.30f && Mathf.PerlinNoise(x * 0.015f + _offX + 73.1f, z * 0.015f + _offZ + 29.4f) > 0.71f;
        }
        public static float EvaluateTerrainHeight(float x, float z)
        {
            if (_activeSeed == int.MinValue) EnsureSeedData(42069);
            float distFromSpawn = Vector2.Distance(new Vector2(x, z), SpawnCenter);
            float spawnFlat = 1.0f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6.0f, 16.0f, distFromSpawn));
            float macro = Mathf.PerlinNoise(x * 0.0075f + _offX * 0.4f, z * 0.0075f + _offZ * 0.4f) * 6.4f;
            float rolling = Mathf.PerlinNoise(x * 0.022f + _offX, z * 0.022f + _offZ) * 3.8f
                          + (Mathf.PerlinNoise(x * 0.062f + _offX * 0.7f, z * 0.062f + _offZ * 0.7f) - 0.5f) * 1.7f;
            float micro = (Mathf.PerlinNoise(x * 0.16f + _offX + 2.5f, z * 0.16f + _offZ + 6.1f) - 0.5f) * 0.28f;
            float inlandH = 1.15f + macro * 0.65f + rolling * 0.68f + micro * (1f - spawnFlat * 0.65f);
            var biome = GetBiomeAt(x, z);
            float biomeFade = SmoothStep01(42f, 88f, distFromSpawn);
            if (biome == WorldBiomeType.Desert)
            {
                float duneWave = Mathf.Abs(Mathf.Sin((x * 0.055f + z * 0.032f) + Mathf.PerlinNoise(x * 0.02f + _offX, z * 0.02f + _offZ) * 3.1f));
                float desertH = 1.65f + duneWave * 3.9f + rolling * 0.24f;
                inlandH = Mathf.Lerp(inlandH, desertH, biomeFade * 0.82f);
            }
            else if (biome == WorldBiomeType.Taiga)
            {
                float ridge = Mathf.PerlinNoise(x * 0.015f + _offX - 9.2f, z * 0.015f + _offZ + 17.4f) * 4.4f;
                float taigaH = 2.05f + ridge + rolling * 0.55f + micro;
                inlandH = Mathf.Lerp(inlandH, taigaH, biomeFade * 0.75f);
            }
            inlandH = Mathf.Lerp(inlandH, 1.75f, spawnFlat * 0.85f);
            float qdx = (x - _quarryCenter.x) / 6.8f;
            float qdz = (z - _quarryCenter.y) / 6.0f;
            float qd2 = qdx * qdx + qdz * qdz;
            if (qd2 < 1.25f)
            {
                float qBlend = 1f - SmoothStep01(0f, 1.25f, qd2);
                inlandH = Mathf.Lerp(inlandH, 1.25f, qBlend * 0.75f);
            }
            float mask = EvaluateIslandMask(x, z);
            float rNorm = Mathf.Sqrt(x * x + z * z) / Mathf.Max(96f, ActiveIslandRadius);
            float oceanFloor = -2.4f - SmoothStep01(0.95f, 1.35f, rNorm) * 2.0f;
            float landH = Mathf.Lerp(oceanFloor, inlandH, mask);
            float rDist = Mathf.Abs(z - EvaluateCreekCenterZ(x));
            float rHalf = EvaluateRiverHalfWidth(x);
            float rBank = rHalf + 4.8f;
            if (rDist < rBank && mask > 0.12f)
            {
                float bt = 1f - SmoothStep01(rHalf * 0.45f, rBank, rDist);
                float targetBed = WaterLevelY - 1.35f;
                landH = Mathf.Lerp(landH, targetBed, bt * mask);
            }
            if (mask > 0.35f)
            {
                for (int i = 0; i < _lakes.Length; i++)
                {
                    var lk = _lakes[i];
                    float dx = x - lk.Center.x;
                    float dz = z - lk.Center.y;
                    float wobble = 1.0f + (Mathf.PerlinNoise(x * 0.09f + i * 17.3f + _offX, z * 0.09f - i * 11.7f + _offZ) - 0.5f) * 0.34f;
                    float d = Mathf.Sqrt(dx * dx + dz * dz) / wobble;
                    float outer = lk.Radius + 6.5f;
                    if (d < outer)
                    {
                        float lt = 1f - SmoothStep01(lk.Radius * 0.35f, outer, d);
                        float lakeBed = WaterLevelY - lk.Depth;
                        landH = Mathf.Lerp(landH, lakeBed, lt);
                    }
                }
            }
            if (distFromSpawn < 8.5f)
            {
                float safeKeep = 1f - SmoothStep01(4.5f, 8.5f, distFromSpawn);
                landH = Mathf.Max(landH, Mathf.Lerp(landH, 1.55f, safeKeep));
            }
            return Mathf.Clamp(landH, -4.4f, 12.2f);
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
            if (worldPos.y < surfY - 5.0f)
            {
                reason = "Твёрдая скальная порода на глубине";
                return DigPermission.HardBedrock;
            }
            VoxelMaterialType mat = GetMaterialAt(worldPos - Vector3.up * 0.12f);
            if (mat == VoxelMaterialType.Bedrock)
            {
                reason = "Твёрдая скальная порода на глубине";
                return DigPermission.HardBedrock;
            }
            var nearCols = Physics.OverlapSphere(worldPos, 1.05f);
            for (int i = 0; i < nearCols.Length; i++)
            {
                var tree = nearCols[i].GetComponentInParent<IndusBuilder.World.HarvestableTree>();
                if (tree != null && !tree.IsFalling && !tree.IsFallenTrunk)
                {
                    float dx = worldPos.x - tree.transform.position.x;
                    float dz = worldPos.z - tree.transform.position.z;
                    if (dx * dx + dz * dz < 0.92f * 0.92f)
                    {
                        reason = "Корни дерева не дают копать — сначала срубите топором";
                        return DigPermission.HardBedrock;
                    }
                }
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
        public bool HasClaySupport(Vector3 worldPos)
        {
            if (SampleDensity(worldPos - Vector3.up * 0.45f) > 0f || SampleDensity(worldPos - Vector3.up * 0.72f) > 0f)
            {
                return true;
            }
            var near = Physics.OverlapSphere(worldPos, 1.25f);
            for (int i = 0; i < near.Length; i++)
            {
                if (near[i].GetComponentInParent<IndusBuilder.Building.StickFramePiece>() != null) return true;
                if (near[i].GetComponentInParent<IndusBuilder.Building.ClayBuildPiece>() != null) return true;
                if (near[i].GetComponentInParent<IndusBuilder.Building.FrameBeam>() != null) return true;
                var fp = near[i].GetComponentInParent<IndusBuilder.Building.FrameFacePanel>();
                if (fp != null && fp.IsFilled) return true;
            }
            return false;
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
            if ((op.Mode == VoxelOpMode.Dig || op.Mode == VoxelOpMode.DigFlatBox) && CheckDigPermission(op.Position, out _) != DigPermission.Allowed)
            {
                return result;
            }
            float r = Mathf.Max(op.Radius, 0.2f);
            float maxCheckR = op.Mode == VoxelOpMode.DigFlatBox ? (op.BoxHalfExtents.magnitude + 0.35f) : (r * 1.25f);
            float chunkWorld = VoxelChunk.Size * VoxelChunk.VoxelSize;
            Quaternion invYaw = Quaternion.Euler(0f, -op.YawDeg, 0f);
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
                            bool isDig = op.Mode == VoxelOpMode.Dig || op.Mode == VoxelOpMode.DigFlatBox;
                            if (wp.y < surfY - 5.0f && isDig) continue;
                            float falloff = 0f;
                            if (op.Mode == VoxelOpMode.DigFlatBox)
                            {
                                Vector3 lp = invYaw * (wp - op.Position);
                                float ex = op.BoxHalfExtents.x - Mathf.Abs(lp.x);
                                float ey = op.BoxHalfExtents.y - Mathf.Abs(lp.y);
                                float ez = op.BoxHalfExtents.z - Mathf.Abs(lp.z);
                                float minMargin = Mathf.Min(ex, Mathf.Min(ey, ez));
                                if (minMargin <= -0.06f) continue;
                                falloff = Mathf.Clamp01((minMargin + 0.06f) / 0.18f);
                            }
                            else
                            {
                                float n = Mathf.PerlinNoise(wp.x * 2.85f + wp.y * 1.65f + 11.3f, wp.z * 2.85f - wp.y * 1.55f + 7.1f) - 0.5f;
                                float effR = r * (1f + n * 0.36f);
                                if (dist > effR) continue;
                                falloff = 1f - dist / effR;
                            }
                            float curD = chunk.GetDensity(x, y, z);
                            VoxelMaterialType curMat = chunk.GetMaterial(x, y, z);
                            bool isOwnedCell = x < VoxelChunk.Size && y < VoxelChunk.Size && z < VoxelChunk.Size;
                            if (isDig)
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
        public void ExportModifiedChunks(List<Vector3Int> coords, List<float[]> densities, List<byte[]> materials)
        {
            coords.Clear();
            densities.Clear();
            materials.Clear();
            var seen = new HashSet<Vector3Int>();
            foreach (var kv in _chunks)
            {
                if (kv.Value != null && kv.Value.IsDirtyModified)
                {
                    kv.Value.CopyData(out float[] d, out byte[] m);
                    coords.Add(kv.Key);
                    densities.Add(d);
                    materials.Add(m);
                    seen.Add(kv.Key);
                }
            }
            foreach (var kv in _savedChunks)
            {
                if (seen.Contains(kv.Key)) continue;
                coords.Add(kv.Key);
                densities.Add((float[])kv.Value.Densities.Clone());
                materials.Add((byte[])kv.Value.Materials.Clone());
            }
        }
        public void ImportModifiedChunks(List<Vector3Int> coords, List<float[]> densities, List<byte[]> materials)
        {
            _savedChunks.Clear();
            for (int i = 0; i < coords.Count; i++)
            {
                var c = coords[i];
                var d = densities[i];
                var m = materials[i];
                _savedChunks[c] = new SavedChunkData(d, m);
                if (_chunks.TryGetValue(c, out var chunk) && chunk != null)
                {
                    chunk.LoadData(d, m);
                    chunk.IsDirtyModified = true;
                    chunk.RebuildMesh();
                }
            }
        }
    }
}
