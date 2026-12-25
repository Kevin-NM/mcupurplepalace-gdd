// Proof for level 14: plays the real rules without Unity.
//   dotnet run -c Release --project tools/garden_proof -- play | table | fps | fuzz N | order | save | mask | cause | holes | all
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.Json; using System.Threading.Tasks; using MingChuan.Level14_Garden; using UnityEngine; using V=UnityEngine.Vector3;
static class Proof
{
    static readonly string Res=Path.Combine(Root(),"Starter/Assets/LibraryHall/Resources"); static string Root() { var d=AppContext.BaseDirectory; while(!Directory.Exists(Path.Combine(d,"Starter"))) d=Path.GetDirectoryName(d); return d; }
    static readonly JsonSerializerOptions Opt=new(){IncludeFields=true}; static readonly string A=File.ReadAllText(Path.Combine(Res,"GardenLayout.json")), B=File.ReadAllText(Path.Combine(Res,"GardenWilds.json"));
    static GardenSim New() => new(JsonSerializer.Deserialize<GardenLayout>(A,Opt),JsonSerializer.Deserialize<GardenWilds>(B,Opt));
    sealed class Run { internal GardenSim sim; internal bool won; internal float time; internal int caught,falls,resets,turns,stuck,tries; internal List<string> log=new(); internal SortedDictionary<string,float> marks=new(); }
    static readonly (string name,float pause,int wrong,float lag,bool batch,float turn)[] Skill={("熟手",.05f,0,0,true,700),("一般",2.2f,0,.5f,false,300),("新手",6f,2,1.4f,false,180)};
    static Run Play(int skill,int seed=1,int hold=1,GardenSim s=null,float limit=2400,bool talk=false)
    {
        s??=New(); var r=new Run{sim=s}; var k=Skill[skill]; var p=new GardenPilot(s,seed){pause=k.pause,wrong=k.wrong,lag=k.lag,batch=k.batch}; if(talk) p.Say=t=>Console.WriteLine("   "+t); float zoneAt=0; Zone z=s.zone;
        s.Cue+=(n,at)=>{ if(n is "step" or "land" or "jump" or "tick") return; r.log.Add($"{s.time,6:F1} {n} {at}"); if(talk && !n.StartsWith("turn")) Console.WriteLine($"{s.time,7:F1} {n} zone {s.zone}"); };
        float start=s.time; int plans=0; string lastSay=""; p.Say+=t=>{ if(!t.StartsWith("goal")) return; t=t[..6]; plans=t==lastSay?plans+1:0; lastSay=t; }; GardenInput input=default; int i=0; while(!s.finished && s.time-start<limit && p.stuck<25 && plans<40)
        {
            if(i++%hold==0) input=p.Think(); else { input.jump=input.use=input.lamp=input.restart=false; input.season=-1; }
            float d=Mathf.DeltaAngle(s.who.yaw,p.yaw); s.who.yaw+=Mathf.Clamp(d,-k.turn*GardenSim.Step,k.turn*GardenSim.Step); s.Tick(input); Sane(s);
            if(s.zone!=z) { r.marks[z.ToString()]=r.marks.GetValueOrDefault(z.ToString())+s.time-zoneAt; zoneAt=s.time; z=s.zone; }
        }
        r.marks[z.ToString()]=r.marks.GetValueOrDefault(z.ToString())+s.time-zoneAt; r.won=s.finished; r.time=s.time-start; r.caught=s.caught; r.falls=s.falls; r.resets=s.resets; r.turns=s.turns; r.stuck=p.stuck; r.tries=p.tries; return r;
    }
    static void Sane(GardenSim s) { var p=s.who.pos; if(float.IsNaN(p.x+p.y+p.z) || p.y<-3 || p.y>30 || p.x<-61 || p.x>63 || p.z<-27 || p.z>63) throw new Exception($"body out of the world {p} zone {s.zone} t {s.time:F1}"); }
    static string Line(Run r) => $"{(r.won?"過關":"沒過")} {(int)r.time/60}:{(int)r.time%60:00}  換季 {r.turns} 落水 {r.falls} 被抱 {r.caught} R {r.resets} 卡住 {r.stuck}/{r.tries}  "+string.Join(" ",r.marks.Select(m=>$"{m.Key} {m.Value:F0}s"));
    static GardenInput Rand(Random d,ref GardenInput hold,ref int left) { if(left--<=0) { left=d.Next(6,120); hold.move=new Vector2(d.Next(-1,2),d.Next(3)==0?-1:1); } var k=hold; k.season=d.Next(70)==0?d.Next(4):-1; k.jump=d.Next(60)==0; k.use=d.Next(40)==0; k.lamp=d.Next(240)==0; k.restart=d.Next(6000)==0; return k; }
    static int bad; static void Check(bool ok,string what) { Console.WriteLine((ok?"  ok   ":"  FAIL ")+what); if(!ok) bad++; }

    static int Main(string[] a)
    {
        Console.OutputEncoding=System.Text.Encoding.UTF8; Console.SetOut(new StreamWriter(Console.OpenStandardOutput(),new System.Text.UTF8Encoding(false)){AutoFlush=true}); string c=a.Length>0?a[0]:"all"; int n=a.Length>1?int.Parse(a[1]):0; bool all=c=="all";
        if(c=="play") { var r=Play(n,1,1,null,n==0?700:1500,true); Console.WriteLine(Line(r)); if(!r.won) Console.WriteLine($"stopped at {r.sim.who.pos} zone {r.sim.zone} season {r.sim.season} items {string.Join(",",r.sim.items.Select(t=>t.state))} fog {r.sim.fog.stage}"); }
        if(all || c=="table") for(int k=0;k<3;k++) { var rs=new Run[24]; int q=k; Parallel.For(0,rs.Length,i=>rs[i]=Play(q,i+1)); var t=rs.Select(r=>r.time).OrderBy(x=>x).ToArray(); Check(rs.All(r=>r.won),$"{Skill[k].name}：{rs.Count(r=>r.won)}/{rs.Length} 過關，時間 {t[0]/60:F1}–{t[^1]/60:F1} 分，中位 {t[t.Length/2]/60:F1} 分；被抱平均 {rs.Average(r=>r.caught):F1} 最多 {rs.Max(r=>r.caught)}，落水 {rs.Average(r=>r.falls):F1}，R {rs.Average(r=>r.resets):F1}"); foreach(var r in rs.Where(r=>!r.won)) Console.WriteLine($"    {Line(r)} at {r.sim.who.pos} {r.sim.zone} season {r.sim.season} items {string.Join(",",r.sim.items.Select(t=>t.state))} fog {r.sim.fog.stage} lamp {r.sim.placed} {r.sim.clock.lamp.at}\n      "+string.Join(" | ",r.log.TakeLast(9))); Console.WriteLine("         "+string.Join(" ",rs[0].marks.Select(m=>$"{m.Key} {m.Value:F0}s"))); }
        if(all || c=="fps") foreach(int h in new[]{1,2,4,8}) { var r=Play(0,1,h); Check(r.won,$"每 {h} 步才想一次（約 {120/h} 幀）："+Line(r)); }
        if(all || c=="fuzz") { int m=n>0?n:120, done=0; var fails=new List<string>(); Parallel.For(0,m,i=>{ try { var s=New(); var d=new Random(900+i); int stop=d.Next(3); if(i%4==1) s.Load(Mid(d,Zone.Peak)); if(i%4==2) s.Load(Mid(d,Zone.Chase)); if(i%4==3) s.Load(Mid(d,Zone.Finale)); GardenInput hold=default; int left=0; int steps=d.Next(20,200)*120; for(int q=0;q<steps && !s.finished;q++) { s.who.yaw+=(float)(d.NextDouble()-.5)*6; s.Tick(Rand(d,ref hold,ref left)); Sane(s); } if(!s.finished) { var r=Play(0,i,1,s,900); if(!r.won) lock(fails) fails.Add($"{i}: {Line(r)} at {s.who.pos} {s.zone} fog {s.fog.stage}"); } System.Threading.Interlocked.Increment(ref done); } catch(Exception e) { lock(fails) fails.Add($"{i}: {e.Message}"); } }); foreach(var f in fails.Take(12)) Console.WriteLine("    "+f); Check(fails.Count==0,$"亂按 20–200 秒後仍能打完：{m-fails.Count}/{m}"); }
        if(all || c=="save") Save();
        if(all || c=="cause") Cause();
        if(all || c=="press") Press();
        if(all || c=="holes") Holes(n>0?n:240);
        if(c=="path") Path_(a);
        Console.WriteLine(bad==0?"PROOF ok":"PROOF "+bad+" failed"); return bad;
    }
    static GardenSim.Memory Mid(Random d,Zone z) { var m=new GardenSim.Memory{blown=true,milled=true,bolted=false,owned=true,plot=Plot.Open,season=d.Next(4),zone=z,swept=false,safe=0,stage=z==Zone.Finale?d.Next(1,4):0}; for(int i=0;i<6;i++) m.items[i]=Treasure.State.Set; m.items[6]=z>=Zone.Chase?Treasure.State.Held:Treasure.State.Waiting; return m; }

    static void Save()
    {
        int ok=0, count=0; string worst=""; var spots=new List<(float,GardenSim.Memory)>(); var s0=New(); var p=new GardenPilot(s0){pause=.05f}; float next=15;
        while(!s0.finished && s0.time<900) { var k=p.Think(); s0.who.yaw+=Mathf.Clamp(Mathf.DeltaAngle(s0.who.yaw,p.yaw),-6,6); s0.Tick(k); if(s0.time>next) { next+=9; spots.Add((s0.time,s0.Save())); } }
        Parallel.ForEach(spots,x=>{ var s=New(); s.Load(x.Item2); var r=Play(0,3,1,s,900); lock(spots) { count++; if(r.won) ok++; else worst+=$" {x.Item1:F0}s/{x.Item2.zone}"; } }); Check(ok==count,$"每 9 秒離開再進來都能接著打完：{ok}/{count}{worst}");
    }

    /// 因果必須真的成立：少了前一季就沒有結果。
    static void Cause()
    {
        GardenSim At(string spot,Zone z) { var s=New(); s.Load(Mid(new Random(1),Zone.Home)); s.items[4].state=s.items[5].state=Treasure.State.Waiting; s.who.Place(s.ground.Spot(spot).At,0); return s; }
        void Go(GardenSim s,int season,float t) { bool first=true; for(int i=0;i<t*120;i++) { s.Tick(new GardenInput{season=first?season:-1}); first=false; } }
        var a=At("home1",Zone.Valley); a.milled=false; a.mill.Snap(0); Go(a,1,3); Go(a,0,7); Check(!a.milled,"夏→春：沒有冰就沒有大水，磨坊門不開"); Go(a,3,4); Go(a,1,4); Check(!a.milled,"冬→夏：冰慢慢滴光，磨坊門不開"); Go(a,3,4); Go(a,0,7); Check(a.milled,"冬→春：大水推動水車，磨坊門打開");
        Go(a,3,3); Check(!a.heapV.Firm,"只有冬天：沒有落葉，雪坡不成形"); Go(a,2,2); Check(!a.heapV.Firm && a.heapV.leaves>=1,"只有秋天：落葉太軟，踩不上去"); Go(a,3,2); Check(a.heapV.Firm,"秋→冬：落葉蓋雪變成坡"); Go(a,2,2); Go(a,0,2); Go(a,3,2); Check(!a.heapV.Firm,"秋→春→冬：落葉散了，沒有坡");
        var b=At("flung",Zone.Grove); b.plot.stage=Plot.Empty; b.plot.Plant(); Go(b,1,3); Check(b.plot.stage==Plot.Seed,"夏天不會發芽"); Go(b,0,2.5f); Go(b,2,2.5f); Check(b.plot.stage==Plot.Sprout,"春→秋：只有芽，結不了瓜"); Go(b,1,2.5f); Go(b,3,2); Check(b.plot.stage==Plot.Seed,"入冬前沒結瓜：枯回種子"); Go(b,0,2.5f); Go(b,1,2.5f); Go(b,2,2.5f); Check(b.plot.stage>=Plot.Ripe,"春→夏→秋：結出大南瓜");
        var g=New(); g.Load(new GardenSim.Memory{season=1,zone=Zone.Home,bolted=true}); g.who.Place(new V(46,0,-7),0); g.plot.Plant(); Go(g,1,3); Check(g.plot.stage==Plot.Sprout,"燈籠還在溫室：外面夏天，裡面永遠是春天"); 
        var c=At("home3",Zone.Peak); c.who.Place(new V(16.5f,2,37.4f),0); Go(c,3,6); Check(c.snowman.onPlate && c.stone.open>.9f,"冬天雪人站上石板，山門打開"); Go(c,0,4); Check(!c.snowman.onPlate && c.stone.open<.1f,"沒有燈籠：一換季雪人就融化，門關上"); Go(c,3,6); c.who.yaw=Mathf.Atan2(c.plate.x-c.who.pos.x,c.plate.z-c.who.pos.z)*Mathf.Rad2Deg; c.Tick(new GardenInput{season=-1,lamp=true}); Go(c,-1,.6f); Go(c,0,4); Check(c.snowman.onPlate && c.stone.open>.9f && c.crag.pads.All(p=>p.live),"留一盞冬天的燈籠：雪人不化，春天的藤階也長出來");
        var e=At("home3",Zone.Peak); e.who.Place(new V(3,5.2f,49),0); Go(e,2,2.5f); Go(e,3,4); Check(e.heapP.Firm && e.slit.open<.1f,"冬天有雪坡，但圓頂的齒輪凍住"); Go(e,0,3); Check(!e.heapP.Firm && e.slit.open>.9f,"春天圓頂打開，但雪坡融了"); Go(e,2,2.5f); Go(e,3,4); e.Tick(new GardenInput{season=-1,lamp=true}); Go(e,-1,.6f); Go(e,0,3); Check(e.heapP.Firm && e.slit.open>.9f,"燈籠留住冬天的雪坡，融冰同時打開圓頂");
    }
    /// 八朵押花都拿得到：六朵用走的，兩朵要靠青蛙的肚皮彈上岩石。
    static void Press()
    {
        var from=new[]{(0f,0f,0f),(-46.5f,2.4f,-8f),(22.8f,0f,-6.8f),(44.4f,0f,.4f),(7f,2f,45.8f),(8.6f,5.2f,50f),(-12.6f,5.2f,56f),(0f,0f,0f)};
        for(int i=0;i<GardenSim.Presses;i++)
        {
            int season=GardenSim.PressSeason[i]; GardenSim At() { var s=New(); s.Load(Mid(new Random(1),Zone.Home)); s.clock.from=s.clock.to=s.season=i==7 || i==0?1:season; return s; } bool got=false; string how="走過去";
            if(i is 0 or 7)
            {
                int ok=0, all=0; how="青蛙彈床"; for(float back=1.6f;back<3.4f;back+=.3f) for(int j=0;j<18;j+=3)
                {
                    var s=At(); var f=s.frogs[i==0?0:1]; var rock=s.pressAt[i]; var d=new V(rock.x-f.x,0,rock.z-f.z).normalized; s.who.Place(new V(f.x,0,f.z)-d*back,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg); for(int k=0;k<240;k++) s.Tick(new GardenInput{season=-1}); all++; bool up=false;
                    for(int k=0;k<700 && !s.press[i];k++) { float left=GardenSim.Flat(new V(f.x,0,f.z)-s.who.pos); bool top=s.who.grounded && s.who.pos.y>2.3f; up|=top; s.Tick(new GardenInput{season=top && s.season!=season?season:-1,move=new Vector2(0,V.Dot(new V(rock.x-s.who.pos.x,0,rock.z-s.who.pos.z),d)>(s.who.grounded?.1f:.75f)?top?.5f:1:0),jump=!up && s.who.grounded && left<1.2f+j*.05f && s.who.pos.y<.5f}); } if(s.press[i]) ok++;
                } got=ok*3>all; how+=$" {ok}/{all}";
            }
            else { var s=At(); s.who.Place(new V(from[i].Item1,from[i].Item2,from[i].Item3),0); for(int k=0;k<400;k++) s.Tick(new GardenInput{season=-1}); var p=new GardenPilot(s); var t=s.pressAt[i]-V.up; got=p.Route(s.who.pos,t,.9f,.4f)!=null; }
            Check(got,$"押花 {i}（{SeasonClock.Names[season]}）拿得到：{how}");
        }
    }
    /// 高地底下是空的：地圖上每個高地範圍裡，腳都不可以踩到 y=0 的地面，也不可以站在實心方塊裡。
    static bool Raised(V p) => p.z>31.3f && p.z<61.9f && p.x>-18.5f && p.x<23.9f || p.z>28.7f && p.z<31.3f && (p.x>-3.6f && p.x<5.2f || p.x>9.4f && p.x<23.9f) || p.x<-43.7f && p.x>-59.9f && p.z>-25.9f && p.z<3.9f;
    static bool Buried(GardenSim s) { var p=s.who.pos; if(Raised(p) && p.y<1.2f && s.who.sink<=0) return true; foreach(var b in s.ground.blocks) if(!b.off && b.kind==0 && b.steady==1 && b.y0<p.y && b.y1>p.y+1.6f) { float dx=p.x-b.x, dz=p.z-b.z, c=Mathf.Cos(b.yaw), t=Mathf.Sin(b.yaw); if(Mathf.Abs(dx*c-dz*t)<b.hx-.12f && Mathf.Abs(dx*t+dz*c)<b.hz-.12f) return true; } return false; }
    static void Holes(int m)
    {
        // 先掃地：每 10 公分一點，四季各一次，高地上不能有空的地方
        var open=new Dictionary<(int,int),int>(); for(int q=0;q<4;q++) { var s=New(); s.Load(Mid(new Random(1),Zone.Peak)); s.clock.from=s.clock.to=s.season=q; for(float x=-59.9f;x<24;x+=.1f) for(float z=-26;z<62;z+=.1f) { var p=new V(x,0,z); if(!Raised(p) || s.ground.InPond(p)) continue; float gx=x+14, gz=z-38; if(Mathf.Abs(gx)<4.7f && Mathf.Abs(gz)<3.4f) continue; s.ground.Under(p,30,out float top,out _,out _); if(top<1.2f) { var key=(Mathf.FloorToInt(x/2)*2,Mathf.FloorToInt(z/2)*2); open[key]=open.GetValueOrDefault(key)+1; } } }
        Check(open.Count==0,"高地上沒有破洞"+(open.Count==0?"":"："+string.Join(" ",open.OrderByDescending(o=>o.Value).Take(14).Select(o=>$"({o.Key.Item1},{o.Key.Item2})x{o.Value}"))));
        // 再亂跑：從高地各處開始，邊走邊跳邊換季邊放燈籠
        var found=new System.Collections.Concurrent.ConcurrentBag<string>(); int done=0; Parallel.For(0,m,i=>{ var d=new Random(5000+i); var s=New(); s.Load(Mid(d,i%4==3?Zone.Chase:i%4==2?Zone.Home:Zone.Peak)); V at; int tries=0; do { at=i%4==2?new V(-59+15*(float)d.NextDouble(),2.4f,-25+28*(float)d.NextDouble()):i%4==3?new V(-18+13*(float)d.NextDouble(),5.2f,32+29*(float)d.NextDouble()):new V(-3+26*(float)d.NextDouble(),5.2f,29+32*(float)d.NextDouble()); s.ground.Under(at,9,out float top,out var pad,out bool steady); at.y=top; if(steady && pad==null && top>1.2f && top<8 && (s.ground.Push(at,top,.4f)-at).sqrMagnitude<1e-6f) break; } while(++tries<400); if(tries>=400) return; s.who.Place(at,d.Next(360)); if(i%4!=3) s.items[4].state=s.items[5].state=Treasure.State.Set; GardenInput hold=default; int left=0; V last=at; int n=90*120;
            for(int q=0;q<n && !s.finished;q++) { if(q%9==0) s.who.yaw+=d.Next(-14,15); var k=Rand(d,ref hold,ref left); k.restart=false; s.Tick(k); Sane(s); if(Buried(s)) { found.Add($"{last} -> {s.who.pos} season {s.season} zone {s.zone}"); break; } if(s.who.grounded) last=s.who.pos; } System.Threading.Interlocked.Increment(ref done); });
        Check(found.IsEmpty,$"亂跑 {done} 場，每場 90 秒，沒有掉到地圖底下"+(found.IsEmpty?"":$"：{found.Count} 次\n      "+string.Join("\n      ",found.Take(16))));
    }
    /// path season x y z x y z ... : is there a walk between each pair in that season (all gates open)
    static void Path_(string[] a) { var s=New(); s.Load(Mid(new Random(1),Zone.Home)); int season=int.Parse(a[1]); var f=a.Skip(2).Select(float.Parse).ToArray(); s.clock.from=s.clock.to=s.season=season; for(int i=0;i<360;i++) s.Tick(new GardenInput{season=-1}); var p=new GardenPilot(s);
        for(int i=0;i+5<f.Length;i+=3) { var r=p.Route(new V(f[i],f[i+1],f[i+2]),new V(f[i+3],f[i+4],f[i+5]),.4f,.4f); Console.WriteLine($"({f[i]},{f[i+1]},{f[i+2]}) -> ({f[i+3]},{f[i+4]},{f[i+5]}) "+(r==null?"NO":r.Count+" cells")); } }
}
