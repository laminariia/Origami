using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ChapterBuild
{
    // A clean checkout can open on an untitled scene. Leave the artist's own scenes alone.
    [InitializeOnLoadMethod]
    static void StartChapterInEmptyEditor()
    {
        const string key="Origami.CheckedStartupScene";
        if (Application.isBatchMode || SessionState.GetBool(key,false)) return;
        SessionState.SetBool(key,true);
        EditorApplication.delayCall+=()=>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorSceneManager.playModeStartScene ||
                SceneManager.sceneCount!=1) return;
            var scene=SceneManager.GetActiveScene();
            if (scene.isLoaded && !scene.isDirty && string.IsNullOrEmpty(scene.path))
                EditorSceneManager.OpenScene("Assets/Scenes/PaperChapter.unity");
        };
    }

    public static void Probe()
    {
        var report=BuildPipeline.BuildPlayer(EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),
            "Builds/Probe/Origami.exe",BuildTarget.StandaloneWindows64,BuildOptions.Development);
        if (report.summary.result!=BuildResult.Succeeded) throw new InvalidOperationException(report.summary.result.ToString());
    }
}
