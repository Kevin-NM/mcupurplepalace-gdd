using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Main 校園的世界座標。裝飾按紙色合併，只有可接觸的結構保留碰撞。
public sealed class CampusArchitecture : MonoBehaviour
{
    readonly Dictionary<Color, List<CombineInstance>> batches = new();
    readonly List<Mesh> meshes = new();
    readonly Color cream = new Color32(255,232,189,255), gold = new Color32(244,172,64,255),
        red = new Color32(151,51,50,255), brick = new Color32(194,95,66,255),
        navy = new Color32(32,54,76,255), glass = new Color32(97,157,173,255),
        stone = new Color32(207,177,149,255), green = new Color32(40,119,112,255);
    Mesh cube;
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
        for (int side = -1; side <= 1; side += 2)
        {
            Wing(side);
            Courtyard(side);
        }
        foreach (var entry in batches)
        {
            var mesh = new Mesh { name = "Campus paper" };
            mesh.CombineMeshes(entry.Value.ToArray());
            meshes.Add(mesh);
            var part = new GameObject("Paper");
            part.transform.SetParent(campus, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            palette.Tint(part.AddComponent<MeshRenderer>(), entry.Key);
        }
        batches.Clear();
    }

    void Box(Color color, float x,float y,float z, float w,float h,float d,
        bool solid = false, float slope = 0, float roll = 0)
    {
        var center = new Vector3(x,y,z);
        var size = new Vector3(w,h,d);
        var rotation = Quaternion.Euler(slope,0,roll);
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
        canvas.transform.position = new Vector3(x,y,z);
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


        Box(stone,0,-.03f,7,4,.072f,14);
        Box(stone,0,-.03f,5,18,.08f,2.6f);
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
            Box(stone,s*8,-.03f,8.6f,2,.076f,5);
            Box(cream,s*1.9f,.009f,11.5f,.09f,.012f,4.8f);
            for(int i=0;i<7;i++)
                Box(cream,s*8,.012f,6.6f+i*.6f,1.9f,.008f,.038f);
            Tree(palette,"tree_oak",s*5.7f,-3.6f,4.8f,green);
            Tree(palette,"tree_default",s*3.65f,2.05f,3.5f,new Color32(154,186,89,255));
            Tree(palette,"tree_oak",s*3.75f,8.55f,4.2f,new Color32(64,151,115,255));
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
        Plaque(-8,9.96f,"S   資訊大樓",glass);
        Plaque(0,12.96f,"M   設計大樓",gold);
        Plaque(8,9.96f,"U   第二餐廳",brick);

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
    }

    void Tree(WeatherDemo palette,string model,float x,float z,float height,Color foliage)
    {
        // Kenney Nature Kit，樹冠和樹幹共用原點，壓薄深度做出紙雕輪廓。
        var tree = new GameObject(model).transform;
        tree.SetParent(campus,false);
        tree.position = new Vector3(x,0,z);
        var leaves = Part("Leaves",foliage);
        Part("Bark",navy);
        float scale = height / leaves.bounds.max.y;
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

    void Wing(int s)
    {
        float x=s*12;
        Box(brick,x,4,18,17,8,3,true);
        for(int floor=0;floor<4;floor++)
        {
            float y=1.12f+floor*2;
            Box(cream,x,y+.84f,16.3f,17,.16f,.7f);
            for(int i=-5;i<=5;i++)
            {
                float bay=x+i*1.48f;
                Box(navy,bay,y,16.45f,1.29f,1.22f,.15f);
                Box(glass,bay,y,16.35f,1.15f,1.06f,.09f);
                Box(cream,bay,y,16.29f,.05f,1.08f,.06f);
                Box(cream,bay,y+.22f,16.29f,1.18f,.05f,.06f);
            }
        }
        Box(red,x,8.2f,18,17.45f,.3f,3.6f);
    }

    void Courtyard(int s)
    {
        float x=s*5.3f;
        for(int i=0;i<3;i++)
        {
            float z=2+i*3;
            Box(navy,x,1.72f,z,.085f,3.44f,.085f,true);
            Box(gold,x,3.42f,z,.94f,.065f,.08f);
            Box(i%2==0?red:green,x,2.5f,z-.08f,.78f,1.74f,.06f);
            Label(i==0?"M\nC\nU":i==1?"社\n團\n季":"迎\n新",cream,x,2.55f,z-.12f,.55f,1.35f);
            Box(gold,x,1.66f,z-.08f,.78f,.07f,.07f);
        }
        for(int i=0;i<2;i++)
        {
            float z=3.4f+i*3;
            Box(red,x,.45f,z,1.85f,.13f,.56f,true);
            Box(brick,x,.79f,z+.24f,1.85f,.4f,.1f,true);
            for(int j=-1;j<=1;j+=2)
                Box(navy,x+j*.68f,.2f,z,.11f,.4f,.49f);
        }
    }

    void OnDestroy()
    {
        if (campus) Destroy(campus.gameObject);
        foreach(var mesh in meshes) Destroy(mesh);
    }
}
