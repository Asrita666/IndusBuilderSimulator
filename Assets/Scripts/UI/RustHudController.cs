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

namespace IndusBuilder.UI
{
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
        [SerializeField] private RustSlotView[] _invHotbarSlots = new RustSlotView[6];
        [SerializeField] private RustSlotView[] _invMainSlots = new RustSlotView[18];
        [SerializeField] private RustSlotView[] _invEquipSlots = new RustSlotView[5];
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
        [SerializeField] private GameObject _miniCraftPanel;
        [SerializeField] private Image _miniCraftIcon;
        [SerializeField] private Image _miniCraftFill;
        [SerializeField] private TextMeshProUGUI _miniCraftText;
        [SerializeField] private GameObject _inventoryOverlay;
        [SerializeField] private RectTransform _inventoryWindowRect;
        [SerializeField] private RawImage _characterPreviewImage;
        [SerializeField] private TextMeshProUGUI _charArmorText;
        [SerializeField] private TextMeshProUGUI _charWarmthText;
        [SerializeField] private TextMeshProUGUI _charStatsText;
        [SerializeField] private Image _inspectIcon;
        [SerializeField] private TextMeshProUGUI _inspectTitle;
        [SerializeField] private TextMeshProUGUI _inspectDesc;
        [SerializeField] private Button _campBtn;
        [SerializeField] private Button _openCraftFromInvBtn;
        [SerializeField] private Button _closeInvBtn;
        [SerializeField] private Button _equipBtn;
        [SerializeField] private TextMeshProUGUI _equipBtnText;
        [SerializeField] private Button _splitBtn;
        [SerializeField] private Button _dropBtn;
        [SerializeField] private TMP_InputField _seedInput;
        [SerializeField] private Button _applySeedBtn;
        [SerializeField] private Button _randomSeedBtn;
        [SerializeField] private TextMeshProUGUI _seedStatusText;
        [SerializeField] private GameObject _craftingOverlay;
        [SerializeField] private Button _openInvFromCraftBtn;
        [SerializeField] private Button _closeCraftBtn;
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
        private readonly List<string> _feedLines = new List<string>();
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
        private UiMenuMode _lastMenuMode = (UiMenuMode)(-1);
        public void ConfigureAll(
            PlayerRigSwitcher player,
            PlayerInventory inventory,
            CharacterPreviewRig previewRig,
            TutorialManager tutorial,
            VoxelWorldManager voxelWorld,
            RustSlotView[] hudHotbarSlots,
            RustSlotView[] invHotbarSlots,
            RustSlotView[] invMainSlots,
            RustSlotView[] invEquipSlots,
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
            TextMeshProUGUI charArmorText, TextMeshProUGUI charWarmthText, TextMeshProUGUI charStatsText,
            Image inspectIcon, TextMeshProUGUI inspectTitle, TextMeshProUGUI inspectDesc,
            Button campBtn, Button openCraftFromInvBtn, Button closeInvBtn,
            Button equipBtn, TextMeshProUGUI equipBtnText, Button splitBtn, Button dropBtn,
            TMP_InputField seedInput, Button applySeedBtn, Button randomSeedBtn, TextMeshProUGUI seedStatusText,
            GameObject craftingOverlay, Button openInvFromCraftBtn, Button closeCraftBtn,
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
            _invHotbarSlots = invHotbarSlots;
            _invMainSlots = invMainSlots;
            _invEquipSlots = invEquipSlots;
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
            _charStatsText = charStatsText;
            _inspectIcon = inspectIcon;
            _inspectTitle = inspectTitle;
            _inspectDesc = inspectDesc;
            _campBtn = campBtn;
            _openCraftFromInvBtn = openCraftFromInvBtn;
            _closeInvBtn = closeInvBtn;
            _equipBtn = equipBtn;
            _equipBtnText = equipBtnText;
            _splitBtn = splitBtn;
            _dropBtn = dropBtn;
            _seedInput = seedInput;
            _applySeedBtn = applySeedBtn;
            _randomSeedBtn = randomSeedBtn;
            _seedStatusText = seedStatusText;
            _craftingOverlay = craftingOverlay;
            _openInvFromCraftBtn = openInvFromCraftBtn;
            _closeCraftBtn = closeCraftBtn;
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
            if (_seedInput != null && _voxelWorld != null) _seedInput.text = _voxelWorld.WorldSeed.ToString();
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
        private void OnEnable()
        {
            EnsureUiInputModule();
            BindButtons();
            BindEvents();
            RefreshAll();
        }
        private void OnDisable()
        {
            if (_inventory != null)
            {
                _inventory.OnChanged -= RefreshAll;
                _inventory.OnPickupFeed -= PushPickupFeed;
            }
            if (_player != null)
            {
                _player.OnMenuModeChanged -= HandleMenuModeChanged;
            }
        }
        private void BindButtons()
        {
            Rebind(_campBtn, OnReturnToCampClicked);
            Rebind(_openCraftFromInvBtn, OnOpenCraftMenuClicked);
            Rebind(_closeInvBtn, OnResumeClicked);
            Rebind(_equipBtn, OnEquipClicked);
            Rebind(_splitBtn, OnSplitClicked);
            Rebind(_dropBtn, OnDropClicked);
            Rebind(_applySeedBtn, OnApplySeedClicked);
            Rebind(_randomSeedBtn, OnRandomSeedClicked);
            Rebind(_openInvFromCraftBtn, OnOpenInventoryMenuClicked);
            Rebind(_closeCraftBtn, OnResumeClicked);
            Rebind(_craftMinusBtn, OnCraftMinusClicked);
            Rebind(_craftPlusBtn, OnCraftPlusClicked);
            Rebind(_craftMaxBtn, OnCraftMaxClicked);
            Rebind(_craftStartBtn, OnCraftStartClicked);
            Rebind(_craftCancelBtn, OnCraftCancelClicked);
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
            if (_inventoryOverlay != null) _inventoryOverlay.SetActive(invOpen);
            if (_craftingOverlay != null) _craftingOverlay.SetActive(craftOpen);
            if (_previewRig != null) _previewRig.SetPreviewActive(invOpen);
            if (invOpen || craftOpen)
            {
                if (_seedInput != null && _voxelWorld != null) _seedInput.text = _voxelWorld.WorldSeed.ToString();
                RefreshAll();
            }
        }
        private void PushPickupFeed(string msg)
        {
            _feedLines.Add(msg);
            if (_feedLines.Count > 4) _feedLines.RemoveAt(0);
            _feedTimer = 3.2f;
        }
        private void Update()
        {
            if (_player == null) return;
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame && _controlsPanel != null)
            {
                _controlsPanel.SetActive(!_controlsPanel.activeSelf);
            }
            UiMenuMode mode = _player.ActiveMenu;
            if (mode != _lastMenuMode)
            {
                ApplyMenuModeVisuals(mode);
            }
            bool anyMenu = mode != UiMenuMode.None;
            if (_characterPreviewImage != null && _previewRig != null && _characterPreviewImage.texture != _previewRig.PreviewTexture)
            {
                _characterPreviewImage.texture = _previewRig.PreviewTexture;
            }
            UpdateBars();
            UpdateCraftQueueVisuals(anyMenu);
            UpdateCrosshairAndToast(anyMenu);
            if (_basketModeText != null)
            {
                bool showMode = _player.ActiveItem == ItemType.ClayBasket || _player.ActiveItem == ItemType.PlasterMix;
                _basketModeText.gameObject.SetActive(showMode && !anyMenu);
                if (showMode)
                {
                    string modeName = _player.BasketMode == ClayBasketMode.AddClay ? "ЛЕПКА СТЕН" : "ОБМАЗКА ЯМЫ";
                    _basketModeText.text = $"Режим [ПКМ]: {modeName}";
                }
            }
            if (_pickupFeedText != null)
            {
                if (_feedTimer > 0f)
                {
                    _feedTimer -= Time.deltaTime;
                    if (_feedTimer <= 0f) _feedLines.Clear();
                }
                _pickupFeedText.text = _feedLines.Count > 0 ? string.Join("\n", _feedLines) : string.Empty;
            }
        }
        private void UpdateBars()
        {
            if (_inventory == null) return;
            if (_healthFill != null) _healthFill.fillAmount = Mathf.Clamp01(_inventory.Health / 100f);
            if (_healthVal != null) _healthVal.text = Mathf.RoundToInt(_inventory.Health).ToString();
            if (_hungerFill != null) _hungerFill.fillAmount = Mathf.Clamp01(_inventory.Hunger / 100f);
            if (_hungerVal != null) _hungerVal.text = Mathf.RoundToInt(_inventory.Hunger).ToString();
            if (_thirstFill != null) _thirstFill.fillAmount = Mathf.Clamp01(_inventory.Thirst / 100f);
            if (_thirstVal != null) _thirstVal.text = Mathf.RoundToInt(_inventory.Thirst).ToString();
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
                if (_miniCraftFill != null) _miniCraftFill.fillAmount = progress;
                if (_miniCraftText != null) _miniCraftText.text = $"{r.Title}  {cur.RemainingTime:F1}с  (в очереди: {_inventory.CraftQueue.Count})";
            }
            if (_craftQueuePanel != null)
            {
                if (_craftQueueIcon != null)
                {
                    _craftQueueIcon.sprite = sp;
                    _craftQueueIcon.enabled = sp != null;
                }
                if (_craftQueueTitle != null) _craftQueueTitle.text = $"{r.Title} (в очереди: {_inventory.CraftQueue.Count})";
                if (_craftQueueFill != null) _craftQueueFill.fillAmount = progress;
                if (_craftQueueTime != null) _craftQueueTime.text = $"{cur.RemainingTime:F1} сек";
            }
        }
        private void UpdateCrosshairAndToast(bool anyMenu)
        {
            if (_crosshairDot != null)
            {
                _crosshairDot.gameObject.SetActive(!anyMenu);
                _crosshairDot.color = _player.HoverTone switch
                {
                    CrosshairTone.Allowed => new Color(0.55f, 0.85f, 0.50f, 0.95f),
                    CrosshairTone.Blocked => new Color(0.88f, 0.35f, 0.30f, 0.95f),
                    CrosshairTone.Interact => new Color(0.88f, 0.68f, 0.30f, 0.95f),
                    _ => new Color(0.90f, 0.91f, 0.88f, 0.80f)
                };
            }
            if (_hoverLabelText != null)
            {
                _hoverLabelText.gameObject.SetActive(!anyMenu && !string.IsNullOrEmpty(_player.HoverLabel));
                _hoverLabelText.text = _player.HoverLabel;
                _hoverLabelText.color = _player.HoverTone switch
                {
                    CrosshairTone.Allowed => new Color(0.76f, 0.90f, 0.72f, 1f),
                    CrosshairTone.Blocked => new Color(0.94f, 0.48f, 0.42f, 1f),
                    CrosshairTone.Interact => new Color(0.94f, 0.78f, 0.42f, 1f),
                    _ => new Color(0.86f, 0.88f, 0.85f, 1f)
                };
            }
            if (_toastPanel != null && _tutorial != null)
            {
                string toast = _tutorial.ActiveToast;
                bool show = !string.IsNullOrEmpty(toast) && !anyMenu;
                _toastPanel.SetActive(show);
                if (show)
                {
                    if (_toastText != null) _toastText.text = toast;
                    if (_toastBg != null) _toastBg.color = _tutorial.IsToastWarning ? new Color(0.36f, 0.14f, 0.12f, 0.94f) : new Color(0.11f, 0.13f, 0.14f, 0.94f);
                }
            }
        }
        public void RefreshAll()
        {
            if (_inventory == null) return;
            int activeHot = _inventory.SelectedHotbarIndex;
            for (int i = 0; i < PlayerInventory.HotbarSize; i++)
            {
                var slot = _inventory.GetHotbar(i);
                bool sel = i == activeHot;
                if (_hudHotbarSlots != null && i < _hudHotbarSlots.Length && _hudHotbarSlots[i] != null)
                {
                    _hudHotbarSlots[i].SetData(slot, sel, (i + 1).ToString());
                }
                if (_invHotbarSlots != null && i < _invHotbarSlots.Length && _invHotbarSlots[i] != null)
                {
                    bool invSel = sel || (_selectedContainer == 0 && _selectedIdx == i);
                    _invHotbarSlots[i].SetData(slot, invSel, (i + 1).ToString());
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
            string[] eqHints = { "ГОЛОВА", "ТОРС", "НОГИ", "ОБУВЬ", "РЮКЗАК" };
            for (int i = 0; i < PlayerInventory.EquipSize; i++)
            {
                if (_invEquipSlots != null && i < _invEquipSlots.Length && _invEquipSlots[i] != null)
                {
                    bool sel = _selectedContainer == 2 && _selectedIdx == i;
                    _invEquipSlots[i].SetData(_inventory.GetEquip(i), sel, eqHints[i]);
                }
            }
            if (_charArmorText != null) _charArmorText.text = Mathf.RoundToInt(_inventory.TotalArmor).ToString();
            if (_charWarmthText != null) _charWarmthText.text = Mathf.RoundToInt(_inventory.TotalWarmth).ToString();
            if (_charStatsText != null)
            {
                _charStatsText.text = $"Глина: {_inventory.GetCount(ItemType.RawClay)}   Песок: {_inventory.GetCount(ItemType.Sand)}   Сид: {VoxelWorldManager.ActiveWorldSeed}";
            }
            RefreshInspector();
            RefreshCraftingMenu();
            UpdateCraftQueueVisuals(_player != null && _player.IsPaused);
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
                if (_inspectIcon != null) _inspectIcon.enabled = false;
                if (_inspectTitle != null) _inspectTitle.text = "Выберите предмет";
                if (_inspectDesc != null) _inspectDesc.text = "Перетаскивайте предметы между слотами, Shift+ЛКМ — разделить, ПКМ — надеть или снять.";
                if (_equipBtn != null) _equipBtn.gameObject.SetActive(false);
                if (_splitBtn != null) _splitBtn.gameObject.SetActive(false);
                if (_dropBtn != null) _dropBtn.gameObject.SetActive(false);
                return;
            }
            var def = ItemRegistry.Get(slot.Item);
            if (_inspectIcon != null)
            {
                Sprite sp = ItemRegistry.GetIcon(slot.Item);
                _inspectIcon.sprite = sp;
                _inspectIcon.enabled = sp != null;
            }
            if (_inspectTitle != null) _inspectTitle.text = def != null ? $"{def.DisplayName} (x{slot.Count})" : slot.Item.ToString();
            if (_inspectDesc != null) _inspectDesc.text = def != null ? def.Description : string.Empty;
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
                    if (_craftCatBgs[i] != null)
                    {
                        _craftCatBgs[i].color = i == _selectedCategory
                            ? new Color(0.55f, 0.36f, 0.16f, 1f)
                            : new Color(0.20f, 0.22f, 0.24f, 1f);
                    }
                }
            }
            string filter = CategoryFilter[Mathf.Clamp(_selectedCategory, 0, CategoryFilter.Length - 1)];
            if (_craftRecipeButtons != null)
            {
                for (int i = 0; i < _craftRecipeButtons.Length && i < ItemRegistry.Recipes.Length; i++)
                {
                    var r = ItemRegistry.Recipes[i];
                    bool visible = string.IsNullOrEmpty(filter) || r.Category == filter;
                    if (_craftRecipeButtons[i] != null) _craftRecipeButtons[i].gameObject.SetActive(visible);
                    if (!visible) continue;
                    bool canCraft = _inventory.CanCraft(i, 1);
                    bool selected = i == _selectedRecipeIdx;
                    if (_craftRecipeBgs != null && i < _craftRecipeBgs.Length && _craftRecipeBgs[i] != null)
                    {
                        _craftRecipeBgs[i].color = selected
                            ? new Color(0.40f, 0.28f, 0.14f, 1f)
                            : new Color(0.18f, 0.20f, 0.22f, 1f);
                    }
                    if (_craftRecipeIcons != null && i < _craftRecipeIcons.Length && _craftRecipeIcons[i] != null)
                    {
                        Sprite rsp = ItemRegistry.GetIcon(r.OutputItem);
                        _craftRecipeIcons[i].sprite = rsp;
                        _craftRecipeIcons[i].enabled = rsp != null;
                    }
                    if (_craftRecipeLabels != null && i < _craftRecipeLabels.Length && _craftRecipeLabels[i] != null)
                    {
                        _craftRecipeLabels[i].text = $"{r.Title} (x{r.OutputCount})\n<size=11.5>{r.CraftTime:F1} сек • {r.Category}</size>";
                        _craftRecipeLabels[i].color = canCraft ? new Color(0.93f, 0.94f, 0.91f, 1f) : new Color(0.60f, 0.62f, 0.64f, 1f);
                    }
                }
            }
            if (_selectedRecipeIdx < 0 || _selectedRecipeIdx >= ItemRegistry.Recipes.Length) return;
            var selR = ItemRegistry.Recipes[_selectedRecipeIdx];
            var outDef = ItemRegistry.Get(selR.OutputItem);
            if (_craftPreviewIcon != null)
            {
                Sprite sp = ItemRegistry.GetIcon(selR.OutputItem);
                _craftPreviewIcon.sprite = sp;
                _craftPreviewIcon.enabled = sp != null;
            }
            if (_craftPreviewTitle != null) _craftPreviewTitle.text = $"{selR.Title} (x{selR.OutputCount * _craftAmount})";
            if (_craftPreviewMeta != null) _craftPreviewMeta.text = $"{selR.Category}   •   Время крафта: {selR.CraftTime * _craftAmount:F1} сек";
            if (_craftPreviewDesc != null) _craftPreviewDesc.text = outDef != null ? outDef.Description : string.Empty;
            UpdateCostRow(_craftCost1Row, _craftCost1Icon, _craftCost1Name, _craftCost1Count, selR.Req1, selR.Req1Count * _craftAmount);
            UpdateCostRow(_craftCost2Row, _craftCost2Icon, _craftCost2Name, _craftCost2Count, selR.Req2, selR.Req2Count * _craftAmount);
            if (_craftAmountText != null) _craftAmountText.text = _craftAmount.ToString();
            bool enough = _inventory.CanCraft(_selectedRecipeIdx, _craftAmount);
            if (_craftStartBtn != null) _craftStartBtn.interactable = enough;
            if (_craftStartBtnText != null) _craftStartBtnText.text = enough ? $"СКРАФТИТЬ ({selR.CraftTime * _craftAmount:F1}с)" : "НЕДОСТАТОЧНО РЕСУРСОВ";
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
                countTxt.color = have >= needed ? new Color(0.55f, 0.88f, 0.52f, 1f) : new Color(0.92f, 0.42f, 0.36f, 1f);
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
            if (_dragContainer >= 0 && !_droppedOnValidSlot && eventData != null && _inventory != null && _player != null && _inventoryWindowRect != null)
            {
                if (!RectTransformUtility.RectangleContainsScreenPoint(_inventoryWindowRect, eventData.position, eventData.pressEventCamera))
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
        public void OnOpenCraftMenuClicked()
        {
            if (_player != null) _player.SetMenuMode(UiMenuMode.Crafting);
        }
        public void OnOpenInventoryMenuClicked()
        {
            if (_player != null) _player.SetMenuMode(UiMenuMode.Inventory);
        }
        public void OnApplySeedClicked()
        {
            if (_voxelWorld == null) _voxelWorld = Object.FindAnyObjectByType<VoxelWorldManager>();
            if (_voxelWorld == null) return;
            int seed = _voxelWorld.WorldSeed;
            if (_seedInput != null && !string.IsNullOrWhiteSpace(_seedInput.text))
            {
                if (!int.TryParse(_seedInput.text.Trim(), out seed)) seed = _seedInput.text.Trim().GetHashCode();
            }
            ApplyWorldSeed(seed);
        }
        public void OnRandomSeedClicked()
        {
            int seed = Random.Range(1000, 999999);
            if (_seedInput != null) _seedInput.text = seed.ToString();
            ApplyWorldSeed(seed);
        }
        private void ApplyWorldSeed(int seed)
        {
            if (_voxelWorld == null) _voxelWorld = Object.FindAnyObjectByType<VoxelWorldManager>();
            if (_voxelWorld == null) return;
            _voxelWorld.RegenerateWorld(seed);
            if (_player != null) _player.ReturnToCamp();
            if (_seedStatusText != null) _seedStatusText.text = $"Активен сид: {seed}  (озёр: {VoxelWorldManager.GetLakes().Length})";
            if (_tutorial != null) _tutorial.ShowToast($"Мир пересоздан по сиду {seed}", false);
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
    }
}
