using System;
using System.Collections.Generic;
using UnityEngine;

/// 程式合成的館內音效。校園的 AudioListener 留在原地，所以方位改用左右聲道與音量表現。
internal sealed class LibrarySounds : MonoBehaviour
{
    const int Rate=24000;
    readonly Dictionary<string,AudioClip> clips=new();
    AudioSource near, snore;
    Transform ear;

    AudioClip Make(string name,float seconds,Func<float,float,float> wave)
    {
        var data=new float[(int)(seconds*Rate)];
        var random=new System.Random(name.Length*7+name[0]);
        float low=0;
        for(int i=0;i<data.Length;i++)
        {
            low+=((float)random.NextDouble()*2-1-low)*.32f;
            data[i]=Mathf.Clamp(wave(i/(float)Rate,low),-1,1)*Mathf.Min(1,(data.Length-i)/300f);
        }
        var c=AudioClip.Create(name,data.Length,1,Rate,false);
        c.SetData(data,0);
        return clips[name]=c;
    }

    static float Sine(float f,float t) => Mathf.Sin(2*Mathf.PI*f*t);
    static float Pluck(float t,float start,float f,float decay) => t<start?0:Sine(f,t-start)*Mathf.Exp(-(t-start)*decay)*Mathf.Min(1,(t-start)*300);

    internal void Build(Transform listener)
    {
        ear=listener;
        near=gameObject.AddComponent<AudioSource>();
        near.spatialBlend=0;
        snore=gameObject.AddComponent<AudioSource>();
        snore.spatialBlend=0;
        snore.loop=true;
        Make("step",.13f,(t,n)=>(n*.9f+Sine(82,t)*.5f)*Mathf.Exp(-t*38));
        Make("tiptoe",.10f,(t,n)=>n*.35f*Mathf.Exp(-t*46));
        Make("crumple",.42f,(t,n)=>n*(Mathf.Sin(t*190)>.1f?1.3f:.2f)*Mathf.Exp(-t*7));
        Make("land",.25f,(t,n)=>(n*.8f+Sine(58,t))*Mathf.Exp(-t*18));
        Make("click",.09f,(t,n)=>(Sine(1900,t)*.25f+n*.5f)*Mathf.Exp(-t*70));
        Make("peek",.22f,(t,n)=>n*.25f*Mathf.Exp(-t*14)+Pluck(t,.05f,980,26)*.18f);
        Make("giggle",.62f,(t,n)=>{ float k=t%.105f; return Sine(820+260*Mathf.Sin(t*9)-k*1700,t)*Mathf.Exp(-k*26)*.32f*(1-t); });
        Make("startle",.38f,(t,n)=>Sine(620+1400*t,t)*.24f*Mathf.Exp(-t*9)+n*.7f*Mathf.Exp(-Mathf.Pow((t-.12f)*14,2)));
        Make("dizzy",.95f,(t,n)=>Sine(700+120*Mathf.Sin(t*34)-t*300,t)*.26f*Mathf.Exp(-t*2.6f));
        Make("secret",1.5f,(t,n)=>(Pluck(t,0,392,5)+Pluck(t,.13f,466,5)+Pluck(t,.26f,587,5)+Pluck(t,.39f,740,4)+Pluck(t,.52f,932,3))*.24f);
        Make("take",.8f,(t,n)=>(Pluck(t,0,659,7)+Pluck(t,.09f,880,6)+Pluck(t,.18f,1318,5))*.28f);
        Make("home",1.7f,(t,n)=>(Pluck(t,0,523,4)+Pluck(t,.12f,659,4)+Pluck(t,.24f,784,4)+Pluck(t,.36f,1046,2.6f)+Pluck(t,.36f,262,3))*.24f);
        Make("hush",1.25f,(t,n)=>n*1.5f*Mathf.SmoothStep(0,1,t*9)*Mathf.Exp(-Mathf.Max(0,t-.35f)*4.5f));
        Make("hoot",.9f,(t,n)=>(Sine(330-70*t,t)+.4f*Sine(660-140*t,t))*.34f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.9f)));
        snore.clip=Make("snore",4.2f,(t,n)=>t<1.7f?n*.32f*Mathf.Sin(Mathf.PI*t/1.7f)*(.55f+.45f*Sine(27,t)):t<3.3f?Sine(410-70*(t-1.7f),t)*.07f*Mathf.Sin(Mathf.PI*(t-1.7f)/1.6f):0);
        snore.volume=0;
        snore.Play();
    }

    internal void Play(string name,float volume=1) => near.PlayOneShot(clips[name],volume*.55f);

    internal void At(Vector3 world,string name)
    {
        Vector3 d=ear.InverseTransformPoint(world);
        var s=new GameObject("Cue "+name).AddComponent<AudioSource>();
        s.transform.SetParent(transform,false);
        s.spatialBlend=0;
        s.panStereo=Mathf.Clamp(d.x/Mathf.Max(1,d.magnitude),-.85f,.85f);
        s.volume=.6f/(1+d.sqrMagnitude*.035f);
        s.clip=clips[name];
        s.Play();
        Destroy(s.gameObject,s.clip.length+.1f);
    }

    internal void Snore(Vector3 world,bool asleep,float dt)
    {
        Vector3 d=ear.InverseTransformPoint(world);
        snore.panStereo=Mathf.Clamp(d.x/Mathf.Max(1,d.magnitude),-.7f,.7f);
        snore.volume=Mathf.MoveTowards(snore.volume,asleep?.5f/(1+d.sqrMagnitude*.03f):0,dt*.8f);
    }

    void OnDestroy() { foreach(var c in clips.Values) Destroy(c); }
}
