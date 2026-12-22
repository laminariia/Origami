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
            if(hot||selected)
            {
                Comic.Paint(Grow(r,5),Comic.Mark.Sheet,selected?Gold:Comic.Mint);
                Comic.Paint(Offset(Grow(r,2),-4,0),Comic.Mark.Banner,Comic.Pink);
            }
            bool done=run.page==Page.Upgrade && p.plus;
            var color=done?Slate:Dye[(int)c.Owner];
            Panel(r,fits?color:Color.Lerp(color,Slate,.48f),11);
            Fibres(Grow(r,-4));
            Stamp(new Rect(r.x+8,r.y+4,24,24),c.Owner,Paper);
            if (done || c.Owner!=Kind.Any)
                Label(new Rect(r.x+36,r.y+4,r.width-44,24),done?"Улучшено":Owner(c),15,Paper,strong,TextAnchor.MiddleLeft);

            float edge=c.Size==2?64:40;
            float mid=r.center.y-4;
            var matrix=GUI.matrix;
            if(hot||selected)Comic.Turn(new Vector2(r.center.x,mid),-6,hot?1.18f:1.09f);
            Glyph(new Rect(r.center.x-edge/2,mid-edge/2,edge,edge),c.Id);
            GUI.matrix=matrix;
            var title=new Rect(r.x+6,mid+edge/2,r.width-12,28);
            int size=19;
            while (size>14 && WordWidth(c.Name,size)>title.width-4) size--;
            Label(title,c.Name,size,Cream,strong);
        }

        void GearGrid(bool bag,bool empty=false)
        {
            int first=bag?bagPage*Journey.PageSize:0;
            var moving=MovingGear?pressed.piece:chosen;
            for (int cell=0;cell<(bag?pockets.Length:4);cell++)
            {
                var p=bag?pockets[cell]:run.party[selectedHero].At(cell);
                Add(Grow(GearCell(bag,cell,1),Gap/2),bag?Cmd.Pocket:Cmd.Slot,first+cell,p);
                if (empty || p!=null && (bag?p.pocket:p.slot)!=cell+first) continue;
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
            float pitch=Mathf.Min(220,880f/run.party.Count);
            float width=pitch-12;
            for (int i=0;i<run.party.Count;i++)
            {
                float x=487+(i-run.party.Count*.5f)*pitch;
                var f=run.party[i];
                var tile=new Rect(x,y,width,65);
                bool selected=i==selectedHero&&(wardrobe||!pressBag);
                bool hot=tile.Contains(pointer);
                float age=hoverFX.Age(tile,hot);
                if(selected||hot)
                {
                    if(hot)Comic.Paint(Offset(tile,3,2),Comic.Mark.Banner,Comic.Pink);
                    Comic.Plate(tile,hot?Gold:Comic.Accent(f.kind),2);
                    Comic.Paint(new Rect(x+3,y+1,74,59),Comic.Mark.Halftone,Fade(Ink,.52f));
                }
                var badge=new Rect(x+4,y+6,63,51);
                var matrix=GUI.matrix;
                if(selected||hot)Comic.Turn(badge.center,-3,1.08f*Comic.Pop(Mathf.Min(ViewTime-focusAt,age)+.055f));
                Avatar(badge,f.kind,selected||hot);
                GUI.matrix=matrix;
                Label(new Rect(x+69,y,width-78,26),f.Name+"   "+f.level,16,Ink,strong);
                Health(f,new Rect(x+75,y+27,width-87,21));
                Comic.Gauge(new Rect(x+75,y+52,width-87,8),f.Next==0?1:(float)f.xp/f.Next,Comic.Grape);
                Add(tile,Cmd.Hero,i);
                if (toggle) Button(new Rect(x,y+69,width,33),!f.Alive?"До отдыха":f.active?"В отряде":"Резерв",
                    Cmd.Toggle,i,f.Alive,size:16);
            }
        }

        void BagArrows(float end,float y)
        {
            Button(new Rect(end-314,y,63,38),"‹",Cmd.Next,-1,bagPage>0,size:17);
            Label(new Rect(end-242,y,130,38),(bagPage+1)+" / "+bagPages,19,Cream,strong);
            Button(new Rect(end-101,y,63,38),"›",Cmd.Next,1,bagPage<bagPages-1,size:17);
        }

        void WorkshopLink(Rect r,Cmd cmd,string text)
        {
            bool over=Hovered(r);
            Add(r,cmd);
            var box=hoverFX.Button(r,true,cmd==Cmd.Desk,over,over&&pressed.cmd==cmd,ornament:false);
            var badge=new Rect(box.x+22,box.center.y-22,46,43);
            if(cmd==Cmd.Collection)Comic.Journal(badge);
            else
            {
                Comic.Paint(Grow(badge,3),Comic.Mark.Crane,Ink);
                Comic.Paint(badge,Comic.Mark.Crane,Comic.Pink);
                Comic.Paint(badge,Comic.Mark.Fold,Ink);
                Comic.Paint(Grow(badge,-4),Comic.Mark.Fold,Cream);
            }
            Label(new Rect(box.x+76,box.y,box.width-135,box.height),text,23,Ink,display,TextAnchor.MiddleLeft);
            Comic.Arrow(new Rect(box.xMax-(over?54:60),box.center.y-14,38,28),-6,over?Comic.Mint:Gold);
        }

        void DrawPack()
        {
            Wallet(1400,31);
            Comic.Plate(new Rect(978,31,264,57),Ink);
            Label(new Rect(980,31,255,57),"В отряде   "+run.Active+" / 3",21,Cream,strong);
            Panel(new Rect(33,122,896,544),Ink,21);
            Label(new Rect(56,129,310,55),"Рюкзак",34,Cream,display,TextAnchor.MiddleLeft);
            if (bagPages>1) BagArrows(BagArea.xMax,135);
            else
            {
                Stamp(new Rect(702,144,24,24),Kind.Any,Paper);
                Label(new Rect(734,136,172,40),"Для всех героев",19,Paper,strong,TextAnchor.MiddleLeft);
            }
            var hero=run.party[selectedHero];
            bool empty=bagPages==1&&Array.TrueForAll(pockets,p=>p==null)&&!MovingGear&&chosen==null;
            GearGrid(true,empty);
            if(empty)
            {
                var accent=Comic.Accent(hero.kind);
                Comic.Paint(new Rect(130,219,708,393),Comic.Mark.Speed,Fade(accent,.24f));
                Comic.Paint(new Rect(297,201,363,308),Comic.Mark.Burst,Ink);
                Comic.Paint(new Rect(310,213,335,283),Comic.Mark.Burst,accent);
                var matrix=GUI.matrix;
                Comic.Turn(new Vector2(477,350),-5,Comic.Pop(ViewTime-focusAt+.03f));
                Avatar(new Rect(391,272,171,150),hero.kind,true);
                GUI.matrix=matrix;
                Comic.Plate(new Rect(202,473,555,102),Ink,3,Comic.Mark.Banner);
                Label(new Rect(213,481,531,40),"Рюкзак пуст",26,accent,display);
                Label(new Rect(213,520,531,38),"Сюда попадут снятые вещи, находки и покупки",18,Cream,strong);
            }
            Panel(new Rect(33,678,896,119),Cream,18);
            HeroTabs(686,true);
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
            var footer=new Rect(33,31,896,57);
            Panel(footer,Ink);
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
            Label(Grow(footer,-7),hint,18,Cream,strong);
            if(run.CanFold)
            {
                WorkshopLink(new Rect(35,816,435,61),Cmd.Collection,"Все оригами");
                WorkshopLink(new Rect(493,816,435,61),Cmd.Desk,"Режим сборки");
            }
            else if(!run.tabletop&&run.page==Page.Map)
                WorkshopLink(new Rect(36,816,434,61),Cmd.Desk,"Режим сборки");
            Button(new Rect(1074,816,327,61),"Готово",Cmd.Back,size:23);
            if (MovingGear)
            {
                var p=pressed.piece;
                bool bag=pressed.cmd==Cmd.Pocket;
                var r=GearCell(bag,bag?p.pocket%Journey.PageSize:p.slot,p.Card.Size);
                r.position+=pointer-origin;
                if (canDrop) r=GearCell(hot.cmd==Cmd.Pocket,drop%Journey.PageSize,p.Card.Size);
                if (overSlot && !canDrop) Comic.Paint(Grow(r,5),Comic.Mark.Sheet,Red);
                GearTile(r,p,!overSlot || canDrop,false);
            }
        }
    }
}
