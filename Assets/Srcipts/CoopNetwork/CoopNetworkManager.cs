using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;

namespace CoopNetwork
{
    public enum NetworkRole
    {
        Offline,
        Host,            // Máy chủ + Player 1 (Obama)
        DedicatedServer, // Chỉ làm máy chủ
        Client           // Player 2 (Donald Trump)
    }

    public class CoopNetworkManager : MonoBehaviour
    {
        public static CoopNetworkManager Instance { get; private set; }

        [Header("--- THIẾT LẬP MẠNG ---")]
        public string serverIp = "127.0.0.1";
        public int serverPort = 7777;
        public string playerName = "Player";

        [Header("--- THAM CHIẾU ĐỐI TƯỢNG TRONG SCENE ---")]
        [Tooltip("Nhân vật Obama (Mặc định cho Player 1 / Host)")]
        public GameObject obamaPlayer;

        [Tooltip("Nhân vật Donald Trump (Mặc định cho Player 2 / Client)")]
        public GameObject trumpPlayer;

        [Tooltip("Siêu xe Porsche hoặc EasyCar")]
        public GameObject carVehicle;

        [Tooltip("Boss Bill Gates")]
        public GameObject billGatesBoss;

        [Header("--- GIAO DIỆN HIỂN THỊ (ON-SCREEN GUI) ---")]
        public bool showGUI = false; // Đã tắt OnGUI cũ theo yêu cầu của bạn
        public KeyCode toggleGuiKey = KeyCode.None;

        // Trạng thái mạng
        public NetworkRole CurrentRole { get; private set; } = NetworkRole.Offline;
        public bool IsHost => CurrentRole == NetworkRole.Host;
        public bool HasConnectedGuest => IsHost && server != null && server.ConnectedClientsCount > 0;
        public bool IsClient => CurrentRole == NetworkRole.Client || CurrentRole == NetworkRole.Host;
        public int LocalPlayerSlot { get; private set; } = 0; // 0 = Obama, 1 = Trump

        // Sự kiện thông báo lên UI Lobby
        public event Action<int, int> OnServerClientJoinedEvent; // (clientId, assignedSlot)
        public event Action<int> OnServerClientLeftEvent;
        public event Action<ConnectAcceptedData> OnClientAcceptedEvent;
        public event Action OnClientDisconnectedEvent;
        public event Action<StartGameData> OnStartGameEvent;

        private CoopServer server;
        private CoopClient client;

        private CoopPlayerSync obamaSync;
        private CoopPlayerSync trumpSync;
        private CoopVehicleSync vehicleSync;
        private CoopBossSync bossSync;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Application.runInBackground = true;

            server = new CoopServer();
            client = new CoopClient();

            // Đăng ký sự kiện từ Server
            server.OnClientJoined += HandleServerClientJoined;
            server.OnClientLeft += HandleServerClientLeft;
            server.OnPlayerSync += HandleIncomingPlayerSync;
            server.OnCombatAction += HandleIncomingCombatAction;
            server.OnVehicleSync += HandleIncomingVehicleSync;
            server.OnBossSync += HandleIncomingBossSync;

            // Đăng ký sự kiện từ Client
            client.OnConnectAccepted += HandleClientConnectAccepted;
            client.OnPlayerSync += HandleIncomingPlayerSync;
            client.OnCombatAction += HandleIncomingCombatAction;
            client.OnVehicleSync += HandleIncomingVehicleSync;
            client.OnBossSync += HandleIncomingBossSync;
            client.OnDisconnected += HandleClientDisconnected;
            client.OnStartGame += HandleClientStartGame;
        }

        void OnEnable()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDisable()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (scene.name == "SampleScene")
            {
                AutoFindSceneReferences();
                SetupCoopComponents();
                ConfigurePlayerAuthorities(LocalPlayerSlot);
                Debug.Log($"<color=green>[CoopManager] Đã tải xong Scene game '{scene.name}'! Thiết lập quyền điều khiển Slot {LocalPlayerSlot} thành công.</color>");
            }
        }

        void Start()
        {
            AutoFindSceneReferences();
            SetupCoopComponents();
            ConfigurePlayerAuthorities(LocalPlayerSlot);
        }

        void Update()
        {
            // Xử lý gói tin trên Main Thread
            server?.Update();
            client?.Update();
        }

        void OnDestroy()
        {
            StopNetwork();
        }

        void OnApplicationQuit()
        {
            StopNetwork();
        }

        // =====================================================================
        // CÁC HÀM ĐIỀU KHIỂN MẠNG CHÍNH
        // =====================================================================

        /// <summary>
        /// Khởi động Host: Vừa làm máy chủ, vừa chơi nhân vật chỉ định (0: Obama, 1: Trump)
        /// </summary>
        public bool StartHost(int hostSlot = 0)
        {
            StopNetwork();

            if (!server.Start(serverPort))
            {
                Debug.LogError("[CoopManager] Không thể khởi chạy Server cho Host!");
                return false;
            }

            CurrentRole = NetworkRole.Host;
            LocalPlayerSlot = hostSlot;

            ConfigurePlayerAuthorities(LocalPlayerSlot);

            string charName = (LocalPlayerSlot == 0) ? "Obama" : "Donald Trump";
            Debug.Log($"<color=green>[CoopManager] Đã khởi chạy chế độ HOST (Server + Nhân vật: {charName})!</color>");
            return true;
        }

        public void StartHost() => StartHost(0);

        /// <summary>
        /// Khởi động Dedicated Server (chỉ làm máy chủ, không có người chơi)
        /// </summary>
        public void StartDedicatedServer()
        {
            StopNetwork();

            if (!server.Start(serverPort)) return;

            CurrentRole = NetworkRole.DedicatedServer;
            Debug.Log("<color=green>[CoopManager] Đã khởi chạy Dedicated Server!</color>");
        }

        /// <summary>
        /// Tham gia phòng chơi: Đóng vai trò Client, kết nối tới Host
        /// </summary>
        public async System.Threading.Tasks.Task<bool> StartClientAsync(string targetIp)
        {
            StopNetwork();

            serverIp = string.IsNullOrEmpty(targetIp) ? "127.0.0.1" : targetIp.Trim();
            bool success = await client.ConnectAsync(serverIp, serverPort, playerName, preferredSlot: 1);

            if (success)
            {
                CurrentRole = NetworkRole.Client;
                Debug.Log($"<color=green>[CoopManager] Đã kết nối thành công tới Server {serverIp}:{serverPort}!</color>");
            }
            else
            {
                Debug.LogWarning($"<color=red>[CoopManager] Kết nối tới {serverIp}:{serverPort} thất bại!</color>");
                OnClientConnectFailed?.Invoke();
            }
            return success;
        }

        public async void StartClient(string targetIp)
        {
            await StartClientAsync(targetIp);
        }

        public event Action OnClientConnectFailed;

        /// <summary>
        /// Host gửi lệnh chuyển scene game cho cả 2 máy
        /// </summary>
        public void BroadcastStartGame(string sceneName = "SampleScene")
        {
            if (IsHost && server != null)
            {
                int clientSlot = (LocalPlayerSlot == 0) ? 1 : 0;
                server.Broadcast(new NetworkEnvelope(PacketType.StartGame, new StartGameData
                {
                    sceneName = sceneName,
                    hostSlot = LocalPlayerSlot,
                    clientSlot = clientSlot
                }));
                Debug.Log($"[CoopManager] Host đã gửi lệnh StartGame tới các client!");
            }
        }

        private void HandleClientStartGame(StartGameData data)
        {
            Debug.Log($"[CoopManager] Nhận lệnh StartGame từ Host! Đang vào scene '{data.sceneName}'...");
            if (data.clientSlot >= 0)
            {
                LocalPlayerSlot = data.clientSlot;
            }
            OnStartGameEvent?.Invoke(data);
            UnityEngine.SceneManagement.SceneManager.LoadScene(data.sceneName);
        }

        /// <summary>
        /// Ngắt kết nối và dừng mạng
        /// </summary>
        public void StopNetwork()
        {
            client?.Disconnect();
            server?.Stop();
            CurrentRole = NetworkRole.Offline;

            // Đặt lại quyền điều khiển cục bộ bình thường
            if (obamaSync != null) obamaSync.SetAuthority(true);
            if (trumpSync != null) trumpSync.SetAuthority(true);
            if (bossSync != null) bossSync.ApplyBossAuthority();

            if (GameUI.GameHUDManager.Instance != null)
            {
                GameUI.GameHUDManager.Instance.UpdateWeaponSkillHUD();
            }
        }

        // =====================================================================
        // TRUYỀN TẢI GÓI TIN MẠNG
        // =====================================================================

        public void SendPlayerSync(PlayerSyncData data)
        {
            if (CurrentRole == NetworkRole.Host)
            {
                data.playerId = 0;
                server.Broadcast(new NetworkEnvelope(PacketType.PlayerSync, data));
            }
            else if (CurrentRole == NetworkRole.Client)
            {
                client.SendPacket(new NetworkEnvelope(PacketType.PlayerSync, data));
            }
        }

        public void SendCombatAction(int slot, string actionName, float value, int reviveRevision = 0)
        {
            var combat = new CombatActionData
            {
                playerId = LocalPlayerSlot,
                characterSlot = slot,
                actionName = actionName,
                value = value,
                reviveRevision = reviveRevision
            };

            if (CurrentRole == NetworkRole.Host)
            {
                server.Broadcast(new NetworkEnvelope(PacketType.CombatAction, combat));
            }
            else if (CurrentRole == NetworkRole.Client)
            {
                client.SendPacket(new NetworkEnvelope(PacketType.CombatAction, combat));
            }
        }

        public void SendVehicleSync(VehicleSyncData data)
        {
            if (CurrentRole == NetworkRole.Host)
            {
                server.Broadcast(new NetworkEnvelope(PacketType.VehicleSync, data));
            }
            else if (CurrentRole == NetworkRole.Client)
            {
                client.SendPacket(new NetworkEnvelope(PacketType.VehicleSync, data));
            }
        }

        public void SendBossSync(BossSyncData data)
        {
            if (CurrentRole == NetworkRole.Host)
            {
                server.Broadcast(new NetworkEnvelope(PacketType.BossSync, data));
            }
        }

        // =====================================================================
        // XỬ LÝ GÓI TIN ĐẾN
        // =====================================================================

        private void HandleServerClientJoined(int clientId, ConnectRequestData req)
        {
            // Chỉ định slot cho Client: Ngược lại với slot của Host
            int assignedSlot = (LocalPlayerSlot == 0) ? 1 : 0;

            var accepted = new ConnectAcceptedData
            {
                assignedPlayerId = clientId,
                assignedSlot = assignedSlot,
                hostSlot = LocalPlayerSlot,
                isHost = false
            };

            server.SendToClient(clientId, new NetworkEnvelope(PacketType.ConnectAccepted, accepted));
            Debug.Log($"[CoopManager] Gửi phản hồi chấp nhận cho Client {clientId} (Slot: {assignedSlot})");
            OnServerClientJoinedEvent?.Invoke(clientId, assignedSlot);
        }

        private void HandleServerClientLeft(int clientId)
        {
            Debug.Log($"[CoopManager] Client {clientId} đã rời khỏi phiên chơi Co-op.");
            OnServerClientLeftEvent?.Invoke(clientId);
        }

        private void HandleClientConnectAccepted(ConnectAcceptedData acc)
        {
            LocalPlayerSlot = acc.assignedSlot;
            ConfigurePlayerAuthorities(LocalPlayerSlot);
            string charName = (LocalPlayerSlot == 0) ? "Obama" : "Donald Trump";
            Debug.Log($"[CoopManager] Máy chủ đã chỉ định bạn điều khiển Slot: {LocalPlayerSlot} ({charName})!");
            OnClientAcceptedEvent?.Invoke(acc);
        }

        private void HandleClientDisconnected()
        {
            CurrentRole = NetworkRole.Offline;
            OnClientDisconnectedEvent?.Invoke();
        }

        private void HandleIncomingPlayerSync(PlayerSyncData data)
        {
            // Bỏ qua gói tin phản hồi của chính mình
            if (data.characterSlot == LocalPlayerSlot && CurrentRole != NetworkRole.DedicatedServer) return;

            if (data.characterSlot == 0 && obamaSync != null)
            {
                obamaSync.ReceiveRemoteState(data);
            }
            else if (data.characterSlot == 1 && trumpSync != null)
            {
                trumpSync.ReceiveRemoteState(data);
            }
        }

        private void HandleIncomingCombatAction(CombatActionData combat)
        {
            if (combat.actionName == GameUI.TrumpTimeStop.CastAction)
            {
                if (combat.characterSlot != 1 || !trumpPlayer ||
                    !trumpPlayer.TryGetComponent<DonalTrumpController>(out var trump)) return;

                if (HasConnectedGuest && LocalPlayerSlot == 0 && GameUI.TrumpTimeStop.TryBegin(trump))
                    SendCombatAction(1, GameUI.TrumpTimeStop.CastAction, 0f);
                else if (CurrentRole == NetworkRole.Client && LocalPlayerSlot == 0)
                    GameUI.TrumpTimeStop.TryBegin(trump);
                return;
            }

            if (combat.actionName == GameUI.TeammateRevive.RequestAction)
            {
                if (HasConnectedGuest && combat.characterSlot == 1 - LocalPlayerSlot &&
                    carVehicle && carVehicle.TryGetComponent<GameUI.TeammateRevive>(out var revive))
                {
                    revive.TryRevive(combat.characterSlot, combat.reviveRevision);
                }
                return;
            }

            // 1. Đồng bộ máu người chơi gửi từ Host xuống Client
            // Chú ý: Phải xử lý TRƯỚC dòng kiểm tra LocalPlayerSlot, vì Client phải nhận được máu của chính nhân vật mình từ Host!
            if (combat.actionName.Equals("SyncPlayerHealth", System.StringComparison.OrdinalIgnoreCase))
            {
                if (!IsHost)
                {
                    GameObject targetObj = (combat.characterSlot == 0) ? obamaPlayer : trumpPlayer;
                    if (targetObj != null)
                    {
                        var hp = targetObj.GetComponent<GameUI.CharacterHealth>();
                        if (hp != null)
                        {
                            hp.ApplyHostHealth(combat.value, combat.reviveRevision);
                            Debug.Log($"<color=cyan>[CoopManager] Client nhận đồng bộ máu cho Slot {combat.characterSlot}: {combat.value}/{hp.maxHealth}</color>");
                        }
                    }
                }
                return;
            }

            // 2. Xử lý sát thương lên Boss gửi từ Client lên Host
            if (combat.actionName.Equals("DamageToBoss", System.StringComparison.OrdinalIgnoreCase))
            {
                if (IsHost && billGatesBoss != null)
                {
                    var hp = billGatesBoss.GetComponent<GameUI.CharacterHealth>();
                    if (hp != null) hp.TakeDamage(combat.value);
                }
                return;
            }

            // 3. Bỏ qua các animation đòn đánh của chính bản thân gửi về
            if (combat.characterSlot == LocalPlayerSlot && CurrentRole != NetworkRole.DedicatedServer) return;

            if (combat.characterSlot == 0 && obamaSync != null)
            {
                obamaSync.ReceiveRemoteCombat(combat);
            }
            else if (combat.characterSlot == 1 && trumpSync != null)
            {
                trumpSync.ReceiveRemoteCombat(combat);
            }
        }

        private void HandleIncomingVehicleSync(VehicleSyncData data)
        {
            if (vehicleSync != null)
            {
                vehicleSync.ReceiveRemoteState(data);
            }
        }

        private void HandleIncomingBossSync(BossSyncData data)
        {
            if (bossSync != null)
            {
                bossSync.ReceiveRemoteBossState(data);
            }
        }

        // =====================================================================
        // TỰ ĐỘNG THIẾT LẬP VÀ PHÂN QUYỀN
        // =====================================================================

        private void AutoFindSceneReferences()
        {
            // Tìm chính xác nhân vật 3D trong Scene (không lấy nhầm UI GameObject cùng tên trong Canvas!)
            obamaPlayer = Find3DPlayerObject("Obama", typeof(ObamaController));
            trumpPlayer = Find3DPlayerObject("DonalTrump", typeof(DonalTrumpController));
            
            carVehicle = GameObject.Find("Porsche");
            if (carVehicle == null) carVehicle = GameObject.Find("FINAL_MODEL_X");
            
            billGatesBoss = Find3DPlayerObject("BillGates", typeof(BillGatesAI));
        }

        private GameObject Find3DPlayerObject(string targetName, System.Type controllerType)
        {
            // 1. Tìm thông qua Controller Component (chính xác 100% là GameObject 3D của nhân vật)
            if (controllerType != null)
            {
                var comp = FindFirstObjectByType(controllerType) as MonoBehaviour;
                if (comp != null) return comp.gameObject;
            }

            // 2. Tìm trong tất cả root GameObject có layer khác UI (Layer 5)
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            foreach (var go in roots)
            {
                if (go.layer != 5 && go.name.Equals(targetName, System.StringComparison.OrdinalIgnoreCase))
                {
                    return go;
                }
            }

            // 3. Tìm theo tag
            var players = GameObject.FindGameObjectsWithTag("Player");
            foreach (var p in players)
            {
                if (p.layer != 5 && p.name.Equals(targetName, System.StringComparison.OrdinalIgnoreCase))
                {
                    return p;
                }
            }

            return null;
        }

        private GameObject FindSceneObjectIncludingInactive(string name)
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name.Equals(name, System.StringComparison.OrdinalIgnoreCase)) return root;
                var child = FindDeepChild(root.transform, name);
                if (child != null) return child.gameObject;
            }
            return GameObject.Find(name);
        }

        private Transform FindDeepChild(Transform parent, string name)
        {
            foreach (Transform c in parent)
            {
                if (c.name.Equals(name, System.StringComparison.OrdinalIgnoreCase)) return c;
                var found = FindDeepChild(c, name);
                if (found != null) return found;
            }
            return null;
        }

        private void SetupCoopComponents()
        {
            if (obamaPlayer != null)
            {
                obamaSync = obamaPlayer.GetComponent<CoopPlayerSync>();
                if (obamaSync == null) obamaSync = obamaPlayer.AddComponent<CoopPlayerSync>();
                obamaSync.characterSlot = 0;
            }

            if (trumpPlayer != null)
            {
                trumpSync = trumpPlayer.GetComponent<CoopPlayerSync>();
                if (trumpSync == null) trumpSync = trumpPlayer.AddComponent<CoopPlayerSync>();
                trumpSync.characterSlot = 1;
            }

            if (carVehicle != null)
            {
                vehicleSync = carVehicle.GetComponent<CoopVehicleSync>();
                if (vehicleSync == null) vehicleSync = carVehicle.AddComponent<CoopVehicleSync>();
            }

            if (billGatesBoss != null)
            {
                bossSync = billGatesBoss.GetComponent<CoopBossSync>();
                if (bossSync == null) bossSync = billGatesBoss.AddComponent<CoopBossSync>();
            }
        }

        private void ConfigurePlayerAuthorities(int localSlot)
        {
            // 1. Thiết lập quyền điều khiển nhân vật
            if (obamaSync != null)
            {
                obamaSync.SetAuthority(localSlot == 0);
            }

            if (trumpSync != null)
            {
                trumpSync.SetAuthority(localSlot == 1);
            }

            if (bossSync != null)
            {
                bossSync.ApplyBossAuthority();
            }

            // 2. Bật tắt Camera chính xác theo nhân vật của người chơi (tìm cả khi inactive)
            GameObject camObama = FindSceneObjectIncludingInactive("CameraObama");
            GameObject camTrump = FindSceneObjectIncludingInactive("CameraDonalTrump");

            if (camObama != null)
            {
                camObama.SetActive(localSlot == 0);
            }

            if (camTrump != null)
            {
                camTrump.SetActive(localSlot == 1);
            }

            // 3. Tự động cập nhật HUD vũ khí/kỹ năng tương ứng với người chơi
            if (GameUI.GameHUDManager.Instance != null)
            {
                GameUI.GameHUDManager.Instance.localCharacter = (localSlot == 0)
                    ? GameUI.ActiveCharacterType.Obama
                    : GameUI.ActiveCharacterType.DonalTrump;
                GameUI.GameHUDManager.Instance.UpdateWeaponSkillHUD();
            }
        }

        // =====================================================================
        // GIAO DIỆN ĐIỀU KHIỂN (ĐÃ XÓA ONGUI TAB CŨ)
        // =====================================================================

        void OnGUI()
        {
            // Đã xóa OnGUI tab theo yêu cầu người dùng!
            // Hệ thống Co-op hiện được tích hợp 100% vào Menu UI chính (Select & PhongCho).
        }
    }
}
