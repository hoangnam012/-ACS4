using System;
using UnityEngine;

namespace GameUI
{
    /// <summary>
    /// Component quản lý máu (HP), chịu sát thương, hồi máu và tử trận/gục ngã.
    /// Hoàn toàn độc lập, có thể gắn vào Obama, Donald Trump, Boss Bill Gates hoặc bất kỳ quái nào.
    /// Đồng bộ hoàn hảo trạng thái Hit (isHit) và Help/Death (isDie) cho cả Singleplayer và Co-op.
    /// </summary>
    public class CharacterHealth : MonoBehaviour
    {
        [Header("--- THÔNG TIN NHÂN VẬT ---")]
        [Tooltip("Tên định danh: 'Obama', 'DonalTrump', 'BillGates'")]
        public string characterId = "Obama";

        [Header("--- CHỈ SỐ MÁU ---")]
        public float maxHealth = 100f;
        public float currentHealth = 100f;

        [Header("--- TRẠNG THÁI CHIẾN ĐẤU ---")]
        public bool isDead = false;
        // Snapshots from before a teammate revive must not knock the player back down.
        public int ReviveRevision { get; private set; }
        public bool isInvulnerable = false;
        [Tooltip("Thời gian bất tử chớp nhoáng sau khi trúng đòn (giây)")]
        public float invulnerableDuration = 0.5f;

        [Header("--- HIỆU ỨNG HOẠT ẢNH (ANIMATION) ---")]
        public bool playHitAnimation = true;
        [Tooltip("Trigger khi trúng đòn: 'isHit'")]
        public string hitTriggerName = "isHit";
        [Tooltip("Trigger/Bool khi tử trận hoặc bị gục (Help): 'isDie'")]
        public string deathTriggerName = "isDie";

        // Sự kiện thông báo khi máu thay đổi (CurrentHP, MaxHP)
        public event Action<float, float> OnHealthChanged;
        public event Action<float> OnDamageTaken;
        public event Action OnDeath;
        public event Action OnRevived;

        private float invulnerableUntil;
        private Animator anim;

        void Awake()
        {
            // Tự động nhận diện định danh nếu chưa cấu hình
            string objName = gameObject.name.ToLower();
            if (string.IsNullOrEmpty(characterId) || characterId == "Obama")
            {
                if (objName.Contains("obama")) characterId = "Obama";
                else if (objName.Contains("trump")) characterId = "DonalTrump";
                else if (objName.Contains("bill")) characterId = "BillGates";
            }

            if (currentHealth <= 0f || currentHealth > maxHealth)
            {
                currentHealth = maxHealth;
            }

            anim = GetComponent<Animator>();
            if (anim == null) anim = GetComponentInChildren<Animator>();
        }

        void Start()
        {
            NotifyHealthChanged();
        }

        void Update()
        {
            RefreshInvulnerability();
        }

        private void RefreshInvulnerability()
        {
            if (isInvulnerable && Time.time >= invulnerableUntil)
            {
                isInvulnerable = false;
            }
        }

        /// <summary>
        /// Gây sát thương lên nhân vật
        /// </summary>
        public void TakeDamage(float damage)
        {
            if (isDead || damage <= 0f) return;
            RefreshInvulnerability();
            if (isInvulnerable) return;

            currentHealth = Mathf.Max(0f, currentHealth - damage);

            if (invulnerableDuration > 0f)
            {
                isInvulnerable = true;
                invulnerableUntil = Time.time + invulnerableDuration;
            }

            // Kích hoạt animation trúng đòn (isHit)
            if (playHitAnimation && anim != null && !string.IsNullOrEmpty(hitTriggerName))
            {
                SetAnimTriggerOrBool(hitTriggerName, true);
            }

            OnDamageTaken?.Invoke(damage);
            NotifyHealthChanged();

            Debug.Log($"<color=orange>[HP] {characterId} nhận {damage} sát thương! Còn lại: {currentHealth}/{maxHealth}</color>");

            // Đồng bộ máu người chơi từ Host xuống Client
            if (CoopNetwork.CoopNetworkManager.Instance != null && CoopNetwork.CoopNetworkManager.Instance.IsHost)
            {
                string id = characterId.ToLower();
                if (id.Contains("obama") || id.Contains("trump"))
                {
                    int slot = id.Contains("trump") ? 1 : 0;
                    CoopNetwork.CoopNetworkManager.Instance.SendCombatAction(slot, "SyncPlayerHealth", currentHealth, ReviveRevision);
                }
            }

            if (currentHealth <= 0f && !isDead)
            {
                Die();
            }
        }

        /// <summary>
        /// Hồi máu cho nhân vật (hoặc cứu sống người chơi khi đang ở trạng thái Help)
        /// </summary>
        public void Heal(float amount)
        {
            if (amount <= 0f) return;

            bool wasDead = isDead;
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);

            if (wasDead && currentHealth > 0f)
            {
                Revive();
            }

            NotifyHealthChanged();
            Debug.Log($"<color=green>[HP] {characterId} được hồi {amount} máu! Hiện tại: {currentHealth}/{maxHealth}</color>");

            // Đồng bộ hồi máu từ Host xuống Client
            if (CoopNetwork.CoopNetworkManager.Instance != null && CoopNetwork.CoopNetworkManager.Instance.IsHost)
            {
                string id = characterId.ToLower();
                if (id.Contains("obama") || id.Contains("trump"))
                {
                    int slot = id.Contains("trump") ? 1 : 0;
                    CoopNetwork.CoopNetworkManager.Instance.SendCombatAction(slot, "SyncPlayerHealth", currentHealth, ReviveRevision);
                }
            }
        }

        /// <summary>
        /// Cài đặt trực tiếp máu (dùng cho đồng bộ mạng Co-op)
        /// </summary>
        public void ApplyHostHealth(float current, int reviveRevision)
        {
            if (reviveRevision < ReviveRevision) return;
            ReviveRevision = reviveRevision;
            SetHealthDirect(current, maxHealth);
        }

        public void ReviveFromTeammate(float healthFraction)
        {
            ReviveRevision++;
            Heal(maxHealth * healthFraction);
        }

        public void SetHealthDirect(float current, float max)
        {
            maxHealth = max;
            float prevHealth = currentHealth;
            bool prevDead = isDead;

            currentHealth = Mathf.Clamp(current, 0f, maxHealth);
            isDead = (currentHealth <= 0f);

            // Nếu nhận sát thương từ máy khác truyền sang -> kích hoạt hiệu ứng trúng đòn
            if (currentHealth < prevHealth && !isDead)
            {
                if (playHitAnimation && anim != null && !string.IsNullOrEmpty(hitTriggerName))
                {
                    SetAnimTriggerOrBool(hitTriggerName, true);
                }
            }

            if (!prevDead && isDead)
            {
                Die();
            }
            else if (prevDead && !isDead)
            {
                Revive();
            }

            NotifyHealthChanged();
        }

        private void Die()
        {
            isDead = true;

            // Kích hoạt animation chết/gục: Trigger (BillGates) hoặc Bool (Obama/Trump -> Help)
            SetAnimTriggerOrBool(deathTriggerName, true);

            // Vô hiệu hóa điều khiển và AI
            DisableActionsOnDeath();

            OnDeath?.Invoke();
            Debug.Log($"<color=red><b>[HP] {characterId} đã gục / tử trận!</b></color>");
        }

        private void Revive()
        {
            isDead = false;

            // Tắt cờ isDie -> nhân vật chuyển từ Help về Idle
            SetAnimTriggerOrBool(deathTriggerName, false);

            // Bật lại điều khiển / AI
            EnableActionsOnRevive();

            OnRevived?.Invoke();
            Debug.Log($"<color=lime><b>[HP] {characterId} đã được hồi phục / hồi sinh!</b></color>");
        }

        private void DisableActionsOnDeath()
        {
            // 1. Tắt AI Boss Bill Gates
            var bossAI = GetComponent<BillGatesAI>() ?? GetComponentInParent<BillGatesAI>();
            if (bossAI != null) bossAI.enabled = false;

            // 2. Tắt điều khiển Obama
            var obamaCtrl = GetComponent<ObamaController>() ?? GetComponentInParent<ObamaController>();
            if (obamaCtrl != null) obamaCtrl.enabled = false;

            // 3. Tắt điều khiển Donal Trump
            var trumpCtrl = GetComponent<DonalTrumpController>() ?? GetComponentInParent<DonalTrumpController>();
            if (trumpCtrl != null) trumpCtrl.enabled = false;

            // 4. Tắt CharacterController nếu có
            var cc = GetComponent<CharacterController>() ?? GetComponentInParent<CharacterController>();
            if (cc != null) cc.enabled = false;

            // 5. Nếu là Boss chết, tắt va chạm vật lý để người chơi không bị kẹt vào xác
            if (characterId == "BillGates" || gameObject.name.ToLower().Contains("bill"))
            {
                var colliders = GetComponentsInChildren<Collider>();
                foreach (var col in colliders)
                {
                    if (col != null && !col.isTrigger)
                    {
                        col.enabled = false;
                    }
                }
            }
        }

        private void EnableActionsOnRevive()
        {
            // Bật lại điều khiển cho máy đang sở hữu nhân vật này
            var playerSync = GetComponent<CoopNetwork.CoopPlayerSync>();
            bool isLocal = (playerSync == null || playerSync.isLocalPlayer);

            if (isLocal)
            {
                var obamaCtrl = GetComponent<ObamaController>() ?? GetComponentInParent<ObamaController>();
                if (obamaCtrl != null) obamaCtrl.enabled = true;

                var trumpCtrl = GetComponent<DonalTrumpController>() ?? GetComponentInParent<DonalTrumpController>();
                if (trumpCtrl != null) trumpCtrl.enabled = true;

                var cc = GetComponent<CharacterController>() ?? GetComponentInParent<CharacterController>();
                if (cc != null) cc.enabled = true;
            }

            var bossAI = GetComponent<BillGatesAI>() ?? GetComponentInParent<BillGatesAI>();
            if (bossAI != null) bossAI.enabled = true;

            if (characterId == "BillGates" || gameObject.name.ToLower().Contains("bill"))
            {
                var colliders = GetComponentsInChildren<Collider>();
                foreach (var col in colliders)
                {
                    if (col != null) col.enabled = true;
                }
            }
        }

        /// <summary>
        /// Kích hoạt tham số Animator thông minh (tự nhận diện Trigger hoặc Bool)
        /// </summary>
        private void SetAnimTriggerOrBool(string paramName, bool state)
        {
            if (anim == null || !anim.isActiveAndEnabled || string.IsNullOrEmpty(paramName)) return;

            try
            {
                foreach (var p in anim.parameters)
                {
                    if (p.name == paramName)
                    {
                        if (p.type == AnimatorControllerParameterType.Trigger)
                        {
                            if (state) anim.SetTrigger(paramName);
                            else anim.ResetTrigger(paramName);
                        }
                        else if (p.type == AnimatorControllerParameterType.Bool)
                        {
                            anim.SetBool(paramName, state);
                        }
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CharacterHealth] Không thể cập nhật animator parameter '{paramName}': {ex.Message}");
            }
        }

        public void NotifyHealthChanged()
        {
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            // Báo sang GameHUDManager để cập nhật thanh máu UI
            if (GameHUDManager.Instance != null)
            {
                GameHUDManager.Instance.UpdateHealthBar(characterId, currentHealth, maxHealth);
            }
        }

        /// <summary>
        /// Tỷ lệ máu hiện tại (0.0 đến 1.0)
        /// </summary>
        public float HealthPercent => maxHealth > 0f ? (currentHealth / maxHealth) : 0f;
    }
}
