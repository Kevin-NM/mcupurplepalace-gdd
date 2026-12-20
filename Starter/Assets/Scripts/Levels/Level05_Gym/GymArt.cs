using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace MingChuan.Level05_Gym
{
public sealed partial class GymCourseBuilder
{
    // Bake a warm key light and cool shadows into the primitive UVs. This keeps
    // the indoor palette independent of the time of day on the campus.
    readonly List<Mesh> models=new();
    readonly List<Texture2D> prints=new();
    Mesh ball, cushion, block, hoop;
    Texture2D shade;
    static readonly V Key=new V(-.48f,.82f,-.31f).normalized;

    Texture2D Sheet(int w,int h)
    {
        var t=new Texture2D(w,h,TextureFormat.RGBA32,false);
        t.wrapMode=TextureWrapMode.Clamp;
        prints.Add(t);
        return t;
    }

    void PrepareArt()
    {
        shade=Sheet(128,1);
        for(int i=0;i<128;i++)
        {
            float t=i/127f;
            var c=Color.Lerp(new Color(.48f,.49f,.65f),new Color(1,1,.97f),Mathf.SmoothStep(0,1,t));
            shade.SetPixel(i,0,c);
        }
        shade.Apply();
        ball=Surface(1);
        cushion=Surface(.23f);
        hoop=Surface(0);
        var prototype=GameObject.CreatePrimitive(PrimitiveType.Cube);
        block=Instantiate(prototype.GetComponent<MeshFilter>().sharedMesh);
        models.Add(block);
        var normals=block.normals;
        var uv=new Vector2[normals.Length];
        for(int i=0;i<uv.Length;i++) uv[i]=LightUV(normals[i]);
        block.uv=uv;
        Destroy(prototype);
    }

    static Vector2 LightUV(V n)=>new(.53f+.47f*V.Dot(n,Key),.5f);
    static float Curve(float x,float power)=>Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),power);

    Mesh Surface(float power,int segments=24)
    {
        bool torus=power==0;
        int cols=torus?64:segments, rows=torus?12:segments*2/3;
        var vertices=new List<V>();
        var uv=new List<Vector2>();
        var indices=new List<int>();
        for(int j=0;j<=rows;j++)
        {
            float b=torus?2*Mathf.PI*j/rows:Mathf.PI*(j/(float)rows-.5f);
            for(int i=0;i<=cols;i++)
            {
                float a=2*Mathf.PI*i/cols;
                V radial=new(Mathf.Cos(a),0,Mathf.Sin(a));
                V n=radial*Mathf.Cos(b)+V.up*Mathf.Sin(b);
                if(torus)
                {
                    V p=radial+n*.078f;
                    vertices.Add(new(p.x,p.z,p.y));
                    uv.Add(LightUV(new(n.x,n.z,n.y)));
                }
                else
                {
                    vertices.Add(new V(Curve(n.x,power),Curve(n.y,power),Curve(n.z,power))*.5f);
                    float q=2-power;
                    uv.Add(LightUV(new V(Curve(n.x,q),Curve(n.y,q),Curve(n.z,q)).normalized));
                }
                if(i==cols || j==rows) continue;
                int k=j*(cols+1)+i, l=k+cols+1;
                if(torus) indices.AddRange(new[]{k,k+1,l,l,k+1,l+1});
                else indices.AddRange(new[]{k,l,k+1,l,l+1,k+1});
            }
        }
        var mesh=new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0,uv);
        mesh.SetTriangles(indices,0);
        models.Add(mesh);
        return mesh;
    }

    internal Transform Soft(Transform parent,V p,V size,int rgb,bool round=true)
    {
        var item=Box(parent,p,size,rgb);
        item.GetComponent<MeshFilter>().sharedMesh=round?ball:cushion;
        return item;
    }

    void Print(Transform item,Texture2D t)
    {
        var mat=new Material(paper);
        mat.SetTexture("_BaseMap",t);
        mat.SetColor("_BaseColor",Color.white);
        inks.Add(-inks.Count-1,mat);
        item.GetComponent<Renderer>().sharedMaterial=mat;
        var source=GameObject.CreatePrimitive(PrimitiveType.Cube);
        item.GetComponent<MeshFilter>().sharedMesh=source.GetComponent<MeshFilter>().sharedMesh;
        Destroy(source);
    }

    void Mist()
    {
        var t=Sheet(128,512);
        for(int y=0;y<t.height;y++)
            for(int x=0;x<t.width;x++)
            {
                float n=Mathf.PerlinNoise(x*.06f,y*.05f)+.25f*Mathf.PerlinNoise(x*.17f,y*.13f);
                float glow=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,1.05f,n));
                t.SetPixel(x,y,Color.Lerp(new Color32(63,40,119,255),new Color32(187,122,223,255),glow));
            }
        t.Apply();
        Print(Box(fog,new(0,-.14f,50),new(24,.28f,115),0xffffff),t);
    }

    readonly Dictionary<int,List<CombineInstance>> spectators=new();
    Mesh crowdShape;

    void BatchSpectators()
    {
        foreach(var batch in spectators)
        {
            var mesh=new Mesh();
            mesh.CombineMeshes(batch.Value.ToArray());
            models.Add(mesh);
            var t=Group("Stands",V.zero);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Paint(batch.Key);
        }
        spectators.Clear();
    }

    void Stands(int s,int i,float z)
    {
        if(!crowdShape) crowdShape=Surface(1,9);
        int[] shirts={0xf36749,0x60bece,0xf8dd86,0x6794cd,0xfcf5e8,0xf7a166};
        var random=new System.Random(i*173+s+3);
        for(int n=0;n<10;n++)
        {
            int row=random.Next(1,5);
            float x=s*(7+row), h=row*.65f+.34f, seat=z+(n%5)*1.52f;
            if(n>=5) seat+=.72f;
            var pose=Matrix4x4.TRS(new(x,h,seat),Quaternion.Euler(0,-90*s,0),V.one*(.72f+.26f*(float)random.NextDouble()));
            void Piece(V offset,V size,int color,float tilt=0)
            {
                if(!spectators.TryGetValue(color,out var batch)) spectators[color]=batch=new();
                batch.Add(new CombineInstance {mesh=crowdShape,transform=pose*Matrix4x4.TRS(offset,Quaternion.Euler(0,0,tilt),size)});
            }
            int shirt=shirts[random.Next(shirts.Length)];
            int hair=random.Next(2)==0?0x49313a:0x7e4835;
            Piece(new(0,.39f,0),new(.8f,.92f,.64f),shirt);
            Piece(new(0,1,.06f),new(.82f,.79f,.73f),0xffd2a3);
            Piece(new(0,1.19f,-.02f),new(.9f,.55f,.83f),hair);
            for(int side=-1;side<=1;side+=2)
            {
                Piece(new(.16f*side,1,.401f),new(.075f,.12f,.05f),Ink);
                Piece(new(.45f*side,n%3==0?.95f:.52f,.14f),new(.21f,.49f,.23f),shirt,side*-28);
            }
        }
    }
}
}
