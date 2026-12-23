using System.Collections.Generic;
using UnityEngine;
using M=MingChuan.Level08_Tech.TugMap;

namespace MingChuan.Level08_Tech
{
/// 會動的東西：貨箱、滑塊、門、鐵橋、磁浮台、推車、護板、霧彈、電池。位置全部跟著規則走。
internal sealed class TechProps : MonoBehaviour
{
    TechLab lab; TugSim sim; float dt;
    readonly Dictionary<TugCrate,Transform> crates=new(); readonly Dictionary<TugItem,Transform> items=new(); readonly Dictionary<TugBall,Transform> balls=new(); readonly List<object> gone=new();
    readonly Transform[] sliders=new Transform[2], arrows=new Transform[2], rings=new Transform[2], plates=new Transform[2], gates=new Transform[9]; readonly float[] gateAt=new float[9]; Transform[,] cartPlate; readonly Transform[] carts=new Transform[3]; readonly float[] cartTurn=new float[3], cartDrop=new float[3], plateOff=new float[2]; readonly Vector3[] plateFly=new Vector3[2];
    Transform bridge, sled, ledge, belt, wall, sling; float beltAt, ledgeAt=-1; internal MagnetGun gun; internal bool frozen;

    static Vector3 U(System.Numerics.Vector3 v) => TechLab.U(v);

    internal void Build(TechLab stage,TugSim s)
    {
        lab=stage; sim=s; var root=lab.transform;
        for(int i=0;i<2;i++)
        {
            var sl=s.sliders[i]; sliders[i]=lab.Copy("Slider",root); sliders[i].localRotation=Quaternion.identity;
            arrows[i]=lab.Copy("Arrow",root); float side=sl.At.Z<5.5f?1:-1; arrows[i].localPosition=U(sl.from)+new Vector3(sl.dir.X*sl.length*.5f,-.62f,side*.10f); arrows[i].localRotation=sl.dir.X>0?Quaternion.Euler(90,0,0):Quaternion.Euler(90,180,0); arrows[i].localScale=Vector3.one*1.2f;
            var r=M.Rings[i]; rings[i]=lab.Copy(r.pole==0?"AnchorN":"AnchorS",root); rings[i].localPosition=U(r.at); rings[i].localRotation=Quaternion.LookRotation(new Vector3(r.face.X*.3f,0,r.face.Z));
            plates[i]=lab.Copy(TugSim.PlatePole(i)==0?"PlateN":"PlateS",root);
        }
        wall=lab.Copy("AnchorN",root); wall.localPosition=U(M.SledPlate); wall.localRotation=Quaternion.Euler(0,90,0);
        bridge=lab.Take("Bridge"); sled=lab.Take("Sled"); ledge=lab.Take("LedgeGate"); belt=lab.Take("BeltSlats"); lab.wellFog=lab.Take("WellFog"); sling=lab.Copy("Sling",root);
        cartPlate=new Transform[3,2]; for(int i=0;i<3;i++) { carts[i]=lab.Copy("Cart",root); for(int p=0;p<2;p++) { cartPlate[i,p]=lab.Copy(p==0?"CartPlateN":"CartPlateS",carts[i]); cartPlate[i,p].localPosition=new(0,.95f,.62f); } }
        foreach(int g in new[]{1,2,4,6,7,8}) { var b=M.Gates[g]; gates[g]=lab.Copy("Shut",root); gates[g].localPosition=new((b.x0+b.x1)/2,g==7?1.1f:0,(b.z0+b.z1)/2); gates[g].localScale=new(1,1.02f,(g is 1 or 2?2.0f:g==4?2.8f:2.4f)/2.4f); gateAt[g]=s.open[g]?1:0; }
    }

    internal void Tick(float step,float slow)
    {
        dt=step; float t=Time.time; var here=lab.here;
        bool hall=lab.Seen(Room.Hall)||lab.Seen(Room.Store), store=lab.Seen(Room.Store), well=lab.Seen(Room.Well), track=lab.Seen(Room.Track);
        for(int i=0;i<2;i++)
        {
            var s=sim.sliders[i]; On(sliders[i],hall); On(arrows[i],hall&&!s.set); sliders[i].localPosition=U(s.At)+(sim.slid==s?Random.insideUnitSphere*.006f:Vector3.zero); arrows[i].localScale=Vector3.one*(1.15f+.12f*Mathf.Sin(t*5));
            On(rings[i],well); rings[i].localScale=Vector3.one*(1+(sim.ring==i?.06f:.025f)*Mathf.Sin(t*(sim.ring==i?30:4)+i));
        }
        On(wall,well); On(bridge,well); On(sled,well); On(sling,well&&sim.Stage==Room.Well); On(ledge,hall&&(ledgeAt<0||ledgeAt<3)); On(belt,store);
        bridge.localRotation=Quaternion.Euler(0,0,90*(1-sim.bridge)+(sim.bridged?.5f*Mathf.Sin(t*50):0));
        sled.localPosition=new(sim.sled,M.SledTop-(sim.riding?.03f:0)+.02f*Mathf.Sin(t*2.2f)*(sim.sledDocked?0:1),M.SledZ); var gulp=M.Gulp(Room.Well); sling.localPosition=U(gulp.at);
        beltAt=(beltAt+1.1f*dt)%2; belt.localPosition=new(beltAt%.5f,0,0);
        Doors(hall,well,track); Crates(); Carts(track); Plates(); Balls(); Batteries();
    }
    static void On(Transform t,bool on) { if(t.gameObject.activeSelf!=on) t.gameObject.SetActive(on); }

    void Doors(bool hall,bool well,bool track)
    {
        lab.shutterOpen0=Mathf.MoveTowards(lab.shutterOpen0,sim.open[0]?1:0,dt*1.1f); lab.shutterOpen1=Mathf.MoveTowards(lab.shutterOpen1,sim.open[5]?1:0,dt*(sim.open[5]?1.1f:2.4f));
        foreach(int g in new[]{1,2,4,6,7,8})
        {
            gateAt[g]=Mathf.MoveTowards(gateAt[g],sim.open[g]?1:0,dt*(sim.open[g]?1.5f:3)); var p=gates[g].localPosition; p.y=(g==7?1.1f:0)+Mathf.SmoothStep(0,1,gateAt[g])*2.36f; gates[g].localPosition=p;
            On(gates[g],g is 1 or 2 or 6?hall:g==4?track:g==7?hall||well:well||track);
        }
        // 衝衝撞倒的鐵門：往後倒下去，躺在平台前面再沉下去
        if(!sim.open[3]) { ledgeAt=-1; ledge.localRotation=Quaternion.identity; ledge.localPosition=new(-33.95f,0,-4); }
        else { ledgeAt=ledgeAt<0?(sim.smash>0||sim.saveAge>1&&sim.save==Save.Crane?0:9):ledgeAt+dt; float k=Mathf.Clamp01(ledgeAt/.42f); ledge.localRotation=Quaternion.Euler(0,0,88*k*k); ledge.localPosition=new(-33.95f-.3f*k,1.12f*k-(ledgeAt>1.6f?(ledgeAt-1.6f)*.9f:0),-4); }
    }

    void Crates()
    {
        foreach(var c in sim.crates)
        {
            if(!crates.TryGetValue(c,out var t)) { crates[c]=t=lab.Copy(c.pole==0?"CrateN":"CrateS",lab.transform); PaintedStage.Shadows(t,true); }
            t.localPosition=U(c.pos)+(c==sim.hauled?Vector3.up*(.02f+.02f*Mathf.Abs(Mathf.Sin(Time.time*23))):Vector3.zero); t.localRotation=Quaternion.Euler(c.vel.Z*1.2f,c.slotted?0:c.id*37%7-3,-c.vel.X*1.2f); On(t,lab.Seen(c.room)&&!c.gone);
        }
        Sweep(crates,c => sim.crates.Contains(c));
    }
    void Sweep<T>(Dictionary<T,Transform> d,System.Func<T,bool> alive) { gone.Clear(); foreach(var (k,v) in d) if(!alive(k)) { gone.Add(k); if(v) Destroy(v.gameObject); } foreach(T k in gone) d.Remove(k); }

    void Carts(bool track)
    {
        for(int i=0;i<3;i++)
        {
            var c=sim.carts[i]; bool on=track && c.live; On(carts[i],on); if(!on) { cartDrop[i]=0; cartTurn[i]=c.pole*180; continue; }
            // 過關後三台一起沉進地板，讓出路來
            cartDrop[i]=Mathf.MoveTowards(cartDrop[i],sim.open[4]?1:0,dt*.9f); carts[i].localPosition=new(c.x,-1.75f*Mathf.SmoothStep(0,1,cartDrop[i])+.01f*Mathf.Sin(Time.time*30)*Mathf.Abs(c.v)*.3f,c.z); carts[i].localRotation=Quaternion.Euler(0,-90,0)*Quaternion.Euler(-c.v*1.3f,0,0);
            cartTurn[i]=Mathf.MoveTowards(cartTurn[i],c.pole*180,dt*720); float warn=c.flips&&!c.docked&&c.poleTime<.7f?14*Mathf.Sin(Time.time*40):0; bool blue=cartTurn[i]>90;
            On(cartPlate[i,0],!blue); On(cartPlate[i,1],blue); cartPlate[i,0].localRotation=Quaternion.Euler(0,cartTurn[i]+warn,0); cartPlate[i,1].localRotation=Quaternion.Euler(0,cartTurn[i]-180+warn,0);
        }
    }

    void Plates()
    {
        bool boss=sim.phase>=0 && lab.Seen(Room.Lab) || sim.scene>TugSim.HatchAt;
        for(int i=0;i<2;i++)
        {
            float k=sim.plate[i]; if(sim.phase!=0 && !(sim.scene>TugSim.HatchAt)) { if(plateOff[i]<=0 && sim.phase!=0) { On(plates[i],false); continue; } }
            bool torn=k>=1 && sim.phase>=0; if(torn) plateOff[i]+=dt; else plateOff[i]=0; On(plates[i],boss&&plateOff[i]<1.7f); float o=plateOff[i], side=i==0?-1:1;
            var p=U(sim.PlateAt(i)); if(sim.scene>0) p+=Vector3.forward*Mathf.Lerp(1.6f,0,Mathf.Clamp01((sim.scene-TugSim.HatchAt)*1.3f));
            if(o>0) { p+=new Vector3(side*4.6f*o,3.2f*o-5.4f*o*o,-4.4f*o); if(p.y<.2f) p.y=.2f; plates[i].localRotation=Quaternion.Euler(o*300,180+side*o*260,o*120*side); }
            else { p+=new Vector3(side*.10f*k,0,-.55f*k)+(sim.plated==i?Random.insideUnitSphere*.02f:Vector3.zero); plates[i].localRotation=Quaternion.Euler(-7*k,180+side*-14*k,0); }
            plates[i].localPosition=p;
        }
    }

    void Balls()
    {
        foreach(var b in sim.balls) { if(!balls.TryGetValue(b,out var t)) balls[b]=t=lab.Copy("FogBall",lab.transform); t.localPosition=U(b.pos); var v=U(b.vel); t.localRotation=Quaternion.LookRotation(v)*Quaternion.Euler(0,0,Mathf.Sin(b.age*12)*10); t.localScale=Vector3.one*(1+.12f*Mathf.Sin(b.age*18)); if(Random.value<dt*20) lab.Puff(lab.smoke,t.position-v*.05f,1); }
        Sweep(balls,b => sim.balls.Contains(b));
    }

    void Batteries()
    {
        var eye=lab.view.transform; float tm=Time.time; int slot=0;
        foreach(var it in sim.items)
        {
            if(!items.TryGetValue(it,out var t)) { items[it]=t=lab.Copy(it.good?"CellGood":"CellBad",lab.transform); PaintedStage.Shadows(t,true); }
            bool mine=sim.held==it; float size=mine&&(it.state==TugItem.Held||it.time>.5f)?.55f:1; t.localScale=Vector3.Lerp(t.localScale,Vector3.one*size,1-Mathf.Exp(-12*dt));
            if(it.state==TugItem.Held) { t.position=gun.muzzle.position+eye.forward*.16f+eye.up*.01f*Mathf.Sin(tm*9); t.rotation=Quaternion.LookRotation(eye.forward,-eye.right)*Quaternion.Euler(-90,0,0)*Quaternion.Euler(0,tm*40,0); continue; }
            t.localPosition=U(it.pos);
            if(it.state==TugItem.OnPad) { t.localPosition+=Vector3.up*(.06f+.04f*Mathf.Sin(tm*2.5f+slot++)); t.localRotation=Quaternion.Euler(0,tm*60,0); }
            else if(it.state==TugItem.Flying) t.localRotation=Quaternion.Euler(it.time*720,90,0);
            else t.localRotation=Quaternion.Euler(0,0,90)*Quaternion.Euler(0,t.localPosition.x*80+t.localPosition.z*60,0);
        }
        Sweep(items,i => sim.items.Contains(i));
    }
}
}
