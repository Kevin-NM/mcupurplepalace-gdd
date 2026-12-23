using System;
using System.Collections.Generic;
using V = System.Numerics.Vector3;
using static MingChuan.Level06_Library.LibMath;

namespace MingChuan.Level06_Library
{
/// 自動玩家，只有測試與證明程式會用。用和玩家一樣的操作走完整關。
/// think 是看懂一件事要想多久，turn 是每秒轉幾度，slip 是該小聲卻走快的機率，roam 是多繞幾個地方。
public sealed class LibraryPilot
{
    public float think=.15f, turn=420, slip, roam; public bool deaf,greedy;       // deaf：不理雷聲與書架聲，想走就走。greedy：順路把藏書票都收齊
     public string stage=""; public readonly List<(string what,float at,int scolds)> log=new(); public Action<string> Mark;
    readonly LibrarySim s; readonly Random dice; readonly IEnumerator<Pad> script; float yaw,pitch; int placed=-1; bool careless; float carelessFor;
    const float Cell=.25f; const int W=160,H=252; const float X0=-23,Z0=-28.5f; readonly bool[] wall=new bool[W*H]; readonly float[] cost=new float[W*H]; readonly int[] from=new int[W*H]; List<V> route=new(); float planned=-9; V routeTo;

    public LibraryPilot(LibrarySim sim,int seed) { s=sim; dice=new Random(seed); yaw=sim.yaw; script=Play().GetEnumerator(); }
    public Pad Next()
    {
        if(placed!=s.placed) { placed=s.placed; yaw=s.turnTo; pitch=0; route.Clear(); planned=-9; }
        if(s.scold>0 || !script.MoveNext()) return new Pad{Yaw=yaw,Pitch=pitch};
        var p=script.Current; p.Yaw=yaw; p.Pitch=pitch; return p;
    }
    void Note(string what) { stage=what; log.Add((what,s.clock,s.scolds)); Mark?.Invoke(what); }

    // ---------------------------------------------------------------- 基本動作
    bool Face(V p,float close=2.5f)
    {
        var d=p-s.Eye; float y=MathF.Atan2(d.X,d.Z)/Deg, q=-MathF.Atan2(d.Y,MathF.Sqrt(d.X*d.X+d.Z*d.Z))/Deg, step=turn*LibrarySim.Dt; float a=Wrap(y-yaw),b=q-pitch; yaw+=Math.Clamp(a,-step,step); pitch=Math.Clamp(pitch+Math.Clamp(b,-step,step),-75,75); return Math.Abs(a)<close && Math.Abs(b)<close;
    }
    IEnumerable<Pad> Wait(float t) { for(float e=s.clock+t;s.clock<e;) yield return default; }
    IEnumerable<Pad> Think(float times=1) => Wait(think*times*(.7f+.6f*(float)dice.NextDouble()));
    IEnumerable<Pad> Tap(V look,Func<bool> aim) { for(float e=s.clock+3;s.clock<e;) { Face(look); if(aim()) { yield return new Pad{Use=true}; yield return default; yield break; } yield return default; } }

    void Plan(V to)
    {
        routeTo=to; planned=s.clock; var room=s.Room; Array.Clear(wall,0,wall.Length); const float r=.36f;
        void Block(float x0,float z0,float x1,float z1) { int a=Math.Max(0,(int)MathF.Ceiling((x0-r-X0)/Cell)),b=Math.Min(W-1,(int)((x1+r-X0)/Cell)),c=Math.Max(0,(int)MathF.Ceiling((z0-r-Z0)/Cell)),d=Math.Min(H-1,(int)((z1+r-Z0)/Cell)); for(int j=c;j<=d;j++) for(int i=a;i<=b;i++) wall[j*W+i]=true; }
        foreach(var o in s.hall.solids) Block(o.x0,o.z0,o.x1,o.z1); foreach(var o in s.map.solids) if(o.gate==0 || !s.Open(o.gate)) Block(o.x0,o.z0,o.x1,o.z1);
        if(room==Hall.Maze) for(int i=0;i<s.map.rows.Length;i++) { float x=s.map.rows[i].x,g=s.Gap(i); Block(x-.45f,-1,x+.45f,g-.95f); Block(x-.45f,g+.95f,x+.45f,12); }
        litter.Clear(); if(!s.chase) foreach(var w in s.wads) if(!w.held && w.room==room) litter.Add(w.pos);
        int At(V p) => Math.Clamp((int)((p.Z-Z0)/Cell+.5f),0,H-1)*W+Math.Clamp((int)((p.X-X0)/Cell+.5f),0,W-1);
        int goal=At(to),start=At(s.pos); wall[goal]=wall[start]=false; Array.Fill(cost,1e9f); cost[goal]=0; var q=new PriorityQueue(); q.Push(goal,0); route=new();
        while(q.Pop(out int n,out float c)) { if(c>cost[n]+1e-4f) continue; if(n==start) break; int x=n%W,z=n/W; for(int a=-1;a<2;a++) for(int b=-1;b<2;b++) { if((a|b)==0 || (uint)(x+a)>=W || (uint)(z+b)>=H) continue; int m=n+b*W+a; if(wall[m] || a!=0 && b!=0 && (wall[n+a] || wall[n+b*W])) continue; float k=c+(a!=0 && b!=0?1.414f:1)*(1+Danger(m)); if(k<cost[m]-1e-4f) { cost[m]=k; from[m]=n; q.Push(m,k); } } }
        if(cost[start]>1e8f) return; for(int n=start,i=0;n!=goal && i<900;i++) { n=from[n]; route.Add(new V(X0+n%W*Cell,to.Y,Z0+n/W*Cell)); }
    }
    /// 貼在牆邊時格子圖會說四面都是牆，先走到最近的空格。
    V Free() { float best=9; var at=s.pos; int i0=(int)((s.pos.X-X0)/Cell+.5f),j0=(int)((s.pos.Z-Z0)/Cell+.5f); for(int j=j0-5;j<=j0+5;j++) for(int i=i0-5;i<=i0+5;i++) { if((uint)i>=W || (uint)j>=H || wall[j*W+i]) continue; var q=new V(X0+i*Cell,s.pos.Y,Z0+j*Cell); float d=Flat(q,s.pos); if(d>.2f && d<best) { best=d; at=q; } } return at; }
    float Danger(int m) { float x=X0+m%W*Cell,z=Z0+m/W*Cell,c=0; foreach(var e in s.ears) if(e.room==s.Room && e.kind is EarKind.Worm or EarKind.Walker) { float d=MathF.Sqrt((e.pos.X-x)*(e.pos.X-x)+(e.pos.Z-z)*(e.pos.Z-z)); if(d<2.4f) c+=(2.4f-d)*3; } foreach(var w in litter) { float d=(w.X-x)*(w.X-x)+(w.Z-z)*(w.Z-z); if(d<.25f) c+=9; } return c; }
    readonly List<V> litter=new();        // 紙團繞得開就繞，繞不開才踩過去
    sealed class PriorityQueue
    {
        readonly List<(float k,int n)> h=new(); public void Push(int n,float k) { h.Add((k,n)); int i=h.Count-1; while(i>0 && h[(i-1)/2].k>h[i].k) { (h[i],h[(i-1)/2])=(h[(i-1)/2],h[i]); i=(i-1)/2; } }
        public bool Pop(out int n,out float k) { n=0; k=0; if(h.Count==0) return false; (k,n)=h[0]; h[0]=h[^1]; h.RemoveAt(h.Count-1); int i=0; while(true) { int c=2*i+1; if(c>=h.Count) break; if(c+1<h.Count && h[c+1].k<h[c].k) c++; if(h[i].k<=h[c].k) break; (h[i],h[c])=(h[c],h[i]); i=c; } return true; }
    }

    /// 這一步走快會不會被聽見。
    bool Heard(bool sneak) { if(s.Masked) return false; var (walk,tip)=LibrarySim.Loud(s.Under(s.pos)); float r=(sneak?tip:walk)+.9f; foreach(var e in s.ears) if(e.room==s.Room && Flat(e.pos,s.pos)<r*s.Keen(e)) return true; return false; }
    Pad Toward(V to,bool? sneak=null)
    {
        var d=to-s.pos; float want=MathF.Atan2(d.X,d.Z)/Deg,step=turn*LibrarySim.Dt,a=Wrap(want-yaw); yaw+=Math.Clamp(a,-step,step); pitch=LibMath.Toward(pitch,6,step);
        carelessFor-=LibrarySim.Dt; if(carelessFor<=0) { carelessFor=1.2f; careless=dice.NextDouble()<slip; }
        float rel=(want-yaw)*Deg; return new Pad{X=MathF.Sin(rel),Z=MathF.Cos(rel),Sneak=sneak??(Heard(false) && !careless)};
    }
    /// 走到一個地方；路被書架擋住就等它再打開。
    IEnumerable<Pad> Go(V to,float close=.35f,bool? sneak=null,float limit=90)
    {
        for(float end=s.clock+limit;s.clock<end && Flat(s.pos,to)>close;)
        {
            if(s.clock-planned>.5f || Flat(routeTo,to)>.3f) Plan(to);
            while(route.Count>1 && Flat(route[0],s.pos)<.3f) route.RemoveAt(0);
            // 書蟲正對著過來就先站住，等牠過去。
            Listener by=null; foreach(var e in s.ears) if(!s.chase && e.room==s.Room && e.kind is EarKind.Worm or EarKind.Walker && e.height<1 && Flat(e.pos,s.pos)<1.15f) by=e;
            if(by!=null) { var away=s.pos-by.pos; away.Y=0; if(away.Length()>.01f) { yield return Toward(s.pos+away*2,true); continue; } }
            if(route.Count==0) { var free=Free(); yield return Flat(free,s.pos)>.05f?Toward(free,true):default; continue; }
            yield return Toward(route.Count>2 && Flat(route[1],s.pos)<.6f?route[1]:route[0],sneak);
        }
        if(limit>=60 && Flat(s.pos,to)>close+.4f) Note("STUCK going to "+to);
    }
    static V P(float x,float z,float y=0) => new(x,y,z);

    // ---------------------------------------------------------------- 整關
    IEnumerable<Pad> Play()
    {
        foreach(var p in Think(8)) yield return p;
        while(!s.finished)
        {
            int n=s.Count; Tome next=Tome.None; foreach(var b in new[]{Tome.Moon,Tome.Tide,Tome.Index,Tome.Storm,Tome.Glass,Tome.Dawn}) if(!s.returned[(int)b]) { next=b; break; }
            if(next==Tome.None) yield break;
            if(next!=Tome.Index && s.carrying<0) for(float e=s.clock+200;s.clock<e && s.Room==Hall.Maze && Node(s.pos)!=0;) foreach(var p in Cross(_ => 0)) yield return p;
            if(s.carrying<0) { Note("找"+LibrarySim.Names[(int)next]); if(greedy) foreach(var p in Plates(LibrarySim.HomeOf((int)next),next)) yield return p; foreach(var p in Fetch(next)) yield return p; if(s.carrying<0) continue; Note("拿到"+LibrarySim.Names[(int)next]); }
            foreach(var p in Bring()) yield return p; if(s.Count>n) { Note("歸還"+LibrarySim.Names[(int)next]); foreach(var p in Think(5)) yield return p; }
        }
    }
    IEnumerable<Pad> Bring()
    {
        if(s.carrying==(int)Tome.Storm && s.Room==Hall.Storm) { foreach(var p in Go(P(-.8f,30.8f))) yield return p; }
        if(s.Room==Hall.Maze) for(float e=s.clock+200;s.clock<e && s.Room==Hall.Maze && Node(s.pos)!=0;) foreach(var p in Cross(_ => 0)) yield return p;
        if(s.pos.Y>2) { foreach(var p in Climb(false)) yield return p; }
        foreach(var p in Go(P(0,11.9f),.35f)) yield return p; if(s.carrying>=0 && s.AtDesk) foreach(var p in Tap(P(0,12.6f,1.5f),() => s.aimed==LibrarySim.Aimed.Desk)) yield return p;
    }
    IEnumerable<Pad> Fetch(Tome book) => book switch { Tome.Moon=>Moon(), Tome.Tide=>Tide(), Tome.Index=>Maze(), Tome.Storm=>Storm(), Tome.Glass=>Glass(), _=>Vault() };
    IEnumerable<Pad> Plates(Hall room,Tome next)
    {
        if(room==Hall.Vault && !s.gateOpen) { foreach(var p in Vault()) yield return p; if(!s.gateOpen) yield break; }
        for(int i=0;i<s.plates.Length;i++)
        {
            var q=s.map.plates[i]; if(q.room!=(int)room || s.plates[i] || q.y>3 && next!=Tome.Tide) continue; if(q.y>3) { foreach(var p in Climb(true)) yield return p; foreach(var p in Drive(P(-5.0f,13.1f),4,true)) yield return p; }
            float y=room==Hall.Vault?s.map.deep:0; var at=new V(q.x+MathF.Sin(q.yaw*Deg)*1.1f,y,q.z+MathF.Cos(q.yaw*Deg)*1.1f); if(room==Hall.Main && q.y<3) foreach(var p in Go(at,.4f,true)) yield return p;
            else if(room==Hall.Maze) { foreach(var p in Go(P(-8,4.4f))) yield return p; for(float e=s.clock+150;s.clock<e && Node(s.pos)!=Node(at) && s.Room==Hall.Maze;) foreach(var p in Cross(_ => Node(at))) yield return p; foreach(var p in Go(at,.4f)) yield return p; }
            else if(q.y<3) foreach(var p in Go(at,.4f)) yield return p;
            foreach(var p in Tap(new V(q.x,q.y,q.z),() => s.aimed==LibrarySim.Aimed.Plate)) yield return p; Note((s.plates[i]?"收下藏書票 ":"沒拿到藏書票 ")+(i+1));
        }
        if(room==Hall.Maze) for(float e=s.clock+200;s.clock<e && s.Room==Hall.Maze && Node(s.pos)!=0;) foreach(var p in Cross(_ => 0)) yield return p;
    }
    IEnumerable<Pad> Shine(V at,Func<bool> done,float limit) { for(float e=s.clock+limit;s.clock<e && !done() && s.scold<=0;) { Face(at,1); yield return new Pad{Focus=true}; } }
    IEnumerable<Pad> Grab(int book) { foreach(var p in Tap(s.BookPos(book),() => s.aimed==LibrarySim.Aimed.Book && s.aimedAt==book)) yield return p; }

    IEnumerable<Pad> Moon()
    {
        if(roam>0) foreach(var p in Go(P(2.6f,3))) yield return p; foreach(var p in Think(3)) yield return p;
        foreach(var p in Go(P(-2.7f,6.5f))) yield return p; foreach(var p in Shine(P(-5.8f,6.95f,2.2f),() => s.portrait>=1,9)) yield return p; foreach(var p in Go(P(-4.5f,6.95f))) yield return p; foreach(var p in Grab(0)) yield return p;
    }
    IEnumerable<Pad> Climb(bool up)
    {
        if(!up)
        {
            // 從欄杆缺口走下來，紙階還亮著就一階一階下，不然跳下去會很吵。
            foreach(var p in Drive(P(-3.0f,13.0f,2.6f),1.5f,true)) yield return p; for(float e=s.clock+20;s.clock<e;) { for(int i=3;i>=0;i--) foreach(var p in Shine(P(s.hall.steps[i].x,s.hall.steps[i].z,s.StepHeight(i)),() => s.steps[i]>7.5f,2)) yield return p; if(s.Tide>.8f) break; yield return default; }
            for(int i=3;i>=0;i--) foreach(var p in Drive(P(s.hall.steps[i].x,s.hall.steps[i].z),2,true)) yield return p; foreach(var p in Drive(P(.2f,9.3f),2,true)) yield return p; yield break;
        }
        foreach(var p in Go(P(.5f,8.0f),.3f,true)) yield return p;
        for(int tries=0;tries<12 && s.pos.Y<2.5f;tries++)
        {
            if(s.scold>0) yield break; foreach(var p in Go(P(.3f,8.6f),.3f,true)) yield return p;
            for(int i=0;i<4;i++) foreach(var p in Shine(P(s.hall.steps[i].x,s.hall.steps[i].z,s.StepHeight(i)),() => s.steps[i]>7.6f,2)) yield return p;
            for(int i=0;i<4;i++) { foreach(var p in Drive(P(s.hall.steps[i].x,s.hall.steps[i].z),1.6f,true)) yield return p; }
            for(float e=s.clock+7;s.clock<e && s.StepHeight(3)<2.04f && s.pos.Y>1;) { Face(P(s.hall.steps[3].x,s.hall.steps[3].z,s.StepHeight(3))); yield return new Pad{Focus=true}; }
            foreach(var p in Drive(P(-3.1f,12.9f),1.6f,true)) yield return p;
        }
    }
    /// 不看地圖，直接往那邊走。
    IEnumerable<Pad> Drive(V to,float limit,bool sneak) { for(float e=s.clock+limit;s.clock<e && Flat(s.pos,to)>.22f && s.scold<=0;) yield return Toward(to,sneak); }
    IEnumerable<Pad> Tide() { foreach(var p in Think(4)) yield return p; if(s.pos.Y<2) foreach(var p in Climb(true)) yield return p; foreach(var p in Drive(P(-3f,13.2f),2,true)) yield return p; foreach(var p in Grab(1)) yield return p; }

    IEnumerable<Pad> Maze()
    {
        foreach(var p in Go(P(-8.0f,4.4f))) yield return p; foreach(var p in Think(3)) yield return p;
        if(!s.cardRead) { foreach(var p in Go(P(-7.6f,1.2f),.4f)) yield return p; foreach(var p in Tap(P(-7.5f,.05f,1.0f),() => s.aimed==LibrarySim.Aimed.Catalogue)) yield return p; foreach(var p in Think(6)) yield return p; }
        int target=s.answer; if(roam>0 && !s.wrong[3] && dice.NextDouble()<roam) target=3;
        var f=s.map.finds[target]; V Stand() { var q=s.FindPos(target); return new V(q.X+f.side*.85f,0,Math.Clamp(q.Z,-.5f,11.5f)); }
        for(float e=s.clock+150;s.clock<e;)
        {
            if(s.scold>0 || s.Room!=Hall.Maze) yield break; var at=Stand();
            if(s.FindOut(target) && Flat(s.pos,at)<.5f) { foreach(var p in Tap(s.FindPos(target),() => s.aimed==LibrarySim.Aimed.Guess && s.aimedAt==target)) yield return p; if(s.carrying>=0 || s.wrong[target]) yield break; }
            if(Node(s.pos)==Shelf(target,Phase) && s.FindOut(target)) foreach(var p in Go(at,.4f,null,.5f)) { yield return p; if(Flat(at,Stand())>.6f) break; }
            else if(Node(s.pos)==Shelf(target,Phase)) yield return default;
            else foreach(var p in Cross(k => Shelf(target,k))) yield return p;
        }
    }
    // 迴轉書庫的走法：七個站（走道 0、1 前後半、2、3 前後半、4），一次一個相位往後想。
    static int Node(V p) { int a=p.X>-10?0:p.X>-13?1:p.X>-16?2:p.X>-19?3:4; bool far=p.Z>5.5f; return a switch { 0=>0, 1=>far?2:1, 2=>3, 3=>far?5:4, _=>6 }; }
    static int Aisle(int node) => node switch { 0=>0, 1 or 2=>1, 3=>2, 4 or 5=>3, _=>4 };
    int Phase => ((int)(s.mazeClock/LibrarySim.Beat)+(s.mazeClock%LibrarySim.Beat>LibrarySim.Hold-.4f?1:0))%4;
    int Shelf(int find,int phase) { var f=s.map.finds[find]; var r=s.map.rows[f.row]; float z=r.gaps[phase]+f.off; return z<-.6f || z>11.6f?-1:Node(new V(r.x+f.side,0,z)); }
    int Behind(int node,int row,int phase) { int a=Aisle(node); float g=s.map.rows[row].gaps[phase]; bool far=g>5.5f; if((node==1 || node==4) && far || (node==2 || node==5) && !far) return -1; return Node(new V(s.map.rows[row].x+(row==a?-1.5f:1.5f),0,g)); }
    IEnumerable<Pad> Cross(Func<int,int> goal)
    {
        int start=Node(s.pos),now=Phase; var seen=new Dictionary<int,(int back,int row)>(); var q=new Queue<int>(); q.Enqueue(start); seen[start]=(-1,-1); int found=-1;
        while(q.Count>0) { int c=q.Dequeue(),n=c%10,w=c/10; if(goal((now+w)%4)==n) { found=c; break; } if(w>14) continue; int a=Aisle(n); foreach(int r in new[]{a,a-1}) if(r>=0 && r<4) { int m=Behind(n,r,(now+w)%4),k=w*10+m; if(m>=0 && !seen.ContainsKey(k)) { seen[k]=(c,r); q.Enqueue(k); } } int x=(w+1)*10+n; if(!seen.ContainsKey(x)) { seen[x]=(c,-1); q.Enqueue(x); } }
        if(found<0 || found==start) { yield return default; yield break; }
        var plan=new List<(int from,int row)>(); for(int c=found;seen[c].back>=0;c=seen[c].back) plan.Add((seen[c].back,seen[c].row)); plan.Reverse(); int first=plan.FindIndex(o => o.row>=0); if(first<0) { yield return default; yield break; }
        var (at,row)=plan[first]; int ph=(now+at/10)%4; float x0=s.map.rows[row].x,g=s.map.rows[row].gaps[ph]; int side=Aisle(start)==row?1:-1;
        if(first==0) { foreach(var p in Go(new V(x0-side*1.4f,0,g),.4f,null,2.5f)) { yield return p; if(Node(s.pos)!=start && Math.Abs(s.pos.X-x0)>.9f) break; } }
        else foreach(var p in Go(new V(x0+side*1.0f,0,g),.45f,null,1)) yield return p;
        yield return default;
    }
    IEnumerable<Pad> Masked(V to,float need) { for(float e=s.clock+40;!deaf && s.clock<e && s.Thunder<need;) yield return default; foreach(var p in Think(1)) yield return p; foreach(var p in Go(to)) yield return p; }
    IEnumerable<Pad> Storm()
    {
        if(s.carrying>=0) yield break;
        foreach(var p in Go(P(-4.4f,17.6f))) yield return p; foreach(var p in Think(5)) yield return p;
        foreach(var p in Masked(P(-8.8f,21.4f),1.6f)) yield return p; if(s.scold>0 || s.pos.Z<19) yield break; foreach(var p in Think(2)) yield return p;
        foreach(var p in Masked(P(-4.8f,24.9f),1.6f)) yield return p; if(s.scold>0 || s.pos.Z<22) yield break; foreach(var p in Think(2)) yield return p;
        foreach(var p in Masked(P(-9.4f,30.9f),3.0f)) yield return p; if(s.scold>0 || s.pos.Z<28) yield break; foreach(var p in Think(2)) yield return p;
        for(float e=s.clock+60;s.clock<e && s.carrying<0 && s.scold<=0;) { Face(s.BookPos(3)); yield return new Pad{Hold=(deaf || s.Thunder>.25f) && s.aimed==LibrarySim.Aimed.Pull}; }
    }
    IEnumerable<Pad> Glass()
    {
        foreach(var p in Go(P(4.5f,18.4f))) yield return p; foreach(var p in Think(6)) yield return p;
        if(!s.bloomed[0]) { foreach(var p in Go(P(6.6f,24.0f))) yield return p; foreach(var p in Shine(P(1.45f,24,1.5f),() => s.bloomed[0],8)) yield return p; foreach(var p in Think(4)) yield return p; }
        if(!s.bloomed[1]) { foreach(var p in Mirror(0)) yield return p; foreach(var p in Go(P(7.4f,19.6f))) yield return p; foreach(var p in Shine(P(13.7f,19.6f,1.5f),() => s.bloomed[1],8)) yield return p; foreach(var p in Think(4)) yield return p; }
        if(!s.mothSettled) { foreach(var p in Go(P(4.6f,21.0f),.5f)) yield return p; for(float e=s.clock+25,k=0;s.clock<e && !s.mothSettled && s.scold<=0;k+=LibrarySim.Dt) { var m=s.mothPos; var lamp=P(s.map.nightlamp.x,s.map.nightlamp.z,1.2f); var d=lamp-m; d.Y=0; float l=d.Length(); Face(l>1.5f?new V(Math.Max(1.4f,m.X+d.X/l*1.6f),.6f,m.Z+d.Z/l*1.6f):lamp); yield return new Pad{Focus=true}; } foreach(var p in Think(3)) yield return p; }
        if(!s.bloomed[2]) { foreach(var p in Mirror(1)) yield return p; foreach(var p in Mirror(2)) yield return p; foreach(var p in Go(P(8,22.6f))) yield return p; foreach(var p in Shine(P(8,29.5f,1.5f),() => s.bloomed[2],8)) yield return p; }
        if(s.AllBloomed) { foreach(var p in Go(P(6.6f,27.6f),.4f)) yield return p; for(float e=s.clock+4;s.clock<e && s.glassBook<1;) yield return default; foreach(var p in Grab(4)) yield return p; }
    }
    IEnumerable<Pad> Mirror(int i)
    {
        var m=s.map.mirrors[i]; if(Math.Abs(s.mirrorGoal[i]-m.yaw)<1) yield break; foreach(var p in Go(P(m.x+(i==0?-1.2f:1.15f),m.z-.4f),.35f)) yield return p;
        for(float e=s.clock+40;s.clock<e && Math.Abs(s.mirrorGoal[i]-m.yaw)>1 && s.scold<=0;)
        {
            bool calm=true; foreach(var l in s.ears) if(l.room==Hall.Glass && l.alert>35) calm=false; bool ready=Face(P(m.x,m.z,1.3f)) && s.aimed==LibrarySim.Aimed.Mirror && Math.Abs(s.mirrorGoal[i]-s.mirrorYaw[i])<.5f && calm;
            yield return new Pad{Use=ready && m.yaw>s.mirrorGoal[i],Back=ready && m.yaw<s.mirrorGoal[i]}; if(ready) { yield return default; foreach(var p in Think(1)) yield return p; }
        }
    }
    IEnumerable<Pad> Vault()
    {
        float y=s.map.deep;
        if(!s.gateOpen)
        {
            foreach(var p in Go(P(0,-8.0f,y),.4f)) yield return p; foreach(var p in Think(5)) yield return p; foreach(var p in Go(P(.6f,-8.6f,y),.4f)) yield return p;
            // 先把書蟲引到左邊牆角，再回頭照鎖。
            foreach(var p in Shine(P(-8.6f,-10.6f,y+.05f),() => { foreach(var e in s.ears) if(e.room==Hall.Vault && e.kind==EarKind.Worm && e.pos.X>-5.5f) return false; return true; },16)) yield return p;
            foreach(var p in Shine(P(s.map.lamp.x,s.map.lamp.z,y+s.map.lamp.y),() => s.gateOpen || s.lockCovered,6)) yield return p; foreach(var p in Think(3)) yield return p; yield break;
        }
        for(float e=s.clock+90;s.clock<e && s.carrying<0;)
        {
            if(s.scold>0) yield break; var front=s.DenFront(s.den,s.prank==Prank.Dizzy?2.1f:4.6f); front=new V(Math.Clamp(front.X,-8.6f,8.6f),y,Math.Clamp(front.Z,-25.6f,-13.2f));
            if(s.prank==Prank.Dizzy && Flat(s.pos,front)<.6f) { foreach(var p in Grab(5)) yield return p; continue; }
            if(s.prank==Prank.Fleeing) { Face(s.dawnPos); yield return default; continue; }
            if(Flat(s.pos,front)<.8f || Flat(s.pos,s.dawnPos)<6 && s.prank==Prank.Peeking) { bool on=Face(s.dawnPos,4) && s.prank==Prank.Peeking; yield return new Pad{Focus=on}; continue; }
            foreach(var p in Go(front,.5f,null,.4f)) yield return p;
        }
    }
}
}
