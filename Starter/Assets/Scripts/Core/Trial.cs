namespace MingChuan.CampusCore
{
/// 試玩版只開放一部分地方。只有打包時加了 PALACE_TRIAL 才有作用，正式的電腦版全部開放。
public static class Trial
{
#if PALACE_TRIAL
    public const bool On=true;
#else
    public const bool On=false;
#endif
    public static bool Open(ZoneId id) => !On || id is ZoneId.Info or ZoneId.Teaching or ZoneId.Design or ZoneId.Dining or ZoneId.Network or ZoneId.Dorm or ZoneId.Library or ZoneId.Tourism or ZoneId.Society or ZoneId.Side or ZoneId.Gym or ZoneId.Stop;
    public static string Sorry(string place) => place+"還沒放進試玩版，先去 S 資訊大樓玩吧";
}
}
