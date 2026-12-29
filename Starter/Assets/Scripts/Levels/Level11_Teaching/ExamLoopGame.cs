using System;
using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;
using H = MingChuan.Level11_Teaching.ExamHall;
using Random = UnityEngine.Random;

namespace MingChuan.Level11_Teaching
{
/// 11 EE 綜合教學大樓《考場第 8 號：交卷輪迴》。第一人稱，被困在同一間考場，從午後考到深夜。
/// 一切正常就到講台交卷，有怪東西就從後門翹課。七節課：第 4 節點名找冒充的同學，第 5 節停電只能等閃電；第 3、5 節後各有一次下課（走廊比對門、樓梯間比對鏡子）。
/// 最後一節紫霧冒充教授，用前面學過的觀察拆穿三次，才發現他就是點名表上空著的第 8 號。規則都在 ExamRules.cs，這裡只負責演出。
public sealed partial class ExamLoopGame : MonoBehaviour, ILevel, IKeepsake, IThumbs
{
    enum Mode { Play, Blink, Show, Walk, Stair, Won }
    Action<bool> done;
    ExamHall hall;
    ExamHud hud;
    ExamSounds sound;
    ExamCorridor walk;
    ExamStair stair;
    PalaceMusic music;
    Camera eye;
    Mode mode;
    V pos, velocity;
    float yaw, pitch=8, stride, tickClock, idle, lastFlash, tipClock, stuck;
    internal ExamRun run;
    internal int wrongDoors, submits, skips;
    internal string lastReveal="";
    bool grounded=true, finished, skipShow, moodTold, albumTold;
    Step told=Step.Learn; bool toldAny;
    /// 同一次遊戲裡離開再進來，會接著同一題；過關就清掉。不寫進存檔。
    [Kept] static ExamRun kept; [Kept] static float[] keptSpot;      // 存檔時站在哪裡、看著哪裡
    /// 圖鑑記在這個名稱底下，和存檔無關；測試會換成自己的名稱。
    public static string Slot="Exam.Album";
    public static int Seed;
    readonly HashSet<int> album=new(); int fresh;
    V Origin => mode==Mode.Walk?ExamCorridor.Origin:mode==Mode.Stair?ExamStair.Origin:V.zero;
    bool Picking => run.step is Step.Profs or Step.Eyes or Step.Boxes;

    public void Begin(Action<bool> finish)
    {
        done=finish;
        transform.position=PaintedStage.Anchor(new V(9000,130,0));
        var w=WeatherRuleHub.Instance;
        float temperature=w && w.Latest!=null && w.Latest.valid ? w.Latest.temperature : float.NaN;
        hall=gameObject.AddComponent<ExamHall>();
        hall.Build(temperature);
        eye=hall.view;
        sound=new GameObject("Sounds").AddComponent<ExamSounds>(); sound.transform.SetParent(transform,false); sound.Build();
        walk=new GameObject("Corridor").AddComponent<ExamCorridor>(); walk.transform.SetParent(transform,false); walk.Build(hall); walk.transform.localPosition=ExamCorridor.Origin;
        stair=new GameObject("Landing").AddComponent<ExamStair>(); stair.transform.SetParent(transform,false); stair.Build(hall); stair.transform.localPosition=ExamStair.Origin;
        hud=new GameObject("Exam HUD",typeof(RectTransform)).AddComponent<ExamHud>(); hud.transform.SetParent(transform,false);
        hud.Build(Thumbs.Say("WASD 移動　滑鼠 環顧　E／左鍵 交卷、翹課、指認　Tab 圖鑑　R 從存點重來　Esc 暫停",""));
        music=FindFirstObjectByType<PalaceMusic>();
        if(music) music.Duck(.3f); // 考場安靜得詭異：配樂壓低，聽得到時鐘、冷氣和蟬
        Cursor.lockState=CursorLockMode.Locked;
        Cursor.visible=false;
        LoadAlbum();
        bool again=kept!=null && kept.step!=Step.Won;
        run=again?kept:new ExamRun(Seed!=0?Seed:Environment.TickCount,hall.HasTemp); kept=run; run.calm=Free.Safe; run.level=Ease.Applies?0:Free.Num("level",1); if(Free.On) { if(Free.Num("from",0)>0 || run.level!=1) run.From((Step)Free.Num("from",0)); }
        if(Drill.On) { Rehearse(-1); Setup(); return; }
        Setup();
        if(keptSpot!=null && mode==Mode.Play) { pos=new V(keptSpot[0],keptSpot[1],keptSpot[2]); yaw=keptSpot[3]; pitch=keptSpot[4]; Look(); } keptSpot=null;
        if(again) { toldAny=true; var (head,rule)=ExamRun.Rule(run.step); hud.Title(head,"接著上次的進度："+rule,4); told=run.step; }
        else hud.Title("EE 綜合教學大樓","考場第 8 號：交卷輪迴",3.4f);
    }

    // ---------------------------------------------------------------- 圖鑑
    /// 圖鑑記了幾格。紀念冊讀舊存檔時也用它。
    internal static int AlbumCount { get { ulong.TryParse(PlayerPrefs.GetString(Slot,"0"),out ulong bits); int n=0; for(int i=0;i<ExamRun.Stamps;i++) if((bits>>i&1)!=0) n++; return n; } }
    internal const int AlbumTotal=ExamRun.Stamps;
    void LoadAlbum() { ulong.TryParse(PlayerPrefs.GetString(Slot,"0"),out ulong bits); for(int i=0;i<ExamRun.Stamps;i++) if((bits>>i&1)!=0) album.Add(i); hud.Count(album.Count); }
    void Collect()
    {
        fresh=0; foreach(int i in run.stamps) if(album.Add(i)) fresh++;
        if(fresh==0) return;
        ulong bits=0; foreach(int i in album) bits|=1UL<<i; if(!Free.On) { PlayerPrefs.SetString(Slot,bits.ToString()); PlayerPrefs.Save(); } hud.Count(album.Count);
    }
    static readonly string[] tellShort={"紫煙同學","尾巴同學","紫色鉛筆","紫色考卷","發亮的眼睛"}, doorShort={"地墊不對","窗簾不對","掛牌不對"}, mirrorShort={"鏡中仙人掌","留下來考試","少了滅火器","倒立的椅子","紅色水桶","樓層變八樓","微笑時鐘"}, faultShort={"沒角教授","紫領帶教授","尾巴教授","亮眼教授","冒煙教授"};
    internal static string StampName(int i) => i<ExamRun.StampTell?H.names[i]:i<ExamRun.StampDoor?tellShort[i-ExamRun.StampTell]:i<ExamRun.StampMirror?doorShort[i-ExamRun.StampDoor]:i<ExamRun.StampFault?mirrorShort[i-ExamRun.StampMirror]:i<ExamRun.StampEight?faultShort[i-ExamRun.StampFault]:i==ExamRun.StampEight?"第 8 號小霧":"一次都沒錯";

    // ---------------------------------------------------------------- 擺出這一步
    internal static readonly V FrontSpot=new(0,0,11.0f), LineupSpot=new(0,0,6.3f), DeskSpot=new(0,0,10.3f);
    void Setup()
    {
        var s=run.step; var q=run.q; int hour=H.HourOf(s);
        walk.Close(); stair.Close(); hall.lit=false; hall.boltEvery=s==Step.Eyes?5.2f:run.tries[(int)s]>0?2.5f:3.1f;
        hall.Hour(hour);
        int n=Mathf.Clamp(ExamRun.PeriodOf(s)-1,0,6);
        hall.Mood(n,s is Step.Roll or Step.Profs or Step.Eyes or Step.Boxes || q.odd is H.Flip or H.Horns or H.Shadow or H.Creep or H.Guest);
        if(s is Step.Roll or Step.Eyes) { hall.sleeper=-1; hall.stretcher=-1; }
        if(q.odd<0) hall.Normal(); else { hall.guestStage=q.guestStage; hall.Apply(q.odd); }
        hall.Board(s);
        if(q.kid>=0) hall.Disguise(q.kid,q.tell);
        if(s==Step.Profs) hall.Lineup(q.faults);
        if(s==Step.Boxes) hall.BoxTrio(q.labels);
        sound.quietSky=s==Step.Dark || s==Step.Eyes;
        velocity=V.zero; grounded=true; idle=0; tipClock=0; stuck=0; hall.doorOpen=0; stride=0;
        mode=Mode.Play; pos=H.Spawn; yaw=0; pitch=8;
        string place="EE-008 考場第 8 號";
        if(s==Step.Hall) { mode=Mode.Walk; walk.Open(q,run.guestSeen>0); pos=ExamCorridor.Spawn; pitch=5; place="三樓走廊"; }
        else if(s==Step.Stair) { mode=Mode.Stair; stair.Open(q); foreach(int i in run.found) stair.Fix(i); if(run.found.Count>=q.diffs.Length) stair.Solve(); pos=ExamStair.Spawn; pitch=2; place="三樓樓梯間"; }
        else if(s==Step.Profs) { pos=LineupSpot; pitch=6; }
        else if(s==Step.Eyes) { pos=FrontSpot; yaw=180; pitch=-7; }
        else if(s==Step.Boxes) { pos=DeskSpot; pitch=16; }
        if(mode==Mode.Play) pos.y=H.Ground(pos);
        hud.Period(ExamRun.PeriodOf(s),Passed(s),hall.day.name,place);
        Look();
    }
    static int Passed(Step s) => s switch { Step.Hall => 3, Step.Stair => 5, Step.Won => 7, _ => ExamRun.PeriodOf(s)-1 };

    /// 新規則的一步，揭曉卡收起來之後在上方說明；同一步只在第一次完整說。
    void Announce(float wait)
    {
        var s=run.step; if(s is Step.Learn or Step.Easy or Step.Plain or Step.Hard) return;
        var (head,rule)=ExamRun.Rule(s); hud.Title(head,rule,toldAny && told==s?2.6f:4.4f,wait); told=s; toldAny=true;
    }

    void Restart()
    {
        StopAllCoroutines();
        hall.hold=false; hall.lit=false; hud.Circle(null,false); hud.Slip(null); hud.NoTitle();
        run.Again(); hud.Lids(0); Setup();
        hud.Reveal("從存點重來",run.step==Step.Learn?"先記住這間正常的考場":ExamRun.Rule(run.step).head,ExamHud.Yellow,1.8f); Announce(1.8f);
    }

    // ---------------------------------------------------------------- 回答
    void Choose(int answer)
    {
        if(mode is not (Mode.Play or Mode.Walk or Mode.Stair)) return;
        if(Drill.On) { StartCoroutine(Mark(answer)); return; }
        mode=Mode.Blink; Remember(); hud.Say(""); hud.NoTitle(); hud.Aim(false);
        if(ExamRun.Exam(run.step)) { if(answer==0) submits++; else skips++; }
        StartCoroutine(Turn(answer));
    }

    IEnumerator Shut(float seconds) { sound.Play("blink",.8f); for(float t=0;t<seconds;t+=Time.deltaTime) { hud.Lids(t/seconds); yield return null; } hud.Lids(1); }
    IEnumerator Part(float seconds) { sound.Play("blink",.6f); for(float t=0;t<seconds;t+=Time.deltaTime) { hud.Lids(1-t/seconds); yield return null; } hud.Lids(0); }

    IEnumerator Turn(int answer)
    {
        var s=run.step; var q=run.q; bool good=q.Good(answer), exam=ExamRun.Exam(s), odd=q.odd>=0;
        string what=odd?hall.Reveal(q.odd):"";
        if(exam && answer==0) sound.Play("submit");
        else if(exam)
        {
            sound.Play("door");
            for(float t=0;t<.35f;t+=Time.deltaTime) { hall.doorOpen=Mathf.SmoothStep(0,1,t/.35f); yield return null; }
        }
        else if(good && s is Step.Roll or Step.Eyes or Step.Profs) yield return Expose(s,q);
        else if(good && s==Step.Boxes) sound.Play("submit");
        else if(!good && s==Step.Boxes) { hall.bite=answer; hall.biting=1; sound.Play("snicker"); sound.Play("broom",.5f); yield return Wait(.8f); }
        yield return Shut(.18f);
        run.Answer(answer); Collect();
        string head, body; Color accent=ExamHud.Green; float seconds;
        if(good)
        {
            string slip=run.Slip(s);
            if(run.step==Step.Won) { kept=null; StartCoroutine(Farewell()); yield break; }
            if(slip!=null) yield return ReadSlip(slip);
            (head,body,seconds)=s switch
            {
                Step.Roll or Step.Eyes => ("抓到了！",$"冒充的{H.kidNames[q.kid]}{H.tellNames[q.tell]}",2.4f),
                Step.Profs => ("找到真的教授！","另外兩位都是紫霧",2.2f),
                Step.Hall => ("找對教室了","天黑得真快，考試還沒完",1.8f),
                Step.Stair => ("鏡子恢復正常","走廊的燈又亮了，回考場吧",1.8f),
                _ => odd?("翹課成功！","剛才"+what,2.6f):("交卷成功","剛才那一節很正常",1.6f)
            };
            sound.Play("right",odd?1:.7f); lastReveal=odd?what:"";
        }
        else
        {
            sound.Play("wrong"); lastReveal=what;
            if(exam && !odd) { yield return Wait(.4f); head="想太多了"; body=NormalNote(); seconds=4; }
            else { yield return Show(s,q,answer,what); head=exam?"漏看了":"再試一次"; body=Missed(s,q,answer,what); seconds=2.8f; }
            if(ExamRun.PeriodOf(run.step)<ExamRun.PeriodOf(s)) head+=$"，退回第 {ExamRun.PeriodOf(run.step)} 節";
            sound.Play("rewind",.8f); accent=ExamHud.Red;
        }
        Setup(); freeze=true;
        yield return Wait(.12f); yield return Part(.32f);
        if(fresh>0 && good) { body+=$"　　圖鑑＋{fresh}"; sound.Play("stamp",.8f); }
        if(run.step is not (Step.Learn or Step.Easy or Step.Plain or Step.Hard)) seconds=Mathf.Min(seconds,good?2.0f:3.2f); // 後面接著規則牌，兩張不疊在一起
        hud.Reveal(head,body,accent,seconds); Announce(seconds+.1f); if(run.step==Step.Dark || run.step==Step.Eyes) sound.Play("power");
        freeze=false;
    }
    bool freeze; // 眼睛張開之前不能動

    string Missed(Step s,Question q,int a,string what) => s switch
    {
        Step.Roll or Step.Eyes => $"{H.kidNames[a]}是真的。冒充的是{H.kidNames[q.kid]}：{H.tellNames[q.tell]}",
        Step.Profs => $"那一位{H.faultNames[Mathf.Max(0,q.faults[a])]}，是紫霧",
        Step.Boxes => $"那個寫的是「{q.labels[a]}」，要找「{ExamRun.TrueLabel}」",
        _ => what
    };

    IEnumerator ReadSlip(string text)
    {
        skipShow=false; hud.Slip(text); hud.Say(Thumbs.Say("按 E 或左鍵繼續","點一下繼續")); sound.Play("slip");
        for(float t=0;t<4.2f && !skipShow;t+=Time.deltaTime) yield return null;
        hud.Slip(null); hud.Say(""); skipShow=false;
    }

    /// 拆穿的瞬間：偽裝散成紫煙，站在那裡的是紫色同學。
    IEnumerator Expose(Step s,Question q)
    {
        sound.Play("poof"); hall.lit=true;
        void Puff(V at) { PaintedStage.Burst(hall.smoke,hall.transform.TransformPoint(at),26); }
        if(s==Step.Profs) { for(int i=0;i<3;i++) if(i!=q.right) { hall.HideProf(i); Puff(H.profSpots[i]+V.up*1.2f); } int k=q.right==1?0:1; hall.Unmask(H.profSpots[k],0,1.5f); }
        else { hall.HideKid(q.kid); var seat=hall.kids[q.kid].transform.localPosition; Puff(seat+V.up*.6f); hall.Unmask(seat,180,1); }
        sound.Play("snicker"); yield return Wait(1.25f);
    }

    /// 正常的一節卻翹課了：說出這節有哪些變化其實是正常的。
    string noteFor="";
    string NormalNote() => noteFor.Length>0?$"剛才那節很正常。{noteFor}都是每節會變的":"剛才那節很正常";
    void Remember()
    {
        var n=new List<string>();
        if(run.step!=Step.Learn) n.Add("天色"); if(hall.profHome!=H.ProfAt) n.Add("教授站的位置"); if(hall.sleeper>=0) n.Add("打瞌睡的人"); else if(hall.catOnSill) n.Add("窗台的貓");
        noteFor=string.Join("、",n);
    }

    /// 答錯了：鏡頭拉近，用粉筆圈起來。要比較的異常會和原本的樣子來回切換，讓你看出差在哪。
    IEnumerator Show(Step s,Question q,int answer,string what)
    {
        mode=Mode.Show; skipShow=false; hall.hold=true; hall.lit=true;
        int id=q.odd; bool exam=ExamRun.Exam(s), compare=exam && hall.Tier(id)==2; aimAt=V.zero;
        void Point() { if(exam) Aim(id); else Spy(s,q,answer); }
        hud.Reveal(exam?"漏看了！":"不是這個",exam?what:Missed(s,q,answer,what),ExamHud.Red,compare?5.2f:3.6f); hud.Circle(exam || s is Step.Roll or Step.Eyes?"剛才":s==Step.Profs?"這是紫霧":"",true); hud.Say(Thumbs.Say("按 E 或左鍵跳過","點一下跳過"));
        Point(); yield return Part(.22f); sound.Play("circle");
        float total=compare?4.6f:3.0f, flip=0; bool shown=true;
        for(float t=0;t<total && !skipShow;t+=Time.deltaTime)
        {
            if(compare && t>1.3f && (flip-=Time.deltaTime)<=0)
            {
                flip=.8f; shown=!shown;
                if(shown) hall.Apply(id); else hall.Normal();
                hud.Circle(shown?"剛才":"原本",shown); sound.Play("page",.7f);
            }
            if(id!=H.Creep || shown) Point();
            yield return null;
        }
        yield return Shut(.18f);
        hud.Circle(null,false); hud.Say(""); hall.hold=false; hall.lit=false;
        mode=Mode.Blink;
    }

    V aimAt;
    void Aim(int id)
    {
        var focus=hall.odd==id || aimAt==V.zero?hall.Focus(id):aimAt; aimAt=focus; Stare(hall.From(id),focus,hall.Zoom(id));
    }
    void Spy(Step s,Question q,int answer)
    {
        if(s is Step.Roll or Step.Eyes) Stare(hall.KidFrom(q.kid),hall.KidFocus(q.kid),q.tell==4?20:30);
        else if(s==Step.Profs) Stare(new V(0,H.Ground(new V(0,0,8.4f)),8.4f),hall.ProfFocus(answer,q.faults[answer]),26);
        else Stare(new V(0,.15f,10.6f),H.BoxSpot(answer)+V.up*.16f,24);
    }
    void Stare(V from,V focus,float zoom)
    {
        from+=V.up*1.52f; var d=focus-from; yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg; pitch=-Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg;
        eye.transform.localPosition=from; eye.transform.localRotation=Quaternion.Euler(pitch,yaw,0); eye.fieldOfView=zoom;
    }

    static IEnumerator Wait(float s) { for(float t=0;t<s;t+=Time.deltaTime) yield return null; }
    /// 可以按 E 或左鍵跳過的停頓。
    IEnumerator Beat(float s) { skipShow=false; for(float t=0;t<s && !skipShow;t+=Time.deltaTime) yield return null; skipShow=false; }

    // ---------------------------------------------------------------- 收場
    /// 三次都拆穿了：他從箱子裡出來，把自己的考卷也交了，點名表的第 8 格有了名字。
    IEnumerator Farewell()
    {
        mode=Mode.Won; hall.Hour(8); hall.Mood(6,true); hall.sleeper=hall.stretcher=-1; hall.catOnSill=false; hall.Normal(); hall.Period(7); hud.Period(7,7,hall.day.name,"EE-008 考場第 8 號");
        var here=new V(.95f,0,11.1f); hall.Unmask(here,0,1.3f); hall.guest.Face(0); hall.prof.Face(1);
        pos=new V(-.1f,0,8.9f); pos.y=H.Ground(pos); yaw=7; pitch=8; velocity=V.zero; Look();
        yield return Wait(.3f); sound.Play("poof",.7f); yield return Part(.35f);
        hud.Say("紫色同學：「三次都被你認出來……我只是不想讓大家下課。」"); yield return Beat(3.4f);
        hud.Say("教授：「第 8 號，原來你一直都在。考卷拿來，一起下課吧。」"); sound.Play("prof",.6f); yield return Beat(3.6f);
        hud.Say(""); hall.guest.Face(2); hall.guest.waving=true;
        var paper=hall.HandIn; paper.gameObject.SetActive(true); V a=here+new V(-.3f,.95f,-.1f), b=H.BoxAt+V.up*.32f; sound.Play("page");
        for(float t=0;t<1;t+=Time.deltaTime/.9f) { float u=Mathf.SmoothStep(0,1,t); paper.localPosition=V.Lerp(a,b,u)+V.up*.55f*Mathf.Sin(u*Mathf.PI); paper.localRotation=Quaternion.Euler(20-110*u,160*u,0); paper.localScale=V.one*1.5f; yield return null; }
        paper.gameObject.SetActive(false); sound.Play("submit"); hall.Register(true); sound.Play("stamp",.8f);
        hud.Reveal("點名表第 8 號：小霧，到！","他也交卷了",ExamHud.Yellow,2.6f); yield return Beat(1.8f);
        yield return Shut(.2f); StartCoroutine(Finale());
    }

    IEnumerator Finale()
    {
        // 下課鐘響，大家轉身歡呼，考卷摺成紙飛機從窗戶飛出去，紫霧散去。
        mode=Mode.Won;
        hall.Unmask(V.zero,180,1); hall.Seat8(); hall.guest.waving=true; hall.Board(Step.Won); hall.Period(7); hall.Register(true); hud.Period(7,7,"下課","EE-008 考場第 8 號");
        pos=H.Spawn; velocity=V.zero; yaw=0; pitch=4; Look();
        yield return Wait(.2f);
        yield return Part(.4f); hud.Say("");
        sound.Play("bell"); hall.ring=1;
        if(music) music.Duck(1);
        yield return Wait(1.4f);
        hud.Title("下課！",run.misses==0?"一次都沒錯，考場第 8 號的紫霧散了":"考場第 8 號的紫霧散了",4.5f);
        foreach(var k in hall.kids) { k.cheering=true; k.Face(2); }
        hall.prof.cheering=true; hall.prof.Face(1); hall.guest.cheering=true; hall.guest.Face(2);
        sound.Play("cheer");
        StartCoroutine(Planes());
        for(float t=0;t<5.2f;t+=Time.deltaTime)
        {
            hall.fog=Mathf.Clamp01(1-t/2.2f); hall.glory=Mathf.Clamp01(t/2.2f); hall.ring=Mathf.Clamp01(1-(t-2.6f)/1.4f);
            yaw=Mathf.LerpAngle(yaw,t<2.6f?-26:-48,1-Mathf.Exp(-1.2f*Time.deltaTime)); pitch=Mathf.Lerp(pitch,-4,1-Mathf.Exp(-1.2f*Time.deltaTime)); Look();
            if(Random.value<Time.deltaTime*5) PaintedStage.Burst(hall.sparkle,hall.transform.TransformPoint(new V(Random.Range(-5f,5f),Random.Range(1.5f,4.5f),Random.Range(3f,13f))),8);
            yield return null;
        }
        hud.hud.dark=true;
        yield return Wait(1.1f);
        if(!finished) { finished=true; done(true); }
    }

    IEnumerator Planes()
    {
        float[] windows={5.6f,8.1f,10.6f,13.1f};
        var from=new List<V>();
        foreach(var t in hall.tips) from.Add(t);
        for(int r=0;r<4;r++) foreach(float x in new[]{-4.8f,-1.8f,3.3f,4.8f}) { if(from.Count>=hall.planes.Count) break; from.Add(H.Seat(r,x).tip); }
        var flights=new List<(Transform p,V a,V b,V c,V d,float start)>();
        for(int i=0;i<hall.planes.Count && i<from.Count;i++)
        {
            var a=from[i]+V.up*.05f; float wz=windows[0];
            foreach(var z in windows) if(Mathf.Abs(z-a.z)<Mathf.Abs(wz-a.z)) wz=z;
            wz+=Random.Range(-.45f,.45f);
            flights.Add((hall.planes[i],a,a+new V(Random.Range(-.6f,.2f),1.4f+Random.value*.6f,Random.Range(-.3f,.3f)),new V(-6.3f,3.1f+Random.value*.9f,wz),new V(-15,6+Random.value*3,wz+Random.Range(-3f,3f)),i*.09f));
        }
        float clock=0; var last=new V[flights.Count];
        while(clock<6)
        {
            clock+=Time.deltaTime;
            for(int i=0;i<flights.Count;i++)
            {
                var (p,a,b,c,d,start)=flights[i];
                float u=(clock-start)/3.2f;
                p.gameObject.SetActive(u>0 && u<1);
                if(u<=0 || u>=1) continue;
                if(u-Time.deltaTime/3.2f<=0) sound.Play("plane",.8f,-.4f);
                // 三次 Bézier：從桌上升起，轉向窗戶，飛出去。
                float s=1-u; V at=s*s*s*a+3*s*s*u*b+3*s*u*u*c+u*u*u*d;
                p.localPosition=at; p.localScale=V.one*1.7f;
                var dir=at-last[i]; last[i]=at;
                if(dir.sqrMagnitude>1e-6) p.localRotation=Quaternion.LookRotation(dir)*Quaternion.Euler(0,0,12*Mathf.Sin(clock*6+i));
            }
            yield return null;
        }
    }

    // ---------------------------------------------------------------- moving and looking
    void Look()
    {
        float bob=Mathf.Sin(stride*2)*.018f;
        eye.transform.localPosition=Origin+pos+V.up*(1.52f+(grounded?bob:0));
        eye.transform.localRotation=Quaternion.Euler(pitch,yaw,0);
    }

    bool Walk(Keyboard k,float dt)
    {
        V dir=new(k.dKey.ReadValue()-k.aKey.ReadValue(),0,k.wKey.ReadValue()-k.sKey.ReadValue()); if(Thumbs.Walk!=Vector2.zero) dir=new(Thumbs.Walk.x,0,Thumbs.Walk.y);
        dir=Quaternion.Euler(0,yaw,0)*V.ClampMagnitude(dir,1)*3.1f*Free.Times("walk");
        velocity.x=Mathf.Lerp(velocity.x,dir.x,1-Mathf.Exp(-12*dt));
        velocity.z=Mathf.Lerp(velocity.z,dir.z,1-Mathf.Exp(-12*dt));
        var before=pos;
        var step=pos+new V(velocity.x,0,velocity.z)*dt; bool flat=mode is Mode.Walk or Mode.Stair;
        pos=mode==Mode.Walk?ExamCorridor.Collide(pos,step):mode==Mode.Stair?ExamStair.Collide(pos,step):H.Collide(pos,step);
        pos.y=flat?0:Mathf.MoveTowards(pos.y,H.Ground(pos),dt*4.5f);
        V moved=pos-before; moved.y=0;
        bool walking=moved.magnitude>dt*.4f;
        if(walking)
        {
            float was=stride; stride+=moved.magnitude*2.2f;
            if((int)(was/Mathf.PI)!=(int)(stride/Mathf.PI)) sound.Play("step");
        }
        return walking;
    }

    float Facing(V local)
    {
        var d=transform.TransformPoint(local)-eye.transform.position;
        return V.Angle(eye.transform.forward,d);
    }

    // ---------------------------------------------------------------- 觸控
    string act; static ExamLoopGame me;       // 右下角那顆動作鍵現在寫什麼；null 就收起來
    static readonly ThumbPlan hands=new() { pad=ThumbPlan.Pad.Stick, look=true, buttons=new ThumbPlan.Button[]{ new(() => me && !me.freeze && me.mode is Mode.Play or Mode.Walk or Mode.Stair?me.act:null,Key.E,112,128,152), new("圖鑑",Key.Tab,62,662,92), new("重來",Key.R,166,662,92) } }, skip=new() { tap=Key.E }, book=new() { tap=Key.Tab };
    ThumbPlan IThumbs.Thumbs { get { me=this; return finished?null:hud.Reading?book:mode is Mode.Won or Mode.Show || hud.Slipping?skip:hands; } }

    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => finished;
    bool ILevel.Cleared => mode==Mode.Won;
    string ILevel.Here => ExamRun.Rule(run.step).head;
    void ILevel.Keep() { kept=run; if(mode==Mode.Play && grounded) keptSpot=new[]{pos.x,pos.y,pos.z,yaw,pitch}; }
    string ILevel.LeaveNote => $"離開後再進來，會接著考「{ExamRun.Rule(run.step).head.Replace("　"," ")}」";
    void ILevel.Leave() { bool won=((ILevel)this).Cleared; if(won) kept=null; finished=true; done(won); }
    (int,int) IKeepsake.Gathered => (AlbumCount,AlbumTotal); bool IKeepsake.Feat => run.misses==0;

    void Update()
    {
        float dt=Mathf.Min(Time.deltaTime,.05f);
        var k=Keyboard.current;
        if(k==null || finished) return;
        var eyeAt=eye.transform.position;
        hall.Tick(dt,eyeAt);
        if(walk.gameObject.activeSelf) walk.Tick(dt,eyeAt);
        if(stair.gameObject.activeSelf) stair.Tick(dt,pos,eyeAt);
        hud.Tick(dt);
        Ambience(dt);
        bool use=k.eKey.wasPressedThisFrame || Mouse.current?.leftButton.wasPressedThisFrame==true;
        if(mode==Mode.Won) { skipShow|=use; return; }
        if(k.tabKey.wasPressedThisFrame && !freeze && !Drill.On && mode is Mode.Play or Mode.Walk or Mode.Stair) { bool on=!hud.Reading; hud.Album(on,album,StampName); hud.Say(""); sound.Play("page"); albumTold=true; }
        if(hud.Reading) return;
        if(k.rKey.wasPressedThisFrame && !Drill.On) { Restart(); freeze=false; return; }
        if(mode==Mode.Show || mode==Mode.Blink) { skipShow|=use; if(mode==Mode.Blink) Look(); return; }
        if(freeze) { Look(); return; }
        Vector2 mouse=Mouse.current?.delta.ReadValue()??Vector2.zero;
        yaw+=mouse.x*.11f; looked+=Mathf.Abs(mouse.x)*.11f;
        pitch=Mathf.Clamp(pitch-mouse.y*.11f,-70,70);
        bool walking=Walk(k,dt);
        Look(); act=null;
        idle=walking?0:idle+dt; tipClock+=dt; stuck+=dt;
        if(mode==Mode.Walk) Doors(use); else if(mode==Mode.Stair) Mirror(use); else if(Picking) Pick(use); else Lesson(use);
    }

    /// 還在揭曉或說明規則的時候，不要用一般提示蓋住注意力；指到東西時照樣說。
    void Tip(string text,bool target) => hud.Say(!target && (hud.Revealing || hud.Titling)?"":text);

    void Lesson(bool use)
    {
        V flat=new(pos.x-H.BoxAt.x,0,pos.z-H.BoxAt.z); var s=run.step;
        bool atBox=pos.z>10.85f && flat.magnitude<1.95f && Facing(H.BoxAt+V.up*.2f)<55;
        bool atDoor=pos.z<1.45f && Mathf.Abs(pos.x)<1.5f && Facing(H.DoorAt)<60;
        if(s==Step.Roll) { Pick(use); return; }
        hud.Aim(atBox||atDoor);
        string tip="";
        if(atBox) { act="交卷"; tip=Thumbs.Say("按 E 或左鍵交卷","一切正常，就把考卷交出去"); if(use) { Choose(0); return; } }
        else if(atDoor) { act="翹課"; tip=Thumbs.Say("按 E 或左鍵從後門翹課","有怪東西，就從後門翹課"); if(use) { Choose(1); return; } }
        else if(s==Step.Learn) tip=idle<20?"第 1 節一定正常：記住這間考場，再到講台交卷":Thumbs.Say("往前走到講台，對著交卷箱按 E","往前走到講台，對著交卷箱按「交卷」");
        else if(s==Step.Easy && !moodTold) { tip="天色、教授站的位置每節都會變，那些是正常的"; if(tipClock>9) moodTold=true; }
        else if(s==Step.Dark && (tipClock<12 || idle>9)) tip="等閃電亮了再看：正常就交卷，有怪東西就從後門走";
        else if(s==Step.Plain && !albumTold && album.Count>0 && tipClock<7) tip=Thumbs.Say("抓到的怪事會收進圖鑑，按 Tab 可以看","抓到的怪事會收進右上角的圖鑑");
        else if(idle>10) tip="一切正常就到講台交卷，有怪東西就從後門翹課";
        Tip(tip,atBox||atDoor);
    }

    static string Where(float x) => x<0?"靠窗那一邊":"靠佈告欄那一邊";
    /// 指認：準星最靠近的那一位或那個箱子。
    void Pick(bool use)
    {
        var s=run.step; int best=-1; float near=s==Step.Boxes?Thumbs.Pick(15,19):s==Step.Profs?Thumbs.Pick(11,14):Thumbs.Pick(8,12); int n=s is Step.Roll or Step.Eyes?ExamRun.KidCount:3;
        bool close=s!=Step.Boxes || pos.z>9.6f;
        for(int i=0;i<n && close;i++)
        {
            var at=s is Step.Roll or Step.Eyes?hall.kids[i].transform.localPosition+V.up*.72f:s==Step.Profs?H.profSpots[i]+V.up*1.35f:H.BoxSpot(i)+V.up*.15f;
            float a=Facing(at); if(s==Step.Profs) a=Mathf.Min(a,Facing(H.profSpots[i]+V.up*2)); if(a<near) { near=a; best=i; }
        }
        hud.Aim(best>=0); string tip="";
        if(best>=0)
        {
            act=s==Step.Boxes?"交卷":"指認"; string key=Thumbs.Say("按 E ","");
            tip=s switch { Step.Profs => $"{key}指認：{(best==0?"左邊":best==1?"中間":"右邊")}這位是真的教授", Step.Boxes => key+"把考卷交進這個箱子", _ => $"{key}指認：{H.kidNames[best]}是冒充的" };
            if(use) { Choose(best); return; }
        }
        else if(stuck>32) tip=s switch { Step.Profs => "真的教授有兩隻羊角、紅領帶，沒有尾巴", Step.Boxes => "要找的是「交卷處」三個字", _ => $"他好像坐在{Where(hall.kids[run.q.kid].transform.localPosition.x)}" };
        else if(tipClock<14 || idle>7) tip=s switch { Step.Roll => "沿著走道看每位同學，露出紫色的就是冒充的", Step.Eyes => "回頭看同學：眼睛在黑暗中發亮的就是他", Step.Profs => "和前面幾節的教授比一比，指出真的那一位", _ => "走近看箱子上的字，只有一個寫對" };
        Tip(tip,best>=0);
    }

    string sayLine=""; float sayClock;
    void Doors(bool use)
    {
        int i=walk.Facing(pos,eye.transform.forward); sayClock-=Time.deltaTime;
        hud.Aim(i>=0); bool shut=i>=0 && !walk.open[i]; if(shut) act="開門";
        string tip=sayClock>0?sayLine:shut?Thumbs.Say("按 E 或左鍵開門","和布告上的一樣嗎？一樣就開門"):stuck>45?walk.Clue:tipClock<16 || idle>7?"先看入口的布告，再找一模一樣的門":"";
        if(use && shut)
        {
            walk.open[i]=true; sound.Play("door");
            if(run.q.Good(i)) { sayClock=0; StartCoroutine(EnterDoor(i)); return; }
            run.Answer(i); wrongDoors++; sayLine=walk.Line(i); sayClock=4.2f; tip=sayLine; sound.Play(walk.order[i] switch{ExamCorridor.Room.Broom=>"broom",ExamCorridor.Room.Wall=>"brick",_=>"pages"});
        }
        Tip(tip,sayClock>0||shut);
    }
    IEnumerator EnterDoor(int i) { freeze=true; hud.Say(""); yield return Wait(.38f); freeze=false; Choose(i); }

    /// 樓梯間：指出鏡子裡外不一樣的東西，兩樣都對門才會開。
    void Mirror(bool use)
    {
        sayClock-=Time.deltaTime; string tip="";
        if(stair.solved)
        {
            bool at=stair.AtDoor(pos,eye.transform.forward); hud.Aim(at); if(at) act="回考場"; tip=at?Thumbs.Say("按 E 或左鍵回考場","門開了，回考場吧"):sayClock>0?sayLine:"右邊的門開了，回考場";
            if(use && at) { sound.Play("door"); Choose(run.q.diffs[1]); return; }
            hud.Say(tip); return;
        }
        int i=stair.Facing(eye.transform.localPosition-ExamStair.Origin,eye.transform.localRotation*V.forward,out _); hud.Aim(i>=0); if(i>=0 && !run.found.Contains(i)) act="指出";
        if(use && i>=0)
        {
            if(run.found.Contains(i)) { sayLine=$"{ExamStair.names[i]}已經修好了"; sayClock=1.6f; }
            else if(run.q.Good(i))
            {
                stair.Fix(i); sound.Play("glass"); foreach(bool m in new[]{false,true}) PaintedStage.Burst(hall.sparkle,stair.transform.TransformPoint(ExamStair.Focus(i,m)),16);
                int left=run.q.diffs.Length-run.found.Count-1; sayLine=$"找到了：鏡子裡的{ExamStair.wrong[i]}{(left>0?$"，還有 {left} 樣":"")}"; sayClock=3.4f; stuck=0; hud.NoTitle();
                // 最後一樣留到走出門才回答，題目不會在眼前換掉
                if(left>0) run.Answer(i); else { run.found.Add(i); stair.Solve(); sound.Play("right"); sound.Play("snicker",.7f); }
            }
            else { sayLine=$"{ExamStair.names[i]}裡外都一樣"; sayClock=1.8f; sound.Play("seat",.8f); }
        }
        if(sayClock>0) tip=sayLine;
        else if(i>=0) tip=Thumbs.Say("按 E ","")+$"指出：{ExamStair.names[i]}不一樣";
        else if(stuck>30) { int d=Array.Find(run.q.diffs,x => !run.found.Contains(x)); tip=ExamStair.Focus(d,false).z<1.5f?"有一樣在你背後那一邊，回頭比一比":ExamStair.Focus(d,false).x<0?"有一樣在鏡子左邊":"有一樣在鏡子右邊"; }
        else if(tipClock<14 || idle>7) tip=Thumbs.Say("鏡子裡有兩樣東西和外面不一樣，對準它按 E","鏡子裡有兩樣東西和外面不一樣，對準它按「指出」");
        Tip(tip,sayClock>0||i>=0);
    }

    // ---------------------------------------------------------------- 聲音
    float Pan(V local,out float far) { var d=transform.TransformPoint(local)-eye.transform.position; far=d.magnitude; return Mathf.Clamp(V.Dot(d.normalized,eye.transform.right)*.8f,-1,1); }

    void Ambience(float dt)
    {
        bool inside=!walk.gameObject.activeSelf && !stair.gameObject.activeSelf; float left=Pan(new V(-6.2f,3.6f,9),out _);
        // 底：冷氣一直在（停電就停），窗外依時間是蟬、雨或蟲
        sound.Beds(hall.dark?0:inside?1:.25f,mode==Mode.Won,hall.day,left,hall.odd==H.Sea?1:0,dt);
        if(hall.struck) { hall.struck=false; if(mode!=Mode.Show) sound.Play("strike",Random.Range(.7f,1f),left); }
        // 時鐘：平常一秒一響，倒轉時嗒嗒嗒停不下來。
        tickClock+=dt;
        float every=hall.odd==H.Clock?.125f:1;
        if(tickClock>=every)
        {
            tickClock%=every;
            if(inside) { float p=Pan(H.ClockAt,out var far); sound.Play("tick",Mathf.Clamp(1.4f/(1+far*.12f),.15f,1),p,hall.odd==H.Clock?1.12f:1); }
        }
        if(!inside) return;
        sound.Class(hall,this,dt,mode==Mode.Won);
        if(hall.flash>.9f && lastFlash<=.9f) sound.Play("zap",.5f);
        lastFlash=hall.flash;
        if(hall.crept) { hall.crept=false; float p=Pan(hall.prof.transform.localPosition,out var far); sound.Play(hall.Blackout?"flicker":"prof",Mathf.Clamp(1.6f/(1+far*.15f),.3f,1),p); }
    }
    internal (float pan,float far) Hear(V local) { float p=Pan(local,out var far); return (p,far); }

    void OnDestroy() { if(music) music.Duck(1); }
}
}
