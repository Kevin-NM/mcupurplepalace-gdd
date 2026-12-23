using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;
using C = UnityEngine.Vector3Int;

namespace MingChuan.Level13_Moving
{
/// 一件家當的本體：擺在墊子上、拿在手上、往下掉、躺在箱子裡。
/// 外層支點放在「底面中心」負責位置與壓扁回彈，內層負責三軸轉向，兩者分開所以轉向時不會歪斜。
internal sealed class PackItem : MonoBehaviour
{
    internal enum Where { Home, Toss, Held, Falling, Packed, Slide }
    internal Thing thing;
    internal int id;
    internal Where where;
    internal Quaternion turn;                 // 目前父物件座標裡的目標轉向（90 度的倍數）
    internal Quaternion wish;                 // 玩家上次轉成的樣子（畫面座標），再拿起來時沿用
    internal C[] shape;                       // 轉好的格子
    internal V goal;                          // 底面中心的目標位置（父物件座標）
    Transform body, fish, puffy, thin;
    V middle;                                 // 模型座標裡的外框中心
    internal bool flat;                       // 軟的東西被壓扁了
    internal bool tucked;                     // 塞在別的東西裡面，只露出一點點
    internal float sway;                      // 車子晃的時候跟著歪
    float squash, speed, fallTime, fallLength, tossAge, tossLength, swim, glow, glowNow, shake;
    V fallFrom, tossFrom; bool swayed;
    System.Action landed;
    readonly List<Renderer> skins=new();
    readonly MaterialPropertyBlock block=new();
    static readonly int Emit=Shader.PropertyToID("_Emit");
    internal float lift;                      // 被滑鼠指到時微微浮起

    internal void Build(MovingYard yard,Thing t,int index)
    {
        thing=t; id=index;
        body=new GameObject("Turn").transform; body.SetParent(transform,false);
        void Add(string n) { var p=yard.Copy(n,body); p.localPosition=V.zero; p.localRotation=Quaternion.identity; if(n.EndsWith("Fish")) fish=p; }
        Add(t.model);
        if(t.model=="FishBowl")
        {
            Add("FishBowl_Fish"); Add("FishBowl_Rim"); Add("FishBowl_Glass");
            foreach(var r in body.GetComponentsInChildren<Renderer>()) if(r.name.StartsWith("FishBowl_Glass")) { r.sharedMaterial=yard.glass; r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; }
        }
        if(t.soft) { puffy=body.GetChild(0); Add(t.model+"_Flat"); thin=body.GetChild(1); }
        foreach(var r in body.GetComponentsInChildren<Renderer>(true)) if(r.sharedMaterial!=yard.glass) skins.Add(r);
        if(thin) thin.gameObject.SetActive(false);
        C low=t.cells[0], high=low;
        foreach(var c in t.cells) { low=C.Min(low,c); high=C.Max(high,c); }
        middle=(V)(low+high)*.5f*Cell;
        turn=wish=t.pose; Shape(); body.localRotation=turn; Seat();
    }

    internal const float Cell=.4f;
    void Shape() { shape=PackGrid.Turn(thing.cells,turn); if(flat) shape=System.Array.FindAll(shape,c => c.y==0); }
    /// 被重的東西壓扁，或是彈回來。
    internal void Press(bool on)
    {
        if(!thin || flat==on) return;
        flat=on; Shape(); puffy.gameObject.SetActive(!on); thin.gameObject.SetActive(on); Bounce(on?.9f:-1.1f);
    }
    internal V Size => (V)PackGrid.Size(shape)*Cell;
    internal bool Tipped => thing.upright && (turn*V.up).y<.9f;
    internal V Center => transform.position+transform.up*Size.y*.5f;
    void Seat()
    {
        if(flat) { body.localRotation=Quaternion.identity; body.localPosition=V.up*(Cell*.5f)-new V(middle.x,0,middle.z); return; }
        body.localPosition=V.up*(Size.y*.5f)-body.localRotation*middle;
    }

    internal void Turn(Quaternion q) { turn=q; Shape(); }
    /// 在滑梯上排隊，或是直接擺在某個地方。
    internal void Queue(V at,bool now=false) { where=Where.Slide; goal=at; if(now) transform.localPosition=at; }
    internal void Rest(V at) { where=Where.Packed; goal=at; transform.localPosition=at; transform.localRotation=Quaternion.identity; landed=null; squash=speed=0; body.gameObject.SetActive(true); }

    /// 換父物件但外觀不動，轉向改用新父物件的座標表示。
    internal void Adopt(Transform parent)
    {
        var look=body.rotation; var spot=transform.position;
        transform.SetParent(parent,false);
        transform.localRotation=Quaternion.identity; transform.position=spot; body.rotation=look;
    }

    /// 真的往下掉：越掉越快，落地時呼叫 done。
    internal void Fall(V to,System.Action done)
    {
        where=Where.Falling; goal=to; fallFrom=new V(to.x,Mathf.Max(transform.localPosition.y,to.y+.05f),to.z); fallTime=0; landed=done;
        fallLength=Mathf.Clamp(Mathf.Sqrt((fallFrom.y-to.y)*2/38f),.06f,.22f);
        body.localRotation=turn; lift=0;
    }

    /// 拋物線飛到定位。
    internal void Toss(V to,float delay,System.Action done=null) { where=Where.Toss; goal=to; tossFrom=transform.localPosition; tossAge=-delay; tossLength=.42f+.05f*V.Distance(tossFrom,to); landed=done; lift=0; }
    internal void SnapHome(V to) { where=Where.Home; goal=to; transform.localPosition=to; body.gameObject.SetActive(true); body.localRotation=turn; Seat(); landed=null; squash=speed=0; }

    internal void Bounce(float k) => speed-=k*9;
    internal void Shake() => shake=.35f;
    internal void Glow(float k) => glow=k;
    /// 立刻到定位（把上一件放完才開始下一步時用）。
    internal void Finish() { if(where==Where.Falling || where==Where.Toss) { transform.localPosition=goal; var d=landed; landed=null; body.gameObject.SetActive(true); where=where==Where.Falling?Where.Packed:Where.Home; body.localRotation=turn; d?.Invoke(); } }

    internal void Tick(float dt)
    {
        speed+=(-330*squash-15*speed)*dt; squash=Mathf.Clamp(squash+speed*dt,-.30f,.24f);
        shake=Mathf.Max(0,shake-dt); swim+=dt;
        float ease=1-Mathf.Exp(-20*dt);
        var p=transform.localPosition;
        switch(where)
        {
            case Where.Held: p=V.Lerp(p,goal,1-Mathf.Exp(-24*dt)); break;
            case Where.Home: case Where.Packed: p=V.Lerp(p,goal+V.up*lift,ease); break;
            case Where.Slide: p=V.MoveTowards(p,goal,dt*2.6f); break;
            case Where.Falling:
                fallTime+=dt;
                float k=Mathf.Clamp01(fallTime/fallLength); p=V.Lerp(fallFrom,goal,k*k);
                if(k>=1) { p=goal; where=Where.Packed; Bounce(.42f+.35f*thing.weight); var d=landed; landed=null; d?.Invoke(); }
                break;
            case Where.Toss:
                tossAge+=dt; body.gameObject.SetActive(tossAge>=0);
                if(tossAge<0) break;
                float u=Mathf.Clamp01(tossAge/tossLength);
                p=V.Lerp(tossFrom,goal,u)+V.up*(4*u*(1-u)*(.9f+.25f*Mathf.Abs(tossFrom.x-goal.x)));
                if(u>=1) { p=goal; where=Where.Home; Bounce(.5f); var d=landed; landed=null; d?.Invoke(); }
                break;
        }
        transform.localPosition=p;
        if(sway!=0 || swayed) { transform.localRotation=Quaternion.Euler(0,0,-13*sway); transform.localPosition=p+V.right*(sway*(.05f+.16f*p.y)); swayed=sway!=0; }
        body.localRotation=Quaternion.Slerp(body.localRotation,turn,1-Mathf.Exp(-18*dt));
        Seat();
        // 轉到一半時角會低於底面，先往上讓開，看起來就是用手翻的
        float off=Quaternion.Angle(body.localRotation,turn)/90; body.localPosition+=V.up*(.10f*Mathf.Sin(Mathf.Clamp01(off)*Mathf.PI))+V.right*(shake>0?Mathf.Sin(shake*70)*.03f:0);
        transform.localScale=new V(1-squash*.5f,1+squash,1-squash*.5f)*(tucked?.66f:1);
        if(fish) { fish.localPosition=new V(Mathf.Sin(swim*1.3f)*.045f,Mathf.Sin(swim*2.1f)*.025f,Mathf.Cos(swim*1.3f)*.03f); fish.localRotation=Quaternion.Euler(0,Mathf.Cos(swim*1.3f)>0?180+12*Mathf.Sin(swim*9):12*Mathf.Sin(swim*9),0); }
        glowNow=Mathf.MoveTowards(glowNow,glow,dt*3);
        foreach(var r in skins) { if(glowNow<=.001f) { r.SetPropertyBlock(null); continue; } block.SetFloat(Emit,glowNow); r.SetPropertyBlock(block); }
    }

    /// 滑鼠射線有沒有碰到這件家當（用它佔的格子判定，跟看到的形狀一致）。
    internal bool Hit(Ray world,out float distance)
    {
        distance=float.MaxValue; if(where==Where.Slide) return false;
        var o=transform.InverseTransformPoint(world.origin); var d=transform.InverseTransformDirection(world.direction);
        var s=PackGrid.Size(shape); var corner=new V(-s.x*.5f,0,-s.z*.5f)*Cell;
        foreach(var c in shape)
        {
            var b=new Bounds(corner+((V)c+V.one*.5f)*Cell,V.one*Cell*(tucked?1.6f:.96f));
            if(b.IntersectRay(new Ray(o,d),out float t) && t<distance) distance=t;
        }
        return distance<float.MaxValue;
    }
}
}
