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
    int count, latest;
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
        count++;
        stampTime = Time.time;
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
            if (PlayerContext.Root && UnityEngine.InputSystem.Keyboard.current?.mKey.isPressed == true)
            {
                CampusMap(cx,cy);
                GUI.matrix = saved;
                return;
            }
            Pill(new Rect(20,96,164,34),Ink);
            Caption(new Rect(20,96,164,34),"按住 M　校園地圖",16,Cream);
            float age = Time.time - stampTime;
            Pill(new Rect(20,20,300,70), Ink);
            Caption(new Rect(28,20,100,70), $"淨化 {count}/3", 19, Cream);
            for (int i = 0; i < 3; i++)
            {
                float x = 150 + i*60;
                float extra = i == latest && age < .5f ? 12*Mathf.Sin(age*2*Mathf.PI) : 0;
                Pill(new Rect(x-26,29,52,52), collected[i] ? Mint : new Color(.42f,.34f,.5f));
                var tint = GUI.color;
                if (!collected[i]) GUI.color = new Color(1,1,1,.48f);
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

    void CampusMap(float cx,float cy)
    {
        Vector2 Map(float x,float z) => new(cx+(x+7)*8,cy+(24-z)*8);
        var paper=new Rect(cx-258,cy-341,516,682);
        GUI.DrawTexture(paper,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Ink,0,24);
        Caption(new Rect(cx-230,cy-333,460,40),"銘傳大學　桃園校區",24,Cream);
        var road=CampusArchitecture.Road;
        for(int i=1;i<road.Length;i++)
        {
            Vector2 a=road[i-1],b=road[i];
            int steps=Mathf.CeilToInt(Vector2.Distance(a,b)*2);
            for(int j=0;j<=steps;j++)
            {
                var v=Vector2.Lerp(a,b,(float)j/steps);
                var p=Map(v.x,v.y);
                Pill(new Rect(p.x-6,p.y-6,12,12),Cream);
            }
        }
        void Tag(float x,float z,string name,int palace=-1)
        {
            var p=Map(x,z);
            var rect=new Rect(p.x-53,p.y-15,106,30);
            bool clean=palace>=0 && collected[palace];
            Pill(rect,clean?Mint:palace<0?new Color(.26f,.31f,.4f):new Color(.56f,.28f,.68f));
            Caption(rect,name,16,clean?Ink:Cream);
        }
        Tag(-7,57,"P 觀光語文");
        Tag(-24,44,"M 設計",1);
        Tag(13,32,"S 資訊",0);
        Tag(9,45,"U 第二餐廳",2);
        Tag(-7.5f,45,"Q 圖書館");
        Tag(-7.5f,40,"明園");
        Tag(-6,31,"R 體育館");
        Tag(-8,14,"足球場");
        Tag(-17,-1,"側門");
        Tag(0,-1,"正門");
        var pos=PlayerContext.Root.position;
        var dot=Map(pos.x,pos.z);
        var facing=PlayerContext.Root.forward;
        Pill(new Rect(dot.x-10,dot.y-10,20,20),Ink);
        Pill(new Rect(dot.x-7,dot.y-7,14,14),Mint);
        Pill(new Rect(dot.x+facing.x*13-3,dot.y-facing.z*13-3,6,6),Mint);
        Caption(new Rect(cx-246,cy+276,492,32),"薄荷綠圓點是你的位置　·　放開 M 返回",17,Mint);
        Caption(new Rect(cx-246,cy+307,492,25),"© OpenStreetMap contributors · ODbL 1.0",14,Cream);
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
        Caption(new Rect(cx-142,y+10,384,62), "紫花開滿校園！", 38, Ink);
        Caption(new Rect(cx-142,y+68,384,44), "三座宮殿都恢復了生氣", 21, Ink);
    }
}
