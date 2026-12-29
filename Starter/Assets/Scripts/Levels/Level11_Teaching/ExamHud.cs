using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.Level11_Teaching
{
/// 考場介面：左上角小黑板（第幾節、七格進度、圖鑑張數）、準星、上方揭曉卡、規則牌、紫色字條、圖鑑與眨眼的眼皮。都縮在角落，不擋教室中央。
internal sealed class ExamHud : MonoBehaviour
{
    internal static readonly Color Board=new(.10f,.22f,.18f,.96f), ChalkC=new(.96f,.96f,.90f), Yellow=new(1,.88f,.42f), Green=new(.56f,1,.66f), Red=new(1,.52f,.50f);
    internal StageHud hud;
    TMP_Text period, room, ringTag, revealTitle, revealBody, title, sub;
    Image chalk, dot, card, revealPlate, revealEdge, titlePlate, top, bottom;
    readonly Image[] pips=new Image[ExamRun.Periods];
    TMP_Text count, slipText, slipSign, albumTitle; Image slip, album; readonly Image[] seals=new Image[ExamRun.Stamps]; readonly TMP_Text[] sealNames=new TMP_Text[ExamRun.Stamps];
    float revealAge=9, revealLife=1, titleAge=99, titleLife=1, slipAge, lids, aimPulse, ringAge;

    internal void Build(string controls)
    {
        hud=gameObject.AddComponent<StageHud>();
        hud.Build(Board,ChalkC,controls);
        hud.shoutHeight=150;
        // 磨石子地很花，底部操作說明墊一條深色底才讀得清楚
        foreach(var t in GetComponentsInChildren<TMP_Text>()) if(controls.Length>0 && t.text==controls) hud.Picture("LibCard",null,new(.5f,0),new(0,20),new(t.GetPreferredValues(controls,1200,26).x+36,27),new Color(.05f,.12f,.10f,.80f)).transform.SetAsFirstSibling();
        var R=transform;
        card=hud.Picture("LibCard",R,new(0,1),new(136,-62),new(240,98),Board); card.gameObject.SetActive(!Drill.On);
        room=hud.Text("EE-008　考場第 8 號",card.transform,new(.5f,1),new(0,-17),new(228,20),12.5f,new Color(.80f,.88f,.80f));
        period=hud.Text("",card.transform,new(.5f,.5f),new(-58,2),new(104,30),22,ChalkC);
        period.fontStyle=FontStyles.Bold;
        for(int i=0;i<pips.Length;i++) pips[i]=hud.Picture("LibCard",card.transform,new(.5f,.5f),new(8+i*16.5f,2),new(12,12),new Color(1,1,1,.25f));
        count=hud.Text("",card.transform,new(.5f,0),new(0,18),new(228,22),13.5f,Yellow);
        if(Thumbs.On)
        {
            // 觸控：左上角是暫停鍵、右上角有圖鑑鍵，小黑板只留第幾節與進度，字放大
            card.rectTransform.sizeDelta=new(232,84); card.rectTransform.anchoredPosition=new(Thumbs.Edge.x+220,-54); count.gameObject.SetActive(false);
            period.rectTransform.anchoredPosition=new(0,16); period.rectTransform.sizeDelta=new(220,34); period.fontSize=25; room.gameObject.SetActive(false); for(int i=0;i<pips.Length;i++) { pips[i].rectTransform.anchoredPosition=new((i-3)*26,-20); pips[i].rectTransform.sizeDelta=new(17,17); }
        }
        dot=hud.Picture("LibCard",R,Vector2.one*.5f,Vector2.zero,new(8,8),new Color(1,1,1,.8f));
        StageHud.Drop(dot,1);
        chalk=hud.Picture("LibRing",R,Vector2.one*.5f,Vector2.zero,new(330,330),new Color(1,.55f,.50f,0)); ringTag=hud.Text("",R,Vector2.one*.5f,new(0,-196),new(300,40),26,ChalkC); ringTag.fontStyle=FontStyles.Bold; StageHud.Drop(ringTag,2);
        revealEdge=hud.Picture("LibCard",R,new(.5f,1),new(0,-74),new(652,92),Yellow);
        revealPlate=hud.Picture("LibCard",R,new(.5f,1),new(0,-74),new(640,80),new Color(.07f,.16f,.13f,1));
        revealTitle=hud.Text("",revealPlate.transform,new(.5f,1),new(0,-22),new(600,30),Thumbs.Pick(22,27),Yellow); revealTitle.fontStyle=FontStyles.Bold;
        revealBody=hud.Text("",revealPlate.transform,new(.5f,0),new(0,24),new(600,30),Thumbs.Pick(19,23),ChalkC);
        titlePlate=hud.Picture("LibCard",R,new(.5f,1),new(0,-96),new(520,104),Board);
        title=hud.Text("",titlePlate.transform,new(.5f,1),new(0,-34),new(500,40),30,ChalkC); title.fontStyle=FontStyles.Bold;
                sub=hud.Text("",titlePlate.transform,new(.5f,0),new(0,28),new(500,30),Thumbs.Pick(20,24),new Color(.86f,.92f,.84f));
        top=Lid(true); bottom=Lid(false);
        slip=hud.Picture("LibCard",R,Vector2.one*.5f,Vector2.zero,new(700,210),new Color(.95f,.92f,.98f,1),-2.5f);
        var tag=hud.Text("撿到一張紫色的字條",slip.transform,new(.5f,1),new(0,-34),new(640,28),Thumbs.Pick(17,22),new Color(.42f,.34f,.52f)); tag.fontStyle=FontStyles.Bold;
        slipText=hud.Text("",slip.transform,Vector2.one*.5f,new(0,2),new(640,60),29,new Color(.40f,.16f,.60f)); slipText.fontStyle=FontStyles.Bold;
        slipSign=hud.Text("第 8 號",slip.transform,new(1,0),new(-90,32),new(140,30),21,new Color(.40f,.16f,.60f));
        Album(); Show(slip,false);
        Show(revealPlate,false); Circle(null,false); Show(titlePlate,false);
    }

    /// 圖鑑：抓到過的怪事蓋章，沒抓到的只有問號。
    void Album()
    {
        album=hud.Picture("LibCard",transform,Vector2.one*.5f,Vector2.zero,new(1180,640),new Color(.07f,.16f,.13f,.98f));
        albumTitle=hud.Text("",album.transform,new(.5f,1),new(0,-30),new(1100,36),25,Yellow); albumTitle.fontStyle=FontStyles.Bold;
        for(int i=0;i<ExamRun.Stamps;i++)
        {
            var at=new Vector2(-516+(i%9)*129,226-(i/9)*95);
            var cell=hud.Picture("LibCard",album.transform,Vector2.one*.5f,at,new(123,88),new Color(1,1,1,.07f)); seals[i]=hud.Picture("LibRing",cell.transform,Vector2.one*.5f,new(0,14),new(50,50),Color.clear,-14+(i*37)%28);
            var n=hud.Text("",cell.transform,Vector2.one*.5f,new(0,-28),new(119,Thumbs.Pick(24,30)),15,ChalkC); n.enableAutoSizing=true; n.fontSizeMax=Thumbs.Pick(15,21); n.fontSizeMin=Thumbs.Pick(10,14); n.enableWordWrapping=false; sealNames[i]=n;
            var m=hud.Text("",cell.transform,Vector2.one*.5f,new(0,14),new(60,40),21,ChalkC); m.name="Mark"; m.fontStyle=FontStyles.Bold;
        }
        Show(album,false);
    }
    internal bool Reading => album.gameObject.activeSelf;
    internal void Album(bool on,System.Collections.Generic.ICollection<int> have,System.Func<int,string> names)
    {
        Show(album,on); if(!on) return;
        albumTitle.text=$"考場怪事圖鑑　{have.Count}／{ExamRun.Stamps}　　{Thumbs.Say("按 Tab 關閉","點一下關閉")}";
        for(int i=0;i<ExamRun.Stamps;i++)
        {
            bool got=have.Contains(i); seals[i].color=got?Red:Color.clear; var mark=seals[i].transform.parent.Find("Mark").GetComponent<TMP_Text>(); mark.text=got?"抓":"？"; mark.color=got?Red:new Color(1,1,1,.28f); sealNames[i].text=got?names(i):"還沒遇到"; sealNames[i].color=got?ChalkC:new Color(1,1,1,.38f);
        }
    }
    internal void Count(int have) => count.text=$"圖鑑 {have}／{ExamRun.Stamps}　Tab 打開";

    /// 閉著眼睛的時候看到的紫色字條；null 收起來。
    internal bool Slipping => slip.gameObject.activeSelf;
    internal void Slip(string text) { Show(slip,text!=null); if(text!=null) { slipText.text=text; slipAge=0; } }

    Image Lid(bool upper)
    {
        var i=new GameObject("Lid",typeof(RectTransform)).AddComponent<Image>();
        var r=i.rectTransform; r.SetParent(transform,false);
        r.anchorMin=r.anchorMax=new(.5f,upper?1:0); r.pivot=new(.5f,upper?1:0);
        r.sizeDelta=new(5000,0); i.color=new Color(.01f,.01f,.02f,1); i.raycastTarget=false;
        return i;
    }

    void Show(Image plate,bool on) { plate.gameObject.SetActive(on); if(plate==revealPlate) revealEdge.gameObject.SetActive(on); }

    /// n 是第幾節，0 是下課；passed 是已經考完幾節。
    internal void Period(int n,int passed,string hour,string place)
    {
        period.text=n>0?$"第 {n} 節":"下課"; if(Thumbs.On) period.text+="　"+hour;
        room.text=$"{place}　{hour}";
        for(int i=0;i<pips.Length;i++) pips[i].color=i<passed?Green:i==passed && n>0?new Color(1,1,1,.85f):new Color(1,1,1,.22f);
    }

    internal void Aim(bool target) { dot.color=target?Yellow:new Color(1,1,1,.8f); if(target) aimPulse=Mathf.Min(1,aimPulse+.2f); }

    internal void Reveal(string head,string body,Color accent,float seconds)
    {
        revealTitle.text=head; revealTitle.color=accent; revealEdge.color=accent; revealBody.text=body;
        float w=Mathf.Max(revealTitle.GetPreferredValues(head,1200,30).x,revealBody.GetPreferredValues(body,1200,30).x)+70;
        w=Mathf.Clamp(w,300,Thumbs.Pick(860,960)); float h=Thumbs.Pick(80,94);
        revealPlate.rectTransform.sizeDelta=new(w,h); revealEdge.rectTransform.sizeDelta=new(w+12,h+12);
        revealTitle.rectTransform.sizeDelta=revealBody.rectTransform.sizeDelta=new(w-30,30);
        revealAge=0; revealLife=seconds; Show(revealPlate,true);
    }
    internal bool Revealing => revealAge<revealLife;

    /// 上方的規則牌；wait 是等揭曉卡先收起來的秒數。
    internal void Title(string big,string small,float seconds,float wait=0)
    {
        title.text=big; sub.text=small; titleAge=-wait; titleLife=seconds; Show(titlePlate,wait<=0);
        float w=Mathf.Clamp(Mathf.Max(title.GetPreferredValues(big,1200,40).x,sub.GetPreferredValues(small,1200,30).x)+80,380,Thumbs.Pick(900,960)); titlePlate.rectTransform.sizeDelta=new(w,108); title.rectTransform.sizeDelta=new(w-30,40); sub.rectTransform.sizeDelta=new(w-30,30);
    }
    internal bool Titling => titleAge<titleLife;
    internal void NoTitle() { titleAge=99; Show(titlePlate,false); }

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
    bool cardOn=true;
    internal void Corner(bool on) { on&=!Drill.On; cardOn=on; card.gameObject.SetActive(on); dot.gameObject.SetActive(on); }

    internal void Tick(float dt)
    {
        hud.Tick(dt);
        ringAge+=dt; chalk.rectTransform.localScale=Vector3.one*(1+.25f*Mathf.Exp(-ringAge*9)+.015f*Mathf.Sin(ringAge*5)); chalk.rectTransform.localRotation=Quaternion.Euler(0,0,-12+ringAge*5);
        revealAge+=dt; titleAge+=dt; if(Thumbs.On && cardOn && !Drill.On) card.gameObject.SetActive(!(Revealing || Titling && titleAge>0));      // 上方的牌子出現時讓開
        float a=Mathf.Clamp01(Mathf.Min(revealAge*8,(revealLife-revealAge)*3));
        if(revealAge>revealLife) Show(revealPlate,false);
        revealPlate.rectTransform.localScale=revealEdge.rectTransform.localScale=Vector3.one*(1+.06f*Mathf.Exp(-revealAge*10));
        revealTitle.alpha=revealBody.alpha=a; revealPlate.color=new Color(.07f,.16f,.13f,a); var e=revealEdge.color; e.a=a; revealEdge.color=e;
        float b=Mathf.Clamp01(Mathf.Min(titleAge*4,(titleLife-titleAge)*2));
        if(titleAge>titleLife) Show(titlePlate,false); else if(titleAge>0 && !titlePlate.gameObject.activeSelf) Show(titlePlate,true);
        slipAge+=dt; if(slip.gameObject.activeSelf) { slip.rectTransform.localScale=Vector3.one*(1+.10f*Mathf.Exp(-slipAge*9)); slip.rectTransform.anchoredPosition=new(0,5*Mathf.Sin(slipAge*1.6f)); }
        title.alpha=sub.alpha=b; titlePlate.color=new Color(Board.r,Board.g,Board.b,Board.a*b);
        aimPulse=Mathf.MoveTowards(aimPulse,0,dt*2);
        dot.rectTransform.sizeDelta=Vector2.one*(8+5*aimPulse);
        // 眼皮的邊緣用緩動，闔上時上下兩片在中間碰在一起。
        float h=Mathf.SmoothStep(0,1,lids)*430;
        top.rectTransform.sizeDelta=bottom.rectTransform.sizeDelta=new(5000,h);
    }
}
}
