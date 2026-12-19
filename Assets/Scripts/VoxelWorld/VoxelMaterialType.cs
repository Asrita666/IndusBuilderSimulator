namespace IndusBuilder.VoxelWorld
{
    public enum VoxelMaterialType : byte
    {
        Air = 0,
        Topsoil = 1,
        RawClay = 2,
        PlasteredClay = 3,
        FiredClay = 4,
        Bedrock = 5,
        Sand = 6
    }
    public enum VoxelOpMode : byte
    {
        Dig = 0,
        AddClay = 1,
        Plaster = 2,
        Fire = 3,
        DigFlatBox = 4
    }
}