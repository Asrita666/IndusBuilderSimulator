using UnityEngine;
using UnityEngine.XR;
using IndusBuilder.Audio;
using IndusBuilder.Inventory;
using IndusBuilder.Player;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.Building
{
    public class VRClaySculptor : MonoBehaviour
    {
        [SerializeField] private Transform _leftHand;
        [SerializeField] private Transform _rightHand;
        [SerializeField] private PlayerRigSwitcher _rig;
        [SerializeField] private BuildingPlacementSystem _buildingSystem;
        private GameObject _lumpPreview;
        private bool _sculpting;
        private float _smearCooldown;
        private float _hapticPulseTimer;
        private Vector3 _stretchedSize = new Vector3(0.35f, 0.25f, 0.35f);
        private ItemType _currentShape = ItemType.ClayBrick;
        public bool IsSculpting => _sculpting;
        public ItemType CurrentShape => _currentShape;
        public void Configure(Transform leftHand, Transform rightHand, PlayerRigSwitcher rig, BuildingPlacementSystem buildingSystem)
        {
            _leftHand = leftHand;
            _rightHand = rightHand;
            _rig = rig;
            _buildingSystem = buildingSystem;
        }
        private void Awake()
        {
            if (_rig == null) _rig = GetComponentInParent<PlayerRigSwitcher>();
            if (_buildingSystem == null) _buildingSystem = Object.FindAnyObjectByType<BuildingPlacementSystem>();
        }
        private void Update()
        {
            if (_leftHand == null || _rightHand == null || _rig == null || _buildingSystem == null) return;
            if (_smearCooldown > 0f) _smearCooldown -= Time.deltaTime;
            var lDev = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var rDev = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            float lg = 0f;
            float rg = 0f;
            Vector3 lVel = Vector3.zero;
            Vector3 rVel = Vector3.zero;
            if (lDev.isValid)
            {
                lDev.TryGetFeatureValue(CommonUsages.grip, out lg);
                lDev.TryGetFeatureValue(CommonUsages.deviceVelocity, out lVel);
            }
            if (rDev.isValid)
            {
                rDev.TryGetFeatureValue(CommonUsages.grip, out rg);
                rDev.TryGetFeatureValue(CommonUsages.deviceVelocity, out rVel);
            }
            bool bothGrip = lg > 0.65f && rg > 0.65f;
            if (bothGrip)
            {
                if (!_sculpting && _rig.Inventory != null && (_rig.Inventory.GetCount(ItemType.RawClay) > 0 || _rig.Inventory.GetCount(ItemType.PlasterMix) > 0))
                {
                    _sculpting = true;
                    EnsureLumpPreview();
                    SendHaptic(XRNode.LeftHand, 0.35f, 0.08f);
                    SendHaptic(XRNode.RightHand, 0.35f, 0.08f);
                }
                if (_sculpting && _lumpPreview != null)
                {
                    Vector3 mid = (_leftHand.position + _rightHand.position) * 0.5f;
                    Vector3 span = _rightHand.position - _leftHand.position;
                    float horiz = new Vector2(span.x, span.z).magnitude;
                    float vert = Mathf.Abs(span.y);
                    if (vert > 0.48f) _currentShape = ItemType.ClayPillar;
                    else if (horiz > 0.68f) _currentShape = ItemType.ClaySlab;
                    else if (horiz > 0.42f) _currentShape = ItemType.ClayWallBlock;
                    else _currentShape = ItemType.ClayBrick;
                    Vector3 baseSize = BuildingPlacementSystem.GetPieceSize(_currentShape);
                    _stretchedSize = new Vector3(
                        Mathf.Clamp(horiz > 0.14f ? horiz : baseSize.x, 0.18f, 1.45f),
                        Mathf.Clamp(vert > 0.14f ? vert : baseSize.y, 0.12f, 1.45f),
                        Mathf.Clamp(baseSize.z, 0.16f, 0.65f));
                    Vector3 snapPos = TrySnapToNearbyWallOrFrame(mid, out Quaternion snapRot) ? mid : mid;
                    _lumpPreview.transform.position = snapPos;
                    _lumpPreview.transform.rotation = TrySnapToNearbyWallOrFrame(mid, out snapRot)
                        ? snapRot
                        : Quaternion.Euler(0f, Mathf.Atan2(span.z, -span.x) * Mathf.Rad2Deg, 0f);
                    _lumpPreview.transform.localScale = _stretchedSize;
                    _lumpPreview.SetActive(true);
                    _hapticPulseTimer -= Time.deltaTime;
                    if (_hapticPulseTimer <= 0f)
                    {
                        _hapticPulseTimer = 0.16f;
                        float amp = Mathf.Clamp01((lVel.magnitude + rVel.magnitude) * 0.35f + 0.08f);
                        SendHaptic(XRNode.LeftHand, amp, 0.04f);
                        SendHaptic(XRNode.RightHand, amp, 0.04f);
                    }
                }
            }
            else if (_sculpting)
            {
                _sculpting = false;
                if (_lumpPreview != null) _lumpPreview.SetActive(false);
                CommitSculptedPiece();
            }
            else if (_smearCooldown <= 0f)
            {
                if (rVel.magnitude > 0.35f && TryPhysicalHandSmear(_rightHand.position, rVel, _rig))
                {
                    _smearCooldown = 0.18f;
                    SendHaptic(XRNode.RightHand, 0.28f, 0.06f);
                }
                else if (lVel.magnitude > 0.35f && TryPhysicalHandSmear(_leftHand.position, lVel, _rig))
                {
                    _smearCooldown = 0.18f;
                    SendHaptic(XRNode.LeftHand, 0.28f, 0.06f);
                }
            }
        }
        public bool TryPhysicalHandSmear(Vector3 handPos, Vector3 handVel, IPlayerInteractor player)
        {
            if (player == null || player.Inventory == null) return false;
            if (handVel.magnitude < 0.35f) return false;
            ItemType active = player.ActiveItem;
            bool isLime = active == ItemType.LimePlaster;
            bool isTrowel = active == ItemType.PlasterTrowel;
            bool isClay = active == ItemType.RawClay || active == ItemType.PlasterMix || active == ItemType.ClayBasket;
            if (!isClay && !isLime && !isTrowel) return false;
            if (isLime && player.Inventory.GetCount(ItemType.LimePlaster) <= 0) return false;
            if (isClay && player.Inventory.GetCount(ItemType.PlasterMix) <= 0 && player.Inventory.GetCount(ItemType.RawClay) <= 0) return false;
            if (isTrowel && player.Inventory.GetCount(ItemType.LimePlaster) <= 0 && player.Inventory.GetCount(ItemType.PlasterMix) <= 0 && player.Inventory.GetCount(ItemType.RawClay) <= 0) return false;
            if (_buildingSystem == null) _buildingSystem = Object.FindAnyObjectByType<BuildingPlacementSystem>();
            ItemType consumeItem = isLime
                ? ItemType.LimePlaster
                : (isTrowel && player.Inventory.GetCount(ItemType.LimePlaster) > 0
                    ? ItemType.LimePlaster
                    : (player.Inventory.GetCount(ItemType.PlasterMix) > 0 ? ItemType.PlasterMix : ItemType.RawClay));
            var cols = Physics.OverlapSphere(handPos, 0.32f);
            bool didWork = false;
            for (int i = 0; i < cols.Length; i++)
            {
                var c = cols[i];
                var mold = c.GetComponentInParent<ClayMoldStation>();
                if (mold != null && !isLime && mold.Interact(player))
                {
                    didWork = true;
                    break;
                }
                var face = c.GetComponentInParent<FrameFacePanel>();
                if (face != null && !face.IsThatch)
                {
                    if (consumeItem == ItemType.LimePlaster && face.IsFullClay && _buildingSystem != null) didWork = face.ApplyLimePlaster(_buildingSystem.LimePlasterMaterial);
                    else if (!face.IsFullClay && _buildingSystem != null) didWork = face.AddClay(1, _buildingSystem.RawClayMaterial);
                    else if (face.IsFullClay && _buildingSystem != null) didWork = face.ApplyPlaster(_buildingSystem.PlasteredMaterial);
                    if (didWork) break;
                }
                var frame = c.GetComponentInParent<StickFramePiece>();
                if (frame != null)
                {
                    if (consumeItem == ItemType.LimePlaster && frame.IsFull && _buildingSystem != null) didWork = frame.ApplyLimePlaster(_buildingSystem.LimePlasterMaterial);
                    else if (!frame.IsFull) didWork = frame.AddClay(1);
                    else if (frame.IsFull && _buildingSystem != null) didWork = frame.ApplyPlaster(_buildingSystem.PlasteredMaterial);
                    if (didWork) break;
                }
                var piece = c.GetComponentInParent<ClayBuildPiece>();
                if (piece != null && _buildingSystem != null)
                {
                    didWork = consumeItem == ItemType.LimePlaster
                        ? piece.ApplyLimePlaster(_buildingSystem.LimePlasterMaterial)
                        : piece.ApplyPlaster(_buildingSystem.PlasteredMaterial);
                    if (didWork) break;
                }
            }
            if (!didWork && player.VoxelWorld != null && consumeItem != ItemType.LimePlaster)
            {
                var res = player.VoxelWorld.ApplyOp(new VoxelOp(handPos, 0.42f, 0.90f, VoxelOpMode.Plaster, VoxelMaterialType.PlasteredClay));
                didWork = res.PlasteredVoxels > 0;
            }
            if (didWork)
            {
                if (!isTrowel || Random.value < 0.5f) player.Inventory.RemoveItem(consumeItem, 1);
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayDig(handPos);
                if (player.Tutorial != null) player.Tutorial.NotifyPlastered(3);
                return true;
            }
            return false;
        }
        private static bool TrySnapToNearbyWallOrFrame(Vector3 pos, out Quaternion rot)
        {
            rot = Quaternion.identity;
            var cols = Physics.OverlapSphere(pos, 0.65f);
            for (int i = 0; i < cols.Length; i++)
            {
                var f = cols[i].GetComponentInParent<StickFramePiece>();
                if (f != null)
                {
                    rot = f.transform.rotation;
                    return true;
                }
                var p = cols[i].GetComponentInParent<ClayBuildPiece>();
                if (p != null)
                {
                    rot = p.transform.rotation;
                    return true;
                }
            }
            return false;
        }
        private static void SendHaptic(XRNode node, float amplitude, float duration)
        {
            var dev = InputDevices.GetDeviceAtXRNode(node);
            if (dev.isValid) dev.SendHapticImpulse(0, Mathf.Clamp01(amplitude), Mathf.Clamp(duration, 0.01f, 0.25f));
        }
        private void EnsureLumpPreview()
        {
            if (_lumpPreview != null) return;
            _lumpPreview = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _lumpPreview.name = "VRClaySculptPreview";
            var c = _lumpPreview.GetComponent<Collider>();
            if (c != null) Destroy(c);
            if (_buildingSystem.RawClayMaterial != null)
            {
                _lumpPreview.GetComponent<Renderer>().sharedMaterial = _buildingSystem.RawClayMaterial;
            }
            _lumpPreview.SetActive(false);
        }
        private void CommitSculptedPiece()
        {
            if (_rig.Inventory == null) return;
            ItemType matItem = _rig.Inventory.GetCount(ItemType.PlasterMix) > 0 ? ItemType.PlasterMix : ItemType.RawClay;
            if (_rig.Inventory.GetCount(matItem) <= 0) return;
            Vector3 mid = (_leftHand.position + _rightHand.position) * 0.5f;
            float gY = VoxelWorldManager.EvaluateTerrainHeight(mid.x, mid.z);
            Vector3 placePos = new Vector3(mid.x, Mathf.Max(gY, mid.y - 0.1f), mid.z);
            Vector3 span = _rightHand.position - _leftHand.position;
            Quaternion rot = TrySnapToNearbyWallOrFrame(mid, out Quaternion snapRot)
                ? snapRot
                : Quaternion.Euler(0f, Mathf.Atan2(span.z, -span.x) * Mathf.Rad2Deg, 0f);
            var placed = _buildingSystem.SpawnPlacedObject(_currentShape, placePos, rot);
            if (placed != null)
            {
                placed.transform.localScale = _stretchedSize;
                _rig.Inventory.RemoveItem(matItem, 1);
                SendHaptic(XRNode.LeftHand, 0.5f, 0.1f);
                SendHaptic(XRNode.RightHand, 0.5f, 0.1f);
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayDig(placePos);
            }
        }
    }
}
