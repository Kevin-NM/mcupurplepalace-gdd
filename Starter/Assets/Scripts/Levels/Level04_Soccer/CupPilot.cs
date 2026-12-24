using System;

namespace MingChuan.Level04_Soccer
{
/// 自動球員：在規則的複本裡試射、試跑，挑一個行得通的，再照人的手感加上誤差。證明程式與遊戲測試共用。
public sealed class CupPilot
{
    public struct Hand { public float aim,bend,time,react,think; public bool careful; }
    public static readonly Hand Skilled=new(){aim=.10f,bend=.035f,time=.025f,react=.16f,think=.25f,careful=true}, Average=new(){aim=.26f,bend=.09f,time=.060f,react=.28f,think=.7f,careful=true}, Novice=new(){aim=.44f,bend=.16f,time=.105f,react=.42f,think=1.2f};
    struct Plan { public float wait,hold,u,v,bend; public bool ok; public float share; }
    readonly CupSim s, copy; readonly Hand h; readonly Random r; Plan plan; float t, rest; bool ready; int shots=-1; float turn, mx, mz, pressAt=-1; float seenShot=-1; bool sawGold; public int plans, blind;
    public CupPilot(CupSim sim,Hand hand,int seed) { s=sim; h=hand; r=new Random(seed); copy=new CupSim{quiet=true}; }
    float Gauss() => (float)(Math.Sqrt(-2*Math.Log(1-r.NextDouble()))*Math.Cos(2*Math.PI*r.NextDouble()));
    static CupPad Hold(Plan p,float t) { var q=new CupPad{u=p.u,v=p.v,bend=p.bend}; if(t>=p.wait) { q.hold=t<p.wait+p.hold; q.down=t<p.wait+CupSim.Step; } return q; }
    /// 照這個計畫踢，會不會得分。
    bool Try(Plan p)
    {
        copy.CopyFrom(s); int had=copy.Done; int marks=0; foreach(var m in copy.marks) if(m.done) marks++; float time=0, end=p.wait+p.hold+4.5f; while(time<end) { copy.Tick(Hold(p,time)); time+=CupSim.Step; if(copy.mode is Mode.Wait or Mode.Fight or Mode.Guard or Mode.Over or Mode.Clear or Mode.Won) break; } if(copy.mode==Mode.Won) return true; int now=0; foreach(var m in copy.marks) if(m.done) now++; return copy.Done>had || now>marks;
    }
    Plan Search()
    {
        plans++; Plan best=default; int tries=h.careful?90:60; float rush=s.limit>0?.5f:1; for(int i=0;i<tries;i++)
        {
            bool fire=s.part==Part.Warm && s.task>=3 || i%3==2; var p=new Plan{wait=(float)r.NextDouble()*(s.blocks.Length>0?.9f:.2f)*rush,hold=(fire?1.07f:.45f+.35f*(float)r.NextDouble())/(s.part==Part.Rush?1.5f:1)/s.draw,bend=i<8?0:(float)r.NextDouble()*2-1,v=.6f+2.1f*(float)r.NextDouble(),u=((float)r.NextDouble()*2-1)*s.reach*.95f}; if(s.part is Part.Warm or Part.Save) { foreach(var m in s.marks) if(!m.done) { p.u=(m.x-s.aimX)*s.aimRX+(m.z-s.aimZ)*s.aimRZ+((float)r.NextDouble()-.5f)*.5f; p.v=m.y; } } if(s.part==Part.Storm) { int k=r.Next(s.marks.Length); if(s.marks[k].done) continue; p.u=s.marks[k].x-s.aimX+((float)r.NextDouble()*2-1)*3.2f; p.v=s.marks[k].y; }
            if(!Try(p)) continue; p.ok=true; int good=0; const int around=6; for(int k=0;k<around;k++) { var q=p; q.u+=((k&1)==0?1:-1)*.30f*(k<2?1:0); q.v+=((k&1)==0?1:-1)*.25f*(k is 2 or 3?1:0); q.bend+=((k&1)==0?1:-1)*.12f*(k>3?1:0); if(Try(q)) good++; } p.share=good/(float)around; if(!best.ok || p.share>best.share) best=p; if(p.share>=(h.careful?.99f:.6f)) break;
        }
        return best;
    }
    public CupPad Drive()
    {
        const float dt=CupSim.Step; t+=dt; rest-=dt; switch(s.mode)
        {
            case Mode.Aim: case Mode.Finale:
                if(s.kicks!=shots) { shots=s.kicks; ready=false; rest=h.think*(.7f+.6f*(float)r.NextDouble())*(s.limit>0?.45f:1); } if(rest>0 && !ready) return new CupPad{u=0,v=1.5f}; if(!ready) { if(s.mode==Mode.Finale) plan=new Plan{hold=1.2f/s.draw,u=.5f,v=1.8f,bend=.6f,ok=true}; else plan=Search(); if(!plan.ok) { blind++; plan=new Plan{hold=.8f/s.draw,u=0,v=1.6f,bend=.5f}; } plan.u+=h.aim*Gauss()*(s.far?1.1f:1); plan.v=Math.Max(.4f,plan.v+h.aim*.7f*Gauss()); plan.bend=Math.Clamp(plan.bend+h.bend*Gauss(),-1,1); plan.hold=Math.Max(.2f,plan.hold+h.time*Gauss()); t=0; ready=true; }
                if(t>plan.wait+plan.hold+.6f) ready=false; return Hold(plan,t);
            case Mode.Run: ready=false; return Rush();
            case Mode.Guard: ready=false; return Save();
            case Mode.Fight: ready=false; return King();
        }
        ready=false; return new CupPad();
    }
    CupPad Go(float x,float z,float near=.25f) { float dx=x-s.bx,dz=z-s.bz,l=MathF.Sqrt(dx*dx+dz*dz); return l<near?new CupPad():new CupPad{x=dx/l*Math.Min(1,l*1.6f),z=dz/l*Math.Min(1,l*1.6f)}; }
    /// 試九個方向各跑半秒，選沒被撞、又最靠近目的地的。
    CupPad Dodge(float gx,float gz,float ahead)
    {
        turn-=CupSim.Step; if(turn>0) return new CupPad{x=mx,z=mz}; turn=.10f+h.react*.35f; float best=-1e9f; for(int a=0;a<10;a++) { var p=a==8?new CupPad():a==9?Go(gx,gz):new CupPad{x=MathF.Sin(a*MathF.PI/4),z=MathF.Cos(a*MathF.PI/4)}; copy.CopyFrom(s); int had=copy.hearts; float v=0; for(float q=0;q<ahead;q+=CupSim.Step) { copy.Tick(p); if(copy.hearts<had) { v-=60-30*q; break; } } float dx=copy.bx-gx,dz=copy.bz-gz; v-=MathF.Sqrt(dx*dx+dz*dz)*(s.part==Part.Rush?2.2f:.8f); v+=(float)r.NextDouble()*h.react*2; if(v>best) { best=v; mx=p.x; mz=p.z; } } return new CupPad{x=mx,z=mz};
    }
    CupPad Rush() => Dodge(s.landX,s.landZ,.55f);
    CupPad Save()
    {
        if(!s.shotLive) { seenShot=-1; pressAt=-1; return Go(0,s.bz,.4f); } if(seenShot<0) { seenShot=s.shotT; pressAt=s.shotTime-.12f+h.time*1.5f*Gauss(); turn=h.aim*.7f*Gauss(); } if(s.shotT<h.react) return new CupPad(); float dx=s.shotX+turn-s.bx; var p=new CupPad{x=MathF.Abs(dx)<.12f?0:Math.Clamp(dx*2.2f,-1,1)}; if(s.shotT>=pressAt && pressAt>0) { p.act=true; pressAt=-1; } return p;
    }
    CupPad King()
    {
        if(s.gold) { if(!sawGold || s.goldT<CupSim.Step*2) { sawGold=true; pressAt=s.goldTime-.12f+h.time*1.4f*Gauss(); } var p=new CupPad(); if(s.goldT>=pressAt && pressAt>0) { p.act=true; pressAt=-1; } return p; } sawGold=false; return Dodge(0,.6f,.75f);
    }
}
}
