using MingChuan.CampusCore;
using UnityEngine.InputSystem;

namespace MingChuan.Level09_Network
{
/// 09 的練習：在機房裡慢慢滑，一次只來一種東西，撞到了下一個會再來。
public sealed partial class FiberSurfGame : IDrill
{
    const float Cruise=10.5f;
    int practice=-1, dodged, hopped; Mark ahead;      // 正在練哪一種；閃過幾個、跳過幾排
    void Rehearse() { sim.cruise=Cruise; foreach(var t in sim.tracks) t.marks.Clear(); }
    void Practice()
    {
        if(practice<0 || sim.state!=Ride.Go) return;
        if(ahead!=null) { if(!ahead.done) return; if(!ahead.hit) { if(practice==0) dodged++; else if(practice==1) hopped++; } }
        ahead=FiberCourse.Practice(sim.tracks[0].marks,practice,sim.s+(ahead==null?30:25),sim.lane,sim.color,Cruise);
    }
    void Teach(int step) { practice=step; ahead=null; sim.tracks[0].marks.RemoveAll(m => !m.done && m.z>sim.s+4); }

    bool IDrill.DrillReady => sim.state==Ride.Go;
    DrillStep[] IDrill.Lessons() => new DrillStep[]
    {
        new(){ title="左右換路閃開", say=Thumbs.Say("按 A 往左、D 往右，換到沒東西擋的路","按左下的箭頭，換到沒東西擋的路"), hint="有亮亮小點的那條路，就是安全的", keys="A D", touch=new[]{Key.W}, times=3, count=() => dodged, begin=() => Teach(0) },
        new(){ title="整排擋住就跳", say=Thumbs.Say("快撞到的時候，按一下空白鍵","快撞到的時候，按一下「跳」"), hint="不用太早，看牠快碰到腳再跳", keys="Space", touch=new[]{Key.Space}, touchWord="跳", times=2, count=() => hopped, begin=() => Teach(1) },
        new(){ title="變成一樣的顏色", say=Thumbs.Say("按滑鼠左鍵換顏色，跟前面的牆一樣就能過","按「換色」，跟前面的牆一樣就能過"), hint="橘色的牆就變橘色，青色的牆就變青色", keys="MouseL", touch=new[]{Key.LeftShift}, touchWord="換色", times=2, count=() => sim.passes, begin=() => Teach(2) },
    };
}
}
