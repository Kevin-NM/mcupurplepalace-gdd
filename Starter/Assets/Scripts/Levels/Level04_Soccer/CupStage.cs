using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;

namespace MingChuan.Level04_Soccer
{
/// 曲球盃的球場：一座四面都不一樣的校園足球場，從下午踢到晚上。規則都在 CupSim，這裡只負責畫出來、擺鏡頭。
internal sealed class CupStage : PaintedStage
{
    internal static readonly Color Gold=new(1,.80f,.30f), Orange=new(1,.52f,.14f), Red=new(.92f,.24f,.18f), Violet=new(.62f,.34f,.95f), Mint=new(.42f,1,.80f);
    sealed class Mold { internal Mesh mesh; internal Material[] skins; internal Q turn; internal V size, home; }
    readonly Dictionary<string,Mold> molds=new(); readonly Dictionary<string,Stack<Transform>> spare=new();
    internal CupSim sim; internal Camera view; internal BearRig bear; internal CupKing king; internal ParticleSystem dust, sparks, confetti, mist, fire, grass, rain, splash, stars;
    internal Transform ball, goalN, goalS, netN, netS, lamps, board, sky, passer; Transform bearRoot, reticle, landing, ringOut, ringIn, laneCard, sock, shadow, cage; Material dotsSkin, reticleSkin, landSkin, ringSkin, laneSkin, skySkin, hotSkin, shadowSkin; Mesh dotsMesh; V[] dotsV; Color[] dotsC; const int Dots=46; TrailRenderer trail; Material trailSkin;
    sealed class Bird { internal Transform root, body, cap, brolly; internal readonly Transform[] flip=new Transform[2], foot=new Transform[2], mitt=new Transform[2]; internal float seed, look, fall; internal V at; }
    readonly List<Bird> birds=new(); readonly Bird[] sliders=new Bird[5]; readonly Transform[] arms=new Transform[5], gloves=new Transform[5], shields=new Transform[4], armors=new Transform[4], lids=new Transform[4], purples=new Transform[8], towers=new Transform[3]; Transform star, slammer; readonly Transform[] cloths=new Transform[4]; float[] lidPop=new float[4];
    struct Fan { internal Transform t; internal V at; internal float seed, yaw; internal int zone; } readonly List<Fan> crowd=new(); internal float cheer, age, kick, zoom; readonly List<(Transform t,float seed)> flags=new(); float netPush, netSpeed, netX; internal float passerKick=9;
    // 鏡頭
    V eye, look; float fov=40; internal bool free; V freeEye, freeLook; float freeFov, freeSpeed; internal V bearAt; internal float bearYaw, bearRun, spinBear; Light sun; float lampLevel; internal float gust; int hour=-1; internal bool hideAim; internal float slam;

    // ---------------------------------------------------------------- 模型
    void Melt(string box,System.Func<string,bool> want=null)
    {
        var around=Q.Euler(0,180,0); foreach(var f in Resources.Load<GameObject>(box).GetComponentsInChildren<MeshFilter>())
        {
            if(want!=null && !want(f.name)) continue; var m=f.GetComponent<MeshRenderer>().sharedMaterials; var p=new Material[m.Length]; for(int i=0;i<m.Length;i++) p[i]=Paint(m[i].name); molds[f.name]=new Mold{mesh=f.sharedMesh,skins=p,turn=around*f.transform.rotation,size=f.transform.lossyScale,home=around*f.transform.position};
        }
    }
    /// 一個零件：支點沒有旋轉，方便用關卡座標操作。mirror 是左右對稱的另一邊。
    internal Transform Piece(string name,Transform parent=null,bool mirror=false,bool shadowed=true)
    {
        var k=molds[name]; var pivot=new GameObject(name).transform; pivot.SetParent(parent?parent:transform,false); pivot.localPosition=new V(mirror?-k.home.x:k.home.x,k.home.y,k.home.z); if(mirror) pivot.localScale=new V(-1,1,1);
        var g=new GameObject("Paint",typeof(MeshFilter),typeof(MeshRenderer)).transform; g.SetParent(pivot,false); g.localRotation=k.turn; g.localScale=k.size; g.GetComponent<MeshFilter>().sharedMesh=k.mesh; var r=g.GetComponent<MeshRenderer>(); r.sharedMaterials=k.skins; r.shadowCastingMode=shadowed?ShadowCastingMode.On:ShadowCastingMode.Off; r.lightProbeUsage=LightProbeUsage.Off; r.reflectionProbeUsage=ReflectionProbeUsage.Off; return pivot;
    }
    internal Material Guide(float mode,Color color,Texture mask=null,float ztest=4) { var m=Keep(new Material(Resources.Load<Shader>("LibraryGuide"))); m.SetFloat("_Mode",mode); m.SetColor("_Color",color); if(mask) m.SetTexture("_BaseMap",mask); m.SetFloat("_ZTest",ztest); return m; }
    ParticleSystem Puff(string name,Color color,string mask,float life,float size,float speed,float gravity) { var p=Puffs(name,color,life,size,speed,gravity,mask); p.GetComponent<ParticleSystemRenderer>().sharedMaterial=Guide(2,color,Resources.Load<Texture2D>(mask)); return p; }
    static V At(float x,float y,float z) => new(x,y,z); internal V World(float x,float y,float z) => transform.TransformPoint(At(x,y,z));

    internal void Build(CupSim s)
    {
        sim=s; soft=Resources.Load<Texture2D>("LibSoft"); transform.position=Anchor(new V(4100,110,0));
        void Look(string n,float spec,float gloss,float emit) { var m=Paint(n); m.SetFloat("_Spec",spec); m.SetFloat("_Gloss",gloss); m.SetFloat("_Emit",emit); }
        Look("LibCupPrint",.12f,22,.05f); Look("LibPlain",.18f,24,0); Look("LibShiny",.8f,60,0); Look("LibPitch",.10f,14,0); Look("LibPanel",.36f,36,0); Look("LibFootball",.5f,44,0); Look("LibGlow",0,20,.9f);
        Load("SoccerField"); foreach(var n in new[]{"Pitch","Lines","Around","Campus","East","Pennants"}) Shadows(Find(n),false); lamps=Find("Lamps"); Melt("SoccerCast"); Melt("GymCast",n=>n.StartsWith("Cheer")); Melt("Dine",n=>n.StartsWith("Rabbit_") || n=="FaceHappy");
        sun=Lamp("Sun",LightType.Directional,V.zero,Color.white,1.3f,1); Sharp(sun); Dome();
        goalN=Piece("Goal"); goalN.localPosition=At(0,0,16); netN=Piece("Net",goalN); goalS=Piece("Goal"); goalS.localPosition=At(0,0,-34); goalS.localRotation=Q.Euler(0,180,0); netS=Piece("Net",goalS); int c=0; foreach(int sx in new[]{-1,1}) foreach(float z in new[]{16f,-34f}) { Piece("CornerFlag").localPosition=At(17*sx,0,z); var cl=Piece("CornerCloth"); cl.localPosition=At(17*sx,1.4f,z); cloths[c++]=cl; }
        board=Piece("Board"); board.localPosition=At(0,0,15.8f); for(int i=0;i<4;i++) { lids[i]=Piece("Lid"); shields[i]=Piece("Shield"); armors[i]=Piece("Armor"); } for(int i=0;i<3;i++) towers[i]=Piece("Tower"); star=Piece("StarRing"); for(int i=0;i<5;i++) { arms[i]=Piece("Arm"); gloves[i]=Piece("King_Glove"); sliders[i]=Penguin(false,false); } for(int i=0;i<8;i++) purples[i]=Piece("PurpleBall"); slammer=Piece("Slammer"); foreach(int sx in new[]{-1,1}) { Piece("Sock").localPosition=At(18.6f*sx,0,17.6f); var k=Piece("SockCloth"); k.localPosition=At(18.6f*sx,5.1f,17.6f); if(sx<0) sock=k; else sock2=k; }
        ball=Piece("Football"); trail=new GameObject("Trail").AddComponent<TrailRenderer>(); trail.transform.SetParent(ball,false); trailSkin=Guide(2,Color.white,soft); trail.sharedMaterial=trailSkin; trail.time=.30f; trail.startWidth=.44f; trail.endWidth=.02f; trail.minVertexDistance=.12f; trail.shadowCastingMode=ShadowCastingMode.Off; trail.emitting=false; trail.textureMode=LineTextureMode.Stretch;
        bearRoot=Group("Bear root",V.zero); bear=new GameObject("Bear").AddComponent<BearRig>(); bear.transform.SetParent(transform,false); bear.Build(this); bear.transform.SetParent(bearRoot,false); bear.size=.84f; king=gameObject.AddComponent<CupKing>(); king.Build(this); Rabbit();
        shadowSkin=Guide(2,new Color(.03f,.05f,.10f,.6f),soft); shadow=Card("Ball shadow",Flat(1),shadowSkin).transform; var ringTex=Resources.Load<Texture2D>("LibRing"); reticleSkin=Guide(2,Mint,ringTex,8); reticle=Card("Reticle",Square(1),reticleSkin).transform; var back=Guide(2,new Color(.03f,.12f,.10f,.75f),ringTex,8); back.renderQueue=2990; var rim=Card("Rim",Square(1.14f),back,reticle).transform; rim.localPosition=V.forward*.01f; Card("Rim in",Square(.88f),back,reticle); landSkin=Guide(2,Gold,ringTex); landing=Card("Landing",Flat(1),landSkin).transform; ringSkin=Guide(2,Gold,ringTex,8); ringOut=Card("Timing",Square(1),ringSkin).transform; hotSkin=Guide(2,Mint,ringTex,8); ringIn=Card("Now",Square(1),hotSkin).transform; laneSkin=Guide(1,Red); laneCard=Card("Slam lane",Flat(1),laneSkin).transform;
        dotsMesh=Keep(new Mesh{name="Dots"}); dotsMesh.MarkDynamic(); dotsV=new V[Dots*8]; dotsC=new Color[Dots*8]; var uv=new Vector2[Dots*8]; var tri=new int[Dots*12]; for(int i=0;i<Dots*2;i++) { uv[i*4]=new(0,0); uv[i*4+1]=new(1,0); uv[i*4+2]=new(1,1); uv[i*4+3]=new(0,1); tri[i*6]=i*4; tri[i*6+1]=i*4+1; tri[i*6+2]=i*4+2; tri[i*6+3]=i*4; tri[i*6+4]=i*4+2; tri[i*6+5]=i*4+3; } dotsMesh.vertices=dotsV; dotsMesh.uv=uv; dotsMesh.colors=dotsC; dotsMesh.triangles=tri; dotsMesh.bounds=new Bounds(V.zero,V.one*200); dotsSkin=Guide(2,Color.white,Resources.Load<Texture2D>("LibCupDot")); Card("Aim line",dotsMesh,dotsSkin);
        dust=Puff("Dust",new Color(.95f,.93f,.86f,.7f),"LibSoft",.5f,.5f,1.8f,-.04f); grass=Puff("Grass",new Color(.42f,.68f,.26f,1),"LibCard",.7f,.10f,3.4f,1.1f); sparks=Puff("Sparks",new Color(1,.88f,.36f,1),"LibStar",.6f,.36f,5.0f,.35f); mist=Puff("Mist",new Color(.60f,.30f,.92f,.8f),"LibSoft",1.0f,1.3f,2.8f,-.06f); fire=Puff("Fire",new Color(1,.55f,.14f,.9f),"LibSoft",.38f,.55f,1.2f,-.25f); splash=Puff("Splash",new Color(.86f,.94f,1,.8f),"LibSoft",.35f,.16f,1.8f,.8f); stars=Puff("Stars",Color.white,"LibStar",.8f,.55f,6,.2f);
        rain=Puff("Rain",new Color(.80f,.90f,1,.42f),"LibSoft",.62f,.05f,0,0); var rm=rain.main; rm.startSpeed=0; rm.maxParticles=1400; rm.startSize=.055f; rm.startLifetime=.6f; var rr=rain.GetComponent<ParticleSystemRenderer>(); rr.renderMode=ParticleSystemRenderMode.Stretch; rr.velocityScale=.045f; rr.lengthScale=1;
        confetti=Puff("Confetti",Color.white,"LibCard",3.6f,.24f,9,.40f); var cm=confetti.main; cm.maxParticles=900; var g=new Gradient{mode=GradientMode.Fixed}; g.SetKeys(new[]{new GradientColorKey(new Color(1,.45f,.16f),.25f),new GradientColorKey(new Color(1,.80f,.28f),.5f),new GradientColorKey(new Color(.36f,.80f,.52f),.7f),new GradientColorKey(new Color(.36f,.62f,.98f),.88f),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,1)}); cm.startColor=new ParticleSystem.MinMaxGradient(g){mode=ParticleSystemGradientMode.RandomColor};
        Crowd(); view=View("Cup camera",40,520,"CupGrade"); if(!SystemInfo.usesReversedZBuffer) view.nearClipPlane=.3f; Hour(0); Tick(0,default);
    }
    Transform sock2;
    void Rabbit() { passer=Group("Passer",V.zero); foreach(var n in new[]{"Rabbit_Body","Rabbit_Head"}) Piece(n,passer); var f=Piece("FaceHappy",passer); f.localPosition=molds["Rabbit_Head"].home; for(int i=0;i<2;i++) { pArm[i]=Piece("Rabbit_Arm",passer,i==1); pLeg[i]=Piece("Rabbit_Leg",passer,i==1); } }
    readonly Transform[] pArm=new Transform[2], pLeg=new Transform[2];
    Bird Penguin(bool keeper,bool wet)
    {
        var b=new Bird{root=Group("Penguin",V.zero),seed=Random.value*9}; b.body=Group("Body",V.zero,b.root); Piece("Penguin_Body",b.body); for(int i=0;i<2;i++) { b.flip[i]=Piece("Penguin_Flip",b.body,i==1); b.foot[i]=Piece("Penguin_Foot",b.root,i==1); b.mitt[i]=Piece("Penguin_Mitt",b.body,i==1); b.mitt[i].localPosition=At(i==0?.68f:-.68f,.62f,-.05f); b.mitt[i].gameObject.SetActive(keeper); } b.cap=Piece("Penguin_Cap",b.body); b.cap.localPosition=V.up*1.62f; b.cap.gameObject.SetActive(keeper); b.brolly=Piece("Penguin_Brolly",b.body); b.brolly.localPosition=At(.56f,.86f,-.12f); b.brolly.gameObject.SetActive(wet); b.root.gameObject.SetActive(false); return b;
    }
    void Crowd()
    {
        var dice=new System.Random(12); foreach(var q in JsonUtility.FromJson<Seats>(Resources.Load<TextAsset>("SoccerSeats").text).seats) { var t=Piece("Cheer"+dice.Next(7),null,false,false); var at=At(q.x,q.y,q.z); t.localPosition=at; t.localRotation=Q.Euler(0,q.yaw+180,0); t.localScale=V.one*(q.zone==2?.92f:1.02f); crowd.Add(new Fan{t=t,at=at,seed=(float)dice.NextDouble()*9,yaw=q.yaw-180,zone=q.zone}); }
        foreach(var (x,y,z,n) in new[]{(-7.5f,2.6f,23.4f,"FlagA"),(7.5f,2.6f,23.4f,"FlagB"),(-16f,4.3f,28f,"FlagB"),(15f,4.3f,28f,"FlagA"),(0f,6.7f,30.6f,"FlagA"),(-24f,3.6f,-20f,"FlagB"),(30f,4.4f,-10f,"FlagA")}) { var f=Piece(n); f.localPosition=At(x,y,z); flags.Add((f,(float)dice.NextDouble()*6)); } foreach(float x in new[]{-7.5f,7.5f}) Piece("Drum").localPosition=At(x,.02f,21.7f);
    }
    [System.Serializable] sealed class Seat { public float x,y,z,yaw; public int zone; } [System.Serializable] sealed class Seats { public Seat[] seats; }

    // ---------------------------------------------------------------- 天色：下午、傍晚、暴風雨、夜晚
    void Dome()
    {
        const int N=48,M=20; var v=new List<V>(); var uv=new List<Vector2>(); var t=new List<int>(); for(int j=0;j<=M;j++) for(int i=0;i<=N;i++) { float a=2*Mathf.PI*i/N, e=-.12f+1.68f*j/M; v.Add(new V(330*Mathf.Cos(e)*Mathf.Sin(a),330*Mathf.Sin(e),330*Mathf.Cos(e)*Mathf.Cos(a))); uv.Add(new(i/(float)N,e>0?Mathf.Min(1,.33f+.62f*e):.33f+e*2)); } for(int j=0;j<M;j++) for(int i=0;i<N;i++) { int k=j*(N+1)+i; t.AddRange(new[]{k,k+N+1,k+1,k+1,k+N+1,k+N+2}); } var m=Keep(new Mesh{name="Sky"}); m.SetVertices(v); m.SetUVs(0,uv); m.SetTriangles(t,0); m.RecalculateNormals(); skySkin=Glow(8,Color.white,Resources.Load<Texture2D>("LibCupSky0")); sky=Card("Sky",m,skySkin).transform; sky.localPosition=At(0,0,-9);
    }
    static readonly (int sky,float glow,Color air,Color ground,Color fog,float thick,Color sunRim,Color sun,float power,float down,float turn,float lamp,float wet)[] Hours=
    {
        (0,1.0f,new(.56f,.62f,.74f),new(.34f,.42f,.30f),new(.78f,.88f,.96f),.0012f,new(1.35f,1.24f,1.0f,1),new(1,.95f,.84f),1.35f,50,28,0,0), (0,1.0f,new(.58f,.60f,.70f),new(.36f,.40f,.30f),new(.86f,.86f,.86f),.0012f,new(1.40f,1.18f,.86f,1),new(1,.90f,.72f),1.35f,40,-40,0,0),
        (1,1.0f,new(.56f,.48f,.62f),new(.40f,.34f,.30f),new(.98f,.72f,.54f),.0016f,new(1.45f,.98f,.62f,1),new(1,.74f,.46f),1.35f,30,-150,.25f,0), (1,.72f,new(.46f,.42f,.64f),new(.32f,.30f,.34f),new(.74f,.54f,.58f),.0018f,new(1.25f,.86f,.70f,1),new(1,.76f,.58f),1.15f,32,30,.7f,0),
        (2,.95f,new(.46f,.52f,.62f),new(.30f,.36f,.38f),new(.50f,.56f,.64f),.0042f,new(.72f,.80f,.94f,1),new(.78f,.86f,1),.85f,58,20,1,1), (3,.95f,new(.28f,.29f,.50f),new(.20f,.24f,.32f),new(.26f,.22f,.44f),.0010f,new(.95f,.98f,1.15f,1),new(.86f,.92f,1),1.05f,52,190,1,.6f),
        (3,1.0f,new(.40f,.34f,.60f),new(.32f,.26f,.42f),new(.34f,.20f,.52f),.0013f,new(1.08f,.98f,1.20f,1),new(.94f,.90f,1),1.12f,48,-24,1,.3f), (0,1.05f,new(.62f,.62f,.70f),new(.42f,.46f,.34f),new(1,.90f,.78f),.0010f,new(1.45f,1.25f,.95f,1),new(1,.92f,.74f),1.4f,38,-24,0,0)
    };
    internal void Hour(int i)
    {
        if(hour==i) return; hour=i; var h=Hours[i]; skySkin.SetTexture("_BaseMap",Resources.Load<Texture2D>("LibCupSky"+h.sky)); skySkin.SetColor("_Color",Color.white*h.glow); Air(h.air,h.ground,h.fog,h.thick,h.sunRim,h.sky==3?.45f:.55f); sun.color=h.sun; sun.intensity=h.power; sun.transform.localRotation=Q.Euler(h.down,h.turn,0); lampLevel=h.lamp; lampSkin??=Skin(lamps,"LibGlow"); lampSkin.SetFloat("_Emit",.25f+1.9f*h.lamp); var p=Paint("LibPitch"); p.SetFloat("_Spec",.10f+.85f*h.wet); p.SetFloat("_Gloss",14+50*h.wet); Paint("LibPaver").SetFloat("_Spec",.1f+.8f*h.wet); sky.localRotation=Q.Euler(0,i*37,0);
    }
    Material lampSkin; internal void Flash(float a) => skySkin.SetColor("_Color",Color.white*(Hours[hour].glow+a));

    // ---------------------------------------------------------------- 鏡頭
    internal void Shot(V from,V to,float wide,float speed) { free=true; freeEye=from; freeLook=to; freeFov=wide; freeSpeed=speed; }
    internal void Release() => free=false; internal void Cut() { var (e,l,f)=free?(freeEye,freeLook,freeFov):Frame(); eye=e; look=l; fov=f; }
    /// 每一段自己的位置。定位球在球後面，快攻在小熊後上方，守門時從球門後面看出去。
    (V,V,float) Frame()
    {
        var p=Ball; if(sim.mode is Mode.Aim or Mode.Finale or Mode.Fly || sim.mode==Mode.Wait && !sim.runs)
        {
            float dx=sim.aimX-sim.spotX,dz=sim.aimZ-sim.spotZ,l=Mathf.Sqrt(dx*dx+dz*dz)+.01f; var dir=At(dx/l,0,dz/l); var side=At(sim.aimRX,0,sim.aimRZ); var spot=At(sim.spotX,0,sim.spotZ); float push=sim.mode==Mode.Fly?Mathf.Clamp01(sim.flown*1.6f):0;
            if(sim.part==Part.Save) return (At(sim.spotX*.6f-1.1f,5.3f,21.4f),At(sim.spotX*.3f,.4f,4.6f),42); float back=sim.part==Part.Storm?6.4f:sim.part==Part.Corner?5.4f:5.8f, up=sim.part==Part.Storm?4.1f:sim.part==Part.Corner?3.5f:3.15f, f=sim.part==Part.Storm?31:sim.part==Part.Corner?40:40; var e=spot-dir*(back-2.6f*push)+V.up*up+side*(sim.part==Part.Corner?.35f:1.0f); var to=spot+dir*Mathf.Min(l*.62f,11)+V.up*1.5f; if(sim.part==Part.Corner) to+=At(-Mathf.Sign(sim.spotX)*1.2f,0,.9f); if(sim.mode==Mode.Fly) to=V.Lerp(to,p,.42f*push); return (e,to,f-6*push-3*(sim.holding?Mathf.Clamp01(sim.hold):0));
        }
        if(sim.part==Part.Save) return (At(sim.bx*.25f,5.7f,21.8f),At(sim.bx*.12f,.1f,6.4f),42); if(sim.part==Part.King) return (At(sim.bx*.55f,4.2f,sim.bz*.4f-6.0f),At(sim.bx*.22f,1.5f,9),39); return (At(sim.bx*.72f,6.4f,Mathf.Max(-22,sim.bz-9.6f)),At(sim.bx*.60f,.6f,sim.bz+5.2f),46);
    }
    void Film(float dt)
    {
        var (e,l,f)=free?(freeEye,freeLook,freeFov):Frame(); float s=free?freeSpeed:sim.mode==Mode.Fly?7:4.6f, k=1-Mathf.Exp(-s*dt); eye=V.Lerp(eye,e,k); look=V.Lerp(look,l,k); fov=Mathf.Lerp(fov,f,k); kick=Mathf.MoveTowards(kick,0,dt*1.7f); zoom=Mathf.MoveTowards(zoom,0,dt*2.4f); view.transform.localPosition=eye+V.up*(.16f*kick*Mathf.Sin(age*61)); view.transform.localRotation=Q.LookRotation(look-eye)*Q.Euler(0,0,1.1f*kick*Mathf.Sin(age*47)); float wide=Mathf.Max(.5f,view.aspect); view.fieldOfView=2*Mathf.Atan(Mathf.Tan((fov-5*zoom)*.5f*Mathf.Deg2Rad)*Mathf.Max(1,1.7778f/wide))*Mathf.Rad2Deg;
    }
    /// 滑鼠指到瞄準面的哪裡。
    internal Vector2 Point(Vector2 pixel)
    {
        var ray=view.ScreenPointToRay(pixel); var o=transform.InverseTransformPoint(ray.origin); var d=ray.direction; var n=At(-sim.aimRZ,0,sim.aimRX); float down=V.Dot(d,n); if(Mathf.Abs(down)<.01f) return new(0,1.5f); float t=V.Dot(At(sim.aimX,0,sim.aimZ)-o,n)/down; if(t<0) return new(0,1.5f); var h=o+d*t; return new(V.Dot(h-At(sim.aimX,0,sim.aimZ),At(sim.aimRX,0,sim.aimRZ)),h.y);
    }
    internal V Ball { get { float k=sim.frozen?1:sim.Blend; return V.Lerp(At(sim.wasX,sim.wasY,sim.wasZ),At(sim.x,sim.y,sim.z),(At(sim.wasX,sim.wasY,sim.wasZ)-At(sim.x,sim.y,sim.z)).sqrMagnitude>4?1:k); } }

    // ---------------------------------------------------------------- 每一格
    internal void Tick(float dt,CupPad pad)
    {
        age+=dt; cheer=Mathf.MoveTowards(cheer,0,dt*.45f); Birds(dt); Targets(dt); Ballistic(dt); Bear(dt,pad); AimLine(pad); Marks(dt); king.Tick(dt); Weather(dt); Watch(dt); Film(dt); passerKick+=dt; Passing(dt);
    }
    internal void Bulge(float x,float power) { netX=x; netSpeed+=power; }
    void Ballistic(float dt)
    {
        var p=Ball; bool show=sim.mode!=Mode.Guard || true; if(sim.mode==Mode.Fight && !sim.gold) show=false; if(ownBall) { p=ownAt; show=true; } if(ball.gameObject.activeSelf!=show) { ball.gameObject.SetActive(show); trail.Clear(); } if(show) { if((ball.localPosition-p).sqrMagnitude>9) { ball.localPosition=p; trail.Clear(); } var step=p-ball.localPosition; ball.localPosition=p; var axis=V.Cross(V.up,step); if(axis.sqrMagnitude>1e-6f) ball.localRotation=Q.AngleAxis(step.magnitude/.23f*Mathf.Rad2Deg*.7f,axis.normalized)*ball.localRotation; if(sim.mode is Mode.Fly && sim.curling) ball.localRotation=Q.AngleAxis(-sim.bow*420*dt,V.up)*ball.localRotation; }
        bool fly=ownBall || sim.live && sim.mode is Mode.Fly or Mode.Won || sim.shotLive || sim.gold; bool hot=ownBall || sim.fire && sim.mode is Mode.Fly or Mode.Won; trail.emitting=fly && show; trailSkin.SetColor("_Color",sim.gold?new Color(1,.80f,.26f,.95f):hot?new Color(1,.50f,.10f,.95f):sim.shotLive?new Color(.74f,.44f,1,.9f):new Color(1,1,1,.8f)); trail.startWidth=hot||sim.gold?.70f:.40f; if(hot && show) Burst(fire,transform.TransformPoint(p),2); if(sim.gold) Burst(sparks,transform.TransformPoint(p),1);
        shadow.gameObject.SetActive(show); shadow.localPosition=At(p.x,.03f,p.z); shadow.localScale=V.one*(.75f+.10f*Mathf.Clamp(p.y,0,6)); shadowSkin.SetColor("_Color",new Color(.03f,.05f,.10f,Mathf.Clamp01(.66f-.05f*p.y))); netSpeed+=(-190*netPush-9*netSpeed)*Mathf.Min(dt,.03f); netPush+=netSpeed*Mathf.Min(dt,.03f); netN.gameObject.SetActive(sim.part!=Part.Save || free); netN.localScale=new V(1+.05f*Mathf.Abs(netPush),1-.05f*netPush,1+netPush); 
    }
    internal bool ownBall; internal V ownAt;
    void Bear(float dt,CupPad pad)
    {
        float k=sim.frozen?1:sim.Blend; V to=At(Mathf.Lerp(sim.wasBX,sim.bx,k),0,Mathf.Lerp(sim.wasBZ,sim.bz,k)); bool set=!sim.runs || sim.mode is Mode.Aim or Mode.Fly or Mode.Finale; float yaw=0, run=0; if(bearFree) { to=bearAt; yaw=bearYaw; run=bearRun; }
        else if(set) { float dx=sim.aimX-sim.spotX,dz=sim.aimZ-sim.spotZ; yaw=Mathf.Atan2(dx,dz)*Mathf.Rad2Deg; var side=At(sim.aimRX,0,sim.aimRZ); var fw=At(-sim.aimRZ,0,sim.aimRX); float wind=sim.holding?Mathf.Clamp01(sim.hold/.9f):0; to=At(sim.spotX,0,sim.spotZ)-side*(.52f+.10f*wind)-fw*(.42f+.40f*wind); if(sim.mode==Mode.Fly && sim.part!=Part.Save) to=bearRoot.localPosition; bear.charge=Mathf.MoveTowards(bear.charge,sim.holding?wind:0,dt*9); yaw+=9; run=Mathf.Clamp01((to-bearRoot.localPosition).magnitude*2); }
        else { bear.charge=0; float sp=Mathf.Sqrt(sim.bvx*sim.bvx+sim.bvz*sim.bvz); run=Mathf.Clamp01(sp/6); if(sim.part==Part.Save) yaw=180+Mathf.Clamp(-sim.bvx*7,-50,50); else if(sim.part==Part.King) yaw=Mathf.Clamp(sim.bvx*8,-60,60); else yaw=sp>.6f?Mathf.Atan2(sim.bvx,sim.bvz)*Mathf.Rad2Deg:bearRoot.localEulerAngles.y; }
        bearRoot.localPosition=set && !bearFree?V.Lerp(bearRoot.localPosition,to,1-Mathf.Exp(-13*dt)):to; if((bearRoot.localPosition-to).sqrMagnitude>40) bearRoot.localPosition=to; bearRoot.localRotation=Q.RotateTowards(bearRoot.localRotation,Q.Euler(0,yaw,0),dt*760); spinBear=Mathf.MoveTowards(spinBear,0,dt*520); bear.transform.localRotation=Q.Euler(0,spinBear,0); bool blink=sim.safe>0 && sim.runs && Mathf.Repeat(age,.16f)<.06f && sim.mode is Mode.Run or Mode.Fight; if(bearShown==blink) { bearShown=!blink; bear.gameObject.SetActive(bearShown); } bear.Pose(run,true,0,dt);
    }
    bool bearShown=true; internal bool bearFree; internal V BearAt => bearRoot.localPosition; internal void PlaceBear(V p,float yaw) { bearRoot.localPosition=p; bearRoot.localRotation=Q.Euler(0,yaw,0); }

    /// 預測線：一串圓點，越遠越淡；暴風雨時只看得到前六成，剩下要自己抓風。
    void AimLine(CupPad pad)
    {
        bool on=!hideAim && sim.mode is Mode.Aim or Mode.Finale && !hideAim; int n=0; V right=transform.InverseTransformDirection(view.transform.right), up=transform.InverseTransformDirection(view.transform.up); if(on)
        {
            float hold=sim.holding?sim.hold:.8f; var f=sim.Preview(pad.u,pad.v,pad.bend,hold); bool hot=sim.holding && CupSim.IsFire(sim.hold) || sim.mode==Mode.Finale && sim.holding && sim.hold>.9f; float dx=sim.aimX-sim.spotX,dz=sim.aimZ-sim.spotZ,T=0; float x=f.x,y=f.y,z=f.z,vx=f.vx,vy=f.vy,vz=f.vz,wx=sim.wind; const float h=1/90f; float gap=0,total=0; float len=Mathf.Sqrt(dx*dx+dz*dz), show=sim.part==Part.Storm?len*.62f:len*1.35f; var tint=hot?new Color(1,.62f,.18f):sim.holding?new Color(1,1,1):new Color(.80f,1,.92f);
            while(T<3 && n<Dots) { vx+=(f.ax+wx)*h; vy+=f.ay*h; vz+=f.az*h; float nx=x+vx*h,ny=y+vy*h,nz=z+vz*h; float s=Mathf.Sqrt((nx-x)*(nx-x)+(ny-y)*(ny-y)+(nz-z)*(nz-z)); gap+=s; total+=s; x=nx; y=ny; z=nz; T+=h; if(y<.1f || total>show || sim.part!=Part.Save && z>16.3f) break; if(gap>=(sim.far?.85f:.44f)) { gap=0; float a=1-.55f*total/show, size=(.085f+.085f*Mathf.Clamp01(total/16)+(sim.far?.035f:0))*(1+.25f*Mathf.Sin(age*9-n*.8f)); var c=At(x,y,z); for(int w=0;w<2;w++) { int m=(w*Dots+n)*4; float d=w==0?size*1.5f:size; dotsV[m]=c-right*d-up*d; dotsV[m+1]=c+right*d-up*d; dotsV[m+2]=c+right*d+up*d; dotsV[m+3]=c-right*d+up*d; var q=w==0?new Color(.03f,.12f,.10f,a*.8f):tint; q.a=w==0?a*.8f:a; dotsC[m]=dotsC[m+1]=dotsC[m+2]=dotsC[m+3]=q; } n++; } }
            float pu=Mathf.Clamp(pad.u,-sim.reach,sim.reach), pv=Mathf.Clamp(pad.v,.28f,3.6f); reticle.localPosition=At(sim.aimX+sim.aimRX*pu,pv,sim.aimZ+sim.aimRZ*pu); reticle.rotation=view.transform.rotation; reticle.localScale=V.one*((sim.far?1.5f:.95f)*(sim.holding?1.15f-.3f*Mathf.Clamp01(sim.hold):1.1f+.06f*Mathf.Sin(age*6))); reticleSkin.SetColor("_Color",hot?Orange:sim.holding?Color.white:Mint);
        }
        for(int w=0;w<2;w++) for(int i=n;i<Dots;i++) { int m=(w*Dots+i)*4; dotsV[m]=dotsV[m+1]=dotsV[m+2]=dotsV[m+3]=V.zero; } dotsMesh.vertices=dotsV; dotsMesh.colors=dotsC; if(reticle.gameObject.activeSelf!=on) reticle.gameObject.SetActive(on);
    }

    /// 地上的記號：接球落點、出腳時機的雙圈、觸手要拍下來的線道。
    void Marks(float dt)
    {
        bool run=sim.mode==Mode.Run; landing.gameObject.SetActive(run || sim.mode==Mode.Guard && sim.shotLive); if(run) { float left=Mathf.Clamp01(1-sim.passT/sim.passTime); bool near=(sim.bx-sim.landX)*(sim.bx-sim.landX)+(sim.bz-sim.landZ)*(sim.bz-sim.landZ)<2.9f; landing.localRotation=Q.identity; landing.localPosition=At(sim.landX,.05f,sim.landZ); landing.localScale=V.one*(3.4f+3.5f*left); landSkin.SetColor("_Color",near?Mint:Gold); }
        bool guard=sim.mode==Mode.Guard && sim.shotLive, gold=sim.gold; float t=guard?sim.shotTime-sim.shotT:gold?sim.GoldLeft:9; if(guard) { landing.localPosition=At(sim.shotX,sim.shotY,15.0f); landing.localRotation=Q.Euler(-90,0,0); landing.localScale=V.one*1.3f; landSkin.SetColor("_Color",Mathf.Abs(sim.bx-sim.shotX)<1.1f*sim.wide?Mint:Red); }
        bool ring=guard && Mathf.Abs(sim.bx-sim.shotX)<1.4f*sim.wide || gold; ringIn.gameObject.SetActive(ring); ringOut.gameObject.SetActive(ring && t<1.2f); if(ring) { var c=guard?At(sim.bx,.95f,14.6f):At(sim.bx,.9f,sim.bz+.5f); ringIn.localPosition=ringOut.localPosition=c; ringIn.rotation=ringOut.rotation=view.transform.rotation; ringIn.localScale=V.one*1.25f; ringOut.localScale=V.one*(1.25f+Mathf.Max(0,t-.08f)*3.6f); bool now=t<(guard?.24f:CupSim.Window+.05f)*sim.grace; hotSkin.SetColor("_Color",now?Mint:new Color(1,1,1,.6f)); ringSkin.SetColor("_Color",now?Mint:Gold); }
        bool lane=sim.slamLeft>0 || sim.mode==Mode.Fight && false; laneCard.gameObject.SetActive(lane); if(lane) { laneCard.localPosition=At(sim.slamX,.04f,5.5f); laneCard.localScale=At(1.9f,1,16); laneSkin.SetFloat("_Fill",.5f); laneSkin.SetFloat("_Line",.9f); }
        slammer.gameObject.SetActive(sim.slamLeft>0 || sim.slamHold>0 || slam>0); if(sim.slamLeft>0) slam=1; else if(sim.slamHold<=0) slam=Mathf.MoveTowards(slam,0,dt*2); float lift=sim.slamLeft>0?Mathf.Lerp(72,84,Mathf.Clamp01(1.2f-sim.slamLeft))+4*Mathf.Sin(age*30)*(sim.slamLeft<.45f?1:0):sim.slamHold>0?Mathf.Max(0,(sim.slamHold-.40f)*840):0; slammer.localPosition=At(Mathf.Lerp(sim.kingX,sim.slamX,.85f),.35f,14.6f); slammer.localRotation=Q.Euler(lift,0,0); slammer.localScale=V.one*(sim.slamLeft>0||sim.slamHold>0?1:Mathf.Max(.01f,slam));
    }
    void Targets(float dt)
    {
        int sh=0,ar=0,li=0; bool ring=false; for(int i=0;i<sim.marks.Length;i++) { ref var m=ref sim.marks[i]; if(m.kind==MarkKind.Hole) { lidPop[li]=Mathf.MoveTowards(lidPop[li],m.done?1:0,dt*5); lids[li].localPosition=At(m.x,m.y,15.72f); lids[li].localScale=V.one*Mathf.Max(.001f,lidPop[li]*(1+.3f*Mathf.Sin(lidPop[li]*Mathf.PI))); li++; continue; } if(m.done) continue; if(m.kind==MarkKind.Ring) { ring=!sim.ringed; star.localPosition=At(m.x,m.y+.08f*Mathf.Sin(age*2),m.z); star.localRotation=Q.Euler(0,Mathf.Atan2(sim.aimX-sim.spotX,sim.aimZ-sim.spotZ)*Mathf.Rad2Deg,age*30); star.localScale=V.one*(m.r/1.12f); continue; } var t=m.kind==MarkKind.Armor?armors[ar++]:shields[sh++]; t.gameObject.SetActive(true); t.localPosition=At(m.x,m.y+.05f*Mathf.Sin(age*2.4f+i),m.z); t.localScale=V.one*(m.r/.80f); t.localRotation=Q.Euler(0,(sim.part==Part.Save?180:0)+12*Mathf.Sin(age*1.7f+i),0); }
        for(;sh<4;sh++) shields[sh].gameObject.SetActive(false); for(;ar<4;ar++) armors[ar].gameObject.SetActive(false); for(int i=li;i<4;i++) { lidPop[i]=0; lids[i].localScale=V.one*.001f; } star.gameObject.SetActive(ring); board.gameObject.SetActive(sim.part==Part.Storm);
        for(int i=0;i<8;i++) { ref var b=ref sim.balls[i]; purples[i].gameObject.SetActive(b.on); if(b.on) { purples[i].localPosition=At(b.x,b.y+(b.wait>0?.4f:0),b.z); purples[i].localRotation=Q.Euler(-age*420,0,0); purples[i].localScale=V.one*(b.wait>0?1.25f-b.wait:1); if(b.wait<=0 && Random.value<.4f) Burst(mist,transform.TransformPoint(purples[i].localPosition),1); } }
    }
    void Birds(float dt)
    {
        int n=0,tw=0,am=0,gl=0; for(int i=0;i<sim.blocks.Length;i++)
        {
            ref var b=ref sim.blocks[i]; if(b.kind==BlockKind.Cone) { towers[tw].gameObject.SetActive(true); towers[tw].localPosition=At(b.x,0,b.z); towers[tw].localRotation=Q.Euler(1.4f*Mathf.Sin(age*2+i),14*i,1.6f*Mathf.Sin(age*1.6f+i)); tw++; continue; } if(b.kind==BlockKind.Arm) { arms[am].gameObject.SetActive(true); arms[am].localPosition=At(b.x,0,b.z); arms[am].localRotation=Q.Euler(5*Mathf.Sin(age*2.1f+i),30*Mathf.Sin(age+i),6*Mathf.Sin(age*1.7f+i)); am++; continue; } if(b.kind==BlockKind.Glove) { gloves[gl].gameObject.SetActive(true); gloves[gl].localPosition=At(b.x,b.y,b.z); gloves[gl].localScale=V.one*1.15f; gl++; continue; }
            while(birds.Count<=n) birds.Add(Penguin(false,false)); var q=birds[n++]; bool keep=b.kind==BlockKind.Keeper; Dress(q,keep,sim.part==Part.Storm); bool striking=sim.mode==Mode.Guard; Stand(q,At(b.x,b.y,b.z),b.fallen,b.spin,dt,sim.part==Part.Save?(striking?1:0):0,striking && i==sim.striker?1-Mathf.Clamp01(sim.tell/.5f):0,keep);
        }
        for(int i=n;i<birds.Count;i++) if(birds[i].root.gameObject.activeSelf) birds[i].root.gameObject.SetActive(false); for(;tw<3;tw++) towers[tw].gameObject.SetActive(false); for(;am<5;am++) arms[am].gameObject.SetActive(false); for(;gl<5;gl++) gloves[gl].gameObject.SetActive(false);
        for(int i=0;i<5;i++) { ref var s=ref sim.slides[i]; var q=sliders[i]; if(q.root.gameObject.activeSelf!=s.on) q.root.gameObject.SetActive(s.on); if(!s.on) continue; Dress(q,false,false); float warn=s.wait>0?1:0; q.root.localPosition=At(s.x+(warn>0?s.dir*-.3f:0),.30f+(warn>0?.12f*Mathf.Abs(Mathf.Sin(age*16)):0),s.z); q.root.localRotation=Q.Euler(0,s.dir>0?-90:90,0); q.body.localPosition=V.up*-.0f+V.forward*.8f; q.body.localRotation=Q.Euler(-84,0,6*Mathf.Sin(age*20)); for(int k=0;k<2;k++) { q.flip[k].localRotation=Q.Euler(0,0,(k==0?1:-1)*(60+18*Mathf.Sin(age*24))); q.foot[k].localPosition=At(k==0?.19f:-.19f,.1f,.95f); q.foot[k].localRotation=Q.Euler(70,0,0); } if(warn<=0 && Random.value<.7f) Burst(grass,transform.TransformPoint(At(s.x-s.dir*.4f,.1f,s.z)),2); }
    }
    void Dress(Bird q,bool keeper,bool wet) { if(!q.root.gameObject.activeSelf) { q.root.gameObject.SetActive(true); q.fall=0; q.body.localRotation=Q.identity; q.body.localPosition=V.zero; } if(q.cap.gameObject.activeSelf!=keeper) { q.cap.gameObject.SetActive(keeper); q.mitt[0].gameObject.SetActive(keeper); q.mitt[1].gameObject.SetActive(keeper); } if(q.brolly.gameObject.activeSelf!=wet) q.brolly.gameObject.SetActive(wet); }
    void Stand(Bird q,V p,float fallen,float spin,float dt,float away,float ready,bool keeper)
    {
        float hop=p.y; if(fallen>=0) { float t=fallen; q.root.localPosition=At(p.x+spin*2.4f*t,Mathf.Max(0,5.2f*t-6.5f*t*t)*(t<.8f?1:0)+(t>=.8f?.25f*Mathf.Abs(Mathf.Sin(t*9))*Mathf.Exp(-(t-.8f)*4):0),p.z+1.6f*Mathf.Min(t,.8f)); q.body.localRotation=Q.Euler(-86*Mathf.Clamp01(t*3),0,-spin*420*Mathf.Min(t,.8f)); q.flip[0].localRotation=Q.Euler(0,0,70+30*Mathf.Sin(age*30)); q.flip[1].localRotation=Q.Euler(0,0,-70-30*Mathf.Sin(age*30)); return; }
        float run=(p-q.at).magnitude/Mathf.Max(dt,.001f); q.at=p; float walk=Mathf.Clamp01(run*.5f), s=Mathf.Sin(age*9+q.seed); q.root.localPosition=p+V.up*(.05f*Mathf.Abs(s)*walk); float dx=sim.x-p.x,dz=sim.z-p.z, yaw=Mathf.Clamp(Mathf.DeltaAngle(0,Mathf.Atan2(-dx,-dz)*Mathf.Rad2Deg),-179,179); if(away>0) yaw=ready>0?180:180; q.look=Mathf.LerpAngle(q.look,yaw,1-Mathf.Exp(-7*dt)); q.root.localRotation=Q.Euler(0,q.look,0); q.body.localPosition=ready>0?V.forward*.0f+V.up*(.10f*Mathf.Abs(Mathf.Sin(age*15))):V.zero; q.body.localRotation=Q.Euler(ready>0?14*Mathf.Sin(age*15):0,0,5*s*walk+2*Mathf.Sin(age*1.9f+q.seed));
        for(int k=0;k<2;k++) { float m=k==0?1:-1; q.flip[k].localRotation=Q.Euler(0,0,m*(hop>.02f?70:keeper?38+14*Mathf.Sin(age*5+k):8+8*Mathf.Sin(age*3+k+q.seed)+26*ready)); if(keeper) q.mitt[k].localPosition=At(m*(.86f+.05f*Mathf.Sin(age*5+k)),1.05f+.22f*Mathf.Sin(age*5+k*2),-.12f); q.foot[k].localPosition=At(m*.19f,.14f+(hop>.02f?-.04f:.08f*Mathf.Max(0,s*m)*walk),0); q.foot[k].localRotation=Q.Euler(hop>.02f?32:0,0,0); }
    }
    void Passing(float dt)
    {
        bool on=sim.part==Part.Rush && !free; if(passer.gameObject.activeSelf!=on) passer.gameObject.SetActive(on); if(!on) return; var at=At(sim.fromX,0,sim.fromZ); passer.localPosition=at-At(Mathf.Sign(sim.fromX)*-.2f,0,.5f); passer.localRotation=Q.Euler(0,sim.fromX>0?80:-80,0); float k=Mathf.Clamp01(passerKick*3), swing=k<1?Mathf.Sin(k*Mathf.PI):0; pLeg[0].localRotation=Q.Euler(80*swing,0,0); for(int i=0;i<2;i++) pArm[i].localRotation=Q.Euler(passerKick>.4f?-150+20*Mathf.Sin(age*9+i):-40*swing,0,0); passer.localPosition+=V.up*(passerKick>.4f?.10f*Mathf.Abs(Mathf.Sin(age*6)):0);
    }
    void Weather(float dt)
    {
        bool wet=hour==4; float w=sim.part==Part.Storm?sim.wind:0; gust=Mathf.Lerp(gust,w,1-Mathf.Exp(-3*dt)); if(wet && dt>0) { var c=view.transform; int n=Mathf.CeilToInt(620*dt*2.4f); for(int i=0;i<n;i++) { var e=new ParticleSystem.EmitParams{position=c.position+c.forward*Random.Range(3f,26f)+c.right*Random.Range(-17f,17f)+V.up*Random.Range(-1f,11f),velocity=new V(gust*1.6f,-23,0)}; rain.Emit(e,1); } if(Random.value<dt*60) Burst(splash,World(Random.Range(-9f,9f)+sim.spotX*.5f,.05f,sim.spotZ+Random.Range(1f,14f)),2); }
        float blow=Mathf.Clamp(Mathf.Abs(gust)/6,.08f,1); foreach(var k in new[]{sock,sock2}) k.localRotation=Q.Euler(0,gust<-.1f?180:0,Mathf.Lerp(-72,-4,blow)+6*Mathf.Sin(age*(5+7*blow))); foreach(var c in cloths) c.localRotation=Q.Euler(0,gust<-.1f?180+10*Mathf.Sin(age*9):20*Mathf.Sin(age*2)*(1-blow)+10*Mathf.Sin(age*9)*blow,0);
    }
    /// 觀眾：平常小小晃，進球時整片跳起來，還會一區接一區做波浪。
    void Watch(float dt)
    {
        float up=Mathf.Clamp01(Mathf.Max(.10f,cheer)); var eyeAt=view.transform.localPosition; var fw=transform.InverseTransformDirection(view.transform.forward); for(int i=0;i<crowd.Count;i++) { var f=crowd[i]; if(V.Dot(f.at-eyeAt,fw)<0) continue; float wave=Mathf.Clamp01(1-Mathf.Abs(Mathf.Repeat(age*11-f.at.x+f.at.z,110)-12)/3.4f)*(sim.part==Part.King?1:.7f), j=Mathf.Abs(Mathf.Sin(age*(4.4f+f.seed*.12f)*(.6f+up*.7f)+f.seed*3)); f.t.localPosition=f.at+V.up*(.40f*up*j+.42f*wave); f.t.localRotation=Q.Euler(0,f.yaw+9*Mathf.Sin(age*1.3f+f.seed),7*up*Mathf.Sin(age*5+f.seed*2)); }
        foreach(var (t,seed) in flags) t.localRotation=Q.Euler(0,0,(14+22*up)*Mathf.Sin(age*(2.2f+2.2f*up)+seed));
    }
}
}
