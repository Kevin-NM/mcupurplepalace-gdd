using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.Level10_Society
{
/// 介面上可以點的按鈕；沒有 EventSystem，用滑鼠位置自己判斷。
internal sealed class Button10
{
    internal Image plate; internal TMP_Text label; internal Color tint; internal bool on=true;
    internal bool Hit(Vector2 p) => on && plate.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(plate.rectTransform,p,null);
}

/// 法庭介面：下方對話框與名牌、證詞標題、法槌信賴度、證物欄、追問與異議按鈕、異議字卡、集中線與判決章。
internal sealed class CourtHud : MonoBehaviour
{
    internal static readonly Color Navy=new(.05f,.06f,.15f,.93f), Gold=new(1,.80f,.36f), Cream=new(1,.97f,.90f), Mint=new(.52f,1,.64f), Thought=new(.66f,.86f,1), Red=new(.86f,.12f,.16f);
    internal StageHud hud;
    internal TMP_Text body, nameText, title, controls, tip, infoName, infoAbout, infoClue, counter;
    internal Image border, under, box, nameTab, next, titlePlate, info, bubble, focus, stamp, tipPlate;
    internal readonly Image[] gavels=new Image[5], slotIcons=new Image[3], dots=new Image[4];
    internal readonly Button10[] slots=new Button10[3];
    internal Button10 prev, nextBtn, press, look, objection, back;
    CanvasGroup group;
    RectTransform root;
    float bubbleAge=9, bubbleLife=1, bubbleX, bubbleSize=1, stampAge=9, focusAmount, gavelPulse;
    int lastTrust=5;
    internal int hover=-1;

    internal void Build()
    {
        hud=gameObject.AddComponent<StageHud>();
        hud.Build(Navy,Cream,"");
        hud.shoutHeight=150;
        root=new GameObject("Court UI",typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(transform,false); root.anchorMin=Vector2.zero; root.anchorMax=Vector2.one; root.offsetMin=root.offsetMax=Vector2.zero;
        group=root.gameObject.AddComponent<CanvasGroup>(); group.interactable=false; group.blocksRaycasts=false;
        var R=root.transform;
        focus=hud.Picture("LibFocus",R,Vector2.one*.5f,Vector2.zero,new(1600,900),new Color(1,1,1,0));
        // 對話框
        border=hud.Picture("LibCard",R,new(.5f,0),new(0,100),new(912,142),new Color(Gold.r,Gold.g,Gold.b,.9f));
        under=hud.Picture("LibCard",R,new(.5f,0),new(0,100),new(900,130),new Color(.03f,.04f,.10f,1));
        box=hud.Picture("LibCard",R,new(.5f,0),new(0,100),new(900,130),Navy);
        nameTab=hud.Picture("LibCard",box.transform,new(0,1),new(104,6),new(176,36),Gold,-1.5f);
        nameText=hud.Text("",nameTab.transform,Vector2.one*.5f,new(0,1),new(170,32),20,new Color(.08f,.07f,.16f));
        nameText.fontStyle=FontStyles.Bold;
        body=hud.Text("",box.transform,Vector2.one*.5f,new(0,-6),new(840,96),24,Cream,TextAlignmentOptions.TopLeft);
        body.enableWordWrapping=true; body.lineSpacing=6;
        next=hud.Picture("LibCard",box.transform,new(1,0),new(-26,22),new(16,16),Gold,45);
        prev=Btn(R,new(.5f,0),new(-484,100),new(44,60),"<",26,Navy);
        nextBtn=Btn(R,new(.5f,0),new(484,100),new(44,60),">",26,Navy);
        // 證詞標題與目前第幾句
        titlePlate=hud.Picture("LibCard",R,new(.5f,1),new(0,-30),new(460,40),Navy);
        title=hud.Text("",titlePlate.transform,Vector2.one*.5f,new(0,1),new(440,34),20,Gold);
        for(int i=0;i<4;i++) dots[i]=hud.Picture("LibCard",titlePlate.transform,new(.5f,0),new((i-1.5f)*22,-12),new(12,12),Color.gray);
        // 法槌信賴度
        var trust=hud.Picture("LibCard",R,new(0,1),new(158,-36),new(276,54),Navy);
        hud.Text("信賴度",trust.transform,new(0,.5f),new(36,0),new(64,24),14,Gold);
        for(int i=0;i<5;i++) gavels[i]=hud.Picture("LibGavelIcon",trust.transform,new(0,.5f),new(92+i*40,0),new(40,40),Gold);
        // 證物欄
        for(int i=0;i<3;i++)
        {
            var b=Btn(R,new(1,.5f),new(-76,140-i*114),new(124,104),"",13,Navy);
            slotIcons[i]=hud.Picture(CourtCase.items[i].icon,b.plate.transform,Vector2.one*.5f,new(0,12),new(62,62),Color.white);
            b.label.rectTransform.anchoredPosition=new(0,-36); b.label.text=CourtCase.items[i].name;
            hud.Text((i+1).ToString(),b.plate.transform,new(0,1),new(14,-14),new(20,20),14,Gold).fontStyle=FontStyles.Bold;
            slots[i]=b;
        }
        press=Btn(R,new(.5f,0),new(108,204),new(120,42),"追問　Q",18,Navy);
        look=Btn(R,new(.5f,0),new(240,204),new(120,42),"檢視　F",18,Navy);
        objection=Btn(R,new(.5f,0),new(388,206),new(160,50),"異議！ 空白鍵",19,Red);
        objection.label.fontStyle=FontStyles.Bold;
        back=Btn(R,new(1,.5f),new(-182,-118),new(160,42),"放回　右鍵",17,Navy);
        // 證物說明
        info=hud.Picture("LibCard",R,new(1,.5f),new(-182,74),new(320,250),Navy);
        infoName=hud.Text("",info.transform,new(.5f,1),new(0,-24),new(290,30),22,Gold); infoName.fontStyle=FontStyles.Bold;
        infoAbout=hud.Text("",info.transform,new(.5f,1),new(0,-86),new(290,82),17,Cream,TextAlignmentOptions.TopLeft); infoAbout.enableWordWrapping=true;
        infoClue=hud.Text("",info.transform,new(.5f,1),new(0,-176),new(290,90),17,Mint,TextAlignmentOptions.TopLeft); infoClue.enableWordWrapping=true;
        tipPlate=hud.Picture("LibCard",R,new(.5f,0),new(-450,202),new(400,36),new Color(.05f,.06f,.15f,.80f));
        tipPlate.rectTransform.pivot=new(0,.5f);
        tip=hud.Text("",tipPlate.transform,Vector2.one*.5f,new(0,1),new(390,30),16,Cream);
        counter=hud.Text("",R,new(.5f,1),new(0,-78),new(400,24),16,Cream); StageHud.Drop(counter,2);
        controls=hud.Text("",R,new(.5f,0),new(0,15),new(1240,22),14,new Color(1,1,1,.85f)); StageHud.Drop(controls,2);
        bubble=hud.Picture("LibObjection",R,Vector2.one*.5f,new(0,40),new(880,448),new Color(1,1,1,0));
        stamp=hud.Picture("LibInnocent",R,Vector2.one*.5f,new(0,70),new(620,349),new Color(1,1,1,0));
        Mode(false,false,false);
    }

    Button10 Btn(Transform parent,Vector2 anchor,Vector2 p,Vector2 size,string text,float points,Color c)
    {
        var b=new Button10{tint=c};
        b.plate=hud.Picture("LibCard",parent,anchor,p,size,c);
        b.label=hud.Text(text,b.plate.transform,Vector2.one*.5f,new(0,1),size,points,Cream);
        return b;
    }

    /// cross：詰問中；inspect：在看證物；record：顯示證物欄。
    internal void Mode(bool cross,bool inspect,bool record)
    {
        prev.plate.gameObject.SetActive(cross); nextBtn.plate.gameObject.SetActive(cross);
        press.plate.gameObject.SetActive(cross); look.plate.gameObject.SetActive(cross); objection.plate.gameObject.SetActive(cross);
        foreach(var d in dots) d.gameObject.SetActive(cross);
        foreach(var s in slots) s.plate.gameObject.SetActive(record && !inspect);
        info.gameObject.SetActive(inspect); back.plate.gameObject.SetActive(inspect);
    }

    internal void Speaker(string name,Color tab)
    {
        nameTab.gameObject.SetActive(name.Length>0);
        nameText.text=name; nameTab.color=tab;
        nameTab.rectTransform.sizeDelta=new(Mathf.Max(120,nameText.GetPreferredValues(name).x+40),36);
    }

    internal void Title(string text) { titlePlate.gameObject.SetActive(text.Length>0); title.text=text; titlePlate.rectTransform.sizeDelta=new(Mathf.Max(260,title.GetPreferredValues(text).x+60),40); }
    internal void Tip(string text)
    {
        tipPlate.gameObject.SetActive(text.Length>0);
        if(tip.text==text) return;
        tip.text=text;
        float w=Mathf.Min(520,tip.GetPreferredValues(text).x+36);
        tipPlate.rectTransform.sizeDelta=new(w,36); tip.rectTransform.sizeDelta=new(w-16,30);
    }
    internal void ShowBox(bool on) { box.gameObject.SetActive(on); under.gameObject.SetActive(on); border.gameObject.SetActive(on); }

    internal void Info(int id,bool found)
    {
        var e=CourtCase.items[id];
        infoName.text=e.name; infoAbout.text=e.about;
        infoClue.text=found?"★ "+e.clue:"<color=#9AA0B8>某一面好像藏著什麼……轉轉看。</color>";
    }

    internal void Pop(string sprite,float seconds=1.1f,float x=0,float size=1) { bubble.sprite=hud.Icon(sprite); bubbleAge=0; bubbleLife=seconds; bubbleX=x; bubbleSize=size; }
    internal void Stamp(string sprite) { stamp.sprite=hud.Icon(sprite); stampAge=0; }
    internal void HideStamp() => stampAge=99;
    internal void Focus(float amount) => focusAmount=Mathf.Max(focusAmount,amount);
    internal void Fade(float alpha) => group.alpha=alpha;

    internal void Tick(float dt,int trust,int line,int lines,int selected,bool canObject)
    {
        hud.Tick(dt);
        bubbleAge+=dt; stampAge+=dt;
        float pop=bubbleAge<.10f?Mathf.Lerp(1.8f,.95f,bubbleAge/.10f):Mathf.Lerp(.95f,1,(bubbleAge-.10f)*8);
        float shakeB=bubbleAge<.45f?(.45f-bubbleAge)*24:0;
        bubble.rectTransform.localScale=Vector3.one*pop*bubbleSize;
        bubble.rectTransform.anchoredPosition=new(bubbleX+Mathf.Sin(bubbleAge*90)*shakeB,60+Mathf.Cos(bubbleAge*77)*shakeB);
        bubble.color=new Color(1,1,1,Mathf.Clamp01((bubbleLife-bubbleAge)*6));
        float sp=stampAge<.14f?Mathf.Lerp(2.6f,.92f,stampAge/.14f):Mathf.Lerp(.92f,1,(stampAge-.14f)*6);
        stamp.rectTransform.localScale=Vector3.one*sp;
        stamp.color=new Color(1,1,1,stampAge<40?Mathf.Clamp01(stampAge*12):0);
        focusAmount=Mathf.MoveTowards(focusAmount,0,dt*1.4f);
        focus.color=new Color(1,1,1,Mathf.Clamp01(focusAmount)*.85f);
        focus.rectTransform.localScale=Vector3.one*(1+.04f*Mathf.Sin(Time.time*40));
        focus.rectTransform.localRotation=Quaternion.Euler(0,0,Random.Range(-1.5f,1.5f)*focusAmount);
        if(trust<lastTrust) gavelPulse=1;
        lastTrust=trust;
        gavelPulse=Mathf.MoveTowards(gavelPulse,0,dt*1.6f);
        for(int i=0;i<5;i++)
        {
            bool on=i<trust;
            gavels[i].color=on?(trust==1?Color.Lerp(Gold,Red,.5f+.5f*Mathf.Sin(Time.time*8)):Gold):new Color(.5f,.5f,.6f,.35f);
            gavels[i].rectTransform.localScale=Vector3.one*(i==trust?1+.6f*gavelPulse:on?1:.8f);
            gavels[i].rectTransform.localRotation=Quaternion.Euler(0,0,i==trust?gavelPulse*-40:0);
        }
        for(int i=0;i<4;i++)
        {
            dots[i].gameObject.SetActive(dots[i].gameObject.activeSelf && i<lines);
            dots[i].color=i==line?Gold:new Color(.55f,.58f,.70f);
            dots[i].rectTransform.anchoredPosition=new((i-(lines-1)*.5f)*22,-12);
        }
        for(int i=0;i<3;i++)
        {
            var s=slots[i]; bool pick=i==selected, over=i==hover;
            s.plate.color=pick?new Color(.55f,.36f,.08f,.96f):over?new Color(.14f,.16f,.32f,.95f):Navy;
            s.plate.rectTransform.localScale=Vector3.one*(pick?1.08f:over?1.04f:1);
        }
        objection.plate.color=canObject?Color.Lerp(Red,new Color(1,.35f,.3f),.5f+.5f*Mathf.Sin(Time.time*6)):new Color(.40f,.18f,.20f,.85f);
        next.color=new Color(Gold.r,Gold.g,Gold.b,.5f+.5f*Mathf.Sin(Time.time*7));
    }
}
}
