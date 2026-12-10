using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildLatest
{
    // Runs asynchronously so the executeMethod 300s watchdog does not kill long builds.
    public static void Run()
    {
        EditorApplication.update += BuildOnce;
    }

    static void BuildOnce()
    {
        EditorApplication.update -= BuildOnce;
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var folder = Path.GetFullPath("Builds/Latest-Windows64");
        Directory.CreateDirectory(folder);
        Debug.Log("BUILD_SCENES: " + string.Join(" | ", scenes));
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(folder, "DarkBrine_Rot.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        var summary = report.summary;
        Debug.Log($"BUILD_RESULT: {summary.result} errors={summary.totalErrors} warnings={summary.totalWarnings} time={summary.totalTime} size={summary.totalSize}");
        EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
