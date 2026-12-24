using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using C=MingChuan.Level09_Network.FiberCourse;

namespace MingChuan.Level09_Network
{
internal static class FiberSpace
{
    internal static Vector3 U(this System.Numerics.Vector3 v) => new(v.X,v.Y,v.Z);
    internal static Vector3 On(this Spot s,float x,float y) => s.At(x,y).U();
    internal static Quaternion Turn(this Spot s) => Quaternion.LookRotation(s.fwd.U(),s.up.U());
}

/// 從物件池借出的一組零件。
internal sealed class Unit
{
    internal string pool;
    internal Transform t;
    internal Transform[] parts;
    internal Material a, b;
    internal Light light;
    internal Strip strip;
    internal Vector3[] spin;
    internal float age;
    internal bool busy;
}

/// 沿著光纖彎曲的長條模型：頂點照所在的距離套上軌道方位。
internal sealed class Strip
{
    readonly Vector3[] v0, n0, v, n;
    readonly Vector2[] uv0, uv;
    readonly int[] row;
    readonly float[] zs;
    readonly Spot[] spots;
    readonly Vector3[] p, r, u, f;
    internal readonly Mesh mesh;

    internal Strip(Mesh source)
    {
        mesh=Object.Instantiate(source);
        mesh.MarkDynamic();
        v0=source.vertices; n0=source.normals; uv0=source.uv;
        v=new Vector3[v0.Length]; n=new Vector3[v0.Length]; uv=new Vector2[v0.Length]; row=new int[v0.Length];
        var z=new List<float>();
        for(int i=0;i<v0.Length;i++)
        {
            int k=z.FindIndex(q=>Mathf.Abs(q-v0[i].z)<.004f);
            if(k<0) { k=z.Count; z.Add(v0[i].z); }
            row[i]=k;
        }
        zs=z.ToArray(); spots=new Spot[zs.Length]; p=new Vector3[zs.Length]; r=new Vector3[zs.Length]; u=new Vector3[zs.Length]; f=new Vector3[zs.Length];
    }

    /// stretch 是每公尺模型對應幾公尺光纖，x 是往右偏多少。flow 為真時 uv 的直向改成沿路的距離。回傳原點。
    internal Vector3 Bend(FiberPath path,float s,float stretch,float x,bool flow)
    {
        var origin=path.Eval(s).p.U();
        for(int i=0;i<zs.Length;i++) { var q=path.Eval(s+zs[i]*stretch); p[i]=q.p.U()-origin; r[i]=q.right.U(); u[i]=q.up.U(); f[i]=q.fwd.U(); }
        for(int i=0;i<v0.Length;i++)
        {
            int k=row[i]; var a=v0[i]; var b=n0[i];
            v[i]=p[k]+r[k]*(a.x+x)+u[k]*a.y;
            n[i]=r[k]*b.x+u[k]*b.y+f[k]*b.z;
            uv[i]=flow?new Vector2(uv0[i].x,s+zs[k]*stretch):uv0[i];
        }
        mesh.SetVertices(v); mesh.SetNormals(n); if(flow) mesh.SetUVs(0,uv);
        mesh.RecalculateBounds();
        return origin;
    }
}

/// 光纖網路的舞台：軌道、障礙、光線與天空。街景在 FiberCity.cs。只擺出玩家前後一段距離，用過的零件收回重用。
internal sealed partial class FiberWorld : PaintedStage
{
    internal static readonly Color Cyan=new(.25f,.95f,1.25f), Orange=new(1.35f,.52f,.10f);
    internal static Color Phase(int c) => c==0?Cyan:Orange;
    const float Ahead=230, Behind=26;

    sealed class Deco
    {
        internal string pool; internal float s, from, to;     // 玩家在 from 到 to 之間時看得到
        internal Vector3 p, scale=Vector3.one; internal Quaternion q=Quaternion.identity;
        internal int tag; internal bool bend; internal float x; internal Unit u;
    }
    /// 一條路上照順序出現的東西。
    sealed class Reel
    {
        internal FiberTrack track; internal FiberPath path => track.path;
        internal readonly List<Deco> decos=new(), live=new();
        internal readonly List<Unit> units=new();
        internal readonly Dictionary<Mark,Unit> marks=new();
        internal int next; internal float laid, here;
    }

    internal Camera view;
    internal ParticleSystem sparks, shards, smoke, stars, confetti, data, lines, rain, spray, embers;
    internal Light key;
    internal float clean, door, kick;
    internal FiberBoss boss;
    FiberSim sim;
    readonly Reel[] reels=new Reel[2];
    readonly Dictionary<string,Stack<Unit>> pools=new();
    readonly Dictionary<string,(Mesh mesh,Material[] mats)> merged=new();
    Material pulse, ringIdle, vortexGlow, gateBase, arrow, padMain, padSide, warn;
    readonly Material[] ringPhase=new Material[2];
    Transform domeRoot, doorL, doorR, floor;
    ChromaticAberration aberration;
    LensDistortion lens;
    float age, cleanNow;

    internal void Build(FiberSim rules)
    {
        sim=rules;
        Load("Fiber"); Load("FiberCity"); Load("FiberFoe");
        view=View("Fiber camera",62,1250,"FiberGrade"); if(!SystemInfo.usesReversedZBuffer) view.nearClipPlane=.8f;      // OpenGL ES 的深度精度差，遠處大樓的窗才不會破洞
        view.backgroundColor=new Color(.008f,.01f,.035f);
        var profile=Keep(GetComponentInChildren<Volume>().profile);
        foreach(var c in profile.components) Keep(c);
        profile.TryGet(out aberration); profile.TryGet(out lens);
        Repaint();
        pulse=Glow(10,new Color(.45f,1.3f,1.7f));
        ringIdle=Tinted(new Color(.70f,.85f,1),2.2f);
        for(int i=0;i<2;i++) ringPhase[i]=Tinted(Phase(i)*.8f,3f);
        vortexGlow=Tinted(new Color(1,.55f,.25f),2.6f);
        gateBase=Tinted(Color.white,2.5f);
        arrow=Glow(13,new Color(2.2f,.45f,1.3f));
        padMain=Glow(13,new Color(.5f,1.7f,2f)); padSide=Glow(13,new Color(2.2f,1.1f,.25f));
        warn=Glow(7,new Color(1.8f,.22f,.5f),soft);
        Sky();
        Effects();
        for(int i=0;i<2;i++) reels[i]=new Reel{track=sim.tracks[i]};
        Landmarks();
        Plan();
        Stock();
        boss=new GameObject("Firewall core").AddComponent<FiberBoss>();
        boss.transform.SetParent(transform,false);
        boss.Build(this);
        foreach(var n in new[]{"Fiber","FiberCity","FiberFoe"}) transform.Find(n+"(Clone)").gameObject.SetActive(false);
        key=Lamp("Key light",LightType.Spot,Vector3.zero,new Color(.80f,.88f,1),240,46);
        key.spotAngle=70; key.innerSpotAngle=48; key.shadowNearPlane=2;
        Sharp(key);
        Reset();
    }

    internal Material Tinted(Color c,float emit)
    {
        var m=Own(Paint("LibGlow"));
        m.SetColor("_Tint",c);
        m.SetFloat("_Emit",emit);
        return m;
    }

    /// 樓房、伺服器峭壁與雲改用數位城市的著色器。
    void Repaint()
    {
        var swap=new Dictionary<Material,Material>();
        foreach(var (n,mode) in new[]{("LibNetWall",0),("LibNetRack",3),("LibNetCloud",2)})
        {
            var m=Keep(new Material(Resources.Load<Shader>("LibraryNet")));
            m.SetFloat("_Mode",mode); swap[Paint(n)]=m;
        }
        foreach(var r in GetComponentsInChildren<Renderer>(true))
        {
            var s=r.sharedMaterials; bool any=false;
            for(int i=0;i<s.Length;i++) if(swap.TryGetValue(s[i],out var m)) { s[i]=m; any=true; }
            if(any) r.sharedMaterials=s;
        }
    }

    void Sky()
    {
        domeRoot=Group("Sky",Vector3.zero);
        const int W=48, H=24; const float R=1100;
        var v=new List<Vector3>(); var tri=new List<int>();
        for(int j=0;j<=H;j++)
            for(int i=0;i<=W;i++)
            {
                float lon=(i/(float)W-.5f)*Mathf.PI*2, lat=(j/(float)H-.5f)*Mathf.PI;
                v.Add(new Vector3(Mathf.Sin(lon)*Mathf.Cos(lat),Mathf.Sin(lat),Mathf.Cos(lon)*Mathf.Cos(lat))*R);
            }
        for(int j=0;j<H;j++)
            for(int i=0;i<W;i++) { int a=j*(W+1)+i; tri.AddRange(new[]{a,a+W+1,a+1,a+1,a+W+1,a+W+2}); }
        var m=Keep(new Mesh{name="Dome"});
        m.SetVertices(v); m.SetTriangles(tri,0); m.bounds=new Bounds(Vector3.zero,Vector3.one*R*2);
        Card("Sky",m,Keep(new Material(Resources.Load<Shader>("LibraryNetSky"))),domeRoot);
        var ground=Keep(new Material(Resources.Load<Shader>("LibraryNet")));
        ground.SetFloat("_Mode",1);
        floor=Card("Floor",Flat(2600),ground,transform).transform;
    }

    void Landmarks()
    {
        Copy("HallEnd",transform).localPosition=new(0,0,-14);
        Copy("Pad",transform);
        Copy("Door_Frame",transform).localPosition=new(0,0,C.DoorZ);
        doorL=Copy("Door_L",transform); doorR=Copy("Door_R",transform);
        var path=reels[0].path;
        Spot a=path.Eval(C.TunnelIn), b=path.Eval(C.TunnelOut);
        foreach(var (s,turn) in new[]{(a,0f),(b,180f)}) { var t=Copy("HexMouth",transform); t.localPosition=s.p.U(); t.localRotation=s.Turn()*Quaternion.Euler(0,turn,0); }
        Sign("LibSign0",path.Eval(C.DoorZ-.52f),5.2f,new(3.2f,.8f),new Color(.6f,1.6f,2f));
        Sign("LibSign1",path.Eval(C.TunnelIn-1.4f),9.7f,new(6.4f,1.6f),new Color(2f,1.4f,.7f));
        Sign("LibSign2",path.Eval(C.TunnelOut+52),8.2f,new(7,1.75f),new Color(2f,.8f,1.6f));
    }

    Transform Sign(string picture,Spot at,float up,Vector2 size,Color c)
    {
        var t=Card("Sign",Sheet(new(-size.x/2,-size.y/2,0),new(size.x/2,-size.y/2,0),new(size.x/2,size.y/2,0),new(-size.x/2,size.y/2,0)),Glow(8,c,Resources.Load<Texture2D>(picture))).transform;
        t.localPosition=at.On(0,up); t.localRotation=at.Turn();
        return t;
    }

    void Effects()
    {
        sparks=Puffs("Sparks",new Color(2.2f,1.6f,.8f),.5f,.12f,7,1.2f,"LibStar");
        shards=Puffs("Fog shards",new Color(.9f,.35f,1.4f),.9f,.35f,9,1.0f,"LibStar");
        smoke=Puffs("Fog burst",new Color(.42f,.14f,.66f),1.2f,1.6f,4,-.1f);
        stars=Puffs("Stars",new Color(1.6f,1.3f,.4f),.8f,.3f,5,-.2f,"LibStar");
        data=Puffs("Data",new Color(.5f,1.4f,1.8f),.7f,.22f,10,.0f,"LibStar");
        spray=Puffs("Spray",new Color(.8f,1.7f,2f),.38f,.13f,5,.7f);
        embers=Puffs("Embers",new Color(2f,.7f,.25f),2.6f,.22f,5,-.12f);
        confetti=Puffs("Confetti",new Color(.9f,.9f,1),4.5f,.25f,10,.3f);
        // 貼到鏡頭前的星星不能蓋住路
        foreach(var p in new[]{sparks,shards,smoke,stars,data,spray,embers,confetti}) p.GetComponent<ParticleSystemRenderer>().maxParticleSize=p==smoke?.16f:.035f;
        foreach(var p in new[]{embers,confetti,shards}) { var m=p.main; m.maxParticles=900; }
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

    // ---------------------------------------------------------------- the pools
    /// 把一個零件的所有網格併成一個，原點不變。
    (Mesh,Material[]) Merge(string name)
    {
        if(merged.TryGetValue(name,out var got)) return got;
        var t=Copy(name,transform);
        t.localPosition=Vector3.zero;
        var by=new Dictionary<Material,List<CombineInstance>>();
        foreach(var f in t.GetComponentsInChildren<MeshFilter>(true))
        {
            var mats=f.GetComponent<Renderer>().sharedMaterials;
            for(int i=0;i<f.sharedMesh.subMeshCount;i++)
            {
                if(f.sharedMesh.GetIndexCount(i)==0) continue;
                if(!by.TryGetValue(mats[i],out var l)) by[mats[i]]=l=new List<CombineInstance>();
                l.Add(new CombineInstance{mesh=f.sharedMesh,subMeshIndex=i,transform=transform.worldToLocalMatrix*f.transform.localToWorldMatrix});
            }
        }
        var parts=new List<CombineInstance>(); var list=new List<Material>();
        foreach(var (m,l) in by) { var one=new Mesh(); one.CombineMeshes(l.ToArray(),true,true); parts.Add(new CombineInstance{mesh=one}); list.Add(m); }
        var all=Keep(new Mesh{name=name});
        all.CombineMeshes(parts.ToArray(),false,false);
        foreach(var p in parts) DestroyImmediate(p.mesh);
        DestroyImmediate(t.gameObject);
        return merged[name]=(all,list.ToArray());
    }

    /// 可以沿軌道彎曲的一段。
    Unit Flexible(string name,Material all=null)
    {
        var (mesh,mats)=Merge(name);
        var u=new Unit{strip=new Strip(mesh)};
        Keep(u.strip.mesh);
        var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        g.transform.SetParent(transform,false);
        g.GetComponent<MeshFilter>().sharedMesh=u.strip.mesh;
        var r=g.GetComponent<MeshRenderer>();
        if(all) { var m=new Material[mats.Length]; System.Array.Fill(m,all); r.sharedMaterials=m; } else r.sharedMaterials=mats;
        r.shadowCastingMode=ShadowCastingMode.Off;
        u.t=g.transform;
        return u;
    }

    Unit Rent(string pool)
    {
        if(!pools.TryGetValue(pool,out var s)) pools[pool]=s=new Stack<Unit>();
        var u=s.Count>0?s.Pop():Make(pool);
        u.pool=pool; u.age=0; u.spin=null; u.busy=true;
        u.t.localScale=Vector3.one;
        u.t.gameObject.SetActive(true);
        return u;
    }

    /// 進關時就把整路同時會用到的數量備好，路上不用臨時生出來。
    void Stock()
    {
        var most=new Dictionary<string,int>{{"Crates",8},{"Mover",4},{"Firewall",7},{"Gate",7},{"Pane",7},{"Hoop",5},{"Bit",44},{"Fist",6},{"Shock",6},{"PadMain",3},{"PadSide",1},{"Keep",16},{"Spike",16},{"Rampart",14},{"Vortex",4}};
        foreach(var r in reels)
        {
            var edges=new Dictionary<string,List<(float s,int d)>>();
            foreach(var d in r.decos) { if(!edges.TryGetValue(d.pool,out var l)) edges[d.pool]=l=new List<(float,int)>(); l.Add((d.from,1)); l.Add((d.to,-1)); }
            foreach(var (pool,l) in edges)
            {
                l.Sort((a,b)=>a.s!=b.s?a.s.CompareTo(b.s):b.d.CompareTo(a.d));
                int now=0, top=0; foreach(var e in l) { now+=e.d; top=Mathf.Max(top,now); }
                most[pool]=(most.TryGetValue(pool,out var had)?had:0)+top;
            }
        }
        foreach(var (pool,n) in most)
        {
            var s=pools[pool]=new Stack<Unit>();
            for(int i=0;i<n;i++) { var u=Make(pool); u.pool=pool; u.t.gameObject.SetActive(false); s.Push(u); }
        }
    }

    void Return(Unit u)
    {
        if(u==null || !u.busy) return;
        u.busy=false;
        u.t.gameObject.SetActive(false);
        pools[u.pool].Push(u);
    }

    readonly Dictionary<Material,Material> lit=new();
    void Lit(Transform t,float emit)
    {
        foreach(var r in t.GetComponentsInChildren<Renderer>())
        {
            var s=r.sharedMaterials;
            for(int i=0;i<s.Length;i++)
            {
                if(s[i]==Paint("LibGlow") || s[i].shader!=Paint("LibGlow").shader) continue;
                if(!lit.TryGetValue(s[i],out var m)) { lit[s[i]]=m=Own(s[i]); m.SetFloat("_Emit",emit); }
                s[i]=m;
            }
            r.sharedMaterials=s;
        }
    }
    void Back(Transform t,Color c,Vector3 p,float size) { var h=Card("Back light",Square(1),Glow(7,c*.55f,soft),t).transform; h.localPosition=p; h.localScale=Vector3.one*size; }

    Transform Glowing(string name,Transform parent,Material m)
    {
        var t=Copy(name,parent);
        foreach(var r in t.GetComponentsInChildren<Renderer>()) { var a=new Material[r.sharedMaterials.Length]; System.Array.Fill(a,m); r.sharedMaterials=a; }
        Shadows(t,false);
        return t;
    }

    Unit Make(string pool)
    {
        var u=new Unit();
        switch(pool)
        {
            case "Rail": return Flexible("Rail");
            case "RailGlow": return Flexible("RailGlow",pulse);
            case "Spine": return Flexible("Spine");
            case "HexShell": return Flexible("HexShell");
            case "Crates": case "Mover":
                u.t=Group(pool,Vector3.zero);
                u.parts=new Transform[pool=="Mover"?5:3];
                for(int i=0;i<3;i++) u.parts[i]=Copy("Crate",u.t);
                foreach(var c in u.parts) if(c) Lit(c,.45f);
                Back(u.t,pool=="Mover"?new Color(1.1f,.12f,.5f):new Color(.62f,.16f,.95f),new(0,.45f,.55f),3.4f);
                if(pool=="Mover")
                {
                    u.parts[3]=Copy("Sled",u.t);
                    u.parts[4]=Card("Arrow",Sheet(new(-.7f,0,0),new(.7f,0,0),new(.7f,0,1),new(-.7f,0,1)),arrow,u.t).transform;
                }
                break;
            case "Gate": case "Pane":
                u.t=Group(pool,Vector3.zero);
                bool wide=pool=="Gate";
                Copy(wide?"Gate_Frame":"Pane_Frame",u.t);
                u.a=Own(gateBase);
                Glowing(wide?"Gate_Glow":"Pane_Glow",u.t,u.a);
                u.b=Glow(11,Cyan);
                float w=wide?4.1f:.98f, h=wide?4.45f:3.3f;
                u.parts=new[]{Card("Membrane",Sheet(new(-w,0,0),new(w,0,0),new(w,h,0),new(-w,h,0)),u.b,u.t).transform};
                if(!wide) u.b.SetTextureScale("_BaseMap",new Vector2(.26f,.8f));      // 窄的膜，六角格保持正的
                u.light=Lamp("Gate light",LightType.Point,new(0,2.3f,-.6f),Color.white,6,wide?10:5,u.t);
                break;
            case "Bit":
                u.t=Group("Bit",Vector3.zero);
                u.parts=new[]{Copy("Bit",u.t)};
                Shadows(u.t,false);
                Halo(u.t,new Color(.25f,.7f,1)).localScale=Vector3.one*.9f;
                break;
            case "HexRing":
                u.t=Group("Hex ring",Vector3.zero); Copy("HexRing",u.t); u.parts=new[]{Glowing("HexGlow",u.t,ringIdle)}; Shadows(u.t,false); break;
            case "Vortex":
                u.t=Group("Vortex",Vector3.zero); u.parts=new[]{Copy("Vortex",u.t),Glowing("VortexGlow",u.t,vortexGlow)}; Shadows(u.t,false); break;
            case "Hoop":
                u.t=Group("Hoop",Vector3.zero); u.parts=new[]{Copy("Hoop",u.t)}; Halo(u.t,new Color(.9f,.6f,.15f)).localScale=Vector3.one*2.6f; break;
            case "Fist":
                u.t=Group("Fist",Vector3.zero);
                u.parts=new[]{Copy("Foe_Fist",u.t),Card("Warning",Flat(3.4f),Glow(0,new Color(2.2f,.2f,.55f),soft),u.t).transform};
                break;
            case "Shock": u.t=Group("Shock",Vector3.zero); u.parts=new[]{Copy("Shock",u.t)}; break;
            case "PadMain": case "PadSide":
                u.t=Group("Launch pad",Vector3.zero);
                Copy("Pad_Base",u.t);
                Card("Chevrons",Sheet(new(-.9f,.10f,-.4f),new(.9f,.10f,-.4f),new(.9f,.10f,3.6f),new(-.9f,.10f,3.6f)),pool=="PadMain"?padMain:padSide,u.t);
                u.light=Lamp("Pad light",LightType.Point,new(0,1.2f,1.6f),pool=="PadMain"?Cyan:Orange,9,8,u.t);
                break;
            case "GapCap": u.t=Copy(pool,transform); break;
            case "Firewall":
                // 自己會亮，背後再墊一圈紅光，暗的街景前面也一眼看得到
                u.t=Group(pool,Vector3.zero);
                var wall=Copy("Firewall",u.t); Lit(wall,.55f);
                Back(u.t,new Color(1.0f,.16f,.10f),new(0,1.5f,.7f),5.4f);
                break;
            case "Fall":
                u.t=Card("Fall of light",Sheet(new(-1,0,0),new(1,0,0),new(1,1,0),new(-1,1,0)),Glow(12,Color.white),transform).transform; u.a=u.t.GetComponent<Renderer>().sharedMaterial; break;
            default: Scenery(u,pool); break;
        }
        return u;
    }

    // ---------------------------------------------------------------- streaming along the ride
    internal void Reset()
    {
        foreach(var r in reels)
        {
            foreach(var d in r.live) { Return(d.u); d.u=null; }
            r.live.Clear();
            foreach(var u in r.marks.Values) Return(u);
            r.marks.Clear();
            r.next=0;
        }
        for(int i=0;i<2;i++) reels[i].here=sim.Where(i);
        Stream();
    }

    void Lay(Reel r,Deco d) { r.decos.Add(d); }

    void Stream()
    {
        for(int k=0;k<2;k++)
        {
            var r=reels[k];
            r.here=sim.Where(k);
            float z=r.here;
            if(k==0) Extend(r);
            while(r.next<r.decos.Count && r.decos[r.next].from<=z)
            {
                var d=r.decos[r.next++];
                if(d.to<z) continue;
                var u=d.u=Rent(d.pool);
                if(d.bend)
                {
                    u.t.localRotation=Quaternion.identity;
                    u.t.localPosition=u.strip.Bend(r.path,d.s,d.scale.z,d.x,d.pool=="RailGlow");
                }
                else { u.t.localPosition=d.p; u.t.localRotation=d.q; u.t.localScale=d.scale; }
                if(d.pool=="HexRing") foreach(var q in u.parts[0].GetComponentsInChildren<Renderer>()) { var m=new Material[q.sharedMaterials.Length]; System.Array.Fill(m,d.tag<0?ringIdle:ringPhase[d.tag]); q.sharedMaterials=m; }
                if(d.pool=="Fall") u.a.SetColor("_Color",d.tag==0?new Color(.35f,1.8f,1.1f):d.tag==1?new Color(.4f,1.4f,2f):new Color(2f,1.1f,.4f));
                r.live.Add(d);
            }
            for(int i=r.live.Count-1;i>=0;i--) if(r.live[i].to<z) { Return(r.live[i].u); r.live[i].u=null; r.live.RemoveAt(i); }
            foreach(var m in r.track.marks)
            {
                if(m.z>z+Ahead-20) break;
                if(m.z<z-Behind || r.marks.ContainsKey(m) || m.done && !m.hit) continue;
                string pool=m.kind switch { Thing.Crate=>"Crates", Thing.Wall=>"Firewall", Thing.Gate=>"Gate", Thing.Pane=>"Pane", Thing.Hoop=>"Hoop", Thing.Bit=>"Bit", Thing.Mover=>"Mover", Thing.Slam=>"Fist", Thing.Shock=>"Shock", Thing.Pad=>m.to==1?"PadSide":"PadMain", _=>null };
                if(pool==null) continue;
                if(m.kind==Thing.Pad && m.lane==9) { for(int l=-1;l<=1;l++) { var spot=r.path.Eval(m.z); Lay(r,new Deco{pool=pool,s=m.z,from=z-1,to=m.z+Behind,p=spot.On(l*C.Lane,0),q=spot.Turn()}); } r.marks[m]=null; Resort(r); continue; }
                var u=Rent(pool);
                r.marks[m]=u;
                Place(r,m,u);
            }
            gone.Clear();
            foreach(var (m,u) in r.marks) if(m.z<z-Behind || !r.track.marks.Contains(m)) gone.Add(m);
            foreach(var m in gone) { Return(r.marks[m]); r.marks.Remove(m); }
        }
    }
    readonly List<Mark> gone=new();

    /// 還沒出現的部分重新排好。已經出現過的不動。
    void Resort(Reel r) { r.decos.Sort(r.next,r.decos.Count-r.next,Order.One); }
    sealed class Order : IComparer<Deco> { internal static readonly Order One=new(); public int Compare(Deco a,Deco b) => a.from.CompareTo(b.from); }

    static readonly Vector3[] stack={new(-.72f,0,0),Vector3.zero,new(.72f,0,0)};
    void Place(Reel r,Mark m,Unit u)
    {
        var spot=r.path.Eval(m.z);
        u.t.localPosition=spot.On(m.lane*C.Lane,m.kind is Thing.Hoop or Thing.Bit?m.h:0);
        u.t.localRotation=spot.Turn();
        var rnd=new System.Random((int)(m.z*10)+m.lane);
        if(m.kind is Thing.Crate or Thing.Mover)
        {
            for(int i=0;i<3;i++)
            {
                var p=u.parts[i];
                p.localPosition=stack[i]+new Vector3(0,m.kind==Thing.Mover?.08f:0,(float)rnd.NextDouble()*.12f-.06f);
                p.localRotation=Quaternion.Euler(0,(float)rnd.NextDouble()*16-8,0);
                p.gameObject.SetActive(true);
            }
        }
        if(m.kind==Thing.Mover)
        {
            u.parts[3].gameObject.SetActive(true);
            u.parts[4].gameObject.SetActive(true);
        }
        if(m.kind is Thing.Gate or Thing.Pane)
        {
            var c=Phase(m.color);
            if(m.kind==Thing.Gate) u.t.localPosition=spot.p.U();
            u.b.SetColor("_Color",c*.9f);
            u.a.SetColor("_Tint",c*.8f);
            u.light.color=c;
            u.parts[0].gameObject.SetActive(true);
            u.parts[0].localScale=Vector3.one;
        }
        if(m.kind is Thing.Slam or Thing.Shock) u.t.localScale=Vector3.one;
        Animate(r,m,u,0);
    }

    internal Unit Shown(Mark m) => reels[m.route].marks.TryGetValue(m,out var u)?u:null;

    /// 撞到的東西四散。
    internal void Smash(Mark m,float speed)
    {
        var u=Shown(m); if(u==null) return;
        u.age=0; m.hit=true;
        var rnd=new System.Random((int)(m.z*7));
        float R(float a,float b) => a+(float)rnd.NextDouble()*(b-a);
        var at=u.t.TransformPoint(Vector3.up*.6f);
        if(m.kind is Thing.Crate or Thing.Mover)
        {
            u.spin=new Vector3[6];
            for(int i=0;i<3;i++) { u.spin[i]=new Vector3(R(-3,3)+(i-1)*3,R(5,9),speed*R(.35f,.6f)); u.spin[i+3]=new Vector3(R(-600,600),R(-600,600),R(-600,600)); }
            if(m.kind==Thing.Mover) { u.parts[3].gameObject.SetActive(false); u.parts[4].gameObject.SetActive(false); }
            Burst(shards,at,24); Burst(smoke,at,8);
        }
        else if(m.kind is Thing.Wall or Thing.Slam) { Burst(sparks,at+Vector3.up*.8f,30); Burst(shards,at+Vector3.up,20); Burst(smoke,at,10); }
        else if(m.kind==Thing.Shock) Burst(shards,at,24);
        else if(m.kind is Thing.Gate or Thing.Pane) { Burst(shards,at+Vector3.up*1.6f,50); u.parts[0].gameObject.SetActive(false); }
    }

    /// 穿過同色閘門時，膜面像水波一樣盪開。
    internal void Pass(Mark m)
    {
        var u=Shown(m); if(u==null) return;
        u.age=0;
        Burst(data,u.t.TransformPoint(Vector3.up*2),60);
    }

    internal void Collect(Mark m)
    {
        var u=Shown(m); if(u==null) return;
        u.age=0;
        Burst(m.kind==Thing.Hoop?stars:data,u.t.position,m.kind==Thing.Hoop?40:8);
        if(m.kind==Thing.Bit) u.t.gameObject.SetActive(false);
    }

    // ---------------------------------------------------------------- every frame
    /// bear 是小熊的位置，up 是小熊頭頂的方向，ahead 是前進方向。
    internal void Tick(float dt,Vector3 bear,Vector3 up,Vector3 ahead)
    {
        age+=dt;
        Stream();
        cleanNow=Mathf.MoveTowards(cleanNow,clean,dt*.45f);
        float k=Mathf.SmoothStep(0,1,cleanNow);
        Weather(dt,k);
        domeRoot.position=view.transform.position;
        kick=Mathf.MoveTowards(kick,0,dt*1.8f);
        pulse.SetColor("_Color",Color.Lerp(mood.rail,new Color(1.2f,1.5f,1.4f),k)*(1+.5f*kick));
        vortexGlow.SetColor("_Tint",Color.Lerp(mood.b,new Color(.8f,.95f,1),k));
        var side=Vector3.Cross(up,ahead);
        key.transform.localPosition=bear-side*3.2f+up*9.5f-ahead*5.5f;
        key.transform.localRotation=Quaternion.LookRotation(bear+up*.4f+ahead*5-key.transform.localPosition,up);
        key.intensity=Mathf.Lerp(mood.key,300,k);
        float d=Mathf.SmoothStep(0,1,door);
        doorL.localPosition=new(-4.3f*d,0,C.DoorZ); doorR.localPosition=new(4.3f*d,0,C.DoorZ);
        foreach(var r in reels)
        {
            foreach(var x in r.live) if(x.pool=="Vortex") x.u.t.localRotation=x.q*Quaternion.Euler(0,0,age*(x.tag==0?24:-30));
            foreach(var (m,u) in r.marks) if(u!=null) Animate(r,m,u,dt);
        }
        City(dt);
        if(aberration) aberration.intensity.value=.04f+.5f*kick;
        if(lens) lens.intensity.value=-.02f-.20f*kick;
    }

    void Animate(Reel r,Mark m,Unit u,float dt)
    {
        float t=age, away=m.z-r.here, v=r==reels[1]?C.ExpressSpeed:C.Speed(m.z-1);
        if(m.hit) u.age+=dt;
        switch(m.kind)
        {
            case Thing.Bit:
                u.parts[0].localRotation=Quaternion.Euler(0,t*160+m.z*20,0);
                u.parts[0].localPosition=Vector3.up*.08f*Mathf.Sin(t*3+m.z);
                break;
            case Thing.Hoop:
                u.parts[0].localRotation=Quaternion.Euler(0,0,t*40);
                if(m.hit) { u.t.localScale=Vector3.one*(1+u.age*2.5f); if(u.age>.35f) u.t.gameObject.SetActive(false); }
                break;
            case Thing.Mover:
                if(u.spin==null)
                {
                    var spot=r.path.Eval(m.z);
                    if(away<1.9f*v && u.age==0 && away>0) { u.age=.001f; Moved?.Invoke(m); }
                    float x=m.X(Mathf.Max(0,away),v), lean=(m.to-m.lane)*Mathf.Clamp01(1-Mathf.Abs((away/v-1.5f)/.45f));
                    u.t.localPosition=spot.On(x,.05f+.04f*Mathf.Sin(t*6+m.z));
                    u.t.localRotation=spot.Turn()*Quaternion.Euler(0,0,-9*lean);
                    // 箭頭鋪在還沒滑過的那一段
                    float left=m.to*C.Lane-x;
                    var a=u.parts[4];
                    a.gameObject.SetActive(Mathf.Abs(left)>.3f);
                    a.localRotation=Quaternion.Euler(0,left>0?90:-90,0); a.localPosition=new(Mathf.Sign(left)*1.2f,.16f,0); a.localScale=new Vector3(1,1,Mathf.Max(.1f,Mathf.Abs(left)));
                    break;
                }
                goto case Thing.Crate;
            case Thing.Crate:
                if(u.spin==null) break;
                for(int i=0;i<3;i++)
                {
                    u.spin[i]+=Vector3.down*22*dt;
                    u.parts[i].localPosition+=u.spin[i]*dt;
                    u.parts[i].localRotation*=Quaternion.Euler(u.spin[i+3]*dt);
                }
                if(u.age>1.6f) u.t.gameObject.SetActive(false);
                break;
            case Thing.Wall:
                if(!m.hit) break;
                float f=Mathf.Clamp01(u.age*2.2f), sink=Mathf.Max(0,u.age-.4f);
                var at=r.path.Eval(m.z);
                u.t.localRotation=at.Turn()*Quaternion.Euler(95*f*f,0,0);
                u.t.localPosition=at.On(m.lane*C.Lane,-10*sink*sink)+at.fwd.U()*.6f*f;
                if(u.age>1.4f) u.t.gameObject.SetActive(false);
                break;
            case Thing.Slam:
            {
                // 影子先出現，拳頭在 1.25 秒前開始落下，1 秒前就砸在地上
                float s=away/v, fall=Mathf.Clamp01((1.25f-s)/.22f), show=Mathf.Clamp01((2.6f-s)*2.5f), shudder=s>.98f&&s<1.05f?.12f*Mathf.Sin(t*80):0;
                u.parts[0].localPosition=new(shudder,.98f+10*(1-fall*fall)+(m.hit?u.age*9:0),0);
                u.parts[0].localScale=Vector3.one*(.9f*show+.001f);
                u.parts[0].localRotation=Quaternion.Euler(0,0,(1-fall)*6*Mathf.Sin(t*9));
                u.parts[1].localPosition=Vector3.up*.12f;
                u.parts[1].localScale=Vector3.one*show*(fall<1?.75f+.25f*Mathf.Sin(t*22):1.2f);
                if(fall>=1 && u.spin==null) { u.spin=stack; if(s>.6f) { Burst(shards,u.t.TransformPoint(Vector3.up*.3f),22); Burst(smoke,u.t.position,6); Slammed?.Invoke(m); } }
                break;
            }
            case Thing.Shock:
            {
                float s=away/v, rise=Mathf.Clamp01((1.75f-s)/.3f);
                u.t.gameObject.SetActive(rise>0 && !(m.hit&&u.age>.3f));
                u.parts[0].localScale=new Vector3(1,rise*(1+.14f*Mathf.Sin(t*17+m.lane*1.8f)),1);
                if(rise>0 && u.spin==null) { u.spin=stack; if(m.lane==0) Shocked?.Invoke(m); }
                break;
            }
            case Thing.Gate: case Thing.Pane:
                var c=Phase(m.color);
                float wob=m.hit?Mathf.Exp(-u.age*3):0;
                u.parts[0].localScale=new Vector3(1+.06f*wob*Mathf.Sin(u.age*40),1+.04f*wob*Mathf.Cos(u.age*37),1);
                u.b.SetColor("_Color",c*(.9f+.25f*Mathf.Sin(t*6+m.z)+2.5f*wob));
                u.light.intensity=away<90?6+18*wob:0;
                break;
        }
    }
    internal System.Action<Mark> Slammed, Shocked, Moved;
    /// 主線上走到哪裡，在捷徑上時照比例換算。
    internal float Here => reels[0].here;
}
}
