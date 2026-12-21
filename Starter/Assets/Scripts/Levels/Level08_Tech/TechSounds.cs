using System.Collections.Generic;
using UnityEngine;

namespace MingChuan.Level08_Tech
{
/// 程式合成的實驗室音效。校園的 AudioListener 不在這裡，所以方位只用左右聲道與音量。
internal sealed class TechSounds : MonoBehaviour
{
    readonly Dictionary<string,AudioClip> clips=new();
    AudioSource near, hum, crackle, skid, motor;
    Transform ear;

    static float S(float f,float t) => StageSound.Sine(f,t);
    static float P(float t,float a,float f,float d) => StageSound.Pluck(t,a,f,d);
    static float Sl(float t,float a,float b,float s) => StageSound.Slide(t,a,b,s);

    void Add(string n,float s,System.Func<float,float,float> w) => clips[n]=StageSound.Make(n,s,w);

    internal void Build(Transform listener)
    {
        ear=listener;
        near=gameObject.AddComponent<AudioSource>(); near.spatialBlend=0;
        Add("hum",1f,(t,n)=>(S(110,t)*.5f+S(220,t)*.22f+S(330,t)*.10f+n*.06f)*.5f);
        Add("crackle",1f,(t,n)=>n*(Mathf.Sin(t*53)*Mathf.Sin(t*31)>.35f?1.3f:.08f)*.8f);
        Add("skid",.5f,(t,n)=>n*.45f*(.7f+.3f*S(9,t)));
        Add("motor",1f,(t,n)=>(Mathf.Sign(S(62,t))*.18f+S(124,t)*.2f+n*.1f)*.6f);
        Add("seek",.18f,(t,n)=>(n*.4f+S(1800,t)*.2f)*Mathf.Exp(-t*14));
        Add("latch",.32f,(t,n)=>Sl(t,380,1400,.32f)*.45f*Mathf.Exp(-t*5)+n*.25f*Mathf.Exp(-t*30));
        Add("deflect",.3f,(t,n)=>(n*.8f*Mathf.Exp(-t*18)+S(2400-3000*t,t)*.2f*Mathf.Exp(-t*10)));
        Add("clank",.45f,(t,n)=>(P(t,0,620,12)+P(t,0,931,15)*.7f+P(t,0,1480,20)*.4f+n*Mathf.Exp(-t*45))*.55f);
        Add("pop",.75f,(t,n)=>(Sl(t,1100,180,.5f)*.6f*Mathf.Exp(-t*5)+n*1.2f*Mathf.Exp(-t*28)+S(58,t)*Mathf.Exp(-t*9)*.9f+P(t,.08f,1568,9)*.4f)*.8f);
        Add("snap",.5f,(t,n)=>(n*1.1f*Mathf.Exp(-t*11)+Sl(t,1500,120,.5f)*.35f*Mathf.Exp(-t*4))*.8f);
        Add("yank",.3f,(t,n)=>(n*.9f*Mathf.Exp(-t*14)+S(90,t)*Mathf.Exp(-t*12))*.7f);
        Add("gulp",1.1f,(t,n)=>(S(120+60*Mathf.Sin(t*24),t)*.6f*(.5f+.5f*Mathf.Sin(t*24))+n*.2f*Mathf.Abs(Mathf.Sin(t*12)))*Mathf.Min(1,(1.1f-t)*4)*.6f);
        Add("spit",.45f,(t,n)=>(Sl(t,260,980,.45f)*.5f+n*.4f*Mathf.Exp(-t*12))*Mathf.Exp(-t*3));
        Add("throw",.3f,(t,n)=>n*.6f*Mathf.Sin(Mathf.PI*t/.3f)+Sl(t,500,900,.3f)*.15f);
        Add("install",.9f,(t,n)=>(n*Mathf.Exp(-t*40)*.8f+P(t,.10f,523,6)+P(t,.20f,659,6)+P(t,.30f,784,6)+P(t,.40f,1046,4))*.35f);
        Add("fixed",1.6f,(t,n)=>(P(t,0,784,5)+P(t,.12f,988,5)+P(t,.24f,1175,5)+P(t,.36f,1568,3)+P(t,.6f,1568,3)*.6f+P(t,.36f,392,3)*.5f)*.32f);
        Add("rev",1.0f,(t,n)=>(Mathf.Sign(S(48+70*t,t))*.25f+n*.35f)*Mathf.Min(1,t*6)*.7f);
        Add("crash",.9f,(t,n)=>(n*1.3f*Mathf.Exp(-t*6)+S(65,t)*Mathf.Exp(-t*7)+P(t,0,330,7)*.5f)*.7f);
        Add("zap",.6f,(t,n)=>n*(Mathf.Sin(t*170)>0?1.2f:.2f)*Mathf.Exp(-t*4)*.7f);
        Add("dash",.28f,(t,n)=>n*.7f*Mathf.Sin(Mathf.PI*t/.28f));
        Add("step",.11f,(t,n)=>(n*.6f+S(90,t)*.4f)*Mathf.Exp(-t*36));
        Add("pant",.6f,(t,n)=>n*.5f*(Mathf.Exp(-Mathf.Pow((t-.12f)*14,2))+Mathf.Exp(-Mathf.Pow((t-.42f)*14,2))));
        Add("beep",.45f,(t,n)=>(t<.18f?S(1046,t):S(1568,t))*.25f*Mathf.Min(1,(.45f-t)*8));
        Add("grr",.5f,(t,n)=>(Sl(t,300,180,.5f)*.4f*(.6f+.4f*S(30,t))+n*.15f)*Mathf.Min(1,(.5f-t)*6));
        Add("door",1.4f,(t,n)=>(n*.4f*(.8f+.2f*S(14,t))+S(48,t)*.5f)*Mathf.Min(1,t*5)*Mathf.Min(1,(1.4f-t)*3)*.6f);
        Add("roar",1.6f,(t,n)=>(Sl(t,90,60,1.6f)*.6f+n*.5f*(.6f+.4f*S(7,t))+S(180,t)*.2f)*Mathf.Min(1,t*4)*Mathf.Min(1,(1.6f-t)*2)*.8f);
        Add("chomp",.4f,(t,n)=>(n*1.2f*Mathf.Exp(-t*20)+S(70,t)*Mathf.Exp(-t*10))*.8f);
        Add("fanfare",2.6f,(t,n)=>(P(t,0,523,3)+P(t,.18f,659,3)+P(t,.36f,784,3)+P(t,.62f,1046,2)+P(t,.62f,523,2)*.5f+P(t,1.1f,880,2)*.7f+P(t,1.3f,1046,1.5f)+P(t,1.3f,659,1.5f)*.6f)*.28f);
        hum=Loop("hum"); crackle=Loop("crackle"); skid=Loop("skid"); motor=Loop("motor");
    }

    AudioSource Loop(string n)
    {
        var s=gameObject.AddComponent<AudioSource>();
        s.spatialBlend=0; s.loop=true; s.clip=clips[n]; s.volume=0; s.Play();
        return s;
    }

    internal void Play(string n,float v=1,float pitch=1) { near.pitch=1; near.PlayOneShot(clips[n],v*.55f); if(pitch!=1) At(ear.position+ear.forward,n,v,pitch); }

    internal void At(Vector3 world,string n,float v=1,float pitch=1)
    {
        Vector3 d=ear.InverseTransformPoint(world);
        var s=new GameObject("Cue "+n).AddComponent<AudioSource>();
        s.transform.SetParent(transform,false);
        s.spatialBlend=0;
        s.panStereo=Mathf.Clamp(d.x/Mathf.Max(1,d.magnitude),-.85f,.85f);
        s.volume=v*.7f/(1+d.sqrMagnitude*.02f);
        s.pitch=pitch;
        s.clip=clips[n];
        s.Play();
        Destroy(s.gameObject,s.clip.length/Mathf.Max(.3f,pitch)+.1f);
    }

    /// 磁束嗡嗡聲跟著張力變高，快斷時劈啪作響；被拖著走時鞋底摩擦。
    internal void Drone(float beam,float tension,float strain,float drag,float engine,float dt)
    {
        float k=1-Mathf.Exp(-10*dt);
        hum.volume=Mathf.Lerp(hum.volume,beam*(.10f+.16f*tension),k);
        hum.pitch=Mathf.Lerp(hum.pitch,.8f+1.1f*tension,k);
        crackle.volume=Mathf.Lerp(crackle.volume,beam*Mathf.Clamp01(strain*1.4f+(tension>.74f?.25f:0))*.5f,k);
        skid.volume=Mathf.Lerp(skid.volume,Mathf.Clamp01(drag)*.22f,k);
        skid.pitch=.8f+.4f*Mathf.Clamp01(drag);
        motor.volume=Mathf.Lerp(motor.volume,engine*.12f,k);
        motor.pitch=.8f+.6f*engine;
    }

    void OnDestroy() { foreach(var c in clips.Values) Destroy(c); }
}
}
