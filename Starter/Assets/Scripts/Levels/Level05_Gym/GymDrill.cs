using MingChuan.CampusCore;
using UnityEngine.InputSystem;

namespace MingChuan.Level05_Gym
{
/// 05 的練習：更衣室的地板夠大，四種跳法都在這裡先做過。掉進紫霧只是回到旗子。
public sealed partial class GymGame : IDrill
{
    float leapFrom, leapTop; int tall, rolls, longs, highs;      // 這一跳從哪裡起、到多高；按久的、翻滾、翻滾中跳、墜擊後跳各幾次
    void Leapt() { if(leapTop-leapFrom>1.75f) tall++; leapFrom=leapTop=sim.y; }
    bool IDrill.DrillReady => mode==Mode.Play;
    DrillStep[] IDrill.Lessons() => new DrillStep[]
    {
        new(){ title="按久一點跳更高", say=Thumbs.Say("最長的空白鍵是跳，按住不放跳更高","右下的「跳」按住不放，會跳得更高"), hint="輕輕點只會跳一點點，要按住", keys="Space_", touch=new[]{Key.Space}, touchWord="跳", times=2, count=() => tall },
        new(){ title="跑步的時候往前滾", say=Thumbs.Say("按住 W 往前跑，再按一下左邊的 Shift","左手往前推，右手按一下「翻滾」"), hint="要先跑起來，再按翻滾", keys="W + Shift", touch=new[]{Key.W,Key.LeftShift}, touchWord="翻滾", times=2, count=() => rolls },
        new(){ title="邊滾邊跳飛很遠", say=Thumbs.Say("先按 Shift，還在滾的時候就按空白鍵","先按「翻滾」，還在滾就按「跳」"), hint="兩個鍵連著按，不用等牠滾完", keys="Shift + Space", touch=new[]{Key.LeftShift,Key.Space}, touchWord="滾→跳", times=2, count=() => longs },
        new(){ title="往下砸再跳更高", say=Thumbs.Say("跳起來按 Shift 往下砸，落地再按空白鍵","跳起來按「墜擊」，落地馬上按「跳」"), hint="順序是：跳、砸、跳。碰到地就按", keys="Space + Shift + Space", touch=new[]{Key.LeftShift,Key.Space}, touchWord="跳砸跳", count=() => highs },
    };
}
}
