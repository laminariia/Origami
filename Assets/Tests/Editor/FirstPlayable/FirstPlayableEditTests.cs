using System.Linq;
using NUnit.Framework;
using Origami.Runtime.FirstPlayable;
using UnityEditor;
using UnityEngine;

namespace Origami.Tests.FirstPlayable
{
    public sealed class FirstPlayableEditTests
    {
        [TestCase("ShineCarbon")]
        [TestCase("ShineThread")]
        [TestCase("ShineSeal")]
        public void StickerHasReadablePrintWithTransparentCorners(string resource)
        {
            var image=Resources.Load<Texture2D>(resource);
            Assert.IsNotNull(image);
            var print=image.GetPixels32(3);
            Assert.AreEqual(32*32,print.Length);
            Assert.Zero(print[0].a);
            Assert.Greater(print[16*32+16].a,200);
        }

        [Test] public void SavedSceneIsSeparateFromWorkshop()
        {
            Assert.NotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(FirstPlayableScene.ScenePath));
            Assert.NotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Workshop.unity"));
        }

        [Test] public void EntireRecipeKeepsOneSheetAndBothPrintedSides()
        {
            var faces=FrogPaper.NewSheet();
            Assert.That(FrogPaper.Recipe.Length,Is.EqualTo(29));
            Assert.That(FrogWorkshop.StepCount,Is.EqualTo(FrogPaper.Recipe.Length));
            Assert.That(FrogPaper.Radius*2,Is.EqualTo(.210f).Within(.000001f));
            for(int step=0;step<FrogWorkshop.StepCount;step++)
            {
                var stage=FrogPaper.Recipe[step];
                Assert.That((int)stage.Kind,Is.EqualTo(step),stage.Name);
                var plan=FrogPaper.Prepare(faces,step);
                Assert.That(plan.Handle,Is.Not.Null,stage.Name);
                Assert.That(plan.Handle.Moves,Is.True);
                Assert.That(plan.Handle.Start.Contains(stage.Corner),Is.True);
                var start=plan.Handle.PositionAt(stage.Corner,0);
                var target=plan.Handle.PositionAt(stage.Corner,1);
                Assert.That((target-start).magnitude,Is.GreaterThan(.009f),stage.Name);

                float maxLengthError=0,maxSeamError=0;
                foreach(float t in new[]{0f,.17f,.5f,.82f,1f})
                {
                    var all=new System.Collections.Generic.List<(Vector2 uv,Vector3 position)>();
                    foreach(var part in plan.Parts)
                    {
                        var frame=part.FrameAt(t);
                        var poly=part.Start.Vertices;
                        for(int i=0;i<poly.Count;i++)
                        {
                            var v=poly[i];var w=poly[(i+1)%poly.Count];
                            var p=frame.Point(v.Point);
                            // The continuous paper surface, before tiny render
                            // offsets for stacks, has one position for each UV.
                            foreach(var other in all)
                                if((v.UV-other.uv).sqrMagnitude<1e-10f)
                                    maxSeamError=Mathf.Max(maxSeamError,(other.position-p).magnitude);
                            all.Add((v.UV,p));
                            float length=(frame.Point(w.Point)-p).magnitude;
                            maxLengthError=Mathf.Max(maxLengthError,Mathf.Abs(length-2*(w.UV-v.UV).magnitude));
                        }
                    }
                }
                Assert.That(maxLengthError,Is.LessThan(.00005f),stage.Name);
                Assert.That(maxSeamError,Is.LessThan(.00005f),stage.Name);

                faces=FrogPaper.Complete(plan);
                float paperArea=0,uvArea=0;
                foreach(var f in faces)
                {
                    float area=FrogPaper.Area(f.Vertices);
                    Assert.That(area>0,Is.EqualTo(f.FrontUp),stage.Name);
                    paperArea+=Mathf.Abs(area);
                    float sum=0;
                    for(int j=0;j<f.Vertices.Count;j++)
                    {
                        var a=f.Vertices[j].UV;var b=f.Vertices[(j+1)%f.Vertices.Count].UV;
                        Assert.That(a.x,Is.InRange(-.00001f,1.00001f));
                        Assert.That(a.y,Is.InRange(-.00001f,1.00001f));
                        sum+=a.x*b.y-b.x*a.y;
                    }
                    uvArea+=Mathf.Abs(sum*.5f);
                }
                Assert.That(paperArea,Is.EqualTo(4f).Within(.0001f),stage.Name);
                Assert.That(uvArea,Is.EqualTo(1f).Within(.00005f),stage.Name);
            }
        }

        [Test] public void PocketsOpenIntoTwoFeetAndTheFinalPleatIsAWorkingSpring()
        {
            var faces=FrogPaper.NewSheet();
            FrogPaper.Partition plan=null;
            for(int i=0;i<FrogWorkshop.StepCount;i++)
            {
                plan=FrogPaper.Prepare(faces,i);
                faces=FrogPaper.Complete(plan);
                if(plan.Step.Kind==FrogPaper.Move.DoubleTriangle)
                    Assert.That(faces.SelectMany(f=>f.Vertices).Max(v=>v.Point.y),Is.EqualTo(.5f).Within(.00005f));
                if(plan.Step.Kind==FrogPaper.Move.Pockets)
                    foreach(float side in new[]{-.5f,.5f})
                        Assert.IsTrue(faces.Any(f=>f.Contains(new Vector2(side,0))),"Both pocket tips open out");
            }
            Vector3[] Points(float press)=>plan.Parts.SelectMany(p=>p.Start.Vertices
                .Select(v=>p.PositionAt(v.Point,1,press))).ToArray();
            float Height(Vector3[] p)=>p.Max(x=>x.y)-p.Min(x=>x.y);
            var ready=Points(0);
            Assert.That(Height(ready),Is.InRange(.016f,.030f));
            Assert.That(Height(Points(1)),Is.LessThan(.75f*Height(ready)));
            Assert.That(ready.Max(p=>p.x)-ready.Min(p=>p.x),Is.InRange(.06f,.08f));
            Assert.That(ready.Max(p=>p.z)-ready.Min(p=>p.z),Is.InRange(.06f,.09f));
            foreach(int side in new[]{-1,1})
            {
                var half=ready.Where(p=>p.x*side>.018f).ToArray();
                var front=half.Where(p=>p.z>.02f).Min(p=>p.y);
                var rear=half.Where(p=>p.z<-.02f).Min(p=>p.y);
                Assert.That(front,Is.EqualTo(rear).Within(.0003f),"All four foot tips touch the desk");
                Assert.That(front,Is.EqualTo(ready.Min(p=>p.y)).Within(.0003f));
            }
        }

        [Test] public void DragOnlyMovesAlongArrow()
        {
            Assert.That(FrogWorkshop.ProjectDrag(Vector2.zero,new Vector2(-80,0),Vector2.right,100),Is.Zero);
            Assert.That(FrogWorkshop.ProjectDrag(Vector2.zero,new Vector2(60,40),Vector2.right,100),Is.EqualTo(.6f).Within(.001f));
            Assert.That(FrogWorkshop.ProjectDrag(Vector2.zero,new Vector2(170,0),Vector2.right,100),Is.EqualTo(1f));
        }
    }
}
