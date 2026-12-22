using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using C = UnityEngine.Vector3Int;

namespace MingChuan.Level13_Moving
{
/// 搬家日的介面：左上角箱子進度、左下角轉向按鍵、右上角逐層俯視圖，箱子卡下面是這件家當的小卡，
/// 還有跟著家當走的落點標籤。中間留給紙箱。
internal sealed class PackHud : MonoBehaviour
{
    internal static readonly Color Paper=new(1,.97f,.90f,.97f), Ink=new(.24f,.16f,.14f), Soft=new(.52f,.42f,.36f), Orange=new(.90f,.42f,.10f), Leaf=new(.10f,.56f,.27f), Red=new(.82f,.16f,.14f), Kraft=new(.86f,.72f,.52f), Hole=new(.74f,.58f,.40f);
    internal StageHud hud;
    Image boxCard, pad, map, thingCard, bubble, bubbleIcon, titlePlate, titleEdge;
    TMP_Text boxHead, boxName, boxLeft, bubbleText, thingName, thingStory, thingMark, titleText, titleBody, mapHead, padHead;
    readonly Image[] keys=new Image[6], keyIcons=new Image[6];
    readonly float[] keyPop=new float[6];
    readonly List<Image> cells=new(); readonly List<TMP_Text> layerNames=new();
    static readonly string[] KeyNames={"Q","W","E","A","S","D"};
    internal readonly List<(string name,TMP_Text text,RectTransform plate)> boxes=new();
    const float PopY=226;
    Image popEdge, popPlate; TMP_Text popText; float popAge=9, popLife=1;
    float titleAge=9, titleLife=1, age, countPop;
    bool playing;

    internal void Build(string controls)
    {
        hud=gameObject.AddComponent<StageHud>();
        hud.Build(new Color(.99f,.95f,.86f,.97f),Ink,controls);
        hud.shoutHeight=150;
        var R=transform; var mid=Vector2.one*.5f;
        // 操作說明墊一條深色底，壓在淺色的地上也看得清楚
        var strip=hud.Picture("LibCard",R,new(.5f,0),new(0,20),new(690,25),new Color(.20f,.12f,.10f,.62f)); strip.transform.SetSiblingIndex(1);
        // 左上：第幾箱、誰的、還剩幾件
        boxCard=hud.Picture("LibCard",R,new(0,1),new(140,-62),new(256,100),Paper);
        boxHead=hud.Text("",boxCard.transform,new(.5f,1),new(0,-18),new(228,18),13,Soft);
        boxName=hud.Text("",boxCard.transform,mid,new(0,3),new(228,32),24,Ink); boxName.fontStyle=FontStyles.Bold;
        boxLeft=hud.Text("",boxCard.transform,new(.5f,0),new(0,20),new(228,22),16,Orange); boxLeft.fontStyle=FontStyles.Bold;
        // 左下：三軸轉向
        pad=hud.Picture("LibCard",R,new(0,0),new(108,114),new(192,152),Paper);
        padHead=hud.Text("轉動手上的家當",pad.transform,new(.5f,1),new(0,-15),new(172,18),13,Soft);
        for(int i=0;i<6;i++)
        {
            keys[i]=hud.Picture("LibCard",pad.transform,mid,new((i%3-1)*58,14-(i/3)*58),new(52,52),Orange);
            keyIcons[i]=hud.Picture("LibTurn"+KeyNames[i],keys[i].transform,mid,new(5,-5),new(30,30),Color.white);
            var t=hud.Text(KeyNames[i],keys[i].transform,mid,new(-13,12),new(18,18),14,Color.white); t.fontStyle=FontStyles.Bold;
        }
        // 右上：每一層從上往下看
        map=hud.Picture("LibCard",R,new(1,1),new(-80,-120),new(136,216),Paper);
        mapHead=hud.Text("俯視圖",map.transform,new(.5f,1),new(0,-15),new(116,18),13,Soft);
        for(int i=0;i<36;i++) cells.Add(hud.Picture("LibCard",map.transform,new(.5f,1),Vector2.zero,new(17,17),Kraft));
        for(int i=0;i<3;i++) layerNames.Add(hud.Text("",map.transform,new(.5f,1),Vector2.zero,new(40,16),12,Ink));
        // 左上第二張：這件家當是誰（放右下會蓋住墊子上的東西）
        thingCard=hud.Picture("LibCard",R,new(0,1),new(140,-164),new(256,92),Paper);
        thingName=hud.Text("",thingCard.transform,new(0,1),new(82,-20),new(136,26),19,Ink,TextAlignmentOptions.Left); thingName.fontStyle=FontStyles.Bold;
        thingMark=hud.Text("",thingCard.transform,new(1,1),new(-54,-20),new(84,20),13,Red,TextAlignmentOptions.Right); thingMark.fontStyle=FontStyles.Bold;
        thingStory=hud.Text("",thingCard.transform,new(.5f,0),new(0,33),new(228,44),14,new Color(.40f,.30f,.25f),TextAlignmentOptions.TopLeft);
        // 跟著家當走的標籤
        bubble=hud.Picture("LibCard",R,mid,Vector2.zero,new(150,34),Leaf);
        bubbleIcon=hud.Picture("LibCheck",bubble.transform,new(0,.5f),new(19,0),new(20,20),Color.white);
        bubbleText=hud.Text("",bubble.transform,mid,new(12,0),new(300,30),17,Color.white); bubbleText.fontStyle=FontStyles.Bold;
        // 彈出的小字卡
        popEdge=hud.Picture("LibCard",R,mid,new(0,PopY),new(200,66),Color.white);
        popPlate=hud.Picture("LibCard",popEdge.transform,mid,Vector2.zero,new(190,56),Orange);
        popText=hud.Text("",popPlate.transform,mid,new(0,1),new(180,50),34,Color.white); popText.fontStyle=FontStyles.Bold; popEdge.gameObject.SetActive(false);
        // 標題卡
        titleEdge=hud.Picture("LibCard",R,new(.5f,1),new(0,-92),new(572,112),Orange);
        titlePlate=hud.Picture("LibCard",R,new(.5f,1),new(0,-92),new(560,100),new Color(1,.97f,.90f,1));
        titleText=hud.Text("",titlePlate.transform,new(.5f,1),new(0,-32),new(520,42),30,Orange); titleText.fontStyle=FontStyles.Bold;
        titleBody=hud.Text("",titlePlate.transform,new(.5f,0),new(0,26),new(520,28),18,Ink);
        foreach(var t in new[]{boxHead,boxName,boxLeft,padHead,mapHead,thingName,thingMark,thingStory,titleText,titleBody}) { t.enableAutoSizing=true; t.fontSizeMax=t.fontSize; t.fontSizeMin=t.fontSize*.6f; t.enableWordWrapping=false; }
        bubbleText.enableWordWrapping=false; thingStory.enableWordWrapping=true;
        void Box(string n,TMP_Text t,Image plate) => boxes.Add((n,t,plate.rectTransform));
        Box("箱號",boxHead,boxCard); Box("箱主",boxName,boxCard); Box("剩餘",boxLeft,boxCard); Box("轉向",padHead,pad); Box("俯視圖",mapHead,map); foreach(var l in layerNames) Box("層",l,map);
        Box("家當",thingName,thingCard); Box("標示",thingMark,thingCard); Box("來歷",thingStory,thingCard); Box("落點",bubbleText,bubble); Box("字卡",popText,popPlate); Box("標題",titleText,titlePlate); Box("標題內文",titleBody,titlePlate);
        Play(false); Bubble(false,false,"",Vector2.zero); Card(null); Show(false);
    }

    void Show(bool on) { titlePlate.gameObject.SetActive(on); titleEdge.gameObject.SetActive(on); }

    /// 封箱與過場時收起操作介面。
    internal void Play(bool on) { playing=on; boxCard.gameObject.SetActive(on); pad.gameObject.SetActive(on); map.gameObject.SetActive(on); if(!on) { Card(null); Bubble(false,false,"",Vector2.zero); } }

    internal void Box(int n,PackBox b,int left)
    {
        boxHead.text=$"T/O 學生宿舍　第 {n}/3 箱"; boxName.text=b.owner; string s=left>0?$"還剩 {left} 件":"全部裝好了！";
        if(boxLeft.text!=s) countPop=1; boxLeft.text=s;
    }

    /// 每一層的俯視圖，方向跟著畫面轉。
    internal void Map(PackGrid g,PackBox b,int quarter,Drop? drop)
    {
        var q=Quaternion.Euler(0,90*quarter,0); bool swap=quarter%2==1; int wide=swap?g.D:g.W, deep=swap?g.W:g.D;
        const float S=19; float block=deep*S+24, y=-30; int k=0;
        map.rectTransform.sizeDelta=new(Mathf.Max(96,wide*S+34),g.H*block+32); map.rectTransform.anchoredPosition=new(-14-map.rectTransform.sizeDelta.x*.5f,-12-map.rectTransform.sizeDelta.y*.5f);
        float blink=.5f+.5f*Mathf.Sin(age*7);
        for(int layer=g.H-1;layer>=0;layer--)
        {
            int slot=g.H-1-layer; layerNames[slot].gameObject.SetActive(true); layerNames[slot].text=$"第 {layer+1} 層"; layerNames[slot].rectTransform.sizeDelta=new(80,16); layerNames[slot].rectTransform.anchoredPosition=new(0,y-6);
            bool here=false; if(drop.HasValue) foreach(var c in drop.Value.cells) here|=c.y==layer;
            layerNames[slot].color=here?(drop.Value.Ok?Leaf:Red):Soft;
            for(int x=0;x<g.W;x++) for(int z=0;z<g.D;z++)
            {
                var c=new C(x,layer,z); int u=g.At(c); var i=cells[k++]; i.gameObject.SetActive(true);
                var p=q*new Vector3(x-(g.W-1)*.5f,0,z-(g.D-1)*.5f);
                i.rectTransform.anchoredPosition=new(p.x*S,y-16-deep*S*.5f+p.z*S);
                var col=u==PackGrid.CatCell?new Color(1,.62f,.24f):u>0?b.things[u-1].tint:g.CatAir(c)?new Color(1,.82f,.60f):Hole; float size=u==0?13:17;
                if(drop.HasValue && System.Array.IndexOf(drop.Value.cells,c)>=0) { col=Color.Lerp(drop.Value.Ok?new Color(.20f,.78f,.38f):new Color(.95f,.25f,.22f),Color.white,.35f*blink); size=17; }
                i.color=col; i.rectTransform.sizeDelta=new(size,size);
            }
            y-=block;
        }
        for(;k<cells.Count;k++) cells[k].gameObject.SetActive(false);
        for(int s=g.H;s<3;s++) { layerNames[s].gameObject.SetActive(false); }
    }

    internal void Card(Thing t)
    {
        thingCard.gameObject.SetActive(t!=null && playing); if(t==null) return;
        thingName.text=t.name; thingStory.text=t.story; thingMark.text=t.upright?"易碎・直立":t.fragile?"易碎":"";
    }

    /// 落點標籤：畫面座標（像素）。
    internal void Bubble(bool on,bool ok,string text,Vector2 screen)
    {
        bubble.gameObject.SetActive(on); if(!on) return;
        bubble.color=ok?Leaf:Red; var icon=hud.Icon(ok?"LibCheck":"LibCross"); if(bubbleIcon.sprite!=icon) bubbleIcon.sprite=icon;
        if(bubbleText.text!=text) bubbleText.text=text;
        float w=bubbleText.GetPreferredValues(text,600,30).x+58; bubble.rectTransform.sizeDelta=new(w,34); bubbleText.rectTransform.sizeDelta=new(w-44,30);
        var size=((RectTransform)transform).rect.size; var p=new Vector2((screen.x/Screen.width-.5f)*size.x,(screen.y/Screen.height-.5f)*size.y+20);
        float side=Mathf.Max(0,size.x*.5f-w*.5f-12); p.x=Mathf.Clamp(p.x,-side,side); p.y=Mathf.Clamp(p.y,-size.y*.5f+110,size.y*.5f-30);
        // 不蓋到左上與右上的卡片
        if(p.y>size.y*.5f-140) p.x=Mathf.Clamp(p.x,-size.x*.5f+280+w*.5f,size.x*.5f-170-w*.5f);
        bubble.rectTransform.anchoredPosition=p;
    }
    internal bool Bubbling => bubble.gameObject.activeSelf;
    internal string BubbleText => bubbleText.text;

    /// 「剛剛好！」之類的短字卡，擺在紙箱上方，不蓋住箱子裡面。
    internal void Pop(string text,Color color,float seconds)
    {
        popText.text=text; popPlate.color=color; float w=popText.GetPreferredValues(text,600,50).x+56;
        popText.rectTransform.sizeDelta=new(w-20,50); popPlate.rectTransform.sizeDelta=new(w,56); popEdge.rectTransform.sizeDelta=new(w+10,66); popAge=0; popLife=seconds; popEdge.gameObject.SetActive(true);
    }

    internal void Title(string head,string body,Color accent,float seconds)
    {
        titleText.text=head; titleText.color=accent; titleEdge.color=accent; titleBody.text=body;
        float w=Mathf.Clamp(Mathf.Max(titleText.GetPreferredValues(head,1200,42).x,titleBody.GetPreferredValues(body,1200,28).x)+80,360,820);
        titlePlate.rectTransform.sizeDelta=new(w,100); titleEdge.rectTransform.sizeDelta=new(w+12,112); titleText.rectTransform.sizeDelta=new(w-40,42); titleBody.rectTransform.sizeDelta=new(w-40,28);
        titleAge=0; titleLife=seconds; Show(true);
    }

    internal void Press(int key) => keyPop[key]=1;
    /// 滑鼠點在哪一顆轉向鍵上，沒有就是 -1。
    internal int KeyAt(Vector2 screen) { if(playing) for(int i=0;i<6;i++) if(RectTransformUtility.RectangleContainsScreenPoint(keys[i].rectTransform,screen)) return i; return -1; }
    /// 滑鼠在左下的轉向板上時，不當成點場景。
    internal bool OnPad(Vector2 screen) => playing && RectTransformUtility.RectangleContainsScreenPoint(pad.rectTransform,screen);
    internal void Say(string text) => hud.Say(text);

    internal void Tick(float dt,bool holding)
    {
        hud.Tick(dt); age+=dt; titleAge+=dt; popAge+=dt;
        if(popAge>popLife) { if(popEdge.gameObject.activeSelf) popEdge.gameObject.SetActive(false); }
        else
        {
            float s=popAge<.10f?Mathf.Lerp(.4f,1.18f,popAge/.10f):1+.18f*Mathf.Exp(-(popAge-.10f)*14)*Mathf.Cos((popAge-.10f)*30); s*=Mathf.Clamp01((popLife-popAge)*9);
            popEdge.rectTransform.localScale=Vector3.one*s; popEdge.rectTransform.localRotation=Quaternion.Euler(0,0,-3);
        }
        for(int i=0;i<6;i++)
        {
            keyPop[i]=Mathf.MoveTowards(keyPop[i],0,dt*5); keys[i].rectTransform.localScale=Vector3.one*(1-.16f*keyPop[i]);
            var c=Color.Lerp(holding?Orange:new Color(.70f,.62f,.55f),new Color(1,.72f,.20f),keyPop[i]); keys[i].color=c;
        }
        countPop=Mathf.MoveTowards(countPop,0,dt*4); boxLeft.rectTransform.localScale=Vector3.one*(1+.12f*countPop);
        float a=Mathf.Clamp01(Mathf.Min(titleAge*6,(titleLife-titleAge)*4));
        if(titleAge>titleLife && titlePlate.gameObject.activeSelf) Show(false);
        titlePlate.rectTransform.localScale=titleEdge.rectTransform.localScale=Vector3.one*(1+.08f*Mathf.Exp(-titleAge*10));
        titleText.alpha=titleBody.alpha=a; var p=titlePlate.color; p.a=a; titlePlate.color=p; p=titleEdge.color; p.a=a; titleEdge.color=p;
    }

    /// 每段文字實際畫出來的範圍是否都在自己的底板裡；測試用。
    internal List<string> Overflow()
    {
        var bad=new List<string>();
        foreach(var (n,t,plate) in boxes)
        {
            if(!t.gameObject.activeInHierarchy || t.text.Length==0) continue;
            t.ForceMeshUpdate(); var b=t.textBounds; var r=plate.rect; r.xMin+=4; r.xMax-=4; r.yMin+=3; r.yMax-=3;
            foreach(var corner in new[]{b.min,b.max})
            {
                var q=plate.InverseTransformPoint(t.rectTransform.TransformPoint(corner));
                if(!r.Contains(new Vector2(q.x,q.y))) { bad.Add($"{n}「{t.text}」"); break; }
            }
        }
        return bad;
    }
}
}
