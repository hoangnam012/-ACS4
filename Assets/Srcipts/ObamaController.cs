using UnityEngine;

public class ObamaController : MonoBehaviour
{
    [Header("Camera")]
    public Transform mainCamera;

    [Header("Thông số di chuyển")]
    public float walkSpeed = 3f;
    public float runSpeed = 6.5f;
    public float turnSpeed = 15f;

    [Header("Vũ khí")]
    public GameObject bongChay;
    private bool isArmed = false;

    private Animator anim;
    private float actualSpeed;

    [Header("Skill Wi-Fi Rơi Từ Trời")]
    public GameObject wifiPrefab;

    void Start()
    {
        anim = GetComponent<Animator>();

        if (mainCamera == null) mainCamera = Camera.main.transform;

        if (bongChay != null) bongChay.SetActive(false);

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        if (GameUI.MissionVictory.IsShowing) return;
        // Chặn di chuyển khi đang tung chiêu tấn công
        AnimatorStateInfo stateInfo = anim.GetCurrentAnimatorStateInfo(0);
        bool isAttacking = stateInfo.IsName("Attack1") || stateInfo.IsName("Attack2") || stateInfo.IsName("Attack3") || stateInfo.IsName("AttackWifi");

        HandleWeaponInput();

        if (!isAttacking)
        {
            HandleMovement();
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
    }

    void HandleWeaponInput()
    {
        // Bấm Space để rút/cất gậy
        if (Input.GetKeyDown(KeyCode.Space))
        {
            isArmed = !isArmed;
            anim.SetBool("isArmed", isArmed);
            if (bongChay != null) bongChay.SetActive(isArmed);

            anim.SetBool("isWalk", false);
            anim.SetBool("isRun", false);
        }

        // Bấm chuột trái để chém 1
        if (Input.GetKeyDown(KeyCode.Mouse0) && isArmed)
        {
            anim.SetTrigger("Attack1");
        }

        // Bấm Q để chém 2
        if (Input.GetKeyDown(KeyCode.Q) && isArmed)
        {
            anim.SetTrigger("Attack2");
        }

        // Bấm E để chém 3
        if (Input.GetKeyDown(KeyCode.E) && isArmed)
        {
            anim.SetTrigger("Attack3");
        }

        // Bấm R để gọi cục Wi-Fi rớt từ trên trời xuống
        if (Input.GetKeyDown(KeyCode.R) && isArmed)
        {
            anim.SetTrigger("AttackWifi");
            if (bongChay != null) bongChay.SetActive(false); // Cất gậy tạm thời lúc niệm chú
        }
    }

    void HandleMovement()
    {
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

            actualSpeed = Mathf.MoveTowards(actualSpeed, targetSpeed, 15f * Time.deltaTime);

            float targetAngle = Mathf.Atan2(moveDir.x, moveDir.z) * Mathf.Rad2Deg;
            Quaternion targetRotation = Quaternion.Euler(0f, targetAngle, 0f);
            transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);

            PedestrianGround.Move(transform, moveDir * actualSpeed * Time.deltaTime);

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

    public void ThrowWifi()
    {
        if (wifiPrefab != null)
        {
            Vector3 spawnPosition = transform.position + (transform.forward * 3f) + (Vector3.up * 7f);

            // 1. Tạo cục Wi-Fi ở trên trời
            GameObject wifiObj = Instantiate(wifiPrefab, spawnPosition, Quaternion.identity);
            wifiObj.GetComponentInChildren<GameUI.WeaponDamage>()?.SetProjectileOwner(gameObject);

            // 2. Thêm lực rơi và xoay vòng vòng
            Rigidbody rb = wifiObj.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = transform.forward * 2f;
                rb.angularVelocity = new Vector3(Random.Range(-5f, 5f), Random.Range(-5f, 5f), Random.Range(-5f, 5f));
            }
        }
    }

    public void ResetWeapon()
    {
        // Gọi bằng Animation Event ở khung hình cuối của skill R để hiện lại gậy
        if (isArmed && bongChay != null)
        {
            bongChay.SetActive(true);
        }
    }
}