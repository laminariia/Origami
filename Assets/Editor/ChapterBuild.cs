using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class ChapterBuild
{
    public static void Probe()
    {
        var report=BuildPipeline.BuildPlayer(EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),
            "Builds/Probe/Origami.exe",BuildTarget.StandaloneWindows64,BuildOptions.Development);
        if (report.summary.result!=BuildResult.Succeeded) throw new InvalidOperationException(report.summary.result.ToString());
    }
}
