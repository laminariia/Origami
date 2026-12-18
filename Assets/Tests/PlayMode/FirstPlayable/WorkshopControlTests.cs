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
    public sealed class WorkshopControlTests
    {
        FrogWorkshop app;
        static Vector2 Center => new Vector2(Screen.width * .5f, Screen.height * .5f);
        static Vector2 Pointer(Vector2 guide) => new Vector2(guide.x, Screen.height - guide.y);

        [UnitySetUp]
        public IEnumerator OpenScene()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/FirstPlayable/FrogWorkshop.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            app = Object.FindFirstObjectByType<FrogWorkshop>();
            Assert.NotNull(app);
            app.StartFrog();
        }

        void Turn(Vector2 delta)
        {
            app.HandleOrbitFrame(Center, true, true, false);
            Assert.IsTrue(app.IsOrbiting);
            app.HandleOrbitFrame(Center + delta, false, true, false);
            app.HandleOrbitFrame(Center + delta, false, false, false);
        }

        FoldGuideFrame Guide()
        {
            Assert.IsTrue(app.TryGetFoldGuide(Screen.width, Screen.height, out var guide));
            Assert.Greater(guide.Travel, 16f);
            return guide;
        }

        void CheckContact()
        {
            var sheet = app.PaperTransform;
            float lowest = float.PositiveInfinity;
            foreach (var filter in sheet.GetComponentsInChildren<MeshFilter>())
            {
                var m = sheet.parent.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                foreach (var vertex in filter.sharedMesh.vertices)
                    lowest = Mathf.Min(lowest, m.MultiplyPoint3x4(vertex).y);
            }
            Assert.That(lowest, Is.InRange(-.00002f, .0005f), "Closest paper vertex must rest on the mat");
        }

        [UnityTest]
        public IEnumerator TiltPastVerticalKeepsContactAndResetRestoresViewOnly()
        {
            var sheet = app.PaperTransform;
            var home = sheet.localPosition;
            var camera = Camera.main;
            var center = (Vector2)camera.WorldToViewportPoint(sheet.position);
            var lens = camera.orthographic ? camera.orthographicSize : camera.fieldOfView;
            var ink = app.InkSurfaces;
            Turn(new Vector2(0f, 115f / .34f));
            Assert.Less(Vector3.Dot(sheet.localRotation * Vector3.up, Vector3.up), -.25f);
            Assert.Greater(sheet.localPosition.y, home.y + .025f);
            Assert.Less(Vector2.Distance(center, camera.WorldToViewportPoint(sheet.position)), .01f);
            CheckContact();
            Turn(new Vector2(122f, -39f));
            CheckContact();

            app.ZoomBy(1.6f);
            Assert.AreEqual(1f, app.Zoom, "Zoom is eased, not applied as a jump");
            yield return new WaitForSecondsRealtime(.52f);
            Assert.That(app.Zoom, Is.EqualTo(1.6f).Within(.002f));
            Assert.Less(camera.orthographic ? camera.orthographicSize : camera.fieldOfView, lens);
            app.ResetView();
            yield return new WaitForSecondsRealtime(.55f);
            Assert.That(app.Zoom, Is.EqualTo(1f).Within(.002f));
            Assert.Less(Quaternion.Angle(Quaternion.identity, sheet.localRotation), .1f);
            Assert.Less(Vector3.Distance(home, sheet.localPosition), .00005f);
            Assert.IsFalse(app.IsViewMoving);
            Assert.AreSame(ink, app.InkSurfaces);
            Assert.AreEqual(0, app.StepIndex);
        }

        [UnityTest]
        public IEnumerator PinnedGuideSurvivesTiltAndFastReleaseAndCancelsOutsideWindow()
        {
            Turn(new Vector2(45f, 80f));
            app.ZoomBy(1.3f);
            yield return new WaitForSecondsRealtime(.52f);
            var guide = Guide();
            var start = Pointer(guide.Start);
            var target = Pointer(guide.Target);
            app.HandlePointerFrame(start, true, true);
            Assert.IsTrue(app.IsDragging);
            var pose = app.PaperTransform.localRotation;
            app.HandleOrbitFrame(Center, true, true, true);
            app.ZoomBy(1.7f);
            app.HandlePointerFrame(Vector2.Lerp(start, target, .93f), false, true);
            Assert.That(app.FoldProgress, Is.EqualTo(.93f).Within(.01f));
            Assert.IsFalse(app.IsOrbiting);
            Assert.Less(Quaternion.Angle(pose, app.PaperTransform.localRotation), .1f);
            Assert.Less(Vector2.Distance(Guide().Target, guide.Target), .05f);
            CheckContact();
            app.HandlePointerFrame(new Vector2(-1, -1), false, false);
            yield return new WaitForSecondsRealtime(.35f);
            Assert.AreEqual(0, app.StepIndex);
            Assert.AreEqual(0f, app.FoldProgress);
            Assert.That(app.Zoom, Is.EqualTo(1.3f).Within(.002f));

            guide = Guide();
            app.HandlePointerFrame(Pointer(guide.Start), true, true);
            app.HandlePointerFrame(Pointer(guide.Target), false, false);
            Assert.IsTrue(app.IsSnapping, "The release sample alone can complete a fast drag");
            yield return new WaitForSecondsRealtime(.35f);
            Assert.AreEqual(1, app.StepIndex);
            CheckContact();
        }

        [UnityTest]
        public IEnumerator PinchAndTwistInMarkerModeDoNotPaintOrLeakThroughPalette()
        {
            app.OpenMarkerPalette();
            app.ZoomBy(2f);
            Assert.IsFalse(app.IsViewMoving);
            app.ApplyMarkerPalette();
            var first = Center - Vector2.right * 36f;
            var second = Center + Vector2.right * 36f;
            app.HandleTouchFrame(1, first, default);
            app.HandleTouchFrame(2, first, second);
            Assert.IsTrue(app.IsOrbiting);
            var span = new Vector2(46f, 24f);
            app.HandleTouchFrame(2, Center - span, Center + span);
            app.HandleTouchFrame(1, Center - span, default);
            app.HandleTouchFrame(0, Center - span, default);
            Assert.IsFalse(app.IsOrbiting);
            Assert.IsFalse(app.InkSurfaces.HasInk);
            Assert.Greater(Quaternion.Angle(Quaternion.identity, app.PaperTransform.localRotation), 15f);
            yield return new WaitForSecondsRealtime(.48f);
            Assert.Greater(app.Zoom, 1.25f);
            var visible = (Vector2)Camera.main.WorldToScreenPoint(app.PaperTransform.position);
            app.HandleTouchFrame(1, visible, default);
            app.HandleTouchFrame(0, visible, default);
            Assert.IsTrue(app.InkSurfaces.HasInk, "A subsequent one-finger tap still paints");
        }

        [UnityTest]
        public IEnumerator ADeliberateStopCancelsCoastingWithoutChangingTheLastPose()
        {
            app.HandleOrbitFrame(Center, true, true, false);
            double start = Time.unscaledTimeAsDouble;
            yield return new WaitForSecondsRealtime(.032f);
            float elapsed = (float)(Time.unscaledTimeAsDouble - start);
            var point = Center + Vector2.right * (elapsed * 480f / .34f);
            app.HandleOrbitFrame(point, false, true, false);
            app.HandleOrbitFrame(point, false, false, false);
            Assert.IsTrue(app.IsViewMoving);
            var before = app.PaperTransform.localRotation;
            yield return new WaitForSecondsRealtime(.06f);
            Assert.Greater(Quaternion.Angle(before, app.PaperTransform.localRotation), .05f);
            app.CancelGesture();
            var stopped = app.PaperTransform.localRotation;
            yield return new WaitForSecondsRealtime(.2f);
            Assert.IsFalse(app.IsViewMoving);
            Assert.Less(Quaternion.Angle(stopped, app.PaperTransform.localRotation), .1f);
        }
    }
}
#endif
