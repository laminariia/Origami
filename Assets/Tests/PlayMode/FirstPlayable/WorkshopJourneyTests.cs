#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Origami.Runtime.FirstPlayable;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Origami.Tests.FirstPlayable
{
    public sealed class WorkshopJourneyTests
    {
        [UnityTest]
        public IEnumerator PreviewJumpLandUndoAndRefoldKeepTheSamePaper()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/FirstPlayable/FrogWorkshop.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var app=Object.FindFirstObjectByType<FrogWorkshop>();
            Assert.IsTrue(app.Preview&&!app.Ready&&!app.Finished);
            app.StartFrog();
            var ink=app.InkSurfaces;
            var mark=new Vector2(.58f,.235f);
            ink.Stroke(false,mark,mark,PaperInk.Tool.Pencil);
            ink.Apply();
            byte before=ink.PencilPixel(false,mark);
            Assert.Greater(before,0);
            for(int i=0;i<FrogWorkshop.StepCount;i++)app.CommitCurrentStepImmediately();
            yield return new WaitForSecondsRealtime(.6f);
            Assert.IsTrue(app.Finished);
            var position=app.transform.position;
            app.Jump();
            Assert.IsTrue(app.IsJumping);
            float peak=0;
            for(float end=Time.realtimeSinceStartup+2;app.IsJumping&&Time.realtimeSinceStartup<end;){
                peak=Mathf.Max(peak,app.transform.position.y-position.y);
                yield return null;
            }
            Assert.IsFalse(app.IsJumping);
            Assert.Greater(peak,.025f);
            Assert.That(Vector3.Distance(position,app.transform.position),Is.LessThan(.0001f));
            app.UndoStep();
            Assert.AreEqual(FrogWorkshop.StepCount-1,app.StepIndex);
            Assert.IsTrue(app.TryGetFoldGuide(Screen.width,Screen.height,out _));
            app.CommitCurrentStepImmediately();
            Assert.IsTrue(app.Finished);
            Assert.AreSame(ink,app.InkSurfaces);
            Assert.AreEqual(before,ink.PencilPixel(false,mark));
        }
    }
}
#endif
