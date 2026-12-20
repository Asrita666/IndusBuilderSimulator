using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
#if !DISABLESTEAMWORKS
using Steamworks;
#endif
namespace IndusBuilder.Networking
{
    public struct LobbyMemberInfo
    {
        public string PeerId;
        public string Name;
        public bool IsHost;
        public bool IsReady;
        public string TransportTag;
    }
    public struct LobbyListingInfo
    {
        public ulong LobbyId;
        public string Name;
        public string HostName;
        public int PlayerCount;
        public int MaxPlayers;
        public int Seed;
        public int IslandSize;
        public string PrivacyLabel;
        public bool IsLocalTcp;
        public string TcpAddress;
    }
    public class SteamSpacewarTransport : MonoBehaviour
    {
        public const uint SpacewarAppId = 480u;
        public const string GameLobbyFilterKey = "game";
        public const string GameLobbyFilterValue = "IndusBuilderSimulator";
        public bool IsSteamInitialized { get; private set; }
        public string SteamPersonaName { get; private set; } = string.Empty;
        public ulong LocalSteamId { get; private set; }
        public ulong CurrentLobbyId { get; private set; }
        public bool IsInSteamLobby => CurrentLobbyId != 0;
        public bool IsSteamLobbyHost { get; private set; }
        public string LastSteamError { get; private set; } = string.Empty;
        public event Action<bool, ulong, string> OnLobbyCreated;
        public event Action<ulong, string, int, int, bool> OnLobbyEntered;
        public event Action OnLobbyMembersChanged;
        public event Action<List<LobbyListingInfo>> OnLobbyListUpdated;
        public event Action<string, string> OnLobbyChatReceived;
        public event Action<string> OnLobbySystemNotice;
        public event Action<string> OnP2PPacketReceived;
        public event Action<int, int, float> OnLobbyGameStartSignal;
        public event Action OnInviteAutoJoin;
#if !DISABLESTEAMWORKS
        private Callback<LobbyCreated_t> _cbLobbyCreated;
        private Callback<LobbyEnter_t> _cbLobbyEnter;
        private Callback<LobbyChatUpdate_t> _cbLobbyChatUpdate;
        private Callback<LobbyDataUpdate_t> _cbLobbyDataUpdate;
        private Callback<LobbyChatMsg_t> _cbLobbyChatMsg;
        private Callback<GameLobbyJoinRequested_t> _cbJoinRequested;
        private Callback<P2PSessionRequest_t> _cbP2PRequest;
        private Callback<PersonaStateChange_t> _cbPersonaState;
        private CallResult<LobbyMatchList_t> _crLobbyList;
        private string _pendingLobbyName = "Лагерь в джунглях";
        private int _pendingSeed = 42069;
        private int _pendingIslandSize = 1024;
        private bool _startSignaledForLobby;
        private float _lobbyWatchTimer;
        private int _lastLobbySig;
        private bool _inviteJoinPending;
        private readonly byte[] _p2pBuf = new byte[16384];
        private readonly byte[] _chatBuf = new byte[2048];
#endif
        public bool TryInitialize()
        {
#if !DISABLESTEAMWORKS
            if (IsSteamInitialized) return true;
            try
            {
                if (!Packsize.Test())
                {
                    LastSteamError = "Несовместимый Packsize Steamworks.NET";
                    return false;
                }
                if (!DllCheck.Test())
                {
                    LastSteamError = "Не найдена steam_api64.dll";
                    return false;
                }
                if (!SteamAPI.Init())
                {
                    LastSteamError = "Steam не запущен (AppID 480)";
                    return false;
                }
                IsSteamInitialized = true;
                LocalSteamId = SteamUser.GetSteamID().m_SteamID;
                SteamPersonaName = SteamFriends.GetPersonaName();
                LastSteamError = string.Empty;
                _cbLobbyCreated = Callback<LobbyCreated_t>.Create(HandleLobbyCreated);
                _cbLobbyEnter = Callback<LobbyEnter_t>.Create(HandleLobbyEnter);
                _cbLobbyChatUpdate = Callback<LobbyChatUpdate_t>.Create(HandleLobbyChatUpdate);
                _cbLobbyDataUpdate = Callback<LobbyDataUpdate_t>.Create(HandleLobbyDataUpdate);
                _cbLobbyChatMsg = Callback<LobbyChatMsg_t>.Create(HandleLobbyChatMsg);
                _cbJoinRequested = Callback<GameLobbyJoinRequested_t>.Create(HandleJoinRequested);
                _cbP2PRequest = Callback<P2PSessionRequest_t>.Create(HandleP2PRequest);
                _cbPersonaState = Callback<PersonaStateChange_t>.Create(HandlePersonaState);
                _crLobbyList = CallResult<LobbyMatchList_t>.Create(HandleLobbyMatchList);
                CheckCommandLineInvite();
                return true;
            }
            catch (Exception ex)
            {
                LastSteamError = "Steam API: " + ex.Message;
                IsSteamInitialized = false;
                return false;
            }
#else
            LastSteamError = "Steamworks отключён (DISABLESTEAMWORKS)";
            return false;
#endif
        }
#if !DISABLESTEAMWORKS
        private void CheckCommandLineInvite()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "+connect_lobby" && ulong.TryParse(args[i + 1], out ulong lid) && lid != 0)
                {
                    _inviteJoinPending = true;
                    JoinLobby(lid);
                    return;
                }
            }
        }
        private void ReadP2PChannel(int channel)
        {
            while (SteamNetworking.IsP2PPacketAvailable(out uint msgSize, channel))
            {
                if (msgSize == 0 || msgSize > _p2pBuf.Length)
                {
                    byte[] temp = new byte[Mathf.Max(64, (int)msgSize)];
                    if (SteamNetworking.ReadP2PPacket(temp, (uint)temp.Length, out uint readBig, out _, channel) && readBig > 0)
                    {
                        string json = Encoding.UTF8.GetString(temp, 0, (int)readBig);
                        OnP2PPacketReceived?.Invoke(json);
                    }
                    continue;
                }
                if (SteamNetworking.ReadP2PPacket(_p2pBuf, (uint)_p2pBuf.Length, out uint read, out _, channel) && read > 0)
                {
                    string json = Encoding.UTF8.GetString(_p2pBuf, 0, (int)read);
                    OnP2PPacketReceived?.Invoke(json);
                }
            }
        }
        private void WatchLobbyState()
        {
            if (CurrentLobbyId == 0) return;
            var cid = new CSteamID(CurrentLobbyId);
            CSteamID owner = SteamMatchmaking.GetLobbyOwner(cid);
            IsSteamLobbyHost = owner.m_SteamID == LocalSteamId;
            int count = SteamMatchmaking.GetNumLobbyMembers(cid);
            string started = SteamMatchmaking.GetLobbyData(cid, "started");
            int sig = count * 397 ^ owner.m_SteamID.GetHashCode() ^ (started == "1" ? 131071 : 0);
            for (int i = 0; i < count; i++)
            {
                CSteamID m = SteamMatchmaking.GetLobbyMemberByIndex(cid, i);
                string rdy = SteamMatchmaking.GetLobbyMemberData(cid, m, "ready");
                string nm = SteamFriends.GetFriendPersonaName(m);
                sig = unchecked(sig * 31 + m.m_SteamID.GetHashCode() + (rdy == "1" ? 17 : 3) + (nm != null ? nm.GetHashCode() : 0));
            }
            if (sig != _lastLobbySig)
            {
                _lastLobbySig = sig;
                OnLobbyMembersChanged?.Invoke();
            }
            if (!IsSteamLobbyHost && !_startSignaledForLobby && started == "1")
            {
                _startSignaledForLobby = true;
                int seed = int.TryParse(SteamMatchmaking.GetLobbyData(cid, "seed"), out int s) ? s : 42069;
                int size = int.TryParse(SteamMatchmaking.GetLobbyData(cid, "size"), out int sz) ? sz : 1024;
                float hour = float.TryParse(SteamMatchmaking.GetLobbyData(cid, "hour"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float hr) ? hr : 11.0f;
                OnLobbyGameStartSignal?.Invoke(seed, size, hour);
            }
        }
#endif
        public void Tick()
        {
#if !DISABLESTEAMWORKS
            if (!IsSteamInitialized) return;
            try
            {
                SteamAPI.RunCallbacks();
                ReadP2PChannel(0);
                ReadP2PChannel(1);
                if (CurrentLobbyId != 0)
                {
                    _lobbyWatchTimer -= Time.unscaledDeltaTime;
                    if (_lobbyWatchTimer <= 0f)
                    {
                        _lobbyWatchTimer = 0.75f;
                        WatchLobbyState();
                    }
                }
            }
            catch (Exception ex)
            {
                LastSteamError = ex.Message;
            }
#endif
        }
        public void CreateLobby(string lobbyName, int maxPlayers, int privacyMode, int seed, int islandSize)
        {
#if !DISABLESTEAMWORKS
            if (!IsSteamInitialized)
            {
                OnLobbyCreated?.Invoke(false, 0, LastSteamError);
                return;
            }
            _pendingLobbyName = string.IsNullOrWhiteSpace(lobbyName) ? "Лагерь в джунглях" : lobbyName.Trim();
            _pendingSeed = seed;
            _pendingIslandSize = islandSize;
            _startSignaledForLobby = false;
            _lastLobbySig = 0;
            ELobbyType lt = privacyMode switch
            {
                1 => ELobbyType.k_ELobbyTypePublic,
                2 => ELobbyType.k_ELobbyTypePrivate,
                _ => ELobbyType.k_ELobbyTypeFriendsOnly
            };
            SteamMatchmaking.CreateLobby(lt, Mathf.Clamp(maxPlayers, 2, 4));
#else
            OnLobbyCreated?.Invoke(false, 0, "DISABLESTEAMWORKS");
#endif
        }
        public void RefreshLobbyList()
        {
#if !DISABLESTEAMWORKS
            if (!IsSteamInitialized) return;
            SteamMatchmaking.AddRequestLobbyListStringFilter(GameLobbyFilterKey, GameLobbyFilterValue, ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide);
            SteamAPICall_t call = SteamMatchmaking.RequestLobbyList();
            _crLobbyList.Set(call);
#endif
        }
        public void JoinLobby(ulong lobbyId)
        {
#if !DISABLESTEAMWORKS
            if (!IsSteamInitialized || lobbyId == 0) return;
            _startSignaledForLobby = false;
            _lastLobbySig = 0;
            SteamMatchmaking.JoinLobby(new CSteamID(lobbyId));
#endif
        }
        public void LeaveLobby()
        {
#if !DISABLESTEAMWORKS
            if (IsSteamInitialized && CurrentLobbyId != 0)
            {
                try
                {
                    SteamMatchmaking.LeaveLobby(new CSteamID(CurrentLobbyId));
                }
                catch { }
            }
            _lastLobbySig = 0;
            _startSignaledForLobby = false;
#endif
            CurrentLobbyId = 0;
            IsSteamLobbyHost = false;
        }
        public void SetLocalReady(bool ready)
        {
#if !DISABLESTEAMWORKS
            if (!IsSteamInitialized || CurrentLobbyId == 0) return;
            SteamMatchmaking.SetLobbyMemberData(new CSteamID(CurrentLobbyId), "ready", ready ? "1" : "0");
            OnLobbyMembersChanged?.Invoke();
#endif
        }
        public void SendLobbyChat(string msg)
        {
#if !DISABLESTEAMWORKS
            if (!IsSteamInitialized || CurrentLobbyId == 0 || string.IsNullOrWhiteSpace(msg)) return;
            byte[] bytes = Encoding.UTF8.GetBytes(msg.Trim());
            SteamMatchmaking.SendLobbyChatMsg(new CSteamID(CurrentLobbyId), bytes, bytes.Length);
#endif
        }
        public bool OpenInviteOverlay()
        {
#if !DISABLESTEAMWORKS
            if (!IsSteamInitialized || CurrentLobbyId == 0) return false;
            if (!SteamUtils.IsOverlayEnabled()) return false;
            SteamFriends.ActivateGameOverlayInviteDialog(new CSteamID(CurrentLobbyId));
            return true;
#else
            return false;
#endif
        }
        public void BroadcastGameStart(int seed, int islandSize, float startHour)
        {
#if !DISABLESTEAMWORKS
            if (!IsSteamInitialized || CurrentLobbyId == 0) return;
            var cid = new CSteamID(CurrentLobbyId);
            SteamMatchmaking.SetLobbyData(cid, "seed", seed.ToString());
            SteamMatchmaking.SetLobbyData(cid, "size", islandSize.ToString());
            SteamMatchmaking.SetLobbyData(cid, "hour", startHour.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
            SteamMatchmaking.SetLobbyData(cid, "started", "1");
            var pkt = new CoopPacket
            {
                Type = "start_game",
                PeerId = LocalSteamId.ToString(),
                Name = SteamPersonaName,
                Seed = seed,
                IslandSize = islandSize,
                FloatA = startHour
            };
            SendP2PToAll(JsonUtility.ToJson(pkt), true);
#endif
        }
        public void SendP2PToAll(string jsonLine, bool reliable = true, ulong excludeSteamId = 0)
        {
#if !DISABLESTEAMWORKS
            if (!IsSteamInitialized || CurrentLobbyId == 0 || string.IsNullOrEmpty(jsonLine)) return;
            var cid = new CSteamID(CurrentLobbyId);
            int count = SteamMatchmaking.GetNumLobbyMembers(cid);
            byte[] data = Encoding.UTF8.GetBytes(jsonLine);
            EP2PSend sendType = reliable ? EP2PSend.k_EP2PSendReliable : EP2PSend.k_EP2PSendUnreliableNoDelay;
            int channel = reliable ? 0 : 1;
            for (int i = 0; i < count; i++)
            {
                CSteamID member = SteamMatchmaking.GetLobbyMemberByIndex(cid, i);
                if (member.m_SteamID == LocalSteamId || member.m_SteamID == excludeSteamId) continue;
                SteamNetworking.SendP2PPacket(member, data, (uint)data.Length, sendType, channel);
            }
#endif
        }
        public void SendP2PToUser(ulong targetSteamId, string jsonLine, bool reliable = true)
        {
#if !DISABLESTEAMWORKS
            if (!IsSteamInitialized || targetSteamId == 0 || targetSteamId == LocalSteamId || string.IsNullOrEmpty(jsonLine)) return;
            byte[] data = Encoding.UTF8.GetBytes(jsonLine);
            EP2PSend sendType = reliable ? EP2PSend.k_EP2PSendReliable : EP2PSend.k_EP2PSendUnreliableNoDelay;
            int channel = reliable ? 0 : 1;
            SteamNetworking.SendP2PPacket(new CSteamID(targetSteamId), data, (uint)data.Length, sendType, channel);
#endif
        }
        public void CollectMembers(List<LobbyMemberInfo> dst)
        {
            dst.Clear();
#if !DISABLESTEAMWORKS
            if (!IsSteamInitialized || CurrentLobbyId == 0) return;
            var cid = new CSteamID(CurrentLobbyId);
            CSteamID owner = SteamMatchmaking.GetLobbyOwner(cid);
            int count = SteamMatchmaking.GetNumLobbyMembers(cid);
            for (int i = 0; i < count; i++)
            {
                CSteamID m = SteamMatchmaking.GetLobbyMemberByIndex(cid, i);
                string name = SteamFriends.GetFriendPersonaName(m);
                if (string.IsNullOrEmpty(name) || name == "[unknown]")
                {
                    SteamFriends.RequestUserInformation(m, true);
                    name = m.m_SteamID.ToString().Substring(0, 6);
                }
                string readyVal = SteamMatchmaking.GetLobbyMemberData(cid, m, "ready");
                bool isOwner = m == owner;
                dst.Add(new LobbyMemberInfo
                {
                    PeerId = m.m_SteamID.ToString(),
                    Name = name,
                    IsHost = isOwner,
                    IsReady = isOwner || readyVal == "1",
                    TransportTag = "Steam"
                });
            }
#endif
        }
#if !DISABLESTEAMWORKS
        private void HandlePersonaState(PersonaStateChange_t cb)
        {
            if (CurrentLobbyId == 0) return;
            OnLobbyMembersChanged?.Invoke();
        }
        private void HandleLobbyCreated(LobbyCreated_t cb)
        {
            if (cb.m_eResult != EResult.k_EResultOK)
            {
                LastSteamError = "Не удалось создать лобби: " + cb.m_eResult;
                OnLobbyCreated?.Invoke(false, 0, LastSteamError);
                return;
            }
            CurrentLobbyId = cb.m_ulSteamIDLobby;
            IsSteamLobbyHost = true;
            _lastLobbySig = 0;
            _lobbyWatchTimer = 0.5f;
            var cid = new CSteamID(CurrentLobbyId);
            SteamMatchmaking.SetLobbyData(cid, GameLobbyFilterKey, GameLobbyFilterValue);
            SteamMatchmaking.SetLobbyData(cid, "name", _pendingLobbyName);
            SteamMatchmaking.SetLobbyData(cid, "host", SteamPersonaName);
            SteamMatchmaking.SetLobbyData(cid, "seed", _pendingSeed.ToString());
            SteamMatchmaking.SetLobbyData(cid, "size", _pendingIslandSize.ToString());
            SteamMatchmaking.SetLobbyData(cid, "started", "0");
            SteamMatchmaking.SetLobbyMemberData(cid, "ready", "1");
            OnLobbyCreated?.Invoke(true, CurrentLobbyId, string.Empty);
        }
        private void HandleLobbyEnter(LobbyEnter_t cb)
        {
            CurrentLobbyId = cb.m_ulSteamIDLobby;
            _lastLobbySig = 0;
            _lobbyWatchTimer = 0.35f;
            var cid = new CSteamID(CurrentLobbyId);
            CSteamID owner = SteamMatchmaking.GetLobbyOwner(cid);
            IsSteamLobbyHost = owner.m_SteamID == LocalSteamId;
            SteamMatchmaking.SetLobbyMemberData(cid, "ready", IsSteamLobbyHost ? "1" : "0");
            string name = SteamMatchmaking.GetLobbyData(cid, "name");
            int seed = int.TryParse(SteamMatchmaking.GetLobbyData(cid, "seed"), out int s) ? s : 42069;
            int size = int.TryParse(SteamMatchmaking.GetLobbyData(cid, "size"), out int sz) ? sz : 1024;
            OnLobbyEntered?.Invoke(CurrentLobbyId, name, seed, size, IsSteamLobbyHost);
            OnLobbyMembersChanged?.Invoke();
            if (_inviteJoinPending)
            {
                _inviteJoinPending = false;
                OnInviteAutoJoin?.Invoke();
            }
            if (!IsSteamLobbyHost && !_startSignaledForLobby && SteamMatchmaking.GetLobbyData(cid, "started") == "1")
            {
                _startSignaledForLobby = true;
                float hour = float.TryParse(SteamMatchmaking.GetLobbyData(cid, "hour"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float hr) ? hr : 11.0f;
                OnLobbyGameStartSignal?.Invoke(seed, size, hour);
            }
        }
        private void HandleLobbyChatUpdate(LobbyChatUpdate_t cb)
        {
            if (cb.m_ulSteamIDLobby != CurrentLobbyId) return;
            CSteamID owner = SteamMatchmaking.GetLobbyOwner(new CSteamID(CurrentLobbyId));
            IsSteamLobbyHost = owner.m_SteamID == LocalSteamId;
            CSteamID who = new CSteamID(cb.m_ulSteamIDUserChanged);
            string whoName = SteamFriends.GetFriendPersonaName(who);
            if (string.IsNullOrEmpty(whoName) || whoName == "[unknown]") whoName = "Игрок";
            uint flags = cb.m_rgfChatMemberStateChange;
            if ((flags & (uint)EChatMemberStateChange.k_EChatMemberStateChangeEntered) != 0)
            {
                OnLobbySystemNotice?.Invoke($"{whoName} зашёл в лобби");
            }
            else if ((flags & (uint)(EChatMemberStateChange.k_EChatMemberStateChangeLeft | EChatMemberStateChange.k_EChatMemberStateChangeDisconnected | EChatMemberStateChange.k_EChatMemberStateChangeKicked | EChatMemberStateChange.k_EChatMemberStateChangeBanned)) != 0)
            {
                OnLobbySystemNotice?.Invoke($"{whoName} вышел из лобби");
            }
            OnLobbyMembersChanged?.Invoke();
        }
        private void HandleLobbyDataUpdate(LobbyDataUpdate_t cb)
        {
            if (cb.m_ulSteamIDLobby != CurrentLobbyId) return;
            OnLobbyMembersChanged?.Invoke();
            if (!IsSteamLobbyHost && !_startSignaledForLobby)
            {
                var cid = new CSteamID(CurrentLobbyId);
                if (SteamMatchmaking.GetLobbyData(cid, "started") == "1")
                {
                    _startSignaledForLobby = true;
                    int seed = int.TryParse(SteamMatchmaking.GetLobbyData(cid, "seed"), out int s) ? s : 42069;
                    int size = int.TryParse(SteamMatchmaking.GetLobbyData(cid, "size"), out int sz) ? sz : 1024;
                    float hour = float.TryParse(SteamMatchmaking.GetLobbyData(cid, "hour"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float hr) ? hr : 11.0f;
                    OnLobbyGameStartSignal?.Invoke(seed, size, hour);
                }
            }
        }
        private void HandleLobbyChatMsg(LobbyChatMsg_t cb)
        {
            if (cb.m_ulSteamIDLobby != CurrentLobbyId) return;
            int len = SteamMatchmaking.GetLobbyChatEntry(new CSteamID(cb.m_ulSteamIDLobby), (int)cb.m_iChatID, out CSteamID sender, _chatBuf, _chatBuf.Length, out _);
            if (len <= 0) return;
            string text = Encoding.UTF8.GetString(_chatBuf, 0, len).TrimEnd('\0');
            string senderName = SteamFriends.GetFriendPersonaName(sender);
            if (string.IsNullOrEmpty(senderName) || senderName == "[unknown]") senderName = "Игрок";
            OnLobbyChatReceived?.Invoke(senderName, text);
        }
        private void HandleJoinRequested(GameLobbyJoinRequested_t cb)
        {
            _inviteJoinPending = true;
            JoinLobby(cb.m_steamIDLobby.m_SteamID);
        }
        private void HandleP2PRequest(P2PSessionRequest_t cb)
        {
            SteamNetworking.AcceptP2PSessionWithUser(cb.m_steamIDRemote);
        }
        private void HandleLobbyMatchList(LobbyMatchList_t cb, bool ioFailure)
        {
            var results = new List<LobbyListingInfo>();
            var seenIds = new HashSet<ulong>();
            int fCount = SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate);
            for (int f = 0; f < fCount; f++)
            {
                CSteamID fid = SteamFriends.GetFriendByIndex(f, EFriendFlags.k_EFriendFlagImmediate);
                if (!SteamFriends.GetFriendGamePlayed(fid, out FriendGameInfo_t info)) continue;
                if (info.m_gameID.AppID().m_AppId != SpacewarAppId) continue;
                if (!info.m_steamIDLobby.IsValid() || info.m_steamIDLobby.m_SteamID == 0) continue;
                if (seenIds.Contains(info.m_steamIDLobby.m_SteamID)) continue;
                seenIds.Add(info.m_steamIDLobby.m_SteamID);
                string fName = SteamFriends.GetFriendPersonaName(fid);
                string lName = SteamMatchmaking.GetLobbyData(info.m_steamIDLobby, "name");
                int seed = int.TryParse(SteamMatchmaking.GetLobbyData(info.m_steamIDLobby, "seed"), out int fs) ? fs : 42069;
                int size = int.TryParse(SteamMatchmaking.GetLobbyData(info.m_steamIDLobby, "size"), out int fsz) ? fsz : 1024;
                results.Add(new LobbyListingInfo
                {
                    LobbyId = info.m_steamIDLobby.m_SteamID,
                    Name = string.IsNullOrEmpty(lName) ? $"Лобби {fName}" : lName,
                    HostName = string.IsNullOrEmpty(fName) ? "Друг" : fName,
                    PlayerCount = Mathf.Max(1, SteamMatchmaking.GetNumLobbyMembers(info.m_steamIDLobby)),
                    MaxPlayers = Mathf.Max(2, SteamMatchmaking.GetLobbyMemberLimit(info.m_steamIDLobby)),
                    Seed = seed,
                    IslandSize = size,
                    PrivacyLabel = "Друг в Steam"
                });
            }
            if (!ioFailure)
            {
                for (int i = 0; i < cb.m_nLobbiesMatching; i++)
                {
                    CSteamID lid = SteamMatchmaking.GetLobbyByIndex(i);
                    if (seenIds.Contains(lid.m_SteamID)) continue;
                    seenIds.Add(lid.m_SteamID);
                    string lName = SteamMatchmaking.GetLobbyData(lid, "name");
                    string hName = SteamMatchmaking.GetLobbyData(lid, "host");
                    int seed = int.TryParse(SteamMatchmaking.GetLobbyData(lid, "seed"), out int s) ? s : 42069;
                    int size = int.TryParse(SteamMatchmaking.GetLobbyData(lid, "size"), out int sz) ? sz : 1024;
                    results.Add(new LobbyListingInfo
                    {
                        LobbyId = lid.m_SteamID,
                        Name = string.IsNullOrEmpty(lName) ? "Лобби" : lName,
                        HostName = string.IsNullOrEmpty(hName) ? "Хост" : hName,
                        PlayerCount = SteamMatchmaking.GetNumLobbyMembers(lid),
                        MaxPlayers = SteamMatchmaking.GetLobbyMemberLimit(lid),
                        Seed = seed,
                        IslandSize = size,
                        PrivacyLabel = "Steam"
                    });
                }
            }
            OnLobbyListUpdated?.Invoke(results);
        }
#endif
        public void Shutdown()
        {
            LeaveLobby();
#if !DISABLESTEAMWORKS
            if (IsSteamInitialized)
            {
                try { SteamAPI.Shutdown(); } catch { }
                IsSteamInitialized = false;
            }
#endif
        }
        private void OnApplicationQuit()
        {
            Shutdown();
        }
        private void OnDestroy()
        {
            Shutdown();
        }
    }
}
