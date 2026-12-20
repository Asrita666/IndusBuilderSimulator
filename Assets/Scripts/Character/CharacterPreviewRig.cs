using UnityEngine;
using UnityEngine.Rendering.Universal;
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
            SetupPreviewCameraLightweight();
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
            SetupPreviewCameraLightweight();
            CacheClothNodes();
        }
        private void SetupPreviewCameraLightweight()
        {
            if (_previewCamera == null) return;
            _previewCamera.clearFlags = CameraClearFlags.SolidColor;
            _previewCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            if (_renderTexture != null) _previewCamera.targetTexture = _renderTexture;
            var urpData = _previewCamera.GetComponent<UniversalAdditionalCameraData>();
            if (urpData == null) urpData = _previewCamera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            urpData.renderPostProcessing = false;
            urpData.renderShadows = false;
            urpData.antialiasing = AntialiasingMode.None;
            _previewCamera.enabled = false;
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
                if (_renderTexture != null && _previewCamera.targetTexture != _renderTexture) _previewCamera.targetTexture = _renderTexture;
                _previewCamera.enabled = active;
            }
        }
        public void RotateCharacter(float deltaX)
        {
            if (_modelPivot != null)
            {
                _modelPivot.Rotate(Vector3.up, -deltaX * 0.55f, Space.World);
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
