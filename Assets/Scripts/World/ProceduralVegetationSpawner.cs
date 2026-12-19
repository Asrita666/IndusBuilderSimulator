using System.Collections.Generic;
using UnityEngine;
using IndusBuilder.Inventory;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.World
{
    public class ProceduralVegetationSpawner : MonoBehaviour
    {
        [SerializeField] private VoxelWorldManager _voxelWorld;
        [SerializeField] private float _spawnRadius = 132f;
        [SerializeField] private int _palmCount = 72;
        [SerializeField] private int _jungleTreeCount = 68;
        [SerializeField] private int _bambooCount = 46;
        [SerializeField] private int _rockCount = 36;
        [SerializeField] private int _fernCount = 150;
        [SerializeField] private int _bushCount = 170;
        [SerializeField] private int _bushLargeCount = 95;
        [SerializeField] private GameObject _palmPrefab;
        [SerializeField] private GameObject _jungleTreePrefab;
        [SerializeField] private GameObject _bambooPrefab;
        [SerializeField] private GameObject _rockPrefab;
        [SerializeField] private GameObject _fernPrefab;
        [SerializeField] private GameObject _bushPrefab;
        [SerializeField] private GameObject _bushLargePrefab;
        [SerializeField] private GameObject _stickPickupPrefab;
        [SerializeField] private GameObject _stonePickupPrefab;
        [SerializeField] private GameObject _fiberPickupPrefab;
        [SerializeField] private GameObject _bambooPickupPrefab;
        [SerializeField] private GameObject _treeStumpPrefab;
        [SerializeField] private GameObject _palmStumpPrefab;
        [SerializeField] private GameObject _trunkCutCapPrefab;
        [SerializeField] private Texture2D _woodCutTexture;
        public void ConfigureWorld(VoxelWorldManager voxelWorld)
        {
            if (_voxelWorld != null) _voxelWorld.OnWorldRegenerated -= HandleWorldRegenerated;
            _voxelWorld = voxelWorld;
            if (_voxelWorld != null) _voxelWorld.OnWorldRegenerated += HandleWorldRegenerated;
        }
        public void ConfigurePrefabs(GameObject palm, GameObject jungleTree, GameObject bamboo, GameObject rock, GameObject fern, GameObject bush, GameObject bushLarge = null)
        {
            _palmPrefab = palm;
            _jungleTreePrefab = jungleTree;
            _bambooPrefab = bamboo;
            _rockPrefab = rock;
            _fernPrefab = fern;
            _bushPrefab = bush;
            _bushLargePrefab = bushLarge;
        }
        public void ConfigureStarterPickups(GameObject stick, GameObject stone, GameObject fiber, GameObject bambooLog)
        {
            _stickPickupPrefab = stick;
            _stonePickupPrefab = stone;
            _fiberPickupPrefab = fiber;
            _bambooPickupPrefab = bambooLog;
        }
        public void ConfigureTreeCutAssets(GameObject treeStump, GameObject palmStump, GameObject trunkCutCap, Texture2D woodCutTexture)
        {
            _treeStumpPrefab = treeStump;
            _palmStumpPrefab = palmStump;
            _trunkCutCapPrefab = trunkCutCap;
            _woodCutTexture = woodCutTexture;
        }
        private void OnEnable()
        {
            if (_voxelWorld == null) _voxelWorld = Object.FindAnyObjectByType<VoxelWorldManager>();
            if (_voxelWorld != null) _voxelWorld.OnWorldRegenerated += HandleWorldRegenerated;
        }
        private void OnDisable()
        {
            if (_voxelWorld != null) _voxelWorld.OnWorldRegenerated -= HandleWorldRegenerated;
        }
        private void HandleWorldRegenerated(int seed)
        {
            SpawnAll();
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
            int seed = _voxelWorld != null ? _voxelWorld.WorldSeed : VoxelWorldManager.ActiveWorldSeed;
            VoxelWorldManager.EnsureSeedData(seed);
            var rng = new System.Random(seed ^ 0x5A3C);
            var placed = new List<Vector2>();
            var treeAnchors = new List<Vector2>();
            SpawnGroup(rng, placed, treeAnchors, _palmPrefab, _palmCount, 5.2f, 0.45f, 0.90f, 1.32f, true, "Пальма", 125f, 3, 0, false);
            SpawnGroup(rng, placed, treeAnchors, _jungleTreePrefab, _jungleTreeCount, 6.2f, 0.50f, 0.88f, 1.28f, true, "Тропическое дерево", 160f, 4, 1, false);
            SpawnGroup(rng, placed, treeAnchors, _bambooPrefab, _bambooCount, 3.8f, 0.30f, 0.88f, 1.28f, true, "Бамбук", 65f, 4, 2, false);
            SpawnGroup(rng, placed, treeAnchors, _rockPrefab, _rockCount, 4.4f, 0.36f, 0.85f, 1.65f, false, string.Empty, 90f, 0, 3, false);
            SpawnGroup(rng, placed, treeAnchors, _bushLargePrefab, _bushLargeCount, 2.2f, 0.14f, 0.86f, 1.28f, false, string.Empty, 55f, 0, 0, true);
            SpawnGroup(rng, placed, treeAnchors, _bushPrefab, _bushCount, 1.45f, 0.12f, 0.84f, 1.32f, false, string.Empty, 40f, 0, 0, true);
            SpawnGroup(rng, placed, treeAnchors, _fernPrefab, _fernCount, 1.15f, 0.10f, 0.80f, 1.30f, false, string.Empty, 30f, 0, 0, true);
            SpawnStarterScatter(rng, _stickPickupPrefab, ItemType.Stick, 14, 2.4f, 10.5f);
            SpawnStarterScatter(rng, _stonePickupPrefab, ItemType.Stone, 12, 2.6f, 12.0f);
            SpawnStarterScatter(rng, _fiberPickupPrefab, ItemType.PlantFiber, 12, 2.4f, 11.5f);
            SpawnStarterScatter(rng, _bambooPickupPrefab, ItemType.BambooWood, 6, 3.8f, 13.5f);
        }
        private void SpawnStarterScatter(System.Random rng, GameObject prefab, ItemType itemType, int count, float minR, float maxR)
        {
            if (prefab == null || count <= 0) return;
            int placedCount = 0;
            int tries = 0;
            while (placedCount < count && tries < count * 16)
            {
                tries++;
                float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float dist = Mathf.Lerp(minR, maxR, (float)rng.NextDouble());
                float x = Mathf.Cos(angle) * dist;
                float z = -6.5f + Mathf.Sin(angle) * dist;
                float h = VoxelWorldManager.EvaluateTerrainHeight(x, z);
                if (h < VoxelWorldManager.WaterLevelY + 0.45f) continue;
                var go = Instantiate(prefab, transform);
                go.name = $"Starter_{itemType}_{placedCount}";
                go.transform.position = new Vector3(x, h + 0.01f, z);
                go.transform.rotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                foreach (var c in go.GetComponentsInChildren<Collider>())
                {
                    if (Application.isPlaying) Destroy(c);
                    else DestroyImmediate(c);
                }
                var col = go.AddComponent<BoxCollider>();
                col.size = new Vector3(0.32f, 0.16f, 0.32f);
                col.center = new Vector3(0f, 0.08f, 0f);
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 0.7f;
                rb.linearDamping = 1.8f;
                rb.angularDamping = 4.2f;
                rb.maxDepenetrationVelocity = 1.5f;
                rb.isKinematic = true;
                rb.useGravity = false;
                var pickup = go.AddComponent<WorldPickupItem>();
                pickup.Initialize(itemType, 1, true);
                placedCount++;
            }
        }
        private void SpawnGroup(System.Random rng, List<Vector2> placed, List<Vector2> treeAnchors, GameObject prefab, int count, float minSpacing, float sinkDepth, float scaleMin, float scaleMax, bool choppable, string treeName, float hp, int woodCount, int biomeRule, bool clusterNearTrees)
        {
            if (prefab == null || count <= 0) return;
            int attempts = 0;
            int spawned = 0;
            while (spawned < count && attempts < count * 30)
            {
                attempts++;
                float x;
                float z;
                if (clusterNearTrees && treeAnchors.Count > 0 && rng.NextDouble() < 0.62)
                {
                    Vector2 anchor = treeAnchors[rng.Next(treeAnchors.Count)];
                    float a = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                    float d = Mathf.Lerp(1.6f, 5.8f, (float)rng.NextDouble());
                    x = anchor.x + Mathf.Cos(a) * d;
                    z = anchor.y + Mathf.Sin(a) * d;
                }
                else
                {
                    float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                    float rNorm = Mathf.Sqrt((float)rng.NextDouble());
                    float minSpawnR = (!choppable && biomeRule == 0) ? 4.8f : 7.5f;
                    float dist = Mathf.Lerp(minSpawnR, _spawnRadius, rNorm);
                    x = Mathf.Cos(angle) * dist;
                    z = Mathf.Sin(angle) * dist;
                }
                if (biomeRule == 2 && z < 4f && rng.NextDouble() < 0.65) continue;
                if (biomeRule == 3 && !VoxelWorldManager.IsRockyRidgeZone(x, z) && rng.NextDouble() < 0.45) continue;
                if (VoxelWorldManager.IsClayQuarryZone(x, z) && biomeRule != 3) continue;
                float campClearR = (!choppable && biomeRule == 0) ? 4.2f : 6.8f;
                if (Mathf.Sqrt(x * x + (z + 6.5f) * (z + 6.5f)) < campClearR) continue;
                if (Mathf.Sqrt((x - 3.2f) * (x - 3.2f) + (z + 2.0f) * (z + 2.0f)) < 3.6f) continue;
                float h = VoxelWorldManager.EvaluateTerrainHeight(x, z);
                if (h < VoxelWorldManager.WaterLevelY + 0.35f) continue;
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
                if (choppable) treeAnchors.Add(candidate);
                float y = h - sinkDepth;
                var go = Instantiate(prefab, transform);
                go.name = $"{prefab.name}_{spawned}";
                go.transform.position = new Vector3(x, y, z);
                go.transform.rotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                float s = Mathf.Lerp(scaleMin, scaleMax, (float)rng.NextDouble());
                go.transform.localScale = Vector3.one * s;
                if (choppable)
                {
                    if (biomeRule == 2)
                    {
                        var col = go.GetComponent<CapsuleCollider>();
                        if (col == null) col = go.AddComponent<CapsuleCollider>();
                        col.center = new Vector3(0f, 2.8f, 0f);
                        col.radius = 0.52f;
                        col.height = 5.8f;
                        AttachTrunkMeshCollider(go, "BambooStalks");
                    }
                    else
                    {
                        var oldCap = go.GetComponent<CapsuleCollider>();
                        if (oldCap != null)
                        {
                            if (Application.isPlaying) Destroy(oldCap);
                            else DestroyImmediate(oldCap);
                        }
                        bool ok = AttachTrunkMeshCollider(go, "Trunk");
                        if (!ok)
                        {
                            var col = go.AddComponent<CapsuleCollider>();
                            col.center = new Vector3(0f, 3.2f, 0f);
                            col.radius = biomeRule == 1 ? 0.42f : 0.30f;
                            col.height = 6.6f;
                        }
                    }
                    var tree = go.GetComponent<HarvestableTree>();
                    if (tree == null) tree = go.AddComponent<HarvestableTree>();
                    TreeResourceKind kind = biomeRule == 2 ? TreeResourceKind.BambooClump : (biomeRule == 0 ? TreeResourceKind.PalmTree : TreeResourceKind.TimberTree);
                    tree.Configure(treeName, hp, woodCount, kind);
                    tree.ConfigureCutAssets(_treeStumpPrefab, _palmStumpPrefab, _trunkCutCapPrefab, _woodCutTexture);
                }
                else
                {
                    var col = go.GetComponent<SphereCollider>();
                    if (col == null) col = go.AddComponent<SphereCollider>();
                    col.center = new Vector3(0f, 0.45f, 0f);
                    col.radius = biomeRule == 3 ? 0.72f : 0.56f;
                    var node = go.GetComponent<HarvestableResourceNode>();
                    if (node == null) node = go.AddComponent<HarvestableResourceNode>();
                    ResourceNodeKind nk = biomeRule == 3 ? ResourceNodeKind.Boulder : (prefab.name.Contains("fern") ? ResourceNodeKind.Fern : ResourceNodeKind.Bush);
                    node.Configure(nk, hp);
                }
                spawned++;
            }
        }
        private static bool AttachTrunkMeshCollider(GameObject root, string nameFilter)
        {
            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i].sharedMesh == null) continue;
                if (!filters[i].gameObject.name.Contains(nameFilter)) continue;
                var mc = filters[i].gameObject.GetComponent<MeshCollider>();
                if (mc == null) mc = filters[i].gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = filters[i].sharedMesh;
                mc.convex = false;
                return true;
            }
            return false;
        }
    }
}
