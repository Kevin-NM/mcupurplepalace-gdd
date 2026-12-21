using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level12_Dorm
{
internal enum Spot { Window, Door, Closet, Bunk }
internal enum Stage { Idle, Approach, Peek, Creep, WindUp, Slam, Retreat, Pounce }

/// 一個方向的怪談：先只有聲音與場景預告（Approach），再露臉（Peek）、出來（Creep）、
/// 最後縮身準備撲上來（WindUp，最後的反應時間）。被手電筒照住時計時停住、發抖，照夠了就縮回去（Retreat）。
/// 門的回馬槍會在露臉途中砰地關上（Slam），安靜一下再直接衝開。校貓只是路過，不會撲人。
internal sealed class Haunt
{
    internal readonly Spot spot;
    internal readonly PaperGhost ghost;
    internal Stage stage;
    internal float t, dur, push, need, o, from, shiver, hint, litFor, scare;
    internal bool fake, faked, cat, lit, tutorial;
    internal int cue;
    internal V pounceFrom;

    internal Haunt(Spot s,PaperGhost g) { spot=s; ghost=g; }
    internal int Index => (int)spot;
    internal float U => dur>0?Mathf.Clamp01(t/dur):1;
    internal bool Busy => stage!=Stage.Idle;
    /// 看得到、照得到的階段。
    internal bool Visible => !cat && (stage==Stage.Peek || stage==Stage.Creep || stage==Stage.WindUp);
    /// 還沒解決、會威脅玩家的怪談（校貓不算）。
    internal bool Danger => !cat && Busy && stage!=Stage.Retreat;

    internal void Enter(Stage s,float seconds)
    {
        stage=s; t=0; dur=seconds; push=0; cue=0;
    }
}
}
