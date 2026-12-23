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
/// 11 EE 綜合教學大樓《考場第 8 號：交卷輪迴》。第一人稱，被困在同一間考場，從午後考到入夜。
/// 教室一切正常就走到講台交卷，發現異常就從後門翹課。第 1 節一定正常；判斷錯了先讓你看清楚漏看的是什麼，再回到第 1 節，連對五節下課鐘響。
/// 天色、天氣、教授站位、打瞌睡的人每節都會變，那是正常的。第 3 節之後有一小段走廊，找到 EE-008 才進第 4 節。
public sealed class ExamLoopGame : MonoBehaviour, ILevel
{
    enum Mode { Play, Blink, Show, Walk, Won }
    const int Periods=5;
    Action<bool> done;
    ExamHall hall;
    ExamHud hud;
    ExamSounds sound;
    ExamCorridor walk;
    PalaceMusic music;
    Camera eye;
    Mode mode;
    V pos, velocity;
    float yaw, pitch=8, stride, tickClock, idle, lastFlash, tipClock;
    internal int period=1, streak, current=-1, wrongs, submits, skips, guestSeen, wrongDoors;
    readonly bool[] plan=new bool[Periods];
    readonly List<int> used=new();
    int last=-1;
    internal string lastReveal="";
    bool grounded=true, finished, skipShow, moodTold;
    V Origin => mode==Mode.Walk?ExamCorridor.Origin:V.zero;

    public void Begin(Action<bool> finish)
    {
        done=finish;
        transform.position=new V(9000,130,0);
        var w=WeatherRuleHub.Instance;
        float temperature=w && w.Latest!=null && w.Latest.valid ? w.Latest.temperature : float.NaN;
        hall=gameObject.AddComponent<ExamHall>();
        hall.Build(temperature);
        eye=hall.view;
        sound=new GameObject("Sounds").AddComponent<ExamSounds>(); sound.transform.SetParent(transform,false); sound.Build();
        walk=new GameObject("Corridor").AddComponent<ExamCorridor>(); walk.transform.SetParent(transform,false); walk.Build(hall); walk.transform.localPosition=ExamCorridor.Origin;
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

    /// 每一節的難度：0 一眼看出、1 要找、2 要比較。前面簡單，後面才需要記住第 1 節的樣子。
    static readonly int[][] ladder={new[]{0},new[]{0},new[]{0,1},new[]{1,2},new[]{1,2}};

    /// 同一次進場不重複異常，這一節的難度都出過了就往別的難度找，全部出過才重洗；也不會連續兩節同一個。
    /// 「多一個同學」是跨節的：第 3 節以後才會來，每被你抓到一次，下次就更大膽。
    internal int Pick()
    {
        if(period>=3 && guestSeen<3 && last!=H.Guest && Random.value<(period==3?.35f:.45f)) { hall.guestStage=guestSeen; last=H.Guest; return H.Guest; }
        var pool=new List<int>();
        for(int pass=0;pass<3 && pool.Count==0;pass++)
        {
            if(pass==2) used.Clear();
            for(int i=0;i<H.Count;i++)
            {
                if(i==H.Guest || used.Contains(i) || i==last || i==H.Hot && !hall.HasTemp) continue;
                if(pass==0 && Array.IndexOf(ladder[period-1],H.tier[i])<0) continue;
                pool.Add(i);
            }
        }
        int id=pool[Random.Range(0,pool.Count)];
        used.Add(id); last=id;
        return id;
    }

    void Setup()
    {
        current=plan[period-1]?Pick():-1;
        walk.Close();
        hall.Hour(period-1);
        hall.Mood(period-1,current is H.Flip or H.Horns or H.Shadow or H.Creep or H.Guest);
        if(current<0) hall.Normal(); else hall.Apply(current);
        hall.Period(period);
        hud.Period(period,streak,hall.day.name);
        pos=H.Spawn; velocity=V.zero; yaw=0; pitch=8; grounded=true; idle=0; tipClock=0;
        hall.doorOpen=0;
        Look();
    }

    /// 下課十分鐘：走廊不用判斷，找到 EE-008 的門就進第 4 節。
    void Corridor()
    {
        current=-1; hall.Hour(5); hall.Mood(3,true); hall.Normal(); walk.Open(guestSeen>0);
        hud.Period(0,streak,"");
        pos=ExamCorridor.Spawn; velocity=V.zero; yaw=0; pitch=2; idle=0; tipClock=0;
    }

    void Restart()
    {
        StopAllCoroutines();
        hall.hold=false; hud.Circle(null,false);
        streak=0; period=1; NewPlan();
        hud.Lids(0); mode=Mode.Play;
        Setup();
        hud.Reveal("從第 1 節重來","先記住這間正常的考場",ExamHud.Yellow,2.2f);
    }

    void Choose(bool submit)
    {
        if(mode!=Mode.Play) return;
        mode=Mode.Blink; Remember(); hud.Say("");
        if(submit) submits++; else skips++;
        StartCoroutine(Blink(submit));
    }

    IEnumerator Shut(float seconds) { sound.Play("blink",.8f); for(float t=0;t<seconds;t+=Time.deltaTime) { hud.Lids(t/seconds); yield return null; } hud.Lids(1); }
    IEnumerator Part(float seconds) { sound.Play("blink",.6f); for(float t=0;t<seconds;t+=Time.deltaTime) { hud.Lids(1-t/seconds); yield return null; } hud.Lids(0); }

    IEnumerator Blink(bool submit)
    {
        bool odd=current>=0, right=submit!=odd; int id=current;
        string what=odd?hall.Reveal(current):"";
        if(submit) sound.Play("submit");
        else
        {
            sound.Play("door");
            for(float t=0;t<.35f;t+=Time.deltaTime) { hall.doorOpen=Mathf.SmoothStep(0,1,t/.35f); yield return null; }
        }
        yield return Shut(.18f);
        if(right)
        {
            streak++;
            if(id==H.Guest) guestSeen++;
            if(streak>=Periods) { StartCoroutine(Finale()); yield break; }
            period=streak+1;
            lastReveal=odd?what:"";
        }
        else
        {
            wrongs++; lastReveal=odd?what:"這節教室很正常";
            sound.Play("wrong");
            if(odd) yield return Show(id,what); else yield return Wait(.4f); // 判斷錯誤的聲音先響完，再倒回去
            sound.Play("rewind",.8f);
            streak=0; period=1; NewPlan();
        }
        bool rest=right && period==4;
        if(rest) { mode=Mode.Walk; Corridor(); Look(); } else Setup();
        yield return Wait(right?.12f:odd?.45f:.1f);
        yield return Part(.32f);
        if(!right) hud.Reveal("回到第 1 節",odd?$"漏看了：{what}":NormalNote(),ExamHud.Red,odd?3.2f:4.6f);
        else if(odd) { hud.Reveal("翹課成功！",$"剛才{what}",ExamHud.Green,3.0f); sound.Play("right"); }
        else { hud.Reveal("交卷成功","剛才那一節很正常",ExamHud.Green,1.6f); sound.Play("right",.7f); }
        if(!rest) mode=Mode.Play;
    }

    /// 正常的一節卻翹課了：說出這節有哪些變化其實是正常的。
    string noteFor="";
    string NormalNote() => noteFor.Length>0?$"剛才那節很正常。{noteFor}都是每節會變的":"剛才那節很正常，是你想太多了";
    void Remember()
    {
        var n=new List<string>();
        if(period>1) n.Add("天色"); if(hall.profHome!=H.ProfAt) n.Add("教授站的位置"); if(hall.sleeper>=0) n.Add("打瞌睡的人"); else if(hall.catOnSill) n.Add("窗台的貓");
        noteFor=string.Join("、",n);
    }

    /// 漏看了：鏡頭拉近那個異常，用粉筆圈起來。要比較的異常會和原本的樣子來回切換，讓你看出差在哪。
    IEnumerator Show(int id,string what)
    {
        mode=Mode.Show; skipShow=false; hall.hold=true;
        bool compare=hall.Tier(id)==2; aimAt=V.zero;
        hud.Reveal("漏看了！",what,ExamHud.Red,compare?5.2f:3.6f); hud.Circle("剛才",true); hud.Say("按 E 或左鍵跳過");
        Aim(id); yield return Part(.22f); sound.Play("circle");
        float total=compare?4.6f:3.0f, flip=0; bool shown=true;
        for(float t=0;t<total && !skipShow;t+=Time.deltaTime)
        {
            if(compare && t>1.3f && (flip-=Time.deltaTime)<=0)
            {
                flip=.8f; shown=!shown;
                if(shown) hall.Apply(id); else hall.Normal();
                hud.Circle(shown?"剛才":"原本",shown); sound.Play("page",.7f);
            }
            if(id!=H.Creep || shown) Aim(id);
            yield return null;
        }
        yield return Shut(.18f);
        hud.Circle(null,false); hud.Say(""); hall.hold=false;
        mode=Mode.Blink;
    }

    V aimAt;
    void Aim(int id)
    {
        var from=hall.From(id)+V.up*1.52f; var focus=hall.odd==id || aimAt==V.zero?hall.Focus(id):aimAt; aimAt=focus;
        var d=focus-from; yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg; pitch=-Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg;
        eye.transform.localPosition=from; eye.transform.localRotation=Quaternion.Euler(pitch,yaw,0); eye.fieldOfView=hall.Zoom(id);
    }

    static IEnumerator Wait(float s) { for(float t=0;t<s;t+=Time.deltaTime) yield return null; }

    IEnumerator Finale()
    {
        // 連對五節：下課鐘響，大家轉身歡呼，考卷摺成紙飛機從窗戶飛出去，紫霧散去。
        mode=Mode.Won;
        hall.Mood(4,true); hall.Normal(); hall.Period(5); hud.Period(5,5,"下課");
        if(guestSeen>0) { hall.guestStage=1; hall.Apply(H.Guest); } // 他也考完了
        pos=H.Spawn; velocity=V.zero; yaw=0; pitch=4; Look();
        yield return Wait(.2f);
        for(float t=0;t<.4f;t+=Time.deltaTime) { hud.Lids(1-t/.4f); yield return null; }
        hud.Lids(0); hud.Say("");
        sound.Play("bell"); hall.ring=1;
        if(music) music.Duck(1);
        yield return Wait(1.4f);
        hud.Title("下課！","考場第 8 號的紫霧散了",4.5f);
        foreach(var k in hall.kids) { k.cheering=true; k.Face(2); }
        hall.prof.cheering=true; hall.prof.Face(1); if(guestSeen>0) { hall.guest.cheering=true; hall.guest.Face(2); }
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
                if(u-Time.deltaTime/3.2f<=0) sound.Play("plane",.8f,-.4f);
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
        eye.transform.localPosition=Origin+pos+V.up*(1.52f+(grounded?bob:0));
        eye.transform.localRotation=Quaternion.Euler(pitch,yaw,0);
    }

    bool Walk(Keyboard k,float dt)
    {
        V dir=new(k.dKey.ReadValue()-k.aKey.ReadValue(),0,k.wKey.ReadValue()-k.sKey.ReadValue());
        dir=Quaternion.Euler(0,yaw,0)*V.ClampMagnitude(dir,1)*3.1f;
        velocity.x=Mathf.Lerp(velocity.x,dir.x,1-Mathf.Exp(-12*dt));
        velocity.z=Mathf.Lerp(velocity.z,dir.z,1-Mathf.Exp(-12*dt));
        var before=pos;
        var step=pos+new V(velocity.x,0,velocity.z)*dt; bool hallway=mode==Mode.Walk;
        pos=hallway?ExamCorridor.Collide(pos,step):H.Collide(pos,step);
        pos.y=hallway?0:Mathf.MoveTowards(pos.y,H.Ground(pos),dt*4.5f);
        V moved=pos-before; moved.y=0;
        bool walking=moved.magnitude>dt*.4f;
        if(walking)
        {
            float was=stride; stride+=moved.magnitude*2.2f;
            if((int)(was/Mathf.PI)!=(int)(stride/Mathf.PI)) sound.Play("step");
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
        if(walk.gameObject.activeSelf) walk.Tick(dt,eyeAt);
        hud.Tick(dt);
        Ambience(dt);
        if(mode==Mode.Won) return;
        if(k.rKey.wasPressedThisFrame) { Restart(); return; }
        bool use=k.eKey.wasPressedThisFrame || Mouse.current?.leftButton.wasPressedThisFrame==true;
        if(mode==Mode.Show) { skipShow|=use; return; }
        if(mode==Mode.Blink) { Look(); return; }
        Vector2 mouse=Mouse.current?.delta.ReadValue()??Vector2.zero;
        yaw+=mouse.x*.11f;
        pitch=Mathf.Clamp(pitch-mouse.y*.11f,-70,70);
        bool walking=Walk(k,dt);
        Look();
        idle=walking?0:idle+dt; tipClock+=dt;
        if(mode==Mode.Walk) { Doors(use); return; }
        V flat=new(pos.x-H.BoxAt.x,0,pos.z-H.BoxAt.z);
        bool atBox=pos.z>10.85f && flat.magnitude<1.95f && Facing(H.BoxAt+V.up*.2f)<55;
        bool atDoor=pos.z<1.45f && Mathf.Abs(pos.x)<1.5f && Facing(H.DoorAt)<60;
        hud.Aim(atBox||atDoor);
        string tip="";
        if(atBox) { tip="按 E 或左鍵交卷"; if(use) Choose(true); }
        else if(atDoor) { tip="按 E 或左鍵從後門翹課"; if(use) Choose(false); }
        else if(period==1 && streak==0) tip=idle<20?"第 1 節一定正常：記住這間考場，再到講台交卷":"";
        else if(period==2 && !moodTold) { tip="天色、教授站的位置每節都會變，那些是正常的"; if(tipClock>7) moodTold=true; }
        else if(idle>10) tip="一切正常就到講台交卷，有異常就從後門翹課";
        hud.Say(hud.Revealing && tip.Length>0 && !atBox && !atDoor?"":tip);
    }

    string doorLine=""; float doorClock;
    void Doors(bool use)
    {
        int i=walk.Facing(pos,eye.transform.forward); doorClock-=Time.deltaTime;
        hud.Aim(i>=0);
        string tip=i>=0 && !walk.open[i]?"按 E 或左鍵開門":doorClock>0?doorLine:tipClock<6 || idle>8?"下課十分鐘：走廊不用找異常，找到 EE-008 就好":"";
        if(use && i>=0 && !walk.open[i])
        {
            walk.open[i]=true; sound.Play("door");
            if(walk.order[i]==ExamCorridor.Room.Right) { doorClock=0; StartCoroutine(Enter()); return; }
            wrongDoors++; doorLine=walk.Line(i); doorClock=3.6f; tip=doorLine; sound.Play(walk.order[i] switch{ExamCorridor.Room.Broom=>"broom",ExamCorridor.Room.Wall=>"brick",_=>"pages"});
        }
        hud.Say(hud.Revealing && doorClock<=0 && i<0?"":tip);
    }

    IEnumerator Enter()
    {
        hud.Say(""); yield return Wait(.38f);
        yield return Shut(.2f);
        mode=Mode.Blink; Setup(); yield return Wait(.15f); yield return Part(.32f);
        hud.Reveal("第 4 節","天黑得真快，考試還沒完",ExamHud.Yellow,2.2f);
        mode=Mode.Play;
    }

    // ---------------------------------------------------------------- 聲音
    float Pan(V local,out float far) { var d=transform.TransformPoint(local)-eye.transform.position; far=d.magnitude; return Mathf.Clamp(V.Dot(d.normalized,eye.transform.right)*.8f,-1,1); }

    void Ambience(float dt)
    {
        bool inside=mode!=Mode.Walk; float left=Pan(new V(-6.2f,3.6f,9),out _);
        // 底：冷氣一直在，窗外依時間是蟬、雨或蟲
        sound.Beds(inside?1:.25f,mode==Mode.Won,hall.day,left,hall.odd==H.Sea?1:0,dt);
        // 時鐘：平常一秒一響，倒轉時嗒嗒嗒停不下來。
        tickClock+=dt;
        float every=hall.odd==H.Clock?.125f:1;
        if(tickClock>=every)
        {
            tickClock%=every;
            if(inside) { float p=Pan(H.ClockAt,out var far); sound.Play("tick",Mathf.Clamp(1.4f/(1+far*.12f),.15f,1),p,hall.odd==H.Clock?1.12f:1); }
        }
        if(!inside) return;
        sound.Class(hall,this,dt,mode==Mode.Won);
        if(hall.flash>.9f && lastFlash<=.9f) sound.Play("zap",.5f);
        lastFlash=hall.flash;
        if(hall.crept) { hall.crept=false; float p=Pan(hall.prof.transform.localPosition,out var far); sound.Play(hall.Blackout?"flicker":"prof",Mathf.Clamp(1.6f/(1+far*.15f),.3f,1),p); }
    }
    internal (float pan,float far) Hear(V local) { float p=Pan(local,out var far); return (p,far); }

    void OnDestroy() { if(music) music.Duck(1); }
}
}
