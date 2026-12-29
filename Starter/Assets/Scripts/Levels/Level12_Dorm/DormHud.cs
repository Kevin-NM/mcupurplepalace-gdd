using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.Level12_Dorm
{
/// 守夜介面：左上角的小卡（房號、時間、三顆膽量、這一段的名字）、右下的電量、畫面中央的光圈小點、
/// 螢幕邊緣的方向提示（聲音從哪個方向來，看不到的時候才出現），以及上方的段落卡與失敗卡。全都縮在角落與邊緣。
internal sealed class DormHud : MonoBehaviour
{
    internal static readonly Color Night=new(.07f,.08f,.20f,.97f), Ink=new(.93f,.94f,1), Moon=new(1,.90f,.55f), Mint=new(.55f,1,.70f), Red=new(1,.50f,.50f), Violet=new(.80f,.55f,1);
    internal static readonly Color[] SpotColor={new(.55f,.80f,1),new(1,.72f,.40f),new(.85f,.60f,1),new(.60f,1,.75f)};
    internal StageHud hud;
    TMP_Text room, time, part, battery, cardTitle, cardBody, failTitle, failBody, failKey;
    Image card, batteryPlate, dot, cardPlate, cardEdge, failPlate, failEdge;
    readonly Image[] hearts=new Image[3], bars=new Image[5];
    readonly Image[] ripple=new Image[4], rippleRing=new Image[4];
    float cardAge=9, cardLife=1, heartPop, lowBlink;
    internal readonly List<(string name,TMP_Text text,RectTransform plate)> boxes=new();

    internal void Build(string controls)
    {
        hud=gameObject.AddComponent<StageHud>();
        hud.Build(Night,Ink,controls);
        hud.shoutHeight=120;
        var R=transform;
        card=hud.Picture("LibCard",R,new(0,1),new(132,-60),new(240,96),Night); card.gameObject.SetActive(!Drill.On);
        room=hud.Text("N 第一宿舍　312 室",card.transform,new(.5f,1),new(0,-16),new(216,18),13,new Color(.72f,.76f,.95f));
        time=hud.Text("23:58",card.transform,new(.5f,.5f),new(-52,-2),new(108,36),30,Moon,TextAlignmentOptions.Left);
        time.fontStyle=FontStyles.Bold;
        for(int i=0;i<3;i++) hearts[i]=hud.Picture("LibHeart",card.transform,new(.5f,.5f),new(36+i*28,-2),new(22,22),new Color(1,.55f,.70f));
        part=hud.Text("",card.transform,new(.5f,0),new(0,16),new(216,18),13,new Color(.80f,.84f,1));
        batteryPlate=hud.Picture("LibCard",R,new(0,0),new(112,60),new(196,58),Night); batteryPlate.gameObject.SetActive(!Drill.On);  // bottom left, clear of the hand and the torch
        hud.Text("電量",batteryPlate.transform,new(0,.5f),new(26,0),new(40,20),14,new Color(.80f,.84f,1));
        for(int i=0;i<5;i++) bars[i]=hud.Picture("LibCard",batteryPlate.transform,new(0,.5f),new(56+i*19,0),new(14,24),Mint);
        battery=hud.Text("100%",batteryPlate.transform,new(1,.5f),new(-25,0),new(40,20),14,Ink);
        dot=hud.Picture("LibCard",R,Vector2.one*.5f,Vector2.zero,new(10,10),new Color(1,1,1,.55f));
        string[] icons={"LibIconWindow","LibIconDoor","LibIconCloset","LibIconBunk"};
        for(int i=0;i<4;i++)
        {
            rippleRing[i]=hud.Picture("LibSoft",R,Vector2.one*.5f,Vector2.zero,new(96,96),Color.clear);
            ripple[i]=hud.Picture(icons[i],rippleRing[i].transform,Vector2.one*.5f,Vector2.zero,new(44,44),Color.clear);
        }
        cardEdge=hud.Picture("LibCard",R,new(.5f,1),new(0,-82),new(572,98),Moon);
        cardPlate=hud.Picture("LibCard",R,new(.5f,1),new(0,-82),new(560,86),new Color(.07f,.08f,.20f,1));
        cardTitle=hud.Text("",cardPlate.transform,new(.5f,1),new(0,-24),new(520,32),24,Moon); cardTitle.fontStyle=FontStyles.Bold;
        cardBody=hud.Text("",cardPlate.transform,new(.5f,0),new(0,24),new(520,28),17,Ink);
        failEdge=hud.Picture("LibCard",R,Vector2.one*.5f,new(0,40),new(532,182),Red);
        failPlate=hud.Picture("LibCard",R,Vector2.one*.5f,new(0,40),new(520,170),new Color(.09f,.05f,.16f,1));
        failTitle=hud.Text("",failPlate.transform,new(.5f,1),new(0,-38),new(480,44),34,Red); failTitle.fontStyle=FontStyles.Bold;
        failBody=hud.Text("",failPlate.transform,new(.5f,.5f),new(0,-4),new(480,28),18,Ink);
        failKey=hud.Text("",failPlate.transform,new(.5f,0),new(0,32),new(480,26),18,Moon);
        foreach(var t in new[]{room,time,part,battery,cardTitle,cardBody,failTitle,failBody,failKey}) { t.enableAutoSizing=true; t.fontSizeMax=t.fontSize; t.fontSizeMin=t.fontSize*.5f; t.enableWordWrapping=false; }
        boxes.Add(("房號",room,card.rectTransform)); boxes.Add(("時間",time,card.rectTransform)); boxes.Add(("段落",part,card.rectTransform)); boxes.Add(("電量",battery,batteryPlate.rectTransform));
        boxes.Add(("卡標題",cardTitle,cardPlate.rectTransform)); boxes.Add(("卡內文",cardBody,cardPlate.rectTransform));
        boxes.Add(("失敗",failTitle,failPlate.rectTransform)); boxes.Add(("失敗說明",failBody,failPlate.rectTransform)); boxes.Add(("重來",failKey,failPlate.rectTransform));
        if(Thumbs.On) Roomy();
        Show(cardPlate,false); Fail(null,null,null);
    }

    /// 觸控：左下是手電筒鍵，電量移到左上的小卡下面；字放大。
    static float Big => Thumbs.Pick(1,1.25f);
    void Roomy()
    {
        var e=Thumbs.Edge; room.gameObject.SetActive(false); part.gameObject.SetActive(false); card.rectTransform.sizeDelta=new(230,54); card.rectTransform.localScale=batteryPlate.rectTransform.localScale=Vector3.one*1.15f; card.rectTransform.anchoredPosition=new(e.x+234,-44);
        var b=batteryPlate.rectTransform; b.anchorMin=b.anchorMax=new(0,1); b.sizeDelta=new(230,42); b.anchoredPosition=new(e.x+234,-104); foreach(var t in batteryPlate.GetComponentsInChildren<TMP_Text>()) { t.fontSize=t.fontSizeMax=19; t.rectTransform.sizeDelta=new(56,28); t.rectTransform.anchoredPosition+=new Vector2(t==battery?-10:6,0); } for(int i=0;i<5;i++) bars[i].rectTransform.anchoredPosition=new(72+i*19,0); cardBody.fontSize=cardBody.fontSizeMax=23; cardTitle.fontSize=cardTitle.fontSizeMax=28; cardEdge.rectTransform.anchoredPosition=cardPlate.rectTransform.anchoredPosition=new(0,-88);
        failPlate.rectTransform.localScale=failEdge.rectTransform.localScale=Vector3.one*Big; failBody.fontSize=failBody.fontSizeMax=failKey.fontSize=failKey.fontSizeMax=20; dot.rectTransform.sizeDelta=new(14,14);
    }

    void Show(Image plate,bool on) { plate.gameObject.SetActive(on); if(plate==cardPlate) cardEdge.gameObject.SetActive(on); if(plate==failPlate) failEdge.gameObject.SetActive(on); }

    internal void Clock(string hhmm,string segment) { time.text=hhmm; part.text=segment; }

    internal void Hearts(int n) { for(int i=0;i<3;i++) hearts[i].color=i<n?new Color(1,.55f,.70f):new Color(.35f,.35f,.45f,.8f); heartPop=1; }

    internal void Battery(float k,bool dead)
    {
        int lit=Mathf.CeilToInt(k*5-.001f);
        var col=k>.5f?Mint:k>.2f?new Color(1,.85f,.30f):Red;
        bool blink=(k<.2f || dead) && Mathf.Repeat(lowBlink,1)<.5f;
        for(int i=0;i<5;i++) bars[i].color=i<lit && !(blink && i==lit-1)?col:new Color(1,1,1,.13f);
        battery.text=dead?"沒電":$"{Mathf.RoundToInt(k*100)}%"; battery.color=dead?Red:Ink;
    }

    internal void Aim(bool hot,bool on) => dot.color=hot?new Color(1,.85f,.40f,.95f):new Color(1,1,1,on?.75f:.45f);

    internal void Card(string head,string body,Color accent,float seconds)
    {
        cardTitle.text=head; cardTitle.color=accent; cardEdge.color=accent; cardBody.text=body;
        float w=Mathf.Max(cardTitle.GetPreferredValues(head,1200,32).x,cardBody.GetPreferredValues(body,1200,28).x)+70;
        w=Mathf.Clamp(w,320,860); if(Thumbs.On) { card.gameObject.SetActive(false); batteryPlate.gameObject.SetActive(false); }
        cardPlate.rectTransform.sizeDelta=new(w,86); cardEdge.rectTransform.sizeDelta=new(w+12,98);
        cardTitle.rectTransform.sizeDelta=cardBody.rectTransform.sizeDelta=new(w-40,30);
        cardAge=0; cardLife=seconds; Show(cardPlate,true);
    }
    internal bool Carding => cardAge<cardLife;

    /// null 收起失敗卡。
    internal void Fail(string head,string body,string key)
    {
        bool on=head!=null; Show(failPlate,on);
        if(!on) return;
        failTitle.text=head; failBody.text=body; failKey.text=key;
    }
    internal bool Failing => failPlate.gameObject.activeSelf;

    /// 方向提示：dir 是視線座標裡的方向（x 右、y 上、z 前），strength 0 不顯示。
    internal void Ripple(int i,Vector3 dir,float strength,bool danger,float beat)
    {
        bool on=strength>.01f;
        rippleRing[i].gameObject.SetActive(on);
        if(!on) return;
        var flat=new Vector2(dir.x,dir.y);
        if(dir.z<0 && flat.sqrMagnitude<.04f) flat=new Vector2(0,-1);
        if(flat.sqrMagnitude<1e-4f) flat=new Vector2(0,-1);
        flat.Normalize();
        var size=((RectTransform)transform).rect.size;
        // on a rectangle inside the screen edge, clear of the corner cards and the tip at the bottom
        float ax=size.x*.5f-100, ay=flat.y>0?size.y*.5f-140:size.y*.5f-120;
        float k=Mathf.Min(ax/Mathf.Max(.001f,Mathf.Abs(flat.x)),ay/Mathf.Max(.001f,Mathf.Abs(flat.y)));
        var p=flat*k;
        if(Carding && Mathf.Abs(p.x)<330) p.y=Mathf.Min(p.y,200);   // stay clear of the card at the top
        rippleRing[i].rectTransform.anchoredPosition=p;
        var c=danger?Red:SpotColor[i];
        float pulse=.65f+.35f*Mathf.Sin(beat*Mathf.PI*2);
        rippleRing[i].color=new Color(c.r,c.g,c.b,.42f*strength*pulse);
        rippleRing[i].rectTransform.localScale=Vector3.one*(.9f+.25f*pulse);
        ripple[i].color=new Color(c.r,c.g,c.b,Mathf.Clamp01(strength*1.1f));
        ripple[i].rectTransform.localScale=Vector3.one/rippleRing[i].rectTransform.localScale.x;
    }

    internal void Say(string text) => hud.Say(text);

    internal void Tick(float dt)
    {
        hud.Tick(dt);
        cardAge+=dt; lowBlink+=dt*2.5f;
        float a=Mathf.Clamp01(Mathf.Min(cardAge*6,(cardLife-cardAge)*3));
        if(cardAge>cardLife) { Show(cardPlate,false); if(Thumbs.On) { card.gameObject.SetActive(!Drill.On); batteryPlate.gameObject.SetActive(!Drill.On); } }      // 段落牌出來時，左上的小卡先讓開
        cardPlate.rectTransform.localScale=cardEdge.rectTransform.localScale=Vector3.one*(1+.06f*Mathf.Exp(-cardAge*10));
        cardTitle.alpha=cardBody.alpha=a; cardPlate.color=new Color(.07f,.08f,.20f,a); var e=cardEdge.color; e.a=a; cardEdge.color=e;
        heartPop=Mathf.MoveTowards(heartPop,0,dt*3);
        foreach(var h in hearts) h.rectTransform.localScale=Vector3.one*(1+.25f*heartPop);
    }

    /// 每段文字實際畫出來的範圍是否都在自己的底板裡（留 4 px）；測試用。
    internal List<string> Overflow()
    {
        var bad=new List<string>();
        foreach(var (n,t,plate) in boxes)
        {
            if(!t.gameObject.activeInHierarchy || t.text.Length==0) continue;
            t.ForceMeshUpdate();
            var b=t.textBounds; var r=plate.rect; r.xMin+=4; r.xMax-=4; r.yMin+=4; r.yMax-=4;
            foreach(var corner in new[]{b.min,b.max,new Vector3(b.min.x,b.max.y),new Vector3(b.max.x,b.min.y)})
            {
                var q=plate.InverseTransformPoint(t.rectTransform.TransformPoint(corner));
                if(!r.Contains(new Vector2(q.x,q.y))) { bad.Add($"{n}「{t.text}」"); break; }
            }
        }
        return bad;
    }
}
}
