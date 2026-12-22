using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MingChuan.Level08_Tech
{
/// 夕陽裡的玩具機器人實驗室：牆、主機的臉、線圈柱、回收機與充電座，以及修好一台就亮一段的燈。
internal sealed class TechLab : PaintedStage
{
    internal static readonly Vector3 Mouth=new(0,1.92f,16.6f), PadTop=new(6.9f,.93f,10.2f), GulpAt=new(7.15f,0,6.4f);
    internal static readonly Vector2[] Pillars={new(-3.7f,5.4f),new(3.7f,5.4f),new(-3.7f,11.8f),new(3.7f,11.8f)};
    internal static readonly Vector3[] Docks={new(-8.7f,0,5.5f),new(-8.7f,0,11.6f)};
    internal Camera view;
    internal Transform hatchL, hatchR, mainFace, padRing;
    internal readonly Transform[] latches=new Transform[3], shutters=new Transform[2];
    internal ParticleSystem sparks, stars, smoke, confetti, steam, dust;
    internal Texture2D[] faces;
    internal readonly float[] lit=new float[3];
    internal float clean, shutterOpen0, shutterOpen1, hatch, party;
    internal int mood=2;
    readonly float[] litNow=new float[3];
    readonly Light[] ring=new Light[3];
    readonly Material[] lamp=new Material[3];
    readonly List<Material> coils=new();
    readonly float[] coilFlash=new float[4];
    readonly List<(Transform t,int group,Vector3 size)> goo=new();
    readonly List<Transform> reels=new();
    Transform craneUpper, craneFore, mainGoo;
    Material face, padGlow, skyGlow, shaftGlow;
    Light sun, haze, white;
    float cleanNow, age;

    internal void Build()
    {
        Load("Lab");
        var cast=Load("LabBots");
        cast.name="Cast";
        faces=new Texture2D[10];
        for(int i=0;i<10;i++) faces[i]=Resources.Load<Texture2D>("LibFace"+i);
        view=View("Lab camera",66,60,"TechGrade");
        view.backgroundColor=new Color(.05f,.04f,.08f);
        foreach(var n in new[]{"Shell","Roof","Floor","Lamp0","Lamp1","Lamp2","MainGoo","PadRing","CoilRing"}) Shadows(Find(n),false);
        Find("SunMask").GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.ShadowsOnly;
        Slime();
        Lights();
        Machine();
        Effects();
        Tick(0);
    }

    /// 模型裡叫 LibGoo 的面改用紫霧黏液。
    void Slime()
    {
        var m=Keep(new Material(Resources.Load<Shader>("LibraryGoo")));
        m.SetFloat("_Level",.85f);
        foreach(var r in GetComponentsInChildren<Renderer>(true))
        {
            var s=r.sharedMaterials;
            bool any=false;
            for(int i=0;i<s.Length;i++) if(s[i]==Paint("LibGoo")) { s[i]=m; any=true; }
            if(any) r.sharedMaterials=s;
        }
        // 地上三灘紫霧，各由一台機器人負責清掉。
        var spots=new[]{(new Vector3(-5.6f,.012f,3.4f),0,2.2f),(new Vector3(2.0f,.012f,2.9f),0,1.5f),(new Vector3(-6.4f,.012f,9.4f),1,1.9f),(new Vector3(5.4f,.012f,12.6f),1,1.7f),
            (new Vector3(-1.8f,.012f,14.2f),2,2.4f),(new Vector3(2.6f,.012f,14.6f),2,1.8f),(new Vector3(6.2f,.012f,4.0f),2,1.3f)};
        foreach(var (p,g,s) in spots)
        {
            var t=Card("Fog puddle",Blob(s,Mathf.RoundToInt(p.x*13)),m).transform;
            t.localPosition=p;
            goo.Add((t,g,Vector3.one));
        }
    }

    Mesh Blob(float r,int seed)
    {
        const int n=40;
        var v=new Vector3[n+1]; var c=new Color[n+1]; var u=new Vector2[n+1]; var t=new int[n*3];
        var rnd=new System.Random(seed);
        float a1=(float)rnd.NextDouble()*6, a2=(float)rnd.NextDouble()*6;
        v[0]=Vector3.zero;
        for(int i=0;i<n;i++)
        {
            float a=i*Mathf.PI*2/n, k=r*(1+.18f*Mathf.Sin(a*3+a1)+.10f*Mathf.Sin(a*5+a2))*(i%2==0?1:.94f);
            v[i+1]=new Vector3(Mathf.Cos(a)*k,0,Mathf.Sin(a)*k*.8f);
            t[i*3]=0; t[i*3+1]=1+(i+1)%n; t[i*3+2]=1+i;
        }
        for(int i=0;i<=n;i++) { c[i]=Color.white; u[i]=new Vector2(v[i].x,v[i].z); }
        var m=Keep(new Mesh{name="Blob",vertices=v,colors=c,uv=u,triangles=t});
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    Mesh Disc(float r,Rect uv)
    {
        const int n=36;
        var v=new Vector3[n+1]; var c=new Color[n+1]; var u=new Vector2[n+1]; var t=new int[n*3];
        u[0]=uv.center; c[0]=Color.white;
        for(int i=0;i<n;i++)
        {
            float a=i*Mathf.PI*2/n;
            v[i+1]=new Vector3(0,Mathf.Sin(a)*r,Mathf.Cos(a)*r);
            u[i+1]=new Vector2(uv.x+uv.width*(.5f-.5f*Mathf.Cos(a)),uv.y+uv.height*(.5f+.5f*Mathf.Sin(a)));
            c[i+1]=Color.white;
            t[i*3]=0; t[i*3+1]=1+i; t[i*3+2]=1+(i+1)%n;
        }
        var m=Keep(new Mesh{name="Disc",vertices=v,colors=c,uv=u,triangles=t});
        m.RecalculateBounds();
        return m;
    }

    void Lights()
    {
        // 夕陽從右牆三個圓窗斜射進來，窗外一片只投影子的遮罩做出圓形光斑。
        var target=new Vector3(-1.5f,0,8.2f);
        var dir=new Vector3(-1,-.52f,.08f).normalized;
        sun=Lamp("Sunset",LightType.Spot,target-dir*21,new Color(1,.60f,.36f),0,34);
        sun.transform.localRotation=Quaternion.LookRotation(dir);
        sun.spotAngle=50; sun.innerSpotAngle=40;
        sun.shadowNearPlane=4;
        Sharp(sun);
        skyGlow=Glow(8,new Color(1.15f,1.05f,1.0f),Resources.Load<Texture2D>("LibLabSky"));
        shaftGlow=Glow(1,new Color(.16f,.08f,.035f));
        float[] ys={3.9f,8.4f,12.9f};
        for(int i=0;i<3;i++)
        {
            var d=Card("Sky",Disc(1.13f,new Rect(.12f+i*.27f,.18f,.30f,.56f)),skyGlow).transform;
            d.localPosition=new(8.95f,3.95f,ys[i]);
            for(int k=0;k<4;k++)
            {
                float z=ys[i]+(k-1.5f)*.46f, h=Mathf.Sqrt(Mathf.Max(0,1-((k-1.5f)*.46f/1.05f)*((k-1.5f)*.46f/1.05f)))*.95f;
                Vector3 low=new(8.9f,3.95f-h,z), high=new(8.9f,3.95f+h,z);
                float a=low.y/-dir.y*.9f, b=high.y/-dir.y*.9f;
                Card("Sun shaft",Sheet(low,low+dir*a,high+dir*b,high),shaftGlow);
            }
        }
        haze=Lamp("Fog glow",LightType.Point,new(0,2.2f,15.2f),new Color(.70f,.22f,1),7,10);
        white=Lamp("Clean light",LightType.Point,new(0,4.6f,9),new Color(.86f,.93f,1),0,22);
        for(int i=0;i<3;i++)
        {
            float a=(i+.5f)*Mathf.PI*2/3;
            ring[i]=Lamp("Ring light",LightType.Point,new(4*Mathf.Cos(a),5.0f,8.6f+4*Mathf.Sin(a)),new Color(.90f,.95f,1),0,13);
            lamp[i]=Skin(Find("Lamp"+i),"LibGlow");
        }
        Lamp("Bench lamp",LightType.Point,new(-7.6f,2.0f,8.6f),new Color(1,.78f,.5f),1.4f,4.5f);
        Lamp("Door lamp",LightType.Point,new(0,2.9f,.2f),new Color(1,.72f,.45f),1.6f,6);
    }

    void Machine()
    {
        mainGoo=Take("MainGoo");
        hatchL=Take("Hatch0"); hatchR=Take("Hatch1");
        for(int i=0;i<3;i++) latches[i]=Take("Latch"+i);
        foreach(var n in new[]{"ReelLL","ReelLR","ReelRL","ReelRR"}) reels.Add(Take(n));
        for(int i=0;i<2;i++) shutters[i]=Take("Shutter"+i);
        craneUpper=Take("Crane_Upper"); craneFore=Take("Crane_Fore",craneUpper);
        padRing=Take("PadRing");
        padGlow=Skin(padRing,"LibGlow");
        // 每根線圈柱各一份光環，衝衝撞上去時會放電。
        for(int i=0;i<4;i++)
        {
            var c=Copy("CoilRing",transform);
            c.localPosition=new(Pillars[i].x,0,Pillars[i].y);
            var m=Own(Paint("LibGlow"));
            foreach(var r in c.GetComponentsInChildren<Renderer>()) r.sharedMaterial=m;
            coils.Add(m);
        }
        Hide("CoilRing");
        // 主機螢幕上的臉。
        face=Glow(8,new Color(1.3f,.45f,1.6f),faces[2]);
        mainFace=Card("Main face",Sheet(new(-1.62f,-.62f,0),new(1.62f,-.62f,0),new(1.62f,.62f,0),new(-1.62f,.62f,0)),face).transform;
        mainFace.localPosition=new(0,4.42f,16.50f);
        // 牆上的海報與看板。
        Poster("LibBlue",new(-8.84f,3.9f,7.0f),Quaternion.Euler(0,-90,0),new(2.4f,1.6f));
        Poster("LibRecycle",new(8.84f,1.55f,4.75f),Quaternion.Euler(0,90,0),new(.75f,1.0f));
        // 掛在線圈前面的橘色線槽外側，不會被管子壓住。
        Poster("LibSafety",new(-3.7f,2.2f,4.83f),Quaternion.identity,new(.42f,.42f));
        Poster("LibSafety",new(3.7f,2.2f,4.83f),Quaternion.identity,new(.42f,.42f));
    }

    void Poster(string name,Vector3 p,Quaternion turn,Vector2 size)
    {
        var m=Own(Paint(name));
        m.SetFloat("_Emit",.12f);
        // 紙面從 -z 那一側看，圖的左邊要落在 -x，字才不會左右相反；頂點順序照舊，光才打在正面。
        var sheet=Sheet(new(size.x/2,-size.y/2,0),new(-size.x/2,-size.y/2,0),new(-size.x/2,size.y/2,0),new(size.x/2,size.y/2,0));
        sheet.uv=new Vector2[]{new(1,0),new(0,0),new(0,1),new(1,1)};
        var t=Card(name,sheet,m).transform;
        t.localPosition=p; t.localRotation=turn;
    }

    void Effects()
    {
        sparks=Puffs("Sparks",new Color(2.2f,1.5f,.6f),.45f,.10f,5.5f,1.4f,"LibStar");
        stars=Puffs("Stars",new Color(1.6f,1.3f,.4f),.9f,.28f,3.2f,-.2f,"LibStar");
        smoke=Puffs("Fog burst",new Color(.42f,.14f,.66f),1.3f,1.2f,2.4f,-.08f);
        steam=Puffs("Steam",new Color(.55f,.55f,.60f),.9f,.55f,1.6f,-.25f);
        confetti=Puffs("Confetti",new Color(.9f,.9f,1),4.5f,.20f,8,.30f);
        var c=confetti.main; c.startColor=new ParticleSystem.MinMaxGradient(new Color(1,.45f,.3f),new Color(.3f,.9f,1));
        // 光束裡飄的灰塵。
        var g=new GameObject("Dust",typeof(ParticleSystem));
        g.transform.SetParent(transform,false);
        g.transform.localPosition=new(1,2.4f,8);
        dust=g.GetComponent<ParticleSystem>();
        dust.Stop();
        var main=dust.main; main.maxParticles=360; main.startLifetime=new ParticleSystem.MinMaxCurve(8,14); main.startSize=new ParticleSystem.MinMaxCurve(.015f,.04f); main.startSpeed=0; main.prewarm=true; main.simulationSpace=ParticleSystemSimulationSpace.World;
        var e=dust.emission; e.rateOverTime=30;
        var s=dust.shape; s.shapeType=ParticleSystemShapeType.Box; s.scale=new(14,4.4f,14);
        var n=dust.noise; n.enabled=true; n.strength=.08f; n.frequency=.3f;
        var col=dust.colorOverLifetime; col.enabled=true;
        var fade=new Gradient();
        fade.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.2f),new GradientAlphaKey(1,.8f),new GradientAlphaKey(0,1)});
        col.color=fade;
        var r=g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial=Glow(0,new Color(.32f,.22f,.14f),soft);
        r.shadowCastingMode=ShadowCastingMode.Off;
        dust.Play();
    }

    internal void Zap(int pillar)
    {
        coilFlash[pillar]=1;
        Burst(sparks,transform.TransformPoint(new Vector3(Pillars[pillar].x,1.6f,Pillars[pillar].y)),40);
    }

    internal void Clear()
    {
        for(int i=0;i<3;i++) lit[i]=0;
        clean=hatch=party=0;
        mood=2;
        foreach(var l in latches) l.localRotation=Quaternion.identity;
    }

    internal void Tick(float dt)
    {
        age+=dt;
        float t=age;
        int on=0;
        for(int i=0;i<3;i++)
        {
            litNow[i]=Mathf.MoveTowards(litNow[i],lit[i],dt*1.5f);
            float k=litNow[i], flick=k<1&&k>0?(Mathf.PerlinNoise(t*30,i)>.4f?1:.2f):1;
            ring[i].intensity=11*k*flick;
            lamp[i].SetFloat("_Emit",Mathf.Lerp(.05f,2.6f,k*flick));
            lamp[i].SetColor("_Tint",Color.Lerp(new Color(.4f,.4f,.5f),new Color(.92f,.97f,1),k));
            if(lit[i]>0) on++;
        }
        cleanNow=Mathf.MoveTowards(cleanNow,clean,dt*.5f);
        float w=on/3f*.5f+cleanNow*.5f;
        Air(Color.Lerp(new Color(.17f,.21f,.31f),new Color(.40f,.44f,.50f),w),Color.Lerp(new Color(.12f,.09f,.14f),new Color(.26f,.23f,.24f),w),
            Color.Lerp(new Color(.13f,.06f,.18f),new Color(.30f,.30f,.36f),w),Mathf.Lerp(.022f,.006f,w),new Color(.16f,.10f,.10f),0);
        sun.intensity=Mathf.Lerp(1050,800,cleanNow)*(.95f+.05f*Mathf.PerlinNoise(t*.3f,1));
        haze.intensity=Mathf.Lerp(7*(.75f+.25f*Mathf.Sin(t*2.4f)),0,cleanNow);
        white.intensity=cleanNow*26;
        shaftGlow.SetColor("_Color",new Color(.16f,.08f,.035f)*Mathf.Lerp(1,.6f,cleanNow));
        mainGoo.gameObject.SetActive(cleanNow<.3f);
        foreach(var (g,group,_) in goo)
        {
            bool gone=lit[group]>0 || cleanNow>0;
            float s=Mathf.MoveTowards(g.localScale.x,gone?0:1,dt*.9f);
            g.localScale=Vector3.one*s;
            g.gameObject.SetActive(s>.01f);
        }
        for(int i=0;i<4;i++)
        {
            coilFlash[i]=Mathf.MoveTowards(coilFlash[i],0,dt*1.4f);
            float idle=.35f+.15f*Mathf.Sin(t*3+i);
            coils[i].SetFloat("_Emit",idle+coilFlash[i]*6*(Mathf.PerlinNoise(t*40,i)>.4f?1:.2f));
            coils[i].SetColor("_Tint",Color.Lerp(new Color(.45f,.85f,1),new Color(1,.95f,.6f),coilFlash[i]));
        }
        padGlow.SetFloat("_Emit",1.6f+.8f*Mathf.Sin(t*4));
        padGlow.SetColor("_Tint",new Color(1,.78f,.32f));
        padRing.localRotation=Quaternion.Euler(0,t*40,0);
        face.SetTexture("_BaseMap",faces[mood]);
        face.SetColor("_Color",Color.Lerp(new Color(1.3f,.45f,1.6f),new Color(.55f,1.3f,1.5f),cleanNow)*(.85f+.15f*Mathf.Sin(t*5)));
        foreach(var r in reels) r.localRotation=Quaternion.Euler(0,0,t*(cleanNow>0?160:-40)*(r.name.Contains("LL")||r.name.Contains("RL")?1:-1.3f));
        float h=Mathf.SmoothStep(0,1,hatch);
        hatchL.localPosition=new(-1.35f*h,0,0); hatchR.localPosition=new(1.35f*h,0,0);
        float s0=Mathf.SmoothStep(0,1,shutterOpen0), s1=Mathf.SmoothStep(0,1,shutterOpen1);
        shutters[0].localPosition=new(0,2.15f*s0,0); shutters[1].localPosition=new(0,2.15f*s1,0);
        craneUpper.localRotation=Quaternion.Euler(4*Mathf.Sin(t*.5f)+party*12*Mathf.Sin(t*6),18*Mathf.Sin(t*.23f)+party*90*Mathf.Sin(t*2),0);
        craneFore.localRotation=Quaternion.Euler(8*Mathf.Sin(t*.37f+1)-party*20,0,0);
        if(party>0 && Random.value<dt*6) Burst(confetti,transform.TransformPoint(new Vector3(Random.Range(-5f,5f),5.5f,Random.Range(4f,14f))),30);
    }

    /// 擋住移動的東西：圓角牆、線圈柱、工作台、回收機與主機。回傳碰到的柱子編號，牆或其他是 9，沒碰到是 -1。
    internal int Collide(ref Vector3 p,float r)
    {
        int hit=-1;
        float x0=-8.6f+r, x1=8.6f-r, z0=-.35f+r, z1=16.0f-r;
        if(p.x<x0||p.x>x1||p.z<z0||p.z>z1) hit=9;
        p.x=Mathf.Clamp(p.x,x0,x1); p.z=Mathf.Clamp(p.z,z0,z1);
        if(Mathf.Abs(p.x)>5.8f && p.z<2.2f)
        {
            var c=new Vector2(Mathf.Sign(p.x)*5.8f,2.2f); var d=new Vector2(p.x,p.z)-c;
            if(d.magnitude>2.85f-r) { d=d.normalized*(2.85f-r); p.x=c.x+d.x; p.z=c.y+d.y; hit=9; }
        }
        for(int i=0;i<4;i++) if(Round(ref p,Pillars[i],.74f+r)) hit=i;
        if(Round(ref p,new(GulpAt.x,GulpAt.z),1.0f+r)) hit=9;
        if(Round(ref p,new(6.9f,10.2f),.66f+r)) hit=9;
        if(Round(ref p,new(-6.4f,13.4f),.66f+r)) hit=9;
        if(Round(ref p,new(8.1f,3.9f),.45f+r)) hit=9;
        if(Round(ref p,new(-8.2f,13.4f),.42f+r)) hit=9;
        foreach(var b in solids) if(Box(ref p,b,r)) hit=9;
        return hit;
    }

    static readonly Rect[] solids={Rect.MinMaxRect(-8.7f,7.3f,-7.7f,9.9f),Rect.MinMaxRect(-7.0f,-.6f,-4.2f,.6f),Rect.MinMaxRect(4.1f,-.6f,7.1f,.6f),Rect.MinMaxRect(-8.2f,1.9f,-7.0f,3.2f),
        Rect.MinMaxRect(7.1f,1.1f,8.6f,3.2f),Rect.MinMaxRect(-8.4f,13.8f,-7.4f,14.8f),Rect.MinMaxRect(6.5f,14.1f,8.6f,16.2f),Rect.MinMaxRect(-7.4f,14.4f,-6.4f,16.2f)};

    static bool Round(ref Vector3 p,Vector2 c,float r)
    {
        var d=new Vector2(p.x-c.x,p.z-c.y);
        if(d.sqrMagnitude>=r*r) return false;
        d=d.sqrMagnitude<1e-6f?Vector2.right*r:d.normalized*r;
        p.x=c.x+d.x; p.z=c.y+d.y;
        return true;
    }

    static bool Box(ref Vector3 p,Rect b,float r)
    {
        float cx=Mathf.Clamp(p.x,b.xMin,b.xMax), cz=Mathf.Clamp(p.z,b.yMin,b.yMax), dx=p.x-cx, dz=p.z-cz, d=dx*dx+dz*dz;
        if(d>=r*r) return false;
        if(d>1e-6f) { d=Mathf.Sqrt(d); p.x=cx+dx/d*r; p.z=cz+dz/d*r; return true; }
        float l=p.x-b.xMin, q=b.xMax-p.x, f=p.z-b.yMin, k=b.yMax-p.z, m=Mathf.Min(Mathf.Min(l,q),Mathf.Min(f,k));
        if(m==l) p.x=b.xMin-r; else if(m==q) p.x=b.xMax+r; else if(m==f) p.z=b.yMin-r; else p.z=b.yMax+r;
        return true;
    }

    /// 兩點之間是否被線圈柱擋住。
    internal static bool Blocked(Vector3 a,Vector3 b)
    {
        foreach(var c in Pillars)
        {
            Vector2 p=new(a.x,a.z), q=new(b.x,b.z), d=q-p;
            float t=Mathf.Clamp01(Vector2.Dot(c-p,d)/Mathf.Max(d.sqrMagnitude,1e-4f));
            if((p+d*t-c).magnitude<.5f && t>.04f && t<.96f) return true;
        }
        return false;
    }
}
}
