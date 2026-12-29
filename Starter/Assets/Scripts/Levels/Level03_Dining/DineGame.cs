using System;
using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;

namespace MingChuan.Level03_Dining
{
/// 03 第二餐廳《滑盤特快車》。四條長吧台，學生從左邊走過來，把他要的餐滑過去；他吃完會把空碗滑回來，要在掉下桌之前接住。
/// 五個時段，一段比一段忙，最後是中午尖峰與四位餓鬼學長。三顆心用完只重來這一段；中途離開，同一次遊戲裡會從這一段接著做。
public sealed partial class DineGame : MonoBehaviour, ILevel, IKeepsake, IThumbs
{
    internal enum Mode { Intro, Ready, Play, Over, Outro }
    [Kept] static int keptStage, keptTries, keptLost, keptBest; [Kept] static string moment; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() => keptStage=keptTries=keptLost=keptBest=0;
    Action<bool> done; internal DineSim sim; internal DineHall hall; internal DineHud hud; internal SoundBoard sound; PalaceMusic music; internal Mode mode; internal bool finished; internal int retries, total; internal static int Seed;     // 測試用：不是 0 就固定抽籤
    /// 觸控放寬：客人走得慢一點、空碗滑得慢一點，按住吧台鍵也晚一點才開始連續換。
    static float Calmer => Thumbs.Pick(1,.82f); static float Hold => Thumbs.Pick(.26f,.38f);
    float holdUp, holdDown, sayHold, clock, warn, rushGoal; int note, streak; float lastServe=-9; bool rang, moved, caughtOne, saidGhost, saidRunner; Oops lastOops; readonly HashSet<string> told=new();
    static readonly Color Warm=new(.86f,.36f,.06f); static readonly string[] Named={"飯糰","湯麵","珍奶"};

    public void Begin(Action<bool> finish)
    {
        done=finish; sim=new DineSim{full=Free.Num("hearts",DineSim.Hearts),hurry=Free.Times("walk")*Calmer,slide=Free.Times("back")*Calmer,calm=Free.Safe}; if(Free.On) keptStage=Free.Num("from",0); sim.best=keptBest; sim.lost=keptLost; Load(keptStage,keptTries); if(Drill.On) Rehearse(); sim.frozen=true;
        sound=SoundBoard.Open(transform,"Dining"); hall=gameObject.AddComponent<DineHall>(); hall.Build(sim); hall.Open(sim.open,true); hall.cleared=sim.stage; sound.transform.SetParent(transform,false);
        hud=new GameObject("Dine HUD",typeof(RectTransform)).AddComponent<DineHud>(); hud.transform.SetParent(transform,false); hud.Build(Thumbs.Say("W、S／↑↓ 換吧台　J、K、L／1、2、3 滑出餐點　空白鍵 上菜鈴　Esc 暫停",""));
        music=FindFirstObjectByType<PalaceMusic>(); Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false; StartCoroutine(Intro());
    }
    void Load(int stage,int tries) { sim.Begin(stage,Seed!=0?Seed+stage*97+tries*13:Environment.TickCount&0xffff,tries); total=sim.queue.Count; keptStage=stage; keptTries=tries; }

    // ---------------------------------------------------------------- 開場與換段
    static IEnumerator Wait(float s) { for(float t=0;t<s;t+=Time.deltaTime) yield return null; }
    static bool Skip() { var k=Keyboard.current; return k!=null && !LevelPause.Frozen && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.jKey.wasPressedThisFrame); }
    IEnumerator Intro()
    {
        mode=Mode.Intro; hud.Play(false,1,false); hall.hideLane=true; if(Drill.On) { hall.hideLane=false; hall.Frame(sim.open); hall.Open(sim.open,true); hud.Play(true,1,false); yield return Wait(.3f); Go(); yield break; }
        if(moment!=null) { yield return Ready(true); yield break; }      // 讀檔回來，直接接到那一刻
        if(sim.stage==0)
        {
            // 從招牌和菜單看起，掠過用餐區，最後落在主廚身上
            hud.Title("U 第二餐廳","滑盤特快車：把餐滑過去，把空碗接回來",Warm,3.6f); hall.Shot(new V(.2f,3.1f,6.4f),9.4f,10,-7,2); hall.Cut(); float t=0;
            for(;t<1.7f;t+=Time.deltaTime) { hall.Shot(new V(.2f+.5f*t,3.05f,6.4f),9.4f-t*.35f,10,-7+t*2.5f,30); if(t>.5f && Skip()) break; yield return null; }
            hall.Shot(new V(3.2f,1.1f,1.4f),10.5f,24,24,2.6f); for(t=0;t<2.0f;t+=Time.deltaTime) { if(t>.2f && Skip()) break; yield return null; }
        }
        yield return Ready(sim.stage>0);
    }
    /// 每一段開始前的兩秒：掀開新的吧台，說這一段多了什麼。這時候已經可以換吧台。
    IEnumerator Ready(bool resume)
    {
        mode=Mode.Ready; sim.frozen=true; var s=DineMenu.Stages[sim.stage]; hall.hideLane=false; hall.Frame(sim.open); hall.cook.Jump(); bool wider=sim.stage>0 && sim.open>DineMenu.Stages[sim.stage-1].open; hall.Open(sim.open,resume); if(wider && !resume) sound.Play("open");
        hud.Play(true,sim.dishes,sim.bells); Show(); string body=sim.stage switch{0=>"一位一位來，先滑一份飯糰試試看",1=>"多一條吧台，多一道湯麵",2=>"三條吧台，珍奶上架，還有趕課的同學",3=>"餓鬼學長一份吃不飽，要兩份",_=>"撐過這一波，把餓鬼學長通通餵飽"};
        hud.Title($"{s.time}　{s.name}",body,Warm,sim.stage==0?2.2f:2.8f); if(sim.stage>0 || resume) sound.Play("stage"); rushGoal=sim.stage==4?1:0; yield return Wait(sim.stage==0?.9f:1.7f); Go();
    }
    static readonly string[] Fixed={"scout","scoutSim","full","hurry","slide","calm","frozen","news"};
    void Go() { if(moment!=null && !Drill.On) { Freeze.Pour(moment,sim,Fixed); moment=null; Show(); } sim.frozen=false; sim.news.Clear(); mode=Mode.Play; clock=0; streak=0; sayHold=0; sound.Play("start"); }

    // ---------------------------------------------------------------- 規則那邊發生的事，變成畫面與聲音
    float Pan(float x) => Mathf.Clamp((5-x)*.085f,-.5f,.5f);
    static readonly string[] SlideName={"slide_plate","slide_bowl","slide_cup"}, YumName={"yum_plate","yum_bowl","yum_cup"}, CatchName={"catch_plate","catch_bowl","catch_cup"};
    void News()
    {
        for(int i=0;i<sim.news.Count;i++)
        {
            var e=sim.news[i]; int d=(int)e.dish; switch(e.what)
            {
                case DineNews.Enter: hall.Nudge(e.lane,5); sound.Play(e.guest.kind==GuestKind.Ghost?"growl":e.guest.kind==GuestKind.Runner?"runner":"enter",1,Pan(9)); if(e.guest.kind==GuestKind.Ghost && !saidGhost) { saidGhost=true; Tell("餓鬼學長要吃兩份，第一份只會退一半",4.2f); } if(e.guest.kind==GuestKind.Runner && !saidRunner) { saidRunner=true; Tell("趕課的同學跑得特別快",3); } break;
                case DineNews.Serve: hall.cook.Throw(); hud.Press(d); sound.Play(SlideName[d],1,Pan(1.5f)); PaintedStage.Burst(hall.dust,hall.transform.TransformPoint(hall.At(e.lane,.4f,DineHall.Out)),3); streak=Time.time-lastServe<.55f?streak+1:1; lastServe=Time.time; if(streak==3) Praise("三連發！",.9f); break;
                case DineNews.Yum: { sound.Play(YumName[d],1,Pan(e.at)); Climb(); var at=hall.transform.TransformPoint(hall.At(e.lane,e.at,DineHall.Out)+V.up*.5f); PaintedStage.Burst(hall.sparks,at,6); PaintedStage.Burst(hall.steam,at,2); hall.kick=Mathf.Max(hall.kick,.12f); break; }
                case DineNews.More: sound.Play("growl",.9f,Pan(e.at)); sound.Play("set",.8f,Pan(e.at)); break;
                case DineNews.Bowl: sound.Play("set",1,Pan(e.at)); if(e.guest.kind==GuestKind.Ghost) sound.Play("full",1,Pan(e.at)); break;
                case DineNews.Teeter: if(e.lane!=sim.lane) sound.Play("teeter",1,Pan(0)); break;
                case DineNews.Catch: case DineNews.Perfect:
                {
                    bool fine=e.what==DineNews.Perfect; caughtOne=true; hall.cook.Catch(fine); sound.Play(CatchName[d],1,Pan(0)); Climb(); var at=hall.At(e.lane,e.at,DineHall.Back); hall.Toss(DineHall.Empty(e.dish),at,new V(7.9f,1.1f,at.z+.3f),.30f,.9f,null); if(fine) { sound.Play("perfect"); PaintedStage.Burst(hall.sparks,hall.transform.TransformPoint(at+V.up*.4f),16); Praise(e.power>.35f?"千鈞一髮！":"剛剛好！",.9f); hall.kick=Mathf.Max(hall.kick,.25f); } break;
                }
                case DineNews.Move: hall.cook.Jump(); moved=true; steps++; sound.Play("step",1,.2f); break;
                case DineNews.Wall: hall.cook.Wall(e.power); break;
                case DineNews.Bell: rang=true; hall.cook.Ring(); sound.Play("bell"); Praise("開動囉，大家坐好！",1.6f); break;
                case DineNews.BellFull: sound.Play("bellfull"); if(!rang) Tell(Thumbs.Say("鈴滿了！太忙的時候按空白鍵，大家會先坐好","鈴滿了！太忙的時候按上菜鈴，大家會先坐好"),4.5f); break;
                case DineNews.Oops: Mistake(e); break;
                case DineNews.Stage: StartCoroutine(Cleared()); break;
                case DineNews.Over: StartCoroutine(Over()); break;
            }
            if(e.what is DineNews.Yum or DineNews.Catch or DineNews.Perfect && sim.combo>0) Milestone();
        }
        sim.news.Clear();
    }
    void Praise(string text,float seconds) => hud.Pop(text,hall.view.WorldToViewportPoint(hall.transform.TransformPoint(hall.cook.Crown)),seconds);
    int nextMark=20; void Milestone() { if(sim.combo<20) nextMark=20; if(sim.combo<nextMark) return; Praise($"連續 {nextMark}！",1.1f); sound.Play("combo"); hall.cook.Feel("CookHappy",1.2f); nextMark+=20; }
    /// 連著做對時，輕輕往上爬五聲音階，讓順手的感覺聽得出來。
    void Climb() { if(sim.combo<4) { note=0; return; } if(sim.combo%2==0) { sound.Play("note_"+note%8,Mathf.Min(1,.5f+sim.combo*.01f)); note=note%8==7?3:note+1; } }

    void Mistake(DineEvent e)
    {
        lastOops=e.oops; var spot=hall.At(e.lane,Mathf.Clamp(e.at,0,DineSim.Length),0); float show=DineSim.GagTime+.35f; bool real=e.power>0; var who=hall.Actor(e.guest); if(real || sim.lesson) { hall.Punch(e.oops==Oops.Reached||e.oops==Oops.Dropped||e.oops==Oops.Wrong?hall.cook.At+new V(-.6f,.6f,0):spot); hall.kick=1; hud.hud.Flash(new Color(1,.25f,.12f,.30f)); if(music) music.Duck(.55f); StartCoroutine(Unduck()); }
        switch(e.oops)
        {
            case Oops.Reached: who?.Pounce(); StartCoroutine(After(.32f,()=>{ hall.cook.Bitten(); sound.Play("bite"); PaintedStage.Burst(hall.crumbs,hall.transform.TransformPoint(hall.cook.Crown),24); })); sound.Play("pounce"); hud.Oops("等太久，先咬你一口！",-1,show); break;
            case Oops.Dropped: hall.Toss(DineHall.Empty(e.dish),hall.At(e.lane,0,DineHall.Back),new V(6.35f,.05f,hall.At(e.lane,0,0).z-.75f),.26f,.22f,()=>{ hall.Smash(new V(6.35f,.05f,hall.At(e.lane,0,0).z-.75f),e.dish); sound.Play("smash"); hall.kick=1; }); hall.cook.Sorry(); hud.Oops("空碗沒接到，摔破了！",-1,show); break;
            case Oops.Wrong: who?.Refuse(); sound.Play("refuse",1,Pan(e.at)); hall.Toss(DineHall.Full(e.dish),spot+V.up*.5f,hall.cook.Crown,.34f,1.6f,()=>{ hall.cook.Splat(e.dish); sound.Play("splat"); PaintedStage.Burst(hall.crumbs,hall.transform.TransformPoint(hall.cook.Crown),18); }); hud.Oops(e.guest!=null?$"我點的是{Named[(int)e.guest.Want]}！":"送錯了！",e.guest!=null?(int)e.guest.Want:-1,show); break;
            case Oops.Lost: hall.Professor(e.lane,e.dish); sound.Play("lost",1,-.45f); hall.cook.Sorry(); hud.Oops("沒有人接，滑出門了！",-1,show); break;
        }
    }
    IEnumerator Unduck() { yield return Wait(1.1f); if(music) music.Duck(1); }
    static IEnumerator After(float s,Action then) { for(float t=0;t<s;t+=Time.deltaTime) yield return null; then(); }

    IEnumerator Cleared()
    {
        mode=Mode.Ready; keptLost=sim.lost; keptBest=sim.best; int s=sim.stage; hall.cleared=s+1; hall.cook.Feel("CookHappy",2.4f); PaintedStage.Burst(hall.confetti,hall.transform.TransformPoint(hall.cook.Crown),26); hud.hud.Say(""); if(s==4) { keptStage=keptTries=keptLost=keptBest=0; yield return Wait(.5f); yield return Outro(); yield break; }
        hud.hud.Shout(sim.hearts==sim.full && s>0?"零失誤！":"漂亮！",DineHud.Gold,1.1f); sound.Play("clear"); yield return Wait(1.35f); hall.Wipe(); Load(s+1,0); yield return Ready(false);
    }

    IEnumerator Over()
    {
        mode=Mode.Over; Ease.Failed(); retries++; keptTries=sim.tries+1; int left=Remaining; if(music) music.Duck(.5f); yield return Wait(DineSim.GagTime+.1f); sound.Play("over"); hud.Fail("手忙腳亂！",(left>0?$"這一段還剩 {left} 位客人。":"就差最後幾個碗！")+"\n"+(lastOops switch{Oops.Reached=>"先顧快走到底的那一位。",Oops.Dropped=>"碗往右滑的時候，提早站到那條吧台。",Oops.Wrong=>"看清楚泡泡再按：綠三角、紅圓、藍直的。",_=>"打勾的客人已經有餐在路上，不用再送。"})); yield return Wait(.3f); while(!Again()) yield return null; Retry();
    }
    static bool Again() { var k=Keyboard.current; var m=Mouse.current; return !LevelPause.Frozen && (k!=null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.rKey.wasPressedThisFrame) || m!=null && m.leftButton.wasPressedThisFrame); }
    internal void Retry() { hall.Wipe(); Load(sim.stage,sim.tries+1); hud.Fail(null,null); if(music) music.Duck(1); hall.Frame(sim.open); Show(); sim.frozen=false; mode=Mode.Play; clock=0; note=0; sound.Play("start"); Tell("再來一次！客人會走慢一點",2); }
    int Remaining { get { int n=sim.queue.Count-sim.next; foreach(var g in sim.guests) if(g.state is GuestState.Walk or GuestState.Push or GuestState.Eat) n++; return n; } }

    // ---------------------------------------------------------------- 結尾：四位學長變回牛奶色，大家擠在吧台後面一起跳
    IEnumerator Outro()
    {
        mode=Mode.Outro; hud.Play(false,1,false); hall.hideLane=true; if(music) music.Duck(.45f); rushGoal=0; hall.Shot(new V(.8f,1.2f,-1.3f),9.5f,20,0,2.6f); hall.cook.party=true; hall.cook.Jump(); sound.Play("step"); yield return Wait(.55f); sound.Play("land"); hall.kick=.5f; yield return Wait(.25f); hall.mendGoal=1; sound.Play("purify"); hud.hud.Flash(new Color(1,.80f,.44f,.8f)); hall.kick=1; PaintedStage.Burst(hall.mist,hall.transform.position+new V(-3,1.4f,1),40); yield return Wait(.55f);
        hall.Wipe(); hall.Party(); hall.Shot(new V(.1f,1.0f,-.2f),16.8f,31,0,1.5f); yield return Wait(.5f); sound.Play("fanfare"); int lost=sim.lost; hud.Title("淨化完成！",$"最長連續 {sim.best} 次　"+(lost==0?"一次都沒有失手，金飯匙！":lost<=5?$"只失手 {lost} 次，銀飯匙":$"失手 {lost} 次，木飯匙"),Warm,5.4f);
        for(float t=0;t<5.2f;t+=Time.deltaTime) { hall.Shot(new V(.1f,1.0f,-.2f),16.8f-t*.4f,31-t*1.2f,-4+t*1.7f,3); if(Mathf.Repeat(t,.42f)<Time.deltaTime) PaintedStage.Burst(hall.confetti,hall.transform.TransformPoint(new V(UnityEngine.Random.Range(-5f,6f),2.6f,UnityEngine.Random.Range(-3f,4f))),14); if(t>4.3f) hud.hud.dark=true; yield return null; }
        yield return Wait(.4f); Close(true);
    }
    void Close(bool won) { if(finished) return; finished=true; if(won) keptStage=keptTries=keptLost=keptBest=0; moment=null; done(won); }

    // ---------------------------------------------------------------- 操作與提示
    void Step(int way) { sim.Move(way); }
    void Drive(Keyboard k,float dt)
    {
        // 按住會連續換，第一下之後停久一點才開始連
        bool up=k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame, down=k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame; if(up) { Step(-1); holdUp=Hold; } if(down) { Step(1); holdDown=Hold; }
        if(k.wKey.isPressed || k.upArrowKey.isPressed) { holdUp-=dt; if(holdUp<=0 && !up && sim.lane>0) { Step(-1); holdUp=.12f; } } else holdUp=Hold; if(k.sKey.isPressed || k.downArrowKey.isPressed) { holdDown-=dt; if(holdDown<=0 && !down && sim.lane<sim.open-1) { Step(1); holdDown=.12f; } } else holdDown=Hold;
        if(mode!=Mode.Play) return; if(k.jKey.wasPressedThisFrame || k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) Send(0); if(k.kKey.wasPressedThisFrame || k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) Send(1); if(k.lKey.wasPressedThisFrame || k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) Send(2); if(k.spaceKey.wasPressedThisFrame) sim.Ring();
    }
    void Send(int d) { if(d<sim.dishes) sim.Serve((Dish)d); }
    string pending; void Tell(string text,float seconds) { if(Drill.On) return; sayHold=seconds; pending=text; }
    void Coach(float dt)
    {
        if(Drill.On) { Invite(); return; }
        clock+=dt; if(hud.Busy) { hud.hud.Say(""); return; } sayHold-=dt; if(sayHold>0) { hud.hud.Say(pending); return; } string s=""; Guest here=sim.Unserved(sim.lane), any=null; for(int l=0;l<sim.open;l++) { var g=sim.Unserved(l); if(g!=null && (any==null || g.x<any.x)) any=g; } Bowl coming=null; foreach(var b in sim.bowls) if(coming==null || b.x<coming.x) coming=b;
        if(sim.stage==0) s=coming!=null && !caughtOne?"空碗滑回來了，站在這裡就接得住":sim.served<2 && here!=null?Thumbs.Say("按 J，把飯糰滑過去","按右下的飯糰，滑過去給他"):"";
        else if(sim.stage==1)
        {
            if(coming!=null && coming.lane!=sim.lane && coming.x<6 && sim.caught<4) s="空碗快到了，"+(coming.lane<sim.lane?Thumbs.Say("按 W 往上","按上箭頭"):Thumbs.Say("按 S 往下","按下箭頭"))+"接住"; else if(!moved && any!=null && any.lane!=sim.lane) s=any.lane<sim.lane?Thumbs.Say("按 W 換到上面的吧台","按上箭頭換到上面的吧台"):Thumbs.Say("按 S 換到下面的吧台","按下箭頭換到下面的吧台"); else if(here!=null && here.Want==Dish.Noodle && told.Add("noodle"+sim.served) && told.Count<4) { Tell(Thumbs.Say("湯麵是 K","泡泡裡是紅圓，按湯麵"),1.6f); return; }
        }
        else if(sim.stage==2 && here!=null && here.Want==Dish.Tea && told.Add("tea")) { Tell(Thumbs.Say("珍奶是 L","泡泡裡是藍直的，按珍奶"),2); return; }
        else if(sim.stage>=2 && sim.bell>=1 && !rang && sim.guests.Count>4) s=Thumbs.Say("忙不過來就按空白鍵搖鈴","忙不過來就按上菜鈴"); hud.hud.Say(s);
    }
    void Show() { var s=DineMenu.Stages[sim.stage]; hud.Status($"{s.time}　{s.name}",Remaining,total,sim.hearts,sim.combo,sim.bell,sim.ringing>0); }

    // ---------------------------------------------------------------- 觸控：左手換吧台，右手按餐點；餐點與鈴的樣子由 DineHud 畫
    static ThumbPlan Hands(int dishes,bool bells)
    {
        var b=new List<ThumbPlan.Button>(); var keys=new[]{Key.J,Key.K,Key.L}; for(int i=0;i<dishes;i++) { var at=DineHud.DishAt(i,dishes); b.Add(ThumbPlan.Button.Bare(keys[i],at.x,at.y,DineHud.DishSize)); } if(bells) b.Add(ThumbPlan.Button.Bare(Key.Space,DineHud.BellAt.x,DineHud.BellAt.y,DineHud.DishSize)); return new ThumbPlan{ pad=ThumbPlan.Pad.UpDown, buttons=b.ToArray() };
    }
    static readonly ThumbPlan skip=new() { tap=Key.Space }; static readonly ThumbPlan[] plans=new ThumbPlan[8];
    ThumbPlan IThumbs.Thumbs { get { if(finished || mode==Mode.Outro || mode==Mode.Over && !hud.Failing) return null; if(mode is Mode.Intro or Mode.Over) return skip; int n=Mathf.Clamp(sim.dishes,1,3)*2+(sim.bells?1:0); return plans[n]??=Hands(Mathf.Clamp(sim.dishes,1,3),sim.bells); } }

    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => finished; bool ILevel.Cleared => sim!=null && sim.done && sim.stage==4 || mode==Mode.Outro; string ILevel.LeaveNote => sim.stage==0?"離開後要從第一段開始":$"再進來會從第 {sim.stage+1} 段接著做"; string ILevel.Here => DineMenu.Stages[sim.stage].time+"　"+DineMenu.Stages[sim.stage].name; void ILevel.Keep() { if(mode==Mode.Play && sim.gag<=0) { keptStage=sim.stage; keptTries=sim.tries; keptLost=sim.lost; keptBest=sim.best; moment=Freeze.Moment(sim,Fixed); } }
    void ILevel.Leave() => Close(((ILevel)this).Cleared); float ILevel.Runway => mode==Mode.Play?.8f:0; void ILevel.Paused() { holdUp=holdDown=.26f; } void ILevel.Resumed() { holdUp=holdDown=.4f; }
    (int,int) IKeepsake.Gathered => (sim.best,60); bool IKeepsake.Feat => sim.lost==0; bool IKeepsake.Patchy => keptStage>0;

    void Update()
    {
        float dt=Mathf.Min(Time.deltaTime,.10f); var k=Keyboard.current; if(k==null || finished) return;
        if(mode is Mode.Play or Mode.Ready) { Drive(k,dt); if(mode==Mode.Play) { sim.Advance(dt); News(); if(mode==Mode.Play) Coach(dt); } else { foreach(var e in sim.news) if(e.what==DineNews.Move) { hall.cook.Jump(); moved=true; sound.Play("step",1,.2f); } sim.news.Clear(); } if(mode is Mode.Play or Mode.Ready) Show(); }
        if(music) music.Rush(rushGoal); hall.Tick(dt); if(mode==Mode.Outro) hall.PartyTick(dt); hud.Tick(dt);
    }
    void OnDestroy() { if(music) { music.Duck(1); music.Rush(0); } Cursor.lockState=CursorLockMode.None; Cursor.visible=true; }
}
}
