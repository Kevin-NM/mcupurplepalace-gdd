using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;
using C = UnityEngine.Vector3Int;

namespace MingChuan.Level13_Moving
{
internal enum Feel { Soft, Card, Wood, Metal, China, Ball }
/// 一天裡的三個地方。
internal enum Place { Yard, Van, Home }

/// 一件家當：名字、一句話的來歷、佔哪幾格（模型姿勢下）、規則與擺在墊子上的位置。
internal sealed class Thing
{
    internal string name, story, model, spill="";
    internal C[] cells;
    internal bool fragile, upright;
    internal bool soft, heavy;           // 軟的站兩格高，被重的壓到變一格
    internal int stop;                   // 第幾站下車（車廂用）
    internal bool keep;                  // 捨不得，但可以送人
    internal Feel feel;
    internal float weight=.5f;
    internal Color tint=Color.white;
    internal Vector2 home;
    internal Quaternion pose=Quaternion.identity;
    internal Thing At(float x,float z) { home=new Vector2(x,z); return this; }
    internal Thing Rot(float x,float y,float z) { pose=Quaternion.Euler(x,y,z); return this; }
    /// 短標示：小卡右上角與測試用。
    internal string Mark => fragile && upright?"易碎・直立":fragile?"易碎":soft?"軟":stop>0?$"第 {stop} 站":heavy?"重":"";
}

/// 一箱：是誰的、多大、有哪些家當、這一箱的特別規則。
internal sealed class PackBox
{
    internal string owner, title, rule, frame="Kraft";
    internal Place place;
    internal string[] slip={"","",""};
    internal (string who,string text)[] talk=System.Array.Empty<(string,string)>();
    internal string bye="";                       // 封箱之後的一句話
    internal int w, h, d;
    internal Thing[] things;
    internal C[] cat=System.Array.Empty<C>(), wall=System.Array.Empty<C>(), fog=System.Array.Empty<C>();
    internal bool Gives { get { foreach(var t in things) if(t.keep) return true; return false; } }

    static C[] Block(int a,int b,int c) { var o=new C[a*b*c]; int k=0; for(int x=0;x<a;x++) for(int y=0;y<b;y++) for(int z=0;z<c;z++) o[k++]=new C(x,y,z); return o; }
    static C[] Cells(params int[] v) { var o=new C[v.Length/3]; for(int i=0;i<o.Length;i++) o[i]=new C(v[i*3],v[i*3+1],v[i*3+2]); return o; }
    static Thing T(string name,string model,C[] cells,Feel feel,float weight,string story) => new(){name=name,model=model,cells=cells,feel=feel,weight=weight,story=story,heavy=weight>=.8f};

    /// 俯視圖上代表這件家當的顏色，跟模型的主色一致。
    static readonly Dictionary<string,Color> Tints=new()
    {
        ["Noodle"]=new(.93f,.32f,.22f), ["Cooker"]=new(.30f,.72f,.56f), ["Roll"]=new(.72f,.56f,.90f), ["GooseToy"]=new(.97f,.96f,.92f), ["TextBooks"]=new(.22f,.42f,.78f), ["Pillow"]=new(.62f,.80f,.98f),
        ["Puffy"]=new(.99f,.76f,.84f), ["Phones"]=new(.98f,.62f,.58f), ["FoxToy"]=new(.96f,.55f,.22f), ["Amp"]=new(.66f,.20f,.26f), ["Mug"]=new(1f,.92f,.78f),
        ["Suitcase"]=new(.18f,.56f,.64f), ["Stool"]=new(.92f,.50f,.46f), ["DeskLamp"]=new(1f,.82f,.28f), ["DinoToy"]=new(.46f,.80f,.48f), ["SnakeToy"]=new(.78f,.68f,.95f), ["FishBowl"]=new(.62f,.88f,1f), ["Cactus"]=new(.26f,.60f,.36f),
        ["CrateA"]=new(.98f,.60f,.72f), ["Swatches"]=new(.98f,.70f,.80f), ["CrateB"]=new(.98f,.70f,.24f), ["GuitarCase"]=new(.90f,.58f,.16f), ["CrateC"]=new(.42f,.76f,.46f), ["LampBox"]=new(.58f,.84f,.52f),
        ["Bamboo"]=new(.52f,.78f,.36f), ["TeaTray"]=new(.46f,.28f,.18f), ["Melon"]=new(.28f,.66f,.32f), ["Toolbox"]=new(.84f,.22f,.20f), ["HoopBall"]=new(.90f,.44f,.18f)
    };

    /// 每一箱都用 PackSolver 證明過有解（tools/moving_proof）。
    internal static PackBox[] All()
    {
        var all=Make();
        foreach(var b in all) foreach(var t in b.things) t.tint=Tints.TryGetValue(t.model,out var c)?c:Color.gray;
        return all;
    }

    static readonly C[] Bar3=Cells(0,0,0,0,1,0,0,2,0), One=Cells(0,0,0);

    /// 進關前的練習箱：和第一箱一樣大，兩件家當。瑜珈墊站著放不進去，一定要轉。
    internal static PackBox Try()
    {
        var b=new PackBox{place=Place.Yard,owner="練習",title="練習箱",rule="",slip=new[]{"練習用","內容：兩件就好","備註：放錯沒關係"},w=3,h=2,d=2,things=new[]{ T("泡麵箱","Noodle",Block(2,1,2),Feel.Card,.7f,"宵夜的主食").At(-2.20f,.40f), T("瑜珈墊","Roll",Bar3,Feel.Soft,.3f,"買了一年，只鋪開過兩次").At(2.20f,.20f) }};
        foreach(var t in b.things) t.tint=Tints[t.model]; return b;
    }

    static PackBox[] Make() => new[]
    {
        // ---------------------------------------------------------------- 上午，宿舍前庭
        new PackBox{place=Place.Yard,owner="一鵝學長",title="一鵝學長的宵夜箱",slip=new[]{"寄件：一鵝學長","內容：宵夜與枕頭","備註：鵝不是本人"},rule="點墊子上的家當拿起來，放進紙箱裡",w=3,h=2,d=2,
            talk=new[]{("一鵝學長","「四年的宵夜都在這裡了。先從我的開始吧，呱。」")},bye="一鵝學長：「呱，宵夜就拜託你們了。」",things=new[]
        {
            T("泡麵箱","Noodle",Block(2,1,2),Feel.Card,.7f,"宵夜的主食。原本有 24 碗，現在很輕").At(-2.20f,0.40f),
            T("瑜珈墊","Roll",Bar3,Feel.Soft,.4f,"買了一年，只鋪開過兩次").At(2.20f,1.60f),
            T("鵝玩偶","GooseToy",Cells(0,0,0,1,0,0,0,1,0),Feel.Soft,.3f,"別問，問就是本人").At(2.20f,0.70f),
            T("枕頭","Pillow",Block(2,1,1),Feel.Soft,.3f,"早八的好朋友，角落有口水印").At(2.20f,0.10f),
        }},
        new PackBox{place=Place.Yard,owner="狐小紅",title="狐小紅的蓬蓬被",slip=new[]{"寄件：狐小紅","內容：軟的比硬的多","備註：會自己彈起來"},rule="軟的會蓬起來：拿重的壓在上面，就會扁成一格",w=3,h=2,d=3,
            talk=new[]{("狐小紅","「蓬蓬被太佔位子了……拿音箱壓一下，它就乖了！」")},bye="狐小紅：「到家我彈一首給你聽！」",things=new[]
        {
            new Thing{name="蓬蓬被",model="Puffy",cells=Block(2,2,2),feel=Feel.Soft,weight=.3f,soft=true,story="裡面塞滿了太陽。重的東西一壓就扁成一格"}.At(-2.20f,0.40f),
            T("耳罩耳機","Phones",Cells(0,0,0,0,1,0,1,1,0,2,1,0,2,0,0),Feel.Soft,.4f,"戴上之後，室友就不存在了").At(2.20f,1.50f),
            T("狐狸玩偶","FoxToy",Cells(0,0,0,1,0,0,2,0,0,1,1,0),Feel.Soft,.3f,"永遠張開手臂，等一個擁抱").At(2.20f,0.40f),
            T("小音箱","Amp",One,Feel.Wood,.9f,"十瓦，但隔壁寢說像一百瓦。很重").At(-2.90f,0.50f),
            new Thing{name="馬克杯",model="Mug",cells=One,feel=Feel.China,weight=.3f,fragile=true,story="易碎！熱可可還沒喝完，上面不能壓東西"}.At(-1.50f,0.40f),
        }},
        new PackBox{place=Place.Yard,owner="小熊",title="小熊的四年",slip=new[]{"寄件：小熊　312 室","內容：四年的宿舍","備註：貓不寄，留守"},rule="裝不下全部：有愛心的三件裡，挑一件放進送人籃",w=3,h=3,d=3,cat=Cells(0,0,2,1,0,2),
            talk=new[]{("宿貓","「喵。」（牠決定睡在箱子裡，別壓到牠）"),("狐小紅","「有愛心的那三件，挑一件送給學弟妹吧。」")},bye="小熊把 312 室的鑰匙，放回了舍監的桌上。",things=new[]
        {
            T("行李箱","Suitcase",Block(2,3,1),Feel.Metal,.9f,"貼紙是在海關打工時收集的").At(2.20f,1.30f),
            T("木板凳","Stool",Cells(0,0,0,0,1,0,1,1,0,2,1,0,2,0,0),Feel.Wood,.8f,"泡麵桌、曬衣架、守夜時的寶座").At(2.10f,-0.10f),
            new Thing{name="檯燈",model="DeskLamp",cells=Cells(0,0,0,0,1,0,0,2,0,1,2,0),feel=Feel.Metal,weight=.6f,keep=true,story="捨不得♥　陪你讀書到凌晨四點"}.At(-3.10f,0.40f),
            new Thing{name="恐龍玩偶",model="DinoToy",cells=Cells(0,0,1,0,0,0,1,0,0,1,1,0),feel=Feel.Soft,weight=.3f,keep=true,story="捨不得♥　大一第一個晚上，是牠陪著睡的"}.At(-2.20f,0.40f),
            new Thing{name="小蛇玩偶",model="SnakeToy",cells=Cells(0,0,0,1,0,0,1,1,0,2,1,0),feel=Feel.Soft,weight=.3f,keep=true,story="捨不得♥　夜市套圈圈套中的，套了三百塊"}.At(2.20f,0.60f),
            new Thing{name="金魚缸",model="FishBowl",cells=One,feel=Feel.China,weight=.4f,fragile=true,upright=true,spill="水會灑出來",story="易碎又要直立！裡面是室友阿金"}.At(-2.20f,1.20f),
            new Thing{name="仙人掌",model="Cactus",cells=One,feel=Feel.China,weight=.3f,fragile=true,upright=true,spill="土會倒出來",story="易碎又要直立！三個月澆一次水就好"}.At(-1.50f,0.40f),
        }},
        // ---------------------------------------------------------------- 傍晚，貨車車廂
        new PackBox{place=Place.Van,owner="貨車",title="三站的貨車",frame="Van",rule="先下車的，前面和上面不能被晚下車的擋住。車門在這一側",w=4,h=2,d=3,
            talk=new[]{("一鵝學長","「粉紅第一站，橘色第二站，綠色最後到你的新家。照順序放，呱。」")},bye="一鵝學長：「上車！安全帶也要裝滿。」",things=new[]
        {
            new Thing{name="兔子的箱子",model="CrateA",cells=Block(2,1,2),feel=Feel.Card,weight=.6f,stop=1,story="第 1 站下車。工作室在巷子口，門很小"}.At(-2.00f,0.40f),
            new Thing{name="布樣筒",model="Swatches",cells=Bar3,feel=Feel.Card,weight=.4f,stop=1,story="第 1 站下車。全台北最齊的碎花"}.At(1.70f,1.30f),
            new Thing{name="一鵝的箱子",model="CrateB",cells=Block(2,2,1),feel=Feel.Card,weight=.7f,stop=2,story="第 2 站下車。宵夜比衣服多"}.At(-2.90f,0.50f),
            new Thing{name="琴盒",model="GuitarCase",cells=Bar3,feel=Feel.Wood,weight=.5f,stop=2,story="第 2 站下車。頂樓可以練琴"}.At(2.20f,1.40f),
            new Thing{name="小熊的大箱",model="CrateC",cells=Block(2,2,2),feel=Feel.Card,weight=.9f,stop=3,story="第 3 站下車。四年都在裡面，最後才搬"}.At(2.20f,0.50f),
        }},
        // ---------------------------------------------------------------- 晚上，新家
        new PackBox{place=Place.Home,owner="大家的禮物",title="樓梯下的畸零櫃",frame="Nook",rule="紫霧怕擠：旁邊一放東西牠就躲，四面都堵住就會噗一聲散掉",w=3,h=3,d=3,wall=Cells(0,0,0,0,0,1,0,0,2,0,1,0,0,1,1,0,1,2,1,0,0,1,0,1,1,0,2),fog=Cells(2,0,2,1,1,0),
            talk=new[]{("狐小紅","「櫃子裡有東西在動……是宿舍的紫霧！牠也想搬家？」"),("熊貓","「牠們怕擠。把大家送的禮物塞滿，牠們就會不見。」")},things=new[]
        {
            new Thing{name="蓬蓬被",model="Puffy",cells=Block(2,2,2),feel=Feel.Soft,weight=.3f,soft=true,story="狐小紅送的。重的東西一壓就扁"}.At(2.20f,0.50f),
            T("新電鍋","Cooker",Block(2,1,2),Feel.Metal,.9f,"一鵝學長送的。蒸宵夜專用，很重").At(-2.10f,0.40f),
            T("竹筍玩偶","Bamboo",Cells(0,0,0,1,0,0,0,1,0),Feel.Soft,.3f,"熊貓送的。他說抱著它就不會想家").At(2.20f,1.30f),
            T("瑜珈墊","Roll",Bar3,Feel.Soft,.4f,"兔子學姊送的。這次說好要鋪開三次以上").At(-1.80f,1.30f),
            T("工具箱","Toolbox",Block(2,1,1),Feel.Metal,.9f,"青蛙又送的。說新家一定有東西要修").At(-3.00f,0.50f),
            T("籃球","HoopBall",One,Feel.Ball,.4f,"體育館的大家都簽了名").At(2.90f,0.40f),
        }},
    };
}
}
