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
        var view = Camera.main.GetComponent<Origami.Runtime.Astra.SeatedView>();
        Assert.IsNotNull(view);
        Assert.IsNull(Object.FindFirstObjectByType<Canvas>());
        Assert.IsTrue(Application.CanStreamedLevelBeLoaded("Assets/Scenes/Main.unity"));
        Assert.IsTrue(Application.CanStreamedLevelBeLoaded("Assets/Scenes/FirstPlayable/FrogWorkshop.unity"));
        var seat = view.transform.position;
        var centre = Vector2.one * .5f;
        view.Aim(centre, 5);
        var neutral = view.transform.rotation;
        foreach (var direction in new[] { Vector2.left, Vector2.right, Vector2.up, Vector2.down })
        {
            view.Aim(centre + direction * .5f, 5);
            float limit = direction.x == 0 ? view.pitch : view.yaw;
            Assert.That(Quaternion.Angle(neutral, view.transform.rotation), Is.EqualTo(limit).Within(.02f));
            Assert.AreEqual(seat, view.transform.position);
            view.Aim(centre, 5);
            Assert.That(Quaternion.Angle(neutral, view.transform.rotation), Is.LessThan(.05f));
        }
    }
}
#endif
