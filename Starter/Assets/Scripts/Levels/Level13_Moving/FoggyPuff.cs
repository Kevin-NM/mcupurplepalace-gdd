using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level13_Moving
{
/// 一小團紫霧：圓滾滾、會東張西望，被擠到就瞇眼，沒地方躲就噗一聲變成白煙。
internal sealed class FoggyPuff : MonoBehaviour
{
    Transform body, open, shut;
    V from, to; float hop=9, squash, speed, age, scare, look, size;
    internal bool gone; internal float scale=1, scaleGoal=1, plump;     // plump 是被壓扁的程度
    internal Vector3Int cell;

    internal void Build(MovingYard yard,V at,float big,float seed)
    {
        size=big; age=seed; body=new GameObject("Puff").transform; body.SetParent(transform,false);
        Transform Part(string n) { var t=yard.Copy(n,body); t.localPosition=V.zero; t.localRotation=Quaternion.identity; return t; }
        Part("Foggy_Body"); open=Part("Foggy_Open"); shut=Part("Foggy_Shut");
        transform.localPosition=from=to=at; transform.localScale=V.one*.01f; scale=.01f;
    }
    internal void Hop(V target) { from=transform.localPosition; to=target; hop=0; scare=1.1f; }
    internal void Squeeze(float k) { speed-=k*9; scare=.9f; }
    internal void Pop() { gone=true; scaleGoal=0; scare=9; speed+=6; }
    internal void At(V p) { from=to=p; hop=9; }

    internal void Tick(float dt,V eye)
    {
        age+=dt; scare-=dt; hop+=dt/.34f;
        speed+=(-300*squash-13*speed)*dt; squash=Mathf.Clamp(squash+speed*dt,-.4f,.4f);
        if(hop<1) transform.localPosition=V.Lerp(from,to,hop)+V.up*(4*hop*(1-hop)*.30f);
        else { if(hop-dt/.34f<1) Squeeze(.5f); transform.localPosition=to; }
        scale=Mathf.MoveTowards(scale,scaleGoal,dt*(gone?7:3)*Mathf.Max(1,scaleGoal));
        float k=scale*size, flat=squash-plump*.5f;
        transform.localScale=new V(1-flat*.6f,1+flat+.04f*Mathf.Sin(age*3.1f),1-flat*.6f)*Mathf.Max(.001f,k);
        look=Mathf.Lerp(look,Mathf.Sin(age*.7f)*34,1-Mathf.Exp(-4*dt));
        var d=eye-transform.position; d.y=0; if(d.sqrMagnitude>.01f) body.rotation=Quaternion.LookRotation(-d)*Quaternion.Euler(0,look,scare>0?9*Mathf.Sin(age*34):0);
        bool closed=scare>0 || Mathf.Repeat(age,3.4f)<.12f; open.gameObject.SetActive(!closed); shut.gameObject.SetActive(closed);
        if(gone && scale<=.001f) gameObject.SetActive(false);
    }
}
}
