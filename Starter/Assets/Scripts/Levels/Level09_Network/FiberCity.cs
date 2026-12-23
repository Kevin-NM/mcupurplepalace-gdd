using System.Collections.Generic;
using UnityEngine;
using C=MingChuan.Level09_Network.FiberCourse;

namespace MingChuan.Level09_Network
{
/// 街景與天氣：每一區的顏色、大樓、峭壁、雲海、要塞，全部照中心線擺，會避開軌道。
internal sealed partial class FiberWorld
{
    /// 一區的顏色。a、b 是兩個重點色，low 是地面附近的光霧。
    struct Mood
    {
        internal Color top, mid, glow, low, a, b, sky, ground, fog, sun, rail;
        internal float density, key, floor;
        internal static Mood Lerp(Mood x,Mood y,float t) => new()
        {
            top=Color.Lerp(x.top,y.top,t), mid=Color.Lerp(x.mid,y.mid,t), glow=Color.Lerp(x.glow,y.glow,t), low=Color.Lerp(x.low,y.low,t), a=Color.Lerp(x.a,y.a,t), b=Color.Lerp(x.b,y.b,t),
            sky=Color.Lerp(x.sky,y.sky,t), ground=Color.Lerp(x.ground,y.ground,t), fog=Color.Lerp(x.fog,y.fog,t), sun=Color.Lerp(x.sun,y.sun,t), rail=Color.Lerp(x.rail,y.rail,t),
            density=Mathf.Lerp(x.density,y.density,t), key=Mathf.Lerp(x.key,y.key,t), floor=Mathf.Lerp(x.floor,y.floor,t)
        };
    }

    // 天空與地面的六組顏色：機房、資料城、峽谷、隧道、雲端、要塞
    static readonly Mood[] moods=
    {
        new(){top=new(.008f,.014f,.06f),mid=new(.05f,.06f,.26f),glow=new(.30f,.16f,.55f),low=new(.16f,.14f,.46f),a=new(.20f,.85f,1.15f),b=new(1.15f,.28f,.75f),sky=new(.20f,.24f,.40f),ground=new(.10f,.07f,.18f),fog=new(.02f,.025f,.06f),sun=new(.05f,.05f,.08f),rail=new(.45f,1.3f,1.7f),density=.010f,key=170,floor=-62},
        new(){top=new(.008f,.014f,.06f),mid=new(.05f,.06f,.26f),glow=new(.30f,.16f,.55f),low=new(.16f,.14f,.46f),a=new(.20f,.85f,1.15f),b=new(1.15f,.28f,.75f),sky=new(.18f,.22f,.46f),ground=new(.12f,.09f,.24f),fog=new(.075f,.065f,.24f),sun=new(.10f,.10f,.18f),rail=new(.45f,1.3f,1.7f),density=.0036f,key=240,floor=-62},
        new(){top=new(.004f,.035f,.06f),mid=new(.02f,.14f,.17f),glow=new(.10f,.46f,.38f),low=new(.05f,.34f,.29f),a=new(.22f,1.15f,.72f),b=new(1.10f,.58f,.16f),sky=new(.14f,.27f,.32f),ground=new(.05f,.16f,.16f),fog=new(.03f,.17f,.18f),sun=new(.10f,.16f,.14f),rail=new(.4f,1.6f,1.15f),density=.0052f,key=230,floor=-66},
        new(){top=new(.04f,.02f,.12f),mid=new(.14f,.07f,.32f),glow=new(.5f,.2f,.5f),low=new(.2f,.1f,.4f),a=new(.3f,.8f,1.2f),b=new(1.1f,.5f,.2f),sky=new(.17f,.18f,.42f),ground=new(.10f,.06f,.18f),fog=new(.035f,.025f,.11f),sun=new(.05f,.05f,.08f),rail=new(.9f,1.1f,1.8f),density=.0072f,key=230,floor=-30},
        new(){top=new(.10f,.07f,.32f),mid=new(.46f,.20f,.52f),glow=new(1.0f,.50f,.48f),low=new(.78f,.40f,.56f),a=new(.45f,.75f,1.25f),b=new(1.20f,.55f,.45f),sky=new(.42f,.34f,.58f),ground=new(.40f,.20f,.32f),fog=new(.62f,.31f,.50f),sun=new(.62f,.40f,.30f),rail=new(1.4f,1.2f,.9f),density=.0021f,key=250,floor=-24},
        new(){top=new(.018f,.004f,.035f),mid=new(.12f,.018f,.13f),glow=new(.56f,.11f,.10f),low=new(.42f,.07f,.15f),a=new(1.25f,.30f,.24f),b=new(.72f,.24f,1.25f),sky=new(.25f,.13f,.28f),ground=new(.20f,.05f,.10f),fog=new(.15f,.03f,.10f),sun=new(.22f,.09f,.08f),rail=new(1.5f,.55f,.9f),density=.0030f,key=250,floor=-52},
    };
    static readonly Mood morning=new(){top=new(.03f,.20f,.62f),mid=new(.13f,.46f,.90f),glow=new(1.0f,.68f,.46f),low=new(.92f,.66f,.66f),a=new(.35f,.85f,1.15f),b=new(1.15f,.66f,.36f),sky=new(.46f,.60f,.92f),ground=new(.46f,.34f,.38f),fog=new(.52f,.62f,.88f),sun=new(1.05f,.74f,.46f),density=.0014f,key=300,floor=-52};
    Mood mood=moods[0];
    Vector4 weights;
    static readonly int Top=Shader.PropertyToID("_LibNetTop"), Mid=Shader.PropertyToID("_LibNetMid"), GlowId=Shader.PropertyToID("_LibNetGlow"), Low=Shader.PropertyToID("_LibNetLow"), A=Shader.PropertyToID("_LibNetA"), B=Shader.PropertyToID("_LibNetB"),
        W=Shader.PropertyToID("_LibNetW"), O=Shader.PropertyToID("_LibNetO"), CleanId=Shader.PropertyToID("_LibNetClean");

    static float Ramp(float a,float b,float x) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));

    void Weather(float dt,float clear)
    {
        float s=reels[0].here;
        // 室內外的空氣在門口換；天空和地面在看不到的時候先換好
        var m=Mood.Lerp(moods[0],moods[1],Ramp(284,318,s));
        m=Mood.Lerp(m,moods[2],Ramp(900,1010,s));
        m=Mood.Lerp(m,moods[3],Ramp(1690,1730,s));
        m=Mood.Lerp(m,moods[4],Ramp(2205,2262,s));
        m=Mood.Lerp(m,moods[5],Ramp(3080,3240,s));
        float city=1-Ramp(900,1010,s), canyon=Ramp(900,1010,s)*(s<1960?1:0), cloud=(s<1960?0:1)*(1-Ramp(3080,3240,s)), fort=Ramp(3080,3240,s);
        weights=new Vector4(city,canyon,cloud,fort);
        if(s>1960 && s<2205) { var n=moods[4]; m.top=n.top; m.mid=n.mid; m.glow=n.glow; m.low=n.low; m.floor=n.floor; }
        if(clear>0) { m=Mood.Lerp(m,morning,clear); weights=Vector4.Lerp(weights,new Vector4(0,0,1,0),clear); m.floor=moods[5].floor+reach; }
        else if(fort>0 && sim.foe.state!=Foe.Away) { reach=Mathf.Lerp(reach,Mathf.Max(0,reels[0].path.Eval(s).p.Y+12),1-Mathf.Exp(-.4f*dt)); m.floor+=reach; }
        mood=m;
        var root=transform.position;
        floor.localPosition=new(view.transform.localPosition.x,m.floor,view.transform.localPosition.z);
        Shader.SetGlobalColor(Top,m.top); Shader.SetGlobalColor(Mid,m.mid); Shader.SetGlobalColor(GlowId,m.glow); Shader.SetGlobalColor(Low,m.low); Shader.SetGlobalColor(A,m.a); Shader.SetGlobalColor(B,m.b);
        Shader.SetGlobalVector(W,weights); Shader.SetGlobalVector(O,new Vector4(root.x,root.y,root.z,root.y+m.floor));
        var sun=new Vector3(-.88f,.20f,.42f).normalized;
        Shader.SetGlobalVector(CleanId,new Vector4(sun.x,sun.y,sun.z,clear));
        Air(m.sky,m.ground,m.fog,m.density,m.sun,0);
        view.backgroundColor=m.fog;
    }
    float reach;

    // ---------------------------------------------------------------- where everything stands
    readonly List<Vector3> route=new();       // 兩條路每 4 公尺一點，用來避開
    readonly List<(Transform t,float s,float side,float up,float v)> traffic=new();
    Transform globe, globeRing, citadel, citadelRing;
    readonly List<(Transform t,Vector3 p,float delay)> dawn=new();

    static readonly Dictionary<string,float> sizes=new(){{"CityA",11.5f},{"CityB",8},{"CityC",13},{"CityD",9.5f},{"CityE",16},{"CityF",9.5f},{"Keep",9},{"Islet",13},{"CloudA",17},{"CloudB",17},{"Spike",5}};

    /// 水平方向離路最近的地方：距離、沿路位置、那裡的高度。
    (float d,float s,float y) Nearest(Vector3 p,int from,int to)
    {
        float best=1e9f; int at=from;
        for(int i=from;i<to;i++) { float dx=route[i].x-p.x, dz=route[i].z-p.z, d=dx*dx+dz*dz; if(d<best) { best=d; at=i; } }
        return (Mathf.Sqrt(best),at*4,route[at].y);
    }
    float Clear(Vector3 p) { float best=1e9f; foreach(var q in route) best=Mathf.Min(best,(q-p).sqrMagnitude); return Mathf.Sqrt(best); }

    void Put(string pool,float s,Vector3 p,Quaternion q,Vector3 scale,float ahead=360,float behind=30,int tag=0) =>
        Lay(reels[0],new Deco{pool=pool,s=s,from=s-ahead,to=s+behind,p=p,q=q,scale=scale,tag=tag});

    void Along(Reel r,string pool,float s,float len,float x=0,float stretch=1) =>
        Lay(r,new Deco{pool=pool,s=s,from=s-Ahead+20,to=s+len+Behind,bend=true,x=x,scale=new Vector3(1,1,stretch)});

    void Rails(Reel r,float from,float to)
    {
        foreach(var (lane,z0,z1) in C.Rails(r.track.marks,from,to)) { Along(r,"Rail",z0,z1-z0,lane*C.Lane,(z1-z0)/8); Along(r,"RailGlow",z0,z1-z0,lane*C.Lane,(z1-z0)/8); }
    }

    void Frame(Reel r,string pool,float s,float ahead=Ahead,int tag=0,float grow=1)
    {
        var a=r.path.Eval(s);
        Lay(r,new Deco{pool=pool,s=s,from=s-ahead,to=s+Behind,p=a.p.U(),q=a.Turn(),tag=tag,scale=Vector3.one*grow});
    }

    void Plan()
    {
        var rnd=new System.Random(9);
        float R(float a,float b) => a+(float)rnd.NextDouble()*(b-a);
        var main=reels[0]; var path=main.path; var side=reels[1];
        for(float s=0;s<C.Arena+60;s+=4) route.Add(path.Eval(s).p.U());
        int count=route.Count;
        for(float s=0;s<side.track.end;s+=4) route.Add(side.path.Eval(s).p.U());

        // ---- 軌道本體
        Rails(main,-24,C.Arena+40); Rails(side,-6,side.track.end+2);
        main.laid=C.Arena+40;
        for(float s=-24;s<C.Arena+40;s+=8) if(s<C.DoorZ-8 ? false : !(s>C.LeapFrom-4 && s<C.LeapTo-4)) Along(main,"Spine",s,8);
        for(float s=0;s<side.track.end-6;s+=8) Along(side,"Spine",s,8);
        foreach(var r in reels) foreach(var m in r.track.marks) if(m.kind==Thing.Gap) for(int i=0;i<2;i++) { var a=r.path.Eval(m.z+i*m.len); Lay(r,new Deco{pool="GapCap",s=m.z,from=m.z-150,to=m.z+Behind,p=a.On(m.lane*C.Lane,0),q=a.Turn()}); }
        bool Tunnel(float s) => s>C.TunnelIn-6 && s<C.TunnelOut+6;
        for(float s=C.DoorZ+14;s<C.Arena+40;s+=16) if(!Tunnel(s) && !(s>C.LeapFrom-6 && s<C.LeapTo+2)) Frame(main,"Post",s,190);
        for(float s=8;s<side.track.end-8;s+=16) Frame(side,"Post",s,190);
        for(float s=C.DoorZ+60;s<C.Arena;s+=s>2430&&s<2620?26:64) if(!Tunnel(s) && !(s>700&&s<770) && !(s>C.LeapFrom-14 && s<C.LeapTo+6)) Frame(main,"Rib",s,260);
        // ---- 支柱往下站到地面，不能穿過下面的路
        for(float s=C.DoorZ+30;s<C.TunnelIn-20;s+=44)
        {
            var a=path.Eval(s);
            if(a.up.Y<.94f || s>C.LeapFrom-10 && s<C.LeapTo+10) continue;
            var p=a.p.U(); float ground=s<C.CanyonZ?moods[1].floor:moods[2].floor;
            bool free=true; foreach(var q in route) if(q.y<p.y-3 && (new Vector2(q.x-p.x,q.z-p.z)).sqrMagnitude<100) free=false;
            if(!free) continue;
            Put("ColumnHead",s,p+Vector3.down*1.7f,Quaternion.identity,Vector3.one,260); Put("Column",s,new(p.x,ground,p.z),Quaternion.identity,new(1,p.y-4.5f-ground,1),260);
        }

        // ---- 0 機房
        for(float z=-32;z<C.DoorZ;z+=16) Lay(main,new Deco{pool="Hall",s=z,from=z-320,to=z+16,p=new(0,0,z)});

        // ---- 1 霓虹資料城：30 公尺一格的街廓，近的矮、旁邊的高、遠的最高
        float ground1=moods[1].floor;
        string[] tall={"CityA","CityB","CityD","CityF","CityC"};
        for(int gx=-12;gx<=14;gx++)
            for(int gz=9;gz<=36;gz++)
            {
                var p=new Vector3(gx*30+15,ground1,gz*30+15);
                var (d,s,y)=Nearest(p,68,262);
                if(d>250 || p.z<312 || s>1010 || p.z>900 && d<60) continue;
                if(Mathf.Abs(s-735)<30 && d<44) continue;
                if(d>150 && rnd.NextDouble()<.45) continue;
                string kind=tall[rnd.Next(tall.Length)]; float grow;
                if(d<19.5f || d<13+sizes[kind]) { kind="CityE"; grow=Mathf.Min(1.1f,(y-9-ground1)/37f); if(grow<.45f) continue; }
                else grow=R(.72f,1.02f)+(d>60?R(.0f,.35f):0);
                Put(kind,s,p,Quaternion.Euler(0,90*rnd.Next(4),0),new(1,grow,1),d>120?520:390,d>60?70:25);
            }
        var ring=path.Eval(735); Put("RingTower",735,ring.On(0,3.5f),Quaternion.LookRotation(new Vector3(ring.fwd.X,0,ring.fwd.Z)),Vector3.one,560,20);
        int sign=0;
        foreach(var (s,x,y) in new[]{(424f,13f,6f),(500f,-14f,8f),(604f,-14f,7f),(676f,14f,8f),(800f,13f,7f),(880f,-13.5f,6f)}) Billboard(s,x,y,sign++);
        for(int i=0;i<26;i++) { var t=Copy("Drone",transform); Shadows(t,false); traffic.Add((t,R(0,560),i%2==0?R(11,30):-R(11,30),R(-14,16),i%4<2?R(9,18):-R(16,30))); }

        // ---- 2 光纖峽谷：兩側是伺服器峭壁，貼牆那段的峭壁就在光纖底下
        string[] cliffs={"CliffA","CliffB","CliffC"};
        float ground2=moods[2].floor;
        for(float s=966;s<1712;s+=20)
            foreach(int k in new[]{-1,1})
            {
                var a=path.Eval(s); var out_=new Vector3(a.fwd.Z,0,-a.fwd.X).normalized*k;
                bool wall=k>0 && s>1082 && s<1236;
                foreach(float far in new[]{0f,30f})
                {
                    float off=(wall?9.5f:R(17,22))+far; var p=new Vector3(a.p.X,ground2,a.p.Z)+out_*off;
                    if(Nearest(p,240,count).d<(wall?8.5f:15)+far*.5f || Nearest(p,count,route.Count).d<14) continue;
                    Put(cliffs[rnd.Next(3)],s,p,Quaternion.LookRotation(out_),new(1.02f,(far>0?R(1.15f,1.5f):R(.72f,1.05f)),1),380,34);
                    if(far==0 && !wall && rnd.NextDouble()<.42) { float w=R(3,6); Put("Fall",s,p-out_*1.3f+Vector3.up*2,Quaternion.LookRotation(out_),new(w,R(56,84),1),340,30,rnd.Next(3)); }
                }
            }
        foreach(float s in new[]{1016f,1330f,1674f}) { var a=path.Eval(s); Put("Arch",s,a.On(0,0),Quaternion.LookRotation(new Vector3(a.fwd.X,0,a.fwd.Z)),Vector3.one,420,20); }

        // ---- 3 相位隧道
        for(float z=C.TunnelIn;z<C.TunnelOut-1;z+=12) Along(main,"HexShell",z,12);
        for(float z=C.TunnelIn+3;z<C.TunnelOut;z+=6)
        {
            int tag=-1;
            foreach(var m in main.track.marks) if(m.kind==Thing.Gate && m.z>=z && m.z-z<48) { tag=m.color; break; }
            Frame(main,"HexRing",z,Ahead,tag);
        }

        // ---- 4 雲端：雲海上的伺服器浮島與巨大的網路地球
        float sea=moods[4].floor;
        for(float s=2190;s<3230;s+=11)
            foreach(int k in new[]{-1,1})
            {
                var a=path.Eval(s); if(Mathf.Abs(a.up.Y)<.8f) continue;
                var o=new Vector3(a.fwd.Z,0,-a.fwd.X).normalized*k; float off=R(22,190), g=R(.8f,1.4f)+off*.006f;
                var p=new Vector3(a.p.X,sea+R(-4,5),a.p.Z)+o*off;
                if(Nearest(p,540,count).d>14*g) Put(rnd.Next(2)==0?"CloudA":"CloudB",s,p,Quaternion.Euler(0,R(0,360),0),new Vector3(1,.8f,1)*g,600,60);
            }
        for(float s=2262;s<3130;s+=27)
        {
            var a=path.Eval(s); if(a.up.Y<.8f) continue;
            float off=R(30,96)*(rnd.Next(2)*2-1), g=R(.8f,1.5f);
            var p=a.p.U()+new Vector3(a.fwd.Z,0,-a.fwd.X).normalized*off+Vector3.up*R(-10,26);
            if(Clear(p)>24*g) Put("Islet",s,p,Quaternion.Euler(0,R(0,360),0),Vector3.one*g,560,50);
        }
        var g0=path.Eval(2700); var ball=g0.p.U()+g0.fwd.U()*330+Vector3.up*34;
        globe=Group("Globe",ball); globe.localScale=Vector3.one*46;
        foreach(var n in new[]{"Globe","GlobeCore"}) Shadows(Copy(n,globe),false);
        globeRing=Copy("GlobeRing",globe); Shadows(globeRing,false);

        // ---- 5 紫霧要塞：兩排城牆，中央是核心城
        float slag=moods[5].floor;
        for(float s=3176;s<3400;s+=26)
            foreach(int k in new[]{-1,1})
            {
                var a=path.Eval(s); var o=new Vector3(a.fwd.Z,0,-a.fwd.X).normalized*k;
                bool keep=((int)((s-3176)/26)+k)%2==0; float off=keep?R(19,24):R(25,30); var p=new Vector3(a.p.X,slag,a.p.Z)+o*off;
                if(Nearest(p,780,count).d<16) continue;
                Put(keep?"Keep":"Rampart",s,p,Quaternion.LookRotation(o),keep?new(1,R(1.1f,1.5f),1):new(1,R(1.4f,1.8f),1),460,40);
                Put("Spike",s,new Vector3(a.p.X,slag,a.p.Z)+o*R(44,90),Quaternion.Euler(0,R(0,360),0),Vector3.one*R(1.6f,3.2f),460,60);
            }
        var end=path.Eval(C.Arena+60); var centre=end.p.U()-new Vector3(end.fwd.Z,0,-end.fwd.X).normalized*150;
        citadel=Group("Citadel",new(centre.x,slag-6,centre.z)); Shadows(Copy("Citadel",citadel),false);
        citadelRing=Glowish("CitadelRing",citadel); citadelRing.localPosition=Vector3.up*118; citadelRing.localScale=Vector3.one*66;
        for(int i=0;i<34;i++)
        {
            // 環道外圈的塔頂都比光纖低，最後往外衝的直線不會撞到
            float ang=i*Mathf.PI*2/34, far=R(196,250); var p=new Vector3(centre.x+far*Mathf.Cos(ang),slag,centre.z+far*Mathf.Sin(ang));
            if(Nearest(p,700,count).d<26) continue;
            Lay(main,new Deco{pool=i%3==0?"Spike":"Keep",s=C.Arena,from=C.FortZ+20,to=1e9f,p=p,q=Quaternion.Euler(0,R(0,360),0),scale=i%3==0?Vector3.one*R(1.0f,1.35f):new(1.2f,R(.56f,.70f),1.2f)});
        }
        // ---- 淨化之後從雲裡升起來的城市
        for(int i=0;i<80;i++)
        {
            string n=tall[i%tall.Length]; var (mesh,mats)=Merge(n);
            var g=Card("Morning "+n,mesh,null,transform); g.GetComponent<MeshRenderer>().sharedMaterials=mats; g.SetActive(false);
            dawn.Add((g.transform,Vector3.zero,R(0,1.2f)));
        }
        foreach(var r in reels) r.decos.Sort(Order.One.Compare);
    }

    Transform Glowish(string name,Transform parent) { var t=Copy(name,parent); Shadows(t,false); return t; }

    void Billboard(float s,float x,float y,int picture)
    {
        var a=reels[0].path.Eval(s); var away=new Vector3(a.fwd.X,0,a.fwd.Z).normalized;
        var g=Group("Billboard "+picture,a.On(x,y)); g.localRotation=Quaternion.LookRotation(away)*Quaternion.Euler(0,x>0?24:-24,0);
        Shadows(Copy("Board",g),false);
        Card("Picture",Sheet(new(-6,-3,-.32f),new(6,-3,-.32f),new(6,3,-.32f),new(-6,3,-.32f)),Glow(8,new Color(1.15f,1.15f,1.15f),Resources.Load<Texture2D>("LibNetSign"+picture)),g);
    }

    /// 街景的樣板併成一個網格，一棟樓只要幾次繪製。
    void Scenery(Unit u,string pool)
    {
        var (mesh,mats)=Merge(pool);
        var g=Card(pool,mesh,null,transform);
        g.GetComponent<MeshRenderer>().sharedMaterials=mats;
        u.t=g.transform;
    }

    /// 環道與最後的直線沒有終點，跟著規則一段一段往前鋪。
    void Extend(Reel r)
    {
        float end=r.path.End-4;
        if(sim.foe.state==Foe.Away || r.laid+8>end) return;
        while(r.laid+8<=end)
        {
            float s=r.laid;
            for(int l=-1;l<=1;l++) { Along(r,"Rail",s,8,l*C.Lane); Along(r,"RailGlow",s,8,l*C.Lane); }
            Along(r,"Spine",s,8);
            int n=(int)(s/8);
            if(n%2==0) Frame(r,"Post",s,190);
            if(n%14==0) Frame(r,"Vortex",s,300,(n/14)%2);
            if(n%3==0) foreach(int side in new[]{-1,1})
            {
                // 環道兩側一路立著城牆與尖塔，高過光纖，才感覺得到速度
                var a=r.path.Eval(s); var o=new Vector3(a.fwd.Z,0,-a.fwd.X).normalized*side;
                float off=24+20*Mathf.Repeat(n*.37f+side*.21f,1), high=Mathf.Repeat(n*.61f+side*.3f,1); int kind=(n/3+side+4)%3;
                var p=new Vector3(a.p.X,a.p.Y-46,a.p.Z)+o*off;
                Put(kind==0?"Keep":kind==1?"Spike":"Rampart",s,p,Quaternion.LookRotation(o),kind==1?Vector3.one*(2.2f+high):new Vector3(1,(kind==0?1.0f:1.35f)+.35f*high,1),300,30);
            }
            r.laid+=8;
        }
        Resort(r);
    }

    void City(float dt)
    {
        float s=reels[0].here, t=age; var path=reels[0].path;
        bool city=s>250 && s<1040;
        for(int i=0;i<traffic.Count;i++)
        {
            var (d,at,side,up,v)=traffic[i];
            if(d.gameObject.activeSelf!=city) d.gameObject.SetActive(city);
            if(!city) continue;
            at+=v*dt;
            if(at<s-40) at+=330; if(at>s+300) at-=330;
            traffic[i]=(d,at,side,up,v);
            if(at<C.DoorZ+20 || at>1020) { d.localPosition=Vector3.down*500; continue; }
            var a=path.Eval(at); var f=new Vector3(a.fwd.X,0,a.fwd.Z).normalized; var p=a.p.U()+Vector3.Cross(Vector3.up,f)*side+Vector3.up*up;
            d.localPosition=p; d.localRotation=Quaternion.LookRotation(v>0?f:-f);
        }
        bool sky=s>2150 && s<3420 && cleanNow<=0 || clean>0;
        if(globe.gameObject.activeSelf!=sky) globe.gameObject.SetActive(sky);
        if(sky) { globe.localRotation=Quaternion.Euler(12,t*4,0); globeRing.localRotation=Quaternion.Euler(24,-t*9,14); }
        bool near=s>2600;
        if(citadel.gameObject.activeSelf!=near) citadel.gameObject.SetActive(near);
        if(near)
        {
            citadelRing.localRotation=Quaternion.Euler(8*Mathf.Sin(t*.3f),t*10,5);
            if(cleanNow>0) citadel.localPosition+=Vector3.down*dt*70*cleanNow;
        }
        if(clean>0)
        {
            foreach(var x in reels[0].live) if(x.s==C.Arena || x.pool is "Vortex" or "Keep" or "Spike" or "Rampart") x.u.t.localPosition+=Vector3.down*dt*(26+150*cleanNow);
            foreach(var (g,p,delay) in dawn)
            {
                float k=Mathf.Clamp01((cleanTime-delay)/2.6f); k=1-(1-k)*(1-k)*(1-k);
                g.localPosition=p+Vector3.down*170*(1-k);
            }
            cleanTime+=dt;
        }
    }
    float cleanTime;

    /// 核心碎掉之後：早晨的城市從雲裡升起來。
    internal void Morning(Vector3 at,Vector3 ahead)
    {
        globe.localPosition=at-new Vector3(ahead.x,0,ahead.z).normalized*330+Vector3.Cross(Vector3.up,ahead)*70+Vector3.up*86; globe.localScale=Vector3.one*58;
        var gold=confetti.main; gold.startSize=new ParticleSystem.MinMaxCurve(.2f,.55f);
        clean=1; cleanTime=0;
        ahead.y=0; ahead.Normalize(); var right=Vector3.Cross(Vector3.up,ahead);
        var rnd=new System.Random(4);
        float R(float a,float b) => a+(float)rnd.NextDouble()*(b-a);
        for(int i=0;i<dawn.Count;i++)
        {
            // 前面五排給往前看的鏡頭，後面五排當小熊歡呼時的背景
            int line=i/8; float z=line<5?70+line*52+R(-12,12):-(70+(line-5)*46+R(-10,10)), x=(i%8-3.5f)*46+R(-14,14);
            if(Mathf.Abs(x)<28) x=28*Mathf.Sign(x)+x*.4f;
            var t=dawn[i].t; t.gameObject.SetActive(true);
            t.localRotation=Quaternion.LookRotation(ahead)*Quaternion.Euler(0,90*rnd.Next(4),0);
            t.localScale=new(1.1f,R(.75f,1.25f),1.1f);
            dawn[i]=(t,new Vector3(at.x,moods[5].floor+reach-14,at.z)+ahead*z+right*x,dawn[i].delay);
            t.localPosition=dawn[i].p+Vector3.down*170;
        }
    }
    protected override void OnDestroy() { base.OnDestroy(); Shader.SetGlobalVector(CleanId,Vector4.zero); }
}
}
