using System.Collections.Generic;
using UnityEngine;
using S = StageSound;

namespace MingChuan.Level17_FinalBoss
{
/// 全部由程式合成。每一招的預備、出手、落地都有自己的聲音，不看畫面也聽得出來是哪一招。
internal sealed class GateSounds : MonoBehaviour
{
    readonly Dictionary<string,AudioClip> clips=new(); readonly AudioSource[] voices=new AudioSource[14]; AudioSource hum, wind; int next; float babble;
    static float Env(float t,float a,float d) => Mathf.Min(1,t/a)*Mathf.Exp(-t*d);
    static float Growl(float t,float n,float f) { float w=S.Sine(f,t+.004f*Mathf.Sin(t*37)); return (Mathf.Sign(w)*.30f+w*.45f+S.Sine(f*2.03f,t)*.25f)*(.7f+.5f*Mathf.Sin(t*2*Mathf.PI*27))+n*.5f; }
    internal void Build()
    {
        for(int i=0;i<voices.Length;i++) { voices[i]=gameObject.AddComponent<AudioSource>(); voices[i].spatialBlend=0; voices[i].playOnAwake=false; }
        hum=gameObject.AddComponent<AudioSource>(); wind=gameObject.AddComponent<AudioSource>(); hum.loop=wind.loop=true; hum.spatialBlend=wind.spatialBlend=0; hum.volume=wind.volume=0;
        void A(string n,float s,System.Func<float,float,float> w) => clips[n]=S.Make(n,s,w);
        A("roar",1.7f,(t,n)=>Growl(t,n,S.Sine(1.6f,t)*9+66-t*12)*Mathf.Min(1,t*7)*Mathf.Clamp01((1.7f-t)*2)*.75f);
        A("grunt",.34f,(t,n)=>Growl(t,n,96-t*90)*Env(t,.01f,7)*.8f);
        A("laugh",1.15f,(t,n)=>{ float k=Mathf.Repeat(t,.19f); return Growl(k,n*.6f,118-t*26-k*130)*Mathf.Exp(-k*13)*Mathf.Clamp01((1.15f-t)*3)*.8f; });
        A("yelp",.55f,(t,n)=>(S.Slide(t,210,520,.18f)*(t<.18f?1:0)+(t>=.18f?S.Slide(t-.18f,520,130,.37f):0))*.45f*Mathf.Min(1,(.55f-t)*6)+Growl(t,n,150)*.2f*Mathf.Exp(-t*6));
        A("inhale",.85f,(t,n)=>n*Mathf.Pow(t/.85f,1.7f)*1.3f*Mathf.Clamp01((.85f-t)*14)+S.Slide(t,60,150,.85f)*.16f*(t/.85f));
        A("slam",.8f,(t,n)=>S.Slide(t,120,32,.35f)*Mathf.Exp(-t*7)*1.0f+n*1.2f*Mathf.Exp(-t*14)+n*.35f*Mathf.Exp(-t*4));
        A("toss",.36f,(t,n)=>n*Mathf.Sin(Mathf.PI*t/.36f)*.9f+S.Slide(t,420,190,.36f)*.10f);
        A("crumple",.32f,(t,n)=>n*(Mathf.Repeat(t*57,1)<.45f?1.2f:.35f)*Mathf.Exp(-t*9));
        A("slap",.22f,(t,n)=>n*1.4f*Mathf.Exp(-t*30)+S.Sine(150,t)*.4f*Mathf.Exp(-t*26));
        A("inkpad",.5f,(t,n)=>(S.Pluck(t,0,196,16)+S.Pluck(t,.12f,196,16)+S.Pluck(t,.24f,247,13))*.42f);
        A("stamp",.65f,(t,n)=>S.Slide(t,170,48,.2f)*Mathf.Exp(-t*10)*1.1f+n*1.3f*Mathf.Exp(-t*26)+S.Pluck(t,.05f,98,8)*.4f);
        A("roll",1.9f,(t,n)=>(n*.55f+S.Sine(64+6*Mathf.Sin(t*24),t)*.35f)*(.6f+.4f*Mathf.Sin(t*2*Mathf.PI*7.5f))*Mathf.Sin(Mathf.PI*t/1.9f));
        A("draw",.9f,(t,n)=>(n*.7f+S.Slide(t,760,1240,.9f)*.10f)*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.9f)));
        A("alarm",.62f,(t,n)=>{ float k=Mathf.Repeat(t,.047f); return (S.Sine(1870,k)+.7f*S.Sine(2790,k)+.4f*S.Sine(4130,k))*Mathf.Exp(-k*22)*.24f*Mathf.Clamp01((.62f-t)*5); });
        A("rain",1.1f,(t,n)=>n*(.4f+.6f*Mathf.PerlinNoise(t*34,0))*Mathf.Sin(Mathf.PI*t/1.1f)*1.1f);
        A("shine",.75f,(t,n)=>(S.Pluck(t,0,988,5)+S.Pluck(t,.09f,1319,5)+S.Pluck(t,.18f,1661,4))*.26f);
        A("coming",.5f,(t,n)=>S.Slide(t,392,1046,.5f)*.16f*(t/.5f)+S.Sine(1046,t)*.10f*(t>.40f?1:0));
        A("whiff",.24f,(t,n)=>n*Mathf.Sin(Mathf.PI*t/.24f)*.75f);
        A("swing",.18f,(t,n)=>n*Mathf.Sin(Mathf.PI*t/.18f)*1.0f+S.Slide(t,300,120,.18f)*.14f);
        A("bat",.55f,(t,n)=>S.Slide(t,260,70,.12f)*Mathf.Exp(-t*13)*1.0f+n*1.5f*Mathf.Exp(-t*42)+S.Pluck(t,.0f,587,9)*.32f);
        A("batgreat",1.1f,(t,n)=>S.Slide(t,330,50,.16f)*Mathf.Exp(-t*8)*1.0f+n*1.6f*Mathf.Exp(-t*34)+(S.Pluck(t,0,784,5)+S.Pluck(t,.05f,1175,4.5f)+S.Pluck(t,.10f,1568,4))*.28f);
        A("batweak",.4f,(t,n)=>S.Slide(t,180,110,.2f)*Mathf.Exp(-t*14)*.6f+n*.7f*Mathf.Exp(-t*40));
        A("facehit",1.1f,(t,n)=>S.Slide(t,190,30,.4f)*Mathf.Exp(-t*5)+n*1.5f*Mathf.Exp(-t*10)+S.Pluck(t,.03f,1870,7)*.22f+S.Pluck(t,.09f,2790,6)*.12f);
        A("whack",.26f,(t,n)=>S.Slide(t,240,90,.09f)*Mathf.Exp(-t*20)+n*1.2f*Mathf.Exp(-t*46)+S.Pluck(t,0,440,20)*.2f);
        A("whackbig",.6f,(t,n)=>S.Slide(t,280,46,.2f)*Mathf.Exp(-t*8)*1.1f+n*1.4f*Mathf.Exp(-t*22)+S.Pluck(t,.01f,880,9)*.26f);
        A("hurt",.55f,(t,n)=>S.Slide(t,560,110,.55f)*Mathf.Exp(-t*5)*.55f+n*.8f*Mathf.Exp(-t*18));
        A("jump",.2f,(t,n)=>S.Slide(t,260,620,.2f)*Mathf.Exp(-t*9)*.28f);
        A("land",.14f,(t,n)=>n*.7f*Mathf.Exp(-t*36)+S.Sine(96,t)*.3f*Mathf.Exp(-t*30));
        A("lampon",1.2f,(t,n)=>n*.9f*Mathf.Exp(-t*50)+(S.Slide(t,52,104,.9f)*.35f+S.Sine(208,t)*.10f)*Mathf.Min(1,t*2)*Mathf.Clamp01((1.2f-t)*2)+S.Pluck(t,0,131,8)*.4f);
        A("burn",.6f,(t,n)=>n*(.5f+.5f*Mathf.PerlinNoise(t*60,1))*Mathf.Exp(-t*5)*1.2f+S.Slide(t,900,1500,.6f)*.06f);
        A("giggle",.7f,(t,n)=>{ float k=Mathf.Repeat(t,.11f); return S.Sine(620+140*Mathf.Sin(t*9),k)*Mathf.Exp(-k*22)*.35f; });
        A("expose",1.6f,(t,n)=>n*Mathf.Exp(-t*4)+(S.Pluck(t,0,262,3)+S.Pluck(t,.10f,392,3)+S.Pluck(t,.20f,523,2.6f)+S.Pluck(t,.30f,784,2.2f))*.24f);
        A("step",.32f,(t,n)=>S.Slide(t,86,40,.2f)*Mathf.Exp(-t*13)*1.0f+n*.4f*Mathf.Exp(-t*24));
        A("lock",.16f,(t,n)=>(S.Pluck(t,0,1319,22)+S.Pluck(t,.04f,1760,22))*.34f);
        A("volley",.9f,(t,n)=>n*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.9f))*1.0f+S.Slide(t,240,980,.9f)*.10f);
        A("pop",.3f,(t,n)=>S.Slide(t,520,180,.1f)*Mathf.Exp(-t*16)*.7f+n*1.0f*Mathf.Exp(-t*30));
        A("break",.7f,(t,n)=>n*1.2f*Mathf.Exp(-t*10)+S.Pluck(t,.01f,1480,8)*.24f+S.Pluck(t,.06f,1976,7)*.2f+S.Slide(t,200,60,.3f)*Mathf.Exp(-t*9)*.5f);
        A("arrive",.42f,(t,n)=>(S.Pluck(t,0,659,10)+S.Pluck(t,.07f,880,9))*.32f+n*.3f*Mathf.Exp(-t*30));
        A("turn",2.4f,(t,n)=>(S.Slide(t,40,120,2.4f)*.5f+n*.7f*(t/2.4f))*Mathf.Clamp01((2.4f-t)*3)+Growl(t,n,52+t*22)*.35f*(t/2.4f));
        A("fanfare",2.6f,(t,n)=>{ float s=0; float[] f={392,523,659,784,1046}; for(int i=0;i<5;i++) s+=S.Pluck(t,i*.16f,f[i],i==4?1.3f:3); return s*.24f; });
        A("letter",1.6f,(t,n)=>(S.Pluck(t,0,523,2.4f)+S.Pluck(t,0,784,2.6f)+S.Pluck(t,.02f,1046,3))*.26f);
        A("clear",3.6f,(t,n)=>{ float s=0; float[] f={523,659,784,1046,1319,1568}; for(int i=0;i<6;i++) s+=S.Pluck(t,i*.13f,f[i],1.3f); return s*.20f; });
        A("bell",3f,(t,n)=>(S.Sine(392,t)+.6f*S.Sine(784.6f,t)+.35f*S.Sine(1178,t)+.2f*S.Sine(1961,t))*Mathf.Exp(-t*1.5f)*.30f);
        A("tick",.06f,(t,n)=>S.Sine(2100,t)*Mathf.Exp(-t*90)*.4f+n*.3f*Mathf.Exp(-t*120));
        for(int i=0;i<4;i++) { int k=i; A("talk"+i,.13f,(t,n)=>Growl(t,n*.5f,(92+k*21)*(1+.5f*Mathf.Sin(t*50)))*Mathf.Sin(Mathf.PI*t/.13f)*.75f); }
        clips["hum"]=S.Make("hum",2,(t,n)=>S.Sine(60,t)*.4f+S.Sine(120,t)*.2f+S.Sine(180,t)*.06f); clips["wind"]=S.Make("windy",4,(t,n)=>n*(.6f+.3f*Mathf.Sin(t*Mathf.PI*.5f))*.8f);
        hum.clip=clips["hum"]; wind.clip=clips["wind"]; hum.Play(); wind.Play();
    }
    internal void Play(string name,float volume=1,float pitch=1,float pan=0) { var v=voices[next++%voices.Length]; v.pitch=pitch; v.panStereo=Mathf.Clamp(pan,-1,1); v.clip=clips[name]; v.volume=volume*.55f; v.Play(); }
    /// 依左右位置出聲。
    internal void At(string name,float x,float volume=1,float pitch=1) => Play(name,volume,pitch,Mathf.Clamp(x/13f,-.85f,.85f));
    internal void Babble(float dt) { if((babble-=dt)>0) return; babble=Random.Range(.09f,.17f); Play("talk"+Random.Range(0,4),.55f,Random.Range(.85f,1.2f)); }
    internal void Bed(float lamp,float turn,float gust,float dt) { hum.volume=Mathf.Lerp(hum.volume,lamp*.16f,1-Mathf.Exp(-8*dt)); hum.pitch=1+Mathf.Min(.8f,turn*.010f); wind.volume=Mathf.Lerp(wind.volume,gust*.13f,1-Mathf.Exp(-2*dt)); }
    internal void Hush() { foreach(var v in voices) v.Stop(); hum.volume=wind.volume=0; }
    internal bool Has(string n) => clips.ContainsKey(n);
    void OnDestroy() { foreach(var c in clips.Values) Destroy(c); }
}
}
