using System;
using System.Collections.Generic;

namespace MingChuan.Level16_Side
{
/// 自動玩家，只有測試用。照每面旗子的走法一步一步走，跌倒就從那面旗子重來。skill 0 是熟手，越大反應越慢、起跳越不準、想得越久。
/// 證明程式直接拿它走規則；遊戲裡的測試把它的決定換成鍵盤和滑鼠。
public sealed class FoldPilot
{
    public struct Keys { public float mx, mz; public bool jump, hold, flip, side; }
    abstract class Act { internal string what; }
    sealed class Go : Act { internal float x, z, near; }
    sealed class Turn : Act { internal bool flat, side; }
    sealed class Leap : Act { internal float at, to, hold, flipAt, below; }
    sealed class Hold : Act { internal Func<FoldTrip,bool> until; internal float mx, limit; }

    readonly FoldTrip trip; readonly int chapter; readonly double skill; readonly Random dice; List<Act> acts=new(); int at=-1, mark=-1; float clock, wait, off, flipWait; bool airborne, flipped, started, off2;
    int turned=-1, stepOn; public float idle; public string Now => at>=0 && at<acts.Count?acts[at].what:"done";
    public FoldPilot(FoldTrip t,int c,double s,int seed) { trip=t; chapter=c; skill=s; dice=new Random(seed); }
    /// 跌倒以後叫一次。
    public void Again() { mark=-1; }

    // ---------------------------------------------------------------- 走法的詞彙
    void To(float x,float z=0,float near=.3f) => acts.Add(new Go{x=x,z=z,near=near,what=$"to {x:F1},{z:F1}"});
    void Flat() => acts.Add(new Turn{flat=true,what="fold"});
    void Side() => acts.Add(new Turn{flat=true,side=true,what="fold side"});
    void Deep() => acts.Add(new Turn{what="open"});
    void Jump(float from,float to,float hold=.35f,float flipAt=0,float below=99) => acts.Add(new Leap{at=from,to=to,hold=hold,flipAt=flipAt,below=below,what=$"leap {from:F1} to {to:F1}"});
    void Wait(Func<FoldTrip,bool> until,float mx=0,float limit=20) => acts.Add(new Hold{until=until,mx=mx,limit=limit,what="wait"});
    float Eye(FoldTrip t) => t.world.EyeX(0);
    bool Coming(FoldTrip t,float a,float b) { float x=Eye(t), w=t.plan.eyes[0].w+.7f; return x>a-w && x<b+w; }
    /// 接下來這麼久，光都不會照到 a 到 b。
    bool Dark(FoldTrip t,float a,float b,float time) { var e=t.plan.eyes[0]; for(float s=0;s<=time;s+=.1f) { float x=FoldWorld.Sway(e.x0,e.x1,(t.world.time+s)/e.period+e.phase); if(x>a-e.w-.7f && x<b+e.w+.7f) return false; } return true; }

    void Plan(int m)
    {
        acts=new(); float slow=(float)skill*.8f;                  // 慢的人會等久一點才出發
        switch(chapter*10+m)
        {
            case 0: To(1.5f); Jump(2.2f,5.6f); To(7); To(7,2.2f); To(12.8f,3.9f); To(18.4f,3.9f); Flat(); To(23); Deep(); To(28.7f,-3.9f); break;
            case 1: To(33.5f,-3); To(39.5f,-3.4f); Flat(); Jump(39.7f,41.8f); Jump(42.4f,45,.4f); Jump(45.7f,48,.4f); To(52); Deep(); break;
            case 2: To(54); To(57.4f); Flat(); Jump(57.6f,59.4f,.4f); Jump(59.9f,62.4f,.4f); To(63.8f); To(60.7f,0,.1f); Wait(t=>t.body.grounded); To(61.4f); Deep(); To(61.6f); To(69); To(70.1f,0,.2f); Wait(t=>t.world.open); To(73); break;
            case 3: To(77.2f,-3.6f); Flat(); Jump(77.6f,81.2f); Jump(82.4f,86.2f); Jump(87.4f,91.2f); Jump(92.4f,95.7f,.2f); To(96.4f); break;
            case 4: To(98.6f,3.9f); To(101.75f,3.9f,.15f); Wait(t=>t.world.WheelX<99.2f); Flat(); To(102.9f); Deep(); To(109.8f,-3.9f); To(112,-3); break;

            case 10: To(5.5f); To(6.4f,2.4f); To(13.6f,2.4f); Flat(); Jump(14.6f,17.4f,.2f); Jump(19.2f,22,.35f); Jump(24.3f,27,.2f); To(28); Deep(); break;
            case 11: for(int k=0;k<4;k++) acts.Add(new Hold{until=null,mx=-1,limit=k,what="lamp "+k}); To(36.6f,-.6f); Flat(); Jump(37.2f,39,.4f); Jump(39.9f,43.6f,.45f); Jump(44.6f,47.6f,.45f); To(51.2f); Deep(); break;
            case 12: To(57); Wait(t=>Dark(t,57,66,2.2f+slow)); Flat(); Jump(57.6f,60,.2f); Jump(62.4f,65.2f,.35f); Deep(); Wait(t=>Dark(t,64,75,2.4f+slow)); Flat(); To(66.2f); Jump(66.8f,69.4f,.4f); Jump(71.8f,74.4f,.3f); break;
            case 13: Wait(t=>Dark(t,73,84,2.6f+slow)); Flat(); To(75.4f); Jump(76,78.6f,.3f); Jump(81,83.6f,.25f); To(84.6f); Deep(); break;
            case 14: To(87.4f,-2.2f); Wait(t=>!t.world.FoeUp(0) || t.world.FoeX(0) is >89 and <93); Chase(); To(94.6f,1); Flat(); To(106); Deep(); To(112); break;

            case 20: To(6.5f,3.6f); acts.Add(new Leap{at=float.NaN,to=6.5f,hold=.35f,below=6.4f,what="hop z"}); Flat(); Jump(7.4f,10.6f,.45f); Deep(); Side(); Jump(5.4f,2.4f,.45f); Deep(); break;
            case 21: To(-4.5f,-2); Flat(); Jump(-3.7f,-.6f,.45f); Deep(); Side(); Jump(-5.2f,-2.6f,.45f); Deep(); To(16.2f,1.8f); break;
            case 22: Panes(0); To(24,-1); Flat(); Wait(t=>t.world.now.step[t.world.Gear("lock")]==1,0,3); Deep(); To(39,-2.5f); break;
            case 23: Panes(1); To(43.4f,-1.5f); Side(); Wait(t=>t.world.now.step[t.world.Gear("stair")]==1,0,3); Deep(); To(48.4f,-2.5f); To(61.4f,-2.5f); break;

            case 30: To(2.4f); Jump(3,6.4f); To(12,2.4f); Flat(); To(13.4f,2.4f,.15f); Deep(); To(18.6f,2.4f); break;
            case 31: To(30,0); To(36,0); To(41,0); break;
            case 32: To(51,0); Flat(); Jump(52.6f,56.6f,.4f); Jump(58.4f,61,.4f); Jump(62,64.8f,.4f); To(65.2f,0,.15f); Deep(); Wait(t=>t.body.vy<5 || t.body.X>68.2f,1); Flat(); To(71); To(79); Deep(); break;
            case 33: To(93,3.9f); To(102.6f,3.9f); Flat(); Jump(103.6f,106.4f,.25f); To(112.7f,0,.25f); Deep(); To(118,-3.5f); break;
            case 34: To(128.8f,-3); Flat(); Jump(129.6f,132,.2f); Jump(134.3f,137,.35f); Jump(139.1f,142,.2f); Deep(); To(148.8f,3.9f); Flat(); Jump(149.5f,152.4f,.25f); To(170); Deep(); break;
            case 35: To(181); break;

            case 40: To(113,3.9f); To(119.2f,3.9f); Flat(); Jump(120.2f,123); Deep(); To(128,-3.9f); Flat(); Jump(128.8f,131); Deep(); To(136,3.9f); Flat(); Jump(136.6f,139.4f); Deep(); To(147,-3.9f); break;
            case 41: To(149,-3.9f); To(152,-3.9f); Jump(154.7f,159.2f,.6f,157.1f); Deep(); To(164.4f,3.9f); break;
            case 42: Flat(); Jump(165.2f,167.4f,.4f); Jump(168.2f,171,.4f); Deep(); To(172.4f,-3.9f); acts.Add(new Leap{at=99999,to=180,hold=0,flipAt=173.4f,below=.7f,what="drop"}); Deep(); To(186.4f,9.6f,.5f); To(185.6f,-1); break;
            case 43: To(185.4f,-2); Flat(); Jump(185.5f,187.5f,.4f); Jump(188,190.4f,.45f); Jump(191,192.6f,.45f); Deep(); To(198.6f,-3); Flat(); To(201,-3,.15f); Deep(); Wait(t=>t.body.grounded); To(204,2); To(212.6f,2); break;
        }
        void Panes(int seal) { for(int k=0;k<8;k++) acts.Add(new Hold{until=null,mx=seal,limit=k,what="pedal "+k}); }
        void Chase() => acts.Add(new Hold{until=t=>!t.world.FoeUp(0),mx=2,limit=20,what="topple"});
    }

    // ---------------------------------------------------------------- 每一步問一次
    double Shake(double a) => (dice.NextDouble()*2-1)*a*skill;
    /// 走不通就從這面旗子的走法重來一次：先攤開，再從頭走。
    void Redo() { Plan(mark); if(trip.body.flat) acts.Insert(0,new Turn{what="open first"}); at=-1; Next(); }
    void Next() { at++; airborne=flipped=started=false; clock=flipWait=0; off=(float)Shake(.22); wait=(float)(skill*(.10+.35*dice.NextDouble())); if(trip.hunting || chapter==0 && mark==4) wait*=.5f; else if(at>0 && at<acts.Count && acts[at-1] is Hold { until: not null }) wait*=1.2f; else if(skill>0 && at<acts.Count && acts[at] is Turn) wait+=(float)(skill*dice.NextDouble()*1.6); }
    public Keys Think(float dt)
    {
        var k=new Keys(); var b=trip.body;
        if(mark!=trip.mark) { bool newer=mark>=0 || at<0; mark=trip.mark; Plan(mark); if(b.flat) { acts.Insert(0,new Turn{what="open first"}); acts.Insert(0,new Hold{until=t=>t.body.grounded,limit=3,what="settle"}); } at=-1; Next(); if(newer && !trip.hunting) wait+=(float)(skill*(2+5*dice.NextDouble())); }
        if(at>=acts.Count) { if(!trip.over && clock>1.5f) Redo(); clock+=dt; return k; }
        clock+=dt; if(wait>0) { wait-=dt; idle+=dt; if(b.grounded) return k; }
        switch(acts[at])
        {
            case Go g:
                float dx=g.x-b.x, dz=b.flat?0:g.z-b.z; if(Math.Abs(dx)<g.near && Math.Abs(dz)<g.near) { Next(); return k; }
                if(!b.flat && Math.Abs(dz)>.5f && Math.Abs(dx)<1.2f && Math.Abs(dx)>g.near) { k.mx=Math.Sign(dx); k.mz=Math.Sign(dz); } else { k.mx=Math.Abs(dx)<g.near?0:Math.Sign(dx); k.mz=Math.Abs(dz)<.14f?0:Math.Sign(dz); }
                if(Math.Abs(dx)<.6f) k.mx*=.45f; if(clock>9) Redo(); return k;
            case Turn t:
                if(b.flat==t.flat) { Next(); return k; }
                flipWait-=dt; if(flipWait<=0) { k.flip=!t.side; k.side=t.side; flipWait=.7f; } if(clock>8) Redo(); return k;
            case Hold h:
                if(h.until==null) return Pane(h,dt);
                if(h.mx==2) { if(h.until(trip)) { Next(); return k; } float fx=trip.world.FoeX(0)-b.x; k.mx=Math.Abs(fx)>.4f?Math.Sign(fx):0; k.mz=Math.Abs(fx)<.8f || started?1:0; if(b.z>1.5f) off2=true; if(b.z<-1.8f) off2=false; if(off2) k.mz=-1; return k; }
                k.mx=h.mx; if(h.until(trip) || clock>h.limit) Next(); return k;
            case Leap j: return Fly(j,dt);
        }
        return k;
    }
    /// 疊圖：熟手知道要踩哪些踏板；新手偶爾會多踩幾下，但看著圖最後都會對。
    /// 還要踩哪一塊踏板，-1 是已經對好。每塊踏板最多踩兩次，全部試一遍。
    static int Next(FoldTrip t,int seal)
    {
        var w=t.world; if(seal<0) return w.now.step[0]==1?-1:0; var q=t.plan.seals[seal]; var p=t.plan.pedals; int best=99, first=-1, all=(int)Math.Pow(3,p.Length); if(w.now.step[w.Gear(q.opens)]==1) return -1;
        for(int c=0;c<all;c++)
        {
            int sum=0, f=-1; bool fits=true; for(int i=0,r=c;i<p.Length;i++,r/=3) { sum+=r%3; if(f<0 && r%3>0) f=i; }
            for(int g=0;g<q.gears.Length && fits;g++) { int s=w.now.step[w.Gear(q.gears[g])]; for(int i=0,r=c;i<p.Length;i++,r/=3) foreach(string n in p[i].gears) if(n==q.gears[g]) s+=r%3; fits=s%3==q.want[g]; }
            if(fits && sum<best) { best=sum; first=f; }
        }
        return first;
    }
    Keys Pane(Hold h,float dt)
    {
        int go=Next(trip,(int)h.mx); var k=new Keys();
        if(go<0 && !started || trip.body.flat) { turned=-1; Next(); return k; }
        int sum=0; foreach(int g in trip.world.now.step) sum=sum*3+g; if(clock<=dt*1.5f || turned<0) turned=sum; else if(turned!=sum) started=true;
        if(!started) stepOn=go; var p=trip.plan.pedals[started?stepOn:go]; bool away=started; float tx=p.x, tz=away?p.z+1.6f:p.z, dx=tx-trip.body.x, dz=tz-trip.body.z;
        if(away && Math.Abs(dz)<.3f) { turned=-1; Next(); wait+=(float)(skill*3*dice.NextDouble()); return k; }
        // 先沿著後面走到踏板正後方，再往前踩。
        if(!away && Math.Abs(dx)>.3f) { k.mx=Math.Sign(dx)*(Math.Abs(dx)<.6f?.45f:1); float back=p.z+1.7f-trip.body.z; k.mz=Math.Abs(back)<.2f?0:Math.Sign(back); if(back>.5f) k.mx=0; } else k.mz=Math.Abs(dz)<.1f?0:Math.Sign(dz);
        return k;
    }
    Keys Fly(Leap j,float dt)
    {
        var k=new Keys(); var b=trip.body;
        if(float.IsNaN(j.at))
        {   // 往深處跳
            if(!started) { started=true; k.jump=true; clock=0; } k.hold=clock<j.hold; k.mz=b.z<j.below?1:0; if(!b.grounded) airborne=true; else if(airborne) Next(); return k;
        }
        float way=Math.Sign(j.to-j.at); if(j.at>9999) way=1;
        if(!started)
        {
            if(j.at<9999) { k.mx=way; if((b.x-(j.at-way*Math.Abs(off)))*way>=0) { started=true; k.jump=k.hold=true; clock=0; } else if(clock>4) Redo(); return k; }
            started=true;
        }
        k.hold=clock<j.hold; if(!b.grounded) airborne=true; else if(airborne) { Next(); return k; }
        if(j.flipAt>0 && !flipped && b.x>j.flipAt+Math.Abs(off)*.5f && b.y<j.below) { flipped=true; k.flip=true; }
        float left=(j.to-b.x)*way; k.mx=left>0?way:left<-.4f?-way:0; if(clock>5) Redo(); return k;
    }
}
}
