using UnityEngine;
using IndusBuilder.Audio;
using IndusBuilder.Inventory;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.World
{
    public enum ResourceNodeKind
    {
        Bush = 0,
        Fern = 1,
        Boulder = 2,
        StoneOre = 3,
        IronOre = 4,
        SulfurOre = 5
    }
    public class HarvestableResourceNode : MonoBehaviour
    {
        [SerializeField] private ResourceNodeKind _kind = ResourceNodeKind.Bush;
        [SerializeField] private float _maxHealth = 40f;
        private float _currentHealth;
        private Vector3 _baseScale;
        private ParticleSystem _fx;
        private static Material _stoneChipMat;
        private static Material _ironChipMat;
        private static Material _sulfurChipMat;
        private static Material _leafChipMat;
        private static Mesh _chipMesh;
        public ResourceNodeKind Kind => _kind;
        public float CurrentHealth => _currentHealth;
        public float MaxHealth => _maxHealth;
        public bool IsOreNode => _kind == ResourceNodeKind.StoneOre || _kind == ResourceNodeKind.IronOre || _kind == ResourceNodeKind.SulfurOre;
        public bool IsRockOrOre => _kind == ResourceNodeKind.Boulder || IsOreNode;
        public System.Action OnConsumed;
        public string DisplayName => _kind switch
        {
            ResourceNodeKind.Boulder => "Каменный валун",
            ResourceNodeKind.StoneOre => "Каменная жила",
            ResourceNodeKind.IronOre => "Железная жила",
            ResourceNodeKind.SulfurOre => "Серная жила",
            ResourceNodeKind.Fern => "Папоротник",
            _ => "Куст джунглей"
        };
        public void Configure(ResourceNodeKind kind, float maxHealth = 40f)
        {
            _kind = kind;
            _maxHealth = Mathf.Max(10f, maxHealth);
            _currentHealth = _maxHealth;
            _baseScale = transform.localScale;
        }
        private void Awake()
        {
            _currentHealth = _maxHealth;
            _baseScale = transform.localScale;
        }
        private static void EnsureMaterials()
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (_stoneChipMat == null)
            {
                _stoneChipMat = new Material(sh);
                _stoneChipMat.color = new Color(0.45f, 0.46f, 0.45f, 1f);
                _stoneChipMat.SetFloat("_Smoothness", 0.12f);
            }
            if (_ironChipMat == null)
            {
                _ironChipMat = new Material(sh);
                _ironChipMat.color = new Color(0.56f, 0.34f, 0.22f, 1f);
                _ironChipMat.SetFloat("_Smoothness", 0.22f);
            }
            if (_sulfurChipMat == null)
            {
                _sulfurChipMat = new Material(sh);
                _sulfurChipMat.color = new Color(0.76f, 0.68f, 0.22f, 1f);
                _sulfurChipMat.SetFloat("_Smoothness", 0.18f);
            }
            if (_leafChipMat == null)
            {
                _leafChipMat = new Material(sh);
                _leafChipMat.color = new Color(0.24f, 0.36f, 0.14f, 1f);
                _leafChipMat.SetFloat("_Smoothness", 0.15f);
            }
        }
        private static Mesh GetChipMesh()
        {
            if (_chipMesh != null) return _chipMesh;
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _chipMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);
            return _chipMesh;
        }
        private Material GetChipMaterial()
        {
            return _kind switch
            {
                ResourceNodeKind.IronOre => _ironChipMat,
                ResourceNodeKind.SulfurOre => _sulfurChipMat,
                ResourceNodeKind.Boulder => _stoneChipMat,
                ResourceNodeKind.StoneOre => _stoneChipMat,
                _ => _leafChipMat
            };
        }
        private void SpawnChips(Vector3 hitPoint, Vector3 hitDir)
        {
            EnsureMaterials();
            if (_fx == null)
            {
                var pgo = new GameObject("NodeChipFX");
                pgo.transform.SetParent(transform, true);
                _fx = pgo.AddComponent<ParticleSystem>();
                var main = _fx.main;
                main.playOnAwake = false;
                main.loop = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.70f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.6f, 3.6f);
                main.startSize3D = true;
                main.startSizeX = new ParticleSystem.MinMaxCurve(0.035f, 0.07f);
                main.startSizeY = new ParticleSystem.MinMaxCurve(0.025f, 0.05f);
                main.startSizeZ = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
                main.startRotation3D = true;
                main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.gravityModifier = 1.45f;
                var rotLife = _fx.rotationOverLifetime;
                rotLife.enabled = true;
                rotLife.separateAxes = true;
                rotLife.x = new ParticleSystem.MinMaxCurve(-6f, 6f);
                rotLife.y = new ParticleSystem.MinMaxCurve(-6f, 6f);
                rotLife.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
                var em = _fx.emission;
                em.enabled = false;
                var shape = _fx.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.16f;
                var pr = pgo.GetComponent<ParticleSystemRenderer>();
                pr.renderMode = ParticleSystemRenderMode.Mesh;
                pr.mesh = GetChipMesh();
                pr.sharedMaterial = GetChipMaterial();
                pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            _fx.transform.position = hitPoint;
            _fx.Emit(IsRockOrOre ? 18 : 14);
        }
        public void ForceCollapse()
        {
            if (IndusBuilder.Networking.CoopNetworkManager.ApplyingRemote)
            {
                OnConsumed?.Invoke();
                OnConsumed = null;
                Destroy(gameObject);
                return;
            }
            Vector3 basePos = transform.position + Vector3.up * 0.25f;
            if (_kind == ResourceNodeKind.IronOre)
            {
                WorldPickupItem.SpawnDrop(ItemType.IronOre, 1, basePos, Vector3.up * 1.1f + Random.insideUnitSphere * 0.5f);
            }
            else if (_kind == ResourceNodeKind.SulfurOre)
            {
                WorldPickupItem.SpawnDrop(ItemType.SulfurOre, 1, basePos, Vector3.up * 1.1f + Random.insideUnitSphere * 0.5f);
            }
            else if (_kind == ResourceNodeKind.Boulder || _kind == ResourceNodeKind.StoneOre)
            {
                WorldPickupItem.SpawnDrop(ItemType.Stone, 1, basePos, Vector3.up * 1.1f + Random.insideUnitSphere * 0.5f);
            }
            else
            {
                WorldPickupItem.SpawnDrop(ItemType.PlantFiber, 1, basePos, Vector3.up * 1.0f + Random.insideUnitSphere * 0.5f);
                WorldPickupItem.SpawnDrop(ItemType.Stick, 1, basePos, Vector3.up * 1.1f + Random.insideUnitSphere * 0.5f);
            }
            OnConsumed?.Invoke();
            OnConsumed = null;
            Destroy(gameObject);
        }
        public bool TryHarvest(ItemType tool, Vector3 hitPoint, Vector3 hitDir, out string failReason)
        {
            failReason = string.Empty;
            if (IsOreNode && !ItemRegistry.IsPickaxeItem(tool))
            {
                failReason = "Для добычи руды нужна кирка [Q]";
                return false;
            }
            if (_kind == ResourceNodeKind.Boulder && !ItemRegistry.IsRockTool(tool))
            {
                failReason = "Нужна кирка или топор для колки камня [Q]";
                return false;
            }
            bool isIronPick = tool == ItemType.IronPickaxe;
            bool isStonePick = tool == ItemType.StonePickaxe;
            bool isPick = isIronPick || isStonePick;
            float dmg;
            if (IsRockOrOre)
            {
                dmg = isIronPick ? 78f : (isStonePick ? 48f : (tool == ItemType.IronAxe ? 44f : (tool == ItemType.FlintAxe ? 32f : 22f)));
            }
            else
            {
                dmg = ItemRegistry.IsAxeItem(tool) ? 34f : 24f;
            }
            _currentHealth -= dmg;
            SpawnChips(hitPoint, hitDir);
            if (IsRockOrOre)
            {
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayChop(hitPoint);
                EmitHitYield(hitPoint, isIronPick, isPick);
            }
            else
            {
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayDig(hitPoint);
            }
            float ratio = Mathf.Clamp01(_currentHealth / Mathf.Max(1f, _maxHealth));
            transform.localScale = _baseScale * Mathf.Lerp(0.58f, 1.0f, ratio);
            if (_currentHealth <= 0f)
            {
                EmitDepletionBurst(transform.position + Vector3.up * 0.35f, isIronPick);
                OnConsumed?.Invoke();
                OnConsumed = null;
                Destroy(gameObject);
            }
            return true;
        }
        private void EmitHitYield(Vector3 hitPoint, bool isIronPick, bool isPick)
        {
            if (IndusBuilder.Networking.CoopNetworkManager.ApplyingRemote) return;
            Vector3 p = hitPoint + Vector3.up * 0.25f;
            switch (_kind)
            {
                case ResourceNodeKind.IronOre:
                    WorldPickupItem.SpawnDrop(ItemType.IronOre, isIronPick ? 2 : 1, p, Vector3.up * 1.4f + Random.insideUnitSphere * 0.65f);
                    if (Random.value < 0.35f) WorldPickupItem.SpawnDrop(ItemType.Stone, 1, p + Vector3.up * 0.08f, Vector3.up * 1.5f + Random.insideUnitSphere * 0.6f);
                    break;
                case ResourceNodeKind.SulfurOre:
                    WorldPickupItem.SpawnDrop(ItemType.SulfurOre, isIronPick ? 2 : 1, p, Vector3.up * 1.4f + Random.insideUnitSphere * 0.65f);
                    if (Random.value < 0.30f) WorldPickupItem.SpawnDrop(ItemType.Stone, 1, p + Vector3.up * 0.08f, Vector3.up * 1.5f + Random.insideUnitSphere * 0.6f);
                    break;
                case ResourceNodeKind.StoneOre:
                    WorldPickupItem.SpawnDrop(ItemType.Stone, isIronPick ? 2 : 1, p, Vector3.up * 1.4f + Random.insideUnitSphere * 0.65f);
                    if (Random.value < 0.40f) WorldPickupItem.SpawnDrop(ItemType.Flint, 1, p + Vector3.up * 0.08f, Vector3.up * 1.5f + Random.insideUnitSphere * 0.6f);
                    break;
                case ResourceNodeKind.Boulder:
                {
                    bool isRocky = VoxelWorldManager.IsRockyRidgeZone(transform.position.x, transform.position.z);
                    ItemType mainDrop = (isRocky && Random.value < 0.60f) ? ItemType.Limestone : ItemType.Stone;
                    WorldPickupItem.SpawnDrop(mainDrop, 1, p, Vector3.up * 1.4f + Random.insideUnitSphere * 0.7f);
                    if (isPick || VoxelWorldManager.IsSandyZone(transform.position.x, transform.position.z) || Random.value < 0.30f)
                    {
                        WorldPickupItem.SpawnDrop(isPick && isRocky ? ItemType.Limestone : ItemType.Flint, 1, p + Vector3.up * 0.06f, Vector3.up * 1.5f + Random.insideUnitSphere * 0.7f);
                    }
                    break;
                }
            }
        }
        private void EmitDepletionBurst(Vector3 basePos, bool isIronPick)
        {
            if (IndusBuilder.Networking.CoopNetworkManager.ApplyingRemote) return;
            switch (_kind)
            {
                case ResourceNodeKind.IronOre:
                    WorldPickupItem.SpawnDrop(ItemType.IronOre, isIronPick ? 3 : 2, basePos, Vector3.up * 1.6f + Random.insideUnitSphere * 0.75f);
                    WorldPickupItem.SpawnDrop(ItemType.Stone, 1, basePos + Vector3.right * 0.2f, Vector3.up * 1.4f + Random.insideUnitSphere * 0.6f);
                    break;
                case ResourceNodeKind.SulfurOre:
                    WorldPickupItem.SpawnDrop(ItemType.SulfurOre, isIronPick ? 3 : 2, basePos, Vector3.up * 1.6f + Random.insideUnitSphere * 0.75f);
                    WorldPickupItem.SpawnDrop(ItemType.Stone, 1, basePos + Vector3.right * 0.2f, Vector3.up * 1.4f + Random.insideUnitSphere * 0.6f);
                    break;
                case ResourceNodeKind.StoneOre:
                    WorldPickupItem.SpawnDrop(ItemType.Stone, isIronPick ? 4 : 3, basePos, Vector3.up * 1.6f + Random.insideUnitSphere * 0.75f);
                    WorldPickupItem.SpawnDrop(ItemType.Flint, 1, basePos + Vector3.right * 0.2f, Vector3.up * 1.5f + Random.insideUnitSphere * 0.65f);
                    break;
                case ResourceNodeKind.Boulder:
                {
                    int stones = Random.Range(1, 3);
                    bool isRockyEnd = VoxelWorldManager.IsRockyRidgeZone(transform.position.x, transform.position.z);
                    for (int i = 0; i < stones; i++)
                    {
                        ItemType dropT = (isRockyEnd && Random.value < 0.60f) ? ItemType.Limestone : ItemType.Stone;
                        WorldPickupItem.SpawnDrop(dropT, 1, basePos + Random.insideUnitSphere * 0.3f, Vector3.up * 1.6f + Random.insideUnitSphere * 0.8f);
                    }
                    if (VoxelWorldManager.IsSandyZone(transform.position.x, transform.position.z) || Random.value < 0.40f)
                    {
                        WorldPickupItem.SpawnDrop(ItemType.Flint, 1, basePos + Vector3.up * 0.22f, Vector3.up * 1.5f + Random.insideUnitSphere * 0.7f);
                    }
                    break;
                }
                default:
                {
                    int fibers = Random.Range(2, 4);
                    for (int i = 0; i < fibers; i++)
                    {
                        WorldPickupItem.SpawnDrop(ItemType.PlantFiber, 1, basePos + Random.insideUnitSphere * 0.3f, Vector3.up * 1.3f + Random.insideUnitSphere * 0.7f);
                    }
                    int straws = Random.Range(1, 3);
                    for (int i = 0; i < straws; i++)
                    {
                        WorldPickupItem.SpawnDrop(ItemType.Straw, 1, basePos + Random.insideUnitSphere * 0.32f, Vector3.up * 1.35f + Random.insideUnitSphere * 0.7f);
                    }
                    int sticks = Random.Range(1, 2);
                    for (int i = 0; i < sticks; i++)
                    {
                        WorldPickupItem.SpawnDrop(ItemType.Stick, 1, basePos + Random.insideUnitSphere * 0.35f, Vector3.up * 1.4f + Random.insideUnitSphere * 0.7f);
                    }
                    if (_kind == ResourceNodeKind.Fern || name.Contains("Large"))
                    {
                        WorldPickupItem.SpawnDrop(ItemType.PalmLeaf, 1, basePos + Vector3.up * 0.1f, Vector3.up * 1.3f + Random.insideUnitSphere * 0.6f);
                    }
                    break;
                }
            }
        }
    }
}
