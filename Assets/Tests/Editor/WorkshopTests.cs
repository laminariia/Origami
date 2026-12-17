using NUnit.Framework;
using Origami.Runtime;
using UnityEditor;
using UnityEngine;

public class WorkshopTests
{
    [Test]
    public void PaperHasOneControllerAndAConnectedHinge()
    {
        var paper = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Design/Paper.prefab");
        Assert.That(paper, Is.Not.Null);
        var controllers = paper.GetComponentsInChildren<FoldController>(true);
        Assert.That(controllers.Length, Is.EqualTo(1));
        var hinge = new SerializedObject(controllers[0]).FindProperty("hinge").objectReferenceValue as Transform;
        Assert.That(hinge, Is.Not.Null);
        Assert.That(hinge.parent, Is.EqualTo(paper.transform));
        Assert.That(hinge.GetComponentInChildren<Renderer>(), Is.Not.Null);
        foreach (var renderer in paper.GetComponentsInChildren<Renderer>())
            Assert.That(renderer.sharedMaterial, Is.Not.Null, renderer.name);
    }
}
