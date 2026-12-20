using System;
using System.Collections.Generic;
using UnityEngine;

namespace MingChuan.Level07_Language
{
internal enum Flaw { None, Ticket, Photo, Date, Bag, Tail }
/// 可以被印章蓋到的東西，前五項與 Flaw 的順序對應。
internal enum Proof { None, Ticket, Photo, Date, Bag, Person, Passport }

internal struct Look
{
    public int species, fur, body, coat, pattern, extra;
    public bool Same(Look o) => species==o.species && fur==o.fur && extra==o.extra;
}

internal readonly struct Nation
{
    public readonly string name, code;
    public readonly float latitude, longitude;
    public readonly string[] lines;
    public Nation(string name,string code,float latitude,float longitude,params string[] lines) { this.name=name; this.code=code; this.latitude=latitude; this.longitude=longitude; this.lines=lines; }
}

/// 一位旅客的外貌、台詞、證件與破綻。
internal sealed class TravelCase
{
    internal static readonly Nation[] nations={
        new("台灣","TSA",19,117,"嗨！我想登上竹節造型的 101 高樓，再喝杯珍奶。","你好！我要去看一節一節往上長的 101 大樓。"),
        new("日本","NRT",42,147,"こんにちは！我想看戴著雪帽的富士山。","こんにちは！我要穿過紅色鳥居，去看富士山。"),
        new("印度","DEL",23,75,"Namaste！我想參觀白色圓頂的泰姬瑪哈陵。","Namaste！聽說有座白色大理石宮殿，我要去看！"),
        new("埃及","CAI",25,28,"Ahlan！我要去沙漠看三角形的金字塔。","Ahlan！我想去金字塔旁邊騎駱駝。"),
        new("法國","CDG",49,0,"Bonjour！我要去鐵塔下吃可頌麵包。","Bonjour！我想去看高高的艾菲爾鐵塔。"),
        new("美國","JFK",41,-86,"Hello！我要去看舉著火炬的自由女神。","Hello！戴尖尖皇冠的女神像，我來了！"),
        new("巴西","GIG",-13,-52,"Olá！我要去看山頂上張開雙手的大雕像。","Olá！我想和山頂的大雕像一起張開雙手。"),
        new("澳洲","SYD",-25,134,"G'day！我要去看像貝殼一樣的歌劇院。","G'day！我想去白色貝殼屋頂下聽歌劇。")
    };
    internal static readonly string[] speciesName={"貓咪","兔子","青蛙","鴨子","小豬","柴犬","大象","無尾熊"};
    static readonly string[] town={"貓貓鎮","月兔谷","荷葉池","鴨鴨灣","豬豬村","柴柴町","大象原","尤加利林"};
    static readonly string[] names={"小橘","豆豆","麻糬","阿福","可可","布丁","小梅","花生","奶茶","毛毛","樂樂","芋圓","湯圓","米果","栗子","丸子"};
    static int lastTarget=-1, lastSpecies=-1, lastName=-1;

    internal Look look, photo;
    internal string name, home, hello, date;
    internal int target, ticket;
    internal Flaw flaw;
    internal readonly List<int> items=new();
    internal float voice;
    internal int misses;

    static int Other(int count,int avoid) { int i=UnityEngine.Random.Range(0,avoid<0?count:count-1); return avoid>=0 && i>=avoid ? i+1 : i; }

    internal static TravelCase Make(Flaw flaw,bool subtle)
    {
        var c=new TravelCase{flaw=flaw};
        c.look=new Look{species=Other(8,lastSpecies),fur=UnityEngine.Random.Range(0,3),body=UnityEngine.Random.Range(0,3),coat=UnityEngine.Random.Range(0,8),pattern=UnityEngine.Random.Range(0,4),extra=UnityEngine.Random.value<.7f?UnityEngine.Random.Range(1,8):0};
        lastSpecies=c.look.species;
        c.target=c.ticket=lastTarget=Other(8,lastTarget);
        lastName=Other(names.Length,lastName);
        c.name=names[lastName];
        c.home=town[c.look.species];
        var lines=nations[c.target].lines;
        c.hello=lines[UnityEngine.Random.Range(0,lines.Length)];
        c.voice=UnityEngine.Random.Range(.8f,1.5f);
        c.date=DateTime.Today.AddDays(UnityEngine.Random.Range(200,2600)).ToString("yyyy.MM.dd");
        c.photo=c.look;
        while(c.items.Count<3) { int i=UnityEngine.Random.Range(0,7); if(!c.items.Contains(i)) c.items.Add(i); }
        switch(flaw)
        {
            case Flaw.Ticket: c.ticket=Other(8,c.target); break;
            case Flaw.Date: c.date=DateTime.Today.AddDays(-UnityEngine.Random.Range(subtle?370:1500,subtle?700:9000)).ToString("yyyy.MM.dd"); break;
            case Flaw.Bag: c.items[UnityEngine.Random.Range(0,3)]=7; break;
            case Flaw.Photo:
                // 前段換成別種動物，後段只差毛色或配件。
                if(!subtle) { c.photo.species=Other(8,c.look.species); c.photo.extra=0; }
                else if(UnityEngine.Random.value<.5f) c.photo.fur=(c.look.fur+UnityEngine.Random.Range(1,3))%3;
                else { if(c.look.extra==0) c.look.extra=UnityEngine.Random.Range(1,8); c.photo=c.look; c.photo.extra=UnityEngine.Random.value<.5f?0:Other(8,c.look.extra); }
                break;
        }
        return c;
    }

    internal static TravelCase Boss() => new(){name="普通人",home="紫霧島",hello="咳咳……我是一位非常普通的旅客，快讓我過去。",date="1999.01.01",ticket=8,target=-1,flaw=Flaw.None,voice=.5f};

    internal string Reason => flaw switch
    {
        Flaw.Ticket => $"他要去{nations[target].name}，機票卻飛往{nations[ticket].name}",
        Flaw.Photo => look.species!=photo.species ? $"照片是{speciesName[photo.species]}，本人是{speciesName[look.species]}" : look.fur!=photo.fur ? "照片的毛色和本人不一樣" : "照片的配件和本人不一樣",
        Flaw.Date => $"護照 {date} 就過期了",
        Flaw.Bag => "X 光照出行李裡的紫霧",
        Flaw.Tail => "他背後冒出紫霧尾巴",
        _ => ""
    };
}
}
