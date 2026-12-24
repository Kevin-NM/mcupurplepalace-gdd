using System;
using UnityEngine;

namespace MingChuan.Level07_Language
{
/// 小熊的手與兩顆印章。拿起後跟著游標，按下去「啪」。
internal sealed class StampHand : MonoBehaviour
{
    readonly Transform[] stamps=new Transform[2];
    readonly Vector3[] rest={new(1.02f,1.325f,-.26f),new(1.02f,1.325f,.42f)};
    readonly float[] lift=new float[2];
    Transform paw;
    internal int held=-1;
    internal float slam=1;
    Vector3 aim, normal=Vector3.up, smooth, smoothNormal=Vector3.up, hit, hitNormal;
    Action land;
    internal bool Busy => slam<1;

    internal void Build(CustomsStage stage)
    {
        stamps[0]=stage.Take("StampGreen",transform);
        stamps[1]=stage.Take("StampRed",transform);
        paw=stage.Take("Paw",transform);
        paw.gameObject.SetActive(false);
        for(int i=0;i<2;i++)
        {
            stamps[i].localPosition=rest[i];
            var c=stamps[i].gameObject.AddComponent<CapsuleCollider>();
            c.center=new(0,.34f,0); c.height=.74f; c.radius=.25f;
        }
    }

    /// 觸控：兩顆印章在畫面上疊在一起，看手指離哪一顆的握把近。
    internal int Closer(Camera view,Vector2 at)
    {
        int best=-1; float near=1e9f; for(int i=0;i<2;i++) { if(i==held) continue; float d=((Vector2)view.WorldToScreenPoint(transform.TransformPoint(rest[i]+Vector3.up*.56f))-at).sqrMagnitude; if(d<near) { near=d; best=i; } } return best;
    }
    internal int Index(Transform t) => t==stamps[0]?0:t==stamps[1]?1:-1;

    internal void Hold(int i)
    {
        // 放下印章隨時有效，重來時不留下還沒落下的章。
        if(Busy && i>=0) return;
        slam=1; land=null;
        if(held>=0) stamps[held].GetComponent<Collider>().enabled=true;
        held=i;
        if(i<0) return;
        smooth=stamps[i].localPosition; smoothNormal=Vector3.up;
        stamps[i].GetComponent<Collider>().enabled=false;
    }

    internal void Aim(Vector3 p,Vector3 n) { aim=p; normal=n; }

    internal void Slam(Vector3 p,Vector3 n,Action contact)
    {
        hit=p; hitNormal=n; land=contact; slam=0;
    }

    internal void Tick(float dt,int hover)
    {
        float before=slam;
        slam=Mathf.Min(1,slam+dt/.42f);
        paw.gameObject.SetActive(held>=0);
        for(int i=0;i<2;i++)
        {
            if(i==held) continue;
            lift[i]=Mathf.Lerp(lift[i],i==hover?1:0,1-Mathf.Exp(-14*dt));
            stamps[i].localPosition=Vector3.Lerp(stamps[i].localPosition,rest[i]+Vector3.up*.07f*lift[i],1-Mathf.Exp(-16*dt));
            stamps[i].localRotation=Quaternion.Slerp(stamps[i].localRotation,Quaternion.Euler(0,0,-6*lift[i]),1-Mathf.Exp(-16*dt));
        }
        if(held<0) return;
        if(slam<1)
        {
            // 蓄勢、砸下、停住、抬起。
            float h=slam<.16f?.30f+.16f*(slam/.16f):slam<.26f?Mathf.Lerp(.46f,0,(slam-.16f)/.10f):slam<.55f?0:.30f*Mathf.SmoothStep(0,1,(slam-.55f)/.45f);
            smooth=hit+hitNormal*h; smoothNormal=hitNormal;
            if(before<.26f && slam>=.26f) { var a=land; land=null; a?.Invoke(); }
        }
        else
        {
            smooth=Vector3.Lerp(smooth,aim+normal*.30f,1-Mathf.Exp(-20*dt));
            smoothNormal=Vector3.Slerp(smoothNormal,normal,1-Mathf.Exp(-13*dt)).normalized;
        }
        var q=Quaternion.FromToRotation(Vector3.up,smoothNormal);
        if(slam>=1) q*=Quaternion.Euler(4*Mathf.Sin(Time.time*2.3f),0,5);
        bool flat=slam>=.26f && slam<.5f;
        if(held<0) return;
        stamps[held].localPosition=paw.localPosition=smooth;
        stamps[held].localRotation=paw.localRotation=q;
        stamps[held].localScale=paw.localScale=flat?new(1.10f,.84f,1.10f):Vector3.one;
    }
}
}
