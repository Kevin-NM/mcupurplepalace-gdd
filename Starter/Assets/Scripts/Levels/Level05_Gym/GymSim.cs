using System;
using System.Collections.Generic;
using static MingChuan.Level05_Gym.GymMath;

namespace MingChuan.Level05_Gym
{
public enum Move : byte { Run, Air, Roll, Pound, Hang, Hurt, Dunk, Won, Sunk }
public enum GymNews : byte { Jump, High, Long, Land, Roll, Pound, Slam, Spring, Super, Grab, Swing, Float, Suit, SuitLost, Coin, Star, Hoop, Hoops, Flag, Stomp, Pop, Hurt, Knock, Fall, Back, Flip, Creak, Drop, Bridge, Wave, Dunk, Win, Shot, Punch, Charge, Skid }
public struct GymEvent { public GymNews what; public float x,y,z,power; public int id; }
/// 一格的操作。jump 與 act 是這一格剛按下，hold 是按著跳。
public struct Pad { public float x,z; public bool jump,hold,act; }

public struct BlockState { public float x,y,z,dx,dy,dz,t,sag; public bool solid,gone; }
public struct FoeState { public float x,y,z,vx,vz,t,flat,yaw,seen; public byte mode; public bool dead; }        // mode：蟹 0 走；牛 0 閒 1 瞪 2 衝 3 暈；手套 0 收 1 抖 2 出 3 停
public struct ShotState { public float x,y,z,vx,vz,left; public bool on; }

/// 05 體育館的全部規則：跑、跳、翻滾、墜擊、單槓、羽球飄浮，以及所有會動的器材與對手。純 C#，固定每秒 120 步。
/// 小熊是一個直立的圓柱：先水平移動、把牠推出牆外，再上下移動、找腳下最高的一塊。離地一小段時間內還能跳、落地前先按也算，平台邊緣差一點點會自動踩上去。
public sealed class GymSim
{
    public const float Step=1/120f, Radius=.32f, Tall=1.35f, StepUp=.38f;
    public const float RunSpeed=7.6f, DashSpeed=9.0f, DashAfter=.95f, Accel=52, Brake=46, Reverse=88, AirAccel=30;
    public const float JumpSpeed=10.6f, RiseG=27, CutG=74, FallG=37, MaxFall=21, Coyote=.12f, Buffer=.14f, Edge=.36f;
    public const float RollSpeed=11.8f, RollTime=.42f, LongUp=8.9f, PoundHang=.15f, PoundFall=25, HighSpeed=13.8f, HighWindow=.26f, FloatFall=2.1f, FloatSpeed=6.9f;
    public const int Health=3;

    /// 一般難度：手感一樣，掉下去從剛剛站的地方接著跳，器材與對手慢一點，按早按晚都更寬容。關掉就是困難版。
    public bool easy; public int Gift => Soft?1:easy?2:Mercy;
    /// 自由模式的調整：器材、大浪、對手的快慢；calm 是不扣體力；掉下去要回到哪裡，照原本的難度。
    public float gear=1, tide=1, foe=1; public bool calm;
    /// 觸控：手指看不到鍵、也比鍵盤慢。一般難度再放寬一層，困難版只放寬按早按晚。電腦上永遠是 false。
    /// 器材、對手與大浪再慢一點，被撞到不會飛那麼遠；離開邊緣後還能跳、提早按跳的時間更長；空中會把落點往平台裡帶；掉一次就送羽球裝；連掉三次可以請人帶過這一段。
    public bool touch; bool Soft => touch && easy;
    float Pace => (easy?.8f:1)*(Soft?.85f:1)*gear; float Beast => (easy?.8f:1)*(Soft?.8f:1)*foe; float Late => Soft?.32f:easy?.22f:touch?.18f:Coyote; float Early => Soft?.32f:easy?.22f:touch?.20f:Buffer; float Lip => Soft?.80f:easy?.55f:Edge; float Holds => Soft?1.25f:easy?.95f:.55f;
    int safe=-1; float safeX,safeZ;          // 最後一次站穩的平台

    public readonly GymLayout map; public readonly BlockState[] blocks; public readonly FoeState[] foes; public readonly ShotState[] shots=new ShotState[14]; public readonly bool[] coins,stars,hoops,suits; readonly float[] barCool, suitWait; readonly FoeKind[] kinds; readonly int[] near; int nearCount; float nearLeft; readonly float[] size;
    public readonly List<GymEvent> news=new(); public bool quiet;                 // quiet：試演時不記事件
    public float x,y,z,vx,vy,vz,face,time,clock; public Move move; public bool grounded,suit,floating,jumping,blue,dashing; public int ground=-1, hp=Health, flag, bar=-1, falls, streak, hits, coinCount, starCount, beaten; public float hang, wave=float.MinValue; public bool waving, frozen; public float invulnerable, best;
    float coyote,buffer,rollLeft,poundLeft,highLeft,run,carry,lag,hurtLeft,barSide; public float swing; int still;

    public GymSim(GymLayout l)
    {
        map=l; blocks=new BlockState[l.blocks.Length]; foes=new FoeState[l.foes.Length]; wasBlocks=new BlockState[l.blocks.Length]; wasFoes=new FoeState[l.foes.Length]; coins=new bool[l.coins.Length]; stars=new bool[l.stars.Length]; hoops=new bool[l.hoops.Length]; suits=new bool[l.suits.Length]; suitWait=new float[l.suits.Length]; barCool=new float[l.bars.Length]; near=new int[l.blocks.Length]; size=new float[l.blocks.Length]; for(int i=0;i<size.Length;i++) { var b=l.blocks[i]; size[i]=.5f*MathF.Sqrt(b.w*b.w+b.d*b.d)+MathF.Abs(b.mx)+MathF.Abs(b.mz); }
        kinds=new FoeKind[l.foes.Length]; for(int i=0;i<kinds.Length;i++) kinds[i]=l.foes[i].kind switch{"crab"=>FoeKind.Crab,"ball"=>FoeKind.Ball,"gun"=>FoeKind.Gun,"bull"=>FoeKind.Bull,_=>FoeKind.Glove}; Reset(0);
    }
    /// 試演用的複本：地圖共用，會變的全部抄一份。
    public void CopyFrom(GymSim s)
    {
        Array.Copy(s.blocks,blocks,blocks.Length); Array.Copy(s.foes,foes,foes.Length); Array.Copy(s.shots,shots,shots.Length); Array.Copy(s.barCool,barCool,barCool.Length); Array.Copy(s.suits,suits,suits.Length); Array.Copy(s.suitWait,suitWait,suitWait.Length); Array.Copy(s.hoops,hoops,hoops.Length); Array.Copy(s.coins,coins,coins.Length); Array.Copy(s.stars,stars,stars.Length);
        x=s.x; y=s.y; z=s.z; vx=s.vx; vy=s.vy; vz=s.vz; face=s.face; time=s.time; clock=s.clock; move=s.move; grounded=s.grounded; suit=s.suit; floating=s.floating; jumping=s.jumping; blue=s.blue; dashing=s.dashing; ground=s.ground; hp=s.hp; flag=s.flag; bar=s.bar; falls=s.falls; streak=s.streak; hits=s.hits; coinCount=s.coinCount; starCount=s.starCount; beaten=s.beaten; hang=s.hang; wave=s.wave; waving=s.waving; invulnerable=s.invulnerable;
        coyote=s.coyote; buffer=s.buffer; rollLeft=s.rollLeft; poundLeft=s.poundLeft; highLeft=s.highLeft; run=s.run; carry=0; lag=s.lag; hurtLeft=s.hurtLeft; barSide=s.barSide; swing=s.swing; still=s.still; frozen=false; best=s.best; nearLeft=0; easy=s.easy; touch=s.touch; gear=s.gear; tide=s.tide; foe=s.foe; calm=s.calm; safe=s.safe; safeX=s.safeX; safeZ=s.safeZ;
    }
    void Tell(GymNews n,float power=0,int id=0) { if(!quiet) news.Add(new GymEvent{what=n,x=x,y=y,z=z,power=power,id=id}); }
    void TellAt(GymNews n,float px,float py,float pz,int id=0,float power=0) { if(!quiet) news.Add(new GymEvent{what=n,x=px,y=py,z=pz,power=power,id=id}); }

    // ---------------------------------------------------------------- 回到旗子
    public void Reset(int at)
    {
        flag=at; safe=-1; var f=map.flags[at]; x=f.x; y=f.y; z=f.z; face=f.yaw; vx=vy=vz=0; move=Move.Run; grounded=true; hp=Health; suit=floating=jumping=dashing=false; coyote=buffer=rollLeft=poundLeft=highLeft=run=lag=hurtLeft=0; bar=-1; ground=-1; invulnerable=.6f; waving=false; wave=float.MinValue; blue=false; hang=0; still=0; nearLeft=0;
        for(int i=0;i<blocks.Length;i++) { var b=map.blocks[i]; var s=new BlockState{solid=true}; if(b.mode==(int)BlockMode.Bridge && beaten>=3) s.t=1; blocks[i]=s; Place(i,0); blocks[i].dx=blocks[i].dy=blocks[i].dz=0; }
        for(int i=0;i<foes.Length;i++) { var e=map.foes[i]; if(foes[i].dead && Kind(i)==FoeKind.Bull && flag>3) continue; if(foes[i].dead && Kind(i)==FoeKind.Bull && beaten>=3) continue; foes[i]=new FoeState{x=e.x,y=e.y,z=e.z,yaw=e.yaw}; }
        carry=0; if(beaten<3) beaten=0; for(int i=0;i<shots.Length;i++) shots[i].on=false; for(int i=0;i<suits.Length;i++) { suits[i]=false; suitWait[i]=0; } Array.Clear(barCool,0,barCool.Length); Flips(); Keep();
    }
    public FoeKind Kind(int i) => kinds[i];
    /// 只有身邊的器材需要算碰撞。每 0.15 秒重列一次，範圍留得比最快的速度還寬。
    void Gather() { nearLeft=.15f; nearCount=0; for(int i=0;i<blocks.Length;i++) { var b=map.blocks[i]; float qx=b.x-x,qz=b.z-z,l=size[i]+9; if(qx*qx+qz*qz<l*l) near[nearCount++]=i; } }
    void Flips() { for(int i=0;i<blocks.Length;i++) { int m=map.blocks[i].mode; if(m==(int)BlockMode.Red) blocks[i].solid=!blue; else if(m==(int)BlockMode.Blue) blocks[i].solid=blue; } }

    // ---------------------------------------------------------------- 時間
    public void Advance(float dt,Pad p)
    {
        if(frozen || float.IsNaN(dt) || dt<=0) return; carry+=Math.Min(dt,.10f); if(p.jump) buffer=Early; bool act=p.act; bool first=true;
        while(carry>=Step) { carry-=Step; if(carry<Step) Keep(); Tick(new Pad{x=p.x,z=p.z,hold=p.hold,act=act&&first}); first=false; if(move is Move.Won or Move.Sunk) { carry=0; return; } }
        if(first && act) lag=.05f;                 // 這一格沒有走到任何一步，下一步補按
    }
    public float Blend => carry/Step;
    /// 畫面用：上一步的位置，和這一步之間照 Blend 內插，任何更新率看起來都一樣順。
    public readonly BlockState[] wasBlocks; public readonly FoeState[] wasFoes; public float wasX, wasY, wasZ;
    void Keep() { Array.Copy(blocks,wasBlocks,blocks.Length); Array.Copy(foes,wasFoes,foes.Length); wasX=x; wasY=y; wasZ=z; }

    public void Tick(Pad p)
    {
        const float dt=Step; time+=dt; clock+=dt; if(p.jump) buffer=Early; if(lag>0) { lag=0; p.act=true; } float l=MathF.Sqrt(p.x*p.x+p.z*p.z); if(l>1) { p.x/=l; p.z/=l; } if(float.IsNaN(p.x+p.z)) p.x=p.z=0;
        nearLeft-=dt; if(nearLeft<=0) Gather(); if(quiet) for(int k=0;k<nearCount;k++) { int i=near[k]; if(!Rests(i)) Place(i,dt); } else for(int i=0;i<blocks.Length;i++) if(!Rests(i)) Place(i,dt); Foes(dt); Shots(dt); if(waving) Wave(dt); buffer-=dt; coyote-=dt; highLeft-=dt; invulnerable-=dt; for(int i=0;i<barCool.Length;i++) barCool[i]-=dt; for(int i=0;i<suits.Length;i++) if(suits[i]) { suitWait[i]-=dt; if(suitWait[i]<=0 && !suit) suits[i]=false; }
        switch(move) { case Move.Hang: Hanging(dt,p); break; case Move.Dunk: Dunking(dt); break; case Move.Won: case Move.Sunk: return; default: Body(dt,p); break; }
        if(easy) Footing(); Touch(); Danger();
    }

    // ---------------------------------------------------------------- 器材
    bool Rests(int i) => (BlockMode)map.blocks[i].mode is BlockMode.Still or BlockMode.Red or BlockMode.Blue or BlockMode.Spring;
    /// 一塊平台現在在哪裡。位置只看時間，所以每次從旗子出發都一樣。
    void Place(int i,float dt)
    {
        var b=map.blocks[i]; ref var s=ref blocks[i]; float ox=s.x, oy=s.y, oz=s.z, nx=b.x, ny=b.y, nz=b.z; switch((BlockMode)b.mode)
        {
            case BlockMode.Slide: { float k=.5f+.5f*MathF.Sin((time*Pace/b.period+b.phase)*2*Pi); nx+=b.mx*k; ny+=b.my*k; nz+=b.mz*k; break; }
            // 抽屜：停在外面久一點，縮回去之前會先抖
            case BlockMode.Drawer: { float c=(time*Pace/b.period+b.phase)%1, k=c<.58f?0:c<.70f?Smooth((c-.58f)/.12f):c<.88f?1:1-Smooth((c-.88f)/.12f); s.t=c>.46f && c<.58f?1:0; nx+=b.mx*k; ny+=b.my*k; nz+=b.mz*k; break; }
            case BlockMode.Sink: s.sag=Toward(s.sag,ground==i && grounded?1.9f:0,dt*(ground==i&&grounded?.95f*Pace*Pace:.8f)); ny-=s.sag; break;
            case BlockMode.Board: s.sag=Toward(s.sag,ground==i && grounded?.18f:0,dt*2); ny-=s.sag; break;
            case BlockMode.Bridge: s.t=Toward(s.t,beaten>=3?1:0,dt*1.4f); ny-=(1-Smooth(s.t))*9; s.solid=s.t>.02f; break;
            case BlockMode.Doomed: if(waving && wave>b.x-b.w*.5f+1.0f || s.t>0) { if(s.t==0) TellAt(GymNews.Creak,b.x,b.y,b.z,i); s.t+=dt; float f=Math.Max(0,s.t-Holds); ny-=9*f*f; s.solid=s.t<Holds+.20f; } break;
        }
        if(ground==i && dt>0) { s.dx=nx-ox; s.dy=ny-oy; s.dz=nz-oz; } else s.dx=s.dy=s.dz=0; s.x=nx; s.y=ny; s.z=nz;
    }
    /// 圓 (px,pz,r) 有沒有踩在這一塊的範圍裡；沒有的話 ex、ez 是要往外推的方向，depth 是推多少。
    bool Over(int i,float px,float pz,float r,out float ex,out float ez,out float depth)
    {
        var b=map.blocks[i]; ref var s=ref blocks[i]; float qx=px-s.x, qz=pz-s.z; ex=ez=depth=0;
        if(b.round) { float R=b.w*.5f+r, l=MathF.Sqrt(qx*qx+qz*qz); if(l>=R) return false; if(l<1e-4f) { ex=1; depth=R; return true; } ex=qx/l; ez=qz/l; depth=R-l; return true; }
        float hx=b.w*.5f, hz=b.d*.5f, ax=MathF.Abs(qx)-hx, az=MathF.Abs(qz)-hz; if(ax>=r || az>=r) return false;
        if(ax>0 && az>0) { float l=MathF.Sqrt(ax*ax+az*az); if(l>=r) return false; ex=GymMath.Signed(ax/l,qx); ez=GymMath.Signed(az/l,qz); depth=r-l; return true; }
        if(ax>az) { ex=GymMath.Signed(1,qx); depth=r-ax; } else { ez=GymMath.Signed(1,qz); depth=r-az; } return true;
    }
    /// 從 (px,py,pz) 往下看，最高的一塊在哪裡；影子也用這個。
    public bool Floor(float px,float py,float pz,float r,out float top,out int which)
    {
        top=float.MinValue; which=-1; for(int i=0;i<blocks.Length;i++) if(blocks[i].solid && blocks[i].y<=py+.01f && blocks[i].y>top && Over(i,px,pz,r,out _,out _,out _)) { top=blocks[i].y; which=i; } return which>=0;
    }

    // ---------------------------------------------------------------- 身體
    void Body(float dt,Pad p)
    {
        float wish=MathF.Sqrt(p.x*p.x+p.z*p.z), speed=MathF.Sqrt(vx*vx+vz*vz); bool was=grounded;
        if(grounded && ground>=0) { x+=blocks[ground].dx; y+=blocks[ground].dy; z+=blocks[ground].dz; }
        if(move==Move.Hurt) { hurtLeft-=dt; if(hurtLeft<=0) move=grounded?Move.Run:Move.Air; }
        // ---- 按鍵
        if(p.act && move==Move.Run && grounded && wish>.2f) { move=Move.Roll; rollLeft=RollTime; face=MathF.Atan2(p.x,p.z)*180/Pi; vx=MathF.Sin(face*Pi/180)*RollSpeed; vz=MathF.Cos(face*Pi/180)*RollSpeed; Tell(GymNews.Roll); }
        else if(p.act && move==Move.Air && !grounded) { move=Move.Pound; poundLeft=PoundHang; vx*=.12f; vz*=.12f; vy=0; floating=false; Tell(GymNews.Pound); }
        if(buffer>0 && (grounded || coyote>0) && move is Move.Run or Move.Roll or Move.Air && buffer>0 && (grounded || coyote>0)) Leap();
        // ---- 水平
        if(move==Move.Roll) { rollLeft-=dt; if(rollLeft<=0) { move=grounded?Move.Run:Move.Air; run=DashAfter; } else if(wish>.2f) { float want=MathF.Atan2(p.x,p.z)*180/Pi; face=Turn(face,want,140*dt); vx=MathF.Sin(face*Pi/180)*RollSpeed; vz=MathF.Cos(face*Pi/180)*RollSpeed; } }
        else if(move is Move.Run or Move.Air)
        {
            float top=floating?FloatSpeed:RunSpeed; if(grounded) { bool straight=wish>.7f && speed>RunSpeed*.9f && (vx*p.x+vz*p.z)>speed*wish*.8f; run=straight?run+dt:Math.Max(0,run-dt*4); if(speed<2) run=0; } dashing=run>=DashAfter; if(dashing && !floating) top=DashSpeed;
            float gx=p.x*top, gz=p.z*top, ox=gx-vx, oz=gz-vz, need=MathF.Sqrt(ox*ox+oz*oz); bool back=vx*gx+vz*gz<0; float rate=grounded?wish<.1f?Brake:back?Reverse:Accel:wish<.1f?9:back?AirAccel*1.35f:AirAccel;
            if(!grounded && speed>top && !back && wish>.1f) { rate=AirAccel; float keep=speed; float ax=vx+p.x*rate*dt, az=vz+p.z*rate*dt, n=MathF.Sqrt(ax*ax+az*az); float lim=Math.Max(top,keep-3.5f*dt); if(n>lim) { ax*=lim/n; az*=lim/n; } vx=ax; vz=az; }
            else if(need>1e-5f) { float s=Math.Min(need,rate*dt); vx+=ox/need*s; vz+=oz/need*s; }
            if(grounded && back && speed>5.5f && wish>.5f) { if(still==0) Tell(GymNews.Skid); still=20; } else if(still>0) still--;
            if(wish>.1f) face=Turn(face,MathF.Atan2(p.x,p.z)*180/Pi,(grounded?1100:620)*dt);
        }
        else if(move==Move.Hurt && grounded) { vx=Toward(vx,0,18*dt); vz=Toward(vz,0,18*dt); }
        if(Soft && move==Move.Air && !grounded) Guide(dt,p);
        // ---- 垂直
        bool up=false; if(!grounded || vy>0)
        {
            if(move==Move.Pound) { if(poundLeft>0) { poundLeft-=dt; vy=0; } else vy=-PoundFall; }
            else
            {
                bool wasFloat=floating; floating=suit && p.hold && (vy<2 || floating) && move==Move.Air; if(floating && !wasFloat) Tell(GymNews.Float);
                if(floating) foreach(var f in map.fans) { float qx=x-f.x,qz=z-f.z; if(qx*qx+qz*qz<f.r*f.r && y>f.y0 && y<f.y1+.4f) { up=true; float want=y<f.y1-1?f.v:(f.y1-y)*4; vy=Toward(vy,want,46*dt); } }
                if(!up) { float g=vy>0?(jumping && !p.hold && vy>3.4f?CutG:RiseG):FallG; vy-=g*dt; if(vy<-MaxFall) vy=-MaxFall; if(floating && vy<-FloatFall) vy=Toward(vy,-FloatFall,90*dt); if(vy<=0) jumping=false; }
            }
        }
        // ---- 移動與碰撞
        x+=vx*dt; z+=vz*dt; for(int pass=0;pass<2;pass++) for(int k=0;k<nearCount;k++)
        {
            int i=near[k]; if(!blocks[i].solid) continue; float top=blocks[i].y, low=top-map.blocks[i].h; if(y>=top-.02f || y+Tall<=low) continue; if(!Over(i,x,z,Radius,out float ex,out float ez,out float depth)) continue;
            // 踩上去的同時往平台裡推幾公分，不然站立判定（比較窄）會說腳下沒東西，墜擊時就永遠卡在邊緣。
            // 差一點點就踩得上去：地上可以走上小台階，空中落下時腳在邊緣下面一點也拉上去
            if(top-y<(grounded?StepUp:vy<=1.5f?Lip:.08f) && !Under(top,i)) { y=top; float more=Radius*.16f+.005f-depth; if(more>0) { x-=ex*more; z-=ez*more; } if(!grounded) vy=Math.Min(vy,0); continue; }
            if(map.blocks[i].h<.65f && y<low && vy>0) continue;            // 薄的平台從下面跳得上去
            x+=ex*depth; z+=ez*depth; float into=vx*ex+vz*ez; if(into<0) { vx-=into*ex; vz-=into*ez; if(move==Move.Roll && into<-7) { move=Move.Run; rollLeft=0; } }
        }
        float before=y; y+=vy*dt; if(vy>0) for(int k=0;k<nearCount;k++) { int i=near[k]; if(!blocks[i].solid || map.blocks[i].h<.65f) continue; float low=blocks[i].y-map.blocks[i].h; if(before+Tall<=low+.05f && y+Tall>low && Over(i,x,z,Radius*.7f,out _,out _,out _)) { y=low-Tall; vy=0; jumping=false; } }
        int stand=-1; float best=float.MinValue; if(vy<=0) for(int k=0;k<nearCount;k++) { int i=near[k]; if(!blocks[i].solid) continue; float top=blocks[i].y; if(top<=best || before<top-.06f-Math.Max(0,blocks[i].dy) || y>top+(was?.10f:0)) continue; if(Over(i,x,z,Radius*.85f,out _,out _,out _)) { best=top; stand=i; } }
        if(stand>=0) { float hit=-vy; y=best; ground=stand; if(!was || move==Move.Pound) Arrive(stand,hit,p); else { vy=0; grounded=true; } } else { if(was) { coyote=vy>0?0:Late; if(move==Move.Run) move=Move.Air; } grounded=false; if(!was || vy>0) ground=-1; else ground=-1; if(move==Move.Run) move=Move.Air; }
        if(move==Move.Air && !grounded) Bars(p);
    }
    int leftFrom=-1;
    /// 觸控的一般難度：照現在的速度會掉在平台外面一點點時，把人往那塊平台輕輕帶過去。離得太遠就不管，方向還是玩家決定。
    void Guide(float dt,Pad p)
    {
        float best=1.9f, tx=0, tz=0, when=1; for(int k=0;k<nearCount;k++)
        {
            int i=near[k]; if(!blocks[i].solid || i==leftFrom) continue; float h=y-blocks[i].y, root=vy*vy+2*FallG*h; if(root<0 || h<-1.6f) continue; float t=floating?MathF.Max(.02f,h/FloatFall):(vy+MathF.Sqrt(root))/FallG; if(t<=.02f || t>1.6f) continue;
            var b=map.blocks[i]; float hx=MathF.Max(.1f,b.w*.5f-.30f), hz=MathF.Max(.1f,b.d*.5f-.30f); if(b.round) hx=hz=hx*.72f; float px=x+vx*t-blocks[i].x, pz=z+vz*t-blocks[i].z, ax=Math.Clamp(px,-hx,hx)-px, az=Math.Clamp(pz,-hz,hz)-pz, d=MathF.Sqrt(ax*ax+az*az); if(d<.01f) return;
            if(p.x*p.x+p.z*p.z>.04f && ax*p.x+az*p.z<-.80f*d*MathF.Sqrt(p.x*p.x+p.z*p.z) && t>.35f) continue;      // 玩家正往反方向推
            if(d<best) { best=d; tx=ax/d; tz=az/d; when=t; }
        }
        if(best>=1.9f) return; float push=MathF.Min(24,2*best/(when*when))*dt; vx+=tx*push; vz+=tz*push;
    }
    bool Under(float top,int skip) { for(int k=0;k<nearCount;k++) { int i=near[k]; if(i==skip || !blocks[i].solid) continue; float low=blocks[i].y-map.blocks[i].h; if(low<top+Tall-.05f && blocks[i].y>top+.05f && Over(i,x,z,Radius*.8f,out _,out _,out _)) return true; } return false; }

    void Leap()
    {
        buffer=0; coyote=0; bool longJump=move==Move.Roll, high=highLeft>0; float s=MathF.Sqrt(vx*vx+vz*vz); vy=longJump?LongUp:high?HighSpeed:JumpSpeed+.4f*Math.Min(1,s/DashSpeed); if(ground>=0) { vx+=blocks[ground].dx/Step*.8f; vz+=blocks[ground].dz/Step*.8f; } highLeft=0; move=Move.Air; rollLeft=0; grounded=false; leftFrom=ground; ground=-1; jumping=!high; floating=false; blue=!blue; Flips(); Tell(longJump?GymNews.Long:high?GymNews.High:GymNews.Jump); TellAt(GymNews.Flip,x,y,z);
    }

    void Arrive(int i,float hit,Pad p)
    {
        var b=map.blocks[i]; bool pound=move==Move.Pound; grounded=true; floating=false; jumping=false; vy=0;
        if((BlockMode)b.mode is BlockMode.Spring || (BlockMode)b.mode==BlockMode.Board && (pound || hit>4))
        {
            bool super=pound; vy=b.power*(super?1.28f:1); grounded=false; ground=-1; move=Move.Air; coyote=0; buffer=0; highLeft=0; Tell(super?GymNews.Super:GymNews.Spring,vy,i); if(waving && b.x>map.final.to_x) { move=Move.Dunk; hang=0; best=0; frozenFrom=(x,y,z); Tell(GymNews.Dunk); } return;
        }
        if(pound) { move=Move.Run; highLeft=HighWindow; vx=vz=0; Tell(GymNews.Slam,hit,i); return; }
        if(move!=Move.Hurt && move!=Move.Roll) move=Move.Run; Tell(GymNews.Land,hit,i);
    }

    // ---------------------------------------------------------------- 單槓：碰到就抓住，擺盪，按跳往面向的方向甩出去
    void Bars(Pad p)
    {
        for(int i=0;i<map.bars.Length;i++)
        {
            if(barCool[i]>0) continue; var b=map.bars[i]; float a=b.yaw*Pi/180, fx=MathF.Sin(a), fz=MathF.Cos(a), qx=x-b.x, qz=z-b.z, along=qx*fz-qz*fx, off=qx*fx+qz*fz, up=y+Tall-b.y; if(MathF.Abs(along)>(Soft?2.1f:1.7f) || MathF.Abs(off)>(Soft?.95f:.62f) || up<(Soft?-1.05f:-.75f) || up>(Soft?.75f:.55f)) continue;
            float v=vx*fx+vz*fz; barSide=MathF.Abs(v)>.5f?MathF.Sign(v):MathF.Cos((face-b.yaw)*Pi/180)>=0?1:-1; bar=i; move=Move.Hang; hang=0; swing=0; x-=off*fx; z-=off*fz; vx=vy=vz=0; floating=false; jumping=false; face=b.yaw+(barSide<0?180:0); Tell(GymNews.Grab,0,i); return;
        }
    }
    void Hanging(float dt,Pad p)
    {
        var b=map.bars[bar]; hang+=dt; swing=MathF.Sin(hang*5.2f)*Math.Min(1,hang*3)*62; float a=b.yaw*Pi/180, fx=MathF.Sin(a), fz=MathF.Cos(a), wish=p.x*fx+p.z*fz; if(MathF.Abs(wish)>.6f) { barSide=MathF.Sign(wish); face=b.yaw+(barSide<0?180:0); }
        y=b.y-Tall; if(buffer>0 && hang>.10f) { buffer=0; barCool[bar]=.55f; bar=-1; move=Move.Air; jumping=false; vx=fx*barSide*8.6f; vz=fz*barSide*8.6f; vy=10.4f; grounded=false; coyote=0; Tell(GymNews.Swing); }
        else if(p.act) { barCool[bar]=.55f; bar=-1; move=Move.Air; vy=0; }
    }

    // ---------------------------------------------------------------- 最後一灌：彈起來之後自動飛向籃框，一定進
    (float x,float y,float z) frozenFrom;
    public const float DunkTime=1.75f;
    void Dunking(float dt)
    {
        hang+=dt; float k=Math.Clamp(hang/DunkTime,0,1); var f=map.final; x=Lerp(frozenFrom.x,f.x,k); z=Lerp(frozenFrom.z,f.z,k); float top=f.y+4.2f; y=k<.72f?Lerp(frozenFrom.y,top,1-(1-k/.72f)*(1-k/.72f)):Lerp(top,f.y-1.2f,(k-.72f)/.28f*((k-.72f)/.28f)); face=90; if(k>=1) { move=Move.Won; Tell(GymNews.Win); }
    }

    // ---------------------------------------------------------------- 對手
    void Foes(float dt)
    {
        for(int i=0;i<foes.Length;i++)
        {
            ref var f=ref foes[i]; if(f.dead) continue; var e=map.foes[i]; float step=dt*Beast, now=time*Beast; f.t+=step; if(f.flat>0) f.flat-=dt; if(quiet && !Near(e.x,e.z,30)) { if(f.flat>0) f.t-=step; continue; } switch(Kind(i))
            {
                case FoeKind.Crab: { if(f.flat>0) { f.t-=step; break; } float len=MathF.Sqrt((e.bx-e.x)*(e.bx-e.x)+(e.bz-e.z)*(e.bz-e.z)), c=len<.01f?0:f.t*e.speed/len, k=c%2; k=k<1?k:2-k; float ox=f.x,oz=f.z; f.x=Lerp(e.x,e.bx,k); f.z=Lerp(e.z,e.bz,k); if(MathF.Abs(f.x-ox)+MathF.Abs(f.z-oz)>1e-5f) f.yaw=MathF.Atan2(f.x-ox,f.z-oz)*180/Pi; break; }
                case FoeKind.Ball: { float k=.5f-.5f*MathF.Cos((now/e.period+e.phase)*2*Pi), ox=f.x, oz=f.z; f.x=Lerp(e.x,e.bx,k); f.z=Lerp(e.z,e.bz,k); f.vx=(f.x-ox)/dt; f.vz=(f.z-oz)/dt; break; }
                case FoeKind.Gun: { float c=(now/e.period+e.phase)%1, o=((now-step)/e.period+e.phase)%1; f.seen=c>.72f?(c-.72f)/.28f:0; if(c<o && Near(e.x,e.z,e.reach+16)) Fire(i); break; }
                case FoeKind.Glove: { float c=(now/e.period+e.phase)%1; f.mode=(byte)(c<.50f?0:c<.72f?1:c<.86f?2:3); f.seen=c<.72f?0:c<.76f?(c-.72f)/.04f:c<.86f?1:1-(c-.86f)/.14f; if(c>=.72f && c-step/e.period<.72f) TellAt(GymNews.Punch,e.x,e.y,e.z,i); break; }
                case FoeKind.Bull: Bull(i,ref f,e,dt); break;
            }
        }
    }
    bool Near(float px,float pz,float r) => (x-px)*(x-px)+(z-pz)*(z-pz)<r*r;
    void Bull(int i,ref FoeState f,FoeData e,float dt)
    {
        float qx=x-f.x, qz=z-f.z, l=MathF.Sqrt(qx*qx+qz*qz); bool same=MathF.Abs(y-f.y)<2.5f; switch(f.mode)
        {
            case 0: f.yaw=e.yaw+30*MathF.Sin(f.t*1.7f+i); if(same && l<e.reach && f.t>.7f && !Busy(i)) { f.mode=1; f.t=0; TellAt(GymNews.Charge,f.x,f.y,f.z,i); } break;
            case 1: f.yaw=Turn(f.yaw,MathF.Atan2(qx,qz)*180/Pi,300*dt); if(f.t>.75f) { f.mode=2; f.t=0; f.vx=MathF.Sin(f.yaw*Pi/180)*e.speed*Beast; f.vz=MathF.Cos(f.yaw*Pi/180)*e.speed*Beast; } break;
            case 2:
            {
                f.x+=f.vx*dt; f.z+=f.vz*dt; float slow=f.t>.85f?1-(f.t-.85f)*2.2f:1; if(slow<1) { f.vx*=1-3*dt; f.vz*=1-3*dt; } Arena(e,out float x0,out float x1,out float z0,out float z1); bool wall=false; if(f.x<x0) { f.x=x0; wall=true; } if(f.x>x1) { f.x=x1; wall=true; } if(f.z<z0) { f.z=z0; wall=true; } if(f.z>z1) { f.z=z1; wall=true; } if(wall || f.t>1.25f) { f.mode=3; f.t=0; f.vx=f.vz=0; if(wall) TellAt(GymNews.Knock,f.x,f.y,f.z,i); } break;
            }
            case 3: f.yaw+=260*dt; if(f.t>2.0f) { f.mode=0; f.t=0; } break;
        }
        for(int j=0;j<foes.Length;j++) if(j!=i && Kind(j)==FoeKind.Bull && !foes[j].dead) { float ax=f.x-foes[j].x, az=f.z-foes[j].z, d=MathF.Sqrt(ax*ax+az*az); if(d<1.3f && d>.01f) { f.x+=ax/d*(1.3f-d)*.5f; f.z+=az/d*(1.3f-d)*.5f; } }
    }
    /// 同一時間只有一頭在瞪或衝，其他的等，畫面才讀得懂。
    bool Busy(int i) { for(int j=0;j<foes.Length;j++) if(j!=i && Kind(j)==FoeKind.Bull && !foes[j].dead && foes[j].mode is 1 or 2) return true; return false; }
    void Arena(FoeData e,out float x0,out float x1,out float z0,out float z1) { x0=x1=e.x; z0=z1=e.z; for(int i=0;i<blocks.Length;i++) { var b=map.blocks[i]; if(b.skin=="ring") { x0=b.x-b.w*.5f+1.1f; x1=b.x+b.w*.5f-1.1f; z0=b.z-b.d*.5f+1.0f; z1=b.z+b.d*.5f-1.0f; } } }

    void Fire(int i) { var e=map.foes[i]; for(int k=0;k<shots.Length;k++) if(!shots[k].on) { float a=e.yaw*Pi/180, sx=MathF.Sin(a), sz=MathF.Cos(a); shots[k]=new ShotState{on=true,x=e.x+sx*.9f,y=e.y+.62f,z=e.z+sz*.9f,vx=sx*e.speed*Beast,vz=sz*e.speed*Beast,left=e.reach}; TellAt(GymNews.Shot,e.x,e.y,e.z,i); return; } }
    void Shots(float dt) { for(int k=0;k<shots.Length;k++) if(shots[k].on) { ref var s=ref shots[k]; s.x+=s.vx*dt; s.z+=s.vz*dt; s.left-=MathF.Sqrt(s.vx*s.vx+s.vz*s.vz)*dt; if(s.left<=0) s.on=false; } }

    void Bounce(float v,bool hold) { vy=hold?v*1.12f:v; grounded=false; ground=-1; move=Move.Air; jumping=false; coyote=0; buffer=0; floating=false; }
    void Harm(float fx,float fz,float push,bool harm)
    {
        if(invulnerable>0 || move is Move.Hurt or Move.Dunk) return; if(Soft) push*=.6f; float qx=x-fx, qz=z-fz, l=MathF.Sqrt(qx*qx+qz*qz); if(l<.01f) { qx=1; l=1; } vx=qx/l*push; vz=qz/l*push; vy=6.2f; grounded=false; ground=-1; move=Move.Hurt; hurtLeft=.55f; bar=-1; floating=false; jumping=false; run=0; invulnerable=1.7f; hits++;
        if(!harm) { Tell(GymNews.Knock); return; } if(suit) { suit=false; for(int i=0;i<suits.Length;i++) suitWait[i]=Math.Min(suitWait[i],1.5f); Tell(GymNews.SuitLost); return; } if(!calm) hp--; Tell(GymNews.Hurt,hp); if(hp<=0) { move=Move.Sunk; Tell(GymNews.Fall,1); }
    }

    // ---------------------------------------------------------------- 碰到什麼
    void Touch()
    {
        if(move is Move.Dunk or Move.Won or Move.Sunk) return; float mid=y+.7f;
        for(int i=0;i<coins.Length;i++) if(!coins[i]) { var c=map.coins[i]; float qx=c.x-x,qy=c.y-mid,qz=c.z-z; if(qx*qx+qz*qz<.95f && MathF.Abs(qy)<1.25f) { coins[i]=true; coinCount++; TellAt(GymNews.Coin,c.x,c.y,c.z,i); } }
        for(int i=0;i<stars.Length;i++) if(!stars[i]) { var c=map.stars[i]; float qx=c.x-x,qy=c.y-mid,qz=c.z-z; if(qx*qx+qz*qz<1.5f && MathF.Abs(qy)<1.5f) { stars[i]=true; starCount++; TellAt(GymNews.Star,c.x,c.y,c.z,i); } }
        for(int i=0;i<suits.Length;i++) if(!suits[i] && !suit) { var c=map.suits[i]; float qx=c.x-x,qy=c.y-mid,qz=c.z-z; if(qx*qx+qz*qz<1.3f && MathF.Abs(qy)<1.5f) { suits[i]=true; suitWait[i]=6; suit=true; Tell(GymNews.Suit); } }
        if(!grounded) for(int i=0;i<hoops.Length;i++) if(!hoops[i]) { var h=map.hoops[i]; float qx=h.x-x,qy=h.y-(y+.8f),qz=h.z-z; if(qx*qx+qy*qy+qz*qz<h.r*h.r) { hoops[i]=true; TellAt(GymNews.Hoop,h.x,h.y,h.z,i); int n=0; foreach(bool k in hoops) if(k) n++; if(n==hoops.Length) Tell(GymNews.Hoops); } }
        for(int i=flag+1;i<map.flags.Length && i<=flag+2;i++) { var f=map.flags[i]; if(grounded && MathF.Abs(y-f.y)<1.2f && Near(f.x,f.z,4.6f)) { flag=i; streak=0; hp=Health; Tell(GymNews.Flag,0,i); break; } }
        if(!waving && flag==map.flags.Length-1 && x>map.final.from_x && z>map.final.z-5 && y>8) { waving=true; wave=map.final.from_x-17; Tell(GymNews.Wave); }
        for(int i=0;i<foes.Length;i++)
        {
            ref var f=ref foes[i]; if(f.dead) continue; var e=map.foes[i]; float qx=x-f.x, qz=z-f.z; if(qx*qx+qz*qz>30) continue; float flatD=MathF.Sqrt(qx*qx+qz*qz); switch(Kind(i))
            {
                case FoeKind.Crab: { float top=f.y+(f.flat>0?.42f:1.0f); if(flatD<.95f+Radius && y<top && y+Tall>f.y) { if(vy<=0 && y>top-.60f && !grounded) { bool pound=move==Move.Pound; Bounce(pound?16.5f:12.6f,false); f.flat=2.2f; TellAt(GymNews.Stomp,f.x,f.y,f.z,i,pound?1:0); } else if(f.flat<=0 && y<top-.25f) Harm(f.x,f.z,6,true); } break; }
                case FoeKind.Ball: { float qy=y+.65f-(f.y+e.r), d=MathF.Sqrt(flatD*flatD+qy*qy); if(d<e.r+.52f) { if(y>f.y+e.r*1.15f && vy<=0) { Bounce(12.0f,false); TellAt(GymNews.Stomp,f.x,f.y,f.z,i); } else Harm(f.x-f.vx*.2f,f.z-f.vz*.2f,7.5f,false); } break; }
                case FoeKind.Gun: if(flatD<.75f+Radius && y<f.y+1.3f && y+Tall>f.y) { if(vy<=0 && y>f.y+.75f && !grounded) { Bounce(12.0f,false); TellAt(GymNews.Stomp,f.x,f.y,f.z,i); } else if(flatD>.01f) { float k=.75f+Radius-flatD; x+=qx/flatD*k; z+=qz/flatD*k; } } break;
                case FoeKind.Bull: if(flatD<.80f+Radius && y<f.y+1.25f && y+Tall>f.y) { if(vy<=0 && y>f.y+.45f && !grounded) { f.dead=true; beaten++; Bounce(11.5f,false); TellAt(GymNews.Pop,f.x,f.y,f.z,i); if(beaten==3) TellAt(GymNews.Bridge,f.x,f.y,f.z); } else if(f.mode==2) Harm(f.x,f.z,8,true); else if(flatD>.01f) { float k=.80f+Radius-flatD; x+=qx/flatD*k; z+=qz/flatD*k; } } break;
                case FoeKind.Glove: { if(f.mode<2 || f.seen<=.05f) break; float a=e.yaw*Pi/180, sx=MathF.Sin(a), sz=MathF.Cos(a), along=(x-e.x)*sx+(z-e.z)*sz, off=MathF.Abs((x-e.x)*sz-(z-e.z)*sx); if(along>-.2f && along<e.reach*f.seen+.55f && off<.85f && y<e.y+1.6f) Harm(x-sx,z-sz,10.5f,false); break; }
            }
        }
        for(int k=0;k<shots.Length;k++) if(shots[k].on) { ref var s=ref shots[k]; float qx=x-s.x,qz=z-s.z,qy=mid-s.y; if(qx*qx+qz*qz<.62f && MathF.Abs(qy)<1.05f) { if(y>s.y+.10f && vy<=0 && !grounded) { Bounce(11.0f,false); TellAt(GymNews.Stomp,s.x,s.y,s.z,-1); s.on=false; } else if(invulnerable<=0) { Harm(s.x-s.vx*.2f,s.z-s.vz*.2f,6,true); s.on=false; } } }
    }

    // ---------------------------------------------------------------- 紫霧
    void Wave(float dt)
    {
        // 浪會等人：離得遠就快一點，貼得近就慢一點，但從不停下來
        float gap=x-wave, v=gap>14?13:gap>10.5f?8.8f:gap>7.5f?6.3f:gap>5?5.2f:4.6f; if(easy) v=gap>14?9:gap>9?5.5f:gap>5?3.4f:1.9f; if(Soft) v*=.75f; if(move==Move.Dunk) v=3; wave+=v*tide*dt; if(move!=Move.Dunk && wave>x+.2f) { move=Move.Sunk; falls++; Tell(GymNews.Fall); }
    }
    void Danger()
    {
        if(move is Move.Dunk or Move.Won or Move.Sunk) return; float kill=.5f; foreach(var p in map.pools) if(x>p.x0 && x<p.x1 && z>p.z0 && z<p.z1) kill=p.y; if(y<kill) { move=Move.Sunk; falls++; Tell(GymNews.Fall); }
    }
    /// 一般難度：記住最後站穩的平台。會動、會沉、會翻面的不算；大逃跑時看台也算，因為回來時會補好。
    void Footing()
    {
        if(!grounded || ground<0 || move!=Move.Run || invulnerable>0) return; var b=map.blocks[ground]; var m=(BlockMode)b.mode; if(m!=BlockMode.Still && !(waving && m==BlockMode.Doomed)) return;
        safe=ground; float hx=Math.Max(0,b.w*.5f-.6f), hz=Math.Max(0,b.d*.5f-.6f); if(b.round) hx=hz=hx*.7f; safeX=Math.Clamp(x,b.x-hx,b.x+hx); safeZ=Math.Clamp(z,b.z-hz,b.z+hz);
    }
    /// 掉下去或被打倒之後回來；拿到的東西都留著。困難版回到旗子，一般難度回到剛剛站的平台。
    public void Return(bool toFlag=false)
    {
        streak++; if(!easy || toFlag || safe<0) Reset(flag); else
        {
            if(waving) { float back=map.blocks[safe].x-map.blocks[safe].w*.5f-.1f; for(int i=0;i<blocks.Length;i++) if((BlockMode)map.blocks[i].mode==BlockMode.Doomed && map.blocks[i].x+map.blocks[i].w*.5f>=back) blocks[i]=new BlockState{solid=true}; wave=Math.Min(wave,safeX-21); }
            for(int i=0;i<blocks.Length;i++) Place(i,0); x=safeX; z=safeZ; y=blocks[safe].y; vx=vy=vz=0; move=Move.Run; grounded=true; ground=safe; hp=Health; suit=floating=jumping=dashing=false; coyote=buffer=rollLeft=poundLeft=highLeft=run=lag=hurtLeft=0; bar=-1; hang=0; still=0; nearLeft=0; carry=0; invulnerable=1.6f; for(int i=0;i<shots.Length;i++) shots[i].on=false; Flips(); Keep();
        }
        Tell(GymNews.Back); if(streak>=Gift) { suit=true; Tell(GymNews.Suit); }
    }
    /// 觸控的一般難度：同一面旗子連掉三次，可以請人帶到下一塊站得穩的平台。
    public bool Stuck => Soft && streak>=3 && grounded && safe>=0 && move==Move.Run && !frozen;
    public bool Carry()
    {
        if(!Stuck) return false; int at=0; float close=1e9f; for(int i=0;i<map.path.Length;i++) { var q=map.path[i]; float d=(q.x-x)*(q.x-x)+(q.z-z)*(q.z-z)+4*(q.y-y)*(q.y-y); if(d<=close) { close=d; at=i; } }
        for(int j=at;j<map.path.Length;j++)
        {
            var q=map.path[j]; if(q.act=="dunk") return false;
            if(q.act=="fight" && beaten<3) { for(int i=0;i<foes.Length;i++) if(Kind(i)==FoeKind.Bull && !foes[i].dead) { foes[i].dead=true; TellAt(GymNews.Pop,foes[i].x,foes[i].y,foes[i].z,i); if(++beaten>=3) { TellAt(GymNews.Bridge,x,y,z); break; } if(beaten<3) continue; } streak=1; return true; }
            if(j==at || (q.x-x)*(q.x-x)+(q.z-z)*(q.z-z)<9 || !Floor(q.x,q.y+.3f,q.z,.1f,out float top,out int on) || MathF.Abs(top-q.y)>.6f) continue; var m=(BlockMode)map.blocks[on].mode; if(m!=BlockMode.Still && !(waving && m==BlockMode.Doomed)) continue;
            safe=on; safeX=q.x; safeZ=q.z; streak=1; x=q.x; z=q.z; y=top; vx=vy=vz=0; move=Move.Run; grounded=true; ground=on; suit=true; floating=jumping=dashing=false; coyote=buffer=rollLeft=poundLeft=highLeft=run=lag=hurtLeft=0; invulnerable=1.6f; nearLeft=0; hp=Health; if(waving) wave=Math.Min(wave,x-21); Keep(); Tell(GymNews.Back); Tell(GymNews.Suit); return true;
        }
        return false;
    }
    /// 同一面旗子掉了這麼多次，之後直接送一件羽球裝。
    public const int Mercy=4;
    public bool Sane() => !float.IsNaN(x+y+z+vx+vy+vz+face) && MathF.Abs(x)<200 && MathF.Abs(z)<200 && y>-5 && y<60 && hp>=0 && hp<=Health;
}
}
