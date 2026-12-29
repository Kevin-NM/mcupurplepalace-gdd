using System;
using System.Collections.Generic;

namespace MingChuan.Level04_Soccer
{
// 04 的規則，不碰 UnityEngine：遊戲、證明程式與測試共用同一份。x 向右、y 向上、z 朝對方球門；球門線在 z=16，兩根門柱在 x=±3.82，橫桿高 3.27。
public enum Part : byte { Warm, Corner, Wall, Rush, Storm, Save, King }
public enum Mode : byte { Wait, Aim, Fly, Run, Guard, Fight, Clear, Over, Finale, Won }
public enum BlockKind : byte { Penguin, Cone, Keeper, Arm, Glove }
public enum MarkKind : byte { Shield, Armor, Ring, Hole }
public enum CupNews : byte { Serve, Ready, Kick, Fire, Bounce, Post, Block, Topple, Break, Clang, Ring, Goal, Miss, Pass, Slide, Tackled, Receive, Lost, Shoot, Fake, Saved, Counter, Conceded, Throw, Spread, Slam, SlamHit, Gold, Return, Rally, Stun, Wake, Hit, KingHurt, Phase, Finale, FinalKick, Clear, Over, Whiff, Heart, Jump }
public struct CupEvent { public CupNews what; public float x,y,z,power; public int id; }
/// 一格的操作。u、v 是準星在瞄準面上的位置；bend 是弧線 -1 到 1；down、act 是這一格剛按下。
public struct CupPad { public float x,z,u,v,bend; public bool down,hold,act; }
public struct Block { public BlockKind kind; public float x,y,z,r,h,homeX,homeZ,swing,period,phase,jump,fallen,spin; public bool on; }
public struct Mark { public MarkKind kind; public float x,y,z,r,swing,period; public bool done; }
public struct Slide { public float x,z,dir,speed,wait; public bool on; }
public struct Purple { public float x,y,z,vx,vz,wait,tx,tz; public bool on; }
public struct Flight { public float x,y,z,vx,vy,vz,ax,ay,az; }

public sealed class CupSim
{
    public const float Step=1/120f, GoalZ=16, PostX=3.82f, Bar=3.27f, BallR=.23f, G=12, Sweet=.92f, SweetEnd=1.24f, MaxBow=4.2f;
    public static readonly string[] Names={"熱身賽","角球戰","企鵝人牆","快攻","暴風雨","換你守門","章魚王"};
    static readonly int[] Need={5,4,4,5,4,5,4};
    public readonly List<CupEvent> news=new(); public bool quiet, frozen;
    /// 練習：用另一套標靶。
    public bool practice;
    public Part part; public Mode mode; public int task, hearts, most, tries, score, streak, bestStreak, misses, kicks, corners, bananas; public float clock, time;
    // 球
    public float x,y,z,vx,vy,vz,ax,ay,az, wind, bow; public bool fire, curling, live, inNet; public float flown; int touches; bool scored; public bool ringed;
    // 瞄準
    public float spotX, spotZ, aimX, aimZ, aimRX, aimRZ, reach, hold, bend, u, v, limit; public bool holding, far;
    // 小熊
    public float bx,bz,bvx,bvz,stun,safe; public bool runs;
    public Block[] blocks=new Block[0]; public Mark[] marks=new Mark[0]; public readonly Slide[] slides=new Slide[5]; public readonly Purple[] balls=new Purple[8];
    // 快攻
    public float passT, passTime, landX, landZ, fromX, fromZ; float slideNext; int passes;
    // 守門
    public int striker; public float shotT, shotTime, shotX, shotY, shotBow, shotFrom, tell; public bool fake, shotLive; int volleys;
    // 章魚王
    public int phase, beat, rally; public float beatLeft, goldT, goldTime, goldX, goldZ, stunLeft, slamX, slamLeft, slamHold, kingX; public bool gold; bool pressed; float pressAt=-9;
    int dice, laid=-1; float wait; Mode next;

    float Dice() { dice=unchecked(dice*1103515245+12345); return ((dice>>16)&0x7fff)/32767f; }
    float Dice(float a,float b) => a+(b-a)*Dice();
    void Tell(CupNews n,float px,float py,float pz,float power=0,int id=0) { if(!quiet) news.Add(new CupEvent{what=n,x=px,y=py,z=pz,power=power,id=id}); }
    public int Goalsneeded => Need[(int)part];
    /// 自由模式的調整：對手快慢、風力、倒數長短、愛心增減、失誤不扣心。
    public float foe=1, gust=1, count=1; public int extra;
    /// 觸控的放寬：蓄力快慢、踢回去的時機、守門站位的寬度。電腦版都是 1。
    public float draw=1, grace=1, wide=1;
    public bool calm;
    public float Ease => MathF.Max(.68f,1-.08f*tries)*foe;

    public void CopyFrom(CupSim s)
    {
        part=s.part; mode=s.mode; task=s.task; hearts=s.hearts; most=s.most; tries=s.tries; score=s.score; streak=s.streak; bestStreak=s.bestStreak; misses=s.misses; kicks=s.kicks; clock=s.clock; time=s.time; x=s.x; y=s.y; z=s.z; vx=s.vx; vy=s.vy; vz=s.vz; ax=s.ax; ay=s.ay; az=s.az; wind=s.wind; bow=s.bow; fire=s.fire; curling=s.curling; live=s.live; inNet=s.inNet; flown=s.flown; touches=s.touches; scored=s.scored; ringed=s.ringed;
        spotX=s.spotX; spotZ=s.spotZ; aimX=s.aimX; aimZ=s.aimZ; aimRX=s.aimRX; aimRZ=s.aimRZ; reach=s.reach; hold=s.hold; bend=s.bend; u=s.u; v=s.v; limit=s.limit; holding=s.holding; far=s.far; bx=s.bx; bz=s.bz; bvx=s.bvx; bvz=s.bvz; stun=s.stun; safe=s.safe; runs=s.runs;
        if(blocks.Length!=s.blocks.Length) blocks=new Block[s.blocks.Length]; Array.Copy(s.blocks,blocks,blocks.Length); if(marks.Length!=s.marks.Length) marks=new Mark[s.marks.Length]; Array.Copy(s.marks,marks,marks.Length); Array.Copy(s.slides,slides,slides.Length); Array.Copy(s.balls,balls,balls.Length);
        passT=s.passT; passTime=s.passTime; landX=s.landX; landZ=s.landZ; fromX=s.fromX; fromZ=s.fromZ; slideNext=s.slideNext; passes=s.passes; striker=s.striker; shotT=s.shotT; shotTime=s.shotTime; shotX=s.shotX; shotY=s.shotY; shotBow=s.shotBow; shotFrom=s.shotFrom; tell=s.tell; fake=s.fake; shotLive=s.shotLive; volleys=s.volleys;
        phase=s.phase; beat=s.beat; rally=s.rally; beatLeft=s.beatLeft; goldT=s.goldT; goldTime=s.goldTime; goldX=s.goldX; goldZ=s.goldZ; stunLeft=s.stunLeft; slamX=s.slamX; slamLeft=s.slamLeft; slamHold=s.slamHold; kingX=s.kingX; gold=s.gold; pressAt=s.pressAt; dice=s.dice; laid=s.laid; goldEarly=s.goldEarly; wait=s.wait; next=s.next; foe=s.foe; gust=s.gust; count=s.count; extra=s.extra; calm=s.calm; draw=s.draw; grace=s.grace; wide=s.wide;
    }

    // ---------------------------------------------------------------- 開一段。失敗重來時心多一顆、對手慢一點
    /// from 是章魚王已經破到第幾階段，重來時不必從頭打。
    public void Begin(Part p,int seed,int again=0,int from=0)
    {
        part=p; tries=again; dice=seed*7919+(int)p*104729+17; task=0; laid=-1; goldEarly=false; most=(p switch{Part.Warm=>5,Part.Storm=>5,Part.Rush=>4,Part.King=>4,_=>4})+Math.Min(again,3); if(extra!=0) most=Math.Clamp(most+extra,1,8); hearts=most; streak=0; clock=0; phase=from; beat=0; rally=0; stun=safe=0; volleys=passes=0; live=false; wind=0; Array.Clear(slides,0,slides.Length); Array.Clear(balls,0,balls.Length); marks=new Mark[0]; blocks=new Block[0]; gold=shotLive=false; stunLeft=slamLeft=slamHold=0; pressAt=-9;
        runs=p is Part.Rush or Part.Save or Part.King; bx=0; bz=p switch{Part.Rush=>-9,Part.Save=>14.7f,Part.King=>.8f,_=>0}; bvx=bvz=0; Lay();
    }
    Block Penguin(float px,float pz,float swing=0,float period=3,float jump=0,float ph=0) => new(){kind=BlockKind.Penguin,x=px,z=pz,homeX=px,homeZ=pz,r=.42f,h=1.82f,swing=swing,period=period/Ease,jump=jump,phase=ph,fallen=-1,on=true};
    Block Cone(float px,float pz) => new(){kind=BlockKind.Cone,x=px,z=pz,homeX=px,homeZ=pz,r=.62f,h=4.4f,period=1,fallen=-1,on=true};
    Block Keeper(float swing,float period) => new(){kind=BlockKind.Keeper,x=0,z=15.3f,homeX=0,homeZ=15.3f,r=.46f,h=1.95f,swing=swing,period=period/Ease,fallen=-1,on=true};
    static Mark Shield(float px,float py,bool armor=false,float swing=0,float pz=15.6f) => new(){kind=armor?MarkKind.Armor:MarkKind.Shield,x=px,y=py,z=pz,r=.72f,swing=swing,period=3.2f};
    /// 準星所在的面：以 (cx,cz) 為中心，面向球。
    void Aim(float sx,float sz,float cx,float cz,float half) { spotX=sx; spotZ=sz; aimX=cx; aimZ=cz; float dx=cx-sx, dz=cz-sz, l=MathF.Sqrt(dx*dx+dz*dz); aimRX=dz/l; aimRZ=-dx/l; reach=half; }

    /// 依目前的進度擺好球、障礙與目標。
    void Lay()
    {
        limit=0; far=false; bend=hold=0; holding=false; ringed=false; inNet=false; switch(part)
        {
            case Part.Warm:
                if(practice)
                {
                    // 練習的標靶和正式的熱身賽擺法不同：先一面大的在正中間，再左右各一面，再繞過一個三角錐，最後鐵盾
                    Aim(0,2.6f,0,15.6f,3.7f); blocks=task==2?new[]{Cone(-.5f,9.4f)}:new Block[0];
                    if(laid!=task) { marks=task switch{0=>new[]{Shield(0,1.6f)},1=>new[]{Shield(-1.8f,1.3f),Shield(1.8f,1.3f)},2=>new[]{Shield(-.8f,1.5f)},_=>new[]{Shield(1.3f,1.6f,true)}}; if(task==0) marks[0].r=1.15f; } laid=task; break;
                }
                Aim(0,1.2f,0,15.6f,3.7f); blocks=task switch{2=>new[]{Cone(0,8.2f)},4=>new[]{Cone(-1.25f,8.0f),Cone(0,8.0f),Cone(1.25f,8.0f)},_=>new Block[0]};
                if(laid!=task) marks=task switch{0=>new[]{Shield(-1.2f,1.5f)},1=>new[]{Shield(-2.6f,2.3f),Shield(2.6f,2.3f)},2=>new[]{Shield(0,1.5f)},_=>new[]{Shield(0,1.7f,true)}}; laid=task; break;
            case Part.Corner:
            {
                float s=task%2==1?-1:1; Aim(14.4f*s,14.2f,1.6f*s,12.6f,4.2f); marks=new[]{new Mark{kind=MarkKind.Ring,x=5.6f*s,y=1.9f,z=11.4f,r=1.05f}};
                blocks=task==0?new[]{Penguin(4.7f*s,15.4f),Penguin(5.0f*s,14.5f)}:task==1?new[]{Penguin(4.6f*s,15.4f),Penguin(5.0f*s,14.5f),Penguin(5.4f*s,13.6f,0,3,1.1f)}:task==2?new[]{Penguin(4.6f*s,15.4f),Penguin(5.0f*s,14.5f,0,2.2f,1.1f),Penguin(5.4f*s,13.6f,0,2.2f,1.1f,.5f),Keeper(1.5f,3.4f)}:new[]{Penguin(4.6f*s,15.4f),Penguin(5.0f*s,14.5f),Penguin(5.4f*s,13.6f),Penguin(5.8f*s,12.7f,0,2.0f,1.2f),Penguin(1.6f*s,13.4f,1.6f,3.6f),Keeper(2.2f,3.0f)}; break;
            }
            case Part.Wall:
                if(task==0) { Aim(0,1.2f,0,GoalZ,3.6f); blocks=Join(Row(4,0,7.4f,.9f,4.6f,0),new[]{Keeper(1.0f,4.0f)}); } else if(task==3) { Aim(-1.5f,-2.5f,0,GoalZ,3.8f); blocks=Join(Row(5,-1.0f,3.6f,.7f,3.6f,1.15f),Join(Row(4,-.4f,10.2f,2.0f,3.2f,0,.5f),new[]{Keeper(2.4f,2.8f)})); } else if(task==1) { Aim(-7,3.2f,0,GoalZ,3.8f); blocks=Join(Row(4,-3.6f,9.4f,0,2.4f,1.15f),new[]{Keeper(1.9f,3.8f)}); } else { Aim(5.4f,-1.6f,0,GoalZ,3.8f); blocks=Join(Row(3,3.3f,5.2f,1.5f,3.6f,0),Join(Row(3,1.5f,10.4f,1.5f,3.6f,1.1f,.5f),new[]{Keeper(2.2f,3.2f)})); } marks=new Mark[0]; break;
            case Part.Rush: marks=new Mark[0]; blocks=new Block[0]; Pass(); return;
            case Part.Storm:
            {
                far=true; float sx=task switch{0=>0,1=>-7,2=>7,_=>-2.5f}; Aim(sx,-9.5f,0,15.7f,4.0f); wind=(task==0?3.4f:task==1?-4.8f:task==2?5.6f:-6.2f)*(.9f+.1f*Ease)*gust; if(marks.Length==0) marks=new[]{Hole(-2.45f,2.2f),Hole(2.45f,2.2f),Hole(-1.25f,1.05f),Hole(1.25f,1.05f)}; blocks=task==0?new Block[0]:Row(task==1?2:3,sx*.55f,1.8f,task==1?.9f:1.2f,4.4f,0); break;
            }
            case Part.Save: Guard(); return;
            case Part.King: Fight(); return;
        }
        x=spotX; y=BallR; z=spotZ; vx=vy=vz=0; live=false; bx=spotX-aimRX*.62f; bz=spotZ-aimRZ*.62f; mode=Mode.Aim; Tell(CupNews.Serve,x,y,z,0,task);
    }
    static Mark Hole(float px,float py) => new(){kind=MarkKind.Hole,x=px,y=py,z=15.8f,r=.98f};
    bool AllDone() { foreach(var m in marks) if(!m.done && m.kind!=MarkKind.Ring) return false; return true; }
    /// 一排企鵝，彼此肩並肩，面向球站。
    Block[] Row(int n,float cx,float cz,float swing,float period,float jump,float ph=0) { var a=new Block[n]; for(int i=0;i<n;i++) { float o=(i-(n-1)*.5f)*.86f; a[i]=Penguin(cx+aimRX*o,cz+aimRZ*o,swing,period,jump,ph); } return a; }
    static Block[] Join(Block[] a,Block[] b) { var c=new Block[a.Length+b.Length]; a.CopyTo(c,0); b.CopyTo(c,a.Length); return c; }

    // ---------------------------------------------------------------- 射門的數學：給定落點、力道與弧線，算出起腳速度
    /// 弧線是固定大小的側向加速度，所以預測線就是真正的路線。bow 是中段往外鼓出幾公尺，正數往右鼓再彎回左邊。
    public static Flight Solve(float px,float py,float pz,float tx,float ty,float tz,float speed,float bow)
    {
        float dx=tx-px,dy=ty-py,dz=tz-pz,l=MathF.Sqrt(dx*dx+dz*dz)+1e-4f,T=l/speed,rx=dz/l,rz=-dx/l,a=-8*bow/(T*T); var f=new Flight{x=px,y=py,z=pz,ax=rx*a,ay=-G,az=rz*a}; f.vx=dx/T-.5f*f.ax*T; f.vy=dy/T-.5f*f.ay*T; f.vz=dz/T-.5f*f.az*T; return f;
    }
    public static bool IsFire(float hold) => hold is >=Sweet and <=SweetEnd;
    public static float Power(float hold) => hold<=SweetEnd?Math.Clamp(hold/Sweet,.2f,1):Math.Max(.62f,1-(hold-SweetEnd)*.9f);
    public float Speed(float h) { float dx=aimX-spotX,dz=aimZ-spotZ,k=MathF.Sqrt(MathF.Sqrt(dx*dx+dz*dz)/14.5f); return (IsFire(h)||mode==Mode.Finale?30:14+8*Power(h))*k; }
    public float Bow(float b,bool hot) { float dx=aimX-spotX,dz=aimZ-spotZ; return Math.Clamp(b,-1,1)*MaxBow*Math.Clamp(MathF.Sqrt(dx*dx+dz*dz)/14.5f,.7f,1.5f)*(hot?.85f:1); }
    /// 現在放開的話，球會怎麼飛。畫面上的預測線也用這個。
    public Flight Preview(float pu,float pv,float b,float h) { pu=Math.Clamp(pu,-reach,reach); pv=Math.Clamp(pv,.28f,3.6f); return Solve(x,y,z,aimX+aimRX*pu,pv,aimZ+aimRZ*pu,Speed(h),Bow(b,IsFire(h))); }
    void Kick()
    {
        var f=Preview(u,v,bend,hold); bool final=mode==Mode.Finale; fire=IsFire(hold)||final; bow=Bow(bend,fire); vx=f.vx; vy=f.vy; vz=f.vz; ax=f.ax; ay=f.ay; az=f.az; live=curling=true; touches=0; scored=false; flown=0; kicks++; holding=false; stun=0; if(final) { mode=Mode.Won; Tell(CupNews.FinalKick,x,y,z,1); score+=500; return; } mode=Mode.Fly; Tell(fire?CupNews.Fire:CupNews.Kick,x,y,z,Power(hold)); hold=0;
    }

    // ---------------------------------------------------------------- 時間
    float carry; public float Blend => carry/Step;
    public float wasX,wasY,wasZ,wasBX,wasBZ;
    public void Advance(float dt,CupPad p)
    {
        if(frozen || dt<=0 || float.IsNaN(dt)) return; carry+=Math.Min(dt,.1f); bool first=true; while(carry>=Step) { carry-=Step; if(carry<Step) { wasX=x; wasY=y; wasZ=z; wasBX=bx; wasBZ=bz; } var q=p; if(!first) q.down=q.act=false; Tick(q); first=false; } if(first && (p.down||p.act)) { lateDown|=p.down; lateAct|=p.act; }
    }
    bool lateDown, lateAct;
    public void Tick(CupPad p)
    {
        if(mode is Mode.Clear or Mode.Over) return; if(lateDown) { p.down=true; lateDown=false; } if(lateAct) { p.act=true; lateAct=false; } if(float.IsNaN(p.x+p.z+p.u+p.v+p.bend)) p=default; const float dt=Step; time+=dt; if(mode!=Mode.Won) clock+=dt; safe-=dt; stun-=dt; float slow=mode==Mode.Aim && part==Part.Rush?.30f:mode==Mode.Finale?.25f:1; Movers(dt*slow);
        switch(mode)
        {
            case Mode.Wait: if(live) Ball(dt); Runner(dt,p); wait-=dt; if(wait<=0) { if(next==Mode.Clear) { mode=Mode.Clear; Tell(CupNews.Clear,0,0,0); } else if(next==Mode.Over) { mode=Mode.Over; Tell(CupNews.Over,0,0,0); } else if(next==Mode.Finale) StartFinale(); else Lay(); } break;
            case Mode.Aim: case Mode.Finale: Aiming(dt,p); break; case Mode.Fly: Ball(dt); break; case Mode.Run: Rush(dt,p); break; case Mode.Guard: Saving(dt,p); break; case Mode.Fight: King(dt,p); break; case Mode.Won: Ball(dt); break;
        }
    }
    void Pause(float s,Mode then) { mode=Mode.Wait; wait=s; next=then; }
    void Aiming(float dt,CupPad p)
    {
        u=p.u; v=p.v; if(part==Part.King && mode==Mode.Aim) { stunLeft-=holding?dt*.25f:dt; if(stunLeft<=0) { Tell(CupNews.Wake,kingX,2,15); Lay(); return; } }
        if(limit>0) { limit-=dt; if(limit<=0) { if(!holding || hold<.12f) hold=.35f; bend=p.bend; Kick(); return; } }
        if(p.down && !holding) { holding=true; hold=0; } if(!holding) return; if(p.hold) { float b=hold; hold+=dt*draw*(part==Part.Rush?1.5f:1); bend=p.bend; if(b<Sweet && hold>=Sweet) Tell(CupNews.Ready,x,y,z); if(mode==Mode.Finale) hold=Math.Min(hold,1.5f); return; }
        if(hold<.12f || mode==Mode.Finale && hold<.9f) { holding=false; hold=0; return; } bend=p.bend; Kick();
    }

    // ---------------------------------------------------------------- 會動的東西
    void Movers(float dt)
    {
        for(int i=0;i<blocks.Length;i++)
        {
            ref var b=ref blocks[i]; if(b.fallen>=0) { b.fallen+=dt; continue; } b.phase+=dt/b.period; float s=MathF.Sin(b.phase*2*MathF.PI); if(b.kind==BlockKind.Penguin) { b.x=b.homeX+aimRX*b.swing*s; b.z=b.homeZ+aimRZ*b.swing*s; if(b.jump>0) { float c=b.phase%1, was=b.y; b.y=c>.55f && c<.85f?b.jump*4*(c-.55f)/.3f*(1-(c-.55f)/.3f):0; if(was<=0 && b.y>0) Tell(CupNews.Jump,b.x,0,b.z,0,i); } }
            else if(b.kind==BlockKind.Keeper) b.x=b.homeX+b.swing*s; else if(b.kind==BlockKind.Arm) b.x=b.homeX+b.swing*s; else if(b.kind==BlockKind.Glove) { b.x=b.homeX+b.swing*s; b.y=1.5f+.9f*MathF.Sin(b.phase*2*MathF.PI*.7f+i*2); }
        }
    }
    static float Seg(float px,float py,float pz,float qx,float qy,float qz,float cx,float cy,float cz,out float k) { float dx=qx-px,dy=qy-py,dz=qz-pz,l=dx*dx+dy*dy+dz*dz; k=l<1e-9f?0:Math.Clamp(((cx-px)*dx+(cy-py)*dy+(cz-pz)*dz)/l,0,1); float ex=px+dx*k-cx,ey=py+dy*k-cy,ez=pz+dz*k-cz; return MathF.Sqrt(ex*ex+ey*ey+ez*ez); }
    void Deflect(float nx,float ny,float nz,float keep) { float d=vx*nx+vy*ny+vz*nz; if(d<0) { vx-=(1+keep)*d*nx; vy-=(1+keep)*d*ny; vz-=(1+keep)*d*nz; } vx*=.62f; vz*=.62f; curling=false; ax=az=0; ay=-G; touches++; }

    void Ball(float dt)
    {
        for(int half=0;half<2 && live;half++)
        {
            float h=dt*.5f, px=x,py=y,pz=z; flown+=h; float wx=curling?wind:0; vx+=(ax+wx)*h; vy+=ay*h; vz+=az*h; x+=vx*h; y+=vy*h; z+=vz*h; if(y<BallR) { y=BallR; if(vy<-1.5f) { Tell(CupNews.Bounce,x,y,z,-vy); vy*=-.52f; } else vy=0; if(curling && flown>.12f) { ax*=.35f; az*=.35f; } vx*=1-.35f*h; vz*=1-.35f*h; }
            if(inNet) { vx*=1-6*h; vz*=1-6*h; if(z>17.4f) { z=17.4f; vz=0; } if(MathF.Abs(x)>PostX-.3f) x=MathF.Sign(x)*(PostX-.3f); continue; }
            if(Hits(px,py,pz)) return; if(mode==Mode.Won) { if(flown>6) live=false; return; }
            if(!scored) { float gone=MathF.Abs(x)>19 || z>19.5f || z<-22 || y>14 || flown>4.2f || touches>0 && flown>1.1f || touches>0 && vx*vx+vz*vz<4 && flown>.5f || part==Part.Save && z<-14?1:0; if(gone>0) Missed(); }
        }
    }
    bool Hits(float px,float py,float pz)
    {
        // 目標
        for(int i=0;i<marks.Length && !scored;i++)
        {
            ref var m=ref marks[i]; if(m.done) continue; if(m.kind==MarkKind.Ring) { if(ringed) continue; float d=Seg(px,py,pz,x,y,z,m.x,m.y,m.z,out _); if(d<m.r-.12f) { ringed=true; Tell(CupNews.Ring,m.x,m.y,m.z,0,i); score+=80; } continue; } if(m.kind==MarkKind.Hole) continue;
            float e=Seg(px,py,pz,x,y,z,m.x,m.y,m.z,out _); if(e>m.r+BallR*.8f) continue; if(m.kind==MarkKind.Armor && !fire) { if(touches==0) { Tell(CupNews.Clang,m.x,m.y,m.z,0,i); Deflect(0,.2f,-1,.4f); } continue; }
            m.done=true; Tell(CupNews.Break,m.x,m.y,m.z,fire?1:0,i); Score(m.x,m.y,false); touches++; scored=true; Deflect(0,.3f,part==Part.Save?1:-1,.35f); if(part==Part.Save || AllDone()) task++; Next(.85f); return true;
        }
        // 障礙
        for(int i=0;i<blocks.Length;i++)
        {
            ref var b=ref blocks[i]; if(!b.on || b.fallen>=0) continue; float top=b.y+b.h-b.r, low=b.y+(b.kind==BlockKind.Glove?-b.r:0)+b.r, cy=b.kind==BlockKind.Glove?b.y:Math.Clamp(y,low,Math.Max(low,top)); float d=Seg(px,py,pz,x,y,z,b.x,cy,b.z,out _); if(d>b.r+BallR) continue;
            if(fire && b.kind is BlockKind.Penguin or BlockKind.Keeper && fire) { int n=0; for(int j=0;j<blocks.Length;j++) if(blocks[j].on && blocks[j].fallen<0 && blocks[j].kind is BlockKind.Penguin or BlockKind.Keeper && (blocks[j].x-b.x)*(blocks[j].x-b.x)+(blocks[j].z-b.z)*(blocks[j].z-b.z)<(b.kind==BlockKind.Keeper?.1f:2.4f)) { blocks[j].fallen=0; blocks[j].spin=blocks[j].x<x?-1:1; n++; } Tell(CupNews.Topple,b.x,1,b.z,n,i); score+=20*n; vx*=.93f; vz*=.93f; if(b.kind==BlockKind.Keeper) fire=false; continue; }
            if(touches>0 && d<b.r) { float nx0=x-b.x,nz0=z-b.z,l0=MathF.Sqrt(nx0*nx0+nz0*nz0)+1e-4f; x=b.x+nx0/l0*(b.r+BallR); z=b.z+nz0/l0*(b.r+BallR); } float nx=px-b.x,ny=b.kind==BlockKind.Glove?py-b.y:0,nz=pz-b.z,l=MathF.Sqrt(nx*nx+ny*ny+nz*nz)+1e-4f; if(touches<6) Tell(CupNews.Block,b.x,y,b.z,0,i); Deflect(nx/l,ny/l+.15f,nz/l,.35f); x=px; y=py; z=pz; return false;
        }
        // 門柱與橫桿
        if(z>GoalZ-1 && pz<GoalZ+.4f) { for(int s=-1;s<=1;s+=2) { float d=Seg(px,py,pz,x,y,z,s*PostX,Math.Clamp(y,0,Bar),GoalZ,out _); if(d<.10f+BallR) { float nx=px-s*PostX,nz=pz-GoalZ,l=MathF.Sqrt(nx*nx+nz*nz)+1e-4f; if(vx*nx+vz*nz<0) { Tell(CupNews.Post,s*PostX,y,GoalZ); Deflect(nx/l,0,nz/l,.55f); x=px; z=pz; } } } float e=Seg(px,py,pz,x,y,z,Math.Clamp(x,-PostX,PostX),Bar,GoalZ,out _); if(e<.10f+BallR && MathF.Abs(x)<PostX) { float ny=py-Bar,nz=pz-GoalZ,l=MathF.Sqrt(ny*ny+nz*nz)+1e-4f; if(vy*ny+vz*nz<0) { Tell(CupNews.Post,x,Bar,GoalZ); Deflect(0,ny/l,nz/l,.55f); y=py; z=pz; } } }
        // 九宮格板
        if(part==Part.Storm && pz<15.8f && z>=15.8f && !scored) { float k=(15.8f-pz)/Math.Max(1e-4f,z-pz),cx=px+(x-px)*k,cy=py+(y-py)*k; if(MathF.Abs(cx)<PostX && cy<Bar) { for(int i=0;i<marks.Length;i++) { ref var m=ref marks[i]; float d=MathF.Sqrt((cx-m.x)*(cx-m.x)+(cy-m.y)*(cy-m.y)); if(!m.done && d<m.r-.08f) { m.done=true; Goal(cx,cy); return true; } } Tell(CupNews.Clang,cx,cy,15.8f,0,-1); Deflect(0,.1f,-1,.4f); z=15.5f; } }
        else if(part is not (Part.Save or Part.Warm) && pz<GoalZ && z>=GoalZ && !scored) { float k=(GoalZ-pz)/Math.Max(1e-4f,z-pz),cx=px+(x-px)*k,cy=py+(y-py)*k; if(MathF.Abs(cx)<PostX-.1f && cy<Bar-.1f) { Goal(cx,cy); return true; } }
        return false;
    }
    void Score(float gx,float gy,bool goal)
    {
        streak++; bestStreak=Math.Max(bestStreak,streak); float side=PostX-MathF.Abs(gx), up=Math.Min(Bar-gy,gy); bool corner=goal && side<1.05f && up<.95f, banana=MathF.Abs(bow)>1.9f; if(corner) corners++; if(banana) bananas++; score+=100+(corner?60:0)+(banana?40:0)+(fire?30:0)+10*Math.Min(streak,10);
    }
    void Goal(float gx,float gy)
    {
        scored=true; inNet=true; Score(gx,gy,true); float side=PostX-MathF.Abs(gx), up=Math.Min(Bar-gy,gy); Tell(CupNews.Goal,gx,gy,GoalZ,(side<1.05f && up<.95f?1:0)+(MathF.Abs(bow)>1.9f?2:0)+(ringed?4:0),task); curling=false; ax=az=0; vy*=.4f;
        if(part==Part.King) { phase++; Tell(CupNews.KingHurt,kingX,2,15,phase); stunLeft=0; Next(1.7f); return; } task++; Next(1.15f);
    }
    void Missed()
    {
        misses++; streak=0; live=false; Tell(CupNews.Miss,x,y,z); if(part is Part.Save or Part.King) { if(part==Part.King) { if(stunLeft>1.4f) { Ready(); return; } Tell(CupNews.Wake,kingX,2,15); } Pause(.5f,Mode.Aim); return; } Hurt(); Next(.55f);
    }
    void Hurt() { if(!calm) hearts--; streak=0; Tell(CupNews.Heart,bx,1,bz,hearts); }
    void Next(float s) { bool won=part==Part.King?false:part==Part.Storm?AllDone():task>=Goalsneeded; Pause(s,hearts<=0?Mode.Over:won?Mode.Clear:part==Part.King && phase>=4?Mode.Finale:Mode.Aim); }
    /// 整份進度，0 到 1，介面用。
    public int Done => part==Part.King?phase:task;

    // ---------------------------------------------------------------- 小熊跑步
    void Runner(float dt,CupPad p)
    {
        if(!runs) return; float l=MathF.Sqrt(p.x*p.x+p.z*p.z); if(l>1) { p.x/=l; p.z/=l; } if(stun>0) p.x=p.z=0; float top=part==Part.Rush?7.4f:6.8f, gx=p.x*top,gz=part==Part.Save?0:p.z*top,ox=gx-bvx,oz=gz-bvz,n=MathF.Sqrt(ox*ox+oz*oz),s=Math.Min(n,58*dt); if(n>1e-5f) { bvx+=ox/n*s; bvz+=oz/n*s; } bx+=bvx*dt; bz+=bvz*dt; var (x0,x1,z0,z1)=part switch{Part.Rush=>(-9f,9f,-13f,4f),Part.Save=>(-3.4f,3.4f,14.7f,14.7f),_=>(-4.6f,4.6f,-2.2f,3.2f)}; bx=Math.Clamp(bx,x0,x1); bz=Math.Clamp(bz,z0,z1);
    }
    /// 準備射門：球停在腳前，準星面對球門。
    void Ready(float half=3.6f) { Aim(bx+.35f,bz+.5f,0,GoalZ,half); x=spotX; y=BallR; z=spotZ; vx=vy=vz=ax=az=0; live=false; holding=false; hold=bend=0; inNet=false; ringed=false; mode=Mode.Aim; }

    // ---------------------------------------------------------------- 快攻：跑到落點接球，閃過肚子滑過來的企鵝，凌空把球彎進去
    void Pass()
    {
        passes++; float s=passes%2==0?-1:1; fromX=11.5f*s; fromZ=Dice(-6,2); float fx,fz; int guard=0; do { fx=Dice(-6.5f,6.5f); fz=Dice(-9,.5f); } while((MathF.Abs(fx-bx)+MathF.Abs(fz-bz)<4.5f || MathF.Abs(fx-bx)+MathF.Abs(fz-bz)>11) && ++guard<30); landX=fx; landZ=fz; passT=0; passTime=(task==0?2.9f:2.45f-.12f*Math.Min(task,3))/Ease; slideNext=task==0?1.1f:.35f; Array.Clear(slides,0,slides.Length); live=false; x=fromX; y=BallR; z=fromZ; mode=Mode.Run; Tell(CupNews.Pass,fromX,.3f,fromZ,passTime,task);
    }
    void Rush(float dt,CupPad p)
    {
        Runner(dt,p); passT+=dt; float k=Math.Clamp(passT/passTime,0,1); x=fromX+(landX-fromX)*k; z=fromZ+(landZ-fromZ)*k; y=BallR+4*4.2f*k*(1-k)+.7f*k; Sliders(dt);
        if(mode!=Mode.Run) return; if(passT<passTime) return; float dx=bx-landX,dz=bz-landZ; if(dx*dx+dz*dz<1.7f*1.7f && stun<=0) { Tell(CupNews.Receive,bx,1,bz); Aim(bx+.3f,bz+.45f,0,GoalZ,3.8f); x=spotX; y=.95f; z=spotZ; Array.Clear(slides,0,slides.Length); limit=2.9f*count; hold=bend=0; holding=false; mode=Mode.Aim; bvx=bvz=0; blocks=Join(Row(task>=2?4:3,spotX+(aimX-spotX)*.36f,spotZ+(aimZ-spotZ)*.36f,task>=1?.5f:0,3.4f,0),new[]{Keeper(task>=3?1.8f:1.1f,3.6f)}); }
        else { Tell(CupNews.Lost,landX,.3f,landZ); Hurt(); live=true; vx=2; vy=3; vz=-3; ax=az=0; ay=-G; curling=false; touches=9; flown=0; scored=true; Next(.8f); }
    }
    void Sliders(float dt)
    {
        slideNext-=dt; if(slideNext<=0 && passT<passTime-.6f) for(int i=0;i<slides.Length;i++) if(!slides[i].on) { float s=Dice()<.5f?-1:1; slides[i]=new Slide{on=true,dir=-s,x=s*12.5f,z=Math.Clamp(bz+(landZ-bz)*Dice(.25f,.85f)+Dice(-.6f,.6f),-12.5f,3.5f),speed=(8.5f+.6f*task)*Ease,wait=.75f}; slideNext=(task==0?1.6f:1.05f-.1f*Math.Min(task,3))/Ease; Tell(CupNews.Slide,slides[i].x,0,slides[i].z,0,i); break; }
        for(int i=0;i<slides.Length;i++) if(slides[i].on) { ref var q=ref slides[i]; q.wait-=dt; if(q.wait>0) continue; q.x+=q.dir*q.speed*dt; if(MathF.Abs(q.x)>13) { q.on=false; continue; } float dx=q.x-bx,dz=q.z-bz; if(MathF.Abs(dx)<.95f && MathF.Abs(dz)<.72f && safe<=0 && stun<=0) { stun=.55f; safe=1.4f; bvx=q.dir*5; Tell(CupNews.Tackled,bx,.5f,bz,0,i); Hurt(); if(hearts<=0) { Next(.8f); return; } } }
    }

    // ---------------------------------------------------------------- 換你守門：看弧線、站對位置，抓準時機把球踢回去
    void Guard()
    {
        blocks=new[]{Penguin(-3.6f,2.4f),Penguin(0,1.4f),Penguin(3.6f,2.4f)}; marks=new Mark[0]; volleys++; mode=Mode.Guard; live=false; shotLive=false; striker=(int)(Dice()*2.999f); fake=task>=2 && Dice()<.4f; tell=(task==0?1.15f:.95f)/Ease; shotX=Dice(-3.0f,3.0f); shotY=Dice(.5f,2.1f); shotBow=(Dice()<.5f?-1:1)*Dice(1.2f,task==0?1.8f:3.0f); shotTime=(task==0?1.45f:1.28f-.06f*Math.Min(task,3))/Ease; shotT=0; shotFrom=(striker-1)*3.6f; x=shotFrom; y=BallR; z=striker==1?2.1f:3.1f; pressAt=-9; bz=14.7f; Tell(CupNews.Serve,x,y,z,0,task);
    }
    /// 對手的球飛到第 t 秒時在哪裡；畫面的預測與自動玩家都用這個。
    public (float x,float y,float z) Shot(float t) { float sz=striker==1?2.1f:3.1f, k=t/shotTime, w=4*k*(1-k); return (shotFrom+(shotX-shotFrom)*k+shotBow*w,BallR+(shotY-BallR)*k+1.2f*w,sz+(15.1f-sz)*k); }
    void Saving(float dt,CupPad p)
    {
        Runner(dt,p); if(p.act||p.down) { if(shotLive) pressAt=shotT; } if(!shotLive) { tell-=dt; if(tell<=0) { if(fake) { fake=false; Tell(CupNews.Fake,shotFrom,1,z,0,striker); striker=(striker+1+(int)(Dice()*1.999f))%3; shotFrom=(striker-1)*3.6f; x=shotFrom; z=striker==1?2.1f:3.1f; tell=.62f/Ease; } else { shotLive=true; shotT=0; Tell(CupNews.Shoot,x,y,z,shotBow,striker); } } return; }
        shotT+=dt; (x,y,z)=Shot(shotT); if(shotT<shotTime) return; shotLive=false; if(MathF.Abs(bx-shotX)>1.12f*wide) { Tell(CupNews.Conceded,shotX,shotY,GoalZ); Hurt(); live=true; inNet=true; vx=0; vy=1; vz=6; ay=-G; ax=az=0; curling=false; touches=9; scored=true; flown=0; Next(.95f); return; }
        float early=shotTime-pressAt; if(early<=.24f*grace) { Tell(CupNews.Counter,bx,1,14.7f,early); Aim(bx,14.4f,0,2.4f,6.4f); x=bx; y=.7f; z=14.4f; mode=Mode.Aim; limit=3.4f*count; hold=bend=0; holding=false; far=false; float s=task%2==0?-1:1; marks=new[]{new Mark{kind=MarkKind.Shield,x=s*(1.2f+1.1f*task),y=1.35f,z=1.0f,r=1.0f}}; blocks=task==0?new[]{Penguin(-s*3.6f,3.4f),Penguin(-s*1.6f,3.4f)}:Join(new[]{Penguin(marks[0].x*.80f+bx*.20f,4.6f),Penguin(marks[0].x*.80f+bx*.20f+.86f,4.6f)},new[]{Penguin(marks[0].x*.80f+bx*.20f-.86f,4.6f)}); }
        else { Tell(CupNews.Saved,bx,1,14.6f); live=true; vx=Dice(-2,2); vy=5; vz=-7; ay=-G; ax=az=0; curling=false; touches=9; scored=true; flown=0; Next(.7f); }
    }

    // ---------------------------------------------------------------- 章魚王
    static readonly string[] Beats={"bbsg","bstbg","tsbtsg","stbstbG"};     // b 紫球 s 三向 p 停一拍 t 觸手拍地 g 金球 G 對抽三次
    void Fight() { blocks=new Block[0]; marks=new Mark[0]; mode=Mode.Fight; gold=false; live=false; beat=0; rally=0; beatLeft=1.0f; stunLeft=0; Array.Clear(balls,0,balls.Length); slamLeft=slamHold=0; if(phase>=4) { StartFinale(); return; } Tell(CupNews.Phase,0,2,15,phase); }
    void King(float dt,CupPad p)
    {
        Runner(dt,p); kingX=1.1f*MathF.Sin(time*.9f*(1+.3f*phase)); if((p.act||p.down)) { if(gold) { if(pressAt<0) pressAt=goldT; } } Purples(dt); if(mode!=Mode.Fight) return;
        if(slamLeft>0) { slamLeft-=dt; if(slamLeft<=0) { slamHold=.5f; Tell(CupNews.SlamHit,slamX,0,4); } } else if(slamHold>0) { slamHold-=dt; if(slamHold>.2f && MathF.Abs(bx-slamX)<.95f) Struck(); if(mode!=Mode.Fight) return; }
        if(gold) { Golden(dt); return; } beatLeft-=dt; if(beatLeft>0) return; string s=Beats[Math.Min(phase,3)]; if(beat>=s.Length) beat=0; char c=s[beat++]; beatLeft=(1.35f-.10f*phase)/Ease;
        switch(c)
        {
            case 'b': Throw(bx,bz,0); break; case 's': for(int i=-1;i<=1;i++) Throw(bx+i*2.5f,bz,i==0?0:i); beatLeft+=.15f; break; case 't': slamX=bx; slamLeft=.95f/Ease; beatLeft+=.35f; Tell(CupNews.Slam,slamX,0,4); break;
            case 'g': case 'G': foreach(var b in balls) if(b.on) { beat--; beatLeft=.15f; return; } gold=true; goldT=0; goldTime=(c=='G'?1.45f:1.6f)/Ease; rally=c=='G'?2:0; pressAt=-9; Tell(CupNews.Gold,kingX,2,14,goldTime,rally); break;
        }
    }
    void Throw(float tx,float tz,int side)
    {
        for(int i=0;i<balls.Length;i++) if(!balls[i].on) { float fx=kingX+side*1.6f, dx=tx-fx, dz=tz-14, l=MathF.Sqrt(dx*dx+dz*dz), v=(12.2f+1.0f*phase)*Ease; balls[i]=new Purple{on=true,x=fx,y=1.6f,z=14,vx=dx/l*v,vz=dz/l*v,wait=.55f/Ease,tx=tx,tz=tz}; Tell(side==0?CupNews.Throw:CupNews.Spread,fx,1.6f,14,0,i); return; }
    }
    void Purples(float dt)
    {
        for(int i=0;i<balls.Length;i++) if(balls[i].on) { ref var b=ref balls[i]; b.wait-=dt; if(b.wait>0) continue; b.x+=b.vx*dt; b.z+=b.vz*dt; b.y=.62f+(1.6f-.62f)*Math.Clamp((b.z-5)/9,0,1); if(b.z<-5) { b.on=false; continue; } float dx=b.x-bx,dz=b.z-bz; if(dx*dx+dz*dz<.70f*.70f && Struck()) b.on=false; if(mode!=Mode.Fight) return; }
    }
    bool Struck() { if(safe>0) return false; safe=1.5f; stun=.35f; Tell(CupNews.Hit,bx,1,bz); Hurt(); if(hearts<=0) Next(1); return true; }
    public float GoldLeft => goldTime-goldT; public const float Window=.19f;
    void Golden(float dt)
    {
        goldT+=dt; float k=Math.Clamp(goldT/goldTime,0,1); if(k<.75f) { goldX=bx; goldZ=bz+.9f; } float side=MathF.Sin(k*MathF.PI)*(phase==0?0:2.2f)*(rally%2==0?1:-1); x=kingX+(goldX-kingX)*k+side; z=14+(goldZ-14)*k; y=1.9f+(.8f-1.9f)*k+1.4f*4*k*(1-k)*.4f; if(pressAt>=0 && goldTime-pressAt>(Window+.05f)*grace && goldT-pressAt>.12f) { Tell(CupNews.Whiff,bx,1,bz); pressAt=-9; safe=Math.Min(safe,0); goldEarly=true; }
        if(pressAt>=0 && goldTime-pressAt<=(Window+.05f)*grace && !goldEarly) { gold=false; streak++; score+=60; if(rally>0) { rally--; gold=true; goldT=0; goldTime=(rally==1?1.15f:.98f)/Ease; pressAt=-9; Tell(CupNews.Rally,x,y,z,goldTime,rally); return; } Tell(CupNews.Return,x,y,z); stunLeft=7.5f/Ease; Tell(CupNews.Stun,kingX,2,15,stunLeft); Ready(3.7f); blocks=phase==0?new[]{Glove(-1.6f,1.0f,3.4f),Glove(1.6f,1.0f,3.0f)}:phase<=2?new[]{Arm(-1.1f,8.2f,.5f+.5f*(phase-1),3.6f),Arm(0,8.2f,.5f+.5f*(phase-1),3.6f),Arm(1.1f,8.2f,.5f+.5f*(phase-1),3.6f),Glove(0,2.2f,3.2f)}:new[]{Arm(-1.6f,6.4f,.9f,3),Arm(-.5f,6.4f,.9f,3),Arm(1.6f,10,.9f,2.7f),Arm(.5f,10,.9f,2.7f),Glove(0,2.4f,2.6f)}; for(int i=0;i<blocks.Length;i++) if(blocks[i].kind==BlockKind.Arm) { float f=(blocks[i].homeZ-spotZ)/(GoalZ-spotZ); blocks[i].homeX+=spotX*(1-f); } return; }
        if(goldT>=goldTime) { gold=false; goldEarly=false; if(MathF.Abs(bx-goldX)<1.0f) Struck(); if(mode==Mode.Fight) { beat=0; beatLeft=.8f; } }
    }
    bool goldEarly;
    Block Glove(float px,float swing,float period) => new(){kind=BlockKind.Glove,x=px,y=1.5f,z=15.0f,homeX=px,homeZ=15.0f,r=.44f,h=.9f,swing=swing,period=period/Ease,phase=px*.13f,fallen=-1,on=true};
    Block Arm(float px,float pz,float swing,float period) => new(){kind=BlockKind.Arm,x=px,z=pz,homeX=px,homeZ=pz,r=.46f,h=3.2f,swing=swing,period=period/Ease,fallen=-1,on=true};
    void StartFinale() { blocks=new Block[0]; bx=0; bz=.4f; Ready(3.3f); mode=Mode.Finale; Tell(CupNews.Finale,0,2,15); }
    public bool Sane() => !float.IsNaN(x+y+z+vx+vy+vz+bx+bz+hold+bend) && MathF.Abs(x)<60 && MathF.Abs(z)<60 && y>-1 && y<60 && MathF.Abs(bx)<20 && hearts>=0 && hearts<=8;
}
}
