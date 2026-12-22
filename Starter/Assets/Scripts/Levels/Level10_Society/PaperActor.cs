using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level10_Society
{
/// 紙片立牌角色：永遠轉向鏡頭。換臉、說話點頭、被反駁往後仰、發抖、跳、鞠躬、張翅膀，崩潰時整張紙打轉。
internal sealed class PaperActor : MonoBehaviour
{
    internal Who who;
    internal float size=1, armRest, armGoal;
    internal bool talking, cheering;
    /// 紫霧露出來多少（只有鷹川有）、翅膀張開、一直抖。
    internal float haunted, tremble; internal bool wings;
    Transform sheet, head, arm, veil; readonly Transform[] wing=new Transform[2];
    readonly List<GameObject> faces=new();
    int face=-1;
    float age, seed, hit=9, shake, pop, armNow, spin=9, spins=1, fall, fallGoal, hop, jump=9, bow=9, spread, wave=9;
    V goal; bool walking;

    internal void Build(CourtStage stage,Who role,string prefix,int count)
    {
        who=role; seed=Random.value*9;
        sheet=new GameObject("Sheet").transform; sheet.SetParent(transform,false);
        Transform Part(string n,Transform parent) { var t=stage.Take(n,parent); foreach(Transform c in t) c.gameObject.SetActive(true); return t; }
        Part(prefix+"_Body",sheet);
        head=Part(prefix+"_Head",sheet);
        for(int i=0;i<count;i++) { var f=Part(prefix+"_Face"+i,head); faces.Add(f.gameObject); }
        if(role!=Who.Ali) arm=Part(prefix+"_Arm",sheet);
        if(role==Who.Eagle)
        {
            veil=Part("Eagle_Veil",sheet); veil.gameObject.SetActive(false);
            for(int i=0;i<2;i++) { wing[i]=Part("Eagle_Wing"+"LR"[i],sheet); wing[i].gameObject.SetActive(false); }
        }
        Face(0);
    }

    internal void Face(int i)
    {
        i=Mathf.Clamp(i,0,faces.Count-1);
        if(i==face) return;
        face=i; pop=1;
        for(int k=0;k<faces.Count;k++) faces[k].SetActive(k==i);
    }
    internal int CurrentFace => face;
    internal int Faces => faces.Count;

    internal void Hit() { hit=0; shake=.6f; }
    internal void Shake(float s) => shake=Mathf.Max(shake,s);
    internal void Spin(float turns=2) { spin=0; spins=turns; }
    internal void Jump() => jump=0;
    internal void Bow() => bow=0;
    internal void Wave() => wave=0;
    internal void Fall(bool down) => fallGoal=down?1:0;
    /// 回到剛上場的樣子。
    internal void Calm() { fall=fallGoal=0; spin=hit=jump=bow=wave=9; shake=tremble=haunted=armGoal=0; wings=talking=cheering=false; Face(0); }
    internal V Center => transform.position+transform.up*1.35f*size;

    internal void Walk(V to) { goal=to; walking=true; }
    internal void Place(V at) { transform.localPosition=at; goal=at; walking=false; }
    internal bool Arrived => !walking;
    internal V Spot => goal;

    internal void Tick(float dt,Camera cam)
    {
        age+=dt; hit+=dt; spin+=dt; jump+=dt; bow+=dt; wave+=dt;
        pop=Mathf.MoveTowards(pop,0,dt*6);
        shake=Mathf.MoveTowards(shake,0,dt*1.2f);
        fall=Mathf.MoveTowards(fall,fallGoal,dt*3.5f);
        if(walking)
        {
            var p=transform.localPosition; var d=goal-p; d.y=0;
            float step=dt*3.6f;
            hop+=dt*11;
            if(d.magnitude<=step) { p.x=goal.x; p.z=goal.z; walking=false; }
            else p+=d.normalized*step;
            p.y=goal.y+(walking?Mathf.Abs(Mathf.Sin(hop))*.12f:0);
            transform.localPosition=p;
        }
        // 轉向鏡頭；換邊時看得到紙板的厚度。
        if(cam)
        {
            var to=cam.transform.position-transform.position; to.y=0;
            if(to.sqrMagnitude>.01f) transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(-to),1-Mathf.Exp(-9*dt));
        }
        float k=hit<.12f?hit/.12f:Mathf.Exp(-(hit-.12f)*4.5f)*Mathf.Cos((hit-.12f)*13);
        if(hit>3) k=0;
        float sp=spin<.55f*spins?Mathf.SmoothStep(0,1,spin/(.55f*spins))*360*spins:0;
        float quiver=Mathf.Max(shake*5,tremble*1.1f), jitter=quiver>0?Mathf.Sin(age*61)*quiver:0;
        float cheer=cheering?Mathf.Abs(Mathf.Sin(age*7.5f+seed))*.16f:0, up=jump<.42f?Mathf.Sin(jump/.42f*Mathf.PI)*.34f:0, dip=bow<1.5f?Mathf.SmoothStep(0,1,Mathf.Min(bow*4,(1.5f-bow)*4)):0;
        spread=Mathf.MoveTowards(spread,wings?1:0,dt*4); float glide=spread*(.16f+.05f*Mathf.Sin(age*7));
        sheet.localRotation=Quaternion.Euler(38*k+fall*84-dip*34,sp,jitter+2*Mathf.Sin(age*1.3f+seed));
        sheet.localPosition=new V(Mathf.Max(shake,tremble*.25f)*.03f*Mathf.Sin(age*47),cheer+up+glide,0);
        sheet.localScale=new V(1-.10f*pop*(hit<.3f?1:0),1+.012f*Mathf.Sin(age*2.3f+seed),1)*size;
        float nod=talking?Mathf.Sin(age*15)*.5f+.5f:0;
        if(head)
        {
            head.localRotation=Quaternion.Euler(-nod*4,0,Mathf.Sin(age*1.7f+seed)*2.5f+(talking?Mathf.Sin(age*9)*2:0)+(haunted>0?6*haunted*Mathf.Sin(age*2.1f):0));
            head.localScale=V.one*(1+.12f*pop);
        }
        if(arm)
        {
            float wag=cheering?Mathf.Sin(age*12)*25:wave<1.1f?Mathf.Sin(wave*17)*20+42*Mathf.Min(1,Mathf.Min(wave*7,(1.1f-wave)*7)):0;
            armNow=Mathf.Lerp(armNow,armGoal+armRest,1-Mathf.Exp(-10*dt));
            arm.localRotation=Quaternion.Euler(0,0,armNow+wag+(talking?Mathf.Sin(age*6)*4:0));
            if(who==Who.Eagle) arm.gameObject.SetActive(spread<.05f);
        }
        if(who!=Who.Eagle) return;
        for(int i=0;i<2;i++)
        {
            float s=i==0?-1:1;
            wing[i].gameObject.SetActive(spread>.05f); wing[i].localScale=V.one*Mathf.Lerp(.3f,1,spread);
            wing[i].localRotation=Quaternion.Euler(0,0,s*(-50*(1-spread)+16*Mathf.Sin(age*7+i*.2f)*spread));
        }
        veil.gameObject.SetActive(haunted>.02f); veil.localScale=V.one*Mathf.Lerp(.86f,1.03f+.02f*Mathf.Sin(age*3),haunted);
    }
}
}
