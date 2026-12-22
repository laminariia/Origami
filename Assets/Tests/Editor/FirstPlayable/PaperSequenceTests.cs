using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Runtime.FirstPlayable;
using UnityEngine;
using static Origami.Runtime.FirstPlayable.FrogPaper;

namespace Origami.Tests.FirstPlayable
{
    public sealed class PaperSequenceTests
    {
        [Test] public void CraneKeepsOnePrintedSheet() => VerifySheet(new CraneSequence());
        [Test] public void LionKeepsOnePrintedSheet() => VerifySheet(new LionSequence());

        [Test] public void HelperStandsOnTwoFeetWithSleevesSpread()
        {
            var helper=new HelperSequence();
            VerifySheet(helper);
            var stand=At(helper,helper.Count-1);
            var points=stand.Parts.SelectMany(p=>p.Start.Vertices.Select(v=>p.FrameAt(1).Point(v.Point))).ToArray();
            Assert.That(points.Min(v=>v.y),Is.EqualTo(0).Within(.00001f));
            foreach(int s in new[]{-1,1})
            {
                Assert.IsTrue(points.Any(v=>v.x*s>.64f&&v.y>.45f));
                Assert.IsTrue(points.Any(v=>v.x*s>.20f&&v.y<.00001f&&v.z<-.10f));
            }
            Assert.IsFalse(points.Any(v=>Mathf.Abs(v.x)<.10f&&v.y<.05f));
        }

        static void VerifySheet(PaperSequence sequence)
        {
            var paper=sequence.Begin();
            Assert.AreEqual(sequence.Hints.Length,sequence.Count);
            Assert.That(paper.Sum(face=>Area(face.Vertices)),Is.EqualTo(4).Within(.00005f));
            var seams=new List<(int left,int right,Vector2 point)>();
            for(int i=0;i<paper.Count;i++)
                foreach(var v in paper[i].Vertices)
                    for(int j=0;j<paper.Count;j++)
                        if(i!=j&&paper[j].Contains(v.Point))seams.Add((i,j,v.Point));

            Partition previous=null;
            for(int step=0;step<sequence.Count;step++)
            {
                var fold=sequence.Prepare(paper,step);
                var name=fold.Step.Name;
                Assert.AreEqual(sequence.Hints[step],fold.Step.Instruction,name);
                Assert.IsTrue(fold.Handle!=null&&fold.Handle.Moves,name);
                var grab=fold.Step.Corner;
                Assert.IsTrue(fold.Handle.Start.Contains(grab),name);
                Assert.Greater(Vector3.Distance(fold.Handle.PositionAt(grab,0),fold.Handle.PositionAt(grab,1)),.009f,name);
                float gap=0,stretch=0,jump=0;
                foreach(float t in new[]{0f,.27f,.5f,.73f,1f})
                {
                    var poses=fold.Parts.Select(p=>p.FrameAt(t)).ToArray();
                    foreach(var (a,b,point) in seams)
                        gap=Mathf.Max(gap,Vector3.Distance(poses[a].Point(point),poses[b].Point(point)));
                    for(int i=0;i<poses.Length;i++)
                    {
                        var poly=fold.Parts[i].Start.Vertices;
                        for(int k=0;k<poly.Count;k++)
                        {
                            var v=poly[k];
                            var w=poly[(k+1)%poly.Count];
                            var length=Vector3.Distance(poses[i].Point(v.Point),poses[i].Point(w.Point));
                            stretch=Mathf.Max(stretch,Mathf.Abs(length-2*Vector2.Distance(v.UV,w.UV)));
                            if(previous!=null&&t==0)
                                jump=Mathf.Max(jump,Vector3.Distance(previous.Parts[i].PositionAt(v.Point,1),
                                    fold.Parts[i].PositionAt(v.Point,0)));
                        }
                    }
                }
                Assert.Less(gap,.00005f,name);
                Assert.Less(stretch,.00001f,name);
                Assert.Less(jump,.00001f,name);
                previous=fold;
                paper=sequence.Finish(fold);
            }
        }

        static Partition At(PaperSequence sequence,int index)
        {
            var paper=sequence.Begin();
            for(int i=0;i<index;i++)
                paper=sequence.Finish(sequence.Prepare(paper,i));
            return sequence.Prepare(paper,index);
        }

        [Test] public void BothPetalsReopenTheSideCreasesBeforeLiftingOnlyOneTip()
        {
            var crane=new CraneSequence();
            var roof=At(crane,16);
            Assert.That(roof.Handle.FrameAt(0).Point(roof.Step.Corner).z,
                Is.EqualTo(-.41421356f).Within(.00001f));
            foreach(int index in new[]{17,23})
            {
                var before=At(crane,index==17?11:19);
                var petal=At(crane,index);
                for(int i=0;i<petal.Parts.Count;i++)
                    foreach(var vertex in petal.Parts[i].Start.Vertices)
                        Assert.Less(Vector3.Distance(before.Parts[i].FrameAt(0).Point(vertex.Point),
                            petal.Parts[i].FrameAt(0).Point(vertex.Point)),.00001f);
                var tip=petal.Step.Corner;
                Assert.Greater(petal.Handle.FrameAt(.5f).Point(tip).y,.99f);
                Assert.Greater(petal.Handle.FrameAt(1).Point(tip).z,.99f);
                Assert.IsTrue(petal.Parts.Any(p=>p.Start.Vertices.Any(v=>
                    p.FrameAt(1).Point(v.Point).z<-.99f)));
                var shoulders=petal.Parts.Where(p=>p.Moves).SelectMany(p=>p.Start.Vertices
                    .Where(v=>Mathf.Abs(p.FrameAt(0).Point(v.Point).x)>.7f)
                    .Select(v=>p.FrameAt(1).Point(v.Point))).ToArray();
                Assert.IsNotEmpty(shoulders);
                Assert.Less(shoulders.Max(p=>p.magnitude),.00001f);
            }
        }

        [Test] public void LionPairsMatchingFoldsWithoutSkippingThePaws()
        {
            var lion=new LionSequence();
            Assert.LessOrEqual(lion.Count,38);
            Assert.AreEqual(lion.Count+" шагов",WorkshopTemplates.Lion.StepCount);
            var paper=lion.Begin();
            int paws=0;
            for(int i=0;i<lion.Count;i++)
            {
                var fold=lion.Prepare(paper,i);
                if(fold.Step.Kind==Move.Pinch)paws++;
                if(i==3||i==4||i==5)
                    foreach(int s in new[]{-1,1})
                        Assert.IsTrue(fold.Parts.Any(p=>p.Moves&&p.Start.Vertices.Average(v=>v.Point.x)*s>0));
                paper=lion.Finish(fold);
            }
            Assert.AreEqual(2,paws);
        }

        [Test] public void ManeKeepsDistinctLayersWhenThePawsComeOut()
        {
            var lion=new LionSequence();
            var fold=At(lion,27);
            Assert.AreEqual(Move.Pinch,fold.Step.Kind);
            // This ray used to hit three skins at the very same height on the forehead.
            var ray=new Vector2(.31f,.28f);
            var layers=new List<float>();
            foreach(var p in fold.Parts)
            {
                var pose=p.FrameAt(0);
                var d=new Vector3(ray.x,0,ray.y)-pose.Origin;
                var point=new Vector2(Vector3.Dot(d,pose.X),Vector3.Dot(d,pose.Z));
                if(p.Start.Contains(point))layers.Add(p.PositionAt(point,0).y);
            }
            Assert.Greater(layers.Count,4);
            layers.Sort();
            for(int i=1;i<layers.Count;i++)
                Assert.Greater(layers[i]-layers[i-1],.000002f);
        }

        [Test] public void LionUnfoldsThePrecreasesAndTucksOnlyTheConcealedTips()
        {
            var lion=new LionSequence();
            var gates=At(lion,4);
            var open=At(lion,8);
            for(int i=0;i<gates.Parts.Count;i++)
                foreach(var v in gates.Parts[i].Start.Vertices)
                    Assert.Less(Vector3.Distance(gates.Parts[i].FrameAt(0).Point(v.Point),
                        open.Parts[i].FrameAt(0).Point(v.Point)),.00001f);
            foreach(int side in new[]{-1,1})
            {
                var corners=At(lion,8);
                var pocket=At(lion,9);
                var mark=new Vector2(-side*.5f,1);
                var front=corners.Parts.First(p=>p.Start.Contains(mark));
                Assert.That(front.FrameAt(1).Point(mark).z,Is.EqualTo(.5f).Within(.00001f));
                var inner=pocket.Parts.First(p=>p.Start.Contains(mark));
                Assert.That(inner.FrameAt(1).Point(mark).x*side,Is.EqualTo(.3535534f).Within(.00001f));
                Assert.That(inner.FrameAt(1).Point(mark).z,Is.EqualTo(.6464466f).Within(.00001f));
                var narrow=At(lion,5);
                for(int i=0;i<pocket.Parts.Count;i++)
                {
                    if(narrow.Parts[i].Moves)continue;
                    var part=pocket.Parts[i];
                    Assert.IsFalse(part.Moves,"Do not point at the temporarily lifted gate");
                    foreach(var v in part.Start.Vertices)
                        Assert.Less(Vector3.Distance(part.FrameAt(0).Point(v.Point),
                            part.FrameAt(1).Point(v.Point)),.00001f);
                }
            }
        }

        [Test] public void ThinAndPawGuidesUseTheSameFrameAsTheSelectedHandle()
        {
            void Check(Partition fold,Vector3 start,Vector3 end)
            {
                var frame=fold.Handle.FrameAt(0);
                Assert.Less(Vector3.Distance(frame.Point(fold.Step.A),start),.00001f);
                Assert.Less(Vector3.Distance(frame.Point(fold.Step.B),end),.00001f);
            }
            var crane=new CraneSequence();
            foreach(int i in new[]{24,27})
                Check(At(crane,i),Vector3.back,new Vector3(-.19891237f,0,0));
            var lion=new LionSequence();
            foreach(int i in new[]{27,28})
                Check(At(lion,i),new Vector3(.29289322f,0,-.41421356f),
                    new Vector3(.29289322f,0,-.29289322f));
        }

        [Test] public void InsideReverseOpensBothCheeksAndDepressesTheTip()
        {
            var fold=At(new CraneSequence(),44);
            var grab=fold.Step.Corner;
            var middle=fold.Parts.Where(p=>p.Moves)
                .SelectMany(p=>p.Start.Vertices.Select(v=>p.FrameAt(.5f).Point(v.Point).y)).ToArray();
            Assert.Less(middle.Min(),-.015f);
            Assert.Greater(middle.Max(),.015f);
            Assert.Greater(fold.Handle.PositionAt(grab,1).x,fold.Handle.PositionAt(grab,0).x);
            Assert.Less(fold.Handle.PositionAt(grab,1).z,fold.Handle.PositionAt(grab,0).z-.03f);
            var wings=At(new CraneSequence(),45);
            var span=wings.Parts.SelectMany(p=>p.Start.Vertices.Select(v=>p.PositionAt(v.Point,1).z)).ToArray();
            Assert.Less(span.Min(),-.06f);
            Assert.Greater(span.Max(),.06f);
        }

        [Test] public void PawPullsReachDifferentInnerLayersWithoutMovingTheMane()
        {
            var lion=new LionSequence();
            foreach(int side in new[]{-1,1})
            {
                var fold=At(lion,side<0?27:28);
                var grab=fold.Step.Corner;
                Assert.That(fold.Handle.FrameAt(0).Point(grab).x,Is.EqualTo(.24264f).Within(.0001f));
                Assert.That(fold.Handle.FrameAt(1).Point(grab).x,Is.EqualTo(.34315f).Within(.0001f));
                foreach(var part in fold.Parts.Where(p=>p.Moves))
                {
                    Assert.Greater(part.Start.Vertices.Average(v=>v.Point.x)*side,0);
                    foreach(var v in part.Start.Vertices)
                        Assert.Less(part.FrameAt(0).Point(v.Point).z,-.29f);
                }
            }
            var soles=At(lion,31);
            foreach(var part in soles.Parts.Where(p=>p.Moves))
            {
                float side=Mathf.Sign(part.Start.Vertices.Average(v=>v.Point.x));
                foreach(var v in part.Start.Vertices)
                    Assert.GreaterOrEqual(side*part.FrameAt(.5f).Point(v.Point).y,-.000002f,
                        "At 90 degrees the two soles must stay on their own side of the hinge");
            }
            var stand=At(lion,lion.Count-1);
            var feet=stand.Parts.SelectMany(p=>p.Start.Vertices.Select(v=>p.PositionAt(v.Point,1))).ToArray();
            float floor=feet.Min(p=>p.y);
            foreach(int side in new[]{-1,1})
            {
                var joint=At(lion,side<0?27:28).Step.Corner;
                var paw=stand.Parts.First(p=>p.Start.Contains(joint));
                var toe=paw.PositionAt(joint,1);
                Assert.That(toe.y-floor,Is.InRange(-.00001f,.0004f),"Extracted toe must reach the ground");
                Assert.Greater(toe.x,.028f);
                Assert.Less(toe.z*side,-.009f);
            }
            Assert.IsTrue(feet.Any(p=>p.x<-.038f&&p.y>.008f),"Tail curls above and behind the rump");
            foreach(int x in new[]{1,-1})
                foreach(int z in new[]{1,-1})
                    Assert.IsTrue(feet.Any(p=>p.y<floor+.0004f&&p.x*x>.022f&&p.z*z>.009f));
        }

        [TestCase(true,5,44)]
        [TestCase(false,2,28)]
        public void ReplayKeepsInkOnBothSides(bool crane,int flip,int last)
        {
            PaperSequence sequence=crane?new CraneSequence():new LionSequence();
            var turn=At(sequence,flip);
            var mark=new Vector2(.31f,-.21f);
            var marked=turn.Parts.Single(p=>p.Start.Contains(mark));
            Assert.Greater(marked.FrameAt(0).Up.y,.99f);
            Assert.Less(marked.FrameAt(1).Up.y,-.99f);
            var pose=At(sequence,last);
            sequence.Finish(pose);
            At(sequence,last-1);
            var replay=At(sequence,last);
            for(int i=0;i<pose.Parts.Count;i++)
            {
                var before=pose.Parts[i];
                var after=replay.Parts[i];
                Assert.AreEqual(before.FrameAt(1).Up,after.FrameAt(1).Up);
                Assert.AreEqual(before.Start.FrontUp,after.Start.FrontUp);
                for(int k=0;k<before.Start.Vertices.Count;k++)
                {
                    var vertex=before.Start.Vertices[k];
                    Assert.AreEqual(vertex.UV,after.Start.Vertices[k].UV);
                    Assert.AreEqual(before.PositionAt(vertex.Point,1),after.PositionAt(vertex.Point,1));
                }
            }
        }
    }
}
