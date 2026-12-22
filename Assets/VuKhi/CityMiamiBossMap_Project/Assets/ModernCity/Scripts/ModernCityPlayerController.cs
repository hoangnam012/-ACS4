using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed class ModernCityPlayerController : MonoBehaviour
{
    public float walkSpeed = 7.5f;
    public float sprintSpeed = 12f;
    public float jumpHeight = 1.65f;
    public float gravity = -24f;
    private CharacterController motor;
    private float verticalSpeed;
    private Camera viewCamera;

    private void Awake()
    {
        motor = GetComponent<CharacterController>();
        viewCamera = Camera.main;
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        var x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
        var z = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);
        var input = new Vector3(x, 0f, z);
        if (input.sqrMagnitude > 1f) input.Normalize();
        var yaw = viewCamera != null ? viewCamera.transform.eulerAngles.y : transform.eulerAngles.y;
        var forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        var right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
        var direction = forward * input.z + right * input.x;
        var sprinting = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
        motor.Move(direction * (sprinting ? sprintSpeed : walkSpeed) * Time.deltaTime);
        if (motor.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        if (motor.isGrounded && keyboard.spaceKey.wasPressedThisFrame) verticalSpeed = Mathf.Sqrt(jumpHeight * -2f * gravity);
        verticalSpeed += gravity * Time.deltaTime;
        motor.Move(Vector3.up * verticalSpeed * Time.deltaTime);
        if (direction.sqrMagnitude > 0.01f)
        {
            var targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 12f * Time.deltaTime);
        }
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        GUI.Box(new Rect(18f, 18f, 525f, 40f), "WASD / Arrows: move    Shift: sprint    Space: jump    Right-click: capture mouse    Esc: release");
    }
}
