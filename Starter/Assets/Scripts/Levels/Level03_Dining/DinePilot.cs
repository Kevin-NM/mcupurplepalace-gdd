using System;
using System.Collections.Generic;

namespace MingChuan.Level03_Dining
{
/// 會玩這一關的駕駛員。遊戲用「不算快」的那一位在放客人進門前先試演一遍；測試與證明程式用其他幾位。
public sealed class DinePilot
{
    /// press 兩次按鍵至少隔多久；notice 看到新東西到有反應要多久；lapse 每秒發呆的機率；slip 每次出餐按錯的機率。
    public struct Hand { public float press, notice, lapse, slip; public bool bell; }
    public static readonly Hand Scout=new(){press=.17f,notice=.22f}, Good=new(){press=.15f,notice=.24f,lapse=.01f,slip=.003f,bell=true}, Slow=new(){press=.24f,notice=.42f,lapse=.06f,slip=.02f,bell=true};

    readonly Hand hand; Random r; float wait, daze; readonly Dictionary<int,float> seen=new(); readonly List<int> stale=new(); float clock; public int presses;
    public DinePilot(Hand h,int seed=1) { hand=h; Reset(seed); }
    public void Reset(int seed) { r=new Random(seed); wait=daze=clock=0; seen.Clear(); presses=0; }

    bool Knows(int key) { if(!seen.TryGetValue(key,out float t)) { seen[key]=clock; return hand.notice<=0; } return clock-t>=hand.notice; }

    /// 每一格叫一次，照決定直接做。
    public int Drive(DineSim s,float dt)
    {
        int act=Choose(s,dt); if(act==99) s.Ring(); else if(act>=10) s.Serve((Dish)(act-10)); else if(act!=0) s.Move(act); return act;
    }
    /// 只決定、不動手（測試機器人改成按鍵盤）。0 沒事、±1 換吧台、10 起是出餐、99 搖鈴。
    public int Choose(DineSim s,float dt)
    {
        clock+=dt; wait-=dt; if(hand.lapse>0 && r.NextDouble()<hand.lapse*dt) daze=.5f+(float)r.NextDouble()*.9f; if(daze>0) { daze-=dt; return 0; }
        foreach(var g in s.guests) if(g.Waiting) Knows(g.id*4+g.eaten); foreach(var b in s.bowls) Knows(b.id*4); if(wait>0 || s.gag>0 || s.over || s.done) return 0;
        int act=Think(s); if(act==0) return 0; presses++; wait=hand.press*(hand.lapse>0?.85f+(float)r.NextDouble()*.5f:1);
        if(act==99 || act<10) return act;
        if(hand.slip>0 && r.NextDouble()<hand.slip) act=10+(act-10+1)%Math.Max(1,DineMenu.Stages[s.stage].dishes); return act;
    }

    int Think(DineSim s)
    {
        // 每條吧台最急的事：碗要在掉下去之前有人在，客人要在走到底之前送到
        float now=float.MaxValue, soon=float.MaxValue; int go=-1, idle=-1; float press=hand.press+.03f, quiet=float.MaxValue; int late=0; Guest here=null;
        for(int l=0;l<s.open;l++)
        {
            int far=Math.Abs(l-s.lane); float travel=far*press;
            foreach(var b in s.bowls)
            {
                if(b.lane!=l || !Knows(b.id*4)) continue; float ready=Math.Max(0,(b.x-DineSim.CatchAt)/b.speed), end=b.x/b.speed+DineSim.Teeter-b.edge; float slack=end-travel-.06f; if(slack<0) late++;
                if(slack<now) { now=slack; go=l; } if(ready<quiet) { quiet=ready; idle=l; }
            }
            var g=s.Unserved(l); if(g==null || !Knows(g.id*4+g.eaten)) continue; if(l==s.lane) here=g;
            // 後面還排著幾位，都要留時間給他們
            float room=float.MaxValue; int n=0; float at=g.x; foreach(var o in s.guests) if(o.lane==l && o.Waiting && o.x>=g.x) { n++; float t=(o.x-DineSim.Reach)/Math.Max(.05f,o.speed)+(s.ringing>0?s.ringing:0)-o.x/DineSim.PlateSpeed-n*press; if(t<room) { room=t; at=o.x; } }
            room-=travel+.05f; if(room<0) late++; float score=room*.55f+travel*2.2f-(n>1?.5f:0); if(score<soon) { soon=score; if(l!=s.lane || here==null) { } best=l; }
        }
        if(hand.bell && s.bells && s.bell>=1 && s.ringing<=0 && late>0) return 99;
        // 碗快掉了就先去；手邊還來得及送一份就先送
        if(here!=null && (go<0 || now>press+.05f || go==s.lane)) return 10+(int)here.Want;
        if(go>=0 && go!=s.lane && now<press*1.6f+(soon<float.MaxValue?Math.Max(.25f,0):9)) return Math.Sign(go-s.lane);
        if(soon<float.MaxValue && best!=s.lane)
        {
            // 去那邊送完還趕得回來接碗嗎
            float back=Math.Abs(best-s.lane)*press+press+Math.Abs((go<0?best:go)-best)*press-Math.Abs((go<0?s.lane:go)-s.lane)*press; if(go<0 || now>back+.05f) return Math.Sign(best-s.lane); if(go!=s.lane) return Math.Sign(go-s.lane); return 0;
        }
        if(idle>=0 && idle!=s.lane && soon==float.MaxValue) return Math.Sign(idle-s.lane); return 0;
    }
    int best;

    /// 從這個場面試演到清空，途中一次失誤都沒有才算數。
    public bool Clears(DineSim s,float seconds)
    {
        int start=s.lost; for(int i=0;i<seconds/DineSim.Step;i++) { if((i&1)==0) Drive(s,DineSim.Step*2); s.Tick(); s.news.Clear(); if(s.lost>start) return false; if(s.done) return true; } return false;
    }
}
}
