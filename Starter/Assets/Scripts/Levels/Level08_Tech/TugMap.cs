using System;
using V=System.Numerics.Vector3;

namespace MingChuan.Level08_Tech
{
internal enum Room { Lab, Hall, Store, Well, Track }
/// 會開的門。關著時是一堵牆。
internal enum Gate { Dock0, Teach1, Teach2, Ledge, Test, Dock1, Hall, Store, Well }

/// 一塊可以站的平台：方的或圓的（round 大於 0）。
internal readonly struct Plat
{
    internal readonly float x,z,hx,hz,round,top,bottom; internal readonly Room room;
    internal Plat(Room room,float x0,float z0,float x1,float z1,float top,float bottom) { this.room=room; x=(x0+x1)/2; z=(z0+z1)/2; hx=(x1-x0)/2; hz=(z1-z0)/2; round=0; this.top=top; this.bottom=bottom; }
    internal Plat(Room room,float x,float z,float r,float top,float bottom) { this.room=room; this.x=x; this.z=z; hx=hz=r; round=r; this.top=top; this.bottom=bottom; }
    internal bool Holds(V p) => round>0?(p.X-x)*(p.X-x)+(p.Z-z)*(p.Z-z)<round*round:MathF.Abs(p.X-x)<hx&&MathF.Abs(p.Z-z)<hz;
}
internal readonly struct Block
{
    internal readonly float x0,z0,x1,z1,top;
    internal Block(float x0,float z0,float x1,float z1,float top=9) { this.x0=x0; this.z0=z0; this.x1=x1; this.z1=z1; this.top=top; }
}
/// 固定的磁環。吸住它，飛的是你自己。
internal readonly struct Ring
{
    internal readonly V at,land,face; internal readonly int pole;
    internal Ring(V at,V land,V face,int pole) { this.at=at; this.land=land; this.face=V.Normalize(face); this.pole=pole; }
}

/// 整關的尺寸，只有這一份：規則、證明、畫面都讀它（Blender 的模型照同一組數字蓋）。
/// x 向右、y 向上、z 向前，單位公尺。實驗室在最右邊，往左繞一圈再回來：走廊、倉庫、線圈井、測試跑道。
internal static class TugMap
{
    internal const float Eye=1.55f, Body=.35f, StepUp=.62f;
    internal const float CrateHalf=.65f, CrateTop=.58f;
    internal const float RailZ=1.0f, RailWest=-32.6f, RailEast=-19.6f, RailHigh=4.55f, RailLow=1.35f;
    internal const float BeltZ=-7.1f, BeltTop=.75f, BeltWest=-33.0f, BeltEast=-18.6f;
    internal static readonly V Slot=new(-33.33f,0,-4.0f);
    internal static readonly V Mouth=new(0,1.92f,16.6f), PadTop=new(6.9f,.93f,10.2f);
    internal static readonly V[] Pillars={new(-3.7f,0,5.4f),new(3.7f,0,5.4f),new(-3.7f,0,11.8f),new(3.7f,0,11.8f)};
    internal static readonly float[] Lanes={9.9f,11.6f,13.3f};
    internal const float CartDock=-25.9f, CartEnd=-37.0f;

    // 房間的牆，已經是走得到的範圍。
    internal static readonly Block[] Rooms={new(-8.6f,-.35f,8.6f,16.0f),new(-17.0f,3.6f,-10.0f,7.4f),new(-38.0f,-8.1f,-17.4f,8.1f),new(-57.0f,-8.0f,-38.4f,14.4f),new(-38.2f,8.8f,-10.2f,14.4f)};
    // 房間之間的門洞，兩頭各伸進房間一點。
    internal static readonly Block[] Doors={new(-10.45f,4.55f,-8.15f,6.45f),new(-17.85f,4.3f,-16.55f,6.7f),new(-38.95f,-5.2f,-37.55f,-2.8f),new(-38.95f,10.4f,-37.55f,12.8f),new(-10.85f,10.65f,-8.15f,12.55f)};
    internal static readonly Block[] Gates={new(-9.5f,4.4f,-8.9f,6.6f),new(-12.5f,3.4f,-12.1f,7.6f),new(-15.4f,3.4f,-15.0f,7.6f),new(-34.15f,-6.1f,-33.75f,-1.9f),new(-24.8f,8.6f,-24.4f,14.6f),new(-9.5f,10.4f,-8.9f,12.7f),
        // 走過去就在身後關上的門：不必往回走，也不會把還沒做完的事丟在後面
        new(-17.3f,4.1f,-16.9f,6.9f),new(-38.35f,-5.4f,-37.95f,-2.6f),new(-38.9f,10.2f,-38.5f,13.0f)};

    internal const float PitFloor=-9, FallLine=-4.6f;
    /// 倉庫的平台、線圈井的平台。放下來的鐵橋另外算。
    internal static readonly Plat[] Plats={
        new(Room.Store,-39.2f,-8.1f,-34.0f,8.1f,1.1f,-1),
        new(Room.Well,-42.2f,-6.8f,-38.2f,-1.6f,1.1f,-9),
        new(Room.Well,-52.0f,-6.8f,-46.6f,-1.6f,1.1f,-9),
        new(Room.Well,-54.9f,2.9f,-52.3f,5.5f,2.1f,-9),
        new(Room.Well,-46.5f,6.0f,3.9f,3.0f,2.3f),
        new(Room.Well,-42.6f,9.9f,-37.6f,14.4f,0,-9),
        new(Room.Well,-54.9f,9.9f,-52.3f,12.7f,3.0f,-9)};
    internal const int LedgePlat=0, EntryPlat=1, FarPlat=2, PostPlat=3, DiscPlat=4, ExitPlat=5, HighPlat=6;
    internal static readonly Plat Bridge=new(Room.Well,-46.7f,-5.2f,-42.1f,-3.2f,1.1f,.8f);
    internal static readonly V Hinge=new(-46.6f,1.1f,-4.2f); internal const float BridgeLong=4.4f;
    internal static readonly Ring[] Rings={
        new(new(-54.3f,3.75f,5.35f),new(-53.6f,2.1f,4.2f),new(-.3f,0,-1),0),
        new(new(-54.3f,4.65f,12.6f),new(-53.6f,3.0f,11.3f),new(.12f,0,-1),1)};
    /// 磁浮台：站上去，對著身後牆上的磁鐵用同極把自己推過去。
    internal const float SledZ=11.3f, SledFrom=-51.15f, SledTo=-46.5f, SledHalfX=1.12f, SledHalfZ=1.4f, SledTop=3.0f; internal static readonly V SledPlate=new(-56.3f,4.3f,11.3f);
    /// 吊吊來接人的位置，以及繞井一圈放到出口的路線。
    internal static readonly V Pickup=new(-43.9f,6.0f,8.3f);
    internal static readonly V[] Ferry={new(-43.9f,3.2f,8.3f),new(-46.0f,4.2f,12.9f),new(-51.0f,4.3f,9.2f),new(-51.4f,4.0f,4.2f),new(-47.6f,3.7f,-.7f),new(-41.6f,3.9f,.9f),new(-39.6f,3.5f,6.6f),new(-40.9f,.0f,12.2f)};

    static readonly Block[] labBlocks={new(-8.7f,7.3f,-7.7f,9.9f),new(-7.0f,-.6f,-4.2f,.6f),new(4.1f,-.6f,7.1f,.6f),new(-8.2f,1.9f,-7.0f,3.2f),new(7.1f,1.1f,8.6f,3.2f),new(-8.4f,13.8f,-7.4f,14.8f),new(6.5f,14.1f,8.6f,16.2f),new(-7.4f,14.4f,-6.4f,16.2f)};
    static readonly V[] labRound={new(6.9f,.66f,10.2f),new(-6.4f,.66f,13.4f),new(8.1f,.45f,3.9f),new(-8.2f,.42f,13.4f)}; // y 是半徑
    static readonly Block[] storeBlocks={new(-33.6f,-8.1f,-18.0f,-6.35f,.8f),new(-34.15f,-1.9f,-33.75f,8.1f),new(-34.15f,-8.1f,-33.75f,-6.1f),new(-32.4f,7.0f,-26.6f,8.1f),new(-24.6f,7.0f,-21.4f,8.1f)};
    // 走廊與跑道裡門框兩側的牆
    static readonly Block[] hallBlocks={new(-12.5f,3.4f,-12.1f,4.5f),new(-12.5f,6.5f,-12.1f,7.6f),new(-15.4f,3.4f,-15.0f,4.5f),new(-15.4f,6.5f,-15.0f,7.6f)};
    static readonly Block[] trackBlocks={new(-24.8f,8.6f,-24.4f,10.2f),new(-24.8f,13.0f,-24.4f,14.6f)};
    internal static Block[] Blocks(Room r) => r switch{Room.Lab=>labBlocks,Room.Store=>storeBlocks,Room.Hall=>hallBlocks,Room.Track=>trackBlocks,_=>none};
    static readonly Block[] none={};

    /// 吞吞站的地方（腳底）和牠面對的方向。y 是地板高度。
    internal static (V at,float yaw) Gulp(Room r) => r switch
    {
        Room.Store => (new(-19.1f,0,-3.6f),-90),
        Room.Well => (new(-41.3f,2.7f,5.4f),-90),
        Room.Track => (new(-22.6f,0,13.35f),150),
        _ => (new(7.15f,0,6.4f),-90)
    };

    internal static float Flat(V d) => MathF.Sqrt(d.X*d.X+d.Z*d.Z);
    internal static V Level(V d) { d.Y=0; float l=d.Length(); return l<1e-5f?V.Zero:d/l; }
    internal static V Turn(float yaw,V v) { float a=yaw*MathF.PI/180, c=MathF.Cos(a), s=MathF.Sin(a); return new(v.X*c+v.Z*s,v.Y,-v.X*s+v.Z*c); }
    internal static float YawOf(V d) => MathF.Atan2(d.X,d.Z)*180/MathF.PI;
    internal static V Look(float yaw,float pitch) { float p=pitch*MathF.PI/180; return Turn(yaw,new(0,-MathF.Sin(p),MathF.Cos(p))); }

    internal static bool Round(ref V p,float x,float z,float r)
    {
        float dx=p.X-x, dz=p.Z-z, d=dx*dx+dz*dz; if(d>=r*r) return false;
        if(d<1e-6f) { p.X=x+r; return true; }
        d=r/MathF.Sqrt(d); p.X=x+dx*d; p.Z=z+dz*d; return true;
    }
    internal static bool Box(ref V p,in Block b,float r)
    {
        float cx=Math.Clamp(p.X,b.x0,b.x1), cz=Math.Clamp(p.Z,b.z0,b.z1), dx=p.X-cx, dz=p.Z-cz, d=dx*dx+dz*dz;
        if(d>=r*r) return false;
        if(d>1e-6f) { d=MathF.Sqrt(d); p.X=cx+dx/d*r; p.Z=cz+dz/d*r; return true; }
        float l=p.X-b.x0, q=b.x1-p.X, f=p.Z-b.z0, k=b.z1-p.Z, m=MathF.Min(MathF.Min(l,q),MathF.Min(f,k));
        if(m==l) p.X=b.x0-r; else if(m==q) p.X=b.x1+r; else if(m==f) p.Z=b.z0-r; else p.Z=b.z1+r;
        return true;
    }
    /// 留在某個房間裡。實驗室的牆角是圓的。
    internal static bool Stay(ref V p,Room room,float r)
    {
        var b=Rooms[(int)room]; float x=Math.Clamp(p.X,b.x0+r,b.x1-r), z=Math.Clamp(p.Z,b.z0+r,b.z1-r); bool hit=x!=p.X||z!=p.Z; p.X=x; p.Z=z;
        if(room==Room.Lab && MathF.Abs(p.X)>5.8f && p.Z<2.2f)
        {
            float cx=MathF.Sign(p.X)*5.8f, dx=p.X-cx, dz=p.Z-2.2f, d=MathF.Sqrt(dx*dx+dz*dz);
            if(d>2.85f-r) { p.X=cx+dx/d*(2.85f-r); p.Z=2.2f+dz/d*(2.85f-r); hit=true; }
        }
        return hit;
    }
    /// 房間裡固定的東西。回傳撞到的線圈柱編號，其他是 9，沒撞到是 -1。
    internal static int Hit(ref V p,Room room,float r)
    {
        int hit=-1;
        if(room==Room.Lab)
        {
            for(int i=0;i<4;i++) if(Round(ref p,Pillars[i].X,Pillars[i].Z,.74f+r)) hit=i;
            foreach(var c in labRound) if(Round(ref p,c.X,c.Z,c.Y+r)) hit=9;
        }
        foreach(var b in Blocks(room)) if(p.Y<b.top && Box(ref p,b,r)) hit=9;
        return hit;
    }
    /// 兩點之間是否被線圈柱擋住。
    internal static bool Blocked(V a,V b,Room room,int except=-1)
    {
        if(room!=Room.Lab) return false;
        for(int i=0;i<4;i++)
        {
            if(i==except) continue; var c=Pillars[i];
            float dx=b.X-a.X, dz=b.Z-a.Z, t=Math.Clamp(((c.X-a.X)*dx+(c.Z-a.Z)*dz)/MathF.Max(dx*dx+dz*dz,1e-4f),0,1), ex=a.X+dx*t-c.X, ez=a.Z+dz*t-c.Z;
            if(ex*ex+ez*ez<.25f && t>.04f && t<.96f) return true;
        }
        return false;
    }
}
}
