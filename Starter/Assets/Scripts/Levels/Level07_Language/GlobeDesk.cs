using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using V3 = UnityEngine.Vector3;

namespace MingChuan.Level07_Language
{
/// 桌上的地球儀。拖曳有慣性，地標像立體書一樣朝玩家立起來。夜班會亮起晝夜，專機班會鋪上雪與花，轉機的航線是一條紅線。
internal sealed class GlobeDesk : MonoBehaviour
{
    internal const float Radius=.56f;
    readonly Transform[] pins=new Transform[8], marks=new Transform[8];
    readonly float[] grown=new float[8];
    internal int selected=-1, hover=-1;
    internal float yaw=-150, pitch=8;
    float yawSpeed, pitchSpeed, notch, pop=1;
    internal bool dragging;
    Transform ball, halo, sign;
    Material flag, ink;
    TMP_Text title;
    Transform night, snow, bloom, equator, thread, runaway;
    readonly Transform[] lamps=new Transform[8], beads=new Transform[34];
    Material nightInk, threadGlow;
    float nightNow, seasonNow, threadAge, runTime;
    internal float nightTo, seasonTo;
    internal bool northWinter=true;
    readonly System.Collections.Generic.List<int> route=new();
    CustomsStage stage;
    internal int hiding=-1;                      // 紫霧王躲在哪個地標後面，-1 是到處飛
    internal System.Action tick;

    internal static Vector3 Direction(int i)
    {
        float a=Atlas.nations[i].latitude*Mathf.Deg2Rad, b=Atlas.nations[i].longitude*Mathf.Deg2Rad;
        return new(Mathf.Cos(a)*Mathf.Cos(b),Mathf.Sin(a),Mathf.Cos(a)*Mathf.Sin(b));
    }

    internal void Build(CustomsStage owner)
    {
        stage=owner;
        transform.localPosition=new(1.84f,1.98f,.5f);
        var cradle=stage.Take("Cradle",transform); cradle.localPosition=Vector3.zero;
        ball=stage.Take("Globe",transform); ball.localPosition=Vector3.zero;
        for(int i=0;i<8;i++)
        {
            var d=Direction(i);
            pins[i]=stage.Take("Pin"+i,ball); pins[i].localPosition=d*(Radius-.004f); pins[i].localRotation=Quaternion.FromToRotation(Vector3.up,d);
            marks[i]=stage.Take("Spot"+i,transform);
            PaintedStage.Shadows(marks[i],true);
        }
        // 夜晚那一半是一層深藍色的墨，疊在地球儀上面；地標在晚上會點燈。
        night=stage.Copy("Globe",ball); night.localScale=Vector3.one*1.006f; nightInk=stage.Ink(1,Resources.Load<Texture2D>("LibGlobeNight"),new Color(1,1,1,0));
        foreach(var r in night.GetComponentsInChildren<Renderer>()) { r.sharedMaterial=nightInk; r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; }
        for(int i=0;i<8;i++) { lamps[i]=stage.Halo(transform,new Color(.55f,.40f,.12f)); lamps[i].gameObject.SetActive(false); }
        snow=stage.Take("GlobeSnow",ball); bloom=stage.Take("GlobeBloom",ball); equator=stage.Take("GlobeRing",ball);
        foreach(var t in new[]{snow,bloom,equator}) { t.localPosition=Vector3.zero; t.localScale=Vector3.zero; }
        threadGlow=stage.Glow(0,Color.black,Resources.Load<Texture2D>("LibStar"));
        thread=stage.Group("Thread",Vector3.zero,ball);
        for(int i=0;i<beads.Length;i++) beads[i]=stage.Card("Bead",stage.Square(.055f),threadGlow,thread).transform;
        runaway=stage.Group("Runaway",Vector3.zero,transform); stage.Copy("FogBody",runaway); stage.Copy("FogEyes",runaway); stage.Copy("FogGrin",runaway);
        runaway.gameObject.SetActive(false);
        halo=stage.Halo(transform,new Color(.55f,.36f,.08f));
        halo.localScale=Vector3.one*.5f;
        sign=stage.Take("Sign",transform);
        sign.localPosition=new(-.10f,-.78f,-.80f);
        var face=stage.Group("Face",new(0,.252f,-.022f),sign);
        face.localRotation=Quaternion.Euler(17.2f,0,0);
        flag=stage.Ink(1,null,Color.white);
        stage.Card("Flag",stage.Sheet(new(-.46f,-.125f,0),new(-.085f,-.125f,0),new(-.085f,.125f,0),new(-.46f,.125f,0)),flag,face);
        title=stage.Text3(face,new(.20f,0,-.004f),new(.52f,.30f),1.1f,new Color(.12f,.18f,.34f),Quaternion.identity);
        Show();
    }

    void Show()
    {
        if(selected<0) { flag.SetColor("_Color",new Color(1,1,1,0)); title.text="選擇\n目的地"; return; }
        var n=Atlas.nations[selected];
        flag.SetTexture("_BaseMap",Resources.Load<Texture2D>("LibNation"+selected));
        flag.SetColor("_Color",Color.white);
        title.text=route.Count>1?$"<size=72%>{Atlas.nations[route[0]].name}轉</size>\n{n.name}":$"{n.name}\n<size=70%><color=#B4622E>{n.code}</color></size>";
    }

    /// 依序選好的航點，最後一個是目的地。空的就是還沒選。
    internal void Route(System.Collections.Generic.IReadOnlyList<int> stops)
    {
        route.Clear(); route.AddRange(stops);
        selected=stops.Count>0?stops[^1]:-1; pop=0; threadAge=0;
        Show();
    }
    internal void Run(bool on) { runaway.gameObject.SetActive(on); hiding=-1; runTime=0; }
    internal void Spin(float speed) => yawSpeed=speed;
    /// 現在轉多快（度／秒），聲音用。
    internal float Speed => Mathf.Abs(yawSpeed)+Mathf.Abs(pitchSpeed)*.5f;
    internal void Push(Vector2 delta) { yawSpeed=-delta.x; pitchSpeed=delta.y; }

    internal bool Hit(Ray ray,out float distance)
    {
        var o=ray.origin-transform.position;
        float b=Vector3.Dot(o,ray.direction), c=o.sqrMagnitude-.70f*.70f, k=b*b-c;
        distance=k>0?-b-Mathf.Sqrt(k):0;
        return k>0;
    }

    internal bool Facing(int i,Camera view) => Vector3.Dot((pins[i].position-transform.position).normalized,(view.transform.position-transform.position).normalized)>.16f;
    internal Vector3 Spot(int i) => marks[i].position+marks[i].up*.13f;

    internal int Pick(Camera view,Vector2 pointer)
    {
        int best=-1; float near=Thumbs.Pick(50,68)*Screen.height/720f;
        for(int i=0;i<8;i++)
        {
            if(!Facing(i,view)) continue;
            float d=Vector2.Distance(view.WorldToScreenPoint(Spot(i)),pointer);
            if(d<near) { near=d; best=i; }
        }
        return best;
    }

    internal void Tick(Camera view,float dt)
    {
        yaw+=yawSpeed*dt; pitch=Mathf.Clamp(pitch+pitchSpeed*dt,-36,66);
        if(!dragging) { float k=Mathf.Exp(-3.2f*dt); yawSpeed*=k; pitchSpeed*=k*k; }
        notch+=Mathf.Abs(yawSpeed)*dt;
        if(notch>15) { notch=0; tick?.Invoke(); }
        ball.localRotation=Quaternion.Euler(pitch,0,0)*Quaternion.Euler(0,yaw,0);
        pop=Mathf.Min(1,pop+dt*2.2f);
        Vector3 eye=view.transform.position;
        Weather(view,dt);
        for(int i=0;i<8;i++)
        {
            var d=(pins[i].position-transform.position).normalized;
            bool on=Facing(i,view);
            float size=on?(i==selected?1.45f:i==hover?1.42f:1.28f):0;
            grown[i]=Mathf.Lerp(grown[i],size,1-Mathf.Exp(-14*dt));
            var up=(d*.62f+Vector3.up*.95f).normalized;
            var away=Vector3.ProjectOnPlane(pins[i].position-eye,up);
            marks[i].SetPositionAndRotation(pins[i].position+d*.012f,Quaternion.LookRotation(away,up));
            float s=grown[i]; if(i==selected) s*=1+.5f*Mathf.Sin(pop*Mathf.PI*3)*(1-pop);
            marks[i].localScale=Vector3.one*s;
            marks[i].gameObject.SetActive(s>.04f);
        }
        halo.gameObject.SetActive(selected>=0 && Facing(selected,view));
        if(selected>=0) { halo.position=Spot(selected)+(transform.position-eye).normalized*.05f; halo.localScale=Vector3.one*(.62f+.06f*Mathf.Sin(Time.time*5)); }
    }

    /// 晝夜、季節、航線與逃走的紫霧王。
    void Weather(Camera view,float dt)
    {
        nightNow=Mathf.MoveTowards(nightNow,nightTo,dt*.9f); seasonNow=Mathf.MoveTowards(seasonNow,seasonTo,dt*1.1f);
        night.gameObject.SetActive(nightNow>0); nightInk.SetColor("_Color",new Color(1,1,1,nightNow));
        float s=1-Mathf.Pow(1-seasonNow,3);
        // 兩份紙片都做在上半球，在南邊的那份上下鏡射。
        snow.localScale=new V3(1,northWinter?1:-1,1)*s; bloom.localScale=new V3(1,northWinter?-1:1,1)*s; equator.localScale=Vector3.one*Mathf.Max(s,nightTo>0 && runaway.gameObject.activeSelf?1:0);
        snow.gameObject.SetActive(s>.01f); bloom.gameObject.SetActive(s>.01f); equator.gameObject.SetActive(equator.localScale.x>.01f);
        for(int i=0;i<8;i++)
        {
            bool lit=nightNow>.5f && !World.Day(i) && grown[i]>.3f;
            if(lamps[i].gameObject.activeSelf!=lit) lamps[i].gameObject.SetActive(lit);
            if(lit) { lamps[i].position=marks[i].position+marks[i].up*.12f*grown[i]; lamps[i].rotation=view.transform.rotation; lamps[i].localScale=Vector3.one*.42f; }
        }
        // 紅線從桃園出發，依序穿過選好的航點。
        threadAge+=dt;
        bool line=route.Count>0; thread.gameObject.SetActive(line);
        if(line)
        {
            threadGlow.SetColor("_Color",new Color(1.7f,.35f,.30f));
            int legs=route.Count; for(int i=0;i<beads.Length;i++)
            {
                float u=Mathf.Repeat(i/(float)beads.Length+threadAge*.10f,1)*legs; int leg=Mathf.Min(legs-1,(int)u); u-=leg;
                V3 a=Direction(leg==0?0:route[leg-1]), b=Direction(route[leg]);
                bool still=(a-b).sqrMagnitude<.01f; beads[i].gameObject.SetActive(!still && (leg+u)/legs<threadAge*1.6f); if(still) continue;
                beads[i].localPosition=V3.Slerp(a,b,u)*(Radius+.02f+.12f*Mathf.Sin(u*Mathf.PI)); beads[i].rotation=view.transform.rotation;
            }
        }
        if(!runaway.gameObject.activeSelf) return;
        runTime+=dt; var home=hiding>=0?Spot(hiding)+(view.transform.position-Spot(hiding)).normalized*.08f:transform.position+new V3(.86f*Mathf.Cos(runTime*3.1f),.25f*Mathf.Sin(runTime*2.3f),-.86f*Mathf.Abs(Mathf.Sin(runTime*1.55f)));
        runaway.position=V3.Lerp(runaway.position,home,1-Mathf.Exp(-9*dt)); runaway.localScale=V3.one*(hiding>=0?.20f:.15f)*(1+.06f*Mathf.Sin(runTime*9)); runaway.localRotation=Quaternion.Euler(0,0,12*Mathf.Sin(runTime*6));
    }
}
}
