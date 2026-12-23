using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.Level11_Teaching
{
/// 考場介面：左上角小黑板（第幾節、五格進度）、準星、上方揭曉卡、開場標題與眨眼的眼皮。都縮在角落，不擋教室中央。
internal sealed class ExamHud : MonoBehaviour
{
    internal static readonly Color Board=new(.10f,.22f,.18f,.96f), ChalkC=new(.96f,.96f,.90f), Yellow=new(1,.88f,.42f), Green=new(.56f,1,.66f), Red=new(1,.52f,.50f);
    internal StageHud hud;
    TMP_Text period, room, ringTag, revealTitle, revealBody, title, sub;
    Image chalk, dot, card, revealPlate, revealEdge, titlePlate, top, bottom;
    readonly Image[] pips=new Image[5];
    float revealAge=9, revealLife=1, titleAge=9, titleLife=1, lids, aimPulse, ringAge;

    internal void Build(string controls)
    {
        hud=gameObject.AddComponent<StageHud>();
        hud.Build(Board,ChalkC,controls);
        hud.shoutHeight=150;
        var R=transform;
        card=hud.Picture("LibCard",R,new(0,1),new(128,-50),new(224,74),Board);
        room=hud.Text("EE-008　考場第 8 號",card.transform,new(.5f,1),new(0,-16),new(214,20),12.5f,new Color(.80f,.88f,.80f));
        period=hud.Text("",card.transform,new(.5f,.5f),new(-38,-8),new(120,30),22,ChalkC);
        period.fontStyle=FontStyles.Bold;
        for(int i=0;i<5;i++) pips[i]=hud.Picture("LibCard",card.transform,new(.5f,.5f),new(24+i*16,-8),new(12,12),new Color(1,1,1,.25f));
        dot=hud.Picture("LibCard",R,Vector2.one*.5f,Vector2.zero,new(8,8),new Color(1,1,1,.8f));
        StageHud.Drop(dot,1);
        chalk=hud.Picture("LibRing",R,Vector2.one*.5f,Vector2.zero,new(330,330),new Color(1,.55f,.50f,0)); ringTag=hud.Text("",R,Vector2.one*.5f,new(0,-196),new(300,40),26,ChalkC); ringTag.fontStyle=FontStyles.Bold; StageHud.Drop(ringTag,2);
        revealEdge=hud.Picture("LibCard",R,new(.5f,1),new(0,-74),new(652,92),Yellow);
        revealPlate=hud.Picture("LibCard",R,new(.5f,1),new(0,-74),new(640,80),new Color(.07f,.16f,.13f,1));
        revealTitle=hud.Text("",revealPlate.transform,new(.5f,1),new(0,-22),new(600,30),22,Yellow); revealTitle.fontStyle=FontStyles.Bold;
        revealBody=hud.Text("",revealPlate.transform,new(.5f,0),new(0,24),new(600,30),19,ChalkC);
        titlePlate=hud.Picture("LibCard",R,new(.5f,1),new(0,-96),new(520,104),Board);
        title=hud.Text("",titlePlate.transform,new(.5f,1),new(0,-34),new(500,40),30,ChalkC); title.fontStyle=FontStyles.Bold;
        sub=hud.Text("",titlePlate.transform,new(.5f,0),new(0,24),new(500,26),17,new Color(.86f,.92f,.84f));
        top=Lid(true); bottom=Lid(false);
        Show(revealPlate,false); Circle(null,false); Show(titlePlate,false);
    }

    Image Lid(bool upper)
    {
        var i=new GameObject("Lid",typeof(RectTransform)).AddComponent<Image>();
        var r=i.rectTransform; r.SetParent(transform,false);
        r.anchorMin=r.anchorMax=new(.5f,upper?1:0); r.pivot=new(.5f,upper?1:0);
        r.sizeDelta=new(5000,0); i.color=new Color(.01f,.01f,.02f,1); i.raycastTarget=false;
        return i;
    }

    void Show(Image plate,bool on) { plate.gameObject.SetActive(on); if(plate==revealPlate) revealEdge.gameObject.SetActive(on); }

    internal void Period(int n,int passed,string hour)
    {
        period.text=n>0?$"第 {n} 節":"下課";
        room.text=n>0?$"EE-008　考場第 8 號　{hour}":"走廊　找 EE-008";
        for(int i=0;i<5;i++) pips[i].color=i<passed?Green:i==passed?new Color(1,1,1,.85f):new Color(1,1,1,.22f);
    }

    internal void Aim(bool target) { dot.color=target?Yellow:new Color(1,1,1,.8f); if(target) aimPulse=Mathf.Min(1,aimPulse+.2f); }

    internal void Reveal(string head,string body,Color accent,float seconds)
    {
        revealTitle.text=head; revealTitle.color=accent; revealEdge.color=accent; revealBody.text=body;
        float w=Mathf.Max(revealTitle.GetPreferredValues(head,1200,30).x,revealBody.GetPreferredValues(body,1200,30).x)+70;
        w=Mathf.Clamp(w,300,860);
        revealPlate.rectTransform.sizeDelta=new(w,80); revealEdge.rectTransform.sizeDelta=new(w+12,92);
        revealTitle.rectTransform.sizeDelta=revealBody.rectTransform.sizeDelta=new(w-30,30);
        revealAge=0; revealLife=seconds; Show(revealPlate,true);
    }
    internal bool Revealing => revealAge<revealLife;

    internal void Title(string big,string small,float seconds) { title.text=big; sub.text=small; titleAge=0; titleLife=seconds; Show(titlePlate,true); }

    /// 回放漏看的異常時，用粉筆圈起來；tag 是「剛才」或「原本」。null 收起來。
    internal void Circle(string tag,bool wrong)
    {
        chalk.gameObject.SetActive(tag!=null); ringTag.gameObject.SetActive(tag!=null); dot.gameObject.SetActive(tag==null);
        if(tag==null) return;
        if(ringTag.text!=tag || chalk.color.a<=0) ringAge=0;
        ringTag.text=tag; var c=wrong?Red:Green; chalk.color=c; ringTag.color=c;
    }

    /// 0 張開，1 闔上。
    internal void Lids(float close) => lids=Mathf.Clamp01(close);
    internal void Say(string text) => hud.Say(text);
    internal void Corner(bool on) { card.gameObject.SetActive(on); dot.gameObject.SetActive(on); }

    internal void Tick(float dt)
    {
        hud.Tick(dt);
        ringAge+=dt; chalk.rectTransform.localScale=Vector3.one*(1+.25f*Mathf.Exp(-ringAge*9)+.015f*Mathf.Sin(ringAge*5)); chalk.rectTransform.localRotation=Quaternion.Euler(0,0,-12+ringAge*5);
        revealAge+=dt; titleAge+=dt;
        float a=Mathf.Clamp01(Mathf.Min(revealAge*8,(revealLife-revealAge)*3));
        if(revealAge>revealLife) Show(revealPlate,false);
        revealPlate.rectTransform.localScale=revealEdge.rectTransform.localScale=Vector3.one*(1+.06f*Mathf.Exp(-revealAge*10));
        revealTitle.alpha=revealBody.alpha=a; revealPlate.color=new Color(.07f,.16f,.13f,a); var e=revealEdge.color; e.a=a; revealEdge.color=e;
        float b=Mathf.Clamp01(Mathf.Min(titleAge*4,(titleLife-titleAge)*2));
        if(titleAge>titleLife) Show(titlePlate,false);
        title.alpha=sub.alpha=b; titlePlate.color=new Color(Board.r,Board.g,Board.b,Board.a*b);
        aimPulse=Mathf.MoveTowards(aimPulse,0,dt*2);
        dot.rectTransform.sizeDelta=Vector2.one*(8+5*aimPulse);
        // 眼皮的邊緣用緩動，闔上時上下兩片在中間碰在一起。
        float h=Mathf.SmoothStep(0,1,lids)*430;
        top.rectTransform.sizeDelta=bottom.rectTransform.sizeDelta=new(5000,h);
    }
}
}
