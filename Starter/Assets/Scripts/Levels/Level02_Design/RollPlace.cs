using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using N3 = System.Numerics.Vector3;
using NQ = System.Numerics.Quaternion;

namespace MingChuan.Level02_Design
{
/// 設計大樓的樣子：同一個空間裡有桌面、工作室與畫廊、前庭。規則在 RollSim，這裡只負責把它畫出來。
/// 世界以公尺為準，整個關卡放在 root 底下；球每大一倍，root 就縮小一半，鏡頭跟著縮，畫面完全一樣，
/// 但陰影、遠近裁切與精度永遠是同一個舒服的範圍，四公分和四公尺都清楚。
internal sealed class RollPlace : PaintedStage
{
    static readonly V Anchor=new(-1800,150,-2400);
    internal static readonly Color Magenta=new(.87f,.17f,.50f), Gold=new(1,.76f,.24f);
    internal static V U(N3 v) => new(v.X,v.Y,v.Z); internal static Q U(NQ q) => new(q.X,q.Y,q.Z,q.W); internal static N3 S(V v) => new(v.x,v.y,v.z);

    sealed class Mold { internal Mesh mesh; internal Q turn; internal V size; }
    readonly Dictionary<string,Mold> molds=new();
    internal RollSim sim; internal Transform root; Transform ball; internal RollFox fox; internal Camera view;
    Material wall, room, loose, worn, ghost; readonly Transform[] cores=new Transform[4]; readonly float[] coreGrow=new float[4];
    sealed class Actor { internal RollThing thing; internal Transform at; internal MeshRenderer skin; internal RollState shown=(RollState)99; internal float pop,far; internal bool seen=true,solid,cast; internal Mold mold; internal V home; internal Q rest; }
    readonly List<Actor> actors=new(); readonly List<Actor> live=new(); int sweep; float worldScale; float shownRadius=-1;
    readonly Dictionary<string,Transform> sets=new(); float doorOpen; Transform arrow; Material arrowSkin; internal float arrowShow;
    readonly List<(Transform t,Material m,V at,float size,int group,float seed)> fog=new(); readonly float[] fogLeft={1,1,1};
    ParticleSystem dust, sparks, confetti, mist; float age, mend; internal float mendGoal; internal bool ending; V endSpot; float endClock;
    // 鏡頭：偏角、俯角、遠近，都以球的大小為單位
    internal float yaw, yawGoal, pitch=27, far=4.2f, zoom=1, kick; internal bool held; float reach=1; V focus; V eyeAt; Q eyeTurn; internal float blend=1;

    // ---------------------------------------------------------------- 搭景
    static RollLayout layout; internal static RollLayout Layout() => layout??=JsonUtility.FromJson<RollLayout>(Resources.Load<TextAsset>("RollLayout").text);

    Material Surface(float cut,float grain,float lift=0)
    {
        var m=Keep(new Material(Resources.Load<Shader>("LibraryRoll"))); m.SetTexture("_Tiles",Resources.Load<Texture2DArray>("LibRollTiles")); m.SetTexture("_Print",Resources.Load<Texture2D>("LibRollPrint")); m.SetFloat("_Cut",cut); m.SetFloat("_Grain",grain); m.SetFloat("_Lift",lift); return m;
    }
    void Melt(string box)
    {
        foreach(var f in Resources.Load<GameObject>(box).GetComponentsInChildren<MeshFilter>()) molds[f.name]=new Mold{mesh=f.sharedMesh,turn=Q.Euler(0,180,0)*f.transform.rotation,size=f.transform.lossyScale};
    }
    internal (Transform t,MeshRenderer r) Cast(string name,Transform parent,Material m,bool shadow=true)
    {
        var k=molds[name]; var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)); g.transform.SetParent(parent,false); g.transform.localRotation=k.turn; g.transform.localScale=k.size; g.GetComponent<MeshFilter>().sharedMesh=k.mesh; var r=g.GetComponent<MeshRenderer>(); r.sharedMaterial=m; r.shadowCastingMode=shadow?ShadowCastingMode.On:ShadowCastingMode.Off; r.lightProbeUsage=LightProbeUsage.Off; r.reflectionProbeUsage=ReflectionProbeUsage.Off; return (g.transform,r);
    }
    internal Material Worn => worn;

    internal void Build(RollSim s)
    {
        sim=s; soft=Resources.Load<Texture2D>("LibSoft"); transform.position=Anchor; root=Group("Metres",V.zero); wall=Surface(1,1); room=Surface(1,1,.20f); loose=Surface(0,1); worn=Surface(0,0); ghost=Surface(1,0);
        foreach(var b in new[]{"RollDesk","RollStudio","RollYard","RollPlace","RollFox"}) Melt(b);
        foreach(var n in new[]{"Floor","Walls","Roof","Front","DoorL","DoorR","Facade","Ground","Around"}) sets[n]=Cast(n,root,n is "Walls" or "Roof"?room:wall,n is "Front" or "DoorL" or "DoorR").t;
        // 門片的原點在自己中央，其他都在世界原點
        sets["DoorL"].localPosition=new V(-1.35f,0,10.15f); sets["DoorR"].localPosition=new V(1.35f,0,10.15f);
        var sky=Cast("SkyDome",root,Paint("LibRollSky"),false).r; sky.receiveShadows=false; var sm=Own(Paint("LibRollSky")); sm.SetFloat("_Emit",1.0f); sm.SetFloat("_Rim",0); sm.SetFloat("_Spec",0); sm.GetTexture("_BaseMap").wrapMode=TextureWrapMode.Repeat; sky.sharedMaterial=sm; skySkin=sm;
        ball=Group("Ball",V.zero,root); for(int i=0;i<4;i++) { cores[i]=Group("Core "+i,V.zero,ball); Cast("Core"+i,cores[i],worn); }
        foreach(var t in sim.world.things)
        {
            var k=molds[t.kind.name]; var (g,r)=Cast(t.kind.name,root,loose); var a=new Actor{thing=t,at=g,skin=r,mold=k,rest=k.turn,cast=true}; actors.Add(a); g.localScale=k.size*t.kind.scale;
        }
        fox=new RollFox(); fox.Build(this); Mists();
        arrowSkin=Guide(2,new Color(1,.36f,.66f,1),Resources.Load<Texture2D>("LibWordArrow")); arrowSkin.SetFloat("_ZTest",8); arrowSkin.renderQueue=3100; arrow=Card("Arrow",Square(1),arrowSkin,root).transform; arrow.gameObject.SetActive(false);
        dust=Puff("Dust",new Color(1,.96f,.88f,.75f),"LibSoft",-.02f); sparks=Puff("Sparks",new Color(1,.62f,.82f,1),"LibStar",.10f); mist=Puff("Mist",new Color(.62f,.30f,.92f,.7f),"LibSoft",-.05f); confetti=Puff("Confetti",Color.white,"LibStar",.30f);
        var main=confetti.main; var gr=new Gradient{mode=GradientMode.Fixed}; gr.SetKeys(new[]{new GradientColorKey(new Color(.95f,.25f,.58f),.25f),new GradientColorKey(new Color(1,.62f,.80f),.45f),new GradientColorKey(new Color(1,.80f,.24f),.65f),new GradientColorKey(new Color(.30f,.84f,.80f),.82f),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,1)}); main.startColor=new ParticleSystem.MinMaxGradient(gr){mode=ParticleSystemGradientMode.RandomColor};
        view=View("Roll view",50,6000,"RollGrade"); view.backgroundColor=new Color(.72f,.86f,.94f); view.nearClipPlane=SystemInfo.usesReversedZBuffer?.08f:.3f;      // OpenGL ES 的深度精度差；球在畫面上永遠是半公尺到一公尺大，鏡頭不會更近
        Snap(); Tick(0);
    }
    Material skySkin;

    Material Guide(float mode,Color color,Texture mask=null) { var m=Keep(new Material(Resources.Load<Shader>("LibraryGuide"))); m.SetFloat("_Mode",mode); m.SetColor("_Color",color); if(mask) m.SetTexture("_BaseMap",mask); return m; }
    ParticleSystem Puff(string name,Color color,string mask,float gravity)
    {
        var p=Puffs(name,color,.8f,1,1,gravity,mask); p.transform.SetParent(root,false); p.transform.localPosition=V.zero; p.transform.localScale=V.one; var m=p.main; m.simulationSpace=ParticleSystemSimulationSpace.Local; m.scalingMode=ParticleSystemScalingMode.Hierarchy; m.maxParticles=500; p.GetComponent<ParticleSystemRenderer>().sharedMaterial=Guide(2,color,Resources.Load<Texture2D>(mask)); return p;
    }
    /// 位置與大小都用公尺；size 是最大顆的直徑，speed 是每秒幾公尺。
    static void Spray(ParticleSystem p,V at,int n,float size,float speed,float life,V lean=default)
    {
        for(int i=0;i<n;i++) p.Emit(new ParticleSystem.EmitParams{position=at+Random.insideUnitSphere*size*.4f,velocity=(Random.onUnitSphere+lean)*speed*Random.Range(.35f,1f),startSize=size*Random.Range(.35f,1f),startLifetime=life*Random.Range(.55f,1f),rotation=Random.Range(0,360f)},1);
    }

    void Mists()
    {
        var quad=Square(1); void Put(int g,float x,float y,float z,float size) { var m=Guide(4,new Color(.44f,.20f,.70f,.5f),soft); m.renderQueue=2990+g; fog.Add((Card("Purple fog",quad,m,root).transform,m,new V(x,y,z),size,g,x*1.7f+z)); }
        Put(0,-8.2f,2.9f,-7.2f,3.4f); Put(0,-4.9f,3.4f,-7.5f,3.0f); Put(0,7.6f,3.2f,-7.2f,3.6f); Put(0,2.8f,3.7f,-7.5f,2.6f); Put(1,-8.3f,3.3f,8.8f,3.4f); Put(1,8.3f,3.3f,8.8f,3.4f); Put(1,-4.4f,4.0f,9.6f,2.8f); Put(1,4.4f,4.0f,9.6f,2.8f);
        for(int i=0;i<9;i++) { float a=i*Mathf.PI*2/9; Put(2,Mathf.Cos(a)*7.5f,2.6f+(i%3)*2.2f,43+Mathf.Sin(a)*7.5f,9+i%3*2); }
        Put(2,-22,5,60,15); Put(2,22,5,60,15); Put(2,-24,4,30,11); Put(2,24,4,34,11); Put(2,0,9.6f,43,10);
    }

    // ---------------------------------------------------------------- 尺度
    /// 球每大一倍就換一次比例，讓球在引擎裡永遠是 1 到 2 個單位。
    void Rescale(V ballAt)
    {
        float want=Mathf.Pow(2,-Mathf.Floor(Mathf.Log(Mathf.Max(.02f,sim.Size),2))); if(ending) want=Mathf.Min(want,worldScale); if(Mathf.Approximately(want,worldScale)) return;
        worldScale=want; root.localScale=V.one*want; root.localPosition=-ballAt*want;
    }
    internal V World(V metre) => root.TransformPoint(metre);

    // ---------------------------------------------------------------- 每一格
    internal void Tick(float dt)
    {
        age+=dt; float b=sim.frozen?1:sim.Blend; var p=V.Lerp(U(sim.was),U(sim.pos),b); if(ending) p=EndBall(dt,p); Rescale(p); float r=sim.radius;
        ball.localPosition=p; if(!ending) ball.localRotation=Q.Slerp(U(sim.rotWas),U(sim.rot),b); Crust(r); Things(dt,p,r); Doors(dt);
        var push=U(sim.push); fox.Tick(this,p,r,push,dt); Eye(dt,p,r); Air(p);
        var w=World(p); Shader.SetGlobalVector("_RollBall",new Vector4(w.x,w.y,w.z,r*worldScale)); var o=root.position; Shader.SetGlobalVector("_RollRoot",new Vector4(o.x,o.y,o.z,worldScale)); mend=Mathf.MoveTowards(mend,mendGoal,dt*.7f); Shader.SetGlobalFloat("_RollMend",mend);
        foreach(var (t,m,at,size,g,seed) in fog)
        {
            float left=fogLeft[g]=Mathf.MoveTowards(fogLeft[g],g<sim.stage||mendGoal>0?0:1,dt/14); bool on=left>.01f; if(t.gameObject.activeSelf!=on) t.gameObject.SetActive(on); if(!on) continue;
            t.localPosition=at+new V(Mathf.Sin(age*.35f+seed)*size*.06f,Mathf.Sin(age*.5f+seed*2)*size*.03f+(1-left)*size*.5f,0); t.rotation=view.transform.rotation; t.localScale=V.one*size*(1+.07f*Mathf.Sin(age*.6f+seed)+(1-left)*.6f); var c=m.GetColor("_Color"); c.a=.62f*left; m.SetColor("_Color",c);
        }
        arrow.gameObject.SetActive(arrowShow>0); if(arrowShow>0) { var g=Way(p); float up=Mathf.Clamp(sim.Size*.8f,.10f,1.7f); arrow.localPosition=g+V.up*(up*1.1f+up*.22f*Mathf.Abs(Mathf.Sin(age*3.4f))); arrow.rotation=view.transform.rotation*Q.Euler(0,0,180); arrow.localScale=V.one*up*1.2f; }
    }
    /// 現在該往哪裡去。
    internal V Way(V p) => sim.stage==0?new V(-2.5f,.95f,-4.45f):sim.stage==1?new V(0,.6f,9.9f):U(sim.world.things[sim.world.data.sculpture].pos)+V.up*8.2f;

    /// 球心由紙團開始，撿得多了外面長出一層文具、畫材、校園裡的東西；真正撿到的都黏在最外面。
    void Crust(float r)
    {
        float d=r*2; for(int i=0;i<4;i++)
        {
            float g=i==0?1:Mathf.SmoothStep(0,1,Mathf.InverseLerp(i==1?.05f:i==2?.24f:1.25f,i==1?.075f:i==2?.36f:1.9f,d)); coreGrow[i]=g; bool over=i<3 && Grown(i+1,d); bool on=g>.01f && !over; if(cores[i].gameObject.activeSelf!=on) cores[i].gameObject.SetActive(on); if(on) cores[i].localScale=V.one*r*(i==0?.97f:Mathf.Lerp(.80f,.955f,g));
        }
    }
    static bool Grown(int i,float d) => d>(i==1?.076f:i==2?.361f:1.91f);

    void Things(float dt,V p,float r)
    {
        bool grew=Mathf.Abs(r-shownRadius)>r*.0015f; if(grew) shownRadius=r; var eye=root.InverseTransformPoint(view.transform.position); float yawNow=view.transform.eulerAngles.y; float d=r*2; int n=actors.Count;
        for(int i=0;i<n;i++)
        {
            var a=actors[i]; var t=a.thing; bool fresh=a.shown!=t.state;
            if(fresh)
            {
                a.shown=t.state; bool gone=t.state is RollState.Buried or RollState.Gone; if(a.at.gameObject.activeSelf==gone) a.at.gameObject.SetActive(!gone); if(gone) continue;
                a.at.SetParent(t.state==RollState.Stuck?ball:root,false); a.skin.enabled=a.seen=true; a.solid=false; a.skin.sharedMaterial=t.state==RollState.Stuck?worn:loose; if(t.state==RollState.Stuck) a.pop=1;
            }
            if(t.state==RollState.Buried || t.state==RollState.Gone) continue; float k=t.kind.scale;
            if(t.state==RollState.Stuck)
            {
                if(a.pop>0) a.pop=Mathf.Max(0,a.pop-dt*5.5f); else if(!fresh && !grew) continue; var turn=U(t.turn); var mid=U(t.dir)*(r*.93f+t.rise); float s=1+.35f*Mathf.Sin(a.pop*Mathf.PI)*a.pop; a.at.localRotation=turn*a.rest; a.at.localPosition=mid-turn*(U(t.Center)*s); a.at.localScale=a.mold.size*(k*s); if(fresh) a.skin.shadowCastingMode=ShadowCastingMode.On; continue;
            }
            // 遠到只剩幾個像素的不畫，小東西也不投影
            if(fresh || (i+sweep)%6==0)
            {
                float away=(U(t.pos)-eye).magnitude; a.far=away; bool seen=t.size>away*.0052f && !(t.stage==2 && sim.stage==0 && t.size<.8f); if(seen!=a.seen) { a.seen=seen; a.skin.enabled=seen; } bool cast=t.size>away*.016f && away*worldScale<54; if(cast!=a.cast) { a.cast=cast; a.skin.shadowCastingMode=cast?ShadowCastingMode.On:ShadowCastingMode.Off; }
                bool solid=t.Need>d; if(solid!=a.solid) { a.solid=solid; a.skin.sharedMaterial=solid?(t.path!=null?ghost:wall):loose; }
            }
            if(!a.seen && !fresh) continue; bool moving=t.path!=null || t.state==RollState.Falling || t.jolt>0 || t.kind.paper>0 && a.far<d*40;
            if(!moving && !fresh && a.home==U(t.pos)) continue; a.home=U(t.pos); float yaw=t.yaw; Q lean=Q.identity;
            if(t.kind.paper>0) { yaw=yawNow; lean=Q.Euler(0,0,(t.path!=null&&t.wait<=0?5:1.6f)*Mathf.Sin(age*(t.path!=null?9:2)+t.index)); }
            else if(t.path!=null && t.kind.name is "pigeon" or "ladybug" or "cat" or "robot" or "windcar") lean=Q.Euler(0,0,4*Mathf.Sin(age*13+t.index));
            if(t.jolt>0) lean*=Q.Euler(10*t.jolt*Mathf.Sin(t.jolt*34),0,14*t.jolt*Mathf.Sin(t.jolt*41)); if(t.state==RollState.Falling) lean*=Q.Euler(t.fly*520,t.fly*300,0);
            a.at.localRotation=Q.Euler(0,yaw,0)*lean*a.rest; a.at.localPosition=a.home+(t.path!=null&&t.wait<=0&&t.kind.paper>0?V.up*.05f*Mathf.Abs(Mathf.Sin(age*9+t.index)):V.zero); a.at.localScale=a.mold.size*k;
        }
        sweep++;
    }

    void Doors(float dt)
    {
        var e=root.InverseTransformPoint(view.transform.position); bool open=sim.stage==1 && sim.Size>=sim.world.data.goals[1] || sim.stage==2 && e.z<11.2f; doorOpen=Mathf.MoveTowards(doorOpen,open?1:0,dt*.8f); float s=Mathf.SmoothStep(0,1,doorOpen)*2.62f; sets["DoorL"].localPosition=new V(-1.35f-s,0,10.15f); sets["DoorR"].localPosition=new V(1.35f+s,0,10.15f);
        bool inside=e.z<10.4f; Show("Roof",inside); Show("Facade",!inside); Show("Walls",inside||doorOpen>0); Show("Floor",inside||doorOpen>0||e.y>0&&sim.stage<2);
    }
    void Show(string n,bool on) { var g=sets[n].gameObject; if(g.activeSelf!=on) g.SetActive(on); }

    /// 天氣隨地點與進度變：室內是天窗的光，前庭是下午；紫霧退掉後變清楚。
    void Air(V p)
    {
        float outside=Mathf.SmoothStep(0,1,Mathf.InverseLerp(8,15,p.z)), haze=sim.stage==0?1:sim.stage==1?.75f:.6f; haze*=1-mend;
        var sky=Color.Lerp(new Color(.40f,.42f,.53f),new Color(.34f,.47f,.64f),outside); var ground=Color.Lerp(new Color(.34f,.27f,.26f),new Color(.30f,.28f,.23f),outside); var far=Color.Lerp(new Color(.86f,.88f,.92f),new Color(.76f,.88f,.95f),outside); var sun=Color.Lerp(new Color(1.14f,.98f,.78f),new Color(1.38f,1.17f,.88f),outside);
        sky=Color.Lerp(sky,new Color(.44f,.36f,.64f),haze*.35f); far=Color.Lerp(far,new Color(.72f,.58f,.90f),haze*.55f); sky=Color.Lerp(sky,new Color(.66f,.48f,.58f),mend*.35f); far=Color.Lerp(far,new Color(1,.80f,.88f),mend*.45f);
        Air(sky,ground,far,(.0012f+.0024f*haze)/worldScale*Mathf.Lerp(2.4f,1,outside),sun,.74f); skySkin.SetColor("_Tint",Color.Lerp(Color.Lerp(Color.white,new Color(.86f,.74f,1),haze*.7f),new Color(1,.88f,.94f),mend*.6f));
    }

    // ---------------------------------------------------------------- 鏡頭
    internal void Look(float x,float y) { yawGoal+=x; pitch=Mathf.Clamp(pitch+y,12,58); }
    internal void Snap() { yaw=yawGoal; focus=U(sim.pos); reach=1; }

    void Eye(float dt,V p,float r)
    {
        float d=r*2; yaw=Mathf.LerpAngle(yaw,yawGoal,1-Mathf.Exp(-14*dt)); focus=V.Lerp(focus,p,1-Mathf.Exp(-16*dt)); if((focus-p).magnitude>r) focus=p+(focus-p).normalized*r; if(dt<=0) focus=p;
        kick=Mathf.MoveTowards(kick,0,dt*1.6f); float dist=d*far*zoom*Mathf.Lerp(1.05f,.86f,Mathf.InverseLerp(.05f,5,d)); var q=Q.Euler(pitch,yaw,0); var aim=focus+V.up*d*.55f; float best=1;
        // 後面有牆就靠近一點，順便抬高；牆以外的東西由材質開洞，不會擋住球
        for(int i=1;i<=14;i++) { var at=aim-q*V.forward*dist*i/14f; if(Blocked(at,d*.10f)) { best=(i-1)/14f; break; } }
        reach=Mathf.Lerp(reach,Mathf.Max(.30f,best),1-Mathf.Exp(-(best<reach?16:4)*dt)); if(dt<=0) reach=Mathf.Max(.3f,best); float lift=Mathf.InverseLerp(.95f,.35f,reach)*20; q=Q.Euler(Mathf.Min(72,pitch+lift),yaw,0); var spot=aim-q*V.forward*dist*reach; float floor=sim.Floor(spot.x,spot.z,spot.y+d)+d*.16f; if(floor>-1 && spot.y<floor) spot.y=floor; if(spot.z<10.2f && spot.y>4.45f) spot.y=4.45f;
        var turn=Q.LookRotation(aim+Q.Euler(0,yaw,0)*V.forward*d*.75f-spot); spot+=V.up*kick*d*.10f*Mathf.Sin(age*52);
        if(blend<1) { spot=V.Lerp(eyeAt,spot,Mathf.SmoothStep(0,1,blend)); turn=Q.Slerp(eyeTurn,turn,Mathf.SmoothStep(0,1,blend)); }
        if(shot.on) { spot=shot.at; turn=Q.LookRotation(shot.look-shot.at); }
        view.transform.SetPositionAndRotation(World(spot),turn);
    }
    (bool on,V at,V look) shot;
    /// 運鏡：給位置和看的地方（公尺）。Release 之後在 blend 走到 1 的時間裡滑回平常的鏡頭。
    internal void Shot(V at,V look) { shot=(true,at,look); eyeAt=at; eyeTurn=Q.LookRotation(look-at); }
    internal void Release() { shot.on=false; blend=0; }

    bool Blocked(V at,float r) { var p=S(at); foreach(var s in sim.world.solids) if(s.wall && !s.off && s.group!="door" && s.box.Touch(p,r,out _,out _)) return true; return false; }
    internal V Facing => Q.Euler(0,yaw,0)*V.forward;
    /// 球在畫面上的位置（像素）與約略半徑。
    internal (Vector2 at,float r) OnScreen() { var c=view.WorldToScreenPoint(ball.position); var e=view.WorldToScreenPoint(ball.position+view.transform.right*sim.radius*worldScale); return (c,Mathf.Abs(e.x-c.x)); }

    // ---------------------------------------------------------------- 效果
    internal void Pop(V at,float power) { float d=sim.Size; if(power>.72f) Spray(sparks,at,5,d*.16f,d*1.6f,.55f,V.up*.6f); else if(power>.45f) Spray(dust,at,2,d*.16f,d*.8f,.35f); }
    internal void Hit(V at,float power) { float d=sim.Size; Spray(dust,at,4+(int)(power*6),d*.26f,d*1.5f,.5f,V.up*.4f); if(power>.6f) Spray(sparks,at,7,d*.15f,d*2.6f,.5f,V.up*.5f); kick=Mathf.Max(kick,.35f*power); }
    internal void Thud(V at,float power) { float d=sim.Size; for(int i=0;i<10;i++) { float a=i*.628f; Spray(dust,at+new V(Mathf.Cos(a),0,Mathf.Sin(a))*d*.35f,1,d*.24f*power,d*.9f,.45f); } kick=Mathf.Max(kick,.3f*power); }
    internal void Cheer(V at,int n,float size) => Spray(confetti,at,n,size,size*7,2.6f,V.up*1.1f);
    internal void Smoke(V at,int n,float size) => Spray(mist,at,n,size,size*1.4f,1.6f,V.up*.3f);

    // ---------------------------------------------------------------- 結尾：雕塑被拔起來，黏上球，慢慢縮進去
    Actor statue; V statueFrom; Q statueTurn;
    internal void End() { ending=true; endClock=0; endSpot=U(sim.pos); statue=actors[sim.world.data.sculpture]; statueFrom=U(statue.thing.pos); statue.thing.state=RollState.Falling; statue.shown=RollState.Falling; statue.at.SetParent(root,false); statue.skin.sharedMaterial=worn; }
    internal float EndClock => endClock;
    V EndBall(float dt,V p)
    {
        endClock+=dt; float r=sim.radius, t=endClock; var dir=statueFrom-endSpot; dir.y=0; dir=dir.sqrMagnitude>.01f?dir.normalized:V.forward; float go=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.5f,1.9f,t)); var to=statueFrom+V.up*r; p=V.Lerp(endSpot,to,go)+V.up*r*.9f*Mathf.Sin(go*Mathf.PI); if(t>2.4f) p+=V.up*r*.10f*Mathf.Abs(Mathf.Sin((t-2.4f)*3.2f));
        ball.localRotation=Q.AngleAxis((go*300+Mathf.Max(0,t-1.9f)*34)*Mathf.Min(1,t)*dt*(t<1.9f?1.2f:1),V.Cross(V.up,dir))*ball.localRotation;
        // 先抖一抖，再被往上拔，最後頭下腳上插在球頂，露出半截
        float shake=t<.5f?1:0, pull=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,1.2f,t)), join=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.0f,2.0f,t)); var up=statueFrom+V.up*(pull*r*2.6f); var top=p+V.up*r*.55f; float s=Mathf.Lerp(1,.50f,join); statue.at.localPosition=V.Lerp(up,top,join)+new V(Mathf.Sin(age*60),0,Mathf.Cos(age*53))*.10f*shake; statue.at.localRotation=Q.Euler(0,t*70*join,16*Mathf.Sin(t*3)*pull)*statue.rest; statue.at.localScale=statue.mold.size*s; return p;
    }
    internal V BallAt => ball.localPosition;

    protected override void OnDestroy() { Shader.SetGlobalFloat("_RollMend",0); base.OnDestroy(); }
    internal int Drawn { get { int n=0; foreach(var a in actors) if(a.at.gameObject.activeSelf && a.skin.enabled) n++; return n; } }
}
}
