using System.Collections.Generic;
using UnityEngine;
using S = StageSound;

namespace MingChuan.Level12_Dorm
{
/// 守夜的聲音全部程式合成。AudioListener 留在校園，所以每個方向（窗、門、衣櫃、上舖）各有一個 2D 音源，
/// 依玩家頭部的角度設左右聲道；在背後的聲音加低通變悶，轉過去就變清楚。每個方向的音色都不一樣：
/// 門是腳步與門把、窗是風聲與敲玻璃、衣櫃是衣架叮噹、上舖是木頭嘎吱與紙沙沙，校貓是鈴鐺與喵。
internal sealed class DormSounds : MonoBehaviour
{
    const int Rate=24000;
    internal const int Spots=4;
    readonly Dictionary<string,AudioClip> clips=new();
    readonly AudioSource[] spot=new AudioSource[Spots];
    readonly AudioLowPassFilter[] low=new AudioLowPassFilter[Spots];
    internal readonly float[] pan=new float[Spots], cutoff=new float[Spots], gain=new float[Spots];
    AudioSource fx, crickets, fridge, heart;
    AudioLowPassFilter cricketLow, fridgeLow;
    internal float fear, quiet=1;

    static AudioClip Loop(string name,float seconds,System.Func<float,float,float> wave)
    {
        int n=(int)(seconds*Rate), o=Rate/4; var a=new float[n+o]; var rnd=new System.Random(name.Length*31); float lo=0;
        for(int i=0;i<a.Length;i++) { lo+=((float)rnd.NextDouble()*2-1-lo)*.32f; a[i]=wave(i/(float)Rate,lo); }
        var d=new float[n];
        for(int i=0;i<n;i++) d[i]=a[i];
        for(int i=0;i<o;i++) { float k=i/(float)o; d[i]=a[i]*k+a[n+i]*(1-k); }
        var c=AudioClip.Create(name,n,1,Rate,false); c.SetData(d,0); return c;
    }

    static float Env(float t,float len,float attack=.01f) => Mathf.Clamp01(t/attack)*Mathf.Clamp01((len-t)/(len*.35f));
    /// 正弦加顫音，phase 直接算，不會跑音。
    static float Wobble(float t,float f,float depth,float rate) => Mathf.Sin(2*Mathf.PI*f*t+depth/rate*Mathf.Sin(2*Mathf.PI*rate*t));
    static float Ping(float t,float start,float f,float decay) { if(t<start) return 0; float u=t-start; return (S.Sine(f,u)+.4f*S.Sine(f*2.76f,u)+.2f*S.Sine(f*5.4f,u))*Mathf.Exp(-u*decay)*Mathf.Min(1,u*600); }

    AudioSource Child(string name,out AudioLowPassFilter filter)
    {
        var g=new GameObject(name); g.transform.SetParent(transform,false);
        var a=g.AddComponent<AudioSource>(); a.spatialBlend=0; a.playOnAwake=false;
        filter=g.AddComponent<AudioLowPassFilter>(); filter.cutoffFrequency=22000; filter.lowpassResonanceQ=1;
        return a;
    }

    internal void Build()
    {
        string[] names={"Window","Door","Closet","Bunk"};
        for(int i=0;i<Spots;i++) { spot[i]=Child(names[i],out low[i]); gain[i]=1; cutoff[i]=22000; }
        fx=gameObject.AddComponent<AudioSource>(); fx.spatialBlend=0; fx.playOnAwake=false;
        crickets=Child("Crickets",out cricketLow); fridge=Child("Fridge",out fridgeLow);
        heart=gameObject.AddComponent<AudioSource>(); heart.spatialBlend=0; heart.playOnAwake=false;
        void Add(string n,float s,System.Func<float,float,float> w) => clips[n]=S.Make(n,s,w);
        // ambience: crickets outside the balcony, the mini fridge behind the bed, a heartbeat that grows with danger
        crickets.clip=clips["crickets"]=Loop("crickets",6,(t,n)=>{ float gate=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*2*Mathf.PI*2.6f)),8)*(.5f+.5f*Mathf.Sin(t*2*Mathf.PI*.37f)); float g2=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*2*Mathf.PI*3.3f+1)),10)*(.5f+.5f*Mathf.Cos(t*2*Mathf.PI*.23f)); return (S.Sine(4700,t)*gate+S.Sine(4100,t)*g2*.7f)*.10f*(.6f+.4f*Mathf.Abs(Mathf.Sin(t*2*Mathf.PI*30))); });
        fridge.clip=clips["fridge"]=Loop("fridge",4,(t,n)=>n*.05f+.035f*S.Sine(50,t)+.015f*S.Sine(100,t));
        heart.clip=clips["heart"]=Loop("heartbeat",.9f,(t,n)=>{ float a=t<.12f?Mathf.Exp(-t*30):0, b=t>.24f && t<.38f?Mathf.Exp(-(t-.24f)*34):0; return (S.Sine(52,t)*.9f+n*.4f)*(a+.7f*b)*.8f; });
        crickets.loop=fridge.loop=heart.loop=true; crickets.volume=.16f; fridge.volume=.10f; heart.volume=0;
        // door: footsteps in the corridor, the handle, the hinge, a slam
        Add("step",.20f,(t,n)=>(S.Sine(64,t)*.9f+n*.6f)*Mathf.Exp(-t*26)+n*.35f*Mathf.Exp(-t*110));
        Add("knob",.40f,(t,n)=>{ float v=0; for(int k=0;k<4;k++){ float u=t-k*.075f; if(u<0) continue; v+=(S.Sine(2350,u)*.5f+S.Sine(3720,u)*.3f+n*.5f)*Mathf.Exp(-u*75); } return v*.6f; });
        Add("creak",1.0f,(t,n)=>(Wobble(t,330+180*t,30,7)*.25f+Mathf.Sign(Mathf.Sin(2*Mathf.PI*(165+90*t)*t))*.06f)*Mathf.Abs(Mathf.Sin(t*28))*Env(t,1));
        Add("slam",1.0f,(t,n)=>(n*1.3f+S.Sine(52,t)*.9f)*Mathf.Exp(-t*13)+n*.25f*Mathf.Exp(-t*3.5f));
        // window: wind, three knocks on the glass, a squeak, the sliding door
        Add("wind",1.8f,(t,n)=>n*1.1f*Mathf.Sin(Mathf.PI*t/1.8f)+Wobble(t,640,60,1.3f)*.035f*Mathf.Sin(Mathf.PI*t/1.8f));
        Add("knock",.15f,(t,n)=>(S.Sine(1240,t)*.6f+S.Sine(2950,t)*.22f+n*.6f*Mathf.Exp(-t*260))*Mathf.Exp(-t*42));
        Add("squeak",.55f,(t,n)=>S.Slide(t,1700,2500,.55f)*.18f*Mathf.Abs(Mathf.Sin(t*48))*Env(t,.55f));
        Add("slide",.8f,(t,n)=>(n*.9f*(.6f+.4f*Mathf.Sin(t*26))+S.Sine(95,t)*.2f)*Env(t,.8f,.05f));
        // wardrobe: hangers ringing against each other, the small door
        Add("jingle",.8f,(t,n)=>(Ping(t,0,3150,9)+Ping(t,.07f,4230,10)*.8f+Ping(t,.16f,3640,9)*.7f+Ping(t,.27f,4790,11)*.6f+Ping(t,.40f,3380,12)*.5f)*.18f);
        Add("wardrobe",.6f,(t,n)=>(Wobble(t,560+260*t,40,9)*.18f)*Mathf.Abs(Mathf.Sin(t*36))*Env(t,.6f)+n*.2f*Mathf.Exp(-t*20));
        // upper bunk: low wooden groan, paper rustle
        Add("groan",1.3f,(t,n)=>{ float f=150-45*t; float saw=Mathf.Sin(2*Mathf.PI*f*t)+.5f*Mathf.Sin(4*Mathf.PI*f*t)+.33f*Mathf.Sin(6*Mathf.PI*f*t); return saw*.16f*Mathf.Pow(Mathf.Abs(Mathf.Sin(t*13)),1.5f)*Env(t,1.3f,.08f); });
        Add("rustle",.7f,(t,n)=>n*1.6f*Mathf.Abs(Mathf.Sin(t*131))*Mathf.Abs(Mathf.Sin(t*37+1))*Env(t,.7f,.03f));
        // the campus cat
        Add("meow",.6f,(t,n)=>{ float ph=2*Mathf.PI*(560*t-300*.6f/Mathf.PI*(Mathf.Cos(Mathf.PI*t/.6f)-1)); return (Mathf.Sin(ph)+.45f*Mathf.Sin(2*ph)+.2f*Mathf.Sin(3*ph))*.22f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.6f)); });
        Add("bell",.7f,(t,n)=>(Ping(t,0,2620,8)+Ping(t,.16f,2700,9)*.7f)*.20f);
        // the paper ghosts: a soft hoot, the squeak when frozen, a whimper running off, the pounce
        Add("hoot",1.0f,(t,n)=>(Wobble(t,250+40*t,22,6)*.32f+n*.25f)*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/1)));
        Add("eek",.32f,(t,n)=>(S.Slide(t,900,1450,.32f)*.22f+S.Slide(t,1800,2900,.32f)*.06f)*Env(t,.32f));
        Add("whimper",.9f,(t,n)=>Wobble(t,620-380*t,40,9)*.26f*Env(t,.9f,.02f)+(t>.72f?n*.8f*Mathf.Exp(-(t-.72f)*20):0));
        Add("windup",.7f,(t,n)=>n*1.4f*Mathf.Pow(t/.7f,2)*Mathf.Clamp01((.7f-t)*30)+S.Slide(t,200,500,.7f)*.08f*t);
        Add("boo",.7f,(t,n)=>(S.Slide(t,300,560,.18f)*(t<.18f?1:0)+Wobble(t,520-200*t,30,12)*(t>=.18f?1:0))*.42f*Env(t,.7f,.01f)+n*.5f*Mathf.Exp(-t*8));
        Add("poof",.6f,(t,n)=>n*1.2f*Mathf.Exp(-t*14)+(Ping(t,.05f,2900,10)+Ping(t,.12f,3900,12))*.12f);
        // flashlight
        Add("click",.06f,(t,n)=>(n*1.2f+S.Sine(3100,t)*.4f)*Mathf.Exp(-t*130));
        Add("flash",.6f,(t,n)=>n*1.4f*Mathf.Exp(-t*30)+S.Slide(t,1500,320,.5f)*.22f*Mathf.Exp(-t*5));
        Add("fizzle",.7f,(t,n)=>n*1.2f*Mathf.Abs(Mathf.Sin(t*85))*Mathf.Exp(-t*3.5f)+S.Sine(118,t)*.12f*Mathf.Exp(-t*4));
        Add("beep",.32f,(t,n)=>S.Sine(1480,t)*.22f*((t<.08f || t>.16f && t<.24f)?1:0));
        // results
        Add("hurt",.7f,(t,n)=>S.Slide(t,520,170,.7f)*.24f*Env(t,.7f));
        Add("chord",1.6f,(t,n)=>(S.Pluck(t,0,523,3)+S.Pluck(t,.12f,659,3)+S.Pluck(t,.24f,784,3)+S.Pluck(t,.36f,1046,2.4f))*.20f);
        Add("alarm",2.6f,(t,n)=>{ float g=(t%.6f)<.36f && (t%.12f)<.07f?1:0; return S.Sine(2050,t)*.22f*g; });
        Add("birds",2.4f,(t,n)=>{ float v=0; foreach(float s in new[]{0f,.22f,.36f,.9f,1.05f,1.6f,1.72f,1.84f}){ float u=t-s; if(u>0 && u<.09f) v+=S.Slide(u,2600,4100,.09f)*Mathf.Sin(Mathf.PI*u/.09f); } return v*.16f; });
        Add("morning",3.2f,(t,n)=>(S.Pluck(t,0,392,1.2f)+S.Pluck(t,.3f,494,1.2f)+S.Pluck(t,.6f,587,1.1f)+S.Pluck(t,.9f,784,.9f)+S.Sine(196,t)*.3f*Mathf.Sin(Mathf.PI*t/3.2f))*.18f);
    }

    internal void Begin() { crickets.Play(); fridge.Play(); heart.Play(); }

    /// 從某個方向播一聲（0 窗、1 門、2 衣櫃、3 上舖）。左右與悶不悶由 Aim 每格更新。
    internal void At(int i,string name,float volume=1,float pitch=1) { spot[i].pitch=pitch; spot[i].PlayOneShot(clips[name],volume*.75f); }
    internal void Play(string name,float volume=1,float pan=0,float pitch=1) { fx.pitch=pitch; fx.panStereo=Mathf.Clamp(pan,-1,1); fx.PlayOneShot(clips[name],volume*.6f); }
    internal void Hush(int i) => spot[i].Stop();

    /// 依聲源相對頭部的水平角度（度，右正）算左右聲道、背後的低通與音量。
    internal static (float pan,float cut,float gain) Ear(float rel)
    {
        float r=rel*Mathf.Deg2Rad, behind=Mathf.Max(0,-Mathf.Cos(r));
        float pan=Mathf.Sin(r)*.9f;
        float cut=Mathf.Lerp(20000,1300,Mathf.Pow(behind,.8f));
        float gain=Mathf.Lerp(1,.8f,behind)*(Mathf.Abs(rel)<30?1.1f:1);
        return (pan,cut,gain);
    }

    internal void Aim(int i,float rel)
    {
        (pan[i],cutoff[i],gain[i])=Ear(rel);
        spot[i].panStereo=pan[i]; low[i].cutoffFrequency=cutoff[i]; spot[i].volume=gain[i]*quiet;
    }

    internal void Tick(float cricketRel,float fridgeRel,float dawn,float dt)
    {
        var (p,c,g)=Ear(cricketRel); crickets.panStereo=p; cricketLow.cutoffFrequency=c; crickets.volume=.16f*g*(1-dawn);
        (p,c,g)=Ear(fridgeRel); fridge.panStereo=p; fridgeLow.cutoffFrequency=c; fridge.volume=.10f*g;
        heart.volume=Mathf.MoveTowards(heart.volume,.5f*fear*(1-dawn),dt*1.5f);
        heart.pitch=Mathf.Lerp(.9f,1.25f,fear);
    }

    void OnDestroy() { foreach(var c in clips.Values) Destroy(c); }
}
}
