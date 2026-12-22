using System;
using System.Collections.Generic;

namespace MingChuan.Level01_Info
{
/// 場上東西的種類。前四個是主詞，接著是「是」與四個屬性，最後四個是真的東西，順序和主詞一樣。
internal enum Kind : byte { WordBear, WordFog, WordDoor, WordBox, Is, Me, Stop, Win, Push, Bear, Fog, Door, Box }
[Flags] internal enum Power : byte { None=0, Me=1, Stop=2, Win=4, Push=8 }

/// 一個字塊或一個東西。pinned 是釘在稿紙上的字，推不動，但一樣算數。
internal readonly struct Piece
{
    internal readonly Kind kind; internal readonly bool pinned;
    internal Piece(Kind kind,bool pinned) { this.kind=kind; this.pinned=pinned; }
    internal bool Word => kind<Kind.Bear;
    internal int Noun => kind<Kind.Is?(int)kind:kind>=Kind.Bear?(int)kind-(int)Kind.Bear:-1;
    internal Power Gives => kind>Kind.Is && kind<Kind.Bear?(Power)(1<<((int)kind-(int)Kind.Me)):Power.None;
}

/// 一句成立的規則：從 cell 開始的三格，down 是直排。
internal readonly struct Sentence : IEquatable<Sentence>
{
    internal readonly int noun; internal readonly Power power; internal readonly int cell; internal readonly bool down;
    internal Sentence(int noun,Power power,int cell,bool down) { this.noun=noun; this.power=power; this.cell=cell; this.down=down; }
    internal string Text => WordRules.Glyph[noun]+"是"+WordRules.Glyph[4+WordRules.Index(power)+1];
    public bool Equals(Sentence o) => noun==o.noun && power==o.power && cell==o.cell && down==o.down;
}

/// 這一步裡一個東西的移動。shoved 是被推的，不是自己走的。
internal readonly struct Shift { internal readonly int piece, from, to; internal readonly bool shoved; internal Shift(int piece,int from,int to,bool shoved) { this.piece=piece; this.from=from; this.to=to; this.shoved=shoved; } }

/// 01《語法改寫室》的全部規則，不依賴 Unity。遊戲、求解器與測試都用這一份。
/// 格子由左到右、由上到下編號。at[i] 是第 i 個東西所在的格子。
internal sealed class WordRules
{
    internal static readonly string[] Glyph={"熊","霧","門","箱","是","我","停","贏","推"};
    internal static readonly (int x,int y)[] Ways={(0,-1),(1,0),(0,1),(-1,0)};          // 上、右、下、左
    internal static int Index(Power p) => p switch{Power.Me=>0,Power.Stop=>1,Power.Win=>2,_=>3};

    internal readonly int w, h;
    internal readonly bool[] wall;
    internal readonly Piece[] pieces;
    internal byte[] at;
    internal readonly Power[] powers=new Power[4];      // 每個主詞現在有哪些屬性
    internal readonly List<Sentence> sentences=new();
    internal readonly List<Shift> shifts=new();         // 上一步的移動，給畫面用
    readonly int[] wordAt;                              // 每格的字塊編號，沒有是 -1。字塊不會疊在一起
    readonly bool[] stamped;

    WordRules(int w,int h,bool[] wall,Piece[] pieces,byte[] at)
    {
        this.w=w; this.h=h; this.wall=wall; this.pieces=pieces; this.at=at; wordAt=new int[w*h]; stamped=new bool[pieces.Length]; Read();
    }

    /// 每格一個記號，用空白分開。字就是字塊，b f d x 是熊、霧、門、箱，# 是機櫃，. 是空格；加 ! 是釘住，用 + 疊在同一格。
    internal static WordRules Parse(params string[] rows)
    {
        int h=rows.Length, w=0; var walls=new List<bool>(); var list=new List<Piece>(); var at=new List<byte>();
        for(int y=0;y<h;y++)
        {
            var cells=rows[y].Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries); if(y==0) w=cells.Length; else if(cells.Length!=w) throw new FormatException("row "+y+" has "+cells.Length+" cells");
            for(int x=0;x<w;x++)
            {
                walls.Add(cells[x]=="#"); if(cells[x] is "#" or ".") continue;
                foreach(var token in cells[x].Split('+'))
                {
                    int k=Array.IndexOf(Glyph,token.Substring(0,1)); if(k<0) { k="bfdx".IndexOf(token[0]); if(k>=0) k+=(int)Kind.Bear; } if(k<0) throw new FormatException("unknown mark "+token);
                    list.Add(new Piece((Kind)k,token.EndsWith("!"))); at.Add((byte)(y*w+x));
                }
            }
        }
        return new WordRules(w,h,walls.ToArray(),list.ToArray(),at.ToArray());
    }
    internal WordRules Copy() => new(w,h,wall,pieces,(byte[])at.Clone());

    internal void Restore(byte[] state) { Array.Copy(state,at,at.Length); Read(); }

    Kind? WordIn(int x,int y) { if(x<0 || y<0 || x>=w || y>=h) return null; int i=wordAt[y*w+x]; return i<0?null:pieces[i].kind; }

    /// 重新讀一遍場上的句子。
    internal void Read()
    {
        Array.Fill(wordAt,-1); for(int i=0;i<at.Length;i++) if(pieces[i].Word) wordAt[at[i]]=i;
        Array.Clear(powers,0,4); sentences.Clear();
        for(int y=0;y<h;y++) for(int x=0;x<w;x++)
        {
            int i=wordAt[y*w+x]; if(i<0 || pieces[i].kind>=Kind.Is) continue;
            for(int d=0;d<2;d++)
            {
                int dx=1-d, dy=d; if(WordIn(x+dx,y+dy)!=Kind.Is) continue;
                var last=WordIn(x+2*dx,y+2*dy); if(last==null || last<=Kind.Is) continue;
                var p=new Piece(last.Value,false).Gives; powers[(int)pieces[i].kind]|=p; sentences.Add(new Sentence((int)pieces[i].kind,p,y*w+x,d==1));
            }
        }
    }

    internal Power Of(int i) => pieces[i].Word?Power.Push:powers[pieces[i].Noun];
    internal bool Is(int i,Power p) => !pieces[i].Word && (powers[pieces[i].Noun]&p)!=0;
    /// 場上有沒有任何一個「我」。沒有就只能撤銷或重來。
    internal bool Alive { get { for(int i=0;i<at.Length;i++) if(Is(i,Power.Me)) return true; return false; } }
    /// 「我」碰到「贏」，或同一個東西兩個都是。
    internal bool Won
    {
        get
        {
            for(int i=0;i<at.Length;i++) if(Is(i,Power.Me)) for(int j=0;j<at.Length;j++) if(at[j]==at[i] && Is(j,Power.Win)) return true;
            return false;
        }
    }
    internal int WordAt(int cell) => wordAt[cell];

    /// 往一個方向走一步。所有的「我」一起動；沒有任何東西移動時回傳 false，狀態不變。
    internal bool Step(int way)
    {
        shifts.Clear(); var (dx,dy)=Ways[way]; Array.Clear(stamped,0,stamped.Length);
        // 站在前面的先走，後面的才跟得上
        int far=Math.Max(w,h);
        for(int rank=far-1;rank>=0;rank--) for(int i=0;i<at.Length;i++)
        {
            if(stamped[i] || !Is(i,Power.Me)) continue;
            int x=at[i]%w, y=at[i]/w, r=dx>0?x:dx<0?w-1-x:dy>0?y:h-1-y; if(r!=rank) continue;
            if(!Room(at[i],dx,dy)) continue;
            Shove(at[i],dx,dy); Move(i,dx,dy,false);
        }
        if(shifts.Count==0) return false;
        Read(); return true;
    }

    /// 從 cell 往前一格能不能站進去；前面推得動的東西會一路往前推。
    bool Room(int cell,int dx,int dy)
    {
        int x=cell%w, y=cell/w;
        while(true)
        {
            x+=dx; y+=dy; if(x<0 || y<0 || x>=w || y>=h) return false;
            int c=y*w+x; if(wall[c]) return false; bool more=false;
            for(int j=0;j<at.Length;j++)
            {
                if(at[j]!=c) continue; var p=Of(j);
                if(pieces[j].pinned) return false;
                if((p&Power.Push)!=0) { if(stamped[j]) return false; more=true; } else if((p&Power.Stop)!=0) return false;
            }
            if(!more) return true;
        }
    }
    void Shove(int cell,int dx,int dy)
    {
        int x=cell%w+dx, y=cell/w+dy, c=y*w+x; bool any=false;
        for(int j=0;j<at.Length;j++) if(at[j]==c && (Of(j)&Power.Push)!=0) any=true;
        if(!any) return;
        Shove(c,dx,dy); for(int j=0;j<at.Length;j++) if(at[j]==c && (Of(j)&Power.Push)!=0) Move(j,dx,dy,true);
    }
    void Move(int i,int dx,int dy,bool shoved) { int to=at[i]+dx+dy*w; shifts.Add(new Shift(i,at[i],to,shoved)); at[i]=(byte)to; stamped[i]=true; }
}
}
