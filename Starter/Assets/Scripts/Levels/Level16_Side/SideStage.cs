using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;

namespace MingChuan.Level16_Side
{
/// 側門外的紙板街。每一塊有海軍藍框線的東西都是實心的，外觀和碰撞來自同一份 SideLayout.json。
internal sealed class SideStage : PaintedStage
{
    internal const float Facing=-63;                  // 整條街轉個角度，讓校園的陽光從插畫的左前方照過來
    static readonly int Street=Shader.PropertyToID("_FoldStreet"), Depth=Shader.PropertyToID("_FoldDepth"), Base=Shader.PropertyToID("_FoldBase"), Fold=Shader.PropertyToID("_Fold"), Eye=Shader.PropertyToID("_FoldEye"), Page=Shader.PropertyToID("_Page"), Ink=Shader.PropertyToID("_FoldInk"), Haze=Shader.PropertyToID("_Haze"), Tint=Shader.PropertyToID("_Tint");
    internal Camera view;
    internal FoldLens lens;
    internal BearRig bear;
    internal Transform hero;                          // 小熊的紙片：2D 轉身時整張翻面
    internal ParticleSystem dust, shine, goo, confetti;
    internal Transform[] flags, stars, cranes;
    internal Transform key, wheel, shutter;
    internal readonly Transform[] gate=new Transform[6];
    internal readonly List<SideFriend> friends=new();
    internal SideProps props;                         // 這一章會動的東西
    internal bool aside;                              // 這一頁是從側面壓的
    readonly Dictionary<string,Transform> scenes=new(); Transform items; System.Action air; Vector4 ink=new(.80f,.93f,.86f,0);
    internal SideTear tear;
    readonly List<(int block,Transform t)> swings=new();
    readonly Dictionary<string,Material> papers=new(), actors=new();
    FoldWorld world;
    Material skyMat, ringMat, lineMat, warnMat;
    Transform ring, line, warn;
    Material[] pennants;
    internal float fold, haze=1, peek=1;
    internal V chest;
    float warned;

    static Shader Get(string n) => Resources.Load<Shader>(n);

    // ---------------------------------------------------------------- 材質
    internal Material Sheet(string name)
    {
        if(papers.TryGetValue(name,out var m)) return m;
        m=Keep(new Material(Get("LibraryFold")));
        var map=Resources.Load<Texture2D>(name switch { "LibFoldHint"=>"LibFoldPrint", "LibFoldHint2" or "LibFoldRoom" or "LibFoldLamp"=>"LibFoldPrint2", "LibFoldCard"=>"LibFoldBack", "LibFoldCorr"=>"LibCorr", _=>name }); if(map) m.SetTexture("_BaseMap",map);
        m.SetFloat("_Kind",name switch { "LibFoldDecor" or "LibFoldRoom"=>1, "LibFoldGlow"=>8, "LibFoldLamp"=>9, "LibFoldCloth"=>10, "LibFoldHint2"=>4, "LibFoldFar"=>2, "LibFoldFront"=>3, "LibFoldHint" or "LibFoldCard"=>4, "LibFoldSea"=>5, "LibFoldTear"=>6, "LibFoldWall" or "LibFoldBrick"=>7, _=>0 });
        return papers[name]=m;
    }
    internal Material Actor(Texture map,float lift,float rim)
    {
        string key=(map?map.name:"plain")+lift+"/"+rim;
        if(actors.TryGetValue(key,out var m)) return m;
        m=Keep(new Material(Get("LibraryFoldActor"))); if(map) m.SetTexture("_BaseMap",map);
        m.SetFloat("_Lift",lift); m.SetFloat("_Wide",rim); return actors[key]=m;
    }
    internal Material Mark(Color c,string mask,float lift)
    {
        var m=Keep(new Material(Get("LibraryFoldMark"))); m.SetColor(Tint,c); m.SetFloat("_Lift",lift); if(mask!=null) m.SetTexture("_BaseMap",Resources.Load<Texture2D>(mask)); return m;
    }
    Transform Bring(string model)
    {
        var t=Instantiate(Resources.Load<GameObject>(model),transform).transform; t.localPosition=V.zero; t.localRotation=Quaternion.Euler(0,180,0)*t.localRotation;
        foreach(var r in t.GetComponentsInChildren<Renderer>())
        {
            var m=r.sharedMaterials; bool cast=true; for(int i=0;i<m.Length;i++) { string n=m[i].name; m[i]=Sheet(n); if(n is "LibFoldFar" or "LibFoldSea" or "LibFoldGlow") cast=false; }
            r.sharedMaterials=m; r.shadowCastingMode=cast?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
        }
        return t;
    }
    /// 換成人物與道具的材質：白色貼紙邊，2D 時永遠畫在最前面。
    internal void Dress(Transform t,float lift,float rim)
    {
        foreach(var r in t.GetComponentsInChildren<Renderer>(true)) { var m=r.sharedMaterials; for(int i=0;i<m.Length;i++) m[i]=Actor(m[i].GetTexture("_BaseMap"),lift,rim); r.sharedMaterials=m; }
    }
    /// 頂點會在著色器裡被壓到別的深度，邊界要先放寬，否則翻頁途中會被剔除。
    static void Widen(Transform t)
    {
        foreach(var r in t.GetComponentsInChildren<Renderer>(true))
        {
            var b=r.bounds; b.SetMinMax(new V(b.min.x-1,Mathf.Min(b.min.y,-9),-34),new V(b.max.x+1,b.max.y,64)); var o=new Bounds(r.transform.InverseTransformPoint(b.center),V.zero);
            for(int i=0;i<8;i++) o.Encapsulate(r.transform.InverseTransformPoint(new V((i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z))); r.localBounds=o;
        }
    }
    /// 換頁以後才放進來的東西：關卡已經轉了角度，邊界直接放到最大。
    internal static void Loose(Transform t) { foreach(var r in t.GetComponentsInChildren<Renderer>(true)) r.localBounds=new Bounds(V.zero,V.one*500); }
    internal Transform Item(string name,V at,Transform parent=null) 
    {
        var source=Find(name); var pivot=Group(name+" item",at,parent?parent:items); var part=Instantiate(source.gameObject,pivot).transform;
        part.localPosition=V.zero; part.localRotation=Quaternion.Inverse(transform.rotation)*source.rotation; part.localScale=source.lossyScale; part.gameObject.SetActive(true); Loose(pivot); return pivot;
    }
    static V Spot(FoldSpot s) => new(s.x,s.y,s.z);

    // ---------------------------------------------------------------- 搭景
    internal void Build()
    {
        foreach(string n in new[]{"Side","SideNight","SideHouse","SideRoof"}) { var t=Bring(n); if(n=="SideHouse") Loose(t); else Widen(t); scenes[n]=t; }
        var bits=new[]{Bring("SideBits"),Bring("SideBits2")};
        foreach(string n in new[]{"Star","Key","Pin"}) Dress(Find(n),1.5f,.03f); Dress(Find("Crane"),0,.03f);   // 紙鶴躲在紙牆後面，2D 看不到
        foreach(string n in new[]{"PaneA","PaneB","PaneC","PaneRoof","PaneSun"}) Dress(Find(n),.8f,.03f); foreach(string n in new[]{"Foe","Eye","CatHead","CatBody","CatTail","CatPaw","CatCurl","Roll"}) Dress(Find(n),n=="Roll"?2.6f:1.2f,n=="Roll"?.046f:.045f); foreach(var r in Find("Roll").GetComponentsInChildren<Renderer>(true)) foreach(var m in r.sharedMaterials) m.SetFloat("_Veil",1);
        Dress(Find("Flag"),0,.03f); Dress(Find("Pennant"),0,.03f); Dress(Find("Wheel"),.6f,.05f);
        foreach(var b in bits) foreach(var r in b.GetComponentsInChildren<Renderer>(true)) if(!r.name.StartsWith("Gate")) r.gameObject.SetActive(false);
        for(int i=0;i<6;i++) { gate[i]=Take("Gate"+i); gate[i].localPosition=V.zero; Widen(gate[i]); }
        tear=new SideTear(this,Keep(new Mesh{name="Tear"}));

        bear=new GameObject("Bear").AddComponent<BearRig>(); bear.transform.SetParent(transform,false); bear.Build(this); bear.size=.86f; Dress(bear.transform,3,.05f);
        hero=Group("Hero",V.zero); bear.transform.SetParent(hero,false);
        Load("Class"); string[] who={"Rabbit","Dog","Penguin","Frog","Panda"}; for(int i=0;i<who.Length;i++) friends.Add(new SideFriend(this,who[i],i));
        foreach(Transform t in transform) if(t.name.StartsWith("Class")) t.gameObject.SetActive(false);

        ringMat=Mark(new Color(.12f,.17f,.36f,.55f),"LibRing",.05f); ring=Card("Landing",Flat(1.15f),ringMat).transform;
        lineMat=Mark(new Color(1,.80f,.20f,1),null,2.4f); line=Card("Held",Square(1),lineMat).transform;
        warnMat=Mark(new Color(.95f,.16f,.42f,0),null,2.2f); warn=Card("Warn",Square(1),warnMat).transform;
        dust=Paper("Dust",new Color(1,.97f,.90f,.9f),.45f,.42f,2.2f,-.05f); shine=Paper("Shine",new Color(1,.82f,.26f,1),.6f,.34f,4.2f,.6f,"LibStar"); goo=Paper("Goo",new Color(.52f,.24f,.80f,1),.8f,.6f,6,1.6f);
        confetti=Paper("Confetti",Color.white,3.2f,.30f,9,.55f,null); var cm=confetti.main; cm.startColor=new ParticleSystem.MinMaxGradient(new Color(.95f,.40f,.30f),new Color(.10f,.64f,.60f)); cm.startRotation3D=true; cm.startRotationX=cm.startRotationY=cm.startRotationZ=new ParticleSystem.MinMaxCurve(0,6.28f);

        view=View("Side camera",FoldLens.Fov3,330,"FoldGrade"); view.backgroundColor=new(.70f,.90f,.84f);
        skyMat=Keep(new Material(Get("LibraryFoldSky"))); var q=Square(1); q.bounds=new Bounds(V.zero,V.one*3000); var skyCard=Card("Sky",q,skyMat,view.transform); skyCard.transform.localPosition=new(0,0,20);
        lens=new FoldLens(this);
        transform.localRotation=Quaternion.Euler(0,Facing,0);
    }
    /// 翻到某一章：換上那一章的景、旗子、星星和會動的東西。
    internal void Open(FoldTrip trip,int chapter)
    {
        if(items) Destroy(items.gameObject); items=Group("Chapter "+chapter,V.zero); world=trip.world; aside=false; var plan=trip.plan; swings.Clear(); shutter=wheel=key=null;
        foreach(var (n,t) in scenes) t.gameObject.SetActive(n==plan.model);
        for(int i=0;i<world.blocks.Length;i++) if(world.blocks[i].look=="swing") swings.Add((i,Item(world.blocks[i].name,V.zero))); else if(world.blocks[i].look=="shutter") { var b=world.blocks[i]; shutter=Item(b.name,new((b.x0+b.x1)/2,b.y1,(b.z0+b.z1)/2)); }
        stars=new Transform[plan.stars.Length]; for(int i=0;i<stars.Length;i++) { stars[i]=Item("Star",Spot(plan.stars[i])); stars[i].gameObject.SetActive(!trip.got[i]); }
        cranes=new Transform[plan.cranes.Length]; for(int i=0;i<cranes.Length;i++) { cranes[i]=Item("Crane",Spot(plan.cranes[i])); cranes[i].localScale=V.one*1.25f; cranes[i].gameObject.SetActive(!trip.found[i]); }
        if(world.shutter>=0) { key=Item("Key",Spot(plan.key)); key.localScale=V.one*1.3f; key.gameObject.SetActive(!trip.key); } if(plan.wheel!=null) wheel=Item("Wheel",V.zero);
        flags=new Transform[plan.flags.Length]; pennants=new Material[flags.Length];
        for(int i=0;i<flags.Length;i++)
        {
            var f=plan.flags[i]; flags[i]=Group("Flag "+i,new(f.x,f.y,f.z+(f.near>0?1.1f:Mathf.Abs(f.z)>3?0:2.6f)),items); Item("Flag",V.zero,flags[i]); var p=Item("Pennant",new(.05f,2.05f,0),flags[i]);
            var cloth=p.GetComponentInChildren<Renderer>(); pennants[i]=Own(cloth.sharedMaterials[0]); var all=cloth.sharedMaterials; for(int k=0;k<all.Length;k++) all[k]=pennants[i]; cloth.sharedMaterials=all;
        }
        props=new SideProps(this,trip,items); Mood(plan.model); Move(0);
    }
    /// 每一頁自己的天色：早晨的街、夜市、午後的公寓、傍晚的高架。
    void Mood(string model)
    {
        void Lit(Color sky,Color ground,Color fog,float density,Color sun,float shadow) { air=()=>Air(sky,ground,fog,density,sun,shadow); air(); }
        void Sky(V low,V mid,V high,V rim,V core,V lit) { skyMat.SetVector("_Low",low); skyMat.SetVector("_Mid",mid); skyMat.SetVector("_High",high); skyMat.SetVector("_SunRim",rim); skyMat.SetVector("_SunCore",core); skyMat.SetVector("_SunLit",lit); }
        switch(model)
        {
            case "SideNight": Lit(new(.40f,.42f,.70f),new(.42f,.33f,.50f),new(.17f,.15f,.38f),.0046f,new(.44f,.36f,.46f),.50f); ink=new(.13f,.13f,.33f,0); Sky(new(.42f,.22f,.44f),new(.14f,.14f,.40f),new(.05f,.06f,.22f),new(1,.95f,.80f),new(1,.88f,.58f),new(1,.96f,.84f)); break;
            case "SideHouse": Lit(new(.62f,.62f,.66f),new(.56f,.48f,.48f),new(.98f,.86f,.72f),.0036f,new(.60f,.50f,.36f),.55f); ink=new(.97f,.90f,.76f,0); Sky(new(1,.92f,.76f),new(1,.82f,.66f),new(.78f,.72f,.88f),new(1,.90f,.55f),new(.98f,.60f,.36f),new(1,.76f,.50f)); break;
            case "SideRoof": Lit(new(.60f,.54f,.64f),new(.60f,.44f,.44f),new(1,.70f,.52f),.0038f,new(.66f,.46f,.28f),.58f); ink=new(1,.83f,.68f,0); Sky(new(1,.80f,.46f),new(.98f,.56f,.44f),new(.46f,.36f,.66f),new(1,.90f,.60f),new(1,.46f,.26f),new(1,.66f,.36f)); break;
            default: Lit(new(.58f,.63f,.70f),new(.50f,.47f,.56f),new(.66f,.89f,.82f),.0040f,new(.60f,.52f,.38f),.60f); ink=new(.80f,.93f,.86f,0); Sky(new(1,.90f,.70f),new(.62f,.90f,.80f),new(.27f,.70f,.74f),new(1,.86f,.42f),new(.95f,.40f,.28f),new(1,.56f,.38f)); break;
        }
    }
    ParticleSystem Paper(string name,Color c,float life,float size,float speed,float gravity,string mask="LibSoft")
    {
        var p=Puffs(name,c,life,size,speed,gravity); var m=Mark(c,mask,3.4f); m.SetFloat("_Loose",1); p.GetComponent<ParticleSystemRenderer>().sharedMaterial=m; return p;
    }

    // ---------------------------------------------------------------- 每一格
    /// 把翻頁程度交給所有著色器；look 與 half 給背景的方格紙對位。
    internal void Globals(V look,float half,float tan)
    {
        var o=transform.position; V side=aside?-transform.forward:transform.right, deep=aside?transform.right:transform.forward; Shader.SetGlobalVector(Ink,ink);
        Shader.SetGlobalVector(Street,new Vector4(side.x,side.y,side.z,aside?-chest.z:chest.x)); Shader.SetGlobalVector(Depth,new Vector4(deep.x,deep.y,deep.z,aside?chest.x:chest.z)); Shader.SetGlobalVector(Base,o);
        Shader.SetGlobalVector(Fold,new Vector4(fold,peek*(1-fold),fold,.045f)); var e=transform.TransformPoint(chest); Shader.SetGlobalVector(Eye,new Vector4(e.x,e.y,e.z,tan));
        skyMat.SetVector(Page,new Vector4(aside?-look.z:look.x,look.y,half,view.aspect)); skyMat.SetFloat(Haze,haze);
    }
    internal void Move(float time)
    {
        foreach(var (b,t) in swings) { var k=world.blocks[b]; t.localPosition=new((k.x0+k.x1)/2,k.y1,(world.Near(b)+world.Far(b))/2); }
        var w=world.plan.wheel; if(!wheel) return; wheel.localPosition=new(world.WheelX,w.y,w.z); wheel.localRotation=Quaternion.Euler(0,0,-(world.WheelX-w.x0)/w.r*Mathf.Rad2Deg);
    }
    internal void Door(float up) { if(!shutter) return; var b=world.blocks[world.shutter]; shutter.localPosition=new((b.x0+b.x1)/2,b.y1,(b.z0+b.z1)/2); shutter.localScale=new(1,Mathf.Max(.04f,1-up),1); }
    internal void Raise(int i,float up,float t) { bool on=up>0; flags[i].GetChild(1).localRotation=Quaternion.Euler(0,(1-up)*180+9*Mathf.Sin(t*2.4f+i),up*4*Mathf.Sin(t*3)); pennants[i].SetColor(Tint,on?Color.Lerp(new(.56f,.62f,.74f),Color.white,up):new(.56f,.62f,.74f)); }
    /// 2D 時畫一條金線在接住你的那塊紙上：變回 3D 就會站在它上面。
    internal void Held(FoldBody b,V at,bool settled)
    {
        bool on=b.flat && b.grounded && b.owner>=0 && fold>.6f; line.gameObject.SetActive(on);
        if(on) { var w=b.world; var k=w.blocks[b.owner]; float x0=Mathf.Max(k.x0,b.x-5), x1=Mathf.Min(k.x1,b.x+5), mid=(x0+x1)/2, near=w.Near(b.owner); line.localPosition=b.aside?new(near,k.y1-.05f,-mid):new(mid,k.y1-.05f,near); line.localRotation=Quaternion.Euler(0,b.aside?90:0,0); line.localScale=new(x1-x0,.10f,1); lineMat.SetColor(Tint,k.only==2?new Color(.62f,.86f,1,1):new Color(1,.80f,.20f,1)); }
        float floor=float.MinValue; int under=-1;
        if(!b.grounded && !b.flat && settled) for(int i=0;i<world.blocks.Length;i++) { var k=world.blocks[i]; if(!world.Solid(i,false) || k.y1>b.y+.05f || k.y1<=floor || b.x<k.x0 || b.x>k.x1 || b.z<world.Near(i) || b.z>world.Far(i)) continue; floor=k.y1; under=i; }
        ring.gameObject.SetActive(under>=0); if(under>=0) { ring.localPosition=new(at.x,floor+.03f,at.z); ring.localScale=V.one*(.75f+.08f*Mathf.Sin(Time.time*12)); }
    }
    internal void Quiet() { line.gameObject.SetActive(false); ring.gameObject.SetActive(false); }
    /// 翻頁被拒絕時，亮出是哪一塊紙擋住。
    internal void Warn(int block,bool side) { if(block<0) return; var k=world.blocks[block]; float y0=Mathf.Max(k.y0,-1); warned=1; warn.localPosition=new((k.x0+k.x1)/2,(y0+k.y1)/2,(world.Near(block)+world.Far(block))/2-.1f); warn.localRotation=Quaternion.Euler(0,side?90:0,0); if(side) warn.localPosition=new(k.x0-.1f,(y0+k.y1)/2,(k.z0+k.z1)/2); warn.localScale=new(side?k.z1-k.z0:k.x1-k.x0,k.y1-y0,1); }
    internal void Tick(float dt)
    {
        air?.Invoke();                                // 校園的日光在進關那一格還會再寫一次，所以每格都由關卡決定
        warned=Mathf.Max(0,warned-dt*1.5f); warn.gameObject.SetActive(warned>0); warnMat.SetColor(Tint,new(.95f,.16f,.42f,.62f*warned*(.7f+.3f*Mathf.Sin(warned*30))));
    }
}

/// 縫好側門後走出來的同學。
internal sealed class SideFriend
{
    readonly Transform root, sheet, head; readonly GameObject[] faces=new GameObject[3]; readonly float seed; readonly int slot;
    internal SideFriend(SideStage s,string who,int i)
    {
        slot=i; seed=i*1.7f; root=s.Group(who,V.zero); sheet=s.Group("Sheet",V.zero,root);
        s.Take(who+"_Body",sheet); head=s.Take(who+"_Head",sheet); for(int k=0;k<3;k++) faces[k]=s.Take(who+"_Face"+k,head).gameObject; foreach(Transform c in root.GetComponentsInChildren<Transform>(true)) c.gameObject.SetActive(true);
        for(int k=0;k<3;k++) faces[k].SetActive(k==2); s.Dress(root,2.6f,.04f); root.localScale=V.one*1.7f; root.gameObject.SetActive(false);
    }
    internal void Hide() => root.gameObject.SetActive(false);
    /// t 秒前開始從門裡走到排好的位置。
    internal void Come(V door,float t)
    {
        t-=slot*.28f; root.gameObject.SetActive(t>0); if(t<=0) return; float k=Mathf.Clamp01(t/1.1f), hop=Mathf.Abs(Mathf.Sin((t+seed)*6)); V to=door+new V(-3.1f+slot*1.55f,0,-2.2f);
        root.localPosition=V.Lerp(door+new V(slot*.3f-.6f,0,1.4f),to,Mathf.SmoothStep(0,1,k))+V.up*(hop*(k<1?.16f:.26f)); sheet.localRotation=Quaternion.Euler(0,0,6*Mathf.Sin((t+seed)*6)); head.localRotation=Quaternion.Euler(0,0,-8*Mathf.Sin((t+seed)*6));
    }
}

/// 側門中間那道紫色裂縫，以及把它縫起來的金線。
internal sealed class SideTear
{
    const int Rows=26; internal const float High=5.1f;
    readonly Mesh mesh; readonly GameObject card; readonly Transform[] cross=new Transform[6]; readonly float[] pop=new float[6]; readonly V[] v=new V[Rows*2]; readonly Transform root;
    internal SideTear(SideStage s,Mesh m)
    {
        mesh=m; root=s.Group("Tear",V.zero); mesh.MarkDynamic(); var uv=new Vector2[Rows*2]; var n=new V[Rows*2]; var c=new Color[Rows*2]; var t=new int[(Rows-1)*6];
        for(int i=0;i<Rows;i++) for(int k=0;k<2;k++) { uv[i*2+k]=new(k,i/(Rows-1f)); n[i*2+k]=V.back; c[i*2+k]=Color.white; }
        for(int i=0;i<Rows-1;i++) { int a=i*2, q=i*6; t[q]=a; t[q+1]=a+2; t[q+2]=a+1; t[q+3]=a+1; t[q+4]=a+2; t[q+5]=a+3; }
        mesh.vertices=v; mesh.uv=uv; mesh.normals=n; mesh.colors=c; mesh.triangles=t; mesh.bounds=new Bounds(V.zero,V.one*60); card=s.Card("Purple",mesh,s.Sheet("LibFoldTear"),root);
        var gold=s.Mark(new Color(1,.78f,.18f,1),null,.5f); var bar=s.Square(1);
        for(int i=0;i<6;i++) { cross[i]=s.Group("Stitch "+i,new(0,.55f+i*.78f,-.12f),root); for(int k=0;k<2;k++) { var b=s.Card("Thread",bar,gold,cross[i]).transform; b.localScale=new(1.9f,.13f,1); b.localRotation=Quaternion.Euler(0,0,k==0?24:-24); } cross[i].localScale=V.zero; }
    }
    internal void Show(bool on) => root.gameObject.SetActive(on);
    /// width 是裂縫的寬度，sewn 是縫了幾針，fade 是線最後收進紙裡。
    internal void Set(V at,float width,int sewn,float fade,float time,float dt)
    {
        root.localPosition=at; card.SetActive(width>.01f);
        for(int i=0;i<Rows;i++) { float u=i/(Rows-1f), w=width*Mathf.Pow(Mathf.Sin(Mathf.PI*u),.6f)*(1+.16f*Mathf.Sin(time*3+u*17)), mid=.34f*width*Mathf.Sin(u*7+time*.7f)*Mathf.Sin(Mathf.PI*u); v[i*2]=new(mid-w,u*High,0); v[i*2+1]=new(mid+w,u*High,0); }
        mesh.vertices=v;
        for(int i=0;i<6;i++) { pop[i]=Mathf.MoveTowards(pop[i],i<sewn?1:0,dt*4); float k=pop[i], o=k+.45f*Mathf.Sin(k*Mathf.PI); cross[i].localScale=new V(o*(.45f+.55f*Mathf.Clamp01(width+.35f)),o,1)*fade; }
    }
}
}
