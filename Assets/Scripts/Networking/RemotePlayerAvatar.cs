using System.Collections.Generic;
using TMPro;
using UnityEngine;
using IndusBuilder.Building;
using IndusBuilder.Character;
using IndusBuilder.Inventory;
using IndusBuilder.Player;
namespace IndusBuilder.Networking
{
    public class RemotePlayerAvatar : MonoBehaviour
    {
        public string PeerId;
        public string DisplayName = "Игрок";
        public float RemoteHealth { get; private set; } = 100f;
        public ItemType ActiveItem { get; private set; } = ItemType.None;
        public bool HasRealModel { get; private set; }
        private Vector3 _targetPos;
        private Vector3 _netVel;
        private float _targetYaw;
        private float _lastPacketTime;
        private int _lastPoseSeq = -1;
        private bool _hasSnapped;
        private Transform _modelRoot;
        private Transform _handSocket;
        private TextMeshPro _nameTag;
        private ToolController _toolRef;
        private BuildingPlacementSystem _buildRef;
        private readonly Dictionary<ItemType, GameObject> _clothByItem = new Dictionary<ItemType, GameObject>();
        private readonly Dictionary<ItemType, GameObject> _heldCache = new Dictionary<ItemType, GameObject>();
        private readonly GameObject[] _hairNodes = new GameObject[4];
        private readonly GameObject[] _beardNodes = new GameObject[3];
        private readonly List<Renderer> _hairRends = new List<Renderer>();
        private readonly List<Renderer> _beardRends = new List<Renderer>();
        private readonly List<Renderer> _allRends = new List<Renderer>();
        private Renderer _bodyRend;
        private Renderer _browsRend;
        private Renderer _eyesRend;
        private Renderer _loinRend;
        private Color _skinColor = CharacterAppearanceManager.SkinTones[2];
        private float _heightScale = 1f;
        private float _buildScale = 1f;
        private float _walkPhase;
        private float _swingTimer;
        private float _swingDuration = 0.35f;
        private float _hitTimer;
        private Vector3 _modelBaseLocalPos;
        private Vector3 _handBaseLocalPos = new Vector3(0.34f, 0.96f, 0.24f);
        private Quaternion _handBaseLocalRot = Quaternion.identity;
        private static Material _fallbackMat;
        public void Setup(string peerId, string displayName, GameObject survivorPrefab, ToolController toolRef, BuildingPlacementSystem buildRef)
        {
            PeerId = peerId;
            DisplayName = string.IsNullOrEmpty(displayName) ? "Игрок" : displayName;
            _toolRef = toolRef;
            _buildRef = buildRef;
            var cc = gameObject.AddComponent<CapsuleCollider>();
            cc.center = new Vector3(0f, 0.92f, 0f);
            cc.radius = 0.36f;
            cc.height = 1.84f;
            if (survivorPrefab != null)
            {
                var model = Instantiate(survivorPrefab, transform);
                model.name = "SurvivorModel";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one;
                foreach (var c in model.GetComponentsInChildren<Collider>(true)) Destroy(c);
                foreach (var rb in model.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb);
                _modelRoot = model.transform;
                HasRealModel = true;
                CacheNodes();
                GroundModel();
                ApplyDefaultAppearance();
            }
            else
            {
                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.transform.SetParent(transform, false);
                body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                body.transform.localScale = new Vector3(0.56f, 0.72f, 0.42f);
                Destroy(body.GetComponent<Collider>());
                var br = body.GetComponent<Renderer>();
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                var bm = new Material(sh);
                bm.color = new Color(0.28f, 0.46f, 0.54f, 1f);
                br.sharedMaterial = bm;
                _allRends.Add(br);
                _bodyRend = br;
            }
            var socketGo = new GameObject("HandSocketR");
            socketGo.transform.SetParent(transform, false);
            socketGo.transform.localPosition = _handBaseLocalPos;
            socketGo.transform.localRotation = _handBaseLocalRot;
            _handSocket = socketGo.transform;
            var tagGo = new GameObject("NameTag");
            tagGo.transform.SetParent(transform, false);
            tagGo.transform.localPosition = new Vector3(0f, 2.16f, 0f);
            _nameTag = tagGo.AddComponent<TextMeshPro>();
            _nameTag.text = DisplayName;
            _nameTag.fontSize = 1.6f;
            _nameTag.alignment = TextAlignmentOptions.Center;
            _nameTag.color = new Color(0.95f, 0.93f, 0.88f, 1f);
        }
        private void CacheNodes()
        {
            _clothByItem.Clear();
            _hairRends.Clear();
            _beardRends.Clear();
            _allRends.Clear();
            for (int i = 0; i < _hairNodes.Length; i++) _hairNodes[i] = null;
            for (int i = 0; i < _beardNodes.Length; i++) _beardNodes[i] = null;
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
            var transforms = _modelRoot.GetComponentsInChildren<Transform>(true);
            for (int t = 0; t < transforms.Length; t++)
            {
                Transform tr = transforms[t];
                string n = tr.name;
                var rr = tr.GetComponent<Renderer>();
                if (rr != null) _allRends.Add(rr);
                for (int m = 0; m < map.Length; m++)
                {
                    if (n.Contains(map[m].name) && !_clothByItem.ContainsKey(map[m].item))
                    {
                        _clothByItem[map[m].item] = tr.gameObject;
                        tr.gameObject.SetActive(false);
                        break;
                    }
                }
                for (int h = 0; h < hairNames.Length; h++)
                {
                    if (n.Contains(hairNames[h]) && _hairNodes[h] == null)
                    {
                        _hairNodes[h] = tr.gameObject;
                        if (rr != null) _hairRends.Add(rr);
                    }
                }
                for (int b = 0; b < beardNames.Length; b++)
                {
                    if (n.Contains(beardNames[b]) && _beardNodes[b] == null)
                    {
                        _beardNodes[b] = tr.gameObject;
                        if (rr != null) _beardRends.Add(rr);
                    }
                }
                if (n.Contains("Survivor_Body") && _bodyRend == null) _bodyRend = rr;
                else if (n.Contains("Survivor_Brows") && _browsRend == null) _browsRend = rr;
                else if (n.Contains("Survivor_Eyes") && _eyesRend == null) _eyesRend = rr;
                else if (n.Contains("Survivor_BaseLoincloth") && _loinRend == null) _loinRend = rr;
            }
        }
        private void GroundModel()
        {
            if (_modelRoot == null) return;
            if (_bodyRend != null)
            {
                float minY = _bodyRend.bounds.min.y - transform.position.y;
                if (Mathf.Abs(minY) > 0.005f) _modelRoot.localPosition = new Vector3(0f, -minY, 0f);
            }
            _modelBaseLocalPos = _modelRoot.localPosition;
        }
        private void ApplyDefaultAppearance()
        {
            for (int i = 0; i < _hairNodes.Length; i++) if (_hairNodes[i] != null) _hairNodes[i].SetActive(i == 0);
            for (int i = 0; i < _beardNodes.Length; i++) if (_beardNodes[i] != null) _beardNodes[i].SetActive(false);
            TintRenderer(_bodyRend, _skinColor);
            TintRenderer(_browsRend, CharacterAppearanceManager.HairColors[0]);
            for (int i = 0; i < _hairRends.Count; i++) TintRenderer(_hairRends[i], CharacterAppearanceManager.HairColors[0]);
            for (int i = 0; i < _beardRends.Count; i++) TintRenderer(_beardRends[i], CharacterAppearanceManager.HairColors[0]);
            TintRenderer(_eyesRend, CharacterAppearanceManager.EyeColors[0]);
            TintRenderer(_loinRend, CharacterAppearanceManager.LoinclothColors[0]);
        }
        public void ApplyAppearancePayload(string payload)
        {
            if (string.IsNullOrEmpty(payload)) return;
            string[] p = payload.Split(',');
            if (p.Length < 13) return;
            var ic = System.Globalization.CultureInfo.InvariantCulture;
            int skin = int.TryParse(p[0], out int v0) ? v0 : 2;
            int hair = int.TryParse(p[1], out int v1) ? v1 : 0;
            int beard = int.TryParse(p[2], out int v2) ? v2 : 0;
            int hCol = int.TryParse(p[3], out int v3) ? v3 : 0;
            int eCol = int.TryParse(p[4], out int v4) ? v4 : 0;
            int lCol = int.TryParse(p[5], out int v5) ? v5 : 0;
            float hSc = float.TryParse(p[6], System.Globalization.NumberStyles.Float, ic, out float f6) ? Mathf.Clamp(f6, 0.90f, 1.12f) : 1f;
            float bSc = float.TryParse(p[7], System.Globalization.NumberStyles.Float, ic, out float f7) ? Mathf.Clamp(f7, 0.88f, 1.16f) : 1f;
            _skinColor = CharacterAppearanceManager.SkinTones[Mathf.Clamp(skin, 0, CharacterAppearanceManager.SkinTones.Length - 1)];
            Color hc = CharacterAppearanceManager.HairColors[Mathf.Clamp(hCol, 0, CharacterAppearanceManager.HairColors.Length - 1)];
            Color ec = CharacterAppearanceManager.EyeColors[Mathf.Clamp(eCol, 0, CharacterAppearanceManager.EyeColors.Length - 1)];
            Color lc = CharacterAppearanceManager.LoinclothColors[Mathf.Clamp(lCol, 0, CharacterAppearanceManager.LoinclothColors.Length - 1)];
            _heightScale = hSc;
            _buildScale = bSc;
            for (int i = 0; i < _hairNodes.Length; i++) if (_hairNodes[i] != null) _hairNodes[i].SetActive(i == hair);
            for (int i = 0; i < _beardNodes.Length; i++) if (_beardNodes[i] != null) _beardNodes[i].SetActive(i == beard - 1);
            TintRenderer(_bodyRend, _skinColor);
            TintRenderer(_browsRend, hc);
            for (int i = 0; i < _hairRends.Count; i++) TintRenderer(_hairRends[i], hc);
            for (int i = 0; i < _beardRends.Count; i++) TintRenderer(_beardRends[i], hc);
            TintRenderer(_eyesRend, ec);
            TintRenderer(_loinRend, lc);
            if (_modelRoot != null)
            {
                _modelRoot.localScale = new Vector3(_buildScale, _heightScale, _buildScale);
                GroundModel();
            }
            foreach (var kv in _clothByItem) if (kv.Value != null) kv.Value.SetActive(false);
            for (int i = 8; i < 13; i++)
            {
                if (int.TryParse(p[i], out int itemId) && itemId > 0)
                {
                    var itemType = (ItemType)itemId;
                    if (_clothByItem.TryGetValue(itemType, out var go) && go != null) go.SetActive(true);
                }
            }
        }
        public void ApplyNetState(Vector3 pos, float yaw, string name, ItemType heldItem, float hp, int seq)
        {
            if (seq > 0 && _lastPoseSeq >= 0 && seq <= _lastPoseSeq && _lastPoseSeq - seq < 5000) return;
            if (seq > 0) _lastPoseSeq = seq;
            float now = Time.unscaledTime;
            if (!_hasSnapped)
            {
                _hasSnapped = true;
                transform.position = pos;
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                _targetPos = pos;
                _targetYaw = yaw;
                _netVel = Vector3.zero;
            }
            else
            {
                float dt = Mathf.Clamp(now - _lastPacketTime, 0.02f, 0.5f);
                Vector3 rawVel = (pos - _targetPos) / dt;
                if (rawVel.sqrMagnitude > 400f)
                {
                    transform.position = pos;
                    _netVel = Vector3.zero;
                }
                else
                {
                    _netVel = Vector3.Lerp(_netVel, rawVel, 0.6f);
                }
                _targetPos = pos;
                _targetYaw = yaw;
            }
            _lastPacketTime = now;
            if (hp >= 0f) RemoteHealth = Mathf.Clamp(hp, 0f, 100f);
            if (!string.IsNullOrEmpty(name)) DisplayName = name;
            UpdateNameTag();
            SetHeldItem(heldItem);
        }
        public void SetHeldItem(ItemType item)
        {
            if (item == ActiveItem) return;
            ActiveItem = item;
            if (_handSocket == null) return;
            foreach (var kv in _heldCache) if (kv.Value != null) kv.Value.SetActive(false);
            if (item == ItemType.None) return;
            if (!_heldCache.TryGetValue(item, out var go) || go == null)
            {
                go = BuildHeldVisual(item);
                _heldCache[item] = go;
            }
            if (go != null) go.SetActive(true);
        }
        private GameObject BuildHeldVisual(ItemType item)
        {
            GameObject prefab = _toolRef != null ? _toolRef.GetToolPrefab(item) : null;
            bool isTool = prefab != null;
            if (prefab == null) prefab = ItemRegistry.GetDropPrefab(item);
            if (prefab == null && _buildRef != null) prefab = _buildRef.GetPrefab(item);
            var holder = new GameObject($"RemoteHeld_{item}");
            holder.transform.SetParent(_handSocket, false);
            GameObject vis;
            if (prefab != null)
            {
                vis = Instantiate(prefab, holder.transform);
                vis.transform.localPosition = Vector3.zero;
                vis.transform.localRotation = Quaternion.identity;
                vis.transform.localScale = Vector3.one;
            }
            else
            {
                vis = GameObject.CreatePrimitive(PrimitiveType.Cube);
                vis.transform.SetParent(holder.transform, false);
                vis.transform.localScale = Vector3.one * 0.18f;
                var mr = vis.GetComponent<Renderer>();
                if (mr != null)
                {
                    if (_fallbackMat == null)
                    {
                        var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                        _fallbackMat = new Material(sh);
                    }
                    var mat = new Material(_fallbackMat);
                    mat.color = ToolController.GetItemTintColor(item);
                    mr.sharedMaterial = mat;
                }
            }
            foreach (var c in vis.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (var rb in vis.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb);
            foreach (var r in vis.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Bounds b = ToolController.ComputeLocalMeshBounds(holder.transform);
            float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            float targetSize = isTool ? 0.62f : 0.24f;
            if (maxDim > 0.001f)
            {
                float s = Mathf.Clamp(targetSize / maxDim, 0.08f, 3.0f);
                vis.transform.localScale *= s;
                b = ToolController.ComputeLocalMeshBounds(holder.transform);
            }
            vis.transform.localPosition -= isTool ? new Vector3(b.center.x, b.min.y + b.size.y * 0.22f, b.center.z) : b.center;
            holder.transform.localRotation = isTool ? Quaternion.Euler(22f, 0f, -6f) : Quaternion.Euler(10f, -15f, 0f);
            return holder;
        }
        public void PlaySwing(HandActionType action)
        {
            _swingDuration = action == HandActionType.SpearThrust ? 0.30f : 0.42f;
            _swingTimer = _swingDuration;
        }
        public void PlayHitReaction()
        {
            _hitTimer = 0.24f;
            TintRenderer(_bodyRend, new Color(0.95f, 0.32f, 0.26f, 1f));
        }
        public bool IsClothItemActive(ItemType item)
        {
            return _clothByItem.TryGetValue(item, out var go) && go != null && go.activeSelf;
        }
        private void UpdateNameTag()
        {
            if (_nameTag == null) return;
            _nameTag.text = RemoteHealth < 99.5f ? $"{DisplayName} [{Mathf.CeilToInt(RemoteHealth)}%]" : DisplayName;
        }
        private static void TintRenderer(Renderer r, Color col)
        {
            if (r == null) return;
            Material m = r.material;
            if (m == null) return;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            m.color = col;
        }
        private void Update()
        {
            float dt = Time.deltaTime;
            float extrap = Mathf.Clamp(Time.unscaledTime - _lastPacketTime, 0f, 0.14f);
            Vector3 desired = _targetPos + _netVel * extrap;
            transform.position = Vector3.Lerp(transform.position, desired, Mathf.Clamp01(dt * 15f));
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, _targetYaw, 0f), Mathf.Clamp01(dt * 15f));
            float horizSpeed = new Vector2(_netVel.x, _netVel.z).magnitude;
            if (_modelRoot != null)
            {
                if (horizSpeed > 0.2f) _walkPhase += dt * Mathf.Lerp(6f, 11.5f, Mathf.Clamp01(horizSpeed / 6f));
                float bob = horizSpeed > 0.2f ? Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.045f : Mathf.Sin(Time.time * 1.8f) * 0.008f;
                float sway = horizSpeed > 0.2f ? Mathf.Sin(_walkPhase) * 2.6f : 0f;
                float hitLean = _hitTimer > 0f ? -12f * (_hitTimer / 0.24f) : 0f;
                _modelRoot.localPosition = _modelBaseLocalPos + new Vector3(0f, bob, 0f);
                _modelRoot.localRotation = Quaternion.Euler(hitLean, 0f, sway);
            }
            if (_handSocket != null)
            {
                if (_swingTimer > 0f)
                {
                    _swingTimer = Mathf.Max(0f, _swingTimer - dt);
                    float u = 1f - (_swingTimer / Mathf.Max(0.05f, _swingDuration));
                    float swing = Mathf.Sin(u * Mathf.PI);
                    _handSocket.localPosition = _handBaseLocalPos + new Vector3(-0.06f * swing, 0.14f * swing, 0.22f * swing);
                    _handSocket.localRotation = _handBaseLocalRot * Quaternion.Euler(46f * swing, -12f * swing, 0f);
                }
                else
                {
                    float idleY = horizSpeed > 0.2f ? Mathf.Sin(_walkPhase) * 0.03f : 0f;
                    _handSocket.localPosition = _handBaseLocalPos + new Vector3(0f, idleY, 0f);
                    _handSocket.localRotation = _handBaseLocalRot;
                }
            }
            if (_hitTimer > 0f)
            {
                _hitTimer -= dt;
                if (_hitTimer <= 0f) TintRenderer(_bodyRend, _skinColor);
            }
            if (_nameTag != null && Camera.main != null)
            {
                _nameTag.transform.rotation = Quaternion.LookRotation(_nameTag.transform.position - Camera.main.transform.position, Vector3.up);
            }
        }
    }
}
