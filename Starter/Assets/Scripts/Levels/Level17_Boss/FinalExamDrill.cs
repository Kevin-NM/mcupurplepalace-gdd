using System.Collections;
using MingChuan.CampusCore;
using UnityEngine.InputSystem;

namespace MingChuan.Level17_FinalBoss
{
/// 17 的練習：巨獸一次只出一招，慢慢來，被打到也不扣愛心。
public sealed partial class FinalExamGame : IDrill
{
    int practice, dodged, cleared;      // 正在練哪一招；閃過幾次紅圈、跳過幾道紙浪
    IEnumerator Rehearse()
    {
        yield return .6f;
        while(true)
        {
            int now=practice, was=hurts; beast.idle=0;
            if(now<2) { yield return Attack(new[]{(now==0?Move.Toss:Move.Slam,1,.2f)}); if(hurts==was && now==practice) { if(now==0) dodged++; else cleared++; } yield return .5f; }
            else { yield return Rally(1,.80f); yield return .7f; }
        }
    }
    bool IDrill.DrillReady => mode==Mode.Fight && control;
    DrillStep[] IDrill.Lessons() => new DrillStep[]
    {
        new(){ title="看到紅圈就跑開", say=Thumbs.Say("紅圈裡會有東西砸下來，按 WASD 跑開","紅圈裡會有東西砸下來，左手推著跑開"), hint="別站著不動，往旁邊跑就對了", keys="W A S D", touch=new[]{Key.W}, times=2, count=() => dodged, begin=() => practice=0 },
        new(){ title="跳過衝來的紙浪", say=Thumbs.Say("紙浪快到腳邊的時候，按空白鍵跳","紙浪快到腳邊的時候，按「跳」"), hint="不用太早跳，等牠靠近一點", keys="Space", touch=new[]{Key.Space}, touchWord="跳", times=2, count=() => cleared, begin=() => practice=1 },
        new(){ title="把金球打回去", say=Thumbs.Say("金球的圈縮到跟白圈一樣大，按左鍵","金球的圈縮到跟白圈一樣大，按「揮筆」"), hint="看圈圈就好，兩個疊在一起的時候按", keys="Mouse~ + MouseL", touch=new[]{Key.J}, touchWord="揮筆", times=2, count=() => perfects+goods+passes, begin=() => practice=2 },
    };
}
}
