using System;
using System.Collections.Generic;
using System.Numerics;

namespace MingChuan.Level02_Design
{
    // RollLayout.json 的樣子，由 tools/library_art/roll_map.py 產生。這個資料夾裡的 RollWorld、RollSim、RollPilot 不碰 UnityEngine，遊戲、證明程式與測試共用同一份。
    [Serializable] public sealed class RollBoxData { public float[] c,h; }
    [Serializable] public sealed class RollKindData { public string name,file,label,sound; public float scale,need; public int paper; public float[] center,half; public RollBoxData[] boxes; }
    [Serializable] public sealed class RollItemData { public int type,stage,on,flee; public float x,y,z,yaw,speed; public float[] path; }
    [Serializable] public sealed class RollSolidData { public float[] c,h; public float yaw,pitch,roll; public string group; public int wall; }
    [Serializable] public sealed class RollLayout { public RollKindData[] types; public RollItemData[] items; public RollSolidData[] solids; public float[] start,mound,goals; public int desk,ramp,sculpture; }

    /// 有方向的盒子；axis 是三個軸在世界裡的方向。
    public struct RollBox
    {
        public Vector3 c,h,ax,ay,az;
        public static RollBox Make(Vector3 center,Vector3 half,Quaternion q) => new(){c=center,h=half,ax=Vector3.Transform(Vector3.UnitX,q),ay=Vector3.Transform(Vector3.UnitY,q),az=Vector3.Transform(Vector3.UnitZ,q)};
        /// 盒子上離 p 最近的點；p 在盒子裡面時從最淺的那一面出去。depth 是球要被推開的距離。
        public bool Touch(Vector3 p,float r,out Vector3 n,out float depth)
        {
            var d=p-c; float x=Vector3.Dot(d,ax),y=Vector3.Dot(d,ay),z=Vector3.Dot(d,az); n=default; depth=0;
            float ox=MathF.Abs(x)-h.X,oy=MathF.Abs(y)-h.Y,oz=MathF.Abs(z)-h.Z; if(ox>r || oy>r || oz>r) return false;
            if(ox<=0 && oy<=0 && oz<=0)
            {
                if(oy>=ox && oy>=oz) { n=y<0?-ay:ay; depth=r-oy; } else if(ox>=oz) { n=x<0?-ax:ax; depth=r-ox; } else { n=z<0?-az:az; depth=r-oz; }
                return true;
            }
            var q=ax*(x-Math.Clamp(x,-h.X,h.X))+ay*(y-Math.Clamp(y,-h.Y,h.Y))+az*(z-Math.Clamp(z,-h.Z,h.Z)); float l=q.Length(); if(l>=r || l<1e-7f) return false;
            n=q/l; depth=r-l; return true;
        }
        /// 往 g 方向最遠伸到哪裡。
        public float Reach(Vector3 g) => Vector3.Dot(c,g)+MathF.Abs(Vector3.Dot(ax,g))*h.X+MathF.Abs(Vector3.Dot(ay,g))*h.Y+MathF.Abs(Vector3.Dot(az,g))*h.Z;
    }

    public enum RollState : byte { Down, Stuck, Buried, Falling, Gone }

    /// 場上的一件東西。Down 放在地上，Stuck 黏在球上看得到，Buried 被後來的東西蓋住了，Falling 被撞掉正在飛，Gone 跟著桌子一起消失。
    public sealed class RollThing
    {
        public int index,stage,on; public RollKindData kind; public Vector3 home,pos; public float homeYaw,yaw,speed,size,bound; public bool flee; public Vector3[] path; public int leg; public float wait,alarm;
        public RollState state; public Vector3 dir; public float rise,reach; public Quaternion turn; public int order;      // 黏在球上：方向、離球面多高、相對球的角度
        public Vector3 from,to; public float fly; public float jolt;
        public Vector3 Half => new(kind.half[0],kind.half[1],kind.half[2]); public Vector3 Center => new(kind.center[0],kind.center[1],kind.center[2]);
        public float Need => kind.need;
    }

    public sealed class RollSolid { public RollBox box; public string group; public bool wall,off; public float bound; }

    public sealed class RollWorld
    {
        public readonly RollLayout data; public readonly RollThing[] things; public readonly RollSolid[] solids;
        public RollWorld(RollLayout l)
        {
            data=l; things=new RollThing[l.items.Length];
            for(int i=0;i<things.Length;i++)
            {
                var d=l.items[i]; var k=l.types[d.type]; var h=new Vector3(k.half[0],k.half[1],k.half[2]);
                var t=things[i]=new RollThing{index=i,stage=d.stage,on=d.on,kind=k,home=new(d.x,d.y,d.z),homeYaw=d.yaw,speed=d.speed,flee=d.flee!=0,size=h.Length()};
                t.bound=h.Length()+new Vector3(k.center[0],k.center[1],k.center[2]).Length(); foreach(var b in k.boxes) t.bound=MathF.Max(t.bound,new Vector3(b.c[0],b.c[1],b.c[2]).Length()+new Vector3(b.h[0],b.h[1],b.h[2]).Length());
                if(d.path is { Length:>3 }) { t.path=new Vector3[d.path.Length/2]; for(int j=0;j<t.path.Length;j++) t.path[j]=new(d.path[j*2],d.y,d.path[j*2+1]); }
                t.pos=t.home; t.yaw=t.homeYaw;
            }
            solids=new RollSolid[l.solids.Length]; const float R=MathF.PI/180;
            for(int i=0;i<solids.Length;i++) { var s=l.solids[i]; var h=new Vector3(s.h[0],s.h[1],s.h[2]); solids[i]=new RollSolid{box=RollBox.Make(new(s.c[0],s.c[1],s.c[2]),h,Quaternion.CreateFromAxisAngle(Vector3.UnitY,s.yaw*R)*Quaternion.CreateFromAxisAngle(Vector3.UnitX,s.pitch*R)*Quaternion.CreateFromAxisAngle(Vector3.UnitZ,s.roll*R)),group=s.group??"",wall=s.wall!=0,bound=h.Length()}; }
        }
        /// 前庭中央平台的高度：四面斜坡加上方正的頂。其他地方都是盒子。
        public float Mound(float x,float z,out Vector3 n)
        {
            var m=data.mound; float dx=x-m[0],dz=z-m[1],ex=MathF.Max(0,MathF.Abs(dx)-m[2]),ez=MathF.Max(0,MathF.Abs(dz)-m[2]),e=(ex+ez)/m[4]; n=Vector3.UnitY; if(e>=1) return -9; if(e<=0) return m[3];
            float g=m[3]/m[4]; n=Vector3.Normalize(new Vector3(ex>0?MathF.Sign(dx)*g:0,1,ez>0?MathF.Sign(dz)*g:0)); return m[3]*(1-e);
        }
        public static RollBox BoxOf(RollThing t,int i)
        {
            var b=t.kind.boxes[i]; float a=t.yaw*(MathF.PI/180),s=MathF.Sin(a),c=MathF.Cos(a); var ax=new Vector3(c,0,-s); var az=new Vector3(s,0,c);
            return new RollBox{c=t.pos+ax*b.c[0]+Vector3.UnitY*b.c[1]+az*b.c[2],h=new(b.h[0],b.h[1],b.h[2]),ax=ax,ay=Vector3.UnitY,az=az};
        }
    }
}
