using System.Collections.Generic;
using UnityEngine;

namespace MingChuan.Level08_Tech
{
/// 手上的磁吸槍與磁束。張力看三處：光束顏色與抖動、槍背的錶、槍口的光。
internal sealed class MagnetGun : MonoBehaviour
{
    internal Beam beam;
    internal Vector3 end;           // 世界座標，磁束的另一端
    internal float tension, strain; // 0..1
    internal int pole;              // 0 紅 N、1 藍 S
    internal Transform muzzle;
    Transform gun, coil, needle, dial, red, blue;
    Material tank, light_;
    readonly List<Material> mats=new();
    Light glow;
    Mesh mesh;
    Vector3 sway, kick, bendNow, lastEnd;
    float reach, coilSpin, needleNow, snapAge=9, stride, hum;
    Camera eye;
    Transform space;
    readonly List<Vector3> v=new(); readonly List<Color> c=new(); readonly List<Vector2> u=new(); readonly List<int> t=new();

    internal void Build(TechLab lab,Camera cam)
    {
        eye=cam;
        transform.SetParent(cam.transform,false);
        gun=new GameObject("Magnet gun").transform;
        gun.SetParent(transform,false);
        gun.localScale=Vector3.one*.50f;
        foreach(var n in new[]{"Gun_Body","Gun_Tank","Gun_Coil","Gun_Magnet","Gun_MagnetS","Gun_HandR","Gun_HandL","Gun_Needle"})
        {
            var p=lab.Take(n);
            var at=p.localPosition;
            p.SetParent(gun,false);
            p.localPosition=at;
            PaintedStage.Shadows(p,false);
            foreach(var r in p.GetComponentsInChildren<Renderer>())
            {
                var m=r.sharedMaterials;
                for(int i=0;i<m.Length;i++)
                {
                    m[i]=lab.Own(m[i]);
                    m[i].SetColor("_Tint",new Color(.86f,.86f,.92f));
                    if(m[i].GetFloat("_Emit")>1) { tank=m[i]; }
                    else mats.Add(m[i]);
                }
                r.sharedMaterials=m;
            }
            if(n=="Gun_Coil") coil=p;
            if(n=="Gun_Needle") needle=p;
            if(n=="Gun_Magnet") red=p;
            if(n=="Gun_MagnetS") blue=p;
        }
        // 錶面朝向玩家，指針在錶面上轉。
        var axis=new Vector3(0,.53f,-.85f).normalized;
        dial=new GameObject("Dial").transform;
        dial.SetParent(gun,false);
        dial.localPosition=new Vector3(0,.13f,-.26f)+axis*.036f;
        dial.localRotation=Quaternion.LookRotation(-axis,Vector3.up);
        var face=lab.Own(lab.Paint("LibDial")); face.SetFloat("_Emit",.55f); face.SetFloat("_Spec",.6f);
        lab.Card("Dial face",lab.Square(.232f),face,dial);
        needle.SetParent(dial,false);
        needle.localPosition=new(0,0,-.006f);
        muzzle=new GameObject("Muzzle").transform;
        muzzle.SetParent(gun,false);
        muzzle.localPosition=new(0,0,1.30f);
        glow=lab.Lamp("Muzzle light",LightType.Point,Vector3.zero,Color.cyan,0,4.5f,muzzle);
        mesh=new Mesh{name="Beam"};
        mesh.MarkDynamic();
        light_=lab.Glow(9,Color.white);
        space=lab.Card("Beam",mesh,light_,lab.transform).transform;
        space.GetComponent<MeshRenderer>().allowOcclusionWhenDynamic=false;
    }

    internal static Color Pole(int p) => p==0?new Color(1,.30f,.22f):new Color(.26f,.52f,1);
    internal static Color Tone(float k)
    {
        // 鬆是青色，好施力是金色，快斷是紅色。
        return k<.34f?Color.Lerp(new Color(.25f,.85f,1),new Color(.55f,.95f,1),k/.34f):k<.74f?Color.Lerp(new Color(1,.86f,.42f),new Color(1,.62f,.18f),(k-.34f)/.4f):Color.Lerp(new Color(1,.42f,.18f),new Color(1,.12f,.12f),(k-.74f)/.26f);
    }

    internal void Kick(float k) => kick+=new Vector3(0,.01f,-.05f)*k;

    internal bool Away { set { if(gun.gameObject.activeSelf==value) gun.gameObject.SetActive(!value); } }
    internal void Tick(float dt,Vector2 look,bool walking)
    {
        float tm=Time.time;
        snapAge+=dt;
        bool tug=beam==Beam.Hooked, moving=beam is Beam.Haul or Beam.Shove or Beam.Zip, on=tug || moving || beam==Beam.Carry || beam==Beam.Seek;
        // 換極時磁鐵翻半圈，翻到側面才換顏色
        turn=Mathf.MoveTowards(turn,pole,dt*6); red.gameObject.SetActive(turn<.5f); blue.gameObject.SetActive(turn>=.5f); red.localRotation=Quaternion.Euler(0,0,turn*180); blue.localRotation=Quaternion.Euler(0,0,(turn-1)*180);
        reach=Mathf.MoveTowards(reach,on?1:0,dt*(on?8:6));
        // 指針會被張力推著跑，快斷時發抖。
        needleNow=Mathf.Lerp(needleNow,tug||moving?tension:beam==Beam.Carry?.2f:0,1-Mathf.Exp(-9*dt));
        float wob=beam==Beam.Hooked?(strain*.06f+.01f)*Mathf.Sin(tm*55):0;
        needle.localRotation=Quaternion.Euler(0,0,120-240*Mathf.Clamp01(needleNow+wob));
        coilSpin+=dt*(tug||moving?300+900*tension:beam==Beam.Seek?600:40)*(beam==Beam.Shove?-1:1);
        coil.localRotation=Quaternion.Euler(0,0,coilSpin);
        Color tint=Pole(pole), col=tug?Tone(tension):tint;
        if(beam==Beam.Hooked && strain>.35f && Mathf.Sin(tm*38)>0) col=Color.Lerp(col,Color.white,.4f);
        tank.SetColor("_Tint",tug?col:tint);
        tank.SetFloat("_Emit",1.4f+(beam==Beam.Hooked?1.8f*tension:0)+(beam==Beam.Seek?1:0));
        glow.color=tug?col:tint;
        glow.intensity=Mathf.Lerp(glow.intensity,tug||moving?2.2f+3*tension:beam==Beam.Seek?1.6f:beam==Beam.Carry?1.2f:.15f,1-Mathf.Exp(-12*dt));
        // 槍被磁束往前拖，張力越大抖得越兇。
        if(walking) stride+=dt*9;
        Vector3 pull=Vector3.zero;
        if(tug||moving)
        {
            var d=transform.InverseTransformDirection(end-muzzle.position).normalized;
            pull=new Vector3(d.x*.02f,d.y*.012f,beam==Beam.Shove?-.05f:.035f)*Mathf.Max(tension,moving?.5f:0)+Random.insideUnitSphere*(.004f+.012f*strain)*tension;
        }
        sway=Vector3.Lerp(sway,new Vector3(-look.x,-look.y,0)*.0004f,1-Mathf.Exp(-12*dt));
        sway=Vector3.ClampMagnitude(sway,.03f);
        kick=Vector3.Lerp(kick,Vector3.zero,1-Mathf.Exp(-10*dt));
        float bob=walking?.008f:.0015f;
        gun.localPosition=new Vector3(.205f,-.245f,.40f)+sway+kick+pull+new Vector3(Mathf.Sin(stride*.5f)*bob,-Mathf.Abs(Mathf.Cos(stride*.5f))*bob+Mathf.Sin(tm*1.7f)*.0015f,0);
        gun.localRotation=Quaternion.Euler(-3-sway.y*200+kick.z*60,-6+sway.x*240,-4-sway.x*240+(beam==Beam.Hooked?6*Mathf.Sin(tm*7)*tension:0));
        Draw(dt,col,tint);
    }

    readonly List<(Vector3,Vector3)> helpers=new();
    /// 修好的機器人幫忙拉時的金色細光束，只畫這一幀。
    internal void Helper(Vector3 a,Vector3 b) => helpers.Add((a,b));

    internal void Snap() { snapAge=0; lastEnd=end; beam=Beam.Snap; }

    float turn;
    void Draw(float dt,Color col,Color tint)
    {
        v.Clear(); c.Clear(); u.Clear(); t.Clear();
        Vector3 a=muzzle.position, b=end, cam=eye.transform.position;
        float tm=Time.time;
        if(beam==Beam.Snap)
        {
            // 斷掉的磁束甩一下縮回槍口。
            float k=Mathf.Clamp01(snapAge/.28f);
            if(k<1)
            {
                b=Vector3.Lerp(lastEnd,a,k*k);
                Strip(a,b,Vector3.up*.6f*(1-k)+eye.transform.right*.8f*Mathf.Sin(k*9),.06f,new Color(1,.3f,.2f)*(1-k),cam,18,0,0,0);
            }
        }
        else if(reach>.01f)
        {
            if(beam==Beam.Seek) b=a+eye.transform.forward*(2.6f+.5f*Mathf.Sin(tm*17));
            b=Vector3.Lerp(a,b,reach);
            float len=(b-a).magnitude;
            // 磁束有重量，張力小時下垂，橫向拖動時彎。
            Vector3 lateral=beam==Beam.Hooked?(b-lastEnd)/Mathf.Max(dt,1e-4f):Vector3.zero;
            lastEnd=b;
            bool moving=beam is Beam.Haul or Beam.Shove or Beam.Zip; float slack=beam==Beam.Hooked?1-tension:moving?.15f:.6f;
            Vector3 bend=-Vector3.up*len*.10f*slack-Vector3.ProjectOnPlane(lateral,(b-a).normalized)*.05f*len/6;
            bendNow=Vector3.Lerp(bendNow,Vector3.ClampMagnitude(bend,1.2f),1-Mathf.Exp(-8*dt));
            float jitter=beam==Beam.Seek?.10f:beam==Beam.Hooked?.02f+.07f*tension+.12f*strain:.01f;
            float hot=beam==Beam.Hooked?1+tension*1.6f:moving?1.25f:beam==Beam.Seek?.8f:.6f; if(moving) jitter=.05f; bool shove=beam==Beam.Shove;
            Strip(a,b,bendNow,shove?.42f:.30f,col*.22f*hot,cam,28,jitter*.4f,0,0);
            Strip(a,b,bendNow,moving?.045f:.055f,Color.Lerp(col,Color.white,moving?.25f:.35f)*(moving?.55f:.8f)*hot,cam,28,jitter*.5f,0,0);
            // 繞著主線的兩股是極性的顏色；推的時候往外轉、越遠越散，吸的時候往回收
            for(int k=0;k<2;k++) Strip(a,b,bendNow,.030f,(beam==Beam.Hooked&&strain>.5f?col:tint)*(moving?1.15f:1.0f)*hot,cam,28,jitter,shove?.16f:.075f+.03f*tension,k*Mathf.PI,shove?-1:1);
        }
        foreach(var (h0,h1) in helpers)
        {
            Strip(h0,h1,Vector3.up*.25f,.16f,new Color(1,.75f,.3f)*.35f,cam,20,.02f,0,0);
            Strip(h0,h1,Vector3.up*.25f,.035f,new Color(1,.9f,.6f)*1.6f,cam,20,.03f,0,0);
        }
        helpers.Clear();
        mesh.Clear();
        mesh.SetVertices(v); mesh.SetColors(c); mesh.SetUVs(0,u); mesh.SetTriangles(t,0);
        mesh.RecalculateBounds();
    }

    /// 一條朝向鏡頭的光帶。coil 大於 0 時繞著主線轉成螺旋。
    void Strip(Vector3 a,Vector3 b,Vector3 bend,float width,Color color,Vector3 cam,int n,float jitter,float coil,float phase,float way=1)
    {
        Vector3 mid=(a+b)*.5f+bend;
        Vector3 axis=(b-a).normalized, side0=Vector3.Cross(axis,Vector3.up).normalized; if(side0.sqrMagnitude<.1f) side0=Vector3.right;
        Vector3 up0=Vector3.Cross(side0,axis);
        float tm=Time.time;
        int start=v.Count;
        for(int i=0;i<=n;i++)
        {
            float s=i/(float)n, e=Mathf.Sin(Mathf.PI*s);
            Vector3 p=(1-s)*(1-s)*a+2*(1-s)*s*mid+s*s*b;
            if(coil>0) { float w=s*(b-a).magnitude*4.5f+tm*22*way+phase; if(way<0) e=Mathf.Sqrt(s)*(1-s*s*s*s); p+=(side0*Mathf.Cos(w)+up0*Mathf.Sin(w))*coil*e; }
            if(jitter>0) p+=(side0*(Mathf.PerlinNoise(s*9-tm*13,phase)-.5f)+up0*(Mathf.PerlinNoise(s*9+3,tm*13+phase)-.5f))*jitter*2*e;
            Vector3 d=Vector3.Lerp(mid-a,b-mid,s).normalized;
            Vector3 side=Vector3.Cross(d,(cam-p).normalized).normalized*width*(.55f+.45f*e)*(s<.06f?s/.06f*.6f+.4f:1);
            var k=color; k.a=Mathf.Clamp01(s*12)*Mathf.Clamp01((1-s)*16);
            v.Add(space.InverseTransformPoint(p-side)); v.Add(space.InverseTransformPoint(p+side)); c.Add(k); c.Add(k); u.Add(new(s,0)); u.Add(new(s,1));
            if(i<n) { int o=start+i*2; t.Add(o); t.Add(o+1); t.Add(o+3); t.Add(o); t.Add(o+3); t.Add(o+2); }
        }
    }

    void OnDestroy() { if(mesh) Destroy(mesh); }
}
}
