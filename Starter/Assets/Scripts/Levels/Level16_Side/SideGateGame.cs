using System;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;

namespace MingChuan.Level16_Side
{
/// 16 側門《紙片摺疊：2D／3D 翻轉》。側門外的街道是一座紙板舞台，Tab 隨時把它壓成一張插畫，再按一次撐開。
/// 2D 沒有遠近：看起來相連就是相連，看起來擋住就是擋住；3D 有遠近：牆只有一張紙厚，後面還藏著東西。
/// 整關是一本立體書：紙板街、夜市、公寓剖面、屋頂與高架，最後翻回側門。規則都在 FoldTrip，這裡管操作、鏡頭與演出。
public sealed partial class SideGateGame : MonoBehaviour, ILevel, IKeepsake, IThumbs
{
    // 觸控：左手搖桿，右手跳與翻頁。右邊的數字只在觸控時用：燈籠看多久才算看到、捲紙的霧多快
    static float Patient => Thumbs.Pick(1,1.35f); static float Slower => Thumbs.Pick(1,.88f);
    static SideGateGame me;
    static readonly ThumbPlan hands=new(){ pad=ThumbPlan.Pad.Stick, look=true, buttons=new[]
    {
        new ThumbPlan.Button("跳",Key.Space,114,114,150), new ThumbPlan.Button("翻頁",Key.Tab,276,146,138),
        new ThumbPlan.Button(() => me && me.mode==Mode.Play && me.trip.plan.side==1 && !me.body.flat?"側面":null,Key.Q,164,292,120).Quiet, new ThumbPlan.Button("回旗子",Key.R,-60,548,92)
    }}, needle=new(){ buttons=new[]{ new ThumbPlan.Button("翻頁",Key.Tab,170,170,180) } }, skip=new(){ tap=Key.Space };
    ThumbPlan IThumbs.Thumbs => done==null?null:mode switch { Mode.Intro or Mode.Win=>skip, Mode.Sew=>needle, _=>hands };
    /// 提示裡的按鍵換成觸控的說法。
    static string Told(string s) => !Thumbs.On?s:s.Replace("WASD 走路，空白鍵跳過盆栽","左邊搖桿走路，按「跳」跳過盆栽").Replace("按 Tab（或滑鼠右鍵）","按「翻頁」").Replace("按 Tab","按「翻頁」").Replace("按 Q","按「側面」").Replace("按一次 Q","按一次「側面」").Replace("（Tab）","（翻頁）").Replace("（Q）","（側面）");
    Vector2 held; float carry;      // 翻頁那一刻搖桿推著的方向：推著不放就保留原本的意思
    internal enum Mode { Intro, Play, Fall, Turn, Sew, Win }
    const float ToFlat=.42f, ToDeep=.40f;
    internal static readonly V Spot=new(600,120,-600), Gate=new(194,-3.4f,2.2f);
    static readonly float[] Scatter={5.5f,-4.5f,7.5f,-6.5f,-6,6.5f};    // 六片側門各自散在哪個深度
    Action<bool> done;
    internal SideStage stage; internal SideHud hud; internal SideSounds sound; internal FoldBook book; internal FoldTrip trip; internal FoldWorld world => trip.world; internal FoldBody body => trip.body;
    internal Mode mode; internal float raw, goal;                 // 0 是 3D，1 是 2D；goal 是要翻去哪一邊
    internal int chapter, flips, blocked, falls, sewn, starsBefore, cranesBefore, starsAll, cranesAll; internal bool finished;
    internal int mark => trip.mark; internal int stars => starsBefore+trip.stars; internal int cranes => cranesBefore+trip.cranes; internal bool hasKey => trip.key;
    /// 同一次遊戲中途離開，再進來接著翻到的那一頁。不寫進存檔。
    internal sealed class Bookmark { internal int chapter, stars, cranes; internal FoldTrip trip; internal bool exact; } [Kept] internal static Bookmark kept;
    FoldLens lens; PalaceMusic music; SidePage page;
    float acc, clock, noFloor, snap, slapClock,  modeClock, sinceFlip=9, bonk=1, punch, yaw, side=1, card=1, stride, mouseIdle, ground, stay, sectionFalls, said, warnClock, bearRun; int combo, tipSection=-1; bool wantJump, carryA, carryD, skipped, wantSide, waiting; SideCat helper; int snapped;
    bool torn; bool AtGate => mode==Mode.Sew && skipped || mode==Mode.Win || mode==Mode.Intro && !skipped;
    V was, slip, shown; string tip="";
    readonly float[] raised=new float[16];
    readonly float[] loose=new float[6];

    public void Begin(Action<bool> finish)
    {
        done=finish; transform.position=V.zero;
        book=JsonUtility.FromJson<FoldBook>(Resources.Load<TextAsset>("SideLayout").text); foreach(var c in book.chapters) { c.Tidy(); starsAll+=c.stars.Length; cranesAll+=c.cranes.Length; }
        stage=gameObject.AddComponent<SideStage>(); stage.Build(); lens=stage.lens;
        sound=new GameObject("Sounds").AddComponent<SideSounds>(); sound.transform.SetParent(transform,false); sound.Build();
        hud=new GameObject("Side HUD",typeof(RectTransform)).AddComponent<SideHud>(); hud.transform.SetParent(transform,false); hud.Build(Thumbs.Say("WASD 移動　滑鼠 轉視角　空白鍵 跳　Tab／右鍵 翻頁　R 回旗子　Esc 暫停","")); me=this; page=SidePage.Make(hud.transform);
        transform.position=Spot;
        music=FindFirstObjectByType<PalaceMusic>(); Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false;
        hud.Total(starsAll,cranesAll); taught=Drill.Graduated(CampusCore.ZoneId.Side) && kept==null;
        if(Drill.On) { torn=skipped=true; Open(Trip(0)); Stand(0); raw=goal=0; mode=Mode.Play; Aim(0,true); hud.Show(false); Draw(0); return; }
        if(kept!=null)
        {
            chapter=kept.chapter; starsBefore=kept.stars; cranesBefore=kept.cranes; Open(kept.trip); if(kept.exact) Here(); else Stand(trip.mark); torn=true; skipped=true; mode=Mode.Play; hud.Show(true); hud.Stars(stars); hud.Cranes(cranes); Aim(0,true); hud.Title($"第 {chapter+1} 頁　{trip.plan.title}","接著上次的地方",2.4f);
            if(trip.pins>0 && trip.pins==trip.pulled.Length) Next();   // 三根霧釘都拔了才離開的，直接回到縫門
            Draw(0); return;
        }
        chapter=4; Open(Trip(4)); Stand(0); raw=goal=1; mode=Mode.Intro; sewn=6; hud.Stars(0); hud.Cranes(0); hud.Page(false,false); Aim(0,true); hud.Title("側門","紙片摺疊：2D／3D 翻轉",1.6f); Draw(0);
    }

    /// 新的一章，帶著自由模式的調整。
    FoldTrip Trip(int n) => new(book.chapters[n]){patience=Free.Times("eye")*Patient,haste=Free.Times("roll")*Slower,safe=Free.Safe};
    /// 把某一章攤開來。
    void Open(FoldTrip t)
    {
        trip=t; stage.Open(t,chapter); stage.props.Slap=p=>{ sound.Play("slap",.9f); PaintedStage.Burst(stage.dust,World(p),16); bonk=.6f; }; tip=""; said=stay=0; System.Array.Clear(raised,0,raised.Length); for(int i=0;i<t.mark;i++) raised[i]=1; stage.Door(t.door); hud.Side(t.plan.side==1); hud.Lock(t.world.shutter>=0,t.key && t.door<=0); hud.Chase(-1);
    }

    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => done==null;
    bool ILevel.Cleared => finished;
    string ILevel.LeaveNote => "再進來會從同一頁接著走";
    string ILevel.Here => $"第 {chapter+1} 頁　{trip.plan.title}";
    void ILevel.Keep() { if(mode is Mode.Intro or Mode.Win || finished) return; kept=new Bookmark{chapter=chapter,stars=starsBefore,cranes=cranesBefore,trip=trip,exact=mode==Mode.Play && raw==goal && body.grounded && !trip.hunting}; }
    void ILevel.Leave() { kept=finished || mode==Mode.Intro?null:new Bookmark{chapter=chapter,stars=starsBefore,cranes=cranesBefore,trip=trip}; Complete(finished); }
    float ILevel.Runway => .6f;
    (int,int) IKeepsake.Gathered => (cranes,cranesAll); bool IKeepsake.Feat => stars>=starsAll;

    void Update()
    {
        float dt=Mathf.Min(Time.deltaTime,.1f); clock+=dt; modeClock+=dt; sinceFlip+=dt; stay+=dt;
        var k=Keyboard.current; var m=Mouse.current;
        bool turn=k!=null && k.tabKey.wasPressedThisFrame && !k.altKey.isPressed || m!=null && m.rightButton.wasPressedThisFrame;
        bool jump=k!=null && k.spaceKey.wasPressedThisFrame;
        bool aside=k!=null && k.qKey.wasPressedThisFrame && trip.plan.side==1; turn|=aside; wantSide=aside;
        if(m!=null) Look(m.delta.ReadValue(),dt);
        switch(mode)
        {
            case Mode.Intro:
                // 完整的側門 → 被紫霧撕開 → 撐開才看到六片散在不同深度 → 回到街角。
                if((turn || jump) && modeClock>.5f && !skipped) modeClock=Mathf.Max(modeClock,3.9f);
                if(!torn && modeClock>1.5f) { torn=true; sewn=0; if(modeClock<3.8f) { sound.Play("rip",1); PaintedStage.Burst(stage.goo,World(Gate+new V(0,2.4f,-1)),30); hud.hud.Say("側門被紫霧撕成了六片！"); } }
                if(goal>0 && modeClock>2.3f && modeClock<3.8f) { goal=0; sound.Turn(false,0); }
                if(modeClock>4.0f && !skipped) { skipped=true; hud.hud.Flash(new Color(1,.97f,.89f,1)); chapter=Free.Num("from",0); var street=Trip(chapter); if(taught) Walked(street); Open(street); Stand(taught?1:0); raw=goal=0; Aim(0,true); sound.Play("flag",.4f); hud.hud.Say(""); hud.Title("第 1 頁　紙板街",taught?"從早餐街接著走，把側門縫回來":"一頁一頁翻過去，把側門縫回來",2.6f); hud.Stars(stars); hud.Cranes(cranes); }
                if(modeClock>4.25f) { mode=Mode.Play; hud.Show(true); stay=0; }
                break;
            case Mode.Play: Play(dt,k,turn,jump); break;
            case Mode.Fall:
                if(modeClock>.20f && !skipped) { skipped=true; hud.hud.Flash(new Color(.46f,.26f,.72f,1)); Stand(mark); raw=goal=0; bonk=1; Aim(0,true); }
                if(modeClock>.42f) { mode=Mode.Play; sound.Play("flag",.35f); }
                break;
            case Mode.Turn: TurnPage(); break;
            case Mode.Sew: Sew(dt,turn); break;
            case Mode.Win: if(Win(dt,jump)) return; break;
        }
        if(raw<=0 && goal<=0) stage.aside=false;
        raw=Mathf.MoveTowards(raw,goal,dt/(goal>raw?ToFlat:ToDeep));
        if(raw>=1 && goal>=1 && punch<0) { punch=-punch; stage.bear.Bounce(-.45f); PaintedStage.Burst(stage.dust,World(shown),10); }
        Aim(dt,false); Draw(dt);
    }
    V World(V p) => transform.TransformPoint(p);
    void Look(Vector2 d,float dt)
    {
        if(AtGate || raw>.5f) return;
        d=Vector2.ClampMagnitude(d,260); mouseIdle=d.sqrMagnitude>.2f?0:mouseIdle+dt;
        lens.turn=Mathf.Clamp(lens.turn+d.x*.10f,-105,105); lens.tilt=Mathf.Clamp(lens.tilt-d.y*.08f,6,52);
        if(mouseIdle>1.4f && body.vx>2.5f) { lens.turn=Mathf.MoveTowards(lens.turn,0,dt*34); lens.tilt=Mathf.MoveTowards(lens.tilt,21,dt*14); }
    }

    /// 搖桿換成街道方向。攤平時左右就是左右；往上推也算往前，從 3D 一路推著翻頁不會停下來。
    Vector2 Lean(Vector2 p)
    {
        if(p.sqrMagnitude<.01f || carry!=0 && Vector2.Angle(p,held)>38) carry=0;
        if(body.flat) return new(Mathf.Clamp(Mathf.Abs(p.x)>.35f*p.magnitude?Mathf.Sign(p.x)*Mathf.Min(1,p.magnitude):p.y,-1,1),0);
        if(carry!=0) return new(carry*p.magnitude,0);
        float t=Mathf.Abs(lens.turn)<14?0:lens.turn*Mathf.Deg2Rad; return Vector2.ClampMagnitude(new Vector2(Mathf.Cos(t),-Mathf.Sin(t))*p.y+new Vector2(-Mathf.Sin(t),-Mathf.Cos(t))*p.x,1);
    }
    /// 按鍵換成街道方向。翻頁時按著不放的方向鍵保留原本的意思，放開才換成新視角的。
    Vector2 Steer(Keyboard k)
    {
        if(Thumbs.On) return Lean(Thumbs.Walk);
        if(k==null) return Vector2.zero;
        bool w=k.wKey.isPressed || k.upArrowKey.isPressed, s=k.sKey.isPressed || k.downArrowKey.isPressed, a=k.aKey.isPressed || k.leftArrowKey.isPressed, d=k.dKey.isPressed || k.rightArrowKey.isPressed;
        carryA&=a; carryD&=d;
        if(body.flat) return new(Mathf.Clamp((d||w?1:0)-(a||s?1:0),-1,1),0);
        float ahead=(w||carryD?1:0)-(s||carryA?1:0), right=(d&&!carryD?1:0)-(a&&!carryA?1:0), t=Mathf.Abs(lens.turn)<14?0:lens.turn*Mathf.Deg2Rad;
        return Vector2.ClampMagnitude(new Vector2(Mathf.Cos(t),-Mathf.Sin(t))*Mathf.Clamp(ahead,-1,1)+new Vector2(-Mathf.Sin(t),-Mathf.Cos(t))*right,1);
    }

    void Play(float dt,Keyboard k,bool turn,bool jump)
    {
        wantJump|=jump; bonk=Mathf.Min(1,bonk+dt/.30f);
        if(k!=null && k.rKey.wasPressedThisFrame) { Drop(false); return; }
        if(turn) Turn(k,wantSide); else if(waiting && raw==goal) { waiting=false; Turn(k,waitSide); }
        if(mode!=Mode.Play) return;
        if(raw==goal)
        {
            var go=Steer(k); bool hold=k!=null && k.spaceKey.isPressed; acc+=dt;
            while(acc>=FoldWorld.Tick)
            {
                acc-=FoldWorld.Tick; was=At; trip.notes.Clear(); trip.Step(go.x,go.y,wantJump,hold); wantJump=false; if(Happened(k)) break;
            }
        }
        if(mode==Mode.Play) Tips(dt);
    }
    bool waitSide;
    V At => new(body.X,body.y,body.Z);
    /// 這一步發生了什麼，換成聲音、紙屑和介面。回報 true 表示這一格先停在這裡。
    bool Happened(Keyboard k)
    {
        bool stop=false;
        foreach(var (n,i) in trip.notes)
        {
            var plan=trip.plan;
            switch(n)
            {
                case FoldNote.Jump: sound.Play(body.flat?"jump2":"jump",.6f); stage.bear.Bounce(.5f); PaintedStage.Burst(stage.dust,World(At),4); stride=0; break;
                case FoldNote.Land: float hard=Mathf.Clamp01(body.fell/3); sound.Play("land",.35f+.4f*hard); stage.bear.Bounce(-.22f-.35f*hard); PaintedStage.Burst(stage.dust,World(At),4+(int)(8*hard)); break;
                case FoldNote.Bump: sound.Play("land",.5f); break;
                case FoldNote.Fold when body.late: Swoosh(k,was); stop=true; break;
                case FoldNote.Seal: Match(i); break;
                case FoldNote.Star: stage.stars[i].gameObject.SetActive(false); hud.Stars(stars); sound.Play("star_"+(stars-1)%6); PaintedStage.Burst(stage.shine,World(Seen(plan.stars[i])),7); break;
                case FoldNote.Crane: stage.cranes[i].gameObject.SetActive(false); hud.Cranes(cranes); sound.Play("crane",.9f); hud.Title("",$"找到紙鶴　{cranes}／{cranesAll}",1.8f); PaintedStage.Burst(stage.shine,World(Seen(plan.cranes[i])),22); break;
                case FoldNote.Key: stage.key.gameObject.SetActive(false); hud.Lock(true,true); sound.Play("key",1); PaintedStage.Burst(stage.shine,World(Seen(plan.key)),26); stay=0; break;
                case FoldNote.Door: sound.Play("door",.9f); hud.Lock(true,false); break;
                case FoldNote.Pedal: sound.Play("pedal",.8f); sound.Play("slide",.6f); stage.bear.Bounce(-.3f); PaintedStage.Burst(stage.shine,World(At),5); break;
                case FoldNote.Push: sound.Play("push",.9f); stage.bear.Bounce(.35f); if(i<0) { sound.Play("slap",.6f); PaintedStage.Burst(stage.dust,World(At+V.up),14); hud.Title("","原來他只有一張紙厚",1.6f); } stay=0; break;
                case FoldNote.Hunt: sound.Play("hunt",.9f); hud.Title("霧把書頁捲過來了！","往右跑，邊跑邊翻",2.0f); bonk=.2f; break;
                case FoldNote.Escape: sound.Play("escape",.9f); hud.Title("","捲紙的霧掉進縫裡了",2.2f); break;
                case FoldNote.Pin: sound.Play("pin_"+Mathf.Clamp(trip.pins-1,0,2),1); PaintedStage.Burst(stage.goo,World(Seen(plan.pins[i])),24); PaintedStage.Burst(stage.shine,World(Seen(plan.pins[i])),18); stage.bear.Bounce(.6f); hud.Title("",trip.pins<3?$"拔掉霧釘　{trip.pins}／3，側門回來兩片":"三根霧釘都拔掉了！",1.9f); stay=0; break;
                case FoldNote.Flag: Reach(i); break;
                case FoldNote.Fell or FoldNote.Rolled or FoldNote.Caught or FoldNote.Wound: if(n==FoldNote.Caught) { sound.Play("caught",.9f); hud.Title("","被燈籠看到了！撐開它就看不見你",1.8f); } if(n==FoldNote.Wound) sound.Play("caught",.6f); Drop(true); return true;
                case FoldNote.Goal: Next(); return true;
            }
        }
        stage.Door(trip.door);
        if(body.grounded) { stride+=new Vector2(body.vx,body.vz).magnitude*FoldWorld.Tick; if(stride>1.25f) { stride=0; sound.Play("step",.42f,0,UnityEngine.Random.Range(.9f,1.12f)); } }
        return stop;
    }

    // ---------------------------------------------------------------- 翻到下一章
    void Next()
    {
        acc=0; wantJump=false; hud.hud.Say(""); hud.Chase(-1); modeClock=0; skipped=false; was=At;
        if(chapter==4) { mode=Mode.Sew; goal=0; hud.Show(false); return; }
        mode=Mode.Turn; hud.Show(false);
    }
    /// 整張畫面變成一頁紙翻過去，下面已經是新的一章。
    void TurnPage()
    {
        if(!skipped && modeClock>.25f)
        {
            skipped=true; page.Take(stage.view); starsBefore+=trip.stars; cranesBefore+=trip.cranes; chapter++; Open(Trip(chapter)); Stand(0); raw=goal=0; Aim(0,true); sound.Play("page",1);
        }
        if(skipped && page.Done && modeClock>1.35f) { mode=Mode.Play; stay=0; hud.Show(true); sound.Play("flag",.4f); hud.Title($"第 {chapter+1} 頁　{trip.plan.title}",chapter switch { 1=>"影子也是路", 2=>"換一面看，就是另一張圖", 3=>"撐開的那一下，會把你彈起來", _=>"三根霧釘釘住了側門" },2.6f); }
    }

    // ---------------------------------------------------------------- 翻頁
    void Turn(Keyboard k,bool side)
    {
        // 從另一面壓，要等這一頁完全撐開；先記著，撐開以後自動壓下去。
        if(!body.flat && raw>0 && stage.aside!=side) { waiting=true; waitSide=side; return; }
        var from=At; trip.notes.Clear(); var r=trip.Flip(side); bool danger=trip.notes.Exists(n=>n.note==FoldNote.Danger);
        if(r==FoldReply.NoFloor) { blocked++; noFloor=2.2f; warnClock=0; bonk=0; sound.Play("bonk",.8f); return; }
        if(r==FoldReply.Blocked) { blocked++; bonk=0; dangerous=danger; if(!danger) stage.Warn(body.blocker,side && trip.plan.side==1); sound.Play("bonk",.8f); warnClock=2.2f; noFloor=0; return; }
        foreach(var (n,i) in trip.notes) if(n==FoldNote.Spring) { sound.Play("spring",1); stage.props.Popped(body.X); PaintedStage.Burst(stage.dust,World(At),12); } else if(n==FoldNote.Seal) Match(i);
        Swoosh(k,from);
    }
    bool dangerous; float matched;
    void Match(int i) { stage.props.seal=0; stage.props.sealed_=i; matched=.45f; }
    void Swoosh(Keyboard k,V from)
    {
        // 推開的那半步和深度的變化都畫成滑過去；完全攤平時深度沒有意義，直接換。
        slip+=from-At; if(raw>=1) { if(stage.aside) slip.x=0; else slip.z=0; } was=At;
        flips++; combo=sinceFlip<1.9f?combo+1:0; sinceFlip=0; goal=body.flat?1:0; bonk=1; warnClock=noFloor=0; if(body.flat) stage.aside=body.aside; hud.Page(body.flat,body.aside); sound.Turn(body.flat,combo);
        if(body.flat) { punch=-1; if(raw<=0) { side=body.aside?(Mathf.Cos(yaw*Mathf.Deg2Rad)<-.2f?1:Mathf.Cos(yaw*Mathf.Deg2Rad)>.2f?-1:1):body.vx<-.2f || Mathf.Abs(body.vx)<=.2f && Mathf.Sin(yaw*Mathf.Deg2Rad)<-.2f?-1:1; Aim(0,true); } }
        else if(k!=null) { held=Thumbs.Walk; carry=held.magnitude>.3f && Mathf.Abs(held.x)>.35f*held.magnitude?Mathf.Sign(held.x):0; carryA=k.aKey.isPressed || k.leftArrowKey.isPressed; carryD=k.dKey.isPressed || k.rightArrowKey.isPressed; if(raw>=1) { lens.turn=0; yaw=stage.aside?90+side*90:side*90; } }
        PaintedStage.Burst(stage.dust,World(from+V.up*.6f),6);
    }

    // ---------------------------------------------------------------- 檢查點、掉落與拾取
    void Stand(int i) { trip.over=false; trip.Stand(i); Here(); raw=goal=0; stage.aside=false; hud.Page(false,false); }
    /// 鏡頭與畫面跟到小熊現在的位置；存檔時是攤平的，回來也是攤平的。
    void Here()
    {
        trip.notes.Clear(); raw=goal=body.flat?1:0;
        was=shown=At; slip=V.zero; acc=0; ground=body.y; yaw=90; side=1; lens.turn=0; lens.tilt=21; wantJump=carryA=carryD=waiting=false; carry=0; stage.aside=body.flat && body.aside; hud.Page(body.flat,body.aside);
    }
    void Drop(bool fell)
    {
        waiting=false; if(fell) { Ease.Failed(.4f); falls++; sectionFalls++; sound.Play("fall",.8f); PaintedStage.Burst(stage.goo,World(At+V.up*.4f),26); stage.bear.Hurt(); }
        else sound.Play("rip",.6f);
        mode=Mode.Fall; modeClock=fell?0:.12f; skipped=false; hud.hud.Say("");
    }
    void Reach(int i)
    {
        if(Drill.On) { sound.Play("flag",.7f); return; }
        stay=sectionFalls=0; sound.Play("flag",.7f); var f=stage.flags[i].localPosition; PaintedStage.Burst(stage.shine,World(f+V.up*2),14); if(!trip.hunting) hud.Title("",world.plan.flags[i].name,1.8f);
    }
    V Seen(FoldSpot s) => body.aside?new(body.X-1,s.y,s.z):new(s.x,s.y,body.flat?body.Z-1:s.z);

    // ---------------------------------------------------------------- 提示：只說眼前這一步，卡久了才講明白
    void Tips(float dt)
    {
        warnClock-=dt; noFloor-=dt; if(warnClock>0) { hud.hud.Say(dangerous?"紙人或紙輪就在這裡，壓下去會撞在一起。等它走開":"這張紙太大，壓不下去。往空的地方走一步"); return; } if(noFloor>0) { hud.hud.Say("腳下只是影子，底下沒有地。先走到有邊框的紙上再撐開"); return; }
        if(trip.hunting) { hud.hud.Say(""); return; }
        bool plain; string t=chapter is 0 or 4?Hint(out plain):SideHints.For(trip,chapter,stay,sectionFalls,out plain); t=Told(t); if(t!=tip) { tip=t; said=0; } said+=dt; hud.hud.Say(said<11 || plain?t:"");
    }
    string Hint(out bool plain)
    {
        float x=body.X; bool f=body.flat; plain=stay>26 || sectionFalls>=3; if(chapter==4 && mark==3) return SideHints.Pins(trip,stay,out plain);
        switch(chapter==0?Mathf.Min(mark,3):mark+4)
        {
            case 0:
                if(x<6.4f) return f?"":clock<4 || flips>0?"":"WASD 走路，空白鍵跳過盆栽";
                if(f && x<8.2f) return "招牌擋住了。按 Tab 撐開，看看它有多薄";
                if(x<12.6f) return f?"":"招牌只有一張紙厚，從旁邊繞過去";
                if(!f && x<27) return x<20?"橋斷在兩邊。按 Tab（或滑鼠右鍵）把世界壓扁":"前面還有路嗎？壓扁看看";
                if(f && x<20.9f) return "遠近不見了，兩座橋連成一條，直接走過去"; return "";
            case 1:
                if(f && x<38.4f) return "招牌連成一面牆。按 Tab 撐開，從旁邊繞";
                if(!f && x<38.4f) return "";
                if(!f) return plain?"站在對街攤子的正前方按 Tab，攤車和雨棚就是樓梯":"圍牆太高了。對街的攤子，看起來像什麼？";
                return x<47?"跳上攤車，再跳上雨棚，翻過圍牆":"";
            case 2:
                if(hasKey) return trip.door>0?"":!f && body.y>2?"":f && x>61 && body.y>2?"":"拿到鑰匙了！去開右邊的鐵捲門";
                if(f && x<55.7f) return "房子攤平以後，外牆進不去。撐開再找路";
                if(f) return body.y>2.5f?"往右跳，就能拿到鑰匙":plain?"踩書桌，再跳上書架":"現在你在房子裡面了。鑰匙掛在哪裡？";
                return plain?"從房子旁邊走到書桌前，站在兩面牆中間再按 Tab":"鑰匙掛在搆不到的地方。壓扁之前，先想好站在哪裡";
            case 3:
                if(x<94) return f?(x<79?"木板只會前後晃，壓扁以後就不動了":""):plain?"站在碼頭邊按 Tab，三塊木板會排成一條路":"木板晃個不停。壓扁之後，它還會動嗎？";
                return f?(x<98?"紫霧紙輪擋住整條路。撐開看看它有多厚":x<101?"快撐開！紙輪從側面看只有一張紙厚":""):x<100.5f?"從紙輪旁邊走過去":x<109?"過了紙輪，再壓扁一次就能換到另一座橋":"";
            case 4: return stay<7 || plain && sectionFalls>=2?"路斷了就壓扁，紙牆擋住就撐開。邊跑邊翻頁！":"";
            case 5: return x>157.5f?"":plain?"撐開起跳，飛過電線桿以後，人還在空中時按 Tab":"電線桿太高，對面又太遠。人在半空也能翻頁";
            case 6:
                if(x<168.6f) return ""; if(body.y>2.5f) return f && x>173.4f?"這條是死路。退回去，換個方法下去":plain?"撐開，從高台前端往前跳，掉到一半再按 Tab":"遠處的板子蓋住了下面那條路。怎麼從它底下鑽過去？"; return body.y<-1?"側門就在前面！":"";
        }
        return "";
    }

    // ---------------------------------------------------------------- 縫側門：每翻一次頁就縫一針；縫到第四針紫霧會扯一次，摺摺來壓住
    void Sew(float dt,bool turn)
    {
        if(!skipped && modeClock>1.1f) { skipped=true; hud.hud.Flash(new Color(1,.97f,.89f,1)); trip.body.Place(188.6f,-3.4f,.4f); was=shown=At; slip=V.zero; raw=goal=0; stage.aside=false; yaw=95; Aim(0,true); sound.Play("flag",.5f); modeClock=1.2f; }
        if(!skipped) return;
        body.vx=body.vz=0; body.flat=goal>0; yaw=Mathf.LerpAngle(yaw,95,dt*5); snap=Mathf.Max(0,snap-dt);
        if(modeClock>1.6f && sewn==0 && snapped==0) hud.hud.Say(Thumbs.Say("六片都回來了！按 Tab 翻頁，一針一針把裂縫縫起來","六片都回來了！按「翻頁」，一針一針把裂縫縫起來")); else if(sewn>0) hud.hud.Say(snap>0?"":sewn<6?(snapped>0?$"摺摺壓住了，繼續縫　{sewn}／6":$"再翻一次，線就穿過去了　{sewn}／6"):"");
        wantTurn=turn && modeClock>1.3f && snap<=0 || wantTurn;
        if(sewn==4 && snapped==0 && raw==goal && sinceFlip>.6f)
        {
            snapped=1; sewn=2; snap=2.3f; wantTurn=false; sound.Play("rip",1); sound.Play("hunt",.6f); PaintedStage.Burst(stage.goo,World(Gate+new V(0,2.6f,-1)),36); bonk=0; hud.Title("紫霧又扯開了！","",1.1f);
        }
        if(snapped==1 && snap<1.25f) { snapped=2; helper=new SideCat(stage,transform,Gate+new V(-2.6f,2.4f,-1.1f),5.2f); sound.Play("meow",1); hud.Title("摺摺來幫忙了","",1.5f); PaintedStage.Burst(stage.shine,World(Gate+new V(0,2.4f,-1)),24); }
        if(wantTurn && sewn<6 && snap<=0 && !(sewn==4 && snapped==0) && Mathf.Abs(raw-goal)<.35f)
        {
            wantTurn=false; goal=1-goal; sinceFlip=0; flips++; if(goal>0) punch=-1; sound.Turn(goal>0,sewn); sound.Play("stitch_"+sewn); sewn++; stage.bear.Bounce(.4f); modeClock=2;
            PaintedStage.Burst(stage.shine,World(Gate+new V(0,.55f+(sewn-1)*.78f,-1)),16);
        }
        if(sewn==6 && raw==goal && modeClock>2.75f) { mode=Mode.Win; modeClock=0; skipped=false; finished=true; kept=null; hud.hud.Say(""); hud.hud.Flash(new Color(1,.97f,.85f,.9f)); sound.Play("win",1.1f); if(music) music.Narrow(0); stage.bear.cheering=true; if(helper!=null) helper.Set(Gate+new V(-2.6f,7.62f,-.2f),5.2f); for(int i=0;i<5;i++) PaintedStage.Burst(stage.confetti,World(Gate+new V(-5+i*2.5f,5.6f,-2)),26); }
    }
    bool wantTurn, gateOn=true, closing;
    bool Win(float dt,bool jump)
    {
        foreach(var f in stage.friends) f.Come(Gate,modeClock-.7f);
        if(modeClock>3.4f && goal<1) { goal=1; punch=-1; sound.Turn(true,4); sound.Play("meow",.8f); }
        if(modeClock>3.9f && !skipped) { skipped=true; hud.Title("側門縫好了！",$"星星 {stars}／{starsAll}　紙鶴 {cranes}／{cranesAll}",4.2f); for(int i=0;i<4;i++) PaintedStage.Burst(stage.confetti,World(Gate+new V(-5+i*3.2f,6.4f,-2)),22); }
        // 最後把整張畫面當成書的最後一頁，翻過去就是封底。
        if((modeClock>8.2f || jump && modeClock>4.8f) && !closing) { closing=true; hud.Title("","",0); page.Take(stage.view,true); sound.Play("page",1); }
        if(closing && page.Done) { Complete(true); return true; }
        return false;
    }

    // ---------------------------------------------------------------- 鏡頭與畫面
    void Aim(float dt,bool snap)
    {
        slip=V.Lerp(slip,V.zero,snap?0:1-Mathf.Exp(-14*dt)); shown=V.Lerp(was,At,mode==Mode.Play && raw==goal?Mathf.Clamp01(acc/FoldWorld.Tick):1)+slip;
        bool end=AtGate; float grip(float r) => snap?1:1-Mathf.Exp(-r*dt);
        ground=body.grounded?body.y:Mathf.Clamp(ground,body.y-2.3f,body.y+.3f);
        float ahead=raw>0?1.7f*side:1.7f; V a=shown+new V(0,1.35f,0), b=stage.aside?new(shown.x,ground+2.15f,shown.z-ahead):new(shown.x+ahead,ground+2.15f,shown.z);
        if(end) { a=Gate+new V(-1.6f,2.6f,-1); b=Gate+(mode==Mode.Intro?new V(1.2f,4.5f,-1.2f):new V(.6f,3.4f,-1.2f)); }
        lens.look3=new(Mathf.Lerp(lens.look3.x,a.x,grip(end?2.6f:16)),Mathf.Lerp(lens.look3.y,a.y,grip(end?2.6f:8)),Mathf.Lerp(lens.look3.z,a.z,grip(end?2.6f:12)));
        bool still=raw<=0 && !end; lens.look2=new(stage.aside?b.x:Mathf.Lerp(lens.look2.x,b.x,still?1:grip(end?2.6f:5.5f)),Mathf.Lerp(lens.look2.y,b.y,still?1:grip(end?2.6f:5)),end?Mathf.Lerp(lens.look2.z,b.z,grip(4)):stage.aside?Mathf.Lerp(lens.look2.z,b.z,still?1:grip(5.5f)):b.z);
        // 2D 看著的點永遠跟得上人：再快也不會跑出畫面。
        if(!end) { lens.look2.x=Mathf.Clamp(lens.look2.x,shown.x-3.2f,shown.x+3.2f); lens.look2.z=Mathf.Clamp(lens.look2.z,shown.z-3.2f,shown.z+3.2f); lens.look2.y=Mathf.Clamp(lens.look2.y,shown.y-2.2f,shown.y+2.6f); }
        float wide=end && mode==Mode.Intro?1.38f:mode==Mode.Sew?1.46f:mode==Mode.Win?1.44f:trip.hunting?1.12f:1; lens.wide=Mathf.Lerp(lens.wide,wide,snap?1:grip(end?2.2f:9));
        lens.skew=Mathf.Lerp(lens.skew,end?-56:FoldLens.Skew,snap?1:grip(end?2.0f:6)); if(end) { lens.turn=Mathf.Lerp(lens.turn,0,grip(3)); lens.tilt=Mathf.Lerp(lens.tilt,15,grip(2)); }
        if(punch>0) punch=Mathf.Max(0,punch-dt*3.4f); lens.punch=punch>0?-.030f*punch*Mathf.Cos((1-punch)*9):0;
        lens.shake=bonk<1?1-bonk:mode==Mode.Intro?Mathf.Clamp01(2.2f-modeClock)*(modeClock>1.5f?1:0):0; float press=raw<=0 && bonk<1?.17f*Mathf.Sin(Mathf.PI*bonk):0; lens.fold=stage.fold=Mathf.Max(raw,press);
        stage.chest=end?V.Lerp(shown,new V(Gate.x,shown.y,Gate.z),grip(99))+V.up*.75f:shown+V.up*.75f; stage.peek=end?0:1;
        lens.aside=stage.aside; lens.Aim();
    }

    void Draw(float dt)
    {
        // 小熊：3D 朝著跑的方向，2D 固定側臉，轉身時像紙片一樣翻面。
        float speed=new Vector2(body.vx,body.vz).magnitude; bool moving=raw==goal;
        if(raw>=.5f) { if(mode==Mode.Play && Mathf.Abs(body.vx)>.4f) side=Mathf.Sign(body.vx); card=Mathf.MoveTowards(card,side,dt*11); }
        else { if(speed>.4f && mode==Mode.Play) yaw=Mathf.LerpAngle(yaw,Mathf.Atan2(body.vx,body.vz)*Mathf.Rad2Deg,1-Mathf.Exp(-16*dt)); card=Mathf.MoveTowards(card,1,dt*9); }
        stage.hero.localPosition=shown; stage.hero.localScale=new(Mathf.Abs(card)<.06f?.06f:card,1,1); stage.bear.transform.localRotation=Quaternion.Euler(0,Mathf.LerpAngle(mode==Mode.Win?205:yaw-(stage.aside?90:0),mode==Mode.Win?180:122,raw),0); stage.hero.localRotation=Quaternion.Euler(0,stage.aside?90:0,0);
        bearRun=Mathf.Lerp(bearRun,Mathf.Clamp01(speed/FoldBody.Run),1-Mathf.Exp(-14*dt)); stage.hero.gameObject.SetActive(!(mode==Mode.Intro && !skipped) && !(mode==Mode.Fall && !skipped && modeClock>.10f));
        stage.bear.Pose(bearRun,body.grounded || mode is Mode.Sew or Mode.Win,body.vy,moving?dt:dt*.2f);
        for(int i=0;i<raised.Length && i<stage.flags.Length;i++) { raised[i]=Mathf.MoveTowards(raised[i],i<=mark?1:0,dt*2.6f); stage.Raise(i,raised[i],clock); }
        float spin=(1-raw)*(clock*110%360)+(stage.aside?raw*90:0);
        for(int i=0;i<stage.stars.Length;i++) if(!trip.got[i] && Mathf.Abs(world.plan.stars[i].x-shown.x)<60) { var s=world.plan.stars[i]; stage.stars[i].localPosition=new(s.x,s.y+.09f*Mathf.Sin(clock*3+i),s.z); stage.stars[i].localRotation=Quaternion.Euler(0,spin+(1-raw)*i*25,0); }
        for(int i=0;i<stage.cranes.Length;i++) if(!trip.found[i]) stage.cranes[i].localRotation=Quaternion.Euler(0,(1-raw)*(90+40*Mathf.Sin(clock*1.3f+i)),8*Mathf.Sin(clock*2.2f+i));
        if(stage.key && !hasKey) { var s=world.plan.key; stage.key.localPosition=new(s.x,s.y+.10f*Mathf.Sin(clock*2.6f),s.z); stage.key.localRotation=Quaternion.Euler(0,(1-raw)*(60+50*Mathf.Sin(clock*1.7f)),10*Mathf.Sin(clock*2)); }
        stage.Move(clock); stage.props.quiet=mode==Mode.Intro && !torn || mode is Mode.Sew or Mode.Win && skipped || mode==Mode.Win; stage.props.Tick(dt,clock,shown,raw); if(helper!=null) helper.Tick(dt,clock,1,shown,true); if(matched>0 && (matched-=dt)<=0) { sound.Play("seal",1); hud.hud.Flash(new Color(1,.93f,.6f,.5f)); hud.Title("疊對了！",trip.plan.seals[stage.props.sealed_].side==1?"天橋從書裡彈出來了":"門鎖打開了",2.2f); var q=trip.plan.seals[stage.props.sealed_]; PaintedStage.Burst(stage.shine,World(new V(q.x,q.y,q.z)),30); stay=0; }
        float gap=trip.hunting?shown.x-trip.roll:-1; hud.Chase(gap); sound.Bed("roll",trip.hunting && mode==Mode.Play?Mathf.Lerp(1,.35f,Mathf.Clamp01(gap/14)):0); if(stage.shutter) stage.shutter.gameObject.SetActive(trip.door<1 || raw>0 || shown.x<71.2f); if(AtGate) stage.Quiet(); else stage.Held(body,shown,moving);
        Gates(dt); stage.Tick(dt); hud.Tick(dt); if(music && mode!=Mode.Win) music.Narrow(raw*.8f);
    }
    void Gates(float dt)
    {
        bool near=AtGate || chapter==4 && shown.x>140; if(near!=gateOn) { gateOn=near; stage.tear.Show(near); foreach(var g in stage.gate) g.gameObject.SetActive(near); } if(!near) return;
        for(int i=0;i<6;i++)
        {
            loose[i]=Mathf.MoveTowards(loose[i],i<(mode is Mode.Sew or Mode.Win?6:mode==Mode.Intro?sewn:trip.pins*2)?0:1,dt*(mode==Mode.Intro?2.6f:1.5f)); float o=Mathf.SmoothStep(0,1,loose[i]), d=o*(1-stage.fold);
            float open=mode==Mode.Win && i>3?Mathf.SmoothStep(0,1,(modeClock-.25f)/.9f)*3.5f*(i==4?-1:1):0;
            stage.gate[i].localPosition=Gate+new V(open,.18f*d*Mathf.Sin(clock*1.8f+i*1.3f)+d*.18f,Scatter[i]*o+(open!=0?.25f:0)); stage.gate[i].localRotation=Quaternion.Euler(0,d*9*Mathf.Sin(clock*1.1f+i*2),0);
        }
        float left=1-sewn/6f; stage.haze=mode==Mode.Win?Mathf.MoveTowards(stage.haze,0,dt*1.2f):Mathf.MoveTowards(stage.haze,.25f+.75f*left,dt*.6f);
        stage.tear.Set(Gate+new V(0,.05f,-.42f),mode==Mode.Win?0:(torn?1.5f*Mathf.Pow(left,.8f)+.04f:0),torn?sewn:0,mode==Mode.Win?Mathf.Clamp01(1-modeClock*1.6f):1,clock,dt);
    }

    void Complete(bool won) { if(done==null) return; Shader.SetGlobalVector("_FoldInk",new Vector4(.8f,.93f,.86f,0)); var d=done; done=null; Shader.SetGlobalVector("_Fold",V.zero); d(won); }
}
}
