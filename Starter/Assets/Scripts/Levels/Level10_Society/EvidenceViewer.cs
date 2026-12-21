using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level10_Society
{
/// 證物檢視：從桌上拿到鏡頭前，滑鼠拖曳 360° 轉動。每件證物都有一面藏著線索，轉到正對鏡頭時會閃金光。
internal sealed class EvidenceViewer : MonoBehaviour
{
    internal enum Pick { None, Item, Clue }
    static readonly V[] spotAt={new(0,-.078f,0),new(.015f,0,.003f),new(0,0,.002f)}, spotNormal={V.down,V.forward,V.forward};
    static readonly float[] radius={.05f,.08f,.11f}, distance={.50f,.36f,.42f};
    static readonly Quaternion[] start={Quaternion.Euler(-14,0,0),Quaternion.Euler(-8,0,0),Quaternion.Euler(-8,0,0)};
    internal readonly bool[] found=new bool[3];
    internal int open=-1, last=-1;
    internal float blend;
    CourtStage stage;
    Camera cam;
    Quaternion turn;
    Vector2 spin;
    float zoom=1, age;
    Transform board, glint, halo;
    Material glintGlow, haloGlow;

    internal void Build(CourtStage s,Camera c)
    {
        stage=s; cam=c;
        var m=s.Own(s.Paint("LibCloth")); m.SetColor("_Tint",new Color(.10f,.13f,.30f)); m.SetFloat("_Emit",.35f);
        board=s.Card("Velvet board",s.Square(1),m).transform;
        haloGlow=s.Glow(7,Color.black,Resources.Load<Texture2D>("LibSoft"));
        halo=s.Card("Backlight",s.Square(1),haloGlow).transform;
        glintGlow=s.Glow(7,Color.black,Resources.Load<Texture2D>("LibSoft"));
        glint=s.Card("Glint",s.Square(1),glintGlow).transform;
        board.gameObject.SetActive(false);
    }

    internal void Open(int i) { open=last=i; turn=start[i]; spin=Vector2.zero; zoom=1; }
    internal void Close() => open=-1;
    internal bool Busy => open>=0 || blend>0;

    /// 拖曳量以 720p 像素計。
    internal void Drag(Vector2 d,float dt)
    {
        if(open<0) return;
        Turn(d);
        spin=Vector2.Lerp(spin,d/Mathf.Max(dt,.004f),.5f);
    }
    internal void Release() { }
    internal void Keys(Vector2 axis,float dt) { if(open>=0 && axis!=Vector2.zero) { Turn(axis*140*dt); spin=Vector2.zero; } }
    internal void Zoom(float wheel) { zoom=Mathf.Clamp(zoom-wheel*.12f,.75f,1.5f); }
    void Turn(Vector2 d) => turn=Quaternion.AngleAxis(-d.x*.42f,V.up)*Quaternion.AngleAxis(d.y*.42f,V.right)*turn;

    internal float Facing
    {
        get
        {
            if(last<0) return 0;
            var it=stage.items[last];
            var n=it.rotation*spotNormal[last];
            return V.Dot(n,(cam.transform.position-it.TransformPoint(spotAt[last])).normalized);
        }
    }

    internal Pick Click(Ray ray)
    {
        if(open<0 || blend<.9f) return Pick.None;
        var it=stage.items[open];
        if(!Physics.Raycast(ray,out var hit,4) || hit.transform!=it) return Pick.None;
        var local=it.InverseTransformPoint(hit.point);
        return (local-spotAt[open]).magnitude<radius[open] && Facing>.25f?Pick.Clue:Pick.Item;
    }

    /// 桌上的證物，滑鼠指著哪一件。
    internal int Hover(Ray ray)
    {
        if(!Physics.Raycast(ray,out var hit,30)) return -1;
        for(int i=0;i<3;i++) if(hit.transform==stage.items[i]) return i;
        return -1;
    }

    internal void Tick(float dt,bool held)
    {
        age+=dt;
        stage.hush=0;
        blend=Mathf.MoveTowards(blend,open>=0?1:0,dt*3.2f);
        if(!held && open>=0) { Turn(spin*dt); spin*=Mathf.Exp(-3.5f*dt); }
        var ct=cam.transform;
        for(int i=0;i<3;i++)
        {
            var it=stage.items[i];
            if(i!=last || blend<=0) { it.localPosition=stage.itemHome[i]; it.localRotation=stage.itemTurn[i]; continue; }
            float k=Mathf.SmoothStep(0,1,blend);
            V front=ct.position+ct.forward*distance[i]*zoom;
            V home=stage.transform.TransformPoint(stage.itemHome[i]);
            it.position=V.Lerp(home,front,k)+V.up*Mathf.Sin(k*Mathf.PI)*.25f;
            it.rotation=Quaternion.Slerp(stage.transform.rotation*stage.itemTurn[i],ct.rotation*turn,k);
        }
        bool show=blend>0 && last>=0;
        board.gameObject.SetActive(show); halo.gameObject.SetActive(show); glint.gameObject.SetActive(show && blend>.8f);
        stage.lamp.intensity=1.8f*blend;
        if(!show) return;
        float s=Mathf.SmoothStep(0,1,blend);
        float h=2*.85f*Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad)*1.25f;
        board.position=ct.position+ct.forward*.85f; board.rotation=ct.rotation; board.localScale=new V(h*cam.aspect,h,1)*s;
        halo.position=ct.position+ct.forward*.82f; halo.rotation=ct.rotation; halo.localScale=V.one*.75f*s;
        stage.hush=s;
        haloGlow.SetColor("_Color",new Color(.55f,.42f,.20f)*s);
        stage.lamp.transform.position=ct.position+ct.rotation*new V(-.35f,.32f,.12f);
        var item=stage.items[last];
        var n=item.rotation*spotNormal[last];
        float f=Mathf.Clamp01(Facing);
        glint.position=item.TransformPoint(spotAt[last])+n*.012f+(ct.position-item.position).normalized*.02f;
        glint.rotation=ct.rotation;
        float beat=.55f+.45f*Mathf.Sin(age*6);
        glint.localScale=V.one*radius[last]*2.6f;
        glintGlow.SetColor("_Color",found[last]?Color.black:new Color(.9f,.65f,.18f)*f*f*beat);
        if(!found[last] && f>.6f && Random.value<dt*6) PaintedStage.Burst(stage.glitter,glint.position+Random.insideUnitSphere*radius[last]*.7f,1);
    }
}
}
