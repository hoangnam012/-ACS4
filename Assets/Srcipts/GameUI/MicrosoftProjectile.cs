using System.Collections;
using UnityEngine;

namespace GameUI
{
    /// <summary>
    /// Điều khiển đường bay của logo Microsoft khi Boss Bill Gates phóng ra.
    /// Hỗ trợ cả va chạm cứng (Solid Collision - isTrigger tắt) để hất văng người chơi
    /// và va chạm xuyên qua (Trigger).
    /// Có khả năng bị Hàng rào của Donald Trump chặn đứng và phản đòn văng ngược lại gây sát thương lên Boss!
    /// </summary>
    public class MicrosoftProjectile : MonoBehaviour
    {
        [Header("--- THÔNG SỐ BAY ---")]
        public float speed = 22f;
        public Vector3 moveDirection = Vector3.forward;
        public float damage = 12f;
        public float reflectedDamage = 28f;
        public float lifeTime = 5f;

        [Header("--- LỰC HẤT VĂNG (KNOCKBACK) ---")]
        public float knockbackForce = 15f;
        public float knockbackDuration = 0.25f;

        [Header("--- TRẠNG THÁI PHẢN ĐÒN ---")]
        public bool isReflected = false;

        private Rigidbody rb;
        private Collider col;
        private Collider shooterCollider;
        private bool consumed;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();

            rb.isKinematic = false;
            rb.useGravity = false;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            col = GetComponent<Collider>();
            // Giữ nguyên thiết lập isTrigger của bạn trong Inspector (không ép bật true nữa)

            Destroy(gameObject, lifeTime);
        }

        /// <summary>
        /// Khởi tạo hướng bay và tốc độ khi Bill Gates bắn ra
        /// </summary>
        public void Initialize(Vector3 direction, float shootSpeed, Collider ignoreShooterCollider = null)
        {
            direction.y = 0f;
            moveDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : transform.forward;
            speed = Mathf.Max(15f, shootSpeed);

            if (rb == null) rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = false;
                rb.freezeRotation = true;
                rb.linearVelocity = moveDirection * speed;
                rb.angularVelocity = Vector3.zero;
            }

            if (col == null) col = GetComponent<Collider>();
            if (col != null && ignoreShooterCollider != null)
            {
                shooterCollider = ignoreShooterCollider;
                Physics.IgnoreCollision(col, shooterCollider, true);
            }
        }

        void Update()
        {
            // Duy trì vận tốc bay ổn định cho đĩa Microsoft
            if (!isReflected)
            {
                if (rb != null && !rb.isKinematic)
                {
                    rb.linearVelocity = new Vector3(moveDirection.x * speed, 0f, moveDirection.z * speed);
                }
                else
                {
                    transform.position += moveDirection * speed * Time.deltaTime;
                }
            }
            else
            {
                // Khi đã bị phản đòn: Bay theo hướng văng ngược lại
                if (rb != null && !rb.isKinematic)
                {
                    rb.linearVelocity = moveDirection * speed;
                }
                else
                {
                    transform.position += moveDirection * speed * Time.deltaTime;
                }
            }
        }

        /// <summary>
        /// Kích hoạt khi đâm vào Hàng rào của Donald Trump: Chặn đứng và văng ngược ra!
        /// </summary>
        public void Reflect(Vector3 reflectDir, float reflectSpeed = 35f)
        {
            if (isReflected || consumed) return;

            isReflected = true;
            if (col && shooterCollider) Physics.IgnoreCollision(col, shooterCollider, false);
            moveDirection = reflectDir.normalized;
            speed = reflectSpeed;

            // Đổi phe sang người chơi
            gameObject.tag = "PlayerWeapon";

            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = false;
                rb.freezeRotation = false; // Bỏ khóa quay để xoay tít mù khi bị hất văng
                rb.linearVelocity = moveDirection * speed;
                rb.angularVelocity = new Vector3(Random.Range(-20f, 20f), Random.Range(-20f, 20f), Random.Range(-20f, 20f));
            }

            Debug.Log("<color=cyan><b>[PHẢN ĐÒN] Microsoft đã bị Hàng rào Trump hất văng ngược lại về phía địch!</b></color>");
        }

        // Bắt va chạm cứng (Solid Physics Collision khi isTrigger = false)
        void OnCollisionEnter(Collision collision)
        {
            HandleHit(collision.gameObject);
        }

        // Bắt va chạm xuyên qua (Trigger)
        void OnTriggerEnter(Collider other)
        {
            HandleHit(other.gameObject);
        }

        private void HandleHit(GameObject hitObj)
        {
            if (consumed || !hitObj) return;
            var hp = hitObj.GetComponentInParent<CharacterHealth>();
            if (!hp || hp.isDead) return;

            if (isReflected)
            {
                if (!hp.GetComponent<BillGatesAI>()) return;
                consumed = true;
                if (CoopNetwork.CoopNetworkManager.Instance?.CurrentRole != CoopNetwork.NetworkRole.Client)
                    hp.TakeDamage(reflectedDamage);
            }
            else
            {
                if (!hp.GetComponent<ObamaController>() && !hp.GetComponent<DonalTrumpController>()) return;
                consumed = true;
                if (CoopNetwork.CoopNetworkManager.Instance?.CurrentRole != CoopNetwork.NetworkRole.Client)
                    hp.TakeDamage(damage);
                if (CombatDamageHelper.OwnsPlayerCombat(hp.gameObject))
                    ApplyKnockback(hp.gameObject, moveDirection);
            }

            Destroy(gameObject);
        }

        /// <summary>
        /// Tạo hiệu ứng hất văng (Knockback) làm người chơi lùi lại phía sau khi bị Microsoft tông trúng
        /// </summary>
        private void ApplyKnockback(GameObject targetObj, Vector3 pushDir)
        {
            pushDir.y = 0.25f; // Hất văng hơi bổng lên một chút
            pushDir.Normalize();

            // Nếu người chơi có Rigidbody vật lý
            Rigidbody targetRb = targetObj.GetComponent<Rigidbody>() ?? targetObj.GetComponentInParent<Rigidbody>();
            if (targetRb != null && !targetRb.isKinematic)
            {
                targetRb.AddForce(pushDir * knockbackForce, ForceMode.Impulse);
                return;
            }

            // Nếu người chơi di chuyển bằng Transform / CharacterController
            var receiver = targetObj.GetComponent<KnockbackReceiver>() ?? targetObj.AddComponent<KnockbackReceiver>();
            receiver.ApplyKnockback(pushDir, knockbackForce, knockbackDuration);
        }
    }

    /// <summary>
    /// Component hỗ trợ xử lý lực đẩy lùi mượt mà cho nhân vật
    /// </summary>
    public class KnockbackReceiver : MonoBehaviour
    {
        private CharacterController cc;
        private Rigidbody rb;
        internal bool IsInProgress { get; private set; }

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            rb = GetComponent<Rigidbody>();
        }

        public void ApplyKnockback(Vector3 direction, float force, float duration = 0.25f)
        {
            if (rb != null && !rb.isKinematic)
            {
                rb.AddForce(direction * force, ForceMode.Impulse);
            }
            else
            {
                StopAllCoroutines();
                StartCoroutine(KnockbackRoutine(direction * force, duration));
            }
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            IsInProgress = false;
        }

        private IEnumerator KnockbackRoutine(Vector3 initialVelocity, float duration)
        {
            const float landingProbeRise = 0.05f;
            const float maximumDrop = 8f;
            float gravity = Mathf.Max(1f, -Physics.gravity.y);
            float upwardSpeed = initialVelocity.y;
            Vector3 horizontalVelocity = Vector3.ProjectOnPlane(initialVelocity, Vector3.up);
            Vector3 start = transform.position;
            bool hasSafeStart = PedestrianGround.TryFind(transform, start, 0.15f, 0.75f, out var safeStart);
            float elapsed = 0f;
            duration = Mathf.Max(0.01f, duration);
            IsInProgress = true;

            while (true)
            {
                float dt = Time.deltaTime;
                if (dt > 0f)
                {
                    Vector3 previous = transform.position;
                    Vector3 horizontalStep = horizontalVelocity * (1f - Mathf.Clamp01(elapsed / duration)) * dt;
                    horizontalStep = TrafficCollision.LimitPedestrianMovement(transform, horizontalStep);
                    float verticalStep = (upwardSpeed - gravity * dt * 0.5f) * dt;
                    upwardSpeed -= gravity * dt;
                    Vector3 step = horizontalStep + Vector3.up * verticalStep;

                    if (cc && cc.enabled)
                    {
                        CollisionFlags collisions = cc.Move(step);
                        if ((collisions & CollisionFlags.Above) != 0) upwardSpeed = Mathf.Min(upwardSpeed, 0f);
                        if (verticalStep <= 0f && (collisions & CollisionFlags.Below) != 0) break;
                    }
                    else
                    {
                        Vector3 next = previous + step;
                        if (verticalStep <= 0f && PedestrianGround.TryFind(transform,
                            previous + horizontalStep, landingProbeRise, -verticalStep + landingProbeRise, out var ground))
                        {
                            transform.position = ground;
                            break;
                        }
                        transform.position = next;
                    }

                    if (transform.position.y < start.y - maximumDrop)
                    {
                        transform.position = hasSafeStart ? safeStart : start;
                        break;
                    }
                    elapsed += dt;
                }
                yield return null;
            }

            IsInProgress = false;
        }
    }
}
