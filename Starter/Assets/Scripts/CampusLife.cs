using System.Collections.Generic;
using UnityEngine;

// 校園散景人物不參與物理、點選或關卡判定。每個活動關節共用同一張色票材質。
public sealed class CampusLife : MonoBehaviour
{
    enum Activity { Walk, Chat, Read, Football, Sketch }
    enum Ink { Hair, Dark, Skin, Tan, White, Red, Gold, Jade, Blue, Lilac, Brown, Blush, Denim }
    static readonly Color32[] Palette={
        new(48,34,46,255),new(32,43,65,255),new(255,205,158,255),new(200,132,88,255),
        new(255,245,213,255),new(210,63,49,255),new(255,184,49,255),new(19,143,135,255),
        new(64,120,190,255),new(164,111,196,255),new(112,58,43,255),new(248,128,109,255),new(57,76,114,255)
    };
    sealed class Student
    {
        public Transform root,head,umbrella,pencil;
        public readonly Transform[] arms=new Transform[2],legs=new Transform[2];
        public Activity activity;
        public float phase;
        public Vector2 a,b;
    }
    readonly List<Student> students=new();
    readonly List<Mesh> meshes=new();
    readonly List<Vector3> points=new();
    readonly List<Vector2> uv=new();
    readonly List<int> tris=new();
    Material paper;
    Texture2D swatches;
    Mesh cube;
    Transform ball;

    public void Build(Material source,Mesh box)
    {
        cube=box;
        swatches=new Texture2D(Palette.Length,1,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        swatches.SetPixels32(Palette);
        swatches.Apply(false,true);
        paper=new Material(source);
        paper.SetTexture("_BaseMap",swatches);
        paper.SetColor("_BaseColor",Color.white);

        Add(Activity.Chat,Ink.Jade,-1.99f,4.23f,112);
        Add(Activity.Chat,Ink.Gold,-.49f,3.81f,-103);
        Add(Activity.Walk,Ink.Red,1.26f,5.5f,0,new(3.05f,17.4f));
        Add(Activity.Walk,Ink.Blue,-16.44f,8,0,new(-14.68f,30));
        Add(Activity.Read,Ink.Lilac,-18.17f,15.57f,95);
        Add(Activity.Sketch,Ink.Gold,-15.94f,41.22f,-68);
        Add(Activity.Walk,Ink.Jade,3.4f,28,0,new(3.34f,34.6f));
        Add(Activity.Chat,Ink.Red,-1.69f,42.26f,53);
        Add(Activity.Chat,Ink.Blue,-.21f,42.85f,-94);
        Add(Activity.Football,Ink.Red,-8.14f,10.42f,0);
        Add(Activity.Football,Ink.Blue,-7.86f,17.58f,180);
        Oval(Ink.White,0,0,0,.32f,.32f,.32f);
        foreach(var axis in new[]{Vector3.up,Vector3.down,Vector3.right,Vector3.left,Vector3.forward,Vector3.back})
        {
            var patch=axis*.127f;
            Oval(Ink.Dark,patch.x,patch.y,patch.z,.12f,.12f,.12f);
        }
        ball=Finish(transform,"Match ball",Vector3.zero);
        Pose(Time.time);
        WeatherRules.Changed+=WeatherChanged;
    }

    // 以橢球和紙板合成各部位，色票烘進 UV，避免每個五官各佔一個 Renderer。
    void Oval(Ink ink,float x,float y,float z,float w,float h,float d,float angle=0,bool box=false)
    {
        int start=points.Count;
        var matrix=Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.Euler(0,0,angle),new Vector3(w,h,d));
        if(box)
        {
            foreach(var v in cube.vertices) points.Add(matrix.MultiplyPoint3x4(v));
            foreach(int t in cube.triangles) tris.Add(start+t);
        }
        else
        {
            const int segments=12,rings=8;
            for(int i=0;i<=rings;i++)
            {
                float a=i*Mathf.PI/rings, r=.5f*Mathf.Sin(a);
                for(int j=0;j<segments;j++)
                {
                    float b=2*Mathf.PI*j/segments;
                    points.Add(matrix.MultiplyPoint3x4(new Vector3(r*Mathf.Cos(b),.5f*Mathf.Cos(a),r*Mathf.Sin(b))));
                    if(i==rings) continue;
                    int p=start+i*segments+j,q=start+i*segments+(j+1)%segments;
                    if(i>0){tris.Add(p);tris.Add(q);tris.Add(p+segments);}
                    if(i<rings-1){tris.Add(q);tris.Add(q+segments);tris.Add(p+segments);}
                }
            }
        }
        var color=new Vector2(((int)ink+.5f)/Palette.Length,.5f);
        while(uv.Count<points.Count)uv.Add(color);
    }

    Transform Finish(Transform parent,string label,Vector3 position)
    {
        var mesh=new Mesh {name=label};
        mesh.SetVertices(points);
        mesh.SetTriangles(tris,0);
        mesh.SetUVs(0,uv);
        mesh.RecalculateNormals();
        mesh.UploadMeshData(true);
        meshes.Add(mesh);
        points.Clear();uv.Clear();tris.Clear();
        var node=new GameObject(label).transform;
        node.SetParent(parent,false);
        node.localPosition=position;
        node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        node.gameObject.AddComponent<MeshRenderer>().sharedMaterial=paper;
        return node;
    }

    void Add(Activity activity,Ink shirt,float x,float z,float yaw,Vector2 end=default)
    {
        int id=students.Count;
        var s=new Student{a=new Vector2(x,z),b=end,activity=activity,phase=id*1.73f};
        students.Add(s);
        bool sport=activity==Activity.Football;
        var hair=id%3==1?Ink.Brown:Ink.Hair;
        var skin=id%4==3?Ink.Tan:Ink.Skin;
        Oval(shirt,0,.795f,0,.54f,.72f,.38f);
        Oval(Ink.White,0,1.05f,.05f,.35f,.14f,.29f);
        Oval(Ink.White,.113f,.866f,.18f,.1f,.09f,.015f,0,true);
        if(!sport)
        {
            Oval(Ink.Denim,0,.79f,-.219f,.49f,.56f,.28f);
            Oval(Ink.Gold,0,.72f,-.35f,.26f,.19f,.045f);
            for(int j=-1;j<=1;j+=2)Oval(Ink.Dark,j*.164f,.93f,.1f,.054f,.37f,.12f,j*9);
        }
        if(activity==Activity.Read)
        {
            for(int j=-1;j<=1;j+=2)
            {
                Oval(Ink.White,j*.13f,.956f,.335f,.257f,.32f,.05f,j*12,true);
                Oval(Ink.Jade,j*.13f,.954f,.368f,.265f,.32f,.025f,j*12,true);
                Oval(skin,j*.247f,.92f,.381f,.11f,.12f,.09f);
            }
        }
        if(activity==Activity.Sketch)
        {
            Oval(Ink.Brown,0,.96f,.375f,.46f,.49f,.044f,0,true);
            Oval(Ink.White,0,.96f,.339f,.415f,.45f,.023f,0,true);
            Oval(Ink.Dark,0,1.18f,.37f,.16f,.064f,.08f,0,true);
        }
        s.root=Finish(transform,activity.ToString(),new Vector3(x,CampusArchitecture.Grade(z)+(sport?.03f:0),z));
        s.root.rotation=Quaternion.Euler(0,yaw,0);
        if(activity==Activity.Sketch)
        {
            Oval(Ink.Gold,0,0,0,.027f,.26f,.027f,-23,true);
            Oval(Ink.Dark,-.055f,.132f,0,.023f,.041f,.023f,-23);
            s.pencil=Finish(s.root,"Pencil",new Vector3(.145f,.95f,.312f));
        }
        Oval(skin,0,0,0,.64f,.62f,.55f);
        Oval(hair,0,.062f,-.064f,.697f,.66f,.57f);
        Oval(hair,-.131f,.217f,.153f,.443f,.2f,.227f,23);
        Oval(hair,.192f,.197f,.144f,.327f,.214f,.205f,-36);
        if(id%3==1) Oval(hair,0,.19f,-.34f,.345f,.41f,.32f);
        for(int j=-1;j<=1;j+=2)
        {
            Oval(skin,j*.304f,-.012f,0,.115f,.149f,.098f);
            Oval(Ink.Dark,j*.115f,.004f,.253f,.061f,.105f,.043f);
            Oval(Ink.White,j*.115f-.006f,.026f,.274f,.019f,.026f,.013f);
            Oval(Ink.Blush,j*.18f,-.072f,.212f,.081f,.039f,.026f);
            Oval(Ink.Brown,j*.021f,-.119f,.254f,.052f,.014f,.015f,j*20);
        }
        if(sport || id%4==2)
        {
            Oval(shirt,0,.289f,-.02f,.718f,.31f,.638f);
            Oval(shirt,0,.237f,.263f,.63f,.058f,.365f);
            Oval(Ink.White,0,.338f,.282f,.11f,.084f,.026f);
        }
        s.head=Finish(s.root,"Head",Vector3.up*1.329f);
        for(int k=0;k<2;k++)
        {
            int side=2*k-1;
            Oval(shirt,0,-.143f,0,.162f,.386f,.169f);
            Oval(skin,0,-.342f,0,.137f,.173f,.135f);
            s.arms[k]=Finish(s.root,"Sleeve",new Vector3(side*.244f,.992f,0));
            Oval(sport?Ink.White:Ink.Denim,0,-.228f,0,.183f,.496f,.19f);
            Oval(Ink.Dark,0,-.44f,.033f,.207f,.15f,.286f);
            Oval(Ink.White,0,-.485f,.033f,.214f,.076f,.291f);
            s.legs[k]=Finish(s.root,"Shoe",new Vector3(side*.112f,.525f,0));
        }
        if(!sport && activity!=Activity.Read)
        {
            Canopy(shirt);
            s.umbrella=Finish(s.root,"Umbrella",Vector3.zero);
        }
    }

    void Canopy(Ink color)
    {
        // 八片摺傘，傘緣留白。上下分開繞序讓兩面都能從行人視角看到。
        var center=new Vector3(.25f,2.23f,.2f);
        Oval(Ink.Dark,.25f,1.47f,.2f,.026f,1.56f,.026f,0,true);
        Oval(Ink.Dark,.25f,2.255f,.2f,.063f,.107f,.063f);
        for(int i=0;i<16;i++)
        {
            Vector3 Ray(int j) => Quaternion.Euler(0,j*22.5f,0)*Vector3.forward;
            Vector3 a=Ray(i), b=Ray(i+1);
            Vector3 midA=center+a*.41f-Vector3.up*.119f,midB=center+b*.41f-Vector3.up*.119f;
            Vector3 edgeA=center+a*.639f-Vector3.up*(i%2==0?.35f:.316f);
            Vector3 edgeB=center+b*.639f-Vector3.up*(i%2==0?.316f:.35f);
            Ink panel=(i/2)%2==0?color:Ink.White;
            Triangle(center,midA,midB,panel);
            Triangle(midA,edgeA,edgeB,panel);
            Triangle(midA,edgeB,midB,panel);
            Triangle(edgeA,edgeA-Vector3.up*.04f,edgeB,Ink.White);
            Triangle(edgeB,edgeA-Vector3.up*.04f,edgeB-Vector3.up*.04f,Ink.White);
        }
        void Triangle(Vector3 a,Vector3 b,Vector3 c,Ink paint)
        {
            int n=points.Count;
            points.AddRange(new[]{a,b,c,a,c,b});
            for(int k=0;k<6;k++)
            {
                tris.Add(n+k);
                uv.Add(new Vector2(((int)paint+.5f)/Palette.Length,.5f));
            }
        }
    }

    void WeatherChanged(PalaceRules rules) => Pose(Time.time);

    void Update()
    {
        if(PlayerContext.Zone==PalaceId.None && Time.timeScale>0) Pose(Time.time);
    }

    void Pose(float time)
    {
        bool rain=WeatherRules.Current.rain;
        float pass=Mathf.Repeat(time,3.6f)/1.8f;
        if(ball.gameObject.activeSelf==rain) ball.gameObject.SetActive(!rain);
        float t=Mathf.PingPong(pass,1);
        ball.localPosition=new Vector3(-8,.19f+.27f*4*t*(1-t),Mathf.Lerp(10.81f,17.19f,t));
        ball.localRotation=Quaternion.Euler(t*2200,0,0);
        foreach(var s in students)
        {
            bool sport=s.activity==Activity.Football;
            if(sport && s.root.gameObject.activeSelf==rain) s.root.gameObject.SetActive(!rain);
            if(s.umbrella && s.umbrella.gameObject.activeSelf!=rain) s.umbrella.gameObject.SetActive(rain);
            float clock=time+s.phase, swing=0, kick=0;
            if(s.pencil)
                s.pencil.localPosition=new Vector3(.148f+.054f*Mathf.Sin(time*4),.89f+.036f*Mathf.Cos(time*7),.312f);
            bool book=s.activity==Activity.Read || s.activity==Activity.Sketch;
            if(s.activity==Activity.Walk)
            {
                float length=Vector2.Distance(s.a,s.b),duration=length/1.24f;
                float cycle=duration+1;
                float part=Mathf.Repeat(clock,cycle);
                bool back=Mathf.Repeat(clock,2*cycle)>=cycle;
                float progress=Mathf.Clamp01(part/duration);
                Vector2 p=Vector2.Lerp(s.a,s.b,back?1-progress:progress);
                float yaw=Mathf.Atan2(s.b.x-s.a.x,s.b.y-s.a.y)*Mathf.Rad2Deg;
                float turn=Mathf.SmoothStep(0,180,Mathf.Clamp01(part-duration));
                s.root.localRotation=Quaternion.Euler(0,yaw+(back?180:0)+turn,0);
                swing=part<duration?Mathf.Sin(part*8.1f)*23:0;
                s.root.localPosition=new Vector3(p.x,CampusArchitecture.Grade(p.y)+Mathf.Abs(swing)*.0012f,p.y);
            }
            if(sport)
            {
                float delta=Mathf.Abs(pass-(s.a.y>14?1:0));
                kick=47*Mathf.Max(0,1-Mathf.Min(delta,2-delta)*7);
            }
            s.head.localRotation=Quaternion.Euler((book?24:0)+4*Mathf.Sin(clock*2),8*Mathf.Sin(clock*1.5f),0);
            for(int k=0;k<2;k++)
            {
                float side=k*2-1;
                s.legs[k].localRotation=Quaternion.Euler(side*swing-(k==1?kick:0),0,0);
                float gesture=s.activity==Activity.Chat && k==0? -33-29*Mathf.Sin(clock*2):0;
                float arm=rain && k==1 ? -41 : book ? -73 : gesture-side*swing;
                s.arms[k].localRotation=Quaternion.Euler(arm,0,side*(sport?24:6));
            }
        }
    }

    void OnDestroy()
    {
        WeatherRules.Changed-=WeatherChanged;
        foreach(var mesh in meshes) Destroy(mesh);
        if(paper) Destroy(paper);
        if(swatches) Destroy(swatches);
    }
}
