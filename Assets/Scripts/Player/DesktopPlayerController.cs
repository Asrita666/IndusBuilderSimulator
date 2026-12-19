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
        [SerializeField] private float _moveSpeed = 4.8f;
        [SerializeField] private float _sprintMultiplier = 1.55f;
        [SerializeField] private float _jumpHeight = 1.25f;
        [SerializeField] private float _gravity = -18f;
        [SerializeField] private float _mouseSensitivity = 0.14f;
        [SerializeField] private Camera _playerCamera;
        [SerializeField] private Transform _handAnchor;
        private CharacterController _cc;
        private PlayerRigSwitcher _rig;
        private ToolController _tools;
        private float _pitch;
        private float _verticalVelocity;
        private float _actionCooldown;
        private float _stepTimer;
        public Camera PlayerCamera => _playerCamera;
        public Transform HandAnchor => _handAnchor;
        public void SetupReferences(Camera cam, Transform handAnchor, PlayerRigSwitcher rig, ToolController tools)
        {
            _playerCamera = cam;
            _handAnchor = handAnchor;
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
            if (_tools != null && _handAnchor != null) _tools.BindHandAnchor(_handAnchor);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        private void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        private void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || mouse == null) return;
            if (kb.tabKey.wasPressedThisFrame && _rig != null)
            {
                _rig.SetMenuMode(_rig.ActiveMenu == UiMenuMode.Inventory ? UiMenuMode.None : UiMenuMode.Inventory);
                return;
            }
            if (kb.qKey.wasPressedThisFrame && _rig != null)
            {
                _rig.SetMenuMode(_rig.ActiveMenu == UiMenuMode.Crafting ? UiMenuMode.None : UiMenuMode.Crafting);
                return;
            }
            if (kb.escapeKey.wasPressedThisFrame && _rig != null && _rig.IsPaused)
            {
                _rig.SetMenuMode(UiMenuMode.None);
                return;
            }
            if (_rig != null && _rig.IsPaused) return;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                bool locked = Cursor.lockState == CursorLockMode.Locked;
                Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = locked;
            }
            if (Cursor.lockState != CursorLockMode.Locked && mouse.leftButton.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                return;
            }
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = mouse.delta.ReadValue();
                transform.Rotate(Vector3.up, delta.x * _mouseSensitivity);
                _pitch = Mathf.Clamp(_pitch - delta.y * _mouseSensitivity, -82f, 82f);
                if (_playerCamera != null) _playerCamera.transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
            Vector2 move = Vector2.zero;
            if (kb.wKey.isPressed) move.y += 1f;
            if (kb.sKey.isPressed) move.y -= 1f;
            if (kb.dKey.isPressed) move.x += 1f;
            if (kb.aKey.isPressed) move.x -= 1f;
            if (move.sqrMagnitude > 1f) move.Normalize();
            bool inWater = _rig != null && _rig.PoolVolume != null && _rig.PoolVolume.IsPointInWater(transform.position);
            float waterSlow = inWater ? 0.62f : 1f;
            float speed = _moveSpeed * waterSlow * (kb.leftShiftKey.isPressed ? _sprintMultiplier : 1f);
            Vector3 worldMove = (transform.right * move.x + transform.forward * move.y) * speed;
            if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            if (_cc.isGrounded && kb.spaceKey.wasPressedThisFrame) _verticalVelocity = Mathf.Sqrt(_jumpHeight * -2f * _gravity) * (inWater ? 0.78f : 1f);
            _verticalVelocity += _gravity * Time.deltaTime;
            worldMove.y = _verticalVelocity;
            _cc.Move(worldMove * Time.deltaTime);
            if (_cc.isGrounded && move.sqrMagnitude > 0.1f)
            {
                _stepTimer -= Time.deltaTime * (kb.leftShiftKey.isPressed ? 1.45f : 1.0f);
                if (_stepTimer <= 0f)
                {
                    _stepTimer = 0.44f;
                    int surf = inWater ? 2 : (VoxelWorldManager.IsSandyZone(transform.position.x, transform.position.z) ? 1 : 0);
                    if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayFootstep(surf);
                }
            }
            else
            {
                _stepTimer = 0.12f;
            }
            HandleToolInputs(kb, mouse);
            UpdateHoverInfo();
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
                int dir = scrollY > 0f ? -1 : 1;
                int next = (_rig.Inventory.SelectedHotbarIndex + dir + 6) % 6;
                _rig.SelectHotbarSlot(next);
            }
            if (mouse.rightButton.wasPressedThisFrame) _rig.ToggleBasketMode();
            if (_actionCooldown > 0f) _actionCooldown -= Time.deltaTime;
            if (mouse.leftButton.isPressed && _actionCooldown <= 0f)
            {
                _tools.ExecutePrimary(_rig, _playerCamera.transform.position, _playerCamera.transform.forward);
                _actionCooldown = 0.24f;
            }
            if (kb.eKey.wasPressedThisFrame)
            {
                _tools.ExecuteInteract(_rig, _playerCamera.transform.position, _playerCamera.transform.forward);
            }
        }
        private void UpdateHoverInfo()
        {
            if (_rig == null || _playerCamera == null) return;
            if (Physics.Raycast(_playerCamera.transform.position, _playerCamera.transform.forward, out RaycastHit hit, 4.6f))
            {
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
                    if (_rig.ActiveItem == ItemType.StoneAxe)
                    {
                        _rig.HoverLabel = $"[ЛКМ] Рубить: {tree.TreeName} ({Mathf.CeilToInt(tree.CurrentHealth)}%)";
                        _rig.HoverTone = CrosshairTone.Allowed;
                    }
                    else
                    {
                        _rig.HoverLabel = $"{tree.TreeName} — нужен каменный топор [Q]";
                        _rig.HoverTone = CrosshairTone.Blocked;
                    }
                    _rig.ContextHint = _rig.HoverLabel;
                    return;
                }
                var pit = hit.collider.GetComponentInParent<ClayMixPit>();
                if (pit != null)
                {
                    _rig.HoverLabel = "[E] " + pit.GetPromptText();
                    _rig.HoverTone = CrosshairTone.Interact;
                    _rig.ContextHint = _rig.HoverLabel;
                    return;
                }
                if (_rig.VoxelWorld != null && hit.collider.GetComponentInParent<VoxelChunk>() != null)
                {
                    bool isDigTool = _rig.ActiveItem == ItemType.DiggingStick || _rig.ActiveItem == ItemType.BambooShovel;
                    if (isDigTool)
                    {
                        var perm = _rig.VoxelWorld.CheckDigPermission(hit.point, out string reason);
                        if (perm != DigPermission.Allowed)
                        {
                            _rig.HoverLabel = reason;
                            _rig.HoverTone = CrosshairTone.Blocked;
                            _rig.ContextHint = reason;
                            return;
                        }
                        _rig.HoverLabel = _rig.VoxelWorld.GetSurfaceLabel(hit.point);
                        _rig.HoverTone = CrosshairTone.Allowed;
                        _rig.ContextHint = _rig.HoverLabel;
                        return;
                    }
                    _rig.HoverLabel = _rig.VoxelWorld.GetSurfaceLabel(hit.point);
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