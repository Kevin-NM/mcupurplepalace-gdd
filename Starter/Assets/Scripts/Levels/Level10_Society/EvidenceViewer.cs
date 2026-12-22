using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level10_Society
{
/// 證物檢視：從桌上拿到鏡頭前，滑鼠拖曳 360° 轉動。開庭前的三件有一面藏著線索，轉到正對鏡頭時會閃金光。
/// 另外負責把碎角拼回門禁卡的那一段。
internal sealed class EvidenceViewer : MonoBehaviour
{
    internal enum Pick { None, Item, Clue }
    readonly struct Kind { internal readonly V at, normal; internal readonly float radius, distance; internal Kind(V a,V n,float r,float d) { at=a; normal=n; radius=r; distance=d; } }
    static readonly Dictionary<string,Kind> kinds=new()
    {
        ["Tea"]=new(new(0,-.078f,0),V.down,.05f,.50f), ["Card"]=new(new(0,0,.003f),V.forward,.10f,.36f), ["Note"]=new(new(0,0,.002f),V.forward,.12f,.42f),
        ["Plaque"]=new(new(0,0,-.008f),V.back,.1f,.42f), ["Photo"]=new(new(0,0,-.002f),V.back,.1f,.36f), ["Postcard"]=new(new(0,0,-.002f),V.back,.1f,.37f), ["Memo"]=new(new(0,0,-.002f),V.back,.1f,.44f), ["Corner"]=new(new(0,0,-.002f),V.back,.04f,.19f),
    };
    internal string open, last;
    internal float blend;
    /// 找到線索之後就不再閃光。
    internal System.Func<string,bool> done=_=>true;
    CourtStage stage;
    Camera cam;
    Quaternion turn;
    Vector2 spin;
    float zoom=1, age;
    /// 介面把說明放在右邊時，東西往左讓。
    internal float shift;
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

    internal void Open(string id) { open=last=id; turn=Quaternion.Euler(id=="Tea"?-14:-8,0,0); spin=Vector2.zero; zoom=1; }
    internal void Close() { open=null; fitting=false; }

    /// 拖曳量以 720p 像素計。
    internal void Drag(Vector2 d,float dt)
    {
        if(open==null || fitting) return;
        Turn(d);
        spin=Vector2.Lerp(spin,d/Mathf.Max(dt,.004f),.5f);
    }
    internal void Keys(Vector2 axis,float dt) { if(open!=null && !fitting && axis!=Vector2.zero) { Turn(axis*140*dt); spin=Vector2.zero; } }
    internal void Zoom(float wheel) { zoom=Mathf.Clamp(zoom-wheel*.12f,.62f,1.5f); }
    void Turn(Vector2 d) => turn=Quaternion.AngleAxis(-d.x*.42f,V.up)*Quaternion.AngleAxis(d.y*.42f,V.right)*turn;

    internal float Facing
    {
        get
        {
            if(last==null) return 0;
            var it=stage.items[last]; var k=kinds[last];
            return V.Dot(it.rotation*k.normal,(cam.transform.position-it.TransformPoint(k.at)).normalized);
        }
    }

    internal Pick Click(Ray ray)
    {
        if(open==null || blend<.9f) return Pick.None;
        var it=stage.items[open]; var k=kinds[open];
        if(!Physics.Raycast(ray,out var hit,4) || hit.transform!=it) return Pick.None;
        return (it.InverseTransformPoint(hit.point)-k.at).magnitude<k.radius && Facing>.25f?Pick.Clue:Pick.Item;
    }

    /// 桌上的證物，滑鼠指著哪一件。
    internal string Hover(Ray ray)
    {
        if(!Physics.Raycast(ray,out var hit,30)) return null;
        foreach(var (id,t) in stage.items) if(hit.transform==t) return id;
        return null;
    }

    // ---------------------------------------------------------------- 拼碎角
    internal bool fitting; internal float angle; float joined, join; bool snapped;
    internal bool Joined => joined>=1;
    internal void Fit() { Open("Card"); turn=Quaternion.identity; fitting=true; snapped=false; join=joined=0; angle=138; stage.items["Corner"].gameObject.SetActive(true); }
    /// 轉動碎角；角度對了回傳 true。
    internal bool Twist(float amount) { if(!snapped) angle=Mathf.DeltaAngle(0,angle+amount); return !snapped && blend>=1 && Mathf.Abs(angle)<8; }
    internal void Snap() => snapped=true;

    void PlacePiece(float dt)
    {
        var card=stage.items["Card"]; var bit=stage.items["Corner"]; float s=Mathf.SmoothStep(0,1,blend);
        if(snapped) { angle=Mathf.MoveTowards(angle,0,dt*40); join=Mathf.MoveTowards(join,1,dt*3.4f); if(join>=1) joined=Mathf.MoveTowards(joined,1,dt*4); }
        V home=new(.060f,.034f,0), away=new(.135f,.052f+.004f*Mathf.Sin(age*2.4f),-.02f);
        var at=V.Lerp(away,home,Mathf.SmoothStep(0,1,join));
        bit.position=V.Lerp(stage.transform.TransformPoint(stage.itemHome["Corner"]),card.TransformPoint(at),s);
        bit.rotation=card.rotation*Quaternion.Euler(0,0,angle);
    }

    internal void Tick(float dt,bool held)
    {
        age+=dt;
        blend=Mathf.MoveTowards(blend,open!=null?1:0,dt*3.6f);
        if(!held && open!=null) { Turn(spin*dt); spin*=Mathf.Exp(-3.5f*dt); }
        var ct=cam.transform; float s=Mathf.SmoothStep(0,1,blend);
        foreach(var (id,it) in stage.items)
        {
            if(fitting && id=="Corner") continue;
            if(id!=last || blend<=0) { it.localPosition=stage.itemHome[id]; it.localRotation=stage.itemTurn[id]; continue; }
            float d=kinds[id].distance*zoom*(fitting?1.12f:1);
            V front=ct.position+ct.forward*d-ct.right*(shift+(fitting?.03f:0))*d, home=stage.transform.TransformPoint(stage.itemHome[id]);
            it.position=V.Lerp(home,front,s)+V.up*Mathf.Sin(s*Mathf.PI)*.25f;
            it.rotation=Quaternion.Slerp(stage.transform.rotation*stage.itemTurn[id],ct.rotation*turn,s);
        }
        if(fitting) PlacePiece(dt);
        bool show=blend>0 && last!=null;
        stage.hush=show?s:0;
        board.gameObject.SetActive(show); halo.gameObject.SetActive(show); glint.gameObject.SetActive(show && blend>.8f && !fitting);
        stage.lamp.intensity=1.0f*blend;
        if(!show) return;
        float h=2*.85f*Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad)*1.25f;
        board.position=ct.position+ct.forward*.85f; board.rotation=ct.rotation; board.localScale=new V(h*cam.aspect,h,1)*s;
        halo.position=ct.position+ct.forward*.82f-ct.right*shift*.82f; halo.rotation=ct.rotation; halo.localScale=V.one*.75f*s;
        haloGlow.SetColor("_Color",new Color(.55f,.42f,.20f)*s);
        stage.lamp.transform.position=ct.position+ct.rotation*new V(-.35f,.32f,.12f);
        var k=kinds[last]; var item=stage.items[last];
        var n=item.rotation*k.normal;
        float f=Mathf.Clamp01(Facing); bool found=done(last);
        glint.position=item.TransformPoint(k.at)+n*.012f+(ct.position-item.position).normalized*.02f;
        glint.rotation=ct.rotation;
        glint.localScale=V.one*k.radius*2.6f;
        glintGlow.SetColor("_Color",found?Color.black:new Color(.9f,.65f,.18f)*f*f*(.55f+.45f*Mathf.Sin(age*6)));
        if(!found && f>.6f && Random.value<dt*6) PaintedStage.Burst(stage.glitter,glint.position+Random.insideUnitSphere*k.radius*.7f,1);
    }
}
}
