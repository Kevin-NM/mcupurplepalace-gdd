using System;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace MingChuan.CampusCore
{
/// 用系統的字型建立中文字型圖。電腦照指定的名稱找；手機沒有那些字型，改用系統內建的思源黑體（Noto Sans CJK），
/// 並挑繁體那一套字形。字型只在自己的裝置上讀，不隨遊戲散布。
public static class SystemFont
{
    public static TMP_FontAsset Create(string family,string style,int size)
    {
        if(!Application.isMobilePlatform) return TMP_FontAsset.CreateFontAsset(family,style,size);
        string path=Find(); if(path==null) { Debug.LogError("[Font] 這台裝置找不到中文字型"); return null; }
        int face=Face(path); var font=TMP_FontAsset.CreateFontAsset(path,face,size,9,GlyphRenderMode.SDFAA,1024,1024);
        if(!font) { Debug.LogError("[Font] 無法使用 "+path); return null; }
        // 思源黑體的行高比正黑體多出兩成，照原樣會把字往下推、讓框裝不下；改成正黑體的比例
        var f=font.faceInfo; f.ascentLine=f.pointSize*1.06f; f.descentLine=f.pointSize*-.27f; f.lineHeight=f.pointSize*1.33f; font.faceInfo=f;
        Debug.Log($"[Font] {path} #{face} {f.familyName}"); return font;
    }

    /// 給 OnGUI 用的字型名稱，照順序找。手機只留真的裝著的中文字型，不然會用到沒有中文的那一個。
    public static string[] Names
    {
        get
        {
            if(!Application.isMobilePlatform) return new[]{"Microsoft JhengHei","PingFang TC","Noto Sans CJK TC"};
            var all=Font.GetOSInstalledFontNames(); var good=Array.FindAll(all,n=>n.Contains("CJK") || n.Contains("Hant") || n.EndsWith(" TC"));
            Array.Sort(good,(a,b)=>Rank(a)-Rank(b)); return good.Length>0?good:new[]{"sans-serif"};
        }
    }
    static int Rank(string n) => (n.Contains("TC") || n.Contains("Hant")?0:4)+(n.Contains("Serif")?2:0)+(n.Contains("Mono")?1:0);

    /// 各廠牌的檔名不同：先找思源黑體，再找名稱看得出是中文的。
    static string Find()
    {
        var all=Font.GetPathsToOSFonts();
        foreach(var want in new[]{"NotoSansCJK-Regular","NotoSansTC","NotoSansCJKtc","NotoSansCJK","NotoSansHant","SourceHanSans","SECCJK","MiSansTC","DroidSansFallback","MiSans","NotoSansSC","NotoSerifCJK"})
            foreach(var p in all) if(p.IndexOf(want,StringComparison.OrdinalIgnoreCase)>=0 && FontEngine.LoadFontFace(p,60,0)==FontEngineError.Success) return p;
        return null;
    }
    /// 一個檔案裝了日、韓、簡、繁好幾套。
    static int Face(string path)
    {
        for(int i=0;i<12 && FontEngine.LoadFontFace(path,60,i)==FontEngineError.Success;i++) { string name=FontEngine.GetFaceInfo().familyName??""; if(name.EndsWith("TC") || name.Contains(" TC") || name.Contains("Hant")) return i; }
        return 0;
    }
}
}
