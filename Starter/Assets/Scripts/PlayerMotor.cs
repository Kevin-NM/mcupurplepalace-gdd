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
    // 新校園的距離約為舊版兩倍，室外走快一點；三座舊宮殿維持原本速度。
    private const float outdoorPace = 1.45f;

    private CharacterController controller;
    private float pitch;
    private float verticalSpeed;
    private float stride;
    private bool skipLook = true;

#if UNITY_EDITOR || UNITY_STANDALONE_WIN
    // Some desktop clients deliver a character without any keyboard state change.
    private Keyboard textKeyboard;
    private char typed;
    private Vector3 tapDirection;
    private bool tapRun;
    private float tapRemaining;

    private void OnText(char ch)
    {
        if (Application.isFocused && Cursor.lockState == CursorLockMode.Locked &&
            !textKeyboard.ctrlKey.isPressed && !textKeyboard.altKey.isPressed)
            typed = ch;
    }

    private void ClearTap()
    {
        typed = '\0';
        tapRemaining = 0f;
    }

    private void OnZoneChanged(PalaceId _) => ClearTap();

    private void ApplyTextTap(Keyboard keyboard, ref Vector3 input)
    {
        if (keyboard != textKeyboard)
        {
            if (textKeyboard != null) textKeyboard.onTextInput -= OnText;
            textKeyboard = keyboard;
            if (keyboard != null) keyboard.onTextInput += OnText;
            ClearTap();
        }
        if (keyboard == null || input != Vector3.zero || keyboard.anyKey.wasPressedThisFrame)
        {
            ClearTap();
            return;
        }
        Vector3 direction = char.ToLowerInvariant(typed) switch
        {
            'w' => Vector3.forward,
            's' => Vector3.back,
            'a' => Vector3.left,
            'd' => Vector3.right,
            _ => Vector3.zero
        };
        if (direction != Vector3.zero)
        {
            tapDirection = direction;
            tapRun = char.IsUpper(typed);
            // Bound text-only movement even if walking is disabled or slowed.
            tapRemaining = 1f / 3f;
        }
        typed = '\0';
        if (tapRemaining <= 0f) return;
        input = tapDirection;
        IsMoving = true;
        IsRunning = AllowRun && tapRun;
        if (Time.deltaTime > tapRemaining) input *= tapRemaining / Time.deltaTime;
        tapRemaining -= Time.deltaTime;
    }
#endif

    private void OnApplicationFocus(bool focused)
    {
        skipLook = true;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
        ClearTap();
#endif
    }

    private void OnEnable()
    {
        controller = GetComponent<CharacterController>();
        PlayerContext.Root = transform;
        PlayerContext.Motion = this;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
        PlayerContext.ZoneChanged += OnZoneChanged;
        GameEvents.PlayerCaught += OnZoneChanged;
#endif
    }

    private void OnDisable()
    {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
        PlayerContext.ZoneChanged -= OnZoneChanged;
        GameEvents.PlayerCaught -= OnZoneChanged;
        if (textKeyboard != null) textKeyboard.onTextInput -= OnText;
        textKeyboard = null;
        ClearTap();
#endif
        IsMoving = IsRunning = false;
        stride = 0f;
        verticalSpeed = 0f;
        if (!ReferenceEquals(PlayerContext.Motion, this)) return;
        PlayerContext.Motion = null;
        PlayerContext.Root = null;
        SetCursor(false);
    }

    public void ResetPitch()
    {
        pitch = verticalSpeed = 0;
        skipLook = true;
        if (cameraPivot) cameraPivot.localRotation = Quaternion.identity;
    }

    private void Start()
    {
        SetCursor(true);
        gameObject.AddComponent<DisplaySettingsMenu>();
    }

    private static void SetCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private void Update()
    {
        IsRunning = IsMoving = false;
        if (PlayerContext.PanelOpen || PurificationDirector.Playing || DebugWeatherToggle.Visible)
        {
            stride = 0f;
            skipLook = true;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            ClearTap();
#endif
            return;
        }
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            stride = 0f;
            SetCursor(false);
            return;
        }
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            stride = 0f;
            skipLook = true;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            ClearTap();
#endif
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) SetCursor(true);
            return;
        }

        if (mouse != null && !skipLook)
        {
            Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            // A cursor warp can arrive as a single large relative motion.
            if (delta.sqrMagnitude > 90f * 90f) delta = Vector2.zero;
#endif
            transform.Rotate(0f, delta.x, 0f);
            pitch = Mathf.Clamp(pitch - delta.y, -pitchLimit, pitchLimit);
            if (cameraPivot) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
        skipLook = false;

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

#if UNITY_EDITOR || UNITY_STANDALONE_WIN
        ApplyTextTap(keyboard, ref input);
#endif
        // Immediate walking and braking, with a short blend when Shift changes.
        stride = IsMoving && AllowRun ? Mathf.MoveTowards(stride, IsRunning ? 1f : 0f, Time.deltaTime / .12f) : 0f;
        float speed = Mathf.Lerp(walkSpeed, runSpeed, stride) * SpeedMultiplier * (PlayerContext.Zone == PalaceId.None ? outdoorPace : 1f);
        Vector3 velocity = transform.TransformDirection(Vector3.ClampMagnitude(input, 1f)) * speed;
        if (controller.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        verticalSpeed += gravity * Time.deltaTime;
        velocity.y = verticalSpeed;
        controller.Move(velocity * Time.deltaTime);
    }
}
