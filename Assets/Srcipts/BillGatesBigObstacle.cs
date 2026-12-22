using System.Collections;
using UnityEngine;

/// <summary>
/// Điều khiển 2 gã khổng lồ Bill Gates Big trên cầu:
/// - Sau khi hết Timeline, 2 gã khổng lồ sẽ bắt đầu chuỗi đập tay so le liên tục.
/// - Sử dụng Coroutine vòng lặp tự phục hồi, chống đóng băng do SetActive(false).
/// - Khóa AnimatorCullingMode.AlwaysAnimate để animation đập luôn chạy bất kể góc nhìn camera.
/// - Lấy vị trí thực tế của hai tay và xương trung tâm (Hips),
///   khắc phục hoàn toàn lỗi lệch tọa độ Pivot gốc (350m - 1800m).
/// - Người chơi lái xe Porsche trên cầu phải đánh lái né các cú đập khổng lồ này.
/// - Nếu bị đập trúng: Xe bị chấn động đẩy dạt và trừ máu người chơi.
/// </summary>
public class BillGatesBigObstacle : MonoBehaviour
{
    [Header("--- MỤC TIÊU CẢN TRỞ ---")]
    [Tooltip("Xe Porsche mục tiêu. Tự động tìm nếu để trống")]
    public Transform carTarget;

    [Header("--- THÔNG SỐ KÍCH HOẠT ---")]
    [Tooltip("Đã được kích hoạt tấn công sau cutscene hay chưa")]
    public bool isActivated = false;

    [Header("--- CHU KỲ TẤN CÔNG (ATTACK) ---")]
    [Tooltip("Thời gian giữa các lần đập tay (giây)")]
    public float attackInterval = 3.2f;

    [Tooltip("Độ trễ lần đánh đầu tiên (giây) - Đặt khác nhau giữa 2 Boss để đập so le")]
    public float initialAttackDelay = 0.5f;

    [Header("--- VÙNG ĐẬP & SÁT THƯƠNG ---")]
    [Tooltip("Bán kính vùng trúng quanh bàn tay khi đánh (mét)")]
    public float smashRadius = 35f;

    [Tooltip("Sát thương gây ra nếu xe bị đập trúng")]
    public float smashDamage = 16f;

    [Tooltip("Lực hất văng xe")]
    public float knockbackForce = 18f;

    [Header("--- VẬT CẢN THÂN BOSS ---")]
    [Tooltip("Bán kính cản xe của thân Boss trên mặt cầu (mét) - Xe không thể đâm xuyên qua")]
    public float bodyBlockingRadius = 10f;

    // Bỏ qua quãng đường do Timeline hoặc respawn dịch chuyển xe tức thời.
    private const float MaxCarSweepDistance = 100f;
    private static readonly int AttackState = Animator.StringToHash("Attack");

    private Animator anim;
    private Coroutine attackCoroutine;
    private bool smashPending;
    private Transform previousSmashTarget;
    private Vector3 previousCarCenter;
    private LimbSweep rightHandSweep;
    private LimbSweep leftHandSweep;
    private LimbSweep rightForearmSweep;
    private LimbSweep leftForearmSweep;
    private BoxCollider carCollider;
    private Transform handBone;
    private Transform centerBone;
    private Renderer bossRenderer;

    void Awake()
    {
        anim = GetComponent<Animator>();
        if (anim == null) anim = GetComponentInChildren<Animator>();
        if (anim != null) anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        // Đảm bảo bán kính đập đủ lớn cho kích thước khổng lồ của Boss
        if (smashRadius < 30f) smashRadius = 35f;

        // Dọn dẹp bất kỳ Collider nào trên root có thể bị lỗi scale 100000 gây giật xe
        Collider rootCol = GetComponent<Collider>();
        if (rootCol != null)
        {
            Destroy(rootCol);
        }

        if (carTarget == null)
        {
            GameObject car = GameObject.Find("Porsche");
            if (car != null) carTarget = car.transform;
        }

        handBone = FindHandBone(transform);
        centerBone = FindCenterBone(transform);
        bossRenderer = GetComponentInChildren<Renderer>();
    }

    void OnEnable()
    {
        // Chống kẹt Coroutine khi GameObject bị Timeline bật/tắt
        if (attackCoroutine != null) StopCoroutine(attackCoroutine);
        attackCoroutine = null;

        if (anim == null) anim = GetComponent<Animator>();
        if (anim == null) anim = GetComponentInChildren<Animator>();
        if (anim != null) anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        if (handBone == null) handBone = FindHandBone(transform);
        if (centerBone == null) centerBone = FindCenterBone(transform);

        // Nếu đã được kích hoạt sau cutscene thì chạy ngay vòng lặp đập tay
        if (isActivated)
        {
            attackCoroutine = StartCoroutine(AttackLoopRoutine());
        }
    }

    void OnDisable()
    {
        smashPending = false;
        previousSmashTarget = null;

        if (attackCoroutine != null)
        {
            StopCoroutine(attackCoroutine);
            attackCoroutine = null;
        }
    }

    void LateUpdate()
    {
        CheckSmashImpact();

        // Ngăn xe đâm xuyên qua thân Boss bằng hình học 2D an toàn (dùng tọa độ Hips thực tế trên cầu)
        if (isActivated && carTarget != null && bodyBlockingRadius > 0.5f)
        {
            Vector3 centerPos = GetBossCenterPosition();
            Vector2 carPos2D = new Vector2(carTarget.position.x, carTarget.position.z);
            Vector2 bossPos2D = new Vector2(centerPos.x, centerPos.z);
            float dist = Vector2.Distance(carPos2D, bossPos2D);

            if (dist < bodyBlockingRadius && dist > 0.01f)
            {
                Vector2 pushDir = (carPos2D - bossPos2D).normalized;
                Vector3 newPos = carTarget.position;
                newPos.x = bossPos2D.x + pushDir.x * bodyBlockingRadius;
                newPos.z = bossPos2D.y + pushDir.y * bodyBlockingRadius;
                if (carTarget.TryGetComponent<EasyCar>(out var driving))
                    driving.ApplySmashKnockback(newPos - carTarget.position);
                else
                    carTarget.position = newPos;
            }
        }
    }

    /// <summary>
    /// Kích hoạt Boss bắt đầu chuỗi đập cản trở ngay lập tức sau Cutscene
    /// </summary>
    public void ActivateObstacle()
    {
        isActivated = true;
        smashPending = false;
        previousSmashTarget = null;

        if (anim == null) anim = GetComponent<Animator>();
        if (anim == null) anim = GetComponentInChildren<Animator>();
        if (anim != null) anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        Debug.Log($"<color=orange><b>[CHƯỚNG NGẠI VẬT] {gameObject.name} BẮT ĐẦU CHUỖI ĐẬP TAY CẢN TRỞ!</b></color>");

        if (gameObject.activeInHierarchy)
        {
            if (attackCoroutine != null) StopCoroutine(attackCoroutine);
            attackCoroutine = StartCoroutine(AttackLoopRoutine());
        }
    }

    /// <summary>
    /// Vòng lặp liên tục: Chờ độ trễ so le -> Vung tay đập (Attack) -> Chấn động sàn -> Lặp lại
    /// </summary>
    private IEnumerator AttackLoopRoutine()
    {
        // Chờ nhịp xuất phát ban đầu để 2 Boss vung tay so le
        if (initialAttackDelay > 0.05f)
        {
            yield return new WaitForSeconds(initialAttackDelay);
        }

        while (isActivated)
        {
            if (anim == null) anim = GetComponent<Animator>();
            if (anim == null) anim = GetComponentInChildren<Animator>();

            // 1. Kích hoạt animation Attack của Bill Gates Big
            if (anim != null)
            {
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                anim.ResetTrigger("isAttack");
                ArmSmash();
                anim.Play(AttackState, 0, 0f);
                Debug.Log($"<color=red><b>[BOSS ATTACK] {gameObject.name} VUNG TAY ĐẬP XUỐNG CẦU!</b></color>");
            }

            yield return new WaitForSeconds(Mathf.Max(0.5f, attackInterval));
        }

        smashPending = false;
        attackCoroutine = null;
    }

    private void ArmSmash()
    {
        if (carTarget == null)
        {
            GameObject car = GameObject.Find("Porsche");
            if (car != null) carTarget = car.transform;
        }

        // Model khổng lồ có bàn tay dài: lấy cả cổ tay và đầu ngón tay.
        if (anim.isHuman)
        {
            Transform rightWrist = anim.GetBoneTransform(HumanBodyBones.RightHand);
            Transform leftWrist = anim.GetBoneTransform(HumanBodyBones.LeftHand);
            rightHandSweep = new LimbSweep(rightWrist, anim.GetBoneTransform(HumanBodyBones.RightMiddleDistal));
            leftHandSweep = new LimbSweep(leftWrist, anim.GetBoneTransform(HumanBodyBones.LeftMiddleDistal));
            rightForearmSweep = new LimbSweep(anim.GetBoneTransform(HumanBodyBones.RightLowerArm), rightWrist);
            leftForearmSweep = new LimbSweep(anim.GetBoneTransform(HumanBodyBones.LeftLowerArm), leftWrist);
        }
        else
        {
            rightHandSweep = new LimbSweep(handBone, null);
        }

        previousSmashTarget = null;
        smashPending = true;
    }

    private void CheckSmashImpact()
    {
        if (!smashPending || !isActivated || carTarget == null || smashRadius <= 0f || anim == null ||
            anim.GetCurrentAnimatorStateInfo(0).shortNameHash != AttackState) return;

        bool sweep = previousSmashTarget == carTarget;
        if (!sweep) carCollider = carTarget.GetComponent<BoxCollider>();
        previousSmashTarget = carTarget;

        // Đọc center theo Transform hiện tại vì xe vừa di chuyển trong Update.
        Vector3 carCenter = carTarget.position;
        float collisionRadius = smashRadius;
        if (carCollider != null && carCollider.enabled)
        {
            carCenter = carCollider.transform.TransformPoint(carCollider.center);
            collisionRadius += Vector3.Scale(carCollider.size, carCollider.transform.lossyScale).magnitude * 0.5f;
        }

        sweep &= (carCenter - previousCarCenter).sqrMagnitude <= MaxCarSweepDistance * MaxCarSweepDistance;
        previousCarCenter = carCenter;

        if (rightHandSweep.Hits(carCenter, collisionRadius, sweep, out Vector3 offset) ||
            leftHandSweep.Hits(carCenter, collisionRadius, sweep, out offset) ||
            rightForearmSweep.Hits(carCenter, collisionRadius, sweep, out offset) ||
            leftForearmSweep.Hits(carCenter, collisionRadius, sweep, out offset))
        {
            smashPending = false;
            ApplySmashImpact(offset);
        }
    }

    private void ApplySmashImpact(Vector3 contactOffset)
    {
        Debug.Log($"<color=red><b>[TRÚNG ĐÒN] {gameObject.name} ĐẬP TRÚNG XE PORSCHE! Cự ly cú đập: {contactOffset.magnitude:F1}m (Bán kính trúng: {smashRadius}m)</b></color>");

        Vector3 pushDir = -contactOffset;
        pushDir.y = 0f;
        if (pushDir.sqrMagnitude < 0.01f) pushDir = Vector3.ProjectOnPlane(transform.right, Vector3.up);
        Vector3 displacement = pushDir.normalized * knockbackForce;
        EasyCar driving = carTarget.GetComponent<EasyCar>();
        if (driving != null) driving.ApplySmashKnockback(displacement);
        else carTarget.position += displacement;

        CarEnterExit seats = carTarget.GetComponent<CarEnterExit>();
        if (seats == null || seats.players == null) return;
        foreach (var passenger in seats.players)
        {
            if (passenger == null || !passenger.isInCar || passenger.playerObj == null) continue;

            // Nhân vật ngồi trong xe đang inactive, lấy máu trực tiếp từ ghế.
            passenger.playerObj.GetComponent<GameUI.CharacterHealth>()?.TakeDamage(smashDamage);
        }
    }

    private struct LimbSweep
    {
        private readonly Transform startBone;
        private readonly Transform endBone;
        private Vector3 previousStart;
        private Vector3 previousEnd;

        public LimbSweep(Transform startBone, Transform endBone)
        {
            this.startBone = startBone;
            this.endBone = endBone;
            previousStart = default;
            previousEnd = default;
        }

        public bool Hits(Vector3 carPosition, float radius, bool sweep, out Vector3 contactOffset)
        {
            contactOffset = default;
            if (startBone == null) return false;

            // So sánh với vị trí xe ở từng frame để tính cả chuyển động của xe lẫn tay.
            Vector3 currentStart = startBone.position - carPosition;
            Vector3 currentEnd = endBone != null ? endBone.position - carPosition : currentStart;
            Vector3 lastStart = sweep ? previousStart : currentStart;
            Vector3 lastEnd = sweep ? previousEnd : currentEnd;
            previousStart = currentStart;
            previousEnd = currentEnd;

            float limbLength = Mathf.Max(Vector3.Distance(lastStart, lastEnd), Vector3.Distance(currentStart, currentEnd));
            int segments = Mathf.Max(1, Mathf.CeilToInt(limbLength / radius));
            float closestDistance = radius * radius;
            bool hit = false;
            for (int i = 0; i <= segments; i++)
            {
                float alongLimb = (float)i / segments;
                Vector3 start = Vector3.Lerp(lastStart, lastEnd, alongLimb);
                Vector3 end = Vector3.Lerp(currentStart, currentEnd, alongLimb);
                Vector3 movement = end - start;
                float movementSquared = movement.sqrMagnitude;
                float alongSweep = movementSquared > 0.0001f
                    ? Mathf.Clamp01(-Vector3.Dot(start, movement) / movementSquared)
                    : 0f;
                Vector3 offset = start + movement * alongSweep;
                float distance = offset.sqrMagnitude;
                if (distance > closestDistance) continue;

                closestDistance = distance;
                contactOffset = offset;
                hit = true;
            }
            return hit;
        }
    }

    /// <summary>
    /// Lấy vị trí thực tế của nắm đấm khi vung xuống
    /// </summary>
    public Vector3 GetSmashImpactPosition()
    {
        if (handBone == null) handBone = FindHandBone(transform);
        if (handBone != null)
        {
            return handBone.position;
        }

        // Dự phòng: Lấy tâm thân Boss cộng với hướng vung ra phía trước
        Vector3 center = GetBossCenterPosition();
        return center + transform.forward * 12f;
    }

    /// <summary>
    /// Lấy vị trí trung tâm thực tế của mô hình trên cầu (xương Hips hoặc Renderer Bounds)
    /// </summary>
    public Vector3 GetBossCenterPosition()
    {
        if (centerBone == null) centerBone = FindCenterBone(transform);
        if (centerBone != null) return centerBone.position;

        if (bossRenderer == null) bossRenderer = GetComponentInChildren<Renderer>();
        if (bossRenderer != null) return bossRenderer.bounds.center;

        return transform.position;
    }

    private Transform FindHandBone(Transform current)
    {
        string n = current.name.ToLower();
        if (n.Contains("righthand") || n.Contains("right_hand") || n.Contains("hand.r") || n.Contains("hand_r"))
        {
            return current;
        }

        for (int i = 0; i < current.childCount; i++)
        {
            Transform found = FindHandBone(current.GetChild(i));
            if (found != null) return found;
        }

        return null;
    }

    private Transform FindCenterBone(Transform current)
    {
        string n = current.name.ToLower();
        if (n.Contains("hips") || n.Contains("pelvis") || n.Contains("spine"))
        {
            return current;
        }

        for (int i = 0; i < current.childCount; i++)
        {
            Transform found = FindCenterBone(current.GetChild(i));
            if (found != null) return found;
        }

        return null;
    }
}
