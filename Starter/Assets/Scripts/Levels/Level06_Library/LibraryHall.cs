using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// 大廳：館舍、夜色、月光和燭火。座標與模型一起由 LibraryLayout.json 提供。門後的區域在 LibraryWings。
internal sealed class LibraryHall : PaintedStage
{
    [Serializable] internal struct Slot { public Vector3 p; public float yaw; public int shelf; }
    [Serializable] internal struct Track { public Vector3 p; public float yaw; }
    [Serializable]
    internal sealed class Plan
    {
        public Slot[] slots;
        public Track[] tracks;
        public Vector3[] papers,steps,flames,shafts,points;
    }

    internal sealed class Step { public Transform body; public Material paint; public float life; public Vector3 home; }

    internal Plan plan;
    internal readonly List<Step> steps=new();
    internal Transform portrait;
    internal Transform[] portraitEyes;
    internal float warmth, sunrise;
    internal Transform root;
    internal float Warm => warmth;

    readonly List<(Light light,float power,float seed)> candles=new();
    readonly List<(Light light,float power)> chandelier=new();
    Transform pendulum, chain;
    Material flame;
    Light moon;
    readonly List<Light> washes=new();
    Material dayCard, shaft;
    float lit;

    internal void Build()
    {
        plan=JsonUtility.FromJson<Plan>(Resources.Load<TextAsset>("LibraryLayout").text);
        Load("LibraryHall");
        var curtain=Find("Curtains").GetComponent<Renderer>();
        var cloth=curtain.sharedMaterials;
        for(int i=0;i<cloth.Length;i++) if(cloth[i]==Paint("LibCloth")) { cloth[i]=Own(cloth[i]); cloth[i].SetFloat("_Sway",.09f); }
        curtain.sharedMaterials=cloth;

        Night();
        Candles();
        Secrets();
        Dust(new(0,2.4f,7.5f),new(11.5f,4.6f,14.5f),620,transform);
        // 大廳的東西收在同一個支點下，人在別的區域、門又關著的時候就不畫。
        root=new GameObject("Hall").transform;
        root.SetParent(transform,false);
        for(int i=transform.childCount-1;i>=0;i--) { var t=transform.GetChild(i); if(t!=root && t.name!="Reader") t.SetParent(root,true); }
    }

    void Night()
    {
        // 一盞遠處聚光燈穿過三扇窗，窗格陰影落在家具上。
        var dir=new Vector3(-1,-.66f,.10f).normalized;
        var target=new Vector3(4.2f,2.6f,7.5f);
        moon=Lamp("Moon",LightType.Spot,target-dir*24,new Color(.50f,.70f,1),0,52);
        moon.transform.localRotation=Quaternion.LookRotation(dir);
        moon.spotAngle=32;
        moon.innerSpotAngle=30;
        moon.intensity=2300;
        moon.shadowNearPlane=10;
        Sharp(moon);
        foreach(var w in plan.shafts) washes.Add(Lamp("Window wash",LightType.Point,new(w.x-1.1f,2.9f,w.z),new Color(.30f,.50f,1),1.5f,6.5f));

        shaft=Glow(1,new Color(.050f,.092f,.20f));
        foreach(var w in plan.shafts)
            for(int i=0;i<5;i++)
            {
                float z=w.z+(i-2)*.36f, head=3.75f+Mathf.Sqrt(Mathf.Max(0,.9f-(i-2)*(i-2)*.13f))*.95f;
                Vector3 low=new(5.95f,1.3f,z), high=new(5.95f,head,z);
                float a=1.3f/-dir.y+2.1f, b=head/-dir.y;
                Card("Moon shaft",Sheet(low,low+dir*a,high+dir*b,high),shaft);
            }
        Card("Night sky",Sheet(new(16,-3,-12),new(16,-3,32),new(16,17,32),new(16,17,-12)),Glow(6,Color.white));
        dayCard=Glow(8,Color.black,Resources.Load<Texture2D>("LibDawnSky"));
        Card("Dawn sky",Sheet(new(15.6f,-3,28),new(15.6f,-3,-12),new(15.6f,11,-12),new(15.6f,11,28)),dayCard);
    }

    void Candles()
    {
        flame=Glow(5,new Color(2.6f,2.1f,1.5f));
        var body=tongue=Sheet(new(-.055f,-.03f,0),new(.055f,-.03f,0),new(.055f,.19f,0),new(-.055f,.19f,0));
        halo=Glow(7,new Color(.30f,.15f,.05f),soft);
        var round=disc=Sheet(new(-.5f,-.5f,0),new(.5f,-.5f,0),new(.5f,.5f,0),new(-.5f,.5f,0));
        foreach(var p in plan.flames) Fire(p,transform);
        void Burn(Vector3 p,Color c,float power,float range) => candles.Add((Lamp("Candle",LightType.Point,p,c,power,range),power,p.x*3.7f+p.z));
        var fire=new Color(1,.56f,.22f);
        Burn(new(-1.05f,2.35f,12.75f),fire,2.6f,5.5f);
        Burn(new(1.05f,2.35f,12.75f),fire,2.6f,5.5f);
        Burn(new(0,3.1f,12.2f),fire,1.1f,4);
        Burn(new(plan.points[0].x,1.12f,plan.points[0].z-.1f),new Color(1,.80f,.42f),1.5f,3.4f);
        Burn(new(-3.2f,4.2f,13.7f),new Color(.45f,.85f,.75f),1.0f,4);
        var lampGlow=Card("Lamp glow",round,Glow(7,new Color(.10f,.28f,.12f),soft)).transform;
        lampGlow.localPosition=plan.points[0]+Vector3.back*.2f;
        lampGlow.localScale=Vector3.one*1.5f;
        // 通關後才點亮的吊燈。
        for(int i=1;i<plan.points.Length;i++)
        {
            var f=Card("Chandelier flame",body,flame).transform;
            f.localPosition=plan.points[i];
            f.localScale=Vector3.zero;
            chandelierFlames.Add(f);
        }
        chandelier.Add((Lamp("Chandelier",LightType.Point,new(0,3.9f,6.6f),new Color(1,.68f,.34f),0,15),30));
        chandelier.Add((Lamp("Chandelier fill",LightType.Point,new(0,4.2f,11),new Color(1,.62f,.32f),0,10),12));
    }
    readonly List<Transform> chandelierFlames=new();

    void Secrets()
    {
        var track=Glow(3,new Color(.55f,1.5f,1.25f),Resources.Load<Texture2D>("LibTrack"));
        var foot=Sheet(new(-.17f,0,-.17f),new(.17f,0,-.17f),new(.17f,0,.17f),new(-.17f,0,.17f));
        for(int i=0;i<plan.tracks.Length;i++)
        {
            var t=Card("Ghost track",foot,track).transform;
            t.localRotation=Quaternion.Euler(0,plan.tracks[i].yaw,0);
            t.localPosition=plan.tracks[i].p+t.localRotation*Vector3.right*(i%2==0?.13f:-.13f);
        }
        foreach(var p in plan.steps)
        {
            var s=new Step{body=Copy("PaperStep",transform),home=p,paint=Own(Paint("LibPlain"))};
            s.body.localPosition=p;
            foreach(var r in s.body.GetComponentsInChildren<Renderer>()) r.sharedMaterial=s.paint;
            s.body.localScale=Vector3.zero;
            steps.Add(s);
        }
        portrait=Take("Portrait");
        portraitEyes=new[]{Take("PortraitEyeL",portrait),Take("PortraitEyeR",portrait)};
        pendulum=Take("Pendulum");
        chain=Take("Chandelier");
        Hide("PaperStep","PaperWad","Peeker","PeekEye","PeekPupil");
    }

    internal void Dust(Vector3 centre,Vector3 size,int count,Transform parent)
    {
        var g=new GameObject("Dust",typeof(ParticleSystem));
        g.transform.SetParent(parent,false);
        g.transform.localPosition=centre;
        var ps=g.GetComponent<ParticleSystem>();
        ps.Stop();
        var main=ps.main;
        main.maxParticles=count;
        main.startLifetime=new ParticleSystem.MinMaxCurve(8,15);
        main.startSize=new ParticleSystem.MinMaxCurve(.012f,.038f);
        main.startSpeed=0;
        main.prewarm=true;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        var e=ps.emission; e.rateOverTime=count/12f;
        var s=ps.shape; s.shapeType=ParticleSystemShapeType.Box; s.scale=size;
        var n=ps.noise; n.enabled=true; n.strength=.10f; n.frequency=.3f; n.scrollSpeed=.1f;
        var c=ps.colorOverLifetime; c.enabled=true;
        var fade=new Gradient();
        fade.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.2f),new GradientAlphaKey(1,.8f),new GradientAlphaKey(0,1)});
        c.color=fade;
        var r=g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial=Glow(4,Color.white,soft);
        r.shadowCastingMode=ShadowCastingMode.Off;
        ps.Play();
    }

    internal void Illuminate(bool on) => lit=on?1:0;
    /// 燭火：火焰和光暈。
    internal void Fire(Vector3 p,Transform parent)
    {
        Card("Flame",tongue,flame,parent).transform.localPosition=p;
        Card("Halo",disc,halo,parent).transform.localPosition=p+new Vector3(0,.06f,-.06f);
    }
    Mesh tongue, disc;
    Material halo;

    void Update()
    {
        float t=Time.time;
        warmth=Mathf.MoveTowards(warmth,lit,Time.deltaTime*.6f);
        if(!root || !root.gameObject.activeSelf) return;
        foreach(var (light,power,seed) in candles) light.intensity=power*(.82f+.34f*Mathf.PerlinNoise(t*4.2f,seed));
        foreach(var (light,power) in chandelier) light.intensity=power*warmth*(.95f+.08f*Mathf.PerlinNoise(t*3,power));
        for(int i=0;i<chandelierFlames.Count;i++) chandelierFlames[i].localScale=Vector3.one*Mathf.Clamp01(warmth*3-i*.22f);
        // 天亮的時候，同一扇窗的月光慢慢換成晨光。
        moon.color=Color.Lerp(new Color(.50f,.70f,1),new Color(1,.70f,.40f),sunrise);
        moon.intensity=Mathf.Lerp(2300*(.86f+.14f*Mathf.PerlinNoise(t*.13f,2)),4600,sunrise);
        foreach(var w in washes) { w.color=Color.Lerp(new Color(.30f,.50f,1),new Color(1,.62f,.36f),sunrise); w.intensity=Mathf.Lerp(1.5f,5,sunrise); }
        shaft.SetColor("_Color",Color.Lerp(new Color(.050f,.092f,.20f),new Color(.34f,.20f,.09f),sunrise));
        dayCard.SetColor("_Color",Color.white*(1.15f*sunrise));
        pendulum.localRotation=Quaternion.Euler(0,0,9*Mathf.Sin(t*Mathf.PI));
        chain.localRotation=Quaternion.Euler(1.6f*Mathf.Sin(t*.7f),t*1.5f,1.3f*Mathf.Cos(t*.9f));
        foreach(var s in steps)
        {
            float show=Mathf.SmoothStep(0,1,Mathf.Clamp01(s.life/.6f));
            s.body.localScale=Vector3.one*Mathf.MoveTowards(s.body.localScale.x,show,Time.deltaTime*5);
            s.body.localPosition=s.home;
            s.paint.SetFloat("_Emit",.10f+(s.life<2.5f?.22f*(.5f+.5f*Mathf.Sin(t*14)):.16f));
        }
    }
}
