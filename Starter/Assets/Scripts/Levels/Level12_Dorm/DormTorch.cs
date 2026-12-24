using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level12_Dorm
{
/// 右手的塑膠手電筒。按住才亮，一圈白亮的光斑加外圈微光；機身三顆燈號就是電量。
/// 光圈中心照到紙鬼才算數，強光閃是一瞬間很亮、很寬的閃光。
internal sealed class DormTorch : MonoBehaviour
{
    internal const float Half=15, FlashHalf=42;
    /// 觸控：光圈照得寬一點，手指不必瞄得那麼準。
    static float Reach => CampusCore.Thumbs.Pick(1,1.3f);
    internal float Beam { get; private set; }
    Light hot, spill;
    Transform hand, cone;
    Material coneGlow, lens;
    readonly Material[] leds=new Material[3];
    Mesh coneMesh;
    V sway, kick;
    float flash, age;

    internal void Build(DormRoom room,Transform eye)
    {
        transform.SetParent(eye,false);
        hand=new GameObject("Hand").transform; hand.SetParent(transform,false); hand.localScale=V.one*.72f;
        // the torch was modelled around the origin, so every part keeps its offset from it
        Transform Part(string n)
        {
            var p=room.Take(n); var off=room.transform.InverseTransformPoint(p.position);
            p.SetParent(hand,false); p.localPosition=off; p.localRotation=Quaternion.identity;
            PaintedStage.Shadows(p,false); return p;
        }
        Part("Torch"); Part("Torch_Hand");
        Material Glowing(Transform p) { var m=room.Own(room.Paint("LibGlow")); foreach(var r in p.GetComponentsInChildren<Renderer>()) r.sharedMaterial=m; return m; }
        lens=Glowing(Part("Torch_Lens"));
        for(int i=0;i<3;i++) leds[i]=Glowing(Part($"Torch_Led{i}"));
        foreach(var r in hand.GetComponentsInChildren<Renderer>())
        {
            var m=r.sharedMaterials;
            for(int i=0;i<m.Length;i++) if(m[i].GetFloat("_Emit")<.5f) { m[i]=room.Own(m[i]); m[i].SetColor("_Tint",new Color(.9f,.9f,.95f)); }
            r.sharedMaterials=m;
        }
        hot=room.Lamp("Torch hot",LightType.Spot,new(.17f,-.15f,.40f),new Color(1,.95f,.84f),0,11,transform);
        hot.transform.localRotation=Quaternion.LookRotation(new V(-.17f,.15f,7));
        hot.shadowNearPlane=.2f; hot.shadowStrength=.9f;
        PaintedStage.Sharp(hot);
        spill=room.Lamp("Torch spill",LightType.Spot,new(.17f,-.15f,.40f),new Color(1,.90f,.74f),0,7,transform);
        spill.transform.localRotation=hot.transform.localRotation;
        spill.spotAngle=74; spill.innerSpotAngle=36;
        // the faint beam in the air
        const int n=24;
        var v=new V[(n+1)*2]; var u=new Vector2[v.Length]; var c=new Color[v.Length]; var t=new int[n*6];
        for(int i=0;i<=n;i++)
        {
            float a=i*Mathf.PI*2/n; var d=new V(Mathf.Cos(a),Mathf.Sin(a),0);
            v[i]=d*.03f; v[i+n+1]=d*1.35f+V.forward*5;
            u[i]=new(i/(float)n,0); u[i+n+1]=new(i/(float)n,1); c[i]=c[i+n+1]=Color.white;
            if(i<n) { int k=i*6; t[k]=i; t[k+1]=t[k+3]=i+n+1; t[k+2]=t[k+5]=i+1; t[k+4]=i+n+2; }
        }
        coneMesh=new Mesh{name="Torch cone",vertices=v,uv=u,colors=c,triangles=t}; coneMesh.RecalculateNormals(); coneMesh.bounds=new Bounds(V.forward*2.5f,V.one*8);
        coneGlow=room.Glow(2,Color.black);
        cone=room.Card("Cone",coneMesh,coneGlow,transform).transform;
        cone.localPosition=new(.17f,-.15f,.40f); cone.localRotation=hot.transform.localRotation;
    }

    /// on: 這一格是否亮著。low: 電量 0..1。dead: 沒電閃爍中。
    internal float near=3;   // how far the beam lands; close things get a dimmer pool so they never burn white

    internal void Tick(bool on,float battery,bool dead,Vector2 look,float dt)
    {
        float close=Mathf.Clamp(near/3.2f,.3f,1); close*=close;
        age+=dt;
        Beam=Mathf.MoveTowards(Beam,on?1:0,dt*(on?18:12));
        flash=Mathf.MoveTowards(flash,0,dt*3.2f);
        float flicker=battery<.15f && on?(Mathf.PerlinNoise(age*18,0)>.35f?1:.45f):1;
        float b=Beam*flicker;
        hot.spotAngle=Mathf.Lerp(34*Reach,90,flash); hot.innerSpotAngle=Mathf.Lerp(6,40,flash);
        // a soft warm pool, not a white-out: the paper ghosts must stay readable in the middle of it
        hot.intensity=b*11*close+flash*60;
        spill.intensity=b*2.6f*Mathf.Lerp(.5f,1,close)+flash*14;
        coneGlow.SetColor("_Color",new Color(.30f,.27f,.20f)*b+new Color(.6f,.55f,.5f)*flash);
        lens.SetFloat("_Emit",.2f+3.0f*b+4*flash);
        for(int i=0;i<3;i++)
        {
            bool lit=battery>i/3f+.02f || i==0 && battery>.01f;
            var col=battery>.5f?new Color(.35f,1,.45f):battery>.2f?new Color(1,.85f,.25f):new Color(1,.28f,.22f);
            if(dead) { lit=i==0 && Mathf.Repeat(age*4,1)<.5f; col=new Color(1,.2f,.2f); }
            else if(battery<.2f && i==0) lit&=Mathf.Repeat(age*3,1)<.6f;
            leds[i].SetFloat("_Emit",lit?2.2f:.05f); leds[i].SetColor("_Tint",lit?col:new Color(.25f,.25f,.28f));
        }
        sway=V.Lerp(sway,new V(-look.x,-look.y,0)*.0004f,1-Mathf.Exp(-12*dt));
        sway=V.ClampMagnitude(sway,.03f);
        kick=V.Lerp(kick,on?new V(-.008f,.01f,.02f):V.zero,1-Mathf.Exp(-10*dt));
        hand.localPosition=new V(.17f,-.16f,.33f)+sway+kick+new V(0,Mathf.Sin(age*1.4f)*.002f,0)-V.forward*.03f*flash;
        hand.localRotation=Quaternion.Euler(-3-sway.y*200,-6+sway.x*240,-8-sway.x*260);
    }

    internal void Flash() => flash=1;
    internal float Flashing => flash;

    /// 光圈中心是否落在目標上（目標半徑換成角度加進去）。
    internal bool Hits(V world,float radius,float half=Half)
    {
        var d=world-transform.position; float dist=d.magnitude;
        if(dist<.05f) return true;
        float extra=Mathf.Atan2(radius,dist)*Mathf.Rad2Deg;
        return V.Angle(transform.forward,d)<half*(half<FlashHalf?Reach:1)+extra;
    }

    void OnDestroy() { if(coneMesh) Destroy(coneMesh); }
}
}
