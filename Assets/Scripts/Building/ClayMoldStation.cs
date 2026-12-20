using UnityEngine;
using IndusBuilder.Audio;
using IndusBuilder.Inventory;
using IndusBuilder.Player;

namespace IndusBuilder.Building
{
    public enum MoldKind
    {
        BrickMold = 0,
        BlockMold = 1
    }
    public enum MoldState
    {
        Empty = 0,
        Filling = 1,
        Drying = 2,
        Ready = 3
    }
    public class ClayMoldStation : MonoBehaviour
    {
        [SerializeField] private MoldKind _kind = MoldKind.BrickMold;
        [SerializeField] private Transform _fillVisual;
        private MoldState _state = MoldState.Empty;
        private int _clayFilled;
        private int _clayNeeded = 2;
        private float _dryDuration = 12f;
        private float _dryTimer;
        private Renderer _fillRenderer;
        private Material _fillMatInstance;
        public MoldKind Kind => _kind;
        public MoldState State => _state;
        public int ClayFilled => _clayFilled;
        public int ClayNeeded => _clayNeeded;
        public float Fill01 => Mathf.Clamp01(_clayFilled / (float)Mathf.Max(1, _clayNeeded));
        public float DryProgress01 => _state == MoldState.Ready ? 1f : (_state == MoldState.Drying ? Mathf.Clamp01(1f - _dryTimer / Mathf.Max(0.1f, _dryDuration)) : 0f);
        public float DryTimer => _dryTimer;
        public void RestoreState(MoldState state, int filled, float dryTimer)
        {
            _state = state;
            _clayFilled = Mathf.Clamp(filled, 0, _clayNeeded);
            _dryTimer = Mathf.Max(0f, dryTimer);
            UpdateVisuals();
        }
        public void Configure(MoldKind kind)
        {
            _kind = kind;
            _clayNeeded = kind == MoldKind.BrickMold ? 2 : 3;
            _dryDuration = kind == MoldKind.BrickMold ? 12f : 15f;
            if (_fillVisual == null)
            {
                var all = GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].name == "MoldFill")
                    {
                        _fillVisual = all[i];
                        break;
                    }
                }
            }
            if (_fillVisual != null)
            {
                _fillRenderer = _fillVisual.GetComponent<Renderer>();
                if (_fillRenderer != null && _fillMatInstance == null)
                {
                    _fillMatInstance = new Material(_fillRenderer.sharedMaterial);
                    _fillRenderer.sharedMaterial = _fillMatInstance;
                }
            }
            UpdateVisuals();
        }
        private void Awake()
        {
            Configure(_kind);
        }
        private void Update()
        {
            if (_state != MoldState.Drying) return;
            _dryTimer -= Time.deltaTime;
            if (_dryTimer <= 0f)
            {
                _dryTimer = 0f;
                _state = MoldState.Ready;
            }
            UpdateVisuals();
        }
        public void AccelerateDrying(float extraSeconds)
        {
            if (_state != MoldState.Drying) return;
            _dryTimer = Mathf.Max(0f, _dryTimer - extraSeconds);
            if (_dryTimer <= 0f) _state = MoldState.Ready;
            UpdateVisuals();
            BroadcastState();
        }
        private void BroadcastState()
        {
            if (!IndusBuilder.Networking.CoopNetworkManager.ApplyingRemote && IndusBuilder.Networking.CoopNetworkManager.IsOnlineActive)
            {
                IndusBuilder.Networking.CoopNetworkManager.Instance.BroadcastMoldState(transform.position, (int)_state, _clayFilled, _dryTimer);
            }
        }
        public bool Interact(IPlayerInteractor player)
        {
            if (player == null || player.Inventory == null) return false;
            if (_state == MoldState.Empty || _state == MoldState.Filling)
            {
                ItemType source = ItemType.None;
                if (player.Inventory.GetCount(ItemType.RawClay) > 0) source = ItemType.RawClay;
                else if (player.Inventory.GetCount(ItemType.PlasterMix) > 0) source = ItemType.PlasterMix;
                if (source == ItemType.None)
                {
                    if (player.Tutorial != null) player.Tutorial.ShowToast("Нужна сырая глина или раствор!", true);
                    return false;
                }
                player.Inventory.RemoveItem(source, 1);
                _clayFilled++;
                if (_clayFilled >= _clayNeeded)
                {
                    _clayFilled = _clayNeeded;
                    _state = MoldState.Drying;
                    _dryTimer = _dryDuration;
                    if (player.Tutorial != null) player.Tutorial.ShowToast("Форма заполнена! Идёт сушка (факел ускоряет).", false);
                }
                else
                {
                    _state = MoldState.Filling;
                }
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayDig(transform.position);
                UpdateVisuals();
                BroadcastState();
                return true;
            }
            if (_state == MoldState.Ready)
            {
                ItemType outItem = _kind == MoldKind.BrickMold ? ItemType.ClayBrick : ItemType.ClayWallBlock;
                int outCount = _kind == MoldKind.BrickMold ? 4 : 2;
                int leftover = player.Inventory.AddItem(outItem, outCount);
                if (leftover > 0)
                {
                    for (int i = 0; i < leftover; i++)
                    {
                        WorldPickupItem.SpawnDrop(outItem, 1, transform.position + Vector3.up * 0.35f, Random.insideUnitSphere * 0.6f + Vector3.up * 1.1f);
                    }
                }
                _clayFilled = 0;
                _dryTimer = 0f;
                _state = MoldState.Empty;
                if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
                if (player.Tutorial != null) player.Tutorial.NotifyPlasterMixed();
                UpdateVisuals();
                BroadcastState();
                return true;
            }
            if (_state == MoldState.Drying && player.Tutorial != null)
            {
                player.Tutorial.ShowToast($"Сушка: {Mathf.RoundToInt(DryProgress01 * 100f)}% (факел ускоряет)", false);
            }
            return false;
        }
        public bool TryPickupEmpty(IPlayerInteractor player)
        {
            if (_state != MoldState.Empty || player == null || player.Inventory == null) return false;
            ItemType moldItem = _kind == MoldKind.BrickMold ? ItemType.ClayMoldBrick : ItemType.ClayMoldBlock;
            player.Inventory.AddItem(moldItem, 1);
            if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
            Destroy(gameObject);
            return true;
        }
        public string GetPromptText()
        {
            string title = _kind == MoldKind.BrickMold ? "Форма кирпичей" : "Форма блоков";
            string prod = _kind == MoldKind.BrickMold ? "кирпичи (x4)" : "блоки (x2)";
            return _state switch
            {
                MoldState.Empty => $"{title} [0/{_clayNeeded}] — [E] Засыпать глину | [X] Забрать",
                MoldState.Filling => $"{title} [{_clayFilled}/{_clayNeeded}] — [E] Досыпать глину",
                MoldState.Drying => $"{title} — сушка {Mathf.RoundToInt(DryProgress01 * 100f)}% (факел ускоряет)",
                MoldState.Ready => $"{title} — ГОТОВО! [E] Вынуть {prod}",
                _ => title
            };
        }
        private void UpdateVisuals()
        {
            if (_fillVisual == null) return;
            bool visible = _state != MoldState.Empty && _clayFilled > 0;
            _fillVisual.gameObject.SetActive(visible);
            if (!visible) return;
            float fillY = Mathf.Lerp(0.18f, 1.0f, Fill01);
            _fillVisual.localScale = new Vector3(1f, fillY, 1f);
            if (_fillMatInstance != null)
            {
                Color wet = new Color(0.56f, 0.42f, 0.30f, 1f);
                Color dry = new Color(0.95f, 0.85f, 0.72f, 1f);
                _fillMatInstance.color = Color.Lerp(wet, dry, DryProgress01);
                _fillMatInstance.SetFloat("_Smoothness", Mathf.Lerp(0.45f, 0.12f, DryProgress01));
            }
        }
    }
}