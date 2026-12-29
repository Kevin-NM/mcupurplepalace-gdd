using System;
using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level07_Language
{
/// 07 觀光語文大樓《紙雕海關：地球蓋章台》。四個班次加一位貴賓：聽、轉地球儀、比對兩份證件，再「啪」一聲蓋章。
/// 規則在 CustomsRules、CustomsPlan、CustomsSim（純 C#），這裡只負責演出。
public sealed partial class GlobeCustomsGame : MonoBehaviour, ILevel, IKeepsake, IThumbs
{
    // 觸控：手指就是滑鼠，不需要別的鍵。按住證件先看會蓋在哪裡，放開才蓋。右邊的數字只在觸控時用。
    static readonly ThumbPlan hands=new(){ pointer=true };
    ThumbPlan IThumbs.Thumbs => ended?null:hands;
    static float Patient => Thumbs.Pick(1,1.3f); static float Calmer => Thumbs.Pick(1,.82f); static float Reach => Thumbs.Pick(1,1.3f); static float Slop => Thumbs.Pick(6,14);

    enum Mode { Intro, Walk, Inspect, Judge, Swap, Luggage, Lineup, Hunt, Chase, Crush, Rest, Lost, Won }
    static readonly V deskEye=new(0,3.15f,-2.75f), deskLook=new(0,2.33f,0), wideEye=new(0,4.3f,-7.0f), wideLook=new(0,2.35f,3), boardEye=new(2.62f,3.32f,.55f), boardLook=new(2.78f,3.24f,3.6f);

    public event Action OnLevelCleared, OnLevelExited;
    Mode mode;
    Answer verdict;
    Action<bool> done;
    CustomsSim sim;
    CustomsStage stage;
    GlobeDesk globe;
    Paperwork papers;
    StampHand hand;
    BearRig bear;
    Camera view;
    readonly List<(Guest who,PaperTraveler doll)> line=new();
    readonly List<PaperTraveler> folk=new(), row=new();
    PaperTraveler guest;
    FogImpostor boss;
    Transform suitcase, sticker;
    float dt, freeze, shake, caseAge;
    bool ended, timeout;

    /// 同一次遊戲裡離開再進來，從離開的那一班接著做。過關或重開遊戲就清掉。
    [Kept] static CustomsSim kept; [Kept] static int keptAt;      // keptAt：存檔時正在處理第幾件事（從 1 數，0 是沒有），讀檔從它的開頭接著做
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() => kept=null;
    internal static int Seed=0;                   // 測試用：固定旅客

    public void Begin(Action<bool> finish)
    {
        done=finish;
        transform.position=PaintedStage.Anchor(new V(5200,110,0));
        stage=gameObject.AddComponent<CustomsStage>();
        stage.Build();
        view=stage.view;
        T Make<T>(string name) where T:Component { var g=new GameObject(name); g.transform.SetParent(transform,false); return g.AddComponent<T>(); }
        globe=Make<GlobeDesk>("Globe desk"); globe.Build(stage);
        papers=Make<Paperwork>("Documents"); papers.Build(stage);
        hand=Make<StampHand>("Stamps"); hand.Build(stage);
        bear=Make<BearRig>("Bear"); bear.Build(stage);
        bear.transform.localPosition=new(0,.40f,-2.1f);
        var cap=stage.Take("OfficerCap");
        cap.SetParent(stage.Find("Bear_Head pivot"),false);
        cap.localPosition=new(0,.80f,-.02f);
        BuildMarker();
        sound=SoundBoard.Open(transform,"Customs");
        Hud();
        globe.tick=()=>sound.Play("globe_tick",Mathf.Lerp(.55f,1,globe.Speed/240),.35f);
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        seen=eye=wideEye; faced=look=wideLook;
        sim=kept ??= new CustomsSim(Seed!=0?Seed:Environment.TickCount,DateTime.Today.Month);
        if(Free.On) { sim.shift=Free.Num("from",0); sim.full=Free.Num("hearts",CustomsSim.Hearts); }
        sim.leisure=Free.Times(Free.Limit)*Patient; sim.rush=Free.Times("rush")*Calmer; sim.calm=Free.Safe;
        sim.kind=(WeatherRuleHub.Instance?.Latest?.weather ?? "").Contains("雨")?5:0;
        globe.northWinter=new World{month=DateTime.Today.Month}.NorthWinter;
        sim.practice=Drill.On;
        int at=keptAt-1; keptAt=0; StartShift(sim.shift,!Drill.On,Drill.On?-1:at);
    }

    void StartShift(int which,bool intro,int at=-1)
    {
        StopAllCoroutines();
        Sweep();
        // 燈亮燈滅要從熄燈那一下接起
        if(at>=0) { while(at>0 && sim.dark && sim.slots[at].kind!=Kind.Dark) at--; sim.at=at-1; sim.dark=false; sim.lost=false; intro=false; } else sim.Open(which);
        note=null; next=null; verdict=Answer.Ignored; timeout=false;
        freeze=shake=0;
        hand.Hold(-1);
        papers.Hide(); papers.Checklist(which==0?0:-1);
        globe.Route(sim.route); globe.Run(false);
        stage.Calm(); stage.scanning=false; stage.Scan(null); stage.dark=0; stage.fakesOut=false;
        stage.Turn(Mathf.Min(which,3),true);
        stage.bubble.localScale=V.zero;
        hud.dark=false;
        AlbumPanel(false);
        Hush();
        mode=Mode.Intro;
        StartCoroutine(Play(intro));
    }

    /// 收掉場上所有臨時的人和東西。
    void Sweep()
    {
        foreach(var (_,t) in line) if(t) Destroy(t.gameObject);
        foreach(var t in folk) if(t) Destroy(t.gameObject);
        foreach(var t in row) if(t) Destroy(t.gameObject);
        foreach(var b in bags) if(b.body) Destroy(b.body.gameObject);
        line.Clear(); folk.Clear(); row.Clear(); bags.Clear();
        if(guest) Destroy(guest.gameObject);
        if(boss) Destroy(boss.gameObject);
        if(suitcase) Destroy(suitcase.gameObject);
        if(sticker) Destroy(sticker.gameObject);
        foreach(var t in props) if(t) Destroy(t.gameObject);
        props.Clear();
        guest=null; boss=null; suitcase=null; sticker=null;
    }
    readonly List<Transform> props=new();

    /// 打擊停頓時 dt 為零，流程也跟著停住。
    IEnumerator Wait(float seconds) { for(float t=0;t<seconds;t+=dt) yield return null; }

    IEnumerator Play(bool intro)
    {
        while(true)
        {
            yield return Opening(intro);
            for(Slot s=sim.Next();s!=null;s=sim.Next())
            {
                Climate();
                yield return s.kind switch
                {
                    Kind.Serve=>Serve(s), Kind.Swap=>Swap(), Kind.Luggage=>Luggage(), Kind.Dark=>Blackout(true), Kind.Light=>Blackout(false),
                    Kind.Lineup=>Lineup(), Kind.Papers=>Papers(), Kind.Hunt=>Hunt(), Kind.Chase=>Chase(), Kind.Crush=>Crush(), _=>Win()
                };
                while(mode==Mode.Lost) yield return null;
                if(s.kind==Kind.Win) { kept=null; Finish(true); yield break; }
            }
            yield return Rest();
            sim.Open(sim.shift+1);
            intro=true;
        }
    }

    void Climate() { globe.nightTo=sim.world.night?1:0; globe.seasonTo=sim.world.season?1:0; }

    // ---------------------------------------------------------------- 開班與下班
    static readonly string[] checks={"檢查　機票・照片・效期","檢查　機票・照片・行李條・行李","檢查　機票・照片・效期・夜航卡","檢查　機票・照片・效期・衣服","檢查　每一張都看"};

    IEnumerator Opening(bool full)
    {
        int s=sim.shift;
        mode=Mode.Intro;
        Climate(); globe.nightTo=s==2?1:0;
        LineUp();
        papers.Checklist(s==0?0:-1);
        if(Drill.On) { eye=deskEye+V.back*.75f; look=deskLook+V.up*.33f; yield return Wait(.4f); yield break; }
        if(full) stage.Post("","","");
        if(s==4) { stage.alarm=.35f; }
        if(full)
        {
            eye=wideEye; look=wideLook;
            if(stage.scene!=Mathf.Min(s,3)) { stage.Turn(Mathf.Min(s,3),false); sound.Play("page_turn"); yield return Wait(1.5f); }
            hud.Shout(s==0?"紙雕海關":CustomsPlan.title[s],s==4?new Color(.92f,.62f,1):gold,1.7f);
            sound.Play(s==4?"laugh_big":"bell");
            title=s==0?"歡迎來到紙雕海關，今天由你蓋章":$"{CustomsPlan.title[s]}　{CustomsPlan.place[s]}";
            yield return Wait(1.9f);
        }
        // 規定貼上看板，鏡頭先帶過去看一眼。
        eye=boardEye; look=boardLook;
        yield return Wait(.45f);
        stage.Post(CustomsPlan.rule[s],CustomsPlan.why[s],checks[s]);
        title=$"今日規定　{CustomsPlan.rule[s]}";
        sound.Play("rule");
        yield return Wait(full?2.3f:1.2f);
        title="";
        eye=deskEye; look=deskLook;
        yield return Wait(.35f);
    }

    IEnumerator Rest()
    {
        mode=Mode.Rest;
        eye=wideEye; look=wideLook;
        title=$"{CustomsPlan.title[sim.shift]}結束，辛苦了！";
        hud.Shout("下班！",gold,1.2f);
        sound.Play("yes_3");
        bear.cheering=true;
        yield return Wait(.9f);
        AlbumPanel(true);
        skip=false;
        for(float t=0;t<4.2f && !(skip && t>.4f);t+=dt) yield return null;
        AlbumPanel(false);
        bear.cheering=false;
        Clear(folk);
    }
    bool skip; string title="";
    static void Clear(List<PaperTraveler> list) { foreach(var t in list) if(t) Destroy(t.gameObject); list.Clear(); }

    // ---------------------------------------------------------------- 隊伍
    static V Place(int i) => i switch { 0=>new(1.95f,0,4.4f), 1=>new(3.4f,0,5.1f), _=>new(4.9f,0,5.8f) };

    /// 排隊的人和接下來的旅客一致，少了就從右邊走進來。
    void LineUp()
    {
        var ahead=sim.Ahead(3);
        for(int i=line.Count-1;i>=0;i--) if(!ahead.Contains(line[i].who)) { Destroy(line[i].doll.gameObject); line.RemoveAt(i); }
        var now=new List<(Guest,PaperTraveler)>();
        for(int i=0;i<ahead.Count;i++)
        {
            int k=line.FindIndex(l=>l.who==ahead[i]);
            var t=k>=0?line[k].doll:null;
            if(!t) { t=Doll(ahead[i].look,true); t.Seat(new V(9.5f+i*1.4f,0,7.2f)); }
            t.Go(Place(i)); now.Add((ahead[i],t));
        }
        line.Clear(); line.AddRange(now);
    }

    PaperTraveler Doll(Look looks,bool solid)
    {
        var t=new GameObject("Traveler").AddComponent<PaperTraveler>();
        t.transform.SetParent(transform,false);
        t.Build(stage,looks,solid);
        return t;
    }

    /// 替這本護照拍照，翻開放到桌上。
    void Issue(Guest g)
    {
        var sitter=Doll(g.photo,false);
        sitter.Tick(0);
        papers.Put(g,stage.Shoot(sitter.gameObject,0));
        sound.Play("papers");
    }

    // ---------------------------------------------------------------- 一位旅客
    IEnumerator Serve(Slot s)
    {
        mode=Mode.Walk;
        var g=sim.guest;
        int k=line.FindIndex(l=>l.who==g);
        guest=k>=0?line[k].doll:Doll(g.look,true);
        if(k>=0) line.RemoveAt(k); else guest.Seat(new V(9.5f,0,7.2f));
        guest.Go(CustomsStage.Counter);
        LineUp();
        if(sim.shift==0) papers.Checklist(sim.at switch{0=>0,1 or 2=>1,3=>2,_=>3});
        while(!guest.ready) yield return null;
        if(g.shadow) guest.Haunt();
        if(g.pet>=0) { guest.Bring(g.pet); sound.Play("pet",1,.25f); }
        globe.Route(sim.route);
        Issue(g);
        Say(g.hello,g.voice);
        stage.scanning=g.items!=null;
        if(g.items!=null)
        {
            suitcase=stage.Copy("Case",transform);
            stage.Skin(suitcase,"LibCoat").SetColor("_Tint",guest.Coat);
            suitcase.localPosition=V.down*9;
            caseAge=0;
        }
        lesson=s.tip!=null && g.misses==0;
        if(sim.patienceMax>0 && !warned) { warned=true; Note(sim.kind>0?"旅客趕飛機，上面是耐心條。外面下雨，大家多等你 5 秒":"旅客趕飛機，上面的耐心條會慢慢變短",3); }
        verdict=Answer.Ignored; timeout=false;
        mode=Mode.Inspect;
        while(verdict==Answer.Ignored && !timeout) yield return null;
        if(mode!=Mode.Lost) mode=Mode.Judge;
        yield return Wait(.32f);
        hand.Hold(-1);
        yield return timeout?Tired(g):verdict switch { Answer.Approved=>Depart(g), Answer.Caught=>g.fog?Expel(g):Fix(g), _=>Slip(g) };
        if(guest) { guest.Drop(); folk.Add(guest); }
        guest=null;
        if(suitcase) { Destroy(suitcase.gameObject); suitcase=null; }
        stage.Scan(null); stage.scanning=false;
        globe.Route(Array.Empty<int>());
        yield return Wait(.15f);
    }
    bool lesson, warned;

    string Flight => "PP-"+(sim.total*7+101);
    string Bound(Guest g) => Atlas.nations[g.ticket].name;

    IEnumerator Depart(Guest g)
    {
        guest.Cheer(true);
        Say(g.thanks,g.voice);
        stage.Depart($"{Flight}　{Bound(g)}　<color=#5CFFB0>登機</color>");
        yield return Wait(.95f);
        Postage();
        papers.Return();
        yield return Wait(.45f);
        Hush();
        guest.Drop();
        guest.Fold();
        sound.Play("fold");
        yield return Wait(.6f);
        sound.Play("plane");
        yield return Wait(.55f);
    }

    /// 真的旅客弄錯了，提醒他就好。
    IEnumerator Fix(Guest g)
    {
        Say(g.sorry,g.voice);
        Note(g.Reason(caughtFlaw,sim.world),3.4f);
        stage.Depart($"{Flight}　{Bound(g)}　<color=#FFD866>改證件</color>");
        yield return Wait(1.0f);
        papers.Return();
        yield return Wait(.7f);
        Hush();
        guest.Cheer(true);
        guest.Go(new V(-9.5f,0,4.2f));
        yield return Wait(.7f);
    }

    IEnumerator Expel(Guest g)
    {
        Say(g.sorry,g.voice*.7f);
        Note(g.Reason(caughtFlaw,sim.world),3.4f);
        stage.Depart($"{Flight}　{Bound(g)}　<color=#FF6A78>退件</color>");
        yield return Wait(.6f);
        papers.Return();
        if(guest.pet) { PaintedStage.Burst(stage.smoke,guest.pet.position+V.up*.3f,16); guest.Drop(); }
        guest.Unmask(false);
        sound.Play("torn_off");
        yield return Wait(.5f);
        Hush();
        yield return Wait(.9f);
        sound.Play("sparkle");
    }

    /// 放錯了不算數，同樣的考題換一位再來。
    IEnumerator Slip(Guest g)
    {
        Say(g.fog?"嘻嘻嘻，謝謝放行！":"咦，這樣可以嗎？登機門會擋我吧……",g.fog?.6f:g.voice);
        if(g.fog) { guest.Drop(); guest.Unmask(true); sound.Play("laugh"); } else guest.Upset();
        papers.Return();
        yield return Wait(1.6f);
        Hush();
        if(!g.fog) { guest.Go(new V(-9,0,4.6f)); yield return Wait(.6f); }
    }

    IEnumerator Tired(Guest g)
    {
        Say("等太久了，飛機要飛了！",g.voice);
        guest.Upset();
        papers.Return();
        yield return Wait(1.5f);
        Hush();
        guest.Go(new V(-9,0,4.6f));
        yield return Wait(.7f);
    }

    /// 蓋錯國家時換一本乾淨護照，重新來過。
    IEnumerator Reissue()
    {
        mode=Mode.Judge;
        yield return Wait(1.6f);
        globe.Route(sim.route);
        Issue(sim.guest);
        Say(sim.guest.hello,sim.guest.voice);
        mode=Mode.Inspect;
    }

    // ---------------------------------------------------------------- 判定的演出
    void Ouch(string why)
    {
        shake=Mathf.Max(shake,.35f);
        Later("no",freeze>0?.13f:0);
        hud.Flash(new Color(.9f,.1f,.3f,.35f));
        Note(why,4.5f);
        if(!sim.lost) return;
        mode=Mode.Lost; Ease.Failed();
        hand.Hold(-1);
        hud.Shout("海關大亂！",pink,2.2f);
    }

    /// 全關的主角：桌上的證件、映像管螢幕、紙偶和紫霧，敲起來各是各的聲音。
    void Thump(V world,Proof on)
    {
        float pan=Mathf.Clamp(transform.InverseTransformPoint(world).x*.14f,-.5f,.5f);
        sound.Play(on==Proof.Bag?"stamp_screen":on is Proof.Person or Proof.Animal?"stamp_soft":"stamp",1,pan);
        shake=Mathf.Max(shake,.22f); freeze=.045f;
        PaintedStage.Burst(stage.ring,world,1);
        PaintedStage.Burst(stage.stars,world,7);
    }

    void Green(Proof on)
    {
        if(on is not (Proof.Passport or Proof.Photo or Proof.Date)) { Note("綠章要蓋在護照右頁的圓圈",1.6f); return; }
        var g=sim.guest;
        bool king=sim.Now.kind==Kind.Papers;
        if(!king && !sim.Routed) { Note(g.via>=0?"他要轉機：在地球儀上依序點兩個地方":"先轉動地球儀，點選他要去的地標",2); return; }
        // 綠章一律落在簽證圓圈，圖案才完整。
        V world=papers.Center(Proof.Passport);
        hand.Slam(transform.InverseTransformPoint(world),papers.transform.up,()=>
        {
            Thump(world,Proof.Passport);
            int picked=sim.route.Count>0?sim.route[^1]:g.target;
            var flaws=g.Inspect(sim.world);
            var a=sim.Green(Proof.Passport);
            if(king) { hud.Shout("等等！",pink,1); Ouch("這疊證件裡有一個地方對不起來，用紅章"); return; }
            papers.Print(Proof.Passport,world,"LibMark"+picked,greenInk,.66f);
            switch(a)
            {
                case Answer.Approved:
                    Yes(sim.streak);
                    hud.Shout(sim.streak>2?$"連續 {sim.streak} 位！":"核准！",mint,.8f);
                    verdict=a; break;
                case Answer.Fooled:
                    hud.Shout(g.fog?"被騙了！":"看漏了！",pink,1.2f);
                    Ouch(g.Reason(flaws[0],sim.world)); verdict=a; break;
                case Answer.WrongCountry:
                    guest.Upset();
                    string want=(g.via>=0?Atlas.nations[g.via].name+"，再到":"")+Atlas.nations[g.target].name;
                    Say(g.via>=0?"順序不對啦，我會迷路的！":$"我要去的不是{Atlas.nations[picked].name}啦！",g.voice);
                    hud.Shout(g.via>=0?"航線不對！":"蓋錯國家！",pink,1.1f);
                    Ouch($"他要去的是{want}");
                    if(mode!=Mode.Lost) StartCoroutine(Reissue());
                    break;
            }
        });
    }
    Flaw caughtFlaw;

    static string Called(Proof on) => on switch { Proof.Ticket=>"機票", Proof.Photo=>"照片", Proof.Date=>"效期", Proof.Tag=>"行李條", Proof.Form=>"申報單", Proof.Hour=>"夜航卡", Proof.Cert=>"寵物證", Proof.Animal=>"寵物", Proof.Bag=>"行李", _=>"外表" };

    void Red(Proof on,V at,V normal)
    {
        if(on is Proof.None or Proof.Passport) { Note("紅章要蓋在對不起來的地方",2.2f); return; }
        if(on==Proof.Bag && !stage.scanning) { Note("X 光機還沒啟動",1.5f); return; }
        V world=transform.TransformPoint(at);
        if(on is not (Proof.Bag or Proof.Person or Proof.Animal)) { world=papers.Center(on); normal=papers.transform.up; }
        hand.Slam(transform.InverseTransformPoint(world),normal,()=>
        {
            Thump(world,on);
            var g=sim.guest;
            bool king=sim.Now.kind==Kind.Papers;
            var flaws=g.Inspect(sim.world);
            var a=sim.Red(on);
            string place=Called(on);
            switch(a)
            {
                case Answer.Caught:
                    caughtFlaw=flaws.Find(f=>Guest.Shows(f,on));
                    Mark(on,world);
                    hud.Shout(king?$"破綻 {sim.round} / 3":sim.streak>2?$"連續 {sim.streak} 位！":g.fog?"退件！":"好險！",g.fog?new Color(1,.45f,.40f):mint,.9f);
                    Yes(king?sim.round:sim.streak);
                    verdict=a; break;
                case Answer.Unfair:
                    guest.Upset();
                    Say(g.cast==Cast.Granny?"冤枉啊！\n那是芋頭，單子上有寫！":"冤枉啊！\n我的證件都是真的！",g.voice);
                    hud.Shout("冤枉人了！",pink,1.1f);
                    Ouch($"這位旅客沒問題，{place}是正確的"); break;
                case Answer.Hint: Later("no"); Note($"{place}沒問題。但確實有地方對不起來，再找找",3); break;
                case Answer.WrongSpot: Ouch($"{place}沒問題，兩份兩份再比一次"); break;
            }
        });
    }

    void Mark(Proof on,V world)
    {
        var stampMap=Resources.Load<Texture2D>("LibMark8");
        if(on is not (Proof.Bag or Proof.Person or Proof.Animal)) { papers.Print(on,world,"LibMark8",redInk,on==Proof.Ticket?.70f:.50f); return; }
        bool screen=on==Proof.Bag;
        var g=stage.Card("Stamp",stage.Square(screen?.7f:on==Proof.Animal?.55f:.95f),screen?stage.Glow(0,new Color(2.2f,.25f,.3f),stampMap):stage.Ink(0,stampMap,redInk),screen?stage.scanScreen:on==Proof.Animal?guest.pet:guest?guest.flip:boss?boss.transform:transform).transform;
        g.position=world+V.back*(screen?.02f:.10f);
        Destroy(g.gameObject,screen?1.4f:4);
    }

    public void RetryLevel() => StartShift(sim.shift,false);
    public void ExitLevel() => Finish(mode==Mode.Won);

    void Finish(bool won)
    {
        if(ended) return;
        ended=true;
        if(won) { kept=null; OnLevelCleared?.Invoke(); } else OnLevelExited?.Invoke();
        done?.Invoke(won);
    }
}
}
