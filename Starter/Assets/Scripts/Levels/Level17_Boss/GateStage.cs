using System;
using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;

namespace MingChuan.Level17_FinalBoss
{
/// 正門廣場。同一個地方走過一整夜：暴風雨前的黃綠天、關燈後的墨色濃霧、天亮前的青紅、最後的金色日出。
internal sealed class GateStage : PaintedStage
{
    /// 一種天色。階段之間逐項內插。
    struct Sky { internal Color top, mid, low, swirl, sunGlow, sky, ground, fog, sunlight; internal float spin, stars, cloud, sun, density, shadow, windows; }
    static Color C(float r,float g,float b) => new(r,g,b);
    static readonly Sky[] Skies={
        // 傍晚：山雨欲來的黃綠
        new(){top=C(.16f,.24f,.20f),mid=C(.46f,.52f,.28f),low=C(.98f,.80f,.36f),swirl=C(.38f,.20f,.52f),sunGlow=C(1.5f,1.0f,.30f),sun=.10f,spin=.86f,stars=0,cloud=.9f,sky=C(.29f,.36f,.33f),ground=C(.22f,.19f,.17f),fog=C(.36f,.38f,.27f),density=.0038f,sunlight=C(1.42f,1.10f,.62f),shadow=.88f,windows=.20f},
        // 23:59：熄燈，只剩墨色與紫霧
        new(){top=C(.02f,.035f,.05f),mid=C(.035f,.07f,.085f),low=C(.07f,.12f,.125f),swirl=C(.11f,.055f,.16f),sunGlow=C(0,0,0),sun=-.6f,spin=.7f,stars=.35f,cloud=.5f,sky=C(.085f,.125f,.145f),ground=C(.035f,.05f,.06f),fog=C(.035f,.055f,.066f),density=.017f,sunlight=C(.10f,.15f,.17f),shadow=.6f,windows=.05f},
        // 天亮前：青藍裡燒出一道紅
        new(){top=C(.05f,.13f,.24f),mid=C(.22f,.30f,.44f),low=C(1.0f,.42f,.36f),swirl=C(.52f,.13f,.40f),sunGlow=C(2.0f,.55f,.35f),sun=-.02f,spin=1f,stars=.7f,cloud=.8f,sky=C(.25f,.33f,.44f),ground=C(.20f,.14f,.18f),fog=C(.36f,.25f,.33f),density=.0075f,sunlight=C(1.10f,.72f,.70f),shadow=.8f,windows=.22f},
        // 日出
        new(){top=C(.13f,.36f,.70f),mid=C(.62f,.66f,.72f),low=C(1.0f,.62f,.24f),swirl=C(.9f,.8f,.6f),sunGlow=C(3.2f,1.9f,.62f),sun=.37f,spin=0,stars=0,cloud=.75f,sky=C(.36f,.40f,.50f),ground=C(.32f,.23f,.15f),fog=C(.95f,.66f,.36f),density=.0030f,sunlight=C(1.60f,1.12f,.58f),shadow=.84f,windows=.15f}};
    Sky now; int skyGoal; float skySpeed=1; Material dome;

    internal Camera view; internal ParticleSystem sparks, dust, puff, stars, scraps, confetti, embers, birds;
    internal readonly Searchlight[] lamps=new Searchlight[2];
    readonly List<(Transform t,V at,float seed,V size)> mist=new(); Material mistMat; internal float mistGoal; float mistNow;
    readonly Material[] letters=new Material[5]; readonly float[] lit=new float[5]; internal int lettersOn; Transform hour, minute; internal float clock=17; float clockNow=17;
    internal Material windows, posts; Transform wallLight; float age, flash; internal float dawn;
    readonly List<Light> shine=new(); readonly List<Material> loose=new();

    internal T Mine<T>(T item) where T:UnityEngine.Object => Keep(item);
    internal Material Show(int mode,Color color,string picture=null,int offset=0,int queue=3000)
    {
        var m=Keep(new Material(Resources.Load<Shader>("LibraryShowdown"))); m.SetFloat("_Mode",mode); m.SetColor("_Color",color); m.SetFloat("_Offset",offset); m.renderQueue=queue;
        if(picture!=null) m.SetTexture("_BaseMap",Resources.Load<Texture2D>(picture));
        return m;
    }

    /// 載入模型並依 FBX 裡的材質名稱上色，可以替某些零件換自己的材質。
    internal Transform Bring(string resource,Func<string,string,Material> own=null)
    {
        if(!soft) soft=Resources.Load<Texture2D>("LibSoft");
        var t=Instantiate(Resources.Load<GameObject>(resource),transform).transform; t.localPosition=V.zero; t.localRotation=Q.Euler(0,180,0)*t.localRotation;
        foreach(var r in t.GetComponentsInChildren<Renderer>())
        {
            var m=r.sharedMaterials; for(int i=0;i<m.Length;i++) m[i]=own?.Invoke(r.name,m[i].name) ?? Paint(m[i].name);
            r.sharedMaterials=m; r.shadowCastingMode=ShadowCastingMode.TwoSided;
        }
        return t;
    }

    readonly Dictionary<string,Material> far=new();
    /// 遠處的大樓壓暗一點、偏冷，巨獸才跳得出來。
    Material Far(string name) { if(far.TryGetValue(name,out var m)) return m; m=Own(Paint(name)); m.SetColor("_Tint",new Color(.66f,.66f,.80f)); return far[name]=m; }

    internal void Build()
    {
        windows=Own(Paint("LibGlow"));
        dome=Keep(new Material(Resources.Load<Shader>("LibraryStormSky")));
        Bring("Gate",(part,name)=>part=="Dome"?dome:part=="Campus"?name=="LibGlow"?windows:Far(name):null);
        foreach(var n in new[]{"Dome","Hills","Plaza","Yard","Campus"}) Shadows(Find(n),false);
        Find("Yard").GetComponent<Renderer>().receiveShadows=true;
        posts=Skin(Find("Lights"),"LibGlow"); Skin(Find("Wall"),"LibGlow"); { var b=Skin(Find("Booth"),"LibGlow"); b.SetFloat("_Emit",.22f); b.SetColor("_Tint",new Color(.92f,.80f,.62f)); }
        hour=Take("Clock_Hour"); minute=Take("Clock_Minute");
        Bring("BeastProps"); 
        for(int i=0;i<2;i++) { lamps[i]=new GameObject("Searchlight").AddComponent<Searchlight>(); lamps[i].transform.SetParent(transform,false); lamps[i].Build(this,i); }
        Name(); Mist();
        view=View("Gate camera",50,420,"GateGrade"); view.nearClipPlane=SystemInfo.usesReversedZBuffer?.12f:.3f;      // OpenGL ES 的深度精度差
        sparks=Bits("Sparks",11,new Color(2.2f,1.4f,.4f),.5f,.55f,11,.9f); dust=Bits("Dust",3,new Color(.62f,.58f,.50f,.55f),1.1f,3.0f,3.2f,-.03f); puff=Bits("Puff",3,new Color(.44f,.22f,.62f,.75f),1.2f,3.4f,4.2f,-.04f); embers=Bits("Embers",11,new Color(1.7f,.35f,1.9f),1.6f,.42f,2.2f,-.15f);
        stars=Bits("Stars",0,new Color(1.5f,1.15f,.35f,1),.7f,.75f,8,.9f,"LibStar");
        scraps=Papers("Scraps",new[]{"Scrap0","Scrap1","Scrap2","Scrap3"},1.0f,2.6f,9,.75f); confetti=Papers("Confetti",new[]{"Plane","Plane","Plane","Plane"},.75f,5.5f,12,.22f); birds=Papers("Birds",new[]{"Scrap0","Scrap2","Scrap1","Scrap3"},1.1f,7,15,.05f);
        Hide("RedPen","GoldBall","PaperBall","Stamp","Pencil","Plane","BigPlane","Decoy","Scrap0","Scrap1","Scrap2","Scrap3","Lamp_Base","Lamp_Yoke","Lamp_Head","Lamp_Lens");
        now=Skies[0]; Apply();
    }

    ParticleSystem Bits(string name,int mode,Color color,float life,float size,float speed,float gravity,string picture="LibSoft")
    {
        var p=Puffs(name,Color.white,life,size,speed,gravity); var r=p.GetComponent<ParticleSystemRenderer>();
        // 粒子的板子已經面向鏡頭，柔光用貼圖的亮度當透明度
        r.sharedMaterial=mode==0?Show(0,color,picture):Show(6,color,mode==3?"LibBossFog":"LibSoft"); if(mode==11) r.sharedMaterial.SetFloat("_Glow",1); r.sharedMaterial.renderQueue=3005;
        var m=p.main; m.maxParticles=500; return p;
    }
    ParticleSystem Papers(string name,string[] parts,float size,float life,float speed,float gravity)
    {
        var p=Puffs(name,Color.white,life,size,speed,gravity); var m=p.main; m.maxParticles=700; m.startSize=new ParticleSystem.MinMaxCurve(size*.6f,size*1.25f); m.startRotation3D=true; foreach(int k in new[]{0,1,2}) { var c=new ParticleSystem.MinMaxCurve(0,6.28f); if(k==0) m.startRotationX=c; else if(k==1) m.startRotationY=c; else m.startRotationZ=c; }
        var o=p.rotationOverLifetime; o.enabled=true; o.separateAxes=true; o.x=o.y=o.z=new ParticleSystem.MinMaxCurve(-3.5f,3.5f); var cl=p.colorOverLifetime; cl.enabled=false; var sz=p.sizeOverLifetime; sz.enabled=true; sz.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,1),new Keyframe(.8f,1),new Keyframe(1,0))); var lim=p.limitVelocityOverLifetime; lim.enabled=true; lim.limit=2.6f; lim.dampen=.06f;
        var r=p.GetComponent<ParticleSystemRenderer>(); r.renderMode=ParticleSystemRenderMode.Mesh; var list=new Mesh[parts.Length]; for(int i=0;i<parts.Length;i++) list[i]=parts[i]=="Plane"?Dart(i):Leaf(parts[i][^1]-'0'); r.SetMeshes(list); r.enableGPUInstancing=false; r.alignment=ParticleSystemRenderSpace.World;
        r.sharedMaterial=Show(parts[0]=="Plane"?13:12,Color.white,parts[0]=="Plane"?null:"LibBeastPaper",0,2950); loose.Add(r.sharedMaterial); r.shadowCastingMode=ShadowCastingMode.Off; return p;
    }

    // 匯入的網格不可讀，粒子不能用，所以這兩個小網格自己做。
    Mesh Leaf(int k)
    {
        int cell=new[]{0,2,5,13}[k]; float u=cell%4*.25f+.006f, w=1-(cell/4+1)*.25f+.006f; var v=new V[8]; var uv=new Vector2[8]; var t=new List<int>();
        for(int i=0;i<8;i++) { float x=i%2, y=i/2/3f; v[i]=new V((x-.5f)*.7f,(y-.5f)*.9f,.22f*y*y); uv[i]=new(u+.238f*x,w+.238f*y); if(i<6 && i%2==0) t.AddRange(new[]{i,i+2,i+1,i+1,i+2,i+3}); }
        var m=Keep(new Mesh{name="Leaf",vertices=v,uv=uv,triangles=t.ToArray()}); m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }
    Mesh Dart(int hue)
    {
        V n=new(0,0,.8f), l=new(-.6f,.14f,-.65f), r=new(.6f,.14f,-.65f), a=new(-.07f,.06f,-.65f), b=new(.07f,.06f,-.65f), k=new(0,-.24f,-.65f); var v=new[]{n,a,l,n,r,b,n,k,a,n,b,k}; var q=new Vector2[12]; var t=new int[12]; for(int i=0;i<12;i++) { q[i]=new((hue+.5f)*.25f,i<3?1:i<6?.88f:.66f); t[i]=i; }
        var m=Keep(new Mesh{name="Dart",vertices=v,uv=q,triangles=t}); m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }

    void Name()
    {
        // 銘 傳 大 學 各自獨立，最後一個一個亮起來
        for(int i=0;i<5;i++)
        {
            letters[i]=Show(6,new Color(.62f,.44f,.16f,1),"LibGateName"); letters[i].SetVector("_BaseMap_ST",i<4?new Vector4(.25f,.5f,i*.25f,.5f):new Vector4(1,.25f,0,.21f));
            var g=Card("Name",Square(1),letters[i]).transform; g.localPosition=i<4?new V(-11.1f+(i-1.5f)*2.42f,3.42f,13.14f):new V(-11.1f,1.92f,13.14f); g.localScale=i<4?new V(2.25f,2.25f,1):new V(8.2f,1.02f,1);
        }
        for(int i=0;i<2;i++) shine.Add(Lamp("Name light",LightType.Point,new V(-13.4f+4.8f*i,3.4f,10.6f),new Color(1,.80f,.42f),0,9));
    }

    void Mist()
    {
        mistMat=Show(3,new Color(.17f,.11f,.23f,.95f),"LibBossFog",0,3002); var quad=Square(1); var r=new System.Random(5); float F(float a,float b)=>a+(b-a)*(float)r.NextDouble();
        for(int i=0;i<34;i++)
        {
            float x=-19+38f*i/33+F(-1.5f,1.5f), z=F(9.5f,16.5f); mist.Add((Card("Fog",quad,mistMat).transform,new V(x,F(.8f,8.5f),z),F(0,9),new V(F(10,15),F(6,9),1)));
        }
    }

    // ---------------- 天色 ----------------
    internal void Weather(int sky,float seconds) { skyGoal=sky; skySpeed=seconds<=0?1000:3f/seconds; if(seconds<=0) { now=Skies[sky]; mistNow=mistGoal; Apply(); } }
    internal void Lightning() => flash=1;
    static Color L(Color a,Color b,float k) => Color.LerpUnclamped(a,b,k);
    void Blend(float k)
    {
        var g=Skies[skyGoal]; now.top=L(now.top,g.top,k); now.mid=L(now.mid,g.mid,k); now.low=L(now.low,g.low,k); now.swirl=L(now.swirl,g.swirl,k); now.sunGlow=L(now.sunGlow,g.sunGlow,k); now.sky=L(now.sky,g.sky,k); now.ground=L(now.ground,g.ground,k); now.fog=L(now.fog,g.fog,k); now.sunlight=L(now.sunlight,g.sunlight,k);
        now.spin=Mathf.Lerp(now.spin,g.spin,k); now.stars=Mathf.Lerp(now.stars,g.stars,k); now.cloud=Mathf.Lerp(now.cloud,g.cloud,k); now.sun=Mathf.Lerp(now.sun,g.sun,k); now.density=Mathf.Lerp(now.density,g.density,k); now.shadow=Mathf.Lerp(now.shadow,g.shadow,k); now.windows=Mathf.Lerp(now.windows,g.windows,k);
    }
    void Apply()
    {
        Air(now.sky,now.ground,now.fog,now.density,now.sunlight,now.shadow); Shader.SetGlobalVector("_GateMurk",now.fog*1.1f);
        dome.SetVector("_Top",now.top); dome.SetVector("_Mid",now.mid); dome.SetVector("_Low",now.low); dome.SetVector("_Swirl",now.swirl); dome.SetVector("_SunColor",now.sunGlow); dome.SetFloat("_Spin",now.spin); dome.SetFloat("_Stars",now.stars); dome.SetFloat("_Cloud",now.cloud); dome.SetFloat("_Sun",now.sun); dome.SetFloat("_Flash",flash*flash);
        windows.SetFloat("_Emit",now.windows*1.3f); var paper=now.sky*.9f+now.sunlight*.40f; paper.a=1; foreach(var m in loose) m.SetColor("_Color",paper);
    }

    internal void Tick(float dt)
    {
        age+=dt; Blend(1-Mathf.Exp(-skySpeed*dt)); flash=Mathf.MoveTowards(flash,0,dt*2.6f); Apply();
        dome.SetVector("_Ahead",transform.forward);
        mistNow=Mathf.MoveTowards(mistNow,mistGoal,dt*.55f); bool on=mistNow>.01f; mistMat.SetColor("_Color",new Color(.17f,.11f,.23f,.95f*mistNow));
        foreach(var (t,p,seed,size) in mist) { if(t.gameObject.activeSelf!=on) t.gameObject.SetActive(on); if(!on) continue; t.localPosition=p+new V(2.2f*Mathf.Sin(age*.13f+seed),.5f*Mathf.Sin(age*.21f+seed*2),0); t.localScale=size*(1+.06f*Mathf.Sin(age*.3f+seed)); }
        for(int i=0;i<5;i++) { float goal=i<lettersOn?1:0; lit[i]=Mathf.MoveTowards(lit[i],goal,dt*1.6f); float k=lit[i], pop=k*(1-k)*4; letters[i].SetColor("_Color",Color.Lerp(new Color(.40f,.27f,.10f,1),new Color(2.3f+pop*2,1.35f+pop*1.4f,.30f+pop,1),k)); }
        foreach(var l in shine) l.intensity=26*(lit[0]+lit[3])*.5f;
        clockNow=Mathf.MoveTowards(clockNow,clock,dt*Mathf.Max(.8f,Mathf.Abs(clock-clockNow)*1.4f)); hour.localRotation=Q.Euler(0,0,-clockNow*30); minute.localRotation=Q.Euler(0,0,-Mathf.Repeat(clockNow,1)*360);
        foreach(var l in lamps) l.Tick(dt);
        Beams();
    }
    readonly Vector4[] lampPos=new Vector4[2], lampDir=new Vector4[2];
    void Beams()
    {
        for(int i=0;i<2;i++) { V p=lamps[i].Muzzle, d=lamps[i].Direction; lampPos[i]=new Vector4(p.x,p.y,p.z,46); lampDir[i]=new Vector4(d.x,d.y,d.z,Mathf.Cos(Searchlight.Half*Mathf.Deg2Rad)); }
        Shader.SetGlobalVectorArray("_GateLampPos",lampPos); Shader.SetGlobalVectorArray("_GateLampDir",lampDir); Shader.SetGlobalVector("_GateLampOn",new Vector4(lamps[0].Power,lamps[1].Power,0,0));
    }

    internal V World(V level) => transform.TransformPoint(level);
    internal void Burst(ParticleSystem p,V level,int count,float spread=.1f) { var s=p.shape; s.radius=spread; p.transform.position=World(level); p.Emit(count); }
    internal TMP_Text Sign(Transform parent,V p,Vector2 size,float points,Color color)
    {
        var t=new GameObject("Print").AddComponent<TextMeshPro>(); t.transform.SetParent(parent,false); t.transform.localPosition=p; t.rectTransform.sizeDelta=size; t.font=CampusZoneRegistry.Instance.Font; t.fontSize=points; t.alignment=TextAlignmentOptions.Center; t.color=color; t.enableWordWrapping=false; return t;
    }
}

/// 大型探照燈。很重：轉動有慣性，方向鍵或滑鼠給的是力氣，不是角度。
internal sealed class Searchlight : MonoBehaviour
{
    internal const float Half=8.5f, Reach=34;
    internal int side; internal float yaw, pitch=8, yawV, pitchV, level, levelGoal, flicker; internal bool broken; internal float soften=1;
    Transform yoke, drum; Light bulb; Material cone, lens; Renderer glass; GameObject beam; GateStage stage; float age;
    internal float Power => level*(1-flicker*.8f);
    internal V Muzzle => drum.position+drum.forward*.8f;
    internal V Direction => drum.forward;
    internal V Seat => transform.localPosition+Q.Euler(0,yaw,0)*new V(0,.80f,-2.05f);
    internal void Build(GateStage s,int i)
    {
        stage=s; side=i*2-1; transform.localPosition=new V(side*Duel.LampX,0,Duel.LampZ); s.Copy("Lamp_Base",transform); yoke=s.Copy("Lamp_Yoke",transform); yoke.localPosition=V.up*.96f; drum=s.Copy("Lamp_Head",yoke); drum.localPosition=V.up*1.66f;
        var g=s.Copy("Lamp_Lens",drum); lens=s.Own(s.Paint("LibGlow")); glass=g.GetComponentInChildren<Renderer>(); glass.sharedMaterial=lens;
        cone=s.Show(4,Color.black,null,0,3004); const int n=40; var v=new V[(n+1)*2]; var nn=new V[v.Length]; var uv=new Vector2[v.Length]; var t=new int[n*6]; float far=Reach*Mathf.Tan(Half*Mathf.Deg2Rad)*1.06f+1;
        for(int k=0;k<=n;k++) { float a=k*Mathf.PI*2/n; V d=new(Mathf.Cos(a),Mathf.Sin(a),0); v[k*2]=d*1.02f+V.forward*.82f; v[k*2+1]=d*far+V.forward*Reach; nn[k*2]=nn[k*2+1]=(d-V.forward*.12f).normalized; uv[k*2]=new(k/(float)n,0); uv[k*2+1]=new(k/(float)n,1); if(k==n) break; int q=k*6; t[q]=k*2; t[q+1]=k*2+1; t[q+2]=k*2+2; t[q+3]=k*2+2; t[q+4]=k*2+1; t[q+5]=k*2+3; }
        var m=s.Mine(new Mesh{name="Beam",vertices=v,normals=nn,uv=uv,triangles=t}); m.RecalculateBounds(); beam=s.Card("Beam",m,cone,drum);
        bulb=s.Lamp("Bulb",LightType.Spot,V.forward*1.1f,new Color(1,.93f,.76f),0,70,drum); bulb.spotAngle=Half*2.3f; bulb.innerSpotAngle=Half*1.5f; yaw=-side*26; Tick(0);
    }
    /// 滑鼠推燈。回傳轉得多快，拿來配齒輪聲。
    internal float Push(Vector2 force,float dt)
    {
        yawV+=force.x; pitchV+=force.y; float drag=Mathf.Exp(-4.2f*dt); yawV*=drag; pitchV*=drag; yawV=Mathf.Clamp(yawV,-95,95); pitchV=Mathf.Clamp(pitchV,-60,60); yaw+=yawV*dt; pitch+=pitchV*dt;
        float a=side<0?-34:-62, b=side<0?62:34; if(yaw<a||yaw>b) { yaw=Mathf.Clamp(yaw,a,b); yawV*=-.15f; } if(pitch<-4||pitch>30) { pitch=Mathf.Clamp(pitch,-4,30); pitchV*=-.15f; } return Mathf.Abs(yawV)+Mathf.Abs(pitchV);
    }
    internal void Aim(V level,float speed,float dt)
    {
        V d=level-(transform.localPosition+V.up*2.62f); float y=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg, p=Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg, k=1-Mathf.Exp(-speed*dt); yaw=Mathf.LerpAngle(yaw,y,k); pitch=Mathf.Lerp(pitch,p,k); yawV=pitchV=0;
    }
    /// 光軸和目標的夾角（度）。
    internal float Off(V level) => V.Angle(Direction,stage.World(level)-Muzzle);
    internal void Tick(float dt)
    {
        age+=dt; level=Mathf.MoveTowards(level,broken?0:levelGoal,dt*(levelGoal>level?2.2f:4)); flicker=Mathf.MoveTowards(flicker,0,dt*1.4f); float f=Power*(flicker>0?(Mathf.Sin(age*61)>0?1:.35f):1);
        yoke.localRotation=Q.Euler(0,yaw,0); drum.localRotation=Q.Euler(-pitch,0,0); beam.SetActive(level>.02f); cone.SetColor("_Color",new Color(1.0f,.90f,.66f,.30f*soften*f)); lens.SetFloat("_Emit",.12f+3.4f*f); lens.SetColor("_Tint",Color.Lerp(new Color(.35f,.38f,.42f),Color.white,level)); bulb.enabled=level>.02f; bulb.intensity=900*soften*f;
    }
}
}
