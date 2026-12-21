using System.Collections.Generic;
using UnityEngine;
using static Origami.Runtime.FirstPlayable.FrogPaper;

namespace Origami.Runtime.FirstPlayable
{
    // One die-cut net: eight gores meet at the octagonal crown. The UVs stay on
    // the original flat pattern even after a chain of hinges leaves the table.
    public sealed class TurtleSequence : IFoldSequence
    {
        internal const float Cap=.16f, Ridge=.325f, Rim=.51f, Ankle=.66f, Toe=.79f;
        internal const float Neck=.69f, Brow=.828f, Chin=.988f, Cheek=.123f;
        const float Slope=31f, Wall=66f;
        const float Octant=.41421356f; // tan(π/8)
        readonly List<Step> steps=new();
        readonly List<Face> pattern=new();
        readonly List<Hinge> hinges=new();

        sealed class Hinge
        {
            readonly Hinge parent;
            readonly int stage;
            readonly Vector2 normal;
            readonly float crease, angle;

            public Hinge(Hinge parent,int stage,Vector2 normal,float crease,float degrees)
            {
                this.parent=parent;this.stage=stage;this.normal=normal;
                this.crease=crease;angle=degrees*Mathf.Deg2Rad;
            }

            public bool Moves(int step)=>stage==step || (parent!=null&&parent.Moves(step));

            public Frame Pose(int step,float t)
            {
                var baseFrame=parent?.Pose(step,t)??Frame.Flat;
                if(step<stage)return baseFrame;
                float a=angle*(step==stage?t:1);
                var radial=baseFrame.X*normal.x+baseFrame.Z*normal.y;
                var push=(Mathf.Cos(a)-1)*radial+Mathf.Sin(a)*baseFrame.Up;
                return new Frame(baseFrame.Origin-crease*push,
                    baseFrame.X+normal.x*push,baseFrame.Z+normal.y*push);
            }
        }

        public int Count=>steps.Count;
        public List<Face> Begin()=>new List<Face>(pattern);
        public List<Face> Finish(Partition fold)=>Complete(fold);
        public float CameraScale(int index)=>index<3?.755f:.68f;

        public Partition Prepare(List<Face> faces,int index)
        {
            var plan=new Partition(steps[index]);
            for(int i=0;i<faces.Count;i++)
            {
                var hinge=hinges[i];
                var role=hinge!=null&&hinge.Moves(index)?Role.Hinge:Role.Fixed;
                plan.Add(faces[i],faces[i],role,plan.Step,pose:t=>hinge?.Pose(index,t)??Frame.Flat);
            }
            return plan;
        }

        static Vector2 Axis(int sector)
        {
            float a=sector*Mathf.PI/4;
            return new Vector2(Mathf.Sin(a),-Mathf.Cos(a));
        }

        void Panel(Hinge hinge,params Vector2[] corners)
        {
            var vertices=new List<Vertex>(corners.Length);
            foreach(var p in corners)vertices.Add(new Vertex(p,SheetUV(p)));
            if(Area(vertices)<0)vertices.Reverse();
            pattern.Add(new Face(vertices,true,0,Section.Body));
            hinges.Add(hinge);
        }

        int Fold(string name,string instruction,Vector2 a,Vector2 b,Vector2 corner)
        {
            steps.Add(new Step(Move.Turtle,name,instruction,a,b,corner));
            return steps.Count-1;
        }

        public TurtleSequence()
        {
            var cap=new Vector2[8];
            for(int i=0;i<8;i++)cap[i]=(Axis(i)+Axis(i+1))*(Cap/(1+Mathf.Cos(Mathf.PI/4)));
            Panel(null,cap);
            Shell(2,"Правый бок","Загни синюю полосу вниз по двум линиям.");
            Shell(6,"Левый бок","Так же согни полосу слева.");
            Shell(4,"Хвостик","Подогни заднюю стенку, оставив хвостик снаружи.");
            Leg(3,"Правая задняя лапка");
            Leg(5,"Левая задняя лапка");
            Leg(1,"Правая передняя лапка");
            Leg(7,"Левая передняя лапка");
            Head();
        }

        Hinge Shell(int sector,string name,string text)
        {
            var axis=Axis(sector);
            var side=new Vector2(-axis.y,axis.x);
            // The widths are measured in the finished horizontal plane. This
            // closes the octagon exactly when the two inclinations meet.
            float mid=Cap+(Ridge-Cap)*Mathf.Cos(Slope*Mathf.Deg2Rad);
            float edge=mid+(Rim-Ridge)*Mathf.Cos(Wall*Mathf.Deg2Rad);
            Vector2 P(float r,float w)=>axis*r+side*w*Octant;
            int stage=Fold(name,text,P(Cap,-Cap),P(Cap,Cap),axis*(sector==0?Brow:Rim));
            var shoulder=new Hinge(null,stage,axis,Cap,-Slope);
            var wall=new Hinge(shoulder,stage,axis,Ridge,Slope-Wall);
            Panel(shoulder,P(Cap,-Cap),P(Cap,Cap),P(Ridge,mid),P(Ridge,-mid));
            Panel(wall,P(Ridge,-mid),P(Ridge,mid),P(Rim,edge),P(Rim,-edge));
            if(sector==4)
                Panel(new Hinge(wall,stage,axis,Rim,Wall-12),
                    P(Rim,-.22f),P(Rim,.22f),axis*.70f);
            return wall;
        }

        void Leg(int sector,string name)
        {
            var axis=Axis(sector);
            var side=new Vector2(-axis.y,axis.x);
            Vector2 P(float r,float w)=>axis*r+side*w;
            var shell=Shell(sector,name,"Согни грань панциря у основания лапки.");
            var leg=new Hinge(shell,Count-1,axis,Rim,Wall-14);
            const float half=.10f;
            Panel(leg,P(Rim,-half),P(Rim,half),P(Ankle,half),P(Ankle,-half));
            int stage=Fold("Отворот лапки","Загни кончик с тремя полосками к столу.",
                P(Ankle,-half),P(Ankle,half),axis*Toe);
            foreach(int s in new[]{-1,1})
            {
                var gusset=new Hinge(leg,stage,side*s,half,-90);
                Panel(gusset,P(Rim,s*half),P(Ankle,s*half),P(Ankle+.034f,s*.187f),P(Rim+.045f,s*.173f));
            }
            var foot=new Hinge(leg,stage,axis,Ankle,-47);
            Panel(foot,P(Ankle,-half),P(Ankle,half),P(Toe,.067f),P(Toe,-.067f));
        }

        void Head()
        {
            var axis=Vector2.down;
            Vector2 P(float x,float r)=>new Vector2(x,-r);
            int right=Fold("Правая щёчка","Подогни правый клапан под голову.",
                P(Cheek,Neck),P(Cheek,Brow),P(Cheek+.14f,Brow));
            int left=Fold("Левая щёчка","Подогни второй клапан.",
                P(-Cheek,Neck),P(-Cheek,Brow),P(-Cheek-.14f,Brow));
            int face=Fold("Мордочка","Согни бумагу над глазами черепашки.",
                P(-Cheek,Brow),P(Cheek,Brow),P(0,Chin));
            var shell=Shell(0,"Подними голову","Закрой панцирь и расправь шею.");
            var neck=new Hinge(shell,Count-1,axis,Rim,Wall+57);
            var crown=new Hinge(neck,Count-1,axis,Neck,-57);
            Panel(neck,P(-.085f,Rim),P(.085f,Rim),P(Cheek,Neck),P(-Cheek,Neck));
            Panel(crown,P(-Cheek,Neck),P(Cheek,Neck),P(Cheek,Brow),P(-Cheek,Brow));
            const float temple=Cheek+.038f, jaw=.154f;
            foreach(int s in new[]{-1,1})
            {
                int stage=s>0?right:left;
                var bevel=new Hinge(crown,stage,Vector2.right*s,Cheek,-36);
                Panel(bevel,P(s*Cheek,Neck),P(s*Cheek,Brow),P(s*temple,Brow+.016f),P(s*temple,Neck+.008f));
                var cheek=new Hinge(bevel,stage,Vector2.right*s,temple,-54);
                Panel(cheek,P(s*temple,Neck+.008f),P(s*temple,Brow+.016f),
                    P(s*(temple+.107f),Brow+.094f),P(s*(temple+.107f),Neck+.033f));
            }
            Panel(new Hinge(crown,face,axis,Brow,-54),
                P(-Cheek,Brow),P(Cheek,Brow),P(jaw,Brow+.028f),P(jaw,Chin-.032f),
                P(.12f,Chin),P(-.12f,Chin),P(-jaw,Chin-.032f),P(-jaw,Brow+.028f));
        }
    }
}
