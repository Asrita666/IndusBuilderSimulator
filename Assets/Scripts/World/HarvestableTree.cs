using System.Collections;
using UnityEngine;
using IndusBuilder.Audio;
using IndusBuilder.Inventory;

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
        public string TreeName => _treeName;
        public float CurrentHealth => _currentHealth;
        public float MaxHealth => _maxHealth;
        public bool IsFalling => _isFalling;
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
        public bool TakeChopDamage(float dmg, Vector3 hitPoint, Vector3 hitDir)
        {
            if (_isFalling) return false;
            _currentHealth -= Mathf.Max(1f, dmg);
            Vector3 flatDir = new Vector3(hitDir.x, 0f, hitDir.z);
            if (flatDir.sqrMagnitude < 0.01f) flatDir = Vector3.forward;
            flatDir.Normalize();
            _wobbleAxis = Vector3.Cross(Vector3.up, flatDir).normalized;
            _wobbleTimer = 1f;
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
            Vector3 axis = Vector3.Cross(Vector3.up, fallDir).normalized;
            if (axis.sqrMagnitude < 0.01f) axis = Vector3.right;
            Quaternion startRot = _baseRotation;
            float elapsed = 0f;
            float duration = 1.05f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = t * t;
                transform.localRotation = Quaternion.AngleAxis(eased * 82f, axis) * startRot;
                yield return null;
            }
            Vector3 basePos = transform.position;
            for (int i = 0; i < _woodDropCount; i++)
            {
                Vector3 dropPos = basePos + fallDir * (0.9f + i * 0.75f) + Vector3.up * 0.85f;
                Vector3 imp = (Random.insideUnitSphere * 0.8f + Vector3.up * 1.4f);
                WorldPickupItem.SpawnDrop(ItemType.BambooWood, 1, dropPos, imp);
            }
            Destroy(gameObject);
        }
    }
}