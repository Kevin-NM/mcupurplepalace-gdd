using System;
using UnityEngine;
using V = UnityEngine.Vector3;
using Random = UnityEngine.Random;

namespace MingChuan.Level14_Garden
{
/// 園丁阿鷺，一隻黑冠麻鷺。站著不動，趁你沒看才換位置；牠盯著的地方就是線索。
internal sealed class Heron : MonoBehaviour
{
    Transform body, head, lid; readonly Transform[] wear=new Transform[4]; readonly Bouncy[] on=new Bouncy[4];
    SeasonClock clock; float blink=2, turn, nod, facing; V looking; internal int spot=-1, moves; internal float talking;
    // 樹旁、藤腳、岩柱對岸、石碗旁、亭子對岸
    static readonly (V at,V look)[] Perch={ (new(-1.9f,0,-10.4f),new(-5.2f,2,-7)), (new(10.5f,0,-7.4f),new(13.5f,1.6f,-6)), (new(-8.3f,0,-.6f),new(-8.6f,0,4.4f)), (new(-9.6f,0,-3.2f),new(-11.9f,0,-1.7f)), (new(-2.2f,0,-2.1f),new(-.9f,2.6f,9.2f)) };
    internal V At => transform.localPosition;

    internal void Build(GardenStage s,SeasonClock clock)
    {
        this.clock=clock; body=s.Take("Heron_Body",transform); head=s.Take("Heron_Head",transform); lid=s.Take("Heron_Lid",head);
        for(int i=0;i<4;i++) { wear[i]=s.Take("Heron_Wear"+i,head); on[i]=new Bouncy{x=i==3?1:0}; }
        lid.gameObject.SetActive(false); transform.localScale=V.one*.95f; Go(0);
    }
    void Go(int k) { spot=k; moves++; transform.localPosition=Perch[k].at; looking=Perch[k].look; var d=looking-Perch[k].at; facing=Mathf.Atan2(-d.x,-d.z)*Mathf.Rad2Deg; transform.localRotation=Quaternion.Euler(0,facing+18,0); nod=0; }
    /// 只有玩家看不到新舊兩個位置時才移動。
    internal void Want(int k,V eye,V forward)
    {
        if(k==spot || talking>0) return;
        bool Seen(V p) { var d=p+V.up*.7f-eye; return d.magnitude<30 && V.Angle(forward,d)<52; }
        if(Seen(At) || Seen(Perch[k].at) || (Perch[k].at-eye).magnitude<3.2f) return;
        Go(k);
    }
    internal void Talk() { talking=.9f; }
    internal void Tick(float dt,float time,V eye,bool cheer)
    {
        talking-=dt; blink-=dt; if(blink<-.12f) blink=Random.Range(1.8f,5f); lid.gameObject.SetActive(blink<0);
        var target=talking>0 || cheer || (eye-At).magnitude<2.6f?eye:looking; var d=target-(At+V.up*1.05f); float yaw=Mathf.Clamp(Mathf.DeltaAngle(transform.localEulerAngles.y,Mathf.Atan2(-d.x,-d.z)*Mathf.Rad2Deg),-95,95), tilt=Mathf.Clamp(Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg,-30,35);
        // 鷺鳥的頭是一格一格轉的
        turn=Mathf.Lerp(turn,yaw,1-Mathf.Exp(-(Mathf.Abs(yaw-turn)>9?16:2)*dt)); nod=Mathf.Lerp(nod,tilt,1-Mathf.Exp(-9*dt)); float speak=talking>0?9*Mathf.Sin(time*22):0;
        head.localRotation=Quaternion.Euler(nod+speak,turn,0); body.localScale=new V(1,1+.012f*Mathf.Sin(time*1.7f)+(cheer?.05f*Mathf.Abs(Mathf.Sin(time*7)):0),1);
        int s=clock.At(At); for(int i=0;i<4;i++) { float k=Mathf.Max(0,on[i].Tick(i==s?1:0,dt,200,12)); wear[i].gameObject.SetActive(k>.03f); wear[i].localScale=V.one*k; }
    }
}
}
