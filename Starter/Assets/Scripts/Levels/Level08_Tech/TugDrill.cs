using MingChuan.CampusCore;
using UnityEngine.InputSystem;

namespace MingChuan.Level08_Tech
{
/// 08 的練習：就是第一台阿推，磁力線不會斷，慢慢拔。做完就算修好了，正式開始時從下一段接著玩。
public sealed partial class MagnetTugGame : IDrill
{
    int hooks, pops, eats, fixes;      // 鉤住、拔出、丟進吞吞、裝回去各幾次
    bool IDrill.DrillReady => intro<=0 && sim.scene<0;
    DrillStep[] IDrill.Lessons() => new DrillStep[]
    {
        new(){ title="繞到背後吸住電池", say=Thumbs.Say("走到機器人背後，對著紫電池按住左鍵","走到機器人背後，對著紫電池按「磁束」"), hint=Thumbs.Say("用 W A S D 走路，滑鼠轉頭看","左手走路，右半邊滑動轉頭看"), keys="W A S D + MouseL_", touch=new[]{Key.W,Key.J}, touchWord="磁束", count=() => hooks },
        new(){ title="往後退把它拔出來", say=Thumbs.Say("左鍵別放，按 S 後退；牠喘氣就按空白鍵","左手往後拉；牠喘氣就按「猛拽」"), hint="跟著箭頭走，牠往哪邊跑就往反方向拉", keys="S + Space", touch=new[]{Key.W,Key.Space}, touchWord="猛拽", count=() => pops },
        new(){ title="丟給張大嘴的機器", say=Thumbs.Say("轉頭對著牠的大嘴，按一下滑鼠左鍵","轉頭對著牠的大嘴，按「丟出」"), hint="會吃電池的機器就在旁邊，嘴巴張很大", keys="Mouse~ + MouseL", touch=new[]{Key.J}, touchWord="丟出", count=() => eats },
        new(){ title="把好電池裝回去", say=Thumbs.Say("按住左鍵吸起好電池，再對著機器人按一下","按「磁束」吸起好電池，再對著機器人按「丟出」"), hint="機器會吐出一顆好電池，放在旁邊的座子上", keys="MouseL_ + MouseL", touch=new[]{Key.J}, touchWord="磁束", count=() => fixes },
    };
}
}
