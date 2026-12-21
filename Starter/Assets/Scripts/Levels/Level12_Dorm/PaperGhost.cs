using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level12_Dorm
{
/// 紙片鬼的立牌：黑墨外框、牛皮紙背，表情 0 壞笑、1 被照到僵住、2 哭著逃走、3 撲上來。
/// 位置由守夜流程決定；這裡只管轉向鏡頭、上下飄、被照時的抖動與紙邊翻動。
internal sealed class PaperGhost : MonoBehaviour
{
    internal Transform sheet;
    readonly List<GameObject> faces=new();
    internal readonly List<Transform> hands=new();
    int face=-1;
    float age, seed;
    internal float shiver, lean, bob=1, height=1.2f;
    internal bool flip, billboard=true;
    internal V head;          // local point the flashlight has to hit
    internal float radius=.3f;

    /// 立牌零件要在父物件仍在原點時取出，之後才移動。
    internal void Build(DormRoom room,string prefix,int count,int handCount,V headAt)
    {
        seed=Random.value*9; head=headAt;
        sheet=new GameObject("Sheet").transform; sheet.SetParent(transform,false);
        Transform Part(string n,Transform parent) { var t=room.Take(n,parent); t.gameObject.SetActive(true); foreach(Transform c in t) c.gameObject.SetActive(true); return t; }
        Part(prefix+"_Body",sheet);
        for(int i=0;i<count;i++) faces.Add(Part(prefix+"_Face"+i,sheet).gameObject);
        for(int i=0;i<handCount;i++)
        {
            var h=room.Copy(prefix+"_Hand",room.transform); h.gameObject.SetActive(false);
            foreach(Transform c in h) c.gameObject.SetActive(true);
            hands.Add(h);
        }
        if(handCount>0) room.Hide(prefix+"_Hand");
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

    /// 只露出一隻手或帽子時，手電筒要照的是看得到的那個地方。
    internal V? aim;
    internal V Focus => aim ?? transform.TransformPoint(head);

    internal void Show(bool on) { if(gameObject.activeSelf!=on) gameObject.SetActive(on); }

    /// 面向 eye（只轉水平方向），倒掛時繞前後軸翻過來。
    internal void Tick(float dt,V eye)
    {
        age+=dt;
        if(billboard)
        {
            var to=eye-transform.position; to.y=0;
            if(to.sqrMagnitude>.001f) transform.rotation=Quaternion.LookRotation(-to)*(flip?Quaternion.Euler(0,0,180):Quaternion.identity);
        }
        // 被照到時：小幅高頻抖動，紙片左右扭；平常慢慢飄。
        float s=shiver;
        var jitter=new V(Mathf.Sin(age*61+seed)*.018f,Mathf.Sin(age*47+seed*2)*.012f,0)*s;
        float drift=Mathf.Sin(age*1.7f+seed)*.03f*bob*(1-s);
        sheet.localPosition=jitter+V.up*drift;
        sheet.localRotation=Quaternion.Euler(lean+Mathf.Sin(age*33+seed)*4*s,Mathf.Sin(age*29+seed)*9*s,Mathf.Sin(age*1.3f+seed)*3*(1-s)+Mathf.Sin(age*53)*5*s);
        sheet.localScale=new V(1+.04f*s*Mathf.Sin(age*70),1-.03f*s*Mathf.Sin(age*70+1),1);
    }
}
}
