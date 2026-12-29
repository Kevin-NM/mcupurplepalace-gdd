using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;
using C = UnityEngine.Vector3Int;
using Random = UnityEngine.Random;

namespace MingChuan.Level13_Moving
{
/// 13 T/O 學生宿舍《爆倉大搬家：立體收納》。退宿日的一天：在前庭裝箱、搬上貨車、開到新家。
/// 滑鼠拿起與放下，Q/E、W/S、A/D 是三個軸各 90 度的翻轉；家當從箱口直直落下，停在碰到的第一個東西上。
/// 五箱各有一個新點子：基本操作、壓扁、宿貓與送人、送貨順序、會躲的紫霧；中間開一小段車，最後壓住蓋子。
/// 沒有時間限制，失敗只重來那一段，過場可以快轉。這個檔案是流程、裝箱與操作；開車與收場在 MovingActs.cs。
public sealed partial class MovingDayGame : MonoBehaviour, ILevel, IKeepsake, IThumbs
{
    internal enum Mode { Intro, Pack, Seal, Ride, Press, Outro }
    internal enum Act { Box, Ride, Press, End }
    /// 一天的順序。
    internal static readonly (Act act,int box)[] Day={(Act.Box,0),(Act.Box,1),(Act.Box,2),(Act.Box,3),(Act.Ride,0),(Act.Box,4),(Act.Press,0),(Act.End,0)};
    static readonly string[] Places={"宿舍前庭","貨車車廂","新家"};
    static readonly (string head,string body)[] Hours={("上午 10:00　宿舍前庭","退宿日。三位室友、一隻貓、四年的家當"),("傍晚 5:30　貨車","三個地方，一台貨車"),("晚上 7:00　新家","燈是新的，東西是舊的")};
    /// 同一次遊戲裡離開再進來，從這裡接著搬；不寫進存檔。
    internal sealed class Kept { internal int step, given=-1, photos, leg, spills; internal string grid; internal int[] order; internal Laid[] laid; }
    /// 存檔時已經放進箱子的一件：轉成什麼方向、停在箱子裡哪裡。
    internal sealed class Laid { internal int id; internal Quaternion turn; internal V at; }
    [Kept(true)] internal static Kept kept=new();

    const float K=PackItem.Cell;
    const string Skip="空白鍵或左鍵 快轉　Esc 暫停";
    const string PackKeys="左鍵 拿起／放下　右鍵拖曳或 ← → 轉紙箱　右鍵 放回墊子　H 提示　R 這一箱重來　Esc 暫停";
    Action<bool> done;
    internal MovingYard yard;
    internal PackHud hud;
    internal PackSounds sound;
    internal PackGuide guide;
    PalaceMusic music;
    internal PackBox[] boxes;
    internal PackGrid grid;
    internal Carton carton;
    internal readonly List<PackItem> items=new();
    internal PackItem held, hover;
    internal Mode mode;
    internal int number, step;           // 第幾箱、一天的第幾步，0 起算
    internal Drop drop;                  // 手上這件現在的落點
    internal bool over;                  // 手上這件是否在紙箱上方
    internal bool finished;
    internal float tiltView=46;
    internal int given=-1;               // 放進送人籃的那一件
    internal readonly List<int> order=new();   // 箱子裡的家當，依放進去的先後
    Transform home;
    readonly List<Carton> pile=new();
    readonly List<FoggyPuff> critters=new();
    float age, sayClock, wheelRest, idle, boxTime;
    int takenOut; internal int helped;     // 這一箱拿出來重放幾次、自動給過幾次提示
    Vector2 press; bool dragging, pressed; float dragTurn;
    bool[] fullLayer=new bool[3];
    int rotations; bool turnedBox;
    Task<Clue> thinking; float thinkingSince;
    // 測試讀取用
    internal int placedCount, rejected, lifted, restarts, snugs, sealedBoxes, hints, popped, presses; internal readonly int[] turnedAxis=new int[3];
    internal Stop lastStop;

    public void Begin(Action<bool> finish)
    {
        done=finish; day=kept; if(Free.On) kept.step=Free.Num("from",0);
        transform.position=PaintedStage.Anchor(new V(12000,150,0));
        yard=gameObject.AddComponent<MovingYard>(); yard.Build();
        home=yard.Group("Belongings",V.zero);
        guide=new GameObject("Guide").AddComponent<PackGuide>(); guide.transform.SetParent(transform,false); guide.Build(yard);
        sound=new GameObject("Sounds").AddComponent<PackSounds>(); sound.transform.SetParent(transform,false); sound.Build();
        hud=new GameObject("Moving HUD",typeof(RectTransform)).AddComponent<PackHud>(); hud.transform.SetParent(transform,false);
        hud.Build(PackKeys);
        music=FindFirstObjectByType<PalaceMusic>();
        if(music) music.Duck(.75f);
        Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
        boxes=Drill.On?new[]{PackBox.Try()}:PackBox.All(); step=kept.step;
        yard.Go(boxes[BoxAt(step)].place); Photos(); Wide(1); yard.Cut();
        StartCoroutine(Run());
    }

    // ---------------------------------------------------------------- 流程
    /// 過場裡按空白鍵或左鍵就快轉，到下一次輪到玩家為止。
    static IEnumerator Hold(float s) { for(float t=0;t<s;t+=Time.deltaTime) yield return null; }
    internal bool fast; float Dt => Time.deltaTime*(fast?5:1);
    IEnumerator Wait(float s) { for(float t=0;t<s;t+=Dt) yield return null; }
    /// 這一步在哪一箱的地方（不是裝箱的步驟就看前一箱）。
    static int BoxAt(int n) { for(;n>=0;n--) if(Day[n].act==Act.Box) return Day[n].box; return 0; }
    void Wide(float speed)
    {
        switch(yard.place)
        {
            case Place.Van: yard.Frame(new V(0,1.25f,.9f),7.4f,13,6,42,speed); break;
            case Place.Home: yard.Frame(new V(0,1.6f,1.4f),8.6f,11,-4,43,speed); break;
            default: yard.Frame(new V(0,2.5f,5),12.6f,5,8,43,speed); break;
        }
    }
    float orbit;      // 車廂不能轉，改成人繞著看
    void Work(float speed) => yard.Frame(new V(0,.72f+.10f*(boxes[number].h-2),.18f),boxes[number].h>2?7.3f:boxes[number].d>3?6.9f:6.5f,tiltView,orbit,36,speed);

    IEnumerator Run()
    {
        mode=Mode.Intro; hud.Play(false); fast=kept.grid!=null;      // 讀檔回到裝到一半的箱子，過場快轉
        if(Drill.On) { yield return Open(0); while(mode!=Mode.Seal) yield return null; Drill.Pass(2); yield break; }
        yard.follow=.45f; bool first=step==0;
        if(first) { hud.Title("T/O 學生宿舍","爆倉大搬家：立體收納",PackHud.Orange,2.6f); yield return Wait(1.0f); sound.Play("honk",.6f,.3f); yield return Wait(1.5f); }
        yield return Arrive(yard.place);
        for(;step<Day.Length;step++)
        {
            kept.step=step; var (act,n)=Day[step];
            if(act==Act.Box) { if(boxes[n].place!=yard.place) yield return Travel(boxes[n].place); yield return Open(n); fast=false; while(mode!=Mode.Seal) yield return null; yield return Seal(); }
            else if(act==Act.Ride) yield return Ride();
            else if(act==Act.Press) yield return Lid();
            else yield return Outro();
        }
    }

    IEnumerator Arrive(Place p)
    {
        hud.Controls(Skip); Wide(1.2f); var (h,b)=Hours[(int)p]; hud.Title(h,b,PackHud.Orange,2.0f); yield return Wait(1.7f);
    }

    /// 這個地方收乾淨了：紫霧散掉，換到下一個地方。
    IEnumerator Travel(Place to)
    {
        mode=Mode.Intro; hud.Play(false); hud.Say("");
        Wide(2.2f); yield return Wait(.3f); yard.ClearFog(); sound.Play("sweep",1); yard.Cheer(true); hud.Title("前庭清空了！","312 室，掰掰",PackHud.Leaf,1.7f); yield return Wait(1.6f); yard.Cheer(false);
        hud.hud.dark=true; yield return Hold(.65f);
        Clear(); yard.Go(to); Photos(); Wide(1); yard.Cut(); yield return null;
        hud.hud.dark=false; yield return Arrive(to);
    }

    /// 收走這個地方的紙箱與家當。
    void Clear()
    {
        guide.transform.SetParent(transform,false); guide.Off(); guide.Hint(null,0,0);
        foreach(var it in items) if(it) Destroy(it.gameObject); items.Clear();
        foreach(var c in pile) if(c) Destroy(c.gameObject); pile.Clear();
        if(carton) Destroy(carton.gameObject); carton=null; critters.Clear();
        foreach(var c in GetComponentsInChildren<SleepyCat>(true)) Destroy(c.gameObject);      // 宿貓留守，不跟著走
    }

    IEnumerator Open(int n)
    {
        mode=Mode.Intro; number=n; var b=boxes[n];
        tiltView=b.h>2 || b.d>3?52:46; orbit=0; Work(2.6f);
        fullLayer=new bool[3]; placedCount=0; idle=0; boxTime=0; takenOut=0; order.Clear(); held=hover=null; over=false; thinking=null; given=-1; if(b.Gives) kept.given=-1;
        grid=new PackGrid(b);
        foreach(var it in items) if(it) Destroy(it.gameObject); items.Clear(); critters.Clear();
        yield return Wait(.2f);
        carton=new GameObject("Carton "+(n+1)).AddComponent<Carton>(); carton.transform.SetParent(transform,false); carton.spot=b.frame=="Van"?new V(0,.435f,0):MovingYard.TableTop;
        carton.Build(yard,b);
        guide.transform.SetParent(carton.transform,false);
        sound.Play("hop",.8f); sound.Drop(Feel.Card,.7f,0,1);
        foreach(var f in b.fog) { var puff=yard.Puff(Den(f),1,carton.transform); puff.cell=f; critters.Add(puff); }
        yard.Basket.gameObject.SetActive(b.Gives);
        if(!Drill.On) hud.Title($"第 {n+1} 箱　{b.title}",b.rule,PackHud.Orange,3.2f);
        yield return Wait(.3f);
        for(int i=0;i<b.things.Length;i++)
        {
            var it=new GameObject(b.things[i].name).AddComponent<PackItem>(); it.transform.SetParent(home,false); it.Build(yard,b.things[i],i); items.Add(it);
            it.transform.localPosition=new V(0,1.1f,.1f);
            var me=it; it.Toss(HomeOf(it),.09f*i,()=>Settle(me,.45f));
        }
        float busy=.09f*b.things.Length+.6f;
        foreach(var (who,text) in b.talk) { Tell(who.Length>0 && !text.StartsWith("「")?text:who+"："+text,1.8f+.035f*text.Length); yard.Speak(who); float t0=1.6f+.035f*text.Length; yield return Wait(t0); busy-=t0; }
        if(busy>0) yield return Wait(busy);
        hud.Play(true); hud.Controls(PackKeys); mode=Mode.Pack; Refill(); tutorial=n==0?0:-1; ruleClock=n==0?0:7; sayClock=0;
    }

    V Den(C c) => Carton.At(c,grid.W,grid.D);
    V HomeOf(PackItem it) => it.id==given && boxes[number].Gives?MovingYard.BasketAt+new V(0,.14f,0):new(it.thing.home.x,.022f+(yard.place==Place.Van?.05f:0),it.thing.home.y);
    float Pan(V world) => Mathf.Clamp(transform.InverseTransformPoint(world).x*.22f,-.8f,.8f);
    void Settle(PackItem it,float volume) { sound.Drop(it.thing.feel,volume,Pan(it.transform.position),Random.Range(.96f,1.05f)); PaintedStage.Burst(yard.dust,it.transform.position,4); }

    /// 規則改了什麼，畫面跟著改：軟的壓扁或彈起、紫霧躲開或散掉。
    void Sync(List<(C from,C to,bool gone)> moves)
    {
        foreach(var it in items)
        {
            bool flat=grid.pressed[it.id]; if(it.flat==flat) continue;
            it.Press(flat); if(flat) { presses++; sound.Play("press",.9f,Pan(it.transform.position)); hud.Pop("壓扁！",PackHud.Mist,.8f); } else sound.Play("puff",.8f,Pan(it.transform.position));
        }
        foreach(var (from,to,gone) in moves)
        {
            var p=critters.Find(q => !q.gone && q.cell==from); if(!p) continue;
            if(!gone) { p.cell=to; p.Hop(Den(to)); sound.Play("fog",.8f,Pan(p.transform.position)); continue; }
            p.Pop(); popped++; sound.Play("poof",1,Pan(p.transform.position)); PaintedStage.Burst(yard.smoke,p.transform.position,16); hud.Pop("噗！",PackHud.Mist,.9f); yard.kick=.15f;
        }
    }

    // ---------------------------------------------------------------- 拿、轉、放
    internal void Pick(PackItem it)
    {
        if(held || mode!=Mode.Pack) return;
        if(it.where==PackItem.Where.Falling || it.where==PackItem.Where.Toss) { it.Finish(); if(mode!=Mode.Pack) return; }
        if(it.where==PackItem.Where.Packed)
        {
            int on=grid.Above(it.id);
            if(on>=0) { items[on].Shake(); sound.Play("no",.7f); Tell($"上面壓著「{boxes[number].things[on].name}」，先把它拿起來",2.6f); rejected++; return; }
            grid.Lift(it.id); order.Remove(it.id); lifted++; takenOut++; placedCount=grid.PlacedCount; Sync(new(grid.fogMoves));
            for(int y=0;y<grid.H;y++) if(!grid.LayerFull(y)) fullLayer[y]=false;
        }
        else
        {
            if(it.id==given) given=kept.given=-1;
            it.Adopt(carton.transform);
            it.Turn(Quaternion.Inverse(carton.Snap)*it.wish);
        }
        held=it; it.where=PackItem.Where.Held; it.lift=0; it.Glow(0); hover=null; over=false;
        guide.Hint(null,0,0); thinking=null;
        sound.Play("pick",.8f,Pan(it.transform.position),1.12f-.25f*it.thing.weight);
        if(tutorial==0) tutorial=1;
        idle=0;
    }

    /// 0 Q、1 W、2 E、3 A、4 S、5 D。軸以畫面為準：Q/E 水平轉、W/S 往前後翻、A/D 往左右倒。
    internal void Rotate(int key)
    {
        hud.Press(key);
        if(!held) { sound.Play("tick",.5f); Tell("先拿起一件家當，再轉動它",1.8f); return; }
        var q=key switch{0=>Quaternion.Euler(0,90,0),2=>Quaternion.Euler(0,-90,0),1=>Quaternion.Euler(90,0,0),4=>Quaternion.Euler(-90,0,0),3=>Quaternion.Euler(0,0,90),_=>Quaternion.Euler(0,0,-90)};
        var s=carton.Snap; held.Turn(Square(Quaternion.Inverse(s)*q*s*held.turn)); held.wish=Square(s*held.turn);
        held.Bounce(-.25f); rotations++; turnedAxis[key is 0 or 2?0:key is 1 or 4?1:2]++;
        sound.Play("turn",.8f,0,key is 0 or 2?1:key is 1 or 4?.9f:1.1f);
        if(held.Tipped) Tell($"「{held.thing.name}」不能倒著放，{held.thing.spill}！",2.0f);
        idle=0;
    }

    /// 轉很多次也不累積誤差。
    static Quaternion Square(Quaternion q)
    {
        V f=V.zero, u=V.zero; var a=q*V.forward; var b=q*V.up;
        f=(V)C.RoundToInt(a); u=(V)C.RoundToInt(b); return Quaternion.LookRotation(f,u);
    }

    void PutBack()
    {
        var it=held; if(!it) return;
        held=null; over=false; guide.Off(); hud.Bubble(false,false,"",Vector2.zero);
        Return(it,0); sound.Play("back",.7f);
        if(tutorial==1) tutorial=0;
    }

    void Return(PackItem it,float delay) { it.Adopt(home); it.Turn(it.thing.pose); var me=it; it.Toss(HomeOf(it),delay,()=>Settle(me,.35f)); }

    void Release()
    {
        if(overBasket) { Give(); return; }
        if(!over) { PutBack(); return; }
        if(!drop.Ok) { Refuse(); return; }
        var it=held; held=null; over=false; guide.Off(); hud.Bubble(false,false,"",Vector2.zero);
        grid.Place(it.id,drop); order.Add(it.id); placedCount=grid.PlacedCount; idle=0; var moves=new List<(C,C,bool)>(grid.fogMoves);
        float snug=Snug(drop.cells); int nth=placedCount;
        var seat=Carton.Seat(drop.origin,PackGrid.Size(it.shape),grid.W,grid.D);
        it.Fall(seat,()=>Land(it,snug,nth,moves));
        guide.Hint(null,0,0);
        if(tutorial==1) tutorial=2;
    }

    void Refuse()
    {
        rejected++; lastStop=drop.stop; held.Shake(); held.Bounce(.12f); sound.Play("no",.8f);
        Tell(Reason(true),2.8f);
        if(drop.stop==Stop.Cat && carton.cat) { carton.cat.Glare(); sound.Play("meow",.8f,0,.88f); }
        if(drop.stop==Stop.Fog) foreach(var p in critters) if(!p.gone) p.Squeeze(.8f);
        if(drop.blocker>=0) items[drop.blocker].Shake();
    }

    /// 放進送人籃。只有捨不得的那幾件可以，一次一件。
    void Give()
    {
        var it=held;
        if(!it.thing.keep) { rejected++; it.Shake(); sound.Play("no",.8f); Tell("這件要帶走。能送人的是有愛心的那三件",2.6f); return; }
        held=null; over=overBasket=false; guide.Off(); hud.Bubble(false,false,"",Vector2.zero);
        if(given>=0) { int was=given; given=-1; var old=items[was]; Return(old,0); }
        given=kept.given=it.id; Return(it,0); sound.Play("snug",.8f); PaintedStage.Burst(yard.stars,yard.Basket.position+V.up*.4f,14); idle=0;
        Tell(it.thing.model switch{"DeskLamp"=>"狐小紅：「大一的學弟，期末就靠這盞燈了。」","DinoToy"=>"兔子學姊：「隔壁新生昨晚想家，剛好可以抱著睡。」",_=>"熊貓：「學妹的床頭空空的，小蛇去正好。」"},3.4f); Check();
    }
    internal bool overBasket;

    internal string Reason(bool full)
    {
        string n=held.thing.name;
        switch(drop.stop)
        {
            case Stop.TooLong: return full?$"「{n}」這樣太長，放不進箱子，換個方向轉轉看":"太長了，換個方向";
            case Stop.TooHigh: return PackGrid.Size(held.shape).y>grid.H?(full?$"「{n}」這樣太高，蓋子蓋不起來，{Lay}":"太高了，把它放倒"):full?"疊在這裡會凸出箱口，蓋子蓋不起來":"會凸出箱口";
            case Stop.Fragile: return full?$"「{boxes[number].things[drop.blocker].name}」是易碎品，上面不能壓東西！":$"會壓破{boxes[number].things[drop.blocker].name}！";
            case Stop.Cat: return full?"宿貓在睡覺！不能壓到牠，留一格給牠呼吸":"宿貓在睡覺！";
            case Stop.Fog: return full?"紫霧佔著這一格，上面放不下。東西放在牠旁邊，牠就會讓開":"紫霧佔著這一格";
            case Stop.Late: return full?(boxes[number].things[drop.blocker].stop<held.thing.stop?$"「{boxes[number].things[drop.blocker].name}」先下車，不能擋住它的路":$"「{n}」先下車，會被「{boxes[number].things[drop.blocker].name}」擋住"):"先下車的會被擋住";
            case Stop.Tipped: return full?$"「{n}」要直立著放，{held.thing.spill}！":"要直立著放";
            default: return "";
        }
    }

    /// 四周與底下貼著箱壁或別的家當的比例，越高越「剛好卡進去」。
    float Snug(C[] cells)
    {
        int touch=0, all=0;
        foreach(var c in cells) foreach(var s in new[]{C.right,C.left,C.down,new C(0,0,1),new C(0,0,-1)})
        {
            var p=c+s; if(Array.IndexOf(cells,p)>=0) continue;
            all++; if(!grid.Inside(p) || grid.At(p)!=PackGrid.Empty) touch++;
        }
        return all==0?0:touch/(float)all;
    }

    void Land(PackItem it,float snug,int nth,List<(C,C,bool)> moves)
    {
        Sync(moves);
        float w=it.thing.weight;
        carton.Jolt(.55f+.9f*w,it.transform.localPosition.x*(.4f+w)); yard.kick=.12f+.25f*w;
        sound.Drop(it.thing.feel,.9f,Pan(it.transform.position),1.08f-.18f*w); sound.Note(nth);
        PaintedStage.Burst(yard.dust,it.transform.position,8+(int)(8*w));
        foreach(var o in items) if(o!=it && o.where==PackItem.Where.Packed) o.Bounce(.10f+.12f*w);
        if(snug>=.8f)
        {
            snugs++; sound.Play("snug",.9f); PaintedStage.Burst(yard.stars,it.Center,16);
            hud.Pop("剛剛好！",PackHud.Orange,.95f);
            yard.friends[Random.Range(0,2)].Nod();
        }
        bool swept=false;
        for(int y=0;y<grid.H;y++) if(!fullLayer[y] && grid.LayerFull(y)) { fullLayer[y]=true; guide.Sweep(grid,y); swept=true; }
        if(swept) sound.Play("layer",.9f);
        Check();
    }

    /// 裝完了嗎？都放進去卻還差一點的，說出差在哪裡。
    void Check()
    {
        if(mode!=Mode.Pack || held) return; var b=boxes[number];
        if(grid.Done(b,given)) { mode=Mode.Seal; return; }
        int left=0; foreach(var it in items) if(grid.placed[it.id]==null && it.id!=given) left++;
        if(b.Gives && given<0 && left==1) { foreach(var it in items) if(grid.placed[it.id]==null) { if(it.thing.keep) it.Glow(.4f); Tell(it.thing.keep?$"箱子滿了。把「{it.thing.name}」放進送人籃吧":"裝不下了：把一件有愛心的拿出來，放進送人籃",5); } return; }
        if(left>0) return;
        if(grid.fog.Count>0) Tell("都裝好了，可是紫霧還在。把牠四周都塞滿，牠才會散掉",6);
    }

    void TurnBox(int step) { if(carton.Van) { orbit=Mathf.Clamp(orbit+18*step,-18,18); sound.Play("tick",.6f); idle=0; return; } carton.Turn(step); sound.Play("spin",.7f); turnedBox=true; idle=0; if(held) held.wish=Square(carton.Snap*held.turn); }

    void Restart()
    {
        restarts++; guide.Off(); guide.Hint(null,0,0); hud.Bubble(false,false,"",Vector2.zero); held=null; hover=null; over=false; thinking=null;
        mode=Mode.Intro; overBasket=false; given=-1; if(boxes[number].Gives) kept.given=-1; int k=0;
        foreach(var it in items)
        {
            if(it.where==PackItem.Where.Falling) it.Finish();
            it.wish=it.thing.pose; it.Glow(0); if(it.flat) it.Press(false);
            if(it.transform.parent!=home) Return(it,.05f*k++); else if(it.where==PackItem.Where.Home) it.SnapHome(HomeOf(it));
        }
        // 規則從頭來過；紫霧也溜回原來的地方
        var b=boxes[number]; grid=new PackGrid(b); order.Clear();
        foreach(var p in critters) if(p) Destroy(p.gameObject); critters.Clear(); foreach(var f in b.fog) { var puff=yard.Puff(Den(f),1,carton.transform); puff.cell=f; critters.Add(puff); }
        fullLayer=new bool[3]; placedCount=0;
        mode=Mode.Pack; sound.Play("crumple",.6f); Tell("這一箱重新開始",1.6f);
        if(tutorial>0) tutorial=0;
    }

    // ---------------------------------------------------------------- 提示：背景執行緒用同一套規則找解
    void Hint()
    {
        if(thinking!=null) return;
        var g=new PackGrid(grid); var b=boxes[number]; int prefer=held?held.id:-1, skip=given; var l=new List<int>(order); hints++;
        thinkingSince=age; Tell("想一下……",6);
        thinking=Task.Run(()=>Clue.Think(b,g,prefer,skip,l));
    }

    void Answer()
    {
        if(thinking==null || !thinking.IsCompleted) return;
        var c=thinking.IsFaulted?new Clue():thinking.Result; thinking=null; sound.Play("hint",.9f);
        foreach(var it in items) it.Glow(0);
        if(c.step.HasValue)
        {
            var s=c.step.Value; guide.Hint(s.cells,grid.W,grid.D);
            string n=boxes[number].things[s.id].name; items[s.id].Glow(items[s.id]==held?0:.35f);
            Tell(held && held.id==s.id?$"把「{n}」轉成金色框的樣子，放進去":$"下一件放「{n}」，位置是金色的框",6);
        }
        else if(c.give) { foreach(var it in items) if(it.thing.keep) it.Glow(.4f); Tell("先從發亮的三件裡挑一件，放進後面的送人籃",6); }
        else if(c.remove>=0) { items[c.remove].Glow(.45f); items[c.remove].Shake(); Tell($"這樣會裝不完，先把「{boxes[number].things[c.remove].name}」拿出來",6); }
        else Tell("這樣會裝不完，多拿幾件出來，或按"+Thumbs.Say(" R 重來","「重來」"),6);
    }

    // ---------------------------------------------------------------- 封箱、搬走
    IEnumerator Seal()
    {
        guide.Off(); guide.Hint(null,0,0); hud.Say(""); sayClock=0; bool full=number==0;      // 第一箱完整演一次，後面的俐落一點
        yield return Wait(.35f);
        hud.Play(false);
        hud.Controls(Skip); var c=carton; var b=boxes[number];
        yard.Cheer(true); hud.Pop("裝滿了！",PackHud.Leaf,1.4f); sound.Play("hooray",1);
        for(int y=0;y<grid.H;y++) { guide.Sweep(grid,y); foreach(var it in items) it.Bounce(-.22f); yield return Wait(full?.24f:.14f); }
        if(c.Van) { yield return Wait(.5f); yard.Cheer(false); Tell(b.bye,2.2f); yard.Speak(b.bye); yield return Wait(1.2f); sealedBoxes++; yield break; }
        c.Face(); yard.Frame(new V(0,.62f+c.height*.45f,-.05f),4.3f,40,0,36,3.2f);
        yield return Wait(full?.5f:.2f);
        yard.Cheer(false);
        // 剩下的空隙用報紙塞滿
        var gaps=grid.Gaps(); var stuffing=new List<Transform>();
        foreach(var g in gaps)
        {
            var p=yard.Copy("Crumple",c.transform); p.localScale=V.one*1.1f; stuffing.Add(p); sound.Play("crumple",.8f);
            var to=Carton.At(g,b.w,b.d); for(float t=0;t<1;t+=Dt/.2f) { p.localPosition=to+V.up*(1.3f*(1-t*t)); p.localRotation=Quaternion.Euler(200*t,90*t,0); yield return null; }
            p.localPosition=to; c.Jolt(.3f); sound.Drop(Feel.Soft,.6f,0,1);
        }
        if(c.cat)
        {
            // 宿貓醒來，自己跳出去
            sound.Play("meow",.9f,0,1.05f); c.cat.awake=true; yield return Wait(.5f);
            c.cat.LeaveBed(c.transform); c.cat.transform.SetParent(transform,true); sound.Play("hop",.8f);
            c.cat.Hop(new V(1.62f,.10f,.42f),32,.6f); yield return Wait(.75f); sound.Play("purr",.8f,.3f);
        }
        if(b.frame=="Nook") { sealedBoxes++; yield break; }      // 最後一櫃的蓋子要自己壓
        // 箱壁升起，小蓋、大蓋依序合上
        c.sealing=true; sound.Play("flap",.8f); yield return Wait(.28f);
        c.side=0; sound.Play("flap",1); yield return Wait(.22f); c.Jolt(.35f);
        c.top=0; sound.Play("flap",1.1f,0,.9f); yield return Wait(.28f); c.Jolt(.6f); PaintedStage.Burst(yard.dust,c.transform.TransformPoint(new V(0,c.Lid,0)),12);
        foreach(var it in items) it.gameObject.SetActive(it.id==given && b.Gives); foreach(var s in stuffing) s.gameObject.SetActive(false);
        {
            // 膠帶滋啦
            var gun=yard.Copy("TapeGun",c.transform); gun.localScale=V.one*1.25f;
            gun.localPosition=c.TapeEnd(0)+V.up*.5f; for(float t=0;t<1;t+=Dt/.16f) { gun.localPosition=c.TapeEnd(0)+V.up*(.5f*(1-t)); yield return null; }
            sound.Play("tape",1.1f);
            for(float t=0;t<1;t+=Dt/.52f) { float k=Mathf.SmoothStep(0,1,t); c.Tape(k); gun.localPosition=c.TapeEnd(k); gun.localRotation=Quaternion.Euler(0,0,-14+3*Mathf.Sin(age*70)); yield return null; }
            c.Tape(1); c.Jolt(.35f);
            for(float t=0;t<1;t+=Dt/.18f) { gun.localPosition=c.TapeEnd(1)+new V(.8f*t,.7f*t,0); yield return null; }
            Destroy(gun.gameObject);
            // 託運單，再重重蓋章
            c.ShowSlip(); sound.Play("slap",1,-.2f); c.Jolt(.3f); yield return Wait(full?.38f:.08f);
            var tool=yard.Copy("Stamper",c.transform); tool.localScale=V.one*.95f; var at=c.StampAt;
            for(float t=0;t<1;t+=Dt/.26f) { tool.localPosition=at+V.up*Mathf.Lerp(.9f,.62f,Mathf.SmoothStep(0,1,t)); yield return null; }
            for(float t=0;t<1;t+=Dt/.085f) { tool.localPosition=at+V.up*(.62f*(1-t*t)+.02f); yield return null; }
            tool.localPosition=at+V.up*.02f; c.ShowStamp(); sound.Play("stamp",1.2f); c.Jolt(1.5f); yard.kick=.5f; PaintedStage.Burst(yard.dust,c.transform.TransformPoint(at),18);
            yield return Wait(.14f);
            for(float t=0;t<1;t+=Dt/.2f) { tool.localPosition=at+new V(.5f*t,.02f+.9f*t,0); yield return null; }
            Destroy(tool.gameObject); PaintedStage.Burst(yard.stars,c.transform.TransformPoint(at),26);
        }
        sealedBoxes++; hud.Pop("封箱完成！",PackHud.Red,1.2f); sound.Play("snug",.8f);
        if(b.bye.Length>0) { Tell(b.bye,2.6f); yard.Speak(b.bye); }
        yield return Wait(full?.8f:.35f);
        guide.transform.SetParent(transform,false);
        yield return Load(c);
    }

    /// 前庭：上滾輪、進貨車。
    IEnumerator Load(Carton c)
    {
        yard.Frame(new V(0,1.5f,2.9f),8.6f,17,-5,44,2.6f);
        yield return Wait(.25f);
        sound.rolling=1; V a=MovingYard.TableTop, b=new(0,.45f,1.5f), d=new(0,.86f,3.75f), e=new(0,.82f,4.76f), f=new(MovingYard.Slots[Mathf.Min(number,2)],.82f,4.76f);
        foreach(var (from,to,s) in new[]{(a,b,.35f),(b,d,.6f),(d,e,.25f)}) for(float t=0;t<1;t+=Dt/s) { c.spot=V.Lerp(from,to,t)+V.up*(.006f*Mathf.Sin(age*60)); yield return null; }
        sound.rolling=0;
        for(float t=0;t<1;t+=Dt/.38f) { c.spot=V.Lerp(e,f,Mathf.SmoothStep(0,1,t)); yield return null; }
        c.spot=f; c.Jolt(.7f); sound.Drop(Feel.Card,1,Pan(c.transform.position),1); PaintedStage.Burst(yard.dust,c.transform.position,14); pile.Add(c); carton=null; yield return Wait(.15f);
    }

    // ---------------------------------------------------------------- 滑鼠指到哪裡
    /// 射線在紙箱的格子座標裡碰到的欄位；沒有經過箱子上方就回傳 false。
    Vector2 shownAt; C[] shownFor;
    bool Aim(Ray local,out Vector2 at)
    {
        // 用紙箱靜止時的位置算，落箱晃動時落點才不會跟著跳
        at=default; var still=Quaternion.Inverse(Quaternion.Euler(0,carton.yaw,0));
        var o=still*(local.origin-carton.spot)/K+new V(grid.W*.5f,0,grid.D*.5f); var d=still*local.direction;
        var zone=new Bounds(new V(grid.W*.5f,grid.H*.5f+.45f,grid.D*.5f),new V(grid.W+1.1f,grid.H+.9f,grid.D+1.1f));
        var ray=new Ray(o,d);
        if(!zone.IntersectRay(ray)) return false;
        float best=d.y<-.01f?-o.y/d.y:99; var p=o+d*best;
        for(int x=0;x<grid.W;x++) for(int y=0;y<grid.H;y++) for(int z=0;z<grid.D;z++)
        {
            if(grid.At(new C(x,y,z))==PackGrid.Empty) continue;
            var box=new Bounds(new V(x+.5f,y+.5f,z+.5f),V.one);
            if(!box.IntersectRay(ray,out float s) || s>=best) continue;
            best=s; p=o+d*s;
            // 點到側面：意思是想放在它旁邊那一欄
            var q=p-box.center; if(q.y<.495f) { if(Mathf.Abs(q.x)>Mathf.Abs(q.z)) p.x+=Mathf.Sign(q.x)*.5f; else p.z+=Mathf.Sign(q.z)*.5f; }
        }
        at=new Vector2(Mathf.Clamp(p.x,0,grid.W),Mathf.Clamp(p.z,0,grid.D));
        return true;
    }

    /// 離滑鼠最近的落點；附近有能放的位置就優先吸過去。
    Drop Best(Vector2 at)
    {
        var size=PackGrid.Size(held.shape);
        if(size.x>grid.W || size.z>grid.D) return grid.Try(held.id,held.turn,Mathf.FloorToInt((grid.W-size.x)*.5f),Mathf.FloorToInt((grid.D-size.z)*.5f));
        Drop best=default; float score=99;
        for(int x=0;x+size.x<=grid.W;x++) for(int z=0;z+size.z<=grid.D;z++)
        {
            var d=grid.Try(held.id,held.turn,x,z);
            float s=Vector2.Distance(at,new Vector2(x+size.x*.5f,z+size.z*.5f))+(d.Ok?0:.62f);
            if(over && drop.origin.x==x && drop.origin.z==z) s-=.12f;     // 停在邊界時不要來回跳
            if(s<score) { score=s; best=d; }
        }
        return best;
    }

    /// 放下去之後紫霧會躲到哪裡，先畫給玩家看。
    void Foresee(Drop d)
    {
        if(!d.Ok || grid.fog.Count==0) { guide.Flee(null,0,0); return; }
        var g=new PackGrid(grid); g.Place(held.id,d); var to=new List<C>(); foreach(var m in g.fogMoves) to.Add(m.to); guide.Flee(to.Count>0?to.ToArray():null,grid.W,grid.D);
    }

    void Point(Vector2 screen,bool click)
    {
        var near0=yard.Pointer(screen); var ray=new Ray(transform.TransformPoint(near0.origin),transform.TransformDirection(near0.direction));
        // 點下去就照剛才看到的預覽放，不重算
        if(click && held && (over || overBasket) && drop.cells!=null && shownFor==held.shape && (screen-shownAt).magnitude<Screen.height/180f) { Release(); return; }
        if(held)
        {
            var was=drop.origin; bool had=over;
            shownAt=screen; shownFor=held.shape;
            overBasket=yard.Basket.gameObject.activeSelf && new Bounds(MovingYard.BasketAt+V.up*.32f,new V(1.15f,.72f,.95f)).IntersectRay(near0);
            if(overBasket)
            {
                over=false; guide.Off(); held.goal=carton.transform.InverseTransformPoint(transform.TransformPoint(MovingYard.BasketAt+V.up*.72f));
                hud.Bubble(true,held.thing.keep,held.thing.keep?"送給學弟妹":"這件要帶走",yard.view.WorldToScreenPoint(transform.TransformPoint(MovingYard.BasketAt+V.up*1.35f)));
            }
            else if(Aim(near0,out var at))
            {
                var b=Best(at); over=true; drop=b;
                if(!had || was!=b.origin) { sound.Play("tick",.35f); Foresee(b); }
                var size=PackGrid.Size(held.shape);
                held.goal=Carton.Seat(b.origin,size,grid.W,grid.D)+V.up*(K*.55f+.012f*Mathf.Sin(age*4));
                guide.Show(b,grid,carton.seen);
                var top=carton.transform.TransformPoint(Carton.Seat(b.origin,size,grid.W,grid.D)+V.up*(size.y*K+K*.55f+.22f));
                hud.Bubble(true,b.Ok,b.Ok?b.press!=null?$"壓扁{boxes[number].things[b.press[0]].name}":$"第 {b.origin.y+1} 層":Reason(false),yard.view.WorldToScreenPoint(top));
            }
            else
            {
                over=false; guide.Off(); hud.Bubble(false,false,"",Vector2.zero);
                var plane=new Plane(V.up,transform.TransformPoint(new V(0,.42f,0)));
                if(plane.Raycast(ray,out float s)) { var p=transform.InverseTransformPoint(ray.GetPoint(s)); p.x=Mathf.Clamp(p.x,-4.2f,4.2f); p.z=Mathf.Clamp(p.z,-2.4f,2.4f); held.goal=carton.transform.InverseTransformPoint(transform.TransformPoint(p)); }
            }
            if(click) Release();
            return;
        }
        PackItem near=null; float best=float.MaxValue;
        foreach(var it in items) if(it.Hit(ray,out float s) && s<best) { best=s; near=it; }
        if(near!=hover)
        {
            if(hover) { hover.lift=0; hover.Glow(0); }
            hover=near;
            if(hover) { sound.Play("tick",.35f); hover.Glow(.22f); if(hover.where==PackItem.Where.Home) hover.lift=.05f; }
        }
        if(click)
        {
            if(near) { Pick(near); if(held) Point(screen,false); }
            else if(Snap(near0)) { }
            else if(carton.cat && CatHit(ray)) { carton.cat.Glare(); sound.Play("purr",.8f); Tell("宿貓：「呼嚕……」（牠決定睡在這裡，別吵牠）",2.6f); }
        }
    }

    bool CatHit(Ray ray)
    {
        var t=carton.transform; var o=t.InverseTransformPoint(ray.origin); var d=t.InverseTransformDirection(ray.direction);
        foreach(var c in boxes[number].cat) if(new Bounds(Carton.At(c,grid.W,grid.D),V.one*K).IntersectRay(new Ray(o,d))) return true;
        return false;
    }

    // ---------------------------------------------------------------- 教學與提示列
    internal int tutorial=-1; float ruleClock;
    void Tell(string text,float seconds) { sayClock=seconds; hud.Say(text); }

    void Coach(float dt)
    {
        if(Drill.On) return; sayClock-=dt; ruleClock-=dt; idle+=dt; boxTime+=dt;
        // 在這一箱卡久了，停手一下就自動給金色的框，不必知道有 H
        if((takenOut>=2 || boxTime>55) && idle>5 && !guide.Hinting && thinking==null && !(boxes[number].Gives && given<0)) { Hint(); helped++; }
        if(sayClock>0) return;
        string s="";
        if(tutorial==0) s="點墊子上的一件家當，把它拿起來";
        else if(tutorial==1) s=over?(drop.Ok?Thumbs.Say("綠色格子就是它會停的地方，點一下放進去","拖到想放的格子，綠色就能按「放下」"):Reason(true)):Thumbs.Say("移","拖")+"到紙箱上方，看看它會落在哪裡";
        else if(tutorial==2)
        {
            if(placedCount>=4) tutorial=3;
            s=held?PackGrid.Size(held.shape).y>grid.H?$"「{held.thing.name}」太高了，{Lay}":rotations==0?Thumbs.Say("放不進去就轉一轉：Q E 水平轉，W S A D 翻倒","放不進去就轉一轉：左下角的平轉、前翻、側倒"):!turnedBox?Thumbs.Say("看不清楚裡面？用 ← → 或右鍵拖曳轉紙箱","看不清楚裡面？在旁邊的空白處滑動，轉紙箱"):"":"放錯了也沒關係，箱子裡的家當可以再拿起來";
        }
        else if(ruleClock>0) s=boxes[number].rule;
        else if(held && over && !drop.Ok) s=Reason(true);
        else if(idle>25) s=Thumbs.Say("卡住了嗎？按 H 看一個提示","卡住了嗎？按「提示」看下一件放哪裡");
        hud.Say(s);
    }

    static string Lay => Thumbs.Say("按 W 或 A 把它放倒","按「前翻」或「側倒」把它放倒");

    // ---------------------------------------------------------------- 觸控：手指拖家當，放開手指不會掉，看準了再按「放下」；在旁邊的空白處滑動是轉紙箱
    static MovingDayGame me; Vector2 spot, finger, began; bool touching, dragsItem, fresh;
    static readonly ThumbPlan packing=new() { pointer=true, buttons=new ThumbPlan.Button[]{
        ThumbPlan.Button.Bare(Key.Q,PackHud.Turns[0].x,PackHud.Turns[0].y,PackHud.TurnSize,() => me && me.held), ThumbPlan.Button.Bare(Key.W,PackHud.Turns[1].x,PackHud.Turns[1].y,PackHud.TurnSize,() => me && me.held), ThumbPlan.Button.Bare(Key.A,PackHud.Turns[2].x,PackHud.Turns[2].y,PackHud.TurnSize,() => me && me.held),
        new(() => me && me.held?me.overBasket?me.held.thing.keep?"送出":null:me.over && me.drop.Ok?"放下":null:null,Key.Enter,116,122,156), new ThumbPlan.Button(() => me && me.held?"放回":null,Key.Backspace,276,92,104).Quiet, new ThumbPlan.Button(() => me && !me.held?"提示":null,Key.H,76,86,104).Quiet, new ThumbPlan.Button(() => me && !me.held?"重來":null,Key.R,194,86,104).Quiet } },
        driving=new() { buttons=new ThumbPlan.Button[]{ new("往左",Key.A,-140,130,180), new("往右",Key.D,140,130,180) } }, skipping=new() { tap=Key.Space };
    ThumbPlan IThumbs.Thumbs { get { me=this; return finished?null:mode==Mode.Pack?packing:mode==Mode.Ride?driving:skipping; } }
    /// 紙箱中央在畫面上的位置：家當點一下就先飄到這裡。
    Vector2 BoxSpot => yard.view.WorldToScreenPoint(carton.transform.TransformPoint(V.up*(grid.H*K*.5f)));
    PackItem Under(Vector2 at)
    {
        // 手指比滑鼠粗：正中間沒有東西時，往旁邊一圈找最近的
        float unit=Screen.height/720f; for(int ring=0;ring<3;ring++) for(int i=0;i<(ring==0?1:8);i++)
        {
            var q=at+(Vector2)(Quaternion.Euler(0,0,45*i)*V.right)*(ring*15*unit); var l=yard.Pointer(q); var ray=new Ray(transform.TransformPoint(l.origin),transform.TransformDirection(l.direction)); PackItem near=null; float best=float.MaxValue; foreach(var it in items) if(it.Hit(ray,out float s) && s<best) { best=s; near=it; } if(near) return near;
        }
        return null;
    }
    void Fingers(Keyboard k,Mouse m)
    {
        if(k.rKey.wasPressedThisFrame) { Restart(); return; } if(k.hKey.wasPressedThisFrame) Hint();
        if(held) { if(k.qKey.wasPressedThisFrame) Rotate(0); if(k.wKey.wasPressedThisFrame) Rotate(1); if(k.aKey.wasPressedThisFrame) Rotate(3); if(k.backspaceKey.wasPressedThisFrame) PutBack(); }
        float unit=Screen.height/720f; bool on=m!=null && m.leftButton.isPressed; var at=on?m.position.ReadValue():finger;
        if(on && !touching)
        {
            began=finger=at; fresh=false; dragging=false; dragTurn=0; dragsItem=held && ((at-spot).magnitude<130*unit || (at-BoxSpot).magnitude<200*unit);
            if(!held) { var it=Under(at); if(it) { Pick(it); if(held) { dragsItem=fresh=true; spot=at+Vector2.up*(70*unit); } } else if(Snap(yard.Pointer(at))) { } else { var l=yard.Pointer(at); if(carton.cat && CatHit(new Ray(transform.TransformPoint(l.origin),transform.TransformDirection(l.direction)))) { carton.cat.Glare(); sound.Play("purr",.8f); Tell("宿貓：「呼嚕……」（牠決定睡在這裡，別吵牠）",2.6f); } } }
        }
        else if(on)
        {
            var d=at-finger; if(dragsItem && held) spot+=d; else if(!dragsItem) { if(!dragging && (at-began).magnitude>12*unit) dragging=true; if(dragging) { dragTurn+=d.x/unit; tiltView=Mathf.Clamp(tiltView-d.y/unit*.22f,32,78); if(Mathf.Abs(dragTurn)>85) { TurnBox(dragTurn>0?-1:1); dragTurn=0; } } }
        }
        else if(touching && dragsItem && held && (!(over || overBasket) || fresh && (finger-began).magnitude<18*unit)) spot=BoxSpot;      // 只是點一下，或拖到沒地方放：先飄到紙箱上方等
        finger=at; touching=on; Work(7);
        if(!held) { if(hover) { hover.lift=0; hover.Glow(0); hover=null; } return; }
        spot=new(Mathf.Clamp(spot.x,0,Screen.width),Mathf.Clamp(spot.y,0,Screen.height)); Point(spot,k.enterKey.wasPressedThisFrame && (over || overBasket));
    }

    void Keys(Keyboard k,Mouse m,float dt)
    {
        if(Thumbs.On) { Fingers(k,m); return; }
        if(k.rKey.wasPressedThisFrame) { Restart(); return; }
        if(k.hKey.wasPressedThisFrame) Hint();
        if(k.qKey.wasPressedThisFrame) Rotate(0); if(k.wKey.wasPressedThisFrame) Rotate(1); if(k.eKey.wasPressedThisFrame) Rotate(2);
        if(k.aKey.wasPressedThisFrame) Rotate(3); if(k.sKey.wasPressedThisFrame) Rotate(4); if(k.dKey.wasPressedThisFrame) Rotate(5);
        if(k.leftArrowKey.wasPressedThisFrame) TurnBox(1); if(k.rightArrowKey.wasPressedThisFrame) TurnBox(-1);
        float tilt=(k.upArrowKey.isPressed?1:0)-(k.downArrowKey.isPressed?1:0);
        if(m==null) return;
        var at=m.position.ReadValue();
        // 右鍵：拖曳轉紙箱、調俯角；只點一下是把手上的放回墊子
        if(m.rightButton.wasPressedThisFrame) { pressed=true; dragging=false; press=at; dragTurn=0; }
        if(pressed && m.rightButton.isPressed)
        {
            float unit=Screen.height/720f; var d=(at-press)/unit;
            if(!dragging && d.magnitude>10) { dragging=true; press=at; d=Vector2.zero; }
            if(dragging) { press=at; dragTurn+=d.x; tiltView=Mathf.Clamp(tiltView-d.y*.22f,32,78); if(Mathf.Abs(dragTurn)>85) { TurnBox(dragTurn>0?-1:1); dragTurn=0; } }
        }
        if(pressed && m.rightButton.wasReleasedThisFrame) { pressed=false; if(!dragging && held) PutBack(); }
        tiltView=Mathf.Clamp(tiltView+tilt*46*dt,32,78);
        Work(7);
        wheelRest-=dt; float w=m.scroll.ReadValue().y;
        if(Mathf.Abs(w)>.01f && wheelRest<=0) { wheelRest=.14f; Rotate(w>0?0:2); }
        bool click=m.leftButton.wasPressedThisFrame; int key=hud.KeyAt(at);
        if(click && key>=0) { Rotate(key); click=false; }
        else if(hud.OnPad(at)) click=false;
        Point(at,click);
    }

    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => finished;
    bool ILevel.Cleared => mode==Mode.Outro;
    string ILevel.LeaveNote => "再進來會從這一箱接著搬";
    string ILevel.Here => Day[Mathf.Clamp(step,0,Day.Length-1)].act switch{ Act.Box=>$"第 {number+1} 箱　{boxes[number].owner}", Act.Ride=>"開車送貨", _=>"壓箱蓋" };
    static readonly string[] Fixed={"things"};
    void ILevel.Keep()
    {
        var k=new Kept{step=step,given=kept.given,photos=kept.photos,leg=kept.leg,spills=kept.spills}; kept=k; if(mode!=Mode.Pack || grid==null) return; foreach(var it in items) if(it.where==PackItem.Where.Falling) return;
        var l=new List<Laid>(); foreach(int id in order) l.Add(new Laid{id=id,turn=items[id].turn,at=items[id].transform.localPosition}); k.laid=l.ToArray(); k.order=order.ToArray(); k.grid=Freeze.Moment(grid,Fixed);
    }
    /// 讀檔：把存檔時已經放好的家當擺回箱子裡。
    void Refill()
    {
        var (g,l,o)=(kept.grid,kept.laid,kept.order); kept.grid=null; kept.laid=null; kept.order=null; if(g==null || l==null || !Freeze.Pour(g,grid,Fixed)) return;
        foreach(var x in l) { var it=items[x.id]; it.Finish(); it.Adopt(carton.transform); it.Turn(x.turn); it.wish=Square(carton.Snap*x.turn); it.Rest(x.at); it.Press(grid.pressed[x.id]); }
        order.Clear(); order.AddRange(o); placedCount=grid.PlacedCount; for(int i=critters.Count-1;i>=0;i--) if(i<grid.fog.Count) { critters[i].cell=grid.fog[i]; critters[i].Hop(Den(grid.fog[i])); } else critters[i].Pop(); for(int y=0;y<grid.H;y++) fullLayer[y]=grid.LayerFull(y);
    }
    void ILevel.Leave() { bool won=((ILevel)this).Cleared; if(won) kept=new(); finished=true; done(won); }
    float ILevel.Runway => mode==Mode.Ride?.9f:0;
    /// 紀念冊：老照片幾張、送貨一次都沒掉。過關時 kept 會清掉，所以留住這一趟自己的那一份。
    Kept day; (int,int) IKeepsake.Gathered { get { int n=0; for(int i=0;i<AllPhotos;i++) n+=day.photos>>i&1; return (n,AllPhotos); } } bool IKeepsake.Feat => day.spills==0;
    void ILevel.Paused() { steerKey=0; }
    void ILevel.Resumed() { pressed=dragging=touching=dragsItem=false; steerKey=0; }

    void Update()
    {
        float dt=Mathf.Min(Time.deltaTime,.05f);
        var k=Keyboard.current; var m=Mouse.current;
        if(k==null || finished) return;
        age+=dt;
        if(mode==Mode.Pack) Keys(k,m,dt);
        if(mode==Mode.Pack) { Answer(); Coach(dt); }
        else if(mode==Mode.Ride) RideTick(k,m,Mathf.Min(Time.deltaTime,.10f)); else if(mode==Mode.Press) LidTick(k,m,dt);
        else if((k.spaceKey.wasPressedThisFrame || m!=null && m.leftButton.wasPressedThisFrame) && age>.6f) fast=true;
        if(mode is Mode.Pack or Mode.Ride or Mode.Press) fast=false;
        if(mode!=Mode.Pack && sayClock>0) { sayClock-=dt*(fast?5:1); if(sayClock<=0) hud.Say(""); }
        if(fast) dt=Mathf.Min(Time.deltaTime*3,.05f);
        foreach(var it in items) if(it && it.gameObject.activeInHierarchy) it.Tick(dt);
        var eye=yard.view.transform.position;
        foreach(Transform t in transform) if(t.TryGetComponent<Carton>(out var c)) c.Tick(dt,eye);
        if(carton && !carton.Van) yard.table.localRotation=Quaternion.Euler(0,carton.yaw,0);
        if(stray) stray.Tick(dt);
        guide.Tick(dt); yard.Tick(dt); PhotoTick(dt);
        if(mode==Mode.Pack)
        {
            var b=boxes[number]; int left=items.Count-placedCount-(given>=0 && b.Gives?1:0);
            hud.Box(number+1,boxes.Length,Places[(int)b.place],b,left);
            hud.Map(grid,b,carton.quarter,held && over?drop:null);
            hud.Card(held?held.thing:hover?hover.thing:null);
        }
        hud.Tick(dt,held);
    }

    void OnDestroy() { if(music) music.Duck(1); }
}
}
