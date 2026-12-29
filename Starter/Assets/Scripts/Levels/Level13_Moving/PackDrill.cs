using MingChuan.CampusCore;
using UnityEngine.InputSystem;

namespace MingChuan.Level13_Moving
{
/// 13 的練習：一個小紙箱、兩件家當。拿放、轉向、塞滿。
public sealed partial class MovingDayGame : IDrill
{
    bool IDrill.DrillReady => mode==Mode.Pack;
    DrillStep[] IDrill.Lessons() => new DrillStep[]
    {
        new(){ title="把東西放進紙箱", say=Thumbs.Say("點一下泡麵箱，移到紙箱裡，再點一下","把泡麵箱拖到紙箱裡，再按「放下」"), hint="格子變成綠色，就是放得進去", keys="MouseL + MouseL", touch=new[]{Key.Enter}, touchWord="放下", met=() => placedCount>=1 },
        new(){ title="放不下就轉方向", say=Thumbs.Say("點瑜珈墊，按 A 放倒，按 Q、E 轉圈","點瑜珈墊，按左下角的鍵轉方向"), hint="它站著太高了，先把它放倒", keys="Q W E A", touch=new[]{Key.Q,Key.A}, touchWord="轉", times=2, count=() => rotations },
        new(){ title="塞進剩下的空位", say=Thumbs.Say("瑜珈墊對準空位，變綠色就點一下","瑜珈墊拖到空位，變綠色就按「放下」"), hint="紙箱裡還有一排是空的，沿著邊邊放", keys="MouseL", touch=new[]{Key.Enter}, touchWord="放下", met=() => placedCount>=2 },
    };
}
}
