using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using IndusBuilder.Inventory;

namespace IndusBuilder.UI
{
    public class RustSlotView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        [SerializeField] private int _containerType;
        [SerializeField] private int _slotIndex;
        [SerializeField] private Image _borderImage;
        [SerializeField] private Image _bgImage;
        [SerializeField] private Image _iconImage;
        [SerializeField] private TextMeshProUGUI _countText;
        [SerializeField] private TextMeshProUGUI _hintText;
        [SerializeField] private Image _durabilityBg;
        [SerializeField] private Image _durabilityFill;
        [SerializeField] private RustHudController _owner;
        private static Sprite _whiteBarSprite;
        private bool _selected;
        private bool _hovered;
        private bool _initialized;
        private ItemType _lastItem;
        private int _lastCount;
        private float _lastDurability = -1f;
        private bool _lastSelected;
        private string _lastHint;
        public static void SetProgressBarFill(Image fill, float ratio01)
        {
            if (fill == null) return;
            float r = Mathf.Clamp01(ratio01);
            if (_whiteBarSprite == null)
            {
                var tex = Texture2D.whiteTexture;
                _whiteBarSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            }
            if (fill.sprite == null) fill.sprite = _whiteBarSprite;
            fill.type = Image.Type.Simple;
            fill.fillAmount = 1f;
            var rt = fill.rectTransform;
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(r, 1f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
        }
        public int ContainerType => _containerType;
        public int SlotIndex => _slotIndex;
        public RustHudController Owner => _owner;
        private void Awake()
        {
            if (_owner == null) _owner = GetComponentInParent<RustHudController>();
            DisableChildRaycasts();
        }
        public void ConfigureDurability(Image bg, Image fill)
        {
            _durabilityBg = bg;
            _durabilityFill = fill;
            DisableChildRaycasts();
        }
        private void DisableChildRaycasts()
        {
            if (_iconImage != null) _iconImage.raycastTarget = false;
            if (_countText != null) _countText.raycastTarget = false;
            if (_hintText != null) _hintText.raycastTarget = false;
            if (_durabilityBg != null) _durabilityBg.raycastTarget = false;
            if (_durabilityFill != null) _durabilityFill.raycastTarget = false;
        }
        public void Configure(RustHudController owner, int containerType, int slotIndex, Image border, Image bg, Image icon, TextMeshProUGUI countText, TextMeshProUGUI hintText)
        {
            _owner = owner;
            _containerType = containerType;
            _slotIndex = slotIndex;
            _borderImage = border;
            _bgImage = bg;
            _iconImage = icon;
            _countText = countText;
            _hintText = hintText;
            DisableChildRaycasts();
        }
        private void ApplyColors()
        {
            if (_borderImage != null)
            {
                if (_selected) _borderImage.color = new Color(0.89f, 0.85f, 0.76f, 0.95f);
                else if (_hovered) _borderImage.color = new Color(0.85f, 0.83f, 0.78f, 0.45f);
                else _borderImage.color = new Color(0.88f, 0.86f, 0.80f, 0.14f);
            }
            if (_bgImage != null)
            {
                if (_selected) _bgImage.color = new Color(0.22f, 0.23f, 0.22f, 0.88f);
                else if (_hovered) _bgImage.color = new Color(0.17f, 0.19f, 0.20f, 0.84f);
                else _bgImage.color = new Color(0.09f, 0.10f, 0.11f, 0.76f);
            }
        }
        public void SetData(ItemSlotData slot, bool selected, string fallbackHint = "")
        {
            if (_initialized && _lastItem == slot.Item && _lastCount == slot.Count && Mathf.Abs(_lastDurability - slot.Durability) < 0.05f && _lastSelected == selected && _lastHint == fallbackHint)
            {
                return;
            }
            _initialized = true;
            _lastItem = slot.Item;
            _lastCount = slot.Count;
            _lastDurability = slot.Durability;
            _lastSelected = selected;
            _lastHint = fallbackHint;
            _selected = selected;
            ApplyColors();
            if (slot.IsEmpty)
            {
                if (_iconImage != null) _iconImage.enabled = false;
                if (_countText != null) _countText.text = string.Empty;
                if (_hintText != null) _hintText.text = fallbackHint;
                if (_durabilityBg != null) _durabilityBg.gameObject.SetActive(false);
                if (_durabilityFill != null) _durabilityFill.gameObject.SetActive(false);
                return;
            }
            if (_iconImage != null)
            {
                Sprite sp = ItemRegistry.GetIcon(slot.Item);
                _iconImage.sprite = sp;
                _iconImage.enabled = sp != null;
            }
            if (_countText != null)
            {
                _countText.text = slot.Count > 1 ? $"x{slot.Count}" : string.Empty;
            }
            if (_hintText != null)
            {
                _hintText.text = _containerType == 0 ? (_slotIndex + 1).ToString() : string.Empty;
            }
            var def = ItemRegistry.Get(slot.Item);
            bool hasDur = def != null && def.MaxDurability > 0f;
            float ratio = hasDur ? (slot.Durability > 0f ? Mathf.Clamp01(slot.Durability / def.MaxDurability) : 1f) : 1f;
            bool showBar = hasDur;
            if (_durabilityBg != null) _durabilityBg.gameObject.SetActive(showBar);
            if (_durabilityFill != null)
            {
                _durabilityFill.gameObject.SetActive(showBar);
                if (showBar)
                {
                    SetProgressBarFill(_durabilityFill, ratio);
                    _durabilityFill.color = ratio > 0.5f
                        ? new Color(0.44f, 0.70f, 0.40f, 1f)
                        : (ratio > 0.2f ? new Color(0.83f, 0.64f, 0.32f, 1f) : new Color(0.84f, 0.36f, 0.31f, 1f));
                }
            }
        }
        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            ApplyColors();
        }
        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            ApplyColors();
        }
        public void OnPointerClick(PointerEventData eventData)
        {
            if (_owner == null) return;
            if (eventData.button == PointerEventData.InputButton.Right)
            {
                _owner.HandleSlotRightClick(_containerType, _slotIndex);
            }
            else if (Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed)
            {
                _owner.HandleSlotSplit(_containerType, _slotIndex);
            }
            else
            {
                _owner.HandleSlotSelect(_containerType, _slotIndex);
            }
        }
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_owner != null) _owner.BeginDragSlot(_containerType, _slotIndex, eventData.position);
        }
        public void OnDrag(PointerEventData eventData)
        {
            if (_owner != null) _owner.UpdateDragSlot(eventData.position);
        }
        public void OnEndDrag(PointerEventData eventData)
        {
            if (_owner != null) _owner.EndDragSlot(eventData);
        }
        public void OnDrop(PointerEventData eventData)
        {
            if (_owner != null) _owner.DropOnSlot(_containerType, _slotIndex);
        }
    }
}
