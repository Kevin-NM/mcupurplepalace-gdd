using UnityEngine.InputSystem;
using MingChuan.CampusCore;

namespace MingChuan.Level03_Dining
{
/// 03 的練習：兩條吧台、只賣飯糰，客人一次來一位，沒接到也不會怎樣。
public sealed partial class DineGame : IDrill
{
    int steps, ask, asked;      // 換了幾次吧台；現在練哪一種客人、已經叫了幾位
    void Rehearse() { sim.Begin(1,7); sim.Practice(); sim.dishes=1; }
    /// 場上空了才叫下一位。第一步在自己這條，之後都在另一條，逼著換過去。
    void Invite() { if(ask==0 || !sim.Empty) return; int lane=ask==1?sim.lane:1-sim.lane; sim.Call(lane,Dish.Rice,3+asked++*2); }

    bool IDrill.DrillReady => mode==Mode.Play;
    DrillStep[] IDrill.Lessons() => new DrillStep[]
    {
        new(){ title="把飯糰滑過去", say=Thumbs.Say("客人走進來了，按鍵盤的 J 滑一份飯糰","客人走進來了，按右下的飯糰"), hint="看到客人就可以按，不用等他走近", keys="J", touch=new[]{Key.J}, touchWord="飯糰", times=2, count=() => sim.served, begin=() => ask=1 },
        new(){ title="換到客人那一排", say=Thumbs.Say("按 W 往上、S 往下，站好再按 J","按左邊的箭頭上下移，站好再按飯糰"), hint="先看客人在哪一排，廚師要站在同一排", keys="W S + J", touch=new[]{Key.W,Key.J}, touchWord="飯糰", times=2, count=() => sim.served, begin=() => ask=2 },
        new(){ title="接住滑回來的空碗", say="吃完的碗會滑回來，站在那排就會接住", hint="出完餐先別走，等碗滑到你手上", keys="W S", touch=new[]{Key.W}, times=2, count=() => sim.caught, begin=() => ask=2 },
    };
}
}
