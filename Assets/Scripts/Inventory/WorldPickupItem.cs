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
        public string NetId;
        private float _spawnTime;
        private float _settleTimer;
        private Rigidbody _rb;
        private VoxelWorldManager _voxelWorld;
        public ItemType Item => _item;
        public int Count => _count;
        public bool IsSettled => _isSettled;
        public System.Action OnConsumed;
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
                if (IsMergeableSoil(_item)) TryMergeIntoNearby();
            }
        }
        public static bool IsMergeableSoil(ItemType item)
        {
            return item == ItemType.RawClay || item == ItemType.Dirt || item == ItemType.Sand || item == ItemType.PlasterMix;
        }
        public void AddMergedCount(int extra)
        {
            if (extra <= 0) return;
            _count += extra;
            float s = Mathf.Lerp(1.0f, 1.52f, Mathf.Clamp01((_count - 1) / 10f));
            transform.localScale = Vector3.one * s;
            gameObject.name = $"Pickup_{_item}_{_count}";
        }
        private void TryMergeIntoNearby()
        {
            if (IndusBuilder.Networking.CoopNetworkManager.IsOnlineActive) return;
            var cols = Physics.OverlapSphere(transform.position, 1.05f);
            for (int i = 0; i < cols.Length; i++)
            {
                var other = cols[i].GetComponentInParent<WorldPickupItem>();
                if (other == null || other == this || other._item != _item) continue;
                if (other._count + _count > 16) continue;
                other.AddMergedCount(_count);
                Destroy(gameObject);
                return;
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
        public void SetCountFromNet(int newCount)
        {
            _count = Mathf.Max(1, newCount);
            float s = Mathf.Lerp(1.0f, 1.52f, Mathf.Clamp01((_count - 1) / 10f));
            transform.localScale = Vector3.one * s;
            gameObject.name = $"Pickup_{_item}_{_count}";
        }
        public bool Collect(PlayerInventory inventory)
        {
            if (inventory == null || _count <= 0) return false;
            int remainder = inventory.AddItem(_item, _count);
            if (remainder == _count) return false;
            _count = remainder;
            if (_count <= 0)
            {
                if (!IndusBuilder.Networking.CoopNetworkManager.ApplyingRemote && IndusBuilder.Networking.CoopNetworkManager.IsOnlineActive)
                {
                    IndusBuilder.Networking.CoopNetworkManager.Instance.BroadcastDropCollect(NetId, transform.position, _item);
                }
                OnConsumed?.Invoke();
                OnConsumed = null;
                Destroy(gameObject);
            }
            else if (!IndusBuilder.Networking.CoopNetworkManager.ApplyingRemote && IndusBuilder.Networking.CoopNetworkManager.IsOnlineActive)
            {
                IndusBuilder.Networking.CoopNetworkManager.Instance.BroadcastDropUpdate(NetId, transform.position, _item, _count);
            }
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
            return SpawnDropInternal(item, count, position, impulse, null);
        }
        public static WorldPickupItem SpawnDropSynced(ItemType item, int count, Vector3 position, Vector3 impulse, string netId)
        {
            return SpawnDropInternal(item, count, position, impulse, netId);
        }
        private static WorldPickupItem SpawnDropInternal(ItemType item, int count, Vector3 position, Vector3 impulse, string forcedNetId)
        {
            if (string.IsNullOrEmpty(forcedNetId) && !IndusBuilder.Networking.CoopNetworkManager.IsOnlineActive && IsMergeableSoil(item))
            {
                var near = Physics.OverlapSphere(position, 1.05f);
                for (int i = 0; i < near.Length; i++)
                {
                    var existing = near[i].GetComponentInParent<WorldPickupItem>();
                    if (existing != null && existing._item == item && existing._count < 16)
                    {
                        existing.AddMergedCount(count);
                        return existing;
                    }
                }
            }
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
            AlignPickupVisualAndCollider(go, item);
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
            if (!string.IsNullOrEmpty(forcedNetId))
            {
                pickup.NetId = forcedNetId;
            }
            else if (!IndusBuilder.Networking.CoopNetworkManager.ApplyingRemote && IndusBuilder.Networking.CoopNetworkManager.IsOnlineActive)
            {
                pickup.NetId = System.Guid.NewGuid().ToString("N").Substring(0, 10);
                IndusBuilder.Networking.CoopNetworkManager.Instance.BroadcastDropSpawn(pickup.NetId, item, count, position, impulse);
            }
            return pickup;
        }
        public static void AlignPickupVisualAndCollider(GameObject go, ItemType item)
        {
            if (go == null) return;
            var mfs = go.GetComponentsInChildren<MeshFilter>(true);
            Bounds localB = ComputeLocalBounds(go.transform, mfs);
            bool layFlat = localB.size.y > Mathf.Max(localB.size.x, localB.size.z) * 1.30f
                && item != ItemType.ClayJug && item != ItemType.ClayBasket && item != ItemType.ClayBucket && item != ItemType.ForestMushroom;
            if (layFlat || localB.min.y < -0.02f || localB.min.y > 0.04f)
            {
                var pivot = new GameObject("PickupVisualPivot").transform;
                pivot.SetParent(go.transform, false);
                var directChildren = new System.Collections.Generic.List<Transform>();
                for (int i = 0; i < go.transform.childCount; i++)
                {
                    var ch = go.transform.GetChild(i);
                    if (ch != pivot) directChildren.Add(ch);
                }
                for (int i = 0; i < directChildren.Count; i++) directChildren[i].SetParent(pivot, true);
                if (layFlat) pivot.localRotation = Quaternion.Euler(90f, 0f, 0f);
                localB = ComputeLocalBounds(go.transform, mfs);
                pivot.localPosition = new Vector3(-localB.center.x, -localB.min.y, -localB.center.z);
                localB = ComputeLocalBounds(go.transform, mfs);
            }
            var col = go.GetComponent<BoxCollider>();
            if (col == null) col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(
                Mathf.Clamp(localB.size.x, 0.18f, 1.45f),
                Mathf.Clamp(localB.size.y, 0.10f, 0.65f),
                Mathf.Clamp(localB.size.z, 0.18f, 1.45f));
            col.center = new Vector3(localB.center.x, Mathf.Max(col.size.y * 0.5f, localB.center.y), localB.center.z);
        }
        private static Bounds ComputeLocalBounds(Transform root, MeshFilter[] filters)
        {
            Bounds b = new Bounds(Vector3.zero, new Vector3(0.24f, 0.16f, 0.24f));
            bool init = false;
            Matrix4x4 w2l = root.worldToLocalMatrix;
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i] == null || filters[i].sharedMesh == null) continue;
                var mb = filters[i].sharedMesh.bounds;
                Matrix4x4 m = w2l * filters[i].transform.localToWorldMatrix;
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sy = -1; sy <= 1; sy += 2)
                    {
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3(sx, sy, sz));
                            Vector3 p = m.MultiplyPoint3x4(corner);
                            if (!init)
                            {
                                b = new Bounds(p, Vector3.zero);
                                init = true;
                            }
                            else
                            {
                                b.Encapsulate(p);
                            }
                        }
                    }
                }
            }
            return b;
        }
    }
}
