using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MingChuan.Level05_Gym
{
/// 05 R 體育館《地板是紫霧》。彈簧、籃框、翻面板與大籃球組成的接力賽道。
public sealed class GymPalaceManager : MonoBehaviour, ILevel
{
    public event Action OnLevelCleared, OnLevelExited;
    static readonly Color navy=new(.09f,.17f,.38f), cream=new(1,.97f,.88f,.96f), orange=new(1,.45f,.14f), green=new(.36f,1,.58f);
    Action<bool> done;
    GymCourseBuilder course;
    GymParkourMotor runner;
    StageHud hud;
    AudioSource speaker;
    readonly Dictionary<string,AudioClip> clips=new();
    readonly bool[] scored=new bool[3];
    readonly Image[] stars=new Image[3], hoops=new Image[3];
    TMP_Text coinText, flagText;
    Image coinIcon;
    int checkpoint, points, coins, starCount, chain;
    float resetAt, winAt, coinPop, chainTime;
    bool finalRing, ended;

    public void Begin(Action<bool> finish)
    {
        done=finish;
        StartLevel();
    }

    public void StartLevel()
    {
        if(course) return;
        transform.position=new(1500,100,0);
        course=gameObject.AddComponent<GymCourseBuilder>();
        course.BuildCourse();
        var player=new GameObject("Relay",typeof(CharacterController));
        player.transform.SetParent(transform,false);
        runner=player.AddComponent<GymParkourMotor>();
        runner.Build(course);
        speaker=gameObject.AddComponent<AudioSource>();
        speaker.spatialBlend=0;
        Sounds();
        runner.Bounced=super=>{
            Play("bounce",super?1.25f:1);
            PaintedStage.Burst(course.dust,runner.transform.position,10);
            if(super) hud.Shout("超級彈跳！",orange,.7f);
        };
        runner.Jumped=()=>{
            Play("jump");
            PaintedStage.Burst(course.dust,runner.transform.position,5);
            // 翻面板只在該段賽道翻動。
            float z=runner.transform.localPosition.z;
            if(z>85 && z<115.5f) { course.Flip(); Play("flip",course.blueTurn?1.2f:.9f); }
        };
        runner.Landed=()=>PaintedStage.Burst(course.dust,runner.transform.position,6);
        Hud();
        course.Raise(0);
        RetryLevel();
        hud.Shout("接力開始！",orange,1.3f);
        if(WeatherRules.Current.rain) Invoke(nameof(Rain),1.6f);
    }

    void Rain() => hud.Shout("室外濕滑，還好室內有冷氣！",Color.white,1.6f);

    void Sounds()
    {
        void Add(string n,float s,Func<float,float,float> w) => clips[n]=StageSound.Make(n,s,w);
        Add("jump",.20f,(t,n)=>StageSound.Slide(t,330,760,.2f)*Mathf.Exp(-t*9)*.35f);
        Add("bounce",.42f,(t,n)=>(StageSound.Slide(t,210,940,.42f)*.5f+.2f*StageSound.Sine(90,t))*Mathf.Exp(-t*6));
        Add("coin",.36f,(t,n)=>(StageSound.Pluck(t,0,988,18)+StageSound.Pluck(t,.065f,1318,9))*.28f);
        Add("star",1.0f,(t,n)=>(StageSound.Pluck(t,0,784,6)+StageSound.Pluck(t,.09f,988,6)+StageSound.Pluck(t,.18f,1175,6)+StageSound.Pluck(t,.27f,1568,3.5f))*.26f);
        Add("hoop",.55f,(t,n)=>n*Mathf.Exp(-t*12)*.7f+(StageSound.Pluck(t,.02f,1046,8)+StageSound.Pluck(t,.10f,1568,7))*.25f);
        Add("flag",.8f,(t,n)=>(StageSound.Pluck(t,0,659,6)+StageSound.Pluck(t,.1f,880,6)+StageSound.Pluck(t,.2f,1318,4))*.28f);
        Add("flip",.16f,(t,n)=>(StageSound.Slide(t,480,820,.16f)*.3f+n*.4f)*Mathf.Exp(-t*22));
        Add("crack",.35f,(t,n)=>n*(Mathf.Sin(t*120)>0?1.2f:.3f)*Mathf.Exp(-t*10));
        Add("bonk",.4f,(t,n)=>StageSound.Slide(t,260,80,.4f)*Mathf.Exp(-t*9)*.9f);
        Add("fall",.6f,(t,n)=>StageSound.Slide(t,700,110,.6f)*.3f*(1-t/.6f)+n*.5f*Mathf.Max(0,t-.3f));
        Add("win",2.0f,(t,n)=>(StageSound.Pluck(t,0,523,4)+StageSound.Pluck(t,.12f,659,4)+StageSound.Pluck(t,.24f,784,4)+StageSound.Pluck(t,.36f,1046,4)+StageSound.Pluck(t,.54f,880,4)+StageSound.Pluck(t,.72f,1046,2))*.24f);
    }

    void Play(string name,float pitch=1) { speaker.pitch=pitch; speaker.PlayOneShot(clips[name],.55f); }

    void Hud()
    {
        hud=new GameObject("Relay HUD",typeof(RectTransform)).AddComponent<StageHud>();
        hud.transform.SetParent(transform,false);
        hud.Build(cream,navy,"WASD 移動　滑鼠轉向　空白鍵跳躍（輕按小跳）　V 切換視角　R 回旗幟　Esc 暫停");
        var card=hud.Picture("LibCard",null,new(0,1),new(112,-46),new(184,60),cream);
        coinIcon=hud.Picture("LibCoin",card.transform,new(0,.5f),new(36,0),new(48,48),Color.white);
        coinText=hud.Text("0",card.transform,new(0,.5f),new(116,0),new(110,50),32,navy);
        coinText.fontStyle=FontStyles.Bold;
        card=hud.Picture("LibCard",null,new(0,1),new(112,-112),new(184,52),cream);
        hud.Picture("LibFlag",card.transform,new(0,.5f),new(36,0),new(38,38),new Color(.10f,.66f,.62f));
        flagText=hud.Text("1 / 5",card.transform,new(0,.5f),new(116,0),new(110,44),25,navy);
        flagText.fontStyle=FontStyles.Bold;
        card=hud.Picture("LibCard",null,Vector2.one,new(-112,-46),new(184,60),cream);
        for(int i=0;i<3;i++) stars[i]=hud.Picture("LibStar",card.transform,Vector2.one*.5f,new((i-1)*54,0),new(46,46),new Color(.72f,.74f,.80f));
        card=hud.Picture("LibCard",null,Vector2.one,new(-112,-112),new(184,52),cream);
        for(int i=0;i<3;i++) hoops[i]=hud.Picture("LibRing",card.transform,Vector2.one*.5f,new((i-1)*54,0),new(46,46),new Color(.72f,.74f,.80f));
    }

    public void RetryLevel()
    {
        if(ended || winAt>0) return;
        resetAt=0;
        finalRing=false;
        foreach(var d in course.decks) d.ResetPlatform();
        course.ResetFlip();
        runner.TeleportToCheckpoint(course.flags[checkpoint]);
        Cursor.lockState=CursorLockMode.Locked;
        Cursor.visible=false;
    }

    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => ended;
    bool ILevel.Cleared => winAt>0;
    string ILevel.LeaveNote => "離開的話，接力旗、金幣和綠星都要重新來過";
    void ILevel.Leave() => ExitLevel();
    float ILevel.Runway => .6f;

    void Update()
    {
        if(ended) return;
        var k=Keyboard.current;
        float dt=Mathf.Min(Time.deltaTime,.05f);
        course.Animate(winAt>0?Time.time-winAt:-1,dt);
        Hoard(dt);
        hud.Tick(dt);
        if(winAt>0)
        {
            hud.dark=Time.time-winAt>4.4f;
            if(Time.time-winAt>=5) Complete(true);
            return;
        }
        if(k!=null && k.rKey.wasPressedThisFrame) RetryLevel();
        if(resetAt>0)
        {
            if(Time.time>=resetAt) RetryLevel();
            return;
        }
        foreach(var d in course.decks) if(d.Tick(dt)) Play("crack");
        Physics.SyncTransforms();
        Vector3 before=runner.transform.localPosition;
        runner.Tick(dt);
        Vector3 p=runner.transform.localPosition;
        if(p.y<=0 || Mathf.Abs(p.x)>11 || p.z<-5 || p.z>course.finish.localPosition.z+2)
        {
            resetAt=Time.time+.5f;
            Play("fall");
            PaintedStage.Burst(course.goo,runner.transform.position,36);
            hud.Shout("噗通！",new Color(.80f,.50f,1),.5f);
            return;
        }
        Checkpoints(p);
        Hoops(before,p);
        Rollers(p);
        Tips(p);
        Vector3 hit=p+Vector3.up-course.finish.localPosition;
        if(finalRing && !runner.Ground && hit.z>=-1.1f && hit.z<.8f && Mathf.Abs(hit.x)<4.4f && Mathf.Abs(hit.y)<3) Win();
    }

    void Checkpoints(Vector3 p)
    {
        if(checkpoint>=4 || !runner.Ground || checkpoint==1 && points<3) return;
        Vector3 offset=p-course.flags[checkpoint+1].localPosition;
        if(Mathf.Abs(offset.y)>=.25f || Mathf.Abs(offset.z)>=3.5f) return;
        checkpoint++;
        course.Raise(checkpoint);
        Play("flag");
        hud.Shout("接力旗 "+(checkpoint+1),new Color(.45f,1,.92f),.9f);
    }

    void Hoops(Vector3 before,Vector3 p)
    {
        for(int i=0;i<4;i++)
        {
            Vector3 center=course.rings[i].localPosition;
            if(before.z>=center.z || p.z<center.z || runner.Ground) continue;
            Vector3 chest=Vector3.Lerp(before,p,(center.z-before.z)/(p.z-before.z))+Vector3.up;
            if(Vector3.Distance(chest,center)>(i==3?3.2f:2.35f)) continue;
            runner.View.Leap(.5f);
            course.Score(i);
            Play("hoop",1+.12f*i);
            if(i==3) { finalRing=checkpoint==4; hud.Shout("撞下大按鈕！",orange,1.2f); continue; }
            if(!scored[i]) { scored[i]=true; points++; }
            course.lift.unlocked=points==3;
            runner.Accelerate();
            hud.Shout(points==3?"灌籃！升降台啟動":$"灌籃！ {points} / 3",orange,.9f);
        }
    }

    void Rollers(Vector3 p)
    {
        foreach(var r in course.rollers)
        {
            Vector3 d=p+Vector3.up*.8f-r.body.localPosition;
            if(d.sqrMagnitude>1.5f*1.5f || runner.Staggered) continue;
            runner.Knock(new Vector3(Mathf.Sign(d.x+.01f)*3.2f,0,-5.5f));
            Play("bonk");
            PaintedStage.Burst(course.shine,runner.transform.position+Vector3.up,10);
            hud.Shout("碰！",Color.white,.45f);
        }
    }

    void Hoard(float dt)
    {
        Vector3 chest=runner.transform.localPosition+Vector3.up*.9f;
        chainTime-=dt;
        coinPop=Mathf.MoveTowards(coinPop,0,dt*4);
        foreach(var c in course.pickups)
        {
            float reach=c.star?1.5f:1.05f;
            if(c.taken || (c.home-chest).sqrMagnitude>reach*reach) continue;
            c.taken=true; c.pop=1;
            PaintedStage.Burst(course.shine,c.body.position,c.star?30:5);
            if(c.star) { starCount++; Play("star"); hud.Shout("找到綠星！",green,1); continue; }
            coins++;
            chain=chainTime>0?Mathf.Min(chain+1,12):0;
            chainTime=1.1f; coinPop=1;
            Play("coin",1+.045f*chain);
        }
        coinText.text=coins.ToString();
        coinIcon.rectTransform.localScale=Vector3.one*(1+.3f*coinPop);
        flagText.text=$"{checkpoint+1} / 5";
        for(int i=0;i<3;i++)
        {
            stars[i].color=i<starCount?new Color(.20f,.82f,.42f):new Color(.72f,.74f,.80f);
            hoops[i].color=scored[i]?new Color(1,.50f,.10f):new Color(.72f,.74f,.80f);
        }
    }

    void Tips(Vector3 p)
    {
        hud.Say(checkpoint switch {
            0=>"踩上橘色彈簧墊會自動彈起",
            1 when p.z>=40=>points<3?"還有漏掉的籃框，按 R 回旗幟補灌":"站上金色升降台",
            1=>"彈起來穿過籃框灌籃，落地瞬間按空白鍵會彈更高",
            2 when p.z>75=>"藍色平台左右移動，看準再跳",
            2=>"紫色板踩了會掉，別停下來",
            3=>"每跳一次，紅板和藍板就會翻面",
            _ when p.z<139=>"等大籃球滾開再衝過去",
            _=>"踩金色彈簧，穿過大籃框，撞下紅按鈕！"
        });
    }

    void Win()
    {
        winAt=Time.time;
        Play("win");
        PaintedStage.Burst(course.shine,course.finish.position+Vector3.back,60);
        course.ClearPurpleFogFloor();
        runner.TeleportToCheckpoint(course.finish);
        runner.transform.localPosition=course.finish.localPosition+new Vector3(0,-1.98f,2.2f);
        runner.transform.localRotation=Quaternion.Euler(0,180,0);
        runner.View.Snap();
        runner.View.celebrating=true;
        course.finish.GetChild(0).gameObject.SetActive(false);
        hud.Flash(new Color(1,1,1,.7f));
        hud.shoutHeight=236;
        hud.Shout("接力完成！",orange,3.4f);
        hud.Say($"體育館已淨化　金幣 {coins} / {course.Coins}　綠星 {starCount} / 3");
    }

    public void ExitLevel()=>Complete(winAt>0);
    void Complete(bool won)
    {
        if(ended) return;
        ended=true;
        if(won) OnLevelCleared?.Invoke(); else OnLevelExited?.Invoke();
        done?.Invoke(won);
    }

    void OnDestroy() { foreach(var c in clips.Values) Destroy(c); }
}
}
