using System.Collections.Generic;
using UnityEngine;
using IndusBuilder.Inventory;
using IndusBuilder.Player;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.World
{
    public class ProceduralVegetationSpawner : MonoBehaviour
    {
        public const float SectorSize = 32f;
        public const int DetailSectorRadius = 4;
        [SerializeField] private int _skylineSectorRadius = 10;
        [SerializeField] private float _densityScale = 1.0f;
        private sealed class SectorRecord
        {
            public GameObject Root;
            public GameObject DetailRoot;
            public bool HasDetail;
            public int DetailSeed;
            public List<Vector2> Placed;
            public bool RockyBiome;
            public bool SandyBiome;
            public bool BambooBiome;
            public WorldBiomeType Biome;
            public int TreeCount;
        }
        [SerializeField] private VoxelWorldManager _voxelWorld;
        [SerializeField] private GameObject _palmPrefab;
        [SerializeField] private GameObject _jungleTreePrefab;
        [SerializeField] private GameObject _taigaSprucePrefab;
        [SerializeField] private GameObject _taigaPinePrefab;
        [SerializeField] private GameObject _desertCactusPrefab;
        [SerializeField] private GameObject _desertScrubPrefab;
        [SerializeField] private GameObject _bambooPrefab;
        [SerializeField] private GameObject _rockPrefab;
        [SerializeField] private GameObject _stoneOrePrefab;
        [SerializeField] private GameObject _ironOrePrefab;
        [SerializeField] private GameObject _sulfurOrePrefab;
        [SerializeField] private GameObject _fernPrefab;
        [SerializeField] private GameObject _bushPrefab;
        [SerializeField] private GameObject _bushLargePrefab;
        [SerializeField] private GameObject _stickPickupPrefab;
        [SerializeField] private GameObject _stonePickupPrefab;
        [SerializeField] private GameObject _fiberPickupPrefab;
        [SerializeField] private GameObject _bambooPickupPrefab;
        [SerializeField] private GameObject _flintPickupPrefab;
        [SerializeField] private GameObject _resinPickupPrefab;
        [SerializeField] private GameObject _strawPickupPrefab;
        [SerializeField] private GameObject _limestonePickupPrefab;
        [SerializeField] private GameObject _coconutPickupPrefab;
        [SerializeField] private GameObject _berryPickupPrefab;
        [SerializeField] private GameObject _mushroomPickupPrefab;
        [SerializeField] private GameObject _treeStumpPrefab;
        [SerializeField] private GameObject _palmStumpPrefab;
        [SerializeField] private GameObject _trunkCutCapPrefab;
        [SerializeField] private Texture2D _woodCutTexture;
        private readonly Dictionary<Vector2Int, SectorRecord> _loadedSectors = new Dictionary<Vector2Int, SectorRecord>();
        private readonly HashSet<ulong> _consumedNodes = new HashSet<ulong>();
        private readonly List<Vector2Int> _unloadBuf = new List<Vector2Int>();
        private readonly List<Vector2Int> _loadBuf = new List<Vector2Int>();
        private Transform _streamAnchor;
        private GameObject _starterRoot;
        public int LoadedSectorCount => _loadedSectors.Count;
        public int ConsumedNodeCount => _consumedNodes.Count;
        public List<ulong> ExportConsumedNodes()
        {
            return new List<ulong>(_consumedNodes);
        }
        public void ImportConsumedNodes(List<ulong> ids)
        {
            _consumedNodes.Clear();
            if (ids != null)
            {
                for (int i = 0; i < ids.Count; i++) _consumedNodes.Add(ids[i]);
            }
            foreach (var kv in _loadedSectors)
            {
                if (kv.Value != null && kv.Value.Root != null)
                {
                    if (Application.isPlaying) Destroy(kv.Value.Root);
                    else DestroyImmediate(kv.Value.Root);
                }
            }
            _loadedSectors.Clear();
            ResolveAnchor();
            Vector3 p = _streamAnchor != null ? _streamAnchor.position : new Vector3(0f, 0f, -6.5f);
            ForceStreamAround(p, Mathf.Min(_skylineSectorRadius, 6));
        }
        public int SkylineSectorRadius => _skylineSectorRadius;
        private int UnloadRadius => _skylineSectorRadius + 2;
        public void SetSkylineRadius(int radius)
        {
            _skylineSectorRadius = Mathf.Clamp(radius, 5, 13);
        }
        public void SetDensityScale(float scale)
        {
            _densityScale = Mathf.Clamp(scale, 0.5f, 1.5f);
        }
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
        public void ConfigureE1Pickups(GameObject flint, GameObject resin, GameObject straw, GameObject limestone)
        {
            _flintPickupPrefab = flint;
            _resinPickupPrefab = resin;
            _strawPickupPrefab = straw;
            _limestonePickupPrefab = limestone;
        }
        public void ConfigureTreeCutAssets(GameObject treeStump, GameObject palmStump, GameObject trunkCutCap, Texture2D woodCutTexture)
        {
            _treeStumpPrefab = treeStump;
            _palmStumpPrefab = palmStump;
            _trunkCutCapPrefab = trunkCutCap;
            _woodCutTexture = woodCutTexture;
        }
        public void ConfigureBiomePrefabs(GameObject spruce, GameObject pine, GameObject cactus, GameObject desertScrub)
        {
            _taigaSprucePrefab = spruce;
            _taigaPinePrefab = pine;
            _desertCactusPrefab = cactus;
            _desertScrubPrefab = desertScrub;
        }
        public void ConfigureForagingPrefabs(GameObject coconut, GameObject berry, GameObject mushroom)
        {
            _coconutPickupPrefab = coconut;
            _berryPickupPrefab = berry;
            _mushroomPickupPrefab = mushroom;
        }
        public void ConfigureOrePrefabs(GameObject stoneOre, GameObject ironOre, GameObject sulfurOre)
        {
            _stoneOrePrefab = stoneOre;
            _ironOrePrefab = ironOre;
            _sulfurOrePrefab = sulfurOre;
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
            if (_loadedSectors.Count == 0) SpawnAll();
        }
        private void Update()
        {
            if (!Application.isPlaying) return;
            ResolveAnchor();
            Vector3 pos = _streamAnchor != null ? _streamAnchor.position : new Vector3(0f, 0f, -6.5f);
            StreamAround(pos, _skylineSectorRadius, 6);
        }
        private void ResolveAnchor()
        {
            if (_streamAnchor != null && _streamAnchor.gameObject.activeInHierarchy) return;
            var dpc = Object.FindAnyObjectByType<DesktopPlayerController>();
            if (dpc != null && dpc.gameObject.activeInHierarchy)
            {
                _streamAnchor = dpc.transform;
                return;
            }
            if (Camera.main != null) _streamAnchor = Camera.main.transform;
        }
        public void SpawnAll()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var c = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
            _loadedSectors.Clear();
            _consumedNodes.Clear();
            _starterRoot = null;
            int seed = _voxelWorld != null ? _voxelWorld.WorldSeed : VoxelWorldManager.ActiveWorldSeed;
            int size = _voxelWorld != null ? _voxelWorld.IslandSize : VoxelWorldManager.ActiveIslandSize;
            VoxelWorldManager.EnsureSeedData(seed, size);
            ResolveAnchor();
            var rng = new System.Random(seed ^ 0x5A3C);
            _starterRoot = new GameObject("StarterScatter");
            _starterRoot.transform.SetParent(transform, false);
            SpawnStarterScatter(rng, _stickPickupPrefab, ItemType.Stick, 6, 2.6f, 10.5f, 1);
            SpawnStarterScatter(rng, _stonePickupPrefab, ItemType.Stone, 5, 2.8f, 12.0f, 2);
            SpawnStarterScatter(rng, _fiberPickupPrefab, ItemType.PlantFiber, 6, 2.6f, 11.5f, 3);
            SpawnStarterScatter(rng, _bambooPickupPrefab, ItemType.BambooWood, 2, 4.0f, 13.5f, 4);
            ForceStreamAround(new Vector3(0f, 0f, -6.5f), Mathf.Min(_skylineSectorRadius, 6));
        }
        public void ForceStreamAround(Vector3 pos, int radius = -1)
        {
            StreamAround(pos, radius > 0 ? radius : _skylineSectorRadius, 2048);
        }
        private void StreamAround(Vector3 pos, int loadRadius, int maxNewPerFrame)
        {
            int sx = Mathf.FloorToInt(pos.x / SectorSize);
            int sz = Mathf.FloorToInt(pos.z / SectorSize);
            int unloadR = Mathf.Max(UnloadRadius, loadRadius + 2);
            _unloadBuf.Clear();
            foreach (var kv in _loadedSectors)
            {
                if (Mathf.Abs(kv.Key.x - sx) > unloadR || Mathf.Abs(kv.Key.y - sz) > unloadR)
                {
                    _unloadBuf.Add(kv.Key);
                }
            }
            for (int i = 0; i < _unloadBuf.Count; i++)
            {
                var key = _unloadBuf[i];
                var rec = _loadedSectors[key];
                if (rec != null && rec.Root != null)
                {
                    if (Application.isPlaying) Destroy(rec.Root);
                    else DestroyImmediate(rec.Root);
                }
                _loadedSectors.Remove(key);
            }
            foreach (var kv in _loadedSectors)
            {
                var rec = kv.Value;
                if (rec == null || rec.Root == null) continue;
                int cheb = Mathf.Max(Mathf.Abs(kv.Key.x - sx), Mathf.Abs(kv.Key.y - sz));
                if (rec.HasDetail && cheb > DetailSectorRadius + 1)
                {
                    if (rec.DetailRoot != null)
                    {
                        if (Application.isPlaying) Destroy(rec.DetailRoot);
                        else DestroyImmediate(rec.DetailRoot);
                    }
                    rec.DetailRoot = null;
                    rec.HasDetail = false;
                }
                else if (!rec.HasDetail && cheb <= DetailSectorRadius)
                {
                    PopulateSectorDetail(kv.Key, rec);
                }
            }
            _loadBuf.Clear();
            for (int dz = -loadRadius; dz <= loadRadius; dz++)
            {
                for (int dx = -loadRadius; dx <= loadRadius; dx++)
                {
                    var key = new Vector2Int(sx + dx, sz + dz);
                    if (!_loadedSectors.ContainsKey(key)) _loadBuf.Add(key);
                }
            }
            if (_loadBuf.Count == 0) return;
            _loadBuf.Sort((a, b) =>
            {
                int da = (a.x - sx) * (a.x - sx) + (a.y - sz) * (a.y - sz);
                int db = (b.x - sx) * (b.x - sx) + (b.y - sz) * (b.y - sz);
                return da.CompareTo(db);
            });
            int count = Mathf.Min(maxNewPerFrame, _loadBuf.Count);
            for (int i = 0; i < count; i++)
            {
                var key = _loadBuf[i];
                int cheb = Mathf.Max(Mathf.Abs(key.x - sx), Mathf.Abs(key.y - sz));
                SpawnSector(key, cheb <= DetailSectorRadius);
            }
        }
        private static int HashSector(int seed, int sx, int sz)
        {
            unchecked
            {
                int h = seed;
                h = h * 397 ^ sx * 73856093;
                h = h * 397 ^ sz * 19349663;
                return h;
            }
        }
        private static ulong MakeNodeId(int sx, int sz, int groupIdx, int itemIdx)
        {
            ulong ux = (uint)(sx + 32768);
            ulong uz = (uint)(sz + 32768);
            return (ux << 44) | (uz << 24) | ((ulong)(groupIdx & 0xFF) << 16) | (uint)(itemIdx & 0xFFFF);
        }
        private void SpawnSector(Vector2Int sec, bool withDetail)
        {
            float baseX = sec.x * SectorSize;
            float baseZ = sec.y * SectorSize;
            float midX = baseX + SectorSize * 0.5f;
            float midZ = baseZ + SectorSize * 0.5f;
            float maxSampleH = VoxelWorldManager.EvaluateTerrainHeight(midX, midZ);
            maxSampleH = Mathf.Max(maxSampleH, VoxelWorldManager.EvaluateTerrainHeight(baseX + 4f, baseZ + 4f));
            maxSampleH = Mathf.Max(maxSampleH, VoxelWorldManager.EvaluateTerrainHeight(baseX + SectorSize - 4f, baseZ + 4f));
            maxSampleH = Mathf.Max(maxSampleH, VoxelWorldManager.EvaluateTerrainHeight(baseX + 4f, baseZ + SectorSize - 4f));
            maxSampleH = Mathf.Max(maxSampleH, VoxelWorldManager.EvaluateTerrainHeight(baseX + SectorSize - 4f, baseZ + SectorSize - 4f));
            if (maxSampleH < VoxelWorldManager.WaterLevelY + 0.15f)
            {
                _loadedSectors[sec] = new SectorRecord();
                return;
            }
            var root = new GameObject($"Sector_{sec.x}_{sec.y}");
            root.transform.SetParent(transform, false);
            int seed = _voxelWorld != null ? _voxelWorld.WorldSeed : VoxelWorldManager.ActiveWorldSeed;
            var rng = new System.Random(HashSector(seed, sec.x, sec.y));
            var placed = new List<Vector2>();
            WorldBiomeType biome = VoxelWorldManager.GetBiomeAt(midX, midZ);
            bool bambooBiome = biome == WorldBiomeType.Jungle && VoxelWorldManager.IsBambooBiome(midX, midZ);
            bool rockyBiome = VoxelWorldManager.IsRockyRidgeZone(midX, midZ);
            bool sandyBiome = VoxelWorldManager.IsSandyZone(midX, midZ);
            int totalTrees = 0;
            if (biome == WorldBiomeType.Desert)
            {
                int cacti = Mathf.Max(1, Mathf.RoundToInt(rng.Next(2, 6) * _densityScale));
                int rocks = rng.Next(1, 3);
                SpawnSectorGroup(root.transform, sec, 0, rng, placed, _desertCactusPrefab, cacti, 4.4f, 0.14f, 0.85f, 1.38f, false, string.Empty, 45f, 0, 0);
                SpawnSectorGroup(root.transform, sec, 3, rng, placed, _rockPrefab, rocks, 3.8f, 0.36f, 0.85f, 1.65f, false, string.Empty, 110f, 0, 3);
                SpawnSectorGroup(root.transform, sec, 30, rng, placed, _stoneOrePrefab, rng.Next(1, 3), 4.2f, 0.12f, 0.90f, 1.25f, false, string.Empty, 160f, 0, 4);
                SpawnSectorGroup(root.transform, sec, 32, rng, placed, _sulfurOrePrefab, rng.Next(1, 3), 4.4f, 0.12f, 0.92f, 1.28f, false, string.Empty, 190f, 0, 6);
                SpawnSectorGroup(root.transform, sec, 31, rng, placed, _ironOrePrefab, rng.Next(0, 2), 4.4f, 0.12f, 0.90f, 1.22f, false, string.Empty, 200f, 0, 5);
            }
            else if (biome == WorldBiomeType.Taiga)
            {
                int spruces = Mathf.Max(4, Mathf.RoundToInt(rng.Next(6, 11) * _densityScale));
                int pines = Mathf.Max(3, Mathf.RoundToInt(rng.Next(4, 8) * _densityScale));
                int rocks = rockyBiome ? rng.Next(2, 4) : rng.Next(1, 2);
                SpawnSectorGroup(root.transform, sec, 0, rng, placed, _taigaSprucePrefab != null ? _taigaSprucePrefab : _jungleTreePrefab, spruces, 2.8f, 0.45f, 0.90f, 1.36f, true, "Таёжная ель", 240f, 5, 1);
                SpawnSectorGroup(root.transform, sec, 1, rng, placed, _taigaPinePrefab != null ? _taigaPinePrefab : _jungleTreePrefab, pines, 3.0f, 0.45f, 0.90f, 1.34f, true, "Сосна", 240f, 5, 1);
                SpawnSectorGroup(root.transform, sec, 3, rng, placed, _rockPrefab, rocks, 3.6f, 0.36f, 0.85f, 1.65f, false, string.Empty, 115f, 0, 3);
                SpawnSectorGroup(root.transform, sec, 30, rng, placed, _stoneOrePrefab, rng.Next(1, 3), 4.2f, 0.12f, 0.92f, 1.28f, false, string.Empty, 165f, 0, 4);
                SpawnSectorGroup(root.transform, sec, 31, rng, placed, _ironOrePrefab, rng.Next(1, 3), 4.4f, 0.12f, 0.92f, 1.30f, false, string.Empty, 210f, 0, 5);
                SpawnSectorGroup(root.transform, sec, 32, rng, placed, _sulfurOrePrefab, rng.Next(0, 2), 4.4f, 0.12f, 0.90f, 1.22f, false, string.Empty, 190f, 0, 6);
                totalTrees = spruces + pines;
            }
            else
            {
                int palms = Mathf.Max(1, Mathf.RoundToInt((sandyBiome ? rng.Next(4, 7) : rng.Next(2, 5)) * _densityScale));
                int trees = Mathf.Max(1, Mathf.RoundToInt(((sandyBiome || rockyBiome) ? rng.Next(1, 3) : rng.Next(3, 6)) * _densityScale));
                int bamboo = Mathf.RoundToInt((bambooBiome ? rng.Next(5, 9) : rng.Next(0, 2)) * _densityScale);
                int rocks = rockyBiome ? rng.Next(2, 4) : rng.Next(0, 2);
                SpawnSectorGroup(root.transform, sec, 0, rng, placed, _palmPrefab, palms, 4.6f, 0.45f, 0.90f, 1.32f, true, "Пальма", 165f, 3, 0);
                SpawnSectorGroup(root.transform, sec, 1, rng, placed, _jungleTreePrefab, trees, 5.4f, 0.50f, 0.88f, 1.28f, true, "Тропическое дерево", 220f, 4, 1);
                SpawnSectorGroup(root.transform, sec, 2, rng, placed, _bambooPrefab, bamboo, 3.2f, 0.30f, 0.88f, 1.28f, true, "Бамбук", 65f, 4, 2);
                SpawnSectorGroup(root.transform, sec, 3, rng, placed, _rockPrefab, rocks, 3.8f, 0.36f, 0.85f, 1.65f, false, string.Empty, 110f, 0, 3);
                SpawnSectorGroup(root.transform, sec, 30, rng, placed, _stoneOrePrefab, rng.Next(1, 2), 4.4f, 0.12f, 0.90f, 1.25f, false, string.Empty, 160f, 0, 4);
                SpawnSectorGroup(root.transform, sec, 31, rng, placed, _ironOrePrefab, rockyBiome ? 1 : (rng.Next(0, 2)), 4.6f, 0.12f, 0.90f, 1.22f, false, string.Empty, 200f, 0, 5);
                SpawnSectorGroup(root.transform, sec, 32, rng, placed, _sulfurOrePrefab, rng.Next(0, 2), 4.6f, 0.12f, 0.90f, 1.22f, false, string.Empty, 190f, 0, 6);
                totalTrees = trees;
            }
            var rec = new SectorRecord
            {
                Root = root,
                DetailSeed = rng.Next(),
                Placed = placed,
                RockyBiome = rockyBiome,
                SandyBiome = sandyBiome,
                BambooBiome = bambooBiome,
                Biome = biome,
                TreeCount = totalTrees
            };
            _loadedSectors[sec] = rec;
            if (withDetail) PopulateSectorDetail(sec, rec);
        }
        private void PopulateSectorDetail(Vector2Int sec, SectorRecord rec)
        {
            if (rec == null || rec.Root == null || rec.HasDetail) return;
            var detailGo = new GameObject("Detail");
            detailGo.transform.SetParent(rec.Root.transform, false);
            rec.DetailRoot = detailGo;
            rec.HasDetail = true;
            var rng = new System.Random(rec.DetailSeed);
            var placed = new List<Vector2>(rec.Placed);
            if (rec.Biome == WorldBiomeType.Desert)
            {
                int scrub = rng.Next(3, 7);
                SpawnSectorGroup(detailGo.transform, sec, 4, rng, placed, _desertScrubPrefab != null ? _desertScrubPrefab : _bushPrefab, scrub, 2.0f, 0.08f, 0.82f, 1.32f, false, string.Empty, 35f, 0, 0);
                SpawnSectorPickup(detailGo.transform, sec, 10, rng, _stickPickupPrefab, ItemType.Stick, 1);
                SpawnSectorPickup(detailGo.transform, sec, 11, rng, _stonePickupPrefab, ItemType.Stone, 1);
                SpawnSectorPickup(detailGo.transform, sec, 14, rng, _limestonePickupPrefab, ItemType.Limestone, 1);
                SpawnSectorPickup(detailGo.transform, sec, 15, rng, _flintPickupPrefab, ItemType.Flint, 1);
                SpawnSectorPickup(detailGo.transform, sec, 16, rng, _strawPickupPrefab, ItemType.Straw, 1);
                return;
            }
            if (rec.Biome == WorldBiomeType.Taiga)
            {
                int tBushes = rng.Next(2, 5);
                int tFerns = rng.Next(4, 8);
                SpawnSectorGroup(detailGo.transform, sec, 5, rng, placed, _bushPrefab, tBushes, 1.65f, 0.12f, 0.84f, 1.25f, false, string.Empty, 40f, 0, 0);
                SpawnSectorGroup(detailGo.transform, sec, 6, rng, placed, _fernPrefab, tFerns, 1.20f, 0.10f, 0.82f, 1.30f, false, string.Empty, 30f, 0, 0);
                SpawnSectorPickup(detailGo.transform, sec, 10, rng, _stickPickupPrefab, ItemType.Stick, 1);
                SpawnSectorPickup(detailGo.transform, sec, 11, rng, _stonePickupPrefab, ItemType.Stone, 1);
                SpawnSectorPickup(detailGo.transform, sec, 12, rng, _fiberPickupPrefab, ItemType.PlantFiber, 1);
                SpawnSectorPickup(detailGo.transform, sec, 17, rng, _resinPickupPrefab, ItemType.TreeResin, 1);
                SpawnSectorPickup(detailGo.transform, sec, 20, rng, _mushroomPickupPrefab, ItemType.ForestMushroom, 1);
                return;
            }
            int largeBushes = rng.Next(2, 5);
            int bushes = rng.Next(3, 6);
            int ferns = rng.Next(3, 6);
            SpawnSectorGroup(detailGo.transform, sec, 4, rng, placed, _bushLargePrefab, largeBushes, 2.2f, 0.14f, 0.86f, 1.28f, false, string.Empty, 55f, 0, 0);
            SpawnSectorGroup(detailGo.transform, sec, 5, rng, placed, _bushPrefab, bushes, 1.45f, 0.12f, 0.84f, 1.32f, false, string.Empty, 40f, 0, 0);
            SpawnSectorGroup(detailGo.transform, sec, 6, rng, placed, _fernPrefab, ferns, 1.15f, 0.10f, 0.80f, 1.30f, false, string.Empty, 30f, 0, 0);
            SpawnSectorPickup(detailGo.transform, sec, 10, rng, _stickPickupPrefab, ItemType.Stick, 1);
            SpawnSectorPickup(detailGo.transform, sec, 11, rng, _stonePickupPrefab, ItemType.Stone, 1);
            SpawnSectorPickup(detailGo.transform, sec, 12, rng, _fiberPickupPrefab, ItemType.PlantFiber, 1);
            if (rec.BambooBiome) SpawnSectorPickup(detailGo.transform, sec, 13, rng, _bambooPickupPrefab, ItemType.BambooWood, 1);
            if (rec.RockyBiome) SpawnSectorPickup(detailGo.transform, sec, 14, rng, _limestonePickupPrefab, ItemType.Limestone, 1);
            if (rec.SandyBiome || rec.RockyBiome) SpawnSectorPickup(detailGo.transform, sec, 15, rng, _flintPickupPrefab, ItemType.Flint, 1);
            if (!rec.RockyBiome) SpawnSectorPickup(detailGo.transform, sec, 16, rng, _strawPickupPrefab, ItemType.Straw, 1);
            if (rec.TreeCount >= 3) SpawnSectorPickup(detailGo.transform, sec, 17, rng, _resinPickupPrefab, ItemType.TreeResin, 1);
            SpawnSectorPickup(detailGo.transform, sec, 18, rng, _coconutPickupPrefab, ItemType.Coconut, 1);
            SpawnSectorPickup(detailGo.transform, sec, 19, rng, _berryPickupPrefab, ItemType.TropicalBerry, 1);
            SpawnSectorPickup(detailGo.transform, sec, 20, rng, _mushroomPickupPrefab, ItemType.ForestMushroom, 1);
        }
        private void SpawnSectorGroup(Transform parent, Vector2Int sec, int groupIdx, System.Random rng, List<Vector2> placed, GameObject prefab, int count, float minSpacing, float sinkDepth, float scaleMin, float scaleMax, bool choppable, string treeName, float hp, int woodCount, int biomeRule)
        {
            if (prefab == null || count <= 0) return;
            float baseX = sec.x * SectorSize;
            float baseZ = sec.y * SectorSize;
            for (int idx = 0; idx < count; idx++)
            {
                float x = baseX + Mathf.Lerp(1.2f, SectorSize - 1.2f, (float)rng.NextDouble());
                float z = baseZ + Mathf.Lerp(1.2f, SectorSize - 1.2f, (float)rng.NextDouble());
                float rotY = (float)(rng.NextDouble() * 360.0);
                float scale = Mathf.Lerp(scaleMin, scaleMax, (float)rng.NextDouble());
                if (VoxelWorldManager.IsClayQuarryZone(x, z) && biomeRule < 3) continue;
                float campClearR = (!choppable && biomeRule == 0) ? 4.2f : 6.8f;
                if (Mathf.Sqrt(x * x + (z + 6.5f) * (z + 6.5f)) < campClearR) continue;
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
                ulong nid = MakeNodeId(sec.x, sec.y, groupIdx, idx);
                if (_consumedNodes.Contains(nid)) continue;
                var go = Instantiate(prefab, parent);
                go.name = $"{prefab.name}_{sec.x}_{sec.y}_{idx}";
                go.transform.position = new Vector3(x, h - sinkDepth, z);
                go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
                go.transform.localScale = Vector3.one * scale;
                if (choppable)
                {
                    if (biomeRule == 2)
                    {
                        var col = go.GetComponent<CapsuleCollider>();
                        if (col == null) col = go.AddComponent<CapsuleCollider>();
                        col.center = new Vector3(0f, 2.6f, 0f);
                        col.radius = 0.36f;
                        col.height = 5.2f;
                    }
                    else
                    {
                        var oldCap = go.GetComponent<CapsuleCollider>();
                        if (oldCap != null)
                        {
                            if (Application.isPlaying) Destroy(oldCap);
                            else DestroyImmediate(oldCap);
                        }
                        if (!AttachTrunkMeshCollider(go, "Trunk"))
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
                    tree.OnConsumed = () => _consumedNodes.Add(nid);
                }
                else
                {
                    var col = go.GetComponent<SphereCollider>();
                    if (col == null) col = go.AddComponent<SphereCollider>();
                    col.center = new Vector3(0f, biomeRule >= 4 ? 0.52f : 0.45f, 0f);
                    col.radius = biomeRule >= 4 ? 0.84f : (biomeRule == 3 ? 0.72f : 0.56f);
                    var node = go.GetComponent<HarvestableResourceNode>();
                    if (node == null) node = go.AddComponent<HarvestableResourceNode>();
                    ResourceNodeKind nk = biomeRule switch
                    {
                        4 => ResourceNodeKind.StoneOre,
                        5 => ResourceNodeKind.IronOre,
                        6 => ResourceNodeKind.SulfurOre,
                        3 => ResourceNodeKind.Boulder,
                        _ => prefab.name.Contains("fern") ? ResourceNodeKind.Fern : ResourceNodeKind.Bush
                    };
                    node.Configure(nk, hp);
                    node.OnConsumed = () => _consumedNodes.Add(nid);
                }
            }
        }
        private void SpawnSectorPickup(Transform parent, Vector2Int sec, int groupIdx, System.Random rng, GameObject prefab, ItemType itemType, int count)
        {
            if (prefab == null || count <= 0) return;
            float baseX = sec.x * SectorSize;
            float baseZ = sec.y * SectorSize;
            for (int idx = 0; idx < count; idx++)
            {
                float x = baseX + Mathf.Lerp(1.6f, SectorSize - 1.6f, (float)rng.NextDouble());
                float z = baseZ + Mathf.Lerp(1.6f, SectorSize - 1.6f, (float)rng.NextDouble());
                float rotY = (float)(rng.NextDouble() * 360.0);
                float h = VoxelWorldManager.EvaluateTerrainHeight(x, z);
                if (h < VoxelWorldManager.WaterLevelY + 0.40f) continue;
                ulong nid = MakeNodeId(sec.x, sec.y, groupIdx, idx);
                if (_consumedNodes.Contains(nid)) continue;
                CreateSettledPickup(parent, prefab, itemType, new Vector3(x, h + 0.01f, z), rotY, $"Wild_{itemType}_{sec.x}_{sec.y}_{idx}", nid);
            }
        }
        private void SpawnStarterScatter(System.Random rng, GameObject prefab, ItemType itemType, int count, float minR, float maxR, int groupIdx)
        {
            if (prefab == null || count <= 0 || _starterRoot == null) return;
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
                float rotY = (float)(rng.NextDouble() * 360.0);
                ulong nid = MakeNodeId(999, 999, groupIdx, placedCount);
                CreateSettledPickup(_starterRoot.transform, prefab, itemType, new Vector3(x, h + 0.01f, z), rotY, $"Starter_{itemType}_{placedCount}", nid);
                placedCount++;
            }
        }
        private void CreateSettledPickup(Transform parent, GameObject prefab, ItemType itemType, Vector3 pos, float rotY, string goName, ulong nodeId)
        {
            var go = Instantiate(prefab, parent);
            go.name = goName;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            foreach (var c in go.GetComponentsInChildren<Collider>())
            {
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
            WorldPickupItem.AlignPickupVisualAndCollider(go, itemType);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.7f;
            rb.linearDamping = 1.8f;
            rb.angularDamping = 4.2f;
            rb.maxDepenetrationVelocity = 1.5f;
            rb.isKinematic = true;
            rb.useGravity = false;
            var pickup = go.AddComponent<WorldPickupItem>();
            pickup.Initialize(itemType, 1, true);
            pickup.OnConsumed = () => _consumedNodes.Add(nodeId);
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
