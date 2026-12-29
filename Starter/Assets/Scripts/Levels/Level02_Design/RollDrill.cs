using UnityEngine.InputSystem;
using MingChuan.CampusCore;

namespace MingChuan.Level02_Design
{
/// 02 的練習：就在桌面上，不計時。推球、看四周、黏東西、衝刺。
public sealed partial class RollGame : IDrill
{
    float looked; int dashes;      // 轉了幾度、衝了幾次
    bool IDrill.DrillReady => mode==Mode.Play;
    DrillStep[] IDrill.Lessons() => new DrillStep[]
    {
        new(){ title="推紙球黏小東西", say=Thumbs.Say("按住 W 往前推，A、D 往左右轉","左手推左邊的圓盤，紙球就往那邊滾"), hint="比球小的東西，壓過去就會黏上來", keys="W A S D", touch=new[]{Key.W}, times=3, count=() => sim.count },
        new(){ title="轉頭看看旁邊", say=Thumbs.Say("把滑鼠往左或往右移，畫面會跟著轉","手指在畫面右半邊左右滑"), hint=Thumbs.Say("滑鼠不用按，只要移動就好","從右半邊中間開始，往旁邊滑"), keys="Mouse~", finger="drag", times=2, count=() => (int)(looked/60) },
        new(){ title="按一下往前衝", say=Thumbs.Say("往前推的時候，按一下最長的空白鍵","左手往前推，右手按「衝刺」"), hint=Thumbs.Say("先按住 W 別放，再敲空白鍵","左手先推著別放，再按「衝刺」"), keys="W + Space", touch=new[]{Key.W,Key.Space}, touchWord="衝刺", times=2, count=() => dashes },
    };
}
}
