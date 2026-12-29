using System;
using System.Collections;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.InputSystem;
using M=MingChuan.Level08_Tech.TugMap;
using N=System.Numerics.Vector3;
using Random=UnityEngine.Random;

namespace MingChuan.Level08_Tech
{
/// 08 AA 科技大樓《電磁拔河：核心大回收》。磁束鉤住機器人的紫電池，跟牠拔河把電池拔出來，餵給回收機吞吞換成好電池，再射回去裝上。
/// 修好阿推後拿到換極的磁吸槍，繞科技大樓一圈：走廊、倉庫、線圈井、測試跑道，最後帶著五台機器人回主機室拔出紫霧巨核。
/// 規則全在 TugSim（純 C#，證明程式與自動玩家用同一份），這裡負責輸入、鏡頭、提示、聲音與演出。
public sealed partial class MagnetTugGame : MonoBehaviour, ILevel, IKeepsake, IThumbs
{
    [Kept] static int kept; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() => kept=0;
    /// 紀念冊：十一段裡哪幾段一路平安（九段就算收齊）、磁力線斷過幾次。跟著 kept 一起算，從頭開始就清掉。
    [Kept] static int smooth, snapped; [Kept] static bool rough; readonly bool free=Free.On; Save part; int scuffs, redone;
    int Scuffs => sim.hits+sim.bites+sim.falls+redone;
    void Passed() { if(!rough && Scuffs==scuffs) smooth|=1<<(int)part; rough=false; scuffs=Scuffs; part=sim.save; }
    internal static Func<Pad> Driver;     // 測試用：不是 null 就由它決定每一步的輸入
    Action<bool> done; internal TugSim sim; internal TechLab lab; internal MagnetGun gun; internal TechHud ui; internal TechSounds sound; internal TechProps props; internal Gulp gulp; internal FogCore core; internal Camera eye;
    internal readonly LabBot[] bots=new LabBot[5];
    float owed, shake, fov=66, stride, roll, tipLock, intro, pullAngle, pullGood, viewY, tilt; int lastStride; internal bool ended, finale; bool latchPress, latchSpace, latchFlip, latchAgain, cut; string warn="", verb="", hintWas=""; Vector2 look;
    static Vector3 U(System.Numerics.Vector3 v) => TechLab.U(v);
    Vector3 W(System.Numerics.Vector3 v) => lab.transform.TransformPoint(TechLab.U(v));

    public void Begin(Action<bool> finish)
    {
        done=finish; transform.position=PaintedStage.Anchor(new(6300,110,0)); sim=new TugSim(Environment.TickCount){might=Free.Times("pull"),tough=Free.Times("line")*Tough,brisk=Free.Times("walk")/Calmer,grasp=Grasp,steady=Thumbs.Pick(1,2.4f),calm=Free.Safe}; if(Free.On) kept=Free.Num("from",0);
        lab=gameObject.AddComponent<TechLab>(); lab.sim=sim; lab.Build(); eye=lab.view;
        sound=new GameObject("Sounds").AddComponent<TechSounds>(); sound.transform.SetParent(transform,false); sound.Build(eye.transform);
        gun=new GameObject("Gun").AddComponent<MagnetGun>(); gun.Build(lab,eye);
        props=new GameObject("Props").AddComponent<TechProps>(); props.transform.SetParent(transform,false);
        for(int i=0;i<5;i++) { bots[i]=new GameObject("Bot").AddComponent<LabBot>(); bots[i].Build(lab,sim.bots[i]); }
        gulp=new GameObject("Gulp").AddComponent<Gulp>(); gulp.Build(lab); core=new GameObject("Core").AddComponent<FogCore>(); core.Build(lab);
        lab.Hide("CellBad","CellGood","GooString"); props.gun=gun;
        ui=new GameObject("Tech HUD",typeof(RectTransform)).AddComponent<TechHud>(); ui.transform.SetParent(transform,false); ui.Build();
        var w=WeatherRuleHub.Instance; sim.hot=w && w.Latest!=null && w.Latest.temperature>=w.hotThreshold; ui.Badge(sim.hot?"高溫：電池微過熱，拔除速度 +10%":"");
        Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false;
        bool taught=Drill.Graduated(ZoneId.Technology) && kept==0; if(taught) { kept=(int)Save.Teach; smooth=1; snapped=0; rough=false; }      // 練習時已經修好阿推了
        if(kept>0) { sim.Restart((Save)kept); sim.news.Clear(); } else { smooth=snapped=0; rough=false; } part=sim.save;
        props.Build(lab,sim); lab.Warm(); Settle(); if(Drill.On) return; if(kept==0) { intro=3.4f; ui.hud.Shout("電磁拔河",new Color(1,.86f,.42f),2.0f); sound.Play("roar",.7f); Say("紫霧鑽進主機，機器人全都被紫電池弄壞了",3); } else if(taught) Say(Touch("阿推修好了，送你換顏色的零件！按右鍵切換紅藍"),5); else Say(free?"這一段開始，磁力線準備好了":"從剛才那一段接著玩",2.5f);
    }

    /// 重來或接著玩之後，把畫面對到規則現在的樣子。
    void Settle()
    {
        gulp.Go(sim.Stage); viewY=sim.pos.Y; ui.Keys(sim.canFlip); lab.lit[0]=sim.Fixed(Kind.Push)?1:0; lab.lit[1]=sim.Fixed(Kind.Crane)?1:0; lab.lit[2]=sim.Fixed(Kind.Flip)?1:0;
        bool boss=sim.save>=Save.Boss1 && sim.scene<0; lab.hatch=boss?1:0; lab.mood=boss?3:2; for(int i=0;i<3;i++) lab.latches[i].localRotation=Quaternion.Euler(0,0,boss?LatchTurn(i):0); told=-1; owed=0; latchPress=latchSpace=latchFlip=false;
    }
    static float LatchTurn(int i) => i==1?100:-100;
    int told=-1;

    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => ended;
    bool ILevel.Cleared => finale;
    string ILevel.LeaveNote => sim.save==Save.Lab?"離開的話，要從頭開始":"再進來會從這一段接著玩";
    string ILevel.Here => sim.save switch{ Save.Lab=>"實驗室", Save.Teach=>"磁力教室", Save.Ram=>"撞撞", Save.Crane=>"吊吊", Save.Well=>"線圈井", Save.Disc=>"轉轉", Save.Track=>"測試跑道", Save.Flip=>"翻翻", _=>"紫霧巨核" };
    void ILevel.Keep() { kept=(int)sim.save; snapped+=sim.snaps; rough|=Scuffs>scuffs; }
    void ILevel.Leave() { ended=true; if(finale) kept=0; done(finale); if(!finale && !free) { rough|=Scuffs>scuffs; snapped+=sim.snaps; } }
    (int,int) IKeepsake.Gathered { get { int n=0; for(int i=0;i<=(int)Save.Boss3;i++) n+=smooth>>i&1; return (n,9); } } bool IKeepsake.Feat => snapped+sim.snaps==0;
    float ILevel.Runway => .9f;
    void ILevel.Paused() { frozen=true; }
    void ILevel.Resumed() { frozen=false; latchPress=latchSpace=latchFlip=latchAgain=false; look=Vector2.zero; }
    bool frozen;

    // ---------------------------------------------------------------- 每一格
    void Update()
    {
        var k=Keyboard.current; if(k==null || ended) return; float real=Mathf.Min(Time.deltaTime,.05f), dt=real*(finale?pace:sim.slow);
        var m=Mouse.current; look=m!=null?m.delta.ReadValue():Vector2.zero; bool hold=m!=null&&m.leftButton.isPressed; if(Thumbs.On) hold=Grip(k,real);
        latchPress|=m!=null&&m.leftButton.wasPressedThisFrame; latchFlip|=m!=null&&m.rightButton.wasPressedThisFrame||k.qKey.wasPressedThisFrame; latchSpace|=k.spaceKey.wasPressedThisFrame; latchAgain|=k.rKey.wasPressedThisFrame;
        if(intro>0)
        {
            float was=intro; intro-=real; if(was>1.2f&&intro<=1.2f) ui.hud.Shout("核心大回收",new Color(.55f,1,.92f),1.4f);
            sim.yaw=TugSim.Wrap(sim.yaw+look.x*.11f); sim.pitch=Mathf.Clamp(Mathf.Lerp(sim.pitch,2,1-Mathf.Exp(-1.2f*real)),-70,70); if(latchAgain||latchPress) intro=0; latchPress=latchSpace=latchFlip=latchAgain=false;
        }
        else if(!finale)
        {
            var pad=new Pad{x=k.dKey.ReadValue()-k.aKey.ReadValue(),y=k.wKey.ReadValue()-k.sKey.ReadValue(),hold=hold,lookX=look.x*.11f,lookY=-look.y*.11f}; if(Thumbs.On) { pad.x=Thumbs.Walk.x; pad.y=Thumbs.Walk.y; var help=Help(real); pad.lookX+=help.x; pad.lookY+=help.y; } owed+=dt*Calmer; if(owed<TugSim.Dt) { carryLook+=new Vector2(pad.lookX,pad.lookY); } else { pad.lookX+=carryLook.x; pad.lookY+=carryLook.y; carryLook=Vector2.zero; }
            while(owed>=TugSim.Dt && !finale)
            {
                owed-=TugSim.Dt; if(Driver!=null) pad=Driver(); else { pad.press=latchPress; pad.space=latchSpace; pad.flip=latchFlip; pad.again=latchAgain; }
                bool again=pad.again && sim.scene<0; sim.Tick(pad); latchPress=latchSpace=latchFlip=latchAgain=false; pad.lookX=pad.lookY=0; if(sim.save!=part) Passed(); if(again) { redone++; Settle(); Say("重新開始這一段",2); } Hear();
            }
        }
        lab.Rooms(sim); lab.Tick(finale||intro>0?real:dt); props.Tick(dt,sim.slow);
        for(int i=0;i<5;i++) { var b=bots[i]; bool on=b.b.mode!=Mode.Parked && lab.Seen(b.b.room); if(b.root.gameObject.activeSelf!=on) b.root.gameObject.SetActive(on); if(finale) { b.b.modeTime+=dt; b.b.face=i%2==0?9:8; } if(on) b.Pose(dt,sim.hooked==b.b,sim.hooked==b.b?sim.tension:0); }
        Boss(dt); Gun(dt); Camera_(real,dt); Hud(real);
    }
    Vector2 carryLook; float pace=1;

    // ---------------------------------------------------------------- 觸控：左手走路（也就是拉的方向），右手滑動轉頭、按一下磁束就一直吸著、再按一下放開
    /// 放寬：整間實驗室慢一成（自己走路不變慢）、磁力線更耐拉、準星吸得到的範圍更大。
    static float Calmer => Thumbs.Pick(1,.9f); static float Tough => Thumbs.Pick(1,1.4f); static float Grasp => Thumbs.Pick(1,1.5f);
    bool grip; float seeking; static MagnetTugGame me;
    /// 磁束接在東西上（不是空照）。
    bool Holding => sim.hooked!=null || sim.beam is Beam.Haul or Beam.Shove or Beam.Zip or Beam.Hooked;
    bool Tired => sim.finalYank || sim.hooked!=null && sim.hooked.act==Act.Tired;
    bool Grip(Keyboard k,float dt)
    {
        bool down=k.jKey.wasPressedThisFrame; latchPress|=down; if(sim.held!=null || intro>0 || finale) { grip=false; return false; }
        if(down) { grip=!(grip && Holding); seeking=0; } else if(grip && sim.needRelease) grip=false;
        // 沒吸到東西時，放開手指之後再找一下下就收起來
        if(grip) { if(k.jKey.isPressed || Holding) seeking=0; else if((seeking+=dt)>1.1f) grip=false; } return grip;
    }
    /// 瞄準輔助：找東西時轉向最近的目標、丟電池時轉向嘴巴或插槽、吸著的東西快離開視線時跟過去。手指正在滑就不搶。
    Vector2 Help(float dt)
    {
        var s=sim; if(s.scene>=0 || s.ferry>=0 || s.zip>0 || finale) return Vector2.zero; N to; float speed, near=0, far=180; bool still=look.sqrMagnitude<1;
        if(s.held!=null)
        {
            if(s.held.state!=TugItem.Held) return Vector2.zero; to=s.GulpMouth; if(s.held.good) { bool any=false; foreach(var b in s.bots) if(b.mode==Mode.Off && b.room==s.Here) { to=b.Grip; any=true; } if(!any) return Vector2.zero; }
            if(!latchPress && !still) return Vector2.zero; speed=latchPress?9999:70; far=30;
        }
        else if(s.hooked!=null) return Vector2.zero; else if(Holding) { if(!still) return Vector2.zero; to=s.end; near=12; speed=120; }
        else if(grip) { s.grasp=Grasp*2.2f; bool got=s.Aim(out _,out to); s.grasp=Grasp; if(!got) return Vector2.zero; speed=170; } else return Vector2.zero;
        var d=to-s.EyeAt; var turn=new Vector2(TugSim.Wrap(M.YawOf(d)-s.yaw),-Mathf.Atan2(d.Y,M.Flat(d))*Mathf.Rad2Deg-s.pitch); float off=turn.magnitude; return off<=near || off>far?Vector2.zero:Vector2.ClampMagnitude(turn*(1-near/Mathf.Max(near,off)),speed*dt);
    }
    static readonly ThumbPlan hands=new() { pad=ThumbPlan.Pad.Stick, look=true, buttons=new ThumbPlan.Button[]{ new ThumbPlan.Button(() => !me || me.sim.scene>=0 || me.sim.ferry>=0?null:me.sim.held!=null?"丟出":me.grip && me.Holding?"放開":"磁束",Key.J,122,126,164).Aim,
        new(() => me && me.Tired?"猛拽":null,Key.Space,112,306,140), new ThumbPlan.Button(() => me && me.sim.hooked==null && me.sim.scene<0 && me.sim.ferry<0?"閃身":null,Key.Space,112,300,108).Quiet, ThumbPlan.Button.Bare(Key.Q,TechHud.Flip.x,TechHud.Flip.y,112,() => me && me.sim.canFlip && me.sim.scene<0), new ThumbPlan.Button("重來",Key.R,62,662,84) } }, skip=new() { tap=Key.J };
    ThumbPlan IThumbs.Thumbs { get { me=this; return ended || finale?null:intro>0?skip:hands; } }
    /// 說明文字裡的滑鼠與鍵盤，在觸控時換成畫面上那顆鍵的名字。
    static string Touch(string s) => !Thumbs.On?s:s.Replace("按空白鍵猛拽","按「猛拽」").Replace("按右鍵換極","按「換極」").Replace("按住左鍵","按「磁束」").Replace("按左鍵","按「丟出」").Replace("右鍵","「換極」").Replace("引吊吊下來","按「放開」等吊吊下來");

    void Boss(float dt)
    {
        gulp.Shown=lab.Seen(sim.Stage==Room.Hall?Room.Lab:sim.Stage); gulp.hungry=sim.held!=null&&!sim.held.good?1:0; float open=0; foreach(var i in sim.items) if(i.toGulp && i.state==TugItem.Flying) open=Mathf.Clamp01(i.time*2); if(!finale) gulp.Open(open); gulp.Tick(dt,lab.transform.TransformPoint(U(sim.pos)));
        core.phase=sim.phase; core.pole=sim.core.pole; core.progress=sim.core.progress; core.tension=sim.hooked==sim.core?sim.tension:0;
        core.puff=Mathf.Lerp(core.puff,sim.foe==Foe.Puff?1:sim.foe==Foe.Volley?.4f:0,1-Mathf.Exp(-7*dt)); core.gulpIn=Mathf.Lerp(core.gulpIn,sim.foe==Foe.Inhale?1:sim.foe==Foe.Breath?.35f+.3f*Mathf.Sin(Time.time*14):0,1-Mathf.Exp(-6*dt));
        if(!finale) core.Pose(dt,sim.hooked==sim.core,sim.hooked==sim.core?(int)sim.core.act:sim.foe is Foe.Bare or Foe.Choke or Foe.Duel?3:0); bool lit=lab.Seen(Room.Lab); if(!finale && core.root.gameObject.activeSelf!=lit) core.root.gameObject.SetActive(lit);
        // 吸氣時整間房間的灰塵往嘴裡飛
        if(sim.foe==Foe.Inhale && Random.value<dt*50) { var p=new Vector3(Random.Range(-6f,6f),Random.Range(.3f,3.5f),Random.Range(3f,12f)); lab.Streak(lab.transform.TransformPoint(p),(TechLab.Mouth-p).normalized*Random.Range(9f,15f)); }
        if(sim.scene>=0) Gather(dt); else gatherAt=0;
    }

    // ---------------------------------------------------------------- 大家一起拉開主機的鎖
    float gatherAt;
    void Gather(float dt)
    {
        float t=sim.scene; int[] who={0,2,4};
        for(int i=0;i<3;i++)
        {
            float a=TugSim.LatchAt(i); if(t<a||t>a+1.1f) continue; var l=lab.latches[i]; Vector3 from=bots[who[i]].body.position+Vector3.up*.3f; if(gatherAt<a) sound.At(l.position,"hook",1.4f); gun.Helper(from,l.position);
            l.localRotation=Quaternion.Euler(0,0,LatchTurn(i)*Mathf.SmoothStep(0,1,(t-a-.7f)*3));
        }
        lab.hatch=Mathf.Clamp01((t-TugSim.HatchAt)*.9f); gatherAt=t;
    }

    // ---------------------------------------------------------------- 槍、鏡頭
    void Gun(float dt)
    {
        gun.pole=sim.pole; gun.tension=sim.tension; gun.strain=sim.strain;
        if(finale) gun.beam=Beam.None; else if(gun.beam!=Beam.Snap || sim.beam!=Beam.None) gun.beam=sim.beam;
        if(sim.hooked!=null) gun.end=sim.hooked==sim.core?core.Grip:bots[(int)sim.hooked.kind].Grip; else gun.end=W(sim.end);
        if(!finale && sim.hooked==sim.core && sim.Teaming) foreach(var r in bots) gun.Helper(r.body.position+Vector3.up*.35f,core.Grip);
        gun.Tick(dt,look,sim.input.LengthSquared()>.01f);
        var v=U(sim.vel); var push=U(sim.input)*2.6f; float drag=sim.hooked!=null?Mathf.Clamp01((v-push).magnitude/2.5f)*sim.tension:0; bool shove=sim.beam==Beam.Shove, moving=shove||sim.beam is Beam.Haul or Beam.Zip;
        sound.Drone(finale||intro>0?0:sim.beam==Beam.Hooked||moving?1:sim.beam==Beam.Seek?.4f:sim.beam==Beam.Carry?.25f:0,sim.tension,sim.strain,drag,sim.hooked!=null&&sim.hooked!=sim.core?Mathf.Clamp01(sim.hooked.force/26):0,sim.pole,shove?1:0,dt);
        float slide=0; foreach(var c in sim.crates) if(!c.belt && !c.carried && c.pos.Y<.05f && lab.Seen(c.room)) slide=Mathf.Max(slide,Mathf.Clamp01(c.vel.Length()/4)); float roll=0; foreach(var c in sim.carts) if(c.live&&!c.docked) roll=Mathf.Max(roll,Mathf.Clamp01(Mathf.Abs(c.v)/6)*Mathf.Clamp01(1.2f-Mathf.Abs(c.x-sim.pos.X)*.05f)); if(sim.riding) roll=Mathf.Max(roll,Mathf.Abs(sim.sledV)/4);
        sound.World(finale?0:slide,finale?0:roll,sim.foe==Foe.Inhale?1:0,sim.zip>0||sim.ferry>=0?1:0,lab.here==Room.Store?1:0,dt);
    }

    void Camera_(float real,float dt)
    {
        if(finale) return; shake=Mathf.MoveTowards(shake,0,real*1.6f); if(sim.hooked!=null) shake=Mathf.Max(shake,sim.hooked.act==Act.Surge?.12f*sim.tension:.03f*sim.tension); if(sim.moored>=0 && sim.foe==Foe.Inhale) shake=Mathf.Max(shake,.14f);
        float tm=Time.time, speed=new Vector2(sim.vel.X,sim.vel.Z).magnitude; if(!sim.air && sim.ferry<0) stride+=speed*dt*2.1f;
        if((int)(stride/Mathf.PI)!=lastStride) { lastStride=(int)(stride/Mathf.PI); if(speed>.5f) sound.Play("step"); }
        // 踩上貨箱、走下平台時視線平順地跟過去；飛行時直接跟
        viewY=sim.air||sim.ferry>=0||sim.zip>0?sim.pos.Y:Mathf.Abs(viewY-sim.pos.Y)>1.3f?sim.pos.Y:Mathf.Lerp(viewY,sim.pos.Y,1-Mathf.Exp(-14*real));
        float bob=sim.air?0:Mathf.Sin(stride*2)*.025f*Mathf.Clamp01(speed/3); var local=Quaternion.Euler(0,-sim.yaw,0)*U(sim.vel); roll=Mathf.Lerp(roll,sim.hooked!=null?-local.x*2.5f:-local.x*.6f,1-Mathf.Exp(-6*real)); tilt=Mathf.Lerp(tilt,sim.ferry>=0?3*Mathf.Sin(tm*2):0,1-Mathf.Exp(-4*real));
        Vector3 jolt=new Vector3(Mathf.PerlinNoise(tm*24,1)-.5f,Mathf.PerlinNoise(tm*24,2)-.5f,0)*shake*.22f; eye.transform.localRotation=Quaternion.Euler(sim.pitch+jolt.y*12,sim.yaw+jolt.x*12,roll+tilt);
        eye.transform.localPosition=new Vector3(sim.pos.X,viewY+M.Eye+bob,sim.pos.Z)+eye.transform.localRotation*jolt;
        fov=Mathf.Lerp(fov,66-6*(sim.hooked!=null?sim.tension:0)+(sim.dash>0?6:0)+(sim.zip>0?12:sim.ferry>=0?5:0)+(sim.foe==Foe.Inhale?4:0),1-Mathf.Exp(-6*real)); eye.fieldOfView=fov;
    }

    // ---------------------------------------------------------------- 規則那邊發生的事，變成畫面、聲音與一句話
    static readonly Color gold=new(1,.86f,.42f), mint=new(.55f,1,.92f), hotRed=new(1,.45f,.35f), violet=new(.9f,.5f,1);
    void Hear()
    {
        for(int i=0;i<sim.news.Count;i++) Happen(sim.news[i]); sim.news.Clear();
    }
    void Shout(string s,Color c,float t) => ui.hud.Shout(s,c,t);
    void Spark(ParticleSystem p,Vector3 at,int n) => PaintedStage.Burst(p,at,n);
    void Happen(Told e)
    {
        var at=W(e.at); Kind who=(Kind)Mathf.Clamp(e.id,0,5);
        switch(e.what)
        {
            case News.BeamOn: sound.Play("beam_on"); break;
            case News.Hook: hooks++; sound.At(at,"hook",1.3f); if(e.id==0) Once(ref saidPull,"鉤住了！往箭頭的方向走，跟牠反方向拉",4); else if(e.id==1) Once(ref saidSpin,"轉轉會繞著你轉圈，往牠跑的反方向斜著拉",4); else if(e.id==3) Once(ref saidCrane,"吊吊只能沿著軌道左右跑，往反方向拉",4); else if(e.id==4) Once(ref saidFlip,"翻翻會換顏色！牠一換，你就按右鍵跟著換",4.5f); break;
            case News.Deflect: sound.At(at,"deflect",1.2f); Spark(lab.sparks,at,10); Say(e.id switch{1=>"磁束打在外殼上了，電池在阿推的背後",2=>"轉轉轉太快了，等它轉到頭暈再接",3=>"衝衝正在發飆，讓牠先撞上貨箱",4=>"吊吊躲在天花板上，拿貨箱引牠下來",_=>""},2.4f); break;
            case News.Repel: sound.At(at,"repel",1.2f); Spark(lab.sparks,at,8); shake=Mathf.Max(shake,.15f); Say(e.id==9?"同色會把牠推開！按右鍵換極":"同色會推開！按右鍵換極再試",2.4f); break;
            case News.Snap: gun.end=at; gun.Snap(); shake=.45f; sound.Play("snap"); Spark(lab.sparks,at,30); ui.hud.Flash(new Color(1,.25f,.2f,.35f)); Say(e.id switch{1=>"被線圈柱擋住，磁束斷了",2=>"視線離開太久，磁束斷了",4=>"極性沒跟著換，磁束被彈開了",_=>"張力太大，磁束斷了！牠暴衝時要放鬆"},3.2f); break;
            case News.Notch: sound.At(at,e.extra==1?"notch_1":"notch_2",1.4f); Spark(lab.sparks,at,24); gun.Kick(2); shake=.3f; Shout(e.extra==1?"喀！":"喀喀！",gold,.6f); break;
            case News.Yank: sound.Play("yank"); gun.Kick(1.4f); if(e.id==1) { Shout("猛拽！",new Color(1,.9f,.4f),.6f); Spark(lab.sparks,at,16); } break;
            case News.Pop: pops++; sound.At(at,"pop",1.4f); Spark(lab.smoke,at,26); Spark(lab.stars,at,18); gun.Kick(3); shake=.5f; Shout("啵！",gold,1); if(who==Kind.Push) Say("拔出來了！對準回收機吞吞，按左鍵把紫電池丟給它",5); break;
            case News.Tired: sound.At(at,"bot_tired",1.4f); Once(ref saidTired,"牠在喘氣！趁現在按空白鍵猛拽",3.5f); break;
            case News.Mad: sound.At(at,who==Kind.Core?"roar":"bot_mad",1.2f); break;
            case News.Warn: sound.At(at,"surge_warn",1.4f); Once(ref saidSurge,"牠要暴衝了！先放鬆，別讓光束變紅",3.5f); break;
            case News.Surge: sound.At(at,"surge",1.4f); if(who==Kind.Core) sound.At(at,"roar"); break;
            case News.FinalReady: Shout("最後一拽！",new Color(1,.9f,.4f),2.5f); break;
            case News.FinalPull: gun.Kick(3); break;
            case News.Won: kept=0; StartCoroutine(Finale()); break;
            case News.Bite: gun.end=at; gun.Snap(); sound.Play("chomp"); Shout("喀嚓！",violet,1); ui.hud.Flash(new Color(.6f,.2f,.9f,.4f)); shake=.6f; Say(sim.phase==1?"被吸進去咬了一口！吸氣前先抓住異色的柱子":"被拖得太近，被咬了一口！要往後拉",3.5f); break;
            case News.Throw: sound.Play("throw"); gun.Kick(1.5f); break;
            case News.Catch: sound.Play("catch"); break;
            case News.Drop: sound.At(at,"cell_drop",Mathf.Clamp(e.id*.18f,.3f,1.2f)); break;
            case News.OnPad: sound.At(at,"cell_drop",1.2f); if(!sim.Fixed(Kind.Push)) Say("吞吞把好電池吐到充電座上了，按住左鍵吸過來",5); break;
            case News.Eat: eats++; gulp.Chew(1.1f); sound.At(at,"gulp",1.4f); Spark(lab.smoke,at,20); break;
            case News.Spit: sound.At(at,"spit",1.4f); break;
            case News.Fixed: fixes++;
                sound.Play("fixed"); Spark(lab.stars,at+Vector3.up*.5f,30); Shout(sim.bots[e.id].title+"修好了！",mint,1.6f); bots[e.id].Show(9,2.5f);
                Say(who switch{Kind.Push=>"阿推送你換極的零件！右鍵切換紅藍。牠推開了左邊的門",Kind.Ram=>"衝衝修好了！天花板上還有一台吊吊在偷貨箱",Kind.Crane=>"吊吊修好了！衝衝要去撞開平台前的鐵門",Kind.Spin=>"轉轉修好了！吊吊放下吞吞，過來接你",_=>"翻翻修好了！大家一起回主機室"},5);
                if(who==Kind.Push) { lab.lit[0]=1; ui.Keys(true); } if(who==Kind.Crane) lab.lit[1]=1; if(who==Kind.Flip) lab.lit[2]=1; break;
            case News.Dash: sound.Play("dash"); break;
            case News.Land: sound.Play("land",Mathf.Clamp(e.id*.14f,.4f,1)); break;
            case News.Fall: sound.Play("fall"); ui.hud.Flash(new Color(.30f,.12f,.45f,.95f)); Say("掉下去了，吊吊把你撈回剛才的平台",3); break;
            case News.Back: viewY=sim.pos.Y; break;
            case News.Bump: sound.Play("hit"); shake=.3f; break;
            case News.Slam: sound.Play("hit_big"); shake=.7f; ui.hud.Flash(new Color(1,.4f,.3f,.35f)); Say("被衝衝撞飛了！躲到貨箱後面，讓牠自己撞上去",3.5f); break;
            case News.Crash: sound.At(at,"crash",1.3f); Spark(lab.stars,at+Vector3.up*.6f,20); shake=Mathf.Max(shake,.2f); if(e.id<4) { lab.Zap(e.id); sound.At(at,"zap",1.2f); } break;
            case News.Stunned: Shout("撞上了！",gold,.8f); Say("衝衝撞暈了！趁現在鉤住牠背後的電池",3.5f); break;
            case News.Rev: sound.At(at,"rev",1.3f); break;
            case News.Dizzy: sound.At(at,"bot_dizzy",1.3f); break;
            case News.WallHit: Spark(lab.sparks,at-Vector3.up*.5f,6); if(Random.value<.5f) sound.At(at,"bot_bump"); break;
            case News.Flip: sound.Play(e.id==0?"pole_n":"pole_s"); gun.Kick(.8f); break;
            case News.PoleWarn: sound.At(at,"pole_warn",1.1f); break;
            case News.PoleTurn: sound.At(at,"pole_turn",1.1f); Spark(lab.sparks,at,8); break;
            case News.HaulOn: sound.At(at,e.id==1?"repel":"grip",1.1f); break;
            case News.CrateLand: sound.At(at,"crate_land",Mathf.Clamp(e.id*.16f,.4f,1.2f)); Spark(lab.steam,at,6); break;
            case News.CrateHit: sound.At(at,"crate_hit",Mathf.Clamp(e.id*.22f,.4f,1.1f)); break;
            case News.Slot: sound.At(at,"slot",1.2f); Spark(lab.sparks,at+Vector3.up*.4f,20); Shout("喀！",gold,.6f); break;
            case News.CrateTaken: sound.At(at,"grip"); Say("被吊吊偷走了！牠下來夾的時候，馬上鉤住牠頭頂的電池",3.5f); break;
            case News.CraneSpot: sound.At(at,"claw",1.2f); Once(ref saidBait,"吊吊看上那個貨箱了，準備好！",2.5f); break;
            case News.CraneDrop: sound.At(at,"winch",1.2f); break;
            case News.SliderSet: sound.At(at,"slot",1.1f); Spark(lab.sparks,at,16); break;
            case News.GateOpen: if(e.id==(int)Gate.Ledge) { sound.At(at,"crash",1.4f); sound.At(at,"unlock",1.2f); Spark(lab.smoke,at,20); Spark(lab.stars,at,20); shake=.5f; Shout("衝啊！",hotRed,1); Say("把一個貨箱推到黃框裡當台階，踩上去",5); } else sound.At(at,"shutter",1.4f); break;
            case News.GateShut: sound.At(at,"shutter",.8f); break;
            case News.BridgeDown: sound.At(at,"bridge",1.3f); shake=.35f; Spark(lab.steam,at,14); break;
            case News.BridgeSlam: sound.At(at,"crate_hit",1); break;
            case News.ZipOn: sound.Play("zip"); break;
            case News.ZipLand: sound.Play("land",1); gun.Kick(2); shake=.2f; Spark(lab.steam,lab.transform.TransformPoint(U(sim.pos)),8); break;
            case News.SledGo: Once(ref saidSled,"磁浮台動了！一直推著身後的磁鐵",3); break;
            case News.SledDock: sound.At(at,"slot",1.2f); break;
            case News.FerryOn: sound.Play("winch"); Shout("抓好！",mint,1.2f); break;
            case News.FerryOff: sound.Play("land",1); break;
            case News.CartGo: sound.At(at,"cart_go",1.2f); break;
            case News.CartDock: sound.At(at,"slot",1.2f); Spark(lab.stars,at,14); break;
            case News.CartHit: sound.Play("hit_big",.9f); shake=.6f; ui.hud.Flash(new Color(1,.4f,.3f,.3f)); Say("被推車撞到了！用同色把它推回去",3); break;
            case News.CartHelp: sound.At(at,"hit",1.2f); Spark(lab.stars,at,16); Shout("轉轉擋下一台！",mint,1); break;
            case News.Save: kept=Mathf.Max(kept,e.id); break;
            case News.Arrive: gulp.Go(sim.Stage); Shout(e.id switch{(int)Room.Store=>"倉庫",(int)Room.Well=>"線圈井",_=>"測試跑道"},new Color(1,.95f,.84f),1.8f); Say(e.id switch{(int)Room.Store=>"阿推把吞吞也推來了。小心，衝衝在裡面橫衝直撞",(int)Room.Well=>"下面很深。用磁束把橋拉下來",_=>"磁力推車會衝過來，用同色推回去"},4.5f); break;
            case News.Gather: Shout("大家一起來！",mint,1.6f); Say("修好的機器人要幫你拉開主機的鎖",4); gulp.Go(Room.Lab); break;
            case News.Latch: var l=lab.latches[e.id].position; sound.At(l,"unlock",1.6f); Spark(lab.sparks,l,30); shake=.25f; break;
            case News.Hatch: sound.At(at,"hatch",1.6f); Spark(lab.smoke,at-Vector3.forward*.6f,40); sound.Play("roar",1); lab.mood=3; shake=.5f; Shout("紫霧巨核！",violet,1.8f); break;
            case News.FoePuff: sound.At(at,"puff",1.3f); if(sim.phase==0) Once(ref saidShot,"它要吐霧彈了！躲到貨箱或柱子後面",3.5f); break;
            case News.FoeShot: sound.At(at,"shot",1.2f); shake=Mathf.Max(shake,.15f); break;
            case News.BallHit: sound.Play("hit_big",.8f); shake=.5f; ui.hud.Flash(new Color(.55f,.2f,.85f,.4f)); Spark(lab.smoke,at+Vector3.up,20); Say("被霧彈打中！躲到貨箱後面",2.5f); break;
            case News.BallBlock: sound.At(at,"splat",1.2f); Spark(lab.smoke,at,16); break;
            case News.PlateOff: sound.At(at,"unlock",1.6f); sound.Play("notch_1"); Spark(lab.sparks,at,34); shake=.4f; Shout("拔掉一片！",gold,.9f); break;
            case News.Breath: sound.At(at,"breath",1.3f); Once(ref saidPost,"它要大吸一口氣了！用異色的磁束抓住線圈柱",4); break;
            case News.Inhale: Shout("抓緊！",hotRed,1.2f); break;
            case News.Choke: sound.At(at,"choke",1.3f); Shout(e.id==1?"嗆到了！":"露出來了！",gold,1.1f); Say("趁現在鉤住巨核的臉，用力拔！",3.5f); break;
            case News.Roar: sound.At(at,"roar",1.3f); Spark(lab.smoke,at,40); shake=.6f; ui.hud.Flash(new Color(.55f,.2f,.85f,.35f)); Shout(e.id==1?"拔出一截！":"再一截！",gold,1.4f); if(e.id==2) Say("巨核開始換極了！大家到你身邊一起拉，跟著它換色",5); break;
            case News.Shake: sound.At(at,"roar",1.1f); gun.end=at; gun.Snap(); shake=.4f; Say("被它甩開了！拔出來的部分還在，再擋一輪",3); break;
        }
    }
    bool saidPull, saidSpin, saidCrane, saidFlip, saidTired, saidSurge, saidBait, saidSled, saidShot, saidPost;
    void Once(ref bool flag,string text,float seconds) { if(flag) return; flag=true; Say(text,seconds); }

    // ---------------------------------------------------------------- 最後一拽：整間實驗室都被扯動
    IEnumerator Wait(float s) { for(float t=0;t<s;t+=Step) yield return null; }
    float Step => frozen||LevelPause.Frozen?0:Mathf.Min(Time.deltaTime,.05f)*pace;
    Quaternion aim=Quaternion.identity;
    void Shoot(Vector3 eyeAt,Vector3 to,float dt,float ease,float view=60) { var r=Quaternion.LookRotation(to-eyeAt); var t=eye.transform; float k=1-Mathf.Exp(-ease*dt); t.localPosition=Vector3.Lerp(t.localPosition,eyeAt,k); float j=shake*.12f; shake=Mathf.MoveTowards(shake,0,dt*.9f); aim=Quaternion.Slerp(aim,r,k); t.localRotation=aim*Quaternion.Euler(j*20*(Mathf.PerlinNoise(Time.time*22,1)-.5f),j*20*(Mathf.PerlinNoise(Time.time*22,2)-.5f),0); eye.fieldOfView=fov=Mathf.Lerp(fov,view,k); }
    IEnumerator Finale()
    {
        finale=true; Passed(); core.free=true; lab.blaze=1; ui.hud.Say(""); warn=""; pace=.35f; sound.Play("final"); sound.Play("pop"); Shout("啵！！",new Color(1,.92f,.6f),1.6f); ui.hud.Flash(new Color(1,1,1,.45f)); shake=1.6f; gulp.Go(Room.Lab);
        gun.Away=true; aim=eye.transform.localRotation; Vector3 me=eye.transform.localPosition, start=core.root.localPosition; var crates=new System.Collections.Generic.List<TugCrate>(sim.crates); Spark(lab.smoke,core.root.position,60); Spark(lab.sparks,core.root.position,60);
        // 一、人和五台機器人一起往後飛，貨箱全部浮起來
        for(float t=0;t<1.25f;t+=Step)
        {
            float k=t/1.25f; if(k>.45f) pace=.8f; core.root.localPosition=start+new Vector3(0,.5f*k,-3.2f*k); core.root.localRotation=Quaternion.Euler(-20*k,180,26*Mathf.Sin(t*9)); core.root.localScale=Vector3.one*(1+.18f*Mathf.Sin(k*Mathf.PI));
            for(int i=0;i<5;i++) { var b=sim.bots[i]; float z=Mathf.Lerp(i==3?5.4f:7.0f,2.6f+(i&1)*.8f,1-(1-k)*(1-k)); b.pos=new(b.pos.X,i==3?b.pos.Y:Mathf.Sin(k*Mathf.PI)*.9f,z); b.vel=new(0,0,-4*(1-k)); }
            foreach(var c in crates) { c.pos.Y=1.4f*Mathf.SmoothStep(0,1,k)+.2f*Mathf.Sin(t*5+c.id); c.vel=new(3*Mathf.Sin(t*4+c.id),0,3*Mathf.Cos(t*3+c.id)); }
            Shoot(new Vector3(me.x*(1-k),Mathf.Lerp(me.y,1.25f,Mathf.Sin(k*Mathf.PI)),Mathf.Lerp(me.z,1.6f,1-(1-k)*(1-k))),core.root.localPosition,Step,9,70); yield return null;
        }
        // 二、巨核像彈珠一樣在四根線圈柱之間彈，撞一根亮一根燈
        pace=1; Vector3[] way={core.root.localPosition,new(3.0f,3.0f,11.4f),new(-3.0f,2.6f,6.2f),new(3.0f,3.2f,5.9f),new(-3.0f,3.4f,11.2f),new(0,4.7f,8.6f)};
        for(int leg=0;leg<way.Length-1;leg++)
        {
            for(float t=0;t<1;t+=Step/(leg==4?.55f:.42f)) { core.root.localPosition=Vector3.Lerp(way[leg],way[leg+1],t)+Vector3.up*Mathf.Sin(t*Mathf.PI)*.6f; core.root.localRotation*=Quaternion.Euler(Step*520,Step*240,0); core.root.localScale=Vector3.one*Mathf.Lerp(1,.62f,(leg+t)/5); Lift(crates); if(Random.value<Step*40) lab.Puff(lab.smoke,core.root.position,1); Shoot(new Vector3(0,1.5f,1.2f),Vector3.Lerp(new Vector3(0,2.6f,8.6f),core.root.localPosition,.55f),Step,5,72); yield return null; }
            if(leg<4) { int post=new[]{3,0,1,2}[leg]; lab.Zap(post); var at=lab.transform.TransformPoint(U(M.Pillars[post])+Vector3.up*2); sound.At(at,"zap",1.4f); sound.At(at,"crash",1.1f); Spark(lab.stars,at,24); shake=.8f; ui.hud.Flash(new Color(1,.95f,.8f,.22f)); }
        }
        // 三、吞吞張大嘴，一口吞下
        Vector3 a=core.root.localPosition, end=gulp.Mouth-lab.transform.position, ctl=(a+end)*.5f+Vector3.up*2.4f; gulp.Open(1);
        for(float t=0;t<1;t+=Step/.95f) { float k=t*t; core.root.localPosition=(1-k)*(1-k)*a+2*(1-k)*k*ctl+k*k*end; core.root.localRotation*=Quaternion.Euler(Step*700,Step*300,0); core.root.localScale=Vector3.one*Mathf.Lerp(.62f,.30f,k); Lift(crates); Shoot(new Vector3(1.6f,1.6f,3.0f),Vector3.Lerp(core.root.localPosition,end,.4f),Step,5,58); yield return null; }
        core.root.gameObject.SetActive(false); gulp.Chew(1.9f); sound.At(gulp.Mouth,"gulp",1.7f,.8f); Spark(lab.smoke,gulp.Mouth,50); shake=.7f;
        for(float t=0;t<1.9f;t+=Step) { gulp.swell=.34f*Mathf.SmoothStep(0,1,t)*(1+.12f*Mathf.Sin(t*24)); foreach(var c in crates) c.pos.Y=Mathf.Max(0,c.pos.Y-Step*4); Shoot(new Vector3(5.9f,1.7f,2.7f),end+Vector3.down*.2f,Step,4,54); yield return null; }
        // 四、吐出一顆大金電池，飛進主機嘴裡，整棟樓亮起來
        var star=lab.Copy("CellGood",lab.transform); star.localScale=Vector3.one*2.4f; sound.At(gulp.Mouth,"spit",1.7f,.8f); gulp.Open(1); a=end; end=TechLab.Mouth+Vector3.forward*.4f; ctl=(a+end)*.5f+Vector3.up*4;
        for(float t=0;t<1;t+=Step/1.2f) { float k=Mathf.SmoothStep(0,1,t); gulp.swell=Mathf.MoveTowards(gulp.swell,0,Step*2); star.localPosition=(1-k)*(1-k)*a+2*(1-k)*k*ctl+k*k*end; star.localRotation=Quaternion.Euler(90+t*360,90,0); if(Random.value<Step*30) lab.Puff(lab.stars,star.position,1); Shoot(new Vector3(0,1.7f,5.4f),Vector3.Lerp(star.localPosition,new Vector3(0,3.2f,16.5f),k),Step,4,62); yield return null; }
        gulp.Open(0); star.localRotation=Quaternion.Euler(90,180,0); lab.clean=1; lab.mood=8; Spark(lab.smoke,lab.transform.TransformPoint(new Vector3(0,4.6f,16.3f)),40); for(int i=0;i<3;i++) lab.lit[i]=1; lab.party=1; shake=.4f;
        float[] x={-3.2f,3.4f,-1.7f,0,1.9f}, zz={10.2f,10.4f,11.4f,9.0f,11.4f}; for(int i=0;i<5;i++) { var b=sim.bots[i]; b.home=new(x[i],0,zz[i]); b.Set(Mode.Fixed); }
        sound.Play("fanfare"); Shout("淨化完成！",mint,3); Say("主機恢復正常，機器人們在慶祝",4);
        for(float t=0;t<5.4f;t+=Step) { if(t>2.2f) lab.mood=9; for(int i=0;i<5;i++) { var b=sim.bots[i]; var to=b.home-b.pos; to.Y=0; b.vel=to*2.4f; b.pos+=b.vel*Step; if(i!=3) b.pos.Y=Mathf.Abs(Mathf.Sin(t*5+i))*.28f; else b.lift=.5f; b.yaw=i==1?b.yaw+Step*240:TugSim.Toward(b.yaw,180+18*Mathf.Sin(t*4+i),Step*300); } float s=Mathf.Lerp(-.5f,.5f,t/5.4f); Shoot(new Vector3(s*5,1.8f,4.2f),new Vector3(0,2.3f,14),Step,2.4f,60); yield return null; }
        ui.hud.dark=true; yield return Wait(1.1f); ended=true; done(true);
    }
    void Lift(System.Collections.Generic.List<TugCrate> crates) { foreach(var c in crates) { c.pos.Y=1.4f+.35f*Mathf.Sin(Time.time*3+c.id); c.vel=new(4*Mathf.Sin(Time.time*3+c.id),0,4*Mathf.Cos(Time.time*2+c.id)); } }

    // ---------------------------------------------------------------- 要說的話
    void Say(string text,float seconds) { if(string.IsNullOrEmpty(text)) return; warn=Touch(text); tipLock=seconds; }

    void Hud(float dt)
    {
        tipLock-=dt; ui.hud.Say(tipLock>0?warn:Touch(Hint())); var s=sim;
        ui.Bots(k => { var b=s.bots[(int)k]; return b.mode is Mode.Fixed or Mode.Gather||!b.infected?2:b.mode==Mode.Off?1:0; },s.save switch{Save.Lab=>Kind.Push,Save.Ram=>Kind.Ram,Save.Crane=>Kind.Crane,Save.Well or Save.Disc=>Kind.Spin,Save.Track or Save.Flip=>Kind.Flip,_=>null},dt);
        ui.Pole(s.canFlip&&!finale,s.pole,dt);
        var h=s.hooked; verb="";
        if(h!=null)
        {
            var best=U(s.Best); var local=Quaternion.Euler(0,-s.yaw,0)*best; pullAngle=Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg; pullGood=Mathf.Clamp01(Vector3.Dot(U(s.input),best)*1.2f);
            verb=s.finalYank?Thumbs.Say("空白鍵！","猛拽！"):h.Poled&&h.pole==s.pole?Thumbs.Say("換極！右鍵","換極！"):h.act==Act.Tired?"猛拽！":h.act is Act.Surge or Act.Warn?"放鬆":"拉！";
        }
        int way=0; bool hot=false;
        if(h==null && !finale && s.held==null && s.scene<0 && s.ferry<0 && s.zip<=0 && intro<=0 && s.Aim(out var what,out _))
        {
            hot=true; int p=what switch{TugCrate c=>c.pole,TugSlider c=>c.pole,TugCart c=>c.pole,Ring c=>c.pole,int c=>TugSim.PlatePole(c),string c=>c=="bridge"?TugSim.BridgePole:c=="sled"?TugSim.SledPole:TugSim.FerryPole,System.Numerics.Vector3 c=>s.PillarPole(Array.IndexOf(M.Pillars,c)),TugBot { Poled: true } c=>c.pole,_=>-1};
            if(p>=0 && s.canFlip) way=p==s.pole?-1:1;
        }
        ui.Aim(way,hot,s.canFlip?Color.Lerp(MagnetGun.Pole(s.pole),Color.white,.35f):new Color(1,1,1,.6f));
        ui.Tug(h!=null,h!=null?h.progress:0,h!=null?h.notch:0,pullAngle,pullGood,verb,s.held==null||finale?0:s.held.good?2:1,dt);
    }

    string Hint()
    {
        var s=sim; if(intro>0||finale||s.scene>=0||s.hooked!=null||s.ferry>=0||s.zip>0) return "";
        if(s.held!=null) return s.held.good?"對準停機的機器人按左鍵，把好電池裝回去":"對準吞吞按左鍵，把紫電池丟進它嘴裡";
        foreach(var i in s.items) if(i.state==TugItem.OnPad) return s.Stage==Room.Lab?"充電座上有好電池，對準它按住左鍵吸過來":"吞吞的舌頭上有好電池，按住左鍵吸過來";
        foreach(var i in s.items) if(i.state==TugItem.Loose) return "地上有電池，對準它按住左鍵吸回來";
        foreach(var b in s.bots) if(b.mode==Mode.Off) return "等吞吞吐出好電池";
        bool same(int pole) => s.pole==pole;
        switch(s.save)
        {
            case Save.Lab: return "繞到阿推背後，對準紫電池按住左鍵";
            case Save.Teach:
                if(s.pos.X>-9.2f) return "走進左邊打開的門";
                if(!s.sliders[0].set) return same(1)?"藍槍對藍磁鐵會推開，按右鍵換成紅的":"箭頭指向你：用紅槍把藍磁鐵吸過來";
                if(!s.sliders[1].set) return same(1)?"箭頭指向前方：用同色把它推過去":"箭頭指向前方：要用推的，按右鍵換極";
                return "往前走";
            case Save.Ram: return s.bots[2].Stunned?"衝衝撞暈了！鉤住牠背後的電池":"站到貨箱後面，引衝衝撞上去。貨箱可以吸過來";
            case Save.Crane:
                if(!s.Fixed(Kind.Crane)) return s.bots[3].mode is Mode.Stoop?"吊吊下來了！鉤住牠頭頂的電池":s.bots[3].mode==Mode.Notice?"準備好，牠要下來了":"把貨箱拖到橘色軌道下面，引吊吊下來";
                return !s.open[3]?"":s.Stepped?"踩上貨箱，走進上面的門":"把一個貨箱推進黃框，當台階";
            case Save.Well:
                if(!s.bridgeDown) return same(TugSim.BridgePole)?"橋上是藍磁鐵，按右鍵換成紅的":"按住左鍵把鐵橋拉下來，往後走更快";
                if(s.safe<M.PostPlat) return s.pos.X>-46?"過橋":same(0)?"紅磁環要用藍槍吸，按右鍵換極":"磁環固定在柱子上，吸住它，飛的是你";
                if(s.safe==M.PostPlat) return same(1)?"藍磁環要用紅槍吸，按右鍵換極":"再吸住下一個磁環";
                return s.sledDocked?"走到圓盤上":!s.riding?"站到磁浮台上":same(TugSim.SledPole)?"回頭對準牆上的紅磁鐵，用同色把自己推過去":"回頭看牆上的紅磁鐵。要用推的，按右鍵換極";
            case Save.Disc: if(s.Fixed(Kind.Spin)) return s.pos.Y<2?"走進測試跑道":!s.FerryReady?"":same(TugSim.FerryPole)?"吊吊拿著紅磁環，按右鍵換成藍的":"吸住吊吊手上的磁環，讓牠載你過去"; return s.bots[1].mode==Mode.Dizzy?"轉轉頭暈了！快鉤住它頭頂後面的紫電池":"轉轉轉太快接不上，等它轉到頭暈";
            case Save.Track: return s.open[4]?"推車都停好了，往前走":"推車是什麼顏色，就用什麼顏色推回去";
            case Save.Flip: return s.Fixed(Kind.Flip)?"回主機室":"翻翻正面是什麼顏色，就用另一個顏色吸牠頭上的電池";
        }
        return s.foe switch
        {
            Foe.Puff or Foe.Volley => "躲到貨箱或柱子後面",
            Foe.Open => "用不同色把兩片護板拔掉",
            Foe.Bare or Foe.Choke => "對準巨核的臉按住左鍵，拔！",
            Foe.Duel => "看主機兩側的牌子，用另一個顏色鉤住巨核",
            Foe.Breath or Foe.Inhale => s.moored>=0?"抓緊！":"用不同色的磁束抓住線圈柱",
            _ => ""
        };
    }
}
}
