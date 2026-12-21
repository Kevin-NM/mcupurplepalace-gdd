using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using C=MingChuan.Level09_Network.FiberCourse;

namespace MingChuan.Level09_Network
{
/// 從物件池借出的一組零件。
internal sealed class Unit
{
    internal string pool;
    internal Transform t;
    internal Transform[] parts;
    internal Vector3[] home;
    internal Material a, b;
    internal Light light;
}

/// 光纖網路的舞台：只在玩家前後一段距離內擺出賽道、建築與障礙，用過的零件收回重用。
internal sealed class FiberWorld : PaintedStage
{
    internal static readonly Color Cyan=new(.25f,.95f,1.25f), Orange=new(1.35f,.52f,.10f);
    internal static Color Phase(int c) => c==0?Cyan:Orange;
    const float Ahead=250, Behind=30;

    sealed class Deco { internal float z, end, yaw; internal string pool; internal Vector3 p; internal int tag; internal Unit u; }

    internal Camera view;
    internal List<Mark> marks;
    internal ParticleSystem sparks, shards, smoke, stars, confetti, data, lines, rain;
    internal Light key;
    internal float clean, door, coreHurt, coreBreak;
    internal int coreColor;
    internal Transform coreRoot;
    readonly Dictionary<string,Stack<Unit>> pools=new();
    readonly List<Deco> decos=new();
    readonly List<(int lane,float z0,float z1)> rails=new();
    readonly List<Deco> liveDeco=new();
    readonly List<(int,float,float,Unit)> liveRail=new();
    readonly List<Mark> liveMarks=new();
    int nextDeco, nextRail, nextMark;
    Material pulse, ringIdle, vortexGlow, coreRing, coreFace, domeA, domeB, gateBase;
    readonly Material[] ringPhase=new Material[2];
    Texture2D[] faces;
    Transform domeRoot, doorL, doorR, coreShell, coreRingT, coreFaceT, coreWall;
    readonly Transform[] plates=new Transform[6];
    readonly Vector3[] plateFly=new Vector3[6];
    Volume grade;
    ChromaticAberration aberration;
    LensDistortion lens;
    float age, cleanNow;
    internal float kick;

    internal void Build(List<Mark> list)
    {
        marks=list;
        Load("Fiber");
        view=View("Fiber camera",62,420,"FiberGrade");
        view.backgroundColor=new Color(.008f,.01f,.035f);
        grade=GetComponentInChildren<Volume>();
        var profile=Keep(grade.profile);
        foreach(var c in profile.components) Keep(c);
        profile.TryGet(out aberration); profile.TryGet(out lens);
        Slime();
        foreach(var n in new[]{"Cables","TowerA","TowerB","Plug","Mast","Hall","HallEnd","HexShell","HexMouth","HexRing","HexGlow","Vortex","VortexGlow","Core_Wall","RailGlow","Gate_Glow","Surf_Glow","Surf_Lens","Pylon","Door_Frame","Core_Ring","Bit"}) Shadows(Find(n),false);
        pulse=Glow(10,new Color(.45f,1.3f,1.7f));
        foreach(var r in Find("RailGlow").GetComponentsInChildren<Renderer>(true)) r.sharedMaterial=pulse;
        ringIdle=Tinted(new Color(.70f,.85f,1),2.2f);
        for(int i=0;i<2;i++) ringPhase[i]=Tinted(Phase(i)*.8f,3f);
        vortexGlow=Tinted(new Color(1,.55f,.25f),2.6f);
        foreach(var r in Find("VortexGlow").GetComponentsInChildren<Renderer>(true)) r.sharedMaterial=vortexGlow;
        gateBase=Tinted(Color.white,2.5f);
        faces=new Texture2D[3];
        for(int i=0;i<3;i++) faces[i]=Resources.Load<Texture2D>("LibCoreFace"+i);
        Sky();
        Landmarks();
        Effects();
        Plan();
        Hide("Rail","RailGlow","GapCap","Pylon","Cables","TowerA","TowerB","Plug","Mast","Hall","HallEnd","Pad","Door_Frame","Door_L","Door_R","HexRing","HexGlow","HexShell","HexMouth",
            "Vortex","VortexGlow","Core_Shell","Core_Plate","Core_Ring","Core_Wall","Crate","Firewall","Gate_Frame","Gate_Glow","Hoop","Bit");
        key=Lamp("Key light",LightType.Spot,Vector3.zero,new Color(.80f,.88f,1),240,46);
        key.spotAngle=70; key.innerSpotAngle=48; key.shadowNearPlane=2;
        Sharp(key);
        Reset(0);
    }

    Material Tinted(Color c,float emit)
    {
        var m=Own(Paint("LibGlow"));
        m.SetColor("_Tint",c);
        m.SetFloat("_Emit",emit);
        return m;
    }

    void Slime()
    {
        var m=Keep(new Material(Resources.Load<Shader>("LibraryGoo")));
        m.SetFloat("_Level",.85f);
        foreach(var r in GetComponentsInChildren<Renderer>(true))
        {
            var s=r.sharedMaterials; bool any=false;
            for(int i=0;i<s.Length;i++) if(s[i]==Paint("LibGoo")) { s[i]=m; any=true; }
            if(any) r.sharedMaterials=s;
        }
    }

    // ---------------------------------------------------------------- sky domes, one infected and one clean, crossfaded by the purification
    void Sky()
    {
        domeRoot=Group("Sky",Vector3.zero);
        var mesh=Dome(380);
        domeA=Glow(8,Color.white,Resources.Load<Texture2D>("LibFiberSky"));
        domeB=Glow(8,Color.black,Resources.Load<Texture2D>("LibFiberDawn"));
        Card("Sky infected",mesh,domeA,domeRoot);
        Card("Sky clean",mesh,domeB,domeRoot);
    }

    Mesh Dome(float r)
    {
        const int W=48, H=24;
        var v=new List<Vector3>(); var uv=new List<Vector2>(); var tri=new List<int>();
        for(int j=0;j<=H;j++)
            for(int i=0;i<=W;i++)
            {
                float lon=(i/(float)W-.5f)*Mathf.PI*2, lat=(j/(float)H-.5f)*Mathf.PI;
                v.Add(new Vector3(Mathf.Sin(lon)*Mathf.Cos(lat),Mathf.Sin(lat),Mathf.Cos(lon)*Mathf.Cos(lat))*r);
                uv.Add(new Vector2(i/(float)W,j/(float)H));
            }
        for(int j=0;j<H;j++)
            for(int i=0;i<W;i++) { int a=j*(W+1)+i; tri.AddRange(new[]{a,a+W+1,a+1,a+1,a+W+1,a+W+2}); }
        var m=Keep(new Mesh{name="Dome"});
        m.SetVertices(v); m.SetUVs(0,uv); m.SetTriangles(tri,0);
        var col=new Color[v.Count]; for(int i=0;i<col.Length;i++) col[i]=Color.white; m.colors=col;
        m.RecalculateBounds(); m.bounds=new Bounds(Vector3.zero,Vector3.one*r*2);
        return m;
    }

    // ---------------------------------------------------------------- pieces that are always there
    void Landmarks()
    {
        Copy("HallEnd",transform).localPosition=new(0,0,-14);
        Copy("Pad",transform).localPosition=new(0,0,0);
        Copy("Door_Frame",transform).localPosition=new(0,0,C.DoorZ);
        doorL=Copy("Door_L",transform); doorR=Copy("Door_R",transform);
        Copy("HexMouth",transform).localPosition=new(0,0,C.TunnelIn);
        var exit=Copy("HexMouth",transform); exit.localPosition=new(0,0,C.TunnelOut); exit.localRotation=Quaternion.Euler(0,180,0);
        Sign(0,new(0,5.2f,C.DoorZ-.52f),new(3.2f,.8f),new Color(.6f,1.6f,2f));
        Sign(1,new(0,9.7f,C.TunnelIn-1.4f),new(6.4f,1.6f),new Color(2f,1.4f,.7f));
        Sign(2,new(0,7.8f,C.TunnelOut+42),new(7,1.75f),new Color(2f,.8f,1.6f));
        // the firewall core at the end of the ride
        coreRoot=Group("Firewall core",new(0,3.2f,C.CoreZ+2));
        coreShell=Copy("Core_Shell",coreRoot); coreShell.localRotation=Quaternion.identity;
        coreRingT=Copy("Core_Ring",coreRoot);
        coreRing=Tinted(Cyan,3);
        foreach(var r in coreRingT.GetComponentsInChildren<Renderer>()) r.sharedMaterial=coreRing;
        for(int i=0;i<6;i++) plates[i]=Copy("Core_Plate",coreRoot);
        coreFace=Glow(8,new Color(1.6f,.6f,2f),faces[0]);
        coreFaceT=Card("Core face",Sheet(new(-1.7f,-1.28f,0),new(1.7f,-1.28f,0),new(1.7f,1.28f,0),new(-1.7f,1.28f,0)),coreFace,coreRoot).transform;
        coreFaceT.localPosition=new(0,.1f,-3.28f);
        coreWall=Copy("Core_Wall",transform); coreWall.localPosition=new(0,3.2f,C.CoreZ+14);
        Lamp("Core glow",LightType.Point,new(0,4,C.CoreZ-4),new Color(.7f,.25f,1),30,26);
    }

    void Sign(int i,Vector3 p,Vector2 size,Color c)
    {
        var t=Card("Sign",Sheet(new(-size.x/2,-size.y/2,0),new(size.x/2,-size.y/2,0),new(size.x/2,size.y/2,0),new(-size.x/2,size.y/2,0)),Glow(8,c,Resources.Load<Texture2D>("LibSign"+i))).transform;
        t.localPosition=p;
    }

    void Effects()
    {
        sparks=Puffs("Sparks",new Color(2.2f,1.6f,.8f),.5f,.12f,7,1.2f,"LibStar");
        shards=Puffs("Fog shards",new Color(.9f,.35f,1.4f),.9f,.35f,7,1.4f,"LibStar");
        smoke=Puffs("Fog burst",new Color(.42f,.14f,.66f),1.2f,1.6f,3,-.1f);
        stars=Puffs("Stars",new Color(1.6f,1.3f,.4f),.8f,.3f,4,-.2f,"LibStar");
        data=Puffs("Data",new Color(.5f,1.4f,1.8f),.7f,.22f,9,.0f,"LibStar");
        confetti=Puffs("Confetti",new Color(.9f,.9f,1),4.5f,.25f,10,.3f);
        var c=confetti.main; c.startColor=new ParticleSystem.MinMaxGradient(new Color(.4f,1,1.2f),new Color(1.2f,.6f,.2f));
        lines=Streaks("Speed lines",new Color(.5f,.8f,1.2f),9,.05f);
        rain=Streaks("Data rain",new Color(.35f,.6f,1f),6,.03f);
        var s=rain.shape; s.shapeType=ParticleSystemShapeType.Box; s.scale=new(26,2,30); rain.transform.localPosition=new(0,9,24);
        var vo=rain.velocityOverLifetime; vo.y=new ParticleSystem.MinMaxCurve(-22); vo.z=new ParticleSystem.MinMaxCurve(-30);
        var e=rain.emission; e.rateOverTime=0;
    }

    /// 繞著鏡頭往後飛的光條，越快越多。
    ParticleSystem Streaks(string name,Color color,float radius,float size)
    {
        var g=new GameObject(name,typeof(ParticleSystem));
        g.transform.SetParent(view.transform,false);
        g.transform.localPosition=new(0,0,46);
        var p=g.GetComponent<ParticleSystem>();
        p.Stop();
        var m=p.main; m.loop=true; m.playOnAwake=false; m.maxParticles=600; m.startLifetime=new ParticleSystem.MinMaxCurve(.55f,.8f); m.startSpeed=0;
        m.startSize=new ParticleSystem.MinMaxCurve(size*.6f,size*1.4f); m.simulationSpace=ParticleSystemSimulationSpace.Local;
        var sh=p.shape; sh.shapeType=ParticleSystemShapeType.Circle; sh.radius=radius; sh.radiusThickness=.15f;
        var v=p.velocityOverLifetime; v.enabled=true; v.space=ParticleSystemSimulationSpace.Local; v.x=new ParticleSystem.MinMaxCurve(0); v.y=new ParticleSystem.MinMaxCurve(0); v.z=new ParticleSystem.MinMaxCurve(-80);
        var col=p.colorOverLifetime; col.enabled=true;
        var gr=new Gradient(); gr.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.3f),new GradientAlphaKey(1,.8f),new GradientAlphaKey(0,1)});
        col.color=gr;
        var e=p.emission; e.rateOverTime=0;
        var r=g.GetComponent<ParticleSystemRenderer>();
        r.renderMode=ParticleSystemRenderMode.Stretch; r.velocityScale=.06f; r.lengthScale=1;
        r.sharedMaterial=Glow(0,color,soft);
        r.shadowCastingMode=ShadowCastingMode.Off;
        p.Play();
        return p;
    }

    // ---------------------------------------------------------------- where everything stands along the ride
    void D(string pool,float z,Vector3 p,float yaw=0,float len=0,int tag=0) => decos.Add(new Deco{pool=pool,z=z,end=z+len,p=p,yaw=yaw,tag=tag});

    void Plan()
    {
        var rnd=new System.Random(9);
        float R(float a,float b) => a+(float)rnd.NextDouble()*(b-a);
        for(float z=-32;z<C.DoorZ;z+=16) D("Hall",z,new(0,0,z),0,16);
        void Open(float z0,float z1,bool towers,bool vortex)
        {
            for(float z=z0+6;z<z1-4;z+=16) D("Pylon",z,new(0,0,z));
            for(float z=z0-16;z<z1+24;z+=32) D("Cables",z,new(0,0,z),0,32);
            string[] kinds={"TowerA","TowerB","Plug","Mast","TowerA"};
            float side=1;
            for(float z=z0+18;z<z1;z+=towers?R(13,22):R(26,36))
            {
                side=-side;
                D(kinds[rnd.Next(kinds.Length)],z,new(side*R(17,30),0,z),R(0,360),0);
            }
            if(vortex) for(float z=z0+24;z<z1-30;z+=44) D("Vortex",z,new(0,2,z),0,0,1);
        }
        Open(C.DoorZ,C.TunnelIn,true,false);
        Open(C.TunnelOut,C.CoreZ+40,false,true);
        for(float z=C.TunnelIn;z<C.TunnelOut;z+=12) D("HexShell",z,new(0,0,z),0,12);
        for(float z=C.TunnelIn+3;z<C.TunnelOut;z+=6)
        {
            int tag=-1;
            foreach(var m in marks) if(m.kind==Thing.Gate && m.z>=z && m.z-z<60) { tag=m.color; break; }
            D("HexRing",z,new(0,0,z),0,0,tag);
        }
        foreach(var m in marks) if(m.kind==Thing.Gap) { D("GapCap",m.z,new(m.X,0,m.z)); D("GapCap",m.z+m.len,new(m.X,0,m.z+m.len)); }
        decos.Sort((a,b)=>a.z.CompareTo(b.z));
        rails.AddRange(C.Rails(marks));
    }

    // ---------------------------------------------------------------- the pools
    Unit Rent(string pool)
    {
        if(!pools.TryGetValue(pool,out var s)) pools[pool]=s=new Stack<Unit>();
        var u=s.Count>0?s.Pop():Make(pool);
        u.t.gameObject.SetActive(true);
        return u;
    }

    void Return(Unit u)
    {
        if(u==null) return;
        u.t.gameObject.SetActive(false);
        pools[u.pool].Push(u);
    }

    Unit Make(string pool)
    {
        var u=new Unit{pool=pool};
        switch(pool)
        {
            case "Rail":
                u.t=Group("Rail",Vector3.zero); Copy("Rail",u.t); Copy("RailGlow",u.t); break;
            case "Crates":
                u.t=Group("Crates",Vector3.zero);
                u.parts=new Transform[3]; u.home=new Vector3[3];
                for(int i=0;i<3;i++) { u.parts[i]=Copy("Crate",u.t); u.home[i]=new Vector3((i-1)*.72f,0,0); }
                break;
            case "Gate":
                u.t=Group("Gate",Vector3.zero);
                Copy("Gate_Frame",u.t);
                var glow=Copy("Gate_Glow",u.t);
                u.a=Own(gateBase);
                foreach(var r in glow.GetComponentsInChildren<Renderer>()) r.sharedMaterial=u.a;
                u.b=Glow(11,Cyan);
                u.parts=new[]{Card("Membrane",Sheet(new(-4.1f,0,0),new(4.1f,0,0),new(4.1f,4.45f,0),new(-4.1f,4.45f,0)),u.b,u.t).transform};
                u.light=Lamp("Gate light",LightType.Point,new(0,2.3f,-.6f),Color.white,6,10,u.t);
                break;
            case "Bit":
                u.t=Group("Bit",Vector3.zero);
                u.parts=new[]{Copy("Bit",u.t)};
                Halo(u.t,new Color(.25f,.7f,1)).localScale=Vector3.one*.9f;
                break;
            case "HexRing":
                u.t=Group("Hex ring",Vector3.zero); Copy("HexRing",u.t); u.parts=new[]{Copy("HexGlow",u.t)}; break;
            case "Vortex":
                u.t=Group("Vortex",Vector3.zero); u.parts=new[]{Copy("Vortex",u.t),Copy("VortexGlow",u.t)}; break;
            case "Hoop":
                u.t=Group("Hoop",Vector3.zero); u.parts=new[]{Copy("Hoop",u.t)}; Halo(u.t,new Color(.9f,.6f,.15f)).localScale=Vector3.one*2.6f; break;
            default:
                u.t=Copy(pool,transform); break;
        }
        return u;
    }

    // ---------------------------------------------------------------- streaming along the ride
    internal void Reset(float z)
    {
        foreach(var d in liveDeco) { Return(d.u); d.u=null; }
        liveDeco.Clear();
        foreach(var r in liveRail) Return(r.Item4);
        liveRail.Clear();
        foreach(var m in liveMarks) { Return(m.u); m.u=null; }
        liveMarks.Clear();
        foreach(var m in marks) if(m.z>=z-5) { m.done=false; m.hit=false; m.age=0; }
        nextDeco=0; while(nextDeco<decos.Count && decos[nextDeco].z<z-80) nextDeco++;
        nextRail=0; while(nextRail<rails.Count && rails[nextRail].z0<z-40) nextRail++;
        nextMark=0; while(nextMark<marks.Count && marks[nextMark].z<z-5) nextMark++;
        coreHurt=coreBreak=0;
        coreRoot.gameObject.SetActive(true);
        coreShell.localScale=Vector3.one;
        Stream(z);
    }

    static bool Gone(Deco d,float z) => d.end+(d.pool=="Hall"||d.pool=="HexShell"||d.pool=="Cables"?0:14)<z-Behind;

    internal void Stream(float z)
    {
        while(nextDeco<decos.Count && decos[nextDeco].z<z+Ahead)
        {
            var d=decos[nextDeco++];
            if(Gone(d,z)) continue;
            d.u=Rent(d.pool);
            d.u.t.localPosition=d.p;
            d.u.t.localRotation=Quaternion.Euler(0,d.yaw,0);
            if(d.pool=="HexRing") foreach(var r in d.u.parts[0].GetComponentsInChildren<Renderer>()) r.sharedMaterial=d.tag<0?ringIdle:ringPhase[d.tag];
            liveDeco.Add(d);
        }
        for(int i=liveDeco.Count-1;i>=0;i--)
        {
            var d=liveDeco[i];
            if(Gone(d,z)) { Return(d.u); d.u=null; liveDeco.RemoveAt(i); }
        }
        while(nextRail<rails.Count && rails[nextRail].z0<z+Ahead-40)
        {
            var (lane,z0,z1)=rails[nextRail++];
            var u=Rent("Rail");
            u.t.localPosition=new(lane*C.Lane,0,z0);
            u.t.localScale=new(1,1,(z1-z0)/8);
            liveRail.Add((lane,z0,z1,u));
        }
        for(int i=liveRail.Count-1;i>=0;i--) if(liveRail[i].Item3<z-Behind) { Return(liveRail[i].Item4); liveRail.RemoveAt(i); }
        while(nextMark<marks.Count && marks[nextMark].z<z+Ahead-30)
        {
            var m=marks[nextMark++];
            string pool=m.kind switch { Thing.Crate=>"Crates", Thing.Wall=>"Firewall", Thing.Gate=>"Gate", Thing.Hoop=>"Hoop", Thing.Bit=>"Bit", _=>null };
            if(pool==null || m.done) continue;
            m.u=Rent(pool);
            Place(m);
            liveMarks.Add(m);
        }
        for(int i=liveMarks.Count-1;i>=0;i--)
        {
            var m=liveMarks[i];
            if(m.z<z-Behind || m.u!=null && !m.u.t.gameObject.activeSelf) { Return(m.u); m.u=null; liveMarks.RemoveAt(i); }
        }
    }

    void Place(Mark m)
    {
        var t=m.u.t;
        t.localPosition=new(m.X,m.kind==Thing.Hoop||m.kind==Thing.Bit?m.h:0,m.z);
        t.localRotation=Quaternion.identity;
        t.localScale=Vector3.one;
        var rnd=new System.Random((int)(m.z*10)+m.lane);
        if(m.kind==Thing.Crate)
        {
            for(int i=0;i<3;i++)
            {
                var p=m.u.parts[i];
                p.localPosition=m.u.home[i]+new Vector3(0,0,(float)rnd.NextDouble()*.12f-.06f);
                p.localRotation=Quaternion.Euler(0,(float)rnd.NextDouble()*16-8,0);
                p.gameObject.SetActive(true);
            }
        }
        if(m.kind==Thing.Gate)
        {
            var c=Phase(m.color);
            m.u.b.SetColor("_Color",c*.9f);
            m.u.a.SetColor("_Tint",c*.8f);
            m.u.light.color=c;
            m.u.light.intensity=6;
            m.u.parts[0].gameObject.SetActive(true);
            m.u.parts[0].localScale=Vector3.one;
        }
    }

    /// 撞到的東西四散。push 是玩家撞上去的方向與力道。
    internal void Smash(Mark m,float speed)
    {
        m.hit=true; m.age=0;
        if(m.u==null) return;
        var rnd=new System.Random((int)(m.z*7));
        float R(float a,float b) => a+(float)rnd.NextDouble()*(b-a);
        var at=m.u.t.position+Vector3.up*.6f;
        if(m.kind==Thing.Crate)
        {
            m.spin=new Vector3[6];
            for(int i=0;i<3;i++) { m.spin[i]=new Vector3(R(-3,3)+(i-1)*3,R(5,9),speed*R(.35f,.6f)); m.spin[i+3]=new Vector3(R(-600,600),R(-600,600),R(-600,600)); }
            Burst(shards,at,24); Burst(smoke,at,8);
        }
        else if(m.kind==Thing.Wall) { Burst(sparks,at+Vector3.up*.8f,30); Burst(shards,at+Vector3.up,20); Burst(smoke,at,10); }
        else if(m.kind==Thing.Gate) { Burst(shards,at+Vector3.up*1.6f,50); m.u.parts[0].gameObject.SetActive(false); }
    }

    /// 穿過同色閘門時，膜面像水波一樣盪開。
    internal void Pass(Mark m)
    {
        m.hit=true; m.age=0;
        if(m.u==null) return;
        Burst(data,m.u.t.position+Vector3.up*2,60);
    }

    internal void Collect(Mark m)
    {
        m.hit=true; m.age=0;
        if(m.u==null) return;
        Burst(m.kind==Thing.Hoop?stars:data,m.u.t.position,m.kind==Thing.Hoop?40:8);
        if(m.kind==Thing.Bit) m.u.t.gameObject.SetActive(false);
    }

    // ---------------------------------------------------------------- every frame
    internal void Tick(float dt,float z,Vector3 player,int section)
    {
        age+=dt;
        float t=age;
        Stream(z);
        domeRoot.position=view.transform.position;
        cleanNow=Mathf.MoveTowards(cleanNow,clean,dt*.6f);
        float k=Mathf.SmoothStep(0,1,cleanNow);
        float density=section==0?.010f:section==2?.0075f:.0050f;
        Air(Color.Lerp(section==0?new Color(.20f,.24f,.40f):new Color(.16f,.20f,.42f),new Color(.62f,.68f,.82f),k),
            Color.Lerp(new Color(.10f,.07f,.18f),new Color(.36f,.36f,.46f),k),
            Color.Lerp(section==0?new Color(.02f,.025f,.06f):new Color(.035f,.03f,.10f),new Color(.34f,.52f,.84f),k),Mathf.Lerp(density,.0032f,k),
            Color.Lerp(new Color(.05f,.05f,.08f),new Color(.30f,.30f,.32f),k),0);
        domeA.SetColor("_Color",Color.white*(1-k));
        domeB.SetColor("_Color",Color.white*.78f*k);
        view.backgroundColor=Color.Lerp(new Color(.008f,.01f,.035f),new Color(.6f,.75f,.95f),k);
        pulse.SetColor("_Color",Color.Lerp(new Color(.45f,1.3f,1.7f),new Color(1.6f,1.5f,1.2f),k)*(1+.5f*kick));
        vortexGlow.SetColor("_Tint",Color.Lerp(new Color(1,.55f,.25f),new Color(.8f,.95f,1),k));
        key.transform.localPosition=player+new Vector3(-3.2f,9.5f,-5.5f);
        key.transform.localRotation=Quaternion.LookRotation(player+new Vector3(0,.4f,5)-key.transform.localPosition);
        key.intensity=Mathf.Lerp(section==0?170:240,320,k);
        float d=Mathf.SmoothStep(0,1,door);
        doorL.localPosition=new(-4.3f*d,0,C.DoorZ); doorR.localPosition=new(4.3f*d,0,C.DoorZ);
        foreach(var x in liveDeco) if(x.pool=="Vortex") { x.u.t.localRotation=Quaternion.Euler(0,0,t*(x.z%88<44?24:-30)); }
        foreach(var m in liveMarks) Animate(m,dt,t);
        Core(dt,t);
        coreWall.localPosition=new(0,3.2f-70*k*k,C.CoreZ+14);
        kick=Mathf.MoveTowards(kick,0,dt*1.8f);
        if(aberration) aberration.intensity.value=.05f+.55f*kick;
        if(lens) lens.intensity.value=-.02f-.22f*kick;
    }

    void Animate(Mark m,float dt,float t)
    {
        var u=m.u; if(u==null) return;
        if(m.hit) m.age+=dt;
        switch(m.kind)
        {
            case Thing.Bit:
                u.parts[0].localRotation=Quaternion.Euler(0,t*160+m.z*20,0);
                u.parts[0].localPosition=Vector3.up*.08f*Mathf.Sin(t*3+m.z);
                break;
            case Thing.Hoop:
                u.parts[0].localRotation=Quaternion.Euler(0,0,t*40);
                if(m.hit) { u.t.localScale=Vector3.one*(1+m.age*2.5f); if(m.age>.35f) u.t.gameObject.SetActive(false); }
                break;
            case Thing.Crate:
                if(!m.hit || m.spin==null) break;
                for(int i=0;i<3;i++)
                {
                    m.spin[i]+=Vector3.down*22*dt;
                    u.parts[i].localPosition+=m.spin[i]*dt;
                    u.parts[i].localRotation*=Quaternion.Euler(m.spin[i+3]*dt);
                }
                if(m.age>1.6f) u.t.gameObject.SetActive(false);
                break;
            case Thing.Wall:
                if(!m.hit) break;
                float f=Mathf.Clamp01(m.age*2.2f);
                u.t.localRotation=Quaternion.Euler(-95*f*f,0,0);
                u.t.localPosition=new(m.X,-2.5f*Mathf.Max(0,m.age-.4f)*Mathf.Max(0,m.age-.4f)*4,m.z+.6f*f);
                if(m.age>1.4f) u.t.gameObject.SetActive(false);
                break;
            case Thing.Gate:
                var c=Phase(m.color);
                float wob=m.hit?Mathf.Exp(-m.age*3):0;
                u.parts[0].localScale=new Vector3(1+.06f*wob*Mathf.Sin(m.age*40),1+.04f*wob*Mathf.Cos(m.age*37),1);
                u.b.SetColor("_Color",c*(.9f+.25f*Mathf.Sin(t*6+m.z)+2.5f*wob));
                u.light.intensity=6+18*wob;
                break;
        }
    }

    void Core(float dt,float t)
    {
        var c=Phase(coreColor);
        coreRing.SetColor("_Tint",c*(.8f+.2f*Mathf.Sin(t*5)));
        coreHurt=Mathf.MoveTowards(coreHurt,0,dt*1.2f);
        float j=coreHurt*(Mathf.PerlinNoise(t*30,1)-.5f);
        coreFace.SetTexture("_BaseMap",faces[coreBreak>0?1:coreHurt>.1f?1:(int)(t*.7f)%5==4?2:0]);
        coreFace.SetColor("_Color",Color.Lerp(new Color(1.6f,.6f,2f),c,.35f)*(.85f+.15f*Mathf.Sin(t*7)));
        if(coreBreak<=0)
        {
            coreShell.localRotation=Quaternion.Euler(4*Mathf.Sin(t*1.3f)+j*20,6*Mathf.Sin(t*.9f),j*25);
            coreShell.localScale=Vector3.one*(1+.03f*Mathf.Sin(t*3)+.12f*coreHurt);
            coreRingT.localRotation=Quaternion.Euler(0,0,t*30);
            coreFaceT.localPosition=new(j*.6f,.1f,-3.28f);
            for(int i=0;i<6;i++)
            {
                float a=t*.8f+i*Mathf.PI/3;
                plates[i].localPosition=new(5.7f*Mathf.Cos(a),5.7f*Mathf.Sin(a),-.6f);
                plates[i].localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg);
                plateFly[i]=new Vector3(Mathf.Cos(a),Mathf.Sin(a),-.4f)*14;
            }
            return;
        }
        coreBreak+=dt;
        coreShell.localScale=Vector3.one*Mathf.Max(0,1+coreBreak*3-coreBreak*coreBreak*6);
        coreFaceT.gameObject.SetActive(coreBreak<.25f);
        coreRingT.localScale=Vector3.one*(1+coreBreak*4);
        for(int i=0;i<6;i++) { plateFly[i]+=Vector3.down*9*dt; plates[i].localPosition+=plateFly[i]*dt; plates[i].localRotation*=Quaternion.Euler(200*dt,300*dt,0); }
        if(coreBreak>2.5f) coreRoot.gameObject.SetActive(false);
    }

    internal void Break()
    {
        coreBreak=.001f;
        var at=coreRoot.position;
        Burst(shards,at,120); Burst(smoke,at,40); Burst(sparks,at,80); Burst(data,at,120);
    }
}
}
