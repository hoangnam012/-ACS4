using System.Collections;
using UnityEngine;
using CoopNetwork;

public class DonalTrumpController : MonoBehaviour
{
    [Header("Camera")]
    public Transform mainCamera;

    [Header("Thông số di chuyển")]
    public float walkSpeed = 3f;
    public float runSpeed = 6.5f;
    public float turnSpeed = 15f;

    [Header("Vũ khí")]
    public GameObject baoGiay;
    public GameObject baoGiayPrefab;

    public GameObject hamburgerPrefab;
    public float tocDoNem = 0.15f; // Cứ 0.15 giây ném 1 cái Hamburger
    private bool isThrowingBurger = false;
    public Transform hamburgerSpawnPoint;

    public Transform firePoint;
    public GameObject hambuger;
    
    public GameObject hangRaoPrefab;

    [Header("Thời gian ngưng đọng")]
    public float timeStopDuration = 4f;



    private bool isArmed = false;

    private Animator anim;
    private float actualSpeed;


    void Start()
    {
        anim = GetComponent<Animator>();

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        if (!mainCamera && Camera.main) mainCamera = Camera.main.transform;

        if (baoGiay != null) baoGiay.SetActive(false);
    }

    void Update()
    {
        if (GameUI.MissionVictory.IsShowing) return;
        // Chặn di chuyển khi đang tung chiêu tấn công
        AnimatorStateInfo stateInfo = anim.GetCurrentAnimatorStateInfo(0);
        bool isAttacking = stateInfo.IsName("Attack1") || stateInfo.IsName("Attack2") || stateInfo.IsName("Attack3") || stateInfo.IsName("AttackSpecial");

        HandleWeaponInput();

        if (!isAttacking && mainCamera)
        {
            HandleMovement();
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None; // Hoặc Cursor.lockState = CursorLockMode.None;
        }
    }

    void HandleWeaponInput()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            isArmed = !isArmed;
            anim.SetBool("isArmed", isArmed);
            if (baoGiay != null) baoGiay.SetActive(isArmed);

            anim.SetBool("isWalk", false);
            anim.SetBool("isRun", false);
        }

        if (Input.GetKeyDown(KeyCode.Mouse0) && isArmed)
        {
            anim.SetTrigger("Attack1");
        }

        if (Input.GetKeyDown(KeyCode.Q) && isArmed)
        {
            anim.SetTrigger("Attack2");
        }

        if (Input.GetKeyDown(KeyCode.E) && isArmed)
        {
            anim.SetTrigger("Attack3");
        }

        if (Input.GetKeyDown(KeyCode.R) && isArmed && !GameUI.TrumpTimeStop.IsActive)
        {
            anim.SetTrigger("AttackSpecial");
            if (baoGiay != null) baoGiay.SetActive(false); // Cất gậy tạm thời lúc niệm chú
        }
    }

    void HandleMovement()
    {
        float dt = GameUI.TrumpTimeStop.IsActive ? Time.unscaledDeltaTime : Time.deltaTime;
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveY = Input.GetAxisRaw("Vertical");

        Vector3 camForward = mainCamera.forward;
        Vector3 camRight = mainCamera.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector3 moveDir = (camForward * moveY + camRight * moveX).normalized;

        if (moveDir.magnitude >= 0.1f)
        {
            bool isHoldingShift = Input.GetKey(KeyCode.LeftShift);
            float targetSpeed = isHoldingShift ? runSpeed : walkSpeed;

            actualSpeed = Mathf.MoveTowards(actualSpeed, targetSpeed, 15f * dt);

            float targetAngle = Mathf.Atan2(moveDir.x, moveDir.z) * Mathf.Rad2Deg;
            Quaternion targetRotation = Quaternion.Euler(0f, targetAngle, 0f);
            transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, turnSpeed * dt);

            PedestrianGround.Move(transform, moveDir * actualSpeed * dt);

            // Gửi lệnh di chuyển xuống Animator
            // Nếu đang cầm gậy (isArmed = true), chỉ cần bật "isWalk" là Animator tự hiểu quăng vào animation di chuyển cầm gậy của mày
            if (isHoldingShift && !isArmed)
            {
                anim.SetBool("isWalk", false);
                anim.SetBool("isRun", true);
            }
            else
            {
                anim.SetBool("isWalk", true);
                anim.SetBool("isRun", false);
            }
        }
        else
        {
            actualSpeed = 0f;
            anim.SetBool("isWalk", false);
            anim.SetBool("isRun", false);
        }
    }
    public void ThrowBaoGiay()
    {
        if (baoGiayPrefab != null && firePoint != null)
        {
            // 1. Tạo ra tờ báo tại đúng vị trí tay Trump
            GameObject bao = Instantiate(baoGiayPrefab, firePoint.position, firePoint.rotation);
            bao.GetComponentInChildren<GameUI.WeaponDamage>()?.SetProjectileOwner(gameObject);

            // 2. Lấy Rigidbody của tờ báo để ném bay đi
            Rigidbody rb = bao.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                // Bắn thẳng về phía trước mặt Trump với tốc độ 15f (có thể chỉnh lại cho vừa ý)
                rb.linearVelocity = transform.forward * 30f;

                // Thêm tí hiệu ứng xoay xoay cho tờ báo bay giống Shuriken
                rb.angularVelocity = new Vector3(0, 10f, 0);
            }

            // 3. Cho tờ báo tự hủy sau 3 giây để không bị rác game
            Destroy(bao, 3f);
        }
    }
    public void DropHangRao()
    {
        if (hangRaoPrefab != null)
        {
            // 1. Tính toán vị trí: Cách mặt Trump 4 mét, rớt từ độ cao 10 mét trên trời
            Vector3 spawnPos = transform.position + (transform.forward * 4f) + (Vector3.up * 10f);

            Quaternion spawnRot = transform.rotation * Quaternion.Euler(-90f, 0f, 0f);

            // 2. Spawn bức tường, giữ nguyên hướng quay mặt của Trump để tường chắn ngang
            GameObject wall = Instantiate(hangRaoPrefab, spawnPos, spawnRot);
            wall.GetComponentInChildren<GameUI.WeaponDamage>()?.SetProjectileOwner(gameObject);

            Rigidbody rb = wall.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.constraints = RigidbodyConstraints.FreezeRotation;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                // 3. Thay vì để trọng lực kéo rơi rề rề, ta ép nó lao thẳng xuống đất với tốc độ bàn thờ!
                rb.linearVelocity = Vector3.down * 20f;
            }

            // Gắn TrumpBarrier để chặn mọi đòn và hất văng ngược ra
            var barrier = wall.GetComponent<GameUI.TrumpBarrier>() ?? wall.AddComponent<GameUI.TrumpBarrier>();

            // 4. Hàng rào tồn tại 8 giây rồi tự biến mất để không làm kẹt map
            Destroy(wall, 8f);
        }
    }
    public void ActivateTimeStop()
    {
        if (!isActiveAndEnabled || !GameUI.CombatDamageHelper.OwnsPlayerCombat(gameObject) ||
            !GameUI.TrumpTimeStop.TryBegin(this)) return;

        var network = CoopNetworkManager.Instance;
        if (network && (network.CurrentRole == NetworkRole.Client || network.HasConnectedGuest))
            network.SendCombatAction(1, GameUI.TrumpTimeStop.CastAction, 0f);
    }

    public void ResetWeapon()
    {
        // Gọi bằng Animation Event ở khung hình cuối của skill R để hiện lại gậy
        if (isArmed && baoGiay != null)
        {
            baoGiay.SetActive(true);
        }
    }
    public void ActiveWeapon()
    {
        // Gọi bằng Animation Event ở khung hình cuối của skill R để hiện lại gậy
        if (isArmed && baoGiay != null)
        {
            baoGiay.SetActive(false);
        }
    }
    public void StartThrowingBurger()
    {
        isThrowingBurger = true;
        StartCoroutine(SpawnHamburgerRoutine());
    }
    public void StopThrowingBurger()
    {
        isThrowingBurger = false; // Tắt công tắc, tự động ngưng xả Hamburger
    }
    private IEnumerator SpawnHamburgerRoutine()
    {
        while (isThrowingBurger)
        {
            if (hamburgerPrefab != null && hamburgerSpawnPoint != null)
            {
                // Tạo Hamburger ở tay
                GameObject burger = Instantiate(hamburgerPrefab, hamburgerSpawnPoint.position, hamburgerSpawnPoint.rotation);

                Rigidbody rb = burger.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.isKinematic = false;
                    // Lực ném Parabol: Bắn thẳng tới trước + Hơi hất lên trên
                    Vector3 throwForce = (transform.forward * 12f) ;
                    rb.AddForce(throwForce, ForceMode.Impulse);

                    // Cho Hamburger xoay lộn xộn trên không khí
                    rb.angularVelocity = new Vector3(Random.Range(-10f, 10f), Random.Range(-10f, 10f), Random.Range(-10f, 10f));
                }

                // Hủy Hamburger sau 4 giây để dọn rác
                Destroy(burger, 4f);
            }

            // Đợi một khoảng thời gian (0.15 giây) rồi vòng lặp quay lại ném cái tiếp theo
            yield return new WaitForSeconds(tocDoNem);
        }
    }
}