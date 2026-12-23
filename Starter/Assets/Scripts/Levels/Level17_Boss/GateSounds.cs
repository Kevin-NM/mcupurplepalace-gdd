using UnityEngine;

namespace MingChuan.Level17_FinalBoss
{
/// 決戰的聲音出口，音檔走共用的 SoundBoard。每一招的預備、出手、落地都有自己的材質，不看畫面也聽得出來是哪一招；
/// 預警聲的長度和舊版一樣，都在該躲的那一刻收尾。
internal sealed class GateSounds : MonoBehaviour
{
    internal SoundBoard board; float babble, lampLevel, windLevel;
    internal void Build() => board=SoundBoard.Open(transform,"Boss");
    internal void Play(string name,float volume=1,float pitch=1,float pan=0) => board.Play(name,volume,pan,pitch);
    /// 依左右位置出聲。
    internal void At(string name,float x,float volume=1,float pitch=1) => Play(name,volume,pitch,Mathf.Clamp(x/13f,-.85f,.85f));
    /// 有音階的聲音各是一個檔案，才會留在配樂的調裡。n 從 1 算。
    internal void Step(string name,int n,int most,float volume=1,float pan=0) => Play(name+"_"+((Mathf.Max(1,n)-1)%most+1),volume,1,pan);
    internal void Babble(float dt) { if((babble-=dt)>0) return; babble=Random.Range(.10f,.17f); Play("talk",1,Random.Range(.9f,1.15f)); }
    internal void Bed(float lamp,float turn,float gust,float dt)
    {
        lampLevel=Mathf.Lerp(lampLevel,lamp,1-Mathf.Exp(-8*dt)); windLevel=Mathf.Lerp(windLevel,gust,1-Mathf.Exp(-2*dt));
        board.Bed("lamp_hum",lampLevel<.02f?0:lampLevel,1.002f+Mathf.Min(.5f,turn*.010f)); board.Bed("wind",windLevel<.02f?0:windLevel,1.002f);
    }
    internal void Hush() { foreach(var a in board.GetComponents<AudioSource>()) a.Stop(); lampLevel=windLevel=0; }
}
}
