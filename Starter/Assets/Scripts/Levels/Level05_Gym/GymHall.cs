using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;

namespace MingChuan.Level05_Gym
{
/// 體育館的樣子：地板整片變成紫霧，器材一塊塊浮在上面。規則都在 GymSim，這裡只負責畫出來、擺鏡頭。
internal sealed class GymHall : PaintedStage
{
    internal static readonly Color Orange=new(.96f,.50f,.12f), Gold=new(1,.80f,.30f), Purple=new(.56f,.28f,.86f), Green=new(.30f,.86f,.46f), Red=new(.90f,.24f,.18f);
    sealed class Mold { internal Mesh mesh; internal Material[] skins; internal Q turn; internal V size, home; }
    readonly Dictionary<string,Mold> molds=new();
    internal GymSim sim; internal Camera view; internal GymBear bear; internal ParticleSystem dust, sparks, confetti, mist, leaves, wind;
    Transform[] gear, foes, medals, stars, suits, cloths, idle; Transform[][] foeParts; float[] gearKick, flip, foePop; Material[] outlines; Transform[] ghosts; readonly Transform[] shots=new Transform[14]; Transform[] blades; readonly List<(Transform t,float seed,V at,int kind)> bobs=new();
    struct Fan { internal Transform t; internal V at; internal float seed, yaw; } readonly List<Fan> crowd=new(); internal float cheer; Transform rimNet, grand, waveFace; Material goo, poolGoo; Transform sea, pool; Mesh waveMesh; V[] waveV; GameObject waveBody; internal float age, kick, drain; Transform mark, ring; Material markSkin, ringSkin; Transform lane; Material laneSkin; Light sun;
    // 鏡頭：位置跟著小熊，方向由路線決定，玩家不用管
    internal float rise=1; float along, yaw, pitch, far, height, lift; V look, lead; internal bool free; V freeLook; float freeYaw, freePitch, freeFar, freeFollow=3; internal float Yaw => yaw;

    // ---------------------------------------------------------------- 模型
    void Melt(string box)
    {
        var around=Q.Euler(0,180,0); foreach(var f in Resources.Load<GameObject>(box).GetComponentsInChildren<MeshFilter>())
        {
            var m=f.GetComponent<MeshRenderer>().sharedMaterials; var p=new Material[m.Length]; for(int i=0;i<m.Length;i++) p[i]=Paint(m[i].name); molds[f.name]=new Mold{mesh=f.sharedMesh,skins=p,turn=around*f.transform.rotation,size=f.transform.lossyScale,home=around*f.transform.position};
        }
    }
    /// 一個零件：支點沒有旋轉，方便用關卡座標操作。mirror 是左右對稱的另一邊。
    internal Transform Part(string name,Transform parent,bool mirror=false,bool shadow=true)
    {
        var k=molds[name]; var pivot=new GameObject(name).transform; pivot.SetParent(parent?parent:transform,false); pivot.localPosition=new V(mirror?-k.home.x:k.home.x,k.home.y,k.home.z); if(mirror) pivot.localScale=new V(-1,1,1);
        var g=new GameObject("Paint",typeof(MeshFilter),typeof(MeshRenderer)).transform; g.SetParent(pivot,false); g.localRotation=k.turn; g.localScale=k.size; g.GetComponent<MeshFilter>().sharedMesh=k.mesh; var r=g.GetComponent<MeshRenderer>(); r.sharedMaterials=k.skins; r.shadowCastingMode=shadow?ShadowCastingMode.On:ShadowCastingMode.Off; r.lightProbeUsage=LightProbeUsage.Off; r.reflectionProbeUsage=ReflectionProbeUsage.Off; return pivot;
    }
    internal Material Guide(float mode,Color color,Texture mask=null) { var m=Keep(new Material(Resources.Load<Shader>("LibraryGuide"))); m.SetFloat("_Mode",mode); m.SetColor("_Color",color); if(mask) m.SetTexture("_BaseMap",mask); return m; }
    ParticleSystem Puff(string name,Color color,string mask,float life,float size,float speed,float gravity) { var p=Puffs(name,color,life,size,speed,gravity,mask); p.GetComponent<ParticleSystemRenderer>().sharedMaterial=Guide(2,color,Resources.Load<Texture2D>(mask)); return p; }
    static V At(float x,float y,float z) => new(x,y,z);

    internal void Build(GymSim s)
    {
        sim=s; soft=Resources.Load<Texture2D>("LibSoft"); transform.position=new V(3100,150,-2400); var map=s.map;
        void Look(string n,float spec,float gloss,float emit) { var m=Paint(n); m.SetFloat("_Spec",spec); m.SetFloat("_Gloss",gloss); m.SetFloat("_Emit",emit); }
        Look("LibGymPrint",.14f,22,.06f); Look("LibDineTile",.40f,44,0); Look("LibTile",.45f,50,0); Look("LibPlain",.18f,24,0); Look("LibShiny",.75f,60,0); Look("LibPanel",.42f,40,0); Look("LibRubber",.12f,16,0); Look("LibDaySky",0,20,1.1f); Look("LibGlow",0,20,1.3f); Look("LibCourt",.40f,54,0);
        Load("GymHall"); foreach(var n in new[]{"Walls"}) Shadows(Find(n),false); Melt("GymKit"); Melt("GymCast"); Air(new Color(.52f,.50f,.68f),new Color(.36f,.24f,.46f),new Color(.58f,.40f,.76f),.0020f,new Color(1.42f,1.20f,.90f,1),.62f);
        sun=Lamp("Window sun",LightType.Directional,V.zero,new Color(1,.90f,.72f),1.35f,1); sun.transform.localRotation=Q.Euler(50,-34,0); Sharp(sun);
        // ---- 紫霧
        goo=Keep(new Material(Resources.Load<Shader>("LibraryGoo"))); goo.SetFloat("_Level",.58f); goo.SetFloat("_Scale",.46f); goo.SetFloat("_Crest",.34f); poolGoo=Own(goo); poolGoo.SetFloat("_Level",.80f); poolGoo.SetFloat("_Scale",.62f); sea=Card("Fog floor",Sheet(new(-98,0,-64),new(104,0,-64),new(104,0,113),new(-98,0,113)),goo).transform;
        var floor=Sheet(new(-98,-.9f,-64),new(104,-.9f,-64),new(104,-.9f,113),new(-98,-.9f,113)); floor.uv=new Vector2[]{new(0,0),new(34,0),new(34,30),new(0,30)}; Card("Real floor",floor,Paint("LibCourt"));
        foreach(var p in map.pools) { float x0=Mathf.Min(p.x0,p.x1), x1=Mathf.Max(p.x0,p.x1); pool=Card("Pool fog",Sheet(new(x0,p.y,p.z0),new(x1,p.y,p.z0),new(x1,p.y,p.z1),new(x0,p.y,p.z1)),poolGoo).transform; }
        BuildWave(); Mists(); Shafts();
        // ---- 平台
        int n0=map.blocks.Length; gear=new Transform[n0]; gearKick=new float[n0]; flip=new float[n0]; ghosts=new Transform[n0]; outlines=new[]{Guide(0,new Color(1,.42f,.34f,.75f)),Guide(0,new Color(.42f,.66f,1,.75f))}; foreach(var o in outlines) { o.SetFloat("_Fill",.10f); o.SetFloat("_Line",.95f); }
        for(int i=0;i<n0;i++)
        {
            var b=map.blocks[i]; gear[i]=Part($"Blk{i:00}",transform); gear[i].localPosition=At(b.x,b.y,b.z); var mode=(BlockMode)b.mode; if(mode is BlockMode.Red or BlockMode.Blue) { ghosts[i]=Card("Ghost",Flat(1),outlines[mode==BlockMode.Red?0:1]).transform; ghosts[i].localPosition=At(b.x,b.y-.05f,b.z); ghosts[i].localScale=At(b.w*.96f,1,b.d*.96f); }
        }
        // ---- 對手
        int n1=map.foes.Length; foes=new Transform[n1]; foeParts=new Transform[n1][]; foePop=new float[n1]; for(int i=0;i<n1;i++)
        {
            var e=map.foes[i]; var root=Group("Foe "+e.kind,At(e.x,e.y,e.z)); foes[i]=root; foeParts[i]=s.Kind(i) switch
            {
                FoeKind.Crab => new[]{Part("Crab_Body",root),Part("Crab_Leg",root),Part("Crab_Leg",root,true),Part("Crab_Claw",root),Part("Crab_Claw",root,true)},
                FoeKind.Ball => new[]{Part("RollBall",root)}, FoeKind.Gun => new[]{Part("Gun_Body",root),Part("Gun_Barrel",root)}, FoeKind.Bull => new[]{Part("Bull_Body",root),Part("BullDizzy",root)}, _ => new[]{Part("Glove_Base",root),Part("Glove_Spring",root),Part("Glove_Fist",root)}
            };
            if(s.Kind(i)==FoeKind.Ball) { foeParts[i][0].localPosition=V.up*e.r; foeParts[i][0].localScale=V.one*e.r; }
        }
        for(int i=0;i<shots.Length;i++) { shots[i]=Part("Shot",transform); shots[i].gameObject.SetActive(false); }
        // ---- 會撿的、會抓的、會穿過去的
        Transform[] Many(string n,int count,System.Func<int,V> at) { var a=new Transform[count]; for(int i=0;i<count;i++) { a[i]=Part(n=="Hoop" && map.hoops[i].y>13?"HoopHang":n,transform); a[i].localPosition=at(i); } return a; }
        medals=Many("Medal",map.coins.Length,i=>At(map.coins[i].x,map.coins[i].y,map.coins[i].z)); stars=Many("Star",map.stars.Length,i=>At(map.stars[i].x,map.stars[i].y,map.stars[i].z)); suits=Many("Shuttle",map.suits.Length,i=>At(map.suits[i].x,map.suits[i].y-.2f,map.suits[i].z));
        for(int i=0;i<map.bars.Length;i++) { var b=Part("Bar",transform); b.localPosition=At(map.bars[i].x,map.bars[i].y,map.bars[i].z); b.localRotation=Q.Euler(0,map.bars[i].yaw,0); }
        idle=Many("Hoop",map.hoops.Length,i=>At(map.hoops[i].x,map.hoops[i].y,map.hoops[i].z)); grand=Part("GrandHoop",transform); grand.localPosition=At(map.final.x,map.final.y,map.final.z);
        cloths=new Transform[map.flags.Length*2]; for(int i=0;i<map.flags.Length;i++) { var f=map.flags[i]; var at=PoleAt(i); Part("Pole",transform).localPosition=at; for(int k=0;k<2;k++) { var c=Part(k==0?"FlagOff":"FlagOn",transform); c.localPosition=at+V.up*2.55f; cloths[i*2+k]=c; } }
        blades=new Transform[map.fans.Length]; for(int i=0;i<map.fans.Length;i++) { var f=map.fans[i]; Part("Fan_Case",transform).localPosition=At(f.x,f.y0+.6f,f.z); blades[i]=Part("Fan_Blade",transform); blades[i].localPosition=At(f.x,f.y0+.3f,f.z); }
        // ---- 小熊、影子、特效
        bear=new GymBear(); bear.Build(this); markSkin=Guide(2,new Color(.06f,.02f,.14f,.62f),soft); mark=Card("Shadow",Flat(1),markSkin).transform; ringSkin=Guide(2,new Color(1,.93f,.62f,.9f),Resources.Load<Texture2D>("LibRing")); ring=Card("Landing",Flat(1),ringSkin).transform; laneSkin=Guide(1,Red); laneSkin.SetFloat("_Fill",.35f); lane=Card("Charge",Flat(1),laneSkin).transform; lane.gameObject.SetActive(false);
        dust=Puff("Dust",new Color(1,.98f,.94f,.75f),"LibSoft",.5f,.5f,1.8f,-.04f); sparks=Puff("Sparks",new Color(1,.88f,.36f,1),"LibStar",.6f,.34f,4.2f,.3f); mist=Puff("Mist",new Color(.60f,.30f,.92f,.8f),"LibSoft",1.0f,1.2f,2.6f,-.06f); wind=Puff("Wind",new Color(1,1,1,.45f),"LibSoft",.9f,.24f,.4f,-.55f); leaves=Puff("Feathers",new Color(1,1,1,.95f),"LibSoft",.8f,.22f,2.4f,.18f);
        confetti=Puff("Confetti",Color.white,"LibCard",3.4f,.26f,9,.42f); var cm=confetti.main; var g=new Gradient{mode=GradientMode.Fixed}; g.SetKeys(new[]{new GradientColorKey(new Color(1,.45f,.16f),.25f),new GradientColorKey(new Color(1,.80f,.28f),.5f),new GradientColorKey(new Color(.36f,.80f,.52f),.7f),new GradientColorKey(new Color(.36f,.62f,.98f),.88f),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,1)}); cm.startColor=new ParticleSystem.MinMaxGradient(g){mode=ParticleSystemGradientMode.RandomColor};
        Crowd(); view=View("Gym view",34,330,"GymGrade"); view.backgroundColor=new Color(.80f,.66f,.90f); if(!SystemInfo.usesReversedZBuffer) view.nearClipPlane=.6f; Snap(); Tick(0);
    }
    /// 旗杆立在復活點旁邊，不擋路；擂台的旗子靠邊角。
    V PoleAt(int i) { var f=sim.map.flags[i]; return i==3?At(f.x-4.6f,f.y,f.z-.6f):At(f.x-.6f,f.y,f.z+2.7f); }

    /// 南邊高窗照進來的光柱，斜斜落在沒有路的霧面上。
    void Shafts()
    {
        var m=Glow(1,new Color(.34f,.27f,.17f)); var way=sun.transform.localRotation*V.forward; foreach(var (x,z,w) in new[]{(-38f,-4f,7f),(-14f,10f,9f),(16f,4f,7f),(44f,14f,9f),(66f,-6f,6f),(-58f,28f,8f),(28f,36f,8f),(-28f,72f,7f),(24f,88f,7f),(92f,24f,7f)}) { var end=At(x,0,z); var top=end-way*46; var side=V.Cross(way,V.forward).normalized*w*.5f; var mesh=Sheet(top-side,end-side,end+side,top+side); Card("Sunbeam",mesh,m); }
    }
    void Mists()
    {
        var quad=Square(1); var skins=new[]{Guide(4,new Color(.50f,.26f,.80f,.34f),soft),Guide(4,new Color(.70f,.46f,.94f,.26f),soft)}; var dice=new System.Random(8); foreach(var (x,z) in new[]{(-66f,-20f),(-50f,2f),(-30f,-4f),(-8f,2f),(14f,2f),(30f,0f),(50f,-2f),(66f,2f),(-62f,24f),(-34f,24f),(-6f,28f),(20f,30f),(48f,28f),(92f,-10f),(92f,34f),(-80f,-30f),(-82f,60f),(60f,-4f),(96f,70f)}) { var c=Card("Fog bank",quad,skins[dice.Next(2)]).transform; c.localPosition=At(x,1.5f,z); c.localScale=At(26,7,1)*(.8f+.6f*(float)dice.NextDouble()); }
        for(int i=0;i<34;i++) { float x=-84+176*(float)dice.NextDouble(), z=-24+66*(float)dice.NextDouble(); if(x>66 && x<90) continue; int k=dice.Next(5); var b=Part("Bob"+k,transform); bobs.Add((b,(float)dice.NextDouble()*9,At(x,.15f,z),k)); }
    }
    /// 觀眾：二樓看台滿滿的，霧裡還有幾艘橡皮艇。小熊做了厲害的事他們會跳起來。
    void Crowd()
    {
        var dice=new System.Random(21); float R(float a,float b) => a+(b-a)*(float)dice.NextDouble();
        foreach(var (a,b) in new[]{(-71f,-47f),(-40f,-15f),(-8f,17f),(24f,48f)}) for(int k=0;k<3;k++) for(float x=a;x<b;x+=1.35f) if(dice.NextDouble()<.50) Sit("Cheer"+dice.Next(7),At(x+R(-.2f,.2f),15.6f+.7f*k,99.3f+2.2f*k),R(150,206));
        foreach(var (x,z,w) in new[]{(-52f,-20f,3),(-12f,-19f,2),(28f,-20f,3),(66f,8f,2),(24f,36f,3),(92f,2f,2),(92f,38f,3),(-14f,66f,3),(-52f,64f,2),(66f,80f,3)}) { var boat=Part("Dinghy",transform); boat.localScale=V.one*1.5f; bobs.Add((boat,R(0,9),At(x,.1f,z),9)); for(int i=0;i<w;i++) { float t=i*6.283f/w+.5f; var q=Part("Cheer"+dice.Next(7),boat); q.localPosition=At(.52f*Mathf.Cos(t),.05f,.40f*Mathf.Sin(t)); q.localScale=V.one*.8f; crowd.Add(new Fan{t=q,at=q.localPosition,seed=R(0,9),yaw=R(150,210)}); } }
        void Sit(string n,V at,float turn) { var q=Part(n,transform,false,false); q.localPosition=at; q.localScale=V.one*1.12f; crowd.Add(new Fan{t=q,at=at,seed=R(0,9),yaw=turn}); }
    }

    // ---------------------------------------------------------------- 大浪：一道往前捲的紫霧牆，前面長著一張臉
    const int WaveN=20, WaveM=16;
    void BuildWave()
    {
        waveV=new V[(WaveN+1)*(WaveM+1)]; var t=new List<int>(); for(int j=0;j<WaveM;j++) for(int i=0;i<WaveN;i++) { int a=j*(WaveN+1)+i; t.AddRange(new[]{a,a+WaveN+1,a+1,a+1,a+WaveN+1,a+WaveN+2}); } waveMesh=Keep(new Mesh{name="Wave",vertices=waveV,triangles=t.ToArray()}); waveMesh.MarkDynamic();
        var m=Own(goo); m.SetFloat("_Tall",.85f); m.SetFloat("_Level",1.0f); m.SetFloat("_Scale",.7f); m.SetFloat("_Crest",.6f); waveBody=Card("Wave",waveMesh,m); waveBody.SetActive(false); waveFace=Part("WaveFace",transform); waveFace.gameObject.SetActive(false);
    }
    void Wave(float dt)
    {
        bool on=sim.waving && drain<=0; if(waveBody.activeSelf!=on) { waveBody.SetActive(on); waveFace.gameObject.SetActive(on); } if(!on) return; float front=sim.wave, z0=sim.map.final.z-9.5f, z1=sim.map.final.z+11;
        // 側面的輪廓：從霧面拱上來，頂端往前捲。s 由後往前走一圈
        for(int j=0;j<=WaveM;j++) for(int i=0;i<=WaveN;i++)
        {
            float s=i/(float)WaveN, w=j/(float)WaveM, z=Mathf.Lerp(z0,z1,w), swell=1+.10f*Mathf.Sin(age*2.1f+w*7)+.05f*Mathf.Sin(age*3.7f+w*15); float edge=Mathf.Clamp01(Mathf.Min(w,1-w)*5+.35f), top=(18.6f+1.2f*Mathf.Sin(age*2.6f))*swell*edge*(.12f+.88f*rise); float x,y;
            if(s<.6f) { float k=s/.6f; x=-46+44*k; y=top*Mathf.SmoothStep(0,1,k); } else { float a=(s-.6f)/.4f*4.2f; x=-2+3.4f*Mathf.Sin(a)*swell+1.2f*a*.35f; y=top-3.6f*(1-Mathf.Cos(a))-(s>.9f?(s-.9f)*10*(top-7):0); } waveV[j*(WaveN+1)+i]=At(front+x,y-.2f,z);
        }
        waveMesh.vertices=waveV; waveMesh.bounds=new Bounds(At(front-20,8,sim.map.final.z),At(70,40,40)); waveFace.gameObject.SetActive(rise>.5f); waveFace.localPosition=At(front-3.0f,1.6f+16.6f*rise+.5f*Mathf.Sin(age*3),sim.map.final.z-3.4f); waveFace.localRotation=Q.Euler(30+6*Mathf.Sin(age*2.3f),6,4*Mathf.Sin(age*5)); if(Random.value<dt*26) Burst(mist,transform.TransformPoint(At(front+Random.Range(-1f,2.6f),Random.Range(9f,16f),Random.Range(z0+4,z1-4))),1);
    }

    // ---------------------------------------------------------------- 鏡頭
    /// 沿著路線的鏡頭點找最近的一段，方向與距離照比例混合。
    void Track(float snap)
    {
        var c=sim.map.cams; float best=1e9f, to=along; int from=snap>=1?0:Mathf.Max(0,(int)along-2), until=snap>=1?c.Length-1:Mathf.Min(c.Length-1,(int)along+4); for(int i=from;i<until;i++) { float ax=c[i].x,az=c[i].z,bx=c[i+1].x-ax,bz=c[i+1].z-az,l=bx*bx+bz*bz, k=l<.01f?0:Mathf.Clamp01(((sim.x-ax)*bx+(sim.z-az)*bz)/l), dx=ax+bx*k-sim.x, dz=az+bz*k-sim.z, d=dx*dx+dz*dz; if(d<best) { best=d; to=i+k; } } along=to;
    }
    internal void Snap() { if(sim==null) return; Track(1); (yaw,pitch,far)=Pose(); height=sim.y; lift=0; lead=V.zero; look=At(sim.x,sim.y,sim.z); }
    (float,float,float) Pose() { var c=sim.map.cams; int i=Mathf.Clamp((int)along,0,c.Length-2); float k=along-i; return (Mathf.LerpAngle(c[i].yaw,c[i+1].yaw,k),Mathf.Lerp(c[i].pitch,c[i+1].pitch,k),Mathf.Lerp(c[i].dist,c[i+1].dist,k)); }
    internal void Shot(V at,float distance,float down,float turn,float speed) { if(!free) { free=true; freeYaw=yaw; } freeLook=at; freeFar=distance; freePitch=down; freeYaw=turn; freeFollow=speed; }
    internal void Release() => free=false;
    internal void Cut() { look=freeLook; yaw=freeYaw; pitch=freePitch; far=freeFar; }
    void Film(float dt)
    {
        V p=Bear; float e; if(free) { e=1-Mathf.Exp(-freeFollow*dt); look=V.Lerp(look,freeLook,e); yaw=Mathf.LerpAngle(yaw,freeYaw,e); pitch=Mathf.Lerp(pitch,freePitch,e); far=Mathf.Lerp(far,freeFar,e); }
        else
        {
            Track(0); var (ty,tp,tf)=Pose(); e=1-Mathf.Exp(-2.2f*dt); yaw=Mathf.LerpAngle(yaw,ty,e); pitch=Mathf.Lerp(pitch,tp,e); far=Mathf.Lerp(far,tf*(sim.move==Move.Dunk?1.25f:1),e);
            // 高度：站在地上時跟上腳下，空中只在快要離開畫面時才動，跳起來畫面不會晃
            float target=sim.grounded||sim.move==Move.Hang?p.y:p.y>height+3.2f?p.y-3.2f:p.y<height-.4f?p.y+.4f:height; height=Mathf.Lerp(height,target,1-Mathf.Exp(-(sim.grounded?6:p.y<height?11:7)*dt));
            var going=new V(sim.vx,0,sim.vz)*.26f; if(sim.waving) going.x-=5.2f; lead=V.Lerp(lead,going,1-Mathf.Exp(-1.8f*dt)); look=V.Lerp(look,new V(p.x,height,p.z)+lead,1-Mathf.Exp(-14*dt));
        }
        // 比 16:9 窄的畫面往後退，左右看得到的範圍不變
        float wide=Mathf.Max(.5f,view.aspect); view.fieldOfView=2*Mathf.Atan(Mathf.Tan(17*Mathf.Deg2Rad)*Mathf.Max(1,1.7778f/wide))*Mathf.Rad2Deg; kick=Mathf.MoveTowards(kick,0,dt*2.2f); var q=Q.Euler(pitch,yaw,0); view.transform.localRotation=q*Q.Euler(0,0,kick*.6f*Mathf.Sin(age*47)); view.transform.localPosition=look+V.up*1.1f-q*V.forward*far*1.35f+V.up*(kick*.20f*Mathf.Sin(age*61));
    }
    /// 小熊畫出來的位置：上一步與這一步之間。
    internal V Bear { get { float k=sim.frozen?1:sim.Blend; return V.Lerp(At(sim.wasX,sim.wasY,sim.wasZ),At(sim.x,sim.y,sim.z),k); } }

    // ---------------------------------------------------------------- 每一格
    internal void Kick(int block,float power) { if(block>=0) gearKick[block]=Mathf.Clamp01(power); }
    internal void Pop(int foe) => foePop[foe]=1;
    internal void Tick(float dt)
    {
        age+=dt; cheer=Mathf.MoveTowards(cheer,0,dt*.55f); Gear(dt); Foes(dt); Things(dt); Wave(dt); Watch(dt); bear.Tick(dt); Ground(); Film(dt);
        if(drain>0) { drain+=dt; float k=Mathf.Clamp01((drain-.2f)/2.4f); sea.localPosition=V.down*(2.2f*k*k); pool.localPosition=V.down*(6*k*k); goo.SetFloat("_Level",.58f+1.2f*k); }
    }
    void Gear(float dt)
    {
        float k=sim.frozen?1:sim.Blend; for(int i=0;i<gear.Length;i++)
        {
            var b=sim.map.blocks[i]; ref var s=ref sim.blocks[i]; ref var w=ref sim.wasBlocks[i]; var mode=(BlockMode)b.mode; float hit=gearKick[i]=Mathf.MoveTowards(gearKick[i],0,dt*2.2f); if(mode==BlockMode.Still && hit<=0) continue;
            var p=At(Mathf.Lerp(w.x,s.x,k),Mathf.Lerp(w.y,s.y,k),Mathf.Lerp(w.z,s.z,k)); var t=gear[i]; switch(mode)
            {
                case BlockMode.Red: case BlockMode.Blue:
                {
                    // 換邊時整片翻過去；沒輪到的那一色只留下空框，一看就知道不能踩
                    float to=s.solid?0:1; flip[i]=Mathf.MoveTowards(flip[i],to,dt*6.5f); float f=Mathf.SmoothStep(0,1,flip[i]); t.localRotation=Q.Euler(86*f,0,0); t.localPosition=p+V.up*(-1.5f*f+.5f*Mathf.Sin(f*Mathf.PI))+V.forward*(b.d*.42f*f); t.localScale=V.one*(1-.35f*f); if(ghosts[i].gameObject.activeSelf!=f>.3f) ghosts[i].gameObject.SetActive(f>.3f); break;
                }
                case BlockMode.Spring: { float a=hit>0?Mathf.Sin((1-hit)*26)*hit:0; t.localScale=new V(1-.10f*a,1+.42f*a,1-.10f*a); t.localPosition=p+V.up*(.35f*a); break; }
                case BlockMode.Board: t.localPosition=p; t.localRotation=Q.Euler(18*s.sag/.18f*.35f+(hit>0?14*Mathf.Sin((1-hit)*30)*hit:0),0,0); break;
                case BlockMode.Drawer: t.localPosition=p+(s.t>0?new V(.05f*Mathf.Sin(age*70),0,.04f*Mathf.Sin(age*57)):V.zero); break;
                case BlockMode.Sink: t.localPosition=p; t.localRotation=Q.Euler(3*Mathf.Sin(age*1.7f+i)+(sim.ground==i?(sim.z-s.z)*5:0),0,3*Mathf.Sin(age*2.1f+i*2)-(sim.ground==i?(sim.x-s.x)*5:0)); break;
                case BlockMode.Doomed: { bool shake=s.t>0 && s.t<.55f; t.localPosition=p+(shake?new V(.09f*Mathf.Sin(age*83),0,.07f*Mathf.Sin(age*71)):V.zero); t.localRotation=s.t>.55f?Q.Euler(0,0,Mathf.Min(38,(s.t-.55f)*36)):Q.identity; if(t.gameObject.activeSelf==(s.t>3)) t.gameObject.SetActive(s.t<=3); break; }
                case BlockMode.Bridge: t.localPosition=p; if(t.gameObject.activeSelf!=s.t>.01f) t.gameObject.SetActive(s.t>.01f); break;
                default: t.localPosition=p; if(hit>0) t.localPosition+=V.down*(.10f*Mathf.Sin((1-hit)*Mathf.PI)*hit); break;
            }
        }
    }
    void Foes(float dt)
    {
        float k=sim.frozen?1:sim.Blend; bool aiming=false; for(int i=0;i<foes.Length;i++)
        {
            ref var f=ref sim.foes[i]; ref var w=ref sim.wasFoes[i]; var e=sim.map.foes[i]; var t=foes[i]; var part=foeParts[i]; foePop[i]=Mathf.MoveTowards(foePop[i],0,dt*3); bool show=!f.dead && drain<=0; if(t.gameObject.activeSelf!=show) t.gameObject.SetActive(show); if(!show) continue; if((t.localPosition-look).sqrMagnitude>3600) continue;
            var p=At(Mathf.Lerp(w.x,f.x,k),Mathf.Lerp(w.y,f.y,k),Mathf.Lerp(w.z,f.z,k)); t.localPosition=p; float hop=foePop[i]; switch(sim.Kind(i))
            {
                case FoeKind.Crab:
                {
                    bool flat=f.flat>0; float step=age*13+i, moving=flat?0:1, squash=flat?.34f+.10f*Mathf.Sin(age*30)*Mathf.Clamp01(f.flat-1.8f)*2:1+.05f*Mathf.Sin(step*2); float to=sim.x-p.x>0?1:-1; t.localRotation=Q.RotateTowards(t.localRotation,Q.Euler(0,Mathf.Clamp(-to*18,-24,24)*(Mathf.Abs(sim.x-p.x)<9?1:0),0),dt*160);
                    t.localScale=new V(flat?1.28f:1,Mathf.Lerp(squash,1.4f,hop*(flat?0:1)),flat?1.28f:1); part[0].localPosition=V.up*(.05f*Mathf.Abs(Mathf.Sin(step))*moving); for(int s=0;s<2;s++) { part[1+s].localRotation=Q.Euler(0,(s==0?1:-1)*13*Mathf.Sin(step+s*2)*moving,(s==0?1:-1)*5*Mathf.Cos(step)*moving); part[3+s].localRotation=Q.Euler(-12-14*Mathf.Sin(age*5+s*1.7f)*moving,0,0); } break;
                }
                case FoeKind.Ball: { float turn=(Mathf.Abs(e.bx-e.x)>Mathf.Abs(e.bz-e.z)?p.x:p.z)/e.r*Mathf.Rad2Deg; part[0].localRotation=Mathf.Abs(e.bx-e.x)>Mathf.Abs(e.bz-e.z)?Q.Euler(0,0,-turn):Q.Euler(turn,0,0); t.localScale=new V(1+.12f*hop,1-.2f*hop,1+.12f*hop); break; }
                case FoeKind.Gun: { t.localRotation=Q.Euler(0,e.yaw+180,0); float c=f.seen; float shake=c*c*.05f*Mathf.Sin(age*80); t.localScale=new V(1+.12f*c,1-.10f*c-.25f*hop,1+.12f*c); part[0].localPosition=new V(shake,0,0); part[1].localScale=V.one*(1+.35f*c); break; }
                case FoeKind.Bull:
                {
                    t.localRotation=Q.Euler(0,Mathf.LerpAngle(w.yaw,f.yaw,k)+180,0); part[1].gameObject.SetActive(f.mode==3); if(f.mode==3) part[1].localRotation=Q.Euler(0,age*220,0); float run=f.mode==2?1:0, jump=f.mode==0?.10f*Mathf.Abs(Mathf.Sin(age*4+i)):run*.16f*Mathf.Abs(Mathf.Sin(age*20)); part[0].localPosition=V.up*jump+(f.mode==1?new V(.07f*Mathf.Sin(age*66),0,.12f*f.t):V.zero); part[0].localRotation=Q.Euler(f.mode==1?-13:run*-17,0,f.mode==3?13*Mathf.Sin(age*7):0); t.localScale=V.one*(f.mode==1?1+.10f*Mathf.Sin(f.t*22)*.5f:1);
                    if(f.mode==1) { aiming=true; float a=f.yaw*Mathf.Deg2Rad; lane.localPosition=p+new V(Mathf.Sin(a),0,Mathf.Cos(a))*4.4f+V.up*.05f; lane.localRotation=Q.Euler(0,f.yaw,0); lane.localScale=new V(1.7f,1,8.4f); laneSkin.SetColor("_Color",new Color(1,.20f,.12f,Mathf.Clamp01(f.t*3)*.9f)); } break;
                }
                default: { t.localRotation=Q.Euler(0,e.yaw+180,0); float reach=.35f+(e.reach-.6f)*f.seen; if(f.mode==1) reach-=.22f; part[0].localPosition=f.mode==1?new V(.05f*Mathf.Sin(age*75),0,0):V.zero; part[1].localPosition=new V(0,.86f,0); part[1].localScale=new V(1,1,reach); part[2].localPosition=new V(0,.86f,-reach); part[2].localScale=V.one*(f.mode==2?1.35f:1.12f); break; }
            }
        }
        if(lane.gameObject.activeSelf!=aiming) lane.gameObject.SetActive(aiming);
        for(int i=0;i<shots.Length;i++) { ref var s=ref sim.shots[i]; if(shots[i].gameObject.activeSelf!=s.on) shots[i].gameObject.SetActive(s.on); if(s.on) { shots[i].localPosition=At(s.x+s.vx*sim.Blend*GymSim.Step,s.y+.04f*Mathf.Sin(age*20+i),s.z+s.vz*sim.Blend*GymSim.Step); shots[i].localRotation=Q.Euler(age*500,40*i,0); } }
    }
    void Things(float dt)
    {
        for(int i=0;i<medals.Length;i++) { bool on=!sim.coins[i]; var t=medals[i]; if(t.gameObject.activeSelf!=on) t.gameObject.SetActive(on); if(on && (t.localPosition-look).sqrMagnitude<1600) t.localRotation=Q.Euler(0,age*170+t.localPosition.x*14,0); }
        for(int i=0;i<stars.Length;i++) { bool on=!sim.stars[i]; var t=stars[i]; if(t.gameObject.activeSelf!=on) t.gameObject.SetActive(on); if(on) { var s=sim.map.stars[i]; t.localPosition=At(s.x,s.y+.16f*Mathf.Sin(age*2.4f+i),s.z); t.localRotation=Q.Euler(0,34*Mathf.Sin(age*1.6f+i),0); if(Random.value<dt*3) Burst(sparks,t.position,1); } }
        for(int i=0;i<suits.Length;i++) { bool on=!sim.suits[i]; var t=suits[i]; if(t.gameObject.activeSelf!=on) t.gameObject.SetActive(on); if(on) { t.localPosition=At(sim.map.suits[i].x,sim.map.suits[i].y-.25f+.14f*Mathf.Sin(age*2.2f+i),sim.map.suits[i].z); t.localRotation=Q.Euler(0,age*60,10); } }
        for(int i=0;i<blades.Length;i++) { blades[i].localRotation=Q.Euler(0,age*(-1100-90*i),0); var f=sim.map.fans[i]; if((blades[i].localPosition-look).sqrMagnitude<1500 && Random.value<dt*16) { float a=Random.value*6.28f, r=Random.value*f.r*.8f; Burst(wind,transform.TransformPoint(At(f.x+r*Mathf.Cos(a),Random.Range(f.y0+1,f.y1-1),f.z+r*Mathf.Sin(a))),1); } }
        for(int i=0;i<sim.map.flags.Length;i++) for(int k=0;k<2;k++) { var c=cloths[i*2+k]; bool on=i<=sim.flag==(k==1); if(c.gameObject.activeSelf!=on) c.gameObject.SetActive(on); if(on) { c.localRotation=Q.Euler(0,8*Mathf.Sin(age*2.6f+i),0); c.localScale=V.one*Mathf.MoveTowards(c.localScale.x,1,dt*2); } }
        for(int i=0;i<idle.Length;i++) { float a=sim.hoops[i]?Mathf.Max(0,1-hoopAge[i]*1.4f):0; hoopAge[i]+=dt; idle[i].localScale=new V(1,1+.3f*a*Mathf.Sin(hoopAge[i]*30),1); }
        foreach(var (t,seed,at,kind) in bobs) { t.localPosition=at+new V(.5f*Mathf.Sin(age*.31f+seed),(kind==9?.12f:.10f)*Mathf.Sin(age*1.3f+seed)-(drain>0?.6f*Mathf.Clamp01(drain-.5f):0),.5f*Mathf.Cos(age*.27f+seed)); t.localRotation=Q.Euler(6*Mathf.Sin(age*1.1f+seed),seed*40+age*5,6*Mathf.Cos(age*.9f+seed)); }
    }
    readonly float[] hoopAge=new float[8]; internal void Raise(int flag) { var c=cloths[flag*2+1]; c.localScale=V.one*1.7f; } internal V Pole(int i) => transform.TransformPoint(PoleAt(i)+V.up*2.6f); internal void Net(int i) => hoopAge[i]=0; internal void Slam(float a) { grand.localRotation=Q.Euler(a,0,0); }
    /// 觀眾：平常輕輕晃，有精彩的事就跳；大逃跑時全程站著喊。
    void Watch(float dt)
    {
        float base_=sim.waving?.55f:.12f, up=Mathf.Clamp01(Mathf.Max(base_,cheer)); foreach(var f in crowd) { if((f.t.position-view_()).sqrMagnitude>8100) continue; float j=Mathf.Abs(Mathf.Sin(age*(4.2f+f.seed*.12f)*(.6f+up*.7f)+f.seed*3)); f.t.localPosition=f.at+V.up*(.42f*up*j); f.t.localRotation=Q.Euler(0,f.yaw+10*Mathf.Sin(age*1.4f+f.seed),7*up*Mathf.Sin(age*5+f.seed*2)); }
        V view_() => view.transform.position;
    }
    /// 影子：正下方的落點。跳起來時多一圈亮環，掉到霧裡的話變成紅色。
    void Ground()
    {
        var p=Bear; bool safe=sim.Floor(p.x,p.y+.05f,p.z,GymSim.Radius*.6f,out float top,out _); if(!safe) { top=.05f; foreach(var q in sim.map.pools) if(p.x>q.x0 && p.x<q.x1 && p.z>q.z0 && p.z<q.z1) top=q.y+.05f; } float up=Mathf.Clamp(p.y-top,0,9); bool air=!sim.grounded && sim.move!=Move.Won && up>.25f; bool show=drain<=0;
        mark.gameObject.SetActive(show); mark.localPosition=At(p.x,top+.035f,p.z); mark.localScale=V.one*(1.55f-.05f*up); markSkin.SetColor("_Color",safe?new Color(.05f,.02f,.12f,.66f-.02f*up):new Color(.10f,.0f,.10f,.5f)); if(ring.gameObject.activeSelf!=(air&&show)) ring.gameObject.SetActive(air&&show); if(air) { ring.localPosition=mark.localPosition+V.up*.02f; ring.localScale=V.one*(1.5f+.10f*up); ringSkin.SetColor("_Color",safe?new Color(1,.95f,.66f,.55f+.35f*Mathf.Clamp01(up*.5f)):new Color(1,.25f,.20f,.9f)); }
    }
}
}
