using System.Collections.Generic;
using UnityEngine;

namespace MingChuan.Level14_Garden
{
public sealed partial class SeasonGardenGame
{
    readonly List<Mesh> gardenMeshes=new();
    readonly Transform[] ripples=new Transform[38], koi=new Transform[5];
    Mesh stone;

    // Flat triangular facets give the islands and trees a folded-paper silhouette.
    Mesh Facets(List<Vector3> points)
    {
        var mesh=new Mesh();
        var indices=new int[points.Count];
        for(int i=0;i<indices.Length;i++) indices[i]=i;
        mesh.SetVertices(points);
        mesh.triangles=indices;
        mesh.RecalculateNormals();
        gardenMeshes.Add(mesh);
        return mesh;
    }

    Transform Rock(Vector3 pos,Vector3 size,string color)
    {
        if (!stone)
        {
            var vertices=new List<Vector3>();
            Vector3 Ring(int i,int j)
            {
                float a=(i+j*.43f)*Mathf.PI/4, b=(j-2)*Mathf.PI/4;
                return new(Mathf.Cos(a)*Mathf.Cos(b),Mathf.Sin(b),Mathf.Sin(a)*Mathf.Cos(b));
            }
            for(int i=0;i<8;i++) for(int j=0;j<4;j++)
            {
                var a=Ring(i,j); var b=Ring(i,j+1);
                var c=Ring(i+1,j+1); var d=Ring(i+1,j);
                if (j!=3) vertices.AddRange(new[]{a,b,c});
                if (j!=0) vertices.AddRange(new[]{a,c,d});
            }
            stone=Facets(vertices);
        }
        var part=Paper(pos,size,color);
        part.GetComponent<MeshFilter>().sharedMesh=stone;
        return part;
    }

    void BlossomTree(float x,float z,int n)
    {
        var foot=new Vector3(x,0,z);
        float h=2.6f+.45f*Mathf.Sin(n*11);
        Paper(foot+Vector3.up*h*.5f,new(.42f,h*.5f,.42f),"704049",null,PrimitiveType.Cylinder);
        for(int i=0;i<5;i++)
        {
            var dir=Quaternion.Euler(0,i*72+n*41,0)*Vector3.forward;
            var branch=Paper(foot+dir*.53f+Vector3.up*(h-.24f),new(.21f,.92f,.21f),"704049",null,PrimitiveType.Cylinder);
            branch.up=dir+Vector3.up;
            Rock(foot+dir*1.02f+Vector3.up*(h+.48f+.34f*Mathf.Sin(i+n)),new(1.22f,.92f,1.16f),
                i%2==0?"FEB3CD":"FFC9CA");
        }
        Rock(foot+Vector3.up*(h+1.5f),new(1.6f,1.13f,1.5f),"FEB3CD");
    }

    void Landscape()
    {
        for(int i=0;i<34;i++)
        {
            var dir=Quaternion.Euler(0,i*360f/34,0)*Vector3.forward;
            var pos=new Vector3(0,-3,9);
            Rock(pos+dir*30,new(8,9+Mathf.Sin(17*i)*4,8),i%2==0?"8DB4CB":"A2C4DB");
            Rock(pos+dir*20,new(6,5+Mathf.Sin(i*5),6),i%2==0?"4E9386":"69A892");
            if(i%3==0)
            {
                var cloud=Rock(pos+dir*25+Vector3.up*(13+Mathf.Cos(i)*2),new(5,.48f,2),"FFF8E6");
                var mat=cloud.GetComponent<Renderer>().sharedMaterial;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor",new Color(.55f,.57f,.6f));
            }
        }
        Paper(new(0,-.53f,19),new(23,1,2),"A9C579");
        for(int i=0;i<6;i++) BlossomTree(i*3.8f-10,19.8f,i);
        for(int i=0;i<18;i++)
        {
            float x=(i%2==0?1:-1)*5.94f;
            float z=6.5f+i/2*1.35f;
            Rock(new(x,-.09f,z),new(.48f,.32f+.09f*Mathf.Sin(i),.88f),i%2==0?"647985":"879492");
            Rock(new(x,.23f,z),new(.41f,.16f,.61f),"6AA05B");
            if(i%3==0) Rock(new(x,.42f,z),new(.16f,.18f,.16f),"FFE58D");
        }
        for(int i=0;i<ripples.Length;i++)
            ripples[i]=Paper(Vector3.zero,new(.54f,.012f,.055f),i%3==0?"B0EFE3":"67C2C1");
        for(int i=0;i<koi.Length;i++)
        {
            koi[i]=Group("Koi",Vector3.zero);
            Paper(Vector3.zero,new(.23f,.06f,.59f),"FFF1D5",koi[i],PrimitiveType.Sphere);
            Paper(new(0,.018f,.105f),new(.2f,.055f,.22f),"F26D42",koi[i],PrimitiveType.Sphere);
            Paper(new(0,0,-.29f),new(.18f,.02f,.14f),"F26D42",koi[i]);
        }
        Roof();
        for(int side=-1;side<=1;side+=2)
        {
            Paper(new(1.7f*side,3,16),new(.25f,7,.25f),"A73546");
            Paper(new(side*1.7f,4.6f,15),new(.12f,.13f,2),"E74840");
            for(int j=0;j<5;j++)
                Paper(new(side*1.7f,4.2f,14+j*.5f),new(.09f,.77f,.09f),"AA3037");
            Paper(new(side*1.83f,5.91f,13.6f),new(.47f,.64f,.47f),"FF694D",null,PrimitiveType.Sphere);
            Paper(new(side*1.83f,5.47f,13.6f),new(.057f,.32f,.057f),"FFC34F");
            for(int j=0;j<4;j++)
            {
                var pos=new Vector3(9.25f*side,0,2+j*4);
                Paper(pos+Vector3.up*.44f,new(.28f,.88f,.28f),"43515F");
                Paper(pos+Vector3.up*.97f,new(.45f,.46f,.45f),"FFDA83");
                Rock(pos+Vector3.up*1.25f,new(.52f,.24f,.52f),"43515F");
                Rock(pos+Vector3.up*1.5f,Vector3.one*.11f,"E5BA6C");
            }
        }
    }

    void Roof()
    {
        var center=new Vector3(0,6.5f,15);
        Paper(center,new(4.7f,.26f,4.7f),"A83439");
        Paper(center+Vector3.up*.17f,new(5,.11f,5),"FFB752");
        var tris=new List<Vector3>();
        Vector3 Tile(float x,float depth)
        {
            float r=.1f+depth*2.7f;
            return new Vector3(r*x,.14f+1.76f*(1-depth)*(1-depth)+.55f*x*x*depth*depth,r);
        }
        for(int i=0;i<12;i++) for(int j=0;j<6;j++)
        {
            float x=i/6f-1,t=j/6f;
            var a=Tile(x,t); var b=Tile(x,t+1f/6);
            var c=Tile(x+1f/6,t+1f/6); var d=Tile(x+1f/6,t);
            tris.AddRange(new[]{a,b,c,a,c,d,c,b,a,d,c,a});
        }
        var mesh=Facets(tris);
        for(int i=0;i<4;i++)
        {
            var panel=Paper(center,Vector3.one,"275868");
            panel.localRotation=Quaternion.Euler(0,90*i,0);
            panel.GetComponent<MeshFilter>().sharedMesh=mesh;
            for(int j=0;j<12;j++)
            {
                var a=Tile(j/6f-1,1); var b=Tile((j+1)/6f-1,1);
                var trim=Paper((a+b)/2,new(.51f,.12f,.14f),"FBB754",panel);
                trim.localRotation=Quaternion.FromToRotation(Vector3.right,b-a);
            }
        }
        Rock(center+Vector3.up*2.11f,new(.27f,.47f,.27f),"FBB754");
    }

    void AnimateLake()
    {
        float t=Time.time;
        float y=water.localPosition.y+.14f;
        for(int i=0;i<ripples.Length;i++)
            ripples[i].localPosition=new(5*Mathf.Sin(i*43)+.33f*Mathf.Sin(t+i),y,12+5.5f*Mathf.Cos(i*13));
        for(int i=0;i<koi.Length;i++)
        {
            float a=i*13+t*.39f;
            koi[i].localPosition=new((i%2==0?3:-3)+1.5f*Mathf.Sin(a),y,12+4*Mathf.Cos(a));
            koi[i].localRotation=Quaternion.LookRotation(new(1.5f*Mathf.Cos(a),0,-4*Mathf.Sin(a)));
        }
    }
}
}
