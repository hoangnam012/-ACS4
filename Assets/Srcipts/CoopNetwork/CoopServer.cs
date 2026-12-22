using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace CoopNetwork
{
    public class CoopServer
    {
        public bool IsRunning { get; private set; }
        public int Port { get; private set; }
        public int ConnectedClientsCount => clientHandlers.Count;

        private TcpListener tcpListener;
        private CancellationTokenSource cts;
        private readonly ConcurrentDictionary<int, ClientHandler> clientHandlers = new ConcurrentDictionary<int, ClientHandler>();
        private int nextClientId = 1; // ID 0 quy ước dành cho Host

        // Hàng đợi sự kiện gửi về Unity Main Thread
        private readonly ConcurrentQueue<Action> mainThreadQueue = new ConcurrentQueue<Action>();

        // Sự kiện mạng (gọi trên Unity Main Thread)
        public event Action<int, ConnectRequestData> OnClientJoined;
        public event Action<int> OnClientLeft;
        public event Action<PlayerSyncData> OnPlayerSync;
        public event Action<CombatActionData> OnCombatAction;
        public event Action<VehicleSyncData> OnVehicleSync;
        public event Action<BossSyncData> OnBossSync;

        public bool Start(int port = 7777)
        {
            if (IsRunning) return true;

            try
            {
                Port = port;
                cts = new CancellationTokenSource();
                tcpListener = new TcpListener(IPAddress.Any, Port);
                tcpListener.Start();
                IsRunning = true;

                Task.Run(() => AcceptClientsLoop(cts.Token));
                Debug.Log($"<color=cyan>[CoopServer] Server đã khởi động thành công trên cổng {Port}!</color>");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CoopServer] Không thể khởi động Server trên cổng {port}: {ex.Message}");
                Stop();
                return false;
            }
        }

        public void Stop()
        {
            if (!IsRunning) return;
            IsRunning = false;

            try { cts?.Cancel(); } catch { }
            try { tcpListener?.Stop(); } catch { }

            foreach (var kvp in clientHandlers)
            {
                kvp.Value.Disconnect();
            }
            clientHandlers.Clear();

            Debug.Log("[CoopServer] Server đã dừng hoạt động.");
        }

        public void Update()
        {
            // Xử lý toàn bộ gói tin từ hàng đợi mạng trên Main Thread
            while (mainThreadQueue.TryDequeue(out Action action))
            {
                try
                {
                    action?.Invoke();
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[CoopServer] Lỗi xử lý MainThread Queue: {ex.Message}");
                }
            }
        }

        private async Task AcceptClientsLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested && IsRunning)
            {
                try
                {
                    TcpClient client = await tcpListener.AcceptTcpClientAsync();
                    if (token.IsCancellationRequested) break;

                    int clientId = nextClientId++;
                    var handler = new ClientHandler(clientId, client, this);
                    clientHandlers[clientId] = handler;

                    _ = Task.Run(() => handler.ReceiveLoop(token));
                    Debug.Log($"<color=green>[CoopServer] Client mới kết nối! Gán Client ID = {clientId}</color>");
                }
                catch (ObjectDisposedException) { break; }
                catch (Exception ex)
                {
                    if (!token.IsCancellationRequested)
                    {
                        Debug.LogWarning($"[CoopServer] Lỗi Accept: {ex.Message}");
                    }
                }
            }
        }

        public void Broadcast(NetworkEnvelope envelope, int excludeClientId = -1)
        {
            string json = JsonUtility.ToJson(envelope);
            foreach (var kvp in clientHandlers)
            {
                if (kvp.Key != excludeClientId)
                {
                    kvp.Value.SendRaw(json);
                }
            }
        }

        public void SendToClient(int clientId, NetworkEnvelope envelope)
        {
            if (clientHandlers.TryGetValue(clientId, out ClientHandler handler))
            {
                handler.SendRaw(JsonUtility.ToJson(envelope));
            }
        }

        public void EnqueueMainThread(Action action)
        {
            mainThreadQueue.Enqueue(action);
        }

        internal void HandleRawPacket(int clientId, string rawLine)
        {
            try
            {
                NetworkEnvelope env = JsonUtility.FromJson<NetworkEnvelope>(rawLine);
                if (env == null || string.IsNullOrEmpty(env.type)) return;

                if (!Enum.TryParse(env.type, out PacketType pType)) return;

                switch (pType)
                {
                    case PacketType.ConnectRequest:
                        var req = env.GetPayload<ConnectRequestData>();
                        EnqueueMainThread(() =>
                        {
                            OnClientJoined?.Invoke(clientId, req);
                        });
                        break;

                    case PacketType.PlayerSync:
                        var pSync = env.GetPayload<PlayerSyncData>();
                        pSync.playerId = clientId;
                        // Chuyển tiếp tới các client khác
                        Broadcast(new NetworkEnvelope(PacketType.PlayerSync, pSync), excludeClientId: clientId);
                        EnqueueMainThread(() =>
                        {
                            OnPlayerSync?.Invoke(pSync);
                        });
                        break;

                    case PacketType.CombatAction:
                        var combat = env.GetPayload<CombatActionData>();
                        combat.playerId = clientId;
                        if (combat.actionName != GameUI.TeammateRevive.RequestAction)
                            Broadcast(new NetworkEnvelope(PacketType.CombatAction, combat), excludeClientId: clientId);
                        EnqueueMainThread(() =>
                        {
                            OnCombatAction?.Invoke(combat);
                        });
                        break;

                    case PacketType.VehicleSync:
                        var vSync = env.GetPayload<VehicleSyncData>();
                        Broadcast(new NetworkEnvelope(PacketType.VehicleSync, vSync), excludeClientId: clientId);
                        EnqueueMainThread(() =>
                        {
                            OnVehicleSync?.Invoke(vSync);
                        });
                        break;

                    case PacketType.BossSync:
                        var bSync = env.GetPayload<BossSyncData>();
                        Broadcast(new NetworkEnvelope(PacketType.BossSync, bSync), excludeClientId: clientId);
                        EnqueueMainThread(() =>
                        {
                            OnBossSync?.Invoke(bSync);
                        });
                        break;

                    case PacketType.Disconnect:
                        RemoveClient(clientId);
                        break;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CoopServer] Lỗi giải mã gói tin từ Client {clientId}: {ex.Message}");
            }
        }

        internal void RemoveClient(int clientId)
        {
            if (clientHandlers.TryRemove(clientId, out ClientHandler handler))
            {
                handler.Disconnect();
                EnqueueMainThread(() =>
                {
                    OnClientLeft?.Invoke(clientId);
                });
                Debug.Log($"<color=yellow>[CoopServer] Client {clientId} đã ngắt kết nối.</color>");
            }
        }

        private class ClientHandler
        {
            public int ClientId { get; }
            private readonly TcpClient tcpClient;
            private readonly CoopServer server;
            private NetworkStream stream;
            private StreamReader reader;
            private StreamWriter writer;
            private readonly object sendLock = new object();

            public ClientHandler(int clientId, TcpClient client, CoopServer server)
            {
                ClientId = clientId;
                tcpClient = client;
                this.server = server;

                tcpClient.NoDelay = true; // Tắt Nagle algorithm để độ trễ thấp nhất
                stream = tcpClient.GetStream();
                reader = new StreamReader(stream);
                writer = new StreamWriter(stream) { AutoFlush = true };
            }

            public async Task ReceiveLoop(CancellationToken token)
            {
                try
                {
                    while (!token.IsCancellationRequested && tcpClient.Connected)
                    {
                        string line = await reader.ReadLineAsync();
                        if (line == null) break;

                        server.HandleRawPacket(ClientId, line);
                    }
                }
                catch (Exception) { }
                finally
                {
                    server.RemoveClient(ClientId);
                }
            }

            public void SendRaw(string json)
            {
                try
                {
                    lock (sendLock)
                    {
                        if (tcpClient != null && tcpClient.Connected)
                        {
                            writer.WriteLine(json);
                        }
                    }
                }
                catch { }
            }

            public void Disconnect()
            {
                try { reader?.Dispose(); } catch { }
                try { writer?.Dispose(); } catch { }
                try { stream?.Dispose(); } catch { }
                try { tcpClient?.Close(); } catch { }
            }
        }
    }
}
