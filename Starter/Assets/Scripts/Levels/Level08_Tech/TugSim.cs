using System;
using System.Collections.Generic;
using V=System.Numerics.Vector3;
using M=MingChuan.Level08_Tech.TugMap;

namespace MingChuan.Level08_Tech
{
internal enum Beam { None, Seek, Hooked, Carry, Snap, Haul, Zip, Shove }
/// 可以重來的地方。R 與中途離開都回到這裡。
internal enum Save { Lab, Teach, Ram, Crane, Well, Disc, Track, Flip, Boss1, Boss2, Boss3 }
internal enum Foe { Sleep, Puff, Volley, Open, Bare, Breath, Inhale, Choke, Duel, Roar, Dead }
internal enum News
{
    Hook, Deflect, Snap, Notch, Yank, Pop, Tired, Mad, Surge, Warn, FinalReady, FinalPull, Bite, Throw, Catch, Drop, Eat, Spit, OnPad, Install, NoInstall, Fixed, Dash, Step, Land, Fall, Back,
    Bump, Slam, Crash, WallHit, Zapped, Stunned, Dizzy, Rev, Flip, Repel, PoleWarn, PoleTurn, HaulOn, CrateLand, CrateHit, Slot, CrateTaken, CraneSpot, CraneDrop, SliderSet, GateOpen, GateShut, SledGo, SledDock, Shake, BridgeDown, BridgeSlam, ZipOn, ZipLand,
    FerryOn, FerryOff, CartGo, CartDock, CartHit, CartHelp, Save, BeamOn, FoePuff, FoeShot, BallHit, BallBlock, PlateOff, Breath, Inhale, Choke, Roar, Gather, Latch, Hatch, Won, Arrive
}
internal struct Told { internal News what; internal V at; internal int id, extra; }
/// 一步的輸入。look 是這一步的視角轉動（度），press／space／flip／again 只在按下那一步是 true。
internal struct Pad { internal float x, y, lookX, lookY; internal bool hold, press, space, flip, again; }

/// 地上、手上、空中的電池。
internal sealed class TugItem
{
    internal const int Held=0, Flying=1, Loose=2, OnPad=3, Gone=4;
    internal bool good, toGulp; internal int state, id; internal V pos, a, b, ctl, vel; internal float time, dur; internal TugBot target;
}

/// 《電磁拔河》的全部規則，純 C#，每秒固定 120 步。畫面、證明程式、自動玩家用同一份。
internal sealed class TugSim
{
    internal const float Dt=1/120f;
    const float K=9, C=2.2f, PlayerForce=16, PlayerDrag=6, BotDrag=3.5f, Low=9, Red=19, Walk=4.6f;

    internal readonly TugBot[] bots=new TugBot[5]; internal readonly TugBot core;
    internal readonly List<TugItem> items=new(); internal readonly List<TugCrate> crates=new(); internal readonly List<TugBall> balls=new(); internal readonly List<Told> news=new();
    internal readonly TugSlider[] sliders; internal readonly bool[] open=new bool[9]; internal readonly TugCart[] carts=new TugCart[5];
    /// 自由模式的調整：拉力、磁力線耐力、腳步；calm 是線不會斷、撞到不會飛。
    internal float might=1, tough=1, brisk=1; internal bool calm;
    /// 觸控的放寬：準星吸得到多遠、接上之後視線跟得多緊。電腦版都是 1。
    internal float grasp=1, steady=1;
    readonly Random dice;

    internal V pos, vel, input; internal float fall, yaw, pitch, dash, dashCool, knock, age, saveAge, slow=1, slowFor; internal bool air, control;
    internal int pole; internal bool canFlip;
    // 磁束
    internal Beam beam; internal V end; internal TugBot hooked; internal TugItem held; internal TugCrate hauled; internal float rest, tension, strain, teff, yankCool, yankSpike, latch, pick, seekAge, wrong, brace;
    internal bool needRelease, finalYank, hot, blocked, looking; internal TugSlider slid; internal TugCart carted; internal int plated=-1, ring=-1, moored=-1; internal bool bridged, shoving;
    // 線圈井
    internal float bridge, zip, zipLong; internal bool bridgeDown, sledDocked, riding; internal float sled=M.SledFrom, sledV; internal V zipFrom, zipTo; internal float ferry=-1; internal int safe=M.EntryPlat;
    // 跑道
    internal int wave; float waveWait;
    // 巨核
    internal int phase=-1; internal Foe foe; internal float foeTime, coreSway; internal readonly float[] plate=new float[2]; internal int shots, breaths; internal float suck;
    internal Save save; internal float scene=-1; internal bool won, gathered;
    // 給統計與提示用
    internal int snaps, hits, bites, falls, bumps, wrongs; internal int nextId;

    internal TugSim(int seed=1)
    {
        dice=new Random(seed);
        for(int i=0;i<5;i++) bots[i]=new TugBot(this,(Kind)i);
        core=new TugBot(this,Kind.Core);
        // 兩個都漆藍色：第一個要拉過來，第二個要推出去，差別只有箭頭的方向。
        sliders=new[]{ new TugSlider{from=new(-11.75f,1.15f,4.45f),dir=V.UnitX,length=1.15f,pole=1,gate=(int)Gate.Teach1}, new TugSlider{from=new(-13.35f,1.15f,6.55f),dir=-V.UnitX,length=1.2f,pole=1,gate=(int)Gate.Teach2} };
        for(int i=0;i<5;i++) carts[i]=new TugCart();
        Restart(Save.Lab);
    }

    internal float Rnd() => (float)dice.NextDouble();
    internal float Rnd(float a,float b) => a+(b-a)*(float)dice.NextDouble();
    internal static float Slide(float v,float to,float d) => MathF.Abs(to-v)<=d?to:v+MathF.Sign(to-v)*d;
    internal static float Wrap(float a) { a%=360; return a>180?a-360:a<-180?a+360:a; }
    internal static float Toward(float a,float b,float d) { float e=Wrap(b-a); return MathF.Abs(e)<=d?b:a+MathF.Sign(e)*d; }
    internal static float Smooth(float t) { t=Math.Clamp(t,0,1); return t*t*(3-2*t); }
    internal static V MoveTo(V v,V to,float d) { var e=to-v; float l=e.Length(); return l<=d||l<1e-6f?to:v+e/l*d; }
    internal void Tell(News n,V at,int id=0,int extra=0) => news.Add(new Told{what=n,at=at,id=id,extra=extra});
    internal V EyeAt => pos+new V(0,M.Eye,0);
    internal V Fwd => M.Look(yaw,pitch);
    internal Room Here => pos.X>-9.6f?Room.Lab:pos.X>-17.2f&&pos.Z<8.4f?Room.Hall:pos.X>-38.4f?(pos.Z>8.45f?Room.Track:Room.Store):Room.Well;
    internal Room Stage => save switch { Save.Teach => Room.Hall, Save.Ram or Save.Crane => Room.Store, Save.Well or Save.Disc => Room.Well, Save.Track or Save.Flip => Room.Track, _ => Room.Lab };
    internal bool Fixed(Kind k) => bots[(int)k].mode is Mode.Fixed or Mode.Gather;
    internal bool Teaming => phase==2 && !won;
    internal float RailBase => Stage==Room.Well?3.0f:0;
    internal float RailTop => Stage==Room.Well?7.2f:Stage==Room.Lab?5.0f:M.RailHigh;
    internal bool CraneLow => Stage==Room.Well && save==Save.Disc && Fixed(Kind.Spin) && ferry<0;
    internal bool FerryReady => CraneLow && saveAge>.1f && ferryWait<=0; float ferryWait=1.5f;
    /// 吊吊夾子上的磁環，人就掛在它下面。
    internal V Hanger => bots[3].pos-new V(0,.9f,0);

    // ---------------------------------------------------------------- 開始與重來
    /// 回到某個存檔點。已經修好的機器人都留著。
    internal void Restart(Save s)
    {
        Let(false); items.Clear(); balls.Clear(); held=null; hauled=null; needRelease=true; beam=Beam.None; ring=moored=plated=-1; slid=null; carted=null; bridged=shoving=false;
        save=s; saveAge=0; slow=1; slowFor=0; strain=tension=0; yankSpike=0; finalYank=false; knock=dash=fall=0; air=false; vel=V.Zero; wrong=0; scene=-1; gathered=false; won=false; phase=-1; foe=Foe.Sleep; suck=0; ferry=-1; ferryWait=1.5f; wave=0; waveWait=0; core.progress=0; core.notch=0;
        canFlip=s>Save.Lab; if(!canFlip) pole=0;
        open[0]=s>Save.Lab; open[1]=open[2]=s>Save.Teach; open[3]=s>Save.Crane; open[4]=s>Save.Track; open[5]=false; open[6]=s<=Save.Teach; open[7]=s==Save.Crane; open[8]=false;
        for(int i=0;i<2;i++) { sliders[i].t=s>Save.Teach?1:0; sliders[i].v=0; sliders[i].set=s>Save.Teach; }
        bridge=s>Save.Well?1:0; bridgeDown=sledDocked=s>Save.Well; sled=s>Save.Well?M.SledTo:M.SledFrom; sledV=0; riding=false; loops=0;
        // 每台機器人：已經修好、正要面對、或還沒出場
        Ready(Kind.Push,s>Save.Lab,s==Save.Lab,new(0,0,11),180); Ready(Kind.Ram,s>Save.Ram,s==Save.Ram,new(-31.5f,0,2.5f),90); Ready(Kind.Crane,s>Save.Crane,s is Save.Crane or Save.Ram,new(-26,M.RailHigh,M.RailZ),0);
        Ready(Kind.Spin,s>Save.Disc,s is Save.Disc or Save.Well,new(-46.5f,3,7.4f),180); Ready(Kind.Flip,s>Save.Flip,s==Save.Flip,new(-14.5f,0,11.6f),-90);
        if(s==Save.Ram) bots[3].Set(Mode.Parked);
        Stand();
        crates.Clear();
        if(Stage==Room.Store) { Crate(new(-22.4f,0,2.2f),0); Crate(new(-25.6f,0,-3.0f),1); Crate(new(-29.0f,0,4.2f),0); for(int i=0;i<3;i++) { var c=Crate(new(M.BeltWest+2+i*4.6f,M.BeltTop,M.BeltZ),i%2); c.belt=true; } }
        if(s>=Save.Well) { var c=Crate(M.Slot,0); c.slotted=true; }
        for(int i=0;i<5;i++) { var c=carts[i]; c.live=c.docked=c.helper=false; c.v=0; c.x=M.CartDock; }
        if(s>Save.Track) for(int i=0;i<3;i++) { carts[i].lane=i; carts[i].z=M.Lanes[i]; carts[i].docked=true; carts[i].live=true; }
        switch(s)
        {
            case Save.Lab: Stand(new(0,0,1.4f),0,-8); break;
            case Save.Teach: Stand(new(-8.0f,0,5.5f),-90,2); break;
            case Save.Ram: case Save.Crane: Stand(new(-18.3f,0,5.4f),-100,4); break;
            case Save.Well: safe=M.EntryPlat; Stand(new(-39.6f,1.1f,-4.2f),-90,-2); break;
            case Save.Disc: safe=M.DiscPlat; Stand(new(-48.6f,3,6),90,4); break;
            case Save.Track: Stand(new(-37.0f,0,11.6f),90,2); break;
            case Save.Flip: Stand(new(-23.0f,0,11.6f),90,2); break;
            default: Stand(new(0,0,s==Save.Boss1?8.4f:7.0f),0,0); Arena(s-Save.Boss1); break;
        }
    }
    void Stand(V p,float facing,float tilt) { pos=p; yaw=facing; pitch=tilt; }
    void Ready(Kind k,bool done,bool now,V at,float facing)
    {
        var b=bots[(int)k]; b.prey=null; b.pole=1; b.poleTime=3.4f; b.lift=0; b.spin=0; b.dwell=0; b.bump=false;
        b.room=k switch{Kind.Push=>Room.Lab,Kind.Ram or Kind.Crane=>Room.Store,Kind.Spin=>Room.Well,_=>Room.Track};
        b.Plug(done); b.Place(at,facing); b.Set(done?Mode.Fixed:now?Mode.Roam:Mode.Parked); b.act=Act.Run;
    }
    /// 修好的機器人在每一段站哪裡幫忙。
    void Stand()
    {
        void At(Kind k,Room r,V p,float facing) { var b=bots[(int)k]; if(!Fixed(k)) return; b.room=r; b.Place(p,facing); }
        var here=Stage;
        if(here==Room.Hall) At(Kind.Push,Room.Lab,new(-6.2f,0,5.5f),-90);
        else if(here==Room.Store) { At(Kind.Push,Room.Store,new(-18.6f,0,-1.6f),-90); At(Kind.Ram,Room.Store,new(-21.0f,0,-4.4f),-90); }
        else if(here==Room.Well) { At(Kind.Push,Room.Store,new(-35.4f,1.1f,0),-90); At(Kind.Ram,Room.Store,new(-31,0,0),-90); At(Kind.Crane,Room.Well,new(-41.6f,5,5.4f),-90); }
        else if(here==Room.Track) { At(Kind.Push,Room.Track,new(-11.0f,0,13.6f),-90); At(Kind.Ram,Room.Track,new(-11.2f,0,9.7f),-90); At(Kind.Spin,Room.Track,new(-27.6f,0,11.6f),-90); At(Kind.Crane,Room.Well,new(-40.9f,6,9.4f),-90); }
        else
        {
            float[] x={-6.4f,5.9f,-5.9f,0,6.2f}, z={9.0f,11.9f,11.6f,4.4f,8.6f}; if(save==Save.Boss3) { x=new[]{-2.6f,-4.6f,2.6f,0,4.6f}; z=new[]{6.8f,7.6f,6.8f,5.4f,7.6f}; }
            if(save>=Save.Boss1) for(int i=0;i<5;i++) At((Kind)i,Room.Lab,new(x[i],i==3?5:0,z[i]),0);
        }
    }
    TugCrate Crate(V p,int side) { var c=new TugCrate{pos=p,pole=side,id=nextId++,room=p.X>-9?Room.Lab:Room.Store}; crates.Add(c); return c; }
    void Reach(Save s) { if(s<=save) return; save=s; saveAge=0; Tell(News.Save,pos,(int)s); }

    // ---------------------------------------------------------------- 一步
    internal void Tick(in Pad pad)
    {
        float dt=Dt; age+=dt; saveAge+=dt; if(slowFor>0 && (slowFor-=dt/slow)<=0 && !finalYank) slow=1;
        if(won) return;
        if(pad.again && scene<0) { Restart(save); return; }
        if(!pad.hold) needRelease=false;
        control=scene<0 && ferry<0 && zip<=0; bool turn=scene<0;
        if(turn && knock<=0) { yaw=Wrap(yaw+pad.lookX); pitch=Math.Clamp(pitch+pad.lookY,-70,70); }
        input=V.Zero; if(control && knock<=0) { var d=new V(pad.x,0,pad.y); float l=d.Length(); if(l>1) d/=l; input=M.Turn(yaw,d); }
        if(pad.flip && canFlip && scene<0) { pole=1-pole; Tell(News.Flip,pos,pole); }
        yankCool-=dt; dashCool-=dt; pick-=dt;
        if(scene<0) Fire(pad,dt); else if(beam!=Beam.None) { Drop(); beam=Beam.None; }
        Move(dt); Machines(dt); Robots(dt); Crates(dt); Items(dt); Pull(dt); Progress(dt); if(phase>=0) Fight(dt);
    }

    // ---------------------------------------------------------------- 磁束：瞄準、接上、放開
    void Drop() { Let(false); hauled=null; slid=null; carted=null; plated=ring=moored=-1; bridged=shoving=false; }
    void Fire(in Pad pad,float dt)
    {
        if(zip>0) { if(!pad.hold && ferry<0) Unzip(); return; }
        if(ferry>=0) { beam=Beam.Zip; end=Hanger; return; }
        if(hooked!=null) { if(!pad.hold) { Let(true); return; } Tug(dt,pad.space); return; }
        if(pad.space && dashCool<=0 && !air && moored<0)
        {
            var d=input.LengthSquared()>.01f?V.Normalize(input):M.Turn(yaw,V.UnitZ);
            vel=d*10.5f; dash=.17f; dashCool=.75f; Tell(News.Dash,pos);
        }
        if(held!=null) { beam=Beam.Carry; end=held.pos; if(pad.press && !needRelease && held.state==TugItem.Held) Throw(); return; }
        if(!pad.hold || needRelease) { Drop(); beam=Beam.None; latch=0; return; }
        if(hauled!=null) { Haul(dt); return; }
        if(slid!=null) { Slider(dt); return; }
        if(carted!=null) { Cart(dt); return; }
        if(plated>=0) { Plate(dt); return; }
        if(bridged) { Draw(dt); return; }
        if(shoving) { Ride(dt); return; }
        if(moored>=0) { Moor(dt); return; }
        if(beam!=Beam.Seek) seekAge=0;
        if(seekAge<.05f && (seekAge+=dt)>=.05f) Tell(News.BeamOn,pos);
        beam=Beam.Seek; Seek(dt);
    }

    internal bool Near(V p,float range,float radius,out float miss)
    {
        var d=p-EyeAt; float along=V.Dot(d,Fwd); miss=(d-Fwd*along).Length();
        return along>.5f && along<range && miss<(radius+along*.03f)*grasp;
    }
    /// 準星附近最近的東西。畫面用同一個函式決定要標示哪一個。
    internal bool Aim(out object what,out V at)
    {
        float best=9; object got=null; V where=default;
        void Try(object o,V p,float range,float radius) { if(!Near(p,range,radius,out float miss)) return; float score=miss/radius; if(score<best) { best=score; got=o; where=p; } }
        foreach(var b in bots) if(b.cellIn && b.infected && b.mode!=Mode.Parked && b.room==Here && !M.Blocked(pos,b.pos,Here)) Try(b,b.Grip,9.5f,.62f);
        if(foe is Foe.Bare or Foe.Choke or Foe.Duel) Try(core,core.Grip,13,1.0f);
        foreach(var i in items) if(i.state is TugItem.Loose or TugItem.OnPad) Try(i,i.pos+new V(0,.15f,0),9,.55f);
        if(got==null || got is TugBot { kind: Kind.Core })
        {
            foreach(var c in crates) if(!c.gone && !c.carried && !c.slotted && c.room==Here && !Atop(c)) Try(c,c.pos+new V(0,.35f,0),10,.75f);
            foreach(var s in sliders) if(!s.set && Here==Room.Hall && (s==sliders[0] || open[1])) Try(s,s.At,8,.8f);
            if(Here==Room.Track) foreach(var c in carts) if(c.live && !c.docked && !c.helper) Try(c,c.At,16,.95f);
            if(phase==0 && foe==Foe.Open) for(int i=0;i<2;i++) if(plate[i]<1) Try(boxed[i],PlateAt(i),13,.75f);
            if(Here==Room.Well)
            {
                if(!bridgeDown) Try("bridge",BridgeTip,10,1.1f);
                if(save==Save.Well) for(int i=0;i<2;i++) { var to=pos-M.Rings[i].at; if(V.Dot(M.Rings[i].face,M.Level(to))>.35f) Try(rings[i],M.Rings[i].at,13,.95f); }
                if(riding && !sledDocked) Try("sled",M.SledPlate,14,1.1f);
                if(FerryReady) Try("ferry",Hanger,12,1.2f);
            }
            if(foe is Foe.Breath or Foe.Inhale) for(int i=0;i<4;i++) if(!M.Blocked(pos,M.Pillars[i],Room.Lab,i)) Try(posts[i],PillarAt(i),11,.95f);
        }
        what=got; at=where; return got!=null;
    }
    static readonly object[] boxed={0,1}, rings={M.Rings[0],M.Rings[1]}, posts={M.Pillars[0],M.Pillars[1],M.Pillars[2],M.Pillars[3]};
    internal V PlateAt(int i) => new(i==0?-.62f:.62f,1.92f,16.15f);
    internal static int PlatePole(int i) => i==0?1:0;
    internal V PillarAt(int i) => M.Pillars[i]+new V(0,2.0f,0);
    /// 左右兩排柱子的極性相反，每吸一口氣就對調。
    internal int PillarPole(int i) => (i+breaths)&1;
    internal V BridgeTip { get { float a=(1-bridge)*MathF.PI/2, l=M.BridgeLong*.86f; return M.Hinge+new V(l*MathF.Cos(a),l*MathF.Sin(a),0); } }
    bool Atop(TugCrate c) => MathF.Abs(pos.X-c.pos.X)<M.CrateHalf+.05f && MathF.Abs(pos.Z-c.pos.Z)<M.CrateHalf+.05f && pos.Y>c.pos.Y+.3f;

    void Seek(float dt)
    {
        if(!Aim(out var what,out var at)) { latch=0; return; }
        if(what is TugItem it) { end=it.pos; latch+=dt; if(latch>.22f) { Fly(it,null,false); latch=0; needRelease=true; } return; }
        latch=0; end=at;
        switch(what)
        {
            case TugBot b:
                int why=Refuse(b);
                if(why!=0) { if(pick<=0) { pick=.35f; Tell(why==9?News.Repel:News.Deflect,at,why); if(why==9) { wrongs++; if(b.kind==Kind.Flip) b.vel+=M.Level(b.pos-pos)*3.2f; needRelease=true; } } return; }
                Hook(b); break;
            case TugCrate c: hauled=c; Tell(News.HaulOn,at,c.pole==pole?1:0); break;
            case TugSlider s: slid=s; Tell(News.HaulOn,at,s.pole==pole?1:0); break;
            case TugCart c: carted=c; Tell(News.HaulOn,at,c.pole==pole?1:0); break;
            case int i: plated=i; Tell(News.HaulOn,at,PlatePole(i)==pole?1:0); break;
            case string s when s=="bridge": bridged=true; Tell(News.HaulOn,at,pole==BridgePole?1:0); break;
            case string s when s=="sled": shoving=true; Tell(News.HaulOn,at,pole==SledPole?1:0); break;
            case string:
                if(pole==FerryPole) { Shoved(at); return; }
                zipFrom=pos; zipTo=Hanger-new V(0,1.9f,0); zip=1e-3f; zipLong=(zipTo-zipFrom).Length(); beam=Beam.Zip; Tell(News.ZipOn,at,9); break;
            case Ring r:
                if(pole==r.pole) { Shoved(at); return; }
                ring=Array.IndexOf(M.Rings,r); zipFrom=pos; zipTo=r.land; zip=1e-3f; zipLong=(zipTo-zipFrom).Length(); beam=Beam.Zip; Tell(News.ZipOn,at,ring); break;
            case V p:
                int k=Array.IndexOf(M.Pillars,p); if(PillarPole(k)==pole) { Shoved(at); return; }
                moored=k; Tell(News.Hook,at,99); break;
        }
    }
    internal const int BridgePole=1, FerryPole=0, SledPole=0;
    /// 同極：被推開的是自己。
    void Shoved(V at) { var d=M.Level(pos-at); vel=d*5.0f; knock=.16f; needRelease=true; wrongs++; beam=Beam.None; Tell(News.Repel,at,1); }

    /// 0 可以接上；其他是為什麼不行：1 外殼、2 轉太快、3 發飆、4 還在天花板、9 同極。
    internal int Refuse(TugBot b)
    {
        if(b.mode is Mode.Off or Mode.Fixed or Mode.Parked or Mode.Gather) return 8;
        switch(b.kind)
        {
            case Kind.Push: return V.Dot(b.Back,M.Level(pos-b.pos))<.2f?1:0;
            case Kind.Spin: return b.Stunned?0:2;
            case Kind.Ram: return b.Stunned?0:3;
            case Kind.Crane: return b.lift>.75f&&b.mode is Mode.Stoop or Mode.Hooked?0:4;
            default: return b.Poled && b.pole==pole?9:0;
        }
    }

    internal void Hook(TugBot b)
    {
        hooked=b; b.Hook(); if(b.prey!=null) b.prey=null;
        if(b==core) { b.pos=new(0,0,17.3f); b.vel=V.Zero; }
        float d=M.Flat(b.pos-pos); rest=b==core?MathF.Max(2.6f,d-.6f):Math.Clamp(d,2.6f,Here==Room.Well?3.9f:6.5f); held_=0; natural=rest;
        strain=tension=0; wrong=0; beam=Beam.Hooked; Tell(News.Hook,b.Grip,(int)b.kind); mad=.2f; was=Act.Run; pant=0;
    }
    float mad, pant, held_, natural; Act was; internal int loops;

    /// 放開磁束。escape 為 true 時機器人會趁機逃開。
    internal void Let(bool escape)
    {
        if(hooked==null) return; var b=hooked; hooked=null; tension=strain=0; beam=Beam.None; finalYank=false; slow=1;
        if(b==core) { core.Set(Mode.Roam); if(phase>=0 && foe!=Foe.Roar) { if(phase==2) { foe=Foe.Duel; foeTime=3; } else foeTime=MathF.Max(foeTime,phase==1?5.5f:5.0f); } }
        else b.Set(escape?Mode.Escape:Mode.Roam);
        if(escape && b.kind==Kind.Crane) b.vel=V.Zero;
    }

    void Tug(float dt,bool yank)
    {
        var b=hooked; bool boss=b==core; V n=M.Level(b.pos-pos);
        b.swing=boss&&b.notch>=1?1.15f:0; b.Drive(n,dt);
        float strength=PlayerForce*might*(boss&&phase==2?1.45f:1);
        bool off=b.Poled && b.pole==pole; wrong=off?wrong+dt:0;
        // 兩個質點用一條有彈性的磁束連著。換錯極時磁束變成往外推。
        var d=b.pos-pos; d.Y=0; float len=d.Length(); var u=d/MathF.Max(len,.01f);
        if(off) rest=MathF.Max(rest,MathF.Min(len,boss?12:7.5f)); else rest=Slide(rest,natural,dt*.8f);      // 推開時磁束跟著變長，換回來才不會一下繃斷
        float T=off?-11:MathF.Max(0,K*(len-rest)+C*V.Dot(b.vel-vel,u));
        vel+=(input*strength+u*T-vel*PlayerDrag)*dt; b.vel+=(b.heading*b.force-u*T-b.vel*BotDrag)*dt;
        var p=pos+vel*dt; if(Bound(ref p,M.Body)) vel*=.36f; pos=new(p.X,pos.Y,p.Z);
        if(b.kind==Kind.Crane) { b.pos.X=Math.Clamp(b.pos.X+b.vel.X*dt,M.RailWest,M.RailEast); b.vel.Z=0; b.pos.Y=RailTop+(M.RailLow+RailBase-RailTop)*Smooth(b.lift); }
        else
        {
            b.pos+=b.vel*dt;
            if(boss) { b.pos.X=Math.Clamp(b.pos.X,-1.3f,1.3f); b.pos.Z=Math.Clamp(b.pos.Z,16.6f,21); if(b.pos.Z<=16.6f && b.vel.Z<0) b.vel.Z=0; }
            else { if(Collide(b,ref b.pos)>=0) b.vel*=MathF.Pow(.5f,dt*240); var gap=b.pos-pos; gap.Y=0; if(gap.Length()<b.radius+.4f) { var q=b.pos-M.Level(gap)*(b.radius+.4f); pos.X=q.X; pos.Z=q.Z; Bound(ref pos,M.Body); } }
        }
        if(T<0) T=0;
        // 反方向橫拉有槓桿加成，跟著牠跑則白費力氣。
        V ut=b.heading-n*V.Dot(b.heading,n); bool pulls=input.LengthSquared()>.01f;
        brace=pulls&&ut.LengthSquared()>.01f?-(boss?4.5f:9)*ut.Length()*V.Dot(input,V.Normalize(ut)):0;
        yankSpike=Slide(yankSpike,0,dt*28);
        // 暴衝時還硬拉，磁束承受兩邊的力，最容易斷。
        float back=V.Dot(input,-n), fight=b.act==Act.Surge?7*MathF.Max(0,back-.3f)/.7f:0;
        teff=off?0:T+brace+yankSpike+fight;
        bool tired=b.act==Act.Tired; float lo=tired?4:Low;
        tension=off?.92f:Math.Clamp(teff/(boss?29.7f:25.7f),0,1);
        // 看歪、被柱子擋住都會讓磁束吃力。
        V grip=b.Grip; float cos=V.Dot(Fwd,V.Normalize(grip-EyeAt)); looking=cos>.574f; blocked=M.Blocked(pos,b.pos,Here);
        float extra=(looking?0:.9f)+(blocked?boss?.75f:1.8f:0)+(off&&wrong>.35f?1.15f:0), red=boss?Red+3:Red;
        // 暴衝時還往後拉（斜著拉也算），撐不過一次暴衝就會斷。
        float stubborn=!boss&&b.act==Act.Surge?1.7f*Math.Clamp((back-.3f)/.3f,0,1):0, load=MathF.Max(teff>red?(teff-red)/4+1.1f:0,stubborn);
        if(load>0) strain+=load*dt/tough; else strain=MathF.Max(0,strain-.5f*dt);
        strain+=extra*dt/tough; if(calm) strain=MathF.Min(strain,.95f);
        if(!finalYank)
        {
            if(off) b.progress=MathF.Max(b.notch/3f,b.progress-.03f*dt);
            else if(teff<lo) b.progress=MathF.Max(b.notch/3f,b.progress-.05f*dt);
            else b.progress+=Math.Clamp((teff-lo)/(Red-lo),0,1)*.24f*(tired?1.8f:1)*(hot?1.1f:1)*(boss?phase==2?.17f:.24f:1)*dt;
        }
        if(yank && yankCool<=0)
        {
            yankCool=.7f; vel-=n*5; Tell(finalYank?News.FinalPull:News.Yank,grip,tired?1:0);
            if(tired && !off) b.progress+=boss?phase==2?.03f:.045f:.11f; else { yankSpike=9; if(!off) b.progress+=boss?.008f:.02f; }
            if(finalYank) { Win(); return; }
        }
        // 暴衝中電池卡得死緊，要等牠衝完才會鬆出下一段。
        if(!boss && b.act==Act.Surge) b.progress=MathF.Min(b.progress,(b.notch+1)/3f-.001f);
        if(boss && phase==2 && b.progress>=.97f && !finalYank) { finalYank=true; b.progress=.97f; slow=.3f; slowFor=0; Tell(News.FinalReady,grip); }
        if(finalYank) { strain=0; b.act=Act.Surge; b.actTime=9; b.poleTime=9; b.progress=.97f; }
        while(!finalYank && b.notch<3 && b.progress>=(b.notch+1)/3f)
        {
            b.notch++; if(b.notch==3) { Pop(b); return; }
            b.Stagger(.55f); Tell(News.Notch,grip,(int)b.kind,b.notch); slow=.45f; slowFor=.12f;
            if(boss) { Roar(); return; }
        }
        // 巨核抓久了會把磁束甩掉，已經拔出來的部分留著，要再擋一輪。
        if(boss && !finalYank && (held_+=dt)>(phase==2?13:9.5f) && b.act!=Act.Tired) { loops++; Let(false); needRelease=true; vel-=n*5.5f; knock=.3f; Tell(News.Shake,grip); if(phase==1) Inhale0(); else Puff(); return; }
        if(strain>=1) { Snap(off?4:blocked?1:!looking?2:3,grip); return; }
        // 被拖進主機嘴裡就會被咬一口彈開。
        if(boss && pos.Z>13.3f) { Bite(); return; }
        end=grip; b.Turn(dt);
        if(mad>0 && (mad-=dt)<=0) Tell(News.Mad,grip,(int)b.kind);
        if(was!=b.act && !finalYank) { if(b.act==Act.Warn) Tell(News.Warn,grip,(int)b.kind); if(b.act==Act.Surge) Tell(News.Surge,grip,(int)b.kind); if(b.act==Act.Tired) pant=0; }
        was=b.act; if(was==Act.Tired && (pant-=dt)<=0) { pant=.85f; Tell(News.Tired,grip,(int)b.kind); }
    }

    void Snap(int why,V grip) { var n=M.Level(hooked.pos-pos); Let(true); needRelease=true; vel-=n*4.5f; snaps++; Tell(News.Snap,grip,why); }
    void Bite() { Drop(); beam=Beam.None; needRelease=true; vel=new(0,0,-11); knock=.5f; bites++; Tell(News.Bite,M.Mouth); if(foe is Foe.Inhale) { foe=Foe.Breath; foeTime=-1.4f; suck=0; } }

    /// 啵！電池拔出來，飛到槍口。
    void Pop(TugBot b)
    {
        var grip=b.Grip; hooked=null; tension=strain=0; b.cellIn=false; b.Set(Mode.Off); b.vel=V.Zero; b.notch=3;
        var it=new TugItem{pos=grip,id=nextId++}; items.Add(it); Fly(it,null,false); needRelease=true;
        vel-=M.Level(b.pos-pos)*6; beam=Beam.Carry; slow=.3f; slowFor=.22f; Tell(News.Pop,grip,(int)b.kind);
    }
    void Win() { hooked=null; beam=Beam.None; finalYank=false; slow=1; won=true; foe=Foe.Dead; vel=V.Zero; Tell(News.Won,core.Grip); }

    // ---------------------------------------------------------------- 吸與推：貨箱、滑塊、推車、鐵橋、護板、柱子
    bool Lost(V at,float range) => (at-EyeAt).Length()>range || V.Dot(Fwd,V.Normalize(at-EyeAt))<.80f;
    void Haul(float dt)
    {
        var c=hauled; V at=c.pos+new V(0,.35f,0); if(c.gone||c.slotted||c.carried||Lost(at,11.5f)||Atop(c)) { hauled=null; beam=Beam.Seek; needRelease=true; return; }
        bool same=c.pole==pole; beam=same?Beam.Shove:Beam.Haul; end=at; var d=pos-c.pos; d.Y=0; float l=d.Length(); d/=MathF.Max(l,.01f);
        V want=same?d*-4.8f*Math.Clamp(1.25f-l/11,.2f,1):d*Math.Clamp((l-1.7f)*3,-1.5f,4.4f); if(input.LengthSquared()>.01f && !same) want+=input*1.2f;
        c.vel=MoveTo(c.vel,want,dt*(same?17:15)); tension=Slide(tension,Math.Clamp((want-c.vel).Length()/6+.18f,0,.6f),dt*3);
    }
    void Slider(float dt)
    {
        var s=slid; if(s.set||Lost(s.At,9)) { slid=null; needRelease=true; return; }
        bool same=s.pole==pole; beam=same?Beam.Shove:Beam.Haul; end=s.At; float to=V.Dot(s.dir,M.Level(pos-s.At)); if(MathF.Abs(to)>.1f) to=MathF.Sign(to)*MathF.Max(.5f,MathF.Abs(to)); if(same) to=-to;
        s.v=Slide(s.v,to*1.15f,dt*3); tension=.3f+.3f*MathF.Abs(to);
    }
    void Cart(float dt)
    {
        var c=carted; if(c.docked||!c.live||Lost(c.At,17)) { carted=null; return; }
        bool same=c.pole==pole; beam=same?Beam.Shove:Beam.Haul; end=c.At; tension=.35f+.05f*MathF.Abs(c.v); c.v+=(same?12.5f:-7)*dt; c.v=Math.Clamp(c.v,-6.5f,7);
    }
    void Draw(float dt)
    {
        if(bridgeDown||Lost(BridgeTip,12)) { bridged=false; needRelease=true; return; }
        bool same=pole==BridgePole; beam=same?Beam.Shove:Beam.Haul; end=BridgeTip; float back=MathF.Max(0,V.Dot(input,M.Level(pos-BridgeTip)));
        bridgeV=Slide(bridgeV,same?-.9f:.20f+.40f*back,dt*1.6f); tension=same?.2f:.35f+.4f*back;
    }
    float bridgeV;
    /// 站在磁浮台上推牆上的磁鐵，走的是磁浮台。
    void Ride(float dt)
    {
        if(sledDocked||!riding||Lost(M.SledPlate,15)) { shoving=false; needRelease=true; return; }
        bool same=pole==SledPole; beam=same?Beam.Shove:Beam.Haul; end=M.SledPlate; tension=.45f; sledV=Slide(sledV,same?3.2f:-2.2f,dt*3.4f);
    }
    void Plate(float dt)
    {
        int i=plated; if(foe!=Foe.Open||plate[i]>=1||Lost(PlateAt(i),14)) { plated=-1; needRelease=true; return; }
        bool same=PlatePole(i)==pole; beam=same?Beam.Shove:Beam.Haul; end=PlateAt(i); tension=same?.15f:.3f+.6f*plate[i];
        plate[i]=Math.Clamp(plate[i]+(same?-1.5f:.62f+.18f*MathF.Max(0,V.Dot(input,-V.UnitZ)))*dt,0,1);
        if(plate[i]>=1) { Tell(News.PlateOff,end,i); plated=-1; needRelease=true; vel-=V.UnitZ*4; }
    }
    void Moor(float dt)
    {
        if(foe is not (Foe.Breath or Foe.Inhale) || PillarPole(moored)==pole) { moored=-1; needRelease=true; return; }
        beam=Beam.Hooked; end=PillarAt(moored); tension=foe==Foe.Inhale?.62f+.12f*MathF.Sin(age*9):.3f; var d=M.Pillars[moored]-pos; d.Y=0; float l=d.Length();
        vel=MoveTo(vel,M.Level(d)*Math.Clamp((l-1.55f)*4,-2,8),dt*50);
    }
    void Unzip() { zip=0; var v=zipVel; vel=new(v.X,0,v.Z); fall=v.Y; air=true; ring=-1; beam=Beam.None; needRelease=true; }
    V zipVel;

    // ---------------------------------------------------------------- 電池
    void Fly(TugItem it,TugBot target,bool toGulp)
    {
        it.state=TugItem.Flying; it.a=it.pos; it.time=0; it.target=target; it.toGulp=toGulp;
        if(target==null && !toGulp) { it.dur=.28f; held=it; return; }
        it.b=toGulp?GulpMouth:target.Grip; float l=(it.b-it.a).Length(); it.ctl=(it.a+it.b)*.5f+new V(0,1+.08f*l,0); it.dur=.25f+l/15;
    }
    internal V GulpMouth { get { var (at,y)=M.Gulp(Stage); return at+M.Turn(y,new(0,1.38f,.15f)); } }
    /// 好電池放在哪裡：實驗室有充電座，其他地方吞吞用舌頭托著。
    internal V PadAt { get { if(Stage==Room.Lab) return M.PadTop; var (at,y)=M.Gulp(Stage); return at+M.Turn(y,new(0,1.42f,1.15f)); } }
    internal V Muzzle => EyeAt+Fwd*.95f+M.Turn(yaw,new(.2f,-.22f,0));
    void Throw()
    {
        var it=held; held=null; needRelease=true; Tell(News.Throw,it.pos);
        if(!it.good && (Near(GulpMouth,16,2.2f,out _) || Near(GulpMouth-new V(0,.8f,0),16,1.6f,out _))) { Fly(it,null,true); return; }
        if(it.good)
        {
            TugBot best=null; float miss=1.6f;
            foreach(var b in bots) if(b.mode==Mode.Off && b.room==Here && (Near(b.Grip,14,1.6f,out float m) || Near(b.pos+new V(0,.7f,0),14,1.4f,out m)) && m<miss) { miss=m; best=b; }
            if(best!=null) { Fly(it,best,false); return; }
        }
        // 沒對準就照拋物線丟出去，落地後可以再吸回來。
        it.state=TugItem.Loose; it.vel=Fwd*10+new V(0,2.2f,0);
    }
    void DropHeld() { if(held==null) return; var it=held; held=null; it.state=TugItem.Loose; it.vel=new(Rnd(-1.5f,1.5f),3,Rnd(-1.5f,1.5f)); }
    void Items(float dt)
    {
        for(int i=items.Count-1;i>=0;i--)
        {
            var it=items[i];
            if(it.state==TugItem.Gone) { items.RemoveAt(i); continue; }
            if(it.state==TugItem.Flying)
            {
                it.time+=dt/it.dur; float k=Smooth(it.time);
                if(held==it) { it.pos=V.Lerp(it.a,Muzzle,k); if(it.time>=1) { it.state=TugItem.Held; Tell(News.Catch,it.pos); } continue; }
                it.pos=(1-k)*(1-k)*it.a+2*(1-k)*k*it.ctl+k*k*it.b; if(it.time<1) continue;
                if(it.toGulp) { it.state=TugItem.Gone; spit=1.15f; Tell(News.Eat,it.pos); continue; }
                if(it.target!=null) { Install(it); continue; }
                it.state=TugItem.OnPad; it.pos=it.b; Tell(News.OnPad,it.pos); continue;
            }
            if(it.state==TugItem.Held) { it.pos=V.Lerp(it.pos,Muzzle,1-MathF.Exp(-30*dt)); continue; }
            if(it.state==TugItem.OnPad) continue;
            // 地上的電池會彈跳、滾動，最後停住。掉進井裡的由吞吞撿回來。
            it.vel.Y-=14*dt; it.pos+=it.vel*dt; float floor=Stage==Room.Well?3:0;
            if(it.pos.Y<floor+.17f) { it.pos.Y=floor+.17f; if(it.vel.Y<-1.5f) Tell(News.Drop,it.pos,(int)MathF.Min(9,-it.vel.Y)); it.vel=new(it.vel.X*.85f,-it.vel.Y*.35f,it.vel.Z*.85f); if(MathF.Abs(it.vel.Y)<.4f) it.vel=new(it.vel.X*(1-4*dt),0,it.vel.Z*(1-4*dt)); }
            if(Stage==Room.Well) { var c=M.Plats[M.DiscPlat]; float dx=it.pos.X-c.x, dz=it.pos.Z-c.z, l=MathF.Sqrt(dx*dx+dz*dz), m=c.round-.3f; if(l>m) { it.pos.X=c.x+dx/l*m; it.pos.Z=c.z+dz/l*m; it.vel.X*=-.4f; it.vel.Z*=-.4f; } }
            else { var p=it.pos; bool hit=M.Stay(ref p,Stage,.18f); hit|=M.Hit(ref p,Stage,.18f)>=0; for(int g=0;g<9;g++) if(!open[g]) hit|=M.Box(ref p,M.Gates[g],.18f); hit|=p.Y<2.4f && M.Round(ref p,M.Gulp(Stage).at.X,M.Gulp(Stage).at.Z,1.15f); if(hit) it.vel=new(-it.vel.X*.4f,it.vel.Y,-it.vel.Z*.4f); it.pos=p; }
        }
        if(spit>0 && (spit-=dt)<=0)
        {
            var it=new TugItem{good=true,pos=GulpMouth,id=nextId++}; items.Add(it); it.state=TugItem.Flying; it.a=it.pos; it.time=0; it.b=PadAt; it.ctl=(it.a+it.b)*.5f+new V(0,Stage==Room.Lab?2.2f:1.2f,0); it.dur=Stage==Room.Lab?.8f:.5f; Tell(News.Spit,it.pos);
        }
    }
    float spit;
    void Install(TugItem it)
    {
        var b=it.target; if(b.mode!=Mode.Off) { it.state=TugItem.Loose; it.vel=new(0,2,0); return; }
        it.state=TugItem.Gone; b.Plug(true); b.Set(Mode.Fixed); b.home=b.pos; if(b.kind==Kind.Crane) b.vel=V.Zero; Tell(News.Fixed,b.Grip,(int)b.kind);
        switch(b.kind)
        {
            case Kind.Push: b.home=new(-6.2f,0,5.5f); canFlip=true; Open(Gate.Dock0); Reach(Save.Teach); break;
            case Kind.Ram: Reach(Save.Crane); b.home=new(-21.0f,0,-4.4f); bots[3].Set(Mode.Roam); bots[3].dwell=1.5f; break;
            case Kind.Crane: smash=2.4f; open[7]=true; b.home=new(-30.0f,0,M.RailZ); break;
            case Kind.Spin: ferryWait=1.8f; b.home=new(-47.6f,3,7.6f); break;
            case Kind.Flip: b.home=new(-15.5f,0,13.4f); dockWait=1.6f; break;
        }
    }
    internal float smash, dockWait;
    void Open(Gate g) { if(open[(int)g]) return; open[(int)g]=true; var b=M.Gates[(int)g]; Tell(News.GateOpen,new((b.x0+b.x1)/2,1.4f,(b.z0+b.z1)/2),(int)g); }

    // ---------------------------------------------------------------- 玩家怎麼動
    /// 高的地方先當牆擋住，再決定腳踩在哪裡。
    internal bool Bound(ref V p,float r)
    {
        bool hit=false;
        for(int pass=0;pass<2;pass++)
        {
            // 走得到的範圍是房間加門洞，取最近的一個
            float best=1e9f; V to=p; bool inside=false;
            for(int i=0;i<10 && !inside;i++)
            {
                var b=i<5?M.Rooms[i]:M.Doors[i-5]; float rx=i<5?r:0, x=Math.Clamp(p.X,b.x0+rx,b.x1-rx), z=Math.Clamp(p.Z,b.z0+r,b.z1-r), d=(x-p.X)*(x-p.X)+(z-p.Z)*(z-p.Z);
                if(d<1e-9f) { inside=true; if(i==0) { var q=p; if(M.Stay(ref q,Room.Lab,r)) { hit=true; p=q; } } } else if(d<best) { best=d; to=new(x,p.Y,z); }
            }
            if(!inside) { p=to; hit=true; }
            for(int g=0;g<9;g++) if(!open[g] && M.Box(ref p,M.Gates[g],r)) hit=true;
            var here=p.X>-9.3f?Room.Lab:p.X<-38.4f?Room.Well:p.Z>8.45f?Room.Track:p.X>-17.1f?Room.Hall:Room.Store;
            if(M.Hit(ref p,here,r)>=0) hit=true;
            var gulp=M.Gulp(Stage); if(gulp.at.Y<p.Y+1.2f && (here!=Room.Well || p.Y>2.5f) && M.Round(ref p,gulp.at.X,gulp.at.Z,(Stage==Room.Well?.75f:1.0f)+r)) hit=true;
            if(M.SledTop>p.Y+M.StepUp && M.SledTop-.5f<p.Y+1.6f && here==Room.Well) hit|=M.Box(ref p,new Block(sled-M.SledHalfX,M.SledZ-M.SledHalfZ,sled+M.SledHalfX,M.SledZ+M.SledHalfZ),r);
            foreach(var f in M.Plats) if(f.top>p.Y+M.StepUp && f.bottom<p.Y+1.6f) hit|=f.round>0?M.Round(ref p,f.x,f.z,f.round+r):M.Box(ref p,new Block(f.x-f.hx,f.z-f.hz,f.x+f.hx,f.z+f.hz),r);
            // 圓盤有圍欄，站上去就不會被撞下來
            var o=M.Plats[M.DiscPlat]; if(!air && p.Y>2.7f && here==Room.Well) { float dx=p.X-o.x, dz=p.Z-o.z, l=MathF.Sqrt(dx*dx+dz*dz), m=o.round-r-.12f; if(sledDocked && dz>2.6f && MathF.Abs(dx)<1.0f) l=0; if(l>m && l<o.round+.8f) { p.X=o.x+dx/l*m; p.Z=o.z+dz/l*m; hit=true; } }
            if(here==Room.Track && !open[4]) foreach(var c in carts) if(c.docked) hit|=M.Round(ref p,c.x-.1f,c.z,.55f+r);
        }
        return hit;
    }
    bool OnSled(V p) => MathF.Abs(p.X-sled)<M.SledHalfX && MathF.Abs(p.Z-M.SledZ)<M.SledHalfZ;
    internal float Ground(V p)
    {
        float g=p.X<-38.4f?M.PitFloor:0, up=p.Y+M.StepUp;
        foreach(var f in M.Plats) if(f.top<=up && f.top>g && f.Holds(p)) g=f.top;
        if(OnSled(p) && M.SledTop<=up && M.SledTop>g) g=M.SledTop;
        if(bridgeDown && M.Bridge.top<=up && M.Bridge.top>g && M.Bridge.Holds(p)) g=M.Bridge.top;
        foreach(var c in crates) if(!c.gone && !c.belt && !c.carried && MathF.Abs(p.X-c.pos.X)<M.CrateHalf+.06f && MathF.Abs(p.Z-c.pos.Z)<M.CrateHalf+.06f) { float t=c.pos.Y+M.CrateTop; if(t<=up && t>g) g=t; }
        return g;
    }

    void Move(float dt)
    {
        knock-=dt; dash-=dt;
        if(ferry>=0)
        {
            // 吊吊載著人繞井一圈，放到出口。
            ferry+=dt/5.6f; var b=bots[3]; var p=Path(MathF.Min(1,Smooth(ferry))); b.pos=p+new V(0,2.8f,0); b.vel=V.Zero; pos=p; vel=V.Zero; air=false; end=Hanger;
            if(ferry>=1) { ferry=-1; beam=Beam.None; needRelease=true; pos=new(M.Ferry[^1].X,0,M.Ferry[^1].Z); fall=0; b.home=new(-40.9f,0,9.6f); ferryWait=1e9f; Tell(News.FerryOff,pos); safe=M.ExitPlat; Open(Gate.Well); }
            return;
        }
        if(zip>0)
        {
            // 自己飛向磁環。先慢後快，走一道淺淺的弧。
            float speed=MathF.Min(13,4+26*zipAge); zipAge+=dt; zip+=speed*dt/MathF.Max(1,zipLong); float s=MathF.Min(1,zip), h=.35f+.05f*zipLong; var p=V.Lerp(zipFrom,zipTo,s)+new V(0,h*4*s*(1-s),0);
            zipVel=(p-pos)/dt; pos=p; vel=V.Zero; air=true; beam=Beam.Zip; end=ring>=0?M.Rings[ring].at:Hanger; tension=.4f+.2f*s;
            if(zip>=1) { zip=0; zipAge=0; fall=0; needRelease=true; beam=Beam.None; if(ring>=0) { air=false; safe=ring==0?M.PostPlat:M.HighPlat; Tell(News.ZipLand,pos,ring); ring=-1; } else { ferry=0; Tell(News.FerryOn,pos); } }
            return;
        }
        zipAge=0;
        if(hooked==null)
        {
            if(dash>0) { }
            else if(knock>0) vel=MoveTo(vel,V.Zero,dt*12);
            else if(moored<0) vel=MoveTo(vel,input*Walk*brisk+new V(0,0,1)*suck+Side(suck),dt*(air?9:input.LengthSquared()>.01f?26:20));
            var p=pos+new V(vel.X*dt,0,vel.Z*dt); Bound(ref p,M.Body); pos.X=p.X; pos.Z=p.Z;
            foreach(var b in bots)
            {
                if(b.mode==Mode.Parked || b.kind==Kind.Crane || b.room!=Here || MathF.Abs(b.pos.Y-pos.Y)>1) continue; var gap=b.pos-pos; gap.Y=0; float l=gap.Length();
                if(l<b.radius+.38f && l>.01f) { var q=b.pos-gap/l*(b.radius+.38f); pos.X=q.X; pos.Z=q.Z; Bound(ref pos,M.Body); }
            }
        }
        float g=Ground(pos);
        if(pos.Y>g+.02f) { fall-=16*dt; pos.Y+=fall*dt; if(pos.Y<=g) { pos.Y=g; if(fall<-3) Tell(News.Land,pos,(int)MathF.Min(9,-fall)); fall=0; air=false; } else air=pos.Y>g+.7f || air&&pos.Y>g; }
        else { pos.Y=pos.Y<g?MathF.Min(g,pos.Y+5*dt):g; fall=0; air=false; }
        if(!air && Here==Room.Well) for(int i=1;i<M.Plats.Length;i++) if((i!=M.ExitPlat||open[8]) && MathF.Abs(M.Plats[i].top-pos.Y)<.05f && M.Plats[i].Holds(pos)) { safe=i; if(i==M.DiscPlat) Reach(Save.Disc); }
        bool astray=!air && (save is Save.Well or Save.Disc) && !open[8] && ferry<0 && Here==Room.Well && pos.Y<1;     // 從圓盤硬跳到出口平台：吊吊把人撈回來
        if(pos.Y<M.FallLine || astray) {  var f=M.Plats[safe]; falls++; Tell(News.Fall,pos); pos=new(safe==M.FarPlat?-49.3f:f.x,f.top,f.z); vel=V.Zero; fall=0; air=false; knock=.3f; Drop(); beam=Beam.None; needRelease=true; Tell(News.Back,pos); }
        if(suck>0 && pos.Z>13.3f) Bite();
    }
    float zipAge;
    V Side(float s) => s<=0?V.Zero:new V(-pos.X*.35f*s/8,0,0);
    static V Path(float t)
    {
        var p=M.Ferry; float s=t*(p.Length-1); int i=Math.Min((int)s,p.Length-2); s-=i; V a=p[Math.Max(0,i-1)], b=p[i], c=p[i+1], d=p[Math.Min(p.Length-1,i+2)];
        return .5f*(2*b+(c-a)*s+(2*a-5*b+4*c-d)*(s*s)+(3*b-a-3*c+d)*(s*s*s));
    }

    // ---------------------------------------------------------------- 機器人與貨箱
    /// 回傳 0–3 是線圈柱、100 以上是貨箱、9 是牆，沒撞到是 -1。
    internal int Collide(TugBot b,ref V p)
    {
        float r=b.radius; int hit=-1;
        if(b.room==Room.Well) { var o=M.Plats[M.DiscPlat]; float dx=p.X-o.x, dz=p.Z-o.z, l=MathF.Sqrt(dx*dx+dz*dz), m=o.round-r-.1f; if(l>m) { p.X=o.x+dx/l*m; p.Z=o.z+dz/l*m; hit=9; } return hit; }
        if(M.Stay(ref p,b.room,r)) hit=9;
        for(int g=0;g<9;g++) if(!open[g] && M.Box(ref p,M.Gates[g],r)) hit=9;
        if(b.room==Room.Store && M.Box(ref p,new Block(-39,-8.1f,-34,8.1f),r)) hit=9;
        if(b.room==Room.Track && b.mode!=Mode.Fixed) { if(p.X<-24.0f+r) { p.X=-24.0f+r; hit=9; } }
        int h=M.Hit(ref p,b.room,r); if(h>=0) hit=h;
        if(b.room==Stage) { var (at,_)=M.Gulp(Stage); if(M.Round(ref p,at.X,at.Z,1.0f+r)) hit=9; }
        if(b.mode!=Mode.Fixed && b.mode!=Mode.Gather) foreach(var c in crates) if(!c.gone && !c.belt && !c.carried && c.room==b.room && M.Round(ref p,c.pos.X,c.pos.Z,.66f+r)) hit=100+c.id;
        return hit;
    }

    void Robots(float dt)
    {
        foreach(var b in bots)
        {
            if(b.mode==Mode.Parked) continue; if(b!=hooked) b.Turn(dt); if(b==hooked) { b.modeTime+=dt; continue; }
            if(b.room!=Here && b.mode==Mode.Roam && b.kind!=Kind.Crane && b.kind!=Kind.Spin) continue;
            if(b.kind==Kind.Crane && ferry>=0) { b.modeTime+=dt; b.face=9; b.yaw=Toward(b.yaw,yaw+180,dt*120); continue; }
            var before=b.mode; bool struck=b.Wander(pos,dt,out int wall);
            if(struck) Struck(b);
            else if(wall>=0)
            {
                Tell(News.Crash,b.pos+new V(0,.9f,0),wall);
                if(wall>=100) foreach(var c in crates) if(c.id==wall-100) { c.vel+=b.heading*4.2f; if(c==hauled) { hauled=null; needRelease=true; } }
                if(wall!=9) Tell(News.Stunned,b.Grip,(int)b.kind);
            }
            if(before!=b.mode) { if(b.mode==Mode.Notice && b.kind==Kind.Ram) Tell(News.Rev,b.Grip); if(b.mode==Mode.Dizzy) Tell(News.Dizzy,b.Grip); }
            if(b.bump) { b.bump=false; Tell(News.WallHit,b.Grip,(int)b.kind); }
        }
    }
    float struckAt=-9;
    void Struck(TugBot b)
    {
        if(calm || age-struckAt<.7f || zip>0 || ferry>=0) return; struckAt=age;
        // 被撞只會被撞飛、手上的電池掉下來，不會失敗。
        var d=M.Level(pos-b.pos); bool ram=b.kind==Kind.Ram; vel=ram?b.heading*8+d*3:d*4.5f; knock=ram?.55f:.25f; if(ram) { hits++; Drop(); beam=Beam.None; needRelease=true; DropHeld(); } else bumps++;
        Tell(ram?News.Slam:News.Bump,pos,(int)b.kind);
    }

    float beltTime; int beltSide;
    void Crates(float dt)
    {
        if(Stage==Room.Store && (beltTime-=dt)<=0) { beltTime=4.2f; int loose=0; foreach(var c in crates) if(!c.belt && !c.gone) loose++; if(loose<6) { var c=Crate(new(M.BeltWest,M.BeltTop,M.BeltZ),beltSide^=1); c.belt=true; } }
        for(int i=crates.Count-1;i>=0;i--)
        {
            var c=crates[i]; c.age+=dt; if(c.gone) { crates.RemoveAt(i); if(hauled==c) hauled=null; continue; } if(c.slotted || c.carried) continue;
            if(c!=hauled) c.vel=MoveTo(c.vel,V.Zero,dt*(c.pos.Y>.02f?1:9));
            if(c.belt)
            {
                if(c==hauled) { c.pos+=c.vel*dt; if(MathF.Abs(c.pos.Z-M.BeltZ)>.78f || c.pos.X<M.BeltWest-.2f) { c.belt=false; c.fall=0; } c.pos.X=Math.Clamp(c.pos.X,M.BeltWest,M.BeltEast-.1f); c.pos.Z=MathF.Max(c.pos.Z,M.BeltZ); }
                else { c.pos.X+=1.1f*dt; c.pos.Z=Slide(c.pos.Z,M.BeltZ,dt*.6f); if(c.pos.X>M.BeltEast) c.gone=true; }
                continue;
            }
            var p=c.pos+c.vel*dt; float r=.66f; bool hit=M.Stay(ref p,c.room,r);
            if(c.room==Room.Store)
            {
                if(p.Y<.3f) { if(M.Box(ref p,new Block(-33.6f,-8.1f,-18.0f,-6.35f),r)) hit=true; } else if(p.Z<-6.3f+.2f) { p.Z+=2.5f*dt; }
                if(M.Box(ref p,new Block(-39,-8.1f,-34,8.1f),r)) hit=true; for(int g=0;g<9;g++) if(!open[g] && M.Box(ref p,M.Gates[g],r)) hit=true;
                foreach(var b in M.Blocks(Room.Store)) if(b.top>1 && M.Box(ref p,b,r)) hit=true;
            }
            else if(M.Hit(ref p,c.room,r)>=0) hit=true;
            { var (at,_)=M.Gulp(Stage); if(c.room==Stage && M.Round(ref p,at.X,at.Z,1.0f+r)) hit=true; }
            foreach(var o in crates) if(o!=c && !o.gone && !o.belt && !o.carried && o.room==c.room && M.Round(ref p,o.pos.X,o.pos.Z,1.34f)) hit=true;
            foreach(var b in bots) if(b.mode!=Mode.Parked && b.mode!=Mode.Charge && b.kind!=Kind.Crane && b.room==c.room && M.Round(ref p,b.pos.X,b.pos.Z,b.radius+r)) hit=true;
            if(hit) { float sp=c.vel.Length(); if(sp>2.2f) Tell(News.CrateHit,c.pos,(int)MathF.Min(9,sp)); c.vel*=.4f; }
            c.pos=new(p.X,c.pos.Y,p.Z);
            if(c.pos.Y>0) { c.fall-=16*dt; c.pos.Y+=c.fall*dt; if(c.pos.Y<=0) { c.pos.Y=0; Tell(News.CrateLand,c.pos,(int)MathF.Min(9,-c.fall)); c.fall=0; } }
            // 壓到平台前面的黃框，磁鐵會自己把貨箱吸進去卡好。
            if(open[3] && c.room==Room.Store && MathF.Abs(c.pos.X-M.Slot.X)<1.05f && MathF.Abs(c.pos.Z-M.Slot.Z)<1.35f) { c.pos=MoveTo(c.pos,M.Slot,dt*2.6f); c.vel=V.Zero; if((c.pos-M.Slot).Length()<.02f) { c.slotted=true; c.pos=M.Slot; if(hauled==c) { hauled=null; needRelease=true; } Tell(News.Slot,c.pos); } }
        }
    }
    internal bool Stepped { get { foreach(var c in crates) if(c.slotted) return true; return false; } }

    // ---------------------------------------------------------------- 會動的機關
    void Machines(float dt)
    {
        foreach(var s in sliders)
        {
            if(s.set) continue; if(s!=slid) s.v=Slide(s.v,0,dt*3); s.t+=s.v*dt/s.length; if(s.t<=0) { s.t=0; s.v=0; }
            if(s.t>=1) { s.t=1; s.v=0; s.set=true; Tell(News.SliderSet,s.At,s.gate); Open((Gate)s.gate); }
        }
        if(!bridgeDown)
        {
            if(!bridged) bridgeV=bridge>.7f?bridgeV+1.6f*dt:Slide(bridgeV,-.3f,dt*1.2f); bridge+=bridgeV*dt;
            if(bridge<=0) { if(bridgeV<-.5f) Tell(News.BridgeSlam,BridgeTip); bridge=0; bridgeV=0; }
            if(bridge>=1) { bridge=1; bridgeV=0; bridgeDown=true; bridged=false; Tell(News.BridgeDown,BridgeTip); }
        }
        riding=!sledDocked && !air && MathF.Abs(pos.Y-M.SledTop)<.1f && OnSled(pos) && zip<=0;
        if(!sledDocked)
        {
            if(!shoving) sledV=Slide(sledV,riding?0:-1.6f,dt*(riding?1.2f:2)); float x=sled; sled+=sledV*dt; if(sled<M.SledFrom) { sled=M.SledFrom; sledV=MathF.Max(0,sledV); }
            if(sled>=M.SledTo) { sled=M.SledTo; sledV=0; sledDocked=true; shoving=false; needRelease=true; Tell(News.SledDock,new(sled,3,M.SledZ)); } if(riding) { pos.X+=sled-x; if(x==M.SledFrom && sled>x) Tell(News.SledGo,pos); }
        }
        if(ferryWait>0 && CraneLow) { ferryWait-=dt; bots[3].home=new(M.Pickup.X,0,M.Pickup.Z); }
        if(smash>0) { float w=smash; smash-=dt; if(w>1.5f && smash<=1.5f) { bots[2].home=new(-30.5f,0,-4); Tell(News.Rev,bots[2].Grip); } if(smash<=0) { smash=0; bots[2].Place(new(-32.2f,0,-4),-90); bots[2].home=new(-29.6f,0,-1.2f); Open(Gate.Ledge); } else if(smash<.45f) { bots[2].pos=new(-30.5f-(.45f-smash)*4,0,-4); bots[2].yaw=-90; } }
        if(dockWait>0 && (dockWait-=dt)<=0) { dockWait=0; Open(Gate.Dock1); }
        Carts(dt);
    }

    static readonly (int lane,int pole,bool flips,bool helper)[][] waves={
        new[]{(1,0,false,false)},
        new[]{(1,1,true,false)},
        new[]{(0,1,false,false),(2,0,false,false)},
        new[]{(0,0,true,false),(2,1,true,false),(1,0,false,true)}};
    void Carts(float dt)
    {
        if(save!=Save.Track) return;
        bool busy=false; for(int i=0;i<3;i++) if(carts[i].live && !carts[i].docked) busy=true;
        if(!busy && wave<=waves.Length && Here==Room.Track)
        {
            waveWait+=dt; if(waveWait>(wave==0?1.4f:1.7f))
            {
                waveWait=0; if(wave==waves.Length) { wave++; Open(Gate.Test); }
                else
                {
                    for(int i=0;i<3;i++) carts[i].live=carts[i].docked=false;
                    foreach(var w in waves[wave]) { var c=carts[w.lane]; c.live=true; c.docked=false; c.lane=w.lane; c.z=M.Lanes[w.lane]; c.x=M.CartDock; c.v=0; c.pole=w.pole; c.flips=w.flips; c.helper=w.helper; c.poleTime=2.4f+w.lane*.5f; Tell(News.CartGo,c.At,w.lane); }
                    wave++;
                }
            }
        }
        foreach(var c in carts)
        {
            if(!c.live || c.docked) continue; if(c!=carted) c.v=Slide(c.v,-3.1f,dt*4.5f);
            if(c.flips) { float t=c.poleTime; c.poleTime-=dt; if(t>=.7f && c.poleTime<.7f) Tell(News.PoleWarn,c.At,8); if(c.poleTime<=0) { c.pole=1-c.pole; c.poleTime=2.9f; Tell(News.PoleTurn,c.At,8,c.pole); } }
            c.x+=c.v*dt;
            if(c.helper && c.x<-28.9f) { c.v=6; Tell(News.CartHelp,c.At); bots[1].spin=900; }
            if(c.helper && c.v>0) c.v=6.2f;
            if(c.x<M.CartEnd) { c.x=M.CartEnd; c.v=3.5f; if(c==carted) { carted=null; needRelease=true; } Tell(News.CrateHit,c.At,4); }
            if(c.v>0 && c.x>=M.CartDock) { c.x=M.CartDock; c.v=0; c.docked=true; if(c==carted) { carted=null; needRelease=true; } Tell(News.CartDock,c.At,c.lane); continue; }
            if(c.x>M.CartDock) c.x=M.CartDock;
            if(MathF.Abs(c.x-pos.X)<1.05f && MathF.Abs(c.z-pos.Z)<1.05f && c.v<.5f && age-struckAt>.8f && !calm) { struckAt=age; vel=new(-6.5f,0,(pos.Z>=c.z?1:-1)*3.2f); knock=.4f; hits++; c.v=4.5f; if(carted==c) carted=null; needRelease=true; Tell(News.CartHit,pos,c.lane); }
        }
    }

    // ---------------------------------------------------------------- 走到哪裡、下一段什麼時候開始
    void Progress(float dt)
    {
        if(save==Save.Teach && open[2] && pos.X<-18.0f) { Reach(Save.Ram); open[6]=false; Tell(News.GateShut,new(-17.1f,1.4f,5.5f),6); var b=bots[2]; b.Place(new(-31.5f,0,2.5f),90); b.Set(Mode.Roam); b.modeTime=-1.2f; bots[3].Set(Mode.Parked); Stock(); Stand(); Tell(News.Arrive,pos,(int)Room.Store); }
        if(save==Save.Crane && open[3] && pos.X<-38.9f) { Reach(Save.Well); open[7]=false; Tell(News.GateShut,new(-38.1f,2.2f,-4),7); safe=M.EntryPlat; var b=bots[1]; b.Place(new(-46.5f,3,7.4f),180); b.Set(Mode.Roam); Stand(); Tell(News.Arrive,pos,(int)Room.Well); }
        if(save==Save.Disc && Fixed(Kind.Spin) && pos.X>-37.9f && pos.Z>9) { Reach(Save.Track); open[8]=false; Tell(News.GateShut,new(-38.7f,1.4f,11.6f),8); Stand(); wave=0; waveWait=0; Tell(News.Arrive,pos,(int)Room.Track); }
        if(save==Save.Track && open[4] && pos.X>-24.2f) { Reach(Save.Flip); var b=bots[4]; b.Place(new(-14.5f,0,11.6f),-90); b.Set(Mode.Roam); }
        if(save==Save.Flip && open[5] && pos.X>-8.3f && scene<0) { Reach(Save.Boss1); scene=0; open[5]=false; Tell(News.GateShut,new(-9.2f,1.4f,11.6f),5); Drop(); beam=Beam.None; foreach(var i in items) i.state=TugItem.Gone; held=null; foreach(var c in crates) c.gone=true; Stand(); for(int i=0;i<5;i++) { bots[i].Place(new(-8.0f-(i&1)*.2f,i==3?5:0,10.6f+(i%3)*.8f),90); bots[i].home=GatherAt(i); bots[i].Set(Mode.Gather); } Tell(News.Gather,pos); }
        if(scene>=0) Gather(dt);
    }
    void Stock() { crates.Clear(); Crate(new(-22.4f,0,2.2f),0); Crate(new(-25.6f,0,-3.0f),1); Crate(new(-29.0f,0,4.2f),0); for(int i=0;i<3;i++) { var c=Crate(new(M.BeltWest+2+i*4.6f,M.BeltTop,M.BeltZ),i%2); c.belt=true; } }
    static V GatherAt(int i) => i switch{0=>new(-2.6f,0,13.9f),1=>new(1.2f,0,12.4f),2=>new(2.8f,0,13.9f),3=>new(0,0,12.6f),_=>new(-1.4f,0,12.2f)};
    internal const float GatherTime=9.4f, HatchAt=7.4f;
    /// 大家合力拉開主機的三道鎖。畫面照著 scene 的時間演。
    void Gather(float dt)
    {
        float was=scene; scene+=dt; pos=MoveTo(pos,new(0,0,7.6f),dt*3.4f); vel=V.Zero;
        var at=M.Mouth+new V(0,.8f,0)-EyeAt; yaw=Wrap(yaw+Wrap(M.YawOf(at)-yaw)*(1-MathF.Exp(-3*dt))); pitch+=(-MathF.Atan2(at.Y,M.Flat(at))*57.3f-pitch)*(1-MathF.Exp(-3*dt));
        for(int i=0;i<3;i++) if(was<LatchAt(i)+.7f && scene>=LatchAt(i)+.7f) Tell(News.Latch,M.Mouth,i);
        if(was<HatchAt && scene>=HatchAt) Tell(News.Hatch,M.Mouth);
        if(scene>=GatherTime) { scene=-1; gathered=true; Stand(); Arena(0); }
    }
    internal static float LatchAt(int i) => 2.8f+i*1.35f;

    // ---------------------------------------------------------------- 巨核
    void Arena(int p)
    {
        phase=p; foe=Foe.Sleep; foeTime=0; gathered=true; core.infected=core.cellIn=true; core.notch=p; core.progress=p/3f; core.pole=1; core.poleTime=5; core.pos=new(0,0,17.3f); core.vel=V.Zero; core.Set(Mode.Roam); core.act=Act.Run; breaths=0; shots=0; suck=0;
        for(int i=0;i<2;i++) plate[i]=p>0?1:0; balls.Clear();
        for(int i=crates.Count-1;i>=0;i--) if(crates[i].room==Room.Lab) crates.RemoveAt(i);
        // 吊吊送來的掩體
        var a=Crate(new(-1.9f,3.4f,9.6f),0); a.fall=0; var b=Crate(new(2.1f,4.2f,8.9f),1); b.fall=0;
        for(int i=0;i<5;i++) if(bots[i].mode==Mode.Gather) bots[i].Set(Mode.Fixed);
    }
    void To(Foe f) { foe=f; foeTime=0; }
    /// 拔出一段：牠把磁束震斷，換下一招。
    void Roar()
    {
        core.Set(Mode.Roam); hooked=null; tension=strain=0; beam=Beam.None; needRelease=true; vel=new(0,0,-6.5f); knock=.35f; slow=1; To(Foe.Roar); Tell(News.Roar,M.Mouth,core.notch);
    }
    void Fight(float dt)
    {
        foeTime+=dt; if(hooked==core) return; core.Turn(dt); suck=Slide(suck,foe==Foe.Inhale?8.6f:0,dt*(foe==Foe.Inhale?14:30));
        core.face=foe switch{Foe.Puff or Foe.Breath=>4,Foe.Choke=>7,Foe.Bare or Foe.Duel=>5,_=>2};
        switch(foe)
        {
            case Foe.Sleep: if(foeTime>1.2f) { if(phase==1) Inhale0(); else if(phase==2) To(Foe.Duel); else Puff(); } break;
            case Foe.Roar:
                if(foeTime<1.9f) break; phase=core.notch; core.progress=phase/3f; loops=0; Reach(Save.Boss1+phase); balls.Clear();
                if(phase==1) Inhale0(); else { Line(); core.pole=1-pole; core.poleTime=6; To(Foe.Duel); }
                break;
            case Foe.Puff: if(foeTime>1.25f) { shots=0; To(Foe.Volley); } break;
            case Foe.Volley:
                int want=Math.Min(5,(phase==2?3:3)+loops); if(shots<want && foeTime>.15f+shots*.95f) { Shoot(); shots++; }
                if(shots>=want && foeTime>want*.95f+.55f) To(phase==2?Foe.Duel:plate[0]>=1&&plate[1]>=1?Foe.Bare:Foe.Open);
                break;
            case Foe.Open: if(plate[0]>=1 && plate[1]>=1) { To(Foe.Bare); Tell(News.Choke,M.Mouth,0); } else if(foeTime>7.5f && plated<0) Puff(); break;
            case Foe.Bare: if(foeTime>7.5f) Puff(); break;
            case Foe.Breath: if(foeTime>1.7f) { To(Foe.Inhale); Tell(News.Inhale,M.Mouth); } break;
            case Foe.Inhale: if(foeTime>4.2f) { moored=-1; breaths++; To(Foe.Choke); Tell(News.Choke,M.Mouth,1); } break;
            case Foe.Choke: if(foeTime>8) Inhale0(); break;
            case Foe.Duel: if(foeTime>7) Puff(); break;
        }
        for(int i=balls.Count-1;i>=0;i--)
        {
            var o=balls[i]; o.age+=dt; o.pos+=o.vel*dt; bool stop=o.pos.Z<-.2f||MathF.Abs(o.pos.X)>8.4f; if(stop) { balls.RemoveAt(i); continue; }
            bool wall=false; var q=o.pos; for(int k=0;k<4;k++) if(M.Round(ref q,M.Pillars[k].X,M.Pillars[k].Z,1.05f)) wall=true; foreach(var c in crates) if(c.room==Room.Lab && c.pos.Y<.5f && MathF.Abs(c.pos.X-o.pos.X)<M.CrateHalf+.35f && MathF.Abs(c.pos.Z-o.pos.Z)<M.CrateHalf+.35f) { wall=true; c.vel+=o.vel*.22f; }
            if(wall) { Tell(News.BallBlock,o.pos); balls.RemoveAt(i); continue; }
            var d=pos-o.pos; d.Y=0; if(d.Length()<.82f && pos.Y<.4f) { balls.RemoveAt(i); if(calm) { Tell(News.BallBlock,o.pos); continue; } hits++; Drop(); beam=Beam.None; needRelease=true; vel=M.Level(o.vel)*7; knock=.4f; Tell(News.BallHit,pos); }
        }
    }
    void Puff() { To(Foe.Puff); Tell(News.FoePuff,M.Mouth); }
    void Inhale0() { To(Foe.Breath); Tell(News.Breath,M.Mouth); }
    /// 最後一段：大家到玩家身邊排成一線一起拉。
    void Line() { float[] x={-2.6f,-4.6f,2.6f,0,4.6f}, z={6.8f,7.6f,6.8f,5.4f,7.6f}; for(int i=0;i<5;i++) bots[i].home=new(x[i],0,z[i]); }
    void Shoot()
    {
        V from=new(0,.45f,15.4f), d=pos-from; d.Y=0; d=M.Level(d); if(shots==1) d=M.Turn(Rnd(-6,6),d); balls.Add(new TugBall{pos=from,vel=d*8.2f}); Tell(News.FoeShot,from);
    }
    /// 接著磁束時，視線會被往目標拉。
    void Pull(float dt)
    {
        if(hooked==null || scene>=0) return; V g=hooked.Grip-EyeAt; float a=1-MathF.Exp(-2.2f*dt*(.5f+tension)*steady), b=1-MathF.Exp(-1.6f*dt*steady);
        yaw=Wrap(yaw+Wrap(M.YawOf(g)-yaw)*a); pitch+=(-MathF.Atan2(g.Y,M.Flat(g))*57.29578f-pitch)*b;
    }

    /// 往哪個方向出力最好，給畫面上的箭頭和自動玩家用。
    internal V Best { get { if(hooked==null) return V.Zero; var n=M.Level(hooked.pos-pos); if(hooked.act==Act.Surge) return n; var ut=hooked.heading-n*V.Dot(hooked.heading,n); var s=n*.7f+(ut.LengthSquared()>.01f?V.Normalize(ut)*.7f:V.Zero); return -M.Level(s); } }
}
}
