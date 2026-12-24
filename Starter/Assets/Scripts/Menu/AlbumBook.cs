using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// 校園紀念冊。校園裡按 B 翻開：第一面是總覽，後面每一頁三關，一關三枚章。
/// 拿到新章時，等淨化演出結束，左上角跳一張小卡。
public sealed class AlbumBook : MonoBehaviour
{
    const int PerPage=3;
    /// 一面放幾關。手機的字要大，一面只放兩關。
    static int Each => Thumbs.On?2:PerPage*2;
    static int Spreads => 1+(Album.Zones+Each)/Each;
    static readonly Color Soft=new Color32(120,98,136,255), Faint=new(.36f,.26f,.50f,.62f);
    static readonly string[] Kinds={"過關","收集","挑戰"};
    static readonly Color[] Tints={MenuPaper.Mint,new Color32(214,132,16,255),MenuPaper.Rose};
    static float asked=-9;

    MenuPaper paper;
    RectTransform sheet,book,leaf,card;
    Image leafFace;
    readonly List<MenuPaper.Pick> picks=new();
    readonly List<(RectTransform box,float at)> pops=new();
    readonly List<(RectTransform box,Vector2 v,float spin)> confetti=new();
    bool open,closing;
    int spread,flip,hover=-1;
    float turn=1,age,cardAge=-1,cardLife,calm;

    /// 從地圖或暫停畫面過來：等那個畫面收好就翻開。
    internal static void Ask() => asked=Time.unscaledTime;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() => asked=-9;

    void OnDestroy() { if(open) PlayerContext.PanelOpen=false; paper?.Release(); }

    // ---------------------------------------------------------------- 每一格
    void Update()
    {
        if(paper==null) { if(!MenuPaper.Font) return; paper=new MenuPaper("Campus album",910); }
        float dt=Mathf.Min(Time.unscaledDeltaTime,.05f); var k=Keyboard.current;
        if(!open)
        {
            bool free=PlayerContext.Root && !PlayerContext.PanelOpen && !PurificationDirector.Playing && !DebugWeatherToggle.Visible;
            Notice(dt,free);
            if(free && (k!=null && k.bKey.wasPressedThisFrame || Time.unscaledTime-asked<.6f)) Open();
            return;
        }
        Animate(dt);
        if(closing || k==null) return;
        if(k.escapeKey.wasPressedThisFrame || k.bKey.wasPressedThisFrame) { StartCoroutine(Close()); return; }
        if(k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) { Flip(-1); return; }
        if(k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) { Flip(1); return; }
        Point(Mouse.current);
    }

    void Point(Mouse m)
    {
        if(m==null) return;
        int over=-1; var at=m.position.ReadValue();
        for(int i=0;i<picks.Count && over<0;i++) if(!picks[i].off && RectTransformUtility.RectangleContainsScreenPoint(picks[i].area,at)) over=i;
        if(Thumbs.On && !m.leftButton.isPressed) over=-1;       // 手指離開就沒有停在上面這回事
        if(over!=hover) { hover=over; if(over>=0) DisplaySettingsMenu.Cue("move"); }
        if(over>=0 && m.leftButton.wasPressedThisFrame) picks[over].press();
    }

    void Open()
    {
        asked=-9; open=true; closing=false; PlayerContext.PanelOpen=true;
        Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
        Drop(); spread=0; turn=1; Show(); DisplaySettingsMenu.Cue("open");
    }

    /// 等這一格的 Esc 過去再交還操作，免得同一下把暫停畫面叫出來。
    IEnumerator Close()
    {
        closing=true; DisplaySettingsMenu.Cue("close");
        yield return null;
        open=closing=false; PlayerContext.PanelOpen=false;
        Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false;
        if(sheet) Destroy(sheet.gameObject);
        sheet=null; picks.Clear(); pops.Clear();
    }

    void Flip(int way) => Go(spread+way);
    void Go(int to)
    {
        if(to==spread || to<0 || to>=Spreads) { DisplaySettingsMenu.Cue("no"); return; }
        flip=to>spread?1:-1; spread=to; turn=0; Show(); DisplaySettingsMenu.Cue("turn");
    }

    // ---------------------------------------------------------------- 一面
    void Show()
    {
        if(sheet) Destroy(sheet.gameObject);
        picks.Clear(); pops.Clear(); hover=-1; age=0;
        sheet=paper.Group(null,"Album "+spread); MenuPaper.Fill(sheet);
        paper.Veil(sheet,new Color(.13f,.08f,.22f,.62f));
        bool single=Thumbs.On && spread>0; book=paper.Group(sheet,"Book",new(0,Thumbs.Pick(18,34)),new(1083,625));
        if(single) { paper.Box(book,new(5,-8),new(900,612),new Color(.06f,.02f,.13f,.45f)); paper.Box(book,Vector2.zero,new(900,612),MenuPaper.Cream); }
        else paper.Box(book,Vector2.zero,new(1083,625),Color.white,"LibMenuSpread");
        if(spread==0) { Cover(); Overview(); }
        else for(int i=0;i<Each;i++)
        {
            int zone=(spread-1)*Each+i+1; var at=single?new Vector2(0,148-300*i):new Vector2(i<PerPage?-266:266,168-172*(i%PerPage));
            if(zone<=Album.Zones) Zone((ZoneId)zone,at,i);
            else if(zone==Album.Zones+1) Closing(at);
        }
        leaf=paper.Group(book,"Leaf",Vector2.zero,new(500,590)); leaf.pivot=new(0,.5f); leaf.anchoredPosition=Vector2.zero;
        leafFace=paper.Box(leaf,Vector2.zero,new(500,590),MenuPaper.Cream);
        float low=Thumbs.Pick(-334,-318);
        Tag(new(-396,low),"←　上一面",spread>0,()=>Flip(-1));
        Tag(new(0,low),Thumbs.Say("收起　Esc","收起"),true,()=>{ if(!closing) StartCoroutine(Close()); });
        Tag(new(396,low),"下一面　→",spread<Spreads-1,()=>Flip(1));
        Animate(0);
    }

    void Tag(Vector2 at,string text,bool on,System.Action go)
    {
        var (p,label)=paper.Tag(sheet,at,new(Thumbs.Pick(210,236),Thumbs.Pick(42,70)),text,null,go,Thumbs.Pick(17,24),0);
        p.off=!on; if(!on) label.color=new Color(.45f,.38f,.52f,.55f); picks.Add(p);
    }

    /// 字太寬就縮小，不換行也不超出去。
    TextMeshProUGUI Line(Transform on,string text,Vector2 at,Vector2 size,float points,Color color,TextAlignmentOptions align=TextAlignmentOptions.Center)
    {
        var t=paper.Text(on,text,at,size,points,color,align);
        float w=t.GetPreferredValues(text).x; if(w>size.x) t.fontSize=points*size.x/w*.985f;
        return t;
    }

    /// 一枚章。沒拿到時是虛線輪廓；做到一半的收集沿著外圈長出來。
    RectTransform Seal(Transform on,Vector2 at,float size,int kind,bool got,ZoneId zone,float part=0)
    {
        var g=paper.Group(on,Kinds[kind]+" seal",at,Vector2.one*size); int k=kind+1;
        if(got)
        {
            float tilt=((int)zone*37+kind*53)%19-9;
            paper.Box(g,Vector2.zero,Vector2.one*size,Color.white,"LibSeal"+k,tilt);
            if(kind==0) paper.Box(g,Vector2.zero,Vector2.one*size*.62f,Color.white,"LibCampIcon"+(int)zone,tilt);
            return g;
        }
        paper.Box(g,Vector2.zero,Vector2.one*size,Faint,"LibSealBlank"+k);
        if(part>0)
        {
            var run=paper.Box(g,Vector2.zero,Vector2.one*size,Tints[kind],"LibSealBlank"+k);
            run.type=Image.Type.Filled; run.fillMethod=Image.FillMethod.Radial360; run.fillOrigin=(int)Image.Origin360.Top; run.fillAmount=part;
        }
        return g;
    }

    // ---------------------------------------------------------------- 第一面：封面與總覽
    void Cover()
    {
        var c=paper.Group(book,"Cover",new(-266,0),new(440,540));
        paper.Box(c,new(4,-7),new(440,540),new Color(.10f,.04f,.20f,.30f));
        paper.Box(c,Vector2.zero,new(440,540),MenuPaper.Plum);
        paper.Box(c,Vector2.zero,new(412,512),new Color(1,.97f,.89f,.16f));
        paper.Box(c,new(0,150),new(360,120),MenuPaper.Cream);
        paper.Box(c,new(-150,212),new(110,30),MenuPaper.Gold,"LibMenuTape",-8); paper.Box(c,new(150,212),new(110,30),MenuPaper.Gold,"LibMenuTape",8);
        paper.Text(c,"校園紀念冊",new(0,164),new(340,56),40,MenuPaper.Ink);
        paper.Text(c,"銘傳大學　桃園校區",new(0,118),new(340,28),17,Soft);
        bool full=Album.Stamps==Album.Most;
        if(full) Pop(paper.Box(c,new(0,-38),new(250,250),Color.white,"LibSealAll",-6).rectTransform,.12f);
        else for(int i=0;i<3;i++) Seal(c,new(-112+112*i,8),92,i,Album.Count(1<<i)>0,Lead());
        paper.Text(c,$"{Album.Stamps}<size=24> ／ {Trial.Stamps} 枚</size>",new(0,-190),new(340,64),44,MenuPaper.Cream);
        paper.Text(c,full?"整本集滿了，謝謝你走遍校園":"每一關有三枚章等你",new(0,-232),new(380,28),16,new Color(1,.97f,.89f,.86f));
        if(!full) paper.Text(c,"過關　　　　收集　　　　挑戰",new(0,-62),new(360,28),17,MenuPaper.Cream);
    }
    /// 封面上過關章的圖案，用第一個淨化的地方。
    static ZoneId Lead() { for(int i=1;i<=Album.Zones;i++) if(Album.Of((ZoneId)i).cleared) return (ZoneId)i; return ZoneId.Info; }

    void Overview()
    {
        paper.Text(book,"全校總覽",new(266,248),new(400,38),25,MenuPaper.Ink);
        for(int i=0;i<3;i++)
        {
            float y=200-40*i; int n=Album.Count(1<<i);
            paper.Text(book,Kinds[i],new(80,y),new(56,28),17,Tints[i]);
            paper.Box(book,new(278,y),new(304,14),new Color(.36f,.26f,.50f,.18f));
            if(n>0) { float w=Mathf.Max(14,304f*n/Trial.Zones); paper.Box(book,new(126+w/2,y),new(w,14),Tints[i]); }
            paper.Text(book,$"{n}／{Trial.Zones}",new(470,y),new(68,28),17,MenuPaper.Ink);
        }
        for(int i=0;i<Album.Zones;i++)
        {
            var id=(ZoneId)(i+1); int marks=Album.Marks(id), page=1+i/Each;
            var g=paper.Group(book,"Jump "+id,new(76+76*(i%6),40-96*(i/6)),new(70,88));
            var back=paper.Box(g,Vector2.zero,new(70,88),Color.clear);
            paper.Box(g,new(0,10),Vector2.one*52,(marks&1)!=0?Color.white:new Color(.55f,.48f,.62f,.34f),"LibCampIcon"+(i+1));
            for(int k=0;k<3;k++) paper.Box(g,new(-17+17*k,-30),new(13,13),(marks>>k&1)!=0?Tints[k]:new Color(.36f,.26f,.50f,.20f));
            picks.Add(new MenuPaper.Pick{area=g,press=()=>Go(page),look=on=>back.color=on?new Color(1,.80f,.34f,.55f):Color.clear});
        }
        paper.Text(book,Trial.On?$"試玩版有 {Trial.Zones} 區拿得到章":"點一個地方，翻到那一頁",new(266,-250),new(420,28),15,Soft);
    }

    // ---------------------------------------------------------------- 一關
    void Zone(ZoneId id,Vector2 at,int order)
    {
        var e=Album.Of(id); var about=Album.About(id); int marks=Album.Marks(id), total=Album.Total(id);
        var registry=CampusZoneRegistry.Instance; var z=registry.Get(id);
        var g=paper.Group(book,"Zone "+id,at,new(484,166)); if(Thumbs.On) g.localScale=Vector3.one*1.72f;
        paper.Box(g,new(0,71),new(478,30),new Color(.93f,.86f,.72f,.75f));
        paper.Box(g,new(-216,71),new(28,28),Color.white,"LibCampIcon"+(int)id);
        Line(g,z.name,new(-88,71),new(216,28),18,MenuPaper.Ink,TextAlignmentOptions.Left);
        Line(g,CampusPlan.Load().At(id).title,new(128,71),new(204,26),14,Soft,TextAlignmentOptions.Right);

        void Column(int kind,string name,string hint,float part)
        {
            bool got=(marks>>kind&1)!=0; float x=-160+160*kind;
            Pop(Seal(g,new(x,17),76,kind,got,id,part),got?.03f*(order*3+kind):-1);
            Line(g,name,new(x,-33),new(156,24),16,got?Tints[kind]:MenuPaper.Ink);
            Line(g,hint,new(x,-65),new(156,42),14.5f,Soft,TextAlignmentOptions.Top);
        }
        if(!Trial.Open(id)) { Column(0,"過關","試玩版\n還沒開放",0); Column(1,about.gather,"還沒開放",0); Column(2,about.feat,"還沒開放",0); return; }
        Column(0,"過關",e.cleared?"紫霧散了\n門一直開著":z.state==ZoneState.Locked?$"再淨化 {registry.Remaining} 區\n正門就會打開":"走進去\n把紫霧趕走",0);
        if(!about.Open) { Column(1,"收集","這枚章還在刻",0); Column(2,"挑戰","這枚章還在刻",0); return; }
        Column(1,$"{about.gather}　{Score(e.best,total,about.unit)}",about.how,(float)e.best/total);
        Column(2,about.feat,about.dare,0);
    }
    static string Score(int best,int total,string unit) => unit=="%"?$"{best}%／{total}%":$"{best}／{total}";

    /// 最後一格沒有關卡，留一句話。
    void Closing(Vector2 at)
    {
        int left=Album.Most-Album.Stamps;
        paper.Box(book,at,new(400,120),new Color(.93f,.86f,.72f,.45f));
        paper.Text(book,Trial.On?"更多章等完整版":left==0?"每一枚都蓋好了":$"還有 {left} 枚章在校園裡",at+new Vector2(0,20),new(380,34),20,MenuPaper.Ink);
        paper.Text(book,Trial.On?"試玩版到這裡，謝謝你來玩":left==0?"想再走一趟，門都開著":"過關過的地方隨時可以再進去",at+new Vector2(0,-18),new(380,28),15,Soft);
    }

    // ---------------------------------------------------------------- 動作
    void Pop(RectTransform box,float at) { if(at>=0) pops.Add((box,at)); }

    void Animate(float dt)
    {
        age+=dt; if(!book) return;
        float grow=spread==0 && turn>=1?Mathf.Clamp01(age/.16f):1; book.localScale=Vector3.one*Mathf.Lerp(.95f,1,1-(1-grow)*(1-grow));
        // 一張空白頁從書脊翻過去，下面已經是新的一面
        turn=Mathf.MoveTowards(turn,1,dt/.30f); leaf.gameObject.SetActive(turn<1);
        if(turn<1)
        {
            float s=Mathf.Cos(Mathf.SmoothStep(0,1,turn)*Mathf.PI)*flip; leaf.localScale=new(s,1+.05f*(1-Mathf.Abs(s)),1);
            leafFace.color=Color.Lerp(MenuPaper.Cream,new Color(.78f,.70f,.72f),1-Mathf.Abs(s));
        }
        foreach(var (box,at) in pops) { float t=Mathf.Clamp01((age-at-.10f)/.22f); box.localScale=Vector3.one*(t<=0?.01f:1+.55f*(1-t)*(1-t)); }
        for(int i=0;i<picks.Count;i++) picks[i].look(i==hover && !picks[i].off);
    }

    // ---------------------------------------------------------------- 拿到新章的小卡
    void Drop() { if(card) Destroy(card.gameObject); card=null; cardAge=-1; confetti.Clear(); }

    void Notice(float dt,bool free)
    {
        calm=free?calm+dt:0;
        if(card)
        {
            card.gameObject.SetActive(free); if(!free) return;       // 對話、關卡、演出時先收起來，回來接著顯示
            cardAge+=dt; float inn=1-Mathf.Pow(1-Mathf.Clamp01(cardAge/.35f),3), outt=Mathf.Clamp01((cardLife-cardAge)/.30f);
            card.anchoredPosition=new(Mathf.Lerp(-400,196+Thumbs.Edge.x,inn*outt),-172); card.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(-7,-1.2f,inn));
            for(int i=0;i<confetti.Count;i++)
            {
                var (box,v,spin)=confetti[i]; float t=cardAge-.30f; box.gameObject.SetActive(t>0 && t<2.4f); if(t<=0) continue;
                box.anchoredPosition=new(v.x*t,v.y*t-190*t*t); box.localRotation=Quaternion.Euler(0,0,spin*t);
            }
            if(cardAge>=cardLife) Drop();
            return;
        }
        if(calm<.7f) return;
        if(Album.fresh.Count>0) { var (zone,kinds)=Album.fresh[0]; Album.fresh.RemoveAt(0); Earned(zone,kinds); }
        else if(Album.feasts.Count>0) Feast(Album.feasts.Dequeue());
    }

    void Card(string head,string body,float life)
    {
        Drop(); cardAge=0; cardLife=life; calm=0;
        card=paper.Group(null,"New stamp",new(-400,-172),new(352,104)); card.anchorMin=card.anchorMax=new(0,1);
        paper.Box(card,new(4,-6),new(352,104),new Color(.10f,.04f,.20f,.38f)); paper.Box(card,Vector2.zero,new(352,104),MenuPaper.Cream);
        paper.Box(card,new(-118,50),new(84,24),MenuPaper.Gold,"LibMenuTape",-5);
        Line(card,head,new(58,24),new(212,30),20,MenuPaper.Ink,TextAlignmentOptions.Left);
        Line(card,body,new(58,-4),new(212,26),16,MenuPaper.Plum,TextAlignmentOptions.Left);
        paper.Text(card,Thumbs.Say("按 B 看校園紀念冊","右上角可以翻紀念冊"),new(58,-32),new(212,24),Thumbs.Pick(14,17),Soft,TextAlignmentOptions.Left);
    }

    void Earned(ZoneId zone,int kinds)
    {
        var names=new List<string>(); for(int i=0;i<3;i++) if((kinds>>i&1)!=0) names.Add(Kinds[i]);
        Card(CampusZoneRegistry.Instance.Get(zone).name,"拿到"+string.Join("、",names)+"章",4.6f);
        int n=0; for(int i=0;i<3;i++) if((kinds>>i&1)!=0) { float size=names.Count==1?84:names.Count==2?66:56; Seal(card,names.Count==1?new(-112,0):names.Count==2?new(-136+46*n,8-16*n):new(-142+29*n,n==1?-20:14),size,i,true,zone); n++; }
        DisplaySettingsMenu.Cue("save");
    }

    void Feast(int set)
    {
        Card(set switch{0=>"十七關全部過關！",1=>"收集章全部到手！",_=>"紀念冊集滿了！"},set switch{0=>"自由模式打開了，進門就能調整",1=>"每一關的寶貝都找齊了",_=>"封面多了一張大貼紙"},7);
        if(set==2) paper.Box(card,new(-116,2),new(98,98),Color.white,"LibSealAll",-6); else Seal(card,new(-114,0),86,set,true,ZoneId.Gate);
        Color[] c={MenuPaper.Gold,MenuPaper.Rose,MenuPaper.Mint,MenuPaper.Plum,new(.45f,.80f,.95f)};
        for(int i=0;i<34;i++) { var box=paper.Box(card,Vector2.zero,new(8,13),c[i%5]).rectTransform; box.gameObject.SetActive(false); confetti.Add((box,new(-150+i*37%470,70+i*53%190),i*97%600-300)); }
        DisplaySettingsMenu.Cue("save"); DisplaySettingsMenu.Cue("note");
    }

    // ---------------------------------------------------------------- 測試用
    internal string State => open?$"open {spread}/{Spreads} hover {hover}":card?$"card {cardAge:0.0}":"closed";
    internal bool Shown => open; internal bool Carded => card; internal int Page => spread;
    internal List<string> Faults() => paper==null?new List<string>{"not built"}:paper.Faults();
    internal RectTransform Sheet => open?sheet:card; internal Transform Paper => paper?.root;
}
