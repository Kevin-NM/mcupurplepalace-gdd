using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;
using Random = UnityEngine.Random;

namespace MingChuan.Level01_Info
{
/// 01 資訊大樓《語法改寫室》。紫霧把大樓的說明稿改亂了，小熊在稿紙上推字塊，把句子改對。
/// 「主詞＋是＋屬性」排成一直線就成立，橫的直的都算；六頁題目，一頁教一件事，最後一頁連「我」是誰都換掉。
/// Z 可以一直退，R 整頁重來（也能用 Z 退回去），沒有時間限制，也不會失敗。
public sealed partial class GrammarGame : MonoBehaviour, ILevel, IKeepsake, IThumbs
{
    internal enum Mode { Intro, Play, Clear, Outro }
    const float Walk=.150f, Shove=.185f, Rewind=.070f;
    [Kept] static int reached;                              // 這次開遊戲以來做到第幾頁；中途離開再進來會接著做
    [Kept] static int alone, shortest, asking;              // 哪幾頁沒看提示、哪幾頁走最少步、哪幾頁問過，一個位元一頁
    [Kept] static byte[] sheet; [Kept] static byte[][] sheetPast; [Kept] static int sheetSteps;      // 存檔時這一頁推到什麼樣子、之前的每一步
    Action<bool> done;
    internal WordRoom room; internal WordHud hud; internal SoundBoard sound; PalaceMusic music;
    internal WordRules rules; internal Mode mode; internal int number; internal bool finished;
    internal readonly List<WordActor> actors=new(); readonly Stack<byte[]> history=new(); byte[] first; internal Transform page;
    List<Sentence> before=new();
    float busy, sayClock, undoWait, idle, age; int queued=-1, holding=-1; bool shoved, wasLost, fair;     // fair：步數是從頭算的，沒有退回重來之前
    string said="";
    // 提示
    sealed class Clue { internal int way=-1, back; internal bool lost; }
    Task<Clue> thinking; int asked;
    // 測試讀取用
    internal int steps, undos, resets, blocked, made, broken, cleared, hints; internal int Depth => history.Count; internal bool Ready => mode==Mode.Play && busy<=0 && queued<0;

    public void Begin(Action<bool> finish)
    {
        done=finish; transform.position=new V(-1200,150,-1800);
        room=gameObject.AddComponent<WordRoom>(); room.Build();
        sound=SoundBoard.Open(transform,"Info");
        hud=new GameObject("Grammar HUD",typeof(RectTransform)).AddComponent<WordHud>(); hud.transform.SetParent(transform,false);
        hud.Build(Thumbs.Say("WASD／方向鍵 走路推字　Z 退一步　R 整頁重來　H 提示　Esc 暫停",""));
        music=FindFirstObjectByType<PalaceMusic>(); Cursor.lockState=CursorLockMode.None; Cursor.visible=false;
        if(reached>=WordPuzzles.All.Length) reached=0; if(reached==0) alone=shortest=asking=0; if(Free.On) reached=Free.Num("from",0);
        if(Drill.On) { room.SkipFog(0); room.Face(0,true); Wide(1); room.Cut(); StartCoroutine(Open(0)); return; }
        room.SkipFog(reached); room.Face(Mood(reached),true); StartCoroutine(Intro());
    }

    // ---------------------------------------------------------------- 流程
    static IEnumerator Wait(float s) { for(float t=0;t<s;t+=Time.deltaTime) yield return null; }
    static int Mood(int pages) => pages<2?0:pages<4?1:pages<6?2:3;
    void Wide(float speed) => room.Frame(new V(0,4.0f,6.6f),21,8,0,40,speed);
    /// 觸控時左右下角有鍵、左上有頁卡，鏡頭退後一點，整張紙留在中間；螢幕越寬越不用退。
    static float Back => Thumbs.On?Mathf.Lerp(1.24f,1.10f,Mathf.InverseLerp(1.77f,2.2f,(float)Screen.width/Mathf.Max(1,Screen.height))):1;
    void Desk(float speed) => room.Frame(new V(0,.1f,(Thumbs.On?.10f:-.20f)+(Drill.On?.95f:0)),(13.1f+.5f*Mathf.Max(0,rules.h-5))*Back,65,0,32,speed);

    IEnumerator Intro()
    {
        mode=Mode.Intro; hud.Play(false); room.bear.transform.localPosition=new V(-3.9f,.06f,.6f); room.bear.transform.localRotation=Quaternion.Euler(0,20,0);
        Wide(1); room.pitchGoal=6; room.turnGoal=-9; room.Cut(); room.turnGoal=4; room.pitchGoal=11; room.follow=.5f;
        hud.Title("S 資訊大樓",reached==0?"語法改寫室：把句子推一推，道理就不一樣了":$"語法改寫室：接著做第 {reached+1} 頁",WordHud.Teal,3.2f);
        for(float t=0;t<3.0f;t+=Time.deltaTime) { room.bear.Pose(0,true,0,Time.deltaTime); if(t>1.0f && t<1.02f) room.friendHop=1; if(t>.9f && Skip()) break; yield return null; }
        yield return Open(reached);
    }
    static bool Skip() { var k=Keyboard.current; return k!=null && !LevelPause.Frozen && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame); }

    internal void Clear()
    {
        room.Unlink(); room.bear.transform.SetParent(room.transform,false); actors.Clear(); if(page) Destroy(page.gameObject); page=null;
    }

    IEnumerator Open(int n)
    {
        mode=Mode.Intro; number=n; reached=n; var z=Drill.On?WordPuzzles.Try:WordPuzzles.All[n]; Clear(); rules=z.Open(); first=(byte[])rules.at.Clone(); history.Clear(); before=new(); steps=0; fair=true; asked=Free.Num("guide",0)>0?99:0; thinking=null; idle=0; queued=-1; wasLost=false;
        if(sheet!=null && sheet.Length==rules.at.Length && !Drill.On) { rules.Restore(sheet); steps=sheetSteps; if(sheetPast!=null) foreach(var p in sheetPast) history.Push(p); } sheet=null; sheetPast=null; sheetSteps=0;
        page=room.Sheet(rules.w,rules.h); Desk(3.4f); sound.Play("page",1,.3f); if(!Drill.On) hud.Title($"第 {n+1} 頁　{z.title}",z.lesson,WordHud.Teal,2.2f);
        room.bear.transform.localPosition=new V(0,-3,0);
        // 機櫃是稿紙的牆，跟著紙一起滑進來
        for(int c=0;c<rules.wall.Length;c++) if(rules.wall[c]) { var r=room.Copy("Rack_"+(c*7+n)%3,page); r.localPosition=WordRoom.At(c,rules.w,rules.h); }
        for(int i=0;i<rules.pieces.Length;i++)
        {
            var a=new GameObject(rules.pieces[i].kind.ToString()).AddComponent<WordActor>(); a.Build(room,i,rules.pieces[i],page); a.Place(WordRoom.At(rules.at[i],rules.w,rules.h)); a.Light(false); if(!a.piece.Word) a.Become(rules.Of(i),true); a.Fall(99); actors.Add(a);
        }
        for(float t=0;t<1;t+=Time.deltaTime/.50f) { float e=1-(1-t)*(1-t)*(1-t); page.localPosition=new V(17*(1-e),.5f*(1-e),1.2f*(1-e)); page.localRotation=Quaternion.Euler(0,14*(1-e),0); yield return null; }
        page.localPosition=V.zero; page.localRotation=Quaternion.identity; sound.Play("page_land",.8f); room.kick=.12f;
        // 釘住的字本來就印在紙上；其他字塊由左到右落下
        var order=new List<WordActor>(actors); order.Sort((a,b)=>Order(a).CompareTo(Order(b))); float at=.05f; foreach(var a in order) { a.Fall(at); at+=a.piece.pinned?.030f:.060f; }
        var heard=new HashSet<WordActor>(); for(float t=0;t<at+.30f;t+=Time.deltaTime) { foreach(var a in actors) if(a.landed && heard.Add(a)) sound.Play(a.piece.Word?"tile_land":a.piece.kind==Kind.Bear?"step":"thing_land",a.piece.pinned?.45f:.75f,Pan(a)); yield return null; }
        Refresh(false,true); yield return Wait(.25f);
        hud.Play(!Drill.On); mode=Mode.Play; Status();
    }
    static float Order(WordActor a) => (a.piece.pinned?0:a.piece.Word?100:200)+a.Home.x-a.Home.z*.1f;
    float Pan(WordActor a) => Mathf.Clamp(a.Home.x*.14f,-.6f,.6f);

    // ---------------------------------------------------------------- 走一步、退一步、重來
    /// 0 上、1 右、2 下、3 左。
    internal void Step(int way)
    {
        if(mode!=Mode.Play || busy>0) return; idle=0; room.arrowTime=Mathf.Min(room.arrowTime,.01f);
        if(!rules.Alive) { sound.Play("deny",.7f); hud.Lost(true); busy=.18f; return; }
        var was=(byte[])rules.at.Clone();
        if(!rules.Step(way))
        {
            blocked++; busy=Walk; foreach(var a in actors) if(!a.piece.Word && (a.power&Power.Me)!=0) { a.Bump(way); PaintedStage.Burst(room.dust,a.transform.position+new V(WordRules.Ways[way].x*.4f,.3f,-WordRules.Ways[way].y*.4f),2); }
            sound.Play("bump",.8f); return;
        }
        history.Push(was); steps++; shoved=false; int words=0, things=0; foreach(var s in rules.shifts) if(s.shoved) { shoved=true; if(rules.pieces[s.piece].Word) words++; else things++; }
        float time=shoved?Shove+.018f*Mathf.Min(4,words+things-1):Walk; busy=time; float pan=0;
        foreach(var s in rules.shifts) { var a=actors[s.piece]; a.Go(WordRoom.At(s.to,rules.w,rules.h),way,time,s.shoved?0:shoved?.05f:.17f,shoved); if(!s.shoved) pan=Pan(a); }
        if(words>0) pushes++; if(words>0) sound.Play("push",.85f+.10f*Mathf.Min(3,words-1),pan,1-.05f*Mathf.Min(3,words-1)); if(things>0) sound.Play("push_thing",.9f,pan); if(!shoved) sound.Play("step",.6f,pan);
    }

    internal void Undo()
    {
        if(mode!=Mode.Play || history.Count==0) { if(mode==Mode.Play) { sound.Play("deny",.4f); busy=.12f; } return; }
        idle=0; undos++; fair&=steps>0; busy=Rewind; var at=history.Pop(); rules.Restore(at); steps=Mathf.Max(0,steps-1);
        for(int i=0;i<actors.Count;i++) { var home=WordRoom.At(at[i],rules.w,rules.h); if((actors[i].Home-home).sqrMagnitude>.01f) actors[i].Go(home,-1,Rewind,0,false); }
        sound.Play("undo",.8f,0,1+.012f*Mathf.Min(10,history.Count%11)); room.arrowTime=Mathf.Min(room.arrowTime,.01f); Refresh(true,false); Status();
    }

    internal void Restart()
    {
        if(mode!=Mode.Play) return; idle=0; bool same=true; for(int i=0;i<first.Length;i++) same&=first[i]==rules.at[i];
        if(same) { sound.Play("deny",.4f); busy=.12f; return; }
        resets++; history.Push((byte[])rules.at.Clone()); rules.Restore(first); steps=0; fair=true; busy=.26f;
        for(int i=0;i<actors.Count;i++) actors[i].Go(WordRoom.At(first[i],rules.w,rules.h),-1,.24f,.35f,false);
        sound.Play("restart"); Refresh(true,false); Status(); Tell(Thumbs.Say("整頁重來。按 Z 還可以退回剛才的樣子","整頁重來。按「退一步」還可以退回剛才的樣子"),2.4f);
    }

    /// 這一步走完：字塊停好，再看哪些句子成立、哪些散掉。
    void Settle()
    {
        if(shoved) { sound.Play("settle",.7f); room.kick=Mathf.Max(room.kick,.05f); foreach(var s in rules.shifts) if(s.shoved) PaintedStage.Burst(room.dust,actors[s.piece].transform.position+V.up*.05f,3); shoved=false; }
        Refresh(false,false); Status();
        if(rules.Won && Drill.On) { Entered(); return; } if(rules.Won) { mode=Mode.Clear; StartCoroutine(Finish()); }
    }

    /// 場上的句子和上一次比：新成立的亮起來，散掉的暗下去，被影響的東西當場變樣子。
    void Refresh(bool rewinding,bool opening)
    {
        var now=new List<Sentence>(rules.sentences); int up=0, down=0;
        foreach(var s in now) if(!before.Contains(s)) { up++; int step=s.down?rules.w:1; for(int k=0;k<3;k++) { int i=rules.WordAt(s.cell+k*step); actors[i].Flash(rewinding?.3f:1); if(!rewinding && !opening) { actors[i].Bounce(.35f); PaintedStage.Burst(room.sparks,actors[i].transform.position+V.up*.6f,6); } } }
        foreach(var s in before) if(!now.Contains(s)) down++;
        var lit=new HashSet<int>(); foreach(var s in now) for(int k=0;k<3;k++) lit.Add(rules.WordAt(s.cell+k*(s.down?rules.w:1)));
        int changed=0;
        for(int i=0;i<actors.Count;i++)
        {
            var a=actors[i]; if(a.piece.Word) { bool on=lit.Contains(i); if(a.lit && !on && !rewinding) { a.Bounce(-.25f); PaintedStage.Burst(room.scraps,a.transform.position+V.up*.6f,4); } a.Light(on); continue; }
            var p=rules.Of(i); if(p==a.power) continue; changed++; a.Become(p,opening); if(!rewinding && !opening) PaintedStage.Burst(p==Power.None?room.dust:room.sparks,a.transform.position+V.up*.4f,8);
        }
        room.Links(now,rules.w,rules.h,page); hud.Rules(now);
        // 摺平的東西可以踩上去，站的人墊高一點；站著的東西和字塊同格時，坐到字塊上面
        for(int i=0;i<actors.Count;i++) if(!actors[i].piece.Word) actors[i].perched=actors[i].power!=Power.None && rules.WordAt(rules.at[i])>=0;
        for(int i=0;i<actors.Count;i++) { float f=0; if(actors[i].piece.Word || (actors[i].power&(Power.Me|Power.Push))!=0) for(int j=0;j<actors.Count;j++) if(j!=i && !actors[j].piece.Word && rules.at[j]==rules.at[i] && actors[j].power==Power.None) f=Mathf.Max(f,actors[j].piece.kind==Kind.Fog?.07f:.11f); actors[i].floor=f; }
        made+=up; broken+=down;
        if(opening) { if(up>0) sound.Play("rule_made",.55f); }
        else if(!rewinding)
        {
            if(up>0) { sound.Play("rule_made"); room.friendHop=1; } else if(down>0) sound.Play("rule_broken");
            if(changed>0) { bool flat=true; for(int i=0;i<actors.Count;i++) if(!actors[i].piece.Word && actors[i].power!=Power.None && !before.Exists(s=>s.noun==actors[i].piece.Noun && s.power==actors[i].power)) flat=false; sound.Play(flat?"fold":"unfold",.8f); }
        }
        before=now;
    }

    void Status()
    {
        if(!Drill.On) hud.Page(number,WordPuzzles.All[number],steps); bool lost=!rules.Alive && !rules.Won; hud.Lost(lost); if(lost && !wasLost) sound.Play("nobody"); wasLost=lost;
    }

    // ---------------------------------------------------------------- 提示：背景用同一套規則找解
    internal void Hint()
    {
        if(mode!=Mode.Play || thinking!=null) return; hints++; asking|=1<<number; idle=0; sound.Play("hint"); room.friendTalk=1.2f;
        var now=rules.Copy(); var past=history.ToArray(); thinking=Task.Run(()=>Think(now,past)); hud.Bubble("我看看……",9);
    }
    static Clue Think(WordRules now,byte[][] past)
    {
        var path=now.Alive?new WordSolver(now).Solve():null; if(path!=null && path.Count>0) return new Clue{way=path[0]};
        // 推不回來了。能解的狀態往前一定都能解，所以用二分法找要退幾步
        int lo=0, hi=past.Length-1; while(lo<hi) { int m=(lo+hi)/2; now.Restore(past[m]); if(now.Alive && new WordSolver(now).Solve()!=null) hi=m; else lo=m+1; }
        return new Clue{lost=true,back=lo+1};
    }
    void Answer()
    {
        if(thinking==null || !thinking.IsCompleted) return; var c=thinking.IsFaulted?new Clue{lost=true,back=1}:thinking.Result; thinking=null; room.friendTalk=1.4f; room.friendHop=.5f; var z=Drill.On?WordPuzzles.Try:WordPuzzles.All[number];
        if(c.lost) { hud.Bubble(Thumbs.Say($"這樣推不回來了。按 Z 退 {c.back} 步，就還有救",$"這樣推不回來了。按「退一步」{c.back} 次，就還有救"),7); return; }
        if(asked<z.hints.Length) { hud.Bubble(z.hints[asked]+(asked==z.hints.Length-1?Thumbs.Say("。再按一次 H，我直接指路","。再按一次「提示」，我直接指路"):""),8); asked++; return; }
        foreach(var a in actors) if((a.power&Power.Me)!=0 && !a.piece.Word) { var (x,y)=WordRules.Ways[c.way]; room.Arrow(a.Home+new V(x,.85f,-y),c.way); break; }
        hud.Bubble("往箭頭走一步",4);
    }

    // ---------------------------------------------------------------- 過關：蓋校正章，散一團霧，換下一頁
    IEnumerator Finish()
    {
        mode=Mode.Clear; cleared++; int n=number; reached=n+1; if((asking>>n&1)==0) alone|=1<<n; if(fair && steps<=WordPuzzles.All[n].best) shortest|=1<<n; hud.Hush(); hud.hud.Say(""); room.arrowTime=.01f;
        foreach(var a in actors) if(!a.piece.Word && (a.power&(Power.Me|Power.Win))!=0) { a.cheering=true; a.Flash(1); PaintedStage.Burst(room.sparks,a.transform.position+V.up*.6f,16); }
        sound.Play("solved"); room.friendHop=2; hud.Page(n,WordPuzzles.All[n],steps); yield return Wait(.95f);
        // 大印章從上面蓋下來，墨印留在紙上
        var tool=room.Copy("Stamp",page); tool.localScale=V.one*.62f; var at=Blank();
        for(float t=0;t<1;t+=Time.deltaTime/.24f) { tool.localPosition=at+V.up*Mathf.Lerp(6,2.2f,Mathf.SmoothStep(0,1,t)); yield return null; }
        for(float t=0;t<1;t+=Time.deltaTime/.09f) { tool.localPosition=at+V.up*(2.2f*(1-t*t)+.7f); yield return null; }
        sound.Play("stamp"); room.kick=.5f; PaintedStage.Burst(room.dust,page.TransformPoint(at),22);
        var ink=room.Card("Ink",room.Flat(1.9f),room.Guide(2,new Color(.84f,.14f,.12f,.92f),Resources.Load<Texture2D>("LibWordStamp")),page); ink.transform.localPosition=at+V.up*.66f; ink.transform.localRotation=Quaternion.Euler(0,-11,0); ink.GetComponent<Renderer>().sharedMaterial.SetFloat("_ZTest",8);
        yield return Wait(.16f); for(float t=0;t<1;t+=Time.deltaTime/.22f) { tool.localPosition=at+new V(1.5f*t,.7f+4.5f*t,0); yield return null; }
        Destroy(tool.gameObject); yield return Wait(.55f);
        hud.Play(false); foreach(var a in actors) a.cheering=false;
        // 紙往左收走，鏡頭抬起來看螢幕的氣色
        sound.Play("page",1,-.3f); if(n<5) room.Frame(new V(0,2.7f,5.6f),17,17,0,40,3.0f); else Wide(2.4f); room.ClearFog(n+1); if(Mood(n+1)!=Mood(n)) { room.Face(Mood(n+1)); sound.Play("screen"); }
        for(float t=0;t<1;t+=Time.deltaTime/.42f) { page.localPosition=new V(-17*t*t,.6f*t,0); page.localRotation=Quaternion.Euler(0,-16*t,0); yield return null; }
        Clear(); sound.Play("sweep",.7f);
        if(n<5) { hud.Title($"第 {n+1} 頁校正完成",$"紫霧散掉 {n+1}/6",WordHud.Teal,1.5f); yield return Wait(1.45f); yield return Open(n+1); } else yield return Outro();
    }

    /// 印章蓋在紙上最空的地方，不蓋到剛過關的主角。
    V Blank()
    {
        var best=new V(0,.075f,0); float score=float.MaxValue;
        for(int x=1;x<rules.w;x++) for(int y=1;y<rules.h;y++)
        {
            var p=new V(x-rules.w*.5f,.075f,rules.h*.5f-y); float s=.05f*p.magnitude;
            foreach(var a in actors) { var d=a.Home-p; d.y=0; if(d.magnitude<1.35f) s+=a.piece.Word?1:(a.power&(Power.Me|Power.Win))!=0?12:2; }
            for(int c=0;c<rules.wall.Length;c++) if(rules.wall[c]) { var d=WordRoom.At(c,rules.w,rules.h)-p; d.y=0; if(d.magnitude<1.35f) s+=1.5f; }
            if(s<score) { score=s; best=p; }
        }
        return best;
    }

    IEnumerator Outro()
    {
        mode=Mode.Outro; reached=0; room.bear.transform.localPosition=new V(-1.9f,.06f,.9f); room.bear.transform.localRotation=Quaternion.Euler(0,170,0); room.bear.cheering=true;
        var box=new GameObject("Box").AddComponent<WordActor>(); box.Build(room,1,new Piece(Kind.Box,false),room.Group("Party",V.zero)); box.Place(new V(1.9f,.06f,.9f)); box.Become(Power.Me,true); box.cheering=true; actors.Add(box);
        room.Face(3); sound.Play("screen"); room.Frame(new V(0,2.9f,4.6f),17.5f,12,0,38,1.6f); yield return Wait(.7f); if(music) music.Duck(.45f);
        hud.Title("淨化完成！","S 資訊大樓的說明稿，全部改對了",WordHud.Teal,4.6f); sound.Play("fanfare");
        for(int k=0;k<9;k++) { if(k%3==0) room.friendHop=2; PaintedStage.Burst(room.confetti,transform.TransformPoint(new V(Random.Range(-6f,6f),Random.Range(4f,7f),Random.Range(1f,5f))),24); yield return Wait(.42f); }
        hud.hud.dark=true; yield return Wait(1.0f); if(!finished) { finished=true; Cursor.visible=true; done(true); }
    }

    // ---------------------------------------------------------------- 操作
    void Tell(string text,float seconds) { said=text; sayClock=seconds; hud.hud.Say(text); }
    void Coach(float dt)
    {
        sayClock-=dt; idle+=dt; if(hud.IsLost) return; if(sayClock>0) return; string s="";
        if(number==0) s=steps==0 && undos==0?Thumbs.Say("按 WASD 或方向鍵走走看","按左下的方向鍵走走看"):rules.Is(Fogged(),Power.Stop)?"走過去撞字塊，就能推它":"霧摺平了，走進門裡";
        else if(idle>45) s=Thumbs.Say("卡住的話，按 H 問問旁邊的「我」","卡住的話，按「提示」問問旁邊的「我」");
        hud.hud.Say(s);
    }
    int Fogged() { for(int i=0;i<rules.pieces.Length;i++) if(rules.pieces[i].kind==Kind.Fog) return i; return 0; }

    static int Pressed(Keyboard k) => k.wKey.wasPressedThisFrame||k.upArrowKey.wasPressedThisFrame?0:k.dKey.wasPressedThisFrame||k.rightArrowKey.wasPressedThisFrame?1:k.sKey.wasPressedThisFrame||k.downArrowKey.wasPressedThisFrame?2:k.aKey.wasPressedThisFrame||k.leftArrowKey.wasPressedThisFrame?3:-1;
    static bool Held(Keyboard k,int way) => way switch{0=>k.wKey.isPressed||k.upArrowKey.isPressed,1=>k.dKey.isPressed||k.rightArrowKey.isPressed,2=>k.sKey.isPressed||k.downArrowKey.isPressed,3=>k.aKey.isPressed||k.leftArrowKey.isPressed,_=>false};

    void Keys(Keyboard k,float dt)
    {
        int now=Pressed(k); if(now>=0) { queued=now; holding=now; }
        if(!Held(k,holding)) { holding=-1; for(int i=0;i<4;i++) if(Held(k,i)) holding=i; }
        if(k.rKey.wasPressedThisFrame) { Catch(); Restart(); queued=-1; return; }
        if(k.hKey.wasPressedThisFrame) Hint();
        // Z 按住：先退一步，停一下，再連續退
        if(k.zKey.wasPressedThisFrame) { Catch(); Undo(); undoWait=.30f; queued=-1; return; }
        if(k.zKey.isPressed) { undoWait-=dt; if(undoWait<=0 && busy<=0) { Undo(); undoWait=0; } queued=-1; return; }
        if(busy>0 || mode!=Mode.Play) return;
        if(queued>=0) { int q=queued; queued=-1; Step(q); } else if(holding>=0) Step(holding);
    }
    /// 動作還沒播完就按了退回：先把這一步收好。
    void Catch() { if(busy<=0) return; busy=0; foreach(var a in actors) a.Finish(); if(mode==Mode.Play) Settle(); }

    // ---------------------------------------------------------------- 觸控
    static readonly ThumbPlan hands=new() { pad=ThumbPlan.Pad.Cross, buttons=new ThumbPlan.Button[]{ new("退一步",Key.Z,84,88,128), new("重來",Key.R,214,68,92), new("提示",Key.H,68,216,92) } }, skip=new() { tap=Key.Space };
    ThumbPlan IThumbs.Thumbs => finished || mode==Mode.Outro?null:mode==Mode.Intro && !page?skip:hands;

    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => finished;
    bool ILevel.Cleared => mode==Mode.Outro || mode==Mode.Clear && number==WordPuzzles.All.Length-1;     // 六頁都改完就算過關
    string ILevel.LeaveNote => $"再進來會從第 {Mathf.Min(reached,5)+1} 頁接著做";
    void ILevel.Leave() { bool won=((ILevel)this).Cleared; finished=true; Cursor.visible=true; if(won) reached=0; done(won); }
    string ILevel.Here => $"第 {number+1} 頁　{WordPuzzles.All[number].title}";
    void ILevel.Keep() { if(mode!=Mode.Play) return; sheet=(byte[])rules.at.Clone(); sheetSteps=steps; var past=history.ToArray(); System.Array.Reverse(past); sheetPast=past; }
    void ILevel.Resumed() { queued=holding=-1; }
    static int Pages(int bits) { int n=0; for(int i=0;i<WordPuzzles.All.Length;i++) n+=bits>>i&1; return n; }
    (int,int) IKeepsake.Gathered => (Pages(alone),WordPuzzles.All.Length); bool IKeepsake.Feat => Pages(shortest)>=3;

    void Update()
    {
        float dt=Mathf.Min(Time.deltaTime,.05f); var k=Keyboard.current; if(k==null || finished) return; age+=dt;
        if(busy>0) { busy-=dt; if(busy<=0 && mode==Mode.Play) { foreach(var a in actors) a.Finish(); if(shoved || !Same()) Settle(); } }
        if(mode==Mode.Play) Keys(k,dt);
        if(mode==Mode.Play) { Answer(); Coach(dt); }
        foreach(var a in actors) if(a) a.Tick(dt);
        if(mode==Mode.Outro || mode==Mode.Clear && !page) room.bear.Pose(0,true,0,dt);
        room.Tick(dt); hud.Tick(dt,room.view.WorldToScreenPoint(room.friend.position+V.up*2.0f));
    }
    /// 規則改變或贏了才需要收尾；單純走路時畫面已經是對的。
    bool Same() { if(rules.Won) return false; var s=rules.sentences; if(s.Count!=before.Count) return false; foreach(var x in s) if(!before.Contains(x)) return false; foreach(var a in actors) if(a.floor>0) return false; for(int i=0;i<actors.Count;i++) if(!actors[i].piece.Word && rules.Is(i,Power.Me)) for(int j=0;j<actors.Count;j++) if(j!=i && rules.at[j]==rules.at[i]) return false; if(!Drill.On) hud.Page(number,WordPuzzles.All[number],steps); return true; }

    void OnDestroy() { if(music) music.Duck(1); Cursor.visible=true; }
}
}
