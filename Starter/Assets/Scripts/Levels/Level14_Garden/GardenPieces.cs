using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level14_Garden
{
/// 春天的藤蔓階梯：枯藤與花苞四季都看得到，春天莖先爬上去，再一片一片撐開踏板。
internal sealed class VineClimb
{
    readonly SeasonClock clock; readonly GardenGround ground;
    readonly Material[] stems; readonly Transform[] leaves; readonly Bouncy[] open;
    internal readonly Pad[] pads; readonly V root; readonly int arms;
    internal float grow; internal Action<V> Popped;

    internal VineClimb(GardenStage s,SeasonClock clock,GardenGround ground,string stem,int count,int arms,string step,Func<Anchor,(V root,float yaw)> seat)
    {
        this.clock=clock; this.ground=ground; this.arms=arms; stems=new Material[count];
        for(int i=0;i<count;i++) stems[i]=s.Mine(s.Find(stem+i));
        var spots=new List<Anchor>(); foreach(var a in ground.map.anchors) if(a.name.StartsWith(step)) spots.Add(a);
        leaves=new Transform[spots.Count]; open=new Bouncy[spots.Count]; pads=new Pad[spots.Count]; root=spots[0].At;
        for(int i=0;i<spots.Count;i++)
        {
            var a=spots[i]; var (at,yaw)=seat(a); var t=leaves[i]=s.Copy("VineStep",s.transform); t.localPosition=at; t.localRotation=Quaternion.Euler(0,yaw,0); open[i]=new Bouncy();
            pads[i]=new Pad{name=a.name,x=a.x,z=a.z,r=a.r,top=a.y}; ground.pads.Add(pads[i]);
        }
    }

    internal void Tick(float dt)
    {
        bool spring=clock.At(root)==SeasonClock.Spring; grow=Mathf.MoveTowards(grow,spring?1.1f:0,dt*(spring?1.7f:3.2f)); int n=leaves.Length;
        for(int i=0;i<stems.Length;i++) stems[i].SetFloat("_Grow",arms>0 && i>=stems.Length-arms?Mathf.Clamp01((grow-.85f*(i-(stems.Length-arms))/arms)*5)*1.1f:grow);
        for(int i=0;i<n;i++)
        {
            float k=Mathf.Max(0,open[i].Tick(grow>(i+.7f)/n?1:0,dt,190,12)); leaves[i].gameObject.SetActive(k>.02f); leaves[i].localScale=new V(1.12f*k,k,1.04f*k);
            bool live=k>.5f; if(live && !pads[i].live) { ground.sprung.Add(pads[i]); Popped?.Invoke(new V(pads[i].x,pads[i].top,pads[i].z)); }
            pads[i].live=live;
        }
    }
}

/// 荷葉：春天是小嫩葉、夏天撐高、秋天枯垂、冬天平平凍在冰裡。大的兩片載得動人。
internal sealed class Lotus
{
    readonly SeasonClock clock; readonly GardenGround ground; readonly Transform leaf, stalk, flower, pod; readonly Bouncy size=new(), bloom=new(), seed=new();
    internal readonly Pad pad; internal readonly V at; readonly float radius, high, phase; readonly bool big;
    internal float y=-.24f; float tilt, speed; internal Action Lifted; int was=3;

    internal Lotus(GardenStage s,SeasonClock clock,GardenGround ground,V at,float radius,float high,bool big,int seedNumber)
    {
        this.clock=clock; this.ground=ground; this.at=at; this.radius=radius; this.high=high; this.big=big; phase=seedNumber*1.7f; size.x=1;
        leaf=s.Copy("LotusLeaf",s.transform); stalk=s.Copy("LotusStalk",s.transform); leaf.localRotation=Quaternion.Euler(0,seedNumber*77,0);
        flower=s.Copy("LotusFlower",s.transform); pod=s.Copy("LotusPod",s.transform);
        if(big) { pad=new Pad{name="lotus "+seedNumber,x=at.x,z=at.z,r=radius,live=true}; ground.pads.Add(pad); }
    }

    internal void Tick(float dt,float time)
    {
        int s=clock.At(new V(at.x,y,at.z)); float goal=s switch{1=>high,3=>-.225f,0=>-.25f,_=>big?.05f:.12f}; float want=s switch{0=>.38f,2=>.82f,_=>1};
        if(s==1 && was!=1 && big) Lifted?.Invoke(); was=s;
        y=Mathf.SmoothDamp(y,goal,ref speed,s==1?.42f:.26f,12,dt); float k=Mathf.Max(.05f,size.Tick(want,dt,s==1?70:120,s==1?9:14)); tilt=Mathf.Lerp(tilt,s==2?34:0,1-Mathf.Exp(-5*dt));
        float sway=big?0:s==1?2.6f*Mathf.Sin(time*1.1f+phase):0, turn=phase*57;
        leaf.localPosition=new V(at.x,y+.03f,at.z); leaf.localRotation=Quaternion.Euler(tilt+sway,turn,sway*.6f); leaf.localScale=new V(k*radius,big?1:radius,k*radius);
        stalk.localPosition=new V(at.x,y-.01f,at.z); float l=y+1.5f; stalk.localScale=new V(big?2.0f:.75f,l,big?2.0f:.75f);
        float f=Mathf.Max(0,bloom.Tick(s==1?1:0,dt,90,9)), p=Mathf.Max(0,seed.Tick(s==2?1:0,dt,120,11));
        var side=Quaternion.Euler(0,turn+130,0)*V.forward*(radius*(big?.72f:.9f)+.12f);
        flower.gameObject.SetActive(f>.02f); flower.localPosition=new V(at.x,big?-.18f:y+.05f,at.z)+(big?side.normalized*(radius+.42f):side)+V.up*(big?.0f:.16f); flower.localScale=V.one*f*(big?1.15f:1.05f); flower.localRotation=Quaternion.Euler(0,turn,0);
        pod.gameObject.SetActive(p>.02f); pod.localPosition=new V(at.x,.30f,at.z)+side; pod.localScale=V.one*p*1.2f; pod.localRotation=Quaternion.Euler(14,turn,9);
        if(!big) return;
        bool live=(s==1 || s==3) && k>.75f; if(live && !pad.live) ground.sprung.Add(pad); pad.live=live; pad.top=y+.035f;
    }
}

/// 石碗與石門共用一條繩子。落葉堆先蓋著碗；秋風吹開後，人站上去或積雪都能把門吊起來。
internal sealed class BalanceDoor
{
    readonly SeasonClock clock; readonly GardenGround ground; readonly GardenStage stage; readonly Transform bowl, door, snow, heap, ropeA, ropeB; readonly Material heapPaper;
    readonly Anchor spot, gate; readonly V overBowl, overDoor; internal readonly Pad pad; readonly Block slab;
    internal bool blown; internal float load, opening, snowed, blow; internal bool pressed, jammed;
    internal Action Blown, Rumble, Thud; bool moving;

    internal BalanceDoor(GardenStage s,SeasonClock clock,GardenGround ground)
    {
        stage=s; this.clock=clock; this.ground=ground; spot=ground.Spot("bowl"); gate=ground.Spot("door"); overBowl=ground.Spot("pulleyBowl").At; overDoor=ground.Spot("pulleyDoor").At;
        bowl=s.Take("Bowl"); door=s.Take("Door"); snow=s.Take("SnowHeap",bowl); snow.localPosition=V.zero; door.localPosition=new V(gate.x,0,gate.z);
        heapPaper=s.Own(s.LeafPaper); heap=s.Card("Leaf heap",s.Own(GardenFoliage.Heap(1.5f,.78f,900,5)),heapPaper).transform; heap.localPosition=new V(spot.x,0,spot.z); var r=heap.GetComponent<MeshRenderer>(); r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows=true;
        ropeA=Rope(s,"Bowl rope"); ropeB=Rope(s,"Door rope");
        pad=new Pad{name="bowl",x=spot.x,z=spot.z,r=.96f,thin=false}; ground.pads.Add(pad);
        slab=new Block{name="door",kind=0,x=gate.x,z=gate.z,hx=gate.r,hz=.13f}; ground.blocks.Add(slab);
    }

    static Transform Rope(GardenStage s,string name)
    {
        const int n=7; var v=new V[n*2]; var c=new Color[n*2]; var t=new List<int>(); var u=new Vector2[n*2];
        for(int i=0;i<n;i++) { float a=i*Mathf.PI*2/n; for(int k=0;k<2;k++) { v[i*2+k]=new V(Mathf.Cos(a)*.035f,k,Mathf.Sin(a)*.035f); c[i*2+k]=new Color(.94f,.78f,.50f,1); u[i*2+k]=new Vector2(i/7f,k*2); } int j=(i+1)%n; t.AddRange(new[]{i*2,i*2+1,j*2+1,i*2,j*2+1,j*2}); }
        var m=s.Own(new Mesh{name=name,vertices=v,colors=c,uv=u,triangles=t.ToArray()}); m.RecalculateNormals(); m.RecalculateBounds(); return s.Card(name,m,s.Paper("LibCloth",0,0)).transform;
    }

    internal void Tick(float dt,GardenWalker who)
    {
        var at=new V(spot.x,0,spot.z); int season=clock.At(at);
        // 要人在旁邊，秋風才吹：不會在別處換季時錯過
        var near=who.pos-at; near.y=0; if(!blown && season==SeasonClock.Autumn && near.magnitude<7) { blown=true; ground.pitOpen=true; Blown?.Invoke(); }
        if(blown && blow<4) { blow+=dt; heapPaper.SetFloat("_Blow",Mathf.Max(.001f,blow*1.15f)); if(blow>=4) heap.gameObject.SetActive(false); }
        snowed=Mathf.MoveTowards(snowed,blown && season==SeasonClock.Winter?1:0,dt*(season==SeasonClock.Winter?1.25f:2.6f)); snow.gameObject.SetActive(snowed>.01f); snow.localScale=new V(.94f,.94f*snowed,.94f)*Mathf.Lerp(.7f,1,snowed);
        pressed=blown && who.grounded && who.on==pad; bool heavy=pressed || snowed>.6f;
        float gap=load; load=Mathf.MoveTowards(load,heavy?1:0,dt*(heavy?1.35f:2.4f));
        // 門關到一半卡到人就停住，不會夾住玩家
        float wish=load*2.02f; jammed=wish<opening && who.DoorWay(who.pos) && wish<1.72f; if(!jammed) opening=wish; else opening=Mathf.Min(opening,Mathf.Max(wish,1.72f));
        bool now=Mathf.Abs(load-gap)>1e-4f; if(now && !moving) Rumble?.Invoke(); if(!now && moving) Thud?.Invoke(); moving=now;
        float drop=Mathf.SmoothStep(.16f,-.33f,load); bowl.localPosition=new V(spot.x,drop,spot.z); door.localPosition=new V(gate.x,opening+(moving && heavy?.012f*Mathf.Sin(Time.time*47):0),gate.z);
        pad.live=blown; pad.top=drop-.04f+.30f*snowed; slab.y0=opening-.02f; slab.y1=opening+2.25f;
        Stretch(ropeA,new V(spot.x,drop+2.0f,spot.z),overBowl); Stretch(ropeB,new V(gate.x,opening+2.32f,gate.z),overDoor);
    }
    static void Stretch(Transform t,V a,V b) { t.localPosition=a; t.localRotation=Quaternion.FromToRotation(V.up,b-a); t.localScale=new V(1,(b-a).magnitude,1); }
}

/// 四季花瓣：飄在原地發光，撿到後飛進轉盤，回樹旁再飛進石座。
internal sealed class Petal
{
    internal enum State { Waiting, Held, Flying, Set }
    internal readonly int season; internal readonly V home; readonly V slot; readonly Transform t, halo; readonly GardenStage stage;
    internal State state; float clock, spin; V from; internal Action<Petal> Landed;

    internal static readonly Color[] Glow={new(.95f,.36f,.52f),new(.40f,.80f,.36f),new(1f,.52f,.16f),new(.36f,.66f,1f)};
    internal Petal(GardenStage s,GardenGround g,int season)
    {
        stage=s; this.season=season; home=g.Spot("petal"+season).At; slot=g.Spot("slot"+season).At+V.up*.26f; t=s.Take("Charm"+season); s.Flat(t,2.1f); halo=s.Halo(t,Glow[season]*.65f); t.localPosition=home;
    }
    internal V At => t.localPosition;
    internal bool Near(V feet) { var d=home-feet; return state==State.Waiting && d.x*d.x+d.z*d.z<1.05f && Mathf.Abs(d.y-1.0f)<1.1f; }
    internal void Grab() { state=State.Held; clock=0; from=t.localPosition; }
    internal void Return(V hand) { state=State.Flying; clock=0; from=hand; t.gameObject.SetActive(true); halo.gameObject.SetActive(true); }
    internal void Tick(float dt,float time,V hand)
    {
        halo.localScale=V.one*(1.9f*Mathf.Clamp01(((hand-t.localPosition).magnitude-1.6f)/4)); clock+=dt; spin+=dt*(state==State.Set?40:80);
        switch(state)
        {
            case State.Waiting: t.localPosition=home+V.up*(.09f*Mathf.Sin(time*2+season)); t.localRotation=Quaternion.Euler(0,spin,0); t.localScale=V.one*1.4f; break;
            case State.Held:
                if(clock<.45f) { float k=clock/.45f; t.localPosition=V.Lerp(from,hand,k*k); t.localScale=V.one*Mathf.Lerp(1.4f,.15f,k); t.localRotation=Quaternion.Euler(0,spin+k*700,0); }
                else if(t.gameObject.activeSelf) t.gameObject.SetActive(false);
                break;
            case State.Flying:
            {
                float k=Mathf.Clamp01(clock/.8f), s=k*k*(3-2*k); t.localPosition=V.Lerp(from,slot,s)+V.up*(1.4f*Mathf.Sin(Mathf.PI*k)); t.localScale=V.one*Mathf.Lerp(.3f,1.2f,k); t.localRotation=Quaternion.Euler(0,spin+k*720,0);
                if(k>=1) { state=State.Set; clock=0; Landed?.Invoke(this); }
                break;
            }
            default: t.localPosition=slot+V.up*(.03f*Mathf.Sin(time*1.5f+season)); t.localRotation=Quaternion.Euler(0,spin,0); t.localScale=V.one*(1.05f+.25f*Mathf.Exp(-clock*5)); break;
        }
    }
}
}
