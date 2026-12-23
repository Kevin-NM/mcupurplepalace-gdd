using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level11_Teaching
{
/// 考場裡的紙片立牌：同學面向黑板低頭寫字，教授在講台邊左右巡視。可以打瞌睡、伸懶腰、回頭盯人、招手、倒立、轉身歡呼。
internal sealed class ExamStandee : MonoBehaviour
{
    internal Transform sheet, head, arm, horns;
    readonly List<GameObject> faces=new();
    int face=-1;
    float age, seed, hop, turnNow;
    internal bool proctor, cheering, staring, flipped, waving, asleep, stretching;
    internal float height=1.2f, baseYaw;

    /// 立牌零件要在父物件仍在原點時取出，之後才移動。
    internal void Build(ExamHall hall,string prefix,int count,bool withArm)
    {
        sheet=new GameObject("Sheet").transform; sheet.SetParent(transform,false);
        Transform Part(string n,Transform parent) { var t=hall.Take(n,parent); t.gameObject.SetActive(true); foreach(Transform c in t) c.gameObject.SetActive(true); return t; }
        Part(prefix+"_Body",sheet);
        var h=Part(prefix+"_Head",sheet);
        for(int i=0;i<count;i++) Part(prefix+"_Face"+i,h);
        if(withArm) Part(prefix+"_Arm",sheet);
        if(prefix=="Prof") Part("Prof_Horns",h);
        Bind(prefix);
    }

    /// 找回自己身上的零件；複製出來的立牌也用這個接上。
    void Bind(string prefix)
    {
        name=prefix; seed=Random.value*9; faces.Clear(); face=-1;
        sheet=transform.Find("Sheet"); head=sheet.Find(prefix+"_Head pivot"); arm=sheet.Find(prefix+"_Arm pivot"); horns=head.Find("Prof_Horns pivot");
        for(int i=0;i<4;i++) { var f=head.Find(prefix+"_Face"+i+" pivot"); if(f) faces.Add(f.gameObject); }
        Face(0);
    }

    internal ExamStandee Twin(Transform parent)
    {
        string prefix=name;
        var t=Instantiate(gameObject,parent).GetComponent<ExamStandee>();
        t.Bind(prefix); t.baseYaw=baseYaw; t.height=height; t.gameObject.SetActive(true); t.Normal();
        return t;
    }

    internal void Face(int i)
    {
        i=Mathf.Clamp(i,0,faces.Count-1);
        if(i==face) return;
        face=i;
        for(int k=0;k<faces.Count;k++) faces[k].SetActive(k==i);
    }
    internal int CurrentFace => face;
    internal string Pose => $"{face}{(staring?1:0)}{(flipped?1:0)}{(waving?1:0)}{(asleep?1:0)}{(stretching?1:0)}{(horns && !horns.gameObject.activeSelf?1:0)}";

    internal void Normal() { cheering=staring=flipped=waving=asleep=stretching=false; if(horns) horns.gameObject.SetActive(true); hop=0; Face(0); turnNow=0; Tick(0,V.zero); }

    internal void Tick(float dt,V eye)
    {
        age+=dt;
        float want=0;
        if(staring || cheering)
        {
            // 轉向鏡頭：只轉水平方向，換邊時看得到紙板厚度。
            var to=eye-transform.position; to.y=0;
            if(to.sqrMagnitude>.01f) want=Mathf.DeltaAngle(baseYaw,Quaternion.LookRotation(-to).eulerAngles.y-(transform.parent?transform.parent.eulerAngles.y:0));
        }
        turnNow=dt<=0?want:Mathf.LerpAngle(turnNow,want,1-Mathf.Exp(-(staring?3.5f:8)*dt));
        transform.localRotation=Quaternion.Euler(0,baseYaw+turnNow,0);
        hop=cheering?hop+dt*9:0;
        float jump=cheering?Mathf.Abs(Mathf.Sin(hop+seed))*.16f:0;
        if(arm && !proctor) { arm.gameObject.SetActive(waving || cheering); arm.localRotation=Quaternion.Euler(0,0,14*Mathf.Sin(age*7)); }
        if(proctor)
        {
            // 慢慢左右巡視；倒立時繞立牌中心翻過去。
            float scan=staring?0:11*Mathf.Sin(age*.45f+seed);
            sheet.localRotation=Quaternion.Euler(0,cheering?0:scan,flipped?180:0);
            sheet.localPosition=new V(0,flipped?height:jump,0);
            if(head) head.localRotation=Quaternion.Euler(-2*Mathf.Sin(age*.9f),0,2*Mathf.Sin(age*.7f+seed));
            return;
        }
        if(asleep)
        {
            // 趴在桌上，慢慢呼吸
            float breath=Mathf.Sin(age*1.5f+seed);
            sheet.localRotation=Quaternion.Euler(-24-1.5f*breath,0,5); sheet.localPosition=new V(0,0,0);
            if(head) head.localRotation=Quaternion.Euler(-26-3*breath,0,13);
            return;
        }
        // 同學：低頭寫字（立牌正面是 -z，負的 x 角度往前低頭）、偶爾伸個懶腰。盯人時頭微微歪著。
        float write=staring||cheering?0:1, reach=stretching?Mathf.SmoothStep(0,1,Mathf.PingPong(age*.45f+seed,1.6f)-.4f):0;
        sheet.localRotation=Quaternion.Euler(-write*(4+1.5f*Mathf.Sin(age*1.3f+seed))+15*reach,0,write*1.2f*Mathf.Sin(age*.8f+seed)+(cheering?6*Mathf.Sin(hop*.5f):0));
        sheet.localPosition=new V(0,jump,0); sheet.localScale=new V(1-.04f*reach,1+.10f*reach,1);
        if(head) head.localRotation=staring?Quaternion.Euler(0,0,9+3*Mathf.Sin(age*.6f)):Quaternion.Euler(-write*(9+4*Mathf.Sin(age*2.4f+seed*2))+22*reach,0,write*3*Mathf.Sin(age*1.1f+seed));
    }
}
}
