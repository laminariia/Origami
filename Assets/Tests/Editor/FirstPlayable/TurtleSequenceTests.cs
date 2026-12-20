using System.Linq;
using NUnit.Framework;
using Origami.Runtime.FirstPlayable;
using UnityEngine;

namespace Origami.Tests.FirstPlayable
{
    public sealed class TurtleSequenceTests
    {
        [Test] public void EveryDragMovesItsHandleAndKeepsThePrintedNetConnected()
        {
            var sequence=new TurtleSequence();
            var paper=sequence.Begin();
            FrogPaper.Partition previous=null;
            for(int i=0;i<sequence.Count;i++)
            {
                var fold=sequence.Prepare(paper,i);
                var handle=fold.Handle;
                var step=fold.Step;
                Assert.NotNull(handle,step.Name);
                Assert.IsTrue(handle.Moves&&handle.Start.Contains(step.Corner),step.Name);
                Assert.Greater(Vector3.Distance(handle.PositionAt(step.Corner,0),
                    handle.PositionAt(step.Corner,1)),.009f,step.Name);
                for(int j=0;j<fold.Parts.Count;j++)
                {
                    var part=fold.Parts[j];
                    var poly=part.Start.Vertices;
                    var frame=part.FrameAt(.53f);
                    for(int k=0;k<poly.Count;k++)
                    {
                        var v=poly[k];var next=poly[(k+1)%poly.Count];
                        if(previous!=null)
                            Assert.Less(Vector3.Distance(previous.Parts[j].PositionAt(v.Point,1),
                                part.PositionAt(v.Point,0)),.00001f,step.Name);
                        Assert.That(Vector3.Distance(frame.Point(v.Point),frame.Point(next.Point)),
                            Is.EqualTo(2*Vector2.Distance(v.UV,next.UV)).Within(.00001f),step.Name);
                        foreach(var neighbour in fold.Parts)
                            if(neighbour.Start.Contains(v.Point))
                                Assert.Less(Vector3.Distance(frame.Point(v.Point),neighbour.FrameAt(.53f).Point(v.Point)),
                                    .00005f,step.Name);
                    }
                }
                paper=sequence.Finish(fold);
                previous=fold;
            }
        }

        [Test] public void FinishedShellStandsOnFourFeetAndFacesTheCamera()
        {
            var sequence=new TurtleSequence();
            var paper=sequence.Begin();
            for(int i=0;i<sequence.Count-1;i++)paper=sequence.Finish(sequence.Prepare(paper,i));
            var final=sequence.Prepare(paper,sequence.Count-1);
            var vertices=final.Parts.SelectMany(p=>p.Start.Vertices.Select(v=>p.PositionAt(v.Point,1))).ToArray();
            float floor=vertices.Min(p=>p.y);
            Assert.That(vertices.Max(p=>p.y)-floor,Is.InRange(.036f,.05f));
            foreach(int x in new[]{-1,1})
                foreach(int z in new[]{-1,1})
                    Assert.IsTrue(vertices.Any(p=>p.x*x>.032f&&p.z*z>.032f&&p.y-floor<.00001f));
            Assert.IsTrue(vertices.Any(p=>p.z<-.06f&&p.y>floor+.025f),"Raised head in front");
        }
    }
}
