using System.Collections.Generic;
using UnityEngine;

namespace Origami.Runtime.FirstPlayable
{
    public static partial class FrogPaper
    {
        internal enum Role
        {
            Fixed, Hinge, Turn, Flip, LiftArm, Top, Inside, Outside,
            PocketBase, PocketInner, PocketOuter, PocketLip, Back, Arm, Spine, Knee, Toe
        }

        public sealed class Partition
        {
            public readonly List<Part> Parts=new List<Part>();
            public readonly Step Step;
            public Part Handle { get; private set; }

            internal Partition(Step step) { Step=step; }

            internal void Add(Face original,Face face,Role role,Step hinge,int side=1,
                System.Func<float,Frame> pose=null,Vector2 skinDepth=default)
            {
                if(face.Vertices.Count<3)return;
                var part=new Part(original,face,role,hinge,side,pose,skinDepth);
                Parts.Add(part);
                if(!part.Moves||!face.Contains(Step.Corner))return;
                // Both pocket tips start together. Keep the arrow on the right
                // one even when the left is drawn a few paper layers higher.
                if(side<0 && (Step.Kind==Move.OpenHeels||Step.Kind==Move.Pockets))return;
                if(Handle==null || face.Layer>Handle.Start.Layer)Handle=part;
            }
        }

        public sealed class Part
        {
            public readonly Face Start, End;
            public readonly bool Moves;
            internal readonly int EdgeMask;
            readonly Role role;
            readonly Step step;
            readonly int side;
            readonly System.Func<float,Frame> pose;
            readonly Vector2 skinDepth;

            internal Part(Face original,Face face,Role role,Step step,int side,System.Func<float,Frame> pose,
                Vector2 skinDepth)
            {
                Start=face;
                this.pose=pose;
                this.skinDepth=skinDepth;
                this.role=role;this.step=step;this.side=side;
                Moves=role!=Role.Fixed && role!=Role.LiftArm && role!=Role.Back && role!=Role.Arm;
                EdgeMask=ExistingEdges(original,face);
                End=pose==null ? CreateEnd() : Start;
            }

            // The ideal frame is an isometry of one piece of material. Layer
            // separation and centering for display are deliberately independent.
            public Frame FrameAt(float progress,float compression=0f)
            {
                float t=Mathf.Clamp01(progress);
                if(pose!=null)return pose(t);
                float radians=t*Mathf.PI;
                switch(role)
                {
                    case Role.Fixed:
                        return step.Kind==Move.Half ? Frame.Flat.Shift(Vector3.forward*(.5f*t)) : Frame.Flat;
                    case Role.Flip:
                        return Frame.Rotate(Vector2.zero,Vector2.right,radians);
                    case Role.Turn:
                        float c=Mathf.Cos(.5f*radians),s=Mathf.Sin(.5f*radians);
                        return new Frame(Vector3.zero,new Vector3(c,0,s),new Vector3(-s,0,c));
                    case Role.Top:
                        return Frame.Rotate(P(0,.5f),Vector2.up,radians);
                    case Role.Inside: case Role.Outside:
                        return Frame.Triangle(radians,side,role==Role.Inside);
                    case Role.LiftArm:
                        // Hold the front flap out of the way while the side
                        // panel swings underneath it, then put the flap back.
                        return Frame.Rotate(Vector2.zero,Vector2.right*side,
                            2.12f*Mathf.Sin(radians));
                    case Role.PocketBase: case Role.PocketInner:
                    case Role.PocketOuter: case Role.PocketLip:
                        return Frame.Pocket(radians,side,role);
                    case Role.Back: case Role.Arm: case Role.Spine: case Role.Knee: case Role.Toe:
                        return FrogStanding.Pose(role,side,t,compression);
                    default:
                        var fold=Frame.Rotate(step.A,step.Normal,radians);
                        return step.Kind==Move.Half?fold.Shift(Vector3.forward*(.5f*t)):fold;
                }
            }

            // Separate stacked skins along their own normal through 90 degrees.
            // At 180 degrees their order reverses, matching the next rest pose.
            public Vector3 Offset(Frame frame,float t)
            {
                if(pose!=null)return frame.Up*Mathf.Lerp(skinDepth.x,skinDepth.y,t);
                float lift=0;
                if(step.Kind!=Move.Spring)
                {
                    int parity=End.FrontUp==Start.FrontUp ? 1 : -1;
                    lift=(End.Layer-parity*Start.Layer)*(.5f-.5f*Mathf.Cos(Mathf.PI*t));
                }
                return (Start.Layer*frame.Up+lift*Vector3.up)*LayerGap
                       +Vector3.forward*(Radius*Center(step.Kind,t));
            }

            public Vector3 PositionAt(Vector2 p,float t,float compression=0)
            {
                var frame=FrameAt(t,compression);
                return frame.Point(p)*Radius+Offset(frame,t);
            }

            Face CreateEnd()
            {
                // A spring is intentionally not projected back onto the desk.
                // Its flat net remains the source for every animated compression.
                if(step.Kind==Move.Spring)return Start;
                int layer=Start.Layer;
                var region=Start.Region;
                switch(role)
                {
                    case Role.Flip:
                        // Center the outside surface of the final accordion on
                        // its hinge, so it remains closed when the spring opens.
                        int top=step.Kind==Move.FlipToFace?0:
                            step.Kind==Move.FlipToHeels||step.Kind==Move.FlipToPockets?15:1;
                        layer=top-layer;
                        break;
                    case Role.Top: layer=7-layer; region=Section.Hood; break;
                    case Role.Inside: layer=4+layer; region=Section.Hood; break;
                    case Role.Outside: layer=3-layer; break;
                    case Role.PocketBase: case Role.PocketOuter:
                        layer=15-layer; region=Section.Cuff; break;
                    case Role.PocketInner: layer=8+layer; region=Section.Cuff; break;
                    case Role.PocketLip: layer=15-layer; region=Section.Cuff; break;
                    case Role.Hinge:
                        switch(step.Kind)
                        {
                            case Move.Half: layer=1; break;
                            case Move.RightDiagonal: case Move.LeftDiagonal:
                            case Move.CrossLine: case Move.Hem:
                                layer=3-layer; break;
                            case Move.FrontRight: case Move.FrontLeft:
                                layer=15-layer; region=Section.Arm; break;
                            case Move.NarrowRight: case Move.NarrowLeft:
                                layer=7-layer; region=Section.Wing; break;
                            case Move.Heel: layer=15-layer; break;
                            case Move.HeelRight: case Move.HeelLeft: layer=31-layer; break;
                            case Move.RearRight: case Move.RearLeft:
                                layer=31-layer; region=Section.Foot; break;
                            case Move.FirstPleat: layer=1-layer; region=Section.Pleat; break;
                            default: layer=Start.OldLayer; break;
                        }
                        break;
                }
                if(step.Kind==Move.NarrowRight && (region==Section.Hood||region==Section.Arm))layer+=4;
                if((role==Role.Fixed||role==Role.LiftArm) && step.Kind!=Move.Half)
                    return layer==Start.Layer ? Start :
                        new Face(Start.Vertices,Start.FrontUp,layer,region,Start.LastMove,Start.OldLayer);

                var end=FrameAt(1);
                var vertices=new List<Vertex>(Start.Vertices.Count);
                foreach(var vertex in Start.Vertices)
                {
                    var p=end.Point(vertex.Point);
                    vertices.Add(new Vertex(P(p.x,p.z),vertex.UV));
                }
                bool front=end.Up.y>=0 ? Start.FrontUp : !Start.FrontUp;
                return new Face(vertices,front,layer,region,step.Kind,Start.Layer);
            }
        }

        // Recenter only the view; the model and material coordinates stay fixed.
        static float Center(Move move,float t)
        {
            float a=0,b=0;
            if(move>=Move.DoubleTriangle && move<=Move.Hem)
            {
                a=move==Move.DoubleTriangle?0:.25f;
                b=move==Move.Hem?0:.25f;
            }
            if(move==Move.Heel)b=-.125f;
            if(move==Move.OpenHeel)a=-.125f;
            if(move==Move.Pockets)b=-.125f;
            if(move==Move.RearRight){a=-.125f;b=-.0335f;}
            if(move>=Move.RearLeft)a=b=-.0335f;
            if(move==Move.FirstPleat)b=-.1875f;
            if(move==Move.Spring){a=-.1875f;b=-.127f;}
            return Mathf.Lerp(a,b,t);
        }

        static int ExistingEdges(Face original,Face piece)
        {
            int mask=0;
            var old=original.Vertices;
            var poly=piece.Vertices;
            for(int i=0;i<poly.Count;i++)
            {
                var p=poly[i].Point;
                var q=poly[(i+1)%poly.Count].Point;
                // The center of the outer triangle only bends temporarily
                // when making room for the shoulders; it has no permanent crease.
                if(piece.Region==Section.Hood && Mathf.Abs(p.x)+Mathf.Abs(q.x)<Epsilon)continue;
                for(int j=0;j<old.Count;j++)
                {
                    var a=old[j].Point;
                    var d=(old[(j+1)%old.Count].Point-a).normalized;
                    if(Mathf.Abs(Cross(d,p-a))>Epsilon||Mathf.Abs(Cross(d,q-a))>Epsilon)continue;
                    mask|=1<<i;
                    break;
                }
            }
            return mask;
        }

        public static Partition Prepare(List<Face> faces,int index)
        {
            var st=Recipe[index];
            var plan=new Partition(st);
            foreach(var face in faces)
            {
                void Keep()=>plan.Add(face,face,Role.Fixed,st);
                void Swing()=>plan.Add(face,face,Role.Hinge,st);
                void Split(Step line,Role minus,Role plus,int side=1)
                {
                    plan.Add(face,face.With(Clip(face.Vertices,line,false)),minus,st,side);
                    plan.Add(face,face.With(Clip(face.Vertices,line,true)),plus,st,side);
                }

                var middle=Vector2.zero;
                foreach(var v in face.Vertices)middle+=v.Point;
                middle/=face.Vertices.Count;
                int hand=middle.x<0 ? -1 : 1;
                float x=Mathf.Abs(middle.x), y=middle.y;
                bool hood=face.Region==Section.Hood||face.Region==Section.Arm;
                if(st.IsFlip){plan.Add(face,face,Role.Flip,st);continue;}
                switch(st.Kind)
                {
                    case Move.QuarterTurn:
                        plan.Add(face,face,Role.Turn,st); break;
                    case Move.OpenRight: case Move.OpenLeft: case Move.OpenCross: case Move.OpenHeel:
                        if((int)face.LastMove==index-1)Swing();else Keep();
                        break;
                    case Move.DoubleTriangle:
                        var role=y>.5f+x ? Role.Top :
                            y<.5f-x ? Role.Fixed : y>.5f ? Role.Inside : Role.Outside;
                        plan.Add(face,face,role,st,hand);
                        break;
                    case Move.FrontRight: case Move.FrontLeft:
                        if(face.Region==Section.Hood)Split(st,Role.Fixed,Role.Hinge);
                        else Keep();
                        break;
                    case Move.NarrowRight: case Move.NarrowLeft:
                        if(hood)
                        {
                            int dir=st.Kind==Move.NarrowRight?1:-1;
                            var middleLine=new Step(st.Kind,"","",Vector2.zero,Vector2.up,P(dir,0));
                            Split(middleLine,Role.Fixed,Role.LiftArm,dir);
                        }
                        else Split(st,Role.Fixed,Role.Hinge);
                        break;
                    case Move.OpenHeels:
                        if(face.LastMove==Move.HeelRight)Swing();
                        else if(face.LastMove==Move.HeelLeft)
                            plan.Add(face,face,Role.Hinge,new Step(st.Kind,"","",P(-.25f,-.25f),st.B,st.Corner),-1);
                        else Keep();
                        break;
                    case Move.Pockets:
                        if(face.Region==Section.Wing && y<-.25f)
                            plan.Add(face,face,y<x-.5f ? Role.PocketInner : Role.PocketOuter,st,hand);
                        else if(face.Region==Section.Wing)
                        {
                            var diagonal=new Step(st.Kind,"","",Vector2.zero,P(hand,-1),Vector2.down);
                            Split(diagonal,Role.Fixed,Role.PocketLip,hand);
                        }
                        else if(y<-.25f)plan.Add(face,face,Role.PocketBase,st);
                        else Keep();
                        break;
                    case Move.RearRight: case Move.RearLeft:
                        if(face.Region==Section.Cuff)Split(st,Role.Fixed,Role.Hinge);
                        else Keep();
                        break;
                    case Move.Spring:
                        if(face.Region==Section.Pleat)plan.Add(face,face,Role.Toe,st);
                        else if(hood)plan.Add(face,face,Role.Arm,st,hand);
                        else
                        {
                            const float r=FrogStanding.Bend;
                            var above=new Step(st.Kind,"","",P(-1,0),P(1,0),Vector2.up);
                            var below=new Step(st.Kind,"","",P(-1,-r),P(1,-r),Vector2.down);
                            var middleBand=Clip(Clip(face.Vertices,above,false),below,false);
                            plan.Add(face,face.With(Clip(face.Vertices,above,true)),Role.Back,st);
                            plan.Add(face,face.With(middleBand),Role.Spine,st);
                            plan.Add(face,face.With(Clip(face.Vertices,below,true)),Role.Knee,st);
                        }
                        break;
                    default:
                        Split(st,Role.Fixed,Role.Hinge);
                        break;
                }
            }
            return plan;
        }

        public static List<Face> Complete(Partition parts)
        {
            var next=new List<Face>(parts.Parts.Count);
            foreach(var part in parts.Parts)next.Add(part.End);
            return next;
        }
    }
}
