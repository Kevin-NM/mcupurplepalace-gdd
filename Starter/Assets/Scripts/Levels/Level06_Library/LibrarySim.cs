using System;
using System.Collections.Generic;
using V = System.Numerics.Vector3;
using static MingChuan.Level06_Library.LibMath;

namespace MingChuan.Level06_Library
{
/// 會聽聲音的角色。alert 滿 100 就會驚動館長。
public sealed class Listener
{
    public EarKind kind; public Hall room; public V home,pos; public V[] path; public float yaw,baseYaw,alert,calm,distract,sniff,bump,height,pace; public int leg; public bool chasing,seeing; public V goal; public bool hasGoal; public float keen=1;
    public V Head => pos+new V(0,(kind==EarKind.Worm?.75f:kind==EarKind.Walker?1.75f:kind==EarKind.Owl?3f:1.55f)+height,0);
}

/// 06 的全部規則：走路與腳步聲、誰聽得到、金燈、六本書。每秒 120 步，和畫面幀數無關。
/// 聲音只有一條規則：每一聲都有半徑，圈子碰到耳朵就被聽見，越近越清楚。雷聲與書架滑動的時候，什麼都聽不見。
public sealed partial class LibrarySim
{
    public const float Dt=1f/120, Balcony=2.6f, Radius=.30f, Reach=2.1f;
    public const int Books=6, MaxPapers=3;
    public static readonly string[] Names={"月下校園","潮汐筆記","走失的目錄","雷雨小夜曲","七色花窗","晨曦之書"};
    public readonly WingsPlan map; public readonly HallPlan hall;
    public readonly List<Cue> cues=new(); public readonly List<Ripple> ripples=new(); public readonly List<Listener> ears=new();

    public V pos,vel; public float yaw,pitch,stride,beam; public bool grounded=true,sneaking,focus,walking;
    public readonly bool[] returned=new bool[Books], plates; public int carrying=-1;
    /// 自由模式的調整：耳朵、腳步、追趕的快慢；calm 是不會被趕出去。
    public float ear=1,brisk=1,hunt=1; public bool calm;
    /// 對準要多準，1 是原本的角度。觸控時放寬。
    public float wide=1;
    public float scold,clock,quiet=9; public Listener caughtBy; public int scolds; public readonly int[] tries=new int[5]; public bool finished;
    public sealed class Wad { public V pos,home; public Hall room; public float rest; public bool held; }
    public readonly List<Wad> wads=new(); public int papers;
    public bool flying; public V shot,shotVel;
    public int slams;                                  // 測試用：被聽見幾次
    readonly Random dice;

    public int Count { get { int n=0; foreach(bool b in returned) if(b) n++; return n; } }
    public Hall Room => RoomOf(pos);
    public static Hall RoomOf(V p) => p.X<-6 && p.Z>-3 && p.Z<13?Hall.Maze:p.Z>15?(p.X<.5f?Hall.Storm:Hall.Glass):p.Z<0?Hall.Vault:Hall.Main;
    public V Eye => pos+new V(0,sneaking?1.34f:1.5f,0);
    public V Aim { get { float c=MathF.Cos(pitch*Deg); return new V(MathF.Sin(yaw*Deg)*c,-MathF.Sin(pitch*Deg),MathF.Cos(yaw*Deg)*c); } }
    public bool Focused => beam>.6f;

    public LibrarySim(WingsPlan wings,HallPlan main,int seed)
    {
        map=wings; hall=main; dice=new Random(seed); plates=new bool[map.plates.Length]; answer=map.answers[dice.Next(map.answers.Length)];
        foreach(var p in hall.papers) wads.Add(new Wad{pos=new V(p.x,0,p.z),room=Hall.Main});
        foreach(var p in map.papers) wads.Add(new Wad{pos=new V(p.x,p.room==(int)Hall.Vault?map.deep:0,p.z),room=(Hall)p.room});
        foreach(var w in wads) w.home=w.pos;
        ears.Add(new Listener{kind=EarKind.Owl,room=Hall.Main,home=new V(0,0,12.9f),path=new[]{new V(0,0,12.9f)}});
        foreach(var l in map.listeners)
        {
            var path=new V[l.path.Length]; float y=l.room==(int)Hall.Vault?map.deep:0; for(int i=0;i<path.Length;i++) path[i]=new V(l.path[i].x,y,l.path[i].z);
            ears.Add(new Listener{kind=l.kind=="guard"?EarKind.Guard:l.kind=="worm"?EarKind.Worm:EarKind.Walker,room=(Hall)l.room,home=path[0],path=path,baseYaw=l.yaw});
        }
        foreach(var e in ears) Settle(e);
        for(int i=0;i<mirrorYaw.Length;i++) mirrorYaw[i]=mirrorGoal[i]=map.mirrors[i].yaw+map.mirrors[i].off*15;
        mothPos=new V(map.moth.x,1.5f,map.moth.z); den=dice.Next(map.dens.Length); dawnPos=DenPos(den); Place(Hall.Main);
    }

    void Say(string name,V at,float volume=1) => cues.Add(new Cue{name=name,at=at,volume=volume});
    void Say(string name) => cues.Add(new Cue{name=name,at=Eye,volume=1});
    void Settle(Listener e) { e.pos=e.home; e.yaw=e.baseYaw; e.alert=e.distract=e.sniff=e.bump=e.height=0; e.leg=0; e.hasGoal=e.chasing=false; }

    // ---------------------------------------------------------------- 門
    public bool Open(int gate) => gate==0 || (gate<=4?Count>=map.doors[gate-1].need:gate==5?passage:gateOpen);

    // ---------------------------------------------------------------- 一步
    public void Step(Pad input)
    {
        clock+=Dt; tip=Hint.None; yaw=input.Yaw; pitch=Math.Clamp(input.Pitch,-75,75);
        if(scold>0) { focus=false; beam=Toward(beam,0,Dt*5); scold-=Dt; if(scold<=0) Return(); return; }
        if(finished) { focus=false; beam=Toward(beam,0,Dt*5); return; }
        bool was=focus; focus=input.Focus; if(focus!=was) Say(focus?"lamp_on":"lamp_off"); beam=Toward(beam,focus?1:0,Dt*(focus?7:5));
        Walk(input); quiet=walking && !sneaking?0:quiet+Dt;
        Gather(Room); spot=Cast();
        TickMaze(); TickStorm(); TickGlass(); TickVault(); TickMain();
        Touch(input); Fly(input); foreach(var w in wads) w.rest-=Dt; foreach(var e in ears) Tick(e);
        TickChase();
    }

    // ---------------------------------------------------------------- 腳
    /// 走路與踮腳各自傳多遠（公尺）。
    public static (float walk,float tip) Loud(Ground g) => g switch { Ground.Carpet=>(3.2f,.7f), Ground.Creak=>(11,6), Ground.Tile=>(6,1.6f), Ground.Stone=>(7.5f,1.8f), Ground.Paper=>(3,1), _=>(6.5f,1.5f) };
    public Ground Under(V p)
    {
        if(p.Y>.35f) return p.Y>Balcony-.2f?Ground.Wood:Ground.Paper;
        foreach(var r in map.rugs) if(p.X>r.x0 && p.X<r.x1 && p.Z>r.z0 && p.Z<r.z1) return Ground.Carpet;
        return RoomOf(p) switch { Hall.Storm=>Ground.Creak, Hall.Glass=>Ground.Tile, Hall.Vault=>Ground.Stone, _=>Ground.Wood };
    }

    void Walk(Pad k)
    {
        sneaking=k.Sneak; float l=MathF.Sqrt(k.X*k.X+k.Z*k.Z), s=(sneaking?1.55f:3.3f)*brisk/Math.Max(1,l), c=MathF.Cos(yaw*Deg), n=MathF.Sin(yaw*Deg), e=1-MathF.Exp(-12*Dt);
        vel.X+=((k.X*c+k.Z*n)*s-vel.X)*e; vel.Z+=((k.Z*c-k.X*n)*s-vel.Z)*e;
        var before=pos; pos=Collide(pos+new V(vel.X,0,vel.Z)*Dt); float ground=Floor(pos);
        if(pos.Y>ground+.03f && !(grounded && pos.Y-ground<.35f))
        {
            grounded=false; vel.Y-=12*Dt; pos.Y=Math.Max(ground,pos.Y+vel.Y*Dt);
            if(pos.Y<=ground) { if(vel.Y<-4) { Say("land",pos,sneaking?.7f:1); Noise(pos,sneaking?8:12,2.2f); tip=Hint.Fell; } grounded=true; vel.Y=0; }
        }
        else { pos.Y=Toward(pos.Y,ground,Dt*4.5f); vel.Y=0; grounded=true; }
        float moved=Flat(pos,before); walking=moved>Dt*.4f; if(!walking || !grounded) return;
        float last=stride; stride+=moved*2.15f;
        if((int)(last/MathF.PI)!=(int)(stride/MathF.PI))
        {
            var g=Under(pos); var (walk,soft)=Loud(g); bool creak=g==Ground.Creak;
            Say(g switch { Ground.Creak=>sneaking?"creak_soft":"creak_step", Ground.Tile=>sneaking?"tile_soft":"tile_step", Ground.Stone=>sneaking?"stone_soft":"stone_step", Ground.Carpet=>sneaking?"tiptoe":"rug_step", _=>sneaking?"tiptoe":"step" },pos);
            Noise(pos,sneaking?soft:walk,creak?1.8f:1);
        }
        foreach(var w in wads)
        {
            if(w.held || w.rest>0 || Math.Abs(w.pos.Y-pos.Y)>.4f || Flat(w.pos,pos)>.33f) continue;
            w.rest=.9f; Say(sneaking?"paper_soft":"crumple",pos); Noise(pos,sneaking?2.2f:8.5f,sneaking?1:1.8f); if(!sneaking) tip=Hint.Crumpled;
        }
    }

    /// 腳下的高度。紙階只有顯影時才撐得住，潮水退的時候會往下沉；地下書庫走樓梯下去。
    public float Floor(V p)
    {
        if(RoomOf(p)==Hall.Vault) return p.Z>-.6f?0:p.Z<-6.4f?map.deep:map.deep*(-p.Z-.6f)/5.8f;
        float y=0; if(p.Y>Balcony-.6f && p.X<-2.2f && p.X>-6 && p.Z>12.02f && p.Z<15) y=Balcony;
        for(int i=0;i<hall.steps.Length;i++) { var s=hall.steps[i]; float h=StepHeight(i); if(steps[i]>0 && p.Y>h-.62f && Math.Abs(p.X-s.x)<.74f && Math.Abs(p.Z-s.z)<.64f) y=Math.Max(y,h); }
        return y;
    }

    V Collide(V p)
    {
        if(p.Y>1.9f && RoomOf(p)==Hall.Main)
        {
            p.X=Math.Clamp(p.X,-5.45f,5.4f); p.Z=Math.Clamp(p.Z,.5f,14.55f); if(p.Z<12.1f) return p;
            p.X=Math.Clamp(p.X,-5.45f,-2.65f); p.Z=Math.Min(p.Z,13.95f); if(p.X<-4.2f) p.Z=Math.Max(p.Z,12.5f); return p;
        }
        if(p.Y>.4f && p.X<-2.2f && RoomOf(p)==Hall.Main) p.Z=Math.Min(p.Z,11.85f);           // 頭會先撞到二樓的樑，要等潮水漲上來
        int here=(int)RoomOf(p);
        for(int pass=0;pass<2;pass++)
        {
            foreach(var s in hall.solids) Push(ref p,s.x0,s.z0,s.x1,s.z1);
            foreach(var s in map.solids) if((s.room<0 || s.room==here) && (s.gate==0 || !Open(s.gate))) Push(ref p,s.x0,s.z0,s.x1,s.z1);
            if(here==(int)Hall.Maze) for(int r=0;r<map.rows.Length;r++) { float x=map.rows[r].x,g=Gap(r); Push(ref p,x-map.rowThick/2,-1,x+map.rowThick/2,g-map.gapWidth/2); Push(ref p,x-map.rowThick/2,g+map.gapWidth/2,x+map.rowThick/2,12); }
        }
        return p;
    }
    internal static void Push(ref V p,float x0,float z0,float x1,float z1,float r=Radius)
    {
        float cx=Math.Clamp(p.X,x0,x1), cz=Math.Clamp(p.Z,z0,z1), dx=p.X-cx, dz=p.Z-cz, d=dx*dx+dz*dz; if(d>=r*r) return;
        if(d>1e-6f) { d=MathF.Sqrt(d); p.X=cx+dx/d*r; p.Z=cz+dz/d*r; return; }
        float l=p.X-x0, q=x1-p.X, b=p.Z-z0, f=z1-p.Z, m=Math.Min(Math.Min(l,q),Math.Min(b,f));
        if(m==l) p.X=x0-r; else if(m==q) p.X=x1+r; else if(m==b) p.Z=z0-r; else p.Z=z1+r;
    }

    // ---------------------------------------------------------------- 聲音
    /// 有東西蓋過去的時候：閱覽室的雷聲、迴轉書庫的書架在滑、抓到晨曦之書之後整座地下都在響。
    public bool Masked => Room==Hall.Maze && Sliding || Room==Hall.Storm && Thunder>0 || chase;

    void Noise(V at,float radius,float force=1,bool decoy=false)
    {
        var room=RoomOf(at); if(Masked) return; bool heard=false;
        foreach(var e in ears)
        {
            if(e.room!=room) continue;
            float d=Flat(e.pos,at), r=radius*Keen(e); if(d>r) continue;
            float add=(6+20*(1-d/r))*force; heard=true; slams++;
            if(decoy) { e.distract=5; add=Math.Min(add,Math.Max(0,55-e.alert)); }
            e.alert=Math.Min(100,e.alert+add); e.calm=.6f;
            if(e.kind is EarKind.Worm or EarKind.Walker && (e.alert>=30 || decoy)) { if(!e.hasGoal) Say("worm_huh",e.Head); e.goal=at; e.hasGoal=true; e.sniff=2; }
        }
        ripples.Add(new Ripple{at=at,radius=radius,heard=heard,decoy=decoy});
    }
    /// 耳朵有多靈。館長每拿回一本就更信任你；同一區失敗過，也會悄悄放寬。
    public float Keen(Listener e) => (e.kind==EarKind.Owl?Math.Max(.8f,1.7f-.15f*Count):1)*Math.Max(.6f,1-.12f*tries[(int)e.room])*(e.distract>0 && e.kind is EarKind.Guard or EarKind.Owl?.4f:1)*ear;

    void Tick(Listener e)
    {
        e.distract-=Dt; e.calm-=Dt; e.bump-=Dt; if(e.calm<=0) e.alert=Math.Max(0,e.alert-20*Dt);
        if(e.alert>=100 && !chase) { if(calm) e.alert=99; else { Scold(e); return; } }
        if(e.kind is EarKind.Owl or EarKind.Guard) return;
        if(e.room!=Room || chase) { if(!chase) e.hasGoal=false; if(!chase || e.room!=Hall.Vault) return; }
        // 書蟲喜歡亮的地方，看得到光點就會爬過去。
        e.seeing=e.kind==EarKind.Worm && Focused && !chase && Flat(spot,e.pos)<9 && (e.room!=Hall.Maze || Math.Abs(spot.X-e.pos.X)<1.6f) && (e.room!=Hall.Vault || spot.Z>-12.3f==e.pos.Z>-12.3f);
        if(e.seeing) { e.goal=spot; e.hasGoal=true; e.sniff=1.2f; }
        V to=chase?pos:e.hasGoal?e.goal:e.path[e.leg]; float speed=chase?(e.kind==EarKind.Worm?2.5f:2.3f)*hunt:e.hasGoal?1.5f:e.kind==EarKind.Worm?.8f:.9f, left=Flat(to,e.pos);
        float stop=e.hasGoal && !chase?.25f:.1f;
        if(left>stop)
        {
            float turn=MathF.Atan2(to.X-e.pos.X,to.Z-e.pos.Z)/Deg, d=Wrap(turn-e.yaw); e.yaw+=Math.Clamp(d,-260*Dt,260*Dt); float go=Math.Abs(d)<70?speed*Dt:0; e.pace+=go;
            var p=e.pos+new V(MathF.Sin(e.yaw*Deg),0,MathF.Cos(e.yaw*Deg))*Math.Min(go,left);
            foreach(var s in map.solids) if((s.room<0 || s.room==(int)e.room) && (s.gate!=0 || s.room<0 || s.h>1.2f)) Push(ref p,s.x0,s.z0,s.x1,s.z1,.42f);
            if(e.room==Hall.Vault && !chase) p.Z=e.kind==EarKind.Worm?Math.Clamp(p.Z,-11.5f,-7.6f):Math.Clamp(p.Z,-25.8f,-13);
            if(Flat(p,e.pos)<go*.3f && e.hasGoal) { e.sniff-=Dt*2; if(e.sniff<=0) e.hasGoal=false; }
            e.pos=p;
        }
        else if(e.hasGoal) { e.sniff-=Dt; if(e.sniff<=0) e.hasGoal=false; }
        else e.leg=(e.leg+1)%e.path.Length;
        // 迴轉書庫的書蟲會直接翻過書架。
        float lift=0; if(e.room==Hall.Maze) foreach(var r in map.rows) lift=Math.Max(lift,1-Math.Abs(e.pos.X-r.x)/1.15f); e.height=Toward(e.height,lift>.25f && !InGap(e.pos)?2.45f:0,Dt*3.4f);
        if(e.room==Hall.Vault || e.height<1)
        {
            float near=Flat(e.pos,pos); if(near>=(chase?.8f:.62f) || e.bump>0 || Math.Abs(pos.Y-e.pos.Y)>1) return;
            if(chase && !calm) { Scold(e); return; }
            e.bump=1.6f; e.alert=Math.Min(100,e.alert+60); e.calm=.6f; Say("worm_bump",e.Head); tip=Hint.Bumped;
        }
    }

    void Scold(Listener e)
    {
        caughtBy=e; scold=2.6f; scolds++; tries[(int)e.room]++; Say(e.kind is EarKind.Owl?"owl_hush":e.kind==EarKind.Worm?"worm_squeal":"guard_bell",e.Head); focus=false;
    }
    /// 吵醒館長：送回這一區的入口。還回去的書、開過的機關都留著。
    void Return()
    {
        var room=caughtBy.room; scold=0;
        if(carrying>=0 && !chase && HomeOf(carrying)==room) { if(carrying==(int)Tome.Storm) pull=0; carrying=-1; }
        foreach(var e in ears) if(e.room==room) Settle(e);
        foreach(var w in wads) if(w.room==room) { w.pos=w.home; w.held=false; }
        if(chase) StartChase(true); else Place(room);
        if(room==Hall.Storm) { stormClock=0; stormIndex=0; }
    }
    public static Hall HomeOf(int book) => (Tome)book switch { Tome.Index=>Hall.Maze, Tome.Storm=>Hall.Storm, Tome.Glass=>Hall.Glass, Tome.Dawn=>Hall.Vault, _=>Hall.Main };
    void Place(Hall room) { var e=map.enter[(int)room]; Put(new V(e.x,room==Hall.Vault?map.deep:0,e.z),e.yaw); }
    public float turnTo; public int placed;            // 每次被搬動，畫面要把鏡頭轉到 turnTo
    void Put(V p,float facing) { pos=p; vel=V.Zero; yaw=turnTo=facing; pitch=0; grounded=true; placed++; }
    public void Retreat() { if(scold>0 || finished) return; var room=Room; if(chase) { StartChase(true); return; } foreach(var e in ears) if(e.room==room) Settle(e); if(flying) flying=false; if(room==Hall.Storm) { stormClock=0; stormIndex=0; } Place(room); }

    // ---------------------------------------------------------------- 手：拿書、放書、撿紙團、丟紙團
    public enum Hint { None, Fell, Crumpled, Bumped, Wrong, Shaken }
    public Hint tip;
    /// 準星對到的東西，介面用它決定要顯示哪一句。
    public enum Aimed { Nothing, Book, Desk, Paper, Plate, Catalogue, Guess, Pull, Mirror }
    public Aimed aimed; public int aimedAt;
    public bool Near(V target,float reach=Reach,float angle=32) { var d=target-Eye; float l=d.Length(); return l<reach && (l<.45f || V.Dot(d/l,Aim)>MathF.Cos(angle*wide*Deg)); }
    public bool AtDesk => pos.Z>10.9f && Math.Abs(pos.X)<1.9f && pos.Y<.5f && pos.Z<13;
    void Look(Aimed what,int index) { if(aimed==Aimed.Nothing) { aimed=what; aimedAt=index; } }

    void Touch(Pad k)
    {
        aimed=Aimed.Nothing; aimedAt=-1;
        if(carrying>=0 && AtDesk) Look(Aimed.Desk,carrying);
        for(int i=0;i<Books && aimed==Aimed.Nothing;i++) if(!returned[i] && carrying!=i && BookOut(i) && Near(BookPos(i))) Look(Aimed.Book,i);
        TouchMaze(); TouchStorm(k); TouchGlass();
        for(int i=0;i<plates.Length;i++) { var p=map.plates[i]; if(!plates[i] && p.room==(int)Room && Near(new V(p.x,p.y,p.z),2.3f,20)) Look(Aimed.Plate,i); }
        for(int i=0;i<wads.Count;i++) if(papers<MaxPapers && !wads[i].held && wads[i].room==Room && wads[i].rest<=0 && Near(wads[i].pos+new V(0,.1f,0),2.2f,16)) Look(Aimed.Paper,i);
        if(k.Back && aimed==Aimed.Mirror) Crank(aimedAt,-1);
        if(!k.Use) return;
        switch(aimed)
        {
            case Aimed.Desk: GiveBack(); break;
            case Aimed.Book: if(carrying<0) Take(aimedAt); break;
            case Aimed.Plate: plates[aimedAt]=true; Say("plate"); break;
            case Aimed.Paper: wads[aimedAt].held=true; papers++; Say("paper_soft"); break;
            case Aimed.Catalogue: if(!cardRead) Say("card"); cardRead=true; cardShow=6; break;
            case Aimed.Guess: Guess(aimedAt); break;
            case Aimed.Mirror: Crank(aimedAt,1); break;
        }
    }
    public bool BookOut(int i) => (Tome)i switch { Tome.Moon=>portrait>=.6f, Tome.Tide=>true, Tome.Glass=>glassBook>=1, Tome.Dawn=>prank==Prank.Dizzy, _=>false };
    public V BookPos(int i) => (Tome)i switch { Tome.Moon=>new V(-5.50f,2.15f,6.95f), Tome.Tide=>new V(-3,3.86f,14.1f), Tome.Index=>FindPos(answer), Tome.Storm=>LapBook, Tome.Glass=>new V(8,1.42f,27.8f), _=>dawnPos };
    void Take(int i) { carrying=i; Say("take"); if(i==(int)Tome.Dawn) { prank=Prank.Caught; StartChase(false); } }
    void GiveBack() { returned[carrying]=true; carrying=-1; foreach(var e in ears) if(e.room==Hall.Main) e.alert=0; if(Count==Books) { finished=true; Say("finale"); } else Say("book_home"); }

    void Fly(Pad k)
    {
        if(k.Toss && papers>0 && !flying)
        {
            papers--; flying=true; var a=Aim; float up=pitch*Deg-.22f, c=MathF.Cos(up); shot=Eye+a*.3f; shotVel=new V(MathF.Sin(yaw*Deg)*c,-MathF.Sin(up),MathF.Cos(yaw*Deg)*c)*9.5f; Say("toss");
        }
        if(!flying) return;
        shotVel.Y-=9.8f*Dt; var next=shot+shotVel*Dt; var room=RoomOf(shot); float ground=room==Hall.Vault?Floor(new V(shot.X,0,shot.Z)):0; var q=next;
        foreach(var s in map.solids) if((s.room<0 || s.room==(int)room) && s.h>next.Y-ground && (s.gate==0 || !Open(s.gate))) Push(ref q,s.x0,s.z0,s.x1,s.z1,.08f);
        if(room==Hall.Main) foreach(var s in hall.solids) if(next.Y<1.1f) Push(ref q,s.x0,s.z0,s.x1,s.z1,.08f);
        if(room==Hall.Maze && next.Y<2.5f) for(int r=0;r<map.rows.Length;r++) { float x=map.rows[r].x,g=Gap(r); Push(ref q,x-.45f,-1,x+.45f,g-.95f,.08f); Push(ref q,x-.45f,g+.95f,x+.45f,12,.08f); }
        if(Flat(q,next)>1e-4f) { shotVel.X*=-.2f; shotVel.Z*=-.2f; } shot=q; if(shot.Y>ground+.09f) return;
        flying=false; shot.Y=ground; Say("paper_land",shot); Noise(shot,7,1.4f,true);
        var w=wads.Find(o => o.held); if(w!=null) { w.held=false; w.pos=shot; w.room=RoomOf(shot); w.rest=.6f; }
    }

    // ---------------------------------------------------------------- 金燈照到哪裡
    /// 光點落在哪裡。平面上找最近的牆，再看會不會先照到地板。
    public V spot;
    V Cast()
    {
        var a=Aim; float flat=MathF.Sqrt(a.X*a.X+a.Z*a.Z), best=Room==Hall.Main?12:16; if(flat<.02f) return pos;
        float dx=a.X/flat, dz=a.Z/flat; var e=Eye; foreach(var (x0,z0,x1,z1,h) in Blocks(Room)) if(h>1.3f) { float t=Slab(e.X,e.Z,dx,dz,x0,z0,x1,z1); if(t<best) best=t; }
        if(a.Y<-.02f) best=Math.Min(best,(e.Y-Floor(pos))/-a.Y*flat); return new V(e.X+dx*best,0,e.Z+dz*best);
    }
    // 擋光的東西每一步只整理一次，光線、照到與畫面都用同一份，不必每次重找，也不會一直產生垃圾。
    readonly List<(float x0,float z0,float x1,float z1,float h)> blocks=new();
    List<(float,float,float,float,float)> Blocks(Hall room) { if(blocks.Count==0 || blocked!=room) Gather(room); return blocks; }
    Hall blocked;
    void Gather(Hall room)
    {
        blocks.Clear(); blocked=room;
        foreach(var s in map.solids) if((s.room<0 || s.room==(int)room) && s.clear==0 && s.h>1.3f && (s.gate==0 || !Open(s.gate))) blocks.Add((s.x0,s.z0,s.x1,s.z1,s.h));
        if(room==Hall.Maze) for(int r=0;r<map.rows.Length;r++) { float x=map.rows[r].x,g=Gap(r); blocks.Add((x-.45f,-1,x+.45f,g-.95f,2.5f)); blocks.Add((x-.45f,g+.95f,x+.45f,12,2.5f)); }
    }
    static float Slab(float ox,float oz,float dx,float dz,float x0,float z0,float x1,float z1)
    {
        float a=0,b=1e9f; if(!Cut(ox,dx,x0,x1,ref a,ref b) || !Cut(oz,dz,z0,z1,ref a,ref b)) return 1e9f; return a>1e-4f?a:1e9f;
        static bool Cut(float o,float d,float lo,float hi,ref float a,ref float b) { if(MathF.Abs(d)<1e-6f) return o>lo && o<hi; float p=(lo-o)/d,q=(hi-o)/d; a=Math.Max(a,Math.Min(p,q)); b=Math.Min(b,Math.Max(p,q)); return a<b; }
    }
    /// 聚光有沒有照到這一點，中間不能有牆或柱子。
    public bool Lit(V target,float angle,float range)
    {
        if(!Focused) return false; var e=Eye; var d=target-e; float l=d.Length(); if(l>range || V.Dot(d/l,Aim)<MathF.Cos(angle*wide*Deg)) return false;
        float flat=Flat(target,e); if(flat<.3f) return true; foreach(var (x0,z0,x1,z1,h) in Blocks(Room)) if(h>1.3f && Slab(e.X,e.Z,(target.X-e.X)/flat,(target.Z-e.Z)/flat,x0,z0,x1,z1)<flat-.35f) return false; return true;
    }

    // ---------------------------------------------------------------- 大廳：會看人的畫像、跟著潮水漲落的紙階
    public float scan,portrait; public readonly float[] steps=new float[4];
    /// 0 是退潮，1 是滿潮。九秒一輪。
    public float Tide => .5f-.5f*MathF.Cos(clock*2*MathF.PI/9);
    static readonly float[] ebb={0,.20f,.45f,.80f};
    public float StepHeight(int i) => hall.steps[i].y-ebb[i]*(1-Smooth(Tide));
    void TickMain()
    {
        if(portrait>0) portrait=Math.Min(1,portrait+Dt*.8f);
        else if(Room==Hall.Main)
        {
            // 畫像只在安靜的時候開口：照著牠，同時不要發出腳步聲。
            bool on=Lit(new V(-5.8f,2.2f,6.95f),11,5.2f); scan=Math.Clamp(scan+Dt*(on && quiet>.5f?.7f:on?0:-1.2f),0,1); if(on && quiet<=.5f) tip=Hint.Shaken;
            if(scan>=1) { portrait=.001f; Say("portrait",new V(-5.8f,2.2f,6.95f),1.3f); }
        }
        for(int i=0;i<steps.Length;i++)
        {
            steps[i]=Math.Max(0,steps[i]-Dt); if(Room!=Hall.Main) continue;
            var p=new V(hall.steps[i].x,StepHeight(i),hall.steps[i].z); if(!Lit(p,17,8)) continue; if(steps[i]<=0) Say("step_paper",p,1.2f); steps[i]=8;
        }
    }
}
}
