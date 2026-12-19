using System.Collections.Generic;
using UnityEngine;

/// 三層紙片疊色，碰撞只留在展品與機關根節點。
public sealed class GalleryBuilder : MonoBehaviour
{
    const int Ink = 0x332149, Plum = 0x75356E, Pink = 0xED3680, Cream = 0xFFF0C9,
        Mint = 0x49DCCF, Gold = 0xFFBC48, Lilac = 0xBA9AFB, Red = 0xF72948;
    readonly Dictionary<int, Material> palette = new();
    Mesh cube, disc, print;
    Font font;

    public static void Build(DesignGalleryManager g) => g.gameObject.AddComponent<GalleryBuilder>().Assemble(g);

    void OnDestroy()
    {
        foreach (var material in palette.Values) Destroy(material);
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
        font = Font.CreateDynamicFontFromOSFont(new[]{"Microsoft JhengHei","PingFang TC","Noto Sans CJK TC"},64);
        Cut(transform,Red,0,.012f,-3.8f,8.6f,.02f,.11f);
        for (int i=-4; i<=4; i++)
            Cut(transform,Cream,i,.024f,-3.8f,.045f,.012f,.22f);

        g.paperMan = Exhibit("沉思的紙人","把紙人移到畫面中央",-2.6f,.85f,2.1f,.87f,1.7f);
        g.cat = Exhibit("聚光燈下的跳躍紙貓","按下毛球彈射器，等牠跳起來再拍",-.52f,.8f,2,.98f,.9f);
        g.butterfly = Exhibit("起飛的紙蝶","紙蝶還在休息，先啟動右側電風扇",2.6f,.95f,2.2f,1.3f,.9f);
        Plinth(0,2,2.2f,.35f);
        Plinth(2.6f,2.2f,1.4f,.5f);
        Portrait(g.paperMan.transform);
        Kitten(g.cat.transform);
        Wings(g.butterfly.transform);
        foreach (var s in new[]{g.paperMan,g.cat,g.butterfly})
            s.boundsRenderers = s.GetComponentsInChildren<Renderer>();

        g.frames = new[]{Frame(-3.1f,2.4f),Frame(3.1f,2.4f),Frame(0,3.2f)};
        Machines(g);
        // A warm paper garland above the prints, clear of the sight lines.
        for (int i = -8; i <= 8; i++)
        {
            float y = 3.55f + .13f * Mathf.Cos(i * .78f);
            Cut(transform,Cream,i*.55f,y,5.29f,.57f,.027f,.02f,-10*Mathf.Sin(i*.78f));
            Cut(transform,i%3 == 0 ? Mint : i%3 == 1 || i%3 == -1 ? Gold : Pink,
                i*.55f,y-.13f,5.27f,.21f,.21f,.035f,45);
        }
    }

    void Plinth(float x,float z,float w,float h)
    {
        var t = Node(transform,"Plinth",x,0,z);
        Hitbox(t,w,h,.94f,h/2);
        Cut(t,Plum,0,h/2,0,w-.08f,h,.91f);
        Cut(t,Gold,0,h-.09f,0,w,.04f,.94f);
        Cut(t,Cream,0,h-.035f,0,w,.07f,.94f);
        for(int i=-2;i<=2;i++) Cut(t,Pink,i*w/6,.13f,-.46f,.1f,.1f,.02f,45);
    }

    void Portrait(Transform t)
    {
        foreach(int side in new[]{-1,1})
        {
            Cut(t,Ink,side*.15f,-.59f,0,.15f,.5f,.19f);
            Cut(t,Plum,side*.18f,-.79f,-.04f,.23f,.12f,.28f);
        }
        Cut(t,Pink,0,-.09f,0,.54f,.69f,.24f);
        Cut(t,Gold,0,.12f,-.13f,.32f,.32f,.04f,45);
        var head = Node(t,"Beret",-.04f,.45f,0);
        t.GetComponent<PhotoSubject>().head = head;
        head.localRotation = Quaternion.Euler(0,0,9);
        Cut(head,Ink,0,.01f,0,.6f,.58f,.22f,0,true);
        Cut(head,Cream,.03f,-.03f,-.08f,.49f,.44f,.15f,0,true);
        Cut(head,Plum,-.04f,.21f,-.08f,.72f,.21f,.19f,0,true);
        Cut(head,Pink,-.1f,.31f,-.08f,.1f,.1f,.1f,45);
        foreach(int side in new[]{-1,1}) Cut(head,Ink,.06f+side*.105f,0,-.17f,.07f,.024f,.02f,side*12);
        foreach(int side in new[]{-1,1}) Cut(head,0xFF926E,.04f+side*.151f,-.069f,-.17f,.091f,.042f,.012f,0,true);
        Cut(head,Plum,.061f,-.092f,-.17f,.047f,.043f,.012f,0,true);
        Cut(t,Plum,0,-.15f,-.19f,.77f,.16f,.12f,-7);
        Cut(t,Plum,.24f,.01f,-.21f,.16f,.4f,.13f,28);
        Cut(t,Cream,.14f,.21f,-.23f,.15f,.16f,.12f,0,true);
    }

    void Kitten(Transform t)
    {
        var cat = t.GetComponent<PhotoSubject>();
        cat.tail = Node(t,"Tail",-.25f,-.36f,.06f);
        Cut(cat.tail,Gold,-.09f,.2f,0,.16f,.48f,.12f,24);
        Cut(cat.tail,Cream,-.19f,.42f,0,.16f,.17f,.12f,0,true);
        Cut(t,Gold,0,-.21f,0,.59f,.47f,.24f,0,true);
        Cut(t,Pink,0,-.13f,-.12f,.54f,.12f,.04f,-8);
        foreach(int side in new[]{-1,1})
        {
            var paw = Cut(t,Cream,side*.19f,-.36f,-.12f,.19f,.18f,.15f,0,true);
            if (side < 0) cat.leftPaw = paw.transform;
            else cat.rightPaw = paw.transform;
            Cut(t,Gold,side*.24f,.26f,0,.26f,.26f,.16f,45);
            Cut(t,Pink,side*.24f,.26f,-.09f,.14f,.14f,.03f,45);
        }
        Cut(t,Gold,0,.11f,-.06f,.77f,.47f,.18f,0,true);
        for(int i=-1;i<=1;i++) Cut(t,0xDE6027,i*.084f,.289f,-.16f,.043f,.08f,.02f,i*18,true);
        Cut(t,Mint,.03f,-.143f,-.17f,.11f,.11f,.03f,45);
        foreach(int side in new[]{-1,1})
        {
            Cut(t,Ink,side*.17f,.13f,-.16f,.085f,.11f,.03f,0,true);
            Cut(t,Cream,side*.17f-.01f,.15f,-.18f,.03f,.03f,.01f,0,true);
            Cut(t,0xFF745C,side*.24f,.052f,-.163f,.101f,.047f,.015f,0,true);
            Cut(t,Cream,side*.058f,.025f,-.17f,.14f,.12f,.05f,0,true);
            for(int i=-1;i<=1;i++) Cut(t,Plum,side*.35f,.037f+i*.045f,-.16f,.2f,.013f,.02f,side*i*14);
        }
        Cut(t,Ink,0,.07f,-.21f,.051f,.051f,.02f,45);
    }

    void Wings(Transform t)
    {
        foreach(int side in new[]{-1,1})
        {
            var wing = Node(t,"Wing",0,0,0);
            var butterfly = t.GetComponent<PhotoSubject>();
            if (side < 0) butterfly.leftWing = wing;
            else butterfly.rightWing = wing;
            wing.localRotation = Quaternion.Euler(0,-side*18,0);
            Cut(wing,Plum,side*.33f,.16f,0,.72f,.42f,.07f,side*31,true);
            Cut(wing,Pink,side*.32f,.16f,-.04f,.61f,.32f,.04f,side*31,true);
            Cut(wing,Cream,side*.43f,.23f,-.07f,.17f,.17f,.02f,45);
            Cut(wing,Lilac,side*.24f,-.18f,.01f,.49f,.39f,.08f,-side*38,true);
            Cut(wing,Mint,side*.26f,-.21f,-.05f,.2f,.2f,.05f,45);
            // Matching reverse-side inlays remain visible while spinning.
            Cut(wing,Mint,side*.32f,.16f,.04f,.61f,.32f,.04f,side*31,true);
            Cut(wing,Cream,side*.43f,.23f,.07f,.17f,.17f,.02f,45);
            Cut(wing,Gold,side*.26f,-.21f,.05f,.2f,.2f,.05f,45);
            Cut(wing,Gold,side*.082f,.28f,0,.03f,.29f,.03f,-side*26);
        }
        Cut(t,Ink,0,0,-.02f,.13f,.61f,.17f,0,true);
    }

    GalleryFrameDisplay Frame(float x,float w)
    {
        var t = Node(transform,"Print",x,1.98f,5.4f);
        float h = w*9/16;
        var f = t.gameObject.AddComponent<GalleryFrameDisplay>();
        Cut(t,Plum,0,0,.065f,w+.21f,h+.21f,.06f);
        Cut(t,Gold,0,0,.03f,w+.14f,h+.14f,.04f);
        // The cube's rear UVs invert a print. A front-facing quad preserves the shot.
        f.photoSurface = Cut(t,Ink,0,0,0,w,h,1);
        f.photoSurface.GetComponent<MeshFilter>().sharedMesh = print;
        f.glow = Node(t,"Glow",0,0,-.48f).gameObject.AddComponent<Light>();
        f.glow.color = new Color(1,.19f,.54f);
        f.glow.range = 2;
        f.glow.intensity = 3;
        f.glow.enabled = false;
        float y = -h/2-.29f;
        Cut(t,Ink,0,y,0,1.51f,.3f,.07f);
        f.plaque = Node(t,"Caption",0,y,-.046f).gameObject.AddComponent<TextMesh>();
        f.plaque.anchor = TextAnchor.MiddleCenter;
        f.plaque.characterSize = .03f;
        f.plaque.fontSize = 64;
        if(font)
        {
            f.plaque.font = font;
            f.plaque.GetComponent<Renderer>().sharedMaterial = font.material;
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
