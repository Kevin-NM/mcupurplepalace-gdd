using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;
using Random = UnityEngine.Random;

namespace MingChuan.Level14_Garden
{
/// 明園的紙雕布景：四季材質、天光、飄落物、紫霧，以及只在某一季彈出來的小東西。
internal sealed class GardenStage : PaintedStage
{
    internal SeasonClock clock;
    internal GardenGround ground;
    internal Camera view;
    internal Material LeafPaper;
    internal ParticleSystem splash, sparkle, dust, shards;
    internal readonly ParticleSystem[] bits=new ParticleSystem[4];
    readonly ParticleSystem[] weather=new ParticleSystem[4];
    ParticleSystem fog;
    readonly Volume[] grades=new Volume[4];
    readonly Dictionary<string,Material> papers=new();
    readonly float[] mix={0,0,0,1};
    Transform sky, icicles;
    readonly List<(Transform t,int season,V at,Bouncy b)> pops=new();
    readonly List<(Transform t,float r,float w,float p,V c)> koi=new();
    readonly List<(Transform t,Transform l,Transform r,int season,V home,float seed,Bouncy b)> flyers=new();
    internal float haze=1;                            // 剩下多少紫霧
    float shardScale=1, time;
    internal float shine;                             // 結尾的暖光
    internal int leafCount;

    // ---------------------------------------------------------------- 材質
    internal Mesh Own(Mesh m) => Keep(m);
    static Shader Get(string n) => Resources.Load<Shader>(n);

    internal static void Tint(Material m,Color a,Color b,Color c,Color d) { m.SetColor("_T0",a); m.SetColor("_T1",b); m.SetColor("_T2",c); m.SetColor("_T3",d); }

    internal Material Paper(string name,float cover,float moss)
    {
        string key=name+cover+"/"+moss;
        if(papers.TryGetValue(key,out var m)) return m;
        if(name=="LibSeasonSky") { m=Keep(new Material(Get("LibraryGardenSky"))); m.SetTexture("_BaseMap",Resources.Load<Texture2D>("LibCloudCut")); return papers[key]=m; }
        if(name=="LibGoo") { m=Keep(new Material(Get("LibraryGoo"))); m.SetFloat("_Tall",1); m.SetFloat("_Scale",1.5f); m.SetFloat("_Crest",.45f); m.SetFloat("_Level",1.1f); return papers[key]=m; }
        if(name=="LibFiberGlass") return papers[key]=Glow(9,new Color(.16f,.20f,.20f));
        if(name=="LibWater") { m=Keep(new Material(Get("LibraryPond"))); m.SetTexture("_BaseMap",Resources.Load<Texture2D>("LibPondMarks")); return papers[key]=m; }
        var like=Paint(name); m=Keep(new Material(Get("LibraryGarden")));
        foreach(var p in new[]{"_Spec","_Gloss","_Metal","_Emit","_Rim"}) m.SetFloat(p,like.GetFloat(p));
        m.SetTexture("_BaseMap",like.GetTexture("_BaseMap")); m.SetFloat("_Cover",cover); m.SetFloat("_Moss",moss);
        switch(name)
        {
            case "LibMeadow":
                m.SetFloat("_Ground",1); for(int i=0;i<4;i++) m.SetTexture("_M"+i,Resources.Load<Texture2D>("LibMeadow"+i)); m.SetFloat("_Rim",.12f); Tint(m,new(.92f,.94f,.88f),new(.94f,.96f,.94f),new(.94f,.90f,.84f),new(.84f,.90f,1f)); break;
            case "LibHill":
                Tint(m,new(.66f,.84f,.56f),new(.36f,.66f,.48f),new(.95f,.62f,.36f),new(.86f,.92f,1f)); m.SetFloat("_Cover",0); m.SetFloat("_Moss",0); m.SetFloat("_Haze",.62f); break;
            case "LibLotus":
                Tint(m,new(.74f,.96f,.50f),new(.42f,.84f,.40f),new(.86f,.62f,.30f),new(.52f,.80f,.70f)); m.SetFloat("_Spec",.35f); m.SetFloat("_Gloss",30); m.SetFloat("_Cover",0); break;
            case "LibPondBed": m.SetFloat("_Cover",0); m.SetFloat("_Moss",0); m.SetFloat("_Rim",0); break;
            case "LibSlab": Tint(m,new(.80f,.77f,.76f),new(.80f,.80f,.74f),new(.84f,.76f,.66f),new(.84f,.88f,.96f)); break;
            case "LibStrata": case "LibPlaster": Tint(m,new(.88f,.85f,.86f),new(.88f,.89f,.84f),new(.92f,.86f,.78f),new(.88f,.91f,.98f)); break;
            case "LibRoofTile": m.SetFloat("_Spec",.45f); m.SetFloat("_Gloss",34); break;
            case "LibPlaque": case "LibScreen": case "LibLouver": case "LibDialFace": m.SetFloat("_Cover",0); m.SetFloat("_Emit",.10f); break;
        }
        return papers[key]=m;
    }

    /// 和 Load 一樣，但套四季材質。cover 是朝上面會不會積雪落葉。
    Transform Bring(string resource,Func<string,(float cover,float moss)> look)
    {
        if(!soft) soft=Resources.Load<Texture2D>("LibSoft");
        var t=Instantiate(Resources.Load<GameObject>(resource),transform).transform;
        t.localPosition=V.zero; t.localRotation=Quaternion.Euler(0,180,0)*t.localRotation;
        foreach(var r in t.GetComponentsInChildren<Renderer>())
        {
            var (cover,moss)=look(r.name); var m=r.sharedMaterials;
            for(int i=0;i<m.Length;i++) m[i]=Paper(m[i].name,cover,moss);
            r.sharedMaterials=m; r.shadowCastingMode=ShadowCastingMode.TwoSided;
        }
        return t;
    }

    /// 讓某個零件有自己的一份材質。
    internal Material Mine(Transform t)
    {
        Material mine=null;
        foreach(var r in t.GetComponentsInChildren<Renderer>(true)) { var m=r.sharedMaterials; for(int i=0;i<m.Length;i++) { mine??=Own(m[i]); m[i]=mine; } r.sharedMaterials=m; }
        return mine;
    }

    /// 轉盤與花瓣不吃環境光，任何季節、任何角度都一樣清楚。
    internal void Flat(Transform t,float deep=1)
    {
        foreach(var r in t.GetComponentsInChildren<Renderer>()) { var m=r.sharedMaterials; for(int i=0;i<m.Length;i++) { m[i]=Own(m[i]); m[i].SetFloat("_Flat",deep); } r.sharedMaterials=m; }
    }

    // ---------------------------------------------------------------- 搭景
    internal void Build(SeasonClock clock,GardenGround ground)
    {
        this.clock=clock; this.ground=ground;
        LeafPaper=Keep(new Material(Get("LibraryLeaf")));
        Bring("Garden",n=>n switch{ "Cliff" or "Isle" or "Rockery"=>(1,.9f), "Bank" or "Props"=>(1,.45f), "Screen" or "Rope" or "Icicles"=>(0,0), _=>(1,0) });
        foreach(var n in new[]{"Valley","Grove","Peak"}) lands.Add(Bring("Garden"+n,k=>k.EndsWith("Cliff")?(1,.75f):k.EndsWith("Bank")?(1,.45f):k is "Mill" or "Glasshouse" or "Scope" or "Dome"?(.8f,0):k.EndsWith("Stalks")?(.3f,0):(1,k.EndsWith("Props")?.35f:0)));
        foreach(var n in new[]{"ValleyGround","GroveGround","PeakGround","CreekWater","TankWater","BrookWater","Panes","ValleyBank","PeakBank"}) Shadows(Find(n),false);
        foreach(var n in new[]{"CreekFalls","TankFalls","BrookFalls"}) { Shadows(Find(n),false); Mine(Find(n)).SetFloat("_Falls",1); }
        Bring("GardenFolk",n=>n is "SideGate" or "StoneDoor" or "Plate"?(1,0):(0,0));
        Bring("GardenBits",n=>n=="Bowl"?(.0f,0):(0,0));
        foreach(var n in new[]{"Water","Falls","Hills","Sky","Icicles","Ground","Bank","Path","DryA","DryB"}) Shadows(Find(n),false);
        var falls=Mine(Find("Falls")); falls.SetFloat("_Falls",1);
        sky=Take("Sky"); sky.localScale=V.one*260; icicles=Find("Icicles");
        foreach(var r in sky.GetComponentsInChildren<Renderer>()) r.receiveShadows=false;
        leafCount=GardenFoliage.Build(this,ground);

        view=View("Garden view",66,600,"GardenGrade0"); if(!SystemInfo.usesReversedZBuffer) view.nearClipPlane=.12f; if(view.TryGetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(out var wet)) wet.requiresDepthTexture=wet.requiresColorTexture=true;      // 只有這裡的水面要看到水底
        grades[0]=GetComponentInChildren<Volume>();
        for(int i=1;i<4;i++) { var v=new GameObject("Grade "+i).AddComponent<Volume>(); v.transform.SetParent(transform,false); v.priority=100+i; v.sharedProfile=Resources.Load<VolumeProfile>("GardenGrade"+i); grades[i]=v; }

        Fair(); Critters(); Weather();
        shardScale=Find("Shard").lossyScale.x;
        shards=Puffs("Ice chips",Color.white,1.5f,1.2f*shardScale,4.6f,1.5f); { var r=shards.GetComponent<ParticleSystemRenderer>(); r.renderMode=ParticleSystemRenderMode.Mesh; r.mesh=Find("Shard").GetComponent<MeshFilter>().sharedMesh; r.sharedMaterial=Paper("LibShiny",0,0); var m=shards.main; m.startRotation3D=true; m.startRotationX=m.startRotationY=m.startRotationZ=new ParticleSystem.MinMaxCurve(0,6.28f); var c=shards.colorOverLifetime; c.enabled=false; var z=shards.sizeOverLifetime; z.enabled=true; z.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0)); var o=shards.rotationOverLifetime; o.enabled=true; o.x=o.y=new ParticleSystem.MinMaxCurve(-6,6); o.z=new ParticleSystem.MinMaxCurve(-6,6); }
        Hide("Shard","LotusLeaf","LotusStalk","LotusFlower","LotusPod","VineStep","Koi","Flyer0_Body","Flyer0_L","Flyer0_R","Flyer1_Body","Flyer1_L","Flyer1_R","Pop0","Pop1","Pop2","Pop3","SideGate","GateLeaf","Press0","Press1","Press2","Press3","Stamen","Bee_Body","Bee_L","Bee_R","Frog","Seedling","PumpkinVine","Pumpkin","SnowRamp","Squirrel","Squirrel_Tail");
        Ease(9);
    }

    /// 每季在同一塊草地上彈出不同的布置。
    void Fair()
    {
        foreach(var (x,z,turn) in new[]{(4.2f,-11.4f,20f),(-13.2f,-11.4f,-30f),(16.4f,8.6f,-70f)})
        {
            for(int k=0;k<4;k++) { var t=Copy("Pop"+k,transform); t.localPosition=new V(x,0,z); t.localRotation=Quaternion.Euler(0,turn,0); t.name="Fair "+k; pops.Add((t,k,new V(x,0,z),new Bouncy{x=k==3?1:0})); }
            ground.blocks.Add(new Block{name="fair",kind=1,x=x,z=z,hx=.48f,hz=.48f,y0=-1,y1=1.3f});
        }
    }

    void Critters()
    {
        for(int i=0;i<6;i++) { var t=Copy("Koi",transform); t.localScale=V.one*(1.5f+.3f*(i%3)); koi.Add((t,1.6f+i*.42f,(i%2==0?.34f:-.28f),i*1.3f,new V(i<3?2.4f:-3.2f,0,i<3?4.0f:9.4f))); Shadows(t,false); }
        for(int k=0;k<2;k++) for(int i=0;i<6;i++)
        {
            var body=Copy($"Flyer{k}_Body",transform); var l=Copy($"Flyer{k}_L",body); var r=Copy($"Flyer{k}_R",body); body.localScale=V.one*(k==0?1.5f:1.35f); Shadows(body,false);
            V home=k==0?new V(new[]{-3f,2.5f,7.5f,11f,-9f,-14f}[i],1.2f,new[]{-9.5f,-12f,-9.5f,-8f,-10f,-1.5f}[i]):new V(new[]{-7.6f,-3f,1.5f,7f,-8.6f,2f}[i],1.6f,new[]{2f,1f,3f,3.4f,7.4f,13f}[i]);
            flyers.Add((body,l,r,k,home,i*2.7f+k,new Bouncy()));
        }
    }

    // ---------------------------------------------------------------- 程式拉出來的藤、繩子與竹子
    internal static void Tube(Mesh m,List<V> p,float radius,Color c,float thin=1)
    {
        const int n=8; int k=p.Count; var v=new V[k*(n+1)]; var u=new Vector2[v.Length]; var col=new Color[v.Length]; var t=new int[(k-1)*n*6]; V side=V.Cross((p[1]-p[0]).normalized,Mathf.Abs((p[1]-p[0]).normalized.y)>.8f?V.right:V.up).normalized;
        for(int i=0;i<k;i++)
        {
            var d=(p[Mathf.Min(i+1,k-1)]-p[Mathf.Max(i-1,0)]).normalized; side=(side-d*V.Dot(side,d)).normalized; var w=V.Cross(d,side); float r=radius*Mathf.Lerp(1,thin,i/(k-1f));
            for(int j=0;j<=n;j++) { float a=j*Mathf.PI*2/n; int q=i*(n+1)+j; v[q]=p[i]+(side*Mathf.Cos(a)+w*Mathf.Sin(a))*r; u[q]=new Vector2(j/(float)n,i/(k-1f)); col[q]=c*(i%3==0 && thin<1?1.18f:1); col[q].a=1; }
        }
        for(int i=0,q=0;i<k-1;i++) for(int j=0;j<n;j++) { int a=i*(n+1)+j, b=a+n+1; t[q++]=a; t[q++]=b; t[q++]=b+1; t[q++]=a; t[q++]=b+1; t[q++]=a+1; }
        m.Clear(); m.vertices=v; m.uv=u; m.colors=col; m.triangles=t; m.RecalculateNormals(); m.RecalculateBounds();
    }
    internal Transform Rope(string name,List<V> path,float radius,Color c,Material paper) { var m=Own(new Mesh{name=name}); Tube(m,path,radius,c,name.Contains("bamboo")?.4f:1); var g=Card(name,m,paper); var r=g.GetComponent<MeshRenderer>(); r.receiveShadows=true; r.shadowCastingMode=name.Contains("ine")?ShadowCastingMode.Off:ShadowCastingMode.TwoSided; return g.transform; }

    internal Material Soft(Color c) => Flake("LibSoft",c);
    Material Flake(string mask,Color c) { var m=Keep(new Material(Get("LibraryGuide"))); m.SetFloat("_Mode",2); m.SetColor("_Color",c); m.SetTexture("_BaseMap",Resources.Load<Texture2D>(mask)); return m; }

    ParticleSystem Fall(string name,string mask,Color a,Color b,float rate,float size,float down,float drift,float life)
    {
        var p=new GameObject(name).AddComponent<ParticleSystem>(); p.transform.SetParent(transform,false); p.Stop();
        var m=p.main; m.loop=true; m.playOnAwake=false; m.maxParticles=900; m.startLifetime=life; m.startSize=new ParticleSystem.MinMaxCurve(size*.65f,size); m.startSpeed=0; m.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f); m.simulationSpace=ParticleSystemSimulationSpace.World; m.startColor=new ParticleSystem.MinMaxGradient(a,b);
        var s=p.shape; s.shapeType=ParticleSystemShapeType.Box; s.scale=new V(26,5,26);
        var v=p.velocityOverLifetime; v.enabled=true; v.space=ParticleSystemSimulationSpace.World; v.x=new ParticleSystem.MinMaxCurve(drift*.4f,drift); v.y=new ParticleSystem.MinMaxCurve(-down,-down*.6f); v.z=new ParticleSystem.MinMaxCurve(-drift*.3f,drift*.3f);
        var n=p.noise; n.enabled=true; n.strength=.55f; n.frequency=.35f; n.quality=ParticleSystemNoiseQuality.Low;
        var o=p.rotationOverLifetime; o.enabled=true; o.z=new ParticleSystem.MinMaxCurve(-2.4f,2.4f);
        var z=p.sizeOverLifetime; z.enabled=true; z.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,0),new Keyframe(.1f,1),new Keyframe(.88f,1),new Keyframe(1,0)));
        var e=p.emission; e.rateOverTime=rate; var r=p.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial=Flake(mask,Color.white); r.shadowCastingMode=ShadowCastingMode.Off; r.receiveShadows=false; r.maxParticleSize=.045f; p.Play(); return p;
    }

    void Weather()
    {
        weather[0]=Fall("Falling petals","LibBitPetal",new(1,.66f,.78f),new(1,.90f,.94f),46,.13f,1.0f,1.1f,7);
        weather[1]=Fall("Summer motes","LibSoft",new(1,.96f,.60f,.8f),new(.86f,1,.66f,.6f),16,.11f,-.15f,.4f,6);
        weather[2]=Fall("Falling leaves","LibBitLeaf",new(.93f,.34f,.14f),new(1,.74f,.24f),34,.22f,1.25f,1.9f,6);
        weather[3]=Fall("Snow","LibBitFlake",new(1,1,1,.95f),new(.90f,.96f,1,.8f),110,.11f,1.3f,.5f,6);
        var masks=new[]{"LibBitPetal","LibBitPetal","LibBitLeaf","LibBitFlake"}; var tones=new[]{(new Color(1,.60f,.74f),new Color(1,.92f,.95f)),(new Color(.30f,.72f,.34f),new Color(.70f,.92f,.44f)),(new Color(.93f,.34f,.14f),new Color(1,.78f,.28f)),(new Color(.80f,.92f,1),Color.white)};
        for(int k=0;k<4;k++)
        {
            var p=bits[k]=Puffs("Turn bits "+k,Color.white,1.3f,k==2?.30f:.22f,4.5f,k==3?.35f:.55f,masks[k]); p.GetComponent<ParticleSystemRenderer>().sharedMaterial=Flake(masks[k],Color.white);
            var m=p.main; m.startColor=new ParticleSystem.MinMaxGradient(tones[k].Item1,tones[k].Item2); m.maxParticles=700; var s=p.shape; s.shapeType=ParticleSystemShapeType.Cone; s.angle=38; s.radius=.5f; p.transform.rotation=Quaternion.Euler(-90,0,0); var o=p.rotationOverLifetime; o.enabled=true; o.z=new ParticleSystem.MinMaxCurve(-7,7);
        }
        splash=Puffs("Splash",new(.86f,.97f,1),.9f,.26f,4.2f,1.3f); splash.GetComponent<ParticleSystemRenderer>().sharedMaterial=Flake("LibSoft",new(.92f,.99f,1,.95f));
        dust=Puffs("Dust",Color.white,.7f,.42f,1.1f,-.02f); dust.GetComponent<ParticleSystemRenderer>().sharedMaterial=Flake("LibSoft",new(1,.98f,.92f,.6f));
        sparkle=Puffs("Sparkle",new(1.3f,1.05f,.7f),1.0f,.20f,2.6f,.15f,"LibStar");
        // 竹林的晨霧：淡淡的白，走進竹林才看得到
        mist=new GameObject("Bamboo mist").AddComponent<ParticleSystem>(); mist.transform.SetParent(transform,false); mist.Stop(); mist.transform.localPosition=new V(30.5f,1.2f,-6);
        var mm=mist.main; mm.loop=true; mm.playOnAwake=false; mm.prewarm=true; mm.maxParticles=60; mm.startLifetime=14; mm.startSpeed=0; mm.startSize=new ParticleSystem.MinMaxCurve(4,7); mm.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f); mm.startColor=new ParticleSystem.MinMaxGradient(new Color(.92f,.97f,.96f,.17f),new Color(.80f,.92f,.90f,.11f)); mm.simulationSpace=ParticleSystemSimulationSpace.World;
        var ms=mist.shape; ms.shapeType=ParticleSystemShapeType.Box; ms.scale=new V(18,1.6f,32); var mv=mist.velocityOverLifetime; mv.enabled=true; mv.x=new ParticleSystem.MinMaxCurve(-.25f,.25f); mv.y=new ParticleSystem.MinMaxCurve(0,.02f); mv.z=new ParticleSystem.MinMaxCurve(-.3f,.3f);
        var mc=mist.colorOverLifetime; mc.enabled=true; var mg=new Gradient(); mg.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.3f),new GradientAlphaKey(1,.7f),new GradientAlphaKey(0,1)}); mc.color=mg; var me=mist.emission; me.rateOverTime=4; var mr=mist.GetComponent<ParticleSystemRenderer>(); mr.sharedMaterial=Flake("LibSoft",Color.white); mr.shadowCastingMode=ShadowCastingMode.Off; mr.maxParticleSize=1.0f; mist.Play();
        // 紫霧：慢慢滾的大團，插回一片花瓣就少四分之一
        fog=new GameObject("Purple fog").AddComponent<ParticleSystem>(); fog.transform.SetParent(transform,false); fog.Stop(); fog.transform.localPosition=new V(0,.9f,1);
        var fm=fog.main; fm.loop=true; fm.playOnAwake=false; fm.prewarm=true; fm.maxParticles=80; fm.startLifetime=12; fm.startSpeed=0; fm.startSize=new ParticleSystem.MinMaxCurve(5,9); fm.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f); fm.startColor=new ParticleSystem.MinMaxGradient(new Color(.46f,.22f,.66f,.26f),new Color(.62f,.36f,.80f,.20f)); fm.simulationSpace=ParticleSystemSimulationSpace.World;
        var fs=fog.shape; fs.shapeType=ParticleSystemShapeType.Box; fs.scale=new V(40,1.2f,36); var fv=fog.velocityOverLifetime; fv.enabled=true; fv.x=new ParticleSystem.MinMaxCurve(-.3f,.3f); fv.y=new ParticleSystem.MinMaxCurve(0,.03f); fv.z=new ParticleSystem.MinMaxCurve(-.2f,.2f);
        var fc=fog.colorOverLifetime; fc.enabled=true; var g=new Gradient(); g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.3f),new GradientAlphaKey(1,.7f),new GradientAlphaKey(0,1)}); fc.color=g; var fe=fog.emission; fe.rateOverTime=4.4f; var fr=fog.GetComponent<ParticleSystemRenderer>(); fr.sharedMaterial=Flake("LibSoft",Color.white); fr.shadowCastingMode=ShadowCastingMode.Off; fr.maxParticleSize=1.2f; fog.Play();
    }

    // ---------------------------------------------------------------- 天光
    static readonly Color[] Sky={new(.43f,.49f,.65f),new(.37f,.51f,.72f),new(.48f,.42f,.54f),new(.40f,.49f,.72f)}, Low={new(.52f,.46f,.50f),new(.42f,.52f,.46f),new(.60f,.42f,.36f),new(.44f,.50f,.68f)},
        Mist={new(.94f,.74f,.82f),new(.56f,.82f,.95f),new(.98f,.66f,.42f),new(.66f,.78f,.95f)}, Sun={new(1.26f,1.10f,.94f),new(1.50f,1.36f,1.04f),new(1.54f,1.04f,.62f),new(.86f,.86f,.90f)};
    static readonly float[] Thick={.0036f,.0026f,.0050f,.0056f}, Deep={.78f,.84f,.80f,.74f};

    void Ease(float dt)
    {
        int to=clock.to; float sum=0;
        for(int k=0;k<4;k++) { mix[k]=Mathf.MoveTowards(mix[k],to==SeasonClock.All?.25f:k==to?1:0,dt*1.35f); sum+=mix[k]; }
        Color a=Color.clear, b=a, c=a, s=a; float d=0, h=0;
        for(int k=0;k<4;k++) { float w=mix[k]/Mathf.Max(sum,.01f); a+=Sky[k]*w; b+=Low[k]*w; c+=Mist[k]*w; s+=Sun[k]*w; d+=Thick[k]*w; h+=Deep[k]*w; }
        float p=haze*.16f+murk*.30f; a=Color.Lerp(a,new(.42f,.34f,.66f),p); c=Color.Lerp(c,new(.70f,.54f,.86f),haze*.26f+murk*.34f);
        c=Color.Lerp(c,new(.74f,.86f,.98f),shine*.55f); Air(a,b,c,d*(1+haze*.45f+murk*1.6f)*(1-.7f*shine),s*(1+shine*.10f),h);
        // 後面的蓋前面的：權重換算成依序混合
        float left=1; for(int k=3;k>=0;k--) { float w=mix[k]/Mathf.Max(sum,.01f); grades[k].weight=left<.001f?0:Mathf.Clamp01(w/left); left-=w; }
        for(int k=0;k<4;k++) { var e=weather[k].emission; e.rateOverTimeMultiplier=new[]{46f,16f,34f,110f}[k]*(to==SeasonClock.All?.35f:mix[k]>.5f?1:0); }
        var f=fog.emission; f.rateOverTime=4.4f*haze;
    }

    /// 季節的三個來源（波、燈籠、四季同在）交給所有著色器，與 SeasonClock.At 同一條公式。
    internal void Push()
    {
        V c=transform.TransformPoint(clock.centre), h=transform.TransformPoint(SeasonClock.Heart), l=transform.TransformPoint(clock.lamp.at), o=transform.position;
        Shader.SetGlobalVector("_GardenWave",new Vector4(c.x,c.y,c.z,clock.Radius)); Shader.SetGlobalVector("_GardenTurn",new Vector4(clock.from,clock.to,SeasonClock.Pace,0));
        Shader.SetGlobalVector("_GardenHeart",new Vector4(h.x,h.y,h.z,clock.wind)); Shader.SetGlobalVector("_GardenBase",o); Shader.SetGlobalVector("_GardenLamp",new Vector4(l.x,l.y,l.z,clock.lamp.r)); Shader.SetGlobalVector("_GardenLampIs",new Vector4(clock.lamp.season,0,0,0));
    }
    internal readonly List<Transform> lands=new(); internal readonly List<Renderer>[] greens={new(),new(),new()};
    internal ParticleSystem mist; internal float murk;

    /// 換季的風把上一季還在飄的東西帶走。
    static readonly ParticleSystem.Particle[] floating=new ParticleSystem.Particle[900];
    internal void Sweep(int season)
    {
        for(int k=0;k<4;k++)
        {
            if(k==season) continue;
            int n=weather[k].GetParticles(floating); for(int i=0;i<n;i++) floating[i].remainingLifetime=Mathf.Min(floating[i].remainingLifetime,Random.Range(.25f,.9f)); weather[k].SetParticles(floating,n);
        }
    }

    internal void Tick(float dt,V eye)
    {
        time+=dt; Push(); Ease(dt); sky.position=eye; var local=transform.InverseTransformPoint(eye);
        foreach(var w in weather) w.transform.localPosition=new V(local.x,Mathf.Max(local.y,1.5f)+(w==weather[1]?.4f:4.6f),local.z)+Quaternion.Euler(0,view.transform.eulerAngles.y,0)*V.forward*5;
        bool ice=clock.At(new V(4.2f,3.5f,6))==SeasonClock.Winter; if(icicles.gameObject.activeSelf!=ice) icicles.gameObject.SetActive(ice);
        foreach(var (t,season,at,b) in pops) { float k=Mathf.Max(0,b.Tick(clock.At(at)==season?1:0,dt,150,11)); t.gameObject.SetActive(k>.02f); t.localScale=new V(k,k*(1+.25f*Mathf.Clamp(b.v*.1f,-1,1)),k); }
        foreach(var (t,r,w,p,c) in koi)
        {
            float a=time*w+p; var o=new V(Mathf.Cos(a)*r,-.62f+.05f*Mathf.Sin(a*3),Mathf.Sin(a)*r*.7f); t.localPosition=c+o;
            var dir=new V(-Mathf.Sin(a)*r,0,Mathf.Cos(a)*r*.7f)*Mathf.Sign(w); t.localRotation=Quaternion.LookRotation(-dir)*Quaternion.Euler(0,8*Mathf.Sin(time*5+p),0); t.gameObject.SetActive(clock.At(t.localPosition)!=SeasonClock.Winter);
        }
        foreach(var (t,l,r,season,home,seed,b) in flyers)
        {
            float k=Mathf.Max(0,b.Tick(clock.At(home)==season?1:0,dt,90,12)); t.gameObject.SetActive(k>.02f); if(k<=.02f) continue;
            float u=time*(season==0?.5f:.9f)+seed; var at=home+new V(Mathf.Sin(u)*1.6f+.3f*Mathf.Sin(u*3.7f),.35f*Mathf.Sin(u*2.3f),Mathf.Cos(u*.8f)*1.4f); var d=at-t.localPosition; t.localPosition=at; t.localScale=V.one*(1.45f*k);
            d.y*=.3f; if(d.sqrMagnitude>1e-7f) t.localRotation=Quaternion.Slerp(t.localRotation,Quaternion.LookRotation(-d),1-Mathf.Exp(-5*dt));
            float flap=season==0?55*Mathf.Sin(time*17+seed)+10:28*Mathf.Sin(time*60+seed); l.localRotation=Quaternion.Euler(0,0,flap); r.localRotation=Quaternion.Euler(0,0,-flap);
        }
        // 波前帶著那一季的碎紙往外掀
        if(!clock.still && clock.to<4 && clock.Radius<34)
            for(int i=0;i<4;i++)
            {
                float a=Random.value*6.2832f, r=clock.Radius; var p=clock.centre+new V(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r); if(ground.Under(p,clock.centre.y+1.2f,out float top,out _,out _)==Floor.None && !ground.InPond(p)) continue; bool wet=ground.InPond(p) && top<.1f; p.y=wet?-.2f:top+.15f;
                Burst(bits[clock.to],transform.TransformPoint(p),wet?2:4); if(wet && (clock.to==3 || clock.from==3)) Burst(shards,transform.TransformPoint(p),2);
            }
    }
}
}
