using UnityEngine;

namespace IndusBuilder.Inventory
{
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class WorldPickupItem : MonoBehaviour
    {
        [SerializeField] private ItemType _item = ItemType.RawClay;
        [SerializeField] private int _count = 1;
        private float _spawnTime;
        public ItemType Item => _item;
        public int Count => _count;
        private void Awake()
        {
            _spawnTime = Time.time;
        }
        public void Initialize(ItemType item, int count)
        {
            _item = item;
            _count = Mathf.Max(1, count);
            _spawnTime = Time.time;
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
                go = Instantiate(prefab, position, Random.rotation);
                foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.transform.position = position;
                go.transform.localScale = Vector3.one * 0.22f;
                var mr = go.GetComponent<MeshRenderer>();
                if (mr != null) mr.material.color = new Color(0.55f, 0.30f, 0.16f);
            }
            go.name = $"Pickup_{item}_{count}";
            var col = go.GetComponent<SphereCollider>();
            if (col == null) col = go.AddComponent<SphereCollider>();
            col.radius = 0.16f;
            var rb = go.GetComponent<Rigidbody>();
            if (rb == null) rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.8f;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.AddForce(impulse, ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * 1.5f, ForceMode.Impulse);
            var pickup = go.AddComponent<WorldPickupItem>();
            pickup.Initialize(item, count);
            return pickup;
        }
    }
}