using UnityEngine;
using V=UnityEngine.Vector3;

namespace MingChuan.Level05_Gym
{
/// 小熊外觀、落點標記與鏡頭。
internal sealed class GymRunnerView : MonoBehaviour
{
    BearRig bear;
    Transform marker;
    Camera eye;
    GymCourseBuilder course;
    float height, lead, spin;
    internal V input;
    internal float rise;
    internal bool celebrating;

    internal void Build(GymCourseBuilder builder,Camera camera)
    {
        course=builder;
        eye=camera;
        bear=new GameObject("Relay bear").AddComponent<BearRig>();
        bear.transform.SetParent(course.transform,false);
        bear.Build(course);
        bear.size=.94f;
        marker=course.Card("Landing",course.Flat(1.7f),course.Glow(0,new Color(1.1f,.85f,.25f),Resources.Load<Texture2D>("LibRing"))).transform;
    }

    internal void Snap() { height=transform.localPosition.y; lead=0; }
    internal void Land(float speed) => bear.Bounce(-Mathf.Clamp(speed*.05f,.2f,.8f));
    internal void Leap(float power) => bear.Bounce(power);
    internal void Hurt() => bear.Hurt();

    internal void Render(bool first,float pitch,bool grounded)
    {
        float dt=Mathf.Min(Time.deltaTime,.05f);
        if(bear.gameObject.activeSelf==first) bear.gameObject.SetActive(!first);
        eye.fieldOfView=first?82:50;
        bear.cheering=celebrating;
        if(celebrating) input=V.zero;
        bear.transform.localPosition=transform.localPosition;
        var face=transform.localRotation;
        if(input.sqrMagnitude>.01f) face*=Quaternion.LookRotation(input);
        else face=celebrating?face*Quaternion.Euler(0,180,0):bear.transform.localRotation; // 通關時轉身面向鏡頭
        bear.transform.localRotation=Quaternion.RotateTowards(bear.transform.localRotation,face,780*dt);
        bear.Pose(input.magnitude,grounded||celebrating,rise,dt);
        if(first)
        {
            eye.transform.localPosition=V.up*1.5f;
            eye.transform.localRotation=Quaternion.Euler(pitch,0,0);
            marker.gameObject.SetActive(false);
        }
        else
        {
            // 小視角加長距離，接近箱庭玩具的比例。跳起時鏡頭只慢慢跟上。
            float y=transform.localPosition.y;
            height=Mathf.Lerp(height,y,1-Mathf.Exp(-(grounded?9:3.6f)*dt));
            lead=Mathf.Lerp(lead,celebrating?0:input.z*1.1f,1-Mathf.Exp(-2.5f*dt));
            float p=(celebrating?10:pitch)*Mathf.Deg2Rad, far=celebrating?6.5f:12.2f;
            V focus=new(0,height-y+(celebrating?1.3f:1.2f),(celebrating?0:2.6f)+lead);
            eye.transform.localPosition=focus+new V(0,Mathf.Sin(p),-Mathf.Cos(p))*far;
            eye.transform.localRotation=Quaternion.Euler(p*Mathf.Rad2Deg,0,0);
            bool hit=Physics.Raycast(transform.position+V.up*.1f,V.down,out var floor,20,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            marker.gameObject.SetActive(hit && !grounded && !celebrating);
            if(hit) marker.position=floor.point+V.up*.06f;
            marker.localScale=V.one*(.8f+.12f*Mathf.Sin(Time.time*12));
        }
        // 已通過的籃框不擋鏡頭。
        foreach(var ring in course.rings)
        {
            float dz=transform.localPosition.z-ring.localPosition.z;
            bool visible=first || dz<.6f || dz>13;
            if(ring.gameObject.activeSelf!=visible) ring.gameObject.SetActive(visible);
        }
    }
}
}
