using UnityEngine;
using UnityEngine.UI;

namespace MingChuan.Level16_Side
{
/// 翻到下一章：把現在的畫面拍成一張紙，從右邊捲起來翻過去，下面已經是新的一頁。
internal sealed class SidePage : MaskableGraphic
{
    const int Cols=30; const float Life=1.15f;
    RenderTexture shot; float t=9; bool cover;
    public override Texture mainTexture => shot?shot:Texture2D.whiteTexture;
    internal bool Done => t>=Life;
    internal static SidePage Make(Transform hud)
    {
        var p=new GameObject("Page",typeof(RectTransform)).AddComponent<SidePage>(); var r=p.rectTransform; r.SetParent(hud,false); r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one; r.offsetMin=r.offsetMax=Vector2.zero; p.raycastTarget=false; p.enabled=false; return p;
    }
    /// 拍下鏡頭現在看到的，last 是最後一頁：翻過去以後留下深藍的封底。
    internal void Take(Camera eye,bool last=false)
    {
        int w=Mathf.Max(640,Screen.width), h=Mathf.Max(360,Screen.height); if(!shot || shot.width!=w || shot.height!=h) { if(shot) shot.Release(); shot=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB); }
        var was=eye.targetTexture; eye.targetTexture=shot; eye.Render(); eye.targetTexture=was; t=0; cover=last; enabled=true; transform.SetAsLastSibling(); SetMaterialDirty(); SetVerticesDirty();
    }
    void Update() { if(t>=Life) return; t+=Mathf.Min(Time.deltaTime,.05f); if(t>=Life && !cover) enabled=false; SetVerticesDirty(); }
    protected override void OnPopulateMesh(VertexHelper v)
    {
        v.Clear(); if(!shot) return; var r=rectTransform.rect; float k=Mathf.Clamp01(t/Life); k=k*k*(3-2*k);
        if(cover) { Quad(v,r.xMin,r.yMin,r.xMax,r.yMax,new Color(.11f,.15f,.33f,1)); }
        // 一條一條往上捲：靠近書背的先不動，右邊先離開桌面。
        float step=r.width/Cols, x=r.xMin, lift=0; int b=v.currentVertCount;
        for(int i=0;i<=Cols;i++)
        {
            float u=i/(float)Cols, a=Mathf.Clamp01(k*1.9f-(1-u)*.75f)*Mathf.PI*.98f; if(i>0) { x+=Mathf.Cos(a)*step; lift+=Mathf.Sin(a)*step; }
            float grow=1+lift/r.width*.34f, lit=Mathf.Lerp(1,.62f,Mathf.Sin(a)); var c=a>Mathf.PI*.5f?new Color(.92f*lit,.82f*lit,.66f*lit,1):new Color(lit,lit,lit,1);
            v.AddVert(new Vector3(x,r.yMin*grow),c,new Vector4(u,0)); v.AddVert(new Vector3(x,r.yMax*grow),c,new Vector4(u,1));
        }
        for(int i=0;i<Cols;i++) { int q=b+i*2; v.AddTriangle(q,q+1,q+3); v.AddTriangle(q,q+3,q+2); }
    }
    static void Quad(VertexHelper v,float x0,float y0,float x1,float y1,Color c) { int b=v.currentVertCount; var uv=new Vector4(.5f,.5f); v.AddVert(new(x0,y0),c,uv); v.AddVert(new(x0,y1),c,uv); v.AddVert(new(x1,y1),c,uv); v.AddVert(new(x1,y0),c,uv); v.AddTriangle(b,b+1,b+2); v.AddTriangle(b,b+2,b+3); }
    protected override void OnDestroy() { if(shot) shot.Release(); base.OnDestroy(); }
}
}
