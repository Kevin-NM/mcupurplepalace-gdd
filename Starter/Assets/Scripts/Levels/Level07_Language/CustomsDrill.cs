using MingChuan.CampusCore;
using UnityEngine.InputSystem;

namespace MingChuan.Level07_Language
{
/// 07 的練習：第一位什麼都對，後面幾位照片或效期有問題。蓋錯只會請你再看一次。
public sealed partial class GlobeCustomsGame : IDrill
{
    bool IDrill.DrillReady => mode==Mode.Inspect;
    DrillStep[] IDrill.Lessons() => new DrillStep[]
    {
        new(){ title="在地球儀找富士山", say=Thumbs.Say("按住地球儀往旁邊拖，找到雪山，點它","手指按著地球儀轉，找到雪山，點它"), hint="日本在地球儀上，山頂是白色的", keys="MouseL~ + MouseL", finger="drag", met=() => sim.RouteRight || sim.served>0 },
        new(){ title="沒問題就蓋綠章", say="點綠色印章，再點護照右邊的空圓圈", hint="綠色印章在地球儀前面的桌上", keys="MouseL + MouseL", finger="tap", count=() => sim.served },
        new(){ title="有問題就蓋紅章", say="照片不像他，或日期過了？紅章蓋在那裡", hint="比比看臉和照片，日期要比日曆晚才行", keys="MouseL + MouseL", finger="tap", times=2, count=() => sim.served },
    };
}
}
