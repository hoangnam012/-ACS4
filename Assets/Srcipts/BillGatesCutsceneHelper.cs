using UnityEngine;

/// <summary>
/// Helper để gắn vào BillGatesDongThe, giúp Timeline Signal
/// kích hoạt animation (KhieuKhich, TungChieu, Idle) đúng 1 lần duy nhất,
/// loại bỏ hoàn toàn lỗi lặp lại đúp 2 lần.
/// </summary>
public class BillGatesCutsceneHelper : MonoBehaviour
{
    private Animator anim;
    private float lastKhieuTime = -10f;
    private float lastTungTime = -10f;
    private const float CooldownWindow = 1.2f;

    void Awake()
    {
        anim = GetComponent<Animator>();
        if (anim == null) anim = GetComponentInChildren<Animator>();
    }

    /// <summary>
    /// Kích hoạt animation Khiêu Khích (chỉ phát đúng 1 lần)
    /// </summary>
    public void PlayKhieuKhich()
    {
        // Chống lặp đúp: Nếu vừa gọi trong vòng 1.2s thì bỏ qua
        if (Time.time - lastKhieuTime < CooldownWindow) return;
        lastKhieuTime = Time.time;

        if (anim == null) anim = GetComponent<Animator>();
        if (anim != null)
        {
            // Reset trigger để không bị tồn đọng kích hoạt lần 2 khi hết animation
            anim.ResetTrigger("isKhieu");
            anim.ResetTrigger("isTung");

            // Chuyển thẳng vào State KhieuKhich mượt mà
            anim.CrossFadeInFixedTime("KhieuKhich", 0.12f);
            Debug.Log("<color=yellow>[Timeline Signal] Bill Gates Đóng Thế -> KHIÊU KHÍCH (1 LẦN DUY NHẤT)!</color>");
        }
    }

    /// <summary>
    /// Kích hoạt animation Tung Chiêu (chỉ phát đúng 1 lần)
    /// </summary>
    public void PlayTungChieu()
    {
        // Chống lặp đúp
        if (Time.time - lastTungTime < CooldownWindow) return;
        lastTungTime = Time.time;

        if (anim == null) anim = GetComponent<Animator>();
        if (anim != null)
        {
            anim.ResetTrigger("isKhieu");
            anim.ResetTrigger("isTung");

            // Chuyển thẳng vào State TungChieu
            anim.CrossFadeInFixedTime("TungChieu", 0.12f);
            Debug.Log("<color=red>[Timeline Signal] Bill Gates Đóng Thế -> TUNG CHIÊU (1 LẦN DUY NHẤT)!</color>");
        }
    }

    /// <summary>
    /// Quay trở về trạng thái Idle đứng yên
    /// </summary>
    public void PlayIdle()
    {
        if (anim == null) anim = GetComponent<Animator>();
        if (anim != null)
        {
            anim.ResetTrigger("isKhieu");
            anim.ResetTrigger("isTung");
            anim.CrossFadeInFixedTime("Idle", 0.15f);
            Debug.Log("<color=cyan>[Timeline Signal] Bill Gates Đóng Thế -> IDLE</color>");
        }
    }
}
