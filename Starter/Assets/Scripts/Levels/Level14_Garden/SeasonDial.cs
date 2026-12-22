using UnityEngine;
using V = UnityEngine.Vector3;

namespace MingChuan.Level14_Garden
{
/// 拿在熊掌上的四季轉盤。指針指著哪個字，現在就是哪一季。
internal sealed class SeasonDial : MonoBehaviour
{
    Transform hand, disc; readonly Bouncy kick=new(); float angle, speed, goal, sway; V rest; internal bool away;
    internal V Tip => hand.position;

    internal void Build(GardenStage s,Transform eye,int season)
    {
        hand=new GameObject("Hand").transform; hand.SetParent(eye,false); rest=new V(.33f*eye.GetComponent<Camera>().aspect,-.385f,.86f); hand.localPosition=rest; hand.localScale=V.one*.235f;
        foreach(var n in new[]{"Dial_Frame","Dial_Paw","Dial_Disc"}) { var t=s.Take(n); t.SetParent(hand,false); t.localPosition=V.zero; t.localRotation=Quaternion.identity; t.localScale=V.one; if(n=="Dial_Disc") disc=t; PaintedStage.Shadows(t,false); s.Flat(t); }
        goal=angle=season*90;
    }
    /// 走最短的方向轉過去，轉過頭再彈回來。
    internal void Turn(int season) { goal=angle+Mathf.DeltaAngle(angle,season*90); if(Mathf.Abs(goal-angle)>179) goal=angle+180; kick.v=2.4f; }
    internal void Bump() => kick.v=1.2f;
    internal void Tick(float dt,float stride,float turn)
    {
        for(int i=0;i<2;i++) { speed+=((goal-angle)*210-speed*15)*dt*.5f; angle+=speed*dt*.5f; }
        disc.localRotation=Quaternion.Euler(0,0,angle); float k=kick.Tick(0,dt,120,11); sway=Mathf.Lerp(sway,Mathf.Clamp(turn*.6f,-6,6),1-Mathf.Exp(-10*dt));
        hand.localPosition=V.Lerp(hand.localPosition,rest+new V(.008f*Mathf.Sin(stride),.010f*Mathf.Abs(Mathf.Cos(stride))+k*.35f-(away?.6f:0),-k*.25f),1-Mathf.Exp(-18*dt)); hand.localRotation=Quaternion.Euler(8+k*40,9,-sway-4);
    }
}
}
