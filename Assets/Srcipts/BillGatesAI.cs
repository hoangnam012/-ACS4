using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// AI điều khiển nhân vật Bill Gates:
/// - Di chuyển thông minh (Wander, Waypoints, Follow, Flee) dựa trên Animator parameter 'isWalk'.
/// - Hệ thống 4 chiêu tấn công (Attack1..Attack4) điều khiển bằng COROUTINES.
/// - Skill Attack 1: Phóng Microsoft bay đâm thẳng về phía trước (không xoay, bay thẳng tắp).
/// - Skill Attack 3: Mưa tiền Dolla rơi từ trời xuống diện rộng và RƠI LIÊN TỤC CHO ĐẾN KHI HẾT ANIMATION.
/// - Cung cấp sẵn các hàm Public để gọi trong Animation Event: ShootMicrosoft(), RainMoney(), StopRainMoney().
/// - Khóa độ cao chống văng lên trời khi chạy animation.
/// </summary>
[RequireComponent(typeof(Animator))]
public class BillGatesAI : MonoBehaviour
{
    public enum AIMode
    {
        Wander,         // Tự do đi tuần ngẫu nhiên quanh vị trí ban đầu
        Waypoints,      // Đi tuần theo danh sách điểm chỉ định
        FollowPlayer,   // Bám theo người chơi
        FleePlayer,     // Bỏ chạy khi người chơi đến gần
        IdleOnly        // Chỉ đứng yên Idle
    }

    public enum AttackStyle
    {
        Random,         // Tung ngẫu nhiên 1 trong 4 đòn (Attack1 .. Attack4)
        Combo1234,      // Tung combo liên hoàn từ Attack 1 đến Attack 4
        SingleSpecific, // Chỉ tung duy nhất 1 chiêu chỉ định
        DistanceBased   // Tự động chọn chiêu theo khoảng cách: Tầm xa (Attack 1), Tầm trung (Attack 3), Tầm gần (Attack 2/4)
    }

    [Header("--- CHẾ ĐỘ HOẠT ĐỘNG ---")]
    [Tooltip("Chế độ AI di chuyển của Bill Gates")]
    public AIMode mode = AIMode.FollowPlayer;

    [Header("--- THÔNG SỐ DI CHUYỂN ---")]
    [Tooltip("Tốc độ đi bộ")]
    public float walkSpeed = 2.5f;

    [Tooltip("Tốc độ xoay người khi đổi hướng")]
    public float turnSpeed = 8f;

    [Tooltip("Khoảng cách được tính là đã đến đích")]
    public float stoppingDistance = 0.5f;

    [Header("--- THỜI GIAN NGHỈ (IDLE) ---")]
    [Tooltip("Thời gian nghỉ tối thiểu sau khi đi đến một điểm (giây)")]
    public float minIdleTime = 2f;

    [Tooltip("Thời gian nghỉ tối đa (giây)")]
    public float maxIdleTime = 5f;

    [Header("--- ĐI TUẦN NGẪU NHIÊN (WANDER) ---")]
    [Tooltip("Bán kính vùng đi dạo ngẫu nhiên tính từ vị trí gốc")]
    public float wanderRadius = 15f;

    [Header("--- DANH SÁCH WAYPOINTS ---")]
    [Tooltip("Danh sách các điểm tuần tra (nếu dùng chế độ Waypoints)")]
    public Transform[] waypoints;
    [Tooltip("Lặp lại vòng tuần tra tuần tự")]
    public bool loopWaypoints = true;
    private int currentWaypointIndex = 0;

    [Header("--- MỤC TIÊU & NGƯỜI CHƠI ---")]
    [Tooltip("Mục tiêu người chơi. Nếu để trống, script sẽ tự động tìm đối tượng có Tag 'Player' hoặc DonalTrump/Obama")]
    public Transform playerTarget;

    [Tooltip("Tự động phản ứng với người chơi (bám theo hoặc bỏ chạy)")]
    public bool reactToPlayer = true;

    [Tooltip("Khoảng cách phát hiện người chơi (mét) - Chỉ khi người chơi vào trong cự ly này Boss mới rượt")]
    public float detectionRadius = 12f;

    [Tooltip("Khoảng cách mất dấu người chơi (mét) - Khi người chơi chạy thoát khỏi cự ly này, Boss ngừng rượt")]
    public float loseAggroRadius = 17f;
    private bool hasAggro;
    private bool hasOpenedCombat;
    private Vector3 moneyRainCenter;
    private const float MoneyAttackDuration = 2.8f;

    [Tooltip("Khoảng cách giữ cự ly với người chơi khi không tấn công")]
    public float playerFollowDistance = 3f;

    [Tooltip("Khoảng cách an toàn khi bỏ chạy khỏi người chơi")]
    public float fleeDistance = 12f;

    [Header("--- HỆ THỐNG TẤN CÔNG (COROUTINES) ---")]
    [Tooltip("Bật tính năng tự động tấn công khi người chơi vào tầm")]
    public bool canAttack = true;

    [Tooltip("Phong cách tấn công")]
    public AttackStyle attackStyle = AttackStyle.DistanceBased;

    [Tooltip("Chiêu cụ thể cần tung nếu chọn phong cách SingleSpecific (1 đến 4)")]
    [Range(1, 4)]
    public int specificAttackIndex = 1;

    [Tooltip("Cự ly áp sát để tung đòn cận chiến cũ (mét)")]
    public float attackRange = 2.5f;

    [Header("--- PHÂN BỔ CHIÊU THEO KHOẢNG CÁCH (RANGE-BASED AI) ---")]
    [Tooltip("Tự động chọn chiêu thông minh: Tầm xa -> Bắn Microsoft, Tầm trung -> Mưa Dollar, Tầm gần -> Cận chiến")]
    public bool useDistanceBasedAttack = true;

    [Tooltip("Cự ly tối đa TẦM GẦN: <= cự ly này sẽ dùng Attack 2 hoặc Attack 4 (mặc định 3.5m)")]
    public float closeAttackRange = 3.5f;

    [Tooltip("Cự ly tối đa TẦM TRUNG: từ closeAttackRange đến cự ly này sẽ dùng Attack 3 (mưa Dollar) (mặc định 8.0m)")]
    public float mediumAttackRange = 8.0f;

    [Tooltip("Cự ly tối đa TẦM XA: từ mediumAttackRange đến cự ly này mới có thể dùng Attack 1 (bắn Microsoft) (mặc định 13.0m)")]
    public float longAttackRange = 13.0f;

    [Tooltip("Thời gian chờ hồi chiêu giữa các lần tấn công (giây) - Đã tăng để Boss có nhịp nghỉ cho người chơi thở")]
    public float attackCooldown = 3.5f;

    [Tooltip("Hồi chiêu riêng của kỹ năng Bắn Microsoft (giây) để Boss không thể spam liên tục từ xa")]
    public float microsoftCooldown = 8.0f;
    private float nextMicrosoftAllowedTime = 0f;

    [Tooltip("Thời gian chờ trước khi tung đòn đầu tiên khi vừa bấm Play (giây)")]
    public float initialAttackDelay = 3f;
    private float nextAttackAllowedTime = 0f;

    [Tooltip("Thời lượng thực hiện mỗi đòn đánh (nếu không đọc được từ clip)")]
    public float defaultAttackDuration = 1.5f;

    [Tooltip("Thời gian cách nhau giữa các cú đánh trong chuỗi Combo (giây)")]
    public float comboHitInterval = 0.9f;

    [Header("--- KỸ NĂNG: ATTACK 1 (BẮN MICROSOFT ĐÂM THẲNG) ---")]
    [Tooltip("Prefab Microsoft để phóng ra")]
    public GameObject microsoftPrefab;

    [Tooltip("Vị trí nòng bắn/tay bắn. Nếu để trống, sẽ tự tạo ở trước ngực Bill Gates")]
    public Transform firePoint;

    [Tooltip("Tốc độ bay của Microsoft")]
    public float microsoftSpeed = 22f;

    [Tooltip("Thời gian tồn tại của Microsoft trước khi tự hủy (giây)")]
    public float microsoftLifeTime = 4f;

    [Tooltip("Góc xoay bù trừ cho Microsoft (mặc định -90 độ trục X)")]
    public Vector3 microsoftRotationOffset = new Vector3(-90f, 0f, 0f);

    [Tooltip("Độ cao nâng trục Y để Microsoft bay hoàn toàn trên mặt đất, không bị chìm xuống sàn (mét)")]
    public float microsoftHeightAboveGround = 2.0f;

    [Header("--- KỸ NĂNG: ATTACK 3 (MƯA TIỀN DOLLAR RƠI LIÊN TỤC) ---")]
    [Tooltip("Prefab cọc tiền Dolla rơi từ trời")]
    public GameObject dollaPrefab;

    [Tooltip("Bán kính vùng mưa tiền rơi xung quanh Bill Gates (mét)")]
    public float moneyRainRadius = 7f;

    [Tooltip("Độ cao tiền xuất hiện trên trời trước khi rơi xuống (mét)")]
    public float moneySpawnHeight = 8f;

    [Tooltip("Tốc độ rơi thẳng đứng của tiền")]
    public float moneyFallSpeed = 14f;

    [Tooltip("Thời gian giãn cách giữa các tờ tiền rơi (giây) tạo hiệu ứng mưa rải rác")]
    public float moneySpawnInterval = 0.22f;

    [Tooltip("Thời gian tồn tại của tiền trước khi tự biến mất (giây)")]
    public float moneyLifeTime = 6f;

    [Header("--- TÙY CHỌN GỌI SKILL TỰ ĐỘNG ---")]
    [Tooltip("Nếu chưa gắn Animation Event vào clip, Coroutine sẽ tự động kích hoạt skill sau 1 khoảng trễ ngắn")]
    public bool autoTriggerSkillIfNoEvent = true;

    [Header("--- CHỐNG VĂNG LÊN TRỜI (GROUND LOCK) ---")]
    [Tooltip("Khóa nhân vật luôn bám sát mặt đất, chống lỗi Root Motion làm bay")]
    public bool snapToGround = true;

    [Tooltip("Layer mặt đất/sàn")]
    public LayerMask groundLayer = ~0;

    [Tooltip("Độ dời trục Y so với mặt đất")]
    public float groundOffset = 0f;

    [Tooltip("Khóa độ cao xương hông (Hips) ở LateUpdate để triệt tiêu lỗi animation đẩy mesh lên trời")]
    public bool lockHipsHeight = true;

    // Trạng thái nội bộ
    private Animator anim;
    private NavMeshAgent agent;
    private CharacterController characterController;
    private Transform hipsTransform;
    private float initialHipsLocalY = 0f;

    private Vector3 initialPosition;
    private Vector3 currentTargetPos;
    private bool isIdle = false;
    private float idleTimer = 0f;
    private float currentIdleDuration = 0f;

    // Trạng thái tấn công
    private bool isAttacking = false;
    private bool isRainingMoney = false;
    private Coroutine activeAttackCoroutine = null;
    private Coroutine moneyRainCoroutine = null;

    // Cờ kiểm tra skill đã kích hoạt trong đòn đánh hiện tại chưa
    private bool skillFiredInCurrentAttack = false;

    // Chống kẹt (Anti-stuck)
    private Vector3 lastPosition;
    private float stuckTimer = 0f;
    private const float StuckCheckThreshold = 0.05f;
    private const float MaxStuckTime = 3f;

    // Hash Animator parameter
    private readonly int isWalkHash = Animator.StringToHash("isWalk");

    // Cache mục tiêu Co-op (Obama & Donald Trump)
    private Transform cachedObamaTrans;
    private GameUI.CharacterHealth cachedObamaHealth;
    private Transform cachedTrumpTrans;
    private GameUI.CharacterHealth cachedTrumpHealth;
    private float retargetTimer = 0f;

    /// <summary>
    /// Thông báo Bill Gates bị tấn công bởi người chơi nào để ngay lập tức quay sang đập người đó
    /// </summary>
    public void NotifyAttackedBy(Transform attacker)
    {
        hasAggro = true; // Bị đánh thì lập tức kích hoạt phát hiện mục tiêu
        if (attacker != null)
        {
            Transform rootTarget = attacker.root;
            if (rootTarget == cachedObamaTrans || rootTarget == cachedTrumpTrans)
            {
                playerTarget = rootTarget;
                retargetTimer = 2.0f; // Giữ mục tiêu vừa đánh mình trong ít nhất 2 giây để đánh trả
            }
            else
            {
                playerTarget = attacker;
                retargetTimer = 2.0f;
            }
        }
    }

    void Awake()
    {
        // Đảm bảo thông số cân bằng, tránh trường hợp Scene Inspector cũ lưu số dồn dập
        if (attackCooldown < 3.0f) attackCooldown = 3.5f;
        if (moneySpawnInterval < 0.18f) moneySpawnInterval = 0.22f;
        mediumAttackRange = Mathf.Max(closeAttackRange, mediumAttackRange);
        longAttackRange = Mathf.Max(mediumAttackRange, longAttackRange);
        loseAggroRadius = Mathf.Max(detectionRadius, loseAggroRadius);

        anim = GetComponent<Animator>();
        if (anim == null)
        {
            anim = GetComponentInChildren<Animator>();
        }

        // Tắt Root Motion để AI tự chủ động di chuyển qua Transform / NavMesh
        if (anim != null)
        {
            anim.applyRootMotion = false;
        }

        agent = GetComponent<NavMeshAgent>();
        characterController = GetComponent<CharacterController>();

        // Tìm xương Hips để khóa chiều cao chống bay
        FindHipsBone();
    }

    void Start()
    {
        initialPosition = transform.position;
        lastPosition = transform.position;

        // Trì hoãn đòn đánh đầu tiên khi vừa vào game
        nextAttackAllowedTime = Time.time + initialAttackDelay;

        if (agent != null)
        {
            agent.speed = walkSpeed;
            agent.angularSpeed = turnSpeed * 30f;
            agent.stoppingDistance = stoppingDistance;
            agent.updateRotation = true;
        }

        FindPlayerIfNeeded();
        PickNewDestination();
    }

    void Update()
    {
        if (GameUI.TrumpTimeStop.IsActive) return;
        FindPlayerIfNeeded();

        // Trong chế độ Co-op trên Client: Boss được điều khiển hoàn toàn bởi dữ liệu mạng từ Host
        // Client chỉ cần cập nhật playerTarget (để ngắm đúng khi phóng chiêu) và không tự chạy AI
        if (CoopNetwork.CoopNetworkManager.Instance?.CurrentRole == CoopNetwork.NetworkRole.Client)
        {
            return;
        }

        if (hasAggro && (!playerTarget || Vector3.Distance(transform.position, playerTarget.position) > loseAggroRadius))
        {
            hasAggro = false;
            hasOpenedCombat = false;
            if (activeAttackCoroutine != null)
            {
                StopCoroutine(activeAttackCoroutine);
                activeAttackCoroutine = null;
                isAttacking = false;
                skillFiredInCurrentAttack = false;
                if (isRainingMoney) StopRainMoney();
                anim?.CrossFadeInFixedTime("Idle", 0.12f);
            }
        }

        // Nếu đang trong Coroutine tung chiêu tấn công, giữ đứng yên và xoay mặt về người chơi
        if (isAttacking)
        {
            StopMoving();
            if (playerTarget != null)
            {
                FaceTarget(playerTarget.position);
            }
            ApplyGroundSnapping();
            return;
        }

        // 1. Chế độ đứng yên
        if (mode == AIMode.IdleOnly)
        {
            StopMoving();
            ApplyGroundSnapping();
            return;
        }

        // 2. Kiểm tra cự ly người chơi (Chỉ rượt và đánh khi người chơi vào đủ gần!)
        if (reactToPlayer && playerTarget != null)
        {
            float distToPlayer = Vector3.Distance(transform.position, playerTarget.position);

            // Kiểm tra trạng thái phát hiện mục tiêu
            if (!hasAggro)
            {
                // Chỉ khi người chơi tiến vào trong cự ly phát hiện (<= detectionRadius) thì mới bắt đầu rượt và đánh
                if (distToPlayer <= detectionRadius)
                {
                    hasAggro = true;
                }
            }
            else
            {
                // Khi người chơi chạy ra xa quá tầm (>= loseAggroRadius) thì mất dấu, ngừng rượt và quay về đi dạo
                if (distToPlayer >= loseAggroRadius)
                {
                    hasAggro = false;
                }
            }

            if (hasAggro)
            {
                if (mode == AIMode.FleePlayer)
                {
                    HandleFleeing();
                }
                else
                {
                    HandleChasingAndAttackingPlayer(distToPlayer);
                }
                ApplyGroundSnapping();
                return;
            }
        }

        // 3. Nếu người chơi chưa tới gần hoặc đã chạy thoát: Boss đi tuần tra/dạo chơi quanh vị trí xuất phát
        HandlePatrolOrWander();
        ApplyGroundSnapping();
    }

    void LateUpdate()
    {
        // Khóa độ cao xương Hips sau khi Animator đã tính toán để triệt tiêu lỗi animation đẩy mesh lên trời
        if (lockHipsHeight && hipsTransform != null)
        {
            Vector3 pos = hipsTransform.localPosition;
            pos.y = initialHipsLocalY;
            hipsTransform.localPosition = pos;
        }
    }

    /// <summary>
    /// Xử lý bám đuổi và kích hoạt tấn công bằng Coroutine khi vào tầm
    /// </summary>
    private void HandleChasingAndAttackingPlayer(float distToPlayer)
    {
        if (playerTarget == null) return;

        isIdle = false;
        idleTimer = 0f;

        bool distanceMode = useDistanceBasedAttack || attackStyle == AttackStyle.DistanceBased;
        float attackLimit = distanceMode ? longAttackRange : attackRange;
        float stopRange = (distanceMode ? closeAttackRange : attackRange) * 0.85f;

        if (canAttack && distToPlayer <= attackLimit)
        {
            if (Time.time >= nextAttackAllowedTime)
            {
                StopMoving();
                FaceTarget(playerTarget.position);
                hasOpenedCombat = true;
                if (distanceMode) TriggerDistanceAttack(distToPlayer);
                else TriggerAttackByStyle();
                return;
            }

            if (distanceMode && !hasOpenedCombat)
            {
                StopMoving();
                FaceTarget(playerTarget.position);
                return;
            }
        }

        if (distToPlayer > stopRange) MoveTowards(playerTarget.position, stopRange);
        else
        {
            StopMoving();
            FaceTarget(playerTarget.position);
        }
    }

    public void TriggerDistanceAttack(float distance)
    {
        if (isAttacking || distance > longAttackRange) return;

        int attackIndex;
        if (distance <= closeAttackRange) attackIndex = Random.value < 0.5f ? 2 : 4;
        else if (distance > mediumAttackRange && Time.time >= nextMicrosoftAllowedTime)
        {
            attackIndex = 1;
            nextMicrosoftAllowedTime = Time.time + microsoftCooldown;
        }
        else attackIndex = 3;

        activeAttackCoroutine = StartCoroutine(SingleAttackRoutine(attackIndex));
    }

    /// <summary>
    /// Kích hoạt Coroutine tấn công theo phong cách đã chọn
    /// </summary>
    public void TriggerAttackByStyle()
    {
        if (isAttacking) return;

        float dist = playerTarget != null ? Vector3.Distance(transform.position, playerTarget.position) : 0f;

        if (useDistanceBasedAttack || attackStyle == AttackStyle.DistanceBased)
        {
            TriggerDistanceAttack(dist);
            return;
        }

        switch (attackStyle)
        {
            case AttackStyle.Random:
                int randAttack = Random.Range(1, 5); // 1, 2, 3 hoặc 4
                activeAttackCoroutine = StartCoroutine(SingleAttackRoutine(randAttack));
                break;

            case AttackStyle.Combo1234:
                activeAttackCoroutine = StartCoroutine(ComboAttackRoutine());
                break;

            case AttackStyle.SingleSpecific:
                activeAttackCoroutine = StartCoroutine(SingleAttackRoutine(specificAttackIndex));
                break;
        }
    }

    /// <summary>
    /// COROUTINE: Thực hiện 1 đòn tấn công chỉ định (Attack1..Attack4)
    /// </summary>
    public IEnumerator SingleAttackRoutine(int attackIndex)
    {
        isAttacking = true;
        skillFiredInCurrentAttack = false;
        StopMoving();

        if (playerTarget != null)
        {
            FaceTarget(playerTarget.position);
        }

        string attackName = "Attack" + attackIndex;

        // Gửi Trigger xuống Animator
        if (anim != null)
        {
            anim.SetTrigger(attackName);
            anim.CrossFadeInFixedTime(attackName, 0.15f);
        }

        // Chờ nhịp xuất chiêu (Windup)
        yield return new WaitForSeconds(0.35f);

        // Bảo hiểm: Tự kích hoạt skill nếu trong clip không có Animation Event
        if (!skillFiredInCurrentAttack)
        {
            ExecuteSkillByIndex(attackIndex);
        }

        float duration = attackIndex == 3 ? MoneyAttackDuration : GetAnimationLength(attackName, defaultAttackDuration);
        yield return new WaitForSeconds(Mathf.Max(0.1f, duration - 0.35f));
        if (attackIndex == 3)
        {
            StopRainMoney();
            anim?.CrossFadeInFixedTime("Idle", 0.15f);
        }

        // Kết thúc đòn đánh, chuyển sang trạng thái hồi chiêu (Cooldown) cho người chơi có thời gian phản công và thở
        isAttacking = false;
        skillFiredInCurrentAttack = false;
        activeAttackCoroutine = null;
        nextAttackAllowedTime = Time.time + attackCooldown;
    }

    /// <summary>
    /// COROUTINE: Thực hiện Combo liên hoàn 4 chiêu (Attack1 -> Attack2 -> Attack3 -> Attack4)
    /// </summary>
    public IEnumerator ComboAttackRoutine()
    {
        isAttacking = true;
        StopMoving();

        for (int i = 1; i <= 4; i++)
        {
            skillFiredInCurrentAttack = false;

            // Nếu người chơi chạy mất khỏi cự ly thì dừng combo
            if (playerTarget != null)
            {
                float currentDist = Vector3.Distance(transform.position, playerTarget.position);
                if (currentDist > attackRange * 1.6f)
                {
                    break;
                }
                FaceTarget(playerTarget.position);
            }

            string attackName = "Attack" + i;

            if (anim != null)
            {
                anim.SetTrigger(attackName);
                anim.CrossFadeInFixedTime(attackName, 0.12f);
            }

            yield return new WaitForSeconds(comboHitInterval);

            if (i == 3)
            {
                StopRainMoney();
            }
        }

        // Kết thúc chuỗi combo -> Bắt đầu thời gian hồi chiêu
        isAttacking = false;
        skillFiredInCurrentAttack = false;
        activeAttackCoroutine = null;
        nextAttackAllowedTime = Time.time + attackCooldown;
    }

    private void ExecuteSkillByIndex(int index)
    {
        if (index == 1)
        {
            ShootMicrosoft();
        }
        else if (index == 3)
        {
            RainMoney();
        }
    }

    // =========================================================================
    // CÁC HÀM GỌI TỪ ANIMATION EVENT (BẠN GẮN TRỰC TIẾP VÀO CLIP TRONG UNITY)
    // =========================================================================

    private float lastShootMicrosoftTime = -10f;

    /// <summary>
    /// Bắn ra Microsoft đâm thẳng về phía trước (Gắn vào Animation Event của Attack 1)
    /// Không xoay, bay đâm thẳng tắp theo mặt phẳng ngang, không bao giờ văng lên trời!
    /// </summary>
    public void ShootMicrosoft()
    {
        // Chống bắn đúp / spam: Cách nhau tối thiểu 0.8 giây mới cho bắn 1 lần
        if (Time.time - lastShootMicrosoftTime < 0.8f)
        {
            return;
        }
        lastShootMicrosoftTime = Time.time;
        skillFiredInCurrentAttack = true;

        if (microsoftPrefab == null)
        {
            Debug.LogWarning("[BillGatesAI] Chưa gán 'microsoftPrefab' trong Inspector!");
            return;
        }

        // 1. Tính hướng bắn (chỉ lấy mặt phẳng ngang X-Z)
        Vector3 shootDir = transform.forward;
        if (playerTarget != null)
        {
            Vector3 diff = playerTarget.position - transform.position;
            diff.y = 0f;
            if (diff.sqrMagnitude > 0.001f)
            {
                shootDir = diff.normalized;
            }
        }
        shootDir.y = 0f;
        shootDir.Normalize();

        // 2. Vị trí xuất phát (spawnPos)
        // Tìm độ cao mặt sàn bằng Raycast để luôn biết mặt đất ở đâu (loại trừ collider của chính mình)
        float groundLevel = transform.position.y;
        Vector3 rayOrigin = transform.position + Vector3.up * 2f;
        RaycastHit[] spawnHits = Physics.RaycastAll(rayOrigin, Vector3.down, 5f, groundLayer, QueryTriggerInteraction.Ignore);
        float nearestGround = float.PositiveInfinity;
        foreach (var h in spawnHits)
        {
            if (h.collider.transform == transform || h.collider.transform.IsChildOf(transform)) continue;
            if (h.normal.y < 0.55f || h.rigidbody || h.distance >= nearestGround) continue;
            nearestGround = h.distance;
            groundLevel = h.point.y;
        }

        Vector3 spawnPos;
        if (firePoint != null)
        {
            spawnPos = firePoint.position + shootDir * 1.5f;
            // Ép độ cao spawn luôn chuẩn trên mặt đất, bất kể firePoint có bị kéo âm dưới đất
            spawnPos.y = groundLevel + microsoftHeightAboveGround;
        }
        else
        {
            // Tự động căn chỉnh độ cao xuất phát trên mặt đất
            spawnPos = new Vector3(transform.position.x, groundLevel + microsoftHeightAboveGround, transform.position.z) + shootDir * 3.5f;
        }

        // Hướng quay: Khóa thẳng tắp theo hướng đâm ngang kết hợp góc bù trừ gốc của prefab
        Quaternion spawnRot = Quaternion.LookRotation(shootDir) * Quaternion.Euler(microsoftRotationOffset);

        GameObject msObj = Instantiate(microsoftPrefab, spawnPos, spawnRot);

        // Bỏ qua va chạm với chính Boss để không bị chặn ngay tại chỗ spawn
        Collider msCol = msObj.GetComponent<Collider>();
        if (msCol != null)
        {
            foreach (var bossCol in GetComponentsInChildren<Collider>())
            {
                if (bossCol != null) Physics.IgnoreCollision(msCol, bossCol, true);
            }
        }

        Rigidbody rb = msObj.GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = msObj.AddComponent<Rigidbody>();
        }

        rb.isKinematic = false;      // BẮT BUỘC TẮT KINEMATIC
        rb.useGravity = false;       // Bắn thẳng không rơi
        rb.freezeRotation = true;    // KHÓA QUAY: Khóa vật lý để không bị nghiêng hay chao đảo
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        // Vận tốc ép cứng chỉ bay ngang theo trục X-Z, Y bắt buộc bằng 0
        rb.linearVelocity = new Vector3(shootDir.x * microsoftSpeed, 0f, shootDir.z * microsoftSpeed);
        rb.angularVelocity = Vector3.zero; // Tuyệt đối không xoay

        // Gắn bộ điều khiển bay & phản đòn chuyên biệt
        var proj = msObj.GetComponent<GameUI.MicrosoftProjectile>() ?? msObj.AddComponent<GameUI.MicrosoftProjectile>();
        proj.Initialize(shootDir, microsoftSpeed);

        Destroy(msObj, microsoftLifeTime);
    }

    private float lastRainMoneyTime = -10f;

    /// <summary>
    /// Tạo cơn mưa tiền Dolla rơi từ trời xuống quanh Bill Gates (Gắn vào Animation Event của Attack 3).
    /// Tiền sẽ LIÊN TỤC RƠI CHO ĐẾN KHI HẾT ANIMATION ATTACK 3!
    /// </summary>
    public void RainMoney()
    {
        if (Time.time - lastRainMoneyTime < 0.8f)
        {
            return;
        }
        lastRainMoneyTime = Time.time;
        skillFiredInCurrentAttack = true;

        if (dollaPrefab == null)
        {
            Debug.LogWarning("[BillGatesAI] Chưa gán 'dollaPrefab' trong Inspector!");
            return;
        }

        moneyRainCenter = playerTarget ? playerTarget.position : transform.position;
        isRainingMoney = true;

        if (moneyRainCoroutine != null)
        {
            StopCoroutine(moneyRainCoroutine);
        }
        moneyRainCoroutine = StartCoroutine(RainMoneyUntilAnimationEndRoutine());
    }

    /// <summary>
    /// COROUTINE: Sinh tiền liên tục rơi cho đến khi animation Attack 3 kết thúc
    /// </summary>
    private IEnumerator RainMoneyUntilAnimationEndRoutine()
    {
        yield return new WaitForSeconds(0.05f);

        // Lấy thời lượng animation để làm mốc an toàn tối đa
        float maxDuration = MoneyAttackDuration;
        float timer = 0f;

        // Vòng lặp: Liên tục sinh tiền rơi chừng nào animation Attack 3 vẫn đang phát
        while (isRainingMoney && timer < maxDuration)
        {
            // Kiểm tra trạng thái Animator: Nếu đã rời state Attack3 hoặc chạy hết clip
            if (anim != null)
            {
                AnimatorStateInfo stateInfo = anim.GetCurrentAnimatorStateInfo(0);
                if (!stateInfo.IsName("Attack3") || (stateInfo.normalizedTime >= 1.0f && !stateInfo.loop))
                {
                    break;
                }
            }

            // Sinh tiền rơi từ trên trời
            SpawnSingleDollar();

            yield return new WaitForSeconds(moneySpawnInterval);
            timer += moneySpawnInterval;
        }

        isRainingMoney = false;
        moneyRainCoroutine = null;
    }

    private void SpawnSingleDollar()
    {
        if (dollaPrefab == null) return;

        // Vị trí ngẫu nhiên trong bán kính mưa tiền
        Vector2 randomCircle = Random.insideUnitCircle * moneyRainRadius;
        Vector3 spawnPos = moneyRainCenter + new Vector3(randomCircle.x, moneySpawnHeight, randomCircle.y);

        Quaternion randomRot = Random.rotation;

        GameObject dolla = Instantiate(dollaPrefab, spawnPos, randomRot);

        Rigidbody rb = dolla.GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = dolla.AddComponent<Rigidbody>();
        }

        rb.isKinematic = false;
        rb.useGravity = true;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        // Rơi thẳng đứng với chút bay lượn nhẹ
        rb.linearVelocity = Vector3.down * moneyFallSpeed + new Vector3(Random.Range(-1.5f, 1.5f), 0f, Random.Range(-1.5f, 1.5f));
        rb.angularVelocity = new Vector3(Random.Range(-5f, 5f), Random.Range(-5f, 5f), Random.Range(-5f, 5f));

        Destroy(dolla, moneyLifeTime);
    }

    /// <summary>
    /// Dừng cơn mưa tiền ngay lập tức (Gắn vào Animation Event ở khung hình cuối của clip Attack 3 nếu muốn)
    /// </summary>
    public void StopRainMoney()
    {
        isRainingMoney = false;

        if (moneyRainCoroutine != null)
        {
            StopCoroutine(moneyRainCoroutine);
            moneyRainCoroutine = null;
        }

        var bossSync = GetComponent<CoopNetwork.CoopBossSync>();
        if (bossSync != null && CoopNetwork.CoopNetworkManager.Instance != null && CoopNetwork.CoopNetworkManager.Instance.IsHost)
        {
            bossSync.TriggerBossAttack("StopRain");
        }
    }

    // Các tên gọi thay thế (Alias) tiện lợi khi gõ trong Animation Event:
    public void Attack1_ShootMicrosoft() => ShootMicrosoft();
    public void Attack3_RainMoney() => RainMoney();
    public void Attack1() => ShootMicrosoft();
    public void Attack3() => RainMoney();
    public void StopRain() => StopRainMoney();

    /// <summary>
    /// Hàm đa năng nhận tham số Int từ Animation Event (1: ShootMicrosoft, 3: RainMoney, 0: StopRain)
    /// </summary>
    public void OnAttackEvent(int attackType)
    {
        if (attackType == 1) ShootMicrosoft();
        else if (attackType == 3) RainMoney();
        else if (attackType == 0) StopRainMoney();
    }

    // =========================================================================
    // HỆ THỐNG DI CHUYỂN & TUẦN TRA
    // =========================================================================

    private void HandleFleeing()
    {
        if (playerTarget == null) return;

        isIdle = false;
        idleTimer = 0f;

        float dist = Vector3.Distance(transform.position, playerTarget.position);

        if (dist < fleeDistance)
        {
            Vector3 fleeDirection = (transform.position - playerTarget.position).normalized;
            Vector3 fleeTarget = transform.position + fleeDirection * 5f;
            MoveTowards(fleeTarget, stoppingDistance);
        }
        else
        {
            StopMoving();
        }
    }

    private void HandlePatrolOrWander()
    {
        if (isIdle)
        {
            StopMoving();
            idleTimer += Time.deltaTime;
            if (idleTimer >= currentIdleDuration)
            {
                isIdle = false;
                idleTimer = 0f;
                PickNewDestination();
            }
            return;
        }

        MoveTowards(currentTargetPos, stoppingDistance);

        float remainingDistance = GetRemainingDistanceToTarget(currentTargetPos);
        if (remainingDistance <= stoppingDistance)
        {
            StartIdle();
            return;
        }

        CheckStuck();
    }

    private void StartIdle()
    {
        isIdle = true;
        idleTimer = 0f;
        currentIdleDuration = Random.Range(minIdleTime, maxIdleTime);
        StopMoving();
    }

    private void PickNewDestination()
    {
        if (mode == AIMode.Waypoints && waypoints != null && waypoints.Length > 0)
        {
            if (waypoints[currentWaypointIndex] != null)
            {
                currentTargetPos = waypoints[currentWaypointIndex].position;
            }

            currentWaypointIndex++;
            if (currentWaypointIndex >= waypoints.Length)
            {
                currentWaypointIndex = loopWaypoints ? 0 : waypoints.Length - 1;
            }
        }
        else
        {
            Vector2 randomCircle = Random.insideUnitCircle * wanderRadius;
            Vector3 potentialPos = initialPosition + new Vector3(randomCircle.x, 0, randomCircle.y);

            if (agent != null && NavMesh.SamplePosition(potentialPos, out NavMeshHit hit, wanderRadius, NavMesh.AllAreas))
            {
                currentTargetPos = hit.position;
            }
            else
            {
                currentTargetPos = potentialPos;
            }
        }
    }

    private void MoveTowards(Vector3 target, float targetStoppingDistance)
    {
        if (isAttacking)
        {
            StopMoving();
            return;
        }

        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.speed = walkSpeed;
            agent.stoppingDistance = targetStoppingDistance;
            agent.SetDestination(target);

            bool isMoving = agent.velocity.sqrMagnitude > 0.05f && !agent.isStopped;
            SetWalkingAnimation(isMoving);
            return;
        }

        Vector3 direction = (target - transform.position);
        direction.y = 0;

        float distance = direction.magnitude;
        if (distance > targetStoppingDistance)
        {
            Vector3 moveDir = direction.normalized;
            FaceDirection(moveDir);

            Vector3 movement = moveDir * (walkSpeed * Time.deltaTime);

            if (characterController != null && characterController.enabled)
            {
                movement.y = Physics.gravity.y * Time.deltaTime;
                characterController.Move(movement);
            }
            else
            {
                transform.position += movement;
            }

            SetWalkingAnimation(true);
        }
        else
        {
            StopMoving();
        }
    }

    private void StopMoving()
    {
        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        SetWalkingAnimation(false);
    }

    private void SetWalkingAnimation(bool isWalking)
    {
        if (anim != null)
        {
            anim.SetBool(isWalkHash, isWalking);
        }
    }

    private void FaceDirection(Vector3 direction)
    {
        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }
    }

    public void FaceTarget(Vector3 targetWorldPos)
    {
        Vector3 dir = (targetWorldPos - transform.position);
        dir.y = 0f;
        FaceDirection(dir.normalized);
    }

    private float GetRemainingDistanceToTarget(Vector3 target)
    {
        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            if (!agent.pathPending)
            {
                return agent.remainingDistance;
            }
        }

        Vector3 diff = target - transform.position;
        diff.y = 0f;
        return diff.magnitude;
    }

    private void CheckStuck()
    {
        float distanceMoved = Vector3.Distance(transform.position, lastPosition);
        if (distanceMoved < StuckCheckThreshold)
        {
            stuckTimer += Time.deltaTime;
            if (stuckTimer >= MaxStuckTime)
            {
                stuckTimer = 0f;
                PickNewDestination();
            }
        }
        else
        {
            stuckTimer = 0f;
            lastPosition = transform.position;
        }
    }

    private void FindPlayerIfNeeded()
    {
        // 1. Tìm và cache tham chiếu tới 2 người chơi 3D nếu chưa có
        if (cachedObamaTrans == null)
        {
            var obama = FindFirstObjectByType<ObamaController>();
            if (obama != null)
            {
                cachedObamaTrans = obama.transform;
                cachedObamaHealth = obama.GetComponent<GameUI.CharacterHealth>();
            }
        }
        else if (cachedObamaHealth == null)
        {
            cachedObamaHealth = cachedObamaTrans.GetComponent<GameUI.CharacterHealth>();
        }

        if (cachedTrumpTrans == null)
        {
            var trump = FindFirstObjectByType<DonalTrumpController>();
            if (trump != null)
            {
                cachedTrumpTrans = trump.transform;
                cachedTrumpHealth = trump.GetComponent<GameUI.CharacterHealth>();
            }
        }
        else if (cachedTrumpHealth == null)
        {
            cachedTrumpHealth = cachedTrumpTrans.GetComponent<GameUI.CharacterHealth>();
        }

        // 2. Kiểm tra ai còn sống
        bool isObamaAlive = cachedObamaTrans != null && cachedObamaTrans.gameObject.activeInHierarchy && (cachedObamaHealth == null || !cachedObamaHealth.isDead);
        bool isTrumpAlive = cachedTrumpTrans != null && cachedTrumpTrans.gameObject.activeInHierarchy && (cachedTrumpHealth == null || !cachedTrumpHealth.isDead);

        // 3. Kiểm tra mục tiêu hiện tại có còn hợp lệ (còn sống) không
        bool currentTargetInvalid = (playerTarget == null) ||
            (playerTarget == cachedObamaTrans && !isObamaAlive) ||
            (playerTarget == cachedTrumpTrans && !isTrumpAlive);

        retargetTimer -= Time.deltaTime;

        // 4. Nếu mục tiêu hiện tại đã chết -> đổi ngay lập tức! Hoặc định kỳ 0.5s quét chọn người gần nhất
        if (currentTargetInvalid || retargetTimer <= 0f)
        {
            retargetTimer = 0.5f;

            if (isObamaAlive && isTrumpAlive)
            {
                // Cả 2 cùng sống: Ưu tiên tấn công người ở gần Bill Gates hơn
                float distObama = Vector3.Distance(transform.position, cachedObamaTrans.position);
                float distTrump = Vector3.Distance(transform.position, cachedTrumpTrans.position);

                playerTarget = (distTrump < distObama) ? cachedTrumpTrans : cachedObamaTrans;
            }
            else if (isTrumpAlive)
            {
                playerTarget = cachedTrumpTrans;
            }
            else if (isObamaAlive)
            {
                playerTarget = cachedObamaTrans;
            }
            else
            {
                playerTarget = null;
            }
        }
    }

    private void ApplyGroundSnapping()
    {
        if (!snapToGround) return;

        // Bắn tia từ độ cao 20m xuống để luôn tìm thấy mặt đất
        // QUAN TRỌNG: Dùng RaycastAll và loại trừ collider của CHÍNH MÌNH để không bị giật nhảy lên trời
        Vector3 rayStart = new Vector3(transform.position.x, 20f, transform.position.z);
        RaycastHit[] hits = Physics.RaycastAll(rayStart, Vector3.down, 50f, groundLayer);

        float bestGroundY = float.MinValue;
        bool foundGround = false;

        for (int i = 0; i < hits.Length; i++)
        {
            var h = hits[i];
            // Bỏ qua collider của chính Bill Gates và các con của Bill Gates
            if (h.collider.transform == transform || h.collider.transform.IsChildOf(transform))
            {
                continue;
            }

            if (h.point.y > bestGroundY)
            {
                bestGroundY = h.point.y;
                foundGround = true;
            }
        }

        if (foundGround)
        {
            Vector3 pos = transform.position;
            pos.y = bestGroundY + groundOffset;
            transform.position = pos;
        }
    }

    private void FindHipsBone()
    {
        if (anim != null && anim.isHuman)
        {
            hipsTransform = anim.GetBoneTransform(HumanBodyBones.Hips);
        }

        if (hipsTransform == null)
        {
            hipsTransform = FindDeepChild(transform, "Hips");
        }

        if (hipsTransform != null)
        {
            initialHipsLocalY = hipsTransform.localPosition.y;
        }
    }

    private Transform FindDeepChild(Transform parent, string nameContains)
    {
        foreach (Transform child in parent)
        {
            if (child.name.ToLower().Contains(nameContains.ToLower()))
            {
                return child;
            }
            Transform found = FindDeepChild(child, nameContains);
            if (found != null) return found;
        }
        return null;
    }

    private float GetAnimationLength(string clipName, float fallback)
    {
        if (anim != null && anim.runtimeAnimatorController != null)
        {
            foreach (AnimationClip clip in anim.runtimeAnimatorController.animationClips)
            {
                if (clip.name.Equals(clipName, System.StringComparison.OrdinalIgnoreCase))
                {
                    return clip.length;
                }
            }
        }
        return fallback;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = Application.isPlaying ? initialPosition : transform.position;

        // Bán kính đi dạo (Xanh dương)
        Gizmos.color = new Color(0f, 0.7f, 1f, 0.3f);
        Gizmos.DrawWireSphere(center, wanderRadius);

        // Bán kính phát hiện (Vàng)
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        // Bán kính tầm đánh
        if (useDistanceBasedAttack || attackStyle == AttackStyle.DistanceBased)
        {
            // Tầm gần (Đỏ) - Attack 2 / Attack 4
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, closeAttackRange);

            // Tầm trung (Cam) - Attack 3 (Mưa Dollar)
            Gizmos.color = new Color(1f, 0.5f, 0f);
            Gizmos.DrawWireSphere(transform.position, mediumAttackRange);

            // Tầm xa (Xanh lơ) - Attack 1 (Bắn Microsoft)
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, longAttackRange);
        }
        else
        {
            // Bán kính tầm đánh cũ (Đỏ)
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }

        // Bán kính mưa tiền Attack 3 (Xanh ngọc / Cyan)
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, moneyRainRadius);

        // Đích đến hiện tại (Xanh lá)
        if (Application.isPlaying)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(currentTargetPos, 0.4f);
            Gizmos.DrawLine(transform.position, currentTargetPos);
        }

        // Waypoints (Tím)
        if (waypoints != null && waypoints.Length > 0)
        {
            Gizmos.color = Color.magenta;
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] != null)
                {
                    Gizmos.DrawSphere(waypoints[i].position, 0.3f);
                    if (i < waypoints.Length - 1 && waypoints[i + 1] != null)
                    {
                        Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
                    }
                    else if (loopWaypoints && waypoints[0] != null)
                    {
                        Gizmos.DrawLine(waypoints[i].position, waypoints[0].position);
                    }
                }
            }
        }
    }
}
