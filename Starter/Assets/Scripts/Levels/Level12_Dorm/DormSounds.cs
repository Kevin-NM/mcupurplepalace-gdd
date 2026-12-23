using System;
using System.Collections.Generic;
using UnityEngine;

namespace MingChuan.Level12_Dorm
{
/// 守夜的聲音：真實錄音剪輯，檔案在 Sound/Dorm，配方在 tools/sound/dorm/make.py，改完要跑 check.py。
/// AudioListener 留在校園，所以每個方向（窗、門、衣櫃、上舖）各有一個 2D 音源，
/// 依玩家頭部的角度設左右聲道；在背後的聲音加低通變悶，轉過去就變清楚。每個方向只用一種材質：
/// 門是皮鞋與金屬門把、窗是玻璃、衣櫃是衣架互撞、上舖是床板與紙屑，校貓是唯一有清楚音高的小鈴鐺。
internal sealed class DormSounds : MonoBehaviour
{
    [Serializable] sealed class Entry { public string name; public string[] clips; public float pitch, gain; }
    [Serializable] sealed class Sheet { public Entry[] sounds; }
    sealed class Take { internal Entry entry; internal AudioClip[] clips; internal int last=-1; }
    internal const int Spots=4;
    readonly Dictionary<string,Take> takes=new();
    readonly AudioSource[] spot=new AudioSource[Spots];
    readonly AudioLowPassFilter[] low=new AudioLowPassFilter[Spots];
    internal readonly float[] pan=new float[Spots], cutoff=new float[Spots], gain=new float[Spots];
    AudioSource crickets, fridge, heart;
    AudioLowPassFilter cricketLow, fridgeLow;
    SoundBoard board;
    internal float fear, quiet=1;
    /// 測試讀取用：每個方向最後播的檔名，還有找不到的名稱數。
    internal readonly string[] heard=new string[Spots];
    internal int Missing => missing+board.Missing;
    int missing;
    /// 測試用：每次從某個方向出聲就通知（方向、檔名、音量、音高）。
    internal static Action<int,string,float,float> Heard;

    AudioSource Child(string name,SoundBus bus,out AudioLowPassFilter filter)
    {
        var g=new GameObject(name); g.transform.SetParent(transform,false);
        var a=g.AddComponent<AudioSource>(); a.spatialBlend=0; a.playOnAwake=false; a.outputAudioMixerGroup=SoundBoard.Bus(bus);
        filter=g.AddComponent<AudioLowPassFilter>(); filter.cutoffFrequency=22000; filter.lowpassResonanceQ=1;
        return a;
    }

    internal void Build()
    {
        board=SoundBoard.Open(transform,"Dorm");
        foreach(var e in JsonUtility.FromJson<Sheet>(Resources.Load<TextAsset>("Sound/Dorm/sounds").text).sounds)
        {
            var clips=new AudioClip[e.clips.Length];
            for(int i=0;i<clips.Length;i++) clips[i]=Resources.Load<AudioClip>("Sound/Dorm/"+e.clips[i]);
            takes[e.name]=new Take{entry=e,clips=clips};
        }
        string[] names={"Window","Door","Closet","Bunk"};
        for(int i=0;i<Spots;i++) { spot[i]=Child(names[i],SoundBus.Effects,out low[i]); gain[i]=1; cutoff[i]=22000; }
        crickets=Child("Crickets",SoundBus.Ambience,out cricketLow); fridge=Child("Fridge",SoundBus.Ambience,out fridgeLow); heart=Child("Heart",SoundBus.Ambience,out _);
        crickets.clip=takes["crickets"].clips[0]; fridge.clip=takes["fridge"].clips[0]; heart.clip=takes["heart"].clips[0];
        crickets.loop=fridge.loop=heart.loop=true; crickets.volume=.8f; fridge.volume=.8f; heart.volume=0;
    }

    internal void Begin() { crickets.Play(); fridge.Play(); heart.Play(); }

    /// 從某個方向播一聲（0 窗、1 門、2 衣櫃、3 上舖）。同一個名稱有好幾個真實版本，不會連續重複；左右與悶不悶由 Aim 每格更新。
    internal void At(int i,string name,float volume=1,float pitch=1)
    {
        if(!takes.TryGetValue(name,out var t)) { missing++; Debug.LogWarning("[DormSounds] 沒有這個音效 "+name); return; }
        int k=UnityEngine.Random.Range(0,t.clips.Length); if(k==t.last) k=(k+1)%t.clips.Length; t.last=k;
        spot[i].pitch=pitch; heard[i]=t.clips[k].name;
        spot[i].PlayOneShot(t.clips[k],Mathf.Clamp01(volume)); Heard?.Invoke(i,name,volume,pitch);
    }
    internal void Play(string name,float volume=1,float pan=0,float pitch=1) => board.Play(name,volume,pan,pitch);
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
        var (p,c,g)=Ear(cricketRel); crickets.panStereo=p; cricketLow.cutoffFrequency=c; crickets.volume=.8f*g*(1-dawn);
        (p,c,g)=Ear(fridgeRel); fridge.panStereo=p; fridgeLow.cutoffFrequency=c; fridge.volume=.8f*g;
        heart.volume=Mathf.MoveTowards(heart.volume,.75f*fear*(1-dawn),dt*1.5f);
        heart.pitch=Mathf.Lerp(.9f,1.25f,fear);
    }

}
}
