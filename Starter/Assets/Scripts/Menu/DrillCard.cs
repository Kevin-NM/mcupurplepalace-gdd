using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// 練習的畫面：排練框、右上角的緞帶、練習卡、陪練的小熊、蓋章與「好！」。
/// 版面、配色與動態照 Gemini Neon 的設計（tools/library_art/drill/look.md），圖是 PaperGate/Resources 的 LibDrill*。
/// 用不受慢動作影響的時間；暫停時停住。
internal sealed class DrillCard : MonoBehaviour
{
    // 以卡片中心為原點。卡片 750×138，右邊 210 是示範鍵的凹槽
    const float W=750, H=138, DemoX=260, TextX=-88, TextW=470;
    static readonly Color Soft=new Color32(91,68,120,255), Warn=new Color32(166,41,42,255);
    MenuPaper paper; RectTransform card, keys, slots, coachBox; Image coach, good, ribbon, glow, finger, ring; TextMeshProUGUI step, title, say; Sprite dash, edge; readonly List<Texture2D> paints=new();
    readonly List<Image> marks=new(), stamps=new(), stars=new(); readonly List<float> hit=new(); readonly List<Cap> caps=new();
    int all, beats=1; Vector2 home; float age, clock, bye=-1, praise=-1, joy, lean, thud, enter=9; string gesture="", shown; DrillStep now; bool hinted;
    sealed class Cap { internal RectTransform root; internal Image face, lit; internal TextMeshProUGUI word; internal int beat; internal bool hold, drag, sway; internal Vector2 at; }

    internal void Build(int steps,Vector2 shift)
    {
        all=steps; paper=new MenuPaper("Drill",790); paper.root.SetParent(transform,false);     // 在觸控鍵（800）下面
        Frame();
        ribbon=paper.Box(null,default,new(128,128),Color.white,"LibDrillCorner"); var r=ribbon.rectTransform; r.anchorMin=r.anchorMax=r.pivot=Vector2.one; r.anchoredPosition=Vector2.zero;
        card=paper.Group(null,"Card",default,new(W,H)); card.anchorMin=card.anchorMax=new(.5f,1); home=new Vector2(Thumbs.Pick(15,60),-H*.5f-18-Thumbs.Edge.w)+shift; card.anchoredPosition=home+Vector2.up*220; card.localScale=Vector3.one*Scale;
        paper.Box(card,Vector2.zero,new(W,H),Color.white,"LibDrillCard");
        var tag=paper.Box(card,new(-W*.5f+86,39),new(68,28),MenuPaper.Ink); step=paper.Text(tag.transform,"",Vector2.zero,new(64,26),17,MenuPaper.Gold);
        title=Label(new(TextX+40,39),new(TextW-80,36),25,MenuPaper.Ink); say=Label(new(TextX,6),new(TextW,30),20,Soft);
        keys=paper.Group(card,"Keys",new(DemoX,0)); slots=paper.Group(card,"Slots",new(TextX-TextW*.5f,-36));
        coachBox=paper.Group(card,"Coach",new(-W*.5f-27,-50),new(138,138)); coachBox.pivot=new(.5f,.15f); coach=paper.Box(coachBox,Vector2.zero,new(138,138),Color.white,"LibDrillCoach");
        ring=paper.Box(null,default,new(120,120),Color.white,"LibDrillSlot"); finger=paper.Box(null,default,new(132,132),Color.white,"LibDrillHand"); finger.rectTransform.pivot=new(.32f,.88f); ring.gameObject.SetActive(false); finger.gameObject.SetActive(false);
        good=paper.Box(card,Vector2.zero,new(168,168),Color.white,"LibDrillGood"); good.gameObject.SetActive(false);
        for(int i=0;i<6;i++) { var s=paper.Box(card,Vector2.zero,new(16,16),MenuPaper.Gold); s.rectTransform.localRotation=Quaternion.Euler(0,0,45); s.gameObject.SetActive(false); stars.Add(s); }
        if(!Thumbs.On) { var skip=paper.Group(null,"Skip"); skip.anchorMin=skip.anchorMax=Vector2.one; skip.anchoredPosition=new(-86,-150); paper.Box(skip,new(2,-4),new(150,34),new Color(.06f,.02f,.13f,.4f)); paper.Box(skip,Vector2.zero,new(150,34),MenuPaper.Kraft); paper.Text(skip,"N　跳過練習",Vector2.zero,new(144,28),15,MenuPaper.Ink); }
    }
    static float Scale => Thumbs.Pick(1,1.10f);
    TextMeshProUGUI Label(Vector2 at,Vector2 size,float points,Color color) { var t=paper.Text(card,"",at,size,points,color,TextAlignmentOptions.Left); t.enableAutoSizing=true; t.fontSizeMax=points; t.fontSizeMin=points*.62f; return t; }

    // ---------------------------------------------------------------- 排練框：四邊的虛線和一圈暖光，一看就知道不是正式的
    void Frame()
    {
        const int n=64; Texture2D Draw(int w,int h,System.Func<int,int,Color32> ink) { var t=new Texture2D(w,h,TextureFormat.RGBA32,false); var c=new Color32[w*h]; for(int y=0;y<h;y++) for(int x=0;x<w;x++) c[y*w+x]=ink(x,y); t.SetPixels32(c); t.Apply(false,true); paints.Add(t); return t; }
        Sprite Of(Texture2D t,Vector4 border) => Sprite.Create(t,new Rect(0,0,t.width,t.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,border);
        edge=Of(Draw(n,n,(x,y) => { float d=Mathf.Min(Mathf.Min(x,n-1-x),Mathf.Min(y,n-1-y))/28f; return new Color32(243,226,190,(byte)(70*Mathf.Pow(Mathf.Clamp01(1-d),1.6f))); }),Vector4.one*28);
        glow=paper.Box(null,default,Vector2.one,Color.white); glow.sprite=edge; glow.type=Image.Type.Sliced; glow.pixelsPerUnitMultiplier=1; MenuPaper.Fill(glow.rectTransform);
        // 一段實線一段空白，深色的底比奶油色寬一點，雪地和夜裡都看得到
        var strip=Draw(24,8,(x,y) => { bool on=x<14; if(!on) return default; bool top=y is >=2 and <=5 && x is >=1 and <=12; return top?new Color32(255,248,228,215):new Color32(58,38,88,120); }); strip.wrapMode=TextureWrapMode.Repeat; dash=Of(strip,Vector4.zero);
        for(int i=0;i<4;i++)
        {
            var g=paper.Group(null,"Dash").gameObject.AddComponent<Image>(); g.sprite=dash; g.type=Image.Type.Tiled; g.pixelsPerUnitMultiplier=1; g.raycastTarget=false; var r=g.rectTransform; bool flat=i<2;
            if(flat) { r.anchorMin=new(0,i); r.anchorMax=new(1,i); r.sizeDelta=new(-44,8); r.anchoredPosition=new(0,i==0?13:-13); }
            else { r.anchorMin=r.anchorMax=new(i-2,.5f); r.localRotation=Quaternion.Euler(0,0,90); r.sizeDelta=new(paper.root.rect.height>0?paper.root.rect.height-44:676,8); r.anchoredPosition=new(i==2?13:-13,0); sides.Add(r); }
        }
    }
    readonly List<RectTransform> sides=new();

    // ---------------------------------------------------------------- 一步
    internal void Show(int at,DrillStep s)
    {
        now=s; hinted=false; step.text=$"{at+1} / {all}"; title.text=s.title; shown=s.say; say.text=shown; say.color=Soft; age=0; praise=-1; enter=0; good.gameObject.SetActive(false); Face(false); gesture=Thumbs.On?s.finger:""; finger.gameObject.SetActive(gesture!=""); ring.gameObject.SetActive(gesture=="tap");
        foreach(Transform t in keys) Destroy(t.gameObject); foreach(Transform t in slots) Destroy(t.gameObject); caps.Clear(); marks.Clear(); stamps.Clear(); hit.Clear();
        for(int i=0;i<s.times;i++) { var p=new Vector2(20+46*i,0); marks.Add(paper.Box(slots,p,new(38,38),Color.white,"LibDrillSlot")); var st=paper.Box(slots,p,new(46,46),Color.white,"LibDrillStamp"); st.gameObject.SetActive(false); stamps.Add(st); hit.Add(-1); }
        if(Thumbs.On) Touch(s); else Keys(s.keys);
    }

    /// 排出示範的鍵，放得下就照原尺寸，放不下整組縮小。
    void Keys(string spec)
    {
        beats=1; if(string.IsNullOrEmpty(spec)) return; float x=0; int beat=0; bool cross=spec.StartsWith("W A S D"); if(cross) { foreach(var (w,p,b) in new[]{("W",new Vector2(0,23),0),("D",new Vector2(46,-21),1),("S",new Vector2(0,-21),2),("A",new Vector2(-46,-21),3)}) Cap_(w,p,42,b); spec=spec[7..].Trim(); if(spec=="") { beats=4; keys.localScale=Vector3.one; return; } foreach(var c in caps) c.at-=new Vector2(0,0); x=74; beat=4; if(spec.StartsWith("+")) spec=spec[1..].Trim(); }
        bool letters=false; foreach(var word in spec.Split(' '))
        {
            if(word=="") continue; if(word=="+") { beat++; paper.Text(keys,"→",new(x+13,0),new(28,40),26,Soft); x+=30; letters=false; continue; }
            bool mouse=word.StartsWith("Mouse"); float w=mouse?78:word.Length==1?62:spec.Split('+').Length>2?84:112; if(word.Length==1) { if(letters) beat++; letters=true; } else letters=false; Cap_(word,new(x+w*.5f,0),w,beat); x+=w+4;
        }
        beats=beat+1; float left=cross?-70:0, wide=x-left, fit=Mathf.Min(1,186/wide); keys.localScale=Vector3.one*fit; float shift=-(left+x)*.5f; foreach(Transform t in keys) { var r=(RectTransform)t; r.anchoredPosition+=new Vector2(shift,0); } foreach(var c in caps) c.at+=new Vector2(shift,0);
    }
    void Cap_(string word,Vector2 at,float w,int beat)
    {
        bool mouse=word.StartsWith("Mouse"), side=word.EndsWith("~"); var c=new Cap{beat=beat,at=at,hold=word.EndsWith("_")||side&&word!="Mouse~",drag=side&&word!="Mouse~",sway=word=="Mouse~"}; c.root=paper.Group(keys,word,at,new(w,w));
        if(mouse) { c.face=paper.Box(c.root,Vector2.zero,new(86,86),Color.white,"LibDrillMouse"); if(!c.sway) { c.lit=paper.Box(c.root,Vector2.zero,new(86,86),Color.white,word.StartsWith("MouseR")?"LibDrillMouseRight":"LibDrillMouseLeft"); c.lit.gameObject.SetActive(false); } }
        else { bool one=word.TrimEnd('_').Length==1; float h=one?w:w*.5f; c.face=paper.Box(c.root,Vector2.zero,new(w,h),Color.white,one?"LibDrillKey":"LibDrillKeyWide"); c.word=paper.Text(c.root,word.TrimEnd('_')=="Space"?"空白鍵":word.TrimEnd('_'),new(0,h*.08f),new(w-14,h*.7f),one?w*.40f:19,MenuPaper.Ink); }
        caps.Add(c);
    }
    /// 觸控：畫面上那顆鍵自己會亮，這裡只畫它長什麼樣子。
    void Touch(DrillStep s)
    {
        beats=1; bool pad=System.Array.IndexOf(s.touch,UnityEngine.InputSystem.Key.W)>=0; string word=s.touchWord; int n=(pad?1:0)+(word!=null?1:0)+(n0(s)?1:0); if(n==0) return; float x=-(n-1)*48; int beat=0;
        if(pad) { var c=new Cap{beat=beat++,at=new(x,0),sway=true}; c.root=paper.Group(keys,"Stick",c.at,new(84,84)); c.face=paper.Box(c.root,Vector2.zero,new(88,88),Color.white,"LibDrillStick"); caps.Add(c); x+=96; }
        if(word!=null) { var c=new Cap{beat=beat++,at=new(x,0),hold=s.keys.Contains("_")||s.keys.Contains("L~"),drag=s.keys.Contains("L~")}; c.root=paper.Group(keys,"Key",c.at,new(84,84)); c.face=paper.Box(c.root,Vector2.zero,new(82,82),MenuPaper.Ink,"LibCard"); c.face.pixelsPerUnitMultiplier=.66f; c.word=paper.Text(c.root,word,Vector2.zero,new(74,60),word.Length<3?26:20,MenuPaper.Cream); c.lit=paper.Box(c.root,new(24,-34),new(62,62),Color.white,"LibDrillHand"); caps.Add(c); x+=96; }
        if(n0(s)) { var c=new Cap{beat=beat++,at=new(x,0),sway=true}; c.root=paper.Group(keys,"Hand",c.at,new(84,84)); c.face=paper.Box(c.root,Vector2.zero,new(80,80),Color.white,"LibDrillHand"); caps.Add(c); }
        beats=Mathf.Max(1,beat); keys.localScale=Vector3.one*Mathf.Min(1,186/(n*96f));
    }
    static bool n0(DrillStep s) => s.finger!="";

    void Face(bool happy) { var s=paper.Icon(happy?"LibDrillCoachHappy":"LibDrillCoach"); if(coach.sprite!=s) coach.sprite=s; }
    internal void Stamp(int n) { for(int i=0;i<n && i<stamps.Count;i++) if(!stamps[i].gameObject.activeSelf) { stamps[i].gameObject.SetActive(true); hit[i]=0; } if(joy<=0) joy=.55f; }
    internal void Hint(string text) { if(hinted) return; hinted=true; shown=say.text=text; say.color=Warn; lean=.8f; }
    internal void Good() { praise=0; joy=.95f; good.gameObject.SetActive(true); good.transform.SetAsLastSibling(); finger.gameObject.SetActive(false); ring.gameObject.SetActive(false); }
    /// 地圖或選單開著的時候先收起來。
    internal void Hide(bool on) { if(paper!=null && paper.root.gameObject.activeSelf==on) paper.root.gameObject.SetActive(!on); }
    internal void Bye() { bye=0; finger.gameObject.SetActive(false); ring.gameObject.SetActive(false); }

    // ---------------------------------------------------------------- 動態
    static float Out(float a) { a=Mathf.Clamp01(a)-1; return 1+2.7f*a*a*a+1.7f*a*a; }
    static float Ease(float a) => Mathf.SmoothStep(0,1,Mathf.Clamp01(a));
    void Update()
    {
        if(paper==null || LevelPause.Frozen) return; float dt=Mathf.Min(Time.unscaledDeltaTime,.05f); age+=dt; clock+=dt; joy-=dt; lean-=dt; thud=Mathf.MoveTowards(thud,0,dt*6); if(bye>=0) bye+=dt; enter+=dt;
        foreach(var r in sides) r.sizeDelta=new(paper.root.rect.height-44,8);
        ribbon.rectTransform.localScale=Vector3.one*(1.015f+.015f*Mathf.Sin(clock*2.6f));
        // 卡片：第一次從上面落下，換步驟時翻一下，蓋章時往下沉
        float up=now==null?220:bye>=0?200*Ease(bye/.22f):0, flip=1; if(praise>=0) { praise+=dt; if(praise>.80f) { float a=Ease((praise-.80f)/.16f); up+=36*a; flip=1-.22f*a; } } else if(enter<.22f && now!=null) { up+=28*(1-Out(enter/.22f)); }
        card.anchoredPosition=Vector2.Lerp(card.anchoredPosition,home+Vector2.up*(up-5*thud),1-Mathf.Exp(-(enter<.3f || praise>.8f || bye>=0?26:13)*dt)); card.localScale=new Vector3(1,flip,1)*Scale;
        for(int i=0;i<stamps.Count;i++)
        {
            marks[i].rectTransform.localScale=Vector3.one*Mathf.Max(0,Out((enter-.05f*i)/.2f)); if(hit[i]<0) continue; float a=hit[i]+=dt; if(a-dt<.12f && a>=.12f) thud=1; var r=stamps[i].rectTransform; float fall=Mathf.Clamp01(a/.12f), back=Mathf.Clamp01((a-.12f)/.14f);
            r.localScale=Vector3.one*(a<.12f?Mathf.Lerp(2.1f,.92f,fall*fall*fall):Mathf.LerpUnclamped(.92f,1,Out(back))); r.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(-22,-8,fall)); r.anchoredPosition=marks[i].rectTransform.anchoredPosition+Vector2.up*28*(1-fall); stamps[i].color=new(1,1,1,Mathf.Clamp01(a/.05f));
        }
        if(praise>=0)
        {
            float a=praise; if(a-dt<.14f && a>=.14f) { thud=1.3f; foreach(var s in stars) s.gameObject.SetActive(true); } var r=good.rectTransform; float fall=Mathf.Clamp01(a/.14f); r.localScale=Vector3.one*(a<.14f?Mathf.Lerp(2.6f,.88f,fall*fall*fall):Mathf.LerpUnclamped(.88f,1,Out((a-.14f)/.12f))+.03f*Mathf.Clamp01((a-.24f)/.5f)); r.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(-18,-7,fall)); good.color=new(1,1,1,Mathf.Clamp01(a/.06f)*(1-Ease((a-.80f)/.16f)));
            for(int i=0;i<stars.Count;i++) { float b=Mathf.Clamp01((a-.14f)/.42f); var way=Quaternion.Euler(0,0,60*i+20)*Vector2.up; stars[i].rectTransform.anchoredPosition=(Vector2)way*Mathf.Lerp(60,140,1-(1-b)*(1-b)); stars[i].rectTransform.localScale=Vector3.one*(1.2f*(1-b)); if(b>=1) stars[i].gameObject.SetActive(false); }
        }
        Coach(); Demo();
    }
    /// 小熊像插在卡片後面的紙偶，都繞著底部動。
    void Coach()
    {
        Face(joy>0); float breath=Mathf.Sin(clock*2.86f), y=0, turn=1.5f*breath; var s=new Vector2(1,1.015f+.015f*breath); if(joy>0) { float t=clock*9.5f; y=(praise>=0?18:14)*Mathf.Abs(Mathf.Sin(t)); turn=5*Mathf.Sin(t); s=new(1-.05f*Mathf.Abs(Mathf.Sin(t)),1+.07f*Mathf.Abs(Mathf.Sin(t))); }
        else if(lean>0) turn=-8*Mathf.Sin(Mathf.Clamp01(1-lean/.8f)*Mathf.PI); if(enter<.3f) { y-=18*(1-Out(enter/.3f)); turn-=8*(1-Ease(enter/.3f)); }
        coachBox.anchoredPosition=new(-W*.5f-27,-50+y); coachBox.localRotation=Quaternion.Euler(0,0,turn); coachBox.localScale=new(s.x,s.y,1);
    }
    void Demo()
    {
        const float beat=.9f; float t=Mathf.Repeat(age,beat*beats); int at=Mathf.FloorToInt(t/beat); float part=t/beat-at;
        foreach(var c in caps)
        {
            if(!c.root) continue; bool on=c.beat==at && (c.hold?part is >.10f and <.92f:part is >.35f and <.62f); float slide=c.sway?Mathf.Sin(age*2.6f)*12:c.drag && on?Mathf.Lerp(-10,16,Ease((part-.1f)/.8f)):0;
            c.root.anchoredPosition=c.at+new Vector2(slide,on && c.word?-4:0); if(c.lit && !Thumbs.On) c.lit.gameObject.SetActive(on); if(c.word) { c.face.color=on?new Color(1,.80f,.40f):Thumbs.On?MenuPaper.Ink:Color.white; if(Thumbs.On) c.word.color=on?MenuPaper.Ink:MenuPaper.Cream; c.root.localScale=on?new Vector3(1,.94f,1):Vector3.one; }
        }
        if(gesture=="") return; float g=Mathf.Repeat(age,1.8f)/1.8f; bool drag=gesture=="drag"; var spot=drag?new Vector2(260+Mathf.Lerp(-120,120,Ease((g-.12f)/.62f)),-70):new Vector2(0,-60);
        finger.rectTransform.anchoredPosition=spot; finger.color=new(1,1,1,Mathf.Clamp01(g*9)*Mathf.Clamp01((1-g)*6)); finger.rectTransform.localScale=Vector3.one*(drag?1:g is >.25f and <.5f?.88f:1); if(!drag) { float b=Mathf.Clamp01((g-.3f)/.35f); ring.rectTransform.anchoredPosition=spot; ring.rectTransform.localScale=Vector3.one*Mathf.Lerp(.4f,1.3f,b); ring.color=new(1,.78f,.33f,.9f*(1-b)*(b>0?1:0)); }
    }

    /// 測試用：字有沒有超出卡片。
    internal List<string> Faults() => paper.Faults();
    internal string Said => shown;
    void OnDestroy() { paper?.Release(); if(dash) Destroy(dash); if(edge) Destroy(edge); foreach(var t in paints) Destroy(t); }
}
