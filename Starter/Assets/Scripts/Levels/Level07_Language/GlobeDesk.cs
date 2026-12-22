using MingChuan.CampusCore;
using TMPro;
using UnityEngine;

namespace MingChuan.Level07_Language
{
/// 桌上的地球儀。拖曳有慣性，地標像立體書一樣朝玩家立起來。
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
    internal System.Action tick;

    internal static Vector3 Direction(int i)
    {
        float a=TravelCase.nations[i].latitude*Mathf.Deg2Rad, b=TravelCase.nations[i].longitude*Mathf.Deg2Rad;
        return new(Mathf.Cos(a)*Mathf.Cos(b),Mathf.Sin(a),Mathf.Cos(a)*Mathf.Sin(b));
    }

    internal void Build(CustomsStage stage)
    {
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
        var n=TravelCase.nations[selected];
        flag.SetTexture("_BaseMap",Resources.Load<Texture2D>("LibNation"+selected));
        flag.SetColor("_Color",Color.white);
        title.text=$"{n.name}\n<size=70%><color=#B4622E>{n.code}</color></size>";
    }

    internal void Select(int i) { selected=i; pop=0; Show(); }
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
        int best=-1; float near=50*Screen.height/720f;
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
        for(int i=0;i<8;i++)
        {
            var d=(pins[i].position-transform.position).normalized;
            bool on=Facing(i,view);
            float size=on?(i==selected?1.62f:i==hover?1.5f:1.28f):0;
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
}
}
