using UnityEngine;

namespace MingChuan.Level08_Tech
{
/// 回收機「吞吞」：吃紫電池，吐好電池。
internal sealed class Gulp : MonoBehaviour
{
    Transform root, body, jaw, eyeL, eyeR;
    float open, openNow, chew, squash, look;
    internal float hungry;
    Vector3 watch;

    internal void Build(TechLab lab)
    {
        root=lab.Group("Gulp",Vector3.zero);
        transform.SetParent(root,false);
        body=lab.Take("Gulp_Body",root); jaw=lab.Take("Gulp_Jaw",body); eyeL=lab.Take("Gulp_EyeL",body); eyeR=lab.Take("Gulp_EyeR",body);
        root.localPosition=TechLab.GulpAt;
        root.localRotation=Quaternion.Euler(0,-90,0);
    }

    /// 換房間時跟著阿推過來；在線圈井裡掛在吊具上，會輕輕晃。
    internal void Go(Room room) { var (at,yaw)=TugMap.Gulp(room); place=TechLab.U(at); facing=yaw; hung=room==Room.Well; root.localPosition=place; root.localRotation=Quaternion.Euler(0,yaw,0); }
    Vector3 place; float facing; bool hung; internal float swell;
    internal bool Shown { set { if(root.gameObject.activeSelf!=value) root.gameObject.SetActive(value); } }
    /// 嘴巴的世界座標，電池要丟進這裡。
    internal Vector3 Mouth => root.TransformPoint(new Vector3(0,1.38f,.15f));
    internal void Open(float k) => open=k;
    internal void Chew(float seconds) { chew=seconds; open=0; squash=.25f; }
    internal bool Chewing => chew>0;

    internal void Tick(float dt,Vector3 player)
    {
        float t=Time.time;
        chew-=dt; if(hung) root.localRotation=Quaternion.Euler(2*Mathf.Sin(t*1.1f),facing,2.5f*Mathf.Sin(t*.8f));
        watch=player;
        // 吞吞看得到玩家手上的紫電池時會張嘴等著吃。
        float want=chew>0?.25f+.25f*Mathf.Abs(Mathf.Sin(t*11)):open+hungry*(.18f+.06f*Mathf.Sin(t*6));
        openNow=Mathf.Lerp(openNow,want,1-Mathf.Exp(-(chew>0?20:9)*dt));
        jaw.localRotation=Quaternion.Euler(-48*openNow,0,0);
        squash=Mathf.Lerp(squash,chew>0?.12f*Mathf.Sin(t*22):0,1-Mathf.Exp(-12*dt));
        body.localScale=new Vector3(1+squash*.6f+swell,1-squash+swell*.6f,1+squash*.6f+swell);
        var d=root.InverseTransformPoint(player);
        look=Mathf.Lerp(look,Mathf.Clamp(Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,-35,35),1-Mathf.Exp(-6*dt));
        eyeL.localRotation=eyeR.localRotation=Quaternion.Euler(-10*openNow+3*Mathf.Sin(t*2),look,0);
    }
}

/// 主機嘴裡的紫霧巨核。
internal sealed class FogCore : MonoBehaviour
{
    internal Transform root;
    Transform body, eyeL, eyeR, mouth, goo;
    internal Vector3 home=new(0,1.92f,17.9f);
    internal float progress, tension, sway, puff, gulpIn; internal int phase, pole; internal Material skin;
    internal bool free;
    float shake;

    internal void Build(TechLab lab)
    {
        root=lab.Group("Core",Vector3.zero);
        transform.SetParent(root,false);
        body=lab.Take("Core_Body",root); skin=lab.Skin(body,"LibGlow"); eyeL=lab.Take("Core_EyeL",body); eyeR=lab.Take("Core_EyeR",body); mouth=lab.Take("Core_Mouth",body); goo=lab.Take("Core_Goo",body);
        root.localPosition=home;
        root.localRotation=Quaternion.Euler(0,180,0);
    }

    /// 磁束吸住的位置：核心臉的正中央。
    internal Vector3 Grip => root.TransformPoint(new Vector3(0,.05f,1.30f));

    internal void Pose(float dt,bool hooked,int act)
    {
        if(free) return;
        float t=Time.time;
        shake=Mathf.Lerp(shake,hooked?(act==2?1:act==1?.6f:.25f+tension*.5f):.1f,1-Mathf.Exp(-8*dt));
        float j=shake*(Mathf.PerlinNoise(t*28,3)-.5f);
        root.localPosition=home+Vector3.back*(progress*1.5f+(hooked?.08f*tension:0))+new Vector3(j*.12f+sway*.25f,j*.05f,0);
        root.localRotation=Quaternion.Euler(j*5,180+sway*8,j*7);
        float squint=act==2?1:act==3?-.6f:0;
        eyeL.localScale=eyeR.localScale=new Vector3(1,Mathf.Clamp(1-.45f*squint+.08f*Mathf.Sin(t*7),.35f,1.3f),1);
        mouth.localScale=new Vector3(1+.25f*gulpIn,1+.35f*Mathf.Abs(Mathf.Sin(t*(act==2?20:4)))*(hooked?1:.4f)+puff*.8f+gulpIn*2.2f,1);
        body.localScale=new Vector3(1+.10f*puff,1+.10f*puff,1+.06f*puff-.08f*gulpIn);
        // 最後一段整顆會換極，三圈光環就是現在的顏色
        skin.SetColor("_Tint",phase==2?MagnetGun.Pole(pole)*1.3f:Color.white); skin.SetFloat("_Emit",phase==2?2.6f+1.2f*Mathf.Sin(t*10):1.5f);
        goo.localScale=new Vector3(1,1,1+progress*.9f+tension*.2f);
    }
}
}
