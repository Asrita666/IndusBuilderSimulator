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
        public VoxelOp(Vector3 position, float radius, float strength, VoxelOpMode mode, VoxelMaterialType material)
        {
            Position = position;
            Radius = radius;
            Strength = strength;
            Mode = mode;
            Material = material;
        }
    }
}
