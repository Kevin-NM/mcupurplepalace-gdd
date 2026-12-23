using System;
using System.Collections.Generic;

namespace MingChuan.Level07_Language
{
/// 兩份東西對不起來的地方。紫霧會露出的和旅客自己弄錯的都在這裡。
internal enum Flaw { None, Ticket, Photo, Date, Closed, Tag, Bag, Hour, Pet, Shadow, Season }
/// 可以被印章蓋到的東西。
internal enum Proof { None, Ticket, Photo, Date, Tag, Form, Bag, Hour, Cert, Animal, Person, Passport }
/// 當日規定。同一份證件在不同班次會有不同答案。
internal enum Rule { None, Closed, NoDate, PetFree }

internal struct Look
{
    public int species, fur, body, coat, pattern, extra;
    /// 帽子眼鏡可以不同，動物和毛色要一樣。
    public bool Same(Look o) => species==o.species && fur==o.fur;
}

internal readonly struct Nation
{
    public readonly string name, code, sight;
    public readonly float latitude, longitude;
    public readonly string[] lines;
    public Nation(string name,string code,string sight,float latitude,float longitude,params string[] lines) { this.name=name; this.code=code; this.sight=sight; this.latitude=latitude; this.longitude=longitude; this.lines=lines; }
}

/// 這一班的環境：規定、時間與季節。全部看得到：看板、地球儀、日曆。
internal struct World
{
    public Rule rule;
    public int closed;          // 停飛的航線
    public bool night, season;  // 地球儀有沒有亮起晝夜、鋪上雪與花
    public int month;
    /// 桃園晚上十點半，太陽正在大西洋上空。八個地標離晨昏線都夠遠，不會模稜兩可。
    internal const float Sun=-38;
    internal static bool Day(int n) => Math.Cos((Atlas.nations[n].longitude-Sun)*Math.PI/180)>0;
    internal bool NorthWinter => month>=10 || month<=3;
    internal bool Winter(int n) => Atlas.nations[n].latitude>0==NorthWinter;
}

internal static class Atlas
{
    internal static readonly Nation[] nations={
        new("台灣","TSA","101 高樓",19,117,"嗨！我想登上竹節造型的 101 高樓，再喝杯珍奶。","你好！我要去看一節一節往上長的 101 大樓。"),
        new("日本","NRT","富士山",42,147,"こんにちは！我想看戴著雪帽的富士山。","こんにちは！我要穿過紅色鳥居，去看富士山。"),
        new("印度","DEL","泰姬瑪哈陵",23,75,"Namaste！我想參觀白色圓頂的泰姬瑪哈陵。","Namaste！聽說有座白色大理石宮殿，我要去看！"),
        new("埃及","CAI","金字塔",25,28,"Ahlan！我要去沙漠看三角形的金字塔。","Ahlan！我想去金字塔旁邊騎駱駝。"),
        new("法國","CDG","艾菲爾鐵塔",49,0,"Bonjour！我要去鐵塔下吃可頌麵包。","Bonjour！我想去看高高的艾菲爾鐵塔。"),
        new("美國","JFK","自由女神",41,-86,"Hello！我要去看舉著火炬的自由女神。","Hello！戴尖尖皇冠的女神像，我來了！"),
        new("巴西","GIG","山頂大雕像",-13,-52,"Olá！我要去看山頂上張開雙手的大雕像。","Olá！我想和山頂的大雕像一起張開雙手。"),
        new("澳洲","SYD","貝殼歌劇院",-25,134,"G'day！我要去看像貝殼一樣的歌劇院。","G'day！我想去白色貝殼屋頂下聽歌劇。")
    };
    internal static readonly string[] speciesName={"貓咪","兔子","青蛙","鴨子","小豬","柴犬","大象","無尾熊"}, petName={"小雞","烏龜","倉鼠","金魚"},
        itemName={"相機","書","小熊","蘋果","球鞋","雨傘","防曬油","紫霧","芋頭","泳圈","大衣","手套","草帽","水壺","圍巾","鬧鐘"};
    internal const int Fog=7, Taro=8;
    internal static bool Cold(int item) => item is 10 or 11 or 14;
    internal static bool Hot(int item) => item is 9 or 12;
}

/// 一位旅客：外貌、說的話、帶的證件。判定只看這些看得到的欄位，沒有另外藏答案。
internal sealed class Guest
{
    static readonly string[] town={"貓貓鎮","月兔谷","荷葉池","鴨鴨灣","豬豬村","柴柴町","大象原","尤加利林"};
    static readonly string[] names={"小橘","麻糬","布丁","奶茶","毛毛","樂樂","湯圓","栗子","丸子","紅豆","杏仁","饅頭"};

    internal string name, home, hello;
    internal Look look, photo;
    internal float voice=1;
    internal int target, via=-1;            // 說要去的地方
    internal int ticket, ticketVia=-1;      // 機票上寫的
    internal int expires;                   // 護照還有幾天到期，負的就是過期
    internal int tag=-1;                    // 行李條
    internal int[] items, listed;           // X 光照到的、申報單上寫的
    internal int hour;                      // 夜航卡：0 沒有、1 太陽、2 月亮
    internal int pet=-1, cert=-1;
    internal bool shadow;                   // 手電筒照出來的影子不是他
    internal bool fog;                      // 是紫霧假扮，還是真的旅客弄錯了
    internal Cast cast;
    internal int misses;                    // 這位旅客身上看錯了幾次
    internal string thanks, sorry;
    internal bool bookOnly;                 // 只拿出護照（大風吹）

    static int Other(Random r,int count,int avoid) { int i=r.Next(avoid<0?count:count-1); return avoid>=0 && i>=avoid?i+1:i; }

    internal static Guest Stranger(Random r,Look? avoid=null)
    {
        var g=new Guest{look=new Look{species=Other(r,8,avoid?.species??-1),fur=r.Next(3),body=r.Next(3),coat=r.Next(8),pattern=r.Next(4),extra=r.NextDouble()<.7?r.Next(1,8):0}};
        g.name=names[r.Next(names.Length)]; g.voice=.8f+.7f*(float)r.NextDouble();
        return g;
    }

    /// 先做出一份完全正確的證件，再只弄錯一個地方。
    internal void Fill(Random r,in World w,Docs docs,int to=-1,int stop=-1)
    {
        home=town[look.species]; photo=look;
        if(to<0) do to=r.Next(8); while(w.rule==Rule.Closed && to==w.closed);
        target=ticket=to;
        if((docs&Docs.Via)!=0) { if(stop<0) do stop=r.Next(8); while(stop==to || w.rule==Rule.Closed && stop==w.closed); via=ticketVia=stop; }
        expires=r.Next(200,2600);
        if((docs&Docs.Tag)!=0) tag=to;
        if((docs&(Docs.Bag|Docs.Form))!=0)
        {
            var pool=new List<int>{0,1,2,3,4,5,6,13,15};
            items=new int[3];
            for(int i=0;i<3;i++) { int k=r.Next(pool.Count); items[i]=pool[k]; pool.RemoveAt(k); }
            // 有季節的時候一定帶一件看得出冷熱的東西。
            if(w.season) items[r.Next(3)]=w.Winter(to)?new[]{10,11,14}[r.Next(3)]:new[]{9,12}[r.Next(2)];
            if((docs&Docs.Form)!=0) { listed=(int[])items.Clone(); int a=r.Next(3), b=r.Next(3); (listed[a],listed[b])=(listed[b],listed[a]); }
        }
        if((docs&Docs.Hour)!=0) hour=World.Day(to)?1:2;
        if((docs&Docs.Pet)!=0) pet=cert=r.Next(4);
        var n=Atlas.nations[target];
        hello??=via>=0?$"我要先去看{Atlas.nations[via].sight}，再去找{n.sight}！":n.lines[r.Next(n.lines.Length)];
    }

    /// subtle：後段的破綻不再一眼看穿。
    internal void Spoil(Random r,in World w,Flaw flaw,bool subtle)
    {
        fog=flaw is Flaw.Ticket or Flaw.Photo or Flaw.Bag or Flaw.Pet or Flaw.Shadow;
        switch(flaw)
        {
            case Flaw.Ticket:
                if(via>=0 && r.NextDouble()<.5) (ticket,ticketVia)=(ticketVia,ticket);
                else { int avoid=target, stop=via; do ticket=r.Next(8); while(ticket==avoid || ticket==stop || w.rule==Rule.Closed && ticket==w.closed || w.season && w.Winter(ticket)!=w.Winter(target)); }
                if(tag>=0) tag=ticket;
                if(hour>0) hour=World.Day(ticket)?1:2;
                break;
            case Flaw.Photo: if(subtle) photo.fur=(look.fur+r.Next(1,3))%3; else { photo.species=Other(r,8,look.species); photo.extra=0; } break;
            case Flaw.Date: expires=-(subtle?r.Next(20,300):r.Next(1500,9000)); break;
            case Flaw.Closed: throw new ArgumentException("停飛的旅客由目的地決定");
            case Flaw.Tag: if(via>=0) tag=via; else tag=Other(r,8,ticket); break;
            case Flaw.Bag:
                if(!subtle) items[r.Next(3)]=Atlas.Fog;
                else { int k=r.Next(3), x; do x=r.Next(7); while(Array.IndexOf(items,x)>=0 || Array.IndexOf(listed,x)>=0); items[k]=x; }
                break;
            case Flaw.Hour: hour=3-hour; break;
            case Flaw.Pet: cert=Other(r,4,pet); break;
            case Flaw.Shadow: shadow=true; break;
            case Flaw.Season:
            {
                bool winter=w.Winter(ticket);
                int wear=winter?new[]{9,12}[r.Next(2)]:new[]{10,11,14}[r.Next(3)];
                for(int i=0;i<3;i++) if(Atlas.Cold(items[i])||Atlas.Hot(items[i])) items[i]=wear;
                if(listed!=null) listed=(int[])items.Clone();
                break;
            }
        }
    }

    // ---------- 判定：玩家看得到什麼，就只用什麼 ----------
    internal List<Flaw> Inspect(in World w)
    {
        var found=new List<Flaw>();
        if(ticket!=target || ticketVia!=via) found.Add(Flaw.Ticket);
        if(!photo.Same(look)) found.Add(Flaw.Photo);
        if(expires<0 && w.rule!=Rule.NoDate) found.Add(Flaw.Date);
        if(w.rule==Rule.Closed && (ticket==w.closed || ticketVia==w.closed)) found.Add(Flaw.Closed);
        if(tag>=0 && tag!=ticket) found.Add(Flaw.Tag);
        if(items!=null && listed!=null) foreach(int i in items) if(Array.IndexOf(listed,i)<0) { found.Add(Flaw.Bag); break; }
        if(hour!=0 && hour==1!=World.Day(ticket)) found.Add(Flaw.Hour);
        if(pet>=0 && pet!=cert && w.rule!=Rule.PetFree) found.Add(Flaw.Pet);
        if(shadow) found.Add(Flaw.Shadow);
        if(w.season && items!=null) foreach(int i in items) if(w.Winter(ticket)?Atlas.Hot(i):Atlas.Cold(i)) { found.Add(Flaw.Season); break; }
        return found;
    }

    /// 對不起來的兩樣東西，蓋哪一邊都算對。
    internal static bool Shows(Flaw f,Proof p) => f switch
    {
        Flaw.Ticket or Flaw.Closed => p==Proof.Ticket,
        Flaw.Photo => p is Proof.Photo or Proof.Person,
        Flaw.Date => p==Proof.Date,
        Flaw.Tag => p is Proof.Tag or Proof.Ticket,
        Flaw.Bag => p is Proof.Bag or Proof.Form,
        Flaw.Hour => p is Proof.Hour or Proof.Ticket,
        Flaw.Pet => p is Proof.Cert or Proof.Animal,
        Flaw.Shadow => p==Proof.Person,
        Flaw.Season => p==Proof.Bag,
        _ => false
    };

    internal string Reason(Flaw f,in World w)
    {
        string N(int i) => i<0?"":Atlas.nations[i].name;
        string Way(int a,int b) => a<0?N(b):N(a)+"轉"+N(b);
        switch(f)
        {
            case Flaw.Ticket: return $"他說要去{Way(via,target)}，機票寫的是{Way(ticketVia,ticket)}";
            case Flaw.Photo: return look.species!=photo.species?$"照片是{Atlas.speciesName[photo.species]}，本人是{Atlas.speciesName[look.species]}":"照片的毛色和本人不一樣";
            case Flaw.Date: return "護照的效期已經過了，看日曆就知道";
            case Flaw.Closed: return $"看板寫著：{N(w.closed)}線今天停飛";
            case Flaw.Tag: return $"機票最後飛到{N(ticket)}，行李條卻寫{N(tag)}";
            case Flaw.Bag: { int x=Array.Find(items,i=>Array.IndexOf(listed,i)<0); return x==Atlas.Fog?"X 光照出行李裡的紫霧，申報單上沒有":$"X 光照到{Atlas.itemName[x]}，申報單上沒有寫"; }
            case Flaw.Hour: return $"地球儀上，{N(ticket)}現在是{(World.Day(ticket)?"白天":"晚上")}";
            case Flaw.Pet: return $"寵物證是{Atlas.petName[cert]}，櫃檯上的是{Atlas.petName[pet]}";
            case Flaw.Shadow: return "影子的形狀和本人不一樣";
            case Flaw.Season: return $"地球儀上，{N(ticket)}現在是{(w.Winter(ticket)?"冬天":"夏天")}，衣服帶錯了";
        }
        return "";
    }
}

[Flags] internal enum Docs { None=0, Via=1, Tag=2, Bag=4, Form=8, Hour=16, Pet=32 }
/// 會再出現的人。
internal enum Cast { None, Doudou, Afu, Keke, Granny, Mei, Guide }
}
