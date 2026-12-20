using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// 沙盤互動：靠近按 E 或左鍵進入，移動既有主鏡頭俯視盤面，Esc 離開並保留道具。
public sealed class PacketTableController : MonoBehaviour, IClickable
{
    public PacketBoardBuilder builder;
    public PacketSimEngine engine;
    public Canvas screenUi;            // 指令模式中隱藏準星與紙箱遮罩
    public float interactDistance = 2.9f;
    public float cameraTime = 0.6f;

    public bool IsOpen { get; private set; }
    public bool Locked { get; private set; }
    public bool CanClick => isActiveAndEnabled && !Locked && !IsOpen && !PlayerContext.PanelOpen &&
        PlayerContext.Zone == PalaceId.Info && Near();
    public PacketTool Selected { get; private set; } = PacketTool.Arrow;

    private PacketHud hud;
    private PacketSounds sounds;
    private Camera view;
    private Vector3 restPosition;
    private Quaternion restRotation;
    private float blend, nextWeather;
    private bool closing;

    private bool Near()
    {
        if (!PlayerContext.Root) return false;
        Vector3 offset = PlayerContext.Root.position - transform.position;
        offset.y = 0f;
        return offset.magnitude <= interactDistance;
    }

    private void Awake()
    {
        sounds = new PacketSounds(gameObject);
        hud = new PacketHud(transform);
        hud.AddButton("箭頭", () => Select(PacketTool.Arrow), -354f);
        hud.AddButton("跳板", () => Select(PacketTool.Pad), -118f);
        hud.AddButton("執行", ToggleRun, 354f);
        hud.AddButton("提示", ShowHint, 118f);
        hud.Show(false);
        engine.Started += OnStarted;
        engine.Crashed += OnCrashed;
        engine.Cleared += OnCleared;
    }

    private void OnDestroy()
    {
        engine.Started -= OnStarted;
        engine.Crashed -= OnCrashed;
        engine.Cleared -= OnCleared;
        sounds.Dispose();
        hud.Dispose();
    }

    private Keyboard textKeyboard;
    private bool typedE, typedEscape;

    private void OnText(char c)
    {
        if (!Application.isFocused || textKeyboard.ctrlKey.isPressed || textKeyboard.altKey.isPressed) return;
        if (!IsOpen && (c == 'e' || c == 'E')) typedE = true;
        if (IsOpen && c == '\x1b') typedEscape = true;
    }

    private void OnDisable()
    {
        if (textKeyboard != null) textKeyboard.onTextInput -= OnText;
        textKeyboard = null;
        typedE = typedEscape = false;
        CloseNow();
    }

    private static readonly string[,] Hints = {
        { "車離開箭頭格時才會轉向", "找出端口正上方的轉彎點", "(2,2) 放向下箭頭" },
        { "車離開開關後門仍會開著", "從開關下方繞回上排", "(1,2) 放向下箭頭" },
        { "開關下一拍才生效", "讓白車往下繞，晚兩拍上橋", "(1,1) 放向下箭頭" },
        { "跳板保留來車方向", "找兩條路線交會、又能跳過兩處雜訊的格子", "(1,2) 放跳板" }
    };

    private int HintTier => Mathf.Min(3, engine.Failures / 2);

    private void ShowHint()
    {
        int stage = Array.IndexOf(PacketLevelData.Levels, engine.Board.Level);
        if (stage < 0 || HintTier == 0 || engine.State != PacketRunState.Editing) return;
        string hint = Hints[stage, HintTier - 1];
        if (HintTier == 3) hint += "（左下角為 0,0，向右、向上數）";
        hud.Say(hint, PacketHud.Good);
    }

    private void OnStarted()
    {
        if (IsOpen) sounds.Send();
        hud.SetError("");
        hud.Say("封包傳送中", PacketHud.Calm);
    }

    private void OnCrashed(string reason)
    {
        if (IsOpen) sounds.Crash();
        hud.SetError(reason);
        hud.Say("檢查紅色標記，再調整道具", PacketHud.Calm);
    }

    private void OnCleared()
    {
        if (IsOpen) sounds.Delivered();
    }

    /// 換題或過關時由 InfoPalaceManager 更新標題與提示。
    public void Announce(string title, string message, bool good)
    {
        hud.SetTitle(title);
        hud.SetError("");
        hud.Say(message, good ? PacketHud.Good : PacketHud.Calm);
        Selected = PacketTool.Arrow;
        Refresh();
    }

    public void Unlock() => Locked = false;
    public void Lock() => Locked = true;

    public void OnClick(Vector3 hitPoint)
    {
        if (CanClick) Open();
    }

    private void Open()
    {
        view = Camera.main;
        if (!view) return;
        restPosition = view.transform.localPosition;
        restRotation = view.transform.localRotation;
        blend = 0f;
        closing = false;
        IsOpen = PlayerContext.PanelOpen = true;
        if (screenUi) screenUi.enabled = false;
        SetCursor(false);
        Sign(false);
        hud.Show(true);
        nextWeather = 0f;
        Refresh();
    }

    /// 平滑退回第一人稱。盤面與道具保留在 PacketBoard。
    public void Close()
    {
        if (!IsOpen || closing) return;
        engine.Stop();
        closing = true;
        builder.ShowHover(null);
        hud.Show(false);
        SetCursor(true);
    }

    private void CloseNow()
    {
        if (!IsOpen) return;
        if (!closing)
        {
            engine.Stop();
            builder.ShowHover(null);
            hud.Show(false);
            SetCursor(true);
        }
        if (view)
        {
            view.transform.localPosition = restPosition;
            view.transform.localRotation = restRotation;
        }
        if (screenUi) screenUi.enabled = true;
        Sign(true);
        closing = false;
        IsOpen = PlayerContext.PanelOpen = false;
    }

    private void Sign(bool visible)
    {
        var tag = GetComponent<InfoTag>();
        if (tag) tag.SetVisible(visible);
    }

    private static void SetCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private void Update()
    {
        var keys = Keyboard.current;
        if (keys != textKeyboard)
        {
            if (textKeyboard != null) textKeyboard.onTextInput -= OnText;
            textKeyboard = keys;
            if (keys != null) keys.onTextInput += OnText;
        }
        bool enter = typedE && keys != null && !keys.eKey.isPressed && !keys.eKey.wasReleasedThisFrame;
        bool escape = typedEscape;
        typedE = typedEscape = false;
        if (!IsOpen)
        {
            if (keys != null && (keys.eKey.wasPressedThisFrame || enter) && Cursor.lockState == CursorLockMode.Locked && CanClick) Open();
            return;
        }
        // F8 或傳送離開宮殿時立刻歸還鏡頭。
        if (PlayerContext.Zone != PalaceId.Info) { CloseNow(); return; }
        if (closing) return;

        if (Time.unscaledTime >= nextWeather)
        {
            nextWeather = Time.unscaledTime + 0.5f;
            hud.SetLog(WeatherLog());
        }
        if (keys != null)
        {
            if (keys.escapeKey.wasPressedThisFrame || escape) { Close(); return; }
            if (keys.digit1Key.wasPressedThisFrame) Select(PacketTool.Arrow);
            if (keys.digit2Key.wasPressedThisFrame) Select(PacketTool.Pad);
            if (keys.spaceKey.wasPressedThisFrame) ToggleRun();
            else if (keys.rKey.wasPressedThisFrame) StopRun();
        }
        Refresh();
        Point(Mouse.current);
    }

    private void LateUpdate()
    {
        if (!IsOpen || !view) return;
        blend = Mathf.MoveTowards(blend, closing ? 0f : 1f, Time.deltaTime / Mathf.Max(0.01f, cameraTime));
        float s = Mathf.SmoothStep(0f, 1f, blend);
        var pivot = view.transform.parent;
        Vector3 from = pivot ? pivot.TransformPoint(restPosition) : restPosition;
        Quaternion turn = pivot ? pivot.rotation * restRotation : restRotation;
        view.transform.SetPositionAndRotation(Vector3.Lerp(from, builder.Anchor.position, s),
            Quaternion.Slerp(turn, builder.Anchor.rotation, s));
        if (closing && blend <= 0f) CloseNow();
    }

    private void Point(Mouse mouse)
    {
        if (mouse == null) { builder.ShowHover(null); return; }
        Vector2 at = mouse.position.ReadValue();
        bool left = mouse.leftButton.wasPressedThisFrame, right = mouse.rightButton.wasPressedThisFrame;
        if (hud.Hover(at, left) || blend < 1f || !builder.TryPick(view.ScreenPointToRay(at), out var cell))
        {
            builder.ShowHover(null);
            return;
        }
        bool editing = engine.State == PacketRunState.Editing;
        bool usable = engine.Board.Level[cell] == PacketCell.Empty;
        builder.ShowHover(editing && usable ? cell : (Vector2Int?)null);
        if (!left && !right) return;
        if (!editing)
        {
            if (engine.State == PacketRunState.Running) hud.Say("先按「停止」，就能重新鋪路", PacketHud.Alarm);
            return;
        }
        if (left) Use(cell, usable);
        else if (engine.Board.Remove(cell)) Edited("已收回道具");
    }

    private void Use(Vector2Int cell, bool usable)
    {
        var board = engine.Board;
        if (!usable) hud.Say("這一格有設備，不能放道具", PacketHud.Alarm);
        else if (board.ToolAt(cell) != PacketTool.None)
        {
            if (Selected == PacketTool.Arrow && board.Rotate(cell)) Edited(null);
            else hud.Say("這一格已有道具，右鍵可以收回", PacketHud.Alarm);
        }
        else if (board.Place(cell, Selected)) Edited(null);
        else hud.Say((Selected == PacketTool.Arrow ? "箭頭" : "跳板") + "用完了，右鍵可以收回", PacketHud.Alarm);
    }

    private void Edited(string message)
    {
        sounds.Edit();
        builder.SyncProps(engine.Board);
        hud.Say(message ?? engine.Board.Level.Hint, PacketHud.Calm);
    }

    private void Select(PacketTool tool)
    {
        if (engine.State == PacketRunState.Editing && (tool != PacketTool.Pad || engine.Board.Level.Pads > 0))
            Selected = tool;
    }

    private void ToggleRun()
    {
        if (engine.State == PacketRunState.Editing) engine.Run();
        else StopRun();
    }

    private void StopRun()
    {
        if (engine.Stop()) hud.Say("已歸位，道具都還在", PacketHud.Calm);
    }

    private void Refresh()
    {
        if (engine.Board == null) return;
        bool editing = engine.State == PacketRunState.Editing;
        int arrows = engine.Board.Left(PacketTool.Arrow), pads = engine.Board.Left(PacketTool.Pad);
        hud.SetButton(0, "箭頭 ×" + arrows, Selected == PacketTool.Arrow, editing);
        hud.SetButton(1, "跳板 ×" + pads, Selected == PacketTool.Pad, editing && engine.Board.Level.Pads > 0);
        hud.SetButton(2, editing ? "執行" : "停止", true, engine.State != PacketRunState.Cleared);
        hud.SetButton(3, HintTier == 0 ? "提示" : $"提示 {HintTier}/3", false, editing && HintTier > 0);
        if (engine.State == PacketRunState.Running)
        {
            hud.SetBeat(engine.Sim.BeatNumber);
            if (engine.Sim.Repeating) hud.Say("封包在繞圈！按「停止」調整路線", PacketHud.Alarm);
        }
        else if (editing) hud.SetBeat(0);
    }

    // 天氣只作機房情境，不影響解法。缺少氣象站或資料時照常遊玩。
    private static string WeatherLog()
    {
        var hub = WeatherRuleHub.Instance;
        var data = hub ? hub.Latest : null;
        var rules = WeatherRules.Current;
        var text = new System.Text.StringBuilder("機房日誌\n");
        if (data == null || !data.valid) text.Append("氣象站離線，採標準環境\n");
        else
        {
            var culture = CultureInfo.InvariantCulture;
            text.Append(string.IsNullOrWhiteSpace(data.stationName) ? "測站不明" : data.stationName).Append("　")
                .Append(string.IsNullOrWhiteSpace(data.weather) ? "--" : data.weather).Append('\n')
                .Append(float.IsNaN(data.temperature) ? "--" : data.temperature.ToString("0.0", culture)).Append("°C　濕度 ")
                .Append(float.IsNaN(data.humidity) ? "--" : data.humidity.ToString("0", culture)).Append("%\n");
        }
        if (rules.hot) text.Append("高溫：散熱風扇全速運轉\n");
        if (rules.rain) text.Append("降雨：外牆排水運作中\n");
        if (rules.fog) text.Append("濃霧：機房除濕已啟動\n");
        if (!rules.hot && !rules.rain && !rules.fog) text.Append("溫濕度正常\n");
        return text.Append("來源：").Append(hub ? hub.SourceStatus : "離線").ToString();
    }
}

/// 指令台介面。點擊自行比對矩形，不需要場景內的 EventSystem。
internal sealed class PacketHud
{
    internal static readonly Color Calm = new Color(0.95f, 0.93f, 0.98f), Good = new Color(0.25f, 1f, 0.92f),
        Alarm = new Color(1f, 0.55f, 0.5f);
    private static readonly Color Card = new Color(0.11f, 0.08f, 0.22f, 1f), Edge = new Color(0.1f, 0.85f, 0.82f, 1f),
        Idle = new Color(0.27f, 0.22f, 0.47f, 1f), Ink = new Color(0.08f, 0.06f, 0.17f);

    private sealed class Button
    {
        public RectTransform Rect; public Image Face; public TMP_Text Label;
        public Action Press; public bool Active, Enabled;
    }

    private readonly List<Button> buttons = new List<Button>();
    private readonly Canvas canvas;
    private readonly TMP_FontAsset font;
    private readonly TMP_Text title, message, log, error, beat;

    internal PacketHud(Transform owner)
    {
        font = TMP_FontAsset.CreateFontAsset("Microsoft JhengHei", "Regular", 60);
        var root = new GameObject("PacketHud", typeof(RectTransform));
        root.transform.SetParent(owner, false);
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var top = Panel(new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(980f, 124f));
        CampusPassport.Badge(top, 0, new Vector2(-422f, 9f), 118f);
        title = Text(top, new Vector2(0f, 28f), new Vector2(568f, 52f), 36f, TextAlignmentOptions.Center);
        title.color = Good;
        beat = Text(top, new Vector2(382f, 28f), new Vector2(180f, 48f), 30f, TextAlignmentOptions.Center);
        var feedback = Panel(new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(400f, 210f));
        error = Text(feedback, Vector2.zero, new Vector2(354f, 184f), 29f, TextAlignmentOptions.Left);
        error.textWrappingMode = TextWrappingModes.Normal;
        error.color = Alarm;
        SetError("");
        message = Text(top, new Vector2(50f, -26f), new Vector2(810f, 48f), 30f, TextAlignmentOptions.Center);

        var side = Panel(new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(400f, 210f));
        log = Text(side, Vector2.zero, new Vector2(360f, 186f), 24f, TextAlignmentOptions.Left);
        log.lineSpacing = 8f;

        var bar = Panel(new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(980f, 158f));
        var help = Text(bar, new Vector2(0f, -50f), new Vector2(940f, 40f), 24f, TextAlignmentOptions.Center);
        help.text = "左鍵 放置／旋轉　右鍵 收回　1、2 選道具　空白鍵 執行／停止　R 歸位　Esc 離開";
        toolbar = bar;
    }

    private readonly RectTransform toolbar;

    private readonly Sprite trim = PaperTrim.Create();

    private RectTransform Box(Transform parent, string name, Color color)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = trim;
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    // 兩張錯開的紙卡做出層次。
    private RectTransform Panel(Vector2 corner, Vector2 offset, Vector2 size)
    {
        var back = Box(canvas.transform, "Edge", Edge);
        back.anchorMin = back.anchorMax = back.pivot = corner;
        back.anchoredPosition = offset;
        back.sizeDelta = size;
        var face = Box(back, "Card", Card);
        face.anchorMin = Vector2.zero;
        face.anchorMax = Vector2.one;
        face.offsetMin = new Vector2(0f, 5f);
        face.offsetMax = new Vector2(0f, 0f);
        return face;
    }

    private TMP_Text Text(Transform parent, Vector2 at, Vector2 size, float points, TextAlignmentOptions align)
    {
        var rect = (RectTransform)new GameObject("Text", typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = at;
        rect.sizeDelta = size;
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font) text.font = font;
        text.fontSize = points;
        text.alignment = align;
        text.color = Calm;
        text.richText = false;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.enableAutoSizing = true;
        text.fontSizeMin = 14f;
        text.fontSizeMax = points;
        return text;
    }

    internal void AddButton(string label, Action press, float x)
    {
        var rect = Box(toolbar, label, Idle);
        rect.anchoredPosition = new Vector2(x, 26f);
        rect.sizeDelta = new Vector2(218f, 72f);
        var text = Text(rect, Vector2.zero, new Vector2(208f, 60f), 32f, TextAlignmentOptions.Center);
        text.text = label;
        buttons.Add(new Button { Rect = rect, Face = rect.GetComponent<Image>(), Label = text, Press = press });
    }

    internal void SetButton(int index, string label, bool active, bool enabled)
    {
        var button = buttons[index];
        if (button.Label.text != label) button.Label.text = label;
        button.Active = active;
        button.Enabled = enabled;
    }

    /// 回傳游標是否在介面上，避免點擊穿透到盤面。
    internal bool Hover(Vector2 at, bool click)
    {
        Button pressed = null;
        foreach (var button in buttons)
        {
            bool over = button.Enabled && RectTransformUtility.RectangleContainsScreenPoint(button.Rect, at, null);
            Color face = button.Active ? Edge : Idle;
            if (over) face = Color.Lerp(face, Color.white, 0.3f);
            if (!button.Enabled) face = new Color(face.r * 0.45f, face.g * 0.45f, face.b * 0.5f, 1f);
            button.Face.color = face;
            float lift = over ? (click ? -4f : 5f) : 0f;
            var glyph = button.Label.rectTransform;
            glyph.anchoredPosition = Vector2.MoveTowards(glyph.anchoredPosition,
                Vector2.up * lift, 85f * Time.unscaledDeltaTime);
            button.Label.color = button.Active && button.Enabled ? Ink : Calm;
            if (over && click) pressed = button;
        }
        pressed?.Press();
        foreach (Transform panel in canvas.transform)
            if (panel.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)panel, at, null)) return true;
        return false;
    }

    internal void SetTitle(string text) => title.text = text;
    internal void SetBeat(int number) => beat.text = number == 0 ? "" : $"第 {number} 拍";
    internal void SetError(string reason)
    {
        error.text = reason;
        error.transform.parent.parent.gameObject.SetActive(reason.Length > 0);
    }
    internal void SetLog(string text) { if (log.text != text) log.text = text; }
    internal void Say(string text, Color color) { message.text = text; message.color = color; }
    internal string Message => message.text;
    internal void Show(bool on) { if (canvas) canvas.enabled = on; }
    internal void Dispose()
    {
        if (font) UnityEngine.Object.Destroy(font);
        if (trim)
        {
            UnityEngine.Object.Destroy(trim.texture);
            UnityEngine.Object.Destroy(trim);
        }
    }
}
