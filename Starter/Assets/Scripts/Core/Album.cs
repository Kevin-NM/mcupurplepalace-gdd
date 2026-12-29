using System;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;

/// 關卡離開時報告自己的成績。只報數字，記不記、好不好由紀念冊決定。
public interface IKeepsake
{
    /// 這一趟收集到幾個、全部幾個。
    (int got, int total) Gathered { get; }
    /// 挑戰的條件目前成立。只有過關時才算數。
    bool Feat { get; }
    /// 現在離開，下次會從中間接著玩，而且失誤不會帶過去。這樣拼出來的一趟不算挑戰。
    bool Patchy => false;
}

/// 校園紀念冊：十七關，每關過關、收集、挑戰三枚章。成績只會變好，跟著存檔走。
public static class Album
{
    [Serializable] public struct Entry
    {
        public bool cleared, challenge;
        public int best, total;
        public int part;            // 分次完成的挑戰做到哪裡，一個位元一段（10 的三章）
        public bool Full => total>0 && best>=total;
    }

    /// 一關的說明。total 是還沒玩過時先顯示的數字，玩過就用關卡自己報的。
    public readonly struct Page
    {
        public readonly string gather, how, unit, feat, dare; public readonly int total;
        public Page(string gather,int total,string unit,string how,string feat,string dare) { this.gather=gather; this.total=total; this.unit=unit; this.how=how; this.feat=feat; this.dare=dare; }
        /// 這一關的收集與挑戰還沒決定。
        public bool Open => total>0;
    }

    public const int Zones=17, Most=Zones*3;
    static readonly Page[] pages={
        new("自己想通",6,"頁","不看提示\n就改對的頁數","最短的路","有三頁\n用最少步數改對"),
        new("東西圖鑑",80,"種","一趟滾完\n黏到幾種東西","準時交件","一口氣滾完\n時間都沒用完過"),
        new("手感正熱",60,"次","最長連續\n幾次沒失手","金飯匙","一口氣做完\n一次都沒失手"),
        new("金盃分數",6200,"分","七場比賽\n加起來的分數","一路連勝","一口氣踢完\n一場都沒重踢"),
        new("綠星",3,"顆","場館高處\n藏著的綠星","硬派小熊","用困難版過關\n過關後再進去選"),
        new("藏書票",8,"張","貼在書架與\n牆角的藏書票","安靜的客人","從頭到尾\n沒吵醒任何人"),
        new("集郵冊",12,"張","認出旅客\n處理好突發事件","鐵打的海關","五班做完\n一班都沒重來"),
        new("平安過關",9,"段","十一段裡\n沒被撞的段落","磁力高手","磁力線\n一次都沒扯斷"),
        new("光點",170,"顆","一趟\n收到的光點","穩穩滑行","全程被撞\n不超過三次"),
        new("追問到底",33,"句","追問過的證詞","信賴滿分","三章的信賴度\n都沒扣過"),
        new("怪事圖鑑",54,"格","考場裡的圖鑑\n每一輪都不同","火眼金睛","一次都沒看錯\n就交卷"),
        new("滿滿膽量",9,"顆","三段守完\n剩下的膽量總數","省電達人","手電筒整晚\n都沒用到沒電"),
        new("老照片",3,"張","每個地方\n藏著一張老照片","使命必達","送貨一路上\n一次都沒掉貨"),
        new("押花冊",8,"朵","每朵花只在\n自己的季節出現","跑得比霧快","一次都沒\n被紫霧抱住"),
        new("合拍度",95,"%","末班車那首歌\n合不合拍","手很穩","上車的那一趟\n完全沒有亂按"),
        new("紙鶴",6,"隻","藏在五頁\n摺紙裡的紙鶴","摘星星","五頁的星星\n全部撿齊"),
        new("全校到齊",16,"區","先淨化其他區\n同伴會來幫忙","一次交卷","四個階段\n都沒有重來"),
    };
    public static Page About(ZoneId id) => pages[(int)id-1];

    static Entry[] all=new Entry[Zones];
    /// 上次離開時只玩到一半、失誤沒有帶走的關卡。關掉遊戲就忘記，關卡那邊也一樣。
    static readonly bool[] patched=new bool[Zones];
    /// 剛拿到、還沒通知的章：哪一關、哪幾種（1 過關、2 收集、4 挑戰）。同一關的併成一筆。
    public static readonly List<(ZoneId zone,int kinds)> fresh=new();
    /// 剛完成、還沒慶祝的整套：0 過關、1 收集、2 全部集滿。
    public static readonly Queue<int> feasts=new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Array.Clear(patched,0,Zones); Load(null,0); }

    public static Entry Of(ZoneId id) => all[(int)id-1];
    /// 顯示用的總數。
    public static int Total(ZoneId id) { var e=Of(id); return e.total>0?e.total:About(id).total; }
    /// 這一關有哪幾枚章，1 過關、2 收集、4 挑戰。
    public static int Marks(ZoneId id) { var e=Of(id); return (e.cleared?1:0)|(e.Full?2:0)|(e.challenge?4:0); }
    public static int Count(int kind) { int n=0; for(int i=1;i<=Zones;i++) if((Marks((ZoneId)i)&kind)!=0) n++; return n; }
    public static int Stamps => Count(1)+Count(2)+Count(4);

    /// 淨化的那一刻蓋過關章。
    public static bool Clear(ZoneId id) => Change(id,e=>{ e.cleared=true; return e; });

    /// 離開一關時的成績。total 是關卡目前的總數；challenge 只在過關時傳 true。回傳有沒有變好。
    public static bool Report(ZoneId id,int got,int total,bool challenge) => Change(id,e=>
    {
        if(total>0) { e.best=Mathf.Clamp(Mathf.Max(e.best,got),0,total); e.total=total; }
        e.challenge|=challenge; return e;
    });

    /// 關卡結束時由校園呼叫：把關卡報的數字記下來。
    internal static bool Collect(ZoneId id,IKeepsake level,bool won)
    {
        int i=(int)id-1; var (got,total)=level.Gathered;
        bool better=Report(id,got,total,won && level.Feat && !patched[i] && !Ease.On);
        patched[i]=!won && (patched[i] || level.Patchy); return better;
    }

    /// 分次完成的挑戰記一段。全部做到、而且這一關早就過關了，挑戰章馬上給；還沒過關就等過關那一刻。
    public static bool Part(ZoneId id,int bit,int every) => Change(id,e=>{ e.part|=bit; e.challenge|=e.cleared && (e.part&every)==every; return e; });

    static bool Change(ZoneId id,Func<Entry,Entry> change)
    {
        if(Free.On) return false;     // 自由模式的成績不算
        int i=(int)id-1, had=Marks(id), stamps=Stamps; var was=all[i]; var set=(Count(1)==Zones,Count(2)==Zones);
        var e=all[i]=change(was);
        int got=Marks(id)&~had; if(got!=0) { int k=fresh.FindIndex(f=>f.zone==id); if(k<0) fresh.Add((id,got)); else fresh[k]=(id,fresh[k].kinds|got); }
        if(!set.Item1 && Count(1)==Zones) feasts.Enqueue(0);
        if(!set.Item2 && Count(2)==Zones) feasts.Enqueue(1);
        if(stamps<Most && Stamps==Most) feasts.Enqueue(2);
        return e.best>was.best || e.part!=was.part || got!=0;
    }

    // ---------------------------------------------------------------- 存檔
    /// 封面用：還沒讀進來的那一筆存檔是不是整本集滿了。
    public static bool Filled(Entry[] saved,int mask)
    {
        if(saved==null || saved.Length<Zones) return false;
        for(int i=0;i<Zones;i++) if((mask&(1<<(i+1)))==0 || !saved[i].Full || !saved[i].challenge) return false;
        return true;
    }
    public static Entry[] Save() => (Entry[])all.Clone();

    /// 讀檔。過關章一律跟著淨化紀錄；舊存檔沒有紀念冊時，其他欄位從零開始。
    public static void Load(Entry[] saved,int mask)
    {
        all=new Entry[Zones]; fresh.Clear(); feasts.Clear();
        for(int i=0;i<Zones;i++)
        {
            if(saved!=null && i<saved.Length) all[i]=saved[i];
            var e=all[i]; e.total=Mathf.Max(0,e.total); e.best=Mathf.Clamp(e.best,0,e.total); e.cleared=(mask&(1<<(i+1)))!=0; all[i]=e;
        }
    }
}
