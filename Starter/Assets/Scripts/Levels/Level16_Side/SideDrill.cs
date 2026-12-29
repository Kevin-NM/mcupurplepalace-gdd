using MingChuan.CampusCore;
using UnityEngine.InputSystem;

namespace MingChuan.Level16_Side
{
/// 16 的練習：第一頁紙板街的前半段，練完就從後半段接著走。跳盆栽、從旁邊繞過招牌、壓扁過斷橋。
public sealed partial class SideGateGame : IDrill
{
    /// 剛練完：這一段算走過了，星星和紙鶴都收下，從第二面旗子接著走。
    bool taught;
    static void Walked(FoldTrip t)
    {
        float end=t.plan.flags[1].x; for(int i=0;i<t.got.Length;i++) if(!t.got[i] && t.plan.stars[i].x<end) { t.got[i]=true; t.stars++; } for(int i=0;i<t.found.Length;i++) if(!t.found[i] && t.plan.cranes[i].x<end) { t.found[i]=true; t.cranes++; }
    }
    /// 走到哪裡算做到（公尺）：盆栽、第一塊招牌、兩座斷橋。
    const float Pot=6.4f, Sign=12.7f, Bridge=21.2f;
    bool IDrill.DrillReady => mode==Mode.Play;
    DrillStep[] IDrill.Lessons() => new DrillStep[]
    {
        new(){ title="往前走跳過盆栽", say=Thumbs.Say("按住 W 往前走，碰到盆栽按空白鍵","左手往前推，碰到盆栽按「跳」"), hint=Thumbs.Say("空白鍵是最長的那一顆","右下角就是「跳」"), keys="W + Space", touch=new[]{Key.W,Key.Space}, touchWord="跳", met=() => body.X>Pot },
        new(){ title="招牌很薄，繞過去", say=Thumbs.Say("招牌擋住了？按 A 或 D 往旁邊走，繞過它","招牌擋住了？往旁邊推，從旁邊繞過它"), hint="它只有一張紙厚，旁邊就有路，別走到外面去", keys="A D + W", touch=new[]{Key.W}, met=() => body.X>Sign },
        new(){ title="壓扁以後橋會相連", say=Thumbs.Say("走到斷掉的橋，按 Tab 壓扁，再往前走","走到斷掉的橋，按「翻頁」壓扁，再往前走"), hint=Thumbs.Say("Tab 在鍵盤左邊，按一下世界就變成一張紙","按一下「翻頁」，世界就變成一張紙"), keys="Tab + W", touch=new[]{Key.Tab,Key.W}, touchWord="翻頁", met=() => body.X>Bridge },
    };
}
}
