using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-200)]
public sealed class DisplaySettingsMenu : MonoBehaviour
{
    const string Preference = "Display.WindowWidth";
    static readonly int[] Widths = { 960, 1280, 1600, 1920, 2560 };
    bool open, cursorVisible;
    bool settings, resume, audioPaused;
    bool title = true;
    int page;
    static readonly string[] Story = {
        "早八的鐘響了。校門口的小熊卻一直咬著你的書包。",
        "牠往山上一指。紫霧吞掉了三棟樓，護照上的印章也消失了！",
        "「汪！」小熊把護照塞給你。修好網路、拍下奇景、端出料理，找回三枚印章！"
    };
    float previousScale;
    CursorLockMode previous;
    int selection;
    Font font;
    GUIStyle label;
    static readonly Color Ink = new Color(.19f, .14f, .28f);
    static readonly Color Mint = new Color(.55f, .91f, .79f);

    void Start()
    {
        Pause();
#if UNITY_STANDALONE && !UNITY_EDITOR
        // Explicit launch options take priority for automated runs.
        foreach (string arg in System.Environment.GetCommandLineArgs())
            if (arg.StartsWith("-screen-", System.StringComparison.OrdinalIgnoreCase)) return;
        Apply(PlayerPrefs.GetInt(Preference, 1600));
#endif
    }

    static int MaxWidth => Mathf.Min(Display.main.systemWidth - 32,
        (Display.main.systemHeight - 96) * 16 / 9);

    static void Apply(int width)
    {
        if (width == 0 || MaxWidth < Widths[0])
        {
            Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            return;
        }
        int fit = Widths[0];
        foreach (int w in Widths)
            if (w <= width && w <= MaxWidth) fit = w;
        Screen.SetResolution(fit, fit * 9 / 16, FullScreenMode.Windowed);
    }

    void Update()
    {
        var keys = Keyboard.current;
        if (keys == null) return;
        if (open)
        {
            if (page > 0)
            {
                if (keys.escapeKey.wasPressedThisFrame) resume = true;
                else if (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame) Advance();
                return;
            }
            if (keys.escapeKey.wasPressedThisFrame)
            {
                if (settings) settings = false;
                else if (!title) resume = true;
            }
            else if (keys.f10Key.wasPressedThisFrame) settings = !settings;
            else if (title && !settings && keys.enterKey.wasPressedThisFrame) Advance();
            return;
        }
        if (!(keys.f10Key.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame) || PlayerContext.PanelOpen ||
            DebugWeatherToggle.Visible || PurificationDirector.Playing) return;
        settings = keys.f10Key.wasPressedThisFrame;
        Pause();
    }

    void Advance()
    {
        if (++page > Story.Length) Close();
    }

    void Pause()
    {
        previousScale = Time.timeScale;
        audioPaused = AudioListener.pause;
        Time.timeScale = 0;
        AudioListener.pause = true;
        previous = Cursor.lockState;
        cursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        open = PlayerContext.PanelOpen = true;
        selection = 0;
        if (!Screen.fullScreen)
            foreach (int w in Widths)
                if (w <= MaxWidth && Mathf.Abs(w - Screen.width) < Mathf.Abs(selection - Screen.width))
                    selection = w;
    }

    void LateUpdate() { if (resume) Close(); }
    void OnDisable() => Close();
    void OnDestroy() { if (font) Destroy(font); }

    void Close()
    {
        if (!open) return;
        resume = false;
        title = settings = false;
        page = 0;
        Time.timeScale = previousScale;
        AudioListener.pause = audioPaused;
        open = PlayerContext.PanelOpen = false;
        Cursor.lockState = previous;
        Cursor.visible = cursorVisible;
    }

    bool Button(Rect rect, string text, bool selected)
    {
        GUI.color = selected ? Mint : new Color(.32f, .25f, .43f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
        label.normal.textColor = selected ? Ink : Color.white;
        return GUI.Button(rect, text, label);
    }

    void Introduction(float x, float y)
    {
        GUI.color = new Color(.12f, .05f, .21f, page == 2 ? .74f : .36f);
        GUI.DrawTexture(new Rect(0, 0, x*2, y*2), Texture2D.whiteTexture);
        if (page == 0)
        {
            GUI.color = Ink;
            GUI.DrawTexture(new Rect(x-440, y-190, 344, 380), Texture2D.whiteTexture);
            GUI.color = Color.white;
            CampusPassport.Sticker(new Rect(x-316, y-176, 96, 96), 3);
            label.fontSize = 36;
            label.normal.textColor = new Color(1, .94f, .75f);
            GUI.Label(new Rect(x-438, y-76, 340, 56), "銘傳紫霧宮殿", label);
            label.fontSize = 20;
            if (Button(new Rect(x-400, y+4, 264, 50), "開始遊戲", true)) Advance();
            if (Button(new Rect(x-400, y+64, 264, 46), "顯示設定", false)) settings = true;
            if (Button(new Rect(x-400, y+120, 264, 46), "離開遊戲", false)) Application.Quit();
            return;
        }
        GUI.color = Color.white;
        if (page == 1) CampusPassport.Sticker(new Rect(x-410, y-154, 232, 232), 3);
        else for (int i = 0; i < 3; i++)
        {
            GUI.color = page == 2 ? new Color(.61f,.43f,.82f,.68f) : Color.white;
            CampusPassport.Sticker(new Rect(x-292+200*i, y-142+(i==1 ? -44 : 0), 184, 184), i);
        }
        GUI.color = Ink;
        GUI.DrawTexture(new Rect(x-430, y+98, 860, 150), Texture2D.whiteTexture);
        GUI.color = Color.white;
        label.normal.textColor = Color.white;
        GUI.Label(new Rect(x-420, y+108, 840, 54), Story[page-1], label);
        label.normal.textColor = Mint;
        GUI.Label(new Rect(x-80, y+178, 160, 46), $"{page}  /  {Story.Length}", label);
        if (Button(new Rect(x-406, y+178, 164, 46), "跳過   Esc", false)) Close();
        if (Button(new Rect(x+242, y+178, 164, 46), page == Story.Length ? "出發！" : "下一頁", true)) Advance();
    }

    void OnGUI()
    {
        if (!open && (PlayerContext.PanelOpen || DebugWeatherToggle.Visible || PurificationDirector.Playing)) return;
        if (label == null)
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft JhengHei", "PingFang TC", "Noto Sans CJK TC" }, 24);
            label = new GUIStyle(GUIStyle.none) { font = font, fontSize = 20, alignment = TextAnchor.MiddleCenter };
        }
        float scale = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
        float cx = Screen.width / scale / 2, cy = Screen.height / scale / 2;
        var matrix = GUI.matrix;
        var color = GUI.color;
        int depth = GUI.depth;
        GUI.depth = -100;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        if (!open)
        {
            GUI.color = Ink;
            var hint = new Rect(cx * 2 - 154, 16, 138, 38);
            GUI.DrawTexture(hint, Texture2D.whiteTexture);
            GUI.color = Color.white;
            label.normal.textColor = Color.white;
            GUI.Label(hint, "Esc　暫停", label);
        }
        else if (title && !settings) Introduction(cx, cy);
        else if (!settings)
        {
            GUI.color = new Color(0, 0, 0, .55f);
            GUI.DrawTexture(new Rect(0, 0, cx * 2, cy * 2), Texture2D.whiteTexture);
            GUI.color = Ink;
            GUI.DrawTexture(new Rect(cx-190, cy-130, 380, 260), Texture2D.whiteTexture);
            GUI.color = Color.white;
            label.normal.textColor = Color.white;
            GUI.Label(new Rect(cx-150, cy-106, 300, 42), "遊戲暫停", label);
            if (Button(new Rect(cx-150, cy-38, 300, 54), "繼續遊戲   Esc", true)) Close();
            if (Button(new Rect(cx-150, cy+34, 300, 54), "顯示設定   F10", false)) settings = true;
        }
        else
        {
            GUI.color = new Color(0, 0, 0, .55f);
            GUI.DrawTexture(new Rect(0, 0, cx * 2, cy * 2), Texture2D.whiteTexture);
            GUI.color = Ink;
            GUI.DrawTexture(new Rect(cx-270, cy-210, 540, 420), Texture2D.whiteTexture);
            GUI.color = Color.white;
            label.normal.textColor = Color.white;
            GUI.Label(new Rect(cx-250, cy-190, 500, 44), $"顯示設定　目前 {Screen.width} × {Screen.height}", label);
            if (Button(new Rect(cx-230, cy-130, 460, 46), "無邊框全螢幕", selection == 0)) selection = 0;
            for (int i = 0; i < Widths.Length; i++)
            {
                int w = Widths[i];
                if (w > MaxWidth) break;
                if (Button(new Rect(cx-230+i%2*236, cy-70+i/2*54, 224, 44),
                    $"視窗 {w} × {w*9/16}", selection == w)) selection = w;
            }
            if (Button(new Rect(cx-230, cy+126, 224, 52), "返回   Esc", false)) settings = false;
            if (Button(new Rect(cx+6, cy+126, 224, 52), "套用並儲存", true))
            {
                Apply(selection);
                PlayerPrefs.SetInt(Preference, selection);
                PlayerPrefs.Save();
                settings = false;
            }
        }
        GUI.depth = depth;
        GUI.matrix = matrix;
        GUI.color = color;
    }
}
