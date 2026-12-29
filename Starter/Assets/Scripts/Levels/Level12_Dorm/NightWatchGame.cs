using System;
using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;
using Random = UnityEngine.Random;

namespace MingChuan.Level12_Dorm
{
/// 12 N 第一宿舍《手電筒守夜：怪談防線》。坐在下舖床尾不能走，只能轉頭。
/// 聽聲音判斷紙鬼從哪裡來（前面陽台窗、左邊木門、右邊衣櫃、背後上舖），轉過去用手電筒照住它，它會僵住、發抖、縮回去。
/// 手電筒按住才亮、會耗電；強光閃一次嚇退但很耗電。分三段撐到早上六點，天亮紫霧就散了。
public sealed partial class NightWatchGame : MonoBehaviour, ILevel, IKeepsake, IThumbs
{
    internal enum Mode { Tutorial, Watch, Between, Fail, Dawn }
    internal sealed class Pace
    {
        internal string title, intro; internal int hour, events, maxActive; internal Spot[] spots;
        internal float approach, peek, creep, windup, gapMin, gapMax, fake, cats, expect;
    }
    internal static readonly Pace[] Paces={
        null,
        new(){title="00:00　熄燈",intro="只有門和陽台會有動靜，聽聲音轉過去",hour=0,events=7,maxActive=1,spots=new[]{Spot.Door,Spot.Window},approach=2.6f,peek=3.0f,creep=2.4f,windup=.7f,gapMin=1.8f,gapMax=2.8f,fake=0,cats=0,expect=48},
        new(){title="02:00　夜半",intro="背後的上舖開始嘎吱作響",hour=2,events=10,maxActive=2,spots=new[]{Spot.Door,Spot.Window,Spot.Bunk},approach=2.3f,peek=2.6f,creep=2.1f,windup=.65f,gapMin=3.0f,gapMax=4.2f,fake=.35f,cats=.3f,expect=56},
        new(){title="04:00　天亮前",intro="連右邊的衣櫃都不安分了",hour=4,events=13,maxActive=2,spots=new[]{Spot.Door,Spot.Window,Spot.Closet,Spot.Bunk},approach=2.1f,peek=2.3f,creep=1.9f,windup=.6f,gapMin=2.4f,gapMax=3.4f,fake=.35f,cats=.25f,expect=64},
    };
    /// 觸控放寬：紙鬼慢兩成、手電筒省電、手指滑一下轉得比較多（光圈也比較寬，見 DormTorch.Reach）。
    static float Slower => Thumbs.Pick(1,.8f); static float Thrift => Thumbs.Pick(1,.8f); static float Swing => Thumbs.Pick(1,1.45f);
    /// 自由模式照倍率另外做一份時間表，原本的不動。
    readonly Pace[] night=Scaled(); readonly float thirst=Free.Times("drain")*Thrift;
    static Pace[] Scaled()
    {
        float foe=Free.Times("foe")*Slower, many=Free.Times("many"); if(foe==1 && many==1) return Paces;
        var a=new Pace[Paces.Length]; for(int i=1;i<a.Length;i++) { var p=Paces[i]; a[i]=new(){title=p.title,intro=p.intro,hour=p.hour,maxActive=p.maxActive,spots=p.spots,fake=p.fake,cats=p.cats,events=Mathf.Max(3,Mathf.RoundToInt(p.events*many)),approach=p.approach/foe,peek=p.peek/foe,creep=p.creep/foe,windup=p.windup/foe,gapMin=p.gapMin/foe,gapMax=p.gapMax/foe,expect=p.expect*many/foe}; }
        return a;
    }
    internal const float Drain=.12f, Regen=.07f, RegenDelay=.6f, Wake=.25f, FlashCost=.30f, PeekNeed=.55f, CreepNeed=.9f, WindNeed=.3f;

    [Kept] static int keptNight, keptDone, keptHearts, keptNerve, keptDark; [Kept] static float keptPower;      // 存檔時守到哪一段、過了幾隻、膽量與電量
    Action<bool> done;
    internal DormRoom room;
    internal DormHud hud;
    internal DormSounds sound;
    internal DormTorch torch;
    PalaceMusic music;
    internal Camera eye;
    internal readonly Haunt[] haunts=new Haunt[4];
    internal Haunt cat;
    internal Mode mode;
    internal int segment, hearts=3, started, tut;
    internal float battery=1, yaw, pitch=4;
    internal bool dead, on, finished;
    float regenWait, flashCool, nextIn, segClock, tutClock, pounceFreeze, age, catHappy, failAge, scare;
    internal float lightOnFor;
    int lastSpot=-1, doorsThisSegment;
    bool firstBunk, firstCat, firstCloset, firstFake, catDone;
    // stats the testers read
    internal int caught, repelled, flashKO, catLit, fakes, fails, restarts;
    internal float catWaste;

    public void Begin(Action<bool> finish)
    {
        done=finish;
        transform.position=PaintedStage.Anchor(new V(10500,140,0));
        room=gameObject.AddComponent<DormRoom>();
        room.Build();
        eye=room.view;
        torch=new GameObject("Torch").AddComponent<DormTorch>(); torch.Build(room,eye.transform);
        haunts[(int)Spot.Window]=new Haunt(Spot.Window,room.ghosts[0]);
        haunts[(int)Spot.Door]=new Haunt(Spot.Door,room.ghosts[1]);
        haunts[(int)Spot.Closet]=new Haunt(Spot.Closet,room.ghosts[2]);
        haunts[(int)Spot.Bunk]=new Haunt(Spot.Bunk,room.ghosts[3]);
        cat=new Haunt(Spot.Window,room.cat){cat=true};
        sound=new GameObject("Sounds").AddComponent<DormSounds>(); sound.transform.SetParent(transform,false); sound.Build(); sound.Begin();
        hud=new GameObject("Dorm HUD",typeof(RectTransform)).AddComponent<DormHud>(); hud.transform.SetParent(transform,false);
        hud.Build(Thumbs.Say("滑鼠或 A/D 轉頭　左鍵／空白鍵 手電筒　右鍵／F 強光閃　R 這一段重來　Esc 暫停",""));
        music=FindFirstObjectByType<PalaceMusic>();
        if(music) music.Duck(.18f); // 守夜要聽聲辨位：配樂壓到很低，腳步、敲窗、嘎吱聲才是主角
        Cursor.lockState=CursorLockMode.Locked;
        Cursor.visible=false;
        if(Free.Num("from",0)>0) { StartSegment(Free.Num("from",0)); return; }
        if(Drill.On) { StartTutorial(); return; }
        if(keptNight>0 && !Free.On) { StartSegment(keptNight); (started,hearts,battery,nerve,blackouts)=(keptDone,Mathf.Max(1,keptHearts),Mathf.Max(.5f,keptPower),keptNerve,keptDark); hud.Hearts(hearts); segClock=night[segment].expect*started/Mathf.Max(1,night[segment].events); keptNight=0; return; }
        // 剛練習過，或跳過了練習，就不用再教一次
        if(!Free.On && Drill.Seen(ZoneId.Dorm)) { StartSegment(1); return; }
        StartTutorial();
        hud.Card("N 第一宿舍","手電筒守夜：怪談防線",DormHud.Moon,3.6f);
    }

    // ---------------------------------------------------------------- flow
    void Reset(int seg)
    {
        StopAllCoroutines();
        segment=seg; hearts=3; battery=1; dead=false; started=0; segClock=0; pounceFreeze=0; hurtIn=0; lastSpot=-1; doorsThisSegment=0; catDone=false;
        foreach(var h in haunts) { h.Enter(Stage.Idle,0); h.o=h.hint=h.shiver=h.litFor=0; h.tutorial=false; }
        cat.Enter(Stage.Idle,0);
        room.Calm(); hud.Fail(null,null,null); hud.Hearts(3); hud.hud.dark=false;
        nextIn=1.8f;
    }

    void StartTutorial()
    {
        Reset(0); mode=Mode.Tutorial; tut=0; tutClock=0; lightOnFor=0; launched=false;
        yaw=0; pitch=4;
    }

    void StartSegment(int n)
    {
        Reset(n); mode=Mode.Watch;
        var p=night[n];
        hud.Card(p.title,p.intro,DormHud.Moon,3.2f);
        sound.Play("chord",.5f);
    }

    void Restart()
    {
        restarts++;
        if(segment==0) StartTutorial(); else StartSegment(segment);
        hud.Say("");
    }

    bool Cleared()
    {
        if(started<night[segment].events) return false;
        foreach(var h in haunts) if(h.Busy) return false;
        return !cat.Busy;
    }

    IEnumerator Between()
    {
        mode=Mode.Between; nerve+=hearts;
        int end=Paces[segment].hour+2;
        sound.Play("chord",.9f);
        hud.Card($"撐過 {end:00}:00 了！",segment<3?"電量充飽，膽量回滿":"窗外的天空開始亮了",DormHud.Mint,2.6f);
        hud.Say("");
        for(float t=0;t<2.8f;t+=Time.deltaTime) yield return null;
        if(segment<3) StartSegment(segment+1); else StartCoroutine(Dawn());
    }

    IEnumerator Dawn()
    {
        mode=Mode.Dawn; room.Calm();
        sound.Play("alarm",.9f,-.6f);
        hud.Say("");
        yield return Wait(1.2f);
        if(music) music.Duck(1);
        sound.Play("morning",1); sound.Play("birds",.8f,.2f);
        hud.Card("06:00　天亮了！","晨光照進 312 室，紫霧散了",DormHud.Moon,5.5f);
        // every haunted corner bursts into gold and the cat comes to sit in the sunrise
        for(int i=0;i<4;i++) PaperGhost_Poof(DormRoom.SpotAt[i],18);
        cat.Enter(Stage.Peek,99); catHappy=99;
        for(float t=0;t<6.5f;t+=Time.deltaTime)
        {
            room.dawn=Mathf.Clamp01(t/3.5f);
            yaw=Mathf.LerpAngle(yaw,0,1-Mathf.Exp(-1.6f*Time.deltaTime)); pitch=Mathf.Lerp(pitch,-2,1-Mathf.Exp(-1.6f*Time.deltaTime));
            if(Random.value<Time.deltaTime*6) PaintedStage.Burst(room.sparkle,room.transform.TransformPoint(new V(Random.Range(-1.5f,1.5f),Random.Range(.4f,2.4f),Random.Range(-1.8f,2.6f))),6);
            yield return null;
        }
        hud.hud.dark=true;
        yield return Wait(1.1f);
        if(!finished) { finished=true; done(true); }
    }

    void PaperGhost_Poof(V local,int n) { PaintedStage.Burst(room.poof,room.transform.TransformPoint(local),n); PaintedStage.Burst(room.sparkle,room.transform.TransformPoint(local),n/2); }

    static IEnumerator Wait(float s) { for(float t=0;t<s;t+=Time.deltaTime) yield return null; }

    // ---------------------------------------------------------------- the tutorial before lights out
    void Tutorial(float dt)
    {
        if(Drill.On) { Rehearse(dt); return; }
        tutClock+=dt;
        var door=haunts[(int)Spot.Door]; var win=haunts[(int)Spot.Window];
        switch(tut)
        {
            case 0:
                hud.Say(tutClock>1.2f?Thumbs.Say("按住左鍵或空白鍵打開手電筒","左手按住「手電筒」把燈打開"):"");
                if(tutClock>1.5f && lightOnFor>.5f) Next();
                break;
            case 1:
                if(!launched && tutClock>1.0f) { Launch(door,night[1],true); launched=true; }
                hud.Say(door.stage==Stage.Retreat?"照住它就會僵住、縮回去！":door.Visible?"照住門口的紙鬼，照到它縮回去為止":Thumbs.Say("左邊的門外有腳步聲……轉頭看門口","左邊的門外有腳步聲……右手滑動，轉頭看門口"));
                if(launched && !door.Busy) Next();
                break;
            case 2:
                if(!launched && tutClock>1.6f) { Launch(win,night[1],true); launched=true; }
                hud.Say(win.stage==Stage.Retreat?"很好！聲音從哪裡來，就轉向哪裡":win.Visible?"陽台窗外有東西，照它！":launched?"前面的陽台傳來叩叩叩……":"");
                if(launched && !win.Busy) Next();
                break;
            default:
                hud.Say(Thumbs.Say("手電筒會耗電：嚇退就放開讓它充電。快來不及就按右鍵或 F 強光閃","手電筒會耗電：嚇退就放開充電。快來不及就按「強光」"));
                if(tutClock>5.5f) { hud.Say(""); StartSegment(1); }
                break;
        }
    }
    bool launched;
    void Next() { tut++; tutClock=0; launched=false; }

    // ---------------------------------------------------------------- scheduling the night
    void Schedule(float dt)
    {
        var p=night[segment];
        segClock+=dt;
        int danger=0, approaching=0; bool any=cat.Busy;
        foreach(var x in haunts) { if(x.Danger) danger++; if(x.stage==Stage.Approach) approaching++; any|=x.Busy; }
        if(p.maxActive==1 && any) return;          // the first night is one thing at a time
        nextIn-=dt;
        if(nextIn>0 || started>=p.events || danger>=p.maxActive || approaching>0 || pounceFreeze>0) return;
        // what comes next: new threats are introduced first, the cat sometimes walks by instead of the window ghost
        var free=new List<Spot>();
        foreach(var s in p.spots) if(!haunts[(int)s].Busy && !(s==Spot.Window && cat.Busy)) free.Add(s);
        if(free.Count==0) return;
        Spot pick;
        if(segment==2 && !firstBunk && free.Contains(Spot.Bunk)) pick=Spot.Bunk;
        else if(segment==3 && !firstCloset && free.Contains(Spot.Closet)) pick=Spot.Closet;
        else
        {
            if(free.Count>1) free.Remove((Spot)Mathf.Max(0,lastSpot));
            if(free.Count>1 && lastSpot>=0) free.Remove((Spot)lastSpot);
            pick=free[Random.Range(0,free.Count)];
        }
        bool asCat=pick==Spot.Window && p.cats>0 && (segment==2 && !catDone && started>=2 || Random.value<p.cats);
        started++; lastSpot=(int)pick;
        nextIn=Random.Range(p.gapMin,p.gapMax);
        if(asCat) { LaunchCat(p); return; }
        var h=haunts[(int)pick];
        Launch(h,p,false);
        if(pick==Spot.Door) { doorsThisSegment++; h.fake=p.fake>0 && (segment==2 && doorsThisSegment==1 || doorsThisSegment>1 && Random.value<p.fake); }
        if(pick==Spot.Bunk && !firstBunk) { firstBunk=true; hud.Say("背後的上舖有聲音……轉身往上看！"); sayClock=3; }
        if(pick==Spot.Closet && !firstCloset) { firstCloset=true; hud.Say("右邊的衣櫃在叮噹響……"); sayClock=3; }
    }
    float sayClock, hurtIn;

    void Launch(Haunt h,Pace p,bool tutorial)
    {
        h.tutorial=tutorial; h.cat=false; h.fake=false; h.faked=false; h.o=0; h.shiver=0; h.litFor=0;
        h.Enter(Stage.Approach,p.approach*(tutorial?1.3f:1));
    }

    void LaunchCat(Pace p)
    {
        catDone=true; cat.o=0; catHappy=0; catCounted=false;
        cat.Enter(Stage.Approach,p.approach+.6f);
        if(!firstCat) { firstCat=true; hud.Say("鈴鐺聲……是校貓阿橘，牠只是路過，不用照"); sayClock=3.5f; }
    }
    bool catCounted;

    // ---------------------------------------------------------------- one haunt per frame
    static bool Cross(float before,float now,float at) => before<at && now>=at;

    void Cues(Haunt h,float before)
    {
        int i=h.Index; float t=h.t, d=h.dur;
        switch(h.spot)
        {
            case Spot.Door:
                for(float s=0;s<d-.55f;s+=.42f) if(Cross(before,t,s+.001f)) sound.At(i,"step",.62f+.34f*h.U,Random.Range(.92f,1.06f));
                if(Cross(before,t,d-.5f)) sound.At(i,"knob",.9f);
                break;
            case Spot.Window:
                if(Cross(before,t,.001f)) sound.At(i,"wind",.9f);
                for(int k=0;k<3;k++) if(Cross(before,t,d*.48f+k*.17f)) sound.At(i,"knock",1,1+k*.02f);
                if(Cross(before,t,d-.35f)) sound.At(i,"squeak",.7f);
                break;
            case Spot.Closet:
                if(Cross(before,t,.001f)) sound.At(i,"jingle",.9f);
                if(Cross(before,t,d*.55f)) sound.At(i,"jingle",1,1.08f);
                if(Cross(before,t,d-.4f)) sound.At(i,"wardrobe",.8f);
                break;
            default:
                if(Cross(before,t,.001f)) sound.At(i,"groan",.88f);
                if(Cross(before,t,d*.42f)) sound.At(i,"rustle",.9f);
                if(Cross(before,t,d*.72f)) sound.At(i,"groan",.9f,.88f);
                break;
        }
    }

    void Reveal(Haunt h,Stage s)
    {
        int i=h.Index;
        if(s==Stage.Peek) { sound.At(i,h.spot switch{Spot.Door=>"knob",Spot.Window=>"squeak",Spot.Closet=>"wardrobe",_=>"rustle"},.7f); sound.At(i,"hoot",.45f,1.05f); }
        else if(s==Stage.Creep) { sound.At(i,h.spot switch{Spot.Door=>"creak",Spot.Window=>"slide",Spot.Closet=>"wardrobe",_=>"groan"},1,h.spot==Spot.Closet?.85f:1); sound.At(i,"hoot",.65f,.95f); }
        else if(s==Stage.WindUp) sound.At(i,"windup",1);
    }

    void Step(Haunt h,float dt,bool lit)
    {
        var p=night[Mathf.Max(1,segment)];
        float before=h.t;
        bool frozen=pounceFreeze>0 && h.stage!=Stage.Pounce;
        switch(h.stage)
        {
            case Stage.Approach:
                if(frozen) break;
                h.t+=dt; h.hint=h.U; h.o=0; Cues(h,before);
                if(h.t>=h.dur) { h.Enter(Stage.Peek,h.tutorial?7:p.peek); h.need=PeekNeed; Reveal(h,Stage.Peek); }
                break;
            case Stage.Peek: case Stage.Creep: case Stage.WindUp:
                h.hint=1;
                // the fake: the door cracks open and bangs shut almost at once, whether you lit it or not
                if(h.stage==Stage.Peek && h.fake && !h.faked && h.t+h.push>=.35f)
                {
                    h.faked=true; fakes++; h.from=h.o; h.shiver=0; h.Enter(Stage.Slam,Random.Range(1.1f,1.5f)); sound.At(h.Index,"slam",.82f);
                    if(!firstFake) { firstFake=true; hud.Say("門砰一聲關上了……別放鬆，它還會再開！"); sayClock=2.6f; }
                    break;
                }
                if(lit)
                {
                    if(!h.lit) sound.At(h.Index,"eek",.8f,Random.Range(.95f,1.1f));
                    h.push+=dt; h.litFor=.3f; h.shiver=Mathf.MoveTowards(h.shiver,1,dt*8);
                    if(h.push>=h.need) { Repel(h,false); break; }
                }
                else
                {
                    h.litFor-=dt; h.shiver=Mathf.MoveTowards(h.shiver,0,dt*4);
                    if(!frozen) h.t+=dt;
                }
                h.o=h.stage==Stage.Peek?(h.fake && !h.faked?Mathf.Min(.7f,(h.t+h.push)*2):Mathf.Min(1,(h.t+h.push)/.25f)):   // the peek pops out within a quarter second, lit or not, so you always see who it is
                    h.stage==Stage.Creep?1+h.U:2+h.U;
                if(h.t>=h.dur)
                {
                    if(h.stage==Stage.Peek) { h.Enter(Stage.Creep,h.tutorial?7:p.creep); h.need=CreepNeed; Reveal(h,Stage.Creep); }
                    else if(h.stage==Stage.Creep) { h.Enter(Stage.WindUp,p.windup); h.need=WindNeed; Reveal(h,Stage.WindUp); }
                    else if(h.tutorial) { h.Enter(Stage.Creep,7); h.need=CreepNeed; hud.Say("要一直照著它，照夠久它才會縮回去"); sayClock=2.5f; }
                    else Pounce(h);
                }
                break;
            case Stage.Slam:
                // the door banged shut: quiet for a moment, then it flies open again
                h.o=Mathf.MoveTowards(h.o,0,dt*9); h.hint=.5f; h.shiver=0;
                if(!frozen) h.t+=dt;
                if(h.t>=h.dur) { h.Enter(Stage.Creep,p.creep*1.15f); h.need=CreepNeed; sound.At(h.Index,"creak",.95f,1.15f); sound.At(h.Index,"hoot",.8f); }
                break;
            case Stage.Retreat:
                h.t+=dt; h.o=h.from*(1-Mathf.SmoothStep(0,1,h.U)); h.hint=1-h.U; h.shiver=Mathf.MoveTowards(h.shiver,0,dt*3);
                if(h.t>=h.dur) { h.Enter(Stage.Idle,0); h.o=h.hint=0; }
                break;
            case Stage.Pounce:
                h.t+=dt; h.hint=1;
                if(h.t>=h.dur)
                {
                    PaperGhost_Poof(room.transform.InverseTransformPoint(h.ghost.Focus),24);
                    h.Enter(Stage.Idle,0); h.o=h.hint=h.shiver=0;
                    if(hearts<=0) Fail();
                }
                break;
        }
        h.lit=lit && h.Visible;
    }

    void Repel(Haunt h,bool flash)
    {
        repelled++; if(flash) flashKO++;
        h.from=h.o; h.shiver=1; h.Enter(Stage.Retreat,.8f);
        sound.At(h.Index,"whimper",.9f,Random.Range(.95f,1.1f)); sound.At(h.Index,"poof",.7f);
        PaintedStage.Burst(room.poof,h.ghost.Focus,14);
    }

    void Pounce(Haunt h)
    {
        caught++; if(!Free.Safe) hearts=Mathf.Max(0,hearts-1); hud.Hearts(hearts);
        h.pounceFrom=h.ghost.transform.position; h.Enter(Stage.Pounce,.9f);
        pounceFreeze=1.5f;
        sound.At(h.Index,"boo",.88f); hurtIn=.30f;   // 扣膽量的提示慢一點點，不和撲上來的那一聲疊在同一瞬間
        hud.hud.Flash(new Color(.55f,.15f,.75f,.55f));
        hud.hud.Shout("哇！",new Color(1,.75f,1),.8f);
        if(hearts>0) { hud.Say($"被{DormRoom.SpotName[h.Index]}的紙鬼嚇到了！還剩 {hearts} 顆膽量"); sayClock=2.4f; }
    }

    void Fail()
    {
        fails++; Ease.Failed(); mode=Mode.Fail; failAge=0;
        foreach(var x in haunts) if(x.Busy) { x.Enter(Stage.Idle,0); x.o=x.hint=0; }
        cat.Enter(Stage.Idle,0); room.Calm();
        hud.Fail("被紙鬼嚇破膽了！","三顆膽量都用完了，再撐一次",Thumbs.Say("按 R ","點一下，")+$"從 {Paces[segment].hour:00}:00 重來");
        hud.Say("");
    }

    void Cat(float dt,bool lit)
    {
        var p=night[Mathf.Max(1,segment)];
        float before=cat.t;
        if(cat.Busy && pounceFreeze<=0 || mode==Mode.Dawn) cat.t+=dt;
        catHappy-=dt;
        if(lit && cat.Busy && mode!=Mode.Dawn)
        {
            catWaste+=dt; catHappy=1.5f;
            if(!catCounted) { catCounted=true; catLit++; sound.At(0,"meow",.9f,1.3f); }
        }
        switch(cat.stage)
        {
            case Stage.Approach:
                if(Cross(before,cat.t,.001f)) sound.At(0,"bell",.9f);
                if(Cross(before,cat.t,cat.dur*.45f)) sound.At(0,"meow",.8f);
                if(Cross(before,cat.t,cat.dur*.8f)) sound.At(0,"bell",.7f);
                if(cat.t>=cat.dur) { cat.Enter(Stage.Peek,3.2f); sound.At(0,"meow",.7f,1.1f); }
                break;
            case Stage.Peek: if(cat.t>=cat.dur) { cat.Enter(Stage.Retreat,1.6f); sound.At(0,"bell",.6f); } break;
            case Stage.Retreat: if(cat.t>=cat.dur) cat.Enter(Stage.Idle,0); break;
        }
        room.PoseCat(cat,eye.transform.position,catHappy>0);
    }

    // ---------------------------------------------------------------- the player
    void Look(float dt)
    {
        float breathe=Mathf.Sin(age*1.3f)*.006f;
        var shake=new V(Mathf.Sin(age*41),Mathf.Sin(age*37+1),0)*.006f*scare;
        eye.transform.localPosition=DormRoom.Eye+V.up*breathe+shake;
        eye.transform.localRotation=Quaternion.Euler(pitch,yaw,0);
    }

    /// 聲源相對目前頭部朝向的水平角度（度，右正）。
    internal float Rel(V local)
    {
        var d=local-DormRoom.Eye; return Mathf.DeltaAngle(yaw,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg);
    }

    void Torch(Keyboard k,Mouse m,float dt)
    {
        bool hold=(m!=null && m.leftButton.isPressed || k.spaceKey.isPressed) && mode!=Mode.Fail && mode!=Mode.Dawn && mode!=Mode.Between;
        bool stunned=false; foreach(var h in haunts) stunned|=h.stage==Stage.Pounce;
        bool want=hold && !dead && !stunned;
        if(want!=on) sound.Play("click",.5f,.3f,want?1.1f:.9f);
        on=want;
        if(hold && dead && k.spaceKey.wasPressedThisFrame | (m!=null && m.leftButton.wasPressedThisFrame)) sound.Play("fizzle",.4f,.3f);
        if(on)
        {
            float was=battery; battery=Mathf.Max(0,battery-Drain*thirst*dt); regenWait=RegenDelay; lightOnFor+=dt;
            if(was>=.2f && battery<.2f) sound.Play("beep",.6f,.3f);
            if(battery<=0) { dead=true; if(mode==Mode.Watch) blackouts++; on=false; sound.Play("fizzle",.8f,.3f); hud.Say("沒電了！放開手電筒，等它充回來"); sayClock=2.6f; }
        }
        else
        {
            regenWait-=dt;
            if(regenWait<=0 && mode!=Mode.Fail) battery=Mathf.Min(1,battery+Regen*dt);
            if(dead && battery>=Wake) dead=false;
        }
        flashCool-=dt;
        bool flash=(m!=null && m.rightButton.wasPressedThisFrame || k.fKey.wasPressedThisFrame) && (mode==Mode.Watch || mode==Mode.Tutorial) && !stunned;
        if(flash && flashCool<=0)
        {
            flashCool=1.2f;
            if(battery>=FlashCost)
            {
                battery-=FlashCost; regenWait=RegenDelay; torch.Flash(); sound.Play("flash",.9f,.2f);
                foreach(var h in haunts) if(h.Visible && torch.Hits(h.ghost.Focus,h.ghost.radius,DormTorch.FlashHalf)) Repel(h,true);
                if(cat.Busy && torch.Hits(room.cat.Focus,.2f,DormTorch.FlashHalf)) { catHappy=1.5f; if(!catCounted) { catCounted=true; catLit++; } }
            }
            else { sound.Play("fizzle",.6f,.3f); hud.Say("電量不夠強光閃（要 30%）"); sayClock=1.8f; }
        }
    }

    // ---------------------------------------------------------------- 觸控：左手按住手電筒，右手滑動轉頭、點強光
    static NightWatchGame me;
    static readonly ThumbPlan hands=new() { look=true, buttons=new ThumbPlan.Button[]{ new("手電筒",Key.Space,-122,122,168), new(() => me && (me.segment>0 || me.tut>=3) && me.battery>=FlashCost?"強光":null,Key.F,108,112,132) } }, again=new() { tap=Key.R };
    ThumbPlan IThumbs.Thumbs { get { me=this; return finished || mode==Mode.Dawn?null:mode==Mode.Fail?(failAge>.6f?again:null):hands; } }

    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => finished;
    bool ILevel.Cleared => mode==Mode.Dawn;
    string ILevel.LeaveNote => "離開的話，今晚要從頭守起";
    string ILevel.Here => segment==0?"熄燈之前":Paces[segment].title;
    void ILevel.Keep() { if(mode is Mode.Watch or Mode.Between && segment>0) { bool over=mode==Mode.Between && segment<3; int busy=0; foreach(var h in haunts) if(h.Busy) busy++; if(cat.Busy) busy++; (keptNight,keptDone,keptHearts,keptPower,keptNerve,keptDark)=over?(segment+1,0,3,1f,nerve,blackouts):(segment,Mathf.Max(0,started-busy),hearts,battery,nerve,blackouts); } }
    void ILevel.Leave() { bool won=((ILevel)this).Cleared; finished=true; done(won); }
    internal int nerve, blackouts;     // 紀念冊：每段守完剩下的膽量加起來、手電筒用到沒電幾次
    (int,int) IKeepsake.Gathered => (nerve,9); bool IKeepsake.Feat => blackouts==0;

    void Update()
    {
        float dt=Mathf.Min(Time.deltaTime,.05f);
        var k=Keyboard.current; var m=Mouse.current;
        if(k==null || finished) return;
        age+=dt;
        if(k.rKey.wasPressedThisFrame && mode!=Mode.Dawn && !Drill.On) { Restart(); return; }
        if(mode!=Mode.Dawn)
        {
            Vector2 mouse=m?.delta.ReadValue()??Vector2.zero;
            float turn=(k.dKey.ReadValue()+k.rightArrowKey.ReadValue()-k.aKey.ReadValue()-k.leftArrowKey.ReadValue())*150;
            float tilt=(k.wKey.ReadValue()+k.upArrowKey.ReadValue()-k.sKey.ReadValue()-k.downArrowKey.ReadValue())*90;
            if(on) swept+=Mathf.Abs(mouse.x*.11f*Swing+turn*dt); yaw=Mathf.Repeat(yaw+mouse.x*.11f*Swing+turn*dt+180,360)-180;
            pitch=Mathf.Clamp(pitch-mouse.y*.11f*Swing-tilt*dt,-72,62);
        }
        Look(dt);
        Torch(k,m,dt);
        var at=eye.transform.position; var fwd=eye.transform.forward;
        pounceFreeze-=dt;
        if(hurtIn>0 && (hurtIn-=dt)<=0) sound.Play("hurt",.6f);
        if(mode==Mode.Tutorial) Tutorial(dt);
        if(mode==Mode.Watch) Schedule(dt);
        bool hot=false; float fear=0;
        foreach(var h in haunts)
        {
            bool lit=on && h.Visible && torch.Hits(h.ghost.Focus,h.ghost.radius);
            Step(h,dt,lit); hot|=h.lit;
            room.Pose(h,at,fwd);
            fear=Mathf.Max(fear,h.stage switch{Stage.Peek=>.35f,Stage.Creep=>.7f,Stage.WindUp=>1f,Stage.Pounce=>1f,_=>h.stage==Stage.Approach?.15f*h.U:0});
        }
        Cat(dt,on && torch.Hits(room.cat.Focus,room.cat.radius));
        scare=Mathf.MoveTowards(scare,fear>.9f?1:0,dt*4);
        if(mode==Mode.Watch && Cleared()) StartCoroutine(Between());
        if(mode==Mode.Fail) failAge+=dt;
        // sound directions and the hints at the screen edge; the heartbeat steps aside while a ghost pounces
        for(int i=0;i<4;i++) sound.Aim(i,haunts[i].stage==Stage.Pounce?0:Rel(DormRoom.SpotAt[i]));   // 撲到臉上時聲音就在正前方
        sound.fear=pounceFreeze>.6f?.3f:fear; sound.Tick(Rel(DormRoom.CricketAt),Rel(DormRoom.FridgeAt),room.dawn,dt);
        for(int i=0;i<4;i++) Ripple(i);
        // what the beam is landing on: the nearest ghost in the beam, otherwise the haunted spot it points at
        float near=3.2f;
        foreach(var h in haunts) if(h.Visible && torch.Hits(h.ghost.Focus,h.ghost.radius,25)) near=Mathf.Min(near,V.Distance(at,h.ghost.Focus));
        if(Vector3.Dot(fwd,Vector3.up)>.35f || Vector3.Dot(fwd,-room.transform.forward)>.8f) near=Mathf.Min(near,1.3f);   // looking up or back at the bunk is always close
        if(Vector3.Dot(fwd,room.transform.right)>.75f) near=Mathf.Min(near,1.7f);   // 衣櫃就在旁邊，光圈太亮會只剩一片白
        torch.near=Mathf.Lerp(torch.near,near,1-Mathf.Exp(-10*dt));
        torch.Tick(on,battery,dead,m?.delta.ReadValue()??Vector2.zero,dt);
        room.Tick(dt,at);
        hud.Aim(hot,on); hud.Battery(battery,dead); hud.Tick(dt);
        string time=Clock(); room.clock.text=time;
        hud.Clock(time,segment==0?"熄燈前":mode==Mode.Dawn?"早安":Paces[segment].title.Substring(6));
        sayClock-=dt;
        if(mode==Mode.Watch && sayClock<=0) hud.Say(dead?"沒電了！等它充回來":"");
    }

    void Ripple(int i)
    {
        var h=haunts[i]; float s=0; bool danger=false;
        if(mode==Mode.Watch || mode==Mode.Tutorial)
        {
            if(h.Busy) s=h.stage switch{Stage.Approach=>.45f*Mathf.Clamp01((h.t-.5f)/.8f),Stage.Peek=>.75f,Stage.Creep=>1,Stage.WindUp=>1,Stage.Slam=>.5f,_=>0};
            if(i==0 && cat.Busy && cat.stage!=Stage.Retreat) s=Mathf.Max(s,.45f*Mathf.Clamp01((cat.t-.5f)/.8f+(cat.stage==Stage.Peek?1:0)));
            danger=h.stage==Stage.WindUp;
        }
        var world=room.transform.TransformPoint(DormRoom.SpotAt[i]);
        var vp=eye.WorldToViewportPoint(world);
        if(vp.z>0 && vp.x>.06f && vp.x<.94f && vp.y>.08f && vp.y<.92f) s=0;
        hud.Ripple(i,eye.transform.InverseTransformDirection(world-eye.transform.position),s,danger,age*1.6f);
    }

    internal string Clock()
    {
        if(mode==Mode.Dawn) return "06:00";
        if(segment==0) return "23:58";
        var p=night[segment];
        int minutes=mode==Mode.Between?(p.hour+2)*60:p.hour*60+(int)(120*Mathf.Min(.98f,segClock/p.expect));
        return $"{minutes/60:00}:{minutes%60:00}";
    }

    void OnDestroy() { if(music) music.Duck(1); }
}
}
