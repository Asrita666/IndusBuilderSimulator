using System;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace IndusBuilder.VoxelWorld
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public class VoxelChunk : MonoBehaviour
    {
        public const int Size = 16;
        public const float VoxelSize = 0.25f;
        public const int Stride = Size + 1;
        public Vector3Int ChunkCoord { get; private set; }
        public int VertexCount { get; private set; }
        public int TriangleCount { get; private set; }
        public bool IsDirtyModified { get; set; }
        private NativeArray<float> _densities;
        private NativeArray<byte> _materials;
        private NativeArray<int> _edgeTable;
        private NativeArray<int> _triTable;
        private Mesh _mesh;
        private MeshFilter _meshFilter;
        private MeshCollider _meshCollider;
        private bool _initialized;
        public void Initialize(Vector3Int coord, Material terrainMaterial, NativeArray<int> edgeTable, NativeArray<int> triTable)
        {
            ChunkCoord = coord;
            _edgeTable = edgeTable;
            _triTable = triTable;
            int total = Stride * Stride * Stride;
            _densities = new NativeArray<float>(total, Allocator.Persistent);
            _materials = new NativeArray<byte>(total, Allocator.Persistent);
            _meshFilter = GetComponent<MeshFilter>();
            _meshCollider = GetComponent<MeshCollider>();
            var mr = GetComponent<MeshRenderer>();
            if (terrainMaterial != null) mr.sharedMaterial = terrainMaterial;
            _mesh = new Mesh();
            _mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            _meshFilter.sharedMesh = _mesh;
            _initialized = true;
        }
        public int GetIndex(int x, int y, int z)
        {
            return x + Stride * (y + Stride * z);
        }
        public float GetDensity(int x, int y, int z)
        {
            return _densities[GetIndex(x, y, z)];
        }
        public void SetVoxel(int x, int y, int z, float density, VoxelMaterialType material)
        {
            int idx = GetIndex(x, y, z);
            _densities[idx] = density;
            _materials[idx] = (byte)material;
        }
        public VoxelMaterialType GetMaterial(int x, int y, int z)
        {
            return (VoxelMaterialType)_materials[GetIndex(x, y, z)];
        }
        public void CopyData(out float[] densities, out byte[] materials)
        {
            densities = _densities.ToArray();
            materials = _materials.ToArray();
        }
        public void LoadData(float[] densities, byte[] materials)
        {
            if (!_initialized || densities == null || materials == null) return;
            if (densities.Length != _densities.Length || materials.Length != _materials.Length) return;
            _densities.CopyFrom(densities);
            _materials.CopyFrom(materials);
            IsDirtyModified = true;
        }
        public void RebuildMesh()
        {
            if (!_initialized) return;
            var verts = new NativeList<float3>(4096, Allocator.TempJob);
            var norms = new NativeList<float3>(4096, Allocator.TempJob);
            var cols = new NativeList<Color32>(4096, Allocator.TempJob);
            var uvs = new NativeList<float2>(4096, Allocator.TempJob);
            var inds = new NativeList<int>(4096, Allocator.TempJob);
            var job = new MarchingCubesJob
            {
                Size = Size,
                VoxelSize = VoxelSize,
                IsoLevel = 0f,
                Densities = _densities,
                Materials = _materials,
                EdgeTable = _edgeTable,
                TriTable = _triTable,
                Vertices = verts,
                Normals = norms,
                Colors = cols,
                Uvs = uvs,
                Indices = inds
            };
            job.Schedule().Complete();
            _mesh.Clear();
            VertexCount = verts.Length;
            TriangleCount = inds.Length / 3;
            if (verts.Length >= 3 && inds.Length >= 3)
            {
                _mesh.SetVertices(verts.AsArray());
                _mesh.SetNormals(norms.AsArray());
                _mesh.SetColors(cols.AsArray());
                _mesh.SetUVs(0, uvs.AsArray());
                _mesh.SetIndices(inds.AsArray(), MeshTopology.Triangles, 0);
                _mesh.RecalculateBounds();
                _meshCollider.sharedMesh = null;
                if (_mesh.bounds.size.sqrMagnitude > 1e-6f) _meshCollider.sharedMesh = _mesh;
            }
            else
            {
                _meshCollider.sharedMesh = null;
            }
            verts.Dispose();
            norms.Dispose();
            cols.Dispose();
            uvs.Dispose();
            inds.Dispose();
        }
        private void OnDestroy()
        {
            if (_densities.IsCreated) _densities.Dispose();
            if (_materials.IsCreated) _materials.Dispose();
            if (_mesh != null)
            {
                if (Application.isPlaying) Destroy(_mesh);
                else DestroyImmediate(_mesh);
            }
        }
    }
}