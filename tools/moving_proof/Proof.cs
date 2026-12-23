// Proves every pack of level 13 with the game's own rules. dotnet run -c Release --project tools/moving_proof -- boxes
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MingChuan.Level13_Moving;
using UnityEngine;

static class Proof
{
    static int bad; static readonly object gate=new();
    static void Say(string s) { lock(gate) Console.WriteLine(s); }
    static void Check(bool ok,string what) { if(!ok) System.Threading.Interlocked.Increment(ref bad); Say((ok?"pass ":"FAIL ")+what); }
    static IEnumerable<int> Gives(PackBox b) { if(!b.Gives) { yield return -1; yield break; } for(int i=0;i<b.things.Length;i++) if(b.things[i].keep) yield return i; }

    /// replays the steps with the rules of the game only
    static string Play(PackBox b,List<Step> steps,int given)
    {
        var g=new PackGrid(b); 
        foreach(var s in steps)
        {
            var d=g.Try(s.id,s.turn,s.origin.x,s.origin.z); if(!d.Ok) return b.things[s.id].name+" "+d.stop; g.Place(s.id,d);
        }
        return g.Done(b,given)?"ok":"not done";
    }

    static List<Step> Solve(PackBox b,int given,Off off,double seconds,out bool late,bool yaw=false) { var s=new PackSolver(b,new PackGrid(b,off),-1,yaw,given); var r=s.Solve(seconds); late=s.timedOut; return r; }

    static void Boxes(PackBox[] all)
    {
        Parallel.For(0,all.Length,k =>
        {
            var b=all[k]; string n=$"{k+1} {b.title}";
            foreach(int give in Gives(b))
            {
                string tag=give<0?n:n+"（送出"+b.things[give].name+"）"; var t=System.Diagnostics.Stopwatch.StartNew();
                var s=Solve(b,give,Off.None,40,out bool late); Check(s!=null,$"{tag} solvable in {t.ElapsedMilliseconds} ms{(late?" TIMEOUT":"")}"); if(s==null) continue;
                Check(Play(b,s,give)=="ok",$"{tag} replays with the game rules: {Play(b,s,give)}");
                if(k==0) { var y=Solve(b,give,Off.None,40,out bool l2,true); Check(y==null && !l2,$"{tag} cannot be done by turning on the floor only"); }
            }
        });
    }

    /// every new rule has to matter: a permission (soft, nest, fog popping) is needed to finish at all, a restriction throws out part of what would otherwise count as packed
    static void Rules(PackBox[] all)
    {
        void Needs(int k,Off off,string rule) { var b=all[k-1]; foreach(int g in Gives(b)) { var s=Solve(b,g,off,50,out bool late); Check(s==null && !late,$"{k} {b.title}: no way to pack it without {rule}"); } }
        void Bites(int k,Off off,string rule)
        {
            var b=all[k-1]; int seen=0, good=0; var g=new PackGrid(b,off); var s=new PackSolver(b,g,-1,false,-1);
            s.accept=steps => { seen++; if(Holds(b,steps,off)) good++; return false; };
            s.Count(1,6); Check(seen>=20 && good<seen*.6f && good>0,$"{k} {b.title}: ignoring {rule}, {good} of {seen}{(s.timedOut?"+":"")} full boxes happen to respect it ({100f*good/Math.Max(1,seen):F1}%)");
        }
        Parallel.Invoke(() => Needs(2,Off.Soft,"pressing the soft one"),() => Needs(5,Off.Soft,"pressing the soft one"),() => Bites(4,Off.Late,"the delivery order"),() => Bites(2,Off.Fragile,"the fragile mug"));
        // the fog: with every fog cell left standing there is not enough room for what has to go in
        { var b=all[4]; int room=27-b.wall.Length-b.fog.Length, need=b.things.Sum(t => t.soft?t.cells.Length/2:t.cells.Length); Check(need>room,$"5 {b.title}: {need} cells to pack, only {room} free unless the fog is popped"); }
        { var b=all[2]; int room=27-4, need=b.things.Sum(t => t.cells.Length); Check(need>room,$"3 {b.title}: all of it needs {need} cells, the carton holds {room}: one has to be given away"); }
    }

    /// does a full box made without one rule respect it anyway? (checked on the end state, whatever the order was)
    static bool Holds(PackBox b,List<Step> steps,Off off)
    {
        var at=new Dictionary<Vector3Int,int>(); foreach(var s in steps) foreach(var c in s.cells) at[c]=s.id;
        foreach(var (c,i) in at)
        {
            var t=b.things[i];
            if(off==Off.Late) foreach(var (e,j) in at) if(e.x==c.x && (e.y==c.y && e.z<c.z || e.z==c.z && e.y>c.y) && b.things[j].stop>t.stop) return false;
            if(off==Off.Fragile && t.fragile && at.TryGetValue(c+Vector3Int.up,out int k) && k!=i) return false;
        }
        return true;
    }

    /// fumbles about in the box, checks the bookkeeping, then does whatever the hint says until the box is done
    static void Hints(PackBox[] all,int rounds)
    {
        var worst=new double[all.Length]; var steps=new int[all.Length]; var fails=new int[all.Length]; var why=new string[all.Length];
        Parallel.For(0,all.Length*rounds,job =>
        {
            int k=job%all.Length; var b=all[k]; var rnd=new System.Random(job*7919+13); var g=new PackGrid(b); var order=new List<int>(); int given=-1;
            var keep=Gives(b).ToArray(); if(keep[0]>=0) given=keep[rnd.Next(keep.Length)];
            for(int m=rnd.Next(26);m>0;m--)
            {
                if(rnd.Next(4)==0 && order.Count>0) { int i=order[rnd.Next(order.Count)]; if(g.Above(i)<0) { g.Lift(i); order.Remove(i); Sane(b,g,ref why[k],ref fails[k]); } continue; }
                int id=rnd.Next(b.things.Length); if(g.placed[id]!=null || id==given ) continue;
                var q=PackSolver.Turns(b.things[id],false,Quaternion.identity); var turn=q[rnd.Next(q.Count)]; var z=PackGrid.Size(PackGrid.Turn(b.things[id].cells,turn)); if(z.x>b.w || z.z>b.d) continue; var d=g.Try(id,turn,rnd.Next(b.w-z.x+1),rnd.Next(b.d-z.z+1));
                if(!d.Ok) continue; g.Place(id,d); order.Add(id); Sane(b,g,ref why[k],ref fails[k]);
            }
            int n=0;
            for(;n<60 && !g.Done(b,given);n++)
            {
                var t=System.Diagnostics.Stopwatch.StartNew(); var c=Clue.Think(b,g,-1,given,order); lock(gate) worst[k]=Math.Max(worst[k],t.Elapsed.TotalSeconds);
                if(c.step.HasValue)
                {
                    var s=c.step.Value; var d=g.Try(s.id,s.turn,s.origin.x,s.origin.z);
                    if(!d.Ok || g.placed[s.id]!=null || d.origin!=s.origin) { lock(gate) { fails[k]++; why[k]="illegal hint "+b.things[s.id].name+" "+d.stop; } return; }
                    g.Place(s.id,d); order.Add(s.id);
                }
                else if(c.remove>=0 && g.Above(c.remove)<0) { g.Lift(c.remove); order.Remove(c.remove); }
                else { lock(gate) { fails[k]++; why[k]="no hint"; } return; }
            }
            lock(gate) { steps[k]=Math.Max(steps[k],n); if(!g.Done(b,given)) { fails[k]++; why[k]="hints never finish"; } }
        });
        for(int k=0;k<all.Length;k++) Check(fails[k]==0,$"{k+1} {all[k].title}: {rounds} messy boxes finished by hints alone, at most {steps[k]} hints, slowest hint {worst[k]:F2} s {why[k]}");
    }

    static void Sane(PackBox b,PackGrid g,ref string why,ref int fails)
    {
        string w=null; var seen=new Dictionary<Vector3Int,int>();
        for(int i=0;i<b.things.Length;i++)
        {
            var p=g.placed[i]; if(p==null) continue;
            int want=g.pressed[i]?b.things[i].cells.Length/2:b.things[i].cells.Length; if(p.Length!=want) w="lost cells";
            foreach(var c in p) { if(!g.Inside(c) || g.At(c)!=i+1 || !seen.TryAdd(c,i)) w="cells disagree "+b.things[i].name; }
        }
        int filled=0; for(int x=0;x<b.w;x++) for(int y=0;y<b.h;y++) for(int z=0;z<b.d;z++) { int u=g.At(new Vector3Int(x,y,z)); if(u>0) filled++; if(u==PackGrid.FogCell && !g.fog.Contains(new Vector3Int(x,y,z))) w="ghost fog"; }
        if(filled!=seen.Count) w="leftover cells"; foreach(var f in g.fog) if(g.At(f)!=PackGrid.FogCell) w="fog lost its cell";
        foreach(var (c,i) in seen) if(b.things[i].fragile && c.y+1<b.h && g.At(c+Vector3Int.up)>0 && g.At(c+Vector3Int.up)!=i+1) w="something on the fragile one";
        if(w!=null) lock(gate) { fails++; why=w; }
    }

    /// one player on the road: sees the lean late, presses with a dead zone, sometimes the wrong key for a moment. thinks once per frame.
    static (bool done,int spills,float time) Drive(int seed,float late,float zone,float slip,float fps,float firm,int cap)
    {
        var s=new RideSim{firm=firm}; var rnd=new System.Random(seed); var seen=new Queue<(float t,float v)>(); float time=0, debt=0, wrong=0, want=0;
        while(time<600)
        {
            float dt=1/fps; time+=dt; debt+=dt; seen.Enqueue((time,s.lean+.30f*s.rate)); while(seen.Count>1 && seen.Peek().t<time-late) want=seen.Dequeue().v;
            wrong-=dt; if(rnd.NextDouble()<slip*dt) wrong=.25f;
            float steer=late>=9?0:MathF.Abs(want)<zone?0:-MathF.Sign(want); if(s.fogSide!=0 && late<9 && s.lean*s.fogSide>-.45f) steer=-s.fogSide; if(wrong>0) steer=-steer; s.steer=steer;
            while(debt>=RideSim.Step) { debt-=RideSim.Step; s.Tick(); }
            if(s.spilled) { if(s.spills>=cap) return (false,s.spills,time); s.Again(); time+=1.5f; seen.Clear(); }
            if(s.arrived) { if(s.leg==RideSim.Legs-1) return (true,s.spills,time); s.Begin(s.leg+1); seen.Clear(); }
        }
        return (false,s.spills,time);
    }

    static void Ride(int rounds)
    {
        foreach(var (n,late,zone,slip,limit) in new[]{("skilled",.12f,.10f,0f,.2f),("average",.24f,.16f,.10f,1.2f),("novice",.36f,.22f,.25f,4f)})
            foreach(float fps in new[]{15f,30f,60f,144f})
            {
                var r=Enumerable.Range(0,rounds).Select(i => Drive(i,late,zone,slip,fps,.5f,40)).ToArray();
                Check(r.All(q => q.done) && r.Average(q => q.spills)<=limit,$"ride {n} at {fps} fps: {r.Count(q => q.done)}/{rounds} arrive, {r.Average(q => q.spills):F2} spills on average, {r.Average(q => q.time):F0} s");
            }
        var idle=Drive(0,9,0,0,60,1,1); Check(!idle.done,"hands off the keys: something falls off even with a perfect load");
        float W(float firm) { var s=new RideSim{firm=firm}; var q=0f; for(int leg=0;leg<3;leg++) { s.Begin(leg); while(!s.arrived && !s.spilled) { s.steer=Math.Clamp(-(s.lean*3+s.rate),-1,1); s.Tick(); } q+=s.worst; } return q/3; }
        Check(W(1)<W(0)*.9f,$"a tight load swings less: worst lean {W(1):F2} against {W(0):F2} when loose");
    }

    /// how long a day takes: a model, not people. every belonging costs a look, a turn and a drop; some go in the wrong place and come out again (which place is wrong is decided by the solver, so tight packs cost more). after two of those, or 55 seconds in one box, the level shows the gold frame by itself and most go right
    static void Time(PackBox[] all,int rounds)
    {
        const float scenes=80;   // measured by the bot: everything that is neither packing nor driving, nothing skipped
        foreach(var (n,look,slip,late,zone,err) in new[]{("skilled",2.4f,.10f,.12f,.10f,0f),("average",4.2f,.35f,.24f,.16f,.10f),("novice",7.0f,.60f,.36f,.22f,.25f)})
        {
            var total=new double[rounds]; var pack=new double[rounds]; var redo=new int[rounds]; var each=new double[all.Length];
            Parallel.For(0,rounds,r =>
            {
                var rnd=new System.Random(r*31+7); double t=0;
                foreach(var b in all)
                {
                    double t1=t; int outs=0; int given=Gives(b).First(); var g=new PackGrid(b); var order=new List<int>(); if(b.Gives) t+=look*1.5;
                    for(int k=0;k<90 && !g.Done(b,given);k++)
                    {
                        t+=look*(.6+.8*rnd.NextDouble()); var c=Clue.Think(b,g,-1,given,order,1.2);
                        if(!c.step.HasValue) { redo[r]++; outs++; t+=look*.4; g.Lift(c.remove); order.Remove(c.remove); continue; }
                        if(rnd.NextDouble()<(outs>=2 || t-t1>55?slip*.15:slip))
                        {
                            var free=Enumerable.Range(0,b.things.Length).Where(i => g.placed[i]==null && i!=given).ToList(); int id=free[rnd.Next(free.Count)]; var q=PackSolver.Turns(b.things[id],b.things[id].upright,Quaternion.identity); var turn=q[rnd.Next(q.Count)]; var z=PackGrid.Size(PackGrid.Turn(b.things[id].cells,turn));
                            if(z.x<=b.w && z.z<=b.d) { var w=g.Try(id,turn,rnd.Next(b.w-z.x+1),rnd.Next(b.d-z.z+1)); if(w.Ok) { g.Place(id,w); order.Add(id); } } continue;
                        }
                        var s=c.step.Value; var d=g.Try(s.id,s.turn,s.origin.x,s.origin.z); g.Place(s.id,d); order.Add(s.id);
                    }
                    lock(gate) each[Array.IndexOf(all,b)]+=t-t1;
                }
                pack[r]=t; var road=Drive(r,late,zone,err,60,.5f,40); total[r]=t+road.time+scenes+(n=="novice"?8:5);
            });
            Array.Sort(total); Say($"model {n}: {total.Average()/60:F1} min on average, {total[rounds/10]/60:F1} to {total[rounds*9/10]/60:F1} for most; packing {pack.Average():F0} s, {redo.Average():F1} things taken out again; per box {string.Join(" ",each.Select(e => $"{e/rounds:F0}"))}");
        }
    }

    static void Small()
    {
        foreach(float fps in new[]{15f,60f,144f}) { var l=new LidPress(); float t=0; while(!l.Over && t<60) { t+=1/fps; l.Tick(1/fps); if(l.Ready) l.Press(); } Check(l.Over && l.slips==0,$"lid: pressing when it is down closes it at {fps} fps in {t:F1} s"); }
        int ok=0; for(int seed=0;seed<200;seed++) { var l=new LidPress(); var rnd=new System.Random(seed); float t=0; while(!l.Over && t<120) { t+=1/60f; l.Tick(1/60f); if(rnd.Next(30)==0) l.Press(); } if(l.Over) ok++; } Check(ok==200,$"lid: {ok}/200 random mashers still close it");
    }

    static void Main(string[] a)
    {
        var all=PackBox.All(); int rounds=60; var watch=System.Diagnostics.Stopwatch.StartNew();
        foreach(var what in a.Length==0?new[]{"boxes"}:a) switch(what) { case "boxes": Boxes(all); break; case "ride": Ride(rounds); break; case "time": Time(all,rounds); break; case "small": Small(); break; case "rules": Rules(all); break; case "hints": Hints(all,rounds); break; default: rounds=int.Parse(what); break; }
        Console.WriteLine($"{(bad==0?"ALL PASS":bad+" FAILED")} {watch.ElapsedMilliseconds} ms"); Environment.Exit(bad==0?0:1);
    }
}
