using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MingChuan.Level08_Tech
{
/// AA 科技大樓的五個房間。實驗室有主機的臉、線圈柱、回收機與充電座；走廊、倉庫、線圈井與測試跑道的模型在別的檔案，輪到才開。
internal sealed class TechLab : PaintedStage
{
    internal static readonly Vector3 Mouth=new(0,1.92f,16.6f), PadTop=new(6.9f,.93f,10.2f), GulpAt=new(7.15f,0,6.4f);
    internal static readonly Vector2[] Pillars={new(-3.7f,5.4f),new(3.7f,5.4f),new(-3.7f,11.8f),new(3.7f,11.8f)};
    internal static readonly Vector3[] Docks={new(-8.7f,0,5.5f),new(-8.7f,0,11.6f)};
    internal static Vector3 U(System.Numerics.Vector3 v) => new(v.X,v.Y,v.Z);
    /// 吊吊的軌道在每個房間的高度。
    internal float RailAt(Room r) => r==Room.Store?5.25f:r==Room.Well?8.45f:5.75f;
    internal Camera view; readonly Transform[] halls=new Transform[4]; readonly Dictionary<Room,List<Light>> lamps=new(); readonly bool[] seen=new bool[5]; internal Room here; internal TugSim sim;
    internal Transform hatchL, hatchR, mainFace, padRing;
    internal readonly Transform[] latches=new Transform[3], shutters=new Transform[2];
    internal ParticleSystem sparks, stars, smoke, confetti, steam, dust;
    internal Texture2D[] faces;
    internal readonly float[] lit=new float[3]; internal float blaze;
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
    float cleanNow, age, thickNow; Color skyNow, groundNow, fogNow;

    internal void Build()
    {
        Load("Lab");
        var cast=Load("LabBots");
        cast.name="Cast"; labRoot=transform.Find("Lab(Clone)");
        halls[0]=Load("LabStore"); halls[1]=Load("LabWell"); halls[2]=Load("LabTrack"); halls[3]=Load("LabKit"); halls[3].gameObject.SetActive(false);
        var magnet=Paint("LibMagnet"); magnet.SetFloat("_Spec",.45f); magnet.SetFloat("_Gloss",50); magnet.SetFloat("_Emit",.16f); var deck=Paint("LibTrackFloor"); deck.SetFloat("_Spec",.35f); deck.SetFloat("_Gloss",36); Paint("LibStoreFloor").SetFloat("_Spec",.12f);
        foreach(var n in new[]{"StoreFloor","Hall","Store","Well","WellFog"}) Shadows(Find(n),false); Shadows(halls[2],false);
        faces=new Texture2D[10];
        for(int i=0;i<10;i++) faces[i]=Resources.Load<Texture2D>("LibFace"+i);
        view=View("Lab camera",66,60,"TechGrade"); if(!SystemInfo.usesReversedZBuffer) view.nearClipPlane=.08f;      // OpenGL ES 的深度精度差
        view.backgroundColor=new Color(.05f,.04f,.08f);
        foreach(var n in new[]{"Shell","Roof","Floor","Lamp0","Lamp1","Lamp2","MainGoo","PadRing","CoilRing"}) Shadows(Find(n),false);
        Find("SunMask").GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.ShadowsOnly;
        Slime();
        Lights();
        Machine();
        Gathered();
        Effects();
        Tick(0);
    }

    Transform labRoot, labParts; Vector3 hatchAt; readonly Vector3[] shutterAt=new Vector3[2]; readonly Transform[,] signs=new Transform[2,2];
    /// 吸氣時往嘴裡飛的灰塵。
    internal void Streak(Vector3 at,Vector3 v) { var e=new ParticleSystem.EmitParams{position=at,velocity=v,startLifetime=.7f,startSize=.14f}; smoke.Emit(e,1); }
    internal void Puff(ParticleSystem p,Vector3 at,int n) { p.transform.position=at; p.Emit(MingChuan.CampusCore.Fidelity.Some(n)); }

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
        lamps[Room.Lab]=new List<Light>(GetComponentsInChildren<Light>());
        Light In(Room room,Vector3 p,Color c,float power,float range,LightType type=LightType.Point) { if(!lamps.TryGetValue(room,out var l)) lamps[room]=l=new List<Light>(); var x=Lamp(room+" lamp",type,p,c,power,range); l.Add(x); return x; }
        Color warm=new(1,.78f,.5f), cool=new(.86f,.93f,1);
        foreach(float x in new[]{-10.9f,-13.7f,-16.2f}) In(Room.Hall,new(x,2.5f,5.5f),warm,5,7);
        // 倉庫：天花板一盞大燈有影子，貨箱才看得出落在哪裡
        var big=In(Room.Store,new(-26.5f,6.1f,-.4f),new Color(1,.84f,.60f),120,24,LightType.Spot); big.transform.localRotation=Quaternion.Euler(90,0,0); big.spotAngle=150; big.innerSpotAngle=110; Sharp(big);
        foreach(float x in new[]{-21.2f,-26.2f,-31.2f}) foreach(float z in new[]{-3.6f,4.6f}) In(Room.Store,new(x,3.9f,z),warm,6,9);
        In(Room.Store,new(-36.4f,4.6f,-4),new Color(.6f,.95f,1),8,8);
        // 線圈井：底下的紫霧與銅線圈往上打光，上面幾盞工作燈
        In(Room.Well,new(-47.5f,-3.6f,3),new Color(.62f,.24f,1),26,16); In(Room.Well,new(-52.5f,-2,9),new Color(.25f,.75f,1),18,14); In(Room.Well,new(-43,-2,-3),new Color(.25f,.75f,1),18,14);
        foreach(var p in new Vector3[]{new(-42.6f,6.8f,1.6f),new(-52.2f,6.8f,8.4f),new(-47.5f,6.8f,-4.2f),new(-41,6.4f,12.2f)}) In(Room.Well,p,warm,14,13);
        var top=In(Room.Well,new(-47,9.0f,4),new Color(.92f,.95f,1),190,24,LightType.Spot); top.transform.localRotation=Quaternion.Euler(90,0,0); top.spotAngle=140; top.innerSpotAngle=100; Sharp(top);
        for(int i=0;i<6;i++) In(Room.Track,new(-36+i*4.7f,3.7f,11.6f),cool,8,8);
    }

    void Machine()
    {
        mainGoo=Take("MainGoo");
        hatchL=Take("Hatch0"); hatchR=Take("Hatch1"); hatchAt=hatchL.localPosition;
        for(int i=0;i<3;i++) latches[i]=Take("Latch"+i);
        foreach(var n in new[]{"ReelLL","ReelLR","ReelRL","ReelRR"}) reels.Add(Take(n));
        for(int i=0;i<2;i++) { shutters[i]=Take("Shutter"+i); shutterAt[i]=shutters[i].localPosition; }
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
        // 走廊牆上畫著規則：不同色吸過來，同色推出去
 foreach(var (at,turn,size) in new[]{(new Vector3(-10.75f,1.62f,7.34f),0,new Vector2(1.5f,1.0f)),(new Vector3(-13.75f,1.95f,3.66f),180,new Vector2(1.35f,.9f))}) { Poster("LibPoles",at,Quaternion.Euler(0,turn,0),size); transform.GetChild(transform.childCount-1).SetParent(halls[0],true); }
        // 最後一段巨核換極時，主機兩側翻出現在是哪一極
        for(int i=0;i<2;i++) for(int p=0;p<2;p++) { var s=signs[i,p]=Copy(p==0?"CartPlateN":"CartPlateS",transform); s.localPosition=new(i==0?-2.32f:2.32f,3.05f,16.36f); s.localRotation=Quaternion.Euler(0,180,0); s.localScale=Vector3.one*.72f; s.gameObject.SetActive(false); }
    }

    /// 實驗室拆出來的零件收在一起，離開這間時整批關掉。
    void Gathered()
    {
        labParts=Group("Lab parts",Vector3.zero); var keep=new HashSet<Transform>{labRoot,labParts,halls[0],halls[1],halls[2],halls[3],view.transform,shutters[0],shutters[1]}; var move=new List<Transform>();
        foreach(Transform t in transform) if(!keep.Contains(t) && t.name!="Cast" && t.GetComponentInChildren<Renderer>(true)) move.Add(t); foreach(var t in move) t.SetParent(labParts,true);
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

    /// 只開看得到的房間：自己這間，加上門開著的隔壁。
    internal void Rooms(TugSim s)
    {
        here=s.Here; var o=s.open; bool all=blaze>0;
        void Set(Room r,bool on) { if(seen[(int)r]==on && age>.1f) return; seen[(int)r]=on; if(lamps.TryGetValue(r,out var l)) foreach(var x in l) x.enabled=on; }
        bool lab=here is Room.Lab || here==Room.Hall&&o[0] || here==Room.Track&&o[5], hall=here is Room.Hall || here==Room.Lab&&o[0] || here==Room.Store&&o[6], store=here is Room.Store || here==Room.Hall&&o[2] || here==Room.Well&&o[7], well=here is Room.Well || here==Room.Store&&o[7]&&s.pos.Y>.9f || here==Room.Track&&o[8], track=here is Room.Track || here==Room.Well&&o[8] || here==Room.Lab&&o[5];
        if(all) track=true;
        Set(Room.Lab,lab); Set(Room.Hall,hall); Set(Room.Store,store); Set(Room.Well,well); Set(Room.Track,track);
        Show(labRoot,lab); Show(labParts,lab); for(int i=0;i<2;i++) { Show(shutters[i],i==0?lab||hall:lab||track); for(int p=0;p<2;p++) Show(signs[i,p],s.phase==2&&!s.won&&s.core.pole==p); } Show(halls[0],hall||store); Show(halls[1],well); Show(halls[2],track); if(wellFog) Show(wellFog,well);
    }
    static void Show(Transform t,bool on) { if(t && t.gameObject.activeSelf!=on) t.gameObject.SetActive(on); }
    /// 開場還黑著的時候先把每個房間畫一次，之後開門才不會頓一下。
    internal void Warm()
    {
        var keep=(view.transform.localPosition,view.transform.localRotation,view.targetTexture); var rt=RenderTexture.GetTemporary(320,180,24); view.targetTexture=rt; Show(labRoot,true); Show(labParts,true); for(int i=0;i<3;i++) Show(halls[i],true); foreach(var l in lamps.Values) foreach(var x in l) x.enabled=true;
        foreach(var (p,yaw) in new[]{(new Vector3(0,1.6f,1),0f),(new Vector3(-9.8f,1.6f,5.5f),-90f),(new Vector3(-18,1.8f,5),-115f),(new Vector3(-33,1.8f,-5),60f),(new Vector3(-39,2.8f,-4),-50f),(new Vector3(-50,4.6f,6),75f),(new Vector3(-37.5f,1.6f,11.6f),90f)}) { view.transform.localPosition=p; view.transform.localRotation=Quaternion.Euler(4,yaw,0); view.Render(); }
        (view.transform.localPosition,view.transform.localRotation,view.targetTexture)=keep; RenderTexture.ReleaseTemporary(rt); for(int i=0;i<5;i++) seen[i]=true; age=0;
    }
    internal bool Seen(Room r) => seen[(int)r]; internal Transform wellFog;

    internal void Tick(float dt)
    {
        age+=dt;
        float t=age;
        int on=0;
        for(int i=0;i<3;i++)
        {
            litNow[i]=Mathf.MoveTowards(litNow[i],lit[i],dt*1.5f);
            float k=litNow[i], flick=k<1&&k>0?(Mathf.PerlinNoise(t*30,i)>.4f?1:.2f):1;
            ring[i].intensity=(11+blaze*14)*k*flick;
            lamp[i].SetFloat("_Emit",Mathf.Lerp(.05f,2.6f,k*flick));
            lamp[i].SetColor("_Tint",Color.Lerp(new Color(.4f,.4f,.5f),new Color(.92f,.97f,1),k));
            if(lit[i]>0) on++;
        }
        cleanNow=Mathf.MoveTowards(cleanNow,clean,dt*.5f);
        float w=on/3f*.5f+cleanNow*.5f;
        // 每個房間自己的空氣：環境光、地面反光、霧的顏色與濃度，走過門口時慢慢換
        var (skyTo,groundTo,fogTo,thick)=here switch
        {
            Room.Hall => (new Color(.26f,.27f,.32f),new Color(.20f,.16f,.15f),new Color(.20f,.16f,.20f),.012f),
            Room.Store => (new Color(.30f,.27f,.27f),new Color(.24f,.18f,.13f),new Color(.26f,.19f,.18f),.010f),
            Room.Well => (new Color(.20f,.30f,.36f),new Color(.17f,.13f,.25f),new Color(.12f,.13f,.24f),.014f),
            Room.Track => (new Color(.40f,.42f,.48f),new Color(.26f,.27f,.31f),new Color(.40f,.42f,.52f),.007f),
            _ => (Color.Lerp(new Color(.17f,.21f,.31f),new Color(.40f,.44f,.50f),w),Color.Lerp(new Color(.12f,.09f,.14f),new Color(.26f,.23f,.24f),w),Color.Lerp(new Color(.13f,.06f,.18f),new Color(.30f,.30f,.36f),w),Mathf.Lerp(.022f,.006f,w))
        };
        float ease=dt<=0||age<.2f?1:1-Mathf.Exp(-3*dt); skyNow=Color.Lerp(skyNow,skyTo,ease); groundNow=Color.Lerp(groundNow,groundTo,ease); fogNow=Color.Lerp(fogNow,fogTo,ease); thickNow=Mathf.Lerp(thickNow,thick,ease);
        Air(skyNow,groundNow,fogNow,thickNow,new Color(.16f,.10f,.10f),0);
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
            float idle=.35f+.15f*Mathf.Sin(t*3+i); bool pole=sim!=null && sim.foe is Foe.Breath or Foe.Inhale;
            if(pole) { coils[i].SetFloat("_Emit",3.2f+1.2f*Mathf.Sin(t*12)); coils[i].SetColor("_Tint",MagnetGun.Pole(sim.PillarPole(i))); continue; }
            coils[i].SetFloat("_Emit",idle+coilFlash[i]*6*(Mathf.PerlinNoise(t*40,i)>.4f?1:.2f));
            coils[i].SetColor("_Tint",Color.Lerp(new Color(.45f,.85f,1),new Color(1,.95f,.6f),coilFlash[i]));
        }
        padGlow.SetFloat("_Emit",1.6f+.8f*Mathf.Sin(t*4));
        padGlow.SetColor("_Tint",new Color(1,.78f,.32f));
        padRing.localRotation=Quaternion.Euler(0,t*40,0);
        face.SetTexture("_BaseMap",faces[mood]);
        face.SetColor("_Color",Color.Lerp(sim!=null&&sim.phase==2&&!sim.won?MagnetGun.Pole(sim.core.pole)*1.5f:new Color(1.3f,.45f,1.6f),new Color(.55f,1.3f,1.5f),cleanNow)*(.85f+.15f*Mathf.Sin(t*5)));
        foreach(var r in reels) r.localRotation=Quaternion.Euler(0,0,t*(cleanNow>0?160:-40)*(r.name.Contains("LL")||r.name.Contains("RL")?1:-1.3f));
        float h=Mathf.SmoothStep(0,1,hatch);
        hatchL.localPosition=hatchAt+Vector3.left*1.35f*h; hatchR.localPosition=hatchAt+Vector3.right*1.35f*h;
        float s0=Mathf.SmoothStep(0,1,shutterOpen0), s1=Mathf.SmoothStep(0,1,shutterOpen1);
        shutters[0].localPosition=shutterAt[0]+Vector3.up*2.02f*s0; shutters[1].localPosition=shutterAt[1]+Vector3.up*2.02f*s1;
        craneUpper.localRotation=Quaternion.Euler(4*Mathf.Sin(t*.5f)+party*12*Mathf.Sin(t*6),18*Mathf.Sin(t*.23f)+party*90*Mathf.Sin(t*2),0);
        craneFore.localRotation=Quaternion.Euler(8*Mathf.Sin(t*.37f+1)-party*20,0,0);
        if(party>0 && Random.value<dt*6) Burst(confetti,transform.TransformPoint(new Vector3(Random.Range(-5f,5f),5.5f,Random.Range(4f,14f))),30);
    }
}
}
