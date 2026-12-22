using System;
using System.Collections.Generic;
using UnityEngine;

namespace MingChuan.Level13_Moving
{
/// 放不進去的原因。Fits 以外都不能放。
internal enum Stop { Fits, TooLong, TooHigh, Fragile, Cat, Tipped }

/// 一次「從上面直直放下去」的結果：停在哪裡、佔哪幾格、被誰擋住。
internal struct Drop
{
    internal Stop stop;
    internal Vector3Int origin;
    internal Vector3Int[] cells;
    internal int blocker;       // 被壓到的家當編號，沒有就是 -1
    internal bool Ok => stop==Stop.Fits;
}

/// 紙箱的格子（x 右、y 上、z 前）。純資料，不碰物理：
/// 家當從箱口直直往下掉，碰到箱底或別的東西就停；易碎品與宿貓的正上方那一格不能有東西；直立品不能倒；整件要在箱口以下。
internal sealed class PackGrid
{
    internal const int Empty=0, CatCell=-1;
    internal readonly int W, H, D;
    readonly int[,,] cell;                       // 0 空、-1 宿貓、n 是第 n-1 件家當
    readonly bool[] fragile;
    internal readonly Vector3Int[][] placed;     // 每件家當佔的格子，沒放就是 null

    internal PackGrid(int w,int h,int d,Vector3Int[] cat,bool[] fragileThings)
    {
        W=w; H=h; D=d; cell=new int[w,h,d]; fragile=fragileThings; placed=new Vector3Int[fragileThings.Length][];
        foreach(var c in cat) cell[c.x,c.y,c.z]=CatCell;
    }

    internal PackGrid(PackGrid o)
    {
        W=o.W; H=o.H; D=o.D; cell=(int[,,])o.cell.Clone(); fragile=o.fragile; placed=(Vector3Int[][])o.placed.Clone();
    }

    internal int At(Vector3Int c) => cell[c.x,c.y,c.z];
    internal bool Inside(Vector3Int c) => c.x>=0 && c.y>=0 && c.z>=0 && c.x<W && c.y<H && c.z<D;

    /// 轉過之後的格子，最小角移到 (0,0,0)。
    internal static Vector3Int[] Turn(Vector3Int[] cells,Quaternion q)
    {
        var o=new Vector3Int[cells.Length]; var low=new Vector3Int(99,99,99);
        for(int i=0;i<o.Length;i++) { o[i]=Vector3Int.RoundToInt(q*(Vector3)cells[i]); low=Vector3Int.Min(low,o[i]); }
        for(int i=0;i<o.Length;i++) o[i]-=low;
        return o;
    }

    internal static Vector3Int Size(Vector3Int[] shape)
    {
        var m=Vector3Int.zero;
        foreach(var c in shape) m=Vector3Int.Max(m,c);
        return m+Vector3Int.one;
    }

    /// shape 是轉好的格子；x、z 是最小角要放的欄位。tipped 是直立品現在歪著。
    internal Drop Try(Vector3Int[] shape,int x,int z,bool tipped)
    {
        var size=Size(shape); var r=new Drop{blocker=-1,cells=new Vector3Int[shape.Length]};
        if(size.x>W || size.z>D)
        {
            r.stop=Stop.TooLong; r.origin=new Vector3Int(x,H,z);
            for(int i=0;i<shape.Length;i++) r.cells[i]=shape[i]+r.origin;
            return r;
        }
        int y=H;
        while(y>0 && Free(shape,x,y-1,z)) y--;
        r.origin=new Vector3Int(x,y,z);
        for(int i=0;i<shape.Length;i++) r.cells[i]=shape[i]+r.origin;
        r.stop=Stop.Fits;
        foreach(var c in r.cells)
        {
            var under=c+Vector3Int.down;
            if(under.y<0 || under.y>=H || Array.IndexOf(r.cells,under)>=0) continue;
            int u=At(under);
            if(u==CatCell) r.stop=Stop.Cat;
            else if(u>0 && fragile[u-1] && r.stop!=Stop.Cat) { r.stop=Stop.Fragile; r.blocker=u-1; }
        }
        if(r.stop==Stop.Fits && y+size.y>H) r.stop=Stop.TooHigh;
        if(r.stop==Stop.Fits && tipped) r.stop=Stop.Tipped;
        return r;
    }

    bool Free(Vector3Int[] shape,int x,int y,int z)
    {
        foreach(var c in shape) if(y+c.y<H && cell[x+c.x,y+c.y,z+c.z]!=Empty) return false;
        return true;
    }

    internal void Place(int id,Vector3Int[] cells)
    {
        placed[id]=cells;
        foreach(var c in cells) cell[c.x,c.y,c.z]=id+1;
    }

    internal void Lift(int id)
    {
        foreach(var c in placed[id]) cell[c.x,c.y,c.z]=Empty;
        placed[id]=null;
    }

    /// 要直直往上拿出來，正上方不能有別的家當。回傳擋住的那一件，沒有就是 -1。
    internal int Above(int id)
    {
        foreach(var c in placed[id])
            for(int y=c.y+1;y<H;y++) { int u=cell[c.x,y,c.z]; if(u>0 && u!=id+1) return u-1; }
        return -1;
    }

    internal int PlacedCount { get { int n=0; foreach(var p in placed) if(p!=null) n++; return n; } }

    /// 宿貓正上方那一格算「留給貓的空間」，不必填滿。
    internal bool CatAir(Vector3Int c) => c.y>0 && At(c)==Empty && At(c+Vector3Int.down)==CatCell;

    internal bool LayerFull(int y)
    {
        bool any=false;
        for(int x=0;x<W;x++) for(int z=0;z<D;z++)
        {
            var c=new Vector3Int(x,y,z);
            if(At(c)>0) any=true; else if(At(c)==Empty && !CatAir(c)) return false;
        }
        return any;
    }

    internal List<Vector3Int> Gaps()
    {
        var l=new List<Vector3Int>();
        for(int y=0;y<H;y++) for(int x=0;x<W;x++) for(int z=0;z<D;z++) { var c=new Vector3Int(x,y,z); if(At(c)==Empty && !CatAir(c)) l.Add(c); }
        return l;
    }
}

/// 一步：第幾件、轉成什麼角度、放在哪幾格。
internal struct Step { internal int id; internal Quaternion turn; internal Vector3Int[] cells; }

/// 用同一套規則找解。提示與測試都用它，也用來證明每一題有解。
/// 先列出能把箱子裝完的擺法，再用 PackGrid.Try 真的從上面一件一件放一次，確認順序可行。
internal sealed class PackSolver
{
    sealed class Spot { internal ulong mask, ban; internal Quaternion turn; internal Vector3Int[] cells; }
    readonly PackGrid start;
    readonly PackBox box;
    readonly int[] left;
    readonly List<Spot>[][] byLow;
    readonly int n, first;
    readonly ulong full, blocked;
    readonly System.Diagnostics.Stopwatch clock=new();
    double limit;
    internal long nodes;
    internal bool timedOut;
    internal int count;
    List<Step> answer;
    int want=1;

    /// 24 種方向，同一形狀只留一個。yawOnly 只給水平轉的四種（拿來證明題目真的要用三個軸）。
    internal static List<Quaternion> Turns(Vector3Int[] cells,bool yawOnly,Quaternion from)
    {
        var o=new List<Quaternion>(); var seen=new HashSet<string>();
        for(int a=0;a<(yawOnly?1:6);a++) for(int b=0;b<4;b++)
        {
            var tip=a switch{0=>Quaternion.identity,1=>Quaternion.Euler(90,0,0),2=>Quaternion.Euler(180,0,0),3=>Quaternion.Euler(270,0,0),4=>Quaternion.Euler(0,0,90),_=>Quaternion.Euler(0,0,270)};
            var q=Quaternion.Euler(0,90*b,0)*tip*from;
            var s=PackGrid.Turn(cells,q); Array.Sort(s,(p,r)=>p.x!=r.x?p.x-r.x:p.y!=r.y?p.y-r.y:p.z-r.z);
            if(seen.Add(string.Join("|",s))) o.Add(q);
        }
        return o;
    }

    static int Low(ulong m) { int i=0; while((m&1)==0) { m>>=1; i++; } return i; }
    ulong Bit(Vector3Int c) => 1UL<<(c.y*box.w*box.d+c.z*box.w+c.x);

    internal PackSolver(PackBox b,PackGrid now,int prefer=-1,bool yawOnly=false)
    {
        box=b; start=new PackGrid(now); first=prefer; n=b.w*b.h*b.d; full=n==64?~0UL:(1UL<<n)-1;
        var l=new List<int>(); for(int i=0;i<b.things.Length;i++) if(start.placed[i]==null) l.Add(i);
        left=l.ToArray(); byLow=new List<Spot>[b.things.Length][];
        for(int x=0;x<b.w;x++) for(int y=0;y<b.h;y++) for(int z=0;z<b.d;z++)
        {
            var c=new Vector3Int(x,y,z); int u=start.At(c);
            if(u!=0 || start.CatAir(c)) blocked|=Bit(c);
            else if(y>0) { int v=start.At(c+Vector3Int.down); if(v>0 && b.things[v-1].fragile) blocked|=Bit(c); }
        }
        foreach(int i in left)
        {
            var t=b.things[i]; byLow[i]=new List<Spot>[n]; for(int k=0;k<n;k++) byLow[i][k]=new List<Spot>();
            var from=yawOnly?t.pose:Quaternion.identity;
            foreach(var q in Turns(t.cells,yawOnly || t.upright,from))
            {
                var s=PackGrid.Turn(t.cells,q); var z=PackGrid.Size(s);
                for(int x=0;x+z.x<=b.w;x++) for(int y=0;y+z.y<=b.h;y++) for(int w=0;w+z.z<=b.d;w++)
                {
                    var p=new Spot{turn=q,cells=new Vector3Int[s.Length]};
                    for(int k=0;k<s.Length;k++) { p.cells[k]=s[k]+new Vector3Int(x,y,w); p.mask|=Bit(p.cells[k]); }
                    if((p.mask&blocked)!=0) continue;
                    if(t.fragile) foreach(var c in p.cells) if(c.y+1<b.h && Array.IndexOf(p.cells,c+Vector3Int.up)<0) p.ban|=Bit(c+Vector3Int.up);
                    // 頭上已經有東西的位置，直直放是放不進去的
                    bool bad=false; foreach(var c in p.cells) for(int up=c.y+1;up<b.h;up++) bad|=start.At(new Vector3Int(c.x,up,c.z))!=0;
                    if(!bad) byLow[i][Low(p.mask)].Add(p);
                }
            }
        }
    }

    /// 回傳依放下順序排好的步驟；沒有解或超時回傳 null（timedOut 分辨）。
    internal List<Step> Solve(double seconds=3) { want=1; Run(seconds); return answer; }
    internal int Count(int atMost,double seconds) { want=atMost; Run(seconds); return count; }

    void Run(double seconds)
    {
        limit=seconds; clock.Restart(); nodes=0; count=0; answer=null; timedOut=false;
        int need=0; foreach(int i in left) need+=box.things[i].cells.Length;
        int room=0; for(int k=0;k<n;k++) if((blocked>>k&1)==0) room++;
        if(room>=need) Go(blocked,0,(1<<box.things.Length)-1-Mask(),room-need,new List<(int,Spot)>());
    }
    int Mask() { int m=0; for(int i=0;i<box.things.Length;i++) if(start.placed[i]!=null) m|=1<<i; return m; }

    void Go(ulong used,ulong ban,int rest,int slack,List<(int id,Spot spot)> path)
    {
        if(timedOut || count>=want) return;
        if((++nodes&1023)==0 && clock.Elapsed.TotalSeconds>limit) { timedOut=true; return; }
        if(rest==0) { var s=Order(path); if(s!=null) { count++; answer??=s; } return; }
        ulong free=~used&full;
        if(free==0) return;
        int low=Low(free); ulong covered=0;
        foreach(var p in path) covered|=p.spot.mask;
        foreach(int i in left)
        {
            if((rest>>i&1)==0) continue;
            foreach(var p in byLow[i][low])
            {
                if((p.mask&used)!=0 || (p.mask&ban)!=0 || (p.ban&covered)!=0) continue;
                path.Add((i,p)); Go(used|p.mask,ban|p.ban,rest&~(1<<i),slack,path); path.RemoveAt(path.Count-1);
                if(timedOut || count>=want) return;
            }
        }
        if(slack>0) Go(used|1UL<<low,ban,rest,slack-1,path);
    }

    /// 真的照規則放一次：每一步都要剛好停在該停的位置。
    List<Step> Order(List<(int id,Spot spot)> path)
    {
        var g=new PackGrid(start); var todo=new List<(int id,Spot spot)>(path); var o=new List<Step>();
        todo.Sort((a,b)=>(b.id==first?1:0)-(a.id==first?1:0));
        while(todo.Count>0)
        {
            bool moved=false;
            for(int k=0;k<todo.Count;k++)
            {
                var (id,s)=todo[k]; var shape=PackGrid.Turn(box.things[id].cells,s.turn); var low=s.cells[0]-shape[0];
                var r=g.Try(shape,low.x,low.z,false);
                if(!r.Ok || r.origin!=low) continue;
                g.Place(id,r.cells); o.Add(new Step{id=id,turn=s.turn,cells=r.cells}); todo.RemoveAt(k); moved=true; break;
            }
            if(!moved) return null;
        }
        return o;
    }
}
}
