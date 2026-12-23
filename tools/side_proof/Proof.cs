// Proves level 16 with the same rules the game runs.
// dotnet run -c Release --project tools/side_proof -- search 1.0 1.1 | pilot 40 | fuzz 40 | path 1 0
//   search [c.m ...]  every section: solvable with both views, not with 3D alone, no standing place without a way on
//   pilot  [seeds]    the automatic player walks every chapter as an expert, an average player and a beginner: times and restarts
//   fuzz   [seeds]    random play never ends inside something, never stands on nothing, and an expert can still finish from there
//   path c            the expert's own log of one chapter
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.Json; using System.Threading.Tasks; using MingChuan.Level16_Side;

static class Proof
{
    static FoldBook book; static bool ok=true; static readonly object gate=new();
    static void Check(bool c,string what){ lock(gate){ Console.WriteLine((c?"pass ":"FAIL ")+what); ok&=c; } }
    /// the layout the game loads, found from wherever this is started
    static string Layout(){ for(var d=new DirectoryInfo(AppContext.BaseDirectory);d!=null;d=d.Parent){ var f=System.IO.Path.Combine(d.FullName,"Starter/Assets/LibraryHall/Resources/SideLayout.json"); if(File.Exists(f)) return f; } throw new FileNotFoundException("SideLayout.json"); }
    static int Main(string[] a)
    {
        book=JsonSerializer.Deserialize<FoldBook>(File.ReadAllText(Layout()),new JsonSerializerOptions{IncludeFields=true}); foreach(var c in book.chapters) c.Tidy();
        var clock=System.Diagnostics.Stopwatch.StartNew(); string m=a.Length>0?a[0]:"search";
        if(m=="search") Search(a.Skip(1).ToHashSet()); else if(m=="pilot") Pilots(a.Length>1?int.Parse(a[1]):40); else if(m=="path") Path(int.Parse(a[1]),a.Length>2?double.Parse(a[2]):0,a.Length>3?int.Parse(a[3]):1); else Fuzz(a.Length>1?int.Parse(a[1]):64);
        Console.WriteLine($"PROOF {m} {ok} in {clock.Elapsed.TotalSeconds:F0} s"); return ok?0:1;
    }

    // ---------------------------------------------------------------- the automatic player
    static (float time,int falls,bool done,string log) Play(int c,double skill,int seed,bool log=false,float limit=900)
    {
        var t=new FoldTrip(book.chapters[c]); t.Stand(0); var p=new FoldPilot(t,c,skill,seed); float clock=0, freeze=0; int falls=0; string text="", now=""; bool goal=false;
        while(clock<limit && !goal)
        {
            clock+=FoldWorld.Tick; if(freeze>0){ freeze-=FoldWorld.Tick; continue; }
            var k=p.Think(FoldWorld.Tick); if(log && p.Now!=now){ now=p.Now; text+=$"\n{clock:F1} m{t.mark} ({t.body.X:F1},{t.body.y:F1},{t.body.Z:F1}) {(t.body.flat?"2D":"3D")} {now}"; }
            t.notes.Clear(); if(k.flip || k.side) { var r=t.Flip(k.side); if(r is FoldReply.Folded or FoldReply.Opened) freeze=.42f; else if(log) text+=" ["+r+(t.body.blocker>=0?" "+t.body.world.blocks[t.body.blocker].name:"")+"]"; }
            t.Step(k.mx,k.mz,k.jump,k.hold); foreach(var (n,i) in t.notes) { if(n==FoldNote.Goal) goal=true; if(log && n is not (FoldNote.Jump or FoldNote.Land or FoldNote.Bump or FoldNote.Star)) text+=$" <{n}{i}>"; }
            if(t.over && !goal) { falls++; t.over=false; t.Stand(t.mark); p.Again(); freeze=.45f; }
        }
        return (clock,falls,goal,text+$"\nstars {t.stars}/{t.plan.stars.Length} cranes {t.cranes}");
    }
    static void Path(int c,double skill,int seed){ var r=Play(c,skill,seed,true,skill>0?600:75); Console.WriteLine((false?"":string.Join("\n",r.log.Split((char)10).Take(r.done?60:400)))+$"\n{r.time:F0}s falls {r.falls} done {r.done}"); ok=r.done; }
    static void Pilots(int seeds)
    {
        double[] all=new double[3]; int k=0;
        foreach(var (name,skill) in new[]{("expert",0.0),("average",1.0),("beginner",2.2)})
        {
            for(int c=0;c<book.chapters.Length;c++){ int n=skill==0?1:seeds; var r=new (float time,int falls,bool done,string log)[n]; Parallel.For(0,n,i=>r[i]=Play(c,skill,i+1)); var s=r.OrderBy(x=>x.time).ToArray(); all[k]+=s[n/2].time; Check(r.All(x=>x.done),$"{name,-8} chapter {c+1} {book.chapters[c].title}: median {s[n/2].time:F0} s, slowest {s[^1].time:F0} s, restarts average {r.Average(x=>x.falls):F1} most {r.Max(x=>x.falls)}, unfinished {r.Count(x=>!x.done)}"); }
            Console.WriteLine($"     {name}: {all[k]:F0} s for the five chapters (medians), without the title, page turns and the closing scene"); k++;
        }
    }

    // ---------------------------------------------------------------- exhaustive search of the standing places
    static readonly (float,float)[] Dir8={(1,0),(.707f,.707f),(.707f,-.707f),(0,1),(0,-1),(-1,0),(-.707f,.707f),(-.707f,-.707f)};
    /// sections that are meant to be walked in one view
    static readonly HashSet<string> Plain=new(){"3.1","3.5"};
    /// what must already have happened for the player to stand at this flag
    static void Past(FoldTrip t,int m){ if(t.plan.title=="公寓剖面" && m>=3) t.world.now.step[t.world.Gear("lock")]=1; if(t.plan.title=="屋頂與高架" && m>=2) { t.world.now.step[t.world.Gear("idol")]=1; for(int i=0;i<4;i++) t.body.Step(0,0,false,false); } if(t.plan.title=="紙板街" && m>=3){ t.key=true; t.door=1; t.world.open=true; } }
    static void Search(HashSet<string> only)
    {
        foreach(var c in book.chapters) for(int i=0;i<c.flags.Length;i++) { var f=c.flags[i]; if(f.near<=0) continue; foreach(var b in c.blocks) if(b.look=="lock") Check(b.x1<=f.x-f.near || b.x0>=f.x+f.near,$"flag {f.name} cannot be touched through {b.name}"); }
        var jobs=new List<(int c,int m)>(); for(int c=0;c<book.chapters.Length;c++) for(int m=0;m<book.chapters[c].flags.Length;m++) if(only.Count==0 || only.Contains($"{c}.{m}")) jobs.Add((c,m));
        Parallel.ForEach(jobs,new ParallelOptions{MaxDegreeOfParallelism=6},j=>{ foreach(string mode in j.c==4 && j.m==3 || j.c==2 && j.m>=2?new[]{"both","3D"}:new[]{"both","3D","2D"}) Section(j.c,j.m,mode); });
    }
    static void Section(int c,int m,string mode)
    {
        var plan=book.chapters[c]; bool timed=c==0 && m==4, big=c==2 || c==4 && m==3; string tag=$"{c}.{m} {plan.title}・{plan.flags[m].name}"; float zs=timed?.7f:big?.8f:.4f, xs=big?.6f:.25f;
        var done=plan.gears.Select(g=>{ var s=plan.seals.FirstOrDefault(q=>q.gears.Contains(g.name)); return s==null?-1:Array.FindIndex(plan.gears,k=>k.name==s.opens); }).ToArray();   // pictures of an opened lock no longer matter
        long Id(FoldTrip t){ var b=t.body; long h=(b.flat?b.aside?2:1:0); h=h*70+b.owner+1; h=h*2000+(int)Math.Floor(b.x/xs)+500; h=h*200+(b.flat?0:(int)Math.Floor(b.z/zs)+100); for(int g=0;g<t.world.now.step.Length;g++) h=h*3+(done[g]>=0 && t.world.now.step[done[g]]==1?0:t.world.now.step[g]); h=h*2+(t.key?1:0); foreach(bool q in t.pulled) h=h*2+(q?1:0); return h*9+(timed?(int)Math.Floor(t.world.time%7f/.875f):0); }
        bool Won(FoldTrip t)=>t.mark>m || t.notes.Any(n=>n.note==FoldNote.Goal);
        var ids=new Dictionary<long,int>(); var nodes=new List<FoldTrip>(); var back=new List<List<int>>(); var goals=new List<int>(); float far=-99;
        var stars=new bool[plan.stars.Length]; var birds=new bool[plan.cranes.Length];   // everything anybody could pick up on the way
        void Add(FoldTrip t,int parent){ for(int i=0;i<stars.Length;i++) stars[i]|=t.got[i]; for(int i=0;i<birds.Length;i++) birds[i]|=t.found[i]; bool won=Won(t); long id=won?-1:Id(t); if(!ids.TryGetValue(id,out int n)){ n=nodes.Count; ids[id]=n; t.notes.Clear(); nodes.Add(t); back.Add(new()); if(won) goals.Add(n); far=Math.Max(far,t.body.X); } if(parent>=0) back[n].Add(parent); }
        var first=new FoldTrip(plan){calm=true}; first.Stand(m); Past(first,m); if(mode=="2D") first.Flip(); Add(first,-1); bool trouble=false;
        for(int seenTo=0;seenTo<nodes.Count && nodes.Count<900000;)
        {
            int lo=seenTo, end=nodes.Count; var found=new List<FoldTrip>[end-lo];
            Parallel.For(lo,end,n=>{ var bag=found[n-lo]=new(); var node=nodes[n]; if(goals.Contains(n)) return; var b0=node.body; var dirs=b0.flat?new[]{(1f,0f),(-1f,0f)}:Dir8;
                if(mode=="both"){ foreach(bool side in plan.side>0 && !b0.flat?new[]{false,true}:new[]{false}){ var t=new FoldTrip(node); if(t.Flip(side) is FoldReply.Folded or FoldReply.Opened){ if(t.body.grounded) bag.Add(t); else Fly(t,(0,0)); if(!t.body.grounded || node.body.owner>=0 && node.body.world.blocks[node.body.owner].look=="spring") foreach(var d in Dir8) { var u=new FoldTrip(node); u.Flip(side); if(!u.body.grounded) { Fly(u,d); foreach(float at in big?new[]{.6f}:new[]{.3f,.6f,.75f,.9f}) { var v=new FoldTrip(node); v.Flip(side); Fly(v,d,at); } } } } } }
                if(timed) Try((0,0),0,-1);
                foreach(var d in dirs) for(int j=0;j<3;j++) { Try(d,j,-1); if(j==0 && !Edge(b0,d)) continue; if(mode=="both") for(float at=.06f;at<.95f;at+=big?.29f:.13f) Try(d,j,at); if(j>0 && !big) foreach(float c0 in new[]{.2f,.4f,.6f}) Try(d,j,-1,c0); }
                void Fly(FoldTrip t,(float,float) d,float flipAt=-1){ float s=0; while(s<3 && !t.body.grounded && !t.over){ t.Step(d.Item1,d.Item2,false,false); s+=FoldWorld.Tick; if(flipAt>=0 && s>=flipAt){ flipAt=-1; if(!t.body.grounded) t.Flip(); d=(1,0); } } Keep(t); }
                void Keep(FoldTrip t){ if(Won(t)) { bag.Add(t); return; } if(t.over || !t.body.grounded) return; if(!t.body.Free(t.body.x,t.body.y,t.body.z,t.body.flat)) { trouble=true; return; } bag.Add(t); }
                void Try((float,float) d,int jump,float flipAt,float stop=9)
                {
                    var t=new FoldTrip(node); var b=t.body; float s=0; bool air=false, flipped=false;
                    while(s<3){ var go=s>stop?(0f,0f):d; t.Step(go.Item1,go.Item2,jump>0 && s==0,jump==2 && s<.6f); s+=FoldWorld.Tick; if(t.over || t.mark>m) break; if(!b.grounded) air=true; else if(b.landed && air) break; else if(!air && s>(timed && d==(0,0)?.65f:big?.2f:.12f)) break; if(!flipped && flipAt>=0 && s>=flipAt && !b.grounded){ flipped=true; t.Flip(); } }
                    Keep(t);
                } });
            for(int n=lo;n<end;n++) foreach(var t in found[n-lo]) Add(t,n); seenTo=end;
        }
        var good=new bool[nodes.Count]; var q2=new Queue<int>(goals); foreach(int g in goals) good[g]=true; while(q2.Count>0) foreach(int p in back[q2.Dequeue()]) if(!good[p]){ good[p]=true; q2.Enqueue(p); }
        bool win=goals.Count>0; if(mode=="2D"){ Console.WriteLine($"info {tag} 2D alone: {(win?"solved":"no way")}, x {far:F1}"); return; }
        bool want=mode=="both" || Plain.Contains($"{c}.{m}"); Check(win==want && !trouble,$"{tag} {mode}: {(win?"solved":"no way")}, {nodes.Count} standing places, furthest x {far:F1}{(trouble?" INSIDE something":"")}");
        if(mode=="both") lock(gate) Console.WriteLine($"loot {c} stars {string.Join(",",Enumerable.Range(0,stars.Length).Where(i=>stars[i]))} cranes {string.Join(",",Enumerable.Range(0,birds.Length).Where(i=>birds[i]))}");
        if(mode=="both"){ var trap=Enumerable.Range(0,nodes.Count).Where(i=>!good[i]).ToList(); Check(trap.Count==0,$"{tag}: {trap.Count} standing places without a way on {string.Join("; ",trap.GroupBy(i=>(nodes[i].body.owner>=0?nodes[i].body.world.blocks[nodes[i].body.owner].name:"-")+(nodes[i].body.flat?" 2D":" 3D")).Select(g=>g.Key+" x"+g.Count()+" "+g.Min(i=>nodes[i].body.X).ToString("F1")+".."+g.Max(i=>nodes[i].body.X).ToString("F1")).Take(6))}"); }
    }
    /// is the edge of the ground close enough to walk off within one step
    static bool Edge(FoldBody b,(float,float) d){ for(float k=.2f;k<1.0f;k+=.2f) if(!b.Supported(b.x+d.Item1*k,b.y,b.z+d.Item2*k,b.flat)) return true; return false; }

    // ---------------------------------------------------------------- random play
    static void Fuzz(int seeds)
    {
        int[] sum=new int[8]; var lost=new List<string>();
        Parallel.For(0,seeds*book.chapters.Length,job=>{ int c=job%book.chapters.Length, seed=job; var plan=book.chapters[c]; var r=new Random(seed); var t=new FoldTrip(plan); void Go(){ int f=r.Next(plan.flags.Length); t.Stand(f); Past(t,f); } Go(); var b=t.body; int inside=0,f=0,no=0,floor=0,mis=0,fell=0; float mx=0,mz=0; bool hold=false; int turn=0;
            for(int k=0;k<120*60*5;k++){ if(turn--<=0){ turn=r.Next(4,70); mx=r.Next(5)<3?1:r.Next(-1,2); mz=r.Next(-1,2); hold=r.Next(3)>0; } bool press=r.Next(40)==0; if(press) hold=true; t.notes.Clear(); t.Step(mx,mz,press,hold);
                if(!t.over && r.Next(r.Next(30)==0?3:60)==0){ bool g=b.grounded, was=b.flat; var a=t.Flip(r.Next(3)==0); if(a==FoldReply.Blocked) no++; else if(a==FoldReply.NoFloor) floor++; else { f++; if(g && b.grounded && !b.Supported(b.x,b.y,b.z,b.flat)) mis++; } if(b.flat==was && a is FoldReply.Folded or FoldReply.Opened && b.flat==was) mis++; }
                if(!b.Free(b.x,b.y,b.z,b.flat)) inside++; if(float.IsNaN(b.x+b.y+b.z) || b.aside && !b.flat) mis++;
                if(t.over){ if(t.notes.Any(n=>n.note==FoldNote.Goal)) break; fell++; t.over=false; t.Stand(t.mark); } else if(k%4800==0) Go(); }
            // hand the mess to the expert: whatever was pushed, turned or opened, the chapter can still be finished
            bool done=t.over; string last=""; if(!done){ t.Stand(t.mark); var p=new FoldPilot(t,c,0,1); float clock=0, freeze=0; while(clock<240 && !done){ clock+=FoldWorld.Tick; if(freeze>0){ freeze-=FoldWorld.Tick; continue; } var k=p.Think(FoldWorld.Tick); last=p.Now; t.notes.Clear(); if((k.flip || k.side) && t.Flip(k.side) is FoldReply.Folded or FoldReply.Opened) freeze=.42f; t.Step(k.mx,k.mz,k.jump,k.hold); done=t.notes.Any(n=>n.note==FoldNote.Goal); if(t.over && !done){ t.over=false; t.Stand(t.mark); p.Again(); } } }
            lock(gate){ sum[0]+=f; sum[1]+=no; sum[2]+=floor; sum[3]+=fell; sum[4]+=inside; sum[5]+=mis; if(!done) lost.Add($"chapter {c+1} seed {seed} flag {t.mark} at ({t.body.X:F1},{t.body.y:F1},{t.body.Z:F1}) {(t.body.flat?t.body.aside?"side":"2D":"3D")} doing {last} gears {string.Join(",",t.world.now.step)}"); } });
        Check(sum[4]==0,$"random play, {seeds*book.chapters.Length} runs of up to 5 minutes: {sum[0]} folds, {sum[1]} refused, {sum[2]} refused over shadows, {sum[3]} falls, {sum[4]} moments inside a block"); Check(sum[5]==0,$"{sum[5]} folds took the floor away or lost the body"); Check(lost.Count==0,$"{lost.Count} runs could not be finished afterwards {string.Join(", ",lost.Take(8))}");
    }
}
