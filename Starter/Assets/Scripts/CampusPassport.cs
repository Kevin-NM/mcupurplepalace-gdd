using UnityEngine;
using UnityEngine.UI;

// Four stickers share a single atlas, in palace order followed by the finale.
public sealed class CampusPassport : MonoBehaviour
{
    static Texture2D atlas;
    static Texture2D Atlas => atlas ? atlas : atlas = Resources.Load<Texture2D>("CampusStamps");
    static Rect Tile(int i) => new Rect(i % 2 * .5f, i < 2 ? .5f : 0, .5f, .5f);

    public static void Sticker(Rect rect, int i)
    {
        if (Atlas) GUI.DrawTextureWithTexCoords(rect, Atlas, Tile(i));
    }

    public static void Badge(Transform parent, int i, Vector2 offset, float size)
    {
        var image = new GameObject("Stamp", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        image.transform.SetParent(parent, false);
        image.texture = Atlas;
        image.uvRect = Tile(i);
        image.raycastTarget = false;
        image.rectTransform.sizeDelta = Vector2.one * size;
        image.rectTransform.anchoredPosition = offset;
    }

    static readonly string[] Names = { "資訊宮殿", "設計宮殿", "餐飲宮殿" };
    static readonly Color Ink = new Color32(49,30,70,240);
    static readonly Color Cream = new Color32(255,245,209,255);
    static readonly Color Mint = new Color32(121,238,194,255);
    readonly bool[] collected = new bool[3];
    ClickSelector selector;
    GUIStyle label;
    Font font;
    int latest;
    float stampTime = -10, finishTime = -10;

    void Awake() => selector = GetComponent<ClickSelector>();

    void OnEnable()
    {
        GameEvents.PalacePurified += Collect;
        GameEvents.AllPurified += Celebrate;
    }

    void OnDisable()
    {
        GameEvents.PalacePurified -= Collect;
        GameEvents.AllPurified -= Celebrate;
    }

    void OnDestroy()
    {
        if (font) Destroy(font);
    }

    void Collect(PalaceId id)
    {
        int i = (int)id - 1;
        if (i < 0 || i >= collected.Length || collected[i]) return;
        collected[i] = true;
        latest = i;
        stampTime = Time.time;
    }

    bool IsClean(int i) => MingChuan.CampusCore.CampusZoneRegistry.Instance.Get(
        (MingChuan.CampusCore.ZoneId)(i+1)).state == MingChuan.CampusCore.ZoneState.Purified;

    public void ResetNotices()
    {
        stampTime = finishTime = -10;
        for (int i=0;i<3;i++) collected[i] = IsClean(i);
    }

    void Celebrate() => finishTime = Time.time;

    static void Pill(Rect r, Color color) =>
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, r.height / 2);

    void Caption(Rect rect, string text, int size, Color color)
    {
        label.fontSize = size;
        label.normal.textColor = color;
        GUI.Label(rect, text, label);
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || PlayerContext.PanelOpen ||
            PlayerContext.Zone == PalaceId.Design || !selector || !selector.isActiveAndEnabled) return;
        if (label == null)
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft JhengHei", "PingFang TC", "Noto Sans CJK TC" }, 28);
            label = new GUIStyle(GUI.skin.label) { font = font, alignment = TextAnchor.MiddleCenter };
        }
        var saved = GUI.matrix;
        float scale = Mathf.Min(Screen.width/1280f, Screen.height/720f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float cx = Screen.width / scale / 2, cy = Screen.height / scale / 2;
        if (PlayerContext.Zone == PalaceId.None)
        {
            Pill(new Rect(20,96,164,34),Ink);
            Caption(new Rect(20,96,164,34),"按 M　校園地圖",16,Cream);
            float age = Time.time - stampTime;
            Pill(new Rect(20,20,300,70), Ink);
            Caption(new Rect(28,20,100,70), $"淨化 {MingChuan.CampusCore.CampusZoneRegistry.Instance.GetPurifiedCount()}/17", 19, Cream);
            for (int i = 0; i < 3; i++)
            {
                float x = 150 + i*60;
                float extra = i == latest && age < .5f ? 12*Mathf.Sin(age*2*Mathf.PI) : 0;
                Pill(new Rect(x-26,29,52,52), IsClean(i) ? Mint : new Color(.42f,.34f,.5f));
                var tint = GUI.color;
                if (!IsClean(i)) GUI.color = new Color(1,1,1,.48f);
                Sticker(new Rect(x-24-extra,31-extra,48+2*extra,48+2*extra),i);
                GUI.color = tint;
            }
            float t = Time.time - finishTime;
            if (t < 6) Finale(cx, t);
            else if (age < 2)
            {
                Pill(new Rect(cx-160,36,320,56), Cream);
                Caption(new Rect(cx-160,36,320,56), Names[latest]+"　淨化成功！", 24, Ink);
            }
        }
        if (selector.Hovered != null)
        {
            string action = selector.Hovered switch
            {
                DoorPortal door when door.mode == PortalMode.Exit => "回到校園",
                DoorPortal door when door.palace != PalaceId.None => "進入" + Names[(int)door.palace-1],
                MingChuan.CampusCore.CampusZoneEntrance entry => entry.Prompt,
                PacketTableController => "操作指令台",
                CafeteriaCounterController => "開始點餐",
                _ => "互動"
            };
            var prompt = new Rect(cx-137,cy+42,274,46);
            Pill(prompt, Ink);
            Caption(prompt, "左鍵 / E　"+action, 19, Cream);
        }
        GUI.matrix = saved;
    }

    void Finale(float cx, float t)
    {
        float y = Mathf.Lerp(-190, 108, Mathf.SmoothStep(0,1,t/.45f))
            - 310*Mathf.SmoothStep(0,1,(t-5.5f)*2);
        for (int i=0; i<36; i++)
        {
            float phase = (t*.36f + i*.19f)%1;
            float x = cx + (i*137%840)-420 + 24*Mathf.Sin(i+t*4);
            Pill(new Rect(x, y-170+phase*395, 8, 14), i%2 == 0 ? Mint : Cream);
        }
        Pill(new Rect(cx-285,y+7,570,128), Ink);
        Pill(new Rect(cx-285,y,570,128), Cream);
        Sticker(new Rect(cx-276,y-8,142,142),3);
        int left = 17 - MingChuan.CampusCore.CampusZoneRegistry.Instance.GetPurifiedCount();
        Caption(new Rect(cx-142,y+10,384,62), left > 0 ? "紫花開滿校園！" : "十七區全部淨化！", 38, Ink);
        Caption(new Rect(cx-142,y+68,384,44), left > 0 ? $"正門紫霧已散，還有 {left} 區等你走一趟" : "期末結束，全校重現生機", 21, Ink);
    }
}
