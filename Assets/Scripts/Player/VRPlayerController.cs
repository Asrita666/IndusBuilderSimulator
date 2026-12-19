using UnityEngine;
using UnityEngine.XR;

namespace IndusBuilder.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class VRPlayerController : MonoBehaviour
    {
        [SerializeField] private Camera _xrCamera;
        [SerializeField] private Transform _leftHand;
        [SerializeField] private Transform _rightHand;
        [SerializeField] private float _moveSpeed = 3.5f;
        [SerializeField] private float _snapTurnAngle = 35f;
        [SerializeField] private float _swingSpeedThreshold = 1.2f;
        private CharacterController _cc;
        private PlayerRigSwitcher _rig;
        private ToolController _tools;
        private float _verticalVelocity;
        private float _actionCooldown;
        private bool _snapReady = true;
        private bool _prevPrimaryBtn;
        private bool _prevSecondaryBtn;
        public Camera XRCamera => _xrCamera;
        public Transform RightHand => _rightHand;
        public void SetSnapTurnAngle(float angle)
        {
            _snapTurnAngle = Mathf.Clamp(angle, 15f, 90f);
        }
        public void SetupReferences(Camera xrCam, Transform leftHand, Transform rightHand, PlayerRigSwitcher rig, ToolController tools)
        {
            _xrCamera = xrCam;
            _leftHand = leftHand;
            _rightHand = rightHand;
            _rig = rig;
            _tools = tools;
        }
        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (_rig == null) _rig = GetComponentInParent<PlayerRigSwitcher>();
            if (_tools == null) _tools = GetComponentInParent<ToolController>();
        }
        private void OnEnable()
        {
            if (_tools != null && _rightHand != null) _tools.BindHandAnchor(_rightHand);
        }
        private void Update()
        {
            UpdateTrackedNode(XRNode.Head, _xrCamera != null ? _xrCamera.transform : null);
            UpdateTrackedNode(XRNode.LeftHand, _leftHand);
            UpdateTrackedNode(XRNode.RightHand, _rightHand);
            var leftDev = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var rightDev = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            Vector2 moveAxis = Vector2.zero;
            if (leftDev.isValid) leftDev.TryGetFeatureValue(CommonUsages.primary2DAxis, out moveAxis);
            Transform yawRef = _xrCamera != null ? _xrCamera.transform : transform;
            Vector3 fwd = new Vector3(yawRef.forward.x, 0f, yawRef.forward.z).normalized;
            Vector3 right = new Vector3(yawRef.right.x, 0f, yawRef.right.z).normalized;
            bool inWater = _rig != null && _rig.PoolVolume != null && _rig.PoolVolume.IsPointInWater(transform.position);
            Vector3 move = (fwd * moveAxis.y + right * moveAxis.x) * (_moveSpeed * (inWater ? 0.62f : 1f));
            if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity += -18f * Time.deltaTime;
            move.y = _verticalVelocity;
            _cc.Move(move * Time.deltaTime);
            if (rightDev.isValid && rightDev.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 turnAxis))
            {
                if (Mathf.Abs(turnAxis.x) > 0.65f && _snapReady)
                {
                    transform.Rotate(Vector3.up, Mathf.Sign(turnAxis.x) * _snapTurnAngle);
                    _snapReady = false;
                }
                else if (Mathf.Abs(turnAxis.x) < 0.25f)
                {
                    _snapReady = true;
                }
            }
            if (_rig == null || _tools == null || _rightHand == null) return;
            if (rightDev.isValid && rightDev.TryGetFeatureValue(CommonUsages.primaryButton, out bool primBtn))
            {
                if (primBtn && !_prevPrimaryBtn && _rig.Inventory != null)
                {
                    int next = (_rig.Inventory.SelectedHotbarIndex + 1) % 6;
                    _rig.SelectHotbarSlot(next);
                }
                _prevPrimaryBtn = primBtn;
            }
            if (rightDev.isValid && rightDev.TryGetFeatureValue(CommonUsages.secondaryButton, out bool secBtn))
            {
                if (secBtn && !_prevSecondaryBtn) _rig.ToggleBasketMode();
                _prevSecondaryBtn = secBtn;
            }
            if (_actionCooldown > 0f) _actionCooldown -= Time.deltaTime;
            float triggerVal = 0f;
            Vector3 handVel = Vector3.zero;
            if (rightDev.isValid)
            {
                rightDev.TryGetFeatureValue(CommonUsages.trigger, out triggerVal);
                rightDev.TryGetFeatureValue(CommonUsages.deviceVelocity, out handVel);
            }
            bool swingHit = handVel.magnitude >= _swingSpeedThreshold && (_rig.ActiveTool == PlayerToolType.DiggingStick || _rig.ActiveTool == PlayerToolType.BambooShovel);
            if ((triggerVal > 0.6f || swingHit) && _actionCooldown <= 0f)
            {
                _tools.ExecutePrimary(_rig, _rightHand.position, _rightHand.forward);
                _actionCooldown = 0.22f;
            }
            if (leftDev.isValid && leftDev.TryGetFeatureValue(CommonUsages.primaryButton, out bool leftInteract) && leftInteract)
            {
                _tools.ExecuteInteract(_rig, _rightHand.position, _rightHand.forward);
            }
            _rig.ContextHint = "VR: Триггер/Взмах — действие | A — инструмент | B — режим";
        }
        private static void UpdateTrackedNode(XRNode node, Transform target)
        {
            if (target == null) return;
            var dev = InputDevices.GetDeviceAtXRNode(node);
            if (!dev.isValid) return;
            if (dev.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 pos)) target.localPosition = pos;
            if (dev.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rot)) target.localRotation = rot;
        }
    }
}
