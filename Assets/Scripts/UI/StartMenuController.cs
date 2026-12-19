using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IndusBuilder.Player;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.UI
{
    public class StartMenuController : MonoBehaviour
    {
        [SerializeField] private PlayerRigSwitcher _player;
        [SerializeField] private VoxelWorldManager _voxelWorld;
        [SerializeField] private GameObject _menuRoot;
        [SerializeField] private Button _continueBtn;
        [SerializeField] private TextMeshProUGUI _continueBtnText;
        [SerializeField] private TMP_InputField _seedInput;
        [SerializeField] private Button _randomSeedBtn;
        [SerializeField] private Button _newGameBtn;
        [SerializeField] private Button _returnCampBtn;
        [SerializeField] private Button _quitBtn;
        [SerializeField] private GameObject _hudVitalsRoot;
        private UiMenuMode _lastMode = (UiMenuMode)(-1);
        public bool IsMenuVisible => _menuRoot != null && _menuRoot.activeSelf;
        public string CurrentSeedText => _seedInput != null ? _seedInput.text : string.Empty;
        public void Configure(
            PlayerRigSwitcher player,
            VoxelWorldManager voxelWorld,
            GameObject menuRoot,
            Button continueBtn,
            TextMeshProUGUI continueBtnText,
            TMP_InputField seedInput,
            Button randomSeedBtn,
            Button newGameBtn,
            Button returnCampBtn,
            Button quitBtn,
            GameObject hudVitalsRoot)
        {
            _player = player;
            _voxelWorld = voxelWorld;
            _menuRoot = menuRoot;
            _continueBtn = continueBtn;
            _continueBtnText = continueBtnText;
            _seedInput = seedInput;
            _randomSeedBtn = randomSeedBtn;
            _newGameBtn = newGameBtn;
            _returnCampBtn = returnCampBtn;
            _quitBtn = quitBtn;
            _hudVitalsRoot = hudVitalsRoot;
            BindButtons();
        }
        private void Awake()
        {
            RustHudController.EnsureUiInputModule();
            BindButtons();
        }
        private void OnEnable()
        {
            RustHudController.EnsureUiInputModule();
            BindButtons();
            if (_player == null) _player = Object.FindAnyObjectByType<PlayerRigSwitcher>();
            if (_voxelWorld == null) _voxelWorld = Object.FindAnyObjectByType<VoxelWorldManager>();
            if (_player != null)
            {
                _player.OnMenuModeChanged -= ApplyMode;
                _player.OnMenuModeChanged += ApplyMode;
                ApplyMode(_player.ActiveMenu);
            }
            if (_seedInput != null && string.IsNullOrWhiteSpace(_seedInput.text))
            {
                int seed = _voxelWorld != null ? _voxelWorld.WorldSeed : VoxelWorldManager.ActiveWorldSeed;
                _seedInput.text = seed.ToString();
            }
        }
        private void OnDisable()
        {
            if (_player != null) _player.OnMenuModeChanged -= ApplyMode;
        }
        private void Update()
        {
            if (_player == null) return;
            if (_player.ActiveMenu != _lastMode) ApplyMode(_player.ActiveMenu);
        }
        private void BindButtons()
        {
            Rebind(_continueBtn, OnContinueClicked);
            Rebind(_randomSeedBtn, OnRandomSeedClicked);
            Rebind(_newGameBtn, OnNewGameClicked);
            Rebind(_returnCampBtn, OnReturnCampClicked);
            Rebind(_quitBtn, OnQuitClicked);
        }
        private static void Rebind(Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
        }
        private void ApplyMode(UiMenuMode mode)
        {
            _lastMode = mode;
            bool show = mode == UiMenuMode.StartMenu;
            if (_menuRoot != null) _menuRoot.SetActive(show);
            if (_hudVitalsRoot != null) _hudVitalsRoot.SetActive(!show);
            bool started = _player != null && _player.HasStartedSession;
            if (_continueBtnText != null) _continueBtnText.text = started ? "Продолжить" : "Играть";
            if (_returnCampBtn != null) _returnCampBtn.gameObject.SetActive(started);
            if (show && _seedInput != null && string.IsNullOrWhiteSpace(_seedInput.text))
            {
                _seedInput.text = VoxelWorldManager.ActiveWorldSeed.ToString();
            }
        }
        public static int ParseSeed(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return Random.Range(100000, 999999);
            string trimmed = raw.Trim();
            if (int.TryParse(trimmed, out int parsed)) return parsed;
            unchecked
            {
                uint hash = 2166136261u;
                for (int i = 0; i < trimmed.Length; i++)
                {
                    hash ^= trimmed[i];
                    hash *= 16777619u;
                }
                int result = (int)(hash & 0x7FFFFFFFu);
                return result == 0 ? 42069 : result;
            }
        }
        public void SetSeedText(string text)
        {
            if (_seedInput != null) _seedInput.text = text;
        }
        public void OnContinueClicked()
        {
            if (_player != null) _player.ResumeFromMenu();
        }
        public void OnRandomSeedClicked()
        {
            if (_seedInput != null) _seedInput.text = Random.Range(100000, 999999).ToString();
        }
        public void OnNewGameClicked()
        {
            int seed = ParseSeed(CurrentSeedText);
            if (_seedInput != null) _seedInput.text = seed.ToString();
            if (_player != null) _player.StartNewWorld(seed);
        }
        public void OnReturnCampClicked()
        {
            if (_player != null) _player.ReturnToCamp();
        }
        public void OnQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
