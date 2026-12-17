using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.Player
{
    public class PlayerRigSwitcher : MonoBehaviour, IPlayerInteractor
    {
        [SerializeField] private DesktopPlayerController _desktopRig;
        [SerializeField] private VRPlayerController _vrRig;
        [SerializeField] private ToolController _toolController;
        [SerializeField] private VoxelWorldManager _voxelWorld;
        [SerializeField] private float _maxJugWater = 4.0f;
        private readonly List<XRDisplaySubsystem> _xrDisplays = new List<XRDisplaySubsystem>();
        private PlayerToolType _activeTool = PlayerToolType.DiggingStick;
        private ClayBasketMode _basketMode = ClayBasketMode.AddClay;
        public PlayerToolType ActiveTool => _activeTool;
        public ClayBasketMode BasketMode => _basketMode;
        public int RawClayCount { get; set; }
        public float PlasterClayAmount { get; set; } = 4.0f;
        public float WaterInJug { get; set; }
        public float MaxJugWater => _maxJugWater;
        public VoxelWorldManager VoxelWorld => _voxelWorld;
        public string ContextHint { get; set; } = string.Empty;
        public bool IsVRMode { get; private set; }
        public Transform HandAnchor => IsVRMode && _vrRig != null ? _vrRig.RightHand : (_desktopRig != null ? _desktopRig.HandAnchor : transform);
        public void Configure(DesktopPlayerController desktopRig, VRPlayerController vrRig, ToolController tools, VoxelWorldManager voxelWorld)
        {
            _desktopRig = desktopRig;
            _vrRig = vrRig;
            _toolController = tools;
            _voxelWorld = voxelWorld;
        }
        private void Start()
        {
            bool xrRunning = false;
            SubsystemManager.GetSubsystems(_xrDisplays);
            for (int i = 0; i < _xrDisplays.Count; i++)
            {
                if (_xrDisplays[i].running)
                {
                    xrRunning = true;
                    break;
                }
            }
            ApplyRigMode(xrRunning);
            SelectTool(PlayerToolType.DiggingStick);
        }
        public void ApplyRigMode(bool vrActive)
        {
            IsVRMode = vrActive;
            if (_vrRig != null) _vrRig.gameObject.SetActive(vrActive);
            if (_desktopRig != null) _desktopRig.gameObject.SetActive(!vrActive);
        }
        public void SelectTool(PlayerToolType tool)
        {
            _activeTool = tool;
            if (_toolController != null) _toolController.SelectTool(tool);
        }
        public void ToggleBasketMode()
        {
            _basketMode = _basketMode == ClayBasketMode.AddClay ? ClayBasketMode.Plaster : ClayBasketMode.AddClay;
        }
        public bool TryGetAimPoint(out RaycastHit hit, float maxDistance)
        {
            Camera cam = IsVRMode && _vrRig != null ? _vrRig.XRCamera : (_desktopRig != null ? _desktopRig.PlayerCamera : Camera.main);
            if (cam == null)
            {
                hit = default;
                return false;
            }
            return Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, maxDistance);
        }
    }
}
