using UnityEngine;
using static Origami.Runtime.FirstPlayable.FrogPaper;

namespace Origami.Runtime.FirstPlayable
{
    // Traditional bird base. T is the closed corner, D is the shoulder of a petal.
    public sealed class CraneSequence : PaperSequence
    {
        const float S=.70710678f, D=.41421356f;
        static readonly Vector2 T=P(0,D), Bottom=P(0,-1);
        const float Belt=0;

        public CraneSequence()
        {
            Action("Положи ромбом","Поверни квадрат углом к себе.",Vector2.zero,Vector2.zero,
                P(1,1),p=>t=>Turn(Mathf.PI*.25f*t),Move.QuarterTurn);
            const float wide=2*S;
            Bend("Диагональ","Подтяни дальний угол к ближнему.",P(-wide,0),P(wide,0),P(0,wide));
            Open("Расправь ромб","Верни дальний угол на место.",P(0,-wide));
            Bend("Вторая диагональ","Совмести правый угол с левым.",P(0,-wide),P(0,wide),P(wide,0));
            Open("Расправь ромб","Раскрой лист до конца.",P(-wide,0));
            Flip(wide);
            Bend("Поперёк листа","Совмести два параллельных края.",P(-S,S),P(S,-S),P(S,S));
            Open("Раскрой","Оставь на листе тонкую линию.",P(-S,-S));
            Bend("Крест","Совмести другую пару краёв.",P(S,S),P(-S,-S),P(-S,S));
            Open("Раскрой","Нужны все четыре линии.",P(S,-S));
            Collapse();
            scale=.78f;
            Petal(1);
            Flip(S);
            Petal(-1);
            scale=.85f;
            Thin(-1);
            Flip(D);
            Thin(1);
            Pages();
            Head();
            FinishWings();
            Ready();
        }

        static int Side(Panel p)=>p.Centre.x+p.Centre.y<0?1:-1;
        static int Hand(Panel p)=>p.Centre.x<p.Centre.y?1:-1;
        static bool Outside(Panel p)=>p.Centre.x*p.Centre.y>0;

        void Collapse()
        {
            Action("Двойной квадрат","Опусти верхний угол. Боковые уйдут между слоями.",
                Vector2.left,Vector2.right,P(0,2*S),p=>
            {
                int side=Side(p),hand=Hand(p);
                bool main=Outside(p);
                return t=>
                {
                    float a=t*Mathf.PI*.5f,c=Mathf.Cos(a),s=Mathf.Sin(a);
                    var x=new Vector3(S,S*s*c*(1-side),-S*(c*c+side*s*s));
                    var z=new Vector3(-S,x.y,x.z);
                    if(!main)
                    {
                        var tip=2*S/(1+s*s)*new Vector3(hand*c*c,-2*s*c,-2*s*s);
                        if(hand*side>0)z=x-hand*tip;
                        else x=z+hand*tip;
                    }
                    return new Frame(Vector3.forward*(D*t),-x,-z);
                };
            });
        }

        void Petal(int side)
        {
            bool Top(Panel p)=>Side(p)==side;
            void Edge(int hand)
            {
                Bend(hand<0?"Левый край":"Правый край","Подведи край верхнего слоя к оси.",
                    Bottom,P(hand*D,Belt),P(hand*S,D-S),Top);
            }
            int left=Count;
            Edge(-1);Edge(1);
            if(side==1)
                Bend("Наметь основание","Опусти верхушку по линии над клапанами.",
                    P(-D,Belt),P(D,Belt),T);
            Open("Раскрой справа","Отведи правый клапан от середины.",Vector2.zero,left+1,side!=1);
            Open("Раскрой слева","Верни левый угол на место.",Vector2.zero,left,side!=1);
            if(side==1)
            {
                Open("Расправь верхушку","Подними верхушку, освободи оба края лепестка.",P(0,-D),left+2);
                foreach(var p in panels)p.depths[Count]=p.depths[left];
            }
            Divide(P(-D,0),P(D,0),p=>Top(p)&&Outside(p));
            Action(side>0?"Первый лепесток":"База «Птица»",
                "Подними нижний угол верхнего слоя. Веди края к середине.",P(-D,0),P(D,0),Bottom,p=>
            {
                if(!Top(p))return null;
                bool outer=Outside(p);
                bool edge=p.poses[left]!=null||p.poses[left+1]!=null;
                if(!edge&&(!outer||p.At.y>=0))return null;
                if(outer)p.group=side*2;
                float hand=p.At.x<0?-1:1;
                var start=p.frame;
                return t=>
                {
                    float angle=Mathf.PI*t;
                    if(!edge)return Apply(Frame.Rotate(Vector2.zero,Vector2.down,angle),start);
                    // The layers share a shoulder and a moving side corner. The two
                    // free ends stay one unit from that corner while only one rises.
                    float c=Mathf.Cos(.5f*angle),s=Mathf.Sin(.5f*angle);
                    float dx=D*(c*c-D*D)/(c*c+D*D);
                    float q=2*D*D*c/(c*c+D*D);
                    var rim=new Vector3(hand*dx,q*s,-q*c);
                    var end=outer?new Vector3(-hand*D,Mathf.Sin(angle),-Mathf.Cos(angle)):
                        new Vector3(-hand*D,0,-1);
                    var shoulder=P(hand*D,0);
                    var face=Pin(shoulder,Bottom-shoulder,P(hand*S,D-S)-shoulder,end,rim);
                    return Apply(face,start);
                };
            });
        }

        void Thin(int side)
        {
            foreach(int hand in new[]{-1,1})
                Bend(hand<0?"Сузь слева":"Сузь справа","Подведи наружный край к середине.",
                    Bottom,P(hand*.19891237f,Belt),P(hand*D,Belt),p=>Side(p)==side);
        }

        void Pages()
        {
            void Page(int side)
            {
                Bend("Перелистни","Перекинь только правый верхний слой влево.",
                    Bottom,P(0,Belt+1),P(.26f,Belt),p=>Side(p)==side);
            }
            Divide(P(-.2f,0),P(.2f,0),p=>!Outside(p));
            foreach(var p in panels)if(!Outside(p)&&p.At.y<0)p.group=Hand(p);
            Page(1);
            Flip(.27f);
            Page(-1);
            foreach(int hand in new[]{1,-1})
            {
                Bend(hand>0?"Вверх за хвост":"Подними шею","Подними свободный нижний конец между крыльями.",
                    P(-.2f,Belt),P(.2f,Belt),Bottom,p=>Hand(p)==hand&&!Outside(p));
                if(hand==1)Flip(.27f);
            }
            foreach(int hand in new[]{-1,1})
            {
                Bend("Прикрой крыло","Прижми правую створку поверх кончика.",
                    P(0,0),P(0,1),P(.26f,0),p=>Hand(p)==hand);
                if(hand<0)Flip(.27f);
            }
            Swivel(1,-1,.37f);
            Swivel(-1,1,.29f);
        }

        void Swivel(int hand,int sign,float slope)
        {
            bool Tip(Panel p)=>p.group==hand;
            Bend(sign<0?"Отведи хвост":"Отведи шею","Выведи тонкий угол из-под крыла по косой.",
                P(0,0),P(sign*.21f,.21f*slope),P(0,1),Tip,-180);
            Bend("Расправь","Верни конец вверх, оставив складку у основания.",
                P(0,0),P(sign*.3f,0),P(sign*.55f,-.8f),Tip);
        }

        void Head()
        {
            const float slope=.29f;
            var tip=P(2*slope,1-slope*slope)/(1+slope*slope);
            var hinge=tip*.7f;
            var edge=hinge+P(.12f,.026f);
            bool Neck(Panel p)=>p.group==-1;
            Bend("Сгиб у клюва","Отметь короткую косую линию у кончика шеи.",hinge,edge,tip,Neck,-180);
            Open("Расправь клюв","Верни кончик наверх.",P(.77f,.46f));
            var line=new Step(Move.Turtle,"","",hinge,edge,tip);
            var beak=line.Reflect(tip);
            var opening=new Step(Move.Turtle,"","",hinge,beak,tip);
            Divide(hinge,beak,Neck);
            Action("Обратный сгиб","Разведи щёчки и утопи вершину между ними.",hinge,edge,tip,p=>
            {
                if(!Neck(p)||opening.Distance(p.At)<=0)return null;
                var start=p.frame;
                bool end=line.Distance(p.At)>0;
                int side=Side(p);
                return t=>
                {
                    // Open both cheeks about the future beak. The shared ridge has equal
                    // projections on both lips, so it travels in their bisector plane.
                    float angle=side*Mathf.PI*Mathf.Min(t,1-t);
                    var cheek=Frame.Rotate(hinge,opening.Normal,angle);
                    if(!end)return Apply(cheek,start);
                    var b=(edge-hinge).normalized;
                    var lip=cheek.X*b.x+cheek.Z*b.y;
                    var axis=(beak-hinge).normalized;
                    var centre=Point(lip).normalized;
                    var ridge=t<.5f?2*Vector2.Dot(centre,axis)*centre-axis:axis;
                    var source=(tip-hinge).normalized;
                    float cosine=Vector2.Dot(source,b);
                    var cross=(new Vector3(ridge.x,0,ridge.y)-cosine*lip).normalized;
                    var x=lip*b.x-cross*b.y;
                    var z=lip*b.y+cross*b.x;
                    var pivot=new Vector3(hinge.x,0,hinge.y);
                    return Apply(new Frame(pivot-x*hinge.x-z*hinge.y,x,z),start);
                };
            },Move.Pinch);
        }

        void FinishWings()
        {
            Divide(P(-.2f,.37f),P(.2f,.37f),p=>Mathf.Abs(p.group)==2);
            Action("Раскрой крылья","Потяни широкие концы врозь, приподними птицу.",P(-.2f,.37f),P(.2f,.37f),P(0,1),p=>
            {
                var start=p.frame;
                int side=p.At.y>.37f?p.group:0;
                return t=>
                {
                    var q=start;
                    if(Mathf.Abs(side)==2)
                        q=Apply(Frame.Rotate(P(0,.37f),Vector2.up,side*36*t*Mathf.Deg2Rad),q);
                    return Apply(Frame.Rotate(Vector2.zero,Vector2.up,t*Mathf.PI*.5f),q);
                };
            });
        }
    }
}
