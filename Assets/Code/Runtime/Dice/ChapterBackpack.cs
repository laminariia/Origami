using System;
using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        readonly Piece[] pockets=new Piece[Journey.PageSize];
        int bagPage,bagPages;
        static readonly Rect BagArea=new Rect(58,219,638,480);
        static readonly Rect KitArea=new Rect(763,552,618,233);
        bool MovingGear => wardrobe && pressed.piece!=null && GearSpot(pressed) &&
            (pointer-origin).sqrMagnitude>64;

        static bool GearSpot(Spot s) => s.cmd==Cmd.Pocket || s.cmd==Cmd.Slot;

        void RefreshPack(int page,Piece reveal=null)
        {
            run.Pack();
            int last=0;
            foreach(var p in run.Backpack()) last=Math.Max(last,p.pocket+p.Card.Size-1);
            bagPages=1+last/Journey.PageSize;
            bagPage=Mathf.Clamp(reveal==null?page:reveal.pocket/Journey.PageSize,0,bagPages-1);
            Array.Clear(pockets,0,pockets.Length);
            foreach(var p in run.Backpack())
            {
                int offset=p.pocket-bagPage*Journey.PageSize;
                if (offset<0 || offset>=pockets.Length) continue;
                pockets[offset]=p;
                if (p.Card.Size==2) pockets[offset+1]=p;
            }
        }

        bool GearClick(Spot dest)
        {
            if (chosen==null || chosen==dest.piece)
            {
                chosen=chosen==null?dest.piece:null;
                return false;
            }
            bool toBag=dest.cmd==Cmd.Pocket;
            var owner=chosen.Card.Owner;
            if (!toBag && owner!=Kind.Any && owner!=run.party[selectedHero].kind)
            {
                Say("Личный предмет. Его носит только "+Book.Names[(int)owner]+".");
                return false;
            }
            if (!run.MoveGear(selectedHero,chosen,dest.id,toBag))
            {
                Say(toBag?"Обмен недоступен. Выбери пустое место или нажми «Снять».":"У героя уже есть такая вещь или она ему не подходит.");
                return false;
            }
            chosen=null;
            notice=null;
            RefreshPack(bagPage);
            Sound(2);
            return true;
        }

        void GearTile(Rect r,Piece p,bool bag,bool selected,bool hot)
        {
            if (p==null)
            {
                EmptyCell(r,hot?Gold:Fade(Cream,.75f));
                if (hot) Label(r,"+",34,Cream,strong);
                return;
            }
            var c=p.Card;
            bool personal=c.Owner!=Kind.Any;
            bool fits=!personal || c.Owner==run.party[selectedHero].kind;
            if (hot || selected) Box(Grow(r,4),selected?Gold:Cream,14);
            var color=Dye[(int)c.Owner];
            if (bag && !fits) color=Color.Lerp(color,Slate,.55f);
            Panel(r,color,11);
            Fibres(Grow(r,-4));
            float mid=r.center.y;
            if (bag)
            {
                Stamp(new Rect(r.x+8,r.y+6,26,26),c.Owner,Cream);
                Glyph(new Rect(r.center.x-20,mid-48,40,40),c.Id);
                Label(new Rect(r.x+3,mid-12,r.width-6,35),c.Name,c.Name.Length>10?16:18,Cream,strong);
                Box(new Rect(r.x+7,r.yMax-33,r.width-14,26),Fade(Ink,.60f),6);
                Label(new Rect(r.x+7,r.yMax-33,r.width-14,26),personal?Book.Names[(int)c.Owner]:"Для всех",15,Cream,strong);
            }
            else
            {
                Stamp(new Rect(r.x+10,r.y+10,28,28),c.Owner,Cream);
                Glyph(new Rect(r.xMax-46,r.y+6,37,37),c.Id);
                Label(new Rect(r.x+36,mid-45,r.width-72,40),c.Name,22,Cream,display);
                var line=new Rect(r.x+10,mid+4,r.width-20,40);
                Box(line,Cream,8);
                Label(line,c.Target+"  ·  "+c.Rule,17,Ink,strong);
            }
        }

        void GearGrid(bool bag)
        {
            int n=bag?4:2;
            var grid=bag?BagArea:KitArea;
            var f=run.party[selectedHero];
            int first=bag?bagPage*Journey.PageSize:0;
            var moving=MovingGear?pressed.piece:chosen;
            for (int cell=0;cell<n*n;cell++)
            {
                var p=bag?pockets[cell]:f.At(cell);
                var rect=Cell(grid,n,n,cell,1,10);
                Add(Grow(rect,5),bag?Cmd.Pocket:Cmd.Slot,first+cell,p);
                if (p!=null && (bag?p.pocket:p.slot)!=cell+first) continue;
                rect=Cell(grid,n,n,cell,p?.Card.Size??1,10);
                bool hot=Grow(rect,4).Contains(pointer) && (p!=null || moving!=null);
                if (moving?.Card.Size==2)
                    hot|=Grow(Cell(grid,n,n,cell&~1,2,10),5).Contains(pointer);
                GearTile(rect,p,bag,p!=null && p==moving,hot);
            }
        }

        void DrawPack()
        {
            Top("Мастерская");
            Panel(new Rect(615,35,194,54),Cream);
            Label(new Rect(615,35,194,54),"В отряде  "+run.Active+" из 3",19,Ink,strong);
            Panel(new Rect(39,134,677,661),Ink,21);
            Label(new Rect(62,147,338,61),"Рюкзак",35,Cream,display,TextAnchor.MiddleLeft);
            Label(new Rect(350,151,340,55),"Личные и общие вещи",20,Paper,strong,TextAnchor.MiddleRight);
            GearGrid(true);
            if (bagPages>1)
            {
                Button(new Rect(61,724,135,49),"Назад",Cmd.Next,-1,bagPage>0);
                Label(new Rect(232,721,284,54),"Страница "+(bagPage+1)+" из "+bagPages,19,Cream,strong);
                Button(new Rect(554,724,135,49),"Далее",Cmd.Next,1,bagPage<bagPages-1);
            }
            else Label(new Rect(69,712,616,71),Array.TrueForAll(pockets,p=>p==null)?
                "Здесь появятся снятые вещи и награды за бои.":
                "Три полоски на вещи означают, что её может взять любой герой.",18,Cream);
            Panel(new Rect(744,134,657,189),Cream,18);
            for(int i=0;i<run.party.Count;i++)
            {
                float x=755+(4-run.party.Count)*80+i*160;
                var f=run.party[i];
                var tile=new Rect(x,143,151,126);
                if (i==selectedHero) Box(tile,Gold,13);
                else if (tile.Contains(pointer)) Box(tile,Paper,13);
                Portrait(f.kind,new Rect(x+38,146,75,55));
                Label(new Rect(x+1,200,149,26),f.Name+"   "+f.level,16,Ink,strong);
                Health(f,new Rect(x+10,227,131,21));
                var xp=new Rect(x+11,252,129,9);
                Box(xp,Fade(Ink,.19f),4);
                Box(new Rect(xp.x,xp.y,f.Next==0?xp.width:xp.width*f.xp/f.Next,xp.height),Plum,4);
                Add(tile,Cmd.Hero,i);
                Button(new Rect(x+1,272,149,39),!f.Alive?"До отдыха":f.active?"В отряде":"Резерв",
                    Cmd.Toggle,i,f.Alive,f.active?Moss:Ink,16);
            }
            var hero=run.party[selectedHero];
            Panel(new Rect(745,483,656,316),Ink,18);
            Label(new Rect(765,491,348,51),hero.Name+(hero.Alive?(hero.active?"   /   В бой":"   /   Резерв"):"   /   Смята"),24,Cream,display,TextAnchor.MiddleLeft);
            string xpText=hero.Next==0?"Мастер":"Опыт  "+hero.xp+" / "+hero.Next+(hero.pendingXp>0?"   (+"+hero.pendingXp+")":"");
            Label(new Rect(1113,492,262,49),xpText,18,Cream,strong,TextAnchor.MiddleRight);
            GearGrid(false);
            var hot=Hit(pointer);
            var detail=MovingGear?pressed.piece:chosen??hot.piece;
            Panel(new Rect(745,339,656,129),Cream,17);
            if (detail==null)
            {
                string next=hero.Next>0?"Дальше откроется «"+Book.Get(Book.Lessons[(int)hero.kind][hero.level]).Name+"».":"Все приёмы открыты.";
                Label(new Rect(760,343,625,56),"Четыре места у каждого героя",26,Ink,display);
                Label(new Rect(765,396,616,59),next+" Большая вещь занимает весь столбец.",18,Ink);
            }
            else
            {
                var c=detail.Card;
                string type=c.Owner==Kind.Any?"Для всех":Book.Names[(int)c.Owner];
                Label(new Rect(763,344,478,38),c.Name+"   ·   "+type,21,Dye[(int)c.Owner],strong,TextAnchor.MiddleLeft);
                Label(new Rect(763,381,625,34),c.Target+"   /   "+c.Rule+"   /   "+c.Size+" "+(c.Size==1?"место":"места")+(c.Cost==0?"   /   Каждый ход":"   /   "+c.Cost+" "+(c.Cost==1?"кубик":"кубика")+"   /   За ход "+c.Uses),17,Ink,strong,TextAnchor.MiddleLeft);
                Label(new Rect(763,413,618,48),c.Text,19,Ink,regular,TextAnchor.MiddleLeft);
                if (chosen!=null && chosen.slot>=0)
                    Button(new Rect(1237,348,146,39),"Снять",Cmd.Store,0,true,Plum,16);
            }
            var footer=new Rect(40,818,1018,57);
            Box(footer,Cream,14);
            string hint=chosen==null?"Перетащи вещь или нажми на неё, затем на место. Пустые места сохранятся в бою.":
                chosen.slot<0 && chosen.Card.Owner!=Kind.Any && chosen.Card.Owner!=hero.kind?
                "Выбери героя «"+Book.Names[(int)chosen.Card.Owner]+"», чтобы надеть эту вещь.":
                "Выбери место. Можно поменять вещи местами. Правая кнопка отменяет выбор.";
            Label(Grow(footer,-5),hint,18,Ink,strong);
            Button(new Rect(1074,816,327,61),"Готово",Cmd.Back,0,true,Moss,23);
            if (MovingGear)
            {
                var c=pressed.piece.Card;
                var tag=new Rect(Mathf.Clamp(pointer.x-79,0,Width-158),Mathf.Clamp(pointer.y-82,0,Height-60),158,60);
                Panel(tag,Dye[(int)c.Owner],11);
                Label(tag,c.Name,17,Cream,strong);
            }
        }
    }
}
