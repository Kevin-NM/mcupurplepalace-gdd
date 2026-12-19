using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public readonly struct PhotoShot
{
    public readonly Texture2D Image;
    public readonly PhotoScore Score;
    public readonly string Caption;
    public PhotoShot(Texture2D image, PhotoScore score, string caption)
    {
        Image = image;
        Score = score;
        Caption = caption;
    }
}

[DefaultExecutionOrder(-50), RequireComponent(typeof(Camera))]
public sealed class PhotoCameraController : MonoBehaviour
{
    public Camera captureCamera;
    public Behaviour worldClicks;
    public GameObject viewfinder;
    public LayerMask blockers = ~0;
    public float maxFov = 60f, minFov = 25f, fovPerNotch = 3f, shutterCooldown = .6f;
    public bool IsRaised { get; private set; }
    public Func<PhotoSubject[]> Subjects;
    public Func<string> Caption;
    public Func<bool> WeatherKnown;
    public event Action<PhotoShot> ShotTaken;
    public string Guide, Prompt;

    Camera view;
    PlayerMotor motor;
    bool available, restoreClicks, ownsImage, finished;
    float originalFov, sensitivity, nextShot, flashUntil, cardUntil;
    PhotoShot last;
    Font font;
    GUIStyle label;
    const float Aspect = 16f / 9;

    void Awake()
    {
        view = GetComponent<Camera>();
        motor = GetComponentInParent<PlayerMotor>();
        worldClicks = GetComponent<ClickSelector>();
        blockers = ~LayerMask.GetMask("UI", "Player");
        captureCamera = new GameObject("Gallery Capture").AddComponent<Camera>();
        captureCamera.enabled = false;
        captureCamera.transform.SetParent(transform, false);
    }

    public void SetAvailable(bool value)
    {
        finished = false;
        available = value;
        if (value) return;
        Lower();
        ReleasePhoto();
        cardUntil = flashUntil = 0;
    }

    public void Finish()
    {
        Lower();
        finished = true;
        Guide = "奇蹟快門畫廊   /   三張作品已展出";
        Prompt = "畫廊恢復色彩，即將返回校園";
    }

    void OnDisable() => SetAvailable(false);
    void OnDestroy()
    {
        if (font) Destroy(font);
        if (captureCamera) Destroy(captureCamera.gameObject);
    }

    public void Lower()
    {
        if (!IsRaised) return;
        IsRaised = false;
        view.fieldOfView = originalFov;
        if (motor) motor.mouseSensitivity = sensitivity;
        if (worldClicks) worldClicks.enabled = restoreClicks;
        if (viewfinder) viewfinder.SetActive(false);
    }

    void Update()
    {
        if (!available || finished) return;
        var mouse = Mouse.current;
        if (mouse == null || !mouse.rightButton.isPressed || Cursor.lockState != CursorLockMode.Locked ||
            PlayerContext.PanelOpen || Keyboard.current?.escapeKey.wasPressedThisFrame == true)
        {
            Lower();
            return;
        }
        if (!IsRaised)
        {
            IsRaised = true;
            originalFov = view.fieldOfView;
            view.fieldOfView = maxFov;
            if (motor) sensitivity = motor.mouseSensitivity;
            restoreClicks = worldClicks && worldClicks.enabled;
            if (worldClicks) worldClicks.enabled = false;
            if (viewfinder) viewfinder.SetActive(true);
        }
        float wheel = mouse.scroll.ReadValue().y;
        float steps = Mathf.Abs(wheel) >= 120 ? wheel / 120 : Math.Sign(wheel);
        view.fieldOfView = Mathf.Clamp(view.fieldOfView - steps * fovPerNotch, minFov, maxFov);
        if (motor) motor.mouseSensitivity = sensitivity * view.fieldOfView / maxFov;
    }

    void LateUpdate()
    {
        if (IsRaised && Time.time >= nextShot && Mouse.current?.leftButton.wasPressedThisFrame == true)
            Shoot();
    }

    public void KeepPhoto() => ownsImage = false;

    void ReleasePhoto()
    {
        if (ownsImage && last.Image) Destroy(last.Image);
        ownsImage = false;
        last = default;
    }

    private void Shoot()
    {
        nextShot = Time.time + shutterCooldown;
        captureCamera.CopyFrom(view);
        captureCamera.enabled = false;
        captureCamera.cullingMask &= ~LayerMask.GetMask("UI", "Player");
        captureCamera.aspect = Aspect;
        float scale = Mathf.Min(1, view.aspect / Aspect);
        captureCamera.fieldOfView = 2 * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad / 2) * scale);
        Physics.SyncTransforms();
        var score = PhotoScorer.Evaluate(captureCamera, Subjects(), blockers, WeatherKnown?.Invoke() == true);
        var previous = RenderTexture.active;
        var target = RenderTexture.GetTemporary(640, 360, 24, RenderTextureFormat.ARGB32);
        ReleasePhoto();
        try
        {
            RenderPipeline.SubmitRenderRequest(captureCamera, new RenderPipeline.StandardRequest { destination = target });
            RenderTexture.active = target;
            var image = new Texture2D(640, 360, TextureFormat.RGB24, false) { name = "Gallery Photo" };
            image.ReadPixels(new Rect(0, 0, 640, 360), 0, 0, false);
            image.Apply(false);
            last = new PhotoShot(image, score, Caption?.Invoke());
            ownsImage = true;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
        }
        flashUntil = Time.time + .1f;
        cardUntil = Time.time + 4;
        ShotTaken?.Invoke(last);
    }

    static void Fill(Rect rect, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void OnGUI()
    {
        if (!available || Event.current.type != EventType.Repaint) return;
        if (label == null)
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft JhengHei", "PingFang TC", "Noto Sans CJK TC" }, 22);
            label = new GUIStyle(GUI.skin.label) { font = font, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            label.normal.textColor = Color.white;
        }
        float w = Screen.width, h = Screen.height;
        float u = Mathf.Min(w / 1280, h / 720);
        var ink = new Color(.12f, .04f, .16f, .89f);
        var pink = new Color(1, .37f, .72f);
        if (IsRaised)
        {
            float x = Mathf.Max(0, (w - h * Aspect) / 2), y = Mathf.Max(0, (h - w / Aspect) / 2);
            Fill(new Rect(0, 0, w, y), ink);
            Fill(new Rect(0, h-y, w, y), ink);
            Fill(new Rect(0, 0, x, h), ink);
            Fill(new Rect(w-x, 0, x, h), ink);
            for (int i = 0; i < 4; i++)
            {
                float a = i % 2 == 0 ? x : w-x-3*u, b = i < 2 ? y : h-y-3*u;
                Fill(new Rect(a, i < 2 ? b : b-45*u, 3*u, 48*u), pink);
                Fill(new Rect(i % 2 == 0 ? a : a-45*u, b, 48*u, 3*u), pink);
            }
        }
        label.fontSize = Mathf.RoundToInt(21*u);
        var guide = new Rect(w/2-440*u, 18*u, 880*u, 70*u);
        Fill(guide, ink);
        GUI.Label(guide, Guide, label);
        var footer = new Rect(w/2-320*u, h-68*u, 640*u, 48*u);
        Fill(footer, ink);
        GUI.Label(footer, IsRaised ? $"左鍵 快門    滾輪 變焦    {view.fieldOfView:0}°    放開右鍵 收起" :
            string.IsNullOrEmpty(Prompt) ? "按住右鍵 舉機    左鍵 / E 互動" : Prompt, label);
        if (Time.time < cardUntil && last.Image)
        {
            var score = last.Score;
            float x = w-306*u, y = h/2-179*u;
            Fill(new Rect(x, y, 286*u, 358*u), ink);
            Fill(new Rect(x, y, 286*u, 5*u), pink);
            GUI.DrawTexture(new Rect(x+15*u, y+16*u, 256*u, 144*u), last.Image);
            label.fontSize = Mathf.RoundToInt(18*u);
            GUI.Label(new Rect(x+10*u, y+164*u, 266*u, 184*u),
                $"總分 {score.Total}   ·   基礎 {score.Base}\n構圖 {score.Composition}   大小 {score.Size}\n瞬間 {score.Moment}   {last.Caption} +{score.Atmosphere}\n\n{score.Comment}", label);
        }
        if (Time.time < flashUntil) Fill(new Rect(0, 0, w, h), Color.white);
    }
}
