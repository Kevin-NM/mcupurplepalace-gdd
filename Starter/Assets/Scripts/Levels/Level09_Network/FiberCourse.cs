using System;
using System.Collections.Generic;
using System.Numerics;

namespace MingChuan.Level09_Network
{
/// Mover 是會換道的封包；Pane 是只擋一條光纖的相位膜；Pad 是加速板，踩上去會飛；Slam 是核心砸下來的拳頭；Shock 是整排震波。
public enum Thing { Crate, Wall, Gap, Gate, Hoop, Bit, Tip, Mover, Pane, Pad, Slam, Shock }

/// 賽道上的一件東西。z 是沿賽道的距離，lane 是 -1 左、0 中、1 右。
public sealed class Mark
{
    public Thing kind;
    public float z, len, h;
    public int lane, to, color, route;
    public string text;
    public bool done, hit, live;
    /// 會換道的封包離玩家多遠時在哪一條光纖上：1.9 秒前開始滑，1.1 秒前就停好，來得及看清楚。
    public float X(float ahead,float speed)
    {
        if(kind!=Thing.Mover) return lane*FiberCourse.Lane;
        float t=ahead/Math.Max(8,speed), k=Math.Clamp((1.9f-t)/.8f,0,1);
        k=k*k*(3-2*k);
        return (lane+(to-lane)*k)*FiberCourse.Lane;
    }
    public int Lands => kind==Thing.Mover?to:lane;
}

/// 一條路：中心線、上面的東西、長度。
public sealed class FiberTrack
{
    public FiberPath path;
    public List<Mark> marks;
    public float end;
}

/// 整條賽道：六個區域、各區速度、檢查點、捷徑與每一件障礙。純資料，遊戲與證明程式共用。
public static class FiberCourse
{
    public const float Lane=2.5f, DoorZ=300, CanyonZ=960, TunnelIn=1700, TunnelOut=2240, FortZ=3160, Arena=3400;
    public const float LeapFrom=1290, LeapTo=1360, ForkZ=1400, MergeZ=1642, ExpressSpeed=25;
    /// 機房、資料城、光纖峽谷、相位隧道、雲端、紫霧要塞。
    public static readonly float[] Zones={0,DoorZ,CanyonZ,TunnelIn,TunnelOut,FortZ};
    public static readonly float[] Speeds={12.5f,17,19,21,24.5f,22};
    public static readonly string[] Names={"CC 機房","霓虹資料城","光纖峽谷","相位隧道","雲端超頻","紫霧要塞"};
    /// 檢查點。最後三個是核心的三個階段，在環道上原地重來，沒有固定位置。
    public static readonly float[] Starts={0,DoorZ,640,CanyonZ,LeapTo+4,TunnelIn,2094,TunnelOut,2700,FortZ,Arena,Arena,Arena};
    public const int BossPoint=10;
    public static int Zone(float z) { int s=0; for(int i=1;i<Zones.Length;i++) if(z>=Zones[i]) s=i; return s; }
    public static float Speed(float z) => Speeds[Zone(z)];

    [ThreadStatic] static List<Mark> list;
    [ThreadStatic] static int route;
    static Mark Add(Thing k,float z,int lane=0,int color=0,float len=0,float h=0,string text=null)
    {
        var m=new Mark{kind=k,z=z,lane=lane,to=lane,color=color,len=len,h=h,text=text,route=route};
        list.Add(m); return m;
    }
    static void Crate(float z,params int[] lanes) { foreach(var l in lanes) Add(Thing.Crate,z,l); }
    static void Wall(float z,params int[] lanes) { foreach(var l in lanes) Add(Thing.Wall,z,l); }
    static void Gap(float z,float len,params int[] lanes) { foreach(var l in lanes) Add(Thing.Gap,z,l,0,len); }
    static void Gate(float z,int color) => Add(Thing.Gate,z,0,color);
    static void Mover(float z,int from,int to) => Add(Thing.Mover,z,from).to=to;
    /// 左、中、右各一色：C 青、O 橘、減號是空的。
    static void Panes(float z,string colors) { for(int i=0;i<3;i++) if(colors[i]!='-') Add(Thing.Pane,z,i-1,colors[i]=='O'?1:0); }
    static void Hoop(float z,int lane,bool high=false) => Add(Thing.Hoop,z,lane,0,0,high?2.3f:1.15f);
    static void Tip(float z,string text) => Add(Thing.Tip,z,0,0,0,0,text);
    static void Bits(float z0,float z1,int lane,float step=3.4f) { for(float z=z0;z<=z1+.01f;z+=step) Add(Thing.Bit,z,lane,0,0,.85f); }
    /// 光點從一條光纖斜斜接到另一條，帶著玩家換道。
    static void Weave(float z0,float step,params int[] lanes) { for(int i=0;i<lanes.Length;i++) Bits(z0+i*step,z0+i*step+step*.5f,lanes[i],step*.25f); }
    /// 一排光點畫成跳躍的拋物線，跳過去就會全部吃到。
    static void Arc(float z,int lane,float speed)
    {
        for(int i=-3;i<=3;i++)
        {
            float t=.37f+i*.1f, y=FiberSim.JumpSpeed*t-FiberSim.Gravity/2*t*t;
            Add(Thing.Bit,z+i*.1f*speed,lane,0,0,.85f+Math.Max(0,y));
        }
    }
    static readonly int[] All={-1,0,1};

    /// 設定裡關掉鏡頭翻轉時是 true，在建立 FiberSim 之前設好。障礙、長度與判定完全一樣。
    public static bool Calm;
    static FiberPath Path() => new FiberPath(-48,new Vector3(0,0,-48),Calm)
        .Go(348)
        // 資料城：出門俯衝，左右大彎穿過環形大樓
        .Go(50).Go(64,0,-12).Go(56).Go(110,55,0,24).Go(140,-80,4,28).Go(50,0,4).Go(110,50,-4,24).Go(80)
        // 光纖峽谷：下切、貼著左側牆、飛越斷崖、和捷徑上下交錯
        .Go(60,0,-10).Go(50).Go(170,-100,0,-72).Go(50,0,5).Go(70).Go(110,60,0,24).Go(60,0,7).Go(90,-40,0,-20).Go(80)
        // 相位隧道：轉彎之後整條管子旋轉一圈
        .Go(50).Go(100,45,-5,18).Go(40).Go(190,0,0,0,360).Go(100,-50,5,-18).Go(60)
        // 雲端：衝出隧道、大迴圈、連續大彎、波浪
        .Go(60,0,10).Go(64,0,0).Go(36).Loop(200,7f).Go(60).Go(130,-75,0,-30).Go(130,90,-6,30).Go(70).Go(40,0,4).Go(46,0,-4).Go(36)
        // 要塞前
        .Go(120,-40,-4,-20).Go(120)
        // 繞著核心城的環道
        .Go(60,-12,1.2f,0,-12);

    public static FiberTrack[] Build()
    {
        var main=new FiberTrack{path=Path(),end=float.MaxValue};
        list=main.marks=new List<Mark>(); route=0;
        // ---- 0 CC 機房：教切道、跳躍與高牆
        Tip(4,"A / D 切換左、中、右三條光纖");
        Bits(28,58,0,3);
        Tip(52,"前面有紫霧封包，換到旁邊的光纖");
        Crate(82,0); Bits(90,108,-1,3);
        Crate(118,-1,1);
        Tip(126,"空白鍵跳躍，跳過紫色封包牆");
        Crate(156,All); Arc(156,0,12.5f);
        Tip(168,"防火牆跳不過，只能換道");
        Wall(194,0,-1);
        Tip(204,"穿過金環可以補回一格護盾");
        Hoop(216,1);
        Crate(240,1); Wall(240,0);
        Bits(246,276,-1);
        Tip(262,"出口打開了，準備提速！");
        // ---- 1 霓虹資料城：斷軌、金環、會移動的封包
        Tip(306,"前方斷軌！按空白鍵跳過去");
        Gap(344,6,All); Arc(347,0,17);
        Wall(386,-1,1); Crate(410,0);
        Gap(440,6,0); Crate(443,-1,1);
        Tip(458,"連穿三個金環！");
        Hoop(478,-1); Hoop(500,0); Hoop(522,1);
        Gap(552,7,-1,0); Bits(546,568,1);
        Wall(592,1); Crate(592,0);
        Tip(600,"會移動的封包！看地上的箭頭，它會滑到那一條");
        Mover(640,-1,1); Weave(646,12,0,-1);
        Mover(674,1,-1); Bits(680,692,0);
        Gap(704,6,All); Hoop(707,0,true);
        Wall(736,0); Wall(758,1); Wall(780,-1); Weave(740,22,-1,0,1);
        Mover(808,0,1); Crate(808,-1);
        Crate(838,All); Arc(838,1,17);
        Wall(866,0,-1); Hoop(878,1);
        Gap(904,7,All); Arc(907,0,17);
        Mover(934,1,0); Wall(934,-1);
        // ---- 2 光纖峽谷：側牆、飛越斷崖、捷徑
        Tip(964,Calm?"沿著峽谷的峭壁衝！":"貼著側牆衝！光纖會把衝浪板吸住");
        Crate(996,0,1); Bits(988,1006,-1);
        Gap(1024,7,All); Arc(1027.5f,0,19);
        Wall(1056,1,0);
        Mover(1090,-1,0); Bits(1096,1112,1);
        Crate(1124,0,1); Wall(1150,-1); Crate(1150,1);
        Gap(1180,7,0,1); Bits(1172,1194,-1);
        Hoop(1210,0); Crate(1236,All); Arc(1236,0,19);
        Tip(1250,"踩上加速板，飛過斷崖！");
        Bits(1262,1286,0);
        Add(Thing.Pad,LeapFrom,9).to=0;
        Gap(LeapFrom+2,LeapTo-LeapFrom-4,All);
        Tip(LeapFrom+6,"左邊有捷徑：走左道踩橘色加速板！中間是一般路線");
        Bits(1370,1396,-1); Wall(1404,1);
        Add(Thing.Pad,ForkZ,-1).to=1;
        Mover(1436,1,0); Bits(1420,1436,-1);
        Wall(1464,0,1); Crate(1492,All); Arc(1492,-1,19);
        Gap(1522,7,-1,0); Hoop(1525,1);
        Wall(1552,1); Crate(1552,0);
        Mover(1582,-1,1); Gap(1610,6,All); Arc(1613,0,19);
        Wall(1666,0); Weave(1650,14,0,1);
        Tip(1684,"前方是相位隧道");
        // ---- 3 相位隧道：青／橘閘門、連續換相、三道各一色
        Tip(1706,"左鍵或 Shift 切換青色與橘色相位");
        Tip(1730,"撞上同色閘門就能穿過，還會加速");
        Gate(1766,0);
        Tip(1778,"下一道是橘色！先切成橘色");
        Gate(1824,1);
        Tip(1834,"加速中可以直接撞飛紫霧封包！");
        Crate(1848,0,-1); Bits(1852,1868,1);
        Gate(1882,0); Crate(1900,All);
        Tip(1906,"連續閘門！照顏色順序一路換");
        for(int i=0;i<7;i++) { Gate(1940+i*24,"OOCCOCO"[i]=='O'?1:0); if(i<6) Bits(1946+i*24,1958+i*24,new[]{0,1,1,0,-1,0}[i],4); }
        Tip(2088,"三道各一色：走同色的那道，或是切換相位");
        Panes(2130,"COC"); Panes(2164,"OCO");
        Wall(2190,-1,1); Gap(2212,6,All); Hoop(2215,0,true);
        // ---- 4 雲端超頻：大迴圈、連續大彎、混合機關
        Tip(2242,"超頻！速度全開");
        Gate(2278,0); Crate(2302,All);
        Mover(2342,-1,1); Hoop(2366,0);
        Tip(2384,Calm?"衝過雲海！":"衝上大迴圈！光纖會吸住你");
        Gate(2424,1); Weave(2440,20,0,-1,0);
        Panes(2506,"OCO"); Crate(2540,-1,1); Bits(2530,2556,0);
        Panes(2584,"COO"); Weave(2596,18,-1,0,1);
        Wall(2654,0); Crate(2654,1); Bits(2660,2684,-1);
        Gate(2742,0); Mover(2776,1,-1); Bits(2782,2794,0);
        Mover(2810,-1,0); Wall(2810,1);
        Gap(2844,8,All); Arc(2848,0,24.5f);
        Gate(2882,1); Crate(2904,All);
        Panes(2938,"OOC"); Panes(2972,"COC"); Panes(3006,"CCO");
        Wall(3038,-1,0); Hoop(3052,1);
        Gap(3076,8,0,1); Bits(3070,3092,-1);
        Gate(3112,1); Crate(3132,0,1);
        // ---- 5 紫霧要塞：最後的防線
        Tip(3162,"前面就是防火牆核心的要塞！");
        Wall(3196,0); Crate(3196,1); Wall(3224,-1,1);
        Gate(3254,0); Gate(3286,1); Crate(3306,All);
        Gap(3336,8,All); Arc(3340,0,22);
        Hoop(3364,-1); Hoop(3364,1); Hoop(3384,0);
        Sort(list);

        // ---- 捷徑：在主線上方的快速道，比較短、比較快，機關也比較密
        Spot a=main.path.Eval(ForkZ+46), b=main.path.Eval(MergeZ-26);
        a.p+=Vector3.UnitY*15-a.right*10; b.p+=Vector3.UnitY*9+b.right*3;
        var express=new FiberTrack{path=FiberPath.Span(a,b)};
        express.end=MathF.Floor(express.path.End);
        list=express.marks=new List<Mark>(); route=1;
        Tip(1,"捷徑！這裡更快，也更擠");
        Bits(8,24,0); Mover(44,1,0); Bits(48,60,-1);
        Wall(80,-1,1); Hoop(84,0);
        Gap(112,8,All); Arc(116,0,ExpressSpeed);
        Add(Thing.Pad,express.end-3,9).to=0;
        Sort(list);
        route=0;
        return new[]{main,express};
    }

    static void Sort(List<Mark> l) { var order=new Dictionary<Mark,int>(); for(int i=0;i<l.Count;i++) order[l[i]]=i; l.Sort((a,b)=>a.z!=b.z?a.z.CompareTo(b.z):order[a].CompareTo(order[b])); }

    /// 一條光纖被斷軌切開後剩下的段落，每段約 8 公尺。
    public static List<(int lane,float z0,float z1)> Rails(List<Mark> marks,float from,float to)
    {
        var pieces=new List<(int,float,float)>();
        for(int lane=-1;lane<=1;lane++)
        {
            float z=from;
            foreach(var m in marks) if(m.kind==Thing.Gap && m.lane==lane && m.z>=from && m.z<to) { Cut(pieces,lane,z,m.z); z=m.z+m.len; }
            Cut(pieces,lane,z,to);
        }
        pieces.Sort((a,b)=>a.Item2.CompareTo(b.Item2));
        return pieces;
    }

    static void Cut(List<(int,float,float)> pieces,int lane,float a,float b)
    {
        if(b-a<.1f) return;
        int n=Math.Max(1,(int)MathF.Round((b-a)/8));
        for(int i=0;i<n;i++) pieces.Add((lane,a+(b-a)*i/n,a+(b-a)*(i+1)/n));
    }

    // ---------------------------------------------------------------- 核心的三個階段。z 是開始的位置，回傳核心停下來等玩家撞的位置
    internal static float Wave(List<Mark> into,int phase,bool again,int color,float z,float v)
    {
        list=into; route=0;
        int first=into.Count; float at=z;
        void On(float seconds) => at+=seconds*v;
        if(again)
        {
            // 顏色不對被彈開之後的短回合
            if(phase==1) { Slam(at,-1,1); } else Mover(at,1,-1);
            On(1.7f); Gate(at,color); On(2.8f);
        }
        else if(phase==0)
        {
            Mover(at,-1,0); On(1.7f); Mover(at,1,-1); Crate(at,0); On(1.7f);
            Wall(at,0,1); On(1.7f); Gate(at,color); On(1.3f); Crate(at,-1,0,1); On(1.7f);
            Mover(at,0,1); Wall(at,-1); Hoop(at+3,0); On(1.7f); Gate(at,1-color); On(1.6f);
            Wall(at,-1,0); On(1.6f); Gate(at,color); On(2.9f);
        }
        else if(phase==1)
        {
            Slam(at,0); On(1.5f); Slam(at,-1); On(1.4f); Slam(at,1); On(1.5f); Shock(at); On(1.6f);
            Slam(at,-1,0); Hoop(at+3,1); On(1.7f); Shock(at); On(1.6f); Slam(at,0,1); On(1.7f);
            Panes(at,color==0?"COC":"OCO"); On(1.5f); Shock(at); On(1.6f);
            Gate(at,1-color); On(1.1f); Gate(at,color); On(1.1f); Gate(at,1-color); On(3.4f);
        }
        else
        {
            Shock(at); On(1.6f); Mover(at,-1,1); Wall(at,0); On(1.6f); Slam(at,-1,1); Hoop(at+3,0); On(1.7f);
            Panes(at,"OCO"); On(1.4f); Panes(at,"COC"); On(1.5f); Shock(at); On(1.6f); Slam(at,0,1); On(1.7f);
            for(int i=0;i<6;i++) { Gate(at,(i+color)%2); On(.95f); }
            On(.6f); Crate(at,-1,0,1); On(3.6f);
        }
        for(int i=first;i<into.Count;i++) into[i].live=true;
        return at;
    }
    /// 練習：0 擋在玩家這一條，旁邊有光點帶路；1 三條都擋住，要跳；2 一道和現在不同色的閘門。回傳擋路的那一件。
    internal static Mark Practice(List<Mark> into,int step,float z,int lane,int color,float v)
    {
        list=into; route=0; int first=into.Count; var at=step==2?Add(Thing.Gate,z,0,1-color):Add(Thing.Crate,z,step==0?lane:0);
        if(step==0) { int to=lane==0?1:0; Bits(z-8,z+8,to); } else if(step==1) { Crate(z,-1,1); Arc(z,lane,v); }
        for(int i=first;i<into.Count;i++) into[i].live=true; into.Sort((a,b) => a.z.CompareTo(b.z)); return at;
    }
    static void Slam(float z,params int[] lanes) { foreach(var l in lanes) Add(Thing.Slam,z,l); }
    static void Shock(float z) { for(int l=-1;l<=1;l++) Add(Thing.Shock,z,l); }
}
}
