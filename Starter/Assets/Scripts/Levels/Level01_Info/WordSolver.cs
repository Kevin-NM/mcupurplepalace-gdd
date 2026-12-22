using System;
using System.Collections.Generic;

namespace MingChuan.Level01_Info
{
/// 廣度優先搜尋，和遊戲走同一份 WordRules。給驗證工具與測試用，遊戲本身不需要。
internal sealed class WordSolver
{
    readonly struct Key : IEquatable<Key>
    {
        readonly ulong a, b; internal Key(ulong a,ulong b) { this.a=a; this.b=b; }
        public bool Equals(Key o) => a==o.a && b==o.b;
        public override bool Equals(object o) => o is Key k && Equals(k);
        public override int GetHashCode() { ulong x=(a^(b*0x9E3779B97F4A7C15UL)); x^=x>>31; x*=0xBF58476D1CE4E5B9UL; x^=x>>29; return (int)x^(int)(x>>32); }
    }
    readonly WordRules rules; readonly int[][] groups; readonly byte[] scratch;
    internal int states; internal bool cut;

    internal WordSolver(WordRules start)
    {
        rules=start.Copy(); scratch=new byte[rules.at.Length];
        // 同一種、會動的東西彼此可以互換，排好順序就是同一個狀態。釘住的不用記
        var g=new Dictionary<Kind,List<int>>(); for(int i=0;i<rules.pieces.Length;i++) { if(rules.pieces[i].pinned) continue; if(!g.TryGetValue(rules.pieces[i].kind,out var l)) g[rules.pieces[i].kind]=l=new(); l.Add(i); }
        var all=new List<int[]>(); int n=0; foreach(var l in g.Values) { all.Add(l.ToArray()); n+=l.Count; } groups=all.ToArray(); if(n>21) throw new ArgumentException("too many loose pieces "+n);
    }

    Key Pack(byte[] s)
    {
        ulong a=0, b=0; int k=0;
        foreach(var g in groups)
        {
            for(int i=0;i<g.Length;i++) { byte v=s[g[i]]; int j=i; while(j>0 && scratch[j-1]>v) { scratch[j]=scratch[j-1]; j--; } scratch[j]=v; }
            for(int i=0;i<g.Length;i++,k++) if(k<10) a|=(ulong)scratch[i]<<(6*k); else b|=(ulong)scratch[i]<<(6*(k-10));
        }
        return new Key(a,b);
    }

    /// 最短的一條解（0 上、1 右、2 下、3 左），找不到是 null。banned 為真的狀態當作不存在，用來檢查捷徑。
    internal List<int> Solve(int limit=5_000_000,Func<WordRules,bool> banned=null)
    {
        var seen=new HashSet<Key>(); var store=new List<byte[]>(); var from=new List<int>(); var via=new List<byte>(); cut=false; states=0;
        if(banned!=null && banned(rules)) return null;
        store.Add((byte[])rules.at.Clone()); from.Add(-1); via.Add(0); seen.Add(Pack(rules.at)); if(rules.Won) return new();
        for(int q=0;q<store.Count;q++)
        {
            var s=store[q]; store[q]=null;
            for(int way=0;way<4;way++)
            {
                rules.Restore(s); if(!rules.Step(way)) continue;
                if(banned!=null && banned(rules)) continue;
                if(rules.Won) { states=seen.Count; var path=new List<int>{way}; for(int k=q;from[k]>=0;k=from[k]) path.Add(via[k]); path.Reverse(); return path; }
                if(!rules.Alive || !seen.Add(Pack(rules.at))) continue;
                store.Add((byte[])rules.at.Clone()); from.Add(q); via.Add((byte)way);
            }
            if(seen.Count>limit) { cut=true; break; }
        }
        states=seen.Count; return null;
    }
}
}
