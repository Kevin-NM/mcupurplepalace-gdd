using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level05_Gym
{
public sealed partial class GymCourseBuilder : MonoBehaviour
{
    const int Ink=0x202047, Navy=0x333463, Gold=0xffcc4e, Orange=0xff632e,
        Cream=0xfff5cd, Aqua=0x43f6d3, Violet=0xad57ee;
    readonly Dictionary<int,Material> inks = new();
    readonly List<Transform> ribbons = new();
    readonly List<Transform> waves = new();
    public readonly List<GymDynamicPlatform> decks = new();
    public readonly Transform[] flags = new Transform[4], rings = new Transform[4];
    public GymDynamicPlatform lift;
    public Transform finish;
    Transform fog;
    Material paper;

    Material Paint(int rgb)
    {
        if (!inks.TryGetValue(rgb,out var mat))
        {
            mat = new Material(paper);
            mat.SetTexture("_BaseMap",shade);
            mat.SetColor("_BaseColor",new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255));
            inks.Add(rgb,mat);
        }
        return mat;
    }

    Transform Group(string title,V p)
    {
        var t = new GameObject(title).transform;
        t.SetParent(transform,false);
        t.localPosition = p;
        return t;
    }

    internal Transform Box(Transform parent,V p,V size,int color)
    {
        var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        b.GetComponent<MeshFilter>().sharedMesh=block;
        b.GetComponent<Collider>().enabled = false;
        b.GetComponent<Renderer>().sharedMaterial = Paint(color);
        b.transform.SetParent(parent,false);
        b.transform.localPosition = p;
        b.transform.localScale = size;
        return b.transform;
    }

    // The parent carries the collider and all decorative layers together.
    Transform Deck(float z,float y,float width,float length,int color)
    {
        var t = Group("Deck",new(0,y,z));
        var c = t.gameObject.AddComponent<BoxCollider>();
        c.center = new(0,-.24f,0);
        c.size = new(width,.48f,length);
        Soft(t,new(0,-.43f,0),new(width,.4f,length),0x293c64,false);
        Soft(t,new(0,-.24f,0),new(width+.05f,.14f,length+.05f),Cream,false);
        Box(t,new(0,-.12f,0),new(width+.02f,.24f,length+.02f),color);
        for(int s=-1;s<=1;s+=2)
        {
            Box(t,new(s*(width/2-.13f),.006f,0),new(.09f,.012f,length),Cream);
            Box(t,new(s*.24f,.012f,0),new(.66f,.02f,.15f),Cream).localRotation=Quaternion.Euler(0,s*34,0);
        }
        return t;
    }

    void Flag(int i,float z,float y,float length)
    {
        var t = Deck(z,y,5,length,0x35a7ab);
        for(int j=0;j<12;j++)
            Box(t,new(0,.004f,(j-5.5f)*length/12),new(4.24f,.008f,length/12-.022f),j%3==0?0xf1bf7a:0xffce88);
        flags[i] = Group("CP "+i,new(0,y+.06f,z));
        Box(t,new(-2,1.3f,0),new(.08f,2.6f,.08f),Cream);
        Soft(t,new(-2,2.7f,0),V.one*.2f,Gold);
        Box(t,new(-1.48f,2.24f,0),new(1,.66f,.08f),Aqua);
        for(int n=0;n<=i;n++) Box(t,new(-1.8f+n*.2f,2.24f,-.05f),new(.09f,.35f,.04f),Ink);
    }

    void Pad(float z,float y,bool final=false)
    {
        var t = Deck(z,y,4.4f,3.6f,Orange);
        var pad = t.gameObject.AddComponent<GymSpringPad>();
        pad.finale = final;
        var cap = Group("Spring",V.zero);
        cap.SetParent(t,false);
        pad.cap = cap;
        Soft(cap,new(0,-.12f,0),new(4.15f,.32f,3.46f),final ? Gold : Orange,false);
        for(int s=-1;s<=1;s+=2)
            for(int n=0;n<6;n++)
                Box(cap,new(s*1.69f,.05f,n*.46f-1.15f),new(.22f,.024f,.24f),Gold);
        for(int i=-1;i<=1;i++)
            for(int s=-1;s<=1;s+=2)
                Box(cap,new(.48f*s,.05f,i*.82f),new(1.25f,.04f,.28f),Cream).localRotation=Quaternion.Euler(0,32*s,0);
        for(int i=-2;i<=2;i++)
            Box(t,new(i*.8f,-.36f,-1.82f),new(.55f,.16f,.06f),Gold);
    }

    void Ring(int i,float z,float y,float radius)
    {
        var t = rings[i] = Group("Hoop",new(0,y,z));
        var rim=Box(t,V.zero,V.one*radius,0xffb91c);
        rim.GetComponent<MeshFilter>().sharedMesh=hoop;
        for(int j=0;j<8;j++)
        {
            var rot = Quaternion.Euler(0,0,j*45);
            var arc = Soft(t,rot*V.up*radius,new(.27f,.44f,.44f),Cream);
            arc.localRotation = rot;
        }
    }

    public void Score(int i)
    {
        foreach(Transform arc in rings[i]) arc.GetComponent<Renderer>().sharedMaterial = Paint(Aqua);
    }

    GymDynamicPlatform Dynamic(Transform t,GymDynamicPlatform.PlatformMode mode)
    {
        var d=t.gameObject.AddComponent<GymDynamicPlatform>();
        d.mode=mode;
        decks.Add(d);
        return d;
    }

    public void BuildCourse()
    {
        paper=Resources.Load<Material>("FogPaper");
        PrepareArt();
        Flag(0,0,.5f,5);
        Pad(4,.5f);
        Flag(1,10.8f,3,7);
        for(int i=0;i<3;i++)
        {
            Pad(16+9*i,3);
            Ring(i,19+9*i,8.1f,2.25f);
            if(i<2) Deck(20.5f+9*i,3,4.4f,5.45f,Navy);
        }
        lift=Dynamic(Deck(43,3,5,6,Gold),GymDynamicPlatform.PlatformMode.Lift);
        Flag(2,48.5f,5.5f,5);
        for(int i=0;i<5;i++)
            Dynamic(Deck(53+5*i,5.5f,3.8f,3.35f,Violet),GymDynamicPlatform.PlatformMode.Crumble);
        for(int i=0;i<2;i++)
            Dynamic(Deck(78+5*i,6.5f+i,4.1f,3.8f,0x328ac9),GymDynamicPlatform.PlatformMode.Moving).phase=i*Mathf.PI;
        Flag(3,88.5f,8.5f,6);
        Pad(93.3f,8.5f,true);
        Ring(3,96.5f,14.6f,3.1f);
        finish=Group("Scoreboard",new(0,12,101));
        Box(finish,V.zero,new(9,6,.35f),Ink);
        Box(finish,new(0,0,-.2f),new(8.5f,5.5f,.1f),Gold);
        Box(finish,new(0,0,-.3f),new(8,5,.15f),Orange);
        Box(finish,new(0,0,-.41f),new(6,3.9f,.1f),Ink);
        Digits(finish,0,0,-.52f,1);
        Hall();
    }

    // Seven-segment court number, also marks the finish target.
    void Digits(Transform board,float x,float y,float z,float scale)
    {
        for(int i=0;i<2;i++)
        {
            float cx=x+(i==0?-1.22f:1.22f)*scale;
            for(int j=-1;j<=1;j++)
                if(i==1 || j!=0)
                    Box(board,new(cx,y+j*1.5f*scale,z),new(1.56f*scale,.25f*scale,.1f),Gold);
            for(int s=-1;s<=1;s+=2)
                for(int row=-1;row<=1;row+=2)
                    if(i==0 || s!=row)
                        Box(board,new(cx+s*.78f*scale,y+row*.75f*scale,z),new(.25f*scale,1.24f*scale,.1f),Gold);
        }
    }

    void Hall()
    {
        Box(transform,new(0,24,50),new(26,.5f,126),0xf9edce);
        for(int i=0;i<24;i++)
            Box(transform,new(i-11.5f,-.42f,50),new(.99f,.22f,116),i%2==0?0xe69348:0xfbb85a);
        for(int s=-1;s<=1;s+=2)
        {
            Box(transform,new(s*12,11,50),new(.4f,26,126),0xffecc8);
            Box(transform,new(s*5.7f,-.298f,50),new(.14f,.02f,114),Cream);
            Box(transform,new(0,11,50+s*62),new(24,26,.5f),Navy);
            for(int j=0;j<5;j++)
            {
                Box(transform,new(s*(7+j),j*.65f,50),new(1,.65f,113),0x476795);
                Box(transform,new(s*(7+j),j*.65f+.34f,50),new(.95f,.05f,113),0x94d0db);
            }
            for(int i=0;i<14;i++)
            {
                float z=i*8;
                Box(transform,new(s*11.6f,12,z),new(.4f,24,.45f),0xa36745);
                Box(transform,new(s*11.7f,14,z+4),new(.15f,9,7),0x99eaff);
                Box(transform,new(s*11.7f,11.5f,z+4),new(.16f,4,7),0xe2ffff);
                for(int j=1;j<=3;j++)
                    Box(transform,new(s*11.5f,14,z+j*2),new(.22f,9,.13f),Cream);
                Box(transform,new(s*11.56f,13.5f,z+4),new(.16f,.2f,7),Cream);
                Box(transform,new(s*11.25f,7,z),new(.18f,4,2.1f),i%2==0?Orange:0x1bbaa9);
                Soft(transform,new(s*11.1f,6.84f,z),new(.12f,.81f,1.05f),Cream);
                for(int toe=-1;toe<=1;toe++)
                    Soft(transform,new(s*11.1f,7.54f-.12f*Mathf.Abs(toe),z+toe*.46f),new(.12f,.48f,.36f),Cream);
                Box(transform,new(s*11.13f,5.35f,z),new(.09f,.11f,2.1f),Gold);
                Box(transform,new(s*6,23.45f,z),new(12,.5f,.5f),Navy);
                Box(transform,new(s*6,23.1f,z),new(5,.17f,.7f),Cream);
                Stands(s,i,z);
            }
        }
        BatchSpectators();
        fog=Group("Purple fog",V.zero);
        Mist();
        for(int i=0;i<90;i++)
            waves.Add(Soft(fog,new(9*Mathf.Sin(i*43),.04f,i*1.25f-5),new(.13f,.13f,.13f),0xe4c5ff));
    }

    public void ClearPurpleFogFloor()
    {
        var podium=Deck(103,10,4,3,Gold);
        Soft(podium,new(0,-.68f,0),new(3.6f,.75f,2.8f),0x206289,false);
        for(int i=0;i<90;i++)
            ribbons.Add(Box(transform,new(0,13,99),new(.12f,.36f,.04f),i%3==0?Aqua:i%3==1?Gold:Orange));
    }

    public void Animate(float winTime)
    {
        if(winTime<0)
        {
            for(int i=0;i<waves.Count;i++)
                waves[i].localPosition=new(6*Mathf.Sin(i*43+Time.time*.12f),Mathf.Repeat(i*.34f+Time.time*.42f,1.4f),i*1.25f-5);
            return;
        }
        fog.localPosition=V.down*winTime*.65f;
        for(int i=0;i<ribbons.Count;i++)
        {
            float t=winTime;
            ribbons[i].localPosition=new(6*Mathf.Sin(i*13)*t,12+(4+i%9)*t-5*t*t,100-(1+i%5)*t);
            ribbons[i].localRotation=Quaternion.Euler(i*43,t*320,i+t*280);
        }
    }

    void OnDestroy()
    {
        foreach(var mat in inks.Values) Destroy(mat);
        foreach(var mesh in models) Destroy(mesh);
        foreach(var texture in prints) Destroy(texture);
    }
}
}
