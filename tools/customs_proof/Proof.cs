// Level 07 rule proof, no Unity needed: every traveller has exactly the one flaw the plan asked for, and three kinds of player get through the whole day.
//   dotnet run -c Release --project tools/customs_proof -- all | cases | table 200 | habits | fuzz 400 | album | fps
using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks;
using MingChuan.Level07_Language;
static class Proof
{
    static int bad; static readonly object gate=new();
    static void Check(bool ok,string what) { if(!ok) lock(gate) { bad++; if(bad<20) Console.WriteLine("FAIL "+what); } }

    static void Cases(int n)
    {
        var counts=new Dictionary<string,int>();
        for(int month=1;month<=12;month++) for(int shift=0;shift<4;shift++)
        {
            var r=new Random(month*100+shift); var w=CustomsPlan.World(shift,month); bool dark=false;
            foreach(var s in CustomsPlan.Shift(shift))
            {
                if(s.kind==Kind.Dark) dark=true; if(s.kind==Kind.Light) dark=false; if(s.kind!=Kind.Serve) continue;
                for(int k=0;k<n;k++)
                {
                    var g=CustomsPlan.Make(r,s,shift,w,k%2); var f=g.Inspect(w);
                    Check(f.Count<=1,$"shift {shift} {s.flaw} has {string.Join(",",f)}");
                    var got=f.Count==0?Flaw.None:f[0];
                    Check(s.pick!=null?s.pick.Contains(got):got==s.flaw,$"shift {shift} wanted {s.flaw} got {got}");
                    if(got==Flaw.Shadow) Check(dark,"shadow outside the blackout");
                    if(got!=Flaw.None) { Check(Enum.GetValues(typeof(Proof_)).Cast<Proof_>().Any(p=>Guest.Shows(got,(MingChuan.Level07_Language.Proof)(int)p)),"no place to stamp"); Check(g.Reason(got,w).Length>0,"no reason"); }
                    Check(g.hello.Length<=34,$"line too long {g.hello.Length}: {g.hello}"); Check((g.thanks+"").Length<=24 && g.sorry.Length<=24,"answer too long "+g.thanks+g.sorry);
                    Check(g.via!=g.target,"via is the destination");
                    // the same papers judged by the other days' rules must sometimes give another answer
                    for(int o=0;o<4;o++) if(o!=shift && g.Inspect(CustomsPlan.World(o,month)).Count>0!=(f.Count>0)) { counts.TryGetValue("other answer on another shift",out int c); counts["other answer on another shift"]=c+1; break; }
                    { counts.TryGetValue(got.ToString(),out int c); counts[got.ToString()]=c+1; }
                }
            }
            for(int k=0;k<n;k++) for(int round=0;round<3;round++) { var g=CustomsPlan.King(r,round,month,out var kw); Check(g.Inspect(kw).Count==1,$"king {round} {string.Join(",",g.Inspect(kw))}"); Check(g.hello.Length<=34,$"king line {g.hello.Length}"); var (clue,stops)=CustomsPlan.Hide(r,round,month); Check(clue.Length<=34,"clue "+clue.Length);
                if(round==1) Check(Enumerable.Range(0,8).Count(i=>Atlas.nations[i].latitude<0 && World.Day(i)==World.Day(stops[0]))==1,"riddle has two answers"); }
            for(int k=0;k<n;k++) { var (photo,line,fake)=CustomsPlan.Group(r); Check(fake.Count(x=>x)==2,"fakes"); for(int i=0;i<line.Length;i++) Check(photo.Any(p=>p.Same(line[i]))!=fake[i],"line-up cannot be told apart"); foreach(var p in photo) Check(line.Count(l=>l.Same(p))==1,"member missing"); }
            for(int k=0;k<n;k++) { var sim=new CustomsSim(k,month); sim.Open(0); while(sim.Now?.kind!=Kind.Swap) sim.Next(); for(int b=0;b<3;b++) Check(sim.trio.Count(t=>t.look.Same(sim.trio[sim.books[b]].photo))==1,"two owners for a passport"); }
        }
        for(int i=0;i<8;i++) Check(Math.Abs(Math.Cos((Atlas.nations[i].longitude-World.Sun)*Math.PI/180))>Math.Cos(75*Math.PI/180),"landmark on the edge of night "+i);
        Console.WriteLine("cases "+string.Join("  ",counts.Select(c=>c.Key+" "+c.Value)));
    }
    enum Proof_ { Ticket=1,Photo,Date,Tag,Form,Bag,Hour,Cert,Animal,Person }

    /// look: seconds to compare one pair of papers, slip: chance to misread one, first: chance the first time, globe: seconds per landmark
    sealed record Skill(string name,double look,double slip,double first,double globe,double aim);
    static readonly Skill[] skills={ new("熟手",.55,.004,.01,1.7,.6), new("一般",1.15,.02,.12,3.2,1.0), new("新手",2.1,.05,.30,5.5,1.5) };
    // seconds the game spends on walking in, papers unfolding, stamping, goodbyes (measured in the game)
    internal const double Enter=2.6, Leave=3.4, Caught=3.1, Title=7.0, Sum=4.0;

    sealed class Run { public double time; public int restarts, hearts, album; public bool ok; public double[] shift=new double[5]; public int[] again=new int[5]; }
    static Run Play(int seed,Skill k,int from=0)
    {
        var r=new Random(seed*7919+13); var sim=new CustomsSim(seed,1+seed%12); var run=new Run(); var known=new HashSet<Flaw>();
        bool Slip(double p) => r.NextDouble()<p; double Pace() => .75+.5*r.NextDouble();
        for(int shift=from;shift<5;shift++)
        {
            double begin=run.time; sim.Open(shift); run.time+=Title; int guard=0;
            while(true)
            {
                if(++guard>400) { run.ok=false; return run; }
                if(sim.lost) { run.hearts+=3; run.restarts++; run.again[shift]++; run.time+=4; sim.Open(shift); run.time+=2; continue; }
                var s=sim.Next(); if(s==null) break; int had=sim.lives;
                switch(s.kind)
                {
                    case Kind.Serve: case Kind.Papers: { run.time+=Enter; bool over=false; int tries=0;
                        while(!over && !sim.lost)
                        {
                            var g=sim.guest; var f=g.Inspect(sim.world); int pairs=2+(g.tag>=0?1:0)+(g.hour>0?1:0)+(g.pet>=0?1:0)+(g.items!=null?g.listed!=null?3:1:0)+(sim.world.rule==Rule.Closed?1:0)+(sim.world.season?1:0); if(sim.dark) pairs+=2;
                            double think=pairs*k.look*Pace(); var got=f.Count>0?f[0]:Flaw.None; double miss=known.Contains(got)?k.slip*(1+pairs*.25):k.first; if(sim.world.rule==Rule.NoDate && g.expires<0) miss+=k.first*.5; bool wrong=Slip(tries>0?miss*.35:miss); known.Add(got); tries++;
                            if(s.tip!=null && tries==1) think+=k.look*1.2;
                            run.time+=think; if(sim.Wait((float)think)) { run.time+=2.5; break; }
                            if(got==Flaw.None!=wrong || s.kind==Kind.Papers && wrong && Slip(.3))     // believes it is fine
                            {
                                var stops=g.via>=0?new[]{g.via,g.target}:new[]{g.target}; double t=stops.Length*k.globe*Pace()+k.aim; bool astray=Slip(k.slip*.6); foreach(int n in stops) sim.Pick(astray?(n+3)%8:n); run.time+=t; if(sim.Wait((float)t)) { run.time+=2.5; break; }
                                var a=sim.Green(MingChuan.Level07_Language.Proof.Passport); if(a is Answer.Approved or Answer.Fooled) { over=true; run.time+=Leave; } else run.time+=1.8;
                            }
                            else
                            {
                                run.time+=k.aim; MingChuan.Level07_Language.Proof on; if(wrong || got==Flaw.None) on=(MingChuan.Level07_Language.Proof)r.Next(1,4); else on=Enumerable.Range(1,10).Select(i=>(MingChuan.Level07_Language.Proof)i).First(p=>Guest.Shows(got,p));
                                var a=sim.Red(on); if(a==Answer.Caught) { over=true; run.time+=Caught; } else run.time+=1.6;
                            }
                        } break; }
                    case Kind.Swap: run.time+=5; while(sim.book<3) { run.time+=(2*k.look+k.aim)*Pace()+.5; int who=sim.books[sim.book]; if(Slip(k.slip*2)) who=(who+1)%3; sim.Give(who); } run.time+=2.5; break;
                    case Kind.Luggage: run.time+=17; for(int i=0;i<CustomsSim.Suitcases;i++) { sim.Spring(); if(k.slip==0 || !Slip(k.slip*3+.02)) sim.Catch(); } break;
                    case Kind.Lineup: run.time+=5; while(sim.Fakes>0 && !sim.lost) { run.time+=(4*k.look+k.aim)*Pace(); int i=Array.FindIndex(sim.fake,x=>x); while(sim.marked[i]) i=Array.FindIndex(sim.fake,i+1,x=>x); if(Slip(k.slip*2)) i=Array.FindIndex(sim.fake,x=>!x); sim.Mark(i); run.time+=.8; } run.time+=3; break;
                    case Kind.Hunt: run.time+=3; while(sim.hits<CustomsSim.HuntHits && !sim.lost) { run.time+=2.1; if(k.slip>0 && Slip(.08+k.slip*4)) sim.Escape(); else sim.Swat(); } break;
                    case Kind.Chase: run.time+=3; while(sim.hideout!=null && !sim.lost) { var h=sim.hideout; run.time+=2*k.look*Pace(); bool astray=Slip(k.slip*2); foreach(int n in h) { sim.Pick(astray?(n+3)%8:n); run.time+=k.globe*Pace(); } sim.Guess(); run.time+=1.6; } break;
                    case Kind.Dark: case Kind.Light: run.time+=2.5; break;
                    case Kind.Crush: run.time+=9; break; case Kind.Win: run.time+=14; break;
                }
                run.hearts+=Math.Max(0,had-sim.lives);
            }
            if(shift<4) run.time+=Sum; run.shift[shift]=run.time-begin;
        }
        run.ok=sim.cleared; run.album=sim.Collected; return run;
    }

    static void Table(int n)
    {
        Console.WriteLine("玩家   打完     時間中位 (10%–90%)      重來  掉心  集郵   各班秒數");
        foreach(var k in skills)
        {
            var runs=new Run[n]; Parallel.For(0,n,i=>runs[i]=Play(i,k)); var t=runs.Select(x=>x.time).OrderBy(x=>x).ToArray(); string M(double s) => $"{(int)s/60}:{(int)s%60:00}";
            foreach(var x in runs) Check(x.ok,k.name+" did not finish");
            Console.WriteLine($"{k.name}  {runs.Count(x=>x.ok)}/{n}  {M(t[n/2])} ({M(t[n/10])}–{M(t[n*9/10])})  {runs.Average(x=>x.restarts):F2}  {runs.Average(x=>x.hearts):F1}  {runs.Average(x=>x.album):F1}/12  "+string.Join(" ",Enumerable.Range(0,5).Select(s=>$"{runs.Average(x=>x.shift[s]):F0}"))+"  各班重來 "+string.Join(" ",Enumerable.Range(0,5).Select(s=>$"{runs.Average(x=>x.again[s]):F2}")));
        }
        foreach(var k in skills) for(int s=0;s<5;s++) { int won=0; Parallel.For(0,n/4,i=>{ if(Play(i+5000,k,s).ok) System.Threading.Interlocked.Increment(ref won); }); Check(won==n/4,$"{k.name} from shift {s}: {won}/{n/4}"); }
    }

    static void Album(int n) { var perfect=new Skill("完美",.4,0,0,1.5,.5); int low=99; for(int i=0;i<n;i++) { var x=Play(i,perfect); Check(x.ok && x.hearts==0,"a perfect player lost a heart"); low=Math.Min(low,x.album); } Console.WriteLine($"perfect player collects at least {low}/12"); Check(low==12,"album cannot be filled in one day"); }

    /// players who follow one habit instead of looking
    static void Habits()
    {
        var names=new[]{"一律放行","一律蓋機票","一律蓋旅客","看運氣"};
        for(int h=0;h<4;h++)
        {
            var win=new int[4]; for(int shift=0;shift<4;shift++) for(int i=0;i<300;i++)
            {
                var r=new Random(i); var sim=new CustomsSim(i,12); sim.Open(shift); Slot s;
                while(!sim.lost && (s=sim.Next())!=null && sim.at<60)
                {
                    if(s.kind==Kind.Swap) while(sim.book<3) sim.Give(sim.books[sim.book]); if(s.kind==Kind.Lineup) for(int j=0;j<7;j++) if(sim.fake[j]) sim.Mark(j); if(s.kind!=Kind.Serve) continue;
                    for(int turn=0;turn<12 && !sim.lost;turn++) { bool green=h==0 || h==3 && r.Next(2)==0; Answer a; if(green) { if(sim.guest.via>=0) sim.Pick(sim.guest.via); sim.Pick(sim.guest.target); a=sim.Green(MingChuan.Level07_Language.Proof.Passport); } else a=sim.Red(h==1?MingChuan.Level07_Language.Proof.Ticket:h==2?MingChuan.Level07_Language.Proof.Person:(MingChuan.Level07_Language.Proof)r.Next(1,11)); if(a is Answer.Approved or Answer.Caught or Answer.Fooled) break; }
                }
                if(!sim.lost && sim.at>=sim.slots.Count) win[shift]++;
            }
            Console.WriteLine($"habit {names[h]}: 各班過關率 "+string.Join(" ",win.Select(x=>$"{x/3.0:F0}%"))); if(h<3) foreach(int x in win) Check(x==0,names[h]+" gets through a shift");
        }
    }

    static void Fuzz(int n)
    {
        long steps=0; Parallel.For(0,n,i=>
        {
            var r=new Random(i); var sim=new CustomsSim(i,1+i%12); sim.Open(r.Next(5)); sim.Next();
            for(int k=0;k<4000;k++)
            {
                switch(r.Next(12)) { case 0: sim.Pick(r.Next(8)); break; case 1: sim.Green((MingChuan.Level07_Language.Proof)r.Next(12)); break; case 2: sim.Red((MingChuan.Level07_Language.Proof)r.Next(12)); break; case 3: sim.Wait((float)r.NextDouble()); break;
                    case 4: if(sim.trio!=null) sim.Give(r.Next(3)); break; case 5: if(sim.line!=null && sim.Now?.kind==Kind.Lineup) sim.Mark(r.Next(7)); break; case 6: if(sim.Now?.kind==Kind.Hunt) { if(r.Next(2)==0) sim.Swat(); else sim.Escape(); } break; case 7: if(sim.Now?.kind==Kind.Chase) sim.Guess(); break;
                    case 8: if(r.Next(3)==0 && sim.Next()==null) sim.Open((sim.shift+1)%5); break; case 9: if(sim.lost) sim.Open(sim.shift); break; }
                Check(sim.lives>=0 && sim.lives<=3 && sim.slots.Count<4000,"state out of range"); System.Threading.Interlocked.Increment(ref steps);
            }
        });
        Console.WriteLine($"fuzz {n} days, {steps} random actions, no exception");
    }

    static void Fps() { foreach(int f in new[]{15,30,60,144}) { var sim=new CustomsSim(1,12); sim.Open(2); while(sim.Next().patience<=0) { } double t=0; float max=sim.patienceMax; while(!sim.Wait(1f/f)) t+=1.0/f; Console.WriteLine($"fps {f}: patience {max} ran out after {t:F2}s"); Check(Math.Abs(t-max)<.12,"patience depends on the frame rate"); } }

    static int Main(string[] a)
    {
        string m=a.Length>0?a[0]:"all"; int n=a.Length>1?int.Parse(a[1]):0; var clock=System.Diagnostics.Stopwatch.StartNew();
        if(m is "all" or "cases") Cases(n>0?n:300); if(m is "all" or "table") Table(n>0?n:400); if(m is "all" or "album") Album(n>0?n:200); if(m is "all" or "habits") Habits(); if(m is "all" or "fuzz") Fuzz(n>0?n:400); if(m is "all" or "fps") Fps();
        Console.WriteLine($"{(bad==0?"ALL GOOD":"FAILURES "+bad)} in {clock.Elapsed.TotalSeconds:F1}s"); return bad==0?0:1;
    }
}
