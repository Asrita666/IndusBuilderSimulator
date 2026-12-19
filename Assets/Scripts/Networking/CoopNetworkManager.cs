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
        public CoopRole Role { get; private set; } = CoopRole.Offline;
        public string LocalPeerId { get; private set; }
        public string LocalPlayerName = "Строитель";
        public string StatusText { get; private set; } = "Офлайн";
        public int ConnectedPlayers => Role == CoopRole.Offline ? 1 : (Role == CoopRole.Host ? 1 + _hostClients.Count : 1 + _avatars.Count);
        private TcpListener _listener;
        private Thread _acceptThread;
        private readonly List<TcpClient> _hostClients = new List<TcpClient>();
        private readonly object _clientsLock = new object();
        private TcpClient _clientSocket;
        private Thread _recvThread;
        private readonly ConcurrentQueue<CoopPacket> _inbox = new ConcurrentQueue<CoopPacket>();
        private readonly Dictionary<string, RemotePlayerAvatar> _avatars = new Dictionary<string, RemotePlayerAvatar>();
        private volatile bool _running;
        private float _poseSendTimer;
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            LocalPeerId = Guid.NewGuid().ToString("N").Substring(0, 8);
        }
        public bool StartHost(int port = 7777)
        {
            Disconnect();
            try
            {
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
                        if (_hostClients.Count >= MaxPlayers - 1)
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
                        Seed = VoxelWorldManager.ActiveWorldSeed,
                        IslandSize = VoxelWorldManager.ActiveIslandSize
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
            if (Role == CoopRole.Offline) return;
            while (_inbox.TryDequeue(out var pkt))
            {
                HandlePacket(pkt);
            }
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
            if (Role == CoopRole.Host)
            {
                StatusText = $"Хост ({ConnectedPlayers}/{MaxPlayers})";
            }
        }
        private void HandlePacket(CoopPacket pkt)
        {
            if (pkt == null || pkt.PeerId == LocalPeerId) return;
            switch (pkt.Type)
            {
                case "welcome":
                {
                    var world = FindAnyObjectByType<VoxelWorldManager>();
                    if (world != null && (world.WorldSeed != pkt.Seed || world.IslandSize != pkt.IslandSize))
                    {
                        world.RegenerateWorld(pkt.Seed, pkt.IslandSize);
                    }
                    EnsureAvatar(pkt.PeerId, pkt.Name);
                    break;
                }
                case "hello":
                {
                    EnsureAvatar(pkt.PeerId, pkt.Name);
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
