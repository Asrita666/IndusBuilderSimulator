using UnityEngine;
using IndusBuilder.Inventory;

namespace IndusBuilder.Character
{
    public class CharacterPreviewRig : MonoBehaviour
    {
        [SerializeField] private Camera _previewCamera;
        [SerializeField] private Transform _modelPivot;
        [SerializeField] private RenderTexture _renderTexture;
        [SerializeField] private PlayerInventory _inventory;
        private readonly GameObject[] _clothNodes = new GameObject[PlayerInventory.EquipSize];
        public RenderTexture PreviewTexture => _renderTexture;
        public void Configure(Camera cam, Transform modelPivot, RenderTexture rt, PlayerInventory inventory)
        {
            _previewCamera = cam;
            _modelPivot = modelPivot;
            _renderTexture = rt;
            _inventory = inventory;
            if (_previewCamera != null)
            {
                _previewCamera.clearFlags = CameraClearFlags.SolidColor;
                _previewCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
                if (_renderTexture != null) _previewCamera.targetTexture = _renderTexture;
            }
            CacheClothNodes();
            RefreshEquipment();
        }
        private void Awake()
        {
            if (_renderTexture == null)
            {
                _renderTexture = new RenderTexture(512, 768, 24, RenderTextureFormat.ARGB32);
                _renderTexture.Create();
            }
            if (_previewCamera != null)
            {
                _previewCamera.clearFlags = CameraClearFlags.SolidColor;
                _previewCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
                _previewCamera.targetTexture = _renderTexture;
            }
            CacheClothNodes();
        }
        private void OnEnable()
        {
            if (_inventory != null) _inventory.OnChanged += RefreshEquipment;
            RefreshEquipment();
        }
        private void OnDisable()
        {
            if (_inventory != null) _inventory.OnChanged -= RefreshEquipment;
        }
        private void CacheClothNodes()
        {
            if (_modelPivot == null) return;
            string[] names =
            {
                "Cloth_Head_LeafHat",
                "Cloth_Torso_FiberVest",
                "Cloth_Legs_ClothWraps",
                "Cloth_Feet_Sandals",
                "Cloth_Back_BambooPack"
            };
            var transforms = _modelPivot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < names.Length; i++)
            {
                _clothNodes[i] = null;
                for (int t = 0; t < transforms.Length; t++)
                {
                    if (transforms[t].name.Contains(names[i]))
                    {
                        _clothNodes[i] = transforms[t].gameObject;
                        break;
                    }
                }
            }
        }
        public void RefreshEquipment()
        {
            if (_inventory == null) return;
            for (int i = 0; i < _clothNodes.Length; i++)
            {
                if (_clothNodes[i] == null) continue;
                var slot = _inventory.GetEquip(i);
                bool hasItem = !slot.IsEmpty;
                _clothNodes[i].SetActive(hasItem);
            }
        }
        public void SetPreviewActive(bool active)
        {
            if (_previewCamera != null)
            {
                if (_renderTexture != null) _previewCamera.targetTexture = _renderTexture;
                _previewCamera.enabled = active;
                if (active) _previewCamera.Render();
            }
        }
        public void RotateCharacter(float deltaX)
        {
            if (_modelPivot != null)
            {
                _modelPivot.Rotate(Vector3.up, -deltaX * 0.55f, Space.World);
                if (_previewCamera != null && _previewCamera.enabled) _previewCamera.Render();
            }
        }
        public bool IsClothActive(EquipSlotType slotType)
        {
            int idx = (int)slotType;
            if (idx < 0 || idx >= _clothNodes.Length || _clothNodes[idx] == null) return false;
            return _clothNodes[idx].activeSelf;
        }
    }
}