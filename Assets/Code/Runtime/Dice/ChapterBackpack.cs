using System;
using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        readonly Piece[] pockets=new Piece[Journey.PageSize];
        int bagPage,bagPages;
        const int PackRows=4, PackColumns=Journey.PageSize/PackRows;
        const float CellWidth=162, CellHeight=106, Gap=10;
        static readonly Rect BagArea=GearArea(56,190,PackColumns,PackRows);
        static readonly Rect KitArea=GearArea(1007,548,2,2);
        static Rect GearArea(float x,float y,int cols,int rows) =>
            new Rect(x,y,cols*(CellWidth+Gap)-Gap,rows*(CellHeight+Gap)-Gap);
        static Rect GearCell(bool bag,int cell,int size) =>
            Cell(bag?BagArea:KitArea,bag?PackColumns:2,bag?PackRows:2,cell,size,Gap);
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
            Sound(Cue.Equip);
            return true;
        }

        static string Owner(Card c) => c.Owner==Kind.Any?"Для всех":Book.Names[(int)c.Owner];

        void GearTile(Rect r,Piece p,bool selected,bool hot)
        {
            if (p==null)
            {
                EmptyCell(r,hot?Gold:Fade(Cream,.44f));
                if (hot) Label(r,"+",34,Cream,strong);
                return;
            }
            var c=p.Card;
            bool fits=run.page==Page.Upgrade || c.Owner==Kind.Any || c.Owner==run.party[selectedHero].kind;
            if (hot || selected) Box(Grow(r,4),selected?Gold:Cream,14);
            bool done=run.page==Page.Upgrade && p.plus;
            var color=done?Slate:Dye[(int)c.Owner];
            Panel(r,fits?color:Color.Lerp(color,Slate,.48f),11);
            Fibres(Grow(r,-4));
            Stamp(new Rect(r.x+8,r.y+4,24,24),c.Owner,Paper);
            if (done || c.Owner!=Kind.Any)
                Label(new Rect(r.x+36,r.y+4,r.width-44,24),done?"Улучшено":Owner(c),15,Paper,strong,TextAnchor.MiddleLeft);

            float edge=c.Size==2?64:40;
            float mid=r.center.y-4;
            Glyph(new Rect(r.center.x-edge/2,mid-edge/2,edge,edge),c.Id);
            var title=new Rect(r.x+6,mid+edge/2,r.width-12,28);
            int size=19;
            while (size>14 && WordWidth(c.Name,size)>title.width-4) size--;
            Label(title,c.Name,size,Cream,strong);
        }

        void GearGrid(bool bag)
        {
            int first=bag?bagPage*Journey.PageSize:0;
            var moving=MovingGear?pressed.piece:chosen;
            for (int cell=0;cell<(bag?pockets.Length:4);cell++)
            {
                var p=bag?pockets[cell]:run.party[selectedHero].At(cell);
                Add(Grow(GearCell(bag,cell,1),Gap/2),bag?Cmd.Pocket:Cmd.Slot,first+cell,p);
                if (p!=null && (bag?p.pocket:p.slot)!=cell+first) continue;
                var rect=GearCell(bag,cell,p?.Card.Size??1);
                bool hot=Grow(rect,Gap/2).Contains(pointer) && (p!=null || moving!=null);
                if (moving?.Card.Size==2)
                    hot=Grow(GearCell(bag,cell&~1,2),Gap/2).Contains(pointer);
                if (MovingGear && p==moving) EmptyCell(rect,Gold);
                else GearTile(rect,p,p!=null && p==moving,hot);
            }
        }

        void HeroTabs(float y,bool toggle)
        {
            for (int i=0;i<run.party.Count;i++)
            {
                float x=47+(4-run.party.Count)*110+i*220;
                var f=run.party[i];
                var tile=new Rect(x,y,208,65);
                if (i==selectedHero && (wardrobe || !pressBag)) Box(tile,Gold,12);
                else if (tile.Contains(pointer)) Box(tile,Paper,12);
                Portrait(f.kind,new Rect(x+3,y+4,68,57));
                Label(new Rect(x+69,y,137,28),f.Name+"   "+f.level,16,Ink,strong);
                Health(f,new Rect(x+75,y+29,122,21));
                var xp=new Rect(x+76,y+54,120,6);
                Box(xp,Fade(Ink,.19f),3);
                Box(new Rect(xp.x,xp.y,f.Next==0?xp.width:xp.width*f.xp/f.Next,xp.height),Plum,3);
                Add(tile,Cmd.Hero,i);
                if (toggle) Button(new Rect(x,y+69,208,33),!f.Alive?"До отдыха":f.active?"В отряде":"Резерв",
                    Cmd.Toggle,i,f.Alive,size:16);
            }
        }

        void BagArrows(float end,float y)
        {
            Button(new Rect(end-352,y,105,38),"Назад",Cmd.Next,-1,bagPage>0,size:17);
            Label(new Rect(end-242,y,130,38),(bagPage+1)+" / "+bagPages,19,Cream,strong);
            Button(new Rect(end-105,y,105,38),"Далее",Cmd.Next,1,bagPage<bagPages-1,size:17);
        }

        void DrawPack()
        {
            Top("Мастерская");
            if (run.HasTurtlePlan) Button(new Rect(315,38,241,48),"Чертёж черепахи",Cmd.Plan,size:18);
            Panel(new Rect(33,122,896,544),Ink,21);
            Label(new Rect(56,129,310,55),"Рюкзак",34,Cream,display,TextAnchor.MiddleLeft);
            if (bagPages>1) BagArrows(BagArea.xMax,135);
            else
            {
                Stamp(new Rect(702,144,24,24),Kind.Any,Paper);
                Label(new Rect(734,136,172,40),"Для всех героев",19,Paper,strong,TextAnchor.MiddleLeft);
            }
            GearGrid(true);
            Panel(new Rect(33,678,896,119),Cream,18);
            HeroTabs(686,true);
            var hero=run.party[selectedHero];
            Panel(new Rect(947,482,454,315),Ink,18);
            string state=hero.Alive?(hero.active?"В отряде":"Резерв"):"Смята";
            Label(new Rect(968,489,287,49),hero.Name+"  ·  "+state,23,Cream,display,TextAnchor.MiddleLeft);
            if (chosen!=null && chosen.slot>=0)
                Button(new Rect(1253,493,127,37),"Снять",Cmd.Store,size:17);
            else
            {
                string xp=hero.Next==0?"Мастер":"Опыт  "+hero.xp+" / "+hero.Next;
                Label(new Rect(1248,489,131,49),xp,17,Paper,strong,TextAnchor.MiddleRight);
            }
            GearGrid(false);

            var hot=Hit(pointer);
            var detail=MovingGear?pressed.piece:chosen??hot.piece;
            for (int i=0;detail==null && i<4;i++) detail=hero.At(i);
            if (detail==null) detail=Array.Find(pockets,p=>p!=null);
            if (detail!=null)
            {
                var c=detail.Card;
                float h=c.Size==2?298:210;
                var face=new Rect(1007,274-h/2,334,h);
                CardFace(face,c);
                CardLegend(new Rect(face.x,face.yMax+9,face.width,36),c);
            }
            else
            {
                Panel(new Rect(971,210,405,132),Cream);
                Label(new Rect(986,219,375,114),"Здесь будут снятые вещи, находки и покупки.",22,Ink,strong);
            }
            var footer=new Rect(33,818,1018,57);
            Box(footer,Cream,14);
            string hint=chosen==null?"Нажми на вещь для осмотра. Перетащи в пустую ячейку или на другую вещь.":
                chosen.slot<0 && chosen.Card.Owner!=Kind.Any && chosen.Card.Owner!=hero.kind?
                "Выбери героя «"+Owner(chosen.Card)+"», чтобы надеть эту вещь.":
                "Выбери ячейку или нажми правую кнопку мыши для отмены.";
            bool overSlot=MovingGear && GearSpot(hot) && hot.piece!=pressed.piece;
            int drop=overSlot?run.DropCell(selectedHero,pressed.piece,hot.id,hot.cmd==Cmd.Pocket):-1;
            bool canDrop=drop>=0;
            if (overSlot)
                hint=!canDrop?"Обмен недоступен. Проверь владельца и дубликаты.":
                    hot.piece==null?"Отпусти, чтобы поставить вещь.":"Отпусти, чтобы поменять вещи местами.";
            if (hot.cmd==Cmd.Hero)
            {
                var f=run.party[hot.id];
                hint=f.Name+"   ·   "+(f.Next==0?"Все приёмы открыты":"Опыт "+f.xp+" / "+f.Next+
                    (f.pendingXp>0?" (+"+f.pendingXp+")":"")+"   ·   Дальше откроется «"+Book.Get(Book.Lessons[(int)f.kind][f.level]).Name+"»");
            }
            Label(Grow(footer,-5),hint,18,Ink,strong);
            Button(new Rect(1074,816,327,61),"Готово",Cmd.Back,size:23);
            if (MovingGear)
            {
                var p=pressed.piece;
                bool bag=pressed.cmd==Cmd.Pocket;
                var r=GearCell(bag,bag?p.pocket%Journey.PageSize:p.slot,p.Card.Size);
                r.position+=pointer-origin;
                if (canDrop) r=GearCell(hot.cmd==Cmd.Pocket,drop%Journey.PageSize,p.Card.Size);
                if (overSlot && !canDrop) Box(Grow(r,5),Red,14);
                GearTile(r,p,!overSlot || canDrop,false);
            }
        }
    }
}
