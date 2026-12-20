using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class SunroomBuild
{
    [MenuItem("Origami/Build/Astra First Person (Windows)")]
    public static void Windows()
    {
        string folder = "Builds/AstraFirstPerson-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
        if (Directory.Exists(folder)) throw new IOException("Build folder already exists: " + folder);
        var report = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/AstraFirstPerson.unity" },
            folder + "/Origami.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException(report.summary.result.ToString());
        Debug.Log("Astra First Person " + report.summary.outputPath);
    }
}
