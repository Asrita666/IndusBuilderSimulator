using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using IndusBuilder.Inventory;

namespace IndusBuilder.UI
{
    public class RustSlotView : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        [SerializeField] private int _containerType;
        [SerializeField] private int _slotIndex;
        [SerializeField] private Image _borderImage;
        [SerializeField] private Image _bgImage;
        [SerializeField] private Image _iconImage;
        [SerializeField] private TextMeshProUGUI _countText;
        [SerializeField] private TextMeshProUGUI _hintText;
        private RustHudController _owner;
        public int ContainerType => _containerType;
        public int SlotIndex => _slotIndex;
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
        }
        public void SetData(ItemSlotData slot, bool selected, string fallbackHint = "")
        {
            if (_borderImage != null)
            {
                _borderImage.color = selected
                    ? new Color(0.28f, 0.62f, 0.88f, 1f)
                    : new Color(0.24f, 0.27f, 0.24f, 0.90f);
            }
            if (_bgImage != null)
            {
                _bgImage.color = selected
                    ? new Color(0.14f, 0.22f, 0.27f, 0.92f)
                    : new Color(0.11f, 0.12f, 0.11f, 0.85f);
            }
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
        public void OnPointerClick(PointerEventData eventData)
        {
            if (_owner == null) return;
            if (eventData.button == PointerEventData.InputButton.Right)
            {
                _owner.HandleSlotRightClick(_containerType, _slotIndex);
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
            if (_owner != null) _owner.EndDragSlot();
        }
        public void OnDrop(PointerEventData eventData)
        {
            if (_owner != null) _owner.DropOnSlot(_containerType, _slotIndex);
        }
    }
}