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
    internal static readonly float[] Length={62,72,80};
    internal int leg, spills, mercy;                 // 第幾段、掉了幾次、這一段放寬幾次
    internal float along, lean, rate, steer, firm=.6f, worst;
    internal bool arrived, spilled;
    internal int fogSide; internal float fogHold;    // 紫霧壓在哪一邊、還要甩多久
    internal readonly List<(Road kind,int side)> cues=new();
    readonly bool[] used=new bool[16];
    float clock;

    static Event E(Road k,float at,int side,float length=0) => new(){kind=k,at=at,side=side,length=length};
    /// 每段的路況。第一段只有減速丘和一個彎，第二段多了紫霧，第三段混在一起。
    internal static readonly Event[][] Plan=
    {
        new[]{E(Road.Bump,12,1),E(Road.Curve,22,-1,9),E(Road.Bump,38,-1),E(Road.Curve,46,1,9)},
        new[]{E(Road.Fog,10,1),E(Road.Curve,24,1,10),E(Road.Bump,38,1),E(Road.Fog,45,-1),E(Road.Curve,56,-1,9)},
        new[]{E(Road.Curve,9,-1,8),E(Road.Curve,20,1,8),E(Road.Fog,32,-1),E(Road.Bump,42,-1),E(Road.Bump,47,1),E(Road.Curve,54,1,10),E(Road.Fog,67,1)},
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
        clock+=Step; float soft=MathF.Pow(.80f,Math.Min(mercy,5))*(1.18f-.30f*firm);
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
        if(MathF.Abs(lean)>=1) { lean=MathF.Sign(lean); spilled=true; spills++; mercy++; return; }
        if(Left<=.05f) arrived=true;
    }
}

/// 躲貓貓：宿貓叼走膠帶，在五個紙箱之間跳，停下來之後猜牠在哪一箱。猜錯就再看牠跳一次，不會失敗。
internal sealed class CatHunt
{
    internal const int Boxes=5, Rounds=3;
    internal int round, at=2, from=2, hops, misses, lastWrong=-1;
    internal bool guessing, over;
    internal float clock;                            // 這一跳跳到哪裡了，0 到 1
    static readonly int[] Many={3,4,5}; static readonly float[] Quick={.78f,.64f,.54f};
    readonly System.Random dice;
    internal CatHunt(int seed) { dice=new System.Random(seed); Next(Many[0]); }
    internal float Beat => Quick[Math.Min(round,Rounds-1)]+Math.Min(misses,3)*.08f;
    void Next(int n) { hops=n; guessing=false; Hop(); }
    void Hop() { from=at; int to; do to=dice.Next(Boxes); while(to==at || Math.Abs(to-at)>2); at=to; clock=0; }

    /// 回傳 true 代表剛好落進一個箱子。
    internal bool Tick(float dt)
    {
        if(over || guessing) return false;
        clock+=dt/Beat; if(clock<1) return false;
        clock=1; hops--; if(hops<=0) guessing=true; else Hop();
        return true;
    }
    internal bool Guess(int box)
    {
        if(!guessing || over) return false;
        if(box!=at) { misses++; lastWrong=box; Next(1); return false; }
        round++; if(round>=Rounds) over=true; else Next(Many[round]);
        return true;
    }
}

/// 壓蓋子：紫霧把蓋子頂得一上一下，在蓋子落下來的時候壓住，扣上一個扣子。三個都扣好就關起來了。
internal sealed class LidPress
{
    internal const int Clasps=3; internal const float Low=.36f;
    internal int done, slips; internal float phase=0, hold;
    static readonly float[] Rate={2.5f,3.1f,3.7f};
    internal bool Over => done>=Clasps;
    /// 蓋子抬多高，0 是蓋緊。
    internal float Lift => Over?0:hold>0?0:.5f+.5f*MathF.Cos(phase);
    internal bool Ready => !Over && hold<=0 && Lift<Low;
    internal void Tick(float dt) { if(Over) return; if(hold>0) { hold-=dt; if(hold<=0) phase=0; return; } phase+=dt*Rate[Math.Min(done,2)]*MathF.Pow(.9f,Math.Min(slips,4)); }
    internal bool Press() { if(Over || hold>0) return false; if(Lift<Low) { done++; hold=.55f; return true; } slips++; return false; }
}
}
