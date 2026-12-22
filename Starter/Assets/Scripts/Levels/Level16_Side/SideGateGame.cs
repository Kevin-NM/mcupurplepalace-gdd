using System;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;

namespace MingChuan.Level16_Side
{
/// 16 側門《紙片摺疊：2D／3D 翻轉》。側門外的街道是一座紙板舞台，Tab 隨時把它壓成一張插畫，再按一次撐開。
/// 2D 沒有遠近：看起來相連就是相連，看起來擋住就是擋住；3D 有遠近：牆只有一張紙厚，後面還藏著東西。
public sealed class SideGateGame : MonoBehaviour, ILevel
{
    internal enum Mode { Intro, Play, Fall, Sew, Win }
    const float ToFlat=.42f, ToDeep=.40f;
    internal static readonly V Spot=new(600,120,-600), Gate=new(194,-3.4f,2.2f);
    static readonly float[] Scatter={5.5f,-4.5f,7.5f,-6.5f,-6,6.5f};    // 六片側門各自散在哪個深度
    Action<bool> done;
    internal SideStage stage; internal SideHud hud; internal SideSounds sound; internal FoldWorld world; internal FoldBody body;
    internal Mode mode; internal float raw, goal;                 // 0 是 3D，1 是 2D；goal 是要翻去哪一邊
    internal int mark, flips, blocked, falls, stars, cranes, sewn; internal bool hasKey, finished;
    readonly bool[] got=new bool[64], found=new bool[3]; FoldLens lens; PalaceMusic music;
    float acc, clock, modeClock, sinceFlip=9, bonk=1, punch, door, yaw, side=1, card=1, stride, mouseIdle, ground, stay, sectionFalls, said, warnClock, bearRun; int combo, tipSection=-1; bool wantJump, carryA, carryD, skipped;
    bool torn; bool AtGate => mode is Mode.Sew or Mode.Win || mode==Mode.Intro && !skipped;
    V was, slip, shown; string tip="";
    readonly float[] raised=new float[16], loose=new float[6];

    public void Begin(Action<bool> finish)
    {
        done=finish; transform.position=V.zero;
        world=new FoldWorld(JsonUtility.FromJson<FoldLayout>(Resources.Load<TextAsset>("SideLayout").text)); body=new FoldBody(world);
        stage=gameObject.AddComponent<SideStage>(); stage.Build(world); lens=stage.lens;
        sound=new GameObject("Sounds").AddComponent<SideSounds>(); sound.transform.SetParent(transform,false); sound.Build();
        hud=new GameObject("Side HUD",typeof(RectTransform)).AddComponent<SideHud>(); hud.transform.SetParent(transform,false); hud.Build("WASD 移動　滑鼠 轉視角　空白鍵 跳　Tab／右鍵 翻頁　R 回檢查點　Esc 暫停");
        transform.position=Spot;
        music=FindFirstObjectByType<PalaceMusic>(); Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false;
        Stand(0); raw=goal=1; mode=Mode.Intro; sewn=6; for(int i=0;i<6;i++) loose[i]=0; hud.Stars(0); hud.Page(false); stage.Door(0); Aim(0,true); hud.Title("側門","紙片摺疊：2D／3D 翻轉",1.6f); Draw(0);
    }

    // ---------------------------------------------------------------- 每一格
    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => done==null;
    bool ILevel.Cleared => finished;
    string ILevel.LeaveNote => "離開的話，縫好的門和星星都要重新來過";
    void ILevel.Leave() => Complete(finished);
    float ILevel.Runway => .6f;

    void Update()
    {
        float dt=Mathf.Min(Time.deltaTime,.1f); clock+=dt; modeClock+=dt; sinceFlip+=dt; stay+=dt;
        var k=Keyboard.current; var m=Mouse.current;
        bool turn=k!=null && k.tabKey.wasPressedThisFrame && !k.altKey.isPressed || m!=null && m.rightButton.wasPressedThisFrame;
        bool jump=k!=null && k.spaceKey.wasPressedThisFrame;
        if(m!=null) Look(m.delta.ReadValue(),dt);
        switch(mode)
        {
            case Mode.Intro:
                // 完整的側門 → 被紫霧撕開 → 撐開才看到六片散在不同深度 → 回到街角。
                if((turn || jump) && modeClock>.5f && !skipped) modeClock=Mathf.Max(modeClock,3.9f);
                if(!torn && modeClock>1.5f) { torn=true; sewn=0; if(modeClock<3.8f) { sound.Play("rip",1); PaintedStage.Burst(stage.goo,World(Gate+new V(0,2.4f,-1)),30); hud.hud.Say("側門被紫霧撕成了六片！"); } }
                if(goal>0 && modeClock>2.3f && modeClock<3.8f) { goal=0; sound.Turn(false,0); }
                if(modeClock>4.0f && !skipped) { skipped=true; hud.hud.Flash(new Color(1,.97f,.89f,1)); Stand(0); raw=goal=0; Aim(0,true); sound.Play("flag",.4f); hud.hud.Say(""); hud.Title("","沿著紙板街，去把側門縫回來",2.6f); }
                if(modeClock>4.25f) { mode=Mode.Play; hud.Show(true); stay=0; }
                break;
            case Mode.Play: Play(dt,k,turn,jump); break;
            case Mode.Fall:
                if(modeClock>.20f && !skipped) { skipped=true; hud.hud.Flash(new Color(.46f,.26f,.72f,1)); Stand(mark); raw=goal=0; bonk=1; Aim(0,true); }
                if(modeClock>.42f) { mode=Mode.Play; sound.Play("flag",.35f); }
                break;
            case Mode.Sew: Sew(dt,turn); break;
            case Mode.Win: if(Win(dt,jump)) return; break;
        }
        raw=Mathf.MoveTowards(raw,goal,dt/(goal>raw?ToFlat:ToDeep));
        if(raw>=1 && goal>=1 && punch<0) { punch=-punch; stage.bear.Bounce(-.45f); PaintedStage.Burst(stage.dust,World(shown),10); }
        Aim(dt,false); Draw(dt);
    }
    V World(V p) => transform.TransformPoint(p);
    void Look(Vector2 d,float dt)
    {
        if(AtGate || raw>.5f) return;
        d=Vector2.ClampMagnitude(d,260); mouseIdle=d.sqrMagnitude>.2f?0:mouseIdle+dt;
        lens.turn=Mathf.Clamp(lens.turn+d.x*.10f,-105,105); lens.tilt=Mathf.Clamp(lens.tilt-d.y*.08f,6,52);
        if(mouseIdle>1.4f && body.vx>2.5f) { lens.turn=Mathf.MoveTowards(lens.turn,0,dt*34); lens.tilt=Mathf.MoveTowards(lens.tilt,21,dt*14); }
    }

    /// 按鍵換成街道方向。翻頁時按著不放的方向鍵保留原本的意思，放開才換成新視角的。
    Vector2 Steer(Keyboard k)
    {
        if(k==null) return Vector2.zero;
        bool w=k.wKey.isPressed || k.upArrowKey.isPressed, s=k.sKey.isPressed || k.downArrowKey.isPressed, a=k.aKey.isPressed || k.leftArrowKey.isPressed, d=k.dKey.isPressed || k.rightArrowKey.isPressed;
        carryA&=a; carryD&=d;
        if(body.flat) return new(Mathf.Clamp((d||w?1:0)-(a||s?1:0),-1,1),0);
        float ahead=(w||carryD?1:0)-(s||carryA?1:0), right=(d&&!carryD?1:0)-(a&&!carryA?1:0), t=Mathf.Abs(lens.turn)<14?0:lens.turn*Mathf.Deg2Rad;
        return Vector2.ClampMagnitude(new Vector2(Mathf.Cos(t),-Mathf.Sin(t))*Mathf.Clamp(ahead,-1,1)+new Vector2(-Mathf.Sin(t),-Mathf.Cos(t))*right,1);
    }

    void Play(float dt,Keyboard k,bool turn,bool jump)
    {
        wantJump|=jump; bonk=Mathf.Min(1,bonk+dt/.30f);
        if(k!=null && k.rKey.wasPressedThisFrame) { Drop(false); return; }
        if(turn) Turn(k);
        if(mode!=Mode.Play) return;
        if(raw==goal)
        {
            var go=Steer(k); bool hold=k!=null && k.spaceKey.isPressed; acc+=dt;
            while(acc>=FoldWorld.Tick)
            {
                acc-=FoldWorld.Tick; was=At; body.Step(go.x,go.y,wantJump,hold); wantJump=false; Happened();
                if(body.late) { Swoosh(k,was); break; }
                if(body.Lost || body.Rolled(body.flat)) { Drop(true); return; }
            }
            Collect(dt);
        }
        if(body.grounded) { for(int i=mark+1;i<world.plan.flags.Length;i++) if(body.x>=world.plan.flags[i].x-.5f) Reach(i); if(body.x>=world.plan.goal && raw==goal) { mode=Mode.Sew; modeClock=0; goal=0; hud.Show(false); hud.hud.Say(""); was=At; wantJump=false; acc=0; } }
        Tips(dt);
    }
    V At => new(body.x,body.y,body.z);
    void Happened()
    {
        if(body.jumped) { sound.Play(body.flat?"jump2":"jump",.6f); stage.bear.Bounce(.5f); PaintedStage.Burst(stage.dust,World(At),4); stride=0; }
        if(body.landed) { float hard=Mathf.Clamp01(body.fell/3); sound.Play("land",.35f+.4f*hard); stage.bear.Bounce(-.22f-.35f*hard); PaintedStage.Burst(stage.dust,World(At),4+(int)(8*hard)); }
        if(body.bumped) sound.Play("step",.8f,0,.7f);
        if(!body.grounded) return;
        stride+=new Vector2(body.vx,body.vz).magnitude*FoldWorld.Tick; if(stride>1.25f) { stride=0; sound.Play("step",.42f,0,UnityEngine.Random.Range(.9f,1.12f)); }
    }

    // ---------------------------------------------------------------- 翻頁
    void Turn(Keyboard k)
    {
        var from=At;
        if(body.Flip()==FoldReply.Blocked) { blocked++; bonk=0; stage.Warn(body.blocker); sound.Play("bonk",.8f); warnClock=2.2f; return; }
        Swoosh(k,from);
    }
    void Swoosh(Keyboard k,V from)
    {
        // 推開的那半步和深度的變化都畫成滑過去；完全攤平時深度沒有意義，直接換。
        slip+=from-At; if(raw>=1) slip.z=0; was=At;
        flips++; combo=sinceFlip<1.9f?combo+1:0; sinceFlip=0; goal=body.flat?1:0; bonk=1; warnClock=0; hud.Page(body.flat); sound.Turn(body.flat,combo);
        if(body.flat) { punch=-1; if(raw<=0) { side=body.vx<-.2f || Mathf.Abs(body.vx)<=.2f && Mathf.Sin(yaw*Mathf.Deg2Rad)<-.2f?-1:1; Aim(0,true); } }
        else if(k!=null) { carryA=k.aKey.isPressed || k.leftArrowKey.isPressed; carryD=k.dKey.isPressed || k.rightArrowKey.isPressed; if(raw>=1) { lens.turn=0; yaw=side*90; } }
        PaintedStage.Burst(stage.dust,World(from+V.up*.6f),6);
    }

    // ---------------------------------------------------------------- 檢查點、掉落與拾取
    void Stand(int i)
    {
        var f=world.plan.flags[i]; body.Place(f.x,f.y,f.z); for(int s=0;s<4;s++) body.Step(0,0,false,false);
        body.jumped=body.landed=false; was=shown=At; slip=V.zero; acc=0; ground=body.y; yaw=90; side=1; lens.turn=0; lens.tilt=21; wantJump=carryA=carryD=false; hud.Page(false);
    }
    void Drop(bool fell)
    {
        if(fell) { falls++; sectionFalls++; sound.Play("fall",.8f); PaintedStage.Burst(stage.goo,World(At+V.up*.4f),26); stage.bear.Hurt(); }
        else sound.Play("rip",.6f);
        mode=Mode.Fall; modeClock=fell?0:.12f; skipped=false; hud.hud.Say("");
    }
    void Reach(int i)
    {
        mark=i; stay=sectionFalls=0; sound.Play("flag",.7f); var f=stage.flags[i].localPosition; PaintedStage.Burst(stage.shine,World(f+V.up*2),14); hud.Title("",world.plan.flags[i].name,1.8f);
    }
    void Collect(float dt)
    {
        for(int i=0;i<stage.stars.Length;i++) if(!got[i] && Mathf.Abs(world.plan.stars[i].x-body.x)<2 && body.Touch(world.plan.stars[i],.45f)) { got[i]=true; stage.stars[i].gameObject.SetActive(false); hud.Stars(++stars); sound.Play("star",.55f,0,1+.04f*(stars%6)); PaintedStage.Burst(stage.shine,World(Seen(world.plan.stars[i])),7); }
        for(int i=0;i<3;i++) if(!found[i] && body.Touch(world.plan.cranes[i],.45f)) { found[i]=true; cranes++; stage.cranes[i].gameObject.SetActive(false); hud.Crane(i); sound.Play("crane",.9f); hud.Title("",$"找到紙鶴　{cranes}／3",1.8f); PaintedStage.Burst(stage.shine,World(Seen(world.plan.cranes[i])),22); }
        if(!hasKey && body.Touch(world.plan.key,.45f)) { hasKey=true; stage.key.gameObject.SetActive(false); hud.Key(true); sound.Play("key",1); PaintedStage.Burst(stage.shine,World(Seen(world.plan.key)),26); stay=0; }
        if(hasKey && door<=0 && body.AtShutter) { door=.001f; sound.Play("door",.9f); hud.Key(false); }
        if(door>0 && door<1) { door=Mathf.Min(1,door+dt/.8f); stage.Door(door); if(door>.45f) world.open=true; }
    }
    V Seen(FoldSpot s) => new(s.x,s.y,body.flat?body.z-1:s.z);

    // ---------------------------------------------------------------- 提示：只說眼前這一步，卡久了才講明白
    void Tips(float dt)
    {
        warnClock-=dt; if(warnClock>0) { hud.hud.Say("這張紙太大，壓不下去。往空的地方走一步"); return; }
        string t=Hint(out bool plain); if(t!=tip) { tip=t; said=0; } said+=dt; hud.hud.Say(said<11 || plain?t:"");
    }
    string Hint(out bool plain)
    {
        float x=body.x; bool f=body.flat; plain=stay>26 || sectionFalls>=3;
        switch(mark)
        {
            case 0:
                if(x<6.4f) return f?"":clock<4 || flips>0?"":"WASD 走路，空白鍵跳過盆栽";
                if(f && x<8.2f) return "招牌擋住了。按 Tab 撐開，看看它有多薄";
                if(x<12.6f) return f?"":"招牌只有一張紙厚，從旁邊繞過去";
                if(!f && x<27) return x<20?"橋斷在兩邊。按 Tab（或滑鼠右鍵）把世界壓扁":"前面還有路嗎？壓扁看看";
                if(f && x<20.9f) return "遠近不見了，兩座橋連成一條，直接走過去"; return "";
            case 1:
                if(f && x<38.4f) return "招牌連成一面牆。按 Tab 撐開，從旁邊繞";
                if(!f && x<38.4f) return "";
                if(!f) return plain?"站在對街攤子的正前方按 Tab，攤車和雨棚就是樓梯":"圍牆太高了。對街的攤子，看起來像什麼？";
                return x<47?"跳上攤車，再跳上雨棚，翻過圍牆":"";
            case 2:
                if(hasKey) return door>0?"":!f && body.y>2?"":f && x>61 && body.y>2?"":"拿到鑰匙了！去開右邊的鐵捲門";
                if(f && x<55.7f) return "房子攤平以後，外牆進不去。撐開再找路";
                if(f) return body.y>2.5f?"往右跳，就能拿到鑰匙":plain?"踩書桌，再跳上書架":"現在你在房子裡面了。鑰匙掛在哪裡？";
                return plain?"從房子旁邊走到書桌前，站在兩面牆中間再按 Tab":"鑰匙掛在搆不到的地方。壓扁之前，先想好站在哪裡";
            case 3:
                if(x<94) return f?(x<79?"木板只會前後晃，壓扁以後就不動了":""):plain?"站在碼頭邊按 Tab，三塊木板會排成一條路":"木板晃個不停。壓扁之後，它還會動嗎？";
                return f?(x<98?"紫霧紙輪擋住整條路。撐開看看它有多厚":x<101?"快撐開！紙輪從側面看只有一張紙厚":""):x<100.5f?"從紙輪旁邊走過去":x<109?"過了紙輪，再壓扁一次就能換到另一座橋":"";
            case 4: return stay<7 || plain && sectionFalls>=2?"路斷了就壓扁，紙牆擋住就撐開。邊跑邊翻頁！":"";
            case 5: return x>157.5f?"":plain?"撐開起跳，飛過電線桿以後，人還在空中時按 Tab":"電線桿太高，對面又太遠。人在半空也能翻頁";
            case 6:
                if(x<168.6f) return ""; if(body.y>2.5f) return f && x>173.4f?"這條是死路。退回去，換個方法下去":plain?"撐開，從高台前端往前跳，掉到一半再按 Tab":"遠處的板子蓋住了下面那條路。怎麼從它底下鑽過去？"; return body.y<-1?"側門就在前面！":"";
        }
        return "";
    }

    // ---------------------------------------------------------------- 縫側門：每翻一次頁就縫一針
    void Sew(float dt,bool turn)
    {
        body.x=Mathf.MoveTowards(body.x,188.6f,dt*3); body.z=Mathf.MoveTowards(body.z,.7f,dt*4); was=At; slip=V.Lerp(slip,V.zero,dt*6);
        body.vx=body.vz=0; yaw=Mathf.LerpAngle(yaw,95,dt*5);
        if(modeClock>.9f && sewn==0) hud.hud.Say("側門散成六片了！按 Tab 翻頁，一針一針把它縫回來"); if(sewn>0) hud.hud.Say(sewn<6?$"再翻一次，線就穿過去了　{sewn}／6":"");
        wantTurn=turn && modeClock>.7f || wantTurn;
        if(wantTurn && sewn<6 && Mathf.Abs(raw-goal)<.35f)
        {
            wantTurn=false; goal=1-goal; body.flat=goal>0; sinceFlip=0; flips++; if(body.flat) punch=-1; sound.Turn(body.flat,sewn); sound.Play("stitch"+sewn,1.1f); sewn++; stage.bear.Bounce(.4f); modeClock=1;
            PaintedStage.Burst(stage.shine,World(Gate+new V(0,.55f+(sewn-1)*.78f,-1)),16);
        }
        if(sewn==6 && raw==goal && modeClock>1.75f) { mode=Mode.Win; modeClock=0; skipped=false; finished=true; hud.hud.Say(""); hud.hud.Flash(new Color(1,.97f,.85f,.9f)); sound.Play("win",1.1f); if(music) music.Narrow(0); stage.bear.cheering=true; for(int i=0;i<5;i++) PaintedStage.Burst(stage.confetti,World(Gate+new V(-5+i*2.5f,5.6f,-2)),26); }
    }
    bool wantTurn, gateOn=true;
    bool Win(float dt,bool jump)
    {
        foreach(var f in stage.friends) f.Come(Gate,modeClock-.7f);
        if(modeClock>3.4f && goal<1) { goal=1; punch=-1; sound.Turn(true,4); }
        if(modeClock>3.9f && !skipped) { skipped=true; hud.Title("側門縫好了！",$"星星 {stars}／{stage.stars.Length}　紙鶴 {cranes}／3",4.2f); for(int i=0;i<4;i++) PaintedStage.Burst(stage.confetti,World(Gate+new V(-5+i*3.2f,6.4f,-2)),22); }
        if(modeClock>8.2f || jump && modeClock>4.8f) { Complete(true); return true; }
        return false;
    }

    // ---------------------------------------------------------------- 鏡頭與畫面
    void Aim(float dt,bool snap)
    {
        slip=V.Lerp(slip,V.zero,snap?0:1-Mathf.Exp(-14*dt)); shown=V.Lerp(was,At,mode==Mode.Play && raw==goal?Mathf.Clamp01(acc/FoldWorld.Tick):1)+slip;
        bool end=AtGate; float grip(float r) => snap?1:1-Mathf.Exp(-r*dt);
        ground=body.grounded?body.y:Mathf.Clamp(ground,body.y-2.3f,body.y+.3f);
        V a=shown+new V(0,1.35f,0), b=new(shown.x+(raw>0?1.7f*side:1.7f),ground+2.15f,shown.z);
        if(end) { a=Gate+new V(-1.6f,2.6f,-1); b=Gate+(mode==Mode.Intro?new V(1.2f,4.5f,-1.2f):new V(.6f,3.4f,-1.2f)); }
        lens.look3=new(Mathf.Lerp(lens.look3.x,a.x,grip(end?2.6f:16)),Mathf.Lerp(lens.look3.y,a.y,grip(end?2.6f:8)),Mathf.Lerp(lens.look3.z,a.z,grip(end?2.6f:12)));
        bool still=raw<=0 && !end; lens.look2=new(Mathf.Lerp(lens.look2.x,b.x,still?1:grip(end?2.6f:5.5f)),Mathf.Lerp(lens.look2.y,b.y,still?1:grip(end?2.6f:5)),end?Mathf.Lerp(lens.look2.z,b.z,grip(4)):b.z);
        // 2D 看著的點永遠跟得上人：再快也不會跑出畫面。
        if(!end) { lens.look2.x=Mathf.Clamp(lens.look2.x,shown.x-3.2f,shown.x+3.2f); lens.look2.y=Mathf.Clamp(lens.look2.y,shown.y-2.2f,shown.y+2.6f); }
        float wide=end && mode==Mode.Intro?1.38f:mode==Mode.Sew?1.46f:mode==Mode.Win?1.44f:1; lens.wide=Mathf.Lerp(lens.wide,wide,snap?1:grip(end?2.2f:9));
        lens.skew=Mathf.Lerp(lens.skew,end?-56:FoldLens.Skew,snap?1:grip(end?2.0f:6)); if(end) { lens.turn=Mathf.Lerp(lens.turn,0,grip(3)); lens.tilt=Mathf.Lerp(lens.tilt,15,grip(2)); }
        if(punch>0) punch=Mathf.Max(0,punch-dt*3.4f); lens.punch=punch>0?-.030f*punch*Mathf.Cos((1-punch)*9):0;
        lens.shake=bonk<1?1-bonk:mode==Mode.Intro?Mathf.Clamp01(2.2f-modeClock)*(modeClock>1.5f?1:0):0; float press=raw<=0 && bonk<1?.17f*Mathf.Sin(Mathf.PI*bonk):0; lens.fold=stage.fold=Mathf.Max(raw,press);
        stage.chest=end?V.Lerp(shown,new V(Gate.x,shown.y,Gate.z),grip(99))+V.up*.75f:shown+V.up*.75f; stage.peek=end?0:1;
        lens.Aim();
    }

    void Draw(float dt)
    {
        // 小熊：3D 朝著跑的方向，2D 固定側臉，轉身時像紙片一樣翻面。
        float speed=new Vector2(body.vx,body.vz).magnitude; bool moving=raw==goal;
        if(raw>=.5f) { if(mode==Mode.Play && Mathf.Abs(body.vx)>.4f) side=Mathf.Sign(body.vx); card=Mathf.MoveTowards(card,side,dt*11); }
        else { if(speed>.4f && mode==Mode.Play) yaw=Mathf.LerpAngle(yaw,Mathf.Atan2(body.vx,body.vz)*Mathf.Rad2Deg,1-Mathf.Exp(-16*dt)); card=Mathf.MoveTowards(card,1,dt*9); }
        stage.hero.localPosition=shown; stage.hero.localScale=new(Mathf.Abs(card)<.06f?.06f:card,1,1); stage.bear.transform.localRotation=Quaternion.Euler(0,Mathf.LerpAngle(mode==Mode.Win?205:yaw,mode==Mode.Win?180:122,raw),0);
        bearRun=Mathf.Lerp(bearRun,Mathf.Clamp01(speed/FoldBody.Run),1-Mathf.Exp(-14*dt)); stage.hero.gameObject.SetActive(!(mode==Mode.Intro && !skipped) && !(mode==Mode.Fall && !skipped && modeClock>.10f));
        stage.bear.Pose(bearRun,body.grounded || mode is Mode.Sew or Mode.Win,body.vy,moving?dt:dt*.2f);
        for(int i=0;i<raised.Length && i<stage.flags.Length;i++) { raised[i]=Mathf.MoveTowards(raised[i],i<=mark?1:0,dt*2.6f); stage.Raise(i,raised[i],clock); }
        float spin=(1-raw)*(clock*110%360);
        for(int i=0;i<stage.stars.Length;i++) if(!got[i] && Mathf.Abs(world.plan.stars[i].x-shown.x)<60) { var s=world.plan.stars[i]; stage.stars[i].localPosition=new(s.x,s.y+.09f*Mathf.Sin(clock*3+i),s.z); stage.stars[i].localRotation=Quaternion.Euler(0,spin+(1-raw)*i*25,0); }
        for(int i=0;i<3;i++) if(!found[i]) stage.cranes[i].localRotation=Quaternion.Euler(0,(1-raw)*(90+40*Mathf.Sin(clock*1.3f+i)),8*Mathf.Sin(clock*2.2f+i));
        if(!hasKey) { var s=world.plan.key; stage.key.localPosition=new(s.x,s.y+.10f*Mathf.Sin(clock*2.6f),s.z); stage.key.localRotation=Quaternion.Euler(0,(1-raw)*(60+50*Mathf.Sin(clock*1.7f)),10*Mathf.Sin(clock*2)); }
        stage.Move(clock); stage.shutter.gameObject.SetActive(door<1 || raw>0 || shown.x<71.2f); if(AtGate) stage.Quiet(); else stage.Held(body,shown,moving);
        Gates(dt); stage.Tick(dt); hud.Tick(dt); if(music && mode!=Mode.Win) music.Narrow(raw*.8f);
    }
    void Gates(float dt)
    {
        bool near=AtGate || shown.x>140; if(near!=gateOn) { gateOn=near; stage.tear.Show(near); foreach(var g in stage.gate) g.gameObject.SetActive(near); } if(!near) return;
        for(int i=0;i<6;i++)
        {
            loose[i]=Mathf.MoveTowards(loose[i],i<sewn?0:1,dt*2.6f); float o=Mathf.SmoothStep(0,1,loose[i]), d=o*(1-stage.fold);
            float open=mode==Mode.Win && i>3?Mathf.SmoothStep(0,1,(modeClock-.25f)/.9f)*3.5f*(i==4?-1:1):0;
            stage.gate[i].localPosition=Gate+new V(open,.18f*d*Mathf.Sin(clock*1.8f+i*1.3f)+d*.18f,Scatter[i]*o+(open!=0?.25f:0)); stage.gate[i].localRotation=Quaternion.Euler(0,d*9*Mathf.Sin(clock*1.1f+i*2),0);
        }
        float left=1-sewn/6f; stage.haze=mode==Mode.Win?Mathf.MoveTowards(stage.haze,0,dt*1.2f):Mathf.MoveTowards(stage.haze,.25f+.75f*left,dt*.6f);
        stage.tear.Set(Gate+new V(0,.05f,-.42f),mode==Mode.Win?0:(torn?1.5f*Mathf.Pow(left,.8f)+.04f:0),torn?sewn:0,mode==Mode.Win?Mathf.Clamp01(1-modeClock*1.6f):1,clock,dt);
    }

    void Complete(bool won) { if(done==null) return; var d=done; done=null; Shader.SetGlobalVector("_Fold",V.zero); d(won); }
}
}
