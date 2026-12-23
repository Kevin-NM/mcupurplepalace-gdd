using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level14_Garden
{
// 會因季節改變的東西，只有規則沒有畫面。遊戲、自動玩家與證明程式用的是同一份。

/// 往上收的門：碰到人就停住，不會夾人。
internal sealed class Hatch
{
    internal readonly Block slab; readonly float hw, height, floor; readonly bool alongX; readonly V at;
    internal float open, goal, up=.6f, down=1.2f; internal bool moving;
    internal V At => at; internal bool Clear => open*height>1.72f;
    internal Hatch(GardenGround g,Anchor a,bool alongX,string name) : this(g,a.At,a.r,a.a>0 && !name.StartsWith("gate")?a.a:2.6f,alongX,name) {}
    internal Hatch(GardenGround g,V at,float hw,float height,bool alongX,string name)
    {
        this.at=at; this.hw=hw; this.height=height; this.alongX=alongX; floor=at.y;
        slab=new Block{name=name,kind=0,x=at.x,z=at.z,hx=alongX?.13f:hw,hz=alongX?hw:.13f,y0=floor-.02f,y1=floor+height}; g.blocks.Add(slab);
    }
    internal bool Holds(V p) => Mathf.Abs(p.y-floor)<2 && Mathf.Abs(alongX?p.z-at.z:p.x-at.x)<hw+.1f && Mathf.Abs(alongX?p.x-at.x:p.z-at.z)<.62f;
    internal void Snap(float to) { open=goal=to; Set(); }
    internal void Tick(float dt,V who)
    {
        float next=Mathf.MoveTowards(open,goal,dt*(goal>open?up:down)), stop=1.74f/height;
        if(next<open && next<stop && Holds(who)) next=Mathf.Min(open,stop);
        moving=Mathf.Abs(next-open)>1e-5f; open=next; Set();
    }
    void Set() { slab.y0=floor-.02f+open*height; slab.y1=floor+height+open*height; slab.off=open>.999f; }
}

/// 只在某一季長出來的落腳葉：春天的藤階、夏天搭過深谷的大葉。
internal sealed class Sprouts
{
    internal readonly Pad[] pads; internal readonly Bouncy[] open; internal readonly int season; internal readonly V root; internal float grow; internal readonly List<Pad> fresh=new();
    internal Sprouts(GardenGround g,string prefix,int season)
    {
        this.season=season; var list=new List<Pad>(); foreach(var a in g.spots) if(a.name.StartsWith(prefix)) { if(list.Count==0) root=a.At; list.Add(new Pad{name=a.name,x=a.x,z=a.z,r=a.r,top=a.y}); }
        pads=list.ToArray(); open=new Bouncy[pads.Length]; for(int i=0;i<open.Length;i++) open[i]=new Bouncy(); g.pads.AddRange(pads);
    }
    internal void Tick(float dt,SeasonClock clock,GardenGround g)
    {
        bool now=clock.At(root)==season; grow=Mathf.MoveTowards(grow,now?1.1f:0,dt*(now?1.7f:3.2f)); int n=pads.Length;
        for(int i=0;i<n;i++)
        {
            float k=Mathf.Max(0,open[i].Tick(grow>(i+.7f)/n?1:0,dt,190,12)); bool live=k>.5f;
            if(live && !pads[i].live) { g.sprung.Add(pads[i]); fresh.Add(pads[i]); } pads[i].live=live;
        }
    }
}

/// 載得動人的大荷葉：夏天撐高，冬天平平凍在冰裡。
internal sealed class Raft
{
    internal readonly Pad pad; internal readonly V at; internal readonly float r, high; internal float y=-.225f, speed; internal readonly Bouncy size=new(){x=1}; int was=3; internal bool lifted;
    internal Raft(GardenGround g,Anchor a) { at=new V(a.x,0,a.z); r=a.r; high=a.y; pad=new Pad{name=a.name,x=a.x,z=a.z,r=a.r,live=true}; g.pads.Add(pad); }
    internal void Tick(float dt,SeasonClock clock,GardenGround g)
    {
        int s=clock.At(new V(at.x,y,at.z)); lifted=s==1 && was!=1; was=s; float goal=s switch{1=>high,3=>-.225f,0=>-.25f,_=>.05f}, w=s==1?4.6f:7.5f;
        speed+=((goal-y)*w*w-speed*2*w)*dt; y+=speed*dt; float k=size.Tick(s switch{0=>.38f,2=>.82f,_=>1},dt,s==1?70:120,s==1?9:14);
        bool live=(s==1 || s==3) && k>.75f; if(live && !pad.live) g.sprung.Add(pad); pad.live=live; pad.top=y+.035f;
    }
}

/// 落葉堆先蓋著石碗；秋風吹開後，人站上去或積雪都能把門吊起來。
internal sealed class Scale
{
    internal readonly Pad pad; internal readonly Hatch door; readonly GardenGround g; internal readonly V at; internal bool blown, pressed; internal float load, snowed;
    internal Scale(GardenGround g)
    {
        this.g=g; var a=g.Spot("bowl"); at=new V(a.x,0,a.z); pad=new Pad{name="bowl",x=a.x,z=a.z,r=.96f,thin=false}; g.pads.Add(pad);
        door=new Hatch(g,g.Spot("door").At,g.Spot("door").r,2.02f,false,"door"){up=1.35f,down=2.4f};
    }
    internal float Drop { get { float k=load*load*(3-2*load); return Mathf.Lerp(.16f,-.33f,k); } }
    internal bool Tick(float dt,SeasonClock clock,GardenWalker who)
    {
        int s=clock.At(at); bool gust=false; var d=who.pos-at; d.y=0;
        if(!blown && s==SeasonClock.Autumn && d.magnitude<7) { blown=gust=true; g.pitOpen=true; }
        snowed=Mathf.MoveTowards(snowed,blown && s==SeasonClock.Winter?1:0,dt*(s==SeasonClock.Winter?1.25f:2.6f)); pressed=blown && who.grounded && who.on==pad; bool heavy=pressed || snowed>.6f;
        load=Mathf.MoveTowards(load,heavy?1:0,dt*(heavy?1.35f:2.4f)); door.goal=heavy?1:0; door.Tick(dt,who.pos); pad.live=blown; pad.top=Drop-.04f+.30f*snowed; return gust;
    }
}

/// 冬天把水凍成冰，春天一口氣融化。凍滿了才有大水，直接轉到夏天只會慢慢滴光。
internal sealed class Thaw
{
    internal readonly V at; internal float ice, rush; internal bool flowing, strong, burst;
    internal Thaw(V at) => this.at=at;
    internal void Tick(float dt,SeasonClock clock)
    {
        int s=clock.At(at); burst=false;
        if(s==SeasonClock.Winter) { flowing=false; ice=Mathf.Min(1,ice+dt*.45f); }
        else if(s==SeasonClock.Spring && ice>0) { if(!flowing) { flowing=true; strong=ice>.95f; burst=true; } ice=Mathf.Max(0,ice-dt*.22f); }
        else { flowing=false; ice=Mathf.Max(0,ice-dt*.6f); }
        if(ice<=0) flowing=false; rush=Mathf.MoveTowards(rush,flowing?strong?1:.3f:0,dt*2);
    }
    internal void Clear() { ice=0; flowing=false; }
}

/// 秋天的落葉堆，蓋上雪才踩得住，變成一道坡。
internal sealed class Drift
{
    internal readonly Block slope; readonly V at; internal float leaves, snow; internal bool Firm => !slope.off; internal V At => at;
    internal Drift(GardenGround g,Anchor a,float rise,float yaw) { at=a.At+V.up*.6f; slope=new Block{name=a.name,kind=3,x=a.x,z=a.z,hx=a.r,hz=a.a,y0=a.y,y1=a.y+rise,yaw=yaw,off=true}; g.blocks.Add(slope); }
    internal bool Tick(float dt,SeasonClock clock,GardenWalker who)
    {
        int s=clock.At(at); if(s==SeasonClock.Autumn) leaves=Mathf.Min(1,leaves+dt*.9f); else if(s!=SeasonClock.Winter || leaves<.9f && snow<=0) leaves=Mathf.Max(0,leaves-dt*1.5f);
        snow=s==SeasonClock.Winter && leaves>.9f?Mathf.Min(1,snow+dt*1.1f):Mathf.Max(0,snow-dt*2.4f); bool firm=snow>.8f, set=firm && slope.off; slope.off=!firm;
        if(set && who.sink<=0 && !who.Flying) { float h=GardenGround.Height(slope,who.pos); if(h>who.pos.y && h<who.pos.y+3) { who.pos.y=h; who.velocity.y=0; who.grounded=true; } }
        return set;
    }
    internal void Clear() { leaves=snow=0; slope.off=true; }
}

/// 種子：春天發芽、夏天爬藤、秋天結瓜。冬天會枯回種子，再種一輪就好。
internal sealed class Plot
{
    internal const int Empty=0, Seed=1, Sprout=2, Vine=3, Ripe=4, Open=5;
    internal readonly V at; internal int stage; internal float t; internal bool grew, withered;
    internal Plot(V at) => this.at=at;
    internal void Plant() { if(stage==Empty) { stage=Seed; t=0; } }
    internal void Tick(float dt,SeasonClock clock)
    {
        grew=withered=false; int s=clock.At(at+V.up*.2f); if(stage is Empty or Open) return;
        if(stage==Ripe) { t+=dt; return; }
        if(s==SeasonClock.Winter && stage>Seed) { stage=Seed; t=0; withered=true; return; }
        bool right=s==stage-1; t=right?t+dt:0; if(t>1.0f) { stage++; t=0; grew=true; }
    }
}

/// 冬天才站得起來的雪人。會跟著你走，站上石板就把門壓開；別的季節只剩一灘水。
internal sealed class Snowman
{
    internal readonly V home; internal V pos; internal float form, yaw, hop; internal bool onPlate, walking; readonly V plate;
    internal Snowman(V home,V plate) { this.home=pos=home; this.plate=plate; }
    internal void Tick(float dt,SeasonClock clock,GardenGround g,V who)
    {
        bool cold=clock.At(pos+V.up*.3f)==SeasonClock.Winter; form=Mathf.MoveTowards(form,cold?1:0,dt*(cold?1.1f:1.6f)); walking=false;
        if(form>.95f && who.y>pos.y-1.2f && who.y<pos.y+2 && who.z<44)
        {
            V goal=pos; float d=Flat(who-pos); if(Flat(who-plate)<4.4f && Flat(pos-plate)<11) goal=plate; else if(d<11 && d>2.2f && !onPlate) goal=who;
            var to=goal-pos; to.y=0; if(to.magnitude>.12f)
            {
                walking=true; var step=pos+to.normalized*Mathf.Min(to.magnitude,2.7f*dt); step=g.Push(step,pos.y,.1f); step.x=Mathf.Clamp(step.x,-3,23); step.z=Mathf.Clamp(step.z,29.6f,43.2f);
                if(clock.At(step+V.up*.3f)==SeasonClock.Winter) pos=step; yaw=Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg; hop+=dt;
            }
        }
        onPlate=form>.6f && Flat(pos-plate)<.7f;
    }
    internal static float Flat(V d) => Mathf.Sqrt(d.x*d.x+d.z*d.z);
    internal void Reset() { pos=home; form=0; onPlate=false; }
}

/// 雪把竹子壓彎，梢頭垂到地上像個籃子。雪一融，竹子就彈回去，連人一起。
internal sealed class Catapult
{
    internal readonly Pad pad; readonly V at, to; internal float bend=1; internal bool shot; 
    internal Catapult(GardenGround g) { var a=g.Spot("fling"); at=a.At; to=g.Spot("flung").At; pad=new Pad{name="fling",x=a.x,z=a.z,r=a.r,top=a.y,live=true}; g.pads.Add(pad); }
    internal void Tick(float dt,SeasonClock clock,GardenGround g,GardenWalker who)
    {
        shot=false; bool cold=clock.At(at)==SeasonClock.Winter; bend=Mathf.MoveTowards(bend,cold?1:0,dt*(cold?1.1f:7)); bool live=bend>.9f;
        if(!cold && pad.live) { if(who.on==pad && who.grounded) { who.Fling(to,1.55f,6.4f); shot=true; } live=false; }
        if(live && !pad.live) g.sprung.Add(pad); pad.live=live;
    }
}
}
