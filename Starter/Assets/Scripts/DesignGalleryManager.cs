using System;
using UnityEngine;

public enum GalleryStage { Tutorial, Butterfly, Cat, Finale, Completed }

public sealed class DesignGalleryManager : MonoBehaviour
{
    [NonSerialized] public PhotoCameraController photo;
    [NonSerialized] public PhotoSubject paperMan, butterfly, cat;
    [NonSerialized] public GalleryPropInteractable fan, spotlight, yarnLauncher, console;
    [NonSerialized] public GalleryFrameDisplay[] frames;
    [NonSerialized] public Behaviour[] disabledInside;
    public int tutorialPass = 450, stagePass = 700;
    public float finaleSeconds = 12f;
    public GalleryStage Stage { get; private set; }
    public event Action<GalleryStage> StageChanged;

    GalleryPropInteractable[] props;
    PhotoSubject[][] targets;
    ClickSelector selector;
    GallerySounds sounds;
    bool inside;
    float completedAt;
    Color initialFog;
    float initialDistance;

    void Start()
    {
        GalleryBuilder.Build(this);
        sounds = new GallerySounds(gameObject);
        paperMan.idleHint = null;
        props = new[] { fan, spotlight, yarnLauncher, console };
        targets = new[] { new[] { paperMan }, new[] { butterfly }, new[] { cat },
            new[] { paperMan, cat, butterfly }, Array.Empty<PhotoSubject>() };
        foreach (var prop in props) prop.Activated += Activate;
        photo = Camera.main.gameObject.AddComponent<PhotoCameraController>();
        selector = photo.GetComponent<ClickSelector>();
        photo.Subjects = () => targets[(int)Stage];
        photo.WeatherKnown = HasWeather;
        photo.Caption = Caption;
        photo.ShotTaken += Judge;
        PlayerContext.ZoneChanged += ChangeZone;
        GameEvents.CoreDestroyed += OnCompleted;
        ResetStage();
        ChangeZone(PlayerContext.Zone);
    }

    void OnDestroy()
    {
        sounds?.Dispose();
        PlayerContext.ZoneChanged -= ChangeZone;
        GameEvents.CoreDestroyed -= OnCompleted;
        if (photo)
        {
            photo.ShotTaken -= Judge;
            Destroy(photo);
        }
    }

    static bool HasWeather() => WeatherRuleHub.Instance && WeatherRuleHub.Instance.Latest.valid;

    static string Caption()
    {
        if (!HasWeather()) return "無天氣紀錄";
        var rules = WeatherRules.Current;
        return rules.fog ? "霧中顯影" : rules.rain ? "雨聲伴奏" : rules.hot ? "熱浪曝光" : "晴光洋紅";
    }

    public void Replay() => Advance(GalleryStage.Tutorial);

    void ChangeZone(PalaceId zone)
    {
        if (inside == (zone == PalaceId.Design)) return;
        inside = zone == PalaceId.Design;
        if (!inside) sounds.Stop();
        if (inside) disabledInside = Array.FindAll(FindObjectsByType<BoxDisguise>(FindObjectsSortMode.None), box => box.enabled);
        foreach (var item in disabledInside)
            if (item) item.enabled = !inside;
        photo.SetAvailable(inside && Stage != GalleryStage.Completed);
        ResetStage();
    }

    void ResetStage()
    {
        foreach (var prop in props) prop.ResetProp();
        fan.Unlocked = inside && Stage == GalleryStage.Butterfly;
        spotlight.Unlocked = yarnLauncher.Unlocked = inside && Stage == GalleryStage.Cat;
        console.Unlocked = inside && Stage == GalleryStage.Finale;
    }

    void Activate(GalleryPropInteractable prop)
    {
        sounds.Activate();
        if (prop == console)
            foreach (var actor in props) actor.Play(finaleSeconds, true);
        else prop.Play(prop.duration, false);
    }

    void Judge(PhotoShot shot)
    {
        if (!inside || Stage == GalleryStage.Completed) return;
        bool passed = Stage == GalleryStage.Tutorial ? shot.Score.Base >= tutorialPass :
            shot.Score.Base >= stagePass && shot.Score.Moment != 0;
        photo.Passed = passed;
        sounds.Shot(passed, passed && Stage == GalleryStage.Finale);
        if (!passed) return;
        if (Stage == GalleryStage.Tutorial)
        {
            Advance(GalleryStage.Butterfly);
            return;
        }
        photo.KeepPhoto();
        frames[(int)Stage - 1].Show(shot.Image, shot.Caption);
        if (Stage == GalleryStage.Finale) GameEvents.RaiseCoreDestroyed(PalaceId.Design);
        else Advance(Stage + 1);
    }

    void Advance(GalleryStage next)
    {
        Stage = next;
        photo.Prints = Mathf.Clamp((int)next - 1, 0, 3);
        photo.Remaining = 0;
        ResetStage();
        StageChanged?.Invoke(next);
    }

    // Normal completion and the editor's F8 shortcut share the same event.
    void OnCompleted(PalaceId id)
    {
        if (id != PalaceId.Design || Stage == GalleryStage.Completed) return;
        Advance(GalleryStage.Completed);
        if (inside) photo.Finish();
        completedAt = Time.time;
        initialFog = RenderSettings.fogColor;
        initialDistance = RenderSettings.fogEndDistance;
    }

    int lit;
    void Update()
    {
        if (!inside) return;
        if (Stage == GalleryStage.Completed)
        {
            float elapsed = Time.time - completedAt;
            if (lit < frames.Length && elapsed >= lit * .55f) frames[lit++].Illuminate();
            float t = Mathf.SmoothStep(0, 1, elapsed / 3f);
            RenderSettings.fogColor = Color.Lerp(initialFog, new Color(.88f, .76f, .97f), t);
            RenderSettings.fogEndDistance = Mathf.Lerp(initialDistance, 100, t);
            return;
        }
        var active = Stage == GalleryStage.Finale ? console : Stage == GalleryStage.Cat ? yarnLauncher : fan;
        photo.Remaining = active.Remaining;
        photo.Window = active.duration;
        photo.Prompt = selector.Hovered switch
        {
            GalleryPropInteractable prop when prop.CanClick => "E  /  左鍵   " + prop.prompt,
            DoorPortal => "E  /  左鍵   暫離畫廊，保留進度",
            _ => "按住右鍵 舉機    靠近機關後按 E 或左鍵"
        };
        photo.Guide = Stage switch
        {
            GalleryStage.Tutorial => $"練習   沉思的紙人   /   {tutorialPass} 分\n對準左側紙人，放大到畫面高度的三至六成",
            GalleryStage.Butterfly => fan.IsActive ? "01   起飛的紙蝶\n趁紙蝶飛舞時拍下牠" :
                $"01   起飛的紙蝶   /   {stagePass} 分\n啟動右側電風扇，紙蝶會飛舞 6 秒",
            GalleryStage.Cat when !spotlight.IsReady => spotlight.IsActive ? "02   聚光燈轉向中…" :
                $"02   聚光燈下的跳躍紙貓   /   {stagePass} 分\n走到左側，將聚光燈轉向中央",
            GalleryStage.Cat => yarnLauncher.IsActive ? "02   聚光燈下的跳躍紙貓\n等紙貓跳起來再拍！" :
                "02   聚光燈下的跳躍紙貓\n啟動中央偏右的毛球彈射器",
            _ => console.IsActive ? "03   覺醒的立體畫廊\n回到紅線，讓三位主角一起入鏡！" :
                $"03   覺醒的立體畫廊   /   {stagePass} 分\n啟動左側總控台，回到紅線拍攝 12 秒大秀"
        };
    }
}
