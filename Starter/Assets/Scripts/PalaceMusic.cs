using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using MingChuan.CampusCore;
using UnityEngine;
using UnityEngine.Networking;

/// 全遊戲的配樂。曲子都是自製的，隨遊戲放在 StreamingAssets/Music；想換成自己的歌，把檔案改成同樣的檔名放進 LocalMusic 就會優先播放。
public sealed class PalaceMusic : MonoBehaviour
{
    const string Cover = "CampusTitle", Campus = "CampusWalk";
    /// 每一關播哪一首。10 的配樂由法庭自己換、15 的歌要和譜面逐取樣對齊，都由關卡自己播，這裡在關內保持安靜。
    static readonly Dictionary<ZoneId, string> Songs = new()
    {
        [ZoneId.Info] = "Rewrite", [ZoneId.Design] = "Roll", [ZoneId.Dining] = "Slide", [ZoneId.Soccer] = "SoccerCup", [ZoneId.Gym] = "GymRelay", [ZoneId.Library] = "LibraryNight",
        [ZoneId.Tourism] = "CustomsDesk", [ZoneId.Technology] = "MagnetLab", [ZoneId.Network] = "FiberRush", [ZoneId.Teaching] = "ExamLoop", [ZoneId.Dorm] = "DormNight",
        [ZoneId.Housing] = "MovingDay", [ZoneId.Garden] = "SeasonGarden", [ZoneId.Side] = "FoldStreet", [ZoneId.Gate] = "FinalExam",
    };
    /// 隨遊戲附的每一首，全部自製。建置時會核對 StreamingAssets/Music，多出來的檔案不准打包，免得混進有版權的歌。
    public static readonly string[] Shipped =
    {
        Cover, Campus, "Rewrite", "Roll", "Slide", "SlideRush", "SoccerCup", "GymRelay", "GymRelayRush", "LibraryNight", "CustomsDesk", "MagnetLab", "FiberRush",
        "CourtTrial", "CourtTestimony", "CourtCross", "CourtChase", "CourtTruth", "CourtVictory", "CourtRecess",
        "ExamLoop", "DormNight", "MovingDay", "SeasonGarden", "Stop", "FoldStreet", "FinalExam", "FinalExam2", "FinalExam3",
    };
    static bool SelfScored(ZoneId? zone) => zone is ZoneId.Society or ZoneId.Stop;
    /// 檔案都做到 -18 LUFS，乘上這裡之後約 -29 到 -31，讓音效在前面。
    static float TrackGain(string track) => track switch { Cover => .28f, Campus => .23f, "LibraryNight" => .21f, _ => .25f };
    const float FadeSeconds = .38f;
    AudioSource source;
    AudioLowPassFilter lobby;
    float initialCutoff;

    public void OpenLobby(float progress)
    {
        if (lobby && lobby.enabled)
            lobby.cutoffFrequency = Mathf.Lerp(initialCutoff, 22000, progress);
    }
    Coroutine switching;
    bool title;
    ZoneId? challenge;
    int act;
    float duck = 1;
    bool steady;

    AudioSource layer;
    float rush, rushGoal;

    /// 忙起來時把同一首歌的第二層（檔名加 Rush）疊上來。0 是只有原曲。
    public void Rush(float level) => rushGoal = Mathf.Clamp01(level);

    /// 關卡可以暫時壓低配樂（1 為原本音量），換區或離開關卡時回到 1。
    public void Duck(float level) => duck = Mathf.Clamp01(level);

    float narrow;
    AudioHighPassFilter thin;

    /// 側門壓成 2D 時音樂也變薄（0 為原音，1 像紙盒裡的喇叭），換區或離開關卡時回到 0。大廳音樂自己用著低通，不受影響。
    public void Narrow(float amount)
    {
        narrow = Mathf.Clamp01(amount);
        if (!lobby || source.clip && source.clip.name == Campus) return;
        if (!thin) thin = gameObject.AddComponent<AudioHighPassFilter>();
        lobby.enabled = thin.enabled = narrow > .005f;
        lobby.cutoffFrequency = Mathf.Lerp(20000, 4200, Mathf.Sqrt(narrow));
        thin.cutoffFrequency = Mathf.Lerp(10, 260, narrow);
    }

    void Update()
    {
        if (steady && source && source.clip)
            source.volume = Mathf.MoveTowards(source.volume, TrackGain(source.clip.name) * duck, Time.unscaledDeltaTime * .3f);
        rush = Mathf.MoveTowards(rush, rushGoal, Time.unscaledDeltaTime * .5f);
        if (layer) layer.volume = source.volume * rush;
    }

    public void SetChallenge(ZoneId? zone)
    {
        duck = 1;
        rush = rushGoal = 0;
        act = 0;
        challenge = zone;
        if (source) Change();
    }

    /// 同一關換到下一段的曲子（17 的三個階段）：0 是原曲，之後是檔名加 2、加 3。已經是那一首就不動。
    public void Act(int step)
    {
        if (step == act) return;
        act = step;
        if (source) Change();
    }

    public void SetTitle(bool active)
    {
        if (title == active) return;
        title = active;
        if (source) Change();
    }
    static string folder;
    /// 這首曲子的完整路徑：先看玩家自己放的 LocalMusic，再看隨遊戲附的。兩邊都沒有時是 null。
    public static string LocalFile(string track)
    {
        if (folder != null && File.Exists(Path.Combine(folder, track + ".ogg"))) return Path.Combine(folder, track + ".ogg");
        string shipped = Path.Combine(Application.streamingAssetsPath, "Music", track + ".ogg");
        // Android 的檔案包在 APK 裡，看不到有沒有，照打包時核對過的清單
        if (shipped.Contains("://")) return Array.IndexOf(Shipped, track) >= 0 ? shipped : null;
        return File.Exists(shipped) ? shipped : null;
    }
    /// 給 UnityWebRequest 用的位址。APK 裡的路徑本來就是網址，不能再轉一次。
    public static string Address(string path) => path.Contains("://") ? path : new Uri(path).AbsoluteUri;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        folder = null;
        // Player 可與 LocalMusic 並排，也支援工作區的 Starter 和 local_test/建置目錄。
        var root = Directory.GetParent(Application.dataPath);
        for (int i = 0; root != null && i < 3; i++, root = root.Parent)
        {
            string path = Path.Combine(root.FullName, "LocalMusic");
            if (!Directory.Exists(path)) continue;
            folder = path;
            break;
        }
        new GameObject("Palace Music").AddComponent<PalaceMusic>();
    }

    void Start()
    {
        source = gameObject.AddComponent<AudioSource>();
        lobby = gameObject.AddComponent<AudioLowPassFilter>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0;
        Change();
    }

    void Change()
    {
        bool quiet = !title && SelfScored(challenge);
        string name = title ? Cover : challenge is ZoneId z && Songs.TryGetValue(z, out var song) ? act > 0 && LocalFile(song + (act + 1)) != null ? song + (act + 1) : song : Campus;
        if (LocalFile(name) == null) name = Campus;     // 缺檔時退回校園曲，也是自製的
        lobby.enabled = name == Campus && !quiet;
        narrow = 0;
        if (thin) thin.enabled = false;
        // 還沒淨化任何一區時，校園的音樂像隔著一層霧
        var campus = CampusZoneRegistry.Instance;
        initialCutoff = campus && campus.GetPurifiedCount() > 0 ? 9000 : 1600;
        lobby.cutoffFrequency = initialCutoff;
        if (switching != null) StopCoroutine(switching);
        switching = StartCoroutine(SwitchTrack(name, quiet ? null : LocalFile(name)));
    }

    IEnumerator SwitchTrack(string track, string path)
    {
        steady = false;
        string over = path == null ? null : LocalFile(track + "Rush");
        if (source.clip)
        {
            yield return Fade(0);
            source.Stop();
            Destroy(source.clip);
            source.clip = null;
        }
        if (layer)
        {
            Destroy(layer.clip);
            Destroy(layer);
            layer = null;
        }
        if (path == null) yield break;
        using var request = UnityWebRequestMultimedia.GetAudioClip(Address(path), AudioType.OGGVORBIS);
        ((DownloadHandlerAudioClip)request.downloadHandler).streamAudio = true;
        yield return request.SendWebRequest();
        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogWarning($"[PalaceMusic] {track} 無法載入：{request.error}");
            yield break;
        }
        var clip = DownloadHandlerAudioClip.GetContent(request);
        if (!clip || clip.loadState == AudioDataLoadState.Failed)
        {
            if (clip) Destroy(clip);
            Debug.LogWarning($"[PalaceMusic] {track} 解碼失敗");
            yield break;
        }
        clip.name = track;
        source.ignoreListenerPause = track == Cover;
        source.clip = clip;
        source.outputAudioMixerGroup = SoundBoard.Bus(SoundBus.Music);
        source.volume = 0;
        if (over != null) yield return LoadLayer(over);
        if (layer)
        {
            // 兩層從同一個取樣點開始，之後就不會分開
            double at = AudioSettings.dspTime + .15;
            source.PlayScheduled(at);
            layer.PlayScheduled(at);
        }
        else source.Play();
        Debug.Log($"[PalaceMusic] {track} ({clip.length:F1}s)");
        yield return Fade(TrackGain(track) * duck);
        steady = true;
    }

    IEnumerator LoadLayer(string path)
    {
        using var request = UnityWebRequestMultimedia.GetAudioClip(Address(path), AudioType.OGGVORBIS);
        ((DownloadHandlerAudioClip)request.downloadHandler).streamAudio = true;
        yield return request.SendWebRequest();
        var clip = request.result == UnityWebRequest.Result.Success ? DownloadHandlerAudioClip.GetContent(request) : null;
        if (!clip) yield break;
        layer = gameObject.AddComponent<AudioSource>();
        layer.playOnAwake = false;
        layer.loop = true;
        layer.spatialBlend = 0;
        layer.volume = 0;
        layer.clip = clip;
        layer.outputAudioMixerGroup = source.outputAudioMixerGroup;
    }

    int fades;
    /// 一次只准一個淡入淡出：換曲換到一半又換時，停掉外層的協程不會停掉這裡，兩個會互相拉扯。
    IEnumerator Fade(float target)
    {
        int mine = ++fades;
        float rate = Mathf.Max(.05f, Mathf.Abs(source.volume - target)) / FadeSeconds;
        while (mine == fades && source.volume != target)
        {
            source.volume = Mathf.MoveTowards(source.volume, target, rate * Time.unscaledDeltaTime);
            yield return null;
        }
    }

    void OnDestroy()
    {
        if (source && source.clip) Destroy(source.clip);
        if (layer && layer.clip) Destroy(layer.clip);
    }
}
