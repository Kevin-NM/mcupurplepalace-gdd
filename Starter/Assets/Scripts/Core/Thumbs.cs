using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace MingChuan.CampusCore
{
/// 一關（或校園）要哪些觸控鍵。沒有列出來的地方可以拖曳轉視角，或當成滑鼠點。
public sealed class ThumbPlan
{
    /// UpDown 與 Sides 是只有兩個方向的大箭頭：換吧台、切道。
    public enum Pad { None, Stick, Cross, UpDown, Sides }
    /// at 從右下角量起（往左、往上都是正的），單位和選單一樣：畫面高 720。left 是負的就改從左邊量，給左手按。
    public readonly struct Button
    {
        public readonly string word; public readonly Key key; public readonly Vector2 at; public readonly float size;
        /// 依情況變字的鍵：每一格問一次，回傳 null 就收起來。整份 ThumbPlan 不換，走到一半鍵出現也不會打斷搖桿。
        public readonly System.Func<string> now;
        /// 關卡自己畫了這顆鍵的樣子（餐點圖、色塊），這裡只負責按。
        public readonly bool bare;
        public Button(string word,Key key,float left,float up,float size=104) { this.word=word; this.key=key; at=new(left,up); this.size=size; now=null; bare=aim=quiet=false; }
        public Button(System.Func<string> now,Key key,float left,float up,float size=132) { word=""; this.now=now; this.key=key; at=new(left,up); this.size=size; bare=aim=quiet=false; }
        Button(Key key,float left,float up,float size,System.Func<bool> live) { word=""; now=live==null?null:() => live()?"":null; this.key=key; at=new(left,up); this.size=size; bare=true; aim=quiet=false; }
        /// 按住時手指拖動也會轉視角：右手拇指可以邊按邊瞄準。用法是 new Button(...).Aim。
        public readonly bool aim; Button(in Button b,bool aim) { this=b; this.aim=aim; }
        public Button Aim => new(this,true);
        /// 依情況出現的鍵平常是亮的，表示「現在可以按」；安靜的和固定的鍵一樣是深色。
        public readonly bool quiet; Button(in Button b,bool aim,bool quiet) { this=b; this.aim=aim; this.quiet=quiet; }
        public Button Quiet => new(this,aim,true);
        public static Button Bare(Key key,float left,float up,float size,System.Func<bool> live=null) => new(key,left,up,size,live);
    }
    /// 左手：搖桿（走路，推到底是跑）或十字鍵（一次一格）。
    public Pad pad;
    /// 右邊空白處拖曳等於移動滑鼠。
    public bool look;
    /// 空白處的手指直接當成滑鼠左鍵，給用點的關卡。
    public bool pointer;
    /// 點一下空白處等於按這個鍵，例如跳過開場。
    public Key tap=Key.None;
    public Button[] buttons=System.Array.Empty<Button>();
}
/// 關卡實作這個，就會在畫面上得到自己要的觸控鍵；回傳 null 是這段演出不需要操作。
public interface IThumbs { ThumbPlan Thumbs { get; } }

/// 觸控層。手指的動作變成一組虛擬的鍵盤和滑鼠，原本讀鍵盤滑鼠的程式不必改。
/// 只有手機平台會啟用；電腦版從頭到尾不會建立任何東西，On 永遠是 false。
[DefaultExecutionOrder(-32000)]
public sealed class Thumbs : MonoBehaviour
{
    /// 這個平台用手指玩：選單排大一點、說明換成觸控的說法。
    public static bool On { get; private set; }
    /// 走路方向與力道（長度 0 到 1）。鍵盤只有八個方向，校園直接讀這個比較順。
    public static Vector2 Walk { get; private set; }
    /// 按著 Aim 鍵的那根手指，從按下的地方滑了多遠，單位同選單。放開後留著，因為虛擬按鍵晚一格才放開。不轉視角的關卡拿來當別的用（04 的弧線）。
    public static Vector2 Slide { get; private set; }
    /// 電腦版的說法與觸控的說法。
    public static string Say(string keys,string touch) => On?touch:keys;
    public static float Pick(float keys,float touch) => On?touch:keys;
    /// 瀏海、圓角、系統列佔掉的邊，換算成選單的單位：x 左、y 下、z 右、w 上。
    public static Vector4 Edge
    {
        get
        {
            if(!On) return Vector4.zero; var s=Screen.safeArea; float k=1/Unit;
            return new Vector4(Mathf.Max(s.x*k,Cut),s.y*k,Mathf.Max((Screen.width-s.xMax)*k,Cut),(Screen.height-s.yMax)*k);
        }
    }
    /// 測試用：假裝左右各有這麼寬的瀏海。
    internal static float Cut;
    static float Unit => Mathf.Min(Screen.width/1280f,Screen.height/720f);

    const string SpeedKey="Touch.Look";
    public static readonly string[] Speeds={"慢","普通","快","很快"};
    static readonly float[] turns={900,1350,1900,2600};        // 手指滑過一個畫面高，等於滑鼠走這麼多格（校園一格 0.1 度）
    public static int Speed { get => Mathf.Clamp(PlayerPrefs.GetInt(SpeedKey,1),0,Speeds.Length-1); set { PlayerPrefs.SetInt(SpeedKey,(value%Speeds.Length+Speeds.Length)%Speeds.Length); PlayerPrefs.Save(); } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        On=false; Walk=Slide=Vector2.zero; Cut=0;
        if(!Application.isMobilePlatform) return;
        On=true; var g=new GameObject("Thumbs"); DontDestroyOnLoad(g); g.AddComponent<Thumbs>();
    }

    // ---------------------------------------------------------------- 手指
    enum Role { Nothing, Pad, Look, Button, Mouse, Tap }
    sealed class Finger { internal int id; internal Role role; internal int button; internal Vector2 from,at,last; internal bool live,fresh,wait; }
    readonly Dictionary<int,Finger> fingers=new();
    readonly List<int> gone=new();
    readonly HashSet<Key> held=new(), sent=new();
    Keyboard keys; Mouse mouse; Vector2 point; bool pressed; bool sentPress;
    float byHand=1;                                             // 有人接上實體鍵盤或滑鼠來玩時，把觸控鍵收起來

    void Awake()
    {
        keys=InputSystem.AddDevice<Keyboard>("Thumb keys"); mouse=InputSystem.AddDevice<Mouse>("Thumb mouse"); point=new(Screen.width*.5f,Screen.height*.5f);
        Screen.sleepTimeout=SleepTimeout.NeverSleep;
    }
    void OnDestroy() { if(keys!=null) InputSystem.RemoveDevice(keys); if(mouse!=null) InputSystem.RemoveDevice(mouse); }
    void OnApplicationPause(bool away) { if(away) Release(); }
    void OnApplicationFocus(bool here) { if(!here) Release(); }
    void Release() { fingers.Clear(); held.Clear(); Walk=Slide=Vector2.zero; pressed=false; Send(Vector2.zero); }

    void Update()
    {
        Real();
        var to=Wanted(out bool menu); if(to!=plan || menu!=inMenu || skippable!=Drill.Skippable) { skippable=Drill.Skippable; Swap(to,menu); }
        Vector2 turn=Vector2.zero; held.Clear(); Walk=Vector2.zero; pressed=false; var before=point;
        Read();
        gone.Clear();
        foreach(var f in fingers.Values)
        {
            if(f.fresh) Take(f);
            if(f.role==Role.Button && plan.buttons[f.button].aim) { turn+=f.at-f.last; Slide=(f.at-f.from)/Mathf.Max(.01f,Unit); }
            switch(f.role)
            {
                case Role.Pad: Steer(f); break;
                case Role.Button: { var b=plan.buttons[f.button]; if(b.now==null || b.now()!=null) Press(f,b.key); else f.wait=false; break; }
                case Role.Look: turn+=f.at-f.last; break;
                case Role.Mouse: point=f.at; pressed=true; break;
                case Role.Tap: Press(f,plan.tap); break;
            }
            f.last=f.at; f.fresh=false; if(!f.live && !f.wait) gone.Add(f.id);      // 同一格按下又放開的，也至少算按了一格
        }
        foreach(var id in gone) fingers.Remove(id);
        Send(inMenu || plan is { pointer: true }?point-before:turn*(turns[Speed]/Mathf.Max(1,Screen.height)));
        if(byHand>0) { if(!escape) keys.MakeCurrent(); mouse.MakeCurrent(); }
        Draw();
    }

    /// 連點同一個鍵：上一下還沒放開時先空一格，才會算成兩下。
    void Press(Finger f,Key k) { if(f.fresh && sent.Contains(k)) { f.wait=true; return; } f.wait=false; held.Add(k); }

    bool escape;
    /// 實體鍵盤（含 Android 的返回鍵，它會變成 Esc）。返回鍵那一格讓它當主角，選單就收得到。
    void Real()
    {
        escape=false;
        foreach(var d in InputSystem.devices)
        {
            if(d==keys || d==mouse || !d.enabled) continue;
            if(d is Keyboard k) { if(k.escapeKey.wasPressedThisFrame) { escape=true; k.MakeCurrent(); } else if(k.anyKey.wasPressedThisFrame) byHand=0; }
            else if(d is Mouse m && m.leftButton.wasPressedThisFrame) byHand=0;
        }
    }

    readonly HashSet<int> seen=new(); readonly Dictionary<int,int> slots=new();
    void Read()
    {
        var screen=Touchscreen.current; if(screen==null) return; seen.Clear();
        for(int i=0;i<screen.touches.Count;i++)
        {
            var t=screen.touches[i]; int id=t.touchId.ReadValue(); if(id==0) continue;
            var phase=t.phase.ReadValue(); bool live=phase is UnityEngine.InputSystem.TouchPhase.Began or UnityEngine.InputSystem.TouchPhase.Moved or UnityEngine.InputSystem.TouchPhase.Stationary;
            slots.TryGetValue(i,out int old);
            if(id!=old)
            {
                slots[i]=id; if(phase==UnityEngine.InputSystem.TouchPhase.Canceled) continue; var from=t.startPosition.ReadValue();
                fingers[id]=new Finger{id=id,from=from,at=from,last=from,fresh=true,live=live}; byHand=1; seen.Add(id); continue;
            }
            if(!fingers.TryGetValue(id,out var f)) continue; seen.Add(id); if(live) f.at=t.position.ReadValue(); f.live=live;      // 抬起那一格的位置常常會跳，不算
        }
        foreach(var f in fingers.Values) if(!seen.Contains(f.id)) f.live=false;
    }

    /// 剛按下的手指決定自己是做什麼的，之後不再換。
    void Take(Finger f)
    {
        f.role=Role.Nothing;
        if(inMenu) { f.role=Role.Mouse; return; }
        var p=Local(f.at); int best=-1; float least=float.MaxValue;
        for(int i=0;i<faces.Count;i++) { if(!faces[i].root.gameObject.activeSelf) continue; var d=p-faces[i].at; float reach=Mathf.Max(Mathf.Abs(d.x)-faces[i].half.x,Mathf.Abs(d.y)-faces[i].half.y); if(reach<16 && reach<least) { least=reach; best=i; } }
        if(best>=0) { f.role=Role.Button; f.button=faces[best].index; if(f.button<0) { f.role=Role.Nothing; once.Add(faces[best].key); } return; }
        if(plan==null) return;                                    // 演出中只有暫停可以按
        if(plan.pad==ThumbPlan.Pad.Cross && (p-crossAt).magnitude<Arm*2.05f) { f.role=Role.Pad; return; }
        if(Two && Mathf.Abs(Along(p-crossAt))<Wing+84 && Mathf.Abs(Across(p-crossAt))<92) { f.role=Role.Pad; return; }
        if(plan.pad==ThumbPlan.Pad.Stick && p.x<size.x*.42f && p.y<size.y*.78f && !Busy(Role.Pad)) { f.role=Role.Pad; stickAt=new(Mathf.Max(p.x,Edge.x+Ring*.7f),Mathf.Max(p.y,Edge.y+Ring*.7f)); return; }
        if(plan.pointer) { f.role=Role.Mouse; return; }
        if(plan.tap!=Key.None) { f.role=Role.Tap; return; }
        if(plan.look && !Busy(Role.Look)) f.role=Role.Look;
    }
    bool Busy(Role r) { foreach(var f in fingers.Values) if(f.role==r && f.live) return true; return false; }
    readonly HashSet<Key> once=new();      // 暫停、地圖這類固定的鍵不在 plan.buttons 裡，按住多久都只送一下

    const float Ring=104, Arm=84, Wing=72;
    bool Two => plan!=null && plan.pad is ThumbPlan.Pad.UpDown or ThumbPlan.Pad.Sides;
    float Along(Vector2 d) => plan.pad==ThumbPlan.Pad.UpDown?d.y:d.x;
    float Across(Vector2 d) => plan.pad==ThumbPlan.Pad.UpDown?d.x:d.y;
    Vector2 stickAt, crossAt; int lean=-1; bool dash;
    void Steer(Finger f)
    {
        var p=Local(f.at);
        if(Two)
        {
            float a=Along(p-crossAt); if(Mathf.Abs(a)<8) { if(lean<0) return; } else lean=plan.pad==ThumbPlan.Pad.UpDown?(a>0?0:2):(a>0?1:3);
            Press(f,lean switch{0=>Key.W,1=>Key.D,2=>Key.S,_=>Key.A}); return;
        }
        if(plan.pad==ThumbPlan.Pad.Cross)
        {
            var d=p-crossAt; if(d.magnitude<16) return;
            // 斜著按時偏向原本的方向，手指微微晃動不會走錯格
            float x=Mathf.Abs(d.x)*(lean is 1 or 3?1.25f:1), y=Mathf.Abs(d.y)*(lean is 0 or 2?1.25f:1); lean=x>y?(d.x>0?1:3):(d.y>0?0:2);
            Press(f,lean switch{0=>Key.W,1=>Key.D,2=>Key.S,_=>Key.A}); return;
        }
        var v=(p-stickAt)/Ring; float far=v.magnitude; if(far<.14f) return;
        if(far>1.25f) { stickAt=p-v/far*Ring*1.25f; }                 // 拇指滑遠了，底座跟過去
        dash=far>(dash?.80f:.90f); Walk=v/far*Mathf.Clamp01(Mathf.InverseLerp(.10f,.62f,far));
        if(v.y>.38f*far) held.Add(Key.W); if(v.y<-.38f*far) held.Add(Key.S); if(v.x>.38f*far) held.Add(Key.D); if(v.x<-.38f*far) held.Add(Key.A);
        if(dash && !System.Array.Exists(plan.buttons,b => b.key==Key.LeftShift)) held.Add(Key.LeftShift);      // 05 的 Shift 是「翻滾」鍵，推到底時不能替玩家按住
    }

    void Send(Vector2 delta)
    {
        if(keys==null || mouse==null) return;
        foreach(var k in once) held.Add(k); once.Clear();
        if(!held.SetEquals(sent))
        {
            var s=new KeyboardState(); foreach(var k in held) if(k!=Key.None) s.Set(k,true);
            InputSystem.QueueStateEvent(keys,s); sent.Clear(); sent.UnionWith(held);
        }
        if(delta!=Vector2.zero || pressed!=sentPress) { InputSystem.QueueStateEvent(mouse,new MouseState{position=point,delta=delta}.WithButton(MouseButton.Left,pressed)); sentPress=pressed; }
    }

    // ---------------------------------------------------------------- 現在該有哪些鍵
    ThumbPlan plan; bool inMenu=true, skippable;
    static readonly ThumbPlan campus=new(){ pad=ThumbPlan.Pad.Stick, look=true };
    ThumbPlan Wanted(out bool menu)
    {
        menu=true; var registry=CampusZoneRegistry.Instance; if(!registry || !MenuPaper.Font) return null;
        if(registry.InChallenge) { if(LevelPause.Frozen) return null; menu=false; return registry.Hands?.Thumbs; }
        if(PlayerContext.PanelOpen || !PlayerContext.Root) return null;
        menu=false; return PurificationDirector.Playing?null:campus;
    }

    void Swap(ThumbPlan to,bool menu)
    {
        // 換場景時還按著的手指全部作廢，不會一進關卡就往前走，也不會誤按剛出現的鍵
        plan=to; inMenu=menu; fingers.Clear(); lean=-1; dash=false; Build();
    }

    // ---------------------------------------------------------------- 畫面
    sealed class Face { internal RectTransform root; internal Image back, rim; internal TextMeshProUGUI text; internal Vector2 at,half; internal int index; internal Key key; internal float warm; internal System.Func<string> now; }
    readonly List<Face> faces=new();
    RectTransform root,ground,stick,cross; Image ring,knob; readonly Image[] arms=new Image[4]; CanvasGroup group; Vector2 size=new(1280,720); Face use; Sprite disc,hoop,arrow; Vector4 edge; Vector2Int shape;
    static readonly Color Dark=new Color32(49,30,70,190), Light=new Color32(255,245,209,255), Gold=new Color32(255,200,84,235), Closed=new Color32(206,200,210,235), Rim=new Color32(255,245,209,120);      // 細邊：夜裡的關卡也找得到鍵

    Vector2 Local(Vector2 pixel) => pixel/Mathf.Max(.01f,Unit);
    void Make()
    {
        root=new GameObject("Thumbs canvas",typeof(RectTransform)).GetComponent<RectTransform>(); DontDestroyOnLoad(root.gameObject);
        var canvas=root.gameObject.AddComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=800;
        var s=root.gameObject.AddComponent<CanvasScaler>(); s.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution=new(1280,720); s.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        group=root.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts=group.interactable=false;
        disc=Shape((x,y)=>.98f-Mathf.Sqrt(x*x+y*y)); hoop=Shape((x,y)=>.055f-Mathf.Abs(Mathf.Sqrt(x*x+y*y)-.92f)); arrow=Shape((x,y)=>Mathf.Min(y+.42f,(.62f-y)*.62f-Mathf.Abs(x)*.80f));
    }
    /// 圖形用程式畫，不多帶圖檔：inside 大於零的地方是白的。
    static Sprite Shape(System.Func<float,float,float> inside)
    {
        const int n=160; var t=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp}; var c=new Color32[n*n];
        for(int y=0;y<n;y++) for(int x=0;x<n;x++) c[y*n+x]=new Color32(255,255,255,(byte)(255*Mathf.Clamp01(inside((x+.5f)/n*2-1,(y+.5f)/n*2-1)*n*.5f)));
        t.SetPixels32(c); t.Apply(false,true); return Sprite.Create(t,new Rect(0,0,n,n),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
    }
    RectTransform Group(Transform parent,string name,Vector2 at,Vector2 box) { var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent,false); r.anchorMin=r.anchorMax=Vector2.zero; r.sizeDelta=box; r.anchoredPosition=at; return r; }
    Image Picture(Transform parent,Sprite s,Vector2 at,Vector2 box,Color color)
    {
        var r=Group(parent,"Picture",at,box); r.anchorMin=r.anchorMax=Vector2.one*.5f; var i=r.gameObject.AddComponent<Image>(); i.sprite=s; i.color=color; i.raycastTarget=false; return i;
    }

    void Build()
    {
        if(!root) Make(); if(ground) Destroy(ground.gameObject); faces.Clear(); use=null; stick=cross=null; System.Array.Clear(arms,0,4);
        size=new Vector2(Screen.width,Screen.height)/Unit; edge=Edge; shape=new(Screen.width,Screen.height);
        ground=Group(root,"Controls",Vector2.zero,Vector2.zero); if(plan==null && inMenu) return;
        // 暫停永遠在左上角
        Add("II",Key.Escape,-1,new(edge.x+52,size.y-edge.w-52),new(76,76));
        if(plan==null) return;
        if(Drill.Skippable && !inMenu) Add("跳過",Key.N,-1,new(edge.x+160,size.y-edge.w-52),new(112,64));
        if(plan==campus)
        {
            Add("地圖",Key.M,-1,new(size.x-edge.z-178,size.y-edge.w-50),new(112,72)); Add("紀念冊",Key.B,-1,new(size.x-edge.z-62,size.y-edge.w-50),new(112,72));
            use=Add("",Key.E,-1,new(size.x-edge.z-190,edge.y+150),new(330,96)); use.root.gameObject.SetActive(false);
        }
        for(int i=0;i<plan.buttons.Length;i++) { var b=plan.buttons[i]; var f=Add(b.bare?"":b.word,b.key,i,new(b.at.x<0?edge.x-b.at.x:size.x-edge.z-b.at.x,edge.y+b.at.y),Vector2.one*b.size); if(b.now!=null) { f.now=b.now; f.root.gameObject.SetActive(false); } if(b.bare) f.back.enabled=f.rim.enabled=false; }
        if(plan.pad==ThumbPlan.Pad.Stick)
        {
            stick=Group(ground,"Stick",Rest,Vector2.one*Ring*2); Picture(stick,disc,Vector2.zero,Vector2.one*Ring*2,new Color(.19f,.12f,.27f,.34f)); ring=Picture(stick,hoop,Vector2.zero,Vector2.one*Ring*2,Light); knob=Picture(stick,disc,Vector2.zero,Vector2.one*92,Light);
        }
        if(Two)
        {
            bool tall=plan.pad==ThumbPlan.Pad.UpDown; crossAt=tall?new(edge.x+94,edge.y+Wing+88):new(edge.x+Wing+90,edge.y+104); cross=Group(ground,"Cross",crossAt,Vector2.one*Arm*3);
            for(int i=tall?0:1;i<4;i+=2) { var way=(tall?Vector2.up:Vector2.right)*(i<2?1:-1)*Wing; Picture(cross,disc,way,Vector2.one*136,Dark); Picture(cross,hoop,way,Vector2.one*136,Rim); arms[i]=Picture(cross,arrow,way,Vector2.one*104,Light); arms[i].rectTransform.localRotation=Quaternion.Euler(0,0,-90*i); }
        }
        if(plan.pad==ThumbPlan.Pad.Cross)
        {
            crossAt=new(edge.x+Arm*1.5f+24,edge.y+Arm*1.5f+22); cross=Group(ground,"Cross",crossAt,Vector2.one*Arm*3); Picture(cross,disc,Vector2.zero,Vector2.one*Arm*3.25f,new Color(.19f,.12f,.27f,.40f));
            for(int i=0;i<4;i++) { var way=i switch{0=>Vector2.up,1=>Vector2.right,2=>Vector2.down,_=>Vector2.left}; arms[i]=Picture(cross,arrow,way*Arm,Vector2.one*Arm*.98f,Light); arms[i].rectTransform.localRotation=Quaternion.Euler(0,0,-90*i); }
        }
    }
    Vector2 Rest => new(edge.x+Ring+46,edge.y+Ring+40);
    Face Add(string word,Key key,int index,Vector2 at,Vector2 box)
    {
        var r=Group(ground,word,at,box); var f=new Face{root=r,at=at,half=box*.5f,index=index,key=key}; bool round=Mathf.Abs(box.x-box.y)<1;
        f.back=Picture(r,round?disc:Card(),Vector2.zero,box,Dark); if(!round) { f.back.type=Image.Type.Sliced; f.back.pixelsPerUnitMultiplier=1; } else f.rim=Picture(r,hoop,Vector2.zero,box,Rim);
        var t=Group(r,"Word",Vector2.zero,new(round?box.x*.76f:box.x-20,box.y-8)); t.anchorMin=t.anchorMax=Vector2.one*.5f; f.text=t.gameObject.AddComponent<TextMeshProUGUI>();
        f.text.font=MenuPaper.Font; f.text.text=word; f.text.fontStyle=FontStyles.Bold; f.text.color=Light; f.text.alignment=TextAlignmentOptions.Center; f.text.textWrappingMode=TextWrappingModes.NoWrap; f.text.raycastTarget=false; f.text.enableAutoSizing=true; f.text.fontSizeMin=16; f.text.fontSizeMax=28;
        faces.Add(f); return f;
    }
    Sprite card;
    Sprite Card() { if(card) return card; var t=Resources.Load<Texture2D>("LibCard"); return card=Sprite.Create(t,new Rect(0,0,t.width,t.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(27,27,27,27)); }

    void Draw()
    {
        if(!root) return;
        if(shape!=new Vector2Int(Screen.width,Screen.height) || edge!=Edge) { fingers.Clear(); Build(); }
        group.alpha=Mathf.MoveTowards(group.alpha,byHand,Time.unscaledDeltaTime*6); float dt=Time.unscaledDeltaTime;
        if(use!=null)
        {
            if(!eye && Camera.main) eye=Camera.main.GetComponent<ClickSelector>(); var near=eye?eye.Hovered:null; use.root.gameObject.SetActive(near!=null);
            if(near!=null) { string word=near is CampusZoneEntrance e?e.Prompt:"互動"; if(use.text.text!=word) use.text.text=word; }
        }
        foreach(var f in faces)
        {
            if(f.now!=null) { string word=f.now(); if(f.root.gameObject.activeSelf!=(word!=null)) { f.root.gameObject.SetActive(word!=null); f.warm=0; } if(word==null) continue; if(f.text.text!=word) f.text.text=word; }
            bool show=Drill.Calls(f.key); bool down=false, call=show || f==use || f.now!=null && !plan.buttons[f.index].quiet; foreach(var g in fingers.Values) down|=g.live && g.role==Role.Button && g.button==f.index && f.index>=0; if(sent.Contains(f.key)) down=true;
            if(f.index>=0 && plan.buttons[f.index].aim && !plan.look) f.root.anchoredPosition=f.at+new Vector2(down?Mathf.Clamp(Slide.x,-100,100):0,0);
            f.warm=Mathf.MoveTowards(f.warm,down?1:0,dt*(down?20:6)); f.back.color=Color.Lerp(f==use && eye && eye.Hovered is CampusZoneEntrance { Playable: false }?Closed:call?Gold:Dark,Gold,f.warm); f.text.color=Color.Lerp(call?(Color)new Color32(58,38,88,255):Light,new Color32(58,38,88,255),f.warm); f.root.localScale=Vector3.one*(1-.07f*f.warm+(show?.07f*Mathf.Abs(Mathf.Sin(Time.unscaledTime*4)):0));
        }
        if(stick)
        {
            Finger hand=null; foreach(var f in fingers.Values) if(f.role==Role.Pad) hand=f; bool on=hand!=null; if(!on) dash=false;
            stick.anchoredPosition=on?stickAt:Vector2.Lerp(stick.anchoredPosition,Rest,1-Mathf.Exp(-12*dt)); var off=on?Vector2.ClampMagnitude(Local(hand.at)-stickAt,Ring):Vector2.zero; knob.rectTransform.anchoredPosition=on?off:Vector2.Lerp(knob.rectTransform.anchoredPosition,off,1-Mathf.Exp(-20*dt));
            bool show=!on && Drill.Calls(Key.W); if(show) knob.rectTransform.anchoredPosition=new Vector2(Mathf.Sin(Time.unscaledTime*3.2f),Mathf.Cos(Time.unscaledTime*3.2f))*46;
            var c=dash || show?Gold:Light; c.a=on || show?.85f:.38f; ring.color=c; c.a=on?.92f:.46f; knob.color=c;
        }
        if(cross)
        {
            bool on=false; foreach(var f in fingers.Values) on|=f.role==Role.Pad; if(!on) lean=-1;
            for(int i=0;i<4;i++) { if(!arms[i]) continue; var c=on && lean==i?Gold:Light; c.a=on && lean==i?1:.72f; arms[i].color=c; }
        }
    }
    ClickSelector eye;

    /// 測試用：現在畫面上的觸控鍵，名稱與中心的像素位置。
    internal IEnumerable<(string word,Vector2 pixel)> Shown { get { foreach(var f in faces) if(f.root && f.root.gameObject.activeInHierarchy) yield return (f.text.text==""?f.key.ToString():f.text.text,f.at*Unit); if(stick) yield return ("Stick",Rest*Unit); if(cross) yield return ("Cross",crossAt*Unit); } }
}
}
