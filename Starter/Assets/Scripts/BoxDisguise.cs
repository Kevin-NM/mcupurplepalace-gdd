using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DefaultExecutionOrder(-10)]
public class BoxDisguise : MonoBehaviour, IConcealment
{
    [Range(0f, 1f)] public float boxSpeedMultiplier = 0.5f;
    [Range(0f, 1f)] public float movingVisibility = 0.5f;
    [Min(0f)] public float overheatCooldown = 3f;
    public GameObject boxOverlay;
    public Image heatBar;
    public TMP_Text statusText;
    [SerializeField] private bool useSystemFont;

    public bool InBox { get; private set; }
    public float VisibilityFactor => !InBox ? 1f :
        PlayerContext.Motion?.IsMoving == true ? movingVisibility : 0f;
    public bool Overheated => cooldown > 0f;
    public float HeatSeconds { get; private set; }

    private float cooldown;
    private TMP_FontAsset systemFont;
    private IPlayerMotion slowedMotion;
#if UNITY_EDITOR
    private Keyboard textKeyboard;
    private bool typedC;

    private void OnText(char ch)
    {
        if ((ch == 'c' || ch == 'C') && Application.isFocused &&
            Cursor.lockState == CursorLockMode.Locked &&
            !textKeyboard.ctrlKey.isPressed && !textKeyboard.altKey.isPressed)
            typedC = true;
    }
#endif

    private void Awake()
    {
        if (!statusText || !useSystemFont) return;
        systemFont = TMP_FontAsset.CreateFontAsset("Microsoft JhengHei", "Regular", 60);
        if (systemFont) statusText.font = systemFont;
    }

    private void OnEnable()
    {
        PlayerContext.Concealment = this;
        SetBox(false);
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        if (textKeyboard != null) textKeyboard.onTextInput -= OnText;
        textKeyboard = null;
        typedC = false;
#endif
        SetBox(false);
        if (ReferenceEquals(PlayerContext.Concealment, this)) PlayerContext.Concealment = null;
        if (heatBar) heatBar.gameObject.SetActive(false);
        if (statusText) statusText.text = "";
    }

    private void OnDestroy()
    {
        if (systemFont) Destroy(systemFont);
    }

    public void SetBox(bool on)
    {
        if (on && (!isActiveAndEnabled || Overheated)) return;
        InBox = on;
        if (on)
        {
            slowedMotion = PlayerContext.Motion;
            if (slowedMotion != null)
            {
                slowedMotion.SpeedMultiplier = boxSpeedMultiplier;
                slowedMotion.AllowRun = false;
            }
        }
        else if (slowedMotion != null)
        {
            slowedMotion.SpeedMultiplier = 1f;
            slowedMotion.AllowRun = true;
            slowedMotion = null;
        }
        if (boxOverlay) boxOverlay.SetActive(on);
        RefreshUI();
    }

    private void Update()
    {
        if (PlayerContext.PanelOpen || PurificationDirector.Playing || DebugWeatherToggle.Visible) return;
        cooldown = Mathf.Max(0f, cooldown - Time.deltaTime);
        var keyboard = Keyboard.current;
        bool toggle = keyboard?.cKey.wasPressedThisFrame == true ||
            Mouse.current?.rightButton.wasPressedThisFrame == true;
#if UNITY_EDITOR
        if (keyboard != textKeyboard)
        {
            if (textKeyboard != null) textKeyboard.onTextInput -= OnText;
            textKeyboard = keyboard;
            if (keyboard != null) keyboard.onTextInput += OnText;
        }
        toggle |= typedC && keyboard != null && !keyboard.cKey.isPressed && !keyboard.cKey.wasReleasedThisFrame;
        typedC = false;
#endif
        if (toggle)
            SetBox(!InBox);

        if (InBox)
        {
            HeatSeconds += Time.deltaTime;
            if (HeatSeconds >= WeatherRules.Current.boxMaxSeconds)
            {
                cooldown = overheatCooldown;
                SetBox(false);
                return;
            }
        }
        else HeatSeconds = Mathf.Max(0f, HeatSeconds - 2f * Time.deltaTime);
        RefreshUI();
    }

    private void RefreshUI()
    {
        float limit = WeatherRules.Current.boxMaxSeconds;
        bool limited = !float.IsInfinity(limit);
        if (heatBar)
        {
            if (heatBar.gameObject.activeSelf != limited) heatBar.gameObject.SetActive(limited);
            heatBar.fillAmount = limit > 0f ? Mathf.Clamp01(HeatSeconds / limit) : 0f;
        }
        if (!statusText) return;
        if (Overheated) statusText.SetText("紙箱過熱！冷卻 {0:1} 秒", cooldown);
        else if (InBox && limited) statusText.SetText("紙箱中  剩 {0:1} 秒", Mathf.Max(0f, limit - HeatSeconds));
        else statusText.text = InBox ? "紙箱中" : "";
    }
}
