using System.Collections.Generic;
using UnityEngine;

namespace MingChuan.Level07_Language
{
/// 紫霧偽裝王。每蓋中一個破綻掉一件偽裝，現形後到處探頭。
internal sealed class FogImpostor : MonoBehaviour
{
    /// xyz 是探頭位置，w 是大小。
    internal static readonly Vector4[] spots={new(-.75f,.95f,2.55f,.86f),new(1.0f,.80f,2.55f,.86f),new(2.65f,1.72f,3.0f,.84f),new(-2.7f,1.62f,3.1f,.80f)};
    sealed class Piece { public Transform body; public Vector3 speed; public float spin, age=-1; }
    readonly List<Piece> pieces=new();
    readonly Transform[] hands=new Transform[2];
    Transform root, eyes, grin, dizzy;
    internal Vector3 goal;
    internal float size=1, dizzyTime, speed=9;
    internal bool scared;
    float age, shake;
    internal Vector3 Center => transform.TransformPoint(Vector3.up*1.15f);

    internal void Build(CustomsStage stage,bool dressed)
    {
        root=stage.Group("Fog",Vector3.zero,transform);
        stage.Copy("FogBody",root);
        eyes=stage.Copy("FogEyes",root); grin=stage.Copy("FogGrin",root); dizzy=stage.Copy("FogDizzy",root);
        for(int i=0;i<2;i++) hands[i]=stage.Copy("FogHand",root);
        if(!dressed) return;
        var c=gameObject.AddComponent<BoxCollider>();
        c.center=Vector3.up; c.size=new(1.9f,2.4f,.3f);
        void Wear(string name,Vector3 p)
        {
            var t=stage.Copy(name,root);
            t.localPosition=p;
            pieces.Add(new Piece{body=t,speed=new(Random.Range(-1.5f,1.5f),5.5f,-1.4f),spin=Random.Range(200,420)*(pieces.Count%2==0?1:-1)});
        }
        Wear("BossHat",new(0,1.76f,0)); Wear("BossStache",new(0,.89f,0)); Wear("BossCoat",new(0,-.86f,-.02f));
    }

    internal void Seat(Vector3 p) { goal=p; transform.localPosition=p; }
    internal void Hurt() { dizzyTime=.75f; shake=1; }
    internal void Strip()
    {
        shake=1;
        foreach(var p in pieces) if(p.age<0) { p.age=0; return; }
    }

    internal void Tick(float dt)
    {
        age+=dt; dizzyTime-=dt;
        shake=Mathf.MoveTowards(shake,0,dt*1.5f);
        transform.localPosition=Vector3.Lerp(transform.localPosition,goal,1-Mathf.Exp(-speed*dt));
        float wobble=.035f*Mathf.Sin(age*5);
        transform.localScale=new Vector3(size*(1+wobble),size*(1-wobble),size);
        root.localRotation=Quaternion.Euler(0,0,3*Mathf.Sin(age*2.2f)+18*shake*Mathf.Sin(age*40));
        bool stunned=dizzyTime>0, bare=!pieces.Exists(p=>p.age<0);
        eyes.gameObject.SetActive(!stunned); grin.gameObject.SetActive(!stunned && !scared); dizzy.gameObject.SetActive(stunned);
        eyes.localPosition=new(0,scared?.16f:0,0);
        for(int i=0;i<2;i++)
        {
            float q=i*2-1;
            hands[i].gameObject.SetActive(bare);
            hands[i].localPosition=new(q*(1.22f+.06f*Mathf.Sin(age*6+i)),scared?1.75f:.95f+.16f*Mathf.Sin(age*7+i*2),-.25f);
            hands[i].localRotation=Quaternion.Euler(0,0,20*Mathf.Sin(age*9+i));
        }
        foreach(var p in pieces)
        {
            if(p.age<0 || !p.body.gameObject.activeSelf) continue;
            p.age+=dt; p.speed.y-=11*dt;
            p.body.localPosition+=p.speed*dt;
            p.body.Rotate(0,0,p.spin*dt);
            if(p.age>2) p.body.gameObject.SetActive(false);
        }
    }
}
}
