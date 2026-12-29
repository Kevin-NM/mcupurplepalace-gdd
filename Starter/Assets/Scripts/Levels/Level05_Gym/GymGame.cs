using System;
using System.Collections;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;

namespace MingChuan.Level05_Gym
{
/// 05 R 體育館《地板是紫霧》。整座體育館的地板變成紫霧，小熊踩著器材，從更衣室一路跳到看台，最後甩開大浪灌進大籃框。
/// 七個區，每區一面旗子；掉下去回到最近的旗子，拿到的東西都留著。中途離開，同一次遊戲裡會從那面旗子接著玩。
public sealed partial class GymGame : MonoBehaviour, ILevel, IKeepsake, IThumbs
{
    // 觸控：左手搖桿，右手跳與翻滾（空中變墜擊）。放寬的數字都在 GymSim.touch
    static GymGame me;
    static readonly ThumbPlan hands=new(){ pad=ThumbPlan.Pad.Stick, buttons=new[]
    {
        new ThumbPlan.Button("跳",Key.Space,120,122,168), new ThumbPlan.Button(() => me?me.sim.grounded || me.sim.move==Move.Hang?"翻滾":"墜擊":null,Key.LeftShift,294,104,122).Quiet,
        new ThumbPlan.Button(() => me && me.mode==Mode.Play && me.sim.Stuck?"帶我過去":null,Key.H,170,300,140), new ThumbPlan.Button("回旗子",Key.R,-60,548,92)
    }}, choose=new(){ pointer=true }, skip=new(){ tap=Key.Space };
    ThumbPlan IThumbs.Thumbs => finished || sim==null?null:mode switch { Mode.Choose=>choose, Mode.Intro=>skip, Mode.Outro=>null, _=>hands };
    /// 提示裡的按鍵換成觸控的說法。
    static string Told(string s) => !Thumbs.On?s:s.Replace("空白鍵跳，","按「跳」，").Replace("空白鍵","「跳」").Replace("按 Shift 墜擊","按「墜擊」").Replace("按 Shift 翻滾","按「翻滾」");
    internal enum Mode { Intro, Choose, Play, Sunk, Outro }
    /// 困難版：第一次淨化之後才選得到。地圖、器材、手感都是同一份，只差 GymSim.easy。
    [Kept] static bool keptHard; internal static bool straight; bool unlocked; internal int choice;     // straight：測試用，不問難度
    [Kept] static int keptFlag, keptFalls; [Kept] static bool[] keptCoins, keptStars; [Kept] static float keptTime; [Kept] static float[] keptSpot; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { keptFlag=keptFalls=0; keptTime=0; keptHard=false; keptCoins=keptStars=null; }
    Action<bool> done; internal GymSim sim; internal GymHall hall; internal GymHud hud; internal SoundBoard sound; PalaceMusic music; internal Mode mode; internal bool finished; internal static Func<Pad> Driver;     // 測試用：不是 null 就由它決定操作
    float owed, sayLeft, clock, lastCoin=-9; string saying; int climb; readonly System.Collections.Generic.HashSet<string> told=new(); bool holding, fading;
    static readonly string[] Lines={"把這裡當遊樂場，就是別踩到地板","球會滾，籃框是拿來穿過去的","每跳一次，紅墊藍墊就翻一次面","從頭上踩扁三顆壺鈴，橋就會放下來","浮板會沉，別在上面聊天","穿上羽球，按住空白鍵慢慢飄","紫霧追上來了，一路跑到大籃框！"};

    public void Begin(Action<bool> finish)
    {
        done=finish; me=this; var layout=JsonUtility.FromJson<GymLayout>(Resources.Load<TextAsset>("GymLayout").text); if(Free.On) keptFlag=Free.Num("from",0); sim=new GymSim(layout){easy=!keptHard,touch=Thumbs.On,gear=Free.Times("pace"),tide=Free.Times("wave"),foe=Free.Times("foe"),calm=Free.Safe}; var zone=MingChuan.CampusCore.CampusZoneRegistry.Instance; unlocked=zone && zone.Get(MingChuan.CampusCore.ZoneId.Gym).state==MingChuan.CampusCore.ZoneState.Purified; if(keptCoins!=null) { Array.Copy(keptCoins,sim.coins,sim.coins.Length); Array.Copy(keptStars,sim.stars,3); foreach(bool b in keptCoins) if(b) sim.coinCount++; foreach(bool b in keptStars) if(b) sim.starCount++; } sim.falls=keptFalls; sim.clock=keptTime; if(keptFlag>3) sim.beaten=3; sim.Reset(keptFlag); sim.frozen=true;
        sound=SoundBoard.Open(transform,"Gym"); hall=gameObject.AddComponent<GymHall>(); hall.Build(sim); hall.bear.step=Step; hud=new GameObject("Gym HUD",typeof(RectTransform)).AddComponent<GymHud>(); hud.transform.SetParent(transform,false); hud.Build(Thumbs.Say("WASD／方向鍵 跑　空白鍵 跳　Shift 翻滾、空中墜擊　R 回旗子　Esc 暫停",""));
        music=FindFirstObjectByType<PalaceMusic>(); Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false; sound.Bed("hall",1); StartCoroutine(Intro());
    }

    // ---------------------------------------------------------------- 開場
    static IEnumerator Wait(float s) { for(float t=0;t<s;t+=Time.deltaTime) yield return null; }
    static bool Skip() { var k=Keyboard.current; return k!=null && !LevelPause.Frozen && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame); }
    IEnumerator Intro()
    {
        mode=Mode.Intro; hud.Play(false); if(Drill.On) { hall.Snap(); hall.Release(); yield return Wait(.3f); Start_(); yield break; } if(unlocked && !straight) yield return Choose();
        mode=Mode.Intro; if(sim.flag==0)
        {
            // 先看終點的大籃框，再掠過擂台與泳池，最後落在更衣室的小熊身上
            var f=sim.map.final; hud.Title(keptHard?"R 體育館　困難版":"R 體育館","地板是紫霧：踩著器材跳到大籃框",keptHard?GymHud.Red:GymHud.Violet,3.4f); hall.Shot(new V(f.x,f.y+1.5f,f.z),22,14,24,2); hall.Cut(); bool skip=false; for(float t=0;t<1.9f && !skip;t+=Time.deltaTime) { hall.Shot(new V(f.x-2.4f*t,f.y+1.2f,f.z),22+t*2,14+t*3,24-t*4,30); skip=t>.4f && Skip(); yield return null; }
            for(float t=0;t<2.1f && !skip;t+=Time.deltaTime) { float k=Mathf.SmoothStep(0,1,t/2.1f); hall.Shot(V.Lerp(new V(60,16,70),new V(sim.x,sim.y+4,sim.z+6),k),Mathf.Lerp(34,18,k),Mathf.Lerp(33,35,k),Mathf.Lerp(8,24,k),30); if(t==0) hall.Cut(); skip=Skip(); yield return null; }
        }
        hall.Snap(); hall.Release(); Start_();
    }
    /// 淨化過再進來：每次都能選一般或困難。左右（或 A、D）換，空白鍵或 Enter 確定。
    IEnumerator Choose()
    {
        mode=Mode.Choose; var f=sim.map.final; hall.Shot(new V(f.x,f.y+1.5f,f.z),22,14,24,2); hall.Cut(); choice=keptHard?1:0; hud.Kept(sim.flag>0?choice:-1,sim.flag+1,sim.map.flags[sim.flag].name); hud.Choice(true,choice); yield return null;
        while(true)
        {
            hall.Shot(new V(f.x,f.y+1.5f,f.z),22+6*Mathf.Sin(Time.time*.25f),14,24,2); var k=Keyboard.current; if(k!=null && !LevelPause.Frozen)
            {
                int to=k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame?0:k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame?1:choice; if(to!=choice) { choice=to; sound.Play("flip"); hud.Choice(true,choice); }
                if(Thumbs.On && Mouse.current is { } m && m.leftButton.wasPressedThisFrame) { int hit=hud.Hit(m.position.ReadValue()); if(hit>=0) { choice=hit; hud.Choice(true,hit); break; } }
                if(k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) break;
            }
            yield return null;
        }
        if((choice==1)!=keptHard)
        {
            // 換一種難度就從頭開始；選同一種會接著上次的旗子
            Forget(); keptHard=choice==1; Array.Clear(sim.coins,0,sim.coins.Length); Array.Clear(sim.stars,0,sim.stars.Length); sim.coinCount=sim.starCount=sim.falls=sim.streak=sim.beaten=0; sim.clock=0; sim.easy=!keptHard; if(Free.On) { keptFlag=Free.Num("from",0); if(keptFlag>3) sim.beaten=3; } sim.Reset(keptFlag);
        }
        sim.frozen=true; hud.Choice(false,0); sound.Play("whistle"); yield return null;
    }
    void Start_() { if(keptSpot!=null && !Drill.On) { (sim.x,sim.y,sim.z,sim.face)=(keptSpot[0],keptSpot[1],keptSpot[2],keptSpot[3]); sim.wasX=sim.x; sim.wasY=sim.y; sim.wasZ=sim.z; hall.Snap(); } keptSpot=null; sim.frozen=false; mode=Mode.Play; clock=0; if(!Drill.On) { hud.Play(true); hud.Status(sim); Banner(); } sound.Play("whistle"); }
    void Banner() => hud.Title($"{sim.flag+1}　{sim.map.flags[sim.flag].name}",Told(Lines[sim.flag]),GymHud.Tint(sim.flag),2.4f);

    // ---------------------------------------------------------------- 規則那邊發生的事，變成畫面與聲音
    float Pan(float x) => Mathf.Clamp((x-sim.x)*.05f,-.6f,.6f);
    string Ground { get { int g=sim.ground; if(g<0) return "wood"; string s=sim.map.blocks[g].skin; return s switch{"locker_floor" or "locker_floor2" or "tiles" or "step" or "board" => "tile","locker_row" or "locker_box" or "locker_lift" or "drawer_wall" => "metal","court" or "court_round" or "court_alley" or "stand" or "corner" or "bridge" or "bench" or "beam" => "wood",_=>"mat"}; } }
    void Step() => sound.Play("step_"+Ground,sim.dashing?1:.8f);
    V At(GymEvent e) => hall.transform.TransformPoint(new V(e.x,e.y,e.z));
    /// 大字出來時，上面的標題先讓開，兩個不會疊在一起。
    void Shout(string text,Color color,float seconds) { hud.Title(null,null,default,0); hud.hud.Shout(text,color,seconds); }
    void Cheer(float a) { hall.cheer=Mathf.Max(hall.cheer,a); if(a>=.6f) sound.Play("cheer",a); }
    void News()
    {
        for(int i=0;i<sim.news.Count;i++)
        {
            var e=sim.news[i]; hall.bear.News(e); float pan=Pan(e.x), near=Mathf.Clamp01(1.25f-(new Vector2(e.x-sim.x,e.z-sim.z)).magnitude/26); switch(e.what)
            {
                case GymNews.Jump: leapFrom=e.y; leapTop=e.y; sound.Play("jump"); PaintedStage.Burst(hall.dust,At(e),3); break; case GymNews.High: highs++; sound.Play("high"); PaintedStage.Burst(hall.dust,At(e),8); break; case GymNews.Long: longs++; sound.Play("long"); PaintedStage.Burst(hall.dust,At(e),6); break;
                case GymNews.Land: Leapt(); sound.Play("land_"+Ground,Mathf.Clamp(e.power*.06f,.35f,1)); if(e.power>9) PaintedStage.Burst(hall.dust,At(e),Mathf.Min(8,(int)(e.power*.5f))); hall.Kick(e.id,e.power*.05f); break;
                case GymNews.Roll: rolls++; sound.Play("roll"); PaintedStage.Burst(hall.dust,At(e),5); break; case GymNews.Pound: sound.Play("pound"); break; case GymNews.Slam: sound.Play("slam"); hall.kick=.5f; PaintedStage.Burst(hall.dust,At(e),16); hall.Kick(e.id,1); break; case GymNews.Skid: sound.Play("skid"); PaintedStage.Burst(hall.dust,At(e),4); break;
                case GymNews.Spring: sound.Play(sim.map.blocks[e.id].skin=="board"?"board":"spring"); hall.Kick(e.id,1); PaintedStage.Burst(hall.sparks,At(e),5); break; case GymNews.Super: sound.Play("super"); hall.Kick(e.id,1); hall.kick=.4f; PaintedStage.Burst(hall.sparks,At(e),16); Cheer(.7f); break;
                case GymNews.Grab: sound.Play("grab"); break; case GymNews.Swing: sound.Play("swing"); break; case GymNews.Float: sound.Play("float"); PaintedStage.Burst(hall.leaves,At(e)+V.up,3); break;
                case GymNews.Suit: sound.Play("suit"); PaintedStage.Burst(hall.leaves,At(e)+V.up,16); break; case GymNews.SuitLost: sound.Play("suitlost"); sound.Play("hurt",.7f); PaintedStage.Burst(hall.leaves,At(e)+V.up,24); hall.kick=.5f; break;
                case GymNews.Coin: climb=Time.time-lastCoin<1.1f?Mathf.Min(climb+1,7):0; lastCoin=Time.time; sound.Play("medal_"+climb,1,pan); PaintedStage.Burst(hall.sparks,At(e),4); if(sim.coinCount==sim.coins.Length) { Shout("全拿了！",GymHud.Orange,1.6f); Cheer(1); } break;
                case GymNews.Star: sound.Play("star"); hud.Star(e.id); PaintedStage.Burst(hall.sparks,At(e),30); Shout($"綠星 {sim.starCount}／3",GymHall.Green,1.5f); Cheer(1); break;
                case GymNews.Hoop: sound.Play("hoop"); hall.Net(e.id); PaintedStage.Burst(hall.sparks,At(e),14); Cheer(.8f); break; case GymNews.Hoops: Shout("全中！",GymHud.Orange,1.4f); PaintedStage.Burst(hall.confetti,At(e)+V.up*2,40); sim.hp=GymSim.Health; Cheer(1); break;
                case GymNews.Flag: sound.Play("flag"); hall.Raise(e.id); PaintedStage.Burst(hall.confetti,hall.Pole(e.id),26); Cheer(.8f); keptFlag=sim.flag; Keep(); Banner(); break;
                case GymNews.Stomp: sound.Play(e.id<0?"stomp_ball":sim.Kind(e.id)==FoeKind.Crab?"stomp":"stomp_ball",1,pan); if(e.id>=0) hall.Pop(e.id); PaintedStage.Burst(hall.dust,At(e)+V.up*.6f,8); break;
                case GymNews.Pop: sound.Play("pop",1,pan); PaintedStage.Burst(hall.mist,At(e)+V.up*.7f,22); PaintedStage.Burst(hall.sparks,At(e)+V.up*.7f,12); hall.kick=.35f; Cheer(.7f); break; case GymNews.Bridge: sound.Play("bridge"); Cheer(1); Shout("橋開了！",GymHud.Orange,1.3f); break;
                case GymNews.Hurt: sound.Play("hurt"); hall.kick=.8f; hud.hud.Flash(new Color(1,.2f,.16f,.28f)); break; case GymNews.Knock: sound.Play("knock",near,pan); if(sim.move==Move.Hurt && Mathf.Abs(e.x-sim.x)<.1f) hall.kick=.6f; break; case GymNews.Fall: StartCoroutine(Sunk(e.power>0)); break;
                case GymNews.Flip: sound.Play("flip",Flips()); break; case GymNews.Creak: sound.Play("creak",near,pan); break; case GymNews.Wave: sound.Play("wave"); if(told.Add("wave")) StartCoroutine(Rise()); else { hall.kick=1; Shout("快跑！",GymHud.Red,1.1f); } Cheer(1); break;
                case GymNews.Shot: if(near>.1f) { sound.Play("shot",near,pan); PaintedStage.Burst(hall.dust,At(e)+V.up*.6f,2); } break; case GymNews.Punch: if(near>.1f) sound.Play("punch",near,pan); break; case GymNews.Charge: sound.Play("charge",near,pan); break;
                case GymNews.Dunk: sound.Play("super"); sound.Play("fly"); if(music) music.Duck(.55f); Cheer(1); PaintedStage.Burst(hall.sparks,At(e),24); hud.hud.Say(""); break; case GymNews.Win: StartCoroutine(Outro()); break;
            }
        }
        sim.news.Clear();
    }
    /// 翻面的聲音只在附近有翻面墊時出現。
    float Flips() { float best=99; foreach(var b in sim.map.blocks) if((BlockMode)b.mode is BlockMode.Red or BlockMode.Blue) { float d=Mathf.Abs(b.x-sim.x)+Mathf.Abs(b.z-sim.z); if(d<best) best=d; } return Mathf.Clamp01(1.5f-best/9); }
    void Keep() { keptCoins=(bool[])sim.coins.Clone(); keptStars=(bool[])sim.stars.Clone(); keptFalls=sim.falls; keptTime=sim.clock; }

    /// 大浪第一次出現：停一下，讓玩家看清楚後面是什麼，然後才開始跑。
    IEnumerator Rise()
    {
        sim.frozen=true; hud.Title(null,null,default,0); hall.rise=0; var f=sim.map.final; hall.Shot(new V(sim.wave+8.5f,10.5f,f.z),25,20,14,5); for(float t=0;t<1.5f;t+=Time.deltaTime) { hall.rise=Mathf.SmoothStep(0,1,(t-.15f)/.95f); hall.kick=Mathf.Max(hall.kick,.35f); yield return null; }
        hall.rise=1; hall.Release(); hall.kick=1; Shout("快跑！",GymHud.Red,1.1f); sim.frozen=false;
    }

    bool toFlag;          // 按 R 一定回旗子
    IEnumerator Sunk(bool beaten)
    {
        if(fading) yield break; fading=true; if(!toFlag) Ease.Failed(beaten?1:.4f); mode=Mode.Sunk; hud.hud.Say(""); var at=hall.transform.TransformPoint(new V(sim.x,sim.y+.4f,sim.z)); if(beaten) sound.Play("over"); else { sound.Play("fall"); PaintedStage.Burst(hall.mist,at,28); } hall.bear.root.gameObject.SetActive(beaten); hall.kick=.6f; yield return Wait(.30f); hud.hud.dark=true; yield return Wait(.52f);
        sim.Return(toFlag); toFlag=false; Keep(); sim.frozen=true; hall.bear.root.gameObject.SetActive(true); hall.Snap(); hud.Status(sim); yield return Wait(.06f); hud.hud.dark=false; sim.frozen=false; mode=Mode.Play; fading=false; sound.Play("back"); if(sim.Stuck && sim.streak==3) Tell("這一段卡住了嗎？按「帶我過去」就能先往下玩",4.2f); else if(sim.streak==sim.Gift) Tell("送你一件羽球裝，按住空白鍵可以慢慢飄",3.4f); else if(beaten) Tell(sim.easy?"體力用完了，休息一下再來":"體力用完了，從旗子再來",2.2f); else if(sim.easy && sim.falls>0) Once("safe","掉下去會從剛剛站的地方接著跳",3.2f);
    }

    // ---------------------------------------------------------------- 結尾：灌進大籃框，紫霧退掉，地板回來了
    IEnumerator Outro()
    {
        mode=Mode.Outro; var f=sim.map.final; hud.Play(false); hud.hud.shoutHeight=52; sim.frozen=true; hall.bear.hangEnd=true; hall.bear.end=new V(f.x,f.y-GymSim.Tall-.12f,f.z-2.5f); sound.Play("dunk"); hall.kick=1.4f; hud.hud.Flash(new Color(1,.92f,.70f,.8f)); hall.cheer=1.9f; hall.drain=.01f; sound.Bed("fog",0); var rim=hall.transform.TransformPoint(new V(f.x,f.y,f.z)); PaintedStage.Burst(hall.sparks,rim,40); PaintedStage.Burst(hall.confetti,rim+V.up*3,70); Shout("灌進去了！",GymHud.Orange,1.3f); hall.Shot(new V(f.x,f.y+.6f,f.z),11.5f,6,8,3.2f);
        for(float t=0;t<1.5f;t+=Time.deltaTime) { hall.Slam(9*Mathf.Sin(t*17)*Mathf.Exp(-t*2.4f)); yield return null; } sound.Play("purify"); yield return Wait(.3f); sound.Play("fanfare"); int c=sim.coinCount, s=sim.starCount; string rank=s==3 && c>=100?"金牌！":s>=2 || c>=80?"銀牌":"銅牌"; int sec=(int)sim.clock; hud.Title($"淨化完成！　{rank}",$"獎牌 {c}／{sim.coins.Length}　綠星 {s}／3　{sec/60} 分 {sec%60:00} 秒",GymHud.Orange,5.6f);
        for(float t=0;t<5.4f;t+=Time.deltaTime) { hall.cheer=1; hall.Shot(new V(f.x-2-t*1.1f,f.y-.5f-t*.35f,f.z+1.5f),14+t*2.1f,8+t*2.1f,8+t*2.4f,1.6f); if(Mathf.Repeat(t,.40f)<Time.deltaTime) PaintedStage.Burst(hall.confetti,hall.transform.TransformPoint(new V(f.x+UnityEngine.Random.Range(-9f,6f),f.y+6,f.z+UnityEngine.Random.Range(-4f,4f))),16); if(t>4.5f) hud.hud.dark=true; if(!unlocked && !told.Contains("hard") && t>2.7f) { told.Add("hard"); sound.Play("hoop"); hud.Title("困難版解鎖！","再進來體育館，就能選困難版",GymHud.Red,2.8f); } yield return null; }
        yield return Wait(.4f); Close(true);
    }
    void Close(bool won) { if(finished) return; finished=true; if(won) Forget(); else Keep(); done(won); }

    // ---------------------------------------------------------------- 操作
    /// 方向跟著畫面走；和場館的正方向只差一點時直接對正，按著一個鍵就不會慢慢偏出去。
    Pad Read(Keyboard k)
    {
        var p=new Pad(); float x=(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0), z=(k.wKey.isPressed||k.upArrowKey.isPressed?1:0)-(k.sKey.isPressed||k.downArrowKey.isPressed?1:0);
        if(Thumbs.On) { var w=Thumbs.Walk; float m=w.magnitude; if(m>.05f) { float a=Mathf.Atan2(w.x,w.y)*Mathf.Rad2Deg+hall.Yaw, square=Mathf.Round(a/90)*90; if(Mathf.Abs(Mathf.DeltaAngle(a,square))<16) a=square; p.x=Mathf.Sin(a*Mathf.Deg2Rad)*m; p.z=Mathf.Cos(a*Mathf.Deg2Rad)*m; } }
        else if(x!=0 || z!=0) { float a=Mathf.Atan2(x,z)*Mathf.Rad2Deg+hall.Yaw, square=Mathf.Round(a/90)*90; if(Mathf.Abs(Mathf.DeltaAngle(a,square))<19) a=square; p.x=Mathf.Sin(a*Mathf.Deg2Rad); p.z=Mathf.Cos(a*Mathf.Deg2Rad); }
        p.jump=k.spaceKey.wasPressedThisFrame; if(p.jump) holding=true; if(!k.spaceKey.isPressed) holding=false; p.hold=holding; p.act=k.leftShiftKey.wasPressedThisFrame || k.rightShiftKey.wasPressedThisFrame || k.jKey.wasPressedThisFrame; return p;
    }

    // ---------------------------------------------------------------- 提示：第一次遇到才說，一次一句
    void Tell(string text,float seconds) { sayLeft=seconds; saying=Told(text); }
    void Once(string key,string text,float seconds) { if(told.Add(key)) Tell(text,seconds); }
    bool By(float x,float z,float r) => (sim.x-x)*(sim.x-x)+(sim.z-z)*(sim.z-z)<r*r;
    void Coach(float dt)
    {
        if(Drill.On) { leapTop=Mathf.Max(leapTop,sim.y); return; }
        clock+=dt; if(hud.Busy) { hud.hud.Say(""); return; } sayLeft-=dt; if(sayLeft>0) { hud.hud.Say(saying); return; } hud.hud.Say(""); int n=sim.flag;
        if(n==0) { if(sim.x<-52) Once("jump","空白鍵跳，按久一點跳得比較高",4); if(sim.x>-52) Once("crab","從上面踩螃蟹，會彈得更高",3.6f); if(sim.z>-31 && sim.x<-41 && !sim.stars[0]) Once("high","空中按 Shift 墜擊，落地馬上跳，會跳得特別高",4.6f); if(sim.x>-41 && sim.x<-33) Once("roll","跑著按 Shift 翻滾，翻滾中跳得最遠",4.2f); }
        else if(n==1) { foreach(var b in sim.map.blocks) if(b.skin=="pad" && b.sec==1 && By(b.x,b.z,7)) { if(b.z<-40) Once("super","空中按 Shift 墜擊，砸在彈簧墊上會衝得超高",4.6f); else Once("pad","彈簧墊踩上去就飛，穿過籃框！",3.2f); } }
        else if(n==2) { if(sim.map.bars.Length>0 && By(sim.map.bars[0].x,sim.map.bars[0].z,8)) Once("bar","碰到單槓會自動抓住，再按空白鍵盪出去",4.4f); }
        else if(n==3 && clock>6 && sim.beaten==0) Once("bull","等壺鈴衝過來再跳，落在它頭上",4); else if(n==4) { foreach(var b in sim.map.blocks) if(b.skin=="board" && By(b.x,b.z,6)) Once("board","跳上跳板，它會把你彈到對面",3.4f); }
        else if(n==5) { if(!sim.suit && sim.map.suits.Length>0 && By(sim.map.suits[0].x,sim.map.suits[0].z,9)) Once("suit","撿起羽球",2.6f); foreach(var q in sim.map.fans) if(By(q.x,q.z,9)) Once("fan","風扇上面按住空白鍵，會一路往上升",4); }
    }

    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => finished; bool ILevel.Cleared => mode==Mode.Outro || sim!=null && sim.move is Move.Won or Move.Dunk; string ILevel.LeaveNote => sim.flag==0?"離開後要從更衣室開始":$"再進來會從「{sim.map.flags[sim.flag].name}」接著玩"; string ILevel.Here => sim.map.flags[sim.flag].name; void ILevel.Keep() { Keep(); keptFlag=sim.flag; if(mode==Mode.Play && sim.grounded && !sim.waving && sim.move is Move.Run or Move.Roll && sim.ground>=0 && sim.map.blocks[sim.ground].mode==0) keptSpot=new[]{sim.x,sim.y,sim.z,sim.face}; }
    void ILevel.Leave() => Close(((ILevel)this).Cleared); float ILevel.Runway => mode==Mode.Play?.8f:0; void ILevel.Paused() { holding=false; } void ILevel.Resumed() { holding=false; }
    (int,int) IKeepsake.Gathered => (sim.starCount,sim.stars.Length); bool IKeepsake.Feat => !sim.easy;

    void Update()
    {
        float dt=Mathf.Min(Time.deltaTime,.10f); var k=Keyboard.current; if(k==null || finished) return;
        if(mode==Mode.Play && dt>0)
        {
            if(k.rKey.wasPressedThisFrame && !LevelPause.Frozen && !sim.frozen && sim.move!=Move.Dunk) { toFlag=true; StartCoroutine(Sunk(false)); }
            else { if(k.hKey.wasPressedThisFrame && Thumbs.On && sim.Carry()) { hall.Snap(); hud.hud.Flash(new Color(1,1,1,.8f)); sound.Play("back"); Tell("到了，從這裡接著跳",2.4f); }
                if(Driver==null) sim.Advance(dt,Read(k)); else for(owed+=dt;owed>=GymSim.Step && mode==Mode.Play;owed-=GymSim.Step) sim.Advance(GymSim.Step*1.0001f,Driver()); News(); if(mode==Mode.Play) { Coach(dt); if(!Drill.On) hud.Status(sim); } }
            float wind=0; if(sim.floating) wind=1; foreach(var f in sim.map.fans) if(By(f.x,f.z,14)) wind=Mathf.Max(wind,.45f); sound.Bed("wind",wind); sound.Bed("fog",sim.waving?Mathf.Clamp01(1.2f-(sim.x-sim.wave)/26):0); sound.Bed("crowd",sim.waving?1:Mathf.Clamp01((sim.z-52)/40)*.5f);
        }
        if(music) music.Rush(mode==Mode.Play && sim.waving?1:0); hall.Tick(dt); hud.Tick(dt);
    }
    void OnDestroy() { if(music) { music.Duck(1); music.Rush(0); } Cursor.lockState=CursorLockMode.None; Cursor.visible=true; }
}
}
