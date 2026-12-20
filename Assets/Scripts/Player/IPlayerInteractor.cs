using UnityEngine;
using IndusBuilder.VoxelWorld;
using IndusBuilder.Core;
using IndusBuilder.Building;
using IndusBuilder.Inventory;

namespace IndusBuilder.Player
{
    public enum PlayerToolType
    {
        DiggingStick = 0,
        BambooShovel = 1,
        ClayBasket = 2,
        ClayJug = 3,
        ResinTorch = 4,
        BambooTrough = 5,
        StoneAxe = 6,
        ClayBucket = 7,
        FlintAxe = 8,
        StonePickaxe = 9,
        PlasterTrowel = 10,
        BambooSpear = 11,
        IronAxe = 12,
        IronPickaxe = 13,
        IronSpear = 14
    }
    public enum ClayBasketMode
    {
        AddClay = 0,
        Plaster = 1
    }
    public enum ShovelDigMode
    {
        NaturalPit = 0,
        FlatCut = 1
    }
    public enum CrosshairTone
    {
        Neutral = 0,
        Allowed = 1,
        Blocked = 2,
        Interact = 3
    }
    public interface IPlayerInteractor
    {
        PlayerToolType ActiveTool { get; }
        ItemType ActiveItem { get; }
        ClayBasketMode BasketMode { get; }
        ShovelDigMode DigMode { get; }
        int RawClayCount { get; set; }
        float PlasterClayAmount { get; set; }
        float WaterInJug { get; set; }
        float MaxJugWater { get; }
        PlayerInventory Inventory { get; }
        VoxelWorldManager VoxelWorld { get; }
        TutorialManager Tutorial { get; }
        DynamicPoolVolume PoolVolume { get; }
        string ContextHint { get; set; }
        string HoverLabel { get; set; }
        CrosshairTone HoverTone { get; set; }
        Transform HandAnchor { get; }
        bool TryGetAimPoint(out RaycastHit hit, float maxDistance);
    }
}