using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;
using H = MingChuan.Level11_Teaching.ExamHall;
using Random = UnityEngine.Random;

namespace MingChuan.Level11_Teaching
{
/// 11 EE 綜合教學大樓《考場第 8 號：交卷輪迴》。第一人稱，被困在同一間午後考場。
/// 教室一切正常就走到講台交卷，發現異常就從後門翹課。第 1 節一定正常；判斷錯了回到第 1 節，連對五節下課鐘響。
public sealed class ExamLoopGame : MonoBehaviour, ILevel
{
    enum Mode { Play, Blink, Won }
    const int Periods=5;
    Action<bool> done;
    ExamHall hall;
    ExamHud hud;
    ExamSounds sound;
    PalaceMusic music;
    Camera eye;
    Mode mode;
    V pos, velocity;
    float yaw, pitch=8, stride, tickClock, scratchClock, flutterClock, idle, lastFlash;
    internal int period=1, streak, current=-1, wrongs, submits, skips;
    readonly bool[] plan=new bool[Periods];
    readonly List<int> used=new();
    int last=-1;
    internal string lastReveal="";
    bool grounded=true, finished;

    public void Begin(Action<bool> finish)
    {
        done=finish;
        transform.position=new V(9000,130,0);
        var w=WeatherRuleHub.Instance;
        float temperature=w && w.Latest!=null && w.Latest.valid ? w.Latest.temperature : float.NaN;
        hall=gameObject.AddComponent<ExamHall>();
        hall.Build(temperature);
        eye=hall.view;
        sound=new GameObject("Sounds").AddComponent<ExamSounds>(); sound.transform.SetParent(transform,false); sound.Build(); sound.Begin();
        hud=new GameObject("Exam HUD",typeof(RectTransform)).AddComponent<ExamHud>(); hud.transform.SetParent(transform,false);
        hud.Build("WASD 移動　滑鼠 環顧　E／左鍵 交卷或翹課　R 從第 1 節重來　Esc 暫停");
        music=FindFirstObjectByType<PalaceMusic>();
        if(music) music.Duck(.3f); // 考場安靜得詭異：配樂壓低，聽得到時鐘、冷氣和蟬
        Cursor.lockState=CursorLockMode.Locked;
        Cursor.visible=false;
        NewPlan();
        Setup();
        hud.Title("EE 綜合教學大樓","考場第 8 號：交卷輪迴",3.6f);
    }

    // ---------------------------------------------------------------- periods
    /// 第 2～5 節裡排 2 或 3 個異常，順序打亂，所以不能只靠猜。
    void NewPlan()
    {
        Array.Clear(plan,0,Periods);
        int odd=Random.value<.5f?2:3;
        var slots=new List<int>{1,2,3,4};
        for(int i=0;i<odd;i++) { int k=Random.Range(0,slots.Count); plan[slots[k]]=true; slots.RemoveAt(k); }
    }

    /// 同一次進場不重複異常，全部出過才重洗；也不會連續兩節同一個。
    int Pick()
    {
        var pool=new List<int>();
        for(int pass=0;pass<2 && pool.Count==0;pass++)
        {
            if(pass==1) used.Clear();
            for(int i=0;i<H.Count;i++) if(!used.Contains(i) && i!=last && (i!=H.Hot || hall.HasTemp)) pool.Add(i);
        }
        int id=pool[Random.Range(0,pool.Count)];
        used.Add(id); last=id;
        return id;
    }

    void Setup()
    {
        current=plan[period-1]?Pick():-1;
        if(current<0) hall.Normal(); else hall.Apply(current);
        hall.Period(period);
        hud.Period(period,streak);
        pos=H.Spawn; velocity=V.zero; yaw=0; pitch=8; grounded=true; idle=0;
        hall.doorOpen=0;
        Look();
    }

    void Restart()
    {
        StopAllCoroutines();
        streak=0; period=1; NewPlan();
        hud.Lids(0); mode=Mode.Play;
        Setup();
        hud.Reveal("從第 1 節重來","先記住這間正常的考場",ExamHud.Yellow,2.2f);
    }

    void Choose(bool submit)
    {
        if(mode!=Mode.Play) return;
        mode=Mode.Blink;
        if(submit) submits++; else skips++;
        StartCoroutine(Blink(submit));
    }

    IEnumerator Blink(bool submit)
    {
        bool odd=current>=0, right=submit!=odd;
        string what=odd?hall.Reveal(current):"";
        if(submit) sound.Play("submit");
        else
        {
            sound.Play("door");
            for(float t=0;t<.35f;t+=Time.deltaTime) { hall.doorOpen=Mathf.SmoothStep(0,1,t/.35f); yield return null; }
        }
        sound.Play("blink",.8f);
        for(float t=0;t<.18f;t+=Time.deltaTime) { hud.Lids(t/.18f); yield return null; }
        hud.Lids(1);
        if(right)
        {
            streak++;
            if(streak>=Periods) { StartCoroutine(Finale()); yield break; }
            period=streak+1;
            lastReveal=odd?what:"";
        }
        else
        {
            wrongs++; streak=0; period=1; NewPlan();
            lastReveal=odd?what:"這節教室很正常";
            sound.Play("wrong"); sound.Play("rewind",.7f);
        }
        Setup();
        yield return Wait(right?.12f:.55f);
        sound.Play("blink",.6f,0,1.2f);
        for(float t=0;t<.32f;t+=Time.deltaTime) { hud.Lids(1-t/.32f); yield return null; }
        hud.Lids(0);
        if(!right) hud.Reveal("回到第 1 節",odd?$"漏看了：{what}！":"這一節其實很正常，是你想太多了",ExamHud.Red,3.6f);
        else if(odd) { hud.Reveal("翹課成功！",$"剛才{what}",ExamHud.Green,2.6f); sound.Play("right"); }
        else { hud.Reveal("交卷成功","剛才那一節很正常",ExamHud.Green,1.6f); sound.Play("right",.7f); }
        mode=Mode.Play;
    }

    static IEnumerator Wait(float s) { for(float t=0;t<s;t+=Time.deltaTime) yield return null; }

    IEnumerator Finale()
    {
        // 連對五節：下課鐘響，大家轉身歡呼，考卷摺成紙飛機從窗戶飛出去，紫霧散去。
        mode=Mode.Won;
        hall.Normal(); hall.Period(5); hud.Period(5,5);
        pos=H.Spawn; velocity=V.zero; yaw=0; pitch=4; Look();
        yield return Wait(.2f);
        for(float t=0;t<.4f;t+=Time.deltaTime) { hud.Lids(1-t/.4f); yield return null; }
        hud.Lids(0); hud.Say("");
        sound.Play("bell",1.1f); hall.ring=1;
        if(music) music.Duck(1);
        yield return Wait(1.4f);
        hud.Title("下課！","考場第 8 號的紫霧散了",4.5f);
        foreach(var k in hall.kids) { k.cheering=true; k.Face(2); }
        hall.prof.cheering=true; hall.prof.Face(1);
        sound.Play("cheer");
        StartCoroutine(Planes());
        for(float t=0;t<5.2f;t+=Time.deltaTime)
        {
            hall.fog=Mathf.Clamp01(1-t/2.2f); hall.glory=Mathf.Clamp01(t/2.2f); hall.ring=Mathf.Clamp01(1-(t-2.6f)/1.4f);
            yaw=Mathf.LerpAngle(yaw,t<2.6f?-26:-48,1-Mathf.Exp(-1.2f*Time.deltaTime)); pitch=Mathf.Lerp(pitch,-4,1-Mathf.Exp(-1.2f*Time.deltaTime)); Look();
            if(Random.value<Time.deltaTime*5) PaintedStage.Burst(hall.sparkle,hall.transform.TransformPoint(new V(Random.Range(-5f,5f),Random.Range(1.5f,4.5f),Random.Range(3f,13f))),8);
            yield return null;
        }
        hud.hud.dark=true;
        yield return Wait(1.1f);
        if(!finished) { finished=true; done(true); }
    }

    IEnumerator Planes()
    {
        float[] windows={5.6f,8.1f,10.6f,13.1f};
        var from=new List<V>();
        foreach(var t in hall.tips) from.Add(t);
        for(int r=0;r<4;r++) foreach(float x in new[]{-4.8f,-1.8f,3.3f,4.8f}) { if(from.Count>=hall.planes.Count) break; from.Add(H.Seat(r,x).tip); }
        var flights=new List<(Transform p,V a,V b,V c,V d,float start)>();
        for(int i=0;i<hall.planes.Count && i<from.Count;i++)
        {
            var a=from[i]+V.up*.05f; float wz=windows[0];
            foreach(var z in windows) if(Mathf.Abs(z-a.z)<Mathf.Abs(wz-a.z)) wz=z;
            wz+=Random.Range(-.45f,.45f);
            flights.Add((hall.planes[i],a,a+new V(Random.Range(-.6f,.2f),1.4f+Random.value*.6f,Random.Range(-.3f,.3f)),new V(-6.3f,3.1f+Random.value*.9f,wz),new V(-15,6+Random.value*3,wz+Random.Range(-3f,3f)),i*.09f));
        }
        float clock=0; var last=new V[flights.Count];
        while(clock<6)
        {
            clock+=Time.deltaTime;
            for(int i=0;i<flights.Count;i++)
            {
                var (p,a,b,c,d,start)=flights[i];
                float u=(clock-start)/3.2f;
                p.gameObject.SetActive(u>0 && u<1);
                if(u<=0 || u>=1) continue;
                if(u-Time.deltaTime/3.2f<=0) sound.Play("whoosh",.25f,-.4f,Random.Range(.9f,1.2f));
                // 三次 Bézier：從桌上升起，轉向窗戶，飛出去。
                float s=1-u; V at=s*s*s*a+3*s*s*u*b+3*s*u*u*c+u*u*u*d;
                p.localPosition=at; p.localScale=V.one*1.7f;
                var dir=at-last[i]; last[i]=at;
                if(dir.sqrMagnitude>1e-6) p.localRotation=Quaternion.LookRotation(dir)*Quaternion.Euler(0,0,12*Mathf.Sin(clock*6+i));
            }
            yield return null;
        }
    }

    // ---------------------------------------------------------------- moving and looking
    void Look()
    {
        float bob=Mathf.Sin(stride*2)*.018f;
        eye.transform.localPosition=pos+V.up*(1.52f+(grounded?bob:0));
        eye.transform.localRotation=Quaternion.Euler(pitch,yaw,0);
    }

    bool Walk(Keyboard k,float dt)
    {
        V dir=new(k.dKey.ReadValue()-k.aKey.ReadValue(),0,k.wKey.ReadValue()-k.sKey.ReadValue());
        dir=Quaternion.Euler(0,yaw,0)*V.ClampMagnitude(dir,1)*3.1f;
        velocity.x=Mathf.Lerp(velocity.x,dir.x,1-Mathf.Exp(-12*dt));
        velocity.z=Mathf.Lerp(velocity.z,dir.z,1-Mathf.Exp(-12*dt));
        var before=pos;
        pos=H.Collide(pos,pos+new V(velocity.x,0,velocity.z)*dt);
        pos.y=Mathf.MoveTowards(pos.y,H.Ground(pos),dt*4.5f);
        V moved=pos-before; moved.y=0;
        bool walking=moved.magnitude>dt*.4f;
        if(walking)
        {
            float was=stride; stride+=moved.magnitude*2.2f;
            if((int)(was/Mathf.PI)!=(int)(stride/Mathf.PI)) sound.Play("step",.35f,0,Random.Range(.92f,1.08f));
        }
        return walking;
    }

    float Facing(V local)
    {
        var d=transform.TransformPoint(local)-eye.transform.position;
        return V.Angle(eye.transform.forward,d);
    }

    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => finished;
    bool ILevel.Cleared => mode==Mode.Won;
    string ILevel.LeaveNote => "離開的話，下次要從第 1 節重新開始";
    void ILevel.Leave() { bool won=((ILevel)this).Cleared; finished=true; done(won); }

    void Update()
    {
        float dt=Mathf.Min(Time.deltaTime,.05f);
        var k=Keyboard.current;
        if(k==null || finished) return;
        var eyeAt=eye.transform.position;
        hall.Tick(dt,eyeAt);
        hud.Tick(dt);
        Ambience(dt);
        if(mode==Mode.Won) return;
        if(k.rKey.wasPressedThisFrame) { Restart(); return; }
        if(mode!=Mode.Play) { Look(); return; }
        Vector2 mouse=Mouse.current?.delta.ReadValue()??Vector2.zero;
        yaw+=mouse.x*.11f;
        pitch=Mathf.Clamp(pitch-mouse.y*.11f,-70,70);
        bool walking=Walk(k,dt);
        Look();
        idle=walking?0:idle+dt;
        bool use=k.eKey.wasPressedThisFrame || Mouse.current?.leftButton.wasPressedThisFrame==true;
        V flat=new(pos.x-H.BoxAt.x,0,pos.z-H.BoxAt.z);
        bool atBox=pos.z>10.85f && flat.magnitude<1.95f && Facing(H.BoxAt+V.up*.2f)<55;
        bool atDoor=pos.z<1.45f && Mathf.Abs(pos.x)<1.5f && Facing(H.DoorAt)<60;
        hud.Aim(atBox||atDoor);
        string tip="";
        if(atBox) { tip="按 E 或左鍵交卷"; if(use) Choose(true); }
        else if(atDoor) { tip="按 E 或左鍵從後門翹課"; if(use) Choose(false); }
        else if(period==1 && streak==0) tip=idle<20?"第 1 節一定正常：記住這間考場，再到講台交卷":"";
        else if(idle>10) tip="一切正常就到講台交卷，有異常就從後門翹課";
        hud.Say(hud.Revealing && tip.Length>0 && !atBox && !atDoor?"":tip);
    }

    void Ambience(float dt)
    {
        var cam=eye.transform;
        // 時鐘：平常一秒一響，倒轉時嗒嗒嗒停不下來。
        tickClock+=dt;
        float every=hall.odd==H.Clock?.09f:1;
        if(tickClock>=every)
        {
            tickClock%=every;
            var d=transform.TransformPoint(H.ClockAt)-cam.position;
            sound.Tick(Mathf.Clamp(1.4f/(1+d.magnitude*.12f),.15f,1),V.Dot(d.normalized,cam.right)*.8f,hall.odd==H.Clock?1.25f:1);
        }
        // 筆尖沙沙聲；全班變紙箱時整間安靜下來。
        scratchClock-=dt;
        if(scratchClock<=0 && mode!=Mode.Won)
        {
            scratchClock=Random.Range(.25f,.9f);
            var kid=hall.kids[Random.Range(0,hall.kids.Length)];
            if(kid.gameObject.activeSelf && !kid.staring)
            {
                var d=kid.transform.position-cam.position;
                sound.Play("scratch",Mathf.Clamp(.9f/(1+d.magnitude*.25f),.08f,.6f),V.Dot(d.normalized,cam.right)*.8f,Random.Range(.85f,1.2f));
            }
        }
        if(hall.flash>.9f && lastFlash<=.9f) sound.Play("zap",.5f);
        lastFlash=hall.flash;
        if(hall.odd==H.Fan && (flutterClock-=dt)<=0) { flutterClock=Random.Range(.4f,.9f); sound.Play("flutter",.4f,.4f,Random.Range(.9f,1.2f)); }
        sound.Mood(mode==Mode.Won?.5f:1,dt);
    }

    void OnDestroy() { if(music) music.Duck(1); }
}
}
