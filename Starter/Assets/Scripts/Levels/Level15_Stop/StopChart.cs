using System;
using System.Collections.Generic;
using UnityEngine;

namespace MingChuan.Level15_Stop
{
/// 譜面與配樂出自同一份資料：tools/stop_music/chart.py 產生 StopChart.json，compose.py 用它寫伴奏。
[Serializable] internal sealed class Tone { public string clip; public float b, n; }

/// 一班車。b 都是「進站後第幾拍」；hold 表示這班不能招手，waves[0] 就是要忍住的那一拍。
[Serializable] internal sealed class BusPlan
{
    public float at, length; public int kind; public bool hold;
    public List<Tone> horns, waves, chimes, taps;
}
[Serializable] internal sealed class Lesson { public string title; public int need; public List<BusPlan> buses; }

[Serializable] internal sealed class StopChart
{
    public float bpm, beats; public List<BusPlan> song; public List<Lesson> lessons;
    internal double Beat => 60.0/bpm;
    internal static StopChart Read() => JsonUtility.FromJson<StopChart>(Resources.Load<TextAsset>("StopChart").text);
}

internal static class Kind
{
    internal const int Bus=0, Mini=1, Twin=2, Ghost=3, Mask=4, Gold=5, Count=6;
    internal static readonly string[] Names={"普通車","小巴","雙節車","幽靈車","戴面具的幽靈車","黃金末班車"};
}

internal enum Press { Wave, Tap }
internal enum Grade { Waiting, Perfect, Near, Off, Miss, Skipped }

internal sealed class Note
{
    internal Press what; internal double beat; internal float tone, error; internal int index; internal Grade grade; internal double pressed; internal BusRun run;
    internal bool Done => grade!=Grade.Waiting;
    internal bool Hit => grade is Grade.Perfect or Grade.Near or Grade.Off;
}

/// 正在跑的一班車：什麼時候進站，每一下按得如何。畫面、聲音與計分都看這裡。
internal sealed class BusRun
{
    internal BusPlan plan; internal double at; internal readonly List<Note> waves=new(), taps=new();
    internal bool demo, cued, caught, zoomed, told; internal double caughtAt, zoomAt;
    internal bool Hold => plan.hold;
    internal bool Gold => plan.kind==Kind.Gold;
    /// 招手的最後一拍，下一拍車就停好；末班車第二次招手是上車，不算在內。
    internal float WaveBeat { get; private set; }
    internal double End => at+plan.length;

    internal BusRun(BusPlan p,double start) { plan=p; at=start; Reset(); }
    internal void Reset()
    {
        waves.Clear(); taps.Clear(); cued=caught=zoomed=told=false;
        if(!plan.hold) for(int i=0;i<plan.waves.Count;i++) waves.Add(new Note{what=Press.Wave,beat=at+plan.waves[i].b,tone=plan.waves[i].n,index=i,run=this});
        for(int i=0;i<plan.taps.Count;i++) taps.Add(new Note{what=Press.Tap,beat=at+plan.taps[i].b,tone=plan.taps[i].n,index=i,run=this});
        WaveBeat=plan.kind==Kind.Gold?plan.waves[0].b:plan.waves[plan.waves.Count-1].b;
    }
    internal IEnumerable<Note> Notes { get { foreach(var n in waves) yield return n; foreach(var n in taps) yield return n; } }
    /// 決定停不停車的那一下招手。
    internal Note Stopper { get { foreach(var n in waves) if(n.beat-at>=WaveBeat-.01f) return n; return null; } }
}

/// 判定與計分。只吃「按下的拍子」，不看畫格也不看畫面。
internal sealed class StopJudge
{
    internal const double PerfectS=.055, NearS=.110, EdgeS=.190;
    internal const float Pass=.65f, StrayCost=.25f, HoldWorth=4;   // 忍住一次抵四下，否則從頭招到尾也能過
    /// 自由模式的調整：判定寬度、亂按扣多少。
    internal double wide=1; internal float fine=1;
    readonly double spb;
    internal int strays, caught, resisted;
    internal StopJudge(double secondsPerBeat) { spb=secondsPerBeat; }

    internal struct Result { internal Note note; internal BusRun caught; internal bool stray; }

    /// 找同一種動作裡最近、還沒按過的一拍；都不在範圍內就是空揮。
    internal Result Hit(Press what,double beat,List<BusRun> runs)
    {
        Note best=null; double near=EdgeS*wide/spb;
        foreach(var r in runs)
        {
            foreach(var n in what==Press.Wave?r.waves:r.taps)
            {
                double d=Math.Abs(beat-n.beat);
                if(d<=near && (!n.Done || n.grade==Grade.Skipped)) { near=d; best=n; }
            }
        }
        if(best!=null)
        {
            if(best.grade==Grade.Skipped) return new Result();   // 車已經跑了，這一下不罰
            double s=near*spb; best.error=(float)((beat-best.beat)*spb); best.pressed=beat;
            best.grade=s<=PerfectS*wide?Grade.Perfect:s<=NearS*wide?Grade.Near:Grade.Off;
            return new Result{note=best};
        }
        if(what==Press.Wave) foreach(var r in runs) if(r.Hold && !r.caught && beat>r.at+1.5 && beat<r.at+3.9) { r.caught=true; r.caughtAt=beat; caught++; return new Result{caught=r}; }
        strays++; return new Result{stray=true};
    }

    /// 過了時間還沒按的算漏掉。招手漏掉，這班車就開走，後面的刷卡不再要求。
    internal void Expire(double beat,List<BusRun> runs,Action<Note> missed,Action<BusRun> held)
    {
        double late=EdgeS*wide/spb;
        foreach(var r in runs)
        {
            if(r.Hold && !r.told && beat>r.at+3.9) { r.told=true; if(!r.caught) { resisted++; held(r); } }
            foreach(var n in r.Notes)
            {
                if(n.Done || beat<=n.beat+late) continue;
                n.grade=Grade.Miss;
                if(n.what==Press.Wave && !r.Gold && !r.zoomed) { r.zoomed=true; r.zoomAt=beat; foreach(var o in r.Notes) if(!o.Done) o.grade=Grade.Skipped; }
                missed(n);
            }
        }
    }

    static float Worth(Grade g) => g switch{ Grade.Perfect=>1, Grade.Near=>.75f, Grade.Off=>.3f, _=>0 };

    /// kind<0 是整首。沒做到的刷卡只算半題，招手漏一次不會賠光。
    internal float Score(List<BusRun> runs,int kind=-1)
    {
        float got=0, all=0;
        foreach(var r in runs)
        {
            if(kind>=0 && r.plan.kind!=kind) continue;
            if(r.Hold) { all+=HoldWorth; if(r.told && !r.caught) got+=HoldWorth; }
            foreach(var n in r.Notes) { all+=n.grade==Grade.Skipped?.5f:1; got+=Worth(n.grade); }
        }
        if(kind<0) got-=strays*StrayCost*fine;
        return all==0?1:Mathf.Clamp01(got/all);
    }
    internal int Weakest(List<BusRun> runs) { int w=0; float low=2; for(int k=0;k<Kind.Count;k++) { float s=Score(runs,k); if(s<low-.001f) { low=s; w=k; } } return w; }
    internal static (int hit,int all) Tally(List<BusRun> runs,Press what) { int h=0,a=0; foreach(var r in runs) foreach(var n in what==Press.Wave?r.waves:r.taps) { a++; if(n.grade is Grade.Perfect or Grade.Near) h++; } return (h,a); }
    /// 按到的那些平均早或晚多少秒；太偏代表需要校正。
    internal static float Lean(List<BusRun> runs) { float s=0; int c=0; foreach(var r in runs) foreach(var n in r.Notes) if(n.Hit) { s+=n.error; c++; } return c<8?0:s/c; }
}
}
