using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using V = UnityEngine.Vector3;

namespace MingChuan.Level07_Language
{
/// 滑鼠與鍵盤、提示、鏡頭、介面和音效。流程與判定在 GlobeCustomsGame.cs。
public sealed partial class GlobeCustomsGame
{
    static readonly Color gold=new(1,.80f,.28f), mint=new(.46f,1,.72f), pink=new(1,.36f,.50f), navy=new(.10f,.16f,.32f), plate=new(1,.97f,.90f,.94f);
    static readonly Color greenInk=new(.03f,.42f,.17f), redInk=new(.80f,.03f,.06f);
    StageHud hud;
    internal SoundBoard sound;
    float tone=1;
    readonly List<Image> hearts=new(), slots=new();
    Image patienceBar;
    RectTransform patienceFrame;
    TMP_Text patienceText;
    Transform marker;
    Material markerGlow;
    Proof hover;
    int hoverPad=-1;
    bool globeDrag;
    Vector2 pressed, last, sway;
    float dragged, spoken, noteTime, pulse;
    string note;
    V eye, look, seen, faced;

    void Say(string text,float pitch) { stage.speech.text=text; stage.speech.maxVisibleCharacters=0; spoken=0; tone=Mathf.Lerp(1,pitch,.55f); }
    void Hush() => stage.speech.text="";
    void Note(string text,float seconds) { note=text; noteTime=seconds; }

    void BuildMarker()
    {
        markerGlow=stage.Glow(7,Color.black,Resources.Load<Texture2D>("LibRing"));
        marker=stage.Card("Hint",stage.Square(1),markerGlow).transform;
    }

    /// 連續蓋對時一階一階往上，留在配樂的調性裡，不用改音高。
    void Yes(int step) => Later("yes_"+Mathf.Clamp(step,1,3));
    /// 對錯的回應比「啪」晚一點點，蓋章那一下才乾淨。
    void Later(string cue,float wait=.13f) { next=cue; due=wait; }
    string next; float due;

    void Hud()
    {
        hud=new GameObject("Customs HUD",typeof(RectTransform)).AddComponent<StageHud>();
        hud.transform.SetParent(transform,false);
        hud.Build(plate,navy,"拖曳地球儀（或 WASD）　點地標選國家　1 綠章　2 紅章　左鍵蓋章　右鍵放下　R 重試　Esc 暫停");
        var left=hud.Picture("LibCard",null,new(0,1),new(98,-38),new(156,48),plate,-2);
        for(int i=0;i<3;i++) hearts.Add(hud.Picture("LibHeart",left.transform,Vector2.one*.5f,new((i-1)*44,0),new(36,36),pink));
        // 進度圓點排在愛心和耐心條之間，右上角留給航班看板。
        var right=hud.Picture("LibCard",null,new(0,1),new(324,-24),new(276,32),plate,1);
        for(int i=0;i<12;i++) slots.Add(hud.Picture("LibCard",right.transform,Vector2.one*.5f,new((i-5.5f)*21.5f,0),new(16,16),Color.gray));
        var frame=hud.Picture("LibCard",null,new(.5f,1),new(0,-26),new(330,28),plate);
        patienceFrame=frame.rectTransform;
        patienceBar=hud.Picture("LibCard",frame.transform,new(0,.5f),new(6,0),new(0,18),mint);
        patienceBar.rectTransform.pivot=new(0,.5f);
        patienceText=hud.Text("",frame.transform,Vector2.one*.5f,new(0,1),new(300,24),14,navy);
        patienceFrame.gameObject.SetActive(false);
        var strip=hud.Picture("LibCard",null,new(.5f,0),new(0,20),new(940,28),new Color(.08f,.10f,.24f,.72f));
        strip.transform.SetSiblingIndex(0);
        hud.shoutHeight=118;
    }

    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => ended;
    bool ILevel.Cleared => mode==Mode.Won;
    string ILevel.LeaveNote => "離開的話，這一關下次要從頭開始";
    void ILevel.Leave() => ExitLevel();
    void ILevel.Paused() { dt=0; }
    void ILevel.Resumed() { globeDrag=false; }     // 拖到一半放開，不算點選國家

    void Update()
    {
        if(ended) return;
        var k=Keyboard.current;
        if(mode!=Mode.Won && k?.rKey.wasPressedThisFrame==true) { RetryLevel(); return; }
        float real=Mathf.Min(Time.deltaTime,.05f);
        freeze-=real;
        dt=freeze>0?0:real;
        Physics.SyncTransforms();
        if(Mouse.current!=null) Control(k,Mouse.current,real);
        if(mode==Mode.Inspect && patienceMax>0 && papers.Open && !hand.Busy && (patience-=dt)<=0) { Hurt("旅客等太久了，看完線索就蓋章"); verdict=Verdict.Timeout; }
        Draw(real);
        Panel(real);
        if(next!=null && (due-=dt)<=0) { sound.Play(next); next=null; }
        hud.Say(Tip());
    }

    void Control(Keyboard k,Mouse mouse,float real)
    {
        Vector2 pointer=mouse.position.ReadValue();
        float unit=720f/Screen.height;
        var ray=view.ScreenPointToRay(pointer);
        bool work=mode is Mode.Inspect or Mode.Walk or Mode.Judge, act=mode==Mode.Inspect && papers.Open && !hand.Busy;
        bool click=mouse.leftButton.wasPressedThisFrame, cancel=mouse.rightButton.wasPressedThisFrame;
        var on=Proof.None; V p=V.zero, n=V.up; int pad=-1; float far=99;
        if(Physics.Raycast(ray,out var hit,14) && hit.transform.IsChildOf(transform))
        {
            far=hit.distance;
            pad=hand.Index(hit.transform);
            on=papers.Of(hit.collider);
            p=transform.InverseTransformPoint(hit.point);
            if(on!=Proof.None) n=papers.transform.up;
            else if(hit.transform==stage.scanScreen) { on=Proof.Bag; n=V.back; }
            else if(guest && hit.transform==guest.transform || boss && hit.transform==boss.transform) { on=Proof.Person; n=V.back; p.z-=.42f; }
        }
        bool overGlobe=work && globe.Hit(ray,out float gd) && gd<far;
        if(overGlobe) { on=Proof.None; pad=-1; }

        // 地球儀：按住拖曳旋轉，沒有移動就放開代表點選。
        if(work && (click && overGlobe || cancel && (hand.held<0 || overGlobe))) { globeDrag=true; pressed=last=pointer; dragged=0; }
        globe.hover=overGlobe||globeDrag?globe.Pick(view,pointer):-1;
        if(globeDrag)
        {
            var move=(pointer-last)*unit; last=pointer;
            dragged=Mathf.Max(dragged,Vector2.Distance(pointer,pressed)*unit);
            if(mouse.leftButton.isPressed || mouse.rightButton.isPressed) globe.Push(dragged>6?move*.36f/Mathf.Max(real,.004f):Vector2.zero);
            else
            {
                globeDrag=false;
                int pick=dragged<=6 && mouse.leftButton.wasReleasedThisFrame?globe.Pick(view,pointer):-1;
                if(pick>=0) { globe.Select(pick); sound.Play("pick",1,.35f); PaintedStage.Burst(stage.stars,globe.Spot(pick),8); }
            }
        }
        globe.dragging=globeDrag;
        float Axis(Key a,Key b,Key c,Key d) => k==null?0:(k[a].isPressed||k[b].isPressed?1:0)-(k[c].isPressed||k[d].isPressed?1:0);
        float ax=Axis(Key.D,Key.RightArrow,Key.A,Key.LeftArrow), ay=Axis(Key.W,Key.UpArrow,Key.S,Key.DownArrow);
        if(work && !globeDrag && (ax!=0 || ay!=0)) globe.Push(new Vector2(ax*-95,ay*-70));

        hover=papers.hover=act?on:Proof.None;
        hoverPad=work?pad:-1;
        if(work)
        {
            if(k?.digit1Key.wasPressedThisFrame==true || k?.numpad1Key.wasPressedThisFrame==true) Grab(hand.held==0?-1:0);
            if(k?.digit2Key.wasPressedThisFrame==true || k?.numpad2Key.wasPressedThisFrame==true) Grab(hand.held==1?-1:1);
            if(cancel && hand.held>=0 && !overGlobe) Grab(-1);
            if(click && !overGlobe)
            {
                if(pad>=0) Grab(pad);
                else if(act && hand.held==0) Green(on);
                else if(act && hand.held==1) Red(on,p,n);
                else if(act && on!=Proof.None) Note("先拿起印章：綠章放行（1），紅章退件（2）",2);
            }
        }
        if(mode==Mode.Hunt && click && !hand.Busy && hand.held==1) Swat(ray,pointer*unit,unit);

        // 手上的印章懸在游標指到的表面上，轉地球儀時讓到旁邊。
        if(hand.held<0) return;
        if(on==Proof.None || mode==Mode.Hunt) p=Float(ray,out n);
        if(overGlobe || globeDrag) { p=new V(.98f,1.5f,-.15f); n=V.up; }
        hand.Aim(p,n);
    }

    void Swat(Ray ray,Vector2 pointer,float unit)
    {
        float gap=Vector2.Distance((Vector2)view.WorldToScreenPoint(boss.Center)*unit,pointer);
        bool got=gap<118 && boss.dizzyTime<=0 && boss.goal.y>0 && (boss.transform.localPosition-boss.goal).magnitude<1.1f;
        V at=got?transform.InverseTransformPoint(boss.Center)+V.back*.42f:Float(ray,out _);
        hand.Slam(at,V.back,()=>
        {
            Thump(transform.TransformPoint(at),Proof.Person);
            if(!got || !boss) return;
            hits++;
            boss.Hurt();
            PaintedStage.Burst(stage.smoke,boss.Center,18);
            hud.Shout($"啪！ {hits} / 3",gold,.8f);
            Yes(hits);
        });
    }

    void Grab(int i)
    {
        if(hand.Busy || hand.held==i) return;
        hand.Hold(i);
        sound.Play(i<0?"stamp_down":"stamp_up",1,.2f);
    }

    V Float(Ray ray,out V normal)
    {
        V o=transform.InverseTransformPoint(ray.origin), d=ray.direction;
        normal=V.up;
        if(d.y<-.02f) { var q=o+d*((1.38f-o.y)/d.y); if(q.z<1.15f) return q; }
        normal=V.back;
        return o+d*((1.75f-o.z)/Mathf.Max(.05f,d.z));
    }

    string Tip()
    {
        noteTime-=Time.deltaTime;
        bool fresh=noteTime>0 && note!=null;
        switch(mode)
        {
            case Mode.Intro: return "歡迎來到紙雕海關，今天由你蓋章";
            case Mode.Lost: return (fresh?note+"　":"")+"按 R 從這一段重新開始";
            case Mode.Won: return "P 觀光語文大樓已淨化";
            case Mode.Hunt: return fresh?note:"紅章在手上，看準探頭的紫霧按左鍵";
            case Mode.Crush: return "";
        }
        if(fresh) return note;
        if(mode!=Mode.Inspect) return phase==0?"下一位旅客來了，聽聽他想去哪裡":"";
        if(hand.held==1 && hover!=Proof.None) return hover switch
        {
            Proof.Ticket=>"蓋在機票上：目的地不對", Proof.Photo=>"蓋在照片上：不是本人", Proof.Date=>"蓋在效期上：已經過期",
            Proof.Bag=>stage.scanning?"蓋在 X 光螢幕上：行李有紫霧":"X 光機還沒啟動", Proof.Person=>"蓋在旅客身上：他就是紫霧", _=>"紅章要蓋在有問題的地方"
        };
        if(bossOpen) return $"證件全是破綻！用紅章蓋滿三個（{bossProofs.Count} / 3）";
        if(phase==0)
        {
            if(globe.selected<0) return "拖曳地球儀，找到他說的地標，點一下";
            if(globe.selected!=current.target) return "再轉一轉，找出他說的那個地標";
            if(hand.held!=0) return $"沒錯，是{TravelCase.nations[globe.selected].name}！拿起綠色印章（點它或按 1）";
            return "對準護照右頁的圓圈，按左鍵「啪」！";
        }
        if(globe.hover>=0 && globe.hover!=globe.selected) return "點一下選擇這個目的地";
        if(progress==2) return "先找出他要去的國家，再比對機票上的國旗";
        return "都正確就選好國家蓋綠章，有破綻就在破綻上蓋紅章";
    }

    void Draw(float real)
    {
        // 說話逐字出現，順便發出旅客的聲音。
        int length=stage.speech.text.Length;
        if(length>0)
        {
            int before=(int)spoken;
            spoken=Mathf.Min(length,spoken+dt*21);
            stage.speech.maxVisibleCharacters=(int)spoken;
            if((int)spoken/3!=before/3) sound.Play("talk",1,-.05f,tone);
        }
        stage.bubble.localScale=V.Lerp(stage.bubble.localScale,V.one*(length>0?.86f:0),1-Mathf.Exp(-13*dt));
        if(guest) { guest.talking=length>0 && spoken<length; guest.Tick(dt); }
        foreach(var t in line) t.Tick(dt);
        foreach(var t in folk) t.Tick(dt);
        if(boss) boss.Tick(dt);
        if(suitcase && caseAge<.2f && caseAge+dt>=.2f) sound.Play("case_in",1,-.4f);
        caseAge+=dt;
        if(suitcase)
        {
            // 行李滑進機器後，螢幕開始掃描。
            float t=Mathf.Clamp01((caseAge-.25f)/1.1f);
            suitcase.localPosition=new(Mathf.Lerp(-.72f,-3.0f,t*t*(3-2*t)),.90f+.5f*Mathf.Max(0,1-caseAge*5),2.36f);
            suitcase.localScale=V.one*.62f;
            if(t>=1) { Destroy(suitcase.gameObject); suitcase=null; stage.Scan(current?.items); sound.Play("scan",1,-.5f); }
        }
        if(mode!=Mode.Won) stage.fog=Mathf.MoveTowards(stage.fog,phase>=4?.85f:1-progress*.045f,dt*.4f);
        stage.Tick(dt);
        papers.Tick(dt,hand.held==1);
        hand.Tick(dt,hoverPad);
        globe.Tick(view,real);
        sound.Bed("globe_spin",Mathf.Clamp01(globe.Speed/170-.06f),1.002f+.35f*Mathf.Clamp01(globe.Speed/320));
        Hint(real);

        // 開場與結尾拉遠看到小熊，值勤時鏡頭跟著游標微微轉動。
        shake=Mathf.MoveTowards(shake,0,real*1.5f);
        seen=V.Lerp(seen,eye,1-Mathf.Exp(-4.2f*real));
        faced=V.Lerp(faced,look,1-Mathf.Exp(-4.2f*real));
        var lean=Vector2.zero;
        if(Mouse.current!=null && mode is not (Mode.Won or Mode.Intro))
        {
            var m=Mouse.current.position.ReadValue();
            lean=new(Mathf.Clamp(m.x/Screen.width*2-1,-1,1),Mathf.Clamp(m.y/Screen.height*2-1,-1,1));
        }
        sway=Vector2.Lerp(sway,lean,1-Mathf.Exp(-3*real));
        // 畫面比 16:9 窄（例如 16:10）時把上下拉開，左右看到的範圍不變，桌邊的立牌才不會被切掉。
        view.fieldOfView=2*Mathf.Atan(Mathf.Tan(25*Mathf.Deg2Rad)*Mathf.Max(1,16f/9/Mathf.Max(.5f,view.aspect)))*Mathf.Rad2Deg;
        view.transform.localPosition=seen+new V(Mathf.Sin(Time.time*71),Mathf.Sin(Time.time*83),0)*shake*.07f;
        view.transform.localRotation=Quaternion.LookRotation(faced-seen)*Quaternion.Euler(-1.0f*sway.y,1.6f*sway.x,shake*1.2f*Mathf.Sin(Time.time*60));
        bool outside=seen.z<-4.6f;
        if(bear.gameObject.activeSelf!=outside) bear.gameObject.SetActive(outside);
        if(outside) bear.Pose(0,true,0,dt);
    }

    /// 教學段用金環指出下一步。
    void Hint(float real)
    {
        pulse+=real;
        bool show=phase==0 && mode==Mode.Inspect && papers.Open;
        V spot=V.zero;
        if(show)
        {
            if(globe.selected!=current.target) { show=globe.Facing(current.target,view); spot=globe.Spot(current.target); }
            else if(hand.held!=0) spot=transform.TransformPoint(new V(1.02f,1.62f,-.26f));
            else spot=papers.Center(Proof.Passport);
            spot+=(view.transform.position-spot).normalized*.5f;
        }
        marker.gameObject.SetActive(show);
        if(!show) return;
        float beat=.5f+.5f*Mathf.Sin(pulse*7);
        marker.position=spot;
        marker.localScale=V.one*(.42f+.16f*beat);
        markerGlow.SetColor("_Color",new Color(1.5f,1.0f,.2f)*(.5f+.5f*beat));
    }

    void Panel(float real)
    {
        hud.shoutSide=seen.z<-4.6f?-190:0;     // 拉遠時大字讓開右邊的航班看板
        hud.Tick(real);
        float k=1-Mathf.Exp(-9*real);
        for(int i=0;i<3;i++)
        {
            hearts[i].color=i<lives?pink:new Color(.62f,.60f,.64f,.55f);
            hearts[i].rectTransform.localScale=V.Lerp(hearts[i].rectTransform.localScale,V.one*(i<lives?1:.72f),k);
        }
        for(int i=0;i<12;i++)
        {
            bool past=i<progress, now=i==progress;
            slots[i].color=past?new Color(.16f,.70f,.42f):now?Color.Lerp(gold,new Color(1,.55f,.2f),.5f+.5f*Mathf.Sin(Time.time*6)):new Color(.74f,.74f,.78f);
            slots[i].rectTransform.localScale=V.Lerp(slots[i].rectTransform.localScale,V.one*(past?1:now?1.12f:.7f),k);
        }
        bool timing=patienceMax>0 && mode is Mode.Inspect or Mode.Judge;
        if(patienceFrame.gameObject.activeSelf!=timing) patienceFrame.gameObject.SetActive(timing);
        if(!timing) return;
        float rest=Mathf.Clamp01(patience/patienceMax);
        patienceBar.rectTransform.sizeDelta=new(318*rest,18);
        patienceBar.color=rest>.5f?new Color(.20f,.74f,.50f):rest>.25f?gold:pink;
        patienceText.text=rest>.25f?"旅客的耐心":"快一點！";
    }
}
}
