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
        Terrace();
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
        bool solid = false, float slope = 0)
    {
        var center = new Vector3(x,y,z);
        var size = new Vector3(w,h,d);
        var rotation = Quaternion.Euler(slope,0,0);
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

    void Terrace()
    {
        // 20 度坡面頂點在 z=9.527，y=3.420。平台與斜面齊平。
        Box(stone,0,1.71f,13.765f,5,3.42f,8.48f,true);
        Box(brick,0,1.70f,16.5f,6.5f,3.4f,6,true);
        for (int s=-1;s<=1;s+=2)
        {
            Box(navy,s*3.6f,3.96f,11.6f,.12f,1.08f,4.2f,true);
            Box(gold,s*3.6f,4.52f,11.6f,.18f,.09f,4.22f);
            Box(navy,s*2.39f,2.23f,4.65f,.09f,1.04f,10.1f,true,-20);
            // 外側階梯與中央坡道共用頂部平台。
            for(int i=0;i<20;i++)
            {
                float h=(i+1)*.171f;
                Box(stone,s*3,h/2,.265f+i*.475f,1.16f,h,.475f,true);
                Box(cream,s*3,h,.04f+i*.475f,1.16f,.025f,.06f);
            }
            Box(brick,s*3.04f,1.71f,11.53f,1.1f,3.42f,4.05f,true);
            Box(gold,s*3.6f,2.7f,4.55f,.1f,.1f,10.15f,true,-20);
            for(int i=0;i<=10;i++)
                Box(navy,s*3.6f,.6f+i*.342f,.01f+i*.95f,.065f,1.05f,.065f);
        }
        for(int i=0;i<6;i++) Box(cream,0,3.423f,9.65f+i*.64f,4.6f,.005f,.025f);
    }

    void Entrance()
    {
        for (int row=0; row<6; row++)
            for (int col=-3; col<=3; col++)
                Box((row+col)%2==0 ? stone : cream,col*.91f,.002f,-4.52f-row*.91f,.9f,.008f,.9f);
        Box(red,0,4.68f,0,10.4f,1.28f,.66f);
        Box(navy,0,5.38f,0,11.1f,.19f,1.1f);
        Box(gold,0,4.06f,0,10.5f,.08f,.74f);
        Box(cream,0,5.23f,0,10.72f,.08f,.84f);
        Label("銘　傳　大　學",cream,0,4.82f,-.345f,6.5f,.68f);
        Label("M I N G   C H U A N   U N I V E R S I T Y",cream,0,4.31f,-.345f,6,.26f);
        for(int s=-1;s<=1;s+=2)
        {
            float x=s*4.62f;
            Box(brick,x,2,0,.82f,4,.82f,true);
            Box(cream,x,.32f,0,1.04f,.64f,1.04f,true);
            Box(cream,x,3.92f,0,1.04f,.24f,1.04f);
            Box(navy,x,2.22f,-.44f,.54f,2.75f,.08f);
            Label(s<0?"資\n訊\n學\n院":"學\n生\n餐\n廳",cream,x,2.2f,-.5f,.4f,2.4f);
            Label("◆",gold,s*3.72f,4.66f,-.35f,.5f,.54f);
            for(int i=0;i<8;i++)
                Box(stone,s*2.3f,.008f,-.6f-i*.91f,.12f,.016f,.78f);
        }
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
