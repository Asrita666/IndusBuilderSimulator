using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using IndusBuilder.Building;
using IndusBuilder.Inventory;
using IndusBuilder.Player;
using IndusBuilder.VoxelWorld;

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
        public static CoopNetworkManager Instance { get; private set; }
        public static bool IsOnlineActive => Instance != null && (Instance.InLobby || Instance.Role != CoopRole.Offline);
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
        public SteamSpacewarTransport SteamTransport => _steam;
        public bool IsSteamReady => _steam != null && _steam.IsSteamInitialized;
        public string SteamStatusBanner => IsSteamReady
            ? $"Steam Spacewar (480) · {_steam.SteamPersonaName}"
            : $"Локальная сеть TCP ({(_steam != null && !string.IsNullOrEmpty(_steam.LastSteamError) ? _steam.LastSteamError : "Steam не запущен")})";
        public List<LobbyMemberInfo> LobbyMembers { get; } = new List<LobbyMemberInfo>();
        public List<LobbyListingInfo> LobbyListings { get; } = new List<LobbyListingInfo>();
        public List<string> LobbyChatLog { get; } = new List<string>();
        public event Action OnLobbyStateChanged;
        public int ConnectedPlayers => !InLobby ? 1 : Mathf.Max(1, LobbyMembers.Count);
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
        private volatile bool _running;
        private float _poseSendTimer;
        private int _tcpPort = 7777;
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            LocalPeerId = Guid.NewGuid().ToString("N").Substring(0, 8);
            var app = IndusBuilder.Character.CharacterAppearanceManager.EnsureExists();
            if (!string.IsNullOrWhiteSpace(app.PlayerName)) LocalPlayerName = app.PlayerName.Trim();
            EnsureSteamTransport();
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
            _steam.OnP2PPacketReceived -= HandleSteamP2P;
            _steam.OnP2PPacketReceived += HandleSteamP2P;
            _steam.OnLobbyGameStartSignal -= HandleGameStartSignal;
            _steam.OnLobbyGameStartSignal += HandleGameStartSignal;
            if (_steam.TryInitialize())
            {
                LocalPeerId = _steam.LocalSteamId.ToString();
                if (!string.IsNullOrEmpty(_steam.SteamPersonaName)) LocalPlayerName = _steam.SteamPersonaName;
            }
        }
        public bool ReconnectSteam()
        {
            EnsureSteamTransport();
            bool ok = IsSteamReady;
            OnLobbyStateChanged?.Invoke();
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
            if (IsSteamReady)
            {
                StatusText = "Создание Steam-лобби...";
                _steam.CreateLobby(LobbyName, LobbyMaxPlayers, LobbyPrivacyMode, seed, islandSize);
                OnLobbyStateChanged?.Invoke();
                return;
            }
            if (StartHost(_tcpPort))
            {
                InLobby = true;
                LobbyCode = $"{GetLocalIp()}:{_tcpPort}";
                AppendChat("Система", $"Создано LAN-лобби ({LobbyCode})");
                RebuildLocalTcpMembers();
                OnLobbyStateChanged?.Invoke();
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
                OnLobbyStateChanged?.Invoke();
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
                OnLobbyStateChanged?.Invoke();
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
                OnLobbyStateChanged?.Invoke();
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
                OnLobbyStateChanged?.Invoke();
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
            OnLobbyStateChanged?.Invoke();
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
            OnLobbyStateChanged?.Invoke();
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
                OnLobbyStateChanged?.Invoke();
            }
        }
        public void OpenSteamInvite()
        {
            if (_steam != null && _steam.IsInSteamLobby) _steam.OpenInviteOverlay();
        }
        public void HostStartLobbyGame(int seed, int islandSize, float startHour, bool dayCycle)
        {
            if (!IsLobbyHost) return;
            LobbySeed = seed;
            LobbyIslandSize = islandSize;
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
            var rig = FindAnyObjectByType<PlayerRigSwitcher>();
            if (rig != null)
            {
                rig.StartCoroutine(rig.StartNewWorldAsync(seed, startHour, dayCycle, islandSize));
            }
        }
        private void HandleSteamLobbyCreated(bool ok, ulong lobbyId, string err)
        {
            if (!ok)
            {
                StatusText = err;
                OnLobbyStateChanged?.Invoke();
                return;
            }
            InLobby = true;
            Role = CoopRole.Host;
            LobbyCode = lobbyId.ToString();
            StatusText = $"Steam-лобби ({LobbyCode})";
            AppendChat("Система", $"Создано Steam-лобби Spacewar (480). Код: {LobbyCode}");
            _steam.CollectMembers(LobbyMembers);
            OnLobbyStateChanged?.Invoke();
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
            OnLobbyStateChanged?.Invoke();
        }
        private void HandleSteamMembersChanged()
        {
            if (_steam == null || !_steam.IsInSteamLobby) return;
            Role = _steam.IsSteamLobbyHost ? CoopRole.Host : CoopRole.Client;
            _steam.CollectMembers(LobbyMembers);
            StatusText = IsLobbyHost ? $"Steam-хост ({LobbyMembers.Count}/{LobbyMaxPlayers})" : $"В лобби ({LobbyMembers.Count}/{LobbyMaxPlayers})";
            OnLobbyStateChanged?.Invoke();
        }
        private void HandleSteamLobbyList(List<LobbyListingInfo> list)
        {
            LobbyListings.Clear();
            if (list != null) LobbyListings.AddRange(list);
            OnLobbyStateChanged?.Invoke();
        }
        private void HandleSteamChatMsg(string sender, string text)
        {
            AppendChat(sender, text);
            OnLobbyStateChanged?.Invoke();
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
            var rig = FindAnyObjectByType<PlayerRigSwitcher>();
            if (rig != null)
            {
                rig.StartCoroutine(rig.StartNewWorldAsync(seed, startHour, true, islandSize));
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
                    if (host.AddressList[i].AddressFamily == AddressFamily.InterNetwork)
                    {
                        return host.AddressList[i].ToString();
                    }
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
                if (isHostReader)
                {
                    lock (_clientsLock) _hostClients.Remove(cli);
                }
                try { cli.Close(); } catch { }
            }
        }
        public void SendPacket(CoopPacket pkt)
        {
            if (Role == CoopRole.Offline || pkt == null) return;
            if (string.IsNullOrEmpty(pkt.PeerId)) pkt.PeerId = LocalPeerId;
            string line = JsonUtility.ToJson(pkt);
            if (_steam != null && _steam.IsInSteamLobby)
            {
                _steam.SendP2PToAll(line);
                return;
            }
            if (Role == CoopRole.Host) BroadcastRaw(line, null);
            else if (_clientSocket != null && _clientSocket.Connected) WriteLine(_clientSocket, line);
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
        public void BroadcastVoxelOp(Vector3 pos, float radius, float strength, VoxelOpMode mode, VoxelMaterialType mat)
        {
            SendPacket(new CoopPacket
            {
                Type = "voxel",
                X = pos.x,
                Y = pos.y,
                Z = pos.z,
                FloatA = radius,
                FloatB = strength,
                IntA = (int)mode,
                IntB = (int)mat
            });
        }
        public void BroadcastPlacePiece(ItemType item, Vector3 pos, float yawDeg)
        {
            SendPacket(new CoopPacket
            {
                Type = "place",
                X = pos.x,
                Y = pos.y,
                Z = pos.z,
                Yaw = yawDeg,
                IntA = (int)item
            });
        }
        private void Update()
        {
            if (_steam != null) _steam.Tick();
            if (Role == CoopRole.Offline && !InLobby) return;
            while (_inbox.TryDequeue(out var pkt))
            {
                HandlePacket(pkt);
            }
            var rig = FindAnyObjectByType<PlayerRigSwitcher>();
            if (rig != null && rig.HasStartedSession)
            {
                _poseSendTimer -= Time.deltaTime;
                if (_poseSendTimer <= 0f)
                {
                    _poseSendTimer = 0.08f;
                    var dpc = FindAnyObjectByType<DesktopPlayerController>();
                    if (dpc != null)
                    {
                        Vector3 p = dpc.transform.position;
                        SendPacket(new CoopPacket { Type = "pose", Name = LocalPlayerName, X = p.x, Y = p.y, Z = p.z, Yaw = dpc.transform.eulerAngles.y });
                    }
                }
            }
        }
        private void HandlePacket(CoopPacket pkt)
        {
            if (pkt == null || pkt.PeerId == LocalPeerId) return;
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
                    OnLobbyStateChanged?.Invoke();
                    break;
                }
                case "hello":
                {
                    _tcpNameMap[pkt.PeerId] = pkt.Name;
                    _tcpReadyMap[pkt.PeerId] = false;
                    RebuildLocalTcpMembers();
                    SendPacket(new CoopPacket { Type = "lobby_sync", PeerId = LocalPeerId, Name = LocalPlayerName, Text = LobbyName, Seed = LobbySeed, IslandSize = LobbyIslandSize });
                    OnLobbyStateChanged?.Invoke();
                    break;
                }
                case "lobby_sync":
                {
                    if (!string.IsNullOrEmpty(pkt.Text)) LobbyName = pkt.Text;
                    LobbySeed = pkt.Seed;
                    LobbyIslandSize = pkt.IslandSize;
                    _tcpNameMap[pkt.PeerId] = pkt.Name;
                    RebuildLocalTcpMembers();
                    OnLobbyStateChanged?.Invoke();
                    break;
                }
                case "lobby_ready":
                {
                    _tcpNameMap[pkt.PeerId] = pkt.Name;
                    _tcpReadyMap[pkt.PeerId] = pkt.IntA == 1;
                    RebuildLocalTcpMembers();
                    OnLobbyStateChanged?.Invoke();
                    break;
                }
                case "lobby_chat":
                {
                    AppendChat(string.IsNullOrEmpty(pkt.Name) ? "Игрок" : pkt.Name, pkt.Text);
                    OnLobbyStateChanged?.Invoke();
                    break;
                }
                case "start_game":
                {
                    HandleGameStartSignal(pkt.Seed, pkt.IslandSize, pkt.FloatA > 0f ? pkt.FloatA : 11f);
                    break;
                }
                case "pose":
                {
                    var av = EnsureAvatar(pkt.PeerId, pkt.Name);
                    av.ApplyNetState(new Vector3(pkt.X, pkt.Y, pkt.Z), pkt.Yaw, pkt.Name);
                    break;
                }
                case "voxel":
                {
                    var world = FindAnyObjectByType<VoxelWorldManager>();
                    if (world != null)
                    {
                        world.ApplyOp(new VoxelOp(new Vector3(pkt.X, pkt.Y, pkt.Z), pkt.FloatA, pkt.FloatB, (VoxelOpMode)pkt.IntA, (VoxelMaterialType)pkt.IntB));
                    }
                    break;
                }
                case "place":
                {
                    var bs = FindAnyObjectByType<BuildingPlacementSystem>();
                    if (bs != null)
                    {
                        bs.SpawnPlacedObject((ItemType)pkt.IntA, new Vector3(pkt.X, pkt.Y, pkt.Z), Quaternion.Euler(0f, pkt.Yaw, 0f));
                    }
                    break;
                }
            }
        }
        private RemotePlayerAvatar EnsureAvatar(string peerId, string name)
        {
            if (_avatars.TryGetValue(peerId, out var existing) && existing != null) return existing;
            var go = new GameObject($"RemotePlayer_{peerId}");
            var av = go.AddComponent<RemotePlayerAvatar>();
            av.Setup(peerId, name);
            _avatars[peerId] = av;
            return av;
        }
        private void OnDestroy()
        {
            Disconnect();
            if (Instance == this) Instance = null;
        }
    }
}
