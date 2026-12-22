using CoopNetwork;
using UnityEngine;

namespace GameUI
{
    /// <summary>
    /// Xử lý va chạm chiến đấu thực tế trong game:
    /// - Khi Obama chém gậy / niệm Wifi -> Trừ máu Boss Bill Gates.
    /// - Khi Trump phang báo / dựng Hàng rào thuế -> Trừ máu Boss Bill Gates.
    /// - Khi Bill Gates đấm / phóng Microsoft / thả mưa tiền -> Trừ máu người chơi.
    /// </summary>
    public class CombatDamageHelper : MonoBehaviour
    {
        [Header("--- CÀI ĐẶT TAG VA CHẠM (KIỂM TRA THEO TAG) ---")]
        [Tooltip("Tag của đối thủ nhận sát thương (Ví dụ 'Enemy' cho Boss, 'Player' cho người chơi)")]
        public string targetTag = "Enemy";

        [Tooltip("Tag của đạn bay gây sát thương (Ví dụ 'Projectile' hoặc 'DamageDealer')")]
        public string projectileTag = "Projectile";

        [Header("--- THÔNG SỐ SÁT THƯƠNG NGƯỜI CHƠI ---")]
        public float meleeDamage = 18f;
        public float meleeRange = 3.5f;           // Tầm chém cận chiến
        public float specialSkillDamage = 36f;
        public float specialSkillRange = 9.0f;    // Bán kính vùng ảnh hưởng chiêu cuối

        [Header("--- THÔNG SỐ SÁT THƯƠNG BOSS BILL GATES ---")]
        public float bossMeleeDamage = 10f;
        public float bossMeleeRange = 3.5f;
        public float bossMicrosoftDamage = 12f;
        public float bossDollarDamage = 3f;

        private Animator anim;
        private CharacterHealth myHealth;
        private string myName;

        private int lastAttackAnimHash;
        private float lastAttackProgress;
        private bool attackSpent;

        private static bool IsGuest => CoopNetworkManager.Instance?.CurrentRole == NetworkRole.Client;

        internal static bool OwnsPlayerCombat(GameObject player)
        {
            var network = CoopNetworkManager.Instance;
            if (!network || network.CurrentRole == NetworkRole.Offline) return true;
            return player.TryGetComponent<CoopPlayerSync>(out var sync) && sync.isLocalPlayer;
        }

        internal static void DealBossDamage(CharacterHealth bossHealth, float damage)
        {
            if (!bossHealth || bossHealth.isDead) return;
            var network = CoopNetworkManager.Instance;
            if (IsGuest)
                network.SendCombatAction(network.LocalPlayerSlot, "DamageToBoss", damage);
            else
                bossHealth.TakeDamage(damage);
        }

        void Awake()
        {
            anim = GetComponent<Animator>();
            if (anim == null) anim = GetComponentInChildren<Animator>();

            myHealth = GetComponent<CharacterHealth>();
            myName = gameObject.name.ToLower();
        }

        void Update()
        {
            if (!anim || !myHealth || myHealth.isDead) return;

            AnimatorStateInfo state = anim.GetCurrentAnimatorStateInfo(0);
            if (state.fullPathHash != lastAttackAnimHash || state.normalizedTime < lastAttackProgress)
                attackSpent = false;
            lastAttackAnimHash = state.fullPathHash;
            lastAttackProgress = state.normalizedTime;
            if (attackSpent || state.normalizedTime < 0.2f) return;

            bool melee = state.IsName("Attack1") || state.IsName("Attack2") || state.IsName("Attack3");
            bool special = state.IsName("AttackWifi") || state.IsName("AttackSpecial") || state.IsName("Attack4");
            if (myName.Contains("billgate"))
            {
                if (IsGuest || TrumpTimeStop.IsActive || (!state.IsName("Attack2") && !state.IsName("Attack4"))) return;
                attackSpent = true;
                PerformBossAttack(special);
            }
            else if ((melee || special) && OwnsPlayerCombat(gameObject))
            {
                attackSpent = true;
                PerformPlayerAttack(special);
            }
        }

        private void PerformPlayerAttack(bool isSpecial)
        {
            float range = isSpecial ? specialSkillRange : meleeRange;
            float damage = isSpecial ? specialSkillDamage : meleeDamage;

            // Tìm Boss Bill Gates
            GameObject boss = GameObject.Find("BillGates");
            if (boss != null)
            {
                float dist = Vector3.Distance(transform.position, boss.transform.position);
                if (dist <= range)
                {
                    // Kiểm tra góc nhìn nếu là đánh cận chiến
                    Vector3 toTarget = (boss.transform.position - transform.position).normalized;
                    float dot = Vector3.Dot(transform.forward, toTarget);

                    // Chiêu đặc biệt đánh 360 độ xung quanh, cận chiến đánh trước mặt (dot > 0.1f)
                    if (isSpecial || dot > 0.1f)
                    {
                        CharacterHealth bossHealth = boss.GetComponent<CharacterHealth>();
                        if (bossHealth != null && !bossHealth.isDead)
                        {
                            DealBossDamage(bossHealth, damage);
                            Debug.Log($"<color=yellow>[COMBAT] {gameObject.name} trúng đích! Gây {damage} sát thương cho Bill Gates!</color>");

                            BillGatesAI bossAI = boss.GetComponent<BillGatesAI>();
                            if (bossAI != null) bossAI.NotifyAttackedBy(transform);

                        }
                    }
                }
            }
        }

        private void PerformBossAttack(bool isSpecial)
        {
            float range = isSpecial ? bossMeleeRange * 1.5f : bossMeleeRange;
            float damage = isSpecial ? bossMeleeDamage * 1.5f : bossMeleeDamage;

            // Quét cả Obama và Trump
            string[] players = new string[] { "Obama", "DonalTrump" };
            foreach (string pName in players)
            {
                GameObject player = GameObject.Find(pName);
                if (player != null && player.activeInHierarchy)
                {
                    float dist = Vector3.Distance(transform.position, player.transform.position);
                    if (dist <= range)
                    {
                        CharacterHealth pH = player.GetComponent<CharacterHealth>();
                        if (pH != null && !pH.isDead)
                        {
                            pH.TakeDamage(damage);
                            Debug.Log($"<color=red>[COMBAT] Bill Gates đánh trúng {pName}! Gây {damage} sát thương!</color>");
                        }
                    }
                }
            }
        }

        // Bắt va chạm vật lý cứng (Solid Physics Collider - khi tắt isTrigger)
        void OnCollisionEnter(Collision collision)
        {
            if (collision != null && collision.collider != null)
            {
                OnTriggerEnter(collision.collider);
            }
        }

        // Bắt va chạm đạn/vật thể (Trigger Collider)
        void OnTriggerEnter(Collider other)
        {
            if (IsGuest || !myHealth || myHealth.isDead) return;
            if (other.GetComponentInParent<MicrosoftProjectile>() || other.GetComponentInParent<WeaponDamage>()) return;

            // TRƯỜNG HỢP 1: Người bị trúng đòn là BOSS (Bill Gates)
            if (myName.Contains("billgate"))
            {
                // Bị quẹt trúng bởi bất kỳ vũ khí nào của người chơi mang Tag 'PlayerWeapon'
                if (HasTag(other.gameObject, "PlayerWeapon") || HasTag(other.gameObject, "PlayerAttack"))
                {
                    var playerAttack = other.GetComponentInParent<CombatDamageHelper>();
                    if (playerAttack && playerAttack != this) return;
                    float dmg = meleeDamage;
                    myHealth.TakeDamage(dmg);
                    Debug.Log($"<color=yellow>[COMBAT] Boss Bill Gates bị chém bởi vũ khí '{other.name}'! Mất {dmg} máu!</color>");

                    BillGatesAI bossAI = GetComponent<BillGatesAI>();
                    if (bossAI != null) bossAI.NotifyAttackedBy(other.transform);
                    return;
                }
            }

            // TRƯỜNG HỢP 2: Người bị trúng đòn là NGƯỜI CHƠI (Obama / Trump)
            if (myName.Contains("obama") || myName.Contains("trump"))
            {
                // Bỏ qua nếu là vũ khí phe mình hoặc đòn đã bị phản đòn
                if (HasTag(other.gameObject, "PlayerWeapon") || HasTag(other.gameObject, "PlayerAttack")) return;

                // 1. Kiểm tra va chạm theo TAG đạn của Boss
                bool isProjectileTag = HasTag(other.gameObject, projectileTag);
                bool isEnemyAttackTag = HasTag(other.gameObject, "EnemyAttack") || HasTag(other.gameObject, "BossAttack");

                string otherName = other.gameObject.name.ToLowerInvariant();
                if (otherName.Contains("dolla") || otherName.Contains("dollar"))
                {
                    myHealth.TakeDamage(bossDollarDamage);
                    return;
                }

                if (isProjectileTag || isEnemyAttackTag)
                {
                    myHealth.TakeDamage(bossMicrosoftDamage);
                    Debug.Log($"<color=red>[COMBAT TAG] {gameObject.name} trúng đòn từ vật thể mang Tag '{other.tag}'!</color>");
                    return;
                }

                // 2. Dự phòng: Kiểm tra theo TÊN vật thể nếu chưa kịp tạo Tag
                if (otherName.Contains("microsoft"))
                {
                    myHealth.TakeDamage(bossMicrosoftDamage);
                }
            }
        }

        /// <summary>
        /// Kiểm tra Tag an toàn, không làm crash game nếu Tag chưa được tạo trong TagManager
        /// </summary>
        private bool HasTag(GameObject obj, string tagToCheck)
        {
            if (string.IsNullOrEmpty(tagToCheck) || obj == null) return false;
            try
            {
                return obj.CompareTag(tagToCheck);
            }
            catch
            {
                // Bỏ qua nếu Tag chưa được tạo trong Project Settings
                return false;
            }
        }
    }
}
