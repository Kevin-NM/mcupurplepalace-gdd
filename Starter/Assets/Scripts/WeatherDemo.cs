using MingChuan.CampusCore;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(WeatherRuleHub))]
public class WeatherDemo : MonoBehaviour
{
    public Material rainMaterial;
    public TMP_FontAsset boardFont;
    TMP_FontAsset systemFont;
    Material drops;

    void Start()
    {
        // 測試場景沒有登記校園時不必整座蓋出來
        if (FindFirstObjectByType<MingChuan.CampusCore.CampusZoneRegistry>())
            new GameObject("MCU Campus").AddComponent<MingChuan.CampusCore.CampusStage>();
    }

    void Awake()
    {
        var hub = GetComponent<WeatherRuleHub>();
        if (!GetComponent<DebugWeatherToggle>()) gameObject.AddComponent<DebugWeatherToggle>();
        if (!hub.rainFx) hub.rainFx = CreateRain();
        if (hub.weatherDisplays == null || hub.weatherDisplays.Length == 0)
            hub.weatherDisplays = new TMP_Text[] { CreateBoard() };
        if (hub.heatAlarmLights == null || hub.heatAlarmLights.Length == 0)
        {
            var alarm = new GameObject("HeatAlarm").AddComponent<Light>();
            alarm.transform.SetParent(transform, false);
            alarm.transform.position = new Vector3(6.6f, 3.4f, -4.6f);
            alarm.color = Color.red;
            alarm.range = 7;
            alarm.enabled = false;
            hub.heatAlarmLights = new[] { alarm };
        }
    }

    ParticleSystem CreateRain()
    {
        var rain = new GameObject("Rain").AddComponent<ParticleSystem>();
        rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        rain.transform.SetParent(transform, false);
        rain.transform.rotation = Quaternion.Euler(90, 0, 0);
        var main = rain.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startSpeed = 14;
        main.startLifetime = 0.8f;
        main.startSize = 0.018f;
        var shape = rain.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(14, 14, 0.1f);
        var emission = rain.emission;
        emission.rateOverTime = 1000;
        var renderer = rain.GetComponent<ParticleSystemRenderer>();
        if (rainMaterial)
        {
            drops = new Material(rainMaterial) { color = new Color(0.58f, 0.79f, 1f) };
            renderer.sharedMaterial = drops;
        }
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.015f;
        renderer.lengthScale = 3;
        return rain;
    }

    TMP_Text CreateBoard()
    {
        var panel = new GameObject("Gate_WeatherBoard", typeof(RectTransform));
        var rect = (RectTransform)panel.transform;
        rect.SetParent(transform, false);
        rect.position = new Vector3(9f, .92f, -4.26f);
        rect.localScale = Vector3.one * 0.0026f;
        rect.sizeDelta = new Vector2(1680, 180);
        panel.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        panel.AddComponent<Image>().color = new Color(0.08f, 0.04f, 0.16f, 1f);

        var label = new GameObject("Weather", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(rect, false);
        label.rectTransform.sizeDelta = new Vector2(1620, 150);
        if (!boardFont) systemFont = SystemFont.Create("Microsoft JhengHei", "Regular", 60);
        if (boardFont || systemFont) label.font = boardFont ? boardFont : systemFont;
        label.richText = false;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.enableAutoSizing = true;
        label.fontSizeMin = 18;
        label.fontSizeMax = 80;
        label.gameObject.AddComponent<CampusWeatherBoard>().label = label;
        return label;
    }

    void OnDestroy()
    {
        if (systemFont) Destroy(systemFont);
        if (drops) Destroy(drops);
    }
}
