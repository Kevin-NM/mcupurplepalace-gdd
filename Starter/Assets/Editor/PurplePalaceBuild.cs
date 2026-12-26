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
        PurplePalaceIcon.Apply();
        PlayerSettings.productName = "MCUPurplePalace";     // 電腦版的存檔位置跟著這個名字走；建手機版時會換成中文，這裡要換回來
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

    /// Android 版，十七關全部開放。用 Unity 的除錯簽章，可以直接安裝，不能上架。成品預設在 local_test/PurplePalace-trial.apk。
    /// 命令列可以加 -apk 路徑；加 -qa 會打開每幀時間的量測，加 -profile 是開發版。
    [MenuItem("Purple Palace/Build Android")]
    public static void AndroidTrial()
    {
        if (File.Exists(Path.Combine(Application.streamingAssetsPath, "cwa_api_key.txt")))
            throw new BuildFailedException("請先將 cwa_api_key.txt 移出 StreamingAssets，以免打包金鑰。");
        CheckMusic(Path.Combine(Application.streamingAssetsPath, "Music"));
        PurplePalaceIcon.Apply();

        var android = NamedBuildTarget.Android;
        PlayerSettings.productName = "紫霧宮殿";     // 手機桌面上的名字。手機的存檔跟著套件名走，改這裡不影響；電腦版的存檔位置用的是原本的名字，不能改
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.useCustomKeystore = false;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;     // 35 起系統會改掉返回鍵與全螢幕的行為，上架前再處理
        EditorUserBuildSettings.buildAppBundle = false;

        var args = Environment.GetCommandLineArgs();
        PlayerSettings.enableFrameTimingStats = Array.IndexOf(args, "-qa") >= 0;
        int at = Array.IndexOf(args, "-apk");
        var apk = Path.GetFullPath(at >= 0 && at + 1 < args.Length ? args[at + 1] : Path.Combine(Application.dataPath, "..", "..", "local_test", "PurplePalace-trial.apk"));
        Directory.CreateDirectory(Path.GetDirectoryName(apk));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = apk,
            target = BuildTarget.Android,
            extraScriptingDefines = new[] { "PALACE_TRIAL" },
            options = Array.IndexOf(args, "-profile") >= 0 ? BuildOptions.Development : BuildOptions.CompressWithLz4HC
        });
        if (report.summary.result != BuildResult.Succeeded || !File.Exists(apk))
            throw new BuildFailedException($"Android build {report.summary.result}, {report.summary.totalErrors} errors.");
        Debug.Log($"ANDROID BUILD ok {new FileInfo(apk).Length / 1048576f:F1} MB, {report.summary.totalTime.TotalSeconds:F0} s, {apk}");
    }
}
