using System.Collections;
using NUnit.Framework;
using Origami.Runtime.Astra;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class AstraMainPlayTests
{
    [UnityTest]
    public IEnumerator AstraMainLoadsWithoutCanvasAndExposesThePhysicalDie()
    {
        yield return SceneManager.LoadSceneAsync("AstraMain");
        Assert.That(Object.FindFirstObjectByType<Camera>(), Is.Not.Null);
        Assert.That(Object.FindFirstObjectByType<Canvas>(), Is.Null);
        AstraDiceRoll die = Object.FindFirstObjectByType<AstraDiceRoll>();
        Assert.That(die, Is.Not.Null);
        Assert.That(die.GetComponent<Collider>(), Is.Not.Null);
        Assert.That(die.path, Is.Not.Null);
        Assert.That(die.path.Length, Is.EqualTo(20));
    }

    [UnityTest]
    public IEnumerator OnePhysicalRollMovesThePawnAlongTheVisibleRoute()
    {
        yield return SceneManager.LoadSceneAsync("AstraMain");
        AstraDiceRoll die = Object.FindFirstObjectByType<AstraDiceRoll>();
        Assert.That(die, Is.Not.Null);
        Vector3 start = die.pawn.position;
        die.RollForTest();
        yield return new WaitForSeconds(1.45f);
        Assert.That(die.IsRolling, Is.False);
        Assert.That(Vector3.Distance(start, die.pawn.position), Is.GreaterThan(0.01f));
    }
}
