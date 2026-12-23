using UnityEngine;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;

namespace MingChuan.Level05_Gym
{
/// 小熊在體育館的動作：跑、跳、翻滾、墜擊、抓單槓、披羽球飄、被打飛、灌籃。做什麼由規則決定，這裡只管演。
internal sealed class GymBear
{
    GymHall hall; GymSim sim; internal Transform root, tumble; internal BearRig rig; Transform skirt, cork; float face, spin, age, stride, open, roll, reach, pop; Move was; internal bool hangEnd; internal float swing; internal V end; internal System.Action step; float trail;
    const float Middle=.56f;

    internal void Build(GymHall h)
    {
        hall=h; sim=h.sim; root=h.Group("Player",V.zero); tumble=h.Group("Tumble",V.up*Middle,root); rig=new GameObject("Bear").AddComponent<BearRig>(); rig.transform.SetParent(h.transform,false); rig.transform.localPosition=V.zero; rig.Build(h); rig.transform.SetParent(tumble,false); rig.transform.localPosition=V.down*Middle; rig.size=.92f;
        skirt=h.Part("SkirtOut",rig.Body); skirt.localPosition=new V(0,.50f,0); cork=h.Part("CorkHat",rig.Head); cork.localPosition=new V(0,.90f,0); skirt.gameObject.SetActive(false); cork.gameObject.SetActive(false); face=sim.face;
    }
    internal void Face(float a) => face=a;
    internal void News(GymEvent e)
    {
        switch(e.what)
        {
            case GymNews.Jump: rig.Bounce(.62f); spin=0; break; case GymNews.High: case GymNews.Super: case GymNews.Spring: rig.Bounce(1); spin=1; break; case GymNews.Long: rig.Bounce(.7f); break; case GymNews.Swing: spin=1; break;
            case GymNews.Land: rig.Bounce(-Mathf.Clamp(e.power*.05f,.12f,.8f)); spin=0; break; case GymNews.Slam: rig.Bounce(-1); spin=0; break; case GymNews.Pound: spin=.7f; break; case GymNews.Stomp: case GymNews.Pop: rig.Bounce(.8f); spin=0; break; case GymNews.Hurt: case GymNews.Knock: case GymNews.SuitLost: rig.Hurt(); spin=0; break; case GymNews.Suit: pop=1; break; case GymNews.Back: spin=0; face=sim.face; break;
        }
    }
    internal void Tick(float dt)
    {
        age+=dt; if(dt<=0) dt=1e-4f; var p=hall.Bear; float speed=Mathf.Sqrt(sim.vx*sim.vx+sim.vz*sim.vz); bool ground=sim.grounded, run=sim.move==Move.Run; face=Mathf.MoveTowardsAngle(face,sim.face,dt*1500);
        root.localPosition=p; rig.tuck=Mathf.MoveTowards(rig.tuck,sim.move==Move.Roll?1:sim.move==Move.Pound?.8f:0,dt*12); reach=Mathf.MoveTowards(reach,sim.move is Move.Hang||hangEnd||sim.move==Move.Dunk?1:sim.floating?.45f:0,dt*9); rig.reach=reach; float tilt=0;
        if(sim.move==Move.Roll) { roll+=dt*900; tilt=roll; } else { roll=0; if(sim.move==Move.Dunk) tilt=Mathf.SmoothStep(0,1,Mathf.Clamp01(sim.hang/1.2f))*720; else if(spin>0 && !ground) { spin=Mathf.MoveTowards(spin,0,dt*1.9f); tilt=360*(1-spin); } }
        tumble.localRotation=Q.Euler(tilt,0,0); root.localRotation=Q.Euler(0,face,0);
        if(sim.move==Move.Hang) { var b=sim.map.bars[sim.bar]; float a=sim.swing*(Mathf.Cos((face-b.yaw)*Mathf.Deg2Rad)>=0?1:-1); var q=Q.Euler(0,face,0)*Q.Euler(-a,0,0); root.localRotation=q; root.localPosition=new V(b.x,b.y,b.z)+q*V.down*GymSim.Tall+(p-new V(b.x,p.y,b.z)); }
        if(hangEnd) { swing+=dt; root.localPosition=V.Lerp(root.localPosition,end,Mathf.Clamp01(swing*7)); root.localRotation=Q.Euler(0,180,0)*Q.Euler(26*Mathf.Sin(swing*4.4f)*Mathf.Exp(-swing*.35f),0,0); tumble.localRotation=Q.identity; }
        float lean=0; if(sim.floating) { root.localRotation*=Q.Euler(10,0,9*Mathf.Sin(age*3.1f)); } if(sim.move==Move.Hurt) lean=0; rig.Pose(ground&&run?Mathf.Clamp01(speed/GymSim.RunSpeed)*(sim.dashing?1.22f:1):0,ground||hangEnd,sim.vy,dt);
        // 羽球裝：平常收著，飄的時候張開
        bool on=sim.suit && !hangEnd; if(skirt.gameObject.activeSelf!=on) { skirt.gameObject.SetActive(on); cork.gameObject.SetActive(on); } pop=Mathf.MoveTowards(pop,0,dt*3); open=Mathf.Lerp(open,sim.floating?1:0,1-Mathf.Exp(-12*dt)); if(on) { float s=1+.5f*pop, flap=.05f*Mathf.Sin(age*26)*open; skirt.localScale=new V((.78f+.55f*open+flap)*s,(.74f-.22f*open)*s,(.78f+.55f*open+flap)*s); cork.localScale=V.one*s; }
        // 被打到之後閃一下，代表暫時打不到
        bool blink=sim.invulnerable>0 && sim.move!=Move.Hurt && sim.clock>1 && !sim.waving && sim.hits>0 && Mathf.Repeat(age,.16f)<.06f; foreach(var r in Renderers()) if(r.enabled==blink) r.enabled=!blink;
        if(ground && run && speed>1.5f) { stride+=speed*dt; if(stride>1.55f) { stride=0; step?.Invoke(); if(sim.dashing) PaintedStage.Burst(hall.dust,hall.transform.TransformPoint(p+V.up*.1f),2); } } else stride=1.1f;
        trail-=dt; if(trail<=0 && (sim.move is Move.Roll or Move.Pound or Move.Dunk || !ground && speed>9.5f)) { trail=.035f; PaintedStage.Burst(sim.move==Move.Dunk?hall.sparks:hall.dust,hall.transform.TransformPoint(p+V.up*.6f),1); }
    }
    Renderer[] all; Renderer[] Renderers() => all??=root.GetComponentsInChildren<Renderer>(true);
}
}
