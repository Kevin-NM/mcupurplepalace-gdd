using UnityEngine;

namespace MingChuan.Level15_Stop
{
/// 音訊執行緒的脈搏：每混一塊聲音就記下「這時是幾點、聲音走到哪」，不受畫格快慢影響。
/// 掛在一個只播靜音的音源上，才會每一塊都被呼叫。
[RequireComponent(typeof(AudioSource))]
internal sealed class StopPulse : MonoBehaviour
{
    internal const int Size=512; static readonly double Tick=1.0/System.Diagnostics.Stopwatch.Frequency;
    internal readonly double[] at=new double[Size], dsp=new double[Size]; internal volatile int count;
    internal static double Watch => System.Diagnostics.Stopwatch.GetTimestamp()*Tick;
    AudioClip hush;
    void Awake() { hush=AudioClip.Create("Hush",4800,1,48000,false); hush.SetData(new float[4800],0); var a=GetComponent<AudioSource>(); a.clip=hush; a.loop=true; a.spatialBlend=0; a.priority=0; a.Play(); }
    internal void Again() { var a=GetComponent<AudioSource>(); if(!a.isPlaying) a.Play(); }
    void OnAudioFilterRead(float[] data,int channels) { int k=count%Size; at[k]=Watch; dsp[k]=AudioSettings.dspTime; count++; }
    void OnDestroy() => Destroy(hush);
}

/// 把滑鼠事件的時間換成音樂的時間。
/// 音效卡大約每 10 毫秒才來要一次聲音，所以每一塊的「聲音時間減現實時間」會抖；最早被要走的那幾塊最準，
/// 取最近兩秒的最大值就很穩。音效卡停頓會讓差值突然變小，連續幾塊都這樣就重新量。
internal sealed class StopClock
{
    const int Size=1024; const double Window=2, Stall=.10;
    readonly double[] gap=new double[Size], when=new double[Size];
    int count, head, low, read; double best; internal double zero; internal StopPulse pulse;
    internal int resets;
    /// 重新開始量之後，已經收到幾塊新的聲音。
    internal int Fresh => first?0:count;
    internal double Now => Dsp(Time.realtimeSinceStartupAsDouble);
    internal double Dsp(double real) => real+best;

    internal void Clear() { count=head=low=0; best=0; zero=Time.realtimeSinceStartupAsDouble-StopPulse.Watch; if(pulse) { read=pulse.count; pulse.Again(); } Add(Time.realtimeSinceStartupAsDouble,AudioSettings.dspTime); first=true; }
    bool first;
    internal void Sample()
    {
        int n=pulse?pulse.count:0; if(n==read) return; if(n-read>StopPulse.Size/2) read=n-StopPulse.Size/2;
        if(first) { first=false; count=0; }
        for(;read<n;read++) { int k=read%StopPulse.Size; Add(pulse.at[k]+zero,pulse.dsp[k]); }
    }
    internal void Add(double real,double dsp)
    {
        double g=dsp-real;
        low=count>8 && g<best-Stall?low+1:0;
        if(low>=4) { count=0; low=0; resets++; }
        gap[head]=g; when[head]=real; head=(head+1)%Size; if(count<Size) count++;
        best=double.MinValue;
        for(int i=1;i<=count;i++) { int k=(head-i+Size)%Size; if(real-when[k]>Window) break; if(gap[k]>best) best=gap[k]; }
    }
}
}
