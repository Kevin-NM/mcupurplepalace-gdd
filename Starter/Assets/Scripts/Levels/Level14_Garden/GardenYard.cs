using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;

namespace MingChuan.Level14_Garden
{
/// 圍牆外三個區域會動的東西。每一樣都只照 GardenSim 的數字擺，不自己決定任何規則。
internal sealed class GardenYard
{
    readonly GardenStage s; readonly GardenSim sim; readonly SeasonClock clock; internal readonly List<VineView> vines=new(); internal readonly List<Lotus> lotuses=new(); internal readonly BalanceView balance; internal readonly TreasureView[] items=new TreasureView[7];
    readonly Transform wheel, ice, iceTop, mill, bolt, stone, slit, back, plate, gear, basket, lantern, lampGlow, ring; readonly Transform[] gates=new Transform[4], press=new Transform[GardenSim.Presses], spans; readonly Bouncy[] shown=new Bouncy[GardenSim.Presses];
    readonly (Transform leaves,Transform snow,Drift sim)[] banks; readonly (Transform seed,Transform vine,Transform fruit,Plot sim,Bouncy a,Bouncy b,Bouncy c)[] plots; readonly Transform wall; readonly Material wallPaper; float wallBlow; readonly Transform veil, sign; float veilGone; readonly Transform[] spanStalk;
    readonly Transform bough; Mesh boughMesh; float boughAt=-1; readonly V root=new(39.0f,0,3.2f); float whip, whipSpeed, plateDip; readonly List<Transform> puffs=new();

    internal GardenYard(GardenStage stage,GardenSim sim)
    {
        s=stage; this.sim=sim; clock=sim.clock; var g=sim.ground; V hub=g.Spot("roof0").At;
        vines.Add(new VineView(s,sim.cliff,"VineA",3,0,a=>(new V(a.x,a.top,a.z+.50f),180))); vines.Add(new VineView(s,sim.tower,"VineB",7,5,a=>{ var o=new V(a.x-hub.x,0,a.z-hub.z).normalized; return (new V(a.x,a.top,a.z)-o*.50f,Mathf.Atan2(o.x,o.z)*Mathf.Rad2Deg); }));
        vines.Add(new VineView(s,sim.crag,null,0,0,a=>(new V(a.x,a.top,a.z+.50f),180))); vines.Add(new VineView(s,sim.ridge,null,0,0,a=>(new V(a.x,a.top,a.z-.50f),0)));
        foreach(var r in sim.rafts) lotuses.Add(new Lotus(s,clock,r,r.at,r.r,r.high,lotuses.Count));
        foreach(var (x,z,r,h) in new[]{(-7.6f,1.6f,.50f,.62f),(-6.7f,.9f,.36f,.34f),(-1.9f,1.2f,.42f,.50f),(3.2f,.6f,.55f,.70f),(4.2f,1.5f,.38f,.42f),(8.4f,2.4f,.52f,.66f),(9.2f,3.4f,.36f,.36f),(-9.6f,8.4f,.56f,.80f),(-8.4f,9.4f,.40f,.50f),(-3.6f,13.0f,.55f,.72f),(-2.4f,13.9f,.38f,.40f),(6.6f,14.0f,.50f,.62f),(9.8f,12.6f,.46f,.52f),(-3.6f,6.6f,.40f,.44f)}) lotuses.Add(new Lotus(s,clock,null,new V(x,0,z),r,h,lotuses.Count));
        foreach(var (x,z,r) in new[]{(16.8f,56.8f,.5f),(14.2f,54.4f,.42f)}) lotuses.Add(new Lotus(s,clock,null,new V(x,5.2f,z),r,.4f,lotuses.Count));
        balance=new BalanceView(s,g,sim.scale); for(int i=0;i<7;i++) items[i]=new TreasureView(s,sim.items[i]);
        // 四座側門
        for(int i=0;i<4;i++) { var frame=s.Copy("SideGate",s.transform); frame.localPosition=sim.gates[i].At; frame.localRotation=Quaternion.Euler(0,i<2?90:0,0); gates[i]=s.Copy("GateLeaf",s.transform); gates[i].localRotation=frame.localRotation; }
        // 溪谷
        wheel=s.Take("Wheel"); wheel.localPosition=g.Spot("wheel").At; mill=s.Take("MillDoor"); ice=s.Take("IceHeap"); ice.localPosition=sim.dam.at+new V(0,-.25f,.7f); iceTop=s.Copy("IceHeap",s.transform); iceTop.localPosition=sim.tank.at+new V(2.4f,-.25f,0);
        banks=new[]{Bank(sim.heapV,-90),Bank(sim.heapP,0)}; plots=new[]{Plant(sim.plot),Plant(sim.bed)}; var soil=s.Take("SoilBed"); soil.localPosition=sim.bed.at; sign=s.Copy("Pumpkin",s.transform); s.Flat(sign,1.5f); s.Halo(sign,new Color(1,.80f,.40f)*.6f).localScale=V.one*5; sign.gameObject.SetActive(false);
        // 竹林：被雪壓彎的竹子用幾個控制點拉出來
        bolt=s.Take("BoltDoor"); basket=s.Take("FlingBasket"); bough=s.Rope("Bent bamboo",Bough(1),.085f,new Color(.62f,.76f,.40f),s.Paper("LibPaint",.6f,0)); boughMesh=bough.GetComponent<MeshFilter>().sharedMesh; boughMesh.MarkDynamic();
        lantern=s.Take("Lantern"); s.Flat(lantern,1.52f); lampGlow=s.Halo(lantern,new Color(1,.72f,.36f)*.5f); lampGlow.localPosition=V.up*.4f; lampGlow.localScale=V.one*1.5f;
        // 山頂
        stone=s.Take("StoneDoor"); slit=s.Take("SlitDoor"); back=s.Take("BackDoor"); plate=s.Take("Plate"); gear=s.Take("Gear"); gear.localPosition=new V(10.2f,6.5f,57.05f);
        // 後山
        int n=sim.span.pads.Length; spans=new Transform[n]; spanStalk=new Transform[n]; for(int i=0;i<n;i++) { spans[i]=s.Copy("LotusLeaf",s.transform); spanStalk[i]=s.Copy("LotusStalk",s.transform); spanStalk[i].localPosition=new V(sim.span.pads[i].x,sim.span.pads[i].top-.05f,sim.span.pads[i].z); }
        wallPaper=s.Own(s.LeafPaper); wall=s.Group("Leaf wall",new V(sim.leafwall.x,5.2f,sim.leafwall.z)); for(int i=0;i<3;i++) { var h=s.Card("Heap",s.Own(GardenFoliage.Heap(1.5f+.2f*(i%2),2.3f+.4f*(i%2),900,20+i)),wallPaper,wall); h.transform.localPosition=new V(0,0,(i-1)*1.7f); var r=h.GetComponent<MeshRenderer>(); r.shadowCastingMode=ShadowCastingMode.On; r.receiveShadows=true; }
        veil=s.Group("Veil",new V(-3.2f,5.2f,56.7f)); var goo=s.Own(s.Paper("LibGoo",0,0)); goo.SetFloat("_Level",.95f); goo.SetFloat("_Scale",.7f);
        var dice=new System.Random(4); for(int i=0;i<26;i++) { var b=s.Copy("Fog_Body",veil); int row=i/9; b.localPosition=new V(-.5f*row+(float)dice.NextDouble()*.5f,.7f+row*1.75f+(float)dice.NextDouble()*.5f,-5+(i%9)*1.28f+(row%2)*.5f); b.localRotation=Quaternion.Euler(0,90+dice.Next(-40,40),dice.Next(-20,20)); b.localScale=V.one*(1.5f+.5f*(float)dice.NextDouble()-.12f*row); foreach(var r in b.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial=goo; puffs.Add(b); }
        for(int i=0;i<press.Length;i++) { press[i]=s.Copy("Press"+GardenSim.PressSeason[i],s.transform); s.Flat(press[i],1.52f); press[i].localPosition=sim.pressAt[i]; shown[i]=new Bouncy(); s.Halo(press[i],new Color(1,.92f,.62f)*.35f).localScale=V.one*1.5f; }
    }

    (Transform,Transform,Drift) Bank(Drift d,float yaw)
    {
        var b=d.slope; var l=s.Card("Leaf bank",s.Own(GardenFoliage.Bank(760,7)),s.LeafPaper).transform; var r=l.GetComponent<MeshRenderer>(); r.shadowCastingMode=ShadowCastingMode.On; r.receiveShadows=true; var w=s.Copy("SnowRamp",s.transform);
        foreach(var t in new[]{l,w}) { t.localPosition=new V(b.x,b.y0,b.z); t.localRotation=Quaternion.Euler(0,yaw,0); } return (l,w,d);
    }
    (Transform,Transform,Transform,Plot,Bouncy,Bouncy,Bouncy) Plant(Plot p) { var a=s.Copy("Seedling",s.transform); var b=s.Copy("PumpkinVine",s.transform); var c=s.Copy("Pumpkin",s.transform); foreach(var t in new[]{a,b,c}) t.localPosition=p.at+V.up*.16f; return (a,b,c,p,new Bouncy(),new Bouncy(),new Bouncy()); }

    List<V> Bough(float k)
    {
        // 直的時候往上長 6.4 公尺，彎的時候梢頭垂到籃子的位置
        V tip=V.Lerp(new V(38.4f,6.5f,2.8f),new V(36.4f,.42f,1.2f),k), mid=V.Lerp(new V(39.1f,2.6f,3.2f),new V(39.2f,3.4f,3.3f),k), high=V.Lerp(new V(38.9f,4.8f,3.0f),new V(37.2f,4.3f,1.8f),k); var o=new List<V>();
        for(int i=0;i<=18;i++) { float t=i/18f, u=1-t; o.Add(root*(u*u*u)+mid*(3*u*u*t)+high*(3*u*t*t)+tip*(t*t*t)); } return o;
    }

    internal void Tick(float dt,float time)
    {
        foreach(var v in vines) v.Tick(); foreach(var l in lotuses) l.Tick(dt,time); balance.Tick(dt);
        for(int i=0;i<4;i++) { float k=sim.gates[i].open; gates[i].localPosition=sim.gates[i].At+V.up*(-2.62f*k); gates[i].gameObject.SetActive(k<.995f); }
        wheel.localRotation=Quaternion.Euler(-sim.wheel*Mathf.Rad2Deg*.6f,0,0); ice.localScale=new V(1.2f,1,1.1f)*Mathf.Max(.001f,sim.dam.ice); ice.gameObject.SetActive(sim.dam.ice>.02f); iceTop.localScale=V.one*Mathf.Max(.001f,sim.tank.ice*.8f); iceTop.gameObject.SetActive(sim.tank.ice>.02f);
        Lift(mill,sim.mill,2.28f,time); Lift(bolt,sim.bolt,2.32f,time); Lift(stone,sim.stone,2.35f,time); Lift(slit,sim.slit,2.25f,time); Lift(back,sim.back,2.25f,time); bolt.localRotation=back.localRotation=Quaternion.Euler(0,90,0);
        bool down=sim.stone.goal>0; plateDip=Mathf.Lerp(plateDip,down?-.055f:0,1-Mathf.Exp(-9*dt)); plate.localPosition=sim.plate+V.up*plateDip; if(sim.running) gear.localRotation=Quaternion.Euler(0,0,time*70);
        foreach(var (l,w,d) in banks) { var b=d.slope; float k=d.leaves; l.gameObject.SetActive(k>.02f); l.localScale=new V(b.hx*Mathf.Lerp(.5f,1,k),(b.y1-b.y0)*k*(d.snow>0?.94f:.86f),b.hz*Mathf.Lerp(.6f,1,k)); w.gameObject.SetActive(d.snow>.02f); w.localScale=new V(b.hx+.04f,(b.y1-b.y0)*Mathf.Lerp(.55f,1,d.snow),b.hz+.03f)*Mathf.Lerp(.9f,1,d.snow); }
        foreach(var (a,b,c,p,x,y,z) in plots)
        {
            float i=Mathf.Max(0,x.Tick(p.stage==Plot.Seed?.35f:p.stage==Plot.Sprout?1.3f:0,dt,150,11)), j=Mathf.Max(0,y.Tick(p.stage is Plot.Vine or Plot.Ripe?1:p.stage==Plot.Open?.55f:0,dt,110,11)), k=Mathf.Max(0,z.Tick(p.stage==Plot.Ripe?p==sim.bed?1.05f+.35f*Mathf.Clamp01(p.t):1:p.stage==Plot.Vine?.16f:0,dt,90,8));
            a.gameObject.SetActive(i>.02f); a.localScale=V.one*i; b.gameObject.SetActive(j>.02f); b.localScale=new V(j,Mathf.Min(j,1.1f),j); c.gameObject.SetActive(k>.02f); c.localScale=new V(k,k*(1+.12f*Mathf.Clamp(z.v*.2f,-1,1)),k); if(p.stage==Plot.Ripe && p.t>1) c.localRotation=Quaternion.Euler(3*Mathf.Sin(time*38),0,3*Mathf.Cos(time*33)); }
        // 紫霧第二層外套：田還空著時，上面飄一顆小南瓜指路
        bool plant=sim.zone==Zone.Finale && sim.fog.stage==2 && sim.bed.stage==Plot.Empty; if(sign.gameObject.activeSelf!=plant) sign.gameObject.SetActive(plant); if(plant) { sign.localPosition=sim.bed.at+V.up*(1.25f+.12f*Mathf.Sin(time*3)); sign.localRotation=Quaternion.Euler(0,time*70,0); sign.localScale=V.one*.34f; }
        // 竹子彈回去會來回晃幾下
        float want=sim.fling.bend; whipSpeed+=((want-whip)*(want>.5f?40:260)-whipSpeed*(want>.5f?11:7))*dt; whip+=whipSpeed*dt; if(Mathf.Abs(whip-boughAt)>.002f) { boughAt=whip; var path=Bough(Mathf.Clamp(whip,-.18f,1.05f)); GardenStage.Tube(boughMesh,path,.085f,new Color(.62f,.76f,.40f),.4f); basket.localPosition=path[^1]+V.down*.08f; var d=path[^1]-path[^2]; basket.localRotation=Quaternion.Slerp(Quaternion.FromToRotation(V.up,d),Quaternion.identity,Mathf.Clamp01(whip)); basket.localScale=V.one*Mathf.Lerp(.75f,1,whip); }
        // 燈籠：溫室架上、手上（不顯示）、地上
        bool held=sim.owned && !sim.placed; lantern.gameObject.SetActive(!held); if(!held) { lantern.localPosition=sim.placed?clock.lamp.at+V.up*(.02f):sim.lanternAt+V.down*.42f; lantern.localScale=V.one*(sim.placed?1.0f*Mathf.Clamp01(clock.lamp.r/2):1); lampGlow.GetComponent<MeshRenderer>().enabled=true; lantern.localRotation=Quaternion.Euler(0,time*14,0); }
        for(int i=0;i<spans.Length;i++) { var p=sim.span.pads[i]; float k=Mathf.Max(.14f,sim.span.open[i].x); spans[i].localPosition=new V(p.x,p.top-(1-Mathf.Min(k,1))*1.6f,p.z); spans[i].localRotation=Quaternion.Euler(0,i*70,2*Mathf.Sin(time*1.3f+i)); spans[i].localScale=new V(k*p.r*1.05f,1.2f,k*p.r*1.05f); spanStalk[i].localPosition=spans[i].localPosition+V.down*.05f; spanStalk[i].localScale=new V(2,6,2); }
        if(sim.swept && wallBlow<4) { wallBlow+=dt; wallPaper.SetFloat("_Blow",Mathf.Max(.001f,wallBlow*1.2f)); } wall.gameObject.SetActive(wallBlow<4 && (sim.zone==Zone.Chase || sim.zone==Zone.Peak)); veilGone=Mathf.MoveTowards(veilGone,sim.veil.off?1:0,dt*.8f); veil.gameObject.SetActive(veilGone<1); if(veil.gameObject.activeSelf) for(int i=0;i<puffs.Count;i++) { float k=Mathf.Clamp01((1-veilGone)*1.6f-(i%5)*.15f), b=1.7f+.10f*Mathf.Sin(time*1.4f+i*1.9f); puffs[i].localScale=new V(b,b*(1+.06f*Mathf.Sin(time*1.9f+i)),b)*k; }
        for(int i=0;i<press.Length;i++) { bool on=!sim.press[i] && clock.At(sim.pressAt[i])==GardenSim.PressSeason[i]; float k=Mathf.Max(0,shown[i].Tick(on?1:0,dt,120,10)); press[i].gameObject.SetActive(k>.03f); press[i].localScale=V.one*k*1.15f; press[i].localRotation=Quaternion.Euler(0,time*50+i*40,0); press[i].localPosition=sim.pressAt[i]+V.up*(.06f*Mathf.Sin(time*2+i)); }
    }
    static void Lift(Transform t,Hatch h,float height,float time) { t.localPosition=h.At+V.up*(h.open*height+(h.moving && h.goal>0?.01f*Mathf.Sin(time*47):0)); t.gameObject.SetActive(h.open<.995f); }
    /// 走遠的區域不畫小東西；山壁與地面永遠都在，不會突然冒出來。
    internal void Cull(V p)
    {
        for(int i=0;i<3;i++) { bool on=i switch{0=>p.x<-2,1=>p.x>4,_=>p.z>-2 || p.y>3}; foreach(var r in s.greens[i]) if(r.enabled!=on) r.enabled=on; }
    }
}
}
