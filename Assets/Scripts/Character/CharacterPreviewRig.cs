using System.Collections.Generic;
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
        private readonly Dictionary<ItemType, GameObject> _clothByItem = new Dictionary<ItemType, GameObject>();
        private readonly GameObject[] _hairNodes = new GameObject[4];
        private readonly GameObject[] _beardNodes = new GameObject[3];
        private Transform _modelRoot;
        private Renderer _bodyRend;
        private Renderer _browsRend;
        private Renderer _eyesRend;
        private Renderer _loinRend;
        private readonly List<Renderer> _hairRends = new List<Renderer>();
        private readonly List<Renderer> _beardRends = new List<Renderer>();
        private bool _previewRequested;
        public RenderTexture PreviewTexture => _renderTexture;
        public void Configure(Camera cam, Transform modelPivot, RenderTexture rt, PlayerInventory inventory)
        {
            _previewCamera = cam;
            _modelPivot = modelPivot;
            _renderTexture = rt;
            _inventory = inventory;
            SetupPreviewCameraLightweight();
            CacheNodes();
            RefreshEquipment();
            RefreshAppearance();
        }
        private void Awake()
        {
            if (_renderTexture == null)
            {
                _renderTexture = new RenderTexture(512, 768, 24, RenderTextureFormat.ARGB32);
                _renderTexture.Create();
            }
            SetupPreviewCameraLightweight();
            CacheNodes();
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
            _previewCamera.enabled = _previewRequested;
        }
        private void OnEnable()
        {
            if (_inventory != null) _inventory.OnChanged += RefreshEquipment;
            var app = Application.isPlaying ? CharacterAppearanceManager.EnsureExists() : CharacterAppearanceManager.Instance;
            if (app == null) return;
            app.OnAppearanceChanged -= RefreshAppearance;
            app.OnAppearanceChanged += RefreshAppearance;
            CacheNodes();
            RefreshEquipment();
            RefreshAppearance();
        }
        private void OnDisable()
        {
            if (_inventory != null) _inventory.OnChanged -= RefreshEquipment;
            if (CharacterAppearanceManager.Instance != null) CharacterAppearanceManager.Instance.OnAppearanceChanged -= RefreshAppearance;
        }
        public void CacheNodes()
        {
            _clothByItem.Clear();
            _hairRends.Clear();
            _beardRends.Clear();
            for (int i = 0; i < _hairNodes.Length; i++) _hairNodes[i] = null;
            for (int i = 0; i < _beardNodes.Length; i++) _beardNodes[i] = null;
            _bodyRend = null;
            _browsRend = null;
            _eyesRend = null;
            _loinRend = null;
            _modelRoot = null;
            if (_modelPivot == null) return;
            if (_modelPivot.childCount > 0) _modelRoot = _modelPivot.GetChild(0);
            var map = new (ItemType item, string name)[]
            {
                (ItemType.ClothLeafHat, "Cloth_Head_LeafHat"),
                (ItemType.ClothDesertTurban, "Cloth_Head_DesertTurban"),
                (ItemType.ClothFurHood, "Cloth_Head_FurHood"),
                (ItemType.ClothIronHelm, "Cloth_Head_IronHelm"),
                (ItemType.ClothFiberVest, "Cloth_Torso_FiberVest"),
                (ItemType.ClothHideCoat, "Cloth_Torso_HideCoat"),
                (ItemType.ClothBambooArmor, "Cloth_Torso_BambooArmor"),
                (ItemType.ClothIronCuirass, "Cloth_Torso_IronCuirass"),
                (ItemType.ClothWraps, "Cloth_Legs_ClothWraps"),
                (ItemType.ClothHidePants, "Cloth_Legs_HidePants"),
                (ItemType.ClothIronGreaves, "Cloth_Legs_IronGreaves"),
                (ItemType.ClothSandals, "Cloth_Feet_Sandals"),
                (ItemType.ClothFurBoots, "Cloth_Feet_FurBoots"),
                (ItemType.ClothIronBoots, "Cloth_Feet_IronBoots"),
                (ItemType.ClothBambooPack, "Cloth_Back_BambooPack"),
                (ItemType.ClothHidePack, "Cloth_Back_HidePack")
            };
            string[] hairNames = { "Survivor_Hair_Short", "Survivor_Hair_Long", "Survivor_Hair_Mohawk", "Survivor_Hair_Bun" };
            string[] beardNames = { "Survivor_Beard_Stubble", "Survivor_Beard_Full", "Survivor_Beard_Mustache" };
            var transforms = _modelPivot.GetComponentsInChildren<Transform>(true);
            for (int t = 0; t < transforms.Length; t++)
            {
                Transform tr = transforms[t];
                string n = tr.name;
                for (int m = 0; m < map.Length; m++)
                {
                    if (n.Contains(map[m].name) && !_clothByItem.ContainsKey(map[m].item))
                    {
                        _clothByItem[map[m].item] = tr.gameObject;
                        break;
                    }
                }
                for (int h = 0; h < hairNames.Length; h++)
                {
                    if (n.Contains(hairNames[h]) && _hairNodes[h] == null)
                    {
                        _hairNodes[h] = tr.gameObject;
                        var hr = tr.GetComponent<Renderer>();
                        if (hr != null) _hairRends.Add(hr);
                    }
                }
                for (int b = 0; b < beardNames.Length; b++)
                {
                    if (n.Contains(beardNames[b]) && _beardNodes[b] == null)
                    {
                        _beardNodes[b] = tr.gameObject;
                        var br = tr.GetComponent<Renderer>();
                        if (br != null) _beardRends.Add(br);
                    }
                }
                if (n.Contains("Survivor_Body") && _bodyRend == null) _bodyRend = tr.GetComponent<Renderer>();
                else if (n.Contains("Survivor_Brows") && _browsRend == null) _browsRend = tr.GetComponent<Renderer>();
                else if (n.Contains("Survivor_Eyes") && _eyesRend == null) _eyesRend = tr.GetComponent<Renderer>();
                else if (n.Contains("Survivor_BaseLoincloth") && _loinRend == null) _loinRend = tr.GetComponent<Renderer>();
            }
        }
        public void RefreshEquipment()
        {
            if (_inventory == null) return;
            foreach (var kv in _clothByItem)
            {
                if (kv.Value != null) kv.Value.SetActive(false);
            }
            for (int i = 0; i < PlayerInventory.EquipSize; i++)
            {
                var slot = _inventory.GetEquip(i);
                if (slot.IsEmpty) continue;
                if (_clothByItem.TryGetValue(slot.Item, out var go) && go != null) go.SetActive(true);
            }
        }
        public void RefreshAppearance()
        {
            var app = Application.isPlaying ? CharacterAppearanceManager.EnsureExists() : CharacterAppearanceManager.Instance;
            if (app == null) return;
            if (_clothByItem.Count == 0 && _modelPivot != null) CacheNodes();
            for (int i = 0; i < _hairNodes.Length; i++)
            {
                if (_hairNodes[i] != null) _hairNodes[i].SetActive(i == app.HairStyleIndex);
            }
            for (int i = 0; i < _beardNodes.Length; i++)
            {
                if (_beardNodes[i] != null) _beardNodes[i].SetActive(i == app.BeardStyleIndex - 1);
            }
            TintRenderer(_bodyRend, app.SkinColor);
            TintRenderer(_browsRend, app.HairColor);
            for (int i = 0; i < _hairRends.Count; i++) TintRenderer(_hairRends[i], app.HairColor);
            for (int i = 0; i < _beardRends.Count; i++) TintRenderer(_beardRends[i], app.HairColor);
            TintRenderer(_eyesRend, app.EyeColor);
            TintRenderer(_loinRend, app.LoinclothColor);
            if (_modelRoot != null)
            {
                _modelRoot.localScale = new Vector3(app.BuildScale, app.HeightScale, app.BuildScale);
            }
        }
        private static void TintRenderer(Renderer r, Color col)
        {
            if (r == null) return;
            Material m = Application.isPlaying ? r.material : r.sharedMaterial;
            if (m == null) return;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            m.color = col;
        }
        public void SetPreviewActive(bool active)
        {
            _previewRequested = active;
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
            if (_inventory == null) return false;
            var slot = _inventory.GetEquip((int)slotType);
            if (slot.IsEmpty) return false;
            return IsClothItemActive(slot.Item);
        }
        public bool IsClothItemActive(ItemType item)
        {
            return _clothByItem.TryGetValue(item, out var go) && go != null && go.activeSelf;
        }
    }
}
