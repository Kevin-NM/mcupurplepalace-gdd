using System.Collections.Generic;
using UnityEngine;
using S = StageSound;

namespace MingChuan.Level16_Side
{
/// 側門的聲音全部程式合成。壓扁是紙張啪一聲往下收，撐開是一層層往上彈；連續翻頁時音階一路往上。
internal sealed class SideSounds : MonoBehaviour
{
    readonly Dictionary<string,AudioClip> clips=new(); AudioSource fx; internal string last=""; internal int plays;
    static readonly float[] Scale={523.25f,587.33f,659.25f,783.99f,880,1046.5f,1174.66f,1318.51f,1567.98f};
    static float Bell(float t,float start,float f,float decay) { float u=t-start; return u<0?0:(S.Sine(f,u)+.3f*S.Sine(f*2,u)+.1f*S.Sine(f*3.01f,u))*Mathf.Exp(-u*decay)*Mathf.Min(1,u*400); }
    static float Square(float f,float t) => (Mathf.Sin(2*Mathf.PI*f*t)+Mathf.Sin(6*Mathf.PI*f*t)/3+Mathf.Sin(10*Mathf.PI*f*t)/5)*.8f;
    static float Crackle(float t,float n,float rate) => n*Mathf.Pow(Mathf.Abs(Mathf.Sin(t*rate)*Mathf.Sin(t*rate*.37f+1)),2);

    internal void Build()
    {
        fx=gameObject.AddComponent<AudioSource>(); fx.spatialBlend=0; fx.playOnAwake=false; void Add(string n,float s,System.Func<float,float,float> w) => clips[n]=S.Make(n,s,w);
        for(int i=0;i<Scale.Length;i++)
        {
            float f=Scale[i];
            Add("flat"+i,.62f,(t,n)=>n*2.6f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.34f))*(.4f+t*2)+Crackle(t,n,190)*2.2f*Mathf.Exp(-t*5)+(t>.34f?(n*3.2f*Mathf.Exp(-(t-.34f)*60)+S.Slide(t-.34f,190,70,.2f)*.55f*Mathf.Exp(-(t-.34f)*20)):0)+(t>.34f?Square(f*.5f,t-.34f)*.13f*Mathf.Exp(-(t-.34f)*11):0));
            Add("deep"+i,.72f,(t,n)=>{ float v=n*2.2f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.40f))*(1-t)+Crackle(t,n,150)*1.6f*Mathf.Exp(-t*6); for(int k=0;k<4;k++) v+=Bell(t,.05f+k*.065f,f*new[]{.5f,.75f,1f,1.5f}[k],8)*.15f; return v; });
        }
        Add("jump",.18f,(t,n)=>S.Slide(t,300,680,.18f)*.24f*Mathf.Exp(-t*8)+n*.25f*Mathf.Exp(-t*40)); Add("jump2",.18f,(t,n)=>Square(330+t*2100,t)*.10f*Mathf.Exp(-t*9));
        Add("step",.07f,(t,n)=>(n*1.1f+S.Sine(210,t)*.18f)*Mathf.Exp(-t*70)); Add("land",.16f,(t,n)=>S.Slide(t,170,80,.16f)*.42f*Mathf.Exp(-t*24)+n*.9f*Mathf.Exp(-t*46));
        Add("star",.34f,(t,n)=>(Bell(t,0,1046,16)+Bell(t,.06f,1568,9))*.20f); Add("crane",.9f,(t,n)=>(Bell(t,0,784,6)+Bell(t,.09f,1047,6)+Bell(t,.18f,1319,6)+Bell(t,.27f,1760,4))*.18f+n*.4f*Mathf.Exp(-t*14));
        Add("key",1.0f,(t,n)=>(Bell(t,0,988,5)+Bell(t,.10f,1319,5)+Bell(t,.20f,1976,3.4f))*.20f); Add("door",1.0f,(t,n)=>(n*2f*(.5f+.5f*Mathf.Sign(Mathf.Sin(t*150)))+S.Sine(88,t)*.24f)*Mathf.Clamp01((1-t)*4)*.8f);
        Add("bonk",.34f,(t,n)=>S.Slide(t,240,120,.3f)*.55f*Mathf.Exp(-t*13)+n*1.8f*Mathf.Exp(-t*38)+Square(150,t)*.10f*Mathf.Exp(-t*16)); Add("flag",.7f,(t,n)=>(Bell(t,0,659,7)+Bell(t,.08f,880,7)+Bell(t,.16f,1319,5))*.19f+n*.5f*Mathf.Exp(-t*16));
        Add("fall",.55f,(t,n)=>S.Slide(t,620,130,.5f)*.26f*(1-t/.55f)+n*1.1f*Mathf.Clamp01((t-.18f)*6)*Mathf.Exp(-t*4)); Add("rip",.40f,(t,n)=>Crackle(t,n,330)*4*Mathf.Exp(-t*6)+n*1.4f*Mathf.Exp(-t*9));
        for(int i=0;i<6;i++) { float f=Scale[i+(i>2?1:0)]; Add("stitch"+i,.8f,(t,n)=>(Bell(t,.24f,f,5)+Bell(t,.24f,f*1.5f,5)*.6f+Bell(t,.30f,f*2,6)*.4f)*.24f+(t<.24f?S.Slide(t,900,2200,.24f)*.07f*Mathf.Sin(Mathf.PI*t/.24f):0)); }
        Add("win",3.2f,(t,n)=>{ float v=0; foreach(var (a,f,d) in new[]{(0f,523f,3f),(.14f,659f,3f),(.28f,784f,3f),(.42f,1047f,2.4f),(.70f,880f,3f),(.84f,1047f,3f),(.98f,1319f,1.8f),(1.40f,1568f,1.3f),(1.40f,1047f,1.3f),(1.40f,784f,1.3f),(1.40f,523f,1.2f)}) v+=Bell(t,a,f,d); return v*.15f+n*.4f*Mathf.Exp(-t*9); });
    }
    internal void Play(string name,float volume=1,float pan=0,float pitch=1) { plays++; last=name; fx.pitch=pitch; fx.panStereo=Mathf.Clamp(pan,-1,1); fx.PlayOneShot(clips[name],volume*.62f); }
    internal void Turn(bool flat,int combo) => Play((flat?"flat":"deep")+Mathf.Min(combo,Scale.Length-1));
    void OnDestroy() { foreach(var c in clips.Values) Destroy(c); }
}
}
