using UnityEngine;
using static Origami.Runtime.FirstPlayable.FrogPaper;

namespace Origami.Runtime.FirstPlayable
{
    public sealed class HelperSequence : PaperSequence
    {
        // Keep the upright stack distinct in the orthographic level-up camera.
        internal override float Ply=>.000018f;
        static readonly int[] Sides={-1,1};

        public HelperSequence()
        {
            Bend("Середина","Совмести правый край с левым.",Vector2.down,Vector2.up,Vector2.right);
            Open("Расправь","Раскрой лист за левый край.",Vector2.left);
            Flip(1);
            foreach(int s in Sides)
                Bend("Верхние уголки","Соедини верхние уголки в центре листа.",
                    Vector2.up,P(s,0),P(s,1));
            Together();
            int legs=Count;
            foreach(int s in Sides)
                Bend("Нижние уголки","Подтяни нижние уголки к той же точке.",
                    Vector2.down,P(s,0),P(s,-1));
            Together();

            int hem=Count;
            Bend("Подол","Подверни нижний угол под ромб.",
                P(-.53f,-.47f),P(.53f,-.47f),Vector2.down,degrees:-180);
            // The four tips meet at the centre. Pull only the exposed layer of each pocket.
            foreach(int s in Sides)
                Bend("Ножки","Потяни два нижних кончика из центра вниз.",
                    P(0,-.45f),P(s,0),Vector2.zero,p=>p.Centre.x*s<0&&p.Centre.y<0&&
                        p.poses[legs]!=null&&p.poses[hem]==null);
            Together();
            Bend("Макушка","Спрячь верхний угол за спину.",
                P(-.24f,.76f),P(.24f,.76f),Vector2.up,degrees:-180);
            scale=.78f;
            int sleeves=Count;
            foreach(int s in Sides)
                Bend("Бока","Загни боковые уголки назад.",
                    P(s*.39f,-.47f),P(s*.39f,.61f),P(s,0),degrees:-180);
            Together();
            foreach(int s in Sides)
                Bend("Рукава","Вытяни сложенные уголки из-за спины.",
                    P(s*.26f,-.35f),P(s*.26f,.35f),P(-s*.22f,0),
                    p=>p.poses[sleeves]!=null&&p.Centre.x*s<0,-180);
            Together();
            foreach(int s in Sides)
                Bend("Манжеты","Заверни кончики рукавов к себе.",
                    P(s*.65f,-.09f),P(s*.65f,.09f),P(s*.74f,0));
            Together();
            // Two opposing pleats shorten the torso and give both sleeves straight edges.
            foreach(int s in new[]{1,-1})
            {
                int crease=Count;
                float z=.095f*s;
                Bend(s>0?"Плечи":"Пояс",s>0?"Заверни верхнюю часть назад.":"Подогни нижнюю часть за спину.",
                    P(-.65f,z),P(.65f,z),P(0,s),degrees:-180);
                Bend(s>0?"Голова":"Штанины",s>0?"Выведи голову вверх по второй линии.":"Опусти обе ноги по линии сгиба.",
                    P(-.55f,-.03f*s),P(.55f,-.03f*s),P(0,-s),p=>p.poses[crease]!=null,-180);
            }
            Bend("Башмачки","Приподними острые носки до прямого угла.",
                P(-.43f,-.39f),P(.43f,-.39f),P(-.30f,-.50f),degrees:90);
            var heel=P(0,-.39f);
            Action("Поставь на ноги","Подними голову и поставь фигурку на стол.",
                P(-.43f,heel.y),P(.43f,heel.y),P(-.24f,.51f),p=>
                {
                    var start=p.frame;
                    return t=>Apply(Frame.Rotate(heel,Vector2.up,t*Mathf.PI*.5f),start)
                        .Shift(Vector3.forward*(-heel.y*t));
                });
            Ready();
        }
    }
}
