using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level11_Teaching
{
/// 考場裡的紙片立牌：同學面向黑板低頭寫字，教授在講台邊左右巡視。可以回頭盯人、倒立、轉身歡呼。
internal sealed class ExamStandee : MonoBehaviour
{
    internal Transform sheet, head;
    readonly List<GameObject> faces=new();
    int face=-1;
    float age, seed, hop, turnNow;
    internal bool proctor, cheering, staring, flipped;
    internal float height=1.2f, baseYaw;

    /// 立牌零件要在父物件仍在原點時取出，之後才移動。
    internal void Build(ExamHall hall,string prefix,int count,bool arm)
    {
        seed=Random.value*9;
        sheet=new GameObject("Sheet").transform; sheet.SetParent(transform,false);
        Transform Part(string n,Transform parent) { var t=hall.Take(n,parent); t.gameObject.SetActive(true); foreach(Transform c in t) c.gameObject.SetActive(true); return t; }
        Part(prefix+"_Body",sheet);
        head=Part(prefix+"_Head",sheet);
        for(int i=0;i<count;i++) faces.Add(Part(prefix+"_Face"+i,head).gameObject);
        if(arm) Part(prefix+"_Arm",sheet);
        Face(0);
    }

    internal void Face(int i)
    {
        i=Mathf.Clamp(i,0,faces.Count-1);
        if(i==face) return;
        face=i;
        for(int k=0;k<faces.Count;k++) faces[k].SetActive(k==i);
    }
    internal int CurrentFace => face;

    internal void Normal() { cheering=staring=flipped=false; hop=0; Face(0); turnNow=0; Tick(0,V.zero); }

    internal void Tick(float dt,V eye)
    {
        age+=dt;
        float want=0;
        if(staring || cheering)
        {
            // 轉向鏡頭：只轉水平方向，換邊時看得到紙板厚度。
            var to=eye-transform.position; to.y=0;
            if(to.sqrMagnitude>.01f) want=Mathf.DeltaAngle(baseYaw,Quaternion.LookRotation(-to).eulerAngles.y);
        }
        turnNow=dt<=0?want:Mathf.LerpAngle(turnNow,want,1-Mathf.Exp(-(staring?3.5f:8)*dt));
        transform.localRotation=Quaternion.Euler(0,baseYaw+turnNow,0);
        hop=cheering?hop+dt*9:0;
        float jump=cheering?Mathf.Abs(Mathf.Sin(hop+seed))*.16f:0;
        if(proctor)
        {
            // 慢慢左右巡視；倒立時繞立牌中心翻過去。
            float scan=11*Mathf.Sin(age*.45f+seed);
            sheet.localRotation=Quaternion.Euler(0,cheering?0:scan,flipped?180:0);
            sheet.localPosition=new V(0,flipped?height:jump,0);
            if(head) head.localRotation=Quaternion.Euler(-2*Mathf.Sin(age*.9f),0,2*Mathf.Sin(age*.7f+seed));
            return;
        }
        // 同學：低頭寫字（立牌正面是 -z，負的 x 角度往前低頭）、偶爾伸個懶腰。盯人時頭微微歪著。
        float write=staring||cheering?0:1;
        sheet.localRotation=Quaternion.Euler(-write*(4+1.5f*Mathf.Sin(age*1.3f+seed)),0,write*1.2f*Mathf.Sin(age*.8f+seed)+(cheering?6*Mathf.Sin(hop*.5f):0));
        sheet.localPosition=new V(0,jump,0);
        if(head) head.localRotation=staring?Quaternion.Euler(0,0,9+3*Mathf.Sin(age*.6f)):Quaternion.Euler(-write*(9+4*Mathf.Sin(age*2.4f+seed*2)),0,write*3*Mathf.Sin(age*1.1f+seed));
    }
}
}
