using System.Collections.Generic;
using UnityEngine;

namespace MingChuan.Level09_Network
{
internal enum Thing { Crate, Wall, Gap, Gate, Hoop, Bit, Tip }

/// 賽道上的一件東西。z 是沿賽道的距離，lane 是 -1 左、0 中、1 右。
internal sealed class Mark
{
    internal Thing kind;
    internal float z, len, h;
    internal int lane, color;
    internal string text;
    internal bool done, hit;
    internal float age;
    internal Unit u;
    internal Vector3[] spin;
    internal float X => lane*FiberCourse.Lane;
}

/// 整條光纖賽道：四段環境、各段速度、檢查點與每一件障礙。
internal static class FiberCourse
{
    internal const float Lane=2.5f, DoorZ=300, TunnelIn=860, TunnelOut=1400, CoreZ=2000, End=CoreZ+40;
    /// 檢查點：機房起點、峽谷、隧道、超頻區、核心前。
    internal static readonly float[] Starts={0,DoorZ,TunnelIn,TunnelOut,1840};
    internal static readonly float[] Speeds={12.5f,17,21,24.5f,24.5f};
    internal static readonly string[] Names={"CC 機房","光纖峽谷","相位隧道","超頻衝刺","紫霧核心"};
    internal static int Section(float z) { int s=0; for(int i=1;i<Starts.Length;i++) if(z>=Starts[i]) s=i; return s; }
    internal static float Speed(float z) => Speeds[Section(z)];

    static List<Mark> list;
    static void Add(Thing k,float z,int lane=0,int color=0,float len=0,float h=0,string text=null) => list.Add(new Mark{kind=k,z=z,lane=lane,color=color,len=len,h=h,text=text});
    static void Crate(float z,params int[] lanes) { foreach(var l in lanes) Add(Thing.Crate,z,l); }
    static void Wall(float z,params int[] lanes) { foreach(var l in lanes) Add(Thing.Wall,z,l); }
    static void Gap(float z,float len,params int[] lanes) { foreach(var l in lanes) Add(Thing.Gap,z,l,0,len); }
    static void Gate(float z,int color) => Add(Thing.Gate,z,0,color);
    static void Hoop(float z,int lane,bool high=false) => Add(Thing.Hoop,z,lane,0,0,high?2.3f:1.15f);
    static void Tip(float z,string text) => Add(Thing.Tip,z,0,0,0,0,text);
    static void Bits(float z0,float z1,int lane,float step=3) { for(float z=z0;z<=z1+.01f;z+=step) Add(Thing.Bit,z,lane,0,0,.85f); }
    /// 一排光點畫成跳躍的拋物線，跳過去就會全部吃到。
    static void Arc(float z,int lane,float speed)
    {
        for(int i=-3;i<=3;i++)
        {
            float t=.37f+i*.1f, y=8.2f*t-11*t*t;
            Add(Thing.Bit,z+i*.1f*speed,lane,0,0,.85f+Mathf.Max(0,y));
        }
    }
    static readonly int[] All={-1,0,1};

    internal static List<Mark> Build()
    {
        list=new List<Mark>();
        // ---- 0 CC 機房：教切道、跳躍與高牆
        Tip(4,"A / D 切換左、中、右三條光纖");
        Bits(28,58,0);
        Tip(52,"前面有紫霧封包，換到旁邊的光纖");
        Crate(82,0);
        Bits(90,108,-1);
        Crate(118,-1,1);
        Tip(126,"空白鍵跳躍，跳過紫色封包牆");
        Crate(156,All); Arc(156,0,12.5f);
        Tip(168,"防火牆跳不過，只能換道");
        Wall(194,0,-1);
        Tip(204,"穿過金環可以補回一格護盾");
        Hoop(216,1);
        Crate(240,1); Wall(240,0);
        Bits(246,276,-1,3.4f);
        Tip(262,"出口打開了，準備提速！");
        // ---- 1 光纖峽谷：斷軌、高牆與金環
        Tip(310,"前方斷軌！按空白鍵跳過去");
        Gap(344,6,All); Arc(347,0,17);
        Wall(384,-1,1); Crate(408,0);
        Gap(432,6,0); Crate(434,-1,1);
        Tip(452,"連穿三個金環！");
        Hoop(472,-1); Hoop(492,0); Hoop(512,1);
        Gap(546,7,-1,0); Bits(540,560,1);
        Wall(578,1); Crate(578,0);
        Crate(604,-1,0);
        Gap(632,6,All); Hoop(635,0,true);
        Wall(666,0); Wall(684,1); Wall(702,-1);
        Crate(726,All); Arc(726,1,17);
        Gap(756,6,-1,1); Crate(760,0);
        Wall(792,0,-1); Hoop(802,1);
        Gap(824,7,All); Arc(827,0,17);
        Tip(842,"前方是相位隧道");
        // ---- 2 相位隧道：青／橘閘門
        Tip(866,"左鍵或 Shift 切換青色與橘色相位");
        Tip(890,"撞上同色閘門就能穿過，還會加速");
        Gate(928,0);
        Tip(944,"下一道是橘色！先切成橘色");
        Gate(988,1);
        Tip(998,"加速中可以直接撞飛紫霧封包！");
        Crate(1014,0,-1); Bits(1020,1040,1);
        Gate(1050,0);
        Crate(1068,All);
        Wall(1094,1,0);
        Gate(1124,1);
        Gap(1152,6,All); Arc(1155,-1,21);
        Gate(1188,0); Wall(1208,-1); Crate(1208,0);
        Gate(1242,1); Gate(1276,0);
        Hoop(1302,0);
        Wall(1324,0); Gap(1322,6,1);
        Gate(1358,1);
        Tip(1384,"超頻衝刺！速度全開");
        // ---- 3 超頻衝刺
        Gate(1452,0); Crate(1476,-1,0);
        Gap(1502,7,0,1); Bits(1496,1514,-1);
        Gate(1532,1);
        Wall(1562,-1,1); Crate(1582,0);
        Gate(1612,0); Gate(1642,1);
        Gap(1672,7,All); Hoop(1675,0,true);
        Wall(1706,0); Crate(1706,1);
        Gate(1736,0);
        Bits(1748,1768,-1); Hoop(1772,-1);
        Wall(1794,1,0);
        Tip(1826,"最後三道閘門，接著撞穿紫霧核心！");
        // ---- 4 核心前
        Gate(1880,1); Gate(1910,0); Gate(1940,1);
        list.Sort((a,b)=>a.z.CompareTo(b.z));
        return list;
    }

    /// 各道光纖被斷軌切開後剩下的段落，最長 8 m。
    internal static List<(int lane,float z0,float z1)> Rails(List<Mark> marks)
    {
        var pieces=new List<(int,float,float)>();
        for(int lane=-1;lane<=1;lane++)
        {
            var gaps=new List<(float,float)>();
            foreach(var m in marks) if(m.kind==Thing.Gap && m.lane==lane) gaps.Add((m.z,m.z+m.len));
            float z=-24;
            foreach(var (g0,g1) in gaps) { Cut(pieces,lane,z,g0); z=g1; }
            Cut(pieces,lane,z,End);
        }
        pieces.Sort((a,b)=>a.Item2.CompareTo(b.Item2));
        return pieces;
    }

    static void Cut(List<(int,float,float)> pieces,int lane,float a,float b)
    {
        int n=Mathf.Max(1,Mathf.RoundToInt((b-a)/8));
        for(int i=0;i<n;i++) pieces.Add((lane,a+(b-a)*i/n,a+(b-a)*(i+1)/n));
    }

    internal static bool OverGap(List<Mark> marks,int lane,float z)
    {
        foreach(var m in marks) if(m.kind==Thing.Gap && m.lane==lane && z>m.z+.15f && z<m.z+m.len-.15f) return true;
        return false;
    }
}
}
