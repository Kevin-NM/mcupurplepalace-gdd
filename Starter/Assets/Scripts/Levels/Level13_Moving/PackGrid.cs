using System;
using System.Collections.Generic;
using UnityEngine;

namespace MingChuan.Level13_Moving
{
/// 放不進去的原因。Fits 以外都不能放。
internal enum Stop { Fits, TooLong, TooHigh, Fragile, Cat, Tipped, Fog, Melt, Late }

/// 證明程式用：關掉其中一條規則，看看題目會不會變。遊戲裡永遠是 None。
[Flags] internal enum Off { None=0, Soft=1, Nest=2, Heat=4, Late=8, Balance=16, Fog=32, Fragile=64 }

/// 一次「從上面直直放下去」的結果：停在哪裡、佔哪幾格、被誰擋住。
internal struct Drop
{
    internal Stop stop;
    internal Vector3Int origin;
    internal Vector3Int[] cells;
    internal int blocker;       // 擋住的那一件，沒有就是 -1
    internal int into;          // 塞進哪一件裡面，沒有就是 -1
    internal List<int> press;   // 會被壓扁的軟東西
    internal bool Ok => stop==Stop.Fits;
}

/// 紙箱的格子（x 右、y 上、z 前）。純資料，不碰物理。
/// 家當從箱口直直往下掉，碰到箱底或別的東西就停；整件要在箱口以下。
/// 　易碎品、宿貓、紫霧的正上方那一格不能有東西；直立品不能倒。
/// 　軟的東西站兩格高，被重的東西壓到就扁成一格；重的拿走會彈回來。
/// 　有開口的東西開口朝上時，小東西可以整件塞進去，不佔格子。
/// 　熱的和冰的不能面貼面。車廂裡先下車的，前面和上面不能有晚下車的。
/// 　紫霧佔一格：旁邊一放東西就往空的那邊躲，四面都沒得躲就噗一聲散掉。
internal sealed class PackGrid
{
    internal const int Empty=0, CatCell=-1, FogCell=-2, WallCell=-3;
    static readonly Vector3Int[] Flat={new(1,0,0),new(-1,0,0),new(0,0,1),new(0,0,-1)};
    internal readonly int W, H, D;
    readonly int[,,] cell;                       // 0 空、負數見上、n 是第 n-1 件家當
    readonly Thing[] things;
    internal readonly Off off;
    internal readonly Vector3Int[][] placed;     // 每件家當佔的格子，沒放就是 null
    internal readonly bool[] pressed;            // 軟的東西現在是不是扁的
    readonly int[] inside;                       // 塞在哪一件裡面，-1 是沒有
    readonly Vector3Int[] mouth;                 // 開口那一格（y 是 -1 代表開口沒朝上）
    internal readonly List<Vector3Int> fog=new();
    readonly List<Vector3Int> den=new();         // 紫霧一開始待的地方
    internal readonly List<(Vector3Int from,Vector3Int to,bool gone)> fogMoves=new();   // 上一次放下之後紫霧怎麼動，畫面用

    internal PackGrid(PackBox b,Off rules=Off.None)
    {
        W=b.w; H=b.h; D=b.d; off=rules; things=b.things; int n=things.Length;
        cell=new int[W,H,D]; placed=new Vector3Int[n][]; pressed=new bool[n]; inside=new int[n]; mouth=new Vector3Int[n];
        for(int i=0;i<n;i++) inside[i]=-1;
        foreach(var c in b.wall) cell[c.x,c.y,c.z]=WallCell;
        foreach(var c in b.cat) cell[c.x,c.y,c.z]=CatCell;
        if((off&Off.Fog)==0) foreach(var c in b.fog) { cell[c.x,c.y,c.z]=FogCell; fog.Add(c); den.Add(c); }
    }

    internal PackGrid(PackGrid o)
    {
        W=o.W; H=o.H; D=o.D; off=o.off; things=o.things; cell=(int[,,])o.cell.Clone(); placed=(Vector3Int[][])o.placed.Clone();
        pressed=(bool[])o.pressed.Clone(); inside=(int[])o.inside.Clone(); mouth=(Vector3Int[])o.mouth.Clone(); fog.AddRange(o.fog); den.AddRange(o.den);
    }

    bool On(Off rule) => (off&rule)==0;
    internal int At(Vector3Int c) => cell[c.x,c.y,c.z];
    internal bool Inside(Vector3Int c) => c.x>=0 && c.y>=0 && c.z>=0 && c.x<W && c.y<H && c.z<D;
    internal int Host(int id) => inside[id];
    internal int Guest(int id) => Array.IndexOf(inside,id);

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
    internal static bool Upright(Quaternion q) => (q*Vector3.up).y>.9f;

    /// 第 id 件轉成 q，最小角放在 x、z 這一欄，會停在哪裡、能不能放。
    internal Drop Try(int id,Quaternion q,int x,int z)
    {
        var t=things[id]; var shape=Turn(t.cells,q); var size=Size(shape);
        var r=new Drop{blocker=-1,into=-1,cells=new Vector3Int[shape.Length]};
        if(size.x>W || size.z>D)
        {
            r.stop=Stop.TooLong; r.origin=new Vector3Int(x,H,z); Move(shape,r.origin,r.cells);
            return r;
        }
        int y=Fall(shape,x,H,z,null);
        // 重的東西把底下軟的壓扁，再往下沉一格
        while(t.heavy && On(Off.Soft))
        {
            var soft=new List<int>(r.press??new List<int>());
            foreach(var c in shape)
            {
                var u=new Vector3Int(x+c.x,y+c.y-1,z+c.z); if(u.y<0 || u.y>=H) continue;
                int v=At(u)-1; if(v>=0 && things[v].soft && !pressed[v] && !soft.Contains(v) && Height(placed[v])==2 && Bare(v)) soft.Add(v);
            }
            if(soft.Count==(r.press?.Count??0)) break;
            int lower=Fall(shape,x,y,z,soft); if(lower==y) break;
            y=lower; r.press=soft;
        }
        r.origin=new Vector3Int(x,y,z); Move(shape,r.origin,r.cells); r.stop=Stop.Fits;
        // 小東西剛好對到開口：塞進去
        if(t.stuff && On(Off.Nest) && shape.Length==1 && y>0)
        {
            int host=At(new Vector3Int(x,y-1,z))-1;
            if(host>=0 && things[host].pocket.HasValue && Guest(host)<0 && mouth[host]==new Vector3Int(x,y-1,z)) { r.into=host; r.origin=mouth[host]; r.cells[0]=mouth[host]; return r; }
        }
        foreach(var c in r.cells)
        {
            var under=c+Vector3Int.down;
            if(under.y<0 || under.y>=H || Array.IndexOf(r.cells,under)>=0) continue;
            int u=At(under);
            if(u==CatCell) r.stop=Stop.Cat;
            else if(u==FogCell && r.stop!=Stop.Cat) r.stop=Stop.Fog;
            else if(u>0 && things[u-1].fragile && On(Off.Fragile) && r.stop==Stop.Fits) { r.stop=Stop.Fragile; r.blocker=u-1; }
        }
        if(r.stop==Stop.Fits && y+size.y>H) r.stop=Stop.TooHigh;
        if(r.stop==Stop.Fits && t.upright && !Upright(q)) r.stop=Stop.Tipped;
        if(r.stop==Stop.Fits && t.heat!=0 && On(Off.Heat))
            foreach(var c in r.cells) foreach(var n in Six) { var p=c+n; if(!Inside(p)) continue; int u=At(p)-1; if(u>=0 && things[u].heat==-t.heat && !(r.press!=null && r.press.Contains(u) && !Under(u,p))) { r.stop=Stop.Melt; r.blocker=u; } }
        if(r.stop==Stop.Fits && t.stop>0 && On(Off.Late)) { r.blocker=Late(t.stop,r.cells); if(r.blocker>=0) r.stop=Stop.Late; }
        return r;
    }
    static readonly Vector3Int[] Six={new(1,0,0),new(-1,0,0),new(0,1,0),new(0,-1,0),new(0,0,1),new(0,0,-1)};
    static void Move(Vector3Int[] shape,Vector3Int by,Vector3Int[] to) { for(int i=0;i<shape.Length;i++) to[i]=shape[i]+by; }
    static int Height(Vector3Int[] cells) { int a=99,b=0; foreach(var c in cells) { a=Math.Min(a,c.y); b=Math.Max(b,c.y); } return b-a+1; }
    static int Base(Vector3Int[] cells) { int a=99; foreach(var c in cells) a=Math.Min(a,c.y); return a; }
    bool Under(int id,Vector3Int p) => p.y==Base(placed[id]);

    /// 車門在 z=0 那一面：早下車的東西，前面和上面不能有晚下車的。回傳卡住的那一件。
    int Late(int stop,Vector3Int[] cells)
    {
        foreach(var c in cells)
        {
            for(int z=0;z<c.z;z++) { int u=cell[c.x,c.y,z]-1; if(u>=0 && things[u].stop>stop) return u; }
            for(int z=c.z+1;z<D;z++) { int u=cell[c.x,c.y,z]-1; if(u>=0 && things[u].stop>0 && things[u].stop<stop) return u; }
            for(int y=0;y<c.y;y++) { int u=cell[c.x,y,c.z]-1; if(u>=0 && things[u].stop>0 && things[u].stop<stop) return u; }
        }
        return -1;
    }

    int Fall(Vector3Int[] shape,int x,int y,int z,List<int> flat)
    {
        while(y>0 && Free(shape,x,y-1,z,flat)) y--;
        return y;
    }

    bool Free(Vector3Int[] shape,int x,int y,int z,List<int> flat)
    {
        foreach(var c in shape)
        {
            if(y+c.y>=H) continue; int u=cell[x+c.x,y+c.y,z+c.z]; if(u==Empty) continue;
            if(flat!=null && u>0 && flat.Contains(u-1) && y+c.y>Base(placed[u-1])) continue;
            return false;
        }
        return true;
    }

    /// 這件的正上方（整欄）有沒有別的東西。
    bool Bare(int id)
    {
        foreach(var c in placed[id]) for(int y=c.y+1;y<H;y++) { int u=cell[c.x,y,c.z]; if(u!=Empty && u!=id+1) return false; }
        return true;
    }

    internal void Place(int id,Quaternion q,Drop d)
    {
        fogMoves.Clear();
        if(d.press!=null) foreach(int s in d.press) Press(s,true);
        placed[id]=d.cells; inside[id]=d.into; mouth[id]=new Vector3Int(0,-1,0);
        if(d.into>=0) return;
        foreach(var c in d.cells) cell[c.x,c.y,c.z]=id+1;
        if(things[id].pocket.HasValue && Upright(q))
        {
            // 開口跟著轉：找出它在箱子裡是哪一格
            int at=Array.IndexOf(things[id].cells,things[id].pocket.Value); mouth[id]=d.cells[at];
        }
        Scare(d.cells);
    }

    void Press(int id,bool flat)
    {
        int low=Base(placed[id]); var l=new List<Vector3Int>();
        if(flat) { foreach(var c in placed[id]) if(c.y==low) l.Add(c); else cell[c.x,c.y,c.z]=Empty; }
        else foreach(var c in placed[id]) { l.Add(c); var up=c+Vector3Int.up; l.Add(up); cell[up.x,up.y,up.z]=id+1; }
        placed[id]=l.ToArray(); pressed[id]=flat;
    }

    /// 拿走一件。軟的東西頭上沒東西了就彈回來。
    internal void Lift(int id)
    {
        fogMoves.Clear();
        if(inside[id]>=0) { inside[id]=-1; placed[id]=null; return; }
        foreach(var c in placed[id]) cell[c.x,c.y,c.z]=Empty;
        placed[id]=null; pressed[id]=false;
        for(int k=0;k<fog.Count;k++) { var a=fog[k]; var b=Sink(a); if(a!=b) { Put(k,b); fogMoves.Add((a,b,false)); } }
        for(int s=0;s<things.Length;s++) if(pressed[s] && Bare(s)) Press(s,false);
        // 箱子又空了：紫霧溜回原來的角落
        if(fog.Count>0 && PlacedCount==0) { var back=den.FindAll(c => At(c)==Empty || At(c)==FogCell); foreach(var f in fog) cell[f.x,f.y,f.z]=Empty; for(int k=0;k<fog.Count;k++) { var a=fog[k]; fog[k]=back[k]; if(a!=back[k]) fogMoves.Add((a,back[k],false)); } foreach(var f in fog) cell[f.x,f.y,f.z]=FogCell; }
    }

    void Put(int k,Vector3Int to) { var a=fog[k]; cell[a.x,a.y,a.z]=Empty; cell[to.x,to.y,to.z]=FogCell; fog[k]=to; }
    Vector3Int Sink(Vector3Int c) { while(c.y>0 && At(c+Vector3Int.down)==Empty) c+=Vector3Int.down; return c; }

    /// 剛放下的東西碰到紫霧：往離它最遠的空格躲，沒得躲就散掉。
    void Scare(Vector3Int[] by)
    {
        for(int k=0;k<fog.Count;k++)
        {
            var a=fog[k]; bool touched=false;
            foreach(var c in by) foreach(var s in Flat) touched|=c+s==a;
            if(!touched) continue;
            Vector3Int best=a; int far=-1;
            foreach(var s in Flat)
            {
                var p=a+s; if(!Inside(p) || At(p)!=Empty) continue;
                int near=99; foreach(var c in by) near=Math.Min(near,Math.Abs(c.x-p.x)+Math.Abs(c.z-p.z)+Math.Abs(c.y-p.y));
                if(near>far) { far=near; best=p; }
            }
            if(far<0) { cell[a.x,a.y,a.z]=Empty; fog.RemoveAt(k--); fogMoves.Add((a,a,true)); continue; }
            Put(k,best); var down=Sink(best); if(down!=best) Put(k,down); fogMoves.Add((a,fog[k],false));
        }
    }

    /// 要直直往上拿出來，正上方不能有別的家當，裡面也不能塞著東西。回傳擋住的那一件，沒有就是 -1。
    internal int Above(int id)
    {
        int guest=Guest(id); if(guest>=0) return guest;
        int me=inside[id]>=0?inside[id]+1:id+1;
        foreach(var c in placed[id])
            for(int y=c.y+1;y<H;y++) { int u=cell[c.x,y,c.z]; if(u>0 && u!=me) return u-1; }
        return -1;
    }

    internal int PlacedCount { get { int n=0; foreach(var p in placed) if(p!=null) n++; return n; } }

    /// 左半邊與右半邊現在各有多重（每格重量加起來，中線上的不算）。
    internal (int left,int right) Sides()
    {
        int l=0, r=0;
        for(int i=0;i<placed.Length;i++) if(placed[i]!=null) foreach(var c in placed[i]) { int m=things[i].mass; if(pressed[i]) m*=2; if(c.x*2+1<W) l+=m; else if(c.x*2+1>W) r+=m; }
        return (l,r);
    }

    /// 宿貓正上方那一格算「留給貓的空間」，不必填滿。
    internal bool CatAir(Vector3Int c) => c.y>0 && At(c)==Empty && At(c+Vector3Int.down)==CatCell;

    internal bool LayerFull(int y)
    {
        bool any=false;
        for(int x=0;x<W;x++) for(int z=0;z<D;z++)
        {
            var c=new Vector3Int(x,y,z);
            if(At(c)>0) any=true; else if(At(c)==FogCell || At(c)==Empty && !CatAir(c)) return false;
        }
        return any;
    }

    internal List<Vector3Int> Gaps()
    {
        var l=new List<Vector3Int>();
        for(int y=0;y<H;y++) for(int x=0;x<W;x++) for(int z=0;z<D;z++) { var c=new Vector3Int(x,y,z); if(At(c)==Empty && !CatAir(c)) l.Add(c); }
        return l;
    }

    /// 除了送人的那一件都進箱了、沒有紫霧、左右也平。
    internal bool Done(PackBox b,int given)
    {
        for(int i=0;i<placed.Length;i++) if(placed[i]==null && i!=given) return false;
        if(b.Gives && given<0 || fog.Count>0) return false;
        return Level(b);
    }
    internal bool Level(PackBox b) { if(b.balance<0 || !On(Off.Balance)) return true; var (l,r)=Sides(); return Math.Abs(l-r)<=b.balance; }

    /// 找順序時用來認出「一樣的局面」。
    internal string Key()
    {
        var s=new System.Text.StringBuilder(); for(int i=0;i<placed.Length;i++) s.Append(placed[i]==null?'0':pressed[i]?'2':'1');
        foreach(var f in fog) s.Append(f.x).Append(f.y).Append(f.z); return s.ToString();
    }
}
}
