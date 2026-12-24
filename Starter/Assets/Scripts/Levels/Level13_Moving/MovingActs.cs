using System;
using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;
using C = UnityEngine.Vector3Int;
using Random = UnityEngine.Random;

namespace MingChuan.Level13_Moving
{
/// 裝箱之外的段落：送貨的路、壓蓋子與開窗、新家與收場，還有每個地方藏著的一張老照片。
public sealed partial class MovingDayGame
{
    // ---------------------------------------------------------------- 老照片（額外收集，不影響過關）
    static readonly V[] PhotoAt={new(-2.4f,.22f,2.35f),new(-2.7f,.28f,1.95f),new(-2.42f,.22f,2.6f)};
    static readonly string[] PhotoLine={"大一的第一張合照，大家都還很客氣","一鵝考到駕照那天，車上全是羽毛","畢業旅行。說好五年後再去一次"};
    internal const int AllPhotos=3; static readonly int[] PhotoArt={0,3,4};
    Transform photo; float photoSpin;
    internal int PhotoCount { get { int n=0; for(int i=0;i<AllPhotos;i++) n+=kept.photos>>i&1; return n; } }
    void Photos()
    {
        if(photo) Destroy(photo.gameObject); photo=null; int k=(int)yard.place; if((kept.photos>>k&1)!=0) return;
        photo=yard.Copy("Photo"+PhotoArt[k],transform); photo.localPosition=PhotoAt[k]; photo.localScale=V.one*1.25f;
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
        sound.Play("photo",1); hud.Pop($"老照片 {PhotoCount}／{AllPhotos}",PackHud.Orange,1.3f); Tell(PhotoLine[k],3.6f); return true;
    }

    // ---------------------------------------------------------------- 送貨的路
    internal SleepyCat stray;
    /// 觸控放寬：路上晃得小一點，蓋子起落慢一點。
    static float Smoother => Thumbs.Pick(1,.93f); static float Slower => Thumbs.Pick(1,.85f);
    internal RideSim ride; float debt, steerKey, gone, roadAge; FoggyPuff rider; readonly Dictionary<int,V> stowed=new(); readonly Transform[] strips=new Transform[3];
    const string RideKeys="A D 或 ← → 扶正貨物　也可以按住滑鼠左右半邊　Esc 暫停";

    /// 從中間接著玩：照解答把這一箱擺好。
    void Rebuild(int n)
    {
        Clear(); number=n; var b=boxes[n]; grid=new PackGrid(b); order.Clear(); given=-1;
        carton=new GameObject("Carton "+(n+1)).AddComponent<Carton>(); carton.transform.SetParent(transform,false); carton.spot=b.frame=="Van"?new V(0,.435f,0):MovingYard.TableTop; carton.Build(yard,b);
        for(int i=0;i<b.things.Length;i++) { var it=new GameObject(b.things[i].name).AddComponent<PackItem>(); it.transform.SetParent(carton.transform,false); it.Build(yard,b.things[i],i); items.Add(it); }
        foreach(var s in PackSolver.Find(b,grid,-1,-1,8)??new List<Step>())
        {
            var d=grid.Try(s.id,s.turn,s.origin.x,s.origin.z); grid.Place(s.id,d); order.Add(s.id); var it=items[s.id]; it.Turn(s.turn);
            it.Rest(Carton.Seat(d.origin,PackGrid.Size(it.shape),grid.W,grid.D));
        }
        foreach(var it in items) it.Press(grid.pressed[it.id]); placedCount=grid.PlacedCount;
    }

    /// 裝得越緊密，路上晃得越小。
    float Firm() { float s=0; int n=0; foreach(var p in grid.placed) if(p!=null) { s+=Snug(p); n++; } return n==0?0:s/n; }

    IEnumerator Ride()
    {
        mode=Mode.Intro; hud.Play(false); if(yard.place!=Place.Van) { yard.Go(Place.Van); Photos(); }
        if(!carton || !carton.Van) Rebuild(3);
        guide.transform.SetParent(transform,false); guide.Off(); if(photo) Destroy(photo.gameObject);
        hud.hud.dark=true; yield return Hold(.6f);
        yard.Roof(true); yard.Set(false); foreach(var f in yard.friends) f.gameObject.SetActive(false); yard.bear.gameObject.SetActive(false);
        orbit=0; yard.Frame(new V(0,.98f,.3f),6.6f,13,0,40,2.2f); yard.Cut(); carton.yaw=carton.yawGoal=0; carton.sealing=false;
        stowed.Clear(); foreach(var it in items) stowed[it.id]=it.goal;
        ride=new RideSim(Mathf.Clamp(kept.leg,0,2)){firm=Firm(),sway=Free.Times("sway")*Smoother,calm=Free.Safe}; gone=0; for(int i=0;i<ride.leg;i++) gone+=RideSim.Length[i];
        foreach(var it in items) if(it.thing.stop<=ride.leg) it.gameObject.SetActive(false);
        for(int i=0;i<strips.Length;i++) if(!strips[i]) { var m=yard.Guide(1,new Color(1,.80f,.18f,1)); m.SetFloat("_Fill",.85f); strips[i]=yard.Card("Bump",yard.Sheet(new(-3.3f,.03f,-.28f),new(3.3f,.03f,-.28f),new(3.3f,.03f,.28f),new(-3.3f,.03f,.28f)),m,transform).transform; }
        yard.Drive(gone,0); hud.hud.dark=false; sound.Play("engine",.8f);
        hud.Title("出發！","貨往哪一邊歪，就按另一邊扶正",PackHud.Orange,2.0f); hud.Controls(RideKeys); yield return Wait(1.8f); fast=false;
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
        hud.hud.dark=true; yield return Hold(.7f); yard.Set(true); hud.hud.dark=false; ride=null; Clear(); yard.Go(Place.Home); Photos(); Wide(1); yard.Cut(); yield return Arrive(Place.Home);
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
        if(sayClock<=0) hud.Say(ride.fogSide!=0?$"按住{Side(ride.fogSide)}，把紫霧甩下去":next!=""?next:Mathf.Abs(ride.lean)>.45f?$"往{(ride.lean>0?"右":"左")}歪了，按{Side(ride.lean)}":"");
        hud.Gauge(true,$"第 {ride.leg+1} 站　還有 {Mathf.CeilToInt(ride.Left*8)} 公尺",ride.lean,.45f,Thumbs.Say("A","左"),Thumbs.Say("D","右"));
        if(rider) rider.At(new V(ride.fogSide*.62f+ride.lean*.2f,.435f+.95f,-.45f));
        sound.rolling=.35f;
    }

    /// 要扶正得按另一邊。
    static string Side(float lean) => lean>0?Thumbs.Say(" A","「往左」"):Thumbs.Say(" D","「往右」");
    void Bump(Road kind,int side)
    {
        if(kind==Road.Bump) { yard.kick=.35f; carton.Jolt(.9f); sound.Play("stamp",.45f,0,.8f); foreach(var it in items) if(it.gameObject.activeSelf) it.Bounce(-.5f); PaintedStage.Burst(yard.dust,transform.TransformPoint(new V(0,.1f,-.7f)),8); }
        else if(kind==Road.Curve) sound.Play("spin",.6f,side*.4f);
        else if(side!=0) { if(rider) rider.Pop(); rider=yard.Puff(new V(side*4,.8f,1.5f),1.5f,transform); rider.Hop(new V(side*.62f,1.385f,-.45f)); sound.Play("fog",1,side*.4f); }
        else if(rider) { rider.Pop(); rider=null; sound.Play("poof",1); PaintedStage.Burst(yard.smoke,transform.TransformPoint(new V(0,1.4f,-.45f)),14); hud.Pop("甩掉了！",PackHud.Mist,.9f); }
    }

    void ShowRide(float lean) { carton.slope=-lean*3.5f; foreach(var it in items) it.sway=it.gameObject.activeSelf?lean:0; yard.Sway(lean,.012f*Mathf.Sin(roadAge*31)); }

    /// 掉了一箱：看它滾下去，畫面一暗，從這一段的起點再來。
    IEnumerator Spill()
    {
        kept.spills++;
        sound.rolling=0; int side=ride.lean>0?1:-1; PackItem worst=null; foreach(var it in items) if(it.gameObject.activeSelf && (worst==null || it.goal.y*2+it.goal.x*side>worst.goal.y*2+worst.goal.x*side)) worst=it;
        if(rider) { rider.Pop(); rider=null; }
        if(worst) { worst.sway=0; worst.Adopt(home); worst.Toss(new V(side*2.9f,.05f,-.6f),0,()=>Settle(worst,1)); }
        sound.Play("oops",1); hud.Pop("哎呀，掉了一箱！",PackHud.Red,1.5f); Tell("一鵝學長：「呱！停車停車，撿起來就好。」",2.4f); yield return Wait(1.3f);
        hud.hud.dark=true; yield return Hold(.55f); ride.Again();
        if(worst) { worst.Adopt(carton.transform); worst.Rest(stowed[worst.id]); }
        ShowRide(0); yard.Drive(gone,0); hud.hud.dark=false; yield return Wait(.7f);
    }

    IEnumerator Station(int n)
    {
        sound.rolling=0; float from=ride.lean; for(float t=0;t<1;t+=Dt/.35f) { ShowRide(from*(1-t)); yield return null; } ShowRide(0); if(rider) { rider.Pop(); rider=null; }
        hud.Say(""); sound.Play("honk",.8f); int side=1; var who=n==1?new[]{2}:n==2?new[]{0,1}:new[]{3,4};
        for(int i=0;i<who.Length;i++) { var f=yard.friends[who[i]]; f.gameObject.SetActive(true); f.transform.localPosition=new V(side*(2.7f+.9f*i),.06f,.5f+.5f*i); f.cheering=true; }
        hud.Title(n==1?"第 1 站　兔子的工作室":n==2?"第 2 站　頂樓的租屋":"第 3 站　新家",n==1?"兔子學姊：「一打開就拿得到，謝謝！」":n==2?"狐小紅：「樓上風好大！晚上去你家喔！」":"熊貓：「剩下的全是你的，搬上樓吧！」",PackHud.Leaf,1.9f);
        foreach(var it in items) if(it.thing.stop==n) { it.Adopt(home); var me=it; it.Toss(new V(side*(2.6f+.5f*(it.id%3)),.06f,-.5f+.45f*(it.id%2)),0,()=>Settle(me,.7f)); sound.Play("hop",.7f,.3f); yield return Wait(.30f); }
        yield return Wait(1.1f); foreach(var i in who) yard.friends[i].cheering=false;
        if(n<3) { hud.hud.dark=true; yield return Hold(.55f); foreach(var it in items) if(it.thing.stop==n) it.gameObject.SetActive(false); foreach(var i in who) yard.friends[i].gameObject.SetActive(false); hud.hud.dark=false; }
    }

    // ---------------------------------------------------------------- 最後一櫃：壓蓋子，再開窗
    internal LidPress lid; internal FoggyPuff big; Transform cloud; internal bool window, opened; float windowWait; readonly List<Transform> clasps=new();

    IEnumerator Lid()
    {
        mode=Mode.Intro; hud.Play(false); if(!carton) Rebuild(4);
        var c=carton; c.Face(); c.sealing=true; c.side=0; yard.Frame(new V(0,1.05f,.1f),5.3f,24,0,37,2.4f); sound.Play("flap",1); yield return Wait(.7f);
        foreach(var it in items) it.gameObject.SetActive(false);
        big=yard.Puff(new V(0,.3f,0),1,transform); big.scaleGoal=3.4f; big.At(MovingYard.TableTop+V.up*(c.Lid+.30f)); sound.Play("bigfog",1); yard.kick=.4f; for(int i=0;i<3;i++) PaintedStage.Burst(yard.smoke,big.transform.position+V.right*(i-1)*.5f,10);
        hud.Title("蓋子蓋不起來！","散掉的紫霧又擠成了一大團",PackHud.Mist,1.9f); yield return Wait(1.8f);
        lid=new LidPress{beat=Free.Times("lid")*Slower}; hud.Controls("蓋子落下來的時候，按空白鍵或左鍵　Esc 暫停"); mode=Mode.Press;
        while(!lid.Over) yield return null;
        mode=Mode.Intro; c.top=0; hud.Gauge(false); hud.Say(""); yield return Wait(.5f);
        // 被擠出來，縮成一小團
        sound.Play("poof",1); PaintedStage.Burst(yard.smoke,big.transform.position,26); big.plump=0; big.scaleGoal=1.7f; big.Hop(new V(1.74f,0,2.55f)); hud.Pop("關起來了！",PackHud.Leaf,1.3f); sound.Play("hooray",.9f); yard.Cheer(true); yield return Wait(1.0f); yard.Cheer(false);
        yard.Frame(new V(1.75f,1.45f,3.0f),6.2f,11,-27,42,1.8f); Tell("狐小紅：「牠好像只是不想一個人留在宿舍。」",2.6f); yard.Speak("狐小紅"); yield return Wait(2.2f);
        window=true; opened=false; windowWait=0; hud.Controls("左鍵點窗戶，或按空白鍵　Esc 暫停"); mode=Mode.Press; while(!opened) yield return null; window=false; mode=Mode.Outro; kept.step=step+1; hud.Controls(Skip);
        hud.Say(""); sound.Play("window",1); big.Hop(new V(2.1f,1.35f,4.2f)); yield return Wait(.45f); yard.ClearFog(); big.Pop(); sound.Play("sweep",1);
        cloud=yard.Copy("Cloudlet",transform); PaintedStage.Burst(yard.smoke,transform.TransformPoint(new V(2.1f,1.7f,4.1f)),20);
        for(float t=0;t<1;t+=Dt/1.8f) { yard.dawn=Mathf.SmoothStep(0,1,t); cloud.localPosition=new V(2.1f,1.6f+.65f*Mathf.SmoothStep(0,1,t),4.0f); cloud.localScale=V.one*(1.5f*Mathf.Clamp01(t*3)); yield return null; }
        yard.dawn=1; hud.Pop("變成一朵小白雲了",PackHud.Leaf,1.6f); yield return Wait(1.0f);
    }

    void LidTick(Keyboard k,Mouse m,float dt)
    {
        bool hit=k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame, click=m!=null && m.leftButton.wasPressedThisFrame;
        if(window)
        {
            windowWait+=dt; hud.Say(Thumbs.Say("打開窗戶，讓牠透透氣","點一下窗戶，讓牠透透氣")); if(click && new Bounds(new V(2.1f,2.4f,4.6f),new V(2.9f,2.5f,1.2f)).IntersectRay(yard.Pointer(m.position.ReadValue()))) hit=true; if(hit || windowWait>14) opened=true; return;
        }
        if(lid==null || lid.Over) return; lid.Tick(dt); hit|=click;
        carton.top=.02f+.42f*lid.Lift; big.plump=.9f*(1-lid.Lift); big.scale=big.scaleGoal=Mathf.Lerp(1.9f,3.4f-.45f*lid.done,lid.Lift); big.At(MovingYard.TableTop+V.up*(carton.Lid-.16f+.52f*lid.Lift));
        hud.Gauge(true,$"扣好 {lid.done}／3 個扣子",lid.Lift<LidPress.Low?lid.Lift/LidPress.Low*.3f:.3f+(lid.Lift-LidPress.Low)/(1-LidPress.Low)*.7f,.3f);      // 指針回到綠色裡就是蓋子落下來了
        if(sayClock<=0) hud.Say(lid.Ready?Thumbs.Say("就是現在，壓下去！","就是現在，點一下！"):"等蓋子落下來……");
        if(!hit || lid.hold>0) return;
        if(lid.Press())
        {
            var cl=yard.Copy("Clasp",carton.transform); cl.localPosition=new V((lid.done-2)*.36f,carton.height+.02f,-carton.box.d*K*.5f-.05f); clasps.Add(cl); carton.Jolt(1.2f); yard.kick=.35f; sound.Play("clasp",1); big.Squeeze(1.2f);  
            PaintedStage.Burst(yard.stars,cl.position,16); hud.Pop(lid.done<3?$"扣上第 {lid.done} 個！":"扣好了！",PackHud.Leaf,.9f);
        }
        else { sound.Play("puff",1); carton.Jolt(-.4f); big.Squeeze(-.6f); Tell("還太高，等它落下來再壓",1.4f); }
    }

    // ---------------------------------------------------------------- 新家，然後隔天早上的宿舍
    readonly List<Transform> toys=new();
    IEnumerator Outro()
    {
        mode=Mode.Outro; hud.Play(false); hud.Say(""); yard.dawn=1; yard.ClearFog(); if(photo) Destroy(photo.gameObject);
        // 留下來的兩件擺上架子，照片釘上軟木板
        if(carton)
        {
            // 櫃子推回樓梯下
            var c=carton; V from=c.spot, to=new(4.35f,.04f,2.75f); sound.Play("hop",.9f); for(float t=0;t<1;t+=Dt/.6f) { c.spot=V.Lerp(from,to,t)+V.up*(4*t*(1-t)*.7f); yield return null; }
            c.spot=to; c.Jolt(.8f); sound.Drop(Feel.Wood,1,.5f,1); PaintedStage.Burst(yard.dust,c.transform.position,12);
        }
        var shelf=new[]{new V(-3.1f,1.52f,4.18f),new V(-1.7f,1.52f,4.18f)}; int n=0; string gift="", gave="";
        foreach(var t in boxes[2].things) if(t.keep)
        {
            if(Array.IndexOf(boxes[2].things,t)==kept.given) { gave=t.name; gift=t.model; continue; }
            if(n>=2) continue; var m=yard.Copy(t.model,transform); m.localPosition=shelf[n++]; toys.Add(m);
        }
        for(int i=0,k=0;i<AllPhotos;i++) if((kept.photos>>i&1)!=0) { var p=yard.Copy("Photo"+PhotoArt[i],transform); p.localPosition=new V(-.22f+.34f*(k%3),2.34f-.44f*(k/3),4.50f); p.localRotation=Quaternion.Euler(0,0,(k*37%13)-6); p.localScale=V.one*.95f; toys.Add(p); k++; }
        yard.Frame(new V(-1.1f,1.75f,3.4f),5.8f,8,-5,42,1.5f); yard.Cheer(true); sound.Play("hooray",1);
        hud.Title("歡迎回家",gave.Length>0?$"架子上是捨不得的那兩件，{gave}在新主人的床頭":"架子上，是捨不得的那幾件",PackHud.Leaf,2.8f); yield return Wait(2.6f);
        if(PhotoCount>0) { hud.Title($"老照片 {PhotoCount}／{AllPhotos}",PhotoCount==AllPhotos?"全部找齊了。牆上，是完整的四年":"還有幾張躺在這一天的角落裡",PackHud.Orange,2.2f); yield return Wait(2.1f); }
        yard.Cheer(false); hud.hud.dark=true; yield return Hold(.7f);
        if(cloud) Destroy(cloud.gameObject); Clear(); foreach(var t in toys) Destroy(t.gameObject); toys.Clear();
        yard.Go(Place.Yard); yard.ClearFog(); yard.FogGone(); Wide(1); yard.Cut();
        stray=new GameObject("Stray cat").AddComponent<SleepyCat>(); stray.transform.SetParent(transform,false); stray.Build(yard); stray.awake=true; stray.transform.localScale=V.one*1.5f; stray.transform.localPosition=new V(1.7f,.10f,.9f); stray.Hop(new V(1.7f,.10f,1.0f),24,.3f);
        Transform given_=null; if(gift.Length>0) { given_=yard.Copy(gift,transform); given_.localPosition=new V(-3.0f,.24f,2.3f); given_.localRotation=Quaternion.Euler(0,16,0); }
        hud.hud.dark=false; if(music) music.Duck(1); yard.Cheer(true);
        sound.Play("fanfare",1); hud.Title("淨化完成！","T/O 學生宿舍恢復晴朗，宿貓留守 312 室",PackHud.Leaf,3.6f);
        for(int k=0;k<7;k++) { PaintedStage.Burst(yard.confetti,transform.TransformPoint(new V(Random.Range(-3.5f,3.5f),Random.Range(2.6f,4.4f),Random.Range(1f,4f))),22); yield return Wait(.4f); }
        hud.hud.dark=true; yield return Hold(1.0f);
        if(!finished) { finished=true; kept=new(); done(true); }
    }
}
}
