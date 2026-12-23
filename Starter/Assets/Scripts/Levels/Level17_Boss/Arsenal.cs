using System.Collections.Generic;
using TMPro;
using UnityEngine;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;

namespace MingChuan.Level17_FinalBoss
{
/// 把 Duel 裡的判定畫出來：落點、紙浪、鉛筆、死線、大印章，還有可以打回去的金球。判定在哪裡，畫面就在哪裡。
internal sealed class Arsenal : MonoBehaviour
{
    sealed class Show { internal Hazard h; internal GameObject root; internal Transform thing, mark, lane; internal Mesh wave; internal V from, spin; internal bool boom; internal Material tone, track; internal float gone; }
    readonly List<Show> live=new(); GateStage stage; ExamBeast beast; GateSounds sound; internal float quake;
    readonly List<(GameObject g,Material m,float born)> ink=new(); int inkNext; float age;
    internal Transform gold, cue, spot, spotRing; Material cueMat, goldGlow, spotMat; TrailRenderer trail, trail2;
    Mesh flat, unit; static readonly Color Danger=new(1.0f,.10f,.20f,1), Tide=new(.72f,.30f,1.05f,1), Bell=new(1.0f,.62f,.16f,1), Red=new(1.1f,.10f,.16f,1);

    internal void Build(GateStage s,ExamBeast b,GateSounds a)
    {
        stage=s; beast=b; sound=a; flat=s.Flat(2); unit=s.Square(1);
        for(int i=0;i<10;i++) { var m=s.Show(7,new Color(.72f,.05f,.08f,.9f),"LibRedPen",-2,2901); var g=s.Card("Ink",flat,m,transform); g.SetActive(false); ink.Add((g,m,-99)); }
        gold=s.Copy("GoldBall",transform); goldGlow=s.Own(s.Paint("LibShiny")); goldGlow.SetFloat("_Emit",.55f); gold.GetComponentInChildren<Renderer>().sharedMaterial=goldGlow;
        s.Card("Shine",s.Square(3.4f),s.Show(11,new Color(1.5f,.95f,.25f,.8f)),gold);
        trail=Trail(gold,new Color(1.6f,1.0f,.25f,1),.95f,.30f);
        cueMat=s.Show(8,new Color(1.5f,1.1f,.35f,1),null,0,3010); cueMat.SetFloat("_ZTest",8); cue=s.Card("Timing",unit,cueMat,transform).transform;
        spotMat=s.Show(0,new Color(1.6f,1.1f,.3f,.9f),"LibLockOn",0,3011); spotMat.SetFloat("_ZTest",8); spot=s.Card("Where to aim",unit,spotMat,transform).transform;
        GoldAway(); spot.gameObject.SetActive(false);
    }
    internal TrailRenderer Trail(Transform on,Color c,float width,float time)
    {
        var t=on.gameObject.AddComponent<TrailRenderer>(); t.sharedMaterial=stage.Show(9,c); t.sharedMaterial.SetFloat("_Glow",.7f); t.time=time; t.startWidth=width; t.endWidth=0; t.minVertexDistance=.12f; t.startColor=Color.white; t.endColor=new Color(1,1,1,0); t.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; return t;
    }

    // ---------------- 每種招式的樣子 ----------------
    Show Make(Hazard h)
    {
        var s=new Show{h=h,root=new GameObject(h.look.ToString())}; s.root.transform.SetParent(transform,false); s.spin=Random.insideUnitSphere*420;
        if(h.shape==Shape.Disc)
        {
            s.tone=stage.Show(1,Danger,null,-1,2902); s.mark=stage.Card("Landing",flat,s.tone,s.root.transform).transform;
            s.thing=stage.Copy(h.look==Look.Ball?"PaperBall":h.look==Look.Stamp?"Stamp":"Scrap"+(h.id%4),s.root.transform);
            int hand=h.id%2; s.from=h.look==Look.Ball?beast.HandPoint(h.id%2):h.look==Look.Stamp?beast.HandPoint(hand):new V(h.x+Random.Range(-3f,3f),22,h.z+4);
            if(h.look==Look.Ball) { s.thing.localScale=V.one*1.45f; sound.At("toss",h.x,.5f,Random.Range(.92f,1.1f)); stage.Burst(stage.puff,s.from,3); }
            if(h.look==Look.Stamp) { int k=beast.press[0]==null?0:beast.press[1]==null?1:h.id%2; beast.press[k]=h; s.gone=k; sound.At("inkpad",h.x,.7f); }
            if(h.look==Look.Sheet) s.thing.localScale=V.one*4.0f;
        }
        else if(h.shape==Shape.Ring)
        {
            s.tone=stage.Show(2,h.look==Look.Bell?Bell:Tide,null,0,3003); s.wave=stage.Mine(new Mesh{name="Wave"}); s.wave.MarkDynamic(); stage.Card("Wave",s.wave,s.tone,s.root.transform);
            if(h.look==Look.Bell) sound.Play("alarm",.85f); else { sound.Play("slam",1); quake=Mathf.Max(quake,.55f); stage.Burst(stage.dust,new V(h.x-2,.4f,h.z-.6f),14,1.5f); stage.Burst(stage.dust,new V(h.x+2,.4f,h.z-.6f),14,1.5f); stage.Burst(stage.scraps,new V(h.x,.8f,h.z-1),16,2); }
        }
        else
        {
            bool line=h.look==Look.Line; s.track=stage.Show(5,line?Red:Danger,null,-1,2902); s.track.SetFloat("_Fill",7);
            float w=line?12.4f:h.span; s.lane=stage.Card("Lane",flat,s.track,s.root.transform).transform; s.lane.localScale=new V(w,1,12.8f); s.lane.localRotation=Q.Euler(0,h.sideways?(h.dir>0?90:-90):(h.dir>0?0:180),0); s.lane.localPosition=h.sideways?new V(0,.035f,h.z):new V(h.x,.035f,0);
            if(line)
            {
                s.tone=stage.Show(2,Red,null,0,3003); s.wave=stage.Mine(new Mesh{name="Line"}); s.thing=stage.Card("Line",s.wave,s.tone,s.root.transform).transform; Wall(s.wave); s.thing.localRotation=Q.Euler(0,h.sideways?90:0,0);
                var t=stage.Sign(s.thing,new V(0,.06f,h.dir>0?1.5f:-1.5f),new Vector2(24,2),13,new Color(1,.22f,.24f)); t.text="DEADLINE　死 線　DEADLINE"; t.fontStyle=FontStyles.Bold; t.transform.localRotation=Q.Euler(90,0,0); if(h.sideways) t.transform.localRotation=Q.Euler(90,h.dir>0?0:180,0);
                sound.At("draw",h.sideways?-h.dir*8:0,.8f);
            }
            else { s.thing=stage.Copy("Pencil",s.root.transform); s.thing.localScale=V.one*(h.span/3.35f); sound.At("roll",h.x,.8f); }
        }
        return s;
    }

    static void Wall(Mesh m)
    {
        const int n=32; var v=new V[(n+1)*3]; var uv=new Vector2[v.Length]; var t=new int[n*12];
        for(int k=0;k<=n;k++) { float x=(k/(float)n-.5f)*25; v[k*3]=new V(x,0,-.45f); v[k*3+1]=new V(x,.72f,0); v[k*3+2]=new V(x,0,.45f); for(int j=0;j<3;j++) uv[k*3+j]=new(k/(float)n,j==1?1:0); if(k==n) break; int q=k*12; Quad(t,q,k*3,k*3+3); Quad(t,q+6,k*3+1,k*3+4); }
        m.vertices=v; m.uv=uv; m.triangles=t; m.RecalculateNormals(); m.RecalculateBounds();
    }
    static void Quad(int[] t,int q,int a,int b) { t[q]=a; t[q+1]=a+1; t[q+2]=b; t[q+3]=b; t[q+4]=a+1; t[q+5]=b+1; }
    const int Seg=96; readonly V[] ringV=new V[(Seg+1)*3]; readonly Vector2[] ringU=new Vector2[(Seg+1)*3]; int[] ringT;
    void Circle(Mesh m,float x,float z,float r)
    {
        if(ringT==null) { ringT=new int[Seg*12]; for(int k=0;k<Seg;k++) { Quad(ringT,k*12,k*3,k*3+3); Quad(ringT,k*12+6,k*3+1,k*3+4); } }
        bool fresh=m.vertexCount==0; for(int k=0;k<=Seg;k++) { float a=k*Mathf.PI*2/Seg, c=Mathf.Cos(a), s=Mathf.Sin(a), h=.74f+.10f*Mathf.Sin(k*2.1f+age*14); ringV[k*3]=new V(x+c*Mathf.Max(0,r-.55f),.02f,z+s*Mathf.Max(0,r-.55f)); ringV[k*3+1]=new V(x+c*(r+.06f),h,z+s*(r+.06f)); ringV[k*3+2]=new V(x+c*(r+.32f),.02f,z+s*(r+.32f)); for(int j=0;j<3;j++) ringU[k*3+j]=new(k/(float)Seg,j==1?1:0); }
        m.vertices=ringV; if(fresh) { m.uv=ringU; m.triangles=ringT; m.bounds=new Bounds(V.zero,new V(90,10,90)); m.normals=new V[ringV.Length]; }
    }

    internal void Stain(int tile,V at,float size,float turn)
    {
        var (g,m,_)=ink[inkNext]; g.SetActive(true); g.transform.localPosition=new V(at.x,.045f+.002f*inkNext,at.z); g.transform.localScale=V.one*size; g.transform.localRotation=Q.Euler(0,turn,0); m.SetVector("_BaseMap_ST",new Vector4(.25f,.25f,tile%4*.25f,1-(tile/4+1)*.25f)); ink[inkNext]=(g,m,age); inkNext=(inkNext+1)%ink.Count;
    }

    internal void Clear() { foreach(var s in live) Drop(s); live.Clear(); beast.press[0]=beast.press[1]=null; GoldAway(); Aim(null); foreach(var (g,_,_) in ink) g.SetActive(false); }
    static void Drop(Show s) { Destroy(s.root); if(s.wave) Destroy(s.wave); if(s.tone) Destroy(s.tone); if(s.track) Destroy(s.track); }

    internal void Tick(float dt,Duel duel)
    {
        age+=dt; foreach(var h in duel.hazards) if(!live.Exists(s=>s.h==h)) live.Add(Make(h));
        for(int i=0;i<live.Count;i++)
        {
            var s=live[i]; var h=s.h; if(h.dead || !duel.hazards.Contains(h)) { if(h.look==Look.Stamp) for(int k=0;k<2;k++) if(beast.press[k]==h) beast.press[k]=null; Drop(s); live.RemoveAt(i--); continue; }
            float f=h.Fill;
            if(h.shape==Shape.Disc)
            {
                s.mark.localPosition=new V(h.x,.05f+.0015f*(h.id%7),h.z); s.mark.localScale=new V(h.r,1,h.r); s.tone.SetFloat("_Fill",f); s.mark.gameObject.SetActive(!h.landed);
                if(!h.landed)
                {
                    if(h.look==Look.Ball) { s.thing.localPosition=V.Lerp(s.from,new V(h.x,.7f,h.z),f)+V.up*(7.5f*f*(1-f)); s.thing.localRotation=Q.Euler(s.spin*h.age); }
                    else if(h.look==Look.Stamp) s.thing.localPosition=beast.HandPoint((int)s.gone)-V.up*2.75f;
                    else { float q=Mathf.Clamp01((f-.45f)/.55f); s.thing.gameObject.SetActive(f>.45f); s.thing.localPosition=V.Lerp(new V(h.x,19,h.z+1),new V(h.x,.12f,h.z),q*q); s.thing.localRotation=Q.Euler(Mathf.Lerp(40,90,q),h.id*50+q*200,0); }
                }
                else
                {
                    if(!s.boom) Boom(s);
                    float g=(h.age-h.warn)/h.life; if(h.look==Look.Ball) s.thing.localScale=V.one*1.45f*Mathf.Clamp01(1-g*3); else if(h.look==Look.Stamp) s.thing.localPosition=new V(h.x,Mathf.Max(0,(g-.6f)*4),h.z); else { s.thing.localPosition=new V(h.x,.10f,h.z); s.thing.localScale=V.one*4.0f*Mathf.Clamp01((1-g)*3); }
                }
            }
            else if(h.shape==Shape.Ring) { Circle(s.wave,h.x,h.z,h.r); var c=h.look==Look.Bell?Bell:Tide; c.a=Mathf.Clamp01((h.reach-h.r)*.3f); s.tone.SetColor("_Color",c); }
            else
            {
                float front=h.Front, a=h.Live?Mathf.Clamp01(1-h.r/12f):.5f+.5f*f; var c=h.look==Look.Line?Red:Danger; c.a=a*(h.look==Look.Line?.50f:.80f); s.track.SetColor("_Color",c);
                if(h.look==Look.Line) { s.thing.localPosition=h.sideways?new V(front,0,0):new V(0,0,front); s.thing.localScale=new V(f,h.Live?1:.25f+.75f*f,1); var q=Red; q.a=h.Live?1:.35f+.6f*f; s.tone.SetColor("_Color",q); }
                else { float y=.55f*h.span/3.35f; s.thing.localPosition=new V(h.x,h.Live?y:Mathf.Lerp(3,y,f*f),front); s.thing.localRotation=Q.Euler(-h.r*110,0,0); if(!s.boom && h.Live) { s.boom=true; quake=Mathf.Max(quake,.25f); stage.Burst(stage.dust,new V(h.x,.3f,front),12,2); } }
            }
        }
        foreach(var (g,m,born) in ink) if(g.activeSelf) { float k=1-(age-born)/6f; if(k<=0) g.SetActive(false); else m.SetColor("_Color",new Color(.72f,.05f,.08f,.85f*Mathf.Clamp01(k*2))); }
        quake=Mathf.MoveTowards(quake,0,dt*1.7f);
    }
    void Boom(Show s)
    {
        s.boom=true; var h=s.h; var p=new V(h.x,.35f,h.z); bool big=h.look==Look.Stamp; quake=Mathf.Max(quake,big?.6f:.22f); stage.Burst(stage.dust,p,big?16:7,h.r*.5f); stage.Burst(stage.scraps,p,big?10:7,h.r*.3f);
        if(big) { sound.At("stamp",h.x,1); Stain(5,p,h.r*1.02f,Random.Range(-20f,20f)); } else if(h.look==Look.Ball) { sound.At("crumple",h.x,.7f,Random.Range(.9f,1.1f)); stage.Burst(stage.puff,p,5,.5f); } else sound.At("slap",h.x,.7f,Random.Range(.9f,1.15f));
    }

    // ---------------- 金球 ----------------
    internal void GoldAt(V p,float dt,bool hot) { if(!gold.gameObject.activeSelf) { gold.gameObject.SetActive(true); gold.localPosition=p; trail.Clear(); } gold.localPosition=p; gold.localRotation*=Q.Euler(520*dt,300*dt,0); gold.localScale=V.one*(hot?1.5f:1.25f); }
    internal void GoldAway() { gold.gameObject.SetActive(false); cue.gameObject.SetActive(false); }
    /// 收縮的時機圈：外圈縮到內圈就是最準的時候。
    internal void Cue(V at,Camera cam,float left,Grade now)
    {
        bool on=left>-Duel.Late*Duel.wide && left<1.0f; cue.gameObject.SetActive(on); if(!on) return; cue.localPosition=at; cue.rotation=cam.transform.rotation; float d=V.Distance(cue.position,cam.transform.position); cue.localScale=V.one*d*.40f; cueMat.SetFloat("_Fill",.34f+Mathf.Clamp01((left-.03f)/.95f)*.62f);
        cueMat.SetColor("_Color",now==Grade.Perfect?new Color(.7f,2.2f,1.2f,1):now==Grade.Good?new Color(1.9f,1.5f,.4f,1):new Color(1.35f,.85f,.25f,.85f));
    }
    /// 該瞄準的地方。
    internal void Aim(V? level,Camera cam=null) { spot.gameObject.SetActive(level!=null); if(level==null) return; spot.localPosition=level.Value; spot.rotation=cam.transform.rotation*Q.Euler(0,0,age*70); spot.localScale=V.one*V.Distance(spot.position,cam.transform.position)*(.115f+.012f*Mathf.Sin(age*8)); }
}
}
