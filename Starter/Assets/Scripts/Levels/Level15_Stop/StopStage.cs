using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;

namespace MingChuan.Level15_Stop
{
/// 傍晚的宿舍候車亭：一個固定構圖的小舞台，站牌、燈泡、貓尾巴都跟著拍子動。
internal sealed class StopStage : PaintedStage
{
    static readonly string[] Kids={"Rabbit","Dog","Penguin","Frog","Panda","Cat","Hamster"};
    static readonly V Eye=new(4.0f,4.7f,-11.8f), Focus=new(-.45f,1.62f,1.1f), BearAt=new(.12f,0,-.62f);
    internal Camera view; internal BearRig bear; internal readonly List<StopFriend> friends=new(); readonly List<BusActor> buses=new();
    internal ParticleSystem smoke, stars, goo, confetti, dust; Transform wires, sign, tail, cat, reader, card; readonly GameObject[] screens=new GameObject[3]; readonly List<Transform> lanterns=new(); readonly GameObject[] bulbs=new GameObject[2];
    readonly List<(Transform t,V at,float seed,float size)> fog=new(); Material fogMat; Light shelter, stall, tea; float yaw=205, punch, sway; bool slammed;
    double waveAt=-99, tapAt=-99, slimeAt=-99, okAt=-99, noAt=-99, rideAt=-1, bonkAt=-99; internal float clear, clearGoal; float chase, lift, liftGoal; bool follow; BusActor golden; bool cheeredRoof; internal double beat; double last; bool drained;
    internal bool bearGone; internal int boarded, splats;

    Material Guide(float mode,Color color,Texture mask) { var m=Keep(new Material(Resources.Load<Shader>("LibraryGuide"))); m.SetFloat("_Mode",mode); m.SetColor("_Color",color); m.SetTexture("_BaseMap",mask); return m; }
    ParticleSystem Solid(string name,Color color,float life,float size,float speed,float gravity,string mask="LibSoft") { var p=Puffs(name,color,life,size,speed,gravity,mask); p.GetComponent<ParticleSystemRenderer>().sharedMaterial=Guide(2,color,Resources.Load<Texture2D>(mask)); return p; }

    internal void Build()
    {
        Load("Stop"); foreach(var n in new[]{"Sky","Town"}) Shadows(Find(n),false);
        sign=Take("Sign"); Take("Sign_Face",sign); cat=Take("Cat"); tail=Take("Cat_Tail",cat); reader=Take("Reader"); for(int i=0;i<3;i++) screens[i]=Take("Reader_"+new[]{"Idle","Ok","No"}[i],reader).gameObject;
        wires=Take("Wires"); for(int i=0;i<2;i++) bulbs[i]=Take("Bulbs"+i).gameObject; for(int i=0;i<3;i++) for(int j=0;j<2;j++) lanterns.Add(Take($"Lantern{i}{j}"));
        for(int set=0;set<2;set++) { var t=Load("Buses"); t.name="Buses "+set; foreach(int k in set==0?new[]{0,1,2,3,5}:new[]{0,1,4}) buses.Add(new BusActor(this,t,k,k==Kind.Mask)); t.gameObject.SetActive(false); }
        var cls=Load("Class"); for(int i=0;i<Kids.Length;i++) friends.Add(new StopFriend(this,Kids[i],i,1.14f)); cls.gameObject.SetActive(false);
        bear=new GameObject("Bear").AddComponent<BearRig>(); bear.transform.SetParent(transform,false); bear.Build(this); bear.size=.88f; bear.transform.localPosition=BearAt;
        var arm=bear.Arm(1); var b=arm.GetComponentInChildren<Renderer>().bounds; card=Take("Card"); card.SetParent(arm,false); card.localPosition=arm.InverseTransformPoint(new V(b.center.x,b.min.y+.05f,b.center.z-.14f)); card.localRotation=Quaternion.identity; card.localScale=V.one*1.25f;
        Lights(); Fog();
        smoke=Solid("Smoke",new Color(.74f,.64f,.66f,.95f),1.7f,2.3f,1.7f,-.06f); dust=Solid("Dust",new Color(.86f,.66f,.54f,.6f),.6f,.42f,1.4f,-.04f); goo=Solid("Goo",new Color(.98f,.45f,.62f,1),.8f,.24f,4.2f,1.1f); stars=Solid("Stars",new Color(1,.84f,.30f,1),.6f,.26f,3.0f,.4f,"LibStar");
        confetti=Solid("Confetti",Color.white,3.0f,.22f,6.4f,.42f,"LibStar"); var m=confetti.main; var g=new Gradient{mode=GradientMode.Fixed}; g.SetKeys(new[]{new GradientColorKey(new Color(1,.42f,.34f),.25f),new GradientColorKey(new Color(1,.82f,.28f),.5f),new GradientColorKey(new Color(.36f,.82f,.62f),.75f),new GradientColorKey(new Color(1,.62f,.72f),1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,1)}); m.startColor=new ParticleSystem.MinMaxGradient(g){mode=ParticleSystemGradientMode.RandomColor};
        view=View("Stop view",27.5f,140,"StopGrade"); view.backgroundColor=new Color(.30f,.10f,.16f); Frame(0);
    }

    void Lights()
    {
        var key=Lamp("Street key",LightType.Spot,new V(2.6f,8.6f,-7.4f),new Color(1,.80f,.56f),210,26); key.transform.LookAt(transform.TransformPoint(new V(-.6f,.6f,1.2f))); key.spotAngle=82; key.innerSpotAngle=44; Sharp(key);
        shelter=Lamp("Shelter tube",LightType.Point,new V(-3.6f,2.6f,-.5f),new Color(1,.86f,.58f),9,6.5f); stall=Lamp("Stall",LightType.Point,new V(7.4f,1.9f,8.8f),new Color(1,.52f,.24f),16,8); tea=Lamp("Tea",LightType.Point,new V(-8.8f,1.9f,8.8f),new Color(1,.52f,.24f),16,8);
        Lamp("Far lamp",LightType.Point,new V(1.6f,5.2f,7.6f),new Color(1,.74f,.42f),30,12); Lamp("Vending",LightType.Point,new V(4.9f,1.3f,-.9f),new Color(1,.70f,.56f),5,4);
        // 潮濕路面上的燈影
        foreach(var (x,z,w,d,c) in new[]{(1.6f,5.2f,4.6f,8.0f,new Color(.30f,.18f,.08f)),(7.4f,6.2f,7.0f,6.0f,new Color(.34f,.11f,.04f)),(-8.8f,6.2f,7.0f,6.0f,new Color(.32f,.11f,.04f)),(15.5f,5.2f,4.6f,8.0f,new Color(.30f,.18f,.08f))}) { var s=Card("Wet light",Flat(1),Glow(0,c,soft)).transform; s.localPosition=new V(x,-.115f,z); s.localScale=new V(w,1,d); }
        foreach(var (p,k,c) in new[]{(new V(1.6f,5.5f,7.8f),2.6f,new Color(.55f,.38f,.18f)),(new V(-3.65f,3.4f,-1.05f),4.6f,new Color(.07f,.10f,.06f)),(new V(7.4f,2.0f,9.0f),4.6f,new Color(.34f,.13f,.05f)),(new V(-8.8f,2.0f,9.0f),4.6f,new Color(.30f,.13f,.05f))}) { var h=Halo(transform,c); h.localPosition=p; h.localScale=V.one*k; }
    }

    void Fog()
    {
        fogMat=Guide(4,new Color(.36f,.14f,.44f,.5f),soft); fogMat.renderQueue=2990; var quad=Square(1);
        V[] at={new(-12,1.4f,8.4f),new(-7.5f,.7f,9.4f),new(-2.5f,.6f,9.8f),new(3.8f,.8f,9.4f),new(10.5f,1.6f,8.6f),new(14.5f,3.4f,11),new(-15,4.0f,11),new(-5,3.8f,15),new(6,4.4f,15),new(0,7,18)};
        for(int i=0;i<at.Length;i++) fog.Add((Card("Purple fog",quad,fogMat).transform,at[i],i*1.9f,4.6f+(i%3)*1.3f+(i>6?2.5f:0)));
    }

    // ---------------------------------------------------------------- 車
    internal BusActor Spawn(BusRun r) { foreach(var b in buses) if(b.Free && b.kind==r.plan.kind) { b.Show(r); return b; } return null; }
    internal BusActor Of(BusRun r) { foreach(var b in buses) if(b.run==r) return b; return null; }
    internal int Running { get { int n=0; foreach(var b in buses) if(!b.Free) n++; return n; } }
    internal void ClearBuses() { foreach(var b in buses) if(!b.Free) b.Hide(); }
    internal void Unmask(V p) { Burst(dust,transform.TransformPoint(p),16); punch=.5f; }

    // ---------------------------------------------------------------- 人
    internal void Reset(double now)
    {
        ClearBuses(); for(int i=0;i<friends.Count;i++) friends[i].Place(i); waveAt=tapAt=slimeAt=okAt=noAt=bonkAt=-99; rideAt=-1; bearGone=false; drained=false; bear.gameObject.SetActive(true); bear.transform.localPosition=BearAt; clear=clearGoal=chase=lift=liftGoal=0; follow=cheeredRoof=slammed=false; golden=null; bear.transform.localScale=V.one; last=now; bear.cheering=false;
        foreach(var p in new[]{smoke,stars,goo,confetti,dust}) p.Clear();
    }
    internal void Wave(double now,Grade g,bool stray) { waveAt=now; bear.Bounce(g==Grade.Perfect?.34f:.16f); if(g==Grade.Perfect) Burst(stars,bear.Head.position+V.up*1.3f,8); if(stray) bear.Bounce(-.2f); }
    internal void Tap(double now,Grade g,bool stray)
    {
        tapAt=now; bear.Bounce(-.12f); if(stray || g==Grade.Off) noAt=now; else okAt=now; if(!stray) Burst(stars,reader.position+new V(0,1.45f,-.25f),g==Grade.Perfect?12:4);
    }
    StopFriend Front() { StopFriend f=null; foreach(var k in friends) if(k.act==StopFriend.Act.Queue && (f==null || k.slot<f.slot)) f=k; return f; }
    /// 刷卡成功：最前面的同學上車，其他人往前補。
    internal void Board(double now,bool silly) { var f=Front(); if(f==null) return; int s=f.slot; f.Board(now,silly); boarded++; foreach(var k in friends) if(k!=f && k.act!=StopFriend.Act.Gone && k.act!=StopFriend.Act.Board && k.slot>s) k.Go(k.slot-1,now+.12); }
    internal void Bounce(double now) { var f=Front(); if(f!=null) { f.Splat(now); splats++; } }
    internal void Thud(V p) { Burst(stars,p,6); punch=.35f; }
    internal void Soot() { foreach(var f in friends) if(f.act==StopFriend.Act.Queue) { f.Soot(2.2f); Burst(smoke,f.Top+V.down*.5f,12); } Burst(smoke,bear.transform.position+V.up,16); bear.Bounce(-.4f); }
    internal void Slime(double now) { slimeAt=now; Burst(goo,bear.transform.position+V.up*1.1f,46); bear.Hurt(); foreach(var f in friends) f.Scare(2.5f); punch=.8f; }
    internal void Relief() { foreach(var f in friends) if(f.act==StopFriend.Act.Queue) f.Cheer(1.8f); }
    internal void LastCall() => drained=true;   // 末班車：上了車就不再回來排隊
    /// 小熊自己跳上末班車；沒過關就撞上關起來的門。
    internal void Ride(double now,bool on) { rideAt=now; slammed=!on; if(!on) bonkAt=now+.8; }

    /// 沒趕上車。
    internal bool Left => rideAt>=0 && slammed;
    internal void Follow(bool on) => follow=on;
    /// 成績卡在上半部，鏡頭把人物往下讓。
    internal void Lift() => liftGoal=1;
    internal void Cheer() { foreach(var k in friends) if(k.act==StopFriend.Act.Queue) k.Cheer(99); }
    internal void Fireworks() { for(int i=0;i<3;i++) Burst(confetti,transform.TransformPoint(new V(-4+4*i,3.6f,.5f)),44); }

    internal void Tick(double now,float dt)
    {
        beat=now; float beats=Mathf.Max(0,(float)(now-last)); last=now; float pulse=Beat.Pulse(now); int count=(int)System.Math.Floor(now); float side=(count&1)==0?1:-1;
        foreach(var b in buses) if(!b.Free) { b.Tick(now,dt); if(b.Over) b.Hide(); }
        int end=-1; foreach(var f in friends) if(f.act!=StopFriend.Act.Gone) end=Mathf.Max(end,f.act==StopFriend.Act.Board?-1:f.slot);
        foreach(var f in friends) { if(f.act==StopFriend.Act.Gone && !drained) f.Go(++end,now); f.Tick(now,beats); }
        Bear(now,dt);
        // 會動的小東西全部踩在拍子上
        float ring=Beat.Since(now-count,3.2f)*side; sign.localRotation=Quaternion.Euler(0,0,4.5f*ring*Mathf.Cos((float)(now-count)*9)); tail.localRotation=Quaternion.Euler(0,0,side*Mathf.Lerp(17,11,pulse)*(1-2*Mathf.Exp(-9*(float)(now-count))));
        float rise=follow?1.7f*Beat.Smooth((float)(now-rideAt-1.2)/.9f):0;   // 小熊站上車頂，燈串讓開不擋臉
        cat.localScale=new V(1+.03f*pulse,1-.05f*pulse,1); for(int i=0;i<lanterns.Count;i++) lanterns[i].localRotation=Quaternion.Euler(0,0,(i%2==0?side:-side)*6*pulse); for(int i=0;i<2;i++) bulbs[i].transform.localPosition=new V(0,((count+i)%2==0?.05f*pulse:0)+rise,0); wires.localPosition=new V(0,rise,0);
        float ok=(float)(now-okAt), no=(float)(now-noAt); bool yes=ok<.55f && ok>=0 && okAt>noAt, bad=no<.55f && no>=0 && noAt>=okAt; screens[0].SetActive(!yes && !bad); screens[1].SetActive(yes); screens[2].SetActive(bad);
        float hit=Beat.Since(now-System.Math.Max(okAt,noAt),7); reader.localScale=new V(1+.10f*hit,1-.16f*hit,1+.1f*hit); reader.localRotation=Quaternion.Euler(0,0,bad?9*Mathf.Sin(no*34)*(1-no/.55f):0);
        shelter.intensity=9*(1+.10f*pulse); stall.intensity=tea.intensity=15*(1+.16f*pulse); punch=Mathf.MoveTowards(punch,0,dt*2.4f); clear=Mathf.MoveTowards(clear,clearGoal,dt/2.2f); Weather(); Frame(dt);
    }

    void Bear(double now,float dt)
    {
        float w=(float)(now-waveAt), t=(float)(now-tapAt), slime=(float)(now-slimeAt); bool tap=t>=0 && t<.62f && tapAt>=waveAt, wave=w>=0 && w<.86f && !tap; float want=tap?84:wave?172:208; var tr=bear.transform;
        float aim=1-Mathf.Exp(-34*dt); yaw=Mathf.LerpAngle(yaw,want,aim); bear.hail=Mathf.MoveTowards(bear.hail,wave?1:0,dt*(wave?16:7)); bear.point=Mathf.MoveTowards(bear.point,tap?1:0,dt*(tap?22:8));
        if(rideAt<0 || bearGone) { if(!bearGone) { float lean=tap?Beat.Clamp(t/.06f)*(1-Beat.Smooth((t-.34f)/.28f)):0, hop=wave?.26f*Mathf.Sin(Mathf.PI*Beat.Clamp(w/.55f)):0; tr.localPosition=BearAt+new V(.30f*lean,.05f*Beat.Pulse(now)*(slime<2 && slime>0?0:1)+hop,.62f*lean); } }
        else
        {
            float q=(float)(now-rideAt); yaw=Mathf.LerpAngle(yaw,40,aim); var goal=StopFriend.DoorStep+(slammed?new V(0,.05f,-.35f):V.zero);
            if(!slammed) { float u=Beat.Clamp(q/.95f); tr.localPosition=V.Lerp(BearAt,goal,u)+V.up*(1.9f*4*u*(1-u)); if(u>=1) { bearGone=true; bear.gameObject.SetActive(false); } }
            else { float u=Beat.Clamp(q/.8f), back=Beat.Clamp((q-1.2f)/.7f); tr.localPosition=V.Lerp(V.Lerp(BearAt,goal,u),BearAt+new V(.6f,0,.1f),back)+V.up*(1.3f*4*u*(1-u)+.4f*4*back*(1-back)); if(q>.8f && bonkAt>0) { bonkAt=-99; bear.Hurt(); Thud(tr.position+V.up*1.4f); } if(back>=1) { yaw=Mathf.LerpAngle(yaw,60,aim); } }
        }
        if(bearGone && !slammed && now>rideAt+1.9) { Roof(now,tr); bear.Pose(0,true,0,dt); return; }
        bear.Arm(1).localScale=V.one*(1+.55f*bear.hail+.35f*bear.point); card.localRotation=Quaternion.Euler(90*bear.point,0,0);
        tr.localRotation=Quaternion.Euler(0,yaw,0); if(!bearGone) bear.Pose(0,rideAt<0 || (now-rideAt)>.95,0,dt);
    }

    /// 上了末班車，小熊從天窗冒出來，在車頂一路揮手。
    void Roof(double now,Transform tr)
    {
        if(golden==null) foreach(var b in buses) if(b.kind==Kind.Gold && !b.Free) golden=b; if(golden==null) return;
        if(!cheeredRoof) { cheeredRoof=true; bear.gameObject.SetActive(true); bear.cheering=true; bear.Bounce(.5f); Burst(confetti,golden.root.position+new V(-2.1f,3.6f,0),40); }
        float up=Beat.Snap((now-rideAt-1.9)/.45f); tr.localPosition=golden.root.localPosition+new V(-2.1f,Mathf.LerpUnclamped(1.2f,2.84f,up)+.06f*Beat.Pulse(now),-.25f); tr.localRotation=Quaternion.Euler(0,170,0);
    }

    /// 紫霧散掉以後，晚霞才透進來。方向與陰影沿用校園的太陽，顏色由這一關決定。
    void Weather() { float c=clear; Air(Color.Lerp(new Color(.36f,.25f,.42f),new Color(.50f,.36f,.44f),c),Color.Lerp(new Color(.30f,.17f,.16f),new Color(.42f,.26f,.18f),c),Color.Lerp(new Color(.34f,.12f,.24f),new Color(.86f,.42f,.24f),c),Mathf.Lerp(.010f,.005f,c),Color.Lerp(new Color(.20f,.09f,.10f),new Color(.44f,.24f,.14f),c),.5f); }

    void Frame(float dt)
    {
        sway+=dt; if(follow && golden!=null) chase=Mathf.Max(chase,Mathf.Lerp(chase,golden.X-2.0f+.45f,1-Mathf.Exp(-2.6f*dt))); lift=Mathf.MoveTowards(lift,liftGoal,dt*.9f); float ease=Mathf.SmoothStep(0,1,lift), roll=follow?Beat.Smooth(chase/1.6f):0, aside=follow?-2.75f*ease:0; var p=Eye+new V(chase+aside,-.7f*roll,-1.1f*roll); view.transform.localPosition=p+V.up*(.05f*punch*Mathf.Sin(sway*52)); view.transform.localRotation=Quaternion.LookRotation(Focus+new V(chase+aside,.98f*roll+(follow?0:.34f*ease),0)-p); view.fieldOfView=27.5f-.30f*Beat.Pulse(beat,4);
        var c=fogMat.GetColor("_Color"); c.a=.62f*(1-clear); fogMat.SetColor("_Color",c);
        foreach(var (t,at,seed,size) in fog) { bool on=clear<.99f; if(t.gameObject.activeSelf!=on) t.gameObject.SetActive(on); if(!on) continue; t.localPosition=at+new V(.6f*Mathf.Sin(sway*.3f+seed)+clear*5*Mathf.Sign(at.x),.2f*Mathf.Sin(sway*.45f+seed*2)+clear*3,0); t.rotation=view.transform.rotation; t.localScale=V.one*size*(1+.07f*Mathf.Sin(sway*.5f+seed)+clear*.5f); }
    }
}
}
