using UnityEngine;

namespace MingChuan.Level04_Soccer
{
/// 章魚守門員。六條觸手每幀重建網格，手套會真的伸去擋球。
internal sealed class OctoKeeper : MonoBehaviour
{
    internal enum Mood { Away, Guard, WindUp, Stunned, Beaten }
    internal Mood mood;
    internal bool rage;

    sealed class Arm
    {
        public Vector3 root, guard, glove, speed, reach;
        public float reachTime, phase;
        public Transform hand;
        public Mesh mesh;
        public Vector3[] v, n;
    }

    const int Rings=15, Sides=9;
    readonly Arm[] arms=new Arm[6];
    readonly Transform[] eyes=new Transform[2], pupils=new Transform[2], brows=new Transform[2], dizzy=new Transform[2];
    Transform body;
    Material glare, skin;
    Vector3 seat;
    float shown, shake, age, squash;

    internal Vector3 Mouth => new(0,1.1f,14.0f);
    internal Transform Ballhand => arms[1].hand;

    internal void Build(PaintedStage stage)
    {
        body=stage.Take("Octo_Body");
        seat=body.localPosition;
        skin=stage.Skin(body,"LibPlain");
        glare=stage.Own(stage.Paint("LibGlow"));
        for(int i=0;i<2;i++)
        {
            string s="LR"[i].ToString();
            eyes[i]=stage.Take("Octo_Eye"+s,body);
            foreach(var r in eyes[i].GetComponentsInChildren<Renderer>()) r.sharedMaterial=glare;
            pupils[i]=stage.Take("Octo_Pupil"+s,body);
            brows[i]=stage.Take("Octo_Brow"+s,body);
            dizzy[i]=stage.Take("Octo_Dizzy"+s,body);
        }
        Vector3[] root={new(-.75f,1.0f,14.9f),new(.75f,1.0f,14.9f),new(-.85f,.75f,15.1f),new(.85f,.75f,15.1f),new(-.5f,.55f,14.7f),new(.5f,.55f,14.7f)};
        Vector3[] guard={new(-2.7f,2.75f,14.6f),new(2.7f,2.75f,14.6f),new(-3.0f,1.25f,14.5f),new(3.0f,1.25f,14.5f),new(-1.75f,.62f,14.1f),new(1.75f,.62f,14.1f)};
        for(int i=0;i<6;i++)
        {
            var a=arms[i]=new Arm{root=root[i],guard=guard[i],glove=root[i],phase=i*1.7f};
            a.hand=stage.Copy("Octo_Glove",transform);
            if(i%2==1) a.hand.GetChild(0).localScale=Vector3.Scale(a.hand.GetChild(0).localScale,new Vector3(-1,1,1));
            a.v=new Vector3[Rings*(Sides+1)]; a.n=new Vector3[a.v.Length];
            var c=new Color[a.v.Length]; var uv=new Vector2[a.v.Length]; var t=new int[(Rings-1)*Sides*6];
            for(int r=0,k=0;r<Rings;r++)
                for(int s=0;s<=Sides;s++)
                {
                    int q=r*(Sides+1)+s;
                    // 內側偏粉，外側紫色，交錯環紋當吸盤。
                    float under=Mathf.Clamp01(-Mathf.Sin(s*Mathf.PI*2/Sides));
                    c[q]=Color.Lerp(new Color(.36f,.10f,.50f),(r&1)==0?new Color(.86f,.48f,.62f):new Color(.66f,.32f,.58f),under);
                    uv[q]=new(s/(float)Sides,r*.3f);
                    if(r==Rings-1 || s==Sides) continue;
                    t[k++]=q; t[k++]=q+Sides+1; t[k++]=q+1; t[k++]=q+1; t[k++]=q+Sides+1; t[k++]=q+Sides+2;
                }
            a.mesh=new Mesh{name="Tentacle"};
            a.mesh.MarkDynamic();
            a.mesh.vertices=a.v; a.mesh.colors=c; a.mesh.uv=uv; a.mesh.triangles=t;
            a.mesh.bounds=new Bounds(new Vector3(0,2,14),new Vector3(14,10,14));
            var g=stage.Card("Tentacle",a.mesh,skin,transform);
            var draw=g.GetComponent<MeshRenderer>();
            draw.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
        }
    }

    /// 最近的手套撲向落點。
    internal void Save(Vector3 p)
    {
        Arm best=arms[0];
        foreach(var a in arms) if((a.glove-p).sqrMagnitude<(best.glove-p).sqrMagnitude) best=a;
        best.reach=p; best.reachTime=.5f;
    }

    internal void Hit(float power) { shake=power; squash=.3f*power; }

    internal void Throw(Vector3 toward) { arms[1].reach=toward; arms[1].reachTime=.28f; arms[1].speed+=(toward-arms[1].glove)*16; }

    internal void Tick(Vector3 ball,float dt)
    {
        age+=dt;
        shake=Mathf.MoveTowards(shake,0,dt*1.8f);
        squash=Mathf.MoveTowards(squash,0,dt*1.3f);
        bool away=mood is Mood.Away or Mood.Beaten, out_=mood==Mood.Stunned || mood==Mood.Beaten;
        shown=Mathf.MoveTowards(shown,away?0:1,dt*(mood==Mood.Beaten?.45f:1.5f));
        bool seen=shown>.01f;
        if(body.gameObject.activeSelf!=seen)
        {
            body.gameObject.SetActive(seen);
            foreach(Transform t in transform) t.gameObject.SetActive(seen);
        }
        if(!seen) return;
        float e=Mathf.SmoothStep(0,1,shown), breath=Mathf.Sin(age*(out_?1.6f:rage?5.5f:3));
        body.localPosition=seat+new Vector3((out_?.10f*Mathf.Sin(age*2.2f):.16f*Mathf.Sin(age*1.3f))+shake*.28f*Mathf.Sin(age*70),-3.9f*(1-e)+(out_?-.22f:0)+.04f*breath,0);
        body.localRotation=Quaternion.Euler(out_?-9:mood==Mood.WindUp?12:0,Mathf.Clamp(-ball.x*3,-14,14)*(out_?0:1),out_?9*Mathf.Sin(age*2.2f):2.5f*Mathf.Sin(age*1.3f)+shake*8*Mathf.Sin(age*52));
        body.localScale=new Vector3(1+squash+.018f*breath,1-squash*.8f-.022f*breath,1+squash);
        for(int i=0;i<2;i++)
        {
            float s=i*2-1;
            dizzy[i].gameObject.SetActive(out_);
            dizzy[i].localRotation=Quaternion.Euler(0,0,age*-260*s);
            pupils[i].gameObject.SetActive(!out_);
            pupils[i].localPosition=eyes[i].localPosition+new Vector3(Mathf.Clamp(ball.x*.035f,-.10f,.10f),Mathf.Clamp((ball.y-1.8f)*.05f,-.08f,.08f),0);
            brows[i].localRotation=Quaternion.Euler(0,0,s*(out_?-30:rage?16:4+3*breath));
            brows[i].localPosition=eyes[i].localPosition+Vector3.up*(out_?.14f:rage?-.07f:0);
        }
        glare.SetColor("_Tint",Color.Lerp(glare.GetColor("_Tint"),out_?new Color(.9f,.95f,1.1f):rage?new Color(1.1f,.28f,.3f):Color.white,1-Mathf.Exp(-6*dt)));
        glare.SetFloat("_Emit",out_?.35f:rage?1.5f:.8f);
        skin.SetColor("_Tint",Color.Lerp(skin.GetColor("_Tint"),out_?new Color(.72f,.80f,1f):rage?new Color(1.55f,.62f,.72f):Color.white,1-Mathf.Exp(-4*dt)));
        Arms(out_,e,dt);
    }

    void Arms(bool limp,float e,float dt)
    {
        for(int i=0;i<6;i++)
        {
            var a=arms[i];
            float side=i%2==0?-1:1, f=rage?1.7f:1;
            Vector3 home=body.localPosition-seat, goal=a.guard+new Vector3(.16f*Mathf.Sin(age*2.1f*f+a.phase),.20f*Mathf.Sin(age*2.7f*f+a.phase*2),.12f*Mathf.Cos(age*2+a.phase));
            if(limp) goal=new Vector3(side*(1.15f+.62f*(i/2)),.28f+.04f*Mathf.Sin(age*3+i),13.9f-.35f*(i/2));
            else if(mood==Mood.WindUp && i==1) goal=new Vector3(1.9f+.12f*Mathf.Sin(age*30),3.6f,15.2f);
            a.reachTime-=dt;
            if(a.reachTime>0 && !limp) goal=a.reach;
            goal=Vector3.Lerp(new Vector3(side*.6f,-1.2f,15.2f),goal,e);
            // 彈簧跟隨讓撲救帶有甩動。
            float k=a.reachTime>0?420:limp?60:90;
            a.speed+=((goal-a.glove)*k-a.speed*(a.reachTime>0?30:limp?7:13))*dt;
            a.glove+=a.speed*dt;
            Vector3 p0=a.root+home, p3=a.glove, out1=new Vector3(side*(1.1f+.3f*(i/2)),limp?-.2f:.9f-.55f*(i/2),-.55f);
            Vector3 p1=p0+out1, p2=p3-new Vector3(side*.75f,limp?-.25f:.75f*Mathf.Sin(age*1.9f+a.phase),-.35f);
            Vector3 up=Vector3.up;
            for(int r=0;r<Rings;r++)
            {
                float t=r/(Rings-1f), u=1-t;
                Vector3 c=u*u*u*p0+3*u*u*t*p1+3*u*t*t*p2+t*t*t*p3;
                c+=new Vector3(0,.07f*Mathf.Sin(t*9-age*5+a.phase)*t*u*4,0);
                Vector3 d=(3*u*u*(p1-p0)+6*u*t*(p2-p1)+3*t*t*(p3-p2)).normalized;
                Vector3 x=Vector3.Cross(up,d).normalized; if(x.sqrMagnitude<.1f) x=Vector3.right;
                Vector3 y=Vector3.Cross(d,x); up=y;
                float rad=Mathf.Lerp(.34f,.15f,Mathf.Sqrt(t))*(1+.05f*(r&1));
                for(int s=0;s<=Sides;s++)
                {
                    float q=s*Mathf.PI*2/Sides; int m=r*(Sides+1)+s;
                    a.n[m]=x*Mathf.Cos(q)+y*Mathf.Sin(q);
                    a.v[m]=c+a.n[m]*rad;
                }
            }
            a.mesh.vertices=a.v; a.mesh.normals=a.n;
            a.hand.localPosition=p3;
            Vector3 dir=(p3-p2).normalized;
            float tilt=Mathf.Atan2(-dir.x,dir.y)*Mathf.Rad2Deg;
            a.hand.localRotation=Quaternion.Euler(limp?55:0,0,limp?side*40:Mathf.Clamp(tilt,-75,75));
        }
    }

    void OnDestroy() { foreach(var a in arms) if(a!=null) Destroy(a.mesh); }
}
}
