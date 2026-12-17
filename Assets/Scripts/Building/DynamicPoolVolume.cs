using System.Collections.Generic;
using UnityEngine;
using IndusBuilder.Core;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.Building
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class DynamicPoolVolume : MonoBehaviour
    {
        [SerializeField] private VoxelWorldManager _voxelWorld;
        [SerializeField] private TutorialManager _tutorial;
        [SerializeField] private float _cellStep = 0.25f;
        [SerializeField] private int _maxFloodCells = 3600;
        [SerializeField] private float _seepageRatePerSec = 0.16f;
        private float _storedWaterVolume;
        private float _currentWaterY;
        private float _watertightRatio;
        private Vector3 _lastOrigin;
        private bool _hasOrigin;
        private Mesh _waterMesh;
        private MeshFilter _meshFilter;
        private float _rebuildTimer;
        private float _fillHoldTimer;
        private readonly HashSet<Vector2Int> _floodedCellsSet = new HashSet<Vector2Int>();
        public float WaterLevel => _currentWaterY;
        public float StoredWaterVolume => _storedWaterVolume;
        public float WatertightRatio => _watertightRatio;
        public int WaterSurfaceCells { get; private set; }
        public bool IsOverflowing { get; private set; }
        public bool IsFilling => _fillHoldTimer > 0f;
        public void Configure(VoxelWorldManager voxelWorld, Material waterMaterial, TutorialManager tutorial = null)
        {
            _voxelWorld = voxelWorld;
            _tutorial = tutorial;
            var mr = GetComponent<MeshRenderer>();
            if (waterMaterial != null) mr.sharedMaterial = waterMaterial;
        }
        private void Awake()
        {
            _meshFilter = GetComponent<MeshFilter>();
            _waterMesh = new Mesh();
            _meshFilter.sharedMesh = _waterMesh;
        }
        public bool IsPointInWater(Vector3 worldPos)
        {
            if (Mathf.Abs(worldPos.z - VoxelWorldManager.EvaluateCreekCenterZ(worldPos.x)) < 1.35f && worldPos.y <= 2.25f && worldPos.y >= 1.2f)
            {
                return true;
            }
            if (!_hasOrigin || WaterSurfaceCells == 0 || worldPos.y > _currentWaterY + 0.15f) return false;
            var cell = new Vector2Int(Mathf.RoundToInt(worldPos.x / _cellStep), Mathf.RoundToInt(worldPos.z / _cellStep));
            return _floodedCellsSet.Contains(cell);
        }
        public void InjectWater(Vector3 worldPos, float volumeAmount)
        {
            if (_voxelWorld == null || volumeAmount <= 0f) return;
            _fillHoldTimer = 0.4f;
            Vector3 probe = worldPos;
            probe.y = Mathf.Min(probe.y, _voxelWorld.SampleSurfaceY(probe.x, probe.z) + 0.1f);
            for (float y = probe.y; y >= VoxelWorldManager.EvaluateTerrainHeight(worldPos.x, worldPos.z) - 4.3f; y -= _cellStep)
            {
                Vector3 test = new Vector3(worldPos.x, y, worldPos.z);
                if (_voxelWorld.SampleDensity(test) > 0f)
                {
                    probe = test + Vector3.up * _cellStep;
                    break;
                }
            }
            if (!_hasOrigin)
            {
                _lastOrigin = probe;
                _currentWaterY = probe.y;
                _hasOrigin = true;
            }
            else if (probe.y < _lastOrigin.y)
            {
                _lastOrigin = probe;
            }
            float surfaceArea = Mathf.Max(WaterSurfaceCells * _cellStep * _cellStep, 0.35f);
            float levelDelta = volumeAmount / surfaceArea;
            _storedWaterVolume += volumeAmount;
            if (!IsOverflowing) _currentWaterY += levelDelta * 0.45f;
            RebuildWaterSurface();
        }
        private void Update()
        {
            if (_fillHoldTimer > 0f) _fillHoldTimer = Mathf.Max(0f, _fillHoldTimer - Time.deltaTime);
            if (!_hasOrigin || _storedWaterVolume <= 0.001f) return;
            if (_watertightRatio < 0.7f)
            {
                float loss = _seepageRatePerSec * (1f - _watertightRatio) * Time.deltaTime;
                _storedWaterVolume = Mathf.Max(0f, _storedWaterVolume - loss);
                _currentWaterY = Mathf.Max(_lastOrigin.y, _currentWaterY - loss * 0.18f);
                _rebuildTimer += Time.deltaTime;
                if (_rebuildTimer >= 0.25f)
                {
                    _rebuildTimer = 0f;
                    RebuildWaterSurface();
                }
            }
        }
        public void RebuildWaterSurface()
        {
            if (_voxelWorld == null || !_hasOrigin) return;
            float baseFloorY = _lastOrigin.y;
            float rimLimitY = VoxelWorldManager.EvaluateValleyHeight(_lastOrigin.x, _lastOrigin.z) - 0.06f;
            float volEstY = baseFloorY + Mathf.Sqrt(_storedWaterVolume) * 0.28f;
            float targetY = Mathf.Min(rimLimitY, Mathf.Max(_currentWaterY, volEstY));
            _currentWaterY = targetY;
            var startCell = new Vector2Int(
                Mathf.RoundToInt(_lastOrigin.x / _cellStep),
                Mathf.RoundToInt(_lastOrigin.z / _cellStep));
            var visited = new HashSet<Vector2Int>();
            var flooded = new List<Vector2Int>();
            var queue = new Queue<Vector2Int>();
            if (_voxelWorld.SampleDensity(new Vector3(startCell.x * _cellStep, targetY, startCell.y * _cellStep)) <= 0f)
            {
                visited.Add(startCell);
                queue.Enqueue(startCell);
            }
            int sealedSamples = 0;
            int totalWallSamples = 0;
            bool hitOpenEdge = false;
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (queue.Count > 0 && flooded.Count < _maxFloodCells)
            {
                var c = queue.Dequeue();
                flooded.Add(c);
                Vector3 wp = new Vector3(c.x * _cellStep, targetY, c.y * _cellStep);
                Vector3 below = wp - Vector3.up * (_cellStep * 1.2f);
                var floorMat = _voxelWorld.GetMaterialAt(below);
                if (floorMat != VoxelMaterialType.Air)
                {
                    totalWallSamples++;
                    if (floorMat == VoxelMaterialType.PlasteredClay || floorMat == VoxelMaterialType.FiredClay) sealedSamples++;
                }
                for (int i = 0; i < 4; i++)
                {
                    var n = c + dirs[i];
                    if (visited.Contains(n)) continue;
                    visited.Add(n);
                    Vector3 nwp = new Vector3(n.x * _cellStep, targetY, n.y * _cellStep);
                    if (_voxelWorld.SampleDensity(nwp) <= 0f)
                    {
                        float naturalGround = VoxelWorldManager.EvaluateValleyHeight(nwp.x, nwp.z);
                        if (targetY < naturalGround - 0.04f)
                        {
                            queue.Enqueue(n);
                        }
                        else
                        {
                            hitOpenEdge = true;
                        }
                    }
                    else
                    {
                        totalWallSamples++;
                        var wallMat = _voxelWorld.GetMaterialAt(nwp);
                        if (wallMat == VoxelMaterialType.PlasteredClay || wallMat == VoxelMaterialType.FiredClay) sealedSamples++;
                    }
                }
            }
            IsOverflowing = hitOpenEdge || flooded.Count >= _maxFloodCells;
            _watertightRatio = totalWallSamples > 0 ? (float)sealedSamples / totalWallSamples : 0f;
            WaterSurfaceCells = flooded.Count;
            _floodedCellsSet.Clear();
            for (int i = 0; i < flooded.Count; i++) _floodedCellsSet.Add(flooded[i]);
            BuildMeshFromCells(flooded, targetY);
            if (_tutorial != null && WaterSurfaceCells > 0) _tutorial.NotifyPoolUpdated(WaterSurfaceCells);
        }
        private void BuildMeshFromCells(List<Vector2Int> cells, float y)
        {
            _waterMesh.Clear();
            if (cells.Count == 0) return;
            float half = _cellStep * 0.52f;
            var verts = new Vector3[cells.Count * 4];
            var norms = new Vector3[cells.Count * 4];
            var tris = new int[cells.Count * 6];
            for (int i = 0; i < cells.Count; i++)
            {
                float cx = cells[i].x * _cellStep;
                float cz = cells[i].y * _cellStep;
                int v = i * 4;
                verts[v] = new Vector3(cx - half, y, cz - half);
                verts[v + 1] = new Vector3(cx - half, y, cz + half);
                verts[v + 2] = new Vector3(cx + half, y, cz + half);
                verts[v + 3] = new Vector3(cx + half, y, cz - half);
                norms[v] = Vector3.up;
                norms[v + 1] = Vector3.up;
                norms[v + 2] = Vector3.up;
                norms[v + 3] = Vector3.up;
                int t = i * 6;
                tris[t] = v;
                tris[t + 1] = v + 1;
                tris[t + 2] = v + 2;
                tris[t + 3] = v;
                tris[t + 4] = v + 2;
                tris[t + 5] = v + 3;
            }
            _waterMesh.SetVertices(verts);
            _waterMesh.SetNormals(norms);
            _waterMesh.SetTriangles(tris, 0);
            _waterMesh.RecalculateBounds();
        }
        private void OnDestroy()
        {
            if (_waterMesh != null) Destroy(_waterMesh);
        }
    }
}
