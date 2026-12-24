using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.InputSystem;

/// 試玩版開放的地方都淨化之後的結束卡：說清楚只開放到這裡，讓人選接下來要做什麼。
/// 每過關一次出現一次，等淨化演出和新章小卡都結束才翻出來，不蓋住別的畫面。正式版不會建立。
public sealed class TrialEnd : MonoBehaviour
{
    MenuPaper paper; RectTransform sheet,card; AlbumBook album; readonly List<MenuPaper.Pick> picks=new();
    bool due,open; ZoneRuntimeData last; int focus; float calm,age;
    internal bool Shown => open;

    /// 剛過關，等空檔出現。
    internal void Ask(ZoneRuntimeData from) { due=true; calm=0; last=from; }
    /// 讀檔、開新遊戲、又進了關卡：這一次就不用再說。
    internal void Drop() => due=false;

    void OnDestroy() { if(open) PlayerContext.PanelOpen=false; paper?.Release(); }

    void Update()
    {
        float dt=Mathf.Min(Time.unscaledDeltaTime,.05f);
        if(open) { Animate(dt); Choose(Keyboard.current,Mouse.current); return; }
        if(!due || !MenuPaper.Font) return;
        if(!album) album=GetComponent<AlbumBook>();
        bool free=PlayerContext.Root && !PlayerContext.PanelOpen && !PurificationDirector.Playing && !DebugWeatherToggle.Visible && !(album && album.Carded) && Album.fresh.Count==0 && Album.feasts.Count==0;
        calm=free?calm+dt:0; if(calm>.5f) Open();
    }

    void Open()
    {
        due=false; open=true; age=0; focus=0; PlayerContext.PanelOpen=true; Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
        paper??=new MenuPaper("Trial end",915); sheet=paper.Group(null,"Sheet"); MenuPaper.Fill(sheet); paper.Veil(sheet,new Color(.13f,.08f,.22f,.62f));
        var size=new Vector2(760,590); card=paper.Group(sheet,"Card",new(0,-4),size);
        paper.Box(card,new(6,-10),size,new Color(.06f,.02f,.13f,.45f)); paper.Box(card,Vector2.zero,size,MenuPaper.Cream); paper.Box(card,new(0,295),new(180,44),Color.white,"LibMenuTape",-2);
        paper.Box(card,new(-250,205),new(112,112),Color.white,"LibCampIcon"+(int)last.id,-6);
        paper.Text(card,"試玩版到這裡結束",new(70,232),new(520,54),38,MenuPaper.Ink); paper.Text(card,"謝謝你來玩！",new(70,182),new(520,40),27,MenuPaper.Rose);
        paper.Text(card,(Trial.Zones<=3?Trial.Names:$"開放的 {Trial.Zones} 區")+(Trial.Zones>1?"都淨化了":"淨化了")+"\n其他地方的門還沒開放",new(0,122),new(710,72),24,MenuPaper.Plum);
        Add(38,"再玩一次 "+last.name,"Play",Replay); Add(-62,"在校園走走","Paw",Close); Add(-162,"回到封面","Home",Home);
        paper.Text(card,"進度已經自動存好",new(0,-248),new(600,32),20,new Color32(120,98,136,255));
        Animate(0); DisplaySettingsMenu.Cue("open");
    }
    void Add(float y,string text,string icon,System.Action go) => picks.Add(paper.Tag(card,new(0,y),new(540,86),text,icon,go,27,-14,MenuPaper.Kraft).pick);

    void Animate(float dt)
    {
        age+=dt; float e=1-Mathf.Pow(1-Mathf.Clamp01(age/.18f),3); card.localScale=Vector3.one*Mathf.Lerp(.92f,1,e); card.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(-2,0,e));
        for(int i=0;i<picks.Count;i++) picks[i].look(i==focus);
    }

    void Choose(Keyboard k,Mouse m)
    {
        if(age<.35f) return;        // 剛翻出來時，正在走路或轉視角的手指不會誤按
        if(k!=null)
        {
            if(k.escapeKey.wasPressedThisFrame) { Close(); return; }
            int way=k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame?-1:k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame?1:0; if(way!=0) { focus=(focus+way+picks.Count)%picks.Count; DisplaySettingsMenu.Click(0); }
            if(k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) { picks[focus].press(); return; }
        }
        if(m==null || !m.leftButton.wasPressedThisFrame) return; var at=m.position.ReadValue();
        for(int i=0;i<picks.Count;i++) if(RectTransformUtility.RectangleContainsScreenPoint(picks[i].area,at)) { focus=i; picks[i].press(); return; }
    }

    void Shut() { open=false; picks.Clear(); if(sheet) Destroy(sheet.gameObject); sheet=card=null; }
    void Close() { DisplaySettingsMenu.Cue("close"); StartCoroutine(Late(null)); Shut(); }
    void Replay() { DisplaySettingsMenu.Click(1); StartCoroutine(Late(()=>{ var r=CampusZoneRegistry.Instance; r.Enter(last); })); Shut(); }
    /// 等這一下過去再交還操作，免得同一下又叫出暫停或別的畫面。
    static IEnumerator Late(System.Action then) { yield return null; PlayerContext.PanelOpen=false; Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false; then?.Invoke(); }
    void Home()
    {
        DisplaySettingsMenu.Click(1); var menu=FindFirstObjectByType<DisplaySettingsMenu>(); Shut(); PlayerContext.PanelOpen=false; if(menu) menu.Home();
    }
}
