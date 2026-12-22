using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using C=MingChuan.Level09_Network.FiberCourse;

namespace MingChuan.Level09_Network
{
/// 09 CC 資訊網路大樓《光纖衝浪：三道突圍》。小熊踩著衝浪板沿三條光纖自動往前衝：
/// A/D 切道、空白鍵跳過封包與斷軌、左鍵或 Shift 切換青／橘相位穿過同色閘門，最後撞穿紫霧防火牆核心。
public sealed class FiberSurfGame : MonoBehaviour, ILevel
{
    enum Phase { Intro, Ride, Down, Finale }
    const float Gravity=22, JumpSpeed=8.2f, BoostAdd=7, MaxShield=4;

    Action<bool> done;
    FiberWorld world;
    FiberRider rider;
    FiberHud ui;
    FiberSounds sound;
    Camera eye;
    List<Mark> marks;
    Phase phase;
    float z, prevZ, x, xVel, y, vy, speed, boost, invuln, jumpBuffer, coyote, slow=1, slowFor, shake, fovKick, stageTime, tipLock, sideLean;
    int lane, color, shields=4, checkpoint, section, bits, streak;
    bool grounded=true, ended, hot, wet, doorSaid, opening;
    string tip="";
    Vector3 camPos, camLook;
    float camRoll, fov=62;
    internal int hits, falls, wrong, passes, smashed, rings, downs, coreTries;
    Coroutine script;

    public void Begin(Action<bool> finish)
    {
        done=finish;
        transform.position=new(-3000,300,0);
        marks=C.Build();
        world=gameObject.AddComponent<FiberWorld>();
        world.Build(marks);
        eye=world.view;
        rider=new GameObject("Rider").AddComponent<FiberRider>();
        rider.Build(world);
        sound=new GameObject("Sounds").AddComponent<FiberSounds>();
        sound.transform.SetParent(transform,false);
        sound.Build(eye.transform);
        ui=new GameObject("Fiber HUD",typeof(RectTransform)).AddComponent<FiberHud>();
        ui.transform.SetParent(transform,false);
        ui.Build();
        var w=WeatherRuleHub.Instance;
        hot=w && w.Latest!=null && w.Latest.temperature>=w.hotThreshold;
        wet=(w?.Latest?.weather ?? "").Contains("雨");
        ui.Badge(hot?"高溫：光纖超頻，加速粒子 +20%":wet?"雨天：隧道外飄著數位雨絲":"");
        Cursor.lockState=CursorLockMode.Locked;
        Cursor.visible=false;
        Respawn(0,true);
    }

    // ---------------------------------------------------------------- starting and restarting
    void Respawn(int cp,bool intro,bool keepShields=false)
    {
        if(script!=null) StopCoroutine(script);
        script=null;
        checkpoint=cp;
        opening=intro;
        z=prevZ=C.Starts[cp]+(cp==0?0:1);
        lane=0; x=xVel=0; y=vy=0; grounded=true; boost=invuln=jumpBuffer=0; slow=1; slowFor=0;
        if(!keepShields) shields=4;
        color=0; rider.Phase(0); rider.barrel=1;
        streak=0;
        speed=intro?0:C.Speeds[cp]*.55f;
        world.coreColor=cp==4 && coreTries%2==1?1:0;
        world.Reset(z);
        world.door=z>=C.DoorZ-40?1:0;
        doorSaid=z>=C.DoorZ-40;
        section=C.Section(z);
        rider.Pose(new(x,y,z),0,0,true,0,0,false,0);
        rider.Clear();
        ui.hud.dark=false;
        SnapCamera();
        phase=Phase.Intro;
        script=StartCoroutine(intro?Intro():Again());
    }

    IEnumerator Wait(float s) { for(float t=0;t<s;t+=Step) yield return null; }
    float Step => Mathf.Min(Time.deltaTime,.05f)*slow;

    IEnumerator Intro()
    {
        stageTime=0;
        ui.hud.Shout("光纖衝浪",new Color(.55f,1,1),2.2f);
        sound.Play("roar",.35f);
        yield return Wait(1.6f);
        ui.hud.Shout("三道突圍",new Color(1,.75f,.35f),1.4f);
        yield return Wait(1.2f);
        for(int i=3;i>0;i--) { ui.Pop(i.ToString(),Color.white,.7f); sound.Play("beep"); yield return Wait(.6f); }
        Go("出發！");
    }

    IEnumerator Again()
    {
        stageTime=0;
        ui.Pop(C.Names[checkpoint]+"　重新連線",new Color(.6f,1,1),1.1f);
        sound.Play("beep");
        yield return Wait(.9f);
        Go("GO！");
    }

    void Go(string word)
    {
        ui.Pop(word,new Color(1,.9f,.45f),.8f);
        sound.Play("go");
        fovKick=1; world.kick=1;
        phase=Phase.Ride; stageTime=0;
        if(checkpoint==4) Say(world.coreColor==0?"核心外面是青色屏障，最後要切成青色撞進去":"核心外面是橘色屏障，最後要切成橘色撞進去",4);
        script=null;
    }

    // ---------------------------------------------------------------- every frame
    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => ended;
    bool ILevel.Cleared => phase==Phase.Finale;
    string ILevel.LeaveNote => "離開的話，下次要從起點重新出發";
    void ILevel.Leave() { bool won=phase==Phase.Finale; ended=true; done(won); }
    float ILevel.Runway => .9f;

    void Update()
    {
        var k=Keyboard.current;
        if(k==null || ended) return;
        if(slowFor>0) { slowFor-=Time.unscaledDeltaTime; if(slowFor<=0) slow=1; }
        float dt=Step;
        stageTime+=dt;
        var m=Mouse.current;
        if(k.rKey.wasPressedThisFrame && (phase==Phase.Ride || phase==Phase.Intro && stageTime>1.2f)) { Respawn(checkpoint,false); Say("從檢查點重新開始",2); }
        if(phase==Phase.Ride)
        {
            if(k.aKey.wasPressedThisFrame||k.leftArrowKey.wasPressedThisFrame) Steer(-1);
            if(k.dKey.wasPressedThisFrame||k.rightArrowKey.wasPressedThisFrame) Steer(1);
            if(k.spaceKey.wasPressedThisFrame||k.wKey.wasPressedThisFrame||k.upArrowKey.wasPressedThisFrame) jumpBuffer=.15f;
            if(m!=null && m.leftButton.wasPressedThisFrame || k.leftShiftKey.wasPressedThisFrame || k.rightShiftKey.wasPressedThisFrame) Toggle();
            Ride(dt);
        }
        else if(phase==Phase.Finale) Coast(dt);
        else if(phase==Phase.Down) { z+=speed*dt; speed=Mathf.MoveTowards(speed,0,dt*20); }
        world.Tick(dt,z,new(x,y,z),section);
        rider.Pose(new(x,y,z),xVel,vy,grounded,speed,invuln,phase==Phase.Finale && stageTime>2.2f,dt);
        Look(dt);
        sound.Ride(speed,grounded,phase==Phase.Ride||phase==Phase.Finale&&speed>1,dt);
        var lines=world.lines.emission; lines.rateOverTime=phase==Phase.Ride?Mathf.Max(0,speed-10)*(hot?7.2f:6)+boost*60:0;
        var rain=world.rain.emission; rain.rateOverTime=wet && section!=2 && section!=0 && phase!=Phase.Finale?120:0;
        Hud(dt);
    }

    void Steer(int d)
    {
        int to=Mathf.Clamp(lane+d,-1,1);
        if(to==lane) { sound.Play("land",.3f); return; }
        lane=to;
        sound.Play("swish",.7f,1+.1f*d);
    }

    void Toggle()
    {
        color=1-color;
        rider.Phase(color);
        sound.Play("phase",.8f,color==0?1:.85f);
        PaintedStage.Burst(world.data,transform.TransformPoint(new Vector3(x,y+.6f,z)),16);
    }

    void Ride(float dt)
    {
        float target=C.Speed(z)+(boost>0?BoostAdd:0);
        speed=Mathf.MoveTowards(speed,target,dt*(speed<target?(stageTime<2?14:9):16));
        boost-=dt; invuln-=dt; jumpBuffer-=dt; coyote-=dt;
        prevZ=z;
        z+=speed*dt;
        float goal=lane*C.Lane, nx=Mathf.Lerp(x,goal,1-Mathf.Exp(-16*dt));
        xVel=(nx-x)/Mathf.Max(dt,1e-4f); x=nx;
        bool support=Supported();
        if(grounded)
        {
            if(!support) { grounded=false; coyote=.08f; }
            else y=0;
        }
        if(jumpBuffer>0 && (grounded||coyote>0))
        {
            grounded=false; coyote=0; jumpBuffer=0; vy=JumpSpeed;
            sound.Play("jump",.7f); rider.Bounce(.5f);
        }
        if(!grounded)
        {
            vy-=Gravity*dt; y+=vy*dt;
            if(vy<0 && y<=0 && y>-.45f && support) { y=0; vy=0; grounded=true; sound.Play("land",.5f); rider.Bounce(-.4f); }
            else if(y<-1.25f) Fall();
        }
        Sections();
        Collide();
        if(z>=C.CoreZ-3.6f) Core();
    }

    bool Supported()
    {
        int near=Mathf.Clamp(Mathf.RoundToInt(x/C.Lane),-1,1);
        if(Mathf.Abs(x-near*C.Lane)>1.3f) return false;
        return !C.OverGap(marks,near,z);
    }

    void Fall()
    {
        y=-1.25f; vy=11.5f; falls++;
        sound.Play("boing",.9f);
        Damage("掉進斷軌！被彈回來了",false);
    }

    void Sections()
    {
        int s=C.Section(z);
        if(s!=section)
        {
            section=s;
            if(s>checkpoint) checkpoint=s;
            ui.hud.Shout(C.Names[s],s==2?new Color(1,.8f,.45f):s==3?new Color(1,.55f,.85f):new Color(.55f,1,1),1.2f);
            if(s==1||s==3) { fovKick=1; world.kick=1; sound.Play("pass",.8f); }
            if(s==4) Say(world.coreColor==0?"核心外面是青色屏障，最後要切成青色撞進去":"核心外面是橘色屏障，最後要切成橘色撞進去",4.5f);
        }
        if(!doorSaid && z>C.DoorZ-48) { doorSaid=true; sound.At(transform.TransformPoint(new Vector3(0,2,C.DoorZ)),"door",1.2f); }
        if(z>C.DoorZ-48) world.door=Mathf.MoveTowards(world.door,1,Time.deltaTime*.9f);
    }

    // ---------------------------------------------------------------- hitting things
    void Collide()
    {
        foreach(var m in marks)
        {
            if(m.z>z+3) break;
            if(m.done) continue;
            switch(m.kind)
            {
                case Thing.Tip:
                    if(z>=m.z) { m.done=true; Say(m.text,3.6f); }
                    break;
                case Thing.Crate:
                case Thing.Wall:
                {
                    float half=m.kind==Thing.Crate?.38f:.42f;
                    if(z-.35f>m.z+half) { m.done=true; break; }
                    if(z+.35f<m.z-half || Mathf.Abs(x-m.X)>1.2f) break;
                    if(m.kind==Thing.Crate && y>=.66f) break;
                    m.done=true;
                    if(m.kind==Thing.Crate && boost>0) { Smash(m,"撞飛！"); break; }
                    if(invuln>0) { world.Smash(m,speed); sound.At(Here(m),"smash",.7f); break; }
                    world.Smash(m,speed);
                    sound.At(Here(m),m.kind==Thing.Wall?"crash":"smash");
                    Damage(m.kind==Thing.Wall?"撞上防火牆！高牆要換道":"撞到紫霧封包！跳過去或換道",true);
                    break;
                }
                case Thing.Gate:
                    if(z<m.z) break;
                    m.done=true;
                    if(m.color==color)
                    {
                        passes++; world.Pass(m);
                        boost=1.6f; fovKick=1; world.kick=1;
                        sound.Play("pass");
                        ui.Pop("相位穿透！",FiberWorld.Phase(color)*.8f+Color.white*.2f,.8f);
                        shake=Mathf.Max(shake,.15f);
                    }
                    else
                    {
                        wrong++; world.Smash(m,speed);
                        sound.Play("wrong");
                        Damage(m.color==0?"顏色不對！青色閘門要切成青色相位":"顏色不對！橘色閘門要切成橘色相位",true);
                    }
                    break;
                case Thing.Hoop:
                    if(z<m.z) break;
                    m.done=true;
                    if(Mathf.Abs(x-m.X)<1.05f && Mathf.Abs(y+.9f-m.h)<1.0f)
                    {
                        rings++; world.Collect(m); sound.Play("hoop");
                        if(shields<MaxShield) { shields++; ui.Pop("護盾 +1",new Color(1,.85f,.4f)); }
                        else { bits+=5; ui.Pop("金環 +5",new Color(1,.85f,.4f)); }
                    }
                    break;
                case Thing.Bit:
                    if(z<m.z-.3f) break;
                    if(z>m.z+.6f) { m.done=true; break; }
                    if(Mathf.Abs(x-m.X)<.95f && Mathf.Abs(y+.75f-m.h)<.95f)
                    {
                        m.done=true; bits++; streak++; world.Collect(m);
                        sound.Play("bit",.6f,1+Mathf.Min(streak,12)*.06f);
                    }
                    break;
            }
        }
    }

    Vector3 Here(Mark m) => transform.TransformPoint(new Vector3(m.X,.8f,m.z));

    void Smash(Mark m,string word)
    {
        smashed++;
        world.Smash(m,speed+6);
        sound.At(Here(m),"smash",1.1f);
        ui.Pop(word,new Color(1,.6f,.95f),.6f);
        shake=Mathf.Max(shake,.3f);
        slow=.55f; slowFor=.06f;
    }

    void Damage(string why,bool slowDown)
    {
        if(invuln>0) return;
        hits++;
        shields--;
        invuln=1.3f;
        streak=0;
        if(slowDown) speed*=.68f;
        shake=.65f;
        rider.Hurt();
        sound.Play("shield",.7f);
        ui.hud.Flash(new Color(1,.2f,.25f,.35f));
        Say(why,2.6f);
        if(shields<=0) StartCoroutine(Down());
    }

    IEnumerator Down()
    {
        phase=Phase.Down; downs++;
        sound.Play("down");
        ui.hud.Shout("連線中斷",new Color(1,.4f,.45f),1.6f);
        slow=.4f; slowFor=.6f;
        yield return Wait(1.0f);
        ui.hud.dark=true;
        yield return Wait(.7f);
        Respawn(checkpoint,false);
        Say("護盾用完了，從檢查點重新連線",3);
    }

    // ---------------------------------------------------------------- the firewall core
    void Core()
    {
        coreTries++;
        if(color==world.coreColor)
        {
            phase=Phase.Finale; stageTime=0;
            script=StartCoroutine(Finale());
            return;
        }
        wrong++;
        world.coreHurt=1;
        sound.Play("wrong",1); sound.Play("crash",.8f);
        ui.hud.Flash(new Color(.7f,.2f,1,.45f));
        ui.hud.Shout("被彈開了！",new Color(.9f,.5f,1),1.4f);
        shields--;
        rider.Hurt();
        phase=Phase.Down;
        speed=-14;
        StartCoroutine(Bounced());
    }

    IEnumerator Bounced()
    {
        yield return Wait(.9f);
        ui.hud.dark=true;
        yield return Wait(.6f);
        bool keep=shields>0;
        Respawn(4,false,keep);
        Say(keep?"相位不符被核心彈開。屏障換色了，再衝一次！":"護盾用完了，從核心前重新連線",4);
    }

    IEnumerator Finale()
    {
        world.Break();
        world.coreHurt=1;
        sound.Play("boom",1.2f); sound.Play("roar",.8f,1.3f);
        ui.hud.Shout("撞穿核心！",new Color(1,.9f,.6f),2);
        ui.hud.Flash(new Color(1,1,1,.55f));
        shake=1.2f; fovKick=1.6f; world.kick=1.6f;
        slow=.25f; slowFor=.9f;
        yield return Wait(1.0f);
        world.clean=1;
        PaintedStage.Burst(world.confetti,transform.TransformPoint(new Vector3(0,6,C.CoreZ+6)),120);
        sound.Play("fanfare");
        ui.hud.Shout("淨化完成！",new Color(.55f,1,1),3);
        Say("紫霧散了，光纖網路恢復暢通",4);
        for(float t=0;t<4.2f;t+=Step)
        {
            if(UnityEngine.Random.value<Step*5) PaintedStage.Burst(world.confetti,transform.TransformPoint(new Vector3(UnityEngine.Random.Range(-8f,8f),7,z+UnityEngine.Random.Range(4f,14f))),30);
            yield return null;
        }
        ui.hud.dark=true;
        yield return Wait(1.1f);
        ended=true;
        done(true);
    }

    void Coast(float dt)
    {
        speed=Mathf.MoveTowards(speed,0,dt*(z>C.CoreZ?16:5));
        z=Mathf.Min(z+speed*dt,C.CoreZ+4);
        x=Mathf.Lerp(x,0,1-Mathf.Exp(-3*dt)); xVel=0;
        if(!grounded) { vy-=Gravity*dt; y+=vy*dt; if(y<=0) { y=0; vy=0; grounded=true; } }
    }

    // ---------------------------------------------------------------- the camera behind the board
    void SnapCamera()
    {
        camPos=new(x*.6f,2.5f,z-5.6f); camLook=new(0,1.2f,z+9); camRoll=0;
        Look(0);
    }

    void Look(float dt)
    {
        shake=Mathf.MoveTowards(shake,0,dt*1.8f);
        fovKick=Mathf.MoveTowards(fovKick,0,dt*1.5f);
        float tm=Time.time, f=1-Mathf.Exp(-9*dt);
        Vector3 want, look;
        if(phase==Phase.Intro && opening && stageTime<4.6f)
        {
            // 開場鏡頭從小熊正面繞到背後。
            float a=Mathf.SmoothStep(0,1,Mathf.Clamp01((stageTime-.6f)/3.4f));
            float ang=Mathf.Lerp(200,360,a)*Mathf.Deg2Rad;
            float r=Mathf.Lerp(3.8f,5.6f,a);
            want=new Vector3(Mathf.Sin(ang)*Mathf.Min(r,3.1f),Mathf.Lerp(1.6f,2.5f,a),z-Mathf.Cos(ang)*r);
            look=new Vector3(0,Mathf.Lerp(1.15f,1.2f,a),z+9*a*a*a);
            f=1;
        }
        else if(phase==Phase.Finale && stageTime>2.2f)
        {
            float a=Mathf.SmoothStep(0,1,Mathf.Clamp01((stageTime-2.2f)/2.2f));
            float ang=Mathf.Lerp(0,160,a)*Mathf.Deg2Rad;
            want=new Vector3(Mathf.Sin(ang)*5.2f,2.2f,z-Mathf.Cos(ang)*5.2f);
            look=new Vector3(x,1.1f,z);
            f=1-Mathf.Exp(-4*dt);
        }
        else
        {
            float lift=y*.45f+(y<0?y*.4f:0);
            want=new Vector3(x*.62f,2.45f+lift,z-5.4f);
            look=new Vector3(x*.85f,1.15f+y*.55f,z+9);
        }
        camPos=Vector3.Lerp(camPos,want,dt<=0?1:f);
        camPos.z=phase==Phase.Ride||phase==Phase.Down?want.z:camPos.z;
        camLook=Vector3.Lerp(camLook,look,dt<=0?1:1-Mathf.Exp(-12*dt));
        camRoll=Mathf.Lerp(camRoll,phase==Phase.Ride?-xVel*.9f:0,1-Mathf.Exp(-6*dt));
        Vector3 jolt=new Vector3(Mathf.PerlinNoise(tm*26,1)-.5f,Mathf.PerlinNoise(tm*26,2)-.5f,0)*shake*.35f;
        float hum=phase==Phase.Ride&&grounded?Mathf.Sin(tm*31)*.008f*Mathf.Clamp01(speed/25):0;
        eye.transform.localPosition=camPos+jolt+Vector3.up*hum;
        eye.transform.localRotation=Quaternion.LookRotation(camLook-camPos)*Quaternion.Euler(jolt.y*8,jolt.x*8,camRoll);
        float wantFov=56+Mathf.Clamp(speed-10,0,24)*1.05f+fovKick*9+(boost>0?4:0);
        fov=Mathf.Lerp(fov,wantFov,dt<=0?1:1-Mathf.Exp(-5*dt));
        eye.fieldOfView=fov;
    }

    // ---------------------------------------------------------------- what to say
    void Say(string text,float seconds) { if(string.IsNullOrEmpty(text)) return; tip=text; tipLock=seconds; }

    void Hud(float dt)
    {
        tipLock-=dt;
        ui.hud.Say(tipLock>0?tip:"");
        ui.Show(Mathf.Max(0,shields),Mathf.Max(0,speed),Mathf.Clamp(z,0,C.CoreZ),color,bits,phase!=Phase.Finale,dt);
    }
}
}
