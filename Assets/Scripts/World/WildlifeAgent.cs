using UnityEngine;
using IndusBuilder.Audio;
using IndusBuilder.Inventory;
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
    public class WildlifeAgent : MonoBehaviour
    {
        [SerializeField] private FaunaKind _kind = FaunaKind.Boar;
        [SerializeField] private float _maxHealth = 60f;
        private float _health;
        private Vector3 _moveDir = Vector3.forward;
        private float _stateTimer;
        private float _fleeTimer;
        private float _bobPhase;
        private Vector3 _spawnAnchor;
        public FaunaKind Kind => _kind;
        public float Health => _health;
        public bool IsAlive => _health > 0f;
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
            _stateTimer = Random.Range(1.5f, 4.5f);
            float a = Random.Range(0f, Mathf.PI * 2f);
            _moveDir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            var existingCols = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < existingCols.Length; i++) Destroy(existingCols[i]);
            var bc = gameObject.AddComponent<BoxCollider>();
            bc.size = kind switch
            {
                FaunaKind.Boar => new Vector3(0.75f, 0.90f, 1.35f),
                FaunaKind.Deer => new Vector3(0.68f, 1.65f, 1.50f),
                FaunaKind.Rabbit => new Vector3(0.42f, 0.45f, 0.52f),
                _ => new Vector3(0.32f, 0.30f, 0.72f)
            };
            bc.center = new Vector3(0f, bc.size.y * 0.5f, 0f);
        }
        private void Update()
        {
            if (!Application.isPlaying || _health <= 0f) return;
            float dt = Time.deltaTime;
            _stateTimer -= dt;
            if (_fleeTimer > 0f) _fleeTimer -= dt;
            if (_stateTimer <= 0f)
            {
                _stateTimer = _fleeTimer > 0f ? 1.4f : Random.Range(2.0f, 5.2f);
                Vector3 toHome = _spawnAnchor - transform.position;
                toHome.y = 0f;
                if (toHome.sqrMagnitude > 28f * 28f)
                {
                    _moveDir = toHome.normalized;
                }
                else
                {
                    float a = Random.Range(0f, Mathf.PI * 2f);
                    _moveDir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                }
            }
            float baseSpeed = _kind switch
            {
                FaunaKind.Boar => 1.9f,
                FaunaKind.Deer => 2.4f,
                FaunaKind.Rabbit => 1.8f,
                _ => 1.3f
            };
            float speed = _fleeTimer > 0f ? baseSpeed * 2.15f : baseSpeed;
            Vector3 next = transform.position + _moveDir * (speed * dt);
            if (_kind == FaunaKind.Fish)
            {
                float bedY = VoxelWorldManager.EvaluateTerrainHeight(next.x, next.z);
                if (bedY > VoxelWorldManager.WaterLevelY - 0.28f)
                {
                    _moveDir = -_moveDir;
                    _stateTimer = 1.2f;
                    return;
                }
                next.y = Mathf.Clamp(VoxelWorldManager.WaterLevelY - 0.26f, bedY + 0.14f, VoxelWorldManager.WaterLevelY - 0.18f);
                _bobPhase += dt * 7.5f;
                transform.position = next;
                transform.rotation = Quaternion.LookRotation(_moveDir, Vector3.up) * Quaternion.Euler(0f, Mathf.Sin(_bobPhase) * 8f, 0f);
                return;
            }
            float groundY = VoxelWorldManager.EvaluateTerrainHeight(next.x, next.z);
            if (groundY < VoxelWorldManager.WaterLevelY + 0.18f)
            {
                _moveDir = -_moveDir;
                _stateTimer = 1.0f;
                return;
            }
            _bobPhase += dt * (speed * 4.5f);
            next.y = groundY + (_kind == FaunaKind.Rabbit ? Mathf.Abs(Mathf.Sin(_bobPhase)) * 0.14f : 0f);
            transform.position = next;
            Quaternion targetRot = Quaternion.LookRotation(_moveDir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * 6f);
        }
        public bool TakeHit(float damage, Vector3 attackerDir)
        {
            if (_health <= 0f) return false;
            _health -= Mathf.Max(1f, damage);
            Vector3 flee = new Vector3(attackerDir.x, 0f, attackerDir.z);
            if (flee.sqrMagnitude < 0.01f) flee = transform.forward;
            _moveDir = flee.normalized;
            _fleeTimer = 6.0f;
            _stateTimer = 2.0f;
            if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayChop(transform.position);
            if (_health <= 0f)
            {
                SpawnLoot();
                Destroy(gameObject);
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
