using System;
using System.Collections.Generic;
using V=System.Numerics.Vector3;
using M=MingChuan.Level08_Tech.TugMap;

namespace MingChuan.Level08_Tech
{
/// 自動玩家，只給證明與測試用。只用玩家看得到的事做決定，而且晚 react 秒才知道。
internal sealed class TugPilot
{
    /// react 反應時間、turn 轉視角每秒幾度、shake 手抖幾度、think 遇到新狀況要想多久、greedy 暴衝時捨不得放手的機率、lazy 忘記斜拉與猛拽的機率、slip 換錯極的機率
    internal struct Hand { internal float react, turn, shake, think, greedy, lazy, slip; }
    internal static readonly Hand Skilled=new(){react=.20f,turn=420,shake=.5f,think=.5f,greedy=0,lazy=.05f,slip=0};
    internal static readonly Hand Average=new(){react=.32f,turn=240,shake=1.2f,think=2.2f,greedy=.12f,lazy=.35f,slip=.12f};
    internal static readonly Hand Novice=new(){react=.50f,turn=150,shake=2.0f,think=4.4f,greedy=.35f,lazy=.65f,slip=.30f};

    readonly TugSim s; readonly Hand h; readonly Random dice; internal string goal="", doing="";
    struct Seen { internal float t; internal Act act; internal float strain; internal int foe, bot, cart; }
    readonly Queue<Seen> past=new(); Seen now; float wait, flipWait, jx, jy, jitter, stuck, dodge, dodgeFor; V lastPos; float lastAge; bool greedy, lazy; Act mood; Pad pad; float slipFor;

    internal TugPilot(TugSim sim,Hand hand,int seed) { s=sim; h=hand; dice=new Random(seed*7919+13); }
    float R(float a,float b) => a+(b-a)*(float)dice.NextDouble();

    internal Pad Drive()
    {
        float dt=TugSim.Dt; pad=default; flipWait-=dt; dodgeFor-=dt; slipFor-=dt;
        int cart=0; for(int i=0;i<3;i++) cart|=s.carts[i].pole<<i;
        past.Enqueue(new Seen{t=s.age,act=s.hooked!=null?s.hooked.act:Act.Run,strain=s.strain,foe=(int)s.foe,bot=(s.hooked??(s.phase>=0?s.core:s.bots[4])).pole,cart=cart});
        while(past.Count>1 && past.Peek().t<s.age-h.react) now=past.Dequeue();
        if((jitter-=dt)<=0) { jitter=R(.15f,.4f); jx=R(-h.shake,h.shake); jy=R(-h.shake,h.shake); }
        if(s.scene>=0 || s.ferry>=0 || s.won) { pad.hold=false; return pad; }
        if(s.zip>0) { pad.hold=true; return pad; }
        string g=Goal(); if(g!=goal) { goal=g; wait=h.think*R(.5f,1.5f); }
        if(s.hooked!=null) { Tug(); return pad; }
        if(wait>0) { wait-=dt; if(s.phase<0) return pad; }
        Act_(); return pad;
    }

    string Goal()
    {
        if(s.phase>=0) return "boss"+s.phase; string step=s.save.ToString(); if(s.held!=null) return s.held.good?"install":"recycle"; foreach(var b in s.bots) if(b.mode==Mode.Off) return "battery";
        return step+(s.open[1]?"b":"")+(s.save==Save.Crane&&s.open[3]?(s.Stepped?"up":"step"):"")+(s.bridgeDown?"c":"")+(s.save==Save.Well?s.safe.ToString():"")+(s.save==Save.Disc&&s.Fixed(Kind.Spin)?"go":"")+(s.save==Save.Track?s.wave.ToString():"")+(s.save==Save.Flip&&s.Fixed(Kind.Flip)?"home":"");
    }

    // ---------------------------------------------------------------- 手
    float Look(V at)
    {
        var d=at-s.EyeAt; float y=TugSim.Wrap(M.YawOf(d)+jx-s.yaw), p=-MathF.Atan2(d.Y,M.Flat(d))*57.29578f+jy-s.pitch, m=h.turn*TugSim.Dt;
        pad.lookX=Math.Clamp(y*.12f,-m,m); pad.lookY=Math.Clamp(p*.12f,-m,m); return MathF.Sqrt(y*y+p*p);
    }
    void Head(V world,float k=1) { var l=M.Turn(-s.yaw,M.Level(world)); pad.x=l.X*k; pad.y=l.Z*k; }
    /// 走到某個點，被擋住就往旁邊繞。
    bool Walk(V to,float near=.35f)
    {
        var d=to-s.pos; d.Y=0; float l=d.Length(); if(l<near) { stuck=0; return true; }
        d/=l; if(s.age!=lastAge) { float dt=MathF.Min(.1f,s.age-lastAge); lastAge=s.age; if((s.pos-lastPos).Length()<dt*.7f) stuck+=dt; else stuck=MathF.Max(0,stuck-dt*2); lastPos=s.pos; }
        if(stuck>.35f) { stuck=0; dodge=R(0,1)<.5f?70:-70; if(R(0,1)<.3f) dodge*=1.7f; dodgeFor=R(.5f,1.2f); }
        Head(dodgeFor>0?M.Turn(dodge,d):d,MathF.Min(1,l*2+.3f)); return false;
    }
    bool Pole(int want) { if(slipFor>0) return s.pole==want; if(s.pole==want) return true; if(flipWait<=0) { flipWait=h.react+.25f; if(R(0,1)<h.slip) slipFor=.6f; else pad.flip=true; } return false; }
    /// 對準、按住。
    bool Shine(V at,float range,float close=5,bool push=false) { float e=Look(at); bool on=(at-s.EyeAt).Length()<range && e<close+h.shake*1.5f; pad.hold=on||s.beam is Beam.Haul or Beam.Shove or Beam.Hooked; if(s.needRelease || s.beam==Beam.Shove && !push || s.beam==Beam.Haul && push) pad.hold=false; return on; }

    void Tug()
    {
        var b=s.hooked; pad.hold=true; Look(b.Grip); if(now.act!=mood) { mood=now.act; if(mood is Act.Warn) greedy=R(0,1)<h.greedy; if(mood is Act.Run or Act.Tired) lazy=R(0,1)<h.lazy; }
        if(s.finalYank) { pad.space=s.yankCool<=0 && R(0,1)<.05f; return; }
        if(b.Poled && now.bot==s.pole) { Pole(1-now.bot); Head(s.pos-b.pos,.3f); return; }
        if(now.act is Act.Surge or Act.Warn && !greedy || now.strain>.55f) { if(now.strain>.25f) Head(b.pos-s.pos,.8f); return; }
        Head(lazy?s.pos-b.pos:s.Best); if(b.act==Act.Surge && !greedy && now.act==Act.Surge) { pad.x=pad.y=0; }
        if(now.act==Act.Tired && s.yankCool<=0 && !lazy) pad.space=R(0,1)<.08f;
    }

    TugItem Item(bool pad_) { foreach(var i in s.items) if(i.state==(pad_?TugItem.OnPad:TugItem.Loose)) return i; return null; }
    void Act_()
    {
        if(s.phase>=0) { Boss(); return; }
        var gulp=M.Gulp(s.Stage).at; doing="";
        if(s.held!=null)
        {
            if(s.held.state!=TugItem.Held) { Look(s.held.good?s.pos+s.Fwd:s.GulpMouth); return; }
            V at=s.GulpMouth; TugBot off=null; if(s.held.good) { foreach(var b in s.bots) if(b.mode==Mode.Off) off=b; if(off==null) return; at=off.Grip; }
            float e=Look(at), d=M.Flat(at-s.pos); doing="throw"; if(d<1.6f) { Head(s.pos-(off!=null?off.pos:at)); return; } if(d>(s.held.good?6:7)) Walk(at,1); if(e<3.5f+h.shake && d<(s.held.good?9:10)) pad.press=pad.hold=R(0,1)<.06f; return;
        }
        var got=Item(true)??Item(false); if(got!=null) { V at=got.pos+new V(0,.15f,0); doing="fetch"; if(M.Flat(at-s.pos)>6) Walk(at,2); Shine(at,8.6f,3); return; }
        foreach(var b in s.bots) if(b.mode==Mode.Off) { Look(s.GulpMouth); if(M.Flat(gulp-s.pos)>6) Walk(gulp,3); return; }
        switch(s.save)
        {
            case Save.Lab: { var b=s.bots[0]; if(b.mode!=Mode.Roam) { Look(b.Grip); return; } if(s.Refuse(b)==0 && M.Flat(b.pos-s.pos)<7.5f) { Shine(b.Grip,8.8f,3); if(M.Flat(b.pos-s.pos)>4) Walk(b.pos,3); } else { Look(b.Grip); var o=M.Level(s.pos-b.pos); float turn=TugSim.Wrap(M.YawOf(b.Back)-M.YawOf(o)); Walk(b.pos+M.Turn(Math.Clamp(turn,-55,55),o)*3.0f); } break; }
            case Save.Teach:
                if(!s.open[0]) return;
                if(s.pos.X>-9.6f || s.pos.X<-10.9f && !s.sliders[0].set) { Look(new(-14,1.3f,5.5f)); Walk(new(-10.0f,0,5.8f)); return; }
                if(!s.sliders[0].set) { if(Pole(1-s.sliders[0].pole)) Shine(s.sliders[0].At,7.5f); else Look(s.sliders[0].At); return; }
                if(s.pos.X>-12.0f && !s.sliders[1].set) { Look(s.sliders[1].At); Walk(new(-12.2f,0,5.6f)); return; }
                if(!s.sliders[1].set) { if(Pole(s.sliders[1].pole)) Shine(s.sliders[1].At,7.5f,5,true); else Look(s.sliders[1].At); return; }
                Look(new(-22,1.4f,5.4f)); Walk(new(-18.4f,0,5.5f)); break;
            case Save.Ram: RamPlan(); break;
            case Save.Crane: if(s.open[3]) Step(); else if(!s.Fixed(Kind.Crane)) CranePlan(); else Look(new(-34,1,-4)); break;
            case Save.Well: Well(); break;
            case Save.Disc:
                if(!s.Fixed(Kind.Spin)) { var b=s.bots[1]; if(b.Stunned) { Shine(b.Grip,8.8f,4); if(M.Flat(b.pos-s.pos)<1.9f) Head(s.pos-b.pos); } else { Look(b.pos+new V(0,.8f,0)); if(M.Flat(b.pos-s.pos)<2.2f) Walk(new V(-46.5f,0,6)*2-b.pos,.5f); } return; }
                if(s.ferry<0 && s.pos.Y>2) { if(!s.FerryReady) { Look(s.Hanger); return; } if(M.Flat(s.Hanger-s.pos)<1.2f) Walk(new(-46.5f,0,6)); if(Pole(1-TugSim.FerryPole)) Shine(s.Hanger,11.5f); else Look(s.Hanger); return; }
                Look(new(-30,1.4f,11.6f)); Walk(new(-36.8f,0,11.6f)); break;
            case Save.Track: Track(); break;
            case Save.Flip:
            { var b=s.bots[4]; if(s.Fixed(Kind.Flip)) { Look(new(-4,1.4f,11.6f)); if(s.open[5]) Walk(new(-7.8f,0,11.6f)); return; } if(Pole(1-now.bot)) { Shine(b.Grip,9.0f,4); if(M.Flat(b.pos-s.pos)>7) Walk(b.pos,4); } else Look(b.Grip); break; }
        }
    }

    TugCrate last;
    TugCrate Closest(Func<TugCrate,float> cost) { var c=Nearest(cost); last=c; return c; }
    TugCrate Nearest(Func<TugCrate,float> cost) { TugCrate best=null; float low=1e9f; foreach(var c in s.crates) if(!c.gone&&!c.carried&&!c.slotted) { float k=cost(c)-(c==last?3:0); if(k<low) { low=k; best=c; } } return best; }
    void RamPlan()
    {
        var b=s.bots[2]; if(b.mode==Mode.Parked) return;
        if(b.Stunned) { if(M.Flat(b.pos-s.pos)>6) Walk(b.pos,3); var side=b.pos+b.Back*3.0f; Shine(b.Grip,8.8f,4); if(s.beam!=Beam.Seek || (side-s.pos).Length()>1.2f) Walk(side,1); return; }
        // 找最近的貨箱，站到它後面；太遠就用磁束把它拉過來
        var c=Closest(q=>q.belt?99:M.Flat(q.pos-s.pos)+(q.pos.X<-32?6:0)); if(c==null) return; var away=M.Level(c.pos-b.pos); var spot=c.pos+away*1.75f; Look(b.pos+new V(0,.8f,0)); Walk(spot,.25f);
    }
    void CranePlan()
    {
        var b=s.bots[3]; if(b.mode is Mode.Stoop or Mode.Hooked && s.Refuse(b)==0) { if(M.Flat(b.pos-s.pos)<1.6f) Head(s.pos-b.pos); Shine(b.Grip,9,4); if(M.Flat(b.pos-s.pos)>7) Walk(b.pos,5); return; }
        if(b.mode is Mode.Notice or Mode.Stoop) { Look(b.Grip); if(M.Flat(b.pos-s.pos)>6) Walk(b.pos,4); else if(M.Flat(b.pos-s.pos)<2.4f) Head(s.pos-b.pos); return; }
        foreach(var c in s.crates) if(c!=s.hauled && !c.belt && !c.gone && !c.carried && MathF.Abs(c.pos.Z-M.RailZ)<.9f && c.pos.X>M.RailWest && c.pos.X<M.RailEast) { Look(b.pos); if(M.Flat(c.pos-s.pos)<2.6f) Head(s.pos-c.pos); return; }
        var t=s.hauled??Closest(q=>q.belt?14:M.Flat(q.pos-s.pos)+(q.pos.X<M.RailWest||q.pos.X>M.RailEast?9:0)); if(t==null) return;
        if(s.hauled==t && MathF.Abs(t.pos.Z-M.RailZ)<.45f && !t.belt) { pad.hold=false; return; }
        float sign=t.pos.Z>M.RailZ?1:-1; var stand=new V(Math.Clamp(t.pos.X,-31,-20.5f),0,M.RailZ-sign*2.0f); if(s.hauled==null && !Walk(stand,.6f)) { Look(t.pos+new V(0,.35f,0)); return; }
        if(Pole(1-t.pole)) Shine(t.pos+new V(0,.35f,0),9.6f); else Look(t.pos);
    }
    void Step()
    {
        if(s.Stepped) { if(s.pos.X>-33.0f && s.pos.Y<.4f && !(MathF.Abs(s.pos.Z+4)<.5f)) { Look(new(-40,1.5f,-4)); Walk(new(-31.6f,0,-4)); return; } Look(new(-44,1.5f,-4)); Walk(new(-39.8f,0,-4)); return; }
        var c=s.hauled??Closest(q=>q.belt?99:M.Flat(q.pos-M.Slot)+M.Flat(q.pos-s.pos)*.3f); if(c==null||c.belt) { Look(new(-26,.7f,-6)); Walk(new(-26,0,-2)); if(c!=null&&Pole(1-c.pole)) Shine(c.pos+new V(0,.35f,0),9); return; }
        var line=M.Level(c.pos-M.Slot); float d=M.Flat(c.pos-M.Slot); if(d<.3f) line=V.UnitX; var spot=c.pos+line*2.1f; if(spot.Z<-5.8f) spot.Z=-5.8f;
        // 貼在輸送帶旁邊的先拉出來，不然沒地方站
        if(c.pos.Z<-5.0f && d>1.6f) { if(s.hauled==null && !Walk(new(c.pos.X+.6f,0,-2.0f),.5f)) { Look(c.pos); return; } if(Pole(1-c.pole)) Shine(c.pos+new V(0,.35f,0),9); else Look(c.pos); return; }
        // 推歪了就放開重新站位
        var to=M.Level(M.Slot-c.pos); var push=M.Level(c.pos-s.pos); bool straight=V.Dot(to,push)>(d<1.6f?.93f:.985f); if(s.hauled!=null && !straight) { pad.hold=false; return; }
        if(s.hauled==null && (!straight || M.Flat(c.pos-s.pos)<1.3f)) { Walk(spot,.2f); Look(c.pos+new V(0,.35f,0)); return; }
        if(Pole(c.pole)) { Shine(c.pos+new V(0,.35f,0),9,5,true); if(M.Flat(c.pos-s.pos)>3.5f) Walk(c.pos,2.5f); } else Look(c.pos);
    }
    void Well()
    {
        if(!s.bridgeDown && !(s.safe is M.PostPlat or M.HighPlat)) { if(s.pos.X<-41.2f) Walk(new(-40.6f,0,-4.2f)); if(Pole(1-TugSim.BridgePole)) { Shine(s.BridgeTip,9.6f); if(s.beam==Beam.Haul && s.pos.X<-39.2f) Head(V.UnitX); } else Look(s.BridgeTip); return; }
        if(s.safe is M.EntryPlat or M.FarPlat && s.pos.X>-47.5f) { Look(new(-52,1.6f,-4.2f)); Walk(new(-49.2f,0,-4.2f)); return; }
        if(s.sledDocked) { Look(new(-46.5f,3.6f,5)); Walk(new(-46.5f,0,s.pos.X<-47.2f||s.pos.X>-45.8f?11.3f:7.4f),.3f); return; }
        if(s.safe==M.HighPlat || s.riding) { if(!s.riding) { Look(new(-46,3.6f,11.3f)); Walk(new(M.SledFrom,0,M.SledZ)); return; } if(Pole(TugSim.SledPole)) Shine(M.SledPlate,13.5f,5,true); else Look(M.SledPlate); return; }
        int i=s.safe==M.PostPlat?1:0; if(i==0 && !(s.pos.X<-47.6f&&s.pos.Z>-3.2f)) { Look(M.Rings[0].at); Walk(new(-50.0f,0,-2.6f),.4f); return; }
        if(Pole(1-M.Rings[i].pole)) Shine(M.Rings[i].at,12.5f); else Look(M.Rings[i].at);
    }
    void Track()
    {
        if(s.open[4]) { Look(new(-14,1.4f,11.6f)); Walk(new(-23.4f,0,11.6f)); return; }
        if(s.pos.X<-37.0f) { Look(new(-26,1,11.6f)); Walk(new(-34.5f,0,11.6f)); return; }
        TugCart near=null; for(int i=0;i<3;i++) { var c=s.carts[i]; if(c.live&&!c.docked&&!c.helper&&(near==null||c.x-(c==s.carted?1.5f:0)<near.x)) near=c; }
        if(near==null) { Look(new(-26,1,11.6f)); Walk(new(-34.2f,0,11.6f),.5f); return; }
        int seen=near.flips?now.cart>>near.lane&1:near.pole; if(Pole(seen)) Shine(near.At,15.5f,5,true); else { Look(near.At); if(s.carted!=null) pad.hold=false; }
        if(s.pos.X>-32.5f) Head(-V.UnitX,.8f); else if(near.x-s.pos.X<3.2f && MathF.Abs(near.z-s.pos.Z)<1.2f) Head(new(0,0,s.pos.Z>11.6f?-1:1));
    }
    void Boss()
    {
        var foe=(Foe)now.foe; var mouth=M.Mouth;
        if(s.moored>=0) { Shine(s.PillarAt(s.moored),14); return; }
        if(foe is Foe.Breath or Foe.Inhale && s.foe is Foe.Breath or Foe.Inhale)
        {
            if(wait>h.think*.6f) return; int best=-1; float low=1e9f; for(int i=0;i<4;i++) if(!M.Blocked(s.pos,M.Pillars[i],Room.Lab,i)) { float d=M.Flat(M.Pillars[i]-s.pos)+(s.PillarPole(i)==s.pole?6:0)+(i>1?1:0); if(d<low) { low=d; best=i; } }
            if(best<0) { Walk(new(0,0,6)); return; } if(Pole(1-s.PillarPole(best))) Shine(s.PillarAt(best),10.4f); else Look(s.PillarAt(best)); return;
        }
        if(foe is Foe.Open && s.foe==Foe.Open)
        {
            if(wait>0) return; int i=s.plate[0]>=1?1:s.plate[1]>=1?0:TugSim.PlatePole(0)!=s.pole?0:1; if(Pole(1-TugSim.PlatePole(i))) Shine(s.PlateAt(i),12.5f,4); else Look(s.PlateAt(i)); if(s.pos.Z<5 || MathF.Abs(s.pos.X)>5) Walk(new(0,0,8)); return;
        }
        if(foe is Foe.Bare or Foe.Choke or Foe.Duel && s.foe is Foe.Bare or Foe.Choke or Foe.Duel)
        {
            if(wait>0) return; if(s.phase==2 && !Pole(1-now.bot)) { Look(s.core.Grip); return; } if(M.Blocked(s.pos,new(0,0,17.3f),Room.Lab)) Walk(new(0,0,7)); if(s.pos.Z<6) Walk(new(0,0,8.2f)); Shine(s.core.Grip,12.4f); return;
        }
        if(s.phase!=1) { var c=Closest(q=>q.room!=Room.Lab?99:M.Flat(q.pos-s.pos)); if(c!=null) { Look(mouth); Walk(c.pos+M.Level(c.pos-mouth)*1.55f,.2f); return; } }
        Look(mouth); Walk(new(0,0,7.4f),.6f);
    }
}
}
