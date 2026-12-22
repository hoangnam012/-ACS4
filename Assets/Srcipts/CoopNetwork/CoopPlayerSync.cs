using UnityEngine;

namespace CoopNetwork
{
    public class CoopPlayerSync : MonoBehaviour
    {
        [Header("--- THIẾT LẬP NHÂN VẬT ---")]
        [Tooltip("0 = Obama, 1 = Donald Trump")]
        public int characterSlot = 0;

        [Tooltip("Là người chơi trên máy này (Local) hay người chơi qua mạng (Remote)")]
        public bool isLocalPlayer = false;

        [Header("--- VŨ KHÍ & HIỆU ỨNG ---")]
        public GameObject weaponObject; // Gậy bóng chày

        [Header("--- THÔNG SỐ NỘI SUY (DÀNH CHO REMOTE PLAYER) ---")]
        public float positionLerpSpeed = 15f;
        public float rotationLerpSpeed = 15f;

        private Animator anim;
        private CharacterController characterController;
        private MonoBehaviour localControllerScript; // ObamaController hoặc DonalTrumpController
        private Camera playerCamera;

        // Trạng thái mạng nhận được
        private Vector3 targetPosition;
        private Quaternion targetRotation;
        private bool netIsWalk;
        private bool netIsRun;
        private bool netIsArmed;

        // Bộ đếm gửi gói tin (Tick Rate ~30Hz)
        private float syncTimer = 0f;
        private const float SyncInterval = 0.033f; // 30 lần / giây

        // Giám sát đòn đánh
        private string lastTriggeredAttack = "";

        void Awake()
        {
            anim = GetComponent<Animator>();
            if (anim == null) anim = GetComponentInChildren<Animator>();

            characterController = GetComponent<CharacterController>();

            // Tìm controller gốc (hỗ trợ cả ObamaController, DonalTrumpController, PlayerController)
            var obama = GetComponent<ObamaController>();
            var trump = GetComponent<DonalTrumpController>();
            localControllerScript = obama != null ? (MonoBehaviour)obama : (MonoBehaviour)trump;
            if (localControllerScript == null) localControllerScript = GetComponent("PlayerController") as MonoBehaviour;

            // Tự động gán vũ khí nếu chưa gán
            if (weaponObject == null)
            {
                if (obama != null && obama.bongChay != null) weaponObject = obama.bongChay;
                else if (trump != null && trump.baoGiay != null) weaponObject = trump.baoGiay;
            }

            targetPosition = transform.position;
            targetRotation = transform.rotation;
        }

        void Start()
        {
            ApplyAuthorityState();
        }

        /// <summary>
        /// Thiết lập quyền điều khiển: Nếu là Remote Player thì tắt điều khiển phím và camera
        /// </summary>
        public void SetAuthority(bool isLocal)
        {
            isLocalPlayer = isLocal;
            ApplyAuthorityState();
        }

        private void ApplyAuthorityState()
        {
            if (localControllerScript == null)
            {
                var obama = GetComponent<ObamaController>();
                var trump = GetComponent<DonalTrumpController>();
                localControllerScript = obama != null ? (MonoBehaviour)obama : (MonoBehaviour)trump;
                if (localControllerScript == null) localControllerScript = GetComponent("PlayerController") as MonoBehaviour;
            }

            if (isLocalPlayer)
            {
                // Máy này sở hữu nhân vật: Bật điều khiển
                if (localControllerScript != null) localControllerScript.enabled = true;
                if (characterController != null) characterController.enabled = true;
            }
            else
            {
                // Người chơi qua mạng: Tắt điều khiển phím để không bị xung đột
                if (localControllerScript != null) localControllerScript.enabled = false;
                if (characterController != null) characterController.enabled = false;

                // Tắt camera riêng của nhân vật này (nếu có trong node con)
                Camera cam = GetComponentInChildren<Camera>();
                if (cam != null && cam.gameObject != Camera.main?.gameObject)
                {
                    cam.gameObject.SetActive(false);
                }
            }
        }

        void Update()
        {
            if (isLocalPlayer)
            {
                // 1. Gửi vị trí & trạng thái di chuyển định kỳ
                syncTimer += MovementDeltaTime;
                if (syncTimer >= SyncInterval)
                {
                    syncTimer = 0f;
                    SendLocalState();
                }

                // 2. Bắt các sự kiện đòn đánh của máy này để gửi cho bạn chơi
                MonitorCombatInputs();
            }
            else
            {
                // 3. Nội suy mượt mà vị trí và hướng nhìn của bạn chơi qua mạng
                InterpolateRemoteState();
            }
        }

        private float MovementDeltaTime => characterSlot == 1 && GameUI.TrumpTimeStop.IsActive
            ? Time.unscaledDeltaTime : Time.deltaTime;

        private void SendLocalState()
        {
            if (CoopNetworkManager.Instance == null) return;

            bool isWalk = anim != null ? anim.GetBool("isWalk") : false;
            bool isRun = anim != null ? anim.GetBool("isRun") : false;
            bool isArmed = anim != null ? anim.GetBool("isArmed") : false;

            var myHp = GetComponent<GameUI.CharacterHealth>();
            float curHp = myHp != null ? myHp.currentHealth : 100f;
            float maxHp = myHp != null ? myHp.maxHealth : 100f;
            bool isDead = myHp != null && myHp.isDead;

            var data = new PlayerSyncData
            {
                characterSlot = characterSlot,
                posX = transform.position.x,
                posY = transform.position.y,
                posZ = transform.position.z,
                rotY = transform.eulerAngles.y,
                isWalk = isWalk,
                isRun = isRun,
                isArmed = isArmed,
                isInCar = !gameObject.activeInHierarchy,
                isDead = isDead,
                currentHP = curHp,
                maxHP = maxHp,
                reviveRevision = myHp != null ? myHp.ReviveRevision : 0
            };

            CoopNetworkManager.Instance.SendPlayerSync(data);
        }

        private void MonitorCombatInputs()
        {
            if (CoopNetworkManager.Instance == null) return;

            // Bắt đòn đánh qua Animator State hoặc Phím bấm
            if (anim != null)
            {
                AnimatorStateInfo st = anim.GetCurrentAnimatorStateInfo(0);
                string currentAttack = "";

                if (st.IsName("Attack1")) currentAttack = "Attack1";
                else if (st.IsName("Attack2")) currentAttack = "Attack2";
                else if (st.IsName("Attack3")) currentAttack = "Attack3";
                else if (st.IsName("AttackWifi")) currentAttack = "AttackWifi";
                else if (st.IsName("AttackSpecial")) currentAttack = "AttackSpecial";

                if (!string.IsNullOrEmpty(currentAttack) && currentAttack != lastTriggeredAttack)
                {
                    lastTriggeredAttack = currentAttack;
                    CoopNetworkManager.Instance.SendCombatAction(characterSlot, currentAttack, 0f);
                }
                else if (string.IsNullOrEmpty(currentAttack))
                {
                    lastTriggeredAttack = "";
                }
            }
        }

        /// <summary>
        /// Cập nhật gói tin nhận được từ máy bạn chơi
        /// </summary>
        public void ReceiveRemoteState(PlayerSyncData data)
        {
            targetPosition = new Vector3(data.posX, data.posY, data.posZ);
            targetRotation = Quaternion.Euler(0f, data.rotY, 0f);
            netIsWalk = data.isWalk;
            netIsRun = data.isRun;
            netIsArmed = data.isArmed;

            // Đồng bộ máu và trạng thái sống/chết (Help/Die) của nhân vật qua mạng
            var hp = GetComponent<GameUI.CharacterHealth>();
            if (hp != null && data.reviveRevision != hp.ReviveRevision) return;
            if (hp != null)
            {
                if (data.isDead && !hp.isDead)
                {
                    hp.SetHealthDirect(0f, data.maxHP > 0 ? data.maxHP : hp.maxHealth);
                }
                else if (!data.isDead && hp.isDead)
                {
                    hp.SetHealthDirect(data.currentHP > 0 ? data.currentHP : hp.maxHealth, data.maxHP > 0 ? data.maxHP : hp.maxHealth);
                }
                else if (data.maxHP > 0f)
                {
                    if (Mathf.Abs(hp.currentHealth - data.currentHP) > 0.1f)
                    {
                        hp.SetHealthDirect(data.currentHP, data.maxHP);
                    }
                }
            }

            if (anim != null)
            {
                anim.SetBool("isDie", data.isDead);
            }

        }

        public void ResetRemotePose()
        {
            targetPosition = transform.position;
            targetRotation = transform.rotation;
            netIsWalk = false;
            netIsRun = false;
        }

        private void InterpolateRemoteState()
        {
            // Nội suy vị trí & góc quay chống giật lag
            transform.position = Vector3.Lerp(transform.position, targetPosition, MovementDeltaTime * positionLerpSpeed);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, MovementDeltaTime * rotationLerpSpeed);

            // Cập nhật Animator
            if (anim != null)
            {
                anim.SetBool("isWalk", netIsWalk);
                anim.SetBool("isRun", netIsRun);
                anim.SetBool("isArmed", netIsArmed);
            }

            // Đồng bộ hiển thị gậy bóng chày
            if (weaponObject != null && weaponObject.activeSelf != netIsArmed)
            {
                weaponObject.SetActive(netIsArmed);
            }
        }

        /// <summary>
        /// Thực thi hoạt ảnh đòn đánh nhận được qua mạng
        /// </summary>
        public void ReceiveRemoteCombat(CombatActionData combat)
        {
            if (anim != null && !string.IsNullOrEmpty(combat.actionName))
            {
                anim.SetTrigger(combat.actionName);

                if (combat.actionName == "AttackWifi")
                {
                    if (weaponObject != null) weaponObject.SetActive(false);
                }
            }
        }
    }
}
