#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Origami.Runtime.FirstPlayable;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class LeaveWorkshopTests
{
    [UnityTest]
    public IEnumerator LeaveButtonOpensMain()
    {
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/FirstPlayable/FrogWorkshop.unity",
            new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        var app = Object.FindFirstObjectByType<FrogWorkshop>();
        Assert.IsNotNull(app);
        var safe = Screen.safeArea;
        float scale = Mathf.Min(safe.width / 1050, safe.height / 710);
        var point = new Vector2(safe.xMax - 121 * scale, safe.yMax - 39 * scale);
        app.HandlePointerFrame(point, true, true);
        app.HandlePointerFrame(point, false, false);
        float timeout = Time.realtimeSinceStartup + 10;
        while (app && Time.realtimeSinceStartup < timeout) yield return null;
        yield return null;
        Assert.AreEqual("Assets/Scenes/Main.unity", SceneManager.GetActiveScene().path);
        Assert.IsNotNull(Camera.main);
    }
}
#endif
