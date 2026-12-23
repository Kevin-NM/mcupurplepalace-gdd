using UnityEngine;

/// 打瞌睡的館長。越吵越清醒，滿格時張翅噓人。書一本本回來，牠也一點點醒過來：先是半睜一隻眼，後來會看著你走路，最後坐直了等你。
internal sealed class LibrarianOwl : MonoBehaviour
{
    internal enum Mood { Asleep, Peeking, Awake, Scolding, Pleased, Talking }
    internal Mood mood;
    /// 0 是熟睡，1 是完全清醒。跟著還回來的書往上走。
    internal float rested;
    readonly Transform[] lids=new Transform[2], pupils=new Transform[2], wings=new Transform[2];
    Transform body, head;
    Material eyes;
    Vector3 seat;
    float left, right, turn, nod, spread, age;

    internal Vector3 Face => head.position+Vector3.up*.3f;

    internal void Build(LibraryHall hall)
    {
        body=hall.Take("OwlBody");
        head=hall.Take("OwlHead",body);
        seat=body.localPosition;
        eyes=hall.Own(hall.Paint("LibGlow"));
        for(int i=0;i<2;i++)
        {
            string s=i==0?"L":"R";
            var ball=hall.Take("OwlEye"+s,head);
            foreach(var r in ball.GetComponentsInChildren<Renderer>()) r.sharedMaterial=eyes;
            pupils[i]=hall.Take("OwlPupil"+s,head);
            // 眼睛是扁的，讓眼皮在壓扁的空間裡轉動才會貼合。
            var lid=hall.Take("OwlLid"+s,head);
            var socket=new GameObject("Lid socket").transform;
            socket.SetParent(head,false);
            socket.localPosition=lid.localPosition;
            socket.localScale=new Vector3(1,1,.656f);
            lids[i]=new GameObject("Lid hinge").transform;
            lids[i].SetParent(socket,false);
            lid.SetParent(lids[i],false);
            lid.localPosition=Vector3.zero;
            lid.localScale=new Vector3(1,1,1/.656f);
            wings[i]=hall.Take("OwlWing"+s,body);
        }
    }

    internal void Watch(Vector3 target,float dt)
    {
        age+=dt;
        float wantLeft=mood switch { Mood.Asleep=>0, Mood.Peeking=>0, Mood.Pleased=>.35f, Mood.Talking=>.62f, _=>1 };
        float wantRight=mood switch { Mood.Asleep=>0, Mood.Peeking=>.62f, Mood.Awake=>1, Mood.Scolding=>1.1f, Mood.Talking=>1, _=>.35f };
        if(mood==Mood.Asleep) { wantRight=Mathf.Max(wantRight,rested>.3f?rested*.8f:rested*.4f); wantLeft=Mathf.Max(0,rested*1.3f-.55f); }
        left=Mathf.MoveTowards(left,wantLeft,dt*(mood==Mood.Asleep?1.2f:5));
        right=Mathf.MoveTowards(right,wantRight,dt*(mood==Mood.Asleep?1.2f:5));
        // 眼皮沿水平軸往後收，露出眼珠。
        lids[0].localRotation=Quaternion.Euler(Mathf.Lerp(-78,24,left),0,0);
        lids[1].localRotation=Quaternion.Euler(Mathf.Lerp(-78,24,right),0,0);
        bool asleep=mood==Mood.Asleep && rested<.45f;
        Vector3 d=transform.InverseTransformDirection(target-Face);
        float yaw=Mathf.Clamp(Mathf.Atan2(-d.x,-d.z)*Mathf.Rad2Deg,-72,72);
        turn=Mathf.Lerp(turn,asleep?0:mood==Mood.Peeking?yaw*.35f:mood==Mood.Asleep?yaw*rested:yaw,1-Mathf.Exp(-(mood==Mood.Scolding?10:3.2f)*dt));
        float breath=Mathf.Sin(age*(asleep?1.5f:2.6f));
        nod=Mathf.Lerp(nod,asleep?13+4*breath-14*rested:mood==Mood.Talking?3*Mathf.Sin(age*7):mood==Mood.Pleased?9*Mathf.Max(0,Mathf.Sin(age*5)):mood==Mood.Scolding?-9+2*Mathf.Sin(age*38):0,1-Mathf.Exp(-6*dt));
        head.localRotation=Quaternion.Euler(0,turn,asleep?5*Mathf.Sin(age*.75f):0)*Quaternion.Euler(-nod,0,0);
        body.localPosition=seat;
        body.localScale=new Vector3(1+.012f*breath,1-.014f*breath+(mood==Mood.Scolding?.06f:0),1+.016f*breath);
        spread=Mathf.MoveTowards(spread,mood==Mood.Scolding?1:mood==Mood.Pleased?.35f+.2f*Mathf.Sin(age*9):0,dt*6);
        wings[0].localRotation=Quaternion.Euler(0,0,-105*spread);
        wings[1].localRotation=Quaternion.Euler(0,0,105*spread);
        float lookX=Mathf.Clamp(d.x*.02f,-.045f,.045f), lookY=Mathf.Clamp(d.y*.02f,-.05f,.03f);
        for(int i=0;i<2;i++)
        {
            pupils[i].localPosition=lids[i].parent.localPosition+new Vector3(asleep?0:lookX,asleep?0:lookY,0);
            pupils[i].localScale=Vector3.one*((mood==Mood.Scolding?.62f:mood==Mood.Awake?1.12f:1)*Mathf.Clamp01((i==0?left:right)*3-.25f));
        }
        eyes.SetColor("_Tint",Color.Lerp(eyes.GetColor("_Tint"),mood==Mood.Scolding?new Color(1.2f,.34f,.4f):Color.white,1-Mathf.Exp(-8*dt)));
        eyes.SetFloat("_Emit",mood==Mood.Scolding?2.4f:.85f);
    }
}
