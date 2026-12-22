using System;
using System.Collections.Generic;
using UnityEngine;
using static Origami.Runtime.FirstPlayable.FrogPaper;

namespace Origami.Runtime.FirstPlayable
{
    // Cut the mesh along creases in the current pose, keeping the sheet's original coordinates.
    // A vertex created by a late crease inherits the full motion of its parent panel.
    public abstract class PaperSequence : IFoldSequence
    {
        internal virtual float Ply=>.000003f;

        protected sealed class Panel
        {
            public Face paper;
            public Frame frame=Frame.Flat;
            public int group;
            public readonly List<Func<float,Frame>> poses=new();
            public readonly List<Face> outlines=new();
            public readonly List<int> depths=new(){0};
            public int order;

            public Panel(Face face) { paper=face; }

            public static Vector2 Local(Frame frame,Vector2 world)
            {
                var d=new Vector3(world.x,0,world.y)-frame.Origin;
                return new Vector2(Vector3.Dot(d,frame.X),Vector3.Dot(d,frame.Z));
            }

            public Vector2 Centre
            {
                get
                {
                    var p=Vector2.zero;
                    foreach(var v in paper.Vertices)p+=v.Point;
                    return p/paper.Vertices.Count;
                }
            }

            public Vector2 At => Point(frame.Point(Centre));
        }

        static readonly Face Uncreased=NewSheet()[0];
        protected readonly List<Panel> panels=new(){new Panel(Uncreased)};
        readonly List<Step> steps=new();
        readonly List<float> scales=new();
        protected float scale=1;
        public int Count=>steps.Count;
        public string[] Hints {get; private set;}
        protected void Ready()
        {
            // Later cuts may leave a shared UV corner on several different panels.
            // Partition.Add picks the first moving child at this corner. Convert the
            // world-space hinge into that child's coordinates only after all cuts.
            for(int i=0;i<steps.Count;i++)
            {
                var step=steps[i];
                var child=panels.Find(p=>p.poses[i]!=null&&p.paper.Contains(step.Corner));
                var frame=child.poses[i](0);
                steps[i]=new Step(step.Kind,step.Name,step.Instruction,Panel.Local(frame,step.A),
                    Panel.Local(frame,step.B),step.Corner);
            }
            Hints=steps.ConvertAll(s=>s.Instruction).ToArray();
        }
        public float CameraScale(int index)=>scales[Mathf.Min(index,Count-1)];
        public List<Face> Begin()=>panels.ConvertAll(p=>p.paper);
        public List<Face> Finish(Partition fold)=>Complete(fold);

        public Partition Prepare(List<Face> faces,int index)
        {
            var plan=new Partition(steps[index]);
            for(int i=0;i<faces.Count;i++)
            {
                var panel=panels[i];
                var motion=panel.poses[index];
                var role=motion==null?Role.Fixed:Role.Hinge;
                if(motion==null)
                {
                    int j=index-1;
                    while(j>=0&&panel.poses[j]==null)j--;
                    var pose=j<0?Frame.Flat:panel.poses[j](1);
                    motion=_=>pose;
                }
                else
                {
                    // A lip lifted for access returns to its starting pose.
                    // Animate it without advertising it as a handle or target.
                    var from=motion(0);
                    var to=motion(1);
                    if(from.Origin==to.Origin&&from.X==to.X&&from.Z==to.Z)role=Role.LiftArm;
                }
                // The rest of the future mesh must not leave creases on untouched paper.
                var outline=index==0?Uncreased:panel.outlines[index-1];
                var skin=P(panel.depths[index],panel.depths[index+1])*(Ply*.5f);
                plan.Add(outline,faces[i],role,plan.Step,pose:motion,skinDepth:skin);
            }
            return plan;
        }

        protected static Vector2 P(float x,float y)=>new Vector2(x,y);
        protected static Vector2 Point(Vector3 v)=>new Vector2(v.x,v.z);

        protected static Frame Apply(Frame outer,Frame inner)
        {
            Vector3 Direction(Vector3 v)=>outer.X*v.x+outer.Up*v.y+outer.Z*v.z;
            return new Frame(outer.Origin+Direction(inner.Origin),Direction(inner.X),Direction(inner.Z));
        }

        protected static Frame Turn(float radians)
        {
            float c=Mathf.Cos(radians),s=Mathf.Sin(radians);
            return new Frame(Vector3.zero,new Vector3(c,0,s),new Vector3(-s,0,c));
        }

        // A flat pose is inverted independently for each layer, including the back of a flap.
        protected void Divide(Vector2 a,Vector2 b,Predicate<Panel> only=null)
        {
            for(int i=panels.Count-1;i>=0;i--)
            {
                var panel=panels[i];
                if(only!=null&&!only(panel))continue;
                var line=new Step(Move.Turtle,"","",Panel.Local(panel.frame,a),Panel.Local(panel.frame,b),Panel.Local(panel.frame,a));
                var poly=panel.paper.Vertices;
                var plus=Clip(poly,line,true);
                if(plus.Count==0)continue;
                var minus=Clip(poly,line,false);
                if(minus.Count==0)continue;
                var next=new Panel(panel.paper.With(plus)){frame=panel.frame,group=panel.group};
                next.poses.AddRange(panel.poses);
                next.outlines.AddRange(panel.outlines);
                next.depths.Clear();
                next.depths.AddRange(panel.depths);
                panels.Add(next);
                panel.paper=panel.paper.With(minus);
            }
        }

        protected void Action(string title,string hint,Vector2 a,Vector2 b,Vector2 grab,
            Func<Panel,Func<float,Frame>> motion,Move kind=Move.Turtle)
        {
            float best=float.MaxValue;
            var step=default(Step);
            foreach(var p in panels)
            {
                var pose=motion(p);
                p.poses.Add(pose);
                p.outlines.Add(p.paper);
                p.order=p.depths[Count];
                if(pose==null)continue;
                foreach(var v in p.paper.Vertices)
                {
                    var origin=p.frame.Point(v.Point);
                    float distance=(Point(origin)-grab).sqrMagnitude;
                    if(distance>=best||(pose(1).Point(v.Point)-origin).sqrMagnitude<.0001f)continue;
                    best=distance;
                    step=new Step(kind,title,hint,a,b,v.Point);
                }
                p.frame=pose(1);
            }
            if(best==float.MaxValue)throw new InvalidOperationException(title);
            OrderLayers(step);
            steps.Add(step);
            scales.Add(scale);
        }

        // Separate coplanar faces for rendering only. Turning over a stack reverses its
        // order. A flap passing over the sheet lands above, one passing under lands below.
        void OrderLayers(Step step)
        {
            var ranks=new List<int>();
            foreach(var p in panels)
            {
                var pose=p.poses[Count];
                if(Mathf.Abs(p.frame.Up.y)<.999f)
                {
                    // The standing pose keeps the spacing of the last flat pose.
                    foreach(var q in panels)q.depths.Add(q.depths[Count]);
                    return;
                }
                if(p.frame.Up.y<0)p.order=-p.order;
                if(pose!=null&&!step.IsFlip&&!step.IsTurn)
                {
                    float lift=pose(.5f).Point(p.Centre).y;
                    if(Mathf.Abs(lift)>.00001f)p.order+=lift<0?-1024:1024;
                }
                if(!ranks.Contains(p.order))ranks.Add(p.order);
            }
            ranks.Sort();
            foreach(var p in panels)
            {
                int depth=2*ranks.IndexOf(p.order)+1-ranks.Count;
                p.depths.Add(p.frame.Up.y<0?-depth:depth);
            }
        }

        protected void Bend(string title,string hint,Vector2 a,Vector2 b,Vector2 grab,
            Predicate<Panel> only=null,float degrees=180,Move kind=Move.Turtle)
        {
            Divide(a,b,only);
            var line=new Step(Move.Turtle,title,hint,a,b,grab);
            Action(title,hint,a,b,grab,p=>
            {
                if((only!=null&&!only(p))||line.Distance(p.At)<=0)return null;
                var start=p.frame;
                return t=>Apply(Frame.Rotate(a,line.Normal,degrees*Mathf.Deg2Rad*t),start);
            },kind);
        }

        // Independent creases can share a drag. Use the first handle and show
        // every moving flap in the preview. Undo restores the whole gesture.
        protected void Together(int count=2)
        {
            int first=Count-count;
            foreach(var p in panels)
            {
                for(int i=first+1;i<Count;i++)
                {
                    if(p.poses[i]==null)continue;
                    if(p.poses[first]!=null)throw new InvalidOperationException(steps[first].Name);
                    p.poses[first]=p.poses[i];
                }
                p.poses.RemoveRange(first+1,count-1);
                p.outlines.RemoveRange(first,count-1);
                p.depths.RemoveRange(first+1,count-1);
            }
            steps.RemoveRange(first+1,count-1);
            scales.RemoveRange(first+1,count-1);
        }

        // Undo a pre-crease without moving unrelated parts of the sheet. Each panel keeps
        // its own trajectory, so reopening does not mistakenly pick another layer.
        protected void Open(string title,string hint,Vector2 grab,int crease=-1,bool restoreStack=true)
        {
            if(crease<0)crease=Count-1;
            var step=steps[crease];
            Action(title,hint,step.A,step.B,grab,p=>
            {
                var fold=p.poses[crease];
                return fold==null?null:t=>fold(1-t);
            });
            if(restoreStack)foreach(var p in panels)p.depths[Count]=p.depths[crease];
        }

        // Two non-collinear rays on a rigid panel determine its pose relative to
        // the pinned corner. Orthogonalise to remove accumulated round-off.
        protected static Frame Pin(Vector2 pivot,Vector2 a,Vector2 b,Vector3 toA,Vector3 toB)
        {
            var u=a.normalized;
            var v=(b-u*Vector2.Dot(b,u)).normalized;
            var x=toA.normalized;
            var y=(toB-x*Vector3.Dot(toB,x)).normalized;
            var right=x*u.x+y*v.x;
            var forward=x*u.y+y*v.y;
            return new Frame(new Vector3(pivot.x,0,pivot.y)-right*pivot.x-forward*pivot.y,right,forward);
        }

        protected void Flip(float width)
        {
            Action("На оборот","Перекинь заготовку справа налево.",Vector2.down,Vector2.up,P(width,0),p=>
            {
                var start=p.frame;
                return t=>Apply(Frame.Rotate(Vector2.zero,Vector2.right,Mathf.PI*t),start);
            },Move.FlipToBack);
        }
    }
}
