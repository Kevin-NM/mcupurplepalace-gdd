using System;
using System.Collections;
using System.Collections.Generic;
using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// 練習裡的一步：一句話、要按的鍵、要成功幾次。
public sealed class DrillStep
{
    /// 標題（十四個字以內）與一句怎麼做。怎麼做的那句電腦和觸控分開寫。
    public string title, say;
    /// 卡住一陣子之後換的說法。
    public string hint;
    /// 示範的鍵，用空格隔開：W A S D 這類字母、Space、Shift、Tab、MouseL、MouseR、MouseL~（按住往旁邊拉）、Mouse~（移動滑鼠）、MouseL_（按住）。
    /// 「+」表示前後兩下，例如 "Space + Shift"。
    public string keys="";
    /// 觸控時要亮起來的鍵。Key.W 代表整個搖桿或方向鍵。
    public Key[] touch=Array.Empty<Key>();
    /// 觸控時那顆鍵上寫什麼，練習卡照著畫一顆。
    public string touchWord;
    /// 觸控時手指要示範的動作："" 沒有、"drag" 在畫面上拖、"tap" 點畫面。
    public string finger="";
    public int times=1;
    /// 從進關到現在做到幾次；練習只看它增加了多少。
    public Func<int> count;
    /// 不數次數、只看現在是不是這個樣子的步驟；提早做到的人不用拆掉重做。
    public Func<bool> met;
    /// 這一步開始與結束時，關卡要擺什麼、收什麼。
    public Action begin, end;
    /// 這一步是不是能開始了（等演出、等場地擺好）。
    public Func<bool> ready;
}

/// 有練習的關卡實作這個。練習用的是同一關的場景與規則，由關卡自己在 Drill.On 時擺成練習的樣子。
public interface IDrill
{
    DrillStep[] Lessons();
    /// 開場已經結束，可以操作了。
    bool DrillReady { get; }
    /// 練習卡要放低多少或往旁邊挪多少，讓開主角。
    Vector2 DrillCard => default;
}

/// 進關前的練習。第一次走進一關先練，練完畫面一蓋就正式開始；暫停畫面可以再練一次。
/// 建立在自由模式上：進度先收起來、不會失敗、不計成績，離開時原樣放回。
public sealed class Drill : MonoBehaviour
{
    public static bool On { get; private set; }
    /// 測試換成別的，才不會動到玩家的紀錄。
    internal static string Slot="Drill.";
    static ZoneId zone; static Drill me;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { On=false; me=null; passed=null; }

    /// 15 自己有完整的練習。
    internal static bool Has(ZoneId id) => typeof(IDrill).IsAssignableFrom(CampusZoneRegistry.Game(id));
    internal static bool Seen(ZoneId id) => PlayerPrefs.GetInt(Slot+(int)id,0)==1;
    static void Mark(ZoneId id) { PlayerPrefs.SetInt(Slot+(int)id,1); PlayerPrefs.Save(); }
    /// 這扇門要不要先練習：選了新手或簡單，沒練過，也還沒過關。困難的人自己從暫停畫面選。
    internal static bool Due(ZoneRuntimeData z) => Ease.Teach && Has(z.id) && !Seen(z.id) && z.state!=ZoneState.Purified;
    /// 開新遊戲：下一個玩的人可能沒玩過。
    internal static void Forget() { for(int i=0;i<=17;i++) PlayerPrefs.DeleteKey(Slot+i); PlayerPrefs.Save(); }

    internal static void Start(ZoneId id,Type level) { Free.Start(id,new Dictionary<string,int>{[Free.Safety]=1},level); On=true; zone=id; }
    internal static void Stop() { On=false; me=null; }
    /// 觸控鍵現在要不要閃。
    internal static bool Calls(Key k) => On?me && me.asking && Array.IndexOf(me.steps[me.at].touch,k)>=0:CampusWarmup.Calls(k);
    /// 畫面上要不要有「跳過」。
    internal static bool Skippable => On || CampusWarmup.On;
    /// 剛剛把練習從頭做完（不是跳過）的那一關。08 和 16 的練習就是正式關的第一段，做完就算數，直接從下一段開始。
    static ZoneId? passed;
    internal static bool Graduated(ZoneId id) { bool yes=!On && !Free.On && passed==id; if(!On) passed=null; return yes; }
    /// 從暫停畫面跳過。
    internal static void Skip() { if(me) me.Finish(false); }

    /// 玩家已經自己做到第 step 步了。還沒教到那裡就不用再教。
    internal static void Pass(int step) { if(me && !me.ending && me.at<step) me.Finish(true); }

    IDrill host; DrillStep[] steps; int at=-1, from, got; bool asking, ending; float stuck, wait; DrillCard card; Coroutine script;
    /// 測試用。
    internal int Step => at; internal int Got => got; internal bool Asking => asking; internal DrillCard Card => card;

    internal void Bind(ZoneId id,IDrill level) { me=this; zone=id; host=level; script=StartCoroutine(Go()); }

    IEnumerator Go()
    {
        yield return null; steps=host.Lessons(); card=new GameObject("Drill card",typeof(RectTransform)).AddComponent<DrillCard>(); card.transform.SetParent(transform,false); card.Build(steps.Length,host.DrillCard);
        Tidy(); while(!host.DrillReady) yield return null;
        DisplaySettingsMenu.Cue("open");
        for(at=0;at<steps.Length;at++)
        {
            var s=steps[at]; got=0; stuck=0; s.begin?.Invoke(); while(s.ready!=null && !s.ready()) yield return null;
            int Count() => s.met!=null?(s.met()?s.times:0):s.count()-from; from=s.met!=null?0:s.count(); card.Show(at,s); asking=true;
            while(got<s.times)
            {
                if(!LevelPause.Frozen)
                {
                    int n=Mathf.Clamp(Count(),0,s.times); if(n>got) { got=n; stuck=0; card.Stamp(got); DisplaySettingsMenu.Cue("pick"); }
                    stuck+=Time.unscaledDeltaTime; if(stuck>(Ease.Now==Ease.Level.Novice?Soon:Patience) && s.hint!=null) card.Hint(s.hint);
                }
                yield return null;
            }
            asking=false; card.Good(); DisplaySettingsMenu.Cue("turn"); yield return Rest(Praise); s.end?.Invoke();
        }
        Finish(true);
    }
    const float Patience=8, Soon=5, Praise=1.15f;
    static IEnumerator Rest(float s) { for(float t=0;t<s;) { if(!LevelPause.Frozen) t+=Time.unscaledDeltaTime; yield return null; } }

    /// 練習卡已經畫了要按的鍵，關卡最下面那條按鍵說明的底條就空著，收起來。
    void Tidy() { foreach(var i in GetComponentsInChildren<UnityEngine.UI.Image>(true)) { var r=i.rectTransform; if(r.anchorMin==new Vector2(.5f,0) && r.anchoredPosition==new Vector2(0,20) && r.sizeDelta.y<30) i.enabled=false; } }

    void Finish(bool all)
    {
        if(ending) return; ending=true; passed=all?zone:null; asking=false; if(script!=null) StopCoroutine(script); Mark(zone); if(card) card.Bye();
        DrillWipe.Cover("上場！",() => { if(this && host is ILevel level) CampusZoneRegistry.Instance.Swap(false,level); });
    }

    void Update()
    {
        var k=Keyboard.current; if(k!=null && !ending && !LevelPause.Frozen && card && k.nKey.wasPressedThisFrame) Finish(false);
    }
    void OnDestroy() { if(me==this) me=null; }
}
