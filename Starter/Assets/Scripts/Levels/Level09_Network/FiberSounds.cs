using System.Collections.Generic;
using UnityEngine;

namespace MingChuan.Level09_Network
{
/// 程式合成的衝浪音效。校園的 AudioListener 不在這裡，所以方位只用左右聲道與音量。
internal sealed class FiberSounds : MonoBehaviour
{
    readonly Dictionary<string,AudioClip> clips=new();
    AudioSource near, wind, hum, grind;
    Transform ear;

    static float S(float f,float t) => StageSound.Sine(f,t);
    static float P(float t,float a,float f,float d) => StageSound.Pluck(t,a,f,d);
    static float Sl(float t,float a,float b,float s) => StageSound.Slide(t,a,b,s);
    void Add(string n,float s,System.Func<float,float,float> w) => clips[n]=StageSound.Make(n,s,w);

    internal void Build(Transform listener)
    {
        ear=listener;
        near=gameObject.AddComponent<AudioSource>(); near.spatialBlend=0;
        Add("wind",1f,(t,n)=>n*.7f*(.7f+.3f*S(3,t)));
        Add("hum",1f,(t,n)=>(S(82,t)*.4f+S(164,t)*.25f+S(247,t)*.1f+n*.05f)*.6f);
        Add("grind",.5f,(t,n)=>n*.5f*(.6f+.4f*Mathf.Abs(S(40,t))));
        Add("swish",.22f,(t,n)=>n*.8f*Mathf.Sin(Mathf.PI*t/.22f)*(.5f+.5f*S(600,t)));
        Add("jump",.3f,(t,n)=>(Sl(t,300,900,.3f)*.45f+n*.25f*Mathf.Exp(-t*14))*Mathf.Exp(-t*4));
        Add("land",.25f,(t,n)=>(n*.8f+S(70,t)*.8f)*Mathf.Exp(-t*22));
        Add("phase",.35f,(t,n)=>(Sl(t,700,1700,.35f)*.35f+P(t,0,1318,10)*.4f+P(t,.06f,1760,10)*.3f)*Mathf.Min(1,(.35f-t)*10));
        Add("pass",.9f,(t,n)=>(n*1.1f*Mathf.Sin(Mathf.PI*Mathf.Min(1,t/.9f))*(.3f+.7f*t)+Sl(t,220,880,.9f)*.25f+P(t,.25f,1568,6)*.3f)*.8f);
        Add("wrong",.6f,(t,n)=>((Mathf.Sign(S(110,t))*.4f+Mathf.Sign(S(117,t))*.3f)*Mathf.Exp(-t*3)+n*.6f*Mathf.Exp(-t*10))*.7f);
        Add("crash",.8f,(t,n)=>(n*1.3f*Mathf.Exp(-t*7)+S(60,t)*Mathf.Exp(-t*8)+P(t,0,300,8)*.5f)*.75f);
        Add("smash",.5f,(t,n)=>(n*1.2f*Mathf.Exp(-t*12)+P(t,0,420,14)*.6f+P(t,.03f,660,16)*.4f+S(90,t)*Mathf.Exp(-t*14))*.7f);
        Add("hoop",.9f,(t,n)=>(P(t,0,1046,6)+P(t,.07f,1318,6)+P(t,.14f,1568,6)+P(t,.21f,2093,4))*.3f);
        Add("bit",.25f,(t,n)=>P(t,0,1760,18)*.45f+P(t,0,2637,26)*.15f);
        Add("shield",.7f,(t,n)=>(Sl(t,900,300,.7f)*.35f+n*.3f*Mathf.Exp(-t*8))*Mathf.Exp(-t*3));
        Add("boing",.7f,(t,n)=>Sl(t,180,700,.7f)*.5f*Mathf.Exp(-t*3.5f)*(1+.3f*S(14,t)));
        Add("beep",.25f,(t,n)=>S(880,t)*.35f*Mathf.Min(1,(.25f-t)*14));
        Add("go",.7f,(t,n)=>(S(1318,t)*.25f+S(1760,t)*.2f+n*.2f*Mathf.Exp(-t*6))*Mathf.Min(1,(.7f-t)*5));
        Add("door",1.4f,(t,n)=>(n*.4f*(.8f+.2f*S(14,t))+S(48,t)*.5f)*Mathf.Min(1,t*5)*Mathf.Min(1,(1.4f-t)*3)*.6f);
        Add("boom",2.4f,(t,n)=>(n*1.4f*Mathf.Exp(-t*2.2f)+S(42,t)*Mathf.Exp(-t*1.8f)*1.2f+Sl(t,300,40,2.4f)*.4f*Mathf.Exp(-t*2))*.8f);
        Add("down",1.4f,(t,n)=>(Sl(t,880,110,1.4f)*.35f*Mathf.Exp(-t*1.4f)+(Mathf.Repeat(t*12,1)<.5f?n*.2f:0)*Mathf.Exp(-t*2)));
        Add("roar",1.6f,(t,n)=>(Sl(t,90,60,1.6f)*.6f+n*.5f*(.6f+.4f*S(7,t))+S(180,t)*.2f)*Mathf.Min(1,t*4)*Mathf.Min(1,(1.6f-t)*2)*.8f);
        Add("fanfare",2.6f,(t,n)=>(P(t,0,523,3)+P(t,.16f,659,3)+P(t,.32f,784,3)+P(t,.5f,1046,2)+P(t,.5f,523,2)*.5f+P(t,1.0f,988,2)*.6f+P(t,1.2f,1175,1.5f)+P(t,1.2f,784,1.5f)*.6f+P(t,1.2f,1568,1.2f)*.5f)*.28f);
        wind=Loop("wind"); hum=Loop("hum"); grind=Loop("grind");
    }

    AudioSource Loop(string n)
    {
        var s=gameObject.AddComponent<AudioSource>();
        s.spatialBlend=0; s.loop=true; s.clip=clips[n]; s.volume=0; s.Play();
        return s;
    }

    internal void Play(string n,float v=1,float pitch=1)
    {
        if(pitch==1) { near.PlayOneShot(clips[n],v*.55f); return; }
        At(ear.position+ear.forward,n,v,pitch);
    }

    internal void At(Vector3 world,string n,float v=1,float pitch=1)
    {
        Vector3 d=ear.InverseTransformPoint(world);
        var s=new GameObject("Cue "+n).AddComponent<AudioSource>();
        s.transform.SetParent(transform,false);
        s.spatialBlend=0;
        s.panStereo=Mathf.Clamp(d.x/Mathf.Max(1,d.magnitude),-.85f,.85f);
        s.volume=v*.7f/(1+d.sqrMagnitude*.004f);
        s.pitch=pitch;
        s.clip=clips[n];
        s.Play();
        Destroy(s.gameObject,s.clip.length/Mathf.Max(.3f,pitch)+.1f);
    }

    /// 風聲跟著速度變大變尖，貼著光纖滑行時有嗡嗡聲。
    internal void Ride(float speed,bool grounded,bool riding,float dt)
    {
        float k=1-Mathf.Exp(-8*dt), v=Mathf.Clamp01(speed/30);
        wind.volume=Mathf.Lerp(wind.volume,riding?.06f+.22f*v*v:0,k);
        wind.pitch=Mathf.Lerp(wind.pitch,.6f+.9f*v,k);
        hum.volume=Mathf.Lerp(hum.volume,riding&&grounded?.05f+.08f*v:riding?.03f:0,k);
        hum.pitch=Mathf.Lerp(hum.pitch,.8f+.7f*v,k);
        grind.volume=Mathf.Lerp(grind.volume,riding&&grounded?.04f*v:0,k);
    }

    void OnDestroy() { foreach(var c in clips.Values) Destroy(c); }
}
}
