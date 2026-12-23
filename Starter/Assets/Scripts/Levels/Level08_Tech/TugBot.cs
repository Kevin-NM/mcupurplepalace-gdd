using System;
using V=System.Numerics.Vector3;
using M=MingChuan.Level08_Tech.TugMap;

namespace MingChuan.Level08_Tech
{
internal enum Kind { Push, Spin, Ram, Crane, Flip, Core }
internal enum Mode { Parked, Roam, Dizzy, Notice, Charge, Stunned, Hooked, Escape, Off, Fixed, Gather, Stoop }
internal enum Act { Run, Warn, Surge, Tired, Stagger }

/// 一台被紫電池弄壞的機器人（或巨核）在規則裡的樣子。拔河時牠們會掙扎：亂跑、暴衝、喘氣，各有各的脾氣。
internal sealed class TugBot
{
    internal readonly Kind kind; internal readonly string title; readonly TugSim sim;
    internal Mode mode=Mode.Parked; internal Act act;
    internal V pos, vel, heading, home;
    internal Room room;
    internal float yaw, force, actTime, modeTime, spin, progress, swing, lift, stunFor, poleTime=4, dwell;
    internal int notch, side=1, pole, face, cycle;
    internal bool infected=true, cellIn=true, bump;
    internal TugCrate prey;
    internal readonly float radius;

    internal TugBot(TugSim s,Kind k)
    {
        sim=s; kind=k; radius=k==Kind.Ram?.78f:k==Kind.Spin?.74f:k==Kind.Flip?.68f:.62f;
        title=k switch{Kind.Push=>"阿推",Kind.Spin=>"轉轉",Kind.Ram=>"衝衝",Kind.Crane=>"吊吊",Kind.Flip=>"翻翻",_=>"紫霧巨核"};
    }

    internal bool Stunned => mode==Mode.Stunned || mode==Mode.Dizzy;
    internal V Back => M.Turn(yaw,-V.UnitZ);
    /// 會換極的對手：電池要用相反的極才吸得住。
    internal bool Poled => kind==Kind.Flip || kind==Kind.Core && sim.phase==2;
    internal bool Flipping => Poled && poleTime<.9f;
    /// 磁束要抓的位置：電池尾端。
    internal V Grip => kind switch
    {
        Kind.Push => pos+M.Turn(yaw,new(0,.90f,-.74f)),
        Kind.Spin => pos+M.Turn(yaw,new(0,.88f,-.62f)),
        Kind.Ram => pos+M.Turn(yaw,new(0,.89f,-1.06f)),
        Kind.Crane => pos+new V(0,.98f,0),
        Kind.Flip => pos+new V(0,1.42f,0),
        _ => new(sim.coreSway,1.97f,17.9f-1.3f-progress*1.5f)
    };

    internal void Place(V p,float facing) { pos=p; yaw=facing; vel=V.Zero; home=p; }
    internal void Set(Mode m) { mode=m; modeTime=0; }
    internal void Plug(bool good) { cellIn=true; infected=!good; progress=0; notch=0; }

    /// 鉤住時每一步決定牠想往哪裡跑、用多大力。n 是玩家指向牠的方向。
    internal void Drive(V n,float dt)
    {
        actTime-=dt;
        if(actTime<=0) Next();
        V t=new(n.Z,0,-n.X);
        float angle=kind switch { Kind.Spin => 68, Kind.Ram => 18, Kind.Core => 0, Kind.Flip => 40, _ => 32 };
        if(act==Act.Run && kind==Kind.Spin && actTime<.45f) angle=8;  // 換邊前會先頓一下
        V want=M.Turn(angle*side,n);
        if(kind==Kind.Core) want=V.Normalize(n+t*(side*swing));
        else if(kind==Kind.Crane)
        {
            // 只能沿著天花板的軌道左右跑，到底就回頭。
            if(pos.X<M.RailWest+.4f) side=1; else if(pos.X>M.RailEast-.4f) side=-1;
            want=new(side,0,0);
        }
        else
        {
            // 撞到牆就換一邊跑。
            V probe=pos+want*1.1f;
            if(sim.Collide(this,ref probe)>=0 && act!=Act.Stagger) { side=-side; want=M.Turn(MathF.Max(angle,55)*side,n); }
        }
        if(heading.LengthSquared()<=.1f) heading=want; else { heading=V.Lerp(heading,want,1-MathF.Exp(-6*dt)); if(heading.LengthSquared()<1e-4f) heading=want; heading=V.Normalize(heading); }
        float usual=kind switch { Kind.Push => 12.5f, Kind.Spin => 13.5f, Kind.Ram => 15, Kind.Crane => 13.5f, Kind.Flip => 13, _ => 15 };
        float surge=kind switch { Kind.Ram => 29, Kind.Core => 30, _ => 27 };
        force=act switch { Act.Run => usual, Act.Warn => usual*.55f, Act.Surge => surge, Act.Tired => 3.5f, _ => 0 };
        face=act==Act.Surge?4:act==Act.Warn?2:act==Act.Tired?5:act==Act.Stagger?7:sim.strain>.5f?3:2;
        if(kind==Kind.Flip) yaw=TugSim.Toward(yaw,M.YawOf(-n),dt*200);      // 正面朝玩家，現在是哪一極才看得到
        else if(kind!=Kind.Crane && kind!=Kind.Core) yaw=TugSim.Toward(yaw,M.YawOf(n),dt*150);   // 背上的電池一直被拉向玩家
        lift=kind==Kind.Crane?TugSim.Slide(lift,act==Act.Surge?.62f:.94f,dt*2.5f):lift;
    }

    void Next()
    {
        // 跑、預告、暴衝、再跑、喘氣，順序帶一點隨機。
        switch(act)
        {
            case Act.Run:
                if((kind==Kind.Spin || kind==Kind.Crane) && sim.Rnd()<.55f) { side=-side; actTime=sim.Rnd(1.3f,2.0f); return; }
                act=cycle++%2==0?Act.Warn:Act.Tired;
                actTime=act==Act.Warn?.55f:sim.Rnd(1.5f,1.9f);
                break;
            case Act.Warn: act=Act.Surge; actTime=kind==Kind.Ram?1.05f:.9f; break;
            // 第一段被拔出來時會發火暴衝一次，之後才喘氣：一路硬拉到底一定會撞上暴衝。
            case Act.Stagger when notch==1 && kind!=Kind.Core: act=Act.Warn; actTime=.55f; cycle=1; break;
            case Act.Surge: act=Act.Run; actTime=sim.Rnd(1.4f,2.2f); if(sim.Rnd()<.5f) side=-side; break;
            default: act=Act.Run; actTime=sim.Rnd(1.6f,2.4f); if(sim.Rnd()<.4f) side=-side; break;
        }
        if(kind==Kind.Core && act==Act.Tired) actTime*=.8f;
    }

    internal void Hook()
    {
        Set(Mode.Hooked);
        act=Act.Run; actTime=sim.Rnd(1.0f,1.6f); cycle=sim.Rnd()<.5f?0:1; side=sim.Rnd()<.5f?1:-1; heading=V.Zero;
        if(Poled) poleTime=MathF.Max(poleTime,2.2f);
    }
    internal void Stagger(float t) { act=Act.Stagger; actTime=t; }

    /// 紅藍會輪流換。快換之前先轉起來；正在暴衝時不換，兩件事不會同時來。
    internal void Turn(float dt)
    {
        if(!Poled || mode==Mode.Off || mode==Mode.Fixed) return;
        if(mode==Mode.Hooked && (act==Act.Surge||act==Act.Warn) && poleTime<1.0f) { poleTime=1.0f; return; }
        float was=poleTime; poleTime-=dt;
        if(was>=.9f && poleTime<.9f) sim.Tell(News.PoleWarn,Grip,(int)kind);
        if(poleTime>0) return;
        pole=1-pole; poleTime=sim.Rnd(3.8f,5.0f); sim.Tell(News.PoleTurn,Grip,(int)kind,pole);
    }

    /// 沒被鉤住時自己的行動。回傳 true 代表撞到玩家；wall 是撞到什麼。
    internal bool Wander(V player,float dt,out int wall)
    {
        wall=-1; modeTime+=dt;
        V to=player-pos; float up=MathF.Abs(to.Y); to.Y=0; float dist=to.Length(); if(up>1.2f) dist+=20;
        switch(mode)
        {
            case Mode.Roam when kind==Kind.Push:
            {
                // 沿著測試場的圈巡邏，玩家走到前面時會轉身把背藏起來。
                float a=modeTime*.62f;
                Steer(new V(MathF.Sin(a)*2.4f,0,8.6f+MathF.Cos(a)*2.4f)-pos,1.6f,dt);
                float look=M.YawOf(vel);
                if(dist<4.5f && V.Dot(M.Turn(yaw,V.UnitZ),to/MathF.Max(dist,.01f))>-.2f) look=M.YawOf(to);
                if(vel.LengthSquared()>.04f || dist<4.5f) yaw=TugSim.Toward(yaw,look,dt*58);
                face=dist<4.5f?2:0;
                break;
            }
            case Mode.Roam when kind==Kind.Spin:
            {
                // 一邊旋轉一邊直直衝，撞到圍欄反彈，轉太久就暈。
                if(heading.LengthSquared()<.1f) heading=M.Turn(sim.Rnd(0,360),V.UnitZ);
                spin=TugSim.Slide(spin,900,dt*900);
                var next=pos+heading*(3.3f*dt); int hit=sim.Collide(this,ref next);
                if(hit>=0) { heading=M.Turn(sim.Rnd(100,260),heading); bump=true; }
                vel=(next-pos)/dt; pos=next; yaw+=spin*dt; face=4;
                if(modeTime>5.2f) Set(Mode.Dizzy);
                if(dist<radius+.45f) { modeTime=MathF.Min(modeTime,4); return true; }
                break;
            }
            case Mode.Dizzy:
                spin=TugSim.Slide(spin,0,dt*700); yaw+=spin*dt; Drift(6,dt); face=7;
                if(modeTime>3.8f) { Set(Mode.Roam); heading=V.Zero; }
                break;
            case Mode.Roam when kind==Kind.Ram:
                Steer(home-pos,1.2f,dt); yaw=TugSim.Toward(yaw,M.YawOf(to),dt*120); face=2;
                if(modeTime>(M.Flat(home-pos)<.5f?1.0f:3.2f) && dist<16) Set(Mode.Notice);
                break;
            case Mode.Roam when kind==Kind.Crane: Prowl(dt); break;
            case Mode.Roam when kind==Kind.Flip:
            {
                // 在跑道上踱步，跟玩家保持距離，一直炫耀自己會換極。
                float a=modeTime*.7f; V goal=new(-16.6f+MathF.Sin(a)*3.4f,0,11.6f+MathF.Cos(a*1.7f)*1.5f);
                if(dist<3) goal=pos-to/MathF.Max(dist,.01f)*2;
                Steer(goal-pos,1.7f,dt); yaw=TugSim.Toward(yaw,M.YawOf(to),dt*140); face=dist<5?2:0;
                break;
            }
            case Mode.Notice when kind==Kind.Crane:
                // 停在貨箱正上方，夾子喀喀兩下才下來。
                vel=V.Zero; face=2; if(modeTime>.8f) { Set(Mode.Stoop); sim.Tell(News.CraneDrop,pos,0); }
                break;
            case Mode.Stoop:
                vel=V.Zero; lift=TugSim.Slide(lift,1,dt*1.5f); face=9; spin+=dt*40;
                if(prey!=null && lift>=1 && !prey.gone) { prey.vel=V.Zero; prey.pos=new(pos.X,prey.pos.Y,pos.Z); }
                if(modeTime>4.2f) { if(prey!=null && !prey.gone) { prey.carried=true; sim.Tell(News.CrateTaken,prey.pos,0); } Set(Mode.Escape); }
                break;
            case Mode.Notice:
                // 鎖定玩家，原地刨地之後直線衝過去。
                vel=V.Zero; yaw=TugSim.Toward(yaw,M.YawOf(to),dt*(modeTime<.7f?200:40)); face=4;
                if(modeTime>1.05f) { heading=M.Turn(yaw,V.UnitZ); Set(Mode.Charge); }
                break;
            case Mode.Charge:
            {
                float speed=MathF.Min(8.6f,modeTime*22);
                var next=pos+heading*(speed*dt); int hit=sim.Collide(this,ref next);
                vel=heading*speed; pos=next; face=4;
                if(dist<radius+.5f) { Set(Mode.Roam); Retreat(); vel=V.Zero; return true; }
                if(hit>=0 && modeTime>.15f) { wall=hit; Set(Mode.Stunned); stunFor=hit!=9?5.6f:1.1f; vel=heading*-2.5f; }
                break;
            }
            case Mode.Stunned:
                Drift(5,dt); face=7;
                if(modeTime>stunFor) { Set(Mode.Roam); Retreat(); }   // 卡在牆角時先退回空地再衝
                break;
            case Mode.Escape when kind==Kind.Crane:
                // 縮回天花板，手上的貨箱丟回輸送帶。
                lift=TugSim.Slide(lift,0,dt*.8f); face=2; vel.X=TugSim.Slide(vel.X,0,dt*6); pos.X=Math.Clamp(pos.X+vel.X*dt,M.RailWest,M.RailEast);
                if(prey!=null && prey.carried) { prey.pos=new(pos.X,pos.Y-.75f,pos.Z); if(lift<=0) { prey.gone=true; prey=null; } }
                if(modeTime>1.6f && lift<=0) { prey=null; dwell=1.2f; Set(Mode.Roam); }
                break;
            case Mode.Escape:
                // 斷線後先逃開一段，再回去做自己的事。
                Steer(-to,kind==Kind.Push?2.6f:3.4f,dt); yaw=TugSim.Toward(yaw,M.YawOf(vel),dt*240); face=2;
                if(modeTime>1.3f) { Set(kind==Kind.Spin?Mode.Dizzy:Mode.Roam); home=pos; if(kind==Kind.Spin) modeTime=1.6f; }
                break;
            case Mode.Off:
                if(kind==Kind.Crane) { lift=TugSim.Slide(lift,1,dt*2); vel=V.Zero; } else Drift(6,dt);
                face=6;
                break;
            case Mode.Fixed:
            {
                // 修好之後在自己的位置附近晃，看到玩家會開心。
                if(kind==Kind.Crane)
                {
                    lift=TugSim.Slide(lift,sim.CraneLow?.45f:.25f,dt*.9f); V d=home-pos; d.Y=0; float l=d.Length(); if(l>.02f) { vel=d/l*MathF.Min(3.2f,l*3); pos+=vel*dt; } else vel=V.Zero;
                    face=8; spin+=dt*30; break;
                }
                var goal=home+new V(MathF.Sin(modeTime*.4f+(int)kind),0,MathF.Cos(modeTime*.33f+(int)kind))*(sim.phase>=0?.3f:.7f);
                Steer(goal-pos,sim.phase>=0?2.4f:1.2f,dt);
                if(kind==Kind.Spin) yaw+=dt*90; else yaw=TugSim.Toward(yaw,M.YawOf(to),dt*90);
                face=dist<3.5f?9:8;
                break;
            }
            case Mode.Gather:
                if(kind==Kind.Crane) { V d=home-pos; d.Y=0; pos+=d*MathF.Min(1,dt*2); lift=TugSim.Slide(lift,.3f,dt); face=8; break; }
                Steer(home-pos,2.8f,dt);
                yaw=(home-pos).Length()<.2f?TugSim.Toward(yaw,0,dt*180):TugSim.Toward(yaw,M.YawOf(vel),dt*240);
                face=8;
                break;
        }
        if(kind==Kind.Crane) pos.Y=sim.RailTop+(M.RailLow+sim.RailBase-sim.RailTop)*TugSim.Smooth(lift);
        return false;
    }

    /// 吊吊在軌道上找貨箱：誰把貨箱放到牠的軌道下面，牠就忍不住下來夾。
    void Prowl(float dt)
    {
        lift=TugSim.Slide(lift,0,dt*.8f); dwell-=dt; TugCrate best=null; float near=99;
        foreach(var c in sim.crates) if(!c.gone && !c.belt && c.pos.Y<.3f && MathF.Abs(c.pos.Z-M.RailZ)<.95f && c.pos.X>M.RailWest && c.pos.X<M.RailEast && c!=sim.hauled) { float d=MathF.Abs(c.pos.X-pos.X); if(d<near) { near=d; best=c; } }
        face=best!=null?9:0; float goal=best!=null?best.pos.X:-26.1f+5.5f*MathF.Sin(sim.age*.45f);
        float want=Math.Clamp((goal-pos.X)*3,-1,1)*(best!=null?4.0f:1.6f); vel.X=TugSim.Slide(vel.X,want,dt*8); pos.X=Math.Clamp(pos.X+vel.X*dt,M.RailWest,M.RailEast); pos.Z=M.RailZ;
        yaw=TugSim.Toward(yaw,M.YawOf(new V(sim.pos.X-pos.X,0,sim.pos.Z-pos.Z)),dt*90);
        if(best!=null && near<.18f && dwell<=0 && lift<=0) { prey=best; Set(Mode.Notice); sim.Tell(News.CraneSpot,pos,0); }
    }

    void Retreat() => home=new(Math.Clamp(pos.X,-31,-20),0,Math.Clamp(pos.Z,-4.2f,4.6f));
    void Drift(float drag,float dt) { float l=vel.Length(); vel=l<=drag*dt?V.Zero:vel*(1-drag*dt/l); pos+=vel*dt; sim.Collide(this,ref pos); }
    void Steer(V d,float speed,float dt)
    {
        d.Y=0; float l=d.Length(); var want=l>.08f?d/l*MathF.Min(speed,l*3):V.Zero;
        vel=TugSim.MoveTo(vel,want,dt*6); pos+=vel*dt; sim.Collide(this,ref pos);
    }
}

/// 鐵貨箱。塗成紅或藍的那一面決定要吸還是要推。
internal sealed class TugCrate
{
    internal V pos, vel; internal float fall; internal int pole, id; internal Room room; internal bool belt, gone, carried, slotted; internal float age;
}
/// 走廊裡沿著軌道滑的方塊。大箭頭指的方向就是它要去的地方。
internal sealed class TugSlider { internal V from, dir; internal float t, v, length; internal int pole, gate; internal bool set; internal V At => from+dir*(t*length); }
/// 測試跑道的磁力推車，會朝玩家開過來。
internal sealed class TugCart { internal float x, v, z, poleTime; internal int pole, lane; internal bool flips, live, docked, helper; internal V At => new(x,.95f,z); }
/// 巨核噴出來、貼著地滾的霧彈。
internal sealed class TugBall { internal V pos, vel; internal float age; }
}
