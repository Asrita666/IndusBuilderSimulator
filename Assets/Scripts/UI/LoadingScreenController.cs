using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IndusBuilder.UI
{
    public class LoadingScreenController : MonoBehaviour
    {
        public static LoadingScreenController Instance { get; private set; }
        private static readonly string[] SurvivalTips =
        {
            "Глина чаще всего залегает вдоль берегов рек и озёр — ищите рыжие пласты.",
            "Сначала возведите каркас из палок, затем заполните его глиной [ПКМ] и размажьте [ЛКМ].",
            "Зажгите факел на [F], чтобы обжечь сырую глину до прочной водостойкой терракоты.",
            "Для добычи железной и серной руды нужна кирка — скрафтите её на верстаке [Q].",
            "Глиняная печь переплавляет 3 железной руды в 2 слитка железа и древесный уголь.",
            "Установите шалаш-лежанку, чтобы пропускать ночь и закрепить точку возрождения.",
            "Приседайте на [Ctrl] рядом с волками и кабанами, чтобы не спугнуть и не спровоцировать их.",
            "Удерживайте [Tab] при строительстве, чтобы включить точную сетку относительно ближайшего блока.",
            "Мастерок-гладилка экономит глину и белую известь при отделке стен вдвое.",
            "Создавайте кооп-лобби через вкладку «Онлайн-игра» — работает через Steam Spacewar (480)."
        };
        [SerializeField] private GameObject _root;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private Image _artworkImage;
        [SerializeField] private Sprite[] _artworkSprites;
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _subtitleText;
        [SerializeField] private TextMeshProUGUI _stageText;
        [SerializeField] private TextMeshProUGUI _percentText;
        [SerializeField] private TextMeshProUGUI _tipText;
        [SerializeField] private Image _progressFill;
        private bool _fadingOut;
        private float _artScale = 1f;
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
        public void ConfigureArtwork(Image artImg, Sprite[] arts, TextMeshProUGUI pctTxt, TextMeshProUGUI tipTxt)
        {
            _artworkImage = artImg;
            _artworkSprites = arts;
            _percentText = pctTxt;
            _tipText = tipTxt;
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
        private void Update()
        {
            if (_root == null || !_root.activeSelf) return;
            float dt = Time.unscaledDeltaTime;
            if (_fadingOut)
            {
                if (_canvasGroup != null)
                {
                    _canvasGroup.alpha = Mathf.MoveTowards(_canvasGroup.alpha, 0f, dt / 0.32f);
                    if (_canvasGroup.alpha <= 0.001f)
                    {
                        _fadingOut = false;
                        _root.SetActive(false);
                    }
                }
                else
                {
                    _fadingOut = false;
                    _root.SetActive(false);
                }
                return;
            }
            if (_artworkImage != null)
            {
                _artScale = Mathf.Min(1.06f, _artScale + dt * 0.008f);
                _artworkImage.rectTransform.localScale = new Vector3(_artScale, _artScale, 1f);
            }
        }
        public void Show(string title, string subtitle, int artIndex = -1)
        {
            _fadingOut = false;
            _artScale = 1f;
            if (_root != null)
            {
                _root.SetActive(true);
                _root.transform.SetAsLastSibling();
            }
            if (_canvasGroup != null) _canvasGroup.alpha = 1f;
            if (_artworkImage != null && _artworkSprites != null && _artworkSprites.Length > 0)
            {
                int idx = artIndex >= 0 && artIndex < _artworkSprites.Length ? artIndex : Random.Range(0, _artworkSprites.Length);
                _artworkImage.sprite = _artworkSprites[idx];
                _artworkImage.rectTransform.localScale = Vector3.one;
                _artworkImage.enabled = _artworkImage.sprite != null;
            }
            if (_titleText != null) _titleText.text = title;
            if (_subtitleText != null) _subtitleText.text = subtitle;
            if (_tipText != null && SurvivalTips.Length > 0)
            {
                _tipText.text = SurvivalTips[Random.Range(0, SurvivalTips.Length)];
            }
            SetProgress(0.05f, "Подготовка...");
        }
        public void SetProgress(float ratio01, string stage)
        {
            CurrentProgress = Mathf.Clamp01(ratio01);
            if (_stageText != null) _stageText.text = stage;
            if (_percentText != null) _percentText.text = $"{Mathf.RoundToInt(CurrentProgress * 100f)}%";
            if (_progressFill != null) RustSlotView.SetProgressBarFill(_progressFill, CurrentProgress);
        }
        public void Hide()
        {
            CurrentProgress = 1f;
            if (_root != null && _root.activeSelf)
            {
                _fadingOut = true;
            }
        }
        public void HideImmediate()
        {
            _fadingOut = false;
            CurrentProgress = 1f;
            if (_root != null) _root.SetActive(false);
        }
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
