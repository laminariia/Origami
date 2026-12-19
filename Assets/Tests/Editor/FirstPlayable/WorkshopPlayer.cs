using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace Origami.Tests.FirstPlayable
{
    public static class WorkshopPlayer
    {
        public static void Build()
        {
            var directory = Environment.GetEnvironmentVariable("WORKSHOP_CHECK") ?? "Builds";
            var target = Path.GetFullPath(Path.Combine(directory, "Play", "Origami.exe"));
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { FirstPlayableScene.ScenePath, "Assets/Scenes/Main.unity" },
                locationPathName = target, target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.StrictMode
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException(report.summary.result.ToString());
        }
    }
}
