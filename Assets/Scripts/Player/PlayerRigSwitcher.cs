using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using IndusBuilder.Building;
using IndusBuilder.Core;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.Player
{
    public class PlayerRigSwitcher : MonoBehaviour, IPlayerInteractor
    {
        [SerializeField] private DesktopPlayerController _desktopRig;
        [SerializeField] private VRPlayerController _vrRig;
        [SerializeField] private ToolController _toolController;
        [SerializeField] private VoxelWorldManager _voxelWorld;
        [SerializeField] private TutorialManager _tutorial;
        [SerializeField] private DynamicPoolVolume _poolVolume;
        [SerializeField] private float _maxJugWater = 4.0f;
        private readonly List<XRDisplaySubsystem> _xrDisplays = new List<XRDisplaySubsystem>();
        private PlayerToolType _activeTool = PlayerToolType.DiggingStick;
        private ClayBasketMode _basketMode = ClayBasketMode.AddClay;
        private Vector3 _spawnPosition;
        public PlayerToolType ActiveTool => _activeTool;
        public ClayBasketMode BasketMode => _basketMode;
        public int RawClayCount { get; set; }
        public float PlasterClayAmount { get; set; } = 4.0f;
        public float WaterInJug { get; set; }
        public float MaxJugWater => _maxJugWater;
        public VoxelWorldManager VoxelWorld => _voxelWorld;
        public TutorialManager Tutorial => _tutorial;
        public DynamicPoolVolume PoolVolume => _poolVolume;
        public string ContextHint { get; set; } = string.Empty;
        public string HoverLabel { get; set; } = string.Empty;
        public CrosshairTone HoverTone { get; set; } = CrosshairTone.Neutral;
        public bool IsVRMode { get; private set; }
        public bool IsPaused { get; private set; }
        public Transform HandAnchor => IsVRMode && _vrRig != null ? _vrRig.RightHand : (_desktopRig != null ? _desktopRig.HandAnchor : transform);
        public void Configure(DesktopPlayerController desktopRig, VRPlayerController vrRig, ToolController tools, VoxelWorldManager voxelWorld, TutorialManager tutorial = null, DynamicPoolVolume poolVolume = null)
        {
            _desktopRig = desktopRig;
            _vrRig = vrRig;
            _toolController = tools;
            _voxelWorld = voxelWorld;
            _tutorial = tutorial;
            _poolVolume = poolVolume;
        }
        private void Start()
        {
            _spawnPosition = transform.position;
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
        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            if (!IsVRMode)
            {
                Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = paused;
            }
        }
        public void ReturnToCamp()
        {
            if (_desktopRig != null)
            {
                var cc = _desktopRig.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                _desktopRig.transform.localPosition = Vector3.zero;
                if (cc != null) cc.enabled = true;
            }
            if (_vrRig != null)
            {
                var cc = _vrRig.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                _vrRig.transform.localPosition = Vector3.zero;
                if (cc != null) cc.enabled = true;
            }
            SetPaused(false);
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
