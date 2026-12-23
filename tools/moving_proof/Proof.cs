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
        var g=new PackGrid(b); int here=PackSolver.Here(b,g);
        foreach(var s in steps)
        {
            if(b.queue) { here=Math.Max(here,PackSolver.Here(b,g)); if(s.id>=here) return "not here yet"; }
            var d=g.Try(s.id,s.turn,s.origin.x,s.origin.z); if(!d.Ok) return b.things[s.id].name+" "+d.stop; g.Place(s.id,s.turn,d);
        }
        return g.Done(b,given)?"ok":"not done";
    }

    static List<Step> Solve(PackBox b,int given,Off off,double seconds,out bool late,bool yaw=false) { var s=new PackSolver(b,new PackGrid(b,off),-1,yaw,given,b.queue?0:-1); var r=s.Solve(seconds); late=s.timedOut; return r; }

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
            var b=all[k-1]; int seen=0, good=0; var g=new PackGrid(b,off); var s=new PackSolver(b,g,-1,false,-1,-1);
            s.accept=steps => { seen++; if(Holds(b,steps,off)) good++; return false; };
            s.Count(1,6); Check(seen>=20 && good<seen*.6f && good>0,$"{k} {b.title}: ignoring {rule}, {good} of {seen}{(s.timedOut?"+":"")} full boxes happen to respect it ({100f*good/Math.Max(1,seen):F1}%)");
        }
        Parallel.Invoke(() => Needs(2,Off.Soft,"pressing the soft one"),() => Needs(3,Off.Nest,"the socks in the boots"),() => Needs(10,Off.Soft,"pressing the soft one"),() => Needs(10,Off.Nest,"the socks in the boots"),
            () => Bites(5,Off.Balance,"the balance"),() => Bites(6,Off.Heat,"hot and cold"),() => Bites(8,Off.Late,"the delivery order"),() => Bites(10,Off.Heat,"hot and cold"),() => Bites(3,Off.Fragile,"the fragile mug"));
        // the fog: with every fog cell left standing there is not enough room for what has to go in
        foreach(int k in new[]{9,10}) { var b=all[k-1]; int room=b.w*b.h*b.d-b.wall.Length-b.fog.Length, need=0; foreach(var t in b.things) need+=t.stuff?0:t.soft?t.cells.Length/2:t.cells.Length; Check(need>room,$"{k} {b.title}: {need} cells to pack, only {room} free unless the fog is popped"); }
        { var b=all[6]; int room=36-4, need=b.things.Sum(t => t.cells.Length); Check(need>room,$"7 {b.title}: all ten need {need} cells, the carton holds {room}: one has to be given away"); }
        { var b=all[3]; Check(b.things.Length>PackSolver.Window,"4 the slide holds things back"); }
    }

    /// does a full box made without one rule respect it anyway? (checked on the end state, whatever the order was)
    static bool Holds(PackBox b,List<Step> steps,Off off)
    {
        var at=new Dictionary<Vector3Int,int>(); foreach(var s in steps) if(s.into<0) foreach(var c in s.cells) at[c]=s.id;
        if(off==Off.Balance) { int l=0,r=0; foreach(var (c,i) in at) if(c.x*2+1<b.w) l+=b.things[i].mass; else if(c.x*2+1>b.w) r+=b.things[i].mass; return Math.Abs(l-r)<=b.balance; }
        foreach(var (c,i) in at)
        {
            var t=b.things[i];
            if(off==Off.Heat && t.heat!=0) foreach(var d in new Vector3Int[]{new(1,0,0),new(0,1,0),new(0,0,1),new(-1,0,0),new(0,-1,0),new(0,0,-1)}) if(at.TryGetValue(c+d,out int j) && b.things[j].heat==-t.heat) return false;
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
            int k=job%all.Length; var b=all[k]; var rnd=new System.Random(job*7919+13); var g=new PackGrid(b); var order=new List<int>(); int here=b.queue?PackSolver.Here(b,g):-1; int given=-1;
            var keep=Gives(b).ToArray(); if(keep[0]>=0) given=keep[rnd.Next(keep.Length)];
            for(int m=rnd.Next(26);m>0;m--)
            {
                if(rnd.Next(4)==0 && order.Count>0) { int i=order[rnd.Next(order.Count)]; if(g.Above(i)<0) { g.Lift(i); order.Remove(i); Sane(b,g,ref why[k],ref fails[k]); } continue; }
                int id=rnd.Next(b.things.Length); if(g.placed[id]!=null || id==given || here>=0 && id>=here) continue;
                var q=PackSolver.Turns(b.things[id],false,Quaternion.identity); var turn=q[rnd.Next(q.Count)]; var z=PackGrid.Size(PackGrid.Turn(b.things[id].cells,turn)); if(z.x>b.w || z.z>b.d) continue; var d=g.Try(id,turn,rnd.Next(b.w-z.x+1),rnd.Next(b.d-z.z+1));
                if(!d.Ok) continue; g.Place(id,turn,d); order.Add(id); if(here>=0) here=Math.Max(here,PackSolver.Here(b,g)); Sane(b,g,ref why[k],ref fails[k]);
            }
            int n=0;
            for(;n<60 && !g.Done(b,given);n++)
            {
                var t=System.Diagnostics.Stopwatch.StartNew(); var c=Clue.Think(b,g,-1,given,here,order); lock(gate) worst[k]=Math.Max(worst[k],t.Elapsed.TotalSeconds);
                if(c.step.HasValue)
                {
                    var s=c.step.Value; var d=g.Try(s.id,s.turn,s.origin.x,s.origin.z);
                    if(!d.Ok || g.placed[s.id]!=null || d.origin!=s.origin || here>=0 && s.id>=here) { lock(gate) { fails[k]++; why[k]="illegal hint "+b.things[s.id].name+" "+d.stop; } return; }
                    g.Place(s.id,s.turn,d); order.Add(s.id); if(here>=0) here=Math.Max(here,PackSolver.Here(b,g));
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
            if(g.Host(i)>=0) { if(g.placed[g.Host(i)]==null) w="guest without a host"; continue; }
            int want=g.pressed[i]?b.things[i].cells.Length/2:b.things[i].cells.Length; if(p.Length!=want) w="lost cells";
            foreach(var c in p) { if(!g.Inside(c) || g.At(c)!=i+1 || !seen.TryAdd(c,i)) w="cells disagree "+b.things[i].name; }
        }
        int filled=0; for(int x=0;x<b.w;x++) for(int y=0;y<b.h;y++) for(int z=0;z<b.d;z++) { int u=g.At(new Vector3Int(x,y,z)); if(u>0) filled++; if(u==PackGrid.FogCell && !g.fog.Contains(new Vector3Int(x,y,z))) w="ghost fog"; }
        if(filled!=seen.Count) w="leftover cells"; foreach(var f in g.fog) if(g.At(f)!=PackGrid.FogCell) w="fog lost its cell";
        foreach(var (c,i) in seen) if(b.things[i].fragile && c.y+1<b.h && g.At(c+Vector3Int.up)>0 && g.At(c+Vector3Int.up)!=i+1) w="something on the fragile one";
        foreach(var (c,i) in seen) if(b.things[i].heat!=0 && c.x+1<b.w && seen.TryGetValue(c+new Vector3Int(1,0,0),out int j) && b.things[j].heat==-b.things[i].heat) w="hot beside cold";
        if(w!=null) lock(gate) { fails++; why=w; }
    }

    static void Main(string[] a)
    {
        var all=PackBox.All(); int rounds=60; var watch=System.Diagnostics.Stopwatch.StartNew();
        foreach(var what in a.Length==0?new[]{"boxes"}:a) switch(what) { case "boxes": Boxes(all); break; case "rules": Rules(all); break; case "hints": Hints(all,rounds); break; default: rounds=int.Parse(what); break; }
        Console.WriteLine($"{(bad==0?"ALL PASS":bad+" FAILED")} {watch.ElapsedMilliseconds} ms"); Environment.Exit(bad==0?0:1);
    }
}
