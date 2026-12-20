using UnityEngine;
using UnityEngine.InputSystem;
using IndusBuilder.Audio;
using IndusBuilder.Building;
using IndusBuilder.Inventory;
using IndusBuilder.VoxelWorld;
using IndusBuilder.World;

namespace IndusBuilder.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class DesktopPlayerController : MonoBehaviour
    {
        [SerializeField] private float _moveSpeed = 4.6f;
        [SerializeField] private float _sprintMultiplier = 1.48f;
        [SerializeField] private float _jumpHeight = 1.15f;
        [SerializeField] private float _gravity = -18.5f;
        [SerializeField] private float _mouseSensitivity = 0.14f;
        [SerializeField] private Camera _playerCamera;
        [SerializeField] private Transform _handAnchor;
        [SerializeField] private FirstPersonHandAnimator _handAnim;
        private CharacterController _cc;
        private PlayerRigSwitcher _rig;
        private ToolController _tools;
        private BuildingPlacementSystem _buildingSystem;
        private float _pitch;
        private float _verticalVelocity;
        private Vector3 _horizVel;
        private float _takeoffSpeed;
        private bool _wasGrounded = true;
        private float _airTime;
        private float _peakFallSpeed;
        private float _jumpCooldownTimer;
        private float _landingSlowTimer;
        private float _landDip;
        private float _landDipVel;
        private float _headBobPhase;
        private float _baseEyeY = 1.62f;
        private float _currentEyeY = 1.62f;
        private bool _isCrouching;
        private bool _invertY;
        private float _headBobScale = 1f;
        private float _stepTimer;
        private bool _tabHeldForGrid;
        private float _tabHoldTimer;
        private bool _placedDuringTabHold;
        private float _dmgShakeTimer;
        private float _dmgShakeDuration;
        private float _dmgShakeAmp;
        private float _dmgShakeRollSign;
        private PlayerInventory _boundInv;
        public Camera PlayerCamera => _playerCamera;
        public Transform HandAnchor => _handAnchor;
        public FirstPersonHandAnimator HandAnimator => _handAnim;
        public float JumpCooldownTimer => _jumpCooldownTimer;
        public bool IsCrouching => _isCrouching;
        public float Pitch => _pitch;
        public bool IsGrounded => _cc != null && _cc.isGrounded;
        public bool IsSprinting { get; private set; }
        public float HorizontalSpeed => new Vector2(_horizVel.x, _horizVel.z).magnitude;
        public void SetupReferences(Camera cam, Transform handAnchor, PlayerRigSwitcher rig, ToolController tools)
        {
            _playerCamera = cam;
            _handAnchor = handAnchor;
            _rig = rig;
            _tools = tools;
        }
        public void BindHandAnimator(FirstPersonHandAnimator anim)
        {
            _handAnim = anim;
            if (_tools != null && _handAnim != null) _tools.BindHandAnimator(_handAnim);
        }
        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (_rig == null) _rig = GetComponentInParent<PlayerRigSwitcher>();
            if (_tools == null) _tools = GetComponentInParent<ToolController>();
            if (_handAnim == null && _playerCamera != null) _handAnim = _playerCamera.GetComponent<FirstPersonHandAnimator>();
            if (_buildingSystem == null) _buildingSystem = Object.FindAnyObjectByType<BuildingPlacementSystem>();
            if (_playerCamera != null)
            {
                if (_playerCamera.farClipPlane < 2400f) _playerCamera.farClipPlane = 2400f;
                _baseEyeY = _playerCamera.transform.localPosition.y;
                if (_baseEyeY < 0.8f) _baseEyeY = 1.62f;
                _currentEyeY = _baseEyeY;
            }
        }
        private void OnEnable()
        {
            if (_handAnim != null && _tools != null) _tools.BindHandAnimator(_handAnim);
            else if (_tools != null && _handAnchor != null) _tools.BindHandAnchor(_handAnchor);
            BindInventoryDamage();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        private void Start()
        {
            BindInventoryDamage();
        }
        private void OnDisable()
        {
            if (_boundInv != null)
            {
                _boundInv.OnDamageTaken -= HandleDamageTaken;
                _boundInv = null;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        private void BindInventoryDamage()
        {
            if (_rig == null) _rig = GetComponentInParent<PlayerRigSwitcher>();
            PlayerInventory inv = _rig != null ? _rig.Inventory : GetComponentInParent<PlayerInventory>();
            if (inv == _boundInv) return;
            if (_boundInv != null) _boundInv.OnDamageTaken -= HandleDamageTaken;
            _boundInv = inv;
            if (_boundInv != null) _boundInv.OnDamageTaken += HandleDamageTaken;
        }
        private void HandleDamageTaken(DamageSource source, float dmg, Vector3? attackerWorldPos)
        {
            if (source == DamageSource.Enemy)
            {
                float rollSign = 0f;
                if (attackerWorldPos.HasValue)
                {
                    Transform basis = _playerCamera != null ? _playerCamera.transform : transform;
                    Vector3 toAtk = attackerWorldPos.Value - basis.position;
                    toAtk.y = 0f;
                    if (toAtk.sqrMagnitude > 0.001f)
                    {
                        float side = Vector3.Dot(basis.right, toAtk.normalized);
                        rollSign = side >= 0f ? 1f : -1f;
                    }
                }
                TriggerDamageShake(Mathf.Clamp(dmg / 14f, 0.75f, 1.8f), rollSign);
            }
            else if (source == DamageSource.Hunger || source == DamageSource.Thirst || source == DamageSource.Cold || source == DamageSource.Heat)
            {
                TriggerDamageShake(0.28f, 0f);
            }
        }
        public void TriggerDamageShake(float intensity = 1f, float rollSign = 0f)
        {
            _dmgShakeDuration = intensity > 0.5f ? 0.30f : 0.22f;
            _dmgShakeTimer = _dmgShakeDuration;
            _dmgShakeAmp = Mathf.Clamp(intensity, 0.15f, 2.0f);
            _dmgShakeRollSign = rollSign;
        }
        public void ApplyControlSettings(float mouseSens, bool invertY, float headBobScale, float fov)
        {
            _mouseSensitivity = Mathf.Clamp(mouseSens, 0.03f, 0.40f);
            _invertY = invertY;
            _headBobScale = Mathf.Clamp01(headBobScale);
            if (_playerCamera != null) _playerCamera.fieldOfView = Mathf.Clamp(fov, 60f, 110f);
        }
        public void ResetMotion()
        {
            _verticalVelocity = 0f;
            _horizVel = Vector3.zero;
            _airTime = 0f;
            _peakFallSpeed = 0f;
            _jumpCooldownTimer = 0f;
            _landingSlowTimer = 0f;
            _landDip = 0f;
            _landDipVel = 0f;
            _pitch = 0f;
            if (_playerCamera != null)
            {
                _playerCamera.transform.localPosition = new Vector3(0f, _baseEyeY, 0f);
                _playerCamera.transform.localRotation = Quaternion.identity;
            }
        }
        private static bool IsTypingInInputField()
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            return es != null && es.currentSelectedGameObject != null && es.currentSelectedGameObject.GetComponent<TMPro.TMP_InputField>() != null;
        }
        private void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || mouse == null) return;
            if (kb.escapeKey.wasPressedThisFrame && _rig != null)
            {
                _rig.HandleEscapePressed();
                return;
            }
            if (_rig != null && _rig.ActiveMenu == UiMenuMode.StartMenu && !_rig.HasStartedSession && _playerCamera != null)
            {
                float pan = Mathf.Sin(Time.unscaledTime * 0.12f) * 28f;
                _playerCamera.transform.localPosition = new Vector3(0f, _baseEyeY + 0.9f, 0f);
                _playerCamera.transform.localRotation = Quaternion.Euler(9f, pan, 0f);
                return;
            }
            bool holdingBuild = _rig != null && (ItemRegistry.IsPlaceableBuildItem(_rig.ActiveItem) || FreeformFrameSystem.IsFramePoleItem(_rig.ActiveItem));
            if (_rig != null && _rig.ActiveMenu == UiMenuMode.None && holdingBuild)
            {
                if (kb.tabKey.wasPressedThisFrame)
                {
                    _tabHeldForGrid = true;
                    _tabHoldTimer = 0f;
                    _placedDuringTabHold = false;
                    if (_buildingSystem == null) _buildingSystem = Object.FindAnyObjectByType<BuildingPlacementSystem>();
                    if (_buildingSystem != null) _buildingSystem.SetRelativeGridActive(true);
                }
                if (_tabHeldForGrid && kb.tabKey.isPressed)
                {
                    _tabHoldTimer += Time.unscaledDeltaTime;
                }
                if (_tabHeldForGrid && kb.tabKey.wasReleasedThisFrame)
                {
                    if (_buildingSystem != null) _buildingSystem.SetRelativeGridActive(false);
                    bool shouldOpenInv = _tabHoldTimer < 0.22f && !_placedDuringTabHold;
                    _tabHeldForGrid = false;
                    if (shouldOpenInv)
                    {
                        _rig.SetMenuMode(UiMenuMode.Inventory);
                        return;
                    }
                }
            }
            else
            {
                if (_tabHeldForGrid)
                {
                    _tabHeldForGrid = false;
                    if (_buildingSystem != null) _buildingSystem.SetRelativeGridActive(false);
                }
                if (kb.tabKey.wasPressedThisFrame && _rig != null && _rig.ActiveMenu != UiMenuMode.StartMenu)
                {
                    _rig.SetMenuMode(_rig.ActiveMenu == UiMenuMode.Inventory ? UiMenuMode.None : UiMenuMode.Inventory);
                    return;
                }
            }
            if (kb.qKey.wasPressedThisFrame && _rig != null && _rig.ActiveMenu != UiMenuMode.StartMenu)
            {
                _rig.SetMenuMode(_rig.ActiveMenu == UiMenuMode.Crafting ? UiMenuMode.None : UiMenuMode.Crafting);
                return;
            }
            UiMenuMode activeMenu = _rig != null ? _rig.ActiveMenu : UiMenuMode.None;
            bool isStartMenu = activeMenu == UiMenuMode.StartMenu;
            bool isDead = activeMenu == UiMenuMode.Dead;
            bool isOfflinePause = isStartMenu && !IndusBuilder.Networking.CoopNetworkManager.IsOnlineActive;
            if (isDead || isOfflinePause) return;
            bool menuOpen = activeMenu != UiMenuMode.None;
            bool allowMoveInput = !isStartMenu && !IsTypingInInputField();
            if (!menuOpen && Cursor.lockState != CursorLockMode.Locked && mouse.leftButton.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                return;
            }
            Vector2 lookDelta = Vector2.zero;
            if (!menuOpen && Cursor.lockState == CursorLockMode.Locked)
            {
                lookDelta = mouse.delta.ReadValue();
                transform.Rotate(Vector3.up, lookDelta.x * _mouseSensitivity);
                float ySign = _invertY ? 1f : -1f;
                _pitch = Mathf.Clamp(_pitch + lookDelta.y * _mouseSensitivity * ySign, -82f, 82f);
            }
            float dt = Time.deltaTime;
            _isCrouching = allowMoveInput && (kb.leftCtrlKey.isPressed || kb.cKey.isPressed);
            float targetHeight = _isCrouching ? 1.15f : 1.80f;
            float targetEye = _isCrouching ? 1.02f : _baseEyeY;
            if (Mathf.Abs(_cc.height - targetHeight) > 0.005f)
            {
                _cc.height = Mathf.Lerp(_cc.height, targetHeight, dt * 10f);
                _cc.center = new Vector3(0f, _cc.height * 0.5f, 0f);
            }
            _currentEyeY = Mathf.Lerp(_currentEyeY, targetEye, dt * 10f);
            if (_jumpCooldownTimer > 0f) _jumpCooldownTimer = Mathf.Max(0f, _jumpCooldownTimer - dt);
            if (_landingSlowTimer > 0f) _landingSlowTimer = Mathf.Max(0f, _landingSlowTimer - dt);
            Vector2 move = Vector2.zero;
            if (allowMoveInput)
            {
                if (kb.wKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed) move.x -= 1f;
                if (move.sqrMagnitude > 1f) move.Normalize();
            }
            bool inWater = _rig != null && _rig.PoolVolume != null && _rig.PoolVolume.IsPointInWater(transform.position);
            bool deepWater = VoxelWorldManager.IsUnderwater(transform.position.x, transform.position.z) && transform.position.y < VoxelWorldManager.WaterLevelY - 0.35f;
            bool sprinting = allowMoveInput && kb.leftShiftKey.isPressed && !_isCrouching && move.y > 0.1f && !inWater;
            IsSprinting = sprinting;
            float waterSlow = inWater ? 0.58f : 1f;
            float crouchSlow = _isCrouching ? 0.55f : 1f;
            float landSlow = _landingSlowTimer > 0f ? 0.68f : 1f;
            float targetSpeed = _moveSpeed * waterSlow * crouchSlow * landSlow * (sprinting ? _sprintMultiplier : 1f);
            Vector3 wishDir = (transform.right * move.x + transform.forward * move.y);
            Vector3 targetHoriz = wishDir * targetSpeed;
            if (_cc.isGrounded)
            {
                float accel = move.sqrMagnitude > 0.01f ? 16f : 13f;
                _horizVel = Vector3.MoveTowards(_horizVel, targetHoriz, accel * dt);
                _takeoffSpeed = Mathf.Max(_horizVel.magnitude, _moveSpeed * 0.6f);
            }
            else
            {
                if (move.sqrMagnitude > 0.01f)
                {
                    _horizVel += wishDir * (2.6f * dt);
                    float maxAir = Mathf.Max(1.0f, _takeoffSpeed);
                    if (_horizVel.magnitude > maxAir) _horizVel = _horizVel.normalized * maxAir;
                }
            }
            if (_cc.isGrounded)
            {
                if (!_wasGrounded && _airTime > 0.12f)
                {
                    float impact01 = Mathf.Clamp01((_peakFallSpeed - 2.5f) / 9.5f);
                    _jumpCooldownTimer = Mathf.Lerp(0.36f, 0.58f, impact01);
                    _landingSlowTimer = Mathf.Lerp(0.24f, 0.44f, impact01);
                    _horizVel *= Mathf.Lerp(0.75f, 0.60f, impact01);
                    _landDipVel -= Mathf.Lerp(1.6f, 3.2f, impact01);
                    if (_handAnim != null) _handAnim.TriggerLand(impact01);
                    if (JungleAudioManager.Instance != null)
                    {
                        int surf = inWater ? 2 : (VoxelWorldManager.IsSandyZone(transform.position.x, transform.position.z) ? 1 : 0);
                        JungleAudioManager.Instance.PlayFootstep(surf);
                    }
                }
                _airTime = 0f;
                _peakFallSpeed = 0f;
                if (_verticalVelocity < 0f) _verticalVelocity = -2f;
                if (allowMoveInput && kb.spaceKey.wasPressedThisFrame && _jumpCooldownTimer <= 0f)
                {
                    _verticalVelocity = Mathf.Sqrt(_jumpHeight * -2f * _gravity) * (inWater ? 0.72f : 1f);
                    _takeoffSpeed = Mathf.Min(_horizVel.magnitude, targetSpeed);
                    _jumpCooldownTimer = 0.25f;
                }
            }
            else
            {
                _airTime += dt;
                if (-_verticalVelocity > _peakFallSpeed) _peakFallSpeed = -_verticalVelocity;
                if (allowMoveInput && deepWater && kb.spaceKey.isPressed)
                {
                    _verticalVelocity = Mathf.Lerp(_verticalVelocity, 2.2f, dt * 6f);
                }
            }
            _wasGrounded = _cc.isGrounded;
            _verticalVelocity += (deepWater ? _gravity * 0.28f : _gravity) * dt;
            Vector3 finalMove = _horizVel;
            finalMove.y = _verticalVelocity;
            _cc.Move(finalMove * dt);
            float hSpeed = HorizontalSpeed;
            if (_cc.isGrounded && hSpeed > 0.3f)
            {
                _headBobPhase += dt * (sprinting ? 11.5f : (_isCrouching ? 5.8f : 8.2f));
                _stepTimer -= dt * (sprinting ? 1.45f : (_isCrouching ? 0.7f : 1.0f));
                if (_stepTimer <= 0f)
                {
                    _stepTimer = 0.44f;
                    int surf = inWater ? 2 : (VoxelWorldManager.IsSandyZone(transform.position.x, transform.position.z) ? 1 : 0);
                    if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayFootstep(surf);
                }
            }
            else
            {
                _stepTimer = 0.14f;
            }
            _landDipVel += (-75f * _landDip - 12f * _landDipVel) * dt;
            _landDip += _landDipVel * dt;
            _landDip = Mathf.Clamp(_landDip, -0.26f, 0.05f);
            if (_handAnim != null)
            {
                _handAnim.UpdateLocomotion(hSpeed, _moveSpeed * _sprintMultiplier, _cc.isGrounded, sprinting, _isCrouching, lookDelta, move.x);
            }
            if (_playerCamera != null)
            {
                float bobY = (_cc.isGrounded && hSpeed > 0.3f) ? Mathf.Sin(_headBobPhase) * (sprinting ? 0.048f : 0.026f) * _headBobScale : 0f;
                Vector3 kick = _handAnim != null ? _handAnim.CameraKickEuler : Vector3.zero;
                Vector3 shake = Vector3.zero;
                if (_dmgShakeTimer > 0f)
                {
                    _dmgShakeTimer = Mathf.Max(0f, _dmgShakeTimer - dt);
                    float u = _dmgShakeDuration > 0.001f ? _dmgShakeTimer / _dmgShakeDuration : 0f;
                    float falloff = u * u;
                    float t = Time.unscaledTime * 42f;
                    shake.x = (Mathf.Sin(t) * 2.2f + (_dmgShakeAmp > 0.5f ? -1.4f : 0f)) * _dmgShakeAmp * falloff;
                    shake.y = Mathf.Cos(t * 0.87f) * 1.4f * _dmgShakeAmp * falloff;
                    shake.z = (_dmgShakeRollSign != 0f ? _dmgShakeRollSign * 3.4f : Mathf.Sin(t * 1.13f) * 1.1f) * _dmgShakeAmp * falloff;
                }
                _playerCamera.transform.localPosition = new Vector3(0f, _currentEyeY + bobY + _landDip, 0f);
                _playerCamera.transform.localRotation = Quaternion.Euler(_pitch + kick.x + shake.x, kick.y + shake.y, kick.z + shake.z);
            }
            if (!menuOpen)
            {
                HandleToolInputs(kb, mouse);
                UpdateHoverInfo();
            }
        }
        public void ForceLandingTest(float fallSpeed)
        {
            float impact01 = Mathf.Clamp01((fallSpeed - 2.5f) / 9.5f);
            _jumpCooldownTimer = Mathf.Lerp(0.36f, 0.58f, impact01);
            _landingSlowTimer = Mathf.Lerp(0.24f, 0.44f, impact01);
            _horizVel *= Mathf.Lerp(0.75f, 0.60f, impact01);
            _landDipVel -= Mathf.Lerp(1.6f, 3.2f, impact01);
            if (_handAnim != null) _handAnim.TriggerLand(impact01);
        }
        private void HandleToolInputs(Keyboard kb, Mouse mouse)
        {
            if (_rig == null || _tools == null || _playerCamera == null) return;
            if (kb.digit1Key.wasPressedThisFrame) _rig.SelectHotbarSlot(0);
            if (kb.digit2Key.wasPressedThisFrame) _rig.SelectHotbarSlot(1);
            if (kb.digit3Key.wasPressedThisFrame) _rig.SelectHotbarSlot(2);
            if (kb.digit4Key.wasPressedThisFrame) _rig.SelectHotbarSlot(3);
            if (kb.digit5Key.wasPressedThisFrame) _rig.SelectHotbarSlot(4);
            if (kb.digit6Key.wasPressedThisFrame) _rig.SelectHotbarSlot(5);
            float scrollY = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) > 0.1f && _rig.Inventory != null)
            {
                if (FreeformFrameSystem.Instance != null && FreeformFrameSystem.Instance.IsStretching && FreeformFrameSystem.IsFramePoleItem(_rig.ActiveItem))
                {
                    FreeformFrameSystem.Instance.AdjustAirLength(scrollY > 0f ? 0.15f : -0.15f);
                }
                else
                {
                    int dir = scrollY > 0f ? -1 : 1;
                    int next = (_rig.Inventory.SelectedHotbarIndex + dir + 6) % 6;
                    _rig.SelectHotbarSlot(next);
                }
            }
            bool isClayItem = _rig.ActiveItem == ItemType.RawClay || _rig.ActiveItem == ItemType.PlasterMix;
            bool isPoleItem = FreeformFrameSystem.IsFramePoleItem(_rig.ActiveItem);
            if (kb.fKey.wasPressedThisFrame && _rig.ActiveItem == ItemType.ResinTorch)
            {
                _tools.ToggleTorchIgnite(_rig);
            }
            if (mouse.rightButton.wasPressedThisFrame)
            {
                if (ItemRegistry.IsDigTool(_rig.ActiveItem)) _rig.ToggleShovelMode();
                else if (_rig.ActiveItem == ItemType.ResinTorch) _tools.RequestPlantTorch(_rig, _playerCamera.transform.position, _playerCamera.transform.forward);
                else if (_rig.ActiveItem == ItemType.PlasterTrowel) _tools.RequestTrowelLime(_rig, _playerCamera.transform.position, _playerCamera.transform.forward);
                else if (isPoleItem && FreeformFrameSystem.Instance != null) FreeformFrameSystem.Instance.HandleSecondaryClick(_rig);
                else if (_rig.ActiveItem == ItemType.PalmLeaf) _tools.RequestThatchPlace(_rig, _playerCamera.transform.position, _playerCamera.transform.forward);
                else if (isClayItem) _tools.RequestClayPlace(_rig, _playerCamera.transform.position, _playerCamera.transform.forward);
                else if (_rig.ActiveItem == ItemType.Dirt) _tools.RequestDirtPlace(_rig, _playerCamera.transform.position, _playerCamera.transform.forward);
                else if (_rig.ActiveItem == ItemType.ClayBucket) _tools.RequestDumpClump(_rig, _playerCamera.transform.position, _playerCamera.transform.forward);
                else if (ItemRegistry.IsEdibleItem(_rig.ActiveItem)) _tools.RequestConsumeEdible(_rig);
            }
            if (kb.rKey.wasPressedThisFrame)
            {
                if (isPoleItem && FreeformFrameSystem.Instance != null && FreeformFrameSystem.Instance.IsStretching)
                {
                    FreeformFrameSystem.Instance.AdjustAirLength(kb.leftShiftKey.isPressed ? -0.20f : 0.20f);
                }
                else
                {
                    if (_buildingSystem == null) _buildingSystem = Object.FindAnyObjectByType<BuildingPlacementSystem>();
                    if (_buildingSystem != null) _buildingSystem.RotatePreview(_tabHeldForGrid ? 90f : (kb.leftShiftKey.isPressed ? 15f : 45f));
                }
            }
            if (kb.xKey.wasPressedThisFrame)
            {
                _tools.TryDismantleOrPickup(_rig, _playerCamera.transform.position, _playerCamera.transform.forward);
            }
            if (ItemRegistry.IsPlaceableBuildItem(_rig.ActiveItem) || isPoleItem)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    if (_tabHeldForGrid) _placedDuringTabHold = true;
                    _tools.RequestPlaceBuild(_rig, _playerCamera.transform.position, _playerCamera.transform.forward);
                }
            }
            else if (isClayItem)
            {
                if (mouse.leftButton.isPressed)
                {
                    _tools.RequestClaySmear(_rig, _playerCamera.transform.position, _playerCamera.transform.forward);
                }
            }
            else if (_rig.ActiveItem == ItemType.LimePlaster)
            {
                if (mouse.leftButton.isPressed)
                {
                    _tools.RequestLimeSmear(_rig, _playerCamera.transform.position, _playerCamera.transform.forward);
                }
            }
            else if (mouse.leftButton.isPressed)
            {
                _tools.RequestPrimary(_rig, _playerCamera.transform.position, _playerCamera.transform.forward);
            }
            if (kb.eKey.wasPressedThisFrame)
            {
                _tools.RequestInteract(_rig, _playerCamera.transform.position, _playerCamera.transform.forward);
            }
        }
        private void UpdateHoverInfo()
        {
            if (_rig == null || _playerCamera == null) return;
            if ((_rig.ActiveItem == ItemType.RawClay || _rig.ActiveItem == ItemType.PlasterMix || _rig.ActiveItem == ItemType.PalmLeaf) && FreeformFrameSystem.Instance != null)
            {
                var openFace = FreeformFrameSystem.Instance.RaycastFace(_playerCamera.transform.position, _playerCamera.transform.forward, 5.2f);
                if (openFace != null && !openFace.IsFilled)
                {
                    _rig.HoverLabel = openFace.GetPromptText();
                    _rig.HoverTone = CrosshairTone.Interact;
                    _rig.ContextHint = _rig.HoverLabel;
                    return;
                }
            }
            if (Physics.Raycast(_playerCamera.transform.position, _playerCamera.transform.forward, out RaycastHit hit, 4.6f))
            {
                var remoteP = hit.collider.GetComponentInParent<IndusBuilder.Networking.RemotePlayerAvatar>();
                if (remoteP != null)
                {
                    _rig.HoverLabel = $"{remoteP.DisplayName} ({Mathf.CeilToInt(remoteP.RemoteHealth)}%)";
                    _rig.HoverTone = CrosshairTone.Interact;
                    _rig.ContextHint = _rig.HoverLabel;
                    return;
                }
                var pickup = hit.collider.GetComponentInParent<WorldPickupItem>();
                if (pickup != null)
                {
                    _rig.HoverLabel = "[E] Подобрать: " + pickup.GetLabel();
                    _rig.HoverTone = CrosshairTone.Interact;
                    _rig.ContextHint = _rig.HoverLabel;
                    return;
                }
                var tree = hit.collider.GetComponentInParent<HarvestableTree>();
                if (tree != null)
                {
                    if (ItemRegistry.IsAxeItem(_rig.ActiveItem))
                    {
                        string act = tree.IsFallenTrunk ? "Разделать на брёвна" : "Рубить";
                        _rig.HoverLabel = $"[ЛКМ] {act}: {tree.TreeName} ({Mathf.CeilToInt(tree.CurrentHealth)}%)";
                        _rig.HoverTone = CrosshairTone.Allowed;
                    }
                    else
                    {
                        _rig.HoverLabel = $"{tree.TreeName} — нужен топор [Q]";
                        _rig.HoverTone = CrosshairTone.Blocked;
                    }
                    _rig.ContextHint = _rig.HoverLabel;
                    return;
                }
                var node = hit.collider.GetComponentInParent<HarvestableResourceNode>();
                if (node != null)
                {
                    if (node.IsOreNode)
                    {
                        if (ItemRegistry.IsPickaxeItem(_rig.ActiveItem))
                        {
                            _rig.HoverLabel = $"[ЛКМ] Добыть руду: {node.DisplayName}";
                            _rig.HoverTone = CrosshairTone.Allowed;
                        }
                        else
                        {
                            _rig.HoverLabel = $"{node.DisplayName} — нужна кирка [Q]";
                            _rig.HoverTone = CrosshairTone.Blocked;
                        }
                    }
                    else if (node.Kind == ResourceNodeKind.Boulder)
                    {
                        if (ItemRegistry.IsRockTool(_rig.ActiveItem))
                        {
                            _rig.HoverLabel = $"[ЛКМ] Колоть: {node.DisplayName}";
                            _rig.HoverTone = CrosshairTone.Allowed;
                        }
                        else
                        {
                            _rig.HoverLabel = $"{node.DisplayName} — нужна кирка или топор [Q]";
                            _rig.HoverTone = CrosshairTone.Blocked;
                        }
                    }
                    else
                    {
                        _rig.HoverLabel = $"[E / ЛКМ] Собрать: {node.DisplayName}";
                        _rig.HoverTone = CrosshairTone.Interact;
                    }
                    _rig.ContextHint = _rig.HoverLabel;
                    return;
                }
                var station = hit.collider.GetComponentInParent<CampStationPiece>();
                if (station != null)
                {
                    _rig.HoverLabel = station.GetPromptText(_rig.ActiveItem);
                    _rig.HoverTone = CrosshairTone.Interact;
                    _rig.ContextHint = _rig.HoverLabel;
                    return;
                }
                var door = hit.collider.GetComponentInParent<InteractiveDoorPiece>();
                if (door != null)
                {
                    _rig.HoverLabel = door.GetPromptText();
                    _rig.HoverTone = CrosshairTone.Interact;
                    _rig.ContextHint = _rig.HoverLabel;
                    return;
                }
                var animal = hit.collider.GetComponentInParent<WildlifeAgent>();
                if (animal != null)
                {
                    _rig.HoverLabel = animal.GetPromptText(_rig.ActiveItem);
                    _rig.HoverTone = CrosshairTone.Allowed;
                    _rig.ContextHint = _rig.HoverLabel;
                    return;
                }
                var mold = hit.collider.GetComponentInParent<ClayMoldStation>();
                if (mold != null)
                {
                    _rig.HoverLabel = mold.GetPromptText();
                    _rig.HoverTone = mold.State == MoldState.Ready ? CrosshairTone.Allowed : CrosshairTone.Interact;
                    _rig.ContextHint = _rig.HoverLabel;
                    return;
                }
                var frameFace = hit.collider.GetComponentInParent<FrameFacePanel>();
                if (frameFace != null)
                {
                    _rig.HoverLabel = frameFace.GetPromptText();
                    _rig.HoverTone = CrosshairTone.Interact;
                    _rig.ContextHint = _rig.HoverLabel;
                    return;
                }
                var frameBeam = hit.collider.GetComponentInParent<FrameBeam>();
                if (frameBeam != null)
                {
                    _rig.HoverLabel = frameBeam.GetPromptText();
                    _rig.HoverTone = CrosshairTone.Interact;
                    _rig.ContextHint = _rig.HoverLabel;
                    return;
                }
                var frame = hit.collider.GetComponentInParent<StickFramePiece>();
                if (frame != null)
                {
                    _rig.HoverLabel = frame.GetPromptText();
                    _rig.HoverTone = CrosshairTone.Interact;
                    _rig.ContextHint = _rig.HoverLabel;
                    return;
                }
                var piece = hit.collider.GetComponentInParent<ClayBuildPiece>();
                if (piece != null)
                {
                    _rig.HoverLabel = piece.GetPromptText();
                    _rig.HoverTone = CrosshairTone.Interact;
                    _rig.ContextHint = _rig.HoverLabel;
                    return;
                }
                if (_rig.VoxelWorld != null && hit.collider.GetComponentInParent<VoxelChunk>() != null)
                {
                    bool isDigTool = ItemRegistry.IsDigTool(_rig.ActiveItem);
                    if (isDigTool)
                    {
                        var perm = _rig.VoxelWorld.CheckDigPermission(hit.point, out string _);
                        _rig.HoverLabel = string.Empty;
                        _rig.HoverTone = perm != DigPermission.Allowed ? CrosshairTone.Blocked : CrosshairTone.Allowed;
                        _rig.ContextHint = string.Empty;
                        return;
                    }
                    _rig.HoverLabel = string.Empty;
                    _rig.HoverTone = CrosshairTone.Neutral;
                    _rig.ContextHint = string.Empty;
                    return;
                }
            }
            _rig.HoverLabel = string.Empty;
            _rig.HoverTone = CrosshairTone.Neutral;
            _rig.ContextHint = string.Empty;
        }
    }
}
