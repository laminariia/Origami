using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        enum Sign { None, Shield, Crease, Blot, Power, Weak, Heal, Die }

        static readonly string[] SignNames = { "", "Щит", "Сгиб", "Клякса", "Сила", "Слабость", "Лечение", "Значение кубика" };
        static Color SignColor(Sign sign) => sign switch
        {
            Sign.Shield => new Color32(148,230,255,255),
            Sign.Crease => new Color32(255,214,124,255),
            Sign.Blot => new Color32(234,197,255,255),
            Sign.Power => new Color32(172,250,195,255),
            Sign.Weak => new Color32(255,176,139,255),
            Sign.Heal => new Color32(255,179,187,255),
            _ => Cream
        };

        static Sign WordSign(string word) => word switch
        {
            "щит" or "Щит" => Sign.Shield,
            "сгиб" or "Сгиб" or "сгибу" => Sign.Crease,
            "Клякса" or "кляксу" or "кляксы" => Sign.Blot,
            "Сила" or "сила" => Sign.Power,
            "слабость" or "Слабость" => Sign.Weak,
            "Лечение" => Sign.Heal,
            "□" => Sign.Die,
            _ => Sign.None
        };

        // Keep the same silhouette on a small counter and inside a sentence.
        static void SignIcon(Rect r,Sign sign)
        {
            var c=SignColor(sign);
            float u=r.width/20;
            Vector2 At(float x,float y) => r.position+new Vector2(x,y)*u;
            void Stroke(float x,float y,float a,float b) => Line(At(x,y),At(a,b),3*u,c);
            void Diamond(float x,float y,float width)
            {
                var old=GUI.matrix;
                Pivot(At(x,y),45);
                Box(new Rect(At(x-width/2,y-width/2),Vector2.one*(u*width)),c,u);
                GUI.matrix=old;
            }
            switch (sign)
            {
                case Sign.Shield:
                    Diamond(10,11,11);
                    Box(new Rect(At(2,2),new Vector2(16,10)*u),c,2*u);
                    Line(At(10,5),At(10,14),2*u,Fade(Ink,.45f));break;
                case Sign.Crease:
                    Stroke(2,14,7,5);Stroke(7,5,12,15);Stroke(12,15,18,6);break;
                case Sign.Blot:
                    Diamond(10,8,10);
                    Marker(At(10,12),7*u,c);
                    Marker(At(7,13),1.6f*u,Cream);break;
                case Sign.Power:
                case Sign.Weak:
                    float dir=sign==Sign.Power?1:-1;
                    for (int i=-4;i<=4;i+=8)
                    {
                        float y=10+i;
                        Stroke(3,y+dir*2.5f,10,y-dir*2.5f);
                        Stroke(17,y+dir*2.5f,10,y-dir*2.5f);
                    }
                    break;
                case Sign.Heal:
                    Marker(At(6,7),5*u,c); Marker(At(14,7),5*u,c);
                    Diamond(10,11,12);break;
                case Sign.Die:
                    for (int j=0;j<3;j++)
                    {
                        float a=1+j*6.5f;
                        Box(new Rect(At(a,1),new Vector2(4.5f,2)*u),c);
                        Box(new Rect(At(a,17),new Vector2(4.5f,2)*u),c);
                        Box(new Rect(At(1,a),new Vector2(2,4.5f)*u),c);
                        Box(new Rect(At(17,a),new Vector2(2,4.5f)*u),c);
                    }
                    break;
            }
        }

        Sign tip;
        int tipValue,markOwner;
        Rect tipAnchor;
        void InspectSign(Rect area,Sign sign,int value=0,bool onHero=false)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Probe) printed.Add((area,sign,value,onHero));
#endif
            if (!area.Contains(pointer) || Dragging || MovingGear || pause || confirm || manual) return;
            markOwner=0;
            tip=sign;
            tipValue=value;
            tipAnchor=area;
        }

        void Flags(Figure f,Rect row)
        {
            int count=(f.shield>0?1:0)+(f.crease>0?1:0)+(f.blot>0?1:0)+(f.power>0?1:0)+(f.weak>0?1:0);
            if (count==0) return;
            float w=Mathf.Min(55,row.width/count);
            var chip=new Rect(row.center.x-w*count/2,row.y,w,row.height);
            void Show(Sign sign,int value)
            {
                if (value==0) return;
                var area=Grow(chip,-1);
                Comic.Paint(area,Comic.Mark.Cut,Ink);
                SignIcon(new Rect(chip.center.x-20,chip.center.y-10,20,20),sign);
                Label(new Rect(chip.center.x,chip.y,w/2,chip.height),value.ToString(),16,Cream,strong);
                InspectSign(chip,sign,value,Figure.IsHero(f.kind));
                if(sign==Sign.Crease&&chip.Contains(pointer))markOwner=f.creaseOwner;
                if (chip.Contains(pointer)) Box(new Rect(chip.x+5,chip.yMax-3,w-10,3),SignColor(sign),1);
                chip.x+=w;
            }
            Show(Sign.Shield,f.shield);
            Show(Sign.Crease,f.crease);
            Show(Sign.Blot,f.blot);
            Show(Sign.Power,f.power);
            Show(Sign.Weak,f.weak);
        }

        void DrawTip()
        {
            string body=tip switch
            {
                Sign.Shield => "Поглощает урон от ударов. Остаток исчезает в начале своего хода. Предел 10.",
                Sign.Crease => "Следующий удар по фигурке нанесёт на 2 урона больше и снимет сгиб. Второй сгиб не усилит первый.",
                Sign.Blot => (tipValue>0?"В начале хода нанесёт "+tipValue+" урона":"В начале хода наносит урон по числу клякс")+
                    " сквозь щит. Затем снимается 1 клякса. Предел 4.",
                Sign.Power => (tipValue>0?"Следующий удар получит +"+tipValue+" урона.":"Усиливает следующий удар.")+
                    " При атаке по группе даёт +1 по каждой цели. Предел 4.",
                Sign.Weak => "Следующая атака нанесёт на 2 урона меньше. Слабость проходит после удара или в конце своего хода.",
                Sign.Heal => "Восстанавливает здоровье до максимума. Смятую фигурку вернёт отдых или письмо.",
                _ => "Вместо квадрата подставь число на кубике. Пустое гнездо принимает любую грань."
            };
            if(tip==Sign.Crease&&InFight&&markOwner>0&&markOwner<=Field.heroes.Length)
            {
                var source=Field.heroes[markOwner-1];
                body="Сгиб от «"+source.Name+"». Следующий удар нанесёт на 2 урона больше.";
                if((source.stickers&Sticker.Thread)!=0)
                    body+=!source.Alive?" Герой смят. Нить не сработает.":source.threadUsed?" Нить уже сработала.":
                        source.power>=4?" У владельца Нити уже 4 силы.":" Удар союзника даёт владельцу Нити +1 силы, до 4.";
            }
            var box=new Rect(Mathf.Clamp(tipAnchor.center.x-203,12,Width-418),tipAnchor.yMax+10,406,142);
            if (wardrobe)
            {
                box.x=KitArea.x-box.width-18;
                box.center=new Vector2(box.center.x,tipAnchor.center.y);
            }
            else if (run.page==Page.Upgrade) box=PressSpeech;
            else if (ShowingShop) box=new Rect(52,40,826,126);
            else if (!InFight) box.y=199;
            else
            {
                // The user can park dice anywhere, including both sides of the hint.
                bool Clear(Rect area)
                {
                    if(tipAnchor.Overlaps(area)) return false;
                    foreach(var s in spots) if(s.rect.Overlaps(area)) return false;
                    return true;
                }
                box=new Rect(23,83,702,88);
                if(!Clear(box)) box=new Rect(787,576,616,88);
                if(!Clear(box)) box.y=686;
                if(!Clear(box)) box=new Rect(747,12,666,66);
                if(!Clear(box)) return;
            }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Probe && (tipAnchor.Overlaps(box) || InFight && spots.Exists(s=>s.rect.Overlaps(box))))
                throw new System.InvalidOperationException("Tooltip obscures input "+tip);
#endif
            Comic.Paint(Grow(box,5),Comic.Mark.Sheet,SignColor(tip));
            Panel(box,Ink,15);
            if(InFight)
            {
                SignIcon(new Rect(box.x+15,box.center.y-13,26,26),tip);
                Label(new Rect(box.x+49,box.y,115,box.height),SignNames[(int)tip]+(tipValue>0?"  "+tipValue:""),
                    17,SignColor(tip),strong,TextAnchor.MiddleLeft);
                Label(new Rect(box.x+168,box.y+3,box.width-180,box.height-6),body,box.height<80?16:17,Cream,regular,TextAnchor.MiddleLeft);
                return;
            }
            SignIcon(new Rect(box.x+17,box.y+13,26,26),tip);
            Label(new Rect(box.x+53,box.y+7,box.width-65,38),SignNames[(int)tip]+(tipValue>0?"  "+tipValue:""),
                23,SignColor(tip),strong,TextAnchor.MiddleLeft);
            Label(new Rect(box.x+18,box.y+43,box.width-36,box.height-50),body,box.width<400?17:18,Cream,regular,TextAnchor.UpperLeft);
        }
    }
}
