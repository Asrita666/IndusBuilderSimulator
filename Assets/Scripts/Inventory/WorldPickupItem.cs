using UnityEngine;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.Inventory
{
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class WorldPickupItem : MonoBehaviour
    {
        [SerializeField] private ItemType _item = ItemType.RawClay;
        [SerializeField] private int _count = 1;
        [SerializeField] private bool _isSettled;
        private float _spawnTime;
        private float _settleTimer;
        private Rigidbody _rb;
        private VoxelWorldManager _voxelWorld;
        public ItemType Item => _item;
        public int Count => _count;
        public bool IsSettled => _isSettled;
        private void Awake()
        {
            _spawnTime = Time.time;
            _rb = GetComponent<Rigidbody>();
            if (_isSettled && _rb != null)
            {
                if (!_rb.isKinematic)
                {
                    _rb.linearVelocity = Vector3.zero;
                    _rb.angularVelocity = Vector3.zero;
                }
                _rb.isKinematic = true;
                _rb.useGravity = false;
            }
        }
        private void OnEnable()
        {
            if (_voxelWorld == null) _voxelWorld = Object.FindAnyObjectByType<VoxelWorldManager>();
            if (_voxelWorld != null) _voxelWorld.OnTerrainModified += HandleTerrainModified;
        }
        private void OnDisable()
        {
            if (_voxelWorld != null) _voxelWorld.OnTerrainModified -= HandleTerrainModified;
        }
        private void HandleTerrainModified(Vector3 pos, float radius)
        {
            if (!_isSettled || _rb == null) return;
            if (Vector3.Distance(transform.position, pos) <= radius + 0.75f)
            {
                _isSettled = false;
                _settleTimer = 0f;
                _spawnTime = Time.time;
                _rb.isKinematic = false;
                _rb.useGravity = true;
            }
        }
        private void FixedUpdate()
        {
            if (_isSettled || _rb == null || _rb.isKinematic) return;
            if (_rb.linearVelocity.sqrMagnitude < 0.008f && _rb.angularVelocity.sqrMagnitude < 0.04f)
            {
                _settleTimer += Time.fixedDeltaTime;
            }
            else
            {
                _settleTimer = 0f;
            }
            if (_settleTimer >= 0.45f || Time.time - _spawnTime > 4.0f)
            {
                if (!_rb.isKinematic)
                {
                    _rb.linearVelocity = Vector3.zero;
                    _rb.angularVelocity = Vector3.zero;
                }
                _rb.isKinematic = true;
                _rb.useGravity = false;
                _isSettled = true;
            }
        }
        public void Initialize(ItemType item, int count, bool startSettled = false)
        {
            _item = item;
            _count = Mathf.Max(1, count);
            _spawnTime = Time.time;
            _settleTimer = 0f;
            _isSettled = startSettled;
            if (_rb == null) _rb = GetComponent<Rigidbody>();
            if (startSettled && _rb != null)
            {
                if (!_rb.isKinematic)
                {
                    _rb.linearVelocity = Vector3.zero;
                    _rb.angularVelocity = Vector3.zero;
                }
                _rb.isKinematic = true;
                _rb.useGravity = false;
            }
        }
        public bool Collect(PlayerInventory inventory)
        {
            if (inventory == null || _count <= 0) return false;
            int remainder = inventory.AddItem(_item, _count);
            if (remainder == _count) return false;
            _count = remainder;
            if (_count <= 0) Destroy(gameObject);
            return true;
        }
        public string GetLabel()
        {
            var def = ItemRegistry.Get(_item);
            string name = def != null ? def.DisplayName : _item.ToString();
            return _count > 1 ? $"{name} x{_count}" : name;
        }
        public static WorldPickupItem SpawnDrop(ItemType item, int count, Vector3 position, Vector3 impulse)
        {
            GameObject prefab = ItemRegistry.GetDropPrefab(item);
            GameObject go;
            if (prefab != null)
            {
                go = Instantiate(prefab, position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.transform.position = position;
                go.transform.localScale = Vector3.one * 0.22f;
                var mr = go.GetComponent<MeshRenderer>();
                if (mr != null) mr.material.color = new Color(0.55f, 0.30f, 0.16f);
                var sc = go.GetComponent<Collider>();
                if (sc != null) Destroy(sc);
            }
            go.name = $"Pickup_{item}_{count}";
            var col = go.GetComponent<BoxCollider>();
            if (col == null) col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.28f, 0.16f, 0.28f);
            col.center = new Vector3(0f, 0.08f, 0f);
            var rb = go.GetComponent<Rigidbody>();
            if (rb == null) rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.8f;
            rb.linearDamping = 1.8f;
            rb.angularDamping = 4.2f;
            rb.maxDepenetrationVelocity = 1.5f;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.AddForce(Vector3.ClampMagnitude(impulse, 3.2f), ForceMode.Impulse);
            var pickup = go.AddComponent<WorldPickupItem>();
            pickup.Initialize(item, count, false);
            return pickup;
        }
    }
}
