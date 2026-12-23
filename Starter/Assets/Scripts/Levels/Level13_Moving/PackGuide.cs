using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;
using C = UnityEngine.Vector3Int;

namespace MingChuan.Level13_Moving
{
/// 落點投影：家當會停在哪幾格（立體外框）、底下與後面箱壁對應到哪幾格，
/// 綠色可以放、紅色斜紋不能放；金色是提示或整層填滿的掃光。
internal sealed class PackGuide : MonoBehaviour
{
    static readonly Color Good=new(.20f,.86f,.42f), Bad=new(.96f,.22f,.20f), Gold=new(1,.76f,.16f);
    static readonly C[] Sides={C.right,C.left,C.up,C.down,new(0,0,1),new(0,0,-1)};
    Mesh shell, cast, gold, sweep, flee;
    Material shellNear, shellFar, castMat, goldNear, goldFar, sweepMat, fleeMat;
    GameObject shellObject, castObject, goldObject, sweepObject, fleeObject;
    float age, sweepAge=9;
    readonly List<V> points=new(); readonly List<Vector2> uvs=new(); readonly List<int> tris=new(); readonly List<V> normals=new();
    internal bool Showing => shellObject.activeSelf;
    internal bool Hinting => goldObject.activeSelf;

    internal void Build(MovingYard yard)
    {
        Material M(float mode,float fill,float line,float z) { var m=yard.Guide(mode,Color.white); m.SetFloat("_Fill",fill); m.SetFloat("_Line",line); m.SetFloat("_ZTest",z); return m; }
        shellNear=M(0,.20f,.95f,4); shellFar=M(0,.03f,.34f,8); castMat=M(0,.34f,.75f,4); goldNear=M(0,.42f,1,4); goldFar=M(0,.20f,.55f,8); sweepMat=M(0,.6f,1,8);
        fleeMat=M(0,.30f,.95f,8); fleeMat.renderQueue=3013;
        shellFar.renderQueue=3010; shellNear.renderQueue=3011; goldFar.renderQueue=3008; goldNear.renderQueue=3009; sweepMat.renderQueue=3012;
        GameObject Make(string n,out Mesh mesh,params Material[] m)
        {
            mesh=yard.Own(new Mesh{name=n}); mesh.MarkDynamic();
            var g=yard.Card(n,mesh,m[0],transform); g.GetComponent<MeshRenderer>().sharedMaterials=m; g.SetActive(false); return g;
        }
        shellObject=Make("Landing",out shell,shellFar,shellNear);
        castObject=Make("Projection",out cast,castMat);
        goldObject=Make("Hint",out gold,goldFar,goldNear);
        sweepObject=Make("Layer sweep",out sweep,sweepMat);
        fleeObject=Make("Fog goes here",out flee,fleeMat);
    }

    void Quad(V center,V u,V v,V n)
    {
        int k=points.Count;
        points.Add(center-u-v); points.Add(center+u-v); points.Add(center+u+v); points.Add(center-u+v);
        uvs.Add(new(0,0)); uvs.Add(new(1,0)); uvs.Add(new(1,1)); uvs.Add(new(0,1));
        for(int i=0;i<4;i++) normals.Add(n);
        tris.Add(k); tris.Add(k+1); tris.Add(k+2); tris.Add(k); tris.Add(k+2); tris.Add(k+3);
    }
    void Clear() { points.Clear(); uvs.Clear(); tris.Clear(); normals.Clear(); }
    void Fill(Mesh m) { m.Clear(); m.SetVertices(points); m.SetUVs(0,uvs); m.SetNormals(normals); m.SetColors(Whites(points.Count)); m.SetTriangles(tris,0); m.RecalculateBounds(); }
    static List<Color> Whites(int n) { var l=new List<Color>(n); for(int i=0;i<n;i++) l.Add(Color.white); return l; }

    /// 格子的外殼：只畫沒有相鄰的面，每一面剛好一格。
    void Shell(Mesh mesh,C[] cells,int w,int d,float grow)
    {
        Clear(); float h=PackItem.Cell*.5f;
        foreach(var c in cells) foreach(var s in Sides)
        {
            if(System.Array.IndexOf(cells,c+s)>=0) continue;
            V n=s, u=s.y!=0?V.right:V.up, v=V.Cross(n,u);
            Quad(Carton.At(c,w,d)+n*(h+grow),u*(h+grow),v*(h+grow),n);
        }
        Fill(mesh);
    }

    /// walls：右、左、後、前四面箱壁現在看不看得到（切掉的那兩面不投影）。
    internal void Show(Drop drop,PackGrid grid,bool[] walls)
    {
        shellObject.SetActive(true); castObject.SetActive(true);
        Shell(shell,drop.cells,grid.W,grid.D,.004f);
        Clear();
        float half=PackItem.Cell*.5f; var done=new HashSet<C>();
        foreach(var c in drop.cells)
        {
            if(c.x<0 || c.z<0 || c.x>=grid.W || c.z>=grid.D) continue;
            // 正下方第一個表面
            if(done.Add(new C(c.x,-9,c.z)))
            {
                int y=Mathf.Min(c.y,grid.H); while(y>0 && grid.At(new C(c.x,y-1,c.z))==PackGrid.Empty) y--;
                Quad(Carton.At(new C(c.x,y,c.z),grid.W,grid.D)-V.up*(half-.007f),V.right*half,V.forward*half,V.up);
            }
            if(c.y>=grid.H) continue;
            var p=Carton.At(c,grid.W,grid.D);
            float ex=grid.W*half+.001f, ez=grid.D*half+.001f;
            if(walls[0] && done.Add(new C(90,c.y,c.z))) Quad(new V(ex,p.y,p.z),V.forward*half,V.up*half,V.left);
            if(walls[1] && done.Add(new C(91,c.y,c.z))) Quad(new V(-ex,p.y,p.z),V.forward*half,V.up*half,V.right);
            if(walls[2] && done.Add(new C(c.x,c.y,92))) Quad(new V(p.x,p.y,ez),V.right*half,V.up*half,V.back);
            if(walls[3] && done.Add(new C(c.x,c.y,93))) Quad(new V(p.x,p.y,-ez),V.right*half,V.up*half,V.forward);
        }
        Fill(cast);
        bool ok=drop.Ok; var col=ok?Good:Bad;
        foreach(var m in new[]{shellNear,shellFar,castMat}) { m.SetFloat("_Mode",ok?0:1); m.SetColor("_Color",col); }
        shellNear.SetFloat("_Fill",ok?.16f:.34f);
    }

    internal void Off() { shellObject.SetActive(false); castObject.SetActive(false); fleeObject.SetActive(false); }
    /// 紫霧會躲到哪幾格；沒有要動就是 null。
    internal void Flee(C[] cells,int w,int d) { fleeObject.SetActive(cells!=null); if(cells!=null) Shell(flee,cells,w,d,-.05f); }
    internal void Hint(C[] cells,int w,int d) { goldObject.SetActive(cells!=null); if(cells!=null) Shell(gold,cells,w,d,-.012f); }

    /// 一整層都填滿：金色從那一層掃過去。
    internal void Sweep(PackGrid g,int y)
    {
        Clear(); float half=PackItem.Cell*.5f;
        for(int x=0;x<g.W;x++) for(int z=0;z<g.D;z++) if(g.At(new C(x,y,z))>0) Quad(Carton.At(new C(x,y,z),g.W,g.D)+V.up*(half+.012f),V.right*half,V.forward*half,V.up);
        Fill(sweep); sweepAge=0; sweepObject.SetActive(true);
    }

    internal void Tick(float dt)
    {
        age+=dt; sweepAge+=dt;
        float beat=.5f+.5f*Mathf.Sin(age*5);
        var c=shellNear.GetColor("_Color"); c.a=.82f+.18f*beat; shellNear.SetColor("_Color",c);
        c=Gold; c.a=.60f+.40f*beat; goldNear.SetColor("_Color",c); goldFar.SetColor("_Color",c);
        fleeMat.SetColor("_Color",new Color(.62f,.36f,.96f,.55f+.45f*beat));
        if(sweepObject.activeSelf) { c=Gold; c.a=Mathf.Clamp01(1-sweepAge/.75f); sweepMat.SetColor("_Color",c); sweepObject.transform.localPosition=V.up*(.10f*sweepAge); if(sweepAge>.75f) sweepObject.SetActive(false); }
    }
}
}
