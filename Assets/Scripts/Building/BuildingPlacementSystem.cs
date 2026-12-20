using System.Collections.Generic;
using UnityEngine;
using IndusBuilder.Audio;
using IndusBuilder.Inventory;
using IndusBuilder.Player;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.Building
{
    public class BuildingPlacementSystem : MonoBehaviour
    {
        public const float BucketScoopRadius = 0.85f;
        [SerializeField] private PlayerRigSwitcher _rig;
        [SerializeField] private GameObject _moldBrickPrefab;
        [SerializeField] private GameObject _moldBlockPrefab;
        [SerializeField] private GameObject _clayBrickPrefab;
        [SerializeField] private GameObject _clayWallBlockPrefab;
        [SerializeField] private GameObject _claySlabPrefab;
        [SerializeField] private GameObject _clayStairsPrefab;
        [SerializeField] private GameObject _clayPillarPrefab;
        [SerializeField] private GameObject _clayArchPrefab;
        [SerializeField] private GameObject _stickFrameWallPrefab;
        [SerializeField] private GameObject _stickFrameRoofPrefab;
        [SerializeField] private GameObject _workbenchPrefab;
        [SerializeField] private GameObject _campfirePrefab;
        [SerializeField] private GameObject _clayKilnPrefab;
        [SerializeField] private GameObject _storageChestPrefab;
        [SerializeField] private GameObject _standingTorchPrefab;
        [SerializeField] private GameObject _thatchRoofPrefab;
        [SerializeField] private GameObject _woodBeamPrefab;
        [SerializeField] private GameObject _windowWallPrefab;
        [SerializeField] private GameObject _bambooDoorPrefab;
        [SerializeField] private GameObject _leafBedrollPrefab;
        [SerializeField] private Material _rawClayMat;
        [SerializeField] private Material _plasteredClayMat;
        [SerializeField] private Material _firedClayMat;
        private Material _ghostValidMat;
        private Material _ghostInvalidMat;
        private Material _limePlasterMat;
        private GameObject _digBoxGhost;
        private GameObject _digSphereGhost;
        private GameObject _bucketScoopGhost;
        private GameObject _pieceGhost;
        private GameObject _relativeGridObj;
        private GameObject _gridCellHighlight;
        private Material _gridLineMat;
        private Material _gridCellMat;
        private ItemType _pieceGhostType = ItemType.None;
        private float _yawOffset;
        private float _previewAlpha = 0.18f;
        private bool _hasValidPlacement;
        private bool _relativeGridActive;
        private Vector3 _ghostPos;
        private Quaternion _ghostRot = Quaternion.identity;
        private readonly List<Renderer> _ghostRenderers = new List<Renderer>();
        public bool IsRelativeGridActive => _relativeGridActive;
        public void SetRelativeGridActive(bool active)
        {
            _relativeGridActive = active;
            if (!active) HideRelativeGrid();
        }
        public void ConfigureStations(GameObject workbench, GameObject campfire, GameObject kiln, GameObject chest, GameObject standingTorch)
        {
            _workbenchPrefab = workbench;
            _campfirePrefab = campfire;
            _clayKilnPrefab = kiln;
            _storageChestPrefab = chest;
            _standingTorchPrefab = standingTorch;
        }
        public void ConfigureBuildingTier2(GameObject thatchRoof, GameObject woodBeam, GameObject windowWall, GameObject bambooDoor)
        {
            _thatchRoofPrefab = thatchRoof;
            _woodBeamPrefab = woodBeam;
            _windowWallPrefab = windowWall;
            _bambooDoorPrefab = bambooDoor;
        }
        public void ConfigureBedroll(GameObject leafBedroll)
        {
            _leafBedrollPrefab = leafBedroll;
        }
        public Material RawClayMaterial => _rawClayMat;
        public Material PlasteredMaterial => _plasteredClayMat;
        public Material FiredMaterial => _firedClayMat;
        public Material LimePlasterMaterial
        {
            get
            {
                if (_limePlasterMat == null)
                {
                    var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    _limePlasterMat = new Material(sh);
                    Color c = new Color(0.925f, 0.914f, 0.878f, 1f);
                    _limePlasterMat.SetColor("_BaseColor", c);
                    _limePlasterMat.color = c;
                    _limePlasterMat.SetFloat("_Smoothness", 0.18f);
                }
                return _limePlasterMat;
            }
        }
        public Material GhostValidMaterial
        {
            get
            {
                EnsureGhostMaterials();
                return _ghostValidMat;
            }
        }
        public Material GhostInvalidMaterial
        {
            get
            {
                EnsureGhostMaterials();
                return _ghostInvalidMat;
            }
        }
        public bool IsDigPreviewActive => (_digBoxGhost != null && _digBoxGhost.activeSelf) || (_digSphereGhost != null && _digSphereGhost.activeSelf);
        public bool IsBucketPreviewActive => _bucketScoopGhost != null && _bucketScoopGhost.activeSelf;
        public Vector3 BucketPreviewCenter => _bucketScoopGhost != null ? _bucketScoopGhost.transform.position : Vector3.zero;
        public Color ValidGhostColor => _ghostValidMat != null ? _ghostValidMat.color : Color.clear;
        public bool HasValidPlacement => _hasValidPlacement;
        private void Awake()
        {
            var ff = GetComponent<FreeformFrameSystem>();
            if (ff == null) ff = gameObject.AddComponent<FreeformFrameSystem>();
            ff.BindBuildingSystem(this);
        }
        public void Configure(PlayerRigSwitcher rig, GameObject moldBrick, GameObject moldBlock, GameObject brick, GameObject wallBlock, GameObject slab, GameObject stairs, GameObject pillar, GameObject arch, Material rawClay, Material plastered, Material fired)
        {
            _rig = rig;
            _moldBrickPrefab = moldBrick;
            _moldBlockPrefab = moldBlock;
            _clayBrickPrefab = brick;
            _clayWallBlockPrefab = wallBlock;
            _claySlabPrefab = slab;
            _clayStairsPrefab = stairs;
            _clayPillarPrefab = pillar;
            _clayArchPrefab = arch;
            _rawClayMat = rawClay;
            _plasteredClayMat = plastered;
            _firedClayMat = fired;
        }
        public void ConfigureFrames(GameObject wallFrame, GameObject roofFrame)
        {
            _stickFrameWallPrefab = wallFrame;
            _stickFrameRoofPrefab = roofFrame;
        }
        private void EnsureGhostMaterials()
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Sprites/Default");
            if (_ghostValidMat == null)
            {
                _ghostValidMat = MakeGhostMat(sh, new Color(0.36f, 0.78f, 0.98f, _previewAlpha));
            }
            if (_ghostInvalidMat == null)
            {
                _ghostInvalidMat = MakeGhostMat(sh, new Color(0.92f, 0.30f, 0.26f, Mathf.Clamp(_previewAlpha + 0.04f, 0.12f, 0.45f)));
            }
        }
        public void SetPreviewAlpha(float alpha)
        {
            _previewAlpha = Mathf.Clamp(alpha, 0.08f, 0.38f);
            if (_ghostValidMat != null)
            {
                Color vc = new Color(0.36f, 0.78f, 0.98f, _previewAlpha);
                _ghostValidMat.SetColor("_BaseColor", vc);
                _ghostValidMat.color = vc;
            }
            if (_ghostInvalidMat != null)
            {
                Color ic = new Color(0.92f, 0.30f, 0.26f, Mathf.Clamp(_previewAlpha + 0.04f, 0.12f, 0.45f));
                _ghostInvalidMat.SetColor("_BaseColor", ic);
                _ghostInvalidMat.color = ic;
            }
        }
        private static Material MakeGhostMat(Shader sh, Color col)
        {
            var m = sh != null ? new Material(sh) : IndusBuilder.Player.ToolController.CreateSafeMaterial(true, col);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_AlphaClip", 0f);
            m.SetFloat("_ZWrite", 0f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_SrcBlendAlpha", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlendAlpha", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            m.SetColor("_BaseColor", col);
            m.color = col;
            return m;
        }
        private void EnsureBucketGhost()
        {
            EnsureGhostMaterials();
            if (_bucketScoopGhost == null)
            {
                _bucketScoopGhost = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _bucketScoopGhost.name = "BucketScoopPreview";
                var c = _bucketScoopGhost.GetComponent<Collider>();
                if (c != null) Destroy(c);
                var r = _bucketScoopGhost.GetComponent<Renderer>();
                r.sharedMaterial = _ghostValidMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _bucketScoopGhost.SetActive(false);
            }
        }
        private void EnsureDigGhosts()
        {
            EnsureGhostMaterials();
            if (_digBoxGhost == null)
            {
                _digBoxGhost = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _digBoxGhost.name = "DigFlatBoxPreview";
                var c = _digBoxGhost.GetComponent<Collider>();
                if (c != null) Destroy(c);
                var r = _digBoxGhost.GetComponent<Renderer>();
                r.sharedMaterial = _ghostValidMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _digBoxGhost.SetActive(false);
            }
            if (_digSphereGhost == null)
            {
                _digSphereGhost = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                _digSphereGhost.name = "DigSpherePreview";
                var c = _digSphereGhost.GetComponent<Collider>();
                if (c != null) Destroy(c);
                var r = _digSphereGhost.GetComponent<Renderer>();
                r.sharedMaterial = _ghostValidMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _digSphereGhost.SetActive(false);
            }
        }
        public void RotatePreview(float deltaDeg)
        {
            _yawOffset = Mathf.Repeat(_yawOffset + deltaDeg, 360f);
        }
        public float GetDigYaw(Vector3 aimDir)
        {
            Vector3 flat = new Vector3(aimDir.x, 0f, aimDir.z);
            if (flat.sqrMagnitude < 0.001f) flat = Vector3.forward;
            float baseYaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            return Mathf.Round(baseYaw / 15f) * 15f + _yawOffset;
        }
        private void Update()
        {
            if (_rig == null) _rig = Object.FindAnyObjectByType<PlayerRigSwitcher>();
            if (_rig == null || _rig.IsPaused)
            {
                HideAllPreviews();
                return;
            }
            Camera cam = Camera.main;
            if (cam == null)
            {
                HideAllPreviews();
                return;
            }
            RefreshPreview(_rig, cam.transform.position, cam.transform.forward);
        }
        public void RefreshPreview(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            ItemType item = player.ActiveItem;
            if (FreeformFrameSystem.Instance != null)
            {
                FreeformFrameSystem.Instance.RefreshPreview(player, aimOrigin, aimDir);
            }
            if (FreeformFrameSystem.IsFramePoleItem(item))
            {
                HideAllPreviews(false);
                return;
            }
            bool isDigTool = ItemRegistry.IsDigTool(item);
            bool isBucket = item == ItemType.ClayBucket;
            bool isBuild = ItemRegistry.IsPlaceableBuildItem(item);
            if (!isDigTool && !isBucket && !isBuild)
            {
                HideAllPreviews();
                return;
            }
            if (isBucket)
            {
                HideDigGhosts();
                HidePieceGhost();
                HideRelativeGrid();
                _hasValidPlacement = false;
                if (!TryRaycastSkippingPickups(aimOrigin, aimDir, 5.2f, out RaycastHit bucketHit) || bucketHit.collider.GetComponentInParent<ClayMoldStation>() != null)
                {
                    HideBucketGhost();
                    return;
                }
                EnsureBucketGhost();
                _bucketScoopGhost.transform.position = bucketHit.point + Vector3.up * 0.05f;
                Vector3 upN = bucketHit.normal.y > 0.35f ? bucketHit.normal : Vector3.up;
                _bucketScoopGhost.transform.rotation = Quaternion.FromToRotation(Vector3.up, upN);
                _bucketScoopGhost.transform.localScale = new Vector3(BucketScoopRadius * 2f, 0.07f, BucketScoopRadius * 2f);
                _bucketScoopGhost.GetComponent<Renderer>().sharedMaterial = _ghostValidMat;
                _bucketScoopGhost.SetActive(true);
                return;
            }
            if (isDigTool)
            {
                HideBucketGhost();
                HidePieceGhost();
                HideRelativeGrid();
                _hasValidPlacement = false;
                if (!TryRaycastSkippingPickups(aimOrigin, aimDir, 5.2f, out RaycastHit digHit) || digHit.collider.GetComponentInParent<VoxelChunk>() == null || player.VoxelWorld == null)
                {
                    HideDigGhosts();
                    return;
                }
                EnsureDigGhosts();
                bool allowed = player.VoxelWorld.CheckDigPermission(digHit.point, out _) == DigPermission.Allowed;
                bool isShovel = item == ItemType.BambooShovel;
                bool isPick = ItemRegistry.IsPickaxeItem(item);
                Material mat = allowed ? _ghostValidMat : _ghostInvalidMat;
                if (player.DigMode == ShovelDigMode.FlatCut)
                {
                    if (_digSphereGhost != null) _digSphereGhost.SetActive(false);
                    Vector3 half = isShovel ? new Vector3(0.46f, 0.28f, 0.46f) : (isPick ? new Vector3(0.38f, 0.26f, 0.38f) : new Vector3(0.30f, 0.20f, 0.30f));
                    float yaw = GetDigYaw(aimDir);
                    _digBoxGhost.transform.position = digHit.point - Vector3.up * 0.18f;
                    _digBoxGhost.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    _digBoxGhost.transform.localScale = half * 2f;
                    _digBoxGhost.GetComponent<Renderer>().sharedMaterial = mat;
                    _digBoxGhost.SetActive(true);
                }
                else
                {
                    if (_digBoxGhost != null) _digBoxGhost.SetActive(false);
                    float r = isShovel ? 0.52f : (isPick ? 0.44f : 0.36f);
                    _digSphereGhost.transform.position = digHit.point - digHit.normal * (isShovel ? 0.16f : 0.12f);
                    _digSphereGhost.transform.localScale = Vector3.one * (r * 2f);
                    _digSphereGhost.GetComponent<Renderer>().sharedMaterial = mat;
                    _digSphereGhost.SetActive(true);
                }
                return;
            }
            if (!Physics.Raycast(aimOrigin, aimDir, out RaycastHit hit, 5.2f))
            {
                HideAllPreviews();
                return;
            }
            HideDigGhosts();
            HideBucketGhost();
            EnsurePieceGhost(item);
            if (_pieceGhost == null)
            {
                _hasValidPlacement = false;
                return;
            }
            Vector3 size = GetPieceSize(item);
            if (_relativeGridActive && TryFindNearestAnchorBlock(hit.point, 12f, out Transform anchor, out Vector3 anchorSize))
            {
                Vector3 lp = anchor.InverseTransformPoint(hit.point);
                lp.x = Mathf.Round(lp.x / 0.5f) * 0.5f;
                lp.z = Mathf.Round(lp.z / 0.5f) * 0.5f;
                float stepY = Mathf.Max(0.25f, anchorSize.y);
                lp.y = Mathf.Abs(lp.y) < anchorSize.y * 0.65f ? 0f : Mathf.Round(lp.y / stepY) * stepY;
                _ghostPos = anchor.TransformPoint(lp);
                float snapRotY = Mathf.Round(_yawOffset / 90f) * 90f;
                _ghostRot = anchor.rotation * Quaternion.Euler(0f, snapRotY, 0f);
                _hasValidPlacement = true;
                EnsureRelativeGrid();
                _relativeGridObj.transform.position = anchor.position + anchor.up * (lp.y + 0.04f);
                _relativeGridObj.transform.rotation = anchor.rotation;
                _relativeGridObj.SetActive(true);
                _gridCellHighlight.transform.position = _ghostPos + anchor.up * 0.055f;
                _gridCellHighlight.transform.rotation = _ghostRot;
                _gridCellHighlight.transform.localScale = new Vector3(Mathf.Max(0.32f, size.x), 1f, Mathf.Max(0.32f, size.z));
                _gridCellHighlight.SetActive(true);
            }
            else
            {
                HideRelativeGrid();
                var targetPiece = hit.collider.GetComponentInParent<ClayBuildPiece>();
                var targetFrame = hit.collider.GetComponentInParent<StickFramePiece>();
                Transform snapTarget = targetPiece != null ? targetPiece.transform : (targetFrame != null ? targetFrame.transform : null);
                Vector3 snapSize = targetPiece != null ? targetPiece.BoundsSize : (targetFrame != null ? targetFrame.BoundsSize : Vector3.zero);
                if (snapTarget != null && !ItemRegistry.IsMoldItem(item) && !ItemRegistry.IsCampStationItem(item))
                {
                    Vector3 localN = snapTarget.InverseTransformDirection(hit.normal);
                    Vector3 axisDir;
                    float tExt;
                    float pExt;
                    if (Mathf.Abs(localN.y) >= Mathf.Abs(localN.x) && Mathf.Abs(localN.y) >= Mathf.Abs(localN.z))
                    {
                        float yOff = localN.y >= 0f ? snapSize.y : -size.y;
                        _ghostPos = snapTarget.position + snapTarget.up * yOff;
                    }
                    else if (Mathf.Abs(localN.x) >= Mathf.Abs(localN.z))
                    {
                        axisDir = localN.x >= 0f ? snapTarget.right : -snapTarget.right;
                        tExt = snapSize.x * 0.5f;
                        pExt = size.x * 0.5f;
                        _ghostPos = snapTarget.position + axisDir * (tExt + pExt);
                    }
                    else
                    {
                        axisDir = localN.z >= 0f ? snapTarget.forward : -snapTarget.forward;
                        tExt = snapSize.z * 0.5f;
                        pExt = size.z * 0.5f;
                        _ghostPos = snapTarget.position + axisDir * (tExt + pExt);
                    }
                    float snapRotY = Mathf.Round(_yawOffset / 90f) * 90f;
                    _ghostRot = snapTarget.rotation * Quaternion.Euler(0f, snapRotY, 0f);
                    _hasValidPlacement = true;
                }
                else
                {
                    float yaw = GetDigYaw(aimDir);
                    _ghostPos = hit.point;
                    _ghostRot = Quaternion.Euler(0f, yaw + GetModelYawOffset(item), 0f);
                    _hasValidPlacement = hit.normal.y > 0.35f;
                }
            }
            _pieceGhost.transform.position = _ghostPos;
            _pieceGhost.transform.rotation = _ghostRot;
            ApplyGhostMaterial(_hasValidPlacement ? _ghostValidMat : _ghostInvalidMat);
            _pieceGhost.SetActive(true);
        }
        public bool TryPlaceCurrent(IPlayerInteractor player, Vector3 aimOrigin, Vector3 aimDir)
        {
            if (player == null || player.Inventory == null) return false;
            ItemType item = player.ActiveItem;
            if (!ItemRegistry.IsPlaceableBuildItem(item)) return false;
            RefreshPreview(player, aimOrigin, aimDir);
            if (!_hasValidPlacement || player.Inventory.GetCount(item) <= 0) return false;
            GameObject prefab = GetPrefab(item);
            if (prefab == null) return false;
            var go = SpawnPlacedObject(item, _ghostPos, _ghostRot);
            if (go == null) return false;
            player.Inventory.RemoveItem(item, 1);
            if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayDig(_ghostPos);
            if (!IndusBuilder.Networking.CoopNetworkManager.ApplyingRemote && IndusBuilder.Networking.CoopNetworkManager.IsOnlineActive) IndusBuilder.Networking.CoopNetworkManager.Instance.BroadcastPlacePiece(item, _ghostPos, _ghostRot.eulerAngles.y);
            return true;
        }
        public GameObject SpawnPlacedObject(ItemType item, Vector3 pos, Quaternion rot)
        {
            GameObject prefab = GetPrefab(item);
            if (prefab == null) return null;
            var go = Instantiate(prefab, pos, rot);
            go.name = $"Placed_{item}";
            Vector3 size = GetPieceSize(item);
            var existingCols = go.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < existingCols.Length; i++) Destroy(existingCols[i]);
            if (item == ItemType.BambooDoor)
            {
                var door = go.AddComponent<InteractiveDoorPiece>();
                door.Configure(size);
                return go;
            }
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
            bc.center = new Vector3(0f, size.y * 0.5f, 0f);
            if (ItemRegistry.IsMoldItem(item))
            {
                var station = go.AddComponent<ClayMoldStation>();
                station.Configure(item == ItemType.ClayMoldBrick ? MoldKind.BrickMold : MoldKind.BlockMold);
            }
            else if (ItemRegistry.IsCampStationItem(item))
            {
                var station = go.AddComponent<CampStationPiece>();
                CampStationKind sk = item switch
                {
                    ItemType.Workbench => CampStationKind.Workbench,
                    ItemType.Campfire => CampStationKind.Campfire,
                    ItemType.ClayKiln => CampStationKind.ClayKiln,
                    ItemType.LeafBedroll => CampStationKind.LeafBedroll,
                    _ => CampStationKind.StorageChest
                };
                station.Configure(sk, size);
            }
            else if (ItemRegistry.IsStickFrameItem(item))
            {
                var frame = go.AddComponent<StickFramePiece>();
                frame.Configure(item == ItemType.StickFrameWall ? StickFrameKind.Wall : StickFrameKind.Roof, size, _rawClayMat);
            }
            else
            {
                var piece = go.AddComponent<ClayBuildPiece>();
                Material startMat = (item == ItemType.ThatchRoof || item == ItemType.WoodBeam || item == ItemType.WindowWall) ? null : _rawClayMat;
                piece.Configure(ItemToBuildKind(item), size, startMat);
                piece.RecalculateStability(true);
            }
            return go;
        }
        private void EnsurePieceGhost(ItemType item)
        {
            EnsureGhostMaterials();
            if (_pieceGhost != null && _pieceGhostType == item) return;
            if (_pieceGhost != null) Destroy(_pieceGhost);
            _ghostRenderers.Clear();
            _pieceGhostType = item;
            GameObject prefab = GetPrefab(item);
            if (prefab == null) return;
            _pieceGhost = Instantiate(prefab);
            _pieceGhost.name = "BuildPieceGhost";
            foreach (var c in _pieceGhost.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (var r in _pieceGhost.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _ghostRenderers.Add(r);
            }
            ApplyGhostMaterial(_ghostValidMat);
            _pieceGhost.SetActive(false);
        }
        private void ApplyGhostMaterial(Material mat)
        {
            for (int i = 0; i < _ghostRenderers.Count; i++)
            {
                if (_ghostRenderers[i] != null) _ghostRenderers[i].sharedMaterial = mat;
            }
        }
        private void HideDigGhosts()
        {
            if (_digBoxGhost != null) _digBoxGhost.SetActive(false);
            if (_digSphereGhost != null) _digSphereGhost.SetActive(false);
        }
        private void HideBucketGhost()
        {
            if (_bucketScoopGhost != null) _bucketScoopGhost.SetActive(false);
        }
        private void HidePieceGhost()
        {
            if (_pieceGhost != null) _pieceGhost.SetActive(false);
        }
        private static bool TryRaycastSkippingPickups(Vector3 origin, Vector3 dir, float maxDist, out RaycastHit bestHit)
        {
            var hits = Physics.RaycastAll(origin, dir, maxDist);
            float bestDist = float.MaxValue;
            bestHit = default;
            bool found = false;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider.GetComponentInParent<WorldPickupItem>() != null) continue;
                if (hits[i].distance < bestDist)
                {
                    bestDist = hits[i].distance;
                    bestHit = hits[i];
                    found = true;
                }
            }
            return found;
        }
        public GameObject SpawnStandingTorch(Vector3 pos, Quaternion rot)
        {
            if (_standingTorchPrefab == null) return null;
            var go = Instantiate(_standingTorchPrefab, pos, rot);
            go.name = "Placed_StandingTorch";
            var existingCols = go.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < existingCols.Length; i++) Destroy(existingCols[i]);
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.24f, 0.95f, 0.24f);
            bc.center = new Vector3(0f, 0.475f, 0f);
            var st = go.AddComponent<CampStationPiece>();
            st.Configure(CampStationKind.StandingTorch, new Vector3(0.24f, 0.95f, 0.24f));
            return go;
        }
        private static bool TryFindNearestAnchorBlock(Vector3 aimPoint, float maxRadius, out Transform anchor, out Vector3 anchorSize)
        {
            anchor = null;
            anchorSize = Vector3.one;
            float bestSq = maxRadius * maxRadius;
            var cols = Physics.OverlapSphere(aimPoint, maxRadius);
            for (int i = 0; i < cols.Length; i++)
            {
                var c = cols[i];
                if (c == null) continue;
                var bp = c.GetComponentInParent<ClayBuildPiece>();
                if (bp != null)
                {
                    float d = (bp.transform.position - aimPoint).sqrMagnitude;
                    if (d < bestSq) { bestSq = d; anchor = bp.transform; anchorSize = bp.BoundsSize; }
                    continue;
                }
                var sf = c.GetComponentInParent<StickFramePiece>();
                if (sf != null)
                {
                    float d = (sf.transform.position - aimPoint).sqrMagnitude;
                    if (d < bestSq) { bestSq = d; anchor = sf.transform; anchorSize = sf.BoundsSize; }
                    continue;
                }
                var st = c.GetComponentInParent<CampStationPiece>();
                if (st != null && st.Kind != CampStationKind.StandingTorch)
                {
                    float d = (st.transform.position - aimPoint).sqrMagnitude;
                    if (d < bestSq) { bestSq = d; anchor = st.transform; anchorSize = st.BoundsSize; }
                    continue;
                }
                var dp = c.GetComponentInParent<InteractiveDoorPiece>();
                if (dp != null)
                {
                    float d = (dp.transform.position - aimPoint).sqrMagnitude;
                    if (d < bestSq) { bestSq = d; anchor = dp.transform; anchorSize = dp.BoundsSize; }
                }
            }
            return anchor != null;
        }
        private void EnsureRelativeGrid()
        {
            if (_relativeGridObj != null && _gridCellHighlight != null) return;
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Sprites/Default");
            if (_gridLineMat == null) _gridLineMat = MakeGhostMat(sh, new Color(0.38f, 0.84f, 1.0f, 0.56f));
            if (_gridCellMat == null) _gridCellMat = MakeGhostMat(sh, new Color(0.55f, 0.94f, 1.0f, 0.34f));
            if (_relativeGridObj == null)
            {
                _relativeGridObj = new GameObject("RelativeBuildGrid");
                var mf = _relativeGridObj.AddComponent<MeshFilter>();
                var mr = _relativeGridObj.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _gridLineMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mf.sharedMesh = BuildGridQuadMesh(5.0f, 1.0f, 0.022f);
                _relativeGridObj.SetActive(false);
            }
            if (_gridCellHighlight == null)
            {
                _gridCellHighlight = new GameObject("RelativeGridCell");
                var mf = _gridCellHighlight.AddComponent<MeshFilter>();
                var mr = _gridCellHighlight.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _gridCellMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var m = new Mesh();
                m.vertices = new[]
                {
                    new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f),
                    new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f)
                };
                m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                m.RecalculateNormals();
                mf.sharedMesh = m;
                _gridCellHighlight.SetActive(false);
            }
        }
        private static Mesh BuildGridQuadMesh(float halfExtent, float step, float thickness)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            float ht = thickness * 0.5f;
            for (float p = -halfExtent; p <= halfExtent + 0.001f; p += step)
            {
                bool isMajor = Mathf.Abs(p) < 0.01f;
                float w = isMajor ? ht * 2.2f : ht;
                int b1 = verts.Count;
                verts.Add(new Vector3(p - w, 0f, -halfExtent));
                verts.Add(new Vector3(p - w, 0f, halfExtent));
                verts.Add(new Vector3(p + w, 0f, halfExtent));
                verts.Add(new Vector3(p + w, 0f, -halfExtent));
                tris.Add(b1); tris.Add(b1 + 1); tris.Add(b1 + 2);
                tris.Add(b1); tris.Add(b1 + 2); tris.Add(b1 + 3);
                int b2 = verts.Count;
                verts.Add(new Vector3(-halfExtent, 0f, p - w));
                verts.Add(new Vector3(-halfExtent, 0f, p + w));
                verts.Add(new Vector3(halfExtent, 0f, p + w));
                verts.Add(new Vector3(halfExtent, 0f, p - w));
                tris.Add(b2); tris.Add(b2 + 1); tris.Add(b2 + 2);
                tris.Add(b2); tris.Add(b2 + 2); tris.Add(b2 + 3);
            }
            var mesh = new Mesh();
            mesh.name = "RelativeGridMesh";
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
        private void HideRelativeGrid()
        {
            if (_relativeGridObj != null) _relativeGridObj.SetActive(false);
            if (_gridCellHighlight != null) _gridCellHighlight.SetActive(false);
        }
        private void HideAllPreviews(bool hideFreeform = true)
        {
            HideDigGhosts();
            HideBucketGhost();
            HidePieceGhost();
            HideRelativeGrid();
            if (hideFreeform && FreeformFrameSystem.Instance != null) FreeformFrameSystem.Instance.HideAll();
            _hasValidPlacement = false;
        }
        public GameObject GetPrefab(ItemType item)
        {
            return item switch
            {
                ItemType.ClayMoldBrick => _moldBrickPrefab,
                ItemType.ClayMoldBlock => _moldBlockPrefab,
                ItemType.ClayBrick => _clayBrickPrefab,
                ItemType.ClayWallBlock => _clayWallBlockPrefab,
                ItemType.ClaySlab => _claySlabPrefab,
                ItemType.ClayStairs => _clayStairsPrefab,
                ItemType.ClayPillar => _clayPillarPrefab,
                ItemType.ClayArch => _clayArchPrefab,
                ItemType.StickFrameWall => _stickFrameWallPrefab,
                ItemType.StickFrameRoof => _stickFrameRoofPrefab,
                ItemType.Workbench => _workbenchPrefab,
                ItemType.Campfire => _campfirePrefab,
                ItemType.ClayKiln => _clayKilnPrefab,
                ItemType.StorageChest => _storageChestPrefab,
                ItemType.ThatchRoof => _thatchRoofPrefab,
                ItemType.WoodBeam => _woodBeamPrefab,
                ItemType.WindowWall => _windowWallPrefab,
                ItemType.BambooDoor => _bambooDoorPrefab,
                ItemType.LeafBedroll => _leafBedrollPrefab,
                _ => null
            };
        }
        public static float GetModelYawOffset(ItemType item)
        {
            return item switch
            {
                ItemType.ClayKiln => 180f,
                ItemType.StorageChest => 180f,
                ItemType.Workbench => 180f,
                ItemType.LeafBedroll => 180f,
                _ => 0f
            };
        }
        public static BuildPieceKind ItemToBuildKind(ItemType item)
        {
            return item switch
            {
                ItemType.ClayBrick => BuildPieceKind.Brick,
                ItemType.ClayWallBlock => BuildPieceKind.WallBlock,
                ItemType.ClaySlab => BuildPieceKind.Slab,
                ItemType.ClayStairs => BuildPieceKind.Stairs,
                ItemType.ClayPillar => BuildPieceKind.Pillar,
                ItemType.ClayArch => BuildPieceKind.Arch,
                ItemType.ThatchRoof => BuildPieceKind.ThatchRoof,
                ItemType.WoodBeam => BuildPieceKind.WoodBeam,
                ItemType.WindowWall => BuildPieceKind.WindowWall,
                _ => BuildPieceKind.WallBlock
            };
        }
        public static Vector3 GetPieceSize(ItemType item)
        {
            return item switch
            {
                ItemType.ClayMoldBrick => new Vector3(0.92f, 0.14f, 0.54f),
                ItemType.ClayMoldBlock => new Vector3(1.20f, 0.36f, 0.52f),
                ItemType.ClayBrick => new Vector3(0.34f, 0.13f, 0.18f),
                ItemType.ClayWallBlock => new Vector3(1.00f, 0.65f, 0.34f),
                ItemType.ClaySlab => new Vector3(1.00f, 0.16f, 1.00f),
                ItemType.ClayStairs => new Vector3(1.00f, 0.65f, 1.00f),
                ItemType.ClayPillar => new Vector3(0.38f, 1.30f, 0.38f),
                ItemType.ClayArch => new Vector3(1.00f, 1.30f, 0.34f),
                ItemType.StickFrameWall => new Vector3(1.00f, 1.30f, 0.24f),
                ItemType.StickFrameRoof => new Vector3(1.00f, 0.22f, 1.00f),
                ItemType.Workbench => new Vector3(1.35f, 0.86f, 0.72f),
                ItemType.Campfire => new Vector3(0.95f, 0.34f, 0.95f),
                ItemType.ClayKiln => new Vector3(1.15f, 1.22f, 1.15f),
                ItemType.StorageChest => new Vector3(0.96f, 0.58f, 0.56f),
                ItemType.ThatchRoof => new Vector3(1.20f, 0.36f, 1.20f),
                ItemType.WoodBeam => new Vector3(1.20f, 0.24f, 0.24f),
                ItemType.WindowWall => new Vector3(1.00f, 1.30f, 0.30f),
                ItemType.BambooDoor => new Vector3(1.00f, 1.32f, 0.20f),
                ItemType.LeafBedroll => new Vector3(1.10f, 0.28f, 2.05f),
                _ => new Vector3(1.00f, 0.65f, 0.34f)
            };
        }
    }
}