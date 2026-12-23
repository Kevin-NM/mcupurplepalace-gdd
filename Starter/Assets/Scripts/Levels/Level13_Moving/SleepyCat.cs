using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level13_Moving
{
/// 宿貓：在箱子角落的墊子上睡覺，肚子會起伏、尾巴會搖；快被壓到時抬頭瞪人，封箱前自己跳出來。
internal sealed class SleepyCat : MonoBehaviour
{
    Transform body, head, shut, open, tail, cushion;
    V headRest, tailRest;
    float age, alert, stand, hopAge=9, hopLength=1, flip;
    V from, to; float turnFrom, turnTo;
    System.Action landed;
    internal bool awake;

    internal void Build(MovingYard yard)
    {
        const float K=PackItem.Cell;
        Transform Part(string n,Transform parent,V p) { var t=yard.Copy(n,parent); t.localRotation=Quaternion.identity; t.localPosition=p; return t; }
        cushion=Part("Kitty_Cushion",transform,V.zero);
        body=new GameObject("Cat body").transform; body.SetParent(transform,false);
        Part("Kitty_Body",body,V.zero);
        headRest=new V(1.02f*K,.02f*K,-.02f*K); tailRest=new V(-.30f*K,-.24f*K,.10f*K);
        head=Part("Kitty_Head",body,headRest);
        shut=Part("Kitty_Shut",head,V.zero); open=Part("Kitty_Open",head,V.zero);
        tail=Part("Kitty_Tail",body,tailRest);
        open.gameObject.SetActive(false);
    }

    /// 有東西快壓下來了：抬頭看一下。
    internal void Glare() => alert=1.4f;
    internal bool Glaring => alert>0;

    /// 墊子留在箱子裡，貓才跳出去。
    internal void LeaveBed(Transform box) => cushion.SetParent(box,true);

    /// 不帶睡墊的時候（到處跑的時候）。
    internal void NoBed() => cushion.gameObject.SetActive(false);

    /// 跳到父物件座標的某一點，並轉到 yaw。
    internal void Hop(V target,float yaw,float seconds,System.Action done=null)
    {
        from=transform.localPosition; to=target; turnFrom=transform.localEulerAngles.y; turnTo=yaw; hopAge=0; hopLength=seconds; awake=true; landed=done;
    }

    internal void Tick(float dt)
    {
        age+=dt; alert-=dt; hopAge+=dt;
        bool up=awake || alert>0;
        stand=Mathf.MoveTowards(stand,up?1:0,dt*7);
        shut.gameObject.SetActive(!up); open.gameObject.SetActive(up);
        float breath=Mathf.Sin(age*(awake?3.2f:1.7f));
        body.localScale=new V(1-.012f*breath,1+.035f*breath+(awake?.08f:0),1-.012f*breath);
        head.localPosition=headRest+V.up*(.07f*stand+.008f*breath);
        head.localRotation=Quaternion.Euler(0,alert>0 && !awake?-22*stand:awake?8*Mathf.Sin(age*.9f):0,alert>0 && !awake?4*Mathf.Sin(age*24)*Mathf.Clamp01(alert):3*breath*stand);
        tail.localRotation=Quaternion.Euler(0,(up?26:9)*Mathf.Sin(age*(up?5:1.4f)),0);
        if(hopAge<=hopLength)
        {
            float u=hopAge/hopLength;
            transform.localPosition=V.Lerp(from,to,u)+V.up*(4*u*(1-u)*.75f);
            transform.localRotation=Quaternion.Euler(0,Mathf.LerpAngle(turnFrom,turnTo,u),0);
            flip=0;
        }
        else if(landed!=null || flip<1)
        {
            if(flip<=0 && awake) { transform.localPosition=to; transform.localRotation=Quaternion.Euler(0,turnTo,0); }
            flip=1; var d=landed; landed=null; d?.Invoke();
        }
    }
}
}
