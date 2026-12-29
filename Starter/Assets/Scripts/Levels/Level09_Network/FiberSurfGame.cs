using System;
using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.InputSystem;
using C=MingChuan.Level09_Network.FiberCourse;

namespace MingChuan.Level09_Network
{
/// 09 CC 資訊網路大樓《光纖衝浪：三道突圍》。小熊踩著衝浪板沿三條光纖自動往前衝：
/// A/D 切道、空白鍵跳過封包與斷軌、左鍵或 Shift 切換青／橘相位穿過同色閘門，最後在環道上和防火牆核心對決。
/// 規則在 FiberSim，這裡只管按鍵、鏡頭、演出與聲音。
public sealed partial class FiberSurfGame : MonoBehaviour, ILevel, IKeepsake, IThumbs
{
    /// 觸控放寬：整條賽道慢一成多，撞到之後的無敵也久一點。
    static float Calmer => Thumbs.Pick(1,.88f); static float Guard => Thumbs.Pick(1,1.5f);
    Action<bool> done;
    internal FiberSim sim;
    internal FiberWorld world;
    FiberRider rider;
    FiberHud ui;
    SoundBoard sound;
    PalaceMusic music;
    Camera eye;
    Pad keys;
    [Kept] static int gate, gateHits, gateBits; [Kept] static float gateClock;      // 存檔時過了第幾個檢查點，和到那裡為止的成績
    float left, wasS, wasX, wasY, slow=1, slowFor, shake, fovKick, stageTime, tipLock, busy, turning, wonTime;
    int wasTrack;
    bool ended, hot, wet, opening;
    string tip="", foeHint="";
    float camX, camY=2.45f, lookX, lookY=1.15f, camBack=5.4f, camRoll, fov=62, orbit;
    Coroutine script;
    /// 測試用：代替鍵盤，每一步問一次。
    internal Func<Pad> Driver;

    public void Begin(Action<bool> finish)
    {
        done=finish;
        transform.position=new(-4200,300,-900);
        FiberCourse.Calm=!DisplaySettingsMenu.RideFlips;
        sim=new FiberSim{full=Free.Num("shields",FiberSim.MaxShield),guard=Free.Times("guard")*Guard,calm=Free.Safe};
        if(Drill.On) Rehearse();
        world=gameObject.AddComponent<FiberWorld>();
        world.Build(sim);
        eye=world.view;
        rider=new GameObject("Rider").AddComponent<FiberRider>();
        rider.Build(world);
        sound=SoundBoard.Open(transform,"Fiber");
        music=FindFirstObjectByType<PalaceMusic>();
        world.Slammed=m=>{ sound.Play("slam",1,Pan(m.lane)); shake=Mathf.Max(shake,.28f); };
        world.Moved=m=>sound.Play("slide",1,PanOf(m));
        world.Shocked=m=>sound.Play("shock");
        ui=new GameObject("Fiber HUD",typeof(RectTransform)).AddComponent<FiberHud>();
        ui.transform.SetParent(transform,false);
        ui.Build();
        var w=WeatherRuleHub.Instance;
        hot=w && w.Latest!=null && w.Latest.temperature>=w.hotThreshold;
        wet=(w?.Latest?.weather ?? "").Contains("雨");
        ui.Badge(hot?"高溫：光纖超頻，加速粒子 +20%":wet?"雨天：外面飄著數位雨絲":"");
        Cursor.lockState=CursorLockMode.Locked;
        Cursor.visible=false;
        if(Drill.On) { Restart(0,false); return; }
        if(gate>0 && !Free.On) { int at=gate; (sim.hits,sim.bits,sim.clock)=(gateHits,gateBits,gateClock); gate=0; Restart(at,false); return; }
        Restart(new[]{0,1,3,5,7,9,FiberCourse.BossPoint}[Free.Num("from",0)],true);
    }

    // ---------------------------------------------------------------- 開始與重來
    internal void Restart(int at,bool intro)
    {
        sim.Restart(at,intro?4.7f:.9f,!intro);
        sim.news.Clear();
        Fresh(intro);
    }

    /// 規則已經回到檢查點，把畫面跟上。
    void Fresh(bool intro)
    {
        if(script!=null) StopCoroutine(script);
        opening=intro; stageTime=0; left=0; slow=1; slowFor=0; keys=default;
        Settle();
        world.clean=0;
        world.door=sim.s>=C.DoorZ-40?1:0;
        world.Reset();
        if(sim.foe.state==Foe.Away) world.boss.Leave(); else { world.boss.Appear(); foeHint=""; }
        rider.Phase(sim.color); rider.barrel=1;
        ui.hud.dark=false;
        camX=0; camY=2.45f; lookX=0; lookY=1.15f; camBack=5.4f; camRoll=0; orbit=0;
        Draw(0,0);
        rider.Clear();
        script=StartCoroutine(intro?Intro():Again());
    }
    void Settle() { wasS=sim.s; wasX=sim.x; wasY=sim.y; wasTrack=sim.track; }

    float Step => Mathf.Min(Time.deltaTime,.1f)*slow*Calmer;
    IEnumerator Wait(float s) { for(float t=0;t<s;t+=Step) yield return null; }

    IEnumerator Intro()
    {
        ui.hud.Shout("光纖衝浪",new Color(.55f,1,1),2.2f);
        sound.Play("title");
        yield return Wait(1.6f);
        ui.hud.Shout("三道突圍",new Color(1,.75f,.35f),1.4f);
        yield return Wait(1.2f);
        for(int i=3;i>0;i--) { ui.Pop(i.ToString(),Color.white,.7f); sound.Play("count"); yield return Wait(.6f); }
        Go("出發！");
    }

    IEnumerator Again()
    {
        if(!Drill.On) ui.Pop((sim.save>=C.BossPoint?"核心第 "+(sim.save-C.BossPoint+1)+" 回合":C.Names[sim.zone])+"　重新連線",new Color(.6f,1,1),1.1f);
        sound.Play("count");
        yield return Wait(.85f);
        Go("GO！");
    }

    void Go(string word) { ui.Pop(word,new Color(1,.9f,.45f),.8f); sound.Play("go"); Kick(1); script=null; }
    void Kick(float k) { fovKick=Mathf.Max(fovKick,k); world.kick=Mathf.Max(world.kick,k); }
    void Slow(float rate,float seconds) { slow=rate; slowFor=seconds; }

    // ---------------------------------------------------------------- 觸控：左手切道，右手跳與換相位；相位鍵的樣子由 FiberHud 畫，快到相位隧道才出現
    static FiberSurfGame me; internal bool PhaseReady => Drill.On?practice==2:sim.color!=0 || sim.s>1640 || sim.foe.state!=Foe.Away;
    static readonly ThumbPlan hands=new() { pad=ThumbPlan.Pad.Sides, buttons=new ThumbPlan.Button[]{ new("跳",Key.Space,FiberHud.JumpAt.x,FiberHud.JumpAt.y,156), ThumbPlan.Button.Bare(Key.LeftShift,FiberHud.PhaseAt.x,FiberHud.PhaseAt.y,FiberHud.PhaseSize,() => me && me.PhaseReady) } };
    ThumbPlan IThumbs.Thumbs { get { me=this; return ended || sim.state==Ride.Won?null:hands; } }

    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => ended;
    bool ILevel.Cleared => sim.state==Ride.Won;
    string ILevel.Here => sim.save>=C.BossPoint?"防火牆核心":C.Names[sim.zone];
    void ILevel.Keep() { (gate,gateHits,gateBits,gateClock)=(sim.save,sim.hits,sim.bits,sim.clock); }
    string ILevel.LeaveNote => FiberCourse.Calm?"離開的話，下次要從起點重新出發":"會暈的話，可以到設定關掉鏡頭翻轉\n離開的話，下次要從起點重新出發";
    void ILevel.Leave() { bool won=sim.state==Ride.Won; ended=true; done(won); }
    float ILevel.Runway => .9f;
    /// 紀念冊：同一顆光點重來再撿，還是只算一顆。
    readonly System.Collections.Generic.HashSet<Mark> lights=new(); (int,int) IKeepsake.Gathered => (lights.Count,170); bool IKeepsake.Feat => sim.hits<=3;

    // ---------------------------------------------------------------- 每一格
    void Update()
    {
        var k=Keyboard.current;
        if(k==null || ended) return;
        if(Drill.On) Practice();
        if(slowFor>0) { slowFor-=Time.unscaledDeltaTime; if(slowFor<=0) slow=1; }
        float dt=Step;
        stageTime+=dt;
        if(!Drill.On && k.rKey.wasPressedThisFrame && (sim.state is Ride.Go or Ride.Fly || sim.state==Ride.Wait && stageTime>1.2f)) { Restart(sim.save,false); Say("從檢查點重新開始",2); }
        if(sim.state is Ride.Go or Ride.Fly) Listen(k);
        left+=dt;
        while(left>=FiberSim.Dt)
        {
            left-=FiberSim.Dt;
            Settle();
            var pad=Driver!=null?Driver():keys; keys=default;
            sim.Tick(pad);
            if(sim.news.Count>0) { var list=sim.news.ToArray(); sim.news.Clear(); foreach(var n in list) Tell(n); }
            if(wasTrack!=sim.track || Mathf.Abs(sim.s-wasS)>3) Settle();
        }
        if(!opening || sim.s>C.DoorZ-60) world.door=sim.s>C.DoorZ-52?Mathf.MoveTowards(world.door,1,dt*.9f):world.door;
        if(!doorSaid && sim.track==0 && sim.s>C.DoorZ-52 && sim.s<C.DoorZ) { doorSaid=true; sound.Play("door"); }
        Draw(left/FiberSim.Dt,dt);
        Ride_(dt);
        Hud(dt);
    }
    bool doorSaid;

    void Listen(Keyboard k)
    {
        var m=Mouse.current;
        if(k.aKey.wasPressedThisFrame||k.leftArrowKey.wasPressedThisFrame) keys.steer=-1;
        if(k.dKey.wasPressedThisFrame||k.rightArrowKey.wasPressedThisFrame) keys.steer=1;
        if(k.spaceKey.wasPressedThisFrame||k.wKey.wasPressedThisFrame||k.upArrowKey.wasPressedThisFrame) keys.jump=true;
        if(m!=null && m.leftButton.wasPressedThisFrame || k.leftShiftKey.wasPressedThisFrame || k.rightShiftKey.wasPressedThisFrame) keys.phase=true;
    }

    static float Pan(float lane) => Mathf.Clamp(lane*.4f,-.6f,.6f);
    float PanOf(Mark m) => m==null?0:Pan(m.lane-sim.x/C.Lane);
    static readonly Dictionary<string,string> touchTips=new(){ ["A / D 切換左、中、右三條光纖"]="按左下的箭頭，切換三條光纖", ["空白鍵跳躍，跳過紫色封包牆"]="按右下的「跳」，跳過紫色封包牆", ["前方斷軌！按空白鍵跳過去"]="前方斷軌！按「跳」飛過去", ["左鍵或 Shift 切換青色與橘色相位"]="按右邊的相位鍵，切換青色與橘色" };
    static readonly string[] rounds={"第一回合：穿過同色閘門，打掉護甲","第二回合：躲開拳頭，跳過震波","最後回合：全速衝向核心"};

    void Tell(Happening e)
    {
        var m=e.mark;
        switch(e.what)
        {
            case News.Steer: sound.Play("steer",1,e.n*.3f); break;
            case News.Edge: sound.Play("edge",1,e.n*.4f); break;
            case News.Phase: rider.Phase(e.n); sound.Play(e.n==0?"phase_cyan":"phase_orange"); PaintedStage.Burst(world.data,rider.root.position+rider.root.up*.6f,16); break;
            case News.Jump: sound.Play("jump"); rider.Bounce(.5f); break;
            case News.Land: sound.Play("land"); rider.Bounce(-.4f); break;
            case News.Fall: sound.Play("fall"); break;
            case News.Hurt: blink=1.4f; shake=Mathf.Max(shake,.65f); rider.Hurt(); sound.Play("hurt"); ui.hud.Flash(new Color(1,.2f,.25f,.35f)); Say(e.text,2.6f); break;
            case News.Smash: world.Smash(m,sim.speed+6); sound.Play("smash",1,PanOf(m)); ui.Pop("撞飛！",new Color(1,.6f,.95f),.6f); shake=Mathf.Max(shake,.3f); Slow(.55f,.06f); break;
            case News.Clash: world.Smash(m,sim.speed); sound.Play(m.kind is Thing.Wall or Thing.Slam?"crash":"bump",1,PanOf(m)); break;
            case News.Pass: world.Pass(m); Kick(1); sound.Play(e.n==0?"pass_cyan":"pass_orange"); shake=Mathf.Max(shake,.12f); if(!m.live) ui.Pop("相位穿透！",FiberWorld.Phase(e.n)*.8f+Color.white*.2f,.6f); break;
            case News.Wrong: world.Smash(m,sim.speed); sound.Play("wrong"); break;
            case News.Hoop: world.Collect(m); sound.Play("hoop"); ui.Pop(e.n==1?"護盾 +1":"金環 +5",new Color(1,.85f,.4f)); break;
            case News.Bit: lights.Add(m); world.Collect(m); sound.Play("bit"+(1+Mathf.Min(e.n-1,15)/2)); break;
            case News.Tip: Say(Thumbs.On && touchTips.TryGetValue(e.text,out var said)?said:e.text,3.8f); break;
            case News.Zone:
                ui.hud.Shout(C.Names[e.n],zoneInk[e.n],1.3f); Kick(1); sound.Play("zone"); break;
            case News.Save: if(Array.IndexOf(C.Zones,C.Starts[e.n])<0) ui.Pop("檢查點",new Color(.7f,1,.85f),.7f); break;
            case News.Launch: rider.Trick(); Kick(1.3f); sound.Play("launch"); if(e.n==1) ui.hud.Shout("捷徑！",new Color(1,.8f,.4f),1.2f); break;
            case News.Touch: Settle(); rider.Bounce(-.5f); sound.Play("touch"); shake=Mathf.Max(shake,.35f); PaintedStage.Burst(world.spray,rider.root.position,30); break;
            case News.Down: StartCoroutine(Downed()); break;
            case News.Back: Fresh(false); Say("護盾用完了，從檢查點重新連線",3); break;
            // ---- 防火牆核心
            case News.FoeIn:
                if(!world.boss.Active) world.boss.Appear(); else world.boss.Roar();
                world.boss.Appear();
                ui.hud.Shout(e.n==0?"防火牆核心":e.n==1?"第二回合":"最後回合",new Color(1,.92f,.62f),1.7f);
                Say(rounds[e.n],4); foeHint=""; sound.Play("roar"); shake=Mathf.Max(shake,.5f); if(music) music.Duck(.5f); quiet=1.4f; break;
            case News.FoeThrow: world.boss.Roar(); sound.Play("throw"); break;
            case News.Plate: world.boss.Lose(e.n); sound.Play("plate"); ui.Pop("打掉護甲！",new Color(1,.85f,.5f),.6f); break;
            case News.Dizzy:
                world.boss.Lose(0); sound.Play("dizzy"); Aim(e.n,"核心頭昏了！"); break;
            case News.Flip: world.boss.Flip(); sound.Play("flip"); Aim(e.n,"換色了！"); break;
            case News.Strike: world.boss.Hit(); sound.Play("strike"); ui.hud.Shout("命中！",new Color(1,.9f,.5f),1.1f); ui.hud.Flash(new Color(1,1,1,.30f)); shake=1; Kick(1.5f); Slow(.3f,.35f); PaintedStage.Burst(world.sparks,world.boss.Middle,90); PaintedStage.Burst(world.shards,world.boss.Middle,90); break;
            case News.Bounced: world.boss.Hit(); sound.Play("bounce"); ui.hud.Shout("被彈開了！",new Color(.9f,.5f,1),1.2f); ui.hud.Flash(new Color(.7f,.2f,1,.45f)); foeHint=""; shake=1; break;
            case News.Won: script=StartCoroutine(Finale()); break;
        }
    }
    static readonly Color[] zoneInk={new(.55f,1,1),new(1,.55f,.85f),new(.5f,1,.75f),new(1,.8f,.45f),new(1,.95f,.85f),new(1,.84f,.50f)};
    float quiet, blink;

    void Aim(int color,string lead)
    {
        string word=color==0?"切成青色撞進去！":"切成橘色撞進去！";
        Say(lead+word,3); foeHint=color==0?"青色屏障":"橘色屏障";
        ui.Pop(word,FiberWorld.Phase(color)*.8f+Color.white*.2f,1.1f);
    }

    IEnumerator Downed()
    {
        sound.Play("down"); Ease.Failed();
        ui.hud.Shout("連線中斷",new Color(1,.4f,.45f),1.6f);
        Slow(.5f,.5f);
        yield return Wait(1.0f);
        ui.hud.dark=true;
    }

    IEnumerator Finale()
    {
        wonTime=0;
        world.boss.Break();
        sound.Play("break");
        if(music) music.Duck(.25f);
        ui.hud.Flash(new Color(1,.95f,.85f,.45f));
        shake=1.2f; Kick(1.6f); Slow(.3f,.8f);
        Say("",0);
        yield return Wait(1.1f);
        var a=sim.Around(0);
        world.Morning(a.p.U(),a.fwd.U());
        sound.Play("clean");
        yield return Wait(1.3f);
        PaintedStage.Burst(world.confetti,rider.root.position+rider.root.forward*7+Vector3.up*6,120);
        sound.Play("fanfare");
        ui.Result("淨化完成！",$"時間 {(int)(sim.clock/60)}:{(int)sim.clock%60:00}　　光點 {sim.bits}　　被撞 {sim.hits} 次"+(sim.express>0?"　　走過捷徑":""));
        Say("紫霧散了，光纖網路恢復暢通",5);
        for(float t=0;t<5.6f;t+=Step)
        {
            if(UnityEngine.Random.value<Step*5) PaintedStage.Burst(world.confetti,rider.root.position+rider.root.forward*UnityEngine.Random.Range(-6f,12f)+rider.root.right*UnityEngine.Random.Range(-8f,8f)+Vector3.up*7,30);
            yield return null;
        }
        ui.hud.dark=true;
        yield return Wait(1.1f);
        ended=true;
        done(true);
    }

    // ---------------------------------------------------------------- 鏡頭與小熊
    void Draw(float blend,float dt)
    {
        float back=(wasS-sim.s)*(1-blend), x=Mathf.Lerp(wasX,sim.x,blend), y=Mathf.Lerp(wasY,sim.y,blend);
        var here=sim.Around(back);
        var far=sim.Around(back+14);
        // 彎道方向：前方偏右為正
        float bend=Mathf.Clamp(System.Numerics.Vector3.Dot(far.fwd,here.right)*3.2f,-1,1);
        blink=sim.state==Ride.Go?Mathf.Max(0,blink-dt):0;
        turning=Mathf.Lerp(turning,bend,1-Mathf.Exp(-5*dt));
        var pos=here.On(x,y);
        bool won=sim.state==Ride.Won;
        if(won) wonTime+=dt;
        bool cheer=won && wonTime>3.0f;
        rider.Pose(pos,here.Turn(),sim.state is Ride.Go or Ride.Fly?sim.xVel:0,sim.vy,sim.grounded,sim.state==Ride.Fly,Mathf.Max(0,sim.speed),sim.state==Ride.Go?blink:0,turning,cheer,dt);
        world.Tick(dt,pos,here.up.U(),here.fwd.U());
        busy=0; foreach(var m in sim.Marks) { if(m.z>sim.s+75) break; if(m.kind==Thing.Slam && m.z>sim.s+12) busy=1; }
        if(sim.track==0) world.boss.Pose(sim,sim.tracks[0].path,pos,sim.s+back,busy>0,dt);
        Look(dt,back,x,y,here,won);
        var lines=world.lines.emission; lines.rateOverTime=sim.state is Ride.Go or Ride.Fly?Mathf.Max(0,sim.speed-12)*(hot?9.6f:8)+(sim.boost>0?120:0):0;
        var rain=world.rain.emission; rain.rateOverTime=wet && sim.zone is 1 or 2 && !won?120:0;
        // 要塞的火星往上飄
        if(sim.zone==5 && !won && UnityEngine.Random.value<dt*22) PaintedStage.Burst(world.embers,here.On(UnityEngine.Random.Range(-22f,22f),UnityEngine.Random.Range(-6f,2f))+here.fwd.U()*UnityEngine.Random.Range(18f,60f),3);
    }

    void Look(float dt,float back,float x,float y,Spot here,bool won)
    {
        shake=Mathf.MoveTowards(shake,0,dt*1.8f);
        fovKick=Mathf.MoveTowards(fovKick,0,dt*1.5f);
        float tm=Time.time, f=dt<=0?1:1-Mathf.Exp(-9*dt), g=dt<=0?1:1-Mathf.Exp(-12*dt);
        float fast=Mathf.Clamp01((sim.speed-12)/18);
        bool fight=sim.foe.state!=Foe.Away, fly=sim.state==Ride.Fly;
        // 越快鏡頭越低越近，加速的瞬間被甩在後面
        camX=Mathf.Lerp(camX,x*.62f,f); camY=Mathf.Lerp(camY,2.55f-.35f*fast+y*.45f+(y<0?y*.4f:0)+(fly?1.1f:0)+(fight?.35f:0),f);
        lookX=Mathf.Lerp(lookX,x*.85f,g); lookY=Mathf.Lerp(lookY,1.15f+y*.55f+(fight&&!won?1.5f:0),g);
        camBack=Mathf.Lerp(camBack,5.3f-.5f*fast+1.1f*fovKick+(fly?1.6f:0)+(fight?.6f:0),dt<=0?1:1-Mathf.Exp(-6*dt));
        Vector3 at, to, up;
        if(opening && sim.state==Ride.Wait)
        {
            // 開場鏡頭從小熊正面繞到背後。
            float a=Mathf.SmoothStep(0,1,Mathf.Clamp01((stageTime-.6f)/3.4f)), ang=Mathf.Lerp(200,360,a)*Mathf.Deg2Rad, r=Mathf.Lerp(3.8f,5.4f,a);
            var home=here.On(0,0);
            at=home+new Vector3(Mathf.Sin(ang)*Mathf.Min(r,3.1f),Mathf.Lerp(1.6f,2.55f,a),-Mathf.Cos(ang)*r);
            to=home+new Vector3(0,Mathf.Lerp(1.15f,1.2f,a),9*a*a*a);
            up=Vector3.up;
        }
        else
        {
            var s0=sim.Around(back-camBack); var s1=sim.Around(back+9);
            at=s0.On(camX,camY); to=s1.On(lookX,lookY); up=s0.up.U();
            // 傾斜時地平線稍微扶正，翻轉的地方完全跟著光纖
            up=FiberCourse.Calm?Vector3.up:Vector3.Slerp(up,Vector3.up,.32f*Mathf.InverseLerp(.25f,.9f,up.y));
            if(won && wonTime>2.6f)
            {
                // 先看著城市升起，再繞到小熊前面
                orbit=Mathf.SmoothStep(0,1,Mathf.Clamp01((wonTime-2.6f)/2.4f));
                var bear=here.On(x,y); float ang=orbit*150*Mathf.Deg2Rad, r=Mathf.Lerp(5.4f,4.6f,orbit);
                var ring=bear-here.fwd.U()*r*Mathf.Cos(ang)-here.right.U()*r*Mathf.Sin(ang)+here.up.U()*Mathf.Lerp(2.4f,1.25f,orbit);
                at=Vector3.Lerp(at,ring,Mathf.Clamp01(orbit*6)); to=Vector3.Lerp(to,bear+here.up.U()*1.55f,orbit); up=Vector3.up;
            }
        }
        camRoll=Mathf.Lerp(camRoll,sim.state==Ride.Go&&!FiberCourse.Calm?-sim.xVel*.9f-turning*3.5f:0,dt<=0?1:1-Mathf.Exp(-6*dt));
        Vector3 jolt=new Vector3(Mathf.PerlinNoise(tm*26,1)-.5f,Mathf.PerlinNoise(tm*26,2)-.5f,0)*shake*.35f;
        float hum=sim.state==Ride.Go&&sim.grounded?.010f*fast*(Mathf.PerlinNoise(tm*24,5)-.5f)*2:0;
        var turn=Quaternion.LookRotation(to-at,up);
        eye.transform.localPosition=at+turn*jolt+up*hum;
        eye.transform.localRotation=turn*Quaternion.Euler(jolt.y*8,jolt.x*8,camRoll);
        float want=won&&wonTime>2.6f?Mathf.Lerp(66,46,orbit):56+Mathf.Clamp(sim.speed-10,0,24)*.95f+fovKick*9+(sim.boost>0?4:0);
        fov=Mathf.Lerp(fov,Mathf.Min(want,88),dt<=0?1:1-Mathf.Exp(-5*dt));
        eye.fieldOfView=fov;
    }

    // ---------------------------------------------------------------- 一直響著的聲音跟著速度走
    void Ride_(float dt)
    {
        bool on=sim.state is Ride.Go or Ride.Fly || sim.state==Ride.Won && wonTime<6;
        float v=Mathf.Clamp01((sim.speed-6)/26);
        bool touch=on && sim.grounded;
        sound.Bed("surf",touch?.30f+.70f*v:0,.80f+.42f*v+.0001f);
        sound.Bed("wind",on?Mathf.Clamp01(v*v*(sim.state==Ride.Fly?1.5f:1)):0,.75f+.55f*v+.0001f);
        if(quiet>0) { quiet-=dt; if(quiet<=0 && music && sim.state!=Ride.Won) music.Duck(1); }
    }

    // ---------------------------------------------------------------- 說什麼
    void Say(string text,float seconds) { tip=text ?? ""; tipLock=seconds; }

    void Hud(float dt)
    {
        tipLock-=dt;
        ui.hud.Say(tipLock>0?tip:"");
        bool won=sim.state==Ride.Won;
        bool fight=sim.foe.state!=Foe.Away && !won;
        ui.hud.shoutHeight=fight?128:170;
        ui.Foe(fight,sim.foe.struck,sim.foe.plates,sim.foe.color,foeHint,dt);
        if(Thumbs.On) ui.phaseKey=PhaseReady;
        ui.Show(Mathf.Max(0,sim.shields),Mathf.Max(0,sim.speed),Mathf.Clamp(world.Here,0,C.Arena),sim.color,sim.bits,!won,dt); if(Drill.On) ui.Bare(practice==2);
    }

    void OnDestroy() { if(music) music.Duck(1); Cursor.lockState=CursorLockMode.None; Cursor.visible=true; }
}
}
