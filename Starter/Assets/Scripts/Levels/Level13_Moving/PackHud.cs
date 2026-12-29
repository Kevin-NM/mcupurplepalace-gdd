using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using C = UnityEngine.Vector3Int;

namespace MingChuan.Level13_Moving
{
/// 搬家日的介面：左上角箱子進度、左下角轉向按鍵、右上角逐層俯視圖，箱子卡下面是這件家當的小卡，
/// 還有跟著家當走的落點標籤、上面中間的平衡尺。中間留給紙箱。所有的字在 1280×720 都不小於 16。
internal sealed class PackHud : MonoBehaviour
{
    internal static readonly Color Paper=new(1,.97f,.90f,.97f), Ink=new(.24f,.16f,.14f), Soft=new(.52f,.42f,.36f), Orange=new(.90f,.42f,.10f), Leaf=new(.10f,.56f,.27f), Red=new(.82f,.16f,.14f), Kraft=new(.86f,.72f,.52f), Hole=new(.74f,.58f,.40f), RedSide=new(.90f,.30f,.26f), BlueSide=new(.20f,.48f,.88f), Mist=new(.62f,.42f,.92f);
    internal StageHud hud;
    Image boxCard, pad, map, thingCard, bubble, bubbleIcon, titlePlate, titleEdge;
    TMP_Text boxHead, boxName, boxLeft, bubbleText, thingName, thingStory, thingMark, titleText, titleBody, mapHead, padHead;
    readonly Image[] keys=new Image[6], keyIcons=new Image[6];
    readonly float[] keyPop=new float[6];
    readonly List<Image> cells=new(); readonly List<TMP_Text> layerNames=new();
    static readonly string[] KeyNames={"Q","W","E","A","S","D"};
    internal readonly List<(string name,TMP_Text text,RectTransform plate)> boxes=new();
    const float PopY=226;
    Image gauge, needle, gaugeZone, gaugeL, gaugeR, mark; TMP_Text gaugeHead, gaugeLeft, gaugeRight, keysText; Image strip; float needleAt;
    Image popEdge, popPlate; TMP_Text popText; float popAge=9, popLife=1;
    float titleAge=9, titleLife=1, age, countPop;
    bool playing;

    internal void Build(string controls)
    {
        hud=gameObject.AddComponent<StageHud>();
        hud.Build(new Color(.99f,.95f,.86f,.97f),Ink,"");
        hud.shoutHeight=150;
        var R=transform; var mid=Vector2.one*.5f;
        // 操作說明墊一條深色底，壓在淺色的地上也看得清楚
        strip=hud.Picture("LibCard",R,new(.5f,0),new(0,19),new(760,34),new Color(.20f,.12f,.10f,.78f)); strip.transform.SetSiblingIndex(1);
        keysText=hud.Text("",strip.transform,mid,new(0,1),new(1100,26),17,Color.white); Controls(controls);
        // 左上：第幾箱、誰的、還剩幾件
        boxCard=hud.Picture("LibCard",R,new(0,1),new(158,-70),new(292,116),Paper);
        boxHead=hud.Text("",boxCard.transform,new(.5f,1),new(0,-20),new(264,22),16,Soft);
        boxName=hud.Text("",boxCard.transform,mid,new(0,3),new(264,34),25,Ink); boxName.fontStyle=FontStyles.Bold;
        boxLeft=hud.Text("",boxCard.transform,new(.5f,0),new(0,22),new(264,26),19,Orange); boxLeft.fontStyle=FontStyles.Bold;
        // 左下：三軸轉向
        pad=hud.Picture("LibCard",R,new(0,0),new(114,122),new(204,164),Paper);
        padHead=hud.Text("轉動手上的家當",pad.transform,new(.5f,1),new(0,-17),new(184,22),16,Soft);
        for(int i=0;i<6;i++)
        {
            keys[i]=hud.Picture("LibCard",pad.transform,mid,new((i%3-1)*61,12-(i/3)*61),new(56,56),Orange);
            keyIcons[i]=hud.Picture("LibTurn"+KeyNames[i],keys[i].transform,mid,new(6,-6),new(33,33),Color.white);
            var t=hud.Text(KeyNames[i],keys[i].transform,mid,new(-14,13),new(22,22),17,Color.white); t.fontStyle=FontStyles.Bold;
        }
        // 右上：每一層從上往下看
        map=hud.Picture("LibCard",R,new(1,1),new(-80,-120),new(136,216),Paper);
        mapHead=hud.Text("俯視圖",map.transform,new(.5f,1),new(0,-17),new(120,22),16,Soft);
        for(int i=0;i<48;i++) cells.Add(hud.Picture("LibCard",map.transform,new(.5f,1),Vector2.zero,new(17,17),Kraft));
        for(int i=0;i<3;i++) layerNames.Add(hud.Text("",map.transform,new(.5f,1),Vector2.zero,new(90,20),16,Ink));
        // 左上第二張：這件家當是誰（放右下會蓋住墊子上的東西）
        thingCard=hud.Picture("LibCard",R,new(0,1),new(158,-200),new(292,132),Paper);
        thingName=hud.Text("",thingCard.transform,new(0,1),new(92,-25),new(152,30),22,Ink,TextAlignmentOptions.Left); thingName.fontStyle=FontStyles.Bold;
        thingMark=hud.Text("",thingCard.transform,new(1,1),new(-64,-25),new(100,24),17,Red,TextAlignmentOptions.Right); thingMark.fontStyle=FontStyles.Bold;
        thingStory=hud.Text("",thingCard.transform,new(.5f,0),new(0,48),new(264,76),19,new Color(.32f,.22f,.18f),TextAlignmentOptions.TopLeft);
        // 上面中間：平衡尺，開車與壓蓋子用
        gauge=hud.Picture("LibCard",R,new(.5f,1),new(0,-50),new(460,84),Paper);
        gaugeHead=hud.Text("",gauge.transform,new(.5f,1),new(0,-18),new(430,24),18,Ink); gaugeHead.fontStyle=FontStyles.Bold;
        gaugeL=hud.Picture("LibCard",gauge.transform,new(.5f,0),new(-81,24),new(158,16),BlueSide); gaugeR=hud.Picture("LibCard",gauge.transform,new(.5f,0),new(81,24),new(158,16),RedSide);
        gaugeZone=hud.Picture("LibCard",gauge.transform,new(.5f,0),new(0,24),new(70,24),Leaf); mark=hud.Picture("LibCard",gauge.transform,new(.5f,0),new(0,24),new(8,30),new Color(1,.78f,.20f,.9f));
        needle=hud.Picture("LibCard",gauge.transform,new(.5f,0),new(0,24),new(14,40),Ink);
        gaugeLeft=hud.Text("",gauge.transform,new(0,0),new(34,25),new(56,28),21,BlueSide); gaugeRight=hud.Text("",gauge.transform,new(1,0),new(-34,25),new(56,28),21,RedSide); gaugeLeft.fontStyle=gaugeRight.fontStyle=FontStyles.Bold;
        // 跟著家當走的標籤
        bubble=hud.Picture("LibCard",R,mid,Vector2.zero,new(150,38),Leaf);
        bubbleIcon=hud.Picture("LibCheck",bubble.transform,new(0,.5f),new(21,0),new(22,22),Color.white);
        bubbleText=hud.Text("",bubble.transform,mid,new(12,0),new(300,34),19,Color.white); bubbleText.fontStyle=FontStyles.Bold;
        // 彈出的小字卡
        popEdge=hud.Picture("LibCard",R,mid,new(0,PopY),new(200,66),Color.white);
        popPlate=hud.Picture("LibCard",popEdge.transform,mid,Vector2.zero,new(190,56),Orange);
        popText=hud.Text("",popPlate.transform,mid,new(0,1),new(180,50),34,Color.white); popText.fontStyle=FontStyles.Bold; popEdge.gameObject.SetActive(false);
        // 標題卡
        titleEdge=hud.Picture("LibCard",R,new(.5f,1),new(0,-92),new(572,112),Orange);
        titlePlate=hud.Picture("LibCard",R,new(.5f,1),new(0,-92),new(560,100),new Color(1,.97f,.90f,1));
        titleText=hud.Text("",titlePlate.transform,new(.5f,1),new(0,-32),new(520,42),32,Orange); titleText.fontStyle=FontStyles.Bold;
        titleBody=hud.Text("",titlePlate.transform,new(.5f,0),new(0,26),new(520,30),20,Ink);
        foreach(var t in new[]{boxHead,boxName,boxLeft,padHead,mapHead,thingName,thingMark,titleText,titleBody,gaugeHead}) { t.enableAutoSizing=true; t.fontSizeMax=t.fontSize; t.fontSizeMin=Mathf.Max(15.5f,t.fontSize*.6f); t.enableWordWrapping=false; }
        bubbleText.enableWordWrapping=false; thingStory.enableWordWrapping=true;
        void Box(string n,TMP_Text t,Image plate) => boxes.Add((n,t,plate.rectTransform));
        Box("箱號",boxHead,boxCard); Box("箱主",boxName,boxCard); Box("剩餘",boxLeft,boxCard); Box("轉向",padHead,pad); Box("俯視圖",mapHead,map); foreach(var l in layerNames) Box("層",l,map);
        Box("家當",thingName,thingCard); Box("標示",thingMark,thingCard); Box("來歷",thingStory,thingCard); Box("落點",bubbleText,bubble); Box("字卡",popText,popPlate); Box("平衡",gaugeHead,gauge); Box("左重",gaugeLeft,gauge); Box("右重",gaugeRight,gauge); Box("操作",keysText,strip); Box("提示",hud.TipCard.GetComponentInChildren<TMP_Text>(),hud.TipCard); Box("標題",titleText,titlePlate); Box("標題內文",titleBody,titlePlate);
        if(Thumbs.On) Roomy(); Play(false); Bubble(false,false,"",Vector2.zero); Card(null); Show(false); Gauge(false);
    }
    /// 觸控：左上讓給暫停鍵；轉向板換成三顆大鍵（轉四次就回到原樣，反方向的不用）；操作列收起來，提示排到上面。
    internal static readonly Vector2[] Turns={new(-72,96),new(-184,96),new(-296,96)}; internal const float TurnSize=108;
    static readonly string[] Words={"平轉","前翻","","側倒"};
    void Roomy()
    {
        var e=Thumbs.Edge; strip.gameObject.SetActive(false); boxCard.rectTransform.anchoredPosition=new(e.x+264,-72); boxCard.rectTransform.localScale=thingCard.rectTransform.localScale=Vector3.one*1.12f; thingCard.rectTransform.anchoredPosition=new(e.x+264,-220); boxHead.fontSizeMax=18; right=e.z; map.rectTransform.localScale=Vector3.one*1.15f;
        pad.color=Color.clear; padHead.gameObject.SetActive(false); pad.rectTransform.anchoredPosition=Vector2.zero; pad.rectTransform.sizeDelta=Vector2.zero; for(int i=0,n=0;i<6;i++)
        {
            bool use=i is 0 or 1 or 3; keys[i].gameObject.SetActive(use); if(!use) continue; var r=keys[i].rectTransform; r.anchoredPosition=new(e.x-Turns[n].x,e.y+Turns[n].y); r.sizeDelta=new(TurnSize,TurnSize); n++;
            keyIcons[i].rectTransform.anchoredPosition=new(0,13); keyIcons[i].rectTransform.sizeDelta=new(58,58); var t=keys[i].GetComponentInChildren<TMP_Text>(); t.text=Words[i]; t.fontSize=23; t.rectTransform.sizeDelta=new(100,28); t.rectTransform.anchoredPosition=new(0,-34);
        }
    }
    float right;
    /// 提示：標題、平衡尺在的時候往下讓。
    void Seat() { var r=hud.TipCard.rectTransform; r.anchorMin=r.anchorMax=new(.5f,1); r.anchoredPosition=new(playing?118:0,(titlePlate.gameObject.activeSelf?-184:Gauging?-136:-36)-(r.sizeDelta.y>60?14:0)); }

    /// 這一段用哪些鍵。
    internal void Controls(string text) { if(Drill.On) { strip.enabled=keysText.enabled=false; return; } if(Thumbs.On) return; if(keysText.text==text) return; keysText.text=text; strip.rectTransform.sizeDelta=new(keysText.GetPreferredValues(text,1200,26).x+44,34); }

    /// 平衡尺：at 是指針，-1 到 1；zone 是綠色範圍的一半寬；next 是放下去之後會到哪裡（沒有就給 9）。
    internal void Gauge(bool on,string head="",float at=0,float zone=.2f,string left="",string right="",float next=9)
    {
        on&=!titlePlate.gameObject.activeSelf; gauge.gameObject.SetActive(on); if(!on) return;
        const float Half=158; gaugeHead.text=head; gaugeLeft.text=left; gaugeRight.text=right; needleAt=at; gaugeZone.rectTransform.sizeDelta=new(Half*2*zone,24);
        gaugeHead.color=Mathf.Abs(at)<=zone?Leaf:Red; mark.gameObject.SetActive(next<5); if(next<5) mark.rectTransform.anchoredPosition=new(Half*Mathf.Clamp(next,-1,1),24);
    }
    internal bool Gauging => gauge.gameObject.activeSelf;

    void Show(bool on) { titlePlate.gameObject.SetActive(on); titleEdge.gameObject.SetActive(on); }

    /// 封箱與過場時收起操作介面。
    internal void Play(bool on) { playing=on; if(on) Show(false); boxCard.gameObject.SetActive(on && !Drill.On); pad.gameObject.SetActive(false); map.gameObject.SetActive(on && !Drill.On); if(!on) { Gauge(false); Card(null); Bubble(false,false,"",Vector2.zero); } }

    internal void Box(int n,int all,string place,PackBox b,int left)
    {
        boxHead.text=$"{place}　第 {n}/{all} 箱"; boxName.text=b.owner; string s=left>0?$"還剩 {left} 件":"全部裝好了！";
        if(boxLeft.text!=s) countPop=1; boxLeft.text=s;
    }

    /// 每一層的俯視圖，方向跟著畫面轉。
    internal void Map(PackGrid g,PackBox b,int quarter,Drop? drop)
    {
        var q=Quaternion.Euler(0,90*quarter,0); bool swap=quarter%2==1; int wide=swap?g.D:g.W, deep=swap?g.W:g.D;
        const float S=20; float block=deep*S+28, y=-32; int k=0;
        map.rectTransform.sizeDelta=new(Mathf.Max(112,wide*S+36),g.H*block+36); float big=map.rectTransform.localScale.x; map.rectTransform.anchoredPosition=new(-14-right-map.rectTransform.sizeDelta.x*.5f*big,-12-map.rectTransform.sizeDelta.y*.5f*big);
        float blink=.5f+.5f*Mathf.Sin(age*7);
        for(int layer=g.H-1;layer>=0;layer--)
        {
            int slot=g.H-1-layer; layerNames[slot].gameObject.SetActive(true); layerNames[slot].text=$"第 {layer+1} 層"; layerNames[slot].rectTransform.sizeDelta=new(90,20); layerNames[slot].rectTransform.anchoredPosition=new(0,y-8);
            bool here=false; if(drop.HasValue) foreach(var c in drop.Value.cells) here|=c.y==layer;
            layerNames[slot].color=here?(drop.Value.Ok?Leaf:Red):Soft;
            for(int x=0;x<g.W;x++) for(int z=0;z<g.D;z++)
            {
                var c=new C(x,layer,z); int u=g.At(c); var i=cells[k++]; i.gameObject.SetActive(true);
                var p=q*new Vector3(x-(g.W-1)*.5f,0,z-(g.D-1)*.5f);
                i.rectTransform.anchoredPosition=new(p.x*S,y-20-deep*S*.5f+p.z*S);
                var col=u==PackGrid.WallCell?new Color(.42f,.32f,.26f):u==PackGrid.FogCell?Color.Lerp(Mist,Color.white,.25f*blink):u==PackGrid.CatCell?new Color(1,.62f,.24f):u>0?b.things[u-1].tint:g.CatAir(c)?new Color(1,.82f,.60f):Hole; float size=u==0?13:18;
                if(drop.HasValue && System.Array.IndexOf(drop.Value.cells,c)>=0) { col=Color.Lerp(drop.Value.Ok?new Color(.20f,.78f,.38f):new Color(.95f,.25f,.22f),Color.white,.35f*blink); size=18; }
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
        thingName.text=t.name; thingStory.text=t.story; thingMark.text=t.keep?"捨不得":t.Mark; thingMark.color=t.soft?Mist:t.keep?new Color(.88f,.30f,.46f):Red;
    }

    /// 落點標籤：畫面座標（像素）。
    internal void Bubble(bool on,bool ok,string text,Vector2 screen)
    {
        bubble.gameObject.SetActive(on); if(!on) return;
        bubble.color=ok?Leaf:Red; var icon=hud.Icon(ok?"LibCheck":"LibCross"); if(bubbleIcon.sprite!=icon) bubbleIcon.sprite=icon;
        if(bubbleText.text!=text) bubbleText.text=text;
        float w=bubbleText.GetPreferredValues(text,600,34).x+64; bubble.rectTransform.sizeDelta=new(w,38); bubbleText.rectTransform.sizeDelta=new(w-48,34);
        var size=((RectTransform)transform).rect.size; var p=new Vector2((screen.x/Screen.width-.5f)*size.x,(screen.y/Screen.height-.5f)*size.y+20);
        float side=Mathf.Max(0,size.x*.5f-w*.5f-12); p.x=Mathf.Clamp(p.x,-side,side); p.y=Mathf.Clamp(p.y,-size.y*.5f+110,size.y*.5f-30);
        // 不蓋到左上與右上的卡片
        if(p.y>size.y*.5f-290) p.x=Mathf.Clamp(p.x,-size.x*.5f+Thumbs.Pick(316,440)+w*.5f,size.x*.5f-150-w*.5f);
        if(Gauging) p.y=Mathf.Min(p.y,size.y*.5f-122);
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
        float w=Mathf.Clamp(Mathf.Max(titleText.GetPreferredValues(head,1200,42).x,titleBody.GetPreferredValues(body,1200,28).x)+80,360,900);
        titlePlate.rectTransform.sizeDelta=new(w,100); titleEdge.rectTransform.sizeDelta=new(w+12,112); titleText.rectTransform.sizeDelta=new(w-40,42); titleBody.rectTransform.sizeDelta=new(w-40,28);
        titleAge=0; titleLife=seconds; Show(true);
    }

    internal void Press(int key) => keyPop[key]=1;
    /// 滑鼠點在哪一顆轉向鍵上，沒有就是 -1。
    internal int KeyAt(Vector2 screen) { if(pad.gameObject.activeSelf) for(int i=0;i<6;i++) if(RectTransformUtility.RectangleContainsScreenPoint(keys[i].rectTransform,screen)) return i; return -1; }
    /// 滑鼠在左下的轉向板上時，不當成點場景。
    internal bool OnPad(Vector2 screen) => pad.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(pad.rectTransform,screen);
    /// 提示列：太長就折成兩行，不碰到左下的轉向板。
    internal void Say(string text)
    {
        if(text==said) return; said=text; hud.Say(text); if(!tip) tip=hud.TipCard.GetComponentInChildren<TMP_Text>();
        float Widest=Thumbs.Pick(800,664); float w=tip.GetPreferredValues(text,1150,44).x; bool two=w+60>Widest; tip.enableWordWrapping=two;
        if(two) hud.TipCard.rectTransform.sizeDelta=new(Widest,76); tip.rectTransform.sizeDelta=two?new(Widest-48,68):new(1100,44);
        hud.TipCard.rectTransform.anchoredPosition=new(0,two?77:62);
    }
    string said=""; TMP_Text tip;

    internal void Tick(float dt,bool holding)
    {
        bool show=playing && holding; if(pad.gameObject.activeSelf!=show) pad.gameObject.SetActive(show);      // 手上有東西才用得到，平常不擋墊子
        hud.Tick(dt); if(Thumbs.On) Seat(); age+=dt; titleAge+=dt; popAge+=dt;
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
        needle.rectTransform.anchoredPosition=Vector2.Lerp(needle.rectTransform.anchoredPosition,new(158*Mathf.Clamp(needleAt,-1,1),24),1-Mathf.Exp(-14*dt));
        countPop=Mathf.MoveTowards(countPop,0,dt*4); boxLeft.rectTransform.localScale=Vector3.one*(1+.12f*countPop);
        float a=Mathf.Clamp01(Mathf.Min(titleAge*6,(titleLife-titleAge)*4));
        if(titleAge>titleLife && titlePlate.gameObject.activeSelf) Show(false);
        titlePlate.rectTransform.localScale=titleEdge.rectTransform.localScale=Vector3.one*(1+.08f*Mathf.Exp(-titleAge*10))*Thumbs.Pick(1,1.15f);
        titleText.alpha=titleBody.alpha=a; var p=titlePlate.color; p.a=a; titlePlate.color=p; p=titleEdge.color; p.a=a; titleEdge.color=p;
    }

    /// 底板有沒有跑出畫面、有沒有互相蓋住；測試用。跟著家當走的標籤與彈出的字卡是暫時的，不算互相遮擋。
    internal List<string> Overlaps()
    {
        var bad=new List<string>(); var c=new Vector3[4]; var all=new List<(string n,Rect r)>();
        void Add(string n,Image i,bool fixedPlate) { if(!i.gameObject.activeInHierarchy || i.color.a<.05f) return; i.rectTransform.GetWorldCorners(c); var r=Rect.MinMaxRect(c[0].x,c[0].y,c[2].x,c[2].y); if(r.xMin<-1 || r.yMin<-1 || r.xMax>Screen.width+1 || r.yMax>Screen.height+1) bad.Add(n+" 超出畫面"); if(fixedPlate) all.Add((n,r)); }
        Add("箱子卡",boxCard,true); Add("家當卡",thingCard,true); Add("轉向板",pad,true); Add("俯視圖",map,true); Add("平衡尺",gauge,true); Add("操作列",strip,true); Add("提示列",hud.TipCard,true); Add("標題卡",titlePlate,true); Add("落點標籤",bubble,false); Add("字卡",popPlate,false);
        for(int i=0;i<all.Count;i++) for(int j=i+1;j<all.Count;j++) if(all[i].r.Overlaps(all[j].r)) bad.Add(all[i].n+" 蓋到 "+all[j].n);
        return bad;
    }

    /// 每段文字實際畫出來的範圍是否都在自己的底板裡；測試用。
    internal List<string> Overflow()
    {
        var bad=new List<string>();
        foreach(var (n,t,plate) in boxes)
        {
            if(!t.gameObject.activeInHierarchy || t.text.Length==0 || plate.localScale.x<.3f || plate.parent.localScale.x<.3f) continue;      // 正在縮起來的字卡量不準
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
