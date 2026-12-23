using System;
using System.Collections.Generic;

namespace MingChuan.Level13_Moving
{
/// 路上的一件事：減速丘往一邊顛一下，彎道一直往外推，紫霧跳上來壓在一邊。
internal enum Road { Bump, Curve, Fog }
internal struct Event { internal Road kind; internal float at, length; internal int side; }

/// 送貨的路：三段，每段開到一站。車上的貨會左右晃，按著反方向把它扶正；歪到底就掉一箱，只重開這一段。
/// 純 C#，固定每秒 120 步。lean 是貨歪多少，-1 到 1，負的往左。
internal sealed class RideSim
{
    internal const float Step=1/120f, Speed=5.2f;
    internal const int Legs=3;
    internal static readonly float[] Length={42,48,54};
    internal int leg, spills, mercy;                 // 第幾段、掉了幾次、這一段放寬幾次
    internal float along, lean, rate, steer, firm=.6f, worst;
    internal bool arrived, spilled;
    internal int fogSide; internal float fogHold;    // 紫霧壓在哪一邊、還要甩多久
    internal readonly List<(Road kind,int side)> cues=new();
    /// 自由模式的調整：顛簸大小、貨再歪也不掉。
    internal float sway=1; internal bool calm;
    readonly bool[] used=new bool[16];
    float clock;

    static Event E(Road k,float at,int side,float length=0) => new(){kind=k,at=at,side=side,length=length};
    /// 每段的路況。第一段是減速丘和一個彎，第二段多了紫霧，第三段混在一起。
    internal static readonly Event[][] Plan=
    {
        new[]{E(Road.Bump,10,1),E(Road.Curve,20,-1,9),E(Road.Bump,35,-1)},
        new[]{E(Road.Fog,8,1),E(Road.Curve,20,1,10),E(Road.Bump,36,1)},
        new[]{E(Road.Curve,8,-1,8),E(Road.Curve,19,1,8),E(Road.Fog,30,-1),E(Road.Bump,42,-1)},
    };
    internal Event[] Now => Plan[leg];
    internal float Left => Length[leg]-along;

    internal RideSim(int from=0) => Begin(from);
    internal void Begin(int n) { leg=n; mercy=0; Again(); }
    /// 從這一段的起點再來；連續掉就晃得小一點。
    internal void Again() { along=lean=rate=steer=clock=worst=0; arrived=spilled=false; fogSide=0; fogHold=0; Array.Clear(used,0,used.Length); cues.Clear(); }

    /// 彎道現在往哪邊推，進出都是漸漸的。
    internal float Bend
    {
        get
        {
            float b=0; foreach(var e in Now) if(e.kind==Road.Curve && along>e.at && along<e.at+e.length) { float u=(along-e.at)/e.length; b+=e.side*MathF.Min(1,MathF.Min(u,1-u)*5); }
            return b;
        }
    }

    internal void Tick()
    {
        cues.Clear(); if(arrived || spilled) return;
        clock+=Step; float soft=MathF.Pow(.87f,Math.Min(mercy,6))*(1.18f-.30f*firm)*sway;
        along+=Speed*Step*MathF.Min(1,MathF.Min(.25f+clock,.25f+Left*.35f));
        for(int i=0;i<Now.Length;i++)
        {
            var e=Now[i]; if(used[i] || along<e.at) continue; used[i]=true; cues.Add((e.kind,e.side));
            if(e.kind==Road.Bump) rate+=e.side*1.35f*soft;
            else if(e.kind==Road.Fog) { fogSide=e.side; fogHold=1.1f; }
        }
        float push=Bend*2.5f*soft+.22f*MathF.Sin(along*.9f+leg)*soft;
        if(fogSide!=0)
        {
            push+=fogSide*1.5f*soft;
            if(steer*fogSide<-.3f) { fogHold-=Step; if(fogHold<=0) { cues.Add((Road.Fog,0)); fogSide=0; } }
        }
        rate+=(push+1.0f*lean-2.1f*rate+4.4f*Math.Clamp(steer,-1,1))*Step; lean+=rate*Step; worst=MathF.Max(worst,MathF.Abs(lean));
        if(calm && MathF.Abs(lean)>.96f) { lean=MathF.Sign(lean)*.96f; rate=0; } if(MathF.Abs(lean)>=1) { lean=MathF.Sign(lean); spilled=true; spills++; mercy++; return; }
        if(Left<=.05f) arrived=true;
    }
}

/// 壓蓋子：紫霧把蓋子頂得一上一下，在蓋子落下來的時候壓住，扣上一個扣子。三個都扣好就關起來了。
internal sealed class LidPress
{
    internal const int Clasps=3; internal const float Low=.36f;
    internal int done, slips; internal float phase=0, hold, beat=1;
    static readonly float[] Rate={2.5f,3.1f,3.7f};
    internal bool Over => done>=Clasps;
    /// 蓋子抬多高，0 是蓋緊。
    internal float Lift => Over?0:hold>0?0:.5f+.5f*MathF.Cos(phase);
    internal bool Ready => !Over && hold<=0 && Lift<Low;
    internal void Tick(float dt) { if(Over) return; if(hold>0) { hold-=dt; if(hold<=0) phase=0; return; } phase+=dt*beat*Rate[Math.Min(done,2)]*MathF.Pow(.9f,Math.Min(slips,4)); }
    internal bool Press() { if(Over || hold>0) return false; if(Lift<Low) { done++; hold=.55f; return true; } slips++; return false; }
}
}
