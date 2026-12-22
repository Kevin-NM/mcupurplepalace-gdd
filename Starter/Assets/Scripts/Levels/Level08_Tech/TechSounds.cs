using UnityEngine;

namespace MingChuan.Level08_Tech
{
/// 這一關的聲音出口。音檔走共用的 SoundBoard；校園的 AudioListener 不在這裡，所以方位只用左右與遠近的音量表現。
internal sealed class TechSounds : MonoBehaviour
{
    internal SoundBoard board;
    Transform ear;
    float beam, tight, rope, spark, foot, engine;

    internal void Build(Transform listener) { ear=listener; board=SoundBoard.Open(transform,"Tech"); }
    internal void Play(string name,float volume=1) => board.Play(name,volume);
    internal void At(Vector3 world,string name,float volume=1,float pitch=1)
    {
        Vector3 d=ear.InverseTransformPoint(world);
        board.Play(name,volume*1.15f/(1+d.sqrMagnitude*.012f),Mathf.Clamp(d.x/Mathf.Max(1,d.magnitude),-.85f,.85f),pitch);
    }

    /// 磁束的張力用聽的也分得出來：低的時候是一口低沉的鐘，越緊唱得越高、越亮，過了安全範圍開始有繩索吱嘎聲，快斷時接點劈啪響。
    internal void Drone(float on,float tension,float strain,float drag,float push,float dt)
    {
        float k=1-Mathf.Exp(-9*dt), danger=Mathf.Clamp01(Mathf.Max((tension-.55f)/.3f,strain*1.3f));
        beam=Mathf.Lerp(beam,on*(.45f+.55f*tension),k);
        tight=Mathf.Lerp(tight,tension,k);
        rope=Mathf.Lerp(rope,on>.9f?danger:0,k);
        spark=Mathf.Lerp(spark,on>.9f?Mathf.Clamp01(strain*1.5f-.1f):0,k);
        foot=Mathf.Lerp(foot,Mathf.Clamp01(drag),k);
        engine=Mathf.Lerp(engine,push,k);
        Bed("beam",beam,Mathf.Pow(2,(-2+11*tight)/12));
        Bed("beam_strain",rope*.9f,.88f+.35f*Mathf.Max(rope,strain));
        Bed("beam_crackle",spark,.95f+.3f*strain);
        Bed("skid",foot*.9f,.85f+.3f*foot);
        Bed("motor",engine*.9f,.8f+.55f*engine);
    }
    /// 音高剛好是 1 時 SoundBoard 會改用慢速淡入，這裡避開。
    void Bed(string name,float level,float pitch) => board.Bed(name,level<.02f?0:level,Mathf.Abs(pitch-1)<.002f?1.002f:pitch);
}
}
