using UnityEngine;

namespace MingChuan.Level11_Teaching
{
/// 考場的聲音，全部由共用的 SoundBoard 播放（Sound/Exam，配方在 tools/sound/exam/make.py）。
/// 主角是時鐘、冷氣、紙筆和窗外：午後是蟬，下雨是雨聲，入夜換成蟲。異常只有很輕的線索，不靠聲音也找得到。
internal sealed class ExamSounds : MonoBehaviour
{
    SoundBoard board;
    float scratch=.6f, page=4, seat=8, clue, thunder=6; // 錯開，進場第一格才不會同時響
    internal SoundBoard Board => board;
    internal bool quietSky; // 停電那節的雷跟著閃電走

    internal void Build() => board=SoundBoard.Open(transform,"Exam");
    internal void Play(string name,float volume=1,float pan=0,float pitch=1) => board.Play(name,volume,pan,pitch);

    internal void Beds(float room,bool won,ExamHall.Day day,float left,float sea,float dt)
    {
        bool dry=day.rain<=0; int h=day.hour;
        board.Bed("air",room*(won?.4f:1));
        board.Bed("cicada",dry && h<17 && sea<=0?(h<15?1:.7f):0);
        board.Bed("cricket",dry && h>=17 && sea<=0?(h>=19?1:.6f):0);
        board.Bed("rain",day.rain*(sea>0?0:1));
        board.Bed("under",sea);
        if(!dry && !quietSky && (thunder-=dt)<=0) { thunder=Random.Range(11f,19f); board.Play("thunder",Random.Range(.6f,1f),left); }
    }

    /// 同學寫考卷、翻頁、挪椅子；有異常時加一點對應的小聲音。
    internal void Class(ExamHall hall,ExamLoopGame game,float dt,bool won)
    {
        if(won) return;
        if((scratch-=dt)<=0)
        {
            scratch=Random.Range(.35f,1.1f); int i=Random.Range(0,hall.kids.Length); var kid=hall.kids[i];
            if(kid.gameObject.activeSelf && !kid.staring && !kid.asleep) { var (p,far)=game.Hear(kid.transform.localPosition+Vector3.up*.7f); board.Play("scratch",Mathf.Clamp(1.5f/(1+far*.25f),.15f,1),p); }
        }
        if((page-=dt)<=0) { page=Random.Range(5f,11f); var kid=hall.kids[Random.Range(0,hall.kids.Length)]; if(kid.gameObject.activeSelf) { var (p,far)=game.Hear(kid.transform.localPosition); board.Play("page",Mathf.Clamp(1.5f/(1+far*.25f),.15f,.8f),p); } }
        if((seat-=dt)<=0) { seat=Random.Range(9f,20f); var kid=hall.kids[Random.Range(0,hall.kids.Length)]; if(kid.gameObject.activeSelf) { var (p,far)=game.Hear(kid.transform.localPosition); board.Play("seat",Mathf.Clamp(1.2f/(1+far*.25f),.1f,.7f),p); } }
        if(hall.odd<0 || (clue-=dt)>0) return;
        string name=null; float every=2.4f;
        switch(hall.odd)
        {
            case ExamHall.Fan: name="flutter"; every=Random.Range(.4f,.9f); break;
            case ExamHall.Float: name="creak"; every=Random.Range(1.8f,3f); break;
            case ExamHall.Chalky: name=hall.writing?"chalk":null; every=.42f; break;
            case ExamHall.Tongue: name="lick"; every=2.8f; break;
            case ExamHall.BigCat: name="paw"; every=1.05f; break;
            case ExamHall.Ceiling: name="scratch"; every=.8f; break;
            case ExamHall.Guest: name="snicker"; every=Random.Range(4f,7f); break;
            case ExamHall.Nap: name="snore"; every=3.6f; break;
            case ExamHall.Sea: name="bubble"; every=Random.Range(1.4f,3.2f); break;
        }
        clue=every; if(name==null) return;
        var (pan,d)=game.Hear(hall.Focus(hall.odd)); board.Play(name,Mathf.Clamp(1.8f/(1+d*.2f),.2f,1),pan);
    }
}
}
