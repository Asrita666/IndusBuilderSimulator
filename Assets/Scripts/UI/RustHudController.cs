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
        [SerializeField] private GameObject _inventoryOverlay;
        [SerializeField] private RectTransform _inventoryWindowRect;
        [SerializeField] private RawImage _characterPreviewImage;
        [SerializeField] private TextMeshProUGUI _charArmorText;
        [SerializeField] private TextMeshProUGUI _charWarmthText;
        [SerializeField] private TextMeshProUGUI _charStatsText;
        [SerializeField] private Image _inspectIcon;
        [SerializeField] private TextMeshProUGUI _inspectTitle;
        [SerializeField] private TextMeshProUGUI _inspectDesc;
        [SerializeField] private Button _equipBtn;
        [SerializeField] private TextMeshProUGUI _equipBtnText;
        [SerializeField] private Button _splitBtn;
        [SerializeField] private Button _dropBtn;
        [SerializeField] private Button[] _craftButtons;
        [SerializeField] private TextMeshProUGUI[] _craftLabels;
        [SerializeField] private TMP_InputField _seedInput;
        [SerializeField] private TextMeshProUGUI _seedStatusText;
        [SerializeField] private Image _dragGhost;
        private readonly List<string> _feedLines = new List<string>();
        private float _feedTimer;
        private int _selectedContainer = -1;
        private int _selectedIdx = -1;
        private int _dragContainer = -1;
        private int _dragIdx = -1;
        private bool _droppedOnValidSlot;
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
            GameObject inventoryOverlay, RectTransform inventoryWindowRect, RawImage characterPreviewImage,
            TextMeshProUGUI charArmorText, TextMeshProUGUI charWarmthText, TextMeshProUGUI charStatsText,
            Image inspectIcon, TextMeshProUGUI inspectTitle, TextMeshProUGUI inspectDesc,
            Button equipBtn, TextMeshProUGUI equipBtnText, Button splitBtn, Button dropBtn,
            Button[] craftButtons, TextMeshProUGUI[] craftLabels,
            TMP_InputField seedInput, TextMeshProUGUI seedStatusText,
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
            _inventoryOverlay = inventoryOverlay;
            _inventoryWindowRect = inventoryWindowRect;
            _characterPreviewImage = characterPreviewImage;
            _charArmorText = charArmorText;
            _charWarmthText = charWarmthText;
            _charStatsText = charStatsText;
            _inspectIcon = inspectIcon;
            _inspectTitle = inspectTitle;
            _inspectDesc = inspectDesc;
            _equipBtn = equipBtn;
            _equipBtnText = equipBtnText;
            _splitBtn = splitBtn;
            _dropBtn = dropBtn;
            _craftButtons = craftButtons;
            _craftLabels = craftLabels;
            _seedInput = seedInput;
            _seedStatusText = seedStatusText;
            _dragGhost = dragGhost;
            if (_seedInput != null && _voxelWorld != null) _seedInput.text = _voxelWorld.WorldSeed.ToString();
            EnsureUiInputModule();
            BindEvents();
            RefreshAll();
        }
        private void Awake()
        {
            EnsureUiInputModule();
        }
        private void OnEnable()
        {
            EnsureUiInputModule();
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
            bool invOpen = _player.IsPaused;
            if (_inventoryOverlay != null && _inventoryOverlay.activeSelf != invOpen)
            {
                _inventoryOverlay.SetActive(invOpen);
                if (_previewRig != null) _previewRig.SetPreviewActive(invOpen);
                if (invOpen)
                {
                    if (_seedInput != null && _voxelWorld != null) _seedInput.text = _voxelWorld.WorldSeed.ToString();
                    RefreshAll();
                }
            }
            if (_characterPreviewImage != null && _previewRig != null && _characterPreviewImage.texture != _previewRig.PreviewTexture)
            {
                _characterPreviewImage.texture = _previewRig.PreviewTexture;
            }
            UpdateBars();
            UpdateCrosshairAndToast();
            if (_basketModeText != null)
            {
                bool showMode = _player.ActiveItem == ItemType.ClayBasket || _player.ActiveItem == ItemType.PlasterMix;
                _basketModeText.gameObject.SetActive(showMode && !invOpen);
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
        private void UpdateCrosshairAndToast()
        {
            bool invOpen = _player != null && _player.IsPaused;
            if (_crosshairDot != null)
            {
                _crosshairDot.gameObject.SetActive(!invOpen);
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
                _hoverLabelText.gameObject.SetActive(!invOpen && !string.IsNullOrEmpty(_player.HoverLabel));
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
                bool show = !string.IsNullOrEmpty(toast) && !invOpen;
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
            RefreshCraftList();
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
        private void RefreshCraftList()
        {
            if (_craftButtons == null || _craftLabels == null || _inventory == null) return;
            for (int i = 0; i < _craftButtons.Length && i < ItemRegistry.Recipes.Length; i++)
            {
                var r = ItemRegistry.Recipes[i];
                var d1 = ItemRegistry.Get(r.Req1);
                var d2 = ItemRegistry.Get(r.Req2);
                bool ok1 = r.Req1 == ItemType.None || _inventory.GetCount(r.Req1) >= r.Req1Count;
                bool ok2 = r.Req2 == ItemType.None || _inventory.GetCount(r.Req2) >= r.Req2Count;
                string req = d1 != null ? $"{d1.DisplayName} x{r.Req1Count}" : string.Empty;
                if (d2 != null) req += $" + {d2.DisplayName} x{r.Req2Count}";
                if (_craftLabels[i] != null)
                {
                    _craftLabels[i].text = $"{r.Title} (x{r.OutputCount})\n<size=12>{req}</size>";
                    _craftLabels[i].color = ok1 && ok2 ? new Color(0.92f, 0.93f, 0.90f, 1f) : new Color(0.56f, 0.58f, 0.59f, 1f);
                }
                if (_craftButtons[i] != null) _craftButtons[i].interactable = ok1 && ok2;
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
                    Vector3 impulse = (_player.HandAnchor != null ? _player.HandAnchor.forward * 2.2f : Vector3.forward * 2f) + Vector3.up * 1.2f;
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
            Vector3 impulse = (_player.HandAnchor != null ? _player.HandAnchor.forward * 2.2f : Vector3.forward * 2f) + Vector3.up * 1.2f;
            _inventory.DropSlot(_selectedContainer, _selectedIdx, dropPos, impulse);
            RefreshAll();
        }
        public void OnCraftClicked(int recipeIdx)
        {
            if (_inventory != null) _inventory.CraftRecipe(recipeIdx);
            RefreshAll();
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
            if (_player != null) _player.SetPaused(false);
        }
        public void OnReturnToCampClicked()
        {
            if (_player != null) _player.ReturnToCamp();
        }
    }
}
