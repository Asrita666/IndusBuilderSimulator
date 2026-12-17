using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IndusBuilder.Building;
using IndusBuilder.Core;
using IndusBuilder.Player;

namespace IndusBuilder.UI
{
    public class SurvivalHudController : MonoBehaviour
    {
        [SerializeField] private PlayerRigSwitcher _player;
        [SerializeField] private TutorialManager _tutorial;
        [SerializeField] private DynamicPoolVolume _pool;
        [SerializeField] private Image[] _hotbarBackgrounds = new Image[6];
        [SerializeField] private Image[] _hotbarBorders = new Image[6];
        [SerializeField] private TextMeshProUGUI _basketModeText;
        [SerializeField] private Image _clayFillBar;
        [SerializeField] private Image _plasterFillBar;
        [SerializeField] private Image _waterFillBar;
        [SerializeField] private TextMeshProUGUI _clayValueText;
        [SerializeField] private TextMeshProUGUI _plasterValueText;
        [SerializeField] private TextMeshProUGUI _waterValueText;
        [SerializeField] private GameObject _poolPanel;
        [SerializeField] private TextMeshProUGUI _poolStatusText;
        [SerializeField] private GameObject _tutorialPanel;
        [SerializeField] private TextMeshProUGUI _tutorialStepHeader;
        [SerializeField] private TextMeshProUGUI _tutorialHintText;
        [SerializeField] private Image _tutorialProgressBar;
        [SerializeField] private TextMeshProUGUI _tutorialChecklistText;
        [SerializeField] private Image _crosshairDot;
        [SerializeField] private TextMeshProUGUI _hoverSurfaceText;
        [SerializeField] private GameObject _toastPanel;
        [SerializeField] private Image _toastBackground;
        [SerializeField] private TextMeshProUGUI _toastText;
        [SerializeField] private GameObject _pausePanel;
        private static readonly Color SlotIdleBg = new Color(0.08f, 0.11f, 0.09f, 0.84f);
        private static readonly Color SlotActiveBg = new Color(0.18f, 0.25f, 0.16f, 0.96f);
        private static readonly Color BorderIdle = new Color(0.30f, 0.38f, 0.29f, 0.85f);
        private static readonly Color BorderActive = new Color(0.90f, 0.60f, 0.22f, 1.0f);
        private static readonly Color ToneAllowed = new Color(0.42f, 0.78f, 0.46f, 1.0f);
        private static readonly Color ToneBlocked = new Color(0.86f, 0.36f, 0.26f, 1.0f);
        private static readonly Color ToneInteract = new Color(0.92f, 0.72f, 0.26f, 1.0f);
        public void ConfigureAll(
            PlayerRigSwitcher player,
            TutorialManager tutorial,
            DynamicPoolVolume pool,
            Image[] hotbarBackgrounds,
            Image[] hotbarBorders,
            TextMeshProUGUI basketModeText,
            Image clayFillBar,
            Image plasterFillBar,
            Image waterFillBar,
            TextMeshProUGUI clayValueText,
            TextMeshProUGUI plasterValueText,
            TextMeshProUGUI waterValueText,
            GameObject poolPanel,
            TextMeshProUGUI poolStatusText,
            GameObject tutorialPanel,
            TextMeshProUGUI tutorialStepHeader,
            TextMeshProUGUI tutorialHintText,
            Image tutorialProgressBar,
            TextMeshProUGUI tutorialChecklistText,
            Image crosshairDot,
            TextMeshProUGUI hoverSurfaceText,
            GameObject toastPanel,
            Image toastBackground,
            TextMeshProUGUI toastText,
            GameObject pausePanel)
        {
            _player = player;
            _tutorial = tutorial;
            _pool = pool;
            _hotbarBackgrounds = hotbarBackgrounds;
            _hotbarBorders = hotbarBorders;
            _basketModeText = basketModeText;
            _clayFillBar = clayFillBar;
            _plasterFillBar = plasterFillBar;
            _waterFillBar = waterFillBar;
            _clayValueText = clayValueText;
            _plasterValueText = plasterValueText;
            _waterValueText = waterValueText;
            _poolPanel = poolPanel;
            _poolStatusText = poolStatusText;
            _tutorialPanel = tutorialPanel;
            _tutorialStepHeader = tutorialStepHeader;
            _tutorialHintText = tutorialHintText;
            _tutorialProgressBar = tutorialProgressBar;
            _tutorialChecklistText = tutorialChecklistText;
            _crosshairDot = crosshairDot;
            _hoverSurfaceText = hoverSurfaceText;
            _toastPanel = toastPanel;
            _toastBackground = toastBackground;
            _toastText = toastText;
            _pausePanel = pausePanel;
        }
        public void OnResumeClicked()
        {
            if (_player != null) _player.SetPaused(false);
        }
        public void OnReturnToCampClicked()
        {
            if (_player != null) _player.ReturnToCamp();
        }
        private void Update()
        {
            if (_player == null) return;
            UpdateHotbar();
            UpdateResources();
            UpdateTutorialPanel();
            UpdateCrosshairAndToast();
            if (_pausePanel != null && _pausePanel.activeSelf != _player.IsPaused)
            {
                _pausePanel.SetActive(_player.IsPaused);
            }
        }
        private void UpdateHotbar()
        {
            int activeIdx = (int)_player.ActiveTool;
            for (int i = 0; i < 6; i++)
            {
                bool active = i == activeIdx;
                if (_hotbarBackgrounds != null && i < _hotbarBackgrounds.Length && _hotbarBackgrounds[i] != null)
                {
                    _hotbarBackgrounds[i].color = active ? SlotActiveBg : SlotIdleBg;
                }
                if (_hotbarBorders != null && i < _hotbarBorders.Length && _hotbarBorders[i] != null)
                {
                    _hotbarBorders[i].color = active ? BorderActive : BorderIdle;
                }
            }
            if (_basketModeText != null)
            {
                bool showMode = _player.ActiveTool == PlayerToolType.ClayBasket;
                _basketModeText.gameObject.SetActive(showMode);
                if (showMode)
                {
                    _basketModeText.text = _player.BasketMode == ClayBasketMode.AddClay
                        ? "Режим корзины: Лепка стен  [ПКМ — сменить]"
                        : "Режим корзины: Обмазка стен  [ПКМ — сменить]";
                }
            }
        }
        private void UpdateResources()
        {
            if (_clayValueText != null) _clayValueText.text = $"{_player.RawClayCount}";
            if (_clayFillBar != null) _clayFillBar.fillAmount = Mathf.Clamp01(_player.RawClayCount / 24f);
            if (_plasterValueText != null) _plasterValueText.text = $"{_player.PlasterClayAmount:F1}";
            if (_plasterFillBar != null) _plasterFillBar.fillAmount = Mathf.Clamp01(_player.PlasterClayAmount / 16f);
            if (_waterValueText != null) _waterValueText.text = $"{_player.WaterInJug:F1}/{_player.MaxJugWater:F0} л";
            if (_waterFillBar != null) _waterFillBar.fillAmount = Mathf.Clamp01(_player.WaterInJug / Mathf.Max(_player.MaxJugWater, 0.1f));
            if (_poolPanel != null && _pool != null)
            {
                bool hasWater = _pool.WaterSurfaceCells > 0;
                if (_poolPanel.activeSelf != hasWater) _poolPanel.SetActive(hasWater);
                if (hasWater && _poolStatusText != null)
                {
                    int pct = Mathf.RoundToInt(_pool.WatertightRatio * 100f);
                    string stateNote = _pool.IsOverflowing ? " (Перелив!)" : (_pool.WatertightRatio < 0.7f ? " (Просачивается!)" : " (Герметично)");
                    _poolStatusText.text = $"Бассейн: {pct}%{stateNote}";
                    _poolStatusText.color = _pool.WatertightRatio >= 0.7f ? ToneAllowed : ToneInteract;
                }
            }
        }
        private void UpdateTutorialPanel()
        {
            if (_tutorial == null || _tutorialPanel == null) return;
            if (_tutorialPanel.activeSelf != _tutorial.IsVisible) _tutorialPanel.SetActive(_tutorial.IsVisible);
            if (!_tutorial.IsVisible) return;
            if (_tutorialStepHeader != null)
            {
                int stepNum = Mathf.Min(_tutorial.CurrentStepIndex + 1, _tutorial.TotalSteps);
                _tutorialStepHeader.text = _tutorial.IsFinished
                    ? "Обучение завершено  [H — скрыть]"
                    : $"Этап {stepNum} / {_tutorial.TotalSteps}  ({_tutorial.ProgressLabel})  [H]";
            }
            if (_tutorialHintText != null) _tutorialHintText.text = _tutorial.CurrentStepHint;
            if (_tutorialProgressBar != null) _tutorialProgressBar.fillAmount = _tutorial.CurrentProgress01;
            if (_tutorialChecklistText != null)
            {
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < TutorialManager.StepTitles.Length; i++)
                {
                    if (i < _tutorial.CurrentStepIndex) sb.AppendLine($"<color=#6BC275>[+] {TutorialManager.StepTitles[i]}</color>");
                    else if (i == _tutorial.CurrentStepIndex) sb.AppendLine($"<color=#E59A38>> {TutorialManager.StepTitles[i]}</color>");
                    else sb.AppendLine($"<color=#8EA08C>  {TutorialManager.StepTitles[i]}</color>");
                }
                _tutorialChecklistText.text = sb.ToString();
            }
        }
        private void UpdateCrosshairAndToast()
        {
            Color dotCol = Palette.HudLight;
            if (_player.HoverTone == CrosshairTone.Allowed) dotCol = ToneAllowed;
            else if (_player.HoverTone == CrosshairTone.Blocked) dotCol = ToneBlocked;
            else if (_player.HoverTone == CrosshairTone.Interact) dotCol = ToneInteract;
            if (_crosshairDot != null) _crosshairDot.color = dotCol;
            if (_hoverSurfaceText != null)
            {
                bool hasHover = !string.IsNullOrEmpty(_player.HoverLabel) && !_player.IsPaused;
                _hoverSurfaceText.gameObject.SetActive(hasHover);
                if (hasHover)
                {
                    _hoverSurfaceText.text = _player.HoverLabel;
                    _hoverSurfaceText.color = _player.HoverTone == CrosshairTone.Neutral ? Palette.HudLight : dotCol;
                }
            }
            if (_toastPanel != null && _tutorial != null)
            {
                string toast = _tutorial.ActiveToast;
                bool showToast = !string.IsNullOrEmpty(toast);
                if (_toastPanel.activeSelf != showToast) _toastPanel.SetActive(showToast);
                if (showToast)
                {
                    if (_toastText != null) _toastText.text = toast;
                    if (_toastBackground != null)
                    {
                        _toastBackground.color = _tutorial.IsToastWarning
                            ? new Color(0.45f, 0.14f, 0.10f, 0.92f)
                            : new Color(0.10f, 0.22f, 0.13f, 0.92f);
                    }
                }
            }
        }
    }
}
