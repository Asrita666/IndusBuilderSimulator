using System.Collections.Generic;
using UnityEngine;
using IndusBuilder.Player;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.World
{
    public class BiomeFaunaSpawner : MonoBehaviour
    {
        [SerializeField] private GameObject _boarPrefab;
        [SerializeField] private GameObject _deerPrefab;
        [SerializeField] private GameObject _rabbitPrefab;
        [SerializeField] private GameObject _fishPrefab;
        [SerializeField] private GameObject _wolfPrefab;
        [SerializeField] private int _targetLandAnimals = 14;
        [SerializeField] private int _targetFish = 6;
        private readonly List<WildlifeAgent> _active = new List<WildlifeAgent>();
        private readonly Dictionary<int, WildlifeAgent> _netMap = new Dictionary<int, WildlifeAgent>();
        private int _nextNetId = 1;
        private float _checkTimer;
        public int ActiveCount => _active.Count;
        public IReadOnlyList<WildlifeAgent> ActiveAgents => _active;
        public void ConfigurePrefabs(GameObject boar, GameObject deer, GameObject rabbit, GameObject fish, GameObject wolf = null)
        {
            _boarPrefab = boar;
            _deerPrefab = deer;
            _rabbitPrefab = rabbit;
            _fishPrefab = fish;
            if (wolf != null) _wolfPrefab = wolf;
        }
        private void Update()
        {
            if (!Application.isPlaying) return;
            if (IndusBuilder.Networking.CoopNetworkManager.Instance != null && IndusBuilder.Networking.CoopNetworkManager.Instance.Role == IndusBuilder.Networking.CoopRole.Client) return;
            _checkTimer -= Time.deltaTime;
            if (_checkTimer > 0f) return;
            _checkTimer = 1.6f;
            MaintainPopulation();
        }
        public void ForceSpawnAround(Vector3 center)
        {
            if (IndusBuilder.Networking.CoopNetworkManager.Instance != null && IndusBuilder.Networking.CoopNetworkManager.Instance.Role == IndusBuilder.Networking.CoopRole.Client) return;
            for (int i = 0; i < 10; i++)
            {
                TrySpawnOne(center, false);
            }
            for (int i = 0; i < 4; i++)
            {
                TrySpawnOne(center, true);
            }
        }
        private void MaintainPopulation()
        {
            Vector3 center = new Vector3(0f, 1.5f, -6.5f);
            var dpc = Object.FindAnyObjectByType<DesktopPlayerController>();
            if (dpc != null && dpc.gameObject.activeInHierarchy) center = dpc.transform.position;
            else if (Camera.main != null) center = Camera.main.transform.position;
            int landCount = 0;
            int fishCount = 0;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var a = _active[i];
                if (a == null)
                {
                    _active.RemoveAt(i);
                    continue;
                }
                if ((a.transform.position - center).sqrMagnitude > 115f * 115f)
                {
                    Destroy(a.gameObject);
                    _active.RemoveAt(i);
                    continue;
                }
                if (a.Kind == FaunaKind.Fish) fishCount++;
                else landCount++;
            }
            if (landCount < _targetLandAnimals) TrySpawnOne(center, false);
            if (fishCount < _targetFish) TrySpawnOne(center, true);
        }
        private void TrySpawnOne(Vector3 center, bool wantFish)
        {
            if (wantFish)
            {
                if (_fishPrefab == null) return;
                for (int tries = 0; tries < 20; tries++)
                {
                    float a = Random.Range(0f, Mathf.PI * 2f);
                    float d = Random.Range(8f, 44f);
                    float x = center.x + Mathf.Cos(a) * d;
                    float z = center.z + Mathf.Sin(a) * d;
                    float h = VoxelWorldManager.EvaluateTerrainHeight(x, z);
                    if (h < VoxelWorldManager.WaterLevelY - 0.38f)
                    {
                        var pos = new Vector3(x, VoxelWorldManager.WaterLevelY - 0.25f, z);
                        var go = Instantiate(_fishPrefab, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
                        var agent = go.AddComponent<WildlifeAgent>();
                        agent.Configure(FaunaKind.Fish, pos);
                        agent.NetId = _nextNetId++;
                        _netMap[agent.NetId] = agent;
                        _active.Add(agent);
                        return;
                    }
                }
                return;
            }
            for (int tries = 0; tries < 20; tries++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                float d = Random.Range(14f, 62f);
                float x = center.x + Mathf.Cos(a) * d;
                float z = center.z + Mathf.Sin(a) * d;
                float h = VoxelWorldManager.EvaluateTerrainHeight(x, z);
                if (h < VoxelWorldManager.WaterLevelY + 0.35f) continue;
                var biome = VoxelWorldManager.GetBiomeAt(x, z);
                FaunaKind kind;
                GameObject prefab;
                float roll = Random.value;
                if (biome == WorldBiomeType.Taiga)
                {
                    kind = roll < 0.36f ? FaunaKind.Deer : (roll < 0.64f ? FaunaKind.Wolf : (roll < 0.84f ? FaunaKind.Boar : FaunaKind.Rabbit));
                }
                else if (biome == WorldBiomeType.Desert)
                {
                    kind = FaunaKind.Rabbit;
                }
                else
                {
                    kind = roll < 0.45f ? FaunaKind.Boar : (roll < 0.78f ? FaunaKind.Rabbit : FaunaKind.Deer);
                }
                prefab = kind switch
                {
                    FaunaKind.Boar => _boarPrefab,
                    FaunaKind.Deer => _deerPrefab,
                    FaunaKind.Rabbit => _rabbitPrefab,
                    FaunaKind.Wolf => _wolfPrefab != null ? _wolfPrefab : _boarPrefab,
                    _ => _fishPrefab
                };
                if (prefab == null) continue;
                var pos = new Vector3(x, h, z);
                var go = Instantiate(prefab, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
                var agent = go.AddComponent<WildlifeAgent>();
                agent.Configure(kind, pos);
                agent.NetId = _nextNetId++;
                _netMap[agent.NetId] = agent;
                _active.Add(agent);
                return;
            }
        }
        public void ClearAllForClientSync()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (_active[i] != null) Destroy(_active[i].gameObject);
            }
            _active.Clear();
            _netMap.Clear();
        }
        public WildlifeAgent FindByNetId(int netId)
        {
            if (_netMap.TryGetValue(netId, out var a) && a != null) return a;
            return null;
        }
        public void ApplyNetAnimalBatch(string payload)
        {
            if (string.IsNullOrEmpty(payload)) return;
            var seen = new HashSet<int>();
            string[] items = payload.Split(';');
            for (int i = 0; i < items.Length; i++)
            {
                if (string.IsNullOrEmpty(items[i])) continue;
                string[] f = items[i].Split(',');
                if (f.Length < 8) continue;
                if (!int.TryParse(f[0], out int nid)) continue;
                if (!int.TryParse(f[1], out int kInt)) continue;
                var ic = System.Globalization.CultureInfo.InvariantCulture;
                if (!float.TryParse(f[2], System.Globalization.NumberStyles.Float, ic, out float x)) continue;
                if (!float.TryParse(f[3], System.Globalization.NumberStyles.Float, ic, out float y)) continue;
                if (!float.TryParse(f[4], System.Globalization.NumberStyles.Float, ic, out float z)) continue;
                if (!float.TryParse(f[5], System.Globalization.NumberStyles.Float, ic, out float yaw)) continue;
                if (!float.TryParse(f[6], System.Globalization.NumberStyles.Float, ic, out float hp)) continue;
                if (!int.TryParse(f[7], out int stInt)) continue;
                seen.Add(nid);
                if (!_netMap.TryGetValue(nid, out var agent) || agent == null)
                {
                    FaunaKind kind = (FaunaKind)kInt;
                    GameObject prefab = kind switch
                    {
                        FaunaKind.Boar => _boarPrefab,
                        FaunaKind.Deer => _deerPrefab,
                        FaunaKind.Rabbit => _rabbitPrefab,
                        FaunaKind.Wolf => _wolfPrefab != null ? _wolfPrefab : _boarPrefab,
                        _ => _fishPrefab
                    };
                    if (prefab == null) continue;
                    var go = Instantiate(prefab, new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f), transform);
                    agent = go.AddComponent<WildlifeAgent>();
                    agent.Configure(kind, new Vector3(x, y, z));
                    agent.NetId = nid;
                    _netMap[nid] = agent;
                    _active.Add(agent);
                }
                agent.ApplyNetSnapshot(new Vector3(x, y, z), yaw, hp, (WildlifeState)stInt);
            }
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var a = _active[i];
                if (a == null)
                {
                    _active.RemoveAt(i);
                    continue;
                }
                if (a.IsNetMirror && !seen.Contains(a.NetId))
                {
                    _netMap.Remove(a.NetId);
                    Destroy(a.gameObject);
                    _active.RemoveAt(i);
                }
            }
        }
    }
}
