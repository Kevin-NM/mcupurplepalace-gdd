using System;
using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;
using Random = UnityEngine.Random;

namespace MingChuan.Level14_Garden
{
/// 14 明園《四季轉盤：跨季紙雕園》。第一人稱，一鍵把整座園子翻成另一個季節。
/// 規則全在 GardenSim；這裡只管按鍵、鏡頭、對話、聲音與演出。
public sealed partial class SeasonGardenGame : MonoBehaviour, ILevel, IKeepsake, IThumbs
{
    internal enum Mode { Intro, Play, Bloom }
    static readonly V Tree=GardenSim.Tree; [Kept] static GardenSim.Memory kept;             // 同一次遊戲離開再進來，從這裡接著玩
    [Kept] static float[] keptSpot;      // 存檔時站在哪裡、看著哪裡
    [Kept] static bool hugged;             // 被紫霧抱住過；離開再進來還是算，從頭玩才清掉
    Action<bool> done;
    internal GardenSim sim; internal GardenStage stage; internal GardenYard yard; internal GardenFolk folk; internal GardenHud hud; internal GardenSounds sound; internal SeasonDial dial; internal Heron heron;
    internal Mode mode; internal bool finished, resumed; readonly Bouncy[] bloom={new(),new(),new(),new()}; readonly HashSet<string> told=new(); float pink;
    PalaceMusic music; Camera eye; float time, sayClock, punch, shake, idle, lastYaw, sproutAt, ahead, fogFlash, whiff; string said=""; float scene; int lesson, asked; string askedFor=""; V before; GardenInput keysHeld; readonly Queue<(string text,float s)> lines=new();
    internal SeasonClock clock => sim.clock; internal GardenWalker who => sim.who;

    public void Begin(Action<bool> finish)
    {
        done=finish; transform.position=PaintedStage.Anchor(new V(2400,200,0)); T Read<T>(string n) => JsonUtility.FromJson<T>(Resources.Load<TextAsset>(n).text);
        sim=new GardenSim(Read<GardenLayout>("GardenLayout"),Read<GardenWilds>("GardenWilds")){cool=GardenSim.Cooldown*Free.Times("turn"),glow=GardenSim.LampRadius*Free.Times("lamp"),haste=Free.Times("fog")*Calmer,calm=Free.Safe}; if(kept!=null) { sim.Load(kept); resumed=true; if(keptSpot!=null) who.Place(new V(keptSpot[0],keptSpot[1],keptSpot[2]),keptSpot[3]); } else hugged=false; keptSpot=null; before=who.pos;
        stage=gameObject.AddComponent<GardenStage>(); stage.Build(clock,sim.ground); eye=stage.view; yard=new GardenYard(stage,sim); folk=new GardenFolk(stage,sim);
        dial=new GameObject("Dial").AddComponent<SeasonDial>(); dial.transform.SetParent(transform,false); dial.Build(stage,eye.transform,sim.season); dial.away=true;
        heron=new GameObject("Heron").AddComponent<Heron>(); heron.transform.SetParent(transform,false); heron.Build(stage,clock);
        sound=new GameObject("Sounds").AddComponent<GardenSounds>(); sound.transform.SetParent(transform,false); sound.Build();
        hud=new GameObject("Garden HUD",typeof(RectTransform)).AddComponent<GardenHud>(); hud.transform.SetParent(transform,false); hud.Build(Thumbs.Say("WASD 移動　空白鍵 跳　1–4 換季　E 互動　F 燈籠　H 問阿鷺　R 重來這一段　Esc 暫停"," "));      // 介面用這段文字認出操作列，不能是空的
        Hooks(); music=FindFirstObjectByType<PalaceMusic>(); if(music) music.Duck(.8f);
        stage.haze=1-sim.Placed/7f; Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false; Blossom(0); stage.Push(); StartCoroutine(Intro());
    }

    // ---------------------------------------------------------------- 規則發生的事 → 聲音、碎紙、台詞
    void Hooks()
    {
        who.Stepped=f=>{ sound.Play(StepSound(f)); if(f==Floor.Ice) iceSteps++; }; who.Landed=f=>{ sound.Play("land"); if(f is Floor.Land or Floor.Ice or Floor.Stone) PaintedStage.Burst(stage.dust,World(who.pos),5); }; sim.Cue=React; folk.Sound=(n,p,v)=>sound.Play(n,v*Fade(p),Pan(p)); folk.Bonk=()=>{ shake=.5f; Once("bonk","小松鼠：吱！（牠想跟你玩）",2.6f); };
    }
    string StepSound(Floor f) => f switch{ Floor.Ice=>"ice", Floor.Stone=>who.pos.z>21 && who.pos.x<-9 && who.pos.z<29.4f?"wood":Rug()?"stone":Ground(), Floor.Wood=>"wood", Floor.Roof=>"tile", Floor.Leaf=>"leaf", _=>Ground() };
    string Ground() => clock.At(who.pos) switch{2=>"crisp",3=>"snow",_=>"grass"};
    /// 平台上面種的是草，只有石階、陽台和坡道是石頭。
    bool Rug() { float y=who.pos.y; return !(Mathf.Abs(y-GardenYardLevel.A)<.05f || Mathf.Abs(y-GardenYardLevel.B)<.05f || Mathf.Abs(y-GardenYardLevel.C)<.05f || Mathf.Abs(y-GardenYardLevel.D)<.05f); }
    static class GardenYardLevel { internal const float A=2.4f, B=4.6f, C=2f, D=5.2f; }
    V World(V p) => transform.TransformPoint(p);
    float Pan(V p) { var d=World(p)-eye.transform.position; return V.Dot(d.normalized,eye.transform.right)*.7f; }
    float Fade(V p) => Mathf.Clamp(7/(5+(p-who.pos).magnitude),.12f,1);
    void Cast(string n,V p,float volume=1) => sound.Play(n,volume*Fade(p),Pan(p));
    void Tell(string text,float seconds) { said=Touch(text); sayClock=seconds; lines.Clear(); }
    /// 阿鷺的台詞：一句接一句，不會互相蓋掉。
    void Chat(params string[] all) { heron.Talk(); Cast("croak",heron.At); lines.Clear(); sayClock=0; foreach(var t in all) lines.Enqueue(("阿鷺："+Touch(t),Mathf.Clamp(1.4f+t.Length*.13f,2.6f,5.2f))); }
    bool Once(string key,string text,float seconds) { if(!told.Add(key)) return false; Tell(text,seconds); return true; }
    bool OnceChat(string key,params string[] all) { if(!told.Add(key)) return false; Chat(all); return true; }
    void Leafy(int k,V p,int n) => PaintedStage.Burst(stage.bits[k],World(p),n);

    void React(string cue,V at)
    {
        switch(cue)
        {
            case "step": case "land": return;
            case "jump": sound.Play("jump"); return; case "tick": dial.Bump(); sound.Play("tick",.6f); return;
            case "splash": sound.Play("splash",1); PaintedStage.Burst(stage.splash,World(new V(at.x,at.y+.15f,at.z)),36); return;
            case "back": sound.Play("back",.8f); PaintedStage.Burst(stage.splash,World(who.pos+V.up*.3f),12); before=who.pos; if(sim.zone!=Zone.Chase) Tell("噗通！阿鷺把你撈回岸邊",2.4f); return;
            case "boing": folk.Boing(at); sound.Play("boing",1); shake=.15f; return;
            case "turn": { turns++; int s=sim.season; stage.Sweep(s); dial.Turn(s); sound.Play("turn_"+s,1); punch=1; Leafy(s,who.pos+Quaternion.Euler(0,who.yaw,0)*V.forward*1.6f,26); if(lesson==0) { lesson=1; Tell(Thumbs.Say("一轉就換季！1 春　2 夏　3 秋　4 冬，滾輪也能轉","一轉就換季！想要哪一季，就按轉盤上的那一格"),5.5f); } return; }
            case "lift": if((at-who.pos).magnitude<18) { Cast("lift",at); PaintedStage.Burst(stage.splash,World(at),20); } return;
            case "gust": sound.Play("whoosh",.9f,Pan(at)); Leafy(2,at+V.up*.6f,70); return;
            case "restart": hud.hud.Flash(new Color(1,.92f,.96f,1)); sound.Play("back",.8f); before=who.pos; Tell(sim.zone==Zone.Home?"回到櫻花樹。花瓣都還在":"這一段重新來過",2.2f); return;
            case "offer": sound.Play("petal_back"); return;
            case "hug": hugged=true; Ease.Failed(.8f); sound.Play("hug"); fogFlash=1; before=who.pos; Tell("被紫霧抱住了，牠身上冰冰的。再試一次！",2.6f); return;
            // 溪谷
            case "flood": Cast("flood",at); PaintedStage.Burst(stage.splash,World(at),60); shake=.35f; if(sim.zone==Zone.Valley && !sim.milled) Once("flood","冰一口氣融了，大水推著水車轉！",3); return;
            case "trickle": Cast("trickle",at); if(sim.zone==Zone.Valley && !sim.milled) Once("trickle","水太少了，水車轉一下就停。冰要凍厚一點",3.4f); return;
            case "milled": Cast("thud",at); OnceChat("milled","門上去了！先結冰，再融冰，水就有力氣。","磨坊裡有路可以上去。"); return;
            case "drift": Cast("drift",at); PaintedStage.Burst(stage.dust,World(at),14); Leafy(3,at+V.up*.4f,24); Once("drift","落葉蓋上雪，變成踩得住的坡了",3); return;
            // 竹林與溫室
            case "fling": sound.Play("fling"); Leafy(0,at+V.up*.4f,30); shake=.3f; return;
            case "bolt": Cast("bolt",at); Tell("門閂拉開了，以後可以直接走這邊",2.8f); return; case "locked": Cast("locked",at); Tell("門閂在另一邊",2); return;
            case "lantern": sound.Play("lantern"); PaintedStage.Burst(stage.sparkle,World(at),40); punch=.8f; Leafy(0,at,40); OnceChat("lantern","難怪溫室永遠是春天，原來是這盞季節燈籠。","按 F 放在地上，那一小塊就留在現在的季節。再按 F 收回來。"); return;
            case "lamp": Cast("lamp",at); PaintedStage.Burst(stage.sparkle,World(at+V.up*.4f),20); Once("lamp","這一圈會一直留在"+SeasonClock.Names[clock.lamp.season]+"天",2.8f); return; case "recall": Cast("recall",at); PaintedStage.Burst(stage.sparkle,World(at+V.up*.4f),10); return;
            case "plant": Cast("plant",at); if(sim.zone!=Zone.Finale) Once("plant",sim.owned?"種下南瓜籽了":"發芽了！可是溫室裡一直是春天，長不大",3.6f); return;
            case "grow": Cast("grow",at); Leafy(sim.season%4,at+V.up*.3f,16); return; case "ripe": Cast("ripe",at); Leafy(2,at+V.up*.6f,30); shake=.15f; if(sim.zone!=Zone.Finale) Once("ripe","好大的南瓜！松鼠聞到了",3); return;
            case "wither": Cast("wither",at); if(sim.zone!=Zone.Finale) Tell("還沒結瓜就入冬，枯回種子了。從春天再來一次",3.4f); return;
            case "crack": Cast("crack",at); Leafy(2,at+V.up*.8f,50); PaintedStage.Burst(stage.sparkle,World(at+V.up),30); Tell("松鼠把南瓜啃開，裡面藏著一枝花蕊！",3.2f); return;
            // 山頂
            case "plate": Cast("rumble",at,.8f); return; case "dome": Cast("rumble",at); if(sim.zone==Zone.Peak && who.pos.y>4.8f) Once("dome","融冰流進齒輪，圓頂打開了",3); return;
            // 紫霧
            case "sneeze": Cast("sneeze",at); PaintedStage.Burst(folk.trailFog,World(at+V.up),14); return; case "boo": Cast("boo",at); fogFlash=.6f; return; case "safe": sound.Play("tick",.7f); return;
            case "frozen": Cast("frozen",at); PaintedStage.Burst(stage.shards,World(at+V.up*.5f),50); shake=.3f; Tell("凍住了！趁牠動不了，用春天的融冰沖牠",3.4f); return; case "shake": Cast("boo",at); Tell("牠抖掉冰塊了。等牠飄在水上，再凍一次",3); return;
            case "trample": Cast("wither",at); Tell("南瓜苗被霧踩扁了，種子還在。換季可以把牠推開",3.4f); return;
            case "coat1": case "coat2": case "coat3": sound.Play("coat"); folk.Shed(); shake=.5f; punch=.9f; PaintedStage.Burst(folk.trailFog,World(at+V.up*.6f),60); PaintedStage.Burst(stage.sparkle,World(at+V.up),50); if(cue=="coat1") PaintedStage.Burst(stage.splash,World(at),70); if(cue=="coat2") Leafy(2,at+V.up,120); if(cue=="coat3") for(int k=0;k<4;k++) Leafy(k,at+V.up,50); return;
            case "stage1": Chat("牠躲到池塘上了！","牠穿著你現在的季節。等牠飄在水上，換到冬天。"); return;
            case "stage2": Chat("外套掉了一件！牠跑去抱住櫻花樹。","那邊有塊南瓜田。種一顆大的，轟走牠！"); return;
            case "stage3": Chat("剩最後一層，牠學會跟著你一起換季了。","把燈籠放在樹旁邊，再轉到別的季節看看。"); return;
            case "bloom": StartCoroutine(Bloom()); return;
        }
        if(cue.StartsWith("gate")) { if(cue=="gate3") return; Cast("gate",at); int g=cue[4]-'0'; if((at-who.pos).magnitude<40) PaintedStage.Burst(stage.sparkle,World(at+V.up*1.4f),30); return; }
        if(cue.StartsWith("enter")) { Enter((Zone)(cue[5]-'0')); return; }
        if(cue.StartsWith("press")) { sound.Play("press"); PaintedStage.Burst(stage.sparkle,World(at),24); Tell($"收進押花冊：{Flowers[cue[5]-'0']}（{sim.Pressed}/{GardenSim.Presses}）",2.8f); return; }
        if(cue.StartsWith("got")) { Got(cue[3]-'0',at); return; } if(cue.StartsWith("set")) Slotted(cue[3]-'0');
    }
    static readonly string[] Flowers={"夏天的睡蓮","秋天的楓葉","冬天的雪花草","春天的櫻花","冬天的山茶","春天的蒲公英","夏天的牽牛花","秋天的銀杏"};

    void Enter(Zone z)
    {
        switch(z)
        {
            case Zone.Valley: if(told.Add("z1")) { hud.Title("水車溪谷","上游的瀑布只滴得出一點水",3.4f); Chat("水車好久沒轉了，磨坊的門也打不開。","水的力氣要先存起來。冬天最會存東西。"); } break;
            case Zone.Grove: if(told.Add("z2")) { hud.Title("霧竹林","雪一重，竹子就彎腰",3.4f); Chat("圍籬那頭有間溫室，門從裡面閂住了。","竹子被雪壓彎的時候，梢頭剛好有個籃子……"); } break;
            case Zone.Peak: if(told.Add("z3")) { hud.Title("觀星台","最後一枝花蕊在圓頂裡",3.4f); Chat("上面的石板要很重才壓得住。","雪人很重。可是一換季，他就融化了。"); } break;
            case Zone.Finale: hud.Title("櫻花樹下","紫霧追進園子了",3.0f); break;
        }
    }
    void Got(int id,V at)
    {
        hud.Item(id,1); sound.Play(id<4?"petal":"stamen",1); PaintedStage.Burst(stage.sparkle,World(at),30); dial.Bump(); punch=.5f;
        if(id<4) Tell(sim.Held==4-sim.Petals && sim.Petals+sim.Held==4?"四片花瓣到齊了！帶回櫻花樹":$"找到{SeasonClock.Names[id]}之花瓣！帶回櫻花樹旁的石座",3.4f); else if(id<6) Tell("找到一枝花蕊！帶回櫻花樹",3.2f);
        else { sound.Play("awake"); shake=.8f; scene=2.7f; Chat("紫、紫霧醒了！走後面，快跟我跑！"); }
    }
    void Slotted(int id)
    {
        hud.Item(id,2); sound.Play("slot",1); punch=.7f; PaintedStage.Burst(stage.sparkle,World(sim.items[id].slot),30); Leafy(id<4?id:0,Tree+V.up*4.6f,60); if(id==6) return;
        bool more=false; foreach(var t in sim.items) more|=t.state==Treasure.State.Flying; if(more) return;
        if(sim.Solved(2)) OnceChat("north","花瓣和花蕊只差一枝了。","北邊的山門開了，沿著坡道上觀星台。"); else if(sim.Petals>=2) { if(!OnceChat("east","東邊的門也開了，走進去是竹林。")) Tell(Left(),3.4f); else if(told.Add("west")) lines.Enqueue(("阿鷺：西邊的門通往溪谷，兩邊都有一枝花蕊。",4)); } else if(!OnceChat("west","枝頭開花了！西邊的門也開了，那邊是溪谷。")) Tell(Left(),3.4f);
    }
    string Left() { int p=4-sim.Petals, s=2-sim.Set(4,6); return "還差"+(p>0?$" {p} 片花瓣":"")+(p>0 && s>0?"、":"")+(s>0?$" {s} 枝花蕊":""); }

    // ---------------------------------------------------------------- 開場與結尾
    IEnumerator Intro()
    {
        mode=Mode.Intro; bool titled=false; float span=resumed || Drill.On?1.0f:4.2f; V b=who.Head, a=resumed?b+V.up*1.2f:new(0,1.75f,-25.2f); if(!resumed) who.yaw=0;
        for(float t=0;t<span;t+=Time.deltaTime)
        {
            var k=Keyboard.current; if(!resumed && t>.6f && k!=null && !LevelPause.Frozen && (k.spaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame || k.digit1Key.wasPressedThisFrame)) t=Mathf.Max(t,3.6f);
            if(!resumed && t>2.2f && !titled && !Drill.On) { titled=true; hud.Title("明園","四季轉盤：跨季紙雕園",3.2f); }
            float s=Mathf.SmoothStep(0,1,t/span); eye.transform.localPosition=V.Lerp(a,b,s); eye.transform.localRotation=Quaternion.Euler(Mathf.Lerp(1.5f,0,s),who.yaw,0); yield return null;
        }
        dial.away=Thumbs.On; mode=Mode.Play; hud.Show(true); lesson=resumed?2:0; if(resumed) { foreach(var t in sim.items) hud.Item(t.id,t.state==Treasure.State.Set?2:t.state==Treasure.State.Held?1:0); foreach(var z in new[]{"west","z1","z2","z3"}) if(sim.Petals>0) told.Add(z); Tell("接著上次的地方繼續",2.6f); }
    }

    IEnumerator Bloom()
    {
        mode=Mode.Bloom; kept=null; hud.Show(false); hud.hud.Say(""); dial.away=true; yield return Wait(.35f);
        if(music) music.Duck(1); sound.Play("bloom",1.1f); var from=eye.transform.localPosition; var turn=eye.transform.localRotation; V to=new(-1.0f,11.8f,-21.5f); var look=Quaternion.LookRotation(new V(0,2.5f,3.5f)-to); bool turned=false, told_=false;
        for(float t=0;t<9.2f;t+=Time.deltaTime)
        {
            float s=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/2.7f)); eye.transform.localPosition=V.Lerp(from,to,s)+new V(Mathf.Sin(t*.35f)*.8f*s,2.2f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/2.7f)),0); eye.transform.localRotation=Quaternion.Slerp(turn,look,Mathf.SmoothStep(0,1,Mathf.Clamp01(t/2.2f)));
            eye.fieldOfView=Mathf.Lerp(66,60,s); stage.haze=Mathf.MoveTowards(stage.haze,0,Time.deltaTime); stage.murk=Mathf.MoveTowards(stage.murk,0,Time.deltaTime); stage.shine=s;
            if(t>1.7f && !turned) { turned=true; sim.placed=false; clock.lamp.r=0; clock.Begin(SeasonClock.All,Tree+V.up); sound.Play("turn_0",.6f); for(int k=0;k<4;k++) Leafy(k,Tree+V.up*(3+k),70); hud.Title("四季同綻","櫻花開了，明園的紫霧散了",4.2f); }
            if(t>6.6f && !told_) { told_=true; hud.Title($"押花冊 {sim.Pressed}/{GardenSim.Presses}",sim.Pressed==GardenSim.Presses?"四季的花都收齊了，阿鷺把這本送給你":"阿鷺：想再來找花的話，我都在",2.6f); }
            if(t>1.9f) { pink=Mathf.MoveTowards(pink,1.7f,Time.deltaTime*1.3f); if(Random.value<Time.deltaTime*7) Leafy(0,Tree+new V(Random.Range(-3f,3f),Random.Range(4f,7f),Random.Range(-3f,3f)),14); if(Random.value<Time.deltaTime*4) PaintedStage.Burst(stage.sparkle,World(new V(Random.Range(-14f,14f),Random.Range(.5f,5f),Random.Range(-10f,14f))),8); }
            yield return null;
        }
        hud.hud.dark=true; yield return Wait(1.0f); if(!finished) { finished=true; done(true); }
    }
    static IEnumerator Wait(float s) { for(float t=0;t<s;t+=Time.deltaTime) yield return null; }

    void Blossom(float dt)
    {
        var v=Vector4.zero; for(int i=0;i<4;i++) { bloom[i].Tick(sim.items[i].state==Treasure.State.Set?1:0,dt,42,6.5f); v[i]=Mathf.Max(0,bloom[i].x); }
        Shader.SetGlobalVector("_GardenBloom",v); Shader.SetGlobalFloat("_GardenPink",pink);
    }

    // ---------------------------------------------------------------- 阿鷺站哪裡、說什麼
    int Next() { int best=-1; float d=1e9f; for(int i=0;i<4;i++) if(!sim.items[i].Got) { float q=(sim.items[i].home-who.pos).sqrMagnitude; if(q<d) { d=q; best=i; } } return best; }
    (V at,V look) Perch()
    {
        var g=sim.ground; V S(string n) => g.Spot(n).At;
        if(sim.zone==Zone.Finale) return (new V(-2.6f,0,-10.2f),sim.fog.stage==2?sim.bed.at:sim.fog.pos);
        if(sim.zone==Zone.Valley) return !sim.milled?who.pos.x<-34?(S("perch1b"),sim.dam.at+V.up*3):(S("perch1"),sim.dam.at+V.up*3):(S("perch1c"),S("heapV"));
        if(sim.zone==Zone.Grove) return who.pos.x<40?(who.pos.z>-3?S("perch2b"):S("perch2"),S("fling")):sim.owned?(S("perch2d"),sim.plot.at):(S("perch2c"),sim.lanternAt);
        if(sim.zone==Zone.Peak) return who.pos.y>4.8f?(S("perch3c"),S("heapP")):who.pos.y>1.6f?(S("perch3b"),sim.plate):(S("perch3"),new V(7.3f,2,32));
        if(sim.Held>0 && sim.AtTree) return (new V(-1.9f,0,-10.4f),Tree+V.up*2);
        return Next() switch{0=>(new V(10.5f,0,-7.4f),new V(13.5f,1.6f,-6)),3=>(new V(-8.3f,0,-.6f),new V(-8.6f,0,4.4f)),2=>(new V(-9.6f,0,-3.2f),new V(-11.9f,0,-1.7f)),1=>(new V(-2.2f,0,-2.1f),new V(-.9f,2.6f,9.2f)),_=>(new V(-1.9f,0,-10.4f),!sim.items[4].Got?new V(-21,1,-10.5f):!sim.items[5].Got?new V(21,1,-6.8f):new V(7.3f,1,21))};
    }
    void Hint()
    {
        string key; string[] s;
        (string,string[]) Say(string k,params string[] t) => (k,t);
        bool kept_=sim.placed && (clock.Lit(sim.plot.at+V.up*.2f) && sim.zone==Zone.Grove && sim.plot.stage<Plot.Ripe || clock.Lit(sim.bed.at+V.up*.2f) && sim.zone==Zone.Finale && sim.fog.stage==2);
        if(kept_) (key,s)=Say("stay","燈籠把這塊田留在"+SeasonClock.Names[clock.lamp.season]+"天了。先按 F 收回來，南瓜才會長"); else if(sim.zone==Zone.Finale) (key,s)=sim.fog.stage switch{1=>sim.fog.frozen>0?Say("f1b","按 1，用春天的大水把牠沖走！"):Say("f1","牠飄在水面上的時候，換到冬天","先轉到別的季節，等牠繞到水面上，再按 4 凍住，接著按 1"),2=>Say("f2","樹旁的田裡種南瓜，照著春、夏、秋長大","在田邊按 E 種下，再依序按 1、2、3。牠靠近就換季推開"),3=>Say("f3","燈籠放在樹旁邊，再轉到別的季節","靠近櫻花樹按 F，然後按任何一個別的季節"),_=>Say("f4","看！櫻花樹！")};
        else if(sim.zone==Zone.Chase) (key,s)=who.pos.z>52 && who.pos.x>-9?Say("c1","前面的落葉牆，秋風吹得走。按 3"):who.pos.z>45?Say("c2","溪水要結冰才過得去。按 4"):who.pos.z>35 && who.pos.y>4?Say("c3","夏天的大葉子會搭成橋。按 2"):who.pos.z>31?Say("c4","牆上有枯藤，按 1 等它長出來"):Say("c5","一路往下跑就到園子了！");
        else if(sim.Held>0 && sim.zone!=Zone.Home) (key,s)=Say("home",sim.zone==Zone.Grove && sim.bolted?"從圍籬的門出去，把門閂拉開":"把找到的東西帶回櫻花樹吧","櫻花樹在園子正中間。迷路就按 R 回到這一區的入口");
        else if(sim.zone==Zone.Valley) (key,s)=!sim.milled?Say("v1","水的力氣要先存起來。冬天最會存東西","先按 4，等瀑布的冰堆滿，再按 1 讓它一次融掉"):Say("v2","樹下的落葉堆太鬆。要是蓋上一層雪……","走上磨坊後面的平台，按 3 等落葉堆高，再按 4");
        else if(sim.zone==Zone.Grove) (key,s)=who.pos.x<40?Say("g1","雪會把竹子壓彎。彎下來的時候，站上去看看","按 4，走到竹林北邊站進籃子，再按 1 彈過圍籬"):sim.plot.stage==Plot.Empty?Say("g2","那塊田空著呢。旁邊有南瓜籽","走到田邊按 E 種下去"):!sim.owned?Say("g3","溫室裡永遠是春天，芽長不大。都是那盞燈的關係","把架子上的燈籠拿下來，外面的季節就進得來"):Say("g4","春天發芽、夏天爬藤、秋天結瓜","照 1、2、3 的順序轉，每一季等它長好。入冬會枯掉");
        else if(sim.zone==Zone.Peak) (key,s)=who.pos.y<4.8f?sim.stone.open>.5f && who.pos.z<44?Say("p1b","門開著，可是換到春天雪人就化了。燈籠可以留住一小塊冬天","在石板旁按 F 放下燈籠，再按 1，門裡的藤階就長出來"):Say("p1","讓雪人站上石板，門就會開","按 4，雪人會跟著你走。帶他到右邊的石板"):!sim.heapP.Firm?Say("p2","這裡也有落葉堆，跟溪谷那次一樣","收回燈籠，按 3 等落葉堆高，再按 4 蓋雪"):Say("p3","圓頂的齒輪凍住了，要融冰才會轉。可是雪坡也會融……","把燈籠放在雪坡下面，再按 1");
        else if(sim.Held>0 && sim.AtTree) (key,s)=Say("tree","把東西放上櫻花樹吧。按 E");
        else (key,s)=Next() switch
        {
            0=>Say("h0","岩壁上的枯藤還留著花苞呢","到了春天，花苞會撐成一階一階的葉子。按 1 再爬"),
            3=>Say("h3","冰裡凍著一片大荷葉。夏天它會長得好高","冬天踩著冰，站到岩柱旁的大荷葉上，再按 2"),
            2=>!sim.scale.blown?Say("h2","石門的繩子，另一頭埋在落葉堆裡","按 3，讓秋風把落葉吹開"):Say("h2b","石碗一重，門就升起來。可是你一走開……","雪也有重量。按 4，讓雪積滿石碗"),
            1=>Say("h1","亭子裡的屏風，畫的就是上屋頂的路","冬天走冰站上亭子西邊的荷葉，按 2 升上屋簷，再按 1 爬藤"),
            _=>!sim.items[4].Got?Say("w","西邊的門開著，溪谷裡有一枝花蕊"):!sim.items[5].Got?Say("e","東邊的門開著，竹林後面有間溫室"):Say("n","北邊的山門開著，最後一枝花蕊在觀星台"),
        };
        helps++; if(key!=askedFor) { askedFor=key; asked=0; } Chat(s[Mathf.Min(asked++,s.Length-1)]);
    }

    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => finished;
    bool ILevel.Cleared => mode==Mode.Bloom;
    string ILevel.LeaveNote => "再進來會從這裡接著玩";
    string ILevel.Here => sim.zone switch{ Zone.Home=>"櫻花樹旁", Zone.Valley=>"水車溪谷", Zone.Grove=>"霧竹林", Zone.Peak=>"觀星台", Zone.Chase=>"後山", _=>"櫻花樹下" };
    /// 站在普通的地面上才記位置；葉子、冰和會動的東西上面，回來時不一定還在。
    void ILevel.Keep() { if(mode!=Mode.Play) return; kept=sim.Save(); if(sim.zone<Zone.Chase && who.grounded && who.floor is Floor.Land or Floor.Stone && who.on==null) keptSpot=new[]{who.pos.x,who.pos.y,who.pos.z,who.yaw}; }
    float ILevel.Runway => sim!=null && sim.zone==Zone.Chase?.9f:0;
    void ILevel.Leave() { bool won=((ILevel)this).Cleared; if(!won && mode==Mode.Play) kept=sim.Save(); finished=true; done(won); }
    (int,int) IKeepsake.Gathered => (sim.Pressed,GardenSim.Presses); bool IKeepsake.Feat => !hugged;

    // ---------------------------------------------------------------- 觸控：左手走路，右手滑動轉頭；四季是右下的一個轉盤，要哪一季就按哪一格
    /// 放寬：紫霧追得慢一點。
    static float Calmer => Thumbs.Pick(1,.82f); static SeasonGardenGame me;
    string Doing => mode!=Mode.Play || scene>0?null:sim.prompt switch{Prompt.Offer=>"放上去",Prompt.Plant=>"種下",Prompt.Lantern=>"拿燈籠",Prompt.Bolt=>"拉門閂",Prompt.BoltShut=>null,_=>NearHeron && sim.zone<Zone.Chase?"問阿鷺":null};
    static ThumbPlan.Button Quarter(int s,Key key) => ThumbPlan.Button.Bare(key,GardenHud.Seasons[s].x,GardenHud.Seasons[s].y,GardenHud.SeasonSize);
    static readonly ThumbPlan hands=new() { pad=ThumbPlan.Pad.Stick, look=true, buttons=new ThumbPlan.Button[]{ Quarter(0,Key.Digit1), Quarter(1,Key.Digit2), Quarter(2,Key.Digit3), Quarter(3,Key.Digit4), new("跳",Key.Space,342,98,118),
        new(() => me?me.Doing:null,Key.E,342,238,126), new ThumbPlan.Button(() => me && me.sim.owned && me.scene<=0?me.sim.placed?"收燈籠":"放燈籠":null,Key.F,112,354,124).Quiet, new("阿鷺",Key.H,62,590,84), new("重來",Key.R,158,590,84) } }, skip=new() { tap=Key.Space };
    ThumbPlan IThumbs.Thumbs { get { me=this; return finished || mode==Mode.Bloom?null:mode==Mode.Intro?skip:hands; } }
    /// 說明與阿鷺的話裡的鍵盤，在觸控時換成轉盤和按鈕的說法。
    static string Touch(string s)
    {
        if(!Thumbs.On) return s; s=s.Replace("依序按 1、2、3","依序轉到春、夏、秋").Replace("照 1、2、3 的順序","照春、夏、秋的順序").Replace("再按 F 收回來","再按一次收回來").Replace("在石板旁按 F 放下燈籠","在石板旁放下燈籠").Replace("按 F","按「放燈籠」").Replace("先按「放燈籠」收回來","先按「收燈籠」").Replace("。按 E","").Replace("按 E ","").Replace("按 H 問阿鷺","按「阿鷺」").Replace("按 R ","按「重來」");
        for(int i=0;i<4;i++) s=s.Replace($"按 {i+1}",$"轉到{SeasonClock.Names[i]}天"); return s;
    }

    // ---------------------------------------------------------------- 每一格：按鍵先收好，再用固定的小步推進規則
    void Update()
    {
        float dt=Mathf.Min(Time.deltaTime,.10f); var k=Keyboard.current; if(k==null || finished) return; time+=dt; var mouse=Mouse.current; bool play=mode==Mode.Play;
        if(play)
        {
            var look=scene>0?Vector2.zero:mouse?.delta.ReadValue()??Vector2.zero; who.yaw+=look.x*.11f; who.pitch=Mathf.Clamp(who.pitch-look.y*.11f,-75,75); var i=new GardenInput{season=-1,move=new Vector2(k.dKey.ReadValue()-k.aKey.ReadValue()+k.rightArrowKey.ReadValue()-k.leftArrowKey.ReadValue(),k.wKey.ReadValue()-k.sKey.ReadValue()+k.upArrowKey.ReadValue()-k.downArrowKey.ReadValue())}; if(Thumbs.On) i.move=Thumbs.Walk;
            if(k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) i.season=0; if(k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) i.season=1; if(k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) i.season=2; if(k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame) i.season=3;
            float wheel=mouse?.scroll.ReadValue().y??0; if(i.season<0 && Mathf.Abs(wheel)>.01f && sim.wait<=Mathf.Max(0,sim.cool-.18f)) i.season=((sim.queued>=0?sim.queued:sim.season)+(wheel>0?1:3))%4;
            i.jump=k.spaceKey.wasPressedThisFrame; i.lamp=k.fKey.wasPressedThisFrame; i.restart=k.rKey.wasPressedThisFrame; bool use=k.eKey.wasPressedThisFrame || mouse?.leftButton.wasPressedThisFrame==true, bird=NearHeron; i.use=use; if(k.hKey.wasPressedThisFrame || use && bird && sim.prompt==Prompt.None) Hint(); idle=i.move.sqrMagnitude>.01f?0:idle+dt;
            if(scene>0) Awake_(dt,ref i);
            // 這一格沒跑到任何一步時，按鍵留到下一格
            i.jump|=keysHeld.jump; i.lamp|=keysHeld.lamp; i.restart|=keysHeld.restart; i.use|=keysHeld.use; if(i.season<0 && keysHeld.jump|keysHeld.lamp|keysHeld.use|keysHeld.restart|keysHeld.season>0) i.season=keysHeld.season-1; ahead+=dt; keysHeld=new GardenInput{jump=i.jump,lamp=i.lamp,restart=i.restart,use=i.use,season=i.season+1};
            if(scene>0) { ahead=0; keysHeld=default; before=who.pos; } while(ahead>=GardenSim.Step && mode==Mode.Play && scene<=0) { ahead-=GardenSim.Step; before=who.pos; sim.Tick(i); i.jump=i.lamp=i.restart=i.use=false; i.season=-1; keysHeld=default; }
        }
        else clock.Tick(dt);
        float mix=Mathf.Clamp01(ahead/GardenSim.Step); var pos=(who.pos-before).sqrMagnitude<.5f?V.Lerp(before,who.pos,mix):who.pos; shake=Mathf.MoveTowards(shake,0,dt*1.4f); if(play) { var jolt=new V(Mathf.PerlinNoise(time*21,0)-.5f,Mathf.PerlinNoise(0,time*23)-.5f,0)*(shake*.16f); eye.transform.localPosition=pos+(who.Head-who.pos)+Quaternion.Euler(0,who.yaw,0)*jolt; eye.transform.localRotation=Quaternion.Euler(who.pitch+jolt.y*18,who.yaw+jolt.x*18,jolt.x*14); }
        var head=eye.transform.localPosition; yard.Tick(dt,time); yard.Cull(head); folk.Tick(dt,time,head,play); foreach(var s in yard.vines) {} Sprout();
        punch=Mathf.MoveTowards(punch,0,dt*2.6f); float fast=who.Flying?10:0; whiff=Mathf.Lerp(whiff,fast,1-Mathf.Exp(-6*dt)); if(mode!=Mode.Bloom) eye.fieldOfView=66+7*Mathf.Sin(Mathf.PI*punch*punch)+whiff;
        V hand=transform.InverseTransformPoint(dial.Tip); foreach(var t in yard.items) t.Tick(dt,time,hand); Blossom(dt); hud.Under(who.sink>0?Mathf.Clamp01((.55f-who.sink)*4):0); fogFlash=Mathf.MoveTowards(fogFlash,0,dt*1.5f); float close=play && sim.zone==Zone.Chase && scene<=0?.42f*Mathf.Clamp01((6-sim.fog.gap)/5):0; hud.Violet(Mathf.Max(fogFlash,close));
        if(play) { bool dark=sim.zone>=Zone.Chase; stage.haze=Mathf.MoveTowards(stage.haze,1-sim.Placed/7f,dt*.3f); stage.murk=Mathf.MoveTowards(stage.murk,dark?sim.fog.stage<4?.75f:0:0,dt*.5f); Birds(dt,head); Speak(dt); hud.Press(sim.Pressed,GardenSim.Presses); hud.Lamp(!sim.owned?-1:sim.placed?1:0,clock.lamp.season); hud.Dial(sim.queued>=0?sim.queued:sim.season,dt); if(music) music.Duck(dark?1:.8f); }
        heron.Tick(dt,time,head,mode==Mode.Bloom); dial.Tick(dt,who.stride,Mathf.DeltaAngle(lastYaw,who.yaw)); lastYaw=who.yaw; stage.Tick(dt,eye.transform.position); sound.Mood(clock.Lit(who.pos+V.up*.5f)?clock.lamp.season:clock.to,Water(),sim.zone==Zone.Chase || sim.zone==Zone.Finale && sim.fog.stage<4?Mathf.Clamp01(1.3f-(sim.fog.pos-who.pos).magnitude/16):0,dt); hud.Tick(dt);
    }
    /// 紫霧醒來的兩秒多：時間停住，鏡頭先看牠從望遠鏡冒出來，再轉向後門。
    void Awake_(float dt,ref GardenInput i)
    {
        if(scene>1 && scene-dt<=1) hud.Title("快跑！","換季會讓紫霧打噴嚏",3.2f); scene-=dt; i=new GardenInput{season=-1}; var d=scene>1.0f?PurpleFog.Birth+V.up*.9f-who.Head:new V(-3,-.1f,.3f); float yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg, pitch=-Mathf.Atan2(d.y,Mathf.Sqrt(d.x*d.x+d.z*d.z))*Mathf.Rad2Deg, k=1-Mathf.Exp(-(scene>1.0f?7:9)*dt); who.yaw+=Mathf.DeltaAngle(who.yaw,yaw)*k; who.pitch=Mathf.Lerp(who.pitch,Mathf.Clamp(pitch,-70,40),k); if(scene<=0) scene=0;
    }
    float Water() { float a=sim.zone==Zone.Valley?1-Mathf.Clamp01(((sim.dam.at-who.pos).magnitude-4)/22):sim.zone==Zone.Home?1-Mathf.Clamp01(((new V(-3,1,16.6f)-who.pos).magnitude-3)/16):0; return clock.to==3?0:a*(sim.zone==Zone.Valley?.7f+.6f*sim.dam.rush:.6f); }
    void Sprout() { foreach(var s in new[]{sim.cliff,sim.tower,sim.crag,sim.ridge,sim.span}) { foreach(var p in s.fresh) { var at=new V(p.x,p.top,p.z); if((at-who.pos).magnitude>24) continue; Leafy(s.season,at,6); if(time-sproutAt>.05f) { sproutAt=time; Cast("sprout_"+Mathf.Clamp((int)((p.top-s.pads[0].top)*1.3f),0,5),at); } } s.fresh.Clear(); } }

    void Birds(float dt,V head)
    {
        if(sim.zone==Zone.Chase) { var f=sim.fog; float m=Mathf.Min(f.mine+4.6f,f.length); V to=Footing(m); heron.Run(to,head,dt,Dry(heron.At,out _)); if(f.gap<4 && sayClock<=0 && lines.Count==0 && told.Add("near"+f.safe+sim.caught)) Tell("阿鷺：在你後面！換季嚇牠！",1.8f); return; }
        var (at,look)=Perch(); heron.Want(at,look,head,transform.InverseTransformDirection(eye.transform.forward),heron.running);
    }
    /// 這一點腳下有沒有地；斷谷和溪水上沒有。
    bool Dry(V p,out float top) => sim.ground.Under(p,p.y+1.2f,out top,out _,out _)!=Floor.None && Mathf.Abs(top-p.y)<1.3f;
    /// 阿鷺在小路上領先玩家的位置。前面剛好是斷谷或溪水，就站到對岸等。
    V Footing(float m)
    {
        var f=sim.fog; V at=default; for(float a=m;a<=f.length;a+=.4f) { at=f.On(a)+new V(.9f,0,0); if(Dry(at,out float top)) { at.y=top; return at; } }
        return at;
    }
    bool NearHeron { get { var d=heron.At+V.up*.8f-who.Head; return d.magnitude<2.7f && V.Angle(transform.InverseTransformDirection(eye.transform.forward),d)<34; } }

    void Speak(float dt)
    {
        if(mode!=Mode.Play) return; sayClock-=dt; if(sayClock<=0 && lines.Count>0) { var (t,s)=lines.Dequeue(); said=t; sayClock=s; }
        string tip=sim.prompt switch{Prompt.Offer=>"按 E 放上櫻花樹",Prompt.Plant=>"按 E 種下南瓜籽",Prompt.Lantern=>"按 E 拿起燈籠",Prompt.Bolt=>"按 E 拉開門閂",Prompt.BoltShut=>"門閂在另一邊",_=>""}; bool act=tip!="" && sim.prompt!=Prompt.BoltShut; if(tip=="" && NearHeron && sim.zone<Zone.Chase) tip="按 E 問阿鷺";
        if(Thumbs.On) tip=Touch(tip); if(lesson==0) tip=Thumbs.Say("按 1，把冬天轉成春天","按轉盤上的「春」，把冬天轉成春天"); else if(tip=="" && sayClock<=0 && lesson==1) { lesson=2; Tell("找回四片花瓣，放回左前方的櫻花樹",5); } else if(tip=="" && sayClock<=0 && idle>22) tip=Thumbs.Say("卡住了嗎？按 H 問阿鷺","卡住了嗎？按右上角的「阿鷺」");
        hud.hud.Say(sayClock>0 && lesson>0 && !act?said:tip);
    }

    void OnDestroy() { if(music) music.Duck(1); }
}
}
