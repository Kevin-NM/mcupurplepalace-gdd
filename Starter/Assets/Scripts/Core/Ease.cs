using System.Collections.Generic;
using UnityEngine;

namespace MingChuan.CampusCore
{
/// 「輕鬆玩」：給很少玩遊戲的人。不會失敗，對手慢一點、時間多一點，照樣過關、照樣存進度，只是不給挑戰章。
/// 用的是自由模式那幾個數字，每一格都驗過打得完。開新遊戲時問一次，之後在關卡的暫停畫面切換。
public static class Ease
{
    /// 測試換成別的，才不會動到玩家的選擇。
    internal static string Slot="Ease";
    public static bool On { get => PlayerPrefs.GetInt(Slot,0)==1; set { PlayerPrefs.SetInt(Slot,value?1:0); PlayerPrefs.Save(); } }
    /// 這一趟要不要套用。自由模式有自己的設定頁，不套；練習套。
    internal static bool Applies => On && (!Free.On || Drill.On);
    public static string Word => "輕鬆玩　"+(On?"開":"關");

    /// 每一關放鬆哪幾個數字，名稱同 Free 的參數。沒列到的關卡只有「不會失敗」。
    static readonly Dictionary<ZoneId,(string key,float value)[]> gentle=new()
    {
        [ZoneId.Dining]=new[]{("walk",.8f),("back",.8f)},
        [ZoneId.Soccer]=new[]{("foe",.8f),("wind",.5f),(Free.Limit,1.5f)},
        [ZoneId.Gym]=new[]{("pace",.8f),("wave",.6f),("foe",.75f)},
        [ZoneId.Library]=new[]{("ear",.75f),("walk",1.15f),("chase",.8f)},
        [ZoneId.Tourism]=new[]{(Free.Limit,2f),("rush",.7f)},
        [ZoneId.Technology]=new[]{("pull",1.25f),("line",2f)},
        [ZoneId.Network]=new[]{("guard",1.5f)},
        [ZoneId.Dorm]=new[]{("foe",.85f),("many",.75f),("drain",.75f)},
        [ZoneId.Housing]=new[]{("sway",.75f),("lid",.75f)},
        [ZoneId.Garden]=new[]{("turn",.75f),("fog",.8f),("lamp",1.25f)},
        [ZoneId.Stop]=new[]{("window",1.25f),("stray",.5f)},
        [ZoneId.Side]=new[]{("eye",1.5f),("roll",.8f)},
        [ZoneId.Gate]=new[]{("window",1.3f),("power",1.5f)},
    };
    internal static float Times(ZoneId zone,string key) { if(gentle.TryGetValue(zone,out var all)) foreach(var (k,v) in all) if(k==key) return v; return 1; }

    // ---------------------------------------------------------------- 一直失敗時提醒有這個選項
    static float falls; static bool told;
    /// 進關時歸零。
    internal static void Fresh() { falls=0; told=false; }
    /// 關卡失敗一次。掉下去這種小失誤算一部分。
    internal static void Failed(float weight=1)
    {
        falls+=weight; if(told || falls<2.6f || On || Free.On) return; told=true; EaseTip.Show();
    }
}
}
