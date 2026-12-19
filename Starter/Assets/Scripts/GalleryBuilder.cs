using System.Collections.Generic;
using UnityEngine;

/// 三層紙片疊色，碰撞只留在展品與機關根節點。
public sealed class GalleryBuilder : MonoBehaviour
{
    const int Ink = 0x263356, Plum = 0x118D9F, Pink = 0xED3680, Cream = 0xFFF0C9,
        Mint = 0x49DCCF, Gold = 0xFFBC48, Lilac = 0xFF9557, Red = 0xF72948;
    readonly Dictionary<int, Material> palette = new();
    Mesh cube, disc, print;
    Font font;
    Shader paperShader;
    Material lettering;
    Texture2D cast;
    readonly List<Material> papers = new();

    public static void Build(DesignGalleryManager g) => g.gameObject.AddComponent<GalleryBuilder>().Assemble(g);

    void OnDestroy()
    {
        Font.textureRebuilt -= RefreshLettering;
        foreach (var material in palette.Values) Destroy(material);
        foreach (var paper in papers) Destroy(paper);
        if (font) Destroy(font);
    }

    static Mesh Shape(PrimitiveType type)
    {
        var sample = GameObject.CreatePrimitive(type);
        sample.SetActive(false);
        var mesh = sample.GetComponent<MeshFilter>().sharedMesh;
        Destroy(sample);
        return mesh;
    }

    static Transform Node(Transform parent, string label, float x, float y, float z)
    {
        var t = new GameObject(label).transform;
        t.SetParent(parent, false);
        t.localPosition = new Vector3(x,y,z);
        return t;
    }

    Renderer Cut(Transform parent, int ink, float x, float y, float z, float w, float h, float d,
        float turn = 0, bool round = false)
    {
        var t = Node(parent, round ? "Disc" : "Fold", x,y,z);
        t.localScale = round ? new Vector3(w,d/2,h) : new Vector3(w,h,d);
        t.localRotation = Quaternion.AngleAxis(turn,Vector3.forward) * Quaternion.Euler(round ? 90 : 0,0,0);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = round ? disc : cube;
        var r = t.gameObject.AddComponent<MeshRenderer>();
        if (!palette.TryGetValue(ink,out var m))
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.color = new Color32((byte)(ink>>16),(byte)(ink>>8),(byte)ink,255);
            m.SetFloat("_Smoothness", .06f);
            palette.Add(ink,m);
        }
        r.sharedMaterial = m;
        return r;
    }

    static void Hitbox(Transform t, float width, float height, float depth, float y = 0)
    {
        var box = t.gameObject.AddComponent<BoxCollider>();
        box.size = new Vector3(width,height,depth);
        box.center = Vector3.up*y;
    }

    PhotoSubject Exhibit(string name, string hint, float x, float y, float z, float w, float h)
    {
        var t = Node(transform,name,x,y,z);
        Hitbox(t,w,h,.27f);
        var s = t.gameObject.AddComponent<PhotoSubject>();
        s.displayName = name;
        s.idleHint = hint;
        s.SetPerforming(false);
        return s;
    }

    void Assemble(DesignGalleryManager g)
    {
        cube = Shape(PrimitiveType.Cube);
        disc = Shape(PrimitiveType.Cylinder);
        print = Shape(PrimitiveType.Quad);
        paperShader = Resources.Load<Shader>("GalleryPaper");
        cast = Resources.Load<Texture2D>("GalleryCast");
        DressRoom();
        font = Font.CreateDynamicFontFromOSFont(new[]{"Microsoft JhengHei","PingFang TC","Noto Sans CJK TC"},64);
        if (font)
        {
            // Default TextMesh draws over the subjects even when it is behind them.
            lettering = Paper(null,Color.white);
            lettering.SetFloat("_Lettering",1);
            Font.textureRebuilt += RefreshLettering;
            RefreshLettering(font);
        }
        Cut(transform,Red,0,.012f,-3.8f,8.6f,.02f,.11f);
        for (int i=-4; i<=4; i++)
            Cut(transform,Cream,i,.024f,-3.8f,.045f,.012f,.22f);

        g.paperMan = Exhibit("沉思的紙人","把紙人移到畫面中央",-2.6f,.85f,2.1f,1.12f,1.7f);
        g.cat = Exhibit("聚光燈下的跳躍紙貓","按下毛球彈射器，等牠跳起來再拍",-.52f,.8f,2,.98f,.9f);
        g.butterfly = Exhibit("起飛的紙蝶","紙蝶還在休息，先啟動右側電風扇",2.6f,.95f,2.2f,1.3f,.9f);
        Plinth(0,2,2.2f,.35f);
        Plinth(2.6f,2.2f,1.4f,.5f);
        Mat(-2.6f,.012f,2.1f,1.82f,1.23f,Pink);
        Mat(-2.6f,.018f,2.1f,1.72f,1.13f,Cream);
        Mat(-2.6f,.024f,2.1f,1.08f,.48f,0xAB736B);
        Mat(2.6f,.507f,2.2f,.88f,.38f,0xAB736B);
        Cast(g);
        foreach (var s in new[]{g.paperMan,g.cat,g.butterfly})
            s.boundsRenderers = s.GetComponentsInChildren<Renderer>();

        g.frames = new[]{Frame(-3.1f,2.4f),Frame(3.1f,2.4f),Frame(0,3.2f)};
        Machines(g);
        g.spotlight.pool = Mat(0,.357f,2,2.11f,.88f,Gold);
    }

    void RefreshLettering(Font rebuilt)
    {
        if (rebuilt == font && lettering) lettering.SetTexture("_BaseMap",font.material.mainTexture);
    }

    GameObject Mat(float x,float y,float z,float width,float depth,int color)
    {
        var mat = Cut(transform,color,x,y,z,width,depth,.004f,0,true);
        mat.transform.localRotation = Quaternion.identity;
        return mat.gameObject;
    }

    Material Paper(Texture2D art, Color tint)
    {
        var material = new Material(paperShader);
        papers.Add(material);
        material.SetColor("_BaseColor", tint);
        if (art) material.SetTexture("_BaseMap", art);
        return material;
    }

    Transform Sheet(Transform parent, Material material, Vector3 position, float width, float height)
    {
        var t = Node(parent,"Paper",position.x,position.y,position.z);
        t.localScale = new Vector3(width,height,1);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = print;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        return t;
    }

    void DressRoom()
    {
        // The old hall combines the dark tiles and wall reliefs into a single mesh.
        var oldHall = transform.parent.Find("DesignHall");
        if (oldHall) oldHall.GetComponent<MeshRenderer>().enabled = false;
        var sky = Paper(Resources.Load<Texture2D>("GallerySky"),Color.white);
        var floor = Paper(null,new Color32(255,236,191,255));
        floor.SetFloat("_Pattern",1);
        Sheet(transform,floor,new Vector3(0,.004f,0),10,12).localRotation = Quaternion.Euler(90,0,0);
        Sheet(transform,Paper(null,new Color32(255,249,218,255)),new Vector3(0,3.99f,0),10,12)
            .localRotation = Quaternion.Euler(90,0,0);
        foreach (int sign in new[]{-1,1})
        {
            Sheet(transform,sky,new Vector3(0,2,sign*5.49f),9.7f,4);
            for (int half=-1;half<=1;half+=2)
                Sheet(transform,sky,new Vector3(sign*4.55f,2,half*2.75f),5.51f,4)
                    .localRotation = Quaternion.Euler(0,sign*90,0);
            Cut(transform,Plum,sign*4.54f,.09f,0,.11f,.18f,11);
            Cut(transform,Gold,sign*4.54f,.2f,0,.12f,.04f,11);
        }
    }

    // Atlas UVs are normalized so Unity can resize the texture on import.
    Transform Standee(Transform pivot, Texture2D atlas, Rect uv, float x, float w, float h, float y = 0)
    {
        var card = Node(pivot,"Cutout",x,y,0);
        var face = Paper(atlas,Color.white);
        face.SetTextureScale("_BaseMap",uv.size);
        face.SetTextureOffset("_BaseMap",uv.position);
        var edge = new Material(face);
        papers.Add(edge);
        edge.SetColor("_BaseColor",new Color(.45f,.32f,.24f));
        for(int i=-1;i<=1;i++)
            Sheet(card,i!=0 ? face : edge,new Vector3(0,0,i*.012f),w,h);
        return card;
    }

    void Cast(DesignGalleryManager g)
    {
        var poses = Resources.Load<Texture2D>("GalleryPoses");
        var motion = Resources.Load<Texture2D>("GalleryMotion");
        var artist = g.paperMan.transform;
        g.paperMan.SetFrames(
            Standee(artist,cast,new Rect(.051f,.491f,.391f,.509f),0,1.3f,1.7f),
            Standee(artist,motion,new Rect(.095f,.517f,.29f,.48f),0,1.04f,1.7f),
            Standee(artist,poses,new Rect(.085f,.502f,.355f,.498f),0,1.22f,1.7f),
            Standee(artist,poses,new Rect(.583f,.502f,.35f,.498f),0,1.2f,1.7f),
            Standee(artist,motion,new Rect(.59f,.517f,.292f,.48f),0,1.03f,1.7f));
        var cat = g.cat.transform;
        g.cat.SetFrames(
            Standee(cat,poses,new Rect(.08f,.027f,.36f,.46f),0,.74f,.94f),
            Standee(cat,poses,new Rect(.536f,.04f,.414f,.442f),0,.82f,.88f,-.01f),
            Standee(cat,motion,new Rect(.09f,.008f,.33f,.5f),0,.76f,1.14f),
            Standee(cat,cast,new Rect(.52f,.493f,.45f,.504f),0,.84f,.92f),
            Standee(cat,motion,new Rect(.513f,.083f,.452f,.36f),0,.97f,.78f,-.06f));
        var b = g.butterfly;
        b.leftWing = Node(b.transform,"Left fold",0,0,0);
        b.rightWing = Node(b.transform,"Right fold",0,0,0);
        Standee(b.leftWing,cast,new Rect(0,.036f,.25f,.424f),-.3025f,.605f,1);
        Standee(b.rightWing,cast,new Rect(.25f,.036f,.244f,.424f),.295f,.59f,1);
    }

    void Plinth(float x,float z,float w,float h)
    {
        var t = Node(transform,"Plinth",x,0,z);
        Hitbox(t,w,h,.94f,h/2);
        Cut(t,Plum,0,(h-.08f)/2,0,w-.08f,h-.08f,.91f);
        Cut(t,Gold,0,h-.09f,0,w,.04f,.94f);
        Cut(t,Cream,0,h-.035f,0,w,.07f,.94f);
        for(int i=-2;i<=2;i++) Cut(t,Pink,i*w/6,.13f,-.46f,.1f,.1f,.02f,45);
    }

    GalleryFrameDisplay Frame(float x,float w)
    {
        var t = Node(transform,"Print",x,1.98f,5.4f);
        float h = w*9/16;
        var f = t.gameObject.AddComponent<GalleryFrameDisplay>();
        Cut(t,Plum,0,0,.065f,w+.23f,h+.23f,.06f);
        Cut(t,Cream,0,0,.03f,w+.17f,h+.17f,.04f);
        var blank = Paper(null, new Color32(255,225,155,255));
        f.photoSurface = Sheet(t,blank,Vector3.zero,w,h).GetComponent<Renderer>();
        f.placeholder = Node(t,"Awaiting print",0,0,-.02f).gameObject;
        var camera = Paper(cast,Color.white);
        camera.SetTextureScale("_BaseMap",new Vector2(.5f,.4f));
        camera.SetTextureOffset("_BaseMap",new Vector2(.5f,.06f));
        Sheet(f.placeholder.transform,camera,Vector3.zero,h*.52f,h*.42f);
        foreach (int side in new[]{-1,1})
            Cut(t,Pink,side*w*.45f,h*.5f,-.03f,.37f,.105f,.02f,-side*25);
        f.glow = Node(t,"Glow",0,0,-.48f).gameObject.AddComponent<Light>();
        f.glow.color = new Color(1,.19f,.54f);
        f.glow.range = 2;
        f.glow.intensity = 3;
        f.glow.enabled = false;
        float y = h/2+.29f;
        Cut(t,Plum,0,y,0,1.51f,.3f,.07f);
        f.plaque = Node(t,"Caption",0,y,-.046f).gameObject.AddComponent<TextMesh>();
        f.plaque.anchor = TextAnchor.MiddleCenter;
        f.plaque.characterSize = .03f;
        f.plaque.fontSize = 64;
        f.plaque.text = x<0 ? "01   紙蝶" : x>0 ? "02   紙貓" : "03   大合照";
        if(font)
        {
            f.plaque.font = font;
            f.plaque.GetComponent<Renderer>().sharedMaterial = lettering;
        }
        return f;
    }

    GalleryPropInteractable Machine(GalleryPropKind kind, PhotoSubject subject, string prompt,
        float x,float z,float h,float duration)
    {
        var t = Node(transform,kind.ToString(),x,0,z);
        var p = t.gameObject.AddComponent<GalleryPropInteractable>();
        p.kind = kind;
        p.prompt = prompt;
        p.subject = subject;
        p.duration = duration;
        Hitbox(t,.89f,h,.68f,h/2);
        Cut(t,Ink,0,.08f,0,.88f,.16f,.68f);
        Cut(t,Plum,0,.27f,0,.77f,.34f,.54f);
        Cut(t,Gold,0,.44f,0,.83f,.05f,.61f);
        p.indicator = Cut(t,Mint,0,.28f,-.28f,.52f,.095f,.03f);
        return p;
    }

    void Machines(DesignGalleryManager g)
    {
        var fan = g.fan = Machine(GalleryPropKind.Fan,g.butterfly,"啟動電風扇",4.1f,1.4f,1.45f,6);
        Cut(fan.transform,Plum,0,.73f,0,.19f,.59f,.19f);
        Cut(fan.transform,Gold,0,1,0,.95f,.95f,.19f,0,true);
        Cut(fan.transform,Ink,0,1,-.1f,.85f,.85f,.07f,0,true);
        fan.mover = Node(fan.transform,"Rotor",0,1,-.17f);
        for(int i=0;i<4;i++)
        {
            var blade = Node(fan.mover,"Vane",0,0,0);
            blade.localRotation = Quaternion.Euler(0,0,i*90);
            Cut(blade,Mint,0,.22f,0,.19f,.35f,.04f,25,true);
        }
        Cut(fan.mover,Cream,0,0,-.06f,.22f,.22f,.11f,0,true);

        var lamp = g.spotlight = Machine(GalleryPropKind.Spotlight,g.cat,"轉動聚光燈",-4.2f,.2f,1.55f,1);
        Cut(lamp.transform,Plum,0,.84f,0,.18f,.8f,.18f);
        var head = lamp.mover = Node(lamp.transform,"Lamp",0,1.24f,0);
        head.LookAt(g.cat.transform);
        Cut(head,Ink,0,0,0,.58f,.58f,.64f,0,true);
        Cut(head,Gold,0,0,.34f,.71f,.71f,.09f,0,true);
        Cut(head,Cream,0,0,.4f,.59f,.59f,.05f,0,true);
        lamp.beam = Node(head,"Beam",0,0,.45f).gameObject.AddComponent<Light>();
        lamp.beam.type = LightType.Spot;
        lamp.beam.range = 8;
        lamp.beam.spotAngle = 54;
        lamp.beam.intensity = 12;
        lamp.beam.enabled = false;

        var launcher = g.yarnLauncher = Machine(GalleryPropKind.YarnLauncher,g.cat,"發射毛球",1.6f,-.8f,.7f,2.5f);
        launcher.windup = .8f;
        launcher.requires = lamp;
        launcher.yarn = Node(launcher.transform,"Yarn",0,.58f,0);
        Cut(launcher.yarn,Pink,0,0,0,.26f,.26f,.22f,0,true);
        for(int i=-1;i<=1;i++) Cut(launcher.yarn,Cream,0,.05f*i,-.114f,.17f,.012f,.01f,-32);

        var desk = g.console = Machine(GalleryPropKind.MasterConsole,g.paperMan,"啟動畫廊大秀",-3.6f,-1.4f,.89f,12);
        Cut(desk.transform,Plum,0,.56f,0,.78f,.2f,.56f);
        Cut(desk.transform,Lilac,0,.66f,0,.9f,.08f,.65f);
        desk.mover = Node(desk.transform,"Button",0,.76f,0);
        Cut(desk.mover,Pink,0,0,0,.37f,.16f,.32f);
        Cut(desk.mover,Cream,0,0,-.17f,.09f,.09f,.02f,45);
    }
}
