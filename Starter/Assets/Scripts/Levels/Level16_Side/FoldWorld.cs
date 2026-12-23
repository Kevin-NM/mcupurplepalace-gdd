using System;
using System.Collections.Generic;

namespace MingChuan.Level16_Side
{
[Serializable] public sealed class FoldBlock { public string name, look, gear; public float x0,x1,y0,y1,z0,z1,swing,period,phase; public int only,at; }
[Serializable] public sealed class FoldSpot { public float x,y,z,near; public string name; }
[Serializable] public sealed class FoldWheel { public float x0,x1,y,r,z,period; }
/// 有好幾個位置的東西：燈車、畫片、推倒的紙板、鎖。方塊用 gear 與 at（位元遮罩）說自己在哪幾個位置才存在。
[Serializable] public sealed class FoldGear { public string name; public int n,start; }
[Serializable] public sealed class FoldPedal { public float x,y,z; public string[] gears; }
/// 幾張畫片疊對了，opens 就打開。x,y,z 是疊出來的圖案在哪裡。
[Serializable] public sealed class FoldSeal { public string[] gears; public int[] want; public string opens; public float x,y,z; public int side; }
/// 探照燈籠：光在 x0 與 x1 之間來回，只看得到攤平的東西。
[Serializable] public sealed class FoldEye { public float x0,x1,y,z,w,period,phase; }
/// 來回走的紙人：2D 是一整個人，3D 只是一張紙，撞它的正面就倒了。
[Serializable] public sealed class FoldFoe { public float x0,x1,y,z,w,h,period; public string gear; }
/// 捲紙的霧：走過 x0 就開始追，追到 x1 停下。lead 是一開始離多遠。
[Serializable] public sealed class FoldRoll { public float x0,x1,lead,speed; }
[Serializable] public sealed class FoldLayout
{
    public string model,title; public int side,drop; public float goal; public FoldBlock[] blocks; public FoldSpot[] flags, stars, cranes, pins; public FoldSpot key; public FoldWheel wheel;
    public FoldGear[] gears; public FoldPedal[] pedals; public FoldSeal[] seals; public FoldEye[] eyes; public FoldFoe[] foes; public FoldRoll[] rolls;
    public void Tidy() { stars??=new FoldSpot[0]; cranes??=new FoldSpot[0]; pins??=new FoldSpot[0]; gears??=new FoldGear[0]; pedals??=new FoldPedal[0]; seals??=new FoldSeal[0]; eyes??=new FoldEye[0]; foes??=new FoldFoe[0]; rolls??=new FoldRoll[0]; if(wheel!=null && wheel.r<=0) wheel=null; }
}
[Serializable] public sealed class FoldBook { public FoldLayout[] chapters; }

/// 側門的世界與碰撞。3D 用真正的盒子；2D 只看 x 與 y，所有盒子壓在同一張紙上，深度不存在。
/// 不依賴 Unity，遊戲與 local_test/FoldProof 的窮舉證明跑的是同一份程式。
public sealed class FoldWorld
{
    public const float Tick=1f/120, Half=.3f, Tall=1.5f;
    public readonly FoldLayout plan;
    public readonly FoldBlock[] blocks;
    public readonly FoldWorld twin;                     // 從側面看的同一個世界：x' = -z，z' = x
    public readonly int shutter;
    /// 會變的東西，兩個方向共用同一份。
    public sealed class State { public float time; public bool open; public int[] step; }
    public readonly State now;
    public float time { get=>now.time; set=>now.time=value; }
    public bool open { get=>now.open; set=>now.open=value; }

    readonly int[] gearOf; readonly int[][] shelf; const float First=-20;      // 依 x 每一公尺記住附近有哪些盒子

    public FoldWorld(FoldLayout layout) : this(layout,layout.blocks,null)
    {
        if(layout.side==0) return; var b=new FoldBlock[blocks.Length];
        for(int i=0;i<b.Length;i++) { var o=blocks[i]; b[i]=new FoldBlock{name=o.name,look=o.look,gear=o.gear,at=o.at,only=o.only,x0=-o.z1,x1=-o.z0,y0=o.y0,y1=o.y1,z0=o.x0,z1=o.x1}; }
        twin=new FoldWorld(layout,b,now);
    }
    FoldWorld(FoldLayout layout,FoldBlock[] all,State state)
    {
        plan=layout; blocks=all; shutter=Array.FindIndex(blocks,b=>b.look=="shutter"); gearOf=new int[blocks.Length];
        for(int i=0;i<blocks.Length;i++) gearOf[i]=string.IsNullOrEmpty(blocks[i].gear)?-1:Gear(blocks[i].gear);
        if(state==null) { state=new State{step=new int[layout.gears.Length]}; for(int g=0;g<state.step.Length;g++) state.step[g]=layout.gears[g].start; } now=state;
        shelf=new int[250][];
        for(int c=0;c<shelf.Length;c++) { var l=new List<int>(); for(int i=0;i<blocks.Length;i++) if(blocks[i].x0<First+c+2 && blocks[i].x1>First+c-1) l.Add(i); shelf[c]=l.ToArray(); }
    }
    public FoldWorld(FoldWorld o,State shared=null)
    {
        plan=o.plan; blocks=o.blocks; shutter=o.shutter; shelf=o.shelf; gearOf=o.gearOf; now=shared??new State{time=o.now.time,open=o.now.open,step=(int[])o.now.step.Clone()};
        if(o.twin!=null) twin=new FoldWorld(o.twin,now);
    }
    public int Gear(string name) { int g=Array.FindIndex(plan.gears,k=>k.name==name); if(g<0) throw new Exception("no gear "+name); return g; }
    public int GearOf(int i) => gearOf[i];
    /// 站在 x 附近一公尺內可能碰到的盒子。
    public int[] By(float x) => shelf[Math.Clamp((int)(x-First),0,shelf.Length-1)];
    public bool Live(int i) => (i!=shutter || !open) && (gearOf[i]<0 || (blocks[i].at>>now.step[gearOf[i]]&1)!=0);
    /// 這一種畫面裡碰不碰得到：影子、曬著的衣服和長長的貓只有攤平以後才是實心的。
    public bool Solid(int i,bool sheet) => (sheet || blocks[i].only!=2) && Live(i);
    /// 擺盪的木板只在深度方向移動，所以壓成 2D 後靜止不動。
    public float Drift(int i) { var b=blocks[i]; return b.swing==0?0:b.swing*(float)Math.Sin(2*Math.PI*(time/b.period+b.phase)); }
    public float Near(int i) => blocks[i].z0+Drift(i);
    public float Far(int i) => blocks[i].z1+Drift(i);
    public static float Sway(float x0,float x1,double u) { u-=Math.Floor(u); return x0+(x1-x0)*(float)(.5-.5*Math.Cos(2*Math.PI*u)); }
    public float WheelX => Sway(plan.wheel.x0,plan.wheel.x1,time/plan.wheel.period);
    public float EyeX(int i) { var e=plan.eyes[i]; return Sway(e.x0,e.x1,time/e.period+e.phase); }
    public float FoeX(int i) { var f=plan.foes[i]; return Sway(f.x0,f.x1,time/f.period); }
    public bool FoeUp(int i) => now.step[Gear(plan.foes[i].gear)]==0;
    /// 紫霧海面的高度，街道最後一段像瀑布一樣降下去。
    public float Fog(float x) { if(plan.drop==0) return -3.2f; float t=Math.Clamp((x-158)/14,0,1); return -3.2f-3.6f*t*t*(3-2*t); }
}

public enum FoldReply { Folded, Opened, Blocked, NoFloor }

/// 紙片小熊的身體：跑跳、碰撞，以及兩個世界之間的換算。
public sealed class FoldBody
{
    public const float Run=5.6f, Lift=10.26f, Rise=27, Drop=36, Sink=12, Coyote=.10f, Early=.13f, Shove=.5f, Patience=.3f, Pop=17;
    const float E=.0005f, Half=FoldWorld.Half, Tall=FoldWorld.Tall;
    readonly FoldWorld front;
    public bool aside;                                  // 從側面壓平：這時 x、z 用側面的座標
    public FoldWorld world => aside?front.twin:front;
    public float x,y,z,vx,vy,vz;
    public bool flat, grounded;
    public int owner=-1, blocker=-1;                    // 現在踩的那塊紙、剛才擋住翻頁的那塊紙
    public float coyote, early, retry;
    public bool jumping, jumped, landed, bumped, late, sprung;  // 後五個是這一步剛發生的事
    public int pushing=-1; float pushed;                // 正在推哪一塊紙板
    public float fell;
    readonly List<int> under=new();

    public FoldBody(FoldWorld w) { front=w; }
    /// 不管從哪一面壓平，都換回真正的位置。
    public float X => aside?z:x; public float Z => aside?-x:z;
    void Turn(bool to) { if(aside==to) return; float a=x, b=z; if(to) { x=-b; z=a; (vx,vz)=(-vz,vx); } else { x=b; z=-a; (vx,vz)=(vz,-vx); } aside=to; }
    public FoldBody Clone() { var b=new FoldBody(front); b.Copy(this); return b; }
    public void Copy(FoldBody o) { aside=o.aside; sprung=o.sprung; pushing=o.pushing; pushed=o.pushed; x=o.x; y=o.y; z=o.z; vx=o.vx; vy=o.vy; vz=o.vz; flat=o.flat; grounded=o.grounded; owner=o.owner; blocker=o.blocker; coyote=o.coyote; early=o.early; retry=o.retry; jumping=o.jumping; fell=o.fell; }
    public void Place(float px,float py,float pz) { aside=sprung=false; pushing=-1; pushed=0; x=px; y=py; z=pz; vx=vy=vz=coyote=early=retry=0; grounded=jumping=flat=false; owner=blocker=-1; }

    // ---------------------------------------------------------------- 重疊判斷：2D 不問深度
    bool Hits(int i,float px,float py,float pz,bool sheet)
    {
        var b=world.blocks[i];
        if(px+Half<=b.x0+E || px-Half>=b.x1-E || py+Tall<=b.y0+E || py>=b.y1-E || !world.Solid(i,sheet)) return false;
        return sheet || pz+Half>world.Near(i)+E && pz-Half<world.Far(i)-E;
    }
    public int Hit(float px,float py,float pz,bool sheet) { foreach(int i in world.By(px)) if(Hits(i,px,py,pz,sheet)) return i; return -1; }
    public bool Free(float px,float py,float pz,bool sheet) => Hit(px,py,pz,sheet)<0;
    bool Under(int i,float px,float py,float pz,bool sheet)
    {
        var b=world.blocks[i];
        return Math.Abs(b.y1-py)<.012f && px+Half>b.x0+E && px-Half<b.x1-E && world.Solid(i,sheet) && (sheet || pz+Half>world.Near(i)+E && pz-Half<world.Far(i)-E);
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
    /// 切換 2D 與 3D。變回 3D 只有一種不行：腳下是影子，底下也沒有別的地面。2D 沒碰到任何東西，代表任何深度都是空的。
    public FoldReply Flip(bool side=false)
    {
        if(flat) return Open()?FoldReply.Opened:FoldReply.NoFloor;
        if(side && front.twin!=null) Turn(true);
        if(Press()) return FoldReply.Folded;
        Turn(false); retry=Patience; late2=side && front.twin!=null; return FoldReply.Blocked;
    }
    bool late2;

    /// 2D 變 3D：落在腳下看得見的那塊紙上。站著就是踩著的那塊；人在空中就往下看第一個會接住自己的平面。
    bool Open()
    {
        if(grounded && owner>=0 && world.blocks[owner].only!=2)
        {
            bool pop=world.blocks[owner].look=="spring"; flat=false; retry=0; vz=0; z=Within(owner,z); Turn(false);
            if(pop) { vy=Pop; grounded=jumping=false; owner=-1; coyote=early=0; sprung=true; }
            return true;
        }
        int best=-1; float top=float.MinValue;
        under.Clear();
        foreach(int i in world.By(x))
        {
            var b=world.blocks[i];
            if(!world.Solid(i,false) || b.y1>y+.012f || x+Half<=b.x0+E || x-Half>=b.x1-E || b.y1<world.Fog(X)) continue;
            if(b.y1>top+.012f) { top=b.y1; under.Clear(); }
            if(b.y1>top-.012f) under.Add(i);
        }
        if(grounded && under.Count==0) return false;
        flat=false; retry=0; vz=0; bool kept=false;
        foreach(int i in under) if(i==owner || z>world.Near(i) && z<world.Far(i)) { z=Within(i,z); kept=true; break; }
        if(!kept) { foreach(int i in under) if(best<0 || world.Near(i)<world.Near(best)) best=i; if(best>=0) z=Within(best,z); }
        if(grounded && !Supported(x,y,z,false)) { grounded=false; owner=-1; }
        Turn(false); return true;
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
        jumped=landed=bumped=late=false; toppled=-1; sprung=false;
        if(retry>0 && !flat) { retry-=dt; if(late2) Turn(true); late=Press(); if(!late) Turn(false); if(!late && retry<=0) blocker=-1; }   // 按早了的翻頁，讓開的瞬間補上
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

        int push=pushing; pushing=-1; Slide(vx*dt,0); if(vz!=0) Slide(0,vz*dt);
        pushed=pushing>=0?(pushing==push?pushed+dt:dt):0; if(pushed>=.10f) { world.now.step[world.GearOf(pushing)]=1; toppled=pushing; pushing=-1; pushed=0; vx=Run*.8f; }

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

    public int toppled=-1;                              // 這一步剛推倒的紙板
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
            if(dx>0 && !flat && b.look=="push") pushing=i;
            if(dx>0) nx=Math.Max(x,Math.Min(nx,b.x0-Half)); else if(dx<0) nx=Math.Min(x,Math.Max(nx,b.x1+Half));
            if(dz>0) nz=Math.Max(z,Math.Min(nz,world.Near(i)-Half)); else if(dz<0) nz=Math.Min(z,Math.Max(nz,world.Far(i)+Half));
        }
        if(dx!=0) vx=0; if(dz!=0) vz=0;
        x=nx; z=nz;
    }

    // ---------------------------------------------------------------- 碰到什麼
    public bool Lost => y<world.Fog(X)-.35f;
    /// 紫霧紙輪：2D 是一大張圓，3D 只有一張紙那麼薄。判定比畫面小一點。
    public bool Rolled(bool sheet)
    {
        var w=world.plan.wheel; if(w==null || aside) return false; float cx=world.WheelX, px=Math.Clamp(cx,x-Half,x+Half), py=Math.Clamp(w.y,y,y+Tall), r=w.r*.86f;
        return (px-cx)*(px-cx)+(py-w.y)*(py-w.y)<r*r && (sheet || Math.Abs(z-w.z)<Half+.05f);
    }
    /// 看起來碰到就是碰到：2D 不比深度。
    public bool Touch(FoldSpot s,float reach)
    {
        float sx=aside?-s.z:s.x, sz=aside?s.x:s.z, dx=Math.Max(0,Math.Abs(sx-x)-Half), dy=Math.Max(0,Math.Max(y-s.y,s.y-y-Tall)), dz=flat?0:Math.Max(0,Math.Abs(sz-z)-Half);
        return dx*dx+dy*dy+dz*dz<reach*reach;
    }
    /// 帶著鑰匙走到鐵捲門前。
    public bool AtShutter { get { if(world.shutter<0) return false; var b=world.blocks[world.shutter]; return x>b.x0-.9f && x<b.x0 && y<b.y1 && (flat || z>b.z0-.3f && z<b.z1+.3f); } }
}
}
