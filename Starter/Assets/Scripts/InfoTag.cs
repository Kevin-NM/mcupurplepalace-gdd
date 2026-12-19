using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InfoTag : MonoBehaviour, IInfoDisplay
{
    public const float CanvasScale = 0.005f;
    public string title;
    [Range(0, 1)] public float backgroundOpacity = 0.6f;
    [TextArea] public string body;
    public Color accent = Color.white;
    public float heightOffset = 2f;
    [Min(0.01f)] public float sizeMul = 1f;
    [Min(0)] public float showDistance = 0f;
    public TMP_FontAsset font;
    [SerializeField] bool useSystemFont;
    TMP_FontAsset systemFont;

    Transform anchor;
    Canvas canvas;
    Sprite trim;
    TextMeshProUGUI heading, description;
    bool visible = true;

    void Awake()
    {
        // 先在父物件的座標軸抵銷縮放，再讓 Billboard 旋轉，避免斜坡上的字被拉歪。
        anchor = new GameObject("InfoTag_Anchor").transform;
        anchor.SetParent(transform, false);
        var panel = new GameObject("InfoTag_Canvas", typeof(RectTransform));
        var rect = (RectTransform)panel.transform;
        rect.SetParent(anchor, false);
        rect.localScale = Vector3.one * CanvasScale;
        canvas = panel.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        rect.sizeDelta = new Vector2(400, 140) * sizeMul;
        var background = panel.AddComponent<Image>();
        trim = PaperTrim.Create();
        background.sprite = trim;
        background.type = Image.Type.Sliced;
        background.color = new Color(.12f, .065f, .22f, backgroundOpacity);
        background.raycastTarget = false;
        panel.AddComponent<Billboard>().lockY = false;

        if (!font && useSystemFont)
            systemFont = TMP_FontAsset.CreateFontAsset("Microsoft JhengHei", "Regular", 60);
        heading = CreateLabel("Title", 0.5f, 48);
        heading.fontStyle = FontStyles.Bold;
        description = CreateLabel("Body", 0, 36);
        description.color = Color.white;
        SetInfo(title, body, accent);
        canvas.enabled = false;
    }

    TextMeshProUGUI CreateLabel(string label, float bottom, float size)
    {
        var rect = (RectTransform)new GameObject(label, typeof(RectTransform)).transform;
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = new Vector2(0, bottom);
        rect.anchorMax = new Vector2(1, bottom + 0.5f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font || systemFont) text.font = font ? font : systemFont;
        text.fontSize = size * sizeMul;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    public void SetInfo(string title, string body, Color accent)
    {
        this.title = title;
        this.body = body;
        this.accent = accent;
        if (!heading) return;
        heading.text = title;
        heading.color = Color.Lerp(accent, Color.white, .32f);
        description.text = body;
    }

    public void SetVisible(bool visible)
    {
        this.visible = visible;
        if (canvas) Refresh();
    }

    void OnEnable() => Refresh();
    void LateUpdate() => Refresh();
    void OnDisable()
    {
        if (canvas) canvas.enabled = false;
    }

    void OnDestroy()
    {
        if (anchor) Destroy(anchor.gameObject);
        if (trim) { Destroy(trim.texture); Destroy(trim); }
        if (systemFont) Destroy(systemFont);
    }

    void Refresh()
    {
        var scale = transform.lossyScale;
        var position = transform.position + Vector3.up * heightOffset;
        canvas.enabled = isActiveAndEnabled && visible &&
            scale.x != 0 && scale.y != 0 && scale.z != 0 &&
            (showDistance <= 0 || (PlayerContext.HeadPosition - position).sqrMagnitude <= showDistance * showDistance);
        if (!canvas.enabled) return;
        anchor.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
        anchor.position = position;
    }
}
