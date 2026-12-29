using System.Collections;
using MingChuan.CampusCore;
using UnityEngine.InputSystem;

namespace MingChuan.Level11_Teaching
{
/// 11 的練習：同一間考場，先看一次正常的，再看一次怪的。答錯只是眨一下眼重來。
public sealed partial class ExamLoopGame : IDrill
{
    /// 全班紙箱：一眼就看得出來，也不嚇人。
    const int Odd=11;
    float looked; int handed, fled;      // 看了幾度、交卷與翹課各答對幾次
    void Rehearse(int odd) { run.step=Step.Easy; run.q=new Question{step=Step.Easy,odd=odd}; }

    IEnumerator Mark(int answer)
    {
        mode=Mode.Blink; bool good=run.q.Good(answer), odd=run.q.odd>=0; hud.Say(""); hud.Aim(false); sound.Play(answer==0?"submit":"door");
        yield return Shut(.18f); if(good) { sound.Play("right",.8f); if(odd) fled++; else handed++; } else sound.Play("snicker",.7f);
        if(good && !odd) Rehearse(Odd);      // 下一間換成怪的，正好接到下一步
        Setup(); yield return Part(.30f);
    }
    bool IDrill.DrillReady => mode==Mode.Play;
    DrillStep[] IDrill.Lessons() => new DrillStep[]
    {
        new(){ title="記住教室的樣子", say=Thumbs.Say("滑鼠左右移動，把教室看一圈記起來","手指在右半邊滑，把教室看一圈"), hint="黑板、窗戶、同學、後門都看一看", keys="Mouse~", finger="drag", times=2, count=() => (int)(looked/110) },
        new(){ title="跟平常一樣就交卷", say=Thumbs.Say("按住 W 走到最前面，對著箱子按 E","左手往前推走到最前面，按「交卷」"), hint="一直走到老師旁邊的桌子", keys="W + E", touch=new[]{Key.W,Key.E}, touchWord="交卷", count=() => handed },
        new(){ title="有怪東西就走後門", say=Thumbs.Say("同學全變紙箱了！轉身走到後門按 E","同學全變紙箱了！轉身到後門按「翹課」"), hint="門在你背後，轉頭就看得到", keys="Mouse~ + E", touch=new[]{Key.W,Key.E}, touchWord="翹課", count=() => fled },
    };
}
}
