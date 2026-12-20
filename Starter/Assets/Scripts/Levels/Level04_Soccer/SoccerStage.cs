using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;

namespace MingChuan.Level04_Soccer
{
/// 夜間足球場：看台、電網、聚光燈、大螢幕，以及球、靶與企鵝人牆。
internal sealed class SoccerStage : PaintedStage
{
    internal sealed class Penguin { public Transform body; public BoxCollider hit; public float fallen=-1, hop; public Vector3 home, spin; }
    internal sealed class Shard { public Transform body; public Vector3 speed, spin; public float life; }

    internal readonly Transform[] targets=new Transform[3];
    internal readonly Penguin[] wall=new Penguin[3];
    internal Transform ball, shadow, reticle, lane, counter, counterOuter, net, wallRoot;
    internal readonly Transform[] dots=new Transform[12];
    internal Material ballGlow, laneGlow, counterGlow, dotGlow;
    internal ParticleSystem sparks, smoke, fire, confetti, stars;
    internal Camera view;
    internal TrailRenderer trail;
    internal float excite, party;
    internal TMP_Text board;
    readonly Transform[] crowd=new Transform[3];
    readonly List<Shard> shards=new();
    readonly Vector3[] crowdSeat=new Vector3[3];
    Material fence, boards, trailGlow;
    Transform halo;
    Vector3 netSpeed, netScale=Vector3.one;
    float age, nextFirework;

    internal void Build()
    {
        Load("Stadium");
        Find("Stands").GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        foreach(var n in new[]{"Floods","Jumbo","Fence","Boards","Pitch","Lines","Crowd0","Crowd1","Crowd2"}) Shadows(Find(n),false);
        view=View("Penalty camera",44,120,"StadiumGrade");
        for(int i=0;i<3;i++) { crowd[i]=Take("Crowd"+i); crowdSeat[i]=crowd[i].localPosition; }
        var f=Find("Fence"); fence=Skin(f,"LibGlow"); boards=Skin(Find("Boards"),"LibGlow");
        // 觀眾席壓暗，焦點留給球場。
        foreach(var c in crowd) { Skin(c,"LibCloth").SetColor("_Tint",new Color(.50f,.48f,.62f)); Skin(c,"LibPlain").SetColor("_Tint",new Color(.55f,.52f,.64f)); }
        net=Take("Net");
        Lights();
        Actors();
        sparks=Puffs("Sparks",new Color(1.6f,1.1f,.4f),.55f,.22f,9,1.1f);
        fire=Puffs("Fire",new Color(1.5f,.55f,.12f),.45f,.75f,1.3f,-.15f);
        smoke=Puffs("Goo",new Color(.40f,.14f,.62f),1.3f,1.4f,2.6f,-.04f);
        stars=Puffs("Comic",new Color(1.6f,1.3f,.5f),.26f,2.9f,0,0,"LibBurst");
        confetti=Puffs("Confetti",new Color(.9f,.9f,1),4.5f,.20f,11,.35f);
        var cm=confetti.main; cm.startColor=new ParticleSystem.MinMaxGradient(new Color(1,.35f,.3f),new Color(.3f,.9f,1));
        Air(1);
    }

    void Lights()
    {
        Card("Dusk",Sheet(new(-95,-16,62),new(95,-16,62),new(95,46,62),new(-95,46,62)),Glow(8,Color.white,Resources.Load<Texture2D>("LibDusk")));
        // 主光沿用校園太陽的方向，兩側補上青與洋紅輪廓光。
        Lamp("Cyan rim",LightType.Point,new(-11,6,19),new Color(.20f,.75f,1),46,22);
        Lamp("Magenta rim",LightType.Point,new(12,5,18),new Color(1,.22f,.62f),34,22);
        Lamp("Goal glow",LightType.Point,new(0,4.6f,12.6f),new Color(.72f,.55f,1),9,9);
        var shaft=Glow(1,new Color(.11f,.12f,.17f));
        foreach(float a in new[]{-58f,58f})
        {
            Vector3 head=new(32*Mathf.Sin(a*Mathf.Deg2Rad),20.5f,6+32*Mathf.Cos(a*Mathf.Deg2Rad));
            for(int i=-1;i<=1;i++)
            {
                Vector3 end=new(head.x*.12f+i*4,0,8+i*1.5f), w=Vector3.Cross((end-head).normalized,Vector3.forward).normalized;
                Card("Flood beam",Sheet(head-w*1.2f,end-w*4.2f,end+w*4.2f,head+w*1.2f),shaft);
            }
            var flare=Halo(transform,new Color(.9f,.85f,.75f));
            flare.localPosition=head+Vector3.back*1.2f;
            flare.localScale=Vector3.one*13;
        }
        var t=new GameObject("Scoreboard text").AddComponent<TextMeshPro>();
        t.transform.SetParent(transform,false);
        t.transform.localPosition=new(0,10.0f,29.9f);
        t.rectTransform.sizeDelta=new(9.1f,3.7f);
        t.font=CampusZoneRegistry.Instance.Font;
        t.fontSize=15;
        t.alignment=TextAlignmentOptions.Center;
        t.color=new Color(1,.86f,.42f);
        t.enableWordWrapping=false;
        board=t;
    }

    void Actors()
    {
        for(int i=0;i<3;i++)
        {
            var t=targets[i]=Group("Target",new((i-1)*2.6f,i==1?1.05f:2.25f,15.5f));
            Copy("Target",t);
            var c=t.gameObject.AddComponent<BoxCollider>();
            c.size=new(1.62f,1.62f,.4f);
        }
        wallRoot=Group("Penguin wall",new(0,0,9.5f));
        for(int i=0;i<3;i++)
        {
            var p=wall[i]=new Penguin{body=Group("Penguin",new((i-1)*1.0f,0,0),wallRoot),home=new((i-1)*1.0f,0,0)};
            Copy("Penguin",p.body);
            p.hit=p.body.gameObject.AddComponent<BoxCollider>();
            p.hit.center=new(0,1.0f,0); p.hit.size=new(.98f,2.05f,.55f);
        }
        ball=Take("Football");
        halo=Halo(ball,Color.black);
        ballGlow=halo.GetComponent<Renderer>().sharedMaterial;
        halo.localScale=Vector3.one*1.5f;
        trail=ball.gameObject.AddComponent<TrailRenderer>();
        trail.sharedMaterial=trailGlow=Glow(9,new Color(1.2f,1.1f,.8f));
        trail.time=.24f; trail.startWidth=.40f; trail.endWidth=0; trail.minVertexDistance=.06f;
        trail.startColor=Color.white; trail.endColor=new Color(1,1,1,0);
        trail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var ringTexture=Resources.Load<Texture2D>("LibRing");
        reticle=Card("Reticle",Square(1),Glow(0,new Color(1.6f,1.2f,.3f),ringTexture)).transform;
        dotGlow=Glow(7,new Color(.5f,1.7f,1.3f),soft);
        var dot=Square(1);
        for(int i=0;i<dots.Length;i++) dots[i]=Card("Arc",dot,dotGlow).transform;
        laneGlow=Glow(9,new Color(1.3f,.12f,.45f));
        lane=Card("Danger lane",Sheet(new(-.62f,0,0),new(-.62f,0,13.6f),new(.62f,0,13.6f),new(.62f,0,0)),laneGlow).transform;
        counterGlow=Glow(0,Color.white,ringTexture);
        counter=Card("Counter",Flat(2.3f),counterGlow).transform;
        counterOuter=Card("Counter timing",Flat(2.3f),counterGlow).transform;
        for(int i=0;i<42;i++)
        {
            var s=new Shard{body=Copy("Shard",transform)};
            s.body.gameObject.SetActive(false);
            shards.Add(s);
        }
        Hide("Target","Penguin","Octo_Glove","Shard");
    }

    internal void Tint(Color core,Color tail) { ballGlow.SetColor("_Color",core); trailGlow.SetColor("_Color",tail); halo.gameObject.SetActive(core.maxColorComponent>.01f); }

    internal void Break(Vector3 p,int count)
    {
        foreach(var s in shards)
        {
            if(s.life>0) continue;
            s.life=1.6f;
            s.body.gameObject.SetActive(true);
            s.body.localPosition=p+Random.insideUnitSphere*.5f;
            s.speed=new(Random.Range(-4f,4f),Random.Range(1f,6.5f),Random.Range(-7f,-.5f));
            s.spin=Random.insideUnitSphere*720;
            if(--count==0) return;
        }
    }

    internal void Bulge(float power) => netSpeed.z+=power;

    internal void Topple(Penguin p,float way)
    {
        p.fallen=0; p.hit.enabled=false; p.spin=new(way*Random.Range(1.5f,3.5f),5.6f,5);
    }

    internal void StandUp() { foreach(var p in wall) { p.fallen=-1; p.hit.enabled=true; p.body.localPosition=p.home; p.body.localRotation=Quaternion.identity; } }

    internal void Tick(float dt)
    {
        age+=dt;
        excite=Mathf.MoveTowards(excite,.22f,dt*.45f);
        for(int i=0;i<3;i++) crowd[i].localPosition=crowdSeat[i]+Vector3.up*(.34f*excite*Mathf.Abs(Mathf.Sin(age*(5+excite*3)+i*1.05f)));
        fence.SetFloat("_Emit",1.1f+.9f*Mathf.PerlinNoise(age*9,0)+excite*1.6f);
        boards.SetFloat("_Emit",.8f+.5f*Mathf.Sin(age*(2+excite*8))+excite);
        for(int i=0;i<3;i++) targets[i].localRotation=Quaternion.Euler(6*Mathf.Sin(age*1.7f+i),12*Mathf.Sin(age*1.3f+i*2),0);
        foreach(var p in wall)
        {
            if(p.fallen<0)
            {
                float h=Mathf.Abs(Mathf.Sin(age*4.2f+p.home.x*.9f));
                p.hop=Mathf.MoveTowards(p.hop,0,dt*2.4f);
                p.body.localPosition=p.home+Vector3.up*(.12f*h+.5f*Mathf.Sin(p.hop*Mathf.PI));
                p.body.localScale=new(1+.05f*(1-h),1-.06f*(1-h),1+.05f*(1-h));
                p.body.localRotation=Quaternion.Euler(0,0,4*Mathf.Sin(age*4.2f+p.home.x));
                continue;
            }
            // 被火焰球撞飛後落地滾動，重整人牆時才站起來。
            p.fallen+=dt;
            p.spin.y-=15*dt;
            var q=p.body.localPosition+p.spin*dt;
            if(q.y<.25f) { q.y=.25f; p.spin=new(p.spin.x*.5f,-p.spin.y*.35f,p.spin.z*.5f); }
            p.body.localPosition=q;
            p.body.localRotation=Quaternion.Euler(Mathf.Min(620*p.fallen,450),0,p.spin.x*40*Mathf.Min(1,p.fallen));
        }
        foreach(var s in shards)
        {
            if(s.life<=0) continue;
            s.life-=dt; s.speed.y-=14*dt;
            var q=s.body.localPosition+s.speed*dt;
            if(q.y<.05f) { q.y=.05f; s.speed=new(s.speed.x*.6f,-s.speed.y*.4f,s.speed.z*.6f); }
            s.body.localPosition=q;
            s.body.localRotation=Quaternion.Euler(s.spin*s.life);
            s.body.localScale=Vector3.one*Mathf.Clamp01(s.life*2);
            if(s.life<=0) s.body.gameObject.SetActive(false);
        }
        netSpeed.z+=((1-netScale.z)*190-netSpeed.z*7)*dt;
        netScale.z=Mathf.Clamp(netScale.z+netSpeed.z*dt,.55f,1.9f);
        net.localScale=netScale;
        counter.localRotation=Quaternion.Euler(0,age*60,0);
        reticle.localRotation=Quaternion.Euler(0,0,age*80);
        if(party<=0) return;
        party+=dt;
        Air(Mathf.Max(0,1-party));
        if(party<nextFirework) return;
        nextFirework=party+.24f;
        Burst(confetti,transform.TransformPoint(new Vector3(Random.Range(-7f,7f),Random.Range(5f,8),Random.Range(6f,13))),34);
        Burst(sparks,transform.TransformPoint(new Vector3(Random.Range(-13f,13f),Random.Range(9f,16),27)),46);
    }

    /// 紫霧越濃夜色越紫，淨化後球場轉亮。
    void Air(float fog) => Air(Color.Lerp(new Color(.50f,.60f,.80f),new Color(.20f,.20f,.44f),fog),Color.Lerp(new Color(.22f,.34f,.24f),new Color(.10f,.09f,.22f),fog),
        Color.Lerp(new Color(.25f,.30f,.48f),new Color(.10f,.06f,.22f),fog),.0055f,Color.Lerp(new Color(2.1f,2.0f,1.8f),new Color(1.75f,1.66f,1.62f),fog),.86f);

    internal void Celebrate() { party=.01f; nextFirework=0; excite=1.4f; }
    internal void Calm() { party=0; Air(1); }
}
}
