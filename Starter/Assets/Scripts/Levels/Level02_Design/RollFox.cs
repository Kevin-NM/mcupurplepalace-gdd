using UnityEngine;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;

namespace MingChuan.Level02_Design
{
/// 門口那隻狐狸 Friend02。正面是原來的紙偶，背面補了布料，因為整關都看著牠的背。球大牠也跟著長，最後長回原來的個子。
internal sealed class RollFox
{
    Transform root, body, head, faceA, faceB; readonly Transform[] feet=new Transform[2], arms=new Transform[2]; Transform brush;
    float phase, dizzy, run, heading, squash, squashSpeed, cheer, size=.05f; V at; bool placed; internal bool party; internal V Head => root.localPosition+V.up*1.7f*size/1.56f;

    internal void Build(RollPlace p)
    {
        root=p.Group("Fox",V.zero,p.root); body=p.Group("Body",V.zero,root); var m=p.Worn; p.Cast("FoxTorso",body,m); p.Cast("FoxTorsoBack",body,m); head=p.Group("Head",new V(0,1.0f,0),body);
        Transform Part(string n,Transform to,V shift) { var g=p.Group(n,shift,to); p.Cast(n,g,m); return g; }
        faceA=Part("FoxHeadA",head,new V(0,-1.0f,0)); faceB=Part("FoxHeadB",head,new V(0,-1.0f,0)); Part("FoxHeadBack",head,new V(0,-1.0f,0)); brush=Part("FoxPaw",body,V.zero);
        for(int i=0;i<2;i++) { float s=i==0?-1:1; feet[i]=Part("FoxFoot",root,new V(.15f*s,0,.02f)); arms[i]=Part("FoxSleeve",body,new V(.25f*s,.80f,.02f)); }
    }
    internal void Bonk(float power) { dizzy=Mathf.Max(dizzy,.5f+.8f*power); squashSpeed-=5*power; }
    internal void Cheer(float s) => cheer=Mathf.Max(cheer,s);
    /// 狐狸有多高（公尺）：小時候和球差不多，球大到兩公尺以後就長回原本的個子。
    internal static float Height(float d) => .86f*d/(1+d/2.15f);

    internal void Tick(RollPlace p,V ball,float r,V push,float dt)
    {
        var sim=p.sim; float d=r*2; size=Mathf.Lerp(size,Height(d),1-Mathf.Exp(-6*dt)); if(!placed) size=Height(d); var vel=RollPlace.U(sim.vel); vel.y=0; float pace=RollSim.Pace(d), speed=Mathf.Clamp01(vel.magnitude/pace);
        var way=push.sqrMagnitude>.04f?push.normalized*.75f+vel/pace*.5f:vel.magnitude>pace*.12f?vel:V.zero; if(!placed) { heading=p.yaw; placed=true; } if(way.sqrMagnitude>1e-4f) heading=Mathf.LerpAngle(heading,Mathf.Atan2(way.x,way.z)*Mathf.Rad2Deg,1-Mathf.Exp(-9*dt));
        var f=Q.Euler(0,heading,0)*V.forward; float gap=Mathf.Max(r*1.10f,sim.lift*1.02f)+size*.26f; var want=ball-f*gap; float low=ball.y-r; float g=sim.Floor(want.x,want.z,ball.y+r*.4f); if(g<low-r*.8f || g<-1) g=low; want.y=g;
        if(party) { var see=p.root.InverseTransformPoint(p.view.transform.position)-ball; see.y=0; want=ball+V.up*r*1.06f+see.normalized*r*1.0f; } at=dt<=0||(at-want).sqrMagnitude>d*d*9?want:V.Lerp(at,want,1-Mathf.Exp(-26*dt)); if(party) at=want;
        run=Mathf.Lerp(run,party?0:Mathf.Max(speed,push.magnitude*.45f),1-Mathf.Exp(-10*dt)); phase+=dt*(5+13*run); dizzy=Mathf.MoveTowards(dizzy,0,dt); cheer=Mathf.MoveTowards(cheer,0,dt); squashSpeed+=(-240*squash-15*squashSpeed)*dt; squash=Mathf.Clamp(squash+squashSpeed*dt,-.35f,.35f);
        float hop=party?Mathf.Abs(Mathf.Sin(phase*1.1f))*.34f:cheer>0?Mathf.Abs(Mathf.Sin(phase*1.2f))*.22f:Mathf.Abs(Mathf.Cos(phase))*.07f*run; float k=size/1.56f*(party?1.45f:1); root.localScale=new V(k*(1-squash*.5f),k*(1+squash),k*(1-squash*.5f)); root.localPosition=at+V.up*hop*k;
        float turn=party?p.yaw:heading+180; root.localRotation=Q.Euler(0,turn,0); float s=Mathf.Sin(phase), wob=dizzy>0?16*Mathf.Sin(phase*1.6f)*Mathf.Min(1,dizzy):0;
        body.localRotation=Q.Euler(party?0:-(6+13*run),0,4*s*run+wob); head.localRotation=Q.Euler(party?0:5+7*run,wob*.8f,-3*s*run-wob*.6f); bool spun=dizzy>.05f; faceA.gameObject.SetActive(!spun); faceB.gameObject.SetActive(spun); brush.gameObject.SetActive(party);
        for(int i=0;i<2;i++) { float w=i==0?1:-1; feet[i].localPosition=new V(.15f*-w,Mathf.Max(0,Mathf.Sin(phase*1.0f+(i==0?0:Mathf.PI)))*.16f*run,.02f-.22f*run*Mathf.Cos(phase+(i==0?0:Mathf.PI))); arms[i].localRotation=party||cheer>0?Q.Euler(95+20*s*w,0,30*w):spun?Q.Euler(40*s,0,70*w):Q.Euler(-(8+10*Mathf.Abs(s)*run),6*w,0); arms[i].gameObject.SetActive(!(party && i==1)); }
    }
}
}
