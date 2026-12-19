using UnityEngine;
using IndusBuilder.Audio;
using IndusBuilder.Building;
using IndusBuilder.Core;
using IndusBuilder.Inventory;
using IndusBuilder.VoxelWorld;
using IndusBuilder.World;

namespace IndusBuilder.Player
{
    public class ToolController : MonoBehaviour
    {
        [SerializeField] private GameObject[] _toolPrefabs = new GameObject[7];
        [SerializeField] private AqueductManager _aqueductManager;
        [SerializeField] private BuildingPlacementSystem _buildingSystem;
        [SerializeField] private Transform _waterSourcePoint;
        private readonly GameObject[] _spawnedModels = new GameObject[7];
        private Light _torchLight;
        private Transform _handAnchor;
        private FirstPersonHandAnimator _handAnim;
        private PlayerToolType _currentTool;
        private ItemType _currentItem = ItemType.None;
        private int _dirtAccum;
        private int _clayAccum;
        private int _sandAccum;
        public void Configure(GameObject[] toolPrefabs, AqueductManager aqueductManager, Transform waterSourcePoint)
        {
            _toolPrefabs = toolPrefabs;
            _aqueductManager = aqueductManager;
            _waterSourcePoint = waterSourcePoint;
        }
        public void BindBuildingSystem(BuildingPlacementSystem buildingSystem)
        {
            _buildingSystem = buildingSystem;
        }
        public void BindHandAnchor(Transform handAnchor)
        {
            _handAnchor = handAnchor;
            RebuildHandModels();
            SelectItem(_currentItem);
        }
        public void BindHandAnimator(FirstPersonHandAnimator anim)
        {
            _handAnim = anim;
            if (_handAnim != null)
            {
                _handAnim.EnsureArmsBuilt();
                _handAnchor = _handAnim.ToolMount;
                RebuildHandModels();
                SelectItem(_currentItem);
                _handAnim.SetHeldTool(ResolveToolIndex(_currentItem) >= 0);
            }
        }
        private static int ResolveToolIndex(ItemType item)
        {
            return item switch
            {
                ItemType.DiggingStick => (int)PlayerToolType.DiggingStick,
                ItemType.BambooShovel => (int)PlayerToolType.BambooShovel,
                ItemType.ClayBasket => (int)PlayerToolType.ClayBasket,
                ItemType.PlasterMix => (int)PlayerToolType.ClayBasket,
                ItemType.ClayJug => (int)PlayerToolType.ClayJug,
                ItemType.ResinTorch => (int)PlayerToolType.ResinTorch,
                ItemType.BambooTrough => (int)PlayerToolType.BambooTrough,
                ItemType.StoneAxe => (int)PlayerToolType.StoneAxe,
                _ => -1
            };
        }
        private void RebuildHandModels()
        {
            if (_handAnchor == null) return;
            for (int i = 0; i < _spawnedModels.Length; i++)
            {
                if (_spawnedModels[i] != null) Destroy(_spawnedModels[i]);
                if (_toolPrefabs != null && i < _toolPrefabs.Length && _toolPrefabs[i] != null)
                {
                    var go = Instantiate(_toolPrefabs[i], _handAnchor);
                    go.transform.localPosition = new Vector3(0f, -0.02f, 0.04f);
                    go.transform.localRotation = Quaternion.Euler(8f, 180f, 0f);
                    go.transform.localScale = i == (int)PlayerToolType.BambooTrough ? Vector3.one * 0.25f : Vector3.one * 0.62f;
                    if (i == (int)PlayerToolType.StoneAxe)
                    {
                        go.transform.localPosition = new Vector3(0.024f, -0.15f, -0.015f);
                        go.transform.localRotation = Quaternion.Euler(14f, -26f, 8f);
                        go.transform.localScale = Vector3.one * 0.72f;
                    }
                    foreach (var col in go.GetComponentsInChildren<Collider>()) Destroy(col);
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (i == (int)PlayerToolType.ResinTorch)
                    {
                        var lgo = new GameObject("TorchFlameLight");
                        lgo.transform.SetParent(go.transform, false);
                        lgo.transform.localPosition = new Vector3(0f, 0.75f, 0f);
                        _torchLight = lgo.AddComponent<Light>();
                        _torchLight.type = LightType.Point;
                        _torchLight.color = Palette.TorchFlame;
                        _torchLight.range = 6.5f;
                        _torchLight.intensity = 2.4f;
                    }
                    go.SetActive(false);
                    _spawnedModels[i] = go;
                }
            }
        }
        public void SelectTool(PlayerToolType tool)
        {
            _currentTool = tool;
            for (int i = 0; i < _spawnedModels.Length; i++)
            {
                if (_spawnedModels[i] != null) _spawnedModels[i].SetActive(i == (int)tool);
            }
        }
        public void SelectItem(ItemType item)
        {
            bool changed = item != _currentItem;
            _currentItem = item;
            int toolIdx = ResolveToolIndex(item);
            if (toolIdx >= 0) _currentTool = (PlayerToolType)toolIdx;
            for (int i = 0; i < _spawnedModels.Length; i++)
            {
                if (_spawnedModels[i] != null) _spawnedModels[i].SetActive(i == toolIdx);
            }
            if (_handAnim != null)
            {
                _handAnim.SetHeldTool(toolIdx >= 0);
                if (changed && toolIdx >= 0 && Application.isPlaying)
                {
                    _handAnim.TriggerAction(HandActionType.Equip);
                }
            }
        }
        public bool RequestPrimary(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (_handAnim == null) return ExecutePrimary(player, aimOrigin, aimDir);
            if (_handAnim.IsActionBusy) return false;
            HandActionType action = ResolvePrimaryAction(player, aimOrigin, aimDir);
            if (action == HandActionType.None) return false;
            return _handAnim.TriggerAction(action, () => PerformPrimaryImpact(player, aimOrigin, aimDir));
        }
        private HandActionType ResolvePrimaryAction(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (Physics.Raycast(aimOrigin, aimDir, out RaycastHit hit, 4.6f))
            {
                var tree = hit.collider.GetComponentInParent<HarvestableTree>();
                if (tree != null)
                {
                    if (player.ActiveItem != ItemType.StoneAxe)
                    {
                        if (player.Tutorial != null) player.Tutorial.ShowToast("Нужен каменный топор (крафт на [Q])", true);
                        return HandActionType.None;
                    }
                    return HandActionType.AxeChop;
                }
                var node = hit.collider.GetComponentInParent<HarvestableResourceNode>();
                if (node != null)
                {
                    if (node.Kind == ResourceNodeKind.Boulder)
                    {
                        if (player.ActiveItem != ItemType.StoneAxe)
                        {
                            if (player.Tutorial != null) player.Tutorial.ShowToast("Нужен каменный топор для колки камня [Q]", true);
                            return HandActionType.None;
                        }
                        return HandActionType.RockMine;
                    }
                    return player.ActiveItem == ItemType.StoneAxe ? HandActionType.AxeChop : HandActionType.BareHandGather;
                }
            }
            return player.ActiveItem switch
            {
                ItemType.StoneAxe => HandActionType.AxeChop,
                ItemType.BambooShovel => HandActionType.DigShovel,
                ItemType.DiggingStick => HandActionType.DigStick,
                ItemType.ClayBasket => HandActionType.SculptClay,
                ItemType.PlasterMix => HandActionType.SculptClay,
                ItemType.ClayJug => HandActionType.ScoopWater,
                ItemType.ResinTorch => HandActionType.SculptClay,
                ItemType.BambooTrough => HandActionType.SculptClay,
                _ => HandActionType.BareHandGather
            };
        }
        private bool PerformPrimaryImpact(IPlayerInteractor player, Vector3 fallbackOrigin, Vector3 fallbackDir)
        {
            Vector3 origin = fallbackOrigin;
            Vector3 dir = fallbackDir;
            Camera cam = Camera.main;
            if (cam != null)
            {
                origin = cam.transform.position;
                dir = cam.transform.forward;
            }
            return ExecutePrimary(player, origin, dir);
        }
        public bool ExecutePrimary(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (ItemRegistry.IsPlaceableBuildItem(player.ActiveItem))
            {
                if (_buildingSystem == null) _buildingSystem = Object.FindAnyObjectByType<BuildingPlacementSystem>();
                return _buildingSystem != null && _buildingSystem.TryPlaceCurrent(player, aimOrigin, aimDir);
            }
            if (player.VoxelWorld == null) return false;
            if (!Physics.Raycast(aimOrigin, aimDir, out RaycastHit hit, 5.2f)) return false;
            var mold = hit.collider.GetComponentInParent<ClayMoldStation>();
            if (mold != null)
            {
                if (player.ActiveItem == ItemType.ResinTorch)
                {
                    mold.AccelerateDrying(2.5f);
                    return true;
                }
                if (player.ActiveItem == ItemType.RawClay || player.ActiveItem == ItemType.PlasterMix || player.ActiveItem == ItemType.ClayBasket)
                {
                    return mold.Interact(player);
                }
            }
            var buildPiece = hit.collider.GetComponentInParent<ClayBuildPiece>();
            if (buildPiece != null)
            {
                if (_buildingSystem == null) _buildingSystem = Object.FindAnyObjectByType<BuildingPlacementSystem>();
                if (player.ActiveItem == ItemType.ClayBasket || player.ActiveItem == ItemType.PlasterMix)
                {
                    if (player.PlasterClayAmount < 0.2f)
                    {
                        if (player.Tutorial != null) player.Tutorial.ShowToast("Нужен глиняный раствор!", true);
                        return false;
                    }
                    bool changed = _buildingSystem != null && buildPiece.ApplyPlaster(_buildingSystem.PlasteredMaterial);
                    if (changed)
                    {
                        player.PlasterClayAmount = Mathf.Max(0f, player.PlasterClayAmount - 0.5f);
                        if (player.Tutorial != null) player.Tutorial.NotifyPlastered(6);
                    }
                    return changed;
                }
                if (player.ActiveItem == ItemType.ResinTorch)
                {
                    bool changed = _buildingSystem != null && buildPiece.ApplyFire(_buildingSystem.FiredMaterial);
                    if (changed && player.Tutorial != null) player.Tutorial.NotifyFired(4);
                    return changed;
                }
            }
            var tree = hit.collider.GetComponentInParent<HarvestableTree>();
            if (tree != null)
            {
                if (player.ActiveItem != ItemType.StoneAxe)
                {
                    if (player.Tutorial != null) player.Tutorial.ShowToast("Нужен каменный топор (крафт на [Q])", true);
                    return false;
                }
                float dmg = tree.IsFallenTrunk ? 35f : 32f;
                tree.TakeChopDamage(dmg, hit.point, aimDir);
                return true;
            }
            var node = hit.collider.GetComponentInParent<HarvestableResourceNode>();
            if (node != null)
            {
                if (!node.TryHarvest(player.ActiveItem, hit.point, aimDir, out string failReason))
                {
                    if (player.Tutorial != null && !string.IsNullOrEmpty(failReason)) player.Tutorial.ShowToast(failReason, true);
                    return false;
                }
                return true;
            }
            switch (player.ActiveItem)
            {
                case ItemType.DiggingStick:
                case ItemType.BambooShovel:
                {
                    if (player.VoxelWorld.CheckDigPermission(hit.point, out string reason) != DigPermission.Allowed)
                    {
                        if (player.Tutorial != null) player.Tutorial.ShowToast(reason, true);
                        return false;
                    }
                    bool isShovel = player.ActiveItem == ItemType.BambooShovel;
                    VoxelOpResult res;
                    if (player.DigMode == ShovelDigMode.FlatCut)
                    {
                        Vector3 half = isShovel ? new Vector3(0.68f, 0.32f, 0.68f) : new Vector3(0.42f, 0.24f, 0.42f);
                        float yaw = _buildingSystem != null ? _buildingSystem.GetDigYaw(aimDir) : Mathf.Round(Mathf.Atan2(aimDir.x, aimDir.z) * Mathf.Rad2Deg / 15f) * 15f;
                        Vector3 boxCenter = hit.point - Vector3.up * (half.y * 0.55f);
                        res = player.VoxelWorld.ApplyOp(new VoxelOp(boxCenter, half, yaw, isShovel ? 1.15f : 0.85f, VoxelOpMode.DigFlatBox, VoxelMaterialType.Air));
                    }
                    else
                    {
                        float radius = isShovel ? 0.74f : 0.46f;
                        float strength = isShovel ? 0.88f : 0.68f;
                        Vector3 pos = hit.point - hit.normal * (isShovel ? 0.16f : 0.11f);
                        res = player.VoxelWorld.ApplyOp(new VoxelOp(pos, radius, strength, VoxelOpMode.Dig, VoxelMaterialType.Air));
                    }
                    if (res.ModifiedVoxels > 0 && JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayDig(hit.point);
                    SpawnExcavatedDrops(res, hit.point + hit.normal * 0.25f, aimOrigin);
                    if (player.Tutorial != null && res.RawClayHarvested > 0) player.Tutorial.NotifyDigClay(res.RawClayHarvested);
                    return res.ModifiedVoxels > 0;
                }
                case ItemType.ClayBasket:
                case ItemType.PlasterMix:
                {
                    if (player.BasketMode == ClayBasketMode.AddClay)
                    {
                        if (player.PlasterClayAmount < 0.2f)
                        {
                            if (player.Tutorial != null) player.Tutorial.ShowToast("Нужен глиняный раствор!", true);
                            return false;
                        }
                        var res = player.VoxelWorld.ApplyOp(new VoxelOp(hit.point + hit.normal * 0.12f, 0.50f, 0.78f, VoxelOpMode.AddClay, VoxelMaterialType.PlasteredClay));
                        if (res.ModifiedVoxels > 0) player.PlasterClayAmount = Mathf.Max(0f, player.PlasterClayAmount - 0.5f);
                        return res.ModifiedVoxels > 0;
                    }
                    else
                    {
                        if (player.PlasterClayAmount < 0.1f)
                        {
                            if (player.Tutorial != null) player.Tutorial.ShowToast("Нужен глиняный раствор!", true);
                            return false;
                        }
                        var res = player.VoxelWorld.ApplyOp(new VoxelOp(hit.point, 0.70f, 0.90f, VoxelOpMode.Plaster, VoxelMaterialType.PlasteredClay));
                        if (res.PlasteredVoxels > 0)
                        {
                            player.PlasterClayAmount = Mathf.Max(0f, player.PlasterClayAmount - 0.25f);
                            if (player.Tutorial != null) player.Tutorial.NotifyPlastered(res.PlasteredVoxels);
                        }
                        return res.PlasteredVoxels > 0;
                    }
                }
                case ItemType.ClayJug:
                {
                    return TryUseJug(player, hit.point);
                }
                case ItemType.ResinTorch:
                {
                    var res = player.VoxelWorld.ApplyOp(new VoxelOp(hit.point, 0.74f, 1.0f, VoxelOpMode.Fire, VoxelMaterialType.FiredClay));
                    if (player.Tutorial != null && res.FiredVoxels > 0) player.Tutorial.NotifyFired(res.FiredVoxels);
                    return res.FiredVoxels > 0;
                }
                case ItemType.BambooTrough:
                {
                    if (_aqueductManager != null && player.Inventory != null && player.Inventory.GetCount(ItemType.BambooTrough) > 0)
                    {
                        Vector3 flatForward = new Vector3(aimDir.x, 0f, aimDir.z).normalized;
                        if (_aqueductManager.PlaceSegment(hit.point, flatForward))
                        {
                            player.Inventory.RemoveItem(ItemType.BambooTrough, 1);
                            return true;
                        }
                    }
                    return false;
                }
                default:
                    if (player.ActiveItem == ItemType.None && player.Tutorial != null)
                    {
                        player.Tutorial.ShowToast("Соберите ветки, камни и лианы [E], затем скрафтите инструмент [Q]", false);
                    }
                    return false;
            }
        }
        private void SpawnExcavatedDrops(VoxelOpResult res, Vector3 spawnCenter, Vector3 aimOrigin)
        {
            Vector3 toPlayer = (aimOrigin - spawnCenter);
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.01f) toPlayer.Normalize();
            _dirtAccum += res.DirtHarvested;
            _clayAccum += res.RawClayHarvested;
            _sandAccum += res.SandHarvested;
            EmitDropsForPool(ref _clayAccum, 2, ItemType.RawClay, spawnCenter, toPlayer);
            EmitDropsForPool(ref _sandAccum, 2, ItemType.Sand, spawnCenter, toPlayer);
            EmitDropsForPool(ref _dirtAccum, 2, ItemType.Dirt, spawnCenter, toPlayer);
        }
        private static void EmitDropsForPool(ref int accum, int threshold, ItemType itemType, Vector3 center, Vector3 toPlayer)
        {
            int spawnedThisStrike = 0;
            while (accum >= threshold && spawnedThisStrike < 3)
            {
                accum -= threshold;
                Vector3 jitter = new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(0.05f, 0.2f), Random.Range(-0.22f, 0.22f));
                Vector3 impulse = Vector3.up * Random.Range(1.8f, 2.9f) + toPlayer * Random.Range(0.4f, 1.1f) + Random.insideUnitSphere * 0.6f;
                WorldPickupItem.SpawnDrop(itemType, 1, center + jitter, impulse);
                spawnedThisStrike++;
            }
        }
        public bool RequestInteract(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            bool ok = ExecuteInteract(player, aimOrigin, aimDir);
            if (ok && _handAnim != null)
            {
                _handAnim.TriggerAction(player.ActiveItem == ItemType.ClayJug ? HandActionType.ScoopWater : HandActionType.Pickup);
            }
            return ok;
        }
        public bool ExecuteInteract(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (Physics.Raycast(aimOrigin, aimDir, out RaycastHit hit, 4.4f))
            {
                var pickup = hit.collider.GetComponentInParent<WorldPickupItem>();
                if (pickup != null && player.Inventory != null)
                {
                    bool ok = pickup.Collect(player.Inventory);
                    if (ok && JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
                    return ok;
                }
                var node = hit.collider.GetComponentInParent<HarvestableResourceNode>();
                if (node != null && node.Kind != ResourceNodeKind.Boulder)
                {
                    return node.TryHarvest(player.ActiveItem, hit.point, aimDir, out _);
                }
                var mold = hit.collider.GetComponentInParent<ClayMoldStation>();
                if (mold != null) return mold.Interact(player);
            }
            var nearby = FindClosestPickup(aimOrigin + aimDir * 1.4f, 2.4f);
            if (nearby != null && player.Inventory != null)
            {
                bool ok = nearby.Collect(player.Inventory);
                if (ok && JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
                return ok;
            }
            return TryUseJug(player, aimOrigin + aimDir * 2.2f);
        }
        public bool TryDismantleOrPickup(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (player == null || player.Inventory == null) return false;
            if (!Physics.Raycast(aimOrigin, aimDir, out RaycastHit hit, 4.8f)) return false;
            var mold = hit.collider.GetComponentInParent<ClayMoldStation>();
            if (mold != null) return mold.TryPickupEmpty(player);
            var piece = hit.collider.GetComponentInParent<ClayBuildPiece>();
            if (piece != null)
            {
                player.Inventory.AddItem(piece.GetItemType(), 1);
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
                Destroy(piece.gameObject);
                return true;
            }
            return false;
        }
        private static WorldPickupItem FindClosestPickup(Vector3 center, float radius)
        {
            Collider[] cols = Physics.OverlapSphere(center, radius);
            WorldPickupItem best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < cols.Length; i++)
            {
                var p = cols[i].GetComponentInParent<WorldPickupItem>();
                if (p == null) continue;
                float d = (p.transform.position - center).sqrMagnitude;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = p;
                }
            }
            return best;
        }
        private bool TryUseJug(IPlayerInteractor player, Vector3 targetPoint)
        {
            bool nearWater = (_waterSourcePoint != null && Vector3.Distance(targetPoint, _waterSourcePoint.position) < 6.5f)
                || VoxelWorldManager.IsUnderwater(targetPoint.x, targetPoint.z)
                || VoxelWorldManager.EvaluateTerrainHeight(targetPoint.x, targetPoint.z) < VoxelWorldManager.WaterLevelY + 0.45f;
            if (nearWater)
            {
                player.WaterInJug = player.MaxJugWater;
                if (player.Inventory != null) player.Inventory.HydrateAndHeal(35f, 5f);
                if (player.Tutorial != null)
                {
                    player.Tutorial.NotifyWaterScooped();
                    player.Tutorial.ShowToast("Кувшин наполнен водой", false);
                }
                return true;
            }
            return false;
        }
    }
}
