using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

/// 建立館舍、夜色、月光和燭火。座標與模型一起由 LibraryLayout.json 提供。
internal sealed class LibraryHall : MonoBehaviour
{
    [Serializable] internal struct Solid { public float x0,z0,x1,z1; }
    [Serializable] internal struct Slot { public Vector3 p; public float yaw; public int shelf; }
    [Serializable] internal struct Track { public Vector3 p; public float yaw; }
    [Serializable]
    internal sealed class Plan
    {
        public Solid[] solids;
        public Slot[] slots;
        public Track[] tracks;
        public Vector3[] papers,steps,flames,shafts,points;
    }

    internal sealed class Step { public Transform body; public Material paint; public float life; public Vector3 home; }
    internal sealed class Wad { public Transform body; public float rest; }

    internal const float Balcony=2.6f;
    internal Plan plan;
    internal readonly List<Step> steps=new();
    internal readonly List<Wad> wads=new();
    internal Transform portrait;
    internal Transform[] portraitEyes;
    internal float warmth;

    readonly Dictionary<string,Material> paints=new();
    readonly List<Object> owned=new();
    readonly List<(Light light,float power,float seed)> candles=new();
    readonly List<(Light light,float power)> chandelier=new();
    GameObject model;
    Transform pendulum, chain;
    Material flame;
    Light moon;
    Texture2D soft;
    float lit;

    internal Material Glow(float mode,Color color,Texture mask=null)
    {
        var m=new Material(Resources.Load<Shader>("LibraryGlow"));
        m.SetFloat("_Mode",mode);
        m.SetColor("_Color",color);
        if(mask) m.SetTexture("_BaseMap",mask);
        owned.Add(m);
        return m;
    }

    internal Material Own(Material m)
    {
        var copy=new Material(m);
        owned.Add(copy);
        return copy;
    }

    internal Material Paint(string name)
    {
        if(paints.TryGetValue(name,out var m)) return m;
        m=new Material(Resources.Load<Shader>("LibrarySurface"));
        var map=Resources.Load<Texture2D>(name);
        if(map) m.SetTexture("_BaseMap",map);
        (float spec,float gloss,float metal,float emit)=name switch
        {
            "LibBrass" => (1.5f,38,1,0),
            "LibFloor" => (.34f,46,0,0),
            "LibWood" => (.20f,22,0,0),
            "LibBooks" => (.22f,26,0,0),
            "LibShiny" => (1.1f,90,0,0),
            "LibGlow" => (0,20,0,1.5f),
            "LibCloth" => (.05f,8,0,0),
            "LibPortrait" => (.25f,30,0,.03f),
            _ => (.07f,14,0,0f)
        };
        m.SetFloat("_Spec",spec);
        m.SetFloat("_Gloss",gloss);
        m.SetFloat("_Metal",metal);
        m.SetFloat("_Emit",emit);
        m.SetFloat("_Rim",metal>0?.22f:.6f);
        owned.Add(m);
        return paints[name]=m;
    }

    /// 把模型零件放進沒有旋轉的支點，方便用關卡座標操作。
    internal Transform Take(string name,Transform parent=null)
    {
        var part=Find(name);
        var pivot=new GameObject(name+" pivot").transform;
        pivot.SetParent(transform,false);
        pivot.position=part.position;
        part.SetParent(pivot,true);
        if(parent) pivot.SetParent(parent,true);
        return pivot;
    }

    internal Transform Copy(string name,Transform parent)
    {
        var part=Instantiate(Find(name).gameObject);
        part.name=name;
        var t=part.transform;
        t.rotation=Find(name).rotation;
        t.localScale=Find(name).lossyScale;
        part.SetActive(true);
        var pivot=new GameObject(name+" pivot").transform;
        t.SetParent(pivot,true);
        t.localPosition=Vector3.zero;
        pivot.SetParent(parent,false);
        return pivot;
    }

    Transform Find(string name)
    {
        foreach(var t in GetComponentsInChildren<Transform>(true)) if(t.name==name) return t;
        throw new MissingReferenceException("Library model has no part named "+name);
    }

    internal static void Shadows(Transform t,bool on)
    {
        foreach(var r in t.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode=on?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
    }

    internal Light Lamp(string name,LightType type,Vector3 p,Color color,float power,float range,Transform parent=null)
    {
        var l=new GameObject(name).AddComponent<Light>();
        l.transform.SetParent(parent?parent:transform,false);
        l.transform.localPosition=p;
        l.type=type;
        l.color=color;
        l.intensity=power;
        l.range=range;
        l.shadows=LightShadows.None;
        return l;
    }

    internal static void Sharp(Light l)
    {
        l.shadows=LightShadows.Soft;
        l.gameObject.AddComponent<UniversalAdditionalLightData>(); // 預設就是最高階陰影解析度
    }

    internal GameObject Card(string name,Mesh mesh,Material m,Transform parent=null)
    {
        var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        g.transform.SetParent(parent?parent:transform,false);
        g.GetComponent<MeshFilter>().sharedMesh=mesh;
        var r=g.GetComponent<MeshRenderer>();
        r.sharedMaterial=m;
        r.shadowCastingMode=ShadowCastingMode.Off;
        r.receiveShadows=false;
        return g;
    }

    internal Transform Halo(Transform parent,Color color)
    {
        var t=Card("Aura",Sheet(new(-.5f,-.5f,0),new(.5f,-.5f,0),new(.5f,.5f,0),new(-.5f,.5f,0)),Glow(7,color,soft),parent).transform;
        return t;
    }

    internal Mesh Sheet(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
    {
        var m=new Mesh{name="Sheet",vertices=new[]{a,b,c,d},uv=new[]{new Vector2(0,0),new(1,0),new(1,1),new(0,1)},
            colors=new[]{Color.white,Color.white,Color.white,Color.white},triangles=new[]{0,1,2,0,2,3}};
        m.RecalculateNormals();
        m.RecalculateBounds();
        owned.Add(m);
        return m;
    }

    internal void Build()
    {
        plan=JsonUtility.FromJson<Plan>(Resources.Load<TextAsset>("LibraryLayout").text);
        soft=Resources.Load<Texture2D>("LibSoft");
        model=Instantiate(Resources.Load<GameObject>("LibraryHall"),transform);
        model.transform.localPosition=Vector3.zero;
        model.transform.localRotation=Quaternion.Euler(0,180,0)*model.transform.localRotation;
        foreach(var r in model.GetComponentsInChildren<Renderer>())
        {
            var m=r.sharedMaterials;
            for(int i=0;i<m.Length;i++) m[i]=Paint(m[i].name);
            r.sharedMaterials=m;
            r.shadowCastingMode=ShadowCastingMode.TwoSided;
        }
        var curtain=Find("Curtains").GetComponent<Renderer>();
        var cloth=curtain.sharedMaterials;
        for(int i=0;i<cloth.Length;i++) if(cloth[i]==Paint("LibCloth")) { cloth[i]=Own(cloth[i]); cloth[i].SetFloat("_Sway",.09f); }
        curtain.sharedMaterials=cloth;

        Night();
        Candles();
        Secrets();
        Dust();
        Ambient();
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
        foreach(var w in plan.shafts) Lamp("Window wash",LightType.Point,new(w.x-1.1f,2.9f,w.z),new Color(.30f,.50f,1),1.5f,6.5f);

        var shaft=Glow(1,new Color(.050f,.092f,.20f));
        foreach(var w in plan.shafts)
            for(int i=0;i<5;i++)
            {
                float z=w.z+(i-2)*.36f, head=3.75f+Mathf.Sqrt(Mathf.Max(0,.9f-(i-2)*(i-2)*.13f))*.95f;
                Vector3 low=new(5.95f,1.3f,z), high=new(5.95f,head,z);
                float a=1.3f/-dir.y+2.1f, b=head/-dir.y;
                Card("Moon shaft",Sheet(low,low+dir*a,high+dir*b,high),shaft);
            }
        Card("Night sky",Sheet(new(16,-3,-12),new(16,-3,32),new(16,17,32),new(16,17,-12)),Glow(6,Color.white));
    }

    void Candles()
    {
        flame=Glow(5,new Color(2.6f,2.1f,1.5f));
        var body=Sheet(new(-.055f,-.03f,0),new(.055f,-.03f,0),new(.055f,.19f,0),new(-.055f,.19f,0));
        var halo=Glow(7,new Color(.30f,.15f,.05f),soft);
        var round=Sheet(new(-.5f,-.5f,0),new(.5f,-.5f,0),new(.5f,.5f,0),new(-.5f,.5f,0));
        foreach(var p in plan.flames)
        {
            Card("Flame",body,flame).transform.localPosition=p;
            Card("Halo",round,halo).transform.localPosition=p+new Vector3(0,.06f,-.06f);
        }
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
        foreach(var p in plan.papers)
        {
            var w=new Wad{body=Copy("PaperWad",transform)};
            w.body.localPosition=p;
            w.body.localRotation=Quaternion.Euler(0,p.x*97,0);
            wads.Add(w);
        }
        portrait=Take("Portrait");
        portraitEyes=new[]{Take("PortraitEyeL",portrait),Take("PortraitEyeR",portrait)};
        pendulum=Take("Pendulum");
        chain=Take("Chandelier");
        foreach(var name in new[]{"PaperStep","PaperWad","Peeker","PeekEye","PeekPupil"}) Find(name).gameObject.SetActive(false);
    }

    void Dust()
    {
        var g=new GameObject("Dust",typeof(ParticleSystem));
        g.transform.SetParent(transform,false);
        g.transform.localPosition=new(0,2.4f,7.5f);
        var ps=g.GetComponent<ParticleSystem>();
        ps.Stop();
        var main=ps.main;
        main.maxParticles=620;
        main.startLifetime=new ParticleSystem.MinMaxCurve(8,15);
        main.startSize=new ParticleSystem.MinMaxCurve(.012f,.038f);
        main.startSpeed=0;
        main.prewarm=true;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        var e=ps.emission; e.rateOverTime=52;
        var s=ps.shape; s.shapeType=ParticleSystemShapeType.Box; s.scale=new(11.5f,4.6f,14.5f);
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

    void Ambient()
    {
        float w=warmth;
        Shader.SetGlobalVector("_LibSky",Vector4.Lerp(new(.092f,.128f,.290f),new(.36f,.28f,.26f),w));
        Shader.SetGlobalVector("_LibGround",Vector4.Lerp(new(.076f,.050f,.128f),new(.26f,.16f,.14f),w));
        Shader.SetGlobalVector("_LibFog",Vector4.Lerp(new(.030f,.046f,.135f,.030f),new(.22f,.14f,.12f,.010f),w));
    }

    void Update()
    {
        float t=Time.time;
        warmth=Mathf.MoveTowards(warmth,lit,Time.deltaTime*.6f);
        Ambient();
        foreach(var (light,power,seed) in candles) light.intensity=power*(.82f+.34f*Mathf.PerlinNoise(t*4.2f,seed));
        foreach(var (light,power) in chandelier) light.intensity=power*warmth*(.95f+.08f*Mathf.PerlinNoise(t*3,power));
        for(int i=0;i<chandelierFlames.Count;i++) chandelierFlames[i].localScale=Vector3.one*Mathf.Clamp01(warmth*3-i*.22f);
        moon.intensity=2300*(.86f+.14f*Mathf.PerlinNoise(t*.13f,2));
        pendulum.localRotation=Quaternion.Euler(0,0,9*Mathf.Sin(t*Mathf.PI));
        chain.localRotation=Quaternion.Euler(1.6f*Mathf.Sin(t*.7f),t*1.5f,1.3f*Mathf.Cos(t*.9f));
        foreach(var s in steps)
        {
            s.life=Mathf.Max(0,s.life-Time.deltaTime);
            float show=Mathf.SmoothStep(0,1,Mathf.Clamp01(s.life/.6f));
            s.body.localScale=Vector3.one*Mathf.MoveTowards(s.body.localScale.x,show,Time.deltaTime*5);
            s.body.localPosition=s.home+Vector3.up*.02f*Mathf.Sin(t*1.8f+s.home.x*4);
            s.paint.SetFloat("_Emit",.10f+(s.life<2?.22f*(.5f+.5f*Mathf.Sin(t*14)):.16f));
        }
        foreach(var w in wads)
        {
            w.rest-=Time.deltaTime;
            float k=Mathf.Clamp01(w.rest/.8f);
            w.body.localScale=new Vector3(1+.35f*k,1-.55f*k*Mathf.Abs(Mathf.Cos(k*9)),1+.35f*k);
        }
    }

    /// 玩家腳下的高度：紙階只有顯影時才撐得住。
    internal float Ground(Vector3 p)
    {
        float y=0;
        if(p.y>Balcony-.6f && p.x<-2.2f && p.z>12.02f) y=Balcony;
        foreach(var s in steps)
            if(s.life>0 && p.y>s.home.y-.62f && Mathf.Abs(p.x-s.home.x)<.74f && Mathf.Abs(p.z-s.home.z)<.64f) y=Mathf.Max(y,s.home.y);
        return y;
    }

    internal Vector3 Collide(Vector3 p)
    {
        const float r=.30f;
        p.x=Mathf.Clamp(p.x,-5.75f+r,5.7f-r);
        p.z=Mathf.Clamp(p.z,.2f+r,14.85f-r);
        if(p.y>1.9f)
        {
            if(p.z<12.1f) return p;
            p.x=Mathf.Clamp(p.x,-5.45f,-2.65f);
            p.z=Mathf.Min(p.z,13.95f);
            if(p.x<-4.2f) p.z=Mathf.Max(p.z,12.5f);
            return p;
        }
        for(int pass=0;pass<2;pass++)
            foreach(var s in plan.solids)
            {
                float cx=Mathf.Clamp(p.x,s.x0,s.x1), cz=Mathf.Clamp(p.z,s.z0,s.z1), dx=p.x-cx, dz=p.z-cz, d=dx*dx+dz*dz;
                if(d>=r*r) continue;
                if(d>1e-6f) { d=Mathf.Sqrt(d); p.x=cx+dx/d*r; p.z=cz+dz/d*r; continue; }
                float l=p.x-s.x0, q=s.x1-p.x, b=p.z-s.z0, f=s.z1-p.z, m=Mathf.Min(Mathf.Min(l,q),Mathf.Min(b,f));
                if(m==l) p.x=s.x0-r; else if(m==q) p.x=s.x1+r; else if(m==b) p.z=s.z0-r; else p.z=s.z1+r;
            }
        return p;
    }

    void OnDestroy() { foreach(var o in owned) Destroy(o); }
}
