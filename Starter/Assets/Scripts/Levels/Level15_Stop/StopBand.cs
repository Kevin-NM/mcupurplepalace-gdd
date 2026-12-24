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
    /// 一種聲音：有音高的每個音各錄一個檔，沒有音高的有一到三個版本輪流播。gains 把響度對齊到原本的音量設定。
    [Serializable] sealed class Tone { public string name; public string[] clips; public float[] notes, gains; [NonSerialized] internal AudioClip[] audio; [NonSerialized] internal int turn; }
    [Serializable] sealed class Sheet { public Tone[] sounds; }
    readonly Dictionary<string,Tone> tones=new(); readonly List<Voice> voices=new();
    AudioSource vamp, song, drums; AudioClip full; const float Loud=.85f, Backing=.40f;
    static float Level(string n) => n switch{ "horn"=>.42f, "mini" or "ding"=>.36f, "gold" or "twin" or "ghost" or "mask" or "hey"=>.46f, _=>.4f };
    /// 伴奏的播放速度。原速時不碰音高。
    internal float tempo=1;
    internal bool Ready { get; private set; }
    internal bool HasSong => full;
    internal int played;

    AudioSource Source(float volume,bool loop) { var a=gameObject.AddComponent<AudioSource>(); a.playOnAwake=false; a.spatialBlend=0; a.volume=volume; a.loop=loop; a.priority=0; return a; }

    internal void Build()
    {
        foreach(var t in JsonUtility.FromJson<Sheet>(Resources.Load<TextAsset>("Sound/Stop/sounds").text).sounds) { t.audio=Array.ConvertAll(t.clips,c=>Resources.Load<AudioClip>("Sound/Stop/"+c)); tones[t.name]=t; }
        for(int i=0;i<28;i++) voices.Add(new Voice{s=Source(1,false)});
        vamp=Source(Backing*Loud,true); vamp.clip=Resources.Load<AudioClip>("StopVamp"); drums=Source(Backing*Loud,true); drums.clip=Resources.Load<AudioClip>("StopDrums"); song=Source(Backing*Loud,false);
        var effects=SoundBoard.Bus(SoundBus.Effects); foreach(var v in voices) v.s.outputAudioMixerGroup=effects; vamp.outputAudioMixerGroup=drums.outputAudioMixerGroup=song.outputAudioMixerGroup=SoundBoard.Bus(SoundBus.Music);
        StartCoroutine(Fetch());
    }

    /// 伴奏由 PalaceMusic.LocalFile 找（LocalMusic 或隨遊戲附的 StreamingAssets/Music）。整首解開放進記憶體，才能從任何一拍準確開始。
    IEnumerator Fetch()
    {
        string file=PalaceMusic.LocalFile("Stop");
        if(file!=null)
        {
            using var q=UnityWebRequestMultimedia.GetAudioClip(PalaceMusic.Address(file),AudioType.OGGVORBIS);
            ((DownloadHandlerAudioClip)q.downloadHandler).streamAudio=false;
            yield return q.SendWebRequest();
            if(q.result==UnityWebRequest.Result.Success) { full=DownloadHandlerAudioClip.GetContent(q); if(full && full.loadState==AudioDataLoadState.Failed) { Destroy(full); full=null; } }
            if(full) { full.name="Stop"; song.clip=full; } else Debug.LogWarning("[LastBus] Stop.ogg 無法載入，改用鼓點伴奏");
        }
        Ready=true;
    }

    // ---------------------------------------------------------------- 伴奏
    internal void Vamp(double dsp) { Silence(); vamp.pitch=tempo; vamp.timeSamples=0; vamp.PlayScheduled(dsp); }
    internal void VampUntil(double dsp) => vamp.SetScheduledEndTime(dsp);
    /// 從第 beat 拍開始唱。沒有 Stop.ogg 時用八拍鼓點循環，提示音照樣完整。
    internal void Song(double dsp,double seconds,double end)
    {
        leaving=0; song.pitch=drums.pitch=tempo; song.volume=drums.volume=Backing*Loud; if(full) { song.Stop(); song.timeSamples=(int)Math.Round(seconds*full.frequency); song.PlayScheduled(dsp); }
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
    /// 挑最接近的那個音的檔案，剩下的差距（多半是零）才改播放速度，起音的時間就不會跟著伸縮。
    void Load(Voice v,string name,float note,float volume)
    {
        var t=tones[name]; int k=0; if(t.notes[0]>0 && note>0) { for(int i=1;i<t.notes.Length;i++) if(Mathf.Abs(t.notes[i]-note)<Mathf.Abs(t.notes[k]-note)) k=i; } else k=t.turn++%t.audio.Length;
        v.s.clip=t.audio[k]; v.s.pitch=t.notes[k]>0 && note>0?Mathf.Pow(2,(note-t.notes[k])/12):1; v.s.volume=Mathf.Clamp01(volume*Loud*t.gains[k]);
    }
    /// owner 讓車開走時能把還沒響的門鈴收回。
    internal void Cue(string name,double dsp,float note,object owner=null,float volume=-1)
    {
        double now=AudioSettings.dspTime; if(dsp<now-.05) return;
        var v=Free(); Load(v,name,note,volume<0?Level(name):volume); v.s.panStereo=0;
        v.owner=owner; v.start=Math.Max(dsp,now); v.end=v.start+v.s.clip.length/v.s.pitch+.05; v.s.PlayScheduled(v.start); played++;
    }
    internal void Take(object owner,double after) { foreach(var v in voices) if(v.owner==owner && v.start>after) { v.s.Stop(); v.end=0; v.owner=null; } }
    internal void Now(string name,float volume=.4f,float note=0,float pan=0)
    {
        var v=Free(); double now=AudioSettings.dspTime; Load(v,name,note,volume); v.s.panStereo=pan; v.owner=null; v.start=now; v.end=now+v.s.clip.length/v.s.pitch+.05; v.s.Play(); played++;
    }
    void OnDestroy() { if(full) Destroy(full); }
}
}
