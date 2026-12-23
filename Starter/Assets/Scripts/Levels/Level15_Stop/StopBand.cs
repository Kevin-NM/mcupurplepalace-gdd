using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace MingChuan.Level15_Stop
{
/// 樂隊：伴奏、提示音與音效。所有要合拍的聲音都用 PlayScheduled 排在 dspTime 上，不靠畫格。
internal sealed class StopBand : MonoBehaviour
{
    sealed class Voice { internal AudioSource s; internal object owner; internal double start, end; }
    readonly Dictionary<string,AudioClip> clips=new(); readonly List<Voice> voices=new();
    AudioSource vamp, song, drums; AudioClip full; const float Loud=.85f, Backing=.40f;
    /// 每個音色錄的是哪個音高（MIDI），其餘音高改播放速度。
    static float Root(string n) => n switch{ "horn" or "gold" or "ghost" or "mask"=>69, "mini"=>79, "twin"=>57, "ding"=>81, "hey"=>62, "wave"=>72, "tap"=>93, _=>0 };
    static float Level(string n) => n switch{ "horn"=>.42f, "mini" or "ding"=>.36f, "gold" or "twin" or "ghost" or "mask" or "hey"=>.46f, _=>.4f };
    internal bool Ready { get; private set; }
    internal bool HasSong => full;
    internal int played;

    AudioSource Source(float volume,bool loop) { var a=gameObject.AddComponent<AudioSource>(); a.playOnAwake=false; a.spatialBlend=0; a.volume=volume; a.loop=loop; a.priority=0; return a; }

    internal void Build()
    {
        foreach(var n in new[]{"horn","gold","mini","twin","ghost","mask","ding","hey","count","wave","waveoff","tap","tapoff","nope","swish","brake","door","zoom","cough","boo","lick","phew","clap","jump","win","lose"}) clips[n]=Resources.Load<AudioClip>("Stop_"+n);
        for(int i=0;i<28;i++) voices.Add(new Voice{s=Source(1,false)});
        vamp=Source(Backing*Loud,true); vamp.clip=Resources.Load<AudioClip>("StopVamp"); drums=Source(Backing*Loud,true); drums.clip=Resources.Load<AudioClip>("StopDrums"); song=Source(Backing*Loud,false);
        StartCoroutine(Fetch());
    }

    /// 伴奏由 PalaceMusic.LocalFile 找（LocalMusic 或隨遊戲附的 StreamingAssets/Music）。整首解開放進記憶體，才能從任何一拍準確開始。
    IEnumerator Fetch()
    {
        string file=PalaceMusic.LocalFile("Stop");
        if(file!=null)
        {
            using var q=UnityWebRequestMultimedia.GetAudioClip(new Uri(file).AbsoluteUri,AudioType.OGGVORBIS);
            ((DownloadHandlerAudioClip)q.downloadHandler).streamAudio=false;
            yield return q.SendWebRequest();
            if(q.result==UnityWebRequest.Result.Success) { full=DownloadHandlerAudioClip.GetContent(q); if(full && full.loadState==AudioDataLoadState.Failed) { Destroy(full); full=null; } }
            if(full) { full.name="Stop"; song.clip=full; } else Debug.LogWarning("[LastBus] Stop.ogg 無法載入，改用鼓點伴奏");
        }
        Ready=true;
    }

    // ---------------------------------------------------------------- 伴奏
    internal void Vamp(double dsp) { Silence(); vamp.timeSamples=0; vamp.PlayScheduled(dsp); }
    internal void VampUntil(double dsp) => vamp.SetScheduledEndTime(dsp);
    /// 從第 beat 拍開始唱。沒有 Stop.ogg 時用八拍鼓點循環，提示音照樣完整。
    internal void Song(double dsp,double seconds,double end)
    {
        leaving=0; song.volume=drums.volume=Backing*Loud; if(full) { song.Stop(); song.timeSamples=(int)Math.Round(seconds*full.frequency); song.PlayScheduled(dsp); }
        else { drums.Stop(); double loop=drums.clip.samples/(double)drums.clip.frequency; drums.timeSamples=(int)Math.Round(seconds%loop*drums.clip.frequency); drums.PlayScheduled(dsp); drums.SetScheduledEndTime(end); }
    }
    internal void Silence() { leaving=0; vamp.Stop(); song.Stop(); drums.Stop(); foreach(var v in voices) { v.s.Stop(); v.end=0; v.owner=null; } }
    /// 沒趕上車，歌聲跟著車越開越遠。
    internal void Leave(float seconds) { if(leaving<=0) { leaving=seconds; leave=seconds; } }
    float leaving, leave;
    void Update() { if(leaving>0) { leaving-=Time.unscaledDeltaTime; song.volume=drums.volume=Backing*Loud*Mathf.Clamp01(leaving/leave); if(leaving<=0) { song.Stop(); drums.Stop(); } } }
    internal AudioSource SongSource => full?song:drums;

    // ---------------------------------------------------------------- 單音
    Voice Free()
    {
        double now=AudioSettings.dspTime; Voice old=voices[0];
        foreach(var v in voices) { if(v.end<now) return v; if(v.start<old.start) old=v; }
        old.s.Stop(); return old;
    }
    /// owner 讓車開走時能把還沒響的門鈴收回。
    internal void Cue(string name,double dsp,float note,object owner=null,float volume=-1)
    {
        double now=AudioSettings.dspTime; if(dsp<now-.05) return;
        var v=Free(); var c=clips[name]; float root=Root(name); v.s.clip=c; v.s.pitch=root>0 && note>0?Mathf.Pow(2,(note-root)/12):1; v.s.volume=(volume<0?Level(name):volume)*Loud; v.s.panStereo=0;
        v.owner=owner; v.start=Math.Max(dsp,now); v.end=v.start+c.length/v.s.pitch+.05; v.s.PlayScheduled(v.start); played++;
    }
    internal void Take(object owner,double after) { foreach(var v in voices) if(v.owner==owner && v.start>after) { v.s.Stop(); v.end=0; v.owner=null; } }
    internal void Now(string name,float volume=.4f,float note=0,float pan=0)
    {
        var v=Free(); var c=clips[name]; float root=Root(name); double now=AudioSettings.dspTime; v.s.clip=c; v.s.pitch=root>0 && note>0?Mathf.Pow(2,(note-root)/12):1; v.s.volume=volume*Loud; v.s.panStereo=pan; v.owner=null; v.start=now; v.end=now+c.length/v.s.pitch+.05; v.s.Play(); played++;
    }
    void OnDestroy() { if(full) Destroy(full); }
}
}
