using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace GameUI
{
    public enum ActiveCharacterType
    {
        Obama,
        DonalTrump
    }

    /// <summary>
    /// Quản lý toàn bộ Giao diện (HUD Canvas) trong game:
    /// - Quản lý thanh máu (HP) Obama, Donald Trump và Boss Bill Gates.
    /// - Hiển thị vũ khí & kỹ năng riêng cho Obama (Gậy + Wifi) hoặc Trump (Báo + Thuế).
    /// - Dùng chung các phần còn lại (Máu đồng đội, máu Boss, Ping, thông báo xe).
    /// - Phím Shift để bật/tắt toàn bộ Canvas.
    /// - Thông báo "Nhấn F để lên xe" nhấp nháy khi đủ khoảng cách.
    /// </summary>
    public class GameHUDManager : MonoBehaviour
    {
        public static GameHUDManager Instance { get; private set; }

        [Header("--- CANVAS CHÍNH ---")]
        [Tooltip("Kéo Canvas vào đây (nếu trống script sẽ tự tìm Canvas trong Scene)")]
        public Canvas canvasRoot;
        public KeyCode toggleCanvasKey = KeyCode.LeftShift;
        public KeyCode toggleCanvasKeyAlt = KeyCode.RightShift;
        [Tooltip("Nếu đang nhấn các phím di chuyển (WASD) thì không ẩn/hiện Canvas để tránh nhầm với nút chạy nhanh (Sprint)")]
        public bool ignoreToggleWhenMoving = true;
        private bool isCanvasVisible = true;

        [Header("--- CHỌN NHÂN VẬT ĐANG ĐIỀU KHIỂN (OFFLINE) ---")]
        [Tooltip("Trong Co-op mạng sẽ tự động nhận diện theo Slot. Trong Offline có thể chọn thủ công tại đây.")]
        public ActiveCharacterType localCharacter = ActiveCharacterType.Obama;

        [Header("--- THANH MÁU (HEALTH BARS - FILLED IMAGE) ---")]
        [Tooltip("Kéo object HP_Fill_Obama vào đây (tự động sửa nếu lỡ kéo nhầm khung Background)")]
        public Image hpFillObama;
        [Tooltip("Kéo object HP_Fill_Trump vào đây (tự động sửa nếu lỡ kéo nhầm khung Background)")]
        public Image hpFillTrump;
        [Tooltip("Kéo object HP_Fill_BillGate vào đây (tự động sửa nếu lỡ kéo nhầm khung Background)")]
        public Image hpFillBillGate;
        [Tooltip("Tốc độ chuyển động mượt của thanh máu")]
        public float hpFillLerpSpeed = 4f;

        [Header("--- THÔNG SỐ MÁU KHỞI TẠO ---")]
        public float playerMaxHealth = 150f;
        public float bossMaxHealth = 480f;

        private float targetFillObama = 1f;
        private float targetFillTrump = 1f;
        private float targetFillBillGate = 1f;

        [Header("--- VŨ KHÍ & KỸ NĂNG RIÊNG (HUD SLOTS) ---")]
        [Tooltip("Slot Vũ khí của Obama (Gậy bóng chày)")]
        public GameObject obamaVuKhi;
        [Tooltip("Slot Kỹ năng của Obama (Wifi)")]
        public GameObject obamaSkill;

        [Tooltip("Slot Vũ khí của Trump (Báo giấy)")]
        public GameObject trumpVuKhi;
        [Tooltip("Slot Kỹ năng của Trump (Hàng rào thuế)")]
        public GameObject trumpSkill;

        [Header("--- THÔNG BÁO LÊN XE (NHẤP NHÁY) ---")]
        [Tooltip("GameObject 'ThôngBáoXe' hiển thị chữ 'Nhấn F để lên xe'")]
        public GameObject thongBaoXe;
        [Tooltip("Xe Porsche trong Scene")]
        public Transform carTransform;
        [Tooltip("Khoảng cách tối đa để hiện thông báo lên xe (m)")]
        public float carInteractDistance = 4.5f;
        [Tooltip("Tốc độ nhấp nháy")]
        public float blinkSpeed = 4f;
        [Tooltip("Độ mờ tối thiểu lúc nhấp nháy")]
        public float minBlinkAlpha = 0.15f;

        private CanvasGroup thongBaoCanvasGroup;
        private Transform localPlayerTransform;
        private CarEnterExit carEnterExit;

        [Header("--- HIỆN BOSS THEO CỰ LY (PROXIMITY BOSS HUD) ---")]
        [Tooltip("Bật chế độ chỉ hiện Avatar, Máu và Tên Boss khi người chơi vào cự ly gần")]
        public bool showBossHudOnlyInRange = true;

        [Tooltip("Cự ly phát hiện để hiện Avatar, Máu và Tên Boss (mét)")]
        public float bossHudShowDistance = 20f;

        [Tooltip("Thời gian tiếp tục hiện HUD khi Boss vừa bị trúng đòn (giây)")]
        public float bossShowAfterDamageDuration = 6f;

        [Tooltip("Tốc độ hiện dần / mờ dần của giao diện Boss")]
        public float bossHudFadeSpeed = 4f;

        [Tooltip("GameObject gốc chứa toàn bộ UI của Boss (mặc định tự tìm 'BillGate' trong Canvas)")]
        public GameObject bossUIRoot;

        private CanvasGroup bossCanvasGroup;
        private Transform bossTransform;
        private float lastBossDamageTime = -10f;

        [Header("--- PHÍM TEST MÁU NHANH (DEBUG HOTKEYS) ---")]
        public bool enableDebugHotkeys = true;

        private CharacterHealth obamaHealth;
        private CharacterHealth trumpHealth;
        private CharacterHealth billGateHealth;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            AutoFindReferences();
        }

        void Start()
        {
            SetupCharacterHealthComponents();
            UpdateWeaponSkillHUD();
        }

        void Update()
        {
            HandleCanvasToggleInput();
            HandleCarNotificationBlink();
            HandleBossProximityHUD();
            UpdateSmoothHealthBars();

            if (enableDebugHotkeys)
            {
                HandleDebugHotkeys();
            }
        }

        // =====================================================================
        // 1. TỰ ĐỘNG TÌM KIẾM TOÀN BỘ ĐỐI TƯỢNG TRONG CANVAS VÀ SCENE
        // =====================================================================
        public void AutoFindReferences()
        {
            // 1. Tìm Canvas chính
            if (canvasRoot == null)
            {
                canvasRoot = GetComponent<Canvas>();
                if (canvasRoot == null) canvasRoot = FindFirstObjectByType<Canvas>();
            }

            if (canvasRoot != null)
            {
                // Tìm ThôngBáoXe
                if (thongBaoXe == null)
                {
                    Transform t = FindDeepChild(canvasRoot.transform, "ThôngBáoXe");
                    if (t == null) t = FindDeepChild(canvasRoot.transform, "Th\xF4ngB\xE1oXe");
                    if (t == null) t = FindDeepChild(canvasRoot.transform, "ThongBaoXe");
                    if (t != null) thongBaoXe = t.gameObject;
                }

                // Cài đặt CanvasGroup cho ThôngBáoXe để nhấp nháy mượt
                if (thongBaoXe != null)
                {
                    thongBaoCanvasGroup = thongBaoXe.GetComponent<CanvasGroup>();
                    if (thongBaoCanvasGroup == null)
                    {
                        thongBaoCanvasGroup = thongBaoXe.AddComponent<CanvasGroup>();
                    }
                    thongBaoXe.SetActive(false); // Ban đầu ẩn đi
                }

                // Tìm và tự động sửa thanh máu HP Fill (nếu lỡ kéo nhầm Khung Background)
                FixAndFindHpFill(ref hpFillObama, "HP_Fill_Obama");
                FixAndFindHpFill(ref hpFillTrump, "HP_Fill_Trump");
                FixAndFindHpFill(ref hpFillBillGate, "HP_Fill_BillGate");

                // Tìm GameObject gốc của UI Boss Bill Gates (chứa Avatar, Thanh máu và Tên Boss)
                if (bossUIRoot == null)
                {
                    Transform t = FindDeepChild(canvasRoot.transform, "BillGate");
                    if (t == null) t = FindDeepChild(canvasRoot.transform, "BillGates");
                    if (t != null) bossUIRoot = t.gameObject;
                }

                if (bossUIRoot != null)
                {
                    bossCanvasGroup = bossUIRoot.GetComponent<CanvasGroup>();
                    if (bossCanvasGroup == null)
                    {
                        bossCanvasGroup = bossUIRoot.AddComponent<CanvasGroup>();
                    }
                }

                // Tìm Slots Vũ khí & Kỹ năng của Obama
                Transform obamaUI = FindDeepChild(canvasRoot.transform, "Obama");
                if (obamaUI != null)
                {
                    if (obamaVuKhi == null)
                    {
                        Transform t = FindChildByFuzzyName(obamaUI, "vukhi");
                        if (t != null) obamaVuKhi = t.gameObject;
                    }
                    if (obamaSkill == null)
                    {
                        Transform t = FindChildByFuzzyName(obamaUI, "skillspecial");
                        if (t != null) obamaSkill = t.gameObject;
                    }
                }

                // Tìm Slots Vũ khí & Kỹ năng của Trump
                Transform trumpUI = FindDeepChild(canvasRoot.transform, "DonalTrump");
                if (trumpUI != null)
                {
                    if (trumpVuKhi == null)
                    {
                        Transform t = FindChildByFuzzyName(trumpUI, "vukhi");
                        if (t != null) trumpVuKhi = t.gameObject;
                    }
                    if (trumpSkill == null)
                    {
                        Transform t = FindChildByFuzzyName(trumpUI, "skillspecial");
                        if (t != null) trumpSkill = t.gameObject;
                    }
                }
            }

            // 2. Tìm Xe Porsche
            if (carTransform == null)
            {
                GameObject car = GameObject.Find("Porsche");
                if (car == null) car = GameObject.Find("FINAL_MODEL_X");
                if (car != null)
                {
                    carTransform = car.transform;
                }
            }
            if (carTransform != null) carEnterExit = carTransform.GetComponent<CarEnterExit>();
        }

        private void FixAndFindHpFill(ref Image img, string fillName)
        {
            // Kiểm tra xem img có bị null hoặc lỡ kéo nhầm Khung Background (có chữ BG hoặc Type != Filled)
            bool isWrongObject = (img != null) && (img.gameObject.name.ToLower().Contains("bg") || img.type != Image.Type.Filled);

            if (img == null || isWrongObject)
            {
                // 1. Thử tìm trong con của cái vừa kéo vào
                if (img != null)
                {
                    foreach (Transform child in img.transform)
                    {
                        Image childImg = child.GetComponent<Image>();
                        if (childImg != null && (childImg.type == Image.Type.Filled || child.name.ToLower().Contains("fill")))
                        {
                            img = childImg;
                            break;
                        }
                    }
                }

                // 2. Nếu vẫn chưa đúng, tìm thẳng từ Canvas
                if (img == null || img.type != Image.Type.Filled)
                {
                    Transform t = FindDeepChild(canvasRoot.transform, fillName);
                    if (t != null)
                    {
                        Image foundImg = t.GetComponent<Image>();
                        if (foundImg != null) img = foundImg;
                    }
                }
            }

            // Đảm bảo Image luôn ở chế độ Filled Horizontal
            if (img != null)
            {
                img.type = Image.Type.Filled;
                img.fillMethod = Image.FillMethod.Horizontal;
                img.fillOrigin = (int)Image.OriginHorizontal.Left;
            }
        }

        // =====================================================================
        // 2. TỰ ĐỘNG GẮN VÀ KẾT NỐI MÁU (CHARACTER HEALTH)
        // =====================================================================
        private GameObject Find3DPlayer(string targetName, System.Type controllerType)
        {
            if (controllerType != null)
            {
                var comp = FindFirstObjectByType(controllerType) as MonoBehaviour;
                if (comp != null) return comp.gameObject;
            }

            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go.layer != 5 && go.name.Equals(targetName, System.StringComparison.OrdinalIgnoreCase))
                {
                    return go;
                }
            }

            var tagged = GameObject.FindGameObjectsWithTag("Player");
            foreach (var p in tagged)
            {
                if (p.layer != 5 && p.name.Equals(targetName, System.StringComparison.OrdinalIgnoreCase))
                {
                    return p;
                }
            }

            return GameObject.Find(targetName);
        }

        private void SetupCharacterHealthComponents()
        {
            // Đảm bảo các Image Fill đã được sửa đúng trước
            FixAndFindHpFill(ref hpFillObama, "HP_Fill_Obama");
            FixAndFindHpFill(ref hpFillTrump, "HP_Fill_Trump");
            FixAndFindHpFill(ref hpFillBillGate, "HP_Fill_BillGate");

            // Obama (tìm chính xác GameObject 3D của Obama)
            GameObject obamaObj = Find3DPlayer("Obama", typeof(ObamaController));
            if (obamaObj != null)
            {
                obamaHealth = obamaObj.GetComponent<CharacterHealth>();
                if (obamaHealth == null)
                {
                    obamaHealth = obamaObj.AddComponent<CharacterHealth>();
                    obamaHealth.characterId = "Obama";
                    obamaHealth.maxHealth = playerMaxHealth;
                    obamaHealth.currentHealth = playerMaxHealth;
                }
                if (obamaObj.GetComponent<CombatDamageHelper>() == null)
                {
                    obamaObj.AddComponent<CombatDamageHelper>();
                }
            }

            // Donald Trump (tìm chính xác GameObject 3D của Trump)
            GameObject trumpObj = Find3DPlayer("DonalTrump", typeof(DonalTrumpController));
            if (trumpObj != null)
            {
                trumpHealth = trumpObj.GetComponent<CharacterHealth>();
                if (trumpHealth == null)
                {
                    trumpHealth = trumpObj.AddComponent<CharacterHealth>();
                    trumpHealth.characterId = "DonalTrump";
                    trumpHealth.maxHealth = playerMaxHealth;
                    trumpHealth.currentHealth = playerMaxHealth;
                }
                if (trumpObj.GetComponent<CombatDamageHelper>() == null)
                {
                    trumpObj.AddComponent<CombatDamageHelper>();
                }
            }

            // Bill Gates Boss
            GameObject billGatesObj = Find3DPlayer("BillGates", typeof(BillGatesAI));
            if (billGatesObj != null)
            {
                billGateHealth = billGatesObj.GetComponent<CharacterHealth>();
                if (billGateHealth == null)
                {
                    billGateHealth = billGatesObj.AddComponent<CharacterHealth>();
                    billGateHealth.characterId = "BillGates";
                    billGateHealth.maxHealth = bossMaxHealth;
                    billGateHealth.currentHealth = bossMaxHealth;
                }
                else
                {
                    billGateHealth.maxHealth = bossMaxHealth;
                }
                if (billGatesObj.GetComponent<CombatDamageHelper>() == null)
                {
                    billGatesObj.AddComponent<CombatDamageHelper>();
                }
            }
        }

        // =====================================================================
        // 3. XỬ LÝ PHÍM SHIFT ĐỂ BẬT/TẮT TOÀN BỘ CANVAS
        // =====================================================================
        private void HandleCanvasToggleInput()
        {
            if (Input.GetKeyDown(toggleCanvasKey) || Input.GetKeyDown(toggleCanvasKeyAlt))
            {
                // Nếu đang nhấn WASD để chạy nhanh thì bỏ qua không ẩn UI
                if (ignoreToggleWhenMoving)
                {
                    bool isMoving = Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.1f ||
                                    Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.1f;
                    if (isMoving && Input.GetKeyDown(KeyCode.LeftShift))
                    {
                        return; // Người chơi đang chạy nước rút (Sprint)
                    }
                }

                ToggleCanvas();
            }
        }

        public void ToggleCanvas()
        {
            SetCanvasVisible(!isCanvasVisible);
            Debug.Log($"<color=cyan>[GameHUD] Canvas đã {(isCanvasVisible ? "BẬT" : "ẨN")}</color>");
        }

        public void ShowForOnFootPlayer(int slot)
        {
            gameObject.SetActive(true);
            SetCanvasVisible(true);
            SetLocalCharacter(slot == 0 ? ActiveCharacterType.Obama : ActiveCharacterType.DonalTrump);
            HandleCarNotificationBlink();
        }

        private void SetCanvasVisible(bool visible)
        {
            isCanvasVisible = visible;
            if (canvasRoot != null) canvasRoot.enabled = visible;
        }

        // =====================================================================
        // 4. HIỂN THỊ VŨ KHÍ & KỸ NĂNG THEO TỪNG NHÂN VẬT
        // =====================================================================
        public void UpdateWeaponSkillHUD()
        {
            // Xác định nhân vật địa phương
            bool isObama = IsLocalPlayerObama();

            // Nếu là Obama: Hiện Gậy bóng chày + Wifi, Ẩn Báo + Thuế
            if (obamaVuKhi != null) obamaVuKhi.SetActive(isObama);
            if (obamaSkill != null) obamaSkill.SetActive(isObama);

            // Nếu là Trump: Hiện Báo + Thuế, Ẩn Gậy + Wifi
            if (trumpVuKhi != null) trumpVuKhi.SetActive(!isObama);
            if (trumpSkill != null) trumpSkill.SetActive(!isObama);

            // Lưu ý: Các phần còn lại (HP_Bar_Obama_BG, HP_Bar_Trump_BG, BillGate, Ping, ThôngBáoXe)
            // VẪN GIỮ NGUYÊN ACTIVE để hiển thị dùng chung cho cả 2 người!
        }

        public bool IsLocalPlayerObama()
        {
            // Nếu đang trong phòng Co-op mạng
            if (CoopNetwork.CoopNetworkManager.Instance != null &&
                CoopNetwork.CoopNetworkManager.Instance.CurrentRole != CoopNetwork.NetworkRole.Offline)
            {
                return CoopNetwork.CoopNetworkManager.Instance.LocalPlayerSlot == 0;
            }

            // Nếu chơi Offline
            return localCharacter == ActiveCharacterType.Obama;
        }

        /// <summary>
        /// Đổi nhân vật hiển thị (dùng khi test Offline)
        /// </summary>
        public void SetLocalCharacter(ActiveCharacterType character)
        {
            localCharacter = character;
            UpdateWeaponSkillHUD();
        }

        // =====================================================================
        // 5. THÔNG BÁO LÊN XE: KIỂM TRA KHOẢNG CÁCH & NHẤP NHÁY
        // =====================================================================
        private void HandleCarNotificationBlink()
        {
            if (thongBaoXe == null || carTransform == null) return;

            // Xác định vị trí người chơi địa phương
            UpdateLocalPlayerTransform();

            if (localPlayerTransform == null)
            {
                if (thongBaoXe.activeSelf) thongBaoXe.SetActive(false);
                return;
            }

            // Kiểm tra xem người chơi này có đang ở trong xe không
            bool isPlayerInCar = false;
            if (carEnterExit != null && carEnterExit.players != null)
            {
                int slot = IsLocalPlayerObama() ? 0 : 1;
                if (slot >= 0 && slot < carEnterExit.players.Length)
                {
                    isPlayerInCar = carEnterExit.players[slot].isInCar;
                }
            }

            // Nếu nhân vật bị ẩn (đang trong xe), không hiện thông báo
            if (!localPlayerTransform.gameObject.activeInHierarchy)
            {
                isPlayerInCar = true;
            }

            float dist = Vector3.Distance(localPlayerTransform.position, carTransform.position);

            // Đủ khoảng cách và chưa lên xe -> Hiện thông báo và NHẤP NHÁY
            float distanceLimit = carEnterExit != null ? carEnterExit.interactDistance : carInteractDistance;
            if (dist <= distanceLimit && !isPlayerInCar)
            {
                if (!thongBaoXe.activeSelf)
                {
                    thongBaoXe.SetActive(true);
                }

                // Hiệu ứng nhấp nháy phát sáng (Pulse alpha)
                float pingPong = Mathf.PingPong(Time.time * blinkSpeed, 1f);
                float alpha = Mathf.Lerp(minBlinkAlpha, 1f, pingPong);

                if (thongBaoCanvasGroup != null)
                {
                    thongBaoCanvasGroup.alpha = alpha;
                }
            }
            else
            {
                if (thongBaoXe.activeSelf)
                {
                    thongBaoXe.SetActive(false);
                }
            }
        }

        private void UpdateLocalPlayerTransform()
        {
            if (IsLocalPlayerObama())
            {
                if (localPlayerTransform == null || localPlayerTransform.name != "Obama")
                {
                    GameObject p = GameObject.Find("Obama");
                    if (p != null) localPlayerTransform = p.transform;
                }
            }
            else
            {
                if (localPlayerTransform == null || localPlayerTransform.name != "DonalTrump")
                {
                    GameObject p = GameObject.Find("DonalTrump");
                    if (p != null) localPlayerTransform = p.transform;
                }
            }
        }

        // =====================================================================
        // 6. KIỂM TRA CỰ LY ĐỂ HIỆN AVATAR, MÁU VÀ TÊN BOSS BILL GATES
        // =====================================================================
        private void HandleBossProximityHUD()
        {
            if (bossUIRoot == null) return;

            // Nếu người dùng tắt tính năng này trong Inspector -> Luôn hiện toàn bộ
            if (!showBossHudOnlyInRange)
            {
                if (bossCanvasGroup != null) bossCanvasGroup.alpha = 1f;
                if (!bossUIRoot.activeSelf) bossUIRoot.SetActive(true);
                return;
            }

            // 1. Tìm Transform của Boss nếu chưa có
            if (bossTransform == null)
            {
                if (billGateHealth != null)
                {
                    bossTransform = billGateHealth.transform;
                }
                else
                {
                    GameObject bossObj = GameObject.Find("BillGates");
                    if (bossObj != null) bossTransform = bossObj.transform;
                }
            }

            if (bossTransform == null)
            {
                if (bossCanvasGroup != null) bossCanvasGroup.alpha = 0f;
                else if (bossUIRoot.activeSelf) bossUIRoot.SetActive(false);
                return;
            }

            // 2. Xác định vị trí người chơi hiện tại (kể cả khi đang lái xe)
            Vector3 playerPos = Vector3.zero;
            bool foundPlayer = false;

            UpdateLocalPlayerTransform();

            // Nếu người chơi đang trong xe Porsche -> Lấy vị trí của xe
            if (carEnterExit != null && carTransform != null && carEnterExit.players != null)
            {
                int slot = IsLocalPlayerObama() ? 0 : 1;
                if (slot >= 0 && slot < carEnterExit.players.Length && carEnterExit.players[slot].isInCar)
                {
                    playerPos = carTransform.position;
                    foundPlayer = true;
                }
            }

            if (!foundPlayer && localPlayerTransform != null && localPlayerTransform.gameObject.activeInHierarchy)
            {
                playerPos = localPlayerTransform.position;
                foundPlayer = true;
            }

            // Dự phòng nếu chưa có localPlayer: Quét tìm Obama hoặc Trump
            if (!foundPlayer)
            {
                GameObject obama = GameObject.Find("Obama");
                GameObject trump = GameObject.Find("DonalTrump");
                float minD = float.MaxValue;

                if (obama != null && obama.activeInHierarchy)
                {
                    float d = Vector3.Distance(obama.transform.position, bossTransform.position);
                    if (d < minD) { minD = d; playerPos = obama.transform.position; foundPlayer = true; }
                }
                if (trump != null && trump.activeInHierarchy)
                {
                    float d = Vector3.Distance(trump.transform.position, bossTransform.position);
                    if (d < minD) { minD = d; playerPos = trump.transform.position; foundPlayer = true; }
                }
            }

            if (!foundPlayer) return;

            // 3. Tính khoảng cách tới Boss
            float distToBoss = Vector3.Distance(playerPos, bossTransform.position);

            // Đủ cự ly HOẶC Boss vừa nhận sát thương (trong vòng bossShowAfterDamageDuration giây) -> Hiện HUD
            bool isRecentlyDamaged = (Time.time - lastBossDamageTime < bossShowAfterDamageDuration);
            bool shouldShow = (distToBoss <= bossHudShowDistance) || isRecentlyDamaged;

            if (bossCanvasGroup != null)
            {
                float targetAlpha = shouldShow ? 1f : 0f;
                bossCanvasGroup.alpha = Mathf.MoveTowards(bossCanvasGroup.alpha, targetAlpha, Time.deltaTime * bossHudFadeSpeed);

                // Tự động tắt GameObject khi alpha đã về 0 để tối ưu hiệu năng
                if (bossCanvasGroup.alpha <= 0.01f && bossUIRoot.activeSelf)
                {
                    bossUIRoot.SetActive(false);
                }
                else if (bossCanvasGroup.alpha > 0.01f && !bossUIRoot.activeSelf)
                {
                    bossUIRoot.SetActive(true);
                }
            }
            else
            {
                if (bossUIRoot.activeSelf != shouldShow)
                {
                    bossUIRoot.SetActive(shouldShow);
                }
            }
        }

        // =====================================================================
        // 7. CẬP NHẬT MÁU MƯỢT MÀ (SMOOTH HEALTH BARS)
        // =====================================================================
        public void UpdateHealthBar(string characterId, float current, float max)
        {
            float fill = max > 0f ? Mathf.Clamp01(current / max) : 0f;

            if (characterId.Equals("Obama", System.StringComparison.OrdinalIgnoreCase))
            {
                targetFillObama = fill;
            }
            else if (characterId.Equals("DonalTrump", System.StringComparison.OrdinalIgnoreCase) ||
                     characterId.Equals("DonaldTrump", System.StringComparison.OrdinalIgnoreCase) ||
                     characterId.Equals("Trump", System.StringComparison.OrdinalIgnoreCase))
            {
                targetFillTrump = fill;
            }
            else if (characterId.Equals("BillGates", System.StringComparison.OrdinalIgnoreCase) ||
                     characterId.Equals("BillGate", System.StringComparison.OrdinalIgnoreCase))
            {
                if (fill < targetFillBillGate)
                {
                    lastBossDamageTime = Time.time;
                }
                targetFillBillGate = fill;
            }
        }

        private void UpdateSmoothHealthBars()
        {
            if (hpFillObama != null)
            {
                hpFillObama.fillAmount = Mathf.MoveTowards(hpFillObama.fillAmount, targetFillObama, Time.deltaTime * hpFillLerpSpeed);
            }

            if (hpFillTrump != null)
            {
                hpFillTrump.fillAmount = Mathf.MoveTowards(hpFillTrump.fillAmount, targetFillTrump, Time.deltaTime * hpFillLerpSpeed);
            }

            if (hpFillBillGate != null)
            {
                hpFillBillGate.fillAmount = Mathf.MoveTowards(hpFillBillGate.fillAmount, targetFillBillGate, Time.deltaTime * hpFillLerpSpeed);
            }
        }

        // =====================================================================
        // 7. PHÍM TEST NHANH (DEBUG HOTKEYS)
        // =====================================================================
        private void HandleDebugHotkeys()
        {
            // F1: Trừ 15 máu Obama
            if (Input.GetKeyDown(KeyCode.F1))
            {
                if (obamaHealth != null) obamaHealth.TakeDamage(15f);
            }

            // F2: Trừ 15 máu Trump
            if (Input.GetKeyDown(KeyCode.F2))
            {
                if (trumpHealth != null) trumpHealth.TakeDamage(15f);
            }

            // F3: Trừ 100 máu Boss Bill Gates
            if (Input.GetKeyDown(KeyCode.F3))
            {
                if (billGateHealth != null) billGateHealth.TakeDamage(100f);
            }

            // F4: Hồi đầy máu cho tất cả
            if (Input.GetKeyDown(KeyCode.F4))
            {
                if (obamaHealth != null) obamaHealth.Heal(obamaHealth.maxHealth);
                if (trumpHealth != null) trumpHealth.Heal(trumpHealth.maxHealth);
                if (billGateHealth != null) billGateHealth.Heal(1000f);
            }

            // F5: Đổi vai giữa Obama <-> Trump (để test xem đổi vũ khí HUD)
            if (Input.GetKeyDown(KeyCode.F5))
            {
                localCharacter = (localCharacter == ActiveCharacterType.Obama)
                    ? ActiveCharacterType.DonalTrump
                    : ActiveCharacterType.Obama;
                UpdateWeaponSkillHUD();
                Debug.Log($"<color=yellow>[GameHUD] Đã chuyển vai HUD sang: {localCharacter}</color>");
            }
        }

        // =====================================================================
        // TIỆN ÍCH TÌM KIẾM ĐỆ QUY TRONG RECTTRANSFORM
        // =====================================================================
        private Transform FindDeepChild(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name.Trim().Equals(name, System.StringComparison.OrdinalIgnoreCase))
                {
                    return child;
                }
                Transform found = FindDeepChild(child, name);
                if (found != null) return found;
            }
            return null;
        }

        private Transform FindChildByFuzzyName(Transform parent, string keyword)
        {
            foreach (Transform child in parent)
            {
                string cName = child.name.Trim().ToLower();
                if (cName.Contains(keyword.ToLower()))
                {
                    return child;
                }
            }
            return null;
        }

        void OnDrawGizmosSelected()
        {
            // Vẽ bán kính hiển thị UI Boss quanh Bill Gates (Tím)
            if (showBossHudOnlyInRange)
            {
                Transform b = bossTransform;
                if (b == null)
                {
                    GameObject obj = GameObject.Find("BillGates");
                    if (obj != null) b = obj.transform;
                }
                if (b != null)
                {
                    Gizmos.color = new Color(0.8f, 0.2f, 1f, 0.8f);
                    Gizmos.DrawWireSphere(b.position, bossHudShowDistance);
                }
            }

            // Vẽ bán kính thông báo xe quanh Porsche (Vàng)
            if (carTransform != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(carTransform.position, carInteractDistance);
            }
        }
    }
}
