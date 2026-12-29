using MingChuan.CampusCore;
using UnityEngine.InputSystem;

namespace MingChuan.Level14_Garden
{
/// 14 的練習：就在櫻花樹旁的池塘邊。換季、走冰、問阿鷺。
public sealed partial class SeasonGardenGame : IDrill
{
    int turns, iceSteps, helps;      // 換了幾次季、在冰上走了幾步、問了幾次
    bool IDrill.DrillReady => mode==Mode.Play;
    DrillStep[] IDrill.Lessons() => new DrillStep[]
    {
        new(){ title="換個季節看看", say=Thumbs.Say("按數字鍵：1 春、2 夏、3 秋、4 冬","點右下的轉盤，換一個季節"), hint=Thumbs.Say("數字鍵在鍵盤最上面那一排","轉盤有四格，點哪一格都可以"), keys="1 2 3 4", touch=new[]{Key.Digit1,Key.Digit2,Key.Digit3,Key.Digit4}, touchWord="換季", times=3, count=() => turns },
        new(){ title="冬天能走在池塘上", say=Thumbs.Say("按 4 變冬天，水結冰了，走上去看看","轉到冬天，水結冰了，走上去看看"), hint=Thumbs.Say("用 W A S D 走到白白的冰上面","左手推著，走到白白的冰上面"), keys="4 + W", touch=new[]{Key.Digit4,Key.W}, touchWord="冬", times=2, count=() => iceSteps/3 },
        new(){ title="不知道去哪就問牠", say=Thumbs.Say("按 H，白鷺「阿鷺」會告訴你怎麼走","按右上的「阿鷺」，牠會告訴你"), hint="以後卡住了，都可以這樣問", keys="H", touch=new[]{Key.H}, touchWord="阿鷺", count=() => helps },
    };
}
}
