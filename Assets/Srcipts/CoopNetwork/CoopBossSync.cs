using UnityEngine;

namespace CoopNetwork
{
    public class CoopBossSync : MonoBehaviour
    {
        [Header("--- THÔNG SỐ NỘI SUY BOSS ---")]
        public float positionLerpSpeed = 12f;
        public float rotationLerpSpeed = 12f;

        private Animator anim;
        private BillGatesAI bossAI;

        private Vector3 targetPos;
        private Quaternion targetRot;
        private bool netIsWalk;
        private bool hasRemoteState;
        private string lastAttack = "";
        private string activeHostAttack = "";

        private float syncTimer = 0f;
        private const float SyncInterval = 0.05f; // 20 lần / giây

        void Awake()
        {
            anim = GetComponent<Animator>();
            if (anim == null) anim = GetComponentInChildren<Animator>();

            bossAI = GetComponent<BillGatesAI>();

            targetPos = transform.position;
            targetRot = transform.rotation;
        }

        void Start()
        {
            ApplyBossAuthority();
        }

        public void ApplyBossAuthority()
        {
            hasRemoteState = false;
            if (bossAI == null) bossAI = GetComponent<BillGatesAI>();

            // Giữ BillGatesAI luôn enabled trên cả Host và Client
            // để Client có thể thực thi Animation Event, Coroutine mưa tiền và phóng Microsoft.
            // Client đã được cô lập an toàn bên trong BillGatesAI.Update() (không tự chạy AI).
            if (bossAI != null)
            {
                bossAI.enabled = true;
            }
        }

        void Update()
        {
            var network = CoopNetworkManager.Instance;
            if (network == null) return;

            if (network.IsHost)
            {
                // Giám sát đòn đánh của Boss để gửi cho Client
                if (anim != null)
                {
                    var st = anim.GetCurrentAnimatorStateInfo(0);
                    string curAttack = "";
                    if (st.IsName("Attack1")) curAttack = "Attack1";
                    else if (st.IsName("Attack2")) curAttack = "Attack2";
                    else if (st.IsName("Attack3")) curAttack = "Attack3";
                    else if (st.IsName("Attack4")) curAttack = "Attack4";

                    if (!string.IsNullOrEmpty(curAttack) && curAttack != activeHostAttack)
                    {
                        activeHostAttack = curAttack;
                        TriggerBossAttack(curAttack);
                    }
                    else if (string.IsNullOrEmpty(curAttack) && !string.IsNullOrEmpty(activeHostAttack))
                    {
                        if (activeHostAttack == "Attack3")
                        {
                            TriggerBossAttack("StopRain");
                        }
                        activeHostAttack = "";
                    }
                }

                // Host gửi trạng thái Boss định kỳ
                syncTimer += Time.deltaTime;
                if (syncTimer >= SyncInterval)
                {
                    syncTimer = 0f;
                    SendBossState();
                }
            }
            else if (network.CurrentRole == NetworkRole.Client)
            {
                // Client nội suy vị trí và cử động của Boss khi đã nhận gói tin đầu tiên
                if (!hasRemoteState) return;
                transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * positionLerpSpeed);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * rotationLerpSpeed);

                if (anim != null)
                {
                    anim.SetBool("isWalk", netIsWalk);
                }
            }
        }

        public void SendBossState()
        {
            bool isWalk = anim != null ? anim.GetBool("isWalk") : false;

            var hp = GetComponent<GameUI.CharacterHealth>();
            float curHp = hp != null ? hp.currentHealth : 300f;
            float maxHp = hp != null ? hp.maxHealth : 300f;

            var data = new BossSyncData
            {
                posX = transform.position.x,
                posY = transform.position.y,
                posZ = transform.position.z,
                rotY = transform.eulerAngles.y,
                isWalk = isWalk,
                actionName = lastAttack,
                currentHP = curHp,
                maxHP = maxHp
            };

            CoopNetworkManager.Instance.SendBossSync(data);
            lastAttack = ""; // Reset sau khi đã gửi
        }

        public void TriggerBossAttack(string attackName)
        {
            lastAttack = attackName;
            if (CoopNetworkManager.Instance != null && CoopNetworkManager.Instance.IsHost)
            {
                SendBossState();
            }
        }

        public void ReceiveRemoteBossState(BossSyncData data)
        {
            hasRemoteState = true;
            targetPos = new Vector3(data.posX, data.posY, data.posZ);
            targetRot = Quaternion.Euler(0f, data.rotY, 0f);
            netIsWalk = data.isWalk;

            // Đồng bộ máu của Boss Bill Gates
            if (data.maxHP > 0f)
            {
                var hp = GetComponent<GameUI.CharacterHealth>();
                if (hp != null && Mathf.Abs(hp.currentHealth - data.currentHP) > 0.5f)
                {
                    hp.SetHealthDirect(data.currentHP, data.maxHP);
                }
            }

            if (!string.IsNullOrEmpty(data.actionName))
            {
                ExecuteRemoteAction(data.actionName);
            }
        }

        private void ExecuteRemoteAction(string action)
        {
            if (string.IsNullOrEmpty(action)) return;

            if (anim != null)
            {
                if (action.StartsWith("Attack"))
                {
                    anim.CrossFadeInFixedTime(action, 0.12f);
                    string lower = action.ToLower();
                    try { anim.SetTrigger(lower); } catch {}
                    try { anim.SetTrigger(action); } catch {}
                }
            }

            if (bossAI == null) bossAI = GetComponent<BillGatesAI>();
            if (bossAI != null)
            {
                if (action == "Attack1")
                {
                    bossAI.ShootMicrosoft();
                }
                else if (action == "Attack3")
                {
                    bossAI.RainMoney();
                }
                else if (action == "StopRain")
                {
                    bossAI.StopRainMoney();
                    if (anim && (anim.GetCurrentAnimatorStateInfo(0).IsName("Attack3") ||
                        anim.GetNextAnimatorStateInfo(0).IsName("Attack3")))
                        anim.CrossFadeInFixedTime("Idle", 0.15f);
                }
            }
        }
    }
}
