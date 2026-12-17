using System.Collections;
using NUnit.Framework;
using Origami.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class WorkshopPlayTests
{
    [UnityTest]
    public IEnumerator FoldCommandMovesTheScenePrefabInBothDirections()
    {
        yield return SceneManager.LoadSceneAsync("Workshop");
        var controller = Object.FindFirstObjectByType<FoldController>();
        Assert.That(controller, Is.Not.Null);
        foreach (float expected in new[] { 179f, 0f })
        {
            controller.Toggle();
            yield return null;
            Assert.That(Quaternion.Angle(Quaternion.identity, controller.Hinge.localRotation),
                Is.EqualTo(expected).Within(0.1f));
        }
    }
}
