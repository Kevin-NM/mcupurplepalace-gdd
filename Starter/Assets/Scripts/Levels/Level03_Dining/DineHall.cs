using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;

namespace MingChuan.Level03_Dining
{
/// 第二餐廳：四條長吧台橫在畫面上，廚師在右邊，客人從左邊的門簾進來。規則在 DineSim，這裡只負責把它畫出來。
/// 吧台外側（遠的那半）是送出去的滑道，內側（靠鏡頭那半）是空碗回來的滑道。
internal sealed class DineHall : PaintedStage
{
    internal static readonly Color Orange=new(.94f,.48f,.10f), Red=new(.86f,.20f,.15f), Teal=new(.10f,.50f,.50f), Gold=new(1,.76f,.28f);
    static readonly float[] RowZ={3.9f,1.3f,-1.3f,-3.9f}; internal const float Top=.875f, Out=.285f, Back=-.285f, Behind=.98f;
    static readonly string[] Names={"Rabbit","Penguin","Panda","Hamster","Frog","Dog","Cat"}, Dishes={"DishRice","DishNoodle","DishTea"}, Empties={"EmptyRice","EmptyNoodle","EmptyTea"};

    sealed class Mold { internal Mesh mesh; internal Material[] skins; internal Q turn; internal V size, home; }
    readonly Dictionary<string,Mold> molds=new(); readonly Dictionary<string,Stack<Transform>> spare=new();
    internal DineSim sim; internal Camera view; internal DineCook cook; internal ParticleSystem dust, sparks, confetti, steam, crumbs, mist;
    readonly Dictionary<int,DineGuest> guests=new(); readonly List<DineGuest> loose=new(), crowd=new(); readonly Dictionary<string,Stack<DineGuest>> rest=new(); readonly HashSet<int> alive=new(); readonly List<int> gone=new();
    sealed class Slider { internal Transform t, streak; internal string part; internal float age, spin; internal bool seen; }
    readonly Dictionary<int,Slider> plates=new(), bowls=new(); readonly Stack<Transform> streaks=new();
    readonly Transform[] covers=new Transform[4]; readonly float[] coverFly={-1,-1,-1,-1}; readonly bool[] shut=new bool[4];
    readonly Transform[] norens=new Transform[4]; readonly float[] norenPush=new float[4], norenSpeed=new float[4]; Transform lamp; Material lampSkin; readonly Transform[] alarms=new Transform[4]; readonly Material[] alarmSkins=new Material[4];
    internal Material[] order, orderDue; internal Material tick, hot; internal Mesh[] cells;
    readonly List<(Transform t,Material m,V at,float size,int group,float seed)> fog=new(); readonly float[] fogLeft={1,1,1,1,1}; internal int cleared; float mend; internal float mendGoal, age, kick; Material streakSkin;
    sealed class Bit { internal Transform t; internal string part; internal V speed, turn; internal float left; } readonly List<Bit> bits=new();
    // 鏡頭：看哪裡、多遠、俯角、偏角。每一段依吧台數量決定，失誤時往出事的地方靠一點
    internal V look, lookGoal; internal float far=20, farGoal=20, pitch=47, pitchGoal=47, turn, turnGoal, follow=3; V punchAt; float punch;

    // ---------------------------------------------------------------- 模型
    void Melt(string box)
    {
        var flip=Q.Euler(0,180,0); foreach(var f in Resources.Load<GameObject>(box).GetComponentsInChildren<MeshFilter>())
        {
            var m=f.GetComponent<MeshRenderer>().sharedMaterials; var p=new Material[m.Length]; for(int i=0;i<m.Length;i++) p[i]=Paint(m[i].name); molds[f.name]=new Mold{mesh=f.sharedMesh,skins=p,turn=flip*f.transform.rotation,size=f.transform.lossyScale,home=flip*f.transform.position};
        }
    }
    /// 一個零件：外面的支點沒有旋轉，方便用關卡座標操作。mirror 是左右對稱的另一邊。
    internal Transform Part(string name,Transform parent,bool mirror=false,bool shadow=true)
    {
        var k=molds[name]; var pivot=new GameObject(name).transform; pivot.SetParent(parent,false); pivot.localPosition=new V(mirror?-k.home.x:k.home.x,k.home.y,k.home.z); if(mirror) pivot.localScale=new V(-1,1,1);
        var g=new GameObject("Paint",typeof(MeshFilter),typeof(MeshRenderer)).transform; g.SetParent(pivot,false); g.localRotation=k.turn; g.localScale=k.size; g.GetComponent<MeshFilter>().sharedMesh=k.mesh; var r=g.GetComponent<MeshRenderer>(); r.sharedMaterials=k.skins; r.shadowCastingMode=shadow?ShadowCastingMode.On:ShadowCastingMode.Off; r.lightProbeUsage=LightProbeUsage.Off; r.reflectionProbeUsage=ReflectionProbeUsage.Off; return pivot;
    }
    internal V Home(string name) => molds[name].home;
    /// 用完會還回來的東西：盤子、碗、碎片。
    internal Transform Borrow(string name,Transform parent)
    {
        if(!spare.TryGetValue(name,out var s)) spare[name]=s=new(); var t=s.Count>0?s.Pop():Part(name,transform); t.SetParent(parent?parent:transform,false); t.localPosition=V.zero; t.localRotation=Q.identity; t.localScale=V.one; t.gameObject.SetActive(true); return t;
    }
    internal void GiveBack(string name,Transform t) { if(!t) return; t.SetParent(transform,false); t.gameObject.SetActive(false); spare[name].Push(t); }
    internal static string Full(Dish d) => Dishes[(int)d]; internal static string Empty(Dish d) => Empties[(int)d];

    Material Guide(float mode,Color color,Texture mask=null,float ztest=4) { var m=Keep(new Material(Resources.Load<Shader>("LibraryGuide"))); m.SetFloat("_Mode",mode); m.SetColor("_Color",color); if(mask) m.SetTexture("_BaseMap",mask); m.SetFloat("_ZTest",ztest); return m; }
    Material Print(Color wash,float alpha=1) { var m=Keep(new Material(Resources.Load<Shader>("LibraryOrder"))); m.SetTexture("_BaseMap",Resources.Load<Texture2D>("LibDineOrder")); m.SetColor("_Wash",wash); m.SetColor("_Color",new Color(1,1,1,alpha)); return m; }
    Mesh Cell(int k) { float a=k*.25f+.001f, b=a+.248f; var m=Keep(new Mesh{name="Order "+k,vertices=new V[]{new(-.5f,0,0),new(.5f,0,0),new(.5f,1,0),new(-.5f,1,0)},uv=new Vector2[]{new(a,0),new(b,0),new(b,1),new(a,1)},triangles=new[]{0,1,2,0,2,3}}); m.RecalculateBounds(); return m; }

    internal void Build(DineSim s)
    {
        sim=s; soft=Resources.Load<Texture2D>("LibSoft"); transform.position=Anchor(new V(-2600,150,-1800));
        void Look(string n,float spec,float gloss,float emit) { var m=Paint(n); m.SetFloat("_Spec",spec); m.SetFloat("_Gloss",gloss); m.SetFloat("_Emit",emit); }
        Look("LibDinePrint",.12f,22,.05f); Look("LibDineTile",.40f,44,0); Look("LibPlain",.18f,24,0); Look("LibPlaster",.10f,18,0); Look("LibShiny",.75f,60,0); Look("LibTerrazzo",.35f,50,0); Look("LibGlow",0,20,1.15f);
        Load("DineHall"); Melt("Dine"); for(int i=0;i<4;i++) norens[i]=Take("Noren"+i); foreach(var n in new[]{"Back","Floor"}) Shadows(Find(n),false);
        cells=new[]{Cell(0),Cell(1),Cell(2),Cell(3)}; order=new Material[1]; order[0]=Print(new Color(1,1,1,0)); orderDue=new[]{Print(new Color(.42f,.36f,.44f,.46f),.88f)}; hot=Guide(2,new Color(1,.10f,.04f,.95f),soft,8); hot.renderQueue=3058; tick=Print(new Color(1,1,1,0)); tick.renderQueue=3090;
        streakSkin=Guide(2,new Color(1,.97f,.86f,.42f),soft); lampSkin=Guide(0,Gold); lampSkin.SetFloat("_Fill",1); lampSkin.SetFloat("_Line",1); lamp=Group("Lane",V.zero); foreach(float z in new[]{-.63f,.63f}) { var edge=Card("Edge",Flat(1),lampSkin,lamp).transform; edge.localPosition=new V(0,0,z); edge.localScale=new V(10.7f,1,.13f); }
        for(int i=0;i<4;i++) { alarmSkins[i]=Guide(1,Red); alarmSkins[i].SetFloat("_Fill",.55f); alarmSkins[i].SetFloat("_Line",1); alarms[i]=Card("Alarm",Flat(1),alarmSkins[i]).transform; alarms[i].localScale=new V(1.55f,1,1.34f); alarms[i].localPosition=new V(5.15f,Top+.012f,RowZ[i]); alarms[i].gameObject.SetActive(false); covers[i]=Part("Cover",transform); covers[i].localPosition=new V(0,0,RowZ[i]); shut[i]=true; }
        cook=new DineCook(); cook.Build(this); Mists();
        dust=Puff("Dust",new Color(1,.97f,.90f,.8f),"LibSoft",.45f,.34f,1.5f,-.05f); sparks=Puff("Sparks",new Color(1,.86f,.36f,1),"LibStar",.55f,.24f,3.2f,.25f); steam=Puff("Steam",new Color(1,1,1,.30f),"LibSoft",1.1f,.42f,.5f,-.10f); crumbs=Puff("Crumbs",new Color(1,.95f,.80f,1),"LibCard",.45f,.07f,1.8f,.9f); mist=Puff("Mist",new Color(.62f,.32f,.92f,.75f),"LibSoft",.9f,.8f,1.6f,-.08f);
        confetti=Puff("Confetti",Color.white,"LibStar",3.0f,.34f,7,.45f); var cm=confetti.main; var g=new Gradient{mode=GradientMode.Fixed}; g.SetKeys(new[]{new GradientColorKey(new Color(1,.45f,.16f),.25f),new GradientColorKey(new Color(1,.80f,.28f),.5f),new GradientColorKey(new Color(.36f,.80f,.52f),.7f),new GradientColorKey(new Color(.98f,.42f,.36f),.88f),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,1)}); cm.startColor=new ParticleSystem.MinMaxGradient(g){mode=ParticleSystemGradientMode.RandomColor};
        for(int i=0;i<Names.Length;i++) for(int k=0;k<2;k++) Return(Make(Names[i],GuestKind.Student)); Return(Make("Runner",GuestKind.Runner)); Return(Make("Runner",GuestKind.Runner)); for(int k=0;k<4;k++) Return(Make("Ghost",GuestKind.Ghost)); foreach(var d in Dishes) for(int k=0;k<4;k++) GiveBack(d,Fresh(d)); foreach(var d in Empties) for(int k=0;k<4;k++) GiveBack(d,Fresh(d));
        Seat(); view=View("Counter view",30,90,"DineGrade"); if(!SystemInfo.usesReversedZBuffer) view.nearClipPlane=2;      // OpenGL ES 的深度精度差；鏡頭離吧台至少六公尺
        view.backgroundColor=new Color(.96f,.86f,.70f); Frame(1); Cut();
    }
    Transform Fresh(string n) { if(!spare.ContainsKey(n)) spare[n]=new(); return Part(n,transform); }
    ParticleSystem Puff(string name,Color color,string mask,float life,float size,float speed,float gravity) { var p=Puffs(name,color,life,size,speed,gravity,mask); p.GetComponent<ParticleSystemRenderer>().sharedMaterial=Guide(2,color,Resources.Load<Texture2D>(mask)); return p; }

    void Mists()
    {
        var quad=Square(1); void Put(int g,float x,float y,float z,float size) { var m=Guide(4,new Color(.44f,.20f,.70f,.5f),soft); m.renderQueue=2990+g; fog.Add((Card("Purple fog",quad,m).transform,m,new V(x,y,z),size,g,x*1.7f+z)); }
        for(int i=0;i<4;i++) { Put(i,-6.7f,1.2f,RowZ[i]+1.2f,3.4f); Put(i,-8.2f,1.7f,RowZ[i]+.4f,4.6f); } Put(4,-10.5f,2.6f,5.5f,7); Put(4,-12.5f,2.6f,.5f,8); Put(4,-10.8f,2.2f,-4.5f,7); Put(4,9.0f,2.8f,6.0f,5); Put(4,1.5f,4.4f,7.4f,6); Put(4,-3.6f,4.2f,7.2f,5);
    }
    /// 吃飽的人坐在左邊用餐區；霧退掉一點，人就多一點。
    void Seat()
    {
        (float x,float z,float yaw,int look)[] seats={(-7.35f,5.1f,75,0),(-7.35f,2.4f,75,3),(-7.10f,-.3f,75,6),(-7.30f,-3.1f,75,1),(-9.25f,4.1f,-75,5),(-9.25f,1.4f,-75,2),(-9.0f,-1.3f,-75,4),(-9.2f,-4.1f,-75,0)};
        foreach(var (x,z,yaw,l) in seats) { var a=Make(Names[l],GuestKind.Student); a.Sit(new V(x,.34f,z),yaw); a.root.gameObject.SetActive(false); crowd.Add(a); }
    }

    // ---------------------------------------------------------------- 位置
    internal int Row(int lane) => lane+sim.First;
    /// 吧台圓頭比規則上的盡頭多出一小段，最後一公尺慢慢補上，碗才真的滑到檯緣。
    internal V At(int lane,float x,float side,float y=Top) => new(5.2f-x+.48f*Mathf.Clamp01(1-x),y,RowZ[Row(lane)]+side);
    internal V CookAt(int lane) => new(6.62f,0,RowZ[Row(lane)]+.10f);
    internal float RowDepth(int row) => RowZ[row];

    // ---------------------------------------------------------------- 鏡頭
    internal void Frame(int open)
    {
        (lookGoal,farGoal)=open switch{1=>(new V(.60f,.7f,1.25f),15.6f),2=>(new V(.60f,.7f,-.15f),17.2f),3=>(new V(.65f,.5f,-1.75f),20.2f),_=>(new V(.70f,.5f,-.45f),22.5f)}; pitchGoal=47; turnGoal=0; follow=2.6f; if(Drill.On) { lookGoal+=new V(0,0,1.7f); farGoal*=1.06f; } if(CampusCore.Thumbs.On) { farGoal*=open==4?1.05f:1.10f; lookGoal+=new V(0,0,open==4?-.35f:-1.1f); }      // 觸控：下面一排是手指，吧台往上讓
    }
    internal void Shot(V at,float distance,float down,float yaw,float speed) { lookGoal=at; farGoal=distance; pitchGoal=down; turnGoal=yaw; follow=speed; }
    internal void Cut() { look=lookGoal; far=farGoal; pitch=pitchGoal; turn=turnGoal; }
    internal void Punch(V at) { punchAt=at; punch=1; }

    // ---------------------------------------------------------------- 吧台開關
    internal void Open(int count,bool quiet)
    {
        int first=count==4?0:1; for(int i=0;i<4;i++) { bool on=i>=first && i<first+count; if(on && shut[i]) { shut[i]=false; if(quiet) covers[i].gameObject.SetActive(false); else coverFly[i]=0; } else if(!on) { shut[i]=true; coverFly[i]=-1; covers[i].gameObject.SetActive(true); covers[i].localPosition=new V(0,0,RowZ[i]); covers[i].localRotation=Q.identity; covers[i].localScale=V.one; } }
    }

    // ---------------------------------------------------------------- 每一格
    internal void Tick(float dt)
    {
        age+=dt; float held=sim.gag>0||sim.frozen||sim.done||sim.over?0:sim.Blend*DineSim.Step; Guests(dt); Dishware(dt,held); Covers(dt); Gates(dt); cook.Tick(dt); Bits(dt); Lights(dt); Weather(dt);
        float e=1-Mathf.Exp(-follow*dt); look=V.Lerp(look,lookGoal,e); far=Mathf.Lerp(far,farGoal,e); pitch=Mathf.Lerp(pitch,pitchGoal,e); turn=Mathf.LerpAngle(turn,turnGoal,e); kick=Mathf.MoveTowards(kick,0,dt*1.6f); punch=Mathf.MoveTowards(punch,0,dt/1.25f);
        float p=Mathf.Clamp01(Mathf.Min((1-punch)*9,punch*3)); var q=Q.Euler(pitch,turn,0); var at=V.Lerp(look,punchAt,p*.52f); view.transform.localRotation=q*Q.Euler(0,0,kick*.5f*Mathf.Sin(age*43)); view.transform.localPosition=at-q*V.forward*far*(1-.30f*p)+V.up*(kick*.11f*Mathf.Sin(age*57));
        // 比 16:9 窄的畫面往後退，四條吧台和兩頭都要留在畫面裡
        float wide=Mathf.Max(.5f,view.aspect), need=2*Mathf.Atan(Mathf.Tan(15*Mathf.Deg2Rad)*Mathf.Max(1,1.7778f/wide))*Mathf.Rad2Deg; view.fieldOfView=need;
    }

    DineGuest Make(string name,GuestKind kind) { var g=new DineGuest(); g.Build(this,name,kind); return g; }
    DineGuest Call(Guest g)
    {
        string n=g.kind==GuestKind.Ghost?"Ghost":g.kind==GuestKind.Runner?"Runner":Names[g.look%Names.Length]; var a=rest.TryGetValue(n,out var s) && s.Count>0?s.Pop():Make(n,g.kind); a.Enter(g); return a;
    }
    void Return(DineGuest a) { a.Leave(); if(!rest.TryGetValue(a.name,out var s)) rest[a.name]=s=new(); s.Push(a); }
    internal DineGuest Actor(Guest g) { if(g==null) return null; return guests.TryGetValue(g.id,out var a)?a:null; }
    void Guests(float dt)
    {
        alive.Clear(); foreach(var g in sim.guests)
        {
            alive.Add(g.id); if(g.state==GuestState.Bite && guests.TryGetValue(g.id,out var b)) { guests.Remove(g.id); loose.Add(b); continue; } if(g.state==GuestState.Bite) continue;
            if(!guests.TryGetValue(g.id,out var a)) guests[g.id]=a=Call(g); a.Tick(dt);
        }
        gone.Clear(); foreach(var (id,_) in guests) if(!alive.Contains(id)) gone.Add(id); foreach(int id in gone) { Return(guests[id]); guests.Remove(id); }
        for(int i=loose.Count-1;i>=0;i--) { loose[i].Tick(dt); if(loose[i].Finished) { Return(loose[i]); loose.RemoveAt(i); } }
        int seats=mendGoal>0?crowd.Count:Mathf.Min(crowd.Count,sim.stage*2+(sim.stage>0?1:0)); for(int i=0;i<crowd.Count;i++) { bool on=i<seats; if(crowd[i].root.gameObject.activeSelf!=on) crowd[i].root.gameObject.SetActive(on); if(on) crowd[i].Tick(dt); }
    }
    /// 清場：重來或換段時，畫面上的東西全部收掉。
    internal void Wipe()
    {
        foreach(var a in guests.Values) Return(a); guests.Clear(); foreach(var a in loose) Return(a); loose.Clear(); foreach(var s in plates.Values) Drop(s); plates.Clear(); foreach(var s in bowls.Values) Drop(s); bowls.Clear(); foreach(var b in bits) GiveBack(b.part,b.t); bits.Clear(); cook.Clean(); goat=0; if(goatActor!=null) goatActor.gameObject.SetActive(false);
    }
    void Drop(Slider s) { GiveBack(s.part,s.t); if(s.streak) { s.streak.gameObject.SetActive(false); streaks.Push(s.streak); } }

    void Dishware(float dt,float ahead)
    {
        foreach(var s in plates.Values) s.seen=false; foreach(var s in bowls.Values) s.seen=false;
        foreach(var p in sim.plates)
        {
            if(!plates.TryGetValue(p.id,out var s)) { plates[p.id]=s=new Slider{part=Full(p.dish),t=Borrow(Full(p.dish),null),spin=Random.Range(-40f,40f)}; if(streaks.Count>0) { s.streak=streaks.Pop(); s.streak.gameObject.SetActive(true); } else { s.streak=Card("Streak",Flat(1),streakSkin).transform; } }
            s.seen=true; s.age+=dt; float x=p.x+DineSim.PlateSpeed*ahead; s.t.localPosition=At(p.lane,x,Out,Top+.012f)+V.up*(.05f*Mathf.Exp(-s.age*14)*Mathf.Abs(Mathf.Sin(s.age*40))); s.t.localRotation=Q.Euler(0,s.spin+s.age*150,0)*Q.Euler(0,0,0); s.t.localScale=V.one*(1.12f+.12f*Mathf.Exp(-s.age*16)); float tail=Mathf.Min(2.3f,p.x*.9f); s.streak.localPosition=At(p.lane,x-tail*.5f-.1f,Out,Top+.016f); s.streak.localScale=new V(tail,1,.62f);
        }
        foreach(var b in sim.bowls)
        {
            if(!bowls.TryGetValue(b.id,out var s)) bowls[b.id]=s=new Slider{part=Empty(b.dish),t=Borrow(Empty(b.dish),null),spin=Random.Range(0,360f)}; s.seen=true; s.age+=dt; float x=Mathf.Max(0,b.x-b.speed*(b.x>0?ahead:0)), over=b.edge/DineSim.Teeter; var at=At(b.lane,x,Back,Top+.012f); s.t.localScale=V.one*1.12f;
            if(b.x>0) { s.t.localPosition=at; s.t.localRotation=Q.Euler(0,s.spin-s.age*70,0); }
            else { float rock=(9+20*over)*Mathf.Sin(b.edge*(26-6*over)); s.t.localPosition=at+new V(.12f+.14f*over,.05f*Mathf.Abs(Mathf.Sin(b.edge*26)),0); s.t.localRotation=Q.Euler(0,0,-(10+16*over)+rock); }
        }
        Sweep(plates); Sweep(bowls);
    }
    void Sweep(Dictionary<int,Slider> all) { gone.Clear(); foreach(var (id,s) in all) if(!s.seen) gone.Add(id); foreach(int id in gone) { Drop(all[id]); all.Remove(id); } }

    void Covers(float dt)
    {
        for(int i=0;i<4;i++)
        {
            if(coverFly[i]<0) continue; float t=coverFly[i]+=dt/.75f; if(t>=1) { coverFly[i]=-1; covers[i].gameObject.SetActive(false); continue; } float k=t*t; covers[i].localPosition=new V(-k*3,.2f*Mathf.Sin(t*Mathf.PI)+k*7,RowZ[i]+k*2); covers[i].localRotation=Q.Euler(-40*k,30*k,26*Mathf.Sin(t*5)*t); covers[i].localScale=new V(1-.55f*k,1+.6f*Mathf.Sin(t*Mathf.PI),1);
        }
    }
    internal void Nudge(int lane,float power) => norenSpeed[Row(lane)]+=power;
    void Gates(float dt) { for(int i=0;i<4;i++) { norenSpeed[i]+=(-90*norenPush[i]-5*norenSpeed[i])*dt; norenPush[i]+=norenSpeed[i]*dt; norens[i].localRotation=Q.Euler(0,0,Mathf.Clamp(norenPush[i]*40+2.5f*Mathf.Sin(age*1.3f+i),-70,70)); } Goat(dt); }

    void Lights(float dt)
    {
        var to=new V(.35f,Top+.018f,RowZ[Row(sim.lane)]); lamp.gameObject.SetActive(!hideLane); lamp.localPosition=V.Lerp(lamp.localPosition,to,1-Mathf.Exp(-26*dt)); lampSkin.SetColor("_Color",new Color(1,.95f,.60f,.82f+.16f*Mathf.Sin(age*4)));
        for(int l=0;l<sim.open;l++)
        {
            float bad=0; foreach(var b in sim.bowls) if(b.lane==l && l!=sim.lane && b.x<b.speed*1.1f) bad=Mathf.Max(bad,b.x<=0?1:.55f); foreach(var g in sim.guests) if(g.lane==l && g.Waiting && g.x<2.6f && !sim.Coming(g)) bad=Mathf.Max(bad,g.x<1.7f?1:.55f); if(sim.done || sim.over || hideLane) bad=0;
            int r=Row(l); bool on=bad>0; if(alarms[r].gameObject.activeSelf!=on) alarms[r].gameObject.SetActive(on); if(on) alarmSkins[r].SetColor("_Color",new Color(1,.20f,.12f,bad*(.62f+.38f*Mathf.Sin(age*13))));
        }
        for(int i=0;i<4;i++) if(i<sim.First || i>=sim.First+sim.open) alarms[i].gameObject.SetActive(false); if(Mathf.Repeat(age,.16f)<dt) { var q=age%.32f<.16f?1.75f:.35f; steam.transform.localPosition=new V(8.0f,1.6f,q); steam.Emit(1); }
    }
    internal bool hideLane;

    /// 餐廳的光：紫霧越少越暖。
    void Weather(float dt)
    {
        float left=0; for(int i=0;i<5;i++) { bool clear=mendGoal>0 || i<cleared; fogLeft[i]=Mathf.MoveTowards(fogLeft[i],clear?0:1,dt/1.6f); left+=fogLeft[i]*.2f; } mend=Mathf.MoveTowards(mend,mendGoal,dt*.6f);
        foreach(var (t,m,at,size,g,seed) in fog)
        {
            float k=fogLeft[g]; bool on=k>.01f; if(t.gameObject.activeSelf!=on) t.gameObject.SetActive(on); if(!on) continue; t.localPosition=at+new V(Mathf.Sin(age*.35f+seed)*.35f,Mathf.Sin(age*.5f+seed*2)*.15f+(1-k)*2.2f,0); t.rotation=view.transform.rotation; t.localScale=V.one*size*(1+.07f*Mathf.Sin(age*.6f+seed)+(1-k)*.6f); m.SetColor("_Color",new Color(.44f,.20f,.70f,.66f*k));
        }
        var sky=Color.Lerp(new Color(.52f,.45f,.44f),new Color(.44f,.36f,.58f),left); var ground=Color.Lerp(new Color(.40f,.30f,.22f),new Color(.32f,.24f,.28f),left); var sun=Color.Lerp(new Color(1.34f,1.10f,.80f),new Color(1.12f,.96f,.84f),left); var far_=Color.Lerp(new Color(1,.88f,.68f),new Color(.66f,.52f,.84f),left);
        sky=Color.Lerp(sky,new Color(.66f,.50f,.38f),mend); sun=Color.Lerp(sun,new Color(1.52f,1.16f,.74f),mend); Air(sky,ground,far_,.0008f+.0022f*left,sun,.56f);
    }

    // ---------------------------------------------------------------- 失誤的笑點
    /// 碗掉在地上：碎片四散。
    internal void Smash(V at,Dish d)
    {
        for(int i=0;i<9;i++) { string n="Shard"+(d==Dish.Noodle && i%3!=0?1:i%2*2); var t=Borrow(n,null); t.localPosition=at+V.up*.12f; t.localScale=V.one*Random.Range(.8f,1.5f); bits.Add(new Bit{t=t,part=n,speed=new V(Random.Range(-1.9f,1.9f),Random.Range(2.4f,4.6f),Random.Range(-1.8f,1.8f)),turn=Random.insideUnitSphere*720,left=2.0f}); } Burst(dust,transform.TransformPoint(at),10);
    }
    /// 一件東西從 a 拋到 b，到了就收掉。
    internal void Toss(string part,V a,V b,float seconds,float height,System.Action land) { var t=Borrow(part,null); t.localPosition=a; StartCoroutine(Fly(part,t,a,b,seconds,height,land)); }
    System.Collections.IEnumerator Fly(string part,Transform t,V a,V b,float seconds,float height,System.Action land)
    {
        for(float k=0;k<1;k+=Time.deltaTime/seconds) { t.localPosition=V.Lerp(a,b,k)+V.up*(height*4*k*(1-k)); t.localRotation=Q.Euler(k*300,k*180,0); yield return null; } GiveBack(part,t); land?.Invoke();
    }
    void Bits(float dt)
    {
        for(int i=bits.Count-1;i>=0;i--)
        {
            var b=bits[i]; b.left-=dt; b.speed.y-=11*dt; var p=b.t.localPosition+b.speed*dt; if(p.y<.03f) { p.y=.03f; b.speed=new V(b.speed.x*.45f,-b.speed.y*.28f,b.speed.z*.45f); b.turn*=.4f; } b.t.localPosition=p; b.t.localRotation=Q.Euler(b.turn*dt)*b.t.localRotation; if(b.left<.4f) b.t.localScale*=1-dt*4; if(b.left<=0) { GiveBack(b.part,b.t); bits.RemoveAt(i); }
        }
    }
    // 沒人接的盤子一路滑出門簾，正好打到路過的教授
    Transform goatActor, goatHead, goatHat; string goatWear; float goat; int goatRow; internal bool Hit => goat>0;
    internal void Professor(int lane,Dish d)
    {
        if(goatActor==null) { goatActor=Group("Professor",V.zero); Part("Goat_Body",goatActor); goatHead=Part("Goat_Head",goatActor); } if(goatHat) GiveBack(goatWear,goatHat); goatWear=d switch{Dish.Rice=>"SplatRice",Dish.Noodle=>"SplatNoodle",_=>"SplatTea"}; goatHat=Borrow(goatWear,goatHead); goatHat.localPosition=new V(0,.50f,0); goatHat.localScale=V.one*.62f; goatActor.gameObject.SetActive(true); goat=1.5f; goatRow=Row(lane); norenSpeed[goatRow]-=9;
    }
    void Goat(float dt)
    {
        if(goat<=0 || goatActor==null) return; goat-=dt; float t=1.5f-goat; float step=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.22f))*Mathf.Clamp01(goat/.25f); goatActor.localPosition=new V(-6.5f+1.35f*step,.05f*Mathf.Abs(Mathf.Sin(t*14)),RowZ[goatRow]+Behind); goatActor.localRotation=Q.Euler(0,-32,8*Mathf.Sin(t*17)*Mathf.Exp(-t*2)); goatActor.localScale=V.one*1.12f; goatHead.localRotation=Q.Euler(0,22*Mathf.Sin(t*13)*Mathf.Exp(-t*1.4f),0); if(goat<=0) { goatActor.gameObject.SetActive(false); norenSpeed[goatRow]+=5; }
    }

    /// 結尾：吃飽的客人全部回來站在吧台後面。
    internal readonly List<DineGuest> party=new();
    internal void Party()
    {
        int k=0; for(int r=0;r<4;r++) for(int i=0;i<4;i++) { if(r==2 && i==2) continue; bool senior=i==1+r%2; var a=Make(senior?"Ghost":Names[k++%Names.Length],senior?GuestKind.Ghost:GuestKind.Student); a.Dance(new V(-3.9f+i*2.5f+(r%2)*.6f,0,RowZ[r]+Behind),(r*4+i)*.045f); party.Add(a); }
    }
    internal void PartyTick(float dt) { foreach(var a in party) a.Tick(dt); }
}
}
