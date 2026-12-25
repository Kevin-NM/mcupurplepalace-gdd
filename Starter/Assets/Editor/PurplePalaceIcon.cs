using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
#if UNITY_ANDROID
using UnityEditor.Android;
#endif

/// 遊戲圖示。Assets/Icon 放三張圖：Icon 是電腦版和舊手機用的完整圖，IconBack、IconFront 是新手機的背景與前景，由手機自己裁成圓形或圓角。
/// 建置前會自動套用，不用手動到 Player Settings 設定。
public static class PurplePalaceIcon
{
    const string Folder="Assets/Icon/";

    static Texture2D Load(string name)
    {
        var path=Folder+name+".png";
        if(AssetImporter.GetAtPath(path) is not TextureImporter importer) throw new BuildFailedException("找不到圖示："+path);
        if(importer.textureCompression!=TextureImporterCompression.Uncompressed || importer.mipmapEnabled || importer.npotScale!=TextureImporterNPOTScale.None || !importer.alphaIsTransparency)
        {
            importer.textureCompression=TextureImporterCompression.Uncompressed; importer.mipmapEnabled=false; importer.npotScale=TextureImporterNPOTScale.None; importer.alphaIsTransparency=true; importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    [MenuItem("Purple Palace/Apply Game Icon")]
    public static void Apply()
    {
        Texture2D icon=Load("Icon"), back=Load("IconBack"), front=Load("IconFront");
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{icon},IconKind.Any);
#if UNITY_ANDROID
        foreach(var kind in new[]{AndroidPlatformIconKind.Adaptive,AndroidPlatformIconKind.Round,AndroidPlatformIconKind.Legacy})
        {
            var slots=PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android,kind);
            foreach(var slot in slots) { if(kind==AndroidPlatformIconKind.Adaptive) slot.SetTextures(back,front); else slot.SetTexture(icon); }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android,kind,slots);
        }
#endif
    }
}
