using System;
using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using V = UnityEngine.Vector3;

namespace MingChuan.Level07_Language
{
/// 滑鼠與鍵盤、提示、鏡頭、介面和音效。流程在 GlobeCustomsGame.cs，突發事件與偽裝王在 CustomsEvents.cs。
public sealed partial class GlobeCustomsGame
{
    static readonly Color gold=new(1,.80f,.28f), mint=new(.46f,1,.72f), pink=new(1,.36f,.50f), navy=new(.10f,.16f,.32f), plate=new(1,.97f,.90f,.94f);
    static readonly Color greenInk=new(.03f,.42f,.17f), redInk=new(.80f,.03f,.06f);
    StageHud hud;
    internal SoundBoard sound;
    float tone=1;
    readonly List<Image> hearts=new(), slots=new(), posts=new();
    Image album, card; RectTransform dots; TMP_Text albumText, cardText; float cardAge=9, albumShow; bool albumOn; float askR;
    bool AlbumShown => albumOn;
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
        hud.Build(plate,navy,Thumbs.Say("拖曳地球儀（或 WASD）　點地標選國家　1 綠章　2 紅章　左鍵蓋章　右鍵放下　R 重試　Esc 暫停",""));
        var left=hud.Picture("LibCard",null,new(0,1),new(98,-38),new(156,48),plate,-2);
        for(int i=0;i<3;i++) hearts.Add(hud.Picture("LibHeart",left.transform,Vector2.one*.5f,new((i-1)*44,0),new(36,36),pink));
        // 進度圓點排在愛心和耐心條之間，右上角留給今日規定看板。
        dots=hud.Picture("LibCard",null,new(0,1),new(298,-24),new(224,32),plate,1).rectTransform;
        for(int i=0;i<14;i++) slots.Add(hud.Picture("LibCard",dots,Vector2.one*.5f,Vector2.zero,new(16,16),Color.gray));
        var frame=hud.Picture("LibCard",null,new(.5f,1),new(0,-58),new(300,26),plate);
        patienceFrame=frame.rectTransform;
        patienceBar=hud.Picture("LibCard",frame.transform,new(0,.5f),new(6,0),new(0,18),mint);
        patienceBar.rectTransform.pivot=new(0,.5f);
        patienceText=hud.Text("",frame.transform,Vector2.one*.5f,new(0,1),new(300,24),14,navy);
        patienceFrame.gameObject.SetActive(false); if(Drill.On) { left.gameObject.SetActive(false); dots.gameObject.SetActive(false); }
        var strip=hud.Picture("LibCard",null,new(.5f,0),new(0,20),new(940,28),new Color(.08f,.10f,.24f,.72f));
        strip.transform.SetSiblingIndex(0);
        hud.shoutHeight=118;
        // 剛拿到的紀念章貼在左下角，下班時攤開整本集郵冊。
        card=hud.Picture("LibCard",null,Vector2.zero,new(84,150),new(128,176),plate,-4);
        cardStamp=hud.Picture("LibPost0",card.transform,Vector2.one*.5f,new(0,14),new(104,121),Color.white);
        cardText=hud.Text("",card.transform,new(.5f,0),new(0,17),new(124,24),14,navy);
        card.gameObject.SetActive(false);
        album=hud.Picture("LibCard",null,Vector2.one*.5f,new(0,-26),new(760,352),new Color(1,.975f,.92f,.98f));
        albumText=hud.Text("",album.transform,new(.5f,1),new(0,-34),new(720,40),24,navy);
        for(int i=0;i<CustomsSim.Stamps;i++) posts.Add(hud.Picture("LibPost"+i,album.transform,new(.5f,.5f),new((i%6-2.5f)*117,(i<6?52:-84)),new(108,126),Color.white,(i*7%5-2)*1.1f));
        album.gameObject.SetActive(false);
        if(!Thumbs.On) return;
        // 觸控：左上角讓給暫停鍵，字放大，下面那排按鍵說明收掉
        corner=Thumbs.Edge.x+100; left.rectTransform.anchoredPosition=new(98+corner,-44); strip.gameObject.SetActive(false); hud.TipCard.rectTransform.anchoredPosition=new(0,38);
        patienceFrame.sizeDelta=new(300,32); patienceBar.rectTransform.anchoredPosition=new(6,0); patienceText.fontSize=19; cardText.fontSize=18; card.rectTransform.sizeDelta=new(150,186); card.rectTransform.anchoredPosition=new(Thumbs.Edge.x+96,160);
    }
    float corner; bool armed, carried; Vector2 grip;
    Image cardStamp;

    /// 剛拿到一張紀念章。
    void Postage()
    {
        if(sim.fresh<0) return;
        cardStamp.sprite=hud.Icon("LibPost"+sim.fresh); cardText.text=$"集郵冊 {sim.Collected} / {CustomsSim.Stamps}";
        sim.fresh=-1; cardAge=0; card.gameObject.SetActive(true);
        sound.Play("stamp_get",1,-.4f);
    }

    void AlbumPanel(bool on)
    {
        albumOn=on; if(!on) return;
        albumText.text=mode==Mode.Won?$"今天的集郵冊　{sim.Collected} / {CustomsSim.Stamps}":$"{CustomsPlan.title[sim.shift]}完成　服務 {sim.total} 位　集郵冊 {sim.Collected} / {CustomsSim.Stamps}";
        for(int i=0;i<posts.Count;i++) posts[i].color=(sim.album>>i&1)!=0?Color.white:new Color(.45f,.44f,.50f,.28f);
        sound.Play("page_turn",.8f);
    }

    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => ended;
    bool ILevel.Cleared => mode==Mode.Won;
    string ILevel.Here => $"{CustomsPlan.title[sim.shift]}　{CustomsPlan.place[sim.shift]}";
    void ILevel.Keep() { if(sim.at>=0 && !sim.lost) keptAt=sim.at+1; }
    string ILevel.LeaveNote => sim!=null && sim.shift>0?$"離開後回來，會從{CustomsPlan.title[sim.shift]}開始":"離開後回來，會從早班開始";
    void ILevel.Leave() => ExitLevel();
    (int,int) IKeepsake.Gathered => (sim.Collected,CustomsSim.Stamps); bool IKeepsake.Feat => sim.redone==0;
    void ILevel.Paused() { dt=0; }
    void ILevel.Resumed() { globeDrag=false; }     // 拖到一半放開，不算點選國家

    void Update()
    {
        if(ended) return;
        var k=Keyboard.current;
        askR-=Time.deltaTime;
        if(k?.rKey.wasPressedThisFrame==true && mode is not (Mode.Won or Mode.Rest))
        {
            // 一班有好幾位旅客，怕手滑：平常要按兩下。
            if(mode==Mode.Lost || askR>0) { askR=0; RetryLevel(); return; }
            askR=2.2f; Note("再按一次 R，從這一班重新開始",2.2f);
        }
        float real=Mathf.Min(Time.deltaTime,.05f);
        freeze-=real;
        dt=freeze>0?0:real;
        Physics.SyncTransforms();
        if(Mouse.current!=null) Control(k,Mouse.current,real);
        if(mode==Mode.Inspect && papers.Open && !hand.Busy && sim.Wait(dt)) { timeout=true; Ouch("旅客等太久了，看完線索就蓋章"); }
        MoveBags();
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
        bool work=mode is Mode.Inspect or Mode.Walk or Mode.Judge or Mode.Chase, act=mode==Mode.Inspect && papers.Open && !hand.Busy;
        bool click=mouse.leftButton.wasPressedThisFrame, cancel=mouse.rightButton.wasPressedThisFrame;
        var on=Proof.None; V p=V.zero, n=V.up; int pad=-1; float far=99; PaperTraveler met=null;
        if(click) skip=true;
        // 手指沒有碰著的時候，沒有「指到」這回事
        bool lifted=Thumbs.On && mouse.leftButton.wasReleasedThisFrame, touch=!Thumbs.On || mouse.leftButton.isPressed || lifted, spun=globeDrag;
        if(touch && Physics.Raycast(ray,out var hit,14) && hit.transform.IsChildOf(transform))
        {
            far=hit.distance;
            pad=hand.Index(hit.transform); if(Thumbs.On && pad>=0) pad=hand.Closer(view,pointer);
            on=papers.Of(hit.collider);
            p=transform.InverseTransformPoint(hit.point);
            if(on!=Proof.None) n=papers.transform.up;
            else if(hit.transform==stage.scanScreen) { on=Proof.Bag; n=V.back; }
            else if(guest && guest.pet && hit.transform==guest.pet) { on=Proof.Animal; n=V.back; p.z-=.2f; }
            else if(guest && hit.transform==guest.transform || boss && hit.transform==boss.transform) { on=Proof.Person; n=V.back; p.z-=.42f; }
            else if(row.Count>0) met=hit.transform.GetComponent<PaperTraveler>();
        }
        bool overGlobe=work && touch && globe.Hit(ray,out float gd) && gd<far;
        if(overGlobe) { on=Proof.None; pad=-1; }
        stage.torchAt=transform.InverseTransformPoint(ray.GetPoint(far<20?far:7));

        // 地球儀：按住拖曳旋轉，沒有移動就放開代表點選。
        if(work && (click && overGlobe || cancel && (hand.held<0 || overGlobe))) { globeDrag=true; pressed=last=pointer; dragged=0; }
        globe.hover=overGlobe||globeDrag?globe.Pick(view,pointer):-1;
        if(globeDrag)
        {
            var move=(pointer-last)*unit; last=pointer;
            dragged=Mathf.Max(dragged,Vector2.Distance(pointer,pressed)*unit);
            if(mouse.leftButton.isPressed || mouse.rightButton.isPressed) globe.Push(dragged>Slop?move*.36f/Mathf.Max(real,.004f):Vector2.zero);
            else
            {
                globeDrag=false;
                int pick=dragged<=Slop && mouse.leftButton.wasReleasedThisFrame?globe.Pick(view,pointer):-1;
                if(pick>=0 && mode is Mode.Inspect or Mode.Chase && !hand.Busy) Pick(pick);
            }
        }
        globe.dragging=globeDrag;
        float Axis(Key a,Key b,Key c,Key d) => k==null?0:(k[a].isPressed||k[b].isPressed?1:0)-(k[c].isPressed||k[d].isPressed?1:0);
        float ax=Axis(Key.D,Key.RightArrow,Key.A,Key.LeftArrow), ay=Axis(Key.W,Key.UpArrow,Key.S,Key.DownArrow);
        if(work && !globeDrag && (ax!=0 || ay!=0)) globe.Push(new Vector2(ax*-95,ay*-70));

        hover=papers.hover=act?on:Proof.None;
        hoverPad=work?pad:-1;
        // 觸控是放開才蓋：按著可以先看清楚，滑開就不算。拿起印章的那一指要拖出去才會接著蓋。
        if(click) { armed=act && !overGlobe; carried=pad>=0; grip=pointer; }
        bool put=Thumbs.On?lifted && armed && !spun && pad<0 && (!carried || Vector2.Distance(pointer,grip)*unit>40):click;
        if(work && mode!=Mode.Chase)
        {
            if(k?.digit1Key.wasPressedThisFrame==true || k?.numpad1Key.wasPressedThisFrame==true) Grab(hand.held==0?-1:0);
            if(k?.digit2Key.wasPressedThisFrame==true || k?.numpad2Key.wasPressedThisFrame==true) Grab(hand.held==1?-1:1);
            if(cancel && hand.held>=0 && !overGlobe) Grab(-1);
            if((click || put) && !overGlobe)
            {
                if(click && pad>=0) Grab(pad);
                else if(!put) { }
                else if(act && hand.held==0) Green(on);
                else if(act && hand.held==1) Red(on,p,n);
                else if(act && on!=Proof.None) Note(Thumbs.Say("先拿起印章：綠章放行（1），紅章退件（2）","先拿起印章：綠章放行，紅章退件"),2);
            }
        }
        if(click && !hand.Busy)
        {
            if(mode==Mode.Hunt && hand.held==1) Swat(ray,pointer*unit,unit);
            else if(mode==Mode.Luggage && hand.held==0) Snatch(ray,pointer*unit,unit);
            else if(mode==Mode.Swap && papers.Open && met) GiveBack(met);
            else if(mode==Mode.Lineup && hand.held==1 && met) Point(met,p+V.back*.42f);
            else if(mode==Mode.Lost && askR<-1.5f) { RetryLevel(); return; }
        }

        // 手上的印章懸在游標指到的表面上，轉地球儀時讓到旁邊。
        if(hand.held<0) return;
        if(met && mode==Mode.Lineup) { p.z-=.42f; n=V.back; }
        else if(on==Proof.None || mode is Mode.Hunt or Mode.Luggage or Mode.Lineup) p=Float(ray,out n);
        if(overGlobe || globeDrag || !touch) { p=new V(.98f,1.5f,-.15f); n=V.up; }
        hand.Aim(p,n);
    }

    void Pick(int nation)
    {
        sim.Pick(nation); globe.Route(sim.route);
        sound.Play(sim.route.Count>1?"route":"pick",1,.35f); PaintedStage.Burst(stage.stars,globe.Spot(nation),8);
        if(mode==Mode.Chase) Guess(nation);
    }

    void Grab(int i)
    {
        if(hand.Busy || hand.held==i) return;
        hand.Hold(i); if(Thumbs.On && i>=0 && note!=null && note.StartsWith("先拿起印章")) noteTime=0;      // 已經拿起來了，把位置讓給「會蓋在哪裡」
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
        bool fresh=noteTime>0 && !string.IsNullOrEmpty(note);
        switch(mode)
        {
            case Mode.Intro: case Mode.Rest: return title;
            case Mode.Lost: return (fresh?note+"　":"")+Thumbs.Say("按 R 或點一下，從這一班重新開始","點一下，從這一班重新開始");
            case Mode.Won: return title;
            case Mode.Swap: return fresh?note:"這本護照是誰的？看照片，點一下他";
            case Mode.Luggage: return Thumbs.Say("看準跳出來的行李，按左鍵接住","看準跳出來的行李，點一下接住");
            case Mode.Lineup: return fresh?note:$"團體照裡沒有的，用紅章蓋他（還有 {sim.Fakes} 位）";
            case Mode.Hunt: return fresh?note:Thumbs.Say("紅章在手上，看準探頭的紫霧按左鍵，別蓋到旅客","紅章在手上，看準探頭的紫霧點下去，別蓋到旅客");
            case Mode.Chase: return fresh?note:"聽他的線索，在地球儀上點出他躲的地方";
            case Mode.Crush: return "";
        }
        if(fresh) return note;
        if(mode!=Mode.Inspect) return "";
        if(hand.held==1 && hover!=Proof.None) return hover switch
        {
            Proof.Ticket=>"蓋在機票上：目的地或航線不對", Proof.Photo=>"蓋在照片上：不是本人", Proof.Date=>"蓋在效期上：已經過期",
            Proof.Tag=>"蓋在行李條上：會飛錯地方", Proof.Form=>"蓋在申報單上：和 X 光不一樣", Proof.Hour=>"蓋在夜航卡上：和地球儀不一樣",
            Proof.Cert=>"蓋在寵物證上：不是這隻", Proof.Animal=>"蓋在寵物身上：和寵物證不一樣",
            Proof.Bag=>stage.scanning?"蓋在 X 光螢幕上：行李不對":"X 光機還沒啟動", Proof.Person=>"蓋在旅客身上：他不是本人", _=>"紅章要蓋在對不起來的地方"
        };
        var g=sim.guest;
        if(sim.Now.kind==Kind.Papers) return $"每疊證件只有一個破綻，找到就蓋紅章（{sim.round} / 3）";
        if(sim.shift==0 && sim.at==0)
        {
            if(globe.selected<0) return "拖曳地球儀，找到他說的地標，點一下";
            if(!sim.RouteRight) return "再轉一轉，找出他說的那個地標";
            if(hand.held!=0) return $"沒錯，是{Atlas.nations[globe.selected].name}！"+Thumbs.Say("拿起綠色印章（點它或按 1）","點一下綠色印章，拿起來");
            return Thumbs.Say("對準護照右頁的圓圈，按左鍵「啪」！","點護照右頁的圓圈，「啪」一聲蓋下去！");
        }
        if(lesson && sim.Now.tip!=null) return Thumbs.On?sim.Now.tip.Replace("手電筒跟著游標，照照證件也照照旅客","手指按在哪裡，手電筒就照哪裡"):sim.Now.tip;
        if(globe.hover>=0 && globe.hover!=globe.selected) return "點一下選擇這個目的地";
        if(g.via>=0) return "轉機要在地球儀上依序點兩個地方";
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
        // 鏡頭往地球儀靠的時候，對話框跟著移進畫面。
        stage.bubble.localPosition=V.Lerp(stage.bubble.localPosition,new V(sim.Now?.kind==Kind.Chase?-1.02f:-2.02f,3.10f,2.2f),1-Mathf.Exp(-6*dt));
        stage.bubble.localScale=V.Lerp(stage.bubble.localScale,V.one*(length>0?.86f:0),1-Mathf.Exp(-13*dt));
        if(guest) { guest.talking=length>0 && spoken<length; guest.Tick(dt); }
        foreach(var (_,t) in line) t.Tick(dt);
        foreach(var t in folk) t.Tick(dt);
        foreach(var t in row) t.Tick(dt);
        if(boss) boss.Tick(dt);
        if(suitcase && caseAge<.2f && caseAge+dt>=.2f) sound.Play("case_in",1,-.4f);
        caseAge+=dt;
        if(suitcase)
        {
            // 行李滑進機器後，螢幕開始掃描。
            float t=Mathf.Clamp01((caseAge-.25f)/1.1f);
            suitcase.localPosition=new(Mathf.Lerp(-.72f,-3.0f,t*t*(3-2*t)),.90f+.5f*Mathf.Max(0,1-caseAge*5),2.36f);
            suitcase.localScale=V.one*.62f;
            if(t>=1) { Destroy(suitcase.gameObject); suitcase=null; stage.Scan(sim.guest?.items); sound.Play("scan",1,-.5f); }
        }
        if(mode!=Mode.Won) stage.fog=Mathf.MoveTowards(stage.fog,sim.shift>=4?.85f:Mathf.Max(.08f,1-.23f*(sim.shift+(sim.Goals>0?sim.Done/(float)sim.Goals:0))),dt*.4f);
        stage.Tick(dt);
        stage.Cast(guest);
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
        if(Mouse.current!=null && (!Thumbs.On || Mouse.current.leftButton.isPressed) && mode is not (Mode.Won or Mode.Intro or Mode.Rest))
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
        var g=sim.guest; var slot=sim.Now;
        bool first=sim.shift==0 && sim.at==0, relay=slot!=null && slot.flaw==Flaw.None && g!=null && g.via>=0 && lesson;
        bool show=(first || relay) && mode==Mode.Inspect && papers.Open;
        V spot=V.zero;
        if(show)
        {
            int want=sim.RouteRight?-1:g.via>=0 && !(sim.route.Count==1 && sim.route[0]==g.via)?g.via:g.target;
            if(want>=0) { show=globe.Facing(want,view); spot=globe.Spot(want); }
            else if(!first) show=false;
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
            hearts[i].color=i<sim.lives?pink:new Color(.62f,.60f,.64f,.55f);
            hearts[i].rectTransform.localScale=V.Lerp(hearts[i].rectTransform.localScale,V.one*(i<sim.lives?1:.72f),k);
        }
        // 這一班有幾件事就幾個圓點。
        int goals=Mathf.Min(slots.Count,sim.Goals), done=sim.Done; dots.sizeDelta=new(Mathf.Max(60,goals*23+18),32); dots.anchoredPosition=new(190+corner+dots.sizeDelta.x/2,-24);
        for(int i=0;i<slots.Count;i++)
        {
            slots[i].gameObject.SetActive(i<goals); if(i>=goals) continue;
            bool past=i<done, now=i==done;
            slots[i].rectTransform.anchoredPosition=new((i-(goals-1)*.5f)*23,0);
            slots[i].color=past?new Color(.16f,.70f,.42f):now?Color.Lerp(gold,new Color(1,.55f,.2f),.5f+.5f*Mathf.Sin(Time.time*6)):new Color(.74f,.74f,.78f);
            slots[i].rectTransform.localScale=V.Lerp(slots[i].rectTransform.localScale,V.one*(past?1:now?1.12f:.7f),k);
        }
        cardAge+=real;
        if(card.gameObject.activeSelf)
        {
            float up=Mathf.Clamp01(cardAge*4)*Mathf.Clamp01((3.4f-cardAge)*4);
            card.rectTransform.localScale=V.one*(up*(1+.18f*Mathf.Sin(Mathf.Clamp01(cardAge*2.4f)*Mathf.PI)));
            if(cardAge>3.5f) card.gameObject.SetActive(false);
        }
        albumShow=Mathf.MoveTowards(albumShow,albumOn?1:0,real*3.4f); bool open=albumShow>.01f;
        if(album.gameObject.activeSelf!=open) album.gameObject.SetActive(open);
        if(open) album.rectTransform.localScale=V.one*(Mathf.SmoothStep(0,1,albumShow)*(1+.05f*Mathf.Sin(albumShow*Mathf.PI)));
        bool timing=sim.patienceMax>0 && mode is Mode.Inspect;
        if(patienceFrame.gameObject.activeSelf!=timing) patienceFrame.gameObject.SetActive(timing);
        if(!timing) return;
        float rest=Mathf.Clamp01(sim.patience/sim.patienceMax);
        patienceBar.rectTransform.sizeDelta=new(288*rest,16);
        patienceBar.color=rest>.5f?new Color(.20f,.74f,.50f):rest>.25f?gold:pink;
        patienceText.text=rest>.25f?"旅客的耐心":"快一點！";
    }
}
}
