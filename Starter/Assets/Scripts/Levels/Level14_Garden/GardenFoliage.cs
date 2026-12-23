using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;
using R = System.Random;

namespace MingChuan.Level14_Garden
{
/// 所有葉子都是摺紙：每片知道自己的支點與四季各多大，變形在頂點著色器裡做，C# 不用逐片更新。
internal sealed class GardenFoliage
{
    internal const int Cherry=0, Maple=1, Round=2, Willow=3, Pine=4, Bamboo=5, Grass=6, Bloom=7, Hydrangea=8, Fallen=9, Mound=10, Bush=11;
    static readonly Vector4[] Sizes={ new(1,0,0,0), new(.82f,1,1.15f,0), new(.9f,1.05f,1.05f,0), new(.85f,1,.85f,0), new(1,1,1,1), new(1,1.05f,.95f,1),
        new(.75f,1.25f,1,0), new(1,0,0,0), new(0,1,0,0), new(0,0,1,0), new(1,1,1,1), new(.85f,1,.95f,.9f) };

    sealed class Bag { internal readonly List<V> v=new(), n=new(); internal readonly List<Color32> c=new(); internal readonly List<Vector4> pivot=new(), sizes=new(); internal readonly List<int> t=new(); }

    static void Leaf(Bag b,V at,V normal,V along,float size,float width,int species,float shade,float flutter,int part,float r)
    {
        along=(along-normal*V.Dot(along,normal)*.7f).normalized; var side=V.Cross(normal,along).normalized; int k=b.v.Count;
        V tip=along*size*.55f, wide=side*size*width+normal*size*.13f+along*size*.04f, off=-side*size*width+normal*size*.13f+along*size*.04f;
        b.v.Add(at-tip); b.v.Add(at+wide); b.v.Add(at+tip); b.v.Add(at+off);
        b.n.Add(normal); b.n.Add((normal-side*.55f).normalized); b.n.Add(normal); b.n.Add((normal+side*.55f).normalized);
        var col=new Color32((byte)species,(byte)Mathf.Clamp(shade*255,0,255),(byte)Mathf.Clamp(flutter*255,0,255),(byte)(part<0?255:part));
        for(int i=0;i<4;i++) { b.c.Add(col); b.pivot.Add(new Vector4(at.x,at.y,at.z,r)); b.sizes.Add(Sizes[species]); }
        b.t.Add(k); b.t.Add(k+1); b.t.Add(k+2); b.t.Add(k); b.t.Add(k+2); b.t.Add(k+3);
    }

    static float F(R r,float a,float b) => a+(b-a)*(float)r.NextDouble();
    static V Ball(R r) { float z=F(r,-1,1), a=F(r,0,6.2832f), q=Mathf.Sqrt(1-z*z); return new V(q*Mathf.Cos(a),z,q*Mathf.Sin(a)); }

    static void Fill(Bag b,Cluster c,R r)
    {
        var centre=new V(c.x,c.y,c.z);
        if(c.part==-2)
        {
            // 柳條：一串往下垂的細葉，越下面擺得越大
            for(int i=0;i<c.count;i++)
            {
                float u=(i+.5f)/c.count, a=i*2.4f; var o=new V(Mathf.Cos(a),0,Mathf.Sin(a)); var p=centre+V.down*(c.ry*u)+o*F(r,.02f,.10f);
                Leaf(b,p,(o+V.up*.4f).normalized,(V.down+o*.55f).normalized,c.size*F(r,.85f,1.25f),.17f,c.species,Mathf.Lerp(1,.78f,u)*F(r,.92f,1),.3f+1.0f*u,-1,(float)r.NextDouble());
            }
            return;
        }
        float w=c.species switch{Pine=>.10f,Bamboo=>.13f,Maple=>.42f,_=>.34f};
        for(int i=0;i<c.count;i++)
        {
            var d=Ball(r); float k=Mathf.Pow(F(r,.30f,1),.42f); var p=centre+V.Scale(d,new V(c.rx,c.ry,c.rz))*k;
            var n=(d+V.up*.40f+Ball(r)*.28f).normalized; var along=c.species==Bamboo?(V.down*.6f+Ball(r)).normalized:c.species==Pine?(d+V.up*.8f+Ball(r)*.4f).normalized:Ball(r);
            float shade=Mathf.Lerp(.62f,1,Mathf.Clamp01(d.y*.55f+.55f))*Mathf.Lerp(.80f,1,k)*F(r,.90f,1);
            Leaf(b,p,n,along,c.size*F(r,.8f,1.25f),w,c.species,shade,.42f+.3f*k,c.part,(float)r.NextDouble());
        }
    }

    /// 草叢、春天的小花、夏天的繡球、秋天的落葉：避開池塘、石板與建築。
    static void Meadow(Bag[] low,GardenGround g,R r)
    {
        var slabs=new List<Vector2>(); foreach(var a in g.spots) if(a.name=="slab") slabs.Add(new Vector2(a.x,a.z));
        var pit=g.Spot("bowl");
        bool Free(float x,float z,float gap)
        {
            var p=new V(x,0,z); if(g.InPond(p) || g.EdgeDistance(p)<.55f+gap) return false;
            foreach(var s in slabs) if((s-new Vector2(x,z)).sqrMagnitude<(.66f+gap)*(.66f+gap)) return false;
            if(new Vector2(x-pit.x,z-pit.z).magnitude<1.7f) return false;
            return (g.Push(new V(x,0,z),0,.02f)-new V(x,0,z)).sqrMagnitude<1e-6f;
        }
        Bag Pick(float x,float z) => low[(x<0?0:1)+(z<2?0:2)];
        for(int i=0;i<3000;i++)
        {
            float x=F(r,-20.4f,20.4f), z=F(r,-17,20.4f); float patch=Mathf.PerlinNoise(x*.23f+7,z*.23f+3); if(patch<.42f || !Free(x,z,0)) continue;
            int n=r.Next(3,6); float h=F(r,.20f,.34f)*(.7f+patch*.7f);
            for(int k=0;k<n;k++) { float a=F(r,0,6.28f); var o=new V(Mathf.Cos(a),0,Mathf.Sin(a)); var up=(V.up+o*F(r,.15f,.6f)).normalized; Leaf(Pick(x,z),new V(x,0,z)+o*.05f+up*h*.45f,(o*.7f+V.up*.7f).normalized,up,h,.11f,Grass,F(r,.80f,1),.18f,-1,(float)r.NextDouble()); }
        }
        for(int i=0;i<900;i++)
        {
            float x=F(r,-20,20), z=F(r,-17,20); float patch=Mathf.PerlinNoise(x*.31f+40,z*.31f+11); if(patch<.52f || !Free(x,z,.05f)) continue;
            float h=F(r,.10f,.24f), s=F(r,.10f,.16f), t=F(r,0,6), q=(float)r.NextDouble();
            for(int k=0;k<5;k++) { float a=t+k*1.2566f; var o=new V(Mathf.Cos(a),.25f,Mathf.Sin(a)); Leaf(Pick(x,z),new V(x,h,z)+o*s*.55f,V.up,o.normalized,s,.32f,Bloom,F(r,.92f,1),.10f,-1,q); }
        }
        for(int i=0;i<2400;i++)
        {
            float x=F(r,-20.4f,20.4f), z=F(r,-17,20.4f); float patch=Mathf.PerlinNoise(x*.26f+90,z*.26f+61); if(patch<.45f || !Free(x,z,-.1f)) continue;
            Leaf(Pick(x,z),new V(x,F(r,.02f,.05f),z),(V.up+Ball(r)*.35f).normalized,Ball(r),F(r,.16f,.27f),.42f,Fallen,F(r,.85f,1),0,-1,(float)r.NextDouble());
        }
        // 牆邊的矮叢，夏天開藍紫色繡球
        for(int i=0;i<34;i++)
        {
            float x,z; int s=r.Next(3); if(s==0) { x=F(r,-19,19); z=19.6f; } else if(s==1) { x=19.6f; z=F(r,-14,18); } else { x=F(r,-19,19); z=-16.5f; if(Mathf.Abs(x)<4) continue; }
            float q=F(r,.42f,.75f); var b=Pick(x,z);
            Fill(b,new Cluster{species=Bush,count=(int)(130*q),part=-1,x=x,y=q*.62f,z=z,rx=q,ry=q*.75f,rz=q,size=.19f},r);
            for(int k=0;k<4;k++) { var d=Ball(r); d.y=Mathf.Abs(d.y)*.8f+.2f; d.Normalize(); var c=new V(x,q*.62f,z)+V.Scale(d,new V(q,q*.78f,q)); for(int j=0;j<20;j++) { var e=(d+Ball(r)*.9f).normalized; Leaf(b,c+e*.15f,e,Ball(r),.11f,.40f,Hydrangea,F(r,.85f,1),.10f,-1,(float)r.NextDouble()); } }
        }
    }

    /// 每一層平台都有草：高度照地面規則問，牆頂、屋頂與石板路不長。
    static void Wilds(Bag[] low,GardenGround g,R r)
    {
        var slabs=new List<Vector2>(); foreach(var a in g.spots) if(a.name=="slab") slabs.Add(new Vector2(a.x,a.z)); var house=g.Spot("house");
        foreach(var (bag,x0,x1,z0,z1,levels,count) in new[]{(0,-59.5f,-21.5f,-25.5f,3.5f,new[]{0f,2.4f,4.6f},4200),(1,21.5f,61.5f,-23.5f,9.5f,new[]{0f},4600),(2,-3.5f,23.5f,21.5f,61.5f,new[]{0f,2f,5.2f},3800),(2,-21.5f,-4.5f,41.6f,61.5f,new[]{5.2f},900)})
            for(int i=0;i<count;i++)
            {
                float x=F(r,x0,x1), z=F(r,z0,z1), patch=Mathf.PerlinNoise(x*.23f+7,z*.23f+3); if(patch<.42f) continue; float h=-1; foreach(float l in levels) { var f=g.Under(new V(x,0,z),l+.05f,out float top,out var pad,out _); if(pad==null && Mathf.Abs(top-l)<.02f) h=l; } if(h<0) continue;
                var p=new V(x,h,z); if(g.InPond(p) || g.EdgeDistance(p)<.6f || (g.Push(p,h,.02f)-p).sqrMagnitude>1e-6f) continue; if(Mathf.Abs(x-house.x)<6 && Mathf.Abs(z-house.z)<5) continue; bool near=false; foreach(var s in slabs) if((s-new Vector2(x,z)).sqrMagnitude<.5f) { near=true; break; } if(near) continue; var b=low[bag];
                switch(i%4)
                {
                    case 0: case 1: { int n=r.Next(3,6); float t=F(r,.20f,.36f)*(.7f+patch*.7f); for(int k=0;k<n;k++) { float a=F(r,0,6.28f); var o=new V(Mathf.Cos(a),0,Mathf.Sin(a)); var up=(V.up+o*F(r,.15f,.6f)).normalized; Leaf(b,p+o*.05f+up*t*.45f,(o*.7f+V.up*.7f).normalized,up,t,.11f,Grass,F(r,.80f,1),.18f,-1,(float)r.NextDouble()); } break; }
                    case 2: { float s=F(r,.10f,.16f), t=F(r,0,6), q=(float)r.NextDouble(); var c=p+V.up*F(r,.10f,.24f); for(int k=0;k<5;k++) { float a=t+k*1.2566f; var o=new V(Mathf.Cos(a),.25f,Mathf.Sin(a)); Leaf(b,c+o*s*.55f,V.up,o.normalized,s,.32f,Bloom,F(r,.92f,1),.10f,-1,q); } break; }
                    default: for(int k=0;k<3;k++) Leaf(b,p+new V(F(r,-.5f,.5f),F(r,.02f,.05f),F(r,-.5f,.5f)),(V.up+Ball(r)*.35f).normalized,Ball(r),F(r,.16f,.27f),.42f,Fallen,F(r,.85f,1),0,-1,(float)r.NextDouble()); break;
                }
            }
    }

    /// 坡形的落葉堆，長寬高都是 1，沿 +z 升高。
    internal static Mesh Bank(int count,int seed)
    {
        var b=new Bag(); var r=new R(seed);
        for(int i=0;i<count;i++) { float u=F(r,-1,1), v=F(r,-1,1), h=(v+1)*.5f; Leaf(b,new V(u,h*F(r,.80f,1)+.02f,v),(V.up+new V(u*.3f,0,-.6f)+Ball(r)*.45f).normalized,Ball(r),F(r,.16f,.26f),.42f,Mound,F(r,.74f,1),0,-1,(float)r.NextDouble()); }
        return Make(b,"Leaf bank");
    }

    static Mesh Make(Bag b,string name)
    {
        var m=new Mesh{name=name,indexFormat=IndexFormat.UInt32};
        m.SetVertices(b.v); m.SetNormals(b.n); m.SetColors(b.c); m.SetUVs(1,b.pivot); m.SetUVs(2,b.sizes); m.SetTriangles(b.t,0);
        var box=m.bounds; box.Expand(5); m.bounds=box; return m;
    }

    internal static int Build(GardenStage s,GardenGround g)
    {
        Palette();
        var r=new R(14); var high=new Bag[5]; var low=new Bag[4]; for(int i=0;i<5;i++) high[i]=new(); for(int i=0;i<4;i++) low[i]=new();
        foreach(var c in g.map.leaves) Fill(high[c.species==Cherry?4:(c.x<0?0:1)+(c.z<2?0:2)],c,r);
        Meadow(low,g,r);
        var paper=s.LeafPaper; int n=0;
        // 圍牆外的樹叢與草地，每一區兩包，走遠了可以整包不畫
        var wild=new Bag[3]; var turf=new Bag[3]; for(int i=0;i<3;i++) { wild[i]=new(); turf[i]=new(); }
        int Land(float x) => x<-21 && x>-61?0:x>21?1:2;
        foreach(var c in g.wildLeaves) Fill(wild[c.z>21?2:Land(c.x)],c,r); Wilds(turf,g,r);
        for(int i=0;i<3;i++) { if(wild[i].v.Count>0) { var o=s.Card("Wild leaves "+i,s.Own(Make(wild[i],"Wild leaves")),paper).GetComponent<MeshRenderer>(); o.shadowCastingMode=ShadowCastingMode.On; o.receiveShadows=true; s.greens[i].Add(o); n+=wild[i].v.Count/4; } if(turf[i].v.Count>0) { var o=s.Card("Wild meadow "+i,s.Own(Make(turf[i],"Wild meadow")),paper).GetComponent<MeshRenderer>(); o.receiveShadows=true; s.greens[i].Add(o); n+=turf[i].v.Count/4; } }
        for(int i=0;i<5;i++) { var o=s.Card("Leaves "+i,s.Own(Make(high[i],"Leaves")),paper).GetComponent<MeshRenderer>(); o.shadowCastingMode=ShadowCastingMode.On; o.receiveShadows=true; n+=high[i].v.Count/4; }
        for(int i=0;i<4;i++) { var o=s.Card("Meadow "+i,s.Own(Make(low[i],"Meadow")),paper).GetComponent<MeshRenderer>(); o.receiveShadows=true; n+=low[i].v.Count/4; }
        return n;
    }

    /// 蓋住東西的落葉堆，秋風一來就整堆吹走。
    internal static Mesh Heap(float radius,float height,int count,int seed)
    {
        var b=new Bag(); var r=new R(seed);
        for(int i=0;i<count;i++)
        {
            float a=F(r,0,6.2832f), q=Mathf.Sqrt((float)r.NextDouble()), h=height*Mathf.Pow(1-q*q,.8f); var o=new V(Mathf.Cos(a),0,Mathf.Sin(a));
            Leaf(b,o*q*radius+V.up*(h*F(r,.72f,1)+.03f),(V.up+o*q*.8f+Ball(r)*.45f).normalized,Ball(r),F(r,.22f,.36f),.42f,Mound,F(r,.74f,1),0,-1,(float)r.NextDouble());
        }
        return Make(b,"Leaf heap");
    }

    static void Palette()
    {
        var a=new Vector4[64]; var b=new Vector4[64];
        void Set(int id,float r0,float g0,float b0,float r1,float g1,float b1,bool snow=false) { var p=new Color(r0,g0,b0).linear; var q=new Color(r1,g1,b1).linear; a[id]=new Vector4(p.r,p.g,p.b,snow?1:0); b[id]=new Vector4(q.r,q.g,q.b,0); }
        void Row(int sp,float[] c,bool snow=false) { for(int s=0;s<4;s++) Set(sp*4+s,c[s*6],c[s*6+1],c[s*6+2],c[s*6+3],c[s*6+4],c[s*6+5],snow && s==3); }
        for(int s=0;s<4;s++) Set(s,1,.50f,.68f,1,.80f,.88f);
        Row(Maple,new[]{.74f,.90f,.46f,.86f,.96f,.58f, .34f,.68f,.36f,.50f,.80f,.42f, .92f,.30f,.16f,1f,.58f,.22f, .8f,.8f,.8f,.9f,.9f,.9f});
        Row(Round,new[]{1f,.82f,.88f,1f,.96f,.96f, .38f,.74f,.38f,.58f,.86f,.44f, 1f,.76f,.24f,1f,.90f,.44f, .8f,.8f,.8f,.9f,.9f,.9f});
        Row(Willow,new[]{.76f,.92f,.46f,.90f,.98f,.62f, .40f,.74f,.38f,.58f,.84f,.44f, .92f,.76f,.34f,.98f,.88f,.48f, .8f,.8f,.8f,.9f,.9f,.9f});
        Row(Pine,new[]{.34f,.62f,.44f,.48f,.74f,.50f, .28f,.58f,.42f,.42f,.70f,.48f, .38f,.58f,.38f,.54f,.68f,.42f, .40f,.60f,.54f,.54f,.72f,.64f},true);
        Row(Bamboo,new[]{.60f,.84f,.44f,.76f,.92f,.54f, .44f,.78f,.40f,.62f,.88f,.48f, .74f,.80f,.42f,.86f,.86f,.50f, .58f,.76f,.58f,.72f,.84f,.68f},true);
        Row(Grass,new[]{.54f,.80f,.40f,.72f,.92f,.52f, .26f,.62f,.34f,.42f,.76f,.40f, .84f,.64f,.32f,.95f,.80f,.44f, .8f,.8f,.8f,.9f,.9f,.9f});
        Row(Bloom,new[]{1f,.62f,.76f,1f,.96f,.72f, 1f,1f,1f,1f,1f,1f, 1f,1f,1f,1f,1f,1f, 1f,1f,1f,1f,1f,1f});
        Row(Hydrangea,new[]{.6f,.6f,1f,.8f,.7f,1f, .50f,.58f,.98f,.84f,.72f,1f, .6f,.6f,1f,.8f,.7f,1f, 1f,1f,1f,1f,1f,1f});
        Row(Fallen,new[]{.9f,.5f,.2f,1f,.8f,.3f, .9f,.5f,.2f,1f,.8f,.3f, .93f,.36f,.18f,1f,.76f,.30f, 1f,1f,1f,1f,1f,1f});
        Row(Mound,new[]{.82f,.44f,.24f,.95f,.68f,.34f, .78f,.44f,.26f,.90f,.66f,.36f, .90f,.36f,.18f,1f,.70f,.28f, .74f,.46f,.32f,.86f,.62f,.42f},true);
        Row(Bush,new[]{.52f,.80f,.44f,.70f,.92f,.54f, .26f,.62f,.38f,.42f,.76f,.44f, .84f,.52f,.28f,.95f,.70f,.34f, .42f,.60f,.52f,.56f,.72f,.62f},true);
        // 四片花瓣各自帶回來的花色
        Set(48,1,.62f,.76f,1,.84f,.90f); Set(52,.60f,.88f,.50f,.94f,1,.80f); Set(56,1,.50f,.22f,1,.78f,.34f); Set(60,.66f,.84f,1,.96f,.99f,1);
        Shader.SetGlobalVectorArray("_GardenPalA",a); Shader.SetGlobalVectorArray("_GardenPalB",b);
    }
}
}
