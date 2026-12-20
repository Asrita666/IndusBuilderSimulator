using UnityEngine;
using IndusBuilder.Audio;
using IndusBuilder.Inventory;
using IndusBuilder.Player;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.World
{
    public enum FaunaKind
    {
        Boar = 0,
        Deer = 1,
        Rabbit = 2,
        Fish = 3
    }
    public enum WildlifeState
    {
        Idle = 0,
        Graze = 1,
        Walk = 2,
        Flee = 3,
        Dying = 4
    }
    public class WildlifeAgent : MonoBehaviour
    {
        [SerializeField] private FaunaKind _kind = FaunaKind.Boar;
        [SerializeField] private float _maxHealth = 60f;
        private float _health;
        private WildlifeState _state = WildlifeState.Walk;
        private Vector3 _moveDir = Vector3.forward;
        private float _stateTimer;
        private float _fleeTimer;
        private float _gaitPhase;
        private float _idlePhase;
        private float _hopProgress;
        private float _hitRecoilTimer;
        private float _deathTimer;
        private float _deathSide = 1f;
        private float _prevYaw;
        private Vector3 _spawnAnchor;
        private Transform _bodyPivot;
        private float _bodyHipHeight;
        private Transform _neckPivot;
        private Transform _headPivot;
        private Transform _earL;
        private Transform _earR;
        private Transform _legFL;
        private Transform _legFR;
        private Transform _legBL;
        private Transform _legBR;
        private Transform _tailPivot;
        private Transform _bodyRearPivot;
        private Transform _tailFinPivot;
        private Transform _pecFinL;
        private Transform _pecFinR;
        private Vector3 _bodyRestPos;
        private Quaternion _bodyRestRot = Quaternion.identity;
        private Quaternion _neckRestRot = Quaternion.identity;
        private Quaternion _headRestRot = Quaternion.identity;
        private Quaternion _earLRestRot = Quaternion.identity;
        private Quaternion _earRRestRot = Quaternion.identity;
        private Quaternion _legFLRestRot = Quaternion.identity;
        private Quaternion _legFRRestRot = Quaternion.identity;
        private Quaternion _legBLRestRot = Quaternion.identity;
        private Quaternion _legBRRestRot = Quaternion.identity;
        private Quaternion _tailRestRot = Quaternion.identity;
        private Quaternion _rearRestRot = Quaternion.identity;
        private Quaternion _tailFinRestRot = Quaternion.identity;
        private Quaternion _pecLRestRot = Quaternion.identity;
        private Quaternion _pecRRestRot = Quaternion.identity;
        private float _grazeBlend;
        private float _lookYawTarget;
        private float _lookYawCurrent;
        private float _lookTimer;
        private float _senseTimer;
        public FaunaKind Kind => _kind;
        public WildlifeState CurrentState => _state;
        public float Health => _health;
        public bool IsAlive => _health > 0f && _state != WildlifeState.Dying;
        public string DisplayName => _kind switch
        {
            FaunaKind.Boar => "Кабан",
            FaunaKind.Deer => "Олень",
            FaunaKind.Rabbit => "Кролик",
            FaunaKind.Fish => "Речная рыба",
            _ => "Зверь"
        };
        public void Configure(FaunaKind kind, Vector3 spawnAnchor)
        {
            _kind = kind;
            _spawnAnchor = spawnAnchor;
            _maxHealth = kind switch
            {
                FaunaKind.Boar => 70f,
                FaunaKind.Deer => 60f,
                FaunaKind.Rabbit => 25f,
                FaunaKind.Fish => 18f,
                _ => 40f
            };
            _health = _maxHealth;
            _idlePhase = Random.Range(0f, 100f);
            _gaitPhase = Random.Range(0f, Mathf.PI * 2f);
            _state = kind == FaunaKind.Fish ? WildlifeState.Walk : (Random.value < 0.65f ? WildlifeState.Walk : WildlifeState.Graze);
            _stateTimer = Random.Range(2.2f, 5.5f);
            float a = Random.Range(0f, Mathf.PI * 2f);
            _moveDir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            _prevYaw = transform.eulerAngles.y;
            _bodyHipHeight = kind switch
            {
                FaunaKind.Boar => 0.56f,
                FaunaKind.Deer => 1.04f,
                FaunaKind.Rabbit => 0.17f,
                _ => 0f
            };
            CacheRigPivots();
            if (_kind != FaunaKind.Fish)
            {
                Vector3 p = transform.position;
                p.y = VoxelWorldManager.EvaluateTerrainHeight(p.x, p.z) + _bodyHipHeight;
                transform.position = p;
            }
            var existingCols = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < existingCols.Length; i++) Destroy(existingCols[i]);
            var bc = gameObject.AddComponent<BoxCollider>();
            bc.size = kind switch
            {
                FaunaKind.Boar => new Vector3(0.75f, 0.90f, 1.40f),
                FaunaKind.Deer => new Vector3(0.68f, 1.75f, 1.55f),
                FaunaKind.Rabbit => new Vector3(0.42f, 0.48f, 0.54f),
                _ => new Vector3(0.32f, 0.30f, 0.74f)
            };
            bc.center = kind == FaunaKind.Fish ? new Vector3(0f, 0f, 0f) : new Vector3(0f, bc.size.y * 0.5f - _bodyHipHeight, 0f);
        }
        public void ForceStateForTest(WildlifeState st, Vector3 dir)
        {
            _state = st;
            _stateTimer = 8f;
            if (st == WildlifeState.Flee) _fleeTimer = 8f;
            if (st == WildlifeState.Graze) _grazeBlend = 1f;
            if (dir.sqrMagnitude > 0.001f)
            {
                _moveDir = new Vector3(dir.x, 0f, dir.z).normalized;
                transform.rotation = Quaternion.LookRotation(_moveDir, Vector3.up);
            }
        }
        private void CacheRigPivots()
        {
            var trs = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < trs.Length; i++)
            {
                var t = trs[i];
                if (t == transform) continue;
                switch (t.name)
                {
                    case "BodyPivot": _bodyPivot = t; _bodyRestPos = t.localPosition; _bodyRestRot = t.localRotation; break;
                    case "NeckPivot": _neckPivot = t; _neckRestRot = t.localRotation; break;
                    case "HeadPivot": _headPivot = t; _headRestRot = t.localRotation; break;
                    case "EarL": _earL = t; _earLRestRot = t.localRotation; break;
                    case "EarR": _earR = t; _earRRestRot = t.localRotation; break;
                    case "LegFL": _legFL = t; _legFLRestRot = t.localRotation; break;
                    case "LegFR": _legFR = t; _legFRRestRot = t.localRotation; break;
                    case "LegBL": _legBL = t; _legBLRestRot = t.localRotation; break;
                    case "LegBR": _legBR = t; _legBRRestRot = t.localRotation; break;
                    case "TailPivot": _tailPivot = t; _tailRestRot = t.localRotation; break;
                    case "BodyRearPivot": _bodyRearPivot = t; _rearRestRot = t.localRotation; break;
                    case "TailFinPivot": _tailFinPivot = t; _tailFinRestRot = t.localRotation; break;
                    case "PecFinL": _pecFinL = t; _pecLRestRot = t.localRotation; break;
                    case "PecFinR": _pecFinR = t; _pecRRestRot = t.localRotation; break;
                }
            }
            if (_bodyPivot == null)
            {
                var wrap = new GameObject("AnimBodyRoot").transform;
                wrap.SetParent(transform, false);
                var kids = new System.Collections.Generic.List<Transform>();
                for (int i = 0; i < transform.childCount; i++)
                {
                    var ch = transform.GetChild(i);
                    if (ch != wrap) kids.Add(ch);
                }
                for (int i = 0; i < kids.Count; i++) kids[i].SetParent(wrap, true);
                _bodyPivot = wrap;
                _bodyRestPos = Vector3.zero;
                _bodyRestRot = Quaternion.identity;
            }
        }
        private void Update()
        {
            if (!Application.isPlaying) return;
            float dt = Time.deltaTime;
            if (_state == WildlifeState.Dying)
            {
                _deathTimer += dt;
                float u = Mathf.Clamp01(_deathTimer / 0.45f);
                float eased = u * u * (3f - 2f * u);
                if (_bodyPivot != null)
                {
                    _bodyPivot.localRotation = _bodyRestRot * Quaternion.Euler(0f, 0f, _deathSide * 84f * eased);
                    _bodyPivot.localPosition = _bodyRestPos - new Vector3(0f, _bodyRestPos.y * 0.58f * eased, 0f);
                }
                else
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, transform.rotation * Quaternion.Euler(0f, 0f, _deathSide * 84f), dt * 8f);
                }
                if (_deathTimer >= 0.50f)
                {
                    SpawnLoot();
                    Destroy(gameObject);
                }
                return;
            }
            if (_hitRecoilTimer > 0f) _hitRecoilTimer = Mathf.Max(0f, _hitRecoilTimer - dt);
            _idlePhase += dt;
            UpdatePlayerSense(dt);
            UpdateStateMachine(dt);
            float moveSpeed = MoveAgent(dt);
            if (_kind == FaunaKind.Fish) AnimateFish(dt, moveSpeed);
            else if (_kind == FaunaKind.Rabbit) AnimateRabbit(dt, moveSpeed);
            else AnimateQuadruped(dt, moveSpeed);
        }
        private void UpdatePlayerSense(float dt)
        {
            if (_state == WildlifeState.Flee) return;
            _senseTimer -= dt;
            if (_senseTimer > 0f) return;
            _senseTimer = 0.45f;
            var dpc = Object.FindAnyObjectByType<DesktopPlayerController>();
            if (dpc == null || !dpc.gameObject.activeInHierarchy) return;
            float scareR = _kind == FaunaKind.Boar ? 3.8f : (_kind == FaunaKind.Fish ? 3.2f : 5.6f);
            Vector3 away = transform.position - dpc.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude < scareR * scareR && away.sqrMagnitude > 0.01f)
            {
                _moveDir = away.normalized;
                _state = WildlifeState.Flee;
                _fleeTimer = Random.Range(4.2f, 6.5f);
                _stateTimer = 1.6f;
            }
        }
        private void UpdateStateMachine(float dt)
        {
            _stateTimer -= dt;
            if (_fleeTimer > 0f)
            {
                _fleeTimer -= dt;
                if (_fleeTimer <= 0f && _state == WildlifeState.Flee)
                {
                    _state = _kind == FaunaKind.Fish ? WildlifeState.Walk : WildlifeState.Idle;
                    _stateTimer = Random.Range(2.0f, 4.2f);
                }
            }
            if (_stateTimer <= 0f)
            {
                if (_state == WildlifeState.Flee)
                {
                    _stateTimer = 1.2f;
                    float jitter = Random.Range(-35f, 35f);
                    _moveDir = Quaternion.Euler(0f, jitter, 0f) * _moveDir;
                    _moveDir.y = 0f;
                    if (_moveDir.sqrMagnitude > 0.001f) _moveDir.Normalize();
                    return;
                }
                if (_kind == FaunaKind.Fish)
                {
                    _state = WildlifeState.Walk;
                    _stateTimer = Random.Range(2.0f, 4.8f);
                    PickNewDirection();
                    return;
                }
                float r = Random.value;
                if (_state == WildlifeState.Walk)
                {
                    _state = r < 0.55f ? WildlifeState.Graze : WildlifeState.Idle;
                    _stateTimer = Random.Range(2.6f, 5.8f);
                }
                else
                {
                    if (r < 0.72f)
                    {
                        _state = WildlifeState.Walk;
                        _stateTimer = Random.Range(3.2f, 6.8f);
                        PickNewDirection();
                    }
                    else
                    {
                        _state = _state == WildlifeState.Idle ? WildlifeState.Graze : WildlifeState.Idle;
                        _stateTimer = Random.Range(2.4f, 4.8f);
                    }
                }
            }
            _lookTimer -= dt;
            if (_lookTimer <= 0f)
            {
                _lookTimer = Random.Range(1.4f, 3.6f);
                _lookYawTarget = _state == WildlifeState.Idle ? Random.Range(-36f, 36f) : Random.Range(-12f, 12f);
            }
            _lookYawCurrent = Mathf.Lerp(_lookYawCurrent, _lookYawTarget, dt * 3.5f);
        }
        private void PickNewDirection()
        {
            Vector3 toHome = _spawnAnchor - transform.position;
            toHome.y = 0f;
            if (toHome.sqrMagnitude > 26f * 26f)
            {
                _moveDir = (toHome.normalized + new Vector3(Random.Range(-0.35f, 0.35f), 0f, Random.Range(-0.35f, 0.35f))).normalized;
            }
            else
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                _moveDir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            }
        }
        private float MoveAgent(float dt)
        {
            bool moving = _state == WildlifeState.Walk || _state == WildlifeState.Flee;
            float baseSpeed = _kind switch
            {
                FaunaKind.Boar => 1.85f,
                FaunaKind.Deer => 2.25f,
                FaunaKind.Rabbit => 2.15f,
                _ => 1.35f
            };
            float speed = !moving ? 0f : (_state == WildlifeState.Flee ? baseSpeed * 2.25f : baseSpeed);
            if (_kind == FaunaKind.Rabbit && moving)
            {
                float hopRate = _state == WildlifeState.Flee ? 3.2f : 2.1f;
                _hopProgress = Mathf.Repeat(_hopProgress + dt * hopRate, 1f);
                float burst = _hopProgress < 0.72f ? Mathf.Sin((_hopProgress / 0.72f) * Mathf.PI) * 1.45f : 0.12f;
                speed *= burst;
            }
            if (speed > 0.01f)
            {
                Vector3 next = transform.position + _moveDir * (speed * dt);
                if (_kind == FaunaKind.Fish)
                {
                    float bedY = VoxelWorldManager.EvaluateTerrainHeight(next.x, next.z);
                    if (bedY > VoxelWorldManager.WaterLevelY - 0.30f)
                    {
                        _moveDir = Quaternion.Euler(0f, Random.Range(120f, 240f), 0f) * _moveDir;
                        _stateTimer = 1.2f;
                        return 0.4f;
                    }
                    next.y = Mathf.Clamp(VoxelWorldManager.WaterLevelY - 0.28f, bedY + 0.14f, VoxelWorldManager.WaterLevelY - 0.18f);
                    transform.position = next;
                }
                else
                {
                    float groundY = VoxelWorldManager.EvaluateTerrainHeight(next.x, next.z);
                    if (groundY < VoxelWorldManager.WaterLevelY + 0.20f)
                    {
                        _moveDir = Quaternion.Euler(0f, Random.Range(120f, 240f), 0f) * _moveDir;
                        _stateTimer = 1.2f;
                        return 0f;
                    }
                    float hopArc = (_kind == FaunaKind.Rabbit && _hopProgress < 0.72f)
                        ? Mathf.Sin((_hopProgress / 0.72f) * Mathf.PI) * (_state == WildlifeState.Flee ? 0.34f : 0.20f)
                        : 0f;
                    next.y = groundY + _bodyHipHeight + hopArc;
                    transform.position = next;
                }
                Quaternion targetRot = Quaternion.LookRotation(_moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * (_state == WildlifeState.Flee ? 9f : 5.5f));
            }
            return speed;
        }
        private void AnimateQuadruped(float dt, float speed)
        {
            bool flee = _state == WildlifeState.Flee;
            bool moving = speed > 0.15f;
            float targetGraze = _state == WildlifeState.Graze ? 1f : 0f;
            _grazeBlend = Mathf.MoveTowards(_grazeBlend, targetGraze, dt * 2.4f);
            float cycleRate = flee ? 12.5f : 6.4f;
            if (moving) _gaitPhase += dt * cycleRate;
            float strideAmp = !moving ? 0f : (flee ? 40f : 24f);
            float fl = moving ? Mathf.Sin(_gaitPhase) * strideAmp : 0f;
            float fr = moving ? Mathf.Sin(_gaitPhase + (flee ? 0.45f : Mathf.PI)) * strideAmp : 0f;
            float bl = moving ? Mathf.Sin(_gaitPhase + Mathf.PI) * strideAmp : 0f;
            float br = moving ? Mathf.Sin(_gaitPhase + (flee ? Mathf.PI + 0.45f : 0f)) * strideAmp : 0f;
            if (_legFL != null) _legFL.localRotation = Quaternion.Slerp(_legFL.localRotation, _legFLRestRot * Quaternion.Euler(fl, 0f, 0f), dt * 16f);
            if (_legFR != null) _legFR.localRotation = Quaternion.Slerp(_legFR.localRotation, _legFRRestRot * Quaternion.Euler(fr, 0f, 0f), dt * 16f);
            if (_legBL != null) _legBL.localRotation = Quaternion.Slerp(_legBL.localRotation, _legBLRestRot * Quaternion.Euler(bl, 0f, 0f), dt * 16f);
            if (_legBR != null) _legBR.localRotation = Quaternion.Slerp(_legBR.localRotation, _legBRRestRot * Quaternion.Euler(br, 0f, 0f), dt * 16f);
            float breath = Mathf.Sin(_idlePhase * 2.4f) * 0.012f;
            float bobY = moving ? Mathf.Abs(Mathf.Sin(_gaitPhase)) * (flee ? 0.095f : 0.038f) : breath;
            float bodyPitch = moving ? (flee ? Mathf.Cos(_gaitPhase) * 7.5f : Mathf.Sin(_gaitPhase * 2f) * 2.2f) : _grazeBlend * 8f;
            float bodyRoll = moving ? Mathf.Sin(_gaitPhase) * (flee ? 3.5f : 2.5f) : 0f;
            float recoil = _hitRecoilTimer > 0f ? Mathf.Sin((_hitRecoilTimer / 0.25f) * Mathf.PI) * -14f : 0f;
            if (_bodyPivot != null)
            {
                _bodyPivot.localPosition = _bodyRestPos + new Vector3(0f, bobY, 0f);
                _bodyPivot.localRotation = _bodyRestRot * Quaternion.Euler(bodyPitch + recoil, 0f, bodyRoll);
            }
            if (_kind != FaunaKind.Fish)
            {
                Vector3 gp = transform.position;
                float wantY = VoxelWorldManager.EvaluateTerrainHeight(gp.x, gp.z) + _bodyHipHeight;
                if (Mathf.Abs(gp.y - wantY) > 0.005f) { gp.y = wantY; transform.position = gp; }
            }
            float nibble = _grazeBlend > 0.5f ? Mathf.Sin(_idlePhase * 7.5f) * 6.5f : 0f;
            float walkNod = moving ? Mathf.Sin(_gaitPhase * 2f) * (flee ? 6f : 3.5f) : 0f;
            if (_neckPivot != null)
            {
                float neckPitch = _grazeBlend * 58f + walkNod * 0.6f + (flee ? 12f : 0f);
                _neckPivot.localRotation = _neckRestRot * Quaternion.Euler(neckPitch, _lookYawCurrent * 0.45f, 0f);
            }
            if (_headPivot != null)
            {
                float headPitch = (_neckPivot == null ? _grazeBlend * 38f : _grazeBlend * 22f) + nibble + walkNod;
                _headPivot.localRotation = _headRestRot * Quaternion.Euler(headPitch, _lookYawCurrent * (_neckPivot == null ? 0.85f : 0.55f), 0f);
            }
            if (_tailPivot != null)
            {
                float tailWag = Mathf.Sin(_idlePhase * (flee ? 14f : 4.2f)) * (flee ? 24f : 11f);
                float tailLift = flee ? -28f : 0f;
                _tailPivot.localRotation = _tailRestRot * Quaternion.Euler(tailLift, tailWag, 0f);
            }
        }
        private void AnimateRabbit(float dt, float speed)
        {
            bool flee = _state == WildlifeState.Flee;
            bool moving = _state == WildlifeState.Walk || flee;
            float targetGraze = _state == WildlifeState.Graze ? 1f : 0f;
            _grazeBlend = Mathf.MoveTowards(_grazeBlend, targetGraze, dt * 3.0f);
            float airPhase = moving && _hopProgress < 0.72f ? Mathf.Sin((_hopProgress / 0.72f) * Mathf.PI) : 0f;
            float pitch = moving ? (airPhase * -18f + (_hopProgress >= 0.72f ? 10f : 0f)) : _grazeBlend * 14f;
            float recoil = _hitRecoilTimer > 0f ? -16f : 0f;
            if (_bodyPivot != null)
            {
                float breath = Mathf.Sin(_idlePhase * 4.5f) * 0.008f;
                _bodyPivot.localPosition = _bodyRestPos + new Vector3(0f, moving ? 0f : breath, 0f);
                _bodyPivot.localRotation = _bodyRestRot * Quaternion.Euler(pitch + recoil, 0f, 0f);
            }
            float frontSwing = moving ? (airPhase * -36f) : 0f;
            float hindKick = moving ? (airPhase * 46f) : 0f;
            if (_legFL != null) _legFL.localRotation = _legFLRestRot * Quaternion.Euler(frontSwing, 0f, 0f);
            if (_legFR != null) _legFR.localRotation = _legFRRestRot * Quaternion.Euler(frontSwing, 0f, 0f);
            if (_legBL != null) _legBL.localRotation = _legBLRestRot * Quaternion.Euler(hindKick, 0f, 0f);
            if (_legBR != null) _legBR.localRotation = _legBRRestRot * Quaternion.Euler(hindKick, 0f, 0f);
            if (_headPivot != null)
            {
                float nib = _grazeBlend > 0.4f ? Mathf.Sin(_idlePhase * 9f) * 7f : 0f;
                _headPivot.localRotation = _headRestRot * Quaternion.Euler(_grazeBlend * 26f + nib, _lookYawCurrent, 0f);
            }
            float earBack = flee ? -38f : (moving ? -14f : Mathf.Sin(_idlePhase * 3.1f) * 6f);
            if (_earL != null) _earL.localRotation = _earLRestRot * Quaternion.Euler(earBack, 0f, Mathf.Sin(_idlePhase * 2.3f) * 4f);
            if (_earR != null) _earR.localRotation = _earRRestRot * Quaternion.Euler(earBack, 0f, -Mathf.Sin(_idlePhase * 2.7f) * 4f);
        }
        private void AnimateFish(float dt, float speed)
        {
            bool flee = _state == WildlifeState.Flee;
            float swimFreq = flee ? 16f : 8.5f;
            _gaitPhase += dt * swimFreq;
            float yawRate = Mathf.DeltaAngle(_prevYaw, transform.eulerAngles.y) / Mathf.Max(0.001f, dt);
            _prevYaw = transform.eulerAngles.y;
            float bank = Mathf.Clamp(-yawRate * 0.28f, -24f, 24f);
            if (_bodyPivot != null)
            {
                float headWiggle = Mathf.Sin(_gaitPhase) * (flee ? 6f : 3.2f);
                _bodyPivot.localRotation = _bodyRestRot * Quaternion.Euler(0f, headWiggle, bank);
            }
            if (_bodyRearPivot != null)
            {
                float rearWave = Mathf.Sin(_gaitPhase - 0.8f) * (flee ? 24f : 14f);
                _bodyRearPivot.localRotation = _rearRestRot * Quaternion.Euler(0f, rearWave, 0f);
            }
            if (_tailFinPivot != null)
            {
                float tailWave = Mathf.Sin(_gaitPhase - 1.65f) * (flee ? 34f : 22f);
                _tailFinPivot.localRotation = _tailFinRestRot * Quaternion.Euler(0f, tailWave, 0f);
            }
            float paddle = Mathf.Sin(_gaitPhase * 0.7f) * 18f;
            if (_pecFinL != null) _pecFinL.localRotation = _pecLRestRot * Quaternion.Euler(0f, paddle, 0f);
            if (_pecFinR != null) _pecFinR.localRotation = _pecRRestRot * Quaternion.Euler(0f, -paddle, 0f);
        }
        public bool TakeHit(float damage, Vector3 attackerDir)
        {
            if (_health <= 0f || _state == WildlifeState.Dying) return false;
            _health -= Mathf.Max(1f, damage);
            _hitRecoilTimer = 0.25f;
            Vector3 flee = new Vector3(attackerDir.x, 0f, attackerDir.z);
            if (flee.sqrMagnitude < 0.01f) flee = transform.forward;
            _moveDir = flee.normalized;
            _state = WildlifeState.Flee;
            _fleeTimer = 6.5f;
            _stateTimer = 1.6f;
            if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayChop(transform.position);
            if (_health <= 0f)
            {
                _state = WildlifeState.Dying;
                _deathTimer = 0f;
                _deathSide = Random.value < 0.5f ? -1f : 1f;
                var cols = GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++) cols[i].enabled = false;
                return true;
            }
            return false;
        }
        private void SpawnLoot()
        {
            Vector3 p = transform.position + Vector3.up * 0.4f;
            switch (_kind)
            {
                case FaunaKind.Boar:
                    WorldPickupItem.SpawnDrop(ItemType.RawMeat, 2, p, Random.insideUnitSphere * 0.6f + Vector3.up * 1.4f);
                    WorldPickupItem.SpawnDrop(ItemType.AnimalHide, 2, p + Vector3.right * 0.25f, Random.insideUnitSphere * 0.6f + Vector3.up * 1.3f);
                    break;
                case FaunaKind.Deer:
                    WorldPickupItem.SpawnDrop(ItemType.RawMeat, 3, p, Random.insideUnitSphere * 0.6f + Vector3.up * 1.4f);
                    WorldPickupItem.SpawnDrop(ItemType.AnimalHide, 2, p + Vector3.right * 0.25f, Random.insideUnitSphere * 0.6f + Vector3.up * 1.3f);
                    break;
                case FaunaKind.Rabbit:
                    WorldPickupItem.SpawnDrop(ItemType.RawMeat, 1, p, Vector3.up * 1.3f);
                    WorldPickupItem.SpawnDrop(ItemType.AnimalHide, 1, p + Vector3.right * 0.15f, Vector3.up * 1.2f);
                    break;
                case FaunaKind.Fish:
                    WorldPickupItem.SpawnDrop(ItemType.RawFish, 1, p + Vector3.up * 0.25f, Vector3.up * 1.5f);
                    break;
            }
        }
        public string GetPromptText(ItemType activeItem)
        {
            string weapon = activeItem == ItemType.BambooSpear ? "[ЛКМ] Охота копьём" : "[ЛКМ] Ударить";
            return $"{DisplayName} ({Mathf.CeilToInt(_health)}/{Mathf.CeilToInt(_maxHealth)}) — {weapon}";
        }
    }
}
