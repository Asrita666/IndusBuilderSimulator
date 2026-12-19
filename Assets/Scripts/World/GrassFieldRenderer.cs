using System.Collections.Generic;
using UnityEngine;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.World
{
    public class GrassFieldRenderer : MonoBehaviour
    {
        [SerializeField] private VoxelWorldManager _voxelWorld;
        [SerializeField] private Transform _target;
        [SerializeField] private Mesh _grassMesh;
        [SerializeField] private Material _grassMaterial;
        [SerializeField] private float _radius = 34f;
        [SerializeField] private float _gridStep = 0.56f;
        [SerializeField] private float _farRadius = 70f;
        [SerializeField] private float _farGridStep = 1.18f;
        [SerializeField] private int _maxInstances = 18000;
        [SerializeField] private float _rebuildMoveThreshold = 5.0f;
        private readonly List<Matrix4x4[]> _batches = new List<Matrix4x4[]>();
        private Vector3 _lastBuildPos = new Vector3(9999f, 0f, 9999f);
        private bool _dirty = true;
        private int _totalInstances;
        private int _qualityLevel = 2;
        public int TotalInstances => _totalInstances;
        public void SetQuality(int level)
        {
            _qualityLevel = Mathf.Clamp(level, 0, 3);
            if (_qualityLevel == 0)
            {
                _batches.Clear();
                _totalInstances = 0;
                _dirty = false;
                return;
            }
            if (_qualityLevel == 1)
            {
                _radius = 24f;
                _gridStep = 0.72f;
                _farRadius = 44f;
                _farGridStep = 1.40f;
                _maxInstances = 10000;
            }
            else if (_qualityLevel == 2)
            {
                _radius = 34f;
                _gridStep = 0.56f;
                _farRadius = 70f;
                _farGridStep = 1.18f;
                _maxInstances = 18000;
            }
            else
            {
                _radius = 42f;
                _gridStep = 0.48f;
                _farRadius = 98f;
                _farGridStep = 1.05f;
                _maxInstances = 24000;
            }
            _dirty = true;
        }
        public void Configure(VoxelWorldManager voxelWorld, Transform target, Mesh grassMesh, Material grassMaterial)
        {
            if (_voxelWorld != null)
            {
                _voxelWorld.OnTerrainModified -= HandleTerrainModified;
                _voxelWorld.OnWorldRegenerated -= HandleWorldRegenerated;
            }
            _voxelWorld = voxelWorld;
            _target = target;
            _grassMesh = grassMesh;
            _grassMaterial = grassMaterial;
            if (_voxelWorld != null)
            {
                _voxelWorld.OnTerrainModified += HandleTerrainModified;
                _voxelWorld.OnWorldRegenerated += HandleWorldRegenerated;
            }
            _dirty = true;
        }
        private void OnEnable()
        {
            if (_voxelWorld != null)
            {
                _voxelWorld.OnTerrainModified += HandleTerrainModified;
                _voxelWorld.OnWorldRegenerated += HandleWorldRegenerated;
            }
            _dirty = true;
        }
        private void OnDisable()
        {
            if (_voxelWorld != null)
            {
                _voxelWorld.OnTerrainModified -= HandleTerrainModified;
                _voxelWorld.OnWorldRegenerated -= HandleWorldRegenerated;
            }
        }
        private void HandleTerrainModified(Vector3 pos, float radius)
        {
            _dirty = true;
        }
        private void HandleWorldRegenerated(int seed)
        {
            _dirty = true;
        }
        private void Update()
        {
            if (_qualityLevel == 0) return;
            if (_grassMesh == null || _grassMaterial == null || _voxelWorld == null) return;
            if (_target == null && Camera.main != null) _target = Camera.main.transform;
            Vector3 center = _target != null ? _target.position : Vector3.zero;
            if (_dirty || (new Vector2(center.x - _lastBuildPos.x, center.z - _lastBuildPos.z)).sqrMagnitude > _rebuildMoveThreshold * _rebuildMoveThreshold)
            {
                RebuildInstances(center);
            }
            if (_batches.Count == 0) return;
            var rp = new RenderParams(_grassMaterial)
            {
                worldBounds = new Bounds(center, Vector3.one * (_farRadius * 2.5f + 24f)),
                shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off,
                receiveShadows = true
            };
            for (int i = 0; i < _batches.Count; i++)
            {
                Graphics.RenderMeshInstanced(rp, _grassMesh, 0, _batches[i]);
            }
        }
        public void RebuildInstances(Vector3 center)
        {
            _dirty = false;
            _lastBuildPos = center;
            _batches.Clear();
            _totalInstances = 0;
            var all = new List<Matrix4x4>(Mathf.Min(_maxInstances, 8192));
            int nearCap = (_maxInstances * 65) / 100;
            int seedOff = VoxelWorldManager.ActiveWorldSeed & 1023;
            float nearRSq = _radius * _radius;
            float farRSq = _farRadius * _farRadius;
            int nearCells = Mathf.CeilToInt(_radius / _gridStep);
            int baseIx = Mathf.FloorToInt(center.x / _gridStep);
            int baseIz = Mathf.FloorToInt(center.z / _gridStep);
            for (int dz = -nearCells; dz <= nearCells && all.Count < nearCap; dz++)
            {
                for (int dx = -nearCells; dx <= nearCells && all.Count < nearCap; dx++)
                {
                    int ix = baseIx + dx;
                    int iz = baseIz + dz;
                    float h1 = Hash(ix, iz, 17 + seedOff);
                    float h2 = Hash(ix, iz, 53 + seedOff);
                    float h3 = Hash(ix, iz, 97 + seedOff);
                    float wx = (ix + h1 * 0.96f) * _gridStep;
                    float wz = (iz + h2 * 0.96f) * _gridStep;
                    float ox = wx - center.x;
                    float oz = wz - center.z;
                    if (ox * ox + oz * oz > nearRSq) continue;
                    if (VoxelWorldManager.IsUnderwater(wx, wz)) continue;
                    if (VoxelWorldManager.IsSandyZone(wx, wz)) continue;
                    if (VoxelWorldManager.IsClayQuarryZone(wx, wz)) continue;
                    if (VoxelWorldManager.IsRockyRidgeZone(wx, wz)) continue;
                    float cluster = Mathf.PerlinNoise(wx * 0.14f + seedOff * 0.13f, wz * 0.14f - seedOff * 0.09f);
                    if (cluster < 0.24f) continue;
                    if (h3 < Mathf.Lerp(0.45f, 0.06f, Mathf.InverseLerp(0.24f, 0.72f, cluster))) continue;
                    if ((wx - 3.2f) * (wx - 3.2f) + (wz + 2.0f) * (wz + 2.0f) < 2.2f * 2.2f) continue;
                    float baseH = VoxelWorldManager.EvaluateTerrainHeight(wx, wz);
                    if (baseH < VoxelWorldManager.WaterLevelY + 0.55f) continue;
                    float surfY = baseH;
                    if (_voxelWorld.HasLoadedChunkAt(wx, baseH, wz))
                    {
                        surfY = _voxelWorld.SampleSurfaceY(wx, wz);
                        if (Mathf.Abs(surfY - baseH) > 0.24f) continue;
                        if (_voxelWorld.SampleDensity(new Vector3(wx, surfY - 0.14f, wz)) <= 0f) continue;
                    }
                    float clusterScale = Mathf.Lerp(0.75f, 1.15f, Mathf.InverseLerp(0.24f, 0.85f, cluster));
                    float scale = Mathf.Lerp(0.68f, 1.25f, h3) * clusterScale;
                    var pos = new Vector3(wx, surfY - 0.05f, wz);
                    var rot = Quaternion.Euler(0f, h1 * 360f, 0f);
                    var scl = new Vector3(scale * Mathf.Lerp(0.90f, 1.24f, h2), scale, scale * Mathf.Lerp(0.90f, 1.24f, h2));
                    all.Add(Matrix4x4.TRS(pos, rot, scl));
                }
            }
            if (_farRadius > _radius + 1f && all.Count < _maxInstances)
            {
                int farCells = Mathf.CeilToInt(_farRadius / _farGridStep);
                int fBaseIx = Mathf.FloorToInt(center.x / _farGridStep);
                int fBaseIz = Mathf.FloorToInt(center.z / _farGridStep);
                for (int dz = -farCells; dz <= farCells && all.Count < _maxInstances; dz++)
                {
                    for (int dx = -farCells; dx <= farCells && all.Count < _maxInstances; dx++)
                    {
                        int ix = fBaseIx + dx;
                        int iz = fBaseIz + dz;
                        float h1 = Hash(ix, iz, 131 + seedOff);
                        float h2 = Hash(ix, iz, 179 + seedOff);
                        float h3 = Hash(ix, iz, 233 + seedOff);
                        float wx = (ix + h1 * 0.96f) * _farGridStep;
                        float wz = (iz + h2 * 0.96f) * _farGridStep;
                        float ox = wx - center.x;
                        float oz = wz - center.z;
                        float distSq = ox * ox + oz * oz;
                        if (distSq <= nearRSq || distSq > farRSq) continue;
                        float dist = Mathf.Sqrt(distSq);
                        float rimT = Mathf.InverseLerp(_farRadius * 0.82f, _farRadius, dist);
                        if (h3 < rimT * 0.85f) continue;
                        if (VoxelWorldManager.IsUnderwater(wx, wz)) continue;
                        if (VoxelWorldManager.IsSandyZone(wx, wz)) continue;
                        if (VoxelWorldManager.IsClayQuarryZone(wx, wz)) continue;
                        if (VoxelWorldManager.IsRockyRidgeZone(wx, wz)) continue;
                        float cluster = Mathf.PerlinNoise(wx * 0.14f + seedOff * 0.13f, wz * 0.14f - seedOff * 0.09f);
                        if (cluster < 0.24f) continue;
                        if (h3 < Mathf.Lerp(0.42f, 0.06f, Mathf.InverseLerp(0.24f, 0.72f, cluster))) continue;
                        float baseH = VoxelWorldManager.EvaluateTerrainHeight(wx, wz);
                        if (baseH < VoxelWorldManager.WaterLevelY + 0.55f) continue;
                        float surfY = baseH;
                        if (_voxelWorld.HasLoadedChunkAt(wx, baseH, wz))
                        {
                            surfY = _voxelWorld.SampleSurfaceY(wx, wz);
                            if (Mathf.Abs(surfY - baseH) > 0.24f) continue;
                        }
                        float clusterScale = Mathf.Lerp(0.85f, 1.20f, Mathf.InverseLerp(0.24f, 0.85f, cluster));
                        float scaleY = Mathf.Lerp(0.95f, 1.25f, h3) * clusterScale;
                        float scaleXZ = scaleY * Mathf.Lerp(1.18f, 1.42f, h2);
                        var pos = new Vector3(wx, surfY - 0.06f, wz);
                        var rot = Quaternion.Euler(0f, h1 * 360f, 0f);
                        all.Add(Matrix4x4.TRS(pos, rot, new Vector3(scaleXZ, scaleY, scaleXZ)));
                    }
                }
            }
            _totalInstances = all.Count;
            const int batchLimit = 1023;
            for (int i = 0; i < all.Count; i += batchLimit)
            {
                int count = Mathf.Min(batchLimit, all.Count - i);
                var arr = new Matrix4x4[count];
                all.CopyTo(i, arr, 0, count);
                _batches.Add(arr);
            }
        }
        private static float Hash(int x, int z, int seed)
        {
            unchecked
            {
                int n = x * 374761393 + z * 668265263 + seed * 1442695041;
                n = (n ^ (n >> 13)) * 1274126177;
                n = n ^ (n >> 16);
                return (n & 0x7fffffff) / 2147483647f;
            }
        }
    }
}
