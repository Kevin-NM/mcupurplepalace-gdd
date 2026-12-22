using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;
using Random = UnityEngine.Random;

namespace MingChuan.Level14_Garden
{
/// 14 明園《四季轉盤：跨季紙雕園》。第一人稱，一鍵把整座庭園翻成另一個季節。
/// 冬天池塘能走、春天藤蔓成梯、夏天荷葉撐高、秋風吹走落葉；四片花瓣都要靠換季才拿得到，插回櫻花樹就淨化。
public sealed class SeasonGardenGame : MonoBehaviour, ILevel
{
    internal enum Mode { Intro, Play, Bloom }
    const float Cooldown=.95f;
    static readonly V Start_=new(0,0,-14.5f), Tree=new(-5.2f,0,-7), Beside=new(-2.2f,0,-10.4f);
    Action<bool> done;
    internal GardenStage stage; internal SeasonClock clock; internal GardenGround ground; internal GardenWalker who;
    internal GardenHud hud; internal GardenSounds sound; internal SeasonDial dial; internal Heron heron;
    internal VineClimb cliff, tower; internal readonly List<Lotus> lotuses=new(); internal BalanceDoor balance; internal readonly Petal[] petals=new Petal[4];
    internal Mode mode; internal int season=3, queued=-1, turns, falls, resets, placed; internal bool finished;
    readonly Bouncy[] bloom={new(),new(),new(),new()}; readonly int[] asked=new int[4]; float pink;
    PalaceMusic music; Camera eye; float wait, time, sayClock, punch, idle, lastYaw, sproutAt; string said=""; int lesson;

    public void Begin(Action<bool> finish)
    {
        done=finish; transform.position=new V(2400,200,0);
        clock=new SeasonClock(transform); var map=JsonUtility.FromJson<GardenLayout>(Resources.Load<TextAsset>("GardenLayout").text); ground=new GardenGround(map,clock);
        stage=gameObject.AddComponent<GardenStage>(); stage.Build(clock,ground); eye=stage.view;
        cliff=new VineClimb(stage,clock,ground,"VineA",3,0,"stepA",a=>(new V(a.x,a.y,a.z+.50f),180));
        var hub=ground.Spot("roof0").At; tower=new VineClimb(stage,clock,ground,"VineB",7,5,"stepB",a=>{ var o=new V(a.x-hub.x,0,a.z-hub.z).normalized; return (new V(a.x,a.y,a.z)-o*.50f,Mathf.Atan2(o.x,o.z)*Mathf.Rad2Deg); });
        foreach(var n in new[]{"leaf0","leaf1"}) { var a=ground.Spot(n); lotuses.Add(new Lotus(stage,clock,ground,a.At,a.r,a.y,true,lotuses.Count)); }
        foreach(var (x,z,r,h) in new[]{(-7.6f,1.6f,.50f,.62f),(-6.7f,.9f,.36f,.34f),(-1.4f,1.2f,.42f,.50f),(3.2f,.6f,.55f,.70f),(4.2f,1.5f,.38f,.42f),(8.4f,2.4f,.52f,.66f),(9.2f,3.4f,.36f,.36f),(-9.6f,8.4f,.56f,.80f),(-8.4f,9.4f,.40f,.50f),(-3.6f,13.0f,.55f,.72f),(-2.4f,13.9f,.38f,.40f),(6.6f,14.0f,.50f,.62f),(9.8f,12.6f,.46f,.52f),(-3.0f,6.6f,.40f,.44f)}) lotuses.Add(new Lotus(stage,clock,ground,new V(x,0,z),r,h,false,lotuses.Count));
        balance=new BalanceDoor(stage,clock,ground); for(int i=0;i<4;i++) { petals[i]=new Petal(stage,ground,i); petals[i].Landed=Slotted; }
        who=new GardenWalker(ground); who.Place(Start_,0);
        dial=new GameObject("Dial").AddComponent<SeasonDial>(); dial.transform.SetParent(transform,false); dial.Build(stage,eye.transform,season); dial.away=true;
        heron=new GameObject("Heron").AddComponent<Heron>(); heron.transform.SetParent(transform,false); heron.Build(stage,clock);
        sound=new GameObject("Sounds").AddComponent<GardenSounds>(); sound.transform.SetParent(transform,false); sound.Build();
        hud=new GameObject("Garden HUD",typeof(RectTransform)).AddComponent<GardenHud>(); hud.transform.SetParent(transform,false); hud.Build("WASD 移動　空白鍵 跳　1–4／滾輪 換季　E 互動　H 問阿鷺　R 回櫻花樹　Esc 暫停");
        Hooks(); music=FindFirstObjectByType<PalaceMusic>(); if(music) music.Duck(.8f);
        Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false; Blossom(0); StartCoroutine(Intro());
    }

    void Hooks()
    {
        who.Stepped=f=>sound.Play(StepSound(f),.34f,0,Random.Range(.92f,1.08f)); who.Landed=f=>{ sound.Play("land",.5f); if(f is Floor.Land or Floor.Ice) PaintedStage.Burst(stage.dust,World(who.pos),5); }; who.Jumped=()=>sound.Play("jump",.6f);
        who.Splashed=()=>{ falls++; sound.Play("splash",1); PaintedStage.Burst(stage.splash,World(new V(who.pos.x,-.2f,who.pos.z)),36); };
        who.Returned=()=>{ sound.Play("back",.8f); Tell("掉進池塘了，阿鷺把你撈回岸邊",2.4f); PaintedStage.Burst(stage.splash,World(who.pos+V.up*.3f),12); };
        Action<V> sprout=p=>{ PaintedStage.Burst(stage.bits[0],World(p),6); if(time-sproutAt>.05f) { sproutAt=time; sound.Play("sprout",Mathf.Clamp(5/(2+(p-who.pos).magnitude),.12f,.9f),Pan(p),1+p.y*.07f); } }; cliff.Popped=sprout; tower.Popped=sprout;
        for(int i=0;i<2;i++) { var l=lotuses[i]; l.Lifted=()=>{ sound.Play("lift",who.on==l.pad?1:.25f,Pan(l.at)); PaintedStage.Burst(stage.splash,World(l.at),20); }; }
        balance.Blown=()=>{ sound.Play("whoosh",.9f,Pan(new V(-11.9f,0,-1.7f))); PaintedStage.Burst(stage.bits[2],World(new V(-11.9f,.4f,-1.7f)),60); }; balance.Rumble=()=>sound.Play("rumble",.8f,Pan(new V(-16.5f,0,3))); balance.Thud=()=>{ sound.Play("thud",.7f,Pan(new V(-16.5f,0,3))); PaintedStage.Burst(stage.dust,World(new V(-16.5f,balance.opening,2.8f)),14); };
    }
    string StepSound(Floor f) => f switch{ Floor.Ice=>"ice", Floor.Stone=>"stone", Floor.Wood=>"wood", Floor.Roof=>"tile", Floor.Leaf=>"leaf", _=>clock.At(who.pos) switch{2=>"crisp",3=>"snow",_=>"grass"} };
    V World(V p) => transform.TransformPoint(p);
    float Pan(V p) { var d=World(p)-eye.transform.position; return V.Dot(d.normalized,eye.transform.right)*.7f; }
    void Tell(string text,float seconds) { said=text; sayClock=seconds; }

    // ---------------------------------------------------------------- 開場與結尾
    IEnumerator Intro()
    {
        mode=Mode.Intro; bool titled=false; V a=new(0,1.75f,-25.2f), b=who.Head;
        for(float t=0;t<4.2f;t+=Time.deltaTime)
        {
            var k=Keyboard.current; if(t>.6f && k!=null && !LevelPause.Frozen && (k.spaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame || k.digit1Key.wasPressedThisFrame)) t=Mathf.Max(t,3.6f);
            if(t>2.2f && !titled) { titled=true; hud.Title("明園","四季轉盤：跨季紙雕園",3.2f); }
            float s=Mathf.SmoothStep(0,1,t/4.2f); eye.transform.localPosition=V.Lerp(a,b,s); eye.transform.localRotation=Quaternion.Euler(Mathf.Lerp(1.5f,0,s),0,0); yield return null;
        }
        dial.away=false; mode=Mode.Play; hud.Show(true); lesson=0;
    }

    IEnumerator Bloom()
    {
        mode=Mode.Bloom; hud.Show(false); hud.hud.Say(""); dial.away=true; queued=-1; yield return Wait(.55f);
        if(music) music.Duck(1); sound.Play("bloom",1.1f); var from=eye.transform.localPosition; var turn=eye.transform.localRotation; V to=new(-1.0f,11.8f,-21.5f); var look=Quaternion.LookRotation(new V(0,2.5f,3.5f)-to); bool turned=false;
        for(float t=0;t<7.4f;t+=Time.deltaTime)
        {
            float s=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/2.7f)); eye.transform.localPosition=V.Lerp(from,to,s)+new V(Mathf.Sin(t*.35f)*.8f*s,2.2f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/2.7f)),0); eye.transform.localRotation=Quaternion.Slerp(turn,look,Mathf.SmoothStep(0,1,Mathf.Clamp01(t/2.2f)));
            eye.fieldOfView=Mathf.Lerp(66,60,s); stage.haze=Mathf.MoveTowards(stage.haze,0,Time.deltaTime); stage.shine=s;
            if(t>1.7f && !turned) { turned=true; clock.Begin(SeasonClock.All,Tree+V.up); turns++; season=4; sound.Play("turn0",.5f); for(int k=0;k<4;k++) PaintedStage.Burst(stage.bits[k],World(Tree+V.up*(3+k)),70); hud.Title("四季同綻","櫻花開了，明園的紫霧散了",5.0f); }
            if(t>1.9f) { pink=Mathf.MoveTowards(pink,1.7f,Time.deltaTime*1.3f); if(Random.value<Time.deltaTime*7) PaintedStage.Burst(stage.bits[0],World(Tree+new V(Random.Range(-3f,3f),Random.Range(4f,7f),Random.Range(-3f,3f))),14); if(Random.value<Time.deltaTime*4) PaintedStage.Burst(stage.sparkle,World(new V(Random.Range(-14f,14f),Random.Range(.5f,5f),Random.Range(-10f,14f))),8); }
            yield return null;
        }
        hud.hud.dark=true; yield return Wait(1.0f); if(!finished) { finished=true; done(true); }
    }
    static IEnumerator Wait(float s) { for(float t=0;t<s;t+=Time.deltaTime) yield return null; }

    // ---------------------------------------------------------------- 換季
    /// 冷卻中按的最後一個季節會記住，時間到自動轉。
    internal void Ask(int s)
    {
        if(s==season) { queued=-1; if(wait<=0) { dial.Bump(); sound.Play("tick",.6f); } return; }
        if(wait>0) { queued=s; return; }
        Turn(s);
    }
    void Turn(int s)
    {
        season=s; queued=-1; wait=Cooldown; turns++; stage.Sweep(s); clock.Begin(s,who.pos+V.up*.5f); dial.Turn(s); sound.Play("turn"+s,1); punch=1; PaintedStage.Burst(stage.bits[s],World(who.pos+Quaternion.Euler(0,who.yaw,0)*V.forward*1.6f),26);
        if(lesson==0) { lesson=1; Tell("一轉就換季！1 春　2 夏　3 秋　4 冬，滾輪也能轉",5.5f); }
    }

    // ---------------------------------------------------------------- 花瓣
    void Blossom(float dt)
    {
        var v=Vector4.zero; for(int i=0;i<4;i++) { bloom[i].Tick(petals[i]!=null && petals[i].state==Petal.State.Set?1:0,dt,42,6.5f); v[i]=Mathf.Max(0,bloom[i].x); }
        Shader.SetGlobalVector("_GardenBloom",v); Shader.SetGlobalFloat("_GardenPink",pink);
    }
    void Grab(Petal p) { p.Grab(); hud.Petal(p.season,1); sound.Play("petal",1); PaintedStage.Burst(stage.sparkle,World(p.At),26); dial.Bump(); Tell(Held()==4-placed?"四片到齊了！帶回櫻花樹":$"找到{SeasonClock.Names[p.season]}之花瓣！帶回櫻花樹旁的石座",3.2f); }
    internal int Held() { int n=0; foreach(var p in petals) if(p.state==Petal.State.Held) n++; return n; }
    IEnumerator Offer() { foreach(var p in petals) if(p.state==Petal.State.Held) { p.Return(Hand()); sound.Play("petal",.4f,0,1.2f); yield return Wait(.28f); } }
    void Slotted(Petal p)
    {
        placed++; hud.Petal(p.season,2); sound.Play("slot",1); punch=.7f; stage.haze=1-placed*.25f; PaintedStage.Burst(stage.sparkle,World(p.At),30); PaintedStage.Burst(stage.bits[p.season],World(Tree+V.up*4.6f),60);
        Tell(placed<4?$"枝頭開花了，紫霧散了一些！還差 {4-placed} 片":"",3.0f); if(placed==4 && mode==Mode.Play) StartCoroutine(Bloom());
    }
    V Hand() => transform.InverseTransformPoint(dial.Tip);
    bool AtTree => new Vector2(who.pos.x-Tree.x,who.pos.z-Tree.z).magnitude<4.3f && who.pos.y<1;

    // ---------------------------------------------------------------- 阿鷺的提示
    static readonly V[] Place={new(14,0,-7),new(0,0,7),new(-13,0,-.5f),new(-8,0,2)};
    int Nearest() { int best=-1; float d=1e9f; for(int i=0;i<4;i++) if(petals[i].state==Petal.State.Waiting) { float q=(Place[i]-who.pos).sqrMagnitude; if(q<d) { d=q; best=i; } } return best; }
    void Hint()
    {
        int k=Nearest(); heron.Talk(); sound.Play("croak",.9f,Pan(heron.At)); if(k<0 || Held()>0 && AtTree) { Tell("阿鷺：把花瓣插回櫻花樹旁的石座吧",4); return; }
        bool more=asked[k]++%2==1; string s=k switch
        {
            0=>more?"到了春天，花苞會撐成一階一階的葉子。按 1 再爬":"岩壁上的枯藤還留著花苞呢",
            3=>more?"冬天踩著冰，站到岩柱旁的大荷葉上，再按 2":"冰裡凍著一片大荷葉。夏天它會長得好高",
            2=>!balance.blown?more?"按 3，讓秋風把落葉吹開":"石門的繩子，另一頭埋在落葉堆裡":more?"雪也有重量。按 4，讓雪積滿石碗":"石碗一重，門就升起來。可是你一走開……",
            _=>more?"冬天走冰站上亭子西邊的荷葉，按 2 升上屋簷，再按 1 爬藤":"亭子裡的屏風，畫的就是上屋頂的路"
        };
        Tell("阿鷺："+s,6);
    }

    void Restart()
    {
        resets++; hud.hud.Flash(new Color(1,.92f,.96f,1)); who.Place(Beside,Mathf.Atan2(Tree.x-Beside.x,Tree.z-Beside.z)*Mathf.Rad2Deg);
        sound.Play("back",.8f); Tell("回到櫻花樹。花瓣都還在",2.2f);
    }

    // ---------------------------------------------------------------- 每一格
    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => finished;
    bool ILevel.Cleared => mode==Mode.Bloom;
    string ILevel.LeaveNote => "離開的話，收集到的花瓣要重新找";
    void ILevel.Leave() { bool won=((ILevel)this).Cleared; finished=true; done(won); }

    void Update()
    {
        float dt=Mathf.Min(Time.deltaTime,.05f); var k=Keyboard.current; if(k==null || finished) return;
        time+=dt; clock.Tick(dt); var mouse=Mouse.current; bool play=mode==Mode.Play;
        if(play)
        {
            var look=mouse?.delta.ReadValue()??Vector2.zero; who.yaw+=look.x*.11f; who.pitch=Mathf.Clamp(who.pitch-look.y*.11f,-75,75);
            wait-=dt; if(k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) Ask(0); if(k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) Ask(1); if(k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) Ask(2); if(k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame) Ask(3);
            float wheel=mouse?.scroll.ReadValue().y??0; if(Mathf.Abs(wheel)>.01f && wait<=Cooldown-.18f) Ask(((queued>=0?queued:season)+(wheel>0?1:3))%4);
            if(queued>=0 && wait<=0) Turn(queued);
        }
        cliff.Tick(dt); tower.Tick(dt); foreach(var l in lotuses) l.Tick(dt,time); balance.Tick(dt,who);
        if(play)
        {
            if(k.rKey.wasPressedThisFrame) Restart();
            var move=new Vector2(k.dKey.ReadValue()-k.aKey.ReadValue()+k.rightArrowKey.ReadValue()-k.leftArrowKey.ReadValue(),k.wKey.ReadValue()-k.sKey.ReadValue()+k.upArrowKey.ReadValue()-k.downArrowKey.ReadValue());
            who.Tick(dt,move,k.spaceKey.wasPressedThisFrame); idle=move.sqrMagnitude>.01f?0:idle+dt; eye.transform.localPosition=who.Head; eye.transform.localRotation=Quaternion.Euler(who.pitch,who.yaw,0);
            foreach(var p in petals) if(p.Near(who.pos) && who.sink<=0) Grab(p);
            Interact(k,mouse);
        }
        punch=Mathf.MoveTowards(punch,0,dt*2.6f); if(mode!=Mode.Bloom) eye.fieldOfView=66+7*Mathf.Sin(Mathf.PI*punch*punch);
        hud.Under(who.sink>0?Mathf.Clamp01((.55f-who.sink)*4):0);
        foreach(var p in petals) p.Tick(dt,time,Hand()); Blossom(dt);
        int spot=Nearest() switch{0=>1,3=>2,2=>3,1=>4,_=>0}; if(play && Held()>0 && AtTree) spot=0; heron.Want(spot,eye.transform.localPosition,transform.InverseTransformDirection(eye.transform.forward)); heron.Tick(dt,time,eye.transform.localPosition,mode==Mode.Bloom);
        dial.Tick(dt,who.stride,Mathf.DeltaAngle(lastYaw,who.yaw)); lastYaw=who.yaw; stage.Tick(dt,eye.transform.position); sound.Mood(clock.to,dt); hud.Tick(dt);
    }

    void Interact(Keyboard k,Mouse mouse)
    {
        bool use=k.eKey.wasPressedThisFrame || mouse?.leftButton.wasPressedThisFrame==true; sayClock-=dt_; string tip="";
        var d=heron.At+V.up*.8f-who.Head; bool bird=d.magnitude<2.7f && V.Angle(transform.InverseTransformDirection(eye.transform.forward),d)<34;
        if(k.hKey.wasPressedThisFrame) Hint();
        else if(Held()>0 && AtTree) { tip="按 E 把花瓣插回石座"; if(use) StartCoroutine(Offer()); }
        else if(bird) { tip="按 E 問阿鷺"; if(use) Hint(); }
        if(lesson==0) tip="按 1，把冬天轉成春天";
        else if(tip=="" && sayClock<=0 && lesson==1) { lesson=2; Tell("找回四片花瓣，插回左前方的櫻花樹",5); }
        else if(tip=="" && sayClock<=0 && idle>22) tip="卡住了嗎？按 H 問阿鷺";
        bool offer=Held()>0 && AtTree; hud.hud.Say(sayClock>0 && lesson>0 && !offer?said:tip);
    }
    static float dt_ => Mathf.Min(Time.deltaTime,.05f);

    void OnDestroy() { if(music) music.Duck(1); }
}
}
