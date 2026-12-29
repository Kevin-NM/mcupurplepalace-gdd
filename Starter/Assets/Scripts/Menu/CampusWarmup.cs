using System;
using System.Collections;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.InputSystem;

/// 開新遊戲踏進校園時的暖身：轉頭、走路、開地圖、進門。給第一次拿滑鼠玩遊戲的人，按 N 可以跳過。
public sealed class CampusWarmup : MonoBehaviour
{
    static CampusWarmup me;
    internal static bool On => me && !me.leaving;
    static string Key_ => Drill.Slot+"0";
    internal static bool Seen => PlayerPrefs.GetInt(Key_,0)==1;
    internal static bool Calls(Key k) => me && me.asking && Array.IndexOf(me.now.touch,k)>=0;

    /// 沒做過才開始；回傳有沒有開始。
    internal static bool Begin() { if(!Ease.Teach || Seen || me || !PlayerContext.Root) return false; me=new GameObject("Campus warmup").AddComponent<CampusWarmup>(); return true; }

    DrillCard card; DrillStep now; DrillStep[] steps; bool asking, leaving; int at, got; float yaw, turned, walked; Vector3 was; int maps; bool mapWas; CampusZoneRegistry registry;
    /// 測試用。
    internal int Step => at; internal DrillCard Card => card; internal bool Asking => asking;

    IEnumerator Start()
    {
        registry=CampusZoneRegistry.Instance; card=new GameObject("Card",typeof(RectTransform)).AddComponent<DrillCard>(); card.transform.SetParent(transform,false);
        steps=new DrillStep[]
        {
            new(){ title="轉頭看看四周", say=Thumbs.Say("把滑鼠往左或往右移，畫面會跟著轉","手指在畫面右半邊左右滑"), hint=Thumbs.Say("滑鼠不用按，只要在桌上移動","從右半邊中間開始，往旁邊滑"), keys="Mouse~", finger="drag", times=2, count=() => (int)(turned/60) },
            new(){ title="往前走幾步", say=Thumbs.Say("按住鍵盤的 W 往前走，A 往左、D 往右","左手推左邊的圓盤，往上推就是往前走"), hint=Thumbs.Say("W 在鍵盤左上方，按著不要放","手指按在左邊的圓盤上，往上推"), keys="W A S D", touch=new[]{Key.W}, times=3, count=() => (int)(walked/2.5f) },
            new(){ title="打開地圖", say=Thumbs.Say("按 M 打開地圖，選一個想去的地方","按右上角的「地圖」，選一個想去的地方"), hint=Thumbs.Say("M 在鍵盤最下面那一排的右邊","「地圖」在畫面右上角"), keys="M", touch=new[]{Key.M}, touchWord="地圖", count=() => maps },
            new(){ title="走進門裡", say=Thumbs.Say("看著紫色漩渦的門，按 E 就會進去","看著紫色漩渦的門，按黃色的大鍵"), hint=Thumbs.Say("在地圖上按 Enter，就會直接走到門口","在地圖上點「走到門口」，就會直接到"), keys="W + E", touch=new[]{Key.W,Key.E}, touchWord="進門", count=() => registry.InChallenge?1:0 },
        };
        card.Build(steps.Length,default); was=PlayerContext.Root.position; yaw=PlayerContext.Root.eulerAngles.y; yield return new WaitForSecondsRealtime(.6f); DisplaySettingsMenu.Cue("open");
        for(at=0;at<steps.Length;at++)
        {
            now=steps[at]; int from=now.count(); got=0; float stuck=0; card.Show(at,now); asking=true;
            while(got<now.times)
            {
                if(registry.InChallenge && at<3) { Done(); yield break; }      // 自己就走進門了，不用再教
                if(!PlayerContext.PanelOpen || registry.InChallenge) { int n=Mathf.Clamp(now.count()-from,0,now.times); if(n>got) { got=n; stuck=0; card.Stamp(n); DisplaySettingsMenu.Cue("pick"); } stuck+=Time.unscaledDeltaTime; if(stuck>8) card.Hint(now.hint); }
                yield return null;
            }
            asking=false; if(at==steps.Length-1) break; card.Good(); DisplaySettingsMenu.Cue("turn"); for(float t=0;t<1.15f;t+=Time.unscaledDeltaTime) yield return null;
        }
        Done();
    }
    void Done() { if(leaving) return; leaving=true; asking=false; PlayerPrefs.SetInt(Key_,1); PlayerPrefs.Save(); card.Bye(); if(!registry.InChallenge) registry.Welcome(); Destroy(gameObject,.35f); }

    void Update()
    {
        if(!PlayerContext.Root || !card) return; bool map=PlayerContext.PanelOpen && !registry.InChallenge && Time.timeScale>0;
        if(map && !mapWas) maps++; mapWas=map; card.Hide(PlayerContext.PanelOpen);
        if(!PlayerContext.PanelOpen)
        {
            float y=PlayerContext.Root.eulerAngles.y; turned+=Mathf.Abs(Mathf.DeltaAngle(yaw,y)); yaw=y; var p=PlayerContext.Root.position; float d=Vector3.Distance(p,was); if(d<2) walked+=d; was=p;
            var k=Keyboard.current; if(k!=null && k.nKey.wasPressedThisFrame) Done();
        }
        else { was=PlayerContext.Root.position; yaw=PlayerContext.Root.eulerAngles.y; }
        if(registry.InChallenge && at<3) Done();
    }
    void OnDestroy() { if(me==this) me=null; }
}
