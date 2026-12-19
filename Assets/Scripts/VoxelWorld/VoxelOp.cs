using System;
using UnityEngine;

namespace IndusBuilder.VoxelWorld
{
    [Serializable]
    public struct VoxelOp
    {
        public Vector3 Position;
        public float Radius;
        public float Strength;
        public VoxelOpMode Mode;
        public VoxelMaterialType Material;
        public Vector3 BoxHalfExtents;
        public float YawDeg;
        public VoxelOp(Vector3 position, float radius, float strength, VoxelOpMode mode, VoxelMaterialType material)
        {
            Position = position;
            Radius = radius;
            Strength = strength;
            Mode = mode;
            Material = material;
            BoxHalfExtents = new Vector3(radius, radius * 0.5f, radius);
            YawDeg = 0f;
        }
        public VoxelOp(Vector3 position, Vector3 boxHalfExtents, float yawDeg, float strength, VoxelOpMode mode, VoxelMaterialType material)
        {
            Position = position;
            Radius = Mathf.Max(boxHalfExtents.x, Mathf.Max(boxHalfExtents.y, boxHalfExtents.z));
            Strength = strength;
            Mode = mode;
            Material = material;
            BoxHalfExtents = boxHalfExtents;
            YawDeg = yawDeg;
        }
    }
}
