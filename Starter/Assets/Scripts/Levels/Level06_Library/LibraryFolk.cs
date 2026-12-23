using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level06_Library
{
/// 館裡會聽聲音的紙人警衛與書蟲，還有喜歡光的紙蛾。位置與情緒都讀 LibrarySim。
internal sealed class LibraryFolk : MonoBehaviour
{
    sealed class Body { public Listener who; public Transform root,head,shut,eyes,armL,armR,legL,legR,bell,cap; public readonly List<Transform> chain=new(); public readonly List<V> trail=new(); public float wake,phase,duck; }
    readonly List<Body> bodies=new(); LibraryHall hall; LibrarySim sim; LibraryWings wings; Transform moth,wingL,wingR,lapBook; V mothFrom;

    internal void Build(LibraryHall h,LibrarySim s,LibraryWings w,Transform lap)
    {
        hall=h; sim=s; wings=w; lapBook=lap; foreach(var e in s.ears) if(e.kind!=EarKind.Owl) bodies.Add(e.kind==EarKind.Worm?Worm(e):Guard(e));
        moth=new GameObject("Moth").transform; moth.SetParent(wings.rooms[3],false); hall.Copy("MothBody",moth); wingL=hall.Copy("MothWingL",moth); wingR=hall.Copy("MothWingR",moth); moth.localScale=V.one*1.05f; var shine=hall.Lamp("Moth light",LightType.Point,V.up*.2f,new Color(1,.85f,.6f),.35f,1.8f,moth); shine.shadows=LightShadows.None;
        hall.Hide("GuardBody","GuardLap","GuardLeg","GuardHead","GuardShut","GuardEyes","GuardArm","GuardBell","Nightcap","WormHead","WormSeg","WormTail","MothBody","MothWingL","MothWingR");
    }
    Transform Part(string name,Transform parent,V at) { var t=hall.Copy(name,parent); t.localPosition=at; return t; }

    Body Guard(Listener e)
    {
        bool walks=e.kind==EarKind.Walker; var b=new Body{who=e,phase=bodies.Count*1.7f}; b.root=new GameObject(walks?"Sleepwalker":"Guard").transform; b.root.SetParent(wings.rooms[(int)e.room],false); float seat=walks?.50f:.54f; Part("GuardBody",b.root,new(0,seat,0));
        b.head=new GameObject("Head").transform; b.head.SetParent(b.root,false); b.head.localPosition=new(0,seat+.76f,0); Part("GuardHead",b.head,V.zero); b.shut=Part("GuardShut",b.head,V.zero); b.eyes=Part("GuardEyes",b.head,V.zero);
        if(walks) { b.cap=Part("Nightcap",b.head,new(0,.44f,0)); b.legL=Part("GuardLeg",b.root,new(-.14f,.52f,0)); b.legR=Part("GuardLeg",b.root,new(.14f,.52f,0)); } else Part("GuardLap",b.root,new(0,seat+.05f,0));
        b.armL=Part("GuardArm",b.root,new(-.31f,seat+.68f,0)); b.armR=Part("GuardArm",b.root,new(.31f,seat+.68f,0)); b.bell=Part("GuardBell",b.armR,new(0,-.44f,0)); b.bell.localRotation=Quaternion.Euler(180,0,0); return b;
    }
    Body Worm(Listener e)
    {
        var b=new Body{who=e,phase=bodies.Count*2.1f}; b.root=new GameObject("Bookworm").transform; b.root.SetParent(wings.rooms[(int)e.room],false); b.head=Part("WormHead",b.root,V.zero); for(int i=0;i<7;i++) { var s=Part("WormSeg",b.root,V.zero); s.localScale=V.one*(1-i*.045f); b.chain.Add(s); } b.chain.Add(Part("WormTail",b.root,V.zero)); return b;
    }

    /// 頭上的位置，給介面標出耳朵。
    internal static V Head(Listener e) => LibraryWings.U(e.Head);

    internal void Show(V eye,float dt)
    {
        foreach(var b in bodies)
        {
            if(!wings.Seen((int)b.who.room)) continue; var e=b.who; float level=sim.scold>0 && sim.caughtBy==e?1:Mathf.Clamp01(e.alert/100); b.wake=Mathf.MoveTowards(b.wake,sim.scold>0 && sim.caughtBy==e?1:e.alert>45?.6f:0,dt*3);
            if(e.kind==EarKind.Worm) Crawl(b,dt,level); else Doze(b,eye,dt,level);
        }
        if(wings.Seen(3))
        {
            var at=LibraryWings.U(sim.mothPos); bool rest=sim.mothSettled || (at-mothFrom).sqrMagnitude<1e-6f && !sim.mothBlocks; var go=at-mothFrom; go.y=0; if(go.sqrMagnitude>1e-6f) moth.localRotation=Quaternion.Slerp(moth.localRotation,Quaternion.LookRotation(-go),1-Mathf.Exp(-7*dt)); mothFrom=at; float t=Time.time;
            moth.localPosition=at+new V(.05f*Mathf.Sin(t*2.1f),(rest?.38f:.12f)+.05f*Mathf.Sin(t*3.3f),.05f*Mathf.Cos(t*1.7f)); float flap=rest?28+22*Mathf.Sin(t*2.2f):18+52*Mathf.Sin(t*17); wingL.localRotation=Quaternion.Euler(0,0,-flap); wingR.localRotation=Quaternion.Euler(0,0,flap);
        }
    }

    void Doze(Body b,V eye,float dt,float level)
    {
        var e=b.who; float t=Time.time+b.phase; bool alarm=sim.scold>0 && sim.caughtBy==e; b.root.localPosition=LibraryWings.U(e.pos); b.root.localRotation=Quaternion.Euler(0,e.yaw+180,0); float w=b.wake,breath=Mathf.Sin(t*1.5f);
        // 睡著的時候頭一點一點往下掉，再抖一下抬起來。
        float drop=Mathf.Repeat(t*.16f,1),nod=drop<.86f?Mathf.Lerp(4,24,drop/.86f):Mathf.Lerp(24,4,(drop-.86f)/.14f); V to=b.root.InverseTransformPoint(eye)-b.head.localPosition; float turn=Mathf.Clamp(Mathf.Atan2(-to.x,-to.z)*Mathf.Rad2Deg,-70,70);
        b.head.localRotation=Quaternion.Euler(-Mathf.Lerp(nod,0,w),turn*w+(e.distract>0?-30*(1-w):0),Mathf.Lerp(6*Mathf.Sin(t*.7f),alarm?6*Mathf.Sin(t*40):0,w)); b.shut.gameObject.SetActive(w<.35f); b.eyes.gameObject.SetActive(w>=.35f); b.eyes.localScale=new(1,Mathf.Lerp(.5f,1.15f,Mathf.InverseLerp(.35f,1,w)),1);
        b.root.localScale=new(1+.012f*breath,1-.012f*breath,1);
        if(e.kind==EarKind.Walker)
        {
            float step=e.pace*4.2f; bool moving=sim.scold<=0; b.legL.localRotation=Quaternion.Euler(moving?26*Mathf.Sin(step):0,0,0); b.legR.localRotation=Quaternion.Euler(moving?-26*Mathf.Sin(step):0,0,0); float lift=alarm?-150:sim.chase?-70+30*Mathf.Sin(t*13):88; b.armL.localRotation=Quaternion.Euler(lift+4*breath,0,-6); b.armR.localRotation=Quaternion.Euler(lift-4*breath,0,6); b.root.localPosition+=V.up*.03f*Mathf.Abs(Mathf.Sin(step));
            b.root.localRotation*=Quaternion.Euler(0,0,3*Mathf.Sin(step)); return;
        }
        bool holds=e==sim.ears[3] && sim.carrying!=(int)Tome.Storm && !sim.returned[(int)Tome.Storm]; float hug=e==sim.ears[3]?1:0; b.armL.localRotation=Quaternion.Euler(Mathf.Lerp(24,62,hug),0,Mathf.Lerp(6,34,hug)); b.armR.localRotation=alarm?Quaternion.Euler(150+16*Mathf.Sin(t*34),0,0):Quaternion.Euler(Mathf.Lerp(24,holds?62:50,hug),0,-Mathf.Lerp(6,34,hug)); b.bell.gameObject.SetActive(hug<.5f || alarm);
        if(hug>0 && holds) { lapBook.gameObject.SetActive(true); lapBook.position=b.root.TransformPoint(new(0,.88f+.012f*breath,-.33f-.35f*Mathf.SmoothStep(0,1,sim.pull))); lapBook.rotation=b.root.rotation*Quaternion.Euler(10,90,0); lapBook.localScale=V.one*1.05f; }
    }

    void Crawl(Body b,float dt,float level)
    {
        var e=b.who; V at=LibraryWings.U(e.pos)+V.up*(e.height+.24f); if(b.trail.Count==0 || (at-b.trail[0]).sqrMagnitude>9) { b.trail.Clear(); for(int i=0;i<160;i++) b.trail.Add(at-Quaternion.Euler(0,e.yaw,0)*V.forward*(i*.02f)); }
        while((at-b.trail[0]).magnitude>.02f) { b.trail.Insert(0,V.MoveTowards(b.trail[0],at,.02f)); if(b.trail.Count>160) b.trail.RemoveAt(b.trail.Count-1); if(b.trail.Count>159 && (at-b.trail[0]).magnitude>3) break; }
        float t=Time.time+b.phase; bool curious=e.hasGoal || e.alert>25; float raise=curious?.22f+.05f*Mathf.Sin(t*6):.05f*Mathf.Abs(Mathf.Sin(e.pace*7)); b.head.localPosition=b.trail[0]+V.up*raise; b.head.localRotation=Quaternion.Euler(curious?-10:4,e.yaw+180+(curious?18*Mathf.Sin(t*2.6f):6*Mathf.Sin(t*.9f)),curious?10*Mathf.Sin(t*1.7f):0); b.head.localScale=V.one*(1+.12f*b.wake+.03f*Mathf.Sin(t*(4+level*14)));
        for(int i=0;i<b.chain.Count;i++) { int k=Mathf.Min(b.trail.Count-2,10+i*13); V p=b.trail[k],d=b.trail[k-1]-b.trail[k+1>=b.trail.Count?k:k+1]; b.chain[i].localPosition=p+V.up*(.055f*Mathf.Sin(e.pace*7-i*.95f)+(i==0?raise*.35f:0)-.02f); if(d.sqrMagnitude>1e-8f) b.chain[i].localRotation=Quaternion.LookRotation(-d); }
    }
}
}
