using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MingChuan.CampusCore
{
    /// 校園的天光。隨天氣與淨化數改變，進關卡或宮殿時把鏡頭、天空、環境色與陰影距離交還。
    /// 太陽角度不能動，04–17 關的朝向都照它算。
    internal sealed class CampusDaylight : MonoBehaviour
    {
        Camera view;
        Light sun;
        Material sky,originalSky;
        CameraClearFlags clear;
        AmbientMode ambient;
        Color skyLight,horizon,bounce,sunlight;
        Quaternion rotation;
        float intensity,strength,reach,far;
        bool ready,on;
        readonly Volume[] grades=new Volume[2];
        CampusStage stage;

        void Start()
        {
            stage=GetComponent<CampusStage>();
            view=Camera.main;
            sun=GameObject.Find("Directional Light")?.GetComponent<Light>();
            if(!view || !sun) return;
            sky=new Material(Resources.Load<Shader>("LibraryCampusSky"));
            originalSky=RenderSettings.skybox;
            clear=view.clearFlags; far=view.farClipPlane;
            ambient=RenderSettings.ambientMode;
            skyLight=RenderSettings.ambientSkyColor; horizon=RenderSettings.ambientEquatorColor; bounce=RenderSettings.ambientGroundColor;
            rotation=sun.transform.rotation; intensity=sun.intensity; strength=sun.shadowStrength; sunlight=sun.color;
            reach=UniversalRenderPipeline.asset?UniversalRenderPipeline.asset.shadowDistance:50;
            for(int i=0;i<2;i++)
            {
                grades[i]=new GameObject("Campus grade "+i).AddComponent<Volume>();
                grades[i].transform.SetParent(transform,false);
                grades[i].priority=20+i;
                grades[i].sharedProfile=Resources.Load<VolumeProfile>("CampusGrade"+i);
                grades[i].weight=0;
            }
            ready=true;
        }

        void Shine()
        {
            on=true;
            sun.transform.rotation=Quaternion.Euler(37,-38,0);
            view.clearFlags=CameraClearFlags.Skybox;
            view.farClipPlane=620;
            RenderSettings.skybox=sky;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.64f,.76f,.9f);
            RenderSettings.ambientEquatorColor=new Color(.6f,.61f,.65f);
            RenderSettings.ambientGroundColor=new Color(.4f,.34f,.32f);
            if(UniversalRenderPipeline.asset) UniversalRenderPipeline.asset.shadowDistance=100;
            sky.SetVector("_SunDirection",-sun.transform.forward);
        }

        void LateUpdate()
        {
            if(!ready) return;
            if(!stage.Awake_) { if(on) { if(PlayerContext.Zone==PalaceId.None) Lend(); else Restore(); } return; }
            if(!on) Shine();
            var rules=WeatherRules.Current;
            float wet=rules.rain?1:rules.fog?.75f:0,life=Mathf.SmoothStep(0,1,stage.fog.Life),party=stage.fog.party;
            sun.intensity=Mathf.Lerp(rules.hot?1.8f:1.6f,.8f,wet);
            sun.shadowStrength=Mathf.Lerp(.8f,.35f,wet);
            sun.color=Color.Lerp(new Color(1,.93f,.82f),new Color(.85f,.92f,1),wet);
            sky.SetFloat("_Overcast",wet);
            // 紫霧重的時候是悶悶的藕紫色黃昏，愈乾淨愈接近晴朗早晨
            var top=Color.Lerp(Color.Lerp(new Color(.46f,.44f,.66f),new Color(.50f,.62f,.86f),life),new Color(.50f,.56f,.68f),wet*.8f);
            var low=Color.Lerp(Color.Lerp(new Color(.28f,.22f,.32f),new Color(.38f,.36f,.36f),life),new Color(.30f,.30f,.34f),wet*.7f);
            var haze=Color.Lerp(Color.Lerp(new Color(.74f,.58f,.68f),new Color(.70f,.86f,.96f),life),new Color(.60f,.65f,.72f),wet);
            var light=Color.Lerp(Color.Lerp(new Color(1.42f,1.02f,.76f),new Color(1.42f,1.26f,.98f),life),new Color(.50f,.54f,.60f),wet*.9f);
            if(rules.hot) light*=1.08f;
            light=Color.Lerp(light,light*new Color(1.06f,1,.92f),party);
            PaintedStage.Air(top,low,haze,rules.fog?.016f:Mathf.Lerp(.0034f,.0021f,life)+(rules.rain?.0035f:0),light,Mathf.Lerp(.74f,.42f,wet));
            grades[0].weight=1; grades[1].weight=life;
        }

        /// 04–17 關沿用校園太陽的方向，只交還陰影距離和調色。
        void Lend()
        {
            on=false;
            if(UniversalRenderPipeline.asset) UniversalRenderPipeline.asset.shadowDistance=reach;
            foreach(var g in grades) if(g) g.weight=0;
        }

        void Restore()
        {
            on=false;
            if(view) { view.clearFlags=clear; view.farClipPlane=far; }
            RenderSettings.skybox=originalSky;
            RenderSettings.ambientSkyColor=skyLight;
            RenderSettings.ambientEquatorColor=horizon;
            RenderSettings.ambientGroundColor=bounce;
            RenderSettings.ambientMode=ambient;
            if(UniversalRenderPipeline.asset) UniversalRenderPipeline.asset.shadowDistance=reach;
            foreach(var g in grades) if(g) g.weight=0;
            if(!sun) return;
            sun.transform.rotation=rotation; sun.color=sunlight; sun.intensity=intensity; sun.shadowStrength=strength;
        }

        void OnDisable() { if(ready) Restore(); }
        void OnDestroy() { if(sky) Destroy(sky); }
    }
}
