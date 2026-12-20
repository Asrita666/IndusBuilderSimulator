using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using IndusBuilder.Audio;
using IndusBuilder.Building;
using IndusBuilder.Character;
using IndusBuilder.Inventory;
using IndusBuilder.Player;
using IndusBuilder.VoxelWorld;
using IndusBuilder.World;
namespace IndusBuilder.Networking
{
    public enum CoopRole
    {
        Offline = 0,
        Host = 1,
        Client = 2
    }
    [Serializable]
    public class CoopPacket
    {
        public string Type;
        public string PeerId;
        public string Name;
        public string Text;
        public int Seed;
        public int IslandSize;
        public float X;
        public float Y;
        public float Z;
        public float Yaw;
        public int IntA;
        public int IntB;
        public float FloatA;
        public float FloatB;
    }
    public class CoopNetworkManager : MonoBehaviour
    {
        public const int MaxPlayers = 4;
        private const int MaxWorldLog = 2000;
        public static CoopNetworkManager Instance { get; private set; }
        public static bool IsOnlineActive => Instance != null && (Instance.InLobby || Instance.Role != CoopRole.Offline);
        public static bool ApplyingRemote { get; private set; }
        [SerializeField] private GameObject _survivorPrefab;
        public GameObject SurvivorPrefab => _survivorPrefab;
        public CoopRole Role { get; private set; } = CoopRole.Offline;
        public string LocalPeerId { get; private set; }
        public string LocalPlayerName = "Строитель";
        public string StatusText { get; private set; } = "Офлайн";
        public bool InLobby { get; private set; }
        public bool IsLobbyHost => InLobby && Role == CoopRole.Host;
        public string LobbyName { get; private set; } = "Лагерь в джунглях";
        public string LobbyCode { get; private set; } = string.Empty;
        public int LobbyPrivacyMode { get; private set; }
        public int LobbyMaxPlayers { get; private set; } = 4;
        public int LobbySeed { get; private set; } = 42069;
        public int LobbyIslandSize { get; private set; } = 1024;
        public bool LocalReady { get; private set; }
        public int LobbyStateVersion { get; private set; }
        public SteamSpacewarTransport SteamTransport => _steam;
        public bool IsSteamReady => _steam != null && _steam.IsSteamInitialized;
        public string SteamStatusBanner => IsSteamReady
            ? $"Steam Spacewar (480) · {_steam.SteamPersonaName}"
            : $"Локальная сеть TCP ({(_steam != null && !string.IsNullOrEmpty(_steam.LastSteamError) ? _steam.LastSteamError : "Steam не запущен")})";
        public List<LobbyMemberInfo> LobbyMembers { get; } = new List<LobbyMemberInfo>();
        public List<LobbyListingInfo> LobbyListings { get; } = new List<LobbyListingInfo>();
        public List<string> LobbyChatLog { get; } = new List<string>();
        public event Action OnLobbyStateChanged;
        public event Action OnAutoEnteredLobby;
        public event Action<string, float> OnLocalPvpBroadcast;
        public int ConnectedPlayers => !InLobby ? 1 : Mathf.Max(1, LobbyMembers.Count);
        public int ActiveAvatarCount => _avatars.Count;
        private SteamSpacewarTransport _steam;
        private TcpListener _listener;
        private Thread _acceptThread;
        private readonly List<TcpClient> _hostClients = new List<TcpClient>();
        private readonly object _clientsLock = new object();
        private TcpClient _clientSocket;
        private Thread _recvThread;
        private readonly ConcurrentQueue<CoopPacket> _inbox = new ConcurrentQueue<CoopPacket>();
        private readonly Dictionary<string, RemotePlayerAvatar> _avatars = new Dictionary<string, RemotePlayerAvatar>();
        private readonly Dictionary<string, bool> _tcpReadyMap = new Dictionary<string, bool>();
        private readonly Dictionary<string, string> _tcpNameMap = new Dictionary<string, string>();
        private readonly List<CoopPacket> _worldOpLog = new List<CoopPacket>();
        private readonly Dictionary<string, WorldPickupItem> _syncedDrops = new Dictionary<string, WorldPickupItem>();
        private volatile bool _running;
        private float _poseSendTimer;
        private float _timeSendTimer;
        private float _animalSendTimer;
        private int _poseSeq;
        private string _lastAppearancePayload = string.Empty;
        private int _tcpPort = 7777;
        private PlayerRigSwitcher _rig;
        private DesktopPlayerController _dpc;
        private VoxelWorldManager _voxelWorld;
        private BuildingPlacementSystem _buildingSystem;
        private DayNightAtmosphere _atmosphere;
        private PlayerInventory _inventory;
        private ToolController _tools;
        private BiomeFaunaSpawner _faunaSpawner;
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            LocalPeerId = Guid.NewGuid().ToString("N").Substring(0, 8);
            var app = CharacterAppearanceManager.EnsureExists();
            if (!string.IsNullOrWhiteSpace(app.PlayerName)) LocalPlayerName = app.PlayerName.Trim();
            app.OnAppearanceChanged -= HandleLocalAppearanceChanged;
            app.OnAppearanceChanged += HandleLocalAppearanceChanged;
            EnsureSceneRefs();
            EnsureSteamTransport();
        }
        private void EnsureSceneRefs()
        {
            if (_rig == null) _rig = FindAnyObjectByType<PlayerRigSwitcher>();
            if (_dpc == null) _dpc = FindAnyObjectByType<DesktopPlayerController>();
            if (_voxelWorld == null) _voxelWorld = FindAnyObjectByType<VoxelWorldManager>();
            if (_buildingSystem == null) _buildingSystem = FindAnyObjectByType<BuildingPlacementSystem>();
            if (_atmosphere == null) _atmosphere = FindAnyObjectByType<DayNightAtmosphere>();
            if (_tools == null) _tools = FindAnyObjectByType<ToolController>();
            if (_faunaSpawner == null) _faunaSpawner = FindAnyObjectByType<BiomeFaunaSpawner>();
            if (_inventory == null)
            {
                _inventory = _rig != null ? _rig.Inventory : FindAnyObjectByType<PlayerInventory>();
                if (_inventory != null)
                {
                    _inventory.OnChanged -= HandleLocalInventoryChanged;
                    _inventory.OnChanged += HandleLocalInventoryChanged;
                }
            }
        }
        private void NotifyLobbyChanged()
        {
            LobbyStateVersion++;
            OnLobbyStateChanged?.Invoke();
        }
        private void EnsureSteamTransport()
        {
            if (_steam == null) _steam = GetComponent<SteamSpacewarTransport>();
            if (_steam == null) _steam = gameObject.AddComponent<SteamSpacewarTransport>();
            _steam.OnLobbyCreated -= HandleSteamLobbyCreated;
            _steam.OnLobbyCreated += HandleSteamLobbyCreated;
            _steam.OnLobbyEntered -= HandleSteamLobbyEntered;
            _steam.OnLobbyEntered += HandleSteamLobbyEntered;
            _steam.OnLobbyMembersChanged -= HandleSteamMembersChanged;
            _steam.OnLobbyMembersChanged += HandleSteamMembersChanged;
            _steam.OnLobbyListUpdated -= HandleSteamLobbyList;
            _steam.OnLobbyListUpdated += HandleSteamLobbyList;
            _steam.OnLobbyChatReceived -= HandleSteamChatMsg;
            _steam.OnLobbyChatReceived += HandleSteamChatMsg;
            _steam.OnLobbySystemNotice -= HandleSteamSystemNotice;
            _steam.OnLobbySystemNotice += HandleSteamSystemNotice;
            _steam.OnP2PPacketReceived -= HandleSteamP2P;
            _steam.OnP2PPacketReceived += HandleSteamP2P;
            _steam.OnLobbyGameStartSignal -= HandleGameStartSignal;
            _steam.OnLobbyGameStartSignal += HandleGameStartSignal;
            _steam.OnInviteAutoJoin -= HandleInviteAutoJoin;
            _steam.OnInviteAutoJoin += HandleInviteAutoJoin;
            if (_steam.TryInitialize())
            {
                LocalPeerId = _steam.LocalSteamId.ToString();
                if (!string.IsNullOrEmpty(_steam.SteamPersonaName) && LocalPlayerName == "Строитель") LocalPlayerName = _steam.SteamPersonaName;
            }
        }
        public void SetSurvivorPrefab(GameObject prefab)
        {
            _survivorPrefab = prefab;
        }
        public Vector3 GetLocalSpawnOffset()
        {
            int idx = 0;
            for (int i = 0; i < LobbyMembers.Count; i++)
            {
                if (LobbyMembers[i].PeerId == LocalPeerId)
                {
                    idx = i;
                    break;
                }
            }
            if (idx == 0) return Vector3.zero;
            float angle = idx * (Mathf.PI * 0.5f);
            return new Vector3(Mathf.Cos(angle) * 1.6f, 0f, Mathf.Sin(angle) * 1.6f);
        }
        public RemotePlayerAvatar GetAvatar(string peerId)
        {
            if (string.IsNullOrEmpty(peerId)) return null;
            return _avatars.TryGetValue(peerId, out var av) ? av : null;
        }
        public bool ReconnectSteam()
        {
            EnsureSteamTransport();
            bool ok = IsSteamReady;
            NotifyLobbyChanged();
            return ok;
        }
        public void CreateLobby(string lobbyName, int maxPlayers, int privacyMode, int seed, int islandSize)
        {
            LeaveLobby();
            LobbyName = string.IsNullOrWhiteSpace(lobbyName) ? "Лагерь в джунглях" : lobbyName.Trim();
            LobbyMaxPlayers = Mathf.Clamp(maxPlayers, 2, MaxPlayers);
            LobbyPrivacyMode = Mathf.Clamp(privacyMode, 0, 2);
            LobbySeed = seed;
            LobbyIslandSize = islandSize;
            LocalReady = true;
            LobbyChatLog.Clear();
            _worldOpLog.Clear();
            if (IsSteamReady)
            {
                StatusText = "Создание Steam-лобби...";
                _steam.CreateLobby(LobbyName, LobbyMaxPlayers, LobbyPrivacyMode, seed, islandSize);
                NotifyLobbyChanged();
                return;
            }
            if (StartHost(_tcpPort))
            {
                InLobby = true;
                LobbyCode = $"{GetLocalIp()}:{_tcpPort}";
                AppendChat("Система", $"Создано LAN-лобби ({LobbyCode})");
                RebuildLocalTcpMembers();
                NotifyLobbyChanged();
            }
        }
        public void RefreshLobbies()
        {
            if (IsSteamReady)
            {
                _steam.RefreshLobbyList();
            }
            else
            {
                LobbyListings.Clear();
                NotifyLobbyChanged();
            }
        }
        public void JoinLobbyByListing(LobbyListingInfo info)
        {
            if (info.IsLocalTcp && !string.IsNullOrEmpty(info.TcpAddress))
            {
                JoinByCodeOrIp(info.TcpAddress);
                return;
            }
            if (IsSteamReady && info.LobbyId != 0)
            {
                LeaveLobby();
                StatusText = "Вход в Steam-лобби...";
                _steam.JoinLobby(info.LobbyId);
                NotifyLobbyChanged();
            }
        }
        public bool JoinByCodeOrIp(string codeOrIp)
        {
            string raw = string.IsNullOrWhiteSpace(codeOrIp) ? "127.0.0.1" : codeOrIp.Trim();
            if (ulong.TryParse(raw, out ulong steamLobbyId) && steamLobbyId > 1000000 && IsSteamReady)
            {
                LeaveLobby();
                StatusText = "Вход в Steam-лобби...";
                _steam.JoinLobby(steamLobbyId);
                NotifyLobbyChanged();
                return true;
            }
            string ip = raw;
            int port = _tcpPort;
            int colon = raw.LastIndexOf(':');
            if (colon > 0 && int.TryParse(raw.Substring(colon + 1), out int parsedPort))
            {
                ip = raw.Substring(0, colon);
                port = parsedPort;
            }
            bool ok = JoinServer(ip, port);
            if (ok)
            {
                InLobby = true;
                LobbyName = $"Комната {ip}";
                LobbyCode = $"{ip}:{port}";
                LocalReady = false;
                LobbyChatLog.Clear();
                AppendChat("Система", $"Подключено к {LobbyCode}");
                RebuildLocalTcpMembers();
                NotifyLobbyChanged();
            }
            return ok;
        }
        public void LeaveLobby()
        {
            if (_steam != null && _steam.IsInSteamLobby) _steam.LeaveLobby();
            Disconnect();
            InLobby = false;
            LobbyCode = string.Empty;
            LocalReady = false;
            LobbyMembers.Clear();
            LobbyChatLog.Clear();
            _tcpReadyMap.Clear();
            _tcpNameMap.Clear();
            _worldOpLog.Clear();
            _syncedDrops.Clear();
            _lastAppearancePayload = string.Empty;
            NotifyLobbyChanged();
        }
        public void ToggleLocalReady()
        {
            if (!InLobby) return;
            LocalReady = !LocalReady;
            if (_steam != null && _steam.IsInSteamLobby)
            {
                _steam.SetLocalReady(LocalReady);
            }
            else
            {
                _tcpReadyMap[LocalPeerId] = LocalReady;
                SendPacket(new CoopPacket { Type = "lobby_ready", PeerId = LocalPeerId, Name = LocalPlayerName, IntA = LocalReady ? 1 : 0 });
                RebuildLocalTcpMembers();
            }
            NotifyLobbyChanged();
        }
        public void SendLobbyChat(string message)
        {
            if (!InLobby || string.IsNullOrWhiteSpace(message)) return;
            string clean = message.Trim();
            if (_steam != null && _steam.IsInSteamLobby)
            {
                _steam.SendLobbyChat(clean);
            }
            else
            {
                AppendChat(LocalPlayerName, clean);
                SendPacket(new CoopPacket { Type = "lobby_chat", PeerId = LocalPeerId, Name = LocalPlayerName, Text = clean });
                NotifyLobbyChanged();
            }
        }
        public void OpenSteamInvite()
        {
            if (_steam != null && _steam.IsInSteamLobby)
            {
                bool opened = _steam.OpenInviteOverlay();
                if (!opened && !string.IsNullOrEmpty(LobbyCode))
                {
                    GUIUtility.systemCopyBuffer = LobbyCode;
                    AppendChat("Система", "Оверлей Steam отключён — код лобби скопирован в буфер, отправь другу");
                    NotifyLobbyChanged();
                }
            }
        }
        public void HostStartLobbyGame(int seed, int islandSize, float startHour, bool dayCycle)
        {
            if (!IsLobbyHost) return;
            LobbySeed = seed;
            LobbyIslandSize = islandSize;
            _worldOpLog.Clear();
            _syncedDrops.Clear();
            if (_steam != null && _steam.IsInSteamLobby)
            {
                _steam.BroadcastGameStart(seed, islandSize, startHour);
            }
            else
            {
                SendPacket(new CoopPacket
                {
                    Type = "start_game",
                    PeerId = LocalPeerId,
                    Name = LocalPlayerName,
                    Seed = seed,
                    IslandSize = islandSize,
                    FloatA = startHour,
                    IntA = dayCycle ? 1 : 0
                });
            }
            EnsureSceneRefs();
            if (_rig != null)
            {
                _rig.StartCoroutine(_rig.StartNewWorldAsync(seed, startHour, dayCycle, islandSize, () => BroadcastAppearance(true)));
            }
        }
        private void HandleInviteAutoJoin()
        {
            OnAutoEnteredLobby?.Invoke();
        }
        private void HandleSteamSystemNotice(string notice)
        {
            AppendChat("Система", notice);
            if (JungleAudioManager.Instance != null) JungleAudioManager.Instance.PlayPickup();
            EnsureSceneRefs();
            if (_rig != null && _rig.HasStartedSession && _rig.Tutorial != null) _rig.Tutorial.ShowToast(notice, false);
            NotifyLobbyChanged();
        }
        private void HandleSteamLobbyCreated(bool ok, ulong lobbyId, string err)
        {
            if (!ok)
            {
                StatusText = err;
                NotifyLobbyChanged();
                return;
            }
            InLobby = true;
            Role = CoopRole.Host;
            LobbyCode = lobbyId.ToString();
            StatusText = $"Steam-лобби ({LobbyCode})";
            AppendChat("Система", $"Создано Steam-лобби Spacewar (480). Код: {LobbyCode}");
            _steam.CollectMembers(LobbyMembers);
            NotifyLobbyChanged();
        }
        private void HandleSteamLobbyEntered(ulong lobbyId, string name, int seed, int islandSize, bool isHost)
        {
            InLobby = true;
            Role = isHost ? CoopRole.Host : CoopRole.Client;
            LobbyName = string.IsNullOrEmpty(name) ? "Steam-лобби" : name;
            LobbySeed = seed;
            LobbyIslandSize = islandSize;
            LobbyCode = lobbyId.ToString();
            LocalReady = isHost;
            StatusText = isHost ? $"Steam-хост ({LobbyCode})" : $"В лобби {LobbyName}";
            _steam.CollectMembers(LobbyMembers);
            NotifyLobbyChanged();
        }
        private void HandleSteamMembersChanged()
        {
            if (_steam == null || !_steam.IsInSteamLobby) return;
            Role = _steam.IsSteamLobbyHost ? CoopRole.Host : CoopRole.Client;
            _steam.CollectMembers(LobbyMembers);
            CleanupMissingAvatars();
            StatusText = IsLobbyHost ? $"Steam-хост ({LobbyMembers.Count}/{LobbyMaxPlayers})" : $"В лобби ({LobbyMembers.Count}/{LobbyMaxPlayers})";
            NotifyLobbyChanged();
        }
        private void CleanupMissingAvatars()
        {
            if (LobbyMembers.Count == 0) return;
            var live = new HashSet<string>();
            for (int i = 0; i < LobbyMembers.Count; i++) live.Add(LobbyMembers[i].PeerId);
            var toRemove = new List<string>();
            foreach (var kv in _avatars)
            {
                if (!live.Contains(kv.Key)) toRemove.Add(kv.Key);
            }
            for (int i = 0; i < toRemove.Count; i++)
            {
                var av = _avatars[toRemove[i]];
                if (av != null) Destroy(av.gameObject);
                _avatars.Remove(toRemove[i]);
            }
        }
        private void HandleSteamLobbyList(List<LobbyListingInfo> list)
        {
            LobbyListings.Clear();
            if (list != null) LobbyListings.AddRange(list);
            NotifyLobbyChanged();
        }
        private void HandleSteamChatMsg(string sender, string text)
        {
            AppendChat(sender, text);
            NotifyLobbyChanged();
        }
        private void HandleSteamP2P(string jsonLine)
        {
            try
            {
                var pkt = JsonUtility.FromJson<CoopPacket>(jsonLine);
                if (pkt != null) _inbox.Enqueue(pkt);
            }
            catch { }
        }
        private void HandleGameStartSignal(int seed, int islandSize, float startHour)
        {
            LobbySeed = seed;
            LobbyIslandSize = islandSize;
            EnsureSceneRefs();
            if (_faunaSpawner != null && Role == CoopRole.Client) _faunaSpawner.ClearAllForClientSync();
            if (_rig != null)
            {
                _rig.StartCoroutine(_rig.StartNewWorldAsync(seed, startHour, true, islandSize, () =>
                {
                    BroadcastAppearance(true);
                    if (Role == CoopRole.Client) SendPacket(new CoopPacket { Type = "sync_req", PeerId = LocalPeerId, Name = LocalPlayerName });
                }));
            }
        }
        private void AppendChat(string sender, string text)
        {
            LobbyChatLog.Add($"{sender}: {text}");
            if (LobbyChatLog.Count > 24) LobbyChatLog.RemoveAt(0);
        }
        private void RebuildLocalTcpMembers()
        {
            LobbyMembers.Clear();
            LobbyMembers.Add(new LobbyMemberInfo
            {
                PeerId = LocalPeerId,
                Name = LocalPlayerName,
                IsHost = Role == CoopRole.Host,
                IsReady = Role == CoopRole.Host || LocalReady,
                TransportTag = "LAN"
            });
            foreach (var kv in _tcpNameMap)
            {
                if (kv.Key == LocalPeerId) continue;
                bool rdy = _tcpReadyMap.TryGetValue(kv.Key, out bool rv) && rv;
                LobbyMembers.Add(new LobbyMemberInfo
                {
                    PeerId = kv.Key,
                    Name = kv.Value,
                    IsHost = false,
                    IsReady = rdy,
                    TransportTag = "LAN"
                });
            }
        }
        private static string GetLocalIp()
        {
            try
            {
                var host = Dns.GetHostEntry(Dns.GetHostName());
                for (int i = 0; i < host.AddressList.Length; i++)
                {
                    if (host.AddressList[i].AddressFamily == AddressFamily.InterNetwork) return host.AddressList[i].ToString();
                }
            }
            catch { }
            return "127.0.0.1";
        }
        public bool StartHost(int port = 7777)
        {
            Disconnect();
            try
            {
                _tcpPort = port;
                _listener = new TcpListener(IPAddress.Any, port);
                _listener.Start();
                _running = true;
                Role = CoopRole.Host;
                StatusText = $"Хост :{port} (1/{MaxPlayers})";
                _acceptThread = new Thread(AcceptLoop) { IsBackground = true };
                _acceptThread.Start();
                return true;
            }
            catch (Exception ex)
            {
                StatusText = "Ошибка хоста: " + ex.Message;
                Role = CoopRole.Offline;
                return false;
            }
        }
        public bool JoinServer(string ip, int port = 7777)
        {
            Disconnect();
            try
            {
                _tcpPort = port;
                _clientSocket = new TcpClient();
                _clientSocket.Connect(string.IsNullOrWhiteSpace(ip) ? "127.0.0.1" : ip.Trim(), port);
                _running = true;
                Role = CoopRole.Client;
                StatusText = $"Подключено к {ip}:{port}";
                SendPacket(new CoopPacket { Type = "hello", PeerId = LocalPeerId, Name = LocalPlayerName });
                _recvThread = new Thread(() => ReadLoop(_clientSocket, false)) { IsBackground = true };
                _recvThread.Start();
                return true;
            }
            catch (Exception ex)
            {
                StatusText = "Ошибка подключения: " + ex.Message;
                Role = CoopRole.Offline;
                return false;
            }
        }
        public void Disconnect()
        {
            _running = false;
            try { _listener?.Stop(); } catch { }
            _listener = null;
            try { _clientSocket?.Close(); } catch { }
            _clientSocket = null;
            lock (_clientsLock)
            {
                for (int i = 0; i < _hostClients.Count; i++)
                {
                    try { _hostClients[i].Close(); } catch { }
                }
                _hostClients.Clear();
            }
            foreach (var kv in _avatars)
            {
                if (kv.Value != null) Destroy(kv.Value.gameObject);
            }
            _avatars.Clear();
            while (_inbox.TryDequeue(out _)) { }
            Role = CoopRole.Offline;
            StatusText = "Офлайн";
        }
        private void AcceptLoop()
        {
            while (_running && _listener != null)
            {
                try
                {
                    var cli = _listener.AcceptTcpClient();
                    lock (_clientsLock)
                    {
                        if (_hostClients.Count >= LobbyMaxPlayers - 1)
                        {
                            cli.Close();
                            continue;
                        }
                        _hostClients.Add(cli);
                    }
                    var worldPkt = new CoopPacket
                    {
                        Type = "welcome",
                        PeerId = LocalPeerId,
                        Name = LocalPlayerName,
                        Text = LobbyName,
                        Seed = LobbySeed,
                        IslandSize = LobbyIslandSize
                    };
                    WriteLine(cli, JsonUtility.ToJson(worldPkt));
                    var t = new Thread(() => ReadLoop(cli, true)) { IsBackground = true };
                    t.Start();
                }
                catch
                {
                    if (!_running) break;
                }
            }
        }
        private void ReadLoop(TcpClient cli, bool isHostReader)
        {
            try
            {
                using var reader = new StreamReader(cli.GetStream(), Encoding.UTF8);
                while (_running && cli.Connected)
                {
                    string line = reader.ReadLine();
                    if (line == null) break;
                    var pkt = JsonUtility.FromJson<CoopPacket>(line);
                    if (pkt != null)
                    {
                        _inbox.Enqueue(pkt);
                        if (isHostReader) BroadcastRaw(line, cli);
                    }
                }
            }
            catch { }
            finally
            {
                if (isHostReader) lock (_clientsLock) _hostClients.Remove(cli);
                try { cli.Close(); } catch { }
            }
        }
        public void SendPacket(CoopPacket pkt, bool reliable = true)
        {
            if (Role == CoopRole.Offline || pkt == null) return;
            if (string.IsNullOrEmpty(pkt.PeerId)) pkt.PeerId = LocalPeerId;
            string line = JsonUtility.ToJson(pkt);
            if (_steam != null && _steam.IsInSteamLobby)
            {
                _steam.SendP2PToAll(line, reliable);
                return;
            }
            if (Role == CoopRole.Host) BroadcastRaw(line, null);
            else if (_clientSocket != null && _clientSocket.Connected) WriteLine(_clientSocket, line);
        }
        private void SendPacketToPeer(string targetPeerId, CoopPacket pkt, bool reliable = true)
        {
            if (Role == CoopRole.Offline || pkt == null) return;
            if (string.IsNullOrEmpty(pkt.PeerId)) pkt.PeerId = LocalPeerId;
            string line = JsonUtility.ToJson(pkt);
            if (_steam != null && _steam.IsInSteamLobby && ulong.TryParse(targetPeerId, out ulong steamId))
            {
                _steam.SendP2PToUser(steamId, line, reliable);
                return;
            }
            SendPacket(pkt, reliable);
        }
        private void BroadcastRaw(string line, TcpClient exclude)
        {
            lock (_clientsLock)
            {
                for (int i = _hostClients.Count - 1; i >= 0; i--)
                {
                    var c = _hostClients[i];
                    if (c == exclude) continue;
                    if (!c.Connected || !WriteLine(c, line))
                    {
                        try { c.Close(); } catch { }
                        _hostClients.RemoveAt(i);
                    }
                }
            }
        }
        private static bool WriteLine(TcpClient cli, string line)
        {
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(line + "\n");
                var stream = cli.GetStream();
                stream.Write(bytes, 0, bytes.Length);
                return true;
            }
            catch
            {
                return false;
            }
        }
        private void RecordWorldOp(CoopPacket pkt)
        {
            if (Role != CoopRole.Host || pkt == null) return;
            _worldOpLog.Add(pkt);
            if (_worldOpLog.Count > MaxWorldLog) _worldOpLog.RemoveAt(0);
        }
        public string BuildAppearancePayload()
        {
            var app = CharacterAppearanceManager.EnsureExists();
            EnsureSceneRefs();
            var ic = CultureInfo.InvariantCulture;
            int eq0 = _inventory != null ? (int)_inventory.GetEquip(0).Item : 0;
            int eq1 = _inventory != null ? (int)_inventory.GetEquip(1).Item : 0;
            int eq2 = _inventory != null ? (int)_inventory.GetEquip(2).Item : 0;
            int eq3 = _inventory != null ? (int)_inventory.GetEquip(3).Item : 0;
            int eq4 = _inventory != null ? (int)_inventory.GetEquip(4).Item : 0;
            return $"{app.SkinToneIndex},{app.HairStyleIndex},{app.BeardStyleIndex},{app.HairColorIndex},{app.EyeColorIndex},{app.LoinclothColorIndex},{app.HeightScale.ToString("F2", ic)},{app.BuildScale.ToString("F2", ic)},{eq0},{eq1},{eq2},{eq3},{eq4}";
        }
        private void HandleLocalAppearanceChanged()
        {
            BroadcastAppearance(false);
        }
        private void HandleLocalInventoryChanged()
        {
            if (!IsOnlineActive) return;
            BroadcastAppearance(false);
        }
        public void BroadcastAppearance(bool force)
        {
            if (!IsOnlineActive) return;
            string payload = BuildAppearancePayload();
            if (!force && payload == _lastAppearancePayload) return;
            _lastAppearancePayload = payload;
            SendPacket(new CoopPacket { Type = "appearance", Name = LocalPlayerName, Text = payload }, true);
        }
        public void BroadcastVoxelOp(Vector3 pos, float radius, float strength, VoxelOpMode mode, VoxelMaterialType mat)
        {
            var pkt = new CoopPacket { Type = "voxel", X = pos.x, Y = pos.y, Z = pos.z, FloatA = radius, FloatB = strength, IntA = (int)mode, IntB = (int)mat };
            RecordWorldOp(pkt);
            SendPacket(pkt, true);
        }
        public void BroadcastVoxelFlatBox(Vector3 center, Vector3 halfExtents, float yaw, float strength)
        {
            var ic = CultureInfo.InvariantCulture;
            string boxText = $"{halfExtents.x.ToString("F2", ic)},{halfExtents.y.ToString("F2", ic)},{halfExtents.z.ToString("F2", ic)},{yaw.ToString("F1", ic)}";
            var pkt = new CoopPacket { Type = "voxel", Text = boxText, X = center.x, Y = center.y, Z = center.z, FloatB = strength, IntA = (int)VoxelOpMode.DigFlatBox, IntB = (int)VoxelMaterialType.Air };
            RecordWorldOp(pkt);
            SendPacket(pkt, true);
        }
        public void BroadcastPlacePiece(ItemType item, Vector3 pos, float yawDeg)
        {
            var pkt = new CoopPacket { Type = "place", X = pos.x, Y = pos.y, Z = pos.z, Yaw = yawDeg, IntA = (int)item, IntB = 0 };
            RecordWorldOp(pkt);
            SendPacket(pkt, true);
        }
        public void BroadcastPlaceStandingTorch(Vector3 pos, float yawDeg)
        {
            var pkt = new CoopPacket { Type = "place", X = pos.x, Y = pos.y, Z = pos.z, Yaw = yawDeg, IntA = (int)ItemType.ResinTorch, IntB = 1 };
            RecordWorldOp(pkt);
            SendPacket(pkt, true);
        }
        public void BroadcastDismantle(Vector3 pos)
        {
            var pkt = new CoopPacket { Type = "dismantle", X = pos.x, Y = pos.y, Z = pos.z };
            RecordWorldOp(pkt);
            SendPacket(pkt, true);
        }
        public void BroadcastPieceMod(Vector3 pos, int modKind)
        {
            var pkt = new CoopPacket { Type = "piece_mod", X = pos.x, Y = pos.y, Z = pos.z, IntA = modKind };
            RecordWorldOp(pkt);
            SendPacket(pkt, true);
        }
        public void BroadcastDoorToggle(Vector3 pos, bool openState)
        {
            var pkt = new CoopPacket { Type = "door_toggle", X = pos.x, Y = pos.y, Z = pos.z, IntA = openState ? 1 : 0 };
            RecordWorldOp(pkt);
            SendPacket(pkt, true);
        }
        public void BroadcastFrameBeam(Vector3 a, Vector3 b, ItemType item)
        {
            var ic = CultureInfo.InvariantCulture;
            string endTxt = $"{b.x.ToString("F2", ic)},{b.y.ToString("F2", ic)},{b.z.ToString("F2", ic)}";
            var pkt = new CoopPacket { Type = "frame_beam", Text = endTxt, X = a.x, Y = a.y, Z = a.z, IntA = (int)item };
            RecordWorldOp(pkt);
            SendPacket(pkt, true);
        }
        public void BroadcastFrameRemove(Vector3 pos)
        {
            var pkt = new CoopPacket { Type = "frame_remove", X = pos.x, Y = pos.y, Z = pos.z };
            RecordWorldOp(pkt);
            SendPacket(pkt, true);
        }
        public void BroadcastFrameFace(Vector3 centroid, int modKind)
        {
            var pkt = new CoopPacket { Type = "frame_face", X = centroid.x, Y = centroid.y, Z = centroid.z, IntA = modKind };
            RecordWorldOp(pkt);
            SendPacket(pkt, true);
        }
        public void BroadcastTreeHit(Vector3 treePos, float dmg, Vector3 hitPt, Vector3 hitDir)
        {
            var ic = CultureInfo.InvariantCulture;
            string t = $"{hitPt.x.ToString("F2", ic)},{hitPt.y.ToString("F2", ic)},{hitPt.z.ToString("F2", ic)},{hitDir.x.ToString("F2", ic)},{hitDir.y.ToString("F2", ic)},{hitDir.z.ToString("F2", ic)}";
            var pkt = new CoopPacket { Type = "tree_hit", Text = t, X = treePos.x, Y = treePos.y, Z = treePos.z, FloatA = dmg };
            RecordWorldOp(pkt);
            SendPacket(pkt, true);
        }
        public void BroadcastNodeHit(Vector3 nodePos, ItemType tool, Vector3 hitPt, Vector3 hitDir)
        {
            var ic = CultureInfo.InvariantCulture;
            string t = $"{hitPt.x.ToString("F2", ic)},{hitPt.y.ToString("F2", ic)},{hitPt.z.ToString("F2", ic)},{hitDir.x.ToString("F2", ic)},{hitDir.y.ToString("F2", ic)},{hitDir.z.ToString("F2", ic)}";
            var pkt = new CoopPacket { Type = "node_hit", Text = t, X = nodePos.x, Y = nodePos.y, Z = nodePos.z, IntA = (int)tool };
            RecordWorldOp(pkt);
            SendPacket(pkt, true);
        }
        public void BroadcastDropSpawn(string netId, ItemType item, int count, Vector3 pos, Vector3 impulse)
        {
            var pkt = new CoopPacket { Type = "drop_spawn", Text = netId, X = pos.x, Y = pos.y, Z = pos.z, IntA = (int)item, IntB = count, FloatA = impulse.x, FloatB = impulse.z };
            RecordWorldOp(pkt);
            SendPacket(pkt, true);
        }
        public void BroadcastDropCollect(string netId, Vector3 pos, ItemType item)
        {
            var pkt = new CoopPacket { Type = "drop_collect", Text = netId ?? string.Empty, X = pos.x, Y = pos.y, Z = pos.z, IntA = (int)item };
            if (!string.IsNullOrEmpty(netId)) _worldOpLog.RemoveAll(o => o.Type == "drop_spawn" && o.Text == netId);
            else RecordWorldOp(pkt);
            SendPacket(pkt, true);
        }
        public void BroadcastDropUpdate(string netId, Vector3 pos, ItemType item, int newCount)
        {
            SendPacket(new CoopPacket { Type = "drop_update", Text = netId ?? string.Empty, X = pos.x, Y = pos.y, Z = pos.z, IntA = (int)item, IntB = newCount }, true);
        }
        public void BroadcastStationState(Vector3 pos, string statePayload)
        {
            var pkt = new CoopPacket { Type = "station_state", X = pos.x, Y = pos.y, Z = pos.z, Text = statePayload };
            RecordWorldOp(pkt);
            SendPacket(pkt, true);
        }
        public void BroadcastMoldState(Vector3 pos, int state, int filled, float dryTimer)
        {
            var pkt = new CoopPacket { Type = "mold_state", X = pos.x, Y = pos.y, Z = pos.z, IntA = state, IntB = filled, FloatA = dryTimer };
            RecordWorldOp(pkt);
            SendPacket(pkt, true);
        }
        public void BroadcastWorldTime(float hour)
        {
            SendPacket(new CoopPacket { Type = "world_time", FloatA = hour }, true);
        }
        public void BroadcastPlayerDied(Vector3 pos, float yaw, Vector3 hitDir, string appearancePayload)
        {
            var ic = CultureInfo.InvariantCulture;
            string meta = $"{hitDir.x.ToString("F2", ic)},{hitDir.y.ToString("F2", ic)},{hitDir.z.ToString("F2", ic)}|{appearancePayload}";
            SendPacket(new CoopPacket { Type = "player_died", Name = LocalPlayerName, X = pos.x, Y = pos.y, Z = pos.z, Yaw = yaw, Text = meta }, true);
        }
        public void BroadcastAnimalHit(int netId, float dmg, Vector3 dir)
        {
            SendPacket(new CoopPacket { Type = "animal_hit", IntA = netId, FloatA = dmg, X = dir.x, Y = dir.y, Z = dir.z }, true);
        }
        public void BroadcastSwing(HandActionType action)
        {
            SendPacket(new CoopPacket { Type = "swing", IntA = (int)action }, false);
        }
        public void BroadcastPlayerHit(string targetPeerId, float dmg, Vector3 attackerPos, ItemType weapon)
        {
            OnLocalPvpBroadcast?.Invoke(targetPeerId, dmg);
            SendPacket(new CoopPacket
            {
                Type = "pvp_hit",
                Text = targetPeerId,
                Name = LocalPlayerName,
                X = attackerPos.x,
                Y = attackerPos.y,
                Z = attackerPos.z,
                FloatA = dmg,
                IntA = (int)weapon
            }, true);
        }
        public void InjectPacketForTest(CoopPacket pkt)
        {
            if (pkt != null) HandlePacket(pkt);
        }
        private void Update()
        {
            if (_steam != null) _steam.Tick();
            if (Role == CoopRole.Offline && !InLobby) return;
            while (_inbox.TryDequeue(out var pkt))
            {
                HandlePacket(pkt);
            }
            EnsureSceneRefs();
            if (_rig != null && _rig.HasStartedSession)
            {
                float dt = Time.deltaTime;
                _poseSendTimer -= dt;
                if (_poseSendTimer <= 0f)
                {
                    _poseSendTimer = 0.05f;
                    if (_dpc != null)
                    {
                        Vector3 p = _dpc.transform.position;
                        int itemInt = (int)_rig.ActiveItem;
                        float hp = _inventory != null ? _inventory.Health : 100f;
                        int flags = (_dpc.IsGrounded ? 1 : 0) | (_dpc.IsCrouching ? 2 : 0) | (_dpc.IsSprinting ? 4 : 0) | ((_inventory != null && _inventory.IsDead) ? 8 : 0);
                        SendPacket(new CoopPacket { Type = "pose", Name = LocalPlayerName, X = p.x, Y = p.y, Z = p.z, Yaw = _dpc.transform.eulerAngles.y, Seed = flags, IntA = itemInt, IntB = ++_poseSeq, FloatA = hp, FloatB = _dpc.Pitch }, false);
                    }
                }
                if (Role == CoopRole.Host)
                {
                    _timeSendTimer -= dt;
                    if (_timeSendTimer <= 0f && _atmosphere != null)
                    {
                        _timeSendTimer = 4.0f;
                        SendPacket(new CoopPacket { Type = "world_time", FloatA = _atmosphere.TimeOfDay }, false);
                    }
                    _animalSendTimer -= dt;
                    if (_animalSendTimer <= 0f && _faunaSpawner != null)
                    {
                        _animalSendTimer = 0.18f;
                        SendAnimalSnapshot();
                    }
                }
            }
        }
        private void SendAnimalSnapshot()
        {
            var list = _faunaSpawner.ActiveAgents;
            if (list.Count == 0) return;
            var ic = CultureInfo.InvariantCulture;
            var sb = new StringBuilder(512);
            int cap = Mathf.Min(list.Count, 24);
            for (int i = 0; i < cap; i++)
            {
                var a = list[i];
                if (a == null || a.NetId <= 0) continue;
                Vector3 p = a.transform.position;
                if (sb.Length > 0) sb.Append(';');
                sb.Append(a.NetId).Append(',').Append((int)a.Kind).Append(',')
                    .Append(p.x.ToString("F1", ic)).Append(',')
                    .Append(p.y.ToString("F1", ic)).Append(',')
                    .Append(p.z.ToString("F1", ic)).Append(',')
                    .Append(a.transform.eulerAngles.y.ToString("F0", ic)).Append(',')
                    .Append(a.Health.ToString("F0", ic)).Append(',')
                    .Append((int)a.CurrentState);
            }
            if (sb.Length > 0) SendPacket(new CoopPacket { Type = "animal_sync", Text = sb.ToString() }, false);
        }
        private void HandlePacket(CoopPacket pkt)
        {
            if (pkt == null || pkt.PeerId == LocalPeerId) return;
            EnsureSceneRefs();
            switch (pkt.Type)
            {
                case "welcome":
                {
                    if (!string.IsNullOrEmpty(pkt.Text)) LobbyName = pkt.Text;
                    LobbySeed = pkt.Seed;
                    LobbyIslandSize = pkt.IslandSize;
                    _tcpNameMap[pkt.PeerId] = pkt.Name;
                    _tcpReadyMap[pkt.PeerId] = true;
                    RebuildLocalTcpMembers();
                    NotifyLobbyChanged();
                    break;
                }
                case "hello":
                {
                    _tcpNameMap[pkt.PeerId] = pkt.Name;
                    _tcpReadyMap[pkt.PeerId] = false;
                    RebuildLocalTcpMembers();
                    SendPacket(new CoopPacket { Type = "lobby_sync", PeerId = LocalPeerId, Name = LocalPlayerName, Text = LobbyName, Seed = LobbySeed, IslandSize = LobbyIslandSize });
                    NotifyLobbyChanged();
                    break;
                }
                case "lobby_sync":
                {
                    if (!string.IsNullOrEmpty(pkt.Text)) LobbyName = pkt.Text;
                    LobbySeed = pkt.Seed;
                    LobbyIslandSize = pkt.IslandSize;
                    _tcpNameMap[pkt.PeerId] = pkt.Name;
                    RebuildLocalTcpMembers();
                    NotifyLobbyChanged();
                    break;
                }
                case "lobby_ready":
                {
                    _tcpNameMap[pkt.PeerId] = pkt.Name;
                    _tcpReadyMap[pkt.PeerId] = pkt.IntA == 1;
                    RebuildLocalTcpMembers();
                    NotifyLobbyChanged();
                    break;
                }
                case "lobby_chat":
                {
                    AppendChat(string.IsNullOrEmpty(pkt.Name) ? "Игрок" : pkt.Name, pkt.Text);
                    NotifyLobbyChanged();
                    break;
                }
                case "start_game":
                {
                    HandleGameStartSignal(pkt.Seed, pkt.IslandSize, pkt.FloatA > 0f ? pkt.FloatA : 11f);
                    break;
                }
                case "sync_req":
                {
                    BroadcastAppearance(true);
                    if (Role == CoopRole.Host)
                    {
                        if (_atmosphere != null) SendPacketToPeer(pkt.PeerId, new CoopPacket { Type = "world_time", FloatA = _atmosphere.TimeOfDay }, true);
                        for (int i = 0; i < _worldOpLog.Count; i++) SendPacketToPeer(pkt.PeerId, _worldOpLog[i], true);
                    }
                    break;
                }
                case "world_time":
                {
                    if (_atmosphere != null)
                    {
                        float cur = _atmosphere.TimeOfDay;
                        if (Mathf.Abs(Mathf.DeltaAngle(cur * 15f, pkt.FloatA * 15f)) > 2f) _atmosphere.SetTimeConfig(pkt.FloatA, true);
                    }
                    break;
                }
                case "pose":
                {
                    var av = EnsureAvatar(pkt.PeerId, pkt.Name);
                    int flags = pkt.Seed;
                    bool grounded = (flags & 1) != 0 || flags == 0;
                    bool crouching = (flags & 2) != 0;
                    bool sprinting = (flags & 4) != 0;
                    bool isDead = (flags & 8) != 0;
                    av.ApplyNetState(new Vector3(pkt.X, pkt.Y, pkt.Z), pkt.Yaw, pkt.FloatB, pkt.Name, (ItemType)pkt.IntA, pkt.FloatA > 0f ? pkt.FloatA : -1f, pkt.IntB, grounded, crouching, sprinting, isDead);
                    break;
                }
                case "player_died":
                {
                    var av = EnsureAvatar(pkt.PeerId, pkt.Name);
                    av.SetDeadHidden(true);
                    Vector3 hitDir = Vector3.back;
                    string appPayload = string.Empty;
                    if (!string.IsNullOrEmpty(pkt.Text))
                    {
                        int sep = pkt.Text.IndexOf('|');
                        string dirPart = sep >= 0 ? pkt.Text.Substring(0, sep) : pkt.Text;
                        appPayload = sep >= 0 && sep + 1 < pkt.Text.Length ? pkt.Text.Substring(sep + 1) : string.Empty;
                        string[] d = dirPart.Split(',');
                        if (d.Length >= 3)
                        {
                            var ic = CultureInfo.InvariantCulture;
                            float.TryParse(d[0], NumberStyles.Float, ic, out float hx);
                            float.TryParse(d[1], NumberStyles.Float, ic, out float hy);
                            float.TryParse(d[2], NumberStyles.Float, ic, out float hz);
                            hitDir = new Vector3(hx, hy, hz);
                        }
                    }
                    if (_survivorPrefab != null)
                    {
                        PlayerRagdollCorpse.Spawn(_survivorPrefab, new Vector3(pkt.X, pkt.Y, pkt.Z), pkt.Yaw, appPayload, hitDir * 3.2f, 18f);
                    }
                    break;
                }
                case "appearance":
                {
                    var av = EnsureAvatar(pkt.PeerId, pkt.Name);
                    av.ApplyAppearancePayload(pkt.Text);
                    break;
                }
                case "swing":
                {
                    if (_avatars.TryGetValue(pkt.PeerId, out var av) && av != null) av.PlaySwing((HandActionType)pkt.IntA);
                    break;
                }
                case "pvp_hit":
                {
                    if (pkt.Text == LocalPeerId && _inventory != null)
                    {
                        _inventory.TakeDamage(pkt.FloatA, $"Удар от {pkt.Name} (-{Mathf.RoundToInt(pkt.FloatA)} HP)", DamageSource.Enemy, new Vector3(pkt.X, pkt.Y, pkt.Z));
                    }
                    else if (!string.IsNullOrEmpty(pkt.Text) && _avatars.TryGetValue(pkt.Text, out var av) && av != null)
                    {
                        av.PlayHitReaction();
                    }
                    break;
                }
                case "animal_sync":
                {
                    if (Role == CoopRole.Client && _faunaSpawner != null) _faunaSpawner.ApplyNetAnimalBatch(pkt.Text);
                    break;
                }
                case "animal_hit":
                {
                    if (Role == CoopRole.Host && _faunaSpawner != null)
                    {
                        var agent = _faunaSpawner.FindByNetId(pkt.IntA);
                        if (agent != null) agent.TakeHit(pkt.FloatA, new Vector3(pkt.X, pkt.Y, pkt.Z));
                    }
                    break;
                }
                default:
                {
                    ApplyingRemote = true;
                    try
                    {
                        ApplyWorldSyncPacket(pkt);
                    }
                    finally
                    {
                        ApplyingRemote = false;
                    }
                    break;
                }
            }
        }
        private void ApplyWorldSyncPacket(CoopPacket pkt)
        {
            var ic = CultureInfo.InvariantCulture;
            switch (pkt.Type)
            {
                case "voxel":
                {
                    if (_voxelWorld == null) break;
                    var mode = (VoxelOpMode)pkt.IntA;
                    if (mode == VoxelOpMode.DigFlatBox && !string.IsNullOrEmpty(pkt.Text))
                    {
                        string[] f = pkt.Text.Split(',');
                        if (f.Length >= 4)
                        {
                            Vector3 half = new Vector3(
                                float.Parse(f[0], ic),
                                float.Parse(f[1], ic),
                                float.Parse(f[2], ic));
                            float yaw = float.Parse(f[3], ic);
                            _voxelWorld.ApplyOp(new VoxelOp(new Vector3(pkt.X, pkt.Y, pkt.Z), half, yaw, pkt.FloatB, mode, (VoxelMaterialType)pkt.IntB));
                        }
                    }
                    else
                    {
                        _voxelWorld.ApplyOp(new VoxelOp(new Vector3(pkt.X, pkt.Y, pkt.Z), pkt.FloatA, pkt.FloatB, mode, (VoxelMaterialType)pkt.IntB));
                    }
                    RecordWorldOp(pkt);
                    break;
                }
                case "place":
                {
                    if (_buildingSystem == null) break;
                    if (pkt.IntB == 1) _buildingSystem.SpawnStandingTorch(new Vector3(pkt.X, pkt.Y, pkt.Z), Quaternion.Euler(0f, pkt.Yaw, 0f));
                    else _buildingSystem.SpawnPlacedObject((ItemType)pkt.IntA, new Vector3(pkt.X, pkt.Y, pkt.Z), Quaternion.Euler(0f, pkt.Yaw, 0f));
                    RecordWorldOp(pkt);
                    break;
                }
                case "dismantle":
                {
                    Vector3 p = new Vector3(pkt.X, pkt.Y, pkt.Z);
                    var cols = Physics.OverlapSphere(p, 0.85f);
                    for (int i = 0; i < cols.Length; i++)
                    {
                        var st = cols[i].GetComponentInParent<CampStationPiece>();
                        if (st != null) { Destroy(st.gameObject); break; }
                        var dr = cols[i].GetComponentInParent<InteractiveDoorPiece>();
                        if (dr != null) { Destroy(dr.gameObject); break; }
                        var ml = cols[i].GetComponentInParent<ClayMoldStation>();
                        if (ml != null) { Destroy(ml.gameObject); break; }
                        var fr = cols[i].GetComponentInParent<StickFramePiece>();
                        if (fr != null) { Destroy(fr.gameObject); ClayBuildPiece.RecalculateNearby(p, 2.4f); break; }
                        var bp = cols[i].GetComponentInParent<ClayBuildPiece>();
                        if (bp != null) { Destroy(bp.gameObject); ClayBuildPiece.RecalculateNearby(p, 2.4f); break; }
                    }
                    RecordWorldOp(pkt);
                    break;
                }
                case "piece_mod":
                {
                    if (_buildingSystem == null) break;
                    Vector3 p = new Vector3(pkt.X, pkt.Y, pkt.Z);
                    var cols = Physics.OverlapSphere(p, 0.85f);
                    for (int i = 0; i < cols.Length; i++)
                    {
                        var fr = cols[i].GetComponentInParent<StickFramePiece>();
                        if (fr != null)
                        {
                            if (pkt.IntA == 1) fr.AddClay(1);
                            else if (pkt.IntA == 2) fr.ApplyPlaster(_buildingSystem.PlasteredMaterial);
                            else if (pkt.IntA == 3) fr.ApplyLimePlaster(_buildingSystem.LimePlasterMaterial);
                            else if (pkt.IntA == 4) fr.ApplyFire(_buildingSystem.FiredMaterial);
                            break;
                        }
                        var bp = cols[i].GetComponentInParent<ClayBuildPiece>();
                        if (bp != null)
                        {
                            if (pkt.IntA == 2) bp.ApplyPlaster(_buildingSystem.PlasteredMaterial);
                            else if (pkt.IntA == 3) bp.ApplyLimePlaster(_buildingSystem.LimePlasterMaterial);
                            else if (pkt.IntA == 4) bp.ApplyFire(_buildingSystem.FiredMaterial);
                            break;
                        }
                    }
                    RecordWorldOp(pkt);
                    break;
                }
                case "door_toggle":
                {
                    Vector3 p = new Vector3(pkt.X, pkt.Y, pkt.Z);
                    var cols = Physics.OverlapSphere(p, 0.85f);
                    for (int i = 0; i < cols.Length; i++)
                    {
                        var dr = cols[i].GetComponentInParent<InteractiveDoorPiece>();
                        if (dr != null) { dr.SetOpenSmooth(pkt.IntA == 1); break; }
                    }
                    RecordWorldOp(pkt);
                    break;
                }
                case "station_state":
                {
                    Vector3 p = new Vector3(pkt.X, pkt.Y, pkt.Z);
                    var cols = Physics.OverlapSphere(p, 0.95f);
                    for (int i = 0; i < cols.Length; i++)
                    {
                        var st = cols[i].GetComponentInParent<CampStationPiece>();
                        if (st != null) { st.ApplyNetState(pkt.Text); break; }
                    }
                    RecordWorldOp(pkt);
                    break;
                }
                case "mold_state":
                {
                    Vector3 p = new Vector3(pkt.X, pkt.Y, pkt.Z);
                    var cols = Physics.OverlapSphere(p, 0.95f);
                    for (int i = 0; i < cols.Length; i++)
                    {
                        var ml = cols[i].GetComponentInParent<ClayMoldStation>();
                        if (ml != null) { ml.RestoreState((MoldState)pkt.IntA, pkt.IntB, pkt.FloatA); break; }
                    }
                    RecordWorldOp(pkt);
                    break;
                }
                case "frame_beam":
                {
                    if (FreeformFrameSystem.Instance == null || string.IsNullOrEmpty(pkt.Text)) break;
                    string[] f = pkt.Text.Split(',');
                    if (f.Length >= 3)
                    {
                        Vector3 a = new Vector3(pkt.X, pkt.Y, pkt.Z);
                        Vector3 b = new Vector3(float.Parse(f[0], ic), float.Parse(f[1], ic), float.Parse(f[2], ic));
                        FreeformFrameSystem.Instance.PlaceBeamBetweenPoints(a, b, (ItemType)pkt.IntA);
                    }
                    RecordWorldOp(pkt);
                    break;
                }
                case "frame_remove":
                {
                    if (FreeformFrameSystem.Instance == null) break;
                    Vector3 p = new Vector3(pkt.X, pkt.Y, pkt.Z);
                    var cols = Physics.OverlapSphere(p, 0.65f);
                    for (int i = 0; i < cols.Length; i++)
                    {
                        var bm = cols[i].GetComponentInParent<FrameBeam>();
                        if (bm != null) { FreeformFrameSystem.Instance.RemoveBeam(bm); break; }
                    }
                    RecordWorldOp(pkt);
                    break;
                }
                case "frame_face":
                {
                    if (FreeformFrameSystem.Instance == null || _buildingSystem == null) break;
                    Vector3 p = new Vector3(pkt.X, pkt.Y, pkt.Z);
                    var cols = Physics.OverlapSphere(p, 0.75f);
                    for (int i = 0; i < cols.Length; i++)
                    {
                        var face = cols[i].GetComponentInParent<FrameFacePanel>();
                        if (face != null)
                        {
                            if (pkt.IntA == 1) face.AddClay(1, _buildingSystem.RawClayMaterial);
                            else if (pkt.IntA == 2) face.ApplyThatch(FreeformFrameSystem.Instance.ThatchMaterial);
                            else if (pkt.IntA == 3) face.ApplyPlaster(_buildingSystem.PlasteredMaterial);
                            else if (pkt.IntA == 4) face.ApplyLimePlaster(_buildingSystem.LimePlasterMaterial);
                            else if (pkt.IntA == 5) face.ApplyFire(_buildingSystem.FiredMaterial);
                            else if (pkt.IntA == 6) face.StripFill(out _, out _);
                            break;
                        }
                    }
                    RecordWorldOp(pkt);
                    break;
                }
                case "tree_hit":
                {
                    Vector3 p = new Vector3(pkt.X, pkt.Y, pkt.Z);
                    var trees = FindObjectsByType<HarvestableTree>();
                    HarvestableTree best = null;
                    float bestSq = 2.56f;
                    for (int i = 0; i < trees.Length; i++)
                    {
                        float d = (trees[i].transform.position - p).sqrMagnitude;
                        if (d < bestSq) { bestSq = d; best = trees[i]; }
                    }
                    if (best != null && !string.IsNullOrEmpty(pkt.Text))
                    {
                        string[] f = pkt.Text.Split(',');
                        if (f.Length >= 6)
                        {
                            Vector3 hp = new Vector3(float.Parse(f[0], ic), float.Parse(f[1], ic), float.Parse(f[2], ic));
                            Vector3 hd = new Vector3(float.Parse(f[3], ic), float.Parse(f[4], ic), float.Parse(f[5], ic));
                            best.TakeChopDamage(pkt.FloatA, hp, hd);
                        }
                    }
                    RecordWorldOp(pkt);
                    break;
                }
                case "node_hit":
                {
                    Vector3 p = new Vector3(pkt.X, pkt.Y, pkt.Z);
                    var nodes = FindObjectsByType<HarvestableResourceNode>();
                    HarvestableResourceNode best = null;
                    float bestSq = 2.56f;
                    for (int i = 0; i < nodes.Length; i++)
                    {
                        float d = (nodes[i].transform.position - p).sqrMagnitude;
                        if (d < bestSq) { bestSq = d; best = nodes[i]; }
                    }
                    if (best != null && !string.IsNullOrEmpty(pkt.Text))
                    {
                        string[] f = pkt.Text.Split(',');
                        if (f.Length >= 6)
                        {
                            Vector3 hp = new Vector3(float.Parse(f[0], ic), float.Parse(f[1], ic), float.Parse(f[2], ic));
                            Vector3 hd = new Vector3(float.Parse(f[3], ic), float.Parse(f[4], ic), float.Parse(f[5], ic));
                            best.TryHarvest((ItemType)pkt.IntA, hp, hd, out _);
                        }
                    }
                    RecordWorldOp(pkt);
                    break;
                }
                case "drop_spawn":
                {
                    if (!string.IsNullOrEmpty(pkt.Text) && _syncedDrops.ContainsKey(pkt.Text)) break;
                    var dp = WorldPickupItem.SpawnDropSynced((ItemType)pkt.IntA, Mathf.Max(1, pkt.IntB), new Vector3(pkt.X, pkt.Y, pkt.Z), new Vector3(pkt.FloatA, 1.4f, pkt.FloatB), pkt.Text);
                    if (dp != null && !string.IsNullOrEmpty(pkt.Text)) _syncedDrops[pkt.Text] = dp;
                    RecordWorldOp(pkt);
                    break;
                }
                case "drop_collect":
                {
                    bool removed = false;
                    if (!string.IsNullOrEmpty(pkt.Text) && _syncedDrops.TryGetValue(pkt.Text, out var dp))
                    {
                        if (dp != null) Destroy(dp.gameObject);
                        _syncedDrops.Remove(pkt.Text);
                        _worldOpLog.RemoveAll(o => o.Type == "drop_spawn" && o.Text == pkt.Text);
                        removed = true;
                    }
                    if (!removed)
                    {
                        Vector3 p = new Vector3(pkt.X, pkt.Y, pkt.Z);
                        var targetType = (ItemType)pkt.IntA;
                        var pickups = FindObjectsByType<WorldPickupItem>();
                        WorldPickupItem best = null;
                        float bestSq = 2.25f;
                        for (int i = 0; i < pickups.Length; i++)
                        {
                            if (pickups[i] == null) continue;
                            if (targetType != ItemType.None && pickups[i].Item != targetType) continue;
                            float d = (pickups[i].transform.position - p).sqrMagnitude;
                            if (d < bestSq) { bestSq = d; best = pickups[i]; }
                        }
                        if (best != null) Destroy(best.gameObject);
                        RecordWorldOp(pkt);
                    }
                    break;
                }
                case "drop_update":
                {
                    WorldPickupItem target = null;
                    if (!string.IsNullOrEmpty(pkt.Text) && _syncedDrops.TryGetValue(pkt.Text, out var dp)) target = dp;
                    if (target == null)
                    {
                        Vector3 p = new Vector3(pkt.X, pkt.Y, pkt.Z);
                        var targetType = (ItemType)pkt.IntA;
                        var pickups = FindObjectsByType<WorldPickupItem>();
                        float bestSq = 2.25f;
                        for (int i = 0; i < pickups.Length; i++)
                        {
                            if (pickups[i] == null) continue;
                            if (targetType != ItemType.None && pickups[i].Item != targetType) continue;
                            float d = (pickups[i].transform.position - p).sqrMagnitude;
                            if (d < bestSq) { bestSq = d; target = pickups[i]; }
                        }
                    }
                    if (target != null) target.SetCountFromNet(pkt.IntB);
                    break;
                }
            }
        }
        private RemotePlayerAvatar EnsureAvatar(string peerId, string name)
        {
            if (_avatars.TryGetValue(peerId, out var existing) && existing != null) return existing;
            EnsureSceneRefs();
            var go = new GameObject($"RemotePlayer_{peerId}");
            var av = go.AddComponent<RemotePlayerAvatar>();
            av.Setup(peerId, name, _survivorPrefab, _tools, _buildingSystem);
            _avatars[peerId] = av;
            return av;
        }
        private void OnDestroy()
        {
            if (CharacterAppearanceManager.Instance != null) CharacterAppearanceManager.Instance.OnAppearanceChanged -= HandleLocalAppearanceChanged;
            if (_inventory != null) _inventory.OnChanged -= HandleLocalInventoryChanged;
            Disconnect();
            if (Instance == this) Instance = null;
        }
    }
}
