using UnityEngine;
using UnityEngine.InputSystem;
using MingChuan.CampusCore;

namespace MingChuan.Level01_Info
{
/// 01 的練習：另外一頁小稿紙。推字、退回、湊出一句話、走進門。
public sealed partial class GrammarGame : IDrill
{
    int pushes, entered;      // 推了幾次字、走進門幾次
    /// 走進門了。還在前面幾步就先做到，表示已經會了，直接上場。
    void Entered()
    {
        entered++; mode=Mode.Clear; sound.Play("solved"); room.friendHop=2; hud.hud.Say("");
        foreach(var a in actors) if(!a.piece.Word && (a.power&(Power.Me|Power.Win))!=0) { a.cheering=true; a.Flash(1); PaintedStage.Burst(room.sparks,a.transform.position+Vector3.up*.6f,16); }
        Drill.Pass(3);
    }
    bool IDrill.DrillReady => mode==Mode.Play;
    DrillStep[] IDrill.Lessons() => new DrillStep[]
    {
        new(){ title="推推看字塊", say=Thumbs.Say("W 上、S 下、A 左、D 右，走去撞字塊","按左下的箭頭走路，走去撞字塊"), hint=Thumbs.Say("小熊右邊就有一塊，按 D 撞上去","小熊右邊就有一塊，按右箭頭撞上去"), keys="W A S D", touch=new[]{Key.W}, times=2, count=() => pushes },
        new(){ title="推錯了就退一步", say=Thumbs.Say("按一下 Z，就回到上一步","按右下的「退一步」，就回到上一步"), hint="不用怕弄錯，隨時都能退回來", keys="Z", touch=new[]{Key.Z}, touchWord="退一步", times=2, count=() => undos },
        new(){ title="湊成一句話", say="把「贏」推到「門 是」的右邊", hint="先往右推三格，再走到它上面往下推", keys="W A S D", touch=new[]{Key.W}, met=() => rules.sentences.Exists(s => s.noun==(int)Kind.WordDoor && s.power==Power.Win) },
        new(){ title="走進發亮的門", say="句子是「門 是 贏」，碰到門就過關", hint="一直走到發亮的門那一格", keys="W A S D", touch=new[]{Key.W}, count=() => entered },
    };
}
}
