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
        public bool HasSkeleton => _hips != null && _thighL != null && _upperArmR != null;
        public float DebugThighAngle => _thighL != null ? Quaternion.Angle(_thighL.localRotation, _restRot.TryGetValue(_thighL, out var r) ? r : Quaternion.identity) : 0f;
        public float DebugArmAngle => _upperArmR != null ? Quaternion.Angle(_upperArmR.localRotation, _restRot.TryGetValue(_upperArmR, out var r) ? r : Quaternion.identity) : 0f;
        private Vector3 _targetPos;
        private Vector3 _netVel;
        private float _targetYaw;
        private float _targetPitch;
        private bool _netGrounded = true;
        private bool _netCrouching;
        private bool _netSprinting;
        private bool _deadHidden;
        private float _lastPacketTime;
        private int _lastPoseSeq = -1;
        private bool _hasSnapped;
        private Transform _modelRoot;
        private Transform _handSocket;
        private TextMeshPro _nameTag;
        private CapsuleCollider _rootCol;
        private ToolController _toolRef;
        private BuildingPlacementSystem _buildRef;
        private Transform _hips, _spine, _chest, _head;
        private Transform _upperArmL, _forearmL, _handL;
        private Transform _upperArmR, _forearmR, _handR;
        private Transform _thighL, _shinL, _footL;
        private Transform _thighR, _shinR, _footR;
        private readonly Dictionary<Transform, Quaternion> _restRot = new Dictionary<Transform, Quaternion>();
        private Vector3 _hipsRestLocalPos;
        private readonly Dictionary<ItemType, GameObject> _clothByItem = new Dictionary<ItemType, GameObject>();
        private readonly Dictionary<ItemType, GameObject> _heldCache = new Dictionary<ItemType, GameObject>();
        private readonly GameObject[] _hairNodes = new GameObject[4];
        private readonly GameObject[] _beardNodes = new GameObject[3];
        private readonly List<Renderer> _hairRends = new List<Renderer>();
        private readonly List<Renderer> _beardRends = new List<Renderer>();
        private Renderer _bodyRend, _browsRend, _eyesRend, _loinRend;
        private Color _skinColor = CharacterAppearanceManager.SkinTones[2];
        private float _heightScale = 1f;
        private float _buildScale = 1f;
        private float _gaitPhase;
        private float _animSpeed;
        private float _crouchBlend;
        private float _airBlend;
        private float _sprintBlend;
        private float _aimPitch;
        private float _swingTimer;
        private float _swingDuration = 0.36f;
        private HandActionType _swingAction = HandActionType.None;
        private float _hitTimer;
        private Vector3 _handBaseLocalPos = new Vector3(0.34f, 0.96f, 0.24f);
        public void Setup(string peerId, string displayName, GameObject survivorPrefab, ToolController toolRef, BuildingPlacementSystem buildRef)
        {
            PeerId = peerId;
            DisplayName = string.IsNullOrEmpty(displayName) ? "Игрок" : displayName;
            _toolRef = toolRef;
            _buildRef = buildRef;
            _rootCol = gameObject.AddComponent<CapsuleCollider>();
            _rootCol.center = new Vector3(0f, 0.92f, 0f);
            _rootCol.radius = 0.36f;
            _rootCol.height = 1.84f;
            if (survivorPrefab != null)
            {
                var model = Instantiate(survivorPrefab, transform);
                model.name = "SurvivorModel";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one;
                foreach (var c in model.GetComponentsInChildren<Collider>(true)) Destroy(c);
                foreach (var rb in model.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb);
                foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen = true;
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
                br.sharedMaterial = ToolController.CreateSafeMaterial(false, new Color(0.28f, 0.46f, 0.54f, 1f));
                _bodyRend = br;
            }
            var socketGo = new GameObject("HandSocketR");
            if (_handR != null)
            {
                socketGo.transform.SetParent(_handR, false);
                socketGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                socketGo.transform.localRotation = Quaternion.identity;
            }
            else
            {
                socketGo.transform.SetParent(transform, false);
                socketGo.transform.localPosition = _handBaseLocalPos;
                socketGo.transform.localRotation = Quaternion.identity;
            }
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
        private void CacheBone(Transform tr, ref Transform slot)
        {
            if (slot != null) return;
            slot = tr;
            _restRot[tr] = tr.localRotation;
        }
        private void CacheNodes()
        {
            _clothByItem.Clear();
            _hairRends.Clear();
            _beardRends.Clear();
            _restRot.Clear();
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
                switch (n)
                {
                    case "Hips": CacheBone(tr, ref _hips); _hipsRestLocalPos = tr.localPosition; break;
                    case "Spine": CacheBone(tr, ref _spine); break;
                    case "Chest": CacheBone(tr, ref _chest); break;
                    case "Head": CacheBone(tr, ref _head); break;
                    case "UpperArm_L": CacheBone(tr, ref _upperArmL); break;
                    case "Forearm_L": CacheBone(tr, ref _forearmL); break;
                    case "Hand_L": CacheBone(tr, ref _handL); break;
                    case "UpperArm_R": CacheBone(tr, ref _upperArmR); break;
                    case "Forearm_R": CacheBone(tr, ref _forearmR); break;
                    case "Hand_R": CacheBone(tr, ref _handR); break;
                    case "Thigh_L": CacheBone(tr, ref _thighL); break;
                    case "Shin_L": CacheBone(tr, ref _shinL); break;
                    case "Foot_L": CacheBone(tr, ref _footL); break;
                    case "Thigh_R": CacheBone(tr, ref _thighR); break;
                    case "Shin_R": CacheBone(tr, ref _shinR); break;
                    case "Foot_R": CacheBone(tr, ref _footR); break;
                }
                var rr = tr.GetComponent<Renderer>();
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
                    if (_clothByItem.TryGetValue((ItemType)itemId, out var go) && go != null) go.SetActive(true);
                }
            }
        }
        public void SetDeadHidden(bool hidden)
        {
            if (_deadHidden == hidden) return;
            _deadHidden = hidden;
            if (_modelRoot != null) _modelRoot.gameObject.SetActive(!hidden);
            if (_nameTag != null) _nameTag.gameObject.SetActive(!hidden);
            if (_rootCol != null) _rootCol.enabled = !hidden;
        }
        public void ApplyNetState(Vector3 pos, float yaw, float pitch, string name, ItemType heldItem, float hp, int seq, bool grounded, bool crouching, bool sprinting, bool isDead)
        {
            if (seq > 0 && _lastPoseSeq >= 0 && seq <= _lastPoseSeq && _lastPoseSeq - seq < 5000) return;
            if (seq > 0) _lastPoseSeq = seq;
            SetDeadHidden(isDead);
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
            _targetPitch = Mathf.Clamp(pitch, -75f, 75f);
            _netGrounded = grounded;
            _netCrouching = crouching;
            _netSprinting = sprinting;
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
                if (mr != null) mr.sharedMaterial = ToolController.CreateSafeMaterial(false, ToolController.GetItemTintColor(item));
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
            _swingAction = action;
            _swingDuration = action == HandActionType.SpearThrust ? 0.34f : (action == HandActionType.AxeChop || action == HandActionType.RockMine ? 0.52f : 0.40f);
            _swingTimer = _swingDuration;
        }
        public void PlayHitReaction()
        {
            _hitTimer = 0.26f;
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
        private void SetBonePose(Transform bone, float pitchDeg, float yawDeg, float rollDeg)
        {
            if (bone == null || bone.parent == null || !_restRot.TryGetValue(bone, out Quaternion rest)) return;
            Quaternion deltaWorld = Quaternion.AngleAxis(yawDeg, transform.up)
                * Quaternion.AngleAxis(pitchDeg, transform.right)
                * Quaternion.AngleAxis(rollDeg, transform.forward);
            Quaternion restWorld = bone.parent.rotation * rest;
            bone.rotation = deltaWorld * restWorld;
        }
        private void AnimateSkeleton(float dt, float horizSpeed)
        {
            _animSpeed = Mathf.Lerp(_animSpeed, horizSpeed, dt * 10f);
            _crouchBlend = Mathf.Lerp(_crouchBlend, _netCrouching ? 1f : 0f, dt * 10f);
            _airBlend = Mathf.Lerp(_airBlend, _netGrounded ? 0f : 1f, dt * 10f);
            _sprintBlend = Mathf.Lerp(_sprintBlend, (_netSprinting && horizSpeed > 2.5f) ? 1f : 0f, dt * 8f);
            _aimPitch = Mathf.Lerp(_aimPitch, _targetPitch, dt * 12f);
            float move01 = Mathf.Clamp01(_animSpeed / 4.5f);
            float freq = Mathf.Lerp(6.5f, 11.2f, _sprintBlend);
            if (_netGrounded && move01 > 0.05f) _gaitPhase += dt * freq * Mathf.Lerp(0.6f, 1.08f, move01);
            float s = Mathf.Sin(_gaitPhase);
            float c = Mathf.Cos(_gaitPhase);
            float breath = Mathf.Sin(Time.time * 2.1f);
            float legAmp = Mathf.Lerp(34f, 54f, _sprintBlend) * move01 * (1f - _airBlend);
            float armAmp = Mathf.Lerp(28f, 48f, _sprintBlend) * move01 * (1f - _airBlend);
            float bounceY = Mathf.Abs(s) * Mathf.Lerp(0.03f, 0.065f, _sprintBlend) * move01 * (1f - _airBlend);
            float crouchDrop = _crouchBlend * 0.28f;
            if (_hips != null) _hips.localPosition = _hipsRestLocalPos + new Vector3(0f, bounceY - crouchDrop, 0f);
            float hitLean = _hitTimer > 0f ? -16f * (_hitTimer / 0.26f) : 0f;
            float spineLean = _crouchBlend * 18f + _sprintBlend * 12f + hitLean;
            float twist = s * Mathf.Lerp(7f, 12f, _sprintBlend) * move01;
            float swingPct = 0f;
            float swingWind = 0f;
            float swingHit = 0f;
            if (_swingTimer > 0f)
            {
                _swingTimer = Mathf.Max(0f, _swingTimer - dt);
                swingPct = 1f - (_swingTimer / Mathf.Max(0.05f, _swingDuration));
                swingWind = Mathf.Sin(Mathf.Clamp01(swingPct / 0.35f) * Mathf.PI);
                swingHit = Mathf.Sin(Mathf.Clamp01((swingPct - 0.30f) / 0.55f) * Mathf.PI);
            }
            float chestSwingYaw = _swingTimer > 0f ? (swingWind * -20f + swingHit * 26f) : 0f;
            SetBonePose(_hips, 0f, -twist * 0.5f, 0f);
            SetBonePose(_spine, spineLean * 0.55f, twist * 0.6f, 0f);
            SetBonePose(_chest, spineLean * 0.45f + breath * 2.2f, twist * 0.8f + chestSwingYaw, 0f);
            SetBonePose(_head, _aimPitch * 0.65f - spineLean * 0.35f + hitLean * 0.5f, -twist * 0.4f, 0f);
            float thighL = s * legAmp - _crouchBlend * 42f - _airBlend * 22f;
            float thighR = -s * legAmp - _crouchBlend * 42f + _airBlend * 10f;
            float kneeL = Mathf.Max(0f, -c) * Mathf.Lerp(40f, 68f, _sprintBlend) * move01 * (1f - _airBlend) + _crouchBlend * 66f + _airBlend * 38f;
            float kneeR = Mathf.Max(0f, c) * Mathf.Lerp(40f, 68f, _sprintBlend) * move01 * (1f - _airBlend) + _crouchBlend * 66f + _airBlend * 24f;
            SetBonePose(_thighL, thighL, 0f, 0f);
            SetBonePose(_shinL, kneeL, 0f, 0f);
            SetBonePose(_footL, -kneeL * 0.35f - thighL * 0.2f, 0f, 0f);
            SetBonePose(_thighR, thighR, 0f, 0f);
            SetBonePose(_shinR, kneeR, 0f, 0f);
            SetBonePose(_footR, -kneeR * 0.35f - thighR * 0.2f, 0f, 0f);
            float armL = -s * armAmp - _airBlend * 28f - _crouchBlend * 12f;
            float elbowL = -Mathf.Max(10f, Mathf.Abs(s) * 28f * move01 + _crouchBlend * 20f);
            SetBonePose(_upperArmL, armL, 0f, -6f - _airBlend * 14f);
            SetBonePose(_forearmL, elbowL, 0f, 0f);
            SetBonePose(_handL, 0f, 0f, 0f);
            bool holding = ActiveItem != ItemType.None;
            float baseArmR = holding ? -38f : s * armAmp;
            float baseElbowR = holding ? -34f : -Mathf.Max(10f, Mathf.Abs(s) * 28f * move01);
            float swArm = 0f;
            float swElbow = 0f;
            float swRoll = 6f + _airBlend * 14f;
            if (_swingTimer > 0f)
            {
                if (_swingAction == HandActionType.SpearThrust)
                {
                    swArm = swingWind * 18f - swingHit * 48f;
                    swElbow = swingWind * -35f + swingHit * 28f;
                }
                else
                {
                    swArm = swingWind * -72f + swingHit * 84f;
                    swElbow = swingWind * -28f + swingHit * 22f;
                    swRoll += swingWind * 12f - swingHit * 18f;
                }
            }
            SetBonePose(_upperArmR, baseArmR + swArm - _airBlend * 18f, 0f, swRoll);
            SetBonePose(_forearmR, baseElbowR + swElbow, 0f, 0f);
            SetBonePose(_handR, holding ? 14f : 0f, 0f, 0f);
        }
        private void Update()
        {
            float dt = Time.deltaTime;
            float extrap = Mathf.Clamp(Time.unscaledTime - _lastPacketTime, 0f, 0.14f);
            Vector3 desired = _targetPos + _netVel * extrap;
            transform.position = Vector3.Lerp(transform.position, desired, Mathf.Clamp01(dt * 15f));
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, _targetYaw, 0f), Mathf.Clamp01(dt * 15f));
            if (!_deadHidden && HasSkeleton) AnimateSkeleton(dt, new Vector2(_netVel.x, _netVel.z).magnitude);
            if (_hitTimer > 0f)
            {
                _hitTimer -= dt;
                if (_hitTimer <= 0f) TintRenderer(_bodyRend, _skinColor);
            }
            if (_nameTag != null && _nameTag.gameObject.activeSelf && Camera.main != null)
            {
                _nameTag.transform.rotation = Quaternion.LookRotation(_nameTag.transform.position - Camera.main.transform.position, Vector3.up);
            }
        }
    }
}
