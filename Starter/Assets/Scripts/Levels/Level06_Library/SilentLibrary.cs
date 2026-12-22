using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// 06 應兆紀念圖書館《靜音金燈・無聲尋書》。一座夜間書庫藏三本書，各有不同的找法。
public sealed class SilentLibrary : MonoBehaviour, ILevel
{
    const int Moon=0, Tide=1, Dawn=2;
    static readonly string[] names={"月下校園","潮汐筆記","晨曦之書"};
    static readonly Vector3 entrance=new(0,0,1.5f);

    readonly Transform[] books=new Transform[3];
    readonly Vector3[] homes={new(-5.50f,2.15f,6.95f),new(-3.0f,3.86f,14.1f),Vector3.zero};
    readonly bool[] returned=new bool[3];
    readonly List<ShyBook> shy=new();
    readonly List<LibraryHall.Slot> dens=new();
    readonly Transform[] auras=new Transform[2];
    Action<bool> finish;
    Camera eye;
    LibraryHall hall;
    LibraryLantern lamp;
    LibrarianOwl owl;
    LibraryHud hud;
    internal SoundBoard sound;
    float owlEar;
    LibrarianOwl.Mood heard;
    ShyBook dawn;
    Vector3 pos, velocity;
    float yaw, pitch, noise, warn, stride, scan, open, scold, ending, start, idleTip;
    int carrying=-1;
    bool grounded=true, wasFocused;

    public void Begin(Action<bool> done)
    {
        finish=done;
        transform.position=new(1800,100,0);
        hall=gameObject.AddComponent<LibraryHall>();
        hall.Build();
        View();
        sound=SoundBoard.Open(transform,"LibraryHall");
        lamp=new GameObject("Lantern").AddComponent<LibraryLantern>();
        lamp.Build(hall,eye.transform);
        owl=gameObject.AddComponent<LibrarianOwl>();
        owl.Build(hall);
        books[Moon]=hall.Take("BookMoon");
        books[Tide]=hall.Take("BookTide");
        for(int i=0;i<2;i++) auras[i]=hall.Halo(books[i],i==Moon?new Color(.16f,.30f,.75f):new Color(.08f,.50f,.46f));
        Readers();
        books[Dawn]=dawn.transform;
        hud=new GameObject("Library HUD",typeof(RectTransform)).AddComponent<LibraryHud>();
        hud.transform.SetParent(transform,false);
        hud.Build();
        Cursor.lockState=CursorLockMode.Locked;
        Cursor.visible=false;
        Restart();
        hud.Title("應兆紀念圖書館\n<size=26>靜音金燈・無聲尋書</size>",3.2f);
        hud.Fade(false);
    }

    void View()
    {
        eye=new GameObject("Reader").AddComponent<Camera>();
        eye.transform.SetParent(transform,false);
        eye.nearClipPlane=.03f;
        eye.farClipPlane=48;
        eye.fieldOfView=62;
        eye.clearFlags=CameraClearFlags.SolidColor;
        eye.backgroundColor=new(.012f,.016f,.05f);
        var data=eye.gameObject.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing=true;
        data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var v=new GameObject("Grade").AddComponent<Volume>();
        v.transform.SetParent(transform,false);
        v.priority=100;
        v.sharedProfile=Resources.Load<VolumeProfile>("LibraryGrade");
    }

    void Readers()
    {
        // 每座書架留一本會偷看的書，其餘空位給晨曦之書逃跑用。
        var used=new HashSet<int>();
        int n=0;
        foreach(var s in hall.plan.slots)
        {
            if(used.Add(s.shelf)) { var b=New(); b.Build(hall,s,n++,false,null,Cue); shy.Add(b); }
            else dens.Add(s);
        }
        dawn=New();
        dawn.Build(hall,dens[0],n,true,Flee,Cue);
        ShyBook New() => new GameObject("Shy book").AddComponent<ShyBook>();
        void Cue(Vector3 p,string name) => At(p,name);
    }

    /// 從某個位置傳來的聲音。校園的 AudioListener 留在原地，所以方位改用左右與遠近的音量表現。
    void At(Vector3 world,string name,float volume=1) { var (pan,near)=Ear(world); sound.Play(name,volume*near,pan); }
    (float pan,float near) Ear(Vector3 world)
    {
        Vector3 d=eye.transform.InverseTransformPoint(world);
        return (Mathf.Clamp(d.x/Mathf.Max(1,d.magnitude),-.85f,.85f),1/(1+d.sqrMagnitude*.022f));
    }

    /// 館長的反應要聽得出來：睡著有呼吸聲，翻身是「再大聲就會醒」，醒來會叫一聲。
    void Listen(LibrarianOwl.Mood mood,float dt)
    {
        if(mood!=heard)
        {
            if(mood==LibrarianOwl.Mood.Peeking && heard==LibrarianOwl.Mood.Asleep) OwlSay("owl_stir");
            if(mood==LibrarianOwl.Mood.Awake && scold<=0) OwlSay("owl_wake");
            heard=mood;
        }
        owlEar=Mathf.MoveTowards(owlEar,mood==LibrarianOwl.Mood.Asleep?1:0,dt*(mood==LibrarianOwl.Mood.Asleep?.5f:4));
        sound.Bed("owl_sleep",owlEar*Mathf.Min(1,1.25f*Ear(owl.Face).near),1.002f);
    }
    /// 館長的反應關係到要不要停下來，站在門口也聽得到。
    void OwlSay(string name) { var (pan,near)=Ear(owl.Face); sound.Play(name,Mathf.Clamp(1.3f*near,.62f,1),pan); }

    /// 選離玩家較遠、又不在同一座書架的位置。
    LibraryHall.Slot Flee()
    {
        LibraryHall.Slot best=dens[0];
        float score=-1;
        foreach(var s in dens)
        {
            if(s.shelf==dawn.slot.shelf) continue;
            float d=Vector3.Distance(s.p,pos), k=(d>3 && d<9.5f?10:0)+UnityEngine.Random.value*4;
            if(k>score) { score=k; best=s; }
        }
        return best;
    }

    void Restart()
    {
        carrying=-1; scan=open=scold=ending=0;
        Array.Clear(returned,0,3);
        foreach(var s in hall.steps) s.life=0;
        hall.portrait.localRotation=Quaternion.identity;
        Home(Moon); Home(Tide); Home(Dawn);
        hall.Illuminate(false);
        owl.mood=LibrarianOwl.Mood.Asleep;
        Enter();
    }

    void Enter()
    {
        pos=entrance; velocity=Vector3.zero; yaw=pitch=0; noise=8; warn=0;
        Look();
    }

    void Home(int i)
    {
        if(i==Dawn) { books[i].localScale=Vector3.one; dawn.Restart(dens[UnityEngine.Random.Range(0,dens.Count)]); return; }
        books[i].localPosition=homes[i];
        books[i].localRotation=Quaternion.Euler(0,i==Moon?0:90,0);
        books[i].gameObject.SetActive(i!=Moon || open>.3f);
        books[i].localScale=Vector3.one;
    }

    void Look()
    {
        float bob=Mathf.Sin(stride*2)*(Sneaking?.010f:.026f);
        eye.transform.localPosition=pos+Vector3.up*((Sneaking?1.34f:1.5f)+(grounded?bob:0));
        eye.transform.localRotation=Quaternion.Euler(pitch,yaw,0);
    }

    static bool Sneaking => Keyboard.current!=null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);

    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => ending>90;
    bool ILevel.Cleared => ending>0;
    string ILevel.LeaveNote => "離開的話，找回來的書要重新找一次";
    void ILevel.Leave() { bool won=ending>0; ending=99; finish(won); }

    void Update()
    {
        float dt=Mathf.Min(Time.deltaTime,.05f);
        var k=Keyboard.current;
        if(k==null) return;
        if(ending>0) { Finale(dt); return; }
        if(k.rKey.wasPressedThisFrame) { Restart(); hud.Say("重新開始"); }
        Vector2 mouse=Mouse.current?.delta.ReadValue()??Vector2.zero;
        bool free=scold<=0;
        bool hold=k.spaceKey.isPressed || Mouse.current?.leftButton.isPressed==true || Mouse.current?.rightButton.isPressed==true;
        if(free)
        {
            yaw+=mouse.x*.11f;
            pitch=Mathf.Clamp(pitch-mouse.y*.11f,-75,75);
        }
        bool walking=free && Walk(k,dt);
        Look();
        lamp.Tick(hold && free,mouse,walking,Sneaking,dt);
        if(lamp.Focused!=wasFocused) { wasFocused=lamp.Focused; sound.Play(wasFocused?"lamp_on":"lamp_off"); }
        if(!free) Scolded(dt);
        else if(noise>=100) Scold();

        string tip="";
        float progress=0;
        bool target=false;
        if(free) tip=Explore(k,dt,ref progress,ref target);
        Carry(dt);
        owl.mood=!free?LibrarianOwl.Mood.Scolding:noise>70?LibrarianOwl.Mood.Awake:noise>38?LibrarianOwl.Mood.Peeking:LibrarianOwl.Mood.Asleep;
        owl.Watch(eye.transform.position,dt);
        Listen(owl.mood,dt);
        foreach(var e in hall.portraitEyes) Follow(e);
        for(int i=0;i<2;i++)
        {
            bool idle=carrying!=i && !returned[i];
            auras[i].localScale=Vector3.one*(idle?1.3f+.15f*Mathf.Sin(Time.time*2.2f+i):0);
            if(!idle) continue;
            // 還沒找到的書漂在原地，封面慢慢轉向玩家。
            books[i].localPosition=homes[i]+Vector3.up*.035f*Mathf.Sin(Time.time*1.7f+i);
            books[i].localRotation=Quaternion.Euler(0,(i==Moon?0:90)+14*Mathf.Sin(Time.time*.8f),4*Mathf.Sin(Time.time*1.1f));
            books[i].localScale=Vector3.one*1.25f;
        }
        hud.Say(tip);
        hud.Show(noise,!free||noise>70?2:noise>38?1:0,returned,carrying,progress,target,dt);
    }

    void Follow(Transform e)
    {
        // 畫像的眼睛會跟著玩家移動。
        Vector3 d=e.position-eye.transform.position;
        var t=e.GetChild(0);
        t.localPosition=new Vector3(0,Mathf.Clamp(-d.y*.02f,-.022f,.022f),Mathf.Clamp(-d.z*.012f,-.034f,.034f));
    }

    bool Walk(Keyboard k,float dt)
    {
        bool quiet=Sneaking;
        Vector3 dir=new(k.dKey.ReadValue()-k.aKey.ReadValue(),0,k.wKey.ReadValue()-k.sKey.ReadValue());
        dir=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(dir,1)*(quiet?1.55f:3.3f);
        velocity.x=Mathf.Lerp(velocity.x,dir.x,1-Mathf.Exp(-12*dt));
        velocity.z=Mathf.Lerp(velocity.z,dir.z,1-Mathf.Exp(-12*dt));
        var before=pos;
        pos=hall.Collide(pos+new Vector3(velocity.x,0,velocity.z)*dt);
        float ground=hall.Ground(pos);
        if(pos.y>ground+.03f && !(grounded && pos.y-ground<.35f))
        {
            grounded=false;
            velocity.y-=12*dt;
            pos.y=Mathf.Max(ground,pos.y+velocity.y*dt);
            if(pos.y<=ground)
            {
                if(velocity.y<-4) { noise+=quiet?24:38; sound.Play("land",quiet?.7f:1); Warn("落地聲太大了"); }
                grounded=true; velocity.y=0;
            }
        }
        else { pos.y=Mathf.MoveTowards(pos.y,ground,dt*4.5f); velocity.y=0; grounded=true; }
        Vector3 moved=pos-before; moved.y=0;
        bool walking=moved.magnitude>dt*.4f;
        noise+=dt*(walking?quiet?-5:21:-34);
        if(walking && quiet) noise=Mathf.Max(noise,12);
        noise=Mathf.Clamp(noise,4,100);
        if(walking && grounded)
        {
            float last=stride;
            stride+=moved.magnitude*2.15f;
            if((int)(last/Mathf.PI)!=(int)(stride/Mathf.PI)) sound.Play(quiet?"tiptoe":"step",quiet?1:Mathf.Lerp(.75f,1,noise/70),stride%(2*Mathf.PI)<Mathf.PI?-.08f:.08f);
            foreach(var w in hall.wads)
            {
                Vector3 d=w.body.localPosition-pos;
                if(w.rest>0 || d.x*d.x+d.z*d.z>.11f || pos.y>.4f) continue;
                w.rest=.9f;
                noise=Mathf.Min(100,noise+(quiet?9:46));
                sound.Play(quiet?"paper_soft":"crumple");
                if(!quiet) Warn("踩到紙團了，踮腳通過會安靜很多");
            }
        }
        warn-=dt;
        return walking;
    }

    string warning="";
    void Warn(string text) { warning=text; warn=2.2f; }

    string Explore(Keyboard k,float dt,ref float progress,ref bool target)
    {
        string tip="";
        bool use=k.eKey.wasPressedThisFrame;
        Vector3 face=transform.TransformPoint(new Vector3(-5.8f,2.2f,6.95f));

        // 月下校園：跟著金光下的足跡，照出畫像後的暗格。
        if(open<=0)
        {
            bool onFace=lamp.Hits(face,11,5.2f);
            scan=Mathf.Clamp01(scan+dt*(onFace?.85f:-1.2f));
            progress=scan; target|=onFace;
            if(onFace) tip="畫像好像有話要說……";
            if(scan>=1) { open=.001f; At(face,"portrait",1.3f); }
        }
        else if(open<1)
        {
            open=Mathf.Min(1,open+dt*.8f);
            hall.portrait.localRotation=Quaternion.Euler(0,Mathf.SmoothStep(0,112,open),0);
            if(open>.3f && carrying!=Moon && !returned[Moon]) books[Moon].gameObject.SetActive(true);
        }

        // 潮汐筆記：紙階只在照亮後短暫存在。
        bool below=pos.y<LibraryHall.Balcony-.2f;
        foreach(var s in hall.steps)
        {
            var p=transform.TransformPoint(s.home);
            if(!lamp.Hits(p,17,8)) continue;
            if(s.life<=0) At(p,"step_paper",1.2f);
            s.life=7;
        }

        foreach(var b in shy) b.Tick(lamp,eye.transform.position,dt);
        if(carrying!=Dawn && !returned[Dawn] && dawn.Tick(lamp,eye.transform.position,dt)) tip="晨曦之書頭昏眼花，快靠近它";
        else if(carrying!=Dawn && !returned[Dawn] && dawn.Shy) tip="光太亮，牠不敢探頭。先放開燈，等牠露臉";

        int best=-1;
        float reach=2.1f;
        for(int i=0;i<3;i++)
        {
            if(returned[i] || carrying==i || !books[i].gameObject.activeSelf || i==Dawn && dawn.act!=ShyBook.Act.Dizzy || i==Moon && open<.6f) continue;
            Vector3 d=(i==Dawn?dawn.Center:books[i].position)-eye.transform.position;
            if(d.magnitude<reach && Vector3.Angle(eye.transform.forward,d)<32) { best=i; reach=d.magnitude; }
        }
        bool desk=pos.z>10.9f && Mathf.Abs(pos.x)<1.9f && pos.y<.5f;
        if(carrying>=0 && desk)
        {
            tip=$"按 E 歸還《{names[carrying]}》"; target=true;
            if(use) Return();
        }
        else if(best>=0)
        {
            target=true;
            tip=carrying>=0?"先把手上的書還給館長":$"按 E 輕輕拿起《{names[best]}》";
            if(use && carrying<0)
            {
                carrying=best;
                LibraryHall.Shadows(books[best],false);
                if(best==Dawn) dawn.act=ShyBook.Act.Caught;
                sound.Play("take");
                noise=Mathf.Min(99,noise+6);
            }
        }
        if(warn>0) return warning;
        if(tip!="") { idleTip=0; return tip; }
        idleTip+=dt;
        if(carrying>=0) return $"帶著《{names[carrying]}》，安靜走回館長的書桌";
        if(noise>70) return "館長醒了！停下來，或按住 Shift 踮腳";
        start+=dt;
        if(start<9) return "按住左鍵聚光，看看地毯上藏著什麼";
        if(idleTip<7) return "";
        if(idleTip>14) idleTip=0;
        if(!returned[Moon] && open<=0) return "足跡會在金光裡發亮，它通往哪裡？";
        if(!returned[Tide] && below) return "二樓少了一段樓梯，照照書架旁的半空";
        if(!returned[Dawn]) return "紫霧裡有本書在偷笑，連續照到牠三次";
        return "";
    }

    void Carry(float dt)
    {
        if(carrying<0) return;
        var b=books[carrying];
        Vector3 goal=eye.transform.TransformPoint(new Vector3(-.24f,-.20f+.006f*Mathf.Sin(Time.time*2),.46f));
        b.position=Vector3.Lerp(b.position,goal,1-Mathf.Exp(-16*dt));
        b.rotation=Quaternion.Slerp(b.rotation,eye.transform.rotation*Quaternion.Euler(-14,66,8),1-Mathf.Exp(-14*dt));
        b.localScale=Vector3.Lerp(b.localScale,Vector3.one*.33f,1-Mathf.Exp(-10*dt));
    }

    void Return()
    {
        int i=carrying;
        carrying=-1;
        returned[i]=true;
        var b=books[i];
        b.localPosition=new((i-1)*.333f,1.73f-(i==Dawn?.23f:0),12.60f);
        b.localRotation=Quaternion.identity;
        b.localScale=Vector3.one;
        LibraryHall.Shadows(b,true);
        noise=4;
        if(!returned[0] || !returned[1] || !returned[2]) { sound.Play("book_home"); Warn($"《{names[i]}》回來了，還差 {2-Count()+1} 本"); return; }
        ending=6.5f;
        hall.Illuminate(true);
        owl.mood=LibrarianOwl.Mood.Pleased;
        sound.Play("finale");
        hud.Say("");
        hud.Ending("藏書歸位","館長向你點了點頭");
    }

    int Count() => (returned[0]?1:0)+(returned[1]?1:0)+(returned[2]?1:0);

    void Scold()
    {
        scold=2.5f;
        lamp.Snuff(3.2f);
        sound.Play("owl_hush");
        hud.Shout("噓———！",1.9f);
    }

    void Scolded(float dt)
    {
        // 鏡頭被拉向館長，熄燈後回到入口，手上的書也會回到原處。
        Vector3 d=transform.InverseTransformDirection(owl.Face-eye.transform.position);
        yaw=Mathf.LerpAngle(yaw,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,1-Mathf.Exp(-9*dt));
        pitch=Mathf.LerpAngle(pitch,-Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg,1-Mathf.Exp(-9*dt));
        eye.fieldOfView=Mathf.Lerp(eye.fieldOfView,38,1-Mathf.Exp(-5*dt));
        scold-=dt;
        if(scold<.7f) hud.Fade(true);
        if(scold>0) return;
        eye.fieldOfView=62;
        if(carrying>=0) { int i=carrying; carrying=-1; LibraryHall.Shadows(books[i],true); Home(i); }
        Enter();
        grounded=true;
        hud.Fade(false);
        Warn("太吵了！按住 Shift 踮腳，紙團要繞開");
    }

    void Finale(float dt)
    {
        if(ending>4.6f && ending-dt<=4.6f) OwlSay("owl_hoot");
        ending-=dt;
        Vector3 d=transform.InverseTransformDirection(owl.Face-eye.transform.position);
        yaw=Mathf.LerpAngle(yaw,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,1-Mathf.Exp(-2.5f*dt));
        pitch=Mathf.LerpAngle(pitch,-Mathf.Atan2(d.y,d.z)*Mathf.Rad2Deg*.7f,1-Mathf.Exp(-2.5f*dt));
        pos=Vector3.Lerp(pos,new Vector3(0,0,9.4f),1-Mathf.Exp(-1.1f*dt));
        Look();
        lamp.Tick(false,Vector2.zero,false,true,dt);
        owl.Watch(eye.transform.position,dt);
        Listen(owl.mood,dt);
        hud.Say("");
        hud.Show(4,0,returned,-1,0,false,dt);
        if(ending<1) hud.Fade(true);
        if(ending<=0) { ending=99; finish(true); }
    }
}
