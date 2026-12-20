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
        if (GameObject.Find("Outdoor"))
            gameObject.AddComponent<CampusArchitecture>().Build(this, boardFont ? boardFont : systemFont);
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
            alarm.transform.position = new Vector3(-2, 1, 1);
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
        rect.position = new Vector3(3.73f, .43f, -1.08f);
        rect.localScale = Vector3.one * 0.00134f;
        rect.sizeDelta = new Vector2(1680, 180);
        panel.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        panel.AddComponent<Image>().color = new Color(0.08f, 0.04f, 0.16f, 1f);

        var label = new GameObject("Weather", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(rect, false);
        label.rectTransform.sizeDelta = new Vector2(1620, 150);
        if (!boardFont) systemFont = TMP_FontAsset.CreateFontAsset("Microsoft JhengHei", "Regular", 60);
        if (boardFont || systemFont) label.font = boardFont ? boardFont : systemFont;
        label.richText = false;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.enableAutoSizing = true;
        label.fontSizeMin = 18;
        label.fontSizeMax = 80;
        var sign = Instantiate(panel, transform);
        sign.AddComponent<Billboard>();
        sign.name = "桃園校區導覽";
        sign.transform.position = new Vector3(1.85f, 1.1f, .35f);
        sign.transform.localScale = Vector3.one * .00087f;
        sign.GetComponentInChildren<TMP_Text>().fontSizeMax = 122;
        sign.GetComponentInChildren<TMP_Text>().text = "S 資訊 · U 二餐 ↑";
        sign.AddComponent<BoxCollider>().size = new Vector3(1680, 220, 60);
        var hint = sign.AddComponent<CampusBubbleInteractable>();
        hint.height = .42f;
        hint.message = "正門沿右路先到資訊大樓，再到二餐。繞過圖書館，往側門方向就是設計大樓。";
        var poster = Instantiate(sign, transform);
        poster.name = "Campus Poster";
        poster.transform.position = new Vector3(-3.87f, 1.51f, 5.84f);
        poster.transform.localScale = Vector3.one * .0012f;
        poster.GetComponent<Image>().color = new Color(.08f,.37f,.36f);
        poster.GetComponentInChildren<TMP_Text>().text = "攝影社招新｜尋找校園的顏色";
        poster.GetComponent<CampusBubbleInteractable>().message = "徵求一張沒有紫霧的畢業照。";
        CreateDog();
        label.gameObject.AddComponent<CampusWeatherBoard>().label = label;
        return label;
    }

    void CreateDog()
    {
        var dog = new GameObject("Campus Dog");
        dog.transform.SetParent(transform, false);
        dog.transform.position = new Vector3(1.4f, 0, -1.65f);
        var hit = dog.AddComponent<BoxCollider>();
        hit.center = Vector3.up * .38f;
        hit.size = new Vector3(.62f,.76f,1);
        var hint = dog.AddComponent<CampusBubbleInteractable>();
        hint.height = 1;
        hint.message = "汪！你也在等下課鐘嗎？";
        Color fur = new Color(.9f,.57f,.24f);
        Part(new Vector3(0,.29f,.1f), new Vector3(.43f,.4f,.64f), fur);
        Part(new Vector3(0,.53f,-.19f), Vector3.one*.49f, fur);
        Part(new Vector3(0,.47f,-.4f), new Vector3(.27f,.18f,.16f), Color.white);
        Part(new Vector3(0,.5f,-.48f), Vector3.one*.08f, Color.black);
        Part(new Vector3(0,.49f,.37f), new Vector3(.12f,.34f,.13f), Color.white);
        for (int i = -1; i <= 1; i += 2)
        {
            Part(new Vector3(i*.1f,.59f,-.403f), Vector3.one*.055f, Color.black);
            Part(new Vector3(i*.22f,.59f,-.18f), new Vector3(.12f,.3f,.18f), fur*.55f);
            for (int j = -1; j <= 1; j += 2)
                Part(new Vector3(i*.13f,.13f,.1f+j*.17f), new Vector3(.14f,.26f,.14f), fur);
        }

        void Part(Vector3 position, Vector3 size, Color color)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            part.transform.SetParent(dog.transform, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            part.GetComponent<Collider>().enabled = false;
            Tint(part.GetComponent<Renderer>(), color);
        }
    }

    // Runtime primitives otherwise use the built-in pipeline's default material.
    internal void Tint(Renderer target, Color color)
    {
        if (rainMaterial) target.sharedMaterial = rainMaterial;
        var properties = new MaterialPropertyBlock();
        properties.SetColor("_BaseColor", color);
        target.SetPropertyBlock(properties);
    }

    void OnDestroy()
    {
        if (systemFont) Destroy(systemFont);
        if (drops) Destroy(drops);
    }
}
