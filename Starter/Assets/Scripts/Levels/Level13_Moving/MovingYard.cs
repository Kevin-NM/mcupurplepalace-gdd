using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;

namespace MingChuan.Level13_Moving
{
/// 退宿日的宿舍前庭：大晴天、兩張野餐墊、會轉的木棧板、輸送帶與淨化宅急便的貨車。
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
    readonly List<(Transform t,V at,float seed,int group,float size)> fog=new();
    readonly Material[] fogMat=new Material[3];
    readonly float[] fogLeft={1,1,1};
    readonly bool[] fogGone=new bool[3];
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
        lib=Load("Moving"); lib.name="Things"; lib.gameObject.SetActive(false);
        Load("Yard"); Shadows(Find("Sky"),false);   // 天空不能投影，否則會把太陽整個遮住
        glass=Guide(3,new Color(.80f,.95f,1,1)); glass.SetFloat("_Fill",.10f); glass.SetFloat("_Line",.65f);
        Paint("LibTarp").SetColor("_Tint",new Color(.90f,.86f,.78f));
        table=Take("Turn");
        truck=Group("Truck",V.zero); Take("Truck_Body",truck); wing=Take("Truck_Wing",truck); truck.localPosition=TruckAt;
        Friends();

        Fog();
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

    void Fog()
    {
        var quad=Square(1);
        for(int i=0;i<3;i++) { fogMat[i]=Guide(4,new Color(.40f,.20f,.66f,.5f),soft); fogMat[i].renderQueue=2990; }
        V[] at={new(-7.5f,3.2f,9.8f),new(-3.6f,5.6f,10.4f),new(-5.2f,1.0f,7.2f),new(-9.5f,6.2f,10),new(-4.9f,.5f,3.6f),new(-6.5f,.6f,1.2f),
                new(0,4.4f,10.6f),new(1.6f,2.6f,9.4f),new(-1.6f,1.2f,8.4f),new(.4f,7.2f,11),new(0,.4f,6.6f),new(-4.7f,.4f,-1.2f),
                new(7.4f,3.4f,9.8f),new(3.8f,5.6f,10.4f),new(5.4f,1.0f,7.2f),new(9.8f,6.2f,10),new(5.0f,.5f,3.6f),new(5.4f,.4f,.4f)};
        for(int i=0;i<at.Length;i++) fog.Add((Card("Purple fog",quad,fogMat[i/6]).transform,at[i],i*1.7f,i/6,(i%6<4?5.4f:2.7f)+.5f*(i%3)));
    }

    internal void ClearFog(int group) => fogGone[group]=true;
    internal float FogLeft => (fogLeft[0]+fogLeft[1]+fogLeft[2])/3;

    /// 每關自己的空氣：藍天、暖地，紫霧越少越亮。
    void Weather()
    {
        float f=FogLeft;
        Air(Color.Lerp(new Color(.42f,.50f,.68f),new Color(.40f,.42f,.64f),f),Color.Lerp(new Color(.34f,.28f,.23f),new Color(.30f,.25f,.27f),f),Color.Lerp(new Color(.76f,.88f,.98f),new Color(.70f,.68f,.92f),f),.0035f+.003f*f,Color.Lerp(new Color(1.42f,1.22f,.92f),new Color(1.22f,1.04f,.86f),f),.84f);   // 方向與陰影來自校園的太陽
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
        for(int i=0;i<3;i++) if(fogGone[i]) fogLeft[i]=Mathf.MoveTowards(fogLeft[i],0,dt/1.5f);
        Weather();
        for(int i=0;i<3;i++) { var c=fogMat[i].GetColor("_Color"); c.a=.86f*fogLeft[i]; fogMat[i].SetColor("_Color",c); }
        foreach(var (t,at,seed,group,size) in fog)
        {
            bool on=fogLeft[group]>.01f; if(t.gameObject.activeSelf!=on) t.gameObject.SetActive(on); if(!on) continue;
            float gone=1-fogLeft[group];
            t.localPosition=at+new V(Mathf.Sin(age*.35f+seed)*.5f,Mathf.Sin(age*.5f+seed*2)*.18f+gone*3.4f,0);
            t.rotation=view.transform.rotation; t.localScale=V.one*size*(1+.08f*Mathf.Sin(age*.6f+seed)+gone*.7f);
        }
        wing.localRotation=Quaternion.Euler(88*Mathf.SmoothStep(0,1,wingOpen),0,0);
        foreach(var f in friends) f.Tick(dt,view.transform.position);
        bear.Pose(0,true,0,dt);
    }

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
