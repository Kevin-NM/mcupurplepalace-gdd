using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;


namespace MingChuan.Level14_Garden
{
public sealed partial class SeasonGardenGame : MonoBehaviour
{
    public event Action OnLevelCleared, OnLevelExited;
    public TMP_FontAsset font;
    Action<bool> callback;
    readonly Dictionary<string, Material> paints = new();
    readonly AudioClip[] notes = new AudioClip[5];
    readonly Transform[] flowers = new Transform[4], rain = new Transform[80];
    readonly Vector3[] targets = { new(7,3,5), new(0,.2f,8), new(8,0,13), new(0,3.8f,15) };
    readonly string[] colors = { "FF91B7","62DC99","FF913C","BBEAFF" };
    readonly string[] skies = { "B8E4F5","83D8EF","FFDDA7","C4D6F6" };
    Camera eye;
    AudioSource sound;
    TMP_Text hud;
    Transform stairs, ice, lift, leaves, gate, water;
    Material canopy;
    Vector3 feet;
    float yaw, pitch, vy, height, changed, wet, ending, beat;
    int season, collected;
    bool grounded, opened, riding, running, ownsFont;
    Light glow;

    public void Begin(Action<bool> finish)
    {
        callback = finish;
        StartLevel();
    }

    public void StartLevel()
    {
        if (eye) return;
        transform.position = new Vector3(2400,200,0);
        eye = Group("Garden view",Vector3.zero).gameObject.AddComponent<Camera>();
        eye.clearFlags = CameraClearFlags.SolidColor;
        eye.nearClipPlane = .04f;
        eye.farClipPlane = 55;
        eye.fieldOfView = 72;
        sound = gameObject.AddComponent<AudioSource>();
        for (int i=0;i<5;i++)
        {
            int f = new[]{440,523,392,330,660}[i];
            notes[i] = PaperChime.Make("Garden",.85f,false,f,f*5/4,f*3/2,f*2);
        }
        glow = Group("Season lantern",new Vector3(0,8,9)).gameObject.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.range = 22;
        glow.intensity = 28;
        BuildGarden();
        BuildHud();
        var hub = FindFirstObjectByType<WeatherRuleHub>();
        float temp = hub ? hub.Latest.temperature : float.NaN;
        Switch(temp >= 30 ? 1 : temp < 16 ? 3 : 0);
        RetryLevel();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        running = true;
    }

    void Switch(int next)
    {
        season = next;
        changed = Time.time;
        eye.backgroundColor = Tint(skies[next]);
        glow.color = Tint(skies[next]);
        canopy.SetColor("_BaseColor",Tint(colors[next]));
        paints["FFC9CA"].SetColor("_BaseColor",Tint(colors[next])*.72f);
        paints["A9C579"].SetColor("_BaseColor",Tint(new[]{"94C77F","63B579","D4AD65","D8E9F6"}[next]));
        ice.gameObject.SetActive(next==3);
        stairs.gameObject.SetActive(next==0);
        leaves.gameObject.SetActive(next!=2 && !opened);
        riding = next==1 && grounded && OnStone(feet) && Mathf.Abs(feet.y-.3f)<.05f;
        sound.PlayOneShot(notes[next]);
    }

    static bool OnStone(Vector3 p) => Mathf.Abs(p.x)<=1.2f && Mathf.Abs(p.z-11.5f)<=1.2f;
    static bool Pond(Vector3 p) => Mathf.Abs(p.x)<6 && p.z>6;
    float Floor(Vector3 p)
    {
        if (p.z>=4 && p.z<=6 && Mathf.Abs(p.x-7)<=1.5f) return 3;
        if (season==0 && Mathf.Abs(p.x-7)<=1 && p.z>=1 && p.z<4)
            return .3f*(1+Mathf.Floor((p.z-1)/.3f));
        if (Mathf.Abs(p.x)<=2 && Mathf.Abs(p.z-15)<=1.5f && p.y>=3.5f) return 3.8f;
        if (OnStone(p)) return .3f+height;
        if (Mathf.Abs(p.x)<=1.2f && Mathf.Abs(p.z-8)<=1) return .2f;
        return Pond(p) && season!=3 ? -3 : 0;
    }

    void Walk(Vector3 step)
    {
        Vector3 p = feet+step;
        p.x = Mathf.Clamp(p.x,-9.6f,9.6f);
        p.z = Mathf.Clamp(p.z,.4f,17.5f);
        if (!opened && p.x>6 && p.z>11.75f) return;
        if (Floor(p)<=feet.y+(grounded ? .34f : .03f) || wet>0) feet=p;
    }

    public void RetryLevel()
    {
        feet = new Vector3(0,0,1);
        vy = pitch = wet = 0;
        yaw = collected==0 ? 32 : 0;
        riding = false;
        grounded = true;
        eye.transform.localPosition = feet+Vector3.up*1.5f;
        eye.transform.localRotation = Quaternion.Euler(pitch,yaw,0);
    }

    void Move(Keyboard k,float dt)
    {
        Vector2 mouse = Mouse.current?.delta.ReadValue() ?? Vector2.zero;
        yaw += mouse.x*.12f;
        pitch = Mathf.Clamp(pitch-mouse.y*.12f,-80,80);
        eye.transform.localRotation = Quaternion.Euler(pitch,yaw,0);
        float prior = height;
        height = Mathf.MoveTowards(height,season==1 ? 3.5f : 0,dt*2);
        lift.localPosition = new Vector3(0,.3f+height,11.5f);
        water.localPosition = new Vector3(0,-.35f+.1f*height,12);
        if (grounded && OnStone(feet)) feet.y += height-prior;
        if (grounded && k.spaceKey.wasPressedThisFrame) { grounded=false; vy=6; }
        var input = new Vector3(k.dKey.ReadValue()-k.aKey.ReadValue(),0,k.wKey.ReadValue()-k.sKey.ReadValue());
        var step = Quaternion.Euler(0,yaw,0)*input.normalized*(4*dt);
        Walk(new Vector3(step.x,0,0));
        Walk(new Vector3(0,0,step.z));
        vy -= dt*17;
        feet.y += vy*dt;
        float floor = Floor(feet);
        grounded = feet.y<=floor || (grounded && feet.y-floor<.35f);
        if (grounded) { feet.y=floor; vy=0; }
        wet = feet.y<-.05f ? wet+dt : 0;
        if (wet>=.4f) { RetryLevel(); feet.z=5.5f; }
        eye.transform.localPosition = feet+Vector3.up*1.5f;
    }

    void Update()
    {
        if (!running) return;
        AnimateLake();
        var k = Keyboard.current;
        if (k?.escapeKey.wasPressedThisFrame==true) { ExitLevel(); return; }
        float dt = Mathf.Min(Time.deltaTime,.05f);
        if (ending>0)
        {
            foreach(var t in rain)
            {
                t.Rotate(50*dt,100*dt,0);
                t.localPosition -= Vector3.up*dt*2;
            }
            if (Time.time>=ending) Complete(true);
            return;
        }
        if (k==null) return;
        if (k.rKey.wasPressedThisFrame) RetryLevel();
        if (Time.time-changed>=.35f)
        {
            float wheel = Mouse.current?.scroll.ReadValue().y ?? 0;
            int next = k.digit1Key.wasPressedThisFrame ? 0 : k.digit2Key.wasPressedThisFrame ? 1 :
                k.digit3Key.wasPressedThisFrame ? 2 : k.digit4Key.wasPressedThisFrame ? 3 :
                (season+(wheel>0?1:wheel<0?3:0))%4;
            if (next!=season) Switch(next);
        }
        float bounce = Mathf.Clamp01((Time.time-changed)*4);
        stairs.localScale = new Vector3(1,bounce+.3f*Mathf.Sin(bounce*Mathf.PI),1);
        ice.localScale = new Vector3(12,.1f,12)*bounce;
        if (Time.time>=beat) { beat=Time.time+4; sound.PlayOneShot(notes[season],.16f); }
        Move(k,dt);
        Advance();
    }

    void Advance()
    {
        for(int i=collected;i<4;i++)
        {
            flowers[i].localPosition = targets[i]+Vector3.up*(1+.15f*Mathf.Sin(Time.time*3));
            flowers[i].rotation=eye.transform.rotation*Quaternion.Euler(0,0,Time.time*24);
        }
        Vector3 west = new(-8,0,12), altar = new(-5,0,4);
        if (collected==2 && !opened && season==2 && grounded && Vector3.Distance(feet,west)<1)
        {
            opened=true;
            gate.gameObject.SetActive(false);
            sound.PlayOneShot(notes[4]);
        }
        bool allowed = collected switch { 0=>season==0, 1=>season==3, 2=>opened, 3=>riding, _=>false };
        if (allowed && grounded && Vector3.Distance(feet,targets[collected])<1.3f)
        {
            flowers[collected++].gameObject.SetActive(false);
            sound.PlayOneShot(notes[4]);
        }
        if (collected==4 && Vector3.Distance(feet,altar)<1.3f)
        {
            ending=Time.time+3;
            eye.transform.localPosition = new Vector3(-4,2,0);
            eye.transform.LookAt(transform.position+new Vector3(-6,3,4));
            for(int j=0;j<rain.Length;j++)
                rain[j]=Paper(new(-6+4*Mathf.Sin(j),3+j*.095f,4+3*Mathf.Cos(j*3)),new(.2f,.04f,.12f),colors[j%4]);
            sound.PlayOneShot(notes[4]);
            hud.text="明園淨化成功   /   永恆四季綻放";
            return;
        }
        Vector3 aim = collected==4 ? altar : collected==2 && !opened ? west :
            collected==3 && !riding ? lift.localPosition : targets[collected];
        if (collected==0 && feet.y<.1f) aim = new Vector3(7,0,.9f);
        if (collected==0 && Mathf.Abs(feet.x-7)<1 && feet.z<=1) aim = targets[0];
        string hint = collected switch {
            0=>"春季沿粉紅藤階登上岩台", 1=>"冬季踏冰抵達低島",
            2=>opened ? "東門已開，沿池岸前往東門" : "沿岸到西側，切秋踩金色開關",
            3=>riding ? "荷葉升頂後跳上涼亭" : "冬季走上池心石，站穩切夏",
            _=>"返回岸邊櫻花祭壇（可按 R）" };
        float angle = Mathf.DeltaAngle(yaw,Mathf.Atan2(aim.x-feet.x,aim.z-feet.z)*Mathf.Rad2Deg);
        string direction = Mathf.Abs(angle)<15 ? "前方" : angle>0 ? "右轉" : "左轉";
        hud.text=$"<color=#{colors[season]}>明園・{("春夏秋冬")[season]}</color>   花瓣 {collected} / 4    {hint}   <color=#FFE6AC>{direction} {Vector3.Distance(feet,aim):F1} m</color>\n"+
            "<size=15>1 春    2 夏    3 秋    4 冬     /    滾輪換季       WASD 移動    空白跳躍    R 回岸    Esc 離開</size>";
    }

    public void ExitLevel() => Complete(false);
    void Complete(bool success)
    {
        if (!running) return;
        running=false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible=true;
        if (success) OnLevelCleared?.Invoke(); else OnLevelExited?.Invoke();
        callback?.Invoke(success);
    }

    void OnDestroy()
    {
        foreach(var paint in paints.Values) Destroy(paint);
        foreach(var clip in notes) if (clip) Destroy(clip);
        if (ownsFont && font) Destroy(font);
        foreach(var mesh in gardenMeshes) Destroy(mesh);
    }
}
}
