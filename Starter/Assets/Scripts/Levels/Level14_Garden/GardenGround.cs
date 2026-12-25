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
/// kind 0 方塊、1 圓柱、2 八角柱、3 斜坡（沿自己的 +z 從 y0 升到 y1）。
[Serializable] internal sealed class Block { public string name; public int kind,steady; public float x,z,hx,hz,y0,y1,yaw; [NonSerialized] public bool off; }
/// 會動的落腳處：藤葉、荷葉、石碗、青蛙的肚皮。
internal sealed class Pad { internal string name; internal float x,z,r,top,bounce; internal bool live, thin=true; }
/// 圍牆外的三個區域與後山小路，由 garden_map.py 產生。水面比所在的地面低 0.3。
[Serializable] internal sealed class GardenWilds { public Basin[] ponds; public Block[] blocks; public Anchor[] anchors; public Cluster[] leaves; public Stop[] trail; }
[Serializable] internal sealed class Basin { public string name; public float y; public Dot[] dots; [NonSerialized] public float x0,x1,z0,z1; }
[Serializable] internal struct Stop { public float x,y,z; internal V At => new(x,y,z); }

internal enum Floor { None, Land, Stone, Ice, Wood, Roof, Leaf }

/// 自己算的地面與推擠，換季時直接依季節波判斷冰面，不靠物理引擎。
internal sealed class GardenGround
{
    internal const float Water=-.30f, Ice=-.28f, Radius=.32f, Tall=1.55f, Step=.47f;
    internal readonly GardenLayout map;
    internal readonly List<Block> blocks=new();
    internal readonly List<Pad> pads=new();
    internal readonly List<Pad> sprung=new();      // 這一格剛長出來的，可能長在玩家身上
    internal readonly List<Basin> basins=new(); internal readonly List<Anchor> spots=new(); internal readonly Stop[] trail; internal readonly Cluster[] wildLeaves; readonly Anchor gulf;
    readonly SeasonClock clock;
    readonly V pav; readonly Anchor bridge;
    internal Anchor pit; internal bool pitOpen;     // 落葉吹散後，石碗的坑才露出來

    internal GardenGround(GardenLayout map,GardenWilds wild,SeasonClock clock)
    {
        this.map=map; this.clock=clock;
        blocks.AddRange(map.blocks); blocks.AddRange(wild.blocks); spots.AddRange(map.anchors); spots.AddRange(wild.anchors); trail=wild.trail; wildLeaves=wild.leaves;
        basins.Add(new Basin{name="pond",y=0,dots=map.pond}); basins.AddRange(wild.ponds);
        foreach(var b in basins) { b.x0=b.z0=1e9f; b.x1=b.z1=-1e9f; foreach(var d in b.dots) { b.x0=Mathf.Min(b.x0,d.x); b.x1=Mathf.Max(b.x1,d.x); b.z0=Mathf.Min(b.z0,d.z); b.z1=Mathf.Max(b.z1,d.z); } }
        gulf=Spot("void");
        pav=Spot("roof0").At; bridge=Spot("bridge"); pit=Spot("bowl");
        // 亭子與橋下露出水面的石台：從冰面可以一階一階走上去
        blocks.Add(new Block{name="ledge",kind=2,steady=1,x=pav.x,z=pav.z,hx=2.95f,hz=2.95f,y0=-2,y1=.22f});
        blocks.Add(new Block{name="ledge",kind=1,steady=1,x=pav.x,z=pav.z,hx=3.32f,hz=3.32f,y0=-2,y1=-.01f});
    }

    internal Anchor Spot(string name)
    {
        foreach(var a in spots) if(a.name==name) return a;
        throw new KeyNotFoundException("Garden layout has no spot named "+name);
    }

    // ---------------------------------------------------------------- 池塘
    static bool In(Basin b,V p)
    {
        if(p.x<b.x0 || p.x>b.x1 || p.z<b.z0 || p.z>b.z1) return false;
        bool c=false; var P=b.dots;
        for(int i=0,j=P.Length-1;i<P.Length;j=i++)
            if(P[i].z>p.z!=P[j].z>p.z && p.x<(P[j].x-P[i].x)*(p.z-P[i].z)/(P[j].z-P[i].z)+P[i].x) c=!c;
        return c;
    }
    static float Edge(Basin b,V p)
    {
        float best=99; var P=b.dots;
        for(int i=0;i<P.Length;i++)
        {
            var a=P[i]; var c=P[(i+1)%P.Length]; float dx=c.x-a.x, dz=c.z-a.z, t=Mathf.Clamp01(((p.x-a.x)*dx+(p.z-a.z)*dz)/(dx*dx+dz*dz));
            float ex=p.x-a.x-dx*t, ez=p.z-a.z-dz*t; best=Mathf.Min(best,Mathf.Sqrt(ex*ex+ez*ez));
        }
        return best;
    }
    /// 這個點在哪一池水裡，沒有就是 null。
    internal Basin Pool(V p) { foreach(var b in basins) if(In(b,p)) return b; return null; }
    internal bool InPond(V p) => Pool(p)!=null;
    /// 離最近的水邊多遠；遠處的水池不細算。
    internal float EdgeDistance(V p) { float d=99; foreach(var b in basins) if(p.x>b.x0-2 && p.x<b.x1+2 && p.z>b.z0-2 && p.z<b.z1+2) d=Mathf.Min(d,Edge(b,p)); return d; }
    /// 掉下去會被撈起來的高度：水面，或後山的深谷。
    internal float Drown(V p)
    {
        if(Mathf.Abs(p.x-gulf.x)<gulf.r && Mathf.Abs(p.z-gulf.z)<gulf.a) return gulf.y;
        var b=Pool(p); return b!=null && p.y>b.y-2.5f?b.y+Water-.06f:-.42f;      // 落到岸邊底下也算落水
    }

    static bool Near(Basin b,V p) => p.x>b.x0-.8f && p.x<b.x1+.8f && p.z>b.z0-.8f && p.z<b.z1+.8f;
    /// 掉到山裡面去了：腳在高地或高處水池的底下。照理不會發生，真的發生就送回最後站穩的地方。
    internal bool Lost(V p)
    {
        if(p.y>1.2f) return false; foreach(var b in basins) if(b.y>0 && Near(b,p)) return true;
        foreach(var b in blocks) if(!b.off && b.kind==0 && b.steady==1 && b.y0<p.y && b.y1>p.y+1.6f && Inside(b,p,-.25f)) return true; return false;
    }

    // ---------------------------------------------------------------- 腳下
    static V Local(Block b,V p)
    {
        float dx=p.x-b.x, dz=p.z-b.z; if(b.yaw==0) return new V(dx,0,dz);
        float c=Mathf.Cos(b.yaw), s=Mathf.Sin(b.yaw);
        return new V(dx*c-dz*s,0,dx*s+dz*c);       // 方塊自己的軸：u=(c,-s)、v=(s,c)
    }
    static float Rise(Block b,float z) => Mathf.Lerp(b.y0,b.y1,Mathf.Clamp01((z+b.hz)/(2*b.hz)));
    /// 斜坡在這個點的高度；不在坡上就是負的大數。
    internal static float Height(Block b,V p) { var l=Local(b,p); return Mathf.Abs(l.x)<b.hx+.1f && Mathf.Abs(l.z)<b.hz+.1f?Rise(b,l.z):-99; }
    static float Oct(float dx,float dz)
    {
        const float q=.70710678f; dx=Mathf.Abs(dx); dz=Mathf.Abs(dz);
        return Mathf.Max(dx,dz,(dx+dz)*q);
    }
    static bool Inside(Block b,V p,float grow)
    {
        if(b.kind==0) { if(Mathf.Abs(p.x-b.x)>b.hx+b.hz+1 || Mathf.Abs(p.z-b.z)>b.hx+b.hz+1) return false; var l=Local(b,p); return Mathf.Abs(l.x)<b.hx+grow && Mathf.Abs(l.z)<b.hz+grow; }
        float dx=p.x-b.x, dz=p.z-b.z;
        return b.kind==1?dx*dx+dz*dz<(b.hx+grow)*(b.hx+grow):Oct(dx,dz)<b.hx+grow;
    }

    /// 高度不超過 reach 的最高落腳處。
    internal Floor Under(V p,float reach,out float top,out Pad pad,out bool steady)
    {
        Floor f=Floor.None; top=-99; pad=null; steady=false;
        bool hole=pitOpen && (p.x-pit.x)*(p.x-pit.x)+(p.z-pit.z)*(p.z-pit.z)<.96f*.96f;
        var pool=Pool(p); bool wet=pool!=null && Edge(pool,p)>.12f;
        if((!wet || pool.y>0) && !hole && reach>=0) { f=Floor.Land; top=0; steady=true; }
        if(wet && reach>=pool.y+Ice && clock.At(new V(p.x,pool.y+Ice,p.z))==SeasonClock.Winter) { f=Floor.Ice; top=pool.y+Ice; steady=false; }
        // 高處的水池外圍：池邊是圓的、平台是方的，中間的角落也是地
        foreach(var b in basins) if(b.y>0 && b!=(wet?pool:null) && Near(b,p) && b.y<=reach && b.y>top) { f=Floor.Land; top=b.y; steady=true; }
        foreach(var b in blocks) if(b.off) continue; else if(b.kind==3) { float h=Height(b,p); if(h<=reach && h>top) { f=b.steady==1?Floor.Stone:Floor.Land; top=h; steady=b.steady==1; } } else if(b.y1<=reach && b.y1>top && Inside(b,p,.10f)) { f=Floor.Stone; top=b.y1; steady=b.steady==1; }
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
            foreach(var a in pads) if(a.live && a.top>y+allow && a.top-.12f<y+Tall) hit|=Round(a.x,a.z,a.r-.06f,ref p);
            // 屋簷：頭會撞到才推
            float r=Oct(p.x-pav.x,p.z-pav.z);
            if(y>.9f && y<3.0f && y+Tall>3.5f && r<3.5f+Radius && r>2.6f) hit|=Eave(3.5f,ref p);
            if(y>4.6f && y<5.95f && y+Tall>6.35f && r<2.25f+.22f) hit|=Eave(2.25f-.10f,ref p);
            // 牆最後算：葉子不會把人擠進牆裡
            foreach(var b in blocks) if(!b.off && b.y1>y+allow && (b.y0<y+Tall || b.kind==3)) hit|=b.kind==3?Side(b,y+allow,ref p):Out(b,ref p);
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
    /// 斜坡的側面和高的那一頭是牆，低的那一頭走得上去。
    static bool Side(Block b,float reach,ref V p)
    {
        var l=Local(b,p); if(Mathf.Abs(l.x)>=b.hx+Radius || Mathf.Abs(l.z)>=b.hz+Radius || Rise(b,Mathf.Clamp(l.z,-b.hz,b.hz))<=reach) return false;
        // 在坡上往高處跳會鑽到坡面底下：退回坡面和腳一樣高的地方，不從另一頭擠出去
        float back=l.z-(-b.hz+2*b.hz*(reach-b.y0)/(b.y1-b.y0)); if(Mathf.Abs(l.x)<b.hx && Mathf.Abs(l.z)<b.hz+Radius && back<1 && reach>b.y0) { p.x-=back*Mathf.Sin(b.yaw); p.z-=back*Mathf.Cos(b.yaw); return true; }
        return Out(b,ref p);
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
