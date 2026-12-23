using System;
using System.Collections.Generic;
using C=MingChuan.Level09_Network.FiberCourse;

namespace MingChuan.Level09_Network
{
/// 自動玩家：往前看幾秒，把每一排障礙排成三條光纖的走法，挑最省事的那條。新手看得比較近、反應慢、時機會抖、偶爾看錯。
/// 只有證明程式與測試用。
public sealed class FiberPilot
{
    public struct Hand { public float see, react, jitter, miss, slip; public int taste; }
    /// taste 是走捷徑的意願：1 走、0 不走。
    public static readonly Hand Skilled=new(){see=2.6f,react=0,jitter=.01f,taste=1}, Average=new(){see=1.7f,react=.14f,jitter=.05f,miss=.06f,slip=.03f,taste=1}, Novice=new(){see=1.25f,react=.24f,jitter=.085f,miss=.15f,slip=.09f};

    readonly FiberSim s;
    readonly Hand hand;
    readonly Random r;
    readonly Dictionary<Mark,(float seen,bool blind,float off)> eye=new();
    float cool, mind; int seenDowns; bool wantColor; float changed=-9;
    public FiberPilot(FiberSim sim,Hand h,int seed) { s=sim; hand=h; r=new Random(seed); }
    float Gauss() => (float)(Math.Sqrt(-2*Math.Log(1-r.NextDouble()))*Math.Cos(2*Math.PI*r.NextDouble()));

    /// 看得到而且已經反應過來的東西。沒看到或看錯的當作不存在，下一次重來會再看一次。
    bool Sees(Mark m)
    {
        if(!eye.TryGetValue(m,out var e)) eye[m]=e=(mind,r.NextDouble()<(m.kind is Thing.Gate or Thing.Pane?hand.miss*.8f:hand.miss),Gauss()*hand.jitter);
        return !e.blind && mind-e.seen>=hand.react;
    }

    public Pad Drive()
    {
        var pad=new Pad();
        mind+=FiberSim.Dt; cool-=FiberSim.Dt;
        if(s.downs!=seenDowns) { seenDowns=s.downs; eye.Clear(); }
        if(s.state!=Ride.Go && s.state!=Ride.Fly) return pad;
        if(cool>0) return pad;
        float v=Math.Max(8,Math.Max(s.speed,s.Top)), far=s.s+v*hand.see;
        var rows=new List<(float z,float[] cost,int[] color)>();
        var l=s.Marks; float gapEnd=-1; Mark leap=null;
        int near=Math.Clamp((int)MathF.Round(s.x/C.Lane),-1,1);
        for(int i=0;i<l.Count;i++)
        {
            var m=l[i];
            if((m.kind==Thing.Gap?m.z+m.len:m.z)<s.s-.3f) continue;
            if(m.z>far) break;
            if(m.done || m.kind==Thing.Tip || !Sees(m)) continue;
            if(rows.Count==0 || m.z>rows[^1].z+1.5f) rows.Add((m.z,new float[3],new[]{-1,-1,-1}));
            var row=rows[^1];
            void Cost(int lane,float c) { if(lane is >=-1 and <=1) row.cost[lane+1]+=c; }
            switch(m.kind)
            {
                case Thing.Wall: case Thing.Slam: Cost(m.lane,100); break;
                case Thing.Crate: case Thing.Shock: case Thing.Mover: Cost(m.Lands,3); break;
                case Thing.Gap: Cost(m.lane,3.5f); break;
                case Thing.Hoop: Cost(m.lane,s.shields<FiberSim.MaxShield?-5:-1.5f); break;
                case Thing.Bit: Cost(m.lane,-.25f); break;
                case Thing.Pad: if(m.lane!=9) Cost(m.lane,hand.taste>0?-30:30); break;
                case Thing.Gate: for(int k=0;k<3;k++) row.color[k]=m.color; break;
                case Thing.Pane: row.color[m.lane+1]=m.color; Cost(m.lane,m.color==s.color?0:.8f); break;
            }
            if((m.kind is Thing.Crate or Thing.Shock or Thing.Mover or Thing.Gap) && m.Lands==near && (leap==null || m.z<leap.z)) leap=m;
        }
        // 從最遠一排往回算，每條光纖走到底要付多少
        var best=new float[3]; int go=near;
        for(int i=rows.Count-1;i>=0;i--)
        {
            var now=new float[3];
            float gap=(rows[i].z-(i==0?s.s:rows[i-1].z))/v;
            for(int a=0;a<3;a++)
            {
                float low=1e9f;
                for(int b=0;b<3;b++)
                {
                    int d=Math.Abs(a-b); float c=best[b]+rows[i].cost[b]+d*.7f;
                    if(d*.24f+.05f>gap) c+=60;
                    if(d==2 && rows[i].cost[1]>=0 && gap<.5f) c+=5;
                    if(c<low) { low=c; if(i==0 && a==s.lane+1) go=b-1; }
                }
                now[a]=low;
            }
            best=now;
        }
        if(rows.Count==0) go=s.lane;
        // 已經站在第一排旁邊時不再換道
        if(go!=s.lane && MathF.Abs(s.x-s.lane*C.Lane)<.7f)
        {
            int d=Math.Sign(go-s.lane); bool wall=false;
            foreach(var row in rows) if(row.z-s.s<v*.16f && row.z>s.s-1 && row.cost[s.lane+d+1]>50) wall=true;
            if(!wall) { if(r.NextDouble()<hand.slip) d=-d; pad.steer=d; cool=.05f+hand.react*.4f; return pad; }
        }
        if(s.state==Ride.Fly) return pad;
        if(leap!=null && s.grounded)
        {
            float mid=leap.kind==Thing.Gap?leap.z+leap.len/2:leap.z, t=(mid-s.s)/Math.Max(8,s.speed)+eye[leap].off;
            bool smash=s.boost>t+.05f && leap.kind is Thing.Crate or Thing.Mover;
            if(t<.3727f && !smash) { pad.jump=true; cool=.05f; return pad; }
        }
        if(mind-changed>.12f+hand.react*.5f)
        {
            int want=-1;
            foreach(var row in rows) { int c=row.color[go+1]; if(c<0 || row.z<=s.s) continue; if(row.z-s.s<v*1.5f) want=c; break; }
            if(want<0 && s.foe.state==Foe.Dizzy) want=s.foe.color;
            if(want>=0 && want!=s.color) { if(!wantColor) { wantColor=true; changed=mind-.12f; } pad.phase=true; changed=mind; cool=.03f; wantColor=false; }
        }
        return pad;
    }
}
}
