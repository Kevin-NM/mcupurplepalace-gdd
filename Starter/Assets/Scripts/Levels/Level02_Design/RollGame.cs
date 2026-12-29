using System;
using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;
using N2 = System.Numerics.Vector2;

namespace MingChuan.Level02_Design
{
/// 02 設計大樓《靈感滾雪球》。狐狸被紫霧縮成一點點大，推著一顆紙球從桌面出發，黏到什麼就長多大：
/// 桌面 → 工作室與畫廊 → 前庭，全在同一個空間裡。最後大到把前庭的紫霧雕塑也捲走。
/// 時間到只重來這一段；中途離開，同一次遊戲裡會從這一段接著滾。
public sealed partial class RollGame : MonoBehaviour, ILevel, IKeepsake, IThumbs
{
    internal enum Mode { Intro, Play, Late, Outro }
    [Kept] static RollSave kept; [Kept] static int keptTries;              // 這次開遊戲以來滾到哪一段
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { kept=null; keptTries=0; }
    internal static readonly string[] Places={"桌面","工作室與畫廊","前庭"};
    Action<bool> done; internal RollSim sim; internal RollPlace place; internal RollHud hud; internal SoundBoard sound; PalaceMusic music; internal Mode mode; internal bool finished; internal int tries, retries; RollSave save;
    /// 觸控放寬：拇指推球沒有鍵盤俐落，每一段的時間多給一些。
    static float MoreTime => Thumbs.Pick(1,1.25f);
    float saidClock, sayHold, chain, lastPick, ground, mouseRest=9, told, clock; int chainStep, milestone; bool openSaid, moved, turned; readonly HashSet<string> met=new();
    static readonly float[] Marks={.05f,.10f,.25f,.50f,1f,2f,3f,4f};

    public void Begin(Action<bool> finish)
    {
        done=finish; sim=new RollSim(new RollWorld(RollPlace.Layout()),Environment.TickCount){grow=Free.Times("grow"),rush=Free.Times("dash"),limit=Free.Times(Free.Limit)*MoreTime,calm=Free.Safe}; sim.left*=sim.limit; if(kept!=null) { sim.Load(kept); tries=keptTries; } save=sim.Save();
        sound=SoundBoard.Open(transform,"Design"); place=gameObject.AddComponent<RollPlace>(); place.Build(sim); sound.transform.SetParent(transform,false);
        hud=new GameObject("Roll HUD",typeof(RectTransform)).AddComponent<RollHud>(); hud.transform.SetParent(transform,false); hud.Build(Thumbs.Say("WASD／方向鍵 推球　滑鼠或 Q、E 轉視角　空白鍵 衝刺　Esc 暫停",""));
        music=FindFirstObjectByType<PalaceMusic>(); Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false; while(milestone<Marks.Length && sim.Size>=Marks[milestone]) milestone++; StartCoroutine(Intro());
    }

    // ---------------------------------------------------------------- 開場
    static IEnumerator Wait(float s) { for(float t=0;t<s;t+=Time.deltaTime) yield return null; }
    static bool Skip() { var k=Keyboard.current; return k!=null && !LevelPause.Frozen && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame); }
    IEnumerator Intro()
    {
        mode=Mode.Intro; sim.frozen=true; hud.Play(false); place.yawGoal=place.yaw=sim.stage==0?12:0; place.Snap(); var b=RollPlace.U(sim.pos); float d=sim.Size;
        if(Drill.On) { yield return Wait(.3f); place.Release(); place.blend=1; Go(); yield break; }
        hud.Title("M 設計大樓",sim.stage==0?"靈感滾雪球：把黏得起來的東西通通捲走":$"靈感滾雪球：從第 {sim.stage+1} 段「{Places[sim.stage]}」接著滾",RollHud.Pink,3.4f);
        if(sim.stage==0)
        {
            // 先看前庭那座雕塑有多大，穿過大門一路退回來，才找到桌上那顆小紙球
            for(float t=0;t<5.2f;t+=Time.deltaTime)
            {
                float a=Mathf.InverseLerp(1.5f,4.8f,t); var from=new V(-1.35f,3.15f,17.5f-.5f*t); var to=b+Quaternion.Euler(24,12,0)*V.back*d*7; var look0=new V(0,4.4f,43); float s=a*a*(3-2*a), near=1-Mathf.Pow(1-s,2.4f); var at=V.Lerp(from,to,near); at.y=Mathf.Lerp(3.15f,to.y,Mathf.InverseLerp(.62f,1,near)); place.Shot(at,V.Lerp(look0,b,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,.97f,near))));
                if(t>.6f && Skip()) break; yield return null;
            }
        }
        else { float t0=0; while(t0<1.6f) { t0+=Time.deltaTime; place.Shot(b+Quaternion.Euler(28,30-t0*14,0)*V.back*d*5.4f,b); if(t0>.4f && Skip()) break; yield return null; } }
        place.Release(); for(float t=0;t<.7f;t+=Time.deltaTime) { place.blend=t/.7f; yield return null; } place.blend=1; Go();
    }
    void Go() { sim.frozen=false; sim.news.Clear(); mode=Mode.Play; hud.Play(!Drill.On); sayHold=0; clock=0; sound.Play("start"); }

    // ---------------------------------------------------------------- 規則那邊發生的事，變成畫面與聲音
    static readonly Dictionary<string,string> Voice=new(){["paper"]="pick_paper",["wood"]="pick_wood",["metal"]="pick_metal",["cloth"]="pick_cloth",["plastic"]="pick_plastic",["glass"]="pick_glass",["rubber"]="pick_rubber",["leaf"]="pick_leaf",["fog"]="pick_glass"};
    float Pan(V at) { var p=place.view.WorldToViewportPoint(place.World(at)); return Mathf.Clamp((p.x-.5f)*1.1f,-.6f,.6f); }
    /// 球越大聲音越低：四公分是原音，四公尺大約低一個八度。
    float Depth => Mathf.Pow(2,-Mathf.InverseLerp(Mathf.Log(.05f),Mathf.Log(4.5f),Mathf.Log(sim.Size))*.95f);

    void News()
    {
        int picks=0; RollEvent best=default; foreach(var e in sim.news)
        {
            var at=RollPlace.U(e.at);
            switch(e.what)
            {
                case RollNews.Pick: picks++; if(picks==1 || e.power>best.power) best=e; if(picks<=6) place.Pop(at,e.power); break;
                case RollNews.Bump: sound.Play("bump",Mathf.Clamp(.45f+e.power*.4f,0,1),Pan(at),Depth); place.Hit(at,e.power*.4f); break;
                case RollNews.Bounce:
                    if(e.power>.3f) { sound.Play("boing",Mathf.Clamp(.6f+e.power*.3f,0,1),Pan(at),Mathf.Lerp(1,Depth,.6f)); place.Hit(at,e.power); place.fox.Bonk(e.power); } hud.Bump($"球還不夠大！　{e.thing.kind.label}要 {RollHud.Metric(e.thing.Need)}",2.0f); chain=0; break;
                case RollNews.Lose: sound.Play("lose",1,0,Mathf.Lerp(1,Depth,.6f)); break;
                case RollNews.Land: if(clock>.4f) { sound.Play("land",Mathf.Clamp(.35f+e.power*.5f,0,1),0,Depth); place.Thud(at,e.power); } break;
                case RollNews.Dash: dashes++; sound.Play("dash",.9f,0,Mathf.Lerp(1,Depth,.5f)); place.Thud(at-V.up*sim.radius,.8f); break;
                case RollNews.Rescue: sound.Play("rescue"); Tell("嘿咻！換個地方再滾",2); break;
                case RollNews.Gate: sound.Play("gate"); break;
                case RollNews.Stage: Next((int)e.power); break;
                case RollNews.Late: StartCoroutine(Late()); break;
                case RollNews.Won: StartCoroutine(Outro()); break;
            }
        }
        sim.news.Clear(); if(picks>0) Picked(best,picks);
    }

    void Picked(RollEvent e,int many)
    {
        var k=e.thing.kind; bool major=e.power>.80f, first=met.Add(k.label); float gap=Time.time-lastPick; lastPick=Time.time;
        // 連著撿：材質聲照常，另外輕輕往上爬五聲音階；撿得很密時材質聲收小
        chain=gap<.9f?chain+1:0; float busy=Mathf.Clamp01(1-chain*.035f)*(gap<.12f?.55f:1); sound.Play(Voice.TryGetValue(k.sound,out var v)?v:"pick_paper",Mathf.Lerp(.50f,1,Mathf.Clamp01(e.power))*Mathf.Max(.45f,busy),Pan(RollPlace.U(e.at)),Depth*Mathf.Lerp(1.12f,.92f,e.power));
        if(major) sound.Play("pick_big",.9f,0,Depth); if(chain>=3 && chain%2==1) { sound.Play("note_"+(chainStep%8),Mathf.Min(1,.55f+chain*.02f)); chainStep=chainStep%8==7?4:chainStep+1; } else if(chain==0) chainStep=0;
        var h=e.thing.Half; float big=2*Mathf.Max(h.X,Mathf.Max(h.Y,h.Z)); if(major || first || e.power>.45f || gap>.35f) hud.Pick(many>1?$"{k.label} 等 {many} 件":$"{k.label}　{RollHud.Metric(big)}",major); hud.Swell(Mathf.Clamp01(e.power));
        if(e.thing.index==sim.world.data.desk) { hud.Title("剛剛那張桌子也捲走了！","一開始你還在上面滾呢",RollHud.Pink,2.6f); place.fox.Cheer(2); }
        if(milestone<Marks.Length && sim.Size>=Marks[milestone]) { while(milestone<Marks.Length && sim.Size>=Marks[milestone]) milestone++; hud.Unbump(); hud.hud.Shout(Marks[milestone-1]<1?$"{Marks[milestone-1]*100:0} 公分！":$"{Marks[milestone-1]:0} 公尺！",new Color(1,.86f,.42f),1.1f); sound.Play("grow",.9f); place.fox.Cheer(1.2f); }
    }

    void Next(int s)
    {
        save=sim.Save(); kept=save; keptTries=tries=0; openSaid=false; sound.Play("stage"); place.fox.Cheer(1.6f); place.Cheer(RollPlace.U(sim.pos),18,sim.Size*.22f); clock=0;
        hud.Title(s==1?"第 2 段　工作室與畫廊":"第 3 段　前庭",s==1?"剛才擋路的東西，現在換你來捲":"車子、樹、攤位都算。最後把紫霧雕塑捲走！",RollHud.Pink,3.0f);
    }

    IEnumerator Late()
    {
        mode=Mode.Late; Ease.Failed(); tries++; retries++; keptTries=tries; float lack=sim.Goal-sim.Size; sound.Play("late"); if(music) music.Duck(.5f); hud.hud.Shout("",Color.white,.01f); yield return Wait(.9f);
        hud.Fail(lack>0?$"這次滾到 {RollHud.Fine(sim.Size)}，還差 {RollHud.Fine(lack)}。\n再來一次會多給一點時間。":$"已經夠大了，只差走到{(sim.stage==0?"斜坡":sim.stage==1?"大門":"雕塑")}！\n再來一次會多給一點時間。"); yield return Wait(.35f);
        while(!Again()) yield return null; Retry();
    }
    static bool Again() { var k=Keyboard.current; var m=Mouse.current; return !LevelPause.Frozen && (k!=null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.rKey.wasPressedThisFrame) || m!=null && m.leftButton.wasPressedThisFrame); }
    internal void Retry()
    {
        sim.Load(save); sim.left=RollSim.Limit[sim.stage]*sim.limit*Mathf.Min(1.5f,1+.2f*tries); hud.Fail(null); if(music) music.Duck(1); place.yawGoal=sim.stage==0?12:0; place.Snap(); openSaid=false; milestone=0; while(milestone<Marks.Length && sim.Size>=Marks[milestone]) milestone++; chain=0; clock=0; mode=Mode.Play; sound.Play("start"); Tell("再滾一次！",1.4f);
    }

    // ---------------------------------------------------------------- 結尾
    IEnumerator Outro()
    {
        mode=Mode.Outro; kept=null; keptTries=0; sim.frozen=true; hud.Play(false); place.arrowShow=0; if(music) music.Duck(.45f); sound.Bed("roll_small",0); sound.Bed("roll_big",0); var b=RollPlace.U(sim.pos); float d=sim.Size; place.End(); sound.Play("uproot"); place.kick=1; place.Smoke(RollPlace.U(sim.world.things[sim.world.data.sculpture].pos)+V.up*2,30,2.6f);
        float yaw=place.yaw; bool burst=false, sung=false; string size=RollHud.Metric(sim.Size); int count=sim.count+1;
        for(float t=0;t<9.0f;t+=Time.deltaTime)
        {
            var c=place.BallAt; float pull=Mathf.SmoothStep(0,1,t/2.2f); float a=yaw+t*9; place.Shot(c+Quaternion.Euler(Mathf.Lerp(20,11,pull),a,0)*V.back*d*Mathf.Lerp(2.6f,3.9f,pull),c+V.up*d*Mathf.Lerp(.35f,.75f,pull)); if(t<1.2f && t>.4f) place.kick=.6f;
            if(!burst && t>1.95f) { burst=true; place.mendGoal=1; place.fox.party=true; place.kick=1; hud.hud.Flash(new Color(1,.78f,.90f,.75f)); sound.Play("purify"); place.Smoke(c+V.up*d*.6f,40,3.2f); place.Cheer(c+V.up*d,60,.9f); }
            if(!sung && t>2.7f) { sung=true; sound.Play("fanfare"); hud.Title("淨化完成！",$"滾了 {count} 件東西，球有 {size}，M 設計大樓的靈感全回來了",RollHud.Pink,5.6f); }
            if(burst && Mathf.Repeat(t,.55f)<Time.deltaTime) place.Cheer(c+new V(UnityEngine.Random.Range(-6f,6f),d*.8f+2,UnityEngine.Random.Range(-6f,6f)),16,.7f); if(t>7.9f) hud.hud.dark=true; yield return null;
        }
        yield return Wait(.4f); Close(true);
    }
    void Close(bool won) { if(finished) return; finished=true; if(won) { kept=null; keptTries=0; } done(won); }

    // ---------------------------------------------------------------- 操作與提示
    internal static N2 Stick(Keyboard k) { float x=(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0), y=(k.wKey.isPressed||k.upArrowKey.isPressed?1:0)-(k.sKey.isPressed||k.downArrowKey.isPressed?1:0); return new(x,y); }
    void Drive(Keyboard k,Mouse m,float dt)
    {
        var s=Stick(k); if(Thumbs.Walk!=Vector2.zero) s=new(Thumbs.Walk.x,Thumbs.Walk.y); if(s.LengthSquared()>1) s=N2.Normalize(s); moved|=s.LengthSquared()>0; mouseRest+=dt; float turn=(k.eKey.isPressed?1:0)-(k.qKey.isPressed?1:0); if(turn!=0) { looked+=120*dt; place.Look(turn*120*dt,0); mouseRest=0; turned=true; }
        if(m!=null) { var d=m.delta.ReadValue(); if(d.sqrMagnitude>.01f) { looked+=Mathf.Abs(d.x)*.11f; place.Look(Mathf.Clamp(d.x*.11f,-24,24),Mathf.Clamp(-d.y*.07f,-10,10)); mouseRest=0; turned=true; } }
        // 沒動滑鼠時，往旁邊推鏡頭會慢慢跟過去，只用鍵盤也能一直往前滾
        if(mouseRest>.6f && s.X!=0 && s.Y>-.2f) place.yawGoal+=s.X*62*dt; var q=Quaternion.Euler(0,place.yaw,0)*new V(s.X,0,s.Y); sim.Advance(dt,new(q.x,q.z),k.spaceKey.wasPressedThisFrame);
    }
    void Tell(string text,float seconds) { sayHold=seconds; hud.hud.Say(text); }
    void Coach(float dt)
    {
        if(Drill.On) { place.arrowShow=0; return; }
        clock+=dt; sayHold-=dt; bool open=sim.Open && sim.stage<2 || sim.stage==2 && sim.Open; place.arrowShow=open?1:0; if(open && !openSaid) { openSaid=true; sound.Play("open"); place.fox.Cheer(1.6f); } if(sayHold>0) return; string s="";
        if(open) s=sim.stage==0?"夠大了！撞開書牆，從斜坡滾下去":sim.stage==1?"夠大了！往大門滾出去":"夠大了！去把紫霧雕塑捲走"; else if(sim.stage==0 && sim.count<3) s=moved?"碰到比球小的東西就會黏住":Thumbs.Say("按 WASD 推球","用左邊的搖桿推球"); else if(sim.stage==0 && sim.count<14 && !turned) s=Thumbs.Say("動滑鼠可以轉視角","在右邊滑動可以轉視角"); else if(sim.stage==1 && clock<14 && clock>3.2f) s="滾大一點再去找大門："+RollHud.Metric(sim.Goal); else if(sim.stage==2 && clock<14 && clock>3.2f) s="紫霧雕塑要 "+RollHud.Metric(sim.Goal)+" 才捲得動"; hud.hud.Say(s);
    }
    void Rumble()
    {
        float v=sim.vel.Length()/RollSim.Pace(sim.Size); ground=Mathf.Lerp(ground,mode==Mode.Play && sim.grounded && !sim.Hopping?Mathf.Clamp01(v*1.05f-.06f):0,1-Mathf.Exp(-9*Time.deltaTime)); float big=Mathf.InverseLerp(Mathf.Log(.12f),Mathf.Log(1.6f),Mathf.Log(sim.Size)), pitch=Mathf.Lerp(1.25f,.72f,Mathf.InverseLerp(Mathf.Log(.04f),Mathf.Log(4.5f),Mathf.Log(sim.Size)))*(.78f+.34f*Mathf.Min(1.3f,v)); sound.Bed("roll_small",ground*(1-big),pitch); sound.Bed("roll_big",ground*big,pitch*1.12f);
    }

    // ---------------------------------------------------------------- 觸控
    static readonly ThumbPlan hands=new() { pad=ThumbPlan.Pad.Stick, look=true, buttons=new ThumbPlan.Button[]{ new("衝刺",Key.Space,112,120,144) } }, skip=new() { tap=Key.Space };
    ThumbPlan IThumbs.Thumbs => finished || mode==Mode.Outro?null:mode==Mode.Play?hands:mode==Mode.Late && !hud.Failing?null:skip;

    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => finished; bool ILevel.Cleared => sim!=null && sim.won;
    string ILevel.LeaveNote => sim.stage==0?"離開後要從桌面重新滾":$"再進來會從第 {sim.stage+1} 段接著滾";
    string ILevel.Here => $"第 {sim.stage+1} 段　{Places[sim.stage]}　{RollHud.Metric(sim.Size)}";
    void ILevel.Keep() { if(mode!=Mode.Play) return; kept=sim.Save(); kept.left=Mathf.Max(20,sim.left); keptTries=tries; }
    void ILevel.Leave() => Close(sim.won); float ILevel.Runway => mode==Mode.Play?.6f:0; void ILevel.Paused() { sim.Advance(0,default,false); }
    /// 紀念冊：球上有幾種東西。同樣的東西黏再多也只算一種。
    (int,int) IKeepsake.Gathered { get { var kinds=new HashSet<string>(); foreach(var t in sim.world.things) if(t.state is RollState.Stuck or RollState.Buried) kinds.Add(t.kind.label); return (kinds.Count,Kinds); } } internal const int Kinds=80;     // 自動駕駛一趟約 93 種
    bool IKeepsake.Feat => retries==0; bool IKeepsake.Patchy => kept!=null;

    void Update()
    {
        float dt=Mathf.Min(Time.deltaTime,.10f); var k=Keyboard.current; if(k==null || finished) return;
        if(mode==Mode.Play) { Drive(k,Mouse.current,dt); News(); if(mode==Mode.Play) { Coach(dt); int s=sim.stage; if(!Drill.On) hud.Status($"第 {s+1} 段　{Places[s]}　{sim.count} 件",sim.Size,s==0?RollSim.Begin[0]:sim.world.data.goals[s-1],sim.Goal,sim.left,sim.Open); } } else if(mode==Mode.Late) { sim.Advance(dt,default,false); sim.news.Clear(); }
        Rumble(); place.Tick(dt); hud.Tick(dt);
    }
    void OnDestroy() { if(music) music.Duck(1); Cursor.lockState=CursorLockMode.None; Cursor.visible=true; }
}
}
