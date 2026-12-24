using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.Level15_Stop
{
/// 候車亭的介面。唱歌時只留一條路線進度，拍點全靠耳朵；教學卡只在練習時出現。
internal sealed class StopHud : MonoBehaviour
{
    static readonly Color Cream=new(1,.95f,.83f,1), Ink=new(.20f,.10f,.11f), Green=new(.06f,.36f,.27f), Orange=new(.86f,.34f,.10f), Red=new(.80f,.15f,.13f), Soft=new(.37f,.24f,.20f), Dim=new(.88f,.79f,.66f);
    static readonly Vector2 Mid=Vector2.one*.5f;
    internal StageHud hud; internal readonly List<(string name,TMP_Text text,RectTransform plate)> boxes=new();
    sealed class Panel { internal Image edge, body; internal void Show(bool on) => edge.gameObject.SetActive(on); }
    Panel lesson, tune, result, menu; TMP_Text lessonName, lessonHint, lessonState, tuneTitle, tuneBody, tuneFoot, rank, percent, remark, tally, foot, menuTitle, menuGo, menuAgain, menuTune, menuHint; internal bool reel;
    readonly Image[] cell=new Image[8], mark=new Image[8], dots=new Image[8]; Image road, done, head; TMP_Text roadName; readonly List<Bubble> bubbles=new(); float pop, age, rankPop; int lit=-1; Image menuL, menuR;
    sealed class Bubble { internal Image edge, body; internal TMP_Text text; internal float life; internal Vector2 at; }

    Panel Make(Vector2 anchor,Vector2 p,Vector2 size,Color edge) { var a=new Panel(); a.edge=hud.Picture("LibCard",null,anchor,p,size+Vector2.one*10,edge); hud.Picture("LibCard",a.edge.transform,Mid,Vector2.zero,size,Cream); a.body=hud.Picture("LibCard",a.edge.transform,Mid,Vector2.zero,size,Cream); return a; }
    TMP_Text Label(string name,Panel p,Vector2 anchor,Vector2 at,Vector2 size,float points,Color c,TextAlignmentOptions align=TextAlignmentOptions.Center,bool bold=false,bool wrap=false)
    {
        var t=hud.Text("",p.body.transform,anchor,at,size,points,c,align); t.enableAutoSizing=true; t.fontSizeMax=points; t.fontSizeMin=points*.62f; t.enableWordWrapping=wrap; if(bold) t.fontStyle=FontStyles.Bold; boxes.Add((name,t,p.body.rectTransform)); return t;
    }

    internal void Build(string controls)
    {
        hud=gameObject.AddComponent<StageHud>(); hud.Build(new Color(1,.95f,.83f,.98f),Ink,controls); hud.shoutHeight=112; hud.shoutSide=262;   // 讓開站牌
        var strip=hud.Picture("LibCard",null,new(.5f,0),new(0,20),new(760,26),new Color(.12f,.05f,.08f,.80f)); strip.transform.SetSiblingIndex(1);
        // 路線進度：從宿舍開到末班車
        road=hud.Picture("LibCard",null,new(.5f,1),new(0,-34),new(486,40),new Color(.12f,.05f,.08f,.86f)); var line=hud.Picture("LibCard",road.transform,new(0,.5f),new(232,0),new(300,8),new Color(.52f,.36f,.34f)); done=hud.Picture("LibCard",line.transform,new(0,.5f),Vector2.zero,new(8,8),new Color(1,.74f,.24f)); done.rectTransform.pivot=new(0,.5f);
        var a=hud.Text("宿舍",road.transform,new(0,.5f),new(44,1),new(60,26),17,Color.white); roadName=hud.Text("末班車",road.transform,new(1,.5f),new(-38,1),new(64,26),17,new Color(1,.86f,.46f)); head=hud.Picture("LibBusHead5",line.transform,new(0,.5f),Vector2.zero,new(34,34),Color.white); boxes.Add(("起點",a,road.rectTransform)); boxes.Add(("終點",roadName,road.rectTransform));
        // 教學卡
        lesson=Make(new(.5f,1),new(150,-103),new(640,186),Green); lessonName=Label("教學名稱",lesson,new(0,1),new(150,-25),new(256,34),25,Green,TextAlignmentOptions.Left,true); lessonState=Label("示範或上場",lesson,new(1,1),new(-116,-25),new(196,30),19,Orange,TextAlignmentOptions.Right,true); lessonState.rectTransform.pivot=new(1,.5f); lessonState.rectTransform.anchoredPosition=new(-24,-25); lessonHint=Label("教學說明",lesson,new(.5f,1),new(0,-61),new(596,30),20,Ink,TextAlignmentOptions.Center,true);
        for(int i=0;i<8;i++) { cell[i]=hud.Picture("LibCard",lesson.body.transform,new(.5f,0),new((i-3.5f)*74,52),new(66,72),Dim); mark[i]=hud.Picture("LibMouseL",cell[i].transform,Mid,Vector2.zero,new(54,54),Color.white); }
        // 校正
        tune=Make(new(.5f,1),new(296,-128),new(620,220),Orange); tuneTitle=Label("校正標題",tune,new(.5f,1),new(0,-36),new(570,42),30,Orange,TextAlignmentOptions.Center,true); tuneBody=Label("校正說明",tune,new(.5f,1),new(0,-82),new(570,34),21,Ink,TextAlignmentOptions.Center,true); for(int i=0;i<8;i++) dots[i]=hud.Picture("LibCard",tune.body.transform,Mid,new((i-3.5f)*56,-18),new(36,36),Dim); tuneFoot=Label("校正註腳",tune,new(.5f,0),new(0,28),new(570,28),17,Soft,TextAlignmentOptions.Center,true);
        // 上場前
        menu=Make(Mid,new(0,60),new(600,266),Green); menuTitle=Label("選單標題",menu,new(.5f,1),new(0,-40),new(550,42),30,Green,TextAlignmentOptions.Center,true); menuL=hud.Picture("LibMouseL",menu.body.transform,Mid,new(-214,19),new(64,64),Color.white); menuR=hud.Picture("LibMouseR",menu.body.transform,Mid,new(60,19),new(64,64),Color.white); menuGo=Label("選單開始",menu,Mid,new(-92,19),new(168,40),25,Ink,TextAlignmentOptions.Left,true); menuAgain=Label("選單練習",menu,Mid,new(184,19),new(168,40),25,Ink,TextAlignmentOptions.Left,true); menuTune=Label("選單校正",menu,new(.5f,0),new(0,30),new(550,28),17,Soft,TextAlignmentOptions.Center,true); menuHint=Label("選單提示",menu,new(.5f,0),new(0,66),new(550,30),19,Orange,TextAlignmentOptions.Center,true);
        // 成績
        result=Make(new(.5f,1),new(0,-172),new(680,304),Orange); rank=Label("稱號",result,new(.5f,1),new(0,-48),new(620,60),42,Orange,TextAlignmentOptions.Center,true); percent=Label("分數",result,new(.5f,1),new(0,-102),new(620,40),26,Ink,TextAlignmentOptions.Center,true); remark=Label("評語",result,Mid,new(0,2),new(610,62),22,Ink,TextAlignmentOptions.Center,true,true); tally=Label("統計",result,new(.5f,0),new(0,75),new(620,34),22,Ink,TextAlignmentOptions.Center,true); foot=Label("下一步",result,new(.5f,0),new(0,32),new(620,34),21,Green,TextAlignmentOptions.Center,true);
        for(int i=0;i<4;i++) { var b=new Bubble{edge=hud.Picture("LibCard",null,Mid,Vector2.zero,new(100,46),Ink)}; hud.Picture("LibCard",b.edge.transform,Mid,Vector2.zero,new(94,40),Color.white); b.body=hud.Picture("LibCard",b.edge.transform,Mid,Vector2.zero,new(94,40),Color.white); b.text=hud.Text("",b.body.transform,Mid,new(0,1),new(84,34),22,Ink); b.text.fontStyle=FontStyles.Bold; b.text.enableWordWrapping=false; b.edge.gameObject.SetActive(false); boxes.Add(("對話",b.text,b.body.rectTransform)); bubbles.Add(b); }
        // 黑幕要蓋住所有卡片
        for(int i=transform.childCount-1;i>=0;i--) { var im=transform.GetChild(i).GetComponent<Image>(); if(im && im.color==Color.black && im.rectTransform.sizeDelta.x>5000) { transform.GetChild(i).SetAsLastSibling(); break; } }
        if(Thumbs.On)
        {
            // 觸控：滑鼠的圖換成字，下面那排按鍵說明收掉，提示往上讓出兩顆大鍵
            strip.gameObject.SetActive(false); hud.TipCard.rectTransform.anchoredPosition=new(0,40); tune.edge.rectTransform.anchoredPosition=new(206,-128); tuneFoot.fontSizeMax=20; menuL.gameObject.SetActive(false); menuR.gameObject.SetActive(false); menuGo.rectTransform.anchoredPosition=new(-134,19); menuAgain.rectTransform.anchoredPosition=new(144,19); menuGo.rectTransform.sizeDelta=menuAgain.rectTransform.sizeDelta=new(260,40); menuGo.alignment=menuAgain.alignment=TextAlignmentOptions.Center;
            for(int i=0;i<8;i++) { word[i]=hud.Text("",cell[i].transform,Mid,new(0,1),new(66,60),25,Ink); word[i].fontStyle=FontStyles.Bold; word[i].enableWordWrapping=false; }
        }
        Hide(); Road(-1);
    }
    readonly TMP_Text[] word=new TMP_Text[8];

    internal void Hide() { lesson.Show(false); tune.Show(false); menu.Show(false); result.Show(false); }
    internal void Road(float t) { road.gameObject.SetActive(t>=0); if(t<0) return; t=Mathf.Clamp01(t); done.rectTransform.sizeDelta=new(Mathf.Max(8,300*t),8); head.rectTransform.anchoredPosition=new(300*t,0); }

    /// 八格是八拍：公車頭是喇叭、鈴鐺是門鈴、滑鼠是你要按的地方，半拍的那一下把圖縮小擠在一起。
    internal void Lesson(string title,string hint,BusPlan p)
    {
        Hide(); lesson.Show(true); lessonName.text=title; lessonHint.text=hint; for(int i=0;i<8;i++) { string n=null; bool half=false; var c=Dim; void Mark(List<Tone> list,string icon,Color col) { foreach(var t in list) if(Mathf.FloorToInt(t.b)==i) { n=icon; c=col; half|=t.b%1>.1f; } }
            Mark(p.horns,"LibBusHead"+(p.kind==Kind.Mask?(i<2?0:4):p.kind),Dim); Mark(p.chimes,"LibStopBell",new Color(1,.86f,.46f)); if(!p.hold) Mark(p.waves,"LibMouseL",new Color(1,.66f,.52f)); else if(Mathf.FloorToInt(p.waves[0].b)==i) { n="LibCross"; c=new Color(1,.62f,.56f); } Mark(p.taps,"LibMouseR",new Color(.56f,.84f,.70f));
            cell[i].gameObject.SetActive(i<p.length); cell[i].color=c; mark[i].gameObject.SetActive(n!=null); if(n!=null) mark[i].sprite=hud.Icon(n); mark[i].rectTransform.sizeDelta=n is "LibCross" or "LibStopBell"?new(38,38):new(54,54); Twin(i,half); if(Thumbs.On) { bool mine=n is "LibMouseL" or "LibMouseR"; word[i].text=!mine?"":n=="LibMouseL"?"招手":half?"嗶嗶":"嗶"; if(mine) { mark[i].gameObject.SetActive(false); twin[i].gameObject.SetActive(false); } } }
        lit=-1; pop=1;
    }
    readonly Image[] twin=new Image[8];
    void Twin(int i,bool on) { if(!twin[i]) { twin[i]=hud.Picture("LibMouseL",cell[i].transform,Mid,new(16,0),new(34,34),Color.white); } twin[i].gameObject.SetActive(on); if(on) { twin[i].sprite=mark[i].sprite; mark[i].rectTransform.sizeDelta=new(34,34); mark[i].rectTransform.anchoredPosition=new(-16,0); } else mark[i].rectTransform.anchoredPosition=Vector2.zero; }
    internal void State(string text,bool mine) { if(lessonState.text!=text) pop=1; lessonState.text=text; lessonState.color=mine?Orange:Soft; }
    internal void Lit(double b) => lit=b<0 || b>=8?-1:(int)b;

    internal void Tune(string title,string body,string note,int filled) { if(!tune.edge.gameObject.activeSelf) { Hide(); tune.Show(true); } tuneTitle.text=title; tuneBody.text=body; tuneFoot.text=note; for(int i=0;i<8;i++) { var c=i<filled?Orange:Dim; if(dots[i].color!=c && i<filled) dots[i].rectTransform.localScale=Vector3.one*1.5f; dots[i].color=c; } }
    internal void Menu() { Hide(); menu.Show(true); menuTitle.text="末班車要來了，準備好了嗎？"; menuGo.text=Thumbs.Say("直接上場","左邊　直接上場"); menuAgain.text=Thumbs.Say("再練一次","右邊　再練一次"); Guide(); if(Thumbs.On) menuTune.fontSizeMax=20; menuTune.text=Thumbs.Say("覺得按了對不上？按 C 重新校正","覺得按了對不上？按右上角「校正」"); }
    internal void Guide() => menuHint.text=Thumbs.Say($"跟著點的提示：{(StopGuide.On?"開":"關")}　　按 H 切換",$"跟著點的提示：{(StopGuide.On?"開":"關")}　　右上角可以切換");
    internal void Result(string title,float score,string say,string counts,string next,bool won) { Hide(); result.Show(true); var size=won?new Vector2(520,304):new Vector2(680,304); result.edge.rectTransform.anchorMin=result.edge.rectTransform.anchorMax=won?new(0,.5f):new(.5f,1); result.edge.rectTransform.anchoredPosition=won?new(292,10):new(0,-172); result.edge.rectTransform.sizeDelta=size+Vector2.one*10; foreach(Transform t in result.edge.transform) ((RectTransform)t).sizeDelta=size; foreach(var t in new[]{rank,percent,remark,tally,foot}) t.rectTransform.sizeDelta=new(size.x-60,t.rectTransform.sizeDelta.y);
        rank.text=title; rank.color=won?Orange:Red; result.edge.color=won?Orange:Red; percent.text=$"合拍度 {Mathf.RoundToInt(score*100)}%"; remark.text=say; tally.text=counts; foot.text=next; rankPop=1; }
    internal bool ShowsResult => result.edge.gameObject.activeSelf;

    /// 跟著場景裡某個人的對話框；太靠邊會推回畫面內。
    internal void Say(string text,Vector3 world,Camera eye,Color ink,float seconds=1)
    {
        var b=bubbles[0]; foreach(var c in bubbles) if(c.life<b.life) b=c; var v=eye.WorldToViewportPoint(world); var size=((RectTransform)transform).rect.size; float w=Mathf.Max(64,b.text.GetPreferredValues(text,600,34).x+30); var p=new Vector2((v.x-.5f)*size.x,(v.y-.5f)*size.y+30); float half=size.x*.5f-w*.5f-14;
        b.at=new(Mathf.Clamp(p.x,-half,half),Mathf.Clamp(p.y,-size.y*.5f+110,size.y*.5f-(reel?158:70))); if(p.x-w*.5f<-240) b.at.y=Mathf.Min(b.at.y,92);   // 左上是站名，不壓到
        foreach(var o in bubbles) if(o!=b && o.life>0 && Mathf.Abs(o.at.y-b.at.y)<48 && Mathf.Abs(o.at.x-b.at.x)<(w+o.edge.rectTransform.sizeDelta.x)*.5f) b.at.y=o.at.y+52;
        b.text.text=text; b.text.color=ink; b.edge.color=ink; b.life=seconds; b.edge.rectTransform.sizeDelta=new(w+6,48); foreach(Transform t in b.edge.transform) ((RectTransform)t).sizeDelta=new(w,42); b.text.rectTransform.sizeDelta=new(w-14,36); b.edge.gameObject.SetActive(true); b.edge.rectTransform.localScale=Vector3.one*1.35f;
    }
    internal void Quiet() { foreach(var b in bubbles) { b.life=0; b.edge.gameObject.SetActive(false); } }

    internal void Tick(double beat,float dt)
    {
        age+=dt; hud.Tick(dt); pop=Mathf.MoveTowards(pop,0,dt*5); rankPop=Mathf.MoveTowards(rankPop,0,dt*4); float pulse=Beat.Pulse(beat); lesson.edge.rectTransform.localScale=Vector3.one*(1+.03f*pop); lessonState.rectTransform.localScale=Vector3.one*(1+.12f*pop); rank.rectTransform.localScale=Vector3.one*(1+.5f*rankPop*rankPop); head.rectTransform.localScale=new Vector3(1+.07f*pulse,1-.09f*pulse,1);
        for(int i=0;i<8;i++) { cell[i].rectTransform.localScale=Vector3.one*(i==lit?1.10f+.06f*pulse:1); dots[i].rectTransform.localScale=Vector3.MoveTowards(dots[i].rectTransform.localScale,Vector3.one,dt*4); }
        foreach(var b in bubbles) if(b.life>0) { b.life-=dt; b.edge.rectTransform.anchoredPosition=b.at; b.edge.rectTransform.localScale=Vector3.Lerp(b.edge.rectTransform.localScale,Vector3.one,1-Mathf.Exp(-18*dt)); if(b.life<=0) b.edge.gameObject.SetActive(false); }
        menuL.rectTransform.localScale=menuR.rectTransform.localScale=Vector3.one*(1+.06f*pulse);
    }

    /// 每段文字實際畫出來的範圍是否都在自己的底板裡；測試用。
    internal List<string> Overflow()
    {
        var bad=new List<string>();
        foreach(var (n,t,plate) in boxes)
        {
            if(!t.gameObject.activeInHierarchy || t.text.Length==0) continue; t.ForceMeshUpdate(); var b=t.textBounds; var r=plate.rect; r.xMin+=4; r.xMax-=4; r.yMin+=3; r.yMax-=3;
            foreach(var corner in new[]{b.min,b.max}) { var q=plate.InverseTransformPoint(t.rectTransform.TransformPoint(corner)); if(!r.Contains(new Vector2(q.x,q.y))) { bad.Add($"{n}「{t.text}」"); break; } }
        }
        return bad;
    }
}
}
