using System;
using System.Collections.Generic;

namespace MingChuan.Level03_Dining
{
public enum Dish : byte { Rice, Noodle, Tea }
public enum GuestKind : byte { Student, Runner, Ghost }
public enum GuestState : byte { Walk, Push, Eat, Leave, Bite, Gone }
public enum Oops : byte { Reached, Dropped, Wrong, Lost }
public enum DineNews : byte { Enter, Serve, Yum, More, Bowl, Catch, Perfect, Teeter, Oops, Move, Wall, Bell, BellFull, Stage, Over, Again }

public sealed class Guest
{
    public int id, lane, look; public GuestKind kind; public float x, speed, t, from, to, nudge; public Dish first, second; public int eaten, since; public GuestState state; internal bool due;
    public int Needs => kind==GuestKind.Ghost?2:1; public Dish Want => eaten==0?first:second; public bool Waiting => state==GuestState.Walk;
    internal Guest Copy() => (Guest)MemberwiseClone();
}
public sealed class Plate { public int id, lane; public float x; public Dish dish; internal Plate Copy() => (Plate)MemberwiseClone(); }
public sealed class Bowl { public int id, lane; public float x, speed, edge; public Dish dish; internal Bowl Copy() => (Bowl)MemberwiseClone(); }
/// 這一格發生的事，畫面與聲音照著演。at 是吧台上的位置，power 看事件而定。
public struct DineEvent { public DineNews what; public int lane, id; public float at, power; public Dish dish; public Oops oops; public Guest guest; }

/// 滑盤送餐的全部規則。純 C#，不碰 UnityEngine：遊戲、證明程式與測試用同一份。
/// 吧台是一條線，x=0 在廚師這頭，x=Length 是門口。固定每秒 120 步，盤子和碗都用算的，沒有 Rigidbody。
///
/// 同一步裡的先後順序，全部偏向玩家：
///   按鍵（先換吧台再出餐，照按下的順序）→ 客人走 → 盤子滑並判定接住 → 空碗滑並判定接住 → 才判定客人走到底、碗掉落、盤子飛出去。
///   所以「剛好送到」贏過「剛好走到底」，「剛好趕到」贏過「剛好掉下去」。同一步有兩個失誤只扣一顆心。
/// 盤子走外側滑道、空碗走內側滑道，永遠不會互撞。
/// 盤子已經在路上才走進來（或剛吃完一份才轉過身）的客人，只接對的餐，不會把別人的那盤當成送錯。
public sealed class DineSim
{
    public const int Lanes=4, Hearts=3;
    public const float Step=1/120f, Length=10, Reach=.55f, Shot=.30f, PlateSpeed=12, Grip=.42f, CatchAt=.80f, Close=.40f, Teeter=.60f, Spacing=1.15f, GagTime=1.35f, Mercy=1.1f, BellTime=3.2f;

    public readonly List<Guest> guests=new(); public readonly List<Plate> plates=new(); public readonly List<Bowl> bowls=new(); public readonly List<DineEvent> news=new();
    public readonly List<Entry> queue=new(); public int next; float gap;
    public int stage, tries, lane, open=1, dishes=3, hearts=Hearts, combo, best, served, caught, perfect, lost, ids; public float gag, mercy, bell, ringing, time; public bool over, done, lesson, bells, frozen;
    /// 自由模式的調整：每段幾顆心、客人與空碗的快慢、失誤不扣心。
    public bool endless; public int full=Hearts; public float hurry=1, slide=1; public bool calm;
    float carry, arrived=9; int again; int lastServe=-1; Dish lastDish; float sinceServe=9; public float walk=.6f, back=4; public float heldUp;   // heldUp：因為怕來不及而多等了多久
    DinePilot scout; DineSim scoutSim;

    // ---------------------------------------------------------------- 開始一段
    /// tries 是這一段已經失敗幾次：重來時客人走得慢一點、隔得開一點，鈴也直接是滿的。
    public void Begin(int stage,int seed,int tries=0)
    {
        this.stage=stage; this.tries=tries; guests.Clear(); plates.Clear(); bowls.Clear(); queue.Clear(); next=0; gag=0; mercy=0; ringing=0; carry=0; hearts=full; over=done=false; served=caught=0; arrived=9; sinceServe=9; combo=0;
        var s=DineMenu.Stages[stage]; int row=lane+First; open=s.open; dishes=s.dishes; lesson=s.lesson; bells=s.bells; float ease=Math.Max(.66f,1-.11f*tries); again=0; walk=s.walk*ease*hurry; back=s.back*ease*slide; bell=!bells?0:tries>0?1:Math.Max(bell,.35f); lane=Math.Clamp(row-First,0,open-1); DineMenu.Fill(this,s,seed); foreach(var e in queue) e.gap/=ease; gap=queue.Count>0?queue[0].gap:0;
    }

    /// 還沒四條全開時，從第二排開始用；開到四條，最上面那排才加進來。lane+First 是第幾排，換段時廚師留在原來那一排。
    public int First => open==Lanes?0:1;

    /// 給「先試演一遍」用的複本：同樣的場面，但不再有新客人。
    public DineSim Ghost(DineSim into=null)
    {
        var c=into??new DineSim(); c.guests.Clear(); c.plates.Clear(); c.bowls.Clear(); c.news.Clear(); c.queue.Clear(); c.next=0; foreach(var g in guests) c.guests.Add(g.Copy()); foreach(var p in plates) c.plates.Add(p.Copy()); foreach(var b in bowls) c.bowls.Add(b.Copy());
        c.stage=stage; c.lane=lane; c.open=open; c.dishes=dishes; c.hearts=1; c.gag=gag; c.mercy=0; c.bell=0; c.bells=false; c.ringing=ringing; c.lesson=false; c.over=c.done=false; c.walk=walk; c.back=back; c.ids=ids; c.carry=0; c.combo=0; c.arrived=arrived; c.sinceServe=9; c.time=0; return c;
    }

    /// 練習：不照時段放人，要誰來就叫誰來，沒吃到的不扣也不催。
    public void Practice() { endless=true; lesson=true; calm=true; bells=false; bell=0; queue.Clear(); next=0; gap=0; walk*=.8f; }
    public void Call(int lane,Dish want,int look) { queue.Add(new Entry{gap=0,lane=lane,kind=GuestKind.Student,look=look,first=want,second=want}); gap=0; }
    public bool Empty => next>=queue.Count && plates.Count==0 && bowls.Count==0 && !guests.Exists(g=>g.state is GuestState.Walk or GuestState.Push or GuestState.Eat);

    void Tell(DineNews what,int lane=0,float at=0,float power=0,Dish dish=0,Guest g=null,int id=0,Oops oops=0) => news.Add(new DineEvent{what=what,lane=lane,at=at,power=power,dish=dish,guest=g,id=id,oops=oops});

    // ---------------------------------------------------------------- 玩家能做的三件事，按下的當下就算數
    /// 換吧台。演失誤的那一小段也能換，手不會被卡住。
    public bool Move(int way)
    {
        if(over || done) return false; int to=lane+way; if(to<0 || to>=open) { Tell(DineNews.Wall,lane,0,way); return false; }
        lane=to; arrived=0; Tell(DineNews.Move,lane,0,way); return true;
    }
    /// 把一份餐滑出去。同一條吧台、同一種餐，十分之一秒內連按兩下只算一下，手抖不會白送一盤。
    public bool Serve(Dish d)
    {
        if(over || done || gag>0 || (int)d>=dishes) return false; if(lastServe==lane && lastDish==d && sinceServe<.10f) return false;
        lastServe=lane; lastDish=d; sinceServe=0; var p=new Plate{id=++ids,lane=lane,x=Shot,dish=d}; plates.Add(p); Tell(DineNews.Serve,lane,p.x,0,d,null,p.id); return true;
    }
    /// 上菜鈴：大家先坐好，客人停下來等 BellTime 秒。
    public bool Ring()
    {
        if(over || done || gag>0 || !bells || bell<1 || ringing>0) return false; bell=0; ringing=BellTime; Tell(DineNews.Bell,lane); return true;
    }

    public void Advance(float dt)
    {
        if(frozen || float.IsNaN(dt) || dt<=0) return; carry+=Math.Min(dt,.25f); while(carry>=Step) { carry-=Step; Tick(); if(over || done) { carry=0; return; } }
    }
    /// 畫面用的內插比例。
    public float Blend => carry/Step;

    // ---------------------------------------------------------------- 一步
    public void Tick()
    {
        const float dt=Step; if(over || done) return; arrived+=dt; sinceServe+=dt; if(gag>0) { gag-=dt; return; } time+=dt; if(mercy>0) mercy-=dt; if(ringing>0) ringing-=dt;
        Door(dt); Walk(dt); Slide(dt); Return(dt);
        for(int i=0;i<guests.Count && !over;i++) { var g=guests[i]; if(g.Waiting && g.x<=Reach) { g.state=GuestState.Bite; g.t=0; if(lesson) Again(g); Fail(Oops.Reached,g.lane,g.x,g.Want,g); } }
        guests.RemoveAll(g=>g.state==GuestState.Gone); if(over) return;
        if(!endless && next>=queue.Count && plates.Count==0 && bowls.Count==0 && !guests.Exists(g=>g.state is GuestState.Walk or GuestState.Push or GuestState.Eat)) { done=true; Tell(DineNews.Stage,0,0,stage); }
    }

    /// 門口：時間到、門口沒有擠著人、而且算過「加上這一位還應付得來」才放客人進來。場上沒事做的時候會來得快一點。
    void Door(float dt)
    {
        if(next>=queue.Count) return; bool idle=!guests.Exists(g=>g.Waiting); gap-=dt*(idle?2.4f:1); if(gap>0) return; var e=queue[next]; foreach(var g in guests) if(g.lane==e.lane && g.Waiting && g.x>Length+.4f-Spacing) return;
        if(mercy>0 && !lesson) return; var n=new Guest{id=++ids,lane=e.lane,kind=e.kind,look=e.look,first=e.first,second=e.second,x=Length+.4f,since=ids,speed=walk*(e.kind==GuestKind.Runner?1.7f:e.kind==GuestKind.Ghost?.78f:1),state=GuestState.Walk}; guests.Add(n);
        if(!lesson && !Fits()) { guests.RemoveAt(guests.Count-1); gap=.25f; heldUp+=.25f; return; }
        next++; gap+=next<queue.Count?queue[next].gap:0; if(gap<0) gap=0; Tell(DineNews.Enter,n.lane,n.x,0,n.first,n,n.id);
    }
    /// 用手腳不算快的駕駛員從現在這個場面試演到底，一顆心都不能掉。
    bool Fits() { scoutSim=Ghost(scoutSim); scout??=new DinePilot(DinePilot.Scout); scout.Reset(1); return scout.Clears(scoutSim,30); }

    void Walk(float dt)
    {
        foreach(var g in guests)
        {
            g.t+=dt; switch(g.state)
            {
                case GuestState.Walk:
                    if(g.nudge>0) { float s=Math.Min(g.nudge,7*dt); g.nudge-=s; float room=Length+.4f; foreach(var o in guests) if(o!=g && o.lane==g.lane && o.Waiting && (o.x>g.x || o.x==g.x && o.id>g.id)) room=Math.Min(room,o.x-Spacing); g.x=Math.Max(g.x,Math.Min(room,g.x+s)); break; }
                    if(ringing>0) break; float to=g.x-g.speed*dt; foreach(var o in guests) if(o!=g && o.lane==g.lane && o.Waiting && (o.x<g.x || o.x==g.x && o.id<g.id) && to<o.x+Spacing) to=Math.Min(g.x,o.x+Spacing); g.x=to; break;
                case GuestState.Push: float k=Math.Min(1,g.t/.48f); g.x=g.from+(g.to-g.from)*(1-(1-k)*(1-k)); if(k>=1) { g.state=GuestState.Eat; g.t=0; } break;
                case GuestState.Eat:
                    if(g.t<(g.kind==GuestKind.Ghost?.75f:1.0f)) break; var d=g.Want; g.eaten++; var b=new Bowl{id=++ids,lane=g.lane,x=Math.Min(Length-.3f,g.x-.35f),speed=back,edge=0,dish=d}; bowls.Add(b); bool more=g.eaten<g.Needs; g.state=more?GuestState.Walk:GuestState.Leave; g.since=ids; g.t=0; Tell(more?DineNews.More:DineNews.Bowl,g.lane,b.x,0,d,g,b.id); break;
                case GuestState.Leave: g.x+=2.8f*dt; if(g.x>Length+2.2f || g.t>5) g.state=GuestState.Gone; break;
                case GuestState.Bite: if(g.t>.9f) g.state=GuestState.Gone; break;
            }
        }
    }

    void Slide(float dt)
    {
        for(int i=0;i<plates.Count;i++)
        {
            var p=plates[i]; float a=p.x, z=a+PlateSpeed*dt; Guest hit=null; foreach(var g in guests) if(g.lane==p.lane && g.Waiting && (g.since<=p.id || g.Want==p.dish) && g.x>=a-Grip && g.x<=z+Grip && (hit==null || g.x<hit.x || g.x==hit.x && g.id<hit.id)) hit=g; p.x=z;
            if(hit!=null)
            {
                plates.RemoveAt(i--); if(hit.Want!=p.dish) { Fail(Oops.Wrong,p.lane,hit.x,p.dish,hit); if(over || gag>0) return; continue; }
                served++; Up(1,.045f); bool half=hit.kind==GuestKind.Ghost && hit.eaten==0; hit.from=hit.x; hit.to=Math.Min(Length-.4f,hit.x+(half?3.2f:5f)); hit.nudge=0; hit.state=GuestState.Push; hit.t=0; Tell(DineNews.Yum,p.lane,hit.x,half?.5f:1,p.dish,hit,p.id); continue;
            }
            if(a>=Length+.5f) { plates.RemoveAt(i--); Fail(Oops.Lost,p.lane,z,p.dish,null); if(over || gag>0) return; }
        }
    }

    void Return(float dt)
    {
        for(int i=0;i<bowls.Count;i++)
        {
            var b=bowls[i]; if(b.x>0) b.x=Math.Max(0,b.x-b.speed*dt); else { if(b.edge==0) Tell(DineNews.Teeter,b.lane,0,0,b.dish,null,b.id); b.edge+=dt; }
            if(lane==b.lane && b.x<=CatchAt)
            {
                // 站著等是普通接住；碗快掉了才趕到，就是漂亮的一接
                bool fine=arrived<.30f && b.x<=Close; bowls.RemoveAt(i--); caught++; if(fine) perfect++; Up(fine?2:1,fine?.13f:.045f); Tell(fine?DineNews.Perfect:DineNews.Catch,b.lane,b.x,b.edge/Teeter,b.dish,null,b.id); continue;
            }
            if(b.edge>=Teeter) { bowls.RemoveAt(i--); Fail(Oops.Dropped,b.lane,0,b.dish,null); if(over) return; }
        }
    }

    void Up(int n,float fill) { combo+=n; best=Math.Max(best,combo); if(!bells) return; bool was=bell>=1; bell=Math.Min(1,bell+fill); if(!was && bell>=1) Tell(DineNews.BellFull); }
    /// 教學段沒吃到的客人會再來一次，最多六次，放著不玩也會結束。
    void Again(Guest g) { if(again++<6) queue.Add(new Entry{gap=.8f,lane=g.lane,kind=g.kind,look=g.look,first=g.Want,second=g.second}); }

    /// 失誤：停下來把笑話演完，其他客人退一步，同一條吧台上飛著的盤子收掉，不會連環出事。教學段不扣心，也不推人。
    void Fail(Oops why,int at,float x,Dish d,Guest g)
    {
        bool again=mercy>0, free=again || lesson; combo=0; lost++; if(!free && !calm) hearts--; Tell(DineNews.Oops,at,x,free?0:1,d,g,0,why); if(again) return;
        mercy=Mercy; gag=GagTime; if(!lesson) foreach(var o in guests) if(o.Waiting) o.nudge=1.5f; foreach(var b in bowls) { b.edge=0; if(b.x<1.2f) b.x=Math.Min(1.2f,b.x+.8f); } plates.RemoveAll(p=>p.lane==at);
        if(hearts<=0) { over=true; Tell(DineNews.Over,at); }
    }

    /// 把這條吧台上飛著的盤子，照會撞到誰一盤一盤對過去；對得上的客人標成「餐在路上」。
    void Match(int l)
    {
        foreach(var g in guests) if(g.lane==l) g.due=false; float before=float.MaxValue;
        while(true)
        {
            Plate p=null; foreach(var q in plates) if(q.lane==l && q.x<before && (p==null || q.x>p.x)) p=q; if(p==null) return; before=p.x;
            Guest hit=null; foreach(var g in guests) if(g.lane==l && g.Waiting && !g.due && g.x>=p.x-Grip && (g.since<=p.id || g.Want==p.dish) && (hit==null || g.x<hit.x || g.x==hit.x && g.id<hit.id)) hit=g; if(hit!=null && hit.Want==p.dish) hit.due=true;
        }
    }
    /// 這條吧台上，還沒有對的餐在路上的客人裡最前面的一位。
    public Guest Unserved(int l)
    {
        Match(l); Guest best=null; foreach(var g in guests) if(g.lane==l && g.Waiting && !g.due && (best==null || g.x<best.x || g.x==best.x && g.id<best.id)) best=g; return best;
    }
    /// 對的餐已經朝這位客人滑過去了嗎。
    public bool Coming(Guest g) { Match(g.lane); return g.due; }
    public bool Sane() { foreach(var g in guests) if(!(g.x>-1 && g.x<Length+3)) return false; foreach(var p in plates) if(!(p.x>=0 && p.x<Length+2)) return false; foreach(var b in bowls) if(!(b.x>=0 && b.x<=Length)) return false; return lane>=0 && lane<open && hearts>=0 && hearts<=Hearts && bell>=0 && bell<=1; }
}
}
