using System;
using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using V = UnityEngine.Vector3;
using C = MingChuan.Level10_Society.CourtStage;

namespace MingChuan.Level10_Society
{
/// 10 BB 社會科學大樓《紙片大法庭：異議阿里》。三章、八段詰問、兩次休庭調查，劇本在 CourtScript.txt。
/// 這個檔案是流程：照劇本一步一步演、詰問、出示證物、選擇題、信賴度與接續點。
/// 說話與鏡頭在 PaperCourtView.cs，走動調查在 CourtSearch.cs，指出吊燈與結尾在 CourtFinale.cs。
public sealed partial class PaperCourtGame : MonoBehaviour, ILevel, IKeepsake, IThumbs
{
    enum Mode { Busy, Talk, Cross, Inspect, Choose, Walk, Spots, Aim, Fit, Gavel, Menu, Lost, Won }
    public event Action OnLevelCleared, OnLevelExited;
    [Kept] static int keptChapter; [Kept] static string keptPoint;      // 存檔時演到哪一章的哪個接續點
    Action<bool> done;
    CourtStage stage; CourtHud hud; SoundBoard sound; CourtMusic music; EvidenceViewer viewer; BearRig bear;
    readonly Dictionary<Who,PaperActor> cast=new();
    CourtScript script; CourtFile file; CrossRun run;
    Mode mode; int chapter, trust=5, wrongs; readonly int full=Free.Num("trust",5); readonly float words=Free.Times("words"); string point="";
    internal int objections, mistakes, presses, laps;
    bool ended, settled, broke;     // settled：最後一槌敲下去了，之後都是演出。broke：信賴度剛用完
    Transform bearHome;

    /// 鷹川比較矮，站上證人台要墊高一點，頭才不會被欄杆擋住。
    static readonly V EagleStand=C.WitnessAt+V.up*.24f;
    static readonly string[] ChapterNo={"","第一章","第二章","第三章"};

    public void Begin(Action<bool> finish)
    {
        done=finish;
        me=this; transform.position=PaintedStage.Anchor(new V(7600,120,0));
        string play=Resources.Load<TextAsset>(Drill.On?"CourtDrill":"CourtScript").text; if(Thumbs.On) play=play.Replace("隨時按 Tab，就可以翻開來看","隨時點「記錄」，就可以翻開來看").Replace("好。按 E，把它","好。點紅色的鍵，把它");
        script=CourtScript.Parse(play);
        var w=WeatherRuleHub.Instance;
        bool wet=(w?.Latest?.weather ?? "").Contains("雨"), hot=w && w.Latest!=null && w.Latest.temperature>=w.hotThreshold;
        var today=DateTime.Today;
        stage=gameObject.AddComponent<CourtStage>();
        stage.Build(wet?"雨日特別法庭":hot?"高溫特別法庭":$"今日開庭 {today.Month}/{today.Day}");
        view=stage.view;
        bear=new GameObject("Bear").AddComponent<BearRig>();
        bear.transform.SetParent(transform,false);
        bear.Build(stage);
        bear.size=.82f;
        PinBadge();
        Actor(Who.Judge,"Judge",5,C.JudgeAt,1.05f);
        Actor(Who.Eagle,"Eagle",8,C.EagleAt,1.05f);
        Actor(Who.Ali,"Ali",6,C.AliAt,1.15f);
        Actor(Who.Goose,"Goose",6,C.Offstage,1.15f);
        Actor(Who.Fox,"Fox",8,C.Offstage,1.15f);
        cast[Who.Fox].armRest=28;
        sound=SoundBoard.Open(transform,"Court");
        music=new GameObject("Court music").AddComponent<CourtMusic>(); music.transform.SetParent(transform,false); music.Build();
        viewer=new GameObject("Evidence viewer").AddComponent<EvidenceViewer>(); viewer.transform.SetParent(transform,false); viewer.Build(stage,view);
        hud=new GameObject("Court HUD",typeof(RectTransform)).AddComponent<CourtHud>(); hud.transform.SetParent(transform,false); hud.Build();
        stage.Dripped+=()=>{ if(!LevelPause.Frozen && viewer.open==null) sound.Play("drip",.8f,.05f); };
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        Clear(); Cut(C.First);
        if(Drill.On) { chapter=1; FogFor(1); hud.Fade(0); ShowItems(); Cut(C.Wide); music.Play("trial"); StartCoroutine(Rehearse()); return; }
        StartCoroutine(Front());
    }

    void Actor(Who who,string prefix,int faces,V at,float size)
    {
        var a=new GameObject(prefix).AddComponent<PaperActor>();
        a.transform.SetParent(transform,false);
        a.Build(stage,who,prefix,faces);
        a.size=size;
        a.Place(at);
        cast[who]=a;
    }
    PaperActor Of(Who w) => cast.TryGetValue(w,out var a)?a:null;

    /// 早上才別好的律師徽章，從頭到尾都是反的。
    void PinBadge()
    {
        var body=stage.Find("Bear_Body"); var b=stage.badge; b.SetParent(body,false); b.localPosition=V.zero; b.localRotation=Quaternion.identity;
        b.SetParent(bear.transform,true); b.position=bear.transform.TransformPoint(new V(.17f,.80f,.36f)); b.rotation=bear.transform.rotation*Quaternion.Euler(-6,204,180); b.localScale=V.one*1.05f; b.SetParent(body.parent,true);
    }

    // ---------------------------------------------------------------- 從哪裡開始
    /// 演完過第一章的人，進來先問要從哪一章開始。
    IEnumerator Front()
    {
        if(keptChapter>0 && !Free.On) { int from=keptChapter; string label=keptPoint ?? ""; keptChapter=0; keptPoint=null; Restart(from,label); yield break; }
        int have=Mathf.Clamp(CourtProgress.Done,0,3); int start=1;
        if(have>0)
        {
            mode=Mode.Menu; music.Play("recess"); hud.hud.dark=false;
            var order=new List<int>(); if(have<3) for(int i=have+1;i>0;i--) order.Add(i); else for(int i=1;i<=3;i++) order.Add(i);
            var names=new List<string>(); foreach(int i in order) names.Add((have<3 && i==have+1?"接著演　":"")+ChapterNo[i]+"　"+TitleOf(i));
            Hint("選一章開始。中途離開，下次會從那一章接著演");
            yield return Choose("從哪一章開始？",names);
            start=order[hud.picked]; hud.Tip("");
        }
        Restart(start,"");
    }
    bool straight, stained;     // stained：這一章扣過信賴度
    string TitleOf(int c) { foreach(var n in script.scenes[CourtScript.Chapters[c-1]]) if(n.cmd=="chapter") return n.args[1]; return ""; }

    void Clear()
    {
        StopAllCoroutines(); overlay=Overlay.None; hud.Record(null,false,false,null,0,false); hud.Log(null,0); hud.Choice(null,null);
        trust=full; wrongs=0; broke=settled=false; freeze=0; run=null; locked=null; walking=false; bear.gameObject.SetActive(true);
        file=new CourtFile(script); viewer.Close(); viewer.blend=0; hud.Quiet(false); viewer.done=file.turned.Contains;
        foreach(var a in cast.Values) a.Calm();
        Of(Who.Judge).Place(C.JudgeAt); Of(Who.Eagle).Place(C.EagleAt); Of(Who.Ali).Place(C.AliAt);
        Offstage(Who.Goose); Offstage(Who.Fox); Seat();
        stage.fog=fogGoal=.55f; stage.glory=0; stage.party=0; stage.drawn=0; stage.thief.gameObject.SetActive(false); stage.gavel.gameObject.SetActive(false);
        stage.thief.localScale=V.one; stage.CleanCard(false); stage.Disguise(true); beamAge=9; bear.cheering=false; slamPose=pointPose=0; bear.point=bear.slam=0;
        hud.HideStamp(); hud.Cry(""); hud.hud.shoutHeight=215; hud.hud.dark=false; hud.Fade(1); hud.Title(""); hud.Tip(""); hud.Cross(false); hud.Trust(false); hud.ShowBox(false); hud.Info(null,false); hud.GiftOff(); hud.Markers(null,null,null,-1); hud.Aim(false,false);
        Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
        ShowItems();
    }
    void Offstage(Who w) { Of(w).Place(w==Who.Goose?C.GooseSeat:C.FoxSeat); Of(w).gameObject.SetActive(false); }
    /// 小熊回到辯方席。
    void Seat() { bear.transform.localPosition=C.BearAt; bear.transform.localRotation=Quaternion.Euler(0,90,0); bearRun=0; }
    void ShowItems() { foreach(var (id,t) in stage.items) t.gameObject.SetActive(file.items.Contains(id) && !(id=="Corner" && stage.drawn<.5f && chapter<3)); }

    /// 從某一章的某個接續點開始。前面的劇情不演，只把證物、人物與站位帶過來。
    void Restart(int from,string label,bool retry=false)
    {
        Clear(); if(label=="") stained=retry; chapter=from; point=label; straight=retry && script.crosses.ContainsKey(label);
        for(int i=1;i<from;i++) foreach(var n in script.scenes[CourtScript.Chapters[i-1]]) file.Absorb(n);
        var nodes=script.scenes[CourtScript.Chapters[from-1]]; int at=0; string tune="trial";
        if(from>=2) { Of(Who.Goose).gameObject.SetActive(true); Of(Who.Goose).Place(C.GooseSeat); }
        if(from>=3) { Of(Who.Fox).gameObject.SetActive(true); Of(Who.Fox).Place(C.FoxSeat); }
        if(from>=3) stage.drawn=1;
        if(label!="") while(true)
        {
            var n=nodes[at++]; if(n.cmd=="point" && n.args[0]==label) break;
            file.Absorb(n);
            if(n.cmd=="music") tune=n.args[0];
            if(n.cmd=="in") { var a=Of(CourtScript.Key(n.args[0])); a.gameObject.SetActive(true); a.Place(C.WitnessAt); }
            if(n.cmd=="out") { var w=CourtScript.Key(n.args[0]); Of(w).Place(w==Who.Goose?C.GooseSeat:C.FoxSeat); }
            if(n.cmd=="do" && n.args[0]=="swap") Of(Who.Eagle).Place(EagleStand);
        }
        stage.CleanCard(from==3 && label=="e3"); if(from==3 && label=="e3") Of(Who.Eagle).haunted=.35f;
        FogFor(from); ShowItems(); Cut(C.Wide);
        if(label!="") music.Play(tune=="lobby"?"recess":tune);
        StartCoroutine(Story(nodes,at,from));
    }
    void FogFor(int c) => stage.fog=fogGoal=c switch { 1=>.55f, 2=>.72f, _=>.95f };

    IEnumerator Story(List<Node> nodes,int at,int from)
    {
        yield return Play(nodes,at);
        if(from<3) Restart(from+1,"");
    }

    // ---------------------------------------------------------------- 照劇本演
    IEnumerator Play(List<Node> nodes,int from=0)
    {
        for(int i=from;i<nodes.Count;i++)
        {
            if(broke) yield break;
            var n=nodes[i];
            if(n.Line) { yield return Line(n); continue; }
            yield return Do(n);
        }
    }

    IEnumerator Do(Node n)
    {
        switch(n.cmd)
        {
            case "chapter":
                mode=Mode.Busy; hud.ShowBox(false); FogFor(int.Parse(n.args[0])); hud.Chapter(ChapterNo[int.Parse(n.args[0])],n.args[1]); sound.Play("chapter");
                while(hud.ChapterShown) { if(Advance()) hud.SkipChapter(); yield return null; } break;
            case "music": music.Play(n.args[0]=="lobby"?"recess":n.args[0]); break;
            case "card": hud.Place(n.rest.Replace("|","\n")); break;
            case "meet": file.Meet(CourtScript.Key(n.args[0])); break;
            case "shot": Cut(n.args[0]=="judge"?C.Judge:C.Wide); held=.6f; break;
            case "bang": hud.ShowBox(false); if(target.Equals(C.Judge)==false) Cut(C.JudgeNear); yield return Bang(1); break;
            case "murmur": stage.Murmur(1); sound.Play("murmur",.9f); break;
            case "in": yield return Enter(CourtScript.Key(n.args[0])); break;
            case "out": yield return Leave(CourtScript.Key(n.args[0])); break;
            case "give": yield return Give(n.args[0]); break;
            case "inspect": yield return Inspect(n.args); break;
            case "point": point=n.args[0]; trust=full; wrongs=0; CourtProgress.Flush(); break;
            case "choose": yield return Question(n); break;
            case "ask": yield return Ask(n,false); break;
            case "who": yield return Ask(n,true); break;
            case "cross": yield return Examine(script.crosses[n.args[0]]); break;
            case "search": yield return Search(script.searches[n.args[0]]); break;
            case "pick": yield return PickParts(n.args); break;
            case "replace": yield return Amend(n.args[1],n.args[0]); break;
            case "reveal": yield return Amend(n.args[0],null); break;
            case "puzzle": yield return Puzzle(); break;
            case "finish": yield return EndChapter(int.Parse(n.args[0])); break;
            case "do": yield return Scene(n.args[0]); break;
        }
    }

    IEnumerator Wait(float seconds) { for(float t=0;t<seconds;t+=Time.deltaTime) yield return null; }

    IEnumerator EndChapter(int n)
    {
        mode=Mode.Busy; hud.ShowBox(false); hud.Title(""); hud.Cross(false); hud.Trust(false);
        music.Play("stop"); Cut(C.Wide);
        Trusted(n); bool ok=CourtProgress.Save(n); hud.Chapter(ChapterNo[n]+"　完",ok?"進度已經記下來了":"進度沒有存成功"); sound.Play("chapter");
        while(hud.ChapterShown) { if(Advance()) hud.SkipChapter(); yield return null; }
    }

    IEnumerator Enter(Who w)
    {
        mode=Mode.Busy; hud.ShowBox(false);
        Cut(C.Wide); var a=Of(w); a.gameObject.SetActive(true); a.Calm(); a.Place(C.Offstage); a.Walk(C.WitnessAt); sound.Play("steps");
        for(float t=0;t<2.4f && !a.Arrived;t+=Time.deltaTime) { if(t>.25f && Advance()) a.Place(C.WitnessAt); yield return null; }
        sound.Play("paper"); yield return Wait(.25f);
    }
    IEnumerator Leave(Who w)
    {
        mode=Mode.Busy; hud.ShowBox(false);
        Cut(C.Wide); var a=Of(w); a.Face(0); a.Walk(C.Offstage); sound.Play("steps");
        for(float t=0;t<1.6f && !a.Arrived;t+=Time.deltaTime) { if(t>.2f && Advance()) break; yield return null; }
        a.Place(w==Who.Goose?C.GooseSeat:C.FoxSeat);
    }

    IEnumerator Give(string id)
    {
        file.Give(id); file.turned.Add(id); ShowItems();
        mode=Mode.Busy; hud.Gift(script.items[id]); sound.Play("evidence"); yield return Wait(.25f);
        for(float t=0;t<9;t+=Time.deltaTime) { if(Advance() || hold && t>.1f) break; yield return null; }
        hud.GiftOff();
    }

    // ---------------------------------------------------------------- 開庭前檢查證物
    IEnumerator Inspect(string[] ids)
    {
        hud.ShowBox(false); foreach(var id in ids) file.Give(id); ShowItems();
        Cut(C.Desk); if(!Drill.On) hud.Title("把三件證物都轉過來看看"); mode=Mode.Inspect; yield return null;
        while(true)
        {
            mode=Mode.Inspect; int count=0; foreach(var id in ids) if(file.turned.Contains(id)) count++;
            if(count==ids.Length && viewer.open==null) break;
            bool holding=viewer.open!=null; hud.Info(holding?script.items[viewer.open]:null,holding && file.turned.Contains(viewer.open));
            string over=holding?null:viewer.Hover(view.ScreenPointToRay(input.pointer)); if(over!=null && Array.IndexOf(ids,over)<0) over=null;
            if(Thumbs.On && over==null && !holding) over=viewer.Closest(ids,input.pointer,70*Screen.height/720f);
            Hint(!holding?over!=null?$"「{script.items[over].name}」　點一下拿起來":Thumbs.Say("點桌上的證物，或按 1 2 3 拿起來","點桌上的證物，拿起來看")+$"　{count} / {ids.Length}":file.turned.Contains(viewer.open)?Thumbs.Say("找到了！按 Q 或右鍵放回，看下一件","找到了！點「放回」，看下一件"):Thumbs.Say("按住左鍵拖曳來轉動，點一下發光的地方","手指拖曳來轉動，點一下發光的地方"));
            if(!holding)
            {
                string pick=input.digit>=0 && input.digit<ids.Length?ids[input.digit]:input.click?over:null;
                if(pick!=null) { viewer.room=hud.Room(false); viewer.Open(pick); sound.Play("paper"); }
            }
            else if(input.back || input.q || input.click && hud.back.Hit(input.pointer)) { viewer.Close(); sound.Play("paper",.7f); hud.Info(null,false); }
            else if(input.digit>=0 && input.digit<ids.Length && ids[input.digit]!=viewer.open) { viewer.Open(ids[input.digit]); sound.Play("paper"); }
            else if(input.tap)
            {
                var r=viewer.Click(view.ScreenPointToRay(input.pointer));
                if(r==EvidenceViewer.Pick.Clue && file.turned.Add(viewer.open))
                {
                    var e=script.items[viewer.open]; sound.Play("evidence"); PaintedStage.Burst(stage.glitter,stage.items[viewer.open].position,30); hud.hud.Shout("發現線索！",CourtHud.Gold,1.1f); hud.Info(e,true);
                    yield return Line(new Node{who=Who.Bear,thought=true,text=Found(viewer.open)},true); hud.ShowBox(false); if(Thumbs.On) Cut(C.Desk);      // 手指要點得到剩下的證物，鏡頭回到桌面
                    if(Drill.On) { viewer.Close(); hud.Info(null,false); }      // 練習的下一步要去問話，替玩家放回桌上
                }
                else if(r==EvidenceViewer.Pick.Item) { sound.Play("tick"); Note(file.turned.Contains(viewer.open)?"這件已經看清楚了。":"這一面沒什麼特別的，轉到別的角度看看。"); }
            }
            yield return null;
        }
        mode=Mode.Busy; hud.Tip(""); hud.Title(""); hud.Info(null,false); yield return Wait(.3f);
    }
    static string Found(string id) => id switch
    {
        "Tea"=>"杯底有取餐貼紙。[10:15] 取餐，取餐名「[狐小紅]」……這是誰？",
        "Card"=>"右上角斷了一塊，背面還印著[洋紅色的掌印]。看形狀，是狐狸的。",
        _=>"背面才是重點。[電梯維修，9:00～12:00，請走樓梯]。"
    };

    // ---------------------------------------------------------------- 詰問
    IEnumerator Examine(Cross c)
    {
        var who=Of(c.witness); run=new CrossRun(c); wrongs=0;
        mode=Mode.Busy; hud.ShowBox(false); hud.Cross(false);
        // 先完整聽一次證詞。信賴度用完重來的時候已經聽過了，直接開始詰問
        bool again=straight; straight=false; if(!again)
        {
        music.Play(c.music!=""?c.music:"witness"); Cut(C.Witness); who.Face(0);
        if(!Drill.On) hud.Title("～ 證詞　"+c.title+" ～"); sound.Play("testimony"); hud.hud.Shout("證　詞",CourtHud.Mint,1.2f); yield return Wait(1.0f);
        for(int i=0;i<run.seen.Count;i++) { Cut(WitnessShot(i)); locked=target; yield return Line(new Node{who=c.witness,face=FaceFor(c,i),text=run.seen[i].text},true,true); }
        locked=null;
        yield return Play(c.before);
        }
        // 開始詰問
        mode=Mode.Busy; hud.ShowBox(false); music.Play(c.music!=""?c.music:"cross"); Cut(C.Witness); hud.hud.Shout("詰　問",CourtHud.Gold,1.1f); sound.Play("slam"); shake=.3f; yield return Wait(.85f);
        if(!Drill.On) { hud.Title("～ 詰問　"+c.title+" ～"); hud.Trust(true); } typed=0; string shown=null;
        while(true)
        {
            mode=Mode.Cross; hud.Cross(true,c.aim); hud.ShowBox(true); var s=run.Now;
            if(shown!=s.id) { shown=s.id; Cut(WitnessShot(run.at)); who.Face(CourtScript.Face(c.witness,FaceFor(c,run.at))); hud.Speaker(CourtScript.NameOf(c.witness),ColorOf(c.witness)); Compose(s.text,CourtHud.Mint); typed=0; hud.next.gameObject.SetActive(false); }
            Hint(presses==0?"覺得怪就追問，抓到矛盾就出示證物":"");
            yield return null;
            if(overlay!=Overlay.None) continue;
            Type(c.witness,50);
            if(input.go || input.right) { sound.Play("tick",.7f); if(run.Next()) { shown=null; laps++; yield return Interlude(c); if(broke) break; } continue; }
            if(input.left) { if(run.Prev()) sound.Play("tick",.7f); continue; }
            if(input.q) { shown=null; yield return Press(c); if(broke) break; continue; }
            if(!input.e && offered==null) continue;
            string item=offered; offered=null;
            if(item==null && c.aim)
            {
                who.talking=false; yield return AimAt(c); if(broke) break; shown=null; if(!found) continue;
                yield return Solve(c,null); break;
            }
            if(item==null) { pending=null; OpenRecord("哪一件證物，和這句話有矛盾？",true); while(overlay!=Overlay.None) yield return null; item=pending; pending=offered=null; if(item==null) continue; }
            who.talking=false; shown=null; objections++; var reply=run.Present(item);
            yield return Objection();
            if(reply.verdict==Verdict.Ok) { if(Drill.On) { proved++; Drill.Pass(2); } yield return Solve(c,reply); break; }
            yield return Play(reply.body); pointPose=0;
            if(reply.verdict==Verdict.Wrong) { mistakes++; yield return Penalty(); if(broke) break; if(++wrongs%3==0) yield return Play(HintOf(c)); }
        }
        who.talking=false; run=null; hud.Cross(false); hud.Trust(false); hud.Title(""); hud.Tip(""); hud.ShowBox(false);
        if(broke) yield return Lose();
    }

    /// 連錯三次，阿里直接把最明白的那一組提示說出來。
    List<Node> HintOf(Cross c) { Lap best=null; foreach(var l in c.laps) if(l.after==null || run.seen.Exists(x=>x.id==l.after)) best=l; return best.body; }

    static string FaceFor(Cross c,int i) => c.id switch { "g1"=>i%2==0?"笑":"得意", "g2"=>i==3?"得意":"想", "f1"=>"笑", "f2"=>"笑", "f3"=>"平", "e1"=>i%2==0?"冷":"笑", "e2"=>i==3?"笑":"冷", _=>"怒" };
    static Shot WitnessShot(int i) => (i%4) switch { 1=>C.WitnessLeft, 2=>C.WitnessRight, 3=>C.WitnessNear, _=>C.Witness };

    /// 找到破綻：先安靜下來，再由小熊說破，最後是證人的反應。
    IEnumerator Solve(Cross c,Reply reply)
    {
        music.Play("stop"); hud.Cross(false); hud.Trust(false);
        if(reply!=null)
        {
            bool first=true; foreach(var n in reply.body)
            {
                if(n.Line && n.who==Who.Bear && !first && n.acts.Length>0 && n.acts[0]=="拍") { hud.Pop("LibGotcha",.8f,250,.70f); sound.Play("gotcha"); hud.Focus(.9f); }
                first=false; if(n.Line) yield return Line(n); else yield return Do(n);
            }
        }
        hud.Title(""); if(!c.aim) music.Play("trial");
        yield return Play(c.win); pointPose=0;
    }

    /// 證詞講完最後一句：鏡頭切回辯方席，小熊想一想、阿里插幾句，再從第一句重來。
    IEnumerator Interlude(Cross c)
    {
        mode=Mode.Busy; hud.Cross(false); hud.ShowBox(false); Of(c.witness).talking=false;
        Cut(C.Think); Ease(C.ThinkNear,.55f); sound.Play("whoosh",.8f); music.Hush(.55f); held=.2f; yield return Wait(.34f);
        yield return Play(run.Interlude());
        hud.ShowBox(false); Cut(C.WitnessWide); Ease(C.Witness,3.2f); sound.Play("whoosh",.7f); music.Hush(1); yield return Wait(.40f);
    }

    IEnumerator Press(Cross c)
    {
        mode=Mode.Busy; presses++; Of(c.witness).talking=false;
        hud.Cross(false); hud.ShowBox(false); Cut(C.Defense); pointPose=1;
        hud.Pop("LibHoldIt",.8f,250,.75f); sound.Play("press"); shake=.25f; yield return Wait(.7f);
        pointPose=0; yield return Play(run.Press());
    }

    /// 追問出來的新證詞：標題閃一下，證詞換成新的那一句。
    IEnumerator Amend(string id,string instead)
    {
        if(!run.Reveal(id,instead)) yield break;
        mode=Mode.Busy; hud.ShowBox(false); Cut(C.Witness); hud.hud.Shout("證詞更新！",CourtHud.Mint,1.1f); sound.Play("testimony"); yield return Wait(.8f);
    }

    IEnumerator Objection()
    {
        mode=Mode.Busy; hud.Cross(false); hud.ShowBox(false);
        Cut(C.Defense); Ease(C.Push,9);
        slamPose=1; sound.Play("slam"); shake=.5f; music.Hush(.25f);
        yield return Wait(.18f);
        hud.Pop("LibObjection",1.05f,230,.92f); hud.Focus(1.2f); sound.Play("objection"); hud.hud.Flash(new Color(1,1,1,.55f));
        pointPose=1; stage.Murmur(1);
        yield return Wait(.95f); music.Hush(1);
    }

    /// 扣一把法槌。
    IEnumerator Penalty()
    {
        if(Drill.On) yield break; hud.ShowBox(false); Cut(C.JudgeNear); Of(Who.Judge).Face(2); hud.Trust(true); StartCoroutine(Bang(1)); yield return Wait(.2f);
        if(!Free.Safe) trust--; stained=true; sound.Play("wrong"); hud.hud.Flash(new Color(.9f,.1f,.2f,.35f)); shake=.4f; bear.Hurt(); yield return Wait(.75f);
        if(trust<=0) broke=true;
    }

    IEnumerator Bang(float volume)
    {
        var j=Of(Who.Judge);
        j.armGoal=55; yield return Wait(.16f); j.armGoal=-18; sound.Play("gavel",volume); shake=Mathf.Max(shake,.22f); yield return Wait(.34f); j.armGoal=0;
    }

    // ---------------------------------------------------------------- 選擇題、請出示、指出人
    IEnumerator Choose(string ask,List<string> options)
    {
        mode=mode==Mode.Menu?Mode.Menu:Mode.Choose; hud.Choice(ask,options); sound.Play("page"); yield return null;
        while(true)
        {
            yield return null; if(overlay!=Overlay.None) continue; int was=hud.picked;
            if(input.up) hud.picked=(hud.picked+options.Count-1)%options.Count; if(input.down) hud.picked=(hud.picked+1)%options.Count;
            for(int i=0;i<options.Count;i++) if(input.moved && hud.picks[i].Hit(input.pointer)) hud.picked=i;
            if(hud.picked!=was) sound.Play("tick",.8f);
            bool over=false; for(int i=0;i<options.Count;i++) if(hud.picks[i].Hit(input.pointer)) { over=true; if(input.click) hud.picked=i; }
            if(input.digit>=0 && input.digit<options.Count) { hud.picked=input.digit; break; }
            if(input.enter || input.click && over) break;
        }
        consumed=Time.frameCount; hud.Choice(null,null); sound.Play("confirm");
    }

    IEnumerator Question(Node n)
    {
        var names=new List<string>(); foreach(var o in n.options) names.Add(o.label);
        while(true)
        {
            hud.ShowBox(false); if(!walking) { Cut(C.Think); Ease(C.ThinkNear,.3f); }
            yield return Choose(CourtScript.Plain(n.rest),names);
            var o=n.options[hud.picked]; yield return Play(o.body);
            if(o.mark=='!') yield break;
        }
    }

    IEnumerator Ask(Node n,bool people)
    {
        hud.Trust(true); music.Hush(.6f);
        while(true)
        {
            hud.ShowBox(false); mode=Mode.Choose; Cut(C.Think); Ease(C.ThinkNear,.3f); yield return Wait(.25f);
            pending=null; must=true; if(people) recPeople=true; OpenRecord(CourtScript.Plain(n.rest),true); while(overlay!=Overlay.None) yield return null; must=false;
            string pick=pending; pending=null; Option hit=null; foreach(var o in n.options) if(o.label==pick) hit=o; if(hit==null) foreach(var o in n.options) if(o.label=="*") hit=o;
            mode=Mode.Busy; Cut(C.Defense); Ease(C.Push,7); slamPose=1; pointPose=1; sound.Play("slam"); hud.Pop("LibGotcha",.9f,250,.75f); sound.Play("gotcha"); hud.Focus(.8f); shake=.35f; yield return Wait(.85f);
            if(hit.mark=='!') music.Play("stop");
            yield return Play(hit.body); pointPose=0;
            if(hit.mark=='!') { music.Play("trial"); break; }
            if(hit.mark=='-') { mistakes++; yield return Penalty(); if(broke) { yield return Lose(); yield break; } }
        }
        hud.Trust(false); music.Hush(1);
    }

    // ---------------------------------------------------------------- 信賴度用完
    IEnumerator Lose()
    {
        mode=Mode.Busy; music.Play("stop"); hud.Cross(false); hud.Title(""); broke=false; CampusCore.Ease.Failed();
        yield return Line(new Node{who=Who.Judge,face="怒",text="辯方的主張毫無根據。本庭宣判——"},true);
        hud.ShowBox(false); Cut(C.Wide); StartCoroutine(Bang(1)); yield return Wait(.25f);
        hud.Stamp("LibGuilty"); shake=.8f; sound.Play("stamp"); sound.Play("lose"); bear.Hurt(); yield return Wait(1.7f);
        yield return Line(new Node{who=Who.Ali,face="哭",text="嗚嗚……律師，我們可以再講一次嗎？這次我會更認真聽。"},true);
        hud.ShowBox(false); mode=Mode.Lost; yield return Wait(.6f); Hint(Thumbs.Say("信賴度用完了。按空白鍵，從這段證詞重來","信賴度用完了。點一下，從這段證詞重來"));
        while(!input.go && !input.r) yield return null;
        Restart(chapter,point,true);
    }

    public void RetryLevel() { if(mode==Mode.Lost) Restart(chapter,point,true); }
    public void ExitLevel() => Finish(settled);

    /// 紀念冊：一章從頭到尾沒扣過信賴度就記一段，三章可以分開做到。
    void Trusted(int n) { if(!stained && !CampusCore.Ease.On) Album.Part(CampusCore.ZoneId.Society,1<<(n-1),7); }
    /// 追問的話全部讀過，才算追問過那一句。跟已讀台詞一樣記在這台電腦上。
    (int,int) IKeepsake.Gathered
    {
        get
        {
            int got=0, all=0;
            foreach(var c in script.crosses.Values) foreach(var l in c.lines)
            {
                if(l.press.Count==0) continue;
                all++; bool heard=true; foreach(var n in l.press) if(n.Line) heard&=CourtProgress.Read(n.text); if(heard) got++;
            }
            return (got,all);
        }
    }
    bool IKeepsake.Feat => (Album.Of(CampusCore.ZoneId.Society).part&7)==7;

    void Finish(bool won)
    {
        if(ended) return;
        ended=true; CourtProgress.Flush();
        if(won) OnLevelCleared?.Invoke(); else OnLevelExited?.Invoke();
        done?.Invoke(won);
    }
}
}
