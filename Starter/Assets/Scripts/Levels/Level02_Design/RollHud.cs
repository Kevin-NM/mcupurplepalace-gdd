using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.Level02_Design
{
/// 滾球的介面：左上是現在多大、要多大，右上是剩下的時間，左下是剛撿到什麼。中間全部留給球。
internal sealed class RollHud : MonoBehaviour
{
    internal static readonly Color Paper=new(1,.98f,.92f,.97f), Ink=new(.16f,.13f,.26f), Soft=new(.46f,.42f,.54f), Pink=new(.82f,.16f,.48f), Red=new(.84f,.18f,.16f), Teal=new(.05f,.46f,.46f), Gold=new(1,.74f,.22f);
    internal StageHud hud; Image card, bar, fill, mark, clock, bump, titlePlate, titleEdge, fail, failEdge, veil; TMP_Text place, size, goal, time, timeHead, bumpText, titleText, titleBody, failHead, failBody, failKeys;
    readonly List<(Image plate,TMP_Text text,float[] age)> picks=new(); internal readonly List<(string name,TMP_Text text,RectTransform plate)> boxes=new(); float titleAge=9,titleLife=1,bumpLeft,age,pulse,shownFill,popped; bool failing; int lastPick;

    internal static string Metric(float m) => m<.995f?(m<.0995f?$"{m*100:0.0} 公分":$"{m*100:0} 公分"):$"{m:0.00} 公尺";
    internal static string Fine(float m) => m<.9995f?$"{m*100:0.0} 公分":$"{m:0.00} 公尺";

    internal void Build(string controls)
    {
        hud=gameObject.AddComponent<StageHud>(); hud.Build(Paper,Ink,controls); hud.shoutHeight=112; var R=transform; var mid=Vector2.one*.5f;
        var strip=hud.Picture("LibCard",R,new(.5f,0),new(0,20),new(690,25),new Color(.20f,.08f,.22f,.66f)); strip.transform.SetSiblingIndex(1); strip.enabled=!Thumbs.On;
        card=hud.Picture("LibCard",R,new(0,1),new(136,-62),new(248,100),Paper); place=hud.Text("",card.transform,new(.5f,1),new(0,-17),new(222,18),13,Soft); size=hud.Text("",card.transform,mid,new(0,3),new(222,38),30,Pink); size.fontStyle=FontStyles.Bold;
        bar=hud.Picture("LibCard",card.transform,new(0,0),new(80,18),new(132,12),new Color(.84f,.80f,.78f)); fill=hud.Picture("LibCard",bar.transform,new(0,.5f),new(6,0),new(12,12),Pink); goal=hud.Text("",card.transform,new(1,0),new(-52,18),new(92,18),13,Ink,TextAlignmentOptions.Right);
        clock=hud.Picture("LibCard",R,new(1,1),new(-74,-46),new(124,68),Paper); timeHead=hud.Text("剩下時間",clock.transform,new(.5f,1),new(0,-15),new(110,18),13,Soft); time=hud.Text("",clock.transform,mid,new(0,-9),new(110,36),28,Ink); time.fontStyle=FontStyles.Bold;
        bump=hud.Picture("LibCard",R,new(.5f,1),new(0,-122),new(320,60),Red); bumpText=hud.Text("",bump.transform,mid,new(0,1),new(300,50),20,Color.white); bumpText.fontStyle=FontStyles.Bold; bump.gameObject.SetActive(false);
        for(int i=0;i<4;i++) { var p=hud.Picture("LibCard",R,new(0,0),new(110,70+i*32),new(190,28),Paper); var t=hud.Text("",p.transform,mid,new(0,1),new(176,24),15,Ink); picks.Add((p,t,new float[]{9})); p.gameObject.SetActive(false); boxes.Add(("撿到"+i,t,p.rectTransform)); }
        titleEdge=hud.Picture("LibCard",R,new(.5f,1),new(0,-92),new(572,112),Pink); titlePlate=hud.Picture("LibCard",R,new(.5f,1),new(0,-92),new(560,100),new Color(1,.98f,.92f,1)); titleText=hud.Text("",titlePlate.transform,new(.5f,1),new(0,-32),new(520,42),28,Pink); titleText.fontStyle=FontStyles.Bold; titleBody=hud.Text("",titlePlate.transform,new(.5f,0),new(0,26),new(520,28),17,Ink);
        veil=hud.Picture("LibCard",R,mid,Vector2.zero,new(6000,6000),new Color(.12f,.05f,.18f,.55f)); failEdge=hud.Picture("LibCard",R,mid,new(0,10),new(492,232),Red); fail=hud.Picture("LibCard",R,mid,new(0,10),new(480,220),new Color(1,.98f,.92f,1)); failHead=hud.Text("時間到！",fail.transform,new(.5f,1),new(0,-44),new(440,50),36,Red); failHead.fontStyle=FontStyles.Bold; failBody=hud.Text("",fail.transform,mid,new(0,6),new(430,64),19,Ink); failKeys=hud.Text(Thumbs.Say("按空白鍵　這一段馬上再滾一次","點一下　這一段馬上再滾一次"),fail.transform,new(.5f,0),new(0,36),new(430,30),18,Pink); failKeys.fontStyle=FontStyles.Bold;
        foreach(var t in new[]{place,size,goal,time,timeHead,titleText,titleBody,failHead,failKeys}) { t.enableAutoSizing=true; t.fontSizeMax=t.fontSize; t.fontSizeMin=t.fontSize*.6f; t.enableWordWrapping=false; }
        void Box(string n,TMP_Text t,Image p) => boxes.Add((n,t,p.rectTransform)); Box("段落",place,card); Box("大小",size,card); Box("目標",goal,card); Box("時間",time,clock); Box("時間標題",timeHead,clock); Box("還不夠大",bumpText,bump); Box("標題",titleText,titlePlate); Box("標題內文",titleBody,titlePlate); Box("失敗",failHead,fail); Box("失敗說明",failBody,fail); Box("失敗按鍵",failKeys,fail);
        ShowTitle(false); Fail(null); if(Thumbs.On) Roomy(); Play(false);
    }
    bool shown;
    /// 觸控：左上讓給暫停鍵、左下是搖桿，字放大；剛撿到的東西改排在大小卡下面。
    void Roomy()
    {
        var e=Thumbs.Edge; card.rectTransform.localScale=clock.rectTransform.localScale=Vector3.one*1.4f; card.rectTransform.anchoredPosition=new(e.x+276,-82); clock.rectTransform.anchoredPosition=new(-e.z-98,-60);
        bump.rectTransform.anchoredPosition=new(0,-186); bumpText.fontSize=24; titleBody.fontSize=titleBody.fontSizeMax=23; fail.rectTransform.localScale=failEdge.rectTransform.localScale=Vector3.one*Big;
        for(int i=0;i<4;i++) { var (p,t,_)=picks[i]; p.rectTransform.anchorMin=p.rectTransform.anchorMax=new(0,1); p.rectTransform.anchoredPosition=new(110,-178-i*38); t.fontSize=20; }
    }
    static float Big => Thumbs.Pick(1,1.3f);
    void ShowTitle(bool on) { titlePlate.gameObject.SetActive(on); titleEdge.gameObject.SetActive(on); }
    internal void Play(bool on) { shown=on; card.gameObject.SetActive(on); clock.gameObject.SetActive(on); if(on) return; bumpLeft=0; bump.gameObject.SetActive(false); foreach(var (p,_,a) in picks) { a[0]=9; p.gameObject.SetActive(false); } hud.Say(""); }

    internal void Status(string where,float d,float from,float to,float left,bool open)
    {
        place.text=where; size.text=Fine(d); goal.text=open?"夠大了！":"目標 "+Metric(to); goal.color=open?Teal:Ink; float k=Mathf.Clamp01(Mathf.InverseLerp(Mathf.Log(from),Mathf.Log(to),Mathf.Log(d))); shownFill=Mathf.Lerp(shownFill,k,.15f); fill.rectTransform.sizeDelta=new(Mathf.Max(12,132*shownFill),12); fill.rectTransform.anchoredPosition=new(fill.rectTransform.sizeDelta.x*.5f,0); fill.color=open?Teal:Pink;
        int s=Mathf.CeilToInt(left); time.text=$"{s/60}:{s%60:00}"; bool hurry=left<20; time.color=hurry?Red:Ink; time.rectTransform.localScale=Vector3.one*(hurry?1+.08f*Mathf.Abs(Mathf.Sin(left*Mathf.PI)):1);
    }
    internal void Swell(float amount) => popped=Mathf.Max(popped,amount);

    /// 剛撿到的東西：最新的在最下面，最多四行。
    internal void Pick(string text,bool major)
    {
        for(int i=picks.Count-1;i>0;i--) { picks[i].text.text=picks[i-1].text.text; picks[i].text.color=picks[i-1].text.color; picks[i].age[0]=picks[i-1].age[0]; }
        var (p,t,a)=picks[0]; t.text=text; t.color=major?Pink:Ink; a[0]=0; foreach(var (q,w,b) in picks) { q.gameObject.SetActive(b[0]<2.6f); q.rectTransform.sizeDelta=new(Mathf.Clamp(w.GetPreferredValues(w.text,600,24).x+30,96,Thumbs.Pick(300,350)),Thumbs.Pick(28,34)); q.rectTransform.anchoredPosition=new(16+Thumbs.Edge.x+q.rectTransform.sizeDelta.x*.5f,q.rectTransform.anchoredPosition.y); w.rectTransform.sizeDelta=new(q.rectTransform.sizeDelta.x-14,24); }
    }
    internal void Bump(string text,float seconds) { bumpText.text=text; bumpLeft=seconds; pulse=1; bump.gameObject.SetActive(!titlePlate.gameObject.activeSelf); var w=bumpText.GetPreferredValues(text,900,50).x; bump.rectTransform.sizeDelta=new(w+44,Thumbs.Pick(46,52)); bumpText.rectTransform.sizeDelta=new(w+10,40); }
    /// 大字要出來了，紅色提示先讓開。
    internal void Unbump() { bumpLeft=0; bump.gameObject.SetActive(false); }
    internal string Bumped => bump.gameObject.activeSelf?bumpText.text:"";

    internal void Title(string head,string body,Color accent,float seconds)
    {
        titleText.text=head; titleText.color=accent; titleEdge.color=accent; titleBody.text=body; float w=Mathf.Clamp(Mathf.Max(titleText.GetPreferredValues(head,1200,42).x,titleBody.GetPreferredValues(body,1200,28).x)+80,360,Thumbs.Pick(760,900));
        titlePlate.rectTransform.sizeDelta=new(w,100); titleEdge.rectTransform.sizeDelta=new(w+12,112); titleText.rectTransform.sizeDelta=new(w-40,42); titleBody.rectTransform.sizeDelta=new(w-40,28); titleAge=0; titleLife=seconds; titleText.alpha=titleBody.alpha=0; var clear=titlePlate.color; clear.a=0; titlePlate.color=clear; clear=accent; clear.a=0; titleEdge.color=clear; ShowTitle(true); bump.gameObject.SetActive(false);
    }
    internal void Untitle() => titleLife=Mathf.Min(titleLife,titleAge+.2f);
    internal void Fail(string body) { failing=body!=null; veil.gameObject.SetActive(failing); fail.gameObject.SetActive(failing); failEdge.gameObject.SetActive(failing); if(!failing) return; failBody.text=body; ShowTitle(false); bump.gameObject.SetActive(false); hud.Say(""); age=0; }
    internal bool Failing => failing;

    internal void Tick(float dt)
    {
        hud.Tick(dt); age+=dt; titleAge+=dt; popped=Mathf.MoveTowards(popped,0,dt*3); size.rectTransform.localScale=Vector3.one*(1+.16f*popped); pulse=Mathf.MoveTowards(pulse,0,dt*3);
        foreach(var (p,t,a) in picks) { a[0]+=dt; if(!p.gameObject.activeSelf) continue; float k=Mathf.Clamp01((2.6f-a[0])*3); var c=Paper; c.a*=k; p.color=c; t.alpha=k; p.rectTransform.localScale=Vector3.one*(1+.14f*Mathf.Exp(-a[0]*12)); if(k<=0) p.gameObject.SetActive(false); }
        if(bumpLeft>0) { bumpLeft-=dt; bump.rectTransform.localScale=Vector3.one*(1+.20f*pulse*Mathf.Abs(Mathf.Cos(pulse*9))); if(bumpLeft<=0) bump.gameObject.SetActive(false); }
        if(failing) fail.rectTransform.localScale=failEdge.rectTransform.localScale=Vector3.one*(1+.12f*Mathf.Exp(-age*9))*Big; if(Thumbs.On) { bool clear=shown && !titlePlate.gameObject.activeSelf; if(card.gameObject.activeSelf!=clear) { card.gameObject.SetActive(clear); clock.gameObject.SetActive(clear); } }      // 標題牌出來時，兩邊的卡先讓開
        float v=Mathf.Clamp01(Mathf.Min(titleAge*6,(titleLife-titleAge)*4)); if(titleAge>titleLife && titlePlate.gameObject.activeSelf) ShowTitle(false); titlePlate.rectTransform.localScale=titleEdge.rectTransform.localScale=Vector3.one*(1+.08f*Mathf.Exp(-titleAge*10)); titleText.alpha=titleBody.alpha=v; var q=titlePlate.color; q.a=v; titlePlate.color=q; q=titleEdge.color; q.a=v; titleEdge.color=q;
    }

    /// 每段文字實際畫出來的範圍是否都在自己的底板裡、底板有沒有互相蓋到；測試用。
    internal List<string> Overflow()
    {
        var bad=new List<string>();
        foreach(var (n,t,plate) in boxes)
        {
            if(!t.gameObject.activeInHierarchy || t.text.Length==0) continue; t.ForceMeshUpdate(); var b=t.textBounds; var r=plate.rect; r.xMin+=4; r.xMax-=4; r.yMin+=2; r.yMax-=2;
            foreach(var corner in new[]{b.min,b.max}) { var q=plate.InverseTransformPoint(t.rectTransform.TransformPoint(corner)); if(!r.Contains(new Vector2(q.x,q.y))) { bad.Add($"{n}「{t.text}」"); break; } }
        }
        var plates=new List<(string,Image)>{("大小卡",card),("時間卡",clock),("還不夠大",bump),("標題",titlePlate),("失敗",fail)}; for(int i=0;i<picks.Count;i++) plates.Add(("撿到"+i,picks[i].plate)); plates.RemoveAll(p=>!p.Item2.gameObject.activeInHierarchy);
        // 「10 公分！」這種大字沒有底板，拿實際的字框去比
        foreach(var t in GetComponentsInChildren<TMP_Text>()) if(t.fontSize>80 && t.alpha>.05f && t.text.Length>0) { t.ForceMeshUpdate(); var b=t.textBounds; Vector3 lo=t.transform.TransformPoint(b.min), hi=t.transform.TransformPoint(b.max); var big=UnityEngine.Rect.MinMaxRect(Mathf.Min(lo.x,hi.x),Mathf.Min(lo.y,hi.y),Mathf.Max(lo.x,hi.x),Mathf.Max(lo.y,hi.y)); foreach(var (n,i) in plates) if(Rect(i).Overlaps(big)) bad.Add($"大字「{t.text}」蓋到{n}"); }
        for(int i=0;i<plates.Count;i++) for(int j=i+1;j<plates.Count;j++) if(Rect(plates[i].Item2).Overlaps(Rect(plates[j].Item2))) bad.Add(plates[i].Item1+"蓋到"+plates[j].Item1); return bad;
    }
    static Rect Rect(Image i) { var c=new Vector3[4]; i.rectTransform.GetWorldCorners(c); return new Rect(c[0].x,c[0].y,c[2].x-c[0].x,c[2].y-c[0].y); }
}
}
