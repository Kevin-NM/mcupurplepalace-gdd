using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;
using C = MingChuan.Level10_Society.CourtStage;

namespace MingChuan.Level10_Society
{
/// 開場、鷹川站上證人台、玩家抬頭指出吊燈、鷹川崩潰、三槌敲醒紫霧、天平歸位與宣判。
public sealed partial class PaperCourtGame
{
    IEnumerator Scene(string name)
    {
        switch(name)
        {
            case "opening": yield return Opening(); break;
            case "winch": yield return OpenWinch(true); break;
            case "unwinch": yield return OpenWinch(false); break;
            case "swap": yield return Swap(); break;
            case "reveal": yield return Reveal(); break;
            case "collapse": yield return Collapse(); break;
            case "gavel": yield return Slam(); break;
            case "restore": yield return Settle(); break;
            case "verdict": yield return Acquit(); break;
            case "gather": Of(Who.Goose).Place(new V(3.0f,0,1.0f)); Of(Who.Fox).Place(new V(-1.9f,0,.8f)); break;
            case "finale": yield return Curtain(); break;
        }
    }

    /// 第一個鏡頭從吊燈開始：歪歪的，還滴了一滴紫色的水。然後才往下看到整間法庭。
    IEnumerator Opening()
    {
        mode=Mode.Busy; Cut(C.First); hud.hud.Shout("紙片大法庭",CourtHud.Gold,3.0f); hud.hud.shoutHeight=-190; stage.DripNow(); sound.Play("creak");
        for(float t=0;t<2.7f && !(t>.5f && Advance());t+=Time.deltaTime) yield return null;
        Ease(C.Wide,1.5f); for(float t=0;t<2.0f && !(t>.4f && Advance());t+=Time.deltaTime) yield return null;
        hud.hud.shoutHeight=215;
    }

    /// 鷹川從檢方席走到證人台。
    IEnumerator Swap()
    {
        mode=Mode.Busy; hud.ShowBox(false); Cut(C.Wide); var a=Of(Who.Eagle); a.Face(0);
        sound.Play("steps"); a.Place(new V(3.8f,0,-1.6f)); a.Walk(EagleStand); for(float t=0;t<2 && !a.Arrived;t+=Time.deltaTime) { if(t>.25f && Advance()) a.Place(EagleStand); yield return null; }
        Cut(C.WitnessNear); sound.Play("flap",.7f); a.wings=true; yield return Wait(.7f); a.wings=false; yield return Wait(.25f);
    }

    // ---------------------------------------------------------------- 指出來
    bool found; float aimYaw, aimPitch;
    static readonly V EyeAt=new(-3.5f,1.9f,-.6f);
    static readonly (string id,V at,float size)[] targets=
    {
        ("truth",new(0,6.5f,6),1.25f), ("lamp",new(0,7.1f,-.5f),1.1f), ("lamp",new(0,7.1f,-7),1.1f), ("pedestal",new(0,4.9f,11),1.4f), ("curtain",new(-9.7f,1.9f,5.6f),1.5f), ("judge",new(0,3.1f,7.6f),.95f),
        ("eagle",new(0,1.4f,2.5f),.95f), ("clock",new(9.8f,6.6f,-1.5f),.9f), ("desk",new(5.2f,.9f,.8f),1.7f), ("crowd",new(0,1.0f,-6.6f),3.4f),
    };
    string Pointing()
    {
        var f=view.transform.forward; string best="wall"; float top=1;
        foreach(var (id,at,size) in targets) { var d=transform.TransformPoint(at)-view.transform.position; float r=V.Angle(f,d)*Mathf.Deg2Rad*d.magnitude/size/Thumbs.Pick(1,1.35f); if(r<top) { top=r; best=id; } }
        return best;
    }

    IEnumerator AimAt(Cross c)
    {
        found=false; mode=Mode.Aim; hud.Cross(false); hud.ShowBox(false); hud.Trust(true); music.Hush(.7f); sound.Play("whoosh"); bear.gameObject.SetActive(false);
        aimYaw=42; aimPitch=2; Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false; yield return null;
        string pick=null;
        while(true)
        {
            var k=Keyboard.current; var m=Mouse.current; float dt=Time.deltaTime; var d=m!=null && !LevelPause.Frozen?m.delta.ReadValue():Vector2.zero;
            float kx=k==null?0:(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0), ky=k==null?0:(k.wKey.isPressed||k.upArrowKey.isPressed?1:0)-(k.sKey.isPressed||k.downArrowKey.isPressed?1:0);
            aimYaw+=d.x*.09f+kx*70*dt; aimPitch=Mathf.Clamp(aimPitch+d.y*.09f+ky*55*dt,-30,72);
            var way=Quaternion.Euler(-aimPitch,aimYaw,0)*V.forward; target=new Shot(EyeAt,EyeAt+way*6,50); ease=18; string at=Pointing(); hud.Aim(true,at!="wall");
            Hint(Thumbs.Say("你看到哪裡不對勁？對準它，按空白鍵或左鍵","你看到哪裡不對勁？滑動轉過去對準它，按「就是它」")); yield return null;
            if(input.back || input.q) break;
            if(input.go) { pick=Pointing(); break; }
        }
        Cursor.lockState=CursorLockMode.None; Cursor.visible=true; hud.Aim(false,false); hud.Tip(""); bear.gameObject.SetActive(true); music.Hush(1); consumed=Time.frameCount;
        if(pick==null) { sound.Play("tick"); yield break; }
        mode=Mode.Busy; Cut(C.Push); pointPose=1; hud.Pop("LibGotcha",.8f,250,.75f); sound.Play("gotcha"); hud.Focus(.9f); shake=.35f; yield return Wait(.75f);
        if(pick=="truth") { found=true; yield break; }
        foreach(var l in c.looks) if(l.target==pick)
        {
            yield return Play(l.body); pointPose=0; if(l.mark=='-') { mistakes++; yield return Penalty(); }
            yield break;
        }
    }

    /// 全場抬頭。鏡頭一路往上，停在歪掉的吊燈。
    IEnumerator Reveal()
    {
        mode=Mode.Busy; hud.ShowBox(false); Cut(C.Front); foreach(var a in cast.Values) a.Shake(.2f); yield return Wait(.35f);
        Ease(C.Lamp,1.7f); sound.Play("creak"); stage.DripNow(); for(float t=0;t<1.9f;t+=Time.deltaTime) { stage.sway=1+t; yield return null; }
        Ease(C.LampNear,2.4f); sound.Play("reveal"); hud.hud.Flash(new Color(1,.9f,.6f,.6f)); hud.Focus(1); shake=.4f; PaintedStage.Burst(stage.glitter,stage.LampSpot,60); PaintedStage.Burst(stage.sparkle,stage.LampSpot,30); stage.Murmur(1); sound.Play("murmur"); yield return Wait(1.3f);
    }

    /// 鷹川崩潰：羽毛亂飛、整張紙打轉，紫霧從領巾裡鑽出來，爬上吊鍊。
    IEnumerator Collapse()
    {
        mode=Mode.Busy; hud.ShowBox(false); var a=Of(Who.Eagle); locked=null; Cut(C.WitnessNear); a.Face(CourtScript.Face(Who.Eagle,"崩")); a.haunted=1; a.tremble=2; a.wings=true; music.Play("stop"); sound.Play("rattle"); sound.Play("flap");
        for(float t=0;t<1.3f;t+=Time.deltaTime) { if(Random.value<Time.deltaTime*14) PaintedStage.Burst(stage.feathers,a.Center,3); shake=.25f+.3f*t; yield return null; }
        a.Spin(5); sound.Play("whoosh"); yield return Wait(.9f);
        a.wings=false; a.tremble=0; a.haunted=0; a.Fall(true); sound.Play("collapse"); hud.hud.Flash(new Color(.8f,.5f,1,.8f)); shake=1.1f; freeze=.08f; PaintedStage.Burst(stage.feathers,a.Center,70); PaintedStage.Burst(stage.smoke,a.Center,60); PaintedStage.Burst(stage.shards,a.Center,80); stage.Murmur(1); yield return Wait(.7f);
        var fog=stage.thief; fog.gameObject.SetActive(true); fog.localScale=V.one*.3f; V from=C.WitnessAt+new V(0,.7f,.1f), to=C.LampAt+new V(0,-2.0f,-.75f); Cut(C.WitnessWide); Ease(C.Climax,2.2f); sound.Play("laugh");
        for(float t=0;t<1;t+=Time.deltaTime/1.5f) { float k=Mathf.SmoothStep(0,1,t); fog.localPosition=V.Lerp(from,to,k)+new V(Mathf.Sin(t*9)*.7f*(1-t),0,0); fog.localScale=V.one*Mathf.Lerp(.3f,1.25f,k); fogGoal=1; if(Random.value<Time.deltaTime*30) PaintedStage.Burst(stage.smoke,fog.position,2); yield return null; }
        fogAt=to; clinging=true; StartCoroutine(Cling()); music.Play("chase"); yield return Wait(.3f);
    }
    bool clinging; V fogAt; float fogHit;
    IEnumerator Cling()
    {
        while(clinging) { fogHit=Mathf.MoveTowards(fogHit,0,Time.deltaTime*2); stage.thief.localPosition=fogAt+new V(Mathf.Sin(Time.time*2.1f)*.12f+Mathf.Sin(Time.time*70)*.09f*fogHit,.10f*Mathf.Sin(Time.time*3),0); stage.thief.localRotation=Quaternion.Euler(0,0,5*Mathf.Sin(Time.time*1.7f)); yield return null; }
    }

    /// 三槌，每一槌替一個人說話。玩家自己敲。
    IEnumerator Slam()
    {
        string[] cry={"第一槌，給睡過頭的阿里！","第二槌，給拚命跑上山的小紅！","第三槌，給每一個說實話的人！"}, back={"好痛！這是我的燈！我的！","不公平……有什麼不好……"};
        mode=Mode.Busy; hud.ShowBox(false); Cut(C.Climax); locked=C.Climax; music.Play("chase"); var g=stage.gavel; g.gameObject.SetActive(true); g.localScale=V.one*7;
        for(int hit=0;hit<3;hit++)
        {
            float side=hit%2==0?1:-1; V hinge=fogAt+new V(3.22f*side,1.5f,-.3f);
            void Swing(float a) { g.localPosition=hinge; g.localRotation=Quaternion.Euler(0,0,a*side)*Quaternion.Euler(0,side>0?180:0,0)*Quaternion.Euler(90*side,0,0); }
            sound.Play("rise"); for(float t=0;t<1;t+=Time.deltaTime/.55f) { Swing(Mathf.Lerp(-110,-42,Mathf.SmoothStep(0,1,t))); yield return null; }
            mode=Mode.Gavel; hud.Cry(cry[hit]); Hint(Thumbs.Say("按空白鍵或左鍵，敲下法槌！","點一下，敲下法槌！")); float wobble=0;
            while(true) { wobble+=Time.deltaTime; Swing(-42-5*Mathf.Sin(wobble*5)); if(wobble>.35f && input.go) break; yield return null; }
            mode=Mode.Busy; hud.Tip(""); hud.Cry("");
            for(float t=0;t<1;t+=Time.deltaTime/.1f) { Swing(Mathf.Lerp(-52,3,t*t)); yield return null; }
            Swing(3); fogHit=1; bool last=hit==2; if(last) { settled=true; clinging=false; Trusted(3); CourtProgress.Save(3); }
            sound.Play("boom",1,0,1-.06f*hit); sound.Play("gavel"); shake=last?1.5f:.9f; freeze=last?.12f:.07f; hud.hud.Flash(new Color(1,.95f,.8f,last?.95f:.6f)); hud.hud.shoutHeight=-60; hud.hud.Shout(last?"咚！！！":hit==0?"咚！":"咚！！",CourtHud.Gold,1);
            PaintedStage.Burst(stage.smoke,stage.thief.position+V.up*.4f,30+hit*25); PaintedStage.Burst(stage.stars,stage.thief.position+V.up*.6f,20+hit*15); PaintedStage.Burst(stage.ring,stage.thief.position+V.up*.4f,1);
            stage.thief.localScale=V.one*(1.25f-.28f*hit); stage.costume[Mathf.Min(hit,1)].gameObject.SetActive(false); stage.sway=2.4f; yield return Wait(.45f);
            if(last) break;
            for(float t=0;t<1;t+=Time.deltaTime/.3f) { Swing(Mathf.Lerp(3,-110,t)); yield return null; }
            yield return Line(new Node{who=Who.Fog,text=back[hit]},true); hud.ShowBox(false); Cut(C.Climax);
        }
        // 紫霧被敲散，鋼索鬆開，吊燈慢慢降下來
        stage.thief.localScale=new V(1.7f,.2f,1.7f); sound.Play("laugh",.6f,0,1.5f); yield return Wait(.2f); stage.thief.gameObject.SetActive(false); foreach(var c in stage.costume) c.gameObject.SetActive(false);
        PaintedStage.Burst(stage.shards,stage.LampSpot,150); sound.Play("shatter"); fogGoal=0; stage.leak=0; stage.stain.gameObject.SetActive(false); stage.puddle.gameObject.SetActive(false); music.Play("truth");
        for(float t=0;t<1;t+=Time.deltaTime/.35f) { g.localPosition+=V.up*Time.deltaTime*9; yield return null; } g.gameObject.SetActive(false);
    }

    /// 吊燈降到眼前，天平自己飛回台座，左右晃一晃就平衡了。
    IEnumerator Settle()
    {
        hud.hud.shoutHeight=215;
        mode=Mode.Busy; hud.ShowBox(false); locked=null; Ease(C.Front,1.6f); sound.Play("chain"); stage.sway=.6f;
        for(float t=0;t<1;t+=Time.deltaTime/2.2f) { stage.lowered=Mathf.SmoothStep(0,1,t)*2.3f; stage.crank.localRotation=Quaternion.Euler(0,0,-900*t); yield return null; }
        yield return Wait(.25f);
        var s=stage.scale; s.SetParent(stage.transform,true); V a0=s.localPosition; var r0=s.localRotation; stage.beamTilt=11; Ease(C.Niche,2.4f); sound.Play("rise");
        for(float t=0;t<1;t+=Time.deltaTime/1.7f)
        {
            float k=Mathf.SmoothStep(0,1,t); s.localPosition=V.Lerp(a0,C.Pedestal,k)+V.up*Mathf.Sin(k*Mathf.PI)*1.5f+V.right*Mathf.Sin(k*Mathf.PI)*1.2f; s.localRotation=Quaternion.Slerp(r0,Quaternion.identity,k)*Quaternion.Euler(0,360*(1-k),0);
            stage.lowered=2.3f*(1-k); stage.sway=.6f*(1-k); if(Time.deltaTime>0 && Random.value<.6f) PaintedStage.Burst(stage.gold,s.position+V.up*.6f,2); yield return null;
        }
        s.localPosition=C.Pedestal; s.localRotation=Quaternion.identity; stage.lowered=0; stage.sway=0; beamAge=0; sound.Play("balance"); PaintedStage.Burst(stage.sparkle,s.position+V.up*.8f,60);
        for(float t=0;t<1.7f;t+=Time.deltaTime) { stage.glory=Mathf.Clamp01(t/1.2f); yield return null; }
        var a=Of(Who.Eagle); a.Fall(false); a.Face(CourtScript.Face(Who.Eagle,"累")); a.haunted=0; Cut(C.Witness); yield return Wait(.6f);
    }

    IEnumerator Acquit()
    {
        mode=Mode.Busy; hud.ShowBox(false); music.Hush(.3f); Cut(C.JudgeNear); yield return Wait(.3f); yield return Bang(1); Cut(C.Wide);
        hud.Stamp("LibInnocent"); shake=.6f; sound.Play("stamp"); sound.Play("cheer"); stage.party=.01f; stage.Cheer(1); music.Hush(1);
        Of(Who.Ali).Face(2); foreach(var w in new[]{Who.Ali,Who.Fox,Who.Goose}) Of(w).cheering=true; bear.cheering=true;
        for(float t=0;t<4.2f && !(t>1.4f && Advance());t+=Time.deltaTime) yield return null;
        hud.HideStamp(); foreach(var a in cast.Values) a.cheering=false; bear.cheering=false;
    }

    IEnumerator Curtain()
    {
        mode=Mode.Won; hud.ShowBox(false); bear.Hurt(); sound.Play("solved"); Cut(C.Push); yield return Wait(1.2f);
        Cut(C.Wide); Ease(new Shot(new(0,4.6f,-8.5f),new(0,2.6f,4.5f),48),.25f); foreach(var w in new[]{Who.Ali,Who.Fox,Who.Goose}) Of(w).cheering=true; bear.cheering=true; stage.Cheer(1); sound.Play("cheer",.8f);
        hud.hud.Shout("BB 社會科學大樓　淨化！",CourtHud.Gold,3.4f); hud.hud.shoutHeight=215;
        for(float t=0;t<4.0f && !(t>1.2f && Advance());t+=Time.deltaTime) yield return null;
        music.Play("stop"); hud.hud.dark=true; hud.Fade(0); yield return Wait(1.1f);
        Finish(true);
    }
}
}
