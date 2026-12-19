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
    float zoomTarget;
    public Func<PhotoSubject[]> Subjects;
    public Func<string> Caption;
    public Func<bool> WeatherKnown;
    public event Action<PhotoShot> ShotTaken;
    public string Guide, Prompt;
    internal bool Passed;
    internal int Prints;
    internal float Remaining, Window;

    Camera view;
    PlayerMotor motor;
    bool available, restoreClicks, ownsImage, finished;
    float originalFov, sensitivity, nextShot, flashUntil, cardUntil;
    PhotoShot last;
    Font font;
    Texture2D stickers;
    GUIStyle label;
    const float Aspect = 16f / 9;

    void Awake()
    {
        view = GetComponent<Camera>();
        stickers = Resources.Load<Texture2D>("GalleryCast");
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
            zoomTarget = view.fieldOfView = maxFov;
            if (motor) sensitivity = motor.mouseSensitivity;
            restoreClicks = worldClicks && worldClicks.enabled;
            if (worldClicks) worldClicks.enabled = false;
            if (viewfinder) viewfinder.SetActive(true);
        }
        float wheel = mouse.scroll.ReadValue().y;
        float steps = Mathf.Abs(wheel) >= 120 ? wheel / 120 : Math.Sign(wheel);
        zoomTarget = Mathf.Clamp(zoomTarget - steps * fovPerNotch, minFov, maxFov);
        view.fieldOfView = Mathf.MoveTowards(view.fieldOfView, zoomTarget,
            Mathf.Max(fovPerNotch, 1f) * Time.deltaTime / .075f);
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

    static void Paper(Rect rect, Color color, float radius) =>
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, radius);

    void Text(Rect r, string text, Color color, float size)
    {
        label.normal.textColor = color;
        label.fontSize = Mathf.Max(1, Mathf.RoundToInt(size));
        GUI.Label(r, text, label);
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
        var ink = new Color(.14f, .08f, .23f, .95f);
        var pink = new Color(1, .32f, .57f);
        var mint = new Color(.38f, .94f, .8f);
        var cream = new Color(1, .975f, .89f);
        var shadow = new Color(.1f,.03f,.15f,.42f);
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
        var guide = new Rect(w/2-286*u, 18*u, 572*u, 69*u);
        Paper(new Rect(guide.x,guide.y+5*u,guide.width,guide.height),shadow,23*u);
        Paper(guide,cream,23*u);
        Text(guide, Guide, ink, 20*u);
        if (stickers)
            GUI.DrawTextureWithTexCoords(new Rect(guide.x-33*u,guide.y+3*u,78*u,62*u),
                stickers,new Rect(.5f,.06f,.5f,.4f));
        Paper(new Rect(22*u,21*u,152*u,48*u),ink,24*u);
        Text(new Rect(27*u,21*u,65*u,48*u),"展出",cream,18*u);
        for(int i=0;i<3;i++)
        {
            var slot = new Rect((91+25*i)*u,35*u,18*u,20*u);
            Paper(slot, i < Prints ? mint : new Color(.39f,.31f,.48f),3*u);
            if (i < Prints) Fill(new Rect(slot.x+3*u,slot.y+3*u,12*u,10*u),ink);
        }
        if (Remaining > 0 && Window > 0)
        {
            var bar = new Rect(w/2-142*u,94*u,284*u,32*u);
            Paper(bar,ink,16*u);
            float fraction = Mathf.Clamp01(Remaining / Window);
            Paper(new Rect(bar.x+10*u,bar.y+11*u,190*u*fraction,10*u),fraction < .25f ? pink : mint,5*u);
            Text(new Rect(bar.x+199*u,bar.y,80*u,32*u),Remaining > Window ? "蓄力" : $"{Remaining:0.0} 秒",cream,17*u);
        }
        var footer = new Rect(w/2-260*u, h-65*u, 520*u, 43*u);
        Paper(footer,cream,22*u);
        Text(footer, IsRaised ? $"左鍵 快門    滾輪 變焦    {view.fieldOfView:0}°    放開右鍵 收起" :
            string.IsNullOrEmpty(Prompt) ? "按住右鍵 舉機    左鍵 / E 互動" : Prompt, ink, 19*u);
        if (Time.time < cardUntil && last.Image)
        {
            var score = last.Score;
            float age = Time.time - (cardUntil - 4);
            float slide = 1 - Mathf.SmoothStep(0,1,age/.25f);
            float x = w-(306-315*slide)*u, y = h/2-185*u;
            Rect Card(float left,float top,float width,float height) =>
                new Rect(x+left*u,y+top*u,width*u,height*u);
            Paper(Card(3,7,286,370),shadow,16*u);
            Paper(Card(0,0,286,370),cream,16*u);
            GUI.DrawTexture(Card(15,16,256,144),last.Image);
            if (Passed) CampusPassport.Sticker(Card(222,-16,70,70), 1);
            Paper(Card(76,-12,134,30),Passed ? mint : pink,15*u);
            Text(Card(76,-12,134,30),Passed ? "拍攝成功" : "再試一張",ink,17*u);
            int total = Mathf.RoundToInt(score.Total * Mathf.SmoothStep(0,1,(age-.15f)/.35f));
            Text(Card(8,163,270,46),$"{total} 分",ink,32*u);
            Text(Card(6,210,274,76),$"基礎 {score.Base}    {last.Caption} +{score.Atmosphere}\n構圖 {score.Composition}    大小 {score.Size}    瞬間 {score.Moment}",ink,16*u);
            Paper(Card(11,289,264,69),ink,12*u);
            Text(Card(18,290,250,66),Passed ? "奇蹟快門！" : score.Comment,cream,17*u);
        }
        if (Time.time < flashUntil) Fill(new Rect(0, 0, w, h), Color.white);
    }
}
