using System;
using UnityEngine;
using V = UnityEngine.Vector3;
using Random = UnityEngine.Random;

namespace MingChuan.Level14_Garden
{
/// 園丁阿鷺，一隻黑冠麻鷺。平常站著不動，趁你沒看才換位置；牠盯著的地方就是線索。
/// 紫霧追來的時候，是牠這輩子第一次用跑的。
internal sealed class Heron : MonoBehaviour
{
    Transform body, head, lid; readonly Transform[] wear=new Transform[4]; readonly Bouncy[] on=new Bouncy[4];
    SeasonClock clock; float lift, blink=2, turn, nod, facing, stride; V looking; internal int moves; internal float talking; internal V perch; internal bool running;
    internal V At => transform.localPosition;

    internal void Build(GardenStage s,SeasonClock clock)
    {
        this.clock=clock; body=s.Take("Heron_Body",transform); head=s.Take("Heron_Head",transform); lid=s.Take("Heron_Lid",head);
        for(int i=0;i<4;i++) { wear[i]=s.Take("Heron_Wear"+i,head); on[i]=new Bouncy{x=i==3?1:0}; }
        lid.gameObject.SetActive(false); transform.localScale=V.one*.95f; Go(new V(-1.9f,0,-10.4f),new V(-5.2f,2,-7));
    }
    void Go(V at,V look) { perch=at; moves++; transform.localPosition=at; looking=look; var d=look-at; facing=Mathf.Atan2(-d.x,-d.z)*Mathf.Rad2Deg; transform.localRotation=Quaternion.Euler(0,facing+18,0); nod=0; }
    /// 只有玩家看不到新舊兩個位置時才移動。
    internal void Want(V at,V look,V eye,V forward,bool now=false)
    {
        running=false; if((at-perch).sqrMagnitude<.01f) { looking=look; return; } if(now) { Go(at,look); return; } if(talking>0) return;
        bool Seen(V p) { var d=p+V.up*.7f-eye; return d.magnitude<30 && V.Angle(forward,d)<52; }
        if((At-eye).magnitude<34 && Seen(At) || Seen(at) || (at-eye).magnitude<3.2f) return;
        Go(at,look);
    }
    /// 在玩家前面一路小跑，邊跑邊回頭看。
    internal void Run(V at,V eye,float dt,bool ground=true)
    {
        lift=Mathf.MoveTowards(lift,ground?0:1,dt*(ground?3:6));      // 腳下沒有地的時候是用飛的
        running=true; perch=new V(-999,0,0); var d=at-At; if(d.magnitude>14) transform.localPosition=at; float v=Mathf.Min(d.magnitude*3.2f,7.5f); if(d.magnitude>.05f) transform.localPosition+=d.normalized*Mathf.Min(d.magnitude,v*dt); d.y=0; if(d.magnitude>.4f) { stride+=dt*17; facing=Mathf.LerpAngle(facing,Mathf.Atan2(-d.x,-d.z)*Mathf.Rad2Deg,1-Mathf.Exp(-9*dt)); }
        else facing=Mathf.LerpAngle(facing,Mathf.Atan2(-(eye-At).x,-(eye-At).z)*Mathf.Rad2Deg,1-Mathf.Exp(-6*dt)); looking=eye; transform.localRotation=Quaternion.Euler(d.magnitude>.4f?14:0,facing,d.magnitude>.4f?9*Mathf.Sin(stride):0);
    }
    internal void Talk() { talking=.9f; }
    internal void Tick(float dt,float time,V eye,bool cheer)
    {
        talking-=dt; blink-=dt; if(blink<-.12f) blink=Random.Range(1.8f,5f); lid.gameObject.SetActive(blink<0);
        var target=talking>0 || cheer || (eye-At).magnitude<2.6f?eye:looking; var d=target-(At+V.up*1.05f); float yaw=Mathf.Clamp(Mathf.DeltaAngle(transform.localEulerAngles.y,Mathf.Atan2(-d.x,-d.z)*Mathf.Rad2Deg),-95,95), tilt=Mathf.Clamp(Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg,-30,35);
        // 鷺鳥的頭是一格一格轉的
        turn=Mathf.Lerp(turn,yaw,1-Mathf.Exp(-(Mathf.Abs(yaw-turn)>9?16:2)*dt)); nod=Mathf.Lerp(nod,tilt,1-Mathf.Exp(-9*dt)); float speak=talking>0?9*Mathf.Sin(time*22):0;
        head.localRotation=Quaternion.Euler(nod+speak,turn,0); body.localScale=new V(1,1+.012f*Mathf.Sin(time*1.7f)+(cheer?.05f*Mathf.Abs(Mathf.Sin(time*7)):0),1); if(!running) lift=0; body.localPosition=V.up*(running?.10f*Mathf.Abs(Mathf.Sin(stride))+.7f*lift:0); head.localPosition=new V(head.localPosition.x,.82f+body.localPosition.y,head.localPosition.z);
        int s=clock.At(At); for(int i=0;i<4;i++) { float k=Mathf.Max(0,on[i].Tick(i==s?1:0,dt,200,12)); wear[i].gameObject.SetActive(k>.03f); wear[i].localScale=V.one*k; }
    }
}
}
