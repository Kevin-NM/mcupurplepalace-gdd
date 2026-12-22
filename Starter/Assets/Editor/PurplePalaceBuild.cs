using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class PurplePalaceBuild
{
    /// 只有清單上的自製曲可以隨遊戲出去，而且一首都不能少。
    public static void CheckMusic(string folder)
    {
        var files = Directory.Exists(folder) ? Directory.GetFiles(folder).Where(f => !f.EndsWith(".meta")).Select(Path.GetFileName).ToArray() : new string[0];
        var wanted = PalaceMusic.Shipped.Select(n => n + ".ogg").ToArray();
        var extra = files.Except(wanted).ToArray();
        var lost = wanted.Except(files).ToArray();
        if (extra.Length > 0) throw new BuildFailedException("StreamingAssets/Music 有不在自製曲清單上的檔案，不能打包：" + string.Join("、", extra));
        if (lost.Length > 0) throw new BuildFailedException("StreamingAssets/Music 少了自製曲：" + string.Join("、", lost));
    }

    [MenuItem("Purple Palace/Build Windows Release")]
    public static void WindowsRelease()
    {
        if (File.Exists(Path.Combine(Application.streamingAssetsPath, "cwa_api_key.txt")))
            throw new BuildFailedException("請先將 cwa_api_key.txt 移出 StreamingAssets，以免打包金鑰。");

        CheckMusic(Path.Combine(Application.streamingAssetsPath, "Music"));
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0 || scenes[0] != "Assets/Scenes/Main.unity")
            throw new BuildFailedException("請將 Main.unity 設為第一個啟用的場景。");

        var output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Release"));
        Directory.CreateDirectory(output);
        var exe = Path.Combine(output, "PurplePalace.exe");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = exe,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded || !File.Exists(exe))
            throw new BuildFailedException($"Windows build {report.summary.result}, {report.summary.totalErrors} errors.");
        Debug.Log($"Purple Palace release ready at {exe}");
    }
}
