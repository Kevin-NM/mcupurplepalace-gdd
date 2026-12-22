using UnityEngine;
using V = UnityEngine.Vector3;
using C = UnityEngine.Vector3Int;

namespace MingChuan.Level13_Moving
{
internal enum Feel { Soft, Card, Wood, Metal, China, Ball }

/// 一件家當：名字、一句話的來歷、佔哪幾格（模型姿勢下）、規則與擺在墊子上的位置。
internal sealed class Thing
{
    internal string name, story, model, spill="";
    internal C[] cells;
    internal bool fragile, upright;
    internal Feel feel;
    internal float weight=.5f;
    internal Color tint=Color.white;
    internal Vector2 home;
    internal Quaternion pose=Quaternion.identity;
    internal Thing At(float x,float z) { home=new Vector2(x,z); return this; }
    internal Thing Rot(float x,float y,float z) { pose=Quaternion.Euler(x,y,z); return this; }
}

/// 一箱：是誰的、多大、有哪些家當、宿貓睡在哪。
internal sealed class PackBox
{
    internal string owner, title, rule;
    internal string[] slip;
    internal int w, h, d;
    internal Thing[] things;
    internal C[] cat=System.Array.Empty<C>();

    static C[] Block(int a,int b,int c) { var o=new C[a*b*c]; int k=0; for(int x=0;x<a;x++) for(int y=0;y<b;y++) for(int z=0;z<c;z++) o[k++]=new C(x,y,z); return o; }
    static C[] Cells(params int[] v) { var o=new C[v.Length/3]; for(int i=0;i<o.Length;i++) o[i]=new C(v[i*3],v[i*3+1],v[i*3+2]); return o; }
    /// 俯視圖上代表這件家當的顏色，跟模型的主色一致。
    static Color Tint(string model) => model switch
    {
        "Noodle" => new Color(.93f,.32f,.22f),
        "Cooker" => new Color(.30f,.72f,.56f),
        "Roll" => new Color(.72f,.56f,.90f),
        "GooseToy" => new Color(.97f,.96f,.92f),
        "TextBooks" => new Color(.22f,.42f,.78f),
        "Pillow" => new Color(.62f,.80f,.98f),
        "Guitar" => new Color(.66f,.36f,.22f),
        "DeskLamp" => new Color(1f,.82f,.28f),
        "Phones" => new Color(.98f,.62f,.58f),
        "FoxToy" => new Color(.96f,.55f,.22f),
        "BoxFan" => new Color(.56f,.88f,.76f),
        "Amp" => new Color(.66f,.20f,.26f),
        "Mug" => new Color(1f,.92f,.78f),
        "Suitcase" => new Color(.18f,.56f,.64f),
        "QuiltBag" => new Color(.98f,.90f,.70f),
        "Stool" => new Color(.92f,.50f,.46f),
        "Longboard" => new Color(.99f,.62f,.28f),
        "DinoToy" => new Color(.46f,.80f,.48f),
        "SnakeToy" => new Color(.78f,.68f,.95f),
        "FishBowl" => new Color(.62f,.88f,1f),
        "Cactus" => new Color(.26f,.60f,.36f),
        "HoopBall" => new Color(.90f,.44f,.18f),
        _ => Color.gray
    };
    static Thing T(string name,string model,C[] cells,Feel feel,float weight,string story) => new(){name=name,model=model,cells=cells,feel=feel,weight=weight,story=story};

    /// 三箱都用 PackSolver 驗證過有解，而且只靠水平旋轉（不翻倒）一定裝不完。
    internal static PackBox[] All()
    {
        var all=Make();
        foreach(var b in all) foreach(var t in b.things) t.tint=Tint(t.model);
        return all;
    }

    static PackBox[] Make() => new[]
    {
        new PackBox{owner="一鵝學長",title="一鵝學長的紙箱",slip=new[]{"寄件：一鵝學長","內容：宵夜與枕頭","備註：鵝不是本人"},rule="點墊子上的家當拿起來，放進紙箱裡",w=3,h=2,d=3,things=new[]
        {
            T("泡麵箱","Noodle",Block(2,1,2),Feel.Card,.7f,"宵夜的主食。原本有 24 碗，現在很輕").At(-2.95f,.60f),
            T("小電鍋","Cooker",Block(2,1,2),Feel.Metal,.9f,"蒸過全寢的饅頭，也燒過一次保險絲").At(-1.95f,.62f),
            T("瑜珈墊","Roll",Cells(0,0,0,0,1,0,0,2,0),Feel.Soft,.4f,"買了一年，只鋪開過兩次").At(-2.35f,-.55f),
            T("鵝玩偶","GooseToy",Cells(0,0,0,1,0,0,0,1,0),Feel.Soft,.3f,"別問，問就是本人").At(2.95f,.62f).Rot(0,0,0),
            T("課本疊","TextBooks",Block(1,1,2),Feel.Card,.8f,"微積分是跟學姊買的二手，筆記比課本多").At(1.90f,.62f),
            T("枕頭","Pillow",Block(2,1,1),Feel.Soft,.3f,"早八的好朋友，角落有口水印").At(2.35f,-.55f),
        }},
        new PackBox{owner="狐小紅",title="狐小紅的紙箱",slip=new[]{"寄件：狐小紅","內容：四個和弦","備註：熱可可勿倒"},rule="新規則：易碎品的上面，不能壓東西",w=4,h=2,d=3,things=new[]
        {
            T("烏克麗麗","Guitar",Cells(0,0,0,0,1,0,0,2,0,0,3,0),Feel.Wood,.5f,"會彈四個和弦，剛好夠唱一首歌").At(-2.05f,.85f),
            T("檯燈","DeskLamp",Cells(0,0,0,0,1,0,0,2,0,1,2,0),Feel.Metal,.6f,"陪她畫圖到凌晨四點").At(-3.00f,.70f),
            T("耳罩耳機","Phones",Cells(0,0,0,0,1,0,1,1,0,2,1,0,2,0,0),Feel.Soft,.4f,"戴上之後，室友就不存在了").At(-2.45f,-.45f),
            T("狐狸玩偶","FoxToy",Cells(0,0,0,1,0,0,2,0,0,1,1,0),Feel.Soft,.3f,"永遠張開手臂，等一個擁抱").At(2.45f,-.45f),
            T("箱型扇","BoxFan",Block(2,2,1),Feel.Metal,.8f,"六月宿舍的救命恩人").At(2.95f,.80f),
            T("小音箱","Amp",Cells(0,0,0),Feel.Wood,.7f,"十瓦，但隔壁寢說像一百瓦").At(1.75f,.85f),
            new Thing{name="馬克杯",model="Mug",cells=Cells(0,0,0),feel=Feel.China,weight=.3f,fragile=true,story="易碎！熱可可還沒喝完"}.At(2.45f,-1.10f),
        }},
        new PackBox{owner="小熊",title="小熊的紙箱",slip=new[]{"寄件：小熊　312 室","內容：四年的宿舍","備註：貓不寄，留守"},rule="宿貓睡在箱子裡：不能壓到牠，但可以幫牠搭屋頂",w=4,h=3,d=3,cat=Cells(0,0,2,1,0,2),things=new[]
        {
            T("行李箱","Suitcase",Block(2,3,1),Feel.Metal,.9f,"貼紙是在海關打工時收集的").At(-1.98f,.95f),
            T("棉被袋","QuiltBag",Block(2,1,2),Feel.Soft,.5f,"冬天的棉被，抱起來還有太陽的味道").At(-2.98f,.75f),
            T("木板凳","Stool",Cells(0,0,0,0,1,0,1,1,0,2,1,0,2,0,0),Feel.Wood,.8f,"泡麵桌、曬衣架、守夜時的寶座").At(-2.45f,-.45f),
            T("長板","Longboard",Cells(0,0,0,0,1,0,0,2,0,0,3,0),Feel.Wood,.6f,"桃園校區的坡，下去容易上來難").At(1.60f,1.10f),
            T("恐龍玩偶","DinoToy",Cells(0,0,1,0,0,0,1,0,0,1,1,0),Feel.Soft,.3f,"尾巴會往旁邊翹，每次都要想一下怎麼收").At(2.60f,.75f),
            T("小蛇玩偶","SnakeToy",Cells(0,0,0,1,0,0,1,1,0,2,1,0),Feel.Soft,.3f,"夜市套圈圈套中的，套了三百塊").At(2.45f,-.35f),
            new Thing{name="金魚缸",model="FishBowl",cells=Cells(0,0,0),feel=Feel.China,weight=.4f,fragile=true,upright=true,spill="水會灑出來",story="易碎又要直立！裡面是室友阿金"}.At(1.75f,-1.05f),
            new Thing{name="仙人掌",model="Cactus",cells=Cells(0,0,0),feel=Feel.China,weight=.3f,fragile=true,upright=true,spill="土會倒出來",story="易碎又要直立！三個月澆一次水就好"}.At(2.45f,-1.10f),
            T("籃球","HoopBall",Cells(0,0,0),Feel.Ball,.4f,"從體育館撿回來的，至今沒人來認領").At(3.10f,-1.05f),
        }},
    };
}
}
