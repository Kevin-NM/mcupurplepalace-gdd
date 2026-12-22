using System.Collections;
using MingChuan.CampusCore;
using UnityEngine;

/// 淨化演出。鏡頭退到看得見整棟的位置，看顏色從門口往外擴散、結晶碎掉、朋友跑出來，再回到玩家眼前。
public sealed class PurificationDirector : MonoBehaviour
{
    static PurificationDirector active;
    public static bool Playing => active && active.running;
    /// 正在演出哪一區，字幕用。
    internal static ZoneId Zone { get; private set; }
    internal static float Age { get; private set; }
    Transform view;
    Vector3 homePosition;
    Quaternion homeRotation;
    bool running;
    internal const float Length=4.6f;

    void Awake() => active=this;
    void OnDisable() { Release(); }
    void OnDestroy() { if(active==this) active=null; }

    internal static bool Begin(ZoneId id)
    {
        var stage=CampusStage.Instance;
        if(!active || !stage || active.running || !Camera.main) return false;
        active.StartCoroutine(active.Sequence(id,stage));
        return true;
    }

    /// 立刻結束演出，畫面直接到淨化後的樣子。
    internal static void Skip() { if(active) active.Release(); }

    /// 整段作廢，不補上結果：讀檔、回封面前用，外觀由之後的進度決定。
    internal static void Cancel() { if(!active) return; active.StopAllCoroutines(); active.Release(); }

    IEnumerator Sequence(ZoneId id,CampusStage stage)
    {
        running=true; Zone=id; Age=0;
        view=Camera.main.transform;
        homePosition=view.localPosition; homeRotation=view.localRotation;
        yield return null;                                          // 等關卡鏡頭收掉、校園重新打開
        var zones=stage.GetComponent<CampusZones>();
        var (eye,look)=zones.Vantage(id);
        var from=view.position; var facing=view.rotation;
        var music=FindFirstObjectByType<PalaceMusic>();
        bool burst=false; float shake=0;
        for(float t=0;t<Length && running;t+=Time.deltaTime)
        {
            Age=t;
            float go=Mathf.SmoothStep(0,1,Mathf.Min(t/.75f,(Length-t)/.70f));
            var drift=eye+(look-eye).normalized*(1.6f*t/Length);
            view.position=Vector3.Lerp(from,drift,go);
            view.rotation=Quaternion.Slerp(facing,Quaternion.LookRotation(look-drift),go);
            if(!burst && t>.70f)
            {
                burst=true;
                zones.Purify(id);
                shake=.16f;
            }
            if(shake>0) { shake=Mathf.Max(0,shake-Time.deltaTime); view.position+=view.rotation*new Vector3(Mathf.Sin(shake*153),Mathf.Sin(shake*97),0)*(.025f*shake/.16f); }
            if(music) music.OpenLobby((t-1)/2);
            yield return null;
        }
        if(!burst) zones.Purify(id);
        Release();
    }

    void Release()
    {
        if(!running) return;
        running=false;
        if(view) view.SetLocalPositionAndRotation(homePosition,homeRotation);
    }
}
