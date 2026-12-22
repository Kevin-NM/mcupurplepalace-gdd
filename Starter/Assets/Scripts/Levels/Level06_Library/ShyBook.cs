using UnityEngine;

/// 躲在書架裡偷看玩家的書。一般的書被照到就縮回去，晨曦之書會逃到別的書架，照暈後才抓得到。
internal sealed class ShyBook : MonoBehaviour
{
    internal enum Act { Hiding, Peeking, Fleeing, Dizzy, Caught }
    internal Act act;
    internal bool prized;
    internal int escapes;
    internal LibraryHall.Slot slot;
    readonly Transform[] eyes=new Transform[2], pupils=new Transform[2];
    LibraryHall hall;
    Transform cover;
    ParticleSystem fog;
    Vector3 from, side;
    float clock, shown, stare, blink, squash, seed;
    System.Func<LibraryHall.Slot> nextSlot;
    System.Action<Vector3,string> cue;

    static readonly Color[] covers={new(.95f,.28f,.30f),new(.28f,.75f,.68f),new(.42f,.52f,1f),new(1f,.68f,.26f),new(.74f,.42f,.95f),new(.46f,.80f,.36f)};

    internal bool Shy { get; private set; }
    internal Vector3 Center => transform.position+transform.up*.22f-transform.forward*.1f;

    internal void Build(LibraryHall h,LibraryHall.Slot s,int index,bool hero,System.Func<LibraryHall.Slot> pick,System.Action<Vector3,string> sound)
    {
        hall=h; slot=s; prized=hero; nextSlot=pick; cue=sound; seed=index*1.37f;
        transform.SetParent(h.transform,false);
        cover=hero?h.Take("BookDawn"):h.Copy("Peeker",transform);
        cover.SetParent(transform,false);
        cover.localPosition=hero?new Vector3(0,.23f,.16f):Vector3.zero;
        var tint=hero?Color.white:Color.Lerp(covers[index%covers.Length],new Color(.5f,.45f,.5f),.35f)*.8f;
        var skin=h.Own(h.Paint("LibBooks"));
        skin.SetColor("_Tint",tint);
        foreach(var r in cover.GetComponentsInChildren<Renderer>())
        {
            var m=r.sharedMaterials;
            for(int i=0;i<m.Length;i++) if(m[i]==h.Paint("LibBooks")) m[i]=skin;
            r.sharedMaterials=m;
        }
        for(int i=0;i<2;i++)
        {
            eyes[i]=h.Copy("PeekEye",transform);
            pupils[i]=h.Copy("PeekPupil",transform);
        }
        if(hero) Fog();
        Settle(s);
        clock=1.5f+seed%3;
    }

    void Fog()
    {
        fog=new GameObject("Fog").AddComponent<ParticleSystem>();
        fog.transform.SetParent(transform,false);
        fog.transform.localPosition=new(0,.25f,-.02f);
        var m=fog.main; m.startLifetime=1.1f; m.startSize=new ParticleSystem.MinMaxCurve(.10f,.26f); m.startSpeed=.12f; m.simulationSpace=ParticleSystemSimulationSpace.World; m.gravityModifier=-.02f;
        var e=fog.emission; e.rateOverTime=16;
        var s=fog.shape; s.shapeType=ParticleSystemShapeType.Sphere; s.radius=.12f;
        var c=fog.colorOverLifetime; c.enabled=true;
        var g=new Gradient(); g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.8f,.25f),new GradientAlphaKey(0,1)}); c.color=g;
        fog.GetComponent<ParticleSystemRenderer>().sharedMaterial=hall.Glow(0,new Color(.42f,.12f,.55f),Resources.Load<Texture2D>("LibSoft"));
    }

    void Settle(LibraryHall.Slot s)
    {
        slot=s;
        transform.localPosition=s.p;
        transform.localRotation=Quaternion.Euler(0,s.yaw,0);
        act=Act.Hiding;
        shown=0;
    }

    internal void Restart(LibraryHall.Slot s) { escapes=0; stare=0; Settle(s); clock=2; gameObject.SetActive(true); if(fog) fog.Play(); }

    internal bool Tick(LibraryLantern lamp,Vector3 eye,float dt)
    {
        clock-=dt; blink-=dt;
        squash=Mathf.MoveTowards(squash,0,dt*3);
        bool bright=lamp.Hits(Center,prized?11:15,prized?7.5f:8.5f);
        float near=Vector3.Distance(Center,eye);
        Shy=act==Act.Hiding && bright && clock<=0;
        float want=0;
        switch(act)
        {
            case Act.Hiding:
                stare=Mathf.Max(0,stare-dt);
                if(clock<=0 && !bright && (prized || near>1.5f)) { act=Act.Peeking; clock=prized?6:Random.Range(2.5f,6); if(near<(prized?7:3.6f)) cue(Center,prized?"giggle":"peek"); }
                break;
            case Act.Peeking:
                want=1;
                if(bright)
                {
                    stare+=dt;
                    if(!prized && stare>.16f || prized && stare>.55f) Startle();
                }
                else { stare=Mathf.Max(0,stare-dt*.5f); if(clock<=0 || !prized && near<1.2f) { act=Act.Hiding; clock=prized?1.4f:Random.Range(1.5f,4); } }
                break;
            case Act.Fleeing: Fly(); break;
            case Act.Dizzy:
                want=1;
                transform.localPosition=Vector3.Lerp(transform.localPosition,side+Vector3.up*.05f*Mathf.Sin(Time.time*3),1-Mathf.Exp(-5*dt));
                transform.Rotate(0,(clock>1?95:340)*dt,0,Space.World);
                if(clock<=0) { escapes=1; Startle(); }
                break;
            case Act.Caught: return false;
        }
        shown=Mathf.MoveTowards(shown,want,dt*(want>0?3.2f:9));
        Pose(eye,bright);
        return act==Act.Dizzy;
    }

    void Startle()
    {
        stare=0; squash=1;
        if(!prized) { cue(Center,"startle"); act=Act.Hiding; clock=Random.Range(2f,4.5f); return; }
        if(act!=Act.Dizzy && ++escapes>=3)
        {
            act=Act.Dizzy; clock=8;
            side=transform.localPosition-transform.localRotation*Vector3.forward*.85f;
            side.y=Mathf.Clamp(side.y,1.0f,1.45f);
            cue(Center,"dizzy");
            return;
        }
        cue(Center,"flutter");
        act=Act.Fleeing; clock=1.5f;
        from=transform.localPosition;
        slot=nextSlot();
    }

    void Fly()
    {
        float t=Mathf.Clamp01(1-clock/1.5f), e=Mathf.SmoothStep(0,1,t);
        Vector3 a=from, b=slot.p, mid=(a+b)/2+Vector3.up*1.5f;
        mid.x*=.3f;
        transform.localPosition=Vector3.Lerp(Vector3.Lerp(a,mid,e),Vector3.Lerp(mid,b,e),e);
        transform.localRotation=Quaternion.Euler(Mathf.Sin(Time.time*26)*24*(1-t),slot.yaw+720*(1-e),Mathf.Sin(Time.time*19)*18*(1-t));
        if(t>=1) { Settle(slot); clock=1.3f; }
    }

    void Pose(Vector3 eye,bool bright)
    {
        bool loose=act is Act.Fleeing or Act.Dizzy;
        float outward=loose?0:shown*.13f;
        float tilt=act==Act.Peeking?Mathf.Sin(Time.time*2.1f+seed)*4*shown:0;
        cover.localPosition=(prized?new Vector3(0,.23f,.16f):Vector3.zero)+Vector3.back*outward+Vector3.up*.012f*shown;
        cover.localRotation=Quaternion.Euler(0,0,tilt);
        cover.localScale=new Vector3(1+.16f*squash,1-.12f*squash,1);
        if(blink<-.13f) blink=Random.Range(1.2f,3.8f);
        float open=(blink<0?.08f:1)*(bright?.55f:1)*Mathf.Clamp01(shown*1.6f-.4f);
        if(act==Act.Dizzy) open=.8f;
        if(act==Act.Fleeing) open=1.15f;
        Vector3 d=transform.InverseTransformDirection(eye-Center).normalized;
        for(int i=0;i<2;i++)
        {
            float x=i==0?-.052f:.052f, wobble=act==Act.Dizzy?Time.time*9+i*Mathf.PI:0;
            var p=Quaternion.Euler(0,0,tilt)*new Vector3(x,.31f+(prized?.02f:0),0)+Vector3.back*(outward+.012f);
            eyes[i].localPosition=p;
            eyes[i].localScale=new Vector3(1,Mathf.Max(.02f,open),1)*(open>.02f?1.08f:0);
            Vector2 look=act==Act.Dizzy?new Vector2(Mathf.Cos(wobble),Mathf.Sin(wobble))*.022f:new Vector2(Mathf.Clamp(d.x,-.7f,.7f)*.032f,Mathf.Clamp(d.y,-.8f,.8f)*.028f*open);
            pupils[i].localPosition=p+new Vector3(look.x,look.y,-.019f);
            pupils[i].localScale=new Vector3(1,Mathf.Max(.05f,open),1)*(open>.02f?(bright?.7f:1.1f):0);
        }
        if(fog) { var e=fog.emission; e.rateOverTime=act==Act.Hiding?5:loose?42:16; }
    }
}
