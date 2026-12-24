using UnityEngine;

// Four stickers share a single atlas; the last one is the finale.
public sealed class CampusPassport : MonoBehaviour
{
    static Texture2D atlas;
    static Texture2D Atlas => atlas ? atlas : atlas = Resources.Load<Texture2D>("CampusStamps");
    static Rect Tile(int i) => new Rect(i % 2 * .5f, i < 2 ? .5f : 0, .5f, .5f);

    public static void Sticker(Rect rect, int i)
    {
        if (Atlas) GUI.DrawTextureWithTexCoords(rect, Atlas, Tile(i));
    }

    static readonly Color Ink = new Color32(49,30,70,240);
    static readonly Color Cream = new Color32(255,245,209,255);
    static readonly Color Mint = new Color32(121,238,194,255);
    ClickSelector selector;
    GUIStyle label;
    Font font;
    float finishTime = -10;

    void Awake() => selector = GetComponent<ClickSelector>();

    void OnEnable()
    {
        GameEvents.AllPurified += Celebrate;
    }

    void OnDisable()
    {
        GameEvents.AllPurified -= Celebrate;
    }

    void OnDestroy()
    {
        if (font) Destroy(font);
    }

    public void ResetNotices() => finishTime = -10;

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
            !selector || !selector.isActiveAndEnabled) return;
        if (label == null)
        {
            font = Font.CreateDynamicFontFromOSFont(MingChuan.CampusCore.SystemFont.Names, 28);
            label = new GUIStyle(GUI.skin.label) { font = font, alignment = TextAnchor.MiddleCenter };
        }
        var saved = GUI.matrix;
        float scale = Mathf.Min(Screen.width/1280f, Screen.height/720f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float cx = Screen.width / scale / 2, cy = Screen.height / scale / 2;
        var registry = MingChuan.CampusCore.CampusZoneRegistry.Instance;
        int count = registry.GetPurifiedCount();
        if (PurificationDirector.Playing)
        {
            if (Time.time - finishTime < 6) finishTime = Time.time;        // 全校慶祝等演出結束再出現
            // 淨化演出的字幕
            float age = PurificationDirector.Age, up = Mathf.SmoothStep(0,1,(age-1.0f)*3) * Mathf.SmoothStep(0,1,(4.3f-age)*4);
            if (up > .01f)
            {
                var zone = registry.Get(PurificationDirector.Zone);
                float y = Mathf.Lerp(Screen.height/scale+20, Screen.height/scale-150, up);
                Pill(new Rect(cx-246,y-6,492,96), Ink);
                Pill(new Rect(cx-240,y,480,84), Cream);
                Caption(new Rect(cx-230,y+4,460,46), zone.name+"　淨化！", 28, Ink);
                Caption(new Rect(cx-230,y+46,460,30), MingChuan.CampusCore.Trial.On ? MingChuan.CampusCore.Trial.Progress(count) : $"紫霧散了 {Mathf.Max(count,1)} / {registry.zones.Length}", 18, Ink);
            }
            GUI.matrix = saved;
            return;
        }
        // 觸控的暫停鍵在左上角，這一排往右讓開
        var edge = MingChuan.CampusCore.Thumbs.Edge; float left = MingChuan.CampusCore.Thumbs.On ? edge.x + 106 : 20;
        Pill(new Rect(left,20,212,44), Ink);
        Caption(new Rect(left,20,104,40), $"淨化 {count}/{MingChuan.CampusCore.Trial.Zones}", 18, Cream);
        Pill(new Rect(left+106,37,90,8), new Color(.42f,.34f,.5f));
        if (count > 0) Pill(new Rect(left+106,37,Mathf.Max(8,90f*count/MingChuan.CampusCore.Trial.Zones),8), Mint);
        Pill(new Rect(left+222,20,128,44), Ink);
        Caption(new Rect(left+222,20,128,44), $"紀念章 {Album.Stamps}/{MingChuan.CampusCore.Trial.Stamps}", 17, Cream);
        if (!MingChuan.CampusCore.Thumbs.On)
        {
            Pill(new Rect(20,72,212,34), Ink);
            Caption(new Rect(20,72,212,34), "M　地圖　　B　紀念冊", 16, Cream);
        }
        if ((MingChuan.CampusCore.Trial.On || MingChuan.CampusCore.Thumbs.On && count == 0) && registry.Next != null)
        {
            // 手機第一次玩、試玩版還有地方可以玩時，一直看得到要去哪裡
            Pill(new Rect(left,70,356,38), Ink);
            Caption(new Rect(left,70,356,38), "目標　" + registry.Next.name + "　" + MingChuan.CampusCore.Thumbs.Say("按 M 開地圖", "點「地圖」過去"), 18, Mint);
        }
        float t = Time.time - finishTime;
        if (t < 6) Finale(cx, t);
        if (selector.Hovered != null && !MingChuan.CampusCore.Thumbs.On)
        {
            string action = selector.Hovered switch
            {
                MingChuan.CampusCore.CampusZoneEntrance entry => entry.Prompt,
                _ => "互動"
            };
            string hint = "左鍵 / E　" + action;
            label.fontSize = 19;
            float wide = Mathf.Max(220, label.CalcSize(new GUIContent(hint)).x + 52);
            var prompt = new Rect(cx-wide/2,cy+42,wide,46);
            Pill(prompt, Ink);
            Caption(prompt, hint, 19, Cream);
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
