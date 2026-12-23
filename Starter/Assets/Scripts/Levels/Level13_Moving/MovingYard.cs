using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;

namespace MingChuan.Level13_Moving
{
/// 搬家這一天的五個地方：312 寢室、樓梯間、宿舍前庭、貨車與路、新家。同一張轉盤和兩張墊子跟著搬。
internal sealed class MovingYard : PaintedStage
{
    internal static readonly V TruckAt=new(0,0,3.78f), TableTop=new(0,.435f,0);
    internal static readonly float[] Slots={-1.73f,-.17f,1.59f};
    const float Sheet2K=2048;
    static Rect Region(float x,float y,float w,float h) => new((x+2)/Sheet2K,1-(y+h-2)/Sheet2K,(w-4)/Sheet2K,(h-4)/Sheet2K);
    internal static readonly Rect Slip=Region(832,1480,576,360), TapeRoll=Region(512,1416,1024,64);
    internal Camera view;
    internal Material glass;
    internal Transform truck, wing, table;
    internal readonly List<YardFriend> friends=new();
    internal BearRig bear;
    internal ParticleSystem dust, stars, confetti, exhaust;
    internal float wingOpen=1;
    readonly List<(Transform t,float seed,float size)> fog=new();
    Material fogMat; float fogLeft=1; bool fogGone;
    V[] fogAt=Fogs[(int)Place.Yard];
    internal Place place=Place.Yard;
    Transform[] sets; Transform stand, tarps, basket, roof, van;
    internal Transform Basket => basket;
    internal static readonly V BasketAt=new(1.45f,0,2.15f);
    readonly List<(int kind,int copy,Transform t)> chunks=new(); Transform road; readonly Transform[] stops=new Transform[2];
    Material roomGlass, homeGlass;
    internal readonly List<FoggyPuff> puffs=new();
    internal ParticleSystem smoke;
    Transform lib;
    float age;
    // 鏡頭：看哪裡、多遠、俯角、偏角、視角
    internal V look, lookGoal; internal float far=9, farGoal=9, pitch=20, pitchGoal=20, turn, turnGoal, fov=36, fovGoal=36, follow=3, kick;

    internal Material Guide(float mode,Color color,Texture mask=null)
    {
        var m=Keep(new Material(Resources.Load<Shader>("LibraryGuide")));
        m.SetFloat("_Mode",mode); m.SetColor("_Color",color); if(mask) m.SetTexture("_BaseMap",mask);
        return m;
    }
    internal Mesh Own(Mesh m) => Keep(m);

    /// 樣板零件的複製品，保留它在模型裡的位置。
    internal Transform Piece(string name,Transform parent)
    {
        var p=Copy(name,parent); p.localRotation=Quaternion.identity; p.localPosition=transform.InverseTransformPoint(Find(name).position); return p;
    }

    /// 平放在桌面上的一塊印刷（貼圖集裡的一塊）。
    internal Mesh Print(Rect r,float w,float h)
    {
        var m=Sheet(new(-w/2,0,-h/2),new(w/2,0,-h/2),new(w/2,0,h/2),new(-w/2,0,h/2));
        m.uv=new[]{new Vector2(r.x,r.y),new(r.xMax,r.y),new(r.xMax,r.yMax),new(r.x,r.yMax)};
        m.normals=new[]{V.up,V.up,V.up,V.up};
        return m;
    }

    internal TMP_Text Text3(Transform parent,V p,Vector2 size,float points,Color color,Quaternion facing,TextAlignmentOptions align=TextAlignmentOptions.Center)
    {
        var t=new GameObject("Print").AddComponent<TextMeshPro>();
        t.transform.SetParent(parent,false); t.transform.localPosition=p; t.transform.localRotation=facing;
        t.rectTransform.sizeDelta=size; t.font=CampusZoneRegistry.Instance.Font;
        t.enableAutoSizing=true; t.fontSizeMax=points; t.fontSizeMin=points*.4f; t.alignment=align; t.color=color; t.enableWordWrapping=false;
        return t;
    }

    ParticleSystem Solid(string name,Color color,float life,float size,float speed,float gravity,string mask="LibSoft")
    {
        var p=Puffs(name,color,life,size,speed,gravity,mask);
        p.GetComponent<ParticleSystemRenderer>().sharedMaterial=Guide(2,color,Resources.Load<Texture2D>(mask));
        return p;
    }

    internal void Build()
    {
        lib=Load("Moving"); lib.name="Things"; lib.gameObject.SetActive(false); Load("MoreThings").gameObject.SetActive(false);
        sets=new[]{Load("MoveRoom"),Load("MoveStair"),Load("Yard"),Load("MoveRoad"),Load("MoveHome")}; Shadows(Find("Sky"),false);   // 天空不能投影，否則會把太陽整個遮住
        glass=Guide(3,new Color(.80f,.95f,1,1)); glass.SetFloat("_Fill",.10f); glass.SetFloat("_Line",.65f);
        Paint("LibTarp").SetColor("_Tint",new Color(.90f,.86f,.78f));
        table=Take("Turn"); stand=Take("Stand"); tarps=Take("Tarps");
        roomGlass=Skin(Find("Room_Window"),"LibGlow"); homeGlass=Skin(Find("Home_Window"),"LibGlow"); Shadows(Find("Room_Window"),false); Shadows(Find("Home_Window"),false);
        basket=Copy("GiveBasket",transform); basket.localPosition=BasketAt; basket.gameObject.SetActive(false);
        Street();
        truck=Group("Truck",V.zero); Take("Truck_Body",truck); wing=Take("Truck_Wing",truck); truck.localPosition=TruckAt;
        Friends();

        Fog();
        smoke=Solid("Smoke",new Color(.97f,.95f,1,.9f),.9f,.42f,1.2f,-.10f);
        dust=Solid("Dust",new Color(.97f,.90f,.76f,.75f),.55f,.34f,1.1f,-.05f);
        stars=Solid("Stars",new Color(1,.80f,.18f,1),.75f,.17f,2.4f,.5f,"LibStar");
        exhaust=Solid("Exhaust",new Color(.88f,.88f,.92f,.6f),1.1f,.8f,.9f,-.12f);
        confetti=Solid("Confetti",Color.white,3.2f,.16f,5.2f,.42f,"LibStar");
        var m=confetti.main; var g=new Gradient{mode=GradientMode.Fixed};
        g.SetKeys(new[]{new GradientColorKey(new Color(1,.42f,.40f),.2f),new GradientColorKey(new Color(1,.80f,.24f),.4f),new GradientColorKey(new Color(.36f,.80f,.56f),.6f),new GradientColorKey(new Color(.34f,.68f,.96f),.8f),new GradientColorKey(new Color(.78f,.54f,.95f),1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,1)});
        m.startColor=new ParticleSystem.MinMaxGradient(g){mode=ParticleSystemGradientMode.RandomColor};
        view=View("Yard view",36,120,"MovingGrade");
        view.backgroundColor=new Color(.55f,.78f,.96f);
    }

    void Friends()
    {
        var cast=Load("Cast"); var cls=Load("Class");
        void Friend(string prefix,int faces,bool arm,V at,float size) { var f=new GameObject(prefix).AddComponent<YardFriend>(); f.transform.SetParent(transform,false); f.Build(this,prefix,faces,arm); f.transform.localPosition=at; f.transform.localScale=V.one*size; friends.Add(f); }
        Friend("Goose",4,true,new V(-1.36f,0,2.2f),.74f);
        Friend("Fox",5,true,new V(3.35f,0,2.45f),.74f);
        Friend("Rabbit",3,false,new V(-6.4f,.12f,7.6f),1.15f);
        Friend("Panda",3,false,new V(5.4f,.12f,7.7f),1.15f);
        Friend("Frog",3,false,new V(6.4f,.12f,7.9f),1.1f);
        cast.gameObject.SetActive(false); cls.gameObject.SetActive(false);
        bear=new GameObject("Bear").AddComponent<BearRig>(); bear.transform.SetParent(transform,false); bear.Build(this); bear.size=.62f;
        bear.transform.localPosition=new V(2.45f,0,2.35f); bear.transform.localRotation=Quaternion.Euler(0,196,0);
    }

    static readonly V[][] Fogs=
    {
        new V[]{new(-4.6f,2.9f,4.2f),new(4.8f,2.7f,4.2f),new(-5.4f,.8f,2.6f),new(5.4f,.7f,2.4f),new(0,3.3f,4.3f),new(-2.6f,.4f,3.4f)},
        new V[]{new(-4.8f,2.8f,4.6f),new(3.4f,2.9f,5.6f),new(-5.2f,.6f,2.8f),new(5.6f,.5f,3.2f),new(.6f,3.4f,5.8f),new(1.6f,.4f,3.8f)},
        new V[]{new(-7.5f,3.2f,9.8f),new(-3.6f,5.6f,10.4f),new(7.4f,3.4f,9.8f),new(1.6f,2.6f,9.4f),new(5.4f,1.0f,7.2f),new(-5.2f,1.0f,7.2f)},
        new V[]{new(-7.4f,2.2f,14),new(7.6f,2.4f,15),new(-6.4f,.7f,6),new(6.4f,.6f,5),new(0,5.2f,24),new(-3,3.8f,22)},
        new V[]{new(-4.4f,3.4f,4.2f),new(4.6f,3.2f,4.2f),new(-5.0f,.6f,2.8f),new(4.9f,.5f,2.6f),new(1.4f,3.6f,4.3f),new(-1.2f,3.2f,4.3f)},
    };
    void Fog()
    {
        var quad=Square(1); fogMat=Guide(4,new Color(.40f,.20f,.66f,.5f),soft); fogMat.renderQueue=2990;
        for(int i=0;i<6;i++) fog.Add((Card("Purple fog",quad,fogMat).transform,i*1.7f,(i<2?1:.62f)+.08f*(i%3)));
    }
    internal void ClearFog() => fogGone=true;
    internal void FogGone() => fogLeft=0;
    /// 開車時收起墊子。
    internal void Set(bool on) => tarps.gameObject.SetActive(on);
    internal float FogLeft => fogLeft;

    /// 路：三種街景各三段，跟著車往後退。
    void Street()
    {
        road=Group("Street",V.zero); van=Find("Road_Van"); roof=Find("Road_Roof");
        for(int k=0;k<3;k++) for(int i=0;i<3;i++) { var c=Copy("Road_"+"ABC"[k],road); chunks.Add((k,i,c)); }
        for(int k=0;k<2;k++) stops[k]=Copy("Road_Stop"+(k+1),road);
        foreach(var n in new[]{"Road_A","Road_B","Road_C","Road_Stop1","Road_Stop2"}) Find(n).gameObject.SetActive(false);
    }
    /// gone 是開了多遠，bend 是彎道往哪邊推。
    internal void Drive(float gone,float bend)
    {
        const float L=24; swing=Mathf.Lerp(swing,-bend*7,1-Mathf.Exp(-2.4f*Time.deltaTime)); road.localRotation=Quaternion.Euler(0,swing,0);
        foreach(var (kind,copy,t) in chunks)
        {
            // 第 n 段路是哪一種街景：看它落在哪一段旅程裡
            bool on=false; for(int n=Mathf.FloorToInt((gone-20)/L);n<=Mathf.FloorToInt((gone+64)/L);n++) { if(((n%3)+3)%3!=copy) continue; float mid=n*L; int k=mid<56?0:mid<128?1:2; if(k!=kind) continue; t.localPosition=new V(0,0,mid-gone); on=true; }
            t.gameObject.SetActive(on);
        }
        for(int k=0;k<2;k++) { float z=(k==0?RideSim.Length[0]:RideSim.Length[0]+RideSim.Length[1])-gone; stops[k].localPosition=new V(0,0,z); stops[k].gameObject.SetActive(z>-12 && z<50); }
    }
    float swing;
    internal void Roof(bool on) => roof.gameObject.SetActive(on);
    /// 整台車跟著路面顛。
    internal void Sway(float lean,float hop) { van.localPosition=V.up*hop; roof.localPosition=V.up*hop; van.localRotation=roof.localRotation=home; }
    readonly Quaternion home=Quaternion.identity;

    static readonly V[][] Stand=   // 鵝、狐、兔、熊貓、青蛙、小熊
    {
        new V[]{new(-1.45f,0,2.35f),new(3.5f,0,2.55f),new(-3.3f,0,2.75f),new(4.9f,0,3.0f),new(-4.9f,0,2.3f),new(2.2f,0,2.4f)},
        new V[]{new(-.7f,0,2.6f),new(3.6f,0,2.5f),new(4.8f,0,2.4f),new(-4.7f,0,1.9f),new(1.0f,0,2.7f),new(2.3f,0,2.4f)},
        new V[]{new(-1.36f,0,2.2f),new(3.35f,0,2.45f),new(-6.4f,.12f,7.6f),new(5.4f,.12f,7.7f),new(6.4f,.12f,7.9f),new(2.45f,0,2.35f)},
        new V[]{new(-4.0f,.05f,1.9f),new(4.0f,.05f,2.1f),new(4.9f,.05f,3.2f),new(-5.0f,.05f,3.0f),new(5.6f,.05f,1.6f),new(-3.1f,.05f,2.4f)},
        new V[]{new(-1.45f,0,2.5f),new(3.6f,0,2.4f),new(-3.4f,0,2.3f),new(-4.6f,0,1.7f),new(1.1f,0,2.8f),new(2.4f,0,2.5f)},
    };

    /// 換到哪個地方：打開那一組場景、擺好朋友、換空氣與窗外。
    internal void Go(Place to)
    {
        place=to; int k=(int)to;
        for(int i=0;i<sets.Length;i++) sets[i].gameObject.SetActive(i==k);
        truck.gameObject.SetActive(to==Place.Yard); road.gameObject.SetActive(to==Place.Van);
        table.gameObject.SetActive(to!=Place.Van); stand.gameObject.SetActive(to!=Place.Van); tarps.gameObject.SetActive(true); basket.gameObject.SetActive(false);
        for(int i=0;i<friends.Count;i++) { friends[i].transform.localPosition=Stand[k][i]; friends[i].transform.localScale=V.one*(i<2?.74f:to==Place.Yard?1.12f:.92f); friends[i].gameObject.SetActive(true); }
        bear.transform.localPosition=Stand[k][5]; bear.gameObject.SetActive(true);
        fogAt=Fogs[k]; fogLeft=1; fogGone=false; tarps.localPosition=to==Place.Van?V.up*.05f:V.zero;
        if(to==Place.Van) { Roof(false); swing=0; Drive(0,0); }
        roomGlass.SetColor("_Tint",new Color(1,.98f,.88f)); homeGlass.SetColor("_Tint",new Color(.40f,.30f,.62f));
        foreach(var p in puffs) if(p) Destroy(p.gameObject); puffs.Clear();
    }
    /// 新家的窗打開：紫霧出去，天光進來。
    internal float dawn;
    internal FoggyPuff Puff(V at,float size,Transform parent) { var p=new GameObject("Foggy").AddComponent<FoggyPuff>(); p.transform.SetParent(parent?parent:transform,false); p.Build(this,at,size,puffs.Count*1.9f+.4f); puffs.Add(p); return p; }

    /// 每個時段自己的空氣，紫霧越少越亮。
    void Weather()
    {
        float f=fogLeft; Color M(Color clear,Color foggy) => Color.Lerp(clear,foggy,f);
        switch(place)
        {
            case Place.Room: Air(M(new(.50f,.52f,.62f),new(.46f,.44f,.62f)),M(new(.38f,.31f,.26f),new(.33f,.27f,.28f)),M(new(.94f,.90f,.80f),new(.76f,.70f,.88f)),.004f+.006f*f,M(new(1.28f,1.12f,.86f),new(1.10f,.96f,.84f)),.72f); break;
            case Place.Stairs: Air(M(new(.50f,.56f,.60f),new(.46f,.46f,.62f)),M(new(.36f,.34f,.30f),new(.32f,.29f,.31f)),M(new(.86f,.92f,.90f),new(.72f,.70f,.90f)),.004f+.006f*f,M(new(1.24f,1.16f,1.0f),new(1.08f,1.0f,.92f)),.70f); break;
            case Place.Van: Air(M(new(.52f,.42f,.54f),new(.46f,.38f,.58f)),M(new(.38f,.28f,.24f),new(.32f,.25f,.28f)),M(new(1.0f,.76f,.56f),new(.80f,.60f,.76f)),.006f+.004f*f,M(new(1.46f,.98f,.60f),new(1.24f,.86f,.64f)),.80f); break;
            case Place.Home: { var sky=Color.Lerp(M(new(.44f,.38f,.44f),new(.38f,.31f,.48f)),new(.52f,.54f,.62f),dawn); Air(sky,Color.Lerp(new(.38f,.28f,.21f),new(.40f,.33f,.27f),dawn),Color.Lerp(new(.62f,.46f,.56f),new(.98f,.90f,.78f),dawn),.005f+.007f*f,Color.Lerp(new(1.06f,.80f,.54f),new(1.34f,1.16f,.88f),dawn),.62f); homeGlass.SetColor("_Tint",Color.Lerp(new Color(.40f,.30f,.62f),new Color(1.1f,1.02f,.86f),dawn)); break; }
            default: Air(M(new(.42f,.50f,.68f),new(.40f,.42f,.64f)),M(new(.34f,.28f,.23f),new(.30f,.25f,.27f)),M(new(.76f,.88f,.98f),new(.70f,.68f,.92f)),.0035f+.003f*f,M(new(1.42f,1.22f,.92f),new(1.22f,1.04f,.86f)),.84f); break;   // 方向與陰影來自校園的太陽
        }
    }

    internal void Frame(V target,float distance,float down,float yaw,float angle,float speed) { lookGoal=target; farGoal=distance; pitchGoal=down; turnGoal=yaw; fovGoal=angle; follow=speed; }
    internal void Cut() { look=lookGoal; far=farGoal; pitch=pitchGoal; turn=turnGoal; fov=fovGoal; }

    /// 滑鼠射線（關卡座標）。關卡離世界原點很遠，直接用 ScreenPointToRay 會有誤差，鏡頭一晃落點就跳格；所以自己算，也不含落箱的震動。
    internal Ray Pointer(Vector2 screen)
    {
        var q=Quaternion.Euler(pitch,turn,0); float t=Mathf.Tan(fov*.5f*Mathf.Deg2Rad);
        var d=new V((screen.x/Screen.width*2-1)*t*Screen.width/Screen.height,(screen.y/Screen.height*2-1)*t,1);
        return new Ray(look-q*V.forward*far,q*d);
    }

    internal void Tick(float dt)
    {
        age+=dt;
        float e=1-Mathf.Exp(-follow*dt);
        look=V.Lerp(look,lookGoal,e); far=Mathf.Lerp(far,farGoal,e); pitch=Mathf.Lerp(pitch,pitchGoal,e); turn=Mathf.Lerp(turn,turnGoal,e); fov=Mathf.Lerp(fov,fovGoal,e);
        kick=Mathf.MoveTowards(kick,0,dt*.6f);
        var q=Quaternion.Euler(pitch,turn,0);
        view.fieldOfView=fov;
        view.transform.localRotation=q; view.transform.localPosition=look-q*V.forward*far+V.up*(kick*.12f*Mathf.Sin(age*55));
        if(fogGone) fogLeft=Mathf.MoveTowards(fogLeft,0,dt/1.5f);
        Weather();
        var c=fogMat.GetColor("_Color"); c.a=(place==Place.Yard?.86f:.60f)*fogLeft; fogMat.SetColor("_Color",c);
        for(int i=0;i<fog.Count;i++)
        {
            var (t,seed,size)=fog[i]; bool on=fogLeft>.01f; if(t.gameObject.activeSelf!=on) t.gameObject.SetActive(on); if(!on) continue;
            float gone=1-fogLeft, wide=place==Place.Yard || place==Place.Van?5.6f:3.4f;
            t.localPosition=fogAt[i]+new V(Mathf.Sin(age*.35f+seed)*.5f,Mathf.Sin(age*.5f+seed*2)*.18f+gone*3.4f,0);
            t.rotation=view.transform.rotation; t.localScale=V.one*wide*size*(1+.08f*Mathf.Sin(age*.6f+seed)+gone*.7f);
        }
        foreach(var p in puffs) if(p && p.gameObject.activeSelf) p.Tick(dt,view.transform.position);
        wing.localRotation=Quaternion.Euler(88*Mathf.SmoothStep(0,1,wingOpen),0,0);
        foreach(var f in friends) if(f.gameObject.activeSelf) f.Tick(dt,view.transform.position);
        if(bear.gameObject.activeSelf) bear.Pose(0,true,0,dt);
    }

    /// 誰在說話：那一位點點頭。
    internal void Speak(string who) { int i=who.StartsWith("一鵝")?0:who.StartsWith("狐")?1:who.StartsWith("兔")?2:who.StartsWith("熊貓")?3:who.StartsWith("青蛙")?4:-1; if(i>=0) friends[i].Nod(); }
    internal void Cheer(bool on) { foreach(var f in friends) f.cheering=on; bear.cheering=on; }
}

/// 來送行的紙片立牌：平常左右晃、會轉頭看鏡頭，裝好一箱就跳起來歡呼。
internal sealed class YardFriend : MonoBehaviour
{
    Transform sheet, head, arm;
    readonly List<GameObject> faces=new();
    float age, nod; int face=-1;
    internal bool cheering;

    internal void Build(MovingYard yard,string prefix,int count,bool hasArm)
    {
        age=prefix.Length*1.7f;
        sheet=new GameObject("Sheet").transform; sheet.SetParent(transform,false);
        Transform Part(string n,Transform parent) { var t=yard.Take(n,parent); foreach(Transform c in t) c.gameObject.SetActive(true); return t; }
        Part(prefix+"_Body",sheet); head=Part(prefix+"_Head",sheet);
        for(int i=0;i<count;i++) faces.Add(Part(prefix+"_Face"+i,head).gameObject);
        if(hasArm) arm=Part(prefix+"_Arm",sheet);
        Face(0);
    }
    internal void Face(int i) { if(i==face) return; face=i; for(int k=0;k<faces.Count;k++) faces[k].SetActive(k==i); }
    internal void Nod() => nod=.7f;

    internal void Tick(float dt,V eye)
    {
        age+=dt; nod-=dt;
        var to=eye-transform.position; to.y=0;
        if(to.sqrMagnitude>.01f) transform.rotation=Quaternion.LookRotation(-to);
        float jump=cheering?Mathf.Abs(Mathf.Sin(age*7.5f)):0;
        sheet.localPosition=V.up*(.18f*jump);
        sheet.localRotation=Quaternion.Euler(0,0,cheering?5*Mathf.Sin(age*7.5f):1.6f*Mathf.Sin(age*1.2f));
        head.localRotation=Quaternion.Euler(nod>0?-9*Mathf.Abs(Mathf.Sin(nod*13)):0,0,3*Mathf.Sin(age*1.7f));
        if(arm) arm.localRotation=Quaternion.Euler(0,0,cheering?24*Mathf.Sin(age*12)+18:4*Mathf.Sin(age*1.4f));
    }
}
}
