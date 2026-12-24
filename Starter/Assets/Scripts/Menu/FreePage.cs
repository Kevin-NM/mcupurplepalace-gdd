using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// 自由模式的調整頁。十七關全部淨化後，走進任何一扇門先看到這一頁：
/// 左頁選怎麼玩，右頁調參數。調過的每一關各自記著，下次進來還在。
public sealed class FreePage : MonoBehaviour
{
    static readonly Color Soft=new Color32(120,98,136,255), Dot=new(.36f,.26f,.50f,.26f);
    const float RowX=266, RowW=476;

    /// 右頁的一列。
    sealed class Row { internal Free.Knob knob; internal RectTransform area,less,more; internal Image back; internal TextMeshProUGUI value; internal readonly List<Image> dots=new(); internal float warm; }

    MenuPaper paper; RectTransform sheet,book,list,window,thumb; Image below;
    readonly List<Row> rows=new(); readonly List<MenuPaper.Pick> tags=new();
    ZoneRuntimeData zone; Dictionary<string,int> set; TextMeshProUGUI state;
    bool open,leaving; int focus; float age;

    /// 全部淨化才有。
    internal static bool Unlocked => CampusZoneRegistry.Instance && CampusZoneRegistry.Instance.GetPurifiedCount()==CampusZoneRegistry.Instance.zones.Length;

    void OnDestroy() { if(open) PlayerContext.PanelOpen=false; paper?.Release(); }

    internal void Open(ZoneRuntimeData z)
    {
        if(open || PlayerContext.PanelOpen || MenuPaper.Font==null) return;
        paper??=new MenuPaper("Free mode",905); zone=z; set=Free.Load(z.id); open=true; leaving=false; age=0; PlayerContext.PanelOpen=true;
        Cursor.lockState=CursorLockMode.None; Cursor.visible=true; Build(); focus=rows.Count; Refresh(); Animate(0); Roll(0); DisplaySettingsMenu.Cue("open");
    }

    // ---------------------------------------------------------------- 畫面
    void Build()
    {
        if(sheet) Destroy(sheet.gameObject); rows.Clear(); tags.Clear(); list=window=thumb=null; below=null; roll=glide=0; hold=-1;
        sheet=paper.Group(null,"Free "+zone.id); MenuPaper.Fill(sheet); paper.Veil(sheet,new Color(.13f,.08f,.22f,.62f));
        book=paper.Group(sheet,"Book",new(0,18),new(1083,625)); paper.Box(book,Vector2.zero,new(1083,625),Color.white,"LibMenuSpread");
        if(Thumbs.On) { Large(); return; }
        // 左頁：哪一關、怎麼玩
        paper.Box(book,new(-266,236),new(150,36),MenuPaper.Gold,"LibMenuTape",-3); paper.Text(book,"自由模式",new(-266,236),new(140,30),19,MenuPaper.Ink);
        paper.Box(book,new(-266,146),new(108,108),Color.white,"LibCampIcon"+(int)zone.id,-4);
        Line(book,zone.name,new(-266,72),new(430,40),28,MenuPaper.Ink); Line(book,CampusPlan.Load().At(zone.id).title,new(-266,40),new(430,26),16,Soft);
        Tag(new(-266,-22),"照這樣開始","Play",()=>Leave(true)); Tag(new(-266,-92),"一般遊玩","Paw",()=>Leave(false)); Tag(new(-266,-162),"恢復預設","New",Reset);
        state=paper.Text(book,"",new(-266,-226),new(430,46),15,Soft,TextAlignmentOptions.Center,true);
        // 右頁：參數
        paper.Text(book,"調整",new(266,262),new(300,34),23,MenuPaper.Ink);
        list=book; var knobs=Free.Knobs(zone.id); float high=Mathf.Min(82,500f/knobs.Count), top=240-high*.5f;
        for(int i=0;i<knobs.Count;i++) rows.Add(Line(knobs[i],top-high*i,high-6));
        paper.Text(sheet,"↑ ↓ 選擇　　← → 調整　　Enter 確認　　Esc 回校園",new(0,-334),new(760,28),16,new Color(1,.97f,.89f,.92f));
    }

    void Tag(Vector2 at,string text,string icon,System.Action go) => Tag(at,new(330,56),text,icon,go,21);
    void Tag(Vector2 at,Vector2 size,string text,string icon,System.Action go,float points) => tags.Add(paper.Tag(book,at,size,text,icon,go,points,-10,MenuPaper.Kraft).pick);

    // ---------------------------------------------------------------- 觸控的排法：整本放大，右頁一列一列往下捲
    const float Zoom=1.1f, Deep=112, Step=118;      // 列的高度與間隔
    static readonly Rect Window=new(20,-272,492,506);      // 右頁看得到列的地方
    void Large()
    {
        paper.Box(book,new(-266,256),new(150,38),MenuPaper.Gold,"LibMenuTape",-3); paper.Text(book,"自由模式",new(-266,256),new(140,32),20,MenuPaper.Ink);
        paper.Box(book,new(-434,170),new(116,116),Color.white,"LibCampIcon"+(int)zone.id,-4);
        Line(book,zone.name,new(-212,188),new(310,42),30,MenuPaper.Ink); Line(book,CampusPlan.Load().At(zone.id).title,new(-212,148),new(310,30),18,Soft);
        state=paper.Text(book,"",new(-266,76),new(440,54),18,Soft,TextAlignmentOptions.Center,true);
        Tag(new(-266,-6),new(410,88),"照這樣開始","Play",()=>Leave(true),28); Tag(new(-266,-108),new(410,84),"一般遊玩","Paw",()=>Leave(false),25);
        Tag(new(-370,-210),new(202,84),"恢復預設","New",Reset,20); Tag(new(-162,-210),new(202,84),"回校園","Home",()=>StartCoroutine(Shut(null)),20);
        paper.Text(book,"調整",new(260,253),new(300,30),23,MenuPaper.Ink);
        window=paper.Group(book,"Window",Window.center,Window.size); window.gameObject.AddComponent<RectMask2D>(); list=paper.Group(window,"List");
        var knobs=Free.Knobs(zone.id); for(int i=0;i<knobs.Count;i++) rows.Add(Large(knobs[i],Window.height*.5f-Deep*.5f-4-Step*i)); far=Mathf.Max(0,Step*knobs.Count+2-Window.height);
        if(far<=0) return;      // 一頁放得下
        paper.Box(book,new(507,Window.center.y),new(8,Window.height-12),new Color(.36f,.26f,.50f,.16f)); thumb=paper.Box(book,Vector2.zero,new(8,(Window.height-12)*Window.height/(Window.height+far)),MenuPaper.Plum).rectTransform;
        below=paper.Box(book,new(260,Window.yMin+17),new(196,34),new Color(MenuPaper.Plum.r,MenuPaper.Plum.g,MenuPaper.Plum.b,.94f)); paper.Text(below.transform,"往上滑還有",Vector2.zero,new(180,30),18,MenuPaper.Cream);
    }

    Row Large(Free.Knob k,float y)
    {
        var r=new Row{knob=k}; var g=paper.Group(list,"Knob "+k.key,new(-6,y),new(RowW,Deep)); r.area=g; r.back=paper.Box(g,Vector2.zero,new(RowW,Deep),new Color(.93f,.86f,.72f,.55f));
        Line(g,k.name=="按 H 提示"?"提示":k.name,new(-130,25),new(196,34),24,MenuPaper.Ink,TextAlignmentOptions.Left); paper.Text(g,k.note,new(-130,-18),new(196,50),17,Soft,TextAlignmentOptions.Left,true);
        RectTransform Arrow(float x,string mark) { var b=paper.Group(g,mark,new(x,0),new(84,Deep-14)); paper.Box(b,Vector2.zero,b.sizeDelta,MenuPaper.Cream); paper.Text(b,mark,Vector2.zero,new(60,50),34,MenuPaper.Plum); return b; }
        r.less=Arrow(15,"←"); r.more=Arrow(190,"→"); r.value=paper.Text(g,"",new(102.5f,10),new(88,36),22,MenuPaper.Plum);
        int n=k.values.Length; float gap=Mathf.Min(13,84f/n); for(int i=0;i<n;i++) r.dots.Add(paper.Box(g,new(102.5f+(i-(n-1)*.5f)*gap,-24),Vector2.one*(i==k.normal?8:6),Dot));
        return r;
    }

    float roll,far,glide; int hold=-1; Vector2 from; float was; bool drag;      // 捲了多少、最多捲多少、放開後的滑行；按著第幾個
    void Roll(float to)
    {
        roll=Mathf.Clamp(to,0,far); if(!window) return; list.anchoredPosition=new(0,roll);
        if(thumb) { float room=Window.height-12-thumb.sizeDelta.y; thumb.anchoredPosition=new(507,Window.center.y+room*(.5f-roll/far)); below.gameObject.SetActive(roll<far-30); }
    }
    /// 手指：按下只是看著，沒有滑動就放開才算按。右頁上下滑是捲動。
    void Finger()
    {
        var m=Mouse.current; float dt=Mathf.Min(Time.unscaledDeltaTime,.05f); if(hold<0 && glide!=0) { Roll(roll+glide*dt); glide=Mathf.MoveTowards(glide*Mathf.Exp(-4*dt),0,40*dt); if(roll<=0 || roll>=far) glide=0; }
        if(m==null) return; var at=m.position.ReadValue(); bool Over(RectTransform r) => RectTransformUtility.RectangleContainsScreenPoint(r,at);
        float k=1/Mathf.Max(.001f,book.lossyScale.y);
        if(m.leftButton.wasPressedThisFrame)
        {
            from=at; was=at.y; drag=false; glide=0; hold=rows.Count+tags.Count;      // 空白處
            if(Over(window)) { for(int i=0;i<rows.Count;i++) if(Over(rows[i].area)) { hold=i; Aim(i); } }
            else for(int i=0;i<tags.Count;i++) if(Over(tags[i].area)) { hold=rows.Count+i; Aim(hold); }
            return;
        }
        if(hold<0) return; bool onList=RectTransformUtility.RectangleContainsScreenPoint(window,from);
        if(m.leftButton.isPressed)
        {
            if(!drag && (at-from).magnitude*k>16) { drag=true; was=at.y; }
            if(drag && onList) { float d=(at.y-was)*k; Roll(roll+d); glide=Mathf.Lerp(glide,d/Mathf.Max(.001f,dt),.4f); } was=at.y; return;
        }
        int up=hold; hold=-1; if(drag) return; glide=0;
        if(up<rows.Count) { if(RectTransformUtility.RectangleContainsScreenPoint(rows[up].less,from)) Turn(up,-1); else if(RectTransformUtility.RectangleContainsScreenPoint(rows[up].more,from)) Turn(up,1); }
        else if(up<rows.Count+tags.Count && Over(tags[up-rows.Count].area)) tags[up-rows.Count].press();
    }

    Row Line(Free.Knob k,float y,float high)
    {
        var r=new Row{knob=k}; var g=paper.Group(book,"Knob "+k.key,new(RowX,y),new(RowW,high)); r.area=g;
        r.back=paper.Box(g,Vector2.zero,new(RowW,high),new Color(.93f,.86f,.72f,.55f));
        Line(g,k.name,new(-126,high*.17f),new(200,28),18,MenuPaper.Ink,TextAlignmentOptions.Left); Line(g,k.note,new(-126,-high*.22f),new(200,22),13.5f,Soft,TextAlignmentOptions.Left);
        RectTransform Arrow(float x,string mark) { var b=paper.Group(g,mark,new(x,0),new(38,Mathf.Min(48,high-6))); paper.Box(b,Vector2.zero,b.sizeDelta,MenuPaper.Cream); paper.Text(b,mark,Vector2.zero,new(36,34),20,MenuPaper.Plum); return b; }
        r.less=Arrow(4,"←"); r.more=Arrow(210,"→"); r.value=paper.Text(g,"",new(107,high*.12f),new(150,32),20,MenuPaper.Plum);
        int n=k.values.Length; float gap=Mathf.Min(16,140f/n); for(int i=0;i<n;i++) r.dots.Add(paper.Box(g,new(107+(i-(n-1)*.5f)*gap,-high*.27f),Vector2.one*(i==k.normal?9:7),Dot));
        return r;
    }

    /// 字太寬就縮小，不換行也不超出去。
    TextMeshProUGUI Line(Transform on,string text,Vector2 at,Vector2 size,float points,Color color,TextAlignmentOptions align=TextAlignmentOptions.Center)
    {
        var t=paper.Text(on,text,at,size,points,color,align); float w=t.GetPreferredValues(text).x; if(w>size.x) t.fontSize=points*size.x/w*.985f; return t;
    }

    void Refresh()
    {
        int moved=0;
        foreach(var r in rows)
        {
            int at=set[r.knob.key]; bool plain=at==r.knob.normal; if(!plain) moved++;
            float room=Thumbs.Pick(150,r.value.rectTransform.sizeDelta.x), points=Thumbs.Pick(20,22); r.value.fontSize=points; r.value.text=r.knob.Say(at); float w=r.value.GetPreferredValues(r.value.text).x; if(w>room) r.value.fontSize=points*room/w*.985f; r.value.color=plain?MenuPaper.Ink:MenuPaper.Rose;
            for(int i=0;i<r.dots.Count;i++) r.dots[i].color=i==at?plain?MenuPaper.Ink:MenuPaper.Rose:i==r.knob.normal?new Color(.36f,.26f,.50f,.60f):Dot;
            foreach(var (arrow,end) in new[]{(r.less,at==0),(r.more,at==r.knob.values.Length-1)}) arrow.GetComponentInChildren<TextMeshProUGUI>().color=end?new Color(.45f,.38f,.52f,.30f):MenuPaper.Plum;
        }
        state.text=moved==0?"全部是預設值，和一般遊玩一樣\n自由模式的成績不寫進紀念冊":$"調了 {moved} 項\n自由模式的成績不寫進紀念冊";
    }

    void Animate(float dt)
    {
        age+=dt; float e=1-Mathf.Pow(1-Mathf.Clamp01(age/.16f),3); book.localScale=Vector3.one*Mathf.Lerp(.95f,1,e)*Thumbs.Pick(1,Zoom);
        for(int i=0;i<rows.Count;i++) { var r=rows[i]; r.warm=Mathf.MoveTowards(r.warm,i==focus?1:0,dt*9); r.back.color=Color.Lerp(new Color(.93f,.86f,.72f,.55f),new Color(1,.80f,.34f,.72f),r.warm); }
        for(int i=0;i<tags.Count;i++) tags[i].look(focus==rows.Count+i);
    }

    // ---------------------------------------------------------------- 操作
    void Update()
    {
        if(!open) return; Animate(Mathf.Min(Time.unscaledDeltaTime,.05f)); if(leaving) return; var k=Keyboard.current;
        if(k!=null)
        {
            if(k.escapeKey.wasPressedThisFrame) { StartCoroutine(Shut(null)); return; }
            int all=rows.Count+tags.Count, step=(k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame?1:0)-(k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame?1:0);
            if(step!=0) { focus=(focus+step+all)%all; if(window && focus<rows.Count) Roll(Mathf.Clamp(roll,Step*(focus+1)-Window.height,Step*focus)); DisplaySettingsMenu.Cue("move"); }
            int turn=(k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame?1:0)-(k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame?1:0);
            if(turn!=0) { if(focus<rows.Count) Turn(focus,turn); else if(turn>0) { focus=0; DisplaySettingsMenu.Cue("move"); } else DisplaySettingsMenu.Cue("no"); }
            if(k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) { if(focus<rows.Count) { focus=rows.Count; DisplaySettingsMenu.Cue("move"); } else { tags[focus-rows.Count].press(); return; } }
        }
        if(Thumbs.On) { Finger(); return; }
        var m=Mouse.current; if(m==null) return; bool click=m.leftButton.wasPressedThisFrame; if(!click && m.delta.ReadValue().sqrMagnitude<=0) return; var at=m.position.ReadValue();
        bool Over(RectTransform r) => RectTransformUtility.RectangleContainsScreenPoint(r,at);
        for(int i=0;i<rows.Count;i++) if(Over(rows[i].area)) { Aim(i); if(click) { if(Over(rows[i].less)) Turn(i,-1); else if(Over(rows[i].more)) Turn(i,1); } return; }
        for(int i=0;i<tags.Count;i++) if(Over(tags[i].area)) { Aim(rows.Count+i); if(click) tags[i].press(); return; }
    }
    void Aim(int i) { if(focus==i) return; focus=i; if(!Thumbs.On) DisplaySettingsMenu.Cue("move"); }

    void Turn(int row,int way)
    {
        var k=rows[row].knob; int to=set[k.key]+way; if(to<0 || to>=k.values.Length) { DisplaySettingsMenu.Cue("no"); return; }
        set[k.key]=to; Free.Store(zone.id,set); Refresh(); DisplaySettingsMenu.Cue("turn");
    }
    void Reset() { foreach(var r in rows) set[r.knob.key]=r.knob.normal; Free.Store(zone.id,set); Refresh(); DisplaySettingsMenu.Cue("save"); }
    void Leave(bool free) => StartCoroutine(Shut(free));

    /// 等這一格的按鍵過去再走，關卡才不會把同一下 Enter 當成操作。null 是回校園。
    IEnumerator Shut(bool? play)
    {
        leaving=true; DisplaySettingsMenu.Cue(play==null?"close":"turn"); yield return null; open=leaving=false; PlayerContext.PanelOpen=false; if(sheet) Destroy(sheet.gameObject); sheet=null; rows.Clear(); tags.Clear();
        if(play is bool free) CampusZoneRegistry.Instance.Enter(zone,free?set:null); else { Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false; }
    }

    // ---------------------------------------------------------------- 測試用
    internal bool Shown => open; internal int Focus => focus; internal int Rows => rows.Count; internal RectTransform Sheet => sheet;
    internal string State => open?$"open {zone.id} focus {focus} "+string.Join(" ",rows.ConvertAll(r=>r.knob.key+"="+set[r.knob.key])):"closed";
    internal RectTransform Spot(int row,int side) => row<rows.Count?side<0?rows[row].less:side>0?rows[row].more:rows[row].area:tags[row-rows.Count].area;
    internal List<string> Faults() => paper==null?new List<string>{"not built"}:paper.Faults();
}
