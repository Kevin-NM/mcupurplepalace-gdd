using System.Collections;
using MingChuan.CampusCore;
using UnityEngine.InputSystem;

namespace MingChuan.Level10_Society
{
/// 10 的練習：審判長的珍奶案，劇本在 CourtDrill.txt。看證物、追問、出示，各做一次。
public sealed partial class PaperCourtGame : IDrill
{
    int proved;
    IEnumerator Rehearse() { yield return Play(script.scenes["drill"]); mode=Mode.Busy; }
    bool IDrill.DrillReady => mode==Mode.Inspect;
    DrillStep[] IDrill.Lessons() => new DrillStep[]
    {
        new(){ title="拿起來翻到底面", say=Thumbs.Say("點那杯珍奶，按住左鍵轉它，點發亮處","點那杯珍奶，手指轉它，點發亮處"), hint="往上或往下拖，把杯子底部翻過來", keys="MouseL + MouseL~", finger="drag", met=() => file.turned.Contains("Tea") },
        new(){ title="覺得怪就問清楚", say=Thumbs.Say("點一下聽他講完，看到「追問」就按 Q","點一下聽他講完，再點藍色的「追問」"), hint=Thumbs.Say("一直點畫面，直到出現「追問」，再按 Q","一直點畫面，直到出現「追問」，再點它"), keys="Q", finger="tap", count=() => presses },
        new(){ title="用證物戳破他", say="停在說錯的那句，點「出示」，選珍奶", hint="杯底寫 10:15，他卻說九點就在桌上了", keys="A D + E", finger="tap", count=() => proved },
    };
}
}
