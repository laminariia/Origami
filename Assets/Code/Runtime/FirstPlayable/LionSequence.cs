using UnityEngine;
using static Origami.Runtime.FirstPlayable.FrogPaper;

namespace Origami.Runtime.FirstPlayable
{
    // Sébastien Limet's lion. Coordinates are fractions of a half-sheet.
    public sealed class LionSequence : PaperSequence
    {
        const float K=.20710678f, Shoulder=.29289322f, Diagonal=.70710678f;
        static readonly int[] Both={-1,1};

        public LionSequence()
        {
            Bend("Середина","Совмести правый край с левым.",Vector2.down,Vector2.up,Vector2.right);
            Open("Расправь","Открой лист. Оставь метку посередине.",Vector2.left);
            Flip(1);
            foreach(int s in Both)
                Bend("Две створки","Сведи оба края к середине одним движением.",
                    P(.5f*s,-1),P(.5f*s,1),P(s,0));
            Together();
            scale=.91f;
            int first=Count;
            foreach(int end in new[]{1,-1})
                foreach(int s in Both)
                    Bend("Четыре уголка","Веди уголок к шву. Остальные сложатся вместе с ним.",
                        P(0,end),P(.5f*s,.5f*end),P(.5f*s,end));
            Together(4);
            foreach(int s in Both)
                Bend("Вторая риска","Сложи верхние треугольники пополам.",P(0,1),P(K*s,.5f),P(0,.5f),
                    p=>p.poses[first]!=null&&p.Centre.y>0&&p.Centre.x*s<0);
            Together();
            Open("Раскрой вершину","Распусти две верхние складки.",P(-.35355339f,.64644661f));
            Open("Раскрой углы","Расправь четыре уголка до прямоугольника.",P(0,.5f),first);
            Tuck(first,false);
            Tuck(first,true);
            Spread();
            Body();
            FaceAndFeet();
            Tail();
            Stand();
            Ready();
        }

        static bool Gate(Panel p)=>Mathf.Abs(p.Centre.x)>.5f;

        // Open a gate to reverse the two shared tips between its layers. On the
        // second pass only the short edge concealed inside the top pocket is reversed.
        void Tuck(int first,bool narrow)
        {
            var grab=narrow?P(0,.5f):P(-.5f,1);
            string title=narrow?"Внутренние края":"Углы внутрь";
            string hint=narrow?"Подверни скрытые края по второй намётке.":
                "Приоткрой створки. Вдави углы по диагоналям.";
            Action(title,hint,Vector2.up,P(narrow?-K:-.5f,.5f),grab,p=>
            {
                int side=p.Centre.x>0?-1:1;
                bool gate=Gate(p);
                int end=p.poses[first]==null?0:p.Centre.y>0?1:-1;
                if(!gate&&end==0)return null;
                var start=p.frame;
                bool inner=narrow&&p.poses[first+1]!=null;
                var hinge=P(.5f*side,.5f*end);
                return t=>
                {
                    float angle=2*Mathf.PI*Mathf.Min(t,1-t);
                    var door=Frame.Rotate(hinge,Vector2.left*side,angle);
                    if(end==0)return Apply(door,start);

                    var pivot=Frame.Flat.Point(hinge);
                    var lip=P(0,end)-hinge;
                    var front=door.Point(P(0,end))-pivot;
                    var back=Frame.Flat.Point(P(0,end))-pivot;
                    var tip=Vector3.forward*(.5f*end);
                    if(narrow||t>.5f)tip=Reverse(tip,front+back);
                    var crease=gate?front:back;
                    var cornerTip=narrow?P(-side*.5f,0):P(0,end*.5f);
                    var pose=Pin(hinge,lip,cornerTip,crease,tip);
                    if(inner&&t>.5f)
                    {
                        // B is the endpoint of the second crease on the already
                        // reversed ridge. Its short free edge folds between two lips.
                        var b=P(side*K,.5f);
                        var ridge=pose.Point(b)-pivot;
                        var edge=Reverse(tip-ridge,front+back-2*ridge);
                        pose=Pin(b,Vector2.up-b,Vector2.left*side,crease-ridge,edge)
                            .Shift(pivot+ridge-Frame.Flat.Point(b));
                    }
                    return Apply(pose,start);
                };
            });
            // The door opens flat at halfway, so lift alone cannot rank its
            // contents. Place both reversed edges *inside* their own pocket.
            foreach(var p in panels)
            {
                int level=p.poses[first]==null?5:narrow&&p.poses[first+1]!=null?1:3;
                p.depths[Count]=Gate(p)==(p.frame.Up.y>0)?level:-level;
            }
        }

        static Vector3 Reverse(Vector3 edge,Vector3 bisector)
        {
            var axis=bisector.normalized;
            return 2*Vector3.Dot(edge,axis)*axis-edge;
        }

        void Spread()
        {
            foreach(int s in Both)
                Bend("Раскрой гриву","Разведи края верхних створок в стороны.",
                    P(0,Shoulder),P(.35355339f*s,.64644661f),Vector2.up,p=>Gate(p)&&p.At.x*s>0);
            Together();
            foreach(var p in panels)if(p.poses[Count-1]!=null)p.group=3;
            Divide(P(-.5f,-.5f),P(.5f,-.5f),Gate);
            foreach(var p in panels)if(Gate(p)&&p.At.y<-.5f)p.group=1;
            Bend("Подними уголки","Подтяни два нижних кончика к середине.",
                P(-.5f,-.5f),P(.5f,-.5f),Vector2.down,p=>p.group==1);
            Flip(.7f);
            foreach(int s in Both)
                Bend("Сузь корпус","Сведи нижние края к середине.",
                    P(0,-1),P(.5f*s,K),P(.5f*s,-.5f),p=>p.group!=3);
            Together();
            foreach(var p in panels)if(p.poses[Count-1]!=null)p.group=0;
            Flip(.7f);
            foreach(int s in Both)
                Bend("Задние лапы","Разведи короткие кончики в стороны.",
                    P(0,-.5f),P(s*Shoulder,-Shoulder),Vector2.zero,p=>p.group==1&&p.At.x*s>0);
            Together();
        }

        void Body()
        {
            Divide(Vector2.left,Vector2.right);
            foreach(var p in panels)if(p.At.y>0&&p.group!=3)p.group=2;
            Bend("Сложи гриву","Совмести верхний угол с нижним.",Vector2.left,Vector2.right,Vector2.up);
            Bend("Нос","Заверни только самый конец, открой светлую полоску.",
                P(-.08f,-.92f),P(.08f,-.92f),Vector2.down,p=>p.group>=2);
            Bend("Соедини бока","Сложи льва пополам вдоль шва.",Vector2.down,Vector2.zero,P(-Diagonal,-Shoulder),null,-180);
            Bend("Заячье ухо","Уведи морду влево, оставь туловище справа.",
                P(0,-Shoulder),P(2*K,0),P(0,-.92f),p=>p.group>=2);
            var corner=P(0,-Shoulder);
            var axis=P(-.5f,.5f-Shoulder);
            var nose=P(-.592f,-.084f);
            Bend("Наметь нос","Подтяни мордочку к ближней складке.",corner,axis,nose,p=>p.group>=2);
            Open("Освободи нос","Раскрой только сгиб на мордочке.",P(-.21f,.30f));
            Bend("Спрячь складку","Введи кончик внутрь вдоль намеченной линии.",corner,axis,nose,p=>p.group>=2,-180);
            BothSides("Щёки","Переложи оба острых края к морде.",
                corner,P(-.2154822f,.15829125f),P(.236f,.374f),p=>p.group==3,-180);
            Action("Поверни","Поверни на четверть по часовой стрелке, мордой вправо.",Vector2.zero,Vector2.zero,Vector2.down,p=>
            {
                var start=p.frame;
                return t=>Apply(Turn(-Mathf.PI*.5f*t),start).Shift(Vector3.right*(t*Shoulder));
            },Move.QuarterTurn);
        }

        // After closing the spine the same crease runs in opposite directions
        // on the two faces. Pull the near flap and the far one mirrors it.
        void BothSides(string title,string hint,Vector2 a,Vector2 b,Vector2 grab,System.Predicate<Panel> only=null,float degrees=180)
        {
            foreach(int s in Both)
                Bend(title,hint,a,b,grab,p=>p.Centre.x*s>0&&(only==null||only(p)),s*degrees);
            Together();
        }

        void FaceAndFeet()
        {
            BothSides("Верх гривы","Подверни обе вершины назад, не трогай нос.",
                P(.14f,.38f),P(.42f,.38f),P(.225f,.667f),p=>p.group==3);
            BothSides("Скругли край","Подогни маленькие углы у затылка.",
                P(.15f,.31f),P(.21f,.38f),P(.14f,.38f),p=>p.group==3);

            var heel=P(Shoulder,-2*K);
            foreach(int s in Both)
            {
                var joint=P(.5f*s,-.01471863f);
                Bend(s<0?"Ближняя лапа":"Дальняя лапа","Подцепи край под гривой. Выведи его вправо.",
                    heel,P(Shoulder,-Shoulder),P(.24264f,-.343146f),
                    p=>p.paper.Contains(joint),-180*s,Move.Pinch);
            }
            BothSides("Низ гривы","Подверни выступы вдоль края гривы.",
                heel,P(.54044f,.0286f),P(.443f,-.248f));
            BothSides("Задние ступни","Заверни задние уголки вперёд вдоль стола.",
                P(-.254f,-2*K),P(-.30f,-.20f),P(-.374f,-.471f),p=>p.group==1);
            // The common axis passes through the tip exposed by the previous
            // fold. Rounding it to -.38 makes opposing plies cross at 90°.
            var toe=P(.32711035f,-.3341814f);
            BothSides("Подошвы","Подверни острые концы до нижнего края лап.",
                toe-P(.64f,.0896f),toe,heel);
        }

        void Tail()
        {
            var hip=P(-K,0);
            Bend("Карман хвоста","Раздави задний карман и опусти остриё.",
                hip,P(-.5f,-.196f),P(-Diagonal,0),p=>p.group==0);
            foreach(var p in panels)if(p.poses[Count-1]!=null)p.group=4;
            Bend("Лепесток хвоста","Подними длинный кончик за спиной.",
                P(-.398f,-.129f),P(-.2f,-.168f),P(-.398f,-.462f),p=>p.group==4);
            foreach(var p in panels)if(p.poses[Count-1]!=null)p.group=5;
            Bend("Сузь хвост","Сведи длинный край к оси хвоста.",
                P(-.271f,.179f),P(-.332f,-.139f),P(-.398f,-.129f));
            Bend("Кисточка","Загни кончик влево, назад за спину.",
                P(-.30f,.022f),P(-.36f,.094f),P(-.271f,.179f),p=>p.group==5,154);
        }

        void Stand()
        {
            var a=P(-.42f,-.2288f);
            var b=P(.39f,-.1154f);
            Divide(a,b,p=>p.group<4);
            var normal=P(-.2154822f,.45118446f).normalized;
            Action("Поставь льва","Раздвинь обе пары лап, распуши гриву.",a,b,P(Shoulder,-2*K),p=>
            {
                var start=p.frame;
                int side=p.Centre.x<0?-1:1;
                bool legs=p.group<4&&p.At.y<.14f*p.At.x-.17f;
                bool cheek=p.group==3;
                return t=>
                {
                    var q=start;
                    if(legs)q=Apply(Frame.Rotate(a,P(.14f,-1).normalized,side*28*Mathf.Deg2Rad*t),start);
                    else if(cheek)q=Apply(Frame.Rotate(Vector2.zero,normal,-side*22*Mathf.Deg2Rad*t),start);
                    q=Apply(Turn(-Mathf.Atan(.14f)*t),q);
                    return Apply(Frame.Rotate(Vector2.zero,Vector2.up,t*Mathf.PI*.5f),q);
                };
            });
        }
    }
}
