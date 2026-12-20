using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Main 校園的世界座標。裝飾按紙色合併，只有可接觸的結構保留碰撞。
public sealed partial class CampusArchitecture : MonoBehaviour
{
    readonly Dictionary<Color, List<CombineInstance>> batches = new();
    readonly List<Mesh> meshes = new();
    readonly Color cream = new Color32(255,232,189,255), gold = new Color32(244,172,64,255),
        red = new Color32(151,51,50,255), brick = new Color32(194,95,66,255),
        navy = new Color32(32,54,76,255), glass = new Color32(97,157,173,255),
        stone = new Color32(207,177,149,255), green = new Color32(40,119,112,255);
    Mesh cube;
    Vector3 offset;
    Quaternion heading = Quaternion.identity;
    Vector3 Point(float x,float y,float z) => offset + heading * new Vector3(x,y,z);

    void Frame(float x=0,float z=0,float yaw=0)
    {
        offset = new Vector3(x,0,z);
        heading = Quaternion.Euler(0,yaw,0);
    }
    TMP_FontAsset font;
    Transform campus;

    public void Build(WeatherDemo palette, TMP_FontAsset typeface)
    {
        font = typeface;
        campus = new GameObject("MCU Campus").transform;
        var sample = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube = sample.GetComponent<MeshFilter>().sharedMesh;
        sample.SetActive(false);
        Destroy(sample);
        Plaza(palette);
        Entrance();
        CampusLoop(palette);
        Streetscape(palette);
        Greenery(palette);
        campus.gameObject.AddComponent<CampusDaylight>();
        campus.gameObject.AddComponent<CampusLife>().Build(palette.rainMaterial,cube);
        foreach (var entry in batches)
        {
            var mesh = new Mesh { name = "Campus paper" };
            if (entry.Value.Count * cube.vertexCount > 60000)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.CombineMeshes(entry.Value.ToArray());
            meshes.Add(mesh);
            var part = new GameObject("Paper");
            part.transform.SetParent(campus, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            palette.Tint(part.AddComponent<MeshRenderer>(), entry.Key);
        }
        batches.Clear();
        foreach(var patch in paving) Destroy(patch);
        paving.Clear();
    }

    void Box(Color color, float x,float y,float z, float w,float h,float d,
        bool solid = false, float slope = 0, float roll = 0)
    {
        var center = Point(x,y,z);
        var size = new Vector3(w,h,d);
        var rotation = heading * Quaternion.Euler(slope,0,roll);
        if (!batches.TryGetValue(color, out var parts)) batches[color] = parts = new();
        parts.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(center,rotation,size) });
        if (!solid) return;
        var wall = new GameObject("Structure");
        wall.transform.SetParent(campus,false);
        wall.transform.SetPositionAndRotation(center,rotation);
        wall.AddComponent<BoxCollider>().size = size;
    }

    void Label(string text, Color ink, float x,float y,float z,float width,float height)
    {
        var canvas = new GameObject(text, typeof(RectTransform)).AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.transform.SetParent(campus,false);
        canvas.transform.SetPositionAndRotation(Point(x,y,z),heading);
        canvas.transform.localScale = Vector3.one*.003f;
        var label = new GameObject("Lettering",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(canvas.transform,false);
        label.rectTransform.sizeDelta = new Vector2(width,height)/.003f;
        if (font) label.font = font;
        label.alignment = TextAlignmentOptions.Center;
        label.color = ink;
        label.enableAutoSizing = true;
        label.fontSizeMax = 260;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.text = text;
    }

    void Plaza(WeatherDemo palette)
    {
        // 同心紙層與地面共用碰撞，保留中央直行及左右分流。
        var sample = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        var disk = sample.GetComponent<MeshFilter>().sharedMesh;
        sample.SetActive(false);
        Destroy(sample);
        void Layer(Color color, float diameter, float top)
        {
            if (!batches.TryGetValue(color, out var parts)) batches[color] = parts = new();
            parts.Add(new CombineInstance {
                mesh = disk,
                transform = Matrix4x4.TRS(new Vector3(0,top-.04f,5), Quaternion.identity,
                    new Vector3(diameter,.04f,diameter))
            });
        }


        Box(stone,0,-.03f,3,4,.072f,6);

        Layer(brick,9,.016f);
        Layer(cream,8.6f,.021f);
        Layer(stone,8.25f,.026f);
        Layer(gold,5,.031f);
        Layer(green,4.65f,.036f);
        Layer(cream,3.9f,.041f);
        Layer(red,3.65f,.046f);
        for(int i=0;i<8;i++)
        {
            var turn = Quaternion.Euler(0,45*i,0);
            var center = new Vector3(0,.012f,5) + turn * Vector3.forward * .86f;
            batches[cream].Add(new CombineInstance {
                mesh = disk,
                transform = Matrix4x4.TRS(center,turn,new Vector3(.51f,.04f,1.14f))
            });
        }
        Layer(gold,.79f,.058f);
        GateClock(disk);
        for(int s=-1;s<=1;s+=2)
        {
            Tree(palette,"tree_oak",s*5.7f,-3.6f,4.8f,green);
            Tree(palette,"tree_default",s*3.65f,2.05f,3.5f,new Color32(154,186,89,255));

            Tree(palette,"tree_default",s*10,-1,5.6f,new Color32(228,137,77,255));
        }
        PalaceFronts();
    }

    void PalaceFronts()
    {
        // 外框與感染牆面分開合批，淨化前後都保留棟別與入口輪廓。
        void Plaque(float x,float z,string name,Color accent)
        {
            Box(cream,x,4.2f,z,3.66f,.82f,.1f);
            Box(navy,x,4.2f,z-.08f,3.55f,.71f,.1f);
            Box(accent,x,3.85f,z-.15f,3.55f,.075f,.08f);
            Label(name,cream,x,4.2f,z-.15f,3.27f,.48f);
        }
        // 將立面草圖座標轉到各棟入口，與場景內傳送門同向。
        void Align(string name, float x, float z)
        {
            var hall = GameObject.Find(name).transform;
            heading = hall.rotation;
            offset = hall.position - heading * new Vector3(x,0,z);
        }
        Align("BLD_Info",-8,13);
        SideWindows(-8,13,4);
        Plaque(-8,9.96f,"S   資訊大樓",glass);
        // S 棟資訊走廊：連續遮陽肋板與沿立柱轉折的電路。
        Box(navy,-8,5.78f,10.62f,5.85f,.25f,1.12f);
        Box(cream,-8,5.96f,10.62f,6,.12f,1.2f);
        for(int i=-5;i<=5;i++)
        {
            float x=-8+i*.51f;
            Box(green,x,5.15f,10.6f,.115f,1,.58f);
            Box(cream,x,5.15f,10.29f,.12f,1,.05f);
        }
        for(int side=-1;side<=1;side+=2)
        {
            float x=-8+side*2.46f;
            Box(navy,x,2.85f,10.5f,.58f,5.7f,.51f);
            for(int i=-1;i<=1;i++)
            {
                float pin=x+i*.16f;
                float h=2.9f+i*side*.57f;
                Box(glass,pin,h/2,10.21f,.046f,h,.05f);
                Box(cream,pin,h,10.19f,.12f,.12f,.06f);
            }
        }

        Align("BLD_Design",0,16);
        DesignGallery();
        Plaque(0,12.96f,"M   設計大樓",gold);
        // M 棟：雙層山折、谷折在正面拼成 M，切邊用淺色卡紙。
        for(int i=0;i<4;i++)
        {
            float x=(i-1.5f)*1.58f;
            float angle=i%2==0?30:-30;
            Box(i%2==0?brick:red,x,8.68f,14.12f,1.85f,.34f,2.5f,roll:angle);
            Box(cream,x,8.68f,12.82f,1.87f,.36f,.12f,roll:angle);
            Box(gold,x,8.68f,12.74f,1.81f,.17f,.06f,roll:angle);
        }
        for(int side=-1;side<=1;side+=2)
        {
            float x=side*2.59f;
            Box(cream,x,5.55f,13.56f,.51f,5.42f,.48f);
            for(int i=0;i<5;i++)
            {
                Color swatch=i switch {0=>red,1=>brick,2=>gold,3=>green,_=>glass};
                Box(swatch,x,3.52f+i,13.26f,.4f,.86f,.15f,roll:side*10);
            }
        }

        Align("BLD_Dining",8,13);
        SideWindows(8,13,3);
        Plaque(8,9.96f,"U   第二餐廳",brick);
        // U 棟：兩側窗口的摺邊遮棚與屋頂蒸氣碗。
        for(int side=-1;side<=1;side+=2)
            for(int i=0;i<5;i++)
            {
                float x=8+side*(1.24f+i*.41f);
                Color stripe=i%2==0?brick:cream;
                Box(stripe,x,3.1f,10.27f,.408f,.12f,1.58f,slope:-18);
                Box(stripe,x,2.74f,9.53f,.408f,.27f,.12f);
                Box(gold,x,2.59f,9.53f,.41f,.045f,.14f);
            }
        Box(red,8,4.92f,10.51f,6.32f,.32f,1.17f);
        Box(cream,8,5.11f,10.51f,6.45f,.1f,1.25f);
        for(int i=0;i<5;i++)
            Box(i==3?brick:cream,8,5.24f+i*.14f,10.22f,.91f+i*.36f,.145f,.24f);
        for(int i=-1;i<=1;i++)
        {
            float x=8+i*.46f;
            Box(gold,x,6.19f,10.22f,.11f,.43f,.15f,roll:-24);
            Box(cream,x,6.55f,10.22f,.11f,.43f,.15f,roll:24);
        }
        Frame();
    }

    void Tree(WeatherDemo palette,string model,float x,float z,float height,Color foliage)
    {
        // Kenney Nature Kit，樹冠和樹幹共用原點，壓薄深度做出紙雕輪廓。
        var tree = new GameObject(model).transform;
        tree.SetParent(campus,false);
        tree.position = new Vector3(x,Grade(z),z);
        var leaves = Part("Leaves",foliage);
        Part("Bark",navy);
        float scale = height / (leaves.bounds.max.y-tree.position.y);
        tree.localScale = new Vector3(scale,scale,scale*.42f);
        var trunk = tree.gameObject.AddComponent<BoxCollider>();
        trunk.center = Vector3.up * (.8f/scale);
        trunk.size = new Vector3(.36f,1.6f,.84f)/scale;

        Renderer Part(string suffix,Color color)
        {
            var prefab = Resources.Load<GameObject>("Taoyuan/"+model+suffix);
            var part = Instantiate(prefab,tree,false).GetComponentInChildren<MeshRenderer>();
            palette.Tint(part,color);
            return part;
        }
    }

    void Entrance()
    {
        for (int row=0; row<10; row++)
            for (int col=-3; col<=3; col++)
                Box((row+col)%2==0 ? stone : cream,col*.91f,.002f,-.52f-row*.91f,.9f,.008f,.9f);
        // 龜山校門的黑石校名牆，兩端用逐層退縮的紅磚收邊。
        Color ink = new Color32(33,38,45,255);
        Color brass = new Color32(255,213,114,255);
        Box(brick,-4.42f,1,0,4.52f,2,.74f,true);
        Box(ink,-4.42f,1.33f,-.4f,4.46f,1.52f,.16f);
        Box(stone,-4.42f,2.11f,-.02f,4.6f,.08f,.98f);
        Label("銘 傳 大 學",brass,-4.42f,1.56f,-.49f,4.05f,.74f);
        Label("MING CHUAN UNIVERSITY",brass,-4.42f,.94f,-.49f,3.98f,.32f);
        for(int s=-1;s<=1;s+=2)
        {
            float x=-4.42f+s*2.38f;
            for(int i=0;i<13;i++)
                Box(i%3==0?red:brick,x,.09f+i*.18f,0,.43f,.17f,1.06f);
            Box(stone,x,2.36f,0,.55f,.09f,1.15f);
        }
        for(int i=0;i<14;i++)
            Box(i%3==0?green:new Color32(92,151,82,255),-6.72f+i*.35f,.28f,-.72f,.36f,.52f,.51f);

        // 警衛亭的磚裙、轉角玻璃和雙層簷口。
        Box(brick,3.73f,.56f,0,2.42f,1.12f,2,true);
        Box(navy,3.73f,1.85f,0,2.36f,1.46f,1.93f,true);
        for(int i=-1;i<=1;i++)
        {
            Box(glass,3.73f+i*.77f,1.85f,-.98f,.7f,1.28f,.06f);
            Box(glass,2.54f,1.85f,i*.61f,.05f,1.28f,.54f);
        }
        Box(cream,3.73f,1.13f,0,2.58f,.09f,2.16f);
        Box(cream,3.73f,2.6f,0,2.94f,.12f,2.53f);
        Box(red,3.73f,2.77f,0,3.05f,.23f,2.66f);
        Box(navy,3.73f,2.91f,0,3.08f,.07f,2.7f);
        Box(brick,3.73f,3.12f,0,.7f,.42f,.55f);
        Label("桃 園 校 區",cream,3.73f,.86f,-1.02f,2.18f,.35f);
        for(int i=-3;i<=3;i++)
            Box(cream,i*.51f,.012f,-3.6f,.29f,.01f,1.8f);
    }

    void GateClock(Mesh disk)
    {
        Vector3 center = new Vector3(3.73f,3.64f,-.36f);
        if (!batches.ContainsKey(navy)) batches[navy] = new();
        void Face(Color color,float diameter,float depth)
        {
            batches[color].Add(new CombineInstance {
                mesh=disk, transform=Matrix4x4.TRS(center+Vector3.back*depth,
                    Quaternion.Euler(90,0,0),new Vector3(diameter,.06f,diameter))
            });
        }
        void Mark(float angle,float radius,float length,float width,float depth)
        {
            var rotation=Quaternion.Euler(0,0,-angle);
            var position=center+rotation*Vector3.up*radius+Vector3.back*depth;
            batches[navy].Add(new CombineInstance {
                mesh=cube,transform=Matrix4x4.TRS(position,rotation,new Vector3(width,length,.024f))
            });
        }
        Face(navy,1.54f,0);
        Face(gold,1.43f,.05f);
        Face(cream,1.34f,.08f);
        for(int i=0;i<12;i++) Mark(i*30,.56f,i%3==0?.14f:.07f,.045f,.16f);
        // 3:25，銘傳校慶。
        Mark(102.5f,.15f,.34f,.076f,.18f);
        Mark(150,.22f,.5f,.045f,.21f);
        Face(gold,.13f,.23f);
    }

    // 以校方平面圖及 Foxfire 的 OSM 路網為參考，壓縮教學區間距。
    // 正門在原點，沿右路進入，繞 Q 棟後由左路回到側門。
    internal static readonly Vector2[] Road = {
        new(0,5), new(2,18), new(4,26), new(4,32), new(3,35),
        new(0,40), new(0,46), new(-.7f,49), new(-3,51), new(-6,52),
        new(-10,52), new(-13,51), new(-15,49), new(-15,30), new(-17,8), new(-17,0)
    };
    void CampusLoop(WeatherDemo palette)
    {
        Hillside();
        var road=Road;
        for(int i=1;i<road.Length;i++)
        {
            var d=road[i]-road[i-1];
            var mid=(road[i]+road[i-1])*.5f;
            Frame(mid.x,mid.y,Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg);
            Pave(stone,0,0,4.4f,d.magnitude+1.1f,.01f);
            for(int side=-1;side<=1;side+=2)
                Pave(brick,side*2.14f,0,.18f,d.magnitude+.64f,.014f);
            for(int side=-1;side<=1;side+=2)
                Pave(cream,side*1.86f,0,.12f,d.magnitude+.48f,.02f);
            for(float t=1;t<d.magnitude;t+=2)
                Pave(gold,0,t-d.magnitude*.5f,.09f,.8f,.021f);
        }
        Frame();
        Pave(stone,-8,38,16,2.4f,.007f);
        Pave(stone,-8,24,21,2.4f,.007f);
        Box(stone,-8.5f,-.03f,-3,17,.073f,3);
        Box(stone,-17,-.03f,-1.5f,4.4f,.08f,3);
        SportsField();
        BasketballCourt();
        Border();

        // 外圈宿舍、教學樓和兩翼端點。
        Block(-22,13,-90,11,5,4,"T / O   學生宿舍");
        Block(-21,25,-90,10,4,4,"N   第一宿舍");
        Block(8,24,90,8,4,4,"AA   科技大樓");
        Block(-16,55,0,7,4,5,"CC   資訊網路大樓");
        Block(-5,57,0,14,4,5,"P   觀光語文大樓");
        Block(-5,61,0,12,3,7,"EE   綜合教學大樓");
        Block(11,12,90,10,5,4,"BB   社會科學大樓");
        Block(-6.5f,31,0,9,7,2,"R   體育館");
        Block(-7.5f,45,0,8,5,4,"Q   應兆紀念圖書館",true);
        offset.y=Grade(45);
        for(int side=-1;side<=1;side+=2)
        {
            // 攤開的書頁在兩條路上都能辨識。
            for(int page=0;page<3;page++)
                Box(page==0?navy:cream,-7.5f+side*1.13f,7.28f+page*.17f,43.1f,
                    2.34f,.13f,1.9f,roll:side*(12+page*6));
            Box(gold,-7.5f+side*1.13f,7.45f,42.12f,2.34f,.08f,.06f,roll:side*18);
        }
        Garden();
        Frame();

        // 側門和操場兩端的路標。
        Box(brick,-19.65f,1.18f,.2f,2.1f,2.36f,2,true);
        Box(navy,-19.65f,2.42f,.2f,2.52f,.18f,2.4f);
        Box(glass,-19.65f,1.62f,-.83f,1.85f,1,.08f);
        Label("銘傳大學　側門",cream,-19.65f,.72f,-.83f,1.95f,.36f);
        Guide(3.3f,8,0,"S 資訊大樓　↑","U 第二餐廳　↑");
        Guide(1.1f,35.9f,0,"M 設計大樓　←","Q 圖書館　↑");
        Guide(-12.5f,40,0,"M 設計大樓　←","U 第二餐廳　→");
        Guide(-16.94f,50.15f,180,"M 設計大樓　→","側門　↑");
        Guide(-2.6f,48,180,"U 第二餐廳　←","S 資訊大樓　↑");
        for(int i=0;i<4;i++)
        {
            Tree(palette,"tree_default",-2.9f,7+i*5,3.5f,green);
            Tree(palette,"tree_oak",-13,6+i*5,4.1f,i%2==0?green:brick);
        }

    }

    void Bench(float x,float z)
    {
        Box(red,x,.45f,z,1.72f,.13f,.56f,true);
        Box(brick,x,.79f,z+.24f,1.72f,.4f,.1f,true);
        for(int j=-1;j<=1;j+=2) Box(navy,x+j*.62f,.2f,z,.11f,.4f,.49f);
    }

    void Guide(float x,float z,float yaw,string first,string second)
    {
        Frame(x,z,yaw);
        offset.y=Grade(z);
        Box(navy,0,1.24f,0,.09f,2.48f,.09f,true);
        Box(gold,0,2.47f,0,2.32f,.08f,.14f);
        Box(green,0,1.96f,0,2.26f,.98f,.1f);
        Label(first,cream,0,2.18f,-.06f,2.12f,.34f);
        Label(second,cream,0,1.73f,-.06f,2.12f,.34f);
        Frame(x,z,yaw+180);
        offset.y=Grade(z);
        Label("銘傳大學",cream,0,2.18f,-.06f,2.12f,.34f);
        Label("桃 園 校 區",cream,0,1.73f,-.06f,2.12f,.28f);
        Frame();
    }

    void Border()
    {
        // 植栽矮牆讓玩家在地面邊界前停下。
        for(int i=0;i<4;i++)
        {
            Frame(-6,26,90*i);
            float length=i%2==0?50:76;
            float z=i%2==0?37.6f:24.6f;
            // 外圍牆跟隨各段高度。
            if(i%2==0) offset.y=Grade(Point(0,0,z).z);
            if(i%2!=0)
            {
                float start=-12;
                for(int k=0;k<=Breaks.Length;k++)
                {
                    float end=k<Breaks.Length?Breaks[k]:64;
                    float x=Point(0,0,z).x, mid=(start+end)*.5f;
                    float run=end-start, rise=Grade(end)-Grade(start);
                    float pitch=-Mathf.Atan2(rise,run)*Mathf.Rad2Deg;
                    float span=Mathf.Sqrt(run*run+rise*rise);
                    Frame(x,mid);
                    offset.y=Grade(mid);
                    Box(brick,0,.46f,0,.59f,1.3f,span+.09f,true,pitch);
                    Box(green,0,1.35f,0,.75f,.56f,span+.09f,slope:pitch);
                    start=end;
                    Frame(-6,26,90*i);
                }
                continue;
            }
            Box(brick,0,.55f,z,length,1.1f,.58f,true);
            Box(green,0,1.25f,z,length,.55f,.75f);
            for(int j=0;j<length/3;j++)
                Box(green,j*3-length/2+1.5f,1.65f,z,
                    2.95f,.7f+.35f*(j%3),.74f);
        }
        Frame();
    }

    void BasketballCourt()
    {
        Frame(-21,33.6f);
        offset.y=Grade(33.6f);
        Box(brick,0,0,0,6.4f,.03f,6.8f);
        Box(cream,0,.023f,0,5.8f,.01f,.06f);
        for(int side=-1;side<=1;side+=2)
        {
            Box(cream,side*2.9f,.023f,0,.07f,.01f,6.2f);
            Box(cream,0,.023f,side*3.1f,5.8f,.01f,.07f);
            Box(green,0,.023f,side*2.25f,1.8f,.01f,1.6f);
            Box(navy,0,1.23f,side*3.18f,.09f,2.46f,.09f,true);
            Box(cream,0,2.48f,side*3.1f,1.34f,.83f,.1f);
            Box(red,0,2.32f,side*3,.5f,.29f,.11f);
            Box(gold,0,2.19f,side*2.79f,.45f,.055f,.45f);
        }
        Frame();
    }

    void SportsField()
    {
        Frame(-8,14);
        Box(brick,0,0,0,9.5f,.02f,17);
        for(int side=-1;side<=1;side+=2)
        {
            for(int i=0;i<3;i++)
            {
                Box(cream,side*(4.1f+i*.24f),.013f,0,.043f,.005f,16.8f);
                Box(cream,0,.013f,side*(7.85f+i*.24f),9.3f,.005f,.043f);
            }
            Box(cream,side*3.45f,.032f,0,.07f,.01f,13.8f);
            Box(cream,0,.032f,side*6.9f,7,.01f,.07f);
            Box(cream,0,.032f,side*5.42f,4,.01f,.07f);
            Box(cream,0,1.34f,side*6.9f,2.6f,.09f,.09f);
            for(int j=-1;j<=1;j+=2)
            {
                Box(cream,j*2,.032f,side*6.16f,.07f,.01f,1.5f);
                Box(cream,j*1.26f,.68f,side*6.9f,.09f,1.36f,.09f,true);
            }
        }
        for(int i=0;i<12;i++)
            Box(i%2==0?green:new Color32(69,143,98,255),0,.016f,-6.6f+i*1.2f,7.44f,.016f,1.2f);
        Box(cream,0,.032f,0,7,.01f,.07f);
        for(int i=0;i<24;i++)
        {
            float angle=i*15*Mathf.Deg2Rad;
            Frame(-8+Mathf.Sin(angle)*1.24f,14+Mathf.Cos(angle)*1.24f,i*15);
            Box(cream,0,.032f,0,.34f,.01f,.07f);
        }
        Frame();
    }

    void Block(float x,float z,float yaw,float width,float depth,int floors,string title,bool library=false)
    {
        float height=floors*1.68f;
        Frame(x,z,yaw);
        offset.y=Grade(z);
        float baseDepth=Grade(z)-Grade(z-(yaw==0?depth:width)*.5f);
        Box(brick,0,(height-baseDepth)/2,0,width,height+baseDepth,depth,true);
        Box(red,0,height+.1f,0,width+.45f,.22f,depth+.45f);
        Box(cream,0,height-.07f,0,width+.23f,.1f,depth+.23f);
        for(int face=0;face<4;face++)
        {
            Frame(x,z,yaw+90*face);
            offset.y=Grade(z);
            float w=face%2==0?width:depth;
            float front=-(face%2==0?depth:width)*.5f;
            int bays=Mathf.FloorToInt(w/1.32f);
            for(int floor=0;floor<floors;floor++)
            {
                float y=.86f+floor*1.68f;
                Box(cream,0,y+.66f,front,w,.08f,.26f);
                for(int i=0;i<bays;i++)
                {
                    float bay=(i+.5f)*w/bays-w*.5f;
                    Box(navy,bay,y,front,1.1f,1.04f,.11f);
                    Box(glass,bay,y,front-.07f,.96f,.88f,.06f);
                    Box(cream,bay,y+.19f,front-.115f,.99f,.05f,.04f);
                }
            }
        }
        Frame(x,z,yaw);
        offset.y=Grade(z);
        float f=-depth*.5f;
        Facade(title,width,f,height,floors);
        Box(navy,0,1.18f,f-.16f,2.6f,2.36f,.19f);
        for(int j=-1;j<=1;j+=2) Box(glass,j*.59f,1.06f,f-.28f,1.09f,2,.08f);
        Box(cream,0,2.3f,f-.32f,3.5f,.12f,.62f);
        float signY=library?5.05f:2.77f;
        if(!library) Box(red,0,signY,f-.43f,4.02f,.73f,.18f);
        Label(title,library?gold:cream,0,signY,f-(library ? .61f : .55f),3.87f,.44f);
        Frame();
    }

    void OnDestroy()
    {
        if (campus) Destroy(campus.gameObject);
        foreach(var mesh in meshes) Destroy(mesh);
    }
}
