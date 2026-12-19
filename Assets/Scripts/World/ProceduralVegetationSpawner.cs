using System.Collections.Generic;
using UnityEngine;
using IndusBuilder.Inventory;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.World
{
    public class ProceduralVegetationSpawner : MonoBehaviour
    {
        [SerializeField] private int _worldSeed = 2026;
        [SerializeField] private float _spawnRadius = 92f;
        [SerializeField] private int _palmCount = 46;
        [SerializeField] private int _jungleTreeCount = 42;
        [SerializeField] private int _bambooCount = 34;
        [SerializeField] private int _rockCount = 28;
        [SerializeField] private int _fernCount = 72;
        [SerializeField] private int _bushCount = 48;
        [SerializeField] private GameObject _palmPrefab;
        [SerializeField] private GameObject _jungleTreePrefab;
        [SerializeField] private GameObject _bambooPrefab;
        [SerializeField] private GameObject _rockPrefab;
        [SerializeField] private GameObject _fernPrefab;
        [SerializeField] private GameObject _bushPrefab;
        [SerializeField] private GameObject _stickPickupPrefab;
        [SerializeField] private GameObject _stonePickupPrefab;
        [SerializeField] private GameObject _fiberPickupPrefab;
        [SerializeField] private GameObject _bambooPickupPrefab;
        public void ConfigurePrefabs(GameObject palm, GameObject jungleTree, GameObject bamboo, GameObject rock, GameObject fern, GameObject bush)
        {
            _palmPrefab = palm;
            _jungleTreePrefab = jungleTree;
            _bambooPrefab = bamboo;
            _rockPrefab = rock;
            _fernPrefab = fern;
            _bushPrefab = bush;
        }
        public void ConfigureStarterPickups(GameObject stick, GameObject stone, GameObject fiber, GameObject bambooLog)
        {
            _stickPickupPrefab = stick;
            _stonePickupPrefab = stone;
            _fiberPickupPrefab = fiber;
            _bambooPickupPrefab = bambooLog;
        }
        private void Start()
        {
            if (transform.childCount == 0) SpawnAll();
        }
        public void SpawnAll()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var c = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
            var rng = new System.Random(_worldSeed);
            var placed = new List<Vector2>();
            SpawnGroup(rng, placed, _palmPrefab, _palmCount, 5.2f, 0.50f, 0.90f, 1.32f, true, "Пальма", 100f, 3, 0);
            SpawnGroup(rng, placed, _jungleTreePrefab, _jungleTreeCount, 6.2f, 0.55f, 0.88f, 1.28f, true, "Тропическое дерево", 120f, 4, 1);
            SpawnGroup(rng, placed, _bambooPrefab, _bambooCount, 3.8f, 0.34f, 0.88f, 1.28f, true, "Бамбук", 65f, 4, 2);
            SpawnGroup(rng, placed, _rockPrefab, _rockCount, 4.4f, 0.38f, 0.85f, 1.65f, false, string.Empty, 0f, 0, 3);
            SpawnGroup(rng, placed, _fernPrefab, _fernCount, 1.6f, 0.14f, 0.85f, 1.35f, false, string.Empty, 0f, 0, 0);
            SpawnGroup(rng, placed, _bushPrefab, _bushCount, 2.2f, 0.16f, 0.88f, 1.38f, false, string.Empty, 0f, 0, 0);
            SpawnStarterScatter(rng, _stickPickupPrefab, ItemType.Stick, 14, 2.5f, 11.5f);
            SpawnStarterScatter(rng, _stonePickupPrefab, ItemType.Stone, 12, 2.8f, 13.0f);
            SpawnStarterScatter(rng, _fiberPickupPrefab, ItemType.PlantFiber, 12, 2.6f, 12.5f);
            SpawnStarterScatter(rng, _bambooPickupPrefab, ItemType.BambooWood, 6, 4.0f, 14.5f);
        }
        private void SpawnStarterScatter(System.Random rng, GameObject prefab, ItemType itemType, int count, float minR, float maxR)
        {
            if (prefab == null || count <= 0) return;
            for (int i = 0; i < count; i++)
            {
                float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float dist = Mathf.Lerp(minR, maxR, (float)rng.NextDouble());
                float x = Mathf.Cos(angle) * dist;
                float z = -3.0f + Mathf.Sin(angle) * dist;
                if (Mathf.Abs(z - VoxelWorldManager.EvaluateCreekCenterZ(x)) < 1.8f) z -= 2.6f;
                float y = VoxelWorldManager.EvaluateTerrainHeight(x, z) + 0.01f;
                var go = Instantiate(prefab, transform);
                go.name = $"Starter_{itemType}_{i}";
                go.transform.position = new Vector3(x, y, z);
                go.transform.rotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                foreach (var c in go.GetComponentsInChildren<Collider>())
                {
                    if (Application.isPlaying) Destroy(c);
                    else DestroyImmediate(c);
                }
                var col = go.AddComponent<SphereCollider>();
                col.radius = 0.18f;
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 0.7f;
                rb.isKinematic = false;
                var pickup = go.AddComponent<WorldPickupItem>();
                pickup.Initialize(itemType, 1);
            }
        }
        private void SpawnGroup(System.Random rng, List<Vector2> placed, GameObject prefab, int count, float minSpacing, float sinkDepth, float scaleMin, float scaleMax, bool choppable, string treeName, float hp, int woodCount, int biomeRule)
        {
            if (prefab == null || count <= 0) return;
            int attempts = 0;
            int spawned = 0;
            while (spawned < count && attempts < count * 24)
            {
                attempts++;
                float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float rNorm = Mathf.Sqrt((float)rng.NextDouble());
                float dist = Mathf.Lerp(7.2f, _spawnRadius, rNorm);
                float x = Mathf.Cos(angle) * dist;
                float z = Mathf.Sin(angle) * dist;
                if (biomeRule == 1 && x > 6f && z > -6f && z < 8f) continue;
                if (biomeRule == 2 && !(x > -6f && z > 10f && z < 32f) && rng.NextDouble() < 0.7) continue;
                if (biomeRule == 3 && !VoxelWorldManager.IsRockyRidgeZone(x, z) && rng.NextDouble() < 0.45) continue;
                if (VoxelWorldManager.IsClayQuarryZone(x, z) && biomeRule != 3) continue;
                if (Mathf.Sqrt(x * x + (z + 3.0f) * (z + 3.0f)) < 6.8f) continue;
                if (Mathf.Sqrt((x - 3.2f) * (x - 3.2f) + (z + 2.0f) * (z + 2.0f)) < 3.6f) continue;
                float creekDist = Mathf.Abs(z - VoxelWorldManager.EvaluateCreekCenterZ(x));
                if (creekDist < 2.4f) continue;
                var candidate = new Vector2(x, z);
                bool tooClose = false;
                for (int i = 0; i < placed.Count; i++)
                {
                    if ((placed[i] - candidate).sqrMagnitude < minSpacing * minSpacing)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;
                placed.Add(candidate);
                float y = VoxelWorldManager.EvaluateTerrainHeight(x, z) - sinkDepth;
                var go = Instantiate(prefab, transform);
                go.name = $"{prefab.name}_{spawned}";
                go.transform.position = new Vector3(x, y, z);
                go.transform.rotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                float s = Mathf.Lerp(scaleMin, scaleMax, (float)rng.NextDouble());
                go.transform.localScale = Vector3.one * s;
                if (choppable)
                {
                    var col = go.GetComponent<CapsuleCollider>();
                    if (col == null) col = go.AddComponent<CapsuleCollider>();
                    col.center = new Vector3(0f, 2.2f, 0f);
                    col.radius = biomeRule == 1 ? 0.36f : 0.28f;
                    col.height = 4.6f;
                    var tree = go.GetComponent<HarvestableTree>();
                    if (tree == null) tree = go.AddComponent<HarvestableTree>();
                    tree.Configure(treeName, hp, woodCount);
                }
                spawned++;
            }
        }
    }
}