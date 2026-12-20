using System;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MingChuan.Level05_Gym
{
public sealed class GymPalaceManager : MonoBehaviour
{
    public event Action OnLevelCleared, OnLevelExited;
    Action<bool> done;
    GymCourseBuilder course;
    GymParkourMotor runner;
    TMP_Text status, hint, message;
    Sprite plaque;
    AudioSource speaker;
    readonly AudioClip[] sounds = new AudioClip[5];
    readonly bool[] scored = new bool[3];
    int checkpoint, points;
    float resetAt, winAt, noticeUntil;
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
        var player=new GameObject("Relay");
        player.transform.SetParent(transform,false);
        runner=player.AddComponent<GymParkourMotor>();
        speaker=gameObject.AddComponent<AudioSource>();
        sounds[0]=PaperChime.Make("Bounce",.32f,false,330,554,880);
        sounds[1]=PaperChime.Make("Net",.28f,true,1320,1760,2093);
        sounds[2]=PaperChime.Make("Crack",.23f,true,180,100,65);
        sounds[3]=PaperChime.Make("Flag",.42f,false,659,988,1318);
        sounds[4]=PaperChime.Make("Victory",1.45f,false,523,659,784,1046,1318);
        runner.Bounced=super=>{
            speaker.PlayOneShot(sounds[0]);
            if(super) Notice("超級彈跳　＋25%",.55f);
        };
        Hud();
        RetryLevel();
        if(WeatherRules.Current.rain) Notice("室外濕滑，還好室內有冷氣！",3);
    }

    void Hud()
    {
        var canvas=new GameObject("Relay HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
        canvas.transform.SetParent(transform,false);
        var c=canvas.GetComponent<Canvas>();
        c.renderMode=RenderMode.ScreenSpaceOverlay;
        c.sortingOrder=500;
        var scaler=canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new(1280,720);
        scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var font=CampusZoneRegistry.Instance.Font;
        var tile=new Texture2D(64,64,TextureFormat.RGBA32,false);
        for(int j=0;j<64;j++)
            for(int i=0;i<64;i++)
            {
                float r=Vector2.Distance(new(i,j),new(31.5f,31.5f));
                Color color=r>31?Color.clear:r>28?Color.white:r>25?new Color32(42,89,118,255):
                    j>=32?new Color32(255,252,234,248):new Color32(249,234,201,248);
                tile.SetPixel(i,j,color);
            }
        tile.Apply();
        plaque=Sprite.Create(tile,new(0,0,64,64),new(.5f,.5f),100,0,SpriteMeshType.FullRect,new(30,30,30,30));
        TMP_Text Label(float y,float width,int size,Color color)
        {
            var bar=new GameObject("Strip",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            bar.transform.SetParent(canvas.transform,false);
            bar.rectTransform.sizeDelta=new(width,size+28);
            bar.rectTransform.anchoredPosition=new(0,y);
            bar.sprite=plaque;
            bar.type=Image.Type.Sliced;
            var drop=bar.gameObject.AddComponent<Shadow>();
            drop.effectColor=new Color32(19,36,64,130);
            drop.effectDistance=new(0,-4);
            var t=new GameObject("Label",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.transform.SetParent(bar.transform,false);
            t.rectTransform.sizeDelta=bar.rectTransform.sizeDelta;
            t.alignment=TextAlignmentOptions.Center;
            t.font=font;
            t.fontSize=size;
            t.color=color;
            t.fontStyle=FontStyles.Bold;
            return t;
        }
        status=Label(293,292,24,new Color32(34,66,108,255));
        var panel=(RectTransform)status.transform.parent;
        panel.sizeDelta=status.rectTransform.sizeDelta=new(292,96);
        panel.anchoredPosition=new(-472,293);
        hint=Label(-310,940,23,new Color32(34,66,108,255));
        message=Label(0,440,23,new Color32(165,57,20,255));
        ((RectTransform)message.transform.parent).anchoredPosition=new(397,309);
        message.transform.parent.gameObject.SetActive(false);
    }

    void Notice(string text,float duration=1.1f)
    {
        noticeUntil=Time.time+duration;
        message.text=text;
        message.transform.parent.gameObject.SetActive(true);
    }

    public void RetryLevel()
    {
        if(ended || winAt>0) return;
        resetAt=noticeUntil=0;
        finalRing=false;
        foreach(var d in course.decks) d.ResetPlatform();
        runner.TeleportToCheckpoint(course.flags[checkpoint]);
        Cursor.lockState=CursorLockMode.Locked;
        Cursor.visible=false;
    }

    void Update()
    {
        if(ended) return;
        var k=Keyboard.current;
        if(k!=null && k.escapeKey.wasPressedThisFrame) { Complete(winAt>0); return; }
        course.Animate(winAt>0 ? Time.time-winAt : -1);
        if(winAt>0)
        {
            if(Time.time-winAt>=3) Complete(true);
            return;
        }
        if(k!=null && k.rKey.wasPressedThisFrame) RetryLevel();
        if(resetAt>0)
        {
            if(Time.time>=resetAt) RetryLevel();
            return;
        }
        if(Time.time>=noticeUntil && message.transform.parent.gameObject.activeSelf)
            message.transform.parent.gameObject.SetActive(false);
        float dt=Time.deltaTime;
        foreach(var d in course.decks)
            if(d.Tick(dt)) speaker.PlayOneShot(sounds[2],.55f);
        Physics.SyncTransforms();
        Vector3 before=runner.transform.localPosition;
        runner.Tick(dt);
        Vector3 p=runner.transform.localPosition;
        if(p.y<=0 || Mathf.Abs(p.x)>10 || p.z < -4 || p.z>103)
        {
            resetAt=Time.time+.35f;
            Notice("跌入紫霧　・　回到旗幟",.35f);
            return;
        }
        if(checkpoint<3 && runner.Ground && (checkpoint!=1 || points==3))
        {
            Vector3 offset=p-course.flags[checkpoint+1].localPosition;
            if(Mathf.Abs(offset.y)<.25f && Mathf.Abs(offset.z)<3.5f)
            {
                checkpoint++;
                speaker.PlayOneShot(sounds[3]);
                Notice("接力旗　"+checkpoint+"　已記錄");
            }
        }
        for(int i=0;i<4;i++)
        {
            Vector3 center=course.rings[i].localPosition;
            if(before.z>=center.z || p.z<center.z || runner.Ground) continue;
            Vector3 chest=Vector3.Lerp(before,p,(center.z-before.z)/(p.z-before.z))+Vector3.up;
            if(Vector3.Distance(chest,center)>(i==3?3.1f:2.25f)) continue;
            if(i==3) finalRing=checkpoint==3;
            else
            {
                if(!scored[i]) { scored[i]=true; points++; }
                course.lift.unlocked=points==3;
                runner.Accelerate();
            }
            course.Score(i);
            speaker.PlayOneShot(sounds[1]);
            Notice(i==3 ? "碰到橘色計分板！" : points==3 ? "三環完成　・　升降台啟動" : "穿環　"+points+" / 3",.8f);
        }
        status.text=$"<color=#bc411b>05</color>　體育館　{p.y:F1} m\n旗幟 {checkpoint}/3　穿環 <color=#bc411b>{points}/3</color>";
        hint.text=checkpoint switch {
            0=>"WASD 移動　滑鼠轉向　空白鍵跳躍　橘墊自動彈跳　V 視角　R 回旗幟　Esc 離開",
            1 when p.z>=40=>points<3 ? "還有漏掉的環！按 R 回旗幟補穿，已得分的環會保留" : "站在金色升降台，升到頂再往前走",
            1=>"對準金環向前跑　落地前輕按空白鍵可超跳　R 回旗幟",
            2=>"紫橋踩上 0.9 秒後崩塌　空白鍵跳過間隙，瞄準藍色移動台　R 回旗幟",
            _=>"直衝金色彈簧，穿過巨環後在空中撞擊 05 計分板！"
        };
        Vector3 hit=p+Vector3.up-course.finish.localPosition;
        if(finalRing && !runner.Ground && hit.z>=-.8f && hit.z<.6f && Mathf.Abs(hit.x)<4 && Mathf.Abs(hit.y)<2.5f)
        {
            winAt=Time.time;
            speaker.PlayOneShot(sounds[4]);
            course.ClearPurpleFogFloor();
            runner.TeleportToCheckpoint(course.finish);
            runner.transform.localPosition=new(0,10,103);
            runner.transform.localRotation=Quaternion.Euler(0,180,0);
            runner.GetComponent<GymRunnerView>().celebrating=true;
            course.finish.gameObject.SetActive(false);
            status.text="<color=#bc411b>05</color>　體育館\n旗幟 3/3　穿環 3/3";
            Notice("接力完成　・　體育館已淨化",3);
            hint.text="紫霧散去，準備返回校園";
        }
    }

    public void ExitLevel()=>Complete(winAt>0);
    void Complete(bool won)
    {
        if(ended) return;
        ended=true;
        if(won) OnLevelCleared?.Invoke(); else OnLevelExited?.Invoke();
        done?.Invoke(won);
    }

    void OnDestroy()
    {
        foreach(var clip in sounds) if(clip) Destroy(clip);
        if(plaque) { Destroy(plaque.texture); Destroy(plaque); }
    }
}
}
