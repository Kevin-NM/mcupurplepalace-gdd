using UnityEngine;
using V=UnityEngine.Vector3;

namespace MingChuan.Level05_Gym
{
public sealed class GymRunnerView : MonoBehaviour
{
    const int Fur=0xb45a2e, Honey=0xe99143, Dark=0x442339, Red=0xf53638, Cream=0xffe2a0;
    Transform bear, scarf, marker;
    readonly Transform[] feet=new Transform[2], hands=new Transform[2];
    Camera eye;
    GymCourseBuilder course;
    float height;
    internal V input;
    internal bool celebrating;

    internal void Build(GymCourseBuilder builder,Camera camera)
    {
        course=builder;
        eye=camera;
        bear=new GameObject("Relay bear").transform;
        bear.SetParent(transform,false);
        Transform Part(V p,V size,int ink)=>course.Soft(bear,p,size,ink);
        Part(new(0,.67f,0),new(.92f,1,.78f),0x2287af);
        Part(new(0,.68f,.3f),new(.5f,.5f,.08f),Cream);
        Part(new(0,1.51f,0),new(1.33f,1.15f,1.12f),Honey);
        Part(new(0,1.35f,.52f),new(.62f,.39f,.22f),Cream);
        Part(new(0,1.43f,.63f),new(.2f,.12f,.1f),Dark);
        Part(new(0,1.04f,0),new(1.08f,.3f,.94f),Red);
        Part(new(0,1.78f,0),new(1.28f,.22f,1.07f),Cream);
        Part(new(0,1.78f,0),new(1.29f,.073f,1.08f),0x2084ae);
        Part(new(0,.58f,-.36f),new(.28f,.28f,.22f),Cream);
        scarf=course.Soft(bear,new(.23f,.98f,-.83f),new(.32f,.13f,1.14f),Red,false);
        for(int i=0;i<2;i++)
        {
            int s=i*2-1;
            Part(new(.49f*s,1.95f,0),new(.47f,.47f,.31f),Fur);
            Part(new(.49f*s,1.95f,.14f),new(.28f,.28f,.08f),Cream);
            Part(new(.31f*s,1.56f,.49f),new(.11f,.16f,.06f),Dark);
            feet[i]=Part(new(.23f*s,.19f,0),new(.42f,.41f,.61f),Dark);
            hands[i]=Part(new(.46f*s,.69f,0),new(.36f,.64f,.39f),Honey);
        }
        marker=new GameObject("Landing").transform;
        marker.SetParent(course.transform,false);
        for(int i=0;i<16;i++)
        {
            var rot=Quaternion.Euler(0,i*22.5f,0);
            course.Box(marker,rot*V.forward*.57f,new(.24f,.02f,.11f),i%4==0?0xffee6d:0x16264a).localRotation=rot;
        }
        course.Box(marker,V.zero,new(.36f,.03f,.36f),0xffee6d).localRotation=Quaternion.Euler(0,45,0);
    }

    internal void Snap() => height=transform.localPosition.y;

    internal void Render(bool first,float pitch,bool grounded)
    {
        if(bear.gameObject.activeSelf==first) bear.gameObject.SetActive(!first);
        eye.fieldOfView=first?82:70;
        if(first)
        {
            eye.transform.localPosition=V.up*1.5f;
            eye.transform.localRotation=Quaternion.Euler(pitch,0,0);
            marker.gameObject.SetActive(false);
        }
        else
        {
            float y=transform.localPosition.y;
            height=Mathf.Lerp(height,y,1-Mathf.Exp(-8*Time.deltaTime));
            float rise=Mathf.Tan(pitch*Mathf.Deg2Rad)*7+3.45f;
            eye.transform.localPosition=new(2.6f,Mathf.Min(height+rise,22.5f)-y,-7);
            eye.transform.localRotation=Quaternion.Euler(pitch-5,-13,0);
            bool hit=Physics.Raycast(transform.position+V.up*.1f,V.down,out var floor,20,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            marker.gameObject.SetActive(hit);
            if(hit) marker.position=floor.point+V.up*.09f;
            float stride=celebrating?0:grounded?Mathf.Sin(Time.time*18)*input.magnitude:1;
            bear.localPosition=V.up*(celebrating?.38f*Mathf.Abs(Mathf.Sin(Time.time*6)):.08f*Mathf.Abs(stride));
            if(celebrating) input=new(.35f,0,-1);
            bear.localScale=grounded?V.one:new(1.04f,.96f,1.04f);
            if(input.sqrMagnitude>.01f)
                bear.localRotation=Quaternion.RotateTowards(bear.localRotation,Quaternion.LookRotation(input),720*Time.deltaTime);
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                feet[i].localPosition=new(.23f*s,.19f+Mathf.Max(0,s*stride)*.17f,.24f*s*stride);
                hands[i].localRotation=Quaternion.Euler(grounded?stride*s*48:0,0,s*(grounded?14:112));
                hands[i].localPosition=new((grounded?.46f:.61f)*s,grounded?.69f:.96f,0);
            }
            scarf.localRotation=Quaternion.Euler(12*Mathf.Sin(Time.time*12)-14,0,0);
        }
        // Keep a passed hoop from blocking the chase camera.
        foreach(var ring in course.rings)
        {
            float dz=transform.localPosition.z-ring.localPosition.z;
            bool visible=first || dz<.6f || dz>10;
            if(ring.gameObject.activeSelf!=visible) ring.gameObject.SetActive(visible);
        }
    }
}
}
