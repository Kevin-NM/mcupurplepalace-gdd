using UnityEngine.InputSystem;
using MingChuan.CampusCore;

namespace MingChuan.Level04_Soccer
{
/// 04 的練習：熱身賽的前四題，沒有對手，踢歪了再踢。
public sealed partial class CupGame : IDrill
{
    int broken;      // 破了幾面星盾
    bool IDrill.DrillReady => mode==Mode2.Play;
    DrillStep[] IDrill.Lessons() => new DrillStep[]
    {
        new(){ title="瞄準星星再踢", say=Thumbs.Say("滑鼠移到紫色星星上，按住左鍵再放開","右下的「射門」按住一下，再放開"), hint="按住大約數一秒，再把手指放開", keys="Mouse~ + MouseL_", touch=new[]{Key.Space}, touchWord="射門", times=3, count=() => broken },
        new(){ title="往旁邊拉會轉彎", say=Thumbs.Say("按住左鍵別放，滑鼠往旁邊移，再放開","按住「射門」別放，往旁邊滑，再放開"), hint="白色虛線繞過三角錐，就可以放開了", keys="MouseL~", touch=new[]{Key.Space}, touchWord="射門", count=() => broken },
        new(){ title="按久一點踢火球", say=Thumbs.Say("按住不放，條子變橘色的時候放開","按住「射門」，條子變橘色的時候放開"), hint="橘色只有一小段，一到就放開", keys="MouseL_", touch=new[]{Key.Space}, touchWord="射門", count=() => broken },
    };
}
}
