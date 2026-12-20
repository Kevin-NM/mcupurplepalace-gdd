using UnityEngine;
using System.Collections.Generic;
using TMPro;
using UnityEngine.InputSystem;
namespace MingChuan.Level17_FinalBoss
{
public sealed class FogBossGame : MonoBehaviour
{
    public event System.Action OnLevelCleared, OnLevelExited;
    public TMP_FontAsset font;
    System.Action<bool> finish;
    FinalBossEntity boss;
    BossAttackSpawner attacks;
    BossArenaInteractables arena;
    Transform eye;
    TMP_Text status, hint, aim, sign;
    RectTransform hpBar;
    readonly UnityEngine.UI.Image[] pips=new UnityEngine.UI.Image[5];
    int phase, health, hits;
    float yaw, pitch, jump, time, immunity, stun, charge, finale;
    bool active, wet;
    CursorLockMode oldLock;
    bool oldVisible;

    public void Begin(System.Action<bool> callback)
    {
        finish=callback;
        StartLevel();
    }

    public void StartLevel()
    {
        if(boss!=null) return;
        oldLock=Cursor.lockState;
        oldVisible=Cursor.visible;
        Cursor.lockState=CursorLockMode.Locked;
        Cursor.visible=false;
        transform.position=new(0,1000,0);
        boss=new FinalBossEntity(transform);
        attacks=new BossAttackSpawner(boss);
        var registry=MingChuan.CampusCore.CampusZoneRegistry.Instance;
        arena=new BossArenaInteractables(boss, registry ? registry.GetPurifiedCount() : 5);
        eye=boss.Group("廣場視角",Vector3.zero);
        var cam=eye.gameObject.AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color(.29f,.19f,.48f);
        cam.farClipPlane=50;
        cam.nearClipPlane=.05f;
        cam.fieldOfView=75;
        var weather=WeatherRuleHub.Instance?.Latest;
        wet=weather!=null && (weather.humidity>=90 || weather.weather?.Contains("雨")==true);
        BuildHud();
        active=true;
        phase=1;
        RetryLevel();
    }

    void BuildHud()
    {
        var canvas=new GameObject("正門戰況",typeof(Canvas)).GetComponent<Canvas>();
        canvas.transform.SetParent(transform,false);
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=1000;
        var scale=canvas.gameObject.AddComponent<UnityEngine.UI.CanvasScaler>();
        scale.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution=new Vector2(1280,720);
        scale.screenMatchMode=UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;
        if(!font)
        {
            foreach(var sample in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
                if(sample.font && sample.font.HasCharacter('學',false,true))
                {
                    font=sample.font;
                    break;
                }
        }
        TMP_Text Label(float y,int size)
        {
            var rect=new GameObject("提示",typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(canvas.transform,false);
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,y);
            rect.sizeDelta=new Vector2(1250,110);
            var label=rect.gameObject.AddComponent<TextMeshProUGUI>();
            if(font) label.font=font;
            label.fontSize=size;
            label.alignment=TextAlignmentOptions.Center;
            label.raycastTarget=false;
            return label;
        }
        UnityEngine.UI.Image Panel(float x,float y,float w,float h,Color c)
        {
            var p=new GameObject("Ribbon",typeof(RectTransform)).AddComponent<UnityEngine.UI.Image>();
            p.transform.SetParent(canvas.transform,false);
            p.rectTransform.anchoredPosition=new(x,y);
            p.rectTransform.sizeDelta=new(w,h);
            p.color=c;
            p.raycastTarget=false;
            return p;
        }
        Color dark=new Color32(25,16,54,230);
        Panel(0,309,590,72,dark);
        Panel(0,280,560,8,new Color32(74,45,93,255));
        hpBar=Panel(-280,280,560,8,FinalBossEntity.Gold).rectTransform;
        hpBar.pivot=new(0,.5f);
        Panel(-482,309,220,56,dark);
        for(int i=0;i<5;i++)
        {
            pips[i]=Panel(-562+i*40,309,21,21,Color.white);
            pips[i].transform.localRotation=Quaternion.Euler(0,0,45);
        }
        Panel(0,-297,800,79,dark);
        Panel(-398,-297,6,79,FinalBossEntity.Gold);
        status=Label(.5f,24);
        status.rectTransform.anchoredPosition=new(0,315);
        hint=Label(.5f,23);
        hint.rectTransform.anchoredPosition=new(0,-297);
        aim=Label(.5f,38);
        sign=boss.Group("正門校名",new(0,10,19.38f)).gameObject.AddComponent<TextMeshPro>();
        if(font) sign.font=font;
        sign.text="銘　傳　大　學";
        sign.alignment=TextAlignmentOptions.Center;
        sign.fontSize=7;
        sign.color=new Color(.98f,.83f,.53f);
    }

    public void RetryLevel()
    {
        health=5;
        ResetPhase();
    }

    void ResetPhase()
    {
        attacks.Reset();
        arena.Reset(phase);
        boss.StopCharge();
        hits=0;
        jump=time=immunity=stun=charge=finale=yaw=0;
        pitch=-12;
        eye.localPosition=new(0,1.6f,1.5f);
        eye.localRotation=Quaternion.Euler(pitch,yaw,0);
        boss.Tick(0,1,phase==2,false,phase);
    }

    void Damage()
    {
        if(immunity>0) return;
        health--;
        if(health>=0 && health<pips.Length) pips[health].color=new Color32(86,63,113,255);
        immunity=1.3f;
        boss.Sound(0);
    }

    void Move(Keyboard keys, Mouse mouse,float dt)
    {
        Vector2 look=mouse.delta.ReadValue()*.12f;
        yaw+=look.x;
        pitch=Mathf.Clamp(pitch-look.y,-80,80);
        eye.localRotation=Quaternion.Euler(pitch,yaw,0);
        var dir=new Vector3(keys.dKey.ReadValue()-keys.aKey.ReadValue(),0,
            keys.wKey.ReadValue()-keys.sKey.ReadValue());
        var p=eye.localPosition+Quaternion.Euler(0,yaw,0)*dir.normalized*(6*dt);
        if(keys.spaceKey.wasPressedThisFrame && p.y<=1.601f) jump=7;
        jump-=18*dt;
        p.y=Mathf.Max(1.6f,p.y+jump*dt);
        if(p.y<=1.6f) jump=0;
        eye.localPosition=new(Mathf.Clamp(p.x,-10,10),p.y,Mathf.Clamp(p.z,0,12.5f));
    }

    void Update()
    {
        if(!active) return;
        var keys=Keyboard.current;
        var mouse=Mouse.current;
        float dt=Time.deltaTime;
        if(finale>0)
        {
            float last=finale;
            finale+=dt;
            if(last<1 && finale>=1)
            {
                boss.Sound(4);
                sign.color=FinalBossEntity.Plum;
                boss.Tick(time,dt,false,false,4);
                hint.text="紫霧散去，正門重現金光！";
            }
            arena.Celebrate(finale);
            if(finale>=3.6f) Finish(true);
            return;
        }
        if(keys==null || mouse==null) return;
        if(keys.escapeKey.wasPressedThisFrame) { ExitLevel(); return; }
        if(keys.rKey.wasPressedThisFrame) RetryLevel();
        if(health<=0) { hint.text="再試一次！  R   重戰本階段     /     Esc   返校"; return; }
        if(!arena.Mounted) Move(keys,mouse,dt);
        time+=dt;
        immunity-=dt;
        bool click=mouse.leftButton.wasPressedThisFrame;
        bool use=keys.eKey.wasPressedThisFrame;
        if(!arena.Exposed && attacks.Tick(phase,dt,eye,click,Damage)) hits++;
        if(health<=0)
        {
            status.text="生命 0 / 5";
            aim.text="";
            return;
        }
        boss.Tick(time,dt,phase==2 && !arena.Exposed,arena.Exposed,phase);
        aim.text=attacks.Ready ? "<color=#7C186E>+</color>" : arena.Exposed ? "<color=#311443>+</color>" : "+";
        status.color=immunity>.9f ? Color.red : Color.white;
        int hp=phase==1 ? 100-17*hits : phase==2 ? 66-hits*33/5 : 33;
        hpBar.localScale=new(hp*.01f,1,1);
        for(int i=0;i<pips.Length;i++)
            pips[i].color=i<health?new Color32(255,102,143,255):new Color32(86,63,113,255);
        status.text=$"<color=#FFC956>17</color>   期中期末巨獸    /    第 {phase} 階段    {hp}%\n<size=16>WASD 移動    空白鍵跳躍    滑鼠瞄準    R 重試    Esc 返校</size>";
        if(phase==1)
        {
            hint.text=attacks.Ready ? "左鍵！反彈金球" : $"跳過紫環、閃開紫球   /   瞄準 5 公尺內的金球按左鍵反彈   {hits} / 2";
            if(hits==2)
            {
                phase=2;
                health=Mathf.Min(5,health+2);
                ResetPhase();
            }
        }
        else if(phase==2)
        {
            if(!arena.Exposed)
            {
                hint.text=arena.Interact(eye.position,use,time,attacks);
                if(wet && time<4) hint.text+="\n「連龜山的天氣都在幫我起霧！」";
                if(arena.Exposed) stun=6;
            }
            else
            {
                stun-=dt;
                var delta=boss.Target-eye.position;
                if(click && Vector3.Dot(delta,eye.forward)>0 && Vector3.Cross(delta,eye.forward).magnitude<1.2f)
                {
                    hits++;
                    boss.Sound(1);
                }
                hint.text=$"瞄準金色核心，左鍵連射   {hits} / 5    剩餘 {stun:F1} 秒";
                if(hits==5) { phase=3; RetryLevel(); }
                else if(stun<=0) arena.Reset(phase);
            }
        }
        else if(!arena.Mounted) hint.text=arena.Interact(eye.position,use,time,attacks);
        else
        {
            eye.localPosition=new(0,2,5);
            eye.LookAt(boss.Target);
            if(mouse.leftButton.isPressed)
            {
                if(charge==0) boss.Sound(3);
                charge+=dt;
            }
            else if(charge>0) { charge=0; boss.StopCharge(); }
            hint.text=$"按住左鍵集氣   {Mathf.Min(100,(int)(charge*40))}%";
            if(charge>=2.5f)
            {
                finale=.001f;
                hpBar.localScale=Vector3.zero;
                status.text=aim.text="";
                hint.text="七彩紙飛機，發射！";
            }
        }
    }

    public void ExitLevel() => Finish(false);
    void Finish(bool won)
    {
        if(!active) return;
        active=false;
        Cursor.lockState=oldLock;
        Cursor.visible=oldVisible;
        gameObject.SetActive(false);
        if(won) OnLevelCleared?.Invoke();
        else OnLevelExited?.Invoke();
        finish?.Invoke(won);
    }
    void OnDestroy()
    {
        if(active) { Cursor.lockState=oldLock; Cursor.visible=oldVisible; }
        boss?.Dispose();
    }
}
}
