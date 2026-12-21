using System.Collections.Generic;
using UnityEngine;
using S = StageSound;

namespace MingChuan.Level10_Society
{
/// 法庭音效：拍桌、異議、法槌、群眾騷動、打字聲，全部程式合成。AudioListener 留在校園，所以用 2D 聲音加左右聲道。
internal sealed class CourtSounds : MonoBehaviour
{
    readonly Dictionary<string,AudioClip> clips=new();
    AudioSource fx, blips, crowd;

    static float Saw(float f,float t) { float x=f*t; return 2*(x-Mathf.Floor(x+.5f)); }

    internal void Build()
    {
        fx=gameObject.AddComponent<AudioSource>(); blips=gameObject.AddComponent<AudioSource>(); crowd=gameObject.AddComponent<AudioSource>();
        fx.spatialBlend=blips.spatialBlend=crowd.spatialBlend=0;
        void Add(string n,float s,System.Func<float,float,float> w) => clips[n]=S.Make(n,s,w);
        Add("slam",.5f,(t,n)=>n*2.2f*Mathf.Exp(-t*40)+S.Slide(t,160,48,.5f)*Mathf.Exp(-t*9)*.9f+.3f*S.Sine(620,t)*Mathf.Exp(-t*60));
        Add("objection",1.3f,(t,n)=>{ float env=Mathf.Min(1,t*40)*Mathf.Exp(-t*2.2f); float c=Saw(220,t)+.8f*Saw(277,t)+.7f*Saw(330,t)+.5f*Saw(440,t);
            return c*.16f*env+n*.6f*Mathf.Exp(-t*14)+S.Slide(t,90,40,1.3f)*.5f*Mathf.Exp(-t*3); });
        Add("press",.8f,(t,n)=>{ float env=Mathf.Min(1,t*40)*Mathf.Exp(-t*3.5f); return (Saw(392,t)+.7f*Saw(494,t)+.5f*Saw(587,t))*.14f*env+n*.4f*Mathf.Exp(-t*18); });
        Add("whoosh",.45f,(t,n)=>n*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.45f))*.8f);
        Add("gavel",.7f,(t,n)=>{ float a=n*1.4f*Mathf.Exp(-t*55)+S.Sine(310,t)*Mathf.Exp(-t*30)*.7f; float u=t-.26f; float b=u<0?0:n*1.2f*Mathf.Exp(-u*55)+S.Sine(300,u)*Mathf.Exp(-u*30)*.6f; return a+b; });
        Add("boom",1.6f,(t,n)=>n*1.8f*Mathf.Exp(-t*6)+S.Slide(t,110,26,1.6f)*Mathf.Exp(-t*2.2f)*1.1f+S.Sine(55,t)*.6f*Mathf.Exp(-t*2));
        Add("ding",.9f,(t,n)=>(S.Pluck(t,0,1318,5)+S.Pluck(t,.09f,1760,4.5f)+S.Pluck(t,.18f,2637,4))*.24f);
        Add("blip",.06f,(t,n)=>(S.Sine(520,t)+.5f*S.Sine(1040,t))*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.06f))*.35f);
        Add("damage",.9f,(t,n)=>S.Slide(t,700,120,.9f)*Mathf.Exp(-t*3)*.35f+n*.7f*Mathf.Exp(-t*10));
        Add("wrong",.8f,(t,n)=>(Mathf.Sign(Mathf.Sin(2*Mathf.PI*130*t))*.5f+.5f*Mathf.Sign(Mathf.Sin(2*Mathf.PI*138*t)))*.14f*Mathf.Exp(-t*3));
        Add("murmur",2.2f,(t,n)=>n*.35f*(.6f+.4f*Mathf.Sin(t*9)*Mathf.Sin(t*13.7f))*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/2.2f)));
        Add("cheer",2.8f,(t,n)=>(n*.5f*(.7f+.3f*Mathf.Sin(t*11))+(S.Pluck(t,0,523,2)+S.Pluck(t,.15f,659,2)+S.Pluck(t,.3f,784,2)+S.Pluck(t,.45f,1046,1.4f))*.2f)*Mathf.Min(1,(2.8f-t)*2));
        Add("shatter",1.2f,(t,n)=>n*.9f*Mathf.Exp(-t*5)+(S.Pluck(t,.02f,2400,9)+S.Pluck(t,.08f,3100,9)+S.Pluck(t,.15f,2700,9)+S.Pluck(t,.24f,3600,10))*.18f);
        Add("laugh",1.0f,(t,n)=>S.Sine(240+80*Mathf.Sin(t*44),t)*Mathf.Abs(Mathf.Sin(t*24))*.34f*Mathf.Exp(-t*1.4f));
        Add("lose",1.6f,(t,n)=>(S.Pluck(t,0,392,3)+S.Pluck(t,.3f,349,3)+S.Pluck(t,.6f,311,2.5f)+S.Pluck(t,.9f,262,1.6f))*.28f);
        Add("win",2.4f,(t,n)=>(S.Pluck(t,0,523,3)+S.Pluck(t,.14f,659,3)+S.Pluck(t,.28f,784,3)+S.Pluck(t,.44f,1046,1.8f)+S.Pluck(t,.44f,1318,1.8f))*.24f);
        Add("pop",.2f,(t,n)=>S.Slide(t,260,900,.2f)*Mathf.Exp(-t*16)*.5f);
        Add("paper",.32f,(t,n)=>n*1.1f*Mathf.Pow(Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.32f)),2)*(.6f+.4f*Mathf.Sin(t*170)));
        Add("rise",1.1f,(t,n)=>S.Slide(t,180,620,1.1f)*.18f*Mathf.Min(1,t*6)+n*.25f*t);
        Add("tick",.05f,(t,n)=>(n*.8f+S.Sine(1800,t)*.4f)*Mathf.Exp(-t*110));
    }

    internal void Play(string name,float volume=1,float pitch=1,float pan=0) { fx.pitch=pitch; fx.panStereo=pan; fx.PlayOneShot(clips[name],volume*.6f); }
    internal void Blip(float pitch) { blips.pitch=pitch*Random.Range(.96f,1.04f); blips.PlayOneShot(clips["blip"],Random.Range(.18f,.26f)); }
    internal void Crowd(string name,float volume) { crowd.PlayOneShot(clips[name],volume*.6f); }

    void OnDestroy() { foreach(var c in clips.Values) Destroy(c); }
}
}
