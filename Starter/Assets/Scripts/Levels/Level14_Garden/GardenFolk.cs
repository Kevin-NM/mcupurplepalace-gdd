using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;
using Random = UnityEngine.Random;

namespace MingChuan.Level14_Garden
{
/// 四季的居民與紫霧。春天的蜜蜂帶路，夏天的青蛙肚皮是彈床，秋天的松鼠愛丟橡實也會開南瓜，冬天的雪人很重、很黏人。
internal sealed class GardenFolk
{
    readonly GardenStage s; readonly GardenSim sim; readonly SeasonClock clock; internal Action<string,V,float> Sound=(_,_,_)=>{}; internal Action Bonk=()=>{};
    static float Face(V d) => Mathf.Atan2(-d.x,-d.z)*Mathf.Rad2Deg;

    // ---------------------------------------------------------------- 蜜蜂
    sealed class Bee { internal Transform t,l,r; internal V at; internal float seed; internal Bouncy size=new(); }
    readonly Bee[] bees=new Bee[6]; float buzz;
    // ---------------------------------------------------------------- 青蛙
    readonly Transform[] frogs=new Transform[2]; readonly Bouncy[] up={new(),new()}; readonly float[] squash=new float[2]; float croak=3;
    // ---------------------------------------------------------------- 松鼠
    readonly Transform squirrel, tail, acorn; readonly Bouncy pop=new(); V at, den, goal, nutFrom, nutTo; float yaw, hop, throwIn=3, nut=9; internal int bonks;
    // ---------------------------------------------------------------- 雪人
    readonly Transform snowman, kit; readonly Bouncy tall=new(); float melt;
    // ---------------------------------------------------------------- 紫霧
    readonly Transform fog, body, eyes, lid, mouth, iceBlock; readonly Transform[] wear=new Transform[4]; readonly Bouncy[] on={new(),new(),new(),new()}; readonly Bouncy jump=new(); internal readonly ParticleSystem trailFog; float blink=2, size, shed; readonly Material goo; V last; float turn;
    internal V FogAt => fog.localPosition;

    internal GardenFolk(GardenStage stage,GardenSim sim)
    {
        s=stage; this.sim=sim; clock=sim.clock;
        for(int i=0;i<bees.Length;i++) { var b=bees[i]=new Bee{seed=i*1.7f}; b.t=s.Copy("Bee_Body",s.transform); b.l=s.Copy("Bee_L",b.t); b.r=s.Copy("Bee_R",b.t); b.l.localPosition=new V(-.05f,.12f,0); b.r.localPosition=new V(.05f,.12f,0); GardenStage.Shadows(b.t,false); }
        for(int i=0;i<2;i++) { frogs[i]=s.Copy("Frog",s.transform); var p=sim.frogs[i]; frogs[i].localPosition=new V(p.x,0,p.z); }
        squirrel=s.Copy("Squirrel",s.transform); tail=s.Copy("Squirrel_Tail",squirrel); tail.localPosition=new V(0,.12f,.14f); acorn=s.Group("Acorn",V.zero); { var k=s.Copy("LotusPod",acorn); k.localPosition=V.zero; k.localScale=V.one*.9f; } at=den=goal=sim.ground.Spot("burrow").At; acorn.gameObject.SetActive(false);
        snowman=s.Take("Snowman"); kit=s.Take("Snowman_Kit");
        fog=s.Group("Purple fog king",V.zero); body=s.Take("Fog_Body",fog); eyes=s.Take("Fog_Eyes",fog); lid=s.Take("Fog_Lid",fog); mouth=s.Take("Fog_Mouth",fog); for(int i=0;i<4;i++) { wear[i]=s.Take("Fog_Wear"+i,fog); wear[i].localPosition=new V(0,i==3?.62f:i==2?-.10f:.62f,i==2?-.05f:0); if(i==2) wear[i].localRotation=Quaternion.Euler(0,0,0); s.Flat(wear[i],1.52f); } s.Flat(eyes,1.52f); s.Flat(mouth,1.52f);
        body.localPosition=V.zero; eyes.localPosition=new V(0,.16f,-.80f); lid.localPosition=new V(0,.16f,-.84f); mouth.localPosition=new V(0,-.22f,-.92f); goo=s.Mine(body); goo.SetFloat("_Scale",1.1f); goo.SetFloat("_Level",1.25f); iceBlock=s.Copy("IceHeap",fog); iceBlock.localPosition=V.down*.75f; GardenStage.Shadows(body,true);
        trailFog=s.Puffs("Fog trail",new Color(.62f,.34f,.86f),1.6f,1.3f,.7f,-.06f); var m=trailFog.main; m.maxParticles=300; trailFog.GetComponent<ParticleSystemRenderer>().sharedMaterial=s.Soft(new Color(.50f,.26f,.72f,.55f)); fog.gameObject.SetActive(false);
    }
    internal void Boing(V p) { for(int i=0;i<2;i++) if(GardenSim.Flat(p-frogs[i].localPosition)<2) squash[i]=1; }
    internal void Shed() { shed=1; jump.v=5; }

    internal void Tick(float dt,float time,V eye,bool play)
    {
        Bees(dt,time,eye); Frogs(dt,time,eye); Squirrel(dt,time,eye,play); Snowman(dt,time,eye); Fog(dt,time,eye);
    }

    /// 蜜蜂先繞著玩家，附近有春天的押花就飛過去打轉。
    void Bees(float dt,float time,V eye)
    {
        V hive=sim.ground.Spot("hive").At, focus=eye+new V(0,.7f,0); float wide=3.2f; if(sim.zone==Zone.Grove && eye.x>40) { focus=hive+V.up*.4f; wide=1.5f; } float best=16; for(int i=0;i<GardenSim.Presses;i++) if(!sim.press[i] && GardenSim.PressSeason[i]==0 && (sim.pressAt[i]-eye).magnitude<best) { best=(sim.pressAt[i]-eye).magnitude; focus=sim.pressAt[i]; wide=.8f; }
        if(sim.fog.stage==4) focus=sim.fog.pos; int awake=0;
        foreach(var b in bees)
        {
            bool spring=clock.At(b.at)==SeasonClock.Spring; float k=Mathf.Max(0,b.size.Tick(spring?1:0,dt,100,12)); b.t.gameObject.SetActive(k>.03f); float u=time*.9f+b.seed*2; var want=focus+new V(Mathf.Sin(u)*wide,.35f*Mathf.Sin(u*2.1f+b.seed),Mathf.Cos(u*.83f+b.seed)*wide); if(!spring) want.y=Mathf.Max(.2f,want.y-2); if((want-b.at).magnitude>26) b.at=want;
            var d=want-b.at; b.at+=d*(1-Mathf.Exp(-2.2f*dt)); if(k<.03f) continue; awake++; b.t.localPosition=b.at; b.t.localScale=V.one*(.85f*k*Mathf.Clamp01(((b.at-eye).magnitude-.8f)/1.2f)); if(d.sqrMagnitude>1e-5f) b.t.localRotation=Quaternion.Slerp(b.t.localRotation,Quaternion.Euler(Mathf.Clamp(d.y*20,-25,25),Face(d),0),1-Mathf.Exp(-7*dt)); float f=40*Mathf.Sin(time*70+b.seed); b.l.localRotation=Quaternion.Euler(0,0,-f); b.r.localRotation=Quaternion.Euler(0,0,f);
        }
        if((buzz-=dt)<0 && awake>0) { buzz=Random.Range(2.4f,5); var b=bees[Random.Range(0,bees.Length)]; if((b.at-eye).magnitude<7) Sound("bee",b.at,.7f); }
    }

    /// 只有夏天會坐出來；其他季節埋在土裡，只露出眼睛。
    void Frogs(float dt,float time,V eye)
    {
        croak-=dt;
        for(int i=0;i<2;i++)
        {
            var p=sim.frogs[i]; float k=up[i].Tick(p.live?1:0,dt,120,10); squash[i]=Mathf.MoveTowards(squash[i],0,dt*2.4f); float q=squash[i]>0?.42f*Mathf.Sin(squash[i]*15)*squash[i]:.03f*Mathf.Sin(time*2.4f+i); var t=frogs[i]; bool near=(t.localPosition-eye).magnitude<38; t.gameObject.SetActive(near); if(!near) continue;
            t.localPosition=new V(p.x,Mathf.Lerp(-.50f,.02f+(i==0?.18f:0),k),p.z); t.localScale=new V(1.15f*(1+q*.5f),1.15f*Mathf.Max(.2f,1-q),1.15f*(1+q*.5f)); t.localRotation=Quaternion.Slerp(t.localRotation,Quaternion.Euler(0,Face(eye-t.localPosition),0),1-Mathf.Exp(-1.5f*dt));
            if(croak<0 && p.live && (t.localPosition-eye).magnitude<16) { croak=Random.Range(3f,6f); squash[i]=.35f; Sound("ribbit",t.localPosition,1); }
        }
        if(croak<0) croak=2;
    }

    void Squirrel(float dt,float time,V eye,bool play)
    {
        V here=den; bool job=false; if(sim.plot.stage==Plot.Ripe) { here=sim.plot.at; job=true; } else if(sim.zone==Zone.Finale && sim.bed.stage==Plot.Ripe) { here=sim.bed.at; job=true; } else if(sim.zone==Zone.Valley) here=sim.ground.Spot("heapV").At+new V(2.8f,0,1.8f); else if(sim.zone==Zone.Grove) here=new V(eye.x>40?45.2f:27.6f,0,eye.x>40?-11.4f:-8.4f); else if(sim.zone==Zone.Peak) here=eye.y>5?new V(6.8f,5.2f,53.4f):new V(4.6f,2,40.4f);
        if((here-den).sqrMagnitude>1) { den=here; at=den; }
        bool out_=clock.At(at+V.up*.3f)==SeasonClock.Autumn; float k=Mathf.Max(0,pop.Tick(out_?1:0,dt,130,10)); squirrel.gameObject.SetActive(k>.03f); throwIn-=out_?dt:0;
        if(k>.03f)
        {
            if(job) goal=here+new V(0,1.16f,0); else if((goal-at).magnitude<.15f || (goal-den).magnitude>6) { if(Random.value<dt*.5f) goal=den+new V(Random.Range(-1.6f,1.6f),0,Random.Range(-1.6f,1.6f)); }
            var d=goal-at; bool go=d.magnitude>.1f; if(go) { at+=d.normalized*Mathf.Min(d.magnitude,dt*(job?6:3.2f)); hop+=dt*13; yaw=Face(d); } else yaw=Mathf.LerpAngle(yaw,Face(eye-at),1-Mathf.Exp(-6*dt));
            squirrel.localPosition=at+V.up*(go?.13f*Mathf.Abs(Mathf.Sin(hop)):job?.10f*Mathf.Abs(Mathf.Sin(time*19)):0); squirrel.localScale=V.one*(1.25f*k); squirrel.localRotation=Quaternion.Euler(job && !go?14*Mathf.Sin(time*19):0,yaw,0); tail.localRotation=Quaternion.Euler(8*Mathf.Sin(time*5),10*Mathf.Sin(time*3.1f),0);
            // 搗蛋：離得夠近就丟一顆橡實
            var far=eye-at; if(play && !job && throwIn<0 && far.magnitude is >2.4f and <8.5f) { throwIn=Random.Range(6f,10f); nut=0; nutFrom=at+V.up*.7f; nutTo=eye+V.up*.1f; acorn.gameObject.SetActive(true); Sound("squeak",at,1); }
        }
        if(nut<1.2f)
        {
            float was=nut; nut+=dt; float t=nut/.62f; if(t<1) { acorn.localPosition=V.Lerp(nutFrom,nutTo,t)+V.up*(1.3f*4*t*(1-t)*.6f); acorn.localRotation=Quaternion.Euler(nut*900,0,nut*600); }
            else { if(was<.62f && (eye-nutTo).magnitude<.75f) { bonks++; Bonk(); Sound("bonk",eye,1); } acorn.localPosition+=V.down*dt*3; } if(nut>=1.2f) acorn.gameObject.SetActive(false);
        }
    }

    void Snowman(float dt,float time,V eye)
    {
        var m=sim.snowman; bool near=sim.zone==Zone.Peak || sim.zone==Zone.Home && sim.fog.stage==4; float k=near?m.form:0; melt=Mathf.Lerp(melt,k,1-Mathf.Exp(-9*dt)); float t=tall.Tick(k>.5f?1:0,dt,140,9); snowman.gameObject.SetActive(near); kit.gameObject.SetActive(near); if(!near) return;
        float j=m.walking?Mathf.Abs(Mathf.Sin(m.hop*9)):0; float face=m.walking?m.yaw+180:Face(eye-m.pos); var r=Quaternion.Euler(0,Mathf.LerpAngle(snowman.localEulerAngles.y,face,1-Mathf.Exp(-7*dt)),0);
        snowman.localRotation=r; snowman.localPosition=m.pos+V.up*(.22f*j); snowman.localScale=new V(1.15f*Mathf.Lerp(1.5f,1,melt),1.15f*Mathf.Max(.05f,t)*(1-.10f*(1-j)*(m.walking?1:0)),1.15f*Mathf.Lerp(1.5f,1,melt));
        // 融化後帽子和圍巾掉在水灘上
        kit.localRotation=r; kit.localPosition=m.pos+V.up*(.22f*j-1.0f*(1-Mathf.Clamp01(t))); kit.localScale=V.one*1.15f; if(m.walking && (int)(m.hop*9/Mathf.PI)!=(int)((m.hop-dt)*9/Mathf.PI)) Sound("hop",m.pos,.8f);
    }

    void Fog(float dt,float time,V eye)
    {
        var f=sim.fog; bool here=sim.zone>=Zone.Chase && f.stage<5; fog.gameObject.SetActive(here); if(!here) return;
        size=Mathf.Lerp(size,f.stage switch{0=>1.35f,1=>1.25f,2=>1.0f,3=>.72f,_=>.9f},1-Mathf.Exp(-3*dt)); shed=Mathf.MoveTowards(shed,0,dt*1.2f); var p=f.pos+V.up*(sim.zone==Zone.Chase?1.05f:.55f); if((p-fog.localPosition).magnitude>9) fog.localPosition=p; var was=fog.localPosition;
        fog.localPosition=V.Lerp(was,p,1-Mathf.Exp(-8*dt)); if(f.frozen<=0) fog.localPosition+=V.up*(.10f*Mathf.Sin(time*2.3f)*dt*8); var to=eye-fog.localPosition; turn=Mathf.LerpAngle(turn,Face(to),1-Mathf.Exp(-6*dt)); bool ah=f.sneeze>0, stuck=f.frozen>0; float sn=ah?Mathf.Sin(f.sneeze*26)*.10f*Mathf.Clamp01(f.sneeze*2):0, j=jump.Tick(0,dt,130,8);
        fog.localRotation=Quaternion.Euler(stuck?12:ah?-14*Mathf.Clamp01(f.sneeze):0,turn+(stuck?0:4*Mathf.Sin(time*1.7f)),stuck?14:f.stage==3 && f.tear>0?18*Mathf.Sin(time*40)*f.tear:0); float puff=1+.05f*Mathf.Sin(time*3.1f)+sn+j*.12f; fog.localScale=V.one*size; body.localScale=stuck?V.one:new V(puff*(1+.8f*f.tear),2-puff-.25f*f.tear,puff);
        blink-=dt; if(blink<-.13f) blink=Random.Range(1.6f,4f); lid.gameObject.SetActive(blink<0 || ah); lid.localScale=new V(1,1,1); mouth.localScale=V.one*(stuck?.7f:ah?1.8f:f.gap<4 && sim.zone==Zone.Chase?1.5f:1+.15f*Mathf.Sin(time*4)); iceBlock.gameObject.SetActive(stuck); iceBlock.localScale=V.one*1.05f; goo.SetFloat("_Level",Mathf.Lerp(stuck?.8f:1.25f,2.6f,shed));
        for(int i=0;i<4;i++) { float k=Mathf.Max(0,on[i].Tick(i==f.wear && f.stage<4?1:0,dt,170,11)); wear[i].gameObject.SetActive(k>.03f); wear[i].localScale=V.one*k*(i==2?1.25f:1.05f); }
        if(!stuck && Random.value<dt*(sim.zone==Zone.Chase?26:12)) GardenStage.Burst(trailFog,s.transform.TransformPoint(fog.localPosition+Random.insideUnitSphere*.6f*size),1);
    }
}
}
