using System;
using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;

namespace MingChuan.Level15_Stop
{
/// 15 學生宿舍候車亭《末班車節拍：招手嗶卡》。左鍵招手攔車，右鍵嗶悠遊卡，全部靠耳朵。
/// 提示都藏在歌裡：喇叭叫完就招手，門鈴怎麼唱、兩拍後就怎麼嗶。幽靈車來了要忍住。
/// 時間只有一個來源：dspTime。畫面、判定、提示音都從同一條拍子算出來。
public sealed class LastBusGame : MonoBehaviour, ILevel, IKeepsake, IThumbs, IPauseSwitch
{
    // 觸控：左半邊是招手、右半邊是嗶卡，按哪裡都算，兩顆大鍵只是標示。時間直接讀手指碰到螢幕的那一刻，不等下一格。
    // 手機的聲音比較慢、每支都不同：判定放寬、門檻降低、亂按少扣一點
    static float Roomy => Thumbs.Pick(1,1.3f); static float Kind1 => Thumbs.Pick(1,.6f); static float Door => Thumbs.Pick(1,.85f);
    static LastBusGame me; static bool Live => me && !me.finished && !LevelPause.Frozen;
    static bool Hush => me.guide && me.guide.Holding;
    static string Left() => !Live?null:me.paused?"繼續":me.mode switch { Mode.Tune=>me.tuner.done?null:"跟著點", Mode.Menu=>"上場", Mode.Practice or Mode.Song=>Hush?"別按":"招手", Mode.Result=>me.won?"回校園":null, _=>null };
    static string Right() => !Live || me.paused?null:me.mode switch { Mode.Menu=>"再練", Mode.Practice or Mode.Song=>Hush?"別按":"嗶卡", Mode.Result=>me.won?null:"再等一班", _=>null };
    static readonly ThumbPlan hands=new(){ buttons=new[]
    {
        new ThumbPlan.Button(Left,Key.Z,-138,150,204).Quiet, new ThumbPlan.Button(Right,Key.X,138,150,204).Quiet,
        new ThumbPlan.Button(() => Live && !me.paused && me.mode is Mode.Menu or Mode.Practice or Mode.Result && !me.won?"校正":null,Key.C,62,660,92).Quiet, new ThumbPlan.Button(() => Live && !me.paused && (me.mode==Mode.Practice || me.mode==Mode.Tune && !me.tuner.done)?"跳過":Live && me.Switchable?StopGuide.Word:null,Key.Space,62,556,92).Quiet
    }};
    ThumbPlan IThumbs.Thumbs => finished?null:hands;
    /// 這一格碰到螢幕的手指。上面四分之一留給暫停、校正這些小鍵。
    void Fingers()
    {
        var s=Touchscreen.current; if(s==null) return; foreach(var t in s.touches)
        {
            if(!t.press.wasPressedThisFrame) continue; var p=t.startPosition.ReadValue(); if(p.y>Screen.height*.70f) continue; bool left=p.x<Screen.width*.5f; double when=t.startTime.ReadValue(); if(when<=0 || when>Time.realtimeSinceStartupAsDouble) when=Time.realtimeSinceStartupAsDouble;
            presses.Add((mode==Mode.Tune || paused || mode==Mode.Result && won || left?Press.Wave:Press.Tap,when));
        }
    }
    internal enum Mode { Load, Tune, Menu, Practice, Song, Result, End }
    const double Ahead=1.6; const int LeadBeats=4;
    Action<bool> done; internal StopStage stage; internal StopHud hud; internal StopGuide guide; internal StopBand band; internal StopJudge judge; internal readonly StopClock clock=new(); internal StopChart chart; internal StopTuner tuner;
    InputAction wave, tap; internal readonly StopFinger finger=new(); readonly List<(Press what,double time)> presses=new(); internal readonly List<BusRun> live=new(), song=new();
    internal Mode mode; internal double origin, latency, beat; internal bool paused, waking, finished, won; bool merging; internal float score; internal int lesson, wins, fails, tries, rewinds, lastErrorCount; internal double lastError; internal bool demo; BusRun drill; double restAt; bool sayAgain, rated, rode; int variant, hey; float quietFor; string tip="";
    /// 自由模式：歌曲速度直接改一拍多長，伴奏跟著變速；其他是判定與門檻。
    readonly float tempo=global::Free.Times(global::Free.Speed), need=global::Free.Safe?0:global::Free.Num("pass",StopJudge.Pass)*Door;
    StopJudge Judge() => new(Spb){wide=global::Free.Times("window")*Roomy,fine=global::Free.Times("stray")*Kind1};
    double Spb => chart.Beat/tempo; internal double Dsp(double b) => origin+b*Spb; double BeatAt(double dsp) => (dsp-origin)/Spb;

    public void Begin(Action<bool> finish)
    {
        done=finish; me=this; transform.position=PaintedStage.Anchor(new V(3400,220,0)); chart=StopChart.Read(); judge=Judge(); latency=StopTuner.Latency;
        stage=gameObject.AddComponent<StopStage>(); stage.Build(); band=new GameObject("Band").AddComponent<StopBand>(); band.transform.SetParent(transform,false); band.Build();
        clock.pulse=new GameObject("Pulse",typeof(AudioSource)).AddComponent<StopPulse>(); clock.pulse.transform.SetParent(transform,false);
        hud=new GameObject("Stop HUD",typeof(RectTransform)).AddComponent<StopHud>(); hud.transform.SetParent(transform,false); hud.Build(Thumbs.Say("左鍵 招手攔車　右鍵 嗶悠遊卡　空白鍵 跳過練習　R 重來　C 校正　H 提示　Esc 暫停","")); guide=new GameObject("Stop guide",typeof(RectTransform)).AddComponent<StopGuide>(); guide.transform.SetParent(transform,false); guide.Build(hud.hud);
        wave=new InputAction("wave",InputActionType.Button,"<Mouse>/leftButton"); tap=new InputAction("tap",InputActionType.Button,"<Mouse>/rightButton"); wave.performed+=c=>presses.Add((Press.Wave,finger.Exact(0,c.time,clock.zero))); tap.performed+=c=>presses.Add((Press.Tap,finger.Exact(1,c.time,clock.zero))); if(!Thumbs.On) { finger.Start(); wave.Enable(); tap.Enable(); }
        // 預設會把同一格裡「按下」和後面的「移動」合併，按下的時間就被往後挪；這一關要的是手指真正按下的那一刻
        merging=InputSystem.settings.disableRedundantEventsMerging; InputSystem.settings.disableRedundantEventsMerging=true;
        AudioSettings.OnAudioConfigurationChanged+=Device; Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false; clock.Clear(); origin=clock.Now; stage.Reset(0); StartCoroutine(Open());
    }

    IEnumerator Open()
    {
        hud.hud.Shout("末班車節拍",new Color(1,.86f,.46f),2.2f); yield return Wait(.9f); while(!band.Ready) yield return null; yield return Wait(1.2f); if(finished) yield break;
        if(!StopTuner.Saved) StartTune(); else if(keptBus>0 && keptHits!=null && !global::Free.On) RideOn(); else if(!StopTuner.Practiced && Ease.Teach) StartPractice(0); else StartMenu();
    }
    static IEnumerator Wait(float s) { for(float t=0;t<s;t+=Mathf.Min(Time.deltaTime,.05f)) yield return null; }

    // ---------------------------------------------------------------- 各階段的起點
    void Clean() { live.Clear(); drill=null; hud.Hide(); hud.Quiet(); hud.Road(-1); tip=""; presses.Clear(); }
    void StartVamp(double lead=.35) { origin=clock.Now+lead; band.tempo=tempo; band.Vamp(origin); stage.Reset(-lead/Spb); }
    void StartTune() { Clean(); mode=Mode.Tune; tuner=new StopTuner(); band.Silence(); origin=clock.Now+1.4; stage.Reset(-1.4/Spb); tuner.start=origin; for(int i=0;i<StopTuner.Clicks;i++) band.Cue("count",tuner.At(i),0,null,.5f); ShowTune(); }
    void ShowTune() => hud.Tune("先對一下拍子",Thumbs.Say("每聽到一聲「叩」，就按一下滑鼠左鍵","每聽到一聲「叩」，就點一下畫面"),Thumbs.Say("喇叭或藍牙耳機會慢一點點，量一次就會記住","手機喇叭會慢一點，藍牙耳機慢更多，量一次就會記住"),tuner.Heard);
    void StartMenu() { Clean(); StartVamp(); mode=Mode.Menu; hud.Menu(); }
    void StartPractice(int from) { Clean(); StartVamp(); mode=Mode.Practice; lesson=from; wins=fails=0; demo=true; variant=0; restAt=2; Teach(); }
    /// 從練習接到正式上場時，在小節線上換歌，不會斷拍。
    [Kept] static int keptBus, keptStrays; [Kept] static int[] keptHits;      // 存檔時唱到第幾班車，前面每一下按得怎樣
    void RideOn()
    {
        StartSong(false); int bus=Mathf.Clamp(keptBus,0,song.Count-1), k=0; for(int i=0;i<bus;i++) { foreach(var n in song[i].Notes) if(k+1<keptHits.Length) { n.grade=(Grade)keptHits[k]; n.error=keptHits[k+1]/10000f; k+=2; } if(k<keptHits.Length) song[i].caught=keptHits[k++]!=0; }
        judge.strays=keptStrays; keptBus=0; keptHits=null; Rewind(bus);
    }
    void StartSong(bool smooth)
    {
        double at=clock.Now+.9; if(smooth) { double b=Math.Ceiling((BeatAt(clock.Now)+2)/4)*4; at=Dsp(b); } Clean(); if(smooth) band.VampUntil(at); else band.Silence();
        song.Clear(); foreach(var p in chart.song) song.Add(new BusRun(p,p.at)); judge=Judge(); mode=Mode.Song; rated=rode=won=false; hey=0; score=0; origin=at; stage.Reset(BeatAt(clock.Now-latency)); band.tempo=tempo; band.Song(at,0,Dsp(chart.beats)); hud.Road(0); tip=StopGuide.On?Thumbs.Say("圈收到最小就按那一邊，打叉就別按","圈收到鍵上就點，打叉就別點"):"聽到喇叭再動，不用急";
    }

    static readonly string[] Hints={"叭、叭、叭，下一拍招手。門鈴叮叮，兩拍後照著嗶","門鈴唱叮叮、叮，你就嗶嗶、嗶","小巴喇叭又短又急：叭叭、招手、叮、嗶","低音喇叭叫兩輪，手也要招兩次","喇叭走音往下滑就是幽靈車，手放好別動","前兩聲很像公車，第三聲露餡就要忍住"};
    void Teach() { var l=chart.lessons[lesson]; hud.Lesson($"{lesson+1}/6　{l.title}",Hints[lesson],l.buses[0]); hud.State(demo?"先聽一次":"換你了！",!demo); }

    // ---------------------------------------------------------------- 按鍵
    void Handle(Press what,double time)
    {
        double dsp=clock.Dsp(time), b=BeatAt(dsp-latency);
        switch(mode)
        {
            case Mode.Tune: if(what==Press.Wave) { tuner.Press(dsp); stage.Wave(beat,Grade.Perfect,false); ShowTune(); } return;
            case Mode.Menu: if(what==Press.Wave) StartSong(true); else StartPractice(0); return;
            case Mode.Result: if(won) Leave(true); else if(Thumbs.On && what==Press.Tap) Again(); return;
            case Mode.Practice when demo: case Mode.Practice when drill==null: Free(what); return;
            case Mode.Practice or Mode.Song: break;
            default: return;
        }
        if(mode==Mode.Song && rated) { Free(what); return; }
        var r=judge.Hit(what,b,live);
        if(r.note!=null) Played(r.note,b);
        else if(r.caught!=null) { stage.Wave(b,Grade.Off,false); band.Now("wave",.4f,60); hud.Say("糟糕……",stage.bear.Head.position+V.up*.9f,stage.view,new Color(.42f,.16f,.56f),.8f); }
        else if(r.stray) { Free(what); if(mode==Mode.Practice) sayAgain=true; }
    }
    void Free(Press what) { if(what==Press.Wave) { stage.Wave(beat,Grade.Off,true); band.Now("swish",.35f); } else { stage.Tap(beat,Grade.Off,true); band.Now("nope",.32f); } }

    /// 準就清脆在調上，稍偏就走音，差很多就滑稽地失敗；三種聽得出來。
    void Played(Note n,double b)
    {
        lastError=n.error; lastErrorCount++; bool off=n.grade==Grade.Off; float tone=n.grade==Grade.Near?n.tone-.75f:n.tone; if(n.grade!=Grade.Perfect) Chip(n.error<0?"早了":"晚了",new Color(.80f,.30f,.08f)); else if(mode==Mode.Practice) Chip("剛好！",new Color(.05f,.42f,.28f));
        if(n.what==Press.Wave) { stage.Wave(b,n.grade,false); band.Now(off?"waveoff":"wave",.5f,off?0:tone); if(n.run.Gold && n.index>0) Ride(b); }
        else { stage.Tap(b,n.grade,false); band.Now(off?"tapoff":"tap",off?.36f:.32f,off?0:tone); stage.Board(b,off); }
    }
    void Chip(string s,Color c) => hud.Say(s,stage.bear.Head.position+V.up*.95f+V.right*.45f,stage.view,c,.55f);

    void Missed(Note n)
    {
        if(n.run.demo) return;
        if(n.what==Press.Tap) { stage.Bounce(beat); band.Now("tapoff",.30f); return; }
        if(n.run.Gold) { if(n.index>0) Ride(beat); else hud.Say("看你可憐，等你一下",Face(n.run),stage.view,new Color(.62f,.20f,.06f),1.2f); return; }
        band.Take(n.run,Dsp(beat)); band.Now("zoom",.42f); zoomed=n.run;
    }
    BusRun zoomed;
    void Held(BusRun r) { band.Cue("phew",Math.Max(clock.Now,Dsp(r.at+4)),0,null,.34f); stage.Relief(); hud.Say("切～",Face(r),stage.view,new Color(.42f,.16f,.56f),1.0f); hud.Say("呼～",stage.friends[2].Top,stage.view,new Color(.05f,.42f,.28f),1.0f); }
    V Face(BusRun r) { var a=stage.Of(r); return a!=null?a.Driver+V.up*.7f:stage.bear.Head.position+V.up; }

    /// 最後一次招手：這時所有題目都按完了，合拍度夠就跳上車。
    void Ride(double b) { if(rode) return; rode=true; stage.Ride(b,Mathf.Clamp01(judge.Score(song))>=need); }

    // ---------------------------------------------------------------- 排音與推進
    void Cue(BusRun r)
    {
        r.cued=true; foreach(var t in r.plan.horns) band.Cue(t.clip,Dsp(r.at+t.b),t.n,r); foreach(var t in r.plan.chimes) band.Cue(t.clip,Dsp(r.at+t.b),t.n,r);
        if(!r.demo) return; foreach(var n in r.waves) band.Cue("wave",Dsp(n.beat),n.tone,r,.5f); foreach(var n in r.taps) band.Cue("tap",Dsp(n.beat),n.tone,r,.30f);
    }
    void Bring(BusRun r) { live.Add(r); }
    readonly HashSet<BusRun> shown=new(), slimed=new();

    void Advance()
    {
        double ahead=BeatAt(clock.Now+Ahead); foreach(var r in live) if(!r.cued && r.at<=ahead) Cue(r);
        foreach(var r in live) if(beat>=r.at-.4 && shown.Add(r)) stage.Spawn(r);
        if(zoomed!=null && beat>=zoomed.at+zoomed.WaveBeat+1) { stage.Soot(); band.Now("cough",.36f); hud.Say("咳咳咳！",stage.friends[1].Top,stage.view,new Color(.30f,.18f,.16f),1.1f); zoomed=null; }
        foreach(var r in live) if(r.caught && beat>=r.at+4.05 && slimed.Add(r)) { stage.Slime(beat); band.Now("lick",.46f); hud.Say("BLEH～",stage.bear.Head.position+V.up*1.0f,stage.view,new Color(.72f,.14f,.40f),1.2f); }
        // 示範由小熊自己按
        foreach(var r in live) if(r.demo) foreach(var n in r.Notes) if(!n.Done && beat>=n.beat) { n.grade=Grade.Perfect; n.pressed=n.beat; if(n.what==Press.Wave) stage.Wave(beat,Grade.Perfect,false); else { stage.Tap(beat,Grade.Perfect,false); stage.Board(beat,false); } }
        judge.Expire(beat,live,Missed,Held); live.RemoveAll(r=>beat>r.End+4);
    }

    void Practice()
    {
        Advance(); if(drill!=null) { hud.Lit(beat-drill.at); if(beat>=drill.End+.2) Grade_(); return; }
        hud.Lit(-1); if(beat<restAt-.01) return; var l=chart.lessons[lesson]; double at=Math.Ceiling((beat+.6)/4)*4; if(at<4) at=4;
        drill=new BusRun(l.buses[demo?0:variant++%l.buses.Count],at){demo=demo}; Bring(drill); hud.State(demo?"先聽一次":"換你了！",!demo); sayAgain=false;
    }
    void Grade_()
    {
        var r=drill; drill=null; restAt=beat+.5; if(r.demo) { demo=false; hud.State("換你了！",true); tip=""; return; }
        bool ok=!r.caught && !r.zoomed && !(sayAgain && r.Hold); Note bad=null; foreach(var n in r.Notes) if(n.grade is not (Grade.Perfect or Grade.Near)) { ok=false; bad??=n; } tries++;
        if(ok)
        {
            wins++; fails=0; band.Now("clap",.34f); stage.Relief(); if(wins<chart.lessons[lesson].need) { tip="漂亮！再來一次"; return; }
            wins=0; lesson++; variant=0; demo=true; if(lesson>=chart.lessons.Count) { StopTuner.Practiced=true; StartSong(true); hud.hud.Shout("上場！",new Color(1,.86f,.46f),1.4f); return; } Teach(); tip=""; return;
        }
        fails++; float lean=StopJudge.Lean(new List<BusRun>{r}); tip=r.caught?"那是幽靈車！聽到走音就把手收好":r.zoomed?Thumbs.Say("車開走了。喇叭叫完的下一拍，按左鍵招手","車開走了。喇叭叫完的下一拍，按左邊招手"):bad==null?"多按了一下。沒有提示的時候先忍住":bad.grade==Grade.Miss?Thumbs.Say("漏了一下。門鈴怎麼唱，兩拍後就用右鍵照著嗶","漏了一下。門鈴怎麼唱，兩拍後就按右邊照著嗶"):bad.error<0?"早了一點，等拍子到再按":"晚了一點，跟著拍子一起按";
        if(fails%3==0) { demo=true; hud.State("再聽一次",false); } if(fails>=6) tip=Thumbs.Say("卡住沒關係：按 C 校正，或按空白鍵先往下走","卡住沒關係：按「校正」重量一次，或按「跳過」先往下走");
    }

    void Sing()
    {
        for(int i=0;i<song.Count;i++) { var r=song[i]; if(!live.Contains(r) && r.at-LeadBeats<=beat+Ahead/Spb && beat<r.End+3) Bring(r); }
        Advance(); if(!(rated && won)) hud.Road((float)(beat/200)); if(beat>14 && tip!="" && !paused) tip="";
        var gold=song[^1]; if(beat>=gold.at) stage.LastCall();
        while(hey<3 && beat>=gold.at+8+hey) { hey++; stage.Board(gold.at+7+hey,false); }
        if(!rated && beat>=gold.at+11.45) { rated=true; score=judge.Score(song); top=Mathf.Max(top,score); calm=judge.strays==0; won=score>=need; if(!rode) { rode=true; stage.Ride(beat,won); } if(won) { stage.clearGoal=1; stage.Fireworks(); } }
        if(rated && won) { stage.Follow(true); hud.Road(-1); }
        if(rated && !won && beat>=gold.at+12.8) band.Leave(1.7f);
        if(rated && beat>=gold.at+(won?19.5:17)) { mode=Mode.Result; quietFor=0; Report(); }
    }

    static readonly string[] Blame={"普通車叫三聲你才想起要招手，司機以為你在揮蒼蠅","小巴只停一下下，你還在找悠遊卡","雙節車有兩節，你只招了一節","幽靈車對你一見鍾情，因為你一直揮手","那張紙板的蠟筆都沒塗滿，你還是上當了","末班車的壓軸你按成了自由發揮"};
    static readonly string[] Praise={"普通車不普通，因為你每拍都到","小巴司機說下次幫你留位子","兩節都攔下來了，手不酸嗎","幽靈車傷心地走了","紙板再厚也騙不過你的耳朵","司機把帽子摘下來向你敬禮"};
    void Report()
    {
        var (w,wa)=StopJudge.Tally(song,Press.Wave); var (t,ta)=StopJudge.Tally(song,Press.Tap); int holds=judge.caught+judge.resisted, bad=judge.Weakest(song); float lean=StopJudge.Lean(song); int best=0; float top=-1; for(int k=0;k<Kind.Count;k++) { float s=judge.Score(song,k); if(s>top) { top=s; best=k; } }
        string rank=!won?"末班車跑了":score>=.95f?"滿分乘客":score>=.80f?"嗶得漂亮":"勉強上車"; string say=won?Praise[score>=.95f?Kind.Gold:best]:judge.strays>18?Thumbs.Say("滑鼠快被你按壞了。沒有提示的時候，手先休息","螢幕快被你按壞了。沒有提示的時候，手先休息"):Blame[bad]; if(!won && Mathf.Abs(lean)>.045f) say=lean>0?Thumbs.Say("你每一下都慢慢的，可能是喇叭延遲。按 C 校正再試一次","你每一下都慢慢的，可能是聲音延遲。按「校正」再試一次"):Thumbs.Say("你每一下都搶拍，可能是延遲沒校準。按 C 校正再試一次","你每一下都搶拍，可能是延遲沒校準。按「校正」再試一次");
        hud.Road(-1); hud.Quiet(); stage.Lift(); if(!won) Ease.Failed(1.3f); hud.Result(rank,score,say,$"招手 {w}/{wa}　嗶卡 {t}/{ta}　忍住 {judge.resisted}/{holds}　亂按 {judge.strays}",won?Thumbs.Say("點一下滑鼠，回到校園","點一下，回到校園"):Thumbs.Say("按 R 再等一班　Esc 暫停","右邊「再等一班」，隨時可以再來"),won); if(!won) band.Now("lose",.40f); else if(!band.HasSong) band.Now("win",.40f);   // 過關時歌還在唱尾奏，不疊別的旋律
    }

    // ---------------------------------------------------------------- 暫停與接回
    void Device(bool changed) { if(!finished) Suspend(); }
    void OnApplicationFocus(bool focus) { if(!focus && !finished) Suspend(); }
    void OnApplicationPause(bool on) { if(on && !finished) Suspend(); }
    internal void Suspend() { if(paused || mode is Mode.Load or Mode.End) return; paused=true; waking=false; held=beat; heldAt=Time.realtimeSinceStartupAsDouble; band.Silence(); hud.hud.Say(Thumbs.Say("暫停中　按滑鼠左鍵，從這班車重新開始","暫停中　點一下，從這班車重新開始")); }
    double held, heldAt;
    /// 剛回來時聲音時鐘可能還在跳，等收到十幾塊新的聲音（約 0.13 秒）才重排。
    /// 不猜音樂走到哪：從目前這班車的開頭重新排一次，前面先數四拍。
    void Resume()
    {
        paused=waking=false; presses.Clear(); rewinds++; zoomed=null; shown.Clear(); slimed.Clear(); hud.hud.Say(""); hud.Quiet();
        switch(mode)
        {
            case Mode.Tune: StartTune(); break;
            case Mode.Menu: StartMenu(); break;
            case Mode.Practice: { int l=lesson, w=wins; bool d=demo; StartPractice(l); wins=w; demo=d; Teach(); break; }
            case Mode.Result: band.Silence(); break;
            // 已經上車了就不倒帶，直接看結果
            case Mode.Song when won: mode=Mode.Result; quietFor=0; Report(); break;
            case Mode.Song:
                int i=song.FindIndex(r=>r.End>held); if(i<0 || rated) i=song.Count-1; Rewind(i); break;
        }
    }
    void Rewind(int i)
    {
        double from=Math.Max(0,song[i].at-LeadBeats), start=clock.Now+.7; band.Silence(); live.Clear(); rated=rode=won=false; hey=0; for(int k=i;k<song.Count;k++) song[k].Reset(); judge.caught=judge.resisted=0; for(int k=0;k<i;k++) if(song[k].Hold) { if(song[k].caught) judge.caught++; else judge.resisted++; }
        origin=start-from*Spb; stage.Reset(BeatAt(clock.Now-latency)); band.Song(start,from*chart.Beat,Dsp(chart.beats)); for(int b=0;b<LeadBeats && from+b<song[i].at;b++) band.Cue("count",Dsp(from+b),0,null,.42f);
    }

    // ---------------------------------------------------------------- 每一格
    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => finished;
    bool ILevel.Cleared => won;
    string ILevel.LeaveNote => "校正和練習的紀錄會留著，歌要從頭開始";
    string ILevel.Here => mode==Mode.Song?$"第 {Mathf.Max(1,song.FindIndex(r=>r.End>beat)+1)} 班車":"候車中";
    void ILevel.Keep()
    {
        if(mode!=Mode.Song || rated) return; int bus=song.FindIndex(r=>r.End>beat); if(bus<=0) return; var hits=new List<int>(); for(int i=0;i<bus;i++) { foreach(var n in song[i].Notes) { hits.Add((int)n.grade); hits.Add((int)(n.error*10000)); } hits.Add(song[i].caught?1:0); }
        keptBus=bus; keptHits=hits.ToArray(); keptStrays=judge.strays;
    }
    void ILevel.Leave() { if(won) { finished=true; band.Silence(); done(true); } else Leave(false); }
    float top; bool calm;     // 紀念冊：這次進來最好的合拍度、上車那一趟有沒有亂按
    (int,int) IKeepsake.Gathered => (Mathf.RoundToInt(top*100),95); bool IKeepsake.Feat => calm;
    void ILevel.Paused() { Suspend(); hud.hud.Say(""); }
    void ILevel.Resumed() { if(paused) { waking=true; clock.Clear(); } }     // 聲音時鐘重新量好，再從這班車前面數四拍接回去

    void Update()
    {
        if(finished) return; var k=Keyboard.current; float dt=Mathf.Min(Time.unscaledDeltaTime,.05f); if(Thumbs.On && !LevelPause.Frozen) Fingers();
        if(paused) { guide.Show(false); if(k!=null && (k.hKey.wasPressedThisFrame || Switchable && k.spaceKey.wasPressedThisFrame)) FlipGuide(); bool click=false; foreach(var p in presses) click|=p.what==Press.Wave && p.time>heldAt+.5; presses.Clear(); if(click && !waking) { waking=true; clock.Clear(); } if(waking) { clock.Sample(); if(clock.Fresh>=12) Resume(); } if(paused) { hud.Tick(held,dt); return; } }
        clock.Sample(); beat=BeatAt(clock.Now-latency);
        // 先處理這一格收到的按鍵（用事件自己的時間），再判定有沒有逾時；掉格也不會冤枉人
        for(int i=0;i<presses.Count && !finished;i++) { var p=presses[i]; Handle(p.what,p.time); if(presses.Count==0) break; } if(finished) return; presses.Clear(); beat=BeatAt(clock.Now-latency);
        if(k!=null && mode!=Mode.Load) { if(k.rKey.wasPressedThisFrame) Again(); else if(k.cKey.wasPressedThisFrame && mode!=Mode.Tune) StartTune(); else if(k.hKey.wasPressedThisFrame) FlipGuide(); else if(k.spaceKey.wasPressedThisFrame) { if(Switchable) FlipGuide(); else Skip(); } beat=BeatAt(clock.Now-latency); }
        switch(mode)
        {
            case Mode.Tune: if(!tuner.done && clock.Now>tuner.At(StopTuner.Clicks-1)+.6) { tuner.Finish(); if(tuner.good) latency=tuner.value; hud.Tune(tuner.good?"記住了！":"拍子有點散",tuner.good?Thumbs.Say("這台電腦的延遲是","聲音慢")+$" {tuner.value*1000:F0} 毫秒":Thumbs.Say("沒關係，先用預設值，之後隨時可以按 C 再試","沒關係，先用預設值，之後隨時可以按「校正」再試"),tuner.good?Thumbs.Say("換喇叭或耳機時，按 C 再量一次","換喇叭或耳機時，按「校正」再量一次"):"",tuner.Heard); quietFor=0; } else if(tuner.done) { quietFor+=dt; if(quietFor>2.4f) { if(!tuner.good && !StopTuner.Saved) StopTuner.Latency=latency; if(!StopTuner.Practiced && Ease.Teach) StartPractice(0); else StartMenu(); } } break;
            case Mode.Practice: Practice(); break;
            case Mode.Song: Sing(); break;
            case Mode.Result: judge.Expire(beat,live,_=>{},_=>{}); if(won) { quietFor+=dt; if(quietFor>8) { Leave(true); return; } } break;
        }
        hud.hud.Say(paused?"":tip); stage.Tick(beat,dt); hud.Tick(beat,dt); Guide(dt);
    }
    /// 練習時一律有圈；唱歌時看選擇。上了車以後就不用了。
    void Guide(float dt) { bool on=!paused && (mode==Mode.Practice || mode==Mode.Song && !rated && StopGuide.On); guide.Show(on); if(on) guide.Tick(live,beat,mode==Mode.Song,dt); hud.reel=on && mode==Mode.Song; }
    /// 觸控時「跳過」的位置，在選單、輸了、停住的時候換成提示的開關。
    bool Switchable => Thumbs.On && (paused || mode==Mode.Menu || mode==Mode.Result && !won);
    void FlipGuide() { StopGuide.On=!StopGuide.On; if(mode==Mode.Song && !paused) tip=""; hud.Guide(); }
    string IPauseSwitch.Word => "跟著點的提示　"+(StopGuide.On?"開":"關"); void IPauseSwitch.Flip() => FlipGuide();

    void Again() { shown.Clear(); slimed.Clear(); zoomed=null; switch(mode) { case Mode.Song: case Mode.Result when !won: StartSong(false); break; case Mode.Practice: int l=lesson; StartPractice(l); break; case Mode.Tune: StartTune(); break; } }
    void Skip() { if(mode==Mode.Practice) { StopTuner.Practiced=true; StartSong(true); hud.hud.Shout("上場！",new Color(1,.86f,.46f),1.4f); } else if(mode==Mode.Tune) { if(!StopTuner.Saved) StopTuner.Latency=latency; if(!StopTuner.Practiced && Ease.Teach) StartPractice(0); else StartMenu(); } }

    void Leave(bool win) { if(finished) return; guide.Show(false); if(!win) { finished=true; band.Silence(); done(false); return; } mode=Mode.End; finished=true; StartCoroutine(Fade()); }
    IEnumerator Fade() { hud.Hide(); hud.hud.dark=true; for(float t=0;t<.9f;t+=Time.unscaledDeltaTime) { clock.Sample(); beat=BeatAt(clock.Now-latency); stage.Tick(beat,Time.unscaledDeltaTime); hud.Tick(beat,Time.unscaledDeltaTime); yield return null; } band.Silence(); done(true); }

    void OnDestroy() { AudioSettings.OnAudioConfigurationChanged-=Device; wave?.Dispose(); tap?.Dispose(); finger.Dispose(); if(done!=null) InputSystem.settings.disableRedundantEventsMerging=merging; }
}
}
