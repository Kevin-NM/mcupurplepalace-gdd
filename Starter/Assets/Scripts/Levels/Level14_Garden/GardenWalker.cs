using System;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level14_Garden
{
/// 第一人稱的身體：走、跳、被荷葉托起、落水後回到岸邊。
internal sealed class GardenWalker
{
    internal const float Speed=4.8f, Jump=5f, Gravity=14f, Eye=1.5f;
    readonly GardenGround ground;
    internal V pos, velocity;
    internal float yaw, pitch, stride, dip;
    internal bool grounded=true;
    internal Pad on;
    internal Floor floor=Floor.Land;
    internal float sink;                         // 大於 0 表示正在沉下去
    internal V safe; internal float safeYaw;     // 最後站穩的地方
    float press, coyote, calm;
    internal Action<Floor> Stepped, Landed;
    internal Action Jumped, Splashed, Returned, Bounced;
    internal readonly System.Collections.Generic.List<Hatch> doors=new();
    V leap, target; float air, flight, arch; internal bool Flying => air<flight;
    /// 被竹子彈出去：固定的弧線，落點一定是空地。
    internal void Fling(V to,float seconds,float height) { leap=pos; target=to; air=0; flight=seconds; arch=height; grounded=false; on=null; velocity=V.zero; }

    internal GardenWalker(GardenGround g) => ground=g;

    internal void Place(V p,float facing)
    {
        pos=p; velocity=V.zero; yaw=facing; pitch=0; grounded=true; on=null; sink=0; dip=0; floor=Floor.Land; safe=p; safeYaw=facing; calm=0; air=flight=0;
    }

    internal V Head => pos+V.up*(Eye-dip+(grounded?Mathf.Sin(stride*2)*.020f:0));

    internal void Tick(float dt,Vector2 input,bool jump)
    {
        dip=Mathf.Lerp(dip,0,1-Mathf.Exp(-11*dt));
        if(sink>0)
        {
            sink-=dt; pos.y-=dt*1.5f;
            if(sink<=0) { sink=0; pos=safe; velocity=V.zero; grounded=true; on=null; floor=Floor.Land; Returned?.Invoke(); }
            return;
        }
        if(Flying)
        {
            air=Mathf.Min(flight,air+dt); float k=air/flight; pos=V.Lerp(leap,target,k)+V.up*(4*arch*k*(1-k));
            if(!Flying) { grounded=true; floor=Floor.Land; dip=.22f; ground.sprung.Clear(); Landed?.Invoke(floor); }
            return;
        }
        // 新長出來的葉子長在身上：低的把人托上去，高的照一般推擠
        foreach(var a in ground.sprung)
        {
            float dx=pos.x-a.x, dz=pos.z-a.z; if(dx*dx+dz*dz>(a.r+.1f)*(a.r+.1f)) continue;
            if(pos.y<a.top-.04f && pos.y>a.top-1.3f) { pos.y=a.top; velocity.y=0; grounded=true; on=a; }
        }
        ground.sprung.Clear();

        V want=Quaternion.Euler(0,yaw,0)*V.ClampMagnitude(new V(input.x,0,input.y),1)*Speed;
        float grip=1-Mathf.Exp(-dt*(!grounded?4.5f:floor==Floor.Ice?5f:14f));
        velocity.x=Mathf.Lerp(velocity.x,want.x,grip); velocity.z=Mathf.Lerp(velocity.z,want.z,grip);
        press=jump?.14f:press-dt; coyote=grounded?.10f:coyote-dt;
        if(press>0 && coyote>0) { velocity.y=Jump; grounded=false; on=null; press=0; coyote=0; Jumped?.Invoke(); }

        float allow=grounded?GardenGround.Step:.14f; var before=pos;
        if(grounded && on!=null && on.live) pos.y=on.top;
        var next=ground.Push(new V(pos.x+velocity.x*dt,pos.y,pos.z+velocity.z*dt),pos.y,allow);
        // 撞牆就把那個方向的速度吃掉，滑著走
        if(dt>0) { velocity.x=Mathf.Clamp(velocity.x,Mathf.Min(0,(next.x-pos.x)/dt)-.3f,Mathf.Max(0,(next.x-pos.x)/dt)+.3f); velocity.z=Mathf.Clamp(velocity.z,Mathf.Min(0,(next.z-pos.z)/dt)-.3f,Mathf.Max(0,(next.z-pos.z)/dt)+.3f); }
        pos.x=next.x; pos.z=next.z;
        var f=ground.Under(pos,pos.y+allow,out float top,out var pad,out bool steady);
        if(grounded)
        {
            if(pad!=null && pad.bounce>0 && top>pos.y-.36f) Spring(pad);
            else if(f!=Floor.None && top>pos.y-.36f)
            {
                floor=f; on=pad; pos.y=pad!=null && pad==on && Mathf.Abs(top-pos.y)<.12f?top:Mathf.MoveTowards(pos.y,top,dt*5.5f);
                velocity.y=0;
            }
            else { grounded=false; on=null; velocity.y=Mathf.Min(0,velocity.y); }
        }
        else
        {
            velocity.y=Mathf.Max(velocity.y-Gravity*dt,-16); float y=pos.y+velocity.y*dt;
            if(velocity.y<=0 && pad!=null && pad.bounce>0 && y<=top) Spring(pad);
            else if(velocity.y<=0 && f!=Floor.None && y<=top)
            {
                pos.y=top; grounded=true; on=pad; floor=f; dip=Mathf.Clamp(-velocity.y*.022f,0,.22f); velocity.y=0; Landed?.Invoke(f);
            }
            else pos.y=y;
            if(!grounded && pos.y<ground.Drown(pos)) { sink=.55f; velocity=V.zero; Splashed?.Invoke(); return; }
        }
        if(ground.Lost(pos)) { sink=.3f; velocity=V.zero; Splashed?.Invoke(); return; }
        // 走路的節拍
        V moved=pos-before; moved.y=0; float was=stride;
        if(grounded && moved.magnitude>dt*.4f) { stride+=moved.magnitude*1.75f; if((int)(was/Mathf.PI)!=(int)(stride/Mathf.PI)) Stepped?.Invoke(floor); }
        // 站穩了才記成安全點：離水邊半公尺以上，且不在會關上的門底下
        bool good=grounded && on==null && steady && ground.EdgeDistance(pos)>.5f; if(good) foreach(var d in doors) if(d.Holds(pos)) { good=false; break; }
        calm=good?calm+dt:0;
        if(calm>.15f) { safe=new V(pos.x,top,pos.z); safeYaw=yaw; }
    }
    void Spring(Pad p) { pos.y=p.top; velocity.y=p.bounce; grounded=false; on=null; Bounced?.Invoke(); }
}
}
