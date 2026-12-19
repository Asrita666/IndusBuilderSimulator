using System.Collections;
using UnityEngine;
using IndusBuilder.Audio;
using IndusBuilder.Inventory;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.World
{
    public enum TreeResourceKind
    {
        TimberTree = 0,
        PalmTree = 1,
        BambooClump = 2
    }
    public enum TreeState
    {
        Standing = 0,
        Falling = 1,
        FallenTrunk = 2
    }
    public class HarvestableTree : MonoBehaviour
    {
        [SerializeField] private string _treeName = "Пальма";
        [SerializeField] private float _maxHealth = 125f;
        [SerializeField] private int _woodDropCount = 3;
        [SerializeField] private TreeResourceKind _resourceKind = TreeResourceKind.PalmTree;
        private float _currentHealth;
        private float _trunkHealth = 70f;
        private TreeState _state = TreeState.Standing;
        private float _wobbleTimer;
        private Vector3 _wobbleAxis;
        private Quaternion _baseRotation;
        private GameObject _notchObj;
        private ParticleSystem _chipParticles;
        private static Material _notchMat;
        private static Material _stumpTopMat;
        private static Material _stumpBarkMat;
        public string TreeName => _treeName;
        public TreeResourceKind ResourceKind => _resourceKind;
        public TreeState State => _state;
        public float CurrentHealth => _state == TreeState.FallenTrunk ? _trunkHealth : _currentHealth;
        public float MaxHealth => _state == TreeState.FallenTrunk ? 70f : _maxHealth;
        public bool IsFalling => _state == TreeState.Falling;
        public bool IsFallenTrunk => _state == TreeState.FallenTrunk;
        public bool HasNotch => _notchObj != null && _notchObj.activeSelf;
        private void Awake()
        {
            _currentHealth = _maxHealth;
            _baseRotation = transform.localRotation;
        }
        public void Configure(string treeName, float maxHealth, int woodDropCount, TreeResourceKind kind = TreeResourceKind.TimberTree)
        {
            _treeName = treeName;
            _resourceKind = kind;
            _maxHealth = Mathf.Max(10f, maxHealth);
            _currentHealth = _maxHealth;
            _trunkHealth = 70f;
            _woodDropCount = Mathf.Max(1, woodDropCount);
            _state = TreeState.Standing;
            _baseRotation = transform.localRotation;
        }
        private void Update()
        {
            if (_state != TreeState.Standing) return;
            if (_wobbleTimer > 0f)
            {
                _wobbleTimer = Mathf.Max(0f, _wobbleTimer - Time.deltaTime * 5f);
                float angle = Mathf.Sin(_wobbleTimer * Mathf.PI * 3f) * _wobbleTimer * 4.5f;
                transform.localRotation = Quaternion.AngleAxis(angle, _wobbleAxis) * _baseRotation;
            }
            else if (transform.localRotation != _baseRotation)
            {
                transform.localRotation = _baseRotation;
            }
        }
        private static void EnsureMaterials()
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (_notchMat == null)
            {
                _notchMat = new Material(sh);
                _notchMat.color = new Color(0.20f, 0.12f, 0.06f, 1f);
                _notchMat.SetFloat("_Smoothness", 0.15f);
            }
            if (_stumpTopMat == null)
            {
                _stumpTopMat = new Material(sh);
                _stumpTopMat.color = new Color(0.56f, 0.40f, 0.23f, 1f);
                _stumpTopMat.SetFloat("_Smoothness", 0.12f);
            }
            if (_stumpBarkMat == null)
            {
                _stumpBarkMat = new Material(sh);
                _stumpBarkMat.color = new Color(0.24f, 0.17f, 0.11f, 1f);
                _stumpBarkMat.SetFloat("_Smoothness", 0.08f);
            }
        }
        private void UpdateChopNotch(Vector3 hitPoint, Vector3 flatDir)
        {
            EnsureMaterials();
            float dmgRatio = Mathf.Clamp01(1f - _currentHealth / Mathf.Max(1f, _maxHealth));
            if (_notchObj == null)
            {
                _notchObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _notchObj.name = "ChopNotch";
                var col = _notchObj.GetComponent<Collider>();
                if (col != null) Destroy(col);
                _notchObj.GetComponent<MeshRenderer>().sharedMaterial = _notchMat;
                _notchObj.transform.SetParent(transform, true);
                Vector3 sidePos = transform.position - flatDir * 0.14f;
                sidePos.y = Mathf.Clamp(hitPoint.y, transform.position.y + 0.55f, transform.position.y + 1.35f);
                _notchObj.transform.position = sidePos;
                _notchObj.transform.rotation = Quaternion.LookRotation(flatDir, Vector3.up);
            }
            float w = Mathf.Lerp(0.22f, 0.44f, dmgRatio);
            float h = Mathf.Lerp(0.07f, 0.18f, dmgRatio);
            float d = Mathf.Lerp(0.16f, 0.28f, dmgRatio);
            _notchObj.transform.localScale = new Vector3(w, h, d);
            _notchObj.SetActive(true);
        }
        private void SpawnWoodChips(Vector3 hitPoint, Vector3 flatDir)
        {
            EnsureMaterials();
            if (_chipParticles == null)
            {
                var pgo = new GameObject("WoodChipFX");
                pgo.transform.SetParent(transform, true);
                _chipParticles = pgo.AddComponent<ParticleSystem>();
                var main = _chipParticles.main;
                main.playOnAwake = false;
                main.loop = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.6f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.58f, 0.39f, 0.21f), new Color(0.32f, 0.21f, 0.12f));
                main.gravityModifier = 1.6f;
                var em = _chipParticles.emission;
                em.enabled = false;
                var shape = _chipParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 38f;
                shape.radius = 0.10f;
                var pr = pgo.GetComponent<ParticleSystemRenderer>();
                pr.sharedMaterial = _stumpTopMat;
            }
            _chipParticles.transform.position = hitPoint;
            _chipParticles.transform.rotation = Quaternion.LookRotation(-flatDir + Vector3.up * 0.4f, Vector3.up);
            _chipParticles.Emit(18);
        }
        private void SpawnStump(Vector3 groundPos)
        {
            EnsureMaterials();
            var stump = new GameObject($"{_treeName}_Stump");
            stump.transform.position = groundPos;
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "StumpBody";
            body.transform.SetParent(stump.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.28f, 0f);
            float rad = _resourceKind == TreeResourceKind.BambooClump ? 0.22f : 0.36f;
            body.transform.localScale = new Vector3(rad * 2f, 0.30f, rad * 2f);
            body.GetComponent<MeshRenderer>().sharedMaterial = _stumpBarkMat;
            var top = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            top.name = "StumpCutTop";
            var tc = top.GetComponent<Collider>();
            if (tc != null) Destroy(tc);
            top.transform.SetParent(stump.transform, false);
            top.transform.localPosition = new Vector3(0f, 0.585f, 0f);
            top.transform.localScale = new Vector3(rad * 1.88f, 0.015f, rad * 1.88f);
            top.GetComponent<MeshRenderer>().sharedMaterial = _stumpTopMat;
        }
        public bool TakeChopDamage(float dmg, Vector3 hitPoint, Vector3 hitDir)
        {
            if (_state == TreeState.Falling) return false;
            Vector3 flatDir = new Vector3(hitDir.x, 0f, hitDir.z);
            if (flatDir.sqrMagnitude < 0.01f) flatDir = Vector3.forward;
            flatDir.Normalize();
            SpawnWoodChips(hitPoint, flatDir);
            if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayChop(hitPoint);
            if (_state == TreeState.FallenTrunk)
            {
                _trunkHealth -= Mathf.Max(1f, dmg);
                if (_trunkHealth <= 0f)
                {
                    SpawnFallenDrops();
                    Destroy(gameObject);
                    return true;
                }
                return false;
            }
            _currentHealth -= Mathf.Max(1f, dmg);
            _wobbleAxis = Vector3.Cross(Vector3.up, flatDir).normalized;
            _wobbleTimer = 1f;
            UpdateChopNotch(hitPoint, flatDir);
            if (_currentHealth <= 0f)
            {
                _state = TreeState.Falling;
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayTreeFall(transform.position);
                StartCoroutine(FallRoutine(flatDir));
                return true;
            }
            return false;
        }
        private void SpawnFallenDrops()
        {
            Vector3 trunkAxis = transform.up;
            int logCount = Mathf.Max(3, _woodDropCount);
            for (int i = 0; i < logCount; i++)
            {
                Vector3 dropPos = transform.position + trunkAxis * (0.65f + i * 1.05f) + Vector3.up * 0.45f;
                Vector3 imp = Random.insideUnitSphere * 0.55f + Vector3.up * 1.0f;
                WorldPickupItem.SpawnDrop(ItemType.TimberLog, 1, dropPos, imp);
            }
            for (int i = 0; i < 2; i++)
            {
                Vector3 dropPos = transform.position + trunkAxis * (2.2f + i * 0.9f) + Vector3.up * 0.55f + Random.insideUnitSphere * 0.35f;
                WorldPickupItem.SpawnDrop(ItemType.Stick, 1, dropPos, Random.insideUnitSphere * 0.7f + Vector3.up * 1.2f);
            }
            if (_resourceKind == TreeResourceKind.PalmTree)
            {
                for (int i = 0; i < 2; i++)
                {
                    Vector3 dropPos = transform.position + trunkAxis * (3.2f + i * 0.7f) + Vector3.up * 0.55f + Random.insideUnitSphere * 0.35f;
                    WorldPickupItem.SpawnDrop(ItemType.PalmLeaf, 1, dropPos, Random.insideUnitSphere * 0.6f + Vector3.up * 1.1f);
                }
            }
        }
        private IEnumerator FallRoutine(Vector3 fallDir)
        {
            Vector3 basePos = transform.position;
            float groundY = VoxelWorldManager.EvaluateTerrainHeight(basePos.x, basePos.z);
            SpawnStump(new Vector3(basePos.x, groundY, basePos.z));
            float trunkSampleDist = 4.2f;
            float tipGroundY = VoxelWorldManager.EvaluateTerrainHeight(basePos.x + fallDir.x * trunkSampleDist, basePos.z + fallDir.z * trunkSampleDist);
            float slopeDeg = Mathf.Clamp(Mathf.Atan2(tipGroundY - groundY, trunkSampleDist) * Mathf.Rad2Deg, -22f, 22f);
            float targetAngle = Mathf.Clamp(88f - slopeDeg, 66f, 112f);
            float trunkRadius = _resourceKind == TreeResourceKind.BambooClump ? 0.22f : 0.30f;
            Vector3 pivot = new Vector3(basePos.x, groundY + 0.56f, basePos.z) + fallDir * 0.14f;
            transform.position = pivot;
            Quaternion startRot = transform.rotation;
            Vector3 tipAxis = Vector3.Cross(Vector3.up, fallDir).normalized;
            if (tipAxis.sqrMagnitude < 0.01f) tipAxis = Vector3.right;
            var oldCols = GetComponentsInChildren<Collider>();
            foreach (var c in oldCols) c.enabled = false;
            var fallCol = gameObject.AddComponent<CapsuleCollider>();
            fallCol.center = new Vector3(0f, 2.4f, 0f);
            fallCol.radius = trunkRadius;
            fallCol.height = 4.8f;
            float duration = _resourceKind == TreeResourceKind.BambooClump ? 1.05f : 1.55f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float eased = u < 0.86f ? (u / 0.86f) * (u / 0.86f) : 1f - Mathf.Sin(((u - 0.86f) / 0.14f) * Mathf.PI) * 0.045f;
                float ang = eased * targetAngle;
                transform.position = Vector3.Lerp(pivot, new Vector3(basePos.x, groundY + trunkRadius * 1.05f, basePos.z) + fallDir * 0.35f, u);
                transform.rotation = Quaternion.AngleAxis(ang, tipAxis) * startRot;
                yield return null;
            }
            transform.position = new Vector3(basePos.x, groundY + trunkRadius * 1.05f, basePos.z) + fallDir * 0.35f;
            transform.rotation = Quaternion.AngleAxis(targetAngle, tipAxis) * startRot;
            if (_resourceKind == TreeResourceKind.BambooClump)
            {
                Vector3 axis = transform.up;
                int count = Mathf.Max(3, _woodDropCount);
                for (int i = 0; i < count; i++)
                {
                    Vector3 dropPos = transform.position + axis * (0.6f + i * 0.85f) + Vector3.up * 0.35f;
                    WorldPickupItem.SpawnDrop(ItemType.BambooWood, 1, dropPos, Random.insideUnitSphere * 0.5f + Vector3.up * 1.0f);
                }
                Destroy(gameObject);
                yield break;
            }
            _state = TreeState.FallenTrunk;
            _trunkHealth = 70f;
            if (_notchObj != null) _notchObj.SetActive(false);
        }
    }
}
