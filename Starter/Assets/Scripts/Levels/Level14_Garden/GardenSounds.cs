using UnityEngine;

namespace MingChuan.Level14_Garden
{
/// 明園的聲音出口，音檔走共用的 SoundBoard。四季各有自己的地面、換季聲和一條很輕的空氣聲，換季時交叉淡入淡出；水聲與紫霧的呼吸另外兩條。
internal sealed class GardenSounds : MonoBehaviour
{
    static readonly string[] air={"air_0","air_1","air_2","air_3"};
    internal SoundBoard board; internal int plays; internal string last=""; readonly float[] near=new float[4]; float water, fog;
    internal void Build() => board=SoundBoard.Open(transform,"Garden");
    internal void Play(string name,float volume=1,float pan=0,float pitch=1) { plays++; last=name; board.Play(name,volume,pan,pitch); }
    /// 季節 4 是四季同綻，四條一起輕輕響。
    internal void Mood(int season,float stream,float menace,float dt)
    {
        for(int i=0;i<4;i++) { near[i]=Mathf.MoveTowards(near[i],season==4?.5f:i==season?1:0,dt*.6f); board.Bed(air[i],near[i],1.002f); }
        water=Mathf.MoveTowards(water,stream,dt*.8f); board.Bed("stream",water,1.002f); fog=Mathf.MoveTowards(fog,menace,dt*.9f); board.Bed("fog",fog,1.002f);
    }
}
}
