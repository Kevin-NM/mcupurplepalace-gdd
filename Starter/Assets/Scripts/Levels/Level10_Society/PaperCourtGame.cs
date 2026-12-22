using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;
using C = MingChuan.Level10_Society.CourtStage;

namespace MingChuan.Level10_Society
{
/// 10 BB 社會科學大樓《紙片大法庭：異議阿里》。先在辯方席把三件證物轉一圈找出線索，
/// 再詰問兩位證人，在矛盾的證詞上出示證物大喊「異議！」，最後敲下巨槌讓天平歸位。
public sealed partial class PaperCourtGame : MonoBehaviour, ILevel
{
    enum Mode { Talk, Inspect, Cross, Busy, Lost, Gavel, Won }
    public event Action OnLevelCleared, OnLevelExited;
    Action<bool> done;
    CourtStage stage;
    CourtHud hud;
    CourtSounds sound;
    EvidenceViewer viewer;
    BearRig bear;
    readonly Dictionary<Who,PaperActor> cast=new();
    Mode mode;
    int trust=5, checkpoint=-1, wrongs, line, selected=-1;
    internal int objections, mistakes, presses, looks;
    float fogGoal=1, beamAge=9, freeze, slamPose, pointPose;
    bool ended, solved, settled;     // settled：法槌敲下去了，之後都是演出
    Testimony now;

    public void Begin(Action<bool> finish)
    {
        done=finish;
        transform.position=new V(7600,120,0);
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
        bear.transform.localPosition=C.BearAt; bear.transform.localRotation=Quaternion.Euler(0,90,0);
        Actor(Who.Judge,"Judge",3,C.JudgeAt,1.05f,.65f);
        Actor(Who.Eagle,"Eagle",3,C.EagleAt,1.05f,.85f);
        Actor(Who.Ali,"Ali",4,C.AliAt,1.15f,1.2f,false);
        Actor(Who.Goose,"Goose",4,C.Offstage,1.15f,1.3f);
        Actor(Who.Fox,"Fox",5,C.Offstage,1.15f,1.45f);
        cast[Who.Fox].armRest=28;
        sound=new GameObject("Sounds").AddComponent<CourtSounds>(); sound.transform.SetParent(transform,false); sound.Build();
        viewer=new GameObject("Evidence viewer").AddComponent<EvidenceViewer>(); viewer.transform.SetParent(transform,false); viewer.Build(stage,view);
        hud=new GameObject("Court HUD",typeof(RectTransform)).AddComponent<CourtHud>(); hud.transform.SetParent(transform,false); hud.Build();
        hud.controls.text="左鍵／空白鍵 繼續　A D 切換證詞　Q 追問　1 2 3 選證物　F 檢視　R 重來這一輪　Esc 暫停";
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        Cut(C.Wide);
        Restart(-1);
    }

    void Actor(Who who,string prefix,int faces,V at,float size,float voice,bool arm=true)
    {
        var a=new GameObject(prefix).AddComponent<PaperActor>();
        a.transform.SetParent(transform,false);
        a.Build(stage,who,prefix,faces,arm);
        a.size=size; a.voice=voice;
        a.Place(at);
        cast[who]=a;
    }

    PaperActor Of(Who w) => cast.TryGetValue(w,out var a)?a:null;

    // ---------------------------------------------------------------- restarting
    void Restart(int cp)
    {
        StopAllCoroutines();
        checkpoint=cp; trust=5; wrongs=0; selected=-1; solved=settled=false; freeze=0;
        viewer.Close();
        if(cp<0) for(int i=0;i<3;i++) viewer.found[i]=false;
        var goose=Of(Who.Goose); var fox=Of(Who.Fox);
        goose.gameObject.SetActive(cp<=0); goose.Place(cp==0?C.WitnessAt:C.Offstage); goose.Face(0);
        fox.gameObject.SetActive(cp>=1); fox.Place(C.WitnessAt); fox.Restore(); fox.Crack(cp>=2?1:0); fox.Face(0);
        foreach(var a in cast.Values) { a.talking=false; a.cheering=false; a.armGoal=0; }
        Of(Who.Ali).Face(0);
        fogGoal=stage.fog=cp<=0?1:cp==1?.72f:.5f;
        stage.glory=0; stage.party=0;
        stage.scale.SetParent(stage.transform,false); stage.scale.localPosition=C.Pedestal; stage.scale.localRotation=Quaternion.identity; stage.scale.localScale=V.one;
        stage.scale.gameObject.SetActive(false); stage.thief.gameObject.SetActive(false); stage.thief.localScale=V.one; thieving=false; stage.gavel.gameObject.SetActive(false); stage.puddle.gameObject.SetActive(true);
        bear.cheering=false; slamPose=pointPose=0;
        hud.HideStamp(); hud.hud.dark=false; hud.Fade(1); hud.Title(""); hud.Tip(""); hud.Mode(false,false,false); hud.ShowBox(false); hud.counter.text="";
        StartCoroutine(Run(cp));
    }

    IEnumerator Run(int from)
    {
        if(from<0)
        {
            yield return Opening();
            yield return Investigate();
            yield return Talk(CourtCase.summonGoose,2,()=>Of(Who.Goose).Walk(C.WitnessAt));
        }
        if(from<=0) { checkpoint=0; yield return Round(CourtCase.goose); yield return SwapWitness(); }
        if(from<=1) { checkpoint=1; yield return Round(CourtCase.alibi); Of(Who.Fox).Crack(1); fogGoal=.5f; }
        if(from<=2) { checkpoint=2; yield return Round(CourtCase.card); }
        yield return Finale();
    }

    IEnumerator Wait(float seconds) { for(float t=0;t<seconds;t+=Time.deltaTime) yield return null; }

    IEnumerator Talk(Say[] lines,int at=-1,Action before=null)
    {
        for(int i=0;i<lines.Length;i++)
        {
            if(i==at && before!=null) { before(); sound.Play("paper"); float end=Time.time+3; while(Time.time<end && !Of(Who.Goose).Arrived) yield return null; }
            yield return Line(lines[i]);
        }
        hud.ShowBox(false);
    }

    IEnumerator Opening()
    {
        mode=Mode.Busy;
        Cut(new Shot(new(0,4.2f,-11.5f),new(0,2.4f,4),46)); Ease(C.Wide,.5f);
        hud.hud.Shout("紙片大法庭",CourtHud.Gold,2.2f);
        sound.Play("gavel");
        yield return Wait(1.1f);
        hud.counter.text="BB 社會科學大樓　異議阿里";
        yield return Wait(1.3f);
        hud.counter.text="";
        Of(Who.Judge).armGoal=50; yield return Wait(.25f); Of(Who.Judge).armGoal=-15; sound.Play("gavel",.8f); yield return Wait(.2f); Of(Who.Judge).armGoal=0;
        yield return Talk(CourtCase.opening);
    }

    // ---------------------------------------------------------------- the evidence
    IEnumerator Investigate()
    {
        mode=Mode.Inspect;
        Cut(C.Desk);
        hud.Title("檢查證物");
        yield return null;
        while(true)
        {
            int count=0; foreach(var f in viewer.found) if(f) count++;
            hud.counter.text=$"找到的線索　{count} / 3";
            if(count==3 && viewer.open<0) break;
            hud.Mode(false,viewer.open>=0,false);
            if(viewer.open>=0) hud.Info(viewer.open,viewer.found[viewer.open]);
            Hint(viewer.open<0?(count==3?"":hoverItem>=0?$"「{CourtCase.items[hoverItem].name}」：點一下拿起來看":"點桌上的證物（或按 1、2、3）拿起來看")
                :viewer.found[viewer.open]?"線索找到了。右鍵或 Q 放回，再看下一件":"按住左鍵拖曳旋轉，點一下發光的地方調查");
            if(viewer.open<0)
            {
                int pick=input.key>=0?input.key:input.click && hoverItem>=0?hoverItem:-1;
                if(pick>=0) { viewer.Open(pick); sound.Play("paper"); looks++; }
            }
            else
            {
                if(input.back) { viewer.Close(); sound.Play("paper",.7f); }
                else if(input.key>=0 && input.key!=viewer.open) { viewer.Close(); yield return Wait(.3f); viewer.Open(input.key); sound.Play("paper"); }
                else if(input.tap)
                {
                    var r=viewer.Click(view.ScreenPointToRay(input.pointer));
                    if(r==EvidenceViewer.Pick.Clue && !viewer.found[viewer.open]) yield return Found(viewer.open);
                    else if(r==EvidenceViewer.Pick.Item) { sound.Play("tick"); Note(viewer.found[viewer.open]?"這件已經查過了。":"嗯……這一面沒什麼特別的。轉到別的角度看看。"); }
                }
            }
            yield return null;
        }
        hud.Tip(""); hud.Mode(false,false,false); hud.counter.text="";
        yield return Wait(.4f);
    }

    IEnumerator Found(int i)
    {
        viewer.found[i]=true;
        sound.Play("ding");
        PaintedStage.Burst(stage.glitter,stage.items[i].position,30);
        hud.hud.Shout("發現線索！",CourtHud.Gold,1.1f);
        hud.Info(i,true);
        mode=Mode.Talk;
        yield return Line(new Say(Who.Bear,0,CourtCase.items[i].found),false);
        hud.ShowBox(false);
        mode=Mode.Inspect;
    }

    // ---------------------------------------------------------------- cross-examination
    IEnumerator Round(Testimony t)
    {
        now=t; wrongs=0; solved=false; selected=-1; line=0;
        var who=Of(t.witness); who.Face(0);
        mode=Mode.Talk;
        hud.Title("～ "+t.title+" ～");
        sound.Play("pop");
        for(int i=0;i<t.lines.Length;i++) { line=i; yield return Line(new Say(t.witness,0,t.lines[i].text)); }
        yield return Line(new Say(Who.Judge,0,checkpoint==0?"辯方，請開始詰問。找出矛盾，就出示證物！":"辯方，請詰問。"));
        hud.Title("～ 詰問："+t.title.Replace("證詞：","")+" ～");
        line=0;
        while(!solved)
        {
            mode=Mode.Cross;
            hud.Mode(true,false,true);
            hud.ShowBox(true);
            Frame(t.witness);
            who.Face(0);
            hud.Speaker(NameOf(t.witness),ColorOf(t.witness));
            hud.body.text=t.lines[line].text; hud.body.color=CourtHud.Mint; hud.body.maxVisibleCharacters=99999;
            Hint(selected<0?"← → 切換證詞　Q 追問　選一件證物（1 2 3）":$"拿著「{CourtCase.items[selected].name}」：在矛盾的那句按空白鍵！");
            yield return null;
            if(input.slot>=0) { selected=selected==input.slot?-1:input.slot; sound.Play("tick",.8f); continue; }
            if(input.next) { line=(line+1)%t.lines.Length; sound.Play("tick",.6f); if(line==0) Note("證詞到此結束，回到第一句。"); continue; }
            if(input.prev) { line=(line+t.lines.Length-1)%t.lines.Length; sound.Play("tick",.6f); continue; }
            if(input.press) { yield return Press(t); continue; }
            if(input.look) { yield return Look(selected>=0?selected:0); continue; }
            if(input.obj)
            {
                if(selected<0) { Note("先選一件證物（點右邊或按 1、2、3），再按空白鍵。"); sound.Play("wrong",.5f); continue; }
                yield return Present(t);
            }
        }
        hud.Mode(false,false,false); hud.Title(""); hud.Tip(""); hud.ShowBox(false);
    }

    IEnumerator Press(Testimony t)
    {
        mode=Mode.Busy; presses++;
        hud.Mode(false,false,false);
        Frame(Who.Bear); pointPose=1;
        hud.Pop("LibHoldIt",.8f,250,.75f); sound.Play("press"); shake=.25f;
        yield return Wait(.75f);
        pointPose=0;
        foreach(var s in t.lines[line].press) yield return Line(s);
        Of(t.witness).Face(0);
    }

    IEnumerator Look(int i)
    {
        mode=Mode.Inspect; looks++;
        viewer.Open(i); sound.Play("paper");
        hud.Mode(false,true,false); hud.ShowBox(false);
        hud.Info(i,viewer.found[i]);
        hud.Tip("拖曳旋轉證物　右鍵、F 或 Q 放回");
        yield return null;
        while(!(input.back || input.look)) { if(input.key>=0 && input.key!=viewer.open) { viewer.Open(input.key); hud.Info(input.key,viewer.found[input.key]); selected=input.key; } yield return null; }
        viewer.Close(); sound.Play("paper",.7f);
        while(viewer.blend>0) yield return null;
    }

    IEnumerator Objection(string sprite)
    {
        hud.Mode(false,false,false);
        Frame(Who.Bear); Ease(C.Push,9);
        slamPose=1; sound.Play("slam"); shake=.5f;
        yield return Wait(.18f);
        hud.Pop(sprite,1.05f,230,.92f); hud.Focus(1.2f); sound.Play("objection"); hud.hud.Flash(new Color(1,1,1,.55f));
        pointPose=1; stage.Murmur(1); sound.Crowd("murmur",.7f);
        yield return Wait(1.05f);
    }

    IEnumerator Present(Testimony t)
    {
        mode=Mode.Busy; objections++;
        bool right=Array.IndexOf(t.weak,line)>=0 && selected==t.proof;
        yield return Objection("LibObjection");
        var witness=Of(t.witness);
        if(right)
        {
            bool first=true;
            foreach(var s in t.gotcha)
            {
                if(s.who==Who.Bear) { pointPose=1; if(first) { first=false; hud.Pop("LibGotcha",.75f,250,.68f); sound.Play("slam",.9f); hud.Focus(.8f); } }
                else pointPose=0;
                var a=Of(s.who);
                if(a && (s.who is Who.Goose or Who.Fox && s.face==2 || s.who==Who.Eagle && s.face==1)) Damage(a);
                if(s.who==Who.Fox && s.face==3) { a.Shake(1.5f); sound.Play("damage",1,.7f); shake=.6f; }
                if(s.who==Who.Judge && s.face==1) StartCoroutine(Bang(.7f));
                yield return Line(s);
            }
            pointPose=0;
            solved=true;
            yield break;
        }
        // 舉證錯誤：被檢察官嘲笑、扣一把法槌，阿里給一句提示。
        mistakes++;
        yield return Line(new Say(Who.Bear,0,$"請看這個——「{CourtCase.items[selected].name}」！"));
        pointPose=0;
        yield return Line(new Say(t.witness,0,"……？那又怎樣？"));
        yield return Line(CourtCase.scold[0]);
        StartCoroutine(Bang(1));
        yield return Wait(.2f);
        trust--; sound.Play("wrong"); hud.hud.Flash(new Color(.9f,.1f,.2f,.35f)); shake=.4f;
        bear.Hurt();
        yield return Line(CourtCase.scold[1]);
        if(trust<=0) { yield return Lose(); yield break; }
        string hint=wrongs++==0?(Array.IndexOf(t.weak,line)>=0?t.hintWhat:t.hintWhere):t.hintStrong;
        yield return Line(new Say(Who.Ali,1,hint));
        Of(Who.Ali).Face(0);
    }

    void Damage(PaperActor a)
    {
        a.Hit(); sound.Play("damage"); shake=Mathf.Max(shake,.55f); freeze=.06f;
        hud.hud.Flash(new Color(1,1,1,.45f)); stage.Murmur(1); sound.Crowd("murmur",.6f);
        PaintedStage.Burst(stage.stars,a.Center+V.up*.3f,6);
        if(a.who is Who.Goose or Who.Fox) PaintedStage.Burst(stage.smoke,a.Center,6);
    }

    IEnumerator Bang(float volume)
    {
        var j=Of(Who.Judge);
        j.armGoal=55; yield return Wait(.18f); j.armGoal=-18; sound.Play("gavel",volume); yield return Wait(.3f); j.armGoal=0;
    }

    IEnumerator Lose()
    {
        mode=Mode.Busy;
        yield return Line(CourtCase.guilty[0]);
        hud.ShowBox(false);
        Cut(C.Wide);
        StartCoroutine(Bang(1));
        yield return Wait(.25f);
        hud.Stamp("LibGuilty"); shake=.8f; sound.Play("boom",.8f); sound.Play("lose");
        bear.Hurt();
        yield return Wait(1.6f);
        yield return Line(CourtCase.guilty[1]);
        hud.ShowBox(false);
        mode=Mode.Lost;
        hud.Tip("信賴度用完了。按 R 從這一輪詰問重來");
        while(true) yield return null;
    }

    IEnumerator SwapWitness()
    {
        mode=Mode.Busy;
        fogGoal=.72f;
        var goose=Of(Who.Goose); var fox=Of(Who.Fox);
        Cut(C.Wide);
        goose.Walk(C.Offstage); sound.Play("paper");
        yield return Wait(1.2f);
        goose.gameObject.SetActive(false);
        fox.gameObject.SetActive(true); fox.Place(C.Offstage); fox.Walk(C.WitnessAt); sound.Play("paper");
        float end=Time.time+3; while(Time.time<end && !fox.Arrived) yield return null;
        fox.armGoal=25;
        yield return Talk(CourtCase.summonFox);
        fox.armGoal=0;
    }

    // ---------------------------------------------------------------- the verdict
    IEnumerator Finale()
    {
        mode=Mode.Busy;
        var fox=Of(Who.Fox);
        Frame(Who.Fox);
        fox.Face(3); fox.Shake(2);
        sound.Play("rise");
        yield return Wait(.5f); fox.Crack(2); sound.Play("tick"); shake=.3f;
        yield return Wait(.5f); fox.Crack(3); sound.Play("tick"); shake=.5f;
        yield return Wait(.5f);
        PaintedStage.Burst(stage.shards,fox.Veil,160); PaintedStage.Burst(stage.smoke,fox.Center,40);
        fox.Shatter(); sound.Play("shatter"); hud.hud.Flash(new Color(.9f,.6f,1,.7f)); shake=1; freeze=.1f;
        hud.hud.Shout("紫霧偽裝碎掉了！",new Color(.95f,.7f,1),1.6f);
        fogGoal=.3f; stage.Murmur(1); sound.Crowd("murmur",.8f);
        fox.Spin(); fox.Fall(true);
        yield return Wait(.6f);
        // 紫霧怪抱著天平從畫筒裡竄出來。
        var thief=stage.thief; thief.gameObject.SetActive(true);
        stage.scale.gameObject.SetActive(true); stage.scale.SetParent(thief,false);
        stage.scale.localPosition=new V(-.64f,.18f,-.05f); stage.scale.localRotation=Quaternion.Euler(0,0,12); stage.scale.localScale=V.one*.55f;
        Cut(C.Climax);
        V from=C.WitnessAt+new V(0,.6f,.3f), to=new V(0,2.55f,3.3f);
        sound.Play("laugh");
        for(float t=0;t<1;t+=Time.deltaTime/.9f) { thief.localPosition=V.Lerp(from,to,Mathf.SmoothStep(0,1,t)); thief.localScale=V.one*Mathf.Lerp(.3f,1,t); yield return null; }
        thieving=true;
        yield return Line(CourtCase.finale[0]);
        yield return Line(CourtCase.finale[1]);
        hud.ShowBox(false);
        // 巨大法槌：玩家親手敲下去。
        var g=stage.gavel; g.gameObject.SetActive(true); g.localScale=V.one*7;
        V hinge=to+new V(3.22f,1.55f,0);
        void Swing(float a) { g.localPosition=hinge; g.localRotation=Quaternion.Euler(0,0,a)*Quaternion.Euler(0,180,0)*Quaternion.Euler(90,0,0); }
        Cut(C.Climax);
        sound.Play("rise");
        for(float t=0;t<1;t+=Time.deltaTime/.7f) { Swing(Mathf.Lerp(-110,-42,Mathf.SmoothStep(0,1,t))); yield return null; }
        mode=Mode.Gavel;
        hud.Tip("按空白鍵或左鍵，敲下法槌！");
        hud.hud.Shout("敲下去！",CourtHud.Gold,1.4f);
        float wobble=0;
        while(!input.advance) { wobble+=Time.deltaTime; Swing(-42-5*Mathf.Sin(wobble*5)); yield return null; }
        mode=Mode.Busy; hud.Tip("");
        for(float t=0;t<1;t+=Time.deltaTime/.1f) { Swing(Mathf.Lerp(-52,3,t*t)); yield return null; }
        Swing(3);
        thieving=false; settled=true;
        sound.Play("boom"); sound.Play("gavel",1,.8f); shake=1.4f; freeze=.1f;
        hud.hud.Flash(new Color(1,.95f,.8f,.85f)); hud.hud.Shout("咚！！",CourtHud.Gold,1.2f);
        PaintedStage.Burst(stage.smoke,thief.position+V.up*.4f,70); PaintedStage.Burst(stage.stars,thief.position+V.up*.6f,50); PaintedStage.Burst(stage.ring,thief.position+V.up*.4f,1);
        thief.localScale=new V(1.4f,.18f,1.4f);
        stage.scale.SetParent(stage.transform,true);
        yield return Wait(.35f);
        thief.gameObject.SetActive(false);
        for(float t=0;t<1;t+=Time.deltaTime/.35f) { Swing(Mathf.Lerp(3,-120,t)); yield return null; }
        g.gameObject.SetActive(false);
        // 天平飛回台座。
        Cut(C.Niche);
        V a0=stage.scale.localPosition; var r0=stage.scale.localRotation; V s0=stage.scale.localScale;
        sound.Play("rise",.8f);
        for(float t=0;t<1;t+=Time.deltaTime/1.5f)
        {
            float k=Mathf.SmoothStep(0,1,t);
            stage.scale.localPosition=V.Lerp(a0,C.Pedestal,k)+V.up*Mathf.Sin(k*Mathf.PI)*2.2f;
            stage.scale.localRotation=Quaternion.Slerp(r0,Quaternion.identity,k)*Quaternion.Euler(0,720*(1-k),0);
            stage.scale.localScale=V.Lerp(s0,V.one,k);
            if(Time.deltaTime>0 && UnityEngine.Random.value<.6f) PaintedStage.Burst(stage.gold,stage.scale.position+V.up*.6f,2);
            yield return null;
        }
        stage.scale.localPosition=C.Pedestal; stage.scale.localRotation=Quaternion.identity; stage.scale.localScale=V.one;
        stage.puddle.gameObject.SetActive(false);
        beamAge=0; sound.Play("ding"); sound.Play("win",.6f);
        PaintedStage.Burst(stage.sparkle,stage.scale.position+V.up*.8f,60);
        fogGoal=0;
        for(float t=0;t<1.4f;t+=Time.deltaTime) { stage.glory=Mathf.Clamp01(t/1.2f); yield return null; }
        fox.Fall(false); fox.Face(4);
        yield return Line(CourtCase.verdict[0]);
        yield return Line(CourtCase.verdict[1]);
        hud.ShowBox(false);
        StartCoroutine(Bang(1));
        yield return Wait(.2f);
        mode=Mode.Won;
        hud.Stamp("LibInnocent"); shake=.6f; sound.Play("boom",.6f);
        stage.party=.01f; stage.Cheer(1); sound.Crowd("cheer",.9f);
        Of(Who.Ali).Face(2); Of(Who.Ali).cheering=true; Of(Who.Fox).cheering=true; Of(Who.Judge).Face(0);
        bear.cheering=true;
        Cut(C.Wide); Ease(new Shot(new(0,4.6f,-8.5f),new(0,2.4f,3.5f),48),.25f);
        hud.Tip("BB 社會科學大樓已淨化");
        yield return Wait(4.5f);
        hud.hud.dark=true; hud.Fade(0);
        yield return Wait(1.1f);
        Finish(true);
    }
    bool thieving;

    public void RetryLevel() { if(mode!=Mode.Won && !settled) Restart(checkpoint); }
    public void ExitLevel() => Finish(settled);

    void Finish(bool won)
    {
        if(ended) return;
        ended=true;
        if(won) OnLevelCleared?.Invoke(); else OnLevelExited?.Invoke();
        done?.Invoke(won);
    }
}
}
