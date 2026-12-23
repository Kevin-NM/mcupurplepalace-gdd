using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level14_Garden
{
/// 春天的藤蔓階梯：枯藤與花苞四季都看得到，春天莖先爬上去，再一片一片撐開踏板。長不長、站不站得住由 Sprouts 決定。
internal sealed class VineView
{
    readonly Sprouts sim; readonly Material[] stems; readonly Transform[] leaves; readonly int arms;
    /// 舊庭園的兩面藤用 Blender 做好的莖；新的兩面用程式沿著踏階拉出來。
    internal VineView(GardenStage s,Sprouts sim,string stem,int count,int arms,Func<Pad,(V root,float yaw)> seat)
    {
        this.sim=sim; this.arms=arms; int n=sim.pads.Length; leaves=new Transform[n];
        for(int i=0;i<n;i++) { var p=sim.pads[i]; var (at,yaw)=seat(p); var t=leaves[i]=s.Copy("VineStep",s.transform); t.localPosition=at; t.localRotation=Quaternion.Euler(0,yaw,0); }
        if(stem!=null) { stems=new Material[count]; for(int i=0;i<count;i++) stems[i]=s.Mine(s.Find(stem+i)); return; }
        stems=new Material[3]; float face=sim.pads[0].z+.44f, low=sim.pads[0].top-.42f; V a=new(sim.pads[0].x,low,face), b=new(sim.pads[n-1].x,sim.pads[n-1].top+.25f,face);
        for(int k=0;k<3;k++)
        {
            var path=new List<V>(); for(int i=0;i<=34;i++) { float t=i/34f; path.Add(V.Lerp(a+V.left*(.35f*(k-1)),b,Mathf.Pow(t,k==2?1.25f:1))+new V(0,.17f*Mathf.Sin(i*.9f+k*2),-.05f*Mathf.Sin(i*.6f+k))); }
            stems[k]=s.Own(s.Paper("LibVine",0,0)); s.Rope("Vine",path,.085f-.018f*k,Color.white,stems[k]); s.Rope("Dry vine",path.ConvertAll(q=>q+V.forward*.03f),.030f,new Color(.60f,.46f,.36f),s.Paper("LibBark",1,0));
        }
        foreach(var p in sim.pads) { var bud=s.Copy("LotusFlower",s.transform); bud.localPosition=new V(p.x,p.top-.03f,face-.08f); bud.localRotation=Quaternion.Euler(-70,0,0); bud.localScale=V.one*.30f; }
    }
    internal void Tick()
    {
        int n=leaves.Length; for(int i=0;i<stems.Length;i++) stems[i].SetFloat("_Grow",arms>0 && i>=stems.Length-arms?Mathf.Clamp01((sim.grow-.85f*(i-(stems.Length-arms))/arms)*5)*1.1f:sim.grow);
        for(int i=0;i<n;i++) { float k=Mathf.Max(0,sim.open[i].x); leaves[i].gameObject.SetActive(k>.02f); leaves[i].localScale=new V(1.12f*k,k,1.04f*k); }
    }
}

/// 荷葉：春天是小嫩葉、夏天撐高、秋天枯垂、冬天平平凍在冰裡。大的兩片載得動人，高度跟著 Raft。
internal sealed class Lotus
{
    readonly SeasonClock clock; readonly Raft raft; readonly Transform leaf, stalk, flower, pod; readonly Bouncy size=new(){x=1}, bloom=new(), seed=new(); readonly V at; readonly float radius, high, phase, floor; float y=-.24f, tilt, speed;
    internal Lotus(GardenStage s,SeasonClock clock,Raft raft,V at,float radius,float high,int n)
    {
        this.clock=clock; this.raft=raft; this.at=at; this.radius=radius; this.high=high; floor=at.y; phase=n*1.7f;
        leaf=s.Copy("LotusLeaf",s.transform); stalk=s.Copy("LotusStalk",s.transform); flower=s.Copy("LotusFlower",s.transform); pod=s.Copy("LotusPod",s.transform);
    }
    internal void Tick(float dt,float time)
    {
        bool big=raft!=null; int s=clock.At(new V(at.x,floor+y,at.z)); float k;
        if(big) { y=raft.y; k=Mathf.Max(.05f,raft.size.x); } else { y=Mathf.SmoothDamp(y,s switch{1=>high,3=>-.225f,0=>-.25f,_=>.12f},ref speed,s==1?.42f:.26f,12,dt); k=Mathf.Max(.05f,size.Tick(s switch{0=>.38f,2=>.82f,_=>1},dt,s==1?70:120,s==1?9:14)); }
        tilt=Mathf.Lerp(tilt,s==2?34:0,1-Mathf.Exp(-5*dt)); float sway=big?0:s==1?2.6f*Mathf.Sin(time*1.1f+phase):0, turn=phase*57, h=floor+y;
        leaf.localPosition=new V(at.x,h+.03f,at.z); leaf.localRotation=Quaternion.Euler(tilt+sway,turn,sway*.6f); leaf.localScale=new V(k*radius,big?1:radius,k*radius);
        stalk.localPosition=new V(at.x,h-.01f,at.z); stalk.localScale=new V(big?2.0f:.75f,y+1.5f,big?2.0f:.75f); float f=Mathf.Max(0,bloom.Tick(s==1?1:0,dt,90,9)), p=Mathf.Max(0,seed.Tick(s==2?1:0,dt,120,11)); var side=Quaternion.Euler(0,turn+130,0)*V.forward*(radius*(big?.72f:.9f)+.12f);
        flower.gameObject.SetActive(f>.02f); flower.localPosition=new V(at.x,floor+(big?-.18f:y+.05f),at.z)+(big?side.normalized*(radius+.42f):side)+V.up*(big?0:.16f); flower.localScale=V.one*f*(big?1.15f:1.05f); flower.localRotation=Quaternion.Euler(0,turn,0);
        pod.gameObject.SetActive(p>.02f); pod.localPosition=new V(at.x,floor+.30f,at.z)+side; pod.localScale=V.one*p*1.2f; pod.localRotation=Quaternion.Euler(14,turn,9);
    }
}

/// 石碗與石門共用一條繩子。
internal sealed class BalanceView
{
    readonly Scale sim; readonly Transform bowl, door, snow, heap, ropeA, ropeB; readonly Material heapPaper; readonly V gate, overBowl, overDoor; float blow;
    internal BalanceView(GardenStage s,GardenGround g,Scale sim)
    {
        this.sim=sim; gate=g.Spot("door").At; overBowl=g.Spot("pulleyBowl").At; overDoor=g.Spot("pulleyDoor").At; bowl=s.Take("Bowl"); door=s.Take("Door"); snow=s.Take("SnowHeap",bowl); snow.localPosition=V.zero; door.localPosition=gate;
        heapPaper=s.Own(s.LeafPaper); heap=s.Card("Leaf heap",s.Own(GardenFoliage.Heap(1.5f,.78f,900,5)),heapPaper).transform; heap.localPosition=sim.at; var r=heap.GetComponent<MeshRenderer>(); r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows=true;
        ropeA=s.Rope("Bowl rope",new List<V>{V.zero,V.up},.035f,new Color(.94f,.78f,.50f),s.Paper("LibCloth",0,0)); ropeB=s.Rope("Door rope",new List<V>{V.zero,V.up},.035f,new Color(.94f,.78f,.50f),s.Paper("LibCloth",0,0)); if(sim.blown) { blow=5; heap.gameObject.SetActive(false); }
    }
    internal void Tick(float dt)
    {
        if(sim.blown && blow<4) { blow+=dt; heapPaper.SetFloat("_Blow",Mathf.Max(.001f,blow*1.15f)); if(blow>=4) heap.gameObject.SetActive(false); }
        snow.gameObject.SetActive(sim.snowed>.01f); snow.localScale=new V(.94f,.94f*sim.snowed,.94f)*Mathf.Lerp(.7f,1,sim.snowed); float open=sim.door.open*2.02f;
        bowl.localPosition=new V(sim.at.x,sim.Drop,sim.at.z); door.localPosition=new V(gate.x,open+(sim.door.moving && sim.door.goal>0?.012f*Mathf.Sin(Time.time*47):0),gate.z); Stretch(ropeA,new V(sim.at.x,sim.Drop+2.0f,sim.at.z),overBowl); Stretch(ropeB,new V(gate.x,open+2.32f,gate.z),overDoor);
    }
    static void Stretch(Transform t,V a,V b) { t.localPosition=a; t.localRotation=Quaternion.FromToRotation(V.up,b-a); t.localScale=new V(1,(b-a).magnitude,1); }
}

/// 花瓣與花蕊：飄在原地發光，撿到後飛進轉盤，回樹旁再飛上石座或枝頭。
internal sealed class TreasureView
{
    internal static readonly Color[] Glow={new(.95f,.36f,.52f),new(.40f,.80f,.36f),new(1f,.52f,.16f),new(.36f,.66f,1f),new(1,.62f,.42f)};
    readonly Treasure sim; readonly Transform t, halo; V from; float spin; Treasure.State was=Treasure.State.Waiting; float grab; readonly float big;
    internal TreasureView(GardenStage s,Treasure sim) { this.sim=sim; bool petal=sim.id<4; big=petal?1.4f:1.7f; t=petal?s.Take("Charm"+sim.id):s.Copy("Stamen",s.transform); s.Flat(t,petal?2.1f:1.6f); halo=s.Halo(t,Glow[Mathf.Min(sim.id,4)]*.65f); t.localPosition=sim.home; }
    internal void Tick(float dt,float time,V hand)
    {
        spin+=dt*(sim.state==Treasure.State.Set?40:80); grab+=dt; if(sim.state!=was) { from=was==Treasure.State.Held?hand:t.localPosition; if(sim.state==Treasure.State.Held) grab=0; was=sim.state; }
        bool show=sim.state!=Treasure.State.Hidden && (sim.state!=Treasure.State.Held || grab<.45f) && (sim.state!=Treasure.State.Flying || sim.clock>0); if(t.gameObject.activeSelf!=show) t.gameObject.SetActive(show); if(!show) return; halo.localScale=V.one*(1.9f*Mathf.Clamp01(((hand-t.localPosition).magnitude-1.6f)/4));
        switch(sim.state)
        {
            case Treasure.State.Waiting: t.localPosition=sim.home+V.up*(.09f*Mathf.Sin(time*2+sim.id)); t.localRotation=Quaternion.Euler(0,spin,0); t.localScale=V.one*big; break;
            case Treasure.State.Held: { float k=grab/.45f; t.localPosition=V.Lerp(from,hand,k*k); t.localScale=V.one*Mathf.Lerp(big,.15f,k); t.localRotation=Quaternion.Euler(0,spin+k*700,0); break; }
            case Treasure.State.Flying: { float k=Mathf.Clamp01(sim.clock/.8f), s=k*k*(3-2*k); t.localPosition=V.Lerp(from,sim.slot,s)+V.up*(1.4f*Mathf.Sin(Mathf.PI*k)); t.localScale=V.one*Mathf.Lerp(.3f,1.2f,k); t.localRotation=Quaternion.Euler(0,spin+k*720,0); break; }
            default: t.localPosition=sim.slot+V.up*(.03f*Mathf.Sin(time*1.5f+sim.id)); t.localRotation=Quaternion.Euler(0,spin,0); t.localScale=V.one*(1.05f+.25f*Mathf.Exp(-sim.clock*5)); break;
        }
    }
}
}
