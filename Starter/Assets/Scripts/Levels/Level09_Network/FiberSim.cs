using System;
using System.Collections.Generic;
using System.Numerics;
using C=MingChuan.Level09_Network.FiberCourse;

namespace MingChuan.Level09_Network
{
/// 一格的按鍵：steer 是這一格按下的左右，jump 與 phase 是這一格按下。
public struct Pad { public int steer; public bool jump, phase; }
public enum Ride { Wait, Go, Fly, Down, Won }
public enum Foe { Away, Arrive, Fight, Dizzy, Struck, Bounce, Broken }
public enum News { Steer, Edge, Phase, Jump, Land, Fall, Hurt, Smash, Clash, Pass, Wrong, Hoop, Bit, Tip, Zone, Save, Launch, Touch, Down, Back, FoeIn, FoeThrow, Plate, Dizzy, Flip, Strike, Bounced, Won }
public struct Happening { public News what; public Mark mark; public int n; public string text; }

/// 防火牆核心。z 是沿賽道的位置，phase 是第幾階段（0 到 2）。
public sealed class FiberFoe
{
    public Foe state=Foe.Away;
    public int phase, color, plates=6, tries;
    public float z, t, contact=float.MaxValue;
    public float flip=-1;      // 離撞擊還有幾秒時換一次顏色，負的是不換
    public int struck;         // 已經被撞到幾次
}

/// 《光纖衝浪》的全部規則。每秒固定 120 步，不碰 Unity；畫面、音效與證明程式都只看它。
public sealed class FiberSim
{
    public const float Dt=1/120f, Gravity=22, JumpSpeed=8.2f, BoostAdd=7, BoostTime=1.6f, FlyTime=1.9f;
    public const int MaxShield=4;

    public readonly FiberTrack[] tracks=C.Build();
    public readonly FiberFoe foe=new();
    public readonly List<Happening> news=new();
    public Ride state=Ride.Wait;
    /// 自由模式的調整：幾格護盾、無敵多久、撞到不扣護盾。
    public int full=MaxShield; public float guard=1; public bool calm;
    public int track, lane, color, shields=MaxShield, save, zone, streak;
    public float s, x, y, vy, xVel, speed, boost, invuln, clock, stateTime, waitFor=1;
    public bool grounded=true;
    public int hits, falls, wrong, passes, smashed, rings, downs, bits, restarts, express;
    // 飛越：從一條路飛到另一條，兩邊的位置同時前進再慢慢換手
    public int flyFrom, flyTo; public float flyT, flyA, flyB, flyHigh;
    float jumpBuffer, coyote;
    readonly int[] first=new int[2];
    bool straight;

    public List<Mark> Marks => tracks[track].marks;
    public bool Boosting => boost>0;
    public bool InArena => foe.state!=Foe.Away;
    /// 練習時的速度；0 是照每一區自己的。大於 0 時也不換區、不記檢查點。
    public float cruise;
    public float Top => cruise>0?cruise:track==1?C.ExpressSpeed:C.Speed(s);
    void Say(News n,Mark m=null,int k=0,string text=null) => news.Add(new Happening{what=n,mark=m,n=k,text=text});

    // ---------------------------------------------------------------- 開始與重來
    public void Restart(int at,float wait=.9f,bool again=false)
    {
        save=at; state=Ride.Wait; stateTime=0; waitFor=wait;
        if(again) restarts++;
        shields=full; lane=0; x=xVel=y=vy=0; grounded=true; boost=invuln=jumpBuffer=coyote=0; color=0; streak=0;
        track=0; flyT=0;
        if(at<C.BossPoint)
        {
            s=C.Starts[at]+(at==0?0:1);
            foe.state=Foe.Away; foe.phase=0; foe.plates=6; foe.struck=0; foe.tries=0; foe.contact=float.MaxValue;
            for(int t=0;t<2;t++) { tracks[t].marks.RemoveAll(m=>m.live); foreach(var m in tracks[t].marks) { m.hit=false; m.done=t==0 && m.z<s-1; } first[t]=0; }
        }
        else
        {
            s=Math.Max(s,C.Arena+1);
            foreach(var m in tracks[0].marks) if(m.z<=s) m.done=true;
            tracks[0].marks.RemoveAll(m=>m.live);
            first[0]=0;
            foe.phase=at-C.BossPoint; foe.struck=foe.phase; foe.tries=0;
            Arrive();
        }
        zone=C.Zone(s);
        speed=at==0?0:C.Speeds[zone]*.55f;
        Reach();
    }

    /// 環道與最後的直線都沒有終點，跑到哪裡接到哪裡。
    void Reach()
    {
        var p=tracks[0].path;
        while(p.End<s+340)
        {
            if(foe.state!=Foe.Away && foe.phase==2) { if(!straight) { straight=true; p.Go(60,0,3); } else p.Arc(40,0); }
            else if(straight) { straight=false; p.Go(60,-12,1.2f,0,-12); }
            else p.Arc(40,-15.3f);
        }
    }

    // ---------------------------------------------------------------- 一步
    public void Tick(Pad pad)
    {
        stateTime+=Dt;
        if(state!=Ride.Wait && state!=Ride.Won) clock+=Dt;
        switch(state)
        {
            case Ride.Wait: if(stateTime>=waitFor) { state=Ride.Go; stateTime=0; } return;
            case Ride.Down:
                speed=Math.Max(0,speed-20*Dt); s+=speed*Dt; Physics(false);
                if(stateTime>=1.7f) { int at=save; Restart(at); Say(News.Back,null,at); }
                return;
            case Ride.Won:
                speed=speed>9?speed-9*Dt:9; s+=speed*Dt; x+=(0-x)*(1-MathF.Exp(-3*Dt)); xVel=0; Physics(false); Reach(); foe.t+=Dt; return;
        }
        if(pad.steer!=0) Steer(Math.Sign(pad.steer));
        if(pad.phase) { color=1-color; Say(News.Phase,null,color); }
        if(pad.jump) jumpBuffer=.15f;
        if(state==Ride.Fly) { Flying(); return; }

        float target=Top+(boost>0?BoostAdd:0);
        if(speed<target) speed=Math.Min(target,speed+(stateTime<2?14:9)*Dt); else speed=Math.Max(target,speed-16*Dt);
        boost-=Dt; invuln-=Dt; jumpBuffer-=Dt; coyote-=Dt;
        s+=speed*Dt;
        Slide();
        Physics(true);
        Zones();
        Collide();
        if(state==Ride.Go) Foes();
        Reach();
    }

    void Steer(int d)
    {
        int to=Math.Clamp(lane+d,-1,1);
        if(to==lane) { Say(News.Edge,null,d); return; }
        lane=to; Say(News.Steer,null,d);
    }
    void Slide() { float nx=x+(lane*C.Lane-x)*(1-MathF.Exp(-16*Dt)); xVel=(nx-x)/Dt; x=nx; }

    bool Supported()
    {
        int near=Math.Clamp((int)MathF.Round(x/C.Lane),-1,1);
        if(MathF.Abs(x-near*C.Lane)>1.3f) return false;
        var l=Marks;
        for(int i=first[track];i<l.Count;i++)
        {
            var m=l[i];
            if(m.z>s) break;
            if(m.kind==Thing.Gap && m.lane==near && s>m.z+.15f && s<m.z+m.len-.15f) return false;
        }
        return true;
    }

    void Physics(bool play)
    {
        bool support=!play || Supported();
        if(grounded) { if(!support) { grounded=false; coyote=.08f; } else y=0; }
        if(play && jumpBuffer>0 && (grounded||coyote>0)) { grounded=false; coyote=0; jumpBuffer=0; vy=JumpSpeed; Say(News.Jump); }
        if(grounded) return;
        vy-=Gravity*Dt; y+=vy*Dt;
        if(vy<0 && y<=0 && y>-.45f && support) { y=0; vy=0; grounded=true; Say(News.Land); }
        else if(y<-1.25f) { y=-1.25f; vy=11.5f; if(play) { falls++; Say(News.Fall); Hurt("掉進斷軌！被彈回來了",false,null); } }
    }

    void Zones()
    {
        if(track!=0 || foe.state!=Foe.Away || cruise>0) return;
        int z=C.Zone(s);
        if(z!=zone) { zone=z; Say(News.Zone,null,z); }
        for(int i=C.BossPoint-1;i>save;i--) if(s>=C.Starts[i]) { save=i; if(shields<full) shields++; Say(News.Save,null,i); break; }
        if(s>=C.Arena) { save=C.BossPoint; foe.phase=0; foe.struck=0; if(shields<full) shields=full; Arrive(); }
    }

    // ---------------------------------------------------------------- 加速板的飛越
    void Launch(Mark m)
    {
        flyFrom=track; flyTo=m.to; flyT=0; flyA=s;
        if(track==0 && m.to==0) { flyB=C.LeapTo; flyHigh=7.5f; }
        else if(track==0) { flyB=5; flyHigh=5; express++; }
        else { flyB=C.MergeZ; flyHigh=4; }
        state=Ride.Fly; stateTime=0; grounded=false; vy=0; boost=0; jumpBuffer=0;
        Say(News.Launch,m,m.to);
    }
    void Flying()
    {
        flyT+=Dt; invuln-=Dt;
        Slide();
        if(flyFrom==flyTo) { float k=flyT/FlyTime; s=flyA+(flyB-flyA)*Math.Min(1,k); }
        else s=flyA+speed*flyT;
        y=flyHigh*4*(flyT/FlyTime)*(1-flyT/FlyTime);
        Bites();
        if(flyT<FlyTime) return;
        track=flyTo; s=flyB; y=0; vy=0; grounded=true; state=Ride.Go; stateTime=3; speed=Top; invuln=Math.Max(invuln,.35f);
        if(track==0) foreach(var m in Marks) { if(m.z>s) break; m.done=true; }
        Say(News.Touch);
    }
    void Bites() { if(flyFrom==flyTo) Collide(); }

    /// 小熊前後 ds 公尺的軌道方位。飛越時兩條路的方位慢慢換手，鏡頭才不會跳。
    public Spot Around(float ds)
    {
        if(state!=Ride.Fly || flyFrom==flyTo) return tracks[track].path.Eval(s+ds);
        float k=Math.Clamp(flyT/FlyTime,0,1); k=k*k*(3-2*k);
        return FiberPath.Mix(tracks[flyFrom].path.Eval(flyA+speed*flyT+ds),tracks[flyTo].path.Eval(flyB-speed*(FlyTime-flyT)+ds),k);
    }
    /// 玩家在另一條路上時，這條路大約看到哪裡。
    public float Where(int t)
    {
        float a=C.ForkZ, b=C.MergeZ, len=tracks[1].end;
        if(state==Ride.Fly && flyFrom!=flyTo) { float at=t==flyFrom?flyA+speed*flyT:flyB-speed*(FlyTime-flyT); return at; }
        if(t==track) return s;
        if(t==0) return a+(b-a)*Math.Clamp(s/len,0,1);
        return s<a?s-a-10:s>b?len+s-b:(s-a)/(b-a)*len;
    }

    // ---------------------------------------------------------------- 撞到東西
    void Collide()
    {
        var l=Marks;
        while(first[track]<l.Count && l[first[track]].z<s-90) first[track]++;
        for(int i=first[track];i<l.Count;i++)
        {
            var m=l[i];
            if(m.z>s+3) break;
            if(m.done) continue;
            switch(m.kind)
            {
                case Thing.Gap: if(s>m.z+m.len+4) m.done=true; break;
                case Thing.Tip: if(s>=m.z) { m.done=true; Say(News.Tip,m,0,m.text); } break;
                case Thing.Pad:
                    if(s<m.z) break;
                    m.done=true;
                    if(m.lane==9 || MathF.Abs(x-m.lane*C.Lane)<1.25f) { Launch(m); return; }
                    break;
                case Thing.Crate: case Thing.Mover: case Thing.Wall: case Thing.Slam: case Thing.Shock:
                {
                    bool tall=m.kind is Thing.Wall or Thing.Slam;
                    float half=tall?.42f:.38f;
                    if(s-.35f>m.z+half) { m.done=true; break; }
                    if(s+.35f<m.z-half || MathF.Abs(x-m.X(Math.Max(0,m.z-s),Top))>1.2f) break;
                    if(!tall && y>=.66f) break;
                    if(state==Ride.Fly) break;
                    m.done=true; m.hit=true;
                    if(!tall && m.kind!=Thing.Shock && boost>0) { smashed++; Say(News.Smash,m); break; }
                    Say(News.Clash,m);
                    if(invuln>0) break;
                    Hurt(tall?"撞上防火牆！高的要換道":m.kind==Thing.Shock?"震波來了要跳過去！":"撞到紫霧封包！跳過去或換道",true,m);
                    break;
                }
                case Thing.Gate: case Thing.Pane:
                    if(s<m.z) break;
                    m.done=true;
                    if(m.kind==Thing.Pane && MathF.Abs(x-m.lane*C.Lane)>1.25f) break;
                    if(m.color==color)
                    {
                        passes++; m.hit=true; boost=BoostTime; Say(News.Pass,m,color);
                        if(m.live && m.kind==Thing.Gate && foe.plates>0) { foe.plates--; Say(News.Plate,m,foe.plates); }
                    }
                    else
                    {
                        wrong++; m.hit=true; Say(News.Wrong,m,m.color);
                        Hurt(m.color==0?"顏色不對！青色要切成青色相位":"顏色不對！橘色要切成橘色相位",true,m);
                    }
                    break;
                case Thing.Hoop:
                    if(s<m.z) break;
                    m.done=true;
                    if(MathF.Abs(x-m.lane*C.Lane)<1.05f && MathF.Abs(y+.9f-m.h)<1.0f) { rings++; m.hit=true; bool heal=shields<full; if(heal) shields++; else bits+=5; Say(News.Hoop,m,heal?1:0); }
                    break;
                case Thing.Bit:
                    if(s<m.z-.3f) break;
                    if(s>m.z+.6f) { m.done=true; streak=0; break; }
                    if(MathF.Abs(x-m.lane*C.Lane)<.95f && MathF.Abs(y+.75f-m.h)<.95f) { m.done=m.hit=true; bits++; streak++; Say(News.Bit,m,streak); }
                    break;
            }
            if(state==Ride.Down) return;
        }
    }

    void Hurt(string why,bool slow,Mark m)
    {
        if(invuln>0) return;
        hits++; if(!calm) shields--; invuln=1.4f*guard; streak=0; boost=0;
        if(slow) speed*=.68f;
        Say(News.Hurt,m,shields,why);
        if(shields<=0) { state=Ride.Down; stateTime=0; downs++; Say(News.Down); }
    }

    // ---------------------------------------------------------------- 防火牆核心
    void Arrive()
    {
        var f=foe;
        f.state=Foe.Arrive; f.t=0; f.plates=6; f.contact=float.MaxValue; f.flip=-1; f.color=f.phase%2; f.z=s+36;
        Say(News.FoeIn,null,f.phase);
    }
    void Attack(bool again)
    {
        var f=foe;
        f.state=Foe.Fight; f.t=0;
        if(again) f.color=1-f.color;
        float v=C.Speeds[5], start=s+v*(again?1.7f:2.1f);
        f.flip=again?-1:f.phase==0?-1:1.9f;
        // 途中會換色的話，最後一道閘門跟著換色之前的顏色
        f.contact=C.Wave(tracks[0].marks,f.phase,again,f.color,start,v);
        Say(News.FoeThrow,null,f.phase);
    }
    void Foes()
    {
        var f=foe;
        if(f.state==Foe.Away) return;
        f.t+=Dt;
        switch(f.state)
        {
            case Foe.Arrive: f.z=s+36; if(f.t>2.2f) Attack(false); break;
            case Foe.Fight:
                f.z=s+36;
                if(f.z>=f.contact) { f.z=f.contact; f.state=Foe.Dizzy; f.t=0; f.plates=0; Say(News.Dizzy,null,f.color); }
                break;
            case Foe.Dizzy:
                if(f.flip>0 && f.contact-4-s<f.flip*speed) { f.flip=-1; f.color=1-f.color; Say(News.Flip,null,f.color); }
                if(s<f.contact-4) break;
                if(color==f.color)
                {
                    f.struck++; f.t=0; f.contact=float.MaxValue; invuln=1.2f;
                    if(f.phase==2) { f.state=Foe.Broken; state=Ride.Won; stateTime=0; Say(News.Won); break; }
                    f.state=Foe.Struck; boost=BoostTime; Say(News.Strike,null,f.struck);
                }
                else
                {
                    f.state=Foe.Bounce; f.t=0; f.tries++; f.contact=float.MaxValue; wrong++; speed=-9;
                    Say(News.Bounced,null,f.color);
                    invuln=0; Hurt(f.color==0?"核心是青色的！切成青色再撞":"核心是橘色的！切成橘色再撞",false,null);
                }
                break;
            case Foe.Struck:
                f.z=Math.Max(f.z,s+Math.Min(36,6+f.t*24));
                if(f.t>1.9f) { f.phase++; save=C.BossPoint+f.phase; if(shields<full) shields++; f.tries=0; Arrive(); }
                break;
            case Foe.Bounce:
                f.z=s+Math.Min(36,5+f.t*26);
                if(f.t>1.6f) { f.plates=2; Attack(true); }
                break;
        }
    }
}
}
