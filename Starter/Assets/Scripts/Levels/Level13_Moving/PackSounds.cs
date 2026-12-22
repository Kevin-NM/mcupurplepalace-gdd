using UnityEngine;

namespace MingChuan.Level13_Moving
{
/// 搬家日的聲音出口，音檔走共用的 SoundBoard。每種材質落箱的聲音不同，放越多件音越高；封箱有合蓋、撕膠帶與蓋章。
internal sealed class PackSounds : MonoBehaviour
{
    internal SoundBoard board; internal int plays; internal float rolling; float roll;
    internal void Build() => board=SoundBoard.Open(transform,"Moving");
    internal void Play(string name,float volume=1,float pan=0,float pitch=1) { plays++; board.Play(name,volume,pan,pitch); }
    /// 家當落進箱子，依材質出聲。
    internal void Drop(Feel feel,float volume,float pan,float pitch) => Play("drop_"+feel.ToString().ToLowerInvariant(),volume,pan,pitch);
    /// 第 n 件（從 1 算）的音階，越裝越高。
    internal void Note(int n) => Play("note_"+Mathf.Clamp(n-1,0,7));
    void Update() { roll=Mathf.MoveTowards(roll,rolling,Time.deltaTime*4); board.Bed("rollers",roll,1.002f); }
}
}
