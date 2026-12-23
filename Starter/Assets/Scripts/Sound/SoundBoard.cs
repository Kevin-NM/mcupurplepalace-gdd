using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

/// 聲音要從混音器的哪一軌出去。設定頁的主音量是 AudioListener.volume，永遠在所有軌之後，不受影響。
public enum SoundBus { Music, Effects, Interface, Ambience }

/// 全遊戲共用的音效播放元件。一關一個資料夾：Assets/Sound/Resources/Sound/<資料夾>/，裡面是音檔和 sounds.json。
/// 同一個名稱可以有好幾個版本，隨機輪播、不連續重複，音高與音量小幅變化。做法與音量層級寫在 docs/sound-style.md。
public sealed class SoundBoard : MonoBehaviour
{
    [Serializable] sealed class Entry
    {
        public string name; public string[] clips; public string bus="Effects";
        public float volume=1;          // 線性音量，建議維持在 1 附近，響度在音檔裡就先對好
        public float pitch=.03f;        // 音高隨機範圍，±比例
        public float gain=1;            // 音量隨機範圍，±dB
        public float gap=.03f;          // 同一個聲音最短間隔（秒），連按時不會疊成一團
        public int voices=3;            // 同時最多幾個
    }
    [Serializable] sealed class Sheet { public Entry[] sounds; }
    sealed class Sound { internal Entry entry; internal AudioClip[] clips; internal readonly List<int> bag=new(); internal int last=-1; internal float when=-9; internal readonly List<AudioSource> playing=new(); }

    static AudioMixer mixer;
    /// 混音器的一軌；找不到混音器時回傳 null，聲音照樣出得來。
    public static AudioMixerGroup Bus(SoundBus bus)
    {
        if(!mixer) mixer=Resources.Load<AudioMixer>("GameMixer");
        var g=mixer?mixer.FindMatchingGroups(bus.ToString()):null; return g!=null && g.Length>0?g[0]:null;
    }

    readonly Dictionary<string,Sound> sounds=new(); readonly List<AudioSource> pool=new(); readonly System.Random dice=new();
    readonly Dictionary<string,AudioSource> beds=new(); readonly Dictionary<string,float> goals=new(), paces=new();
    /// 測試讀取用：播了幾次、上一個播的檔名、找不到的名稱。
    public int Played { get; private set; } public string LastClip { get; private set; } public int Missing { get; private set; }

    /// 讀進一個資料夾的音效。parent 被刪掉時聲音也一起收掉。
    /// through 為 true 時，暫停（AudioListener.pause）期間照樣出聲，給選單用。
    public static SoundBoard Open(Transform parent,string folder,bool through=false)
    {
        var b=new GameObject("Sound "+folder).AddComponent<SoundBoard>(); b.through=through; b.transform.SetParent(parent,false);
        var text=Resources.Load<TextAsset>("Sound/"+folder+"/sounds"); if(!text) { Debug.LogWarning("[SoundBoard] 找不到 "+folder+"/sounds.json"); return b; }
        foreach(var e in JsonUtility.FromJson<Sheet>(text.text).sounds)
        {
            var clips=new List<AudioClip>(); foreach(var n in e.clips) { var c=Resources.Load<AudioClip>("Sound/"+folder+"/"+n); if(c) clips.Add(c); else Debug.LogWarning("[SoundBoard] 找不到音檔 "+n); }
            if(clips.Count>0) b.sounds[e.name]=new Sound{entry=e,clips=clips.ToArray()};
        }
        for(int i=0;i<12;i++) b.pool.Add(b.Source());
        return b;
    }

    AudioSource Source() { var s=gameObject.AddComponent<AudioSource>(); s.playOnAwake=false; s.spatialBlend=0; s.dopplerLevel=0; s.ignoreListenerPause=through; return s; }
    bool through;
    AudioSource Free()
    {
        foreach(var s in pool) if(!s.isPlaying) return s;
        var extra=Source(); pool.Add(extra); return extra;
    }

    /// 發牌式輪播：一輪之內每個版本各出現一次，換輪時也不會接到同一個。
    int Deal(Sound s)
    {
        if(s.clips.Length==1) return 0;
        if(s.bag.Count==0) for(int i=0;i<s.clips.Length;i++) s.bag.Add(i);
        int k=dice.Next(s.bag.Count); if(s.bag[k]==s.last) k=(k+1)%s.bag.Count;
        int pick=s.bag[k]; if(pick==s.last) { s.bag.Clear(); return Deal(s); }
        s.bag.RemoveAt(k); s.last=pick; return pick;
    }
    float Spread() => (float)(dice.NextDouble()*2-1);

    /// volume 與 pitch 是這一次的倍率，pan 是左右（-1 到 1）。
    public void Play(string name,float volume=1,float pan=0,float pitch=1)
    {
        if(!sounds.TryGetValue(name,out var s)) { Missing++; Debug.LogWarning("[SoundBoard] 沒有這個音效 "+name); return; }
        if(Time.unscaledTime-s.when<s.entry.gap) return;
        s.when=Time.unscaledTime; s.playing.RemoveAll(p=>!p.isPlaying || Array.IndexOf(s.clips,p.clip)<0);     // 播完後被別的聲音借走的來源不算自己的，不然會把人家切斷
        AudioSource a; if(s.playing.Count>=s.entry.voices) { a=s.playing[0]; s.playing.RemoveAt(0); a.Stop(); } else a=Free();
        a.clip=s.clips[Deal(s)]; a.loop=false; a.panStereo=Mathf.Clamp(pan,-1,1); a.pitch=pitch*(1+s.entry.pitch*Spread());
        a.volume=Mathf.Clamp01(s.entry.volume*volume*Mathf.Pow(10,s.entry.gain*Spread()/20));
        a.outputAudioMixerGroup=Bus(Enum.TryParse<SoundBus>(s.entry.bus,out var bus)?bus:SoundBus.Effects); a.Play();
        s.playing.Add(a); Played++; LastClip=a.clip.name;
    }

    /// 持續的聲音，音量慢慢靠過去；level 0 就淡出停掉。pitch 可以每格改，例如滾動聲跟著速度與大小走。
    public void Bed(string name,float level,float pitch=1)
    {
        if(!sounds.TryGetValue(name,out var s)) { Missing++; return; }
        if(!beds.TryGetValue(name,out var a)) { beds[name]=a=Source(); a.clip=s.clips[0]; a.loop=true; a.volume=0; a.outputAudioMixerGroup=Bus(Enum.TryParse<SoundBus>(s.entry.bus,out var bus)?bus:SoundBus.Ambience); }
        goals[name]=s.entry.volume*level; a.pitch=Mathf.Clamp(pitch,.3f,2.5f); paces[name]=pitch!=1?3.2f:.5f; if(level>0 && !a.isPlaying) a.Play();
    }
    void Update()
    {
        if(AudioListener.pause && !through) return;     // 暫停時音量也停在原地，回來才接著淡
        foreach(var (n,a) in beds) { a.volume=Mathf.MoveTowards(a.volume,goals[n],Time.unscaledDeltaTime*paces[n]); if(a.volume<=0 && goals[n]<=0 && a.isPlaying) a.Stop(); }
    }
    /// 測試用：每個名稱有幾個版本。
    public IEnumerable<(string name,int clips)> Listing() { foreach(var (n,s) in sounds) yield return (n,s.clips.Length); }
}
