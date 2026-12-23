using System; using System.Collections.Concurrent; using System.Collections.Generic; using System.Diagnostics; using System.Linq; using System.Numerics; using System.Threading.Tasks; using MingChuan.Level09_Network; using C=MingChuan.Level09_Network.FiberCourse;
// 第 09 關的證明，和遊戲用同一份規則（FiberSim）與賽道（FiberCourse），不用開 Unity。
//   dotnet run -c Release --project tools/fiber_proof -- all
//   track     路線不會撞到自己、轉彎與坡度的上限、任何位置都看得到前面多遠
//   color     相鄰兩個不同顏色之間，在最快速度下還有幾秒
//   saves     每個檢查點、從任何相位出發都過得去，而且一格護盾都不用掉
//   table 40  熟手、一般、新手各跑幾次：時間、撞到、掉落、重來，和每一區的時間
//   fps 20    鍵盤每秒只更新 15、30、60、144 次也過得了
//   fuzz 300  亂按五分鐘，不能卡住、不能飛出去
//   map       印出路線的俯視座標（csv）
static class P {
 class Run { public bool won; public float secs; public int hits,falls,downs,wrong,bits,passes,smashed,rings,express; public float[] zone=new float[C.Zones.Length+3]; public Dictionary<string,int> where=new(); }
 static Run Play(FiberPilot.Hand h,int seed,int from=0,int color=0,float limit=900,int hz=120,Action<FiberSim,Happening> watch=null) {
  var s=new FiberSim(); s.Restart(from,.9f); s.color=color; var p=new FiberPilot(s,h,seed); var r=new Run(); int hold=Math.Max(1,120/hz); Pad wait=default; int n=0; float t=0; bool first=true;
  while(s.state!=Ride.Won && t<limit) {
   var d=p.Drive(); if(d.steer!=0) wait.steer=d.steer; wait.jump|=d.jump; wait.phase|=d.phase; Pad now=default; if(++n%hold==0) { now=wait; wait=default; }
   s.Tick(now); t+=FiberSim.Dt; if(first && s.state==Ride.Go) { first=false; s.color=color; }
   int z=s.foe.state==Foe.Away?(s.track==1?2:C.Zone(s.s)):6+s.foe.phase; r.zone[z]+=FiberSim.Dt;
   foreach(var e in s.news) { watch?.Invoke(s,e); if(e.what==News.Hurt) { string k=e.mark!=null && !e.mark.live?$"{(e.mark.route==1?"捷徑 ":"")}{e.mark.kind} {e.mark.z:0}":s.foe.state==Foe.Away?$"gap {s.s:0}":$"boss{s.foe.phase+1} {(e.mark==null?"bounce":e.mark.kind.ToString())}"; r.where[k]=r.where.GetValueOrDefault(k)+1; } } s.news.Clear(); }
  r.won=s.state==Ride.Won; r.secs=t; r.hits=s.hits; r.falls=s.falls; r.downs=s.downs; r.wrong=s.wrong; r.bits=s.bits; r.passes=s.passes; r.smashed=s.smashed; r.rings=s.rings; r.express=s.express; return r; }
 static float Med(IEnumerable<float> v) { var a=v.OrderBy(q=>q).ToArray(); return a.Length==0?0:a[a.Length/2]; }
 static FiberPilot.Hand Plain { get { var h=FiberPilot.Skilled; h.taste=0; return h; } }
 static bool ok=true; static void Say(bool good,string t) { ok&=good; Console.WriteLine((good?"ok    ":"FAIL  ")+t); }

 static void Track() {
  var sim=new FiberSim(); sim.s=C.Arena; sim.foe.state=Foe.Arrive; while(sim.tracks[0].path.End<C.Arena+900) { sim.s+=40; sim.foe.state=Foe.Arrive; typeof(FiberSim).GetMethod("Reach",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(sim,null); }
  var a=sim.tracks[0].path; var b=sim.tracks[1].path; float end=C.Arena+800;
  // closest approach of the ride to itself
  float near=1e9f; string at=""; for(float s=-20;s<end;s+=4) for(float q=s+70;q<end;q+=4) { float d=Vector3.Distance(a.Eval(s).p,a.Eval(q).p); if(d<near) { near=d; at=$"{s:0} 與 {q:0}"; } } Say(near>16,$"主線最靠近自己的地方相隔 {near:0.0} m（{at}）");
  near=1e9f; for(float s=20;s<b.End-20;s+=2) for(float q=1300;q<1760;q+=2) { float d=Vector3.Distance(b.Eval(s).p,a.Eval(q).p); if(d<near) { near=d; at=$"捷徑 {s:0} 與主線 {q:0}"; } } Say(near>8,$"捷徑與主線最近 {near:0.0} m（{at}），捷徑長 {sim.tracks[1].end:0} m，主線同一段 {C.MergeZ-C.ForkZ:0} m");
  string rat=""; float turn=0,climb=0,roll=0,low=1e9f,high=-1e9f; for(float s=0;s<end;s+=1) { var p=a.Eval(s); var q=a.Eval(s+1); bool loop=s>2420&&s<2630; if(!loop) turn=MathF.Max(turn,MathF.Acos(Math.Clamp(Vector3.Dot(p.fwd,q.fwd),-1,1))*C.Speed(s)*57.3f); var level=q.right-p.fwd*Vector3.Dot(q.right,p.fwd); roll=MathF.Max(roll,MathF.Acos(Math.Clamp(Vector3.Dot(p.right,Vector3.Normalize(level)),-1,1))*C.Speed(s)*57.3f); if(!loop) climb=MathF.Max(climb,MathF.Abs(MathF.Asin(p.fwd.Y))*57.3f); low=MathF.Min(low,p.p.Y); high=MathF.Max(high,p.p.Y); }
  Say(turn<32 && roll<62,$"轉向最快每秒 {turn:0} 度（迴圈除外），翻滾最快每秒 {roll:0} 度，坡度最陡 {climb:0} 度，高度 {low:0} 到 {high:0} m");
  // every single thing on the lanes: how many seconds before the bear reaches it does the camera (2.6 m up, 5.4 m behind) start to see it and keep seeing it
  foreach(var (path,marks,name,v) in new[]{(a,sim.tracks[0].marks,"主線",0f),(b,sim.tracks[1].marks,"捷徑",C.ExpressSpeed)}) { float worst=1e9f; string which=""; var each=new float[C.Zones.Length]; Array.Fill(each,1e9f);
   foreach(var m in marks) { if(m.kind is Thing.Bit or Thing.Tip) continue; float h=m.kind switch{ Thing.Wall=>2f, Thing.Gate=>3.6f, Thing.Pane=>2.8f, Thing.Gap=>.05f, Thing.Pad=>.1f, Thing.Hoop=>m.h, _=>.65f }, z=m.z, speed=v>0?v:C.Speed(z-1); int lane=m.lane==9||m.kind==Thing.Gate?0:m.lane; float back=8;
    for(;back<130;back+=1.5f) { float s=z-back; if(s<0) break; var eye=path.Eval(s-5.4f).At(0,2.6f); var look=Vector3.Normalize(path.Eval(s+9).At(0,1.2f)-eye); var goal=path.Eval(z).At(lane*2.5f,h); var ray=goal-eye; if(Vector3.Dot(Vector3.Normalize(ray),look)<.72f) break; bool clear=true;
     for(float k=.06f;k<.97f && clear;k+=.03f) { var q=eye+ray*k; float mid=s-5.4f+k*(back+5.4f), best=1e9f; Spot n=default; float on=0; for(float g=mid-16;g<=mid+16;g+=1) { var c=path.Eval(g); float w=Vector3.Distance(c.p,q); if(w<best) { best=w; n=c; on=g; } } var off=q-n.p; float hx=MathF.Abs(Vector3.Dot(off,n.right)), hy=Vector3.Dot(off,n.up); if(hx<3.5f && hy<-.02f && hy>-2) clear=false; if(name=="主線" && on>C.TunnelIn && on<C.TunnelOut && (hx>6.4f || hy>7.4f || hy<-4)) clear=false; }
     if(!clear) break; }
    float sec=back/speed; int zone=name=="主線"?C.Zone(z):0; each[zone]=MathF.Min(each[zone],sec); if(sec<worst) { worst=sec; which=$"{m.kind} {z:0}"; } }
   Say(worst>1.5f,$"{name}每一件障礙最晚在撞到前 {worst:0.0} 秒就看得到（{which}）"+(name=="主線"?"；各區 "+string.Join("、",each.Select((q,k)=>$"{C.Names[k]} {q:0.0}")):"")); } }

 static void Colors() {
  var sim=new FiberSim(); foreach(var t in sim.tracks) { Mark last=null; float least=1e9f; string at=""; foreach(var m in t.marks.Where(q=>q.kind==Thing.Gate)) { if(last!=null && last.color!=m.color) { float v=(t==sim.tracks[1]?C.ExpressSpeed:C.Speed(m.z))+FiberSim.BoostAdd, sec=(m.z-last.z)/v; if(sec<least) { least=sec; at=$"{last.z:0} 到 {m.z:0} m"; } } last=m; } if(least<1e8) Say(least>.6f,$"賽道：兩道不同色閘門最少相隔 {least:0.00} 秒（{at}，用加速後的速度算）"); }
  for(int ph=0;ph<3;ph++) foreach(bool again in new[]{false,true}) for(int c=0;c<2;c++) { var l=new List<Mark>(); float end=(float)typeof(C).GetMethod("Wave",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,new object[]{l,ph,again,c,0f,C.Speeds[5]}); Mark last=null; float least=9; foreach(var m in l.Where(q=>q.kind==Thing.Gate)) { if(last!=null && last.color!=m.color) least=MathF.Min(least,(m.z-last.z)/(C.Speeds[5]+FiberSim.BoostAdd)); last=m; } float hit=(end-4-last.z)/(C.Speeds[5]+FiberSim.BoostAdd); if(c==0) Say(least>.6f && hit>.9f,$"核心第 {ph+1} 階段{(again?"（重試）":"")}：不同色閘門最少 {(least>8?"—":least.ToString("0.00"))} 秒，最後一道到撞擊 {hit:0.0} 秒{(ph>0&&!again?"，撞擊前 1.9 秒換色":"")}"); } }

 static void Saves() { int n=C.Starts.Length; var lines=new string[n*2]; var good=new bool[n*2]; Parallel.For(0,n*2,i=>{ int cp=i/2,c=i%2; Run r=Play(FiberPilot.Skilled,1,cp,c); var no=Play(Plain,2,cp,c); good[i]=r.won && r.hits==0 && no.won && no.hits==0; lines[i]=$"檢查點 {cp}（{(cp<C.BossPoint?C.Starts[cp].ToString("0")+" m":"核心第 "+(cp-9)+" 階段")}）從{(c==0?"青":"橘")}色出發：到終點 {r.secs:0} 秒，撞到 {r.hits}；不走捷徑撞到 {no.hits} {string.Join(" ",r.where.Concat(no.where).Select(k=>k.Key))}"; }); for(int i=0;i<n*2;i++) Say(good[i],lines[i]); }

 static void Table(int n) { foreach(var (name,h) in new[]{("熟手",FiberPilot.Skilled),("一般",FiberPilot.Average),("新手",FiberPilot.Novice)}) { var rs=new Run[n]; Parallel.For(0,n,i=>rs[i]=Play(h,i+1)); int won=rs.Count(r=>r.won); Say(won==n,$"{name} {won}/{n} 過關　時間 中位 {Med(rs.Select(r=>r.secs)):0} 秒（{rs.Min(r=>r.secs):0} 到 {rs.Max(r=>r.secs):0}）　撞到 中位 {Med(rs.Select(r=>(float)r.hits))}（最多 {rs.Max(r=>r.hits)}）　其中掉落 {rs.Average(r=>r.falls):0.0}、顏色錯 {rs.Average(r=>r.wrong):0.0}　從檢查點重來 平均 {rs.Average(r=>r.downs):0.0}（最多 {rs.Max(r=>r.downs)}）　撞飛 {rs.Average(r=>r.smashed):0.0}　光點 {rs.Average(r=>r.bits):0}"); Console.WriteLine("        各區秒數 "+string.Join("、",Enumerable.Range(0,9).Select(z=>$"{(z<6?C.Names[z]:"核心"+(z-5))} {Med(rs.Select(r=>r.zone[z])):0}"))); var where=rs.SelectMany(r=>r.where).GroupBy(k=>k.Key).Select(g=>(g.Key,g.Sum(k=>k.Value)/(float)n)).OrderByDescending(k=>k.Item2).Take(8); Console.WriteLine("        最容易撞的 "+string.Join("、",where.Select(k=>$"{k.Key} ×{k.Item2:0.00}"))); } }

 static void Fps(int n) { foreach(int hz in new[]{10,15,30,60,120}) { var rs=new Run[n]; Parallel.For(0,n,i=>rs[i]=Play(FiberPilot.Average,i+1,0,0,900,hz)); Say(rs.All(r=>r.won),$"鍵盤每秒 {hz} 次：{rs.Count(r=>r.won)}/{n} 過關，撞到平均 {rs.Average(r=>r.hits):0.00}，光點 {rs.Average(r=>r.bits):0.0}，時間 {rs.Average(r=>r.secs):0.00} 秒"); } }

 static void Fuzz(int n) { var bad=new ConcurrentBag<string>(); int far=0,downs=0,won=0; Parallel.For(0,n,i=>{ var s=new FiberSim(); var d=new Random(i*31+5); s.Restart(i%C.Starts.Length); float still=0,last=s.s; int busy=d.Next(4,60); for(int k=0;k<120*300 && s.state!=Ride.Won;k++) { var p=new Pad{steer=d.Next(busy)==0?d.Next(3)-1:0,jump=d.Next(busy)==0,phase=d.Next(busy)==0}; s.Tick(p); s.news.Clear(); if(d.Next(9000)==0) { s.Restart(s.save,.9f,true); last=s.s; still=0; }
    if(float.IsNaN(s.s+s.x+s.y) || MathF.Abs(s.x)>2.6f || s.y<-1.6f || s.y>9 || s.shields<0 || s.shields>4) { bad.Add($"seed {i} t {k/120f:0.0} s {s.s:0} x {s.x:0.00} y {s.y:0.00} shields {s.shields} {s.state}"); return; }
    if(MathF.Abs(s.s-last)>1) { last=s.s; still=0; } else still+=FiberSim.Dt; if(still>4) { bad.Add($"seed {i} stuck at {s.s:0} {s.state} {s.foe.state}"); return; } }
   System.Threading.Interlocked.Add(ref downs,s.downs); if(s.foe.state!=Foe.Away) System.Threading.Interlocked.Increment(ref far); if(s.state==Ride.Won) System.Threading.Interlocked.Increment(ref won); }); Say(bad.IsEmpty,$"亂按 {n} 局、每局五分鐘：卡住或飛出去 {bad.Count}，重來 {downs} 次，走到核心 {far} 局，矇到過關 {won} 局 {string.Join(" | ",bad.Take(4))}"); }

 static void Main(string[] a) { Console.OutputEncoding=System.Text.Encoding.UTF8; if(a.Contains("calm")) { C.Calm=true; a=a.Where(x=>x!="calm").ToArray(); Console.WriteLine("平穩路線（設定關掉鏡頭翻轉）"); } var sw=Stopwatch.StartNew(); string m=a.Length>0?a[0]:"all"; int n=a.Length>1?int.Parse(a[1]):0; bool all=m=="all";
  if(m=="map") { var sim=new FiberSim(); for(float s=0;s<sim.tracks[0].path.End;s+=5) { var q=sim.tracks[0].path.Eval(s); Console.WriteLine($"{s},{q.p.X:0.0},{q.p.Y:0.0},{q.p.Z:0.0},0"); } for(float s=0;s<sim.tracks[1].end;s+=5) { var q=sim.tracks[1].path.Eval(s); Console.WriteLine($"{s},{q.p.X:0.0},{q.p.Y:0.0},{q.p.Z:0.0},1"); } return; }
  if(m=="one") { var r=Play(n<0?FiberPilot.Novice:FiberPilot.Skilled,Math.Abs(n),a.Length>2?int.Parse(a[2]):0,0,900,120,(s,e)=>{ if(e.what is News.Zone or News.Save or News.Hurt or News.FoeIn or News.Dizzy or News.Strike or News.Bounced or News.Launch or News.Touch or News.Won or News.Down) Console.WriteLine($"{s.clock:0.0}s z {s.s:0} track {s.track} {e.what} {e.n} {e.text} {e.mark?.kind} {e.mark?.z:0} lane {s.lane} x {s.x:0.0} y {s.y:0.0} colour {s.color} foe {s.foe.color}"); }); Console.WriteLine($"won {r.won} {r.secs:0}s hits {r.hits}"); return; }
  if(all||m=="track") Track(); if(all||m=="color") Colors(); if(all||m=="saves") Saves(); if(all||m=="table") Table(n>0?n:40); if(all||m=="fps") Fps(n>0?n:20); if(all||m=="fuzz") Fuzz(n>0?n:300);
  Console.WriteLine($"{(ok?"ALL OK":"有項目沒過")}　{sw.Elapsed.TotalSeconds:0.0}s"); }
}
