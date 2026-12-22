using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;
using C = UnityEngine.Vector3Int;
using Random = UnityEngine.Random;

namespace MingChuan.Level13_Moving
{
/// 13 T/O 學生宿舍《爆倉大搬家：立體收納》。期末退宿日，把三位室友的家當一件一件拼進紙箱。
/// 滑鼠拿起與放下，Q/E、W/S、A/D 是三個軸各 90 度的翻轉；家當從箱口直直落下，停在碰到的第一個東西上。
/// 裝完就合蓋、貼膠帶、蓋章、滾上貨車，宿舍的紫霧跟著散掉三分之一。沒有時間限制，也不會失敗。
public sealed class MovingDayGame : MonoBehaviour, ILevel
{
    internal enum Mode { Intro, Pack, Seal, Outro }
    const float K=PackItem.Cell;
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
    internal int number;                 // 第幾箱，0 起算
    internal Drop drop;                  // 手上這件現在的落點
    internal bool over;                  // 手上這件是否在紙箱上方
    internal bool finished;
    internal float tiltView=46;
    Transform home;
    float age, sayClock, wheelRest, idle;
    string said="";
    Vector2 press; bool dragging, pressed; float dragTurn;
    bool[] fullLayer=new bool[3];
    int rotations; bool turnedBox;
    Task<Clue> thinking; float thinkingSince;
    // 測試讀取用
    internal int placedCount, rejected, lifted, restarts, snugs, sealedBoxes, hints; internal readonly int[] turnedAxis=new int[3];
    internal Stop lastStop;

    /// 提示：下一件放哪裡，或是要先拿出哪一件。
    internal sealed class Clue { internal Step? step; internal int remove=-1; internal bool stuck; }

    public void Begin(Action<bool> finish)
    {
        done=finish;
        transform.position=new V(12000,150,0);
        yard=gameObject.AddComponent<MovingYard>(); yard.Build();
        home=yard.Group("Belongings",V.zero);
        guide=new GameObject("Guide").AddComponent<PackGuide>(); guide.transform.SetParent(transform,false); guide.Build(yard);
        sound=new GameObject("Sounds").AddComponent<PackSounds>(); sound.transform.SetParent(transform,false); sound.Build();
        hud=new GameObject("Moving HUD",typeof(RectTransform)).AddComponent<PackHud>(); hud.transform.SetParent(transform,false);
        hud.Build("左鍵 拿起／放下　右鍵拖曳或方向鍵 轉紙箱　右鍵 放回墊子　H 提示　R 這一箱重來　Esc 暫停");
        music=FindFirstObjectByType<PalaceMusic>();
        if(music) music.Duck(.75f);
        Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
        boxes=PackBox.All();
        StartCoroutine(Intro());
    }

    // ---------------------------------------------------------------- 流程
    static IEnumerator Wait(float s) { for(float t=0;t<s;t+=Time.deltaTime) yield return null; }
    void Wide(float speed) => yard.Frame(new V(0,2.5f,5),12.6f,5,8,43,speed);
    void Work(float speed) => yard.Frame(new V(0,.72f+.10f*(boxes[number].h-2),.18f),6.5f,tiltView,0,36,speed);

    IEnumerator Intro()
    {
        mode=Mode.Intro; hud.Play(false);
        Wide(1); yard.Cut(); yard.turnGoal=-6; yard.follow=.45f;
        hud.Title("T/O 學生宿舍","爆倉大搬家：立體收納",PackHud.Orange,3.4f);
        yield return Wait(1.3f);
        sound.Play("honk",.6f,.3f);
        yield return Wait(2.0f);
        yield return Open(0);
    }

    IEnumerator Open(int n)
    {
        mode=Mode.Intro; number=n; var b=boxes[n];
        tiltView=n==2?50:46; Work(2.6f);
        fullLayer=new bool[3]; placedCount=0; idle=0;
        var fragile=new bool[b.things.Length]; for(int i=0;i<fragile.Length;i++) fragile[i]=b.things[i].fragile;
        grid=new PackGrid(b.w,b.h,b.d,b.cat,fragile);
        items.Clear();
        yield return Wait(.55f);
        carton=new GameObject("Carton "+(n+1)).AddComponent<Carton>(); carton.transform.SetParent(transform,false); carton.spot=MovingYard.TableTop;
        carton.Build(yard,b,n);
        guide.transform.SetParent(carton.transform,false);
        sound.Play("hop",.8f); sound.Play("Card",.7f);
        hud.Title($"第 {n+1} 箱　{b.title}",b.rule,PackHud.Orange,3.2f);
        yield return Wait(.45f);
        for(int i=0;i<b.things.Length;i++)
        {
            var it=new GameObject(b.things[i].name).AddComponent<PackItem>(); it.transform.SetParent(home,false); it.Build(yard,b.things[i],i);
            it.transform.localPosition=new V(0,1.1f,.1f); items.Add(it);
            var me=it; it.Toss(HomeOf(it),.13f*i,()=>Settle(me,.45f));
        }
        for(float t=0;t<.13f*b.things.Length+.75f;t+=Time.deltaTime) yield return null;
        hud.Play(true); mode=Mode.Pack; tutorial=n==0?0:-1; ruleClock=n==0?0:6;
    }

    V HomeOf(PackItem it) => new(it.thing.home.x,.022f,it.thing.home.y);
    float Pan(V world) => Mathf.Clamp(transform.InverseTransformPoint(world).x*.22f,-.8f,.8f);
    void Settle(PackItem it,float volume) { sound.Play(it.thing.feel.ToString(),volume,Pan(it.transform.position),Random.Range(.96f,1.05f)); PaintedStage.Burst(yard.dust,it.transform.position,4); }

    // ---------------------------------------------------------------- 拿、轉、放
    internal void Pick(PackItem it)
    {
        if(held || mode!=Mode.Pack) return;
        if(it.where==PackItem.Where.Falling || it.where==PackItem.Where.Toss) it.Finish();
        if(it.where==PackItem.Where.Packed)
        {
            int on=grid.Above(it.id);
            if(on>=0) { items[on].Shake(); sound.Play("no",.7f); Tell($"上面壓著「{boxes[number].things[on].name}」，先把它拿起來",2.6f); rejected++; return; }
            grid.Lift(it.id); lifted++; placedCount=grid.PlacedCount;
            for(int y=0;y<grid.H;y++) if(!grid.LayerFull(y)) fullLayer[y]=false;
        }
        else
        {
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
        if(!over) { PutBack(); return; }
        if(!drop.Ok) { Refuse(); return; }
        var it=held; held=null; over=false; guide.Off(); hud.Bubble(false,false,"",Vector2.zero);
        grid.Place(it.id,drop.cells); placedCount=grid.PlacedCount; idle=0;
        float snug=Snug(drop.cells); int nth=placedCount;
        var seat=Carton.Seat(drop.origin,PackGrid.Size(it.shape),grid.W,grid.D);
        it.Fall(seat,()=>Land(it,snug,nth));
        guide.Hint(null,0,0);
        if(tutorial==1) tutorial=2;
    }

    void Refuse()
    {
        rejected++; lastStop=drop.stop; held.Shake(); held.Bounce(.12f); sound.Play("no",.8f);
        Tell(Reason(true),2.8f);
        if(drop.stop==Stop.Cat && carton.cat) { carton.cat.Glare(); sound.Play("meow",.8f,0,.88f); }
        if(drop.blocker>=0) items[drop.blocker].Shake();
    }

    internal string Reason(bool full)
    {
        string n=held.thing.name;
        switch(drop.stop)
        {
            case Stop.TooLong: return full?$"「{n}」這樣太長，放不進箱子，換個方向轉轉看":"太長了，換個方向";
            case Stop.TooHigh: return PackGrid.Size(held.shape).y>grid.H?(full?$"「{n}」這樣太高，蓋子蓋不起來，按 W 或 A 把它放倒":"太高了，把它放倒"):full?"疊在這裡會凸出箱口，蓋子蓋不起來":"會凸出箱口";
            case Stop.Fragile: return full?$"「{boxes[number].things[drop.blocker].name}」是易碎品，上面不能壓東西！":$"會壓破{boxes[number].things[drop.blocker].name}！";
            case Stop.Cat: return full?"宿貓在睡覺！不能壓到牠，留一格給牠呼吸":"宿貓在睡覺！";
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

    void Land(PackItem it,float snug,int nth)
    {
        float w=it.thing.weight;
        carton.Jolt(.55f+.9f*w,it.transform.localPosition.x*(.4f+w)); yard.kick=.12f+.25f*w;
        sound.Play(it.thing.feel.ToString(),.9f,Pan(it.transform.position),1.08f-.18f*w); sound.Note(nth);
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
        if(mode==Mode.Pack && placedCount==items.Count && !held) { mode=Mode.Seal; StartCoroutine(Seal()); }
        else if(tutorial==-1 && ruleClock<=0 && sayClock<=0 && snug<.8f) hud.Say("");
    }

    void TurnBox(int step) { carton.Turn(step); sound.Play("spin",.7f); turnedBox=true; idle=0; if(held) held.wish=Square(carton.Snap*held.turn); }

    void Restart()
    {
        restarts++; guide.Off(); guide.Hint(null,0,0); hud.Bubble(false,false,"",Vector2.zero); held=null; hover=null; over=false; thinking=null;
        int k=0;
        foreach(var it in items)
        {
            if(it.where==PackItem.Where.Falling) it.Finish();
            it.wish=it.thing.pose; it.Glow(0);
            if(grid.placed[it.id]!=null) grid.Lift(it.id);
            if(it.transform.parent!=home) Return(it,.05f*k++); else if(it.where==PackItem.Where.Home) it.SnapHome(HomeOf(it));
        }
        fullLayer=new bool[3]; placedCount=0;
        sound.Play("crumple",.6f); Tell("這一箱重新開始",1.6f);
        if(tutorial>0) tutorial=0;
    }

    // ---------------------------------------------------------------- 提示：背景執行緒用同一套規則找解
    void Hint()
    {
        if(thinking!=null) return;
        var g=new PackGrid(grid); var b=boxes[number]; int prefer=held?held.id:-1; hints++;
        thinkingSince=age; Tell("想一下……",6);
        thinking=Task.Run(()=>Think(b,g,prefer));
    }

    internal static Clue Think(PackBox b,PackGrid g,int prefer)
    {
        var s=new PackSolver(b,g,prefer).Solve(2.5);
        if(s!=null && s.Count>0) return new Clue{step=s[0]};
        // 這樣裝不完了：找找看拿出哪一件就有解
        for(int i=b.things.Length-1;i>=0;i--)
        {
            if(g.placed[i]==null || g.Above(i)>=0) continue;
            var t=new PackGrid(g); t.Lift(i);
            if(new PackSolver(b,t).Solve(.8)!=null) return new Clue{remove=i};
        }
        return new Clue{stuck=true};
    }

    void Answer()
    {
        if(thinking==null || !thinking.IsCompleted) return;
        var c=thinking.IsFaulted?new Clue{stuck=true}:thinking.Result; thinking=null; sound.Play("hint",.9f);
        foreach(var it in items) it.Glow(0);
        if(c.step.HasValue)
        {
            var s=c.step.Value; guide.Hint(s.cells,grid.W,grid.D);
            string n=boxes[number].things[s.id].name; items[s.id].Glow(items[s.id]==held?0:.35f);
            Tell(held && held.id==s.id?$"把「{n}」轉成金色框的樣子，放進去":$"下一件放「{n}」，位置是金色的框",6);
        }
        else if(c.remove>=0) { items[c.remove].Glow(.45f); items[c.remove].Shake(); Tell($"這樣會裝不完，先把「{boxes[number].things[c.remove].name}」拿出來",6); }
        else Tell("這樣會裝不完，多拿幾件出來，或按 R 重來",6);
    }

    // ---------------------------------------------------------------- 封箱、送車、散霧
    IEnumerator Seal()
    {
        mode=Mode.Seal; guide.Off(); guide.Hint(null,0,0); hud.Say(""); sayClock=0;
        yield return Wait(.55f);
        hud.Play(false);
        var c=carton; var b=boxes[number];
        yard.Cheer(true); hud.Pop("裝滿了！",PackHud.Leaf,1.4f); sound.Play("hooray",1);
        for(int y=0;y<grid.H;y++) { guide.Sweep(grid,y); foreach(var it in items) it.Bounce(-.22f); yield return Wait(.24f); }
        c.Face(); yard.Frame(new V(0,.62f+c.height*.45f,-.05f),4.3f,40,0,36,3.2f);
        yield return Wait(.55f);
        yard.Cheer(false);
        // 剩下的空隙用報紙塞滿
        var gaps=grid.Gaps(); var stuffing=new List<Transform>();
        foreach(var g in gaps)
        {
            var p=yard.Copy("Crumple",c.transform); p.localScale=V.one*1.1f; stuffing.Add(p); sound.Play("crumple",.8f);
            var to=Carton.At(g,b.w,b.d); for(float t=0;t<1;t+=Time.deltaTime/.26f) { p.localPosition=to+V.up*(1.3f*(1-t*t)); p.localRotation=Quaternion.Euler(200*t,90*t,0); yield return null; }
            p.localPosition=to; c.Jolt(.3f); sound.Play("Soft",.6f);
        }
        if(c.cat)
        {
            // 宿貓醒來，自己跳出去
            sound.Play("meow",.9f,0,1.05f); c.cat.awake=true; yield return Wait(.5f);
            c.cat.LeaveBed(c.transform); c.cat.transform.SetParent(transform,true); sound.Play("hop",.8f);
            c.cat.Hop(new V(1.62f,.10f,.42f),32,.6f); yield return Wait(.75f); sound.Play("purr",.8f,.3f);
        }
        // 箱壁升起，小蓋、大蓋依序合上
        c.sealing=true; sound.Play("flap",.8f); yield return Wait(.35f);
        c.side=0; sound.Play("flap",1); yield return Wait(.26f); c.Jolt(.35f);
        c.top=0; sound.Play("flap",1.1f,0,.9f); yield return Wait(.30f); c.Jolt(.6f); PaintedStage.Burst(yard.dust,c.transform.TransformPoint(new V(0,c.Lid,0)),12);
        foreach(var it in items) it.gameObject.SetActive(false); foreach(var s in stuffing) s.gameObject.SetActive(false);
        // 膠帶滋啦
        var gun=yard.Copy("TapeGun",c.transform); gun.localScale=V.one*1.25f;
        gun.localPosition=c.TapeEnd(0)+V.up*.5f; for(float t=0;t<1;t+=Time.deltaTime/.16f) { gun.localPosition=c.TapeEnd(0)+V.up*(.5f*(1-t)); yield return null; }
        sound.Play("tape",1.1f);
        for(float t=0;t<1;t+=Time.deltaTime/.52f) { float k=Mathf.SmoothStep(0,1,t); c.Tape(k); gun.localPosition=c.TapeEnd(k); gun.localRotation=Quaternion.Euler(0,0,-14+3*Mathf.Sin(age*70)); yield return null; }
        c.Tape(1); c.Jolt(.35f);
        for(float t=0;t<1;t+=Time.deltaTime/.18f) { gun.localPosition=c.TapeEnd(1)+new V(.8f*t,.7f*t,0); yield return null; }
        Destroy(gun.gameObject);
        // 託運單，再重重蓋章
        c.ShowSlip(); sound.Play("slap",1,-.2f); c.Jolt(.3f); yield return Wait(.38f);
        var tool=yard.Copy("Stamper",c.transform); tool.localScale=V.one*.95f; var at=c.StampAt;
        for(float t=0;t<1;t+=Time.deltaTime/.26f) { tool.localPosition=at+V.up*Mathf.Lerp(.9f,.62f,Mathf.SmoothStep(0,1,t)); yield return null; }
        for(float t=0;t<1;t+=Time.deltaTime/.085f) { tool.localPosition=at+V.up*(.62f*(1-t*t)+.02f); yield return null; }
        tool.localPosition=at+V.up*.02f; c.ShowStamp(); sound.Play("stamp",1.2f); c.Jolt(1.5f); yard.kick=.5f; PaintedStage.Burst(yard.dust,c.transform.TransformPoint(at),18);
        yield return Wait(.14f);
        for(float t=0;t<1;t+=Time.deltaTime/.2f) { tool.localPosition=at+new V(.5f*t,.02f+.9f*t,0); yield return null; }
        Destroy(tool.gameObject);
        sealedBoxes++; PaintedStage.Burst(yard.stars,c.transform.TransformPoint(at),26); hud.Pop("封箱完成！",PackHud.Red,1.2f); sound.Play("snug",.8f);
        yield return Wait(.95f);
        yield return Ship(c);
        if(number<2) yield return Open(number+1); else yield return Outro();
    }

    IEnumerator Ship(Carton c)
    {
        guide.transform.SetParent(transform,false);
        yard.Frame(new V(0,1.5f,2.9f),8.6f,17,-5,44,2.6f);
        yield return Wait(.25f);
        sound.rolling=1; int i=number;
        V a=MovingYard.TableTop, b=new(0,.45f,1.5f), d=new(0,.86f,3.75f), e=new(0,.82f,4.76f), f=new(MovingYard.Slots[i],.82f,4.76f);
        foreach(var (from,to,s) in new[]{(a,b,.45f),(b,d,.85f),(d,e,.35f)}) for(float t=0;t<1;t+=Time.deltaTime/s) { c.spot=V.Lerp(from,to,t)+V.up*(.006f*Mathf.Sin(age*60)); yield return null; }
        sound.rolling=0;
        for(float t=0;t<1;t+=Time.deltaTime/.38f) { c.spot=V.Lerp(e,f,Mathf.SmoothStep(0,1,t)); yield return null; }
        c.spot=f; c.Jolt(.7f); sound.Play("Card",1,Pan(c.transform.position)); PaintedStage.Burst(yard.dust,c.transform.position,14);
        yield return null;
        // 紫霧跟著散掉三分之一
        Wide(2.2f); yield return Wait(.45f);
        yard.ClearFog(i); sound.Play("sweep",1); sound.Play("hooray",.7f); yard.Cheer(true);
        hud.Title(i<2?$"紫霧散掉 {i+1}/3 了":"最後一箱上車！",i==0?"一鵝學長：「呱，宵夜就拜託你們了」":i==1?"狐小紅：「到家我彈一首給你聽！」":"T 宿和 O 宿的紫霧都散了",PackHud.Leaf,2.3f);
        for(int k=0;k<4;k++) { PaintedStage.Burst(yard.stars,transform.TransformPoint(new V(Random.Range(-5f,5f),Random.Range(1.5f,4f),Random.Range(6f,9f))),10); yield return Wait(.45f); }
        yield return Wait(.5f);
        yard.Cheer(false);
    }

    IEnumerator Outro()
    {
        mode=Mode.Outro; Wide(1.6f);
        foreach(var c in GetComponentsInChildren<Carton>()) c.transform.SetParent(yard.truck,true);
        shipped=true;
        sound.Play("wing",1,.1f);
        for(float t=0;t<1;t+=Time.deltaTime/.9f) { yard.wingOpen=1-t; yield return null; }
        yard.wingOpen=0; yard.kick=.3f;
        yield return Wait(.45f);
        sound.Play("honk",.9f,.2f); yard.Cheer(true); hud.Title("一路順風！","四年的家當，全部剛剛好",PackHud.Orange,2.6f);
        yield return Wait(.9f);
        sound.Play("engine",.9f,.2f);
        for(float t=0;t<2.7f;t+=Time.deltaTime)
        {
            yard.truck.localPosition=MovingYard.TruckAt+new V(.5f*4.4f*t*t,.015f*Mathf.Sin(age*38),0);
            if(Random.value<Time.deltaTime*22) PaintedStage.Burst(yard.exhaust,yard.truck.TransformPoint(new V(-2.7f,.4f,.9f)),1);
            yield return null;
        }
        yard.truck.gameObject.SetActive(false);
        if(music) music.Duck(1);
        sound.Play("fanfare",1); hud.Title("淨化完成！","T/O 學生宿舍恢復晴朗，宿貓留守 312 室",PackHud.Leaf,4.2f);
        for(int k=0;k<9;k++) { PaintedStage.Burst(yard.confetti,transform.TransformPoint(new V(Random.Range(-3.5f,3.5f),Random.Range(2.6f,4.4f),Random.Range(1f,4f))),22); yield return Wait(.38f); }
        hud.hud.dark=true;
        yield return Wait(1.0f);
        if(!finished) { finished=true; done(true); }
    }
    bool shipped;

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
        var size=PackGrid.Size(held.shape); bool tipped=held.Tipped;
        if(size.x>grid.W || size.z>grid.D) return grid.Try(held.shape,Mathf.FloorToInt((grid.W-size.x)*.5f),Mathf.FloorToInt((grid.D-size.z)*.5f),tipped);
        Drop best=default; float score=99;
        for(int x=0;x+size.x<=grid.W;x++) for(int z=0;z+size.z<=grid.D;z++)
        {
            var d=grid.Try(held.shape,x,z,tipped);
            float s=Vector2.Distance(at,new Vector2(x+size.x*.5f,z+size.z*.5f))+(d.Ok?0:.62f);
            if(over && drop.origin.x==x && drop.origin.z==z) s-=.12f;     // 停在邊界時不要來回跳
            if(s<score) { score=s; best=d; }
        }
        return best;
    }

    void Point(Vector2 screen,bool click)
    {
        var near0=yard.Pointer(screen); var ray=new Ray(transform.TransformPoint(near0.origin),transform.TransformDirection(near0.direction));
        // 點下去就照剛才看到的預覽放，不重算
        if(click && held && over && drop.cells!=null && shownFor==held.shape && (screen-shownAt).magnitude<Screen.height/180f) { Release(); return; }
        if(held)
        {
            var was=drop.origin; bool had=over;
            shownAt=screen; shownFor=held.shape;
            if(Aim(near0,out var at))
            {
                var b=Best(at); over=true; drop=b;
                if(!had || was!=b.origin) sound.Play("tick",.35f);
                var size=PackGrid.Size(held.shape);
                held.goal=Carton.Seat(b.origin,size,grid.W,grid.D)+V.up*(K*.55f+.012f*Mathf.Sin(age*4));
                guide.Show(b,grid,carton.seen);
                var top=carton.transform.TransformPoint(Carton.Seat(b.origin,size,grid.W,grid.D)+V.up*(size.y*K+K*.55f+.22f));
                hud.Bubble(true,b.Ok,b.Ok?$"第 {b.origin.y+1} 層":Reason(false),yard.view.WorldToScreenPoint(top));
            }
            else
            {
                over=false; guide.Off(); hud.Bubble(false,false,"",Vector2.zero);
                var plane=new Plane(V.up,transform.TransformPoint(new V(0,.42f,0)));
                if(plane.Raycast(ray,out float s)) { var p=transform.InverseTransformPoint(ray.GetPoint(s)); p.x=Mathf.Clamp(p.x,-4.2f,4.2f); p.z=Mathf.Clamp(p.z,-2.4f,3); held.goal=carton.transform.InverseTransformPoint(transform.TransformPoint(p)); }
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
    void Tell(string text,float seconds) { said=text; sayClock=seconds; hud.Say(text); }

    void Coach(float dt)
    {
        sayClock-=dt; ruleClock-=dt; idle+=dt;
        if(sayClock>0) return;
        string s="";
        if(tutorial==0) s="點墊子上的一件家當，把它拿起來";
        else if(tutorial==1) s=over?(drop.Ok?"綠色格子就是它會停的地方，點一下放進去":Reason(true)):"移到紙箱上方，看看它會落在哪裡";
        else if(tutorial==2)
        {
            if(placedCount>=4) tutorial=3;
            s=held?PackGrid.Size(held.shape).y>grid.H?$"「{held.thing.name}」太高了，按 W 或 A 把它放倒":rotations==0?"放不進去就轉一轉：Q E 水平轉，W S A D 翻倒":!turnedBox?"看不清楚裡面？用 ← → 或右鍵拖曳轉紙箱":"":"放錯了也沒關係，箱子裡的家當可以再拿起來";
        }
        else if(ruleClock>0) s=boxes[number].rule;
        else if(held && over && !drop.Ok) s=Reason(true);
        else if(idle>25) s="卡住了嗎？按 H 看一個提示";
        hud.Say(s);
    }

    void Keys(Keyboard k,Mouse m,float dt)
    {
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
    bool ILevel.Cleared => mode==Mode.Outro || mode==Mode.Seal && number==2;
    string ILevel.LeaveNote => "離開的話，三個紙箱都要重新裝";
    void ILevel.Leave() { bool won=((ILevel)this).Cleared; finished=true; done(won); }
    void ILevel.Resumed() { pressed=dragging=false; }

    void Update()
    {
        float dt=Mathf.Min(Time.deltaTime,.05f);
        var k=Keyboard.current; var m=Mouse.current;
        if(k==null || finished) return;
        age+=dt;
        if(mode==Mode.Pack) Keys(k,m,dt);
        if(mode==Mode.Pack) { Answer(); Coach(dt); }
        foreach(var it in items) if(it && it.gameObject.activeInHierarchy) it.Tick(dt);
        var eye=yard.view.transform.position;
        if(!shipped) foreach(Transform t in transform) if(t.TryGetComponent<Carton>(out var c)) c.Tick(dt,eye);
        if(carton) { yard.table.localRotation=mode==Mode.Outro?yard.table.localRotation:Quaternion.Euler(0,carton.yaw,0); }
        if(shipped && carton.cat) carton.cat.Tick(dt);
        guide.Tick(dt); yard.Tick(dt);
        if(mode==Mode.Pack)
        {
            hud.Box(number+1,boxes[number],items.Count-placedCount);
            hud.Map(grid,boxes[number],carton.quarter,held && over?drop:null);
            hud.Card(held?held.thing:hover?hover.thing:null);
        }
        hud.Tick(dt,held);
    }

    void OnDestroy() { if(music) music.Duck(1); }
}
}
