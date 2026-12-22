// 第 10 關劇本檢查：每段詰問都解得開、每種出示都有反應、時間一致、文字放得下，並估第一次玩要多久。不用開 Unity。
//   cd tools/court_proof && dotnet run -- [table]        table 會印出「證詞 × 證物」對照表
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using System.Text.RegularExpressions;
using MingChuan.Level10_Society;
static class Proof
{
    static int bad; static void Bad(string s) { bad++; Console.WriteLine("FAIL "+s); }
    static CourtScript S; static readonly HashSet<string> usedCross=new(), usedSearch=new(); static readonly HashSet<int> visited=new();
    static readonly string[] Times={"9:00","9:40","9:50","10:00","10:10","10:13","10:15","10:25","10:30","10:31","12:00","1:00"};
    static readonly string[] Banned={"成步堂","御劍","綾里","真宵","千尋","矢張","糸鋸","裁判長","待った","くらえ","接招","逆轉","勾玉","吐茶","狩魔"};
    static readonly HashSet<string> Cmds=new(){"chapter","music","do","card","meet","shot","bang","choose","ask","who","inspect","in","out","point","cross","give","search","finish","murmur","replace","reveal","pick","puzzle"};
    static double Width(string t) => t.Sum(c=>c<128?.56:1);
    static double seconds; static int chars, clicks;
    static void Read(IEnumerable<Node> ns,double share=1) { foreach(var n in ns) if(n.Line) { int c=CourtScript.Plain(n.text).Length; chars+=(int)(c*share); clicks+=(int)Math.Round(share); seconds+=share*(c/6.2+.9); } else if(n.options!=null) { seconds+=share*9; foreach(var o in n.options) Read(o.body,share*(o.mark=='!'?1:.35)); } }
    static List<Node> All(IEnumerable<Node> ns) { var l=new List<Node>(); foreach(var n in ns) { l.Add(n); if(n.options!=null) foreach(var o in n.options) l.AddRange(All(o.body)); } return l; }
    static void Text(string t,int row,double limit)
    {
        string p=CourtScript.Plain(t); if(Width(p)>limit) Bad($"第 {row} 行太長 {Width(p):F0}：{p}");
        if(t.Count(c=>c=='[')!=t.Count(c=>c==']') || t.Count(c=>c=='{')!=t.Count(c=>c=='}')) Bad($"第 {row} 行括號不成對");
        foreach(var b in Banned) if(p.Contains(b)) Bad($"第 {row} 行用到不能用的字 {b}");
        foreach(Match m in Regex.Matches(p,@"\d+:\d\d")) if(!Times.Contains(m.Value)) Bad($"第 {row} 行出現時間線以外的時間 {m.Value}");
        if(Regex.IsMatch(p,"[\\u3040-\\u30ff]")) Bad($"第 {row} 行有日文假名");
    }
    static void Check(List<Node> ns,CourtFile f,Cross inside,string where)
    {
        foreach(var n in ns)
        {
            visited.Add(n.row);
            if(n.Line) { Text(n.text,n.row,n.thought?92:94); continue; }
            if(!Cmds.Contains(n.cmd)) Bad($"第 {n.row} 行不認得的指令 @{n.cmd}");
            switch(n.cmd)
            {
                case "give": if(!S.items.ContainsKey(n.args[0])) Bad("沒有證物 "+n.args[0]); else if(!f.Give(n.args[0])) Bad($"第 {n.row} 行重複給 {n.args[0]}"); break;
                case "inspect": f.Absorb(n); break;
                case "meet": f.Absorb(n); break;
                case "replace": if(inside?.Find(n.args[0])==null || inside.Find(n.args[1])==null) Bad($"第 {n.row} 行沒有那一句"); break;
                case "choose": case "ask": case "who":
                    if(n.options.Count(o=>o.mark=='!')!=1) Bad($"第 {n.row} 行要剛好一個正解");
                    if(n.cmd=="ask") foreach(var i in f.items) { var hit=n.options.Where(o=>o.label==i).ToList(); if(hit.Count==0 && !n.options.Any(o=>o.label=="*")) Bad($"第 {n.row} 行出示 {i} 沒有反應"); }
                    if(n.cmd=="ask") { var ok=n.options.First(o=>o.mark=='!').label; if(!f.items.Contains(ok)) Bad($"第 {n.row} 行的正解 {ok} 還沒拿到"); Console.WriteLine($"  請出示　{n.rest}　→ {S.items[ok].name}"); }
                    if(n.cmd=="who") foreach(var w in f.met) if(!n.options.Any(o=>CourtScript.Key(o.label)==w)) Bad($"第 {n.row} 行指出 {w} 沒有反應");
                    foreach(var o in n.options) if(o.body.Count==0 && o.mark!='!') Bad($"第 {n.row} 行的選項 {o.label} 沒有台詞");
                    foreach(var o in n.options.Where(o=>o.mark!='!')) Check(o.body,f,inside,where); Check(n.options.First(o=>o.mark=='!').body,f,inside,where); break;
                case "cross": usedCross.Add(n.args[0]); CheckCross(S.crosses[n.args[0]],f); break;
                case "search": usedSearch.Add(n.args[0]); CheckSearch(S.searches[n.args[0]],f); break;
            }
        }
    }
    static void CheckSearch(Search h,CourtFile f)
    {
        foreach(var g in h.goal) if(!All(h.spots.SelectMany(p=>p.visits[0]).Concat(h.parts.Values.SelectMany(x=>x))).Any(n=>n.cmd=="give" && n.args[0]==g)) Bad($"調查 {h.id} 拿不到 {g}");
        foreach(var p in h.spots) foreach(var v in p.visits) Check(v,f,null,h.id); foreach(var p in h.parts.Values) Check(p,f,null,h.id); Check(h.done,f,null,h.id);
        foreach(var n in All(h.spots.SelectMany(p=>p.visits[0]))) if(n.cmd=="pick") foreach(var a in n.args) if(!h.parts.ContainsKey(a)) Bad($"調查 {h.id} 沒有 {a}");
        foreach(var p in h.spots) { Read(p.visits[0]); seconds+=7; } foreach(var p in h.parts.Values) { Read(p); seconds+=3; } Read(h.done);
    }
    static void CheckCross(Cross c,CourtFile f)
    {
        foreach(var l in c.lines) { Text(l.text,l.row,94); if(l.press.Count==0) Bad($"{c.id} {l.id} 沒有追問"); Check(l.press,f,c,c.id); int m=l.press.Count(n=>n.Line); if(m<3) Bad($"{c.id} {l.id} 追問只有 {m} 句"); }
        Check(c.before,f,c,c.id); foreach(var k in c.laps) Check(k.body,f,c,c.id); foreach(var k in c.looks) Check(k.body,f,c,c.id); foreach(var y in c.replies) Check(y.body,f,c,c.id);
        // 藏起來的句子都要追問得到，而且從一開始看得見的句子就能一路追問出來
        var run=new CrossRun(c); var seen=new HashSet<string>(run.seen.Select(l=>l.id)); bool more=true;
        while(more) { more=false; foreach(var l in c.lines.Where(l=>seen.Contains(l.id)).ToList()) foreach(var n in All(l.press)) if(n.cmd is "replace" or "reveal" && seen.Add(n.args[^1])) more=true; }
        foreach(var l in c.lines) if(!seen.Contains(l.id)) Bad($"{c.id} {l.id} 永遠不會出現");
        int ok=0; Console.WriteLine($"{c.id}《{c.title}》　拿著：{string.Join("、",f.items.Select(i=>S.items[i].name))}");
        foreach(var l in c.lines)
        {
            var good=new List<string>(); var near=new List<string>();
            foreach(var i in f.items)
            {
                var y=run.Best(l.id,i); if(y==null) { Bad($"{c.id} {l.id} × {i} 沒有反應"); continue; }
                if(y.body.Count==0) Bad($"{c.id} 第 {y.row} 行沒有台詞"); if(y.verdict==Verdict.Ok) { ok++; good.Add(S.items[i].name); } else if(y.verdict==Verdict.Near) near.Add(S.items[i].name);
                if(c.replies.Count(z=>z.verdict==Verdict.Ok && run.Best(l.id,i)==z)>1) Bad("重複的正解");
            }
            Console.WriteLine($"  {l.id}{(l.hidden?"（追問才有）":"")} {CourtScript.Plain(l.text)}"); if(good.Count>0) Console.WriteLine($"      破綻 ← {string.Join("、",good)}"); if(near.Count>0) Console.WriteLine($"      沾得上邊、不扣分 ← {string.Join("、",near)}");
        }
        foreach(var y in c.replies) if(!c.lines.Any(l=>f.items.Any(i=>run.Best(l.id,i)==y || c.replies.Count(z=>z.lines.SequenceEqual(y.lines)&&z.items.SequenceEqual(y.items))>1))) Bad($"{c.id} 第 {y.row} 行的反應永遠不會出現");
        if(ok==0 && !c.aim) Bad($"{c.id} 沒有解"); if(c.aim) { if(c.looks.All(k=>k.target!="wall")) Bad(c.id+" 缺少指到牆的反應"); Console.WriteLine("  指出位置 ← 正中那盞吊燈"); }
        // 迴圈橋段：走十二輪，相鄰兩輪不能一樣，前三輪都不同
        foreach(var set in c.laps.Select(k=>k.after).Distinct())
        {
            var r=new CrossRun(c); if(set!=null) { foreach(var l in c.lines) foreach(var n in l.press) if(n.cmd=="replace" && n.args[1]==set) r.Reveal(n.args[1],n.args[0]); }
            var heard=new List<List<Node>>(); for(int k=0;k<12;k++) { int g=0; while(!r.Next()) if(++g>20) { Bad("走不到最後一句"); break; } heard.Add(r.Interlude()); }
            if(heard.Take(3).Distinct().Count()<3) Bad($"{c.id} 前三輪有重複"); for(int k=1;k<12;k++) if(heard[k]==heard[k-1]) Bad($"{c.id} 連續兩輪一樣");
            foreach(var b in heard.Take(3)) if(!b.Any(n=>n.Line && n.who==Who.Bear) || !b.Any(n=>n.Line && n.who==Who.Ali)) Bad($"{c.id} 有一輪少了小熊或阿里");
        }
        Read(c.before); foreach(var l in c.lines) { int n=CourtScript.Plain(l.text).Length; if(!l.hidden) seconds+=n/6.2+.9; seconds+=1.6*(n/9.0+1.2); chars+=n*2; Read(l.press,.85); }
        foreach(var k in c.laps.Take(2)) Read(k.body); foreach(var y in c.replies.Where(y=>y.verdict!=Verdict.Ok).Take(2)) { Read(y.body); seconds+=6; }
        foreach(var y in c.replies.Where(y=>y.verdict==Verdict.Ok)) Read(y.body); Check(c.win,f,c,c.id); Read(c.win); seconds+=45;
    }
    static int Main(string[] a)
    {
        Console.OutputEncoding=Encoding.UTF8; string root=AppContext.BaseDirectory; while(!Directory.Exists(root+"/Starter")) root=Path.GetDirectoryName(root.TrimEnd('/','\\'));
        S=CourtScript.Parse(File.ReadAllText(root+"/Starter/Assets/LibraryHall/Resources/CourtScript.txt")); var f=new CourtFile(S); double was=0;
        foreach(var i in S.items.Values) { if(Width(i.about)>84) Bad(i.id+" 說明太長"); if(Width(i.clue)>42) Bad(i.id+" 線索太長"); }
        foreach(var p in S.people.Values.SelectMany(x=>x)) if(Width(p.about)>50) Bad("人物說明太長 "+p.about);
        foreach(var ch in CourtScript.Chapters) { Check(S.scenes[ch],f,null,ch); Read(S.scenes[ch]); Console.WriteLine($"== {ch} 估計 {(seconds-was)/60:F1} 分"); was=seconds; }
        foreach(var c in S.crosses.Keys) if(!usedCross.Contains(c)) Bad("沒用到 "+c); foreach(var c in S.searches.Keys) if(!usedSearch.Contains(c)) Bad("沒用到 "+c);
        foreach(var n in S.lines) if(!visited.Contains(n.row)) Bad($"第 {n.row} 行永遠聽不到");
        foreach(var g in S.lines.GroupBy(n=>n.who+n.text).Where(g=>g.Count()>1 && CourtScript.Plain(g.First().text).Length>9)) Bad($"重複的台詞 ×{g.Count()} 第 {string.Join("、",g.Select(n=>n.row))} 行：{g.First().text}");
        foreach(var w in S.people) if(f.people[w.Key]!=w.Value.Count-1) Bad($"{w.Key} 的人物資料只更新到 {f.people[w.Key]+1}／{w.Value.Count}");
        // 從每一章開始接續，拿到的東西要和一路玩過來一樣
        var g2=new CourtFile(S); foreach(var ch in CourtScript.Chapters) foreach(var n in S.scenes[ch]) g2.Absorb(n); if(!g2.items.OrderBy(x=>x).SequenceEqual(f.items.OrderBy(x=>x))) Bad("接續時的證物不一致");
        int total=S.lines.Sum(n=>CourtScript.Plain(n.text).Count(c=>c>0x4e00 && c<0x9fff)); 
        Console.WriteLine($"台詞 {S.lines.Count} 句，{total} 個中文字；第一次玩約讀 {chars} 字，估 {seconds/60+4:F0} 分（含證物檢視、走動與結尾 4 分）"); Console.WriteLine(bad==0?"ALL OK":$"{bad} 個問題"); return bad==0?0:1;
    }
}
