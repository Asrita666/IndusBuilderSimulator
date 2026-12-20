using System;
using System.Collections.Generic;
using UnityEngine;

namespace IndusBuilder.Inventory
{
    public enum ItemType
    {
        None = 0,
        DiggingStick = 1,
        BambooShovel = 2,
        StoneAxe = 3,
        ClayBasket = 4,
        ClayJug = 5,
        ResinTorch = 6,
        BambooTrough = 7,
        Dirt = 8,
        RawClay = 9,
        Sand = 10,
        PlasterMix = 11,
        BambooWood = 12,
        Stone = 13,
        ClothLeafHat = 14,
        ClothFiberVest = 15,
        ClothWraps = 16,
        ClothSandals = 17,
        ClothBambooPack = 18,
        Stick = 19,
        PlantFiber = 20,
        TimberLog = 21,
        PalmLeaf = 22,
        ClayMoldBrick = 23,
        ClayMoldBlock = 24,
        ClayBrick = 25,
        ClayWallBlock = 26,
        ClaySlab = 27,
        ClayStairs = 28,
        ClayPillar = 29,
        ClayArch = 30,
        ClayBucket = 31,
        StickFrameWall = 32,
        StickFrameRoof = 33,
        Flint = 34,
        TreeResin = 35,
        Straw = 36,
        Limestone = 37,
        Quicklime = 38,
        LimePlaster = 39,
        Charcoal = 40,
        Rope = 41,
        FlintAxe = 42,
        StonePickaxe = 43,
        PlasterTrowel = 44,
        BambooSpear = 45,
        Workbench = 46,
        Campfire = 47,
        ClayKiln = 48,
        StorageChest = 49,
        ThatchRoof = 50,
        WoodBeam = 51,
        WindowWall = 52,
        BambooDoor = 53,
        LeafBedroll = 54,
        Coconut = 55,
        TropicalBerry = 56,
        ForestMushroom = 57,
        RawMeat = 58,
        CookedMeat = 59,
        AnimalHide = 60,
        RawFish = 61,
        CookedFish = 62,
        ClothHideCoat = 63,
        IronOre = 64,
        SulfurOre = 65,
        IronIngot = 66,
        SulfurPowder = 67,
        IronAxe = 68,
        IronPickaxe = 69,
        IronSpear = 70,
        ClothDesertTurban = 71,
        ClothFurHood = 72,
        ClothIronHelm = 73,
        ClothBambooArmor = 74,
        ClothIronCuirass = 75,
        ClothHidePants = 76,
        ClothIronGreaves = 77,
        ClothFurBoots = 78,
        ClothIronBoots = 79,
        ClothHidePack = 80
    }
    public enum EquipSlotType
    {
        None = -1,
        Head = 0,
        Torso = 1,
        Legs = 2,
        Feet = 3,
        Back = 4
    }
    [Serializable]
    public struct ItemSlotData
    {
        public ItemType Item;
        public int Count;
        public float Fill01;
        public float Durability;
        public bool IsEmpty => Item == ItemType.None || Count <= 0;
        public void Clear()
        {
            Item = ItemType.None;
            Count = 0;
            Fill01 = 0f;
            Durability = 0f;
        }
    }
    [Serializable]
    public struct ItemVisualEntry
    {
        public ItemType Type;
        public Sprite Icon;
        public GameObject DropPrefab;
    }
    public sealed class ItemDefinition
    {
        public ItemType Type;
        public string DisplayName;
        public string Description;
        public int MaxStack;
        public EquipSlotType EquipSlot;
        public float Armor;
        public float Warmth;
        public float MaxDurability;
        public bool IsTool;
    }
    public sealed class CraftRecipe
    {
        public string Title;
        public string Category;
        public float CraftTime;
        public ItemType OutputItem;
        public int OutputCount;
        public ItemType Req1;
        public int Req1Count;
        public ItemType Req2;
        public int Req2Count;
        public bool RequiresWorkbench;
    }
    public static class ItemRegistry
    {
        private static readonly Dictionary<ItemType, ItemDefinition> Defs = new Dictionary<ItemType, ItemDefinition>();
        private static readonly Dictionary<ItemType, Sprite> Icons = new Dictionary<ItemType, Sprite>();
        private static readonly Dictionary<ItemType, GameObject> Prefabs = new Dictionary<ItemType, GameObject>();
        public static readonly CraftRecipe[] Recipes =
        {
            new CraftRecipe { Title = "Палка-копалка", Category = "Инструменты", CraftTime = 2.0f, OutputItem = ItemType.DiggingStick, OutputCount = 1, Req1 = ItemType.Stick, Req1Count = 1, Req2 = ItemType.PlantFiber, Req2Count = 1 },
            new CraftRecipe { Title = "Каменный топор", Category = "Инструменты", CraftTime = 3.5f, OutputItem = ItemType.StoneAxe, OutputCount = 1, Req1 = ItemType.Stick, Req1Count = 1, Req2 = ItemType.Stone, Req2Count = 2 },
            new CraftRecipe { Title = "Бамбуковая лопата", Category = "Инструменты", CraftTime = 3.0f, OutputItem = ItemType.BambooShovel, OutputCount = 1, Req1 = ItemType.BambooWood, Req1Count = 1, Req2 = ItemType.PlantFiber, Req2Count = 2 },
            new CraftRecipe { Title = "Корзина строителя", Category = "Инструменты", CraftTime = 3.0f, OutputItem = ItemType.ClayBasket, OutputCount = 1, Req1 = ItemType.PlantFiber, Req1Count = 3, Req2 = ItemType.BambooWood, Req2Count = 1 },
            new CraftRecipe { Title = "Глиняный кувшин", Category = "Инструменты", CraftTime = 2.5f, OutputItem = ItemType.ClayJug, OutputCount = 1, Req1 = ItemType.RawClay, Req1Count = 3, Req2 = ItemType.None, Req2Count = 0 },
            new CraftRecipe { Title = "Ведро для глины", Category = "Инструменты", CraftTime = 2.0f, OutputItem = ItemType.ClayBucket, OutputCount = 1, Req1 = ItemType.BambooWood, Req1Count = 2, Req2 = ItemType.PlantFiber, Req2Count = 2 },
            new CraftRecipe { Title = "Факел из волокон", Category = "Инструменты", CraftTime = 2.0f, OutputItem = ItemType.ResinTorch, OutputCount = 1, Req1 = ItemType.Stick, Req1Count = 1, Req2 = ItemType.PlantFiber, Req2Count = 2 },
            new CraftRecipe { Title = "Глиняный раствор", Category = "Стройка", CraftTime = 1.5f, OutputItem = ItemType.PlasterMix, OutputCount = 4, Req1 = ItemType.RawClay, Req1Count = 2, Req2 = ItemType.Sand, Req2Count = 1 },
            new CraftRecipe { Title = "Бамбуковый жёлоб", Category = "Стройка", CraftTime = 2.5f, OutputItem = ItemType.BambooTrough, OutputCount = 2, Req1 = ItemType.BambooWood, Req1Count = 2, Req2 = ItemType.PlantFiber, Req2Count = 1 },
            new CraftRecipe { Title = "Шляпа из листьев", Category = "Одежда", CraftTime = 2.5f, OutputItem = ItemType.ClothLeafHat, OutputCount = 1, Req1 = ItemType.PlantFiber, Req1Count = 3, Req2 = ItemType.None, Req2Count = 0 },
            new CraftRecipe { Title = "Жилет из волокон", Category = "Одежда", CraftTime = 4.0f, OutputItem = ItemType.ClothFiberVest, OutputCount = 1, Req1 = ItemType.PlantFiber, Req1Count = 4, Req2 = ItemType.BambooWood, Req2Count = 1 },
            new CraftRecipe { Title = "Тканевые бриджи", Category = "Одежда", CraftTime = 3.5f, OutputItem = ItemType.ClothWraps, OutputCount = 1, Req1 = ItemType.PlantFiber, Req1Count = 4, Req2 = ItemType.None, Req2Count = 0 },
            new CraftRecipe { Title = "Плетёные сандалии", Category = "Одежда", CraftTime = 2.0f, OutputItem = ItemType.ClothSandals, OutputCount = 1, Req1 = ItemType.PlantFiber, Req1Count = 2, Req2 = ItemType.None, Req2Count = 0 },
            new CraftRecipe { Title = "Бамбуковый рюкзак", Category = "Одежда", CraftTime = 4.5f, OutputItem = ItemType.ClothBambooPack, OutputCount = 1, Req1 = ItemType.BambooWood, Req1Count = 2, Req2 = ItemType.PlantFiber, Req2Count = 3 },
            new CraftRecipe { Title = "Наколоть палки", Category = "Стройка", CraftTime = 1.5f, OutputItem = ItemType.Stick, OutputCount = 4, Req1 = ItemType.TimberLog, Req1Count = 1, Req2 = ItemType.None, Req2Count = 0 },
            new CraftRecipe { Title = "Форма для кирпичей", Category = "Стройка", CraftTime = 2.5f, OutputItem = ItemType.ClayMoldBrick, OutputCount = 1, Req1 = ItemType.BambooWood, Req1Count = 2, Req2 = ItemType.PlantFiber, Req2Count = 2 },
            new CraftRecipe { Title = "Форма для блоков", Category = "Стройка", CraftTime = 3.0f, OutputItem = ItemType.ClayMoldBlock, OutputCount = 1, Req1 = ItemType.TimberLog, Req1Count = 1, Req2 = ItemType.PlantFiber, Req2Count = 2 },
            new CraftRecipe { Title = "Глиняная плита", Category = "Стройка", CraftTime = 2.0f, OutputItem = ItemType.ClaySlab, OutputCount = 1, Req1 = ItemType.ClayBrick, Req1Count = 3, Req2 = ItemType.RawClay, Req2Count = 1 },
            new CraftRecipe { Title = "Глиняные ступеньки", Category = "Стройка", CraftTime = 2.5f, OutputItem = ItemType.ClayStairs, OutputCount = 1, Req1 = ItemType.ClayBrick, Req1Count = 4, Req2 = ItemType.RawClay, Req2Count = 2, RequiresWorkbench = true },
            new CraftRecipe { Title = "Глиняный столб", Category = "Стройка", CraftTime = 2.0f, OutputItem = ItemType.ClayPillar, OutputCount = 1, Req1 = ItemType.ClayBrick, Req1Count = 3, Req2 = ItemType.RawClay, Req2Count = 1, RequiresWorkbench = true },
            new CraftRecipe { Title = "Глиняная арка", Category = "Стройка", CraftTime = 3.0f, OutputItem = ItemType.ClayArch, OutputCount = 1, Req1 = ItemType.ClayBrick, Req1Count = 5, Req2 = ItemType.RawClay, Req2Count = 2, RequiresWorkbench = true },
            new CraftRecipe { Title = "Каркас стены из палок", Category = "Стройка", CraftTime = 2.0f, OutputItem = ItemType.StickFrameWall, OutputCount = 1, Req1 = ItemType.Stick, Req1Count = 4, Req2 = ItemType.PlantFiber, Req2Count = 2 },
            new CraftRecipe { Title = "Каркас крыши из палок", Category = "Стройка", CraftTime = 2.0f, OutputItem = ItemType.StickFrameRoof, OutputCount = 1, Req1 = ItemType.Stick, Req1Count = 4, Req2 = ItemType.BambooWood, Req2Count = 2 },
            new CraftRecipe { Title = "Плетёная верёвка", Category = "Стройка", CraftTime = 2.0f, OutputItem = ItemType.Rope, OutputCount = 1, Req1 = ItemType.PlantFiber, Req1Count = 3, Req2 = ItemType.None, Req2Count = 0 },
            new CraftRecipe { Title = "Древесный уголь", Category = "Стройка", CraftTime = 3.0f, OutputItem = ItemType.Charcoal, OutputCount = 2, Req1 = ItemType.TimberLog, Req1Count = 1, Req2 = ItemType.Stick, Req2Count = 2 },
            new CraftRecipe { Title = "Обожжённая известь", Category = "Стройка", CraftTime = 3.5f, OutputItem = ItemType.Quicklime, OutputCount = 2, Req1 = ItemType.Limestone, Req1Count = 3, Req2 = ItemType.Charcoal, Req2Count = 1, RequiresWorkbench = true },
            new CraftRecipe { Title = "Белая известь", Category = "Стройка", CraftTime = 2.0f, OutputItem = ItemType.LimePlaster, OutputCount = 4, Req1 = ItemType.Quicklime, Req1Count = 2, Req2 = ItemType.Sand, Req2Count = 1 },
            new CraftRecipe { Title = "Саманный раствор", Category = "Стройка", CraftTime = 2.0f, OutputItem = ItemType.PlasterMix, OutputCount = 6, Req1 = ItemType.RawClay, Req1Count = 2, Req2 = ItemType.Straw, Req2Count = 2 },
            new CraftRecipe { Title = "Земляной замес", Category = "Стройка", CraftTime = 1.5f, OutputItem = ItemType.PlasterMix, OutputCount = 3, Req1 = ItemType.Dirt, Req1Count = 2, Req2 = ItemType.RawClay, Req2Count = 1 },
            new CraftRecipe { Title = "Смоляной факел", Category = "Инструменты", CraftTime = 2.0f, OutputItem = ItemType.ResinTorch, OutputCount = 2, Req1 = ItemType.Stick, Req1Count = 1, Req2 = ItemType.TreeResin, Req2Count = 1 },
            new CraftRecipe { Title = "Смоляной факел (сера)", Category = "Инструменты", CraftTime = 2.0f, OutputItem = ItemType.ResinTorch, OutputCount = 3, Req1 = ItemType.Stick, Req1Count = 1, Req2 = ItemType.SulfurPowder, Req2Count = 1 },
            new CraftRecipe { Title = "Кремнёвый топор", Category = "Инструменты", CraftTime = 4.0f, OutputItem = ItemType.FlintAxe, OutputCount = 1, Req1 = ItemType.Flint, Req1Count = 3, Req2 = ItemType.Rope, Req2Count = 1, RequiresWorkbench = true },
            new CraftRecipe { Title = "Каменная кирка", Category = "Инструменты", CraftTime = 4.0f, OutputItem = ItemType.StonePickaxe, OutputCount = 1, Req1 = ItemType.Stone, Req1Count = 3, Req2 = ItemType.Rope, Req2Count = 1, RequiresWorkbench = true },
            new CraftRecipe { Title = "Мастерок-гладилка", Category = "Инструменты", CraftTime = 3.0f, OutputItem = ItemType.PlasterTrowel, OutputCount = 1, Req1 = ItemType.Stick, Req1Count = 2, Req2 = ItemType.Flint, Req2Count = 1, RequiresWorkbench = true },
            new CraftRecipe { Title = "Бамбуковое копьё", Category = "Инструменты", CraftTime = 3.5f, OutputItem = ItemType.BambooSpear, OutputCount = 1, Req1 = ItemType.BambooWood, Req1Count = 2, Req2 = ItemType.Flint, Req2Count = 1, RequiresWorkbench = true },
            new CraftRecipe { Title = "Верстак", Category = "Стройка", CraftTime = 4.0f, OutputItem = ItemType.Workbench, OutputCount = 1, Req1 = ItemType.TimberLog, Req1Count = 2, Req2 = ItemType.Rope, Req2Count = 2 },
            new CraftRecipe { Title = "Костёр из камней", Category = "Стройка", CraftTime = 3.0f, OutputItem = ItemType.Campfire, OutputCount = 1, Req1 = ItemType.Stone, Req1Count = 5, Req2 = ItemType.Stick, Req2Count = 4 },
            new CraftRecipe { Title = "Глиняная печь", Category = "Стройка", CraftTime = 5.0f, OutputItem = ItemType.ClayKiln, OutputCount = 1, Req1 = ItemType.RawClay, Req1Count = 8, Req2 = ItemType.Stone, Req2Count = 4, RequiresWorkbench = true },
            new CraftRecipe { Title = "Плетёный сундук", Category = "Стройка", CraftTime = 3.5f, OutputItem = ItemType.StorageChest, OutputCount = 1, Req1 = ItemType.BambooWood, Req1Count = 4, Req2 = ItemType.Rope, Req2Count = 2, RequiresWorkbench = true },
            new CraftRecipe { Title = "Соломенная крыша", Category = "Стройка", CraftTime = 2.5f, OutputItem = ItemType.ThatchRoof, OutputCount = 1, Req1 = ItemType.Straw, Req1Count = 4, Req2 = ItemType.Stick, Req2Count = 3 },
            new CraftRecipe { Title = "Деревянная балка", Category = "Стройка", CraftTime = 2.0f, OutputItem = ItemType.WoodBeam, OutputCount = 2, Req1 = ItemType.TimberLog, Req1Count = 1, Req2 = ItemType.Rope, Req2Count = 1 },
            new CraftRecipe { Title = "Оконный проём", Category = "Стройка", CraftTime = 3.0f, OutputItem = ItemType.WindowWall, OutputCount = 1, Req1 = ItemType.ClayBrick, Req1Count = 4, Req2 = ItemType.BambooWood, Req2Count = 2, RequiresWorkbench = true },
            new CraftRecipe { Title = "Бамбуковая дверь", Category = "Стройка", CraftTime = 3.0f, OutputItem = ItemType.BambooDoor, OutputCount = 1, Req1 = ItemType.BambooWood, Req1Count = 4, Req2 = ItemType.Rope, Req2Count = 1, RequiresWorkbench = true },
            new CraftRecipe { Title = "Шалаш-лежанка", Category = "Стройка", CraftTime = 3.5f, OutputItem = ItemType.LeafBedroll, OutputCount = 1, Req1 = ItemType.PalmLeaf, Req1Count = 4, Req2 = ItemType.Stick, Req2Count = 4 },
            new CraftRecipe { Title = "Меховая накидка", Category = "Одежда", CraftTime = 4.5f, OutputItem = ItemType.ClothHideCoat, OutputCount = 1, Req1 = ItemType.AnimalHide, Req1Count = 3, Req2 = ItemType.Rope, Req2Count = 2, RequiresWorkbench = true },
            new CraftRecipe { Title = "Серный порох", Category = "Стройка", CraftTime = 2.5f, OutputItem = ItemType.SulfurPowder, OutputCount = 2, Req1 = ItemType.SulfurOre, Req1Count = 2, Req2 = ItemType.Charcoal, Req2Count = 1 },
            new CraftRecipe { Title = "Железный топор", Category = "Инструменты", CraftTime = 5.0f, OutputItem = ItemType.IronAxe, OutputCount = 1, Req1 = ItemType.IronIngot, Req1Count = 3, Req2 = ItemType.TimberLog, Req2Count = 1, RequiresWorkbench = true },
            new CraftRecipe { Title = "Железная кирка", Category = "Инструменты", CraftTime = 5.0f, OutputItem = ItemType.IronPickaxe, OutputCount = 1, Req1 = ItemType.IronIngot, Req1Count = 3, Req2 = ItemType.TimberLog, Req2Count = 1, RequiresWorkbench = true },
            new CraftRecipe { Title = "Железное копьё", Category = "Инструменты", CraftTime = 4.5f, OutputItem = ItemType.IronSpear, OutputCount = 1, Req1 = ItemType.IronIngot, Req1Count = 2, Req2 = ItemType.Rope, Req2Count = 1, RequiresWorkbench = true },
            new CraftRecipe { Title = "Тюрбан пустынника", Category = "Одежда", CraftTime = 2.5f, OutputItem = ItemType.ClothDesertTurban, OutputCount = 1, Req1 = ItemType.PlantFiber, Req1Count = 3, Req2 = ItemType.Straw, Req2Count = 2 },
            new CraftRecipe { Title = "Меховой капюшон", Category = "Одежда", CraftTime = 3.5f, OutputItem = ItemType.ClothFurHood, OutputCount = 1, Req1 = ItemType.AnimalHide, Req1Count = 2, Req2 = ItemType.Rope, Req2Count = 1, RequiresWorkbench = true },
            new CraftRecipe { Title = "Железный шлем", Category = "Одежда", CraftTime = 4.5f, OutputItem = ItemType.ClothIronHelm, OutputCount = 1, Req1 = ItemType.IronIngot, Req1Count = 2, Req2 = ItemType.AnimalHide, Req2Count = 1, RequiresWorkbench = true },
            new CraftRecipe { Title = "Бамбуковый нагрудник", Category = "Одежда", CraftTime = 4.0f, OutputItem = ItemType.ClothBambooArmor, OutputCount = 1, Req1 = ItemType.BambooWood, Req1Count = 6, Req2 = ItemType.Rope, Req2Count = 2, RequiresWorkbench = true },
            new CraftRecipe { Title = "Железная кираса", Category = "Одежда", CraftTime = 5.5f, OutputItem = ItemType.ClothIronCuirass, OutputCount = 1, Req1 = ItemType.IronIngot, Req1Count = 4, Req2 = ItemType.AnimalHide, Req2Count = 2, RequiresWorkbench = true },
            new CraftRecipe { Title = "Меховые штаны", Category = "Одежда", CraftTime = 4.0f, OutputItem = ItemType.ClothHidePants, OutputCount = 1, Req1 = ItemType.AnimalHide, Req1Count = 2, Req2 = ItemType.Rope, Req2Count = 2, RequiresWorkbench = true },
            new CraftRecipe { Title = "Железные поножи", Category = "Одежда", CraftTime = 5.0f, OutputItem = ItemType.ClothIronGreaves, OutputCount = 1, Req1 = ItemType.IronIngot, Req1Count = 3, Req2 = ItemType.AnimalHide, Req2Count = 1, RequiresWorkbench = true },
            new CraftRecipe { Title = "Меховые сапоги", Category = "Одежда", CraftTime = 3.5f, OutputItem = ItemType.ClothFurBoots, OutputCount = 1, Req1 = ItemType.AnimalHide, Req1Count = 2, Req2 = ItemType.Rope, Req2Count = 1, RequiresWorkbench = true },
            new CraftRecipe { Title = "Кованые сапоги", Category = "Одежда", CraftTime = 4.5f, OutputItem = ItemType.ClothIronBoots, OutputCount = 1, Req1 = ItemType.IronIngot, Req1Count = 2, Req2 = ItemType.AnimalHide, Req2Count = 1, RequiresWorkbench = true },
            new CraftRecipe { Title = "Кожаный ранец", Category = "Одежда", CraftTime = 5.0f, OutputItem = ItemType.ClothHidePack, OutputCount = 1, Req1 = ItemType.AnimalHide, Req1Count = 3, Req2 = ItemType.Rope, Req2Count = 3, RequiresWorkbench = true }
        };
        static ItemRegistry()
        {
            AddDef(ItemType.DiggingStick, "Палка-копалка", "Заострённая палка для рыхления почвы и добычи грунта.", 1, EquipSlotType.None, 0f, 0f, true, 40f);
            AddDef(ItemType.BambooShovel, "Бамбуковая лопата", "Широкая лопата для быстрого рытья ям в земле, глине и песке.", 1, EquipSlotType.None, 0f, 0f, true, 70f);
            AddDef(ItemType.StoneAxe, "Каменный топор", "Рубит пальмы и бамбук, превращая их в брёвна для стройки.", 1, EquipSlotType.None, 0f, 0f, true, 55f);
            AddDef(ItemType.ClayBasket, "Корзина строителя", "Обмазывает глиняные стены и каркасы раствором или сырой глиной ([ЛКМ]).", 1, EquipSlotType.None, 0f, 0f, true, 100f);
            AddDef(ItemType.ClayJug, "Глиняный кувшин", "Набирает воду у реки ([ЛКМ]/[E]) и позволяет пить в дороге (4 глотка).", 1, EquipSlotType.None, 0f, 0f, true, 80f);
            AddDef(ItemType.ResinTorch, "Смоляной факел", "Освещает лагерь и обжигает сырую глину до прочной терракоты.", 1, EquipSlotType.None, 0f, 0f, true, 100f);
            AddDef(ItemType.BambooTrough, "Бамбуковый жёлоб", "Прокладывает акведук для подачи воды от ручья в бассейн.", 12, EquipSlotType.None, 0f, 0f, true);
            AddDef(ItemType.Dirt, "Плодородная земля", "Выкопанный грунт. [ПКМ] — засыпать яму; в крафте — земляной замес.", 20, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.RawClay, "Сырая глина", "Основное сырьё для лепки и приготовления водостойкого раствора.", 20, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.Sand, "Речной песок", "Добавляется в глину для прочности и снижения усадки при обжиге.", 20, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.PlasterMix, "Глиняный раствор", "Готовая вязкая смесь глины, песка и воды для лепки и обмазки.", 20, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.BambooWood, "Связка бамбука", "Древесина джунглей для жёлобов, каркаса крыши и инструментов.", 16, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.Stone, "Камень", "Колотый речной камень для фундаментов и каменных орудий.", 16, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.ClothLeafHat, "Шляпа из листьев", "Укрывает голову от тропического солнца и дождя.", 1, EquipSlotType.Head, 4f, 3f, false);
            AddDef(ItemType.ClothFiberVest, "Жилет из волокон", "Лёгкий плетёный жилет, защищает торс от веток и холода.", 1, EquipSlotType.Torso, 8f, 6f, false);
            AddDef(ItemType.ClothWraps, "Тканевые бриджи", "Прочные штаны из волокон для работы в глиняном карьере.", 1, EquipSlotType.Legs, 5f, 4f, false);
            AddDef(ItemType.ClothSandals, "Плетёные сандалии", "Защищают ступни на камнях и скользком русле ручья.", 1, EquipSlotType.Feet, 3f, 2f, false);
            AddDef(ItemType.ClothBambooPack, "Бамбуковый рюкзак", "Заплечная корзина: увеличивает размер всех стопок на +50%.", 1, EquipSlotType.Back, 2f, 2f, false);
            AddDef(ItemType.Stick, "Сухая ветка", "Подбирается на земле. Нужна для первых инструментов и факела.", 16, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.PlantFiber, "Лианы и волокна", "Прочные растительные волокна для связок, одежды и инструментов.", 20, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.TimberLog, "Бревно", "Массивное бревно со срубленного дерева или пальмы для стройки и расколки на палки.", 6, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.PalmLeaf, "Пальмовый лист", "Крупный тропический лист для крыши, укрытий и одежды.", 16, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.ClayMoldBrick, "Форма для кирпичей", "Ставится на землю. Заполните глиной [E] и высушите для получения кирпичей.", 6, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.ClayMoldBlock, "Форма для блоков", "Ставится на землю. Заполните глиной [E] и высушите для получения стеновых блоков.", 6, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.ClayBrick, "Глиняный кирпич", "Прочный формованный кирпич для кладки стен и крафта модулей.", 16, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.ClayWallBlock, "Глиняный блок стены", "Модульный блок стены. Ставится с привязкой к соседям ([R] — поворот).", 16, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.ClaySlab, "Глиняная плита", "Плита для полов, террас и перекрытий ([R] — поворот).", 16, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.ClayStairs, "Глиняные ступеньки", "Трёхступенчатая лестница для бассейнов и террас ([R] — поворот).", 12, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.ClayPillar, "Глиняный столб", "Опорная колонна для навесов и крыш ([R] — поворот).", 16, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.ClayArch, "Глиняная арка", "Дверная арка из формованной глины ([R] — поворот).", 8, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.ClayBucket, "Ведро для глины", "Деревянное ведро. Одним нажатием [ЛКМ] собирает все куски глины и земли вокруг и слепляет их в один ком.", 1, EquipSlotType.None, 0f, 0f, true, 120f);
            AddDef(ItemType.StickFrameWall, "Каркас стены из палок", "Армирует стены и удерживает глину. Заполняйте глиной [ПКМ], размазывайте [ЛКМ].", 16, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.StickFrameRoof, "Каркас крыши из палок", "Опора для нависающей глины, навесов и перекрытий. Без него глина падает.", 16, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.Flint, "Кремень", "Острый скол речного камня для инструментов тир-2.", 16, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.TreeResin, "Древесная смола", "Липкий янтарный сгусток со стволов деревьев для факелов и гидроизоляции.", 16, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.Straw, "Тростник и солома", "Сухие стебли для саманного раствора и лёгких крыш.", 20, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.Limestone, "Известняк", "Светлый камень со скальных уступов для обжига белой извести.", 16, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.Quicklime, "Обожжённая известь", "Сырьё из известняка для приготовления белой водостойкой штукатурки.", 16, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.LimePlaster, "Белая известь", "Водостойкая белая штукатурка для стен и бассейнов ([ЛКМ] по стене).", 20, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.Charcoal, "Древесный уголь", "Топливо для обжига кирпичей и плавки железной руды.", 20, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.Rope, "Плетёная верёвка", "Прочная верёвка, свитая из растительных волокон.", 12, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.FlintAxe, "Кремнёвый топор", "Острый топор из сколотого кремня. Валит деревья и разделывает брёвна почти вдвое быстрее каменного.", 1, EquipSlotType.None, 0f, 0f, true, 115f);
            AddDef(ItemType.StonePickaxe, "Каменная кирка", "Заострённая кирка для добычи камня, железной и серной руды.", 1, EquipSlotType.None, 0f, 0f, true, 95f);
            AddDef(ItemType.PlasterTrowel, "Мастерок-гладилка", "Гладилка для быстрой и экономной обмазки стен глиной и белой известью (вдвое меньше расхода).", 1, EquipSlotType.None, 0f, 0f, true, 120f);
            AddDef(ItemType.BambooSpear, "Бамбуковое копьё", "Длинное бамбуковое копьё с кремнёвым наконечником для охоты, рыбалки и сбора плодов.", 1, EquipSlotType.None, 0f, 0f, true, 80f);
            AddDef(ItemType.Workbench, "Верстак", "Открывает продвинутый крафт инструментов тир-2, печи, сундука и сложных конструкций рядом со столом.", 4, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.Campfire, "Костёр из камней", "Даёт тепло и свет ночью, вырабатывает древесный уголь. Зажигается и тушится на [E].", 4, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.ClayKiln, "Глиняная печь", "Обжигает 8 кирпичей, 4 извести или 2 слитка. Топливо: уголь или порох (вдвое быстрее).", 4, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.StorageChest, "Плетёный сундук", "Хранит до 12 стопок предметов. [E] — положить активный предмет или забрать последний.", 4, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.ThatchRoof, "Соломенная крыша", "Лёгкая наклонная крыша из соломы и жердей ([R] — поворот).", 12, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.WoodBeam, "Деревянная балка", "Горизонтальная несущая балка с обвязкой ([R] — поворот).", 16, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.WindowWall, "Оконный проём", "Стена из глины и дерева с открытым окном и бамбуковой решёткой.", 12, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.BambooDoor, "Бамбуковая дверь", "Открывающаяся дверь в деревянной раме. [E] — открыть или закрыть.", 6, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.LeafBedroll, "Шалаш-лежанка", "Точка возрождения и пропуск ночи до утра ([E] возле лежанки).", 4, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.Coconut, "Кокос", "Питательный тропический плод. Утоляет жажду и голод.", 12, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.TropicalBerry, "Лесные ягоды", "Спелые ягоды. Слегка восполняют голод и жажду.", 24, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.ForestMushroom, "Лесной гриб", "Съедобный гриб из джунглей и тайги.", 20, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.RawMeat, "Сырое мясо", "Можно пожарить на костре ([E] у горящего костра) или съесть сырым.", 12, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.CookedMeat, "Жареное мясо", "Сытное мясо с костра. Восстанавливает голод, здоровье и тепло.", 12, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.AnimalHide, "Шкура зверя", "Плотная шкура для пошива тёплой меховой накидки на верстаке.", 16, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.RawFish, "Сырая рыба", "Речная рыба. Пожарьте на костре для лучшего питания.", 12, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.CookedFish, "Жареная рыба", "Ароматная рыба с костра. Утоляет голод и согревает.", 12, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.ClothHideCoat, "Меховая накидка", "Тёплая одежда из шкур. Защищает от холода в тайге и ночью.", 1, EquipSlotType.Torso, 14f, 20f, false);
            AddDef(ItemType.IronOre, "Железная руда", "Плотная руда из валунов с ржавой жилой. Плавится в глиняной печи в слитки.", 16, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.SulfurOre, "Серная руда", "Жёлтая рудная жила из скал пустыни и гор. Нужна для серного пороха.", 16, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.IronIngot, "Железный слиток", "Выплавленный металл тир-3. Для самых прочных топоров, кирок и копий.", 12, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.SulfurPowder, "Серный порох", "Ускоряет обжиг в печи вдвое и даёт 3 факела за 1 крафт.", 20, EquipSlotType.None, 0f, 0f, false);
            AddDef(ItemType.IronAxe, "Железный топор", "Инструмент тир-3. Мгновенно валит любые деревья и разделывает стволы.", 1, EquipSlotType.None, 0f, 0f, true, 240f);
            AddDef(ItemType.IronPickaxe, "Железная кирка", "Инструмент тир-3. Быстро добывает железную, серную и каменную руду.", 1, EquipSlotType.None, 0f, 0f, true, 240f);
            AddDef(ItemType.IronSpear, "Железное копьё", "Копьё с кованым наконечником. Высокий урон по кабанам и волкам.", 1, EquipSlotType.None, 0f, 0f, true, 180f);
            AddDef(ItemType.ClothDesertTurban, "Тюрбан пустынника", "Светлая ткань с накидкой на шею: охлаждает голову в пустыне (-4°C).", 1, EquipSlotType.Head, 6f, -4f, false);
            AddDef(ItemType.ClothFurHood, "Меховой капюшон", "Плотный меховой капюшон для суровой тайги и ночных морозов.", 1, EquipSlotType.Head, 9f, 12f, false);
            AddDef(ItemType.ClothIronHelm, "Железный шлем", "Кованый шлем с наносником. Высокая защита головы от ударов.", 1, EquipSlotType.Head, 18f, 2f, false);
            AddDef(ItemType.ClothBambooArmor, "Бамбуковый нагрудник", "Пластинчатый доспех из связанного бамбука. Лёгкая и надёжная защита.", 1, EquipSlotType.Torso, 18f, 4f, false);
            AddDef(ItemType.ClothIronCuirass, "Железная кираса", "Тяжёлый кованый нагрудник с наплечниками. Максимальная защита торса.", 1, EquipSlotType.Torso, 28f, 6f, false);
            AddDef(ItemType.ClothHidePants, "Меховые штаны", "Тёплые штаны из шкур для длительных вылазок в тайгу.", 1, EquipSlotType.Legs, 10f, 14f, false);
            AddDef(ItemType.ClothIronGreaves, "Железные поножи", "Штаны, усиленные железными набедренниками и щитками голени.", 1, EquipSlotType.Legs, 16f, 3f, false);
            AddDef(ItemType.ClothFurBoots, "Меховые сапоги", "Высокие утеплённые сапоги с меховой опушкой.", 1, EquipSlotType.Feet, 7f, 10f, false);
            AddDef(ItemType.ClothIronBoots, "Кованые сапоги", "Укреплённые сапоги с железными носками и защитой голеностопа.", 1, EquipSlotType.Feet, 12f, 4f, false);
            AddDef(ItemType.ClothHidePack, "Кожаный ранец", "Вместительный походный ранец со скаткой: удваивает размер всех стопок.", 1, EquipSlotType.Back, 6f, 6f, false);
        }
        public static bool IsEdibleItem(ItemType type)
        {
            return type == ItemType.Coconut || type == ItemType.TropicalBerry || type == ItemType.ForestMushroom
                || type == ItemType.RawMeat || type == ItemType.CookedMeat
                || type == ItemType.RawFish || type == ItemType.CookedFish;
        }
        public static bool GetFoodStats(ItemType type, out float hunger, out float thirst, out float health, out float warmthBoost)
        {
            hunger = 0f;
            thirst = 0f;
            health = 0f;
            warmthBoost = 0f;
            switch (type)
            {
                case ItemType.Coconut: hunger = 12f; thirst = 24f; health = 4f; return true;
                case ItemType.TropicalBerry: hunger = 8f; thirst = 10f; health = 2f; return true;
                case ItemType.ForestMushroom: hunger = 14f; thirst = 2f; health = 2f; return true;
                case ItemType.RawMeat: hunger = 14f; thirst = 0f; health = -4f; return true;
                case ItemType.CookedMeat: hunger = 38f; thirst = 2f; health = 16f; warmthBoost = 1.2f; return true;
                case ItemType.RawFish: hunger = 10f; thirst = 4f; health = -2f; return true;
                case ItemType.CookedFish: hunger = 28f; thirst = 6f; health = 12f; warmthBoost = 0.8f; return true;
                default: return false;
            }
        }
        public static bool IsCampStationItem(ItemType type)
        {
            return type == ItemType.Workbench || type == ItemType.Campfire || type == ItemType.ClayKiln || type == ItemType.StorageChest || type == ItemType.LeafBedroll;
        }
        public static bool IsAxeItem(ItemType type)
        {
            return type == ItemType.StoneAxe || type == ItemType.FlintAxe || type == ItemType.IronAxe;
        }
        public static bool IsPickaxeItem(ItemType type)
        {
            return type == ItemType.StonePickaxe || type == ItemType.IronPickaxe;
        }
        public static bool IsSpearItem(ItemType type)
        {
            return type == ItemType.BambooSpear || type == ItemType.IronSpear;
        }
        public static bool IsRockTool(ItemType type)
        {
            return type == ItemType.StoneAxe || type == ItemType.FlintAxe || type == ItemType.IronAxe || IsPickaxeItem(type);
        }
        public static bool IsDigTool(ItemType type)
        {
            return type == ItemType.DiggingStick || type == ItemType.BambooShovel || IsPickaxeItem(type);
        }
        public static bool IsStickFrameItem(ItemType type)
        {
            return type == ItemType.StickFrameWall || type == ItemType.StickFrameRoof;
        }
        public static bool IsMoldItem(ItemType type)
        {
            return type == ItemType.ClayMoldBrick || type == ItemType.ClayMoldBlock;
        }
        public static bool IsPlaceableBuildItem(ItemType type)
        {
            return type == ItemType.ClayMoldBrick || type == ItemType.ClayMoldBlock || type == ItemType.ClayBrick
                || type == ItemType.ClayWallBlock || type == ItemType.ClaySlab || type == ItemType.ClayStairs
                || type == ItemType.ClayPillar || type == ItemType.ClayArch
                || type == ItemType.StickFrameWall || type == ItemType.StickFrameRoof
                || type == ItemType.ThatchRoof || type == ItemType.WoodBeam
                || type == ItemType.WindowWall || type == ItemType.BambooDoor
                || IsCampStationItem(type);
        }
        private static void AddDef(ItemType type, string name, string desc, int maxStack, EquipSlotType slot, float armor, float warmth, bool isTool, float maxDurability = 0f)
        {
            Defs[type] = new ItemDefinition
            {
                Type = type,
                DisplayName = name,
                Description = desc,
                MaxStack = maxStack,
                EquipSlot = slot,
                Armor = armor,
                Warmth = warmth,
                MaxDurability = maxDurability,
                IsTool = isTool
            };
        }
        public static ItemDefinition Get(ItemType type)
        {
            return Defs.TryGetValue(type, out var d) ? d : null;
        }
        public static void RegisterVisuals(ItemVisualEntry[] entries)
        {
            if (entries == null) return;
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i].Type == ItemType.None) continue;
                if (entries[i].Icon != null) Icons[entries[i].Type] = entries[i].Icon;
                if (entries[i].DropPrefab != null) Prefabs[entries[i].Type] = entries[i].DropPrefab;
            }
        }
        public static Sprite GetIcon(ItemType type)
        {
            return Icons.TryGetValue(type, out var sp) ? sp : null;
        }
        public static GameObject GetDropPrefab(ItemType type)
        {
            return Prefabs.TryGetValue(type, out var go) ? go : null;
        }
    }
}