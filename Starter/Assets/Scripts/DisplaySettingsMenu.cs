using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-200)]
public sealed partial class DisplaySettingsMenu : MonoBehaviour
{
    const string Preference = "Display.WindowWidth";
    const string VolumeKey = "Audio.MasterVolume";
    int volume;
    bool draggingVolume, displayChanged;
    static readonly int[] Widths = { 960, 1280, 1600, 1920, 2560 };
    bool open, cursorVisible;
    bool settings, resume, audioPaused;
    bool title = true;
    int page;
    static readonly string[] Story = {
        "早八前，小熊從成功木棧道跑下來，嘴裡叼著一架紙飛機。",
        "攤開一看，紙上只有一行字。『別上山，紫霧來了！』",
        "按 M 找出五處紫霧，淨化後到正門迎戰期中期末巨獸！"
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
        AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, AudioListener.volume));
        FindFirstObjectByType<PalaceMusic>()?.SetTitle(true);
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
            if (browsing) { BrowseInput(keys); return; }
            if (settings && focus == 0)
            {
                if (keys.leftArrowKey.wasPressedThisFrame) { volume = Mathf.Max(0, volume-5); return; }
                if (keys.rightArrowKey.wasPressedThisFrame) { volume = Mathf.Min(100, volume+5); return; }
            }
            int count = page > 0 ? 2 : settings ? Available+4 : title || Outdoors ? 4 : 2;
            if (keys.downArrowKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame)
                focus = (focus+1)%count;
            if (keys.upArrowKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame)
                focus = (focus+count-1)%count;
            activate = keys.enterKey.wasPressedThisFrame;
            if (page > 0)
            {
                if (keys.escapeKey.wasPressedThisFrame) resume = true;
                else if (keys.spaceKey.wasPressedThisFrame) Advance();
                return;
            }
            if (keys.escapeKey.wasPressedThisFrame)
            {
                if (settings) ToggleSettings();
                else if (!title) resume = true;
            }
            else if (keys.f10Key.wasPressedThisFrame) ToggleSettings();
            return;
        }
        if (!(keys.f10Key.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame) || PlayerContext.PanelOpen ||
            DebugWeatherToggle.Visible || PurificationDirector.Playing) return;
        Pause();
        if (keys.f10Key.wasPressedThisFrame) ToggleSettings();
    }

    void Advance()
    {
        focus = 1;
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
        focus = 0;
    }

    void LateUpdate() { if (resume) Close(); }
    void OnDisable() => Close();
    void OnDestroy() { ReleaseSlots(); if (font) Destroy(font); }

    void Close()
    {
        if (!open) return;
        resume = false;
        if (title) FindFirstObjectByType<PalaceMusic>()?.SetTitle(false);
        title = settings = false;
        page = 0;
        Time.timeScale = previousScale;
        AudioListener.pause = audioPaused;
        open = PlayerContext.PanelOpen = false;
        Cursor.lockState = previous;
        Cursor.visible = cursorVisible;
    }

    Texture2D cover, comic;
    int focus;
    bool activate;
    static readonly Color Paper = new Color32(255, 244, 212, 255);
    static readonly Color Gold = new Color32(255, 199, 98, 255);
    static readonly Color Teal = new Color32(24, 96, 92, 255);
    static readonly Color Shade = new Color32(21, 19, 48, 196);

    static void Fill(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void Text(Rect r, string s, int size, Color color, bool bold = false)
    {
        label.fontSize = size;
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        label.normal.textColor = color;
        GUI.Label(r, s, label);
    }

    int Available
    {
        get
        {
            int count = 0;
            foreach (int w in Widths) if (w <= MaxWidth) count++;
            return count;
        }
    }

    void ToggleSettings()
    {
        settings = !settings;
        focus = 0;
        draggingVolume = displayChanged = false;
        if (!settings) return;
        volume = Mathf.RoundToInt(AudioListener.volume * 100);
        selection = 0;
        if (!Screen.fullScreen)
            foreach (int w in Widths)
                if (w <= MaxWidth && Mathf.Abs(w - Screen.width) < Mathf.Abs(selection - Screen.width))
                    selection = w;
    }

    bool Button(int id, Rect r, string text, bool chosen = false)
    {
        var mouse = Mouse.current;
        Vector2 p = mouse == null ? Vector2.zero : mouse.position.ReadValue();
        bool hover = r.Contains(new Vector2(p.x, Screen.height-p.y) / GUI.matrix.m00);
        if (hover && mouse != null && mouse.delta.ReadValue().sqrMagnitude > 0) focus = id;
        bool hot = focus == id;
        bool hit = (hot && activate) || (hover && mouse != null && mouse.leftButton.wasPressedThisFrame);
        if (hit) activate = false;
        if (hot) r.x += 4;
        var shadow = r;
        shadow.y += 4;
        Fill(shadow, Shade);
        Fill(r, hot ? Gold : chosen ? Teal : Paper);
        var ink = chosen && !hot ? Paper : Ink;
        Fill(new Rect(r.x+6, r.y+5, 2, r.height-10), hot ? Ink : chosen ? Gold : Teal);
        Text(r, text, 18, ink, hot || chosen);
        if (hot || chosen)
            Text(new Rect(r.xMax-31, r.y, 25, r.height), chosen ? "◆" : "›", 20, ink, true);
        return hit;
    }

    void Cover(float x, float y)
    {
        Fill(new Rect(0,0,x*2,y*2), Ink);
        if (!cover) cover = Resources.Load<Texture2D>("TaoyuanCover");
        if (cover) GUI.DrawTexture(new Rect(0,0,x*2,y*2), cover, ScaleMode.ScaleToFit);
    }

    void Introduction(float x, float y)
    {
        Cover(x,y);
        if (page == 0)
        {
            float left = x-424;
            Text(new Rect(left,y-202,232,30), "銘 傳 大 學   /   桃 園 校 區", 15, Mint, true);
            Fill(new Rect(left+12,y-163,208,1), Gold);
            Text(new Rect(left,y-156,232,78), "紫霧宮殿", 54, Paper, true);
            Text(new Rect(left,y-84,232,30), "M I N G   C H U A N", 13, Gold, true);
            if (Button(0,new Rect(left,y-18,232,52),"開始遊戲")) Advance();
            else if (Button(1,new Rect(left,y+42,232,42),"讀取進度")) Browse(false);
            else if (Button(2,new Rect(left,y+92,232,42),"遊戲設定")) ToggleSettings();
            else if (Button(3,new Rect(left,y+142,232,42),"離開遊戲")) Application.Quit();
            Text(new Rect(left,y+192,232,28), "↑ ↓  選擇     Enter  確認", 14, Paper);
            return;
        }
        Fill(new Rect(0,0,x*2,y*2), Shade);
        if (!comic) comic = Resources.Load<Texture2D>("TaoyuanStory");
        for (int i=0; i<3; i++)
        {
            bool current = i == page-1;
            Rect r = new Rect(x-360+i*244,y-240+(current ? 0 : 12),232,366);
            Fill(r,current ? Gold : Paper);
            Rect photo = new Rect(r.x+5,r.y+5,222,356);
            if (comic) GUI.DrawTextureWithTexCoords(photo,comic,new Rect(i/3f+.006f,.035f,.321f,.93f));
            if (i >= page) Fill(photo, new Color(.12f,.10f,.23f,.98f));
            else if (!current) Fill(photo,Shade);
            Text(new Rect(r.x+12,r.y+10,48,38),"0"+(i+1),18,Paper,true);
        }
        Text(new Rect(x-430,y+148,860,42),Story[page-1],20,Paper,true);
        if (Button(0,new Rect(x-360,y+198,172,44),"跳過   Esc")) Close();
        else if (Button(1,new Rect(x+188,y+198,172,44),page == 3 ? "出發！" : "下一頁")) Advance();
    }

    void VolumeSlider(float x, float y)
    {
        var mouse = Mouse.current;
        float start = x-90, width = 238;
        if (mouse != null)
        {
            Vector2 p = mouse.position.ReadValue();
            p = new Vector2(p.x, Screen.height-p.y) / GUI.matrix.m00;
            if (!mouse.leftButton.isPressed) draggingVolume = false;
            if (new Rect(start-10,y-19,width+20,38).Contains(p))
            {
                if (mouse.delta.ReadValue().sqrMagnitude > 0) focus = 0;
                if (mouse.leftButton.wasPressedThisFrame) draggingVolume = true;
            }
            if (draggingVolume)
            {
                focus = 0;
                volume = Mathf.RoundToInt(100 * Mathf.Clamp01((p.x-start)/width));
            }
        }
        Color accent = focus == 0 ? Gold : Mint;
        Text(new Rect(x-228,y-20,124,40),"主音量  ← →",17,accent,true);
        Fill(new Rect(start,y-3,width,6),Teal);
        float value = width * volume / 100f;
        if (value > 0) Fill(new Rect(start,y-3,value,6),accent);
        Fill(new Rect(start+value-5,y-11,10,22),Paper);
        Text(new Rect(x+164,y-20,64,40),volume == 0 ? "靜音" : volume+"%",17,accent,true);
    }

    void Sheet(float x, float y)
    {
        if (title) Cover(x,y);
        Fill(new Rect(0,0,x*2,y*2),Shade);
        float h = settings ? 248 : Outdoors ? 205 : 156;
        Fill(new Rect(x-263,y-h+7,540,h*2),Shade);
        Fill(new Rect(x-270,y-h,540,h*2),Paper);
        Fill(new Rect(x-261,y-h+9,522,h*2-18),Ink);
        Fill(new Rect(x-226,y-h-5,40,66),Teal);
        Text(new Rect(x-226,y-h+6,40,48),"◆",18,Gold);
        Text(new Rect(x-180,y-h+18,360,26),"銘傳大學   /   桃園校區",14,Mint);
        Text(new Rect(x-180,y-h+44,360,46),settings ? "遊戲設定" : "遊戲暫停",30,Paper,true);
        if (!settings)
        {
            if (Button(0,new Rect(x-158,y-30,316,52),"繼續遊戲    Esc")) Close();
            else if (Button(1,new Rect(x-158,y+40,316,52),"遊戲設定    F10")) ToggleSettings();
            else if (Outdoors && Button(2,new Rect(x-158,y+110,152,46),"儲存進度")) Browse(true);
            else if (Outdoors && Button(3,new Rect(x+6,y+110,152,46),"讀取進度")) Browse(false);
            return;
        }
        VolumeSlider(x,y-134);
        Text(new Rect(x-220,y-106,440,30),$"目前   {Screen.width} × {Screen.height}",15,Gold);
        if (Button(1,new Rect(x-224,y-70,448,40),"無邊框全螢幕",selection==0))
        {
            displayChanged = true;
            selection = 0;
        }
        int count=Available;
        for (int i=0;i<count;i++)
        {
            int w=Widths[i];
            if (Button(i+2,new Rect(x-224+i%2*232,y-20+i/2*49,216,40),
                $"視窗 {w} × {w*9/16}",selection==w))
            {
                displayChanged = true;
                selection = w;
            }
        }
        Fill(new Rect(x-224,y+136,448,1),Gold);
        if (Button(count+2,new Rect(x-224,y+158,216,48),"返回   Esc")) ToggleSettings();
        else if (Button(count+3,new Rect(x+8,y+158,216,48),"套用並儲存"))
        {
            if (displayChanged)
            {
                Apply(selection);
                PlayerPrefs.SetInt(Preference,selection);
            }
            AudioListener.volume = volume / 100f;
            PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume);
            PlayerPrefs.Save();
            ToggleSettings();
        }
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || Screen.width < 1 || Screen.height < 1) return;
        if (!open && (PlayerContext.PanelOpen || DebugWeatherToggle.Visible || PurificationDirector.Playing)) return;
        if (label == null)
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft JhengHei", "PingFang TC", "Noto Sans CJK TC" }, 32);
            label = new GUIStyle(GUIStyle.none) { font = font, alignment = TextAnchor.MiddleCenter };
        }
        float scale = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
        float x = Screen.width / scale / 2, y = Screen.height / scale / 2;
        var matrix = GUI.matrix;
        var color = GUI.color;
        int depth = GUI.depth;
        GUI.depth = -100;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        if (!open)
        {
            var hint = new Rect(x*2-132,18,114,34);
            Fill(hint,Shade);
            Fill(new Rect(hint.x,18,3,34),Gold);
            Text(hint,"Esc   暫停",16,Paper);
        }
        else if (browsing) Album(x,y);
        else if (title && !settings) Introduction(x,y);
        else Sheet(x,y);
        activate = false;
        GUI.depth = depth;
        GUI.matrix = matrix;
        GUI.color = color;
    }
}
