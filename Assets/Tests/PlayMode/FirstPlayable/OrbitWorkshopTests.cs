#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Origami.Runtime.FirstPlayable;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Origami.Tests.FirstPlayable
{
    public sealed class OrbitWorkshopTests
    {
        static readonly Color32 Custom=new Color32(13,147,213,255);
        static Color32 RGB(byte r,byte g,byte b)=>new Color32(r,g,b,255);
        static IEnumerator Turn(FrogWorkshop workshop,float degrees)
        {
            var p=new Vector2(Screen.width*.48f,Screen.height*.48f);
            workshop.HandleOrbitFrame(p,true,true,false);
            Assert.IsTrue(workshop.IsOrbiting);
            workshop.HandleOrbitFrame(p+Vector2.right*(degrees/.34f),false,true,false);
            workshop.HandleOrbitFrame(p,false,false,false);
            yield return new WaitForSecondsRealtime(.52f);
        }

        static Color32 PaintWorld(FrogWorkshop app,Vector3 originalProbe,bool front,Vector2 expected)
        {
            var world=app.PaperTransform.TransformPoint(originalProbe);
            var screen=(Vector2)Camera.main.WorldToScreenPoint(world);
            var ray=Camera.main.ScreenPointToRay(screen);
            Assert.IsTrue(app.TryPickPaper(ray,out var hit));
            Assert.That(hit.Front,Is.EqualTo(front),"Nearest visible atlas; backfaces must not consume the ray.");
            Assert.That(Vector2.Distance(hit.UV,expected),Is.LessThan(.037f),"UV stays on the independently audited paper patch.");
            var other=app.InkSurfaces.MarkerPixel(!hit.Front,hit.UV);
            Assert.IsTrue(app.StrokeAtScreen(screen,PaperInk.Tool.Marker));
            var changed=app.InkSurfaces.MarkerPixel(hit.Front,hit.UV);
            Assert.That(changed,Is.EqualTo(Custom),"Custom RGB is written on exactly the visible material side");
            Assert.That(app.InkSurfaces.MarkerPixel(!hit.Front,hit.UV),Is.EqualTo(other),"Occluded atlas unchanged");
            return changed;
        }

        [UnityTest]
        public IEnumerator StoodPaperCanOrbitPaintAndKeepItsInkIndependentOfItsFace()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/FirstPlayable/FrogWorkshop.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var app=Object.FindFirstObjectByType<FrogWorkshop>();
            Assert.IsNotNull(app);app.StartFrog();
            var camera=Camera.main.transform;
            var input=new Vector2(Screen.width*.48f,Screen.height*.48f);
            var fixedCamera=camera.position;
            var sheet=app.PaperTransform.position;
            var atlas=app.InkSurfaces;

            // Focus modal protects the painting surface, tool selection and right-mouse orbit.
            app.OpenMarkerPalette();Assert.IsTrue(app.IsPaletteOpen);
            app.SetDraftMarkerRgb(255,255,255);
            app.HandleOrbitFrame(input,true,true,false);
            Assert.IsFalse(app.IsOrbiting);
            Assert.IsFalse(app.StrokeAtScreen(input,PaperInk.Tool.Marker));
            app.HandlePointerFrame(input,true,true);
            app.HandlePointerFrame(input,false,false);
            Assert.IsFalse(app.IsPaletteOpen,"Outside click dismisses the tool and discards the draft.");
            Assert.AreEqual(PaperInk.Tool.Fold,app.SelectedTool);
            Assert.IsFalse(atlas.HasInk,"Dismissal must not paint through the palette.");
            Assert.That(app.SelectedMarkerColor,Is.Not.EqualTo(RGB(255,255,255)));

            // Competing left/right input must never begin both gestures.
            app.HandleOrbitFrame(input,true,true,true);
            Assert.IsFalse(app.IsOrbiting);
            yield return Turn(app,90);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(90,app.OrbitYaw)),Is.LessThan(.2f));
            Assert.That(camera.position,Is.EqualTo(fixedCamera));
            Assert.That(app.PaperTransform.position,Is.EqualTo(sheet));
            yield return Turn(app,-90);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(0,app.OrbitYaw)),Is.LessThan(.2f));

            var oldMark=new Vector2(.31f,.42f);
            atlas.Stroke(true,oldMark,oldMark,PaperInk.Tool.Pencil);
            atlas.Apply();
            var oldPixel=atlas.Pixel(true,oldMark);
            var whiteSample=new Vector2(.42f,.22f);
            var blackSample=new Vector2(.62f,.72f);
            app.OpenMarkerPalette();app.SetDraftMarkerRgb(255,255,255);app.ApplyMarkerPalette();
            atlas.Stroke(true,whiteSample,whiteSample,PaperInk.Tool.Marker,app.SelectedMarkerColor);
            app.OpenMarkerPalette();app.SetDraftMarkerRgb(0,0,0);app.ApplyMarkerPalette();
            atlas.Stroke(true,blackSample,blackSample,PaperInk.Tool.Marker,app.SelectedMarkerColor);
            app.OpenMarkerPalette();app.SetDraftMarkerRgb(Custom.r,Custom.g,Custom.b);app.ApplyMarkerPalette();
            atlas.Apply();
            Assert.That(app.SelectedMarkerColor,Is.EqualTo(Custom));
            Assert.That(atlas.MarkerPixel(true,whiteSample),Is.EqualTo(RGB(255,255,255)));
            Assert.That(atlas.MarkerPixel(true,blackSample),Is.EqualTo(RGB(0,0,0)));
            Assert.That(atlas.Pixel(true,oldMark),Is.EqualTo(oldPixel));

            // The original face can be painted before it folds inwards.
            PaintWorld(app,new Vector3(-.0525f,0f,.0315f),true,new Vector2(.25f,.65f));
            for(int i=0;i<FrogWorkshop.StepCount;i++){app.CommitCurrentStepImmediately();yield return null;}
            yield return new WaitForSecondsRealtime(.57f);
            Assert.IsTrue(app.IsStanding);
            Assert.IsTrue(atlas.EyesEnabled&&!atlas.MouthEnabled);
            app.SetFinishedFace(false,false);atlas.Apply();
            Assert.That(app.InkSurfaces,Is.SameAs(atlas));
            Assert.That(atlas.Pixel(true,oldMark),Is.EqualTo(oldPixel));

            // Five independent measurements on the top skin of the folded
            // frog. Only the reverse atlas is exposed after the first fold.
            PaintWorld(app,new Vector3(-.01785f,-.00428f,-.00148f),false,new Vector2(.56f,.165f));
            PaintWorld(app,new Vector3(.0168f,-.00998f,.01432f),false,new Vector2(.64f,.33f));
            yield return Turn(app,-90f);
            PaintWorld(app,new Vector3(.01365f,-.00356f,-.00346f),false,new Vector2(.55f,.315f));
            yield return Turn(app,-90f);
            PaintWorld(app,new Vector3(0f,-.01354f,.02419f),false,new Vector2(.69f,.25f));
            yield return Turn(app,-90f);
            PaintWorld(app,new Vector3(-.0189f,-.00855f,.01037f),false,new Vector2(.62f,.16f));
            yield return Turn(app,-90f);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(0,app.OrbitYaw)),Is.LessThan(.2f));

            // Probe a visible sidewall on its actual normal, not through an exlusion mask.
            bool rimFound=false;
            foreach(var filter in app.GetComponentsInChildren<MeshFilter>())
            {
                var mesh=filter.sharedMesh;var points=mesh.vertices;
                var side=mesh.GetTriangles(2);
                for(int i=0;i<side.Length;i+=3)
                {
                    var a=filter.transform.TransformPoint(points[side[i]]);
                    var b=filter.transform.TransformPoint(points[side[i+1]]);
                    var c=filter.transform.TransformPoint(points[side[i+2]]);
                    var cross=Vector3.Cross(b-a,c-a);
                    if(cross.sqrMagnitude<1e-20f)continue;
                    var n=cross/cross.magnitude;
                    if(n.sqrMagnitude<.5f)continue;
                    var middle=(a+b+c)/3f;
                    if(app.TryPickPaper(new Ray(middle+n*.002f,-n),out var edge)&&edge.Edge)
                    {Assert.Greater(edge.Normal.sqrMagnitude,.99f);rimFound=true;break;}
                }
                if(rimFound)break;
            }
            Assert.IsTrue(rimFound,"Thin visible rims have their own pickable side triangles and ink material.");

            var eyeAt=new Vector2(.6595f,.2f);
            var mouthAt=new Vector2(.596f,.25f);
            var noEye=atlas.Pixel(false,eyeAt);var noMouth=atlas.Pixel(false,mouthAt);
            var rawBase=atlas.BasePixel(false,eyeAt);
            app.SetFinishedFace(true,false);atlas.Apply();
            Assert.That(atlas.Pixel(false,eyeAt),Is.Not.EqualTo(noEye));Assert.That(atlas.Pixel(false,mouthAt),Is.EqualTo(noMouth));
            app.SetFinishedFace(false,true);atlas.Apply();
            Assert.That(atlas.Pixel(false,eyeAt),Is.EqualTo(noEye));Assert.That(atlas.Pixel(false,mouthAt),Is.Not.EqualTo(noMouth));
            app.SetFinishedFace(true,true);atlas.Apply();
            app.SetFinishedFace(false,false);atlas.Apply();
            Assert.That(atlas.Pixel(false,mouthAt),Is.EqualTo(noMouth));
            Assert.That(atlas.BasePixel(false,eyeAt),Is.EqualTo(rawBase));
            Assert.That(atlas.Pixel(true,oldMark),Is.EqualTo(oldPixel));
            app.RestoreStep(FrogWorkshop.StepCount-1);
            Assert.That(app.Finished,Is.False);
            Assert.That(app.InkSurfaces,Is.SameAs(atlas));
            Assert.That(atlas.Pixel(true,oldMark),Is.EqualTo(oldPixel));
            app.CommitCurrentStepImmediately();
            Assert.That(app.Finished,Is.True);
            Assert.That(atlas.Pixel(true,oldMark),Is.EqualTo(oldPixel));
            atlas.Stroke(true,oldMark,oldMark,PaperInk.Tool.Eraser);
            atlas.Stroke(true,blackSample,blackSample,PaperInk.Tool.Eraser);atlas.Apply();
            Assert.That(atlas.PencilPixel(true,oldMark),Is.EqualTo(0));
            Assert.That(atlas.MarkerPixel(true,blackSample).a,Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator ToolsLiftWithoutMovingTheirHitboxAndDecorationIsPassive()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/FirstPlayable/FrogWorkshop.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var app=Object.FindFirstObjectByType<FrogWorkshop>();
            Assert.NotNull(app);app.StartFrog();
            Physics.SyncTransforms();
            var tools=Object.FindObjectsByType<WorkshopToolProp>(FindObjectsSortMode.None);
            Assert.That(tools.Length,Is.EqualTo(5));
            Assert.That(tools.Count(x=>x.Tool==PaperInk.Tool.Marker),Is.EqualTo(3));
            foreach(var tool in tools)
            {
                Assert.NotNull(tool.Visual);
                var collider=tool.GetComponent<BoxCollider>();var center=collider.bounds.center;
                var seated=tool.Visual.position;
                var pick=(Vector2)Camera.main.WorldToScreenPoint(center);
                Assert.That(app.HoverAtScreen(pick),Is.SameAs(tool));
                yield return new WaitForSecondsRealtime(.14f);
                Assert.That(tool.Visual.position.y-seated.y,Is.InRange(.0038f,.0047f));
                Assert.That(collider.bounds.center,Is.EqualTo(center));
                Assert.That(app.HoverAtScreen(pick),Is.SameAs(tool),"Lift cannot move the pick target.");
                app.HoverAtScreen(pick,true);
                yield return new WaitForSecondsRealtime(.14f);
                Assert.That(tool.Visual.position.y,Is.EqualTo(seated.y).Within(.00005f));
            }
            foreach(var item in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if(!item.name.Contains("Pincushion")&&!item.name.Contains("Paperclip")&&!item.name.Contains("Tape"))continue;
                Assert.IsNull(item.GetComponentInParent<WorkshopToolProp>());
                Assert.IsNull(item.GetComponentInParent<Collider>());
            }
        }
    }
}
#endif
