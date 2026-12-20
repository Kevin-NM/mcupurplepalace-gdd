using UnityEngine;
using System.Collections.Generic;

public sealed partial class CampusArchitecture
{
    void Greenery(WeatherDemo palette)
    {
        // 低面數葉叢和花朵沿石緣交錯，合併進校園原有色批次。
        Mesh leaf=LeafMesh();
        meshes.Add(leaf);
        Color spruce=new Color32(33,90,76,255), fern=new Color32(74,143,84,255),
            lime=new Color32(155,188,78,255), petal=new Color32(248,136,135,255);
        void Foliage(Color ink,Vector3 pos,Vector3 size,float tilt=0)
        {
            if(!batches.TryGetValue(ink,out var parts)) batches[ink]=parts=new();
            parts.Add(new CombineInstance{mesh=leaf,transform=Matrix4x4.TRS(pos,Quaternion.Euler(0,0,tilt),size)});
        }
        void Bed(float x,float z,float dx,float dz,int count)
        {
            for(int i=0;i<count;i++)
            {
                float px=x+dx*i,pz=z+dz*i;
                Vector3 root=new Vector3(px,Grade(pz),pz);
                float h=.28f+.15f*Mathf.Sin(i*3.77f);
                Foliage(spruce,root+Vector3.up*.16f,new Vector3(.49f,.29f,.42f));
                for(int j=-1;j<=1;j++)
                {
                    var tip=root+new Vector3(.15f*j,h*.61f+.08f,.12f*Mathf.Sin(j*2+i));
                    Foliage((i+j)%3==0?lime:fern,tip,new Vector3(.16f,h,.17f),-j*34);
                }
                if(i%3!=1)
                {
                    Vector3 flower=root+new Vector3(.08f,h+.22f,-.12f);
                    for(int k=0;k<5;k++)
                    {
                        float a=k*72;
                        Foliage(i%2==0?cream:petal,flower+Quaternion.Euler(0,0,a)*Vector3.up*.08f,
                            new Vector3(.066f,.088f,.064f),a);
                    }
                    Foliage(gold,flower+Vector3.back*.03f,Vector3.one*.064f);
                }
            }
        }
        Bed(-6.52f,-1.25f,.45f,0,10);
        Bed(5.23f,-1.26f,.46f,0,5);
        Bed(4.9f,4.1f,.1f,.49f,27);
        Bed(-13.56f,7,0,.5f,29);
        Bed(-11.68f,28.1f,0,.47f,14);
        Bed(1.54f,27.8f,0,.45f,17);
        Bed(-11.98f,41,0,.46f,15);
        Bed(-3.02f,41,0,.46f,15);
        Bed(-10.95f,48,.52f,0,14);
        Bed(-17.7f,33.55f,.01f,.47f,9);
        Bed(-2.81f,6.7f,0,.47f,31);
        for(int i=0;i<7;i++)
        {
            float z=6+i*7.9f;
            Tree(palette,"tree_oak",15.4f,z,6.3f+i%3,i%2==0?spruce:fern);
            Tree(palette,"tree_default",-28.4f,z,6+i%4,i%3==0?lime:green);
            Tree(palette,"tree_oak",-27+i*5.7f,60,6.8f+i%3,fern);
        }
        Tree(palette,"tree_oak",-9.7f,-1.3f,6.3f,fern);
        Tree(palette,"tree_default",6.5f,.15f,5.7f,lime);
        Tree(palette,"tree_oak",12.4f,28.9f,4.6f,green);
        Tree(palette,"tree_oak",-12.54f,31.7f,5.1f,fern);
    }

    static Mesh LeafMesh()
    {
        var vertices=new List<Vector3>{Vector3.up,Vector3.down};
        var triangles=new List<int>();
        for(int i=0;i<7;i++)
        {
            float a=2*Mathf.PI*i/7;
            vertices.Add(new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)));
            int j=2+(i+1)%7;
            triangles.AddRange(new[]{0,j,i+2,1,i+2,j});
        }
        var m=new Mesh{name="Folded leaf",vertices=vertices.ToArray(),triangles=triangles.ToArray()};
        m.RecalculateNormals();
        return m;
    }
}
