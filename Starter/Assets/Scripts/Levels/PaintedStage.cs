using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// 手繪風關卡共用的舞台：載入 Blender 模型、套用材質、取出可動零件與建立光效。
internal class PaintedStage : MonoBehaviour
{
    readonly Dictionary<string,Material> paints=new();
    readonly List<Object> owned=new();
    protected Texture2D soft;

    /// 關卡放在世界的哪裡。OpenGL ES 沒有反轉的深度：離原點越遠，座標的捨入誤差會被「距離÷近裁面」放大，
    /// 貼在牆上的字和紙就會破洞。那種裝置改放在校園正下方四百公尺（看得到的距離要小於三百公尺才能用）。
    internal static Vector3 Anchor(Vector3 pc) => SystemInfo.usesReversedZBuffer?pc:new Vector3(0,-400,0);

    protected T Keep<T>(T item) where T:Object { owned.Add(item); return item; }

    /// 模型與關卡座標一致：x 向右、y 向上、z 向前。
    internal virtual Transform Load(string resource)
    {
        if(!soft) soft=Resources.Load<Texture2D>("LibSoft");
        var t=Instantiate(Resources.Load<GameObject>(resource),transform).transform;
        t.localPosition=Vector3.zero;
        t.localRotation=Quaternion.Euler(0,180,0)*t.localRotation;
        foreach(var r in t.GetComponentsInChildren<Renderer>())
        {
            var m=r.sharedMaterials;
            for(int i=0;i<m.Length;i++) m[i]=Paint(m[i].name);
            r.sharedMaterials=m;
            r.shadowCastingMode=ShadowCastingMode.TwoSided;
        }
        return t;
    }

    internal Material Glow(float mode,Color color,Texture mask=null)
    {
        var m=Keep(new Material(Resources.Load<Shader>("LibraryGlow")));
        m.SetFloat("_Mode",mode);
        m.SetColor("_Color",color);
        if(mask) m.SetTexture("_BaseMap",mask);
        return m;
    }

    internal Material Own(Material m) => Keep(new Material(m));

    internal Material Paint(string name)
    {
        if(paints.TryGetValue(name,out var m)) return m;
        m=Keep(new Material(Resources.Load<Shader>("LibrarySurface")));
        var map=Resources.Load<Texture2D>(name=="LibStopLit"?"LibStopPrint":name);
        if(map) m.SetTexture("_BaseMap",map);
        (float spec,float gloss,float metal,float emit)=name switch
        {
            "LibBrass" => (1.5f,38,1,0),
            "LibFloor" => (.34f,46,0,0),
            "LibCourt" => (.45f,60,0,0),
            "LibWood" => (.20f,22,0,0),
            "LibBooks" => (.22f,26,0,0),
            "LibShiny" => (1.1f,90,0,0),
            "LibFootball" => (.5f,40,0,0),
            "LibBasket" => (.12f,14,0,0),
            "LibGlow" => (0,20,0,1.5f),
            "LibCloth" => (.05f,8,0,0),
            "LibGlobe" => (.40f,44,0,0),
            "LibPortrait" => (.25f,30,0,.03f),
            "LibFiberGlass" => (.9f,70,0,.05f),
            "LibServer" => (.35f,40,0,.9f),
            "LibHexPanel" => (.40f,40,0,.22f),
            "LibCable" => (.35f,22,0,0),
            "LibDataFloor" => (.45f,50,0,.04f),
            "LibMarble" => (.55f,70,0,0),
            "LibSky" => (0,20,0,1.25f),
            "LibCup" => (.55f,60,0,.04f),
            "LibAccess" => (.45f,50,0,.04f),
            "LibSticker" => (.30f,40,0,.06f),
            "LibNotice" => (.06f,14,0,.05f),
            "LibPrint" => (.10f,18,0,.02f),
            "LibBanner" => (.10f,12,0,0),
            "LibNightSky" => (0,20,0,1.0f),
            "LibDawnSky" => (0,20,0,1.15f),
            "LibMoveSky" => (0,20,0,.75f),
            "LibVinyl" => (.30f,40,0,0),
            "LibDormPoster" => (.12f,20,0,.03f),
            "LibStopPrint" => (.12f,20,0,.06f),
            "LibStopLit" => (.10f,24,0,.80f),   // 同一張印刷，換成有燈的燈箱
            "LibStopRoad" => (.55f,26,0,0),
            "LibStopSky" => (0,20,0,.90f),
            "LibStopDorm" => (0,20,0,.55f),
            "LibGatePlaza" => (.30f,30,0,0),
            "LibBeastPaper" => (.05f,16,0,.03f),
            "LibBeastFace" => (.07f,18,0,.04f),
            _ => (.07f,14,0,0f)
        };
        m.SetFloat("_Spec",spec);
        m.SetFloat("_Gloss",gloss);
        m.SetFloat("_Metal",metal);
        m.SetFloat("_Emit",emit);
        m.SetFloat("_Rim",metal>0?.22f:.6f);
        return paints[name]=m;
    }

    /// 把某個零件換成自己的材質，之後可單獨改色或發光。
    internal Material Skin(Transform t,string name)
    {
        var mine=Own(Paint(name));
        foreach(var r in t.GetComponentsInChildren<Renderer>(true))
        {
            var m=r.sharedMaterials;
            for(int i=0;i<m.Length;i++) if(m[i]==Paint(name)) m[i]=mine;
            r.sharedMaterials=m;
        }
        return mine;
    }

    internal Transform Group(string name,Vector3 p,Transform parent=null)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent?parent:transform,false);
        t.localPosition=p;
        return t;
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

    /// 複製零件，原件留作樣板。
    internal Transform Copy(string name,Transform parent)
    {
        var source=Find(name);
        var part=Instantiate(source.gameObject);
        part.name=name+" copy";
        var t=part.transform;
        t.rotation=source.rotation;
        t.localScale=source.lossyScale;
        part.SetActive(true);
        var pivot=new GameObject(name+" pivot").transform;
        t.SetParent(pivot,true);
        t.localPosition=Vector3.zero;
        pivot.SetParent(parent?parent:transform,false);
        return pivot;
    }

    internal Transform Find(string name)
    {
        foreach(var t in GetComponentsInChildren<Transform>(true)) if(t.name==name) return t;
        throw new MissingReferenceException("Stage model has no part named "+name);
    }

    internal void Hide(params string[] names) { foreach(var n in names) Find(n).gameObject.SetActive(false); }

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

    internal Mesh Sheet(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
    {
        var m=Keep(new Mesh{name="Sheet",vertices=new[]{a,b,c,d},uv=new[]{new Vector2(0,0),new(1,0),new(1,1),new(0,1)},
            colors=new[]{Color.white,Color.white,Color.white,Color.white},triangles=new[]{0,1,2,0,2,3}});
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    internal Mesh Square(float size) => Sheet(new(-size/2,-size/2,0),new(size/2,-size/2,0),new(size/2,size/2,0),new(-size/2,size/2,0));
    internal Mesh Flat(float size) => Sheet(new(-size/2,0,-size/2),new(size/2,0,-size/2),new(size/2,0,size/2),new(-size/2,0,size/2));
    internal Transform Halo(Transform parent,Color color) => Card("Aura",Square(1),Glow(7,color,soft),parent).transform;

    internal Camera View(string name,float fov,float far,string grade,Transform parent=null)
    {
        var c=new GameObject(name).AddComponent<Camera>();
        c.transform.SetParent(parent?parent:transform,false);
        c.nearClipPlane=.05f;
        c.farClipPlane=far;
        c.fieldOfView=fov;
        c.clearFlags=CameraClearFlags.SolidColor;
        c.backgroundColor=Color.black;
        var data=c.gameObject.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing=true;
        data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var v=new GameObject("Grade").AddComponent<Volume>();
        v.transform.SetParent(transform,false);
        v.priority=100;
        v.sharedProfile=Resources.Load<VolumeProfile>(grade);
        return c;
    }

    /// 每關自己決定環境色與陽光，不改校園的 RenderSettings。sun.a 是陰影濃度。
    internal static void Air(Color sky,Color ground,Color fog,float density,Color sun,float shadow)
    {
        Shader.SetGlobalVector("_LibSky",sky);
        Shader.SetGlobalVector("_LibGround",ground);
        Shader.SetGlobalVector("_LibFog",new Vector4(fog.r,fog.g,fog.b,density));
        Shader.SetGlobalVector("_LibSun",new Vector4(sun.r,sun.g,sun.b,shadow));
    }

    internal ParticleSystem Puffs(string name,Color color,float life,float size,float speed,float gravity,string mask="LibSoft")
    {
        var p=new GameObject(name).AddComponent<ParticleSystem>();
        p.transform.SetParent(transform,false);
        p.Stop();
        var m=p.main;
        m.loop=false; m.playOnAwake=false; m.maxParticles=400;
        m.startLifetime=new ParticleSystem.MinMaxCurve(life*.5f,life);
        m.startSize=new ParticleSystem.MinMaxCurve(size*.4f,size);
        m.startSpeed=new ParticleSystem.MinMaxCurve(speed*.3f,speed);
        m.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f);
        m.gravityModifier=gravity;
        m.simulationSpace=ParticleSystemSimulationSpace.World;
        var e=p.emission; e.enabled=false;
        var s=p.shape; s.shapeType=ParticleSystemShapeType.Sphere; s.radius=.1f;
        var c=p.colorOverLifetime; c.enabled=true;
        var g=new Gradient();
        g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.8f,.4f),new GradientAlphaKey(0,1)});
        c.color=g;
        var r=p.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial=Glow(0,color,Resources.Load<Texture2D>(mask));
        r.shadowCastingMode=ShadowCastingMode.Off;
        return p;
    }

    internal static void Burst(ParticleSystem p,Vector3 world,int count) { p.transform.position=world; p.Emit(MingChuan.CampusCore.Fidelity.Some(count)); }

    protected virtual void OnDestroy() { foreach(var o in owned) Destroy(o); }
}
