using System;
using System.Collections.Generic;

namespace MingChuan.Level07_Language
{
/// 蓋一次章的結果。畫面照這個演出。
internal enum Answer { Ignored, NeedCountry, Approved, WrongCountry, Fooled, Caught, Hint, WrongSpot, Unfair }

/// 整關的規則：輪到誰、對不對、愛心、耐心、收集。不碰畫面，自動測試與遊戲用同一份。
internal sealed class CustomsSim
{
    internal const int Hearts=3, Stamps=12, Suitcases=8;
    internal const int WindStamp=8, CaseStamp=9, GroupStamp=10, KingStamp=11;

    /// 自由模式的調整：每班幾顆心、耐心長短、突發事件快慢、蓋錯不扣心。
    internal int full=Hearts; internal float leisure=1, rush=1; internal bool calm;
    readonly Random dice;
    readonly int month;
    internal int shift, at=-1, lives=Hearts, streak, served, total;
    internal List<Slot> slots=new();
    internal World world;
    internal Guest guest;
    internal bool dark, lost, cleared, practice;
    internal float patience, patienceMax;
    internal float kind;                // 外面真的在下雨時，旅客多等幾秒
    internal readonly List<int> route=new();
    internal int redone;                // 做到一半又從頭來的班次，中途離開也算
    internal int album;                 // 集郵冊，一個位元一張
    internal int fresh=-1;              // 剛拿到的那張，畫面演完就清掉
    internal readonly int[] hurt=new int[Enum.GetValues(typeof(Cast)).Length];
    Look? last;
    bool tainted;                       // 這一班或這一段有沒有失誤

    // 突發事件
    internal Guest[] trio;              // 大風吹：站著的三位
    internal int[] books;               // 桌上依序翻開的是誰的護照
    internal int book, oops;
    internal int caught, sprung;        // 接到與已經滑出來的行李
    internal Look[] photo, line;        // 團體照與隊伍
    internal bool[] fake, marked;
    // 偽裝王
    internal int round, hits, escapes, clue;
    internal string riddle;
    internal int[] hideout;

    internal CustomsSim(int seed,int month) { dice=new Random(seed); this.month=month; }

    internal Slot Now => at>=0 && at<slots.Count?slots[at]:null;
    /// 進度圓點用：這一班有幾件事。燈亮燈滅不算。
    internal int Goals { get { int n=0; foreach(var s in slots) if(Counts(s)) n++; return n; } }
    internal int Done { get { int n=0; for(int i=0;i<at && i<slots.Count;i++) if(Counts(slots[i])) n++; return n; } }
    static bool Counts(Slot s) => s.kind is not (Kind.Dark or Kind.Light or Kind.Rest or Kind.Win or Kind.Crush);

    /// 從某一班的開頭開始。愛心補滿，集郵冊和旅客的記憶留著。
    internal void Open(int which)
    {
        if(which==shift && at>=0) redone++;
        shift=which; at=-1; lives=full; streak=0; served=0; lost=dark=false;
        slots=practice?CustomsPlan.Practice():CustomsPlan.Shift(which);
        world=CustomsPlan.World(which,month);
        guest=null; last=null; made.Clear(); route.Clear(); tainted=false; round=hits=escapes=clue=0; fresh=-1;
        patience=patienceMax=0;
    }

    /// 前一件事演完了，接著是哪一件。這一班結束時回傳 null。
    internal Slot Next()
    {
        if(++at>=slots.Count) { guest=null; return null; }
        var s=slots[at];
        route.Clear();
        patience=patienceMax=0;
        guest=null;
        switch(s.kind)
        {
            case Kind.Serve: Call(s); break;
            case Kind.Dark: dark=true; break;
            case Kind.Light: dark=false; break;
            case Kind.Swap: Wind(); break;
            case Kind.Luggage: caught=sprung=0; break;
            case Kind.Lineup: (photo,line,fake)=CustomsPlan.Group(dice); marked=new bool[line.Length]; oops=0; break;
            case Kind.Papers: guest=CustomsPlan.King(dice,round,month,out world); break;
            case Kind.Hunt: hits=escapes=0; world.night=world.season=false; break;
            case Kind.Chase: clue=0; escapes=0; world.night=true; world.season=false; Riddle(); break;
            case Kind.Win: cleared=true; if(!tainted) Award(KingStamp); break;
        }
        return s;
    }

    void Call(Slot s)
    {
        guest=Make(s); made.Remove(s);
        patience=patienceMax=s.patience>0?(s.patience+kind)*leisure:0;
    }

    readonly Dictionary<Slot,Guest> made=new();
    Guest Make(Slot s)
    {
        if(made.TryGetValue(s,out var g)) return g;
        made[s]=g=CustomsPlan.Make(dice,s,shift,world,hurt[(int)s.cast],last); last=g.look; return g;
    }
    /// 接下來排隊的旅客，畫面先把他們擺出來。
    internal List<Guest> Ahead(int count)
    {
        var a=new List<Guest>();
        for(int i=at+1;i<slots.Count && a.Count<count;i++) if(slots[i].kind==Kind.Serve) a.Add(Make(slots[i]));
        return a;
    }

    /// 放走冒牌旅客或讓人久等都不算數，同樣的考題換一位再來。
    void Again() { slots.Insert(at+1,Stand(slots[at])); }
    static Slot Stand(Slot s) => new Slot{flaw=s.flaw,pick=s.pick,tip=s.tip,joke=s.joke==1?1:0,docs=s.docs,to=s.to,stop=s.stop,patience=s.patience,subtle=s.subtle,expired=s.expired,bare=s.bare};

    void Award(int i) { if((album>>i&1)!=0) return; album|=1<<i; fresh=i; }
    internal int Collected { get { int n=0; for(int i=0;i<Stamps;i++) n+=album>>i&1; return n; } }

    void Hurt() { if(lost) return; if(!calm) lives--; streak=0; tainted=true; if(lives<=0) lost=true; }
    void Blame() { guest.misses++; if(guest.cast!=Cast.None) hurt[(int)guest.cast]++; }

    // ---------- 地球儀 ----------
    /// 轉機的旅客要依序點兩個地方，點第三下就重來。
    internal void Pick(int nation)
    {
        if(guest!=null && guest.via>=0 || hideout?.Length==2 && Now?.kind==Kind.Chase) { if(route.Count>=2 || route.Contains(nation)) route.Clear(); }
        else route.Clear();
        route.Add(nation);
    }
    internal bool Routed => guest!=null && (guest.via>=0?route.Count==2:route.Count==1);
    internal bool RouteRight => Routed && route[^1]==guest.target && (guest.via<0 || route[0]==guest.via);

    // ---------- 蓋章 ----------
    internal Answer Green(Proof on)
    {
        if(guest==null || lost) return Answer.Ignored;
        bool king=Now.kind==Kind.Papers;
        if(on!=Proof.Passport) return Answer.Ignored;
        if(!king && !Routed) return Answer.NeedCountry;
        if(king) { Hurt(); return Answer.Unfair; }
        if(guest.Inspect(world).Count>0) { Blame(); Hurt(); if(!lost) Again(); return Answer.Fooled; }
        if(!RouteRight) { Blame(); Hurt(); route.Clear(); return Answer.WrongCountry; }
        streak++; served++; total++;
        if(guest.misses==0) Award(guest.target);
        return Answer.Approved;
    }

    internal Answer Red(Proof on)
    {
        if(guest==null || lost || on is Proof.None or Proof.Passport) return Answer.Ignored;
        var flaws=guest.Inspect(world);
        foreach(var f in flaws) if(Guest.Shows(f,on)) { streak++; served++; total++; if(Now.kind==Kind.Papers) round++; return Answer.Caught; }
        Blame();
        if(flaws.Count==0) { Hurt(); return Answer.Unfair; }
        if(guest.misses==1) { if(patienceMax>0) patience=Math.Max(6,patience-5); return Answer.Hint; }
        Hurt();
        return Answer.WrongSpot;
    }

    /// 耐心歸零時回傳 true。
    internal bool Wait(float dt)
    {
        if(patienceMax<=0 || lost || guest==null) return false;
        if((patience-=dt)>0) return false;
        patienceMax=0; Blame(); Hurt();
        if(!lost) Again();
        return true;
    }

    // ---------- 證件大風吹：桌上翻開一本，點它的主人 ----------
    void Wind()
    {
        trio=new Guest[3]; oops=book=0;
        // 有兩位是同一種動物，只差毛色。
        int s=dice.Next(8), f=dice.Next(3), o=(s+dice.Next(1,8))%8;
        for(int i=0;i<3;i++)
        {
            var g=Guest.Stranger(dice);
            g.look.species=i<2?s:o; g.look.fur=i==0?f:i==1?(f+dice.Next(1,3))%3:dice.Next(3);
            if(g.look.extra==0) g.look.extra=dice.Next(1,8);
            g.Fill(dice,world,Docs.None);
            g.photo.extra=0; g.name=new[]{"花生","米果","可樂"}[i];
            g.bookOnly=true; trio[i]=g;
        }
        for(int i=2;i>0;i--) { int j=dice.Next(i+1); (trio[i],trio[j])=(trio[j],trio[i]); }
        books=new[]{0,1,2};
        for(int i=2;i>0;i--) { int j=dice.Next(i+1); (books[i],books[j])=(books[j],books[i]); }
    }
    internal Guest Page => trio!=null && book<3?trio[books[book]]:null;
    internal bool Give(int who)
    {
        if(book>=3) return false;
        if(who!=books[book]) { oops++; return false; }
        if(++book==3) { served++; if(oops==0) Award(WindStamp); }
        return true;
    }
    internal bool Returned(int who) { for(int i=0;i<book;i++) if(books[i]==who) return true; return false; }

    // ---------- 行李暴走 ----------
    internal void Spring() => sprung++;
    internal void Catch() { caught++; if(caught>=Suitcases-1) Award(CaseStamp); }

    // ---------- 專機隊伍 ----------
    internal int Fakes { get { int n=0; for(int i=0;i<line.Length;i++) if(fake[i] && !marked[i]) n++; return n; } }
    internal Answer Mark(int i)
    {
        if(lost || marked[i]) return Answer.Ignored;
        if(!fake[i]) { oops++; Hurt(); return Answer.Unfair; }
        marked[i]=true;
        if(Fakes==0) { served++; if(oops==0) Award(GroupStamp); }
        return Answer.Caught;
    }

    // ---------- 偽裝王 ----------
    internal const int HuntHits=3, Clues=3;
    internal bool Swat() { hits++; return hits>=HuntHits; }
    /// 探頭沒蓋到，每三次扣一顆愛心。
    internal bool Escape() { if(++escapes%3!=0) return false; Hurt(); return true; }
    void Riddle() { (riddle,hideout)=CustomsPlan.Hide(dice,clue,month); route.Clear(); }
    /// 在地球儀上選好了。null 是還沒選完。
    internal bool? Guess()
    {
        if(hideout==null || route.Count<hideout.Length) return null;
        bool right=true;
        for(int i=0;i<hideout.Length;i++) right&=route[i]==hideout[i];
        if(right) { if(++clue<Clues) Riddle(); else hideout=null; route.Clear(); return true; }
        route.Clear(); Escape(); return false;
    }
}
}
