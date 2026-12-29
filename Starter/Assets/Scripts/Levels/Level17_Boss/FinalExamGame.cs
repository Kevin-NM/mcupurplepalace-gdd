using System;
using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using R = UnityEngine.Random;

namespace MingChuan.Level17_FinalBoss
{
/// 17 正門《期中期末巨獸：總決戰》。
/// 一套規則疊三層：把牠的球打回去 → 用探照燈找出牠 → 指揮全校紙飛機齊射，最後騎上金色大飛機親手揮出最後一擊。
/// 第三人稱，鏡頭永遠朝著巨獸：三個階段都用同一個準星，巨獸、落點和自己隨時都在畫面裡。
public sealed partial class FinalExamGame : MonoBehaviour, ILevel, IKeepsake, IThumbs
{
    internal enum Mode { Show, Fight, Lamp, Dead, Ride, End }
    internal enum Ball { None, Held, Coming, Going }
    internal const int Lives=4; readonly int full=Free.Num("lives",Lives); readonly float power=Free.Times("power");
    static readonly V Spot=new(-600,140,600);
    /// 看過的演出可以跳過。測試時換掉名稱就不會動到玩家的紀錄。
    internal static string Slot="Gate17"; static string SeenKey => Slot+".Seen";

    Action<bool> done; internal GateStage stage; internal ExamBeast beast; internal Arsenal arms; internal AllyCrew crew; internal GateHud hud; internal GateSounds sound; internal Duel duel; internal BearRig bear; PalaceMusic music; Transform pen; TrailRenderer penTrail; Camera view;
    internal Mode mode; internal int act, lives=Lives, round, wins, hurts, whiffs, perfects, goods, passes, whacks; internal float hp=1; internal bool over, control;
    CursorLockMode oldLock; bool oldVisible; bool wet;
    // 輸入
    Keyboard kb; Mouse ms; bool click, hold, press; float clickKept, jumpKept; Vector2 moveIn, drag; internal Vector2 aim; internal bool paint;
    // 手感
    float dt, real, freeze, slow, slowTo=1, shake, punch, immune, swing=1, lockout, combo, comboAge=9, shoveAge=9, stride, clock, bearYaw, steps; V shove; int seen; bool skippable, wantSkip;
    // 金球
    internal Ball ball; internal float ballLeft, ballTime; internal Grade grade; V ballFrom, ballTo, ballAt; float ballArc; bool ballSeen, ballLamp; internal int guard;
    // 可以盡情打的時候
    internal bool whackable; internal float whackLeft; bool atHeart;

    // ---------------- 小小的流程執行器 ----------------
    sealed class Script
    {
        readonly Stack<IEnumerator> stack=new(); float wait; Func<bool> until;
        internal void Run(IEnumerator e) { stack.Clear(); wait=0; until=null; if(e!=null) stack.Push(e); }
        internal bool Idle => stack.Count==0;
        internal void Tick(float dt)
        {
            wait-=dt; int guard=0;
            while(stack.Count>0 && wait<=0 && guard++<40)
            {
                if(until!=null) { if(!until()) return; until=null; }
                var top=stack.Peek(); if(!top.MoveNext()) { if(stack.Count>0 && stack.Peek()==top) stack.Pop(); continue; }
                if(stack.Count==0 || stack.Peek()!=top) return;
                switch(top.Current) { case null: return; case float f: wait=f; break; case Func<bool> u: until=u; break; case IEnumerator e: stack.Push(e); break; }
            }
        }
    }
    readonly Script main=new(), side=new();
    static Func<bool> When(Func<bool> c) => c;

    public void Begin(Action<bool> finish)
    {
        done=finish; oldLock=Cursor.lockState; oldVisible=Cursor.visible; Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false;
        transform.position=V.zero; seen=PlayerPrefs.GetInt(SeenKey,0);
        stage=gameObject.AddComponent<GateStage>(); stage.Build(); view=stage.view;
        T Child<T>(string n) where T:Component { var t=new GameObject(n).AddComponent<T>(); t.transform.SetParent(transform,false); return t; }
        sound=Child<GateSounds>("Sounds"); sound.Build(); beast=Child<ExamBeast>("Exam beast"); beast.Build(stage); beast.Settle(); arms=Child<Arsenal>("Arsenal"); arms.Build(stage,beast,sound); crew=Child<AllyCrew>("Crew"); crew.Build(stage,sound,arms,CampusZoneRegistry.Instance); crew.Arrived=Greet;
        bear=Child<BearRig>("Bear"); bear.Build(stage); bear.size=.92f; bear.grip=1; pen=stage.Copy("RedPen",bear.Arm(1)); pen.localPosition=new V(.14f,-.46f,.08f); pen.localScale=V.one*1.12f;
        var tip=new GameObject("Tip").transform; tip.SetParent(pen,false); tip.localPosition=V.up*1.1f; penTrail=arms.Trail(tip,new Color(1.5f,.25f,.22f,.9f),.85f,.13f); penTrail.emitting=false;
        big=stage.Copy("BigPlane",transform); big.gameObject.SetActive(false); BuildShots();
        hud=new GameObject("Hud",typeof(RectTransform)).AddComponent<GateHud>(); hud.transform.SetParent(transform,false); hud.Build(Controls);
        // 整個舞台轉向，讓校園的太陽從小熊的左後方照到巨獸臉上
        var sun=GameObject.Find("Directional Light"); float bearing=sun?Mathf.Atan2(sun.transform.forward.x,sun.transform.forward.z)*Mathf.Rad2Deg:-38; transform.SetPositionAndRotation(Spot,Q.Euler(0,bearing-32,0));
        music=FindFirstObjectByType<PalaceMusic>(); var w=WeatherRuleHub.Instance?.Latest; wet=w!=null && (w.humidity>=90 || w.weather?.Contains("雨")==true);
        Duel.wide=Free.Times("window")*Wider; duel=new Duel(Environment.TickCount); if(keptAct>0 && !Free.On) { StartAct(keptAct-1,false); (hp,round,lives)=(keptHp,keptRound,Mathf.Clamp(keptLives,1,full)); hud.Lives(lives); keptAct=0; } else StartAct(Free.Num("from",0),!Drill.On); main.Tick(0); Eye();   // 第一格就要有鏡頭位置
    }
    static string Controls => Thumbs.Say("WASD 移動　空白鍵 跳　滑鼠 瞄準　左鍵 揮筆　R 重試這一階段　Esc 暫停"," ");      // 介面用這段文字認出操作列，不能是空的

    // ---------------------------------------------------------------- 觸控：左手跑，右手只有跳與揮筆；準星自己對準巨獸，牠用手擋臉時才選揮左或揮右；下令齊射時用手指劃過封條
    /// 放寬：揮筆的時機寬一點、躲招的時候慢一成多、打燈與鎖封條容易一點。
    static float Wider => Thumbs.Pick(1,1.4f); static float Calmer => Thumbs.Pick(1,.86f); static float Shine => Thumbs.Pick(1,1.35f); static float LockOn => Thumbs.Pick(66,92);
    static FinalExamGame me; int pick; bool Ducking => mode==Mode.Fight && !whackable && ball==Ball.None;
    bool Guarded => mode==Mode.Fight && guard!=0 && ball is Ball.Coming or Ball.Going && manned==null;
    string Swing => !(control || mode is Mode.Lamp or Mode.Ride) || over?null:manned!=null?ball==Ball.Coming?"揮筆":null:riding?rideT>Dive && !struck?"揮筆":null:mode!=Mode.Fight || command || Guarded?null:lampCall>=0?NearLamp?"上燈":null:ball!=Ball.None || whackable?"揮筆":null;
    static readonly ThumbPlan fighting=new() { pad=ThumbPlan.Pad.Stick, buttons=new ThumbPlan.Button[]{ new(() => me?me.Swing:null,Key.J,122,126,168), new(() => me && me.Guarded?"揮左":null,Key.K,304,122,146), new(() => me && me.Guarded?"揮右":null,Key.L,118,122,146), new ThumbPlan.Button(() => me && me.mode==Mode.Fight && me.control && me.manned==null && me.ball==Ball.None && !me.whackable?"跳":null,Key.Space,122,306,132).Quiet, new("重來",Key.R,62,590,84) } },
        burning=new() { look=true, buttons=fighting.buttons }, flying=new() { pad=ThumbPlan.Pad.Stick, buttons=fighting.buttons }, again=new() { tap=Key.R }, skipping=new() { tap=Key.Space };
    ThumbPlan IThumbs.Thumbs { get { me=this; if(over) return null; if(mode==Mode.Show) return skippable?skipping:null; if(mode==Mode.End) return ended && Seen(4)?skipping:null; if(mode==Mode.Dead) return deadAge>.9f?again:null; fighting.pointer=command; return riding?flying:manned!=null?burning:fighting; } }
    float deadAge;
    /// 把手指的意思換成原本滑鼠的：揮筆、挑一邊揮、劃過封條。
    void Fingers()
    {
        if(kb==null) return; deadAge=mode==Mode.Dead?deadAge+Time.deltaTime:0; bool l=kb.kKey.wasPressedThisFrame, r=kb.lKey.wasPressedThisFrame; if(l || r) pick=l?-1:1; if(!Guarded && !(l || r)) pick=0;
        if(kb.jKey.wasPressedThisFrame || l || r) { click=true; clickKept=0; } moveIn=Thumbs.Walk; if(manned!=null) moveIn=Vector2.zero; if(kb.jKey.wasPressedThisFrame && lampCall>=0 && NearLamp) { climb=true; click=false; }
        bool on=command && control && ms!=null && ms.leftButton.isPressed; if(on) { var h=hud.Half; var at=ms.position.ReadValue(); aim=new((at.x/Screen.width-.5f)*2*h.x,(at.y/Screen.height-.5f)*2*h.y); } paint=on; if(command) drag=Vector2.zero;
    }
    bool climb;
    /// 準星自己走：先看金球與臉，再看能打的地方。
    void Guide()
    {
        if(command) return; V to=ball!=Ball.None?beast.FacePoint+(guard!=0 && pick!=0?new V(pick*1.7f,.1f,0):V.zero):whackable?WhackPoint:beast.FacePoint; var p=OnScreen(to); if(p.z<0) return; var h=hud.Half-new Vector2(30,30); aim=Vector2.Lerp(aim,new(Mathf.Clamp(p.x,-h.x,h.x),Mathf.Clamp(p.y,-h.y,h.y)),pick!=0?1:1-Mathf.Exp(-9*real));
    }
    bool Seen(int bit) => (seen&(1<<bit))!=0;
    void Remember(int bit) { if(Free.On || Seen(bit)) return; seen|=1<<bit; PlayerPrefs.SetInt(SeenKey,seen); PlayerPrefs.Save(); }

    // ---------------- 階段的起點 ----------------
    /// 0 反彈、1 打燈、2 齊射、3 最後一擊。演出播完或跳過都會走到 Ready，所以狀態只有一種。
    internal void StartAct(int n,bool show)
    {
        act=n; music?.Act(Mathf.Min(n,2)); main.Run(null); side.Run(null); hud.Skip(false); hud.Quiet(); hud.hud.Say(""); hud.hud.Shout("",Color.clear,0); freeze=slow=0; skippable=false; control=false; hintAge=9;
        if(!show) { Ready(); return; }
        mode=Mode.Show; skippable=Seen(n); hud.Show(false); hud.Skip(skippable); main.Run(Opening(n));
    }
    IEnumerator Opening(int n) { yield return n switch { 0=>Intro(), 1=>IntoDark(), 2=>IntoDawn(), _=>IntoFlight() }; Remember(n); Ready(); }

    void Ready()
    {
        hud.Skip(false); skippable=false; duel.Clear(); arms.Clear(); ClearShots(); Leave(); ball=Ball.None; guard=0; whackable=false; lives=full; hp=act==3?.12f:1; round=0; immune=0; lockout=0; swing=1; shoveAge=9; slow=freeze=0; paint=false; combo=0; seek=false; command=false; riding=false; big.gameObject.SetActive(false); music?.Duck(1); music?.Narrow(0);
        bear.cheering=false; bear.gameObject.SetActive(true); beast.gameObject.SetActive(true); beast.Calm(); beast.look=V.zero; beast.place=ExamBeast.Home; beast.Damage(act==0?0:act==1?1:2); beast.rage=act>=2?.8f:0; beast.mood=act==0?Mood.Smug:Mood.Angry; beast.idle=0; beast.talking=false;
        stage.Weather(act==0?0:act==1?1:2,.01f); stage.mistGoal=act==1?1:0; stage.lettersOn=0; stage.clock=act==0?17:act==1?23.983f:29.6f; foreach(var l in stage.lamps) { l.levelGoal=0; l.broken=false; l.soften=act==2?.5f:1; }
        if(act>=2) { crew.Dismiss(); crew.Assemble(); } else crew.Away();
        if(act==0 || act==2) duel.hero.Place(0,-3.5f); else if(act==1) duel.hero.Place(0,-1);
        if(act!=1) beast.Snap(); Snap(); aim=new Vector2(0,40); mode=Mode.Fight; control=true; hud.Show(true); hud.Keys(Controls); hud.Lives(lives); beast.veil=act==1?.72f:0;
        switch(act) { case 0: hud.Phase("第一階段\n打回去","LibPenIcon"); if(Drill.On) hud.Bare(); main.Run(Drill.On?Rehearse():First()); break; case 1: hud.Phase("第二階段\n找出牠","LibLampIcon"); main.Run(Second()); break; case 2: hud.Phase("第三階段\n全校齊射","LibPlaneIcon"); main.Run(Third()); break; default: hud.Phase("最後一擊\n親手交卷","LibPlaneIcon"); main.Run(Flight()); break; }
    }

    // ---------------- 每一格 ----------------
    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => over;
    bool ILevel.Cleared => mode==Mode.End;
    [Kept] static int keptAct, keptRound, keptLives; [Kept] static float keptHp;      // 存檔時打到第幾階段（從 1 數）、第幾輪、剩幾顆心、巨獸剩多少血
    string ILevel.LeaveNote => "離開的話，下次要從第一階段打起";
    string ILevel.Here => new[]{"第一階段　打回去","第二階段　找出牠","第三階段　全校齊射","最後一擊"}[Mathf.Clamp(act,0,3)];
    void ILevel.Keep() { if(mode is Mode.Dead or Mode.End) return; (keptAct,keptRound,keptLives,keptHp)=mode==Mode.Show?(act+1,0,full,act==3?.12f:1):(act+1,round,lives,hp); }
    void ILevel.Leave() => Finish(mode==Mode.End);
    float ILevel.Runway => .9f;
    int redone; (int,int) IKeepsake.Gathered => (crew.zones,16); bool IKeepsake.Feat => redone==0;
    void ILevel.Paused() { press=click=false; moveIn=drag=Vector2.zero; }
    void ILevel.Resumed() { if(Mouse.current?.rightButton.isPressed!=true) paint=false; pick=0; climb=false; }     // 鎖定到一半放開，不算下令發射

    void Update()
    {
        if(over) return; kb=Keyboard.current; ms=Mouse.current;
        if(kb?.rKey.wasPressedThisFrame==true && mode!=Mode.End && !Drill.On) { if(mode!=Mode.Show) redone++; StartAct(act,false); }
        if(skippable && mode==Mode.Show && kb?.spaceKey.wasPressedThisFrame==true) Ready();
        if(mode==Mode.End && ended && Seen(4) && kb?.spaceKey.wasPressedThisFrame==true) { Finish(true); return; }
        real=Mathf.Min(Time.deltaTime,.05f); clock+=real; freeze-=real; slow-=real; dt=freeze>0?0:slow>0?real*slowTo:real;
        float Axis(params UnityEngine.InputSystem.Controls.KeyControl[] k) => (k[0].isPressed||k[1].isPressed?1:0)-(k[2].isPressed||k[3].isPressed?1:0);
        moveIn=kb==null?Vector2.zero:new(Axis(kb.dKey,kb.rightArrowKey,kb.aKey,kb.leftArrowKey),Axis(kb.wKey,kb.upArrowKey,kb.sKey,kb.downArrowKey)); press=kb?.spaceKey.wasPressedThisFrame==true || press && jumpKept<.12f; jumpKept=kb?.spaceKey.wasPressedThisFrame==true?0:jumpKept+real; hold=kb?.spaceKey.isPressed==true;
        drag=ms?.delta.ReadValue() ?? Vector2.zero; if(drag.sqrMagnitude>250000) drag=Vector2.zero; bool tap=ms?.leftButton.wasPressedThisFrame==true; click=tap || click && clickKept<.12f; clickKept=tap?0:clickKept+real; bool wasPaint=paint; paint=control && command && ms?.rightButton.isPressed==true; if(Thumbs.On) Fingers();
        if(wasPaint && !paint && command) Fire(); if(Thumbs.On && Ducking && !command) dt*=Calmer; if((Drill.On || Ease.Applies) && Ducking && !command) dt*=.78f;      // 練習與輕鬆玩：躲招的時候再慢一點
        main.Tick(dt); if(over) return; side.Tick(dt);
        Aiming(); Swinging(); GoldFlight(); Hero(); if(seek) Seeking(); if(command) Commanding(); if(riding) Riding(); Shots();
        beast.Tick(dt,HeroAt); if(beast.talking && dt>0) sound.Babble(dt); arms.Tick(dt,duel); crew.Tick(dt); stage.Tick(dt); Bear(); Eye(); Panel();
        sound.Bed(Mathf.Max(stage.lamps[0].Power,stage.lamps[1].Power),lampTurn,act==1?1:act==0?.6f:.3f,real);
    }

    internal V HeroAt => new(duel.hero.x,duel.hero.y,duel.hero.z);
    internal V Chest => manned!=null?manned.transform.localPosition+V.up*3.7f+Q.Euler(0,manned.yaw,0)*V.forward*1.6f:riding?bear.transform.localPosition+V.up*1.1f:HeroAt+V.up*1.05f;

    void Aiming()
    {
        if(mode is Mode.Show or Mode.End or Mode.Dead) return;
        if(manned!=null) { aim=Vector2.Lerp(aim,Vector2.zero,1-Mathf.Exp(-10*real)); return; }
        if(Thumbs.On) { Guide(); return; }
        var h=hud.Half-new Vector2(30,30); aim+=drag*.92f; aim=new(Mathf.Clamp(aim.x,-h.x,h.x),Mathf.Clamp(aim.y,-h.y,h.y));
    }
    /// 關卡座標在畫布上的位置。z 小於零表示在鏡頭後面。
    internal V OnScreen(V level) { var p=view.WorldToViewportPoint(stage.World(level)); var h=hud.Half; return new V((p.x-.5f)*2*h.x,(p.y-.5f)*2*h.y,p.z); }
    float AimOff(V level) { var p=OnScreen(level); return p.z<0?9999:Vector2.Distance(p,aim); }
    /// 準星指著的地方，取在巨獸前面的一道平面上。
    V AimPoint(float z)
    {
        var h=hud.Half; float t=Mathf.Tan(view.fieldOfView*.5f*Mathf.Deg2Rad); V d=view.transform.localRotation*new V(aim.x/h.y*t,aim.y/h.y*t,1), o=view.transform.localPosition; return o+d*((z-o.z)/Mathf.Max(.05f,d.z));
    }

    // ---------------- 揮筆 ----------------
    void Swinging()
    {
        lockout-=dt; if(swing<1) swing=Mathf.Min(1,swing+dt/.36f); comboAge+=dt; bear.swing=swing; penTrail.emitting=swing>.18f && swing<.62f;
        pen.localRotation=Q.Slerp(Q.Euler(-24,0,-10),Q.Euler(180,0,0),swing<1?Mathf.Clamp01(Mathf.Min(swing*8,(1-swing)*4)):0);
        if(!click || dt<=0) return; click=false; if(!(control || mode is Mode.Lamp or Mode.Ride) || lockout>0) return;
        // 先看有沒有球，再看能不能打本體，都沒有就是揮空
        if(ball==Ball.Coming) { var g=Duel.Judge(ballLeft); if(g!=Grade.Miss) { Bat(g); return; } }
        if(riding) { var g=Duel.Judge(StrikeLeft); if(rideT>Dive && g!=Grade.Miss) { FinalBlow(g); return; } swing=0; lockout=.42f; sound.Play("whiff",.6f); return; }
        if(whackable && TryWhack()) return;
        swing=0; lockout=ball==Ball.Coming && ballLeft<1.0f?.50f:.30f; if(ball==Ball.Coming) { whiffs++; hud.hud.Shout("太早！",GateHud.Dim,.5f); } sound.Play("whiff",.6f,R.Range(.95f,1.1f));
    }

    void Bat(Grade g)
    {
        grade=g; swing=.30f; lockout=.18f; ball=Ball.Going; ballFrom=ballAt; ballTo=AimPoint(15); ballArc=1.2f; ballTime=g==Grade.Perfect?.30f:g==Grade.Good?.38f:.62f; ballLeft=ballTime; ballSeen=false; arms.cue.gameObject.SetActive(false);
        stage.Burst(stage.sparks,ballAt,g==Grade.Perfect?46:22,.2f); stage.Burst(stage.stars,ballAt,g==Grade.Perfect?14:6,.3f);
        if(g==Grade.Perfect) { perfects++; Impact(.12f,.55f,"batgreat"); hud.hud.Shout("100 分！",GateHud.Mint,.8f); hud.hud.Flash(new Color(.9f,1,.9f,.09f)); } else if(g==Grade.Good) { goods++; Impact(.075f,.34f,"bat"); hud.hud.Shout("80 分！",GateHud.Gold,.7f); } else { passes++; Impact(.03f,.14f,"batweak"); hud.hud.Shout("60 分…",GateHud.Dim,.7f); }
    }
    void Impact(float stop,float jolt,string name) { freeze=stop; shake=Mathf.Max(shake,jolt); punch=Mathf.Max(punch,jolt); sound.Play(name,1); }

    // ---------------- 金球 ----------------
    void Send(V from,float time,float arc,bool lamp=false) { ball=Ball.Coming; ballFrom=ballAt=from; ballTime=ballLeft=time; ballArc=arc; ballSeen=false; ballLamp=lamp; arms.GoldAway(); }
    void GoldFlight()
    {
        if(ball==Ball.None) { arms.GoldAway(); return; }
        if(ball==Ball.Held) { arms.GoldAt(beast.HandPoint(1)+V.up*.4f+V.back*1.5f,dt,false); return; }
        ballLeft-=dt; float t=Mathf.Clamp01(1-ballLeft/ballTime);
        if(ball==Ball.Coming)
        {
            V to=Chest+V.back*0; ballAt=V.LerpUnclamped(ballFrom,to+V.forward*.55f,1-ballLeft/ballTime)+V.up*(ballArc*4*t*(1-t)); arms.GoldAt(ballAt,dt,ballLeft<.4f);
            if(!ballSeen && ballLeft<.62f) { ballSeen=true; sound.Play("coming"); }
            arms.Cue(Chest,view,ballLeft,Duel.Judge(ballLeft));
            if(ballLeft<-Duel.Late*Duel.wide) { ball=Ball.None; grade=Grade.Miss; arms.GoldAway(); stage.Burst(stage.sparks,Chest,30,.4f); Hurt("來不及打回去！"); }
            return;
        }
        ballAt=V.Lerp(ballFrom,ballTo,t)+V.up*(ballArc*t*(1-t)); arms.GoldAt(ballAt,dt,true); if(t>=1) ball=Ball.None;
    }

    // ---------------- 小熊 ----------------
    void Hero()
    {
        immune-=dt; shoveAge+=dt; if(dt<=0 || manned!=null || riding || mode is Mode.Show or Mode.End) return; bool can=control && mode==Mode.Fight;
        float yaw=eyeYaw*Mathf.Deg2Rad; V f=new(Mathf.Sin(yaw),0,Mathf.Cos(yaw)), r=new(f.z,0,-f.x), go=can?r*moveIn.x+f*moveIn.y:V.zero; int n=Mathf.Max(1,Mathf.CeilToInt(dt*120)); float s=dt/n; Hazard hit=null; bool jumped=false, landed=false;
        for(int i=0;i<n;i++)
        {
            bool shoved=shoveAge<.45f; if(shoved) { duel.hero.vx=shove.x; duel.hero.vz=shove.z; } var h=duel.Step(s,shoved?shove.x/Runner.Speed:go.x,shoved?shove.z/Runner.Speed:go.z,can && press && i==0,hold,paint?.82f:1); hit??=h; jumped|=duel.hero.jumped; landed|=duel.hero.landed; Blocked();
        }
        if(dt>0) press=false; if(jumped) { sound.Play("jump",.7f); bear.Bounce(.5f); } if(landed) { sound.Play("land",.7f); bear.Bounce(-.7f); stage.Burst(stage.dust,HeroAt+V.up*.1f,3,.3f); }
        if(hit!=null && can) Hurt(hit.look switch { Look.Ball=>"注意地上的紅圈", Look.Stamp=>"印章鎖定後再離開紅圈", Look.Wave=>Thumbs.Say("紙浪來時按空白鍵跳過","紙浪來時按「跳」"), Look.Bell=>"跟著鈴聲跳過去", Look.Pencil=>"跳過鉛筆，或站到旁邊", Look.Line=>"死線很低，跳過去", _=>"站到紅圈之間的空位" });
        float speed=new Vector2(duel.hero.vx,duel.hero.vz).magnitude; steps+=speed*dt; if(duel.hero.grounded && steps>1.9f) { steps=0; sound.Play("foot"); }
    }
    /// 巨獸趴下來時，不能走進牠的臉裡。
    void Blocked()
    {
        if(!beast.flat && !beast.kneel) return; float cx=beast.place.x, cz=beast.flat?11.6f:13.9f, r=beast.flat?4.4f:5.8f, dx=duel.hero.x-cx, dz=duel.hero.z-cz, d=Mathf.Sqrt(dx*dx+dz*dz); if(d<r && d>.01f) { duel.hero.x=cx+dx/d*r; duel.hero.z=cz+dz/d*r; }
    }

    internal void Hurt(string why)
    {
        if(immune>0 || mode is Mode.Dead or Mode.Show or Mode.End) return; hurts++; if(!Free.Safe) lives--; immune=1.4f; bear.Hurt(); hud.Lives(lives); hud.hud.Flash(new Color(.85f,.08f,.16f,.38f)); Impact(.06f,.7f,"hurt"); hud.hud.Shout("好痛！",GateHud.Rose,.7f); if(!string.IsNullOrEmpty(why)) { hint=why; hintAge=0; } stage.Burst(stage.scraps,Chest,10,.4f);
        if(R.value<.6f && !beast.flat && !beast.kneel) { beast.mood=Mood.Laugh; sound.Play("laugh",.8f); }
        if(lives<=0) Die();
    }
    string hint=""; float hintAge=9;
    void Die()
    {
        mode=Mode.Dead; Ease.Failed(); control=false; main.Run(null); side.Run(null); duel.Clear(); command=seek=whackable=false; ball=Ball.None; paint=false; slow=.8f; slowTo=.3f; beast.move=null; beast.mood=Mood.Laugh; beast.idle=1; sound.Play("laugh",1); music?.Duck(.35f); hud.Title("這科當掉了",Thumbs.Say("按 R 馬上重考這一階段","點一下，馬上重考這一階段"),999); foreach(var l in stage.lamps) l.levelGoal=0;
        Speak(act switch { 0=>"「沒關係，明年還有。」", 1=>"「晚安。成績明天公布。」", 2=>"「全校一起重修吧！」", _=>"「差一點？差一點也是零分！」" },4);
    }
    internal void Speak(string text,float seconds) { hud.Speak(text,seconds); beast.talking=true; talkLeft=seconds*.62f; }
    float talkLeft;

    // ---------------- 打本體 ----------------
    V WhackPoint => atHeart?beast.HeartPoint:beast.FacePoint+V.down*1.2f+V.back*.3f;
    bool TryWhack()
    {
        V p=WhackPoint; float d=Vector2.Distance(new(duel.hero.x,duel.hero.z),new(p.x,p.z)); if(d>7.5f) return false;
        V dir=(new V(p.x,0,p.z)-new V(duel.hero.x,0,duel.hero.z)).normalized; bearYaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
        if(d>3.4f) { duel.hero.vx=dir.x*15; duel.hero.vz=dir.z*15; duel.hero.x+=dir.x*1.3f; duel.hero.z+=dir.z*1.3f; swing=0; lockout=.16f; sound.Play("whiff",.6f,1.2f); return true; }
        combo=comboAge<.9f?combo+1:1; comboAge=0; bool heavy=(int)combo%3==0; whacks++; swing=.26f; lockout=heavy?.30f:.17f; float dmg=heavy?.026f:.013f; dmg=Mathf.Min(dmg,whackLeft); whackLeft-=dmg; Damage(dmg);
        V at=V.Lerp(p,HeroAt+V.up*1.5f,.35f); beast.Struck(heavy?1.0f:.45f); stage.Burst(stage.sparks,at,heavy?30:12,.3f); stage.Burst(stage.scraps,at,heavy?14:5,.4f); if(heavy) stage.Burst(stage.stars,at,9,.4f); Impact(heavy?.075f:.032f,heavy?.42f:.16f,heavy?"whackbig":"whack"); if(!heavy) punch=Mathf.Max(punch,.12f);
        if(!atHeart && (heavy || combo==1)) beast.Ink(new[]{0,1,6,9,12,7,14}[whacks%7],R.Range(-2.1f,2.1f),R.Range(8.1f,11.0f),R.Range(1.0f,1.5f)); if(heavy) { sound.Play("yelp",.8f,R.Range(.9f,1.1f)); if((int)combo%6==0) hud.hud.Shout($"{(int)combo} 連擊！",GateHud.Gold,.6f); }
        return true;
    }
    void Damage(float amount) { if(Drill.On) return; hp=Mathf.Max(act==2?.10f:0,hp-amount*power); }

    // ---------------- 鏡頭 ----------------
    V eyeAt, eyeLook; internal float eyeYaw; float eyeFov=52; internal V showAt, showLook; internal float showFov=50, showSpeed=3;
    void Snap() { eyeYaw=0; Goal(out var p,out var l,out float f); eyeAt=p; eyeLook=l; eyeFov=f; Place(0); }
    /// 演出用的鏡頭。speed 小於等於零代表直接切過去。
    void Shot(V at,V look,float fov,float speed) { showAt=at; showLook=look; showFov=fov; showSpeed=speed; if(speed<=0) { eyeAt=at; eyeLook=look; eyeFov=fov; showSpeed=3; } }
    void Goal(out V p,out V look,out float fov)
    {
        if(mode is Mode.Show or Mode.End) { p=showAt; look=showLook; fov=showFov; return; }
        if(riding) { RideEye(out p,out look,out fov); return; }
        if(manned!=null)
        {
            var q=Q.Euler(0,manned.yaw*.86f,0); p=manned.transform.localPosition+q*new V(manned.side*-1.5f,4.9f,-6.6f); look=p+Q.Euler(-manned.pitch*.55f+3,manned.yaw*.86f,0)*V.forward*20; fov=56; return;
        }
        float want=Mathf.Atan2(beast.place.x*.4f-duel.hero.x,ExamBeast.Home.z+3-duel.hero.z)*Mathf.Rad2Deg*.62f; eyeYaw=Mathf.LerpAngle(eyeYaw,want,1-Mathf.Exp(-3.2f*real)); var r=Q.Euler(0,eyeYaw,0); bool near=beast.flat||beast.kneel; var h=HeroAt; h.y*=.35f;
        p=h+r*new V(0,near?4.4f:4.6f,near?-8.6f:-9.2f); look=h+r*new V(aim.x*.0022f,(near?2.0f:3.4f)+aim.y*.0016f,near?6:10); fov=near?52:56;
    }
    void Eye()
    {
        Goal(out var p,out var look,out float fov); float s=mode is Mode.Show or Mode.End?showSpeed:riding?7:manned!=null?9:7.5f, k=1-Mathf.Exp(-s*real); eyeAt=V.Lerp(eyeAt,p,k); eyeLook=V.Lerp(eyeLook,look,k); eyeFov=Mathf.Lerp(eyeFov,fov,k); Place(real);
    }
    void Place(float t)
    {
        shake=Mathf.MoveTowards(shake,0,t*1.6f); punch=Mathf.MoveTowards(punch,0,t*3.4f); float q=Mathf.Min(1.1f,shake+arms.quake*.7f); V j=new V(Mathf.PerlinNoise(clock*29,1)-.5f,Mathf.PerlinNoise(2,clock*29)-.5f,0)*q*q*1.5f;
        var r=Q.LookRotation(eyeLook-eyeAt); view.transform.localPosition=eyeAt+r*(j*.6f+V.forward*punch*.7f); view.transform.localRotation=r*Q.Euler(j.y*2.2f,j.x*2.2f,j.x*3); view.fieldOfView=eyeFov-punch*5;
    }

    void Bear()
    {
        if(riding) return; if(manned!=null) { bear.transform.localPosition=manned.Seat; bear.transform.localRotation=Q.Euler(0,manned.yaw,0); bear.point=1; bear.Pose(0,true,0,Mathf.Max(dt,.0001f)); return; }
        bear.point=0; var h=duel.hero; if(mode!=Mode.Show && mode!=Mode.End) { bear.transform.localPosition=HeroAt; var v=new Vector2(h.vx,h.vz); if(swing<1 && !whackable) { V d=beast.FacePoint-HeroAt; bearYaw=Mathf.LerpAngle(bearYaw,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,1-Mathf.Exp(-30*real)); } else if(v.sqrMagnitude<.6f && swing>=1) { V d=beast.FacePoint-HeroAt; bearYaw=Mathf.LerpAngle(bearYaw,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,1-Mathf.Exp(-6*dt)); } else if(swing>=1) bearYaw=Mathf.LerpAngle(bearYaw,Mathf.Atan2(v.x,v.y)*Mathf.Rad2Deg,1-Mathf.Exp(-15*dt)); bear.transform.localRotation=Q.Euler(0,bearYaw,0); if(dt>0) bear.Pose(Mathf.Clamp01(v.magnitude/Runner.Speed),h.grounded,h.vy,dt); bool blink=immune>0 && Mathf.Repeat(clock,.16f)<.06f && mode!=Mode.Dead; bear.transform.localScale=blink?V.zero:bear.transform.localScale; return; }
        if(dt>0) bear.Pose(showRun,true,0,dt);
    }
    internal float showRun;

    // ---------------- 介面 ----------------
    void Panel()
    {
        talkLeft-=dt; if(talkLeft<=0) beast.talking=false; hintAge+=dt; float whole=act==3?hp*.33f:(2-act+hp)/3f; hud.Health(whole); hud.Tick(real,whole);
        bool fight=mode is Mode.Fight or Mode.Lamp; string tip=hintAge<2.4f?hint:fight?Tip():mode==Mode.Ride?RideTip():""; hud.hud.Say(tip);
        bool target=ball is Ball.Coming or Ball.Held && !ballLamp && manned==null; V open=OpenFace; float off=target?AimOff(open):999; bool good=off<FaceNear; arms.Aim(target && mode==Mode.Fight?open:null,view);
        hud.AimOn(mode==Mode.Fight && control); hud.Aim(aim,paint?GateHud.Mint:target?good?GateHud.Mint:GateHud.Cream:whackable?GateHud.Gold:GateHud.Cream,paint?118:good?72:54);
        hud.Fold(crewFold,command); if(!command) for(int i=0;i<7;i++) hud.Lock(i,false);
        if(manned!=null && seek) hud.Gauge(true,new Vector2(0,-120),exposure,"把光留在牠身上",lit); else hud.Gauge(false);
        if(lampCall>=0 && manned==null && mode==Mode.Fight) { var p=OnScreen(stage.lamps[lampCall].transform.localPosition+V.up*4.6f); var h=hud.Half-new Vector2(110,150); if(p.z<0) p=new V(-Mathf.Sign(p.x)*h.x,-60,0); hud.Arrow(true,new(Mathf.Clamp(p.x,-h.x,h.x),Mathf.Clamp(p.y,-h.y,h.y)),NearLamp?Thumbs.Say("E　上燈","上燈"):"探照燈"); } else hud.Arrow(false);
    }

    void Finish(bool won)
    {
        if(over) return; over=true; Restore(); gameObject.SetActive(false); done?.Invoke(won);
    }
    void Restore() { Cursor.lockState=oldLock; Cursor.visible=oldVisible; music?.Duck(1); music?.Narrow(0); Shader.SetGlobalVector("_GateLampOn",V.zero); }
    void OnDestroy() { if(!over && stage) Restore(); }
}
}
