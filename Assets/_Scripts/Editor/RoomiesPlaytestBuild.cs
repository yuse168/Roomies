#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RoomiesPlaytestBuild
{
    [MenuItem("Roomies/Build/Windows Playtest")]
    public static void Build()
    {
        const string output = "D:/Bonchan/Roomies_builds/playtest_20261209/Game_fixed/Roomies.exe";
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output));
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log($"[PlaytestBuild] {report.summary.result}, errors={report.summary.totalErrors}, warnings={report.summary.totalWarnings}, bytes={report.summary.totalSize}");
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Windows build failed: " + report.summary.result);
    }
}
#endif
