using UnityEngine;

namespace GameUI
{
    /// <summary>
    /// Gắn script này lên bất kỳ món vũ khí nào (Gậy, Báo, Hamburger, Dao, Súng...).
    /// Cho phép bạn tùy chỉnh sát thương riêng biệt cho từng món ngay trong Inspector!
    /// </summary>
    public class WeaponDamage : MonoBehaviour
    {
        [Header("--- THÔNG SỐ VŨ KHÍ ---")]
        [Tooltip("Tên vũ khí (ví dụ: Gậy bóng chày, Báo giấy, Hamburger...)")]
        public string weaponName = "Vũ khí";

        [Tooltip("Lượng sát thương gây ra khi đánh trúng mục tiêu")]
        public float damage = 25f;

        [Tooltip("Hiệu ứng nảy/văng khi trúng đòn (nếu có)")]
        public float knockbackForce = 2f;

        [Header("--- CHỐNG TRÚNG NHIỀU LẦN (HIT COOLDOWN) ---")]
        [Tooltip("Thời gian giãn cách tối thiểu giữa 2 lần gây sát thương (giây)")]
        public float hitCooldown = 0.4f;
        private float lastHitTime = float.NegativeInfinity;
        private GameObject owner;
        private bool singleImpact;
        private bool hostOnly;
        private bool impactSpent;

        public void SetProjectileOwner(GameObject player)
        {
            owner = player;
            singleImpact = true;
        }

        public void SetReflectedDamage(float amount)
        {
            damage = amount;
            hostOnly = true;
            singleImpact = true;
            impactSpent = false;
        }

        public bool CanDealDamage()
        {
            if (Time.time - lastHitTime >= hitCooldown)
            {
                lastHitTime = Time.time;
                return true;
            }
            return false;
        }

        // Tự động bắt va chạm khi quẹt trúng đối thủ
        void OnTriggerEnter(Collider other)
        {
            var hp = other.GetComponentInParent<CharacterHealth>();
            if (!hp || hp.isDead || !hp.GetComponent<BillGatesAI>()) return;
            if (GetComponentInParent<CombatDamageHelper>()) return;
            if (hostOnly || !owner)
            {
                if (CoopNetwork.CoopNetworkManager.Instance?.CurrentRole == CoopNetwork.NetworkRole.Client) return;
            }
            else if (!CombatDamageHelper.OwnsPlayerCombat(owner)) return;

            if (impactSpent || (!singleImpact && !CanDealDamage())) return;
            impactSpent = singleImpact;
            CombatDamageHelper.DealBossDamage(hp, damage);
        }
    }
}
