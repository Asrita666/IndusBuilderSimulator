using System.Collections.Generic;
using UnityEngine;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.World
{
    public class ProceduralVegetationSpawner : MonoBehaviour
    {
        [SerializeField] private int _worldSeed = 2026;
        [SerializeField] private float _spawnRadius = 92f;
        [SerializeField] private int _palmCount = 68;
        [SerializeField] private int _bambooCount = 42;
        [SerializeField] private int _rockCount = 26;
        [SerializeField] private int _fernCount = 64;
        [SerializeField] private int _bushCount = 44;
        [SerializeField] private GameObject _palmPrefab;
        [SerializeField] private GameObject _bambooPrefab;
        [SerializeField] private GameObject _rockPrefab;
        [SerializeField] private GameObject _fernPrefab;
        [SerializeField] private GameObject _bushPrefab;
        public void ConfigurePrefabs(GameObject palm, GameObject bamboo, GameObject rock, GameObject fern, GameObject bush)
        {
            _palmPrefab = palm;
            _bambooPrefab = bamboo;
            _rockPrefab = rock;
            _fernPrefab = fern;
            _bushPrefab = bush;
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
            SpawnGroup(rng, placed, _palmPrefab, _palmCount, 4.6f, 0.48f, 0.92f, 1.38f, true, "Пальма", 100f, 3);
            SpawnGroup(rng, placed, _bambooPrefab, _bambooCount, 3.6f, 0.30f, 0.90f, 1.32f, true, "Бамбук", 65f, 4);
            SpawnGroup(rng, placed, _rockPrefab, _rockCount, 4.2f, 0.38f, 0.90f, 1.80f, false, string.Empty, 0f, 0);
            SpawnGroup(rng, placed, _fernPrefab, _fernCount, 1.6f, 0.14f, 0.85f, 1.35f, false, string.Empty, 0f, 0);
            SpawnGroup(rng, placed, _bushPrefab, _bushCount, 2.0f, 0.16f, 0.88f, 1.40f, false, string.Empty, 0f, 0);
        }
        private void SpawnGroup(System.Random rng, List<Vector2> placed, GameObject prefab, int count, float minSpacing, float sinkDepth, float scaleMin, float scaleMax, bool choppable, string treeName, float hp, int woodCount)
        {
            if (prefab == null || count <= 0) return;
            int attempts = 0;
            int spawned = 0;
            while (spawned < count && attempts < count * 18)
            {
                attempts++;
                float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float rNorm = Mathf.Sqrt((float)rng.NextDouble());
                float dist = Mathf.Lerp(6.2f, _spawnRadius, rNorm);
                float x = Mathf.Cos(angle) * dist;
                float z = Mathf.Sin(angle) * dist;
                if (Mathf.Sqrt(x * x + (z + 3.0f) * (z + 3.0f)) < 6.0f) continue;
                if (Mathf.Sqrt((x - 3.2f) * (x - 3.2f) + (z + 2.0f) * (z + 2.0f)) < 3.4f) continue;
                float creekDist = Mathf.Abs(z - VoxelWorldManager.EvaluateCreekCenterZ(x));
                if (creekDist < 2.35f) continue;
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
                    col.center = new Vector3(0f, 2.0f, 0f);
                    col.radius = 0.28f;
                    col.height = 4.2f;
                    var tree = go.GetComponent<HarvestableTree>();
                    if (tree == null) tree = go.AddComponent<HarvestableTree>();
                    tree.Configure(treeName, hp, woodCount);
                }
                spawned++;
            }
        }
    }
}