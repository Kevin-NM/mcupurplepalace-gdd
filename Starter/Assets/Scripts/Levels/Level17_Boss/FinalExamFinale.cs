using System;
using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using R = UnityEngine.Random;

namespace MingChuan.Level17_FinalBoss
{
/// 最後一擊與結局。全校的紙飛機摺成一架，玩家自己開過去、自己揮最後一筆。
public sealed partial class FinalExamGame
{
    // ---------------- 飛在空中的紙球（丟向燈、丟向大飛機） ----------------
    internal sealed class Lob { internal Transform t; internal V from, at; internal Func<V> to; internal float time, life, burn, need; internal bool lamp, dead; internal Vector2 slot; internal float arrive; internal bool passed; }
    internal readonly List<Lob> shots=new(); readonly Stack<Transform> spare=new(); Material lobMat;
    void BuildShots() { lobMat=stage.Own(stage.Paint("LibPlain")); lobMat.SetFloat("_Emit",.75f); }
    Transform Orb() { if(spare.Count>0) { var o=spare.Pop(); o.gameObject.SetActive(true); return o; } var t=stage.Copy("PaperBall",transform); t.GetComponentInChildren<Renderer>().sharedMaterial=lobMat; stage.Card("Shine",stage.Square(2.1f),stage.Show(11,new Color(.95f,.25f,1.3f,.55f)),t); return t; }
    void Toss(V from,Func<V> to,float life,bool lamp,float need) => shots.Add(new Lob{t=Orb(),from=from,at=from,to=to,life=life,lamp=lamp,need=need});
    void ClearShots() { foreach(var s in shots) { s.t.gameObject.SetActive(false); spare.Push(s.t); } shots.Clear(); }
    void Shots()
    {
        if(dt<=0) return;
        for(int i=0;i<shots.Count;i++)
        {
            var s=shots[i]; s.time+=dt; float k=Mathf.Clamp01(s.time/s.life); s.at=V.Lerp(s.from,s.to(),k)+V.up*(s.lamp?5.5f:2.5f)*4*k*(1-k)*.5f; s.t.localPosition=s.at; s.t.localRotation=Q.Euler(s.time*300,s.time*190,0); float size=(s.lamp?1.7f:2.3f)*Mathf.Clamp01(.35f+s.time*2)*(1-.75f*s.burn/Mathf.Max(.01f,s.need)); s.t.localScale=V.one*size;
            if(s.lamp)
            {
                if(manned!=null && manned.Off(s.at)<Searchlight.Half*.95f && manned.level>.6f) { s.burn+=dt; if(R.value<dt*30) stage.Burst(stage.sparks,s.at,3,.4f); }
                if(s.burn>=s.need) { sound.At("burn",s.at.x,.9f,1.3f); stage.Burst(stage.embers,s.at,34,.6f); stage.Burst(stage.scraps,s.at,8,.4f); s.dead=true; }
                else if(k>=1) { s.dead=true; stage.Burst(stage.puff,s.at,14,.6f); if(manned!=null) { manned.flicker=1; Hurt("紫紙球可以用探照燈的光燒掉"); } }
            }
            else if(rideT>s.arrive+.12f) s.dead=true;
            if(s.dead) { s.t.gameObject.SetActive(false); spare.Push(s.t); shots.RemoveAt(i--); }
        }
    }

    // ---------------- 演出：摺成一架 ----------------
    Transform big; internal bool riding; internal float rideT, rideSpeed; internal Vector2 ride; Vector2 rideV; V rideAt; Q rideTurn=Q.identity; float bank; internal int loops; bool struck; internal int nextWave;
    IEnumerator IntoFlight()
    {
        control=false; whackable=command=false; duel.Clear(); arms.Clear(); ClearShots(); foreach(var l in stage.lamps) l.levelGoal=0; beast.Calm(); beast.Damage(2); beast.rage=1; beast.veil=0; stage.mistGoal=0; stage.Weather(2,1); crew.Assemble(); music?.Duck(.25f); hud.Quiet();
        beast.mood=Mood.Strain; Shot(new V(0,3.2f,-3),new V(0,8.8f,18),52,4); sound.Play("turn",1); Speak("「最後一題——佔一百分！」",2.4f); for(int i=0;i<8;i++) { beast.grow=1+.03f*(i+1); shake=.4f+.05f*i; stage.Burst(stage.scraps,new V(0,3,13),12,4); stage.Burst(stage.embers,new V(0,7,13),10,4); yield return .17f; } beast.mood=Mood.Angry; beast.open=1; sound.Play("roar",1.1f,.75f); stage.Lightning(); yield return 1.0f;
        // 所有紙飛機飛到小熊身邊，摺成一架金色大飛機
        duel.hero.Place(0,-6); bear.transform.localPosition=new V(0,0,-6); bearYaw=0; bear.transform.localRotation=Q.identity; crew.cheer=1.2f; Shot(new V(5.4f,3.4f,-14.5f),new V(0,2.4f,-4),50,5); sound.Play("volley",1); music?.Duck(1); hud.Title("全校的紙飛機，摺成一架！","最後一題，你來交卷",2.8f);
        V at=new(0,2.2f,-4); for(int i=0;i<64;i++) { int k=i; V from=i%3==2?new V(R.Range(-14f,14f),R.Range(4f,10f),-20):crew.Muzzle(i); crew.Launch(crew.Owner(i),from,()=>at,i*.018f,.85f,()=>{ if(k%6==0) { stage.Burst(stage.sparks,at,8,1); sound.Step("lock",1+k/6,7,.7f); } }); } yield return 1.75f;
        big.gameObject.SetActive(true); big.localPosition=at; big.localRotation=Q.identity; big.localScale=V.one; hud.hud.Flash(new Color(1,.92f,.65f,.38f)); sound.Play("fanfare",1); stage.Burst(stage.stars,at,40,2); stage.Burst(stage.sparks,at,60,2); shake=.6f;
        for(float t=0;t<.5f;t+=dt) { float k=t/.5f; bear.transform.localPosition=V.Lerp(new V(0,0,-6),at+new V(0,.35f,-1.2f),k)+V.up*3*k*(1-k); yield return null; } bear.transform.localPosition=at+new V(0,.35f,-1.2f); yield return .55f;
    }

    // ---------------- 最後一擊：開飛機 ----------------
    static readonly V[] Way={new(0,2.2f,-4),new(8,5,-3),new(20,9,6),new(23,14,21),new(11,19,37),new(-10,19.5f,37),new(-23,16,21),new(-20,12,2),new(-9,10,-14),new(1,9.5f,-24),new(0,8.4f,-14),new(0,7.2f,-2),new(0,6.6f,9)};
    /// 每一波紙球從哪裡經過，空出來的位置永遠飛得過去。
    internal static readonly (float at,Vector2[] slots)[] Waves={(2.3f,new Vector2[]{new(0,0)}),(3.3f,new Vector2[]{new(-2.6f,0),new(0,0)}),(4.3f,new Vector2[]{new(2.6f,.6f),new(0,-.6f)}),(5.2f,new Vector2[]{new(-2.6f,1.2f),new(0,1.2f),new(2.6f,1.2f)}),(6.2f,new Vector2[]{new(-2.7f,0),new(2.7f,0)}),(7.2f,new Vector2[]{new(-2.6f,-1.4f),new(0,-1.4f),new(2.6f,-1.4f)}),(8.3f,new Vector2[]{new(0,0),new(2.6f,.8f)}),(9.2f,new Vector2[]{new(-2.6f,.8f),new(0,-.2f)})};
    V Path(float t)
    {
        t=Mathf.Clamp(t,0,Way.Length-1.001f); int i=(int)t; float u=t-i; V P(int k) => k>=Way.Length-1?beast.HeartPoint+V.back*2.2f:Way[Mathf.Max(0,k)]; V a=P(i-1), b=P(i), c=P(i+1), d=P(Mathf.Min(i+2,Way.Length-1));
        return .5f*(2*b+(c-a)*u+(2*a-5*b+4*c-d)*u*u+(3*b-a-3*c+d)*u*u*u);
    }
    Q Facing(float t) { V d=Path(t+.12f)-Path(t-.05f); return d.sqrMagnitude<.001f?Q.identity:Q.LookRotation(d); }
    const float Dive=9.9f, Strike=11.9f; internal float StrikeLeft => rideT<Dive?9:(Strike-rideT)/Mathf.Max(.05f,rideSpeed);

    IEnumerator Flight()
    {
        big.gameObject.SetActive(true); big.localScale=V.one; beast.grow=1.25f; beast.open=1; beast.mood=Mood.Scared; beast.rage=1; beast.idle=0; rideT=0; ride=rideV=Vector2.zero; loops=0; nextWave=0; struck=false; riding=true; mode=Mode.Ride; control=false; bank=0; rideAt=Path(0); rideTurn=Q.identity; crew.Dismiss(); crew.escort=()=>rideAt; crew.facing=()=>rideTurn; crew.cheer=1; hud.Keys(Thumbs.Say("WASD 閃避　左鍵 最後一擊　R 重飛　Esc 暫停","")); hud.AimOn(false); Riding(); RideEye(out var p,out var l,out float f); if(eyeAt.z>0||Mathf.Abs(eyeAt.x)>12) { eyeAt=p; eyeLook=l; } yield return .9f; Speak("「不要過來！你不要過來！」",2.2f);
        yield return When(()=>rideT>5); Speak("「我、我給你加分！加五分！」",2.4f); yield return When(()=>rideT>Dive); music?.Duck(.55f); hint="最後一題！圈圈縮到剛好，按"+Thumbs.Say("左鍵！","「揮筆」！"); hintAge=-2; Speak("「不——要——收——卷——！」",2.2f); yield return When(()=>struck); yield return End();
    }
    string RideTip() => rideT>Dive?Thumbs.Say("等外圈縮到白圈，按左鍵揮出最後一筆！","等外圈縮到白圈，按「揮筆」！"):Thumbs.Say("WASD ","左手")+"閃開紫紙球，飛向牠的心！";

    void Riding()
    {
        if(dt>0)
        {
            float goal=rideT<Dive?Thumbs.Pick(.92f,.82f):Mathf.Lerp(1.05f,.62f,Mathf.InverseLerp(Dive,Strike,rideT)); rideSpeed=rideSpeed<=0?goal:Mathf.Lerp(rideSpeed,goal,1-Mathf.Exp(-3*dt)); if(!struck) rideT+=rideSpeed*dt;
            Vector2 want=mode==Mode.Ride && rideT<Dive+.6f?(Thumbs.On?moveIn:moveIn.normalized)*8.2f:-ride*3; rideV=Vector2.MoveTowards(rideV,want,dt*44); ride+=rideV*dt; ride=new(Mathf.Clamp(ride.x,-3.9f,3.9f),Mathf.Clamp(ride.y,-2.7f,2.7f));
        }
        rideTurn=Facing(rideT); rideAt=Path(rideT)+rideTurn*new V(ride.x,ride.y,0); bank=Mathf.Lerp(bank,-rideV.x*4.4f,1-Mathf.Exp(-9*Mathf.Max(dt,0))); var q=rideTurn*Q.Euler(-rideV.y*2.2f,0,bank); big.localPosition=rideAt; big.localRotation=q;
        bear.transform.localPosition=rideAt+q*new V(0,.33f,-1.25f); bear.transform.localRotation=q; bear.surf=1; bear.bank=-bank; if(dt>0) bear.Pose(0,true,0,dt); if(dt<=0) return;
        if(R.value<dt*40) stage.Burst(stage.sparks,rideAt+q*new V(R.Range(-2f,2f),0,-3),2,.3f);
        // 下一波紙球：從巨獸手裡丟出來，剛好和飛機同時到
        while(nextWave<Waves.Length && rideT>Waves[nextWave].at-1.55f)
        {
            var (at,slots)=Waves[nextWave++]; beast.Swat(nextWave%2==0?1:-1); sound.Play("toss",.9f,.8f); var turn=Facing(at); V mid=Path(at); foreach(var s in slots) { V to=mid+turn*new V(s.x,s.y,0); shots.Add(new Lob{t=Orb(),from=beast.HandPoint(nextWave%2),to=()=>to,life=(at-rideT)/.92f*.86f,slot=s,arrive=at}); }
        }
        foreach(var s in shots) if(!s.lamp && !s.passed && rideT>=s.arrive) { s.passed=true; if(Vector2.Distance(ride,s.slot)<Thumbs.Pick(1.62f,1.4f)) { stage.Burst(stage.puff,rideAt,14,1); Hurt("看紫紙球停在哪，往空的地方飛"); if(mode==Mode.Dead) return; } else sound.At("whiff",s.slot.x*3,.5f,.7f); }
        if(rideT<Dive || struck) return; float left=StrikeLeft; arms.Cue(beast.HeartPoint+V.back*.6f,view,left,Duel.Judge(left));
        if(left<-Duel.Late*Duel.wide) Repelled();
    }
    void Repelled()
    {
        arms.cue.gameObject.SetActive(false); loops++; beast.Swat(1); Hurt("晚了一點！再繞一圈，圈圈縮到剛好再揮"); if(mode==Mode.Dead) return; sound.Play("swat",1,.9f); shake=1; rideT=8.0f; nextWave=Waves.Length-1; rideAt=Path(rideT); music?.Duck(1); Speak("「哈！補考還有機會……才怪！」",2.2f); eyeAt=Path(7.4f)+V.up*3;
    }
    void RideEye(out V p,out V look,out float fov)
    {
        float end=Mathf.InverseLerp(Dive,Strike,rideT); V c=Path(rideT); var q=rideTurn; V back=q*V.forward; back.y*=.5f; back.Normalize(); p=Vector3.Lerp(c,rideAt,.55f)-back*Mathf.Lerp(9.6f,7.4f,end)+V.up*Mathf.Lerp(3.5f,2.7f,end); look=V.Lerp(V.Lerp(c,rideAt,.4f)+back*9,beast.At(0,6.4f,-2),Mathf.Lerp(.24f,.80f,end)); fov=Mathf.Lerp(62,50,end);
    }

    // ---------------- 結局 ----------------
    void FinalBlow(Grade g)
    {
        grade=g; struck=true; arms.cue.gameObject.SetActive(false); mode=Mode.End; ClearShots(); swing=.3f; bear.surf=0; hp=0; freeze=.42f; slow=2.2f; slowTo=.30f; shake=1.1f; punch=1; sound.Hush(); sound.Play("facehit",1.2f,.8f); sound.Play("batgreat"); hud.hud.Flash(new Color(1,.97f,.86f,.55f)); hud.hud.Shout(g==Grade.Perfect?"100 分！！":"交卷！！",GateHud.Gold,1.4f); beast.Struck(2.2f); beast.mood=Mood.Shock; V p=beast.HeartPoint; stage.Burst(stage.sparks,p,160,1.5f); stage.Burst(stage.stars,p,60,1.5f); stage.Burst(stage.scraps,p,90,2);
    }
    bool ended; internal int cheers;
    IEnumerator End()
    {
        if(ended) yield break; ended=true; skippable=false; hintAge=9; hud.Top(true); hud.Skip(Seen(4)); hud.Show(false); music?.Duck(.12f); showAt=eyeAt; showLook=eyeLook; showFov=eyeFov;
        // 穿過去：飛機從背後飛出，巨獸定格
        Shot(new V(-7.5f,4.6f,-5.5f),new V(0,7.0f,16),50,3.2f); for(float t=0;t<.6f;t+=dt) { rideAt+=V.forward*dt*34; big.localPosition=rideAt; big.localScale=V.one*Mathf.Clamp01(1.3f-t*1.6f); bear.transform.localPosition=rideAt+V.up*.3f; yield return null; } riding=false; big.gameObject.SetActive(false); crew.Dismiss();
        bear.transform.localPosition=new V(0,0,-1.5f); bear.transform.localRotation=Q.identity; duel.hero.Place(0,-1.5f); beast.mood=Mood.Shock; beast.open=1; stage.clock=24; sound.Play("tick",1); yield return .5f; sound.Play("tick",1); yield return .5f; Speak("「時間……到。」",1.8f); sound.Play("bell",1,.75f); beast.mood=Mood.Cry; yield return 1.3f;
        // 一整隻巨獸散成滿天的紙
        stage.Weather(3,3.4f); stage.mistGoal=0; beast.breakUp=1; beast.rage=0; sound.Play("break",1.1f,.7f); sound.Play("rain",1,.8f); hud.hud.Flash(new Color(1,.94f,.78f,.5f)); shake=.8f; V heart=new(0,6,15); for(int i=0;i<10;i++) { stage.Burst(stage.birds,heart+R.insideUnitSphere*3,26,3); stage.Burst(stage.scraps,heart+R.insideUnitSphere*3,22,3); if(i==3) Shot(new V(3.4f,2.4f,-9.5f),new V(-1.8f,6.2f,12),54,1.3f); yield return .16f; } yield return .9f; beast.gameObject.SetActive(false); foreach(var w in beast.paws) w.palm.gameObject.SetActive(false); beast.Arms(false); music?.Duck(1);
        // 校名一個字一個字亮起來，大鐘走到三點二十五分（校慶）
        stage.clock=27.4167f; Shot(new V(-7.6f,2.9f,4.6f),new V(-11.0f,3.5f,13.2f),48,2.0f); yield return .9f; for(int i=1;i<=4;i++) { stage.lettersOn=i; sound.Step("letter",i,4); stage.Burst(stage.stars,new V(-11.1f+(i-2.5f)*2.42f,3.4f,12.8f),12,.6f); yield return .42f; } stage.lettersOn=5; sound.Play("clear",1); crew.cheer=9; bear.cheering=true; yield return .8f;
        // 全校歡呼
        Shot(new V(0,4.6f,-13.5f),new V(0,4.4f,8),56,1.9f); for(int i=0;i<9;i++) { stage.Burst(stage.confetti,new V(R.Range(-11f,11f),R.Range(5f,9f),R.Range(2f,12f)),20,1.5f); if(i%3==0) sound.Step("arrive",1+i/3,4); yield return .22f; }
        // 剩下的，其實是一隻很小的小考
        beast.gameObject.SetActive(true); foreach(var w in beast.paws) w.palm.gameObject.SetActive(true); beast.Arms(true); beast.Calm(); beast.Damage(0); beast.rage=0; beast.grow=.088f; beast.place=new V(2.5f,0,3.0f); beast.Snap(); beast.mood=Mood.Cry; bear.cheering=false; beast.look=new V(0,1.4f,0); sound.Play("pop",1,1.6f); stage.Burst(stage.scraps,beast.place+V.up,16,.5f); Shot(new V(2.1f,1.45f,-4.4f),new V(.55f,1.0f,.9f),40,3); bearYaw=35; bear.transform.localRotation=Q.Euler(0,28,0); bear.transform.localPosition=new V(0,0,0);
        for(int i=0;i<3;i++) { V a=beast.place, b=a+new V(-.38f,0,-.62f); for(float t=0;t<.3f;t+=dt) { float k=t/.3f; beast.place=V.Lerp(a,b,k); beast.bob=.55f*4*k*(1-k)*.5f; yield return null; } beast.place=b; sound.Play("land",.6f,1.7f); }
        Speak("「其實……我只是小考。」",2.4f); beast.mood=Mood.Cry; yield return 1.5f; bear.point=1; sound.Play("inkpad",.7f,1.5f); yield return .35f; sound.Play("stamp",.8f,1.6f); beast.Ink(6,0,10.5f,2.6f); beast.mood=Mood.Shock; stage.Burst(stage.stars,beast.place+V.up*1.6f,14,.4f); yield return .6f; bear.point=0; beast.mood=Mood.Proud; Speak("「甲、甲上？！」",1.8f); yield return 1.1f;
        beast.idle=6; beast.mood=Mood.Laugh; bear.cheering=true; crew.cheer=9; cheers++; int clean=crew.zones+1; hud.Speak("",0); hud.Title("期末，全部結束！",clean>=17?"十七區全部淨化，全校放假！":$"正門淨化　已走過 {clean} / 17 區",4.6f); sound.Play("clear",1); sound.Play("fanfare",.8f); Shot(new V(.2f,3.1f,-10.2f),new V(.2f,3.6f,8),56,1.0f);
        for(int i=0;i<18;i++) { stage.Burst(stage.confetti,new V(R.Range(-12f,12f),R.Range(5f,10f),R.Range(0f,12f)),16,1.5f); yield return .2f; } Remember(4); hud.hud.dark=true; music?.Duck(.3f); yield return .85f; Finish(true);
    }
}
}
