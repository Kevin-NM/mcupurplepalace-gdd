using System;
using System.Collections.Generic;
using System.Reflection;
using MingChuan.CampusCore;
using UnityEngine;

/// 記在關卡靜態欄位裡的中途進度。自由模式開始前先收起來，結束時原樣放回，兩邊的進度不會混在一起。
/// fresh 是「沒有進度」時要一個新的物件而不是空的。
[AttributeUsage(AttributeTargets.Field)] internal sealed class KeptAttribute : Attribute { internal readonly bool fresh; internal KeptAttribute(bool fresh=false) { this.fresh=fresh; } }

/// 自由模式：十七關全部淨化後，進門前可以調整每一關的參數。
/// 參數停在預設值時，Times 回傳 1、Num 回傳關卡自己傳進來的數字，所以全部預設就是一般遊玩。
/// 成績不寫進紀念冊，設定存在 PlayerPrefs，不碰存檔。
public static class Free
{
    /// 一個可以調的參數。values 由小到大，只能停在這幾格，所以不會有超出安全範圍的值。
    public sealed class Knob
    {
        public readonly string key,name,note; public readonly float[] values; public readonly int normal; readonly Func<float,string> show;
        internal Knob(string key,string name,string note,float[] values,float normal,Func<float,string> show) { this.key=key; this.name=name; this.note=note; this.values=values; this.show=show; this.normal=Array.IndexOf(values,normal); if(this.normal<0) throw new ArgumentException(key+" 的預設值不在範圍裡"); }
        public string Say(int i) => show(values[i]);
    }
    /// 一關的調整頁。safe 說明「不會失敗」在這一關是什麼意思，limit 說明「時間限制」管什麼；空的表示這一關沒有。
    public sealed class Sheet { public string safe,limit; public Knob[] own; }

    public const string Speed="speed", Safety="safe", Limit="time";
    static string Mult(float v) => "×"+v.ToString("0.##");
    static Knob Rate(string key,string name,string note,params float[] values) => new(key,name,note,values,1,Mult);
    static Knob Count(string key,string name,string note,float normal,string unit,params float[] values) => new(key,name,note,values,normal,v=>v.ToString("0.##")+unit);
    /// 從名單裡挑一個，值就是第幾個。
    static Knob Pick(string key,string name,string note,int normal,params string[] names) { var v=new float[names.Length]; for(int i=0;i<v.Length;i++) v[i]=i; return new(key,name,note,v,normal,x=>names[(int)x]); }

    static readonly Knob pace=Rate(Speed,"遊戲速度","整關一起變快或變慢",.5f,.6f,.7f,.8f,.9f,1,1.1f,1.25f,1.5f,1.75f,2);
    static readonly Knob tempo=Rate(Speed,"歌曲速度","伴奏和車子一起變快或變慢",.7f,.8f,.9f,1,1.1f,1.2f,1.3f);

    static Sheet Of(string safe,string limit,params Knob[] own) => new(){safe=safe,limit=limit,own=own};
    static readonly Sheet[] sheets={
        /* 01 */ Of(null,null,
            Pick("from","從哪一頁","直接翻到那一頁",0,"第 1 頁","第 2 頁","第 3 頁","第 4 頁","第 5 頁","第 6 頁"),
            Pick("guide","按 H 提示","第一次按就直接指路",0,"慢慢提示","直接指路")),
        /* 02 */ Of("時間停住，慢慢滾","每一段的時間",
            Rate("grow","長大速度","黏到東西時球長多快",.9f,1,1.25f,1.5f,2,2.5f),
            Rate("dash","衝刺間隔","兩次衝刺要等多久",.1f,.25f,.5f,.75f,1,1.5f)),
        /* 03 */ Of("失誤不扣愛心",null,
            Pick("from","從哪一段","直接從這一段開店",0,"第一盤","下課十分鐘","人變多了","餓鬼學長","中午尖峰"),
            Count("hearts","愛心","每一段可以失誤幾次",3," 顆",1,2,3),
            Rate("walk","客人腳步","客人往前走多快",.6f,.7f,.8f,.9f,1,1.1f,1.2f),
            Rate("back","空碗速度","空碗滑回來多快",.6f,.7f,.8f,.9f,1,1.1f,1.2f)),
        /* 04 */ Of("失誤不扣愛心","臨門一腳的倒數",
            Pick("from","從哪一場","直接從這一場開踢",0,"熱身賽","角球戰","企鵝人牆","快攻","暴風雨","換你守門","章魚王"),
            Rate("foe","對手速度","企鵝、門將和章魚王",.6f,.7f,.8f,.9f,1,1.1f,1.2f),
            Rate("wind","風力","暴風雨那一場的側風",0,.5f,1,1.5f,2),
            new Knob("hearts","愛心增減","每一場多幾顆或少幾顆",new float[]{-3,-2,-1,0,1,2},0,v=>v==0?"原本的":v.ToString("+0;-0")+" 顆")),
        /* 05 */ Of("被撞到不扣體力",null,
            Pick("from","從哪一區","直接從這面旗子出發",0,"第 1 面旗","第 2 面旗","第 3 面旗","第 4 面旗","第 5 面旗","第 6 面旗","第 7 面旗"),
            Rate("pace","器材速度","會動的平台與抽屜",.4f,.6f,.8f,1,1.15f,1.3f),
            Rate("wave","紫霧大浪","最後追上來的速度",.4f,.6f,.8f,1,1.1f),
            Rate("foe","對手速度","螃蟹、壺鈴和拳套",.5f,.75f,1,1.2f)),
        /* 06 */ Of("怎麼吵都不會被趕出去",null,
            Rate("ear","耳朵靈敏","聲音傳多遠會被聽見",.3f,.5f,.75f,1,1.15f,1.3f),
            Rate("walk","你的腳步","走路和踮腳的速度",1,1.15f,1.3f,1.5f),
            Rate("chase","追趕速度","最後書蟲追你的速度",.4f,.6f,.8f,1,1.1f)),
        /* 07 */ Of("蓋錯不扣愛心","旅客的耐心",
            Pick("from","從哪一班","直接從這一班開始",0,"第 1 班","第 2 班","第 3 班","第 4 班","第 5 班"),
            Count("hearts","愛心","每一班可以錯幾次",3," 顆",1,2,3),
            Rate("rush","突發事件","行李與偽裝王的速度",.5f,.7f,.85f,1,1.15f,1.3f)),
        /* 08 */ Of("磁力線不會斷，撞到也不會飛",null,
            Pick("from","從哪一段","直接從這一段開始",0,"實驗室","磁力教室","撞撞","吊吊","線圈井","轉轉","跑道","翻翻","巨核一","巨核二","巨核三"),
            Rate("pull","磁力","拉東西的力氣",.85f,1,1.25f,1.5f,2),
            Rate("line","磁力線","能撐多久才會斷",.6f,.8f,1,1.5f,2,3),
            Rate("walk","你的腳步","走路的速度",1,1.15f,1.3f)),
        /* 09 */ Of("撞到不扣護盾",null,
            Pick("from","從哪一區","直接從這一區出發",0,"機房","資料城","光纖峽谷","相位隧道","雲端超頻","紫霧要塞","防火牆核心"),
            Count("shields","護盾","可以撞幾次",4," 格",1,2,3,4),
            Rate("guard","無敵時間","撞到之後閃爍多久",.5f,.75f,1,1.5f,2,3)),
        /* 10 */ Of("說錯不扣信賴度",null,
            Count("trust","信賴度","一段審問可以錯幾次",5," 格",1,2,3,4,5),
            Rate("words","台詞速度","字一個一個出來的速度",.5f,.75f,1,1.5f,2,4)),
        /* 11 */ Of("答錯不退回去，換一題再考",null,
            Pick("from","從哪一節","直接從這一節開始",0,"第 1 節","第 2 節","第 3 節","走廊","點名","停電","樓梯間","第 6 節","教授","眼睛","交卷箱"),
            Pick("level","怪事難度","考場裡的怪事多明顯",1,"都很明顯","原本的","都很隱密"),
            Rate("walk","你的腳步","走路的速度",.8f,1,1.25f,1.5f,2)),
        /* 12 */ Of("被嚇到不扣膽量",null,
            Pick("from","從哪一段","直接從這一段守起",0,"熄燈之前","00:00","02:00","04:00"),
            Rate("foe","怪談動作","紙鬼靠近的速度",.5f,.7f,.85f,1,1.15f,1.3f),
            Rate("many","怪談數量","一段會來幾次",.5f,.75f,1,1.5f,2),
            Rate("drain","耗電速度","手電筒用電多快",0,.5f,.75f,1,1.25f,1.5f)),
        /* 13 */ Of("貨再歪也不會掉",null,
            Pick("from","從哪一件事","直接從這一件事開始",0,"第 1 箱","第 2 箱","第 3 箱","第 4 箱","開車送貨","新家開箱","壓箱蓋"),
            Rate("sway","路上顛簸","車上的貨晃得多厲害",.3f,.5f,.75f,1,1.15f,1.3f),
            Rate("lid","蓋子速度","紫霧頂蓋子的速度",.5f,.75f,1,1.25f,1.5f)),
        /* 14 */ Of("被抱住也不會退回去",null,
            Rate("turn","換季間隔","兩次換季要等多久",.25f,.5f,.75f,1,1.5f),
            Rate("fog","紫霧速度","後山追你的速度",.4f,.6f,.8f,1,1.15f),
            Rate("lamp","燈籠範圍","季節燈籠照多大",1,1.25f,1.5f,1.8f)),
        /* 15 */ Of("合拍度再低也能上車",null,
            Rate("window","判定寬度","早晚差多少還算準",.7f,.85f,1,1.25f,1.5f),
            new Knob("pass","上車門檻","合拍度要到多少",new[]{.4f,.5f,.65f,.8f,.9f},.65f,v=>Mathf.RoundToInt(v*100)+"%"),
            Rate("stray","亂按扣分","沒提示時按下去扣多少",0,.5f,1,1.5f,2)),
        /* 16 */ Of("燈籠看不見你，紙捲追不上你",null,
            Pick("from","從哪一頁","直接翻到那一頁",0,"第 1 頁","第 2 頁","第 3 頁","第 4 頁","第 5 頁"),
            Rate("eye","燈籠耐心","被照到多久才算看見",.6f,.8f,1,1.5f,2.5f,4),
            Rate("roll","紙捲速度","紙捲追過來的速度",.6f,.7f,.8f,.9f,1,1.05f)),
        /* 17 */ Of("被打到不扣愛心",null,
            Pick("from","從哪一階段","直接從這一階段開打",0,"打回去","找出牠","全校齊射","最後一擊"),
            Count("lives","愛心","每一階段可以被打幾次",4," 顆",1,2,3,4),
            Rate("window","揮筆時機","打回金球的寬容度",.7f,.85f,1,1.3f,1.6f,2),
            Rate("power","揮筆力道","每一下扣多少血",.5f,.75f,1,1.5f,2,3)),
    };
    public static Sheet About(ZoneId id) => sheets[(int)id-1];

    /// 這一關的全部參數，共用的排前面。沒有的項目不列。
    public static List<Knob> Knobs(ZoneId id)
    {
        var s=About(id); var l=new List<Knob>{id==ZoneId.Stop?tempo:pace};
        if(s.safe!=null) l.Add(new Knob(Safety,"不會失敗",s.safe,new float[]{0,1},0,v=>v>0?"開":"關"));
        if(s.limit!=null) l.Add(Rate(Limit,"時間限制",s.limit,.6f,.8f,1,1.25f,1.5f,2,3));
        l.AddRange(s.own); return l;
    }

    // ---------------------------------------------------------------- 設定：一關一筆 PlayerPrefs，存「名稱=第幾格」
    /// 測試換成別的，才不會動到玩家的設定。
    internal static string Slot="Free.";
    static string Key(ZoneId id) => Slot+(int)id;
    public static Dictionary<string,int> Load(ZoneId id)
    {
        var got=new Dictionary<string,int>(); var saved=new Dictionary<string,int>();
        foreach(var part in PlayerPrefs.GetString(Key(id),"").Split(';')) { int at=part.IndexOf('='); if(at>0 && int.TryParse(part.Substring(at+1),out int n)) saved[part.Substring(0,at)]=n; }
        foreach(var k in Knobs(id)) got[k.key]=saved.TryGetValue(k.key,out int i) && i>=0 && i<k.values.Length?i:k.normal; return got;
    }
    public static void Store(ZoneId id,Dictionary<string,int> set)
    {
        var parts=new List<string>(); foreach(var k in Knobs(id)) if(set.TryGetValue(k.key,out int i) && i!=k.normal) parts.Add(k.key+"="+i);
        if(parts.Count==0) PlayerPrefs.DeleteKey(Key(id)); else PlayerPrefs.SetString(Key(id),string.Join(";",parts)); PlayerPrefs.Save();
    }

    // ---------------------------------------------------------------- 正在玩的這一趟
    /// 現在是不是在自由模式裡。
    public static bool On { get; private set; }
    static readonly Dictionary<string,float> now=new();     // 只放和預設不一樣的
    static readonly List<(FieldInfo field,object value)> shelf=new();

    /// 倍率。沒調過就是 1。
    public static float Times(string key) => On && now.TryGetValue(key,out float v)?v:Ease.Applies?Ease.Times(Here,key):1;
    /// 正在進的是哪一關，「輕鬆玩」照關卡放鬆不同的數字。
    internal static ZoneId Here;
    /// 數量。沒調過就用關卡自己的。
    public static float Num(string key,float normal) => On && now.TryGetValue(key,out float v)?v:normal;
    public static int Num(string key,int normal) => On && now.TryGetValue(key,out float v)?Mathf.RoundToInt(v):normal;
    public static bool Safe => Num(Safety,0)>0 || Ease.Applies;
    public static bool Changed => now.Count>0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { On=false; now.Clear(); shelf.Clear(); }

    /// 進關前：收好一般遊玩的中途進度，換上這一組參數。level 是關卡的類別。
    internal static void Start(ZoneId id,Dictionary<string,int> set,Type level)
    {
        Stop(); On=true; foreach(var k in Knobs(id)) if(set.TryGetValue(k.key,out int i) && i!=k.normal) now[k.key]=k.values[Mathf.Clamp(i,0,k.values.Length-1)];
        const BindingFlags all=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
        foreach(var f in level.GetFields(all)) if(f.GetCustomAttribute<KeptAttribute>() is { } kept)
        {
            shelf.Add((f,f.GetValue(null))); f.SetValue(null,kept.fresh || f.FieldType.IsValueType?Activator.CreateInstance(f.FieldType,true):null);
        }
        if(id!=ZoneId.Stop) Time.timeScale=Times(Speed);     // 15 是音樂在帶時間，由關卡自己調伴奏
    }
    /// 離開關卡：全部還原。沒有在自由模式裡時什麼都不做。
    internal static void Stop()
    {
        if(!On) return; On=false; now.Clear(); foreach(var (f,v) in shelf) f.SetValue(null,v); shelf.Clear(); Time.timeScale=1;
    }
}
