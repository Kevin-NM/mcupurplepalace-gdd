using System;
using System.Collections.Generic;

namespace MingChuan.Level03_Dining
{
public sealed class Entry { public float gap; public int lane, look; public GuestKind kind; public Dish first, second; }

/// 五個時段的客人。beats 是出場的順序，實際站哪條吧台、點什麼，每次開始這一段才抽，背不起來但難度一樣。
///   a 一位　　p 兩條吧台同時各一位　　t 同一條連三位點一樣的　　m 同一條連三位點不一樣的　　r 趕課的　　g 餓鬼學長　　q 每條吧台都來一位　　G 每條吧台一位餓鬼學長
/// 後面的數字是跟上一拍隔幾秒。
public sealed class DineStage
{
    public string name, time; public int open, dishes; public float walk, back; public bool lesson, bells; public string[] beats;
}

public static class DineMenu
{
    public const int Looks=7;      // 兔子、企鵝、熊貓、倉鼠、青蛙、小狗、貓
    public static readonly DineStage[] Stages={
        new(){name="第一盤",time="09:50",open=1,dishes=1,walk=.62f,back=3.2f,lesson=true,beats=new[]{"a.4","a6","a2.2"}},
        new(){name="下課十分鐘",time="10:10",open=2,dishes=2,walk=.58f,back=3.4f,beats=new[]{"a.4","a3","p3.2","a4","t3.4","a4","p3.4","m4","p3.6","a2.6","p3"}},
        new(){name="排隊的人變多了",time="11:20",open=3,dishes=3,walk=.62f,back=3.6f,bells=true,beats=new[]{"a.4","p2.6","r3.6","t3.6","a3","q3","r4","m3.2","p3","q3.6","r3.2","a2.4","t3","q3.2"}},
        new(){name="餓鬼學長來了",time="11:50",open=4,dishes=3,walk=.64f,back=3.8f,bells=true,beats=new[]{"g.4","a3.4","p3","t3.2","g3.4","r2.6","q3.2","m3.4","g3","p2.6","r2.4","t2.6","g3","q3","p2.8"}},
        new(){name="中午尖峰",time="12:10",open=4,dishes=3,walk=.67f,back=4.0f,bells=true,beats=new[]{"p.4","t2.4","r2.4","p2.2","g2.4","m2.4","q2.6","r2.4","t2.2","p2.2","g2.2","r1.8","q2.6","m2.4","p2","r2.2","t2.4","q2.6","G5"}}
    };

    public static void Fill(DineSim sim,DineStage s,int seed)
    {
        var r=new Random(seed*31+s.name.Length*7+sim.stage); int last=-1, look=r.Next(Looks); Dish D() => (Dish)r.Next(s.dishes); Dish Not(Dish d) => s.dishes<2?d:(Dish)(((int)d+1+r.Next(s.dishes-1))%s.dishes);
        int L() { int l; do l=r.Next(s.open); while(s.open>1 && l==last); last=l; return l; } int Look() => look=(look+1+r.Next(3))%Looks; Dish prev=D();
        Dish Next() { var d=r.NextDouble()<.65?Not(prev):D(); prev=d; return d; }        // 不要一直點一樣的
        void Add(float gap,int lane,GuestKind k,Dish a,int face) => sim.queue.Add(new Entry{gap=gap,lane=lane,kind=k,look=face,first=a,second=Not(a)});
        foreach(var b in s.beats)
        {
            float g=float.Parse(b.Substring(1),System.Globalization.CultureInfo.InvariantCulture);
            switch(b[0])
            {
                case 'a': Add(g,L(),GuestKind.Student,Next(),Look()); break;
                case 'p': { int l=L(), m=L(); Add(g,l,GuestKind.Student,Next(),Look()); Add(.3f,m,GuestKind.Student,Next(),Look()); break; }
                case 't': { int l=L(), f=Look(); var d=Next(); for(int i=0;i<3;i++) Add(i==0?g:.2f,l,GuestKind.Student,d,f); break; }
                case 'm': { int l=L(); for(int i=0;i<3;i++) Add(i==0?g:.2f,l,GuestKind.Student,Next(),Look()); break; }
                case 'r': Add(g,L(),GuestKind.Runner,Next(),0); break;
                case 'g': Add(g,L(),GuestKind.Ghost,Next(),0); break;
                case 'q': case 'G': { int o=r.Next(s.open), w=r.Next(2)*2-1; for(int i=0;i<s.open;i++) Add(i==0?g:b[0]=='G'?.9f:.45f,((o+w*i)%s.open+s.open)%s.open,b[0]=='G'?GuestKind.Ghost:GuestKind.Student,Next(),Look()); break; }
            }
        }
    }
}
}
