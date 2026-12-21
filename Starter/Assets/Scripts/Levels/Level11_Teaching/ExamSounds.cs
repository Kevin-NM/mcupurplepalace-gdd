using System.Collections.Generic;
using UnityEngine;
using S = StageSound;

namespace MingChuan.Level11_Teaching
{
/// 考場的聲音全部程式合成：冷氣低鳴、窗外的蟬、時鐘、筆尖、腳步、交卷與開門、眨眼、答對答錯，還有下課鐘。
/// AudioListener 留在校園，所以全部用 2D 聲音，用左右聲道表示方向。
internal sealed class ExamSounds : MonoBehaviour
{
    const int Rate=24000;
    readonly Dictionary<string,AudioClip> clips=new();
    AudioSource fx, hum, cicada, tick;
    internal float calm=1;

    /// 沒有結尾淡出的循環：多做一段，交疊到開頭，接縫就不會喀一聲。
    static AudioClip Loop(string name,float seconds,System.Func<float,float,float> wave)
    {
        int n=(int)(seconds*Rate), o=Rate/4; var a=new float[n+o]; var rnd=new System.Random(name.Length*13); float low=0;
        for(int i=0;i<a.Length;i++) { low+=((float)rnd.NextDouble()*2-1-low)*.32f; a[i]=wave(i/(float)Rate,low); }
        var d=new float[n];
        for(int i=0;i<n;i++) d[i]=a[i];
        for(int i=0;i<o;i++) { float k=i/(float)o; d[i]=a[i]*k+a[n+i]*(1-k); }
        var c=AudioClip.Create(name,n,1,Rate,false); c.SetData(d,0); return c;
    }

    static float Bell(float t,float start,float f)
    {
        if(t<start) return 0; float u=t-start;
        return (S.Sine(f,u)+.55f*S.Sine(f*2.01f,u)*Mathf.Exp(-u*1.5f)+.35f*S.Sine(f*2.76f,u)*Mathf.Exp(-u*2.5f)+.2f*S.Sine(f*5.4f,u)*Mathf.Exp(-u*4))*Mathf.Exp(-u*1.1f)*Mathf.Min(1,u*400);
    }

    internal void Build()
    {
        fx=gameObject.AddComponent<AudioSource>(); hum=gameObject.AddComponent<AudioSource>(); cicada=gameObject.AddComponent<AudioSource>(); tick=gameObject.AddComponent<AudioSource>();
        foreach(var a in new[]{fx,hum,cicada,tick}) { a.spatialBlend=0; a.playOnAwake=false; }
        void Add(string n,float s,System.Func<float,float,float> w) => clips[n]=S.Make(n,s,w);
        hum.clip=clips["hum"]=Loop("hum",4,(t,n)=>n*.10f+.05f*S.Sine(120,t)+.03f*S.Sine(240,t)+.02f*S.Sine(60,t));
        cicada.clip=clips["cicada"]=Loop("cicada",6,(t,n)=>{ float b=.5f+.5f*Mathf.Sin(t*2*Mathf.PI/3f); float buzz=Mathf.Sin(2*Mathf.PI*4200*t+3*Mathf.Sin(2*Mathf.PI*90*t)); return buzz*(.06f+.05f*b)*(.6f+.4f*Mathf.Abs(Mathf.Sin(t*2*Mathf.PI*11))); });
        hum.loop=cicada.loop=true; hum.volume=.22f; cicada.volume=.10f; cicada.panStereo=-.55f;
        Add("tick",.05f,(t,n)=>(n*.7f+S.Sine(2600,t)*.5f)*Mathf.Exp(-t*120));
        Add("scratch",.22f,(t,n)=>n*(.5f+.5f*Mathf.Sin(t*180))*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.22f))*.55f);
        Add("step",.12f,(t,n)=>(n*.8f+S.Sine(90,t)*.6f)*Mathf.Exp(-t*40));
        Add("submit",.7f,(t,n)=>n*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.35f))*.6f+(t>.32f?(n*1.2f+S.Sine(110,t)*.8f)*Mathf.Exp(-(t-.32f)*30):0));
        Add("door",1.0f,(t,n)=>(S.Slide(t,260,180,1)*.12f*Mathf.Abs(Mathf.Sin(t*40))*Mathf.Exp(-t*2))+(n*1.3f+S.Sine(140,t)*.6f)*Mathf.Exp(-t*45));
        Add("blink",.5f,(t,n)=>n*.5f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.5f))+S.Slide(t,180,60,.5f)*.18f*Mathf.Exp(-t*4));
        Add("right",.9f,(t,n)=>(S.Pluck(t,0,784,6)+S.Pluck(t,.11f,1175,5))*.30f);
        Add("wrong",1.4f,(t,n)=>S.Slide(t,330,110,1.4f)*.20f*Mathf.Exp(-t*1.2f)+(Mathf.Sign(Mathf.Sin(2*Mathf.PI*92*t))*.5f+.5f*Mathf.Sign(Mathf.Sin(2*Mathf.PI*97*t)))*.06f*Mathf.Exp(-t*2));
        Add("rewind",1.0f,(t,n)=>S.Slide(t,900,200,1)*.12f*Mathf.Abs(Mathf.Sin(t*90))+n*.2f*Mathf.Exp(-t*3));
        Add("zap",.35f,(t,n)=>(S.Sine(120,t)*.4f+n*.3f)*Mathf.Abs(Mathf.Sin(t*400))*Mathf.Exp(-t*8));
        Add("flutter",.6f,(t,n)=>n*.45f*Mathf.Abs(Mathf.Sin(t*60))*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.6f)));
        Add("cheer",2.6f,(t,n)=>(n*.5f*(.7f+.3f*Mathf.Sin(t*11))+(S.Pluck(t,0,523,2)+S.Pluck(t,.15f,659,2)+S.Pluck(t,.3f,784,2)+S.Pluck(t,.45f,1046,1.4f))*.2f)*Mathf.Min(1,(2.6f-t)*2));
        Add("whoosh",.8f,(t,n)=>n*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.8f))*.55f);
        // 西敏寺鐘聲的兩句：E C D G，G D E C
        float[] tune={329.6f,261.6f,293.7f,196.0f,196.0f,293.7f,329.6f,261.6f};
        Add("bell",6.4f,(t,n)=>{ float v=0; for(int i=0;i<tune.Length;i++) v+=Bell(t,i*.62f+(i>=4?.4f:0),tune[i]); return v*.16f; });
    }

    internal void Begin() { hum.Play(); cicada.Play(); }

    internal void Play(string name,float volume=1,float pan=0,float pitch=1) { fx.pitch=pitch; fx.panStereo=Mathf.Clamp(pan,-1,1); fx.PlayOneShot(clips[name],volume*.6f); }

    /// 時鐘的滴答聲：越靠近前面越清楚，左右聲道跟著時鐘的方向。
    internal void Tick(float volume,float pan,float pitch) { tick.pitch=pitch; tick.panStereo=Mathf.Clamp(pan,-1,1); tick.PlayOneShot(clips["tick"],volume*.6f); }

    internal void Mood(float quiet,float dt)
    {
        hum.volume=Mathf.MoveTowards(hum.volume,.22f*quiet,dt*.5f);
        cicada.volume=Mathf.MoveTowards(cicada.volume,.10f+.10f*(1-quiet),dt*.3f);
    }

    void OnDestroy() { foreach(var c in clips.Values) Destroy(c); }
}
}
