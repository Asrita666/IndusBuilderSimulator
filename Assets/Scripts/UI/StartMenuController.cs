using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using IndusBuilder.Character;
using IndusBuilder.Core;
using IndusBuilder.Networking;
using IndusBuilder.Player;
using IndusBuilder.VoxelWorld;

namespace IndusBuilder.UI
{
    public enum MenuSection
    {
        None = 0,
        NewGame = 1,
        LoadSave = 2,
        Online = 3,
        Settings = 4,
        Controls = 5,
        Character = 6
    }
    [System.Serializable]
    public struct SaveSlotRowUi
    {
        public string SlotId;
        public TextMeshProUGUI TitleText;
        public TextMeshProUGUI MetaText;
        public Button SaveBtn;
        public Button LoadBtn;
        public Button DeleteBtn;
    }
    [System.Serializable]
    public struct LobbyListRowUi
    {
        public GameObject Root;
        public TextMeshProUGUI TitleText;
        public TextMeshProUGUI MetaText;
        public Button JoinBtn;
    }
    [System.Serializable]
    public struct LobbyMemberRowUi
    {
        public GameObject Root;
        public Image ReadyDot;
        public TextMeshProUGUI NameText;
        public TextMeshProUGUI RoleText;
        public TextMeshProUGUI ReadyText;
    }
    public enum SettingsTab
    {
        Graphics = 0,
        Audio = 1,
        Controls = 2,
        Interface = 3
    }
    public class StartMenuController : MonoBehaviour
    {
        private enum ConfirmKind
        {
            None = 0,
            Quit = 1,
            ReturnCamp = 2
        }
        private static readonly string[] WindowModeLabels = { "Полноэкранный", "Без рамки", "Оконный" };
        private static readonly string[] FpsLabels = { "60", "90 (PCVR)", "120", "Без лимита" };
        private static readonly string[] GrassLabels = { "Выкл", "Низкая", "Средняя", "Высокая" };
        private static readonly string[] ShadowLabels = { "Выкл", "Средние", "Высокие" };
        private static readonly string[] PresetLabels = { "Низкие", "Средние", "Высокие", "Ультра" };
        private static readonly string[] TexLabels = { "Низкое", "Среднее", "Высокое" };
        private static readonly string[] MsaaLabels = { "Выкл", "2x", "4x" };
        private static readonly string[] ShadowDistLabels = { "60 м", "110 м", "160 м", "220 м" };
        private static readonly string[] VegLabels = { "65%", "100%", "135%" };
        private static readonly string[] VrTurnLabels = { "30°", "45°", "60°" };
        private static readonly string[] CrosshairLabels = { "Точка", "Крупный", "Скрыть" };
        private static readonly string[] TimeLabels = { "Утро 08:00", "День 11:00", "Вечер 17:00" };
        private static readonly float[] TimeHours = { 8.0f, 11.0f, 17.0f };
        private static readonly string[] IslandSizeLabels = { "Малый (512м)", "Средний (1024м)", "Большой (1536м)", "Огромный (2048м)" };
        private static readonly int[] IslandSizes = { 512, 1024, 1536, 2048 };
        private static readonly string[] PrivacyLabels = { "Друзья", "Открытое", "По коду" };
        [SerializeField] private PlayerRigSwitcher _player;
        [SerializeField] private VoxelWorldManager _voxelWorld;
        [SerializeField] private GameObject _menuRoot;
        [SerializeField] private GameObject _hudVitalsRoot;
        [SerializeField] private TextMeshProUGUI _statusText;
        [SerializeField] private Button _continueBtn;
        [SerializeField] private TextMeshProUGUI _continueBtnText;
        [SerializeField] private Button _openNewGameBtn;
        [SerializeField] private Button _openLoadSaveBtn;
        [SerializeField] private Button _openOnlineBtn;
        [SerializeField] private Button _openCharacterBtn;
        [SerializeField] private Button _openSettingsBtn;
        [SerializeField] private Button _openControlsBtn;
        [SerializeField] private Button _returnCampBtn;
        [SerializeField] private Button _quitBtn;
        [SerializeField] private Image[] _navBgs;
        [SerializeField] private GameObject[] _navAccents;
        [SerializeField] private GameObject _rightPanel;
        [SerializeField] private GameObject _newGamePanel;
        [SerializeField] private GameObject _loadSavePanel;
        [SerializeField] private GameObject _onlinePanel;
        [SerializeField] private GameObject _characterPanel;
        [SerializeField] private GameObject _settingsPanel;
        [SerializeField] private GameObject _controlsPanel;
        [SerializeField] private CharacterPreviewRig _previewRig;
        [SerializeField] private RawImage _charPreviewImg;
        [SerializeField] private TMP_InputField _charNameInput;
        [SerializeField] private Button[] _charSkinBtns;
        [SerializeField] private Image[] _charSkinBorders;
        [SerializeField] private Button _charHairPrevBtn;
        [SerializeField] private Button _charHairNextBtn;
        [SerializeField] private TextMeshProUGUI _charHairVal;
        [SerializeField] private Button _charBeardPrevBtn;
        [SerializeField] private Button _charBeardNextBtn;
        [SerializeField] private TextMeshProUGUI _charBeardVal;
        [SerializeField] private Button[] _charHairColBtns;
        [SerializeField] private Image[] _charHairColBorders;
        [SerializeField] private Button[] _charEyeColBtns;
        [SerializeField] private Image[] _charEyeColBorders;
        [SerializeField] private Button[] _charLoinColBtns;
        [SerializeField] private Image[] _charLoinColBorders;
        [SerializeField] private Slider _charHeightSlider;
        [SerializeField] private TextMeshProUGUI _charHeightVal;
        [SerializeField] private Slider _charBuildSlider;
        [SerializeField] private TextMeshProUGUI _charBuildVal;
        [SerializeField] private Button _charRandomBtn;
        [SerializeField] private Button _charResetBtn;
        [SerializeField] private TMP_InputField _seedInput;
        [SerializeField] private Button _randomSeedBtn;
        [SerializeField] private Button _presetValleyBtn;
        [SerializeField] private Button _presetQuarryBtn;
        [SerializeField] private Button _presetLakesBtn;
        [SerializeField] private Button _timePrevBtn;
        [SerializeField] private Button _timeNextBtn;
        [SerializeField] private TextMeshProUGUI _timeValueText;
        [SerializeField] private Button _sizePrevBtn;
        [SerializeField] private Button _sizeNextBtn;
        [SerializeField] private TextMeshProUGUI _sizeValueText;
        [SerializeField] private Button _dayCycleToggleBtn;
        [SerializeField] private TextMeshProUGUI _dayCycleToggleText;
        [SerializeField] private GameObject _newGameWarning;
        [SerializeField] private Button _createWorldBtn;
        [SerializeField] private Button[] _settingsTabBtns;
        [SerializeField] private Image[] _settingsTabBgs;
        [SerializeField] private GameObject[] _settingsTabPanels;
        [SerializeField] private Button _settingsResetBtn;
        [SerializeField] private Button _settingsDoneBtn;
        [SerializeField] private Button _winModePrevBtn;
        [SerializeField] private Button _winModeNextBtn;
        [SerializeField] private TextMeshProUGUI _winModeVal;
        [SerializeField] private Button _resPrevBtn;
        [SerializeField] private Button _resNextBtn;
        [SerializeField] private TextMeshProUGUI _resVal;
        [SerializeField] private Button _vsyncToggleBtn;
        [SerializeField] private TextMeshProUGUI _vsyncVal;
        [SerializeField] private Button _fpsPrevBtn;
        [SerializeField] private Button _fpsNextBtn;
        [SerializeField] private TextMeshProUGUI _fpsVal;
        [SerializeField] private Slider _viewDistSlider;
        [SerializeField] private TextMeshProUGUI _viewDistVal;
        [SerializeField] private Button _grassPrevBtn;
        [SerializeField] private Button _grassNextBtn;
        [SerializeField] private TextMeshProUGUI _grassVal;
        [SerializeField] private Button _shadowPrevBtn;
        [SerializeField] private Button _shadowNextBtn;
        [SerializeField] private TextMeshProUGUI _shadowVal;
        [SerializeField] private Button _postFxToggleBtn;
        [SerializeField] private TextMeshProUGUI _postFxVal;
        [SerializeField] private Slider _fovSlider;
        [SerializeField] private TextMeshProUGUI _fovVal;
        [SerializeField] private Button _presetPrevBtn;
        [SerializeField] private Button _presetNextBtn;
        [SerializeField] private TextMeshProUGUI _presetVal;
        [SerializeField] private Button _texPrevBtn;
        [SerializeField] private Button _texNextBtn;
        [SerializeField] private TextMeshProUGUI _texVal;
        [SerializeField] private Button _msaaPrevBtn;
        [SerializeField] private Button _msaaNextBtn;
        [SerializeField] private TextMeshProUGUI _msaaVal;
        [SerializeField] private Button _shDistPrevBtn;
        [SerializeField] private Button _shDistNextBtn;
        [SerializeField] private TextMeshProUGUI _shDistVal;
        [SerializeField] private Button _vegPrevBtn;
        [SerializeField] private Button _vegNextBtn;
        [SerializeField] private TextMeshProUGUI _vegVal;
        [SerializeField] private Button _bloomToggleBtn;
        [SerializeField] private TextMeshProUGUI _bloomVal;
        [SerializeField] private Button _vignetteToggleBtn;
        [SerializeField] private TextMeshProUGUI _vignetteVal;
        [SerializeField] private Slider _exposureSlider;
        [SerializeField] private TextMeshProUGUI _exposureVal;
        [SerializeField] private Slider _volMasterSlider;
        [SerializeField] private TextMeshProUGUI _volMasterVal;
        [SerializeField] private Slider _volAmbSlider;
        [SerializeField] private TextMeshProUGUI _volAmbVal;
        [SerializeField] private Slider _volSfxSlider;
        [SerializeField] private TextMeshProUGUI _volSfxVal;
        [SerializeField] private Slider _mouseSensSlider;
        [SerializeField] private TextMeshProUGUI _mouseSensVal;
        [SerializeField] private Button _invertYToggleBtn;
        [SerializeField] private TextMeshProUGUI _invertYVal;
        [SerializeField] private Slider _headBobSlider;
        [SerializeField] private TextMeshProUGUI _headBobVal;
        [SerializeField] private Button _vrTurnPrevBtn;
        [SerializeField] private Button _vrTurnNextBtn;
        [SerializeField] private TextMeshProUGUI _vrTurnVal;
        [SerializeField] private Button _topHintsToggleBtn;
        [SerializeField] private TextMeshProUGUI _topHintsVal;
        [SerializeField] private Button _crosshairPrevBtn;
        [SerializeField] private Button _crosshairNextBtn;
        [SerializeField] private TextMeshProUGUI _crosshairVal;
        [SerializeField] private Slider _prevAlphaSlider;
        [SerializeField] private TextMeshProUGUI _prevAlphaVal;
        [SerializeField] private GameObject _confirmModal;
        [SerializeField] private TextMeshProUGUI _confirmTitle;
        [SerializeField] private TextMeshProUGUI _confirmDesc;
        [SerializeField] private Button _confirmCancelBtn;
        [SerializeField] private Button _confirmOkBtn;
        [SerializeField] private Button _saveWorldBtn;
        [SerializeField] private Button _loadWorldBtn;
        [SerializeField] private Button _coopHostBtn;
        [SerializeField] private Button _coopJoinBtn;
        [SerializeField] private Button _coopDisconnectBtn;
        [SerializeField] private TMP_InputField _coopIpInput;
        [SerializeField] private TextMeshProUGUI _coopStatusText;
        [SerializeField] private Button _quickSaveBtn;
        [SerializeField] private SaveSlotRowUi[] _saveSlotRows;
        [SerializeField] private TextMeshProUGUI _loadSaveEmptyHint;
        [SerializeField] private TextMeshProUGUI _steamStatusText;
        [SerializeField] private Image _steamStatusDot;
        [SerializeField] private Button _steamReconnectBtn;
        [SerializeField] private GameObject _onlineBrowserView;
        [SerializeField] private TMP_InputField _lobbyNameInput;
        [SerializeField] private Button _lobbyPrivacyPrevBtn;
        [SerializeField] private Button _lobbyPrivacyNextBtn;
        [SerializeField] private TextMeshProUGUI _lobbyPrivacyVal;
        [SerializeField] private Button _lobbyMaxPrevBtn;
        [SerializeField] private Button _lobbyMaxNextBtn;
        [SerializeField] private TextMeshProUGUI _lobbyMaxVal;
        [SerializeField] private Button _createLobbyBtn;
        [SerializeField] private Button _refreshLobbiesBtn;
        [SerializeField] private LobbyListRowUi[] _lobbyListRows;
        [SerializeField] private TextMeshProUGUI _lobbyListEmptyText;
        [SerializeField] private TMP_InputField _joinCodeInput;
        [SerializeField] private Button _joinByCodeBtn;
        [SerializeField] private GameObject _onlineRoomView;
        [SerializeField] private TextMeshProUGUI _roomTitleText;
        [SerializeField] private TextMeshProUGUI _roomCodeText;
        [SerializeField] private Button _copyCodeBtn;
        [SerializeField] private Button _inviteFriendsBtn;
        [SerializeField] private TextMeshProUGUI _roomWorldMetaText;
        [SerializeField] private LobbyMemberRowUi[] _roomMemberRows;
        [SerializeField] private TextMeshProUGUI _roomChatLogText;
        [SerializeField] private TMP_InputField _roomChatInput;
        [SerializeField] private Button _roomChatSendBtn;
        [SerializeField] private Button _roomReadyBtn;
        [SerializeField] private TextMeshProUGUI _roomReadyBtnText;
        [SerializeField] private Button _roomStartGameBtn;
        [SerializeField] private Button _roomLeaveBtn;
        [SerializeField] private Button _quickSaveMenuBtn;
        [SerializeField] private TextMeshProUGUI _quickSaveMenuBtnText;
        private float _quickSaveFeedbackTimer;
        private float _copyCodeFeedbackTimer;
        private float _onlineAutoRefreshTimer;
        private int _lastLobbyVersion = -1;
        private CoopNetworkManager _subscribedNet;
        private TextMeshProUGUI _copyCodeBtnText;
        private int _draftLobbyPrivacy;
        private int _draftLobbyMaxPlayers = 4;
        private readonly List<LobbyListingInfo> _cachedListings = new List<LobbyListingInfo>();
        public void ConfigureLoadSaveTab(Button navBtn, GameObject panel, Button quickSaveBtn, SaveSlotRowUi[] rows, TextMeshProUGUI emptyHint)
        {
            _openLoadSaveBtn = navBtn;
            _loadSavePanel = panel;
            _quickSaveBtn = quickSaveBtn;
            _saveSlotRows = rows;
            _loadSaveEmptyHint = emptyHint;
        }
        public void ConfigureOnlineHeader(Button navBtn, GameObject panel, TextMeshProUGUI steamTxt, Image steamDot, Button reconnectBtn)
        {
            _openOnlineBtn = navBtn;
            _onlinePanel = panel;
            _steamStatusText = steamTxt;
            _steamStatusDot = steamDot;
            _steamReconnectBtn = reconnectBtn;
        }
        public void ConfigureOnlineBrowser(GameObject view, TMP_InputField nameInput, Button privPrev, Button privNext, TextMeshProUGUI privVal, Button maxPrev, Button maxNext, TextMeshProUGUI maxVal, Button createBtn, Button refreshBtn, LobbyListRowUi[] rows, TextMeshProUGUI emptyText, TMP_InputField joinInput, Button joinBtn)
        {
            _onlineBrowserView = view;
            _lobbyNameInput = nameInput;
            _lobbyPrivacyPrevBtn = privPrev;
            _lobbyPrivacyNextBtn = privNext;
            _lobbyPrivacyVal = privVal;
            _lobbyMaxPrevBtn = maxPrev;
            _lobbyMaxNextBtn = maxNext;
            _lobbyMaxVal = maxVal;
            _createLobbyBtn = createBtn;
            _refreshLobbiesBtn = refreshBtn;
            _lobbyListRows = rows;
            _lobbyListEmptyText = emptyText;
            _joinCodeInput = joinInput;
            _joinByCodeBtn = joinBtn;
        }
        public void ConfigureOnlineRoom(GameObject view, TextMeshProUGUI titleTxt, TextMeshProUGUI codeTxt, Button copyBtn, Button inviteBtn, TextMeshProUGUI metaTxt, LobbyMemberRowUi[] members, TextMeshProUGUI chatLog, TMP_InputField chatInput, Button chatSend, Button readyBtn, TextMeshProUGUI readyTxt, Button startBtn, Button leaveBtn)
        {
            _onlineRoomView = view;
            _roomTitleText = titleTxt;
            _roomCodeText = codeTxt;
            _copyCodeBtn = copyBtn;
            _inviteFriendsBtn = inviteBtn;
            _roomWorldMetaText = metaTxt;
            _roomMemberRows = members;
            _roomChatLogText = chatLog;
            _roomChatInput = chatInput;
            _roomChatSendBtn = chatSend;
            _roomReadyBtn = readyBtn;
            _roomReadyBtnText = readyTxt;
            _roomStartGameBtn = startBtn;
            _roomLeaveBtn = leaveBtn;
        }
        public void ConfigureNavArrays(Image[] bgs, GameObject[] accents)
        {
            _navBgs = bgs;
            _navAccents = accents;
        }
        public void ConfigureQuickSaveMenuButton(Button btn, TextMeshProUGUI lbl)
        {
            _quickSaveMenuBtn = btn;
            _quickSaveMenuBtnText = lbl;
        }
        public void ConfigureCharacterEditor(Button navBtn, GameObject panel, CharacterPreviewRig previewRig, RawImage previewImg, TMP_InputField nameInput, Button[] skinBtns, Image[] skinBorders, Button hairPrev, Button hairNext, TextMeshProUGUI hairVal, Button beardPrev, Button beardNext, TextMeshProUGUI beardVal, Button[] hairColBtns, Image[] hairColBorders, Button[] eyeColBtns, Image[] eyeColBorders, Button[] loinColBtns, Image[] loinColBorders, Slider heightSlider, TextMeshProUGUI heightVal, Slider buildSlider, TextMeshProUGUI buildVal, Button randBtn, Button resetBtn)
        {
            _openCharacterBtn = navBtn;
            _characterPanel = panel;
            _previewRig = previewRig;
            _charPreviewImg = previewImg;
            _charNameInput = nameInput;
            _charSkinBtns = skinBtns;
            _charSkinBorders = skinBorders;
            _charHairPrevBtn = hairPrev;
            _charHairNextBtn = hairNext;
            _charHairVal = hairVal;
            _charBeardPrevBtn = beardPrev;
            _charBeardNextBtn = beardNext;
            _charBeardVal = beardVal;
            _charHairColBtns = hairColBtns;
            _charHairColBorders = hairColBorders;
            _charEyeColBtns = eyeColBtns;
            _charEyeColBorders = eyeColBorders;
            _charLoinColBtns = loinColBtns;
            _charLoinColBorders = loinColBorders;
            _charHeightSlider = heightSlider;
            _charHeightVal = heightVal;
            _charBuildSlider = buildSlider;
            _charBuildVal = buildVal;
            _charRandomBtn = randBtn;
            _charResetBtn = resetBtn;
        }
        private MenuSection _activeSection = MenuSection.None;
        private SettingsTab _activeSettingsTab = SettingsTab.Graphics;
        private ConfirmKind _confirmKind = ConfirmKind.None;
        private UiMenuMode _lastMode = (UiMenuMode)(-1);
        private int _selectedTimeIdx = 1;
        private int _selectedSizeIdx = 1;
        private bool _selectedDayCycle = true;
        private bool _syncingUi;
        public int SelectedIslandSize => IslandSizes[Mathf.Clamp(_selectedSizeIdx, 0, IslandSizes.Length - 1)];
        public void SelectIslandSizeIndex(int idx)
        {
            _selectedSizeIdx = Mathf.Clamp(idx, 0, IslandSizes.Length - 1);
            RefreshNewGameUi();
        }
        public void ConfigureIslandSize(Button prevBtn, Button nextBtn, TextMeshProUGUI valTxt)
        {
            _sizePrevBtn = prevBtn;
            _sizeNextBtn = nextBtn;
            _sizeValueText = valTxt;
        }
        public bool IsMenuVisible => _menuRoot != null && _menuRoot.activeSelf;
        public MenuSection ActiveSection => _activeSection;
        public SettingsTab ActiveSettingsTab => _activeSettingsTab;
        public bool IsConfirmVisible => _confirmModal != null && _confirmModal.activeSelf;
        public string CurrentSeedText => _seedInput != null ? _seedInput.text : string.Empty;
        public void ConfigureCore(PlayerRigSwitcher player, VoxelWorldManager voxelWorld, GameObject menuRoot, GameObject hudVitalsRoot, TextMeshProUGUI statusText, Button continueBtn, TextMeshProUGUI continueBtnText, Button openNewGameBtn, Button openSettingsBtn, Button openControlsBtn, Button returnCampBtn, Button quitBtn, Image[] navBgs, GameObject[] navAccents, GameObject rightPanel, GameObject newGamePanel, GameObject settingsPanel, GameObject controlsPanel)
        {
            _player = player;
            _voxelWorld = voxelWorld;
            _menuRoot = menuRoot;
            _hudVitalsRoot = hudVitalsRoot;
            _statusText = statusText;
            _continueBtn = continueBtn;
            _continueBtnText = continueBtnText;
            _openNewGameBtn = openNewGameBtn;
            _openSettingsBtn = openSettingsBtn;
            _openControlsBtn = openControlsBtn;
            _returnCampBtn = returnCampBtn;
            _quitBtn = quitBtn;
            _navBgs = navBgs;
            _navAccents = navAccents;
            _rightPanel = rightPanel;
            _newGamePanel = newGamePanel;
            _settingsPanel = settingsPanel;
            _controlsPanel = controlsPanel;
        }
        public void ConfigureNewGame(TMP_InputField seedInput, Button randomSeedBtn, Button presetValleyBtn, Button presetQuarryBtn, Button presetLakesBtn, Button timePrevBtn, Button timeNextBtn, TextMeshProUGUI timeValueText, Button dayCycleToggleBtn, TextMeshProUGUI dayCycleToggleText, GameObject warning, Button createWorldBtn)
        {
            _seedInput = seedInput;
            _randomSeedBtn = randomSeedBtn;
            _presetValleyBtn = presetValleyBtn;
            _presetQuarryBtn = presetQuarryBtn;
            _presetLakesBtn = presetLakesBtn;
            _timePrevBtn = timePrevBtn;
            _timeNextBtn = timeNextBtn;
            _timeValueText = timeValueText;
            _dayCycleToggleBtn = dayCycleToggleBtn;
            _dayCycleToggleText = dayCycleToggleText;
            _newGameWarning = warning;
            _createWorldBtn = createWorldBtn;
        }
        public void ConfigureSettingsTabs(Button[] tabBtns, Image[] tabBgs, GameObject[] tabPanels, Button resetBtn, Button doneBtn)
        {
            _settingsTabBtns = tabBtns;
            _settingsTabBgs = tabBgs;
            _settingsTabPanels = tabPanels;
            _settingsResetBtn = resetBtn;
            _settingsDoneBtn = doneBtn;
        }
        public void ConfigureGraphicsControls(Button winPrev, Button winNext, TextMeshProUGUI winVal, Button resPrev, Button resNext, TextMeshProUGUI resVal, Button vsyncBtn, TextMeshProUGUI vsyncVal, Button fpsPrev, Button fpsNext, TextMeshProUGUI fpsVal, Slider viewSlider, TextMeshProUGUI viewVal, Button grassPrev, Button grassNext, TextMeshProUGUI grassVal, Button shadowPrev, Button shadowNext, TextMeshProUGUI shadowVal, Button postFxBtn, TextMeshProUGUI postFxVal, Slider fovSlider, TextMeshProUGUI fovVal)
        {
            _winModePrevBtn = winPrev;
            _winModeNextBtn = winNext;
            _winModeVal = winVal;
            _resPrevBtn = resPrev;
            _resNextBtn = resNext;
            _resVal = resVal;
            _vsyncToggleBtn = vsyncBtn;
            _vsyncVal = vsyncVal;
            _fpsPrevBtn = fpsPrev;
            _fpsNextBtn = fpsNext;
            _fpsVal = fpsVal;
            _viewDistSlider = viewSlider;
            _viewDistVal = viewVal;
            _grassPrevBtn = grassPrev;
            _grassNextBtn = grassNext;
            _grassVal = grassVal;
            _shadowPrevBtn = shadowPrev;
            _shadowNextBtn = shadowNext;
            _shadowVal = shadowVal;
            _postFxToggleBtn = postFxBtn;
            _postFxVal = postFxVal;
            _fovSlider = fovSlider;
            _fovVal = fovVal;
        }
        public void ConfigureExtendedGraphics(Button prPrev, Button prNext, TextMeshProUGUI prVal, Button txPrev, Button txNext, TextMeshProUGUI txVal, Button msPrev, Button msNext, TextMeshProUGUI msVal, Button sdPrev, Button sdNext, TextMeshProUGUI sdVal, Button vgPrev, Button vgNext, TextMeshProUGUI vgVal, Button blBtn, TextMeshProUGUI blVal, Button vnBtn, TextMeshProUGUI vnVal, Slider exSlider, TextMeshProUGUI exVal)
        {
            _presetPrevBtn = prPrev; _presetNextBtn = prNext; _presetVal = prVal;
            _texPrevBtn = txPrev; _texNextBtn = txNext; _texVal = txVal;
            _msaaPrevBtn = msPrev; _msaaNextBtn = msNext; _msaaVal = msVal;
            _shDistPrevBtn = sdPrev; _shDistNextBtn = sdNext; _shDistVal = sdVal;
            _vegPrevBtn = vgPrev; _vegNextBtn = vgNext; _vegVal = vgVal;
            _bloomToggleBtn = blBtn; _bloomVal = blVal;
            _vignetteToggleBtn = vnBtn; _vignetteVal = vnVal;
            _exposureSlider = exSlider; _exposureVal = exVal;
        }
        public void ConfigureAudioAndControls(Slider masterSlider, TextMeshProUGUI masterVal, Slider ambSlider, TextMeshProUGUI ambVal, Slider sfxSlider, TextMeshProUGUI sfxVal, Slider sensSlider, TextMeshProUGUI sensVal, Button invertBtn, TextMeshProUGUI invertVal, Slider bobSlider, TextMeshProUGUI bobVal, Button vrPrev, Button vrNext, TextMeshProUGUI vrVal, Button hintsBtn, TextMeshProUGUI hintsVal, Button crossPrev, Button crossNext, TextMeshProUGUI crossVal, Slider prevAlphaSlider, TextMeshProUGUI prevAlphaVal)
        {
            _volMasterSlider = masterSlider;
            _volMasterVal = masterVal;
            _volAmbSlider = ambSlider;
            _volAmbVal = ambVal;
            _volSfxSlider = sfxSlider;
            _volSfxVal = sfxVal;
            _mouseSensSlider = sensSlider;
            _mouseSensVal = sensVal;
            _invertYToggleBtn = invertBtn;
            _invertYVal = invertVal;
            _headBobSlider = bobSlider;
            _headBobVal = bobVal;
            _vrTurnPrevBtn = vrPrev;
            _vrTurnNextBtn = vrNext;
            _vrTurnVal = vrVal;
            _topHintsToggleBtn = hintsBtn;
            _topHintsVal = hintsVal;
            _crosshairPrevBtn = crossPrev;
            _crosshairNextBtn = crossNext;
            _crosshairVal = crossVal;
            _prevAlphaSlider = prevAlphaSlider;
            _prevAlphaVal = prevAlphaVal;
        }
        public void ConfigureConfirmModal(GameObject modal, TextMeshProUGUI title, TextMeshProUGUI desc, Button cancelBtn, Button okBtn)
        {
            _confirmModal = modal;
            _confirmTitle = title;
            _confirmDesc = desc;
            _confirmCancelBtn = cancelBtn;
            _confirmOkBtn = okBtn;
        }
        public void ConfigureSaveAndCoop(Button saveBtn, Button loadBtn, Button hostBtn, Button joinBtn, Button discBtn, TMP_InputField ipInput, TextMeshProUGUI statusTxt)
        {
            _saveWorldBtn = saveBtn;
            _loadWorldBtn = loadBtn;
            _coopHostBtn = hostBtn;
            _coopJoinBtn = joinBtn;
            _coopDisconnectBtn = discBtn;
            _coopIpInput = ipInput;
            _coopStatusText = statusTxt;
        }
        private void Awake()
        {
            RustHudController.EnsureUiInputModule();
            BindAllControls();
        }
        private void OnEnable()
        {
            RustHudController.EnsureUiInputModule();
            BindAllControls();
            if (_player == null) _player = Object.FindAnyObjectByType<PlayerRigSwitcher>();
            if (_voxelWorld == null) _voxelWorld = Object.FindAnyObjectByType<VoxelWorldManager>();
            if (_player != null)
            {
                _player.OnMenuModeChanged -= ApplyMode;
                _player.OnMenuModeChanged += ApplyMode;
                ApplyMode(_player.ActiveMenu);
            }
            EnsureNetworkSubscription();
            if (_seedInput != null && string.IsNullOrWhiteSpace(_seedInput.text))
            {
                int seed = _voxelWorld != null ? _voxelWorld.WorldSeed : VoxelWorldManager.ActiveWorldSeed;
                _seedInput.text = seed.ToString();
            }
            RefreshSettingsUi();
            RefreshNewGameUi();
            RefreshLoadSaveUi();
            RefreshOnlineUi();
        }
        private void Start()
        {
            EnsureNetworkSubscription();
        }
        private void EnsureNetworkSubscription()
        {
            var net = CoopNetworkManager.Instance;
            if (net == _subscribedNet) return;
            if (_subscribedNet != null)
            {
                _subscribedNet.OnLobbyStateChanged -= RefreshOnlineUi;
                _subscribedNet.OnAutoEnteredLobby -= HandleAutoEnteredLobby;
            }
            _subscribedNet = net;
            if (_subscribedNet != null)
            {
                _subscribedNet.OnLobbyStateChanged -= RefreshOnlineUi;
                _subscribedNet.OnLobbyStateChanged += RefreshOnlineUi;
                _subscribedNet.OnAutoEnteredLobby -= HandleAutoEnteredLobby;
                _subscribedNet.OnAutoEnteredLobby += HandleAutoEnteredLobby;
                _lastLobbyVersion = -1;
            }
        }
        private void HandleAutoEnteredLobby()
        {
            if (_player != null && _player.ActiveMenu != UiMenuMode.StartMenu) _player.SetMenuMode(UiMenuMode.StartMenu);
            _activeSection = MenuSection.Online;
            RefreshOnlineUi();
            RefreshSectionVisuals();
        }
        private void OnDisable()
        {
            if (_player != null) _player.OnMenuModeChanged -= ApplyMode;
            if (_subscribedNet != null)
            {
                _subscribedNet.OnLobbyStateChanged -= RefreshOnlineUi;
                _subscribedNet.OnAutoEnteredLobby -= HandleAutoEnteredLobby;
                _subscribedNet = null;
            }
        }
        private void Update()
        {
            EnsureNetworkSubscription();
            if (_quickSaveFeedbackTimer > 0f)
            {
                _quickSaveFeedbackTimer -= Time.unscaledDeltaTime;
                if (_quickSaveFeedbackTimer <= 0f && _quickSaveMenuBtnText != null)
                {
                    _quickSaveMenuBtnText.text = "Сохранить";
                }
            }
            if (_copyCodeFeedbackTimer > 0f)
            {
                _copyCodeFeedbackTimer -= Time.unscaledDeltaTime;
                if (_copyCodeFeedbackTimer <= 0f && _copyCodeBtnText != null)
                {
                    _copyCodeBtnText.text = "Копировать";
                }
            }
            var net = CoopNetworkManager.Instance;
            if (net != null)
            {
                if (net.LobbyStateVersion != _lastLobbyVersion)
                {
                    _lastLobbyVersion = net.LobbyStateVersion;
                    RefreshOnlineUi();
                }
                if (_activeSection == MenuSection.Online && !net.InLobby)
                {
                    _onlineAutoRefreshTimer -= Time.unscaledDeltaTime;
                    if (_onlineAutoRefreshTimer <= 0f)
                    {
                        _onlineAutoRefreshTimer = 3.0f;
                        net.RefreshLobbies();
                    }
                }
            }
            if (_player == null) return;
            if (_player.ActiveMenu != _lastMode) ApplyMode(_player.ActiveMenu);
            if (_coopStatusText != null && net != null)
            {
                _coopStatusText.text = net.StatusText;
            }
        }
        private void BindAllControls()
        {
            Rebind(_continueBtn, OnContinueClicked);
            Rebind(_quickSaveMenuBtn, OnQuickSaveMenuClicked);
            Rebind(_openNewGameBtn, () => OpenSection(MenuSection.NewGame));
            Rebind(_openLoadSaveBtn, () => OpenSection(MenuSection.LoadSave));
            Rebind(_openOnlineBtn, () => OpenSection(MenuSection.Online));
            Rebind(_openCharacterBtn, () => OpenSection(MenuSection.Character));
            Rebind(_openSettingsBtn, () => OpenSection(MenuSection.Settings));
            if (_charNameInput != null)
            {
                _charNameInput.onEndEdit.RemoveAllListeners();
                _charNameInput.onEndEdit.AddListener(v =>
                {
                    var app = CharacterAppearanceManager.EnsureExists();
                    app.PlayerName = string.IsNullOrWhiteSpace(v) ? "Строитель" : v.Trim();
                    app.ApplyAll(true);
                    RefreshCharacterEditorUi();
                });
            }
            if (_charSkinBtns != null)
            {
                for (int i = 0; i < _charSkinBtns.Length; i++)
                {
                    int idx = i;
                    Rebind(_charSkinBtns[i], () =>
                    {
                        var app = CharacterAppearanceManager.EnsureExists();
                        app.SkinToneIndex = idx;
                        app.ApplyAll(true);
                        RefreshCharacterEditorUi();
                    });
                }
            }
            Rebind(_charHairPrevBtn, () => StepHairStyle(-1));
            Rebind(_charHairNextBtn, () => StepHairStyle(1));
            Rebind(_charBeardPrevBtn, () => StepBeardStyle(-1));
            Rebind(_charBeardNextBtn, () => StepBeardStyle(1));
            if (_charHairColBtns != null)
            {
                for (int i = 0; i < _charHairColBtns.Length; i++)
                {
                    int idx = i;
                    Rebind(_charHairColBtns[i], () =>
                    {
                        var app = CharacterAppearanceManager.EnsureExists();
                        app.HairColorIndex = idx;
                        app.ApplyAll(true);
                        RefreshCharacterEditorUi();
                    });
                }
            }
            if (_charEyeColBtns != null)
            {
                for (int i = 0; i < _charEyeColBtns.Length; i++)
                {
                    int idx = i;
                    Rebind(_charEyeColBtns[i], () =>
                    {
                        var app = CharacterAppearanceManager.EnsureExists();
                        app.EyeColorIndex = idx;
                        app.ApplyAll(true);
                        RefreshCharacterEditorUi();
                    });
                }
            }
            if (_charLoinColBtns != null)
            {
                for (int i = 0; i < _charLoinColBtns.Length; i++)
                {
                    int idx = i;
                    Rebind(_charLoinColBtns[i], () =>
                    {
                        var app = CharacterAppearanceManager.EnsureExists();
                        app.LoinclothColorIndex = idx;
                        app.ApplyAll(true);
                        RefreshCharacterEditorUi();
                    });
                }
            }
            RebindSlider(_charHeightSlider, val =>
            {
                if (_syncingUi) return;
                var app = CharacterAppearanceManager.EnsureExists();
                app.HeightScale = val;
                app.ApplyAll(true);
                RefreshCharacterEditorUi();
            });
            RebindSlider(_charBuildSlider, val =>
            {
                if (_syncingUi) return;
                var app = CharacterAppearanceManager.EnsureExists();
                app.BuildScale = val;
                app.ApplyAll(true);
                RefreshCharacterEditorUi();
            });
            Rebind(_charRandomBtn, () =>
            {
                CharacterAppearanceManager.EnsureExists().Randomize();
                RefreshCharacterEditorUi();
            });
            Rebind(_charResetBtn, () =>
            {
                CharacterAppearanceManager.EnsureExists().ResetDefaults();
                RefreshCharacterEditorUi();
            });
            Rebind(_openControlsBtn, () => OpenSection(MenuSection.Controls));
            Rebind(_quitBtn, () => ShowConfirm(ConfirmKind.Quit));
            Rebind(_quickSaveBtn, () =>
            {
                if (WorldSaveManager.Instance != null)
                {
                    WorldSaveManager.Instance.SaveToSlot("quicksave", "Быстрое сохранение");
                    RefreshLoadSaveUi();
                }
            });
            if (_saveSlotRows != null)
            {
                for (int i = 0; i < _saveSlotRows.Length; i++)
                {
                    string sid = _saveSlotRows[i].SlotId;
                    Rebind(_saveSlotRows[i].SaveBtn, () =>
                    {
                        if (WorldSaveManager.Instance != null)
                        {
                            WorldSaveManager.Instance.SaveToSlot(sid);
                            RefreshLoadSaveUi();
                        }
                    });
                    Rebind(_saveSlotRows[i].LoadBtn, () =>
                    {
                        if (WorldSaveManager.Instance != null)
                        {
                            _activeSection = MenuSection.None;
                            RefreshSectionVisuals();
                            StartCoroutine(WorldSaveManager.Instance.LoadSlotAsync(sid, null, ok =>
                            {
                                if (ok && _player != null) _player.SetMenuMode(UiMenuMode.None);
                            }));
                        }
                    });
                    Rebind(_saveSlotRows[i].DeleteBtn, () =>
                    {
                        if (WorldSaveManager.Instance != null)
                        {
                            WorldSaveManager.Instance.DeleteSlot(sid);
                            RefreshLoadSaveUi();
                        }
                    });
                }
            }
            Rebind(_steamReconnectBtn, () =>
            {
                if (CoopNetworkManager.Instance != null) CoopNetworkManager.Instance.ReconnectSteam();
                RefreshOnlineUi();
            });
            Rebind(_lobbyPrivacyPrevBtn, () => { _draftLobbyPrivacy = (_draftLobbyPrivacy + 2) % 3; RefreshOnlineUi(); });
            Rebind(_lobbyPrivacyNextBtn, () => { _draftLobbyPrivacy = (_draftLobbyPrivacy + 1) % 3; RefreshOnlineUi(); });
            Rebind(_lobbyMaxPrevBtn, () => { _draftLobbyMaxPlayers = Mathf.Clamp(_draftLobbyMaxPlayers - 1, 2, 4); RefreshOnlineUi(); });
            Rebind(_lobbyMaxNextBtn, () => { _draftLobbyMaxPlayers = Mathf.Clamp(_draftLobbyMaxPlayers + 1, 2, 4); RefreshOnlineUi(); });
            Rebind(_createLobbyBtn, () =>
            {
                if (CoopNetworkManager.Instance == null) return;
                string lName = _lobbyNameInput != null ? _lobbyNameInput.text : "Лагерь в джунглях";
                int seed = ParseSeed(CurrentSeedText);
                CoopNetworkManager.Instance.CreateLobby(lName, _draftLobbyMaxPlayers, _draftLobbyPrivacy, seed, IslandSizes[_selectedSizeIdx]);
                RefreshOnlineUi();
            });
            Rebind(_refreshLobbiesBtn, () =>
            {
                if (CoopNetworkManager.Instance != null) CoopNetworkManager.Instance.RefreshLobbies();
                RefreshOnlineUi();
            });
            if (_lobbyListRows != null)
            {
                for (int i = 0; i < _lobbyListRows.Length; i++)
                {
                    int idx = i;
                    Rebind(_lobbyListRows[i].JoinBtn, () =>
                    {
                        if (CoopNetworkManager.Instance != null && idx < _cachedListings.Count)
                        {
                            CoopNetworkManager.Instance.JoinLobbyByListing(_cachedListings[idx]);
                        }
                    });
                }
            }
            Rebind(_joinByCodeBtn, () =>
            {
                if (CoopNetworkManager.Instance != null)
                {
                    string code = _joinCodeInput != null ? _joinCodeInput.text : "127.0.0.1";
                    CoopNetworkManager.Instance.JoinByCodeOrIp(code);
                    RefreshOnlineUi();
                }
            });
            if (_copyCodeBtn != null && _copyCodeBtnText == null) _copyCodeBtnText = _copyCodeBtn.GetComponentInChildren<TextMeshProUGUI>(true);
            Rebind(_copyCodeBtn, () =>
            {
                if (CoopNetworkManager.Instance != null && !string.IsNullOrEmpty(CoopNetworkManager.Instance.LobbyCode))
                {
                    GUIUtility.systemCopyBuffer = CoopNetworkManager.Instance.LobbyCode;
                    if (_copyCodeBtnText != null) _copyCodeBtnText.text = "Скопировано";
                    _copyCodeFeedbackTimer = 1.5f;
                }
            });
            Rebind(_inviteFriendsBtn, () =>
            {
                if (CoopNetworkManager.Instance != null) CoopNetworkManager.Instance.OpenSteamInvite();
            });
            Rebind(_roomChatSendBtn, () =>
            {
                if (CoopNetworkManager.Instance != null && _roomChatInput != null && !string.IsNullOrWhiteSpace(_roomChatInput.text))
                {
                    CoopNetworkManager.Instance.SendLobbyChat(_roomChatInput.text);
                    _roomChatInput.text = string.Empty;
                    RefreshOnlineUi();
                }
            });
            Rebind(_roomReadyBtn, () =>
            {
                if (CoopNetworkManager.Instance != null) CoopNetworkManager.Instance.ToggleLocalReady();
                RefreshOnlineUi();
            });
            Rebind(_roomStartGameBtn, () =>
            {
                if (CoopNetworkManager.Instance != null && CoopNetworkManager.Instance.IsLobbyHost)
                {
                    int seed = ParseSeed(CurrentSeedText);
                    _activeSection = MenuSection.None;
                    RefreshSectionVisuals();
                    CoopNetworkManager.Instance.HostStartLobbyGame(seed, IslandSizes[_selectedSizeIdx], TimeHours[_selectedTimeIdx], _selectedDayCycle);
                }
            });
            Rebind(_roomLeaveBtn, () =>
            {
                if (CoopNetworkManager.Instance != null) CoopNetworkManager.Instance.LeaveLobby();
                RefreshOnlineUi();
            });
            Rebind(_saveWorldBtn, () =>
            {
                if (WorldSaveManager.Instance != null) WorldSaveManager.Instance.SaveWorld();
            });
            Rebind(_loadWorldBtn, () =>
            {
                if (WorldSaveManager.Instance != null && WorldSaveManager.Instance.LoadWorld() && _player != null)
                {
                    _player.SetMenuMode(UiMenuMode.None);
                }
            });
            Rebind(_coopHostBtn, () =>
            {
                if (IndusBuilder.Networking.CoopNetworkManager.Instance != null) IndusBuilder.Networking.CoopNetworkManager.Instance.StartHost(7777);
            });
            Rebind(_coopJoinBtn, () =>
            {
                if (IndusBuilder.Networking.CoopNetworkManager.Instance != null)
                {
                    string ip = _coopIpInput != null ? _coopIpInput.text : "127.0.0.1";
                    if (IndusBuilder.Networking.CoopNetworkManager.Instance.JoinServer(ip, 7777) && _player != null) _player.SetMenuMode(UiMenuMode.None);
                }
            });
            Rebind(_coopDisconnectBtn, () =>
            {
                if (IndusBuilder.Networking.CoopNetworkManager.Instance != null) IndusBuilder.Networking.CoopNetworkManager.Instance.Disconnect();
            });
            Rebind(_randomSeedBtn, OnRandomSeedClicked);
            Rebind(_presetValleyBtn, () => SetSeedText("42069"));
            Rebind(_presetQuarryBtn, () => SetSeedText("777123"));
            Rebind(_presetLakesBtn, () => SetSeedText("314159"));
            Rebind(_timePrevBtn, () => StepStartTime(-1));
            Rebind(_timeNextBtn, () => StepStartTime(1));
            Rebind(_sizePrevBtn, () => StepIslandSize(-1));
            Rebind(_sizeNextBtn, () => StepIslandSize(1));
            Rebind(_dayCycleToggleBtn, ToggleDayCycle);
            Rebind(_createWorldBtn, OnNewGameClicked);
            if (_settingsTabBtns != null)
            {
                for (int i = 0; i < _settingsTabBtns.Length; i++)
                {
                    int idx = i;
                    Rebind(_settingsTabBtns[i], () => OpenSettingsTab((SettingsTab)idx));
                }
            }
            Rebind(_settingsResetBtn, OnResetSettingsClicked);
            Rebind(_settingsDoneBtn, OnSettingsDoneClicked);
            Rebind(_winModePrevBtn, () => StepWindowMode(-1));
            Rebind(_winModeNextBtn, () => StepWindowMode(1));
            Rebind(_resPrevBtn, () => StepResolution(-1));
            Rebind(_resNextBtn, () => StepResolution(1));
            Rebind(_vsyncToggleBtn, ToggleVSync);
            Rebind(_fpsPrevBtn, () => StepFps(-1));
            Rebind(_fpsNextBtn, () => StepFps(1));
            RebindSlider(_viewDistSlider, OnViewDistChanged);
            Rebind(_grassPrevBtn, () => StepGrass(-1));
            Rebind(_grassNextBtn, () => StepGrass(1));
            Rebind(_shadowPrevBtn, () => StepShadows(-1));
            Rebind(_shadowNextBtn, () => StepShadows(1));
            Rebind(_postFxToggleBtn, TogglePostFx);
            Rebind(_presetPrevBtn, () => StepPreset(-1));
            Rebind(_presetNextBtn, () => StepPreset(1));
            Rebind(_texPrevBtn, () => StepTex(-1));
            Rebind(_texNextBtn, () => StepTex(1));
            Rebind(_msaaPrevBtn, () => StepMsaa(-1));
            Rebind(_msaaNextBtn, () => StepMsaa(1));
            Rebind(_shDistPrevBtn, () => StepShDist(-1));
            Rebind(_shDistNextBtn, () => StepShDist(1));
            Rebind(_vegPrevBtn, () => StepVeg(-1));
            Rebind(_vegNextBtn, () => StepVeg(1));
            Rebind(_bloomToggleBtn, ToggleBloom);
            Rebind(_vignetteToggleBtn, ToggleVignette);
            RebindSlider(_exposureSlider, OnExposureChanged);
            RebindSlider(_fovSlider, OnFovChanged);
            RebindSlider(_volMasterSlider, OnVolMasterChanged);
            RebindSlider(_volAmbSlider, OnVolAmbChanged);
            RebindSlider(_volSfxSlider, OnVolSfxChanged);
            RebindSlider(_mouseSensSlider, OnMouseSensChanged);
            Rebind(_invertYToggleBtn, ToggleInvertY);
            RebindSlider(_headBobSlider, OnHeadBobChanged);
            Rebind(_vrTurnPrevBtn, () => StepVrTurn(-1));
            Rebind(_vrTurnNextBtn, () => StepVrTurn(1));
            Rebind(_topHintsToggleBtn, ToggleTopHints);
            Rebind(_crosshairPrevBtn, () => StepCrosshair(-1));
            Rebind(_crosshairNextBtn, () => StepCrosshair(1));
            RebindSlider(_prevAlphaSlider, OnPreviewAlphaChanged);
            Rebind(_confirmCancelBtn, CloseConfirm);
            Rebind(_confirmOkBtn, ExecuteConfirm);
        }
        private static void Rebind(Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
        }
        private static void RebindSlider(Slider sl, UnityEngine.Events.UnityAction<float> action)
        {
            if (sl == null) return;
            sl.onValueChanged.RemoveAllListeners();
            sl.onValueChanged.AddListener(action);
        }
        private void ApplyMode(UiMenuMode mode)
        {
            _lastMode = mode;
            bool show = mode == UiMenuMode.StartMenu;
            if (_menuRoot != null) _menuRoot.SetActive(show);
            if (_hudVitalsRoot != null) _hudVitalsRoot.SetActive(!show);
            bool started = _player != null && _player.HasStartedSession;
            bool hasSave = WorldSaveManager.Instance != null && WorldSaveManager.Instance.HasAnySave();
            if (_continueBtnText != null) _continueBtnText.text = started ? "Продолжить" : (hasSave ? "Продолжить" : "Играть");
            if (_quickSaveMenuBtn != null) _quickSaveMenuBtn.gameObject.SetActive(started);
            if (_returnCampBtn != null) _returnCampBtn.gameObject.SetActive(false);
            if (_newGameWarning != null) _newGameWarning.SetActive(started);
            if (_statusText != null)
            {
                int seed = VoxelWorldManager.ActiveWorldSeed;
                int sz = VoxelWorldManager.ActiveIslandSize;
                _statusText.text = started ? $"Пауза  ·  Сид {seed}  ·  {sz}м" : $"Сид {seed}  ·  {sz}м";
            }
            if (show)
            {
                _activeSection = MenuSection.None;
                _confirmKind = ConfirmKind.None;
                if (_seedInput != null && string.IsNullOrWhiteSpace(_seedInput.text))
                {
                    _seedInput.text = VoxelWorldManager.ActiveWorldSeed.ToString();
                }
                RefreshSectionVisuals();
            }
        }
        public bool HandleEscapeStep()
        {
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
            if (_confirmKind != ConfirmKind.None)
            {
                CloseConfirm();
                return true;
            }
            if (_activeSection != MenuSection.None)
            {
                if (_activeSection == MenuSection.Settings) GameSettingsManager.EnsureExists().Save();
                _activeSection = MenuSection.None;
                RefreshSectionVisuals();
                return true;
            }
            return false;
        }
        public void OpenSection(MenuSection section)
        {
            if (_activeSection == section) _activeSection = MenuSection.None;
            else _activeSection = section;
            if (_activeSection == MenuSection.Settings) RefreshSettingsUi();
            if (_activeSection == MenuSection.NewGame) RefreshNewGameUi();
            if (_activeSection == MenuSection.LoadSave) RefreshLoadSaveUi();
            if (_activeSection == MenuSection.Online)
            {
                RefreshOnlineUi();
                if (CoopNetworkManager.Instance != null && !CoopNetworkManager.Instance.InLobby)
                {
                    StartCoroutine(DeferredRefreshLobbies());
                }
            }
            if (_activeSection == MenuSection.Character) RefreshCharacterEditorUi();
            RefreshSectionVisuals();
        }
        private System.Collections.IEnumerator DeferredRefreshLobbies()
        {
            yield return null;
            if (_activeSection == MenuSection.Online && CoopNetworkManager.Instance != null && !CoopNetworkManager.Instance.InLobby)
            {
                CoopNetworkManager.Instance.RefreshLobbies();
            }
        }
        public void OpenSettingsTab(SettingsTab tab)
        {
            _activeSettingsTab = tab;
            RefreshSectionVisuals();
            RefreshSettingsUi();
        }
        private void RefreshSectionVisuals()
        {
            bool hasRight = _activeSection != MenuSection.None;
            if (_rightPanel != null) _rightPanel.SetActive(hasRight);
            if (_newGamePanel != null) _newGamePanel.SetActive(_activeSection == MenuSection.NewGame);
            if (_loadSavePanel != null) _loadSavePanel.SetActive(_activeSection == MenuSection.LoadSave);
            if (_onlinePanel != null) _onlinePanel.SetActive(_activeSection == MenuSection.Online);
            if (_characterPanel != null) _characterPanel.SetActive(_activeSection == MenuSection.Character);
            if (_settingsPanel != null) _settingsPanel.SetActive(_activeSection == MenuSection.Settings);
            if (_controlsPanel != null) _controlsPanel.SetActive(_activeSection == MenuSection.Controls);
            if (_confirmModal != null) _confirmModal.SetActive(_confirmKind != ConfirmKind.None);
            if (_previewRig != null)
            {
                bool showChar = _menuRoot != null && _menuRoot.activeSelf && _activeSection == MenuSection.Character;
                bool showInv = _player != null && _player.ActiveMenu == UiMenuMode.Inventory;
                _previewRig.SetPreviewActive(showChar || showInv);
                if (showChar && _charPreviewImg != null) _charPreviewImg.texture = _previewRig.PreviewTexture;
            }
            MenuSection[] order = { MenuSection.NewGame, MenuSection.LoadSave, MenuSection.Online, MenuSection.Character, MenuSection.Settings, MenuSection.Controls };
            for (int i = 0; i < order.Length; i++)
            {
                bool active = _activeSection == order[i];
                if (_navBgs != null && i < _navBgs.Length && _navBgs[i] != null)
                {
                    _navBgs[i].color = active ? new Color(0.94f, 0.92f, 0.88f, 0.08f) : new Color(0f, 0f, 0f, 0f);
                }
                if (_navAccents != null && i < _navAccents.Length && _navAccents[i] != null)
                {
                    _navAccents[i].SetActive(active);
                }
            }
            if (_settingsTabBgs != null)
            {
                for (int i = 0; i < _settingsTabBgs.Length; i++)
                {
                    bool active = i == (int)_activeSettingsTab;
                    if (_settingsTabBgs[i] != null)
                    {
                        _settingsTabBgs[i].color = active ? new Color(0.89f, 0.87f, 0.82f, 1f) : new Color(0.89f, 0.87f, 0.82f, 0f);
                    }
                    if (_settingsTabBtns != null && i < _settingsTabBtns.Length && _settingsTabBtns[i] != null)
                    {
                        var lbl = _settingsTabBtns[i].GetComponentInChildren<TextMeshProUGUI>();
                        if (lbl != null) lbl.color = active ? new Color(0.94f, 0.925f, 0.894f, 1f) : new Color(0.68f, 0.66f, 0.62f, 0.90f);
                    }
                }
            }
            if (_settingsTabPanels != null)
            {
                for (int i = 0; i < _settingsTabPanels.Length; i++)
                {
                    if (_settingsTabPanels[i] != null) _settingsTabPanels[i].SetActive(i == (int)_activeSettingsTab);
                }
            }
        }
        private void ShowConfirm(ConfirmKind kind)
        {
            _confirmKind = kind;
            if (_confirmTitle != null)
            {
                _confirmTitle.text = kind == ConfirmKind.Quit ? "Выйти из игры?" : "Вернуться в лагерь?";
            }
            if (_confirmDesc != null)
            {
                _confirmDesc.text = kind == ConfirmKind.Quit ? "Несохранённый прогресс текущей сессии будет потерян." : "Персонаж будет перенесён на точку старта.";
            }
            RefreshSectionVisuals();
        }
        private void CloseConfirm()
        {
            _confirmKind = ConfirmKind.None;
            RefreshSectionVisuals();
        }
        private void ExecuteConfirm()
        {
            ConfirmKind kind = _confirmKind;
            _confirmKind = ConfirmKind.None;
            RefreshSectionVisuals();
            if (kind == ConfirmKind.ReturnCamp)
            {
                if (_player != null) _player.ReturnToCamp();
            }
            else if (kind == ConfirmKind.Quit)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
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
        public void RefreshLoadSaveUi()
        {
            if (WorldSaveManager.Instance == null || _saveSlotRows == null) return;
            var sums = WorldSaveManager.Instance.GetSlotSummaries();
            bool inSession = _player != null && _player.HasStartedSession;
            int foundCount = 0;
            if (_quickSaveBtn != null) _quickSaveBtn.interactable = inSession;
            for (int i = 0; i < _saveSlotRows.Length; i++)
            {
                var row = _saveSlotRows[i];
                SaveSlotSummary sum = default;
                bool matched = false;
                for (int j = 0; j < sums.Count; j++)
                {
                    if (sums[j].SlotId == row.SlotId)
                    {
                        sum = sums[j];
                        matched = true;
                        break;
                    }
                }
                if (!matched) continue;
                if (sum.Exists) foundCount++;
                if (row.TitleText != null) row.TitleText.text = sum.Title;
                if (row.MetaText != null)
                {
                    row.MetaText.text = sum.Exists
                        ? $"{sum.SavedAtIso}  ·  Сид {sum.Seed}  ·  {sum.IslandSize} м  ·  Построек: {sum.PiecesCount}"
                        : "Пустой слот";
                }
                if (row.SaveBtn != null) row.SaveBtn.interactable = inSession;
                if (row.LoadBtn != null) row.LoadBtn.interactable = sum.Exists;
                if (row.DeleteBtn != null) row.DeleteBtn.gameObject.SetActive(sum.Exists);
            }
            if (_loadSaveEmptyHint != null)
            {
                _loadSaveEmptyHint.text = foundCount > 0 ? $"Найдено сохранений: {foundCount}  ·  F5 / F9 — быстрое сохранение" : "Нет сохранений. Начните игру и сохраните мир здесь или клавишей F5.";
            }
        }
        public void RefreshOnlineUi()
        {
            var net = CoopNetworkManager.Instance;
            bool steamOk = net != null && net.IsSteamReady;
            if (_steamStatusText != null) _steamStatusText.text = net != null ? net.SteamStatusBanner : "Сетевой менеджер не найден";
            if (_steamStatusDot != null) _steamStatusDot.color = steamOk ? new Color(0.47f, 0.78f, 0.43f, 1f) : new Color(0.84f, 0.65f, 0.32f, 1f);
            bool inLobby = net != null && net.InLobby;
            if (_onlineBrowserView != null) _onlineBrowserView.SetActive(!inLobby);
            if (_onlineRoomView != null) _onlineRoomView.SetActive(inLobby);
            if (_lobbyPrivacyVal != null) _lobbyPrivacyVal.text = PrivacyLabels[Mathf.Clamp(_draftLobbyPrivacy, 0, PrivacyLabels.Length - 1)];
            if (_lobbyMaxVal != null) _lobbyMaxVal.text = $"{_draftLobbyMaxPlayers} игр.";
            if (!inLobby)
            {
                _cachedListings.Clear();
                if (net != null) _cachedListings.AddRange(net.LobbyListings);
                if (_lobbyListRows != null)
                {
                    for (int i = 0; i < _lobbyListRows.Length; i++)
                    {
                        var r = _lobbyListRows[i];
                        bool show = i < _cachedListings.Count;
                        if (r.Root != null) r.Root.SetActive(show);
                        if (!show) continue;
                        var info = _cachedListings[i];
                        if (r.TitleText != null) r.TitleText.text = $"{info.Name}  ({info.HostName})";
                        if (r.MetaText != null) r.MetaText.text = $"{info.PlayerCount}/{info.MaxPlayers}  ·  Сид {info.Seed}  ·  {info.IslandSize} м";
                    }
                }
                if (_lobbyListEmptyText != null)
                {
                    _lobbyListEmptyText.gameObject.SetActive(_cachedListings.Count == 0);
                    _lobbyListEmptyText.text = steamOk
                        ? "Открытых лобби Spacewar пока нет — создайте своё или введите код."
                        : "Запустите Steam (Spacewar 480) для поиска онлайн-лобби или подключитесь по IP.";
                }
            }
            else if (net != null)
            {
                if (_roomTitleText != null) _roomTitleText.text = net.LobbyName;
                if (_roomCodeText != null) _roomCodeText.text = $"Код: {net.LobbyCode}";
                if (_inviteFriendsBtn != null) _inviteFriendsBtn.interactable = steamOk;
                if (_roomWorldMetaText != null) _roomWorldMetaText.text = $"Игроки: {net.LobbyMembers.Count}/{net.LobbyMaxPlayers}  ·  Сид {net.LobbySeed}  ·  {net.LobbyIslandSize} м";
                if (_roomMemberRows != null)
                {
                    for (int i = 0; i < _roomMemberRows.Length; i++)
                    {
                        var mr = _roomMemberRows[i];
                        bool filled = i < net.LobbyMembers.Count;
                        if (mr.Root != null) mr.Root.SetActive(true);
                        if (filled)
                        {
                            var m = net.LobbyMembers[i];
                            if (mr.NameText != null) mr.NameText.text = m.Name;
                            if (mr.RoleText != null) mr.RoleText.text = m.IsHost ? $"Хост · {m.TransportTag}" : m.TransportTag;
                            if (mr.ReadyText != null) mr.ReadyText.text = m.IsReady ? "Готов" : "Ожидание";
                            if (mr.ReadyDot != null) mr.ReadyDot.color = m.IsReady ? new Color(0.47f, 0.78f, 0.43f, 1f) : new Color(0.68f, 0.63f, 0.52f, 1f);
                        }
                        else
                        {
                            if (mr.NameText != null) mr.NameText.text = "Свободный слот";
                            if (mr.RoleText != null) mr.RoleText.text = string.Empty;
                            if (mr.ReadyText != null) mr.ReadyText.text = "—";
                            if (mr.ReadyDot != null) mr.ReadyDot.color = new Color(0.32f, 0.32f, 0.32f, 0.6f);
                        }
                    }
                }
                if (_roomChatLogText != null)
                {
                    _roomChatLogText.text = net.LobbyChatLog.Count > 0 ? string.Join("\n", net.LobbyChatLog) : "Чат лобби пуст.";
                }
                if (_roomReadyBtnText != null) _roomReadyBtnText.text = net.LocalReady ? "Не готов" : "Готов";
                if (_roomStartGameBtn != null) _roomStartGameBtn.gameObject.SetActive(net.IsLobbyHost);
            }
        }
        public void OnQuickSaveMenuClicked()
        {
            if (WorldSaveManager.Instance != null && WorldSaveManager.Instance.SaveToSlot("quicksave", "Быстрое сохранение"))
            {
                if (_quickSaveMenuBtnText != null) _quickSaveMenuBtnText.text = "Сохранено";
                _quickSaveFeedbackTimer = 1.6f;
                if (_activeSection == MenuSection.LoadSave) RefreshLoadSaveUi();
            }
        }
        public void OnContinueClicked()
        {
            _activeSection = MenuSection.None;
            _confirmKind = ConfirmKind.None;
            if (_player != null && _player.HasStartedSession)
            {
                _player.ResumeFromMenu();
                return;
            }
            if (WorldSaveManager.Instance != null && WorldSaveManager.Instance.HasAnySave())
            {
                string latest = WorldSaveManager.Instance.GetMostRecentSlotId();
                if (!string.IsNullOrEmpty(latest))
                {
                    StartCoroutine(WorldSaveManager.Instance.LoadSlotAsync(latest, null, ok =>
                    {
                        if (ok && _player != null) _player.SetMenuMode(UiMenuMode.None);
                        else if (_player != null) _player.ResumeFromMenu();
                    }));
                    return;
                }
            }
            if (_player != null) _player.ResumeFromMenu();
        }
        public void OnRandomSeedClicked()
        {
            SetSeedText(Random.Range(100000, 999999).ToString());
        }
        private void StepStartTime(int delta)
        {
            _selectedTimeIdx = (_selectedTimeIdx + delta + TimeLabels.Length) % TimeLabels.Length;
            RefreshNewGameUi();
        }
        private void StepIslandSize(int delta)
        {
            _selectedSizeIdx = (_selectedSizeIdx + delta + IslandSizeLabels.Length) % IslandSizeLabels.Length;
            RefreshNewGameUi();
        }
        private void ToggleDayCycle()
        {
            _selectedDayCycle = !_selectedDayCycle;
            RefreshNewGameUi();
        }
        private void RefreshNewGameUi()
        {
            if (_timeValueText != null) _timeValueText.text = TimeLabels[_selectedTimeIdx];
            if (_sizeValueText != null) _sizeValueText.text = IslandSizeLabels[_selectedSizeIdx];
            if (_dayCycleToggleText != null) _dayCycleToggleText.text = _selectedDayCycle ? "Вкл" : "Выкл";
        }
        public void OnNewGameClicked()
        {
            int seed = ParseSeed(CurrentSeedText);
            SetSeedText(seed.ToString());
            _activeSection = MenuSection.None;
            _confirmKind = ConfirmKind.None;
            RefreshSectionVisuals();
            if (_player != null)
            {
                StartCoroutine(_player.StartNewWorldAsync(seed, TimeHours[_selectedTimeIdx], _selectedDayCycle, IslandSizes[_selectedSizeIdx]));
            }
        }
        public void OnReturnCampClicked()
        {
            ShowConfirm(ConfirmKind.ReturnCamp);
        }
        public void OnQuitClicked()
        {
            ShowConfirm(ConfirmKind.Quit);
        }
        private void OnResetSettingsClicked()
        {
            GameSettingsManager.EnsureExists().ResetDefaults(true);
            RefreshSettingsUi();
        }
        private void OnSettingsDoneClicked()
        {
            GameSettingsManager.EnsureExists().Save();
            _activeSection = MenuSection.None;
            RefreshSectionVisuals();
        }
        private void StepWindowMode(int delta)
        {
            var s = GameSettingsManager.EnsureExists();
            s.WindowMode = (s.WindowMode + delta + WindowModeLabels.Length) % WindowModeLabels.Length;
            s.ApplyGraphics();
            RefreshSettingsUi();
        }
        private void StepResolution(int delta)
        {
            var s = GameSettingsManager.EnsureExists();
            int count = s.GetAvailableResolutions().Count;
            s.ResolutionIndex = (s.ResolutionIndex + delta + count) % count;
            s.ApplyGraphics();
            RefreshSettingsUi();
        }
        private void ToggleVSync()
        {
            var s = GameSettingsManager.EnsureExists();
            s.VSync = !s.VSync;
            s.ApplyGraphics();
            RefreshSettingsUi();
        }
        private void StepFps(int delta)
        {
            var s = GameSettingsManager.EnsureExists();
            s.TargetFpsIndex = (s.TargetFpsIndex + delta + FpsLabels.Length) % FpsLabels.Length;
            s.ApplyGraphics();
            RefreshSettingsUi();
        }
        private void OnViewDistChanged(float val)
        {
            if (_syncingUi) return;
            var s = GameSettingsManager.EnsureExists();
            s.ViewDistance = Mathf.RoundToInt(val);
            s.ApplyGraphics();
            RefreshSettingsUi();
        }
        private void StepGrass(int delta)
        {
            var s = GameSettingsManager.EnsureExists();
            s.GrassQuality = (s.GrassQuality + delta + GrassLabels.Length) % GrassLabels.Length;
            s.ApplyGraphics();
            RefreshSettingsUi();
        }
        private void StepShadows(int delta)
        {
            var s = GameSettingsManager.EnsureExists();
            s.ShadowQuality = (s.ShadowQuality + delta + ShadowLabels.Length) % ShadowLabels.Length;
            s.ApplyGraphics();
            RefreshSettingsUi();
        }
        private void TogglePostFx()
        {
            var s = GameSettingsManager.EnsureExists();
            s.PostProcessing = !s.PostProcessing;
            s.ApplyGraphics();
            RefreshSettingsUi();
        }
        private void StepPreset(int delta)
        {
            var s = GameSettingsManager.EnsureExists();
            s.ApplyPreset((s.GraphicsPreset + delta + PresetLabels.Length) % PresetLabels.Length);
            RefreshSettingsUi();
        }
        private void StepTex(int delta)
        {
            var s = GameSettingsManager.EnsureExists();
            s.TextureQuality = (s.TextureQuality + delta + TexLabels.Length) % TexLabels.Length;
            s.ApplyGraphics();
            RefreshSettingsUi();
        }
        private void StepMsaa(int delta)
        {
            var s = GameSettingsManager.EnsureExists();
            s.MsaaIndex = (s.MsaaIndex + delta + MsaaLabels.Length) % MsaaLabels.Length;
            s.ApplyGraphics();
            RefreshSettingsUi();
        }
        private void StepShDist(int delta)
        {
            var s = GameSettingsManager.EnsureExists();
            s.ShadowDistanceLevel = (s.ShadowDistanceLevel + delta + ShadowDistLabels.Length) % ShadowDistLabels.Length;
            s.ApplyGraphics();
            RefreshSettingsUi();
        }
        private void StepVeg(int delta)
        {
            var s = GameSettingsManager.EnsureExists();
            s.VegetationDensity = (s.VegetationDensity + delta + VegLabels.Length) % VegLabels.Length;
            s.ApplyGraphics();
            RefreshSettingsUi();
        }
        private void ToggleBloom()
        {
            var s = GameSettingsManager.EnsureExists();
            s.BloomEnabled = !s.BloomEnabled;
            s.ApplyGraphics();
            RefreshSettingsUi();
        }
        private void ToggleVignette()
        {
            var s = GameSettingsManager.EnsureExists();
            s.VignetteEnabled = !s.VignetteEnabled;
            s.ApplyGraphics();
            RefreshSettingsUi();
        }
        private void OnExposureChanged(float val)
        {
            if (_syncingUi) return;
            var s = GameSettingsManager.EnsureExists();
            s.ExposureBias = val;
            s.ApplyGraphics();
            RefreshSettingsUi();
        }
        private void OnFovChanged(float val)
        {
            if (_syncingUi) return;
            var s = GameSettingsManager.EnsureExists();
            s.Fov = Mathf.Round(val);
            s.ApplyControls();
            RefreshSettingsUi();
        }
        private void OnVolMasterChanged(float val)
        {
            if (_syncingUi) return;
            var s = GameSettingsManager.EnsureExists();
            s.MasterVolume = val;
            s.ApplyAudio();
            RefreshSettingsUi();
        }
        private void OnVolAmbChanged(float val)
        {
            if (_syncingUi) return;
            var s = GameSettingsManager.EnsureExists();
            s.AmbientVolume = val;
            s.ApplyAudio();
            RefreshSettingsUi();
        }
        private void OnVolSfxChanged(float val)
        {
            if (_syncingUi) return;
            var s = GameSettingsManager.EnsureExists();
            s.SfxVolume = val;
            s.ApplyAudio();
            RefreshSettingsUi();
        }
        private void OnMouseSensChanged(float val)
        {
            if (_syncingUi) return;
            var s = GameSettingsManager.EnsureExists();
            s.MouseSensitivity = val;
            s.ApplyControls();
            RefreshSettingsUi();
        }
        private void ToggleInvertY()
        {
            var s = GameSettingsManager.EnsureExists();
            s.InvertY = !s.InvertY;
            s.ApplyControls();
            RefreshSettingsUi();
        }
        private void OnHeadBobChanged(float val)
        {
            if (_syncingUi) return;
            var s = GameSettingsManager.EnsureExists();
            s.HeadBob = val;
            s.ApplyControls();
            RefreshSettingsUi();
        }
        private void StepVrTurn(int delta)
        {
            var s = GameSettingsManager.EnsureExists();
            s.VrSnapAngleIndex = (s.VrSnapAngleIndex + delta + VrTurnLabels.Length) % VrTurnLabels.Length;
            s.ApplyControls();
            RefreshSettingsUi();
        }
        private void ToggleTopHints()
        {
            var s = GameSettingsManager.EnsureExists();
            s.ShowTopHints = !s.ShowTopHints;
            s.ApplyInterface();
            RefreshSettingsUi();
        }
        private void StepCrosshair(int delta)
        {
            var s = GameSettingsManager.EnsureExists();
            s.CrosshairMode = (s.CrosshairMode + delta + CrosshairLabels.Length) % CrosshairLabels.Length;
            s.ApplyInterface();
            RefreshSettingsUi();
        }
        private void OnPreviewAlphaChanged(float val)
        {
            if (_syncingUi) return;
            var s = GameSettingsManager.EnsureExists();
            s.PreviewAlpha = val;
            s.ApplyInterface();
            RefreshSettingsUi();
        }
        public void RefreshSettingsUi()
        {
            var s = GameSettingsManager.EnsureExists();
            _syncingUi = true;
            if (_winModeVal != null) _winModeVal.text = WindowModeLabels[Mathf.Clamp(s.WindowMode, 0, WindowModeLabels.Length - 1)];
            if (_resVal != null) _resVal.text = s.GetResolutionLabel();
            if (_vsyncVal != null) _vsyncVal.text = s.VSync ? "Вкл" : "Выкл";
            if (_fpsVal != null) _fpsVal.text = FpsLabels[Mathf.Clamp(s.TargetFpsIndex, 0, FpsLabels.Length - 1)];
            if (_viewDistSlider != null) _viewDistSlider.SetValueWithoutNotify(s.ViewDistance);
            if (_viewDistVal != null) _viewDistVal.text = $"{GameSettingsManager.GetViewDistanceMeters(s.ViewDistance)} м";
            if (_grassVal != null) _grassVal.text = GrassLabels[Mathf.Clamp(s.GrassQuality, 0, GrassLabels.Length - 1)];
            if (_shadowVal != null) _shadowVal.text = ShadowLabels[Mathf.Clamp(s.ShadowQuality, 0, ShadowLabels.Length - 1)];
            if (_postFxVal != null) _postFxVal.text = s.PostProcessing ? "Вкл" : "Выкл";
            if (_presetVal != null) _presetVal.text = PresetLabels[Mathf.Clamp(s.GraphicsPreset, 0, PresetLabels.Length - 1)];
            if (_texVal != null) _texVal.text = TexLabels[Mathf.Clamp(s.TextureQuality, 0, TexLabels.Length - 1)];
            if (_msaaVal != null) _msaaVal.text = MsaaLabels[Mathf.Clamp(s.MsaaIndex, 0, MsaaLabels.Length - 1)];
            if (_shDistVal != null) _shDistVal.text = ShadowDistLabels[Mathf.Clamp(s.ShadowDistanceLevel, 0, ShadowDistLabels.Length - 1)];
            if (_vegVal != null) _vegVal.text = VegLabels[Mathf.Clamp(s.VegetationDensity, 0, VegLabels.Length - 1)];
            if (_bloomVal != null) _bloomVal.text = s.BloomEnabled ? "Вкл" : "Выкл";
            if (_vignetteVal != null) _vignetteVal.text = s.VignetteEnabled ? "Вкл" : "Выкл";
            if (_exposureSlider != null) _exposureSlider.SetValueWithoutNotify(s.ExposureBias);
            if (_exposureVal != null) _exposureVal.text = s.ExposureBias.ToString("+0.0;-0.0;0.0");
            if (_fovSlider != null) _fovSlider.SetValueWithoutNotify(s.Fov);
            if (_fovVal != null) _fovVal.text = $"{Mathf.RoundToInt(s.Fov)}°";
            if (_volMasterSlider != null) _volMasterSlider.SetValueWithoutNotify(s.MasterVolume);
            if (_volMasterVal != null) _volMasterVal.text = $"{Mathf.RoundToInt(s.MasterVolume * 100f)}%";
            if (_volAmbSlider != null) _volAmbSlider.SetValueWithoutNotify(s.AmbientVolume);
            if (_volAmbVal != null) _volAmbVal.text = $"{Mathf.RoundToInt(s.AmbientVolume * 100f)}%";
            if (_volSfxSlider != null) _volSfxSlider.SetValueWithoutNotify(s.SfxVolume);
            if (_volSfxVal != null) _volSfxVal.text = $"{Mathf.RoundToInt(s.SfxVolume * 100f)}%";
            if (_mouseSensSlider != null) _mouseSensSlider.SetValueWithoutNotify(s.MouseSensitivity);
            if (_mouseSensVal != null) _mouseSensVal.text = s.MouseSensitivity.ToString("0.00");
            if (_invertYVal != null) _invertYVal.text = s.InvertY ? "Вкл" : "Выкл";
            if (_headBobSlider != null) _headBobSlider.SetValueWithoutNotify(s.HeadBob);
            if (_headBobVal != null) _headBobVal.text = $"{Mathf.RoundToInt(s.HeadBob * 100f)}%";
            if (_vrTurnVal != null) _vrTurnVal.text = VrTurnLabels[Mathf.Clamp(s.VrSnapAngleIndex, 0, VrTurnLabels.Length - 1)];
            if (_topHintsVal != null) _topHintsVal.text = s.ShowTopHints ? "Вкл" : "Выкл";
            if (_crosshairVal != null) _crosshairVal.text = CrosshairLabels[Mathf.Clamp(s.CrosshairMode, 0, CrosshairLabels.Length - 1)];
            if (_prevAlphaSlider != null) _prevAlphaSlider.SetValueWithoutNotify(s.PreviewAlpha);
            if (_prevAlphaVal != null) _prevAlphaVal.text = $"{Mathf.RoundToInt(s.PreviewAlpha * 100f)}%";
            _syncingUi = false;
        }
        private void StepHairStyle(int delta)
        {
            var app = CharacterAppearanceManager.EnsureExists();
            int n = CharacterAppearanceManager.HairStyleLabels.Length;
            app.HairStyleIndex = (app.HairStyleIndex + delta + n) % n;
            app.ApplyAll(true);
            RefreshCharacterEditorUi();
        }
        private void StepBeardStyle(int delta)
        {
            var app = CharacterAppearanceManager.EnsureExists();
            int n = CharacterAppearanceManager.BeardStyleLabels.Length;
            app.BeardStyleIndex = (app.BeardStyleIndex + delta + n) % n;
            app.ApplyAll(true);
            RefreshCharacterEditorUi();
        }
        public void RefreshCharacterEditorUi()
        {
            var app = CharacterAppearanceManager.EnsureExists();
            _syncingUi = true;
            if (_charNameInput != null && _charNameInput.text != app.PlayerName) _charNameInput.SetTextWithoutNotify(app.PlayerName);
            if (_charHairVal != null) _charHairVal.text = CharacterAppearanceManager.HairStyleLabels[Mathf.Clamp(app.HairStyleIndex, 0, CharacterAppearanceManager.HairStyleLabels.Length - 1)];
            if (_charBeardVal != null) _charBeardVal.text = CharacterAppearanceManager.BeardStyleLabels[Mathf.Clamp(app.BeardStyleIndex, 0, CharacterAppearanceManager.BeardStyleLabels.Length - 1)];
            if (_charHeightSlider != null) _charHeightSlider.SetValueWithoutNotify(app.HeightScale);
            if (_charHeightVal != null) _charHeightVal.text = $"{Mathf.RoundToInt(app.HeightScale * 100f)}%";
            if (_charBuildSlider != null) _charBuildSlider.SetValueWithoutNotify(app.BuildScale);
            if (_charBuildVal != null) _charBuildVal.text = $"{Mathf.RoundToInt(app.BuildScale * 100f)}%";
            HighlightSwatches(_charSkinBorders, app.SkinToneIndex);
            HighlightSwatches(_charHairColBorders, app.HairColorIndex);
            HighlightSwatches(_charEyeColBorders, app.EyeColorIndex);
            HighlightSwatches(_charLoinColBorders, app.LoinclothColorIndex);
            if (_previewRig != null && _charPreviewImg != null) _charPreviewImg.texture = _previewRig.PreviewTexture;
            _syncingUi = false;
        }
        private static void HighlightSwatches(Image[] borders, int selectedIdx)
        {
            if (borders == null) return;
            for (int i = 0; i < borders.Length; i++)
            {
                if (borders[i] == null) continue;
                borders[i].color = i == selectedIdx ? new Color(0.95f, 0.90f, 0.78f, 1f) : new Color(0.28f, 0.30f, 0.32f, 0.65f);
            }
        }
    }
}
