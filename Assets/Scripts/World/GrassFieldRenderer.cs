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
        [SerializeField] private float _radius = 36f;
        [SerializeField] private float _gridStep = 0.44f;
        [SerializeField] private float _rebuildMoveThreshold = 3.5f;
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
                _radius = 22f;
                _gridStep = 0.68f;
            }
            else if (_qualityLevel == 2)
            {
                _radius = 32f;
                _gridStep = 0.48f;
            }
            else
            {
                _radius = 40f;
                _gridStep = 0.40f;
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
                worldBounds = new Bounds(center, Vector3.one * (_radius * 2.5f + 24f)),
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
            var all = new List<Matrix4x4>(4096);
            int halfCells = Mathf.CeilToInt(_radius / _gridStep);
            int baseIx = Mathf.FloorToInt(center.x / _gridStep);
            int baseIz = Mathf.FloorToInt(center.z / _gridStep);
            float rSq = _radius * _radius;
            int seedOff = VoxelWorldManager.ActiveWorldSeed & 1023;
            for (int dz = -halfCells; dz <= halfCells; dz++)
            {
                for (int dx = -halfCells; dx <= halfCells; dx++)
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
                    if (ox * ox + oz * oz > rSq) continue;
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
                    float surfY = _voxelWorld.SampleSurfaceY(wx, wz);
                    if (Mathf.Abs(surfY - baseH) > 0.24f) continue;
                    if (_voxelWorld.SampleDensity(new Vector3(wx, surfY - 0.14f, wz)) <= 0f) continue;
                    float clusterScale = Mathf.Lerp(0.75f, 1.15f, Mathf.InverseLerp(0.24f, 0.85f, cluster));
                    float scale = Mathf.Lerp(0.68f, 1.25f, h3) * clusterScale;
                    var pos = new Vector3(wx, surfY - 0.05f, wz);
                    var rot = Quaternion.Euler(0f, h1 * 360f, 0f);
                    var scl = new Vector3(scale * Mathf.Lerp(0.90f, 1.24f, h2), scale, scale * Mathf.Lerp(0.90f, 1.24f, h2));
                    all.Add(Matrix4x4.TRS(pos, rot, scl));
                    if (all.Count >= 9500) break;
                }
                if (all.Count >= 9500) break;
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
