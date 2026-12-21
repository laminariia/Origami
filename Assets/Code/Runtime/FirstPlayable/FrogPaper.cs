using System.Collections.Generic;
using UnityEngine;

namespace Origami.Runtime.FirstPlayable
{
    // One 210 mm square, measured in half-sides. Point is the current flat position.
    // UV is the original material coordinate and is never reflected or regenerated.
    public static partial class FrogPaper
    {
        public const float Radius = .105f;
        public const float LayerGap = .000145f;
        const float Epsilon = 1e-5f;

        public enum Move
        {
            Half, QuarterTurn, RightDiagonal, OpenRight, LeftDiagonal, OpenLeft,
            FlipToBack, CrossLine, OpenCross, FlipToFront, DoubleTriangle,
            FrontRight, FrontLeft, Hem, NarrowRight, NarrowLeft, Heel, OpenHeel,
            FlipToHeels, HeelRight, HeelLeft, OpenHeels, FlipToPockets, Pockets,
            RearRight, RearLeft, FlipToFace, FirstPleat, Spring, Turtle, Pinch
        }

        public readonly struct Vertex
        {
            public readonly Vector2 Point, UV;
            public Vertex(Vector2 point, Vector2 uv) { Point=point; UV=uv; }
        }

        // Sections separate the buried layers from the flaps that can be lifted.
        // Folding all polygons on one side of a line would cut through the feet.
        internal enum Section { Body, Hood, Arm, Wing, Cuff, Foot, Pleat }
        public sealed class Face
        {
            public readonly List<Vertex> Vertices;
            public readonly bool FrontUp;
            public readonly int Layer;
            internal readonly Section Region;
            internal readonly Move LastMove;
            internal readonly int OldLayer;

            internal Face(List<Vertex> vertices, bool front, int layer, Section region,
                Move last=Move.Half, int oldLayer=0)
            {
                Vertices=vertices; FrontUp=front; Layer=layer; Region=region;
                LastMove=last; OldLayer=oldLayer;
            }

            internal Face With(List<Vertex> vertices)
                => new Face(vertices,FrontUp,Layer,Region,LastMove,OldLayer);

            public bool Contains(Vector2 p)
            {
                for(int i=0;i<Vertices.Count;i++)
                {
                    var a=Vertices[i].Point;
                    var edge=Vertices[(i+1)%Vertices.Count].Point-a;
                    if(Cross(edge,p-a)*(FrontUp?1f:-1f)<-Epsilon)return false;
                }
                return true;
            }
        }

        public readonly struct Step
        {
            public readonly Move Kind;
            public readonly string Name, Instruction;
            public readonly Vector2 A, B, Corner, Normal;

            internal Step(Move kind, string name, string instruction, Vector2 a, Vector2 b, Vector2 corner)
            {
                Kind=kind; Name=name; Instruction=instruction; A=a; B=b; Corner=corner;
                var d=(b-a).normalized;
                var n=new Vector2(-d.y,d.x);
                Normal=Vector2.Dot(corner-a,n)>=0 ? n : -n;
            }
            public float Distance(Vector2 p) => Vector2.Dot(p-A,Normal);
            public Vector2 Reflect(Vector2 p) => p-2f*Distance(p)*Normal;
            public bool IsFlip => Kind==Move.FlipToBack || Kind==Move.FlipToFront ||
                Kind==Move.FlipToHeels || Kind==Move.FlipToPockets || Kind==Move.FlipToFace;
            public bool IsTurn => Kind==Move.QuarterTurn;
        }

        static Vector2 P(float x,float y) => new Vector2(x,y);
        static Step TurnOver(Move kind, string name, string text, float width, float bottom, float top)
            => new Step(kind,name,text,P(0,bottom),P(0,top),P(width,(bottom+top)*.5f));

        // The intermediate open and turn-over states are playable too. A manual
        // inspection of the reverse side never counts as one of these actions.
        public static readonly Step[] Recipe = {
            new Step(Move.Half,"Сложи квадрат пополам","Совмести верхний край с нижним.",
                P(-1,0),P(1,0),P(0,1)),
            new Step(Move.QuarterTurn,"Поверни прямоугольник","Подними правый край на четверть оборота.",
                P(0,0),P(0,0),P(1,0)),
            new Step(Move.RightDiagonal,"Первая диагональ","Опусти правый угол к левому краю.",
                P(-.5f,1),P(.5f,0),P(.5f,1)),
            new Step(Move.OpenRight,"Раскрой уголок","Верни правый угол наверх.",
                P(-.5f,1),P(.5f,0),P(-.5f,0)),
            new Step(Move.LeftDiagonal,"Вторая диагональ","Опусти левый угол к правому краю.",
                P(.5f,1),P(-.5f,0),P(-.5f,1)),
            new Step(Move.OpenLeft,"Раскрой уголок","Верни левый угол. Получится крест.",
                P(.5f,1),P(-.5f,0),P(.5f,0)),
            TurnOver(Move.FlipToBack,"Переверни лист","Переверни заготовку справа налево.",.5f,-1,1),
            new Step(Move.CrossLine,"Сгиб через центр креста","Опусти верхний край до середины листа.",
                P(-.5f,.5f),P(.5f,.5f),P(0,1)),
            new Step(Move.OpenCross,"Раскрой поперечный сгиб","Потяни край вверх по стрелке.",
                P(-.5f,.5f),P(.5f,.5f),P(0,0)),
            TurnOver(Move.FlipToFront,"Верни лист на лицевую сторону","Снова переверни лист справа налево.",.5f,-1,1),
            new Step(Move.DoubleTriangle,"Двойной треугольник","Сведи боковые складки к середине.",
                P(-.5f,.5f),P(.5f,.5f),P(.5f,.5f)),
            new Step(Move.FrontRight,"Правая передняя лапка","Загни вверх угол верхнего треугольника.",
                P(0,0),P(.305f,.195f),P(.5f,0)),
            new Step(Move.FrontLeft,"Левая передняя лапка","Загни второй угол симметрично.",
                P(0,0),P(-.305f,.195f),P(-.5f,0)),
            new Step(Move.Hem,"Подними нижний край","Доведи край до основания треугольника.",
                P(-.5f,-.5f),P(.5f,-.5f),P(0,-1)),
            new Step(Move.NarrowRight,"Правый бок","Заведи правый край под лапку к центру.",
                P(.25f,-.5f),P(.25f,.25f),P(.5f,-.5f)),
            new Step(Move.NarrowLeft,"Левый бок","Подогни левый край под вторую лапку.",
                P(-.25f,-.5f),P(-.25f,.25f),P(-.5f,-.5f)),
            new Step(Move.Heel,"Наметь сгиб для лапок","Подтяни нижний край к передним лапкам.",
                P(-.25f,-.25f),P(.25f,-.25f),P(0,-.5f)),
            new Step(Move.OpenHeel,"Раскрой сгиб","Опусти край обратно.",
                P(-.25f,-.25f),P(.25f,-.25f),P(0,0)),
            TurnOver(Move.FlipToHeels,"Переверни заготовку","Положи передние лапки вниз.",.25f,-.5f,.5f),
            new Step(Move.HeelRight,"Правый нижний угол","Подведи угол к середине сгиба.",
                P(.25f,-.25f),P(0,-.5f),P(.25f,-.5f)),
            new Step(Move.HeelLeft,"Левый нижний угол","Положи второй угол рядом с первым.",
                P(-.25f,-.25f),P(0,-.5f),P(-.25f,-.5f)),
            new Step(Move.OpenHeels,"Расправь оба уголка","Потяни уголки вниз и в стороны.",
                P(.25f,-.25f),P(0,-.5f),P(0,-.25f)),
            TurnOver(Move.FlipToPockets,"Поверни лапками вверх","Переверни лист, чтобы раскрыть карманы.",.25f,-.5f,.5f),
            new Step(Move.Pockets,"Раскрой кармашки","Вытяни уголки в стороны, поднимая низ.",
                P(-.25f,-.25f),P(.25f,-.25f),P(0,-.5f)),
            new Step(Move.RearRight,"Правая задняя лапка","Опусти выступающий правый угол.",
                P(0,0),P(.25f,-.14433757f),P(.5f,0)),
            new Step(Move.RearLeft,"Левая задняя лапка","Согни левый угол так же.",
                P(0,0),P(-.25f,-.14433757f),P(-.5f,0)),
            TurnOver(Move.FlipToFace,"Переверни лягушку","Положи лягушку лапками вниз.",.25f,-.25f,.5f),
            new Step(Move.FirstPleat,"Начни пружинку","Заверни нижний край вверх узкой полоской.",
                P(-.25f,-.125f),P(.25f,-.125f),P(0,-.25f)),
            new Step(Move.Spring,"Сложи гармошку","Загни полоску с лапками под спинку.",
                P(-.25f,0),P(.25f,0),P(0,-.125f))
        };

        public static Vector2 SheetUV(Vector2 p) => (p+Vector2.one)*.5f;
        public static Vector3 Position(Vector2 p,float y=0) => new Vector3(p.x*Radius,y,p.y*Radius);
        public static List<Face> NewSheet()
        {
            var vertices=new List<Vertex>(4);
            foreach(var p in new[]{P(-1,-1),P(1,-1),P(1,1),P(-1,1)})
                vertices.Add(new Vertex(p,SheetUV(p)));
            return new List<Face>{new Face(vertices,true,0,Section.Body)};
        }

        static float Cross(Vector2 a,Vector2 b) => a.x*b.y-b.x*a.y;
        public static float Area(List<Vertex> vertices)
        {
            float sum=0;
            for(int i=0;i<vertices.Count;i++)
                sum+=Cross(vertices[i].Point,vertices[(i+1)%vertices.Count].Point);
            return sum*.5f;
        }

        internal static List<Vertex> Clip(List<Vertex> input,Step step,bool positive)
        {
            var output=new List<Vertex>(input.Count+1);
            for(int i=0;i<input.Count;i++)
            {
                var a=input[i]; var b=input[(i+1)%input.Count];
                float da=step.Distance(a.Point), db=step.Distance(b.Point);
                if(positive ? da>=-Epsilon : da<=Epsilon) output.Add(a);
                if((da>Epsilon&&db<-Epsilon)||(db>Epsilon&&da<-Epsilon))
                {
                    float t=da/(da-db);
                    output.Add(new Vertex(Vector2.Lerp(a.Point,b.Point,t),Vector2.Lerp(a.UV,b.UV,t)));
                }
            }
            if(Mathf.Abs(Area(output))<1e-6f) output.Clear();
            return output;
        }
    }
}
