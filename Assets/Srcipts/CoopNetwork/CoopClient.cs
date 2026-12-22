using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace CoopNetwork
{
    public class CoopClient
    {
        public bool IsConnected => tcpClient != null && tcpClient.Connected;
        public int LocalPlayerId { get; private set; } = -1;
        public int LocalSlot { get; private set; } = -1;
        public int PingMs { get; private set; } = 0;

        private TcpClient tcpClient;
        private NetworkStream stream;
        private StreamReader reader;
        private StreamWriter writer;
        private CancellationTokenSource cts;
        private readonly object sendLock = new object();

        private readonly ConcurrentQueue<Action> mainThreadQueue = new ConcurrentQueue<Action>();

        public event Action OnConnected;
        public event Action OnDisconnected;
        public event Action<ConnectAcceptedData> OnConnectAccepted;
        public event Action<PlayerSyncData> OnPlayerSync;
        public event Action<CombatActionData> OnCombatAction;
        public event Action<VehicleSyncData> OnVehicleSync;
        public event Action<BossSyncData> OnBossSync;
        public event Action<StartGameData> OnStartGame;

        public async Task<bool> ConnectAsync(string ip, int port, string playerName, int preferredSlot)
        {
            Disconnect();

            try
            {
                cts = new CancellationTokenSource();
                tcpClient = new TcpClient();
                tcpClient.NoDelay = true;

                Debug.Log($"<color=cyan>[CoopClient] Đang kết nối tới máy chủ {ip}:{port}...</color>");
                await tcpClient.ConnectAsync(ip, port);

                stream = tcpClient.GetStream();
                reader = new StreamReader(stream);
                writer = new StreamWriter(stream) { AutoFlush = true };

                _ = Task.Run(() => ReceiveLoop(cts.Token));

                // Gửi gói yêu cầu gia nhập phòng
                var req = new ConnectRequestData
                {
                    playerName = playerName,
                    preferredSlot = preferredSlot
                };
                SendPacket(new NetworkEnvelope(PacketType.ConnectRequest, req));

                mainThreadQueue.Enqueue(() => OnConnected?.Invoke());
                Debug.Log("<color=green>[CoopClient] Kết nối tới máy chủ thành công!</color>");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CoopClient] Kết nối thất bại: {ex.Message}");
                Disconnect();
                return false;
            }
        }

        public void Disconnect()
        {
            if (tcpClient == null) return;

            try { SendPacket(new NetworkEnvelope(PacketType.Disconnect, new object())); } catch { }
            try { cts?.Cancel(); } catch { }
            try { reader?.Dispose(); } catch { }
            try { writer?.Dispose(); } catch { }
            try { stream?.Dispose(); } catch { }
            try { tcpClient?.Close(); } catch { }

            tcpClient = null;
            LocalPlayerId = -1;

            mainThreadQueue.Enqueue(() => OnDisconnected?.Invoke());
            Debug.Log("[CoopClient] Đã ngắt kết nối khỏi máy chủ.");
        }

        public void Update()
        {
            while (mainThreadQueue.TryDequeue(out Action action))
            {
                try
                {
                    action?.Invoke();
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[CoopClient] Lỗi MainThread Queue: {ex.Message}");
                }
            }
        }

        public void SendPacket(NetworkEnvelope envelope)
        {
            if (!IsConnected) return;

            try
            {
                string json = JsonUtility.ToJson(envelope);
                lock (sendLock)
                {
                    if (writer != null && tcpClient.Connected)
                    {
                        writer.WriteLine(json);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CoopClient] Lỗi gửi gói tin: {ex.Message}");
            }
        }

        private async Task ReceiveLoop(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested && IsConnected)
                {
                    string line = await reader.ReadLineAsync();
                    if (line == null) break;

                    HandleIncomingPacket(line);
                }
            }
            catch (Exception) { }
            finally
            {
                Disconnect();
            }
        }

        private void HandleIncomingPacket(string rawLine)
        {
            try
            {
                NetworkEnvelope env = JsonUtility.FromJson<NetworkEnvelope>(rawLine);
                if (env == null || string.IsNullOrEmpty(env.type)) return;

                if (!Enum.TryParse(env.type, out PacketType pType)) return;

                switch (pType)
                {
                    case PacketType.ConnectAccepted:
                        var acc = env.GetPayload<ConnectAcceptedData>();
                        LocalPlayerId = acc.assignedPlayerId;
                        LocalSlot = acc.assignedSlot;
                        mainThreadQueue.Enqueue(() => OnConnectAccepted?.Invoke(acc));
                        break;

                    case PacketType.PlayerSync:
                        var pSync = env.GetPayload<PlayerSyncData>();
                        mainThreadQueue.Enqueue(() => OnPlayerSync?.Invoke(pSync));
                        break;

                    case PacketType.CombatAction:
                        var combat = env.GetPayload<CombatActionData>();
                        mainThreadQueue.Enqueue(() => OnCombatAction?.Invoke(combat));
                        break;

                    case PacketType.VehicleSync:
                        var vSync = env.GetPayload<VehicleSyncData>();
                        mainThreadQueue.Enqueue(() => OnVehicleSync?.Invoke(vSync));
                        break;

                    case PacketType.BossSync:
                        var bSync = env.GetPayload<BossSyncData>();
                        mainThreadQueue.Enqueue(() => OnBossSync?.Invoke(bSync));
                        break;

                    case PacketType.StartGame:
                        var startData = env.GetPayload<StartGameData>();
                        mainThreadQueue.Enqueue(() => OnStartGame?.Invoke(startData));
                        break;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CoopClient] Lỗi giải mã gói tin: {ex.Message}");
            }
        }
    }
}
