using UnityEngine;
using IndusBuilder.Audio;
using IndusBuilder.Core;
using IndusBuilder.Inventory;
using IndusBuilder.Player;

namespace IndusBuilder.Building
{
    public class InteractiveDoorPiece : MonoBehaviour
    {
        [SerializeField] private Vector3 _boundsSize = new Vector3(1.0f, 1.32f, 0.20f);
        [SerializeField] private Transform _doorPivot;
        [SerializeField] private bool _isOpen;
        private float _currentAngle;
        private float _targetAngle;
        public Vector3 BoundsSize => _boundsSize;
        public bool IsOpen => _isOpen;
        public void Configure(Vector3 boundsSize)
        {
            _boundsSize = boundsSize;
            _doorPivot = FindPivot();
            var existingCols = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < existingCols.Length; i++) Destroy(existingCols[i]);
            var leftPost = gameObject.AddComponent<BoxCollider>();
            leftPost.center = new Vector3(-0.43f, 0.66f, 0f);
            leftPost.size = new Vector3(0.11f, 1.32f, 0.16f);
            var rightPost = gameObject.AddComponent<BoxCollider>();
            rightPost.center = new Vector3(0.43f, 0.66f, 0f);
            rightPost.size = new Vector3(0.11f, 1.32f, 0.16f);
            var lintel = gameObject.AddComponent<BoxCollider>();
            lintel.center = new Vector3(0f, 1.29f, 0f);
            lintel.size = new Vector3(0.98f, 0.11f, 0.16f);
            if (_doorPivot != null)
            {
                var leafCol = _doorPivot.gameObject.AddComponent<BoxCollider>();
                leafCol.center = new Vector3(0.38f, 0.64f, 0f);
                leafCol.size = new Vector3(0.76f, 1.18f, 0.08f);
            }
            _currentAngle = 0f;
            _targetAngle = 0f;
            _isOpen = false;
        }
        private Transform FindPivot()
        {
            var trs = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < trs.Length; i++)
            {
                if (trs[i].name == "DoorPivot") return trs[i];
            }
            return null;
        }
        private void Update()
        {
            if (_doorPivot == null) return;
            if (Mathf.Abs(_currentAngle - _targetAngle) > 0.05f)
            {
                _currentAngle = Mathf.MoveTowards(_currentAngle, _targetAngle, Time.deltaTime * 210f);
                _doorPivot.localRotation = Quaternion.Euler(0f, _currentAngle, 0f);
            }
        }
        public bool ToggleDoor()
        {
            _isOpen = !_isOpen;
            _targetAngle = _isOpen ? 92f : 0f;
            if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayDig(transform.position);
            if (!IndusBuilder.Networking.CoopNetworkManager.ApplyingRemote && IndusBuilder.Networking.CoopNetworkManager.IsOnlineActive) IndusBuilder.Networking.CoopNetworkManager.Instance.BroadcastDoorToggle(transform.position, _isOpen);
            return true;
        }
        public void SetOpenSmooth(bool open)
        {
            _isOpen = open;
            _targetAngle = open ? 92f : 0f;
            if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayDig(transform.position);
        }
        public void SetOpenImmediate(bool open)
        {
            _isOpen = open;
            _targetAngle = open ? 92f : 0f;
            _currentAngle = _targetAngle;
            if (_doorPivot == null) _doorPivot = FindPivot();
            if (_doorPivot != null) _doorPivot.localRotation = Quaternion.Euler(0f, _currentAngle, 0f);
        }
        public void Dismantle(IPlayerInteractor player)
        {
            if (player != null && player.Inventory != null)
            {
                player.Inventory.AddItem(ItemType.BambooDoor, 1);
            }
            else
            {
                WorldPickupItem.SpawnDrop(ItemType.BambooDoor, 1, transform.position + Vector3.up * 0.45f, Vector3.up * 1.0f);
            }
            if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
            Destroy(gameObject);
        }
        public string GetPromptText()
        {
            string state = _isOpen ? "Закрыть" : "Открыть";
            return $"Бамбуковая дверь — [E] {state} | [X] Разобрать";
        }
    }
}
