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
        [SerializeField] private RustHudController _owner;
        private bool _selected;
        private bool _hovered;
        public int ContainerType => _containerType;
        public int SlotIndex => _slotIndex;
        public RustHudController Owner => _owner;
        private void Awake()
        {
            if (_owner == null) _owner = GetComponentInParent<RustHudController>();
            DisableChildRaycasts();
        }
        private void DisableChildRaycasts()
        {
            if (_iconImage != null) _iconImage.raycastTarget = false;
            if (_countText != null) _countText.raycastTarget = false;
            if (_hintText != null) _hintText.raycastTarget = false;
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
                if (_selected) _borderImage.color = new Color(0.82f, 0.54f, 0.23f, 1.0f);
                else if (_hovered) _borderImage.color = new Color(0.45f, 0.49f, 0.52f, 0.98f);
                else _borderImage.color = new Color(0.24f, 0.27f, 0.28f, 0.92f);
            }
            if (_bgImage != null)
            {
                if (_selected) _bgImage.color = new Color(0.16f, 0.17f, 0.18f, 0.95f);
                else if (_hovered) _bgImage.color = new Color(0.14f, 0.15f, 0.16f, 0.93f);
                else _bgImage.color = new Color(0.105f, 0.118f, 0.125f, 0.90f);
            }
        }
        public void SetData(ItemSlotData slot, bool selected, string fallbackHint = "")
        {
            _selected = selected;
            ApplyColors();
            if (slot.IsEmpty)
            {
                if (_iconImage != null) _iconImage.enabled = false;
                if (_countText != null) _countText.text = string.Empty;
                if (_hintText != null) _hintText.text = fallbackHint;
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
