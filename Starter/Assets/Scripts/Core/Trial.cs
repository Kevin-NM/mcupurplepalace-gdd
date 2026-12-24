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
    public static bool Open(ZoneId id) => !On || id==ZoneId.Info;
    public static string Sorry(string place) => place+"還沒開放，試玩版先玩 S 資訊大樓";
    /// 這一版總共有幾區、幾枚章可以拿。進度都照這個寫，不提拿不到的數字。
    public static int Zones => On?1:17;
    public static int Stamps => Zones*3;
    /// 地圖與暫停畫面的進度那一行。
    public static string Progress(int clean) => clean>0?"試玩版　S 資訊大樓已淨化":"試玩版　先去 S 資訊大樓";
}
}
