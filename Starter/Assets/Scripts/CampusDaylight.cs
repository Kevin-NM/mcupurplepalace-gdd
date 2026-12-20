using UnityEngine;
using UnityEngine.Rendering;

// 室外限定，切換到宮殿時交還原本的日光與環境色。霧由 WeatherRuleHub 管理。
public sealed class CampusDaylight : MonoBehaviour
{
    Camera view;
    Light sun;
    Material sky, originalSky;
    CameraClearFlags clear;
    AmbientMode ambient;
    Color skyLight, horizon, bounce, sunlight;
    Quaternion rotation;
    float intensity, strength;
    bool ready;

    void Start()
    {
        view=Camera.main;
        sun=GameObject.Find("Directional Light")?.GetComponent<Light>();
        var shader=Resources.Load<Shader>("GuishanSky");
        if (!view || !sun || !shader) return;
        sky=new Material(shader);
        originalSky=RenderSettings.skybox;
        clear=view.clearFlags;
        ambient=RenderSettings.ambientMode;
        skyLight=RenderSettings.ambientSkyColor;
        horizon=RenderSettings.ambientEquatorColor;
        bounce=RenderSettings.ambientGroundColor;
        rotation=sun.transform.rotation;
        intensity=sun.intensity;
        strength=sun.shadowStrength;
        sunlight=sun.color;
        ready=true;
        Refresh(WeatherRules.Current);
    }

    void OnEnable()
    {
        WeatherRules.Changed+=Refresh;
        PlayerContext.ZoneChanged+=Zone;
        if(ready) Refresh(WeatherRules.Current);
    }

    void Zone(PalaceId id) => Refresh(WeatherRules.Current);

    void Refresh(PalaceRules rules)
    {
        if(!ready) return;
        if(PlayerContext.Zone!=PalaceId.None) { Restore(); return; }
        float wet=rules.rain ? 1f : rules.fog ? .78f : 0;
        sun.transform.rotation=Quaternion.Euler(37,-38,0);
        sun.intensity=Mathf.Lerp(rules.hot?1.85f:1.65f,.78f,wet);
        sun.color=Color.Lerp(new Color(1,.91f,.76f),new Color(.83f,.92f,1),wet);
        sun.shadowStrength=Mathf.Lerp(.72f,.29f,wet);
        sky.SetFloat("_Overcast",wet);
        sky.SetVector("_SunDirection",-sun.transform.forward);
        view.clearFlags=CameraClearFlags.Skybox;
        RenderSettings.skybox=sky;
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.64f,.76f,.9f);
        RenderSettings.ambientEquatorColor=Color.Lerp(new Color(.6f,.61f,.65f),new Color(.53f,.61f,.7f),wet);
        RenderSettings.ambientGroundColor=new Color(.4f,.34f,.32f);
    }

    void Restore()
    {
        if(!ready) return;
        if(view) view.clearFlags=clear;
        RenderSettings.skybox=originalSky;
        RenderSettings.ambientSkyColor=skyLight;
        RenderSettings.ambientEquatorColor=horizon;
        RenderSettings.ambientGroundColor=bounce;
        RenderSettings.ambientMode=ambient;
        if(!sun) return;
        sun.transform.rotation=rotation;
        sun.color=sunlight;
        sun.intensity=intensity;
        sun.shadowStrength=strength;
    }

    void OnDisable()
    {
        WeatherRules.Changed-=Refresh;
        PlayerContext.ZoneChanged-=Zone;
        Restore();
    }

    void OnDestroy(){ if(sky) Destroy(sky); }
}
