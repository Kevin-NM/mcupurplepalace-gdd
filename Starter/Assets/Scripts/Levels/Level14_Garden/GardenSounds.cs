using System.Collections.Generic;
using UnityEngine;
using S = StageSound;

namespace MingChuan.Level14_Garden
{
/// 明園的聲音全部程式合成：四季各有一段換季聲和一條環境音，換季時交叉淡入淡出。
internal sealed class GardenSounds : MonoBehaviour
{
    readonly Dictionary<string,AudioClip> clips=new(); AudioSource fx; readonly AudioSource[] air=new AudioSource[4]; readonly float[] loud={.20f,.17f,.22f,.24f};
    internal int plays; internal string last="";

    static float Env(float t,float len,float attack=.01f) => Mathf.Clamp01(t/attack)*Mathf.Clamp01((len-t)/(len*.35f));
    static float Bell(float t,float start,float f,float decay) { if(t<start) return 0; float u=t-start; return (S.Sine(f,u)+.35f*S.Sine(f*2.01f,u)+.12f*S.Sine(f*4.1f,u))*Mathf.Exp(-u*decay)*Mathf.Min(1,u*500); }
    static float Pop(float t,float start,float f) { float u=t-start; return u<0 || u>.09f?0:S.Slide(u,f,f*2.1f,.09f)*Mathf.Sin(Mathf.PI*u/.09f); }
    static float Chirp(float t,float start,float a,float b,float len) { float u=t-start; return u<0 || u>len?0:S.Slide(u,a,b,len)*Mathf.Sin(Mathf.PI*u/len); }
    AudioSource Source(float volume,bool loop) { var a=gameObject.AddComponent<AudioSource>(); a.spatialBlend=0; a.playOnAwake=false; a.volume=volume; a.loop=loop; return a; }

    internal void Build()
    {
        fx=Source(1,false); void Add(string n,float s,System.Func<float,float,float> w) => clips[n]=S.Make(n,s,w);
        // 換季：春是一串往上冒的芽、夏是水泡與亮光、秋是一陣大風、冬是喀啦啦結冰
        Add("turn0",1.5f,(t,n)=>{ float v=0; for(int i=0;i<9;i++) v+=Pop(t,.05f+i*.075f,330*Mathf.Pow(1.122f,i*1.6f))*.30f; foreach(var (a,f) in new[]{(.12f,659f),(.26f,784f),(.40f,988f),(.56f,1319f)}) v+=Bell(t,a,f,3.2f)*.13f; return v+n*.35f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.5f)); });
        Add("turn1",1.6f,(t,n)=>{ float v=0; for(int i=0;i<7;i++) v+=Pop(t,.04f+i*.095f,190+70*((i*5)%4))*.34f; v+=S.Slide(t,150,420,.8f)*.20f*Env(t,.8f,.1f)*(t<.8f?1:0); foreach(var (a,f) in new[]{(.30f,523f),(.38f,784f),(.46f,1047f),(.54f,1568f)}) v+=Bell(t,a,f,2.6f)*.11f; return v; });
        Add("turn2",1.7f,(t,n)=>{ float w=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/1.5f)); float v=n*2.3f*w*(.55f+.45f*Mathf.Sin(t*13+2*Mathf.Sin(t*5))); v+=n*1.6f*Mathf.Pow(Mathf.Abs(Mathf.Sin(t*61)*Mathf.Sin(t*143+1)),2)*w; foreach(var (a,f) in new[]{(.10f,587f),(.30f,494f),(.52f,440f)}) v+=Bell(t,a,f,2.6f)*.12f; return v; });
        var crack=new System.Random(9); var at=new float[26]; var tone=new float[26]; for(int i=0;i<26;i++) { at[i]=.02f+.9f*Mathf.Pow((float)crack.NextDouble(),1.3f); tone[i]=1500+3200*(float)crack.NextDouble(); }
        Add("turn3",1.7f,(t,n)=>{ float v=0; for(int i=0;i<26;i++) { float u=t-at[i]; if(u>0 && u<.12f) v+=(S.Sine(tone[i],u)*.16f+n*.9f)*Mathf.Exp(-u*70); } foreach(var (a,f) in new[]{(.18f,1175f),(.30f,1568f),(.44f,2093f),(.62f,2349f)}) v+=Bell(t,a,f,2.4f)*.085f; return v; });
        Add("tick",.04f,(t,n)=>(S.Sine(1500,t)*.35f+n*.6f)*Mathf.Exp(-t*150));
        // 腳步
        Add("grass",.16f,(t,n)=>n*1.0f*Mathf.Sin(Mathf.PI*t/.16f)*(.6f+.4f*Mathf.Sin(t*330))); Add("snow",.20f,(t,n)=>n*1.5f*Mathf.Sin(Mathf.PI*t/.20f)*(.45f+.55f*Mathf.Abs(Mathf.Sin(t*170)))+S.Sine(95,t)*.12f*Mathf.Exp(-t*22)); Add("crisp",.18f,(t,n)=>n*2.2f*Mathf.Pow(Mathf.Abs(Mathf.Sin(t*230)*Mathf.Sin(t*97+1)),1.6f)*Env(t,.18f)); Add("stone",.11f,(t,n)=>(S.Sine(230,t)*.40f+n*.9f)*Mathf.Exp(-t*48)); Add("ice",.14f,(t,n)=>(S.Sine(980,t)*.10f+S.Sine(310,t)*.22f+n*.6f)*Mathf.Exp(-t*40)); Add("wood",.15f,(t,n)=>(S.Sine(150,t)*.5f+S.Sine(390,t)*.18f+n*.5f)*Mathf.Exp(-t*32)); Add("tile",.13f,(t,n)=>(S.Sine(620,t)*.22f+S.Sine(1130,t)*.10f+n*.5f)*Mathf.Exp(-t*40)); Add("leaf",.17f,(t,n)=>S.Slide(t,170,110,.17f)*.35f*Mathf.Exp(-t*22)+n*.5f*Mathf.Exp(-t*40));
        Add("jump",.20f,(t,n)=>S.Slide(t,260,560,.20f)*.22f*Env(t,.20f)); Add("land",.20f,(t,n)=>S.Slide(t,130,70,.2f)*.55f*Mathf.Exp(-t*22)+n*.9f*Mathf.Exp(-t*42));
        Add("splash",.95f,(t,n)=>n*2.4f*Mathf.Exp(-t*5)*(1-Mathf.Exp(-t*90))+(Pop(t,.22f,240)+Pop(t,.36f,330)+Pop(t,.52f,280)+Pop(t,.64f,420))*.35f); Add("back",.40f,(t,n)=>(Pop(t,.02f,420)+Pop(t,.12f,620)+Pop(t,.22f,840))*.34f);
        // 機關
        Add("sprout",.16f,(t,n)=>Pop(t,.0f,420)*.30f+Pop(t,.05f,700)*.18f); Add("lift",1.5f,(t,n)=>S.Slide(t,120,330,1.5f)*.26f*Env(t,1.5f,.08f)*(1+.15f*Mathf.Sin(t*38))+(Bell(t,.25f,523,3)+Bell(t,.50f,659,3)+Bell(t,.75f,784,3))*.10f);
        Add("whoosh",1.4f,(t,n)=>n*2.6f*Mathf.Sin(Mathf.PI*t/1.4f)*(.6f+.4f*Mathf.Sin(t*19))); Add("rumble",1.0f,(t,n)=>(n*1.8f*(.55f+.45f*Mathf.Sin(2*Mathf.PI*13*t))+S.Sine(58,t)*.28f)*Env(t,1.0f,.05f)); Add("thud",.42f,(t,n)=>S.Slide(t,105,46,.4f)*.95f*Mathf.Exp(-t*13)+n*1.7f*Mathf.Exp(-t*48));
        Add("petal",1.5f,(t,n)=>(Bell(t,0,784,3)+Bell(t,.09f,988,3)+Bell(t,.18f,1175,3)+Bell(t,.27f,1568,2.2f)+Bell(t,.42f,1976,2.4f)*.6f)*.16f); Add("slot",1.8f,(t,n)=>(Bell(t,0,523,2)+Bell(t,0,659,2)+Bell(t,.12f,784,2)+Bell(t,.24f,1047,1.8f))*.15f+n*.5f*Mathf.Exp(-t*30));
        Add("croak",.55f,(t,n)=>{ float v=0; foreach(float a in new[]{0f,.24f}) { float u=t-a; if(u>0 && u<.20f) v+=(S.Slide(u,210,150,.2f)+.6f*S.Slide(u,420,300,.2f))*(.55f+.45f*Mathf.Sin(2*Mathf.PI*42*u))*Mathf.Sin(Mathf.PI*u/.2f); } return v*.34f; });
        Add("bloom",5.0f,(t,n)=>{ float v=0; foreach(var (a,f,d) in new[]{(0f,392f,1.2f),(0f,523f,1.2f),(.30f,659f,1.4f),(.60f,784f,1.4f),(.90f,1047f,1.1f),(1.35f,880f,1.4f),(1.65f,1047f,1.2f),(1.95f,1319f,1f),(2.4f,1568f,.9f),(2.4f,1047f,.9f),(2.4f,784f,.9f),(2.4f,523f,.8f)}) v+=Bell(t,a,f,d); return v*.12f+n*.5f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/2.4f)); });
        // 環境音
        Add("air0",6f,(t,n)=>{ float v=0; foreach(float a in new[]{.4f,.56f,.70f,2.3f,2.44f,3.9f,4.05f,4.20f,4.9f}) v+=Chirp(t,a,2700+300*Mathf.Sin(a*7),3900,.11f); return v*.30f+n*.16f*(.7f+.3f*Mathf.Sin(2*Mathf.PI*t/6)); });
        Add("air1",6f,(t,n)=>{ float w=.35f+.65f*Mathf.Pow(Mathf.Sin(Mathf.PI*t/3),2); return (S.Sine(4300,t)*.5f+S.Sine(4710,t)*.4f+n*1.1f)*(.5f+.5f*Mathf.Sin(2*Mathf.PI*58*t))*w*.26f; });
        Add("air2",6f,(t,n)=>{ float v=n*1.3f*(.45f+.40f*Mathf.Sin(2*Mathf.PI*t/6)+.15f*Mathf.Sin(2*Mathf.PI*t/2)); foreach(float a in new[]{.8f,1.7f,2.6f,4.0f,4.9f}) { float u=t-a; if(u>0 && u<.42f) v+=S.Sine(3900,u)*.16f*Mathf.Max(0,Mathf.Sin(2*Mathf.PI*17*u))*Mathf.Sin(Mathf.PI*u/.42f); } return v; });
        Add("air3",6f,(t,n)=>n*1.5f*(.40f+.38f*Mathf.Sin(2*Mathf.PI*t/6+1)+.12f*Mathf.Sin(2*Mathf.PI*t/1.5f))+S.Sine(640+18*Mathf.Sin(2*Mathf.PI*t/3),t)*.018f*(1+Mathf.Sin(2*Mathf.PI*t/6)));
        for(int i=0;i<4;i++) { air[i]=Source(0,true); air[i].clip=clips["air"+i]; air[i].Play(); }
    }
    internal void Play(string name,float volume=1,float pan=0,float pitch=1) { plays++; last=name; fx.pitch=pitch; fx.panStereo=Mathf.Clamp(pan,-1,1); fx.PlayOneShot(clips[name],volume*.7f); }
    internal void Mood(int season,float dt) { for(int i=0;i<4;i++) air[i].volume=Mathf.MoveTowards(air[i].volume,season==4?loud[i]*.4f:i==season?loud[i]:0,dt*.35f); }
    void OnDestroy() { foreach(var c in clips.Values) Destroy(c); }
}
}
