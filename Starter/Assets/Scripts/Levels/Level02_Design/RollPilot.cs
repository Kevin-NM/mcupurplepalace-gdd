using System;
using System.Collections.Generic;
using System.Numerics;

namespace MingChuan.Level02_Design
{
    /// 自動駕駛：證明每一段都過得了，也給測試機器人用。遊戲本身不會用到。
    /// calm 是多久才想一次下一步（秒），lazy 是放空不推的時間比例，sloppy 是方向誤差（弧度）。
    public sealed class RollPilot
    {
        readonly RollSim sim; readonly Random dice; readonly float calm,lazy,sloppy; readonly bool dashes; RollThing target; float think,giveUp,wander; Vector3 aim,last; Vector2 steer; readonly Dictionary<int,float> avoid=new(); float clock,off,since;
        public string Mood=""; public string Target => target==null?"-":$"{target.kind.name} {target.pos.X:F2} {target.pos.Z:F2}"; public bool Greedy;      // Greedy：夠大了也不走，把這一段吃光
        public RollPilot(RollSim s,int seed,float calm=.10f,float lazy=0,float sloppy=.05f,bool dashes=false) { sim=s; dice=new Random(seed); this.calm=calm; this.lazy=lazy; this.sloppy=sloppy; this.dashes=dashes; }

        public Vector2 Steer(float dt,out bool dash)
        {
            clock+=dt; think-=dt; giveUp-=dt; wander-=dt; off-=dt; dash=false; if(sim.Hopping) return steer;
            if(think<=0)
            {
                think=calm*(float)(.6+.8*dice.NextDouble()); off=dice.NextDouble()<lazy?think:0; if((sim.pos-last).Length()>sim.radius*.8f) { last=sim.pos; giveUp=1.4f; }
                if(giveUp<=0) { if(target!=null) avoid[target.index]=clock+9; target=null; giveUp=1.4f; wander=.55f+(float)dice.NextDouble()*.5f; float a=(float)dice.NextDouble()*6.283f; aim=sim.pos+new Vector3(MathF.Cos(a),0,MathF.Sin(a))*sim.radius*9; }
                if(wander<=0) Plan();
                var d=aim-sim.pos; d.Y=0; var v=new Vector3(sim.vel.X,0,sim.vel.Z); float l=d.Length(); if(l>1e-5f) d/=l;
                // 目標不在正前方時先收速度，免得繞著它轉
                var side=v-d*Vector3.Dot(v,d); var w=d*RollSim.Pace(sim.Size)-side*1.6f; w.Y=0; float n=w.Length(); if(n>1e-5f) w/=n; float e=(float)(dice.NextDouble()*2-1)*sloppy; steer=new(w.X*MathF.Cos(e)-w.Z*MathF.Sin(e),w.X*MathF.Sin(e)+w.Z*MathF.Cos(e)); dash=dashes && l>sim.Size*6 && dice.NextDouble()<.15;
            }
            return off>0?default:steer;
        }

        void Plan()
        {
            if(sim.Open && !Greedy) { Exit(); return; } Mood="eat";
            if(target!=null && target.state==RollState.Down && target.Need<=sim.Size && !(avoid.TryGetValue(target.index,out float u) && u>clock)) { if(clock-since>4.5f) avoid[target.index]=clock+12; else { aim=target.pos; return; } }
            since=clock; target=null; float best=0; foreach(var t in sim.world.things)
            {
                if(t.state!=RollState.Down || t.stage!=sim.stage && !(sim.stage==1 && t.index==sim.world.data.desk) || t.Need>sim.Size || avoid.TryGetValue(t.index,out float until) && until>clock) continue; if(t.on>=0 && t.pos.Y-Under(t)>sim.Size*.9f) continue; if(sim.stage==1 && t.index==sim.world.data.ramp) continue;
                var d=t.pos-sim.pos; float far=new Vector2(d.X,d.Z).Length()+sim.radius*1.5f; float ratio=t.Need/sim.Size; float s=ratio*ratio*ratio/far*(.8f+.4f*(float)dice.NextDouble()); if(Blocked(t.pos)) s*=.12f; if(s>best) { best=s; target=t; }
            }
            if(target!=null) aim=target.pos; else if(Greedy) { Mood="done"; float a=clock*.7f; aim=sim.pos+new Vector3(MathF.Cos(a),0,MathF.Sin(a))*sim.radius*8; } else { float a=clock*.7f; aim=sim.pos+new Vector3(MathF.Cos(a),0,MathF.Sin(a))*sim.radius*8; }
        }
        float Under(RollThing t) => sim.world.things[t.on].pos.Y;

        /// 直線上有沒有還太大的東西擋著。
        bool Blocked(Vector3 to)
        {
            var d=to-sim.pos; d.Y=0; float l=d.Length(); if(l<1e-4f) return false; d/=l; foreach(var t in sim.world.things)
            {
                if(t.state!=RollState.Down || t.Need<=sim.Size || t.index==sim.world.data.desk) continue; var q=t.pos-sim.pos; q.Y=0; float along=Vector3.Dot(q,d); if(along<0 || along>l) continue; float side=(q-d*along).Length(); if(side<sim.radius+MathF.Min(t.kind.half[0],t.kind.half[2])) return true;
            }
            return false;
        }
        void Exit()
        {
            Mood="exit"; var p=sim.pos;
            if(sim.stage==0) aim=p.Z>-4.9f && MathF.Abs(p.X+2.5f)<.25f?new(-2.5f,0,-1):new(-2.5f,0,-4.88f);
            else if(sim.stage==1) aim=MathF.Abs(p.X)<1.2f && p.Z>7?new(0,0,20):new(0,0,8.6f); else aim=sim.world.things[sim.world.data.sculpture].pos;
        }
    }
}
