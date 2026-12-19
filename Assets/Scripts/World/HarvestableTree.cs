using System.Collections;
using UnityEngine;
using IndusBuilder.Audio;
using IndusBuilder.Inventory;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.World
{
    public class HarvestableTree : MonoBehaviour
    {
        [SerializeField] private string _treeName = "Пальма";
        [SerializeField] private float _maxHealth = 100f;
        [SerializeField] private int _woodDropCount = 3;
        private float _currentHealth;
        private bool _isFalling;
        private float _wobbleTimer;
        private Vector3 _wobbleAxis;
        private Quaternion _baseRotation;
        private GameObject _notchObj;
        private ParticleSystem _chipParticles;
        private static Material _notchMat;
        private static Material _stumpTopMat;
        private static Material _stumpBarkMat;
        public string TreeName => _treeName;
        public float CurrentHealth => _currentHealth;
        public float MaxHealth => _maxHealth;
        public bool IsFalling => _isFalling;
        public bool HasNotch => _notchObj != null && _notchObj.activeSelf;
        private void Awake()
        {
            _currentHealth = _maxHealth;
            _baseRotation = transform.localRotation;
        }
        public void Configure(string treeName, float maxHealth, int woodDropCount)
        {
            _treeName = treeName;
            _maxHealth = Mathf.Max(10f, maxHealth);
            _currentHealth = _maxHealth;
            _woodDropCount = Mathf.Max(1, woodDropCount);
            _baseRotation = transform.localRotation;
        }
        private void Update()
        {
            if (_isFalling) return;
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
            float rad = _treeName.Contains("Бамбук") ? 0.26f : 0.36f;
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
            if (_isFalling) return false;
            _currentHealth -= Mathf.Max(1f, dmg);
            Vector3 flatDir = new Vector3(hitDir.x, 0f, hitDir.z);
            if (flatDir.sqrMagnitude < 0.01f) flatDir = Vector3.forward;
            flatDir.Normalize();
            _wobbleAxis = Vector3.Cross(Vector3.up, flatDir).normalized;
            _wobbleTimer = 1f;
            UpdateChopNotch(hitPoint, flatDir);
            SpawnWoodChips(hitPoint, flatDir);
            if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayChop(hitPoint);
            if (_currentHealth <= 0f)
            {
                _isFalling = true;
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayTreeFall(transform.position);
                StartCoroutine(FallAndDropRoutine(flatDir));
                return true;
            }
            return false;
        }
        private IEnumerator FallAndDropRoutine(Vector3 fallDir)
        {
            Vector3 basePos = transform.position;
            float groundY = VoxelWorldManager.EvaluateTerrainHeight(basePos.x, basePos.z);
            SpawnStump(new Vector3(basePos.x, groundY, basePos.z));
            transform.position = basePos + Vector3.up * 0.55f + fallDir * 0.25f;
            var oldCols = GetComponentsInChildren<Collider>();
            foreach (var c in oldCols) c.enabled = false;
            var fallCol = gameObject.AddComponent<CapsuleCollider>();
            fallCol.center = new Vector3(0f, 2.4f, 0f);
            fallCol.radius = _treeName.Contains("Бамбук") ? 0.22f : 0.30f;
            fallCol.height = 4.8f;
            var rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = 120f;
            rb.angularDamping = 0.6f;
            rb.linearDamping = 0.25f;
            rb.centerOfMass = new Vector3(0f, 2.2f, 0f);
            Vector3 tipAxis = Vector3.Cross(Vector3.up, fallDir).normalized;
            if (tipAxis.sqrMagnitude < 0.01f) tipAxis = Vector3.right;
            rb.AddTorque(tipAxis * 95f, ForceMode.Impulse);
            rb.AddForce(fallDir * 35f + Vector3.up * 15f, ForceMode.Impulse);
            yield return new WaitForSeconds(1.85f);
            Vector3 trunkAxis = transform.up;
            int logCount = Mathf.Max(3, _woodDropCount);
            for (int i = 0; i < logCount; i++)
            {
                Vector3 dropPos = transform.position + trunkAxis * (0.8f + i * 1.15f) + Vector3.up * 0.45f;
                Vector3 imp = Random.insideUnitSphere * 0.7f + Vector3.up * 1.2f;
                WorldPickupItem.SpawnDrop(ItemType.BambooWood, 1, dropPos, imp);
            }
            int stickCount = Random.Range(2, 4);
            for (int i = 0; i < stickCount; i++)
            {
                Vector3 dropPos = transform.position + trunkAxis * (2.6f + i * 0.9f) + Vector3.up * 0.55f + Random.insideUnitSphere * 0.4f;
                Vector3 imp = Random.insideUnitSphere * 0.9f + Vector3.up * 1.5f;
                WorldPickupItem.SpawnDrop(ItemType.Stick, 1, dropPos, imp);
            }
            Destroy(gameObject);
        }
    }
}
