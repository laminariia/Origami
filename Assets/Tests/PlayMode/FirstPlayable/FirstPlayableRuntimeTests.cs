#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Origami.Runtime.FirstPlayable;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Origami.Tests.FirstPlayable
{
    public sealed class FirstPlayableRuntimeTests
    {
        [UnityTest]
        public IEnumerator WorksheetLoadsAndFoldsThroughEveryRealStep()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/FirstPlayable/FrogWorkshop.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var app=Object.FindFirstObjectByType<FrogWorkshop>();
            Assert.NotNull(app);
            Assert.IsFalse(app.Ready);
            if(System.Environment.GetEnvironmentVariable("ORIGAMI_CAPTURE_WORKSHOP")=="1")
            {
                // Initial render lazily compiles variants; never use that first frame as the reference.
                Capture("FirstPlayable-Warmup");
                for(int frame=0;frame<8;frame++) yield return null;
                yield return new WaitForSecondsRealtime(.35f);
                Capture("FirstPlayable-Start");
            }
            app.StartFrog();
            Assert.IsTrue(app.Ready);
            Assert.That(app.StepIndex,Is.EqualTo(0));
            Physics.SyncTransforms();
            var props=Object.FindObjectsByType<WorkshopToolProp>(FindObjectsSortMode.None);
            Assert.That(props.Length,Is.EqualTo(5));
            var markers=props.Where(p=>p.Tool==PaperInk.Tool.Marker).ToArray();
            Assert.That(markers.Length,Is.EqualTo(3));
            Assert.That(markers.Select(p=>p.Ink).Distinct().Count(),Is.EqualTo(3));
            foreach(var prop in props)
            {
                var center=prop.GetComponent<BoxCollider>().bounds.center;
                var screen=(Vector2)Camera.main.WorldToScreenPoint(center);
                Assert.IsTrue(app.TakeToolAtScreen(screen),"Can click "+prop.name);
                Assert.That(app.SelectedTool,Is.EqualTo(prop.Tool));
                if(prop.Tool==PaperInk.Tool.Marker) Assert.That(app.SelectedMarkerColor,Is.EqualTo(prop.Ink));
            }

            var surfaces=app.InkSurfaces;
            var q=new Vector2(.3f,.6f);
            var baseline=surfaces.Pixel(true,q);
            var untouchedBack=surfaces.Pixel(false,q);
            surfaces.Stroke(true,q,q,PaperInk.Tool.Pencil);
            surfaces.Apply();
            var graphite=surfaces.Pixel(true,q);
            Assert.AreNotEqual(baseline,graphite);
            Assert.AreEqual(untouchedBack,surfaces.Pixel(false,q));
            surfaces.Stroke(true,q,q,PaperInk.Tool.Marker);
            surfaces.Apply();
            Assert.AreNotEqual(graphite,surfaces.Pixel(true,q));
            surfaces.Stroke(true,q,q,PaperInk.Tool.Eraser);
            surfaces.Apply();
            Assert.AreEqual(baseline,surfaces.Pixel(true,q));
            Assert.AreEqual(untouchedBack,surfaces.Pixel(false,q));

            Physics.SyncTransforms();
            var point=(Vector2)Camera.main.WorldToScreenPoint(new Vector3(.016f,.005f,-.020f));
            Assert.IsTrue(app.StrokeAtScreen(point,PaperInk.Tool.Marker),"Screen ray hits a real paper surface.");
            app.Flip();
            yield return new WaitForSecondsRealtime(.32f);
            Physics.SyncTransforms();
            Assert.IsTrue(app.Reversed);
            Assert.IsTrue(app.StrokeAtScreen(point,PaperInk.Tool.Pencil),"Turned sheet is still pickable on the other side.");
            app.Flip();
            yield return new WaitForSecondsRealtime(.32f);
            Assert.IsFalse(app.Reversed);

            for(int i=0;i<FrogWorkshop.StepCount;i++)
            {
                app.CommitCurrentStepImmediately();
                yield return null;
                Assert.That(app.StepIndex,Is.EqualTo(i+1));
                Assert.AreSame(surfaces,app.InkSurfaces,"Rebuilding moving panels never replaces the paper-space ink.");
            }
            Assert.IsTrue(app.Finished);
            Assert.IsTrue(app.IsStanding);
            Assert.That(Camera.main,Is.Not.Null);
            Assert.That(app.GetComponentsInChildren<MeshCollider>().Length,Is.GreaterThan(4));
            Capture("FirstPlayable-Finished");
        }

        static void Capture(string name)
        {
            if(System.Environment.GetEnvironmentVariable("ORIGAMI_CAPTURE_WORKSHOP")!="1") return;
            var camera=Camera.main;
            var request=new RenderPipeline.StandardRequest();
            Assert.IsTrue(RenderPipeline.SupportsRenderRequest(camera,request),"Expected an offscreen-capable URP camera");
            var rt=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var active=RenderTexture.active;
            try
            {
                request.destination=rt;
                RenderPipeline.SubmitRenderRequest(camera,request);
                RenderTexture.active=rt;
                var capture=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                capture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                capture.Apply(false,false);
                var logs=Path.Combine(Application.dataPath,"../Logs");
                Directory.CreateDirectory(logs);
                // Portable uncompressed BMP does not require adding Unity's optional ImageConversion module.
                using(var writer=new BinaryWriter(File.Create(Path.Combine(logs,name+".bmp"))))
                {
                    var rgb=capture.GetPixels32();
                    int bytes=rgb.Length*3;
                    writer.Write((byte)'B');writer.Write((byte)'M');
                    writer.Write(54+bytes);writer.Write(0);writer.Write(54);writer.Write(40);
                    writer.Write(capture.width);writer.Write(capture.height);
                    writer.Write((short)1);writer.Write((short)24);writer.Write(0);writer.Write(bytes);
                    writer.Write(2835);writer.Write(2835);writer.Write(0);writer.Write(0);
                    foreach(var pixel in rgb){writer.Write(pixel.b);writer.Write(pixel.g);writer.Write(pixel.r);}
                }
                Object.Destroy(capture);
            }
            finally { RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt); }
        }
    }
}
#endif
