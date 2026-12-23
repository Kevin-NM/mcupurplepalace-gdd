using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;
using C = UnityEngine.Vector3Int;

namespace MingChuan.Level13_Moving
{
internal enum Feel { Soft, Card, Wood, Metal, China, Ball }
/// 一天裡的五個地方。
internal enum Place { Room, Stairs, Yard, Van, Home }

/// 一件家當：名字、一句話的來歷、佔哪幾格（模型姿勢下）、規則與擺在墊子上的位置。
internal sealed class Thing
{
    internal string name, story, model, spill="", say="";
    internal C[] cells;
    internal bool fragile, upright;
    internal bool soft, heavy;           // 軟的站兩格高，被重的壓到變一格
    internal C? pocket;                  // 開口在哪一格；小東西可以塞進去
    internal bool stuff;                 // 塞得進別的東西裡
    internal int heat;                   // 1 熱、-1 冰
    internal int mass=1;                 // 每一格的重量（平衡那一箱用）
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
    internal string Mark => fragile && upright?"易碎・直立":fragile?"易碎":soft?"軟":pocket.HasValue?"有開口":stuff?"塞得進去":heat>0?"熱":heat<0?"冰":stop>0?$"第 {stop} 站":heavy?"重":"";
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
    internal bool queue;                          // 家當一件件滑下來
    internal int balance=-1;                      // 左右最多可以差多少，-1 是不管
    internal bool Gives { get { foreach(var t in things) if(t.keep) return true; return false; } }

    static C[] Block(int a,int b,int c) { var o=new C[a*b*c]; int k=0; for(int x=0;x<a;x++) for(int y=0;y<b;y++) for(int z=0;z<c;z++) o[k++]=new C(x,y,z); return o; }
    static C[] Cells(params int[] v) { var o=new C[v.Length/3]; for(int i=0;i<o.Length;i++) o[i]=new C(v[i*3],v[i*3+1],v[i*3+2]); return o; }
    static Thing T(string name,string model,C[] cells,Feel feel,float weight,string story) => new(){name=name,model=model,cells=cells,feel=feel,weight=weight,story=story,heavy=weight>=.8f};

    /// 俯視圖上代表這件家當的顏色，跟模型的主色一致。
    static readonly Dictionary<string,Color> Tints=new()
    {
        ["Noodle"]=new(.93f,.32f,.22f), ["Cooker"]=new(.30f,.72f,.56f), ["Roll"]=new(.72f,.56f,.90f), ["GooseToy"]=new(.97f,.96f,.92f), ["TextBooks"]=new(.22f,.42f,.78f), ["Pillow"]=new(.62f,.80f,.98f),
        ["Guitar"]=new(.66f,.36f,.22f), ["DeskLamp"]=new(1f,.82f,.28f), ["Phones"]=new(.98f,.62f,.58f), ["FoxToy"]=new(.96f,.55f,.22f), ["BoxFan"]=new(.56f,.88f,.76f), ["Amp"]=new(.66f,.20f,.26f), ["Mug"]=new(1f,.92f,.78f),
        ["Suitcase"]=new(.18f,.56f,.64f), ["QuiltBag"]=new(.98f,.90f,.70f), ["Stool"]=new(.92f,.50f,.46f), ["Longboard"]=new(.99f,.62f,.28f), ["DinoToy"]=new(.46f,.80f,.48f), ["SnakeToy"]=new(.78f,.68f,.95f), ["FishBowl"]=new(.62f,.88f,1f), ["Cactus"]=new(.26f,.60f,.36f), ["HoopBall"]=new(.90f,.44f,.18f),
        ["Puffy"]=new(.99f,.76f,.84f), ["Sewing"]=new(.20f,.30f,.38f), ["Bunny"]=new(.98f,.94f,.90f), ["Fabric"]=new(.36f,.62f,.86f), ["Buttons"]=new(.96f,.72f,.22f), ["Yarn"]=new(.90f,.36f,.44f),
        ["Boots"]=new(.98f,.80f,.18f), ["Socks"]=new(.36f,.74f,.92f),
        ["Steamer"]=new(.90f,.72f,.44f), ["ClayPot"]=new(.62f,.38f,.28f), ["Bamboo"]=new(.52f,.78f,.36f), ["RollingPin"]=new(.84f,.62f,.40f), ["Chili"]=new(.88f,.20f,.14f), ["PandaPillow"]=new(.94f,.94f,.94f), ["TeaTray"]=new(.46f,.28f,.18f),
        ["Dumbbell"]=new(.30f,.32f,.40f), ["Kettlebell"]=new(.90f,.40f,.24f), ["SwimRing"]=new(.98f,.60f,.66f), ["Fins"]=new(.12f,.64f,.72f), ["WaterJug"]=new(.52f,.80f,.98f), ["Trophy"]=new(.98f,.80f,.28f), ["Esky"]=new(.24f,.52f,.88f), ["Paddle"]=new(.90f,.66f,.38f),
        ["Oden"]=new(.86f,.34f,.20f), ["Kettle"]=new(.92f,.52f,.36f), ["Melon"]=new(.28f,.66f,.32f), ["IcePops"]=new(.58f,.86f,.98f), ["Bento"]=new(.72f,.26f,.30f), ["Baguette"]=new(.92f,.72f,.42f), ["PicnicMat"]=new(.96f,.52f,.50f),
        ["Backpack"]=new(.26f,.46f,.72f),
        ["CrateA"]=new(.98f,.60f,.72f), ["Swatches"]=new(.98f,.70f,.80f), ["CrateB"]=new(.98f,.70f,.24f), ["GuitarCase"]=new(.90f,.58f,.16f), ["FanBox"]=new(1f,.80f,.42f), ["CrateC"]=new(.42f,.76f,.46f), ["Rug"]=new(.34f,.66f,.42f), ["LampBox"]=new(.58f,.84f,.52f),
        ["Slippers"]=new(.50f,.66f,.94f), ["ShoeBox"]=new(.94f,.56f,.38f), ["Umbrella"]=new(.86f,.28f,.34f), ["Clock"]=new(.98f,.96f,.90f), ["Toolbox"]=new(.84f,.22f,.20f)
    };

    /// 每一箱都用 PackSolver 證明過有解（tools/moving_proof）。
    internal static PackBox[] All()
    {
        var all=Make();
        foreach(var b in all) foreach(var t in b.things) t.tint=Tints.TryGetValue(t.model,out var c)?c:Color.gray;
        return all;
    }

    static readonly C[] Bar3=Cells(0,0,0,0,1,0,0,2,0), Bar4=Cells(0,0,0,0,1,0,0,2,0,0,3,0), Tall2=Cells(0,0,0,0,1,0), One=Cells(0,0,0);

    static PackBox[] Make() => new[]
    {
        // ---------------------------------------------------------------- 早上，312 寢室
        new PackBox{place=Place.Room,owner="一鵝學長",title="一鵝學長的宵夜箱",slip=new[]{"寄件：一鵝學長","內容：宵夜與枕頭","備註：鵝不是本人"},rule="點墊子上的家當拿起來，放進紙箱裡",w=3,h=2,d=3,
            talk=new[]{("一鵝學長","「四年的宵夜，都在這裡了。先從我的開始吧，呱。」")},bye="一鵝學長：「呱，宵夜就拜託你們了。」",things=new[]
        {
            T("泡麵箱","Noodle",Block(2,1,2),Feel.Card,.7f,"宵夜的主食。原本有 24 碗，現在很輕").At(2.20f,0.50f),
            T("小電鍋","Cooker",Block(2,1,2),Feel.Metal,.9f,"蒸過全寢的饅頭，也燒過一次保險絲").At(-2.00f,0.40f),
            T("瑜珈墊","Roll",Bar3,Feel.Soft,.4f,"買了一年，只鋪開過兩次").At(-1.60f,1.30f),
            T("鵝玩偶","GooseToy",Cells(0,0,0,1,0,0,0,1,0),Feel.Soft,.3f,"別問，問就是本人").At(2.20f,1.30f),
            T("課本疊","TextBooks",Block(1,1,2),Feel.Card,.8f,"微積分是跟學姊買的二手，筆記比課本多").At(2.90f,0.50f),
            T("枕頭","Pillow",Block(2,1,1),Feel.Soft,.3f,"早八的好朋友，角落有口水印").At(-2.90f,0.40f),
        }},
        new PackBox{place=Place.Room,owner="兔子學姊",title="兔子學姊的裁縫箱",slip=new[]{"寄件：兔子學姊","內容：蓬蓬的東西","備註：會自己彈起來"},rule="軟的東西會蓬起來：拿重的壓在上面，就會扁成一格",w=3,h=2,d=3,
            talk=new[]{("兔子學姊","「蓬蓬被佔好大的位子……拿裁縫車壓一下，它就乖了。」")},bye="兔子學姊：「畢業製作的線頭，記得幫我掃乾淨喔。」",things=new[]
        {
            new Thing{name="蓬蓬被",model="Puffy",cells=Block(2,2,2),feel=Feel.Soft,weight=.3f,soft=true,story="自己縫的，裡面塞滿太陽。重的東西一壓就扁"}.At(2.20f,0.50f),
            T("裁縫車","Sewing",Cells(0,0,0,1,0,0,2,0,0,2,1,0),Feel.Metal,.9f,"踩壞兩個踏板，做出四套畢業服。很重").At(-2.30f,0.50f),
            T("兔兔抱枕","Bunny",Cells(0,0,0,1,0,0,0,1,0),Feel.Soft,.3f,"耳朵一長一短，是第一件作品").At(2.20f,1.30f),
            T("布捲","Fabric",Bar3,Feel.Soft,.5f,"永樂市場搬回來的，還剩兩碼半").At(-1.60f,1.40f),
            T("鈕扣盒","Buttons",One,Feel.Metal,.4f,"裡面有一顆永遠找不到另一半").At(1.50f,0.50f),
            T("毛線籃","Yarn",Block(2,1,1),Feel.Soft,.3f,"圍巾織到一半，冬天已經過了").At(-2.20f,-0.10f),
        }},
        new PackBox{place=Place.Room,owner="狐小紅",title="狐小紅的四個和弦",slip=new[]{"寄件：狐小紅","內容：四個和弦","備註：熱可可勿倒"},rule="小東西可以塞進開口裡；易碎品的上面不能壓東西",w=4,h=2,d=3,
            talk=new[]{("狐小紅","「襪子塞進雨靴裡，就不佔位子了！馬克杯別壓到喔。」")},bye="狐小紅：「到家我彈一首給你聽！」",things=new[]
        {
            T("烏克麗麗","Guitar",Bar4,Feel.Wood,.5f,"會彈四個和弦，剛好夠唱一首歌").At(-1.50f,1.30f),
            T("檯燈","DeskLamp",Cells(0,0,0,0,1,0,0,2,0,1,2,0),Feel.Metal,.6f,"陪她畫圖到凌晨四點").At(2.20f,1.20f),
            T("耳罩耳機","Phones",Cells(0,0,0,0,1,0,1,1,0,2,1,0,2,0,0),Feel.Soft,.4f,"戴上之後，室友就不存在了").At(-2.10f,-0.10f),
            T("狐狸玩偶","FoxToy",Cells(0,0,0,1,0,0,2,0,0,1,1,0),Feel.Soft,.3f,"永遠張開手臂，等一個擁抱").At(-2.20f,0.60f),
            T("箱型扇","BoxFan",Block(2,2,1),Feel.Metal,.7f,"六月宿舍的救命恩人").At(2.30f,0.50f),
            new Thing{name="雨靴",model="Boots",cells=Tall2,feel=Feel.Ball,weight=.4f,pocket=new C(0,1,0),story="銘傳的雨季專用。開口朝上時，裡面塞得下小東西"}.At(1.60f,0.40f),
            new Thing{name="襪子球",model="Socks",cells=One,feel=Feel.Soft,weight=.1f,stuff=true,story="洗好了，但永遠是單數。塞得進有開口的東西裡"}.At(3.00f,0.50f),
            new Thing{name="馬克杯",model="Mug",cells=One,feel=Feel.China,weight=.3f,fragile=true,story="易碎！熱可可還沒喝完"}.At(2.10f,-0.10f),
        }},
        // ---------------------------------------------------------------- 中午，樓梯間
        new PackBox{place=Place.Stairs,owner="熊貓",title="熊貓的廚房滑梯",slip=new[]{"寄件：熊貓","內容：四樓的廚房","備註：辣，小心"},rule="家當從滑梯一件件下來。身邊放滿三件就會停，慢慢來",w=4,h=2,d=2,queue=true,
            talk=new[]{("熊貓","「電梯壞了，所以我做了滑梯。東西會自己下來，你接著裝就好。」")},bye="熊貓：「滑梯送給學弟妹，他們會用得比我好。」",things=new[]
        {
            T("蒸籠","Steamer",Block(2,1,2),Feel.Wood,.6f,"星期三晚上整層樓都是包子味").At(-2.10f,0.40f),
            T("擀麵棍","RollingPin",Bar3,Feel.Wood,.5f,"擀皮、防身、指揮交通").At(2.20f,1.20f),
            T("辣椒醬","Chili",One,Feel.China,.3f,"自己醃的。室友說那是武器").At(1.50f,0.40f),
            T("竹筍玩偶","Bamboo",Cells(0,0,0,1,0,0,0,1,0),Feel.Soft,.3f,"抱著睡，早上會少一口").At(2.20f,0.50f),
            T("熊貓枕","PandaPillow",Block(2,1,1),Feel.Soft,.3f,"黑眼圈是印上去的，他自己的不是").At(2.20f,-0.10f),
            T("茶盤","TeaTray",Block(2,1,1),Feel.Wood,.6f,"期末考前，全寢在這裡冷靜過").At(-3.00f,0.40f),
            T("小砂鍋","ClayPot",One,Feel.China,.5f,"煮過三百次泡麵，每次都說是養生").At(2.90f,0.40f),
        }},
        new PackBox{place=Place.Stairs,owner="青蛙",title="青蛙的扁擔箱",slip=new[]{"寄件：青蛙","內容：校隊四年","備註：左右要一樣重"},rule="要挑下樓，左右得一樣重：看扁擔往哪邊沉",w=4,h=2,d=3,balance=2,
            talk=new[]{("青蛙","「我來挑！可是兩邊不一樣重，我會在樓梯上轉圈圈……」")},bye="青蛙：「嘿咻、嘿咻！三層樓，一顆都沒掉！」",things=new[]
        {
            new Thing{name="啞鈴",model="Dumbbell",cells=Block(2,1,1),feel=Feel.Metal,weight=1,mass=3,heavy=true,story="買來那天很興奮，之後拿來擋門"}.At(-2.20f,0.00f),
            new Thing{name="壺鈴",model="Kettlebell",cells=One,feel=Feel.Metal,weight=1,mass=5,heavy=true,story="小小一顆，重得像期末報告"}.At(-2.90f,0.40f),
            new Thing{name="游泳圈",model="SwimRing",cells=Block(2,1,2),feel=Feel.Ball,weight=.2f,mass=1,story="校隊隊長也需要休息的時候"}.At(2.20f,0.50f),
            new Thing{name="蛙鞋",model="Fins",cells=Bar3,feel=Feel.Ball,weight=.3f,mass=1,story="不是他的腳，是裝備"}.At(1.70f,1.30f),
            new Thing{name="桶裝水",model="WaterJug",cells=Tall2,feel=Feel.Ball,weight=.9f,mass=3,heavy=true,story="一天一桶，跑廁所也算訓練"}.At(-1.50f,0.50f),
            new Thing{name="獎盃",model="Trophy",cells=Tall2,feel=Feel.China,weight=.5f,mass=2,fragile=true,story="易碎！大專盃第四名，第四名也有獎盃"}.At(1.50f,0.50f),
            new Thing{name="冰桶",model="Esky",cells=Block(2,2,1),feel=Feel.Ball,weight=.4f,mass=1,story="比賽完大家的飲料都在這裡"}.At(-2.20f,0.60f),
            new Thing{name="划槳",model="Paddle",cells=Bar4,feel=Feel.Wood,weight=.4f,mass=1,story="龍舟隊借的，借了三年"}.At(2.20f,1.50f),
        }},
        // ---------------------------------------------------------------- 下午，宿舍前庭
        new PackBox{place=Place.Yard,owner="大家",title="中場休息：野餐保溫袋",frame="Cooler",slip=new[]{"寄件：312 室","內容：午餐","備註：路上不准偷吃"},rule="熱的和冰的不能貼在一起，中間隔一件別的東西",w=3,h=2,d=3,
            talk=new[]{("狐小紅","「先吃飯！吃剩的帶去新家。」"),("熊貓","「湯是熱的，冰棒是冰的，千萬別讓它們見面。」")},bye="兔子學姊：「剩下的，晚上在新家接著吃。」",things=new[]
        {
            new Thing{name="關東煮",model="Oden",cells=Block(2,1,2),feel=Feel.Metal,weight=.8f,heavy=true,heat=1,story="還在冒煙。蘿蔔已經被一鵝吃掉了"}.At(-2.20f,0.40f),
            new Thing{name="熱茶壺",model="Kettle",cells=Tall2,feel=Feel.Metal,weight=.5f,heat=1,story="熱的。熊貓說喝茶才有精神搬"}.At(2.90f,0.50f),
            new Thing{name="冰西瓜",model="Melon",cells=Block(2,1,1),feel=Feel.Ball,weight=.7f,heat=-1,story="冰的。青蛙在水桶裡鎮了一個早上"}.At(2.20f,-0.20f),
            new Thing{name="冰棒盒",model="IcePops",cells=Block(1,1,2),feel=Feel.Card,weight=.3f,heat=-1,story="冰的。紅豆的只剩一支，先搶先贏"}.At(-2.90f,0.50f),
            T("便當塔","Bento",Tall2,Feel.Wood,.5f,"三層：飯、菜、還有一張加油紙條").At(1.50f,0.50f),
            T("法國麵包","Baguette",Bar3,Feel.Soft,.2f,"剛好隔開熱的和冰的，也剛好打得到人").At(2.20f,1.40f),
            T("野餐墊","PicnicMat",Block(2,1,1),Feel.Soft,.3f,"紅白格子，坐過四屆畢業生").At(2.20f,0.40f),
        }},
        new PackBox{place=Place.Yard,owner="小熊",title="小熊的四年",slip=new[]{"寄件：小熊　312 室","內容：四年的宿舍","備註：貓不寄，留守"},rule="裝不下全部：從有愛心的三件裡，挑一件放進送人籃",w=4,h=3,d=3,cat=Cells(0,0,2,1,0,2),
            talk=new[]{("宿貓","「喵。」（牠決定睡在箱子裡，壓到牠會生氣）"),("狐小紅","「有愛心的那三件，挑一件送給學弟妹吧。慢慢想。」")},bye="小熊把 312 室的鑰匙，放回了舍監的桌上。",things=new[]
        {
            T("行李箱","Suitcase",Block(2,3,1),Feel.Metal,.9f,"貼紙是在海關打工時收集的").At(-3.10f,0.40f),
            T("棉被袋","QuiltBag",Block(2,1,2),Feel.Soft,.5f,"冬天的棉被，抱起來還有太陽的味道").At(2.20f,0.40f),
            T("木板凳","Stool",Cells(0,0,0,0,1,0,1,1,0,2,1,0,2,0,0),Feel.Wood,.8f,"泡麵桌、曬衣架、守夜時的寶座").At(-1.90f,-0.40f),
            new Thing{name="長板",model="Longboard",cells=Bar4,feel=Feel.Wood,weight=.6f,keep=true,story="捨不得♥　桃園校區的坡，下去容易上來難"}.At(-1.60f,1.60f),
            new Thing{name="恐龍玩偶",model="DinoToy",cells=Cells(0,0,1,0,0,0,1,0,0,1,1,0),feel=Feel.Soft,weight=.3f,keep=true,story="捨不得♥　大一第一個晚上，是牠陪著睡的"}.At(-2.20f,0.40f),
            new Thing{name="小蛇玩偶",model="SnakeToy",cells=Cells(0,0,0,1,0,0,1,1,0,2,1,0),feel=Feel.Soft,weight=.3f,keep=true,story="捨不得♥　夜市套圈圈套中的，套了三百塊"}.At(2.20f,-0.40f),
            T("書包","Backpack",Block(2,2,1),Feel.Soft,.5f,"背過四年的講義，側袋還有學餐發票").At(2.20f,1.20f),
            new Thing{name="金魚缸",model="FishBowl",cells=One,feel=Feel.China,weight=.4f,fragile=true,upright=true,spill="水會灑出來",story="易碎又要直立！裡面是室友阿金"}.At(-1.50f,0.50f),
            new Thing{name="仙人掌",model="Cactus",cells=One,feel=Feel.China,weight=.3f,fragile=true,upright=true,spill="土會倒出來",story="易碎又要直立！三個月澆一次水就好"}.At(1.50f,0.40f),
            T("籃球","HoopBall",One,Feel.Ball,.4f,"從體育館撿回來的，至今沒人來認領").At(2.90f,0.40f),
        }},
        // ---------------------------------------------------------------- 傍晚，貨車車廂
        new PackBox{place=Place.Van,owner="貨車",title="三站的貨車",frame="Van",rule="先下車的，前面和上面不能被晚下車的擋住。車門在這一側",w=4,h=2,d=4,
            talk=new[]{("一鵝學長","「第一站兔子的工作室，第二站我和小紅的租屋，最後是你的新家。」"),("一鵝學長","「擋在前面就搬不出來了，照順序放，呱。」")},bye="一鵝學長：「上車！安全帶也要裝滿。」",things=new[]
        {
            new Thing{name="兔子的箱子",model="CrateA",cells=Block(2,1,2),feel=Feel.Card,weight=.6f,stop=1,story="第 1 站下車。工作室在巷子口，門很小"}.At(-2.30f,0.40f),
            new Thing{name="布樣筒",model="Swatches",cells=Bar3,feel=Feel.Card,weight=.4f,stop=1,story="第 1 站下車。全台北最齊的碎花"}.At(1.80f,1.40f),
            new Thing{name="一鵝的箱子",model="CrateB",cells=Block(2,2,1),feel=Feel.Card,weight=.7f,stop=2,story="第 2 站下車。宵夜比衣服多"}.At(3.00f,0.50f),
            new Thing{name="琴盒",model="GuitarCase",cells=Bar3,feel=Feel.Wood,weight=.5f,stop=2,story="第 2 站下車。頂樓可以練琴"}.At(-1.60f,1.30f),
            new Thing{name="電扇箱",model="FanBox",cells=Tall2,feel=Feel.Card,weight=.5f,stop=2,story="第 2 站下車。頂樓很熱，會用到的"}.At(-3.00f,0.60f),
            new Thing{name="小熊的大箱",model="CrateC",cells=Block(2,2,2),feel=Feel.Card,weight=.9f,stop=3,story="第 3 站下車。四年都在裡面，最後才搬"}.At(2.10f,0.50f),
            new Thing{name="捲地毯",model="Rug",cells=Bar4,feel=Feel.Soft,weight=.6f,stop=3,story="第 3 站下車。大家合送的入厝禮物"}.At(2.30f,1.60f),
            new Thing{name="檯燈箱",model="LampBox",cells=Block(1,1,2),feel=Feel.Card,weight=.4f,stop=3,story="第 3 站下車。新家的第一盞燈"}.At(-1.60f,0.40f),
        }},
        // ---------------------------------------------------------------- 晚上，新家
        new PackBox{place=Place.Home,owner="新家",title="玄關的鞋櫃",frame="Shelf",rule="紫霧偷偷跟來了：旁邊一放東西牠就躲，四面都堵住就會散掉",w=3,h=2,d=2,fog=Cells(1,0,0),
            talk=new[]{("狐小紅","「鞋櫃裡有東西在動……是宿舍的紫霧！牠也想搬家？」"),("熊貓","「牠怕擠。把四周塞滿，牠就會噗一聲不見。」")},bye="噗！鞋櫃裡的紫霧變成了一小朵白煙。",things=new[]
        {
            T("鞋盒","ShoeBox",Block(2,1,2),Feel.Card,.6f,"面試用的皮鞋，還沒有穿出門過").At(2.20f,0.50f),
            T("室內拖","Slippers",Block(2,1,1),Feel.Soft,.2f,"一人一雙，多的那雙給朋友").At(-2.20f,0.40f),
            T("雨傘","Umbrella",Bar3,Feel.Wood,.4f,"借給過三個人，三次都有還").At(2.20f,1.30f),
            T("腳踏墊","PicnicMat",Block(2,1,1),Feel.Soft,.3f,"中午的野餐墊，洗一洗就升格了").At(-2.20f,1.00f),
            T("時鐘","Clock",One,Feel.China,.3f,"慢五分鐘，所以永遠來得及").At(-1.50f,0.40f),
        }},
        new PackBox{place=Place.Home,owner="大家的禮物",title="樓梯下的畸零櫃",frame="Nook",rule="形狀奇怪的櫃子，兩團紫霧。今天學會的全部用上",w=3,h=3,d=3,wall=Cells(0,0,0,0,0,1,0,0,2,0,1,0,0,1,1,0,1,2,1,0,0,1,0,1,1,0,2),fog=Cells(2,0,2,1,1,0),
            talk=new[]{("大家","「入厝快樂！這些都是送你的。」"),("一鵝學長","「最後兩團霧躲在櫃子裡。裝滿它，今天就搬完了，呱！」")},bye="",things=new[]
        {
            new Thing{name="蓬蓬被",model="Puffy",cells=Block(2,2,2),feel=Feel.Soft,weight=.3f,soft=true,story="兔子學姊送的。重的東西一壓就扁"}.At(-2.20f,0.50f),
            new Thing{name="熱電鍋",model="Cooker",cells=Block(2,1,2),feel=Feel.Metal,weight=.9f,heavy=true,heat=1,story="一鵝學長送的。湯圓剛煮好，很燙，很重"}.At(2.20f,0.30f),
            new Thing{name="冰西瓜",model="Melon",cells=Block(2,1,1),feel=Feel.Ball,weight=.7f,heat=-1,story="青蛙送的。冰的，別靠近電鍋"}.At(-2.20f,-0.30f),
            new Thing{name="雨靴",model="Boots",cells=Tall2,feel=Feel.Ball,weight=.4f,pocket=new C(0,1,0),story="狐小紅送的。開口朝上時，裡面塞得下小東西"}.At(-1.90f,1.30f),
            new Thing{name="襪子球",model="Socks",cells=One,feel=Feel.Soft,weight=.1f,stuff=true,story="狐小紅送的。這次是雙數"}.At(-1.50f,0.40f),
            T("茶盤","TeaTray",Block(2,1,1),Feel.Wood,.6f,"熊貓送的。累了就坐下來喝一杯").At(2.20f,1.10f),
            T("工具箱","Toolbox",Block(2,1,1),Feel.Metal,.9f,"青蛙送的。說新家一定有東西要修。很重").At(3.10f,0.40f),
            T("小音箱","Amp",One,Feel.Wood,.7f,"狐小紅送的。隔壁鄰居請多包涵").At(-2.90f,0.50f),
            T("籃球","HoopBall",One,Feel.Ball,.4f,"體育館的大家都簽了名").At(1.50f,0.50f),
        }},
    };
}
}
