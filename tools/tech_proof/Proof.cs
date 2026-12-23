using System; using System.Collections.Concurrent; using System.Collections.Generic; using System.Linq; using System.Numerics; using System.Threading.Tasks; using MingChuan.Level08_Tech; using M=MingChuan.Level08_Tech.TugMap;
// 第 08 關的證明，和遊戲用同一份規則（TugSim）與地圖（TugMap），不用開 Unity。
//   dotnet run -c Release --project tools/tech_proof -- all
//   saves     每個重來點都能單獨打到底
//   table 60  熟手、一般、新手各跑幾次：時間、每一段的時間、斷線、被撞、掉落、被咬
//   habits    只按住、只往後拉、斜拉不放鬆、亂拽、正確玩法，各台機器人單獨拔河的結果
//   fps 20    輸入每秒只更新 15、30、60、144 次也過得了
//   fuzz 300  亂按五分鐘，不能卡死、不能跑出場外；之後交給自動玩家一定打得完
//   one 3     印出第 3 個種子的過程（負數是新手）
static class P {
 class Run { public bool won; public float secs; public int snaps,hits,bites,falls,wrongs; public float[] part=new float[11]; public string stuck=""; }
 static Run Finish(TugSim s,TugPilot.Hand h,int seed,float limit=1500,int hz=120,Action<TugSim,TugPilot,Told> watch=null) {
  var p=new TugPilot(s,h,seed); var r=new Run(); int hold=Math.Max(1,120/hz), n=0; Pad keep=default; float t=0;
  while(!s.won && t<limit) { var d=p.Drive(); keep.press|=d.press; keep.space|=d.space; keep.flip|=d.flip; keep.lookX+=d.lookX; keep.lookY+=d.lookY; if(n++%hold==0) { keep.x=d.x; keep.y=d.y; keep.hold=d.hold; s.Tick(keep); keep.press=keep.space=keep.flip=false; keep.lookX=keep.lookY=0; } else s.Tick(new Pad{x=keep.x,y=keep.y,hold=keep.hold}); t+=TugSim.Dt/s.slow; r.part[(int)s.save]+=TugSim.Dt/s.slow; foreach(var e in s.news) watch?.Invoke(s,p,e); s.news.Clear(); }
  r.won=s.won; r.secs=t; r.snaps=s.snaps; r.hits=s.hits+s.bumps; r.bites=s.bites; r.falls=s.falls; r.wrongs=s.wrongs; if(!r.won) r.stuck=$"#{seed} {s.save} {p.goal} {p.doing} pos {s.pos:0.0} yaw {s.yaw:0} beam {s.beam} pole {s.pole} foe {s.foe}"+(s.hooked!=null?$" 拔 {s.hooked.kind} {s.hooked.pos:0.0} {s.hooked.act} p {s.hooked.progress:0.00} n {s.hooked.notch} T {s.teff:0.0} rest {s.rest:0.0} strain {s.strain:0.0} input {s.input:0.0}":"")+(s.save==Save.Lab?$" 阿推 {s.bots[0].mode} {s.bots[0].pos:0.0} yaw {s.bots[0].yaw:0} items {s.items.Count}":"")+(s.save is Save.Ram or Save.Crane?$" 衝衝 {s.bots[2].mode} {s.bots[2].pos:0.0} yaw {s.bots[2].yaw:0}":"")+(s.save is Save.Ram or Save.Crane?$" 吊吊 {s.bots[3].mode} {s.bots[3].pos:0.0} lift {s.bots[3].lift:0.0} 箱 "+string.Join(" ",s.crates.Where(c=>!c.belt).Select(c=>$"{c.pos.X:0.0},{c.pos.Z:0.0}{(c.carried?"夾":"")}")):""); return r; }
 static Run Play(TugPilot.Hand h,int seed,Save from=Save.Lab,float limit=1500,int hz=120) { var s=new TugSim(seed); s.Restart(from); s.news.Clear(); return Finish(s,h,seed,limit,hz); }
 static bool ok=true; static void Say(bool good,string t) { ok&=good; Console.WriteLine((good?"ok    ":"FAIL  ")+t); }
 static float At(IEnumerable<float> v,float q) { var a=v.OrderBy(x=>x).ToArray(); return a.Length==0?0:a[Math.Min(a.Length-1,(int)(a.Length*q))]; }
 static string Clock(float s) => $"{(int)s/60}:{(int)s%60:00}";
 static readonly (string name,TugPilot.Hand h)[] Hands={("熟手",TugPilot.Skilled),("一般",TugPilot.Average),("新手",TugPilot.Novice)};

 static void Saves() { foreach(Save v in Enum.GetValues<Save>()) { var rs=new Run[24]; Parallel.For(0,24,i=>rs[i]=Play(Hands[i%3].h,i+1,v)); Say(rs.All(r=>r.won),$"從 {v} 開始：{rs.Count(r=>r.won)}/24 打完 {string.Join(" | ",rs.Where(r=>!r.won).Select(r=>r.stuck).Take(2))}"); } }
 static void Table(int n) { foreach(var (name,h) in Hands) { var rs=new Run[n]; Parallel.For(0,n,i=>rs[i]=Play(h,i+1)); var w=rs.Where(r=>r.won).ToArray(); Say(w.Length==n,$"{name} {w.Length}/{n} 打完，時間中位 {Clock(At(w.Select(r=>r.secs),.5f))}（{Clock(At(w.Select(r=>r.secs),.1f))} 到 {Clock(At(w.Select(r=>r.secs),.9f))}），平均斷線 {rs.Average(r=>r.snaps):0.0}、被撞 {rs.Average(r=>r.hits):0.0}、掉落 {rs.Average(r=>r.falls):0.0}、被咬 {rs.Average(r=>r.bites):0.0}、極性用反 {rs.Average(r=>r.wrongs):0.0}");
   Console.WriteLine("        "+string.Join("  ",Enum.GetValues<Save>().Select(v=>$"{v} {At(w.Select(r=>r.part[(int)v]),.5f):0}s"))); foreach(var r in rs.Where(r=>!r.won).Take(4)) Console.WriteLine("        "+r.stuck); } }
 // 每種固定習慣各拔一次。斷了就算輸，不重接
 static void Habits(int n) {
  foreach(Kind k in Enum.GetValues<Kind>()) foreach(string habit in new[]{"hold","back","brace","mash","good"}) {
   int pop=0,snap=0,bite=0; var why=new int[6]; float time=0; var o=new object(); Parallel.For(0,n,i=>{ var s=new TugSim(i+1); bool boss=k==Kind.Core; s.Restart(boss?Save.Boss3:k switch{Kind.Push=>Save.Lab,Kind.Ram=>Save.Ram,Kind.Crane=>Save.Crane,Kind.Spin=>Save.Disc,_=>Save.Flip}); var b=boss?s.core:s.bots[(int)k]; var d=new Random(i); s.crates.Clear();
     if(!boss) { b.lift=1; var q=b.pos+M.Turn((float)d.NextDouble()*360,Vector3.UnitZ)*3; s.Bound(ref q,.35f); s.pos=new(q.X,b.pos.Y,q.Z); if(k==Kind.Crane) s.pos.Y=0; } s.pole=1-b.pole; b.act=Act.Run; s.Hook(b); float t=0; var seen=new Queue<(float t,Act a,float st,int pole)>(); (float t,Act a,float st,int pole) f=(0,Act.Run,0,b.pole); int s0=s.snaps,b0=s.bites; int notch=b.notch; float cool=0;
     while(t<60 && s.hooked==b) { seen.Enqueue((t,b.act,s.strain,b.pole)); while(seen.Peek().t<t-.3f) f=seen.Dequeue(); var pad=new Pad{hold=true}; void Go(Vector3 v) { var l=M.Turn(-s.yaw,M.Level(v)); pad.x=l.X; pad.y=l.Z; } bool beat=(int)(t*5)%2==0&&(int)((t-TugSim.Dt)*5)%2!=0;
      var g=b.Grip-s.EyeAt; pad.lookX=Math.Clamp(TugSim.Wrap(M.YawOf(g)-s.yaw),-3,3); if(b.Poled && habit!="hold" && habit!="back" && f.pole==s.pole) { cool-=TugSim.Dt; if(cool<=0) { pad.flip=true; cool=.45f; } }
      if(s.finalYank) pad.space=beat; else if(habit=="back") Go(s.pos-b.pos); else if(habit is "brace" or "mash") { var was=b.act; if(was==Act.Surge) { var nn=M.Level(b.pos-s.pos); var ut=b.heading-nn*Vector3.Dot(b.heading,nn); Go(-nn*.7f-(ut.Length()>.1f?Vector3.Normalize(ut)*.7f:Vector3.Zero)); } else Go(s.Best); if(habit=="mash") pad.space=beat; } else if(habit=="good" && f.a!=Act.Surge && f.a!=Act.Warn && f.st<.35f) { Go(s.Best); pad.space=f.a==Act.Tired&&beat; }
      s.Tick(pad); foreach(var e in s.news) if(e.what==News.Snap) lock(o) why[e.id]++; s.news.Clear(); t+=TugSim.Dt; }
     lock(o) { if(s.won||!b.cellIn) { pop++; time+=t; } else if(s.snaps>s0) snap++; else if(s.bites>b0) bite++; } });
   Console.WriteLine($"      {k,-5} {habit,-5} 拔出 {100*pop/n,3}%（{time/Math.Max(1,pop):0.0} 秒） 斷 {100*snap/n,3}% 被咬 {100*bite/n,3}% 拖著沒結果 {100*(n-pop-snap-bite)/n,3}%（柱子 {why[1]} 視線 {why[2]} 張力 {why[3]} 極性 {why[4]}）"); if(habit=="hold"&&k!=Kind.Core) Say(pop==0,$"{k} 只按住不會拔出來"); if(habit=="back"&&k==Kind.Push) Say(pop==0,"阿推 只往後拉不會拔出來"); if(habit=="good") Say(pop>=n*(k==Kind.Core?.3f:.8f),$"{k} 正確玩法一次就拔出來 {100*pop/n}%"); } }
 static void Fps(int n) { foreach(int hz in new[]{15,30,60,120}) { var rs=new Run[n]; Parallel.For(0,n,i=>rs[i]=Play(TugPilot.Average,i+1,Save.Lab,1500,hz)); Say(rs.All(r=>r.won),$"輸入每秒 {hz} 次：{rs.Count(r=>r.won)}/{n} 打完，中位 {Clock(At(rs.Select(r=>r.secs),.5f))} {string.Join(" | ",rs.Where(r=>!r.won).Select(r=>r.stuck).Take(2))}"); } }
 static void Fuzz(int n) { var bad=new ConcurrentBag<string>(); int won=0; float far=0; Parallel.For(0,n,i=>{ var s=new TugSim(i+1); var d=new Random(i*31+7); s.Restart((Save)(i%11)); Pad p=default; int left=0;
   for(int k=0;k<120*300 && !s.won;k++) { if(left--<=0) { left=d.Next(5,90); p=new Pad{x=d.Next(-1,2),y=d.Next(-1,2),lookX=(float)(d.NextDouble()*4-2)*(d.Next(3)==0?1:0),lookY=(float)(d.NextDouble()*2-1)*(d.Next(3)==0?1:0),hold=d.Next(3)>0,press=d.Next(3)==0,space=d.Next(4)==0,flip=d.Next(4)==0,again=d.Next(400)==0}; if(d.Next(3)==0 && s.Aim(out _,out var at)==false) { } } s.Tick(p); p.press=p.space=p.flip=p.again=false; s.news.Clear();
     bool inside=false; for(int r=0;r<10;r++) { var b=r<5?M.Rooms[r]:M.Doors[r-5]; if(s.pos.X>=b.x0-.02f&&s.pos.X<=b.x1+.02f&&s.pos.Z>=b.z0-.02f&&s.pos.Z<=b.z1+.02f) inside=true; }
     if(float.IsNaN(s.pos.X+s.pos.Y+s.pos.Z+s.yaw+s.pitch) || !inside && s.ferry<0 && s.zip<=0 || s.pos.Y>8 || s.pos.Y<-6 || s.crates.Count>16 || s.items.Count>4) { bad.Add($"seed {i} t {k/120f:0.0} pos {s.pos:0.00} crates {s.crates.Count} items {s.items.Count} {s.save}"); return; }
     foreach(var b in s.bots) if(float.IsNaN(b.pos.X+b.pos.Z+b.vel.X)) { bad.Add($"seed {i} bot {b.kind} NaN"); return; } }
   if(s.won) { System.Threading.Interlocked.Increment(ref won); return; } var end=Finish(s,TugPilot.Skilled,i+1,900); if(!end.won) bad.Add($"seed {i} 亂按之後打不完：{end.stuck}"); });
  Say(bad.IsEmpty,$"亂按 {n} 局各五分鐘（其中 {won} 局亂按就過關），再交給自動玩家都打得完 {string.Join("\n        ",bad.OrderBy(x=>x).Take(6))}{(bad.Count>6?$"\n        共 {bad.Count} 局":"")}"); _=far; }
 static void Main(string[] a) { try { Go(a); } catch(AggregateException e) { Console.WriteLine("FAIL  "+e.InnerException); Environment.Exit(1); } }
 static void Go(string[] a) { Console.OutputEncoding=System.Text.Encoding.UTF8; string m=a.Length>0?a[0]:"all"; int n=a.Length>1?int.Parse(a[1]):0; bool all=m=="all";
  if(m=="one") { var s=new TugSim(Math.Abs(n)); s.news.Clear(); if(a.Length>2) s.Restart(Enum.Parse<Save>(a[2])); var r=Finish(s,n<0?TugPilot.Novice:n>1000?TugPilot.Average:TugPilot.Skilled,Math.Abs(n),a.Length>3?float.Parse(a[3]):900,120,(q,p,e)=>{ if(e.what is News.Tired or News.Step or News.BeamOn or News.WallHit or News.Warn or News.CrateHit) return; Console.WriteLine($"{q.age,6:0.0} {q.save,-5} {e.what} {e.id} {e.extra}  at {e.at:0.0} me {q.pos:0.0} [{p.goal}]"); }); Console.WriteLine($"{r.won} {Clock(r.secs)} {r.stuck}"); return; }
  if(all||m=="saves") Saves(); if(all||m=="table") Table(n>0?n:60); if(all||m=="habits") Habits(n>0?n:200); if(all||m=="fps") Fps(n>0?n:20); if(all||m=="fuzz") Fuzz(n>0?n:300); Console.WriteLine(ok?"PROOF OK":"PROOF FAILED"); Environment.Exit(ok?0:1); }
}
