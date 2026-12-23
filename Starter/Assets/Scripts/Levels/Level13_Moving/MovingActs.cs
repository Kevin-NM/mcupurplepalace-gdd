using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;
using C = UnityEngine.Vector3Int;
using Random = UnityEngine.Random;

namespace MingChuan.Level13_Moving
{
/// 裝箱之外的段落：找貓、送貨的路、壓蓋子與開窗、新家與收場，還有每個地方藏著的一張老照片。
public sealed partial class MovingDayGame
{
    // ---------------------------------------------------------------- 老照片（額外收集，不影響過關）
    static readonly V[] PhotoAt={new(-2.42f,.22f,2.45f),new(.15f,.22f,2.75f),new(-2.4f,.22f,2.35f),new(-2.7f,.28f,1.95f),new(-2.42f,.22f,2.6f)};
    static readonly string[] PhotoLine={"大一的第一張合照，大家都還很客氣","樓梯間的恐龍社團，成員三人，活動一次","冬至湯圓吃到吐的那天","一鵝考到駕照那天，車上全是羽毛","畢業旅行。說好五年後再去一次"};
    Transform photo; float photoSpin;
    internal int PhotoCount { get { int n=0; for(int i=0;i<5;i++) n+=kept.photos>>i&1; return n; } }
    void Photos()
    {
        if(photo) Destroy(photo.gameObject); photo=null; int k=(int)yard.place; if((kept.photos>>k&1)!=0) return;
        photo=yard.Copy("Photo"+k,transform); photo.localPosition=PhotoAt[k]; photo.localScale=V.one*1.25f;
    }
    void PhotoTick(float dt)
    {
        if(!photo) return; photoSpin+=dt; photo.localPosition=PhotoAt[(int)yard.place]+V.up*(.05f+.05f*Mathf.Sin(photoSpin*2.2f)); photo.localRotation=Quaternion.Euler(14,Mathf.Sin(photoSpin*1.4f)*26,5);
        if(mode==Mode.Pack && Mathf.Repeat(photoSpin,2.6f)<dt) PaintedStage.Burst(yard.stars,photo.position+V.up*.2f,3);
    }
    /// 點到照片就收起來。
    bool Snap(Ray local)
    {
        if(!photo || !new Bounds(photo.localPosition,V.one*.62f).IntersectRay(local)) return false;
        int k=(int)yard.place; kept.photos|=1<<k; PaintedStage.Burst(yard.stars,photo.position,22); Destroy(photo.gameObject); photo=null;
        sound.Play("photo",1); hud.Pop($"老照片 {PhotoCount}／5",PackHud.Orange,1.3f); Tell(PhotoLine[k],3.6f); return true;
    }

    // ---------------------------------------------------------------- 找貓
    static readonly V[] HideAt={new(-2.95f,.02f,.75f),new(-1.85f,.02f,-.80f),new(0,.435f,.05f),new(1.85f,.02f,-.80f),new(2.95f,.02f,.75f)};
    static readonly string[] Stolen={"膠帶台","封箱章","312 室的鑰匙"}; static readonly string[] StolenModel={"TapeGun","Stamper","MoveStar"};
    internal CatHunt hunt; internal SleepyCat stray; readonly List<Transform> hides=new(); readonly List<float> shakes=new(); Transform tail; float tailClock; int pointed=-1;
    internal int found, wrong;

    IEnumerator Hunt()
    {
        mode=Mode.Intro; hud.Play(false); Clear(); yard.Frame(new V(0,.55f,.2f),7.6f,40,0,38,2.4f);
        hides.Clear(); shakes.Clear();
        for(int i=0;i<HideAt.Length;i++) { var b=yard.Copy("HideBox",transform); b.localPosition=HideAt[i]; b.localRotation=Quaternion.Euler(0,(i-2)*-9,0); hides.Add(b); shakes.Add(0); sound.Play("hop",.5f); yield return Wait(.09f); }
        tail=yard.Copy("TailTip",transform); tail.gameObject.SetActive(false);
        stray=new GameObject("Stray cat").AddComponent<SleepyCat>(); stray.transform.SetParent(transform,false); stray.Build(yard); stray.NoBed(); stray.awake=true; stray.transform.localPosition=HideAt[2]+V.up*.6f;
        sound.Play("meow",1); hud.Title("宿貓叼走了膠帶台！","看牠最後跳進哪一箱，再點那一箱",PackHud.Orange,2.8f); yard.Cheer(true); yield return Wait(1.6f); yard.Cheer(false); yield return Wait(.9f);
        hud.Controls("看準之後，左鍵點紙箱　H 提示　Esc 暫停"); hunt=new CatHunt(Random.Range(0,99999)); sound.Play("hop",.9f); mode=Mode.Hunt;
        while(!hunt.over) yield return null;
        mode=Mode.Intro; hud.Say(""); yield return Wait(.5f);
        stray.gameObject.SetActive(true); tail.gameObject.SetActive(false); stray.Hop(new V(0,.435f,-.1f),18,.6f); sound.Play("purr",1); yard.Cheer(true); hud.Title("全部找回來了","宿貓：「喵。」（牠只是想一起搬家）",PackHud.Leaf,2.3f); yield return Wait(2.2f); yard.Cheer(false);
        foreach(var h in hides) Destroy(h.gameObject); hides.Clear(); Destroy(tail.gameObject); Destroy(stray.gameObject); stray=null; hunt=null;
    }

    void HuntTick(Mouse m,float dt)
    {
        if(hunt==null || hunt.over) return; bool was=hunt.guessing;
        if(hunt.Tick(dt)) { shakes[hunt.at]=.4f; sound.Play(hunt.guessing?"flap":"hop",.8f,Pan(hides[hunt.at].position)); PaintedStage.Burst(yard.dust,hides[hunt.at].position+V.up*.5f,5); tailClock=0; if(!hunt.guessing) shakes[hunt.from]=.25f; }
        bool jumping=!hunt.guessing; stray.gameObject.SetActive(jumping);
        if(jumping)
        {
            float u=hunt.clock; V a=HideAt[hunt.from], b=HideAt[hunt.at]; stray.transform.localPosition=V.Lerp(a,b,u)+V.up*(.12f+4*u*(1-u)*1.05f);
            stray.transform.localScale=V.one*Mathf.Clamp01(Mathf.Min(u,1-u)*7+.25f); var d=b-a; stray.transform.localRotation=Quaternion.LookRotation(new V(d.x,0,d.z))*Quaternion.Euler(0,-90,0);
        }
        tailClock+=dt; bool peek=hunt.guessing && (Mathf.Repeat(tailClock,2.6f)>1.7f || tailClock>9); tail.gameObject.SetActive(peek);
        if(peek) { tail.localPosition=HideAt[hunt.at]+new V(.16f,.40f,.05f); tail.localRotation=Quaternion.Euler(0,0,16*Mathf.Sin(age*9)); }
        for(int i=0;i<hides.Count;i++) { shakes[i]=Mathf.Max(0,shakes[i]-dt); float w=shakes[i]>0?Mathf.Sin(shakes[i]*46)*7*shakes[i]:0; hides[i].localRotation=Quaternion.Euler(0,(i-2)*-9,w); hides[i].localScale=V.one*(pointed==i && hunt.guessing?1.07f:1); }
        if(sayClock<=0) hud.Say(hunt.guessing?"牠在哪一箱？點點看":"看好，牠要跳了……");
        if(Keyboard.current.hKey.wasPressedThisFrame && hunt.guessing) { tailClock=9.1f; hints++; sound.Play("hint",.9f); Tell("看，尾巴露出來了",3); }
        if(m==null) return; var ray=yard.Pointer(m.position.ReadValue()); pointed=-1; float best=99;
        for(int i=0;i<HideAt.Length;i++) if(new Bounds(HideAt[i]+V.up*.36f,new V(1.15f,.85f,1f)).IntersectRay(ray,out float s) && s<best) { best=s; pointed=i; }
        if(pointed<0 || !hunt.guessing || !m.leftButton.wasPressedThisFrame) return;
        int box=pointed, round=hunt.round; bool hit=hunt.Guess(box); shakes[box]=.5f; var top=hides[box].position+V.up*.6f; tail.gameObject.SetActive(false);
        if(hit) { found++; sound.Play("snug",1); sound.Play("meow",.7f,Pan(top)); PaintedStage.Burst(yard.stars,top,20); hud.Pop($"找回{Stolen[round]}！",PackHud.Leaf,1.2f); StartCoroutine(Loot(StolenModel[round],HideAt[box])); if(!hunt.over) Tell(round==0?"牠又跑了！這次快一點":"最後一次，看仔細",1.8f); }
        else { wrong++; sound.Play("poof",.9f,Pan(top)); PaintedStage.Burst(yard.smoke,top,14); var p=yard.Puff(HideAt[box]+V.up*.5f,.9f,transform); p.Hop(HideAt[box]+new V(0,.95f,0)); StartCoroutine(Fade(p)); Tell("噗！是一小團紫霧。宿貓又換了一箱，再看一次",2.2f); }
    }
    IEnumerator Fade(FoggyPuff p) { yield return Wait(.7f); if(p) p.Pop(); }
    IEnumerator Loot(string model,V at) { var t=yard.Copy(model,transform); for(float u=0;u<1;u+=Time.deltaTime/1.1f) { t.localPosition=at+V.up*(.5f+.9f*Mathf.Sin(u*Mathf.PI*.5f)); t.localRotation=Quaternion.Euler(0,360*u,0); t.localScale=V.one*(1.5f*Mathf.Clamp01((1-u)*5)); yield return null; } Destroy(t.gameObject); }

    // ---------------------------------------------------------------- 送貨的路
    internal RideSim ride; float debt, steerKey, gone, roadAge; FoggyPuff rider; readonly Dictionary<int,V> stowed=new(); readonly Transform[] strips=new Transform[3];
    const string RideKeys="A D 或 ← → 扶正貨物　也可以按住滑鼠左右半邊　Esc 暫停";

    /// 從中間接著玩：照解答把這一箱擺好。
    void Rebuild(int n)
    {
        Clear(); number=n; var b=boxes[n]; grid=new PackGrid(b); order.Clear(); given=kept.given;
        carton=new GameObject("Carton "+(n+1)).AddComponent<Carton>(); carton.transform.SetParent(transform,false); carton.spot=b.frame=="Van"?new V(0,.435f,0):MovingYard.TableTop; carton.Build(yard,b);
        for(int i=0;i<b.things.Length;i++) { var it=new GameObject(b.things[i].name).AddComponent<PackItem>(); it.transform.SetParent(carton.transform,false); it.Build(yard,b.things[i],i); items.Add(it); }
        foreach(var s in PackSolver.Find(b,grid,-1,-1,-1,8)??new List<Step>())
        {
            var d=grid.Try(s.id,s.turn,s.origin.x,s.origin.z); grid.Place(s.id,s.turn,d); order.Add(s.id); var it=items[s.id]; it.Turn(s.turn); it.tucked=d.into>=0;
            it.Rest(Carton.Seat(d.origin,PackGrid.Size(it.shape),grid.W,grid.D)+(it.tucked?V.up*.13f:V.zero));
        }
        foreach(var it in items) it.Press(grid.pressed[it.id]); placedCount=grid.PlacedCount;
    }

    /// 裝得越緊密，路上晃得越小。
    float Firm() { float s=0; int n=0; foreach(var p in grid.placed) if(p!=null) { s+=Snug(p); n++; } return n==0?0:s/n; }

    IEnumerator Ride()
    {
        mode=Mode.Intro; hud.Play(false); if(yard.place!=Place.Van) { yard.Go(Place.Van); Photos(); }
        if(!carton || !carton.Van) Rebuild(7);
        guide.transform.SetParent(transform,false); guide.Off(); if(photo) Destroy(photo.gameObject);
        hud.hud.dark=true; yield return Wait(.6f);
        yard.Roof(true); yard.Set(false); foreach(var f in yard.friends) f.gameObject.SetActive(false); yard.bear.gameObject.SetActive(false);
        orbit=0; yard.Frame(new V(0,.98f,.3f),6.6f,13,0,40,2.2f); yard.Cut(); carton.yaw=carton.yawGoal=0; carton.sealing=false;
        stowed.Clear(); foreach(var it in items) stowed[it.id]=it.goal;
        ride=new RideSim(Mathf.Clamp(kept.leg,0,2)){firm=Firm()}; gone=0; for(int i=0;i<ride.leg;i++) gone+=RideSim.Length[i];
        foreach(var it in items) if(it.thing.stop<=ride.leg) it.gameObject.SetActive(false);
        for(int i=0;i<strips.Length;i++) if(!strips[i]) { var m=yard.Guide(1,new Color(1,.80f,.18f,1)); m.SetFloat("_Fill",.85f); strips[i]=yard.Card("Bump",yard.Sheet(new(-3.3f,.03f,-.28f),new(3.3f,.03f,-.28f),new(3.3f,.03f,.28f),new(-3.3f,.03f,.28f)),m,transform).transform; }
        yard.Drive(gone,0); hud.hud.dark=false; sound.Play("engine",.8f);
        hud.Title("出發！","貨往哪一邊歪，就按另一邊扶正",PackHud.Orange,2.6f); hud.Controls(RideKeys); yield return Wait(2.3f);
        while(true)
        {
            Tell(ride.leg==0?"第一站：兔子的工作室":ride.leg==1?"第二站：頂樓的租屋":"最後一站：新家",2.4f); debt=0; mode=Mode.Ride;
            while(!ride.arrived && !ride.spilled) yield return null;
            mode=Mode.Intro; hud.Gauge(false);
            if(ride.spilled) { yield return Spill(); continue; }
            yield return Station(ride.leg+1);
            gone+=RideSim.Length[ride.leg]; if(ride.leg>=RideSim.Legs-1) break;
            ride.Begin(ride.leg+1); kept.leg=ride.leg;
        }
        kept.leg=0; yard.ClearFog(); foreach(var s in strips) if(s) s.gameObject.SetActive(false); if(rider) { rider.Pop(); rider=null; }
        hud.hud.dark=true; yield return Wait(.7f); yard.Set(true); hud.hud.dark=false; ride=null; Clear(); yard.Go(Place.Home); Photos(); Wide(1); yard.Cut(); yield return Arrive(Place.Home);
    }

    void RideTick(Keyboard k,Mouse m,float dt)
    {
        if(dt<=0) return; roadAge+=dt;
        steerKey=(k.dKey.isPressed || k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed || k.leftArrowKey.isPressed?1:0);
        if(steerKey==0 && m!=null && m.leftButton.isPressed) steerKey=m.position.ReadValue().x<Screen.width*.5f?-1:1;
        ride.steer=steerKey; debt+=dt;
        while(debt>=RideSim.Step) { debt-=RideSim.Step; ride.Tick(); foreach(var (kind,side) in ride.cues) Bump(kind,side); }
        ShowRide(ride.lean); yard.Drive(gone+ride.along,ride.Bend);
        int n=0; string next=""; foreach(var e in ride.Now)
        {
            float z=e.at-ride.along; if(e.kind==Road.Bump && n<strips.Length) { strips[n].gameObject.SetActive(z>-8 && z<45); strips[n].localPosition=new V(0,0,z); strips[n++].localRotation=Quaternion.identity; }
            if(next=="" && z>0 && z<13) next=e.kind==Road.Bump?"前面有減速丘":e.kind==Road.Curve?(e.side>0?"要左轉了，貨會往右倒":"要右轉了，貨會往左倒"):"紫霧想搭便車！";
        }
        for(;n<strips.Length;n++) strips[n].gameObject.SetActive(false);
        if(sayClock<=0) hud.Say(ride.fogSide!=0?$"按住 {(ride.fogSide>0?"A":"D")}，把紫霧甩下去":next!=""?next:Mathf.Abs(ride.lean)>.45f?$"往{(ride.lean>0?"右":"左")}歪了，按 {(ride.lean>0?"A":"D")}":"");
        hud.Gauge(true,$"第 {ride.leg+1} 站　還有 {Mathf.CeilToInt(ride.Left*8)} 公尺",ride.lean,.45f,"A","D");
        if(rider) rider.At(new V(ride.fogSide*.62f+ride.lean*.2f,.435f+.95f,-.45f));
        sound.rolling=.35f;
    }

    void Bump(Road kind,int side)
    {
        if(kind==Road.Bump) { yard.kick=.35f; carton.Jolt(.9f); sound.Play("stamp",.45f,0,.8f); foreach(var it in items) if(it.gameObject.activeSelf) it.Bounce(-.5f); PaintedStage.Burst(yard.dust,transform.TransformPoint(new V(0,.1f,-.7f)),8); }
        else if(kind==Road.Curve) sound.Play("spin",.6f,side*.4f);
        else if(side!=0) { if(rider) rider.Pop(); rider=yard.Puff(new V(side*4,.8f,1.5f),1.5f,transform); rider.Hop(new V(side*.62f,1.385f,-.45f)); sound.Play("fog",1,side*.4f); }
        else if(rider) { rider.Pop(); rider=null; popped++; sound.Play("poof",1); PaintedStage.Burst(yard.smoke,transform.TransformPoint(new V(0,1.4f,-.45f)),14); hud.Pop("甩掉了！",PackHud.Mist,.9f); }
    }

    void ShowRide(float lean) { carton.slope=-lean*3.5f; foreach(var it in items) it.sway=it.gameObject.activeSelf?lean:0; yard.Sway(lean,.012f*Mathf.Sin(roadAge*31)); }

    /// 掉了一箱：看它滾下去，畫面一暗，從這一段的起點再來。
    IEnumerator Spill()
    {
        sound.rolling=0; int side=ride.lean>0?1:-1; PackItem worst=null; foreach(var it in items) if(it.gameObject.activeSelf && (worst==null || it.goal.y*2+it.goal.x*side>worst.goal.y*2+worst.goal.x*side)) worst=it;
        if(rider) { rider.Pop(); rider=null; }
        if(worst) { worst.sway=0; worst.Adopt(home); worst.Toss(new V(side*2.9f,.05f,-.6f),0,()=>Settle(worst,1)); }
        sound.Play("oops",1); hud.Pop("哎呀，掉了一箱！",PackHud.Red,1.5f); Tell("一鵝學長：「呱！停車停車，撿起來就好。」",2.4f); yield return Wait(1.7f);
        hud.hud.dark=true; yield return Wait(.6f); ride.Again();
        if(worst) { worst.Adopt(carton.transform); worst.Rest(stowed[worst.id]); }
        ShowRide(0); yard.Drive(gone,0); hud.hud.dark=false; yield return Wait(.7f);
    }

    IEnumerator Station(int n)
    {
        sound.rolling=0; float from=ride.lean; for(float t=0;t<1;t+=Time.deltaTime/.35f) { ShowRide(from*(1-t)); yield return null; } ShowRide(0); if(rider) { rider.Pop(); rider=null; }
        hud.Say(""); sound.Play("honk",.8f); int side=1; var who=n==1?new[]{2}:n==2?new[]{0,1}:new[]{3,4};
        for(int i=0;i<who.Length;i++) { var f=yard.friends[who[i]]; f.gameObject.SetActive(true); f.transform.localPosition=new V(side*(2.7f+.9f*i),.06f,.5f+.5f*i); f.cheering=true; }
        hud.Title(n==1?"第 1 站　兔子的工作室":n==2?"第 2 站　頂樓的租屋":"第 3 站　新家",n==1?"兔子學姊：「一打開就拿得到，謝謝！」":n==2?"狐小紅：「樓上風好大！晚上去你家喔！」":"熊貓：「剩下的全是你的，搬上樓吧！」",PackHud.Leaf,2.5f);
        foreach(var it in items) if(it.thing.stop==n) { it.Adopt(home); var me=it; it.Toss(new V(side*(2.6f+.5f*(it.id%3)),.06f,-.5f+.45f*(it.id%2)),0,()=>Settle(me,.7f)); sound.Play("hop",.7f,.3f); yield return Wait(.30f); }
        yield return Wait(1.5f); foreach(var i in who) yard.friends[i].cheering=false;
        if(n<3) { hud.hud.dark=true; yield return Wait(.55f); foreach(var it in items) if(it.thing.stop==n) it.gameObject.SetActive(false); foreach(var i in who) yard.friends[i].gameObject.SetActive(false); hud.hud.dark=false; }
    }

    // ---------------------------------------------------------------- 最後一櫃：壓蓋子，再開窗
    internal LidPress lid; internal FoggyPuff big; Transform cloud; internal bool window, opened; float windowWait; readonly List<Transform> clasps=new();

    IEnumerator Lid()
    {
        mode=Mode.Intro; hud.Play(false); if(!carton) Rebuild(9);
        var c=carton; c.Face(); c.sealing=true; c.side=0; yard.Frame(new V(0,1.05f,.1f),5.3f,24,0,37,2.4f); sound.Play("flap",1); yield return Wait(.7f);
        foreach(var it in items) it.gameObject.SetActive(false);
        big=yard.Puff(new V(0,.3f,0),1,transform); big.scaleGoal=3.4f; big.At(MovingYard.TableTop+V.up*(c.Lid-.1f)); sound.Play("bigfog",1); yard.kick=.4f; for(int i=0;i<3;i++) PaintedStage.Burst(yard.smoke,big.transform.position+V.right*(i-1)*.5f,10);
        hud.Title("蓋子蓋不起來！","散掉的紫霧又擠成了一大團",PackHud.Mist,2.4f); yield return Wait(2.2f);
        lid=new LidPress(); hud.Controls("蓋子落下來的時候，按空白鍵或左鍵　Esc 暫停"); mode=Mode.Press;
        while(!lid.Over) yield return null;
        mode=Mode.Intro; c.top=0; hud.Gauge(false); hud.Say(""); yield return Wait(.5f);
        // 被擠出來，縮成一小團
        sound.Play("poof",1); PaintedStage.Burst(yard.smoke,big.transform.position,26); big.plump=0; big.scaleGoal=1.7f; big.Hop(new V(1.75f,0,.9f)); hud.Pop("關起來了！",PackHud.Leaf,1.3f); sound.Play("hooray",.9f); yard.Cheer(true); yield return Wait(1.3f); yard.Cheer(false);
        yard.Frame(new V(1.0f,1.15f,2.2f),6.6f,15,0,40,1.8f); Tell("紫霧縮成小小一團，看著窗外……",2.6f); yield return Wait(2.2f);
        Tell("狐小紅：「牠好像只是不想一個人留在宿舍。」",2.8f); yard.Speak("狐小紅"); yield return Wait(2.4f);
        window=true; opened=false; windowWait=0; hud.Controls("左鍵點窗戶，或按空白鍵　Esc 暫停"); mode=Mode.Press; while(!opened) yield return null; window=false; mode=Mode.Outro; kept.step=step+1;
        hud.Say(""); sound.Play("window",1); big.Hop(new V(2.1f,1.35f,4.2f)); yield return Wait(.45f); yard.ClearFog(); big.Pop(); sound.Play("sweep",1);
        cloud=yard.Copy("Cloudlet",transform); PaintedStage.Burst(yard.smoke,transform.TransformPoint(new V(2.1f,1.7f,4.1f)),20);
        for(float t=0;t<1;t+=Time.deltaTime/1.8f) { yard.dawn=Mathf.SmoothStep(0,1,t); cloud.localPosition=new V(2.1f,1.6f+.65f*Mathf.SmoothStep(0,1,t),4.0f); cloud.localScale=V.one*(1.5f*Mathf.Clamp01(t*3)); yield return null; }
        yard.dawn=1; hud.Pop("變成一朵小白雲了",PackHud.Leaf,1.6f); yield return Wait(1.3f);
    }

    void LidTick(Keyboard k,Mouse m,float dt)
    {
        bool hit=k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame, click=m!=null && m.leftButton.wasPressedThisFrame;
        if(window)
        {
            windowWait+=dt; hud.Say("打開窗戶，讓牠透透氣"); if(click && new Bounds(new V(2.1f,2.4f,4.6f),new V(2.9f,2.5f,1.2f)).IntersectRay(yard.Pointer(m.position.ReadValue()))) hit=true; if(hit || windowWait>14) opened=true; return;
        }
        if(lid==null || lid.Over) return; lid.Tick(dt); hit|=click;
        carton.top=.02f+.42f*lid.Lift; big.plump=1.25f*(1-lid.Lift); big.At(MovingYard.TableTop+V.up*(carton.Lid-.16f+.30f*lid.Lift));
        hud.Gauge(true,$"扣好 {lid.done}／3 個扣子",lid.Lift*2-1,.999f-1+LidPress.Low,"","");
        if(sayClock<=0) hud.Say(lid.Ready?"就是現在，壓下去！":"等蓋子落下來……");
        if(!hit || lid.hold>0) return;
        if(lid.Press())
        {
            var cl=yard.Copy("Clasp",carton.transform); cl.localPosition=new V((lid.done-2)*.36f,carton.height+.02f,-carton.box.d*K*.5f-.05f); clasps.Add(cl); carton.Jolt(1.2f); yard.kick=.35f; sound.Play("clasp",1); big.Squeeze(1.2f); big.scaleGoal=3.4f-.45f*lid.done; big.scale=big.scaleGoal;
            PaintedStage.Burst(yard.stars,cl.position,16); hud.Pop(lid.done<3?$"扣上第 {lid.done} 個！":"扣好了！",PackHud.Leaf,.9f);
        }
        else { sound.Play("puff",1); carton.Jolt(-.4f); big.Squeeze(-.6f); Tell("還太高，等它落下來再壓",1.4f); }
    }

    // ---------------------------------------------------------------- 新家，然後隔天早上的宿舍
    IEnumerator Outro()
    {
        mode=Mode.Outro; hud.Play(false); hud.Say(""); yard.dawn=1; yard.ClearFog(); if(photo) Destroy(photo.gameObject);
        // 留下來的兩件擺上架子，照片釘上軟木板
        if(carton) { yield return Wait(.1f); }
        var shelf=new[]{new V(-3.1f,1.52f,4.18f),new V(-1.7f,1.52f,4.18f)}; int n=0; string gift="", gave="";
        foreach(var t in boxes[6].things) if(t.keep)
        {
            int id=Array.IndexOf(boxes[6].things,t); if(id==kept.given) { gave=t.name; gift=t.model; continue; }
            if(n>=2) continue; var m=yard.Copy(t.model,transform); m.localPosition=t.model=="Longboard"?new V(-4.0f+3.55f*n,.22f,4.05f):shelf[n]; if(t.model=="Longboard") m.localRotation=Quaternion.Euler(-8,0,0); n++;
        }
        for(int i=0,k=0;i<5;i++) if((kept.photos>>i&1)!=0) { var p=yard.Copy("Photo"+i,transform); p.localPosition=new V(-.22f+.34f*(k%3),2.34f-.44f*(k/3),4.50f); p.localRotation=Quaternion.Euler(0,0,(k*37%13)-6); p.localScale=V.one*.95f; k++; }
        yard.Frame(new V(-1.1f,1.75f,3.4f),5.8f,8,-5,42,1.5f); yard.Cheer(true); sound.Play("hooray",1);
        hud.Title("歡迎回家",gave.Length>0?$"架子上是捨不得的那兩件，{gave}在新主人的床頭":"架子上，是捨不得的那幾件",PackHud.Leaf,3.4f); yield return Wait(3.2f);
        if(PhotoCount>0) { hud.Title($"老照片 {PhotoCount}／5",PhotoCount==5?"全部找齊了。牆上，是完整的四年":"還有幾張躺在這一天的角落裡",PackHud.Orange,2.6f); yield return Wait(2.5f); }
        yard.Cheer(false); hud.hud.dark=true; yield return Wait(.7f);
        if(cloud) Destroy(cloud.gameObject); Clear(); foreach(Transform t in transform) if(t.name.EndsWith(" pivot") && (t.name.StartsWith("Photo") || t.name.StartsWith("Longboard") || t.name.StartsWith("DinoToy") || t.name.StartsWith("SnakeToy"))) t.gameObject.SetActive(false);
        yard.Go(Place.Yard); yard.ClearFog(); yard.FogGone(); Wide(1); yard.Cut();
        stray=new GameObject("Stray cat").AddComponent<SleepyCat>(); stray.transform.SetParent(transform,false); stray.Build(yard); stray.awake=true; stray.transform.localPosition=new V(-.2f,.435f,0); stray.transform.localRotation=Quaternion.Euler(0,24,0);
        Transform given_=null; if(gift.Length>0) { given_=yard.Copy(gift,transform); given_.localPosition=new V(-3.0f,.24f,2.3f); given_.localRotation=Quaternion.Euler(0,16,0); }
        hud.hud.dark=false; if(music) music.Duck(1); yard.Cheer(true);
        sound.Play("fanfare",1); hud.Title("淨化完成！","T/O 學生宿舍恢復晴朗，宿貓留守 312 室",PackHud.Leaf,4.4f);
        for(int k=0;k<9;k++) { PaintedStage.Burst(yard.confetti,transform.TransformPoint(new V(Random.Range(-3.5f,3.5f),Random.Range(2.6f,4.4f),Random.Range(1f,4f))),22); yield return Wait(.4f); }
        hud.hud.dark=true; yield return Wait(1.0f);
        if(!finished) { finished=true; kept=new(); done(true); }
    }
}
}
