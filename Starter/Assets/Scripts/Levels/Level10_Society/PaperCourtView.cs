using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using V = UnityEngine.Vector3;
using C = MingChuan.Level10_Society.CourtStage;

namespace MingChuan.Level10_Society
{
/// 每格的輸入、鏡頭切換、逐字對話與介面更新。流程在 PaperCourtGame.cs。
public sealed partial class PaperCourtGame
{
    struct Input10 { internal bool advance, click, tap, next, prev, press, look, obj, back; internal int key, slot; internal Vector2 pointer; }
    Input10 input;
    Camera view;
    Shot target;
    V eye, look;
    float fov=40, ease=99, shotAge, shake, noteTime;
    int hoverItem=-1, consumed=-1;
    bool dragging; Vector2 pressAt, lastAt; float dragged;
    string note="";

    static string NameOf(Who w) => w switch { Who.Judge=>"審判長", Who.Eagle=>"鷹川檢察官", Who.Ali=>"被告　阿里", Who.Goose=>"鵝學長", Who.Fox=>"狐小紅", Who.Bear=>"小熊律師", Who.Fog=>"紫霧", _=>"" };
    static Color ColorOf(Who w) => w switch { Who.Judge=>new Color(1,.80f,.36f), Who.Eagle=>new Color(.86f,.56f,.92f), Who.Ali=>new Color(1,.86f,.42f), Who.Goose=>new Color(.82f,.90f,1),
        Who.Fox=>new Color(1,.62f,.36f), Who.Bear=>new Color(.50f,.86f,1), Who.Fog=>new Color(.78f,.50f,1), _=>Color.white };

    void Cut(Shot s) { target=s; eye=s.eye; look=s.look; fov=s.fov; ease=99; shotAge=0; }
    void Ease(Shot s,float rate) { target=s; ease=rate; shotAge=0; }
    void Frame(Who w)
    {
        var s=w switch { Who.Judge=>C.Judge, Who.Eagle=>C.Prosecution, Who.Ali or Who.Bear=>C.Defense, Who.Goose or Who.Fox=>C.Witness, Who.Fog=>C.Climax, _=>target };
        if(!s.Equals(target) || ease<99) Cut(s);
    }
    void Note(string text) { note=text; noteTime=2.6f; hud.Tip(text); }
    void Hint(string text) { if(noteTime<=0) hud.Tip(text); }

    bool Advance()
    {
        if(!input.advance || Time.frameCount==consumed) return false;
        consumed=Time.frameCount; return true;
    }

    /// 逐字顯示一句話，按左鍵或空白鍵先補完、再往下。
    IEnumerator Line(Say s,bool statement=false)
    {
        if(mode is Mode.Inspect or Mode.Cross) mode=Mode.Talk;
        var a=Of(s.who);
        if(a) a.Face(s.face);
        Frame(s.who);
        hud.ShowBox(true);
        hud.Speaker(NameOf(s.who),ColorOf(s.who));
        hud.body.text=s.text;
        hud.body.color=statement?CourtHud.Mint:s.who==Who.Bear && s.text.StartsWith("（")?CourtHud.Thought:CourtHud.Cream;
        hud.next.gameObject.SetActive(false);
        float shown=0; int len=s.text.Length;
        float pitch=a?a.voice:s.who==Who.Bear?1:s.who==Who.Fog?.6f:1;
        if(a) a.talking=true;
        consumed=Time.frameCount;
        while(shown<len)
        {
            int before=(int)shown;
            shown=Mathf.Min(len,shown+Time.deltaTime*38);
            if((int)shown!=before && (int)shown%2==0 && !char.IsWhiteSpace(s.text[(int)shown-1])) sound.Blip(pitch);
            hud.body.maxVisibleCharacters=(int)shown;
            if(Advance()) shown=len;
            yield return null;
        }
        hud.body.maxVisibleCharacters=99999;
        if(a) a.talking=false;
        hud.next.gameObject.SetActive(true);
        while(!Advance()) yield return null;
        hud.next.gameObject.SetActive(false);
    }

    // ---------------------------------------------------------------- 暫停畫面（LevelPause）需要知道的事
    bool ILevel.Ended => ended;
    bool ILevel.Cleared => settled;
    string ILevel.LeaveNote => "離開的話，這場官司下次要重新開庭";
    void ILevel.Leave() => ExitLevel();
    void ILevel.Paused() { input=default; input.key=input.slot=-1; }
    void ILevel.Resumed() { dragging=false; }     // 轉證物轉到一半放開，不算點線索

    void Update()
    {
        if(ended) return;
        var k=Keyboard.current; var m=Mouse.current;
        if(k?.rKey.wasPressedThisFrame==true && mode!=Mode.Won) { RetryLevel(); return; }
        float real=Mathf.Min(Time.deltaTime,.05f);
        freeze-=real;
        float dt=freeze>0?0:real;
        Read(k,m,real);
        // 證物轉動
        if(viewer.open>=0 && mode==Mode.Inspect)
        {
            float ax=k==null?0:(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0);
            float ay=k==null?0:(k.wKey.isPressed||k.upArrowKey.isPressed?1:0)-(k.sKey.isPressed||k.downArrowKey.isPressed?1:0);
            viewer.Keys(new Vector2(ax,ay),real);
            if(m!=null) viewer.Zoom(Mathf.Clamp(m.scroll.ReadValue().y/120f,-1,1));
        }
        viewer.Tick(real,dragging);
        hoverItem=mode==Mode.Inspect && viewer.open<0?viewer.Hover(view.ScreenPointToRay(input.pointer)):-1;
        // 天平落回台座後晃一晃才平衡。
        beamAge+=dt;
        float swing=beamAge<4?Mathf.Sin(beamAge*7)*18*Mathf.Exp(-beamAge*1.4f):0;
        stage.beam.localRotation=Quaternion.Euler(0,0,swing); stage.panL.localRotation=stage.panR.localRotation=Quaternion.Euler(0,0,-swing);
        if(thieving) stage.thief.localPosition+=V.up*Mathf.Sin(Time.time*3)*.004f;
        stage.fog=Mathf.MoveTowards(stage.fog,fogGoal,dt*.35f);
        foreach(var a in cast.Values) a.Tick(dt,view);
        // 小熊：拍桌、指人、歡呼
        slamPose=Mathf.MoveTowards(slamPose,0,dt*2.2f);
        bear.slam=Mathf.SmoothStep(0,1,slamPose);
        bear.point=Mathf.MoveTowards(bear.point,pointPose,dt*6);
        bear.Pose(0,true,0,dt);
        Aim(real);
        bool close=target.Equals(C.Defense)||target.Equals(C.Push)||target.Equals(C.Desk);
        stage.near=Mathf.MoveTowards(stage.near,close?.75f:0,real*3);
        stage.Tick(dt,view.transform.position);
        Panel(real);
    }

    void Read(Keyboard k,Mouse m,float real)
    {
        input=default; input.key=input.slot=-1;
        if(m==null) return;
        var p=m.position.ReadValue(); input.pointer=p;
        float unit=720f/Mathf.Max(1,Screen.height);
        bool down=m.leftButton.wasPressedThisFrame, up=m.leftButton.wasReleasedThisFrame;
        bool Tap(UnityEngine.InputSystem.Key a) => k!=null && k[a].wasPressedThisFrame;
        bool onButton=false;
        if(mode==Mode.Cross)
        {
            if(down)
            {
                for(int i=0;i<3;i++) if(hud.slots[i].Hit(p)) { input.slot=i; onButton=true; }
                if(hud.prev.Hit(p)) { input.prev=true; onButton=true; }
                else if(hud.nextBtn.Hit(p) || RectTransformUtility.RectangleContainsScreenPoint(hud.box.rectTransform,p,null)) { input.next=true; onButton=true; }
                if(hud.press.Hit(p)) { input.press=true; onButton=true; }
                if(hud.look.Hit(p)) { input.look=true; onButton=true; }
                if(hud.objection.Hit(p)) { input.obj=true; onButton=true; }
            }
            if(Tap(UnityEngine.InputSystem.Key.D) || Tap(UnityEngine.InputSystem.Key.RightArrow)) input.next=true;
            if(Tap(UnityEngine.InputSystem.Key.A) || Tap(UnityEngine.InputSystem.Key.LeftArrow)) input.prev=true;
            if(Tap(UnityEngine.InputSystem.Key.Q)) input.press=true;
            if(Tap(UnityEngine.InputSystem.Key.F)) input.look=true;
            if(Tap(UnityEngine.InputSystem.Key.Space) || Tap(UnityEngine.InputSystem.Key.Enter)) input.obj=true;
            hud.hover=-1; for(int i=0;i<3;i++) if(hud.slots[i].Hit(p)) hud.hover=i;
        }
        for(int i=0;i<3;i++) if(Tap(UnityEngine.InputSystem.Key.Digit1+i) || Tap(UnityEngine.InputSystem.Key.Numpad1+i)) { input.key=i; if(mode==Mode.Cross) input.slot=i; }
        if(mode==Mode.Inspect)
        {
            if(m.rightButton.wasPressedThisFrame || Tap(UnityEngine.InputSystem.Key.Q) || down && hud.back.Hit(p)) input.back=true;
            if(Tap(UnityEngine.InputSystem.Key.F)) input.look=true;
            if(down && !hud.back.Hit(p)) { dragging=true; pressAt=lastAt=p; dragged=0; }
            if(dragging)
            {
                var d=(p-lastAt)*unit; lastAt=p;
                dragged=Mathf.Max(dragged,Vector2.Distance(p,pressAt)*unit);
                if(dragged>5) viewer.Drag(d,real);
                if(!m.leftButton.isPressed) { dragging=false; if(dragged<=5) input.tap=true; }
            }
            input.click=down && !onButton;
        }
        else dragging=false;
        input.advance=!onButton && (down && mode is not Mode.Inspect || Tap(UnityEngine.InputSystem.Key.Space) || Tap(UnityEngine.InputSystem.Key.Enter));
        if(mode==Mode.Inspect && down) input.advance=true;
        _=up;
    }

    void Aim(float real)
    {
        shotAge+=real;
        float k=ease>=99?1:1-Mathf.Exp(-ease*real);
        eye=V.Lerp(eye,target.eye,k); look=V.Lerp(look,target.look,k); fov=Mathf.Lerp(fov,target.fov,k);
        shake=Mathf.MoveTowards(shake,0,real*1.6f);
        // 每個鏡頭都慢慢往前推一點，畫面才不會死板。
        var drift=(look-eye).normalized*Mathf.Min(shotAge,8)*.025f;
        var j=new V(Mathf.Sin(Time.time*71),Mathf.Sin(Time.time*83),0)*shake*.09f;
        view.transform.localPosition=eye+drift+j;
        view.transform.localRotation=Quaternion.LookRotation(look-eye)*Quaternion.Euler(0,0,shake*2*Mathf.Sin(Time.time*60));
        view.fieldOfView=fov;
    }

    void Panel(float real)
    {
        noteTime-=real;
        hud.Tick(real,trust,line,now!=null&&mode==Mode.Cross?now.lines.Length:0,mode==Mode.Cross?selected:-1,selected>=0);
    }
}
}
