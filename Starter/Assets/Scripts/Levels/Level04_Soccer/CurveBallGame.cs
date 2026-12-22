using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using V = UnityEngine.Vector3;

namespace MingChuan.Level04_Soccer
{
/// 04 中央足球場《曲球破防》。蓄力、拉弧線射門，再把守門員的金球踢回去。
public sealed class CurveBallGame : MonoBehaviour, ILevel
{
    enum Mode { Aim, Shot, Rebound, WindUp, Incoming, Return, Lost, Won }
    public event Action OnLevelCleared, OnLevelExited;
    const float Full=1.2f, Sweet=.98f;
    static readonly V Eye=new(0,3.0f,-5.2f);
    static readonly Color gold=new(1,.80f,.28f), mint=new(.46f,1,.82f), pink=new(1,.36f,.50f);

    Mode mode;
    Action<bool> done;
    SoccerStage stage;
    OctoKeeper keeper;
    BearRig bear;
    StageHud hud;
    AudioSource voice, crowd;
    readonly Dictionary<string,AudioClip> clips=new();
    readonly List<Image> pips=new(), hearts=new();
    readonly bool[] broken=new bool[3];
    Image power, powerSweet, stunBar;
    RectTransform powerFrame, stunFrame;
    Camera view;
    int phase, hp, lives, volley, combo;
    float clock, hold, charge, bend, lateral, lane, stun, immunity, shake, freeze, slow, tilt, held;
    bool mega, wind, ended;
    V from, control, to, bounce;
    Vector2 drag;

    bool Rage => phase==2 && hp==1;
    bool GoldBall => volley==2;
    bool Window => GoldBall && stage.ball.localPosition.z is >=1.5f and <=4.0f;

    public void Begin(Action<bool> finish)
    {
        done=finish;
        transform.position=new V(4100,110,0);
        stage=gameObject.AddComponent<SoccerStage>();
        stage.Build();
        view=stage.view;
        keeper=new GameObject("Octo keeper").AddComponent<OctoKeeper>();
        keeper.transform.SetParent(transform,false);
        keeper.Build(stage);
        bear=new GameObject("Bear").AddComponent<BearRig>();
        bear.transform.SetParent(transform,false);
        bear.Build(stage);
        bear.size=.74f;
        string weather=WeatherRuleHub.Instance?.Latest?.weather ?? "";
        wind=weather.Contains("雨")||weather.Contains("強風");
        Sounds();
        Hud();
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        StartLevel();
    }

    void Sounds()
    {
        voice=gameObject.AddComponent<AudioSource>();
        crowd=gameObject.AddComponent<AudioSource>();
        voice.spatialBlend=crowd.spatialBlend=0;
        void Add(string n,float s,Func<float,float,float> w) => clips[n]=StageSound.Make(n,s,w);
        Add("kick",.22f,(t,n)=>StageSound.Slide(t,190,60,.22f)*Mathf.Exp(-t*18)+n*.7f*Mathf.Exp(-t*50));
        Add("mega",.7f,(t,n)=>StageSound.Slide(t,240,40,.7f)*Mathf.Exp(-t*6)+n*1.3f*Mathf.Exp(-t*5));
        Add("break",.5f,(t,n)=>n*Mathf.Exp(-t*13)+.3f*StageSound.Pluck(t,.01f,1480,14)+.25f*StageSound.Pluck(t,.05f,1975,12));
        Add("block",.3f,(t,n)=>StageSound.Slide(t,140,90,.3f)*Mathf.Exp(-t*16)*.9f);
        Add("throw",.45f,(t,n)=>n*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.45f))*.8f+StageSound.Slide(t,300,700,.45f)*.12f);
        Add("gold",.5f,(t,n)=>(StageSound.Pluck(t,0,988,7)+StageSound.Pluck(t,.08f,1318,6))*.3f);
        Add("counter",.8f,(t,n)=>StageSound.Slide(t,90,900,.8f)*Mathf.Exp(-t*5)*.6f+n*Mathf.Exp(-t*14)+.3f*StageSound.Pluck(t,.02f,1568,6));
        Add("hurt",.5f,(t,n)=>StageSound.Slide(t,520,120,.5f)*Mathf.Exp(-t*6)*.5f+n*.6f*Mathf.Exp(-t*20));
        Add("goal",1.6f,(t,n)=>(StageSound.Pluck(t,0,523,4)+StageSound.Pluck(t,.11f,659,4)+StageSound.Pluck(t,.22f,784,4)+StageSound.Pluck(t,.33f,1046,2.4f))*.26f);
        Add("ready",.10f,(t,n)=>StageSound.Sine(880,t)*Mathf.Exp(-t*40)*.4f);
        crowd.clip=clips["crowd"]=StageSound.Make("crowd",4,(t,n)=>n*.55f*(.8f+.2f*Mathf.Sin(t*Mathf.PI*.5f)));
        crowd.loop=true;
        crowd.volume=.05f;
        crowd.Play();
    }

    void Play(string name,float volume=1,float pitch=1) { voice.pitch=pitch; voice.PlayOneShot(clips[name],volume*.6f); }

    void Hud()
    {
        hud=new GameObject("Match",typeof(RectTransform)).AddComponent<StageHud>();
        hud.transform.SetParent(transform,false);
        hud.Build(new Color(.07f,.05f,.18f,.86f),new Color(1,.95f,.82f),"按住左鍵蓄力　滑鼠瞄準　A / D 拉弧線　放開射門　空白鍵反擊　R 重試　Esc 暫停");
        var left=hud.Picture("LibCard",null,new(0,1),new(126,-46),new(212,60),new Color(.07f,.05f,.18f,.82f),-2);
        var right=hud.Picture("LibCard",null,Vector2.one,new(-126,-46),new(212,60),new Color(.07f,.05f,.18f,.82f),2);
        for(int i=0;i<3;i++)
        {
            hearts.Add(hud.Picture("LibHeart",left.transform,Vector2.one*.5f,new((i-1)*58,0),new(46,46),pink));
            pips.Add(hud.Picture("LibShield",right.transform,Vector2.one*.5f,new((i-1)*58,0),new(46,46),mint));
        }
        hud.shoutHeight=172;
        // 直立的蓄力條放在球的右側，不擋住球。
        var frame=hud.Picture("LibCard",null,Vector2.one*.5f,new(214,-112),new(386,30),new Color(.07f,.05f,.18f,.9f),90);
        powerFrame=frame.rectTransform;
        powerSweet=hud.Picture("LibCard",frame.transform,new(0,.5f),new(8+370*(Sweet+Full)/2/Full,0),new(370*(Full-Sweet)/Full+6,24),new Color(1,.45f,.12f,.75f));
        power=hud.Picture("LibCard",frame.transform,new(0,.5f),new(8,0),new(0,16),mint);
        power.rectTransform.pivot=new(0,.5f);
        frame=hud.Picture("LibCard",null,new(.5f,1),new(0,-150),new(300,22),new Color(.07f,.05f,.18f,.9f));
        stunFrame=frame.rectTransform;
        stunBar=hud.Picture("LibCard",frame.transform,new(0,.5f),new(6,0),new(0,12),gold);
        stunBar.rectTransform.pivot=new(0,.5f);
    }

    public void StartLevel() => ResetMatch(0);
    public void RetryLevel() => ResetMatch(Mathf.Min(phase,1));

    void ResetMatch(int first)
    {
        phase=first;
        lives=hp=3;
        volley=combo=0;
        lateral=stun=immunity=freeze=slow=0;
        stage.Calm();
        stage.StandUp();
        bear.cheering=false;
        keeper.mood=OctoKeeper.Mood.Away;
        keeper.rage=false;
        Fresh();
        Aim();
        hud.Shout(first==0?"破盾練習":"企鵝人牆",first==0?mint:gold,1.1f);
    }

    void Fresh()
    {
        for(int i=0;i<3;i++) { broken[i]=false; stage.targets[i].gameObject.SetActive(phase<2); }
    }

    void Aim()
    {
        mode=Mode.Aim;
        charge=hold=bend=0;
        stage.StandUp();
        stage.trail.Clear();
        stage.trail.emitting=false;
        stage.Tint(Color.black,Color.white);
    }

    V Point(float t) => (1-t)*(1-t)*from+2*t*(1-t)*control+t*t*to;

    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => ended;
    bool ILevel.Cleared => mode==Mode.Won;
    string ILevel.LeaveNote => "離開的話，下次要從破盾練習重新開始";
    void ILevel.Leave() => Finish(mode==Mode.Won);
    float ILevel.Runway => .9f;
    void ILevel.Resumed() { if(mode==Mode.Aim && Mouse.current?.leftButton.isPressed!=true) hold=charge=0; }     // 蓄力途中放開了滑鼠，當成取消，不射門

    void Update()
    {
        if(ended) return;
        var k=Keyboard.current;
        if(mode!=Mode.Won && k?.rKey.wasPressedThisFrame==true) RetryLevel();
        float real=Mathf.Min(Time.deltaTime,.05f), dt=real;
        freeze-=real; slow-=real;
        if(freeze>0) dt=0; else if(slow>0) dt*=.24f;
        immunity-=dt;
        float axis=(k?.dKey.isPressed==true || k?.rightArrowKey.isPressed==true?1:0)-(k?.aKey.isPressed==true || k?.leftArrowKey.isPressed==true?1:0);
        var mouse=Mouse.current;
        bool act=k?.spaceKey.wasPressedThisFrame==true || mouse?.leftButton.wasPressedThisFrame==true;
        stage.wallRoot.gameObject.SetActive(phase==1 || Rage);
        float span=Rage?2.6f:2.3f;
        stage.wallRoot.localPosition=new(Mathf.PingPong(Time.time*(Rage?3.1f:2.4f),span*2)-span,0,9.5f);
        Physics.SyncTransforms();
        string tip="";
        switch(mode)
        {
            case Mode.Aim: tip=Charge(mouse,axis,dt); break;
            case Mode.Shot: Fly(dt); break;
            case Mode.Rebound:
                clock+=dt; bounce.y-=13*dt;
                var q=stage.ball.localPosition+bounce*dt;
                if(q.y<.23f) { q.y=.23f; bounce=new(bounce.x*.7f,-bounce.y*.5f,bounce.z*.7f); }
                stage.ball.localPosition=q;
                if(clock>.55f) Next();
                break;
            case Mode.WindUp:
            case Mode.Incoming: tip=Defend(axis,act,dt); break;
            case Mode.Return:
                clock+=dt;
                stage.ball.localPosition=Point(Mathf.Clamp01(clock/.34f));
                PaintedStage.Burst(stage.fire,stage.ball.position,2);
                if(clock>=.34f) Stun();
                tip="正中腦門！";
                break;
            case Mode.Lost:
                tip="被紫球打倒了　按 R 再來一次";
                break;
            case Mode.Won:
                clock+=real;
                if(clock>1.1f) bear.cheering=true;
                if(clock>4.6f) hud.dark=true;
                if(clock>5.2f) { Finish(true); return; }
                tip="中央足球場已淨化";
                break;
        }
        if(mode==Mode.Aim && phase==2 && stun>0)
        {
            // 蓄力中不倒數，避免球還沒出腳就失去機會。
            if(hold<=0) stun-=dt;
            if(stun<=0) { keeper.mood=OctoKeeper.Mood.Guard; hud.Shout("醒了！",pink,.8f); WindUp(); }
        }
        Draw(axis,dt,real);
        hud.Say(tip);
    }

    string Charge(Mouse mouse,float axis,float dt)
    {
        if(mouse==null) return "需要滑鼠瞄準";
        Vector2 pointer=mouse.position.ReadValue();
        Ray ray=view.ScreenPointToRay(pointer);
        V aim=transform.InverseTransformPoint(ray.GetPoint((transform.position.z+15.5f-ray.origin.z)/Mathf.Max(.01f,ray.direction.z)));
        to=new(Mathf.Clamp(aim.x,-3.5f,3.5f),Mathf.Clamp(aim.y,.3f,3.0f),15.5f);
        from=new(lateral,.25f,1.2f);
        stage.ball.localPosition=from;
        if(mouse.leftButton.isPressed && (hold>0 || mouse.leftButton.wasPressedThisFrame))
        {
            hold+=dt;
            // 滿了會回落，橘色區放開才是火焰球。
            float before=charge;
            charge=Mathf.Max(.35f,Full-Mathf.Abs(hold-Full)*(hold>Full?.75f:1));
            if(hold<Full) charge=Mathf.Min(hold,Full);
            if(before<Sweet && charge>=Sweet) Play("ready",.8f,1.5f);
        }
        bend=Mathf.Clamp(bend+axis*6.5f*dt,-4.4f,4.4f);
        mega=charge>=Sweet;
        control=(from+to)*.5f+new V(bend*(wind&&bend<0?1.1f:1),mega?.55f:.35f+charge,0);
        if(mouse.leftButton.wasReleasedThisFrame && hold>0)
        {
            if(hold<.15f) { hold=charge=0; return "按久一點再放開"; }
            mode=Mode.Shot;
            clock=0;
            bear.Kick();
            stage.trail.Clear();
            stage.trail.emitting=true;
            stage.Tint(mega?new Color(1.8f,.75f,.15f):Color.black,mega?new Color(2.2f,.8f,.18f):new Color(.8f,.9f,1));
            Play(mega?"mega":"kick",1,mega?1:.9f+charge*.2f);
            if(mega) { shake=.35f; hud.Shout("火焰射門！",new Color(1,.52f,.16f),.7f); PaintedStage.Burst(stage.fire,stage.ball.position,24); }
            PaintedStage.Burst(stage.stars,stage.ball.position,1);
            if(phase==2 && keeper.mood!=OctoKeeper.Mood.Stunned) keeper.Save(to-V.forward*.5f);
        }
        if(hold>0) return mega?"就是現在！放開射出火焰球":"按住蓄力，A / D 拉弧線，橘色區放開最強";
        if(phase==0) return "滑鼠瞄準星盾，按住左鍵蓄力，放開射門";
        if(phase==1) return "用 A / D 拉弧線繞過企鵝，火焰球能直接撞飛牠們";
        return Rage?"最後一球！繞過企鵝，射進球門":"守門員暈了！快射進球門";
    }

    void Fly(float dt)
    {
        clock+=dt;
        float time=mega?.46f:.66f;
        V old=stage.ball.position;
        stage.ball.localPosition=Point(Mathf.Min(1,clock/time));
        stage.ball.Rotate(900*dt,bend*120*dt,0,Space.World);
        if(mega) PaintedStage.Burst(stage.fire,stage.ball.position,2);
        if(dt>0 && Physics.SphereCast(old,.16f,(stage.ball.position-old).normalized,out var hit,V.Distance(old,stage.ball.position)) && hit.transform.IsChildOf(transform))
        {
            foreach(var p in stage.wall)
            {
                if(hit.transform!=p.body) continue;
                PaintedStage.Burst(stage.stars,hit.point,1);
                PaintedStage.Burst(stage.sparks,hit.point,18);
                shake=.3f;
                if(mega)
                {
                    freeze=.05f;
                    Play("block",1,.7f);
                    foreach(var other in stage.wall) if(other.fallen<0 && Mathf.Abs(other.home.x-p.home.x)<1.1f) stage.Topple(other,Mathf.Sign(other.home.x-p.home.x+.01f));
                    hud.Shout("全倒！",gold,.7f);
                    stage.excite=1;
                    return;
                }
                p.hop=1;
                Play("block");
                hud.Shout("擋下！",pink,.7f);
                combo=0;
                Deflect();
                return;
            }
            for(int i=0;i<3;i++)
            {
                if(hit.transform!=stage.targets[i] || broken[i]) continue;
                broken[i]=true;
                stage.targets[i].gameObject.SetActive(false);
                stage.Break(stage.targets[i].localPosition,14);
                Impact(hit.point,.05f);
                Play("break",1,1+.12f*combo++);
                hud.Shout(combo>2?$"{combo} 連破！":"破盾！",gold,.75f);
                stage.Bulge(5);
                if(broken[0]&&broken[1]&&broken[2])
                {
                    phase++;
                    Fresh();
                    if(phase==2)
                    {
                        keeper.mood=OctoKeeper.Mood.Guard;
                        PaintedStage.Burst(stage.smoke,transform.TransformPoint(new V(0,1,14.5f)),40);
                        hud.Shout("守門員登場！",new Color(.85f,.55f,1),1.5f);
                        Play("throw",1,.5f);
                    }
                    else hud.Shout("企鵝人牆",gold,1.3f);
                }
                Deflect();
                return;
            }
        }
        if(clock<time) return;
        if(phase<2) { stage.Bulge(4); Play("kick",.5f,.6f); combo=0; hud.Shout("沒打中",Color.white,.6f); Deflect(); return; }
        if(stun<=0) { Play("block"); Deflect(); return; }
        Goal();
    }

    void Impact(V world,float stop)
    {
        freeze=stop; shake=Mathf.Max(shake,.4f); stage.excite=1;
        PaintedStage.Burst(stage.stars,world,1);
        PaintedStage.Burst(stage.sparks,world,30);
    }

    void Deflect()
    {
        mode=Mode.Rebound;
        clock=0;
        bounce=new(UnityEngine.Random.Range(-2.5f,2.5f),3.6f,-5.5f);
        stage.trail.emitting=false;
        stage.Tint(Color.black,Color.white);
    }

    void Next()
    {
        if(phase==2 && stun<=0) WindUp(); else Aim();
    }

    void Goal()
    {
        hp--;
        stage.Bulge(26);
        keeper.Hit(1);
        Impact(stage.ball.position,.09f);
        stage.excite=1.4f;
        Play("goal");
        hud.Flash(new Color(1,1,1,.55f));
        if(hp<=0)
        {
            slow=1.1f;
            mode=Mode.Won;
            clock=0;
            keeper.mood=OctoKeeper.Mood.Beaten;
            hud.Shout("破防！！",gold,2.6f);
            PaintedStage.Burst(stage.smoke,transform.TransformPoint(new V(0,1.8f,14.4f)),90);
            stage.Celebrate();
            return;
        }
        slow=.4f;
        hud.Shout("進球！",gold,1.2f);
        stun=0;
        volley=0;
        keeper.rage=hp==1;
        if(hp==1) StartCoroutine(Warn());
        keeper.mood=OctoKeeper.Mood.Guard;
        Deflect();
    }

    System.Collections.IEnumerator Warn()
    {
        yield return new WaitForSeconds(1.3f);
        if(mode!=Mode.Won) hud.Shout("守門員抓狂了！",pink,1.2f);
    }

    void WindUp()
    {
        mode=Mode.WindUp;
        clock=Rage?.75f:1.0f;
        keeper.mood=OctoKeeper.Mood.WindUp;
        lane=GoldBall?lateral:Mathf.Clamp(lateral+UnityEngine.Random.Range(-.35f,.35f),-2.2f,2.2f);
        stage.trail.Clear();
        stage.trail.emitting=false;
        stage.Tint(GoldBall?new Color(1.7f,1.1f,.2f):new Color(.9f,.12f,1.3f),GoldBall?new Color(2,1.3f,.3f):new Color(1.1f,.15f,1.6f));
        if(GoldBall) Play("gold",.8f);
    }

    string Defend(float axis,bool act,float dt)
    {
        lateral=Mathf.Clamp(lateral+axis*dt*5.6f,-2.3f,2.3f);
        tilt=Mathf.Lerp(tilt,axis,1-Mathf.Exp(-10*dt));
        if(mode==Mode.WindUp)
        {
            stage.ball.localPosition=keeper.Ballhand.localPosition+new V(0,.15f,-.35f);
            if(!GoldBall) lane=Mathf.MoveTowards(lane,lateral,dt*(clock>.35f?4:0)); else lane=lateral;
            if((clock-=dt)<=0)
            {
                mode=Mode.Incoming;
                keeper.mood=OctoKeeper.Mood.Guard;
                keeper.Throw(new V(lane*.4f,1.2f,12.6f));
                from=stage.ball.localPosition;
                stage.trail.emitting=true;
                Play("throw",1,GoldBall?1.3f:.8f);
            }
        }
        else
        {
            var p=stage.ball.localPosition;
            float z=p.z-dt*(Rage?11.5f:GoldBall?8.4f:9), t=Mathf.Clamp01((from.z-z)/(from.z-5));
            if(GoldBall) lane=lateral;
            stage.ball.localPosition=new(Mathf.Lerp(from.x,lane,t),Mathf.Lerp(from.y,.62f,t*t*(3-2*t)),z);
            stage.ball.Rotate(-700*dt,0,0,Space.World);
            if(GoldBall && act)
            {
                bear.Kick();
                if(Window)
                {
                    mode=Mode.Return;
                    clock=0;
                    from=stage.ball.localPosition;
                    to=new(0,2.1f,14.1f);
                    control=(from+to)*.5f+V.up*.6f;
                    Impact(stage.ball.position,.11f);
                    Play("counter");
                    hud.Shout("完美反擊！",gold,.9f);
                    hud.Flash(new Color(1,.9f,.5f,.4f));
                    return "";
                }
                Play("kick",.4f,.6f);
            }
            if(z<=.5f)
            {
                stage.trail.emitting=false;
                if(Mathf.Abs(lateral-lane)<.72f && immunity<=0)
                {
                    immunity=1.2f;
                    lives--;
                    combo=0;
                    bear.Hurt();
                    shake=.6f;
                    Play("hurt");
                    PaintedStage.Burst(stage.smoke,transform.TransformPoint(new V(lateral,.9f,.4f)),16);
                    hud.Flash(new Color(.8f,.1f,.5f,.5f));
                    hud.Shout(GoldBall?"太晚了！":"中彈！",pink,.8f);
                    if(lives<=0) { mode=Mode.Lost; stage.ball.localPosition=V.down*5; return ""; }
                }
                volley=(volley+1)%3;
                WindUp();
            }
        }
        return GoldBall?(Window?"現在！按空白鍵踢回去":"金球！等金環縮到剛好再踢回去"):"紫球來了，用 A / D 離開紅色線道";
    }

    void Stun()
    {
        stun=Rage?5.2f:4.6f;
        volley=0;
        keeper.Hit(1);
        keeper.mood=OctoKeeper.Mood.Stunned;
        Impact(stage.ball.position,.08f);
        Play("break",1,.7f);
        lateral=Mathf.Clamp(lateral,-1.4f,1.4f);
        Deflect();
    }

    void Draw(float axis,float dt,float real)
    {
        bool aiming=mode==Mode.Aim;
        V p=stage.ball.localPosition;
        stage.Tick(dt);
        keeper.Tick(mode==Mode.WindUp?new V(lateral,1,1):p,dt);
        // 小熊站在球的左後方，防守時正面迎球。
        bool defend=mode is Mode.WindUp or Mode.Incoming or Mode.Return;
        V spot=mode==Mode.Won?new V(-1.15f,0,3.0f):new V(lateral-(defend?0:.62f),0,defend?.35f:.52f);
        held=Mathf.Lerp(held,aiming?Mathf.Clamp01(hold/.9f):0,1-Mathf.Exp(-16*real));
        bear.charge=held<.02f?0:held;
        V gap=spot-bear.transform.localPosition;
        bear.transform.localPosition+=gap*(1-Mathf.Exp(-14*real));
        bear.transform.localRotation=Quaternion.Euler(0,mode==Mode.Won?Mathf.Lerp(0,172,Mathf.Clamp01((clock-.7f)*2)):defend?0:13,-9*(defend?tilt:0));
        bear.Pose(defend?Mathf.Abs(axis):Mathf.Clamp01(gap.magnitude*2),true,0,real);
        for(int i=0;i<stage.dots.Length;i++)
        {
            float t=(i+1f)/stage.dots.Length*.97f;
            stage.dots[i].gameObject.SetActive(aiming);
            stage.dots[i].localPosition=Point(t);
            stage.dots[i].localScale=V.one*Mathf.Lerp(.24f,.42f,t)*(1+.25f*Mathf.Sin(Time.time*9-i*.8f));
        }
        stage.dotGlow.SetColor("_Color",mega&&hold>0?new Color(2.2f,.9f,.2f):new Color(.45f,1.7f,1.3f));
        stage.reticle.gameObject.SetActive(aiming);
        stage.reticle.localPosition=to-V.forward*.75f;
        stage.reticle.localScale=V.one*(1.15f-.25f*held);
        stage.ball.gameObject.SetActive(mode!=Mode.Won || clock<.5f);
        float danger=!GoldBall && defend?mode==Mode.WindUp?.35f+.35f*Mathf.Abs(Mathf.Sin(Time.time*14)):.8f:0;
        stage.lane.gameObject.SetActive(danger>0);
        stage.lane.localPosition=new(lane,.035f,.4f);
        stage.laneGlow.SetColor("_Color",new Color(1.4f,.10f,.42f)*danger);
        bool ring=GoldBall && mode is Mode.WindUp or Mode.Incoming && GoldBall;
        stage.counter.gameObject.SetActive(ring);
        stage.counterOuter.gameObject.SetActive(ring && mode==Mode.Incoming);
        stage.counter.localPosition=new(lateral,.05f,1.6f);
        stage.counterOuter.localPosition=new(lateral,.06f,1.6f);
        stage.counterOuter.localScale=V.one*Mathf.Clamp(1+(p.z-2.7f)*.28f,.5f,4);
        stage.counterGlow.SetColor("_Color",Window?new Color(.5f,2.2f,1.2f):new Color(1.5f,.95f,.22f));
        // 鏡頭跟著球推進，擊中時震動。
        shake=Mathf.MoveTowards(shake,0,real*1.5f);
        float push=mode is Mode.Shot or Mode.Return?Mathf.Clamp01(clock/.5f):0;
        V want=Eye+new V(lateral*.45f,0,2.4f*push), look=new V(lateral*.25f,1.35f,9);
        if(mode is Mode.Shot or Mode.Return) look=V.Lerp(look,p,.30f*push);
        float fov=44-5*push-3*held;
        if(mode==Mode.Won && clock>.7f) { want=new V(1.5f,1.75f,-1.6f); look=new V(-.1f,1.55f,6.2f); fov=46; }
        view.transform.localPosition=V.Lerp(view.transform.localPosition,want,1-Mathf.Exp(-(mode==Mode.Won?2.6f:8)*real));
        aimAt=V.Lerp(aimAt,look,1-Mathf.Exp(-7*real));
        V jitter=new V(Mathf.PerlinNoise(Time.time*31,0)-.5f,Mathf.PerlinNoise(0,Time.time*31)-.5f,0)*shake;
        view.transform.localRotation=Quaternion.LookRotation(aimAt+jitter*2.2f-view.transform.localPosition);
        view.fieldOfView=Mathf.Lerp(view.fieldOfView,fov,1-Mathf.Exp(-9*real));
        crowd.volume=.04f+.16f*Mathf.Clamp01(stage.excite);

        powerFrame.gameObject.SetActive(aiming);
        powerFrame.localScale=V.one*(.62f+.10f*held);
        power.rectTransform.sizeDelta=new(Mathf.Max(0,370*charge/Full),16);
        power.enabled=charge>.04f;
        power.color=mega?new Color(1,.55f,.15f):mint;
        powerSweet.color=new Color(1,.42f,.10f,.45f+.3f*Mathf.Sin(Time.time*7));
        stunFrame.gameObject.SetActive(phase==2 && stun>0 && mode!=Mode.Won);
        stunBar.rectTransform.sizeDelta=new(288*Mathf.Clamp01(stun/(Rage?5.2f:4.6f)),12);
        for(int i=0;i<3;i++)
        {
            hearts[i].color=i<lives?pink:new Color(.32f,.28f,.48f,.8f);
            hearts[i].rectTransform.localScale=V.one*(i<lives?1+.06f*Mathf.Sin(Time.time*5+i):.85f);
            bool left=phase<2?!broken[i]:i<hp;
            pips[i].color=left?(phase<2?new Color(.78f,.48f,1):pink):new Color(.32f,.28f,.48f,.8f);
            pips[i].rectTransform.localScale=V.one*(left?1:.82f);
        }
        stage.board.text=mode==Mode.Won?"破防成功":phase==0?"曲球破防":phase==1?"企鵝人牆":stun>0?"暈眩！":GoldBall&&defend?"反擊！":$"守門員\n<size=70%>剩 {hp} 球</size>";
        stage.board.color=Color.Lerp(gold,Color.white,.35f*Mathf.Abs(Mathf.Sin(Time.time*(2+stage.excite*9))));
        hud.Tick(real);
    }
    V aimAt=new(0,1.35f,9);

    public void ExitLevel() => Finish(mode==Mode.Won);
    void Finish(bool clear)
    {
        if(ended) return;
        ended=true;
        if(clear) OnLevelCleared?.Invoke(); else OnLevelExited?.Invoke();
        done?.Invoke(clear);
    }

    void OnDestroy() { foreach(var c in clips.Values) Destroy(c); }
}
}
