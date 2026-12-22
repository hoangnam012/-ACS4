using UnityEngine;
using UnityEngine.InputSystem;

public sealed class ModernCityFollowCamera : MonoBehaviour
{
    public Transform target;
    public float distance = 9.5f;
    public float height = 6.5f;
    public float lookHeight = 1.4f;
    private float yaw;
    private float pitch = 16f;

    private void Start()
    {
        if (target != null) yaw = target.eulerAngles.y;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void LateUpdate()
    {
        if (target == null) return;
        var mouse = Mouse.current;
        var keyboard = Keyboard.current;
        if (mouse != null && mouse.rightButton.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
        {
            var delta = mouse.delta.ReadValue();
            yaw += delta.x * 0.12f;
            pitch = Mathf.Clamp(pitch - delta.y * 0.10f, -12f, 48f);
            distance = Mathf.Clamp(distance - mouse.scroll.ReadValue().y * 0.003f, 4.5f, 16f);
        }
        var rotation = Quaternion.Euler(pitch, yaw, 0f);
        var focus = target.position + Vector3.up * lookHeight;
        var desired = focus + rotation * new Vector3(0f, height * 0.25f, -distance);
        transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-10f * Time.deltaTime));
        transform.rotation = Quaternion.LookRotation(focus - transform.position, Vector3.up);
    }
}
