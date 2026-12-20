using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using IndusBuilder.Building;
using IndusBuilder.Core;
using IndusBuilder.Inventory;
using IndusBuilder.Player;
using IndusBuilder.UI;
using IndusBuilder.VoxelWorld;
using IndusBuilder.World;

namespace IndusBuilder.Core
{
    [Serializable]
    public class SavedChunkEntry
    {
        public int Cx;
        public int Cy;
        public int Cz;
        public float[] Densities;
        public byte[] Materials;
    }
    [Serializable]
    public class SavedSlotEntry
    {
        public int Container;
        public int Index;
        public int Item;
        public int Count;
        public float Fill01;
        public float Durability;
    }
    [Serializable]
    public class SavedPieceEntry
    {
        public int Category;
        public int ItemType;
        public float Px;
        public float Py;
        public float Pz;
        public float Rx;
        public float Ry;
        public float Rz;
        public float Rw;
        public int CureState;
        public int FillSteps;
        public float Timer;
        public bool BoolFlag;
        public int KilnMode;
        public float KilnTimer;
        public int KilnReadyItem;
        public int KilnReadyCount;
        public float CookTimer;
        public int CookReadyItem;
        public float CharcoalTimer;
        public List<SavedSlotEntry> ChestItems = new List<SavedSlotEntry>();
    }
    [Serializable]
    public class SavedWorldData
    {
        public int Version = 2;
        public string SaveName;
        public string SavedAtIso;
        public float SurvivalSeconds;
        public int DeathCount;
        public float JugWater;
        public int Seed;
        public int IslandSize;
        public float TimeOfDay;
        public float PlayerX;
        public float PlayerY;
        public float PlayerZ;
        public float PlayerYaw;
        public float Health;
        public float Hunger;
        public float Thirst;
        public float BodyTemp;
        public bool HasRespawn;
        public float RespawnX;
        public float RespawnY;
        public float RespawnZ;
        public List<string> ConsumedNodes = new List<string>();
        public List<SavedChunkEntry> Chunks = new List<SavedChunkEntry>();
        public List<SavedSlotEntry> Slots = new List<SavedSlotEntry>();
        public List<SavedPieceEntry> Pieces = new List<SavedPieceEntry>();
        public List<SavedFrameNodeData> FrameNodes = new List<SavedFrameNodeData>();
        public List<SavedFrameBeamData> FrameBeams = new List<SavedFrameBeamData>();
        public List<SavedFrameFaceData> FrameFaces = new List<SavedFrameFaceData>();
    }
    [Serializable]
    public class SaveSlotMetadata
    {
        public string SaveName;
        public string SavedAtIso;
        public int Seed;
        public int IslandSize;
        public float TimeOfDay;
        public int PiecesCount;
    }
    public struct SaveSlotSummary
    {
        public string SlotId;
        public string Title;
        public int Seed;
        public int IslandSize;
        public string SavedAtIso;
        public float TimeOfDay;
        public int PiecesCount;
        public bool Exists;
        public string FilePath;
    }
    public class WorldSaveManager : MonoBehaviour
    {
        public static WorldSaveManager Instance { get; private set; }
        public static readonly string[] SlotIds = { "quicksave", "slot_1", "slot_2", "slot_3" };
        public static string SavesDirectory => Path.Combine(Application.persistentDataPath, "Saves");
        public static string SavePath => Path.Combine(Application.persistentDataPath, "world_save_v1.json");
        public bool HasSaveFile => HasAnySave();
        private List<SaveSlotSummary> _cachedSummaries;
        private bool _summariesDirty = true;
        private PlayerRigSwitcher _cachedRig;
        public static string GetSlotPath(string slotId)
        {
            if (string.IsNullOrEmpty(slotId)) slotId = "quicksave";
            string p = Path.Combine(SavesDirectory, slotId + ".json");
            if (slotId == "quicksave" && !File.Exists(p) && File.Exists(SavePath)) return SavePath;
            return p;
        }
        public static string GetSlotDisplayTitle(string slotId)
        {
            return slotId switch
            {
                "quicksave" => "Быстрое сохранение",
                "slot_1" => "Слот 1",
                "slot_2" => "Слот 2",
                "slot_3" => "Слот 3",
                _ => slotId
            };
        }
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }
        private void Update()
        {
            if (!Application.isPlaying || Keyboard.current == null) return;
            if (!Keyboard.current.f5Key.wasPressedThisFrame && !Keyboard.current.f9Key.wasPressedThisFrame) return;
            if (_cachedRig == null) _cachedRig = FindAnyObjectByType<PlayerRigSwitcher>();
            if (_cachedRig != null && (_cachedRig.ActiveMenu == UiMenuMode.StartMenu || _cachedRig.ActiveMenu == UiMenuMode.Dead)) return;
            if (Keyboard.current.f5Key.wasPressedThisFrame) SaveToSlot("quicksave", "Быстрое сохранение");
            if (Keyboard.current.f9Key.wasPressedThisFrame)
            {
                StartCoroutine(LoadSlotAsync("quicksave", null, ok =>
                {
                    if (ok && _cachedRig != null) _cachedRig.SetMenuMode(UiMenuMode.None);
                }));
            }
        }
        public bool HasAnySave()
        {
            for (int i = 0; i < SlotIds.Length; i++)
            {
                if (File.Exists(GetSlotPath(SlotIds[i]))) return true;
            }
            return File.Exists(SavePath);
        }
        public string GetMostRecentSlotId()
        {
            string bestId = null;
            DateTime bestTime = DateTime.MinValue;
            for (int i = 0; i < SlotIds.Length; i++)
            {
                string path = GetSlotPath(SlotIds[i]);
                if (!File.Exists(path)) continue;
                DateTime dt = File.GetLastWriteTimeUtc(path);
                if (dt > bestTime)
                {
                    bestTime = dt;
                    bestId = SlotIds[i];
                }
            }
            return bestId;
        }
        public List<SaveSlotSummary> GetSlotSummaries()
        {
            if (!_summariesDirty && _cachedSummaries != null) return _cachedSummaries;
            var list = new List<SaveSlotSummary>();
            for (int i = 0; i < SlotIds.Length; i++)
            {
                string sid = SlotIds[i];
                string path = GetSlotPath(sid);
                string metaPath = path + ".meta";
                var sum = new SaveSlotSummary
                {
                    SlotId = sid,
                    Title = GetSlotDisplayTitle(sid),
                    Exists = File.Exists(path),
                    FilePath = path
                };
                if (sum.Exists)
                {
                    try
                    {
                        SaveSlotMetadata meta = null;
                        if (File.Exists(metaPath))
                        {
                            meta = JsonUtility.FromJson<SaveSlotMetadata>(File.ReadAllText(metaPath));
                        }
                        else
                        {
                            var data = JsonUtility.FromJson<SavedWorldData>(File.ReadAllText(path));
                            if (data != null)
                            {
                                meta = new SaveSlotMetadata
                                {
                                    SaveName = data.SaveName,
                                    SavedAtIso = !string.IsNullOrEmpty(data.SavedAtIso) ? data.SavedAtIso : File.GetLastWriteTime(path).ToString("dd.MM.yyyy HH:mm"),
                                    Seed = data.Seed,
                                    IslandSize = data.IslandSize,
                                    TimeOfDay = data.TimeOfDay,
                                    PiecesCount = data.Pieces != null ? data.Pieces.Count : 0
                                };
                                File.WriteAllText(metaPath, JsonUtility.ToJson(meta));
                            }
                        }
                        if (meta != null)
                        {
                            if (!string.IsNullOrEmpty(meta.SaveName)) sum.Title = meta.SaveName;
                            sum.Seed = meta.Seed;
                            sum.IslandSize = meta.IslandSize;
                            sum.SavedAtIso = !string.IsNullOrEmpty(meta.SavedAtIso)
                                ? meta.SavedAtIso
                                : File.GetLastWriteTime(path).ToString("dd.MM.yyyy HH:mm");
                            sum.TimeOfDay = meta.TimeOfDay;
                            sum.PiecesCount = meta.PiecesCount;
                        }
                    }
                    catch
                    {
                        sum.SavedAtIso = File.GetLastWriteTime(path).ToString("dd.MM.yyyy HH:mm");
                    }
                }
                list.Add(sum);
            }
            _cachedSummaries = list;
            _summariesDirty = false;
            return _cachedSummaries;
        }
        public bool DeleteSlot(string slotId)
        {
            string path = GetSlotPath(slotId);
            if (!File.Exists(path)) return false;
            try
            {
                File.Delete(path);
                if (File.Exists(path + ".meta")) File.Delete(path + ".meta");
                _summariesDirty = true;
                return true;
            }
            catch
            {
                return false;
            }
        }
        public bool SaveWorld(string customPath = null)
        {
            if (!string.IsNullOrEmpty(customPath)) return SaveInternal(customPath, GetSlotDisplayTitle("quicksave"));
            return SaveToSlot("quicksave", GetSlotDisplayTitle("quicksave"));
        }
        public bool SaveToSlot(string slotId, string displayName = null)
        {
            Directory.CreateDirectory(SavesDirectory);
            string path = Path.Combine(SavesDirectory, (string.IsNullOrEmpty(slotId) ? "quicksave" : slotId) + ".json");
            return SaveInternal(path, string.IsNullOrEmpty(displayName) ? GetSlotDisplayTitle(slotId) : displayName);
        }
        private bool SaveInternal(string path, string displayName)
        {
            try
            {
                var world = FindAnyObjectByType<VoxelWorldManager>();
                var inv = FindAnyObjectByType<PlayerInventory>();
                var dpc = FindAnyObjectByType<DesktopPlayerController>();
                var veg = FindAnyObjectByType<ProceduralVegetationSpawner>();
                var atm = FindAnyObjectByType<DayNightAtmosphere>();
                var data = new SavedWorldData
                {
                    Version = 2,
                    SaveName = displayName,
                    SavedAtIso = DateTime.Now.ToString("dd.MM.yyyy HH:mm"),
                    SurvivalSeconds = inv != null ? inv.SurvivalSeconds : 0f,
                    DeathCount = inv != null ? inv.DeathCount : 0,
                    JugWater = inv != null ? inv.JugWater : 0f,
                    Seed = world != null ? world.WorldSeed : VoxelWorldManager.ActiveWorldSeed,
                    IslandSize = world != null ? world.IslandSize : VoxelWorldManager.ActiveIslandSize,
                    TimeOfDay = atm != null ? atm.TimeOfDay : 10.5f
                };
                if (dpc != null)
                {
                    Vector3 p = dpc.transform.position;
                    data.PlayerX = p.x;
                    data.PlayerY = p.y;
                    data.PlayerZ = p.z;
                    data.PlayerYaw = dpc.transform.eulerAngles.y;
                }
                if (inv != null)
                {
                    data.Health = Mathf.Max(1f, inv.Health);
                    data.Hunger = inv.Hunger;
                    data.Thirst = inv.Thirst;
                    data.BodyTemp = inv.BodyTemperature;
                    data.HasRespawn = inv.HasRespawnPoint;
                    data.RespawnX = inv.RespawnPoint.x;
                    data.RespawnY = inv.RespawnPoint.y;
                    data.RespawnZ = inv.RespawnPoint.z;
                    ExportContainer(data.Slots, 0, PlayerInventory.HotbarSize, inv.GetHotbar);
                    ExportContainer(data.Slots, 1, PlayerInventory.MainSize, inv.GetMain);
                    ExportContainer(data.Slots, 2, PlayerInventory.EquipSize, inv.GetEquip);
                }
                if (veg != null)
                {
                    var ids = veg.ExportConsumedNodes();
                    for (int i = 0; i < ids.Count; i++) data.ConsumedNodes.Add(ids[i].ToString());
                }
                if (world != null)
                {
                    var coords = new List<Vector3Int>();
                    var dens = new List<float[]>();
                    var mats = new List<byte[]>();
                    world.ExportModifiedChunks(coords, dens, mats);
                    for (int i = 0; i < coords.Count; i++)
                    {
                        data.Chunks.Add(new SavedChunkEntry
                        {
                            Cx = coords[i].x,
                            Cy = coords[i].y,
                            Cz = coords[i].z,
                            Densities = dens[i],
                            Materials = mats[i]
                        });
                    }
                }
                foreach (var p in FindObjectsByType<ClayBuildPiece>())
                {
                    data.Pieces.Add(MakePieceEntry(0, (int)p.GetItemType(), p.transform, (int)p.CureState, 0, 0f, false));
                }
                foreach (var f in FindObjectsByType<StickFramePiece>())
                {
                    data.Pieces.Add(MakePieceEntry(1, (int)f.GetItemType(), f.transform, (int)f.CureState, f.ClayFillSteps, 0f, false));
                }
                foreach (var m in FindObjectsByType<ClayMoldStation>())
                {
                    ItemType mt = m.Kind == MoldKind.BrickMold ? ItemType.ClayMoldBrick : ItemType.ClayMoldBlock;
                    data.Pieces.Add(MakePieceEntry(2, (int)mt, m.transform, (int)m.State, m.ClayFilled, m.DryTimer, false));
                }
                foreach (var s in FindObjectsByType<CampStationPiece>())
                {
                    var e = MakePieceEntry(3, (int)s.GetItemType(), s.transform, (int)s.Kind, 0, s.FuelTimer, s.IsLit);
                    s.ExportProcessState(out e.KilnMode, out e.KilnTimer, out e.KilnReadyItem, out e.KilnReadyCount, out e.CookTimer, out e.CookReadyItem, out e.CharcoalTimer);
                    var items = s.ExportChestItems();
                    for (int i = 0; i < items.Count; i++)
                    {
                        if (items[i].IsEmpty) continue;
                        e.ChestItems.Add(new SavedSlotEntry { Index = i, Item = (int)items[i].Item, Count = items[i].Count, Fill01 = items[i].Fill01, Durability = items[i].Durability });
                    }
                    data.Pieces.Add(e);
                }
                foreach (var d in FindObjectsByType<InteractiveDoorPiece>())
                {
                    data.Pieces.Add(MakePieceEntry(4, (int)ItemType.BambooDoor, d.transform, 0, 0, 0f, d.IsOpen));
                }
                if (FreeformFrameSystem.Instance != null)
                {
                    FreeformFrameSystem.Instance.ExportState(data.FrameNodes, data.FrameBeams, data.FrameFaces);
                }
                string json = JsonUtility.ToJson(data);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, json);
                var meta = new SaveSlotMetadata
                {
                    SaveName = displayName,
                    SavedAtIso = data.SavedAtIso,
                    Seed = data.Seed,
                    IslandSize = data.IslandSize,
                    TimeOfDay = data.TimeOfDay,
                    PiecesCount = data.Pieces != null ? data.Pieces.Count : 0
                };
                File.WriteAllText(path + ".meta", JsonUtility.ToJson(meta));
                _summariesDirty = true;
                var tut = FindAnyObjectByType<TutorialManager>();
                if (tut != null) tut.ShowToast($"Сохранено: {displayName}", false);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError("SAVE_ERR: " + ex.Message);
                return false;
            }
        }
        public bool LoadWorld(string customPath = null)
        {
            string path = string.IsNullOrEmpty(customPath) ? GetSlotPath("quicksave") : customPath;
            return LoadInternal(path);
        }
        public bool LoadFromSlot(string slotId)
        {
            return LoadInternal(GetSlotPath(slotId));
        }
        public IEnumerator LoadSlotAsync(string slotId, Action<float, string> onProgress, Action<bool> onDone)
        {
            string path = GetSlotPath(slotId);
            if (!File.Exists(path))
            {
                onDone?.Invoke(false);
                yield break;
            }
            var loader = LoadingScreenController.Instance;
            if (loader != null) loader.Show("Загрузка мира", GetSlotDisplayTitle(slotId));
            ReportProgress(loader, onProgress, 0.12f, "Чтение файла сохранения...");
            yield return null;
            SavedWorldData data = null;
            try
            {
                data = JsonUtility.FromJson<SavedWorldData>(File.ReadAllText(path));
            }
            catch (Exception ex)
            {
                Debug.LogError("LOAD_ERR: " + ex.Message);
            }
            if (data == null)
            {
                if (loader != null) loader.Hide();
                onDone?.Invoke(false);
                yield break;
            }
            ClearPlacedObjects();
            var world = FindAnyObjectByType<VoxelWorldManager>();
            var inv = FindAnyObjectByType<PlayerInventory>();
            var dpc = FindAnyObjectByType<DesktopPlayerController>();
            var veg = FindAnyObjectByType<ProceduralVegetationSpawner>();
            var atm = FindAnyObjectByType<DayNightAtmosphere>();
            var bs = FindAnyObjectByType<BuildingPlacementSystem>();
            var rig = FindAnyObjectByType<PlayerRigSwitcher>();
            ReportProgress(loader, onProgress, 0.30f, $"Генерация острова ({data.Seed})...");
            yield return null;
            if (world != null) world.RegenerateWorld(data.Seed, data.IslandSize);
            ReportProgress(loader, onProgress, 0.56f, "Восстановление рельефа и ям...");
            yield return null;
            if (world != null)
            {
                var coords = new List<Vector3Int>();
                var dens = new List<float[]>();
                var mats = new List<byte[]>();
                for (int i = 0; i < data.Chunks.Count; i++)
                {
                    var c = data.Chunks[i];
                    coords.Add(new Vector3Int(c.Cx, c.Cy, c.Cz));
                    dens.Add(c.Densities);
                    mats.Add(c.Materials);
                }
                world.ImportModifiedChunks(coords, dens, mats);
            }
            if (atm != null) atm.SetTimeConfig(data.TimeOfDay, true);
            ReportProgress(loader, onProgress, 0.72f, "Заселение биомов и ресурсов...");
            yield return null;
            if (veg != null)
            {
                var ids = new List<ulong>();
                for (int i = 0; i < data.ConsumedNodes.Count; i++)
                {
                    if (ulong.TryParse(data.ConsumedNodes[i], out ulong id)) ids.Add(id);
                }
                veg.ImportConsumedNodes(ids);
            }
            if (dpc != null)
            {
                var cc = dpc.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                dpc.transform.position = new Vector3(data.PlayerX, data.PlayerY, data.PlayerZ);
                dpc.transform.rotation = Quaternion.Euler(0f, data.PlayerYaw, 0f);
                if (cc != null) cc.enabled = true;
                dpc.ResetMotion();
            }
            ReportProgress(loader, onProgress, 0.86f, "Восстановление построек...");
            yield return null;
            RestorePieces(bs, data);
            if (inv != null)
            {
                inv.ResetForNewGame();
                for (int i = 0; i < data.Slots.Count; i++)
                {
                    var sl = data.Slots[i];
                    inv.SetSlotDirect(sl.Container, sl.Index, new ItemSlotData { Item = (ItemType)sl.Item, Count = sl.Count, Fill01 = sl.Fill01, Durability = sl.Durability });
                }
                inv.RestoreVitals(data.Health, data.Hunger, data.Thirst, data.BodyTemp, data.HasRespawn, new Vector3(data.RespawnX, data.RespawnY, data.RespawnZ));
                inv.RestoreSessionStats(data.SurvivalSeconds, data.DeathCount, data.JugWater);
            }
            if (rig != null) rig.MarkSessionStarted();
            ReportProgress(loader, onProgress, 1.0f, "Готово!");
            yield return new WaitForSecondsRealtime(0.18f);
            if (loader != null) loader.Hide();
            var tut = FindAnyObjectByType<TutorialManager>();
            if (tut != null) tut.ShowToast("Мир загружен", false);
            onDone?.Invoke(true);
        }
        private static void ReportProgress(LoadingScreenController loader, Action<float, string> cb, float p, string stage)
        {
            if (loader != null) loader.SetProgress(p, stage);
            cb?.Invoke(p, stage);
        }
        private bool LoadInternal(string path)
        {
            if (!File.Exists(path)) return false;
            try
            {
                string json = File.ReadAllText(path);
                var data = JsonUtility.FromJson<SavedWorldData>(json);
                if (data == null) return false;
                ClearPlacedObjects();
                var world = FindAnyObjectByType<VoxelWorldManager>();
                var inv = FindAnyObjectByType<PlayerInventory>();
                var dpc = FindAnyObjectByType<DesktopPlayerController>();
                var veg = FindAnyObjectByType<ProceduralVegetationSpawner>();
                var atm = FindAnyObjectByType<DayNightAtmosphere>();
                var bs = FindAnyObjectByType<BuildingPlacementSystem>();
                var rig = FindAnyObjectByType<PlayerRigSwitcher>();
                if (world != null)
                {
                    world.RegenerateWorld(data.Seed, data.IslandSize);
                    var coords = new List<Vector3Int>();
                    var dens = new List<float[]>();
                    var mats = new List<byte[]>();
                    for (int i = 0; i < data.Chunks.Count; i++)
                    {
                        var c = data.Chunks[i];
                        coords.Add(new Vector3Int(c.Cx, c.Cy, c.Cz));
                        dens.Add(c.Densities);
                        mats.Add(c.Materials);
                    }
                    world.ImportModifiedChunks(coords, dens, mats);
                }
                if (atm != null) atm.SetTimeConfig(data.TimeOfDay, true);
                if (veg != null)
                {
                    var ids = new List<ulong>();
                    for (int i = 0; i < data.ConsumedNodes.Count; i++)
                    {
                        if (ulong.TryParse(data.ConsumedNodes[i], out ulong id)) ids.Add(id);
                    }
                    veg.ImportConsumedNodes(ids);
                }
                if (dpc != null)
                {
                    var cc = dpc.GetComponent<CharacterController>();
                    if (cc != null) cc.enabled = false;
                    dpc.transform.position = new Vector3(data.PlayerX, data.PlayerY, data.PlayerZ);
                    dpc.transform.rotation = Quaternion.Euler(0f, data.PlayerYaw, 0f);
                    if (cc != null) cc.enabled = true;
                    dpc.ResetMotion();
                }
                RestorePieces(bs, data);
                if (inv != null)
                {
                    inv.ResetForNewGame();
                    for (int i = 0; i < data.Slots.Count; i++)
                    {
                        var sl = data.Slots[i];
                        inv.SetSlotDirect(sl.Container, sl.Index, new ItemSlotData { Item = (ItemType)sl.Item, Count = sl.Count, Fill01 = sl.Fill01, Durability = sl.Durability });
                    }
                    inv.RestoreVitals(data.Health, data.Hunger, data.Thirst, data.BodyTemp, data.HasRespawn, new Vector3(data.RespawnX, data.RespawnY, data.RespawnZ));
                inv.RestoreSessionStats(data.SurvivalSeconds, data.DeathCount, data.JugWater);
                }
                if (rig != null) rig.MarkSessionStarted();
                var tut = FindAnyObjectByType<TutorialManager>();
                if (tut != null) tut.ShowToast("Мир загружен", false);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError("LOAD_ERR: " + ex.Message);
                return false;
            }
        }
        private static void RestorePieces(BuildingPlacementSystem bs, SavedWorldData data)
        {
            if (bs == null || data == null || data.Pieces == null) return;
            for (int i = 0; i < data.Pieces.Count; i++)
            {
                var pe = data.Pieces[i];
                Vector3 pos = new Vector3(pe.Px, pe.Py, pe.Pz);
                Quaternion rot = new Quaternion(pe.Rx, pe.Ry, pe.Rz, pe.Rw);
                ItemType it = (ItemType)pe.ItemType;
                GameObject go = (pe.Category == 3 && (CampStationKind)pe.CureState == CampStationKind.StandingTorch)
                    ? bs.SpawnStandingTorch(pos, rot)
                    : bs.SpawnPlacedObject(it, pos, rot);
                if (go == null) continue;
                if (pe.Category == 0)
                {
                    var bp = go.GetComponent<ClayBuildPiece>();
                    var cs = (ClayCureState)pe.CureState;
                    if (bp != null) bp.RestoreCureState(cs, ResolveCureMat(bs, cs, it));
                }
                else if (pe.Category == 1)
                {
                    var sf = go.GetComponent<StickFramePiece>();
                    var cs = (ClayCureState)pe.CureState;
                    if (sf != null) sf.RestoreState(pe.FillSteps, cs, ResolveCureMat(bs, cs, it));
                }
                else if (pe.Category == 2)
                {
                    var ml = go.GetComponent<ClayMoldStation>();
                    if (ml != null) ml.RestoreState((MoldState)pe.CureState, pe.FillSteps, pe.Timer);
                }
                else if (pe.Category == 3)
                {
                    var st = go.GetComponent<CampStationPiece>();
                    if (st != null)
                    {
                        var list = new List<ItemSlotData>();
                        for (int k = 0; k < pe.ChestItems.Count; k++)
                        {
                            var ci = pe.ChestItems[k];
                            list.Add(new ItemSlotData { Item = (ItemType)ci.Item, Count = ci.Count, Fill01 = ci.Fill01, Durability = ci.Durability });
                        }
                        st.RestoreStationState(pe.BoolFlag, pe.Timer, list);
                        st.RestoreProcessState(pe.KilnMode, pe.KilnTimer, pe.KilnReadyItem, pe.KilnReadyCount, pe.CookTimer, pe.CookReadyItem, pe.CharcoalTimer);
                    }
                }
                else if (pe.Category == 4)
                {
                    var dr = go.GetComponent<InteractiveDoorPiece>();
                    if (dr != null) dr.SetOpenImmediate(pe.BoolFlag);
                }
            }
            if (FreeformFrameSystem.Instance != null && data.FrameNodes != null && data.FrameBeams != null)
            {
                FreeformFrameSystem.Instance.ImportState(data.FrameNodes, data.FrameBeams, data.FrameFaces);
            }
        }
        public static void ClearPlacedObjects()
        {
            foreach (var p in FindObjectsByType<ClayBuildPiece>()) Destroy(p.gameObject);
            foreach (var f in FindObjectsByType<StickFramePiece>()) Destroy(f.gameObject);
            foreach (var m in FindObjectsByType<ClayMoldStation>()) Destroy(m.gameObject);
            foreach (var s in FindObjectsByType<CampStationPiece>()) Destroy(s.gameObject);
            foreach (var d in FindObjectsByType<InteractiveDoorPiece>()) Destroy(d.gameObject);
            if (FreeformFrameSystem.Instance != null) FreeformFrameSystem.Instance.ClearAll();
        }
        private static Material ResolveCureMat(BuildingPlacementSystem bs, ClayCureState cs, ItemType item)
        {
            if (item == ItemType.ThatchRoof || item == ItemType.WoodBeam || item == ItemType.WindowWall) return null;
            return cs switch
            {
                ClayCureState.Plastered => bs.PlasteredMaterial,
                ClayCureState.Fired => bs.FiredMaterial,
                ClayCureState.LimeCoated => bs.LimePlasterMaterial,
                _ => bs.RawClayMaterial
            };
        }
        private static SavedPieceEntry MakePieceEntry(int cat, int itemType, Transform tr, int cure, int fill, float timer, bool bFlag)
        {
            return new SavedPieceEntry
            {
                Category = cat,
                ItemType = itemType,
                Px = tr.position.x,
                Py = tr.position.y,
                Pz = tr.position.z,
                Rx = tr.rotation.x,
                Ry = tr.rotation.y,
                Rz = tr.rotation.z,
                Rw = tr.rotation.w,
                CureState = cure,
                FillSteps = fill,
                Timer = timer,
                BoolFlag = bFlag
            };
        }
        private static void ExportContainer(List<SavedSlotEntry> dst, int container, int size, Func<int, ItemSlotData> getter)
        {
            for (int i = 0; i < size; i++)
            {
                var s = getter(i);
                if (s.IsEmpty) continue;
                dst.Add(new SavedSlotEntry { Container = container, Index = i, Item = (int)s.Item, Count = s.Count, Fill01 = s.Fill01, Durability = s.Durability });
            }
        }
    }
}
