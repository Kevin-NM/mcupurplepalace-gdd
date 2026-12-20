using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class PurplePalaceBuild
{
    [MenuItem("Purple Palace/Build Windows Release")]
    public static void WindowsRelease()
    {
        if (File.Exists(Path.Combine(Application.streamingAssetsPath, "cwa_api_key.txt")))
            throw new BuildFailedException("請先將 cwa_api_key.txt 移出 StreamingAssets，以免打包金鑰。");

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
