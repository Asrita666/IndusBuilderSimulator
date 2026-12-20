using System;
using System.Collections.Generic;
using UnityEngine;
using IndusBuilder.Audio;

namespace IndusBuilder.Inventory
{
    public enum DamageSource
    {
        Generic = 0,
        Enemy = 1,
        Hunger = 2,
        Thirst = 3,
        Cold = 4,
        Heat = 5
    }
    public struct CraftQueueEntry
    {
        public int RecipeIndex;
        public float TotalTime;
        public float RemainingTime;
    }
    public class PlayerInventory : MonoBehaviour
    {
        public const int HotbarSize = 6;
        public const int MainSize = 18;
        public const int EquipSize = 5;
        [SerializeField] private ItemVisualEntry[] _visuals;
        private readonly ItemSlotData[] _hotbar = new ItemSlotData[HotbarSize];
        private readonly ItemSlotData[] _main = new ItemSlotData[MainSize];
        private readonly ItemSlotData[] _equipment = new ItemSlotData[EquipSize];
        private readonly List<CraftQueueEntry> _craftQueue = new List<CraftQueueEntry>();
        private IndusBuilder.Player.PlayerRigSwitcher _rig;
        private int _selectedHotbarIndex;
        private float _health = 100f;
        private float _hunger = 88f;
        private float _thirst = 82f;
        private float _jugWater;
        private float _bodyTemp = 36.6f;
        private float _ambientTemp = 22f;
        private bool _hasRespawnPoint;
        private Vector3 _respawnPoint;
        private float _tempCheckTimer;
        private float _hungerDmgTimer;
        private float _thirstDmgTimer;
        private float _tempDmgTimer;
        private bool _isDead;
        private string _deathCause = string.Empty;
        private float _sessionSurvivalSeconds;
        private int _deathCount;
        private Vector3 _lastHitDir = Vector3.back;
        public event Action OnChanged;
        public event Action<string> OnPickupFeed;
        public event Action<string> OnPlayerDied;
        public event Action<DamageSource, float, Vector3?> OnDamageTaken;
        public bool IsDead => _isDead;
        public string LastDeathCause => _deathCause;
        public float SurvivalSeconds => _sessionSurvivalSeconds;
        public int DeathCount => _deathCount;
        public IReadOnlyList<CraftQueueEntry> CraftQueue => _craftQueue;
        public int SelectedHotbarIndex => _selectedHotbarIndex;
        public float Health => _health;
        public float Hunger => _hunger;
        public float Thirst => _thirst;
        public float BodyTemperature => _bodyTemp;
        public float AmbientTemperature => _ambientTemp;
        public bool IsFreezing => _bodyTemp < 35.0f;
        public bool IsOverheating => _bodyTemp > 38.2f;
        public bool IsStarving => _hunger <= 0.1f;
        public bool IsDehydrated => _thirst <= 0.1f;
        public bool IsHungryWarning => _hunger < 20f;
        public bool IsThirstyWarning => _thirst < 20f;
        public bool IsColdWarning => _bodyTemp < 35.8f;
        public bool IsHotWarning => _bodyTemp > 37.5f;
        public bool HasRespawnPoint => _hasRespawnPoint;
        public Vector3 RespawnPoint => _respawnPoint;
        public bool HasBackpackEquipped => !_equipment[(int)EquipSlotType.Back].IsEmpty && _equipment[(int)EquipSlotType.Back].Item == ItemType.ClothBambooPack;
        public bool HasHidePackEquipped => !_equipment[(int)EquipSlotType.Back].IsEmpty && _equipment[(int)EquipSlotType.Back].Item == ItemType.ClothHidePack;
        public float JugWater
        {
            get => _jugWater;
            set
            {
                _jugWater = Mathf.Clamp(value, 0f, 4f);
                OnChanged?.Invoke();
            }
        }
        public ItemSlotData ActiveHotbarSlot => _hotbar[Mathf.Clamp(_selectedHotbarIndex, 0, HotbarSize - 1)];
        public float TotalArmor
        {
            get
            {
                float a = 0f;
                for (int i = 0; i < EquipSize; i++)
                {
                    if (_equipment[i].IsEmpty) continue;
                    var def = ItemRegistry.Get(_equipment[i].Item);
                    if (def != null) a += def.Armor;
                }
                return a;
            }
        }
        public float TotalWarmth
        {
            get
            {
                float w = 0f;
                for (int i = 0; i < EquipSize; i++)
                {
                    if (_equipment[i].IsEmpty) continue;
                    var def = ItemRegistry.Get(_equipment[i].Item);
                    if (def != null) w += def.Warmth;
                }
                return w;
            }
        }
        private void Awake()
        {
            _rig = GetComponent<IndusBuilder.Player.PlayerRigSwitcher>();
            ItemRegistry.RegisterVisuals(_visuals);
            SeedStarterLoadout();
        }
        private void Update()
        {
            if (_rig != null && (_rig.ActiveMenu == IndusBuilder.Player.UiMenuMode.Dead || (_rig.ActiveMenu == IndusBuilder.Player.UiMenuMode.StartMenu && !IndusBuilder.Networking.CoopNetworkManager.IsOnlineActive))) return;
            if (_isDead) return;
            _sessionSurvivalSeconds += Time.deltaTime;
            _hunger = Mathf.Max(0f, _hunger - Time.deltaTime * 0.04f);
            _thirst = Mathf.Max(0f, _thirst - Time.deltaTime * (IsOverheating ? 0.11f : 0.055f));
            if (_hunger <= 0.01f)
            {
                _hungerDmgTimer += Time.deltaTime;
                if (_hungerDmgTimer >= 2.4f)
                {
                    _hungerDmgTimer = 0f;
                    TakeDamage(3.0f, null, DamageSource.Hunger);
                    if (_isDead) return;
                }
            }
            else
            {
                _hungerDmgTimer = 0f;
            }
            if (_thirst <= 0.01f)
            {
                _thirstDmgTimer += Time.deltaTime;
                if (_thirstDmgTimer >= 2.2f)
                {
                    _thirstDmgTimer = 0f;
                    TakeDamage(3.8f, null, DamageSource.Thirst);
                    if (_isDead) return;
                }
            }
            else
            {
                _thirstDmgTimer = 0f;
            }
            UpdateBodyTemperature(Time.deltaTime);
            if (_craftQueue.Count > 0)
            {
                var cur = _craftQueue[0];
                cur.RemainingTime -= Time.deltaTime;
                if (cur.RemainingTime <= 0f)
                {
                    _craftQueue.RemoveAt(0);
                    if (cur.RecipeIndex >= 0 && cur.RecipeIndex < ItemRegistry.Recipes.Length)
                    {
                        var r = ItemRegistry.Recipes[cur.RecipeIndex];
                        AddItem(r.OutputItem, r.OutputCount);
                        if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
                    }
                    OnChanged?.Invoke();
                }
                else
                {
                    _craftQueue[0] = cur;
                }
            }
        }
        public void SetVisuals(ItemVisualEntry[] visuals)
        {
            _visuals = visuals;
            ItemRegistry.RegisterVisuals(_visuals);
        }
        public void SeedStarterLoadout()
        {
            for (int i = 0; i < HotbarSize; i++) _hotbar[i].Clear();
            for (int i = 0; i < MainSize; i++) _main[i].Clear();
            for (int i = 0; i < EquipSize; i++) _equipment[i].Clear();
            _selectedHotbarIndex = 0;
            OnChanged?.Invoke();
        }
        public ItemSlotData GetHotbar(int idx) => idx >= 0 && idx < HotbarSize ? _hotbar[idx] : default;
        public ItemSlotData GetMain(int idx) => idx >= 0 && idx < MainSize ? _main[idx] : default;
        public ItemSlotData GetEquip(int idx) => idx >= 0 && idx < EquipSize ? _equipment[idx] : default;
        public void SetSlotDirect(int containerType, int idx, ItemSlotData data)
        {
            var arr = GetContainerArray(containerType);
            if (arr == null || idx < 0 || idx >= arr.Length) return;
            arr[idx] = data;
            OnChanged?.Invoke();
        }
        public void RestoreVitals(float hp, float hunger, float thirst, float bodyTemp, bool hasRespawn, Vector3 respawn)
        {
            _health = Mathf.Clamp(hp, 1f, 100f);
            _hunger = Mathf.Clamp(hunger, 0f, 100f);
            _thirst = Mathf.Clamp(thirst, 0f, 100f);
            _bodyTemp = Mathf.Clamp(bodyTemp, 30f, 38.5f);
            _hasRespawnPoint = hasRespawn;
            _respawnPoint = respawn;
            OnChanged?.Invoke();
        }
        public void RestoreSessionStats(float survivalSeconds, int deathCount, float jugWater)
        {
            _sessionSurvivalSeconds = Mathf.Max(0f, survivalSeconds);
            _deathCount = Mathf.Max(0, deathCount);
            _jugWater = Mathf.Clamp(jugWater, 0f, 4f);
            OnChanged?.Invoke();
        }
        public void SelectHotbar(int idx)
        {
            _selectedHotbarIndex = Mathf.Clamp(idx, 0, HotbarSize - 1);
            OnChanged?.Invoke();
        }
        public int GetCount(ItemType type)
        {
            int total = 0;
            for (int i = 0; i < HotbarSize; i++) if (_hotbar[i].Item == type) total += _hotbar[i].Count;
            for (int i = 0; i < MainSize; i++) if (_main[i].Item == type) total += _main[i].Count;
            return total;
        }
        public int AddItem(ItemType type, int count)
        {
            if (type == ItemType.None || count <= 0) return count;
            var def = ItemRegistry.Get(type);
            int maxStack = def != null ? def.MaxStack : 32;
            if (HasHidePackEquipped && maxStack > 1) maxStack *= 2;
            else if (HasBackpackEquipped && maxStack > 1) maxStack = Mathf.CeilToInt(maxStack * 1.5f);
            int remaining = count;
            remaining = FillExisting(_hotbar, type, remaining, maxStack);
            remaining = FillExisting(_main, type, remaining, maxStack);
            remaining = FillEmpty(_main, type, remaining, maxStack);
            remaining = FillEmpty(_hotbar, type, remaining, maxStack);
            int added = count - remaining;
            if (added > 0)
            {
                string nm = def != null ? def.DisplayName : type.ToString();
                OnPickupFeed?.Invoke($"+{added} {nm}");
                OnChanged?.Invoke();
            }
            return remaining;
        }
        private static int FillExisting(ItemSlotData[] arr, ItemType type, int count, int maxStack)
        {
            for (int i = 0; i < arr.Length && count > 0; i++)
            {
                if (arr[i].Item != type || arr[i].Count >= maxStack) continue;
                int add = Mathf.Min(count, maxStack - arr[i].Count);
                arr[i].Count += add;
                count -= add;
            }
            return count;
        }
        private static int FillEmpty(ItemSlotData[] arr, ItemType type, int count, int maxStack)
        {
            var def = ItemRegistry.Get(type);
            float maxDur = def != null ? def.MaxDurability : 0f;
            for (int i = 0; i < arr.Length && count > 0; i++)
            {
                if (!arr[i].IsEmpty) continue;
                int add = Mathf.Min(count, maxStack);
                arr[i] = new ItemSlotData { Item = type, Count = add, Durability = maxDur };
                count -= add;
            }
            return count;
        }
        public float GetSlotDurability01(ItemSlotData slot)
        {
            if (slot.IsEmpty) return -1f;
            var def = ItemRegistry.Get(slot.Item);
            if (def == null || def.MaxDurability <= 0f) return -1f;
            if (slot.Durability <= 0f) return 1f;
            return Mathf.Clamp01(slot.Durability / def.MaxDurability);
        }
        public bool DamageActiveTool(float amount, out string brokenItemName)
        {
            brokenItemName = string.Empty;
            if (amount <= 0f) return false;
            int idx = Mathf.Clamp(_selectedHotbarIndex, 0, HotbarSize - 1);
            var slot = _hotbar[idx];
            if (slot.IsEmpty) return false;
            var def = ItemRegistry.Get(slot.Item);
            if (def == null || def.MaxDurability <= 0f) return false;
            if (slot.Durability <= 0f) slot.Durability = def.MaxDurability;
            slot.Durability -= amount;
            if (slot.Durability <= 0f)
            {
                brokenItemName = def.DisplayName;
                _hotbar[idx].Clear();
                OnChanged?.Invoke();
                return true;
            }
            _hotbar[idx] = slot;
            OnChanged?.Invoke();
            return false;
        }
        public bool RemoveItem(ItemType type, int count)
        {
            if (GetCount(type) < count) return false;
            int left = count;
            left = DrainArray(_main, type, left);
            left = DrainArray(_hotbar, type, left);
            OnChanged?.Invoke();
            return true;
        }
        private static int DrainArray(ItemSlotData[] arr, ItemType type, int count)
        {
            for (int i = 0; i < arr.Length && count > 0; i++)
            {
                if (arr[i].Item != type) continue;
                int take = Mathf.Min(count, arr[i].Count);
                arr[i].Count -= take;
                count -= take;
                if (arr[i].Count <= 0) arr[i].Clear();
            }
            return count;
        }
        private ItemSlotData[] GetContainerArray(int containerType)
        {
            return containerType switch
            {
                0 => _hotbar,
                1 => _main,
                2 => _equipment,
                _ => null
            };
        }
        public void MoveOrSwap(int srcContainer, int srcIdx, int dstContainer, int dstIdx)
        {
            var srcArr = GetContainerArray(srcContainer);
            var dstArr = GetContainerArray(dstContainer);
            if (srcArr == null || dstArr == null) return;
            if (srcIdx < 0 || srcIdx >= srcArr.Length || dstIdx < 0 || dstIdx >= dstArr.Length) return;
            if (srcContainer == dstContainer && srcIdx == dstIdx) return;
            var src = srcArr[srcIdx];
            var dst = dstArr[dstIdx];
            if (src.IsEmpty) return;
            if (dstContainer == 2)
            {
                var def = ItemRegistry.Get(src.Item);
                if (def == null || (int)def.EquipSlot != dstIdx) return;
            }
            if (srcContainer == 2 && !dst.IsEmpty)
            {
                var def = ItemRegistry.Get(dst.Item);
                if (def == null || (int)def.EquipSlot != srcIdx) return;
            }
            if (!dst.IsEmpty && src.Item == dst.Item && dstContainer != 2)
            {
                var def = ItemRegistry.Get(src.Item);
                int maxStack = def != null ? def.MaxStack : 32;
                int add = Mathf.Min(src.Count, maxStack - dst.Count);
                if (add > 0)
                {
                    dst.Count += add;
                    src.Count -= add;
                    if (src.Count <= 0) src.Clear();
                    dstArr[dstIdx] = dst;
                    srcArr[srcIdx] = src;
                    OnChanged?.Invoke();
                    return;
                }
            }
            srcArr[srcIdx] = dst;
            dstArr[dstIdx] = src;
            OnChanged?.Invoke();
        }
        public bool SplitSlot(int containerType, int idx)
        {
            if (containerType == 2) return false;
            var arr = GetContainerArray(containerType);
            if (arr == null || idx < 0 || idx >= arr.Length) return false;
            var src = arr[idx];
            if (src.IsEmpty || src.Count < 2) return false;
            int half = src.Count / 2;
            var emptyMain = -1;
            for (int i = 0; i < _main.Length; i++)
            {
                if (_main[i].IsEmpty) { emptyMain = i; break; }
            }
            if (emptyMain >= 0)
            {
                src.Count -= half;
                arr[idx] = src;
                _main[emptyMain] = new ItemSlotData { Item = src.Item, Count = half, Durability = src.Durability };
                OnChanged?.Invoke();
                return true;
            }
            for (int i = 0; i < _hotbar.Length; i++)
            {
                if (!_hotbar[i].IsEmpty) continue;
                src.Count -= half;
                arr[idx] = src;
                _hotbar[i] = new ItemSlotData { Item = src.Item, Count = half, Durability = src.Durability };
                OnChanged?.Invoke();
                return true;
            }
            return false;
        }
        public bool ToggleEquip(int containerType, int idx)
        {
            var arr = GetContainerArray(containerType);
            if (arr == null || idx < 0 || idx >= arr.Length) return false;
            var slot = arr[idx];
            if (slot.IsEmpty) return false;
            if (containerType == 2)
            {
                int rem = AddItem(slot.Item, slot.Count);
                if (rem == 0)
                {
                    _equipment[idx].Clear();
                    OnChanged?.Invoke();
                    return true;
                }
                return false;
            }
            var def = ItemRegistry.Get(slot.Item);
            if (def == null || def.EquipSlot == EquipSlotType.None) return false;
            int eqIdx = (int)def.EquipSlot;
            var old = _equipment[eqIdx];
            _equipment[eqIdx] = slot;
            arr[idx] = old;
            OnChanged?.Invoke();
            return true;
        }
        public bool DropSlot(int containerType, int idx, Vector3 dropPos, Vector3 dropImpulse)
        {
            var arr = GetContainerArray(containerType);
            if (arr == null || idx < 0 || idx >= arr.Length) return false;
            var slot = arr[idx];
            if (slot.IsEmpty) return false;
            WorldPickupItem.SpawnDrop(slot.Item, slot.Count, dropPos, dropImpulse);
            arr[idx].Clear();
            OnChanged?.Invoke();
            return true;
        }
        public bool CraftRecipe(int recipeIndex)
        {
            if (recipeIndex < 0 || recipeIndex >= ItemRegistry.Recipes.Length) return false;
            var r = ItemRegistry.Recipes[recipeIndex];
            if (r.Req1 != ItemType.None && GetCount(r.Req1) < r.Req1Count) return false;
            if (r.Req2 != ItemType.None && GetCount(r.Req2) < r.Req2Count) return false;
            if (r.Req1 != ItemType.None) RemoveItem(r.Req1, r.Req1Count);
            if (r.Req2 != ItemType.None) RemoveItem(r.Req2, r.Req2Count);
            AddItem(r.OutputItem, r.OutputCount);
            return true;
        }
        public int GetMaxCraftable(int recipeIndex)
        {
            if (recipeIndex < 0 || recipeIndex >= ItemRegistry.Recipes.Length) return 0;
            var r = ItemRegistry.Recipes[recipeIndex];
            int max1 = r.Req1 != ItemType.None && r.Req1Count > 0 ? GetCount(r.Req1) / r.Req1Count : 99;
            int max2 = r.Req2 != ItemType.None && r.Req2Count > 0 ? GetCount(r.Req2) / r.Req2Count : 99;
            return Mathf.Clamp(Mathf.Min(max1, max2), 0, 99);
        }
        public bool TryRemoveActiveSlot(out ItemSlotData removed)
        {
            int idx = Mathf.Clamp(_selectedHotbarIndex, 0, HotbarSize - 1);
            removed = _hotbar[idx];
            if (removed.IsEmpty) return false;
            _hotbar[idx].Clear();
            OnChanged?.Invoke();
            return true;
        }
        public bool IsWorkbenchAvailable()
        {
            Vector3 p = transform.position;
            var dpc = GetComponentInChildren<IndusBuilder.Player.DesktopPlayerController>();
            if (dpc != null && dpc.gameObject.activeInHierarchy) p = dpc.transform.position;
            else if (Camera.main != null) p = Camera.main.transform.position;
            return IndusBuilder.Building.CampStationPiece.IsNearWorkbench(p, 8.5f);
        }
        public bool CanCraft(int recipeIndex, int amount = 1)
        {
            if (recipeIndex < 0 || recipeIndex >= ItemRegistry.Recipes.Length || amount <= 0) return false;
            if (ItemRegistry.Recipes[recipeIndex].RequiresWorkbench && !IsWorkbenchAvailable()) return false;
            return GetMaxCraftable(recipeIndex) >= amount;
        }
        public bool EnqueueCraft(int recipeIndex, int amount = 1)
        {
            if (recipeIndex < 0 || recipeIndex >= ItemRegistry.Recipes.Length || amount <= 0) return false;
            if (!CanCraft(recipeIndex, amount)) return false;
            var r = ItemRegistry.Recipes[recipeIndex];
            if (r.Req1 != ItemType.None) RemoveItem(r.Req1, r.Req1Count * amount);
            if (r.Req2 != ItemType.None) RemoveItem(r.Req2, r.Req2Count * amount);
            float t = Mathf.Max(0.25f, r.CraftTime);
            for (int i = 0; i < amount; i++)
            {
                _craftQueue.Add(new CraftQueueEntry { RecipeIndex = recipeIndex, TotalTime = t, RemainingTime = t });
            }
            OnChanged?.Invoke();
            return true;
        }
        public bool CancelCraftAt(int queueIndex)
        {
            if (queueIndex < 0 || queueIndex >= _craftQueue.Count) return false;
            var entry = _craftQueue[queueIndex];
            _craftQueue.RemoveAt(queueIndex);
            if (entry.RecipeIndex >= 0 && entry.RecipeIndex < ItemRegistry.Recipes.Length)
            {
                var r = ItemRegistry.Recipes[entry.RecipeIndex];
                if (r.Req1 != ItemType.None && r.Req1Count > 0) AddItem(r.Req1, r.Req1Count);
                if (r.Req2 != ItemType.None && r.Req2Count > 0) AddItem(r.Req2, r.Req2Count);
            }
            OnChanged?.Invoke();
            return true;
        }
        public void ResetForNewGame()
        {
            _craftQueue.Clear();
            _health = 100f;
            _hunger = 88f;
            _thirst = 82f;
            _jugWater = 0f;
            _bodyTemp = 36.6f;
            _ambientTemp = 22f;
            _hungerDmgTimer = 0f;
            _thirstDmgTimer = 0f;
            _tempDmgTimer = 0f;
            _hasRespawnPoint = false;
            _isDead = false;
            _deathCause = string.Empty;
            _sessionSurvivalSeconds = 0f;
            SeedStarterLoadout();
        }
        public void SetRespawnPoint(Vector3 pos)
        {
            _respawnPoint = pos;
            _hasRespawnPoint = true;
            OnPickupFeed?.Invoke("Точка возрождения обновлена");
            OnChanged?.Invoke();
        }
        public void WarmUp(float targetTemp = 36.6f, float healthAdd = 0f)
        {
            _bodyTemp = Mathf.Max(_bodyTemp, targetTemp);
            if (healthAdd > 0f) _health = Mathf.Clamp(_health + healthAdd, 0f, 100f);
            OnChanged?.Invoke();
        }
        public void ForceSetBodyTempForTest(float temp)
        {
            _bodyTemp = Mathf.Clamp(temp, 30f, 38.5f);
            OnChanged?.Invoke();
        }
        public void ForceSetVitalsForTest(float hp, float hunger, float thirst, float bodyTemp)
        {
            _health = Mathf.Clamp(hp, 1f, 100f);
            _hunger = Mathf.Clamp(hunger, 0f, 100f);
            _thirst = Mathf.Clamp(thirst, 0f, 100f);
            _bodyTemp = Mathf.Clamp(bodyTemp, 30f, 41f);
            _hungerDmgTimer = 0f;
            _thirstDmgTimer = 0f;
            _tempDmgTimer = 0f;
            OnChanged?.Invoke();
        }
        public bool ConsumeEdible(ItemType type)
        {
            if (!ItemRegistry.GetFoodStats(type, out float hunger, out float thirst, out float health, out float warmthBoost)) return false;
            if (!RemoveItem(type, 1)) return false;
            _hunger = Mathf.Clamp(_hunger + hunger, 0f, 100f);
            _thirst = Mathf.Clamp(_thirst + thirst, 0f, 100f);
            _health = Mathf.Clamp(_health + health, 1f, 100f);
            if (warmthBoost > 0f) _bodyTemp = Mathf.Clamp(_bodyTemp + warmthBoost, 31f, 37.0f);
            var def = ItemRegistry.Get(type);
            if (def != null) OnPickupFeed?.Invoke($"Съедено: {def.DisplayName}");
            if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
            OnChanged?.Invoke();
            return true;
        }
        private void UpdateBodyTemperature(float dt)
        {
            _tempCheckTimer -= dt;
            if (_tempCheckTimer <= 0f)
            {
                _tempCheckTimer = 0.25f;
                Vector3 pos = transform.position;
                var dpc = GetComponentInChildren<IndusBuilder.Player.DesktopPlayerController>();
                if (dpc != null && dpc.gameObject.activeInHierarchy) pos = dpc.transform.position;
                var biome = IndusBuilder.VoxelWorld.VoxelWorldManager.GetBiomeAt(pos.x, pos.z);
                float baseTemp = 20f + IndusBuilder.VoxelWorld.VoxelWorldManager.GetBiomeTemperatureOffset(biome);
                var atm = FindAnyObjectByType<IndusBuilder.World.DayNightAtmosphere>();
                if (atm != null)
                {
                    float daySin = Mathf.Sin(Mathf.Clamp01((atm.TimeOfDay - 6f) / 12f) * Mathf.PI);
                    baseTemp += Mathf.Lerp(-10f, 5f, daySin);
                }
                bool inWater = IndusBuilder.VoxelWorld.VoxelWorldManager.IsUnderwater(pos.x, pos.z) && pos.y < IndusBuilder.VoxelWorld.VoxelWorldManager.WaterLevelY + 0.15f;
                if (inWater) baseTemp -= 10f;
                float clothingWarmth = TotalWarmth * 0.55f;
                float fireWarmth = IndusBuilder.Building.CampStationPiece.GetWarmthBonusAt(pos);
                var tools = _rig != null ? _rig.GetComponent<IndusBuilder.Player.ToolController>() : GetComponent<IndusBuilder.Player.ToolController>();
                float torchWarmth = (tools != null && tools.IsTorchLit && _rig != null && _rig.ActiveItem == ItemType.ResinTorch) ? 8.5f : 0f;
                _ambientTemp = baseTemp + clothingWarmth + fireWarmth + torchWarmth;
            }
            float targetBody = _ambientTemp < 12f
                ? Mathf.Lerp(36.6f, 32.0f, Mathf.Clamp01((12f - _ambientTemp) / 26f))
                : (_ambientTemp > 32f
                    ? Mathf.Lerp(36.6f, 39.8f, Mathf.Clamp01((_ambientTemp - 32f) / 14f))
                    : 36.6f);
            float rate = Mathf.Abs(targetBody - 36.6f) > 0.05f ? 0.12f : 0.48f;
            _bodyTemp = Mathf.MoveTowards(_bodyTemp, targetBody, rate * dt);
            if (_bodyTemp < 35.0f)
            {
                _tempDmgTimer += dt;
                if (_tempDmgTimer >= 2.0f)
                {
                    _tempDmgTimer = 0f;
                    float dmg = Mathf.Lerp(2.2f, 5.5f, Mathf.Clamp01((35.0f - _bodyTemp) / 3.0f));
                    TakeDamage(dmg, null, DamageSource.Cold);
                }
            }
            else if (_bodyTemp > 38.2f)
            {
                _tempDmgTimer += dt;
                if (_tempDmgTimer >= 2.0f)
                {
                    _tempDmgTimer = 0f;
                    float dmg = Mathf.Lerp(2.0f, 5.0f, Mathf.Clamp01((_bodyTemp - 38.2f) / 1.6f));
                    TakeDamage(dmg, null, DamageSource.Heat);
                }
            }
            else
            {
                _tempDmgTimer = 0f;
                if (_hunger > 45f && _thirst > 45f && _health < 100f)
                {
                    _health = Mathf.Min(100f, _health + dt * 0.35f);
                }
            }
        }
        public void TriggerDeath(string cause)
        {
            if (_isDead) return;
            _isDead = true;
            _health = 0f;
            _deathCause = string.IsNullOrEmpty(cause) ? "Потеря здоровья" : cause;
            _deathCount++;
            var dpc = GetComponentInChildren<IndusBuilder.Player.DesktopPlayerController>();
            Vector3 deathPos = dpc != null ? dpc.transform.position : transform.position;
            float deathYaw = dpc != null ? dpc.transform.eulerAngles.y : transform.eulerAngles.y;
            string preDeathApp = IndusBuilder.Networking.CoopNetworkManager.Instance != null
                ? IndusBuilder.Networking.CoopNetworkManager.Instance.BuildAppearancePayload()
                : string.Empty;
            DropAllItemsAt(deathPos);
            _craftQueue.Clear();
            _jugWater = 0f;
            GameObject survPrefab = IndusBuilder.Networking.CoopNetworkManager.Instance != null
                ? IndusBuilder.Networking.CoopNetworkManager.Instance.SurvivorPrefab
                : null;
            if (survPrefab != null)
            {
                IndusBuilder.Character.PlayerRagdollCorpse.Spawn(survPrefab, deathPos, deathYaw, preDeathApp, _lastHitDir * 3.2f, 18f);
            }
            if (IndusBuilder.Networking.CoopNetworkManager.IsOnlineActive)
            {
                IndusBuilder.Networking.CoopNetworkManager.Instance.BroadcastPlayerDied(deathPos, deathYaw, _lastHitDir, preDeathApp);
                IndusBuilder.Networking.CoopNetworkManager.Instance.BroadcastAppearance(true);
            }
            OnPlayerDied?.Invoke(_deathCause);
            OnChanged?.Invoke();
            if (_rig != null) _rig.SetMenuMode(IndusBuilder.Player.UiMenuMode.Dead);
        }
        private void DropAllItemsAt(Vector3 center)
        {
            DropContainer(_hotbar, center);
            DropContainer(_main, center);
            DropContainer(_equipment, center);
        }
        private static void DropContainer(ItemSlotData[] arr, Vector3 center)
        {
            for (int i = 0; i < arr.Length; i++)
            {
                var slot = arr[i];
                if (slot.IsEmpty) continue;
                int left = slot.Count;
                while (left > 0)
                {
                    int pile = Mathf.Min(left, 16);
                    left -= pile;
                    float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                    float dist = UnityEngine.Random.Range(0.30f, 0.90f);
                    Vector3 spawnPos = center + new Vector3(Mathf.Cos(ang) * dist, 0.55f, Mathf.Sin(ang) * dist);
                    Vector3 impulse = new Vector3(Mathf.Cos(ang) * 1.4f, UnityEngine.Random.Range(1.4f, 2.3f), Mathf.Sin(ang) * 1.4f);
                    WorldPickupItem.SpawnDrop(slot.Item, pile, spawnPos, impulse);
                }
                arr[i].Clear();
            }
        }
        public void ForceTriggerDeathForTest(string cause)
        {
            TriggerDeath(cause);
        }
        public void RespawnPlayer(bool atBedroll)
        {
            _isDead = false;
            _deathCause = string.Empty;
            _health = 100f;
            _hunger = 75f;
            _thirst = 75f;
            _bodyTemp = 36.6f;
            _hungerDmgTimer = 0f;
            _thirstDmgTimer = 0f;
            _tempDmgTimer = 0f;
            var dpc = GetComponentInChildren<IndusBuilder.Player.DesktopPlayerController>();
            if (dpc != null)
            {
                Vector3 dest = (atBedroll && _hasRespawnPoint) ? _respawnPoint : new Vector3(0f, IndusBuilder.VoxelWorld.VoxelWorldManager.EvaluateTerrainHeight(0f, -6.5f) + 0.3f, -6.5f);
                var cc = dpc.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                dpc.transform.position = dest;
                if (cc != null) cc.enabled = true;
                dpc.ResetMotion();
            }
            if (_rig != null) _rig.SetMenuMode(IndusBuilder.Player.UiMenuMode.None);
            OnPickupFeed?.Invoke(atBedroll && _hasRespawnPoint ? "Возрождение у лежанки" : "Возрождение в лагере");
            OnChanged?.Invoke();
        }
        private void HandlePlayerDeath()
        {
            TriggerDeath("Потеря здоровья");
        }
        public void HydrateAndHeal(float thirstAdd, float healthAdd)
        {
            _thirst = Mathf.Clamp(_thirst + thirstAdd, 0f, 100f);
            _health = Mathf.Clamp(_health + healthAdd, 0f, 100f);
            OnChanged?.Invoke();
        }
        public void TakeDamage(float dmg, string sourceToast = null, DamageSource source = DamageSource.Generic, Vector3? attackerWorldPos = null)
        {
            if (dmg <= 0f || _isDead) return;
            float applied = dmg;
            if (source == DamageSource.Enemy || source == DamageSource.Generic)
            {
                float mitigation = Mathf.Clamp(TotalArmor * 0.015f, 0f, 0.55f);
                applied = dmg * (1f - mitigation);
            }
            _health = Mathf.Max(0f, _health - applied);
            if (attackerWorldPos.HasValue)
            {
                var dpcHit = GetComponentInChildren<IndusBuilder.Player.DesktopPlayerController>();
                Vector3 myPos = dpcHit != null ? dpcHit.transform.position : transform.position;
                Vector3 d = myPos - attackerWorldPos.Value;
                d.y = 0f;
                if (d.sqrMagnitude > 0.001f) _lastHitDir = d.normalized;
            }
            if (!string.IsNullOrEmpty(sourceToast)) OnPickupFeed?.Invoke(sourceToast);
            if (JungleAudioManager.Instance != null)
            {
                if (source == DamageSource.Cold) JungleAudioManager.Instance.PlayColdShiver();
                else if (source == DamageSource.Heat || source == DamageSource.Thirst) JungleAudioManager.Instance.PlayHeatGasp();
                else if (source == DamageSource.Hunger) JungleAudioManager.Instance.PlayHeartbeatPulse();
                else JungleAudioManager.Instance.PlayDamageHit();
            }
            OnDamageTaken?.Invoke(source, applied, attackerWorldPos);
            if (_health <= 0f)
            {
                string cause = source switch
                {
                    DamageSource.Hunger => "Голод",
                    DamageSource.Thirst => "Жажда",
                    DamageSource.Cold => "Переохлаждение",
                    DamageSource.Heat => "Тепловой удар",
                    _ => string.IsNullOrEmpty(sourceToast) ? "Смертельный удар" : sourceToast
                };
                TriggerDeath(cause);
            }
            else
            {
                OnChanged?.Invoke();
            }
        }
    }
}