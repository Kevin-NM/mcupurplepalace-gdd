using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Random=UnityEngine.Random;

namespace MingChuan.Level08_Tech
{
/// 08 AA 科技大樓《電磁拔河：核心大回收》。磁束鉤住機器人背上的紫電池，跟牠拔河把電池拔出來，
/// 餵給回收機吞吞換成好電池，再射回去裝上。三台都修好後一起拉開主機的鎖，和紫霧巨核拔最後一場。
public sealed class MagnetTugGame : MonoBehaviour, ILevel
{
    enum Stage { Intro, Push, Duo, Gather, Boss, Finale }
    sealed class Item { public Transform t; public bool good; public int state; public Vector3 a,b,ctl,vel; public float time,dur; public LabBot target; public bool toGulp; }
    const int Held=0, Flying=1, Loose=2, OnPad=3, Gone=4;
    const float K=9, C=2.2f, PlayerForce=16, PlayerDrag=6, BotDrag=3.5f, Low=9, Red=19;

    Action<bool> done;
    TechLab lab;
    MagnetGun gun;
    TechHud ui;
    TechSounds sound;
    Gulp gulp;
    FogCore core;
    Camera eye;
    readonly LabBot[] bots=new LabBot[3];
    LabBot boss, hooked;
    readonly List<Item> items=new();
    Item held;
    Stage stage;
    Vector3 pos, vel, input;
    float yaw, pitch, dash, dashCool, knock, shake, yankCool, yankSpike, slow, slowFor, stageTime, latch, pick, view, sightStrain, dragFx;
    float rest, tension, teff, strain, lastStrain, tipLock, idle, fov=66, bite;
    int notch;
    bool hot, needRelease, finalYank, ended, spinPopped, ramOut;
    string tip="", warn="", verb="";
    float pullAngle, pullGood;
    Coroutine script;

    public void Begin(Action<bool> finish)
    {
        done=finish;
        transform.position=new(6300,110,0);
        lab=gameObject.AddComponent<TechLab>();
        lab.Build();
        eye=lab.view;
        sound=new GameObject("Sounds").AddComponent<TechSounds>();
        sound.transform.SetParent(transform,false);
        sound.Build(eye.transform);
        gun=new GameObject("Gun").AddComponent<MagnetGun>();
        gun.Build(lab,eye);
        for(int i=0;i<3;i++) { bots[i]=new GameObject("Bot").AddComponent<LabBot>(); bots[i].Build(lab,(Kind)i); }
        gulp=new GameObject("Gulp").AddComponent<Gulp>(); gulp.Build(lab);
        core=new GameObject("Core").AddComponent<FogCore>(); core.Build(lab);
        boss=new GameObject("Core tug").AddComponent<LabBot>();
        boss.transform.SetParent(transform,false);
        boss.kind=Kind.Core; boss.title="紫霧巨核";
        lab.Hide("CellBad","CellGood","GooString");
        ui=new GameObject("Tech HUD",typeof(RectTransform)).AddComponent<TechHud>();
        ui.transform.SetParent(transform,false);
        ui.Build();
        var w=WeatherRuleHub.Instance;
        hot=w && w.Latest!=null && w.Latest.temperature>=w.hotThreshold;
        ui.Badge(hot?"高溫：電池微過熱，拔除速度 +10%":"");
        Cursor.lockState=CursorLockMode.Locked;
        Cursor.visible=false;
        Restart(Stage.Intro);
    }

    // ---------------------------------------------------------------- setting up each part
    Transform NewCell(bool good)
    {
        var c=lab.Copy(good?"CellGood":"CellBad",transform);
        PaintedStage.Shadows(c,true);
        return c;
    }

    void Arm(LabBot b,Vector3 p,float facing,Mode m)
    {
        if(b.cell) Destroy(b.cell.gameObject);
        b.Plug(NewCell(false),false);
        b.Place(p,facing);
        b.Set(m);
        b.root.gameObject.SetActive(m!=Mode.Parked);
    }

    void Restart(Stage from)
    {
        StopAllCoroutines();
        script=null;
        Let(false);
        foreach(var it in items) if(it.t) Destroy(it.t.gameObject);
        items.Clear(); held=null;
        gun.beam=Beam.None;
        slow=1; slowFor=0; strain=0; yankSpike=0; finalYank=false; bite=0;
        ui.hud.dark=false;
        if(from<=Stage.Push)
        {
            Arm(bots[0],new(0,0,11.0f),180,Mode.Roam);
            from=from==Stage.Intro?Stage.Intro:Stage.Push;
        }
        if(from<=Stage.Duo)
        {
            // 已經修好的那台留著，其餘回到車庫。
            if(bots[1].mode!=Mode.Fixed) { Arm(bots[1],new(-9.3f,0,5.5f),90,Mode.Parked); lab.shutterOpen0=0; }
            if(bots[2].mode!=Mode.Fixed) { Arm(bots[2],new(-9.3f,0,11.6f),90,Mode.Parked); lab.shutterOpen1=0; }
            spinPopped=bots[1].mode==Mode.Fixed; ramOut=false;
        }
        if(from<=Stage.Gather) { lab.hatch=0; foreach(var l in lab.latches) l.localRotation=Quaternion.identity; }
        for(int i=0;i<3;i++) lab.lit[i]=bots[i].infected?0:1;
        boss.progress=0; boss.notch=0; core.progress=0; core.free=false;
        core.root.gameObject.SetActive(true);
        core.root.localScale=Vector3.one;
        lab.mood=from>=Stage.Boss?3:2;
        stage=from;
        stageTime=0;
        pos=from==Stage.Boss?new(0,0,8.4f):from==Stage.Duo?new(1.2f,0,3.0f):new(0,0,1.4f);
        vel=Vector3.zero; yaw=from==Stage.Duo?-55:0; pitch=from==Stage.Intro?-8:2; knock=dash=0;
        if(from==Stage.Intro) script=StartCoroutine(Intro());
        if(from==Stage.Duo) script=StartCoroutine(Duo(true));
        if(from==Stage.Boss) { lab.hatch=1; foreach(var l in lab.latches) l.localRotation=Quaternion.Euler(0,0,l==lab.latches[2]?-100:l==lab.latches[0]?-100:100); BossReady(); }
    }

    // ---------------------------------------------------------------- the scripted parts
    IEnumerator Wait(float s) { for(float t=0;t<s;t+=Step) yield return null; }
    float Step => Mathf.Min(Time.deltaTime,.05f)*slow;

    IEnumerator Intro()
    {
        ui.hud.Shout("電磁拔河",new Color(1,.86f,.42f),2.0f);
        sound.Play("roar",.7f);
        Say("紫霧鑽進主機，機器人全都被紫電池弄壞了",3);
        yield return Wait(2.2f);
        ui.hud.Shout("核心大回收",new Color(.55f,1,.92f),1.4f);
        yield return Wait(1.2f);
        stage=Stage.Push; stageTime=0;
        script=null;
    }

    IEnumerator Duo(bool quick)
    {
        stage=Stage.Duo; stageTime=0;
        if(!quick) yield return Wait(1.6f);
        if(bots[1].mode==Mode.Fixed) { script=null; yield break; }
        sound.At(lab.transform.TransformPoint(TechLab.Docks[0]),"shutter",1.6f);
        Say("左邊的車庫打開了，轉轉出來了！",3);
        for(float t=0;t<1;t+=Step*.8f) { lab.shutterOpen0=t; yield return null; }
        lab.shutterOpen0=1;
        var s=bots[1];
        s.root.gameObject.SetActive(true);
        s.home=new(-5.4f,0,5.5f); s.Set(Mode.Gather);
        yield return Wait(1.4f);
        s.Set(Mode.Roam); s.heading=Vector3.zero;
        script=null;
    }

    IEnumerator Ram()
    {
        ramOut=true;
        yield return Wait(.6f);
        sound.At(lab.transform.TransformPoint(TechLab.Docks[1]),"shutter",1.6f);
        ui.hud.Shout("衝衝暴走！",new Color(1,.45f,.35f),1.4f);
        Say("衝衝會直線衝撞。躲到線圈柱後面，讓牠自己撞上去",5);
        for(float t=0;t<1;t+=Step*1.2f) { lab.shutterOpen1=t; yield return null; }
        lab.shutterOpen1=1;
        var r=bots[2];
        r.root.gameObject.SetActive(true);
        r.home=new(-5.6f,0,11.6f); r.Set(Mode.Gather);
        yield return Wait(1.1f);
        r.Set(Mode.Roam);
    }

    IEnumerator Gather()
    {
        stage=Stage.Gather; stageTime=0;
        Let(false);
        DropHeld(false);
        ui.hud.Shout("大家一起來！",new Color(.55f,1,.92f),1.6f);
        Vector3[] spot={new(-2.4f,0,14.2f),new(1.0f,0,12.9f),new(2.4f,0,14.2f)};
        for(int i=0;i<3;i++) { bots[i].home=spot[i]; bots[i].Set(Mode.Gather); }
        Say("修好的機器人要幫你拉開主機的鎖",4);
        yield return Wait(2.6f);
        int[] order={0,2,1};
        foreach(int i in order)
        {
            var l=lab.latches[i];
            Vector3 a=bots[i].root.TransformPoint(new Vector3(0,1.1f,.4f)), b=l.position;
            sound.At(b,"hook",1.4f);
            for(float t=0;t<.7f;t+=Step) { helpers.Add((a,b)); yield return null; }
            float to=i==1?100:-100;
            for(float t=0;t<1;t+=Step*3) { l.localRotation=Quaternion.Euler(0,0,to*Mathf.SmoothStep(0,1,t)); helpers.Add((a,b)); yield return null; }
            sound.At(b,"unlock",1.6f);
            PaintedStage.Burst(lab.sparks,b,30);
            shake=.25f;
        }
        yield return Wait(.4f);
        sound.At(lab.transform.TransformPoint(TechLab.Mouth),"hatch",1.6f);
        for(float t=0;t<1;t+=Step*.9f) { lab.hatch=t; yield return null; }
        lab.hatch=1;
        PaintedStage.Burst(lab.smoke,lab.transform.TransformPoint(TechLab.Mouth+Vector3.back*.6f),40);
        sound.Play("roar",1);
        lab.mood=3;
        shake=.5f;
        ui.hud.Shout("紫霧巨核！",new Color(.9f,.5f,1),1.8f);
        yield return Wait(1.2f);
        for(int i=0;i<3;i++) { bots[i].home=new Vector3(i==0?-2.6f:i==1?0:2.6f,0,i==1?5.6f:6.8f); bots[i].Set(Mode.Fixed); }
        BossReady();
        script=null;
    }

    void BossReady()
    {
        stage=Stage.Boss; stageTime=0;
        boss.pos=new(0,0,17.3f); boss.vel=Vector3.zero;
        boss.Set(Mode.Roam);
        boss.cellIn=true; boss.infected=true;
        Say("對準巨核的臉按住左鍵，跟它拔河！別被拖進嘴裡",5);
    }

    IEnumerator Finale()
    {
        stage=Stage.Finale; stageTime=0;
        core.free=true;
        sound.Play("pop");
        ui.hud.Shout("啵！！",new Color(1,.92f,.6f),1.6f);
        ui.hud.Flash(new Color(1,1,1,.5f));
        shake=.8f;
        Vector3 a=core.root.localPosition, b=gulp.Mouth-lab.transform.position, ctl=(a+b)*.5f+Vector3.up*5.5f;
        gulp.Open(1);
        for(float t=0;t<1;t+=Step/1.5f)
        {
            float k=Mathf.SmoothStep(0,1,t);
            core.root.localPosition=(1-k)*(1-k)*a+2*(1-k)*k*ctl+k*k*b;
            core.root.localRotation=Quaternion.Euler(t*540,180+t*200,t*90);
            core.root.localScale=Vector3.one*Mathf.Lerp(1,.32f,k*k);
            yield return null;
        }
        core.root.gameObject.SetActive(false);
        gulp.Chew(1.8f);
        sound.At(gulp.Mouth,"gulp",1.6f,.8f);
        PaintedStage.Burst(lab.smoke,gulp.Mouth,50);
        yield return Wait(1.9f);
        // 吞吞打嗝吐出一顆大金電池，飛進主機嘴裡。
        var star=NewCell(true);
        star.localScale=Vector3.one*2.4f;
        sound.At(gulp.Mouth,"spit",1.6f,.8f);
        a=gulp.Mouth-lab.transform.position; b=TechLab.Mouth+Vector3.forward*.4f; ctl=(a+b)*.5f+Vector3.up*4;
        for(float t=0;t<1;t+=Step/1.2f)
        {
            float k=Mathf.SmoothStep(0,1,t);
            star.localPosition=(1-k)*(1-k)*a+2*(1-k)*k*ctl+k*k*b;
            star.localRotation=Quaternion.Euler(90+t*360,90,0);
            yield return null;
        }
        star.localRotation=Quaternion.Euler(90,180,0);
        lab.clean=1; lab.mood=8;
        PaintedStage.Burst(lab.smoke,lab.transform.TransformPoint(new Vector3(0,4.6f,16.3f)),40);
        for(int i=0;i<3;i++) lab.lit[i]=1;
        lab.party=1;
        foreach(var b2 in bots) { b2.home=b2.pos; b2.Set(Mode.Fixed); }
        sound.Play("fanfare");
        ui.hud.Shout("淨化完成！",new Color(.55f,1,.92f),3);
        Say("主機恢復正常，機器人們在慶祝",4);
        yield return Wait(2.2f);
        lab.mood=9;
        yield return Wait(2.6f);
        ui.hud.dark=true;
        yield return Wait(1.1f);
        ended=true;
        done(true);
    }

    // ---------------------------------------------------------------- every frame
    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => ended;
    bool ILevel.Cleared => stage==Stage.Finale;
    string ILevel.LeaveNote => "離開的話，修好的機器人要重新修";
    void ILevel.Leave() { bool won=stage==Stage.Finale; ended=true; done(won); }
    float ILevel.Runway => .9f;

    void Update()
    {
        var k=Keyboard.current;
        if(k==null || ended) return;
        if(slowFor>0) { slowFor-=Time.unscaledDeltaTime; if(slowFor<=0 && !finalYank) slow=1; }
        float dt=Step;
        stageTime+=dt;
        if(k.rKey.wasPressedThisFrame && stage!=Stage.Finale && stage!=Stage.Gather && script==null || k.rKey.wasPressedThisFrame && stage==Stage.Intro)
        {
            Restart(stage==Stage.Intro?Stage.Push:stage);
            Say("重新開始這一段",2);
        }
        var m=Mouse.current;
        Vector2 look=m!=null?m.delta.ReadValue():Vector2.zero;
        bool hold=m!=null && m.leftButton.isPressed, press=m!=null && m.leftButton.wasPressedThisFrame;
        if(!hold) needRelease=false;
        bool control=stage==Stage.Push||stage==Stage.Duo||stage==Stage.Boss||stage==Stage.Intro&&stageTime>1.6f;
        if(control && knock<=0)
        {
            yaw+=look.x*.11f;
            pitch=Mathf.Clamp(pitch-look.y*.11f,-70,70);
        }
        input=Vector3.zero;
        if(control && knock<=0)
        {
            var d=new Vector3(k.dKey.ReadValue()-k.aKey.ReadValue(),0,k.wKey.ReadValue()-k.sKey.ReadValue());
            input=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(d,1);
        }
        if(stage==Stage.Gather || stage==Stage.Finale) Watch(dt);
        if(control) Control(k,hold,press,dt);
        Move(k,dt);
        Robots(dt);
        Items(dt);
        Look(dt);
        lab.Tick(dt);
        gulp.hungry=held!=null && !held.good?1:0;
        gulp.Tick(dt,lab.transform.TransformPoint(pos));
        core.tension=hooked==boss?tension:0;
        core.progress=boss.progress;
        core.Pose(dt,hooked==boss,hooked==boss?(int)boss.act:0);
        gun.tension=tension; gun.strain=strain;
        foreach(var (a,b) in helpers) gun.Helper(a,b);
        helpers.Clear();
        gun.Tick(dt,look,input.sqrMagnitude>.01f);
        float drag=hooked?Mathf.Clamp01((vel-input*2.6f).magnitude/2.5f)*tension:0;
        dragFx=drag;
        sound.Drone(gun.beam==Beam.Hooked?1:gun.beam==Beam.Seek?.4f:gun.beam==Beam.Carry?.25f:0,tension,strain,drag,hooked&&hooked!=boss?Mathf.Clamp01(hooked.force/26):0,dt);
        Hud(dt);
    }
    readonly List<(Vector3,Vector3)> helpers=new();

    void Watch(float dt)
    {
        // 過場時鏡頭轉向主機。
        Vector3 at=stage==Stage.Finale&&core.free&&core.root.gameObject.activeSelf?core.root.localPosition:stage==Stage.Finale&&stageTime>3.4f&&stageTime<6?gulp.Mouth-lab.transform.position:TechLab.Mouth+Vector3.up*.8f;
        Vector3 d=at-(pos+Vector3.up*1.55f);
        yaw=Mathf.LerpAngle(yaw,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,1-Mathf.Exp(-3*dt));
        pitch=Mathf.LerpAngle(pitch,-Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg,1-Mathf.Exp(-3*dt));
        if(stage==Stage.Gather) pos=Vector3.MoveTowards(pos,new Vector3(0,0,8.2f),dt*2.2f);
    }

    // ---------------------------------------------------------------- the beam
    void Control(Keyboard k,bool hold,bool press,float dt)
    {
        yankCool-=dt; dashCool-=dt; pick-=dt;
        bool space=k.spaceKey.wasPressedThisFrame;
        if(hooked)
        {
            if(!hold) { Let(true); return; }
            Tug(dt,space);
            return;
        }
        if(space && dashCool<=0)
        {
            var d=input.sqrMagnitude>.01f?input.normalized:Quaternion.Euler(0,yaw,0)*Vector3.forward;
            vel=d*10.5f; dash=.17f; dashCool=.75f;
            sound.Play("dash");
        }
        if(held!=null)
        {
            gun.beam=Beam.Carry;
            gun.end=held.t.position;
            if(press && !needRelease) Throw();
            return;
        }
        if(!hold || needRelease) { gun.beam=Beam.None; latch=0; return; }
        if(gun.beam!=Beam.Seek) seekAge=0;
        // 一開就鉤住時只留「鉤住」的聲音
        if(seekAge<.05f && (seekAge+=dt)>=.05f) sound.Play("beam_on");
        gun.beam=Beam.Seek;
        // 找準星附近可以吸的東西：機器人背上的電池、地上的電池、充電座上的好電池、巨核。
        Vector3 from=eye.transform.position, fwd=eye.transform.forward;
        float best=.6f; LabBot bot=null; Item it=null; string why=null; Vector3 thing=Vector3.zero;
        foreach(var b in Targets())
        {
            if(!b.cellIn || !b.infected) continue;
            Vector3 g=b==boss?core.Grip:b.Grip;
            if(!Near(from,fwd,g,b==boss?13:9.5f,b==boss?1.0f:.62f,out float miss) || miss>best) continue;
            if(TechLab.Blocked(lab.transform.InverseTransformPoint(from),lab.transform.InverseTransformPoint(g))) continue;
            best=miss; bot=b; thing=g;
        }
        foreach(var i in items)
        {
            if(i.state!=Loose && i.state!=OnPad) continue;
            if(!Near(from,fwd,i.t.position+Vector3.up*.15f,9,.55f,out float miss) || miss>best) continue;
            best=miss; it=i; bot=null; thing=i.t.position;
        }
        if(it!=null)
        {
            gun.end=thing; latch+=dt;
            if(latch>.22f) { Fly(it,null,false); latch=0; needRelease=true; }
            return;
        }
        latch=0;
        if(!bot) return;
        if(!Latchable(bot,out why))
        {
            gun.end=bot==boss?core.Grip:bot.body.position+Vector3.up*.2f;
            if(pick<=0) { sound.At(gun.end,"deflect",1.2f); PaintedStage.Burst(lab.sparks,gun.end,10); pick=.35f; Say(why,2.2f); }
            return;
        }
        Hook(bot);
    }

    IEnumerable<LabBot> Targets()
    {
        if(stage==Stage.Boss) { if(lab.hatch>.9f) yield return boss; yield break; }
        foreach(var b in bots) if(b.root.gameObject.activeSelf) yield return b;
    }

    static bool Near(Vector3 from,Vector3 fwd,Vector3 p,float range,float radius,out float miss)
    {
        var d=p-from;
        float along=Vector3.Dot(d,fwd);
        miss=(d-fwd*along).magnitude;
        return along>.5f && along<range && miss<radius+along*.03f;
    }

    bool Latchable(LabBot b,out string why)
    {
        why=null;
        if(b==boss) return true;
        if(b.mode==Mode.Off||b.mode==Mode.Fixed||b.mode==Mode.Parked||b.mode==Mode.Gather) { why=""; return false; }
        Vector3 to=pos-b.pos; to.y=0;
        switch(b.kind)
        {
            case Kind.Push:
                if(Vector3.Dot(b.Back,to.normalized)<.2f) { why="磁束打在外殼上了，電池在阿推的背後"; return false; }
                return true;
            case Kind.Spin:
                if(!b.Stunned) { why="轉轉轉太快了，等它轉到頭暈再接"; return false; }
                return true;
            default:
                if(!b.Stunned) { why="衝衝正在發飆，先引它去撞線圈柱"; return false; }
                return true;
        }
    }

    void Hook(LabBot b)
    {
        hooked=b;
        b.Hook();
        if(b==boss) { b.pos=new Vector3(0,0,17.3f); b.vel=Vector3.zero; }
        Vector3 d=b.pos-pos; d.y=0;
        rest=b==boss?Mathf.Max(2.6f,d.magnitude-.6f):Mathf.Clamp(d.magnitude,2.6f,6.5f);
        strain=0; tension=0; sightStrain=0;
        gun.beam=Beam.Hooked;
        act=Act.Run; mad=.2f;
        sound.At(b==boss?core.Grip:b.Grip,"hook",1.3f);
        notch=b.notch;
        if(tutorial<1 && b.kind==Kind.Push) { tutorial=1; Say("鉤住了！往箭頭的方向走，跟牠反方向拉",4); }
        else if(b.kind==Kind.Spin && !spinHint) { spinHint=true; Say("轉轉會繞著你轉圈，往牠跑的反方向斜著拉",4); }
    }
    int tutorial; bool spinHint, surgeHint, tiredHint;

    /// 放開磁束。escape 為 true 時機器人會趁機逃開。
    void Let(bool escape)
    {
        if(!hooked) return;
        if(escape && hooked!=boss) hooked.Set(Mode.Escape);
        if(hooked==boss) boss.Set(Mode.Roam);
        hooked=null;
        tension=strain=0;
        gun.beam=Beam.None;
    }

    void Tug(float dt,bool yank)
    {
        var b=hooked;
        bool isBoss=b==boss;
        Vector3 n=b.pos-pos; n.y=0; n.Normalize();
        b.swing=isBoss&&b.notch>=1?1.15f:0;
        b.Drive(n,dt,isBoss);
        bool team=isBoss && b.notch>=2;
        if(team) foreach(var r in bots) helpers.Add((r.root.TransformPoint(new Vector3(0,1.15f,.3f)),core.Grip));
        float strength=PlayerForce*(team?1.45f:1);
        // 兩個質點用一條有彈性的磁束連著，分四小步積分。
        float T=0;
        for(int s=0;s<4;s++)
        {
            float h=dt/4;
            Vector3 d=b.pos-pos; d.y=0; float len=d.magnitude; Vector3 u=d/Mathf.Max(len,.01f);
            float rel=Vector3.Dot(b.vel-vel,u);
            T=Mathf.Max(0,K*(len-rest)+C*rel);
            vel+=(input*strength+u*T-vel*PlayerDrag)*h;
            b.vel+=(b.heading*b.force-u*T-b.vel*BotDrag)*h;
            pos+=vel*h;
            b.pos+=b.vel*h;
            if(lab.Collide(ref pos,.35f)>=0) vel*=.6f;
            if(isBoss) { b.pos.x=Mathf.Clamp(b.pos.x,-1.3f,1.3f); b.pos.z=Mathf.Clamp(b.pos.z,16.6f,21); if(b.pos.z<=16.6f && b.vel.z<0) b.vel.z=0; }
            else if(lab.Collide(ref b.pos,b.radius)>=0) b.vel*=.5f;
            Vector3 gap=b.pos-pos; gap.y=0;
            if(!isBoss && gap.magnitude<b.radius+.4f) { pos=b.pos-gap.normalized*(b.radius+.4f); lab.Collide(ref pos,.35f); }
        }
        // 反方向橫拉有槓桿加成，跟著牠跑則白費力氣。
        Vector3 ut=b.heading-n*Vector3.Dot(b.heading,n);
        float brace=input.sqrMagnitude>.01f&&ut.sqrMagnitude>.01f?-(isBoss?4.5f:9)*ut.magnitude*Vector3.Dot(input,ut.normalized):0;
        yankSpike=Mathf.MoveTowards(yankSpike,0,dt*28);
        // 暴衝時還硬拉，磁束承受兩邊的力，最容易斷。
        float fight=b.act==Act.Surge?7*Mathf.Max(0,Vector3.Dot(input,-n)-.3f)/.7f:0;
        teff=T+brace+yankSpike+fight;
        bool tired=b.act==Act.Tired;
        float lo=tired?4:Low;
        tension=Mathf.Clamp01(teff/(isBoss?29.7f:25.7f));
        // 看歪、被柱子擋住都會讓磁束吃力。
        Vector3 grip=isBoss?core.Grip:b.Grip;
        float off=Vector3.Angle(eye.transform.forward,grip-eye.transform.position);
        bool blocked=TechLab.Blocked(pos,b.pos);
        float extra=(off>55?.9f:0)+(blocked?1.8f:0);
        float red=isBoss?Red+3:Red;
        // 暴衝時還往後拉（斜著拉也算），撐不過一次暴衝就會斷。
        float stubborn=!isBoss&&b.act==Act.Surge?1.7f*Mathf.Clamp01((Vector3.Dot(input,-n)-.3f)/.3f):0;
        float load=Mathf.Max(teff>red?(teff-red)/4+1.1f:0,stubborn);
        if(load>0) strain+=load*dt;
        else strain=Mathf.Max(0,strain-.5f*dt);
        strain+=extra*dt;
        if(!finalYank)
        {
            if(teff<lo) b.progress=Mathf.Max(b.notch/3f,b.progress-.05f*dt);
            else b.progress+=Mathf.Clamp01((teff-lo)/(Red-lo))*.24f*(tired?1.8f:1)*(hot?1.1f:1)*(isBoss?.30f:1)*dt;
        }
        bool surging=!isBoss && b.act==Act.Surge;
        if(yank && yankCool<=0)
        {
            yankCool=.7f;
            vel-=n*5;
            if(!finalYank) sound.Play("yank");
            gun.Kick(1.4f);
            if(tired) { b.progress+=isBoss?.05f:.11f; ui.hud.Shout("猛拽！",new Color(1,.9f,.4f),.6f); PaintedStage.Burst(lab.sparks,grip,16); }
            else { yankSpike=9; b.progress+=.02f; }
            if(finalYank) { Pop(b); return; }
        }
        if(isBoss && b.notch>=2 && b.progress>=.97f && !finalYank)
        {
            finalYank=true; b.progress=.97f; slow=.3f;
            ui.hud.Shout("最後一拽！按空白鍵",new Color(1,.9f,.4f),2.5f);
        }
        if(finalYank) { strain=0; b.act=Act.Surge; }
        // 暴衝中電池卡得死緊，要等牠衝完才會鬆出下一段。
        if(surging) b.progress=Mathf.Min(b.progress,(b.notch+1)/3f-.001f);
        while(b.notch<3 && b.progress>=(b.notch+1)/3f)
        {
            b.notch++;
            if(b.notch==3 && isBoss) { b.notch=2; b.progress=.97f; break; }
            if(b.notch==3) { Pop(b); return; }
            Clink(b,grip);
        }
        if(strain>=1) { Snap(blocked?"被線圈柱擋住，磁束斷了":off>55?"視線離開太久，磁束斷了":"張力太大，磁束斷了！牠暴衝時要放鬆",grip); return; }
        // 被拖進主機嘴裡就會被咬一口彈開。
        if(isBoss && pos.z>13.3f) { Bite(); return; }
        Vector3 lean=input.sqrMagnitude>.01f?input:Vector3.zero;
        Vector3 ideal=b.act==Act.Surge?n:-(n*.7f+ut.normalized*.7f*(ut.sqrMagnitude>.01f?1:0)).normalized;
        Vector3 local=Quaternion.Euler(0,-yaw,0)*ideal;
        pullAngle=Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg;
        pullGood=Mathf.Clamp01(Vector3.Dot(lean,ideal)*1.2f);
        verb=finalYank?"空白鍵！":tired?"猛拽！":b.act==Act.Surge||b.act==Act.Warn?"放鬆":"拉！";
        if(b.act==Act.Warn && !surgeHint) { surgeHint=true; Say("牠要暴衝了！先放鬆，別讓光束變紅",3.5f); }
        if(tired && !tiredHint) { tiredHint=true; Say("牠在喘氣！趁現在按空白鍵猛拽",3.5f); }
        gun.end=grip;
        shake=Mathf.Max(shake,b.act==Act.Surge?.12f*tension:.03f*tension);
        Mood(b,grip,dt);
    }

    /// 暴衝前上緊發條、衝出去、喘氣，都先聽得到再看得到。
    void Mood(LabBot b,Vector3 grip,float dt)
    {
        if(mad>0 && (mad-=dt)<=0) sound.At(grip,b==boss?"roar":"bot_mad",1.2f);
        if(act!=b.act && !finalYank)
        {
            if(b.act==Act.Warn) sound.At(grip,"surge_warn",1.4f);
            if(b.act==Act.Surge) { sound.At(grip,"surge",1.4f); if(b==boss) sound.At(grip,"roar"); }
            if(b.act==Act.Tired) pant=0;
        }
        act=b.act;
        if(act==Act.Tired && (pant-=dt)<=0) { pant=.85f; sound.At(grip,"bot_tired",1.4f); }
    }
    Act act; float pant, mad, seekAge;

    void Clink(LabBot b,Vector3 grip)
    {
        b.Stagger(.55f);
        sound.At(grip,b.notch==1?"notch_1":"notch_2",1.4f);
        PaintedStage.Burst(lab.sparks,grip,24);
        gun.Kick(2);
        shake=.3f;
        ui.hud.Shout(b.notch==1?"喀！":"喀喀！",new Color(1,.86f,.42f),.6f);
        slow=.45f; slowFor=.12f;
    }

    void Snap(string why,Vector3 grip)
    {
        var b=hooked;
        Vector3 n=b.pos-pos; n.y=0; n.Normalize();
        Let(true);
        gun.Snap();
        vel-=n*4.5f;
        shake=.45f;
        sound.Play("snap");
        PaintedStage.Burst(lab.sparks,grip,30);
        ui.hud.Flash(new Color(1,.25f,.2f,.35f));
        Say(why,3.2f);
        snaps++;
    }
    internal int snaps, hits;

    void Bite()
    {
        Let(false);
        gun.Snap();
        sound.Play("chomp");
        ui.hud.Shout("喀嚓！",new Color(.9f,.5f,1),1);
        ui.hud.Flash(new Color(.6f,.2f,.9f,.4f));
        vel=new Vector3(0,0,-11);
        knock=.5f; shake=.6f; bites++;
        Say("被拖得太近，被咬了一口！要往後拉，別讓它把你拖過去",3.5f);
    }
    internal int bites;

    /// 啵！電池拔出來，飛到槍口。
    void Pop(LabBot b)
    {
        finalYank=false;
        slow=1;
        if(b==boss)
        {
            hooked=null; gun.beam=Beam.None; tension=strain=0;
            vel=Vector3.back*6;
            script=StartCoroutine(Finale());
            return;
        }
        var grip=b.Grip;
        hooked=null;
        tension=strain=0;
        b.cellIn=false;
        b.Set(Mode.Off);
        b.vel=Vector3.zero;
        var it=new Item{t=b.cell,good=false};
        b.cell=null;
        it.t.SetParent(transform,true);
        items.Add(it);
        Fly(it,null,false);
        needRelease=true;
        Vector3 n=b.pos-pos; n.y=0; n.Normalize();
        vel-=n*6;
        sound.At(grip,"pop",1.4f);
        PaintedStage.Burst(lab.smoke,grip,26);
        PaintedStage.Burst(lab.stars,grip,18);
        gun.Kick(3);
        shake=.5f;
        slow=.3f; slowFor=.22f;
        ui.hud.Shout("啵！",new Color(1,.86f,.42f),1.0f);
        gun.beam=Beam.Carry;
        if(b.kind==Kind.Spin) spinPopped=true;
        if(tutorial<2) { tutorial=2; Say("拔出來了！對準回收機吞吞，按左鍵把紫電池丟給它",5); }
    }

    // ---------------------------------------------------------------- batteries in hand, in the air and on the floor
    void Fly(Item it,LabBot target,bool toGulp)
    {
        it.state=Flying; it.a=it.t.localPosition; it.time=0; it.target=target; it.toGulp=toGulp;
        if(target==null && !toGulp) { it.dur=.28f; it.b=Vector3.zero; held=it; return; }
        it.b=toGulp?gulp.Mouth-lab.transform.position:target.Grip-lab.transform.position;
        it.ctl=(it.a+it.b)*.5f+Vector3.up*(1+.08f*(it.b-it.a).magnitude);
        it.dur=.25f+(it.b-it.a).magnitude/15;
    }

    void Throw()
    {
        var it=held;
        held=null;
        Vector3 from=eye.transform.position, fwd=eye.transform.forward;
        it.t.SetParent(transform,true);
        it.a=it.t.localPosition;
        sound.Play("throw");
        gun.Kick(1.5f);
        if(!it.good && Near(from,fwd,gulp.Mouth,16,2.2f,out _)) { Fly(it,null,true); return; }
        if(it.good)
        {
            LabBot best=null; float miss=1.6f;
            foreach(var b in bots) if(b.mode==Mode.Off && b.root.gameObject.activeSelf && Near(from,fwd,b.Grip,14,1.6f,out float m) && m<miss) { miss=m; best=b; }
            if(best) { Fly(it,best,false); return; }
        }
        // 沒對準就照拋物線丟出去，落地後可以再吸回來。
        it.state=Loose; it.vel=fwd*10+Vector3.up*2.2f;
        if(tutorial==2 && !it.good) Say("沒丟中，地上的電池可以再吸回來",3);
    }

    void DropHeld(bool knocked)
    {
        if(held==null) return;
        var it=held; held=null;
        it.t.SetParent(transform,true);
        it.state=Loose; it.vel=(knocked?Vector3.up*3:Vector3.up)+UnityEngine.Random.insideUnitSphere*1.5f;
        it.a=it.t.localPosition;
    }

    void Items(float dt)
    {
        var tm=Time.time;
        for(int i=items.Count-1;i>=0;i--)
        {
            var it=items[i];
            if(it.state==Gone) { if(it.t) Destroy(it.t.gameObject); items.RemoveAt(i); continue; }
            var t=it.t;
            if(it.state==Flying)
            {
                it.time+=dt/it.dur;
                float k=Mathf.SmoothStep(0,1,Mathf.Clamp01(it.time));
                if(held==it)
                {
                    var goal=transform.InverseTransformPoint(gun.muzzle.position+eye.transform.forward*.16f);
                    t.localPosition=Vector3.Lerp(it.a,goal,k);
                    if(it.time>=1) { it.state=Held; sound.Play("catch"); }
                    continue;
                }
                t.localPosition=(1-k)*(1-k)*it.a+2*(1-k)*k*it.ctl+k*k*it.b;
                t.localRotation=Quaternion.Euler(it.time*720,90,0);
                if(it.toGulp) gulp.Open(Mathf.Clamp01(it.time*2));
                if(it.time<1) continue;
                if(it.toGulp) { Eat(it); continue; }
                if(it.target) { Install(it); continue; }
                if((it.b-TechLab.PadTop).sqrMagnitude<.01f) { it.state=OnPad; t.localPosition=TechLab.PadTop; }
                else { it.state=Loose; it.vel=Vector3.zero; }
                sound.At(t.position,"cell_drop",1.2f);
                continue;
            }
            if(it.state==Held)
            {
                t.position=Vector3.Lerp(t.position,gun.muzzle.position+eye.transform.forward*.16f+eye.transform.up*.01f*Mathf.Sin(tm*9),1-Mathf.Exp(-30*dt));
                t.rotation=Quaternion.LookRotation(eye.transform.forward,-eye.transform.right)*Quaternion.Euler(-90,0,0)*Quaternion.Euler(0,tm*40,0);
                t.localScale=Vector3.one*.55f;
                continue;
            }
            t.localScale=Vector3.Lerp(t.localScale,Vector3.one,1-Mathf.Exp(-8*dt));
            if(it.state==OnPad)
            {
                t.localPosition=TechLab.PadTop+Vector3.up*(.06f+.04f*Mathf.Sin(tm*2.5f));
                t.localRotation=Quaternion.Euler(0,tm*60,0);
                continue;
            }
            // 地上的電池會彈跳、滾動，最後停住。
            var p=t.localPosition;
            it.vel+=Vector3.down*14*dt;
            p+=it.vel*dt;
            if(p.y<.17f) { p.y=.17f; if(it.vel.y<-1.5f) sound.At(t.position,"cell_drop",Mathf.Clamp(-it.vel.y*.18f,.3f,1.2f)); it.vel.y=-it.vel.y*.35f; it.vel.x*=.85f; it.vel.z*=.85f; }
            if(lab.Collide(ref p,.18f)>=0) it.vel=new Vector3(-it.vel.x*.4f,it.vel.y,-it.vel.z*.4f);
            t.localPosition=p;
            t.localRotation=Quaternion.Euler(0,0,90)*Quaternion.Euler(0,p.x*80+p.z*60,0);
        }
    }

    void Eat(Item it)
    {
        it.state=Gone;
        gulp.Chew(1.1f);
        sound.At(gulp.Mouth,"gulp",1.4f);
        PaintedStage.Burst(lab.smoke,gulp.Mouth,20);
        StartCoroutine(Spit());
    }

    IEnumerator Spit()
    {
        yield return Wait(1.15f);
        var c=NewCell(true);
        c.localPosition=gulp.Mouth-lab.transform.position;
        var it=new Item{t=c,good=true};
        items.Add(it);
        bool full=items.Exists(x=>x!=it && x.state==OnPad);
        it.state=Flying; it.a=c.localPosition; it.time=0;
        it.b=full?TechLab.PadTop+new Vector3(-1.6f,-.75f,.2f):TechLab.PadTop;
        it.ctl=(it.a+it.b)*.5f+Vector3.up*2.2f; it.dur=.8f;
        sound.At(gulp.Mouth,"spit",1.4f);
        if(tutorial==2) { tutorial=3; Say("吞吞把好電池吐到充電座上了，按住左鍵吸過來",5); }
    }

    void Install(Item it)
    {
        var b=it.target;
        it.state=Gone;
        items.Remove(it);
        if(b.mode!=Mode.Off) { it.state=Loose; items.Add(it); it.vel=Vector3.up*2; return; }
        b.Plug(it.t,true);
        b.Set(Mode.Fixed);
        int i=(int)b.kind;
        b.home=new[]{new Vector3(-5.4f,0,8.4f),new Vector3(5.2f,0,8.6f),new Vector3(-1.4f,0,3.2f)}[i];
        lab.lit[i]=1;
        sound.Play("fixed");
        PaintedStage.Burst(lab.stars,b.Grip+Vector3.up*.5f,30);
        ui.hud.Shout(b.title+"修好了！",new Color(.55f,1,.92f),1.6f);
        b.Show(9,2.5f);
        if(tutorial==3) tutorial=4;
        if(stage==Stage.Push) script=StartCoroutine(Duo(false));
        else if(stage==Stage.Duo && bots[1].mode==Mode.Fixed && bots[2].mode==Mode.Fixed) script=StartCoroutine(Gather());
    }

    // ---------------------------------------------------------------- moving the player and the robots
    void Move(Keyboard k,float dt)
    {
        knock-=dt; dash-=dt;
        if(hooked) return;
        if(dash>0) { }
        else if(knock>0) vel=Vector3.MoveTowards(vel,Vector3.zero,dt*12);
        else vel=Vector3.MoveTowards(vel,input*4.6f,dt*(input.sqrMagnitude>.01f?26:20));
        pos+=vel*dt;
        lab.Collide(ref pos,.35f);
        foreach(var b in bots)
        {
            if(!b.root.gameObject.activeSelf) continue;
            Vector3 gap=b.pos-pos; gap.y=0;
            if(gap.magnitude<b.radius+.38f && gap.magnitude>.01f) { pos=b.pos-gap.normalized*(b.radius+.38f); lab.Collide(ref pos,.35f); }
        }
    }

    void Robots(float dt)
    {
        if(stage==Stage.Duo && spinPopped && !ramOut) StartCoroutine(Ram());
        if(stage==Stage.Duo && !ramOut && stageTime>40) StartCoroutine(Ram());
        foreach(var b in bots)
        {
            if(!b.root.gameObject.activeSelf) continue;
            int pillar=-1;
            if(b!=hooked && b.Wander(pos,dt,out pillar)) Hit(b);
            else if(b!=hooked && pillar>=0)
            {
                if(pillar<4) { lab.Zap(pillar); sound.At(b.Grip,"zap",1.2f); ui.hud.Shout("撞柱！",new Color(1,.86f,.42f),.8f); Say("衝衝撞暈了！趁現在繞到後面鉤住電池",3.5f); }
                sound.At(b.Grip,"crash",1.3f);
                PaintedStage.Burst(lab.stars,b.Grip+Vector3.up*.6f,20);
            }
            if(b.mode==Mode.Notice && b.modeTime<dt*1.5f) sound.At(b.Grip,"rev",1.3f);
            if(b.mode==Mode.Dizzy && b.modeTime<dt*1.5f) sound.At(b.Grip,"bot_dizzy",1.3f);
            if(b.bump) { b.bump=false; if(Random.value<.5f) sound.At(b.Grip,"bot_bump"); }
            b.Pose(dt,b==hooked?tension:0);
        }
    }
    float hitCool;
    void Hit(LabBot b)
    {
        if(hitCool>Time.time) return;
        hitCool=Time.time+.7f;
        // 被撞只會被撞飛、手上的電池掉下來，不會失敗。
        Vector3 d=pos-b.pos; d.y=0; d.Normalize();
        Vector3 push=b.kind==Kind.Ram?b.heading*8+d*3:d*4.5f;
        vel=push; knock=b.kind==Kind.Ram?.55f:.25f;
        shake=b.kind==Kind.Ram?.7f:.3f;
        sound.Play(b.kind==Kind.Ram?"hit_big":"hit");
        if(b.kind==Kind.Ram)
        {
            ui.hud.Flash(new Color(1,.4f,.3f,.35f)); hits++;
            DropHeld(true);
            Say("被衝衝撞飛了！手上的電池掉在地上，再吸回來就好",3.5f);
        }
    }

    void Look(float dt)
    {
        if(hooked && stage!=Stage.Finale)
        {
            // 磁束會把視線往目標拉。
            Vector3 g=(hooked==boss?core.Grip:hooked.Grip)-eye.transform.position;
            g=lab.transform.InverseTransformDirection(g);
            yaw=Mathf.LerpAngle(yaw,Mathf.Atan2(g.x,g.z)*Mathf.Rad2Deg,1-Mathf.Exp(-2.2f*dt*(.5f+tension)));
            pitch=Mathf.LerpAngle(pitch,-Mathf.Atan2(g.y,new Vector2(g.x,g.z).magnitude)*Mathf.Rad2Deg,1-Mathf.Exp(-1.6f*dt));
        }
        shake=Mathf.MoveTowards(shake,0,dt*1.6f);
        float tm=Time.time, speed=new Vector2(vel.x,vel.z).magnitude;
        stride+=speed*dt*2.1f;
        if((int)(stride/Mathf.PI)!=lastStride) { lastStride=(int)(stride/Mathf.PI); if(speed>.5f) sound.Play("step"); }
        float bob=Mathf.Sin(stride*2)*.025f*Mathf.Clamp01(speed/3);
        Vector3 local=Quaternion.Euler(0,-yaw,0)*vel;
        roll=Mathf.Lerp(roll,hooked?-local.x*2.5f:-local.x*.6f,1-Mathf.Exp(-6*dt));
        Vector3 jolt=new Vector3(Mathf.PerlinNoise(tm*24,1)-.5f,Mathf.PerlinNoise(tm*24,2)-.5f,0)*shake*.22f;
        eye.transform.localPosition=pos+Vector3.up*(1.55f+bob)+eye.transform.localRotation*jolt;
        eye.transform.localRotation=Quaternion.Euler(pitch+jolt.y*12,yaw+jolt.x*12,roll);
        fov=Mathf.Lerp(fov,66-6*tension+(dash>0?6:0),1-Mathf.Exp(-6*dt));
        eye.fieldOfView=fov;
    }
    float stride, roll; int lastStride;

    // ---------------------------------------------------------------- what to say
    void Say(string text,float seconds) { if(string.IsNullOrEmpty(text)) return; warn=text; tipLock=seconds; }

    void Hud(float dt)
    {
        tipLock-=dt;
        string t=tipLock>0?warn:Hint();
        ui.hud.Say(t);
        int[] state=new int[3];
        for(int i=0;i<3;i++) state[i]=bots[i].mode==Mode.Fixed||bots[i].mode==Mode.Gather||!bots[i].infected?2:bots[i].mode==Mode.Off?1:0;
        int active=stage==Stage.Push?0:stage==Stage.Duo?(bots[1].mode!=Mode.Fixed?1:2):-1;
        var h=hooked;
        bool aim=gun.beam==Beam.Seek && latch>0;
        ui.Show(state,active,h!=null,h?h.progress:0,h?h.notch:0,pullAngle,pullGood,h?verb:"",held==null?0:held.good?2:1,aim,dt);
    }

    string Hint()
    {
        if(stage==Stage.Intro||stage==Stage.Gather||stage==Stage.Finale) return "";
        if(hooked) return "";
        if(held!=null) return held.good?"對準停機的機器人按左鍵，把好電池裝回去":"對準吞吞按左鍵，把紫電池丟進它嘴裡";
        if(items.Exists(i=>i.state==OnPad)) return "充電座上有好電池，對準它按住左鍵吸過來";
        if(items.Exists(i=>i.state==Loose)) return "地上有電池，對準它按住左鍵吸回來";
        if(stage==Stage.Boss) return lab.hatch>.9f?"對準巨核的臉按住左鍵":"";
        foreach(var b in bots)
        {
            if(!b.root.gameObject.activeSelf || b.mode==Mode.Fixed) continue;
            if(b.mode==Mode.Off) return "去充電座拿好電池";
            if(b.kind==Kind.Push) return "繞到阿推背後，對準紫電池按住左鍵";
        }
        if(stage==Stage.Duo)
        {
            var s=bots[1]; var r=bots[2];
            if(s.mode==Mode.Dizzy) return "轉轉頭暈了！快鉤住它頭頂後面的紫電池";
            if(r.root.gameObject.activeSelf && r.mode==Mode.Stunned) return "衝衝撞暈了！繞到背後鉤住電池";
            if(r.root.gameObject.activeSelf && r.mode!=Mode.Fixed && r.mode!=Mode.Off) return "站在線圈柱前面引衝衝過來，牠衝的時候往旁邊閃（空白鍵）";
            if(s.mode!=Mode.Fixed && s.mode!=Mode.Off) return "轉轉轉太快接不上，等它轉到頭暈";
        }
        return "";
    }
}
}
