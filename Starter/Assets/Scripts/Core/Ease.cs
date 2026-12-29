using System.Collections.Generic;
using UnityEngine;

namespace MingChuan.CampusCore
{
/// 難度。新手：先練習，不會失敗，對手慢、時間多。簡單：先練習，對手和時間同樣放寬，但會失敗。困難：直接開始，原本的難度，才有挑戰章。
/// 用的是自由模式那幾個數字，每一格都驗過打得完。開新遊戲時選一次，之後在關卡的暫停畫面切換。
public static class Ease
{
    public enum Level { Novice=1, Easy, Hard }
    public static readonly string[] Names={"","新手","簡單","困難"};
    /// 測試換成別的，才不會動到玩家的選擇。
    internal static string Slot="Ease";
    /// 沒選過的是 1.1.0 以前的玩家：開過「輕鬆玩」的當新手，其餘照原本的難度。
    public static Level Now
    {
        get { int v=PlayerPrefs.GetInt(Slot+"Level",0); return v is >=1 and <=3?(Level)v:PlayerPrefs.GetInt(Slot,0)==1?Level.Novice:Level.Hard; }
        set { PlayerPrefs.SetInt(Slot+"Level",(int)value); PlayerPrefs.Save(); }
    }
    /// 比原本容易，不給挑戰章。
    public static bool On => Now!=Level.Hard;
    /// 第一次進校園和每一關時，要不要自動先練習。
    internal static bool Teach => Now!=Level.Hard;
    /// 這一趟要不要套用。自由模式有自己的設定頁，不套；練習套。
    internal static bool Applies => On && (!Free.On || Drill.On);
    /// 這一趟會不會失敗。
    internal static bool Safe => Applies && Now==Level.Novice;
    public static string Name => Names[(int)Now]; public static string Word => "難度　"+Name;

    /// 每一關放鬆哪幾個數字，名稱同 Free 的參數。沒列到的關卡只有新手的「不會失敗」。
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
        falls+=weight; if(told || falls<2.6f || Now==Level.Novice || Free.On) return; told=true; EaseTip.Show();
    }
}
}
