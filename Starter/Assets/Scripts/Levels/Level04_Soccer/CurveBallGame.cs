using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using V = UnityEngine.Vector3;

namespace MingChuan.Level04_Soccer
{
public sealed partial class CurveBallGame : MonoBehaviour
{
    enum Mode { Aim, Shot, Ready, Incoming, Return, Lost, Won }
    Mode mode;
    public event Action OnLevelCleared, OnLevelExited;
    Action<bool> done;
    Camera view;
    AudioSource sound;
    AudioClip kick;
    static TMP_FontAsset font;
    TMP_Text score, help;
    Transform lights, wall, keeper, ball, mark, ring, target, turf;
    readonly Transform[] boards = new Transform[3];
    readonly LineRenderer[] dots = new LineRenderer[12];
    readonly List<Transform> rain = new();
    readonly Dictionary<int,Material> palette = new();
    int phase, hp, lives, volley, remaining;
    float elapsed, clock, lateral, lane, charge, bend, stun, immunity, noticeTime;
    string notice;
    bool wind, ended;
    V from, control, to;
    const int White=0xfff9de, Gold=0xffca42, Violet=0xac43ee, Ink=0x231944, Mint=0x51ffd2;
    static readonly V Eye = new(0,3.15f,-4.9f);
    bool Rage => hp == 1;
    bool GoldBall => volley == 2;
    bool Window => GoldBall && ball.localPosition.z >= 1.5f && ball.localPosition.z <= 3.8f;

    public void Begin(Action<bool> finish)
    {
        done=finish;
        BuildArena();
        var canvas=new GameObject("Match",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
        canvas.transform.SetParent(transform,false);
        canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.GetComponent<Canvas>().sortingOrder=500;
        var scaler=canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1280,720);
        scaler.matchWidthOrHeight=1;
        if(!font) font=TMP_FontAsset.CreateFontAsset("Microsoft JhengHei","Regular",60);
        score=Label(canvas.transform,300);
        help=Label(canvas.transform,-300);
        sound=gameObject.AddComponent<AudioSource>();
        kick=AudioClip.Create("Kick",4800,1,24000,false);
        var data=new float[4800];
        for(int i=0;i<data.Length;i++) data[i]=Mathf.Sin(i*.106f)*Mathf.Exp(-i*.0011f)*.42f;
        kick.SetData(data,0);
        StartLevel();
    }

    public void StartLevel() => ResetMatch(0);
    public void RetryLevel() => ResetMatch(1);
    void ResetMatch(int stage)
    {
        phase=stage;
        lives=hp=remaining=3;
        volley=0;
        lateral=stun=elapsed=immunity=noticeTime=0;
        turf.gameObject.SetActive(false);
        lights.gameObject.SetActive(false);
        foreach(var board in boards) board.gameObject.SetActive(true);
        Aim();
    }
    void Aim()
    {
        mode=Mode.Aim;
        charge=bend=0;
        ball.GetComponent<Renderer>().sharedMaterial=footballPrint;
    }
    void Cue(string msg,float pitch)
    {
        notice=msg;
        noticeTime=.8f;
        sound.pitch=pitch;
        sound.PlayOneShot(kick);
    }
    V Point(float t) => (1-t)*(1-t)*from+2*t*(1-t)*control+t*t*to;

    void Shoot(Mouse mouse,float axis,float dt)
    {
        if(mouse==null) return;
        Ray ray=view.ScreenPointToRay(mouse.position.ReadValue());
        V aim=transform.InverseTransformPoint(ray.GetPoint((transform.position.z+15.55f-ray.origin.z)/ray.direction.z));
        to=new(Mathf.Clamp(aim.x,-3.68f,3.68f),Mathf.Clamp(aim.y,.15f,3.1f),15.55f);
        target.localPosition=to-V.forward*.25f;
        from=ball.localPosition=new(lateral,.35f,1.2f);
        if(mouse.leftButton.isPressed)
        {
            charge=Mathf.Min(1.2f,charge+dt);
            bend=Mathf.Clamp(bend+axis*6*dt,-4.2f,4.2f);
        }
        control=(from+to)*.5f+new V(bend*(wind&&bend<0?1.1f:1),charge,0);
        for(int i=0;i<12;i++)
        {
            dots[i].SetPosition(0,Point(i/12f));
            dots[i].SetPosition(1,Point((i+.62f)/12));
        }
        if(!mouse.leftButton.wasReleasedThisFrame) return;
        if(charge<.2f) { charge=0; Cue("按住左鍵至少 0.2 秒",.7f); return; }
        mode=Mode.Shot;
        clock=0;
        Cue("射門！",1);
    }

    void Flight(float dt)
    {
        clock+=dt;
        V old=ball.position;
        ball.localPosition=Point(Mathf.Min(1,clock/.65f));
        ball.Rotate(800*dt,500*dt,0);
        Physics.SyncTransforms();
        if(Physics.Linecast(old,ball.position,out var hit))
        {
            if(hit.transform.IsChildOf(wall)) { Cue("人牆擋下！",.55f); Aim(); return; }
            if(phase<2 && Array.IndexOf(boards,hit.transform)>=0)
            {
                hit.transform.gameObject.SetActive(false);
                Cue("擊破！",1.8f);
                if(--remaining==0)
                {
                    phase++;
                    remaining=3;
                    if(phase==2) { Ready(); return; }
                    foreach(var plank in boards) plank.gameObject.SetActive(true);
                }
                Aim();
                return;
            }
        }
        if(clock<.65f) return;
        if(phase<2) { Aim(); return; }
        if(--hp>0) { Cue("破網！",2); Ready(); return; }
        mode=Mode.Won;
        clock=0;
        turf.gameObject.SetActive(true);
        lights.gameObject.SetActive(true);
        Cue("淨化成功",2.5f);
    }

    void Ready()
    {
        mode=Mode.Ready;
        stun=0;
        clock=1;
    }
    void Defend(float axis,bool kickNow,float dt)
    {
        if(!GoldBall) lateral=Mathf.Clamp(lateral+axis*dt*5,-2.2f,2.2f);
        if(mode==Mode.Ready)
        {
            if((clock-=dt)>0) return;
            lane=lateral;
            mode=Mode.Incoming;
            ball.localPosition=new(0,1,14);
            ball.GetComponent<Renderer>().sharedMaterial=Paint(GoldBall?Gold:Violet);
            Cue(GoldBall?"金球來了！":"紫球！",GoldBall?2:.7f);
        }
        float z=ball.localPosition.z-dt*(Rage?10:8);
        ball.localPosition=new(lane*Mathf.Clamp01((14-z)/10),.65f,z);
        if(Window && kickNow)
        {
            mode=Mode.Return;
            clock=-.08f;
            from=ball.localPosition;
            to=new(0,1.6f,15);
            control=(from+to)*.5f;
            Cue("完美反擊！",2.3f);
        }
        else if(z<=.4f)
        {
            if(!GoldBall && Mathf.Abs(lateral-lane)<.65f && immunity<=0)
            {
                immunity=1.2f;
                Cue("受擊！",.4f);
                if(--lives==0) { mode=Mode.Lost; return; }
            }
            volley=(volley+1)%3;
            Ready();
        }
    }

    void Update()
    {
        if(ended) return;
        var k=Keyboard.current;
        var mouse=Mouse.current;
        if(k?.escapeKey.wasPressedThisFrame==true) { ExitLevel(); return; }
        if(mode!=Mode.Won && k?.rKey.wasPressedThisFrame==true) RetryLevel();
        float dt=Time.deltaTime;
        elapsed+=dt;
        noticeTime-=dt;
        immunity-=dt;
        float axis=(k?.dKey.isPressed==true?1:0)-(k?.aKey.isPressed==true?1:0);
        wall.gameObject.SetActive(phase==1 || Rage);
        wall.localPosition=new(Mathf.PingPong(elapsed*2.4f,6)-3,0,9.5f);
        keeper.gameObject.SetActive(phase==2&&hp>0);
        keeper.localRotation=Quaternion.Euler(0,0,stun>0?75:0);
        foreach(var drop in rain)
        {
            V p=drop.localPosition;
            p.y=Mathf.Repeat(p.y-dt*6,7);
            drop.localPosition=p;
        }
        view.transform.localPosition=Eye;
        switch(mode)
        {
            case Mode.Aim:
                if(phase==2 && (stun-=dt)<=0) { Ready(); break; }
                Shoot(mouse,axis,dt);
                break;
            case Mode.Shot: Flight(dt); break;
            case Mode.Ready:
            case Mode.Incoming:
                Defend(axis,k?.spaceKey.wasPressedThisFrame==true||mouse?.leftButton.wasPressedThisFrame==true,dt);
                break;
            case Mode.Return:
                clock+=dt;
                if(clock<0) view.transform.localPosition+=V.right*.045f*Mathf.Sin(clock*180);
                ball.localPosition=Point(Mathf.Clamp01(clock/.36f));
                if(clock>=.36f) { volley=0; stun=4.5f; Aim(); }
                break;
            case Mode.Won:
                clock+=dt;
                turf.localScale=new(42*Mathf.Clamp01(clock/1.5f),.01f,50);
                ball.Rotate(0,clock<.4f?60*dt:550*dt,0);
                if(clock>=3) { Finish(true); return; }
                break;
        }
        ball.gameObject.SetActive(mode!=Mode.Ready);
        AnimatePitch();
        mark.localPosition=new(lateral,.08f,.48f);
        ring.localPosition=new(lateral,.06f,2.65f);
        ring.gameObject.SetActive(GoldBall && mode==Mode.Incoming);
        target.gameObject.SetActive(mode==Mode.Aim);
        foreach(var dot in dots) dot.enabled=mode==Mode.Aim;
        string progress=phase<2?$"{(phase==0?"教學・木板":"人牆・護盾")}  {3-remaining} / 3":$"{(Rage?"狂暴":"守門員")}  HP {hp}    生命 {lives}";
        score.text=$"<color=#FFCC61>04   曲球破防</color>     /     {progress}     /     <size=19>R 重試    Esc 離開</size>"+(wind?"\n龜山側風輔助：左彎弧度 +10%":"");
        string tip=mode switch
        {
            Mode.Won=>"中央足球場已淨化！",
            Mode.Lost=>"挑戰失敗   按 R 重試",
            Mode.Return=>"反擊成功！準備射門",
            Mode.Ready or Mode.Incoming=>GoldBall?(Window?"現在！按空白鍵反擊":"金球進入金環時，按空白鍵或左鍵反擊"):"紫球瞄準你時，用 A / D 左右閃避",
            _=>(phase==2?$"暈眩 {stun:F1} 秒！射進球門":"瞄準紫色目標")+$"   按住左鍵蓄力 {charge:F1} 秒   A / D 調弧線   放開射門"
        };
        help.text=(noticeTime>0?notice:"")+"\n"+tip;
    }

    public void ExitLevel() => Finish(false);
    void Finish(bool clear)
    {
        if(ended) return;
        ended=true;
        if(clear) OnLevelCleared?.Invoke(); else OnLevelExited?.Invoke();
        done?.Invoke(clear);
    }

    void OnDestroy()
    {
        foreach(var print in prints) Destroy(print);
        foreach(var ink in inks) Destroy(ink);
        if(meter) Destroy(meter.sprite);
        foreach(var material in palette.Values) Destroy(material);
        if(kick) Destroy(kick);
    }
}
}
