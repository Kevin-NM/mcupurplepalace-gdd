using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;

namespace MingChuan.Level07_Language
{
/// 07 觀光語文大樓《紙雕海關：地球蓋章台》。聽線索、轉地球儀、比對證件，再「啪」一聲蓋章。
public sealed partial class GlobeCustomsGame : MonoBehaviour, ILevel
{
    enum Mode { Intro, Walk, Inspect, Judge, Hunt, Crush, Lost, Won }
    enum Verdict { None, Approved, Caught, Fooled, Timeout }
    static readonly int[] shift={2,3,3,4};
    static readonly Flaw[][] plans={
        new[]{Flaw.None,Flaw.None}, new[]{Flaw.Ticket,Flaw.None,Flaw.Ticket},
        new[]{Flaw.Photo,Flaw.Date,Flaw.None}, new[]{Flaw.Bag,Flaw.Tail,Flaw.Photo,Flaw.None}};
    static readonly V deskEye=new(0,3.15f,-2.75f), deskLook=new(0,2.33f,0), wideEye=new(0,4.3f,-7.0f), wideLook=new(0,2.35f,3);

    public event Action OnLevelCleared, OnLevelExited;
    Mode mode;
    Verdict verdict;
    Action<bool> done;
    CustomsStage stage;
    GlobeDesk globe;
    Paperwork papers;
    StampHand hand;
    BearRig bear;
    Camera view;
    readonly List<PaperTraveler> line=new(), folk=new();
    readonly List<TravelCase> todo=new();
    readonly HashSet<Proof> bossProofs=new();
    PaperTraveler guest;
    FogImpostor boss;
    Transform suitcase;
    TravelCase current;
    int phase, progress, lives, streak, hits, escapes;
    float patience, patienceMax, dt, freeze, shake, caseAge;
    bool rain, ended, bossOpen;

    public void Begin(Action<bool> finish)
    {
        done=finish;
        transform.position=new V(5200,110,0);
        rain=(WeatherRuleHub.Instance?.Latest?.weather ?? "").Contains("雨");
        stage=gameObject.AddComponent<CustomsStage>();
        stage.Build(rain);
        view=stage.view;
        T Make<T>(string name) where T:Component { var g=new GameObject(name); g.transform.SetParent(transform,false); return g.AddComponent<T>(); }
        globe=Make<GlobeDesk>("Globe desk"); globe.Build(stage);
        papers=Make<Paperwork>("Documents"); papers.Build(stage);
        hand=Make<StampHand>("Stamps"); hand.Build(stage);
        bear=Make<BearRig>("Bear"); bear.Build(stage);
        bear.transform.localPosition=new(0,.40f,-2.1f);
        var cap=stage.Take("OfficerCap");
        cap.SetParent(stage.Find("Bear_Head pivot"),false);
        cap.localPosition=new(0,.80f,-.02f);
        BuildMarker();
        sound=SoundBoard.Open(transform,"Customs");
        Hud();
        globe.tick=()=>sound.Play("globe_tick",Mathf.Lerp(.55f,1,globe.Speed/240),.35f);
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        seen=eye=wideEye; faced=look=wideLook;
        StartShift(0,true);
    }

    void StartShift(int first,bool intro)
    {
        StopAllCoroutines();
        foreach(var t in line) Destroy(t.gameObject);
        foreach(var t in folk) if(t) Destroy(t.gameObject);
        line.Clear(); folk.Clear(); todo.Clear(); bossProofs.Clear();
        if(guest) Destroy(guest.gameObject);
        if(boss) Destroy(boss.gameObject);
        if(suitcase) Destroy(suitcase.gameObject);
        guest=null; boss=null; suitcase=null; current=null; note=null; next=null;
        phase=first; lives=3; streak=hits=escapes=0; bossOpen=false;
        progress=0;
        for(int i=0;i<first;i++) progress+=shift[i];
        verdict=Verdict.None;
        freeze=shake=patience=patienceMax=0;
        if(first==0) globe.Select(-1);
        hand.Hold(-1);
        papers.Hide(); papers.Checklist(first);
        stage.Calm(); stage.scanning=first==3; stage.Scan(null);
        stage.bubble.localScale=V.zero;
        Hush();
        mode=Mode.Intro;
        StartCoroutine(Play(intro));
    }

    /// 打擊停頓時 dt 為零，流程也跟著停住。
    IEnumerator Wait(float seconds) { for(float t=0;t<seconds;t+=dt) yield return null; }

    IEnumerator Play(bool intro)
    {
        if(intro)
        {
            Prepare();
            hud.Shout("紙雕海關",gold,1.7f);
            sound.Play("bell");
            yield return Wait(2.0f);
        }
        eye=deskEye; look=deskLook;
        for(;phase<4;phase++) yield return Shift();
        yield return Boss();
        yield return Win();
    }

    void Prepare()
    {
        var plan=new List<Flaw>(plans[phase]);
        // 每段第一位示範新規定，其餘順序打散。
        for(int i=1;i<plan.Count;i++) { int j=UnityEngine.Random.Range(i,plan.Count); (plan[i],plan[j])=(plan[j],plan[i]); }
        foreach(var f in plan) Arrive(TravelCase.Make(f,phase==3),todo.Count);
        LineUp();
    }

    void Arrive(TravelCase c,int at)
    {
        todo.Insert(at,c);
        int slot=Mathf.Min(line.Count,guest?at-1:at);
        var t=Doll(c.look,c);
        t.Seat(new V(9.5f+line.Count*1.4f,0,7.2f));
        line.Insert(slot,t);
    }

    static V Place(int i) => i switch { 0=>new(1.95f,0,4.4f), 1=>new(3.4f,0,5.1f), 2=>new(4.9f,0,5.8f), _=>new(8.8f,0,7) };
    void LineUp() { for(int i=0;i<line.Count;i++) line[i].Go(Place(i)); }

    PaperTraveler Doll(Look looks,TravelCase data)
    {
        var t=new GameObject("Traveler").AddComponent<PaperTraveler>();
        t.transform.SetParent(transform,false);
        t.Build(stage,looks,data);
        return t;
    }

    void Issue()
    {
        var sitter=Doll(current.photo,null);
        sitter.Tick(0);
        papers.Put(current,stage.Shoot(sitter.gameObject,0));
        sound.Play("papers");
        Say(current.hello,current.voice);
    }

    IEnumerator Shift()
    {
        mode=Mode.Walk;
        papers.Checklist(phase);
        stage.scanning=phase==3;
        if(todo.Count==0) Prepare();
        if(phase>0)
        {
            hud.Shout(phase switch { 1=>"注意冒牌旅客！", 2=>"新規定！", _=>"X 光機啟動！" },phase==1?pink:gold,1.7f);
            sound.Play("rule");
            Note(phase switch { 1=>"機票和他說的地方不同？拿紅章蓋在機票上", 2=>"比對照片，也看日曆確認效期。哪裡不對就蓋哪裡", _=>"看左邊螢幕的行李，也留意旅客背後" },5);
            yield return Wait(1.2f);
        }
        while(todo.Count>0) yield return Serve();
    }

    IEnumerator Serve()
    {
        mode=Mode.Walk;
        current=todo[0];
        guest=line[0]; line.RemoveAt(0);
        guest.Go(CustomsStage.Counter);
        LineUp();
        while(!guest.ready) yield return null;
        Issue();
        if(phase==3)
        {
            suitcase=stage.Copy("Case",transform);
            stage.Skin(suitcase,"LibCoat").SetColor("_Tint",guest.Coat);
            suitcase.localPosition=V.down*9;
            caseAge=0;
        }
        verdict=Verdict.None;
        patienceMax=phase switch { 2=>50, 3=>45, _=>0 };
        if(patienceMax>0 && rain) patienceMax+=5;
        patience=patienceMax;
        mode=Mode.Inspect;
        while(verdict==Verdict.None) yield return null;
        if(mode!=Mode.Lost) mode=Mode.Judge;
        patienceMax=0;
        yield return Wait(.32f);
        hand.Hold(-1);
        yield return verdict switch { Verdict.Approved=>Depart(), Verdict.Caught=>Expel(), _=>Slip() };
        folk.Add(guest);
        guest=null; current=null;
        todo.RemoveAt(0);
        if(suitcase) { Destroy(suitcase.gameObject); suitcase=null; }
        stage.Scan(null);
        yield return Wait(.15f);
    }

    string Flight => "PP-"+(progress*7+101);

    IEnumerator Depart()
    {
        guest.Cheer(true);
        Say(UnityEngine.Random.value<.5f?"謝謝！那我出發囉！":"印章好漂亮！再見！",current.voice);
        stage.Depart(Flight,current.target,"<color=#5CFFB0>登機</color>");
        progress++;
        yield return Wait(.75f);
        papers.Return();
        yield return Wait(.35f);
        Hush();
        guest.Fold();
        sound.Play("fold");
        yield return Wait(.6f);
        sound.Play("plane");
        yield return Wait(.7f);
    }

    IEnumerator Expel()
    {
        Say("啊！被拆穿了！",current.voice*.7f);
        Note(current.Reason,3.2f);
        stage.Depart(Flight,current.ticket,"<color=#FF6A78>退件</color>");
        progress++;
        yield return Wait(.6f);
        papers.Return();
        guest.Unmask(false);
        sound.Play("torn_off");
        yield return Wait(.5f);
        Hush();
        yield return Wait(.9f);
        sound.Play("sparkle");
    }

    /// 放走冒牌旅客或讓人久等都不算數，同樣的考題換一位再來。
    IEnumerator Slip()
    {
        bool fooled=verdict==Verdict.Fooled;
        Say(fooled?"嘻嘻嘻，謝謝放行！":"等太久了，我不等了！",fooled?.6f:current.voice);
        if(fooled) { guest.Unmask(true); sound.Play("laugh"); } else guest.Upset();
        papers.Return();
        yield return Wait(1.5f);
        Hush();
        if(!fooled) { guest.Go(new V(-9,0,4.6f)); yield return Wait(.8f); }
        while(mode==Mode.Lost) yield return null;
        Arrive(TravelCase.Make(current.flaw,phase==3),1);
        LineUp();
    }

    IEnumerator Boss()
    {
        mode=Mode.Walk;
        phase=4;
        papers.Checklist(4);
        stage.alarm=.55f;
        stage.scanning=false;
        hud.Shout("超可疑的旅客！",new Color(.92f,.62f,1),1.8f);
        sound.Play("laugh_big");
        boss=new GameObject("Impostor").AddComponent<FogImpostor>();
        boss.transform.SetParent(transform,false);
        boss.Build(stage,true);
        boss.Seat(new V(9,.95f,5)); boss.speed=2.4f; boss.size=.94f;
        boss.goal=new V(.12f,.95f,2.75f);
        yield return Wait(2.0f);
        current=TravelCase.Boss();
        var sitter=new GameObject("Boss photo").AddComponent<FogImpostor>();
        sitter.Build(stage,false);
        sitter.size=.80f; sitter.Tick(0);
        papers.Put(current,stage.Shoot(sitter.gameObject,1.12f));
        sound.Play("papers");
        Say(current.hello,current.voice);
        bossOpen=true;
        mode=Mode.Inspect;
        string[] lines={"帽、帽子只是被風吹走！","那副眼鏡……是流行款！","不！我的風衣！"};
        for(int n=0;n<3;)
        {
            while(bossProofs.Count<=n) yield return null;
            Say(lines[n++],.5f);
            boss.Strip();
        }
        mode=Mode.Judge;
        yield return Wait(1.1f);
        bossOpen=false;
        papers.Return();
        Hush();
        PaintedStage.Burst(stage.smoke,boss.Center,60);
        hud.Shout("現出原形！",pink,1.3f);
        sound.Play("laugh_big");
        shake=.4f; stage.alarm=1;
        boss.goal=new V(.12f,-2.6f,3.0f); boss.speed=4;
        yield return Wait(1.2f);
        yield return Hunt();
        yield return Crush();
    }

    /// 紫霧到處探頭，看準了蓋紅章。
    IEnumerator Hunt()
    {
        hand.Hold(1);
        mode=Mode.Hunt;
        hud.Shout("探頭就蓋章！",gold,1.4f);
        int spot=-1;
        while(hits<3)
        {
            int next=UnityEngine.Random.Range(0,spot<0?4:3);
            if(spot>=0 && next>=spot) next++;
            spot=next;
            V at=FogImpostor.spots[spot];
            boss.size=FogImpostor.spots[spot].w;
            boss.Seat(at+V.down*2.6f);
            boss.goal=at; boss.speed=11;
            sound.Play("pop_up",1,Mathf.Clamp(at.x*.18f,-.7f,.7f));
            int before=hits;
            for(float t=0;t<2.0f-.30f*hits && hits==before;t+=dt) yield return null;
            if(hits>before) yield return Wait(.65f);
            else
            {
                escapes++;
                sound.Play("laugh");
                if(escapes%3==0) Hurt("探頭三次都沒蓋到"); else Note("被牠躲掉了，再來！",1.2f);
            }
            boss.goal=at+V.down*2.8f; boss.speed=9;
            yield return Wait(.45f);
            while(mode==Mode.Lost) yield return null;
        }
    }

    IEnumerator Crush()
    {
        mode=Mode.Crush;
        hand.Hold(-1);
        boss.size=1.15f;
        boss.Seat(new V(0,-3,4.4f)); boss.goal=new V(0,.05f,4.4f); boss.speed=5;
        eye=new V(0,3.5f,-3.4f); look=new V(0,2.5f,3);
        sound.Play("laugh_big");
        yield return Wait(1.1f);
        boss.scared=true;
        hud.Shout("最後一章！",gold,1.1f);
        var giant=stage.Copy("StampRed",transform);
        giant.localScale=V.one*6;
        void Drop(float y) => giant.localPosition=new(0,y,4.4f);
        for(float t=0;t<1;t+=dt/.85f) { Drop(Mathf.Lerp(13,5.0f,t)); yield return null; }
        yield return Wait(.28f);
        for(float t=0;t<1;t+=dt/.13f) { Drop(Mathf.Lerp(5.0f,.02f,t*t)); yield return null; }
        Drop(.02f);
        shake=1.1f; freeze=.10f;
        sound.Play("stamp_giant");
        hud.Flash(new Color(1,.95f,.85f,.8f));
        hud.Shout("啪！！",pink,1.2f);
        PaintedStage.Burst(stage.smoke,transform.TransformPoint(new V(0,.5f,4.0f)),70);
        PaintedStage.Burst(stage.stars,transform.TransformPoint(new V(0,.8f,3.4f)),60);
        Destroy(boss.gameObject);
        boss=null;
        // 壓成一張貼紙，紅章印在臉上。
        var flat=stage.Group("Flat fog",new V(0,.75f,3.0f));
        stage.Copy("FogBody",flat); stage.Copy("FogDizzy",flat);
        flat.localRotation=Quaternion.Euler(62,0,0);
        flat.localScale=V.one*1.35f;
        stage.Card("Mark",stage.Square(1.5f),stage.Ink(0,Resources.Load<Texture2D>("LibMark8"),redInk),flat).transform.localPosition=new(0,1.02f,-.24f);
        flat.gameObject.SetActive(false);
        yield return Wait(.45f);
        flat.gameObject.SetActive(true);
        for(float t=0;t<1;t+=dt/.5f) { Drop(Mathf.Lerp(.02f,14,t*t)); yield return null; }
        Destroy(giant.gameObject);
        yield return Wait(.8f);
        PaintedStage.Burst(stage.smoke,flat.position,50);
        PaintedStage.Burst(stage.twinkle,flat.position+V.up,2);
        Destroy(flat.gameObject);
    }

    IEnumerator Win()
    {
        mode=Mode.Won;
        stage.alarm=0;
        stage.Celebrate();
        eye=wideEye+V.up*.1f; look=wideLook+V.up*.25f;
        hud.Shout("全員出發！",gold,2.4f);
        sound.Play("win");
        bear.cheering=true;
        foreach(var t in folk) if(t) Destroy(t.gameObject);
        folk.Clear();
        for(int i=0;i<6;i++)
        {
            var t=Doll(TravelCase.Make(Flaw.None,false).look,null);
            t.Seat(new V(-4.6f+i*1.85f,0,3.3f+i%2*1.3f));
            t.Cheer(true);
            folk.Add(t);
        }
        var planes=new List<(Transform body,V[] path,float start)>();
        for(int i=0;i<22;i++)
        {
            var p=stage.Copy("PaperPlane",transform);
            stage.Skin(p,"LibCoat").SetColor("_Tint",Color.HSVToRGB(UnityEngine.Random.value,.45f,1));
            p.gameObject.SetActive(false);
            float R(float a,float b) => UnityEngine.Random.Range(a,b);
            float x=R(2.4f,6)*(i%2*2-1); // 從小熊兩側飛過
            planes.Add((p,new[]{new V(x*.8f,R(1.5f,4.5f),-8.5f),new V(x,R(2.6f,4.4f),-1),new V(-x*.5f,R(3.4f,4.8f),5),new V(x*.35f,R(3.6f,4.6f),12),new V(x*1.8f,R(7,13),34)},i*.17f));
        }
        for(float t=0;t<6;t+=dt)
        {
            foreach(var (p,path,start) in planes)
            {
                float u=(t-start)/2.6f;
                p.gameObject.SetActive(u>0 && u<1);
                if(u<=0 || u>=1) continue;
                V a=CustomsStage.Path(path,u), b=CustomsStage.Path(path,u+.02f);
                p.localPosition=a;
                if((b-a).sqrMagnitude>1e-6f) p.localRotation=Quaternion.LookRotation(b-a)*Quaternion.Euler(0,0,40*Mathf.Sin(t*3+start*9));
            }
            foreach(var f in folk) if(UnityEngine.Random.value<dt*1.2f) f.Cheer(true);
            if(t>5) hud.dark=true;
            yield return null;
        }
        Finish(true);
    }

    // ---------- 判定 ----------
    void Hurt(string why)
    {
        lives--;
        streak=0;
        shake=Mathf.Max(shake,.35f);
        Later("no",freeze>0?.13f:0);
        hud.Flash(new Color(.9f,.1f,.3f,.35f));
        Note(why,4.5f);
        if(lives>0) return;
        mode=Mode.Lost;
        hand.Hold(-1);
        hud.Shout("海關大亂！",pink,2.2f);
    }

    /// 全關的主角：桌上的證件、映像管螢幕、紙偶和紫霧，敲起來各是各的聲音。
    void Thump(V world,Proof on)
    {
        float pan=Mathf.Clamp(transform.InverseTransformPoint(world).x*.14f,-.5f,.5f);
        sound.Play(on==Proof.Bag?"stamp_screen":on==Proof.Person?"stamp_soft":"stamp",1,pan);
        shake=Mathf.Max(shake,.22f); freeze=.045f;
        PaintedStage.Burst(stage.ring,world,1);
        PaintedStage.Burst(stage.stars,world,7);
    }

    void Green(Proof on)
    {
        if(on is not (Proof.Passport or Proof.Photo or Proof.Date)) { Note("綠章要蓋在護照右頁的圓圈",1.6f); return; }
        if(!bossOpen && globe.selected<0) { Note("先轉動地球儀，點選他要去的地標",2); return; }
        // 綠章一律落在簽證圓圈，圖案才完整。
        V world=papers.Center(Proof.Passport);
        hand.Slam(transform.InverseTransformPoint(world),papers.transform.up,()=>
        {
            Thump(world,Proof.Passport);
            if(bossOpen) { hud.Shout("等等！",pink,1); Hurt("這位的證件破綻百出，要用紅章"); return; }
            papers.Print(Proof.Passport,world,"LibMark"+globe.selected,greenInk,.66f);
            if(current.flaw!=Flaw.None) { hud.Shout("被騙了！",pink,1.2f); Hurt(current.Reason); verdict=Verdict.Fooled; return; }
            if(globe.selected==current.target)
            {
                streak++;
                Yes(streak);
                hud.Shout(streak>2?$"連續 {streak} 位！":"核准！",mint,.8f);
                verdict=Verdict.Approved;
                return;
            }
            guest.Upset();
            Say($"我要去的不是{TravelCase.nations[globe.selected].name}啦！",current.voice);
            hud.Shout("蓋錯國家！",pink,1.1f);
            Hurt($"他要去的是{TravelCase.nations[current.target].name}，再看一次地標");
            if(mode!=Mode.Lost) StartCoroutine(Reissue());
        });
    }

    /// 蓋錯國家時換一本乾淨護照，重新來過。
    IEnumerator Reissue()
    {
        mode=Mode.Judge;
        yield return Wait(1.6f);
        Issue();
        mode=Mode.Inspect;
    }

    void Red(Proof on,V at,V normal)
    {
        if(on is Proof.None or Proof.Passport) { Note("紅章要蓋在破綻上：機票、照片、效期、X 光或旅客",2.2f); return; }
        if(on==Proof.Bag && !stage.scanning) { Note("X 光機還沒啟動",1.5f); return; }
        if(bossOpen && bossProofs.Contains(on)) { Note("這裡蓋過了，找下一個破綻",1.8f); return; }
        V world=transform.TransformPoint(at);
        if(on is Proof.Ticket or Proof.Photo or Proof.Date) { world=papers.Center(on); normal=papers.transform.up; }
        hand.Slam(transform.InverseTransformPoint(world),normal,()=>
        {
            Thump(world,on);
            if(bossOpen)
            {
                Mark(on,world);
                bossProofs.Add(on);
                hud.Shout($"破綻 {bossProofs.Count} / 3",gold,.9f);
                Yes(bossProofs.Count);
                return;
            }
            if((int)on==(int)current.flaw || current.flaw==Flaw.Photo && on==Proof.Person)
            {
                Mark(on,world);
                streak++;
                hud.Shout(streak>2?$"連續 {streak} 位！":"退件！",new Color(1,.45f,.40f),.9f);
                Yes(streak);
                verdict=Verdict.Caught;
                return;
            }
            string place=on switch { Proof.Ticket=>"機票", Proof.Photo=>"照片", Proof.Date=>"效期", Proof.Bag=>"行李", _=>"外表" };
            if(current.flaw==Flaw.None)
            {
                guest.Upset();
                Say("冤枉啊！\n我的證件都是真的！",current.voice);
                hud.Shout("冤枉人了！",pink,1.1f);
                Hurt($"這位旅客沒問題，{place}是正確的");
            }
            else if(current.misses++==0) { Later("no"); patience=Mathf.Max(6,patience-5); Note($"{place}沒問題。但他確實可疑，再找找別處",3); }
            else Hurt($"{place}沒問題，再對照一次檢查表");
        });
    }

    void Mark(Proof on,V world)
    {
        var stampMap=Resources.Load<Texture2D>("LibMark8");
        if(on is Proof.Ticket or Proof.Photo or Proof.Date) { papers.Print(on,world,"LibMark8",redInk,on==Proof.Ticket?.70f:.52f); return; }
        bool screen=on==Proof.Bag;
        var g=stage.Card("Stamp",stage.Square(screen?.7f:.95f),screen?stage.Glow(0,new Color(2.2f,.25f,.3f),stampMap):stage.Ink(0,stampMap,redInk),screen?stage.scanScreen:guest?guest.flip:boss.transform).transform;
        g.position=world+V.back*(screen?.02f:.10f);
        Destroy(g.gameObject,screen?1.4f:4);
    }

    public void RetryLevel() => StartShift(phase,false);
    public void ExitLevel() => Finish(mode==Mode.Won);

    void Finish(bool won)
    {
        if(ended) return;
        ended=true;
        if(won) OnLevelCleared?.Invoke(); else OnLevelExited?.Invoke();
        done?.Invoke(won);
    }
}
}
