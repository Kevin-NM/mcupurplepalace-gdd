using System.Collections.Generic;
using UnityEngine;

public sealed partial class CampusArchitecture
{
    // 遊戲尺度。球場與三座入口各自留平，坡段不穿過傳送點。
    static readonly float[] Breaks = {22.6f,27,35,37.8f,49,52};
    internal static float Grade(float z) =>
        1.1f*Mathf.InverseLerp(Breaks[0],Breaks[1],z) +
        .7f*Mathf.InverseLerp(Breaks[2],Breaks[3],z) +
        .75f*Mathf.InverseLerp(Breaks[4],Breaks[5],z);

    void Hillside()
    {
        var ground=GameObject.Find("Outdoor");
        var bounds=ground.GetComponent<BoxCollider>().bounds;
        var points=new List<Vector3>();
        var indices=new List<int>();
        foreach(float z in Breaks) Row(z);
        Row(bounds.max.z);
        void Row(float z)
        {
            int n=points.Count;
            points.Add(new Vector3(bounds.min.x,Grade(z),z));
            points.Add(new Vector3(bounds.max.x,Grade(z),z));
            if(n>0) indices.AddRange(new[]{n-2,n,n+1,n-2,n+1,n-1});
        }
        var mesh=new Mesh {name="Campus hillside",vertices=points.ToArray(),triangles=indices.ToArray()};
        mesh.uv=points.ConvertAll(p=>new Vector2(p.x/8,p.z/8)).ToArray();
        mesh.RecalculateNormals();
        meshes.Add(mesh);
        var slope=new GameObject("Campus hillside");
        slope.transform.SetParent(campus,false);
        slope.AddComponent<MeshFilter>().sharedMesh=mesh;
        slope.AddComponent<MeshRenderer>().sharedMaterial=ground.GetComponent<MeshRenderer>().sharedMaterial;
        slope.AddComponent<MeshCollider>().sharedMesh=mesh;
    }

    readonly List<Mesh> paving = new();

    // 在坡度轉折處切開每塊鋪面，避免長直路、斜向標線穿進地面。
    void Pave(Color color,float x,float z,float width,float depth,float lift)
    {
        float w=width*.5f,d=depth*.5f;
        var polygon=new List<Vector3>{Point(x-w,0,z-d),Point(x-w,0,z+d),
            Point(x+w,0,z+d),Point(x+w,0,z-d)};
        var vertices=new List<Vector3>();
        var triangles=new List<int>();
        foreach(float cut in Breaks)
        {
            if(polygon.Count==0) break;
            var lower=new List<Vector3>();
            var upper=new List<Vector3>();
            var prev=polygon[polygon.Count-1];
            foreach(var p in polygon)
            {
                if((p.z-cut)*(prev.z-cut)<0)
                {
                    var hit=Vector3.Lerp(prev,p,(cut-prev.z)/(p.z-prev.z));
                    lower.Add(hit);
                    upper.Add(hit);
                }
                if(p.z<=cut) lower.Add(p);
                if(p.z>=cut) upper.Add(p);
                prev=p;
            }
            Append(lower);
            polygon=upper;
        }
        Append(polygon);
        void Append(List<Vector3> ring)
        {
            if(ring.Count<3) return;
            int start=vertices.Count;
            foreach(var p in ring) vertices.Add(new Vector3(p.x,Grade(p.z)+lift,p.z));
            for(int i=2;i<ring.Count;i++) triangles.AddRange(new[]{start,start+i-1,start+i});
        }
        var mesh=new Mesh {vertices=vertices.ToArray(),triangles=triangles.ToArray()};
        mesh.RecalculateNormals();
        paving.Add(mesh);
        if(!batches.TryGetValue(color,out var parts)) batches[color]=parts=new();
        parts.Add(new CombineInstance {mesh=mesh,transform=Matrix4x4.identity});
    }

    void Garden()
    {
        // 明園鯉魚池，中央棧橋銜接原本的橫向步道。
        Frame(-7.5f,40.7f);
        offset.y=Grade(40);
        Color water=new Color32(53,144,153,255), wood=new Color32(148,88,60,255);
        Box(water,0,.04f,0,8.4f,.075f,3.4f);
        for(int s=-1;s<=1;s+=2)
        {
            Box(stone,s*4.2f,.11f,0,.16f,.22f,3.55f,true);
            Box(stone,s*2.6f,.11f,-1.7f,3.25f,.22f,.16f,true);
            Box(cream,s*3,1.6f,1.4f,.36f,3.2f,.4f,true);
            for(int i=0;i<6;i++)
            {
                float z=i*.61f-1.5f;
                Box(wood,s*.96f,.48f,z,.1f,.94f,.1f,true);
                Box(gold,s*.96f,.99f,z,.14f,.08f,.14f);
                float x=s*(1.38f+(i*7%5)*.51f);
                Box(cream,x,.091f,z,.53f,.012f,.035f);
                Box(i%2==0?gold:brick,x,.11f,z+.13f,.32f,.05f,.115f);
                Box(cream,x+.17f,.11f,z+.13f,.09f,.045f,.15f);
            }
            Box(wood,s*.96f,.86f,0,.11f,.1f,3.25f);
            Box(wood,s*.96f,.53f,0,.06f,.06f,3.17f);
        }
        Box(wood,0,.055f,0,1.86f,.11f,3.6f,true);
        for(int i=0;i<22;i++) Box(i%2==0?brick:stone,0,.119f,i*.16f-1.68f,1.89f,.02f,.15f);
        Box(navy,0,3.24f,1.3f,7,.16f,1.26f);
        Box(gold,0,3.35f,1.3f,7.2f,.09f,1.4f);
        Label("明　園",cream,0,2.89f,.69f,2,.4f);
        Box(green,0,2.88f,.79f,2.28f,.58f,.1f);
        Frame();
        offset.y=Grade(39);
        Bench(-12.55f,39.6f);
        Bench(-2.45f,39.6f);
    }

    void Facade(string title,float width,float f,float height,int floors)
    {
        if(title.StartsWith("Q "))
        {
            for(int s=-1;s<=1;s+=2)
            {
                Box(cream,s*2.46f,height/2,f-.2f,.35f,height,.45f);
                Box(navy,s*1.65f,4.36f,f-.16f,1.18f,4.18f,.22f);
                for(int i=0;i<4;i++)
                    Box(glass,s*1.65f,2.85f+i,f-.3f,1.04f,.93f,.08f);
            }
            Box(cream,0,5.05f,f-.41f,4.76f,.87f,.15f);
            Box(navy,0,5.05f,f-.52f,4.6f,.76f,.1f);
        }
        else if(title.StartsWith("R "))
        {
            for(int i=-4;i<=4;i++)
            {
                float y=height+.94f-.046f*i*i;
                Box(green,i,y,0,1.02f,.26f,7.53f);
                Box(cream,i,y,f-.32f,1.04f,.26f,.16f);
                Box(navy,i,(height+y)/2,0,1,y-height,7);
            }
        }
        else if(title.Contains("宿舍"))
        {
            for(int k=1;k<floors;k++)
            {
                float y=k*1.68f;
                Box(cream,0,y,f-.4f,width,.15f,.95f);
                Box(green,0,y+.48f,f-.81f,width,.065f,.08f);
                for(int i=0;i<width;i++)
                {
                    float x=i-width*.5f+.5f;
                    Box(navy,x,y+.24f,f-.8f,.05f,.48f,.06f);
                    if(i%3==k%3) Box(i%2==0?gold:brick,x+.23f,y+.29f,f-.86f,.37f,.46f,.055f);
                }
            }
        }
        else
        {
            for(int j=0;j<5;j++)
            {
                if(j==2) continue;
                float x=(j-2)*width*.23f;
                Box(cream,x,height/2,f-.14f,.19f,height,.35f);
                Box(green,x,height/2,f-.34f,.12f,height,.08f);
            }
            Box(navy,0,3.23f,f-.5f,width,.14f,1.12f);
            Box(gold,0,3.32f,f-.5f,width,.05f,1.13f);
        }
    }

    void Streetscape(WeatherDemo palette)
    {
        Frame();
        // 球場邊立網與木棧道，通往北端的斑馬線。
        for(int s=-1;s<=1;s+=2)
        {
            float x=-8+s*4.81f;
            for(int i=0;i<=8;i++)
                Box(green,x,1.14f,6+i*2,.064f,2.28f,.064f,true);
            for(int i=0;i<=6;i++)
                Box(green,x,.24f+i*.33f,14,.034f,.027f,16);
            for(int i=0;i<53;i++)
                Box(green,x,.98f,6.16f+i*.30f,.018f,1.9f,.018f);
        }
        for(int i=0;i<64;i++)
            Box(i%3==0?brick:stone,-1.66f,.018f,6.2f+i*.25f,1.47f,.035f,.235f);
        for(int i=0;i<8;i++)
        {
            Pave(cream,1.53f+i*.45f,24,.24f,1.87f,.024f);
            Pave(cream,-17.2f+i*.45f,24,.24f,1.87f,.024f);
        }
        for(int i=0;i<3;i++)
        {
            Frame(-.45f+i*.56f,10+i*5,90);
            Bench(0,0);
        }

        // 林蔭道與燈柱交錯，保留校門、轉角和宮殿正面的視線。
        foreach(var p in new Vector2[]{new(4.45f,12),new(5.25f,18),new(.92f,25),
            new(1.62f,29),new(-1.9f,39),new(-2.35f,46),new(-8,49.6f),
            new(-12.6f,47.5f),new(-12.6f,36),new(-12.8f,28),new(-18.55f,20),
            new(-14.15f,12),new(-14.6f,5)})
        {
            Frame(p.x,p.y);
            offset.y=Grade(p.y);
            Box(navy,0,1.52f,0,.085f,3.04f,.085f,true);
            Box(green,0,.28f,0,.21f,.56f,.21f);
            Box(gold,0,2.92f,0,.43f,.08f,.43f);
            Box(cream,0,3.17f,0,.32f,.47f,.32f);
            Box(navy,0,3.46f,0,.54f,.12f,.54f);
            Box(gold,0,3.59f,0,.16f,.16f,.16f);
        }
        Frame();
        for(int i=0;i<5;i++)
        {
            Tree(palette,"tree_oak",7.3f,5+i*3.4f,4.4f+i%2,green);
            Tree(palette,"tree_default",-25,32+i*4.5f,5.7f,new Color32(109,154,74,255));
            Tree(palette,"tree_oak",11,34+i*4.4f,5+i%2,green);
        }
        // 宿舍方向候車亭，雙色遮雨棚、路線牌與候車椅。
        Frame(-18.65f,14,-90);
        Box(navy,0,2.68f,0,4.6f,.12f,1.46f);
        Box(green,0,2.79f,0,4.72f,.13f,1.51f);
        Box(gold,0,2.64f,-.75f,4.69f,.08f,.08f);
        for(int s=-1;s<=1;s+=2)
        {
            Box(navy,s*2,1.32f,.2f,.11f,2.64f,.11f,true);
            Box(glass,s*.99f,1.55f,.43f,1.92f,1.84f,.07f);
        }
        Box(navy,0,2.24f,-.66f,2.61f,.58f,.09f);
        Label("學生宿舍　候車亭",cream,0,2.24f,-.72f,2.42f,.33f);
        Bench(.32f,-.15f);
        Box(cream,-1.43f,1.38f,.35f,.78f,1.19f,.08f);
        for(int i=0;i<5;i++) Box(i==0?red:green,-1.43f,1.78f-i*.19f,.28f,.57f,.064f,.06f);
        Frame();
    }

    void SideWindows(float x,float z,int floors)
    {
        // Floor 預製件每層高 1.4，側牆在局部 x = ±3。
        for(int side=-1;side<=1;side+=2)
        {
            float edge=x+side*3;
            for(int floor=0;floor<floors;floor++)
            {
                float y=floor*1.4f+.77f;
                Box(cream,edge,y+.56f,z,.24f,.09f,4.18f);
                for(int i=-1;i<=1;i++)
                {
                    float bay=z+i*1.19f;
                    Box(navy,edge,y,bay,.15f,.92f,.99f);
                    Box(glass,edge+side*.09f,y,bay,.07f,.79f,.83f);
                    Box(cream,edge+side*.14f,y+.18f,bay,.04f,.05f,.87f);
                }
            }
            Box(brick,edge,floors*.7f,z+1.88f,.24f,floors*1.4f,.25f);
        }
    }

    void DesignGallery()
    {
        // 展廊的紙雕作品、欄杆與階梯式屋頂露台。
        for(int s=-1;s<=1;s+=2)
        {
            float x=s*3.89f;
            Box(brick,x,2.65f,15.8f,2.32f,5.3f,4,true);
            Box(cream,x,5.32f,15.8f,2.55f,.16f,4.28f);
            Box(navy,x,5.99f,13.72f,2.4f,.08f,.08f);
            for(int i=-2;i<=2;i++) Box(navy,x+i*.56f,5.68f,13.72f,.06f,.64f,.06f);
            Box(green,x,4.27f,13.72f,2,1.27f,.15f);
            Box(cream,x,3.55f,13.36f,2.57f,.14f,1.03f);
            Box(red,x,3.7f,12.86f,2.62f,.19f,.1f);
            Box(navy,x,1.72f,13.64f,1.88f,2.66f,.16f);
            Box(cream,x,1.72f,13.51f,1.68f,2.46f,.13f);
            Box(s<0?glass:brick,x,1.81f,13.38f,1.03f,1.03f,.17f,roll:s*32);
            Box(gold,x+.16f,1.66f,13.25f,.55f,.55f,.15f,roll:45);
            Label(s<0?"建 築":"視 傳",navy,x,.84f,13.38f,1.37f,.31f);
        }
    }
}
