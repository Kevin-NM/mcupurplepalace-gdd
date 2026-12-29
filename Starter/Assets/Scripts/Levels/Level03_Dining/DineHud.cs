using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.Level03_Dining
{
/// 送餐的介面：左上是現在的時段與還剩幾位客人，右上是心，下面是三種餐和上菜鈴。中間全部留給吧台。
internal sealed class DineHud : MonoBehaviour
{
    internal static readonly Color Paper=new(1,.98f,.92f,.97f), Ink=new(.24f,.14f,.13f), Soft=new(.54f,.43f,.38f), Orange=new(.86f,.36f,.06f), Red=new(.82f,.17f,.13f), Teal=new(.05f,.46f,.44f), Gold=new(1,.74f,.24f);
    static readonly Color[] DishInk={new(.17f,.46f,.27f),new(.78f,.18f,.13f),new(.14f,.38f,.70f)}; static readonly string[] DishName={"飯糰","湯麵","珍奶"}, Keys={"J","K","L"};
    internal StageHud hud; Image card, bar, fill, heartCard, oops, oopsIcon, titlePlate, titleEdge, fail, failEdge, veil, comboPlate; TMP_Text place, left, oopsText, titleText, titleBody, failHead, failBody, failKeys, comboText; readonly Image[] hearts=new Image[3]; readonly float[] beat=new float[3];
    readonly Image[] dish=new Image[3], dishEdge=new Image[3], dishPic=new Image[3]; readonly TMP_Text[] dishKey=new TMP_Text[3], dishName=new TMP_Text[3]; readonly float[] press=new float[3]; Image bell, bellFill, bellPic; TMP_Text bellKey, bellText; float bellPulse, bellShown; bool bellOn; TMP_Text pop; float popAge=9, popLife=1; Vector2 popAt;
    internal readonly List<(string name,TMP_Text text,RectTransform plate)> boxes=new(); float titleAge=9,titleLife=1,oopsLeft,oopsPulse,age,comboPop,shownFill; bool failing,playing; int shownHearts=3,shownCombo; Sprite bellSprite;

    internal void Build(string controls)
    {
        hud=gameObject.AddComponent<StageHud>(); hud.Build(Paper,Ink,controls); hud.shoutHeight=96; hud.tipTop=true; var R=transform; var mid=Vector2.one*.5f;
        var strip=hud.Picture("LibCard",R,new(.5f,0),new(0,20),new(690,25),new Color(.24f,.10f,.06f,.66f)); strip.transform.SetSiblingIndex(1); strip.enabled=!Thumbs.On; foreach(Transform t in R) if(t.TryGetComponent<TMP_Text>(out var q) && q.text==controls) t.SetSiblingIndex(2);
        card=hud.Picture("LibCard",R,new(0,1),new(136,-50),new(248,76),Paper); place=hud.Text("",card.transform,new(.5f,1),new(0,-23),new(222,28),19,Ink); place.fontStyle=FontStyles.Bold; bar=hud.Picture("LibCard",card.transform,new(0,0),new(76,20),new(124,12),new Color(.87f,.80f,.72f)); fill=hud.Picture("LibCard",bar.transform,new(0,.5f),new(6,0),new(12,12),Orange); left=hud.Text("",card.transform,new(1,0),new(-54,20),new(92,20),14,Soft,TextAlignmentOptions.Right);
        heartCard=hud.Picture("LibCard",R,new(1,1),new(-92,-46),new(160,62),Paper); for(int i=0;i<3;i++) hearts[i]=hud.Picture("LibHeart",heartCard.transform,mid,new((i-1)*46,0),new(40,40),Red);
        comboPlate=hud.Picture("LibCard",R,new(1,1),new(-92,-98),new(132,32),new Color(.94f,.50f,.10f,.96f)); comboText=hud.Text("",comboPlate.transform,mid,new(0,1),new(120,28),18,Color.white); comboText.fontStyle=FontStyles.Bold; comboPlate.gameObject.SetActive(false);
        for(int i=0;i<3;i++)
        {
            dishEdge[i]=hud.Picture("LibCard",R,new(.5f,0),new((i-1)*124-52,76),new(114,70),DishInk[i]); dish[i]=hud.Picture("LibCard",dishEdge[i].transform,mid,Vector2.zero,new(106,62),new Color(1,.985f,.94f,1)); dishPic[i]=hud.Picture("LibDineDish"+i,dish[i].transform,new(0,.5f),new(35,0),new(56,56),Color.white);
            dishKey[i]=hud.Text(Keys[i],dish[i].transform,new(1,1),new(-23,-18),new(34,32),25,DishInk[i]); dishKey[i].fontStyle=FontStyles.Bold; dishName[i]=hud.Text(DishName[i],dish[i].transform,new(1,0),new(-24,13),new(44,20),15,Ink); boxes.Add(("餐鍵"+i,dishKey[i],dish[i].rectTransform)); boxes.Add(("餐名"+i,dishName[i],dish[i].rectTransform));
        }
        bell=hud.Picture("LibCard",R,new(.5f,0),new(208,76),new(136,70),Paper); var well=hud.Picture("LibCard",bell.transform,new(0,0),new(68,12),new(112,10),new Color(.87f,.80f,.72f)); bellFill=hud.Picture("LibCard",well.transform,new(0,.5f),new(5,0),new(10,10),Gold); bellPic=hud.Picture("LibDineBell",bell.transform,new(0,.5f),new(32,8),new(42,42),Color.white); bellKey=hud.Text("空白鍵",bell.transform,new(1,1),new(-41,-17),new(70,24),17,Orange); bellKey.fontStyle=FontStyles.Bold; bellText=hud.Text("上菜鈴",bell.transform,new(1,1),new(-41,-37),new(70,20),14,Soft);
        oops=hud.Picture("LibCard",R,new(.5f,1),new(0,-64),new(320,60),Red); oopsText=hud.Text("",oops.transform,mid,new(0,1),new(300,50),24,Color.white); oopsText.fontStyle=FontStyles.Bold; oopsIcon=hud.Picture("LibDineDish0",oops.transform,new(1,.5f),new(-34,0),new(50,50),Color.white); oops.gameObject.SetActive(false);
        titleEdge=hud.Picture("LibCard",R,new(.5f,1),new(0,-96),new(572,122),Orange); titlePlate=hud.Picture("LibCard",R,new(.5f,1),new(0,-96),new(560,110),new Color(1,.98f,.92f,1)); titleText=hud.Text("",titlePlate.transform,new(.5f,1),new(0,-36),new(520,44),30,Orange); titleText.fontStyle=FontStyles.Bold; titleBody=hud.Text("",titlePlate.transform,new(.5f,0),new(0,28),new(520,30),18,Ink);
        veil=hud.Picture("LibCard",R,mid,Vector2.zero,new(6000,6000),new Color(.20f,.07f,.05f,.52f)); failEdge=hud.Picture("LibCard",R,mid,new(0,10),new(492,232),Red); fail=hud.Picture("LibCard",R,mid,new(0,10),new(480,220),new Color(1,.98f,.92f,1)); failHead=hud.Text("打烊了！",fail.transform,new(.5f,1),new(0,-44),new(440,50),36,Red); failHead.fontStyle=FontStyles.Bold; failBody=hud.Text("",fail.transform,mid,new(0,6),new(430,64),19,Ink); failKeys=hud.Text(Thumbs.Say("按空白鍵　這一段馬上重來","點一下　這一段馬上重來"),fail.transform,new(.5f,0),new(0,36),new(430,30),18,Orange); failKeys.fontStyle=FontStyles.Bold;
        pop=hud.Text("",R,mid,Vector2.zero,new(360,48),30,Gold); pop.fontStyle=FontStyles.Bold; StageHud.Drop(pop,3); pop.transform.SetSiblingIndex(3);
        foreach(var t in new[]{place,left,titleText,titleBody,failHead,failKeys,bellKey,bellText}) { t.enableAutoSizing=true; t.fontSizeMax=t.fontSize; t.fontSizeMin=t.fontSize*.6f; t.enableWordWrapping=false; }
        void Box(string n,TMP_Text t,Image p) => boxes.Add((n,t,p.rectTransform)); Box("時段",place,card); Box("剩幾位",left,card); Box("連段",comboText,comboPlate); Box("鈴鍵",bellKey,bell); Box("鈴",bellText,bell); Box("失誤",oopsText,oops); Box("標題",titleText,titlePlate); Box("標題內文",titleBody,titlePlate); Box("失敗",failHead,fail); Box("失敗說明",failBody,fail); Box("失敗按鍵",failKeys,fail); ShowTitle(false); Fail(null,null); if(Thumbs.On) Roomy(); Play(false,1,false);
    }

    /// 觸控：三種餐排在右下角、鈴在上面，都是真的按鍵。位置從右下角量起，和 ThumbPlan 用同一組數字。
    internal const float DishSize=134; internal static Vector2 DishAt(int i,int dishes) => new(82+(dishes-1-i)*142,88); internal static readonly Vector2 BellAt=new(82,238);
    static float Big => Thumbs.Pick(1,1.3f);
    void Roomy()
    {
        var e=Thumbs.Edge; card.rectTransform.localScale=heartCard.rectTransform.localScale=Vector3.one*1.3f; card.rectTransform.anchoredPosition=new(e.x+266,-62); heartCard.rectTransform.anchoredPosition=new(-e.z-116,-54); comboPlate.rectTransform.anchoredPosition=new(-e.z-116,-122); comboText.fontSize=22;
        titleBody.fontSize=titleBody.fontSizeMax=23; oopsText.fontSize=27; pop.fontSize=34;
        for(int i=0;i<3;i++)
        {
            var r=dishEdge[i].rectTransform; r.anchorMin=r.anchorMax=new(1,0); r.sizeDelta=Vector2.one*DishSize; dish[i].rectTransform.sizeDelta=Vector2.one*(DishSize-12); dishKey[i].gameObject.SetActive(false);
            var p=dishPic[i].rectTransform; p.anchorMin=p.anchorMax=Vector2.one*.5f; p.anchoredPosition=new(0,14); p.sizeDelta=new(84,84); var n=dishName[i].rectTransform; n.anchorMin=n.anchorMax=new(.5f,0); n.anchoredPosition=new(0,20); n.sizeDelta=new(110,30); dishName[i].fontSize=23; dishName[i].fontStyle=FontStyles.Bold;
        }
        var b=bell.rectTransform; b.anchorMin=b.anchorMax=new(1,0); b.sizeDelta=Vector2.one*DishSize; bellKey.gameObject.SetActive(false); var q=bellPic.rectTransform; q.anchorMin=q.anchorMax=Vector2.one*.5f; q.anchoredPosition=new(0,20); q.sizeDelta=new(70,70);
        var t=bellText.rectTransform; t.anchorMin=t.anchorMax=new(.5f,0); t.anchoredPosition=new(0,34); t.sizeDelta=new(120,28); bellText.fontSizeMax=bellText.fontSize=21;
    }
    void ShowTitle(bool on) { titlePlate.gameObject.SetActive(on); titleEdge.gameObject.SetActive(on); Cards(); }
    /// 觸控版的標題牌寬，出現時兩邊的小卡先收起來，才不會疊在一起。
    void Cards() { bool on=playing && !Drill.On && !(Thumbs.On && titlePlate.gameObject.activeSelf); card.gameObject.SetActive(on); heartCard.gameObject.SetActive(on); }
    internal void Play(bool on,int dishes,bool bells)
    {
        playing=on; Cards(); bellOn=on && bells; bell.gameObject.SetActive(bellOn); float width=dishes*124+(bells?150:0); for(int i=0;i<3;i++) { bool show=on && i<dishes; dishEdge[i].gameObject.SetActive(show); dishEdge[i].rectTransform.anchoredPosition=new(-width*.5f+62+i*124,76); } bell.rectTransform.anchoredPosition=new(width*.5f-72,76);
        if(Thumbs.On) { var e=Thumbs.Edge; for(int i=0;i<3;i++) { var at=DishAt(i,dishes); dishEdge[i].rectTransform.anchoredPosition=new(-e.z-at.x,e.y+at.y); } bell.rectTransform.anchoredPosition=new(-e.z-BellAt.x,e.y+BellAt.y); }
        if(!on) { oopsLeft=0; oops.gameObject.SetActive(false); comboPlate.gameObject.SetActive(false); hud.Say(""); }
    }
    internal void Status(string where,int guests,int total,int heartsLeft,int combo,float charge,bool ringing)
    {
        place.text=where; left.text=guests>0?$"還有 {guests} 位":"最後的碗"; float k=total>0?1-guests/(float)total:1; shownFill=Mathf.Lerp(shownFill,k,.12f); fill.rectTransform.sizeDelta=new(Mathf.Max(12,124*shownFill),12); fill.rectTransform.anchoredPosition=new(fill.rectTransform.sizeDelta.x*.5f,0);
        for(int i=0;i<3;i++) if(i<shownHearts && i>=heartsLeft) beat[i]=1; else if(i>=shownHearts && i<heartsLeft) beat[i]=.6f; shownHearts=heartsLeft; for(int i=0;i<3;i++) hearts[i].color=i<heartsLeft?Red:new Color(.62f,.52f,.48f,.42f);
        bool show=playing && combo>=6; if(comboPlate.gameObject.activeSelf!=show) comboPlate.gameObject.SetActive(show); if(combo!=shownCombo) { if(combo>shownCombo) comboPop=1; shownCombo=combo; comboText.text=$"連續 {combo}"; }
        if(bellOn) { bellShown=Mathf.Lerp(bellShown,charge,.2f); float w=Mathf.Max(10,112*bellShown); bellFill.rectTransform.sizeDelta=new(w,10); bellFill.rectTransform.anchoredPosition=new(w*.5f,0); bool full=charge>=1; bell.color=full?new Color(1,.88f,.46f,1):Paper; bellFill.color=full?Orange:Gold; bellKey.color=full?Orange:new Color(.62f,.52f,.46f); bellPulse=full||ringing?bellPulse+Time.deltaTime:0; bellPic.color=full||ringing?Color.white:new Color(1,1,1,.45f); bellPic.rectTransform.localRotation=Quaternion.Euler(0,0,full||ringing?12*Mathf.Sin(bellPulse*(ringing?34:9)):0); bell.rectTransform.localScale=Vector3.one*(full?1+.045f*Mathf.Abs(Mathf.Sin(bellPulse*4)):1); }
    }
    /// 遊玩中的一句稱讚：小小的，跳在主角頭上，不蓋到吧台。at 是畫面比例 0 到 1。
    internal void Pop(string text,Vector3 at,float seconds) { pop.text=text; popAge=0; popLife=seconds; var size=((RectTransform)transform).rect.size; popAt=new Vector2(Mathf.Clamp((at.x-.5f)*size.x,-size.x*.5f+190,size.x*.5f-190),(at.y-.5f)*size.y); }
    internal void Press(int i) { if(i>=0 && i<3) press[i]=1; }

    /// 出錯的原因，一句話加上圖。icon 是客人想要的那一種。
    internal void Oops(string text,int icon,float seconds)
    {
        hud.Say("");
        oopsText.text=text; oopsLeft=seconds; oopsPulse=1; oops.gameObject.SetActive(true); ShowTitle(false); bool pic=icon>=0; oopsIcon.gameObject.SetActive(pic); if(pic) oopsIcon.sprite=hud.Icon("LibDineDish"+icon); var w=oopsText.GetPreferredValues(text,900,50).x; oops.rectTransform.sizeDelta=new(w+48+(pic?54:0),58); oopsText.rectTransform.sizeDelta=new(w+12,46); oopsText.rectTransform.anchoredPosition=new(pic?-27:0,1);
    }
    internal string Said => oops.gameObject.activeSelf?oopsText.text:"";
    internal void Title(string head,string body,Color accent,float seconds)
    {
        titleText.text=head; titleText.color=accent; titleEdge.color=accent; titleBody.text=body; float w=Mathf.Clamp(Mathf.Max(titleText.GetPreferredValues(head,1200,44).x,titleBody.GetPreferredValues(body,1200,30).x)+80,380,Thumbs.Pick(700,860)); titlePlate.rectTransform.sizeDelta=new(w,110); titleEdge.rectTransform.sizeDelta=new(w+12,122); titleText.rectTransform.sizeDelta=new(w-40,44); titleBody.rectTransform.sizeDelta=new(w-40,30); titleAge=0; titleLife=seconds; hud.Say(""); titleText.alpha=titleBody.alpha=0; var clear=titlePlate.color; clear.a=0; titlePlate.color=clear; clear=accent; clear.a=0; titleEdge.color=clear; ShowTitle(true); oops.gameObject.SetActive(false); oopsLeft=0;
    }
    internal void Fail(string head,string body) { failing=body!=null; veil.gameObject.SetActive(failing); fail.gameObject.SetActive(failing); failEdge.gameObject.SetActive(failing); if(!failing) return; failHead.text=head; failBody.text=body; ShowTitle(false); oops.gameObject.SetActive(false); comboPlate.gameObject.SetActive(false); hud.Say(""); age=0; }
    internal bool Failing => failing;
    /// 上面那一塊正被標題或失誤原因佔著，提示先不要出來。
    internal bool Busy => titlePlate.gameObject.activeSelf || oops.gameObject.activeSelf || failing;

    internal void Tick(float dt)
    {
        hud.Tick(dt); popAge+=dt; pop.alpha=Mathf.Clamp01((popLife-popAge)*5); pop.rectTransform.anchoredPosition=popAt+Vector2.up*(34*(1-Mathf.Exp(-popAge*6))); pop.rectTransform.localScale=Vector3.one*(popAge<.1f?Mathf.Lerp(1.7f,1,popAge/.1f):1); age+=dt; titleAge+=dt; comboPop=Mathf.MoveTowards(comboPop,0,dt*5); comboPlate.rectTransform.localScale=Vector3.one*(1+.16f*comboPop); oopsPulse=Mathf.MoveTowards(oopsPulse,0,dt*3);
        for(int i=0;i<3;i++) { press[i]=Mathf.MoveTowards(press[i],0,dt*6); dishEdge[i].rectTransform.localScale=Vector3.one*(1+Thumbs.Pick(.10f,-.09f)*press[i]); beat[i]=Mathf.MoveTowards(beat[i],0,dt*1.4f); hearts[i].rectTransform.localScale=Vector3.one*(1+.7f*beat[i]*Mathf.Abs(Mathf.Sin(beat[i]*14))); }
        if(oopsLeft>0) { oopsLeft-=dt; oops.rectTransform.localScale=Vector3.one*(1+.18f*oopsPulse*Mathf.Abs(Mathf.Cos(oopsPulse*9))); if(oopsLeft<=0) oops.gameObject.SetActive(false); } if(failing) fail.rectTransform.localScale=failEdge.rectTransform.localScale=Vector3.one*(1+.12f*Mathf.Exp(-age*9))*Big;
        float v=Mathf.Clamp01(Mathf.Min(titleAge*6,(titleLife-titleAge)*4)); if(titleAge>titleLife && titlePlate.gameObject.activeSelf) ShowTitle(false); titlePlate.rectTransform.localScale=titleEdge.rectTransform.localScale=Vector3.one*(1+.08f*Mathf.Exp(-titleAge*10)); titleText.alpha=titleBody.alpha=v; var q=titlePlate.color; q.a=v; titlePlate.color=q; q=titleEdge.color; q.a=v; titleEdge.color=q;
    }

    /// 每段文字實際畫出來的範圍是否都在自己的底板裡、底板有沒有互相蓋到；測試用。
    internal List<string> Overflow()
    {
        var bad=new List<string>(); foreach(var (n,t,plate) in boxes)
        {
            if(!t.gameObject.activeInHierarchy || t.text.Length==0) continue; t.ForceMeshUpdate(); var b=t.textBounds; var r=plate.rect; r.xMin+=3; r.xMax-=3; r.yMin+=1; r.yMax-=1; foreach(var corner in new[]{b.min,b.max}) { var q=plate.InverseTransformPoint(t.rectTransform.TransformPoint(corner)); if(!r.Contains(new Vector2(q.x,q.y))) { bad.Add($"{n}「{t.text}」"); break; } }
        }
        var plates=new List<(string,Image)>{("時段卡",card),("心",heartCard),("連段",comboPlate),("鈴",bell),("失誤",oops),("標題",titlePlate),("失敗",fail),("提示",hud.TipCard)}; for(int i=0;i<3;i++) plates.Add(("餐"+i,dishEdge[i])); plates.RemoveAll(p=>!p.Item2.gameObject.activeInHierarchy);
        foreach(var t in GetComponentsInChildren<TMP_Text>()) if(t.fontSize>80 && t.alpha>.05f && t.text.Length>0) { t.ForceMeshUpdate(); var b=t.textBounds; Vector3 lo=t.transform.TransformPoint(b.min), hi=t.transform.TransformPoint(b.max); var big=UnityEngine.Rect.MinMaxRect(Mathf.Min(lo.x,hi.x),Mathf.Min(lo.y,hi.y),Mathf.Max(lo.x,hi.x),Mathf.Max(lo.y,hi.y)); foreach(var (n,i) in plates) if(Rect(i).Overlaps(big)) bad.Add($"大字「{t.text}」蓋到{n}"); }
        for(int i=0;i<plates.Count;i++) for(int j=i+1;j<plates.Count;j++) if(Rect(plates[i].Item2).Overlaps(Rect(plates[j].Item2))) bad.Add(plates[i].Item1+"蓋到"+plates[j].Item1); return bad;
    }
    static Rect Rect(Image i) { var c=new Vector3[4]; i.rectTransform.GetWorldCorners(c); return new Rect(c[0].x,c[0].y,c[2].x-c[0].x,c[2].y-c[0].y); }
}
}
