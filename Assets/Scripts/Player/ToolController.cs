using UnityEngine;
using IndusBuilder.Building;
using IndusBuilder.Core;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.Player
{
    public class ToolController : MonoBehaviour
    {
        [SerializeField] private GameObject[] _toolPrefabs = new GameObject[6];
        [SerializeField] private AqueductManager _aqueductManager;
        [SerializeField] private ClayMixPit _mixPit;
        [SerializeField] private Transform _waterSourcePoint;
        private readonly GameObject[] _spawnedModels = new GameObject[6];
        private Light _torchLight;
        private Transform _handAnchor;
        private float _swingTimer;
        private PlayerToolType _currentTool;
        public void Configure(GameObject[] toolPrefabs, AqueductManager aqueductManager, ClayMixPit mixPit, Transform waterSourcePoint)
        {
            _toolPrefabs = toolPrefabs;
            _aqueductManager = aqueductManager;
            _mixPit = mixPit;
            _waterSourcePoint = waterSourcePoint;
        }
        public void BindHandAnchor(Transform handAnchor)
        {
            _handAnchor = handAnchor;
            RebuildHandModels();
            SelectTool(_currentTool);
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
                    go.transform.localPosition = new Vector3(0f, -0.08f, 0.15f);
                    go.transform.localRotation = Quaternion.Euler(70f, 0f, 0f);
                    go.transform.localScale = i == (int)PlayerToolType.BambooTrough ? Vector3.one * 0.25f : Vector3.one * 0.55f;
                    foreach (var col in go.GetComponentsInChildren<Collider>()) Destroy(col);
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
        private void Update()
        {
            if (_handAnchor == null) return;
            if (_swingTimer > 0f)
            {
                _swingTimer = Mathf.Max(0f, _swingTimer - Time.deltaTime * 4.5f);
                float angle = Mathf.Sin(_swingTimer * Mathf.PI) * 38f;
                _handAnchor.localRotation = Quaternion.Euler(angle, 0f, 0f);
            }
            else
            {
                _handAnchor.localRotation = Quaternion.identity;
            }
        }
        public bool ExecutePrimary(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            _swingTimer = 1.0f;
            if (player.VoxelWorld == null) return false;
            if (!Physics.Raycast(aimOrigin, aimDir, out RaycastHit hit, 4.4f)) return false;
            switch (player.ActiveTool)
            {
                case PlayerToolType.DiggingStick:
                case PlayerToolType.BambooShovel:
                {
                    if (player.VoxelWorld.CheckDigPermission(hit.point, out string reason) != DigPermission.Allowed)
                    {
                        if (player.Tutorial != null) player.Tutorial.ShowToast(reason, true);
                        return false;
                    }
                    bool isShovel = player.ActiveTool == PlayerToolType.BambooShovel;
                    float radius = isShovel ? 0.72f : 0.42f;
                    float strength = isShovel ? 0.85f : 0.65f;
                    Vector3 pos = hit.point - hit.normal * (isShovel ? 0.15f : 0.1f);
                    var res = player.VoxelWorld.ApplyOp(new VoxelOp(pos, radius, strength, VoxelOpMode.Dig, VoxelMaterialType.Air));
                    player.RawClayCount += res.RawClayHarvested;
                    if (player.Tutorial != null && res.RawClayHarvested > 0) player.Tutorial.NotifyDigClay(res.RawClayHarvested);
                    return res.ModifiedVoxels > 0;
                }
                case PlayerToolType.ClayBasket:
                {
                    if (player.BasketMode == ClayBasketMode.AddClay)
                    {
                        if (player.PlasterClayAmount < 0.2f)
                        {
                            if (player.Tutorial != null) player.Tutorial.ShowToast("Нет готового раствора! Замешайте глину в яме.", true);
                            return false;
                        }
                        var res = player.VoxelWorld.ApplyOp(new VoxelOp(hit.point + hit.normal * 0.12f, 0.48f, 0.75f, VoxelOpMode.AddClay, VoxelMaterialType.PlasteredClay));
                        if (res.ModifiedVoxels > 0) player.PlasterClayAmount = Mathf.Max(0f, player.PlasterClayAmount - 0.5f);
                        return res.ModifiedVoxels > 0;
                    }
                    else
                    {
                        if (player.PlasterClayAmount < 0.1f)
                        {
                            if (player.Tutorial != null) player.Tutorial.ShowToast("Нет готового раствора! Замешайте глину в яме.", true);
                            return false;
                        }
                        var res = player.VoxelWorld.ApplyOp(new VoxelOp(hit.point, 0.68f, 0.9f, VoxelOpMode.Plaster, VoxelMaterialType.PlasteredClay));
                        if (res.PlasteredVoxels > 0)
                        {
                            player.PlasterClayAmount = Mathf.Max(0f, player.PlasterClayAmount - 0.25f);
                            if (player.Tutorial != null) player.Tutorial.NotifyPlastered(res.PlasteredVoxels);
                        }
                        return res.PlasteredVoxels > 0;
                    }
                }
                case PlayerToolType.ClayJug:
                {
                    return TryUseJug(player, hit.point);
                }
                case PlayerToolType.ResinTorch:
                {
                    var res = player.VoxelWorld.ApplyOp(new VoxelOp(hit.point, 0.72f, 1.0f, VoxelOpMode.Fire, VoxelMaterialType.FiredClay));
                    if (player.Tutorial != null && res.FiredVoxels > 0) player.Tutorial.NotifyFired(res.FiredVoxels);
                    return res.FiredVoxels > 0;
                }
                case PlayerToolType.BambooTrough:
                {
                    if (_aqueductManager != null)
                    {
                        Vector3 flatForward = new Vector3(aimDir.x, 0f, aimDir.z).normalized;
                        _aqueductManager.PlaceSegment(hit.point, flatForward);
                        return true;
                    }
                    return false;
                }
                default:
                    return false;
            }
        }
        public bool ExecuteInteract(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (Physics.Raycast(aimOrigin, aimDir, out RaycastHit hit, 4.0f))
            {
                var pit = hit.collider.GetComponentInParent<ClayMixPit>();
                if (pit != null) return pit.Interact(player);
            }
            if (_mixPit != null && Vector3.Distance(player.HandAnchor.position, _mixPit.transform.position) < 2.8f)
            {
                return _mixPit.Interact(player);
            }
            return TryUseJug(player, aimOrigin + aimDir * 2.0f);
        }
        private bool TryUseJug(IPlayerInteractor player, Vector3 targetPoint)
        {
            if (_mixPit != null && Vector3.Distance(targetPoint, _mixPit.transform.position) < 2.5f && player.WaterInJug > 0.05f)
            {
                return _mixPit.Interact(player);
            }
            bool nearCreek = (_waterSourcePoint != null && Vector3.Distance(targetPoint, _waterSourcePoint.position) < 6.0f)
                || (Mathf.Abs(targetPoint.z - VoxelWorldManager.EvaluateCreekCenterZ(targetPoint.x)) < 2.5f && targetPoint.y > 1.3f);
            if (nearCreek)
            {
                player.WaterInJug = player.MaxJugWater;
                if (player.Tutorial != null)
                {
                    player.Tutorial.NotifyWaterScooped();
                    player.Tutorial.ShowToast("Кувшин наполнен водой из ручья", false);
                }
                return true;
            }
            return false;
        }
    }
}
