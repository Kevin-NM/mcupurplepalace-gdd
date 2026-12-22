using System.Collections.Generic;
using UnityEngine;
using S = StageSound;

namespace MingChuan.Level13_Moving
{
/// 搬家日的聲音全部程式合成：每種材質落箱的悶響不同，放越多件音越高；封箱有合蓋、撕膠帶與蓋章。
internal sealed class PackSounds : MonoBehaviour
{
    readonly Dictionary<string,AudioClip> clips=new();
    AudioSource fx, notes, birds, roll;
    static readonly float[] Scale={523.25f,587.33f,659.25f,783.99f,880f,1046.5f,1174.66f,1318.5f,1568f,1760f};
    internal int plays;

    static float Env(float t,float len,float attack=.01f) => Mathf.Clamp01(t/attack)*Mathf.Clamp01((len-t)/(len*.35f));
    static float Bell(float t,float start,float f,float decay) { if(t<start) return 0; float u=t-start; return (S.Sine(f,u)+.35f*S.Sine(f*2.01f,u)+.12f*S.Sine(f*4.1f,u))*Mathf.Exp(-u*decay)*Mathf.Min(1,u*500); }

    AudioSource Source(float volume,bool loop=false) { var a=gameObject.AddComponent<AudioSource>(); a.spatialBlend=0; a.playOnAwake=false; a.volume=volume; a.loop=loop; return a; }

    internal void Build()
    {
        fx=Source(1); notes=Source(1); birds=Source(.10f,true); roll=Source(0,true);
        void Add(string n,float s,System.Func<float,float,float> w) => clips[n]=S.Make(n,s,w);
        Add("pick",.16f,(t,n)=>S.Slide(t,380,820,.16f)*.34f*Env(t,.16f)+n*.5f*Mathf.Exp(-t*60));
        Add("back",.18f,(t,n)=>S.Slide(t,700,330,.18f)*.30f*Env(t,.18f)+n*.4f*Mathf.Exp(-t*50));
        Add("turn",.15f,(t,n)=>n*1.6f*Mathf.Sin(Mathf.PI*t/.15f)*.55f+S.Sine(1250,t)*.10f*Mathf.Exp(-t*50));
        Add("tick",.03f,(t,n)=>(S.Sine(1900,t)*.4f+n*.5f)*Mathf.Exp(-t*190));
        Add("no",.26f,(t,n)=>(S.Sine(196,t)+.5f*S.Sine(233,t))*.34f*((t<.09f || t>.13f)?1:0)*Env(t,.26f));
        Add("spin",.42f,(t,n)=>n*1.3f*Mathf.Sin(Mathf.PI*t/.42f)+S.Slide(t,130,95,.42f)*.16f*Mathf.Abs(Mathf.Sin(t*60))*Env(t,.42f));
        // 落箱：每種材質自己的聲音
        Add("Soft",.28f,(t,n)=>S.Slide(t,120,62,.28f)*.75f*Mathf.Exp(-t*18)+n*.9f*Mathf.Exp(-t*30));
        Add("Card",.30f,(t,n)=>S.Slide(t,155,78,.30f)*.85f*Mathf.Exp(-t*17)+n*1.3f*Mathf.Exp(-t*55));
        Add("Wood",.34f,(t,n)=>(S.Sine(168,t)*.7f+S.Sine(412,t)*.38f+S.Sine(705,t)*.16f)*Mathf.Exp(-t*21)+n*.9f*Mathf.Exp(-t*95));
        Add("Metal",.46f,(t,n)=>S.Slide(t,130,80,.4f)*.7f*Mathf.Exp(-t*18)+(S.Sine(910,t)*.13f+S.Sine(1570,t)*.09f+S.Sine(2410,t)*.05f)*Mathf.Exp(-t*11)+n*.9f*Mathf.Exp(-t*80));
        Add("China",.42f,(t,n)=>S.Sine(110,t)*.45f*Mathf.Exp(-t*26)+(S.Sine(1860,t)*.20f+S.Sine(2790,t)*.12f+S.Sine(4300,t)*.05f)*Mathf.Exp(-t*13)+n*.4f*Mathf.Exp(-t*120));
        Add("Ball",.50f,(t,n)=>{ float v=0; foreach(var (a,g) in new[]{(0f,1f),(.17f,.5f),(.29f,.25f)}) if(t>=a) { float u=t-a; v+=(S.Slide(u,190,105,.2f)*.8f+S.Sine(420,u)*.15f)*g*Mathf.Exp(-u*26); } return v; });
        Add("note",.7f,(t,n)=>Bell(t,0,523.25f,6)*.26f);
        Add("snug",.8f,(t,n)=>(Bell(t,0,1046.5f,7)+Bell(t,.06f,1568,7)+Bell(t,.12f,2093,6)*.7f)*.17f);
        Add("layer",1.2f,(t,n)=>(Bell(t,0,523,4)+Bell(t,.08f,659,4)+Bell(t,.16f,784,4)+Bell(t,.24f,1046,3)+Bell(t,.32f,1318,3)*.8f)*.17f);
        // 封箱
        Add("crumple",.55f,(t,n)=>n*2.0f*Mathf.Pow(Mathf.Abs(Mathf.Sin(t*83)*Mathf.Sin(t*211+1)),1.5f)*Env(t,.55f));
        Add("flap",.24f,(t,n)=>n*1.0f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.12f))*(t<.12f?1:0)+(t>.10f?(S.Sine(120,t-.10f)*.9f+n*1.5f)*Mathf.Exp(-(t-.10f)*38):0));
        var rip=new System.Random(5);
        Add("tape",.62f,(t,n)=>{ float w=(float)rip.NextDouble()*2-1; float body=w*.42f+n*.7f; float teeth=.55f+.45f*Mathf.Sign(Mathf.Sin(2*Mathf.PI*(95+130*t)*t)); return t<.52f?body*teeth*Mathf.Clamp01(t*40)*(.65f+.6f*t):(w*.7f+S.Sine(2600,t)*.3f)*Mathf.Exp(-(t-.52f)*90); });
        Add("stamp",.38f,(t,n)=>S.Slide(t,150,58,.3f)*1.0f*Mathf.Exp(-t*15)+n*1.7f*Mathf.Exp(-t*70));
        Add("slap",.16f,(t,n)=>n*1.7f*Mathf.Exp(-t*48)+S.Sine(310,t)*.25f*Mathf.Exp(-t*45));
        Add("sweep",.9f,(t,n)=>n*1.0f*Mathf.Sin(Mathf.PI*t/.9f)*.6f+(Bell(t,.1f,1318,5)+Bell(t,.22f,1760,5)+Bell(t,.34f,2349,5))*.10f);
        // 貓、卡車與大家
        Add("meow",.6f,(t,n)=>{ float ph=2*Mathf.PI*(560*t-300*.6f/Mathf.PI*(Mathf.Cos(Mathf.PI*t/.6f)-1)); return (Mathf.Sin(ph)+.45f*Mathf.Sin(2*ph)+.2f*Mathf.Sin(3*ph))*.24f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.6f)); });
        Add("purr",.9f,(t,n)=>(n*.9f+S.Sine(27,t)*.35f)*(.5f+.5f*Mathf.Sin(2*Mathf.PI*24*t))*Mathf.Sin(Mathf.PI*t/.9f)*.8f);
        Add("hop",.24f,(t,n)=>S.Slide(t,300,900,.24f)*.26f*Env(t,.24f));
        Add("honk",.75f,(t,n)=>{ bool on=t<.16f || t>.26f && t<.66f; return on?(Mathf.Sign(S.Sine(392,t))*.10f+Mathf.Sign(S.Sine(494,t))*.09f+S.Sine(392,t)*.15f):0; });
        Add("wing",1.0f,(t,n)=>S.Slide(t,90,140,1)*.22f*Env(t,1)+n*.4f*Env(t,1)+(t>.86f?(S.Sine(88,t)*.9f+n*1.5f)*Mathf.Exp(-(t-.86f)*34):0));
        Add("engine",3.2f,(t,n)=>{ float f=46+26*t/3.2f; return (Mathf.Sign(S.Sine(f,t))*.10f+S.Sine(f*2,t)*.15f+n*.35f)*(.7f+.3f*Mathf.Sin(2*Mathf.PI*11*t))*Env(t,3.2f,.15f); });
        Add("hooray",1.9f,(t,n)=>(Bell(t,0,523,2.4f)+Bell(t,.10f,659,2.4f)+Bell(t,.20f,784,2.4f)+Bell(t,.34f,1046,1.8f)+Bell(t,.34f,784,1.8f)*.7f)*.17f);
        Add("fanfare",3.0f,(t,n)=>{ float v=0; foreach(var (a,f,d) in new[]{(0f,523f,4f),(.16f,523f,4f),(.32f,523f,4f),(.48f,784f,2.2f),(.80f,698f,3f),(.96f,784f,3f),(1.12f,1046f,1.0f),(1.12f,659f,1.0f),(1.12f,523f,1.0f)}) v+=Bell(t,a,f,d); return v*.15f; });
        Add("hint",.6f,(t,n)=>(Bell(t,0,1318,7)+Bell(t,.10f,1760,7))*.16f);
        Add("birds",6f,(t,n)=>{ float v=0; foreach(float a in new[]{.3f,.46f,.60f,2.1f,2.25f,3.9f,4.02f,4.14f,4.26f}) { float u=t-a; if(u>0 && u<.10f) v+=S.Slide(u,2500,3900,.10f)*Mathf.Sin(Mathf.PI*u/.10f); } return v*.35f+n*.10f*(.6f+.4f*Mathf.Sin(2*Mathf.PI*t/6)); });
        Add("rollers",1.0f,(t,n)=>n*.9f*(.55f+.45f*Mathf.Sin(2*Mathf.PI*14*t))+S.Sine(70,t)*.10f);
        birds.clip=clips["birds"]; birds.Play();
        roll.clip=clips["rollers"]; roll.Play();
    }

    internal void Play(string name,float volume=1,float pan=0,float pitch=1) { plays++; fx.pitch=pitch; fx.panStereo=Mathf.Clamp(pan,-1,1); fx.PlayOneShot(clips[name],volume*.7f); }
    /// 第 n 件的音階，越裝越高。
    internal void Note(int n) { notes.pitch=Scale[Mathf.Clamp(n,0,Scale.Length-1)]/523.25f; notes.PlayOneShot(clips["note"],.55f); }
    internal float rolling;
    void Update() => roll.volume=Mathf.MoveTowards(roll.volume,rolling*.35f,Time.deltaTime*2);
    void OnDestroy() { foreach(var c in clips.Values) Destroy(c); }
}
}
