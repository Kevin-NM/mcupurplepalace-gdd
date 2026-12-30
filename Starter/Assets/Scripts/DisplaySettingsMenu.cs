using System;
using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// 封面、開場漫畫、暫停、設定與存讀檔。畫面零件在 MenuPaper，會動的封面在 TitleCover，存讀檔頁在 SaveMenu.cs。
[DefaultExecutionOrder(-200)]
public sealed partial class DisplaySettingsMenu : MonoBehaviour
{
    enum Page { Closed, Title, Ask, Story, Pause, Settings, Picture, Album }
    const string Preference = "Display.WindowWidth";
    const string VolumeKey = "Audio.MasterVolume";
    /// 測試器會換成自己的名稱，不動到玩家的設定。
    internal static string RideSlot = "Comfort.RideFlips";
    /// 09 的鏡頭跟著大迴圈與旋轉隧道翻轉。關掉後走平穩路線，進關時生效。
    internal static bool RideFlips => PlayerPrefs.GetInt(RideSlot, 1) != 0;
    static readonly int[] Widths = { 960, 1280, 1600, 1920, 2560 };
    static readonly string[] Story = {
        "早八前，小熊照常走上木棧道，一架紙飛機輕輕掉在頭上。",
        "攤開一看，紙上只有一行字：「別上山，紫霧來了！」",
        "話還沒讀完，紫霧就從正門漫上來，把十七個地方的朋友關進泡泡裡。",
        "期中期末巨獸趴在校門後面打瞌睡。先救出五個地方的朋友，再去叫醒牠！"
    };

    Page page = Page.Closed, from;
    bool title, busy, audioPaused, cursorVisible;
    float previousScale = 1;
    CursorLockMode previous;
    Vector3 start;
    int beat, focus, volume, savedVolume, selection, savedSelection;
    bool askTitle, askNew, dragging, flips;
    MenuPaper paper;
    TitleCover cover;
    SoundBoard sound;
    RectTransform sheet, hint, bar;
    Image veil, knob, fill;
    TextMeshProUGUI volumeText, screenText, flipText;
    Image flipDot;
    readonly List<MenuPaper.Pick> picks = new();
    readonly List<(int width, Image dot, Image face)> modes = new();
    RawImage picture;
    RectTransform frame;
    float age;
    SaveData latest;

    bool Open => page != Page.Closed;

    void Start()
    {
        AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, AudioListener.volume));
        FindFirstObjectByType<PalaceMusic>()?.SetTitle(true);
        start = transform.position;
        title = true;
        Hold(false);
        page = Page.Title;
        // 封面要等字型，先蓋一張布，不然會看到沒有選單的校園閃一下
        early = new MenuPaper("Opening curtain", 951);
        early.Veil(null, Night);
#if UNITY_STANDALONE && !UNITY_EDITOR
        // Explicit launch options take priority for automated runs.
        foreach (string arg in Environment.GetCommandLineArgs())
            if (arg.StartsWith("-screen-", StringComparison.OrdinalIgnoreCase)) return;
        Apply(PlayerPrefs.GetInt(Preference, 1600));
#endif
        if (Application.isBatchMode) Fidelity.Apply(); else Fidelity.Load();
    }

    // ---------------------------------------------------------------- 視窗大小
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

    // ---------------------------------------------------------------- 開關
    /// 交出游標並擋住操作。freeze 時整個遊戲停住，封面則讓校園繼續動。
    void Hold(bool freeze)
    {
        previousScale = 1;
        audioPaused = AudioListener.pause;
        if (freeze) { previousScale = Time.timeScale; Time.timeScale = 0; AudioListener.pause = true; }
        previous = Cursor.lockState;
        cursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        PlayerContext.PanelOpen = true;
    }

    /// 立刻回到遊戲。
    void Close()
    {
        if (!Open) return;
        StopAllCoroutines();
        busy = false;
        if (title) FindFirstObjectByType<PalaceMusic>()?.SetTitle(false);
        if (cover) cover.Stop();
        title = askTitle = askNew = false;
        page = Page.Closed;
        Clear();
        if (veil) veil.color = Color.clear;
        ReleaseSlots();
        Time.timeScale = previousScale;
        AudioListener.pause = audioPaused;
        PlayerContext.PanelOpen = false;
        Cursor.lockState = previous;
        Cursor.visible = cursorVisible;
    }

    static readonly Color Night = new(.13f, .08f, .22f, 1);
    MenuPaper early;
    void DropCurtain() { early?.Release(); early = null; }

    void OnDisable() => Close();

    void OnDestroy()
    {
        ReleaseSlots();
        if (latest != null && latest.thumbnail) Destroy(latest.thumbnail);
        paper?.Release();
        DropCurtain();
    }

    void Ready()
    {
        paper = new MenuPaper("Campus menu", 950);
        paper.root.gameObject.AddComponent<CanvasGroup>();
        hint = paper.Group(null, "Esc hint", new(-82, -42), new(128, 40));
        hint.anchorMin = hint.anchorMax = Vector2.one;
        paper.Box(hint, Vector2.zero, new(128, 38), new Color32(49, 30, 70, 240));
        paper.Text(hint, "Esc　暫停", Vector2.zero, new(120, 32), 16, MenuPaper.Cream);
        veil = paper.Veil(null, Night);
        sound = SoundBoard.Open(transform, "Menu", true);      // 關卡暫停時選單照樣出聲
        cover = gameObject.AddComponent<TitleCover>();
        if (page == Page.Title) { ShowTitle(); StartCoroutine(Fade(0, .9f)); }
        else veil.color = Color.clear;
        DropCurtain();
        if (!Application.isBatchMode && !Fidelity.Chosen) StartCoroutine(Detect());
    }

    /// 第一次開遊戲：封面還蓋著的時候量一次，選好就記住。
    IEnumerator Detect()
    {
        yield return null; yield return null;
        if (Camera.main) { Fidelity.Detect(Camera.main); Fidelity.Save(); }
    }

    /// 其他手帳畫面共用的紙聲：0 移動、1 按下、2 翻開。
    internal static void Click(int kind)
    {
        Cue(kind == 0 ? "move" : kind == 1 ? "pick" : "turn");
    }
    /// 手帳、地圖、暫停畫面共用的紙聲，名稱見 tools/sound/menu/make.py。
    internal static void Cue(string name) { if (!shared) shared = FindFirstObjectByType<DisplaySettingsMenu>(); if (shared) shared.Sound(name); }
    static DisplaySettingsMenu shared;

    void Sound(string name) { if (sound) sound.Play(name); }

    IEnumerator Fade(float to, float seconds)
    {
        var c = new Color(.13f, .08f, .22f, veil.color.a); float a = c.a;
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / seconds) { c.a = Mathf.Lerp(a, to, Mathf.SmoothStep(0, 1, t)); veil.color = c; yield return null; }
        c.a = to; veil.color = c;
    }

    /// 蓋上紙、換內容、再掀開。
    IEnumerator Across(Action change)
    {
        busy = true;
        yield return Fade(1, .28f);
        change();
        yield return null;
        yield return null;
        busy = false;
        yield return Fade(0, .40f);
    }

    // ---------------------------------------------------------------- 共用
    void Clear() { picks.Clear(); modes.Clear(); if (sheet) Destroy(sheet.gameObject); sheet = null; picture = null; frame = null; }

    RectTransform Fresh(Page next, int at = 0)
    {
        Clear();
        page = next; focus = at; age = 0; dragging = false;
        sheet = paper.Group(null, next.ToString());
        MenuPaper.Fill(sheet);
        veil.transform.SetAsLastSibling();
        return sheet;
    }

    TextMeshProUGUI Add(Transform parent, Vector2 at, Vector2 size, string text, string icon, Action go, float points = 22, float slide = -16)
    {
        var (p, label) = paper.Tag(parent, at, size, text, icon, go, points, slide, parent == bookIn || page == Page.Ask ? MenuPaper.Kraft : null);
        picks.Add(p);
        return label;
    }

    /// 往那個方向找最順手的一個。
    int Step(Vector2 way)
    {
        if (picks.Count == 0) return 0;
        int best = focus; float least = float.MaxValue; Vector2 here = picks[focus].area.position; float unit = paper.root.localScale.x;
        for (int i = 0; i < picks.Count; i++)
        {
            var d = ((Vector2)picks[i].area.position - here) / unit; float along = Vector2.Dot(d, way);
            if (i == focus || along < 8) continue;
            float cost = along + 2.2f * Mathf.Abs(d.x * way.y - d.y * way.x);
            if (cost < least) { least = cost; best = i; }
        }
        if (best != focus) return best;
        // 到底了就繞回另一頭
        for (int i = 0; i < picks.Count; i++)
        {
            var d = ((Vector2)picks[i].area.position - here) / unit; float back = -Vector2.Dot(d, way); if (back < 8) continue;
            float cost = -back + 2.2f * Mathf.Abs(d.x * way.y - d.y * way.x);
            if (cost < least) { least = cost; best = i; }
        }
        return best;
    }

    // ---------------------------------------------------------------- 封面
    void ShowTitle(int at = 0)
    {
        title = true;
        if (latest != null && latest.thumbnail) Destroy(latest.thumbnail);
        latest = Newest();
        if (!cover.Live) cover.Show(latest?.mask ?? 0);
        var s = Fresh(Page.Title, at);
        var side = paper.Group(s, "Side"); side.anchorMin = side.anchorMax = new(1, .5f); side.anchoredPosition = new(-292 - Thumbs.Edge.z, 0);
        logo = paper.Box(side, new(0, LogoY), Thumbs.On ? new(446, 256) : new(560, 321), Color.white, "LibMenuLogo").rectTransform;
        if (latest != null && global::Album.Filled(latest.album, latest.mask)) paper.Box(side, new(236, 286), new(112, 112), Color.white, "LibSealAll", 9);     // 紀念冊集滿的人，封面多一張貼紙
        if (Thumbs.On) { TouchTitle(side); return; }
        float y = latest != null ? 2 : -18;
        if (latest != null)
        {
            var label = Add(side, new(0, y), new(388, 74), "繼續遊戲", "Play", Continue, 25, -22);
            label.rectTransform.anchoredPosition += new Vector2(0, 12);
            paper.Text(label.transform.parent, $"{latest.area}　{latest.count}/17", new(label.rectTransform.anchoredPosition.x, -17), new(label.rectTransform.sizeDelta.x, 24), 15, new Color32(112, 86, 138, 255), TextAlignmentOptions.Left).enableAutoSizing = false;
            y -= 72;
        }
        newLabel = Add(side, new(latest != null ? 14 : 0, y), new(latest != null ? 360 : 388, latest != null ? 56 : 68), "新遊戲", "New", NewGame, latest != null ? 22 : 25, -22);
        y -= latest != null ? 60 : 72;
        Add(side, new(14, y), new(360, 56), "讀取進度", "Book", () => Browse(false), 22, -22);
        Add(side, new(14, y - 60), new(360, 56), "設定", "Gear", OpenSettings, 22, -22);
        Add(side, new(14, y - 120), new(360, 56), "離開遊戲", "Exit", Application.Quit, 22, -22);
        var foot = paper.Group(s, "Foot"); foot.anchorMin = foot.anchorMax = new(1, 0); foot.anchoredPosition = new(-292, 30);
        paper.Box(foot, Vector2.zero, new(300, 30), new Color(.16f, .10f, .26f, .72f));
        paper.Text(foot, "↑ ↓ 選擇　　Enter 確認", Vector2.zero, new(290, 26), 15, MenuPaper.Cream);
        askNew = false;
    }
    RectTransform logo;
    TextMeshProUGUI newLabel;
    static float LogoY => Thumbs.On ? 218 : 186;

    /// 觸控的封面：鍵放大、間隔拉開。手機沒有「離開遊戲」，順序和電腦版相同，返回時的焦點才對得上。
    void TouchTitle(Transform side)
    {
        float y = latest != null ? 38 : 16;
        if (latest != null)
        {
            var label = Add(side, new(0, y), new(430, 94), "繼續遊戲", "Play", Continue, 30, -22);
            label.rectTransform.anchoredPosition += new Vector2(0, 14);
            paper.Text(label.transform.parent, $"{latest.area}　{latest.count}/{Trial.Zones}", new(label.rectTransform.anchoredPosition.x, -23), new(label.rectTransform.sizeDelta.x, 30), 20, new Color32(112, 86, 138, 255), TextAlignmentOptions.Left).enableAutoSizing = false;
            y -= 96;
        }
        newLabel = Add(side, new(8, y), new(414, 82), "新遊戲", "New", NewGame, 27, -22);
        Add(side, new(8, y - 88), new(414, 82), "讀取進度", "Book", () => Browse(false), 27, -22);
        Add(side, new(8, y - 176), new(414, 82), "設定", "Gear", OpenSettings, 27, -22);
        askNew = false;
    }

    static SaveData Newest()
    {
        SaveData best = null; DateTime when = default;
        for (int i = 0; i < 6; i++)
        {
            var d = SaveData.Read(i); if (d == null) continue;
            var t = System.IO.File.GetLastWriteTimeUtc(SaveData.FileName(i));
            if (best != null && t <= when) { if (d.thumbnail) Destroy(d.thumbnail); continue; }
            if (best != null && best.thumbnail) Destroy(best.thumbnail);
            best = d; when = t;
        }
        return best;
    }

    void Continue()
    {
        var data = latest;
        StartCoroutine(Across(() => { Load(data); }));
    }

    void Load(SaveData data)
    {
        PurificationDirector.Cancel();
        CampusZoneRegistry.Instance.Restore(data);
        float a = veil.color.a;
        previousScale = 1; audioPaused = false;
        Close();
        CampusZoneRegistry.Instance.Return(data.zone);      // 存在關卡裡的，直接回到關卡
        veil.color = new Color(.13f, .08f, .22f, a);
        StartCoroutine(Fade(0, .40f));
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void NewGame()
    {
        if (SaveData.Read(0) != null && !askNew)
        {
            askNew = true;
            newLabel.text = "再按一次開始新的";
            Whisper("自動存檔之後會換成新進度，手動存檔不受影響");
            return;
        }
        Drill.Forget();     // 新遊戲多半是換人玩，練習從頭教起
        StartCoroutine(Across(() => { cover.Show(0); ShowAsk(); }));
    }

    /// 開始之前選難度，也決定要不要自動開練習。
    void ShowAsk()
    {
        var s = Fresh(Page.Ask);
        paper.Veil(s, new Color(.13f, .08f, .22f, .72f));
        var card = paper.Group(s, "Card", new(0, 0), new(760, 480));
        paper.Box(card, new(5, -9), new(760, 480), new Color(.04f, .01f, .10f, .5f)); paper.Box(card, Vector2.zero, new(760, 480), MenuPaper.Cream); paper.Box(card, new(0, 240), new(170, 42), Color.white, "LibMenuTape", -2);
        paper.Box(card, new(-262, 146), new(160, 160), Color.white, "LibDrillCoach");
        paper.Text(card, "選一個難度", new(66, 172), new(480, 52), 34, MenuPaper.Ink);
        paper.Text(card, "第一次玩，或很少玩遊戲，就選新手", new(66, 126), new(480, 32), Thumbs.Pick(19, 22), new Color32(91, 68, 120, 255));
        for (int i = 1; i <= 3; i++)
        {
            var level = (MingChuan.CampusCore.Ease.Level)i;
            var label = Add(card, new(0, 130 - 84 * i), new(660, 76), MingChuan.CampusCore.Ease.Names[i], i == 1 ? "Paw" : i == 2 ? "Play" : "Star", () => Choose(level), 28, -10);
            paper.Text(label.transform.parent, i == 1 ? "每一關先帶你練習，而且不會失敗" : i == 2 ? "每一關先帶你練習，對手和時間放寬" : "直接開始，原本的難度，有挑戰章", new(76, 1), new(420, 40), Thumbs.Pick(18, 21), new Color32(91, 68, 120, 255), TextAlignmentOptions.Left);
        }
        paper.Text(card, "之後在關卡裡按暫停也能換", new(0, -204), new(700, 30), Thumbs.Pick(17, 21), new Color32(120, 98, 136, 255));
    }
    void Choose(MingChuan.CampusCore.Ease.Level level)
    {
        MingChuan.CampusCore.Ease.Now = level;
        StartCoroutine(Across(() => { beat = 0; ShowStory(); }));
    }

    /// 封面底下的一句提醒。
    void Whisper(string text)
    {
        var note = paper.Group(sheet, "Note"); note.anchorMin = note.anchorMax = new(1, 0); note.anchoredPosition = new(-292 - Thumbs.Edge.z, 30);
        paper.Box(note, Vector2.zero, new(Thumbs.Pick(470, 540), Thumbs.Pick(34, 42)), MenuPaper.Rose);
        paper.Text(note, text, Vector2.zero, new(Thumbs.Pick(456, 528), Thumbs.Pick(28, 36)), Thumbs.Pick(15, 21), MenuPaper.Cream);
    }

    // ---------------------------------------------------------------- 開場漫畫
    void ShowStory()
    {
        var s = Fresh(Page.Story, 1);
        paper.Veil(s, new Color(.13f, .08f, .22f, 1));
        frame = paper.Group(s, "Frame", new(0, 34), new(1088, 612));
        paper.Box(frame, new(4, -9), new(1120, 640), new Color(.04f, .01f, .10f, .55f));
        paper.Box(frame, Vector2.zero, new(1112, 632), MenuPaper.Cream);
        picture = paper.Photo(frame, Vector2.zero, new(1088, 612), Resources.Load<Texture2D>("LibStory" + (beat + 1)));
        var band = Thumbs.On ? new Vector2(760, 96) : new Vector2(1010, 76);
        var strip = paper.Group(s, "Caption", new(0, -262), band);
        paper.Box(strip, new(3, -6), band, new Color(.04f, .01f, .10f, .5f));
        paper.Box(strip, Vector2.zero, band, MenuPaper.Cream);
        caption = paper.Text(strip, Story[beat], Vector2.zero, band - new Vector2(50, 10), Thumbs.Pick(24, 28), MenuPaper.Ink, TextAlignmentOptions.Center, Thumbs.On);
        for (int i = 0; i < Story.Length; i++) paper.Box(s, new((i - 1.5f) * 26, -330), Vector2.one * (i == beat ? 17 : 12), i <= beat ? MenuPaper.Gold : new Color(1, 1, 1, .35f));
        var size = Thumbs.On ? new Vector2(206, 88) : new Vector2(190, 42); float low = Thumbs.Pick(-330, -290);
        Add(s, new(-500, low), size, Thumbs.Say("跳過　Esc", "跳過"), null, Begin, Thumbs.Pick(17, 25), 0);
        Add(s, new(500, low), size, beat == Story.Length - 1 ? "出發！" : "下一頁", null, Advance, Thumbs.Pick(18, 26), 0);
    }
    TextMeshProUGUI caption;

    void Advance()
    {
        if (caption && caption.maxVisibleCharacters < Story[beat].Length) { age = 99; return; }      // 先把字顯示完
        if (++beat >= Story.Length) { Begin(); return; }
        Sound("turn");
        ShowStory();
    }

    void Begin()
    {
        StartCoroutine(Across(() =>
        {
            CampusZoneRegistry.Instance.Restore(new SaveData { version = 2, position = start, yaw = 347 });
            cover.Show(0);
            Clear();
            cover.Glide(() => { Close(); Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; if (!CampusWarmup.Begin()) CampusZoneRegistry.Instance.Welcome(); });
            busy = true;
        }));
    }

    // ---------------------------------------------------------------- 暫停
    void ShowPause(int at = 0)
    {
        var s = Fresh(Page.Pause, at);
        paper.Veil(s, new Color(.13f, .08f, .22f, .62f));
        var book = Book(s, .60f);
        var registry = CampusZoneRegistry.Instance;
        int count = registry ? registry.GetPurifiedCount() : 0;
        paper.Text(book, "淨化貼紙", new(-262, 222), new(380, 40), 26, MenuPaper.Ink);
        for (int i = 0; i < 17; i++)
        {
            bool clean = registry && registry.zones[i].state == ZoneState.Purified;
            var at2 = new Vector2(-418 + 104 * (i % 4) + (i == 16 ? 156 : 0), 152 - 80 * (i / 4));
            if (!clean) { paper.Box(book, at2, Vector2.one * 62, new Color(.36f, .26f, .50f, .16f)); paper.Text(book, Trial.Open((ZoneId)(i + 1)) ? "?" : "", at2, new(50, 50), 26, new Color(.36f, .26f, .50f, .45f)); }
            else paper.Box(book, at2, Vector2.one * 68, Color.white, "LibCampIcon" + (i + 1), (i * 37 % 17) - 8);
        }
        paper.Text(book, Trial.On ? Trial.Progress(count) + $"　　紀念章 {Stamped}" : $"{count} / 17　" + (count == 17 ? "全校晴朗" : registry && registry.Remaining > 0 ? $"正門還差 {registry.Remaining} 區" : "正門已開放") + $"　　紀念章 {Stamped}", new(-262, -232), new(430, 30), 17, MenuPaper.Plum);
        paper.Text(book, "休息一下", new(262, 222), new(380, 40), 26, MenuPaper.Ink);
        float y = Thumbs.Pick(142, 156), gap = Thumbs.Pick(72, 80), points = Thumbs.Pick(22, 26); var size = new Vector2(372, Thumbs.Pick(56, 74));
        Add(book, new(262, y), size, "繼續遊戲", "Play", Close, points);
        Add(book, new(262, y -= gap), size, "儲存進度", "Save", () => Browse(true), points);
        Add(book, new(262, y -= gap), size, "讀取進度", "Book", () => Browse(false), points);
        Add(book, new(262, y -= gap), size, "設定", "Gear", OpenSettings, points);
        homeLabel = Add(book, new(262, y -= gap), size, "回到封面", "Home", ToTitle, points);
        askTitle = false;
        pauseNote = paper.Text(book, Thumbs.Say("Esc 繼續　　F10 設定　　B 校園紀念冊", ""), new(262, -232), new(400, 28), Thumbs.Pick(15, 20), new Color32(120, 98, 136, 255));
    }
    TextMeshProUGUI homeLabel, pauseNote;
    /// 存讀檔頁也叫 Album，這裡要指名紀念冊。
    static string Stamped => global::Album.Stamps + " / " + Trial.Stamps;

    void ToTitle()
    {
        if (!askTitle) { askTitle = true; homeLabel.text = "再按一次回封面"; pauseNote.text = "還沒儲存的進度會消失"; pauseNote.color = MenuPaper.Rose; return; }
        StartCoroutine(Across(Leave));
    }
    void Leave()
    {
        PurificationDirector.Cancel();
        Time.timeScale = previousScale = 1;
        AudioListener.pause = audioPaused = false;
        FindFirstObjectByType<PalaceMusic>()?.SetTitle(true);
        ShowTitle();
    }
    /// 從校園裡的其他畫面直接回封面，已經存好進度時用。
    internal void Home()
    {
        if (Open || paper == null) return;
        Hold(true);
        title = false; page = Page.Pause;
        StartCoroutine(Across(Leave));
    }

    RectTransform Book(Transform parent, float scale)
    {
        var b = paper.Group(parent, "Book", Vector2.zero, new(1868 * scale, 1078 * scale));
        paper.Box(b, Vector2.zero, new(1868 * scale, 1078 * scale), Color.white, "LibMenuSpread");
        b.localScale = Vector3.one * .94f;
        bookIn = b;
        return b;
    }
    RectTransform bookIn;

    // ---------------------------------------------------------------- 設定
    void OpenSettings()
    {
        from = page;
        Sound("turn");
        Spread();
    }
    /// 設定頁本身；從畫質頁回來時也用它重畫。
    void Spread()
    {
        volume = savedVolume = Mathf.RoundToInt(AudioListener.volume * 100);
        selection = 0;
        if (!Screen.fullScreen)
        {
            selection = Widths[0];
            foreach (int w in Widths) if (w <= MaxWidth && Mathf.Abs(w - Screen.width) < Mathf.Abs(selection - Screen.width)) selection = w;
        }
        savedSelection = selection;
        var s = Fresh(Page.Settings);
        paper.Veil(s, new Color(.13f, .08f, .22f, .62f));
        var book = Book(s, .56f);
        paper.Text(book, "聲音", new(-262, 222), new(380, 40), 26, MenuPaper.Ink);
        paper.Text(book, "主音量", new(-392, 128), new(140, 34), 20, MenuPaper.Ink, TextAlignmentOptions.Left);
        volumeText = paper.Text(book, "", new(-126, 128), new(120, 34), 20, MenuPaper.Plum, TextAlignmentOptions.Right);
        bar = paper.Box(book, new(-262, 84), new(388, 16), new Color(.36f, .26f, .50f, .22f)).rectTransform;
        fill = paper.Box(bar, Vector2.zero, new(388, 16), MenuPaper.Plum); fill.rectTransform.pivot = new(0, .5f); fill.rectTransform.anchorMin = fill.rectTransform.anchorMax = new(0, .5f); fill.rectTransform.anchoredPosition = Vector2.zero;
        knob = paper.Box(bar, Vector2.zero, new(46, 46), MenuPaper.Rose, "LibMenuPaw"); knob.rectTransform.anchorMin = knob.rectTransform.anchorMax = new(0, .5f);
        picks.Add(new MenuPaper.Pick { area = bar, look = on => knob.rectTransform.localScale = Vector3.one * (on ? 1.18f : 1) });
        paper.Text(book, Thumbs.Say("← → 調整，會馬上聽到", "拖曳爪子，會馬上聽到"), new(-262, 36), new(388, 28), Thumbs.Pick(15, 18), new Color32(120, 98, 136, 255));
        paper.Text(book, "操作", new(-262, -30), new(380, 36), 22, MenuPaper.Ink);
        string[] keys = { "WASD　走路", "Shift　跑步", "滑鼠　看四周", "E／左鍵　進門", "M　地圖　B　紀念冊", "Esc　暫停" };
        if (Thumbs.On) keys = new[] { "左下搖桿　走路", "推到底　跑步", "右邊拖曳　看四周", "黃色大鍵　進門", "右上角　地圖", "左上角　暫停" };
        for (int i = 0; i < keys.Length; i++) paper.Text(book, keys[i], new(-358 + 200 * (i % 2), -80 - 38 * (i / 2)), new(186, 30), 17, MenuPaper.Ink, TextAlignmentOptions.Left);
        flips = RideFlips;
        var ride = paper.Group(book, "鏡頭翻轉", new(-262, -214), new(388, Thumbs.Pick(44, 58))); var rideFace = paper.Box(ride, Vector2.zero, new(388, Thumbs.Pick(42, 56)), MenuPaper.Kraft);
        flipDot = paper.Box(ride, new(-166, 0), new(20, 20), MenuPaper.Plum); flipText = paper.Text(ride, "", new(18, 0), new(316, 36), 17, MenuPaper.Ink, TextAlignmentOptions.Left);
        paper.Text(book, "畫面", new(262, 222), new(380, 40), 26, MenuPaper.Ink);
        screenText = paper.Text(book, "", new(262, 184), new(380, 28), 15, new Color32(120, 98, 136, 255));
        float y = 140;
        void Mode(int width, string text)
        {
            var row = paper.Group(book, text, new(262, y), new(372, 44)); var face = paper.Box(row, Vector2.zero, new(372, 42), MenuPaper.Kraft);
            var dot = paper.Box(row, new(-158, 0), new(20, 20), MenuPaper.Plum); paper.Text(row, text, new(18, 0), new(300, 36), 18, MenuPaper.Ink, TextAlignmentOptions.Left);
            modes.Add((width, dot, face)); int me = modes.Count - 1;
            picks.Add(new MenuPaper.Pick { area = row, press = () => selection = width, look = on => modes[me].face.color = on ? MenuPaper.Gold : MenuPaper.Kraft });
            y -= 48;
        }
        // 手機沒有視窗大小，那一塊改放轉視角的速度
        if (Thumbs.On)
        {
            var fast = paper.Group(book, "轉視角速度", new(262, 18), new(372, 80)); var fastFace = paper.Box(fast, Vector2.zero, new(372, 78), MenuPaper.Kraft); var word = paper.Text(fast, "", Vector2.zero, new(350, 50), 24, MenuPaper.Ink);
            void Tell() => word.text = "轉視角　" + Thumbs.Speeds[Thumbs.Speed] + "　›"; Tell();
            picks.Add(new MenuPaper.Pick { area = fast, press = () => { Thumbs.Speed++; Tell(); }, look = on => fastFace.color = on ? MenuPaper.Gold : MenuPaper.Kraft });
        }
        else
        {
            Mode(0, "全螢幕");
            foreach (int w in Widths) if (w <= MaxWidth) Mode(w, $"視窗　{w} × {w * 9 / 16}");
        }
        float tall = Thumbs.Pick(44, 80);
        var look = paper.Group(book, "畫質", new(262, Thumbs.Pick(-150, 112)), new(372, tall)); var lookFace = paper.Box(look, Vector2.zero, new(372, tall - 2), MenuPaper.Kraft);
        paper.Text(look, "畫質　" + PictureWord + "　›", Vector2.zero, new(350, tall - 8), Thumbs.Pick(18, 24), MenuPaper.Ink);
        picks.Add(new MenuPaper.Pick { area = look, press = OpenPicture, look = on => lookFace.color = on ? MenuPaper.Gold : MenuPaper.Kraft });
        picks.Add(new MenuPaper.Pick { area = ride, press = () => flips = !flips, look = on => rideFace.color = on ? MenuPaper.Gold : MenuPaper.Kraft });
        float foot = Thumbs.Pick(-200, -178), deep = Thumbs.Pick(50, 78);
        Add(book, new(168, foot), new(184, deep), Thumbs.Say("返回　Esc", "返回"), null, LeaveSettings, Thumbs.Pick(18, 25), 0);
        Add(book, new(356, foot), new(184, deep), "套用", null, SaveSettings, Thumbs.Pick(20, 25), 0);
    }

    void LeaveSettings()
    {
        AudioListener.volume = savedVolume / 100f;
        Back();
    }

    void SaveSettings()
    {
        if (selection != savedSelection) { Apply(selection); PlayerPrefs.SetInt(Preference, selection); }
        AudioListener.volume = volume / 100f;
        PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume);
        PlayerPrefs.SetInt(RideSlot, flips ? 1 : 0);
        PlayerPrefs.Save();
        Back();
    }

    void Back()
    {
        Sound("turn");
        if (title) ShowTitle(latest != null ? 3 : 2);
        else ShowPause();
    }

    // ---------------------------------------------------------------- 每一格
    void Update()
    {
        if (paper == null)
        {
            if (!MenuPaper.Font || !CampusStage.Instance) return;
            Ready();
        }
        var keys = Keyboard.current;
        if (!Open)
        {
            bool free = !PlayerContext.PanelOpen && !DebugWeatherToggle.Visible && !PurificationDirector.Playing;
            hint.gameObject.SetActive(free && !Thumbs.On && !CampusWarmup.On);
            if (!free || keys == null || !(keys.f10Key.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame)) return;
            Hold(true);
            title = false;
            Sound("open");
            ShowPause();
            if (keys.f10Key.wasPressedThisFrame) OpenSettings();
            return;
        }
        hint.gameObject.SetActive(false);
        Animate();
        if (busy || picks.Count == 0 || opened == Time.frameCount) { Look(); return; }
        if (keys != null) Typed(keys);
        if (Open && !busy) Pointed();
        Look();
    }

    void Look() { for (int i = 0; i < picks.Count; i++) if (picks[i].area) picks[i].look?.Invoke(i == focus); }

    void Animate()
    {
        float dt = Time.unscaledDeltaTime; age += dt;
        if (bookIn) bookIn.localScale = Vector3.Lerp(bookIn.localScale, Vector3.one, 1 - Mathf.Exp(-16 * dt));
        if (page == Page.Title && logo)
        {
            float k = Mathf.Clamp01(age / .5f); k = 1 - Mathf.Pow(1 - k, 3);
            logo.anchoredPosition = new(0, LogoY + 5 * Mathf.Sin(Time.unscaledTime * 1.1f) + 60 * (1 - k)); logo.localRotation = Quaternion.Euler(0, 0, .8f * Mathf.Sin(Time.unscaledTime * .8f)); logo.localScale = Vector3.one * (.92f + .08f * k);
        }
        if (page == Page.Story && picture)
        {
            float k = 1 - Mathf.Pow(1 - Mathf.Clamp01(age / .45f), 3), zoom = Mathf.Lerp(1, .93f, Mathf.Clamp01(age / 9)); float side = beat % 2 == 0 ? 0 : 1;
            picture.uvRect = new Rect((1 - zoom) * side, (1 - zoom) * .5f, zoom, zoom);
            frame.anchoredPosition = new(Mathf.Lerp(150, 0, k), 34); frame.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-5, beat % 2 == 0 ? -.6f : .6f, k));
            caption.maxVisibleCharacters = Mathf.FloorToInt(Mathf.Max(0, age - .35f) * 26);
        }
        if (page == Page.Settings && fill)
        {
            fill.rectTransform.sizeDelta = new(Mathf.Max(16, 388 * volume / 100f), 16); knob.rectTransform.anchoredPosition = new(388 * volume / 100f, 0);
            volumeText.text = volume == 0 ? "靜音" : volume + "%"; AudioListener.volume = volume / 100f;
            screenText.text = $"目前 {Screen.width} × {Screen.height}";
            flipText.text = flips ? "09 鏡頭翻轉　開" : "09 鏡頭翻轉　關，路線變平穩"; flipDot.color = flips ? MenuPaper.Rose : new Color(.36f, .26f, .50f, .22f);
            foreach (var (w, dot, _) in modes) dot.color = w == selection ? MenuPaper.Rose : new Color(.36f, .26f, .50f, .22f);
        }
    }

    void Typed(Keyboard k)
    {
        if (k.escapeKey.wasPressedThisFrame)
        {
            switch (page)
            {
                case Page.Ask: StartCoroutine(Across(() => ShowTitle())); return;
                case Page.Story: Begin(); return;
                case Page.Pause: Resume(); return;
                case Page.Settings: LeaveSettings(); return;
                case Page.Picture: LeavePicture(); return;
                case Page.Album: LeaveAlbum(); return;
                default: return;
            }
        }
        if (k.f10Key.wasPressedThisFrame && page is Page.Title or Page.Pause) { OpenSettings(); return; }
        if (page == Page.Pause && k.bKey.wasPressedThisFrame) { AlbumBook.Ask(); Resume(); return; }
        if (page == Page.Settings && focus == 0)
        {
            if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) { volume = Mathf.Max(0, volume - 5); Sound("notch"); return; }
            if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) { volume = Mathf.Min(100, volume + 5); Sound("notch"); return; }
        }
        if (page == Page.Picture && Adjusted(k)) return;
        int next = focus;
        if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) next = Step(Vector2.up);
        else if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) next = Step(Vector2.down);
        else if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) next = Step(Vector2.left);
        else if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) next = Step(Vector2.right);
        if (page == Page.Settings)
        {
            // 左頁走到底接右頁第一項，照閱讀順序就走得完
            int ride = modes.Count + 2; bool down = k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame, up = k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame;
            if (focus == ride && down) next = 1; else if (focus == 1 && up) next = ride;
        }
        if (page == Page.Picture)
        {
            // 左邊走完接右邊，右邊走完是返回，再往下回到開頭
            bool down = k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame, up = k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame;
            if (down) next = (focus + 1) % picks.Count; else if (up) next = (focus + picks.Count - 1) % picks.Count;
        }
        if (next != focus) { focus = next; Sound("move"); Moved(); }
        if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) Press();
    }

    /// 等這一格的 Esc 過去再交還操作，免得同一下又把選單叫出來。
    void Resume() { Sound("close"); StartCoroutine(Late()); }
    IEnumerator Late() { busy = true; yield return null; Close(); }

    void Press()
    {
        if (focus >= picks.Count) return;
        // 會翻頁、闔上或存檔的項目自己有聲音，這裡只管按下去那一下
        var go = picks[focus].press; if (go != Resume && go != OpenSettings && go != OpenPicture && go != LeavePicture) Sound("pick");
        go?.Invoke();
    }

    void Moved()
    {
        if (page == Page.Album) confirm = -1;
        if (askNew && page == Page.Title) ShowTitle(focus);
        if (askTitle && page == Page.Pause) ShowPause(focus);
    }

    void Pointed()
    {
        var mouse = Mouse.current; if (mouse == null) return;
        var at = mouse.position.ReadValue();
        if (page == Page.Settings && bar)
        {
            if (!mouse.leftButton.isPressed) dragging = false;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(bar, at, null, out var local);
            if (mouse.leftButton.wasPressedThisFrame && Mathf.Abs(local.y) < Thumbs.Pick(28, 44) && Mathf.Abs(local.x) < Thumbs.Pick(215, 230)) { dragging = true; focus = 0; }
            if (dragging) { volume = Mathf.RoundToInt(100 * Mathf.Clamp01(local.x / 388 + .5f)); return; }
        }
        bool click = mouse.leftButton.wasPressedThisFrame, moved = mouse.delta.ReadValue().sqrMagnitude > 0;
        if (!click && !moved) return;
        for (int i = 0; i < picks.Count; i++)
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint(picks[i].area, at)) continue;
            if (focus != i) { focus = i; Sound("move"); int before = picks.Count; Moved(); if (picks.Count != before) return; }
            if (click && picks[i].press != null) Press();
            return;
        }
        if (click && Thumbs.On && page == Page.Story) Advance();      // 漫畫點哪裡都能翻
    }

    /// 測試用：目前頁面有沒有字超出框。
    internal List<string> Faults() => paper == null ? new List<string> { "menu not built" } : paper.Faults();
    internal string State => page + (busy ? " busy" : "") + " focus " + focus + "/" + picks.Count;
}
