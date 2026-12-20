using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IndusBuilder.UI
{
    public class LoadingScreenController : MonoBehaviour
    {
        public static LoadingScreenController Instance { get; private set; }
        [SerializeField] private GameObject _root;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _subtitleText;
        [SerializeField] private TextMeshProUGUI _stageText;
        [SerializeField] private Image _progressFill;
        public bool IsVisible => _root != null && _root.activeSelf;
        public float CurrentProgress { get; private set; }
        public void Configure(GameObject root, CanvasGroup cg, TextMeshProUGUI title, TextMeshProUGUI subtitle, TextMeshProUGUI stage, Image progressFill)
        {
            _root = root;
            _canvasGroup = cg;
            _titleText = title;
            _subtitleText = subtitle;
            _stageText = stage;
            _progressFill = progressFill;
        }
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (_root != null) _root.SetActive(false);
        }
        public void Show(string title, string subtitle)
        {
            if (_root != null) _root.SetActive(true);
            if (_canvasGroup != null) _canvasGroup.alpha = 1f;
            if (_titleText != null) _titleText.text = title;
            if (_subtitleText != null) _subtitleText.text = subtitle;
            SetProgress(0.05f, "Подготовка...");
        }
        public void SetProgress(float ratio01, string stage)
        {
            CurrentProgress = Mathf.Clamp01(ratio01);
            if (_stageText != null) _stageText.text = stage;
            if (_progressFill != null) RustSlotView.SetProgressBarFill(_progressFill, CurrentProgress);
        }
        public void Hide()
        {
            CurrentProgress = 1f;
            if (_root != null) _root.SetActive(false);
        }
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
