using System;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;

namespace MingChuan.Level15_Stop
{
/// 延遲校正：跟著八聲「叩」按左鍵，取中位數。喇叭、藍牙耳機、螢幕與手的習慣一次量完，記在這台電腦。
internal sealed class StopTuner
{
    internal const int Clicks=8;
    /// 記在 PlayerPrefs 的前綴；測試換成別的，才不會動到玩家的校正。
    internal static string Slot="Stop."; static string Key => Slot+"LatencyMs"; internal const double Gap=1;
    readonly List<double> errors=new(); readonly bool[] taken=new bool[Clicks]; internal double start; internal bool done, good; internal double value;
    internal static bool Saved => PlayerPrefs.HasKey(Key);
    internal static double Latency { get => Saved?PlayerPrefs.GetFloat(Key)/1000.0:Guess; set { PlayerPrefs.SetFloat(Key,(float)(value*1000)); PlayerPrefs.Save(); } }
    internal static bool Practiced { get => PlayerPrefs.GetInt(Slot+"Practiced",0)==1; set { PlayerPrefs.SetInt(Slot+"Practiced",value?1:0); PlayerPrefs.Save(); } }
    /// 沒校正過就用緩衝區長度估計。
    internal static double Guess { get { AudioSettings.GetDSPBufferSize(out int n,out int k); return n*(k-1.0)/AudioSettings.outputSampleRate+(Thumbs.On?.15:.015); } }
    internal int Heard { get; private set; }
    internal double At(int i) => start+i*Gap;

    /// 手機與藍牙耳機慢得多：量得到的範圍往後挪，最多到 0.45 秒。
    static double Middle => Thumbs.On?.16:.08; static double Reach => Thumbs.On?.36:.32; static double Most => Thumbs.On?.45:.35; static double Loose => Thumbs.On?.060:.045;
    internal void Press(double dsp) { int i=(int)Math.Round((dsp-Middle-start)/Gap); if(i<0 || i>=Clicks || taken[i]) return; double e=dsp-At(i); if(Math.Abs(e-Middle)>Reach) return; taken[i]=true; Heard++; if(i>=2) errors.Add(e); }
    /// 前兩下當暖身。至少要有四下，而且彼此夠接近才採用。
    internal void Finish()
    {
        done=true; if(errors.Count<4) return; errors.Sort(); double m=Median(errors); var off=new List<double>(); foreach(var e in errors) off.Add(Math.Abs(e-m)); off.Sort(); if(Median(off)>Loose) return; good=true; value=Math.Min(Most,Math.Max(-.05,m)); Latency=value;
    }
    static double Median(List<double> v) => v.Count%2==1?v[v.Count/2]:(v[v.Count/2-1]+v[v.Count/2])*.5;
}
}
