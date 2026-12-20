#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Origami.Runtime.Sunroom;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Origami.Tests.Sunroom
{
    public sealed class TabletopTests
    {
        const string Scene = "Assets/Scenes/AstraFirstPerson.unity";
        Mouse mouse;
        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode focus;
        Camera eyes;
        TrayRoll tray;

        [SetUp]
        public void Setup()
        {
            focus = InputSystem.settings.editorInputBehaviorInPlayMode;
            background = InputSystem.settings.backgroundBehavior;
        }

        [Test]
        public void PipsFollowTheMeshIncludingWhenCocked()
        {
            Vector3[] normals = { Vector3.up, Vector3.forward, Vector3.right,
                                  Vector3.left, Vector3.back, Vector3.down };
            for (int i = 0; i < normals.Length; i++)
            {
                var pose = Quaternion.FromToRotation(normals[i], Vector3.up);
                Assert.AreEqual(i + 1, TrayRoll.UpwardFace(Quaternion.Euler(0, 29, 0) * pose));
            }
            Assert.Zero(TrayRoll.UpwardFace(Quaternion.Euler(45, 0, 0)));
        }

        void Point(Vector2 screen, bool down = false)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen }.WithButton(MouseButton.Left, down));
        }

        IEnumerator Load()
        {
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            mouse = InputSystem.AddDevice<Mouse>();
            Point(new Vector2(Screen.width, Screen.height) / 2);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Scene, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            eyes = Camera.main;
            tray = Object.FindFirstObjectByType<TrayRoll>();
            Assert.IsNotNull(eyes);
            Assert.IsNotNull(tray);
            Assert.IsNull(Object.FindFirstObjectByType<Canvas>());
        }

        [TearDown]
        public void Cleanup()
        {
            if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
            InputSystem.settings.editorInputBehaviorInPlayMode = focus;
            InputSystem.settings.backgroundBehavior = background;
        }

        [UnityTest]
        public IEnumerator MouseLooksFromOneSeatAndOnlyTheTrayAcceptsClicks()
        {
            yield return Load();
            var origin = eyes.transform.position;
            var center = eyes.transform.rotation;

            Point(eyes.WorldToScreenPoint(tray.pawn.position), true);
            yield return null;
            Assert.IsFalse(tray.Busy);
            foreach (Vector2 axis in new[] { Vector2.left, Vector2.right, Vector2.up, Vector2.down, Vector2.zero })
            {
                Point(eyes.ViewportToScreenPoint(Vector2.one * .5f + axis * .497f));
                yield return new WaitForSecondsRealtime(1.25f);
                Assert.AreEqual(origin, eyes.transform.position);
                var expected = Quaternion.Euler(center.eulerAngles.x - 2 * axis.y, 4 * axis.x, 0);

                Assert.That(Quaternion.Angle(expected, eyes.transform.rotation), Is.LessThan(.06f));
                var trayCorner = tray.transform.TransformPoint(new Vector3(.091f, 0, -.112f));
                Assert.Less(eyes.WorldToViewportPoint(trayCorner).x, 1, "The near rim was cropped");
                foreach (var cell in tray.spaces)
                {
                    Vector3 p = eyes.WorldToViewportPoint(cell.position);
                    Assert.IsTrue(p.z > 0 && p.x > 0 && p.x < 1 && p.y > 0 && p.y < 1, cell.name);
                }
            }

            Point(eyes.WorldToScreenPoint(tray.die.position), true);
            yield return null;
            yield return null;
            Assert.IsTrue(tray.Busy);
            Point(eyes.WorldToScreenPoint(tray.die.position));
            yield return Finished();
            Point(eyes.WorldToScreenPoint(tray.felt.bounds.center), true);
            yield return null;
            yield return null;
            Assert.IsTrue(tray.Busy);
            yield return Finished();
        }

        [UnityTest]
        public IEnumerator TheBoardAndTrayFitTheCornerViewsOnNarrowAndWideScreens()
        {
            yield return Load();
            var board = tray.spaces[0].parent.parent;
            var hands = Object.FindFirstObjectByType<HandsAtTable>();
            hands.enabled = false;
            var dt = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 1f / 30;
                foreach (float aspect in new[] { 4f / 3, 16f / 9, 64f / 27 })
                {
                    eyes.aspect = aspect;
                    foreach (var corner in new[] { new Vector2(.001f, .999f), new Vector2(.999f, .001f) })
                    {
                        Point(eyes.ViewportToScreenPoint(corner));
                        for (int i = 0; i < 36; i++) yield return null;
                        CheckFootprint(board, .300f, .006f, .1875f);
                        CheckFootprint(tray.transform, .091f, .004f, .112f);
                        CheckFootprint(hands.pawn, .012f, 0, .012f);
                        CheckFootprint(hands.knight, .012f, 0, .012f);
                    }
                }
            }
            finally
            {
                eyes.ResetAspect();
                Time.captureDeltaTime = dt;
            }
        }

        void CheckFootprint(Transform part, float halfWidth, float y, float halfDepth)
        {
            foreach (float x in new[] { -halfWidth, halfWidth })
            foreach (float z in new[] { -halfDepth, halfDepth })
            {
                var p = eyes.WorldToViewportPoint(part.TransformPoint(x, y, z));
                Assert.That(p.x, Is.InRange(0f, 1f), part.name);
                Assert.That(p.y, Is.InRange(0f, 1f), part.name);
            }
        }

        IEnumerator Finished()
        {
            float end = Time.time + 8;
            while (tray.Busy && Time.time < end) yield return null;
            Assert.IsFalse(tray.Busy);
            Assert.That(tray.LastRoll, Is.InRange(1, 6));
            Assert.AreEqual(TrayRoll.UpwardFace(tray.die.rotation), tray.LastRoll);
            Assert.IsTrue(tray.die.isKinematic);
            Assert.AreEqual(tray.spaces[tray.Space].position, tray.pawn.position);
        }

        [UnityTest]
        public IEnumerator OneThrowAtATimeMovesExactlyTheSettledFace()
        {
            yield return Load();
            var speed = Time.timeScale;
            try
            {
                Time.timeScale = 4;
                int total = 0;
                for (int roll = 0; roll < 14; roll++)
                {
                    tray.Roll();
                    tray.Roll();
                    Assert.AreEqual(0, tray.LastRoll);
                    Assert.IsTrue(tray.Busy);
                    yield return Finished();
                    total += tray.LastRoll;
                    Assert.AreEqual(total % tray.spaces.Length, tray.Space);
                    var p = tray.felt.transform.InverseTransformPoint(tray.die.position) - tray.felt.center;
                    Assert.Less(Mathf.Abs(p.x), tray.felt.size.x / 2);
                    Assert.Less(Mathf.Abs(p.z), tray.felt.size.z / 2);
                    Debug.Log($"Throw {roll + 1}: {tray.LastRoll}, space {tray.Space}, local {p:F5}");
                }
            }
            finally { Time.timeScale = speed; }
        }

        [UnityTest]
        public IEnumerator GuidedThrowWaitsForAnExplicitWalk()
        {
            yield return Load();
            Assert.IsFalse(tray.Guided);
            Assert.IsFalse(tray.ThrowDie());
            Assert.IsFalse(tray.WalkTo(1));
            Assert.IsFalse(tray.PlaceAt(3));
            Assert.IsFalse(tray.ShowFace(6));

            tray.Guided = true;
            Point(eyes.WorldToScreenPoint(tray.die.position), true);
            yield return null;
            yield return null;
            tray.Roll();
            Assert.IsFalse(tray.Busy);
            Assert.IsTrue(tray.ThrowDie());
            Assert.IsFalse(tray.die.isKinematic);
            CheckBusy();
            yield return Finished();
            Assert.Zero(tray.Space);

            int face = tray.LastRoll;
            Assert.IsFalse(tray.WalkTo(0));
            Assert.IsFalse(tray.WalkTo(9));
            Assert.IsTrue(tray.WalkTo(8));
            CheckBusy();
            yield return Finished();
            Assert.AreEqual(8, tray.Space);
            Assert.AreEqual(face, tray.LastRoll);
            Assert.IsFalse(tray.WalkTo(7));
        }

        void CheckBusy()
        {
            Assert.IsTrue(tray.Busy);
            Assert.IsFalse(tray.ThrowDie());
            Assert.IsFalse(tray.WalkTo(1));
            Assert.IsFalse(tray.PlaceAt(3));
            Assert.IsFalse(tray.ShowFace(6));
        }

        [UnityTest]
        public IEnumerator RestoringTheTableShowsTheSavedFaceAndNeverWalksPastTheEnd()
        {
            yield return Load();
            tray.Guided = true;
            Assert.IsTrue(tray.PlaceAt(33));
            for (int face = 1; face <= 6; face++)
            {
                Assert.IsTrue(tray.ShowFace(face));
                Assert.AreEqual(face, tray.LastRoll);
                yield return Finished();
            }
            Assert.IsFalse(tray.ShowFace(0));
            Assert.IsFalse(tray.ShowFace(7));
            Assert.AreEqual(6, tray.LastRoll);
            Assert.IsFalse(tray.PlaceAt(-1));
            Assert.IsFalse(tray.PlaceAt(35));
            Assert.IsFalse(tray.WalkTo(35));
            Assert.AreEqual(33, tray.Space);
            Assert.IsTrue(tray.WalkTo(34));
            yield return Finished();
            Assert.AreEqual(34, tray.Space);
            Assert.IsFalse(tray.WalkTo(0));
            Assert.IsTrue(tray.PlaceAt(0));
            Assert.AreEqual(tray.spaces[0].position, tray.pawn.position);
            Assert.IsTrue(tray.PlaceAt(34));
            Assert.AreEqual(tray.spaces[34].position, tray.pawn.position);
        }

        [UnityTest]
        public IEnumerator FailedGuidedThrowClearsTheSavedFaceAndLeavesThePawnAlone()
        {
            yield return Load();
            tray.Guided = true;
            Assert.IsTrue(tray.PlaceAt(5));
            Assert.IsTrue(tray.ShowFace(4));
            // Keep every attempt below the tray so no landing can count.
            tray.felt.center += Vector3.up;
            Assert.IsTrue(tray.ThrowDie());
            float end = Time.time + 1;
            while (tray.Busy && Time.time < end) yield return null;
            Assert.IsFalse(tray.Busy);
            Assert.IsTrue(tray.die.isKinematic);
            Assert.Zero(tray.LastRoll);
            Assert.AreEqual(5, tray.Space);
            Assert.AreEqual(tray.spaces[5].position, tray.pawn.position);
        }

        [UnityTest]
        public IEnumerator TheGestureLiftsOnePieceAndReturnsBothBeforeRelease()
        {
            yield return Load();
            var hands = Object.FindFirstObjectByType<HandsAtTable>();
            Assert.IsNotNull(hands);
            Assert.AreEqual(2, hands.GetComponentsInChildren<SkinnedMeshRenderer>().Length);
            Assert.IsNull(hands.pawn.GetComponentInChildren<Rigidbody>());
            Assert.IsNull(hands.knight.GetComponentInChildren<Rigidbody>());
            var pawn = hands.pawn.position;
            var knight = hands.knight.position;
            float peak = 0;
            float dt = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 1f / 30;
                hands.Play();
                for (int i = 1; i <= 146; i++)
                {
                    yield return null;
                    var lift = hands.pawn.position.y - pawn.y;
                    peak = Mathf.Max(peak, lift);
                    Assert.GreaterOrEqual(lift, -.00002f);
                    Assert.AreEqual(knight.y, hands.knight.position.y, .00002f);
                    if (i < 44 || i > 96)
                        Assert.Less(Vector3.Distance(hands.pawn.position, pawn), .00002f);
                    else
                        Assert.Less(Vector3.Distance(hands.pawn.position, hands.gripPawn.position), .00002f);
                }
                Assert.That(peak, Is.InRange(.040f, .046f));
                Assert.Less(Vector3.Distance(hands.knight.position, knight), .00002f);
                Assert.AreEqual(0, tray.Space);
            }
            finally { Time.captureDeltaTime = dt; }
        }

        [UnityTest]
        public IEnumerator ReentryResetsTheTableAndWorkshopStillLoads()
        {
            yield return Load();
            tray.Roll();
            yield return Finished();
            Assert.Greater(tray.Space, 0);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Scene, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var reset = Object.FindFirstObjectByType<TrayRoll>();
            Assert.NotNull(reset);
            Assert.IsFalse(reset.Busy);
            Assert.AreEqual(0, reset.Space);
            Assert.AreEqual(reset.spaces[0].position, reset.pawn.position);
            Assert.IsNull(Object.FindFirstObjectByType<Canvas>());
            yield return SceneManager.LoadSceneAsync("Workshop");
            Assert.IsNull(Object.FindFirstObjectByType<SeatedView>());
            Assert.IsNull(Object.FindFirstObjectByType<HandsAtTable>());
            Assert.IsNull(Object.FindFirstObjectByType<TrayRoll>());
            Assert.IsNotNull(Object.FindFirstObjectByType<Origami.Runtime.FoldController>().Hinge);
        }

        [UnityTest]
        public IEnumerator EdgeLandingIsRetriedBeforeAnyMovement()
        {
            yield return Load();
            var die = tray.die;
            tray.Roll();
            // Hold the die on an edge long enough to simulate a jammed landing.
            die.rotation = Quaternion.Euler(0, 0, 45);
            die.constraints = RigidbodyConstraints.FreezeAll;
            die.Sleep();
            float limit = Time.time + 1;
            while (!die.isKinematic && Time.time < limit) yield return new WaitForFixedUpdate();
            die.constraints = RigidbodyConstraints.None;
            Assert.IsTrue(die.isKinematic && tray.Busy, "No retry");
            Assert.Zero(tray.LastRoll);
            Assert.Zero(tray.Space);
            yield return Finished();
            Assert.AreEqual(tray.LastRoll, tray.Space);
        }

        [UnityTest]
        public IEnumerator EscapedDieRetriesWithoutSpendingAMove()
        {
            yield return Load();
            tray.Roll();
            tray.die.position += Vector3.right;
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.IsTrue(tray.Busy);
            Assert.AreEqual(0, tray.Space);
            Assert.AreEqual(0, tray.LastRoll);
            yield return Finished();
            Assert.AreEqual(tray.LastRoll, tray.Space);
        }
    }
}
#endif
