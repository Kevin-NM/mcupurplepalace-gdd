using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MingChuan.CampusCore
{
/// 畫質。低、中、高三檔加自訂，第一次開遊戲時實際畫幾張量時間來選。
/// 每一關自己開鏡頭、自己決定反鋸齒與陰影，所以在每次要畫之前才把設定套到鏡頭上，關卡不必知道這裡。
public static class Fidelity
{
    public enum Preset { Low, Middle, High, Custom }
    public enum Item { Scale, Shadow, Edges, Glow, Particles, Texture, Frames, Sync }
    /// 測試器會換成自己的名稱，不動到玩家的設定。
    public static string Slot="Picture.";
    public static Preset Current { get; private set; }=Preset.High;
    public static bool Detected { get; private set; }
    public static float Measured { get; private set; }

    static readonly string[] names={"解析度比例","陰影","邊緣平滑","光暈","粒子數量","貼圖","幀數上限","垂直同步"};
    static readonly string[][] words={ new[]{"50%","67%","75%","85%","100%"}, new[]{"關","低","中","高"}, new[]{"關","快速","細緻"}, new[]{"關","開"}, new[]{"少","中","多"}, new[]{"省記憶體","完整"}, new[]{"30","60","120","不限"}, new[]{"關","開"} };
    static readonly int[][] presets={ new[]{1,1,1,0,0,0,1,1}, new[]{3,2,2,1,1,1,1,1}, new[]{4,3,2,1,2,1,3,1} };
    static readonly float[] scales={.5f,.67f,.75f,.85f,1};
    static readonly int[] value=(int[])presets[2].Clone();
    public static int Count => names.Length;
    public static string Name(Item i) => names[(int)i];
    public static string Word(Item i) => words[(int)i][value[(int)i]];
    public static int Value(Item i) => value[(int)i];
    public static int Steps(Item i) => words[(int)i].Length;
    public static string Title(Preset p) => p switch{Preset.Low=>"低",Preset.Middle=>"中",Preset.High=>"高",_=>"自訂"};

    // ---------------------------------------------------------------- 存與讀
    public static bool Chosen => PlayerPrefs.HasKey(Slot+"Preset");
    public static void Load()
    {
        if(!Chosen) { if(Thumbs.On) Apply(); return; }      // 手機沒設定就是每秒 30 幀，偵測之前先給正常的上限
        var p=(Preset)Mathf.Clamp(PlayerPrefs.GetInt(Slot+"Preset"),0,3); Detected=PlayerPrefs.GetInt(Slot+"Auto",0)!=0;
        if(p!=Preset.Custom) Use(p,Detected); else { for(int i=0;i<value.Length;i++) value[i]=Mathf.Clamp(PlayerPrefs.GetInt(Slot+(Item)i,presets[1][i]),0,words[i].Length-1); Current=p; Apply(); }
    }
    public static void Save()
    {
        PlayerPrefs.SetInt(Slot+"Preset",(int)Current); PlayerPrefs.SetInt(Slot+"Auto",Detected?1:0); for(int i=0;i<value.Length;i++) PlayerPrefs.SetInt(Slot+(Item)i,value[i]); PlayerPrefs.Save();
    }
    public static void Forget() { PlayerPrefs.DeleteKey(Slot+"Preset"); PlayerPrefs.DeleteKey(Slot+"Auto"); for(int i=0;i<value.Length;i++) PlayerPrefs.DeleteKey(Slot+(Item)i); Detected=false; }
    public static void Use(Preset p,bool detected=false) { if(p!=Preset.Custom) Array.Copy(presets[(int)p],value,value.Length); Current=p; Detected=detected; Apply(); }
    public static void Set(Item i,int to) { value[(int)i]=(to%Steps(i)+Steps(i))%Steps(i); Current=Preset.Custom; Detected=false; for(int p=0;p<3;p++) { bool same=true; for(int k=0;k<value.Length;k++) same&=presets[p][k]==value[k]; if(same) Current=(Preset)p; } Apply(); }

    // ---------------------------------------------------------------- 套用
    static float asked=50; static Volume calm; static bool hooked;
    static readonly Dictionary<UniversalAdditionalCameraData,(AntialiasingMode edges,bool shadows)> made=new();
    /// 關卡或校園想要的陰影距離，實際用多少看畫質。
    public static float Reach { get => asked; set { asked=value; if(UniversalRenderPipeline.asset) UniversalRenderPipeline.asset.shadowDistance=asked*Far; } }
    static float Far => Value(Item.Shadow) switch{0 or 1=>.5f,2=>.75f,_=>1};
    /// 一次噴出來的粒子數。
    public static int Some(int count) => count<=1?count:Mathf.Max(1,Mathf.RoundToInt(count*(Value(Item.Particles) switch{0=>.4f,1=>.7f,_=>1})));

    /// 檯燈、手電筒這類燈會不會投影子。手機的設定不會，陰影關掉時也不會；要靠影子判斷的關卡得自己畫。
    public static bool LampShadows => Value(Item.Shadow)>0 && UniversalRenderPipeline.asset && UniversalRenderPipeline.asset.supportsAdditionalLightShadows;

    public static void Apply()
    {
        var pipe=UniversalRenderPipeline.asset; if(!pipe) return; int shadow=Value(Item.Shadow);
        pipe.renderScale=scales[Value(Item.Scale)]; pipe.mainLightShadowmapResolution=shadow>=2?2048:1024; pipe.shadowCascadeCount=shadow>=3?4:2; Reach=asked;
        QualitySettings.globalTextureMipmapLimit=Value(Item.Texture)==0?1:0;
        if(!Application.isBatchMode) { QualitySettings.vSyncCount=Value(Item.Sync); Application.targetFrameRate=Value(Item.Frames) switch{0=>30,1=>60,2=>120,_=>Thumbs.On?Mathf.Max(60,Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value)):-1}; }      // 手機的 -1 是每秒 30 幀，要填螢幕自己的更新率
        if(!hooked) { hooked=true; RenderPipelineManager.beginCameraRendering+=Before; }
        if(!calm)
        {
            var g=new GameObject("Picture options"); UnityEngine.Object.DontDestroyOnLoad(g); calm=g.AddComponent<Volume>(); calm.isGlobal=true; calm.priority=1000; var q=ScriptableObject.CreateInstance<VolumeProfile>(); var bloom=q.Add<Bloom>(); bloom.intensity.Override(0); calm.profile=q;
        }
        calm.weight=Value(Item.Glow)==0?1:0;
    }
    /// 這些關先算一次深度再上色，被擋住的東西就不必白算；畫面逐像素相同（local_test 的 same-0-17 比過）。
    /// 其他關有天空、描邊或水面沒有深度那一步，不能用。
    /// 只切換同一個繪圖器的開關：另外掛第二個繪圖器會讓程式在結束時當掉。
    static readonly HashSet<ZoneId> front=new(){ ZoneId.Design,ZoneId.Dining,ZoneId.Soccer,ZoneId.Gym,ZoneId.Library,ZoneId.Tourism,ZoneId.Technology,ZoneId.Teaching,ZoneId.Dorm,ZoneId.Housing };
    static readonly HashSet<Camera> early=new();
    internal static bool IsEarly(Camera cam) => early.Contains(cam);
    internal static void Early(Camera cam,bool on) { if(on) early.Add(cam); else early.Remove(cam); }
    public static void Prepare(ZoneId id,GameObject session)
    {
        early.Clear(); if(!front.Contains(id) || !session) return; foreach(var c in session.GetComponentsInChildren<Camera>(true)) if(!c.targetTexture) early.Add(c);
    }

    static void Before(ScriptableRenderContext c,Camera cam)
    {
        if(cam.cameraType!=CameraType.Game || !cam.TryGetComponent<UniversalAdditionalCameraData>(out var d)) return;
        if(d.scriptableRenderer is UniversalRenderer u) u.depthPrimingMode=early.Contains(cam)?DepthPrimingMode.Forced:DepthPrimingMode.Disabled;
        if(!made.TryGetValue(d,out var was)) { if(made.Count>40) made.Clear(); made[d]=was=(d.antialiasing,d.renderShadows); }
        if(was.edges!=AntialiasingMode.None) d.antialiasing=Value(Item.Edges) switch{0=>AntialiasingMode.None,1=>AntialiasingMode.FastApproximateAntialiasing,_=>was.edges};
        d.renderShadows=was.shadows && Value(Item.Shadow)>0;
    }

    // ---------------------------------------------------------------- 自動偵測
    /// 用高畫質實際畫幾張現在的校園，量一張要幾毫秒，再選一檔。整個過程不到兩秒。
    public static Preset Detect(Camera cam)
    {
        Use(Preset.High,true); var rt=RenderTexture.GetTemporary(Mathf.Max(640,Screen.width),Mathf.Max(360,Screen.height),24,RenderTextureFormat.ARGB32); var px=new Texture2D(1,1); var old=cam.targetTexture; var on=RenderTexture.active; cam.targetTexture=rt; var w=System.Diagnostics.Stopwatch.StartNew(); var took=new List<float>();
        for(int i=0;i<28;i++) { double from=w.Elapsed.TotalMilliseconds; cam.Render(); RenderTexture.active=rt; px.ReadPixels(new Rect(0,0,1,1),0,0); if(i>=4) took.Add((float)(w.Elapsed.TotalMilliseconds-from)); if(w.ElapsedMilliseconds>1200 && took.Count>=5) break; }
        took.Sort(); Measured=took[took.Count/4];      // 別的程式搶走時間的那幾張不算
        cam.targetTexture=old; RenderTexture.active=on; RenderTexture.ReleaseTemporary(rt); UnityEngine.Object.Destroy(px);
        var pick=Pick(Measured); Use(pick,true); Debug.Log($"[Picture] {SystemInfo.graphicsDeviceName} {Screen.width}x{Screen.height} {Measured:F1} ms -> {pick}"); return pick;
    }
    /// 校園算是最重的場景之一。高畫質 12 毫秒以內留得住每秒 60 幀，19 毫秒以內降到中就夠，再慢就用低。
    public static Preset Pick(float ms) => ms<=12?Preset.High:ms<=19?Preset.Middle:Preset.Low;
}
}
