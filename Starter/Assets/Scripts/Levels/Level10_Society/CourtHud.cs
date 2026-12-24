using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.Level10_Society
{
/// 介面上可以點的按鈕；沒有 EventSystem，用滑鼠位置自己判斷。
internal sealed class Button10
{
    internal Image plate, icon; internal TMP_Text label; internal Color tint;
    internal bool Hit(Vector2 p) => plate.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(plate.rectTransform,p,null);
    internal bool On { set => plate.gameObject.SetActive(value); }
}

/// 法庭介面：對話框、證詞標題、信賴度、詰問按鈕、選擇題、法庭記錄、對話紀錄、章節牌、拿到證物的牌子、調查的標記與字卡。
internal sealed class CourtHud : MonoBehaviour
{
    internal static readonly Color Navy=new(.05f,.06f,.15f,.94f), Deep=new(.03f,.04f,.10f,1), Gold=new(1,.80f,.36f), Cream=new(1,.97f,.90f), Mint=new(.52f,1,.64f), Thought=new(.66f,.86f,1), Red=new(.86f,.12f,.16f), Dim=new(.60f,.63f,.74f);
    internal StageHud hud;
    internal TMP_Text body, nameText, title, controls, tip;
    internal Image border, under, box, nameTab, next, titlePlate, bubble, focus, stamp, tipPlate;
    internal readonly Image[] gavels=new Image[5], dots=new Image[6];
    internal Button10 prev, nextBtn, press, open, present;
    CanvasGroup group;
    RectTransform root;
    Image trustPlate;
    float bubbleAge=9, bubbleLife=1, bubbleX, bubbleSize=1, stampAge=99, focusAmount, gavelPulse;
    int lastTrust=5;

    internal void Build()
    {
        hud=gameObject.AddComponent<StageHud>();
        hud.Build(Navy,Cream,"");
        hud.shoutHeight=215;
        root=new GameObject("Court UI",typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(transform,false); root.anchorMin=Vector2.zero; root.anchorMax=Vector2.one; root.offsetMin=root.offsetMax=Vector2.zero;
        group=root.gameObject.AddComponent<CanvasGroup>(); group.interactable=false; group.blocksRaycasts=false;
        var R=root.transform;
        focus=hud.Picture("LibFocus",R,Vector2.one*.5f,Vector2.zero,new(1600,900),new Color(1,1,1,0));
        BuildMarkers(R);
        // 對話框
        border=hud.Picture("LibCard",R,new(.5f,0),new(0,106),new(944,152),new Color(Gold.r,Gold.g,Gold.b,.9f));
        under=hud.Picture("LibCard",R,new(.5f,0),new(0,106),new(932,140),Deep);
        box=hud.Picture("LibCard",R,new(.5f,0),new(0,106),new(932,140),Navy);
        nameTab=hud.Picture("LibCard",box.transform,new(0,1),new(104,6),new(176,36),Gold,-1.5f);
        nameText=hud.Text("",nameTab.transform,Vector2.one*.5f,new(0,1),new(170,32),20,new Color(.08f,.07f,.16f));
        nameText.fontStyle=FontStyles.Bold;
        body=hud.Text("",box.transform,Vector2.one*.5f,new(0,-7),new(864,108),25,Cream,TextAlignmentOptions.TopLeft);
        body.enableWordWrapping=true; body.lineSpacing=4; body.richText=true;
        next=hud.Picture("LibCard",box.transform,new(1,0),new(-24,20),new(16,16),Gold,45);
        prev=Btn(R,new(.5f,0),new(-500,106),new(44,60),"<",26,Navy);
        nextBtn=Btn(R,new(.5f,0),new(500,106),new(44,60),">",26,Navy);
        titlePlate=hud.Picture("LibCard",R,new(.5f,1),new(0,-30),new(460,40),Navy);
        title=hud.Text("",titlePlate.transform,Vector2.one*.5f,new(0,1),new(440,34),20,Gold);
        for(int i=0;i<dots.Length;i++) dots[i]=hud.Picture("LibCard",titlePlate.transform,new(.5f,0),new(0,-12),new(12,12),Color.gray);
        trustPlate=hud.Picture("LibCard",R,new(0,1),new(158,-36),new(276,54),Navy);
        trustWord=hud.Text("信賴度",trustPlate.transform,new(0,.5f),new(36,0),new(64,24),14,Gold);
        for(int i=0;i<5;i++) gavels[i]=hud.Picture("LibGavelIcon",trustPlate.transform,new(0,.5f),new(92+i*40,0),new(40,40),Gold);
        press=Btn(R,new(.5f,0),new(30,212),new(140,46),"追問　Q",20,new Color(.10f,.26f,.56f,.96f));
        open=Btn(R,new(.5f,0),new(192,212),new(168,46),"法庭記錄　Tab",18,Navy);
        present=Btn(R,new(.5f,0),new(376,214),new(184,52),"出示證物　E",20,Red);
        press.label.fontStyle=present.label.fontStyle=FontStyles.Bold;
        tipPlate=hud.Picture("LibCard",R,new(.5f,0),new(-466,230),new(400,36),new Color(.05f,.06f,.15f,.80f));
        tipPlate.rectTransform.pivot=new(0,.5f);
        tip=hud.Text("",tipPlate.transform,Vector2.one*.5f,new(0,1),new(390,30),16,Cream);
        controls=hud.Text("",R,new(.5f,0),new(0,15),new(1240,22),14,new Color(1,1,1,.85f)); StageHud.Drop(controls,2);
        BuildInfo(R); BuildCards(R); BuildChoice(R); BuildRecord(R); BuildLog(R);
        bubble=hud.Picture("LibObjection",R,Vector2.one*.5f,new(0,40),new(880,448),new Color(1,1,1,0));
        stamp=hud.Picture("LibInnocent",R,Vector2.one*.5f,new(0,70),new(620,349),new Color(1,1,1,0));
        cry=hud.Text("",R,new(.5f,0),new(0,150),new(1180,80),46,Gold); cry.fontStyle=FontStyles.Bold; StageHud.Drop(cry,4); Cry("");
        if(Thumbs.On) Roomy();
        Cross(false); Trust(false); ShowBox(false); Tip(""); Title("");
    }

    /// 觸控：按鈕與字放大，左上讓給暫停鍵，右上讓給記錄與對話。
    void Roomy()
    {
        edge=Thumbs.Edge; void Set(Button10 b,Vector2 p,Vector2 size,float points,string text=null) { b.plate.rectTransform.anchoredPosition=p; b.plate.rectTransform.sizeDelta=size; b.label.rectTransform.sizeDelta=size-new Vector2(10,4); b.label.fontSize=points; if(text!=null) b.label.text=text; }
        Set(prev,new(-528,106),new(88,124),40); Set(nextBtn,new(528,106),new(88,124),40); Set(press,new(56,228),new(148,70),25,"追問"); Set(open,new(228,228),new(176,70),23,"法庭記錄"); Set(present,new(424,230),new(196,76),25);
        trustPlate.rectTransform.anchoredPosition=new(edge.x+252,-46); trustWord.fontSize=18; body.fontSize=27; nameText.fontSize=22; tip.fontSize=20; tipPlate.rectTransform.anchoredPosition=new(-466,228);
        info.rectTransform.sizeDelta=new(384,300); info.rectTransform.anchoredPosition=new(-216-edge.z,92); infoName.fontSize=26; foreach(var t in new[]{infoAbout,infoClue}) { t.fontSize=22; t.rectTransform.sizeDelta=new(350,110); } infoAbout.rectTransform.anchoredPosition=new(0,-108); infoClue.rectTransform.anchoredPosition=new(0,-228);
        Set(back,new(-216-edge.z,-104),new(220,66),25,"放回"); question.fontSize=27; foreach(var p in picks) p.label.fontSize=25;
        Set(tabItems,new(104,-40),new(150,56),24); Set(tabPeople,new(264,-40),new(150,56),24); Set(view,new(150,46),new(230,68),24,"拿起來看"); Set(confirm,new(426,46),new(290,70),26); Set(close,new(-44,-42),new(76,70),28); recKeys.gameObject.SetActive(false); foreach(var s in slots) s.label.fontSize=19; recAbout.fontSize=recClue.fontSize=22; recAbout.rectTransform.anchoredPosition=new(0,-258);
        logText.fontSize=21; logKeys.fontSize=19; logKeys.text="上下滑動 往前往後　點一下 關閉"; place.fontSize=28; place.rectTransform.anchoredPosition=new(330+edge.x,268); giftSub.fontSize=20; foreach(var m in markers) m.label.fontSize=22;
    }
    Vector4 edge; TMP_Text trustWord; static string Key(string pc) => Thumbs.Say(pc,"");

    Button10 Btn(Transform parent,Vector2 anchor,Vector2 p,Vector2 size,string text,float points,Color c)
    {
        var b=new Button10{tint=c};
        b.plate=hud.Picture("LibCard",parent,anchor,p,size,c);
        b.label=hud.Text(text,b.plate.transform,Vector2.one*.5f,new(0,1),size-new Vector2(10,4),points,Cream);
        return b;
    }

    // ---------------------------------------------------------------- 對話與詰問
    /// 詰問中才有的東西：前後句、追問、出示。aim 是最後那一段，出示換成用手指。
    internal void Cross(bool on,bool aim=false)
    {
        prev.On=nextBtn.On=press.On=open.On=present.On=on;
        present.label.text=(aim?"指給大家看":"出示證物")+Key("　E");
        if(!on) foreach(var d in dots) d.gameObject.SetActive(false);
    }
    internal void Trust(bool on) => trustPlate.gameObject.SetActive(on);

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
        float w=Mathf.Min(Thumbs.Pick(430,620),tip.GetPreferredValues(text).x+36);
        tipPlate.rectTransform.sizeDelta=new(w,36); tip.rectTransform.sizeDelta=new(w-16,30);
    }
    /// 從法庭記錄拿起證物細看時，先把對話框、信賴度和詰問按鈕收起來。只改透明度，放回去就是原樣。
    internal void Quiet(bool on)
    {
        foreach(var g in new[]{border,under,box,trustPlate,titlePlate,tipPlate,prev.plate,nextBtn.plate,press.plate,open.plate,present.plate})
        { if(!g.TryGetComponent<CanvasGroup>(out var c)) c=g.gameObject.AddComponent<CanvasGroup>(); c.alpha=on?0:1; }
        place.gameObject.SetActive(false); if(on) placeAge=99;
    }
    /// 說明框左邊留給證物的空位，用畫面比例表示。quiet 是其他介面都收起來的時候。
    internal Rect Room(bool quiet)
    {
        var s=root.rect.size; return Rect.MinMaxRect((36+edge.x)/s.x,(quiet?44:258)/s.y,(s.x-Thumbs.Pick(396,436)-edge.z)/s.x,1-(quiet?36:62)/s.y);
    }
    internal bool Boxed => box.gameObject.activeSelf;
    internal void ShowBox(bool on) { box.gameObject.SetActive(on); under.gameObject.SetActive(on); border.gameObject.SetActive(on); }

    // ---------------------------------------------------------------- 檢視證物時右邊的說明
    Image info; TMP_Text infoName, infoAbout, infoClue; internal Button10 back;
    void BuildInfo(Transform R)
    {
        info=hud.Picture("LibCard",R,new(1,.5f),new(-196,70),new(344,280),Navy);
        infoName=hud.Text("",info.transform,new(.5f,1),new(0,-26),new(310,32),23,Gold); infoName.fontStyle=FontStyles.Bold;
        infoAbout=hud.Text("",info.transform,new(.5f,1),new(0,-104),new(306,112),19,Cream,TextAlignmentOptions.TopLeft); infoAbout.enableWordWrapping=true;
        infoClue=hud.Text("",info.transform,new(.5f,1),new(0,-214),new(306,96),19,Mint,TextAlignmentOptions.TopLeft); infoClue.enableWordWrapping=true;
        back=Btn(R,new(1,.5f),new(-196,-100),new(180,42),"放回　右鍵",17,Navy); Info(null,false);
    }
    internal void Info(Item e,bool found,bool canClose=true)
    {
        info.gameObject.SetActive(e!=null); back.On=e!=null && canClose; if(e==null) return;
        infoName.text=e.name; infoAbout.text=e.about;
        infoClue.text=found?e.clue:"<color=#9AA0B8>某一面好像藏著什麼……轉轉看。</color>";
    }

    // ---------------------------------------------------------------- 牌子：章節、地點、拿到證物
    Image band, band2; TMP_Text chapterNo, chapterName, place; float bandAge=99, placeAge=99; string placeText="";
    Image gift, giftIcon; TMP_Text giftName, giftSub; float giftAge=99;
    void BuildCards(Transform R)
    {
        band=hud.Picture("LibCard",R,Vector2.one*.5f,new(0,20),new(2600,190),Deep); band2=hud.Picture("LibCard",band.transform,Vector2.one*.5f,new(0,0),new(2600,176),new Color(.09f,.11f,.27f,1));
        chapterNo=hud.Text("",band.transform,Vector2.one*.5f,new(0,42),new(900,44),28,Gold); chapterName=hud.Text("",band.transform,Vector2.one*.5f,new(0,-22),new(1100,80),58,Cream); chapterName.fontStyle=FontStyles.Bold;
        place=hud.Text("",R,new(0,0),new(330,268),new(560,90),25,Cream,TextAlignmentOptions.BottomLeft); StageHud.Drop(place,3);
        gift=hud.Picture("LibCard",R,new(.5f,1),new(0,-150),new(520,130),Gold); var g=hud.Picture("LibCard",gift.transform,Vector2.one*.5f,Vector2.zero,new(508,118),Navy); hud.Picture("LibCard",g.transform,new(0,.5f),new(66,0),new(96,96),new Color(.16f,.20f,.42f,1)); giftIcon=hud.Picture("LibIconTea",g.transform,new(0,.5f),new(66,0),new(84,84),Color.white);
        giftSub=hud.Text("收進法庭記錄",g.transform,new(0,.5f),new(312,28),new(360,28),18,Mint,TextAlignmentOptions.Left); giftName=hud.Text("",g.transform,new(0,.5f),new(312,-12),new(360,44),29,Cream,TextAlignmentOptions.Left); giftName.fontStyle=FontStyles.Bold;
    }
    internal void Chapter(string no,string name) { chapterNo.text=no; chapterName.text=name; bandAge=0; }
    internal bool ChapterShown => bandAge<3.1f;
    internal void SkipChapter() { if(bandAge>.4f) bandAge=Mathf.Max(bandAge,2.7f); }
    internal void Place(string text) { placeText=text; place.text=text; placeAge=0; }
    internal void Gift(Item e) { giftIcon.sprite=hud.Icon(e.icon); giftName.text=e.name; giftAge=0; }
    internal void GiftOff() => giftAge=Mathf.Max(giftAge,97);
    internal bool GiftShown => giftAge<1.1f;

    // ---------------------------------------------------------------- 選擇題
    internal readonly List<Button10> picks=new(); Image choice; TMP_Text question; internal int picked;
    void BuildChoice(Transform R)
    {
        choice=hud.Picture("LibCard",R,Vector2.one*.5f,new(0,70),new(700,330),new Color(.04f,.05f,.13f,.96f)); question=hud.Text("",choice.transform,new(.5f,1),new(0,-36),new(660,44),25,Gold); question.fontStyle=FontStyles.Bold;
        for(int i=0;i<4;i++) picks.Add(Btn(choice.transform,new(.5f,1),new(0,-102-i*66),new(600,56),"",23,Navy)); Choice(null,null);
    }
    internal void Choice(string ask,List<string> options)
    {
        choice.gameObject.SetActive(ask!=null); if(ask==null) return; question.text=ask; picked=0;
        for(int i=0;i<picks.Count;i++) { picks[i].On=i<options.Count; if(i<options.Count) picks[i].label.text=options[i]; }
        choice.rectTransform.sizeDelta=new(700,94+options.Count*66);
    }
    internal bool Choosing => choice.gameObject.activeSelf;

    // ---------------------------------------------------------------- 法庭記錄
    internal readonly List<Button10> slots=new(); internal Button10 tabItems, tabPeople, view, confirm, close; Image record, shade, big; TMP_Text recName, recAbout, recClue, recAsk, recKeys; readonly List<TMP_Text> slotNames=new();
    void BuildRecord(Transform R)
    {
        shade=hud.Picture("LibCard",R,Vector2.one*.5f,Vector2.zero,new(6000,6000),new Color(.02f,.02f,.07f,.72f));
        record=hud.Picture("LibCard",R,Vector2.one*.5f,new(0,6),new(1130,590),new Color(.80f,.60f,.28f,1)); var p=hud.Picture("LibCard",record.transform,Vector2.one*.5f,Vector2.zero,new(1116,576),new Color(.07f,.09f,.21f,1));
        var T=p.transform; recAsk=hud.Text("",T,new(.5f,1),new(190,-36),new(690,40),21,Gold);
        tabItems=Btn(T,new(0,1),new(104,-36),new(150,44),"證物",22,Navy); tabPeople=Btn(T,new(0,1),new(264,-36),new(150,44),"人物",22,Navy);
        for(int i=0;i<8;i++)
        {
            var b=Btn(T,new(0,1),new(110+(i%4)*158,-160-(i/4)*184),new(148,172),"",16,new Color(.12f,.15f,.32f,1)); b.icon=hud.Picture("LibIconTea",b.plate.transform,new(.5f,1),new(0,-66),new(108,108),Color.white);
            b.label.rectTransform.anchoredPosition=new(0,-62); b.label.rectTransform.sizeDelta=new(140,44); b.label.enableWordWrapping=true; slots.Add(b);
        }
        var d=hud.Picture("LibCard",T,new(1,.5f),new(-226,-14),new(420,432),new Color(.11f,.14f,.30f,1)); var D=d.transform;
        hud.Picture("LibCard",D,new(.5f,1),new(0,-84),new(150,140),new Color(.17f,.21f,.43f,1)); big=hud.Picture("LibIconTea",D,new(.5f,1),new(0,-84),new(128,128),Color.white);
        recName=hud.Text("",D,new(.5f,1),new(0,-178),new(390,38),26,Gold); recName.fontStyle=FontStyles.Bold;
        recAbout=hud.Text("",D,new(.5f,1),new(0,-262),new(380,116),20,Cream,TextAlignmentOptions.TopLeft); recAbout.enableWordWrapping=true;
        recClue=hud.Text("",D,new(.5f,1),new(0,-370),new(380,88),20,Mint,TextAlignmentOptions.TopLeft); recClue.enableWordWrapping=true;
        view=Btn(T,new(0,0),new(150,40),new(220,46),"拿起來看　F",19,new Color(.10f,.26f,.56f,1)); confirm=Btn(T,new(0,0),new(420,42),new(280,54),"就是這個！　E",23,Red); confirm.label.fontStyle=FontStyles.Bold; close=Btn(T,new(1,1),new(-34,-36),new(44,44),"X",22,Navy);
        recKeys=hud.Text("",T,new(1,0),new(-226,34),new(430,24),15,Dim); Record(null,false,false,null,0,false);
    }
    internal bool RecordOpen => record.gameObject.activeSelf;
    internal static string Portrait(Who w) => w switch { Who.Judge=>"LibCourtFaceJudge", Who.Eagle=>"LibCourtFaceEagle", Who.Ali=>"LibCourtFaceAli", Who.Goose=>"LibCourtFaceGoose", Who.Fox=>"LibCourtFaceFox", _=>"LibCourtFaceBear" };
    /// ask 有字時是要玩家挑一件（或一個人）出示。
    internal void Record(CourtFile f,bool people,bool presenting,string ask,int at,bool canView,bool must=false)
    {
        bool on=f!=null; record.gameObject.SetActive(on); shade.gameObject.SetActive(on); if(!on) return;
        int n=people?f.met.Count:f.items.Count;
        for(int i=0;i<8;i++)
        {
            slots[i].On=i<n; if(i>=n) continue;
            slots[i].icon.sprite=hud.Icon(people?Portrait(f.met[i]):f.script.items[f.items[i]].icon); slots[i].label.text=people?CourtScript.NameOf(f.met[i]):f.script.items[f.items[i]].name;
            slots[i].plate.color=i==at?new Color(.72f,.48f,.12f,1):new Color(.12f,.15f,.32f,1); slots[i].plate.rectTransform.localScale=Vector3.one*(i==at?1.04f:1);
        }
        tabItems.plate.color=people?Navy:new Color(.72f,.48f,.12f,1); tabPeople.plate.color=people?new Color(.72f,.48f,.12f,1):Navy;
        big.sprite=hud.Icon(people?Portrait(f.met[at]):f.script.items[f.items[at]].icon);
        if(people) { var (name,about)=f.script.people[f.met[at]][f.people[f.met[at]]]; recName.text=name; recAbout.text=about; recClue.text=""; }
        else { var e=f.script.items[f.items[at]]; recName.text=e.name; recAbout.text=e.about; recClue.text=f.turned.Contains(e.id) || !Hides(e.id)?e.clue:"<color=#9AA0B8>還有一面沒看清楚。</color>"; }
        recAsk.text=ask ?? "法庭記錄"; view.On=canView && !people; confirm.On=presenting; tabItems.On=!must || !people; tabPeople.On=!must || people; close.On=!must;
        confirm.label.text=(people?"就是這個人！":"就是這個！")+Key("　E");
        recKeys.text=must?"方向鍵 選擇　E 出示":presenting?"方向鍵 選擇　E 出示　Tab 返回":"方向鍵 選擇　Q 證物／人物　Tab 關閉";
    }
    /// 開庭前要自己找線索的三件，沒找到之前不寫出來。
    internal static bool Hides(string id) => id is "Tea" or "Card" or "Note";

    // ---------------------------------------------------------------- 對話紀錄
    Image log; TMP_Text logText, logKeys;
    void BuildLog(Transform R)
    {
        log=hud.Picture("LibCard",R,Vector2.one*.5f,new(0,6),new(980,600),new Color(.80f,.60f,.28f,1)); var p=hud.Picture("LibCard",log.transform,Vector2.one*.5f,Vector2.zero,new(966,586),new Color(.07f,.09f,.21f,1));
        hud.Text("對話紀錄",p.transform,new(.5f,1),new(0,-30),new(400,36),23,Gold); logText=hud.Text("",p.transform,Vector2.one*.5f,new(0,-6),new(900,480),19,Cream,TextAlignmentOptions.BottomLeft); logText.enableWordWrapping=true; logText.paragraphSpacing=12; logText.richText=true;
        logKeys=hud.Text("↑ ↓ 或滾輪 往前往後　H 關閉",p.transform,new(.5f,0),new(0,22),new(700,24),15,Dim); log.gameObject.SetActive(false);
    }
    internal bool LogOpen => log.gameObject.activeSelf;
    /// from 是最下面那一句。從那裡往上放，放得下幾句就放幾句。
    internal void Log(List<string> lines,int from)
    {
        log.gameObject.SetActive(lines!=null); shade.gameObject.SetActive(lines!=null || RecordOpen); if(lines==null) return;
        string t=""; for(int i=from;i>=0;i--) { string more=lines[i]+(t.Length>0?"\n":"")+t; if(logText.GetPreferredValues(more,900,9999).y>476) break; t=more; } logText.text=t;
    }

    // ---------------------------------------------------------------- 調查：標記與準心
    internal sealed class Marker { internal Image dot; internal Image plate; internal TMP_Text label; }
    internal readonly List<Marker> markers=new(); internal Image[] cross=new Image[4];
    void BuildMarkers(Transform R)
    {
        for(int i=0;i<12;i++)
        {
            var m=new Marker(); m.dot=hud.Picture("LibCard",R,Vector2.zero,Vector2.zero,new(18,18),Gold,45); m.plate=hud.Picture("LibCard",R,Vector2.zero,Vector2.zero,new(120,34),Navy); m.label=hud.Text("",m.plate.transform,Vector2.one*.5f,new(0,1),new(120,30),17,Cream); markers.Add(m);
        }
        for(int i=0;i<4;i++) cross[i]=hud.Picture("LibCard",R,Vector2.one*.5f,new Vector2(i==0?-26:i==1?26:0,i==2?26:i==3?-26:0),i<2?new(22,5):new(5,22),Gold);
        Markers(null,null,null,-1); Aim(false,false);
    }
    internal void Aim(bool on,bool over) { foreach(var c in cross) { c.gameObject.SetActive(on); c.color=over?new Color(1,.42f,.34f):Gold; } }
    /// at 是螢幕上的位置（z<0 不畫）；seen 是看過的，標記會變暗。
    internal void Markers(List<Vector3> at,List<string> names,List<bool> seen,int near)
    {
        float unit=1/root.lossyScale.x; for(int i=0;i<markers.Count;i++)
        {
            bool on=at!=null && i<at.Count && at[i].z>0; markers[i].dot.gameObject.SetActive(on); markers[i].plate.gameObject.SetActive(on && i==near); if(!on) continue;
            var p=new Vector2(at[i].x*unit,at[i].y*unit+4*Mathf.Sin(Time.time*4+i)); markers[i].dot.rectTransform.anchoredPosition=p; markers[i].dot.color=i==near?Gold:seen[i]?new Color(.7f,.72f,.85f,.45f):new Color(1,.80f,.36f,.92f); markers[i].dot.rectTransform.localScale=Vector3.one*(i==near?1.35f:seen[i]?.75f:1)*Thumbs.Pick(1,1.5f);
            if(i!=near) continue; markers[i].label.text=names[i]; float w=markers[i].label.GetPreferredValues(names[i]).x+36; markers[i].plate.rectTransform.sizeDelta=new(w,36); markers[i].label.rectTransform.sizeDelta=new(w-8,30); markers[i].plate.rectTransform.anchoredPosition=p+new Vector2(0,36);
        }
    }

    // ---------------------------------------------------------------- 大字與特效
    internal void Pop(string sprite,float seconds=1.1f,float x=0,float size=1) { bubble.sprite=hud.Icon(sprite); bubbleAge=0; bubbleLife=seconds; bubbleX=x; bubbleSize=size; }
    internal void Stamp(string sprite) { stamp.sprite=hud.Icon(sprite); stampAge=0; }
    internal void HideStamp() => stampAge=99;
    TMP_Text cry; float cryAge=99;
    /// 敲槌前喊的那一句，放在畫面下方。
    internal void Cry(string text) { cry.text=text; cryAge=0; cry.gameObject.SetActive(text.Length>0); }
    internal void Focus(float amount) => focusAmount=Mathf.Max(focusAmount,amount);
    internal void Fade(float alpha) => group.alpha=alpha;

    internal void Tick(float dt,int trust,int line,int lines)
    {
        hud.Tick(dt);
        if(Thumbs.On) { bool low=!Boxed && !present.plate.gameObject.activeSelf && !(info && info.gameObject.activeSelf); tipPlate.rectTransform.anchoredPosition=low?new(-tipPlate.rectTransform.sizeDelta.x*.5f,40):new(-466,228); }      // 走動時左下是搖桿，提示改放下面中間
        cryAge+=dt; cry.rectTransform.localScale=Vector3.one*(cryAge<.14f?Mathf.Lerp(1.5f,.97f,cryAge/.14f):1);
        bubbleAge+=dt; stampAge+=dt; bandAge+=dt; placeAge+=dt; giftAge+=dt;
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
        if(dt>0 && focusAmount>0) { focus.rectTransform.localScale=Vector3.one*(1+.04f*Mathf.Sin(Time.time*40)); focus.rectTransform.localRotation=Quaternion.Euler(0,0,Random.Range(-1.5f,1.5f)*focusAmount); }
        // 章節牌：從中間展開，停一下，再往兩邊收
        float b=bandAge<.28f?Mathf.SmoothStep(0,1,bandAge/.28f):bandAge>2.7f?1-Mathf.SmoothStep(0,1,(bandAge-2.7f)/.35f):1; band.gameObject.SetActive(b>0 && bandAge<3.1f); band.rectTransform.localScale=new(1,Mathf.Max(.001f,b),1);
        chapterName.rectTransform.anchoredPosition=new(Mathf.Lerp(60,-10,Mathf.Clamp01(bandAge/3)),-22); chapterNo.rectTransform.anchoredPosition=new(Mathf.Lerp(-40,10,Mathf.Clamp01(bandAge/3)),42);
        place.gameObject.SetActive(placeAge<4.4f); place.maxVisibleCharacters=(int)(placeAge*16); place.alpha=Mathf.Clamp01((4.4f-placeAge)*2);
        float gs=giftAge<.16f?Mathf.Lerp(.5f,1.08f,giftAge/.16f):Mathf.Lerp(1.08f,1,(giftAge-.16f)*8); gift.gameObject.SetActive(giftAge<97); gift.rectTransform.localScale=Vector3.one*gs;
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
        for(int i=0;i<dots.Length;i++)
        {
            dots[i].gameObject.SetActive(present.plate.gameObject.activeSelf && i<lines);
            dots[i].color=i==line?Gold:new Color(.55f,.58f,.70f);
            dots[i].rectTransform.anchoredPosition=new((i-(lines-1)*.5f)*22,-12);
        }
        for(int i=0;i<picks.Count;i++) { picks[i].plate.color=i==picked?new Color(.72f,.48f,.12f,1):new Color(.12f,.15f,.32f,1); picks[i].plate.rectTransform.localScale=Vector3.one*(i==picked?1.03f:1); }
        present.plate.color=Color.Lerp(Red,new Color(1,.35f,.3f),.35f+.35f*Mathf.Sin(Time.time*4)); confirm.plate.color=present.plate.color;
        next.color=new Color(Gold.r,Gold.g,Gold.b,.5f+.5f*Mathf.Sin(Time.time*7));
    }

    /// 測試用：哪些看得到的字超出自己的框。
    internal List<string> Overflow()
    {
        var bad=new List<string>(); foreach(var t in GetComponentsInChildren<TMP_Text>(false))
        {
            if(t.text.Length==0 || t.alpha<=.01f || !t.isActiveAndEnabled) continue; t.ForceMeshUpdate(); var s=t.textBounds.size; var r=t.rectTransform.rect; if(s.x>r.width+3 || s.y>r.height+3) bad.Add($"{t.text} {s.x:F0}x{s.y:F0} > {r.width:F0}x{r.height:F0}");
        }
        return bad;
    }
}
}
