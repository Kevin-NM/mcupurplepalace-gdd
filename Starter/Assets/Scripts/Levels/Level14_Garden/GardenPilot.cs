using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level14_Garden
{
/// 自動玩家，只有測試用。看規則的狀態決定下一步，所以從任何亂掉的局面都能接著玩完。
internal sealed class GardenPilot
{
    internal readonly GardenSim sim; internal float pause=.1f, lag; internal int wrong; internal bool batch=true; internal Action<string> Say=_=>{};
    internal GardenInput input; internal float yaw; internal int stuck, tries; readonly Stack<IEnumerator> stack=new(); readonly System.Random dice;
    internal GardenPilot(GardenSim s,int seed=1) { sim=s; dice=new System.Random(seed); yaw=s.who.yaw; stack.Push(Main()); }
    GardenWalker Me => sim.who; V Pos => sim.who.pos;

    /// 想一次：回傳現在要按的鍵；yaw 是想看的方向。
    internal GardenInput Think()
    {
        input=new GardenInput{season=-1};
        for(int guard=0;guard<50 && stack.Count>0;guard++) { var top=stack.Peek(); if(!top.MoveNext()) { stack.Pop(); continue; } if(top.Current is IEnumerator e) { stack.Push(e); continue; } break; }
        return input;
    }

    // ---------------------------------------------------------------- 基本動作
    IEnumerator Wait(float s) { float end=sim.time+s; while(sim.time<end) yield return null; }
    IEnumerator Till(Func<bool> done,float limit) { float end=sim.time+limit; while(!done() && sim.time<end) yield return null; }
    IEnumerator Season(int s,float settle=.5f) { if(sim.season==s) yield break; float end=sim.time+4; while(sim.season!=s && sim.time<end) { input.season=s; yield return null; yield return null; } yield return Wait(settle); }
    IEnumerator Tap() { input.use=true; yield return null; yield return Wait(.1f); }
    IEnumerator Lamp() { input.lamp=true; yield return null; yield return Wait(.5f); }
    IEnumerator Face(V at,float s=.35f) { float end=sim.time+s; while(sim.time<end) { yaw=Mathf.Atan2(at.x-Pos.x,at.z-Pos.z)*Mathf.Rad2Deg; yield return null; } }
    /// 沒想到答案前會先發呆，也會先試錯一兩季。
    IEnumerator Ponder(int right) { yield return Wait(pause*(.7f+.6f*(float)dice.NextDouble())); for(int i=0;i<wrong;i++) { int s=dice.Next(4); if(s!=right) { yield return Season(s,1.2f+pause*.4f); } } }

    // ---------------------------------------------------------------- 找路：用同一份地面規則鋪格子
    const float Cell=.3f; static readonly int[] Around={1,0,-1,0,0,1,0,-1,1,1,1,-1,-1,1,-1,-1};
    sealed class Node { internal int x,z; internal float y,g,f; internal Node from; }
    internal List<V> Route(V a,V b,float near,float drop)
    {
        var open=new SortedSet<(float f,int id)>(); var nodes=new List<Node>(); var best=new Dictionary<(int,int,int),float>(); var g=sim.ground; var start=new Node{x=Mathf.RoundToInt(a.x/Cell),z=Mathf.RoundToInt(a.z/Cell),y=a.y}; int id=0; nodes.Add(start); open.Add((0,id)); int count=0;
        while(open.Count>0 && count++<26000)
        {
            var top=open.Min; open.Remove(top); var n=nodes[top.id]; float px=n==start?a.x:n.x*Cell, pz=n==start?a.z:n.z*Cell; if(n.from!=null && best.TryGetValue((n.x,n.z,Mathf.RoundToInt(n.y*2)),out var known) && known<n.g-1e-4f) continue;
            if((px-b.x)*(px-b.x)+(pz-b.z)*(pz-b.z)<near*near && Mathf.Abs(n.y-b.y)<1.4f) { var path=new List<V>(); for(var k=n;k!=start && k!=null;k=k.from) path.Add(new V(k.x*Cell,k.y,k.z*Cell)); path.Reverse(); return path; }
            for(int i=0;i<8;i++)
            {
int dx=Around[i*2], dz=Around[i*2+1];
                var p=new V((n.x+dx)*Cell,n.y,(n.z+dz)*Cell); var f=g.Under(p,n.y+.468f,out float h,out var pad,out _); if(f==Floor.None || h<n.y-drop || pad!=null && (pad.bounce>0 || (p.x-pad.x)*(p.x-pad.x)+(p.z-pad.z)*(p.z-pad.z)>(pad.r+.05f)*(pad.r+.05f))) continue; if(h<g.Drown(new V(p.x,h+.05f,p.z))) continue;
                var q=g.Push(new V(p.x,h,p.z),h,.46f); if((q-new V(p.x,h,p.z)).sqrMagnitude>.0025f) continue;
                float cost=n.g+Cell*(dx!=0 && dz!=0?1.414f:1)+(n.y-h>.4f?1.5f:0)+(pad!=null?1.6f*((p.x-pad.x)*(p.x-pad.x)+(p.z-pad.z)*(p.z-pad.z))/pad.r:0); var key=(n.x+dx,n.z+dz,Mathf.RoundToInt(h*2)); if(best.TryGetValue(key,out var was) && was<=cost) continue; best[key]=cost;
                nodes.Add(new Node{x=n.x+dx,z=n.z+dz,y=h,g=cost,from=n}); float ex=p.x-b.x, ez=p.z-b.z; open.Add((cost+Mathf.Sqrt(ex*ex+ez*ez),++id));
            }
        }
        return null;
    }
    internal bool arrived;
    IEnumerator Walk(V to,float near=.35f,float drop=.4f,float limit=60)
    {
        arrived=false; float end=sim.time+limit, still=0; int falls=sim.falls; var zone=sim.zone; yield return Till(()=>Me.grounded && Me.sink<=0 && !Me.Flying,4); var path=Route(Pos,to,near,drop); if(path==null) { Say($"no route {Pos} to {to} on {Me.floor}"); yield break; } int at=0; var last=Pos; float tick=sim.time, replan=0;
        while(sim.time<end)
        {
            if(GardenSim.Flat(Pos-to)<near+.05f && Mathf.Abs(Pos.y-to.y)<1.6f) { arrived=true; break; } if(sim.falls>falls || sim.zone!=zone && (sim.zone>=Zone.Chase) || sim.zone==Zone.Chase && sim.fog.calm>1.3f && replan>0) yield break;
            while(at<path.Count-1 && GardenSim.Flat(path[at]-Pos)<(Mathf.Abs(path[at+1].y-path[at].y)>.08f?.16f:.42f) && (path[at].y<Pos.y+.12f)) at++; if(at>=path.Count) { arrived=GardenSim.Flat(Pos-to)<near+.3f; break; }
            var goal=GardenSim.Flat(path[at]-Pos)<.12f?to:path[at]; yaw=Mathf.Atan2(goal.x-Pos.x,goal.z-Pos.z)*Mathf.Rad2Deg; float off=Mathf.Abs(Mathf.DeltaAngle(Me.yaw,yaw)); input.move=new Vector2(0,off<14?1:off<40?.5f:0);
            if(sim.time-tick>.5f) { still=GardenSim.Flat(Pos-last)<.12f && off<40?still+.5f:0; last=Pos; tick=sim.time; if(still>=1f || GardenSim.Flat(path[at]-Pos)>1.6f) { if(++replan>5) { stuck++; Say($"stuck at {Pos} heading {path[at]}"); yield break; } path=Route(Pos,to,near,drop); at=0; still=0; if(path==null) { Say($"lost at {Pos} to {to} on {Me.floor}"); yield break; } } }
            yield return null;
        }
    }
    /// 去一個地方；走不到就換一季再試。
    IEnumerator Travel(V to,float near=.35f,float drop=3.2f)
    {
        var z=sim.zone; yield return Walk(to,near,drop); if(arrived || sim.zone==Zone.Chase || sim.zone!=z && z<Zone.Chase && sim.zone==Zone.Finale) yield break;
        foreach(int s in new[]{3,0,1,2}) { yield return Season(s,1.3f); yield return Walk(to,near,drop); if(arrived) yield break; }
        yield return Walk(to,near,3.2f); if(arrived) yield break; Say($"no way from {Pos} to {to}"); tries++; input.restart=true; yield return null; yield return Wait(.3f);
    }
    static V At(float x,float z,float y=0) => new(x,y,z);

    // ---------------------------------------------------------------- 整關
    IEnumerator Main()
    {
        while(!sim.finished)
        {
            yield return Wait(.05f);
            yield return Till(()=>Me.grounded && Me.sink<=0 && !Me.Flying,5);
            if(sim.zone==Zone.Finale) { yield return Finale(); continue; } if(sim.zone==Zone.Chase) { yield return Run(); continue; }
            int next=-1; foreach(int i in new[]{0,3,2,1,4,5}) if(!sim.items[i].Got && (i<4 || sim.Solved(i-4))) { next=i; break; }
            bool west=sim.items[4].Got || !sim.Solved(0), carry=sim.Held>0;
            if(sim.items[5].state==Treasure.State.Waiting || Pos.x>21 && !sim.items[5].Got) next=5; else if(Pos.x<-21 && !sim.items[4].Got) next=4;
            if(carry && (!batch || next<0 || next>=4 && Pos.x>-21 && Pos.x<21)) { if(sim.bolted && Pos.x>40) yield return Unbolt(); yield return Travel(At(-1.9f,-8.6f),.6f,3); if(!arrived) continue; yield return Face(GardenSim.Tree); yield return Tap(); yield return Till(()=>{ foreach(var t in sim.items) if(t.state==Treasure.State.Flying) return false; return true; },4); yield return Wait(pause); continue; }
            if(next<0) { bool flying=false; foreach(var t in sim.items) flying|=t.state==Treasure.State.Flying; if(flying) { yield return Wait(.3f); continue; } yield return Peak(); continue; }
            Say($"goal {next} at {sim.time:F0}s"); yield return next switch{0=>Cliff(),1=>Tower(),2=>Court(),3=>Island(),4=>Valley(),_=>Grove()};
        }
    }
    IEnumerator Cliff() { yield return Travel(At(11.2f,-7.4f)); yield return Ponder(0); yield return Season(0,1.4f); yield return Walk(At(15.2f,-4.3f,3),.7f); }
    IEnumerator Island()
    {
        var r=sim.rafts[0]; if(Me.on!=r.pad) { yield return Season(3,1); yield return Travel(r.at,.3f); if(Me.on!=r.pad) yield break; } yield return Ponder(1); if(Me.on!=r.pad) yield break; yield return Season(1,0); yield return Till(()=>Pos.y>1.9f,4); yield return Walk(At(-6.6f,4.4f,2),.5f);
    }
    IEnumerator Court()
    {
        yield return Travel(At(-10.4f,-4.4f),.4f,3); if(!arrived) yield break; if(!sim.scale.blown) { yield return Ponder(2); yield return Season(2,2.2f); } if(wrong>0) { yield return Walk(sim.scale.at,.4f); yield return Wait(1.5f+pause); yield return Walk(At(-13.6f,-2.6f),.5f); } yield return Ponder(3); yield return Season(3); yield return Till(()=>sim.scale.door.open>=1,5); yield return Walk(At(-16.5f,5.4f),.2f);
    }
    IEnumerator Tower()
    {
        var r=sim.rafts[1]; if(Pos.y<3.2f) { if(Me.on!=r.pad) { yield return Season(3,1); yield return Travel(r.at,.3f,3); if(Me.on!=r.pad) yield break; } yield return Ponder(1); if(Me.on!=r.pad) yield break; yield return Season(1,0); yield return Till(()=>Pos.y>3.6f,4); yield return Walk(At(1.55f,8.9f,3.6f),.35f); if(!arrived) yield break; }
        yield return Ponder(0); yield return Season(0,1.5f); yield return Walk(At(4.2f,8.5f,7.4f),.25f);
    }
    IEnumerator Valley()
    {
        if(!sim.milled)
        {
            yield return Travel(At(-38.4f,-13.9f),.5f,3); if(!arrived) yield break; yield return Ponder(3); yield return Season(3); yield return Till(()=>sim.dam.ice>=1,4); yield return Ponder(3); yield return Season(3); yield return Till(()=>sim.dam.ice>=1,4); yield return Season(0); yield return Till(()=>sim.milled,7); if(!sim.milled) yield break;
        }
        if(Pos.y<2.2f || Pos.x>-44) { yield return Travel(At(-47.0f,-11.0f,2.4f),.5f); if(!arrived) yield break; }
        if(!sim.heapV.Firm) { yield return Ponder(2); yield return Season(2); yield return Till(()=>sim.heapV.leaves>=1,3); yield return Wait(pause*.5f); yield return Season(3); yield return Till(()=>sim.heapV.Firm,3); }
        yield return Walk(At(-56.6f,-11.0f,4.6f),.3f); if(sim.items[4].Got) yield return Wait(pause);
    }
    IEnumerator Unbolt() { yield return Travel(At(41.0f,-14.4f),.5f); if(sim.prompt==Prompt.Bolt) yield return Tap(); yield return Till(()=>sim.bolt.open>=1,4); }
    IEnumerator Grove()
    {
        if(Pos.x<40 && sim.bolted)
        {
            yield return Season(3,1.2f); yield return Travel(At(36.4f,1.2f),.3f); if(Me.on!=sim.fling.pad) yield break; yield return Ponder(3); if(sim.season!=3) yield return Season(3); if(Me.on!=sim.fling.pad) { yield return Walk(At(36.4f,1.2f),.3f); yield return Wait(.3f); } yield return Season(0,0); yield return Wait(.3f); yield return Till(()=>!Me.Flying,3); if(Pos.x<40) yield break;
        }
        if(sim.placed) yield return Lamp(); if(sim.plot.stage==Plot.Empty) { yield return Travel(At(53.6f,-7.6f),.5f); yield return Tap(); yield return Ponder(1); }
        if(!sim.owned) { yield return Travel(At(50.2f,-7.6f),.5f); yield return Wait(pause); yield return Tap(); yield return Wait(.6f); }
        yield return Travel(At(53.6f,-7.6f),.6f); for(int i=0;i<3 && sim.plot.stage<Plot.Ripe;i++) { int s=Mathf.Max(0,sim.plot.stage-1); yield return Wait(pause*.6f); yield return Season(s,.2f); int was=sim.plot.stage; yield return Till(()=>sim.plot.stage>was,3); }
        yield return Till(()=>sim.items[5].state==Treasure.State.Waiting,4); if(sim.items[5].state==Treasure.State.Waiting) yield return Walk(At(54.6f,-7.0f),.4f); if(sim.bolted) { yield return Wait(pause); yield return Unbolt(); }
    }
    IEnumerator Peak()
    {
        if(Pos.y<4.8f)
        {
            if(sim.placed && Pos.z<44.6f) yield return Lamp();
            if(Pos.z<44.6f)
            {
                yield return Travel(At(16.6f,34.4f,2),.8f); if(!arrived) yield break; yield return Ponder(3); yield return Season(3); yield return Till(()=>sim.snowman.form>=1,3); yield return Walk(At(14.6f,36.0f,2),.4f); yield return Till(()=>sim.snowman.onPlate,8); if(!sim.snowman.onPlate) yield break;
                yield return Wait(pause); yield return Face(sim.plate); yield return Lamp(); if(wrong==0) {} else yield return Wait(pause); yield return Season(0,1.2f); yield return Till(()=>sim.stone.open>=1,4); if(sim.stone.open<1) yield break;
            }
            else yield return Season(0,1.2f);
            yield return Walk(At(3.2f,49.2f,5.2f),.5f); if(!arrived) { tries++; if(tries>3) { input.restart=true; yield return null; } yield break; }
        }
        if(sim.placed) yield return Lamp(); yield return Travel(At(3.0f,49.0f,5.2f),.35f); if(!arrived) yield break; yield return Ponder(2); if(!sim.heapP.Firm || sim.tank.ice<1) { yield return Season(2); yield return Till(()=>sim.heapP.leaves>=1,3); yield return Season(3); yield return Till(()=>sim.heapP.Firm && sim.tank.ice>=1,5); }
        yield return Wait(pause); yield return Face(At(3.0f,53)); yield return Lamp(); if(!sim.clock.Lit(sim.heapP.At)) yield break; yield return Season(0); yield return Till(()=>sim.slit.open>=1,5); yield return Walk(At(3.0f,56.7f,7.6f),.25f);
    }
    IEnumerator Run()
    {
        yield return Till(()=>Me.grounded && Me.sink<=0,3); if(sim.placed) yield return Lamp(); float x=Pos.x, z=Pos.z; if(lag>0) yield return Wait(lag);
        if(z>52 && x>-7.4f) { yield return Walk(At(-5.6f,57.0f,5.2f),.4f); if(!arrived) yield break; yield return Wait(lag); yield return Season(2,.3f); yield return Till(()=>sim.swept,2); yield return Walk(At(-12.4f,56.2f,5.2f),.6f); }
        else if(z>50.2f) { yield return Walk(At(-14,51.0f,5.2f),.4f); yield return Wait(lag); yield return Season(3,.35f); yield return Walk(At(-14,43.6f,5.2f),.5f); }
        else if(z>41.2f) { if(z>44.9f) { yield return Walk(At(-14,43.6f,5.2f),.5f); yield break; } yield return Walk(At(-14.4f,42.0f,5.2f),.3f); yield return Wait(lag); yield return Season(1,.8f); yield return Walk(At(-14.2f,33.6f,5.2f),.4f); }
        else if(z>31.3f) { if(Pos.y<5.4f) { if(z>34.8f) { yield return Walk(At(-14.2f,33.6f,5.2f),.4f); yield break; } yield return Walk(At(-16.4f,33.0f,5.2f),.3f); yield return Wait(lag); yield return Season(0,1.2f); } yield return Walk(At(-13.4f,30.6f,7.5f),.5f); }
        else yield return Walk(At(-13.3f,19.0f),.5f);
        yield return Wait(.05f);
    }
    IEnumerator Finale()
    {
        var f=sim.fog; int now=f.stage; yield return Till(()=>f.calm<=0,4);
        if(now==1)
        {
            if(f.frozen<=0) { if(sim.ground.InPond(Pos)) yield return Walk(At(-1.8f,-3.6f),.5f); yield return Ponder(3); if(sim.season==3) yield return Season(2,1); yield return Till(()=>sim.ground.InPond(f.pos) && f.swoop<5,6); yield return Season(3,1); }
            if(f.frozen>0) { yield return Wait(Mathf.Min(pause,3)); yield return Season(0,1); }
        }
        else if(now==2)
        {
            if(sim.placed) yield return Lamp();
            if(sim.bed.stage==Plot.Empty) { yield return Travel(At(-.6f,-6.2f),.5f); yield return Wait(pause*.5f); yield return Tap(); }
            int stage=sim.bed.stage; if(stage>Plot.Empty && stage<Plot.Ripe) { yield return Wait(Mathf.Min(pause*.5f,1.5f)); yield return Season(stage-1,.2f); yield return Till(()=>sim.bed.stage!=stage || f.stage!=2,2.5f); } else yield return Till(()=>f.stage!=2,2);
        }
        else if(now==3)
        {
            if(sim.placed && GardenSim.Flat(sim.clock.lamp.at-GardenSim.Tree)>4.3f) yield return Lamp();
            if(!sim.placed) { yield return Travel(At(-2.2f,-8.6f),.4f); yield return Wait(pause); yield return Face(GardenSim.Tree); yield return Lamp(); }
            if(sim.season==sim.clock.lamp.season) { yield return Wait(pause); yield return Season((sim.season+1)%4,.5f); } yield return Till(()=>f.stage!=3,2.5f);
        }
        yield return Wait(.1f);
    }
}
}
