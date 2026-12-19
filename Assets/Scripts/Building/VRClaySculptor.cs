using UnityEngine;
using UnityEngine.XR;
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
        private ItemType _currentShape = ItemType.ClayBrick;
        public void Configure(Transform leftHand, Transform rightHand, PlayerRigSwitcher rig, BuildingPlacementSystem buildingSystem)
        {
            _leftHand = leftHand;
            _rightHand = rightHand;
            _rig = rig;
            _buildingSystem = buildingSystem;
        }
        private void Update()
        {
            if (_leftHand == null || _rightHand == null || _rig == null || _buildingSystem == null) return;
            var lDev = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var rDev = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            float lg = 0f;
            float rg = 0f;
            if (lDev.isValid) lDev.TryGetFeatureValue(CommonUsages.grip, out lg);
            if (rDev.isValid) rDev.TryGetFeatureValue(CommonUsages.grip, out rg);
            bool bothGrip = lg > 0.65f && rg > 0.65f;
            if (bothGrip)
            {
                if (!_sculpting && _rig.Inventory != null && (_rig.Inventory.GetCount(ItemType.RawClay) > 0 || _rig.Inventory.GetCount(ItemType.PlasterMix) > 0))
                {
                    _sculpting = true;
                    EnsureLumpPreview();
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
                    Vector3 s = BuildingPlacementSystem.GetPieceSize(_currentShape);
                    _lumpPreview.transform.position = mid;
                    _lumpPreview.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(span.z, -span.x) * Mathf.Rad2Deg, 0f);
                    _lumpPreview.transform.localScale = s;
                    _lumpPreview.SetActive(true);
                }
            }
            else if (_sculpting)
            {
                _sculpting = false;
                if (_lumpPreview != null) _lumpPreview.SetActive(false);
                CommitSculptedPiece();
            }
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
            Quaternion rot = Quaternion.Euler(0f, Mathf.Atan2(span.z, -span.x) * Mathf.Rad2Deg, 0f);
            if (_buildingSystem.SpawnPlacedObject(_currentShape, placePos, rot) != null)
            {
                _rig.Inventory.RemoveItem(matItem, 1);
            }
        }
    }
}