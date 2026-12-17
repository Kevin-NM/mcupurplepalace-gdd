using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;

public class WeatherSnapshot
{
    public string stationName = "", weather = "", obsTime = "";
    public float temperature = float.NaN, humidity = float.NaN; // 缺值 = NaN
    public bool valid;
}
public class WeatherRuleHub : MonoBehaviour
{
    [Header("資料來源")]
    public bool useLocalFile = true;
    public string localFileName = "weather.json";      // StreamingAssets 下
    public string dataId = "O-A0003-001";              // 或 O-A0001-001
    public string stationName = "新屋";
    public string apiKeyFileName = "cwa_api_key.txt";  // StreamingAssets 下，單行金鑰，不進 Git
    public float onlineRefreshSeconds = 600f;
    public float localPollSeconds = 0.5f;
    [Header("門檻與倍率")]
    public float hotThreshold = 30f;
    public float fogHumidityThreshold = 90f;
    public float fogViewMul = 0.6f;
    public float hotSpeedMul = 1.25f;
    public float hotBoxSeconds = 4f;
    [Header("表現")]
    public ParticleSystem rainFx;
    public Light[] heatAlarmLights;
    public Color palaceFogColor = new Color(0.35f, 0.2f, 0.5f);
    public Color hotFogColor = new Color(0.5f, 0.12f, 0.18f);
    public Color outdoorFogColor = new Color(0.7f, 0.7f, 0.75f);
    public float palaceFogEndNormal = 40f;
    public float palaceFogEndFoggy = 14f;
    public float outdoorFogEndFoggy = 90f;
    public TMPro.TMP_Text[] weatherDisplays;

    public static WeatherRuleHub Instance { get; private set; }
    public WeatherSnapshot Latest { get; private set; } = new WeatherSnapshot();
    public string SourceStatus => source + (preview == 0 ? "" : "（F6 覆寫）");

    string source = "離線：標準規則";
    WeatherSnapshot observed = new WeatherSnapshot();
    int preview;
    float nextPoll;
    DateTime? lastWrite;
    UnityWebRequest pending;
    bool started, local;

    [Serializable] class Response { public Records records = null; }
    [Serializable] class Records { public StationData[] Station = null; }
    [Serializable] class StationData
    {
        public string StationName = "";
        public Observation ObsTime = null;
        public Elements WeatherElement = null;
    }
    [Serializable] class Observation { public string DateTime = ""; }
    [Serializable] class Elements
    {
        public string Weather = "";
        public float AirTemperature = -99f, RelativeHumidity = -99f;
    }

    void Awake()
    {
        if (Instance && Instance != this) { enabled = false; Destroy(this); return; }
        Instance = this;
    }

    void OnEnable()
    {
        PlayerContext.ZoneChanged += SetFog;
        if (started) { ApplySnapshot(observed); ReloadNow(); }
    }

    void OnDisable()
    {
        PlayerContext.ZoneChanged -= SetFog;
        CancelRequest();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        started = true;
        WeatherRules.Publish(PalaceRules.Standard);
        Refresh();
        ReloadNow();
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.f6Key.wasPressedThisFrame)
        {
            preview = (preview + 1) % 5;
            ApplySnapshot(observed);
        }
        if (local != useLocalFile || (keyboard != null && keyboard.f5Key.wasPressedThisFrame))
            ReloadNow();
        else if (Time.unscaledTime >= nextPoll && pending == null)
            Poll(false);
    }

    void CancelRequest()
    {
        if (pending == null) return;
        pending.Abort();
        StopAllCoroutines();
        pending.Dispose();
        pending = null;
    }

    public void ReloadNow()
    {
        CancelRequest();
        Poll(true);
    }

    static string Read(string path)
    {
        try { return File.ReadAllText(path, Encoding.UTF8); }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (ArgumentException) { return null; }
    }

    void Poll(bool force)
    {
        local = useLocalFile;
        nextPoll = Time.unscaledTime + Mathf.Max(0.1f, local ? localPollSeconds : onlineRefreshSeconds);
        if (!local)
        {
            string key = Read(Path.Combine(Application.streamingAssetsPath, apiKeyFileName))?.Trim();
            if (string.IsNullOrEmpty(key)) Fallback("缺少金鑰");
            else StartCoroutine(Fetch(key));
            return;
        }

        string path = Path.Combine(Application.streamingAssetsPath, localFileName);
        DateTime? stamp = null;
        try { stamp = File.GetLastWriteTimeUtc(path); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (ArgumentException) { }
        if (!force && stamp.HasValue && stamp == lastWrite) return;
        var snapshot = Parse(Read(path), null, out _);
        lastWrite = snapshot == null ? null : stamp;
        source = snapshot == null ? "本機檔讀取失敗" : "本機檔案";
        if (snapshot != null) ApplySnapshot(snapshot);
        else ShowWeather();
    }

    IEnumerator Fetch(string key)
    {
        string url = "https://opendata.cwa.gov.tw/api/v1/rest/datastore/" + UnityWebRequest.EscapeURL(dataId)
            + "?Authorization=" + UnityWebRequest.EscapeURL(key)
            + "&StationName=" + UnityWebRequest.EscapeURL(stationName) + "&format=JSON";
        pending = UnityWebRequest.Get(url);
        pending.timeout = 10;
        yield return pending.SendWebRequest();
        string json = pending.result == UnityWebRequest.Result.Success ? pending.downloadHandler.text : null;
        pending.Dispose();
        pending = null;
        var snapshot = Parse(json, stationName, out bool empty);
        if (snapshot == null) Fallback(empty ? "找不到測站" : "離線：標準規則");
        else
        {
            source = "線上 CWA";
            ApplySnapshot(snapshot);
        }
    }

    void Fallback(string reason)
    {
        source = reason;
        ApplySnapshot(new WeatherSnapshot());
    }

    static WeatherSnapshot Parse(string json, string preferred, out bool empty)
    {
        empty = false;
        if (string.IsNullOrWhiteSpace(json)) return null;
        StationData[] stations;
        try { stations = JsonUtility.FromJson<Response>(json)?.records?.Station; }
        catch (ArgumentException) { return null; }
        if (stations == null) return null;
        if (stations.Length == 0) { empty = true; return null; }
        var station = preferred == null ? stations[0]
            : Array.Find(stations, s => s?.StationName == preferred) ?? stations[0];
        var e = station?.WeatherElement;
        if (e == null) return null;
        float h = e.RelativeHumidity;
        if (h >= 0 && h <= 1) h *= 100;
        return new WeatherSnapshot {
            stationName = station.StationName ?? "", obsTime = station.ObsTime?.DateTime ?? "",
            weather = e.Weather == "-99" ? "" : e.Weather ?? "",
            temperature = e.AirTemperature <= -90 ? float.NaN : e.AirTemperature,
            humidity = h <= -90 ? float.NaN : h, valid = true
        };
    }

    public PalaceRules Evaluate(WeatherSnapshot s)
    {
        var rules = PalaceRules.Standard;
        if (s == null) return rules;
        var summary = new List<string>();
        rules.fog = s.weather?.Contains("霧") == true || s.humidity >= fogHumidityThreshold;
        rules.rain = s.weather?.Contains("雨") == true;
        rules.hot = s.temperature >= hotThreshold;
        if (rules.fog)
        {
            rules.guardViewMul = fogViewMul;
            summary.Add($"濃霧：守衛視線×{fogViewMul}");
        }
        if (rules.rain)
        {
            rules.noiseMul = 0;
            summary.Add("下雨：跑步無聲");
        }
        if (rules.hot)
        {
            rules.guardSpeedMul = hotSpeedMul;
            rules.boxMaxSeconds = hotBoxSeconds;
            summary.Add($"高溫：守衛加速、紙箱{hotBoxSeconds}秒過熱");
        }
        if (summary.Count > 0) rules.summary = string.Join("／", summary);
        return rules;
    }

    public void ApplySnapshot(WeatherSnapshot s)
    {
        observed = s ?? new WeatherSnapshot();
        Latest = preview == 0 ? observed : new WeatherSnapshot {
            valid = true, stationName = observed.stationName, obsTime = observed.obsTime,
            weather = new[] { "", "晴", "濃霧", "雨", "高溫" }[preview],
            temperature = preview == 4 ? hotThreshold + 3 : hotThreshold - 5,
            humidity = preview == 2 ? fogHumidityThreshold : fogHumidityThreshold - 20
        };
        WeatherRules.Publish(Evaluate(Latest));
        Refresh();
    }

    void Refresh()
    {
        SetFog(PlayerContext.Zone);
        if (rainFx)
        {
            if (WeatherRules.Current.rain) rainFx.Play();
            else rainFx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        if (heatAlarmLights != null)
            foreach (var light in heatAlarmLights)
                if (light) light.enabled = WeatherRules.Current.hot;
        ShowWeather();
    }

    void SetFog(PalaceId zone)
    {
        var rules = WeatherRules.Current;
        bool inside = zone != PalaceId.None;
        RenderSettings.fog = inside || rules.fog;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 1;
        RenderSettings.fogEndDistance = inside ? (rules.fog ? palaceFogEndFoggy : palaceFogEndNormal) : outdoorFogEndFoggy;
        RenderSettings.fogColor = inside ? (rules.hot ? hotFogColor : palaceFogColor) : outdoorFogColor;
    }

    void LateUpdate()
    {
        if (rainFx) rainFx.transform.position = PlayerContext.HeadPosition + Vector3.up * 8;
        if (!WeatherRules.Current.hot || heatAlarmLights == null) return;
        foreach (var light in heatAlarmLights)
            if (light) light.intensity = 0.5f + Mathf.PingPong(Time.time * 4, 2.5f);
    }

    static string Label(string value) => string.IsNullOrWhiteSpace(value) ? "--" : value;

    void ShowWeather()
    {
        if (weatherDisplays == null) return;
        var s = Latest;
        var culture = CultureInfo.InvariantCulture;
        string time = DateTimeOffset.TryParse(s.obsTime, culture, DateTimeStyles.None, out var t)
            ? t.ToString("HH:mm", culture) : "--";
        string temp = float.IsNaN(s.temperature) ? "--" : s.temperature.ToString("0.0", culture);
        string humidity = float.IsNaN(s.humidity) ? "--" : s.humidity.ToString("0", culture);
        string text = $"{Label(s.stationName)} {time}｜{temp}°C 濕度 {humidity}%｜{Label(s.weather)}\n"
            + $"{WeatherRules.Current.summary}｜來源：{SourceStatus}";
        foreach (var display in weatherDisplays)
            if (display) display.text = text;
    }
}
