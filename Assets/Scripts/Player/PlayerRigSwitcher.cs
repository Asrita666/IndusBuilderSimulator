using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using IndusBuilder.Building;
using IndusBuilder.Core;
using IndusBuilder.Inventory;
using IndusBuilder.UI;
using IndusBuilder.VoxelWorld;
using IndusBuilder.World;

namespace IndusBuilder.Player
{
    public enum UiMenuMode
    {
        None = 0,
        Inventory = 1,
        Crafting = 2,
        StartMenu = 3,
        Dead = 4
    }
    public class PlayerRigSwitcher : MonoBehaviour, IPlayerInteractor
    {
        [SerializeField] private DesktopPlayerController _desktopRig;
        [SerializeField] private VRPlayerController _vrRig;
        [SerializeField] private ToolController _toolController;
        [SerializeField] private VoxelWorldManager _voxelWorld;
        [SerializeField] private TutorialManager _tutorial;
        [SerializeField] private DynamicPoolVolume _poolVolume;
        [SerializeField] private PlayerInventory _inventory;
        [SerializeField] private float _maxJugWater = 4.0f;
        [SerializeField] private bool _openStartMenuOnLaunch = true;
        private readonly List<XRDisplaySubsystem> _xrDisplays = new List<XRDisplaySubsystem>();
        private StartMenuController _startMenu;
        private DayNightAtmosphere _atmosphere;
        private PlayerToolType _activeTool = PlayerToolType.DiggingStick;
        private ClayBasketMode _basketMode = ClayBasketMode.AddClay;
        private ShovelDigMode _digMode = ShovelDigMode.NaturalPit;
        public PlayerToolType ActiveTool => _activeTool;
        public ItemType ActiveItem => _inventory != null ? _inventory.ActiveHotbarSlot.Item : ItemType.None;
        public ClayBasketMode BasketMode => _basketMode;
        public ShovelDigMode DigMode => _digMode;
        public int RawClayCount
        {
            get => _inventory != null ? _inventory.GetCount(ItemType.RawClay) : 0;
            set
            {
                if (_inventory == null) return;
                int cur = _inventory.GetCount(ItemType.RawClay);
                if (value > cur) _inventory.AddItem(ItemType.RawClay, value - cur);
                else if (value < cur) _inventory.RemoveItem(ItemType.RawClay, cur - value);
            }
        }
        public float PlasterClayAmount
        {
            get => _inventory != null ? _inventory.GetCount(ItemType.PlasterMix) + _inventory.GetCount(ItemType.RawClay) : 0f;
            set
            {
                if (_inventory == null) return;
                float cur = PlasterClayAmount;
                if (value >= cur - 0.01f) return;
                if (_inventory.GetCount(ItemType.PlasterMix) > 0) _inventory.RemoveItem(ItemType.PlasterMix, 1);
                else if (_inventory.GetCount(ItemType.RawClay) > 0) _inventory.RemoveItem(ItemType.RawClay, 1);
            }
        }
        public float WaterInJug
        {
            get => _inventory != null ? _inventory.JugWater : 0f;
            set
            {
                if (_inventory != null) _inventory.JugWater = value;
            }
        }
        public float MaxJugWater => _maxJugWater;
        public PlayerInventory Inventory => _inventory;
        public VoxelWorldManager VoxelWorld => _voxelWorld;
        public TutorialManager Tutorial => _tutorial;
        public DynamicPoolVolume PoolVolume => _poolVolume;
        public string ContextHint { get; set; } = string.Empty;
        public string HoverLabel { get; set; } = string.Empty;
        public CrosshairTone HoverTone { get; set; } = CrosshairTone.Neutral;
        public event System.Action<UiMenuMode> OnMenuModeChanged;
        public bool IsVRMode { get; private set; }
        public bool HasStartedSession { get; private set; }
        public UiMenuMode ActiveMenu { get; private set; } = UiMenuMode.None;
        public bool IsPaused => ActiveMenu != UiMenuMode.None;
        public Transform HandAnchor => IsVRMode && _vrRig != null ? _vrRig.RightHand : (_desktopRig != null ? _desktopRig.HandAnchor : transform);
        public void Configure(DesktopPlayerController desktopRig, VRPlayerController vrRig, ToolController tools, VoxelWorldManager voxelWorld, TutorialManager tutorial = null, DynamicPoolVolume poolVolume = null, PlayerInventory inventory = null)
        {
            _desktopRig = desktopRig;
            _vrRig = vrRig;
            _toolController = tools;
            _voxelWorld = voxelWorld;
            _tutorial = tutorial;
            _poolVolume = poolVolume;
            _inventory = inventory != null ? inventory : GetComponent<PlayerInventory>();
        }
        private void Awake()
        {
            if (_inventory == null) _inventory = GetComponent<PlayerInventory>();
        }
        private void OnEnable()
        {
            if (_inventory != null) _inventory.OnChanged += SyncToolFromInventory;
        }
        private void OnDisable()
        {
            if (_inventory != null) _inventory.OnChanged -= SyncToolFromInventory;
        }
        private void Start()
        {
            bool xrRunning = false;
            SubsystemManager.GetSubsystems(_xrDisplays);
            for (int i = 0; i < _xrDisplays.Count; i++)
            {
                if (_xrDisplays[i].running)
                {
                    xrRunning = true;
                    break;
                }
            }
            ApplyRigMode(xrRunning);
            if (_desktopRig != null && _toolController != null)
            {
                if (_desktopRig.HandAnimator != null) _toolController.BindHandAnimator(_desktopRig.HandAnimator);
                else if (_desktopRig.HandAnchor != null) _toolController.BindHandAnchor(_desktopRig.HandAnchor);
            }
            if (_voxelWorld != null)
            {
                Transform anchor = IsVRMode && _vrRig != null ? _vrRig.transform : (_desktopRig != null ? _desktopRig.transform : transform);
                _voxelWorld.SetStreamAnchor(anchor);
                _voxelWorld.ForceLoadAround(anchor.position);
            }
            SelectHotbarSlot(0);
            SyncToolFromInventory();
            _startMenu = Object.FindAnyObjectByType<StartMenuController>();
            _atmosphere = Object.FindAnyObjectByType<DayNightAtmosphere>();
            GameSettingsManager.EnsureExists().ApplyAll();
            if (_openStartMenuOnLaunch && !xrRunning)
            {
                SetMenuMode(UiMenuMode.StartMenu);
            }
            else
            {
                HasStartedSession = true;
            }
        }
        public void ApplyRigMode(bool vrActive)
        {
            IsVRMode = vrActive;
            if (_vrRig != null) _vrRig.gameObject.SetActive(vrActive);
            if (_desktopRig != null) _desktopRig.gameObject.SetActive(!vrActive);
        }
        public void SelectHotbarSlot(int slotIndex)
        {
            if (_inventory != null)
            {
                _inventory.SelectHotbar(slotIndex);
                SyncToolFromInventory();
            }
        }
        public void SelectTool(PlayerToolType tool)
        {
            _activeTool = tool;
            if (_toolController != null) _toolController.SelectTool(tool);
        }
        private void SyncToolFromInventory()
        {
            if (_inventory == null || _toolController == null) return;
            ItemType item = _inventory.ActiveHotbarSlot.Item;
            _activeTool = ItemToTool(item);
            _toolController.SelectItem(item);
        }
        private static PlayerToolType ItemToTool(ItemType item)
        {
            return item switch
            {
                ItemType.DiggingStick => PlayerToolType.DiggingStick,
                ItemType.BambooShovel => PlayerToolType.BambooShovel,
                ItemType.StoneAxe => PlayerToolType.StoneAxe,
                ItemType.ClayBasket => PlayerToolType.ClayBasket,
                ItemType.ClayJug => PlayerToolType.ClayJug,
                ItemType.ResinTorch => PlayerToolType.ResinTorch,
                ItemType.BambooTrough => PlayerToolType.BambooTrough,
                ItemType.ClayBucket => PlayerToolType.ClayBucket,
                ItemType.PlasterMix => PlayerToolType.ClayBasket,
                ItemType.FlintAxe => PlayerToolType.FlintAxe,
                ItemType.StonePickaxe => PlayerToolType.StonePickaxe,
                ItemType.PlasterTrowel => PlayerToolType.PlasterTrowel,
                ItemType.BambooSpear => PlayerToolType.BambooSpear,
                ItemType.IronAxe => PlayerToolType.IronAxe,
                ItemType.IronPickaxe => PlayerToolType.IronPickaxe,
                ItemType.IronSpear => PlayerToolType.IronSpear,
                _ => PlayerToolType.DiggingStick
            };
        }
        public void ToggleBasketMode()
        {
            _basketMode = _basketMode == ClayBasketMode.AddClay ? ClayBasketMode.Plaster : ClayBasketMode.AddClay;
        }
        public void ToggleShovelMode()
        {
            _digMode = _digMode == ShovelDigMode.NaturalPit ? ShovelDigMode.FlatCut : ShovelDigMode.NaturalPit;
            if (_tutorial != null)
            {
                _tutorial.ShowToast(_digMode == ShovelDigMode.FlatCut ? "Лопата: Ровный срез" : "Лопата: Природная яма", false);
            }
        }
        public void SetMenuMode(UiMenuMode mode)
        {
            ActiveMenu = mode;
            if (_atmosphere == null) _atmosphere = Object.FindAnyObjectByType<DayNightAtmosphere>();
            if (_atmosphere != null) _atmosphere.SetPaused(mode == UiMenuMode.StartMenu && !IndusBuilder.Networking.CoopNetworkManager.IsOnlineActive);
            if (!IsVRMode)
            {
                bool paused = mode != UiMenuMode.None;
                Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = paused;
            }
            OnMenuModeChanged?.Invoke(mode);
        }
        public void SetPaused(bool paused)
        {
            SetMenuMode(paused ? UiMenuMode.Inventory : UiMenuMode.None);
        }
        public void HandleEscapePressed()
        {
            if (ActiveMenu == UiMenuMode.Dead) return;
            if (ActiveMenu == UiMenuMode.Inventory || ActiveMenu == UiMenuMode.Crafting)
            {
                SetMenuMode(UiMenuMode.None);
                return;
            }
            if (ActiveMenu == UiMenuMode.StartMenu)
            {
                if (_startMenu == null) _startMenu = Object.FindAnyObjectByType<StartMenuController>();
                if (_startMenu != null && _startMenu.HandleEscapeStep()) return;
                if (HasStartedSession) ResumeFromMenu();
                return;
            }
            SetMenuMode(UiMenuMode.StartMenu);
        }
        public void ResumeFromMenu()
        {
            bool firstStart = !HasStartedSession;
            HasStartedSession = true;
            if (firstStart && _desktopRig != null) _desktopRig.ResetMotion();
            SetMenuMode(UiMenuMode.None);
        }
        public void MarkSessionStarted()
        {
            HasStartedSession = true;
            SetMenuMode(UiMenuMode.None);
        }
        public System.Collections.IEnumerator StartNewWorldAsync(int seed, float startHour = 10.5f, bool advanceDayCycle = true, int islandSize = 1024, System.Action onDone = null)
        {
            var loader = LoadingScreenController.Instance;
            if (loader != null) loader.Show("Новая игра", $"Сид {seed}  ·  Остров {islandSize} м");
            if (loader != null) loader.SetProgress(0.15f, "Подготовка генератора...");
            yield return null;
            HasStartedSession = true;
            if (_inventory != null) _inventory.ResetForNewGame();
            ClearDynamicWorldObjects();
            if (loader != null) loader.SetProgress(0.45f, "Генерация рельефа и чанков...");
            yield return null;
            if (_voxelWorld != null) _voxelWorld.RegenerateWorld(seed, islandSize);
            if (_atmosphere == null) _atmosphere = Object.FindAnyObjectByType<DayNightAtmosphere>();
            if (_atmosphere != null) _atmosphere.SetTimeConfig(startHour, advanceDayCycle);
            if (loader != null) loader.SetProgress(0.78f, "Заселение биомов и руд...");
            yield return null;
            ReturnToCamp();
            SelectHotbarSlot(0);
            SyncToolFromInventory();
            if (loader != null) loader.SetProgress(1.0f, "Готово!");
            yield return new WaitForSecondsRealtime(0.20f);
            if (loader != null) loader.Hide();
            onDone?.Invoke();
        }
        public void StartNewWorld(int seed, float startHour = 10.5f, bool advanceDayCycle = true, int islandSize = 1024)
        {
            HasStartedSession = true;
            if (_inventory != null) _inventory.ResetForNewGame();
            ClearDynamicWorldObjects();
            if (_voxelWorld != null) _voxelWorld.RegenerateWorld(seed, islandSize);
            if (_atmosphere == null) _atmosphere = Object.FindAnyObjectByType<DayNightAtmosphere>();
            if (_atmosphere != null) _atmosphere.SetTimeConfig(startHour, advanceDayCycle);
            ReturnToCamp();
            SelectHotbarSlot(0);
            SyncToolFromInventory();
        }
        private static void ClearDynamicWorldObjects()
        {
            var pieces = Object.FindObjectsByType<ClayBuildPiece>();
            for (int i = 0; i < pieces.Length; i++) Destroy(pieces[i].gameObject);
            var frames = Object.FindObjectsByType<StickFramePiece>();
            for (int i = 0; i < frames.Length; i++) Destroy(frames[i].gameObject);
            var molds = Object.FindObjectsByType<ClayMoldStation>();
            for (int i = 0; i < molds.Length; i++) Destroy(molds[i].gameObject);
            var stations = Object.FindObjectsByType<CampStationPiece>();
            for (int i = 0; i < stations.Length; i++) Destroy(stations[i].gameObject);
            var doors = Object.FindObjectsByType<InteractiveDoorPiece>();
            for (int i = 0; i < doors.Length; i++) Destroy(doors[i].gameObject);
            var pickups = Object.FindObjectsByType<WorldPickupItem>();
            for (int i = 0; i < pickups.Length; i++) Destroy(pickups[i].gameObject);
            var trees = Object.FindObjectsByType<IndusBuilder.World.HarvestableTree>();
            for (int i = 0; i < trees.Length; i++)
            {
                if (trees[i].transform.parent == null) Destroy(trees[i].gameObject);
            }
            var stumps = Object.FindObjectsByType<IndusBuilder.World.TreeStumpPiece>();
            for (int i = 0; i < stumps.Length; i++) Destroy(stumps[i].gameObject);
            if (FreeformFrameSystem.Instance != null) FreeformFrameSystem.Instance.ClearAll();
        }
        public void ReturnToCamp()
        {
            Vector3 campPos = new Vector3(0f, VoxelWorldManager.EvaluateTerrainHeight(0f, -6.5f) + 1.2f, -6.5f);
            if (IndusBuilder.Networking.CoopNetworkManager.IsOnlineActive && IndusBuilder.Networking.CoopNetworkManager.Instance != null)
            {
                Vector3 offset = IndusBuilder.Networking.CoopNetworkManager.Instance.GetLocalSpawnOffset();
                campPos += offset;
                campPos.y = VoxelWorldManager.EvaluateTerrainHeight(campPos.x, campPos.z) + 1.2f;
            }
            if (_desktopRig != null)
            {
                var cc = _desktopRig.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                _desktopRig.transform.position = campPos;
                if (cc != null) cc.enabled = true;
                _desktopRig.ResetMotion();
            }
            if (_vrRig != null)
            {
                var cc = _vrRig.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                _vrRig.transform.position = campPos;
                if (cc != null) cc.enabled = true;
            }
            if (_voxelWorld != null) _voxelWorld.ForceLoadAround(campPos);
            var veg = Object.FindAnyObjectByType<IndusBuilder.World.ProceduralVegetationSpawner>();
            if (veg != null) veg.ForceStreamAround(campPos, 3);
            SetMenuMode(UiMenuMode.None);
        }
        public bool TryGetAimPoint(out RaycastHit hit, float maxDistance)
        {
            Camera cam = IsVRMode && _vrRig != null ? _vrRig.XRCamera : (_desktopRig != null ? _desktopRig.PlayerCamera : Camera.main);
            if (cam == null)
            {
                hit = default;
                return false;
            }
            return Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, maxDistance);
        }
    }
}