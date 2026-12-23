using System;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level14_Garden
{
/// 躲在天文台裡的紫霧。先沿著後山小路追，換季會讓牠打噴嚏停一下；到了櫻花樹下，用前面學過的三招脫掉牠三層外套。
/// 追到只會被抱一下，回到這一段的起點。
internal sealed class PurpleFog
{
    readonly GardenSim sim; readonly float[] mile; internal readonly float length;
    internal V pos; internal int wear=3, stage, safe; internal float awake, sneeze, gap, along=-9, mine, calm, frozen, swoop, tear, hug, free, creep; float sneezed, orbit, learnt; V lunge; int learning=-1; bool over;
    internal PurpleFog(GardenSim s)
    {
        sim=s; var t=s.ground.trail; mile=new float[t.Length]; for(int i=1;i<t.Length;i++) mile[i]=mile[i-1]+GardenSim.Flat(t[i].At-t[i-1].At); length=mile[^1]; pos=t[0].At;
    }

    // ---------------------------------------------------------------- 路
    internal static readonly V Birth=new(3.3f,10.3f,59.3f);       // 從望遠鏡頭冒出來
    internal V On(float m) { var t=sim.ground.trail; if(m<=0) return V.Lerp(t[0].At,Birth,-m/7); for(int i=1;i<t.Length;i++) if(m<=mile[i]) return V.Lerp(t[i-1].At,t[i].At,(m-mile[i-1])/(mile[i]-mile[i-1])); return t[^1].At; }
    /// 玩家走到路上的哪裡：只在現在的附近找，繞路不會跳段。
    float Project(V p,float near)
    {
        var t=sim.ground.trail; float best=1e9f, at=near;
        for(int i=1;i<t.Length;i++) { if(mile[i]<near-14 || mile[i-1]>near+14) continue; V a=t[i-1].At, d=t[i].At-a; d.y=0; var q=p-a; q.y=0; float k=Mathf.Clamp01(V.Dot(q,d)/d.sqrMagnitude), e=(q-d*k).sqrMagnitude; if(e<best) { best=e; at=mile[i-1]+k*(mile[i]-mile[i-1]); } }
        return at;
    }

    internal void Wake() { awake=0; along=-7; mine=0; calm=1.6f; sim.veil.off=true; wear=sim.season; pos=Birth; }
    /// 換季是玩家唯一的武器：霧還穿著上一季的衣服，會愣住打個噴嚏。連續亂轉的效果比較小。
    internal void Turned(int s)
    {
        learning=s; learnt=0;
        if(sim.zone==Zone.Chase && awake>1) { float good=sim.time-sneezed>2.6f?1.7f:.5f; sneezed=sim.time; sneeze=Mathf.Max(sneeze,good); sim.Cue("sneeze",pos); }
        if(sim.zone==Zone.Finale && stage==2 && creep>0) { creep=Mathf.Max(0,creep-.42f); sneeze=.8f; sim.Cue("sneeze",pos); }
    }
    internal void Again()
    {
        sim.Recall();
        sim.who.Place(sim.Safe(safe),safe switch{0=>-90,1=>210,2=>180,_=>200}); mine=Project(sim.who.pos,safe switch{0=>5,1=>13,2=>27,_=>36}); along=mine-10; calm=1.4f; sneeze=0; over=false;
    }
    internal void Retry() { if(stage>4) return; int s=Mathf.Max(1,stage); Begin(s); }
    void Begin(int s)
    {
        stage=s; frozen=tear=creep=hug=swoop=0; calm=1.2f; orbit=0; over=false; if(s<3) sim.Recall(); if(s==2) { sim.bed.stage=Plot.Empty; sim.bed.t=0; } sim.Cue("stage"+s,GardenSim.Tree);
    }

    internal void Tick(float dt)
    {
        if(sim.zone<Zone.Chase) return; awake+=dt; calm-=dt; sneeze=Mathf.MoveTowards(sneeze,0,dt); hug=Mathf.MoveTowards(hug,0,dt);
        // 換季幾秒後，牠也學會穿新的季節
        if(learning>=0 && (learnt+=dt)>3.2f) { wear=learning; learning=-1; }
        if(sim.zone==Zone.Chase) Chase(dt); else Finale(dt);
    }

    void Chase(float dt)
    {
        var who=sim.who; mine=Project(who.pos,mine);
        for(int i=safe+1;i<4;i++) if(who.grounded && who.on==null && mine>Project(sim.Safe(i),i switch{1=>13,2=>27,_=>36})-.6f && Mathf.Abs(who.pos.y-sim.Safe(i).y)<.4f) { safe=i; sim.Cue("safe",who.pos); }
        gap=mine-along; float pace=sneeze>0 || calm>0?0:gap>13?4.2f:wear==sim.season?2.5f:1.7f; if(who.sink>0 || who.Flying) pace=0; along=Mathf.Min(along+pace*sim.haste*dt,mine-.3f); pos=On(along)+V.up*.2f;
        // 不會失敗時只打個噴嚏；掉到山下的人還是要送回小路，不然走不回來
        if(gap<1.25f && calm<=0 && who.sink<=0) { sim.caught++; hug=.9f; if(sim.calm) { sim.Cue("sneeze",pos); var here=On(mine); if(GardenSim.Flat(who.pos-here)<3.5f && Mathf.Abs(who.pos.y-here.y)<1.5f) { along=mine-9; calm=1.4f; } else Again(); return; } sim.Cue("hug",who.pos); Again(); return; }
        if(who.pos.z<20.2f) { sim.zone=Zone.Finale; sim.Cue("enter5",who.pos); pos=On(length); Begin(1); calm=2.6f; }
    }

    // ---------------------------------------------------------------- 櫻花樹下的三層外套
    internal V Orbit(float a) => new(-.4f+3.2f*Mathf.Cos(a),.35f,2.4f+1.9f*Mathf.Sin(a));
    void Finale(float dt)
    {
        var who=sim.who; var clock=sim.clock;
        switch(stage)
        {
            case 1:
                // 冷不防凍住牠：牠在水面上時轉冬天，再用春天的大水沖掉外套
                if(frozen>0)
                {
                    frozen-=dt; int now=clock.At(pos); if(now==SeasonClock.Spring) { sim.Cue("coat1",pos); Begin(2); return; }
                    if(now!=SeasonClock.Winter || frozen<=0) { frozen=0; calm=.8f; sim.Cue("shake",pos); } break;
                }
                orbit+=dt*(sneeze>0?.2f:.62f); var home=Orbit(orbit); swoop=calm>0?0:swoop+dt; float s=Mathf.Clamp01(1-Mathf.Abs(swoop-7f)/1.1f); if(swoop is >5.9f and <6f) { lunge=who.pos; } if(swoop>8.1f) swoop=0;
                var goal=V.Lerp(home,V.Lerp(home,new V(lunge.x,.35f,lunge.z),.82f),s*s*(3-2*s)); pos=V.Lerp(pos,goal,1-Mathf.Exp(-(s>0?9:3)*dt)); if(s>.5f && hug<=0 && GardenSim.Flat(pos-who.pos)<1.5f) { hug=.6f; var d=who.pos-pos; d.y=0; who.velocity+=d.normalized*5; sim.Cue("boo",pos); }
                bool cold=clock.At(pos)==SeasonClock.Winter; if(cold && over && calm<=0 && sim.ground.InPond(pos)) { frozen=11; pos.y=.1f; sim.Cue("frozen",pos); } if(calm<=0) over=!cold; else if(cold) over=false; break;
            case 2:
                // 種一輪南瓜。牠會慢慢飄過去踩，一換季就被風推回來
                if(sim.bed.stage is Plot.Seed or Plot.Sprout or Plot.Vine && calm<=0 && sneeze<=0) creep+=dt/8.5f; pos=V.Lerp(pos,V.Lerp(GardenSim.Tree+V.up*.6f+new V(1.6f,0,.4f),sim.bed.at+V.up*.4f,creep),1-Mathf.Exp(-4*dt));
                if(creep>=1) { creep=0; calm=2; sim.bed.stage=Plot.Seed; sim.bed.t=0; sim.Cue("trample",sim.bed.at); }
                if(sim.bed.stage==Plot.Ripe && sim.bed.t>1.5f) { sim.bed.stage=Plot.Open; sim.Cue("coat2",sim.bed.at); Begin(3); } break;
            case 3:
                // 牠學會跟著你一起換季了。把燈籠留在樹旁，再轉到別的季節，兩邊一拉就破
                wear=sim.season; pos=V.Lerp(pos,GardenSim.Tree+new V(.9f*Mathf.Sin(sim.time*.7f),1.5f,-1.2f),1-Mathf.Exp(-4*dt)); bool torn=sim.placed && clock.lamp.r>3 && GardenSim.Flat(clock.lamp.at-GardenSim.Tree)<GardenSim.LampRadius+1.1f && clock.lamp.season!=sim.season && calm<=0; tear=Mathf.MoveTowards(tear,torn?1:0,dt*(torn?.75f:1.5f));
                if(tear>=1) { stage=4; free=0; sim.items[6].state=Treasure.State.Flying; sim.items[6].clock=-.6f; sim.Cue("coat3",pos); } break;
            case 4: free+=dt; pos.y+=dt*(.6f+free); if(free>2.4f) { stage=5; sim.finished=true; sim.Cue("bloom",GardenSim.Tree); } break;
        }
    }
}
}
