using System;
using System.Collections.Generic;
using static MingChuan.Level05_Gym.GymMath;

namespace MingChuan.Level05_Gym
{
/// 自動玩家：照 gym_map.py 的 path 一步一步走。每一步先在複本裡試好幾種起跳時機，挑最寬那段的正中間來跳；
/// 新手會想比較久、時機與方向都抖一點，所以會掉下去。只有證明程式與測試用。
public sealed class GymPilot
{
    public struct Hand { public float think, timing, aim, pause; public bool center; }
    public static readonly Hand Skilled=new(){think=.0f,timing=.012f,aim=1,center=true}, Average=new(){think=.35f,timing=.045f,aim=4,pause=.10f,center=true}, Novice=new(){think=.95f,timing=.085f,aim=7,pause=.35f,center=true};
    /// 證明用：把所有起跳時機都試過，回報最寬的那一段；平常找到夠寬的就停。
    public static bool Thorough;
    struct Plan { public float wait,jump,hold; public bool ok; public float window; }

    readonly GymSim s, copy; readonly Hand hand; readonly Random r; public int step; float t, rest; Plan plan; bool ready; float drift; readonly GymLayout map; int seenFalls=-1, target=-1; public readonly float[] windows; public readonly int[] deaths; public string stuck=""; float since;
    public GymPilot(GymSim sim,Hand h,int seed) { s=sim; map=sim.map; copy=new GymSim(map){quiet=true,easy=sim.easy,touch=sim.touch}; hand=h; r=new Random(seed); windows=new float[map.path.Length]; deaths=new int[map.path.Length]; Array.Fill(windows,-1); step=StepAt(sim.flag); }
    float Gauss() => (float)(Math.Sqrt(-2*Math.Log(1-r.NextDouble()))*Math.Cos(2*Math.PI*r.NextDouble()));

    /// 從第幾面旗子出發，對應 path 的第幾步。
    int StepAt(int flag) { if(flag==0) return 0; var f=map.flags[flag]; int best=0; float near=1e9f; for(int i=0;i<map.path.Length;i++) { var p=map.path[i]; float d=(p.x-f.x)*(p.x-f.x)+(p.z-f.z)*(p.z-f.z)+4*(p.y-f.y)*(p.y-f.y); if(d<near) { near=d; best=i; } } return Math.Min(best+1,map.path.Length-1); }
    int BlockAt(StepData p) { int best=-1; float near=1e9f; for(int i=0;i<map.blocks.Length;i++) { var b=map.blocks[i]; if(MathF.Abs(b.y-p.y)>.6f) continue; float ax=Math.Max(0,MathF.Abs(p.x-b.x)-b.w*.5f), az=Math.Max(0,MathF.Abs(p.z-b.z)-b.d*.5f), d=ax*ax+az*az+.001f*((p.x-b.x)*(p.x-b.x)+(p.z-b.z)*(p.z-b.z)); if(d<near) { near=d; best=i; } } return best; }
    int SpringFrom(GymSim q,StepData p) { int best=-1; float near=1e9f; for(int i=0;i<map.blocks.Length;i++) { var b=map.blocks[i]; if((BlockMode)b.mode is not (BlockMode.Spring or BlockMode.Board)) continue; float d=(q.x-b.x)*(q.x-b.x)+(q.z-b.z)*(q.z-b.z)+(q.y-b.y)*(q.y-b.y); if(d<near) { near=d; best=i; } } return best; }

    // ---------------------------------------------------------------- 一格要按什麼
    static Pad Steer(GymSim q,float tx,float tz,float slow,float turn,bool stop)
    {
        float dx=tx-q.x, dz=tz-q.z, l=MathF.Sqrt(dx*dx+dz*dz); if(l<.05f) return new Pad(); float want=stop?Math.Min(1,l/slow):1; if(stop && q.grounded==false) { float lead=.16f; dx-=q.vx*lead; dz-=q.vz*lead; float m=MathF.Sqrt(dx*dx+dz*dz); want=Math.Min(1,m/slow); l=Math.Max(.01f,m); } float a=MathF.Atan2(dx,dz)+turn*Pi/180; return new Pad{x=MathF.Sin(a)*want,z=MathF.Cos(a)*want};
    }
    /// 往目標的路上，下一塊還沒踩過的彈簧墊。
    int SpringAhead(GymSim q,StepData p) { int best=-1; float near=1e9f, tx=p.x-q.x, tz=p.z-q.z, l=MathF.Sqrt(tx*tx+tz*tz)+.01f; for(int i=0;i<map.blocks.Length;i++) { var b=map.blocks[i]; if((BlockMode)b.mode!=BlockMode.Spring) continue; float a=((b.x-q.x)*tx+(b.z-q.z)*tz)/l; if(a<(q.vy>3?1.8f:-1.2f) || a>l-3) continue; if(a<near) { near=a; best=i; } } return best; }
    (float x,float z) Aim(GymSim q,StepData p,int block) { if(p.act=="flip") { bool blue=q.grounded?!q.blue:q.blue; for(int i=0;i<map.blocks.Length;i++) { var c=map.blocks[i]; if((BlockMode)c.mode==(blue?BlockMode.Blue:BlockMode.Red) && MathF.Abs(c.z-p.z)<.6f && MathF.Abs(c.x-p.x)<3.4f) return (c.x,c.z); } return (p.x,p.z); } if(block<0) return (p.x,p.z); var b=map.blocks[block]; if((BlockMode)b.mode is BlockMode.Slide or BlockMode.Drawer) return (q.blocks[block].x+(p.x-b.x),q.blocks[block].z); return (p.x,p.z); }
    Pad Control(GymSim q,StepData p,int block,Plan m,float time,float turn)
    {
        var (ax,az)=Aim(q,p,block); bool first=time>=m.wait+m.jump && time-GymSim.Step<m.wait+m.jump; float since=time-m.wait-m.jump; switch(p.act)
        {
            case "run": { if(time<m.wait) return new Pad(); var c=Steer(q,ax,az,.8f,turn,true); if(m.jump<9 && first) c.jump=true; c.hold=since>=0 && since<m.hold; return c; }
            case "jump": case "flip": case "float": { if(time<m.wait) return new Pad(); bool lift=since>=0; var c=Steer(q,ax,az,lift?1.0f:.01f,turn,lift); c.jump=first; c.hold=p.act=="float"?since>=0:lift && since<m.hold; if(p.act=="float" && q.y>p.y+1.1f && block<0 && !q.grounded) c.hold=q.vy<0; return c; }
            case "bar": { if(q.move==Move.Hang && time<m.jump) return new Pad(); bool lift=since>=0; var c=Steer(q,ax,az,1f,turn,false); if(time<m.wait) c=new Pad(); c.jump=first; c.hold=lift; return c; }
            case "spring2": { var c0=new Pad(); if(time<m.wait) return c0; int near=SpringAhead(q,p); return near>=0?Steer(q,map.blocks[near].x,map.blocks[near].z,.8f,turn,q.grounded==false):Steer(q,p.x,p.z,1.2f,turn,true); }
            case "spring": case "dunk": { if(time<m.wait) return new Pad(); int k=springs; var b=map.blocks[k]; bool on=!q.grounded && (q.vy>8 || gone); if(on) gone=true; if(!gone) { var c=Steer(q,b.x,b.z,.6f,turn,q.grounded==false); if(q.grounded && b.y>q.y+.36f || first && m.jump<9) { c.jump=first; c.hold=true; } return c; } return Steer(q,p.x,p.z,1.2f,turn,true); }
        }
        return new Pad();
    }
    int springs; bool gone;

    bool Reached(GymSim q,StepData p,int block)
    {
        if(p.act=="bar") return q.move==Move.Hang && MathF.Abs(map.bars[q.bar].z-p.z)<.5f && MathF.Abs(map.bars[q.bar].x-p.x)<1; if(p.act=="dunk") return q.move is Move.Dunk or Move.Won; float d=MathF.Sqrt((q.x-p.x)*(q.x-p.x)+(q.z-p.z)*(q.z-p.z));
        if(p.act=="float" && block<0) return d<p.r && MathF.Abs(q.y-p.y)<1.5f; if(!q.grounded) return false; if(p.act=="flip") return q.ground>=0 && (BlockMode)map.blocks[q.ground].mode is BlockMode.Red or BlockMode.Blue && MathF.Abs(q.z-p.z)<2.4f && MathF.Abs(q.x-p.x)<5; if(p.act is "jump" or "float" or "spring" && block>=0 && q.ground==block) { var m=(BlockMode)map.blocks[block].mode; return m is BlockMode.Slide or BlockMode.Drawer or BlockMode.Sink || d<p.r+1.5f; } return d<p.r && MathF.Abs(q.y-p.y)<.7f;
    }
    /// 在複本裡把一個計畫跑完：成功是 1，中途被打到是 0，掉下去也是 0。
    bool Try(StepData p,int block,Plan m,float limit)
    {
        copy.CopyFrom(s); int hits=copy.hits, falls=copy.falls; bool was=gone; gone=false; float time=0; bool left=false, ok=false; while(time<limit)
        {
            copy.Tick(Control(copy,p,block,m,time,0)); time+=GymSim.Step; if(p.act is "jump" or "flip" or "float" && time>m.wait+m.jump+1.5f*GymSim.Step && time<=m.wait+m.jump+2.5f*GymSim.Step && copy.vy<5 && (block>=0 || copy.move!=Move.Air || p.act!="float")) break; if(copy.hits>hits || copy.falls>falls || copy.move==Move.Sunk) break; if(!copy.grounded) left=true;
            if((p.act=="run" || left) && Reached(copy,p,block)) { ok=true; break; } if(p.act is "jump" or "flip" && left && copy.grounded && time>m.wait+m.jump+.1f && !Reached(copy,p,block)) break;
        }
        gone=was; if(ok && p.act is "jump" or "flip" or "spring" && ok) { for(int i=0;i<18;i++) { copy.Tick(new Pad()); if(copy.move==Move.Sunk || copy.hits>hits) return false; } } return ok;
    }

    Plan Search(StepData p,int block)
    {
        springs=SpringFrom(s,p); if(p.act=="run") { for(int w=0;w<16;w++) { var m=new Plan{wait=w*.22f,jump=99}; if(Try(p,block,m,m.wait+4)) { m.ok=true; m.window=9; return m; } } foreach(float j in new[]{.1f,.25f,.4f,.6f,.8f}) { var m=new Plan{jump=j,hold=.4f}; if(Try(p,block,m,4)) { m.ok=true; m.window=.2f; return m; } } return new Plan{jump=99}; }
        if(p.act is "spring" or "spring2" or "dunk") { for(int w=0;w<14;w++) for(int j=0;j<7;j++) { var m=new Plan{wait=w*.2f,jump=j==0?99:.08f*j,hold=.5f}; if(Try(p,block,m,m.wait+6)) { m.ok=true; m.window=9; return m; } } return new Plan{jump=99}; }
        // 跳躍：每 0.025 秒試一個起跳點，找最長的一段連續成功
        Plan best=default; float limit=p.act=="float"?7:3.2f; int waits=p.wait>0?26:3; const float grid=.025f; for(int w=0;w<waits;w++)
        {
            foreach(float h in p.act is "jump" or "flip"?new[]{.6f,.18f,.05f}:new[]{9f})
            {
                int n=p.act=="bar"?44:36, run=0; for(int j=0;j<=n;j++) { var m=new Plan{wait=w*.2f,jump=(p.act=="bar" && s.move==Move.Hang?.12f:0)+j*grid,hold=h}; bool ok=j<n && Try(p,block,m,m.wait+m.jump+limit); if(ok) run++; else { if(run*grid>best.window+(w>0?.03f:0)) best=new Plan{wait=w*.2f,jump=m.jump-(run+1)*.5f*grid,hold=h,ok=true,window=run*grid}; run=0; } }
            }
            if(!Thorough && best.ok && best.window>=(p.wait>0?.15f:.10f) && (w>=2 || best.window>=.2f)) break;
        }
        return best;
    }

    // ---------------------------------------------------------------- 擂台：引牛衝過來，閃開，趁暈踩下去
    Pad Fight()
    {
        int near=-1; float d=1e9f; for(int i=0;i<s.foes.Length;i++) if(s.Kind(i)==FoeKind.Bull && !s.foes[i].dead) { float q=(s.foes[i].x-s.x)*(s.foes[i].x-s.x)+(s.foes[i].z-s.z)*(s.foes[i].z-s.z)-(s.foes[i].mode==3?60:0); if(q<d) { d=q; near=i; } } if(near<0) return new Pad(); var f=s.foes[near]; float best=-1e9f; Pad pick=default;
        for(int a=0;a<17;a++) { float ang=(a%8)*Pi/4; var move=a==16?new Pad():new Pad{x=MathF.Sin(ang),z=MathF.Cos(ang)}; copy.CopyFrom(s); int hits=copy.hits, falls=copy.falls, beat=copy.beaten; bool jump=a>=8 && a<16; float v=0; for(int i=0;i<100;i++) { var m=move; m.jump=jump && i==0; m.hold=true; if(jump) { float tx=copy.foes[near].x-copy.x, tz=copy.foes[near].z-copy.z, l=MathF.Sqrt(tx*tx+tz*tz)+.01f; if(a==8) { m.x=tx/l; m.z=tz/l; } } copy.Tick(m); if(copy.hits>hits) v-=60-i*.2f; if(copy.falls>falls || copy.move==Move.Sunk) { v-=200; break; } if(copy.beaten>beat) { v+=120-i*.3f; break; } if(copy.hits>hits) break; }
            float cx=copy.x-map.flags[3].x, cz=copy.z-map.flags[3].z-4.6f; v-=(cx*cx+cz*cz)*.05f; if(f.mode==3) v-=MathF.Sqrt((copy.x-f.x)*(copy.x-f.x)+(copy.z-f.z)*(copy.z-f.z))*2; if(v>best) { best=v; pick=move; pick.jump=jump; pick.hold=true; if(a==8) { float tx=f.x-s.x, tz=f.z-s.z, l=MathF.Sqrt(tx*tx+tz*tz)+.01f; pick.x=tx/l; pick.z=tz/l; } } }
        return pick;
    }
    Pad fight; float fightLeft;

    /// 每一步（1/120 秒）叫一次。
    public Pad Drive()
    {
        const float dt=GymSim.Step; if(s.falls+s.hits!=seenFalls) { if(seenFalls>=0 && step<deaths.Length) deaths[step]++; seenFalls=s.falls+s.hits; ready=false; if(s.move!=Move.Sunk) rest=Math.Max(rest,.3f); }
        if(step>=map.path.Length || s.move is Move.Dunk or Move.Won or Move.Sunk) return new Pad(); var p=map.path[step]; since+=dt; if(since>40) stuck=$"step {step} {p.act} at {s.x:F1},{s.y:F1},{s.z:F1} want {p.x},{p.y},{p.z}";
        if(p.act=="fight") { if(s.beaten>=3) { Next(); return new Pad(); } if(s.flag<3 || s.move==Move.Hurt) return new Pad(); fightLeft-=dt; if(fightLeft<=0) { fightLeft=hand.think>0?.12f+hand.think*.12f:.08f; fight=Fight(); fight.jump&=s.grounded; return fight; } fight.jump=false; return fight; }
        if(rest>0) { rest-=dt; if(s.move!=Move.Hang && s.grounded && !Danger()) return new Pad(); if(s.move==Move.Hang) return new Pad(); }
        if(!ready)
        {
            if(s.move is Move.Hurt or Move.Pound || !s.grounded && s.move!=Move.Hang && !(p.act=="float" && step>0 && map.path[step-1].act=="float")) return since>5?Steer(s,p.x+1.6f*MathF.Sin(since),p.z+1.8f*MathF.Cos(since*.7f),1,0,true):Steer(s,p.x,p.z,1,0,true);
            target=p.act=="bar"?-1:p.act=="float" && Hanging(p)?-1:BlockAt(p); plan=Search(p,target); if(!plan.ok) { rest=.2f; if(++fails>12) { fails=0; step=Back(); } return new Pad(); } fails=0; if(windows[step]<0 || plan.window<windows[step]) windows[step]=plan.window;
            t=0; ready=true; gone=false; drift=hand.aim*Gauss(); if(plan.jump<90 && p.act!="run") plan.jump=Math.Max(0,plan.jump+hand.timing*Gauss());
        }
        var c=Control(s,p,target,plan,t,s.grounded||p.act=="run"?drift*.5f:drift); t+=dt; if(Reached(s,p,target) && (p.act=="run" || t>.1f)) { Next(); return c; }
        if(p.act!="run" && s.grounded && t>plan.wait+plan.jump+.35f && !(p.act is "spring" or "spring2" or "dunk" && !gone) || t>plan.wait+9) { ready=false; if(s.grounded && t>.5f) step=Back(); }
        return c;
    }
    int fails; public string Info => $"{(ready?"go":"--")} t{t:0.00} w{plan.wait:0.00} j{plan.jump:0.00} h{plan.hold:0.00} win{plan.window:0.00} rest{rest:0.0}";
    bool Hanging(StepData p) { foreach(var f in map.fans) if((f.x-p.x)*(f.x-p.x)+(f.z-p.z)*(f.z-p.z)<1) return true; return false; }
    bool Danger() { if(s.waving || s.ground<0) return s.waving; var m=(BlockMode)map.blocks[s.ground].mode; return m is BlockMode.Sink or BlockMode.Slide or BlockMode.Drawer or BlockMode.Doomed; }
    void Next() { step++; ready=false; since=0; fails=0; rest=hand.think*(.5f+(float)r.NextDouble())*.5f+(r.NextDouble()<hand.pause?hand.think*1.5f:0); }
    /// 沒照計畫走：從最近、站得到的那一步重新來。
    int Back() { int best=step; float near=1e9f; for(int i=Math.Max(0,step-4);i<=Math.Min(map.path.Length-1,step+1);i++) { var p=map.path[i]; if(p.act is "bar" or "float" && MathF.Abs(p.y-s.y)>1) continue; float d=(p.x-s.x)*(p.x-s.x)+(p.z-s.z)*(p.z-s.z)+6*(p.y-s.y)*(p.y-s.y); if(d<near) { near=d; best=i; } } return near<3?Math.Min(best+1,map.path.Length-1):best; }
    public void Respawned() { if(s.easy) { step=Math.Min(step,map.path.Length-1); int best=StepAt(s.flag); float near=1e9f; for(int i=Math.Max(0,StepAt(s.flag)-1);i<=step;i++) { var p=map.path[i]; if(p.act is "bar" or "spring" or "spring2" or "dunk" || p.act=="float" && BlockAt(p)<0) continue; float d=(p.x-s.x)*(p.x-s.x)+(p.z-s.z)*(p.z-s.z)+6*(p.y-s.y)*(p.y-s.y); if(d<=near) { near=d; best=Math.Min(i+1,step); } } step=best; } else step=StepAt(s.flag); ready=false; rest=hand.think; since=0; }
}
}
