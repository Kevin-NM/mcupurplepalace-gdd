using System;
using System.Collections.Generic;
using UnityEngine;

namespace MingChuan.Level13_Moving
{
/// 一步：第幾件、轉成什麼角度、從哪一欄放下去、會停在哪幾格。
internal struct Step { internal int id; internal Quaternion turn; internal Vector3Int[] cells; internal Vector3Int origin; internal int into; }

/// 用同一套規則找解。提示與測試都用它，也用來證明每一題有解。
/// 先列出能把箱子裝完的擺法，再用 PackGrid 真的從上面一件一件放一次，確認有可行的順序。
internal sealed class PackSolver
{
    sealed class Spot { internal ulong mask, ban, near, front, tops; internal bool flat; internal int host=-1; internal Quaternion turn; internal Vector3Int[] cells; }
    readonly PackGrid start;
    readonly PackBox box;
    readonly int[] left;
    readonly List<Spot>[][] byLow;
    readonly int[] least;                       // 每件最少佔幾格
    readonly int n, first, arrived;
    readonly ulong full, blocked;
    readonly List<int> press;                   // 已經在箱裡、打算接著壓扁的軟東西
    readonly System.Diagnostics.Stopwatch clock=new();
    double limit;
    internal long nodes, covers;
    internal bool timedOut;
    internal int count;
    List<Step> answer;
    int want=1;
    internal Func<List<Step>,bool> accept;      // 測試用：多加一個條件

    /// 24 種方向，同一形狀只留一個（有開口的要分得出哪一面朝上，所以開口朝上的另外算一種）。
    internal static List<Quaternion> Turns(Thing t,bool yawOnly,Quaternion from)
    {
        var o=new List<Quaternion>(); var seen=new HashSet<string>();
        for(int a=0;a<(yawOnly?1:6);a++) for(int b=0;b<4;b++)
        {
            var tip=a switch{0=>Quaternion.identity,1=>Quaternion.Euler(90,0,0),2=>Quaternion.Euler(180,0,0),3=>Quaternion.Euler(270,0,0),4=>Quaternion.Euler(0,0,90),_=>Quaternion.Euler(0,0,270)};
            var q=Quaternion.Euler(0,90*b,0)*tip*from;
            var s=PackGrid.Turn(t.cells,q); Array.Sort(s,(p,r)=>p.x!=r.x?p.x-r.x:p.y!=r.y?p.y-r.y:p.z-r.z);
            if(seen.Add(string.Join("|",s)+(t.pocket.HasValue && PackGrid.Upright(q)?"^":""))) o.Add(q);
        }
        return o;
    }

    static int Low(ulong m) { int i=0; while((m&1)==0) { m>>=1; i++; } return i; }
    static int Bits(ulong m) { int i=0; while(m!=0) { m&=m-1; i++; } return i; }
    ulong Bit(Vector3Int c) => 1UL<<(c.y*box.w*box.d+c.z*box.w+c.x);

    /// arrivedCount：一件件送來的那一箱，現在到了幾件；其他箱給 -1。skip：送人的那一件。
    internal PackSolver(PackBox b,PackGrid now,int prefer=-1,bool yawOnly=false,int skip=-1,int arrivedCount=-1,List<int> squash=null)
    {
        press=squash??new List<int>();
        box=b; start=new PackGrid(now); first=prefer; n=b.w*b.h*b.d; full=n==64?~0UL:(1UL<<n)-1; arrived=arrivedCount;
        var l=new List<int>(); for(int i=0;i<b.things.Length;i++) if(start.placed[i]==null && i!=skip) l.Add(i);
        left=l.ToArray(); byLow=new List<Spot>[b.things.Length][]; least=new int[b.things.Length];
        bool soften=(now.off&Off.Soft)==0, nest=(now.off&Off.Nest)==0;
        for(int x=0;x<b.w;x++) for(int y=0;y<b.h;y++) for(int z=0;z<b.d;z++)
        {
            var c=new Vector3Int(x,y,z); int u=start.At(c);
            if(u==PackGrid.FogCell || Crushed(c)) continue;    // 紫霧會被趕走，格子算空的
            if(u!=0 || start.CatAir(c)) blocked|=Bit(c);
            else if(y>0) { int v=start.At(c+Vector3Int.down); if(v>0 && b.things[v-1].fragile && (now.off&Off.Fragile)==0) blocked|=Bit(c); }
        }
        foreach(int i in left)
        {
            var t=b.things[i]; byLow[i]=new List<Spot>[n]; for(int k=0;k<n;k++) byLow[i][k]=new List<Spot>();
            least[i]=t.cells.Length; var from=yawOnly?t.pose:Quaternion.identity;
            if(t.stuff && nest) least[i]=0;
            foreach(var q in Turns(t,yawOnly || t.upright,from))
            {
                var s=PackGrid.Turn(t.cells,q); var z=PackGrid.Size(s);
                for(int thin=0;thin<(t.soft && soften && z.y==2?2:1);thin++)
                {
                    var shape=thin==0?s:Array.FindAll(s,c=>c.y==0); int high=thin==0?z.y:1; if(thin==1) least[i]=Math.Min(least[i],shape.Length);
                    for(int x=0;x+z.x<=b.w;x++) for(int y=0;y+high<=b.h;y++) for(int w=0;w+z.z<=b.d;w++)
                    {
                        if(thin==1 && y+2>b.h) continue;   // 放下去的時候還是蓬的
                        var p=new Spot{turn=q,flat=thin==1,cells=new Vector3Int[shape.Length]}; bool bad=false;
                        for(int k=0;k<shape.Length;k++) { p.cells[k]=shape[k]+new Vector3Int(x,y,w); p.mask|=Bit(p.cells[k]); }
                        if((p.mask&blocked)!=0) continue;
                        foreach(var c in p.cells)
                        {
                            var up=c+Vector3Int.up; bool open=c.y+1<b.h && (p.mask&Bit(up))==0;
                            if(open) p.tops|=Bit(up);
                            if(t.fragile && open && (now.off&Off.Fragile)==0) p.ban|=Bit(up);
                            for(int a=c.y+1;a<b.h;a++) { int v=start.At(new Vector3Int(c.x,a,c.z)); bad|=v!=0 && v!=PackGrid.FogCell && !Crushed(new Vector3Int(c.x,a,c.z)); }   // 頭上已經有東西，直直放是放不進去的
                            if(t.heat!=0 && (now.off&Off.Heat)==0) foreach(var d in Six) { var e=c+d; if(!start.Inside(e)) continue; p.near|=Bit(e); int v=start.At(e)-1; bad|=v>=0 && b.things[v].heat==-t.heat; }
                            if(t.stop>0 && (now.off&Off.Late)==0)
                            {
                                for(int a=0;a<c.z;a++) { var e=new Vector3Int(c.x,c.y,a); p.front|=Bit(e); int v=start.At(e)-1; bad|=v>=0 && b.things[v].stop>t.stop; }
                                for(int a=c.z+1;a<b.d;a++) { int v=start.At(new Vector3Int(c.x,c.y,a))-1; bad|=v>=0 && b.things[v].stop>0 && b.things[v].stop<t.stop; }
                                for(int a=c.y+1;a<b.h;a++) p.front|=Bit(new Vector3Int(c.x,a,c.z));
                                for(int a=0;a<c.y;a++) { int v=start.At(new Vector3Int(c.x,a,c.z))-1; bad|=v>=0 && b.things[v].stop>0 && b.things[v].stop<t.stop; }
                            }
                        }
                        if(!bad) byLow[i][Low(p.mask)].Add(p);
                    }
                }
            }
        }
    }
    /// 打算壓扁的軟東西的上面那一格。
    bool Crushed(Vector3Int c) { int u=start.At(c)-1; return u>=0 && press.Contains(u) && c.y>0 && start.At(c+Vector3Int.down)==u+1; }

    /// 遊戲用的入口：先照現在的樣子找，再試著把箱裡蓬著的軟東西壓扁。
    internal static List<Step> Find(PackBox b,PackGrid now,int prefer,int skip,int arrived,double seconds)
    {
        var soft=new List<int>(); for(int i=0;i<b.things.Length;i++) if(b.things[i].soft && now.placed[i]!=null && !now.pressed[i] && PackGrid.Size(Low(now.placed[i])).y==2) soft.Add(i);
        for(int k=0;k<1<<soft.Count;k++)
        {
            var l=new List<int>(); for(int i=0;i<soft.Count;i++) if((k>>i&1)!=0) l.Add(soft[i]);
            var s=new PackSolver(b,now,prefer,false,skip,arrived,l).Solve(seconds/(1<<soft.Count)); if(s!=null) return s;
        }
        return null;
    }
    static Vector3Int[] Low(Vector3Int[] c) { var low=new Vector3Int(99,99,99); foreach(var p in c) low=Vector3Int.Min(low,p); return Array.ConvertAll(c,p => p-low); }

    static readonly Vector3Int[] Six={new(1,0,0),new(-1,0,0),new(0,1,0),new(0,-1,0),new(0,0,1),new(0,0,-1)};

    /// 回傳依放下順序排好的步驟；沒有解或超時回傳 null（timedOut 分辨）。
    internal List<Step> Solve(double seconds=3) { want=1; Run(seconds); return answer; }
    internal int Count(int atMost,double seconds) { want=atMost; Run(seconds); return count; }

    void Run(double seconds)
    {
        limit=seconds; clock.Restart(); nodes=covers=0; count=0; answer=null; timedOut=false;
        int rest=0, need=0; foreach(int i in left) { rest|=1<<i; need+=least[i]; }
        Stuff(0,rest,need,new List<(int,Spot)>());
    }

    /// 先決定每個小東西要塞進誰，還是自己佔一格。
    void Stuff(int k,int rest,int need,List<(int id,Spot spot)> path)
    {
        if(timedOut || count>=want) return;
        if(k==left.Length) { if(Bits(full&~blocked)>=need) Go(blocked,0,rest,need,path); return; }
        int i=left[k]; if(!box.things[i].stuff || least[i]>0) { Stuff(k+1,rest,need,path); return; }
        for(int h=0;h<box.things.Length;h++)
        {
            if(!box.things[h].pocket.HasValue || start.Guest(h)>=0 || path.Exists(p=>p.spot.host==h)) continue;
            if(start.placed[h]==null && (rest>>h&1)==0) continue;
            path.Add((i,new Spot{host=h,cells=Array.Empty<Vector3Int>(),turn=box.things[i].pose})); Stuff(k+1,rest&~(1<<i),need,path); path.RemoveAt(path.Count-1);
        }
        least[i]=1; Stuff(k+1,rest,need+1,path); least[i]=0;
    }

    void Go(ulong used,ulong ban,int rest,int need,List<(int id,Spot spot)> path)
    {
        if(timedOut || count>=want) return;
        if((++nodes&1023)==0 && clock.Elapsed.TotalSeconds>limit) { timedOut=true; return; }
        if(rest==0) { Leaf(path); return; }
        ulong free=~used&full;
        if(free==0) return;
        int low=Low(free), open=Bits(free); ulong covered=0;
        foreach(var p in path) covered|=p.spot.mask;
        foreach(int i in left)
        {
            if((rest>>i&1)==0) continue;
            foreach(var p in byLow[i][low])
            {
                if((p.mask&used)!=0 || (p.mask&ban)!=0 || (p.ban&covered)!=0 || Clash(i,p,path)) continue;
                int more=need-least[i]; if(open-p.cells.Length<more) continue;
                path.Add((i,p)); Go(used|p.mask,ban|p.ban,rest&~(1<<i),more,path); path.RemoveAt(path.Count-1);
                if(timedOut || count>=want) return;
            }
        }
        if(open-1>=need) Go(used|1UL<<low,ban,rest,need,path);
    }

    bool Clash(int i,Spot p,List<(int id,Spot spot)> path)
    {
        var t=box.things[i]; if(t.heat==0 && t.stop==0) return false;
        foreach(var (j,q) in path)
        {
            var o=box.things[j];
            if(t.heat!=0 && o.heat==-t.heat && (p.near&q.mask)!=0) return true;
            if(t.stop>0 && o.stop>t.stop && (p.front&q.mask)!=0 || o.stop>0 && o.stop<t.stop && (q.front&p.mask)!=0) return true;
        }
        return false;
    }

    void Leaf(List<(int id,Spot spot)> path)
    {
        foreach(var (id,s) in path) if(s.flat)
        {
            bool heavy=false; foreach(var (j,q) in path) heavy|=box.things[j].heavy && (q.mask&s.tops)!=0;
            if(!heavy) return;
        }
        foreach(int id in press)
        {
            bool heavy=false; foreach(var c in start.placed[id]) if(Crushed(c)) foreach(var (j,q) in path) heavy|=box.things[j].heavy && (q.mask&Bit(c))!=0;
            if(!heavy) return;
        }
        covers++;
        if((covers&15)==0 && clock.Elapsed.TotalSeconds>limit) { timedOut=true; return; }
        var steps=Order(path); if(steps==null || accept!=null && !accept(steps)) return;
        count++; answer??=steps;
    }

    /// 真的照規則放一次：每一步都要剛好停在該停的位置，紫霧也要全部趕走。
    List<Step> Order(List<(int id,Spot spot)> path)
    {
        var o=new List<Step>(); int tries=0;
        return Next(new PackGrid(start),path,0,o,new HashSet<string>(),ref tries,arrived)?o:null;
    }

    bool Next(PackGrid g,List<(int id,Spot spot)> path,int done,List<Step> o,HashSet<string> dead,ref int tries,int here)
    {
        if(done==(1<<path.Count)-1)
        {
            if(g.fog.Count>0 || !g.Level(box)) return false;
            foreach(var (id,s) in path) if(s.flat!=g.pressed[id]) return false;
            foreach(int id in press) if(!g.pressed[id]) return false;
            return true;
        }
        if(++tries>900) return false;
        if(here>=0) here=Math.Max(here,Here(box,g));
        string key=g.Key(); if(dead.Contains(key)) return false;
        for(int pass=0;pass<2;pass++) for(int k=0;k<path.Count;k++)
        {
            if((done>>k&1)!=0) continue; var (id,s)=path[k];
            if((id==first)!=(pass==0) || here>=0 && id>=here) continue;
            Drop r;
            if(s.host>=0) { if(g.placed[s.host]==null) continue; r=Into(g,id,s); if(r.into!=s.host) continue; }
            else
            {
                var low=new Vector3Int(99,99,99); foreach(var c in s.cells) low=Vector3Int.Min(low,c);
                r=g.Try(id,s.turn,low.x,low.z); if(!r.Ok || r.into>=0 || r.origin!=low) continue;
            }
            var h=new PackGrid(g); h.Place(id,s.turn,r);
            o.Add(new Step{id=id,turn=s.turn,cells=r.cells,origin=r.origin,into=r.into});
            if(Next(h,path,done|1<<k,o,dead,ref tries,here)) return true;
            o.RemoveAt(o.Count-1);
        }
        dead.Add(key); return false;
    }

    static Drop Into(PackGrid g,int id,Spot s)
    {
        foreach(var c in g.placed[s.host]) { var r=g.Try(id,s.turn,c.x,c.z); if(r.Ok && r.into==s.host) return r; }
        return new Drop{into=-1};
    }

    /// 一件件送來的箱子：身邊永遠留著 Window 件還沒裝的，後面的才會滑下來。
    internal const int Window=3;
    internal static int Here(PackBox b,PackGrid g)
    {
        int waiting=0; for(int i=0;i<b.things.Length;i++) { if(g.placed[i]==null) waiting++; if(waiting==Window) return i+1; }
        return b.things.Length;
    }
}

/// H 的提示：下一件放哪裡、要先拿出哪一件，或是該先決定送走哪一件。
internal sealed class Clue
{
    internal Step? step; internal int remove=-1; internal bool give;

    /// order 是現在箱子裡的家當，依放進去的先後。照著提示一直做一定會裝完：裝不完就一件件拿出來，拿到有解為止。
    internal static Clue Think(PackBox b,PackGrid g,int held,int given,int arrived,List<int> order,double seconds=2.5)
    {
        if(b.Gives && given<0) return new Clue{give=true};
        var s=PackSolver.Find(b,g,held,given,arrived,seconds);
        if(s!=null) return s.Count>0?new Clue{step=s[0]}:Undo(g,order);     // 都裝了卻還沒完成（紫霧還在、兩邊不平）又沒有步驟，不會發生
        double each=seconds*.6/Math.Max(1,order.Count);
        for(int k=order.Count-1;k>=0;k--)
        {
            int i=order[k]; if(g.placed[i]==null || g.Above(i)>=0) continue;
            var t=new PackGrid(g); t.Lift(i); if(PackSolver.Find(b,t,-1,given,arrived,each)!=null) return new Clue{remove=i};
        }
        return Undo(g,order);
    }
    static Clue Undo(PackGrid g,List<int> order)
    {
        for(int k=order.Count-1;k>=0;k--) if(g.placed[order[k]]!=null && g.Above(order[k])<0) return new Clue{remove=order[k]};
        return new Clue();
    }
}
}
