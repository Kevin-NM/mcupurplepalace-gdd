using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;
using C = MingChuan.Level10_Society.CourtStage;
using K = UnityEngine.InputSystem.Key;

namespace MingChuan.Level10_Society
{
/// 每格的輸入、逐字對話、表情動作、鏡頭、法庭記錄與對話紀錄。流程在 PaperCourtGame.cs。
public sealed partial class PaperCourtGame
{
    /// 這一格按了什麼。go 是往下（左鍵沒點到按鈕、空白鍵、Enter）。
    struct Input10 { internal bool go, enter, click, tap, left, right, up, down, q, e, f, r, tab, log, back, moved; internal int digit; internal float wheel; internal Vector2 pointer; }
    enum Overlay { None, Record, Holding, Log }
    Input10 input; Overlay overlay;
    Camera view; Shot target; V eye, look; float fov=40, ease=99, shotAge, shake, noteTime, freeze, held; Shot? locked;
    float fogGoal=1, beamAge=9, slamPose, pointPose; int consumed=-1; bool hold, dragging; Vector2 pressAt, lastAt, lastPointer; float dragged; string note="";

    static Color ColorOf(Who w) => w switch { Who.Judge=>new Color(1,.80f,.36f), Who.Eagle=>new Color(.86f,.56f,.92f), Who.Ali=>new Color(1,.86f,.42f), Who.Goose=>new Color(.82f,.90f,1),
        Who.Fox=>new Color(1,.62f,.36f), Who.Bear=>new Color(.50f,.86f,1), Who.Fog=>new Color(.78f,.50f,1), Who.Crowd=>new Color(.74f,.80f,.86f), _=>Color.white };

    // ---------------------------------------------------------------- 觸控：手指直接點與拖，走動時左手是搖桿，抬頭找東西時滑動轉視角
    static PaperCourtGame me; bool known;
    static bool Free1 => me && !me.ended && me.overlay==Overlay.None;
    static string Zooming(string word) => me && me.viewer && me.viewer.open!=null && !me.viewer.fitting && me.mode!=Mode.Talk && (me.overlay==Overlay.Holding || !me.hud.Boxed)?word:null;      // 對話框出來時讓開
    static readonly ThumbPlan.Button record=new ThumbPlan.Button(() => Free1 && me.mode is Mode.Talk or Mode.Walk && me.file.items.Count>0?"記錄":null,K.Tab,60,662,92).Quiet;
    static readonly ThumbPlan desk=new(){ pointer=true, buttons=new[]
    {
        record, new ThumbPlan.Button(() => Free1 && me.mode is Mode.Talk or Mode.Cross && me.history.Count>1?"對話":null,K.H,164,662,92).Quiet, new ThumbPlan.Button(() => Free1 && me.mode==Mode.Talk && me.known?"快轉":null,K.LeftShift,268,662,92).Quiet,
        new ThumbPlan.Button(() => Zooming("拉近"),K.PageUp,304,122,104).Quiet, new ThumbPlan.Button(() => Zooming("拉遠"),K.PageDown,180,122,104).Quiet
    }};
    static readonly ThumbPlan stroll=new(){ pad=ThumbPlan.Pad.Stick, pointer=true, buttons=new[]{ record, new ThumbPlan.Button(() => Free1 && me.mode==Mode.Walk?me.closeBy:null,K.E,124,122,140) } };
    static readonly ThumbPlan search=new(){ look=true, buttons=new[]{ new ThumbPlan.Button("就是它",K.Space,128,126,150), new ThumbPlan.Button("再想想",K.Q,300,104,112) } };
    ThumbPlan IThumbs.Thumbs => ended?null:mode==Mode.Aim?search:mode==Mode.Walk && overlay==Overlay.None?stroll:desk;

    // ---------------------------------------------------------------- 鏡頭
    /// 直接換鏡頭。協程比 Update 晚跑，所以這裡就把鏡頭擺好，不然會慢一格。
    void Cut(Shot s) { target=s; eye=s.eye; look=s.look; fov=s.fov; ease=99; shotAge=0; Aim(0); }
    void Ease(Shot s,float rate) { target=s; ease=rate; shotAge=0; }

    /// 誰在說話就拍誰。人站在哪裡就從那裡找鏡頭，所以同一個角色坐旁聽席、站證人台都拍得到。
    Shot ShotOf(Who w,bool near,bool thought)
    {
        switch(w)
        {
            case Who.Judge: return near?C.JudgeNear:C.Judge;
            case Who.Ali: return near?C.AliNear:C.Ali;
            case Who.Crowd: return walking?C.CrowdNear:C.Gallery;
            case Who.Fog: return C.Fog;
            case Who.Bear:
                if(!walking) return thought?C.Think:near?C.Push:C.Defense;
                { var p=bear.transform.localPosition; foreach(float turn in new[]{20f,-20,55,-55,90,-90,130,-130,180}) { var e=p+Quaternion.Euler(0,bearYaw+turn,0)*V.forward*2.35f+V.up*1.6f; var o=new Vector2(e.x,e.z-2.2f); if(Mathf.Abs(e.x)>9 || e.z>5.7f || e.z<-3.2f || o.magnitude<1.3f || Crowded(e,p)) continue; return new Shot(e,p+V.up*1.14f,36); } return new Shot(p+new V(1.2f,1.7f,-2),p+V.up*1.14f,36); }
        }
        var a=Of(w); if(!a || !a.gameObject.activeSelf) return target; var at=a.Spot;
        if((at-C.WitnessAt).sqrMagnitude<.2f) return near?C.WitnessNear:C.Witness;
        if((at-C.EagleAt).sqrMagnitude<.2f) return near?C.EagleNear:C.Prosecution;
        if(at.z<-4) return new Shot(new(at.x*.72f,1.85f,-1.9f),at+V.up*1.32f,36);
        return new Shot(at+new V(-.5f,1.75f,-3.1f),at+V.up*1.38f,34);
    }
    /// 鏡頭到小熊之間有沒有別人擋著。
    bool Crowded(V e,V p)
    {
        foreach(var a in cast.Values) { if(!a.gameObject.activeSelf || a.who==Who.Judge) continue; var s=a.Spot-e; s.y=0; var d=p-e; d.y=0; float t=Mathf.Clamp01(V.Dot(s,d)/d.sqrMagnitude); if((s-d*t).magnitude<.75f && t<.9f) return true; }
        return false;
    }
    void Frame(Who w,bool near,bool thought)
    {
        if(locked!=null) return;
        var s=ShotOf(w,near,thought); if(s.Equals(target) && ease>=99) return;
        if(held>0 && s.look==target.look) return;
        // 同一個人從遠到近，用推的；換人才切
        if((s.look-target.look).magnitude<.7f && shotAge>.2f) Ease(s,5); else Cut(s);
    }

    void Note(string text) { note=text; noteTime=2.6f; hud.Tip(text); }
    void Hint(string text) { if(noteTime<=0) hud.Tip(text); }

    bool Advance()
    {
        if(!input.go || overlay!=Overlay.None || Time.frameCount==consumed) return false;
        consumed=Time.frameCount; return true;
    }

    // ---------------------------------------------------------------- 逐字
    readonly struct Beat { internal readonly int at; internal readonly char kind; internal Beat(int a,char k) { at=a; kind=k; } }
    readonly List<Beat> beats=new(); string plain=""; float typed, wait; int beat;

    /// 把標記換成顏色，並記下哪個字後面要停頓或震動。
    void Compose(string text,Color color)
    {
        var rich=new StringBuilder(); var raw=new StringBuilder(); beats.Clear(); beat=0; wait=0;
        foreach(char ch in text) switch(ch)
        {
            case '[': rich.Append("<color=#FFC94D>"); break;
            case '{': rich.Append("<color=#FF9E66>"); break;
            case ']': case '}': rich.Append("</color>"); break;
            case '/': beats.Add(new Beat(raw.Length,'/')); break;
            case '＊': beats.Add(new Beat(raw.Length,'*')); break;
            default: rich.Append(ch); raw.Append(ch); break;
        }
        plain=raw.ToString(); hud.body.text=rich.ToString(); hud.body.color=color; hud.body.maxVisibleCharacters=0;
    }

    static float Pace(Who w) => w switch { Who.Judge=>21, Who.Goose=>36, Who.Fox=>30, Who.Eagle=>26, Who.Ali=>29, Who.Fog=>17, Who.Crowd=>32, _=>32 };
    static string Voice(Who w) => w switch { Who.Judge=>"talk_judge", Who.Eagle=>"talk_eagle", Who.Goose=>"talk_goose", Who.Fox=>"talk_fox", Who.Ali=>"talk_ali", Who.Fog=>"talk_fog", Who.Crowd=>"talk_crowd", _=>"talk_bear" };
    static float Side(Who w) => w switch { Who.Eagle=>.28f, Who.Bear or Who.Ali=>-.25f, _=>0 };

    /// 往前打幾個字。全部打完回傳 true。
    bool Type(Who w,float pace,bool quiet=false,bool deep=false)
    {
        int len=plain.Length; if(typed>=len) { hud.body.maxVisibleCharacters=99999; if(Of(w)) Of(w).talking=false; return true; }
        float dt=Time.deltaTime; if(wait>0) { wait-=dt; if(Of(w)) Of(w).talking=wait<.12f && !quiet; return false; }
        if(Of(w)) Of(w).talking=!quiet;
        int was=(int)typed; typed=Mathf.Min(len,typed+dt*pace*words); int now=(int)typed;
        while(beat<beats.Count && beats[beat].at<=now)
        {
            var b=beats[beat++]; if(b.kind=='/') { typed=now=Mathf.Max(was,b.at); wait=.36f; }
            else { typed=now=Mathf.Max(was,b.at); shake=Mathf.Max(shake,.6f); hud.hud.Flash(new Color(1,1,1,.42f)); sound.Play("hit"); freeze=.05f; wait=.10f; }
        }
        for(int i=was;i<now && i<len;i++)
        {
            char ch=plain[i]; if(ch is '，' or '、') wait=Mathf.Max(wait,.09f); else if(ch is '。' or '！' or '？' or '：') wait=Mathf.Max(wait,i<len-1?.17f:0); else if(ch is '…' or '—') wait=Mathf.Max(wait,.05f);
        }
        if(now!=was && now%2==0 && now>0 && !char.IsPunctuation(plain[now-1]) && plain[now-1]!='　') sound.Play(Voice(w),quiet?.45f:.8f,Side(w),deep?.72f:1);
        hud.body.maxVisibleCharacters=now; return false;
    }

    readonly List<string> history=new();

    /// 說一句話：換臉、做動作、切鏡頭、逐字顯示，等玩家往下。看過的台詞按住 Shift 會連續跳過。
    IEnumerator Line(Node n,bool plainLine=false,bool statement=false)
    {
        mode=Mode.Talk; var a=Of(n.who); bool near=Array.IndexOf(n.acts,"近")>=0; int face=CourtScript.Face(n.who,n.face); bool dark=n.who==Who.Eagle && n.face=="黑";
        if(a) { a.Face(face); if(n.who==Who.Eagle) a.haunted=dark?1:chapter==3 && settled==false && a.haunted>0?.4f:0; a.tremble=0; a.wings=false; }
        if(n.who!=Who.Bear) { pointPose=0; }
        // 走動調查時小熊常站在鏡頭和說話的人中間，沒輪到他說話就先藏起來
        if(walking) bear.gameObject.SetActive(n.who==Who.Bear && locked==null);
        if(noteTime<=0) hud.Tip("");
        Frame(n.who,near,n.thought); held=0;
        foreach(var act in n.acts) Act(n.who,act);
        hud.ShowBox(true); hud.Speaker(CourtScript.NameOf(n.who),ColorOf(n.who));
        string text=n.thought?"（"+n.text+"）":n.text; Compose(text,statement?CourtHud.Mint:n.thought?CourtHud.Thought:CourtHud.Cream);
        hud.next.gameObject.SetActive(false); typed=0; consumed=Time.frameCount;
        known=CourtProgress.Read(n.text); CourtProgress.Mark(n.text);
        history.Add($"<color=#{ColorUtility.ToHtmlStringRGB(ColorOf(n.who))}>{CourtScript.NameOf(n.who)}</color>　{hud.body.text}"); if(history.Count>240) history.RemoveAt(0);
        float pace=Pace(n.who)*(n.thought?1.15f:1);
        while(true)
        {
            if(overlay!=Overlay.None) { yield return null; continue; }
            if(hold && known) { typed=plain.Length; beat=beats.Count; }
            if(Type(n.who,pace,n.thought,dark || n.who==Who.Fog)) break;
            if(Advance()) { typed=plain.Length; beat=beats.Count; wait=0; }
            yield return null;
        }
        hud.body.maxVisibleCharacters=99999; hud.next.gameObject.SetActive(true);
        for(float t=0;;t+=Time.deltaTime) { yield return null; if(overlay!=Overlay.None) { t=0; continue; } if(Advance() || hold && known && t>.045f) break; }
        hud.next.gameObject.SetActive(false); if(a) { a.tremble=0; a.wings=false; }
        if(n.who==Who.Bear && Array.IndexOf(n.acts,"拍")>=0) pointPose=0;
    }

    void Act(Who w,string act)
    {
        var a=Of(w);
        switch(act)
        {
            case "仰": Damage(a); break;
            case "抖": a.tremble=1; sound.Play("rattle",.7f,Side(w)); break;
            case "跳": a.Jump(); sound.Play("hop",.8f,Side(w)); break;
            case "轉": a.Spin(3); a.Shake(1); sound.Play("whoosh"); shake=.7f; PaintedStage.Burst(stage.stars,a.Center,14); break;
            case "揮": a.Wave(); sound.Play("paper",.8f,Side(w)); break;
            case "鞠": a.Bow(); sound.Play("paper",.8f,Side(w)); break;
            case "飛": a.wings=true; sound.Play("flap"); PaintedStage.Burst(stage.feathers,a.Center,16); break;
            case "指": pointPose=1; sound.Play("whoosh",.6f,-.2f); break;
            case "拍": slamPose=1; pointPose=1; sound.Play("slam"); shake=Mathf.Max(shake,.35f); break;
            case "縮": bear.Hurt(); sound.Play("hop",.6f,-.2f); break;
        }
    }

    /// 被說中要害：往後一仰，星星、白光、全場譁然。
    void Damage(PaperActor a)
    {
        a.Hit(); sound.Play("damage"); shake=Mathf.Max(shake,.55f); freeze=.06f;
        hud.hud.Flash(new Color(1,1,1,.45f)); stage.Murmur(1);
        PaintedStage.Burst(stage.stars,a.Center+V.up*.3f,6); PaintedStage.Burst(stage.smoke,a.Center,6);
        if(a.who==Who.Eagle) PaintedStage.Burst(stage.feathers,a.Center,10);
    }

    // ---------------------------------------------------------------- 法庭記錄與對話紀錄
    string pending, offered; bool must, presenting, recPeople; int recAt; string recAsk; float logAt;

    void OpenRecord(string ask,bool offer)
    {
        overlay=Overlay.Record; presenting=offer; recAsk=ask; if(!must) recPeople=false; int n=recPeople?file.met.Count:file.items.Count; recAt=Mathf.Clamp(recAt,0,n-1); sound.Play("page"); Draw();
    }
    void Draw() => hud.Record(file,recPeople,presenting && (must || !recPeople),recAsk,recAt,true,must);
    void CloseRecord() { overlay=Overlay.None; presenting=false; hud.Record(null,false,false,null,0,false); sound.Play("page",.7f); consumed=Time.frameCount; }

    void Overlays()
    {
        bool free=mode is Mode.Talk or Mode.Cross or Mode.Walk;
        if(overlay==Overlay.None)
        {
            if(free && file.items.Count>0 && (input.tab || mode==Mode.Cross && input.click && hud.open.Hit(input.pointer))) { OpenRecord(null,mode==Mode.Cross); input=default; input.digit=-1; }
            else if(free && input.log && history.Count>0) { overlay=Overlay.Log; logAt=history.Count-1; hud.Log(history,history.Count-1); sound.Play("page"); input=default; input.digit=-1; }
            return;
        }
        if(overlay==Overlay.Log)
        {
            // 觸控：上下滑動翻看，點一下關閉
            if(Thumbs.On)
            {
                var m=Mouse.current; if(input.click) { flick=true; pressAt=lastAt=input.pointer; dragged=0; } float unit=720f/Mathf.Max(1,Screen.height);
                if(flick) { dragged=Mathf.Max(dragged,Vector2.Distance(input.pointer,pressAt)*unit); if(dragged>14) input.wheel=(lastAt.y-input.pointer.y)*unit/60; lastAt=input.pointer; }
                bool lifted=flick && (m==null || !m.leftButton.isPressed); if(lifted) flick=false; input.click=lifted && dragged<=14;
            }
            float to=Mathf.Clamp(logAt-input.wheel*2-(input.up?1:0)+(input.down?1:0),Mathf.Min(5,history.Count-1),history.Count-1); if((int)to!=(int)logAt) hud.Log(history,(int)to); logAt=to;
            if(input.log || input.tab || input.back || input.click || input.enter) { overlay=Overlay.None; hud.Log(null,0); sound.Play("page",.7f); consumed=Time.frameCount; }
            return;
        }
        if(overlay==Overlay.Holding)
        {
            hud.Info(viewer.open==null?null:script.items[viewer.open],true);
            if(input.f || input.q || input.tab || input.back || input.click && hud.back.Hit(input.pointer)) { viewer.Close(); viewer.blend=0; hud.Info(null,false); hud.Quiet(false); overlay=Overlay.Record; Draw(); sound.Play("paper",.7f); }
            return;
        }
        int n=recPeople?file.met.Count:file.items.Count, was=recAt; bool people=recPeople;
        if(input.left) recAt=(recAt+n-1)%n; if(input.right) recAt=(recAt+1)%n; if(input.up || input.down) { int to=recAt+(input.up?-4:4); if(to>=0 && to<n) recAt=to; }
        if(input.digit>=0 && input.digit<n) recAt=input.digit;
        bool chosen=false; if(input.click) for(int i=0;i<n;i++) if(hud.slots[i].Hit(input.pointer)) { chosen=recAt==i && was==i && !Thumbs.On; recAt=i; }      // 觸控時一律按紅色的鍵才出示，點圖只是看
        if(!must && (input.q || input.click && (recPeople?hud.tabItems:hud.tabPeople).Hit(input.pointer))) { recPeople=!recPeople; recAt=0; }
        if(recAt!=was || people!=recPeople) { sound.Play("tick",.8f); Draw(); }
        bool offer=presenting && (must || !recPeople);
        if(offer && (input.e || input.enter || chosen || input.click && hud.confirm.Hit(input.pointer)))
        {
            string id=recPeople?KeyOf(file.met[recAt]):file.items[recAt]; pending=id; if(mode==Mode.Cross) offered=id; CloseRecord(); return;
        }
        if(!recPeople && (input.f || input.click && hud.view.Hit(input.pointer)))
        {
            overlay=Overlay.Holding; hud.Record(null,false,false,null,0,false); hud.Quiet(true); viewer.room=hud.Room(true); viewer.Open(file.items[recAt]); viewer.blend=.3f; sound.Play("paper"); return;
        }
        if(must) return;
        if(input.tab || input.back || input.click && hud.close.Hit(input.pointer) || !offer && input.enter) CloseRecord();
    }
    static string KeyOf(Who w) => w switch { Who.Bear=>"熊", Who.Ali=>"里", Who.Judge=>"審", Who.Eagle=>"鷹", Who.Goose=>"鵝", _=>"狐" };

    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => ended;
    bool ILevel.Cleared => settled;
    string ILevel.Here => ChapterNo[Mathf.Clamp(chapter,0,3)]+"　"+TitleOf(Mathf.Clamp(chapter,1,3));
    /// 記到最近的接續點（劇本裡的 @point）。
    void ILevel.Keep() { if(mode==Mode.Menu) return; keptChapter=chapter; keptPoint=point; }
    string ILevel.LeaveNote => chapter<=1?"離開的話，第一章下次要從頭開始":$"演完的章節已經記下來了，下次從{ChapterNo[chapter]}接著演";
    void ILevel.Leave() => ExitLevel();
    void ILevel.Paused() { input=default; input.digit=-1; hold=false; }
    void ILevel.Resumed() { dragging=false; consumed=Time.frameCount; }

    // ---------------------------------------------------------------- 每一格
    void Update()
    {
        if(ended) return;
        var k=Keyboard.current; var m=Mouse.current;
        float real=Mathf.Min(Time.deltaTime,.05f);
        freeze-=real; float dt=freeze>0?0:real; held-=real;
        Read(k,m,real); Overlays();
        if(viewer.open!=null && !viewer.fitting)
        {
            float ax=k==null?0:(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0);
            float ay=k==null?0:(k.wKey.isPressed||k.upArrowKey.isPressed?1:0)-(k.sKey.isPressed||k.downArrowKey.isPressed?1:0);
            viewer.Keys(new Vector2(ax,ay),real);
            viewer.Zoom(input.wheel); if(Thumbs.On && k!=null) viewer.Zoom(((k.pageUpKey.isPressed?1:0)-(k.pageDownKey.isPressed?1:0))*real*4.5f);
            if(!dragging) { var p=new Vector2(input.pointer.x/Screen.width,input.pointer.y/Screen.height)-viewer.room.center; var half=viewer.room.size*.5f; viewer.look=new(Mathf.Clamp(p.x/half.x,-1,1),Mathf.Clamp(p.y/half.y,-1,1)); }
        }
        beamAge+=dt; if(beamAge<5) stage.beamTilt=Mathf.Sin(beamAge*7)*18*Mathf.Exp(-beamAge*1.2f);
        stage.fog=Mathf.MoveTowards(stage.fog,fogGoal,dt*.35f);
        foreach(var a in cast.Values) if(a.gameObject.activeSelf) a.Tick(dt,view);
        slamPose=Mathf.MoveTowards(slamPose,0,dt*2.2f);
        bear.slam=Mathf.SmoothStep(0,1,slamPose);
        bear.point=Mathf.MoveTowards(bear.point,pointPose,dt*6);
        bear.Pose(bearRun,true,0,dt);
        Aim(real);
        viewer.Tick(real,dragging);
        bool close=!walking && (target.eye.x<-2.5f && target.eye.x>-6);
        stage.near=Mathf.MoveTowards(stage.near,close?.75f:0,real*3);
        stage.Tick(dt,view.transform.position);
        noteTime-=real; hud.Tick(real,trust,run?.at??0,run!=null&&mode==Mode.Cross?run.seen.Count:0);
        hud.controls.text=Thumbs.On || Drill.On?"":overlay==Overlay.Holding?"拖曳或 WASD 轉動　滾輪 遠近　右鍵 放回　Esc 暫停":overlay!=Overlay.None?"":mode switch
        {
            Mode.Cross=>"空白鍵／D 下一句　A 上一句　Q 追問　E 出示　Tab 法庭記錄　H 對話紀錄　Esc 暫停",
            Mode.Talk=>"空白鍵／左鍵 往下　按住 Shift 快轉看過的　Tab 法庭記錄　H 對話紀錄　Esc 暫停",
            Mode.Walk=>"WASD 走動　E／空白鍵 調查　也可以直接點　Tab 法庭記錄　Esc 暫停",
            Mode.Inspect=>"拖曳或 WASD 轉動　滾輪 遠近　Esc 暫停",
            Mode.Choose or Mode.Menu=>"方向鍵 選擇　空白鍵 確定　也可以直接點　Esc 暫停",
            Mode.Spots=>"A D 選擇　空白鍵 調查　也可以直接點　Esc 暫停",
            Mode.Aim=>"滑鼠或 WASD 轉動視角　左鍵／空白鍵 指出來　右鍵 再想想　Esc 暫停",
            Mode.Fit=>"A D 或拖曳 轉動碎角　Esc 暫停", _=>"Esc 暫停"
        };
    }

    void Read(Keyboard k,Mouse m,float real)
    {
        var was=lastPointer; input=default; input.digit=-1; hold=false;
        if(m==null) return;
        var p=m.position.ReadValue(); input.pointer=p; lastPointer=p; input.moved=(p-was).sqrMagnitude>.2f;
        float unit=720f/Mathf.Max(1,Screen.height);
        bool Tap(K a) => k!=null && k[a].wasPressedThisFrame;
        input.click=m.leftButton.wasPressedThisFrame; input.back=m.rightButton.wasPressedThisFrame; input.wheel=Mathf.Clamp(m.scroll.ReadValue().y/120f,-1,1);
        input.left=Tap(K.A)||Tap(K.LeftArrow); input.right=Tap(K.D)||Tap(K.RightArrow); input.up=Tap(K.W)||Tap(K.UpArrow); input.down=Tap(K.S)||Tap(K.DownArrow);
        input.q=Tap(K.Q); input.e=Tap(K.E); input.f=Tap(K.F); input.r=Tap(K.R); input.tab=Tap(K.Tab); input.log=Tap(K.H); input.enter=Tap(K.Space)||Tap(K.Enter)||Tap(K.NumpadEnter);
        hold=k!=null && (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed);
        for(int i=0;i<9;i++) if(Tap(K.Digit1+i) || Tap(K.Numpad1+i)) input.digit=i;
        bool onButton=false;
        if(mode==Mode.Cross && overlay==Overlay.None && input.click)
        {
            if(hud.prev.Hit(p)) { input.left=true; onButton=true; } else if(hud.nextBtn.Hit(p)) { input.right=true; onButton=true; }
            else if(hud.press.Hit(p)) { input.q=true; onButton=true; } else if(hud.present.Hit(p)) { input.e=true; onButton=true; } else if(hud.open.Hit(p)) onButton=true;
        }
        if(viewer.open!=null)
        {
            if(input.click && !hud.back.Hit(p)) { dragging=true; pressAt=lastAt=p; dragged=0; }
            if(dragging)
            {
                var d=(p-lastAt)*unit; lastAt=p; dragged=Mathf.Max(dragged,Vector2.Distance(p,pressAt)*unit);
                if(dragged>Slop) { viewer.Drag(d,real); twist+=d.x; }
                if(!m.leftButton.isPressed) { dragging=false; if(dragged<=Slop) input.tap=true; }
            }
        }
        else dragging=false;
        input.go=input.enter || input.click && !onButton;
    }
    float twist; static float Slop => Thumbs.Pick(5,14); bool flick;

    void Aim(float real)
    {
        shotAge+=real;
        float k=ease>=99?1:1-Mathf.Exp(-ease*real);
        eye=V.Lerp(eye,target.eye,k); look=V.Lerp(look,target.look,k); fov=Mathf.Lerp(fov,target.fov,k);
        shake=Mathf.MoveTowards(shake,0,real*1.6f);
        // 每個鏡頭都慢慢往前推一點，畫面才不會死板。
        var drift=mode is Mode.Walk or Mode.Aim?V.zero:(look-eye).normalized*Mathf.Min(shotAge,8)*.025f;
        var j=real>0?new V(Mathf.Sin(Time.time*71),Mathf.Sin(Time.time*83),0)*shake*.09f:V.zero;
        if(!view) return; view.transform.localPosition=eye+drift+j;
        view.transform.localRotation=Quaternion.LookRotation(look-eye)*Quaternion.Euler(0,0,shake*2*Mathf.Sin(Time.time*60));
        view.fieldOfView=viewer.fitting?fov:Mathf.Lerp(fov,EvidenceViewer.Lens,Mathf.SmoothStep(0,1,viewer.blend));
    }
}
}
