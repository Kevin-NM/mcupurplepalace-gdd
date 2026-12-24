using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;
using C = MingChuan.Level10_Society.CourtStage;

namespace MingChuan.Level10_Society
{
/// 休庭時的調查：小熊在法庭裡走動，和人說話、看東西。也管窗簾後面的絞盤，和把碎角拼回門禁卡。
public sealed partial class PaperCourtGame
{
    readonly struct Place { internal readonly string name; internal readonly V mark, stand; internal Place(string n,V m,V s) { name=n; mark=m; stand=s; } }
    static readonly Dictionary<string,Place> places=new()
    {
        ["ali"]=new("阿里",new(-6.2f,2.05f,1.9f),new(-3.75f,0,1.7f)), ["goose"]=new("鵝學長",new(2.7f,2.25f,1.1f),new(2.55f,0,-.35f)), ["fox"]=new("狐小紅",new(1.35f,2.15f,.35f),new(1.25f,0,-1.05f)),
        ["judge"]=new("審判長",new(0,3.9f,7.3f),new(0,0,5.1f)), ["eagle"]=new("鷹川檢察官",new(6.15f,2.2f,.8f),new(3.75f,0,.8f)), ["pedestal"]=new("天平的台座",new(0,5.1f,11),new(2.9f,0,5.3f)),
        ["window"]=new("窗戶",new(-9.7f,3.4f,-1.5f),new(-8.5f,0,-1.5f)), ["curtain"]=new("窗簾",new(-9.6f,2.4f,5.55f),new(-8.3f,0,5.1f)), ["clock"]=new("時鐘",new(9.7f,5.6f,-1.5f),new(8.5f,0,-1.5f)), ["crowd"]=new("旁聽席",new(-3.2f,1.6f,-5.3f),new(-2.9f,0,-2.85f)),
    };
    static readonly V GooseBreak=new(2.7f,0,1.1f), FoxBreak=new(1.35f,0,.35f);
    bool walking; float bearRun, bearYaw; V goal; bool heading; string closeBy;      // 觸控的動作鍵要寫什麼

    /// 觸控的範圍大，兩個標記可能同時碰到，取離手指最近的。
    int Closest(List<V> marks) { int best=0; float near=1e9f; for(int i=0;i<marks.Count;i++) { if(marks[i].z<=0) continue; float d=((Vector2)marks[i]-input.pointer).sqrMagnitude; if(d<near) { near=d; best=i; } } return best; }
    IEnumerator Search(Search s)
    {
        mode=Mode.Busy; hud.ShowBox(false); music.Play("recess"); walking=true;
        var visits=new Dictionary<string,int>(); foreach(var p in s.spots) visits[p.id]=0;
        var goose=Of(Who.Goose); goose.gameObject.SetActive(true); goose.Place(GooseBreak); goose.Face(0);
        if(s.Find("fox")!=null) { var fox=Of(Who.Fox); fox.gameObject.SetActive(true); fox.Place(FoxBreak); fox.Face(CourtScript.Face(Who.Fox,"平")); }
        bear.transform.localPosition=new V(-3.7f,0,-.7f); bearYaw=90; hud.Title(s.title); hud.hud.Shout("休庭",CourtHud.Gold,1.3f); sound.Play("chapter",.7f); heading=false;
        Follow(true); yield return Wait(.9f);
        while(true)
        {
            mode=Mode.Walk; int have=0; foreach(var g in s.goal) if(file.items.Contains(g)) have++;
            bool ready=have==s.goal.Length;
            yield return null;
            if(overlay!=Overlay.None) { bearRun=0; continue; }
            Walk(); Follow(false);
            // 離得夠近的那一個
            int near=-1; float best=1.55f; var pos=bear.transform.localPosition;
            var marks=new List<V>(); var names=new List<string>(); var seen=new List<bool>();
            for(int i=0;i<s.spots.Count;i++)
            {
                var id=s.spots[i].id; var p=places[id]; float d=(p.stand-pos).magnitude; if(d<best) { best=d; near=i; }
                marks.Add(view.WorldToScreenPoint(transform.TransformPoint(p.mark))); names.Add(ready && id=="ali"?"阿里　回到辯方席":p.name); seen.Add(visits[id]>0 && !(ready && id=="ali"));
            }
            int over=-1; for(int i=0;i<marks.Count;i++) if(marks[i].z>0 && ((Vector2)marks[i]-input.pointer).magnitude<Thumbs.Pick(34,60)*Screen.height/720f && (!Thumbs.On || input.click)) over=i;
            if(Thumbs.On && over>=0) over=Closest(marks);
            closeBy=near<0?null:ready && s.spots[near].id=="ali"?"開庭":s.spots[near].id is "ali" or "goose" or "fox" or "judge" or "eagle" or "crowd"?"問話":"調查";
            hud.Markers(marks,names,seen,over>=0?over:near);
            Hint(ready?"線索都找到了，回辯方席找阿里就能開庭":$"線索　{have} / {s.goal.Length}　　走到發亮的地方看看");
            int go=-1; if(input.click && over>=0) go=over; else if((input.e || input.enter) && near>=0) go=near; if(go<0) continue;
            closeBy=null; hud.Markers(null,null,null,-1); hud.Tip("");
            var spot=s.spots[go];
            yield return Approach(places[spot.id]);
            if(ready && spot.id=="ali") { yield return Choose("要繼續開庭了嗎？",new List<string>{"開庭吧","再找一下"}); if(hud.picked==0) break; Follow(true); continue; }
            int v=visits[spot.id]; var lines=spot.visits[Mathf.Min(v,spot.visits.Count-1)]; visits[spot.id]=v+1;
            mode=Mode.Busy; ShotFor(spot.id); yield return Play(lines); hud.ShowBox(false); hud.GiftOff(); held=0; locked=null; Follow(true);
        }
        hud.Markers(null,null,null,-1); hud.Tip(""); hud.Title(""); Cut(C.Ali); walking=false; bear.gameObject.SetActive(true); Seat();
        yield return Play(s.done); hud.ShowBox(false);
        goose.Place(C.GooseSeat); if(s.Find("fox")!=null) Of(Who.Fox).Place(C.FoxSeat);
    }

    /// 看東西的時候，鏡頭先給那樣東西。
    void ShotFor(string id)
    {
        Shot? s=id switch { "pedestal"=>C.Niche, "window"=>new Shot(new(-6.6f,2.2f,-3.0f),new(-9.9f,3.3f,-1.5f),42), "clock"=>new Shot(new(6.2f,3.0f,-3.2f),new(9.7f,5.9f,-1.5f),40), "curtain"=>new Shot(new(-6.9f,2.0f,2.6f),new(-9.7f,1.9f,5.6f),42), _=>null };
        if(s==null) return; Cut(s.Value); locked=s;
    }

    IEnumerator Approach(Place p)
    {
        mode=Mode.Busy; goal=p.stand; heading=true; var from=bear.transform.localPosition; float stuck=0;
        for(float t=0;t<2.6f && heading;t+=Time.deltaTime) { var was=bear.transform.localPosition; Walk(true); Follow(false); if((bear.transform.localPosition-was).magnitude<Time.deltaTime*.6f) stuck+=Time.deltaTime; if(stuck>.25f) break; yield return null; }
        if(heading) bear.transform.localPosition=p.stand;      // 被家具卡住就直接走到位
        heading=false; bearRun=0; var d=p.mark-p.stand; d.y=0; bearYaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg; bear.transform.localRotation=Quaternion.Euler(0,bearYaw,0); consumed=Time.frameCount;
    }

    /// 走路與家具：證人台是圓的，兩張桌子、站台和法官席是方的，頂到就沿著邊滑過去。
    void Walk(bool auto=false)
    {
        var k=Keyboard.current; V way=V.zero; var pos=bear.transform.localPosition;
        if(auto) { way=goal-pos; way.y=0; if(way.magnitude<.08f) { heading=false; bear.transform.localPosition=goal; } }
        else if(Thumbs.On) way=new V(Thumbs.Walk.x,0,Thumbs.Walk.y);
        else if(k!=null) way=new V((k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0),0,(k.wKey.isPressed||k.upArrowKey.isPressed?1:0)-(k.sKey.isPressed||k.downArrowKey.isPressed?1:0));
        float dt=Mathf.Min(Time.deltaTime,.05f); bearRun=Mathf.MoveTowards(bearRun,way.sqrMagnitude>.001f?.85f:0,dt*6);
        if(way.sqrMagnitude>.001f)
        {
            float step=dt*4.3f; pos+=auto && way.magnitude<step?way:way.normalized*step;
            bearYaw=Mathf.LerpAngle(bearYaw,Mathf.Atan2(way.x,way.z)*Mathf.Rad2Deg,1-Mathf.Exp(-12*dt));
            stepAge-=dt; if(stepAge<=0) { stepAge=.29f; sound.Play("step",.8f); }
        }
        pos.x=Mathf.Clamp(pos.x,-8.9f,8.9f); pos.z=Mathf.Clamp(pos.z,-3.05f,5.45f);
        V c=C.WitnessAt; c.y=0; c.z=2.2f; var o=pos-c; o.y=0; if(o.magnitude<1.45f) pos=c+(o.sqrMagnitude<.001f?V.back:o.normalized)*1.45f;
        foreach(float s in new[]{-1f,1f}) Block(ref pos,s*5.85f,.8f,1.75f,2.25f);
        foreach(var a in new[]{Who.Goose,Who.Fox}) { var t=Of(a); if(!t.gameObject.activeSelf) continue; var q=pos-t.Spot; q.y=0; if(q.magnitude<.72f && q.sqrMagnitude>.0001f) pos=t.Spot+q.normalized*.72f; }
        pos.y=0; bear.transform.localPosition=pos; bear.transform.localRotation=Quaternion.Euler(0,bearYaw,0);
    }
    float stepAge;
    static void Block(ref V p,float x,float z,float hx,float hz)
    {
        float dx=p.x-x, dz=p.z-z; if(Mathf.Abs(dx)>=hx || Mathf.Abs(dz)>=hz) return;
        if(hx-Mathf.Abs(dx)<hz-Mathf.Abs(dz)) p.x=x+hx*Mathf.Sign(dx); else p.z=z+hz*Mathf.Sign(dz);
    }

    void Follow(bool cut)
    {
        bear.gameObject.SetActive(true);
        var p=bear.transform.localPosition; var e=p+new V(-p.x*.10f,3.35f,-4.9f); e.x=Mathf.Clamp(e.x,-8.6f,8.6f);
        var s=new Shot(e,p+new V(0,1.25f,1.6f),46); if(cut) { locked=null; Cut(s); } else { target=s; ease=7; }
    }

    // ---------------------------------------------------------------- 絞盤
    IEnumerator OpenWinch(bool open)
    {
        mode=Mode.Busy; hud.ShowBox(false);
        if(!open) { locked=null; ShowItems(); yield break; }
        sound.Play("curtain"); for(float t=0;t<1;t+=Time.deltaTime/.9f) { stage.drawn=t; yield return null; } stage.drawn=1;
        sound.Play("sting"); Cut(C.Winch); locked=C.Winch; stage.items["Corner"].gameObject.SetActive(true); yield return Wait(.7f);
    }

    /// 絞盤上有四個地方可以看，每一個都看過才算查完。
    IEnumerator PickParts(string[] parts)
    {
        var search=script.searches["r2"]; var at=new Dictionary<string,V>{ ["plate"]=new(-9.80f,1.21f,5.70f), ["rope"]=new(-9.70f,2.35f,5.68f), ["crank"]=new(-9.36f,1.47f,5.18f), ["gear"]=new(-9.62f,1.76f,5.44f) };
        var title=new Dictionary<string,string>{ ["plate"]="小鐵牌", ["rope"]="鋼索", ["crank"]="把手", ["gear"]="齒輪" }; var seen=new HashSet<string>(); int pick=0;
        while(seen.Count<parts.Length)
        {
            mode=Mode.Spots; hud.ShowBox(false); Hint("把絞盤上發亮的地方都看一遍"); yield return null; if(overlay!=Overlay.None) continue;
            var marks=new List<V>(); var names=new List<string>(); var old=new List<bool>(); foreach(var p in parts) { marks.Add(view.WorldToScreenPoint(transform.TransformPoint(at[p]))); names.Add(title[p]); old.Add(seen.Contains(p)); }
            // 觸控只能點：鋼索那一點在畫面上緣外面，拉回標題下方才點得到
            if(Thumbs.On) for(int i=0;i<marks.Count;i++) { var q=marks[i]; q.x=Mathf.Clamp(q.x,Screen.width*.08f,Screen.width*.92f); q.y=Mathf.Clamp(q.y,Screen.height*.14f,Screen.height*.86f); marks[i]=q; }
            int over=-1; for(int i=0;i<parts.Length;i++) if(((Vector2)marks[i]-input.pointer).magnitude<Thumbs.Pick(40,66)*Screen.height/720f) over=i;
            if(Thumbs.On) over=over<0 || !input.click?-1:Closest(marks); if(over>=0) pick=over;
            if(input.moved && over>=0) pick=over; if(input.left || input.up) pick=(pick+parts.Length-1)%parts.Length; if(input.right || input.down) pick=(pick+1)%parts.Length;
            hud.Markers(marks,names,old,pick);
            if(!(input.enter || input.e || input.click && over>=0)) continue;
            consumed=Time.frameCount; hud.Markers(null,null,null,-1); hud.Tip(""); seen.Add(parts[pick]); sound.Play(parts[pick]=="crank"?"crank":"tick");
            if(parts[pick]=="crank") StartCoroutine(Turn());
            yield return Play(search.parts[parts[pick]]); for(int i=0;i<parts.Length;i++) if(!seen.Contains(parts[i])) { pick=i; break; }
        }
        hud.ShowBox(false); hud.Tip("");
    }
    IEnumerator Turn() { for(float t=0;t<1;t+=Time.deltaTime/.7f) { stage.crank.localRotation=Quaternion.Euler(0,0,28*Mathf.Sin(t*Mathf.PI*2)*(1-t)); yield return null; } stage.crank.localRotation=Quaternion.identity; }

    // ---------------------------------------------------------------- 拼碎角
    IEnumerator Puzzle()
    {
        mode=Mode.Fit; hud.ShowBox(false); hud.Title("把碎角轉到對得上的方向"); viewer.Fit(); stage.sway=1; sound.Play("paper"); twist=0; float tick=0;
        while(true)
        {
            yield return null; var k=Keyboard.current;
            float turn=(k==null?0:(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0)-(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0))*95*Time.deltaTime-twist*.45f; twist=0;
            float was=viewer.angle; bool fits=viewer.Twist(turn); if((int)(was/15)!=(int)(viewer.angle/15) && Time.time>tick) { tick=Time.time+.07f; sound.Play("tick",.7f); }
            Hint(Thumbs.Say("按 A、D 或左右拖曳，轉動碎角","手指左右拖曳，轉動碎角")); if(fits) break;
        }
        viewer.Snap(); hud.Title(""); hud.Tip(""); sound.Play("snap"); mode=Mode.Busy;
        while(!viewer.Joined) yield return null;
        stage.CleanCard(true); shake=.4f; hud.hud.Flash(new Color(1,.95f,.8f,.6f)); sound.Play("reveal"); PaintedStage.Burst(stage.smoke,stage.items["Card"].position,14); PaintedStage.Burst(stage.glitter,stage.items["Corner"].position,40);
        for(float t=0;t<2.6f && !(t>.5f && Advance());t+=Time.deltaTime) yield return null;
        viewer.Close(); yield return Wait(.25f);
    }
}
}
