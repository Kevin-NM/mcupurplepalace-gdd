using System;
using System.Collections.Generic;

namespace MingChuan.Level17_FinalBoss
{
/// 決戰的規則本體，不依賴 Unity：小熊的身體、每一種招式的預告與落點、打回去的時機判定。
/// local_test/BeastProof 直接編譯這一份檔案，用大量隨機對局確認每一套招式都躲得掉。
internal enum Shape { Disc, Ring, Bar }
internal enum Look { Ball, Stamp, Wave, Pencil, Line, Sheet, Bell }
internal enum Move { Slam, Twin, Toss, Stamp, Roll, Line, Rain, Alarm }
internal enum Grade { Miss, Pass, Good, Perfect }

internal sealed class Hazard
{
    internal Shape shape; internal Look look;
    internal float x, z, r, warn, age, speed, half, height, span, lockAt, reach=30, life=.45f;
    internal bool sideways, landed, dead; internal int id, dir=1;
    /// 還沒落地前的進度，0 到 1，畫面上的圓圈就照這個收滿。
    internal float Fill => warn<=0?1:Math.Min(1,age/warn);
    internal bool Live => age>=warn && !dead;

    internal void Tick(float dt,Runner hero)
    {
        if(shape==Shape.Disc && lockAt>0 && age<lockAt)
        {
            // 跟著人跑，鎖定後就不再動。
            float k=1-(float)Math.Exp(-9*dt); x+=(hero.x-x)*k; z+=(hero.z-z)*k;
        }
        age+=dt;
        if(age<warn) return;
        landed=true;
        if(shape==Shape.Disc) { if(age>warn+life) dead=true; return; }
        r+=speed*dt; if(r>reach) dead=true;
    }

    /// 這一刻會不會打到站在這裡、離地 y 的小熊。
    internal bool Hits(float px,float py,float pz,float body=Runner.Body)
    {
        if(age<warn || dead) return false;
        switch(shape)
        {
            case Shape.Disc: if(age>warn+.10f) return false; { float dx=px-x, dz=pz-z, R=r+body*.35f; return dx*dx+dz*dz<R*R && py<height; }
            case Shape.Ring: { float dx=px-x, dz=pz-z, d=(float)Math.Sqrt(dx*dx+dz*dz); return Math.Abs(d-r)<half+body*.4f && py<height; }
            default:
                float along=sideways?pz-z:px-x, across=(sideways?px:pz)-Front;
                return Math.Abs(across)<half+body*.4f && Math.Abs(along)<span+body*.4f && py<height;
        }
    }
    /// 橫桿現在推進到哪裡。從起點沿 dir 方向前進。
    internal float Front => (sideways?x:z)+dir*r;
}

/// 小熊的身體。跑、輕按小跳、按住大跳。
internal sealed class Runner
{
    internal const float Body=.42f, Speed=6.6f, Leap=8.3f, Fall=21, Edge=11.2f;
    internal float x, y, z, vx, vz, vy, buffer, grace;
    internal bool grounded=true, jumped, landed;
    bool rising;
    internal void Place(float px,float pz) { x=px; z=pz; y=vx=vz=vy=buffer=0; grounded=true; rising=false; }
    internal void Step(float dt,float ix,float iz,bool press,bool hold,float pace=1)
    {
        jumped=landed=false;
        float n=(float)Math.Sqrt(ix*ix+iz*iz); if(n>1) { ix/=n; iz/=n; }
        float k=dt*(grounded?70:44), tx=ix*Speed*pace-vx, tz=iz*Speed*pace-vz, d=(float)Math.Sqrt(tx*tx+tz*tz);
        if(d<=k) { vx+=tx; vz+=tz; } else { vx+=tx/d*k; vz+=tz/d*k; }
        buffer=press?.13f:buffer-dt; grace=grounded?.09f:grace-dt;
        if(buffer>0 && grace>0) { vy=Leap; grounded=false; rising=true; buffer=grace=0; jumped=true; }
        if(rising && !hold && vy>3.4f) vy=3.4f;
        if(vy<=0) rising=false;
        if(!grounded) { y+=vy*dt-.5f*Fall*dt*dt; vy-=Fall*dt; if(y<=0) { y=0; vy=0; grounded=true; landed=true; } }
        x+=vx*dt; z+=vz*dt; Fence();
    }
    void Fence()
    {
        float d=(float)Math.Sqrt(x*x+z*z); if(d>Edge) { x*=Edge/d; z*=Edge/d; }
        // 兩座探照燈的底座
        for(int s=-1;s<=1;s+=2) { float dx=x-s*Duel.LampX, dz=z-Duel.LampZ, q=(float)Math.Sqrt(dx*dx+dz*dz); if(q<Duel.LampR && y<.8f) { if(q<.01f) { dx=-s; dz=0; q=1; } x=s*Duel.LampX+dx/q*Duel.LampR; z=Duel.LampZ+dz/q*Duel.LampR; } }
    }
}

internal sealed class Duel
{
    internal const float LampX=11.4f, LampZ=-1.8f, LampR=2.35f, Origin=14.2f;
    internal readonly List<Hazard> hazards=new();
    internal readonly Runner hero=new();
    readonly List<(float at,Func<Hazard> make)> queue=new();
    internal float clock, busy; internal int spawned;
    readonly Random dice;
    internal Duel(int seed) { dice=new Random(seed); }
    internal float Roll(float a,float b) => a+(b-a)*(float)dice.NextDouble();

    internal void Clear() { hazards.Clear(); queue.Clear(); busy=0; }
    internal bool Quiet => queue.Count==0 && hazards.TrueForAll(h=>h.dead || h.landed && h.shape==Shape.Disc);
    void At(float t,Func<Hazard> make) => queue.Add((clock+t,make));

    /// 走一小步，回傳這一步有沒有被打到。
    internal Hazard Step(float dt,float ix,float iz,bool press,bool hold,float pace=1)
    {
        clock+=dt; hero.Step(dt,ix,iz,press,hold,pace);
        for(int i=0;i<queue.Count;i++) if(queue[i].at<=clock) { var h=queue[i].make(); h.id=++spawned; hazards.Add(h); queue.RemoveAt(i--); }
        Hazard hit=null;
        foreach(var h in hazards) { h.Tick(dt,hero); if(hit==null && h.Hits(hero.x,hero.y,hero.z)) hit=h; }
        hazards.RemoveAll(h=>h.dead);
        return hit;
    }

    // ---------------- 招式 ----------------
    Hazard Disc(Look look,float x,float z,float r,float warn,float lockAt=0)
    {
        float d=(float)Math.Sqrt(x*x+z*z), e=Runner.Edge-.4f; if(d>e) { x*=e/d; z*=e/d; }
        return new Hazard{shape=Shape.Disc,look=look,x=x,z=z,r=r,warn=warn,lockAt=lockAt,height=2.2f};
    }
    static Hazard Ring(Look look,float x,float z,float speed) => new(){shape=Shape.Ring,look=look,x=x,z=z,speed=speed,r=.5f,half=.30f,height=.62f,reach=32};
    static Hazard Bar(Look look,bool sideways,float x,float z,int dir,float span,float speed,float warn,float half,float height) => new(){shape=Shape.Bar,look=look,sideways=sideways,x=x,z=z,dir=dir,span=span,speed=speed,warn=warn,half=half,height=height,reach=27};

    /// 每招的預備時間：從巨獸擺出姿勢到第一個東西出手。動畫照這個表走。
    internal static float Windup(Move m) => m switch { Move.Slam=>.95f, Move.Twin=>.95f, Move.Toss=>.85f, Move.Stamp=>.55f, Move.Roll=>.80f, Move.Line=>.75f, Move.Rain=>1.0f, _=>.90f };
    /// 出招，回傳整招大約多久。count 是發數，隨階段增加。
    internal float Play(Move m,int count)
    {
        float w=Windup(m), end=w;
        switch(m)
        {
            case Move.Slam: for(int i=0;i<count;i++) At(end=w+i*.98f,()=>Ring(Look.Wave,0,Origin,9.4f)); end+=1.5f; break;
            case Move.Twin: for(int i=0;i<count;i++) { int s=i%2==0?-1:1; At(end=w+i*1.12f,()=>Ring(Look.Wave,s*6.4f,Origin-1.2f,9.4f)); } end+=1.5f; break;
            case Move.Alarm: for(int i=0;i<count;i++) At(end=w+i*1.0f,()=>Ring(Look.Bell,0,Origin,10.5f)); end+=1.5f; break;
            case Move.Toss:
                for(int i=0;i<count;i++)
                {
                    int k=i; At(end=w+i*.30f,()=>
                    {
                        // 第一顆丟人，第二顆丟人要去的地方，其餘封住兩邊。
                        float a=k==0?0:k==1?.62f:0, side=k<2?0:(k%2==0?-1:1)*(2.9f+.5f*(k/2)), back=k<2?0:Roll(-1.6f,1.6f);
                        return Disc(Look.Ball,hero.x+hero.vx*a+side,hero.z+hero.vz*a+back,1.55f,1.05f);
                    });
                }
                end+=1.05f; break;
            case Move.Stamp: for(int i=0;i<count;i++) At(end=w+i*1.42f,()=>Disc(Look.Stamp,hero.x,hero.z,2.15f,1.25f,.66f)); end+=1.35f; break;
            case Move.Roll:
                for(int i=0;i<count;i++) { int k=i; At(end=w+i*.95f,()=>{ float lane=k%2==0?hero.x:hero.x+(hero.x>0?-1:1)*Roll(4,6); return Bar(Look.Pencil,false,Math.Max(-7,Math.Min(7,lane)),12.6f,-1,3.55f,8.6f,.55f,.50f,.95f); }); }
                end+=2.2f; break;
            case Move.Line:
                for(int i=0;i<count;i++) { int k=i; At(end=w+i*1.45f,()=> k%3==0?Bar(Look.Line,false,0,12.6f,-1,16,10.4f,.85f,.26f,.60f):k%3==1?Bar(Look.Line,true,-12.6f,0,1,16,10.4f,.85f,.26f,.60f):Bar(Look.Line,true,12.6f,0,-1,16,10.4f,.85f,.26f,.60f)); }
                end+=2.6f; break;
            case Move.Rain:
                for(int i=0;i<count;i++) for(int j=0;j<8;j++)
                {
                    int k=j; float tilt=Roll(0,6.28f); At(end=w+i*1.15f,()=> k==0?Disc(Look.Sheet,hero.x,hero.z,1.5f,1.35f):Disc(Look.Sheet,hero.x+(float)Math.Cos(tilt)*Roll(3.7f,9.5f),hero.z+(float)Math.Sin(tilt)*Roll(3.7f,9.5f),1.5f,1.35f));
                }
                end+=1.4f; break;
        }
        busy=end; return end;
    }

    // ---------------- 每一階段的出招表 ----------------
    /// 一輪是幾招連著出。前面學過的招，後面換組合再出現。
    internal static readonly (Move move,int count,float gap)[][][] Book={
        new[]{ // 一：反彈
            new[]{(Move.Slam,1,0f),(Move.Toss,3,.2f)},
            new[]{(Move.Stamp,2,.1f),(Move.Slam,2,0f)},
            new[]{(Move.Roll,2,-.6f),(Move.Toss,4,.1f)},
            new[]{(Move.Slam,2,-.7f),(Move.Stamp,3,.1f)}},
        new[]{ // 二：打燈前後，巨獸在霧裡出手
            new[]{(Move.Alarm,2,0f)},
            new[]{(Move.Line,2,-.6f),(Move.Stamp,2,0f)},
            new[]{(Move.Alarm,3,-.3f),(Move.Toss,4,0f)}},
        new[]{ // 三：全部混在一起
            new[]{(Move.Rain,2,-.4f),(Move.Slam,1,0f)},
            new[]{(Move.Line,3,-.8f),(Move.Stamp,2,0f)},
            new[]{(Move.Twin,3,-.8f),(Move.Toss,4,0f)},
            new[]{(Move.Rain,2,-.6f),(Move.Roll,2,-.5f),(Move.Alarm,2,0f)}}};

    // ---------------- 打回去 ----------------
    /// left 是金球還有多久到眼前，負的是已經過頭。
    internal const float Perfect=.105f, Good=.215f, Pass=.34f, Late=.07f;
    internal static Grade Judge(float left) => left<-Late*wide || left>Pass*wide?Grade.Miss:left<=Perfect*wide?Grade.Perfect:left<=Good*wide?Grade.Good:Grade.Pass;
    /// 自由模式放寬或縮緊揮筆的時機。關卡開始時設定，一般遊玩是 1。
    internal static float wide=1;
}
}
