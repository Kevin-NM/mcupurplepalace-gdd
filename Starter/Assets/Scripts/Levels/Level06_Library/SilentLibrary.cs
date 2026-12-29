using System;
using System.Collections.Generic;
using MingChuan.CampusCore;
using MingChuan.Level06_Library;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// 06 應兆紀念圖書館《靜音金燈・無聲尋書》。一座夜間圖書館，六本走失的書，每一本的找法都不同。
/// 規則全部在 LibrarySim；這裡只管按鍵、鏡頭、聲音、館長的戲和提示文字。
public sealed partial class SilentLibrary : MonoBehaviour, ILevel, IKeepsake, IThumbs
{
    // 觸控時放寬的數字；電腦上都是 1。耳朵多靈、追趕多快、對準的角度、聚光時轉多快
    static float Deaf => Thumbs.Pick(1,.9f); static float Slower => Thumbs.Pick(1,.85f); static float Wide => Thumbs.Pick(1,1.35f); static float Steady => Thumbs.Pick(1,.85f);
    [Kept] static LibrarySim.Kept kept; readonly bool free=Free.On; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() => kept=null;
    /// 測試用：不是 null 就由它決定每一步的操作。
    internal static Func<LibrarySim,Pad> Driver;
    internal LibrarySim sim; internal SoundBoard sound; internal Camera eye; internal LibraryHud hud;
    readonly Transform[] books=new Transform[LibrarySim.Books], auras=new Transform[LibrarySim.Books]; readonly List<ShyBook> shy=new(); readonly Queue<(string text,float time)> lines=new();
    Action<bool> finish; LibraryHall hall; LibraryWings wings; LibraryFolk folk; LibraryLantern lamp; LibrarianOwl owl; ShyBook dawn;
    LibrarianOwl.Mood heard; Vector3 last; float yaw, pitch, owed, warn, idle, talk, ending=-1, owlEar, snore, rain, slide, roar, scoldFade; int placed, seed, told, said=-1, step; bool use, back, toss, over, wasMasked; string warning=""; readonly bool[] welcomed=new bool[5];

    public void Begin(Action<bool> done)
    {
        finish=done; me=this; transform.position=PaintedStage.Anchor(new(1800,100,0));
        seed=kept?.seed??UnityEngine.Random.Range(1,9999); sim=new LibrarySim(JsonUtility.FromJson<WingsPlan>(Resources.Load<TextAsset>("LibraryWings").text),JsonUtility.FromJson<HallPlan>(Resources.Load<TextAsset>("LibraryLayout").text),seed);
        sim.ear=Free.Times("ear")*Deaf; sim.brisk=Free.Times("walk"); sim.hunt=Free.Times("chase")*Slower; sim.wide=Wide; sim.calm=Free.Safe; if(kept!=null) sim.Restore(kept);
        View(); hall=gameObject.AddComponent<LibraryHall>(); hall.Build(); sound=SoundBoard.Open(transform,"LibraryHall");
        lamp=new GameObject("Lantern rig").AddComponent<LibraryLantern>(); lamp.Build(hall,eye.transform); owl=gameObject.AddComponent<LibrarianOwl>(); owl.Build(hall);
        wings=gameObject.AddComponent<LibraryWings>(); wings.Build(hall,sim,eye.transform);
        string[] names={"BookMoon","BookTide","BookIndex","BookStorm","BookGlass"}; Color[] glows={new(.16f,.30f,.75f),new(.08f,.50f,.46f),new(.18f,.50f,.16f),new(.34f,.22f,.70f),new(.70f,.34f,.55f)};
        for(int i=0;i<5;i++) { books[i]=hall.Take(names[i]); auras[i]=hall.Halo(books[i],glows[i]); auras[i].localScale=Vector3.one*1.3f; }
        folk=gameObject.AddComponent<LibraryFolk>(); folk.Build(hall,sim,wings,books[(int)Tome.Storm]); Readers(); books[(int)Tome.Dawn]=dawn.transform;
        hud=new GameObject("Library HUD",typeof(RectTransform)).AddComponent<LibraryHud>(); hud.transform.SetParent(transform,false); hud.Build(sim.ears.Count);
        Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false; Follow(); last=LibraryWings.U(sim.pos); owl.rested=Rested; told=sim.Count;
        for(int i=0;i<LibrarySim.Books;i++) if(sim.returned[i]) Shelve(i);
        if(Drill.On) { hud.Fade(false); return; }
        hud.Title("應兆紀念圖書館\n<size=26>靜音金燈・無聲尋書</size>",3.2f); hud.Fade(false); talk=3.4f;
        if(sim.Count==0) lines.Enqueue(("呼……六本……都不見了……呼……",4)); else lines.Enqueue(($"……你回來了。還差 {LibrarySim.Books-sim.Count} 本。",4));
        if(sim.Count==0) lines.Enqueue(("（館長睡得很淺。聲音圈碰到牠，牠就會醒）",4.5f));
    }

    void View()
    {
        eye=new GameObject("Reader").AddComponent<Camera>(); eye.transform.SetParent(transform,false); eye.nearClipPlane=SystemInfo.usesReversedZBuffer?.03f:.08f; eye.farClipPlane=48; eye.fieldOfView=62; eye.clearFlags=CameraClearFlags.SolidColor; eye.backgroundColor=new(.012f,.016f,.05f);
        var data=eye.gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing=true; data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var v=new GameObject("Grade").AddComponent<Volume>(); v.transform.SetParent(transform,false); v.priority=100; v.sharedProfile=Resources.Load<VolumeProfile>("LibraryGrade");
    }
    void Readers()
    {
        // 大廳每座書架留一本會偷看的書；晨曦之書躲在地下。
        var used=new HashSet<int>(); int n=0; void Cue(Vector3 p,string name) => At(p,name);
        foreach(var s in hall.plan.slots) if(used.Add(s.shelf)) { var b=new GameObject("Shy book").AddComponent<ShyBook>(); b.Build(hall,s,n++,false,Cue); b.transform.SetParent(hall.root,true); shy.Add(b); }
        dawn=new GameObject("Dawn book").AddComponent<ShyBook>(); dawn.Build(hall,hall.plan.slots[0],n,true,Cue);
    }

    // ---------------------------------------------------------------- 聲音
    /// 從某個位置傳來的聲音。校園的 AudioListener 留在原地，所以方位改用左右與遠近的音量表現。
    void At(Vector3 world,string name,float volume=1) { var (pan,near)=Ear(world); sound.Play(name,volume*near,pan); }
    (float pan,float near) Ear(Vector3 world) { Vector3 d=eye.transform.InverseTransformPoint(world); return (Mathf.Clamp(d.x/Mathf.Max(1,d.magnitude),-.85f,.85f),1/(1+d.sqrMagnitude*.022f)); }
    Vector3 World(System.Numerics.Vector3 p) => transform.TransformPoint(LibraryWings.U(p));
    void OwlSay(string name) { var (pan,near)=Ear(owl.Face); sound.Play(name,Mathf.Clamp(1.3f*near,.62f,1),pan); }
    void Play(Cue c)
    {
        bool step=c.name.EndsWith("step") || c.name.EndsWith("soft") || c.name is "tiptoe" or "land" or "crumple"; if(c.name=="flash") return;
        if(step) { sound.Play(c.name,c.volume,c.name is "land" or "crumple" or "paper_soft"?0:sim.stride%(2*Mathf.PI)<Mathf.PI?-.08f:.08f); return; }
        if(c.name=="owl_hush") { OwlSay(c.name); return; }
        // 雷聲、鐘聲和提醒類不隨距離變小；其餘照位置。
        if(c.name.StartsWith("thunder") || c.name.StartsWith("bloom") || c.name is "maze_chime" or "maze_slide" or "finale" or "book_home" or "chase" or "escaped" or "gate" or "glass_done" or "guard_bell" or "worm_squeal") { var (pan,_)=Ear(World(c.at)); sound.Play(c.name,c.volume,c.name.StartsWith("thunder")?-.35f:pan*.6f); return; }
        At(World(c.at),c.name,c.volume);
    }
    /// 持續的聲音：睡著的呼吸、窗外的雨、滑動的書架、地下的騷動。
    void Beds(float dt)
    {
        var mood=owl.mood; if(mood!=heard) { if(mood==LibrarianOwl.Mood.Peeking && heard==LibrarianOwl.Mood.Asleep) OwlSay("owl_stir"); if(mood==LibrarianOwl.Mood.Awake && sim.scold<=0 && heard!=LibrarianOwl.Mood.Talking) OwlSay("owl_wake"); heard=mood; }
        bool asleep=mood==LibrarianOwl.Mood.Asleep && (sim.Count<4 || ending>13); owlEar=Mathf.MoveTowards(owlEar,asleep && wings.Seen(0)?1:0,dt*(asleep?.5f:4)); sound.Bed("owl_sleep",owlEar*Mathf.Min(1,1.25f*Ear(owl.Face).near),1.002f);
        float near=0; foreach(var e in sim.ears) if(e.kind==EarKind.Guard && e.room==sim.Room && e.alert<45) near=Mathf.Max(near,Ear(World(e.Head)).near); snore=Mathf.MoveTowards(snore,sim.scold>0?0:near,dt*1.5f); sound.Bed("guard_snore",snore,1.002f);
        rain=Mathf.MoveTowards(rain,sim.Room==Hall.Storm?1:wings.Seen(2)?.35f:0,dt*.9f); sound.Bed("rain",rain,1.002f); slide=Mathf.MoveTowards(slide,sim.Room==Hall.Maze && sim.Sliding?1:0,dt*4); sound.Bed("maze_roll",slide,1.002f); roar=Mathf.MoveTowards(roar,sim.chase?1:0,dt*2); sound.Bed("vault_roar",roar,1.002f);
    }

    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => over; bool ILevel.Cleared => sim!=null && sim.finished; string ILevel.LeaveNote => "再進來時，還回去的書都還在"; string ILevel.Here => $"還回 {sim.Count} / {LibrarySim.Books} 本書";
    /// 站在哪裡、手上拿著什麼也記。正被追著跑或剛吵醒館長的時候只記書。
    void ILevel.Keep() { kept=sim.Keep(seed); if(!sim.chase && sim.scold<=0 && sim.grounded && sim.pos.Y<.3f && sim.pos.Y>-.1f) { kept.spot=new[]{sim.pos.X,sim.pos.Y,sim.pos.Z,yaw}; kept.carrying=sim.carrying; kept.papers=sim.papers; } }
    void ILevel.Leave() { if(over) return; over=true; finish(sim.finished); }
    void ILevel.Paused() { use=back=toss=false; }
    (int,int) IKeepsake.Gathered { get { int n=0; foreach(bool b in sim.plates) if(b) n++; return (n,sim.plates.Length); } } bool IKeepsake.Feat => sim.scolds==0;
    void OnDestroy() { if(sim!=null && !free) kept=sim.finished?null:sim.Keep(seed); }

    // ---------------------------------------------------------------- 觸控的鍵：右手一顆聚光（按住還能拖著瞄）、一顆依準星變字的動作，有紙團才有丟
    static SilentLibrary me;
    static readonly ThumbPlan hands=new(){ pad=ThumbPlan.Pad.Stick, look=true, buttons=new[]
    {
        new ThumbPlan.Button("聚光",Key.Space,140,124,156).Aim, new ThumbPlan.Button(() => me?me.Act():null,Key.E,306,100,128), new ThumbPlan.Button(() => me && me.Able && me.sim.aimed==LibrarySim.Aimed.Mirror?"往左轉":null,Key.Q,448,96,124),
        new ThumbPlan.Button(() => me && me.Able && me.sim.papers>0 && !me.sim.flying?"丟紙團":null,Key.F,120,286,112), new ThumbPlan.Button("回入口",Key.R,-60,548,92)
    }}, skip=new(){ tap=Key.E };
    ThumbPlan IThumbs.Thumbs => over || sim==null?null:sim.finished?skip:hands;
    bool Able => sim!=null && sim.scold<=0 && !sim.finished;
    string Act() => !Able?null:sim.aimed switch { LibrarySim.Aimed.Desk=>"歸還", LibrarySim.Aimed.Book=>sim.carrying<0?"拿書":null, LibrarySim.Aimed.Paper=>"撿紙團", LibrarySim.Aimed.Plate=>"收下", LibrarySim.Aimed.Catalogue=>sim.cardRead?null:"抽卡片", LibrarySim.Aimed.Guess=>"抽出", LibrarySim.Aimed.Pull=>"按住抽", LibrarySim.Aimed.Mirror=>"往右轉", _=>null };

    // ---------------------------------------------------------------- 每一格
    void Update()
    {
        float dt=Mathf.Min(Time.deltaTime,.1f); var k=Keyboard.current; if(k==null || over) return; var m=Mouse.current; Vector2 mouse=m?.delta.ReadValue()??Vector2.zero;
        if(sim.finished) { Finale(dt,k); return; }
        bool free=sim.scold<=0, hold=k.spaceKey.isPressed || m?.leftButton.isPressed==true || m?.rightButton.isPressed==true; use|=k.eKey.wasPressedThisFrame; back|=k.qKey.wasPressedThisFrame; toss|=k.fKey.wasPressedThisFrame;
        if(k.rKey.wasPressedThisFrame && free && !Drill.On) { sim.Retreat(); Warn("回到這一區的入口，書都還在"); }
        if(free && Driver==null) { float turn=.11f*(hold?Steady:1); yaw+=mouse.x*turn; pitch=Mathf.Clamp(pitch-mouse.y*turn,-75,75); }
        owed+=dt; int count=0; while(owed>=LibrarySim.Dt && count++<16)
        {
            owed-=LibrarySim.Dt; last=LibraryWings.U(sim.pos); int was=sim.placed;
            var pad=Driver?.Invoke(sim)??(Thumbs.On?new Pad{X=Thumbs.Walk.x,Z=Thumbs.Walk.y,Yaw=yaw,Pitch=pitch,Sneak=!k.leftShiftKey.isPressed,Focus=hold,Use=use,Back=back,Toss=toss,Hold=k.eKey.isPressed}:new Pad{X=k.dKey.ReadValue()-k.aKey.ReadValue(),Z=k.wKey.ReadValue()-k.sKey.ReadValue(),Yaw=yaw,Pitch=pitch,Sneak=k.leftShiftKey.isPressed || k.rightShiftKey.isPressed,Focus=hold,Use=use,Back=back,Toss=toss,Hold=k.eKey.isPressed});
            use=back=toss=false; sim.Step(pad); if(Drill.On) Watch(); if(Driver!=null) { yaw=pad.Yaw; pitch=pad.Pitch; } if(sim.tip!=LibrarySim.Hint.None) Hint(sim.tip); if(sim.placed!=was) Follow(); if(sim.finished) break;
        }
        if(count>=16) owed=0;
        foreach(var c in sim.cues) Play(c); sim.cues.Clear(); foreach(var r in sim.ripples) wings.Pulse(r); sim.ripples.Clear();
        if(!free || sim.scold>0) Scolded(dt); else eye.fieldOfView=Mathf.Lerp(eye.fieldOfView,sim.chase?70:62,1-Mathf.Exp(-6*dt));
        Look(Mathf.Clamp01(owed/LibrarySim.Dt)); lamp.Tick(sim.focus,mouse,sim.walking,sim.sneaking,dt); Sync(dt); if(sim.Count!=told) Returned();
        string tip=Tip(dt,out float progress,out bool target); hud.Say(Drill.On?"":tip); hud.Show(sim,eye,transform.position,progress,target,dt); Beds(dt); Speech(dt);
    }
    void Follow() { if(sim.placed==placed) return; placed=sim.placed; yaw=sim.turnTo; pitch=0; last=LibraryWings.U(sim.pos); eye.fieldOfView=62; if(hud) hud.Fade(false); }
    void Look(float t)
    {
        float bob=Mathf.Sin(sim.stride*2)*(sim.sneaking?.010f:.026f); duck=Mathf.Lerp(duck,sim.sneaking?1.34f:1.5f,1-Mathf.Exp(-10*Time.deltaTime)); eye.transform.localPosition=Vector3.Lerp(last,LibraryWings.U(sim.pos),t)+Vector3.up*(duck+(sim.grounded?bob:0)); eye.transform.localRotation=Quaternion.Euler(pitch,yaw,0);
    }
    float duck=1.5f;

    float Rested => sim.Count/6f;
    void Sync(float dt)
    {
        wings.Show(dt); folk.Show(eye.transform.position,dt); hall.portrait.localRotation=Quaternion.Euler(0,Mathf.SmoothStep(0,112,sim.portrait),0); for(int i=0;i<hall.steps.Count;i++) { hall.steps[i].life=sim.steps[i]; hall.steps[i].home.y=sim.StepHeight(i); }
        foreach(var e in hall.portraitEyes) { Vector3 d=e.position-eye.transform.position; e.GetChild(0).localPosition=new Vector3(0,Mathf.Clamp(-d.y*.02f,-.022f,.022f),Mathf.Clamp(-d.z*.012f,-.034f,.034f)); }
        foreach(var b in shy) if(b.isActiveAndEnabled) b.Tick(lamp,eye.transform.position,dt);
        var o=sim.ears[0]; owl.rested=Mathf.MoveTowards(owl.rested,Rested,dt*.25f); if(ending<0) owl.mood=sim.scold>0 && sim.caughtBy.kind==EarKind.Owl?LibrarianOwl.Mood.Scolding:hud.Speaking && sim.Count>0 && sim.Room==Hall.Main?LibrarianOwl.Mood.Talking:o.alert>70?LibrarianOwl.Mood.Awake:o.alert>30?LibrarianOwl.Mood.Peeking:LibrarianOwl.Mood.Asleep; owl.Watch(eye.transform.position,dt);
        for(int i=0;i<LibrarySim.Books;i++)
        {
            if(sim.returned[i]) continue; var b=books[i]; bool mine=sim.carrying==i; if(auras[i]) auras[i].localScale=Vector3.one*(mine?0:1.3f+.15f*Mathf.Sin(Time.time*2.2f+i));
            if(mine)
            {
                b.gameObject.SetActive(true); LibraryHall.Shadows(b,false); Vector3 goal=eye.transform.TransformPoint(new Vector3(-.24f,-.20f+.006f*Mathf.Sin(Time.time*2),.46f)); b.position=(b.position-goal).sqrMagnitude>9?goal:Vector3.Lerp(b.position,goal,1-Mathf.Exp(-16*dt)); b.rotation=Quaternion.Slerp(b.rotation,eye.transform.rotation*Quaternion.Euler(-14,66,8),1-Mathf.Exp(-14*dt)); b.localScale=Vector3.Lerp(b.localScale,Vector3.one*.33f,1-Mathf.Exp(-10*dt)); continue;
            }
            if(i==(int)Tome.Dawn) { b.gameObject.SetActive(wings.Seen(4)); b.localScale=Vector3.one; dawn.Mimic(sim,eye.transform.position,dt); continue; }
            if(i==(int)Tome.Storm) { b.gameObject.SetActive(wings.Seen(2)); continue; }
            bool there=i switch { 0=>sim.portrait>.3f && wings.Seen(0), 1=>wings.Seen(0), 4=>sim.glassBook>.05f && wings.Seen(3), _=>false }; b.gameObject.SetActive(there); if(!there) continue;
            // 還沒找到的書漂在原地，封面慢慢轉向玩家。
            float grow=i==4?Mathf.SmoothStep(0,1,sim.glassBook):1; b.localPosition=LibraryWings.U(sim.BookPos(i))+Vector3.up*(.035f*Mathf.Sin(Time.time*1.7f+i)+(i==4?2.4f*(1-grow):0)); b.localRotation=Quaternion.Euler(0,(i==0?0:90)+14*Mathf.Sin(Time.time*.8f)+(i==4?720*(1-grow):0),4*Mathf.Sin(Time.time*1.1f)); b.localScale=Vector3.one*1.25f*Mathf.Max(.05f,grow);
        }
    }

    // ---------------------------------------------------------------- 館長
    static readonly string[][] talkLines={null,
        new[]{"嗯……？誰把書放回來了。","左邊的門開了。裡面有書蟲，輕一點。"},
        new[]{"兩本……你走路還算輕。","我書桌左邊是老閱覽室。地板會叫，等打雷再走。"},
        new[]{"我夢到有人在看書。……原來不是夢。","書桌右邊，彩窗室開了。隔著彩色玻璃照照看。"},
        new[]{"四本了。……我好像沒那麼想罵人了。"},
        new[]{"剩最皮的那一本，躲在地下。大門邊的鐵門開了。","那邊的書蟲喜歡光。你的燈，可以帶路，也可以騙人。"}};
    void Returned() { told=sim.Count; for(int i=0;i<LibrarySim.Books;i++) if(sim.returned[i]) Shelve(i); if(told is 0 or >5) return; lines.Clear(); talk=.9f; foreach(var t in talkLines[told]) lines.Enqueue((t,4.2f)); if(told!=4) sound.Play("door_open",.8f,told==1?-.5f:told==2?-.3f:told==3?.3f:0); }
    void Shelve(int i) { var b=books[i]; b.gameObject.SetActive(true); b.SetParent(hall.root,false); if(auras[i]) auras[i].localScale=Vector3.zero; b.localPosition=new((i-2.5f)*.205f,1.73f-(i==(int)Tome.Dawn?.23f:0),12.60f); b.localRotation=Quaternion.identity; b.localScale=Vector3.one*.92f; LibraryHall.Shadows(b,true); }
    void Speech(float dt) { talk-=dt; if(talk>0 || lines.Count==0) return; if(sim.Room!=Hall.Main && sim.Count>0) { lines.Clear(); return; } var (text,time)=lines.Dequeue(); hud.Speak(text,time); talk=time+.3f; if(text[0]!='（') OwlSay("owl_talk"); }

    void Scolded(float dt)
    {
        // 鏡頭被拉向聽見你的那一個，熄燈後回到這一區的入口。
        if(scoldFade<=0) { scoldFade=1; Ease.Failed(); lamp.Snuff(3.2f); hud.Shout(sim.caughtBy.kind==EarKind.Worm?"啾———！":sim.caughtBy.kind==EarKind.Owl?"噓———！":"鈴鈴鈴！",1.9f); lines.Clear(); }
        if(sim.scold<=0) { scoldFade=0; Warn(sim.Room switch { Hall.Main=>Thumbs.Say("太吵了！按住 Shift 踮腳，地毯比木地板安靜","太吵了！搖桿輕輕推是踮腳，地毯比木地板安靜"), Hall.Maze=>"書蟲聽見了。鐘響後書架滑動時可以放心跑", Hall.Storm=>"吵醒警衛了。等雷聲響起來再踩木板", Hall.Glass=>"警衛醒了。鏡子慢慢轉，一次一格", _=>"聽見腳步或看見光，牠們就會過來。先把牠們引開" }); return; }
        Vector3 d=transform.InverseTransformDirection((sim.caughtBy.kind==EarKind.Owl?owl.Face:World(sim.caughtBy.Head))-eye.transform.position); yaw=Mathf.LerpAngle(yaw,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,1-Mathf.Exp(-9*dt)); pitch=Mathf.LerpAngle(pitch,-Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg,1-Mathf.Exp(-9*dt)); eye.fieldOfView=Mathf.Lerp(eye.fieldOfView,40,1-Mathf.Exp(-5*dt)); if(sim.scold<.7f) hud.Fade(true);
    }

    // ---------------------------------------------------------------- 提示
    void Warn(string text) { warning=text; warn=2.6f; }
    void Hint(LibrarySim.Hint h) => Warn(h switch { LibrarySim.Hint.Fell=>"落地聲太大了", LibrarySim.Hint.Crumpled=>Thumbs.Say("踩到紙團了。踮腳會安靜很多，也可以按 E 撿起來","踩到紙團了。踮腳會安靜很多，也可以撿起來"), LibrarySim.Hint.Bumped=>"撞到書蟲了！牠靠耳朵認路，站著別動就會繞過去", LibrarySim.Hint.Wrong=>"哈啾！拿錯了。再看一次卡片上的排數和圖案", _=>"畫像怕吵。站著別動，慢慢照" });
    string Tip(float dt,out float progress,out bool target)
    {
        progress=0; target=false; if(sim.scold>0) return ""; string at=""; int room=(int)sim.Room;
        switch(sim.aimed)
        {
            case LibrarySim.Aimed.Desk: at=Tap+$"歸還《{LibrarySim.Names[sim.aimedAt]}》"; break;
            case LibrarySim.Aimed.Book: at=sim.carrying>=0?"先把手上的書還給館長":Tap+$"輕輕拿起《{LibrarySim.Names[sim.aimedAt]}》"; break;
            case LibrarySim.Aimed.Paper: at=Thumbs.Say("按 E 撿起紙團，按 F 丟出去引開注意","撿起紙團，可以丟出去引開注意"); break;
            case LibrarySim.Aimed.Plate: at=Tap+"收下藏書票"; break;
            case LibrarySim.Aimed.Catalogue: at=sim.cardRead?"索書號在右邊的卡片上":Tap+"抽一張目錄卡"; break;
            case LibrarySim.Aimed.Guess: at=Tap+(sim.cardRead?"抽出這本，先對一下排數和圖案":"抽出這本，還不知道是不是它"); break;
            case LibrarySim.Aimed.Pull: at=sim.Thunder>0?Thumbs.Say("按住 E，趁打雷慢慢抽出來","按住不放，趁打雷慢慢抽出來"):Thumbs.Say("等下一次打雷，再按住 E 抽出來","等下一次打雷，再按住抽出來"); progress=sim.pull; break;
            case LibrarySim.Aimed.Mirror: at=Thumbs.Say("E 往右轉、Q 往左轉鏡子（會吱嘎響）","轉鏡子，一次一格（會吱嘎響）"); break;
        }
        if(sim.scan>0 && sim.portrait<=0) { progress=sim.scan; target=true; } if(sim.lockCharge>0 && !sim.gateOpen) { progress=sim.lockCharge; target=true; } if(sim.litFlower>=0) { progress=sim.bloom[sim.litFlower]; target=true; } if(sim.stare>0) { progress=sim.stare/.55f; target=true; }
        warn-=dt; if(warn>0) return warning; if(at!="") { target=true; idle=0; return at; }
        if(sim.scan>0 && sim.portrait<=0) return "畫像好像有話要說……";
        if(sim.mothBlocks) return "紙蛾停在花上，光進不去。先把牠引開"; if(sim.Room==Hall.Vault && sim.lockCovered && sim.focus) return "書蟲擋住鎖了。照別的地方，牠會跟著光走";
        if(sim.prank==Prank.Dizzy && sim.Room==Hall.Vault) return "晨曦之書頭昏眼花，快靠近牠"; if(sim.shy) return "光太亮，牠不敢探頭。先放開燈，等牠露臉"; if(sim.chase) return "帶著《晨曦之書》衝上樓梯！";
        idle+=dt; if(!welcomed[room]) { idle=0; welcomed[room]=true; welcome=Thumbs.On && room==0?11.5f:7.5f; } welcome-=dt; if(sim.carrying>=0) return room==0?$"把《{LibrarySim.Names[sim.carrying]}》還到館長的書桌":$"帶著《{LibrarySim.Names[sim.carrying]}》，安靜走回大廳";
        if(welcome>0) switch(sim.Room) { case Hall.Main: return Thumbs.On?welcome>4.5f?"搖桿輕輕推是踮腳，推到底走得快，也比較吵":"按住「聚光」拖動，看看地毯上藏著什麼":"按住左鍵聚光，看看地毯上藏著什麼"; case Hall.Maze: return sim.returned[2]?"":"鐘響之後，書架會滑到別的位置。先去左手邊的目錄櫃"; case Hall.Storm: return sim.returned[3]?"":"每塊木板都會叫。看見閃電，等雷聲響了再走"; case Hall.Glass: return sim.returned[4]?"":"隔著彩色玻璃照，光會染色。水晶花只吃自己的顏色"; default: return sim.returned[5]?"":"圓形的鎖要用燈照開。書蟲也喜歡光，先引開牠們"; }
        if(idle<8) return ""; if(idle>15) { idle=0; step++; } return Nudge();
    }
    float welcome; static string Tap => Thumbs.Say("按 E ","");
    string Nudge()
    {
        switch(sim.Room)
        {
            case Hall.Maze: if(sim.returned[2]) return "這裡的書找到了，回大廳吧"; return !sim.cardRead?"門邊的目錄櫃抽得到卡片":step%2==0?$"往裡面走，找第{"一二三四"[sim.map.finds[sim.answer].row]}排":"地上發亮的銅星，是書架下一次會停的位置";
            case Hall.Storm: if(sim.returned[3]) return "這裡的書找到了，回大廳吧"; return step%2==0?"閃兩下的閃電，雷聲比較長":"警衛睡在最裡面，懷裡抱著一本書";
            case Hall.Glass: if(sim.returned[4]) return "這裡的書找到了，回大廳吧"; if(sim.AllBloomed) return "窗邊的石柱上，有一本書落下來了"; if(!sim.bloomed[0]) return "站在紅色玻璃後面，隔著它照紅花"; if(!sim.bloomed[1]) return "藍光照到鏡子會轉彎。鏡子可以轉"; return sim.mothSettled?"金色的光要轉兩次彎，才照得到金花":"紙蛾會追著光點跑。牠好像也喜歡牆邊的夜燈";
            case Hall.Vault: if(sim.returned[5]) return "都找到了"; return !sim.gateOpen?"先照遠遠的牆角，等書蟲爬過去，再回頭照鎖":"聽牠在哪裡偷笑。露臉的時候連續照到三次";
        }
        if(sim.Count==5 || sim.returned[0] && sim.returned[1] && step%2==0) { foreach(var d in sim.map.doors) if(sim.Count>=d.need && !sim.returned[d.room==4?5:d.room+1]) return $"「{d.name}」的門開著"; }
        if(!sim.returned[0] && sim.portrait<=0) return "足跡會在金光裡發亮，它通往哪裡？"; if(!sim.returned[1]) return sim.pos.Y>.4f?"紙階跟著潮水漲落。等它升到最高再跨上二樓":"二樓少了一段樓梯，照照書架旁的半空"; return "";
    }

    // ---------------------------------------------------------------- 收場：天亮了，換館長睡
    void Finale(float dt,Keyboard k)
    {
        float was=ending; ending=ending<0?0:ending+dt; if(was<0) { hud.Bare(); hud.Say(""); Shelve((int)Tome.Dawn); for(int i=0;i<LibrarySim.Books;i++) Shelve(i); sim.beamPath.Clear(); eye.fieldOfView=62; hall.Illuminate(true); lines.Clear(); foreach(var c in sim.cues) Play(c); sim.cues.Clear(); }
        bool At(float t) => was<t && ending>=t;
        if(At(1.6f)) { hud.Speak("六本，都回來了。",2.8f); OwlSay("owl_hoot"); } if(At(5.0f)) hud.Speak("你看，天亮了。",3.2f); if(At(5.4f)) sound.Play("sunrise"); if(At(9.2f)) { hud.Speak("這張借書證給你，永遠有效。",3.2f); OwlSay("owl_talk"); } if(At(12.8f)) { hud.Speak("換我睡了。……噓。",3); OwlSay("owl_talk"); }
        if(At(14.2f)) { int n=0; foreach(bool b in sim.plates) if(b) n++; hud.Ending("藏書歸位",$"藏書票 {n}／{sim.plates.Length}　　"+(n==sim.plates.Length?"整套收齊，館長把相簿送給你":sim.scolds==0?"一次都沒有吵醒館長":$"吵醒館長 {sim.scolds} 次")); }
        owl.mood=ending<13.2f?ending<1?LibrarianOwl.Mood.Pleased:LibrarianOwl.Mood.Talking:LibrarianOwl.Mood.Asleep; owl.rested=ending<13.2f?1:Mathf.MoveTowards(owl.rested,0,dt*.8f); hall.sunrise=Mathf.SmoothStep(0,1,(ending-4.6f)/4.5f);
        // 先看館長，天亮時轉去看窗，再轉回來。
        float window=Mathf.SmoothStep(0,1,(ending-4.8f)/1.6f)-Mathf.SmoothStep(0,1,(ending-8.2f)/1.4f); Vector3 face=transform.InverseTransformPoint(owl.Face)+Vector3.down*.35f,look=Vector3.Lerp(face,new Vector3(6,2.75f,11.4f),window),stand=Vector3.Lerp(new Vector3(0,1.62f,9.3f),new Vector3(-1.5f,1.7f,9.9f),window),d=look-eye.transform.localPosition; float ease=1-Mathf.Exp(-2.6f*dt); eye.transform.localPosition=Vector3.Lerp(eye.transform.localPosition,stand,ease); eye.transform.localRotation=Quaternion.Slerp(eye.transform.localRotation,Quaternion.LookRotation(d),ease);
        wings.Show(dt); foreach(var b in shy) b.Tick(lamp,eye.transform.position,dt); owl.Watch(eye.transform.position,dt); lamp.Tick(false,Vector2.zero,false,true,dt); lamp.Lower(ending/1.2f); Beds(dt); hud.Show(sim,eye,transform.position,0,false,dt);
        bool skip=ending>3 && (k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame) && ending<14; if(skip) { ending=14.1f; hall.sunrise=1; } if(ending>18.4f) hud.Fade(true); if(ending>19.4f) { over=true; finish(true); }
    }
}
