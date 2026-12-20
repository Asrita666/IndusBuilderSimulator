using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using IndusBuilder.Character;
using IndusBuilder.Core;
using IndusBuilder.Inventory;
using IndusBuilder.Player;
using IndusBuilder.VoxelWorld;
using IndusBuilder.World;

namespace IndusBuilder.UI
{
    [System.Serializable]
    public struct PickupFeedRowUi
    {
        public GameObject Root;
        public Image Icon;
        public TextMeshProUGUI Text;
        public CanvasGroup Group;
    }
    public class CharacterPreviewDrag : MonoBehaviour, IDragHandler
    {
        [SerializeField] private CharacterPreviewRig _previewRig;
        public void Bind(CharacterPreviewRig rig)
        {
            _previewRig = rig;
        }
        public void OnDrag(PointerEventData eventData)
        {
            if (_previewRig != null) _previewRig.RotateCharacter(eventData.delta.x);
        }
    }
    public class RustHudController : MonoBehaviour
    {
        [SerializeField] private PlayerRigSwitcher _player;
        [SerializeField] private PlayerInventory _inventory;
        [SerializeField] private CharacterPreviewRig _previewRig;
        [SerializeField] private TutorialManager _tutorial;
        [SerializeField] private VoxelWorldManager _voxelWorld;
        [SerializeField] private RustSlotView[] _hudHotbarSlots = new RustSlotView[6];
        [SerializeField] private RustSlotView[] _invMainSlots = new RustSlotView[18];
        [SerializeField] private RustSlotView[] _invEquipSlots = new RustSlotView[5];
        [SerializeField] private RectTransform _hotbarRect;
        [SerializeField] private TextMeshProUGUI _basketModeText;
        [SerializeField] private Image _healthFill;
        [SerializeField] private TextMeshProUGUI _healthVal;
        [SerializeField] private Image _hungerFill;
        [SerializeField] private TextMeshProUGUI _hungerVal;
        [SerializeField] private Image _thirstFill;
        [SerializeField] private TextMeshProUGUI _thirstVal;
        [SerializeField] private TextMeshProUGUI _pickupFeedText;
        [SerializeField] private Image _crosshairDot;
        [SerializeField] private TextMeshProUGUI _hoverLabelText;
        [SerializeField] private GameObject _toastPanel;
        [SerializeField] private Image _toastBg;
        [SerializeField] private TextMeshProUGUI _toastText;
        [SerializeField] private GameObject _controlsPanel;
        [SerializeField] private GameObject _topControlsHint;
        [SerializeField] private GameObject _miniCraftPanel;
        [SerializeField] private Image _miniCraftIcon;
        [SerializeField] private Image _miniCraftFill;
        [SerializeField] private TextMeshProUGUI _miniCraftText;
        [SerializeField] private GameObject _inventoryOverlay;
        [SerializeField] private RectTransform _inventoryWindowRect;
        [SerializeField] private RawImage _characterPreviewImage;
        [SerializeField] private TextMeshProUGUI _charArmorText;
        [SerializeField] private TextMeshProUGUI _charWarmthText;
        [SerializeField] private GameObject _inspectorPanel;
        [SerializeField] private Image _inspectIcon;
        [SerializeField] private TextMeshProUGUI _inspectTitle;
        [SerializeField] private TextMeshProUGUI _inspectDesc;
        [SerializeField] private Button _equipBtn;
        [SerializeField] private TextMeshProUGUI _equipBtnText;
        [SerializeField] private Button _splitBtn;
        [SerializeField] private Button _dropBtn;
        [SerializeField] private GameObject _craftingOverlay;
        [SerializeField] private Button[] _craftCatButtons;
        [SerializeField] private Image[] _craftCatBgs;
        [SerializeField] private Button[] _craftRecipeButtons;
        [SerializeField] private Image[] _craftRecipeBgs;
        [SerializeField] private Image[] _craftRecipeIcons;
        [SerializeField] private TextMeshProUGUI[] _craftRecipeLabels;
        [SerializeField] private Image _craftPreviewIcon;
        [SerializeField] private TextMeshProUGUI _craftPreviewTitle;
        [SerializeField] private TextMeshProUGUI _craftPreviewMeta;
        [SerializeField] private TextMeshProUGUI _craftPreviewDesc;
        [SerializeField] private GameObject _craftCost1Row;
        [SerializeField] private Image _craftCost1Icon;
        [SerializeField] private TextMeshProUGUI _craftCost1Name;
        [SerializeField] private TextMeshProUGUI _craftCost1Count;
        [SerializeField] private GameObject _craftCost2Row;
        [SerializeField] private Image _craftCost2Icon;
        [SerializeField] private TextMeshProUGUI _craftCost2Name;
        [SerializeField] private TextMeshProUGUI _craftCost2Count;
        [SerializeField] private Button _craftMinusBtn;
        [SerializeField] private TextMeshProUGUI _craftAmountText;
        [SerializeField] private Button _craftPlusBtn;
        [SerializeField] private Button _craftMaxBtn;
        [SerializeField] private Button _craftStartBtn;
        [SerializeField] private TextMeshProUGUI _craftStartBtnText;
        [SerializeField] private GameObject _craftQueuePanel;
        [SerializeField] private Image _craftQueueIcon;
        [SerializeField] private TextMeshProUGUI _craftQueueTitle;
        [SerializeField] private Image _craftQueueFill;
        [SerializeField] private TextMeshProUGUI _craftQueueTime;
        [SerializeField] private Button _craftCancelBtn;
        [SerializeField] private Image _dragGhost;
        [SerializeField] private GameObject[] _craftCatAccents;
        [SerializeField] private TextMeshProUGUI[] _craftCatLabels;
        [SerializeField] private GameObject[] _craftRecipeAccents;
        [SerializeField] private Image[] _craftRecipeDots;
        [SerializeField] private Image _craftStartBtnBg;
        [SerializeField] private ScrollRect _craftScrollRect;
        [SerializeField] private Button _craftCloseBtn;
        [SerializeField] private Button _invCloseBtn;
        [SerializeField] private TextMeshProUGUI _craftHeaderCountText;
        [SerializeField] private TextMeshProUGUI _biomeLabelText;
        [SerializeField] private TextMeshProUGUI _tempLabelText;
        [SerializeField] private Image _frostVignetteImg;
        [SerializeField] private TextMeshProUGUI[] _craftCatCountTexts;
        [SerializeField] private GameObject _deathOverlay;
        [SerializeField] private CanvasGroup _deathCanvasGroup;
        [SerializeField] private TextMeshProUGUI _deathCauseText;
        [SerializeField] private TextMeshProUGUI _deathStatsText;
        [SerializeField] private Button _deathRespawnBedBtn;
        [SerializeField] private TextMeshProUGUI _deathRespawnBedLabel;
        [SerializeField] private Button _deathRespawnCampBtn;
        [SerializeField] private Button _deathMainMenuBtn;
        [SerializeField] private GameObject _compassRoot;
        [SerializeField] private RectTransform _compassStrip;
        [SerializeField] private TextMeshProUGUI _compassDegText;
        [SerializeField] private TextMeshProUGUI _envClockText;
        [SerializeField] private TextMeshProUGUI _envBiomeText;
        [SerializeField] private TextMeshProUGUI _envTempText;
        [SerializeField] private Image _envTempIcon;
        [SerializeField] private Image _warmthFill;
        [SerializeField] private TextMeshProUGUI _warmthVal;
        [SerializeField] private GameObject _hoverPillRoot;
        [SerializeField] private Image _hoverAccent;
        [SerializeField] private GameObject _toolModePillRoot;
        [SerializeField] private Image _toastAccent;
        [SerializeField] private TextMeshProUGUI _hotbarItemNameText;
        [SerializeField] private PickupFeedRowUi[] _pickupRows;
        private sealed class PickupFeedEntry
        {
            public Sprite Icon;
            public string Text;
            public float Remaining;
        }
        private readonly List<PickupFeedEntry> _feedEntries = new List<PickupFeedEntry>();
        private ItemType _lastActiveHotbarItem = ItemType.None;
        private float _hotbarNameTimer;
        private DayNightAtmosphere _atmosphere;
        private IndusBuilder.Building.BuildingPlacementSystem _cachedBuildingSystem;
        private sealed class StatusBadgeUi
        {
            public GameObject Root;
            public Image Bg;
            public Image Accent;
            public TextMeshProUGUI Label;
        }
        private Image _damageVignetteImg;
        private RectTransform _damageDirRect;
        private Image _damageDirImg;
        private GameObject _statusBadgesRoot;
        private StatusBadgeUi _badgeEnemy;
        private StatusBadgeUi _badgeCold;
        private StatusBadgeUi _badgeHeat;
        private StatusBadgeUi _badgeHunger;
        private StatusBadgeUi _badgeThirst;
        private Sprite _radialVignetteSprite;
        private float _dmgVigTimer;
        private float _dmgVigDuration;
        private float _dmgVigPeakAlpha;
        private Color _dmgVigColor = new Color(0.80f, 0.13f, 0.12f, 1f);
        private float _damageDirTimer;
        private Vector3 _lastAttackerPos;
        private float _enemyBadgeTimer;
        private float _lastEnemyDmg;
        private float _hpFlashTimer;
        private Color _healthBaseColor = new Color(0.82f, 0.25f, 0.22f, 1f);
        private Color _hungerBaseColor = new Color(0.86f, 0.56f, 0.18f, 1f);
        private Color _thirstBaseColor = new Color(0.24f, 0.58f, 0.80f, 1f);
        private bool _barBaseColorsCached;
        public void ConfigureHudOverhaul(
            GameObject compassRoot, RectTransform compassStrip, TextMeshProUGUI compassDeg,
            TextMeshProUGUI envClock, TextMeshProUGUI envBiome, TextMeshProUGUI envTemp, Image envTempIcon,
            Image warmthFill, TextMeshProUGUI warmthVal,
            GameObject hoverPillRoot, Image hoverAccent, GameObject toolModePillRoot, Image toastAccent,
            TextMeshProUGUI hotbarItemName, PickupFeedRowUi[] pickupRows)
        {
            _compassRoot = compassRoot;
            _compassStrip = compassStrip;
            _compassDegText = compassDeg;
            _envClockText = envClock;
            _envBiomeText = envBiome;
            _envTempText = envTemp;
            _envTempIcon = envTempIcon;
            _warmthFill = warmthFill;
            _warmthVal = warmthVal;
            _hoverPillRoot = hoverPillRoot;
            _hoverAccent = hoverAccent;
            _toolModePillRoot = toolModePillRoot;
            _toastAccent = toastAccent;
            _hotbarItemNameText = hotbarItemName;
            _pickupRows = pickupRows;
        }
        public void ConfigureCraftCatCounts(TextMeshProUGUI[] counts)
        {
            _craftCatCountTexts = counts;
        }
        public void ConfigureDeathScreen(GameObject overlay, CanvasGroup cg, TextMeshProUGUI causeTxt, TextMeshProUGUI statsTxt, Button bedBtn, TextMeshProUGUI bedLbl, Button campBtn, Button menuBtn)
        {
            _deathOverlay = overlay;
            _deathCanvasGroup = cg;
            _deathCauseText = causeTxt;
            _deathStatsText = statsTxt;
            _deathRespawnBedBtn = bedBtn;
            _deathRespawnBedLabel = bedLbl;
            _deathRespawnCampBtn = campBtn;
            _deathMainMenuBtn = menuBtn;
        }
        private readonly List<string> _feedLines = new List<string>();
        private float _biomeUpdateTimer;
        private static readonly string[] CategoryFilter = { "", "Инструменты", "Стройка", "Одежда" };
        private float _feedTimer;
        private int _selectedContainer = -1;
        private int _selectedIdx = -1;
        private int _dragContainer = -1;
        private int _dragIdx = -1;
        private bool _droppedOnValidSlot;
        private int _selectedCategory;
        private int _selectedRecipeIdx;
        private int _craftAmount = 1;
        private bool _showTopHints = true;
        private int _crosshairMode;
        private UiMenuMode _lastMenuMode = (UiMenuMode)(-1);
        public void ConfigureCraftPolish(GameObject[] catAccents, TextMeshProUGUI[] catLabels, GameObject[] recipeAccents, Image[] recipeDots, Image craftStartBtnBg, ScrollRect craftScrollRect, Button craftCloseBtn, Button invCloseBtn, TextMeshProUGUI craftHeaderCountText)
        {
            _craftCatAccents = catAccents;
            _craftCatLabels = catLabels;
            _craftRecipeAccents = recipeAccents;
            _craftRecipeDots = recipeDots;
            _craftStartBtnBg = craftStartBtnBg;
            _craftScrollRect = craftScrollRect;
            _craftCloseBtn = craftCloseBtn;
            _invCloseBtn = invCloseBtn;
            _craftHeaderCountText = craftHeaderCountText;
            BindButtons();
        }
        public void SetTopControlsHint(GameObject go)
        {
            _topControlsHint = go;
        }
        public void SetBiomeLabelText(TextMeshProUGUI txt)
        {
            _biomeLabelText = txt;
        }
        public void ConfigureTempHud(TextMeshProUGUI tempTxt, Image frostVig)
        {
            _tempLabelText = tempTxt;
            _frostVignetteImg = frostVig;
        }
        public void ApplyHudSettings(bool showTopHints, int crosshairMode)
        {
            _showTopHints = showTopHints;
            _crosshairMode = Mathf.Clamp(crosshairMode, 0, 2);
            bool anyMenu = _player != null && _player.ActiveMenu != UiMenuMode.None;
            if (_topControlsHint != null)
            {
                _topControlsHint.SetActive(false);
            }
            if (_crosshairDot != null)
            {
                _crosshairDot.gameObject.SetActive(!anyMenu && _crosshairMode != 2);
                float sz = _crosshairMode == 1 ? 11f : 6f;
                _crosshairDot.rectTransform.sizeDelta = new Vector2(sz, sz);
            }
        }
        public void ConfigureAll(
            PlayerRigSwitcher player,
            PlayerInventory inventory,
            CharacterPreviewRig previewRig,
            TutorialManager tutorial,
            VoxelWorldManager voxelWorld,
            RustSlotView[] hudHotbarSlots,
            RustSlotView[] invMainSlots,
            RustSlotView[] invEquipSlots,
            RectTransform hotbarRect,
            TextMeshProUGUI basketModeText,
            Image healthFill, TextMeshProUGUI healthVal,
            Image hungerFill, TextMeshProUGUI hungerVal,
            Image thirstFill, TextMeshProUGUI thirstVal,
            TextMeshProUGUI pickupFeedText,
            Image crosshairDot, TextMeshProUGUI hoverLabelText,
            GameObject toastPanel, Image toastBg, TextMeshProUGUI toastText,
            GameObject controlsPanel,
            GameObject miniCraftPanel, Image miniCraftIcon, Image miniCraftFill, TextMeshProUGUI miniCraftText,
            GameObject inventoryOverlay, RectTransform inventoryWindowRect, RawImage characterPreviewImage,
            TextMeshProUGUI charArmorText, TextMeshProUGUI charWarmthText,
            GameObject inspectorPanel, Image inspectIcon, TextMeshProUGUI inspectTitle, TextMeshProUGUI inspectDesc,
            Button equipBtn, TextMeshProUGUI equipBtnText, Button splitBtn, Button dropBtn,
            GameObject craftingOverlay,
            Button[] craftCatButtons, Image[] craftCatBgs,
            Button[] craftRecipeButtons, Image[] craftRecipeBgs, Image[] craftRecipeIcons, TextMeshProUGUI[] craftRecipeLabels,
            Image craftPreviewIcon, TextMeshProUGUI craftPreviewTitle, TextMeshProUGUI craftPreviewMeta, TextMeshProUGUI craftPreviewDesc,
            GameObject craftCost1Row, Image craftCost1Icon, TextMeshProUGUI craftCost1Name, TextMeshProUGUI craftCost1Count,
            GameObject craftCost2Row, Image craftCost2Icon, TextMeshProUGUI craftCost2Name, TextMeshProUGUI craftCost2Count,
            Button craftMinusBtn, TextMeshProUGUI craftAmountText, Button craftPlusBtn, Button craftMaxBtn,
            Button craftStartBtn, TextMeshProUGUI craftStartBtnText,
            GameObject craftQueuePanel, Image craftQueueIcon, TextMeshProUGUI craftQueueTitle, Image craftQueueFill, TextMeshProUGUI craftQueueTime, Button craftCancelBtn,
            Image dragGhost)
        {
            _player = player;
            _inventory = inventory;
            _previewRig = previewRig;
            _tutorial = tutorial;
            _voxelWorld = voxelWorld;
            _hudHotbarSlots = hudHotbarSlots;
            _invMainSlots = invMainSlots;
            _invEquipSlots = invEquipSlots;
            _hotbarRect = hotbarRect;
            _basketModeText = basketModeText;
            _healthFill = healthFill; _healthVal = healthVal;
            _hungerFill = hungerFill; _hungerVal = hungerVal;
            _thirstFill = thirstFill; _thirstVal = thirstVal;
            _pickupFeedText = pickupFeedText;
            _crosshairDot = crosshairDot;
            _hoverLabelText = hoverLabelText;
            _toastPanel = toastPanel;
            _toastBg = toastBg;
            _toastText = toastText;
            _controlsPanel = controlsPanel;
            _miniCraftPanel = miniCraftPanel;
            _miniCraftIcon = miniCraftIcon;
            _miniCraftFill = miniCraftFill;
            _miniCraftText = miniCraftText;
            _inventoryOverlay = inventoryOverlay;
            _inventoryWindowRect = inventoryWindowRect;
            _characterPreviewImage = characterPreviewImage;
            _charArmorText = charArmorText;
            _charWarmthText = charWarmthText;
            _inspectorPanel = inspectorPanel;
            _inspectIcon = inspectIcon;
            _inspectTitle = inspectTitle;
            _inspectDesc = inspectDesc;
            _equipBtn = equipBtn;
            _equipBtnText = equipBtnText;
            _splitBtn = splitBtn;
            _dropBtn = dropBtn;
            _craftingOverlay = craftingOverlay;
            _craftCatButtons = craftCatButtons;
            _craftCatBgs = craftCatBgs;
            _craftRecipeButtons = craftRecipeButtons;
            _craftRecipeBgs = craftRecipeBgs;
            _craftRecipeIcons = craftRecipeIcons;
            _craftRecipeLabels = craftRecipeLabels;
            _craftPreviewIcon = craftPreviewIcon;
            _craftPreviewTitle = craftPreviewTitle;
            _craftPreviewMeta = craftPreviewMeta;
            _craftPreviewDesc = craftPreviewDesc;
            _craftCost1Row = craftCost1Row;
            _craftCost1Icon = craftCost1Icon;
            _craftCost1Name = craftCost1Name;
            _craftCost1Count = craftCost1Count;
            _craftCost2Row = craftCost2Row;
            _craftCost2Icon = craftCost2Icon;
            _craftCost2Name = craftCost2Name;
            _craftCost2Count = craftCost2Count;
            _craftMinusBtn = craftMinusBtn;
            _craftAmountText = craftAmountText;
            _craftPlusBtn = craftPlusBtn;
            _craftMaxBtn = craftMaxBtn;
            _craftStartBtn = craftStartBtn;
            _craftStartBtnText = craftStartBtnText;
            _craftQueuePanel = craftQueuePanel;
            _craftQueueIcon = craftQueueIcon;
            _craftQueueTitle = craftQueueTitle;
            _craftQueueFill = craftQueueFill;
            _craftQueueTime = craftQueueTime;
            _craftCancelBtn = craftCancelBtn;
            _dragGhost = dragGhost;
            EnsureUiInputModule();
            BindButtons();
            BindEvents();
            RefreshAll();
        }
        private void Awake()
        {
            EnsureUiInputModule();
            BindButtons();
        }
        private void Start()
        {
            EnsureDamageFeedbackUi();
        }
        private void OnEnable()
        {
            EnsureUiInputModule();
            BindButtons();
            BindEvents();
            EnsureDamageFeedbackUi();
            RefreshAll();
        }
        private void OnDisable()
        {
            if (_inventory != null)
            {
                _inventory.OnChanged -= RefreshAll;
                _inventory.OnPickupFeed -= PushPickupFeed;
                _inventory.OnDamageTaken -= HandleDamageTaken;
            }
            if (_player != null)
            {
                _player.OnMenuModeChanged -= HandleMenuModeChanged;
            }
        }
        private void OnDestroy()
        {
            if (_inventory != null)
            {
                _inventory.OnChanged -= RefreshAll;
                _inventory.OnPickupFeed -= PushPickupFeed;
                _inventory.OnDamageTaken -= HandleDamageTaken;
            }
            if (_player != null)
            {
                _player.OnMenuModeChanged -= HandleMenuModeChanged;
            }
        }
        private void BindButtons()
        {
            Rebind(_equipBtn, OnEquipClicked);
            Rebind(_splitBtn, OnSplitClicked);
            Rebind(_dropBtn, OnDropClicked);
            Rebind(_craftMinusBtn, OnCraftMinusClicked);
            Rebind(_craftPlusBtn, OnCraftPlusClicked);
            Rebind(_craftMaxBtn, OnCraftMaxClicked);
            Rebind(_craftStartBtn, OnCraftStartClicked);
            Rebind(_craftCancelBtn, OnCraftCancelClicked);
            Rebind(_craftCloseBtn, OnResumeClicked);
            Rebind(_invCloseBtn, OnResumeClicked);
            Rebind(_deathRespawnBedBtn, () => { if (_inventory != null) _inventory.RespawnPlayer(true); });
            Rebind(_deathRespawnCampBtn, () => { if (_inventory != null) _inventory.RespawnPlayer(false); });
            Rebind(_deathMainMenuBtn, () =>
            {
                if (_inventory != null) _inventory.RespawnPlayer(false);
                if (_player != null) _player.SetMenuMode(UiMenuMode.StartMenu);
            });
            if (_craftCatButtons != null)
            {
                for (int i = 0; i < _craftCatButtons.Length; i++)
                {
                    int catIdx = i;
                    Rebind(_craftCatButtons[i], () => SelectCategory(catIdx));
                }
            }
            if (_craftRecipeButtons != null)
            {
                for (int i = 0; i < _craftRecipeButtons.Length; i++)
                {
                    int rIdx = i;
                    Rebind(_craftRecipeButtons[i], () => SelectRecipe(rIdx));
                }
            }
        }
        private static void Rebind(Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
        }
        public static void EnsureUiInputModule()
        {
            var es = EventSystem.current;
            if (es == null) es = Object.FindAnyObjectByType<EventSystem>();
            if (es == null)
            {
                var esGo = new GameObject("EventSystem");
                es = esGo.AddComponent<EventSystem>();
            }
            var oldStandalone = es.GetComponent<StandaloneInputModule>();
            if (oldStandalone != null) Destroy(oldStandalone);
            var im = es.GetComponent<InputSystemUIInputModule>();
            if (im == null) im = es.gameObject.AddComponent<InputSystemUIInputModule>();
            if (im.actionsAsset == null || im.point == null || im.leftClick == null)
            {
                im.AssignDefaultActions();
                im.enabled = false;
                im.enabled = true;
            }
        }
        private void BindEvents()
        {
            if (_inventory != null)
            {
                _inventory.OnChanged -= RefreshAll;
                _inventory.OnChanged += RefreshAll;
                _inventory.OnPickupFeed -= PushPickupFeed;
                _inventory.OnPickupFeed += PushPickupFeed;
                _inventory.OnDamageTaken -= HandleDamageTaken;
                _inventory.OnDamageTaken += HandleDamageTaken;
            }
            if (_player != null)
            {
                _player.OnMenuModeChanged -= HandleMenuModeChanged;
                _player.OnMenuModeChanged += HandleMenuModeChanged;
            }
        }
        private void HandleMenuModeChanged(UiMenuMode mode)
        {
            ApplyMenuModeVisuals(mode);
        }
        private void ApplyMenuModeVisuals(UiMenuMode mode)
        {
            _lastMenuMode = mode;
            bool invOpen = mode == UiMenuMode.Inventory;
            bool craftOpen = mode == UiMenuMode.Crafting;
            bool isStart = mode == UiMenuMode.StartMenu;
            bool isDead = mode == UiMenuMode.Dead;
            if (_inventoryOverlay != null) _inventoryOverlay.SetActive(invOpen);
            if (_craftingOverlay != null) _craftingOverlay.SetActive(craftOpen);
            if (_deathOverlay != null) _deathOverlay.SetActive(isDead);
            if (isDead)
            {
                if (_deathCanvasGroup != null) _deathCanvasGroup.alpha = 0f;
                if (_inventory != null)
                {
                    if (_deathCauseText != null) _deathCauseText.text = string.IsNullOrEmpty(_inventory.LastDeathCause) ? "Потеря здоровья" : _inventory.LastDeathCause;
                    int secs = Mathf.Max(0, Mathf.FloorToInt(_inventory.SurvivalSeconds));
                    int mins = secs / 60;
                    int remS = secs % 60;
                    if (_deathStatsText != null) _deathStatsText.text = $"Прожито: {mins} мин {remS} сек  ·  Смертей: {_inventory.DeathCount}";
                    bool hasBed = _inventory.HasRespawnPoint;
                    if (_deathRespawnBedBtn != null)
                    {
                        _deathRespawnBedBtn.interactable = hasBed;
                        var bedImg = _deathRespawnBedBtn.GetComponent<Image>();
                        if (bedImg != null) bedImg.color = hasBed ? new Color(0.89f, 0.86f, 0.80f, 1f) : new Color(0.18f, 0.16f, 0.17f, 0.85f);
                    }
                    if (_deathRespawnBedLabel != null)
                    {
                        _deathRespawnBedLabel.text = hasBed ? "Возродиться у лежанки" : "Лежанка не установлена";
                        _deathRespawnBedLabel.color = hasBed ? new Color(0.08f, 0.09f, 0.10f, 1f) : new Color(0.62f, 0.58f, 0.56f, 0.9f);
                    }
                }
            }
            if (_hotbarRect != null) _hotbarRect.gameObject.SetActive(!isStart && !isDead);
            if (_compassRoot != null) _compassRoot.SetActive(mode == UiMenuMode.None);
            if (_topControlsHint != null) _topControlsHint.SetActive(false);
            if (_toolModePillRoot != null && mode != UiMenuMode.None) _toolModePillRoot.SetActive(false);
            if (_hoverPillRoot != null && mode != UiMenuMode.None) _hoverPillRoot.SetActive(false);
            if (_hotbarItemNameText != null && mode != UiMenuMode.None) _hotbarItemNameText.gameObject.SetActive(false);
            if ((isStart || isDead) && _controlsPanel != null) _controlsPanel.SetActive(false);
            if (_previewRig != null) _previewRig.SetPreviewActive(invOpen);
            if (invOpen) RefreshInventoryOnly();
            else if (craftOpen) RefreshCraftingMenu();
        }
        private void PushPickupFeed(string msg)
        {
            _feedLines.Add(msg);
            if (_feedLines.Count > 4) _feedLines.RemoveAt(0);
            _feedTimer = 3.2f;
            Sprite matchedIcon = ResolveFeedIcon(msg);
            _feedEntries.Add(new PickupFeedEntry { Icon = matchedIcon, Text = msg, Remaining = 3.6f });
            if (_feedEntries.Count > 4) _feedEntries.RemoveAt(0);
        }
        public void PushPickupFeedForTest(string msg)
        {
            PushPickupFeed(msg);
        }
        private static Sprite ResolveFeedIcon(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return null;
            foreach (ItemType t in System.Enum.GetValues(typeof(ItemType)))
            {
                if (t == ItemType.None) continue;
                var def = ItemRegistry.Get(t);
                if (def != null && !string.IsNullOrEmpty(def.DisplayName) && msg.Contains(def.DisplayName))
                {
                    var sp = ItemRegistry.GetIcon(t);
                    if (sp != null) return sp;
                }
            }
            return null;
        }
        private void Update()
        {
            if (_player == null) return;
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame && _controlsPanel != null && _player.ActiveMenu != UiMenuMode.StartMenu)
            {
                _controlsPanel.SetActive(!_controlsPanel.activeSelf);
            }
            UiMenuMode mode = _player.ActiveMenu;
            if (mode != _lastMenuMode)
            {
                ApplyMenuModeVisuals(mode);
            }
            if (mode == UiMenuMode.Dead && _deathCanvasGroup != null && _deathCanvasGroup.alpha < 1f)
            {
                _deathCanvasGroup.alpha = Mathf.MoveTowards(_deathCanvasGroup.alpha, 1f, Time.unscaledDeltaTime * 2.8f);
            }
            bool anyMenu = mode != UiMenuMode.None;
            if (_characterPreviewImage != null && _previewRig != null && _characterPreviewImage.texture != _previewRig.PreviewTexture)
            {
                _characterPreviewImage.texture = _previewRig.PreviewTexture;
            }
            UpdateBars();
            UpdateDamageFeedback(mode);
            UpdateCompassAndEnv(anyMenu);
            UpdatePickupFeedCards(anyMenu);
            UpdateHotbarItemToast(anyMenu);
            UpdateCraftQueueVisuals(anyMenu);
            UpdateCrosshairAndToast(anyMenu);
            if (_basketModeText != null)
            {
                bool showClay = _player.ActiveItem == ItemType.RawClay || _player.ActiveItem == ItemType.PlasterMix;
                bool showLime = _player.ActiveItem == ItemType.LimePlaster;
                bool showTrowel = _player.ActiveItem == ItemType.PlasterTrowel;
                bool showSpear = ItemRegistry.IsSpearItem(_player.ActiveItem);
                bool showTorch = _player.ActiveItem == ItemType.ResinTorch;
                bool showBuild = ItemRegistry.IsPlaceableBuildItem(_player.ActiveItem);
                bool showDig = ItemRegistry.IsDigTool(_player.ActiveItem);
                bool showBucket = _player.ActiveItem == ItemType.ClayBucket;
                bool showPole = IndusBuilder.Building.FreeformFrameSystem.IsFramePoleItem(_player.ActiveItem);
                bool showLeaf = _player.ActiveItem == ItemType.PalmLeaf;
                bool showDirt = _player.ActiveItem == ItemType.Dirt;
                bool toastVisible = _toastPanel != null && _toastPanel.activeSelf;
                bool showToolHint = (showClay || showLime || showTrowel || showSpear || showTorch || showBuild || showDig || showBucket || showPole || showLeaf || showDirt) && !anyMenu && !toastVisible;
                if (_toolModePillRoot != null) _toolModePillRoot.SetActive(showToolHint);
                _basketModeText.gameObject.SetActive(showToolHint);
                if (showTorch)
                {
                    _basketModeText.text = "[F] Зажечь/потушить  |  [ПКМ] Воткнуть в землю  |  [ЛКМ] Обжечь";
                }
                else if (showBuild)
                {
                    if (_cachedBuildingSystem == null) _cachedBuildingSystem = Object.FindAnyObjectByType<IndusBuilder.Building.BuildingPlacementSystem>();
                    bool gridOn = _cachedBuildingSystem != null && _cachedBuildingSystem.IsRelativeGridActive;
                    _basketModeText.text = gridOn
                        ? "Сетка от блока (шаг 0.5м)  |  [R] Поворот 90°  |  [ЛКМ] Поставить"
                        : "[Зажать Tab] Сетка от блока  |  [R] Поворот  |  [ЛКМ] Поставить";
                }
                else if (showTrowel)
                {
                    _basketModeText.text = "[ЛКМ] Обмазка глиной (экономно)  |  [ПКМ] Белая известь";
                }
                else if (showSpear)
                {
                    _basketModeText.text = "[ЛКМ] Удар копьём";
                }
                else if (showLime)
                {
                    _basketModeText.text = "[ЛКМ] Нанести белую известь на стену или грань";
                }
                else if (showPole && IndusBuilder.Building.FreeformFrameSystem.Instance != null)
                {
                    var ff = IndusBuilder.Building.FreeformFrameSystem.Instance;
                    _basketModeText.text = ff.IsStretching
                        ? $"Балка {ff.CurrentStretchLength:F2}м | [ЛКМ] Ставить [Колёсико/R] Длина [ПКМ] Отмена"
                        : $"Каркас ({ff.GetAngleSnapLabel()}) | [ЛКМ] Точка А [ПКМ] Угол [X] Убрать";
                }
                else if (showLeaf)
                {
                    _basketModeText.text = "[ПКМ] Накрыть грань каркаса (2 листа)  |  [X] Снять";
                }
                else if (showDirt)
                {
                    _basketModeText.text = "[ПКМ] Засыпать яму землёй";
                }
                else if (showClay)
                {
                    _basketModeText.text = "[ПКМ] Поставить глину  |  [ЛКМ] Размазать руками";
                }
                else if (showDig)
                {
                    string modeName = _player.DigMode == ShovelDigMode.FlatCut ? "РОВНЫЙ СРЕЗ" : "ПРИРОДНАЯ ЯМА";
                    string toolLbl = ItemRegistry.IsPickaxeItem(_player.ActiveItem) ? "Кирка" : "Копание";
                    _basketModeText.text = $"{toolLbl} [ПКМ]: {modeName}";
                }
                else if (showBucket)
                {
                    _basketModeText.text = "[ЛКМ] Собрать в зоне  |  [ПКМ] Высыпать кучей";
                }
            }
            if (_pickupFeedText != null)
            {
                if (_pickupRows != null && _pickupRows.Length > 0)
                {
                    _pickupFeedText.gameObject.SetActive(false);
                }
                else
                {
                    if (_feedTimer > 0f)
                    {
                        _feedTimer -= Time.deltaTime;
                        if (_feedTimer <= 0f) _feedLines.Clear();
                    }
                    _pickupFeedText.text = _feedLines.Count > 0 ? string.Join("\n", _feedLines) : string.Empty;
                }
            }
            if (_biomeLabelText != null)
            {
                if (_compassRoot != null)
                {
                    _biomeLabelText.gameObject.SetActive(false);
                }
                else
                {
                    _biomeLabelText.gameObject.SetActive(!anyMenu);
                    if (!anyMenu)
                    {
                        _biomeUpdateTimer -= Time.deltaTime;
                        if (_biomeUpdateTimer <= 0f)
                        {
                            _biomeUpdateTimer = 0.35f;
                            var cam = Camera.main;
                            Vector3 p = cam != null ? cam.transform.position : transform.position;
                            var b = VoxelWorldManager.GetBiomeAt(p.x, p.z);
                            _biomeLabelText.text = VoxelWorldManager.GetBiomeLabelRu(b);
                        }
                    }
                }
            }
        }
        private void UpdateCompassAndEnv(bool anyMenu)
        {
            if (_compassRoot == null) return;
            _compassRoot.SetActive(!anyMenu);
            if (anyMenu) return;
            var cam = Camera.main;
            float yaw = cam != null ? Mathf.Repeat(cam.transform.eulerAngles.y, 360f) : 0f;
            if (_compassStrip != null)
            {
                _compassStrip.anchoredPosition = new Vector2(-yaw * 3.0f, 0f);
            }
            if (_compassDegText != null) _compassDegText.text = $"{Mathf.RoundToInt(yaw)}°";
            _biomeUpdateTimer -= Time.deltaTime;
            if (_biomeUpdateTimer <= 0f)
            {
                _biomeUpdateTimer = 0.25f;
                if (_envBiomeText != null)
                {
                    Vector3 p = cam != null ? cam.transform.position : transform.position;
                    _envBiomeText.text = VoxelWorldManager.GetBiomeLabelRu(VoxelWorldManager.GetBiomeAt(p.x, p.z));
                }
                if (_envClockText != null)
                {
                    if (_atmosphere == null) _atmosphere = Object.FindAnyObjectByType<DayNightAtmosphere>();
                    if (_atmosphere != null)
                    {
                        float tod = Mathf.Repeat(_atmosphere.TimeOfDay, 24f);
                        int hh = Mathf.FloorToInt(tod);
                        int mm = Mathf.FloorToInt((tod - hh) * 60f);
                        _envClockText.text = $"{hh:00}:{mm:00}";
                    }
                }
                if (_envTempText != null && _inventory != null)
                {
                    float amb = _inventory.AmbientTemperature;
                    bool cold = amb < 12f || _inventory.IsFreezing;
                    bool hot = amb > 30f;
                    Color tc = _inventory.IsFreezing ? new Color(0.45f, 0.78f, 1f, 1f) : (cold ? new Color(0.72f, 0.87f, 0.96f, 1f) : (hot ? new Color(0.95f, 0.65f, 0.36f, 1f) : new Color(0.92f, 0.90f, 0.86f, 1f)));
                    _envTempText.text = $"{(amb >= 0f ? "+" : "")}{Mathf.RoundToInt(amb)}°C";
                    _envTempText.color = tc;
                    if (_envTempIcon != null) _envTempIcon.color = tc;
                }
            }
        }
        private void UpdatePickupFeedCards(bool anyMenu)
        {
            if (_pickupRows == null || _pickupRows.Length == 0) return;
            for (int i = _feedEntries.Count - 1; i >= 0; i--)
            {
                _feedEntries[i].Remaining -= Time.deltaTime;
                if (_feedEntries[i].Remaining <= 0f) _feedEntries.RemoveAt(i);
            }
            for (int i = 0; i < _pickupRows.Length; i++)
            {
                var row = _pickupRows[i];
                if (row.Root == null) continue;
                int eIdx = _feedEntries.Count - 1 - i;
                bool show = !anyMenu && eIdx >= 0;
                row.Root.SetActive(show);
                if (!show) continue;
                var e = _feedEntries[eIdx];
                if (row.Text != null) row.Text.text = e.Text;
                if (row.Icon != null)
                {
                    row.Icon.sprite = e.Icon;
                    row.Icon.enabled = e.Icon != null;
                }
                if (row.Group != null)
                {
                    row.Group.alpha = e.Remaining < 0.65f ? Mathf.Clamp01(e.Remaining / 0.65f) : 1f;
                }
            }
        }
        private void UpdateHotbarItemToast(bool anyMenu)
        {
            if (_hotbarItemNameText == null || _player == null) return;
            ItemType active = _player.ActiveItem;
            if (active != _lastActiveHotbarItem)
            {
                _lastActiveHotbarItem = active;
                _hotbarNameTimer = active != ItemType.None ? 1.9f : 0f;
            }
            bool show = !anyMenu && _hotbarNameTimer > 0f && active != ItemType.None;
            _hotbarItemNameText.gameObject.SetActive(show);
            if (!show) return;
            _hotbarNameTimer -= Time.deltaTime;
            var def = ItemRegistry.Get(active);
            _hotbarItemNameText.text = def != null ? def.DisplayName : active.ToString();
            float a = _hotbarNameTimer < 0.45f ? Mathf.Clamp01(_hotbarNameTimer / 0.45f) : 1f;
            var c = _hotbarItemNameText.color;
            c.a = a;
            _hotbarItemNameText.color = c;
        }
        private void UpdateBars()
        {
            if (_inventory == null) return;
            if (_healthFill != null) RustSlotView.SetProgressBarFill(_healthFill, Mathf.Clamp01(_inventory.Health / 100f));
            if (_healthVal != null) _healthVal.text = Mathf.RoundToInt(_inventory.Health).ToString();
            if (_hungerFill != null) RustSlotView.SetProgressBarFill(_hungerFill, Mathf.Clamp01(_inventory.Hunger / 100f));
            if (_hungerVal != null) _hungerVal.text = Mathf.RoundToInt(_inventory.Hunger).ToString();
            if (_thirstFill != null) RustSlotView.SetProgressBarFill(_thirstFill, Mathf.Clamp01(_inventory.Thirst / 100f));
            if (_thirstVal != null) _thirstVal.text = Mathf.RoundToInt(_inventory.Thirst).ToString();
            if (_warmthFill != null)
            {
                float t01 = Mathf.Clamp01((_inventory.BodyTemperature - 32.0f) / 5.5f);
                RustSlotView.SetProgressBarFill(_warmthFill, t01);
                _warmthFill.color = _inventory.IsFreezing
                    ? new Color(0.36f, 0.65f, 0.88f, 1f)
                    : ((_inventory.IsHotWarning || _inventory.IsOverheating)
                        ? new Color(0.86f, 0.38f, 0.28f, 1f)
                        : (_inventory.AmbientTemperature > 30f ? new Color(0.88f, 0.56f, 0.24f, 1f) : new Color(0.84f, 0.62f, 0.32f, 1f)));
            }
            if (_warmthVal != null) _warmthVal.text = $"{_inventory.BodyTemperature:F1}°";
            if (_tempLabelText != null)
            {
                if (_compassRoot != null)
                {
                    _tempLabelText.gameObject.SetActive(false);
                }
                else
                {
                    bool hideInStart = _player != null && _player.ActiveMenu == UiMenuMode.StartMenu;
                    _tempLabelText.gameObject.SetActive(!hideInStart);
                    bool cold = _inventory.AmbientTemperature < 12f || _inventory.IsFreezing;
                    string col = _inventory.IsFreezing ? "#82CFFF" : (cold ? "#BFDFF5" : (_inventory.AmbientTemperature > 30f ? "#F0A868" : "#E8E4DA"));
                    _tempLabelText.text = $"<color={col}>{_inventory.BodyTemperature:F1}°C · {(_inventory.AmbientTemperature >= 0f ? "+" : "")}{Mathf.RoundToInt(_inventory.AmbientTemperature)}°</color>";
                }
            }
            if (_frostVignetteImg != null)
            {
                bool hideVig = _player != null && (_player.ActiveMenu == UiMenuMode.StartMenu || _player.ActiveMenu == UiMenuMode.Dead);
                float cold01 = Mathf.Clamp01((35.8f - _inventory.BodyTemperature) / 3.2f);
                var fc = _frostVignetteImg.color;
                fc.a = hideVig ? 0f : (cold01 * (_inventory.IsFreezing ? 0.56f + Mathf.Sin(Time.unscaledTime * 4.5f) * 0.08f : 0.30f));
                _frostVignetteImg.color = fc;
                _frostVignetteImg.gameObject.SetActive(!hideVig && cold01 > 0.02f);
            }
            if (!_barBaseColorsCached)
            {
                if (_healthFill != null) _healthBaseColor = _healthFill.color;
                if (_hungerFill != null) _hungerBaseColor = _hungerFill.color;
                if (_thirstFill != null) _thirstBaseColor = _thirstFill.color;
                _barBaseColorsCached = true;
            }
            float pulseFast = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f);
            float pulseSlow = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.2f);
            if (_hpFlashTimer > 0f)
            {
                _hpFlashTimer = Mathf.Max(0f, _hpFlashTimer - Time.unscaledDeltaTime);
                float f = _hpFlashTimer / 0.35f;
                if (_healthFill != null) _healthFill.color = Color.Lerp(_healthBaseColor, Color.white, f * 0.78f);
                if (_healthVal != null) _healthVal.color = Color.Lerp(Color.white, new Color(1f, 0.45f, 0.42f, 1f), f);
            }
            else if (_inventory.Health < 30f)
            {
                if (_healthFill != null) _healthFill.color = Color.Lerp(_healthBaseColor, new Color(1f, 0.18f, 0.16f, 1f), pulseFast * 0.75f);
                if (_healthVal != null) _healthVal.color = Color.Lerp(new Color(0.95f, 0.93f, 0.90f, 1f), new Color(1f, 0.38f, 0.35f, 1f), pulseFast);
            }
            else
            {
                if (_healthFill != null) _healthFill.color = _healthBaseColor;
                if (_healthVal != null) _healthVal.color = new Color(0.95f, 0.93f, 0.90f, 1f);
            }
            if (_inventory.IsStarving)
            {
                if (_hungerFill != null) _hungerFill.color = Color.Lerp(_hungerBaseColor, new Color(0.96f, 0.25f, 0.16f, 1f), pulseFast * 0.85f);
                if (_hungerVal != null) _hungerVal.color = Color.Lerp(new Color(0.95f, 0.93f, 0.90f, 1f), new Color(1f, 0.48f, 0.28f, 1f), pulseFast);
            }
            else if (_inventory.IsHungryWarning)
            {
                if (_hungerFill != null) _hungerFill.color = Color.Lerp(_hungerBaseColor, new Color(0.98f, 0.44f, 0.16f, 1f), pulseSlow * 0.65f);
                if (_hungerVal != null) _hungerVal.color = new Color(0.98f, 0.74f, 0.42f, 1f);
            }
            else
            {
                if (_hungerFill != null) _hungerFill.color = _hungerBaseColor;
                if (_hungerVal != null) _hungerVal.color = new Color(0.95f, 0.93f, 0.90f, 1f);
            }
            if (_inventory.IsDehydrated)
            {
                if (_thirstFill != null) _thirstFill.color = Color.Lerp(_thirstBaseColor, new Color(0.90f, 0.26f, 0.36f, 1f), pulseFast * 0.85f);
                if (_thirstVal != null) _thirstVal.color = Color.Lerp(new Color(0.95f, 0.93f, 0.90f, 1f), new Color(0.56f, 0.84f, 1f, 1f), pulseFast);
            }
            else if (_inventory.IsThirstyWarning)
            {
                if (_thirstFill != null) _thirstFill.color = Color.Lerp(_thirstBaseColor, new Color(0.36f, 0.76f, 0.98f, 1f), pulseSlow * 0.65f);
                if (_thirstVal != null) _thirstVal.color = new Color(0.62f, 0.86f, 0.98f, 1f);
            }
            else
            {
                if (_thirstFill != null) _thirstFill.color = _thirstBaseColor;
                if (_thirstVal != null) _thirstVal.color = new Color(0.95f, 0.93f, 0.90f, 1f);
            }
            if (_warmthVal != null)
            {
                if (_inventory.IsFreezing) _warmthVal.color = Color.Lerp(new Color(0.68f, 0.90f, 1f, 1f), new Color(0.32f, 0.74f, 1f, 1f), pulseFast);
                else if (_inventory.IsOverheating) _warmthVal.color = Color.Lerp(new Color(1f, 0.74f, 0.42f, 1f), new Color(1f, 0.32f, 0.20f, 1f), pulseFast);
                else _warmthVal.color = new Color(0.95f, 0.93f, 0.90f, 1f);
            }
            if (_warmthFill != null && _inventory.IsOverheating)
            {
                _warmthFill.color = Color.Lerp(new Color(0.92f, 0.40f, 0.20f, 1f), new Color(1f, 0.22f, 0.14f, 1f), pulseFast * 0.75f);
            }
        }
        private void UpdateCraftQueueVisuals(bool anyMenu)
        {
            if (_inventory == null) return;
            bool hasQueue = _inventory.CraftQueue.Count > 0;
            if (_miniCraftPanel != null) _miniCraftPanel.SetActive(hasQueue && !anyMenu);
            if (_craftQueuePanel != null) _craftQueuePanel.SetActive(hasQueue);
            if (!hasQueue) return;
            var cur = _inventory.CraftQueue[0];
            if (cur.RecipeIndex < 0 || cur.RecipeIndex >= ItemRegistry.Recipes.Length) return;
            var r = ItemRegistry.Recipes[cur.RecipeIndex];
            float progress = cur.TotalTime > 0.01f ? Mathf.Clamp01(1f - cur.RemainingTime / cur.TotalTime) : 1f;
            Sprite sp = ItemRegistry.GetIcon(r.OutputItem);
            if (_miniCraftPanel != null && !anyMenu)
            {
                if (_miniCraftIcon != null)
                {
                    _miniCraftIcon.sprite = sp;
                    _miniCraftIcon.enabled = sp != null;
                }
                if (_miniCraftFill != null) RustSlotView.SetProgressBarFill(_miniCraftFill, progress);
                if (_miniCraftText != null) _miniCraftText.text = $"{r.Title}  {cur.RemainingTime:F1}с  [{_inventory.CraftQueue.Count}]";
            }
            if (_craftQueuePanel != null)
            {
                if (_craftQueueIcon != null)
                {
                    _craftQueueIcon.sprite = sp;
                    _craftQueueIcon.enabled = sp != null;
                }
                if (_craftQueueTitle != null) _craftQueueTitle.text = $"{r.Title} (в очереди: {_inventory.CraftQueue.Count})";
                if (_craftQueueFill != null) RustSlotView.SetProgressBarFill(_craftQueueFill, progress);
                if (_craftQueueTime != null) _craftQueueTime.text = $"{cur.RemainingTime:F1} сек";
            }
        }
        private void UpdateCrosshairAndToast(bool anyMenu)
        {
            if (_crosshairDot != null)
            {
                _crosshairDot.gameObject.SetActive(!anyMenu && _crosshairMode != 2);
                float sz = _crosshairMode == 1 ? 14f : 10f;
                _crosshairDot.rectTransform.sizeDelta = new Vector2(sz, sz);
                _crosshairDot.color = _player.HoverTone switch
                {
                    CrosshairTone.Allowed => new Color(0.55f, 0.85f, 0.50f, 0.96f),
                    CrosshairTone.Blocked => new Color(0.88f, 0.35f, 0.30f, 0.96f),
                    CrosshairTone.Interact => new Color(0.92f, 0.72f, 0.32f, 0.96f),
                    _ => new Color(0.94f, 0.93f, 0.90f, 0.88f)
                };
            }
            if (_hoverPillRoot != null) _hoverPillRoot.SetActive(false);
            if (_hoverLabelText != null) _hoverLabelText.gameObject.SetActive(false);
            if (_toastPanel != null && _tutorial != null)
            {
                string toast = _tutorial.ActiveToast;
                bool show = !string.IsNullOrEmpty(toast) && !anyMenu;
                _toastPanel.SetActive(show);
                if (show)
                {
                    if (_toastText != null) _toastText.text = toast;
                    if (_toastBg != null) _toastBg.color = _tutorial.IsToastWarning ? new Color(0.18f, 0.08f, 0.08f, 0.90f) : new Color(0.08f, 0.09f, 0.10f, 0.88f);
                    if (_toastAccent != null) _toastAccent.color = _tutorial.IsToastWarning ? new Color(0.88f, 0.36f, 0.30f, 1f) : new Color(0.89f, 0.86f, 0.80f, 1f);
                }
            }
        }
        public void RefreshInventoryOnly()
        {
            if (_inventory == null) return;
            int activeHot = _inventory.SelectedHotbarIndex;
            bool invOpen = _player != null && _player.ActiveMenu == UiMenuMode.Inventory;
            for (int i = 0; i < PlayerInventory.HotbarSize; i++)
            {
                var slot = _inventory.GetHotbar(i);
                bool sel = i == activeHot || (invOpen && _selectedContainer == 0 && _selectedIdx == i);
                if (_hudHotbarSlots != null && i < _hudHotbarSlots.Length && _hudHotbarSlots[i] != null)
                {
                    _hudHotbarSlots[i].SetData(slot, sel, (i + 1).ToString());
                }
            }
            for (int i = 0; i < PlayerInventory.MainSize; i++)
            {
                if (_invMainSlots != null && i < _invMainSlots.Length && _invMainSlots[i] != null)
                {
                    bool sel = _selectedContainer == 1 && _selectedIdx == i;
                    _invMainSlots[i].SetData(_inventory.GetMain(i), sel);
                }
            }
            string[] eqHints = { "Голова", "Торс", "Ноги", "Обувь", "Рюкзак" };
            for (int i = 0; i < PlayerInventory.EquipSize; i++)
            {
                if (_invEquipSlots != null && i < _invEquipSlots.Length && _invEquipSlots[i] != null)
                {
                    bool sel = _selectedContainer == 2 && _selectedIdx == i;
                    _invEquipSlots[i].SetData(_inventory.GetEquip(i), sel, eqHints[i]);
                }
            }
            if (_charArmorText != null)
            {
                string armStr = Mathf.RoundToInt(_inventory.TotalArmor).ToString();
                if (_charArmorText.text != armStr) _charArmorText.text = armStr;
            }
            if (_charWarmthText != null)
            {
                string wStr = Mathf.RoundToInt(_inventory.TotalWarmth).ToString();
                if (_charWarmthText.text != wStr) _charWarmthText.text = wStr;
            }
            RefreshInspector();
            UpdateCraftQueueVisuals(_player != null && _player.IsPaused);
        }
        public void RefreshAll()
        {
            if (_inventory == null) return;
            RefreshInventoryOnly();
            if (_craftingOverlay != null && _craftingOverlay.activeInHierarchy)
            {
                RefreshCraftingMenu();
            }
        }
        private ItemSlotData GetSlot(int container, int idx)
        {
            if (_inventory == null) return default;
            return container switch
            {
                0 => _inventory.GetHotbar(idx),
                1 => _inventory.GetMain(idx),
                2 => _inventory.GetEquip(idx),
                _ => default
            };
        }
        private void RefreshInspector()
        {
            var slot = GetSlot(_selectedContainer, _selectedIdx);
            if (slot.IsEmpty)
            {
                if (_inspectorPanel != null) _inspectorPanel.SetActive(false);
                if (_equipBtn != null) _equipBtn.gameObject.SetActive(false);
                if (_splitBtn != null) _splitBtn.gameObject.SetActive(false);
                if (_dropBtn != null) _dropBtn.gameObject.SetActive(false);
                return;
            }
            if (_inspectorPanel != null) _inspectorPanel.SetActive(true);
            var def = ItemRegistry.Get(slot.Item);
            if (_inspectIcon != null)
            {
                Sprite sp = ItemRegistry.GetIcon(slot.Item);
                _inspectIcon.sprite = sp;
                _inspectIcon.enabled = sp != null;
            }
            if (_inspectTitle != null) _inspectTitle.text = def != null ? $"{def.DisplayName} (x{slot.Count})" : slot.Item.ToString();
            if (_inspectDesc != null)
            {
                string desc = def != null ? def.Description : string.Empty;
                if (def != null && def.MaxDurability > 0f)
                {
                    float curDur = slot.Durability > 0f ? slot.Durability : def.MaxDurability;
                    desc = $"{desc}\n<color=#9C988F>Прочность: {Mathf.CeilToInt(curDur)} / {Mathf.RoundToInt(def.MaxDurability)}</color>";
                }
                _inspectDesc.text = desc;
            }
            bool isWearable = def != null && def.EquipSlot != EquipSlotType.None;
            if (_equipBtn != null)
            {
                _equipBtn.gameObject.SetActive(isWearable);
                if (_equipBtnText != null) _equipBtnText.text = _selectedContainer == 2 ? "Снять" : "Одеть";
            }
            if (_splitBtn != null) _splitBtn.gameObject.SetActive(_selectedContainer != 2 && slot.Count > 1);
            if (_dropBtn != null) _dropBtn.gameObject.SetActive(true);
        }
        public void SelectCategory(int catIndex)
        {
            _selectedCategory = Mathf.Clamp(catIndex, 0, CategoryFilter.Length - 1);
            string filter = CategoryFilter[_selectedCategory];
            if (!string.IsNullOrEmpty(filter) && _selectedRecipeIdx >= 0 && _selectedRecipeIdx < ItemRegistry.Recipes.Length)
            {
                if (ItemRegistry.Recipes[_selectedRecipeIdx].Category != filter)
                {
                    for (int i = 0; i < ItemRegistry.Recipes.Length; i++)
                    {
                        if (ItemRegistry.Recipes[i].Category == filter)
                        {
                            _selectedRecipeIdx = i;
                            break;
                        }
                    }
                }
            }
            _craftAmount = 1;
            if (_craftScrollRect != null) _craftScrollRect.verticalNormalizedPosition = 1f;
            RefreshCraftingMenu();
        }
        public void SelectRecipe(int recipeIndex)
        {
            if (recipeIndex < 0 || recipeIndex >= ItemRegistry.Recipes.Length) return;
            _selectedRecipeIdx = recipeIndex;
            _craftAmount = 1;
            RefreshCraftingMenu();
        }
        private void RefreshCraftingMenu()
        {
            if (_inventory == null) return;
            if (_craftCatBgs != null)
            {
                for (int i = 0; i < _craftCatBgs.Length; i++)
                {
                    bool activeCat = i == _selectedCategory;
                    if (_craftCatBgs[i] != null)
                    {
                        _craftCatBgs[i].color = activeCat
                            ? new Color(0.14f, 0.15f, 0.16f, 0.95f)
                            : new Color(0f, 0f, 0f, 0f);
                    }
                    if (_craftCatAccents != null && i < _craftCatAccents.Length && _craftCatAccents[i] != null)
                    {
                        _craftCatAccents[i].SetActive(activeCat);
                    }
                    if (_craftCatLabels != null && i < _craftCatLabels.Length && _craftCatLabels[i] != null)
                    {
                        _craftCatLabels[i].color = activeCat
                            ? new Color(0.95f, 0.94f, 0.91f, 1f)
                            : new Color(0.61f, 0.59f, 0.56f, 1f);
                    }
                }
            }
            if (_craftCatCountTexts != null && _craftCatCountTexts.Length >= 4)
            {
                int cAll = ItemRegistry.Recipes.Length;
                int cTool = 0;
                int cBuild = 0;
                int cCloth = 0;
                for (int i = 0; i < ItemRegistry.Recipes.Length; i++)
                {
                    string cat = ItemRegistry.Recipes[i].Category;
                    if (cat == "Инструменты") cTool++;
                    else if (cat == "Стройка") cBuild++;
                    else if (cat == "Одежда") cCloth++;
                }
                string s0 = cAll.ToString();
                string s1 = cTool.ToString();
                string s2 = cBuild.ToString();
                string s3 = cCloth.ToString();
                if (_craftCatCountTexts[0] != null && _craftCatCountTexts[0].text != s0) _craftCatCountTexts[0].text = s0;
                if (_craftCatCountTexts[1] != null && _craftCatCountTexts[1].text != s1) _craftCatCountTexts[1].text = s1;
                if (_craftCatCountTexts[2] != null && _craftCatCountTexts[2].text != s2) _craftCatCountTexts[2].text = s2;
                if (_craftCatCountTexts[3] != null && _craftCatCountTexts[3].text != s3) _craftCatCountTexts[3].text = s3;
            }
            string filter = CategoryFilter[Mathf.Clamp(_selectedCategory, 0, CategoryFilter.Length - 1)];
            int visibleCount = 0;
            if (_craftRecipeButtons != null)
            {
                for (int i = 0; i < _craftRecipeButtons.Length && i < ItemRegistry.Recipes.Length; i++)
                {
                    var r = ItemRegistry.Recipes[i];
                    bool visible = string.IsNullOrEmpty(filter) || r.Category == filter;
                    if (_craftRecipeButtons[i] != null) _craftRecipeButtons[i].gameObject.SetActive(visible);
                    if (!visible) continue;
                    visibleCount++;
                    bool canCraft = _inventory.CanCraft(i, 1);
                    bool selected = i == _selectedRecipeIdx;
                    if (_craftRecipeBgs != null && i < _craftRecipeBgs.Length && _craftRecipeBgs[i] != null)
                    {
                        _craftRecipeBgs[i].color = selected
                            ? new Color(0.17f, 0.18f, 0.19f, 0.95f)
                            : new Color(0.09f, 0.10f, 0.11f, 0.55f);
                    }
                    if (_craftRecipeAccents != null && i < _craftRecipeAccents.Length && _craftRecipeAccents[i] != null)
                    {
                        _craftRecipeAccents[i].SetActive(selected);
                    }
                    if (_craftRecipeDots != null && i < _craftRecipeDots.Length && _craftRecipeDots[i] != null)
                    {
                        _craftRecipeDots[i].gameObject.SetActive(canCraft);
                    }
                    if (_craftRecipeIcons != null && i < _craftRecipeIcons.Length && _craftRecipeIcons[i] != null)
                    {
                        Sprite rsp = ItemRegistry.GetIcon(r.OutputItem);
                        _craftRecipeIcons[i].sprite = rsp;
                        _craftRecipeIcons[i].enabled = rsp != null;
                    }
                    if (_craftRecipeLabels != null && i < _craftRecipeLabels.Length && _craftRecipeLabels[i] != null)
                    {
                        string nextLbl = $"{r.Title}\n<size=11><color=#8E8A82>{r.CraftTime:F1} с · ×{r.OutputCount}</color></size>";
                        if (_craftRecipeLabels[i].text != nextLbl) _craftRecipeLabels[i].text = nextLbl;
                        _craftRecipeLabels[i].color = canCraft ? new Color(0.94f, 0.93f, 0.89f, 1f) : new Color(0.71f, 0.69f, 0.65f, 1f);
                    }
                }
            }
            if (_craftHeaderCountText != null) _craftHeaderCountText.text = $"{visibleCount} рецептов";
            if (_selectedRecipeIdx < 0 || _selectedRecipeIdx >= ItemRegistry.Recipes.Length) return;
            var selR = ItemRegistry.Recipes[_selectedRecipeIdx];
            var outDef = ItemRegistry.Get(selR.OutputItem);
            if (_craftPreviewIcon != null)
            {
                Sprite sp = ItemRegistry.GetIcon(selR.OutputItem);
                _craftPreviewIcon.sprite = sp;
                _craftPreviewIcon.enabled = sp != null;
            }
            bool wbOk = _inventory.IsWorkbenchAvailable();
            if (_craftPreviewTitle != null) _craftPreviewTitle.text = $"{selR.Title} ×{selR.OutputCount * _craftAmount}";
            if (_craftPreviewMeta != null)
            {
                string wbTag = selR.RequiresWorkbench
                    ? (wbOk ? "  ·  <color=#78BD70>Верстак рядом</color>" : "  ·  <color=#D4A459>Нужен верстак</color>")
                    : string.Empty;
                _craftPreviewMeta.text = $"{selR.Category}  ·  {selR.CraftTime * _craftAmount:F1} с{wbTag}";
            }
            if (_craftPreviewDesc != null) _craftPreviewDesc.text = outDef != null ? outDef.Description : string.Empty;
            UpdateCostRow(_craftCost1Row, _craftCost1Icon, _craftCost1Name, _craftCost1Count, selR.Req1, selR.Req1Count * _craftAmount);
            UpdateCostRow(_craftCost2Row, _craftCost2Icon, _craftCost2Name, _craftCost2Count, selR.Req2, selR.Req2Count * _craftAmount);
            if (_craftAmountText != null) _craftAmountText.text = _craftAmount.ToString();
            bool needWb = selR.RequiresWorkbench && !wbOk;
            bool enough = _inventory.CanCraft(_selectedRecipeIdx, _craftAmount);
            if (_craftStartBtn != null) _craftStartBtn.interactable = enough;
            if (_craftStartBtnBg != null)
            {
                _craftStartBtnBg.color = enough
                    ? new Color(0.89f, 0.86f, 0.80f, 1f)
                    : new Color(0.15f, 0.17f, 0.18f, 0.96f);
            }
            if (_craftStartBtnText != null)
            {
                if (needWb)
                {
                    _craftStartBtnText.text = "Подойдите к верстаку";
                    _craftStartBtnText.color = new Color(0.83f, 0.64f, 0.35f, 1f);
                }
                else
                {
                    _craftStartBtnText.text = enough ? $"Скрафтить · {selR.CraftTime * _craftAmount:F1} с" : "Недостаточно ресурсов";
                    _craftStartBtnText.color = enough
                        ? new Color(0.08f, 0.09f, 0.10f, 1f)
                        : new Color(0.58f, 0.56f, 0.52f, 1f);
                }
            }
        }
        private void UpdateCostRow(GameObject row, Image icon, TextMeshProUGUI nameTxt, TextMeshProUGUI countTxt, ItemType item, int needed)
        {
            bool show = item != ItemType.None && needed > 0;
            if (row != null) row.SetActive(show);
            if (!show) return;
            var def = ItemRegistry.Get(item);
            int have = _inventory != null ? _inventory.GetCount(item) : 0;
            if (icon != null)
            {
                Sprite sp = ItemRegistry.GetIcon(item);
                icon.sprite = sp;
                icon.enabled = sp != null;
            }
            if (nameTxt != null) nameTxt.text = def != null ? def.DisplayName : item.ToString();
            if (countTxt != null)
            {
                countTxt.text = $"{have} / {needed}";
                countTxt.color = have >= needed ? new Color(0.47f, 0.74f, 0.44f, 1f) : new Color(0.85f, 0.41f, 0.36f, 1f);
            }
        }
        public void HandleSlotSelect(int container, int idx)
        {
            _selectedContainer = container;
            _selectedIdx = idx;
            if (container == 0 && _player != null && !_player.IsPaused) _player.SelectHotbarSlot(idx);
            RefreshAll();
        }
        public void HandleSlotSplit(int container, int idx)
        {
            if (_inventory == null) return;
            _inventory.SplitSlot(container, idx);
            _selectedContainer = container;
            _selectedIdx = idx;
            RefreshAll();
        }
        public void HandleSlotRightClick(int container, int idx)
        {
            if (_inventory == null) return;
            var slot = GetSlot(container, idx);
            if (!slot.IsEmpty && ItemRegistry.IsEdibleItem(slot.Item))
            {
                _inventory.ConsumeEdible(slot.Item);
                RefreshAll();
                return;
            }
            _inventory.ToggleEquip(container, idx);
            _selectedContainer = container;
            _selectedIdx = idx;
            RefreshAll();
        }
        public void BeginDragSlot(int container, int idx, Vector2 pos)
        {
            var slot = GetSlot(container, idx);
            if (slot.IsEmpty) return;
            _dragContainer = container;
            _dragIdx = idx;
            _droppedOnValidSlot = false;
            if (_dragGhost != null)
            {
                _dragGhost.sprite = ItemRegistry.GetIcon(slot.Item);
                _dragGhost.enabled = _dragGhost.sprite != null;
                _dragGhost.raycastTarget = false;
                _dragGhost.gameObject.SetActive(true);
                _dragGhost.rectTransform.position = pos;
            }
        }
        public void UpdateDragSlot(Vector2 pos)
        {
            if (_dragGhost != null && _dragGhost.gameObject.activeSelf)
            {
                _dragGhost.rectTransform.position = pos;
            }
        }
        public void EndDragSlot(PointerEventData eventData = null)
        {
            if (_dragContainer >= 0 && !_droppedOnValidSlot && eventData != null && _inventory != null && _player != null)
            {
                bool inInv = _inventoryWindowRect != null && RectTransformUtility.RectangleContainsScreenPoint(_inventoryWindowRect, eventData.position, eventData.pressEventCamera);
                bool inHot = _hotbarRect != null && RectTransformUtility.RectangleContainsScreenPoint(_hotbarRect, eventData.position, eventData.pressEventCamera);
                if (!inInv && !inHot)
                {
                    Vector3 dropPos = _player.HandAnchor != null ? _player.HandAnchor.position + _player.HandAnchor.forward * 0.65f : Vector3.up * 1.5f;
                    Vector3 impulse = (_player.HandAnchor != null ? _player.HandAnchor.forward * 2.0f : Vector3.forward * 2f) + Vector3.up * 1.0f;
                    _inventory.DropSlot(_dragContainer, _dragIdx, dropPos, impulse);
                }
            }
            _dragContainer = -1;
            _dragIdx = -1;
            _droppedOnValidSlot = false;
            if (_dragGhost != null) _dragGhost.gameObject.SetActive(false);
        }
        public void DropOnSlot(int dstContainer, int dstIdx)
        {
            _droppedOnValidSlot = true;
            if (_dragContainer >= 0 && _inventory != null)
            {
                _inventory.MoveOrSwap(_dragContainer, _dragIdx, dstContainer, dstIdx);
                _selectedContainer = dstContainer;
                _selectedIdx = dstIdx;
            }
            _dragContainer = -1;
            _dragIdx = -1;
            if (_dragGhost != null) _dragGhost.gameObject.SetActive(false);
            RefreshAll();
        }
        public void OnEquipClicked()
        {
            if (_inventory == null || _selectedContainer < 0) return;
            _inventory.ToggleEquip(_selectedContainer, _selectedIdx);
            RefreshAll();
        }
        public void OnSplitClicked()
        {
            if (_inventory == null || _selectedContainer < 0) return;
            _inventory.SplitSlot(_selectedContainer, _selectedIdx);
            RefreshAll();
        }
        public void OnDropClicked()
        {
            if (_inventory == null || _selectedContainer < 0 || _player == null) return;
            Vector3 dropPos = _player.HandAnchor != null ? _player.HandAnchor.position + _player.HandAnchor.forward * 0.65f : Vector3.up * 1.2f;
            Vector3 impulse = (_player.HandAnchor != null ? _player.HandAnchor.forward * 2.0f : Vector3.forward * 2f) + Vector3.up * 1.0f;
            _inventory.DropSlot(_selectedContainer, _selectedIdx, dropPos, impulse);
            RefreshAll();
        }
        public void OnCraftMinusClicked()
        {
            _craftAmount = Mathf.Max(1, _craftAmount - 1);
            RefreshCraftingMenu();
        }
        public void OnCraftPlusClicked()
        {
            _craftAmount = Mathf.Min(99, _craftAmount + 1);
            RefreshCraftingMenu();
        }
        public void OnCraftMaxClicked()
        {
            if (_inventory == null) return;
            int mx = _inventory.GetMaxCraftable(_selectedRecipeIdx);
            _craftAmount = Mathf.Max(1, mx);
            RefreshCraftingMenu();
        }
        public void OnCraftStartClicked()
        {
            if (_inventory == null) return;
            if (_inventory.EnqueueCraft(_selectedRecipeIdx, _craftAmount))
            {
                _craftAmount = 1;
            }
            RefreshAll();
        }
        public void OnCraftCancelClicked()
        {
            if (_inventory == null || _inventory.CraftQueue.Count == 0) return;
            _inventory.CancelCraftAt(0);
            RefreshAll();
        }
        public void OnResumeClicked()
        {
            if (_player != null) _player.SetMenuMode(UiMenuMode.None);
        }
        public void OnReturnToCampClicked()
        {
            if (_player != null) _player.ReturnToCamp();
        }
        private void HandleDamageTaken(DamageSource source, float dmg, Vector3? attackerWorldPos)
        {
            _hpFlashTimer = 0.35f;
            if (source == DamageSource.Enemy)
            {
                _dmgVigColor = new Color(0.80f, 0.13f, 0.12f, 1f);
                _dmgVigPeakAlpha = 0.58f;
                _dmgVigDuration = 0.70f;
                _dmgVigTimer = _dmgVigDuration;
                _lastEnemyDmg = dmg;
                _enemyBadgeTimer = 1.8f;
                if (attackerWorldPos.HasValue)
                {
                    _lastAttackerPos = attackerWorldPos.Value;
                    _damageDirTimer = 1.05f;
                }
            }
            else if (source == DamageSource.Hunger)
            {
                _dmgVigColor = new Color(0.79f, 0.32f, 0.13f, 1f);
                _dmgVigPeakAlpha = 0.36f;
                _dmgVigDuration = 0.85f;
                _dmgVigTimer = _dmgVigDuration;
            }
            else if (source == DamageSource.Thirst)
            {
                _dmgVigColor = new Color(0.46f, 0.27f, 0.44f, 1f);
                _dmgVigPeakAlpha = 0.36f;
                _dmgVigDuration = 0.85f;
                _dmgVigTimer = _dmgVigDuration;
            }
            else if (source == DamageSource.Heat)
            {
                _dmgVigColor = new Color(0.87f, 0.39f, 0.12f, 1f);
                _dmgVigPeakAlpha = 0.40f;
                _dmgVigDuration = 0.85f;
                _dmgVigTimer = _dmgVigDuration;
            }
            else if (source == DamageSource.Cold)
            {
                _dmgVigColor = new Color(0.32f, 0.66f, 0.94f, 1f);
                _dmgVigPeakAlpha = 0.34f;
                _dmgVigDuration = 0.80f;
                _dmgVigTimer = _dmgVigDuration;
            }
            else
            {
                _dmgVigColor = new Color(0.80f, 0.13f, 0.12f, 1f);
                _dmgVigPeakAlpha = 0.45f;
                _dmgVigDuration = 0.60f;
                _dmgVigTimer = _dmgVigDuration;
            }
        }
        private void EnsureDamageFeedbackUi()
        {
            if (_damageVignetteImg != null) return;
            Canvas canvas = GetComponentInParent<Canvas>();
            Transform root = canvas != null ? canvas.transform : transform;
            if (_radialVignetteSprite == null) _radialVignetteSprite = CreateRadialVignetteSprite(256);
            if (_frostVignetteImg != null)
            {
                _frostVignetteImg.sprite = _radialVignetteSprite;
                _frostVignetteImg.type = Image.Type.Simple;
                _frostVignetteImg.raycastTarget = false;
                _frostVignetteImg.color = new Color(0.55f, 0.82f, 1f, 0f);
            }
            int insertIdx = _frostVignetteImg != null ? _frostVignetteImg.transform.GetSiblingIndex() + 1 : 0;
            var dmgGo = new GameObject("DamageVignette", typeof(RectTransform), typeof(Image));
            dmgGo.transform.SetParent(root, false);
            dmgGo.transform.SetSiblingIndex(insertIdx);
            var dmgRt = dmgGo.GetComponent<RectTransform>();
            dmgRt.anchorMin = Vector2.zero;
            dmgRt.anchorMax = Vector2.one;
            dmgRt.offsetMin = Vector2.zero;
            dmgRt.offsetMax = Vector2.zero;
            _damageVignetteImg = dmgGo.GetComponent<Image>();
            _damageVignetteImg.sprite = _radialVignetteSprite;
            _damageVignetteImg.raycastTarget = false;
            _damageVignetteImg.color = new Color(0.80f, 0.13f, 0.12f, 0f);
            dmgGo.SetActive(false);
            var dirGo = new GameObject("DamageDirIndicator", typeof(RectTransform), typeof(Image));
            dirGo.transform.SetParent(root, false);
            dirGo.transform.SetSiblingIndex(insertIdx + 1);
            _damageDirRect = dirGo.GetComponent<RectTransform>();
            _damageDirRect.anchorMin = new Vector2(0.5f, 0.5f);
            _damageDirRect.anchorMax = new Vector2(0.5f, 0.5f);
            _damageDirRect.pivot = new Vector2(0.5f, 0.5f);
            _damageDirRect.anchoredPosition = Vector2.zero;
            _damageDirRect.sizeDelta = new Vector2(260f, 260f);
            _damageDirImg = dirGo.GetComponent<Image>();
            _damageDirImg.sprite = CreateDamageArcSprite(128);
            _damageDirImg.raycastTarget = false;
            _damageDirImg.color = new Color(0.92f, 0.18f, 0.14f, 0f);
            dirGo.SetActive(false);
            var badgesGo = new GameObject("StatusBadges", typeof(RectTransform), typeof(VerticalLayoutGroup));
            badgesGo.transform.SetParent(root, false);
            badgesGo.transform.SetSiblingIndex(Mathf.Min(insertIdx + 2, root.childCount - 1));
            var bRt = badgesGo.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(1f, 0f);
            bRt.anchorMax = new Vector2(1f, 0f);
            bRt.pivot = new Vector2(1f, 0f);
            bRt.anchoredPosition = new Vector2(-272f, 20f);
            bRt.sizeDelta = new Vector2(190f, 134f);
            var vlg = badgesGo.GetComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.LowerRight;
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            _statusBadgesRoot = badgesGo;
            TMP_FontAsset font = _healthVal != null ? _healthVal.font : null;
            _badgeEnemy = CreateStatusBadge(badgesGo.transform, "BadgeEnemy", new Color(0.86f, 0.20f, 0.18f, 1f), font);
            _badgeCold = CreateStatusBadge(badgesGo.transform, "BadgeCold", new Color(0.40f, 0.78f, 1f, 1f), font);
            _badgeHeat = CreateStatusBadge(badgesGo.transform, "BadgeHeat", new Color(0.95f, 0.45f, 0.16f, 1f), font);
            _badgeHunger = CreateStatusBadge(badgesGo.transform, "BadgeHunger", new Color(0.92f, 0.56f, 0.18f, 1f), font);
            _badgeThirst = CreateStatusBadge(badgesGo.transform, "BadgeThirst", new Color(0.28f, 0.72f, 0.94f, 1f), font);
        }
        private static StatusBadgeUi CreateStatusBadge(Transform parent, string name, Color accentCol, TMP_FontAsset font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(190f, 22f);
            var le = go.GetComponent<LayoutElement>();
            le.preferredHeight = 22f;
            var bg = go.GetComponent<Image>();
            bg.color = new Color(0.055f, 0.063f, 0.071f, 0.82f);
            bg.raycastTarget = false;
            var accGo = new GameObject("Accent", typeof(RectTransform), typeof(Image));
            accGo.transform.SetParent(go.transform, false);
            var aRt = accGo.GetComponent<RectTransform>();
            aRt.anchorMin = new Vector2(0f, 0f);
            aRt.anchorMax = new Vector2(0f, 1f);
            aRt.pivot = new Vector2(0f, 0.5f);
            aRt.anchoredPosition = Vector2.zero;
            aRt.sizeDelta = new Vector2(3f, 0f);
            var acc = accGo.GetComponent<Image>();
            acc.color = accentCol;
            acc.raycastTarget = false;
            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(go.transform, false);
            var lRt = lblGo.GetComponent<RectTransform>();
            lRt.anchorMin = Vector2.zero;
            lRt.anchorMax = Vector2.one;
            lRt.offsetMin = new Vector2(10f, 0f);
            lRt.offsetMax = new Vector2(-6f, 0f);
            var lbl = lblGo.GetComponent<TextMeshProUGUI>();
            if (font != null) lbl.font = font;
            lbl.fontSize = 12f;
            lbl.alignment = TextAlignmentOptions.MidlineLeft;
            lbl.color = new Color(0.94f, 0.93f, 0.89f, 1f);
            lbl.textWrappingMode = TextWrappingModes.NoWrap;
            lbl.raycastTarget = false;
            go.SetActive(false);
            return new StatusBadgeUi { Root = go, Bg = bg, Accent = acc, Label = lbl };
        }
        private void UpdateDamageFeedback(UiMenuMode mode)
        {
            if (_damageVignetteImg == null) return;
            bool hideAll = mode == UiMenuMode.StartMenu || mode == UiMenuMode.Dead || _inventory == null;
            float dt = Time.unscaledDeltaTime;
            if (_dmgVigTimer > 0f) _dmgVigTimer = Mathf.Max(0f, _dmgVigTimer - dt);
            if (_damageDirTimer > 0f) _damageDirTimer = Mathf.Max(0f, _damageDirTimer - dt);
            if (_enemyBadgeTimer > 0f) _enemyBadgeTimer = Mathf.Max(0f, _enemyBadgeTimer - dt);
            if (hideAll)
            {
                _damageVignetteImg.gameObject.SetActive(false);
                if (_damageDirImg != null) _damageDirImg.gameObject.SetActive(false);
                if (_statusBadgesRoot != null) _statusBadgesRoot.SetActive(false);
                return;
            }
            Color vigCol = _dmgVigColor;
            float vigAlpha = 0f;
            if (_dmgVigTimer > 0f && _dmgVigDuration > 0.001f)
            {
                float u = _dmgVigTimer / _dmgVigDuration;
                vigAlpha = _dmgVigPeakAlpha * u * u;
            }
            if (_inventory.IsOverheating)
            {
                float heatA = 0.24f + 0.08f * Mathf.Sin(Time.unscaledTime * 4.5f);
                if (heatA > vigAlpha)
                {
                    vigCol = new Color(0.87f, 0.39f, 0.12f, 1f);
                    vigAlpha = heatA;
                }
            }
            if (_inventory.Health < 30f && _inventory.Health > 0f)
            {
                float low01 = Mathf.Clamp01((30f - _inventory.Health) / 30f);
                float lowA = (0.14f + 0.14f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.2f))) * low01;
                if (lowA > vigAlpha)
                {
                    vigCol = new Color(0.76f, 0.10f, 0.10f, 1f);
                    vigAlpha = lowA;
                }
            }
            vigCol.a = vigAlpha;
            _damageVignetteImg.color = vigCol;
            _damageVignetteImg.gameObject.SetActive(vigAlpha > 0.01f);
            if (_damageDirImg != null && _damageDirRect != null)
            {
                if (_damageDirTimer > 0f)
                {
                    Camera cam = Camera.main;
                    if (cam != null)
                    {
                        Vector3 fwd = cam.transform.forward;
                        fwd.y = 0f;
                        Vector3 toAtk = _lastAttackerPos - cam.transform.position;
                        toAtk.y = 0f;
                        if (fwd.sqrMagnitude > 0.001f && toAtk.sqrMagnitude > 0.001f)
                        {
                            float ang = Vector3.SignedAngle(fwd.normalized, toAtk.normalized, Vector3.up);
                            _damageDirRect.localEulerAngles = new Vector3(0f, 0f, -ang);
                        }
                    }
                    float u = _damageDirTimer / 1.05f;
                    _damageDirImg.color = new Color(0.92f, 0.18f, 0.14f, Mathf.Clamp01(u * 1.1f) * 0.92f);
                    _damageDirImg.gameObject.SetActive(true);
                }
                else
                {
                    _damageDirImg.gameObject.SetActive(false);
                }
            }
            if (_statusBadgesRoot != null)
            {
                _statusBadgesRoot.SetActive(true);
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f);
                SetBadge(_badgeEnemy, _enemyBadgeTimer > 0f, $"Атака  -{Mathf.RoundToInt(_lastEnemyDmg)} HP", new Color(0.90f, 0.22f, 0.18f, 1f), false, pulse);
                if (_inventory.IsFreezing) SetBadge(_badgeCold, true, "Переохлаждение  -HP", new Color(0.42f, 0.82f, 1f, 1f), true, pulse);
                else if (_inventory.IsColdWarning) SetBadge(_badgeCold, true, "Холодно", new Color(0.55f, 0.82f, 0.96f, 1f), false, pulse);
                else SetBadge(_badgeCold, false, string.Empty, Color.white, false, pulse);
                if (_inventory.IsOverheating) SetBadge(_badgeHeat, true, "Перегрев  -HP", new Color(0.98f, 0.36f, 0.16f, 1f), true, pulse);
                else if (_inventory.IsHotWarning) SetBadge(_badgeHeat, true, "Жарко", new Color(0.95f, 0.64f, 0.24f, 1f), false, pulse);
                else SetBadge(_badgeHeat, false, string.Empty, Color.white, false, pulse);
                if (_inventory.IsStarving) SetBadge(_badgeHunger, true, "Истощение  -HP", new Color(0.96f, 0.34f, 0.18f, 1f), true, pulse);
                else if (_inventory.IsHungryWarning) SetBadge(_badgeHunger, true, "Голод", new Color(0.90f, 0.58f, 0.20f, 1f), false, pulse);
                else SetBadge(_badgeHunger, false, string.Empty, Color.white, false, pulse);
                if (_inventory.IsDehydrated) SetBadge(_badgeThirst, true, "Обезвоживание  -HP", new Color(0.38f, 0.78f, 1f, 1f), true, pulse);
                else if (_inventory.IsThirstyWarning) SetBadge(_badgeThirst, true, "Жажда", new Color(0.34f, 0.68f, 0.92f, 1f), false, pulse);
                else SetBadge(_badgeThirst, false, string.Empty, Color.white, false, pulse);
            }
        }
        private static void SetBadge(StatusBadgeUi b, bool active, string text, Color accent, bool urgent, float pulse)
        {
            if (b == null || b.Root == null) return;
            if (b.Root.activeSelf != active) b.Root.SetActive(active);
            if (!active) return;
            if (b.Label != null && b.Label.text != text) b.Label.text = text;
            if (b.Accent != null) b.Accent.color = accent;
            if (b.Bg != null)
            {
                Color baseBg = new Color(0.055f, 0.063f, 0.071f, 0.84f);
                b.Bg.color = urgent ? Color.Lerp(baseBg, new Color(accent.r * 0.36f, accent.g * 0.22f, accent.b * 0.20f, 0.90f), pulse * 0.65f) : baseBg;
            }
        }
        private static Sprite CreateRadialVignetteSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels = new Color32[size * size];
            float inv = 1f / (size - 1);
            for (int y = 0; y < size; y++)
            {
                float ny = y * inv * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = x * inv * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.56f, 1.30f, r));
                    byte ab = (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, ab);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
        private static Sprite CreateDamageArcSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels = new Color32[size * size];
            float inv = 1f / (size - 1);
            for (int y = 0; y < size; y++)
            {
                float ny = y * inv * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = x * inv * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ring = 1f - Mathf.Clamp01(Mathf.Abs(r - 0.80f) / 0.11f);
                    float angle = Mathf.Atan2(nx, ny) * Mathf.Rad2Deg;
                    float arc = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(18f, 40f, Mathf.Abs(angle)));
                    float a = Mathf.Clamp01(ring * arc);
                    byte ab = (byte)Mathf.RoundToInt(a * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, ab);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
