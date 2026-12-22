using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using CoopNetwork;

namespace GameUI
{
    /// <summary>
    /// Quản lý toàn bộ Giao diện Menu chính (Lobby):
    /// 1. Panel Select (LỰA CHỌN):
    ///    - Chọn nhân vật: Obama hoặc Donald Trump
    ///    - Tạo phòng (Host) hoặc Nhập IP vào phòng (Client)
    /// 2. Panel PhongCho (ĐANG ĐỢI):
    ///    - Hiển thị Player 1 (Chủ phòng) & Player 2 (Khách)
    ///    - Host bấm "BẮT ĐẦU" để cả 2 máy cùng chuyển vào scene game!
    /// </summary>
    public class LobbyMenuManager : MonoBehaviour
    {
        [Header("--- CÁC PANEL GIAO DIỆN CHÍNH ---")]
        public GameObject selectPanel;
        public GameObject phongChoPanel;

        [Header("--- PANEL SELECT: CHỌN NHÂN VẬT & KẾT NỐI ---")]
        public Image obamaAvatarImg;
        public Image trumpAvatarImg;
        public TMP_Text obamaTitleText;
        public TMP_Text trumpTitleText;
        public TMP_InputField ipInputField;
        public Button taoPhongBtn;
        public Button vaoBtn;
        public TMP_Text vaoBtnText;
        public TMP_Text errorNotifyText;

        [Header("--- PANEL PHÒNG CHỜ: DANH SÁCH NGƯỜI CHƠI ---")]
        public Image player1AvatarImg;
        public TMP_Text player1TitleText;
        public TMP_Text player1StatusText;
        public Image player2AvatarImg;
        public TMP_Text player2TitleText;
        public TMP_Text player2StatusText;
        public Button batDauBtn;
        public TMP_Text batDauBtnText;

        [Header("--- TÀI NGUYÊN HÌNH ẢNH (AVATAR SPRITES) ---")]
        public Sprite obamaSprite;
        public Sprite trumpSprite;

        // Trạng thái nhân vật được chọn (0 = Obama, 1 = Trump)
        private int selectedSlot = 0; 
        private bool isConnecting = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrapLobby()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name.Equals("StartScene", System.StringComparison.OrdinalIgnoreCase) || GameObject.Find("PhongCho") != null || GameObject.Find("Select") != null)
            {
                if (FindFirstObjectByType<LobbyMenuManager>() == null)
                {
                    Canvas canvas = FindFirstObjectByType<Canvas>();
                    if (canvas != null)
                    {
                        var mgr = canvas.gameObject.AddComponent<LobbyMenuManager>();
                        Debug.Log("<color=green>[LobbyMenuManager] Tự động khởi tạo LobbyMenuManager trên Canvas thành công!</color>");
                    }
                }
            }
        }

        void Awake()
        {
            AutoFindReferences();
            EnsureNetworkManagerExists();
        }

        void Start()
        {
            // Ban đầu: Bật Select, Tắt PhongCho
            if (selectPanel != null) selectPanel.SetActive(true);
            if (phongChoPanel != null) phongChoPanel.SetActive(false);

            RegisterButtonEvents();
            UpdateCharacterSelectionVisuals();

            // Đăng ký nhận sự kiện từ CoopNetworkManager
            if (CoopNetworkManager.Instance != null)
            {
                CoopNetworkManager.Instance.OnServerClientJoinedEvent += HandleServerClientJoined;
                CoopNetworkManager.Instance.OnServerClientLeftEvent += HandleServerClientLeft;
                CoopNetworkManager.Instance.OnClientAcceptedEvent += HandleClientAccepted;
                CoopNetworkManager.Instance.OnClientConnectFailed += HandleClientConnectFailed;
                CoopNetworkManager.Instance.OnStartGameEvent += HandleStartGameReceived;
            }
        }

        void OnDestroy()
        {
            if (CoopNetworkManager.Instance != null)
            {
                CoopNetworkManager.Instance.OnServerClientJoinedEvent -= HandleServerClientJoined;
                CoopNetworkManager.Instance.OnServerClientLeftEvent -= HandleServerClientLeft;
                CoopNetworkManager.Instance.OnClientAcceptedEvent -= HandleClientAccepted;
                CoopNetworkManager.Instance.OnClientConnectFailed -= HandleClientConnectFailed;
                CoopNetworkManager.Instance.OnStartGameEvent -= HandleStartGameReceived;
            }
        }

        // =====================================================================
        // 1. CHỌN NHÂN VẬT (OBAMA HOẶC TRUMP)
        // =====================================================================

        public void SelectObama()
        {
            selectedSlot = 0;
            UpdateCharacterSelectionVisuals();
            Debug.Log("<color=cyan>[Lobby] Đã chọn nhân vật: OBAMA (Công vật lý)</color>");
        }

        public void SelectTrump()
        {
            selectedSlot = 1;
            UpdateCharacterSelectionVisuals();
            Debug.Log("<color=yellow>[Lobby] Đã chọn nhân vật: DONALD TRUMP (Công phép)</color>");
        }

        private void UpdateCharacterSelectionVisuals()
        {
            // Hiệu ứng phóng to & làm sáng nhân vật được chọn
            if (obamaAvatarImg != null)
            {
                bool isChosen = (selectedSlot == 0);
                obamaAvatarImg.transform.localScale = isChosen ? Vector3.one * 1.15f : Vector3.one * 0.95f;
                obamaAvatarImg.color = isChosen ? Color.white : new Color(0.6f, 0.6f, 0.6f, 0.75f);
            }

            if (trumpAvatarImg != null)
            {
                bool isChosen = (selectedSlot == 1);
                trumpAvatarImg.transform.localScale = isChosen ? Vector3.one * 1.15f : Vector3.one * 0.95f;
                trumpAvatarImg.color = isChosen ? Color.white : new Color(0.6f, 0.6f, 0.6f, 0.75f);
            }
        }

        // =====================================================================
        // 2. TẠO PHÒNG (HOST) & VÀO PHÒNG (CLIENT)
        // =====================================================================

        public void OnClickTaoPhong()
        {
            EnsureNetworkManagerExists();

            bool success = CoopNetworkManager.Instance.StartHost(selectedSlot);
            if (!success)
            {
                ShowError("Không thể mở cổng Host! Vui lòng thử lại.");
                return;
            }

            // Chuyển sang màn hình Phòng Chờ
            selectPanel.SetActive(false);
            phongChoPanel.SetActive(true);

            // Cấu hình hiển thị tại Phòng Chờ cho Host
            Sprite hostSprite = (selectedSlot == 0) ? obamaSprite : trumpSprite;
            Sprite clientSprite = (selectedSlot == 0) ? trumpSprite : obamaSprite;

            if (player1AvatarImg != null)
            {
                player1AvatarImg.sprite = hostSprite;
                player1AvatarImg.color = Color.white;
            }
            if (player1TitleText != null) player1TitleText.text = "Player 1 (Chủ phòng)";
            if (player1StatusText != null)
            {
                player1StatusText.text = "SẴN SÀNG";
                player1StatusText.color = Color.green;
            }

            // Player 2 ban đầu chờ kết nối
            if (player2AvatarImg != null)
            {
                player2AvatarImg.sprite = clientSprite;
                player2AvatarImg.color = new Color(1f, 1f, 1f, 0.35f); // Làm mờ khi chưa có người vào
            }
            if (player2TitleText != null) player2TitleText.text = "Player 2";
            if (player2StatusText != null)
            {
                player2StatusText.text = "ĐANG ĐỢI KẾT NỐI...";
                player2StatusText.color = new Color(1f, 0.6f, 0f);
            }

            // Nút Bắt Đầu dành cho Host
            if (batDauBtn != null)
            {
                batDauBtn.interactable = true;
            }
            if (batDauBtnText != null)
            {
                batDauBtnText.text = "BẮT ĐẦU";
            }

            Debug.Log($"<color=green>[Lobby] Tạo phòng thành công! Host chọn: {(selectedSlot == 0 ? "Obama" : "Trump")}</color>");
        }

        public async void OnClickVaoPhong()
        {
            if (isConnecting) return;

            EnsureNetworkManagerExists();

            string ip = (ipInputField != null && !string.IsNullOrWhiteSpace(ipInputField.text)) 
                ? ipInputField.text.Trim() 
                : "127.0.0.1";

            isConnecting = true;
            if (vaoBtnText != null) vaoBtnText.text = "...";
            if (vaoBtn != null) vaoBtn.interactable = false;

            Debug.Log($"[Lobby] Đang kết nối tới Host IP: {ip}...");
            bool success = await CoopNetworkManager.Instance.StartClientAsync(ip);

            isConnecting = false;
            if (vaoBtn != null) vaoBtn.interactable = true;
            if (vaoBtnText != null) vaoBtnText.text = "Vào";

            if (!success)
            {
                ShowError($"Kết nối thất bại tới {ip}!\nVui lòng kiểm tra lại địa chỉ IP.");
            }
        }

        // =====================================================================
        // 3. XỬ LÝ SỰ KIỆN MẠNG TRONG PHÒNG CHỜ
        // =====================================================================

        /// <summary>
        /// Phía Host: Khi có Client kết nối vào phòng thành công
        /// </summary>
        private void HandleServerClientJoined(int clientId, int clientAssignedSlot)
        {
            // Sáng đèn Player 2
            if (player2AvatarImg != null)
            {
                player2AvatarImg.color = Color.white;
            }
            if (player2StatusText != null)
            {
                player2StatusText.text = "SẴN SÀNG";
                player2StatusText.color = Color.green;
            }
            Debug.Log($"<color=green>[Lobby] Người chơi thứ 2 đã tham gia phòng (Slot {clientAssignedSlot})!</color>");
        }

        private void HandleServerClientLeft(int clientId)
        {
            if (player2AvatarImg != null)
            {
                player2AvatarImg.color = new Color(1f, 1f, 1f, 0.35f);
            }
            if (player2StatusText != null)
            {
                player2StatusText.text = "ĐANG ĐỢI KẾT NỐI...";
                player2StatusText.color = new Color(1f, 0.6f, 0f);
            }
            Debug.Log("<color=orange>[Lobby] Người chơi thứ 2 đã thoát khỏi phòng.</color>");
        }

        /// <summary>
        /// Phía Client: Khi Host chấp nhận kết nối và gửi slot nhân vật còn lại
        /// </summary>
        private void HandleClientAccepted(ConnectAcceptedData acc)
        {
            selectPanel.SetActive(false);
            phongChoPanel.SetActive(true);

            int clientSlot = acc.assignedSlot;
            int hostSlot = acc.hostSlot;

            Sprite hostSprite = (hostSlot == 0) ? obamaSprite : trumpSprite;
            Sprite clientSprite = (clientSlot == 0) ? obamaSprite : trumpSprite;

            // Player 1: Chủ phòng
            if (player1AvatarImg != null)
            {
                player1AvatarImg.sprite = hostSprite;
                player1AvatarImg.color = Color.white;
            }
            if (player1TitleText != null) player1TitleText.text = "Player 1 (Chủ phòng)";
            if (player1StatusText != null)
            {
                player1StatusText.text = "SẴN SÀNG";
                player1StatusText.color = Color.green;
            }

            // Player 2: Bạn (buộc phải chơi nhân vật còn lại)
            if (player2AvatarImg != null)
            {
                player2AvatarImg.sprite = clientSprite;
                player2AvatarImg.color = Color.white;
            }
            if (player2TitleText != null) player2TitleText.text = $"Player 2 (Bạn: {(clientSlot == 0 ? "Obama" : "Trump")})";
            if (player2StatusText != null)
            {
                player2StatusText.text = "SẴN SÀNG";
                player2StatusText.color = Color.green;
            }

            // Phía Client: Khóa nút Bắt đầu (chờ Host ấn)
            if (batDauBtn != null)
            {
                batDauBtn.interactable = false;
            }
            if (batDauBtnText != null)
            {
                batDauBtnText.text = "CHỜ CHỦ PHÒNG BẮT ĐẦU...";
            }

            Debug.Log($"<color=green>[Lobby] Đã vào phòng thành công! Bạn nhận nhân vật: {(clientSlot == 0 ? "Obama" : "Trump")}</color>");
        }

        private void HandleClientConnectFailed()
        {
            ShowError("Không tìm thấy phòng chơi tại địa chỉ IP này.");
        }

        // =====================================================================
        // 4. BẮT ĐẦU GAME VÀ CHUYỂN VÀO SCENE GAME (SAMPLESCENE)
        // =====================================================================

        public void OnClickBatDau()
        {
            if (CoopNetworkManager.Instance == null) return;

            if (CoopNetworkManager.Instance.IsHost)
            {
                // Host gửi tín hiệu StartGame tới Client
                CoopNetworkManager.Instance.BroadcastStartGame("SampleScene");

                Debug.Log("<color=green>[Lobby] Chủ phòng bấm Bắt Đầu! Đang vào game...</color>");
                SceneManager.LoadScene("SampleScene");
            }
            else if (CoopNetworkManager.Instance.CurrentRole == NetworkRole.Offline)
            {
                // Nếu chơi Offline đơn lẻ
                SceneManager.LoadScene("SampleScene");
            }
        }

        private void HandleStartGameReceived(StartGameData data)
        {
            Debug.Log($"<color=green>[Lobby] Nhận lệnh Bắt đầu từ Host! Đang vào Scene '{data.sceneName}'...</color>");
        }

        private void ShowError(string msg)
        {
            if (errorNotifyText != null)
            {
                errorNotifyText.text = msg;
                errorNotifyText.gameObject.SetActive(true);
                StopAllCoroutines();
                StartCoroutine(HideErrorRoutine(4f));
            }
            else
            {
                Debug.LogWarning($"[Lobby Error] {msg}");
            }
        }

        private IEnumerator HideErrorRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (errorNotifyText != null) errorNotifyText.gameObject.SetActive(false);
        }

        // =====================================================================
        // 5. TỰ ĐỘNG KẾT NỐI CÁC BUTTON VÀ THAM CHIẾU HIERARCHY
        // =====================================================================

        private void RegisterButtonEvents()
        {
            // Nút Tạo phòng & Vào phòng
            if (taoPhongBtn != null)
            {
                taoPhongBtn.onClick.RemoveAllListeners();
                taoPhongBtn.onClick.AddListener(OnClickTaoPhong);
            }

            if (vaoBtn != null)
            {
                vaoBtn.onClick.RemoveAllListeners();
                vaoBtn.onClick.AddListener(OnClickVaoPhong);
            }

            // Nút Bắt đầu
            if (batDauBtn != null)
            {
                batDauBtn.onClick.RemoveAllListeners();
                batDauBtn.onClick.AddListener(OnClickBatDau);
            }

            // Gắn Button cho Avatar Obama & Trump trong panel Select để click chọn
            if (obamaAvatarImg != null)
            {
                obamaAvatarImg.raycastTarget = true;
                Button btn = obamaAvatarImg.GetComponent<Button>() ?? obamaAvatarImg.gameObject.AddComponent<Button>();
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(SelectObama);
            }

            if (trumpAvatarImg != null)
            {
                trumpAvatarImg.raycastTarget = true;
                Button btn = trumpAvatarImg.GetComponent<Button>() ?? trumpAvatarImg.gameObject.AddComponent<Button>();
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(SelectTrump);
            }

            // Bấm vào tiêu đề text cũng chọn
            if (obamaTitleText != null)
            {
                obamaTitleText.raycastTarget = true;
                Button btn = obamaTitleText.GetComponent<Button>() ?? obamaTitleText.gameObject.AddComponent<Button>();
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(SelectObama);
            }

            if (trumpTitleText != null)
            {
                trumpTitleText.raycastTarget = true;
                Button btn = trumpTitleText.GetComponent<Button>() ?? trumpTitleText.gameObject.AddComponent<Button>();
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(SelectTrump);
            }
        }

        private void EnsureNetworkManagerExists()
        {
            if (CoopNetworkManager.Instance == null)
            {
                GameObject netObj = new GameObject("NetworkManager");
                netObj.AddComponent<CoopNetworkManager>();
                Debug.Log("[Lobby] Đã tự động tạo NetworkManager cho StartScene!");
            }
        }

        public void AutoFindReferences()
        {
            Canvas canvas = GetComponent<Canvas>() ?? FindFirstObjectByType<Canvas>();
            if (canvas == null) return;

            Transform cTrans = canvas.transform;

            // 1. Tìm Panels
            if (selectPanel == null)
            {
                Transform t = FindDeep(cTrans, "Select");
                if (t != null) selectPanel = t.gameObject;
            }

            if (phongChoPanel == null)
            {
                Transform t = FindDeep(cTrans, "PhongCho");
                if (t != null) phongChoPanel = t.gameObject;
            }

            // 2. Tìm trong Select Panel
            if (selectPanel != null)
            {
                Transform sTrans = selectPanel.transform;

                // Nút Tạo phòng
                if (taoPhongBtn == null)
                {
                    foreach (var btn in sTrans.GetComponentsInChildren<Button>(true))
                    {
                        var tmp = btn.GetComponentInChildren<TMP_Text>();
                        if (tmp != null && (tmp.text.Contains("TẠO") || tmp.text.Contains("T\u1EA0O")))
                        {
                            taoPhongBtn = btn;
                            break;
                        }
                    }
                }

                // Nút Vào
                if (vaoBtn == null)
                {
                    foreach (var btn in sTrans.GetComponentsInChildren<Button>(true))
                    {
                        var tmp = btn.GetComponentInChildren<TMP_Text>();
                        if (tmp != null && (tmp.text.Contains("Vào") || tmp.text.Contains("V\xE0o")))
                        {
                            vaoBtn = btn;
                            vaoBtnText = tmp;
                            break;
                        }
                    }
                }

                // InputField IP
                if (ipInputField == null)
                {
                    ipInputField = sTrans.GetComponentInChildren<TMP_InputField>(true);
                }

                // Avatar Obama & Trump
                Image[] allImgs = sTrans.GetComponentsInChildren<Image>(true);
                foreach (var img in allImgs)
                {
                    if (img.sprite != null)
                    {
                        string sName = img.sprite.name.ToLower();
                        if (sName.Contains("obama") && obamaAvatarImg == null)
                        {
                            obamaAvatarImg = img;
                            if (obamaSprite == null) obamaSprite = img.sprite;
                        }
                        else if (sName.Contains("trump") && trumpAvatarImg == null)
                        {
                            trumpAvatarImg = img;
                            if (trumpSprite == null) trumpSprite = img.sprite;
                        }
                    }
                }

                // Text Tiêu đề Obama / Trump
                TMP_Text[] allTexts = sTrans.GetComponentsInChildren<TMP_Text>(true);
                foreach (var txt in allTexts)
                {
                    string t = txt.text.ToLower();
                    if ((t.Contains("onana") || t.Contains("obama")) && obamaTitleText == null) obamaTitleText = txt;
                    else if ((t.Contains("rtump") || t.Contains("trump")) && trumpTitleText == null) trumpTitleText = txt;
                }
            }

            // 3. Tìm trong PhongCho Panel
            if (phongChoPanel != null)
            {
                Transform pTrans = phongChoPanel.transform;

                // Nút Bắt đầu
                if (batDauBtn == null)
                {
                    foreach (var btn in pTrans.GetComponentsInChildren<Button>(true))
                    {
                        var tmp = btn.GetComponentInChildren<TMP_Text>();
                        if (tmp != null && (tmp.text.Contains("BẮT") || tmp.text.Contains("B\u1EAET")))
                        {
                            batDauBtn = btn;
                            batDauBtnText = tmp;
                            break;
                        }
                    }
                }

                // Avatars trong PhongCho
                Image[] allImgs = pTrans.GetComponentsInChildren<Image>(true);
                foreach (var img in allImgs)
                {
                    if (img.sprite != null)
                    {
                        string sName = img.sprite.name.ToLower();
                        if (sName.Contains("obama") && player1AvatarImg == null) player1AvatarImg = img;
                        else if (sName.Contains("trump") && player2AvatarImg == null) player2AvatarImg = img;
                    }
                }

                // Texts trong PhongCho
                TMP_Text[] allTexts = pTrans.GetComponentsInChildren<TMP_Text>(true);
                foreach (var txt in allTexts)
                {
                    string t = txt.text;
                    if (t.Contains("Player 1") && player1TitleText == null) player1TitleText = txt;
                    else if (t.Contains("Player 2") && player2TitleText == null) player2TitleText = txt;
                    else if (t.Equals("Ready", System.StringComparison.OrdinalIgnoreCase))
                    {
                        if (player1StatusText == null) player1StatusText = txt;
                        else if (player2StatusText == null) player2StatusText = txt;
                    }
                }
            }
        }

        private Transform FindDeep(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name.Trim().Equals(name, System.StringComparison.OrdinalIgnoreCase)) return child;
                Transform f = FindDeep(child, name);
                if (f != null) return f;
            }
            return null;
        }
    }
}
