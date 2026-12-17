using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace IndusBuilder.VoxelWorld
{
    [BurstCompile]
    public struct MarchingCubesJob : IJob
    {
        public int Size;
        public float VoxelSize;
        public float IsoLevel;
        [ReadOnly] public NativeArray<float> Densities;
        [ReadOnly] public NativeArray<byte> Materials;
        [ReadOnly] public NativeArray<int> EdgeTable;
        [ReadOnly] public NativeArray<int> TriTable;
        public NativeList<float3> Vertices;
        public NativeList<float3> Normals;
        public NativeList<Color32> Colors;
        public NativeList<float2> Uvs;
        public NativeList<int> Indices;
        private int Index(int x, int y, int z)
        {
            int stride = Size + 1;
            return x + stride * (y + stride * z);
        }
        private float3 SampleGradient(int x, int y, int z)
        {
            int maxIdx = Size;
            float dx = Densities[Index(math.min(x + 1, maxIdx), y, z)] - Densities[Index(math.max(x - 1, 0), y, z)];
            float dy = Densities[Index(x, math.min(y + 1, maxIdx), z)] - Densities[Index(x, math.max(y - 1, 0), z)];
            float dz = Densities[Index(x, y, math.min(z + 1, maxIdx))] - Densities[Index(x, y, math.max(z - 1, 0))];
            float3 g = new float3(-dx, -dy, -dz);
            float lenSq = math.lengthsq(g);
            return lenSq > 1e-8f ? g * math.rsqrt(lenSq) : new float3(0f, 1f, 0f);
        }
        private float3 Interp(float3 p1, float3 p2, float v1, float v2)
        {
            if (math.abs(IsoLevel - v1) < 0.00001f) return p1;
            if (math.abs(IsoLevel - v2) < 0.00001f) return p2;
            if (math.abs(v1 - v2) < 0.00001f) return p1;
            float t = (IsoLevel - v1) / (v2 - v1);
            return p1 + t * (p2 - p1);
        }
        private float3 InterpNormal(float3 n1, float3 n2, float v1, float v2)
        {
            float t = math.abs(v1 - v2) < 0.00001f ? 0.5f : math.saturate((IsoLevel - v1) / (v2 - v1));
            float3 n = math.lerp(n1, n2, t);
            float lenSq = math.lengthsq(n);
            return lenSq > 1e-8f ? n * math.rsqrt(lenSq) : new float3(0f, 1f, 0f);
        }
        private static void MatToWeights(byte m, out float4 colW, out float2 uvW)
        {
            colW = float4.zero;
            uvW = float2.zero;
            switch (m)
            {
                case (byte)VoxelMaterialType.Topsoil:
                    colW = new float4(1f, 0f, 0f, 0f);
                    break;
                case (byte)VoxelMaterialType.RawClay:
                    colW = new float4(0f, 1f, 0f, 0f);
                    break;
                case (byte)VoxelMaterialType.PlasteredClay:
                    colW = new float4(0f, 0f, 1f, 0f);
                    break;
                case (byte)VoxelMaterialType.FiredClay:
                    colW = new float4(0f, 0f, 0f, 1f);
                    break;
                case (byte)VoxelMaterialType.Sand:
                    uvW = new float2(1f, 0f);
                    break;
                case (byte)VoxelMaterialType.Bedrock:
                    uvW = new float2(0f, 1f);
                    break;
                default:
                    colW = new float4(0f, 1f, 0f, 0f);
                    break;
            }
        }
        private void PickEdgeWeights(byte m1, byte m2, float v1, float v2, out Color32 colOut, out float2 uvOut)
        {
            bool a1 = m1 == (byte)VoxelMaterialType.Air;
            bool a2 = m2 == (byte)VoxelMaterialType.Air;
            float4 cw;
            float2 uw;
            if (!a1 && !a2)
            {
                float t = math.abs(v1 - v2) < 0.00001f ? 0.5f : math.saturate((IsoLevel - v1) / (v2 - v1));
                MatToWeights(m1, out float4 c1, out float2 u1);
                MatToWeights(m2, out float4 c2, out float2 u2);
                cw = math.lerp(c1, c2, t);
                uw = math.lerp(u1, u2, t);
            }
            else
            {
                byte m = !a1 ? m1 : (!a2 ? m2 : (byte)VoxelMaterialType.RawClay);
                MatToWeights(m, out cw, out uw);
            }
            colOut = new Color32(
                (byte)math.clamp((int)math.round(cw.x * 255f), 0, 255),
                (byte)math.clamp((int)math.round(cw.y * 255f), 0, 255),
                (byte)math.clamp((int)math.round(cw.z * 255f), 0, 255),
                (byte)math.clamp((int)math.round(cw.w * 255f), 0, 255));
            uvOut = uw;
        }
        public void Execute()
        {
            var cubePos = new NativeArray<float3>(8, Allocator.Temp);
            var cubeVal = new NativeArray<float>(8, Allocator.Temp);
            var cubeNorm = new NativeArray<float3>(8, Allocator.Temp);
            var cubeMat = new NativeArray<byte>(8, Allocator.Temp);
            var vertPos = new NativeArray<float3>(12, Allocator.Temp);
            var vertNorm = new NativeArray<float3>(12, Allocator.Temp);
            var vertCol = new NativeArray<Color32>(12, Allocator.Temp);
            var vertUv = new NativeArray<float2>(12, Allocator.Temp);
            for (int z = 0; z < Size; z++)
            {
                for (int y = 0; y < Size; y++)
                {
                    for (int x = 0; x < Size; x++)
                    {
                        int i0 = Index(x, y, z);
                        int i1 = Index(x + 1, y, z);
                        int i2 = Index(x + 1, y, z + 1);
                        int i3 = Index(x, y, z + 1);
                        int i4 = Index(x, y + 1, z);
                        int i5 = Index(x + 1, y + 1, z);
                        int i6 = Index(x + 1, y + 1, z + 1);
                        int i7 = Index(x, y + 1, z + 1);
                        cubeVal[0] = Densities[i0]; cubeVal[1] = Densities[i1];
                        cubeVal[2] = Densities[i2]; cubeVal[3] = Densities[i3];
                        cubeVal[4] = Densities[i4]; cubeVal[5] = Densities[i5];
                        cubeVal[6] = Densities[i6]; cubeVal[7] = Densities[i7];
                        int cubeIndex = 0;
                        if (cubeVal[0] > IsoLevel) cubeIndex |= 1;
                        if (cubeVal[1] > IsoLevel) cubeIndex |= 2;
                        if (cubeVal[2] > IsoLevel) cubeIndex |= 4;
                        if (cubeVal[3] > IsoLevel) cubeIndex |= 8;
                        if (cubeVal[4] > IsoLevel) cubeIndex |= 16;
                        if (cubeVal[5] > IsoLevel) cubeIndex |= 32;
                        if (cubeVal[6] > IsoLevel) cubeIndex |= 64;
                        if (cubeVal[7] > IsoLevel) cubeIndex |= 128;
                        int edgeMask = EdgeTable[cubeIndex];
                        if (edgeMask == 0) continue;
                        cubePos[0] = new float3(x, y, z) * VoxelSize;
                        cubePos[1] = new float3(x + 1, y, z) * VoxelSize;
                        cubePos[2] = new float3(x + 1, y, z + 1) * VoxelSize;
                        cubePos[3] = new float3(x, y, z + 1) * VoxelSize;
                        cubePos[4] = new float3(x, y + 1, z) * VoxelSize;
                        cubePos[5] = new float3(x + 1, y + 1, z) * VoxelSize;
                        cubePos[6] = new float3(x + 1, y + 1, z + 1) * VoxelSize;
                        cubePos[7] = new float3(x, y + 1, z + 1) * VoxelSize;
                        cubeNorm[0] = SampleGradient(x, y, z);
                        cubeNorm[1] = SampleGradient(x + 1, y, z);
                        cubeNorm[2] = SampleGradient(x + 1, y, z + 1);
                        cubeNorm[3] = SampleGradient(x, y, z + 1);
                        cubeNorm[4] = SampleGradient(x, y + 1, z);
                        cubeNorm[5] = SampleGradient(x + 1, y + 1, z);
                        cubeNorm[6] = SampleGradient(x + 1, y + 1, z + 1);
                        cubeNorm[7] = SampleGradient(x, y + 1, z + 1);
                        cubeMat[0] = Materials[i0]; cubeMat[1] = Materials[i1];
                        cubeMat[2] = Materials[i2]; cubeMat[3] = Materials[i3];
                        cubeMat[4] = Materials[i4]; cubeMat[5] = Materials[i5];
                        cubeMat[6] = Materials[i6]; cubeMat[7] = Materials[i7];
                        if ((edgeMask & 1) != 0) { vertPos[0] = Interp(cubePos[0], cubePos[1], cubeVal[0], cubeVal[1]); vertNorm[0] = InterpNormal(cubeNorm[0], cubeNorm[1], cubeVal[0], cubeVal[1]); PickEdgeWeights(cubeMat[0], cubeMat[1], cubeVal[0], cubeVal[1], out var c0, out var u0); vertCol[0] = c0; vertUv[0] = u0; }
                        if ((edgeMask & 2) != 0) { vertPos[1] = Interp(cubePos[1], cubePos[2], cubeVal[1], cubeVal[2]); vertNorm[1] = InterpNormal(cubeNorm[1], cubeNorm[2], cubeVal[1], cubeVal[2]); PickEdgeWeights(cubeMat[1], cubeMat[2], cubeVal[1], cubeVal[2], out var c1, out var u1); vertCol[1] = c1; vertUv[1] = u1; }
                        if ((edgeMask & 4) != 0) { vertPos[2] = Interp(cubePos[2], cubePos[3], cubeVal[2], cubeVal[3]); vertNorm[2] = InterpNormal(cubeNorm[2], cubeNorm[3], cubeVal[2], cubeVal[3]); PickEdgeWeights(cubeMat[2], cubeMat[3], cubeVal[2], cubeVal[3], out var c2, out var u2); vertCol[2] = c2; vertUv[2] = u2; }
                        if ((edgeMask & 8) != 0) { vertPos[3] = Interp(cubePos[3], cubePos[0], cubeVal[3], cubeVal[0]); vertNorm[3] = InterpNormal(cubeNorm[3], cubeNorm[0], cubeVal[3], cubeVal[0]); PickEdgeWeights(cubeMat[3], cubeMat[0], cubeVal[3], cubeVal[0], out var c3, out var u3); vertCol[3] = c3; vertUv[3] = u3; }
                        if ((edgeMask & 16) != 0) { vertPos[4] = Interp(cubePos[4], cubePos[5], cubeVal[4], cubeVal[5]); vertNorm[4] = InterpNormal(cubeNorm[4], cubeNorm[5], cubeVal[4], cubeVal[5]); PickEdgeWeights(cubeMat[4], cubeMat[5], cubeVal[4], cubeVal[5], out var c4, out var u4); vertCol[4] = c4; vertUv[4] = u4; }
                        if ((edgeMask & 32) != 0) { vertPos[5] = Interp(cubePos[5], cubePos[6], cubeVal[5], cubeVal[6]); vertNorm[5] = InterpNormal(cubeNorm[5], cubeNorm[6], cubeVal[5], cubeVal[6]); PickEdgeWeights(cubeMat[5], cubeMat[6], cubeVal[5], cubeVal[6], out var c5, out var u5); vertCol[5] = c5; vertUv[5] = u5; }
                        if ((edgeMask & 64) != 0) { vertPos[6] = Interp(cubePos[6], cubePos[7], cubeVal[6], cubeVal[7]); vertNorm[6] = InterpNormal(cubeNorm[6], cubeNorm[7], cubeVal[6], cubeVal[7]); PickEdgeWeights(cubeMat[6], cubeMat[7], cubeVal[6], cubeVal[7], out var c6, out var u6); vertCol[6] = c6; vertUv[6] = u6; }
                        if ((edgeMask & 128) != 0) { vertPos[7] = Interp(cubePos[7], cubePos[4], cubeVal[7], cubeVal[4]); vertNorm[7] = InterpNormal(cubeNorm[7], cubeNorm[4], cubeVal[7], cubeVal[4]); PickEdgeWeights(cubeMat[7], cubeMat[4], cubeVal[7], cubeVal[4], out var c7, out var u7); vertCol[7] = c7; vertUv[7] = u7; }
                        if ((edgeMask & 256) != 0) { vertPos[8] = Interp(cubePos[0], cubePos[4], cubeVal[0], cubeVal[4]); vertNorm[8] = InterpNormal(cubeNorm[0], cubeNorm[4], cubeVal[0], cubeVal[4]); PickEdgeWeights(cubeMat[0], cubeMat[4], cubeVal[0], cubeVal[4], out var c8, out var u8); vertCol[8] = c8; vertUv[8] = u8; }
                        if ((edgeMask & 512) != 0) { vertPos[9] = Interp(cubePos[1], cubePos[5], cubeVal[1], cubeVal[5]); vertNorm[9] = InterpNormal(cubeNorm[1], cubeNorm[5], cubeVal[1], cubeVal[5]); PickEdgeWeights(cubeMat[1], cubeMat[5], cubeVal[1], cubeVal[5], out var c9, out var u9); vertCol[9] = c9; vertUv[9] = u9; }
                        if ((edgeMask & 1024) != 0) { vertPos[10] = Interp(cubePos[2], cubePos[6], cubeVal[2], cubeVal[6]); vertNorm[10] = InterpNormal(cubeNorm[2], cubeNorm[6], cubeVal[2], cubeVal[6]); PickEdgeWeights(cubeMat[2], cubeMat[6], cubeVal[2], cubeVal[6], out var c10, out var u10); vertCol[10] = c10; vertUv[10] = u10; }
                        if ((edgeMask & 2048) != 0) { vertPos[11] = Interp(cubePos[3], cubePos[7], cubeVal[3], cubeVal[7]); vertNorm[11] = InterpNormal(cubeNorm[3], cubeNorm[7], cubeVal[3], cubeVal[7]); PickEdgeWeights(cubeMat[3], cubeMat[7], cubeVal[3], cubeVal[7], out var c11, out var u11); vertCol[11] = c11; vertUv[11] = u11; }
                        int triBase = cubeIndex * 16;
                        for (int t = 0; t < 16; t += 3)
                        {
                            int e0 = TriTable[triBase + t];
                            if (e0 == -1) break;
                            int e1 = TriTable[triBase + t + 1];
                            int e2 = TriTable[triBase + t + 2];
                            float3 p0 = vertPos[e0];
                            float3 p1 = vertPos[e1];
                            float3 p2 = vertPos[e2];
                            if (math.lengthsq(math.cross(p1 - p0, p2 - p0)) < 1e-10f) continue;
                            int baseVert = Vertices.Length;
                            Vertices.Add(p0);
                            Vertices.Add(p1);
                            Vertices.Add(p2);
                            Normals.Add(vertNorm[e0]);
                            Normals.Add(vertNorm[e1]);
                            Normals.Add(vertNorm[e2]);
                            Colors.Add(vertCol[e0]);
                            Colors.Add(vertCol[e1]);
                            Colors.Add(vertCol[e2]);
                            Uvs.Add(vertUv[e0]);
                            Uvs.Add(vertUv[e1]);
                            Uvs.Add(vertUv[e2]);
                            Indices.Add(baseVert);
                            Indices.Add(baseVert + 1);
                            Indices.Add(baseVert + 2);
                        }
                    }
                }
            }
            cubePos.Dispose();
            cubeVal.Dispose();
            cubeNorm.Dispose();
            cubeMat.Dispose();
            vertPos.Dispose();
            vertNorm.Dispose();
            vertCol.Dispose();
            vertUv.Dispose();
        }
    }
}