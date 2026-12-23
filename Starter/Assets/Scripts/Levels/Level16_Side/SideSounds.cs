using UnityEngine;

namespace MingChuan.Level16_Side
{
/// 側門的聲音出口，音檔走共用的 SoundBoard。壓扁是整條街往下收、啪一聲闔上，撐開是一張張紙往上彈；連續翻頁時音階一路往上。
internal sealed class SideSounds : MonoBehaviour
{
    internal SoundBoard board; internal string last=""; internal int plays;
    internal void Build() => board=SoundBoard.Open(transform,"Side");
    internal void Play(string name,float volume=1,float pan=0,float pitch=1) { plays++; last=name; board.Play(name,volume,pan,pitch); }
    internal void Bed(string name,float level) => board.Bed(name,level,1.002f);
    internal void Turn(bool flat,int combo) => Play((flat?"flat_":"deep_")+Mathf.Clamp(combo,0,8));
}
}
