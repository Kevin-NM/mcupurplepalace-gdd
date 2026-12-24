using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.Level05_Gym
{
/// 體育館的介面：左上是現在在哪一區，右上是體力、獎牌與綠星。中間全部留給落腳點。
internal sealed class GymHud : MonoBehaviour
{
    internal static readonly Color Paper=new(1,.98f,.92f,.97f), Ink=new(.16f,.13f,.30f), Soft=new(.48f,.43f,.56f), Orange=new(.88f,.40f,.05f), Red=new(.86f,.20f,.16f), Gold=new(1,.76f,.24f), Green=new(.16f,.66f,.34f), Violet=new(.46f,.24f,.76f);
    internal StageHud hud; Image card, heartCard, countCard, titlePlate, titleEdge; TMP_Text place, number, coins, titleText, titleBody; readonly Image[] hearts=new Image[3], stars=new Image[3], pips=new Image[7]; readonly float[] beat=new float[3], shine=new float[3]; Image badge, medal; float titleAge=9, titleLife=1, coinPop; int shownHearts=3, shownCoins=-1, shownFlag=-1; bool playing; internal readonly List<(string name,TMP_Text text,RectTransform plate)> boxes=new();
    readonly Image[] pickEdge=new Image[2], pick=new Image[2]; readonly TMP_Text[] pickBody=new TMP_Text[2]; Image pickPlate; int picked;
    static readonly string[] Ways={"掉下去從剛剛站的地方接著跳\n機關與對手比較慢","掉下去回到旗子\n機關、對手與大浪都更快"};
    /// 上次玩到一半的那一種，寫出會從哪裡接著玩。
    internal void Kept(int which,int number,string name) { for(int i=0;i<2;i++) pickBody[i].text=i==which?$"{(Free.On?"從這裡開始":"接著上次玩")}\n{number}　{name}":Ways[i]; }
    void BuildChoice(Transform R)
    {
        var mid=Vector2.one*.5f; pickPlate=hud.Picture("LibCard",R,mid,new(0,-10),new(760,330),new Color(.14f,.08f,.28f,.90f)); var h=hud.Text("這次要玩哪一種？",pickPlate.transform,new(.5f,1),new(0,-40),new(600,44),30,Color.white); h.fontStyle=FontStyles.Bold;
        var info=new[]{("一般",Ways[0],Green),("困難",Ways[1],Red)}; for(int i=0;i<2;i++)
        {
            pickEdge[i]=hud.Picture("LibCard",pickPlate.transform,mid,new(i*350-175,-14),new(332,172),info[i].Item3); pick[i]=hud.Picture("LibCard",pickEdge[i].transform,mid,Vector2.zero,new(318,158),new Color(1,.98f,.92f,1)); var a=hud.Text(info[i].Item1,pick[i].transform,new(.5f,1),new(0,-40),new(290,46),34,info[i].Item3); a.fontStyle=FontStyles.Bold; var b=hud.Text(info[i].Item2,pick[i].transform,new(.5f,0),new(0,48),new(296,64),19,Ink); pickBody[i]=b;
            boxes.Add(("難度"+i,a,pick[i].rectTransform)); boxes.Add(("難度說明"+i,b,pick[i].rectTransform));
        }
        var tip=hud.Text(Thumbs.Say("← → 選擇　空白鍵 確定","點一下就開始"),pickPlate.transform,new(.5f,0),new(0,32),new(600,30),18,Color.white); boxes.Add(("選擇標題",h,pickPlate.rectTransform)); boxes.Add(("選擇提示",tip,pickPlate.rectTransform)); Choice(false,0);
    }
    /// 點到哪一種難度，沒有點到是 -1。
    internal int Hit(Vector2 p) { for(int i=0;i<2;i++) if(RectTransformUtility.RectangleContainsScreenPoint(pickEdge[i].rectTransform,p,null)) return i; return -1; }
    internal void Choice(bool on,int at) { pickPlate.gameObject.SetActive(on); picked=at; for(int i=0;i<2;i++) { pickEdge[i].color=new Color(pickEdge[i].color.r,pickEdge[i].color.g,pickEdge[i].color.b,i==at?1:.25f); pickEdge[i].rectTransform.localScale=Vector3.one*(i==at?1.05f:.94f); } }
    static readonly Color[] Tints={new(.19f,.44f,.84f),new(.92f,.48f,.10f),new(.86f,.26f,.20f),new(.16f,.13f,.30f),new(.06f,.54f,.56f),new(.18f,.60f,.38f),new(.46f,.27f,.76f)};

    internal void Build(string controls)
    {
        hud=gameObject.AddComponent<StageHud>(); hud.Build(Paper,Ink,controls); hud.shoutHeight=110; hud.tipTop=true; var R=transform; var mid=Vector2.one*.5f;
        var strip=hud.Picture("LibCard",R,new(.5f,0),new(0,20),new(640,25),new Color(.14f,.08f,.28f,.62f)); strip.transform.SetSiblingIndex(1); foreach(Transform t in R) if(t.TryGetComponent<TMP_Text>(out var q) && q.text==controls) t.SetSiblingIndex(2);
        card=hud.Picture("LibCard",R,new(0,1),new(122,-46),new(220,66),Paper); badge=hud.Picture("LibCard",card.transform,new(0,.5f),new(34,0),new(46,46),Tints[0]); number=hud.Text("1",badge.transform,mid,new(0,1),new(42,42),28,Color.white); number.fontStyle=FontStyles.Bold; place=hud.Text("",card.transform,new(.5f,1),new(28,-23),new(140,28),21,Ink,TextAlignmentOptions.Left); place.fontStyle=FontStyles.Bold; for(int i=0;i<7;i++) pips[i]=hud.Picture("LibCard",card.transform,new(0,0),new(72+i*19,17),new(13,9),Soft);
        heartCard=hud.Picture("LibCard",R,new(1,1),new(-88,-40),new(152,54),Paper); for(int i=0;i<3;i++) hearts[i]=hud.Picture("LibHeart",heartCard.transform,mid,new((i-1)*44,0),new(37,37),Red);
        countCard=hud.Picture("LibCard",R,new(1,1),new(-112,-92),new(200,40),Paper); medal=hud.Picture("LibCard",countCard.transform,new(0,.5f),new(24,0),new(24,24),Gold); hud.Picture("LibStar",medal.transform,mid,Vector2.zero,new(17,17),Color.white); coins=hud.Text("0",countCard.transform,new(0,.5f),new(64,1),new(52,28),20,Ink,TextAlignmentOptions.Left); coins.fontStyle=FontStyles.Bold; for(int i=0;i<3;i++) stars[i]=hud.Picture("LibStar",countCard.transform,new(1,.5f),new(-82+i*30,0),new(29,29),Soft);
        titleEdge=hud.Picture("LibCard",R,new(.5f,1),new(0,-96),new(572,122),Violet); titlePlate=hud.Picture("LibCard",R,new(.5f,1),new(0,-96),new(560,110),new Color(1,.98f,.92f,1)); titleText=hud.Text("",titlePlate.transform,new(.5f,1),new(0,-36),new(520,44),30,Violet); titleText.fontStyle=FontStyles.Bold; titleBody=hud.Text("",titlePlate.transform,new(.5f,0),new(0,28),new(520,30),18,Ink);
        foreach(var t in new[]{place,coins,titleText,titleBody}) { t.enableAutoSizing=true; t.fontSizeMax=t.fontSize; t.fontSizeMin=t.fontSize*.6f; t.enableWordWrapping=false; }
        if(Thumbs.On) { var e=Thumbs.Edge; strip.gameObject.SetActive(false); card.rectTransform.anchoredPosition+=new Vector2(e.x+98,0); heartCard.rectTransform.anchoredPosition+=new Vector2(-e.z,0); countCard.rectTransform.anchoredPosition+=new Vector2(-e.z,0); titleBody.fontSize=titleBody.fontSizeMax=22; }
        void Box(string n,TMP_Text t,Image p) => boxes.Add((n,t,p.rectTransform)); Box("區名",place,card); Box("編號",number,badge); Box("獎牌",coins,countCard); Box("標題",titleText,titlePlate); Box("標題內文",titleBody,titlePlate); ShowTitle(false); Play(false); BuildChoice(R);
    }
    void ShowTitle(bool on) { titlePlate.gameObject.SetActive(on); titleEdge.gameObject.SetActive(on); }
    internal void Play(bool on) { playing=on; card.gameObject.SetActive(on); heartCard.gameObject.SetActive(on); countCard.gameObject.SetActive(on); if(!on) hud.Say(""); }
    internal void Status(GymSim s)
    {
        if(shownFlag!=s.flag) { shownFlag=s.flag; place.text=s.map.flags[s.flag].name; number.text=(s.flag+1).ToString(); badge.color=Tints[s.flag]; for(int i=0;i<7;i++) pips[i].color=i<=s.flag?Tints[i]:new Color(.80f,.76f,.80f); }
        for(int i=0;i<3;i++) if(i<shownHearts && i>=s.hp) beat[i]=1; else if(i>=shownHearts && i<s.hp) beat[i]=.6f; shownHearts=s.hp; for(int i=0;i<3;i++) hearts[i].color=i<s.hp?Red:new Color(.58f,.52f,.62f,.42f);
        if(shownCoins!=s.coinCount) { if(s.coinCount>shownCoins) coinPop=1; shownCoins=s.coinCount; coins.text=s.coinCount.ToString(); } for(int i=0;i<3;i++) stars[i].color=s.stars[i]?Green:new Color(.72f,.68f,.76f,.75f);
    }
    internal void Star(int i) => shine[i]=1;
    internal void Title(string head,string body,Color accent,float seconds)
    {
        if(head==null) { titleAge=99; ShowTitle(false); return; }
        titleText.text=head; titleText.color=accent; titleEdge.color=accent; titleBody.text=body; float w=Mathf.Clamp(Mathf.Max(titleText.GetPreferredValues(head,1200,44).x,titleBody.GetPreferredValues(body,1200,30).x)+80,380,680); titlePlate.rectTransform.sizeDelta=new(w,110); titleEdge.rectTransform.sizeDelta=new(w+12,122); titleText.rectTransform.sizeDelta=new(w-40,44); titleBody.rectTransform.sizeDelta=new(w-40,30); titleAge=0; titleLife=seconds; hud.Say(""); titleText.alpha=titleBody.alpha=0; var clear=titlePlate.color; clear.a=0; titlePlate.color=clear; clear=accent; clear.a=0; titleEdge.color=clear; ShowTitle(true);
    }
    /// 上面那一塊正被標題佔著，提示先不要出來。
    internal bool Busy => titlePlate.gameObject.activeSelf;
    internal static Color Tint(int i) => Tints[i];

    internal void Tick(float dt)
    {
        hud.Tick(dt); titleAge+=dt; coinPop=Mathf.MoveTowards(coinPop,0,dt*6); medal.rectTransform.localScale=Vector3.one*(1+.3f*coinPop); for(int i=0;i<3;i++) { beat[i]=Mathf.MoveTowards(beat[i],0,dt*1.4f); hearts[i].rectTransform.localScale=Vector3.one*(1+.6f*beat[i]*Mathf.Abs(Mathf.Sin(beat[i]*14))); shine[i]=Mathf.MoveTowards(shine[i],0,dt*.8f); stars[i].rectTransform.localScale=Vector3.one*(1+.8f*shine[i]*Mathf.Abs(Mathf.Cos(shine[i]*12))); }
        float v=Mathf.Clamp01(Mathf.Min(titleAge*6,(titleLife-titleAge)*4)); if(titleAge>titleLife && titlePlate.gameObject.activeSelf) ShowTitle(false); titlePlate.rectTransform.localScale=titleEdge.rectTransform.localScale=Vector3.one*(1+.08f*Mathf.Exp(-titleAge*10)); titleText.alpha=titleBody.alpha=v; var q=titlePlate.color; q.a=v; titlePlate.color=q; q=titleEdge.color; q.a=v; titleEdge.color=q;
    }

    /// 每段文字實際畫出來的範圍是否都在自己的底板裡、底板有沒有互相蓋到；測試用。
    internal List<string> Overflow()
    {
        var bad=new List<string>(); foreach(var (n,t,plate) in boxes)
        {
            if(!t.gameObject.activeInHierarchy || t.text.Length==0) continue; t.ForceMeshUpdate(); var b=t.textBounds; var r=plate.rect; r.xMin+=3; r.xMax-=3; r.yMin+=1; r.yMax-=1; foreach(var corner in new[]{b.min,b.max}) { var q=plate.InverseTransformPoint(t.rectTransform.TransformPoint(corner)); if(!r.Contains(new Vector2(q.x,q.y))) { bad.Add($"{n}「{t.text}」"); break; } }
        }
        var plates=new List<(string,Image)>{("區卡",card),("心",heartCard),("獎牌卡",countCard),("標題",titlePlate),("提示",hud.TipCard)}; plates.RemoveAll(p=>!p.Item2.gameObject.activeInHierarchy);
        foreach(var t in GetComponentsInChildren<TMP_Text>()) if(t.fontSize>80 && t.alpha>.05f && t.text.Length>0) { t.ForceMeshUpdate(); var b=t.textBounds; Vector3 lo=t.transform.TransformPoint(b.min), hi=t.transform.TransformPoint(b.max); var big=UnityEngine.Rect.MinMaxRect(Mathf.Min(lo.x,hi.x),Mathf.Min(lo.y,hi.y),Mathf.Max(lo.x,hi.x),Mathf.Max(lo.y,hi.y)); foreach(var (n,i) in plates) if(Rect(i).Overlaps(big)) bad.Add($"大字「{t.text}」蓋到{n}"); }
        for(int i=0;i<plates.Count;i++) for(int j=i+1;j<plates.Count;j++) if(Rect(plates[i].Item2).Overlaps(Rect(plates[j].Item2))) bad.Add(plates[i].Item1+"蓋到"+plates[j].Item1); return bad;
    }
    static Rect Rect(Image i) { var c=new Vector3[4]; i.rectTransform.GetWorldCorners(c); return new Rect(c[0].x,c[0].y,c[2].x-c[0].x,c[2].y-c[0].y); }
}
}
