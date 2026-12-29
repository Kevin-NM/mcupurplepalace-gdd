using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// 每一關都要說明的事，讓共用的暫停畫面知道怎麼停、怎麼離開。
public interface ILevel
{
    /// 已經收尾、正要回校園，不能再暫停。
    bool Ended { get; }
    /// 已經過關，只剩演出。這時離開也算過關。
    bool Cleared { get; }
    /// 離開會失去什麼，一句話。
    string LeaveNote { get; }
    /// 離開這一關；Cleared 時要回報過關。
    void Leave();
    /// 恢復前的預備秒數。需要一直按著鍵或會自動前進的關卡才用，讓玩家先把手放好。
    float Runway => 0;
    /// 現在在哪一段，寫在存檔的照片旁邊。
    string Here => "";
    /// 要存檔了：把現在做到哪裡寫進 [Kept] 的欄位，越細越好。要放新的物件，不能改原本那個。
    void Keep() { }
    /// 剛停住：把這一格留下的按鍵與時間歸零，協程才不會照舊往前跑。
    void Paused() { }
    /// 要接著玩了：暫停期間放開的按鍵不能當成操作。
    void Resumed() { }
}

/// 這一關在暫停畫面裡多一個開關（15 的提示）。實作它就會多一行，按了只換字，不會離開暫停。
public interface IPauseSwitch { string Word { get; } void Flip(); }

/// 關卡中按 Esc 的共用暫停畫面，由 CampusZoneRegistry.Enter 掛在每一關上。
/// 預設停在「繼續」，再按 Esc 也是繼續，所以連按 Esc 永遠不會離開。
/// 比所有關卡先執行：開啟時關掉關卡的 Update，它就看不到這一下 Esc。
[DefaultExecutionOrder(-300)]
public sealed class LevelPause : MonoBehaviour
{
    enum Step { Playing, Menu, Saving, LetGo, Runway }
    /// 關卡的協程讀按鍵之前要先看這個：暫停中的按鍵不屬於關卡。
    public static bool Frozen { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() => Frozen=false;

    ILevel level; MonoBehaviour body; Step step; bool replay;
    MenuPaper paper; RectTransform sheet, card, scale3, ready; Image bar; TextMeshProUGUI note, foot, turn, ease; float tall=340;
    readonly List<MenuPaper.Pick> rows=new(), levels=new(); List<MenuPaper.Pick> picks; int focus, quiet; float left, age, scale=1; bool audioWas, seenCursor; CursorLockMode locked;

    internal void Bind(MonoBehaviour target,bool cleaned) { body=target; level=target as ILevel; replay=cleaned; }

    void Update()
    {
        var k=Keyboard.current; if(level==null || !body) return; float dt=Mathf.Min(Time.unscaledDeltaTime,.05f);
        switch(step)
        {
            case Step.Playing: if(k!=null && k.escapeKey.wasPressedThisFrame && !level.Ended && !DrillWipe.Busy) Open(); return;
            case Step.Saving: return;      // 存檔頁蓋在上面，由選單自己收
            case Step.Menu: Animate(dt); Choose(k,Mouse.current); return;
            case Step.LetGo:
                // 關掉選單的那一下要完全放開，再過一格，關卡才接手
                quiet=Holding(k,Mouse.current)?0:quiet+1; if(quiet<2) return;
                left=level.Runway; if(left<=0) { Play(); return; }
                step=Step.Runway; ready.gameObject.SetActive(true); goto case Step.Runway;
            case Step.Runway:
                if(k!=null && k.escapeKey.wasPressedThisFrame) { ready.gameObject.SetActive(false); Show(); return; }
                left-=dt; bar.rectTransform.sizeDelta=new(Mathf.Max(8,220*Mathf.Clamp01(left/Mathf.Max(.01f,level.Runway))),8); if(left<=0) { ready.gameObject.SetActive(false); Play(); } return;
        }
    }
    static bool Holding(Keyboard k,Mouse m) => k!=null && (k.escapeKey.isPressed || k.enterKey.isPressed || k.numpadEnterKey.isPressed || k.spaceKey.isPressed) || m!=null && (m.leftButton.isPressed || m.rightButton.isPressed);

    // ---------------------------------------------------------------- 停住與接回
    void Open()
    {
        Frozen=true; scale=Time.timeScale; audioWas=AudioListener.pause; locked=Cursor.lockState; seenCursor=Cursor.visible;
        Time.timeScale=0; AudioListener.pause=true; body.enabled=false; level.Paused(); Show(); DisplaySettingsMenu.Cue("open");
    }

    void Show()
    {
        Build(); step=Step.Menu; focus=0; age=0; Cursor.lockState=CursorLockMode.None; Cursor.visible=true; sheet.gameObject.SetActive(true);
        note.text=Drill.On?"練習不算成績，跳過就正式開始":level.Cleared && !Free.On?"這一關已經完成，現在離開也算過關":Free.On?"自由模式：這一趟的進度不會留著，紀念冊也不變":level.LeaveNote+(replay?"，淨化紀錄不受影響":"");
        Page(false); if(ease) ease.text=Ease.Word; if(turn) turn.text=((IPauseSwitch)level).Word;
    }

    void Continue()
    {
        DisplaySettingsMenu.Cue("close"); sheet.gameObject.SetActive(false); Cursor.lockState=locked; Cursor.visible=seenCursor; quiet=0; step=Step.LetGo;
    }

    void Thaw() { if(!Frozen) return; Frozen=false; Time.timeScale=scale; AudioListener.pause=audioWas; }
    void Play() { step=Step.Playing; Thaw(); body.enabled=true; level.Resumed(); }

    /// 存在現在這一刻：打開存檔頁，選一格。
    void Store()
    {
        if(!CampusZoneRegistry.Instance.CanKeep) { note.text="這一段演完就能存了"; DisplaySettingsMenu.Cue("no"); return; }
        DisplaySettingsMenu.Click(1); step=Step.Saving; DisplaySettingsMenu.Store(() => { if(!this) return; step=Step.Menu; age=9; foreach(var p in picks) p.warm=0; });
    }
    void Exit() { DisplaySettingsMenu.Click(1); Unfreeze(); level.Leave(); }
    void Unfreeze() { sheet.gameObject.SetActive(false); Cursor.lockState=locked; Cursor.visible=seenCursor; step=Step.Playing; Thaw(); body.enabled=true; }

    /// 關卡在暫停中被收掉（讀檔、關閉遊戲）也要把時間和聲音還回去。
    void OnDisable() => Thaw();
    void OnDestroy() { Thaw(); paper?.Release(); }

    // ---------------------------------------------------------------- 選擇
    void Choose(Keyboard k,Mouse m)
    {
        if(k!=null)
        {
            if(k.escapeKey.wasPressedThisFrame) { if(picks==levels) { Page(false); DisplaySettingsMenu.Cue("close"); } else Continue(); return; }
            int to=k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame?Mathf.Max(0,focus-1):k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame?Mathf.Min(picks.Count-1,focus+1):focus; if(to!=focus) { focus=to; DisplaySettingsMenu.Click(0); }
            if(k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) { picks[focus].press(); return; }
        }
        if(m==null) return; bool click=m.leftButton.wasPressedThisFrame; if(!click && m.delta.ReadValue().sqrMagnitude<=0) return;
        var at=m.position.ReadValue();
        for(int i=0;i<picks.Count;i++) if(RectTransformUtility.RectangleContainsScreenPoint(picks[i].area,at)) { if(focus!=i) { focus=i; DisplaySettingsMenu.Click(0); } if(click) picks[i].press(); return; }
    }

    // ---------------------------------------------------------------- 畫面
    void Build()
    {
        if(paper!=null) return; paper=new MenuPaper("Level pause",940);
        sheet=paper.Group(null,"Sheet"); MenuPaper.Fill(sheet); paper.Veil(sheet,new Color(.13f,.08f,.22f,.62f)); bool learn=level is IDrill, gentle=!Drill.On && !Free.On; int extra=(level is IPauseSwitch?1:0)+(learn?1:0)+(gentle?2:0); float gap=extra>2?62:72, more=extra*gap+(extra>2?-20:0), up=more/2, low=-74-gap; tall=340+more; card=paper.Group(sheet,"Card",new(0,10),new(520,340+more));
        paper.Box(card,new(5,-9),new(520,340+more),new Color(.06f,.02f,.13f,.45f)); paper.Box(card,Vector2.zero,new(520,340+more),MenuPaper.Cream); paper.Box(card,new(0,170+up),new(150,40),Color.white,"LibMenuTape",-2);
        paper.Text(card,"暫停",new(0,112+up),new(400,46),32,MenuPaper.Ink);
        note=paper.Text(card,"",new(0,64+up),new(470,48),16,new Color32(120,98,136,255),TextAlignmentOptions.Center,true);
        TextMeshProUGUI Add(float y,string text,string icon,System.Action go,Color sheetColor) { var t=paper.Tag(card,new(0,y+up),new(340,extra>2?52:58),text,icon,go,22,-12,sheetColor); rows.Add(t.pick); return t.label; }
        Add(-2,"繼續","Play",Continue,MenuPaper.Kraft); Add(-2-gap,"離開這一關","Exit",Exit,MenuPaper.Kraft); low=-2-gap*2;
        if(gentle) { Add(low,"存檔在這裡","Save",Store,MenuPaper.Kraft); low-=gap; }
        if(learn) { Add(low,Drill.On?"跳過練習":"練習一次","Paw",() => { DisplaySettingsMenu.Click(1); bool to=!Drill.On; Unfreeze(); if(to) DrillWipe.Cover("練習一下",() => CampusZoneRegistry.Instance.Swap(true,level)); else Drill.Skip(); },MenuPaper.Kraft); low-=gap; }
        if(gentle)
        {
            ease=Add(low,Ease.Word,"Gear",() => { DisplaySettingsMenu.Cue("turn"); Page(true); },MenuPaper.Kraft); low-=gap; Levels();
        }
        if(level is IPauseSwitch own) turn=Add(low,own.Word,null,() => { own.Flip(); turn.text=own.Word; DisplaySettingsMenu.Cue("turn"); },MenuPaper.Kraft);
        foot=paper.Text(card,Thumbs.Say("Esc 繼續　　↑ ↓ 選擇　　Enter 確認",""),new(0,-138-up),new(470,26),14,new Color32(120,98,136,255));
        ready=paper.Group(null,"Ready",new(0,188),new(260,64));     // 主角都站在畫面中下，牌子放上面才不會蓋到
         paper.Box(ready,Vector2.zero,new(260,64),new Color32(49,30,70,235)); paper.Text(ready,"預備",new(0,10),new(240,32),21,MenuPaper.Cream);
        bar=paper.Box(ready,new(0,-18),new(220,8),MenuPaper.Gold); ready.gameObject.SetActive(false);
    }
    /// 選難度的那一頁。要從這一段的開頭重來才會生效，先說清楚再選。
    void Levels()
    {
        scale3=paper.Group(sheet,"Levels",new(0,10),new(560,440)); paper.Box(scale3,new(5,-9),new(560,440),new Color(.06f,.02f,.13f,.45f)); paper.Box(scale3,Vector2.zero,new(560,440),MenuPaper.Cream); paper.Box(scale3,new(0,220),new(150,40),Color.white,"LibMenuTape",2);
        paper.Text(scale3,"難度",new(0,172),new(400,46),32,MenuPaper.Ink); paper.Text(scale3,"換了會從這一段的開頭重來",new(0,130),new(500,28),17,new Color32(120,98,136,255));
        string[] what={"","不會失敗，對手慢、時間多","對手和時間放寬","原本的難度，有挑戰章"};
        for(int i=1;i<=3;i++)
        {
            var to=(Ease.Level)i; var t=paper.Tag(scale3,new(0,148-68*i),new(480,60),Ease.Names[i],i==1?"Paw":i==2?"Play":"Star",() => Switch(to),23,-10,MenuPaper.Kraft); levels.Add(t.pick);
            paper.Text(t.label.transform.parent,what[i],new(66,1),new(300,34),17,new Color32(91,68,120,255),TextAlignmentOptions.Left);
        }
        levels.Add(paper.Tag(scale3,new(0,-132),new(480,54),"返回","Exit",() => { DisplaySettingsMenu.Cue("close"); Page(false); },21,-10,MenuPaper.Kraft).pick); scale3.gameObject.SetActive(false);
    }
    void Page(bool level) { picks=level?levels:rows; focus=level?(int)Ease.Now-1:0; card.gameObject.SetActive(!level); if(scale3) scale3.gameObject.SetActive(level); foreach(var p in picks) p.warm=0; }
    void Switch(Ease.Level to)
    {
        if(to==Ease.Now) { DisplaySettingsMenu.Cue("close"); Page(false); return; }
        DisplaySettingsMenu.Click(1); Ease.Now=to; Unfreeze(); var r=CampusZoneRegistry.Instance; bool learn=Drill.Due(r.Get(Free.Here)); DrillWipe.Cover(learn?"先練習":Ease.Name,() => r.Swap(learn,level));
    }
    void Animate(float dt)
    {
        age+=dt; float e=1-Mathf.Pow(1-Mathf.Clamp01(age/.16f),3); card.localScale=Vector3.one*(Mathf.Lerp(.92f,1,e)*Thumbs.Pick(1,Mathf.Min(1.38f,690/tall))); card.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(-2,0,e));
        if(scale3) { scale3.localScale=Vector3.one*Thumbs.Pick(1,1.38f); }
        for(int i=0;i<picks.Count;i++) picks[i].look(i==focus);
    }

    /// 測試用。
    internal string State => step+(step==Step.Menu?" focus "+focus:"");
    internal string Note => note?note.text:"";
    internal List<string> Faults() => paper==null?new List<string>{"not built"}:paper.Faults();
}
