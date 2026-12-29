using MingChuan.CampusCore;
using UnityEngine.InputSystem;

namespace MingChuan.Level12_Dorm
{
/// 12 的練習：電量不會少，紙鬼一次來一隻，慢慢探頭，不會撲過來。
public sealed partial class NightWatchGame : IDrill
{
    float swept, rest; int practice; bool byDoor=true;      // 開著燈轉了幾度；練到哪一步；下一隻從門還是陽台來
    void Rehearse(float dt)
    {
        battery=1; dead=false; tut=practice==2?3:0; if(practice==0) return; foreach(var h in haunts) if(h.Busy) { rest=1.2f; return; }
        rest-=dt; if(rest>0) return; Launch(haunts[(int)(byDoor?Spot.Door:Spot.Window)],night[1],true); byDoor=!byDoor; rest=1.2f;
    }
    bool IDrill.DrillReady => mode==Mode.Tutorial;
    DrillStep[] IDrill.Lessons() => new DrillStep[]
    {
        new(){ title="打開手電筒照一圈", say=Thumbs.Say("按住滑鼠左鍵燈會亮，再移動滑鼠","左手按住「手電筒」，右手滑動轉頭"), hint=Thumbs.Say("左鍵要一直按著，燈才會亮","左手要一直按著，燈才會亮"), keys="MouseL~", touch=new[]{Key.Space}, touchWord="手電筒", finger="drag", times=2, count=() => (int)(swept/70), begin=() => practice=0 },
        new(){ title="照住紙鬼別放開", say="哪邊有聲音就轉過去，照到牠縮回去", hint="左邊是門，正前方是陽台", keys="Mouse~ + MouseL_", touch=new[]{Key.Space}, touchWord="手電筒", times=2, count=() => repelled, begin=() => practice=1 },
        new(){ title="用強光把牠嚇跑", say=Thumbs.Say("對著紙鬼，按一下滑鼠右鍵","對著紙鬼，按一下「強光」"), hint="等牠探出頭來，再對著牠按", keys="MouseR", touch=new[]{Key.F}, touchWord="強光", count=() => flashKO, begin=() => practice=2 },
    };
}
}
