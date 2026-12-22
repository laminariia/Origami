using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        bool pressBag;
        Texture2D bookbinder;

        void OpenPress()
        {
            if (!bookbinder) bookbinder=Resources.Load<Texture2D>("Bookbinder");
            RefreshPack(0);
            SetPressView(false);
            if (chosen!=null) return;
            foreach (var p in run.Backpack())
                if (!p.plus)
                {
                    RefreshPack(0,p);
                    SetPressView(true);
                    return;
                }
            int next=run.party.FindIndex(f=>f.kit.Exists(p=>!p.plus && p.slot>=0));
            if (next>=0) { selectedHero=next; SetPressView(false); }
        }

        void SetPressView(bool bag)
        {
            pressBag=bag;
            chosen=null;
            for (int i=0;i<(bag?pockets.Length:4);i++)
            {
                var p=bag?pockets[i]:run.party[selectedHero].At(i);
                if (p!=null && !p.plus) { chosen=p;break; }
            }
        }

        void PressGrid()
        {
            int rows=pressBag?PackRows:2;
            int cols=pressBag?PackColumns:2;
            int offset=pressBag?bagPage*Journey.PageSize:0;
            float w=cols*144-Gap;
            var grid=new Rect(1035-w/2,pressBag?156:424,w,rows*(CellHeight+Gap)-Gap);
            var frame=new Rect(grid.x-20,grid.y-64,w+40,grid.height+84);
            Panel(frame,Ink,19);
            string title=pressBag?"Рюкзак":run.party[selectedHero].Name;
            Label(new Rect(grid.x,frame.y,grid.width,64),title,29,Cream,display,
                pressBag?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter);
            if (pressBag && bagPages>1) BagArrows(grid.xMax,frame.y+13);
            for (int i=0;i<cols*rows;i++)
            {
                var p=pressBag?pockets[i]:run.party[selectedHero].At(i);
                if (p!=null && (pressBag?p.pocket:p.slot)!=i+offset) continue;
                var r=Cell(grid,cols,rows,i,p?.Card.Size??1,Gap);
                bool available=p!=null && !p.plus;
                if (available) Add(r,Cmd.Inspect,i+offset,p);
                GearTile(r,p,available && p==chosen,available && r.Contains(pointer));
            }
        }

        static string Advice(Card c,Card next)
        {
            if (next.Size<c.Size) return "Сложу вдвое. Ещё одна вещь поместится!";
            if (next.Uses>c.Uses) return "Сможешь сыграть дважды за ход.";
            if (next.Charge<c.Charge) return "Для заряда хватит "+next.Charge+" очков.";
            if (next.Need!=c.Need)
            {
                if (next.Cost==2) return "Подойдут любые два кубика.";
                if (next.Need==Need.Any) return "Подойдёт любой кубик.";
                return next.Need==Need.Low?"Подойдут единица, двойка и тройка.":"Хватит и двойки. Можно выше.";
            }
            return c.Id switch {
                Item.Hop => "Подкручу пружинку. Прыжок ударит сильнее.",
                Item.Wrench => "Утяжелю ключ. Каждый удар станет на единицу сильнее.",
                Item.Bolt => "Заточу резьбу. Болтик нанесёт 6 урона.",
                Item.WindUp => "Подтяну пружину. Завод даст 3 щита.",
                Item.Spring => "Добавлю ещё единицу силы.",
                Item.Patch => "И подлечит, и сгиб расправит.",
                Item.Fan => "На шестёрке все враги получат сгиб.",
                Item.Roar => "Раненый Лев ударит ещё сильнее.",
                Item.Claw => "Лев потеряет всего одно здоровье.",
                Item.Bandage => "Скотч вернёт ещё единицу здоровья.",
                Item.Star => "Искра ударит на единицу сильнее.",
                Item.Shell or Item.Canopy or Item.Foil => "Усилю щит на единицу.",
                _ => "Вот что получится."
            };
        }

        void Comparison()
        {
            if (chosen==null) return;
            var a=chosen.Card;
            var b=Book.Get(a.Id,true);
            float center=pressBag?344:184;
            float width=pressBag?271:336;
            float left=pressBag?32:661;
            float right=pressBag?360:1073;
            void Show(float x,Card c)
            {
                float height=c.Size==2?320:172;
                CardFace(new Rect(x,center-height/2,width,height),c,compare:true);
            }
            Show(left,a);
            Show(right,b);
            var p=new Vector2((left+width+right)/2,center);
            Comic.Arrow(new Rect(p.x-27,p.y-19,54,38),-4,Gold);
        }

        Rect PressSpeech => new Rect(32,pressBag?32:116,599,136);

        void DrawPress()
        {
            Box(new Rect(-2000,-2000,5440,4900),Fade(Ink,.21f));
            var speech=PressSpeech;
            Comic.Paint(new Rect(speech.x+153,speech.yMax-16,68,61),Comic.Mark.Tail,Ink);
            Comic.Paint(new Rect(speech.x+157,speech.yMax-16,55,53),Comic.Mark.Tail,Cream);
            Panel(speech,Cream);
            Label(new Rect(56,speech.y+12,360,48),"Пресс мастера Бобра",29,Ink,display,TextAnchor.MiddleLeft);
            Label(new Rect(424,speech.y+12,183,48),"Одно улучшение",18,Slate,strong,TextAnchor.MiddleRight);
            string line=chosen!=null?Advice(chosen.Card,Book.Get(chosen.id,true)):
                pressBag?"Тут всё готово. Заглянем в оснащение?":"Загляни в рюкзак или выбери другого героя.";
            Label(new Rect(56,speech.y+60,551,60),line,22,Ink,regular,TextAnchor.MiddleLeft);
            Comparison();
            var art=pressBag?new Rect(145,520,372,248):new Rect(8,344,636,424);
            if (bookbinder) GUI.DrawTexture(art,bookbinder,ScaleMode.StretchToFill,true);
            PressGrid();
            Button(new Rect(661,684,336,64),"Улучшить",Cmd.Improve,active:chosen!=null,size:24);
            Button(new Rect(1073,684,336,64),pressBag?"Оснащение":"Рюкзак",Cmd.PressView,size:23);
            Panel(new Rect(32,775,1376,99),Cream,18);
            HeroTabs(792,false);
            Wallet(1080,795);
            Button(new Rect(1108,796,113,55),"Пауза",Cmd.Pause,size:17);
            Button(new Rect(1236,796,151,55),"Выйти",Cmd.Pack,size:19);
        }
    }
}
