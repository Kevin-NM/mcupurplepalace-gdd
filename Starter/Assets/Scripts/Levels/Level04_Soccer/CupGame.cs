using System;
using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;

namespace MingChuan.Level04_Soccer
{
/// 04 中央足球場《曲球破防》：一場從下午踢到晚上的校園曲球盃。七場比賽，每場換位置、鏡頭與弧線的用法，最後對上章魚王。
/// 一場裡失誤用完只重來那一場；中途離開，同一次遊戲裡會從那一場接著踢。
public sealed partial class CupGame : MonoBehaviour, ILevel, IKeepsake, IThumbs
{
    internal enum Mode2 { Intro, Ready, Play, Over, Outro }
    [Kept] static int keptPart, keptTries, keptScore, keptPhase, keptBest, keptCorners, keptBananas, keptAgain; [Kept] static string moment; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() => keptPart=keptTries=keptScore=keptPhase=keptBest=keptCorners=keptBananas=keptAgain=0;
    Action<bool> done; internal CupSim sim; internal CupStage stage; internal CupHud hud; internal SoundBoard sound; PalaceMusic music; internal Mode2 mode; internal bool finished; internal static Func<CupPad> Driver; internal static int Seed;      // 測試用：操作與抽籤
    float owed, freeze, slow, sayLeft, clock, bendKey, pressX, thunder=3; string saying; bool pressing, held; Vector2 locked; CupPad pad; readonly HashSet<string> told=new(); int note; float lastStep;
    /// 觸控放寬：對手慢一點、倒數長一點、蓄力條跑慢一點、踢回去的時機與守門的站位寬一點。
    static float Calmer => Thumbs.Pick(1,.85f); static float Longer => Thumbs.Pick(1,1.5f); static float Draw => Thumbs.Pick(1,.8f); static float Grace => Thumbs.Pick(1,1.45f); static float Wide => Thumbs.Pick(1,1.2f);
    static readonly string[] Bodies={"瞄準、蓄力、放開。按住後往旁邊拉，球就會轉彎","企鵝擋在近門柱，把球從外面彎進球門","繞過去、等牠們跳、或踢火焰球撞飛","跑到圈圈裡接球，趁空中把球彎過防守","風會把球吹歪，看風向袋，用弧線抵回來","看清楚球往哪邊彎，圈圈縮到時按下去踢回去","躲紫球，把金球踢回去，趁牠頭暈射門"};
    static readonly Color Win=new(1,.72f,.16f), Bad=new(1,.42f,.36f);

    public void Begin(Action<bool> finish)
    {
        done=finish; sim=new CupSim{foe=Free.Times("foe")*Calmer,draw=Draw,grace=Grace,wide=Wide,gust=Free.Times("wind"),count=Free.Times(Free.Limit)*Longer,extra=Free.Num("hearts",0),calm=Free.Safe,practice=Drill.On}; if(Free.On) keptPart=Free.Num("from",0); sim.Begin((Part)keptPart,Dice(),keptTries,keptPhase); sim.frozen=true; sound=SoundBoard.Open(transform,"Soccer"); stage=gameObject.AddComponent<CupStage>(); stage.Build(sim); hud=new GameObject("Cup HUD",typeof(RectTransform)).AddComponent<CupHud>(); hud.transform.SetParent(transform,false); hud.Build(Thumbs.Say("滑鼠瞄準　按住左鍵蓄力、放開射門　往旁邊拉（或 A／D）是弧線　WASD 跑　空白鍵 反擊　Esc 暫停",""));
        music=FindFirstObjectByType<PalaceMusic>(); Cursor.lockState=CursorLockMode.Confined; Cursor.visible=false; sound.Bed("crowd",.35f); StartCoroutine(Intro());
    }
    int Dice() => Seed!=0?Seed+keptPart*97+keptTries*13:Environment.TickCount&0xffff;

    // ---------------------------------------------------------------- 開場與換場
    static IEnumerator Wait(float s) { for(float t=0;t<s;t+=Time.deltaTime) yield return null; }
    static bool Skip() { var k=Keyboard.current; var m=Mouse.current; return !LevelPause.Frozen && (k!=null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame) || m!=null && m.leftButton.wasPressedThisFrame); }
    IEnumerator Intro()
    {
        mode=Mode2.Intro; hud.Play(false); stage.hideAim=true; if(Drill.On) { stage.bearFree=false; stage.Hour(0); stage.king.Restore(); stage.Release(); stage.Cut(); yield return Wait(.3f); Go(); yield break; } if(sim.part==Part.Warm && moment==null)
        {
            // 從草坡上的觀眾看下去，掠過計分板，落到罰球點後面的小熊
            hud.Title("中央足球場","曲球盃：直的不算，請轉彎再射門",CupHud.Green,3.6f); bool skip=false; stage.Shot(new V(31,13,-26),new V(-2,1,6),44,99); stage.Cut(); for(float t=0;t<2.0f && !skip;t+=Time.deltaTime) { stage.Shot(new V(31-3.2f*t,13-1.2f*t,-26+7*t),new V(-1,2,8),44-t*2,30); skip=t>.4f && Skip(); yield return null; }
            if(!skip) { stage.Shot(new V(7,4.2f,5),new V(-3,6.5f,30),46,99); stage.Cut(); stage.cheer=1; sound.Play("cheer",.8f); for(float t=0;t<1.7f && !skip;t+=Time.deltaTime) { stage.Shot(new V(7-2.4f*t,4.2f,5-1.2f*t),new V(-3+1.6f*t,6.5f-.8f*t,30),46,30); skip=Skip(); yield return null; } }
        }
        yield return Ready();
    }
    IEnumerator Ready()
    {
        mode=Mode2.Ready; sim.frozen=true; int p=(int)sim.part; stage.hideAim=true; stage.bearFree=false; stage.Hour(p); stage.king.Restore(); bool kings=sim.part==Part.King; if(kings && sim.phase==0 && keptTries==0 && moment==null) { yield return Arrival(); } else { stage.Release(); stage.Cut(); } hud.Play(true); hud.Status(sim,keptScore,default); hud.Title($"第 {p+1} 場　{CupSim.Names[p]}",Bodies[p],CupHud.Tints[p],3.0f); sound.Play("whistle"); sound.Bed("rain",p==4?1:0); sound.Bed("wind",p==4?.8f:0); yield return Wait(.35f); Go();
    }
    static readonly string[] Fixed={"foe","gust","count","draw","grace","wide","calm","extra","practice","frozen","news"};
    void Go() { if(moment!=null && !Drill.On) { Freeze.Pour(moment,sim,Fixed); moment=null; sim.holding=false; sim.hold=0; } sim.frozen=false; sim.news.Clear(); mode=Mode2.Play; stage.hideAim=false; clock=0; bendKey=0; sayLeft=0; pressing=held=false; }
    /// 章魚王登場：燈一盞盞亮，球門後面升起一團紫霧。
    IEnumerator Arrival()
    {
        hud.Play(false); stage.Shot(new V(3.4f,1.6f,6.2f),new V(-.2f,2.1f,15.4f),44,99); stage.Cut(); sound.Play("rumble"); if(music) music.Duck(.5f); for(float t=0;t<.9f;t+=Time.deltaTime) { stage.kick=.5f; if(UnityEngine.Random.value<.6f) PaintedStage.Burst(stage.mist,stage.World(UnityEngine.Random.Range(-3f,3f),.4f,14.6f),2); yield return null; } PaintedStage.Burst(stage.mist,stage.World(0,1.6f,14.4f),44); stage.king.laugh=1.6f; sound.Play("king_laugh"); hud.Title("章魚王登場","「我有六隻手，你有幾隻腳？」",CupHud.Violet,2.0f); for(float t=0;t<2.0f;t+=Time.deltaTime) { stage.Shot(new V(3.4f-1.4f*t,1.6f+.3f*t,6.2f-1.4f*t),new V(-.2f,2.1f,15.4f),44,6); if(t>.4f && Skip()) break; yield return null; } if(music) music.Duck(1); stage.Release();
    }

    // ---------------------------------------------------------------- 規則那邊發生的事，變成畫面與聲音
    float Pan(float x) => Mathf.Clamp((x-stage.view.transform.localPosition.x)*.06f*(sim.part==Part.Save?-1:1),-.6f,.6f);
    void Stop(float s) => freeze=Mathf.Max(freeze,s);
    void Cheer(float a) { stage.cheer=Mathf.Max(stage.cheer,a); if(a>=.6f) sound.Play("cheer",Mathf.Min(1,a)); }
    /// 大字出來時，上面的標題先讓開，兩個不會疊在一起。
    void Shout(string text,Color color,float seconds) { hud.Title(null,null,default,0); hud.hud.Shout(text,color,seconds); }
    void News()
    {
        for(int i=0;i<sim.news.Count;i++)
        {
            var e=sim.news[i]; var at=stage.World(e.x,e.y,e.z); float pan=Pan(e.x); switch(e.what)
            {
                case CupNews.Serve: bendKey=0; pressing=held=false; sound.Play("place",.7f); break; case CupNews.Ready: sound.Play("ready"); break;
                case CupNews.Kick: stage.bear.Kick(); sound.Play(e.power>.75f?"kick":"kick_soft"); PaintedStage.Burst(stage.grass,at,7); stage.zoom=.4f; break; case CupNews.Fire: stage.bear.Kick(); sound.Play("kick_fire"); PaintedStage.Burst(stage.fire,at,22); PaintedStage.Burst(stage.grass,at,14); stage.kick=.45f; stage.zoom=1; Stop(.045f); break;
                case CupNews.Bounce: if(e.power>1.5f) sound.Play("bounce",Mathf.Clamp(e.power*.10f,.2f,1),pan); if(sim.part==Part.Storm) PaintedStage.Burst(stage.splash,at,8); break; case CupNews.Post: sound.Play("post",1,pan); PaintedStage.Burst(stage.sparks,at,16); stage.kick=.5f; Stop(.05f); Shout("門柱！",Bad,.8f); break;
                case CupNews.Block: sound.Play(e.id<sim.blocks.Length && sim.blocks[e.id].kind==BlockKind.Cone?"cone":"block",1,pan); PaintedStage.Burst(stage.dust,at,8); break; case CupNews.Topple: sound.Play("topple",1,pan); PaintedStage.Burst(stage.sparks,at,20); stage.kick=.5f; Stop(.05f); if(e.power>=3) Shout("全倒！",Win,.7f); Cheer(.6f); break;
                case CupNews.Break: broken++; sound.Play("shield",1,pan); PaintedStage.Burst(stage.sparks,at,30); PaintedStage.Burst(stage.stars,at,8); stage.kick=.45f; Stop(.06f); Cheer(.7f); if(sim.part==Part.Save) Shout("踢回去了！",Win,.9f); break; case CupNews.Clang: sound.Play("clang",1,pan); PaintedStage.Burst(stage.sparks,at,8); if(e.id>=0) Tell("鐵盾要用火焰球：蓄力條停在橘色時放開",3); break;
                case CupNews.Ring: sound.Play("ring",1,pan); PaintedStage.Burst(stage.sparks,at,24); break; case CupNews.Goal: Goal(e,at,pan); break;
                case CupNews.Miss: sound.Play("miss",1,pan); if(sim.part!=Part.Save && sim.part!=Part.King) stage.cheer=0; break; case CupNews.Heart: if(sim.part is Part.Rush or Part.Save or Part.King) hud.hud.Flash(new Color(1,.2f,.16f,.26f)); break;
                case CupNews.Pass: stage.passerKick=0; sound.Play("pass",1,pan); break; case CupNews.Slide: sound.Play("slide",.9f,Pan(-e.x)); break; case CupNews.Tackled: stage.bear.Hurt(); sound.Play("tackled",1,pan); stage.kick=.8f; PaintedStage.Burst(stage.grass,at,22); break; case CupNews.Receive: sound.Play("receive"); PaintedStage.Burst(stage.dust,at,6); slow=0; Once("volley","按住蓄力，往旁邊拉，繞過圍上來的企鵝！",2.4f); break; case CupNews.Lost: sound.Play("bounce",1,pan); Shout("沒接到",Bad,.7f); break;
                case CupNews.Shoot: sound.Play("kick",1,pan); PaintedStage.Burst(stage.grass,at,8); break; case CupNews.Fake: sound.Play("fake",1,pan); Once("fake","假動作！換另一隻踢",1.8f); break; case CupNews.Saved: sound.Play("saved"); stage.bear.Bounce(-.6f); PaintedStage.Burst(stage.dust,at,10); Shout("擋下！",Color.white,.7f); Once("save","圈圈縮到最小時按下去，就能踢回去",3); break; case CupNews.Counter: stage.bear.Kick(); sound.Play("counter"); PaintedStage.Burst(stage.sparks,at,20); stage.kick=.5f; Stop(.07f); Once("counter","瞄準對面的星盾，快！",1.8f); break; case CupNews.Conceded: sound.Play("net",1,pan); sound.Play("oh"); stage.bear.Hurt(); stage.Bulge(e.x,7); stage.kick=.6f; Shout("失分！",Bad,.8f); break;
                case CupNews.Throw: stage.king.Throw(new V(sim.kingX-1.2f,3.0f,12.8f),0); sound.Play("throw",1,pan); break; case CupNews.Spread: stage.king.Throw(new V(e.x,2.6f,12.8f),e.x<sim.kingX?2:3); break; case CupNews.Slam: sound.Play("slam_up",1,pan); Once("slam","紅色線道：觸手要拍下來了，讓開！",2.4f); break; case CupNews.SlamHit: sound.Play("slam",1,pan); stage.kick=1; for(int k=0;k<8;k++) PaintedStage.Burst(stage.grass,stage.World(e.x+UnityEngine.Random.Range(-.8f,.8f),.2f,-1+k*1.8f),6); break;
                case CupNews.Gold: stage.king.Throw(new V(sim.kingX+1.0f,3.2f,12.6f),1); sound.Play("gold",1,pan); Once("gold","金球！站穩，圈圈縮到時按下去踢回去",2.8f); break; case CupNews.Return: stage.bear.Kick(); sound.Play("counter"); PaintedStage.Burst(stage.sparks,at,22); stage.kick=.5f; Stop(.07f); StartCoroutine(Bonk()); break; case CupNews.Rally: stage.bear.Kick(); stage.king.Throw(new V(e.x,2.4f,12.6f),e.id%2); sound.Play("counter"); PaintedStage.Burst(stage.sparks,at,14); stage.kick=.5f; Stop(.05f); Cheer(.5f); break;
                case CupNews.Stun: Once("stun","牠頭暈了！快瞄準球門",2.4f); break; case CupNews.Wake: sound.Play("wake"); stage.king.laugh=.8f; break; case CupNews.Hit: stage.bear.Hurt(); sound.Play("hit"); stage.kick=.8f; PaintedStage.Burst(stage.mist,at,18); break; case CupNews.Whiff: sound.Play("whiff"); Shout("太早了",Color.white,.6f); break; case CupNews.KingHurt: stage.king.Hit(1.2f); keptPhase=sim.phase; if(sim.phase==3) StartCoroutine(Rage()); break; case CupNews.Phase: break;
                case CupNews.Finale: StartCoroutine(Last()); break; case CupNews.FinalKick: StartCoroutine(Outro()); break; case CupNews.Clear: StartCoroutine(Cleared()); break; case CupNews.Over: StartCoroutine(Over()); break; case CupNews.Jump: sound.Play("hop",.8f,pan); break;
            }
        }
        sim.news.Clear();
    }
    /// 踢回去的球先飛一下才打中腦門，聲音也才不會全擠在同一瞬間。
    IEnumerator Bonk() { yield return Wait(.16f); stage.king.Hit(1); sound.Play("bonk"); PaintedStage.Burst(stage.stars,stage.World(sim.kingX,2.6f,14),12); stage.kick=.8f; Shout("正中腦門！",Win,.9f); yield return Wait(.25f); Cheer(.9f); sound.Play("dizzy"); }
    void Goal(CupEvent e,V at,float pan)
    {
        int how=(int)e.power; bool corner=(how&1)!=0, banana=(how&2)!=0, ring=(how&4)!=0; sound.Play("net",1,pan); sound.Play(corner||banana?"goal_big":"goal"); note=Mathf.Min(note+1,7); stage.Bulge(e.x,sim.fire?16:11); PaintedStage.Burst(stage.stars,at,8); PaintedStage.Burst(stage.confetti,at+V.up*2,corner||banana?46:22); stage.kick=.6f; Stop(.07f); slow=corner?.55f:.30f; Cheer(corner||banana?1.4f:1); Shout(corner&&banana?"神仙球！":corner?"死角！":ring?"穿圈進球！":banana?"香蕉球！":"進球！",Win,1.1f); stage.bear.Bounce(.8f); if(sim.part==Part.King) stage.king.Hit(1.2f);
    }
    IEnumerator Rage() { yield return Wait(1.0f); Shout("抓狂了！",Bad,1.2f); sound.Play("rage"); stage.kick=.9f; stage.king.laugh=0; for(int i=0;i<6;i++) { PaintedStage.Burst(stage.mist,stage.World(UnityEngine.Random.Range(-3f,3f),1,14.4f),10); yield return Wait(.12f); } }
    void Tell(string text,float seconds) { sayLeft=seconds; saying=text; }
    void Once(string key,string text,float seconds) { if(told.Add(key)) Tell(text,seconds); }

    IEnumerator Cleared()
    {
        mode=Mode2.Ready; int p=(int)sim.part; keptScore+=sim.score; keptBest=Mathf.Max(keptBest,sim.bestStreak); keptCorners+=sim.corners; keptBananas+=sim.bananas; bool clean=sim.hearts==sim.most && keptTries==0; keptPart=p+1; keptTries=0; keptPhase=0; sim.score=sim.corners=sim.bananas=sim.streak=0; hud.hud.Say(""); stage.hideAim=true; stage.cheer=1.6f; stage.bearAt=stage.BearAt; stage.bear.cheering=true; sound.Play("clear"); Shout(clean?"完封！":"過關！",Win,1.2f); PaintedStage.Burst(stage.confetti,stage.World(stage.BearAt.x,4,stage.BearAt.z+2),60); yield return Wait(1.35f); hud.hud.dark=true; yield return Wait(.55f); stage.bear.cheering=false; hud.Play(false); sim.Begin((Part)keptPart,Dice()); hud.hud.dark=false; yield return Ready();
    }
    IEnumerator Over()
    {
        mode=Mode2.Over; Ease.Failed(); keptTries++; keptAgain++; stage.hideAim=true; if(music) music.Duck(.5f); sound.Play("over"); stage.cheer=0; string tip=sim.part switch{Part.Warm=>"錐塔擋在中間時，按住後往旁邊拉，球會繞過去。",Part.Corner=>"往球門外側拉，讓球從企鵝外面彎回來。",Part.Wall=>"蓄力條停在橘色時放開，火焰球能撞飛整排。",Part.Rush=>"草皮上有滑鏟的影子時，先停一步再跑。",Part.Storm=>"預測線只到一半，剩下要替風留一點位置。",Part.Save=>"先看球往哪邊彎，再跑到紅圈的位置。",_=>"金球出手就站穩，等圈圈縮到剛好再按。"}; yield return Wait(.5f); hud.Fail("差一點！",$"{tip}\n下一次多一顆心，對手也會慢一點。"); yield return Wait(.3f); while(!Again()) yield return null; Retry();
    }
    static bool Again() { var k=Keyboard.current; var m=Mouse.current; return !LevelPause.Frozen && (k!=null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.rKey.wasPressedThisFrame) || m!=null && m.leftButton.wasPressedThisFrame); }
    internal void Retry() { int from=sim.phase; sim.score=sim.corners=sim.bananas=0; sim.Begin((Part)keptPart,Dice(),keptTries,from); hud.Fail(null,null); if(music) music.Duck(1); stage.Release(); stage.Cut(); sound.Play("whistle"); Go(); }

    // ---------------------------------------------------------------- 最後一球
    IEnumerator Last() { sound.Play("hush"); if(music) music.Duck(.45f); Shout("最後一球！",Win,1.2f); stage.cheer=1.2f; yield return Wait(1.2f); Tell("按住不放，蓄滿它！往旁邊拉，繞過六隻手",6); }
    /// 球繞著大弧線，把擋在前面的六隻手套一隻隻打飛，連章魚王帶球門一起飛出去。
    IEnumerator Outro()
    {
        mode=Mode2.Outro; hud.Play(false); hud.hud.Say(""); stage.hideAim=true; sim.frozen=true; stage.king.scripted=true; stage.king.mood=CupKing.Mood.Guard; stage.ownBall=true; float side=sim.bow>=0?1:-1; V from=new(sim.spotX,.4f,sim.spotZ), to=new(0,1.7f,15.4f); V Path(float k) { var p=V.Lerp(from,to,k); p.x+=side*4.6f*4*k*(1-k); p.y+=2.0f*4*k*(1-k)*.7f; return p; }
        for(int i=0;i<6;i++) stage.king.Block(i,Path(.40f+.085f*i)); sound.Play("kick_final"); stage.bear.Kick(); PaintedStage.Burst(stage.fire,stage.World(from.x,.5f,from.z),50); stage.kick=1; int hit=0; float k=0; while(k<1) { float near=1; for(int i=hit;i<6;i++) near=Mathf.Min(near,Mathf.Abs(k-(.40f+.085f*i))); float pace=k<.34f?.55f:near<.018f?.10f:.34f; k+=Time.deltaTime*pace; var p=Path(Mathf.Min(k,1)); stage.ownAt=p; var ahead=Path(Mathf.Min(1,k+.05f)); var dir=(ahead-p).normalized; var right=V.Cross(V.up,dir); stage.Shot(p-dir*3.4f+V.up*1.0f+right*side*1.5f,p+dir*4,50,k<.05f?4:12); if(hit<6 && k>=.40f+.085f*hit) { stage.king.Smash(hit); sound.Play("glove",1,0,1+.06f*hit); PaintedStage.Burst(stage.sparks,stage.World(p.x,p.y,p.z),26); PaintedStage.Burst(stage.stars,stage.World(p.x,p.y,p.z),6); stage.kick=.6f; hit++; stage.cheer=1; } yield return null; }
        // 正中：停一下，然後整座球門飛上天
        sound.Play("final_hit"); stage.kick=1.6f; hud.hud.Flash(new Color(1,.95f,.80f,.9f)); stage.king.Hit(1.6f); stage.king.mood=CupKing.Mood.Beaten; PaintedStage.Burst(stage.stars,stage.World(0,1.8f,15),30); stage.Shot(new V(-5.5f,2.2f,3.5f),new V(0,2.6f,15.5f),46,99); stage.Cut(); yield return Wait(.42f); Shout("破防！！",Win,2.0f); sound.Play("launch"); stage.Bulge(0,24); var gate=stage.goalN; var gateAt=gate.localPosition; for(float t=0;t<2.1f;t+=Time.deltaTime) { var fly=new V(1.2f*t,9*t+2.2f*t*t,7*t+1.5f*t*t); stage.king.offset=fly; stage.king.spin=t*210; gate.localPosition=gateAt+fly+V.back*.2f; gate.localRotation=Quaternion.Euler(t*-120,t*40,t*200); stage.ownAt=new V(0,1.7f,15.4f)+fly; stage.Shot(new V(-5.5f+t,2.2f,3.5f),new V(0,2.6f,15.5f)+fly*.8f,46-t*3,6); if(UnityEngine.Random.value<.5f) PaintedStage.Burst(stage.mist,stage.World(fly.x,2+fly.y,15+fly.z),2); yield return null; } gate.gameObject.SetActive(false); stage.ownBall=false; stage.king.mood=CupKing.Mood.Away; stage.king.bigGoal=.01f; sound.Play("twinkle"); PaintedStage.Burst(stage.sparks,stage.World(3,30,42),40);
        // 紫霧散了，天亮起來，全場衝下來
        yield return Wait(.25f); hud.hud.Flash(new Color(1,.97f,.86f,1)); stage.Hour(7); sound.Play("purify"); stage.cheer=2.4f; stage.bearFree=true; stage.PlaceBear(new V(0,0,1.2f),180); stage.bearAt=new V(0,0,1.2f); stage.bearYaw=180; stage.bearRun=0; stage.bear.cheering=true; stage.Shot(new V(0,1.5f,-4.6f),new V(0,1.35f,3),44,99); stage.Cut(); yield return Wait(.5f); sound.Play("fanfare"); int total=keptScore+sim.score; string cup=keptAgain==0 && total>=Gold?"金盃！":keptAgain<=2?"銀盃":"銅盃"; hud.Title($"淨化完成！　{cup}",$"{total:N0} 分　最長連進 {Mathf.Max(keptBest,sim.bestStreak)} 球　死角 {keptCorners+sim.corners}　香蕉球 {keptBananas+sim.bananas}",CupHud.Orange,6.2f);
        for(float t=0;t<5.8f;t+=Time.deltaTime) { stage.cheer=1.6f; stage.Shot(new V(1.2f*Mathf.Sin(t*.4f),1.5f+t*.30f,-4.6f-t*.9f),new V(0,1.35f+t*.35f,3),44+t,3); if(Mathf.Repeat(t,.36f)<Time.deltaTime) PaintedStage.Burst(stage.confetti,stage.World(UnityEngine.Random.Range(-7f,7f),6,UnityEngine.Random.Range(1f,9f)),18); if(t>4.9f) hud.hud.dark=true; yield return null; } yield return Wait(.4f); Close(true);
    }
    void Close(bool won) { if(finished) return; finished=true; moment=null; sum=keptScore+sim.score; steady=keptAgain==0; if(won) Forget(); done(won); }
    int sum; bool steady;     // 忘掉進度之前先記下來給紀念冊
    internal const int Gold=6200; (int,int) IKeepsake.Gathered => (sum,Gold); bool IKeepsake.Feat => steady; bool IKeepsake.Patchy => keptPart>0;

    // ---------------------------------------------------------------- 操作
    /// 觸控：左手在畫面上拖曳準星（直接點球門就跳過去），右手按住射門、往旁邊滑是弧線、放開踢出。跑步的段落左手換成搖桿。
    Vector2 mark, finger; float pull; bool aimed, dragging;
    CupPad Fingers(Keyboard k,Mouse m)
    {
        var p=new CupPad{act=k.spaceKey.wasPressedThisFrame}; bool on=k.spaceKey.isPressed; if(p.act) pressing=true; if(!on) pressing=false; bool aim=sim.mode is Mode.Aim or Mode.Finale;
        if(!aim) { aimed=dragging=false; float way=sim.part==Part.Save?-1:1; p.x=Thumbs.Walk.x*way; p.z=Thumbs.Walk.y*way; return p; }
        if(!aimed) { aimed=true; mark=Guess(); pull=0; } bool touch=m!=null && m.leftButton.isPressed; if(touch) { var at=m.position.ReadValue(); var q=stage.Point(at); if(dragging) mark+=q-stage.Point(finger); else if(Mathf.Abs(q.x)<sim.reach+.5f && q.y>-.1f && q.y<4.2f) mark=q; finger=at; mark=new(Mathf.Clamp(mark.x,-sim.reach,sim.reach),Mathf.Clamp(mark.y,.28f,3.6f)); } dragging=touch;
        if(p.act) pull=0; if(pressing) { float s=Thumbs.Slide.x; pull=Mathf.Clamp((s-Mathf.Sign(s)*Mathf.Min(10,Mathf.Abs(s)))/90,-1,1); } p.u=mark.x; p.v=mark.y; p.bend=pull; p.down=p.act; p.hold=pressing; return p;
    }
    /// 準星先放在還沒打中的目標上；沒有目標就放在守門員不在的那一邊。第二題留在中間，讓人學會拖曳。
    Vector2 Guess()
    {
        if(sim.part==Part.Warm && sim.task==1) return new(0,1.5f); float near=99; Vector2 best=default; foreach(var t in sim.marks) { if(t.done || t.kind==MarkKind.Ring) continue; float u=(t.x-sim.aimX)*sim.aimRX+(t.z-sim.aimZ)*sim.aimRZ; if(Mathf.Abs(u)<near) { near=Mathf.Abs(u); best=new(u,t.y); } } if(near<99) return best;
        float side=0; foreach(var b in sim.blocks) if(b.kind is BlockKind.Keeper or BlockKind.Glove) side+=(b.x-sim.aimX)*sim.aimRX; return new(side>0?-1.9f:1.9f,1.4f);
    }

    static CupGame me; bool Kicks => sim.mode is Mode.Aim or Mode.Finale or Mode.Fly or Mode.Won || !sim.runs;
    static readonly ThumbPlan shoot=new() { pointer=true, buttons=new[]{ new ThumbPlan.Button("射門",Key.Space,190,126,150).Aim } }, runs=new() { pad=ThumbPlan.Pad.Stick, buttons=new ThumbPlan.Button[]{ new(() => me && (me.sim.mode==Mode.Guard || me.sim.gold)?"踢回去":null,Key.Space,130,126,160) } }, skip=new() { tap=Key.Space };
    ThumbPlan IThumbs.Thumbs { get { me=this; return finished || mode==Mode2.Outro || mode==Mode2.Over && !hud.Failing?null:mode==Mode2.Play?Kicks?shoot:runs:skip; } }

    CupPad Read(Keyboard k,Mouse m,float dt)
    {
        if(Thumbs.On) return Fingers(k,m); var p=new CupPad(); float ax=(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0), az=(k.wKey.isPressed||k.upArrowKey.isPressed?1:0)-(k.sKey.isPressed||k.downArrowKey.isPressed?1:0); bool aim=sim.mode is Mode.Aim or Mode.Finale; bool turned=sim.part==Part.Save; if(!aim) { p.x=turned?-ax:ax; p.z=turned?-az:az; } bool down=k.spaceKey.wasPressedThisFrame || m!=null && m.leftButton.wasPressedThisFrame, on=k.spaceKey.isPressed || m!=null && m.leftButton.isPressed; if(down) pressing=true; if(!on) pressing=false; p.act=down;
        if(aim) { var at=m!=null?m.position.ReadValue():new Vector2(Screen.width*.5f,Screen.height*.55f); var q=stage.Point(at); bendKey=Mathf.Clamp(bendKey+ax*2.0f*dt,-1,1); if(down) { held=true; locked=new(Mathf.Clamp(q.x,-sim.reach,sim.reach),Mathf.Clamp(q.y,.28f,3.6f)); pressX=at.x; } if(held && pressing) { p.u=locked.x; p.v=locked.y; p.bend=Mathf.Clamp(bendKey+(at.x-pressX)/(Screen.height*.17f),-1,1); } else if(held) { p.u=pad.u; p.v=pad.v; p.bend=pad.bend; held=false; } else { p.u=q.x; p.v=q.y; p.bend=bendKey; } p.down=down; p.hold=pressing; } else held=false; return p;
    }

    // ---------------------------------------------------------------- 提示：第一次遇到才說，一次一句
    void Coach(float dt)
    {
        if(Drill.On) return;
        clock+=dt; if(hud.Busy) { hud.hud.Say(""); return; } sayLeft-=dt; if(sayLeft>0) { hud.hud.Say(saying); return; } hud.hud.Say(""); if(sim.mode==Mode.Aim && !sim.holding) switch(sim.part)
        {
            case Part.Warm: if(sim.task==0) Once("aim",Thumbs.Say("滑鼠指著星盾，按住左鍵，差不多了就放開","右手按住「射門」，蓄力條有了就放開"),Thumbs.Pick(4,5)); else if(sim.task==1 && Thumbs.On) Once("drag","左手在畫面上拖曳，把準星移到星盾上",5); else if(sim.task==2) Once("bend",Thumbs.Say("按住後往旁邊拉，看著虛線繞過錐塔","按住「射門」往旁邊滑，讓虛線繞過錐塔"),5); else if(sim.task==3) Once("fire","鐵盾要火焰球：等蓄力條跑到橘色再放開",5); else if(sim.task==4) Once("both","兩招一起：火焰球也能轉彎",4); break; case Part.Corner: Once("corner","虛線要從企鵝外面繞過去，再彎進球門",4.5f); if(sim.task>0) Once("star","穿過星星圈再進球，加分",3); break;
            case Part.Wall: Once("wall","企鵝跳起來的時候，下面是空的",3.6f); break; case Part.Storm: Once("storm","虛線後半段看不到，風會繼續吹",4); break;
        }
        else if(sim.mode==Mode.Run) Once("run",Thumbs.Say("WASD ","左手")+"跑到金色圈圈裡等球，小心滑過來的企鵝",4.5f); else if(sim.mode==Mode.Guard) Once("guard",Thumbs.Say("A／D 跑到紅圈的位置，圈圈縮到時按左鍵或空白鍵","左手跑到紅圈的位置，圈圈縮到時按「踢回去」"),4.5f); else if(sim.mode==Mode.Fight) Once("dodge",Thumbs.Say("WASD ","左手")+"躲開紫球，等牠丟出金球",4);
    }

    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => finished; bool ILevel.Cleared => mode==Mode2.Outro; string ILevel.LeaveNote => keptPart==0?"離開後要從熱身賽開始":$"再進來會從第 {keptPart+1} 場「{CupSim.Names[Mathf.Min(keptPart,6)]}」接著踢"; string ILevel.Here => $"第 {(int)sim.part+1} 場　{CupSim.Names[(int)sim.part]}"; void ILevel.Keep() { if(mode==Mode2.Play) { keptPart=(int)sim.part; keptPhase=sim.phase; moment=Freeze.Moment(sim,Fixed); } } void ILevel.Leave() => Close(((ILevel)this).Cleared); float ILevel.Runway => mode==Mode2.Play?.9f:0; void ILevel.Paused() { }
    void ILevel.Resumed() { var m=Mouse.current; var k=Keyboard.current; if(sim.holding && !(m!=null && m.leftButton.isPressed || k!=null && k.spaceKey.isPressed)) { sim.holding=false; sim.hold=0; held=pressing=false; } Cursor.lockState=CursorLockMode.Confined; Cursor.visible=false; }     // 蓄力途中放開了，當成取消，不射門

    void Update()
    {
        float real=Mathf.Min(Time.deltaTime,.10f), dt=real; var k=Keyboard.current; if(k==null || finished) return; freeze-=real; slow-=real; if(freeze>0) dt=0; else if(slow>0) dt*=.38f;
        if(mode==Mode2.Play && real>0)
        {
            if(Driver==null) { pad=Read(k,Mouse.current,real); if(dt>0) sim.Advance(dt,pad); else if(pad.down||pad.act) sim.Advance(1e-5f,pad); } else for(owed+=dt;owed>=CupSim.Step && mode==Mode2.Play;owed-=CupSim.Step) { pad=Driver(); sim.Advance(CupSim.Step*1.0001f,pad); } News(); if(mode==Mode2.Play) { Coach(real); Status(); } hud.Rail(mode==Mode2.Play && sim.mode is Mode.Aim or Mode.Finale && Thumbs.On);
            if(sim.runs && sim.mode is Mode.Run or Mode.Fight or Mode.Guard && Mathf.Abs(sim.bvx)+Mathf.Abs(sim.bvz)>2) { lastStep-=real*(Mathf.Abs(sim.bvx)+Mathf.Abs(sim.bvz)); if(lastStep<0) { lastStep=1.5f; sound.Play("step"); PaintedStage.Burst(stage.grass,stage.World(sim.bx,.05f,sim.bz),1); } }
        }
        if(sim.part==Part.Storm && mode is Mode2.Play or Mode2.Ready) { thunder-=real; float f=Mathf.Clamp01(.35f-Mathf.Abs(thunder+.2f))*3; if(thunder<0) stage.Flash(f*1.2f); if(thunder<-.7f) { thunder=UnityEngine.Random.Range(5f,9f); sound.Play("thunder"); stage.Flash(0); } }
        sound.Bed("crowd",mode==Mode2.Over?.15f:Mathf.Clamp(.30f+.5f*stage.cheer,.3f,1)); stage.Tick(dt>0?dt:real*.02f,pad); hud.Tick(real);
    }
    void Status() { var s=stage.view.WorldToViewportPoint(stage.World(sim.spotX,.4f,sim.spotZ)); var size=((RectTransform)hud.transform).rect.size; hud.Status(sim,keptScore,new Vector2(Mathf.Clamp((s.x-.5f)*size.x,-size.x*.3f,size.x*.3f),Mathf.Clamp((s.y-.5f)*size.y,-size.y*.32f,size.y*.2f))); }
    void OnDestroy() { if(music) { music.Duck(1); music.Rush(0); } Cursor.lockState=CursorLockMode.None; Cursor.visible=true; }
}
}
