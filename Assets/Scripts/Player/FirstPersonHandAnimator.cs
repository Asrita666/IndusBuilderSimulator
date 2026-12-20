using System;
using UnityEngine;
using IndusBuilder.Character;
using IndusBuilder.Inventory;

namespace IndusBuilder.Player
{
    public enum HandActionType
    {
        None = 0,
        Equip = 1,
        AxeChop = 2,
        DigShovel = 3,
        DigStick = 4,
        SculptClay = 5,
        ScoopWater = 6,
        Pickup = 7,
        RockMine = 8,
        BareHandGather = 9,
        SmearClay = 10,
        SpearThrust = 11,
        Consume = 12,
        PlaceBuild = 13,
        TorchSweep = 14,
        TrowelSmear = 15
    }
    public class FirstPersonHandAnimator : MonoBehaviour
    {
        [SerializeField] private GameObject _armsPrefab;
        [SerializeField] private PlayerInventory _inventory;
        private Transform _armsRoot;
        private Transform _armL;
        private Transform _armR;
        private Transform _toolMountR;
        private GameObject _sleeveL;
        private GameObject _sleeveR;
        private Renderer _armLRend;
        private Renderer _armRRend;
        private Renderer _sleeveLRend;
        private Renderer _sleeveRRend;
        private Vector3 _basePosL;
        private Quaternion _baseRotL;
        private Vector3 _basePosR;
        private Quaternion _baseRotR;
        private HandActionType _activeAction = HandActionType.None;
        private float _actionElapsed;
        private float _actionDuration;
        private float _impactNormTime;
        private bool _impactFired;
        private float _hitStopTimer;
        private Action _onImpactCallback;
        private float _bobPhase;
        private Vector2 _swayCurrent;
        private float _landDip;
        private float _landDipVel;
        private float _kickTimer;
        private Vector3 _kickTargetEuler;
        private Vector3 _currentKickEuler;
        private bool _hasHeldTool;
        private float _rightVis;
        private float _leftVis;
        private float _sprintBlend;
        private float _strafeTilt;
        public Transform ToolMount => _toolMountR != null ? _toolMountR : transform;
        public bool IsActionBusy => _activeAction != HandActionType.None;
        public HandActionType CurrentAction => _activeAction;
        public Vector3 CameraKickEuler => _currentKickEuler;
        public Transform ArmLeft => _armL;
        public Transform ArmRight => _armR;
        public bool AreHandsHidden => _rightVis < 0.05f && _leftVis < 0.05f;
        public bool IsLeftVisible => _leftVis > 0.1f;
        public bool IsRightVisible => _rightVis > 0.1f;
        public void SetHeldTool(bool hasTool)
        {
            _hasHeldTool = hasTool;
            if (!hasTool)
            {
                if (_activeAction == HandActionType.Equip) _activeAction = HandActionType.None;
                if (_activeAction == HandActionType.None)
                {
                    _rightVis = 0f;
                    _leftVis = 0f;
                    if (_armR != null) _armR.gameObject.SetActive(false);
                    if (_armL != null) _armL.gameObject.SetActive(false);
                }
            }
        }
        public void Configure(GameObject armsPrefab, PlayerInventory inventory)
        {
            _armsPrefab = armsPrefab;
            _inventory = inventory;
            EnsureArmsBuilt();
            SyncSleeves();
        }
        private void Awake()
        {
            EnsureArmsBuilt();
            if (_inventory != null) _inventory.OnChanged += SyncSleeves;
            var app = CharacterAppearanceManager.EnsureExists();
            app.OnAppearanceChanged -= SyncAppearance;
            app.OnAppearanceChanged += SyncAppearance;
            SyncAppearance();
        }
        private void OnDestroy()
        {
            if (_inventory != null) _inventory.OnChanged -= SyncSleeves;
            if (CharacterAppearanceManager.Instance != null) CharacterAppearanceManager.Instance.OnAppearanceChanged -= SyncAppearance;
        }
        public void EnsureArmsBuilt()
        {
            if (_armsRoot != null) return;
            var existing = transform.Find("FPArmsRig");
            if (existing != null)
            {
                if (Application.isPlaying && _armsPrefab != null)
                {
                    Destroy(existing.gameObject);
                }
                else
                {
                    _armsRoot = existing;
                    BindHierarchy();
                    return;
                }
            }
            if (_armsPrefab == null) return;
            var go = Instantiate(_armsPrefab, transform);
            go.name = "FPArmsRig";
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            _armsRoot = go.transform;
            BindHierarchy();
            SyncSleeves();
            SyncAppearance();
        }
        private void BindHierarchy()
        {
            if (_armsRoot == null) return;
            var all = _armsRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                var n = all[i].name;
                if (n == "ArmRoot_L") _armL = all[i];
                else if (n == "ArmRoot_R") _armR = all[i];
                else if (n == "ToolMount_R") _toolMountR = all[i];
                else if (n == "FP_Arm_L") _armLRend = all[i].GetComponent<Renderer>();
                else if (n == "FP_Arm_R") _armRRend = all[i].GetComponent<Renderer>();
                else if (n == "Sleeve_L") { _sleeveL = all[i].gameObject; _sleeveLRend = all[i].GetComponent<Renderer>(); }
                else if (n == "Sleeve_R") { _sleeveR = all[i].gameObject; _sleeveRRend = all[i].GetComponent<Renderer>(); }
            }
            if (_armL != null)
            {
                _basePosL = _armL.localPosition + new Vector3(-0.02f, 0.04f, -0.04f);
                _baseRotL = _armL.localRotation;
                _leftVis = 0f;
                _armL.gameObject.SetActive(false);
            }
            if (_armR != null)
            {
                _basePosR = _armR.localPosition + new Vector3(0.02f, 0.05f, -0.05f);
                _baseRotR = _armR.localRotation;
                _rightVis = 0f;
                _armR.gameObject.SetActive(false);
            }
        }
        private void SyncSleeves()
        {
            var torso = _inventory != null ? _inventory.GetEquip((int)EquipSlotType.Torso) : default;
            bool hasVest = !torso.IsEmpty;
            if (_sleeveL != null) _sleeveL.SetActive(hasVest);
            if (_sleeveR != null) _sleeveR.SetActive(hasVest);
            if (hasVest)
            {
                Color c = torso.Item switch
                {
                    ItemType.ClothHideCoat => new Color(0.26f, 0.19f, 0.13f, 1f),
                    ItemType.ClothBambooArmor => new Color(0.42f, 0.38f, 0.19f, 1f),
                    ItemType.ClothIronCuirass => new Color(0.32f, 0.35f, 0.39f, 1f),
                    _ => new Color(0.56f, 0.44f, 0.28f, 1f)
                };
                TintRenderer(_sleeveLRend, c);
                TintRenderer(_sleeveRRend, c);
            }
        }
        private void SyncAppearance()
        {
            var app = CharacterAppearanceManager.EnsureExists();
            TintRenderer(_armLRend, app.SkinColor);
            TintRenderer(_armRRend, app.SkinColor);
        }
        private static void TintRenderer(Renderer r, Color col)
        {
            if (r == null) return;
            Material m = Application.isPlaying ? r.material : r.sharedMaterial;
            if (m == null) return;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            m.color = col;
        }
        public void SetArmsVisible(bool visible)
        {
            if (_armsRoot != null) _armsRoot.gameObject.SetActive(visible);
        }
        public bool TriggerAction(HandActionType type, Action onImpact = null)
        {
            if (type == HandActionType.None) return false;
            if (_activeAction != HandActionType.None && type != HandActionType.Equip) return false;
            EnsureArmsBuilt();
            _activeAction = type;
            _actionElapsed = 0f;
            _impactFired = false;
            _hitStopTimer = 0f;
            _onImpactCallback = onImpact;
            switch (type)
            {
                case HandActionType.AxeChop: _actionDuration = 0.78f; _impactNormTime = 0.45f; break;
                case HandActionType.RockMine: _actionDuration = 0.72f; _impactNormTime = 0.46f; break;
                case HandActionType.DigShovel: _actionDuration = 0.66f; _impactNormTime = 0.44f; break;
                case HandActionType.DigStick: _actionDuration = 0.50f; _impactNormTime = 0.44f; break;
                case HandActionType.SculptClay: _actionDuration = 0.48f; _impactNormTime = 0.46f; break;
                case HandActionType.SmearClay: _actionDuration = 0.46f; _impactNormTime = 0.45f; break;
                case HandActionType.ScoopWater: _actionDuration = 0.60f; _impactNormTime = 0.48f; break;
                case HandActionType.Pickup: _actionDuration = 0.34f; _impactNormTime = 0.46f; break;
                case HandActionType.BareHandGather: _actionDuration = 0.44f; _impactNormTime = 0.46f; break;
                case HandActionType.Equip: _actionDuration = 0.28f; _impactNormTime = 1.0f; break;
                case HandActionType.SpearThrust: _actionDuration = 0.42f; _impactNormTime = 0.42f; break;
                case HandActionType.Consume: _actionDuration = 0.38f; _impactNormTime = 0.52f; break;
                case HandActionType.PlaceBuild: _actionDuration = 0.26f; _impactNormTime = 0.40f; break;
                case HandActionType.TorchSweep: _actionDuration = 0.42f; _impactNormTime = 0.45f; break;
                case HandActionType.TrowelSmear: _actionDuration = 0.40f; _impactNormTime = 0.45f; break;
                default: _actionDuration = 0.45f; _impactNormTime = 0.45f; break;
            }
            return true;
        }
        public void TriggerLand(float impact01)
        {
            _landDipVel -= Mathf.Lerp(0.45f, 1.05f, Mathf.Clamp01(impact01));
        }
        public void UpdateLocomotion(float horizSpeed, float maxSpeed, bool grounded, bool sprinting, bool crouching, Vector2 lookDelta, float strafeInput = 0f)
        {
            EnsureArmsBuilt();
            if (_armsRoot == null) return;
            float dt = Time.deltaTime;
            float speedNorm = Mathf.Clamp01(horizSpeed / Mathf.Max(1f, maxSpeed));
            bool wantRight = _hasHeldTool || (_activeAction != HandActionType.None && _activeAction != HandActionType.Pickup);
            bool wantLeft = _activeAction == HandActionType.Pickup || _activeAction == HandActionType.BareHandGather || _activeAction == HandActionType.SculptClay || _activeAction == HandActionType.SmearClay || _activeAction == HandActionType.DigShovel;
            _rightVis = Mathf.MoveTowards(_rightVis, wantRight ? 1f : 0f, dt * (wantRight ? 12.0f : 7.0f));
            _leftVis = Mathf.MoveTowards(_leftVis, wantLeft ? 1f : 0f, dt * (wantLeft ? 12.0f : 7.5f));
            bool isSprintCarry = sprinting && grounded && speedNorm > 0.25f && _activeAction == HandActionType.None;
            _sprintBlend = Mathf.Lerp(_sprintBlend, isSprintCarry ? 1f : 0f, dt * 8f);
            _strafeTilt = Mathf.Lerp(_strafeTilt, -strafeInput * 3.5f, dt * 8f);
            float freq = sprinting ? 11.8f : (crouching ? 5.8f : 8.2f);
            if (grounded && speedNorm > 0.08f) _bobPhase += dt * freq * Mathf.Lerp(0.7f, 1.05f, speedNorm);
            else _bobPhase += dt * 1.5f;
            float bobX = Mathf.Cos(_bobPhase * 0.5f) * (grounded ? 0.015f * speedNorm : 0.002f);
            float bobY = Mathf.Abs(Mathf.Sin(_bobPhase * 0.5f)) * (grounded ? -0.018f * speedNorm : 0f) + Mathf.Sin(Time.time * 1.7f) * 0.0035f;
            Vector2 targetSway = Vector2.ClampMagnitude(-lookDelta * 0.0045f, 0.036f);
            _swayCurrent = Vector2.Lerp(_swayCurrent, targetSway, dt * 10f);
            float springK = 85f;
            float damp = 11f;
            _landDipVel += (-springK * _landDip - damp * _landDipVel) * dt;
            _landDip += _landDipVel * dt;
            _landDip = Mathf.Clamp(_landDip, -0.10f, 0.04f);
            if (_kickTimer > 0f)
            {
                _kickTimer = Mathf.Max(0f, _kickTimer - dt);
                _currentKickEuler = Vector3.Lerp(_currentKickEuler, _kickTargetEuler, dt * 22f);
            }
            else
            {
                _currentKickEuler = Vector3.Lerp(_currentKickEuler, Vector3.zero, dt * 14f);
            }
            float spSin = Mathf.Sin(_bobPhase);
            float spCos = Mathf.Cos(_bobPhase);
            Vector3 addPosR = new Vector3(_swayCurrent.x + bobX, _swayCurrent.y + bobY + _landDip, 0f);
            Vector3 addRotR = new Vector3(_swayCurrent.y * 120f, -_swayCurrent.x * 160f, _strafeTilt);
            Vector3 addPosL = new Vector3(_swayCurrent.x - bobX * 0.7f, _swayCurrent.y + bobY * 0.8f + _landDip, 0f);
            Vector3 addRotL = new Vector3(0f, 0f, _strafeTilt * 0.6f);
            if (_sprintBlend > 0.001f)
            {
                addPosR += _sprintBlend * new Vector3(-0.045f + spSin * 0.042f, -0.085f - Mathf.Abs(spCos) * 0.036f, -0.03f);
                addRotR += _sprintBlend * new Vector3(26f + Mathf.Cos(_bobPhase * 2f) * 4f, -28f, 16f - spSin * 8f);
            }
            if (_activeAction != HandActionType.None)
            {
                if (_hitStopTimer > 0f)
                {
                    _hitStopTimer -= dt;
                }
                else
                {
                    _actionElapsed += dt;
                }
                float t = Mathf.Clamp01(_actionElapsed / Mathf.Max(0.05f, _actionDuration));
                if (!_impactFired && t >= _impactNormTime)
                {
                    _impactFired = true;
                    if (_activeAction == HandActionType.AxeChop || _activeAction == HandActionType.RockMine)
                    {
                        _hitStopTimer = 0.045f;
                        _kickTargetEuler = new Vector3(-2.6f, RandomSign() * 1.4f, RandomSign() * 1.0f);
                        _kickTimer = 0.09f;
                    }
                    else if (_activeAction == HandActionType.DigShovel || _activeAction == HandActionType.DigStick)
                    {
                        _kickTargetEuler = new Vector3(1.6f, 0f, 0f);
                        _kickTimer = 0.07f;
                    }
                    var cb = _onImpactCallback;
                    _onImpactCallback = null;
                    cb?.Invoke();
                }
                EvaluateActionPose(_activeAction, t, ref addPosR, ref addRotR, ref addPosL, ref addRotL);
                if (t >= 1f)
                {
                    _activeAction = HandActionType.None;
                    _onImpactCallback = null;
                }
            }
            addPosR.y -= (1f - _rightVis) * 0.36f;
            addPosL.y -= (1f - _leftVis) * 0.36f;
            if (_armR != null)
            {
                bool showR = _rightVis > 0.02f;
                if (_armR.gameObject.activeSelf != showR) _armR.gameObject.SetActive(showR);
                if (showR)
                {
                    _armR.localPosition = _basePosR + addPosR;
                    _armR.localRotation = _baseRotR * Quaternion.Euler(addRotR);
                }
            }
            if (_armL != null)
            {
                bool showL = _leftVis > 0.02f;
                if (_armL.gameObject.activeSelf != showL) _armL.gameObject.SetActive(showL);
                if (showL)
                {
                    _armL.localPosition = _basePosL + addPosL;
                    _armL.localRotation = _baseRotL * Quaternion.Euler(addRotL);
                }
            }
        }
        private static float RandomSign()
        {
            return UnityEngine.Random.value < 0.5f ? -1f : 1f;
        }
        private static void EvaluateActionPose(HandActionType type, float t, ref Vector3 pR, ref Vector3 rR, ref Vector3 pL, ref Vector3 rL)
        {
            if (type == HandActionType.Equip)
            {
                float e = 1f - Mathf.Sin(t * Mathf.PI * 0.5f);
                pR += new Vector3(0f, -0.22f * e, -0.06f * e);
                rR += new Vector3(28f * e, 0f, 0f);
                pL += new Vector3(0f, -0.14f * e, 0f);
                return;
            }
            float w = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.30f, t));
            float s = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.30f, 0.46f, t));
            float rec = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.50f, 1.0f, t));
            float windWeight = w * (1f - s);
            float strikeWeight = s * (1f - rec);
            switch (type)
            {
                case HandActionType.AxeChop:
                    pR += windWeight * new Vector3(0.14f, 0.14f, -0.08f) + strikeWeight * new Vector3(-0.14f, -0.10f, 0.16f);
                    rR += windWeight * new Vector3(-42f, -18f, -26f) + strikeWeight * new Vector3(48f, 24f, 22f);
                    pL += windWeight * new Vector3(0.06f, 0.08f, 0.04f) + strikeWeight * new Vector3(0.02f, -0.06f, 0.08f);
                    rL += windWeight * new Vector3(-18f, 10f, 0f) + strikeWeight * new Vector3(16f, -8f, 0f);
                    break;
                case HandActionType.RockMine:
                    pR += windWeight * new Vector3(0.05f, 0.22f, -0.10f) + strikeWeight * new Vector3(-0.04f, -0.14f, 0.18f);
                    rR += windWeight * new Vector3(-56f, 0f, -10f) + strikeWeight * new Vector3(58f, 0f, 8f);
                    pL += windWeight * new Vector3(0.04f, 0.12f, 0f) + strikeWeight * new Vector3(0.02f, -0.08f, 0.06f);
                    break;
                case HandActionType.DigShovel:
                case HandActionType.DigStick:
                    pR += windWeight * new Vector3(0.03f, 0.06f, -0.06f) + strikeWeight * new Vector3(-0.04f, -0.08f, 0.08f);
                    rR += windWeight * new Vector3(-20f, 0f, 0f) + strikeWeight * new Vector3(26f, 0f, 0f);
                    pL += windWeight * new Vector3(0.06f, 0.04f, -0.04f) + strikeWeight * new Vector3(0.04f, -0.08f, 0.14f);
                    rL += strikeWeight * new Vector3(22f, 12f, 0f);
                    break;
                case HandActionType.SculptClay:
                    pR += windWeight * new Vector3(0.04f, 0.04f, 0.08f) + strikeWeight * new Vector3(-0.08f, -0.02f, 0.18f);
                    rR += strikeWeight * new Vector3(22f, -18f, 0f);
                    pL += windWeight * new Vector3(-0.04f, 0.04f, 0.08f) + strikeWeight * new Vector3(0.08f, -0.02f, 0.18f);
                    rL += strikeWeight * new Vector3(22f, 18f, 0f);
                    break;
                case HandActionType.SmearClay:
                    float sweep = Mathf.Sin(t * Mathf.PI * 2.0f) * 0.10f;
                    pR += new Vector3(-0.08f + sweep, 0.02f - Mathf.Abs(sweep) * 0.35f, 0.22f);
                    rR += new Vector3(28f, -12f + sweep * 140f, -10f);
                    pL += new Vector3(0.08f + sweep * 0.9f, 0.02f - Mathf.Abs(sweep) * 0.35f, 0.22f);
                    rL += new Vector3(28f, 12f + sweep * 140f, 10f);
                    break;
                case HandActionType.ScoopWater:
                    pR += windWeight * new Vector3(0.0f, -0.14f, 0.14f) + strikeWeight * new Vector3(0.0f, 0.08f, 0.08f);
                    rR += windWeight * new Vector3(28f, 0f, 0f) + strikeWeight * new Vector3(-18f, 0f, 0f);
                    break;
                case HandActionType.Pickup:
                    pL += windWeight * new Vector3(0.08f, -0.10f, 0.22f) + strikeWeight * new Vector3(0.04f, 0.02f, 0.06f);
                    rL += windWeight * new Vector3(24f, 10f, 0f) + strikeWeight * new Vector3(-10f, 0f, 0f);
                    break;
                case HandActionType.BareHandGather:
                    pR += windWeight * new Vector3(-0.06f, 0.02f, 0.20f) + strikeWeight * new Vector3(0.06f, -0.06f, -0.06f);
                    rR += windWeight * new Vector3(14f, -10f, 0f) + strikeWeight * new Vector3(-16f, 16f, 0f);
                    pL += windWeight * new Vector3(0.06f, 0.02f, 0.18f) + strikeWeight * new Vector3(-0.06f, -0.06f, -0.06f);
                    rL += windWeight * new Vector3(14f, 10f, 0f) + strikeWeight * new Vector3(-16f, -16f, 0f);
                    break;
                case HandActionType.SpearThrust:
                    pR += windWeight * new Vector3(0.03f, 0.02f, -0.14f) + strikeWeight * new Vector3(-0.03f, 0.02f, 0.30f);
                    rR += windWeight * new Vector3(10f, 0f, -4f) + strikeWeight * new Vector3(-8f, 0f, 2f);
                    break;
                case HandActionType.Consume:
                    float eat = Mathf.Sin(t * Mathf.PI);
                    pR += new Vector3(-0.14f * eat, 0.14f * eat, -0.10f * eat);
                    rR += new Vector3(-34f * eat, -18f * eat, -14f * eat);
                    break;
                case HandActionType.PlaceBuild:
                    float place = Mathf.Sin(t * Mathf.PI);
                    pR += new Vector3(-0.03f * place, -0.05f * place, 0.14f * place);
                    rR += new Vector3(20f * place, -6f * place, 0f);
                    break;
                case HandActionType.TorchSweep:
                    float sw = Mathf.Sin(t * Mathf.PI * 1.5f);
                    pR += new Vector3(-0.07f * sw, 0.03f * Mathf.Abs(sw), 0.14f * Mathf.Sin(t * Mathf.PI));
                    rR += new Vector3(18f * Mathf.Sin(t * Mathf.PI), -24f * sw, -10f * sw);
                    break;
                case HandActionType.TrowelSmear:
                    float ts = Mathf.Sin(t * Mathf.PI * 2.0f) * 0.09f;
                    pR += new Vector3(-0.05f + ts, 0.02f - Mathf.Abs(ts) * 0.28f, 0.16f);
                    rR += new Vector3(22f, -10f + ts * 150f, -8f);
                    break;
            }
        }
    }
}
