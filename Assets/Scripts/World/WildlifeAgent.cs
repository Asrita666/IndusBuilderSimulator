using System.Collections.Generic;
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
        Fish = 3,
        Wolf = 4
    }
    public enum WildlifeState
    {
        Idle = 0,
        Graze = 1,
        Walk = 2,
        Flee = 3,
        Dying = 4,
        Alert = 5,
        Attack = 6
    }
    public class WildlifeAgent : MonoBehaviour
    {
        private static readonly List<WildlifeAgent> ActiveAgents = new List<WildlifeAgent>();
        [SerializeField] private FaunaKind _kind = FaunaKind.Boar;
        [SerializeField] private float _maxHealth = 60f;
        private float _health;
        private WildlifeState _state = WildlifeState.Walk;
        private Vector3 _moveDir = Vector3.forward;
        private float _stateTimer;
        private float _fleeTimer;
        private float _alertTimer;
        private float _attackCooldown;
        private float _attackLungeTimer;
        private float _gaitPhase;
        private float _idlePhase;
        private float _hopProgress;
        private float _zigzagTimer;
        private float _zigzagSign = 1f;
        private float _hitRecoilTimer;
        private float _deathTimer;
        private float _deathSide = 1f;
        private float _prevYaw;
        private float _slopePitchCurrent;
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
        private Transform _shinFL;
        private Transform _shinFR;
        private Transform _shinBL;
        private Transform _shinBR;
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
        private Quaternion _shinFLRestRot = Quaternion.identity;
        private Quaternion _shinFRRestRot = Quaternion.identity;
        private Quaternion _shinBLRestRot = Quaternion.identity;
        private Quaternion _shinBRRestRot = Quaternion.identity;
        private Quaternion _tailRestRot = Quaternion.identity;
        private Quaternion _rearRestRot = Quaternion.identity;
        private Quaternion _tailFinRestRot = Quaternion.identity;
        private Quaternion _pecLRestRot = Quaternion.identity;
        private Quaternion _pecRRestRot = Quaternion.identity;
        private float _grazeBlend;
        private float _alertBlend;
        private float _lookYawTarget;
        private float _lookYawCurrent;
        private float _lookTimer;
        private float _senseTimer;
        private Transform _targetPlayer;
        private PlayerInventory _targetInv;
        public int NetId;
        public bool IsNetMirror;
        private Vector3 _netTargetPos;
        private float _netTargetYaw;
        private bool _netHasSnap;
        public FaunaKind Kind => _kind;
        public WildlifeState CurrentState => _state;
        public float Health => _health;
        public bool IsAlive => _health > 0f && _state != WildlifeState.Dying;
        public bool IsHostileKind => _kind == FaunaKind.Boar || _kind == FaunaKind.Wolf;
        public bool HasShinPivots => _shinFL != null && _shinFR != null && _shinBL != null && _shinBR != null;
        public string DisplayName => _kind switch
        {
            FaunaKind.Boar => "Кабан",
            FaunaKind.Deer => "Олень",
            FaunaKind.Rabbit => "Кролик",
            FaunaKind.Fish => "Речная рыба",
            FaunaKind.Wolf => "Таёжный волк",
            _ => "Зверь"
        };
        private void OnEnable()
        {
            if (!ActiveAgents.Contains(this)) ActiveAgents.Add(this);
        }
        private void OnDisable()
        {
            ActiveAgents.Remove(this);
        }
        public void Configure(FaunaKind kind, Vector3 spawnAnchor)
        {
            _kind = kind;
            _spawnAnchor = spawnAnchor;
            _maxHealth = kind switch
            {
                FaunaKind.Boar => 80f,
                FaunaKind.Deer => 65f,
                FaunaKind.Rabbit => 25f,
                FaunaKind.Fish => 18f,
                FaunaKind.Wolf => 85f,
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
                FaunaKind.Wolf => 0.70f,
                FaunaKind.Rabbit => 0.18f,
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
                FaunaKind.Boar => new Vector3(0.75f, 0.90f, 1.42f),
                FaunaKind.Deer => new Vector3(0.68f, 1.75f, 1.56f),
                FaunaKind.Wolf => new Vector3(0.60f, 1.08f, 1.46f),
                FaunaKind.Rabbit => new Vector3(0.42f, 0.48f, 0.54f),
                _ => new Vector3(0.32f, 0.30f, 0.74f)
            };
            bc.center = kind == FaunaKind.Fish ? Vector3.zero : new Vector3(0f, bc.size.y * 0.5f - _bodyHipHeight, 0f);
        }
        public void ForceStateForTest(WildlifeState st, Vector3 dir)
        {
            _state = st;
            _stateTimer = 8f;
            if (st == WildlifeState.Flee) _fleeTimer = 8f;
            if (st == WildlifeState.Alert) _alertTimer = 4f;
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
                    case "ShinFL": _shinFL = t; _shinFLRestRot = t.localRotation; break;
                    case "ShinFR": _shinFR = t; _shinFRRestRot = t.localRotation; break;
                    case "ShinBL": _shinBL = t; _shinBLRestRot = t.localRotation; break;
                    case "ShinBR": _shinBR = t; _shinBRRestRot = t.localRotation; break;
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
                var kids = new List<Transform>();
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
                if (_deathTimer >= 0.50f)
                {
                    SpawnLoot();
                    Destroy(gameObject);
                }
                return;
            }
            if (_hitRecoilTimer > 0f) _hitRecoilTimer = Mathf.Max(0f, _hitRecoilTimer - dt);
            if (IsNetMirror)
            {
                if (_netHasSnap)
                {
                    Vector3 prevPos = transform.position;
                    transform.position = Vector3.Lerp(transform.position, _netTargetPos, dt * 10f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, _netTargetYaw, 0f), dt * 10f);
                    float spd = (transform.position - prevPos).magnitude / Mathf.Max(0.001f, dt);
                    if (_kind == FaunaKind.Fish) AnimateFish(dt, spd);
                    else if (_kind == FaunaKind.Rabbit) AnimateRabbit(dt, spd);
                    else AnimateQuadruped(dt, spd);
                }
                return;
            }
            if (_attackCooldown > 0f) _attackCooldown = Mathf.Max(0f, _attackCooldown - dt);
            if (_attackLungeTimer > 0f) _attackLungeTimer = Mathf.Max(0f, _attackLungeTimer - dt);
            _idlePhase += dt;
            UpdatePlayerSense(dt);
            UpdateStateMachine(dt);
            float moveSpeed = MoveAgent(dt);
            if (_kind == FaunaKind.Fish) AnimateFish(dt, moveSpeed);
            else if (_kind == FaunaKind.Rabbit) AnimateRabbit(dt, moveSpeed);
            else AnimateQuadruped(dt, moveSpeed);
        }
        private void ResolvePlayerTarget()
        {
            if (_targetPlayer != null && _targetPlayer.gameObject.activeInHierarchy) return;
            var dpc = Object.FindAnyObjectByType<DesktopPlayerController>();
            if (dpc != null && dpc.gameObject.activeInHierarchy)
            {
                _targetPlayer = dpc.transform;
                _targetInv = dpc.GetComponentInParent<PlayerInventory>();
            }
        }
        private void UpdatePlayerSense(float dt)
        {
            _senseTimer -= dt;
            if (_senseTimer > 0f) return;
            _senseTimer = 0.25f;
            ResolvePlayerTarget();
            if (_targetPlayer == null) return;
            Vector3 toPlayer = _targetPlayer.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            if (dist < 0.01f) return;
            var dpc = _targetPlayer.GetComponent<DesktopPlayerController>();
            float noiseMult = 1.0f;
            if (dpc != null)
            {
                if (dpc.IsCrouching) noiseMult = 0.52f;
                else if (dpc.HorizontalSpeed > 5.2f) noiseMult = 1.55f;
            }
            if (_kind == FaunaKind.Wolf)
            {
                float aggroR = 13.5f * noiseMult;
                if (_state != WildlifeState.Flee && _health / _maxHealth > 0.25f)
                {
                    if (dist <= aggroR)
                    {
                        _moveDir = toPlayer.normalized;
                        if (_state != WildlifeState.Attack && _state != WildlifeState.Alert)
                        {
                            _state = WildlifeState.Alert;
                            _alertTimer = 0.85f;
                            _stateTimer = 2.0f;
                        }
                        else if (_state == WildlifeState.Alert && dist <= 7.5f)
                        {
                            _state = WildlifeState.Attack;
                            _stateTimer = 6.0f;
                        }
                    }
                    else if (_state == WildlifeState.Attack && dist > 20f)
                    {
                        _state = WildlifeState.Walk;
                        _stateTimer = 3.0f;
                    }
                }
                return;
            }
            if (_kind == FaunaKind.Boar)
            {
                float warnR = 8.2f * noiseMult;
                float chargeR = 4.6f * noiseMult;
                if (_state != WildlifeState.Flee && _health / _maxHealth > 0.30f)
                {
                    if (dist <= chargeR)
                    {
                        _moveDir = toPlayer.normalized;
                        _state = WildlifeState.Attack;
                        _stateTimer = 4.5f;
                    }
                    else if (dist <= warnR && _state != WildlifeState.Attack && _state != WildlifeState.Alert)
                    {
                        _moveDir = toPlayer.normalized;
                        _state = WildlifeState.Alert;
                        _alertTimer = 1.3f;
                        _stateTimer = 1.6f;
                    }
                    else if (_state == WildlifeState.Attack && dist > 14f)
                    {
                        _state = WildlifeState.Walk;
                        _stateTimer = 2.5f;
                    }
                }
                return;
            }
            if (_state == WildlifeState.Flee) return;
            float scareR = (_kind == FaunaKind.Fish ? 3.4f : (_kind == FaunaKind.Deer ? 9.5f : 6.4f)) * noiseMult;
            if (dist < scareR)
            {
                Vector3 away = -toPlayer.normalized;
                TriggerFlee(away, Random.Range(4.5f, 7.0f));
                if (_kind == FaunaKind.Deer) AlertHerd(away, 14f);
            }
        }
        private void AlertHerd(Vector3 fleeDir, float radius)
        {
            float sq = radius * radius;
            for (int i = 0; i < ActiveAgents.Count; i++)
            {
                var other = ActiveAgents[i];
                if (other == null || other == this || other._kind != FaunaKind.Deer || !other.IsAlive) continue;
                if (other._state == WildlifeState.Flee) continue;
                if ((other.transform.position - transform.position).sqrMagnitude <= sq)
                {
                    other.TriggerFlee(Quaternion.Euler(0f, Random.Range(-18f, 18f), 0f) * fleeDir, Random.Range(4.5f, 6.8f));
                }
            }
        }
        private void TriggerFlee(Vector3 dir, float duration)
        {
            if (dir.sqrMagnitude > 0.001f)
            {
                dir.y = 0f;
                _moveDir = dir.normalized;
            }
            _state = WildlifeState.Flee;
            _fleeTimer = duration;
            _stateTimer = 1.2f;
        }
        private void UpdateStateMachine(float dt)
        {
            if (_state == WildlifeState.Alert)
            {
                _alertTimer -= dt;
                ResolvePlayerTarget();
                if (_targetPlayer != null)
                {
                    Vector3 toP = _targetPlayer.position - transform.position;
                    toP.y = 0f;
                    if (toP.sqrMagnitude > 0.01f) _moveDir = toP.normalized;
                    if (toP.magnitude > (_kind == FaunaKind.Wolf ? 17f : 11f))
                    {
                        _state = WildlifeState.Walk;
                        _stateTimer = 3.0f;
                        return;
                    }
                }
                if (_alertTimer <= 0f)
                {
                    _state = IsHostileKind ? WildlifeState.Attack : WildlifeState.Flee;
                    _stateTimer = 5.0f;
                }
                return;
            }
            if (_state == WildlifeState.Attack)
            {
                ResolvePlayerTarget();
                if (_targetPlayer == null)
                {
                    _state = WildlifeState.Walk;
                    _stateTimer = 3.0f;
                    return;
                }
                Vector3 toP = _targetPlayer.position - transform.position;
                toP.y = 0f;
                float dist = toP.magnitude;
                if (dist > 0.01f) _moveDir = toP.normalized;
                float atkRange = _kind == FaunaKind.Wolf ? 1.85f : 1.95f;
                if (dist <= atkRange && _attackCooldown <= 0f)
                {
                    _attackCooldown = _kind == FaunaKind.Wolf ? 1.25f : 1.60f;
                    _attackLungeTimer = 0.30f;
                    float dmg = _kind == FaunaKind.Wolf ? 18f : 14f;
                    if (_targetInv != null)
                    {
                        _targetInv.TakeDamage(dmg, $"Атака: {DisplayName} (-{Mathf.RoundToInt(dmg)} HP)", DamageSource.Enemy, transform.position);
                    }
                }
                return;
            }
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
            if (_kind == FaunaKind.Rabbit && _state == WildlifeState.Flee)
            {
                _zigzagTimer -= dt;
                if (_zigzagTimer <= 0f)
                {
                    _zigzagTimer = Random.Range(0.45f, 0.85f);
                    _zigzagSign = -_zigzagSign;
                    _moveDir = Quaternion.Euler(0f, _zigzagSign * Random.Range(26f, 42f), 0f) * _moveDir;
                    _moveDir.y = 0f;
                    if (_moveDir.sqrMagnitude > 0.001f) _moveDir.Normalize();
                }
            }
            if (_stateTimer <= 0f)
            {
                if (_state == WildlifeState.Flee)
                {
                    _stateTimer = 1.2f;
                    float jitter = Random.Range(-32f, 32f);
                    _moveDir = Quaternion.Euler(0f, jitter, 0f) * _moveDir;
                    _moveDir.y = 0f;
                    if (_moveDir.sqrMagnitude > 0.001f) _moveDir.Normalize();
                    return;
                }
                if (_kind == FaunaKind.Fish)
                {
                    _state = WildlifeState.Walk;
                    _stateTimer = Random.Range(2.0f, 4.5f);
                    ApplyFishSchooling();
                    return;
                }
                float r = Random.value;
                if (_state == WildlifeState.Walk)
                {
                    _state = r < (_kind == FaunaKind.Wolf ? 0.30f : 0.55f) ? WildlifeState.Graze : WildlifeState.Idle;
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
        private void ApplyFishSchooling()
        {
            Vector3 avgDir = Vector3.zero;
            Vector3 avgPos = Vector3.zero;
            int cnt = 0;
            for (int i = 0; i < ActiveAgents.Count; i++)
            {
                var other = ActiveAgents[i];
                if (other == null || other == this || other._kind != FaunaKind.Fish) continue;
                float d = Vector3.Distance(transform.position, other.transform.position);
                if (d < 8.0f)
                {
                    avgDir += other._moveDir;
                    avgPos += other.transform.position;
                    cnt++;
                }
            }
            if (cnt > 0)
            {
                Vector3 coh = (avgPos / cnt - transform.position);
                coh.y = 0f;
                Vector3 blend = _moveDir * 0.55f + avgDir.normalized * 0.30f + (coh.sqrMagnitude > 0.01f ? coh.normalized * 0.35f : Vector3.zero);
                blend.y = 0f;
                if (blend.sqrMagnitude > 0.01f)
                {
                    _moveDir = blend.normalized;
                    return;
                }
            }
            PickNewDirection();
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
        private void SteerAroundObstacles(float dt)
        {
            if (_kind == FaunaKind.Fish) return;
            Vector3 origin = transform.position + Vector3.up * 0.35f;
            if (Physics.Raycast(origin, _moveDir, out RaycastHit hit, 1.9f))
            {
                if (hit.collider.GetComponentInParent<DesktopPlayerController>() == null && hit.collider.GetComponentInParent<WildlifeAgent>() == null)
                {
                    Vector3 left = Quaternion.Euler(0f, -55f, 0f) * _moveDir;
                    Vector3 right = Quaternion.Euler(0f, 55f, 0f) * _moveDir;
                    bool lBlocked = Physics.Raycast(origin, left, 1.9f);
                    float turn = lBlocked ? 65f : -65f;
                    _moveDir = Quaternion.Euler(0f, turn * Mathf.Clamp01(dt * 8f), 0f) * _moveDir;
                    _moveDir.y = 0f;
                    if (_moveDir.sqrMagnitude > 0.001f) _moveDir.Normalize();
                }
            }
        }
        private float MoveAgent(float dt)
        {
            bool moving = _state == WildlifeState.Walk || _state == WildlifeState.Flee || _state == WildlifeState.Attack;
            float baseSpeed = _kind switch
            {
                FaunaKind.Boar => 1.85f,
                FaunaKind.Deer => 2.30f,
                FaunaKind.Wolf => 2.45f,
                FaunaKind.Rabbit => 2.15f,
                _ => 1.38f
            };
            float speedMult = _state == WildlifeState.Attack ? 2.15f : (_state == WildlifeState.Flee ? 2.30f : 1.0f);
            float speed = !moving ? 0f : baseSpeed * speedMult;
            if (_kind == FaunaKind.Rabbit && moving)
            {
                float hopRate = _state == WildlifeState.Flee ? 3.2f : 2.1f;
                _hopProgress = Mathf.Repeat(_hopProgress + dt * hopRate, 1f);
                float burst = _hopProgress < 0.72f ? Mathf.Sin((_hopProgress / 0.72f) * Mathf.PI) * 1.45f : 0.12f;
                speed *= burst;
            }
            if (speed > 0.01f)
            {
                SteerAroundObstacles(dt);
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
                float turnRate = (_state == WildlifeState.Flee || _state == WildlifeState.Attack) ? 10.5f : 5.5f;
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * turnRate);
            }
            else if (_state == WildlifeState.Alert && _moveDir.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(_moveDir, Vector3.up), dt * 6.5f);
            }
            return speed;
        }
        private void AnimateQuadruped(float dt, float speed)
        {
            bool rush = _state == WildlifeState.Flee || _state == WildlifeState.Attack;
            bool alert = _state == WildlifeState.Alert;
            bool moving = speed > 0.15f;
            float targetGraze = _state == WildlifeState.Graze ? 1f : 0f;
            _grazeBlend = Mathf.MoveTowards(_grazeBlend, targetGraze, dt * 2.4f);
            _alertBlend = Mathf.MoveTowards(_alertBlend, alert ? 1f : 0f, dt * 4.0f);
            float cycleRate = rush ? 13.5f : 6.4f;
            if (moving) _gaitPhase += dt * cycleRate;
            float strideAmp = !moving ? 0f : (rush ? 42f : 25f);
            float pFL = _gaitPhase;
            float pFR = _gaitPhase + (rush ? 0.45f : Mathf.PI);
            float pBL = _gaitPhase + Mathf.PI;
            float pBR = _gaitPhase + (rush ? Mathf.PI + 0.45f : 0f);
            float fl = moving ? Mathf.Sin(pFL) * strideAmp : 0f;
            float fr = moving ? Mathf.Sin(pFR) * strideAmp : 0f;
            float bl = moving ? Mathf.Sin(pBL) * strideAmp : 0f;
            float br = moving ? Mathf.Sin(pBR) * strideAmp : 0f;
            float kneeAmp = !moving ? 0f : (rush ? 44f : 26f);
            float sFL = moving ? Mathf.Max(0f, -Mathf.Cos(pFL)) * kneeAmp : 0f;
            float sFR = moving ? Mathf.Max(0f, -Mathf.Cos(pFR)) * kneeAmp : 0f;
            float sBL = moving ? -Mathf.Max(0f, -Mathf.Cos(pBL)) * kneeAmp * 0.85f : 0f;
            float sBR = moving ? -Mathf.Max(0f, -Mathf.Cos(pBR)) * kneeAmp * 0.85f : 0f;
            if (_legFL != null) _legFL.localRotation = Quaternion.Slerp(_legFL.localRotation, _legFLRestRot * Quaternion.Euler(fl, 0f, 0f), dt * 16f);
            if (_legFR != null) _legFR.localRotation = Quaternion.Slerp(_legFR.localRotation, _legFRRestRot * Quaternion.Euler(fr, 0f, 0f), dt * 16f);
            if (_legBL != null) _legBL.localRotation = Quaternion.Slerp(_legBL.localRotation, _legBLRestRot * Quaternion.Euler(bl, 0f, 0f), dt * 16f);
            if (_legBR != null) _legBR.localRotation = Quaternion.Slerp(_legBR.localRotation, _legBRRestRot * Quaternion.Euler(br, 0f, 0f), dt * 16f);
            if (_shinFL != null) _shinFL.localRotation = Quaternion.Slerp(_shinFL.localRotation, _shinFLRestRot * Quaternion.Euler(sFL, 0f, 0f), dt * 18f);
            if (_shinFR != null) _shinFR.localRotation = Quaternion.Slerp(_shinFR.localRotation, _shinFRRestRot * Quaternion.Euler(sFR, 0f, 0f), dt * 18f);
            if (_shinBL != null) _shinBL.localRotation = Quaternion.Slerp(_shinBL.localRotation, _shinBLRestRot * Quaternion.Euler(sBL, 0f, 0f), dt * 18f);
            if (_shinBR != null) _shinBR.localRotation = Quaternion.Slerp(_shinBR.localRotation, _shinBRRestRot * Quaternion.Euler(sBR, 0f, 0f), dt * 18f);
            float fY = VoxelWorldManager.EvaluateTerrainHeight(transform.position.x + transform.forward.x * 0.65f, transform.position.z + transform.forward.z * 0.65f);
            float bY = VoxelWorldManager.EvaluateTerrainHeight(transform.position.x - transform.forward.x * 0.65f, transform.position.z - transform.forward.z * 0.65f);
            float targetSlope = Mathf.Clamp(-Mathf.Atan2(fY - bY, 1.3f) * Mathf.Rad2Deg, -18f, 18f);
            _slopePitchCurrent = Mathf.Lerp(_slopePitchCurrent, targetSlope, dt * 8f);
            float breath = Mathf.Sin(_idlePhase * 2.4f) * 0.012f;
            float bobY = moving ? Mathf.Abs(Mathf.Sin(_gaitPhase)) * (rush ? 0.095f : 0.038f) : breath;
            float bodyPitch = _slopePitchCurrent + (moving ? (rush ? Mathf.Cos(_gaitPhase) * 7.5f : Mathf.Sin(_gaitPhase * 2f) * 2.2f) : _grazeBlend * 8f);
            if (_attackLungeTimer > 0f) bodyPitch += Mathf.Sin((_attackLungeTimer / 0.30f) * Mathf.PI) * 14f;
            float bodyRoll = moving ? Mathf.Sin(_gaitPhase) * (rush ? 3.5f : 2.5f) : 0f;
            float recoil = _hitRecoilTimer > 0f ? Mathf.Sin((_hitRecoilTimer / 0.25f) * Mathf.PI) * -14f : 0f;
            if (_bodyPivot != null)
            {
                _bodyPivot.localPosition = _bodyRestPos + new Vector3(0f, bobY - _alertBlend * 0.05f, 0f);
                _bodyPivot.localRotation = _bodyRestRot * Quaternion.Euler(bodyPitch + recoil, 0f, bodyRoll);
            }
            if (_kind != FaunaKind.Fish)
            {
                Vector3 gp = transform.position;
                float wantY = VoxelWorldManager.EvaluateTerrainHeight(gp.x, gp.z) + _bodyHipHeight;
                if (Mathf.Abs(gp.y - wantY) > 0.005f) { gp.y = wantY; transform.position = gp; }
            }
            float nibble = _grazeBlend > 0.5f ? Mathf.Sin(_idlePhase * 7.5f) * 6.5f : 0f;
            float walkNod = moving ? Mathf.Sin(_gaitPhase * 2f) * (rush ? 6f : 3.5f) : 0f;
            if (_neckPivot != null)
            {
                float neckPitch = _grazeBlend * 56f + walkNod * 0.6f + (rush ? 12f : 0f) + _alertBlend * 20f;
                _neckPivot.localRotation = _neckRestRot * Quaternion.Euler(neckPitch, _lookYawCurrent * 0.45f, 0f);
            }
            if (_headPivot != null)
            {
                float headPitch = (_neckPivot == null ? _grazeBlend * 36f : _grazeBlend * 22f) + nibble + walkNod - _alertBlend * 10f;
                _headPivot.localRotation = _headRestRot * Quaternion.Euler(headPitch, _lookYawCurrent * (_neckPivot == null ? 0.85f : 0.55f), 0f);
            }
            if (_earL != null) _earL.localRotation = _earLRestRot * Quaternion.Euler(_alertBlend * 18f, 0f, 0f);
            if (_earR != null) _earR.localRotation = _earRRestRot * Quaternion.Euler(_alertBlend * 18f, 0f, 0f);
            if (_tailPivot != null)
            {
                float tailWag = Mathf.Sin(_idlePhase * (rush ? 14f : 4.2f)) * (rush ? 24f : 11f);
                float tailLift = rush ? -28f : (_alertBlend * -18f);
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
            if (_shinBL != null) _shinBL.localRotation = _shinBLRestRot * Quaternion.Euler(moving ? -airPhase * 32f : 0f, 0f, 0f);
            if (_shinBR != null) _shinBR.localRotation = _shinBRRestRot * Quaternion.Euler(moving ? -airPhase * 32f : 0f, 0f, 0f);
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
        public void ApplyNetSnapshot(Vector3 pos, float yaw, float hp, WildlifeState state)
        {
            IsNetMirror = true;
            _netTargetPos = pos;
            _netTargetYaw = yaw;
            _health = hp;
            _state = state;
            if (!_netHasSnap)
            {
                _netHasSnap = true;
                transform.position = pos;
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }
        public void PlayClientHitRecoil()
        {
            _hitRecoilTimer = 0.25f;
            if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayChop(transform.position);
        }
        public bool TakeHit(float damage, Vector3 attackerDir)
        {
            if (_health <= 0f || _state == WildlifeState.Dying) return false;
            _health -= Mathf.Max(1f, damage);
            _hitRecoilTimer = 0.25f;
            Vector3 flee = new Vector3(attackerDir.x, 0f, attackerDir.z);
            if (flee.sqrMagnitude < 0.01f) flee = transform.forward;
            flee.Normalize();
            if (IsHostileKind && _health > 0f)
            {
                float hpRatio = _health / _maxHealth;
                float fleeThreshold = _kind == FaunaKind.Wolf ? 0.25f : 0.30f;
                if (hpRatio <= fleeThreshold)
                {
                    TriggerFlee(flee, 7.0f);
                }
                else
                {
                    _moveDir = -flee;
                    _state = WildlifeState.Attack;
                    _stateTimer = 7.0f;
                }
            }
            else
            {
                TriggerFlee(flee, 6.5f);
                if (_kind == FaunaKind.Deer) AlertHerd(flee, 14f);
            }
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
            if (IsNetMirror || IndusBuilder.Networking.CoopNetworkManager.ApplyingRemote) return;
            Vector3 p = transform.position + Vector3.up * 0.4f;
            switch (_kind)
            {
                case FaunaKind.Boar:
                    WorldPickupItem.SpawnDrop(ItemType.RawMeat, 2, p, Random.insideUnitSphere * 0.6f + Vector3.up * 1.4f);
                    WorldPickupItem.SpawnDrop(ItemType.AnimalHide, 2, p + Vector3.right * 0.25f, Random.insideUnitSphere * 0.6f + Vector3.up * 1.3f);
                    break;
                case FaunaKind.Wolf:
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
            string weapon = ItemRegistry.IsSpearItem(activeItem) ? "[ЛКМ] Охота копьём" : "[ЛКМ] Ударить";
            return $"{DisplayName} ({Mathf.CeilToInt(_health)}/{Mathf.CeilToInt(_maxHealth)}) — {weapon}";
        }
    }
}
