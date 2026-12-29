using System;
using System.Collections.Generic;

namespace MingChuan.Level07_Language
{
internal enum Kind { Serve, Swap, Luggage, Dark, Light, Lineup, Rest, Papers, Hunt, Chase, Crush, Win }

/// 一天之中的一件事：一位旅客，或一段突發事件。
internal sealed class Slot
{
    internal Kind kind=Kind.Serve;
    internal Flaw flaw;
    internal Cast cast;
    internal Docs docs;
    internal int to=-1, stop=-1;
    internal float patience;
    internal string tip;            // 新東西第一次出現時的一句話
    internal Flaw[] pick;           // 複習用：從這幾種破綻抽一種
    internal bool subtle, expired, bare;    // 效期過了但今天免看、寵物沒有證件
    internal int joke;              // 看起來可疑其實沒問題：1 照片戴別的帽子、2 行李有紫色芋頭
}

/// 四個班次的旅客、規定與台詞。
internal static class CustomsPlan
{
    internal static readonly string[] title={"早班","雨天午班","大夜班","清晨專機班","紫霧貴賓"}, place={"出境大廳","行李大廳","過境候機室","停機坪","停機坪"};
    internal static readonly string[] rule={"法國線停飛","免看效期","日本線停飛","寵物免證","全部都要查"}, why={"鐵塔今天在洗澡","下大雨，過期護照也放行","機場大雪，也不能轉機","嘉年華，寵物一起玩","貴賓也不例外"};
    internal const int Shifts=4;

    internal static World World(int shift,int month) => new World{rule=shift switch{0=>Rule.Closed,1=>Rule.NoDate,2=>Rule.Closed,3=>Rule.PetFree,_=>Rule.None},closed=shift switch{0=>4,2=>1,_=>-1},night=shift==2,season=shift==3,month=month};

    const Docs bag=Docs.Bag|Docs.Form;
    /// 練習：一位沒問題的，接著都是照片或效期不對的。做不完也不會沒人來。
    internal static List<Slot> Practice()
    {
        var a=new List<Slot>{new Slot{cast=Cast.Doudou,to=1,tip="轉動地球儀，找到他說的地方"}}; for(int i=0;i<14;i++) a.Add(new Slot{flaw=i%2==0?Flaw.Photo:Flaw.Date,tip="看看哪裡對不起來"}); return a;
    }
    static Slot New(Kind k) => new Slot{kind=k};
    internal static List<Slot> Shift(int shift) => shift switch
    {
        0 => new(){
            new Slot{cast=Cast.Doudou,to=1,tip="轉動地球儀，找到他說的地方"},
            new Slot{flaw=Flaw.Ticket,tip="聽他說要去哪裡，再看機票。對不起來就拿紅章蓋機票"},
            new Slot{cast=Cast.Keke,to=2,joke=1,tip="照片要比動物和毛色，帽子眼鏡可以不同"},
            new Slot{flaw=Flaw.Photo,tip="看看本人，再看看護照照片"},
            new Slot{flaw=Flaw.Date,tip="有效期限要比日曆上的今天晚"},
            new Slot{cast=Cast.Afu,flaw=Flaw.Closed,to=4,tip="證件都對，也要看右上角的今日規定"},
            New(Kind.Swap),
            new Slot{pick=new[]{Flaw.Ticket,Flaw.Photo},subtle=true}},
        1 => new(){
            new Slot{cast=Cast.Afu,to=4,docs=Docs.Tag,tip="新證件：行李條要和機票飛到同一個地方"},
            new Slot{flaw=Flaw.Tag,docs=Docs.Tag,tip="行李條的國旗和機票一樣嗎？"},
            new Slot{docs=Docs.Tag,to=3,expired=true,tip="看看今日規定，今天有什麼不用查？"},
            new Slot{docs=Docs.Via|Docs.Tag,to=5,stop=0,tip="他要轉機：在地球儀上依序點兩個地方"},
            new Slot{flaw=Flaw.Bag,docs=bag,tip="X 光機照到的，申報單上都要有"},
            new Slot{cast=Cast.Granny,to=0,docs=bag|Docs.Tag,joke=2},
            New(Kind.Luggage),
            new Slot{flaw=Flaw.Tag,docs=Docs.Via|Docs.Tag,tip="行李條要寫最後一站"},
            new Slot{flaw=Flaw.Bag,docs=bag|Docs.Tag,subtle=true}},
        2 => new(){
            new Slot{cast=Cast.Doudou,to=6,docs=Docs.Hour,tip="夜航卡畫著太陽或月亮，看地球儀，那邊現在是白天還是晚上"},
            new Slot{flaw=Flaw.Hour,docs=Docs.Hour,tip="轉到他要去的地方，亮的是白天，暗的是晚上"},
            new Slot{cast=Cast.Mei,to=7,docs=Docs.Pet,tip="寵物證上的寵物要和櫃檯上的一樣"},
            new Slot{flaw=Flaw.Pet,docs=Docs.Pet},
            New(Kind.Dark),
            new Slot{cast=Cast.Keke,to=2,docs=Docs.Hour,tip="停電了！手電筒跟著游標，照照證件也照照旅客"},
            new Slot{flaw=Flaw.Shadow,docs=Docs.Hour,tip="照著旅客，看看牆上的影子像不像他"},
            New(Kind.Light),
            new Slot{flaw=Flaw.Closed,to=5,stop=1,docs=Docs.Via|Docs.Tag,patience=70,tip="轉機的地方也要能降落，看看今日規定"},
            new Slot{pick=new[]{Flaw.Hour,Flaw.Photo},docs=Docs.Hour|Docs.Tag,subtle=true,patience=65}},
        3 => new(){
            new Slot{cast=Cast.Granny,flaw=Flaw.Season,to=7,docs=Docs.Bag,tip="地球儀一半下雪、一半開花。行李裡的衣服穿得到嗎？"},
            new Slot{cast=Cast.Mei,to=6,docs=Docs.Pet|Docs.Bag,bare=true,tip="看看今日規定，今天什麼可以不用帶？"},
            new Slot{flaw=Flaw.Season,docs=bag,patience=65},
            new Slot{pick=new[]{Flaw.Photo,Flaw.Bag,Flaw.Ticket},docs=bag|Docs.Tag,subtle=true,patience=60},
            New(Kind.Lineup),
            new Slot{cast=Cast.Guide,to=6,docs=Docs.Tag|Docs.Bag}},
        _ => new(){New(Kind.Papers),New(Kind.Papers),New(Kind.Papers),New(Kind.Hunt),New(Kind.Chase),New(Kind.Crush),New(Kind.Win)}
    };

    static readonly (string name,Look look,float voice)[] cast={
        ("",default,1),
        ("豆豆",new Look{species=2,fur=0,body=2,coat=2,pattern=1,extra=2},1.35f),
        ("阿福",new Look{species=3,fur=0,body=0,coat=1,pattern=0,extra=3},1.15f),
        ("可可",new Look{species=7,fur=0,body=2,coat=4,pattern=2,extra=5},.90f),
        ("芋圓奶奶",new Look{species=1,fur=0,body=1,coat=5,pattern=3,extra=6},1.05f),
        ("小梅",new Look{species=0,fur=2,body=1,coat=3,pattern=2,extra=4},1.45f),
        ("布丁導遊",new Look{species=4,fur=0,body=0,coat=7,pattern=0,extra=7},1.0f)};
    internal static Look Face(Cast c) => cast[(int)c].look;
    internal static string Name(Cast c) => cast[(int)c].name;
    internal static float Voice(Cast c) => cast[(int)c].voice;

    /// 台詞。hurt 是玩家之前對這個人看錯過幾次。
    static void Talk(Guest g,Slot s,int shift,int hurt)
    {
        bool sore=hurt>0;
        switch(g.cast)
        {
            case Cast.Doudou when shift==0: g.hello="我是豆豆，第一次坐飛機！我想看戴著雪帽的富士山！"; g.thanks="第一個章！我要裱起來！"; break;
            case Cast.Doudou: g.hello=sore?"又是你！這次別蓋錯喔。我想看山頂上張開雙手的大雕像！":"富士山好漂亮！接下來，我想看山頂上張開雙手的大雕像！"; g.thanks="兩個章了！專機那天見！"; break;
            case Cast.Afu when shift==0: g.hello="Bonjour！我等這一天等好久了，鐵塔我來囉！"; g.sorry="鐵塔也要洗澡？好吧，下午再來！"; break;
            case Cast.Afu: g.hello=sore?"早上你讓我好緊張……鐵塔洗好澡了嗎？":"我又來了！鐵塔洗好澡了吧？"; g.thanks="今天飛得成！謝謝你！"; break;
            case Cast.Keke when shift==0: g.hello="呼……我想去……白色圓頂的泰姬瑪哈陵……睡覺。"; g.thanks="呼……謝謝……咦，到了嗎？"; break;
            case Cast.Keke: g.hello="呼……怎麼天黑了……白色圓頂的宮殿……我還要再睡一次。"; g.thanks=sore?"這次沒有吵醒我，謝謝……呼。":"晚安……不對，早安……呼。"; break;
            case Cast.Granny when shift==1: g.hello="我帶芋頭去台灣，在一節一節的 101 高樓下煮芋圓！"; g.thanks="紫色的是芋頭，不是紫霧喔！呵呵。"; break;
            case Cast.Granny: g.hello=sore?"上次冤枉我的芋頭，這次帶了大衣，去聽貝殼歌劇院！":"上次的芋圓好好吃！這次我要去聽貝殼歌劇院。"; g.sorry="哎呀，那邊是夏天！我去換草帽。"; break;
            case Cast.Mei when shift==2: g.hello="噓，牠剛睡著。我們要去白色貝殼屋頂聽歌劇。"; g.thanks="牠也說謝謝！"; break;
            case Cast.Mei: g.hello="寵物證在家裡！我們要去看山頂上張開雙手的大雕像。"; g.thanks="嘉年華，我們來了！"; break;
            case Cast.Guide: g.hello="團員都上機了！最後換我，去山頂大雕像下跳舞！"; g.thanks="專機要起飛了，謝謝你！"; break;
        }
        g.sorry??=(s.flaw,g.fog) switch
        {
            (Flaw.Date,_) => "啊，過期好久了！我去換新的。",
            (Flaw.Closed,_) => "原來今天不飛，謝謝你告訴我！",
            (Flaw.Tag,_) => "差點和行李飛到不同地方！謝謝！",
            (Flaw.Hour,_) => "我看反了！謝謝，我去改卡片。",
            (Flaw.Season,_) => "帶錯衣服了！我去換一箱。",
            _ => "啊！被拆穿了！"
        };
    }

    internal static Guest Make(Random r,Slot s,int shift,in World w,int hurt=0,Look? last=null)
    {
        Guest g;
        if(s.cast!=Cast.None) g=new Guest{cast=s.cast,name=Name(s.cast),look=Face(s.cast),voice=Voice(s.cast)}; else g=Guest.Stranger(r,last);
        var flaw=s.pick!=null?s.pick[r.Next(s.pick.Length)]:s.flaw;
        g.Fill(r,w,s.docs,s.to,s.stop);
        if(flaw is not (Flaw.None or Flaw.Closed)) g.Spoil(r,w,flaw,s.subtle);
        if(s.expired) g.expires=-r.Next(900,3000);
        if(s.bare) g.cert=-1;
        if(s.joke==1) g.photo.extra=2;
        if(s.joke==2) { g.items=new[]{Atlas.Taro,13,5}; g.listed=new[]{13,Atlas.Taro,5}; }
        Talk(g,s,shift,hurt);
        g.thanks??=r.NextDouble()<.5?"謝謝！那我出發囉！":"印章好漂亮！再見！";
        return g;
    }

    /// 偽裝王每一回合都交出一整疊證件，只有一個地方對不起來。
    internal static Guest King(Random r,int round,int month,out World w)
    {
        w=new World{rule=Rule.None,closed=-1,night=round==1,season=round==2,month=month};
        var g=new Guest{name="普通人",look=new Look{species=0},voice=.5f,home="普通市"};
        var docs=round switch{0=>Docs.Via|Docs.Tag|bag,1=>Docs.Via|Docs.Hour|Docs.Tag,_=>bag|Docs.Tag};
        g.Fill(r,w,docs);
        var flaw=round switch{0=>r.Next(2)==0?Flaw.Tag:Flaw.Bag,1=>Flaw.Hour,_=>Flaw.Season};
        g.Spoil(r,w,flaw,true);
        g.fog=true; g.home="普通市";
        string way=g.via>=0?$"先看{Atlas.nations[g.via].sight}，再看{Atlas.nations[g.target].sight}":$"去看{Atlas.nations[g.target].sight}";
        g.hello=round switch{0=>$"我是非常普通的旅客，要{way}。",1=>$"剛才那份不算！我要{way}！",_=>$"最後一次！我只是想{way}！"};
        g.sorry=round switch{0=>"帽、帽子只是被風吹走！",1=>"那副眼鏡……是流行款！",_=>"不！我的風衣！"};
        return g;
    }

    /// 紫霧王躲在地球儀上：地標、晝夜加南北、轉機順序，三道都是前面用過的看法。
    internal static (string clue,int[] stops) Hide(Random r,int round,int month)
    {
        var a=Atlas.nations;
        if(round==0) { int n=new[]{3,5,2}[r.Next(3)]; return ($"嘻嘻，我躲在{n switch{3=>"三角形的金字塔",5=>"舉著火炬的女神",_=>"白色圓頂的宮殿"}}後面！",new[]{n}); }
        if(round==1) { bool day=r.Next(2)==0; return ($"我在下面那一半，紅線以南，而且現在是{(day?"白天":"晚上")}！",new[]{day?6:7}); }
        int x=r.Next(8), y; do y=r.Next(8); while(y==x);
        return ($"追不到！我先去{a[x].sight}，再逃到{a[y].sight}！",new[]{x,y});
    }

    /// 專機隊伍：照片裡的五位都在隊伍裡，多出來的兩位是紫霧。
    internal static (Look[] photo,Look[] line,bool[] fake) Group(Random r)
    {
        var photo=new Look[5]; var used=new List<int>();
        for(int i=0;i<5;i++) { int s; do s=r.Next(8); while(used.Contains(s)); used.Add(s); photo[i]=new Look{species=s,fur=r.Next(3),body=r.Next(3),coat=7,pattern=0,extra=0}; }
        var line=new List<(Look,bool)>();
        foreach(var p in photo) { var q=p; if(r.Next(2)==0) q.extra=r.Next(1,8); line.Add((q,false)); }
        int a=r.Next(5), b; do b=r.Next(5); while(b==a);
        // 一個毛色不對，一個根本不在照片裡。
        var x=photo[a]; x.fur=(x.fur+r.Next(1,3))%3; line.Add((x,true));
        var y=photo[b]; do y.species=r.Next(8); while(used.Contains(y.species)); line.Add((y,true));
        for(int i=line.Count-1;i>0;i--) { int j=r.Next(i+1); (line[i],line[j])=(line[j],line[i]); }
        return (photo,line.ConvertAll(l=>l.Item1).ToArray(),line.ConvertAll(l=>l.Item2).ToArray());
    }
}
}
