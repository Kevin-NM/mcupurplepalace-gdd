using System;
using System.Collections.Generic;
using System.Text;

namespace MingChuan.Level10_Society
{
internal enum Who { None, Judge, Eagle, Ali, Goose, Fox, Bear, Fog, Crowd }

internal sealed class Item { internal string id, name="", icon="", about="", clue=""; }

/// 劇本的一步：一句台詞，或一個 @ 指令。
internal sealed class Node
{
    internal int id;                    // 台詞編號，記已讀用
    internal Who who; internal string face="", text=""; internal bool thought; internal string[] acts=Array.Empty<string>();
    internal string cmd; internal string[] args=Array.Empty<string>(); internal string rest="";
    internal List<Option> options;      // choose、ask、who
    internal int row;
    internal bool Line => cmd==null;
}
internal sealed class Option { internal char mark=' '; internal string label=""; internal readonly List<Node> body=new(); }
internal sealed class Statement { internal string id, text; internal bool hidden; internal int row; internal List<Node> press=new(), again; }
internal enum Verdict { Ok, Near, Wrong }
internal sealed class Reply { internal Verdict verdict; internal string[] lines, items; internal List<Node> body=new(); internal int row; }
internal sealed class Lap { internal string after; internal List<Node> body=new(); internal int row; }
internal sealed class Look { internal string target; internal char mark; internal List<Node> body=new(); }
internal sealed class Cross
{
    internal string id, title="", music=""; internal Who witness; internal bool aim; internal int row;
    internal readonly List<Statement> lines=new(); internal readonly List<Node> before=new(), win=new();
    internal readonly List<Reply> replies=new(); internal readonly List<Lap> laps=new(); internal readonly List<Look> looks=new();
    internal Statement Find(string s) { foreach(var l in lines) if(l.id==s) return l; return null; }
}
internal sealed class Spot { internal string id; internal readonly List<List<Node>> visits=new(); }
internal sealed class Search
{
    internal string id, title=""; internal string[] goal=Array.Empty<string>(); internal readonly List<Spot> spots=new(); internal readonly Dictionary<string,List<Node>> parts=new(); internal readonly List<Node> done=new();
    internal Spot Find(string s) { foreach(var p in spots) if(p.id==s) return p; return null; }
}

/// 第 10 關的劇本。純 C#，遊戲與檢查程式讀同一份 CourtScript.txt。寫法說明在那個檔案的開頭。
internal sealed class CourtScript
{
    internal readonly Dictionary<string,Item> items=new(); internal readonly List<string> itemOrder=new();
    internal readonly Dictionary<Who,List<(string name,string about)>> people=new(); internal readonly List<Who> peopleOrder=new();
    internal readonly Dictionary<string,List<Node>> scenes=new(); internal readonly Dictionary<string,Cross> crosses=new(); internal readonly Dictionary<string,Search> searches=new();
    internal readonly List<Node> lines=new();
    internal static readonly string[] Chapters={"ch1","ch2","ch3"};

    internal static Who Key(string s) => s switch { "熊"=>Who.Bear, "里"=>Who.Ali, "審"=>Who.Judge, "鷹"=>Who.Eagle, "鵝"=>Who.Goose, "狐"=>Who.Fox, "霧"=>Who.Fog, "旁"=>Who.Crowd, _=>Who.None };
    internal static string NameOf(Who w) => w switch { Who.Judge=>"審判長", Who.Eagle=>"鷹川檢察官", Who.Ali=>"阿里", Who.Goose=>"鵝學長", Who.Fox=>"狐小紅", Who.Bear=>"小熊律師", Who.Fog=>"紫霧", Who.Crowd=>"旁聽的人", _=>"" };
    /// 表情名稱對到立牌第幾張臉；小熊是立體的，沒有臉可以換。
    internal static int Face(Who w,string f)
    {
        string[] names=w switch
        {
            Who.Judge=>new[]{"平","驚","怒","笑","想"}, Who.Eagle=>new[]{"冷","驚","怒","笑","慌","黑","累","崩"}, Who.Ali=>new[]{"呆","慌","笑","哭","想","驚"},
            Who.Goose=>new[]{"笑","慌","驚","羞","得意","想"}, Who.Fox=>new[]{"笑","瞪","驚","崩","呆","哭","平","真"}, _=>new[]{""}
        };
        return f==""?0:Array.IndexOf(names,f);
    }
    static readonly HashSet<string> Acts=new(){"仰","抖","跳","轉","揮","鞠","飛","近","指","拍","縮","想"};

    internal static string Plain(string t)
    {
        var b=new StringBuilder(); foreach(char c in t) if(c is not ('[' or ']' or '{' or '}' or '/' or '＊')) b.Append(c); return b.ToString();
    }

    internal static CourtScript Parse(string source)
    {
        var s=new CourtScript(); var rows=source.Replace("\r","").Split('\n');
        List<Node> into=null; Item item=null; Cross cross=null; Search search=null; string kind="";
        var open=new Stack<(List<Node> back,Node node)>();
        void Fail(int r,string why) => throw new FormatException($"CourtScript 第 {r+1} 行：{why}　「{rows[r]}」");
        string[] Words(string t) => t.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
        for(int r=0;r<rows.Length;r++)
        {
            string raw=rows[r].Trim(); if(raw.Length==0 || raw[0]=='#') continue;
            if(raw.StartsWith("==="))
            {
                if(open.Count>0) Fail(r,"前面的分支沒有 @end");
                var w=Words(raw.Substring(3)); kind=w[0]; into=null; item=null; cross=null; search=null; string name=w.Length>1?w[1]:"";
                if(kind=="item") { s.items[name]=item=new Item{id=name}; s.itemOrder.Add(name); }
                else if(kind=="scene") s.scenes[name]=into=new();
                else if(kind=="cross") s.crosses[name]=cross=new Cross{id=name,row=r+1};
                else if(kind=="search") s.searches[name]=search=new Search{id=name};
                else if(kind!="people") Fail(r,"不認得的段落");
                continue;
            }
            if(kind=="item")
            {
                int at=raw.IndexOf(' '); string v=raw.Substring(at+1).Trim();
                switch(raw.Substring(0,at)) { case "name": item.name=v; break; case "icon": item.icon=v; break; case "about": item.about=v; break; case "clue": item.clue=v; break; default: Fail(r,"證物只有 name icon about clue"); break; }
                continue;
            }
            if(kind=="people")
            {
                var p=raw.Split('|'); var w=Key(p[0].Trim()); if(p.Length!=3 || w==Who.None) Fail(r,"人物寫法不對");
                if(!s.people.TryGetValue(w,out var list)) { s.people[w]=list=new(); s.peopleOrder.Add(w); }
                list.Add((p[1].Trim(),p[2].Trim())); continue;
            }
            if(raw.StartsWith("-- "))
            {
                if(open.Count>0) Fail(r,"前面的分支沒有 @end");
                string head=raw.Substring(3).Trim(); var w=Words(head);
                if(cross!=null) switch(w[0])
                {
                    case "before": into=cross.before; break;
                    case "win": into=cross.win; break;
                    case "press": { var l=cross.Find(w[1]); if(l==null) Fail(r,"沒有這一句"); into=l.press; break; }
                    case "again": { var l=cross.Find(w[1]); if(l==null) Fail(r,"沒有這一句"); into=l.again=new(); break; }
                    case "loop": { var lap=new Lap{row=r+1}; cross.laps.Add(lap); into=lap.body; break; }
                    case "later": { var lap=new Lap{after=w[1],row=r+1}; if(cross.Find(w[1])==null) Fail(r,"沒有這一句"); cross.laps.Add(lap); into=lap.body; break; }
                    case "look": { var k=new Look{target=w[1],mark=w.Length>2?w[2][0]:'-'}; cross.looks.Add(k); into=k.body; break; }
                    case "ok": case "near": case "wrong":
                    {
                        var half=head.Substring(w[0].Length).Split(':'); if(half.Length!=2) Fail(r,"要寫「句子 : 證物」");
                        var y=new Reply{verdict=w[0]=="ok"?Verdict.Ok:w[0]=="near"?Verdict.Near:Verdict.Wrong,lines=half[0].Trim().Split(','),items=half[1].Trim().Split(','),row=r+1};
                        cross.replies.Add(y); into=y.body; break;
                    }
                    default: Fail(r,"詰問裡沒有這種段落"); break;
                }
                else if(search!=null) switch(w[0])
                {
                    case "spot": { var p=new Spot{id=w[1]}; p.visits.Add(into=new()); search.spots.Add(p); break; }
                    case "again": { var p=search.Find(w[1]); if(p==null) Fail(r,"沒有這個地點"); p.visits.Add(into=new()); break; }
                    case "part": search.parts[w[1]]=into=new(); break;
                    case "done": into=search.done; break;
                    default: Fail(r,"調查裡沒有這種段落"); break;
                }
                else Fail(r,"這裡不能用 --");
                continue;
            }
            if(raw[0]=='@')
            {
                var w=Words(raw.Substring(1)); string rest=raw.Substring(1+w[0].Length).Trim(); var args=new string[w.Length-1]; Array.Copy(w,1,args,0,args.Length);
                if(cross!=null && into==null)
                {
                    if(w[0]=="title") cross.title=rest; else if(w[0]=="witness") cross.witness=Key(rest); else if(w[0]=="music") cross.music=rest; else if(w[0]=="aim") cross.aim=true; else Fail(r,"詰問開頭沒有這個設定");
                    continue;
                }
                if(search!=null && into==null) { if(w[0]=="goal") search.goal=args; else if(w[0]=="title") search.title=rest; else Fail(r,"調查開頭沒有這個設定"); continue; }
                if(w[0]=="end") { if(open.Count==0) Fail(r,"多出來的 @end"); into=open.Pop().back; continue; }
                if(into==null) Fail(r,"指令不在任何段落裡");
                var n=new Node{cmd=w[0],args=args,rest=rest,row=r+1}; into.Add(n);
                if(w[0] is "choose" or "ask" or "who") { n.options=new(); open.Push((into,n)); into=null; }
                continue;
            }
            if(raw[0]=='*')
            {
                if(open.Count==0) Fail(r,"選項不在分支裡");
                var o=new Option(); string t=raw.Substring(1); if(t.Length>0 && t[0] is '!' or '~' or '-') { o.mark=t[0]; t=t.Substring(1); }
                o.label=t.Trim(); open.Peek().node.options.Add(o); into=o.body; continue;
            }
            int colon=raw.IndexOf('：'); if(colon<0) Fail(r,"看不懂這一行");
            string left=raw.Substring(0,colon), say=raw.Substring(colon+1);
            if(cross!=null && into==null)
            {
                bool hidden=left.EndsWith("?"); cross.lines.Add(new Statement{id=left.TrimEnd('?'),hidden=hidden,text=say,row=r+1}); continue;
            }
            if(into==null) Fail(r,"台詞不在任何段落裡");
            var line=new Node{text=say,row=r+1,id=s.lines.Count}; int bracket=left.IndexOf('('); string whoKey=bracket<0?left:left.Substring(0,bracket); line.who=Key(whoKey);
            if(line.who==Who.None) Fail(r,"不認得說話的人");
            if(bracket>=0)
            {
                var tags=new List<string>(left.Substring(bracket+1).TrimEnd(')').Split(',')); int first=0;
                if(line.who is not (Who.Bear or Who.Fog or Who.Crowd)) { if(Face(line.who,tags[0])<0) Fail(r,"沒有這個表情 "+tags[0]); line.face=tags[0]; first=1; }
                var acts=new List<string>(); for(int i=first;i<tags.Count;i++) { if(!Acts.Contains(tags[i])) Fail(r,"沒有這個動作 "+tags[i]); acts.Add(tags[i]); }
                line.acts=acts.ToArray(); line.thought=line.who==Who.Bear && acts.Contains("想");
            }
            s.lines.Add(line); into.Add(line);
        }
        if(open.Count>0) throw new FormatException("CourtScript 最後的分支沒有 @end");
        return s;
    }
}

/// 到目前為止拿到的證物與人物資料。
internal sealed class CourtFile
{
    internal readonly CourtScript script; internal readonly List<string> items=new(); internal readonly HashSet<string> turned=new(); internal readonly Dictionary<Who,int> people=new(); internal readonly List<Who> met=new();
    internal CourtFile(CourtScript s) => script=s;
    internal bool Give(string id) { if(items.Contains(id)) return false; items.Add(id); return true; }
    internal void Meet(Who w) { if(people.TryGetValue(w,out int n)) people[w]=Math.Min(n+1,script.people[w].Count-1); else { people[w]=0; met.Add(w); } }
    /// 不演出，只把會留下來的東西記進去。從某一章或某個接續點開始時，前面的劇情就這樣帶過。
    internal void Absorb(Node n)
    {
        if(n.Line) return;
        switch(n.cmd)
        {
            case "give": Give(n.args[0]); break;
            case "inspect": foreach(var a in n.args) { Give(a); turned.Add(a); } break;
            case "meet": Meet(CourtScript.Key(n.args[0])); break;
            case "choose": case "ask": case "who": foreach(var o in n.options) if(o.mark=='!') foreach(var m in o.body) Absorb(m); break;
            case "cross": { var c=script.crosses[n.args[0]]; foreach(var y in c.replies) if(y.verdict==Verdict.Ok) { foreach(var m in y.body) Absorb(m); break; } foreach(var m in c.win) Absorb(m); break; }
            case "search": { var h=script.searches[n.args[0]]; foreach(var p in h.spots) foreach(var m in p.visits[0]) Absorb(m); foreach(var p in h.parts.Values) foreach(var m in p) Absorb(m); foreach(var m in h.done) Absorb(m); break; }
        }
    }
}

/// 一段詰問的進行狀況：現在看得到哪幾句、講完幾輪、出示證物之後該有什麼反應。
internal sealed class CrossRun
{
    internal readonly Cross cross; internal readonly List<Statement> seen=new(); internal int at, laps; internal readonly HashSet<string> pressed=new();
    readonly HashSet<string> revealed=new(); readonly Dictionary<string,int> turns=new(); string lapSet="";
    internal CrossRun(Cross c) { cross=c; foreach(var l in c.lines) if(!l.hidden) seen.Add(l); }
    internal Statement Now => seen[at];

    /// 往下一句。已經是最後一句時回傳 true，這時要先切回辯方席，再從第一句開始。
    internal bool Next() { if(at<seen.Count-1) { at++; return false; } at=0; laps++; return true; }
    internal bool Prev() { if(at==0) return false; at--; return true; }

    /// 每一輪換一組話；三組都講過之後，從第二組開始輪流。追問出新證詞之後改用另一組。
    internal List<Node> Interlude()
    {
        string set=""; foreach(var l in cross.laps) if(l.after!=null && revealed.Contains(l.after)) set=l.after;
        if(set!=lapSet) { lapSet=set; laps=1; }
        var pool=new List<Lap>(); foreach(var l in cross.laps) if((l.after??"")==set) pool.Add(l);
        int n=laps-1; if(n>=pool.Count) n=1+(n-pool.Count)%(pool.Count-1);
        return pool[n].body;
    }

    internal List<Node> Press() { var l=Now; bool first=pressed.Add(l.id); return first || l.again==null?l.press:l.again; }

    /// 把一句換成（或加上）追問出來的新證詞。
    internal bool Reveal(string id,string instead=null)
    {
        if(!revealed.Add(id)) return false;
        var l=cross.Find(id); int k=instead==null?at+1:seen.FindIndex(x=>x.id==instead); if(instead!=null) seen.RemoveAt(k);
        seen.Insert(k,l); at=k; return true;
    }

    static bool Has(string[] list,string id) => Array.IndexOf(list,id)>=0;
    static int Weight(Reply y,string line,string item) => (Has(y.lines,line)?2:Has(y.lines,"*")?0:-9)+(Has(y.items,item)?4:Has(y.items,"*")?0:-9);
    internal Reply Best(string line,string item,bool turn=false)
    {
        int best=-1; var tied=new List<Reply>();
        foreach(var y in cross.replies) { int w=Weight(y,line,item); if(w<0 || w<best) continue; if(w>best) { best=w; tied.Clear(); } tied.Add(y); }
        if(tied.Count==0) return null; if(tied.Count==1 || !turn) return tied[0];
        turns.TryGetValue(item,out int n); turns[item]=n+1; return tied[n%tied.Count];
    }
    internal Reply Present(string item) => Best(Now.id,item,true);
}
}
