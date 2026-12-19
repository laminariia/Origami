#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Origami.Runtime.FirstPlayable;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Origami.Tests.FirstPlayable
{
    public sealed class WorkshopPointerTests
    {
        static void Send(FrogWorkshop app,Vector2 topDown,bool pressed,bool down)
        {
            var raw=new Vector2(topDown.x,Screen.height-topDown.y);
            app.HandlePointerFrame(raw,pressed,down);
        }

        [UnityTest]
        public IEnumerator FastMouseFlickWithinOneInputUpdateKeepsItsOrigin()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/FirstPlayable/FrogWorkshop.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var app = Object.FindFirstObjectByType<FrogWorkshop>();
            app.StartFrog();
            Assert.IsTrue(app.TryGetFoldGuide(Screen.width, Screen.height, out var guide));
            Mouse mouse = null;
            Keyboard keyboard = null;
            var background = InputSystem.settings.backgroundBehavior;
            var routing = InputSystem.settings.editorInputBehaviorInPlayMode;
            try
            {
                // The batch runner has no focused Game view. Route device events to the player
                // for this test only, just like a standalone build.
                InputSystem.settings.editorInputBehaviorInPlayMode =
                    InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                mouse = InputSystem.AddDevice<Mouse>();
                keyboard = InputSystem.AddDevice<Keyboard>();
                var from = new Vector2(guide.Start.x, Screen.height - guide.Start.y);
                var to = new Vector2(guide.Target.x, Screen.height - guide.Target.y);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = from }.WithButton(MouseButton.Left));
                InputSystem.QueueStateEvent(mouse, new MouseState { position = to });
                yield return new WaitForSecondsRealtime(.42f);
                Assert.AreEqual(to, mouse.position.ReadValue(), "Mouse events must reach the Game view.");
                Assert.AreEqual(1, app.StepIndex, "A complete flick between renders should fold once.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return new WaitForSecondsRealtime(.42f);
                Assert.AreEqual(2, app.StepIndex, "Space should perform the next action.");
            }
            finally
            {
                if (mouse != null) InputSystem.RemoveDevice(mouse);
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = routing;
            }
        }

        [UnityTest]
        public IEnumerator PointerHandlerTracksTheGuideAtRestDuringDragAndAfterEachSnap()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/FirstPlayable/FrogWorkshop.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var app=Object.FindFirstObjectByType<FrogWorkshop>();
            Assert.IsNotNull(app);app.StartFrog();
            {
                if(Capturing())
                {
                    Render(app,"Guide-Warmup",1440,900);
                    for(int i=0;i<8;i++)yield return null;
                }
                AssertGuideAt(app,1440,900);
                AssertGuideAt(app,1024,768);
                // Old overlay disappeared on reverse because its visibility was tied to the input predicate.
                app.Flip();yield return new WaitForSecondsRealtime(.32f);
                Assert.That(app.TryGetFoldGuide(Screen.width,Screen.height,out var reverseGuide),Is.True);
                Assert.That(reverseGuide.IsReverse,Is.True);
                app.Flip();yield return new WaitForSecondsRealtime(.32f);

                for(int stage=0;stage<FrogWorkshop.StepCount;stage++)
                {
                    Assert.That(app.TryGetFoldGuide(Screen.width,Screen.height,out var guide),Is.True,"Guide for stage "+stage);
                    Assert.That(guide.Travel,Is.GreaterThan(15f));
                    if(stage==0)Render(app,"Guide-Before",1440,900);
                    Send(app,guide.Start,false,false);yield return null;
                    Send(app,guide.Start,true,true);yield return null;yield return null;
                    Assert.IsTrue(app.IsDragging,$"Press on visible anchor at step {stage}: {Screen.width} x {Screen.height}, {guide.Start} → {guide.Target}, tool {app.SelectedTool}, reversed {app.Reversed}, snap {app.IsSnapping}");
                    Assert.IsTrue(app.TryGetFoldGuide(Screen.width,Screen.height,out var pinned));
                    var middle=Vector2.Lerp(pinned.Start,pinned.Target,.51f);
                    Send(app,middle,false,true);yield return null;yield return null;
                    Assert.That(app.FoldProgress,Is.InRange(.40f,.60f),"The production pointer handler matches the rendered arrow");
                    Assert.IsTrue(app.TryGetFoldGuide(Screen.width,Screen.height,out var half));
                    Assert.That(Vector2.Distance(half.Start,pinned.Start),Is.LessThan(.01f));
                    Assert.That(Vector2.Distance(half.Target,pinned.Target),Is.LessThan(.01f));
                    if(stage==0)
                    {
                        Render(app,"Guide-Half",1440,900);
                        Render(app,"Guide-Narrow-Half",1024,768);
                        Send(app,middle,false,false);yield return new WaitForSecondsRealtime(.33f);
                        Assert.That(app.StepIndex,Is.EqualTo(0),"Halfway release folds back instead of skipping ahead.");
                        Assert.IsTrue(app.TryGetFoldGuide(Screen.width,Screen.height,out pinned));
                        Send(app,pinned.Start,true,true);yield return null;yield return null;
                        Assert.IsTrue(app.IsDragging);
                    }
                    Send(app,pinned.Target,false,true);yield return null;yield return null;
                    Assert.That(app.FoldProgress,Is.GreaterThan(.9f));
                    Send(app,pinned.Target,false,false);yield return null;
                    Assert.IsTrue(app.IsSnapping);
                    Assert.IsTrue(app.TryGetFoldGuide(Screen.width,Screen.height,out var snapping));
                    Assert.That(Vector2.Distance(pinned.Target,snapping.Target),Is.LessThan(.01f));
                    yield return new WaitForSecondsRealtime(.32f);
                    Assert.That(app.StepIndex,Is.EqualTo(stage+1));
                    if(stage==0)
                    {
                        Assert.IsTrue(app.TryGetFoldGuide(Screen.width,Screen.height,out var next));
                        Assert.That(Vector2.Distance(next.Start,pinned.Start),Is.GreaterThan(30f));
                        Render(app,"Guide-Next",1440,900);
                    }
                }
                Assert.IsTrue(app.IsStanding);
                Assert.IsFalse(app.TryGetFoldGuide(Screen.width,Screen.height,out var complete));
                // Rotated renderer bounds include empty corners. Measure the actual
                // vertices which contact the cloth, just as the pose solver does.
                var heights=app.GetComponentsInChildren<MeshFilter>()
                    .SelectMany(f=>f.sharedMesh.vertices.Select(v=>f.transform.TransformPoint(v).y)).ToArray();
                Assert.That(heights.Max()-heights.Min(),Is.InRange(.016f,.033f));
                Assert.That(heights.Min(),Is.InRange(.004f,.0047f));
                yield return new WaitForSecondsRealtime(.55f);
                Render(app,"Guide-Standing",1440,900);
            }
        }

        static void AssertGuideAt(FrogWorkshop app,int w,int h)
        {
            Assert.IsTrue(app.TryGetFoldGuide(w,h,out var guide));
            Assert.That(guide.Start.x,Is.InRange(20f,w-20f));
            Assert.That(guide.Target.x,Is.InRange(20f,w-20f));
            Assert.That(guide.Start.y,Is.InRange(20f,h-20f));
            Assert.That(guide.Target.y,Is.InRange(20f,h-20f));
            var px=new Color32[w*h];app.CompositeFoldGuide(px,w,h);
            int i=(h-1-Mathf.RoundToInt(guide.Start.y))*w+Mathf.RoundToInt(guide.Start.x);
            Assert.That(px[i].a,Is.GreaterThan(200),"Raster has the visible anchor at the same pointer coordinates.");
            Assert.That(px.Count(c=>c.a>120),Is.GreaterThan(1400));
        }

        static bool Capturing()=>System.Environment.GetEnvironmentVariable("ORIGAMI_CAPTURE_WORKSHOP")=="1";
        internal static Color32[] Render(FrogWorkshop app,string name,int w,int h,bool readPixels=false)
        {
            if(!Capturing()&&!readPixels)return null;
            var camera=Camera.main;var savedAspect=camera.aspect;
            var active=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            try
            {
                camera.aspect=w/(float)h;
                var request=new RenderPipeline.StandardRequest{destination=rt};
                Assert.IsTrue(RenderPipeline.SupportsRenderRequest(camera,request));
                RenderPipeline.SubmitRenderRequest(camera,request);RenderTexture.active=rt;
                var image=new Texture2D(w,h,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply(false,false);
                var pixels=image.GetPixels32();app.CompositeFoldGuide(pixels,w,h);
                Object.Destroy(image);
                if(!Capturing())return pixels;
                var dir=Path.Combine(Application.dataPath,"../Logs");Directory.CreateDirectory(dir);
                using(var writer=new BinaryWriter(File.Create(Path.Combine(dir,name+".bmp"))))
                {
                    int bytes=pixels.Length*3;
                    writer.Write((byte)'B');writer.Write((byte)'M');writer.Write(54+bytes);writer.Write(0);writer.Write(54);
                    writer.Write(40);writer.Write(w);writer.Write(h);writer.Write((short)1);writer.Write((short)24);
                    writer.Write(0);writer.Write(bytes);writer.Write(2835);writer.Write(2835);writer.Write(0);writer.Write(0);
                    foreach(var p in pixels){writer.Write(p.b);writer.Write(p.g);writer.Write(p.r);}
                }
                return pixels;
            }
            finally {camera.aspect=savedAspect;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);}
        }
    }
}
#endif
