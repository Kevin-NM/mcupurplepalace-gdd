using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level06_Library
{
/// 門後四個區域的畫面：書架怎麼滑、閃電、彩色的光、鐵門。只照 LibrarySim 的狀態畫，不決定任何規則。
internal sealed class LibraryWings : MonoBehaviour
{
    [Serializable] sealed class Lit { public V[] flames,points; }
    [Serializable] sealed class LitAll { public Lit maze,storm,glass,vault; }
    static readonly Color[] dyes={new(1,.16f,.18f),new(.22f,.45f,1),new(1,.68f,.16f)};
    LibraryHall hall; LibrarySim sim; Transform eye;
    internal readonly Transform[] rooms=new Transform[5];
    readonly List<(Transform left,Transform right,V at)> doors=new(); readonly float[] ajar=new float[4]; float gate,drawn,lockGlow,chaseGlow;
    readonly List<(Light light,float power,float seed)> candles=new();
    // 迴轉書庫
    readonly List<(Transform body,int row,float off)> cases=new(); readonly Transform[] finds=new Transform[6]; readonly List<(Material m,int row,float z)> stars=new(); Transform hand;
    // 閱覽室
    Material sky; readonly List<Light> bolts=new(); ParticleSystem rain; float flash; Transform[] cloth=new Transform[2];
    // 彩窗室
    readonly Transform[] mirrors=new Transform[3],blooms=new Transform[3]; readonly Material[] petals=new Material[3],roses=new Material[3],panes=new Material[3]; Material heart; readonly Light[] bloomLight=new Light[3]; Light roseLight,spotLight; Material nightLamp;
    readonly List<(Transform t,Material m)> rays=new(); Transform spotHalo; Material spotGlow; Transform glassBook;
    // 地下書庫
    Transform[] gates=new Transform[2]; Material crystal; Light crystalLight; Transform lockHalo;
    // 撿得起來的東西
    readonly List<Transform> wads=new(),plates=new(); readonly List<Material> plateGlow=new(); Transform thrown;
    // 聲音的圈
    sealed class Ring { public LineRenderer t; public Material m; public float age,size; public bool heard; } readonly List<Ring> rings=new(); int ringNext;

    internal static V U(System.Numerics.Vector3 p) => new(p.X,p.Y,p.Z);

    internal void Build(LibraryHall h,LibrarySim s,Transform reader)
    {
        hall=h; sim=s; eye=reader; var lights=JsonUtility.FromJson<LitAll>(Resources.Load<TextAsset>("LibraryLights").text);
        rooms[0]=hall.root; string[] names={"LibraryMaze","LibraryStorm","LibraryGlass","LibraryVault"}; var lit=new[]{lights.maze,lights.storm,lights.glass,lights.vault};
        hall.Load("LibraryFolk").name="Folk";
        for(int i=0;i<4;i++)
        {
            var t=new GameObject(names[i]+" room").transform; t.SetParent(hall.transform,false); rooms[i+1]=t; hall.Load(names[i]).SetParent(t,true); foreach(var p in lit[i].flames) hall.Fire(p,t);
            foreach(var p in Thin(lit[i].flames,i==3?2.2f:1.6f)) Burn(p+V.up*.25f,new Color(1,.58f,.26f),i==3?2.4f:1.9f,i==3?6.5f:5.2f,t);
            foreach(var p in lit[i].points) { if(i==0 && p.y>2.6f) { Burn(p,new Color(1,.62f,.30f),1.6f,4.6f,t); continue; } var glow=hall.Card("Lamp glow",hall.Square(1.3f),hall.Glow(7,new Color(.09f,.24f,.11f),Resources.Load<Texture2D>("LibSoft")),t).transform; glow.localPosition=p; Burn(p+V.up*.35f,new Color(.95f,.86f,.45f),1.0f,3.2f,t); }
        }
        hall.Paint("LibWingGlass").SetFloat("_Emit",.40f); hall.Paint("LibWingPrint").SetFloat("_Emit",.10f);
        Doors(); Maze(); Storm(); Glass(); Vault(); Things();
        hall.Dust(new(-14.5f,2,5.5f),new(14,3.6f,12),260,rooms[1]); hall.Dust(new(-6,2.2f,24.5f),new(11,4,16),300,rooms[2]); hall.Dust(new(8,2.6f,23.5f),new(13,5,14),320,rooms[3]); hall.Dust(new(0,-1.7f,-17),new(18,2.6f,19),300,rooms[4]);
        hall.Hide("MazeCase0","MazeCase1","MazeCase2","MazeEnd","MazeSign0","MazeSign1","MazeSign2","MazeSign3","MirrorBase","MirrorDisc","DoorFrame","DoorLeafL","DoorLeafR","WideFrame","WideLeafL","WideLeafR","Plate","Find0","Find1","Find2");
    }
    static IEnumerable<V> Thin(V[] all,float gap) { var kept=new List<V>(); foreach(var p in all) { bool ok=true; foreach(var q in kept) if((p-q).sqrMagnitude<gap*gap) ok=false; if(ok) kept.Add(p); } return kept; }
    void Burn(V p,Color c,float power,float range,Transform parent) => candles.Add((hall.Lamp("Candle",LightType.Point,p,c,power,range,parent),power,p.x*3.7f+p.z));

    void Doors()
    {
        for(int i=0;i<4;i++)
        {
            var d=sim.map.doors[i]; bool wide=d.w>2; string k=wide?"Wide":"Door"; var g=new GameObject("Door "+d.name).transform; g.SetParent(hall.transform,false); g.localPosition=new(d.x,0,d.z); g.localRotation=Quaternion.Euler(0,d.yaw-(i==0?180:0),0);
            hall.Copy(k+"Frame",g); var sign=hall.Take("DoorSign"+i); sign.SetParent(g,false); sign.localPosition=V.zero; sign.localRotation=Quaternion.identity;
            if(i==1) { g.localScale=new(1,.83f,1); sign.localScale=new(1,1/.83f,1); sign.localPosition=new(1.62f,-1.36f,.16f); }     // 二樓下面比較矮，牌子掛在門旁邊才看得到
            var l=hall.Copy(k+"LeafL",g); var r=hall.Copy(k+"LeafR",g); l.localPosition=new(-d.w/2,0,.02f); r.localPosition=new(d.w/2,0,.02f); doors.Add((l,r,g.localPosition));
        }
    }

    void Maze()
    {
        var t=rooms[1]; for(int r=0;r<4;r++)
        {
            for(int side=-1;side<=1;side+=2)
            {
                for(int k=0;k<6;k++) { var c=hall.Copy("MazeCase"+(r+k+(side>0?1:0))%3,t); c.localRotation=Quaternion.Euler(0,k%2*180,0); cases.Add((c,r,side*(sim.map.gapWidth/2+.06f+sim.map.caseWidth*(k+.5f)))); }
                var end=hall.Copy("MazeEnd",t); end.localRotation=Quaternion.Euler(0,side>0?0:180,0); cases.Add((end,r,side*(sim.map.gapWidth/2+.03f)));
            }
            for(int side=-1;side<=1;side+=2) { var sign=hall.Copy("MazeSign"+r,t); sign.localRotation=Quaternion.Euler(0,side>0?-90:90,0); sign.localScale=V.one*1.15f; cases.Add((sign,r,side*.001f)); }
            foreach(float z in new HashSet<float>(sim.map.rows[r].gaps)) { var m=hall.Glow(7,Color.black,Resources.Load<Texture2D>("LibSoft")); var halo=hall.Card("Rail star",hall.Square(1.2f),m,t).transform; halo.localPosition=new(sim.map.rows[r].x,.16f,z); stars.Add((m,r,z)); }
        }
        for(int i=0;i<finds.Length;i++) { var f=sim.map.finds[i]; finds[i]=hall.Copy("Find"+f.mark,t); finds[i].localRotation=Quaternion.Euler(0,f.side>0?-90:90,0); }
        hand=hall.Take("MazeHand",t);
    }

    void Storm()
    {
        var t=rooms[2]; sky=hall.Glow(8,Color.white*.5f,Resources.Load<Texture2D>("LibWingStorm")); hall.Card("Storm sky",hall.Sheet(new(-16.5f,-2,12),new(-16.5f,-2,37),new(-16.5f,9,37),new(-16.5f,9,12)),sky,t);
        foreach(float z in new[]{18.9f,22.4f,25.9f,29.4f}) { bolts.Add(hall.Lamp("Lightning",LightType.Point,new(-11.2f,2.9f,z),new Color(.62f,.74f,1),0,9,t)); hall.Lamp("Window wash",LightType.Point,new(-11.2f,2.6f,z),new Color(.30f,.42f,.95f),1.1f,5.5f,t); }
        cloth[0]=hall.Take("CurtainNear",t); cloth[1]=hall.Take("CurtainFar",t);
        rain=new GameObject("Rain").AddComponent<ParticleSystem>(); rain.transform.SetParent(t,false); rain.transform.localPosition=new(-13.4f,6.5f,24.5f); rain.Stop();
        var m=rain.main; m.maxParticles=500; m.startLifetime=.75f; m.startSpeed=0; m.startSize=.025f; m.gravityModifier=0; m.prewarm=true; var e=rain.emission; e.rateOverTime=520; var s=rain.shape; s.shapeType=ParticleSystemShapeType.Box; s.scale=new(1.6f,.2f,17); var v=rain.velocityOverLifetime; v.enabled=true; v.x=new ParticleSystem.MinMaxCurve(0,0); v.y=new ParticleSystem.MinMaxCurve(-11,-9); v.z=new ParticleSystem.MinMaxCurve(-1.4f,-1.2f);
        var q=rain.GetComponent<ParticleSystemRenderer>(); q.sharedMaterial=hall.Glow(0,new Color(.16f,.20f,.34f),Resources.Load<Texture2D>("LibSoft")); q.renderMode=ParticleSystemRenderMode.Stretch; q.lengthScale=1; q.velocityScale=.05f; q.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; rain.Play();
    }

    void Glass()
    {
        var t=rooms[3]; for(int i=0;i<3;i++)
        {
            var at=sim.map.mirrors[i]; hall.Copy("MirrorBase",t).localPosition=new(at.x,0,at.z); mirrors[i]=hall.Copy("MirrorDisc",t); mirrors[i].localPosition=new(at.x,0,at.z);
            blooms[i]=hall.Take("Bloom"+i,t); petals[i]=hall.Skin(blooms[i],"LibWingGlass"); panes[i]=Clear(hall.Find("PaneGlass"+i)); roses[i]=hall.Skin(hall.Find(new[]{"RoseRed","RoseBlue","RoseGold"}[i]),"LibWingGlass");
            bloomLight[i]=hall.Lamp("Bloom light",LightType.Point,new(sim.map.flowers[i].x,1.8f,sim.map.flowers[i].z),dyes[i],0,6,t);
            hall.Lamp("Pane glow",LightType.Point,new(sim.map.panes[i].x,1.5f,sim.map.panes[i].z),dyes[i],.35f,2.6f,t);
        }
        heart=hall.Skin(hall.Find("RoseHeart"),"LibWingGlass"); roseLight=hall.Lamp("Rose light",LightType.Point,new(8,4,29.4f),new Color(.52f,.56f,1),2.6f,12,t); hall.Lamp("Room fill",LightType.Point,new(8,4.6f,21),new Color(.36f,.40f,.95f),1.8f,13,t);
        spotLight=hall.Lamp("Colour spot",LightType.Point,V.zero,Color.white,0,4,t); spotGlow=hall.Glow(7,Color.black,Resources.Load<Texture2D>("LibSoft")); spotHalo=hall.Card("Colour halo",hall.Square(1.6f),spotGlow,t).transform; nightLamp=hall.Skin(hall.Find("NightLamp"),"LibGlow");
        hall.Lamp("Night lamp",LightType.Point,new(sim.map.nightlamp.x+.3f,1.6f,sim.map.nightlamp.z),new Color(.5f,1,.78f),1.2f,4,t);
        for(int i=0;i<10;i++)
        {
            var m=hall.Glow(9,Color.black); var g=new GameObject("Ray").transform; g.SetParent(t,false); for(int k=0;k<4;k++) { float w=k<2?.17f:.05f; var side=k%2==0?new V(w,0,0):new V(0,w,0); hall.Card("Ray face",hall.Sheet(-side,side,side+V.forward,-side+V.forward),m,g); } rays.Add((g,m)); g.gameObject.SetActive(false);
        }
        // Glow 9 的淡出方向是 v，長度方向要換到 u。
        foreach(var (g,_) in rays) foreach(var f in g.GetComponentsInChildren<MeshFilter>()) f.sharedMesh.uv=new[]{new Vector2(0,0),new(0,1),new(1,1),new(1,0)};
    }

    readonly float[] paneGlow=new float[3];
    /// 看得穿的彩色玻璃：原本那片只留下影子擋住燈光，另外疊一層只加光的顏色。
    Material Clear(Transform pane)
    {
        var m=hall.Glow(9,Color.white*.26f); foreach(var f in pane.GetComponentsInChildren<MeshFilter>())
        {
            var mesh=f.sharedMesh; f.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            var g=hall.Card("Clear glass",mesh,m,f.transform); var c=g.GetComponent<MeshRenderer>(); var all=new Material[mesh.subMeshCount]; for(int i=0;i<all.Length;i++) all[i]=f.GetComponent<MeshRenderer>().sharedMaterials[i]==hall.Paint("LibPlain")?hall.Paint("LibPlain"):m; c.sharedMaterials=all;
        }
        return m;
    }

    void Vault()
    {
        var t=rooms[4]; gates[0]=hall.Take("GateL",t); gates[1]=hall.Take("GateR",t); crystal=hall.Skin(hall.Find("LockCrystal"),"LibWingGlass"); float y=sim.map.deep+sim.map.lamp.y; crystalLight=hall.Lamp("Lock light",LightType.Point,new(sim.map.lamp.x,y,sim.map.lamp.z+.6f),new Color(1,.74f,.34f),0,6,t);
        lockHalo=hall.Card("Lock halo",hall.Square(1.7f),hall.Glow(7,new Color(.55f,.34f,.10f),Resources.Load<Texture2D>("LibSoft")),t).transform; lockHalo.localPosition=new(sim.map.lamp.x,y,sim.map.lamp.z+.25f);
        hall.Lamp("Stair light",LightType.Point,new(0,1.2f,-2.2f),new Color(1,.60f,.30f),1.3f,5,t); hall.Lamp("Vault fill",LightType.Point,new(0,-.8f,-20),new Color(.44f,.36f,.95f),1.8f,13,t); hall.Lamp("Vault front",LightType.Point,new(0,-.8f,-9.5f),new Color(.40f,.42f,.95f),1.2f,11,t);
    }

    void Things()
    {
        foreach(var w in sim.wads) { var b=hall.Copy("PaperWad",hall.transform); b.localRotation=Quaternion.Euler(0,w.pos.X*97,0); wads.Add(b); }
        thrown=hall.Copy("PaperWad",hall.transform);
        for(int i=0;i<sim.plates.Length;i++)
        {
            var p=sim.map.plates[i]; var b=hall.Copy("Plate",rooms[p.room]); b.localPosition=new(p.x,p.y,p.z); b.localRotation=Quaternion.Euler(0,p.yaw+180,(i*37%13)-6); plates.Add(b);
            var m=hall.Glow(7,Color.black,Resources.Load<Texture2D>("LibSoft")); plateGlow.Add(m); hall.Card("Plate shine",hall.Square(.9f),m,b).transform.localPosition=new(0,0,-.05f);
        }
for(int i=0;i<8;i++) { var m=hall.Glow(0,Color.black); var l=new GameObject("Ripple").AddComponent<LineRenderer>(); l.transform.SetParent(hall.transform,false); l.transform.localRotation=Quaternion.Euler(90,0,0); l.alignment=LineAlignment.TransformZ; l.useWorldSpace=false; l.loop=true; l.positionCount=72; l.sharedMaterial=m; l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows=false; for(int k=0;k<72;k++) l.SetPosition(k,new(Mathf.Cos(k*Mathf.PI/36),Mathf.Sin(k*Mathf.PI/36),0)); l.gameObject.SetActive(false); rings.Add(new Ring{t=l,m=m,age=9}); }
    }

    /// 走路的圈：半徑就是聽得到的範圍。碰到耳朵會變成橘色。
    internal void Pulse(Ripple r) { var g=rings[ringNext++%rings.Count]; g.age=0; g.size=r.radius; g.heard=r.heard; g.t.transform.localPosition=U(r.at)+V.up*.05f; g.t.gameObject.SetActive(r.radius>1.2f); }

    internal bool Seen(int room) => rooms[room].gameObject.activeSelf;

    internal void Show(float dt)
    {
        int here=(int)sim.Room; var p=U(sim.pos);
        // 門：開放之後走近才推開，走遠自己關上，關著的時候後面不用畫。
        for(int i=0;i<4;i++)
        {
            var (l,r,at)=doors[i]; float d=new Vector2(at.x-p.x,at.z-p.z).magnitude; bool want=sim.Open(i+1) && (d<4.6f || here==i+1 && d<6.5f); ajar[i]=Mathf.MoveTowards(ajar[i],want?1:0,dt*(want?1.6f:1.1f)); float a=102*Mathf.SmoothStep(0,1,ajar[i]);
            l.localRotation=Quaternion.Euler(0,-a,0); r.localRotation=Quaternion.Euler(0,a,0);
        }
        for(int i=0;i<5;i++) { bool on=here==i || (i==0?ajar[here-1]>.01f:here==0 && ajar[i-1]>.01f); if(rooms[i].gameObject.activeSelf!=on) rooms[i].gameObject.SetActive(on); }
        foreach(var (light,power,seed) in candles) if(light.isActiveAndEnabled) light.intensity=power*(.82f+.34f*Mathf.PerlinNoise(Time.time*4.2f,seed));
        Air(dt); if(Seen(1)) ShowMaze(dt); if(Seen(2)) ShowStorm(dt); if(Seen(3)) ShowGlass(dt); if(Seen(4)) ShowVault(dt); ShowThings(dt);
    }

    static readonly (Color sky,Color ground,Color fog,float density)[] airs={(new(.092f,.128f,.290f),new(.076f,.050f,.128f),new(.030f,.046f,.135f),.030f),(new(.090f,.130f,.180f),new(.080f,.055f,.080f),new(.020f,.040f,.070f),.040f),(new(.090f,.105f,.270f),new(.060f,.045f,.115f),new(.026f,.032f,.110f),.034f),(new(.135f,.130f,.340f),new(.095f,.070f,.190f),new(.050f,.040f,.150f),.022f),(new(.110f,.100f,.235f),new(.070f,.050f,.110f),new(.030f,.022f,.075f),.045f)};
    readonly float[] share={1,0,0,0,0};
    void Air(float dt)
    {
        Color s=Color.clear,g=s,f=s; float d=0,sum=0; for(int i=0;i<5;i++) { share[i]=Mathf.MoveTowards(share[i],(int)sim.Room==i?1:0,dt*1.4f); sum+=share[i]; }
        for(int i=0;i<5;i++) { float k=share[i]/sum; var a=airs[i]; s+=a.sky*k; g+=a.ground*k; f+=a.fog*k; d+=a.density*k; }
        float w=hall.Warm*share[0]/sum,b=flash*.5f*share[2]/sum; s=Color.Lerp(s,new Color(.36f,.28f,.26f),w)+new Color(.5f,.6f,1)*b; g=Color.Lerp(g,new Color(.26f,.16f,.14f),w); f=Color.Lerp(f,new Color(.22f,.14f,.12f),w); PaintedStage.Air(s,g,f,Mathf.Lerp(d,.010f,w),Color.clear,0);
    }

    readonly Renderer[][] rowParts=new Renderer[4][]; readonly bool[] rowShade=new bool[4];
    void ShowMaze(float dt)
    {
        // 提燈只照得到旁邊兩排，遠的書架不用算影子。
        for(int i=0;i<4;i++)
        {
            if(rowParts[i]==null) { var l=new List<Renderer>(); foreach(var c in cases) if(c.row==i) l.AddRange(c.body.GetComponentsInChildren<Renderer>(true)); rowParts[i]=l.ToArray(); rowShade[i]=true; }
            bool near=Mathf.Abs(sim.map.rows[i].x-sim.pos.X)<4; if(near==rowShade[i]) continue; rowShade[i]=near; foreach(var q in rowParts[i]) q.shadowCastingMode=near?UnityEngine.Rendering.ShadowCastingMode.TwoSided:UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        foreach(var (body,row,off) in cases)
        {
            float z=sim.Gap(row)+off; bool on=z>-2.3f && z<13.3f; if(body.gameObject.activeSelf!=on) body.gameObject.SetActive(on); if(!on) continue; bool sign=Mathf.Abs(off)<.01f; float shake=sim.Sliding?.006f*Mathf.Sin(Time.time*47+off*9):0;
            body.localPosition=new(sim.map.rows[row].x+(sign?Mathf.Sign(off)*.12f:shake),sign?1.36f:0,z);
        }
        for(int i=0;i<finds.Length;i++) { bool on=sim.FindOut(i) && !(i==sim.answer && (sim.carrying==(int)Tome.Index || sim.returned[(int)Tome.Index])); finds[i].gameObject.SetActive(on); if(!on) continue; float bob=Mathf.Sin(Time.time*1.6f+i*2); finds[i].localPosition=U(sim.FindPos(i))+V.right*(sim.map.finds[i].side*.05f*bob); finds[i].localScale=V.one*1.08f; }
        bool soon=sim.UntilSlide<2.2f || sim.Sliding; foreach(var (m,row,z) in stars) { bool next=Mathf.Abs(sim.NextGap(row)-z)<.1f; m.SetColor("_Color",new Color(1,.66f,.22f)*(next?soon?.42f+.30f*Mathf.Sin(Time.time*9):.13f:.0f)); }
        float turn=sim.mazeClock/LibrarySim.Beat*360; hand.localRotation=Quaternion.Euler(0,0,turn);
    }

    void ShowStorm(float dt)
    {
        float t=sim.SinceFlash,k=0; if(sim.Room==Hall.Storm && t>=0 && t<1.2f) { k=Mathf.Exp(-t*7); if(sim.BigNext && t>.4f) k+=1.25f*Mathf.Exp(-(t-.4f)*5); }
        flash=Mathf.Max(k,flash-dt*4); sky.SetColor("_Color",new Color(.55f,.62f,.85f)*(.55f+3.2f*flash)); foreach(var b in bolts) b.intensity=26*flash;
        float want=sim.passage?1:0; drawn=Mathf.MoveTowards(drawn,want,dt*.8f); foreach(var c in cloth) c.localScale=new(1+.8f*drawn,1,Mathf.Lerp(1,.16f,Mathf.SmoothStep(0,1,drawn)));
    }

    void ShowGlass(float dt)
    {
        for(int i=0;i<3;i++)
        {
            mirrors[i].localRotation=Quaternion.Euler(0,sim.mirrorYaw[i],0); float b=sim.bloomed[i]?1:sim.bloom[i],e=Mathf.SmoothStep(0,1,b); blooms[i].localScale=V.one*Mathf.Lerp(.62f,1.15f,e); blooms[i].Rotate(0,dt*(sim.bloomed[i]?24:0),0,Space.Self); petals[i].SetFloat("_Emit",.18f+1.5f*e); bloomLight[i].intensity=4.5f*e;
            float r=roses[i].GetFloat("_Emit"); roses[i].SetFloat("_Emit",Mathf.MoveTowards(r,sim.bloomed[i]?1.55f:.30f,dt*.9f)); bool hit=false; foreach(var (_,c) in sim.beamPath) if(c==i) hit=true; paneGlow[i]=Mathf.MoveTowards(paneGlow[i],hit?.80f:.26f,dt*3); panes[i].SetColor("_Color",Color.white*paneGlow[i]);
        }
        float all=0; for(int i=0;i<3;i++) if(sim.bloomed[i]) all+=1/3f; heart.SetFloat("_Emit",.3f+1.4f*sim.glassBook); roseLight.color=Color.Lerp(new Color(.52f,.56f,1),new Color(1,.80f,.62f),all); roseLight.intensity=2.6f+6*all; nightLamp.SetFloat("_Emit",sim.mothSettled?2.2f:1.2f+.2f*Mathf.Sin(Time.time*2));
        int n=0; var path=sim.beamPath; bool end=false; for(int i=1;i<path.Count && n<rays.Count;i++)
        {
            var (to,color)=path[i]; if(color<0 && i==1) continue; V a=U(path[i-1].p),b=U(to); float len=(b-a).magnitude; if(len<.05f) continue; var (g,m)=rays[n++]; g.gameObject.SetActive(true); g.localPosition=a; g.localRotation=Quaternion.LookRotation(b-a); g.localScale=new(1,1,len); m.SetColor("_Color",(color<0?new Color(1,.85f,.55f):dyes[color])*(.34f+.03f*Mathf.Sin(Time.time*11+i)));
            if(i==path.Count-1) { end=true; var c=color<0?new Color(1,.85f,.55f):dyes[color]; spotHalo.localPosition=b-(b-a).normalized*.12f; spotGlow.SetColor("_Color",c*.7f); spotLight.transform.localPosition=b-(b-a).normalized*.4f; spotLight.color=c; spotLight.intensity=3.2f; }
        }
        for(;n<rays.Count;n++) rays[n].t.gameObject.SetActive(false); if(!end) { spotGlow.SetColor("_Color",Color.black); spotLight.intensity=0; }
    }

    void ShowVault(float dt)
    {
        gate=Mathf.MoveTowards(gate,sim.gateOpen?1:0,dt*.7f); float a=98*Mathf.SmoothStep(0,1,gate); gates[0].localRotation=Quaternion.Euler(0,a,0); gates[1].localRotation=Quaternion.Euler(0,-a,0);
        lockGlow=Mathf.MoveTowards(lockGlow,sim.gateOpen?1:sim.lockCharge,dt*4); crystal.SetFloat("_Emit",.5f+.12f*Mathf.Sin(Time.time*2.4f)+2.2f*lockGlow); crystalLight.intensity=.9f+7*lockGlow; lockHalo.localScale=V.one*(.75f+.5f*lockGlow+.04f*Mathf.Sin(Time.time*2.4f));
        chaseGlow=Mathf.MoveTowards(chaseGlow,sim.chase?1:0,dt*1.5f); if(chaseGlow>0) eye.localPosition+=new V(Mathf.PerlinNoise(Time.time*14,0)-.5f,Mathf.PerlinNoise(0,Time.time*14)-.5f,0)*.035f*chaseGlow;
    }

    void ShowThings(float dt)
    {
        for(int i=0;i<wads.Count;i++)
        {
            var w=sim.wads[i]; bool on=!w.held && Seen((int)w.room); if(wads[i].gameObject.activeSelf!=on) wads[i].gameObject.SetActive(on); if(!on) continue; float k=Mathf.Clamp01(w.rest/.8f); wads[i].localPosition=U(w.pos); wads[i].localScale=new V(1+.35f*k,1-.55f*k*Mathf.Abs(Mathf.Cos(k*9)),1+.35f*k);
        }
        thrown.gameObject.SetActive(sim.flying); if(sim.flying) { thrown.localPosition=U(sim.shot); thrown.Rotate(640*dt,300*dt,0); }
        for(int i=0;i<plates.Count;i++)
        {
            bool on=!sim.plates[i]; if(plates[i].gameObject.activeSelf!=on) plates[i].gameObject.SetActive(on); if(!on || !plates[i].gameObject.activeInHierarchy) continue; var q=sim.map.plates[i]; bool lit=sim.Lit(new System.Numerics.Vector3(q.x,q.y,q.z),24,9); float twinkle=Mathf.Pow(Mathf.Max(0,Mathf.Sin(Time.time*1.3f+i)),12);
            plateGlow[i].SetColor("_Color",new Color(1,.80f,.40f)*(lit?.55f+.15f*Mathf.Sin(Time.time*7):.04f+.20f*twinkle));
        }
        foreach(var g in rings) if(g.t.gameObject.activeSelf)
        {
            g.age+=dt; float life=.50f+g.size*.060f,k=g.age/life; if(k>1.35f) { g.t.gameObject.SetActive(false); continue; } float s=g.size*(1-Mathf.Pow(1-Mathf.Clamp01(k),2)); g.t.transform.localScale=new(s,s,1); g.t.widthMultiplier=g.heard?.11f:.06f; g.m.SetColor("_Color",(g.heard?new Color(1,.46f,.16f):new Color(.22f,.70f,.66f))*(g.heard?.62f:.30f)*Mathf.Clamp01(1.35f-k));
        }
    }
}
}
