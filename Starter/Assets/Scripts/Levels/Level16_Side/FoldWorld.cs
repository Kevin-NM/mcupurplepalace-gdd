using System;
using System.Collections.Generic;

namespace MingChuan.Level16_Side
{
[Serializable] public sealed class FoldBlock { public string name, look; public float x0,x1,y0,y1,z0,z1,swing,period,phase; }
[Serializable] public sealed class FoldSpot { public float x,y,z; public string name; }
[Serializable] public sealed class FoldWheel { public float x0,x1,y,r,z,period; }
[Serializable] public sealed class FoldLayout { public FoldBlock[] blocks; public FoldSpot[] flags, stars, cranes; public FoldSpot key; public FoldWheel wheel; public float goal; }

/// 側門的世界與碰撞。3D 用真正的盒子；2D 只看 x 與 y，所有盒子壓在同一張紙上，深度不存在。
/// 不依賴 Unity，遊戲與 local_test/FoldProof 的窮舉證明跑的是同一份程式。
public sealed class FoldWorld
{
    public const float Tick=1f/120, Half=.3f, Tall=1.5f;
    public readonly FoldLayout plan;
    public readonly FoldBlock[] blocks;
    public readonly int shutter;
    public float time;
    public bool open;

    readonly int[][] shelf; const float First=-10;      // 依 x 每一公尺記住附近有哪些盒子

    public FoldWorld(FoldLayout layout)
    {
        plan=layout; blocks=layout.blocks; shutter=Array.FindIndex(blocks,b=>b.look=="shutter");
        shelf=new int[240][];
        for(int c=0;c<shelf.Length;c++) { var l=new List<int>(); for(int i=0;i<blocks.Length;i++) if(blocks[i].x0<First+c+2 && blocks[i].x1>First+c-1) l.Add(i); shelf[c]=l.ToArray(); }
    }
    public FoldWorld(FoldWorld o) { plan=o.plan; blocks=o.blocks; shutter=o.shutter; shelf=o.shelf; time=o.time; open=o.open; }
    /// 站在 x 附近一公尺內可能碰到的盒子。
    public int[] By(float x) => shelf[Math.Clamp((int)(x-First),0,shelf.Length-1)];
    public bool Live(int i) => i!=shutter || !open;
    /// 擺盪的木板只在深度方向移動，所以壓成 2D 後靜止不動。
    public float Drift(int i) { var b=blocks[i]; return b.swing==0?0:b.swing*(float)Math.Sin(2*Math.PI*(time/b.period+b.phase)); }
    public float Near(int i) => blocks[i].z0+Drift(i);
    public float Far(int i) => blocks[i].z1+Drift(i);
    public float WheelX { get { var w=plan.wheel; double u=time/w.period; u-=Math.Floor(u); double k=.5-.5*Math.Cos(2*Math.PI*u); return w.x0+(w.x1-w.x0)*(float)k; } }
    /// 紫霧海面的高度，最後一段像瀑布一樣降下去。
    public static float Fog(float x) { float t=Math.Clamp((x-158)/14,0,1); return -3.2f-3.6f*t*t*(3-2*t); }
}

public enum FoldReply { Folded, Opened, Blocked }

/// 紙片小熊的身體：跑跳、碰撞，以及兩個世界之間的換算。
public sealed class FoldBody
{
    public const float Run=5.6f, Lift=10.26f, Rise=27, Drop=36, Sink=12, Coyote=.10f, Early=.13f, Shove=.5f, Patience=.3f;
    const float E=.0005f, Half=FoldWorld.Half, Tall=FoldWorld.Tall;
    public readonly FoldWorld world;
    public float x,y,z,vx,vy,vz;
    public bool flat, grounded;
    public int owner=-1, blocker=-1;                    // 現在踩的那塊紙、剛才擋住翻頁的那塊紙
    public float coyote, early, retry;
    public bool jumping, jumped, landed, bumped, late;  // 後四個是這一步剛發生的事
    public float fell;
    readonly List<int> under=new();

    public FoldBody(FoldWorld w) { world=w; }
    public FoldBody Clone() { var b=new FoldBody(world); b.Copy(this); return b; }
    public void Copy(FoldBody o) { x=o.x; y=o.y; z=o.z; vx=o.vx; vy=o.vy; vz=o.vz; flat=o.flat; grounded=o.grounded; owner=o.owner; blocker=o.blocker; coyote=o.coyote; early=o.early; retry=o.retry; jumping=o.jumping; fell=o.fell; }
    public void Place(float px,float py,float pz) { x=px; y=py; z=pz; vx=vy=vz=coyote=early=retry=0; grounded=jumping=flat=false; owner=blocker=-1; }

    // ---------------------------------------------------------------- 重疊判斷：2D 不問深度
    bool Hits(int i,float px,float py,float pz,bool sheet)
    {
        var b=world.blocks[i];
        if(px+Half<=b.x0+E || px-Half>=b.x1-E || py+Tall<=b.y0+E || py>=b.y1-E || !world.Live(i)) return false;
        return sheet || pz+Half>world.Near(i)+E && pz-Half<world.Far(i)-E;
    }
    public int Hit(float px,float py,float pz,bool sheet) { foreach(int i in world.By(px)) if(Hits(i,px,py,pz,sheet)) return i; return -1; }
    public bool Free(float px,float py,float pz,bool sheet) => Hit(px,py,pz,sheet)<0;
    bool Under(int i,float px,float py,float pz,bool sheet)
    {
        var b=world.blocks[i];
        return Math.Abs(b.y1-py)<.012f && px+Half>b.x0+E && px-Half<b.x1-E && world.Live(i) && (sheet || pz+Half>world.Near(i)+E && pz-Half<world.Far(i)-E);
    }
    public bool Supported(float px,float py,float pz,bool sheet) { foreach(int i in world.By(px)) if(Under(i,px,py,pz,sheet)) return true; return false; }

    float Within(int i,float pz) { float a=world.Near(i)+Half+.05f, b=world.Far(i)-Half-.05f; return a>b?(a+b)/2:Math.Clamp(pz,a,b); }

    /// 站穩時決定踩在誰身上：原本那塊還在腳下就不換；換的時候選最前面、也就是畫面上看得見的那塊。
    void Settle()
    {
        if(owner>=0 && Under(owner,x,y,z,flat)) { if(flat) z=Within(owner,z); return; }
        int best=-1;
        foreach(int i in world.By(x)) if(Under(i,x,y,z,flat) && (best<0 || world.Near(i)<world.Near(best))) best=i;
        owner=best;
        if(flat && best>=0) z=Within(best,z);
    }

    // ---------------------------------------------------------------- 翻頁
    /// 切換 2D 與 3D。變回 3D 一定成功：2D 沒碰到任何東西，代表任何深度都是空的。
    public FoldReply Flip()
    {
        if(flat) { Open(); return FoldReply.Opened; }
        if(Press()) return FoldReply.Folded;
        retry=Patience; return FoldReply.Blocked;
    }

    /// 2D 變 3D：落在腳下看得見的那塊紙上。站著就是踩著的那塊；人在空中就往下看第一個會接住自己的平面。
    void Open()
    {
        flat=false; retry=0; vz=0;
        if(grounded && owner>=0) { z=Within(owner,z); return; }
        int best=-1; float top=float.MinValue;
        under.Clear();
        foreach(int i in world.By(x))
        {
            var b=world.blocks[i];
            if(!world.Live(i) || b.y1>y+.012f || x+Half<=b.x0+E || x-Half>=b.x1-E || b.y1<FoldWorld.Fog(x)) continue;
            if(b.y1>top+.012f) { top=b.y1; under.Clear(); }
            if(b.y1>top-.012f) under.Add(i);
        }
        foreach(int i in under) if(i==owner || z>world.Near(i) && z<world.Far(i)) { z=Within(i,z); return; }
        foreach(int i in under) if(best<0 || world.Near(i)<world.Near(best)) best=i;
        if(best>=0) z=Within(best,z);
    }

    /// 3D 變 2D：和壓上來的紙重疊時，半步以內推到旁邊；推不開就拒絕，並記住是誰擋住。
    bool Press()
    {
        blocker=Hit(x,y,z,true);
        if(blocker<0) { flat=true; vz=0; retry=0; return true; }
        for(float d=.02f;d<=Shove;d+=.02f)
        {
            foreach(var (dx,dy) in new[]{(-d,0f),(d,0f),(0f,d),(0f,-d)})
            {
                if(grounded && dy<0 || !Free(x+dx,y+dy,z,true)) continue;
                if(grounded && !Supported(x+dx,y+dy,z,true)) continue;
                x+=dx; y+=dy; flat=true; vz=0; retry=0; if(dy!=0 && !grounded) vy=dy<0?Math.Min(vy,0):Math.Max(vy,0);
                if(grounded) Settle();
                return true;
            }
        }
        return false;
    }

    // ---------------------------------------------------------------- 走、跳、落
    static float Toward(float a,float b,float d) => Math.Abs(b-a)<=d?b:a+Math.Sign(b-a)*d;

    /// mx 是沿著街道、mz 是深度。press 是這一步剛按下跳，hold 是跳鍵還按著。
    public void Step(float mx,float mz,bool press,bool hold)
    {
        const float dt=FoldWorld.Tick;
        jumped=landed=bumped=late=false;
        if(retry>0 && !flat) { retry-=dt; late=Press(); if(!late && retry<=0) blocker=-1; }   // 按早了的翻頁，讓開的瞬間補上
        // 擺盪的木板載著人走，也會把旁邊的人推開。
        float was=owner>=0 && grounded && !flat?world.Drift(owner):0;
        world.time+=dt;
        if(owner>=0 && grounded && !flat) z+=world.Drift(owner)-was;
        if(!flat) foreach(int i in world.By(x)) if(world.blocks[i].swing!=0 && i!=owner && Hits(i,x,y,z,false)) z=z<(world.Near(i)+world.Far(i))/2?world.Near(i)-Half:world.Far(i)+Half;

        if(flat) mz=0;
        float l=(float)Math.Sqrt(mx*mx+mz*mz); if(l>1) { mx/=l; mz/=l; }
        float grip=(grounded?l>.01f?62:78:l>.01f?46:26)*dt;
        float gx=mx*Run-vx, gz=mz*Run-vz, g=(float)Math.Sqrt(gx*gx+gz*gz);
        if(g<=grip) { vx=mx*Run; vz=mz*Run; } else { vx+=gx/g*grip; vz+=gz/g*grip; }
        if(flat) vz=0;

        early=press?Early:early-dt;
        coyote=grounded?Coyote:coyote-dt;
        if(early>0 && coyote>0) { vy=Lift; early=coyote=0; grounded=false; jumping=jumped=true; }
        if(jumping && !hold && vy>5.4f) vy=5.4f;         // 輕按是小跳
        if(vy<=0) jumping=false;

        Slide(vx*dt,0); if(vz!=0) Slide(0,vz*dt);

        bool stood=grounded;
        if(grounded && Supported(x,y,z,flat)) { vy=0; fell=y; Settle(); return; }
        grounded=false;
        vy=Math.Max(vy-(vy>0?Rise:Drop)*dt,-Sink);
        if(vy>0 || stood) fell=y;
        float dy=vy*dt, ny=y+dy; int hit=Hit(x,ny,z,flat);
        if(hit<0) { y=ny; if(y>fell) fell=y; return; }
        if(dy>0)
        {
            // 頭只擦到一點角就往旁邊讓，不要整個人掉下來。
            foreach(float s in new[]{.06f,-.06f,.12f,-.12f,.2f,-.2f})
            {
                if(Free(x+s,ny,z,flat)) { x+=s; y=ny; return; }
                if(!flat && Free(x,ny,z+s,false)) { z+=s; y=ny; return; }
            }
            y=world.blocks[hit].y0-Tall; vy=0; jumping=false; bumped=true; return;
        }
        float floor=float.MinValue;
        foreach(int i in world.By(x)) if(Hits(i,x,ny,z,flat)) floor=Math.Max(floor,world.blocks[i].y1);
        y=floor; fell-=y; vy=0; grounded=landed=true; jumping=false; owner=-1; Settle();
    }

    void Slide(float dx,float dz)
    {
        float nx=x+dx, nz=z+dz, top=float.MinValue; bool any=false;
        foreach(int i in world.By(x)) if(Hits(i,nx,y,nz,flat)) { any=true; top=Math.Max(top,world.blocks[i].y1); }
        if(!any) { x=nx; z=nz; return; }
        // 腳尖差一點點就踩上去。
        if(top-y<=.16f && vy<=.5f && Free(nx,top,nz,flat)) { x=nx; z=nz; y=top; return; }
        foreach(int i in world.By(x))
        {
            if(!Hits(i,nx,y,nz,flat)) continue;
            var b=world.blocks[i];
            if(dx>0) nx=Math.Max(x,Math.Min(nx,b.x0-Half)); else if(dx<0) nx=Math.Min(x,Math.Max(nx,b.x1+Half));
            if(dz>0) nz=Math.Max(z,Math.Min(nz,world.Near(i)-Half)); else if(dz<0) nz=Math.Min(z,Math.Max(nz,world.Far(i)+Half));
        }
        if(dx!=0) vx=0; if(dz!=0) vz=0;
        x=nx; z=nz;
    }

    // ---------------------------------------------------------------- 碰到什麼
    public bool Lost => y<FoldWorld.Fog(x)-.35f;
    /// 紫霧紙輪：2D 是一大張圓，3D 只有一張紙那麼薄。判定比畫面小一點。
    public bool Rolled(bool sheet)
    {
        var w=world.plan.wheel; float cx=world.WheelX, px=Math.Clamp(cx,x-Half,x+Half), py=Math.Clamp(w.y,y,y+Tall), r=w.r*.86f;
        return (px-cx)*(px-cx)+(py-w.y)*(py-w.y)<r*r && (sheet || Math.Abs(z-w.z)<Half+.05f);
    }
    /// 看起來碰到就是碰到：2D 不比深度。
    public bool Touch(FoldSpot s,float reach)
    {
        float dx=Math.Max(0,Math.Abs(s.x-x)-Half), dy=Math.Max(0,Math.Max(y-s.y,s.y-y-Tall)), dz=flat?0:Math.Max(0,Math.Abs(s.z-z)-Half);
        return dx*dx+dy*dy+dz*dz<reach*reach;
    }
    /// 帶著鑰匙走到鐵捲門前。
    public bool AtShutter { get { var b=world.blocks[world.shutter]; return x>b.x0-.9f && x<b.x0 && y<b.y1 && (flat || z>b.z0-.3f && z<b.z1+.3f); } }
}
}
