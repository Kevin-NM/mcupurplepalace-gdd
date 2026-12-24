using System;

namespace MingChuan.CampusCore
{
/// 試玩版只開放一部分地方。只有打包時加了 PALACE_TRIAL 才有作用，正式版全部開放。
public static class Trial
{
#if PALACE_TRIAL
    /// 清單補滿十七關就自動變回完整版：正門照五區開、進度算十七區、有自由模式，也沒有結束卡。
    public static bool On => ready.Length<17;
#else
    public const bool On=false;
#endif
    /// 已經做好觸控、可以玩的地方。做完一關就加進來，第一個是新遊戲的第一站。
    /// 地圖標示、下一站、進度與結束卡都讀這一份。
    static readonly ZoneId[] ready=
    {
        ZoneId.Info,
        ZoneId.Design,
        ZoneId.Dining,
        ZoneId.Soccer,
        ZoneId.Gym,
        ZoneId.Library,
        ZoneId.Tourism,
        ZoneId.Technology,
        ZoneId.Network,
        ZoneId.Society,
        ZoneId.Teaching,
        ZoneId.Dorm,
        ZoneId.Housing,
        ZoneId.Garden,
        ZoneId.Stop,
        ZoneId.Side,
        ZoneId.Gate,
    };

    public static ZoneId First => ready[0];
    /// 開放的地方叫什麼，照清單的順序。
    public static string Names { get { var all=new System.Collections.Generic.List<string>(); foreach(var id in ready) all.Add(CampusZoneRegistry.Instance.Get(id).name); return all.Count<2?all[0]:string.Join("、",all.GetRange(0,all.Count-1))+"和 "+all[^1]; } }
    public static bool Open(ZoneId id) => !On || Array.IndexOf(ready,id)>=0;
    /// 這一版總共有幾區、幾枚章可以拿。進度都照這個寫，不提拿不到的數字。
    public static int Zones => On?ready.Length:17;
    public static int Stamps => Zones*3;
    /// 地圖與暫停畫面的進度那一行。
    public static string Progress(int clean) => clean<Zones?$"試玩版　淨化 {clean} / {Zones}":"試玩版　能玩的都淨化了";
    /// 點到還沒開放的門。next 是建議先去的地方，沒有就是 null。
    public static string Sorry(string place,string next) => place+"還沒開放"+(next==null?"，謝謝你想進去看看":"，先去"+(next[0]<128?" ":"")+next+"吧");
}
}
