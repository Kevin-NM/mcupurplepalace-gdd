using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using R = UnityEngine.Random;

namespace MingChuan.Level17_FinalBoss
{
/// 三個階段的流程。每一輪都是「躲 → 找機會 → 盡情打」，只是找機會的方法越疊越多。
public sealed partial class FinalExamGame
{
    const float FaceNear=125;
    static readonly string[] Taunts={"「這題會考！」","「重點？整本都是重點。」","「你讀書了嗎？」","「報告今晚 23:59 截止。」","「我先點名。」","「這堂不調分。」"}, Ouch={"「等、等一下，題目有錯！」","「誰准你用紅筆的！」","「我要加權！」","「這不在範圍裡！」","「助教！助教！」"};
    int talk;
    void Taunt() => Speak(Taunts[talk++%Taunts.Length],2.6f);

    // ---------------- 演出：開場 ----------------
    IEnumerator Intro()
    {
        stage.Weather(0,.01f); stage.mistGoal=0; stage.lettersOn=0; stage.clock=16.6f; crew.Away(); beast.Calm(); beast.Damage(0); beast.rage=0; beast.place=ExamBeast.Home+V.down*15; beast.Snap(); arms.Clear(); duel.Clear(); duel.hero.Place(0,-3.5f); music?.Duck(.45f);
        // 小熊從校外跑進廣場
        bear.gameObject.SetActive(true); bearYaw=0; Shot(new V(5.6f,1.7f,-3.4f),new V(-1.5f,2.6f,8),46,0); for(float t=0;t<1.5f;t+=dt) { showRun=1; bear.transform.localRotation=Q.identity; bear.transform.localPosition=new V(0,0,Mathf.Lerp(-13,-3.5f,t/1.5f)); yield return null; }
        showRun=0; bear.transform.localPosition=new V(0,0,-3.5f); hud.Title("期中期末巨獸","銘傳大學正門　總決戰",2.6f); stage.Lightning(); sound.Play("step",1); shake=.5f; Shot(new V(2.6f,1.5f,-8.2f),new V(-1.2f,4.6f,10),50,2.2f); yield return .7f;
        sound.Play("step",1,.8f); shake=.6f; yield return .7f;
        // 一疊考卷從校門後面長出來
        sound.Play("inhale",.9f,.7f); sound.Play("rain",.9f); stage.Burst(stage.scraps,new V(0,1,16),60,4); beast.place=ExamBeast.Home; beast.mood=Mood.Sleepy; shake=.5f; yield return 1.2f;
        stage.Lightning(); sound.Play("roar",1); beast.mood=Mood.Angry; beast.RingBells(1.2f); shake=.9f; stage.Burst(stage.scraps,new V(0,9,14),50,3); Shot(new V(0,3.2f,-1),new V(0,9.8f,18),46,5); yield return 1.3f;
        beast.mood=Mood.Smug; beast.idle=2; Speak("「同學，期末了。你準備好了嗎？」",2.6f); yield return 2.3f; beast.idle=0;
        Shot(new V(3.4f,2.2f,-7.6f),new V(0,1.4f,-2),40,4); sound.Play("shine",.8f); swing=0; yield return .9f;
        hud.Title("拿紅筆，打回去！","",1.2f); yield return .5f;
    }

    // ---------------- 演出：熄燈 ----------------
    IEnumerator IntoDark()
    {
        control=false; whackable=false; beast.Calm(); beast.Damage(1); beast.mood=Mood.Shock; beast.place=ExamBeast.Home; duel.Clear(); arms.Clear(); music?.Duck(.25f); music?.Narrow(.5f); Shot(new V(0,4.5f,-4.5f),new V(0,8.6f,18),48,4); beast.LoseCap(); sound.Play("yelp",1,.8f); yield return .7f;
        hud.Quiet(); beast.mood=Mood.Angry; beast.idle=6; Speak("「哼！那我就等到 23:59！」",2.4f); stage.clock=23.983f; Shot(new V(3.0f,5.4f,2.6f),new V(9.6f,8.6f,14),40,5); for(int i=0;i<8;i++) { sound.Play("tick",.9f,1+i*.05f); yield return .15f; } sound.Play("bell",.9f,.7f); yield return .35f;
        // 燈一盞一盞熄掉
        stage.Weather(1,1.3f); Shot(new V(-3.5f,3.0f,-9.5f),new V(0,7.2f,16),54,3); sound.Play("turn",1); beast.idle=0; beast.mood=Mood.Strain; for(int i=0;i<4;i++) { sound.Play("slap",.8f,.7f); shake=.35f; yield return .28f; }
        stage.mistGoal=1; beast.veil=1; stage.Burst(stage.puff,new V(0,5,14),60,5); sound.Play("roar",.9f,.8f); yield return 1.0f; beast.mood=Mood.Smug; beast.place=ExamBeast.Home+V.down*3.5f; sound.Play("laugh",.8f,.8f); if(wet) Speak("「連龜山的天氣都在幫我起霧！」",2.4f); else Speak("「看不到題目了吧？」",2.2f); yield return 1.3f;
        foreach(var l in stage.lamps) { l.levelGoal=1; l.yaw=-l.side*20; } sound.Play("lampon",.9f); Shot(new V(4.5f,3.4f,-10.5f),new V(9.6f,2.4f,0),46,4); hud.Title("用探照燈把牠找出來","",1.6f); yield return 1.5f; foreach(var l in stage.lamps) l.levelGoal=0;
    }

    // ---------------- 演出：全校到齊 ----------------
    IEnumerator IntoDawn()
    {
        control=false; whackable=false; beast.Calm(); beast.Damage(2); beast.veil=0; beast.place=ExamBeast.Home; duel.Clear(); arms.Clear(); foreach(var l in stage.lamps) { l.levelGoal=0; l.broken=false; } music?.Duck(.2f); stage.mistGoal=.25f; stage.Weather(2,2.6f); Shot(new V(0,3.4f,-2),new V(0,8.4f,18),50,4); beast.mood=Mood.Shock; beast.LoseCap(); sound.Play("expose",.8f); yield return .7f;
        beast.rage=1; beast.mood=Mood.Strain; sound.Play("turn",1); for(int i=0;i<9;i++) { shake=.35f+i*.05f; beast.Struck(.35f); stage.Burst(stage.scraps,new V(0,6,14),12,3); stage.Burst(stage.embers,new V(0,6,14),10,3); yield return .17f; }
        beast.mood=Mood.Angry; beast.RingBells(1.5f); stage.Lightning(); sound.Play("roar",1.1f,.85f); shake=1; Speak("「那就全部重修！！」",2.4f); yield return 1.7f;
        // 小熊退了一步，背後傳來腳步聲
        duel.hero.Place(0,-3.5f); bear.transform.localPosition=HeroAt; bearYaw=0; bear.transform.localRotation=Q.identity; Shot(new V(1.7f,1.7f,-.2f),new V(-.4f,1.5f,-4),42,0); yield return .8f; music?.Duck(1); float march=crew.March(); hud.Title(crew.zones>=16?"全校到齊！":$"{crew.zones} 區的朋友來了！","你淨化過的地方，都記得你",2.6f); crew.cheer=1;
        Shot(new V(0,6.4f,-10.5f),new V(0,2.2f,6),58,0); showSpeed=2.4f; for(float t=0;t<march;t+=dt) { crew.cheer=Mathf.Max(crew.cheer,.3f); float k=t/march; showAt=new V(Mathf.Sin(k*6.28f)*4.5f,6.4f-1.6f*k,-10.5f+1.5f*k); showLook=new V(Mathf.Sin(k*6.28f+.6f)*5.5f,2.4f,7.5f); yield return null; }
        sound.Play("fanfare",.9f); crew.cheer=1.4f; beast.mood=Mood.Shock; Shot(new V(0,4.2f,-12.5f),new V(0,5.2f,10),56,4); Speak("「怎、怎麼來這麼多人！」",2.2f); yield return 1.7f;
    }
    void Greet(AllyCrew.Friend f) { if(f.zone!=null && mode==Mode.Show) hud.Friend(AllyCrew.Lines[(int)f.zone.Value-1],2.0f,OnScreen(beast.FacePoint).x>-hud.Half.x*.12f); }

    // ---------------- 共用：出招、對打、打本體 ----------------
    IEnumerator Attack((Move move,int count,float gap)[] set)
    {
        foreach(var (move,count,gap) in set)
        {
            beast.mood=move is Move.Rain or Move.Alarm?Mood.Laugh:Mood.Angry; beast.Perform(move,count); sound.Play(move==Move.Rain?"laugh":"inhale",.8f); if(move==Move.Rain) StartRain();
            float t=duel.Play(move,count)+gap; yield return Mathf.Max(.1f,t);
        }
        yield return When(()=>duel.Quiet); beast.mood=Mood.Smug;
    }
    void StartRain() { stage.Burst(stage.scraps,beast.At(0,11,-2),70,3); sound.Play("rain",.9f); }

    internal V OpenFace => beast.FacePoint+(guard==0?V.zero:new V(-guard*1.7f,.1f,0));
    /// 金球來回。need 是要打回去幾次才會命中臉。
    bool rallyWon;
    IEnumerator Rally(int need,float speed)
    {
        rallyWon=false; int miss=0; bool first=true;
        while(!rallyWon && miss<2)
        {
            beast.mood=Mood.Proud; beast.holdBall=1; beast.look=V.zero; ball=Ball.Held; sound.Play("shine",.8f); if(first && round==0 && act==0) Speak("「看，我的金色期末報告！」",1.8f); yield return first?1.0f:.75f; first=false;
            beast.mood=Mood.Angry; beast.Throw(); beast.holdBall=0; yield return .30f; Send(beast.HandPoint(1)+V.back*1.2f,1.20f/speed,1.6f); sound.At("toss",3,.9f,.8f); int left=need, turn=0; guard=0;
            while(true)
            {
                yield return When(()=>ball!=Ball.Coming); if(mode==Mode.Dead) yield break; if(grade==Grade.Miss) { miss++; guard=0; yield return .9f; break; }
                bool side=Thumbs.On && guard!=0, good=side?pick==-guard:AimOff(OpenFace)<FaceNear, hand=guard!=0 && !good && (side || AimOff(beast.HandPoint(guard>0?1:0))<150); bool smash=grade==Grade.Perfect;
                ballTo=good||hand&&smash?OpenFace+V.back*.2f:hand?beast.HandPoint(guard>0?1:0)+V.back:AimPoint(15); ballArc=1.2f; ballFrom=ballAt; yield return When(()=>ball==Ball.None);
                if(!good && !(hand && smash)) { guard=0; if(hand) { sound.Play("slap",1); beast.mood=Mood.Smug; hint=Thumbs.Say("牠用手擋住了，瞄準沒擋住的那一邊","牠用手擋住了，往另一邊揮"); hintAge=0; SwatBack(turn++,speed); continue; } beast.mood=Mood.Laugh; sound.Play("laugh",.8f); hint=Thumbs.Say("滑鼠把準星移到巨獸臉上，再揮筆","等金球飛近，再按「揮筆」"); hintAge=0; yield return 1.1f; break; }
                if(grade==Grade.Pass) { beast.mood=Mood.Smug; hint="揮得太早，等外圈縮到白圈再揮"; hintAge=0; SwatBack(turn++,speed); continue; }
                left-=smash?2:1; if(left<=0) { rallyWon=true; FaceHit(); break; }
                beast.mood=Mood.Strain; SwatBack(turn++,speed); hud.hud.Shout("又來了！",GateHud.Rose,.6f); if(need>=2 && left==1) guard=R.value<.5f?-1:1;
            }
        }
        guard=0; beast.holdBall=0; ball=Ball.None;
    }
    void SwatBack(int turn,float speed) { float s=turn%2==0?1:-1; beast.Swat(s); sound.Play("swat"); shake=Mathf.Max(shake,.25f); Send(ballTo+V.back*1.5f,Mathf.Max(.66f,(1.02f-.09f*turn)/speed),1.1f); }
    void FaceHit()
    {
        bool great=grade==Grade.Perfect; Damage(great?.16f:.11f); beast.Struck(1.5f); beast.Ink(great?2:3,R.Range(-1.4f,1.4f),R.Range(8.8f,10.6f),1.9f); if(act==0) beast.LoseCap(); V p=beast.FacePoint; stage.Burst(stage.sparks,p,70,1); stage.Burst(stage.stars,p,30,1); stage.Burst(stage.scraps,p,40,1.5f); freeze=great?.20f:.13f; slow=.5f+freeze; slowTo=.35f; shake=1; punch=.8f; sound.Play("facehit",1.1f); sound.Play("yelp",.9f,.8f); beast.RingBells(1.2f); hud.hud.Flash(new Color(1,.95f,.8f,.14f)); hud.hud.Shout(great?"正中臉上！":"命中！",GateHud.Gold,.9f);
    }

    /// 倒地或腳軟，露出弱點，盡情打。
    IEnumerator Open(bool heart,float seconds,float most)
    {
        duel.Clear(); atHeart=heart; beast.move=null; beast.idle=0; beast.mood=Mood.Dizzy; beast.veil=beast.ghost=0; if(heart) { beast.kneel=true; beast.open=1; beast.place=new V(0,0,14.8f); stage.mistGoal=.22f; sound.Play("expose",1); } else { beast.flat=true; beast.place=new V(0,0,19.8f); }
        yield return heart?.5f:.55f; shake=.95f; sound.Play("slam",1,.8f); stage.Burst(stage.dust,new V(0,.5f,11),40,4); stage.Burst(stage.scraps,new V(0,1.5f,11),50,3); Speak(Ouch[talk++%Ouch.Length],2.0f); whackLeft=most; whackable=true; combo=0; hud.hud.Shout(heart?"打牠的心！":"趁現在！",GateHud.Gold,.9f); hintAge=9;
        for(float t=seconds;t>0 && whackLeft>.0001f && hp>(act==2?.101f:0);) { t-=dt; if(t<1.1f) { beast.mood=Mood.Strain; } yield return null; }
        whackable=false; yield return .18f;
    }
    IEnumerator Rise(string line)
    {
        beast.flat=beast.kneel=false; beast.open=0; beast.place=ExamBeast.Home; beast.mood=Mood.Angry; sound.Play("roar",.9f,1.1f); beast.RingBells(.6f); V away=HeroAt-new V(0,0,18); away.y=0; away=away.normalized; if(HeroAt.z>-1) { shove=away*14; shoveAge=0; bear.Bounce(.5f); stage.Burst(stage.puff,HeroAt+V.up,14,1); } if(line!=null) Speak(line,2.2f); yield return 1.0f; beast.mood=Mood.Smug;
    }

    // ---------------- 第一階段：打回去 ----------------
    IEnumerator First()
    {
        yield return .5f;
        while(true)
        {
            var book=Duel.Book[0]; Taunt(); yield return Attack(book[round<book.Length?round:1+(round-1)%3]);
            if(round==0) { hint=Thumbs.Say("金色的球可以打回去！準星對著巨獸的臉","金色的球可以打回去！看準時機揮筆"); hintAge=-1.5f; } beast.idle=1; yield return .4f; beast.idle=0; yield return Rally(round==0?1:round==1?2:3,1+Mathf.Min(round,3)*.07f);
            if(rallyWon) { wins++; yield return .5f; yield return Open(false,5.6f,.235f); if(hp<=0) { Over(1); yield break; } yield return Rise(hp<.5f?"「你…你有在讀書？！」":null); }
            else { beast.mood=Mood.Laugh; beast.idle=1; Taunt(); yield return 1.0f; beast.idle=0; }
            round++;
        }
    }
    void Over(int next) { hud.hud.Shout(next==1?"第一階段突破！":"第二階段突破！",GateHud.Mint,1.4f); StartAct(next,true); }

    // ---------------- 第二階段：打燈 ----------------
    internal Searchlight manned; internal int lampCall=-1; internal bool seek, lit; internal float exposure, burn; float lampTurn, litTime, moveIn2, throwIn, stunLight; int spotIndex, lampNext; bool goldTurn;
    internal readonly List<Decoy> decoys=new(); internal sealed class Decoy { internal Transform t; internal V at; internal float lit, age, pop=-1; }
    static readonly float[] Hides={-13,-8,-3,3,8,13};
    bool NearLamp => lampCall>=0 && Vector2.Distance(new(duel.hero.x,duel.hero.z),new(stage.lamps[lampCall].transform.localPosition.x,stage.lamps[lampCall].transform.localPosition.z))<3.6f;
    void Leave() { if(manned!=null) { duel.hero.Place(manned.side*7.2f,-2.2f); duel.hero.vy=5; duel.hero.grounded=false; duel.hero.y=1; } manned=null; lampCall=-1; seek=false; lit=false; lampTurn=0; beast.ghost=0; foreach(var d in decoys) if(d.t) Destroy(d.t.gameObject); decoys.Clear(); beast.hidden=false; }

    IEnumerator Second()
    {
        lampNext=R.value<.5f?0:1; beast.place=ExamBeast.Home+V.down*2; yield return .4f;
        while(true)
        {
            var book=Duel.Book[1]; beast.veil=.72f; beast.place=new V(0,-1.5f,18.6f); if(round>0) Speak(round==1?"「這次我躲好了。」":"「熄燈！通通熄燈！」",2.2f); yield return Attack(book[round%book.Length]);
            // 去把燈打開
            lampCall=lampNext; lampNext=1-lampNext; stage.lamps[lampCall].levelGoal=.35f; sound.At("lampon",stage.lamps[lampCall].side*9,.7f,1.3f); float wait=0; float bother=4.5f;
            while(true)
            {
                wait+=dt; if(NearLamp && (kb?.eKey.wasPressedThisFrame==true || climb)) { climb=false; break; }
                if((bother-=dt)<0) { bother=5.5f; beast.Perform(Move.Toss,3); beast.mood=Mood.Laugh; duel.Play(Move.Toss,3); } yield return null;
            }
            Climb(); yield return When(()=>exposure>=1); hint="";
            // 照出來了
            seek=false; mode=Mode.Fight; ClearShots(); ball=Ball.None; hud.hud.Shout("抓到你了！",GateHud.Gold,1.0f); Damage(.10f); beast.Struck(1.2f); beast.mood=Mood.Shock; shake=.8f; freeze=.12f; slow=.6f; slowTo=.4f; sound.Play("burn",1); var lamp=manned; stage.Burst(stage.embers,beast.At(0,7,-4),60,4); Leave(); foreach(var l in stage.lamps) l.levelGoal=1; control=true; side.Run(Track()); yield return .35f;
            yield return Open(true,5.6f,.26f); side.Run(null); foreach(var l in stage.lamps) l.soften=1; if(hp<=0) { Over(2); yield break; } foreach(var l in stage.lamps) l.levelGoal=0; stage.mistGoal=1; yield return Rise(null); beast.veil=.72f; round++;
        }
    }
    IEnumerator Track() { while(true) { foreach(var l in stage.lamps) { l.soften=.35f; l.Aim(beast.HeartPoint+V.up*.4f,7,dt); } yield return null; } }
    void Climb()
    {
        manned=stage.lamps[lampCall]; lampCall=-1; duel.Clear(); beast.move=null; mode=Mode.Lamp; seek=true; beast.ghost=1; exposure=0; litTime=0; beast.veil=1; throwIn=round==0?4.2f:3.0f; moveIn2=2.6f; stunLight=0; goldTurn=round>0; manned.levelGoal=1; manned.yaw=0; manned.pitch=9; manned.yawV=manned.pitchV=0; stage.lamps[manned==stage.lamps[0]?1:0].levelGoal=0; sound.Play("lampon",1); sound.Step("arrive",1,4,.8f,manned.side*.6f);
        hud.Keys(Thumbs.Say("滑鼠（或 A / D）推動探照燈　左鍵 打回金球　R 重試這一階段　Esc 暫停","")); spotIndex=R.Range(0,2)*5; Hide(true); for(int i=0;i<Mathf.Min(round,2);i++) Fake(i);
        hint="找出紫霧裡的那雙眼睛，把光留在牠身上"; hintAge=-1.6f;
    }
    void Fake(int i)
    {
        int k; do k=R.Range(0,6); while(k==spotIndex || decoys.Exists(q=>Mathf.Abs(q.at.x-Hides[k])<1)); var d=new Decoy{t=stage.Copy("Decoy",transform),at=new V(Hides[k],R.Range(6.4f,8.4f),16.2f)}; foreach(var r in d.t.GetComponentsInChildren<Renderer>()) { var m=r.sharedMaterials; for(int j=0;j<m.Length;j++) { m[j]=stage.Own(m[j]); if(m[j].HasProperty("_Emit") && r.sharedMaterials[j]==stage.Paint("LibGlow")) m[j].SetFloat("_Emit",.9f); } r.sharedMaterials=m; } d.t.localScale=V.one*1.7f; decoys.Add(d);
    }
    /// 換一個地方躲。
    void Hide(bool start) { int k; do k=R.Range(0,6); while(k==spotIndex || Mathf.Abs(Hides[k]-Hides[spotIndex])<(start?0:8) || decoys.Exists(q=>Mathf.Abs(q.at.x-Hides[k])<3)&&R.value<.8f); spotIndex=k; beast.place=new V(Hides[k],R.Range(-4.2f,-1.2f),R.Range(17.6f,19.4f)); beast.mood=Mood.Smug; litTime=0; if(!start) { sound.At("step",beast.place.x,.9f); beast.RingBells(.35f); sound.At("alarm",beast.place.x,.28f,.8f); } moveIn2=R.Range(3.4f,4.8f); }

    void Seeking()
    {
        if(manned==null || dt<=0) return; float key=(kb!=null?(kb.dKey.isPressed||kb.rightArrowKey.isPressed?1:0)-(kb.aKey.isPressed||kb.leftArrowKey.isPressed?1:0):0), up=(kb!=null?(kb.wKey.isPressed||kb.upArrowKey.isPressed?1:0)-(kb.sKey.isPressed||kb.downArrowKey.isPressed?1:0):0);
        lampTurn=manned.Push(new Vector2(drag.x*.52f+key*250*dt,drag.y*.34f+up*130*dt),dt); float off=Mathf.Min(manned.Off(beast.FacePoint),manned.Off(beast.At(0,6,-3))); lit=off<Searchlight.Half*.92f*Thumbs.Pick(1,1.2f) && manned.level>.6f;
        float need=(round==0?3.0f:3.4f)/Shine; stunLight-=dt; if(lit) { exposure=Mathf.Min(1,exposure+dt/need); litTime+=dt; beast.mood=stunLight>0?Mood.Dizzy:Mood.Scared; burn-=dt; if(burn<0) { burn=.28f; sound.At("burn",beast.place.x,.45f,1+exposure*.5f); stage.Burst(stage.embers,beast.At(R.Range(-2f,2f),R.Range(5f,10f),-4),8,1); beast.Struck(.12f); } }
        else { exposure=Mathf.Max(0,exposure-dt*.05f); if(stunLight<=0 && beast.mood==Mood.Scared) beast.mood=Mood.Smug; }
        beast.idle=lit?5:0; moveIn2-=stunLight>0?0:dt;
        // 被照久了會嚇得換位置，沒被照到也會自己亂跑
        if(stunLight<=0 && (litTime>(round==0?1.35f:1.05f) || moveIn2<=0)) Hide(false);
        for(int i=0;i<decoys.Count;i++)
        {
            var d=decoys[i]; d.age+=dt; float sway=Mathf.Sin(d.age*1.3f+i*2); if(d.pop>=0) { d.pop+=dt; d.t.localRotation=Q.Euler(0,0,d.pop*500); d.t.localPosition=d.at+V.up*(6*d.pop-14*d.pop*d.pop); d.t.localScale=V.one*1.7f*Mathf.Clamp01(1.4f-d.pop); if(d.pop>1.2f) { Destroy(d.t.gameObject); decoys.RemoveAt(i--); } continue; }
            d.t.localPosition=d.at+new V(.6f*sway,.25f*Mathf.Sin(d.age*2.1f),0); d.t.localRotation=Q.Euler(0,0,4*sway); if(manned.Off(d.t.localPosition)<Searchlight.Half*.7f) { d.lit+=dt; if(d.lit>.32f) { d.pop=0; sound.At("giggle",d.at.x,1); sound.At("pop",d.at.x,.8f); stage.Burst(stage.scraps,d.at,24,1); hint="假的！真的那雙眼睛會眨眼、會跑"; hintAge=0; throwIn=Mathf.Min(throwIn,.7f); } } else d.lit=0;
        }
        // 牠會朝燈丟東西：紫的用光燒掉，金的打回去
        if((throwIn-=dt)>0 || ball!=Ball.None) return;
        if(goldTurn) { beast.Throw(); Send(beast.At(4,9,-5),1.75f,3.0f,true); sound.At("shine",beast.place.x,.9f); side.Run(LampBall()); }
        else { beast.Throw(); int n=round==0?1:2; for(int i=0;i<n;i++) Toss(beast.At(4-8*i,9,-5),()=>Chest,2.7f+.75f*i,true,.75f); sound.At("toss",beast.place.x,.9f,.8f); }
        goldTurn=round>0 && !goldTurn; throwIn=round==0?5.2f:4.6f;
    }
    /// 站在燈上也能打回金球，打中會讓牠暈在原地，還會亮一下告訴你牠在哪。
    IEnumerator LampBall()
    {
        yield return When(()=>ball!=Ball.Coming); if(grade==Grade.Miss || manned==null) yield break; ballFrom=ballAt; ballTo=beast.FacePoint; ballArc=2; yield return When(()=>ball==Ball.None); if(!seek) yield break;
        if(grade==Grade.Pass) { sound.Play("slap",.8f); yield break; } stunLight=grade==Grade.Perfect?3.6f:2.4f; litTime=0; beast.mood=Mood.Dizzy; beast.Struck(1); beast.RingBells(stunLight); sound.At("facehit",beast.place.x,.9f); stage.Burst(stage.sparks,beast.FacePoint,60,1); stage.Burst(stage.stars,beast.FacePoint,24,1); exposure=Mathf.Min(1,exposure+.10f); hud.hud.Shout("暈在那裡了！",GateHud.Gold,.9f);
    }

    // ---------------- 第三階段：全校齊射 ----------------
    internal bool command; internal int seals; internal readonly bool[] sealUp=new bool[7], taken=new bool[7]; bool foggy; float crewFold=1, window; Transform[] wax; Material waxMat; int volleys; internal int Taken { get { int n=0; foreach(var t in taken) if(t) n++; return n; } }

    IEnumerator Third()
    {
        beast.idle=6; yield return .5f; beast.idle=0; crew.cheer=.6f;
        while(true)
        {
            var book=Duel.Book[2]; yield return Attack(book[(round*2)%4]); yield return Command(5,false); yield return Open(false,4.8f,.20f); yield return Rise("「不可能！沒有人及格過！」");
            yield return Attack(book[(round*2+1)%4]); beast.idle=1; yield return .3f; beast.idle=0; yield return Rally(3,1.18f); if(rallyWon) { yield return .5f; yield return Rise(null); }
            if(hp>.101f) { yield return Attack(book[2]); yield return Command(7,true); yield return Open(false,5.0f,.24f); }
            if(hp<=.36f) { hud.hud.Shout("就是現在！",GateHud.Mint,1.2f); StartAct(3,true); yield break; }
            yield return Rise(null); round++;
        }
    }
    /// 封條亮起來：按住右鍵掃過去鎖定，放開就齊射。
    IEnumerator Command(int count,bool fog)
    {
        seals=count; foggy=fog; for(int i=0;i<7;i++) { sealUp[i]=i<count; taken[i]=false; } Wax(); crewFold=1; command=true; hud.Keys(Thumbs.Say("按住右鍵 掃過封條鎖定　放開右鍵 齊射　WASD 移動　空白鍵 跳　左鍵 揮筆　R 重試","")); stage.mistGoal=fog?.75f:.12f; beast.veil=fog?.9f:0; if(fog) { foreach(var l in stage.lamps) l.levelGoal=1; sound.Play("lampon",1); Speak("「躲進霧裡就沒事了吧！」",2.2f); } else Speak("「我有封條護體！」",2.2f);
        hint=Thumbs.On?fog?"手指在畫面上滑，燈會跟著走，照到的封條才鎖得住":"手指按住畫面，一次劃過封條，放開就齊射！":fog?"按住右鍵，燈會跟著準星走，照到的封條才鎖得住":"按住右鍵掃過封條，放開右鍵下令齊射！"; hintAge=-1.8f; crew.cheer=.5f; beast.mood=Mood.Smug; side.Run(Harass());
        yield return When(()=>{ for(int i=0;i<count;i++) if(sealUp[i]) return false; return true; });
        command=false; side.Run(null); paint=false; duel.Clear(); hud.Keys(Controls); beast.veil=0; stage.mistGoal=.12f; foreach(var l in stage.lamps) l.levelGoal=0; beast.move=null; beast.mood=Mood.Shock; beast.Struck(1.6f); beast.LoseCap(); stage.Burst(stage.scraps,beast.At(0,6,-4),110,4); stage.Burst(stage.sparks,beast.At(0,6,-4),80,4); freeze=.16f; slow=.8f; slowTo=.35f; shake=1; sound.Play("break",1.1f); sound.Play("facehit",1); hud.hud.Shout("封條全破！",GateHud.Gold,1.1f); crew.cheer=1; yield return .4f;
    }
    IEnumerator Harass()
    {
        // 觸控時右手忙著劃封條，只出左手跑開就躲得掉的招，間隔也長一點
        yield return Thumbs.Pick(1.6f,3.0f); var kinds=Thumbs.On?new[]{(Move.Toss,2),(Move.Stamp,1),(Move.Toss,3)}:new[]{(Move.Toss,3),(Move.Slam,1),(Move.Stamp,1),(Move.Roll,1),(Move.Alarm,1)}; int i=R.Range(0,5);
        while(true) { var (m,n)=kinds[i++%kinds.Length]; beast.mood=Mood.Angry; beast.Perform(m,n); sound.Play("inhale",.6f); yield return duel.Play(m,n); yield return When(()=>duel.Quiet); beast.mood=Mood.Smug; yield return (foggy?1.5f:1.2f)+Thumbs.Pick(0,1.3f); }
    }
    void Wax()
    {
        if(wax==null) { waxMat=stage.Show(0,new Color(1.25f,1.1f,1.25f,1),"LibSealWax",-2,3006); wax=new Transform[7]; var quad=stage.Square(1); for(int i=0;i<7;i++) wax[i]=stage.Card("Seal",quad,waxMat,transform).transform; }
        for(int i=0;i<7;i++) wax[i].gameObject.SetActive(sealUp[i]);
    }
    void Commanding()
    {
        crewFold=Mathf.Min(1,crewFold+dt/(crew.zones>=16?1.5f:crew.zones>=10?1.9f:2.3f)); V point=AimPoint(14.5f); if(foggy) foreach(var l in stage.lamps) l.Aim(point,paint?9:3,dt); int have=0;
        for(int i=0;i<seals;i++)
        {
            wax[i].gameObject.SetActive(sealUp[i]); if(!sealUp[i]) { hud.Lock(i,false); continue; } V p=beast.Seal(i); wax[i].localPosition=p+(view.transform.localPosition-p).normalized*.45f; wax[i].rotation=view.transform.rotation; wax[i].localScale=V.one*(1.75f+.12f*Mathf.Sin(clock*4+i));
            var s=OnScreen(p); bool bright=!foggy || Mathf.Min(stage.lamps[0].Off(p),stage.lamps[1].Off(p))<Searchlight.Half; wax[i].gameObject.SetActive(!foggy || bright || taken[i]);
            if(paint && crewFold>=1 && bright && !taken[i] && Vector2.Distance(s,aim)<LockOn) { taken[i]=true; sound.Step("lock",Taken,7); crew.cheer=Mathf.Max(crew.cheer,.25f); } if(!paint) taken[i]=false; if(taken[i]) have++; hud.Lock(i,bright||taken[i],s,taken[i]);
        }
    }
    /// 放開右鍵：每個鎖定的封條都會飛來一隊紙飛機，來的朋友越多，一隊越大。
    void Fire()
    {
        int n=Taken; if(n==0 || crewFold<1) { if(crewFold<1) { hint="大家正在摺下一批紙飛機"; hintAge=.8f; } return; } crewFold=0; volleys++; int per=Mathf.Clamp(4+crew.zones/4,4,8), order=0; sound.Play("volley",1); crew.cheer=1; hud.hud.Shout(n==seals?"全員齊射！":"齊射！",GateHud.Mint,.8f); swing=.2f;
        for(int i=0;i<seals;i++)
        {
            if(!taken[i] || !sealUp[i]) continue; taken[i]=false; int seal=i; for(int k=0;k<per;k++) { int from=order*3+k*5+volleys; bool last=k==per-1; V start=k%3==2?new V(R.Range(-9f,9f),R.Range(1f,5f),-15):crew.Muzzle(from); crew.Launch(crew.Owner(from),start,()=>beast.Seal(seal),order*.07f+k*.06f,.72f+.05f*(k%3),()=>Land(seal,last)); } order++;
        }
    }
    void Land(int seal,bool last)
    {
        if(mode==Mode.Dead || act!=2) return; V p=beast.Seal(seal); stage.Burst(stage.sparks,p,7,.3f); sound.At("pop",p.x,.5f,R.Range(.9f,1.4f)); beast.Struck(.16f); shake=Mathf.Max(shake,.16f); if(!last || !sealUp[seal]) return;
        sealUp[seal]=false; if(wax!=null) wax[seal].gameObject.SetActive(false); Damage(.045f); stage.Burst(stage.scraps,p,20,.6f); stage.Burst(stage.stars,p,10,.5f); stage.Burst(stage.puff,p,8,.5f); sound.At("break",p.x,.9f,1+.06f*seal); beast.Struck(.7f); freeze=Mathf.Max(freeze,.05f); shake=Mathf.Max(shake,.45f);
    }

    // ---------------- 提示 ----------------
    string Tip()
    {
        if(manned!=null) return ball==Ball.Coming?"金球來了！外圈縮到白圈時"+Thumbs.Say("按左鍵","按「揮筆」"):shots.Count>0?"用光照住紫紙球，把它燒掉":lit?"照到了！跟著牠，別讓光離開":Thumbs.Say("左右掃過霧裡，找那雙會眨的眼睛","手指左右滑動推燈，找那雙會眨的眼睛");
        if(whackable) return "衝過去，連按"+Thumbs.Say("左鍵","「揮筆」")+(atHeart?"打牠的心！":"批改牠！"); if(ball==Ball.Coming) return ballLeft<.62f?Thumbs.On && guard!=0?"看牠擋哪一邊，揮另一邊！":"外圈縮到白圈，揮！":Thumbs.Say("準星對著巨獸，準備揮筆","金球來了，準備揮筆"); if(ball==Ball.Held) return guard==0?Thumbs.Say("金球要來了，準星移到牠的臉上","金球要來了，看準時機揮筆"):Thumbs.Say("瞄準沒被手擋住的那一邊","往沒被手擋住的那一邊揮");
        if(command) return crewFold<1?"大家正在摺紙飛機，先躲開攻擊":paint?Taken>0?Thumbs.Say("放開右鍵，齊射！","放開手指，齊射！"):Thumbs.Say("準星掃過封條","手指劃過封條"):foggy?Thumbs.Say("按住右鍵打燈找封條，放開右鍵齊射","手指滑動打燈找封條，放開就齊射"):Thumbs.Say("按住右鍵掃過封條，放開右鍵齊射","手指劃過封條，放開就齊射"); if(lampCall>=0) return NearLamp?Thumbs.Say("按 E 爬上探照燈","按「上燈」爬上探照燈"):"跑去亮起來的那座探照燈";
        if(beast.move is Move m && round<2) return m switch { Move.Slam or Move.Twin=>"牠要捶地了，紙浪來時"+Thumbs.Say("按空白鍵跳過","按「跳」"), Move.Toss=>"紅圈是落點，離開紅圈", Move.Stamp=>"大印章會跟著你，圈圈鎖定後再跑開", Move.Roll=>"鉛筆滾過來，跳過去或站旁邊", Move.Line=>"死線掃過來了，跳！", Move.Rain=>"考卷雨，站到紅圈之間", _=>"鬧鐘響一聲跳一次" }; return "";
    }
}
}
