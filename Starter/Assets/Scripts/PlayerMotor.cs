using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMotor : MonoBehaviour, IPlayerMotion
{
    public Transform cameraPivot;
    public float walkSpeed = 3f;
    public float runSpeed = 5.5f;
    public float mouseSensitivity = 0.1f;
    public float gravity = -20f;
    public float pitchLimit = 80f;
    public bool IsMoving { get; private set; }
    public bool IsRunning { get; private set; }
    public bool AllowRun { get; set; } = true;
    public float SpeedMultiplier { get; set; } = 1f;

    private CharacterController controller;
    private float pitch;
    private float verticalSpeed;

    private void OnEnable()
    {
        controller = GetComponent<CharacterController>();
        PlayerContext.Root = transform;
        PlayerContext.Motion = this;
    }

    private void OnDisable()
    {
        IsMoving = IsRunning = false;
        verticalSpeed = 0f;
        if (!ReferenceEquals(PlayerContext.Motion, this)) return;
        PlayerContext.Motion = null;
        PlayerContext.Root = null;
        SetCursor(false);
    }

    private void Start() => SetCursor(true);

    private static void SetCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        IsRunning = IsMoving = false;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            SetCursor(false);
            return;
        }
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) SetCursor(true);
            return;
        }

        if (mouse != null)
        {
            Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;
            transform.Rotate(0f, delta.x, 0f);
            pitch = Mathf.Clamp(pitch - delta.y, -pitchLimit, pitchLimit);
            if (cameraPivot) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        if (!controller || !controller.enabled) return;
        Vector3 input = Vector3.zero;
        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed) input.z++;
            if (keyboard.sKey.isPressed) input.z--;
            if (keyboard.dKey.isPressed) input.x++;
            if (keyboard.aKey.isPressed) input.x--;
            IsMoving = input.sqrMagnitude > 0.01f;
            IsRunning = IsMoving && AllowRun && keyboard.shiftKey.isPressed;
        }

        float speed = (IsRunning ? runSpeed : walkSpeed) * SpeedMultiplier;
        Vector3 velocity = transform.TransformDirection(input.normalized) * speed;
        if (controller.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        verticalSpeed += gravity * Time.deltaTime;
        velocity.y = verticalSpeed;
        controller.Move(velocity * Time.deltaTime);
    }
}
