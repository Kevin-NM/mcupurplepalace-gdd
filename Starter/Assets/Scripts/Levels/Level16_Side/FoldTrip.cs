using System;
using System.Collections.Generic;

namespace MingChuan.Level16_Side
{
public enum FoldNote { Jump, Land, Bump, Fold, Open, Blocked, NoFloor, Danger, Spring, Flag, Star, Crane, Key, Door, Pedal, Seal, Push, Pin, Hunt, Escape, Fell, Rolled, Caught, Wound, Goal }

/// 一章的規則：旗子、撿東西、踏板、疊圖、探照燈籠、紙人、捲紙的霧。不依賴 Unity，每秒固定 120 步，遊戲和證明跑同一份。
public sealed class FoldTrip
{
    public const float Seen=.45f, Clear=.45f;
    public readonly FoldLayout plan; public readonly FoldWorld world; public readonly FoldBody body;
    public int mark, stars, cranes, pins; public bool key, hunting, over, calm;   // calm 只給證明用：沒有燈籠、紙人和霧
    /// 自由模式的調整：燈籠耐心、紙捲快慢；safe 是燈籠看不見、紙捲追不上。
    public float patience=1, haste=1; public bool safe;
    public readonly bool[] got, found, pulled, fled;
    public float seen, roll=-99, door;                  // 被燈籠看到多久了、霧捲到哪裡、鐵捲門開了多少
    public readonly List<(FoldNote note,int i)> notes=new();
    int hunt=-1, stood=-1;                              // 正在追的那一捲、腳下的踏板

    public FoldTrip(FoldLayout p)
    {
        p.Tidy(); plan=p; world=new FoldWorld(p); body=new FoldBody(world); got=new bool[p.stars.Length]; found=new bool[p.cranes.Length]; pulled=new bool[p.pins.Length]; fled=new bool[p.rolls.Length];
    }
    public FoldTrip(FoldTrip o)
    {
        plan=o.plan; world=new FoldWorld(o.world); body=new FoldBody(world); body.Copy(o.body); got=(bool[])o.got.Clone(); found=(bool[])o.found.Clone(); pulled=(bool[])o.pulled.Clone(); fled=(bool[])o.fled.Clone();
        calm=o.calm; mark=o.mark; stars=o.stars; cranes=o.cranes; pins=o.pins; key=o.key; hunting=o.hunting; over=o.over; seen=o.seen; roll=o.roll; door=o.door; hunt=o.hunt; stood=o.stood; patience=o.patience; haste=o.haste; safe=o.safe;
    }
    void Note(FoldNote n,int i=0) => notes.Add((n,i));

    // ---------------------------------------------------------------- 站到旗子旁邊
    public void Stand(int i)
    {
        mark=i; var f=plan.flags[i]; body.Place(f.x,f.y,f.z); for(int k=0;k<4;k++) body.Step(0,0,false,false); body.jumped=body.landed=false; seen=0; hunting=false; hunt=-1; stood=-1; roll=-99;
        // 追到一半跌倒：霧退回去，離這面旗子遠一點再追。
        for(int k=0;k<plan.rolls.Length;k++) if(!fled[k] && f.x>plan.rolls[k].x0 && f.x<plan.rolls[k].x1) Hunt(k,2.5f);
    }
    void Hunt(int k,float more) { hunt=k; hunting=true; roll=body.X-plan.rolls[k].lead-more; Note(FoldNote.Hunt,k); }

    // ---------------------------------------------------------------- 翻頁
    /// 翻下去會壓在紙人或紙輪上就先不翻，和被紙擋住一樣標出來。
    public FoldReply Flip(bool side=false)
    {
        if(!body.flat && Danger(true)) { Note(FoldNote.Danger); return FoldReply.Blocked; }
        var r=body.Flip(side); Note(r switch { FoldReply.Folded=>FoldNote.Fold, FoldReply.Opened=>FoldNote.Open, FoldReply.NoFloor=>FoldNote.NoFloor, _=>FoldNote.Blocked },body.blocker);
        if(body.sprung) Note(FoldNote.Spring); if(r==FoldReply.Folded) Match(); return r;
    }
    void Match()
    {
        for(int s=0;s<plan.seals.Length;s++)
        {
            var q=plan.seals[s]; if(q.side==1!=body.aside) continue; int o=world.Gear(q.opens); if(world.now.step[o]!=0) continue; bool fits=true;
            for(int k=0;k<q.gears.Length;k++) fits&=world.now.step[world.Gear(q.gears[k])]==q.want[k];
            if(fits) { world.now.step[o]=1; Note(FoldNote.Seal,s); }
        }
    }
    /// 紙輪和紙人：2D 碰到整張圖，3D 只碰得到那一張紙。
    public bool Danger(bool sheet) => body.Rolled(sheet) || sheet && !calm && Foe()>=0;
    public int Foe()
    {
        for(int i=0;i<plan.foes.Length;i++) { var f=plan.foes[i]; if(world.FoeUp(i) && Math.Abs(world.FoeX(i)-body.X)<f.w*.8f+FoldWorld.Half && body.y<f.y+f.h*.9f && body.y+FoldWorld.Tall>f.y) return i; }
        return -1;
    }

    // ---------------------------------------------------------------- 一步
    public void Step(float mx,float mz,bool press,bool hold)
    {
        if(body.retry>0 && Danger(true)) body.retry=0;
        body.Step(mx,mz,press,hold); var b=body;
        if(b.late) { Note(FoldNote.Fold); Match(); }
        if(b.jumped) Note(FoldNote.Jump); if(b.landed) Note(FoldNote.Land); if(b.bumped) Note(FoldNote.Bump); if(b.toppled>=0) Note(FoldNote.Push,b.toppled);
        if(over) return;
        float x=b.X, z=b.Z;
        for(int i=0;i<plan.foes.Length && !b.flat;i++)
        {
            var f=plan.foes[i]; if(!world.FoeUp(i) || b.y>f.y+f.h || Math.Abs(world.FoeX(i)-x)>f.w+FoldWorld.Half || Math.Abs(f.z-z)>FoldWorld.Half+.08f) continue;
            if(Math.Abs(b.vz)>1) { world.now.step[world.Gear(f.gear)]=1; Note(FoldNote.Push,-1-i); }
        }
        if(b.Lost) { Fall(FoldNote.Fell); return; }
        if(Danger(b.flat)) { Fall(FoldNote.Rolled); return; }
        bool lit=false; if(b.flat && !calm && !safe) for(int i=0;i<plan.eyes.Length;i++) { var e=plan.eyes[i]; lit|=Math.Abs(world.EyeX(i)-b.X)<e.w+FoldWorld.Half*.5f && b.y<e.y; }
        seen=lit?seen+FoldWorld.Tick:Math.Max(0,seen-FoldWorld.Tick*2); if(seen>Seen*patience) { Fall(FoldNote.Caught); return; }
        if(!calm) Chase(); if(over) return;
        Collect(); Pedals(); Flags();
    }
    void Fall(FoldNote why) { over=true; Note(why); }
    void Chase()
    {
        for(int k=0;k<plan.rolls.Length && !hunting;k++) if(!fled[k] && body.X>plan.rolls[k].x0) Hunt(k,0);
        if(!hunting) return; var r=plan.rolls[hunt]; roll=Math.Max(roll+r.speed*haste*FoldWorld.Tick,body.X-r.lead-3); if(safe) roll=Math.Min(roll,body.X-1.2f);
        if(roll>=r.x1 || body.X>r.x1+5 && body.grounded) { fled[hunt]=true; hunting=false; Note(FoldNote.Escape,hunt); return; }
        if(roll>body.X-.2f) Fall(FoldNote.Wound);
    }
    void Collect()
    {
        for(int i=0;i<got.Length;i++) if(!got[i] && body.Touch(plan.stars[i],Clear)) { got[i]=true; stars++; Note(FoldNote.Star,i); }
        for(int i=0;i<found.Length;i++) if(!found[i] && body.Touch(plan.cranes[i],Clear)) { found[i]=true; cranes++; Note(FoldNote.Crane,i); }
        for(int i=0;i<pulled.Length;i++) if(!pulled[i] && body.Touch(plan.pins[i],Clear)) { pulled[i]=true; pins++; Note(FoldNote.Pin,i); if(pins==pulled.Length) { over=true; Note(FoldNote.Goal); } }
        if(world.shutter<0) return;
        if(!key && body.Touch(plan.key,Clear)) { key=true; Note(FoldNote.Key); }
        if(key && door<=0 && body.AtShutter) { door=.001f; Note(FoldNote.Door); }
        if(door>0 && door<1) { door=Math.Min(1,door+FoldWorld.Tick/.8f); if(door>.45f) world.open=true; }
    }
    void Pedals()
    {
        int on=-1; if(!body.flat && body.grounded) for(int i=0;i<plan.pedals.Length;i++) { var p=plan.pedals[i]; if(Math.Abs(body.x-p.x)<.75f && Math.Abs(body.z-p.z)<.75f && Math.Abs(body.y-p.y)<.3f) on=i; }
        if(on>=0 && on!=stood) { foreach(var n in plan.pedals[on].gears) { int g=world.Gear(n); world.now.step[g]=(world.now.step[g]+1)%plan.gears[g].n; } Note(FoldNote.Pedal,on); }
        // 要走遠一點才算離開踏板，站在邊上不會一直踩到。
        if(on>=0 || stood>=0 && (Math.Abs(body.X-plan.pedals[stood].x)>1.05f || Math.Abs(body.Z-plan.pedals[stood].z)>1.05f)) stood=on;
    }
    void Flags()
    {
        if(!body.grounded) return;
        for(int i=mark+1;i<plan.flags.Length;i++)
        {
            var f=plan.flags[i]; if(f.near>0?Math.Abs(body.X-f.x)>f.near || Math.Abs(body.Z-f.z)>f.near || Math.Abs(body.y-f.y)>.5f:body.X<f.x-.5f) continue;
            mark=i; Note(FoldNote.Flag,i);
        }
        if(body.X>=plan.goal) { over=true; Note(FoldNote.Goal); }
    }
}
}
