using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level14_Garden
{
/// Blender 腳本輸出的佈局：池塘輪廓、可站的方塊與圓盤、定位點、葉叢。外觀與碰撞出自同一份資料。
[Serializable] internal sealed class GardenLayout { public Dot[] pond; public Block[] blocks; public Anchor[] anchors; public Cluster[] leaves; }
[Serializable] internal struct Dot { public float x,z; }
[Serializable] internal struct Anchor { public string name; public float x,y,z,r,a; internal V At => new(x,y,z); }
[Serializable] internal struct Cluster { public int species,count,part; public float x,y,z,rx,ry,rz,size; }
/// kind 0 方塊、1 圓柱、2 八角柱。
[Serializable] internal sealed class Block { public string name; public int kind,steady; public float x,z,hx,hz,y0,y1,yaw; }
/// 會動的落腳處：藤葉、荷葉、石碗。
internal sealed class Pad { internal string name; internal float x,z,r,top; internal bool live, thin=true; }

internal enum Floor { None, Land, Stone, Ice, Wood, Roof, Leaf }

/// 自己算的地面與推擠，換季時直接依季節波判斷冰面，不靠物理引擎。
internal sealed class GardenGround
{
    internal const float Water=-.30f, Ice=-.28f, Radius=.32f, Tall=1.55f, Step=.47f;
    internal readonly GardenLayout map;
    internal readonly List<Block> blocks=new();
    internal readonly List<Pad> pads=new();
    internal readonly List<Pad> sprung=new();      // 這一格剛長出來的，可能長在玩家身上
    readonly SeasonClock clock;
    readonly V pav; readonly Anchor bridge;
    internal Anchor pit; internal bool pitOpen;     // 落葉吹散後，石碗的坑才露出來

    internal GardenGround(GardenLayout map,SeasonClock clock)
    {
        this.map=map; this.clock=clock;
        blocks.AddRange(map.blocks);
        pav=Spot("roof0").At; bridge=Spot("bridge"); pit=Spot("bowl");
        // 亭子與橋下露出水面的石台：從冰面可以一階一階走上去
        blocks.Add(new Block{name="ledge",kind=2,steady=1,x=pav.x,z=pav.z,hx=2.95f,hz=2.95f,y0=-2,y1=.22f});
        blocks.Add(new Block{name="ledge",kind=1,steady=1,x=pav.x,z=pav.z,hx=3.32f,hz=3.32f,y0=-2,y1=-.05f});
    }

    internal Anchor Spot(string name)
    {
        foreach(var a in map.anchors) if(a.name==name) return a;
        throw new KeyNotFoundException("Garden layout has no spot named "+name);
    }

    // ---------------------------------------------------------------- 池塘
    internal bool InPond(V p)
    {
        bool c=false; var P=map.pond;
        for(int i=0,j=P.Length-1;i<P.Length;j=i++)
            if(P[i].z>p.z!=P[j].z>p.z && p.x<(P[j].x-P[i].x)*(p.z-P[i].z)/(P[j].z-P[i].z)+P[i].x) c=!c;
        return c;
    }
    internal float EdgeDistance(V p)
    {
        float best=99; var P=map.pond;
        for(int i=0;i<P.Length;i++)
        {
            var a=P[i]; var b=P[(i+1)%P.Length]; float dx=b.x-a.x, dz=b.z-a.z, t=Mathf.Clamp01(((p.x-a.x)*dx+(p.z-a.z)*dz)/(dx*dx+dz*dz));
            float ex=p.x-a.x-dx*t, ez=p.z-a.z-dz*t; best=Mathf.Min(best,Mathf.Sqrt(ex*ex+ez*ez));
        }
        return best;
    }
    bool Wet(V p) => InPond(p) && EdgeDistance(p)>.12f;

    // ---------------------------------------------------------------- 腳下
    static V Local(Block b,V p)
    {
        float dx=p.x-b.x, dz=p.z-b.z, c=Mathf.Cos(b.yaw), s=Mathf.Sin(b.yaw);
        return new V(dx*c-dz*s,0,dx*s+dz*c);       // 方塊自己的軸：u=(c,-s)、v=(s,c)
    }
    static float Oct(float dx,float dz)
    {
        const float q=.70710678f; dx=Mathf.Abs(dx); dz=Mathf.Abs(dz);
        return Mathf.Max(dx,dz,(dx+dz)*q);
    }
    static bool Inside(Block b,V p,float grow)
    {
        if(b.kind==0) { var l=Local(b,p); return Mathf.Abs(l.x)<b.hx+grow && Mathf.Abs(l.z)<b.hz+grow; }
        float dx=p.x-b.x, dz=p.z-b.z;
        return b.kind==1?dx*dx+dz*dz<(b.hx+grow)*(b.hx+grow):Oct(dx,dz)<b.hx+grow;
    }

    /// 高度不超過 reach 的最高落腳處。
    internal Floor Under(V p,float reach,out float top,out Pad pad,out bool steady)
    {
        Floor f=Floor.None; top=-99; pad=null; steady=false;
        bool hole=pitOpen && (p.x-pit.x)*(p.x-pit.x)+(p.z-pit.z)*(p.z-pit.z)<.96f*.96f;
        if(!Wet(p)) { if(!hole && reach>=0) { f=Floor.Land; top=0; steady=true; } }
        else if(reach>=Ice && clock.At(new V(p.x,Ice,p.z))==SeasonClock.Winter) { f=Floor.Ice; top=Ice; }
        foreach(var b in blocks) if(b.y1<=reach && b.y1>top && Inside(b,p,.10f)) { f=Floor.Stone; top=b.y1; steady=b.steady==1; }
        // 拱橋
        if(Mathf.Abs(p.z-bridge.z)<bridge.a && Mathf.Abs(p.x-bridge.x)<bridge.r+.05f)
        {
            float u=(p.x-bridge.x)/bridge.r, e=Mathf.Max(0,(p.x-bridge.x-bridge.r+1.2f)/1.2f), h=.42f+.46f*(1-u*u)-.32f*e*e;
            if(h<=reach && h>top) { f=Floor.Wood; top=h; steady=true; }
        }
        // 兩層屋頂。上層的踏邊放寬一點，藤蔓最後一階才接得上
        float r=Oct(p.x-pav.x,p.z-pav.z);
        if(r<3.55f) { float h=3.55f+1.23f*Mathf.Pow(Mathf.Clamp01((3.5f-r)/2.05f),1.3f); if(h<=reach && h>top) { f=Floor.Roof; top=h; steady=false; } }
        if(r<2.44f) { float h=6.35f+1.65f*Mathf.Pow(Mathf.Clamp01((2.25f-r)/2.03f),1.3f); if(h<=reach && h>top) { f=Floor.Roof; top=h; steady=false; } }
        foreach(var a in pads)
        {
            if(!a.live || a.top>reach || a.top<=top) continue;
            float dx=p.x-a.x, dz=p.z-a.z; if(dx*dx+dz*dz>(a.r+.08f)*(a.r+.08f)) continue;
            f=a.thin?Floor.Leaf:Floor.Stone; top=a.top; pad=a; steady=false;
        }
        return f;
    }

    // ---------------------------------------------------------------- 推擠
    /// 把身體推出擋路的東西。allow 是還能直接跨上去的高度。
    internal V Push(V p,float y,float allow)
    {
        for(int pass=0;pass<3;pass++)
        {
            bool hit=false;
            foreach(var b in blocks) if(b.y1>y+allow && b.y0<y+Tall) hit|=Out(b,ref p);
            foreach(var a in pads) if(a.live && a.top>y+allow && a.top-.12f<y+Tall) hit|=Round(a.x,a.z,a.r-.06f,ref p);
            // 屋簷：頭會撞到才推
            float r=Oct(p.x-pav.x,p.z-pav.z);
            if(y>.9f && y<3.0f && y+Tall>3.5f && r<3.5f+Radius && r>2.6f) hit|=Eave(3.5f,ref p);
            if(y>4.6f && y<5.95f && y+Tall>6.35f && r<2.25f+.22f) hit|=Eave(2.25f-.10f,ref p);
            if(!hit) break;
        }
        return p;
    }
    bool Eave(float r,ref V p)
    {
        float dx=p.x-pav.x, dz=p.z-pav.z, l=Mathf.Max(.01f,Mathf.Sqrt(dx*dx+dz*dz)), o=Oct(dx,dz), k=(r+Radius)/Mathf.Max(o,.01f);
        if(k<=1) return false;
        p.x=pav.x+dx*k; p.z=pav.z+dz*k; return l>0;
    }
    static bool Round(float x,float z,float r,ref V p)
    {
        float dx=p.x-x, dz=p.z-z, d=Mathf.Sqrt(dx*dx+dz*dz), need=r+Radius;
        if(d>=need) return false;
        if(d<.001f) { dx=0; dz=-1; d=1; }
        p.x=x+dx/d*need; p.z=z+dz/d*need; return true;
    }
    static bool Out(Block b,ref V p)
    {
        if(b.kind==1) return Round(b.x,b.z,b.hx,ref p);
        if(b.kind==2)
        {
            float dx=p.x-b.x, dz=p.z-b.z, best=-99; V n=V.right;
            for(int k=0;k<8;k++) { var d=new V(Mathf.Cos(k*Mathf.PI/4),0,Mathf.Sin(k*Mathf.PI/4)); float q=dx*d.x+dz*d.z; if(q>best) { best=q; n=d; } }
            if(best>=b.hx+Radius) return false;
            p+=n*(b.hx+Radius-best); return true;
        }
        var l=Local(b,p); float cx=Mathf.Clamp(l.x,-b.hx,b.hx), cz=Mathf.Clamp(l.z,-b.hz,b.hz), ex=l.x-cx, ez=l.z-cz;
        if(ex==0 && ez==0)
        {
            if(b.hx-Mathf.Abs(l.x)<b.hz-Mathf.Abs(l.z)) l.x=(l.x<0?-1:1)*(b.hx+Radius); else l.z=(l.z<0?-1:1)*(b.hz+Radius);
        }
        else
        {
            float d=Mathf.Sqrt(ex*ex+ez*ez); if(d>=Radius) return false;
            l.x=cx+ex/d*Radius; l.z=cz+ez/d*Radius;
        }
        float c=Mathf.Cos(b.yaw), s=Mathf.Sin(b.yaw);
        p.x=b.x+l.x*c+l.z*s; p.z=b.z-l.x*s+l.z*c; return true;
    }
}
}
