using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

/// 僅從本機目錄載入，原聲帶不經 Unity 匯入或打包。
public sealed class PalaceMusic : MonoBehaviour
{
    // Local mixes measured at -15.1 / -17.6 / -13.8 LUFS. Aim for about -29 LUFS.
    static float TrackGain(string track) => track switch
    {
        "Info" => .27f,
        "Title" => .122f, // -10.7 LUFS before gain
        "Lobby" => .20f,
        "Rewrite" => .25f, // 01 自製曲，-18 LUFS，壓到約 -30，讓人安靜想題目
        "Roll" => .25f, // 02 自製曲，同樣 -18 LUFS，讓撿東西的聲音在前面
        "Slide" => .25f, // 03 自製曲，同上；尖峰的那一層 SlideRush 用同一個倍率疊上去
        _ => .174f
    };
    const float FadeSeconds = .38f;
    AudioSource source;
    AudioLowPassFilter lobby;
    float initialCutoff;

    public void OpenLobby(float progress)
    {
        if (lobby && lobby.enabled)
            lobby.cutoffFrequency = Mathf.Lerp(initialCutoff, 22000, progress);
    }
    string directory;
    Coroutine switching;
    bool title;
    string challenge;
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
        if (!lobby || source.clip && source.clip.name == "Lobby") return;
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

    public void SetChallenge(MingChuan.CampusCore.ZoneId? zone)
    {
        duck = 1;
        rush = rushGoal = 0;
        challenge = zone?.ToString();
        // 01、02 重做之後有自己的曲子；沒有檔案時沿用原本的 Info.ogg、Design.ogg
        if (zone == MingChuan.CampusCore.ZoneId.Info && LocalFile("Rewrite") != null) challenge = "Rewrite";
        if (zone == MingChuan.CampusCore.ZoneId.Design && LocalFile("Roll") != null) challenge = "Roll";
        if (zone == MingChuan.CampusCore.ZoneId.Dining && LocalFile("Slide") != null) challenge = "Slide";
        if (source) Change(PlayerContext.Zone);
    }

    public void SetTitle(bool active)
    {
        if (title == active) return;
        title = active;
        if (source) Change(PlayerContext.Zone);
    }
    public static bool HasDiningTrack { get; private set; }

    /// 候車亭的譜面要和音樂逐取樣對齊，由關卡自己播；這裡只淡出並安靜等它結束，不會兩首疊在一起。
    static bool SelfScored(string challenge) => challenge == nameof(MingChuan.CampusCore.ZoneId.Stop);
    static string folder;
    /// 本機音樂的完整路徑，沒有這個檔案時是 null。
    public static string LocalFile(string track)
    {
        string path = folder == null ? null : Path.Combine(folder, track + ".ogg");
        return path != null && File.Exists(path) ? path : null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        HasDiningTrack = false;
        folder = null;
        // Player 可與 LocalMusic 並排，也支援工作區的 Starter 和 local_test/建置目錄。
        var root = Directory.GetParent(Application.dataPath);
        for (int i = 0; root != null && i < 3; i++, root = root.Parent)
        {
            string path = Path.Combine(root.FullName, "LocalMusic");
            if (!Directory.Exists(path)) continue;
            var player = new GameObject("Palace Music").AddComponent<PalaceMusic>();
            player.directory = folder = path;
            break;
        }
    }

    void Start()
    {
        source = gameObject.AddComponent<AudioSource>();
        lobby = gameObject.AddComponent<AudioLowPassFilter>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0;
        PlayerContext.ZoneChanged += Change;
        Change(PlayerContext.Zone);
    }

    void Change(PalaceId zone)
    {
        bool playTitle = title && File.Exists(Path.Combine(directory, "Title.ogg"));
        string name = playTitle ? "Title" : challenge ?? (zone == PalaceId.None ? "Lobby" : zone.ToString());
        if (challenge != null && !playTitle && !File.Exists(Path.Combine(directory, name + ".ogg")))
            name = "Lobby";
        lobby.enabled = name == "Lobby";
        narrow = 0;
        if (thin) thin.enabled = false;
        // 01、02 已經沒有 BuildingInfection，改看登錄表
        var campus = MingChuan.CampusCore.CampusZoneRegistry.Instance;
        bool Clean(MingChuan.CampusCore.ZoneId id) => campus && campus.Get(id).state == MingChuan.CampusCore.ZoneState.Purified;
        initialCutoff = Clean(MingChuan.CampusCore.ZoneId.Info) || Clean(MingChuan.CampusCore.ZoneId.Design) || BuildingInfection.PurifiedCount > 0 ? 9000 : 1600;
        lobby.cutoffFrequency = initialCutoff;
        if (switching != null) StopCoroutine(switching);
        string file = Path.Combine(directory, name + ".ogg");
        bool exists = File.Exists(file) && (playTitle || !SelfScored(challenge));
        HasDiningTrack = zone == PalaceId.Dining && exists;
        switching = StartCoroutine(SwitchTrack(name, exists ? file : null));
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
        using var request = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, AudioType.OGGVORBIS);
        ((DownloadHandlerAudioClip)request.downloadHandler).streamAudio = true;
        yield return request.SendWebRequest();
        if (request.result != UnityWebRequest.Result.Success)
        {
            HasDiningTrack = false;
            Debug.LogWarning($"[PalaceMusic] {track} 無法載入：{request.error}");
            yield break;
        }
        var clip = DownloadHandlerAudioClip.GetContent(request);
        if (!clip || clip.loadState == AudioDataLoadState.Failed)
        {
            HasDiningTrack = false;
            if (clip) Destroy(clip);
            Debug.LogWarning($"[PalaceMusic] {track} 解碼失敗");
            yield break;
        }
        clip.name = track;
        source.ignoreListenerPause = track == "Title";
        source.clip = clip;
        // 新的混音器目前只有 01、02、03 使用，其他曲子維持原本的輸出
        source.outputAudioMixerGroup = track is "Rewrite" or "Roll" or "Slide" ? SoundBoard.Bus(SoundBus.Music) : null;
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
        using var request = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, AudioType.OGGVORBIS);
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

    IEnumerator Fade(float target)
    {
        float rate = Mathf.Abs(source.volume - target) / FadeSeconds;
        while (source.volume != target)
        {
            source.volume = Mathf.MoveTowards(source.volume, target, rate * Time.unscaledDeltaTime);
            yield return null;
        }
    }

    void OnDestroy()
    {
        PlayerContext.ZoneChanged -= Change;
        HasDiningTrack = false;
        if (source && source.clip) Destroy(source.clip);
        if (layer && layer.clip) Destroy(layer.clip);
    }
}
