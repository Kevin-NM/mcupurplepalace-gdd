using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level14_Garden
{
/// 玩家這一步按了什麼。season 是 -1 表示沒有換季。
internal struct GardenInput { internal Vector2 move; internal bool jump, use, lamp, restart; internal int season; }

/// 七樣要帶回櫻花樹的東西：四片花瓣和三枝花蕊。
internal sealed class Treasure
{
    internal enum State { Hidden, Waiting, Held, Flying, Set }
    internal readonly int id; internal readonly V home, slot; internal State state=State.Waiting; internal float clock; internal bool Got => state>State.Waiting;
    internal Treasure(int id,V home,V slot) { this.id=id; this.home=home; this.slot=slot; }
}

internal enum Zone { Home, Valley, Grove, Peak, Chase, Finale }
internal enum Prompt { None, Offer, Plant, Lantern, Bolt, BoltShut }

/// 明園的全部規則，固定每秒 120 步。沒有生命數，也沒有倒數。
internal sealed class GardenSim
{
    internal const float Step=1f/120, Cooldown=.95f, LampRadius=3.4f; internal const int Presses=8;
    /// 自由模式的調整：換季間隔、燈籠半徑、紫霧快慢；calm 是被抱住也不退回去。
    internal float cool=Cooldown, glow=LampRadius, haste=1; internal bool calm;
    internal static readonly V Tree=new(-5.2f,0,-7);
    /// 押花只在自己的季節露面。
    internal static readonly int[] PressSeason={1,2,3,0,3,0,1,2};
    internal readonly SeasonClock clock=new(); internal readonly GardenGround ground; internal readonly GardenWalker who;
    internal int season=3, queued=-1, turns, falls, resets, caught; internal float wait, time;
    internal readonly Sprouts cliff, tower, crag, span, ridge; internal readonly Raft[] rafts=new Raft[2]; internal readonly Scale scale;
    internal readonly Thaw dam, tank; internal readonly Hatch mill, bolt, stone, slit, back; internal readonly Hatch[] gates=new Hatch[4]; internal float wheel; internal bool milled, running, bolted=true;
    internal readonly Drift heapV, heapP; internal readonly Catapult fling; internal readonly Plot plot, bed; internal readonly Snowman snowman; internal readonly Pad[] frogs=new Pad[2]; internal readonly V plate;
    internal readonly Treasure[] items=new Treasure[7]; internal readonly bool[] press=new bool[Presses]; internal readonly V[] pressAt=new V[Presses]; internal int offered;
    internal bool owned, placed; internal readonly V houseAt, lanternAt; readonly float houseR; float lampGoal;
    internal readonly Block veil, leafwall; internal bool swept; internal readonly PurpleFog fog;
    internal Zone zone=Zone.Home; internal Prompt prompt; internal bool finished; readonly V[] safes=new V[4];
    /// 發生了什麼，畫面與聲音各自去接。
    internal Action<string,V> Cue=(_,_)=>{};

    internal GardenSim(GardenLayout map,GardenWilds wild)
    {
        ground=new GardenGround(map,wild,clock); var g=ground; who=new GardenWalker(g);
        cliff=new Sprouts(g,"stepA",0); tower=new Sprouts(g,"stepB",0); crag=new Sprouts(g,"stepC",0); ridge=new Sprouts(g,"stepD",0); span=new Sprouts(g,"span",1);
        for(int i=0;i<2;i++) rafts[i]=new Raft(g,g.Spot("leaf"+i)); scale=new Scale(g);
        string[] names={"west","east","north","back"}; for(int i=0;i<4;i++) gates[i]=new Hatch(g,g.Spot("gate_"+names[i]),i<2,"gate "+names[i]){up=.45f,down=.8f};
        dam=new Thaw(g.Spot("dam").At); tank=new Thaw(g.Spot("tank").At); mill=new Hatch(g,g.Spot("milldoor"),false,"mill door"); bolt=new Hatch(g,g.Spot("bolt"),true,"bolt"); stone=new Hatch(g,g.Spot("stone"),false,"stone gate"); slit=new Hatch(g,g.Spot("slit"),false,"slit"); back=new Hatch(g,g.Spot("backslit"),true,"back slit");
        heapV=new Drift(g,g.Spot("heapV"),2.2f,-Mathf.PI/2); heapP=new Drift(g,g.Spot("heapP"),2.4f,0); fling=new Catapult(g); plot=new Plot(g.Spot("plot").At); bed=new Plot(g.Spot("bed").At); plate=g.Spot("plate").At; snowman=new Snowman(g.Spot("snowman").At,plate);
        for(int i=0;i<2;i++) { var a=g.Spot("frog"+i); frogs[i]=new Pad{name="frog",x=a.x,z=a.z,r=a.r,top=a.y,bounce=9.2f}; g.pads.Add(frogs[i]); }
        for(int i=0;i<4;i++) { items[i]=new Treasure(i,g.Spot("petal"+i).At,g.Spot("slot"+i).At+V.up*.26f); safes[i]=g.Spot("safe"+i).At; }
        for(int i=0;i<3;i++) items[4+i]=new Treasure(4+i,g.Spot("stamen"+i).At,Tree+new V(Mathf.Sin(i*2.094f)*.8f,3.1f+.35f*i,-Mathf.Cos(i*2.094f)*.8f)); items[5].state=Treasure.State.Hidden;
        for(int i=0;i<Presses;i++) pressAt[i]=g.Spot("press"+i).At;
        var h=g.Spot("house"); houseAt=h.At; houseR=h.r; lanternAt=g.Spot("lantern").At; clock.lamp.at=houseAt; clock.lamp.r=lampGoal=houseR; clock.lamp.season=0;
        var v=g.Spot("veil"); veil=new Block{name="veil",kind=0,x=v.x,z=v.z,hx=v.r,hz=v.a,y0=0,y1=16}; g.blocks.Add(veil); var l=g.Spot("leafwall"); leafwall=new Block{name="leafwall",kind=0,x=l.x,z=l.z,hx=l.a,hz=l.r,y0=0,y1=9}; g.blocks.Add(leafwall);
        who.doors.AddRange(new[]{scale.door,mill,bolt,stone,slit,back}); who.doors.AddRange(gates); fog=new PurpleFog(this);
        who.Splashed=()=>{ falls++; Cue("splash",who.pos); }; who.Returned=()=>Cue("back",who.pos); who.Bounced=()=>Cue("boing",who.pos); who.Jumped=()=>Cue("jump",who.pos); who.Landed=_=>Cue("land",who.pos); who.Stepped=_=>Cue("step",who.pos);
        who.Place(new V(0,0,-14.5f),0);
    }

    // ---------------------------------------------------------------- 數一數
    internal int Set(int from,int to) { int n=0; for(int i=from;i<to;i++) if(items[i].state==Treasure.State.Set) n++; return n; }
    internal int Petals => Set(0,4); internal int Stamens => Set(4,7); internal int Placed => Petals+Stamens;
    internal int Held { get { int n=0; foreach(var t in items) if(t.state==Treasure.State.Held && t.id<6) n++; return n; } }
    internal int Pressed { get { int n=0; foreach(var p in press) if(p) n++; return n; } }
    internal bool AtTree => Flat(who.pos-Tree)<4.3f && who.pos.y<1;
    internal bool Solved(int gate) => gate switch{0=>Petals>=1,1=>Petals>=2,2=>Petals>=4 && Set(4,6)>=2,_=>zone>=Zone.Chase};
    internal static float Flat(V d) => Mathf.Sqrt(d.x*d.x+d.z*d.z);
    internal bool Inside(float x0,float x1,float z0,float z1) => who.pos.x>x0 && who.pos.x<x1 && who.pos.z>z0 && who.pos.z<z1;

    // ---------------------------------------------------------------- 換季：冷卻中按的最後一個季節會記住
    internal void Ask(int s)
    {
        if(s==season) { queued=-1; if(wait<=0) Cue("tick",who.pos); return; }
        if(wait>0) { queued=s; return; }
        season=s; queued=-1; wait=cool; turns++; clock.Begin(s,who.pos+V.up*.5f); fog.Turned(s); Cue("turn",who.pos);
    }

    // ---------------------------------------------------------------- 季節燈籠
    void Lamp()
    {
        if(!owned) return;
        if(placed) { placed=false; lampGoal=0; Cue("recall",clock.lamp.at); return; }
        if(!who.grounded || who.sink>0 || who.Flying) return;
        V ahead=who.pos+new V(Mathf.Sin(who.yaw*Mathf.Deg2Rad),0,Mathf.Cos(who.yaw*Mathf.Deg2Rad))*1.1f; ground.Under(ahead,who.pos.y+.5f,out float top,out _,out _); bool clear=Mathf.Abs(top-who.pos.y)<.5f && (ground.Push(ahead,top,.3f)-ahead).sqrMagnitude<1e-4f;
        int s=clock.At(who.pos+V.up*.3f); clock.lamp.at=clear?new V(ahead.x,top,ahead.z):who.pos; clock.lamp.season=s==SeasonClock.All?season:s; clock.lamp.r=.1f; lampGoal=glow; placed=true; Cue("lamp",clock.lamp.at);
    }

    // ---------------------------------------------------------------- 互動
    Prompt Look()
    {
        if(who.sink>0 || who.Flying) return Prompt.None; var p=who.pos;
        if(Held>0 && AtTree) return Prompt.Offer;
        if(!owned && (p-new V(lanternAt.x,0,lanternAt.z)).magnitude<1.9f) return Prompt.Lantern;
        if(plot.stage==Plot.Empty && (p-plot.at).magnitude<2.1f || zone==Zone.Finale && fog.stage==2 && bed.stage==Plot.Empty && (p-bed.at).magnitude<2.1f) return Prompt.Plant;
        if(bolted && Flat(p-bolt.At)<1.9f && p.y<1) return p.x>bolt.At.x?Prompt.Bolt:Prompt.BoltShut;
        return Prompt.None;
    }
    void Use()
    {
        switch(prompt)
        {
            case Prompt.Offer: float t=0; foreach(var i in items) if(i.state==Treasure.State.Held && i.id<6) { i.state=Treasure.State.Flying; i.clock=-t; t+=.28f; Cue("offer",who.pos); } break;
            case Prompt.Lantern: owned=true; lampGoal=0; Cue("lantern",lanternAt); break;
            case Prompt.Plant: var b=zone==Zone.Finale?bed:plot; b.Plant(); Cue("plant",b.at); break;
            case Prompt.Bolt: bolted=false; bolt.goal=1; Cue("bolt",bolt.At); break;
            case Prompt.BoltShut: Cue("locked",bolt.At); break;
        }
    }

    // ---------------------------------------------------------------- 只重來目前這一段
    internal void Restart()
    {
        resets++; if(owned && placed) { placed=false; lampGoal=0; }
        switch(zone)
        {
            case Zone.Valley: if(!milled) { mill.Snap(0); wheel=0; } dam.Clear(); heapV.Clear(); Go("home1",-90); break;
            case Zone.Grove: if(plot.stage<Plot.Ripe) plot.stage=Plot.Empty; if(who.pos.x>bolt.At.x) Go("flung",90); else Go("home2",90); break;
            case Zone.Peak: heapP.Clear(); tank.Clear(); running=false; slit.Snap(0); snowman.Reset(); Go("home3",0); break;
            case Zone.Chase: fog.Again(); break;
            case Zone.Finale: fog.Retry(); Go("home0",-40); break;
            default: Go("home0",-40); break;
        }
        Cue("restart",who.pos);
    }
    internal void Recall() { if(!placed) return; placed=false; lampGoal=0; }
    void Go(string spot,float yaw) => who.Place(ground.Spot(spot).At,yaw);
    internal V Safe(int i) => safes[i];

    // ---------------------------------------------------------------- 一步
    internal void Tick(GardenInput k)
    {
        const float dt=Step; if(finished) return; time+=dt; wait-=dt; if(k.season>=0) Ask(k.season); if(queued>=0 && wait<=0) Ask(queued);
        if(k.restart) Restart(); if(k.lamp) Lamp();
        clock.Tick(dt); clock.lamp.r=Mathf.MoveTowards(clock.lamp.r,lampGoal,dt*(lampGoal>clock.lamp.r?11:16));
        foreach(var s in new[]{cliff,tower,crag,span,ridge}) s.Tick(dt,clock,ground); foreach(var r in rafts) { r.Tick(dt,clock,ground); if(r.lifted) Cue("lift",r.at); }
        if(scale.Tick(dt,clock,who)) Cue("gust",scale.at);
        for(int i=0;i<4;i++) { bool open=Solved(i) && (i==3 || zone<Zone.Chase); if(open && gates[i].goal<1) Cue("gate"+i,gates[i].At); gates[i].goal=open?1:0; gates[i].Tick(dt,who.pos); }
        Works(dt); foreach(var f in frogs) f.live=clock.At(new V(f.x,f.top,f.z))==SeasonClock.Summer;
        who.Tick(dt,k.move,k.jump);
        Gather(dt); prompt=Look(); if(k.use) Use(); fog.Tick(dt); Where();
    }

    void Works(float dt)
    {
        // 溪谷：大水推水車，水車把磨坊的門捲上去；轉不夠會慢慢滑回來
        // 只有人在那一區，水才會動：不會在別處換季時偷偷做完
        if(zone==Zone.Valley) dam.Tick(dt,clock); else dam.Clear(); if(zone!=Zone.Valley) dam.rush=0; if(zone==Zone.Valley && dam.burst) Cue(dam.strong?"flood":"trickle",dam.at);
        if(!milled) { mill.up=dam.rush/3.4f; mill.goal=dam.rush>.05f?1:0; mill.down=.3f; if(mill.open>=1) { milled=true; Cue("milled",mill.At); } } mill.Tick(dt,who.pos); wheel+=dt*(dam.rush*3.4f+(clock.At(dam.at)==SeasonClock.Winter?0:.12f));
        if(zone!=Zone.Valley) heapV.Clear(); else if(heapV.Tick(dt,clock,who)) Cue("drift",heapV.At); if(zone!=Zone.Peak) heapP.Clear(); else if(heapP.Tick(dt,clock,who)) Cue("drift",heapP.At);
        // 竹林與溫室
        fling.Tick(dt,clock,ground,who); if(fling.shot) Cue("fling",who.pos); bolt.Tick(dt,who.pos);
        foreach(var p in new[]{plot,bed}) { p.Tick(dt,clock); if(p.grew) Cue(p.stage==Plot.Ripe?"ripe":"grow",p.at); if(p.withered) Cue("wither",p.at); }
        if(plot.stage==Plot.Ripe && plot.t>2.2f) { plot.stage=Plot.Open; items[5].state=Treasure.State.Waiting; Cue("crack",plot.at); }
        // 山頂
        if(zone==Zone.Peak) snowman.Tick(dt,clock,ground,who.pos); else snowman.Reset(); bool foot=who.grounded && Flat(who.pos-plate)<.9f && Mathf.Abs(who.pos.y-plate.y)<.3f, inside=Inside(-4,24,44.3f,46.4f) && Mathf.Abs(who.pos.x-stone.At.x)<1.6f && who.pos.y<3; bool heavy=snowman.onPlate || foot; if(heavy && stone.goal<1) Cue("plate",plate); stone.goal=heavy || inside?1:0; stone.Tick(dt,who.pos);
        if(zone==Zone.Peak) tank.Tick(dt,clock); else { tank.Clear(); running=false; } if(zone==Zone.Peak && tank.burst) { Cue(tank.strong?"flood":"trickle",tank.at); if(tank.strong) running=true; } if(clock.At(tank.at)==SeasonClock.Winter) running=false;
        bool dome=running && zone!=Zone.Chase; if(dome && slit.goal<1) Cue("dome",slit.At); slit.goal=dome?1:0; slit.Tick(dt,who.pos); back.goal=zone==Zone.Chase && fog.awake>1.2f || zone==Zone.Finale?1:0; back.Tick(dt,who.pos);
        // 後山：擋路的落葉，秋風一來就散
        if(!swept && zone==Zone.Chase && clock.At(new V(leafwall.x,6,leafwall.z))==SeasonClock.Autumn && Mathf.Abs(who.pos.x-leafwall.x)<9) { swept=true; leafwall.off=true; Cue("gust",new V(leafwall.x,5.2f,leafwall.z)); }
    }

    void Gather(float dt)
    {
        foreach(var i in items)
        {
            if(i.state==Treasure.State.Waiting && who.sink<=0) { var d=i.home-who.pos; if(d.x*d.x+d.z*d.z<1.05f && Mathf.Abs(d.y-1)<1.1f) { i.state=Treasure.State.Held; i.clock=0; Cue("got"+i.id,i.home); if(i.id==6) { zone=Zone.Chase; fog.Wake(); } } }
            else { i.clock+=dt; if(i.state==Treasure.State.Flying && i.clock>=.8f) { i.state=Treasure.State.Set; Cue("set"+i.id,i.slot); } }
        }
        for(int i=0;i<Presses;i++) if(!press[i] && clock.At(pressAt[i])==PressSeason[i]) { var d=pressAt[i]-who.pos; if(d.x*d.x+d.z*d.z<1.2f && Mathf.Abs(d.y-1)<1.2f) { press[i]=true; Cue("press"+i,pressAt[i]); } }
    }

    void Where()
    {
        if(zone>=Zone.Chase) return; var p=who.pos;
        var z=p.x<-21?Zone.Valley:p.x>21 && p.z<12?Zone.Grove:p.z>21?Zone.Peak:Zone.Home; if(z!=zone) { zone=z; Cue("enter"+(int)z,p); }
    }

    // ---------------------------------------------------------------- 同一次遊戲離開再進來
    internal sealed class Memory { internal readonly Treasure.State[] items=new Treasure.State[7]; internal readonly bool[] press=new bool[Presses]; internal bool blown,milled,bolted,owned,swept; internal int plot,season,stage; internal Zone zone; internal int safe; }
    internal Memory Save()
    {
        var m=new Memory{blown=scale.blown,milled=milled,bolted=bolted,owned=owned,swept=swept,plot=plot.stage,season=season,zone=zone,safe=fog.safe,stage=fog.stage};
        for(int i=0;i<7;i++) m.items[i]=items[i].state==Treasure.State.Flying?Treasure.State.Set:items[i].state; press.CopyTo(m.press,0); return m;
    }
    internal void Load(Memory m)
    {
        for(int i=0;i<7;i++) items[i].state=m.items[i]; m.press.CopyTo(press,0); scale.blown=ground.pitOpen=m.blown; swept=leafwall.off=m.swept; season=m.season; clock.from=clock.to=season; clock.still=true;
        if(milled=m.milled) mill.Snap(1); if(!(bolted=m.bolted)) bolt.Snap(1); if(owned=m.owned) clock.lamp.r=lampGoal=0; plot.stage=m.plot; for(int i=0;i<4;i++) if(Solved(i)) gates[i].Snap(1);
        zone=m.zone; switch(zone) { case Zone.Valley: Go("home1",-90); break; case Zone.Grove: if(bolted) Go("home2",90); else Go("flung",90); break; case Zone.Peak: Go("home3",0); break; case Zone.Chase: fog.safe=m.safe; fog.Wake(); fog.Again(); caught=0; break; case Zone.Finale: fog.stage=Mathf.Max(1,m.stage); fog.Retry(); Go("home0",-40); break; default: Go("home0",-40); break; }
    }
}
}
