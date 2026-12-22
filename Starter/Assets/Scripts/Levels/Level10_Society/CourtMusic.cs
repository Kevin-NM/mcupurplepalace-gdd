using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace MingChuan.Level10_Society
{
/// 法庭自己的配樂：開庭、證詞、詰問、追擊、真相、勝訴、休庭。檔案放在 LocalMusic，不進 Git。
/// 任何一首缺檔時整關退回原本的 Society.ogg，由 PalaceMusic 播，不會有的有、有的沒有。
internal sealed class CourtMusic : MonoBehaviour
{
    static readonly Dictionary<string,string> files=new() { ["trial"]="CourtTrial", ["witness"]="CourtTestimony", ["cross"]="CourtCross", ["chase"]="CourtChase", ["truth"]="CourtTruth", ["win"]="CourtVictory", ["recess"]="CourtRecess" };
    const float Level=.25f;     // 檔案做到 -18 LUFS，壓到約 -30
    readonly Dictionary<string,AudioSource> tracks=new(); readonly Dictionary<string,float> goals=new();
    PalaceMusic campus; internal bool Own { get; private set; } internal string Playing { get; private set; }="";
    float soft=1, softGoal=1;

    internal void Build()
    {
        campus=FindFirstObjectByType<PalaceMusic>(); Own=true;
        foreach(var f in files.Values) if(PalaceMusic.LocalFile(f)==null) Own=false;
        if(!Own) return;
        if(campus) campus.Duck(0);
        foreach(var (k,f) in files) StartCoroutine(Load(k,PalaceMusic.LocalFile(f)));
    }

    IEnumerator Load(string key,string path)
    {
        using var q=UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri,AudioType.OGGVORBIS);
        ((DownloadHandlerAudioClip)q.downloadHandler).streamAudio=true;
        yield return q.SendWebRequest();
        if(q.result!=UnityWebRequest.Result.Success) { Debug.LogWarning("[CourtMusic] "+key+" 無法載入"); yield break; }
        var s=gameObject.AddComponent<AudioSource>(); s.playOnAwake=false; s.loop=true; s.spatialBlend=0; s.volume=0; s.outputAudioMixerGroup=SoundBoard.Bus(SoundBus.Music);
        s.clip=DownloadHandlerAudioClip.GetContent(q); s.clip.name=files[key]; tracks[key]=s; goals[key]=0;
        if(key==Playing) Start(key);
    }

    void Start(string key) { var s=tracks[key]; goals[key]=1; if(!s.isPlaying) { s.time=0; s.Play(); } }

    /// 換一首；stop 是安靜。同一首不會從頭開始。
    internal void Play(string key)
    {
        if(key==Playing) return; Playing=key; softGoal=1;
        foreach(var k in new List<string>(goals.Keys)) goals[k]=0;
        if(tracks.ContainsKey(key)) Start(key);
    }
    /// 舉證、判決前的停頓：暫時壓低。
    internal void Hush(float level) => softGoal=level;

    void Update()
    {
        float dt=Time.deltaTime; soft=Mathf.MoveTowards(soft,softGoal,dt*2.2f);
        if(!Own) { if(campus) campus.Duck(Playing=="stop"?.12f:soft); return; }
        foreach(var (k,s) in tracks) { float g=goals[k]; s.volume=Mathf.MoveTowards(s.volume,g*Level*soft,dt*Level*(g>0?3.5f:2.2f)); if(s.volume<=0 && g<=0 && s.isPlaying) s.Stop(); }
    }

    void OnDestroy() { if(campus) campus.Duck(1); foreach(var s in tracks.Values) if(s && s.clip) Destroy(s.clip); }
}
}
