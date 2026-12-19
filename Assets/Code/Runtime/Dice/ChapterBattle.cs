using System;
using System.Text;
using UnityEngine;
using Origami.Core.Dice;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        Move? previewKey;
        string previewText;
        int previewMask;
        static string Delta(Figure old,Figure next)
        {
            if (!old.Alive) return "";
            string line="";
            if (next.hp!=old.hp) line+=(next.hp<old.hp?"−":"+")+Math.Abs(next.hp-old.hp);
            if (!next.Alive) return line+"  смята";
            if (old.shield!=next.shield) line+=" Щит "+next.shield;
            if (next.blot!=old.blot) line+=" Клякса "+next.blot;
            if (next.power!=old.power) line+=" Сила "+next.power;
            if (next.crease!=old.crease) line+=next.crease>0?" Сгиб":" −сгиб";
            if (next.weak!=old.weak) line+=next.weak>0?" Слабость":" −слабость";
            return line.Trim();
        }
        static string Describe(Battle b,Battle next,Move m,bool preview)
        {
            var item=b.Team[m.Actor].At(m.Slot);
            var card=item.Card;
            if (preview && card.Aim==Aim.Random) return "Случайный живой враг. "+card.Text;
            if (preview && card.Id==Item.Pinwheel) return "Новая грань от 1 до 6";
            var sb=new StringBuilder();
            if (card.Charge>0 && next.Team[m.Actor].At(m.Slot).charge>0)
                return "Заряд "+next.Team[m.Actor].At(m.Slot).charge+" из "+card.Charge;
            if (card.Aim==Aim.Dice || card.Id==Item.Spring)
            {
                sb.Append("Грани ");
                foreach(int face in next.dice) if(face>0) sb.Append(face).Append(' ');
            }
            for (int j=0;j<6;j++)
            {
                var before=j<3?b.heroes:b.foes;
                var after=j<3?next.heroes:next.foes;
                if (j%3>=before.Length) continue;
                var f=before[j%3];
                string delta=Delta(f,after[j%3]);
                if (delta=="") continue;
                if (sb.Length>0) sb.Append("  /  ");
                sb.Append(f.Name).Append(' ').Append(delta);
            }
            return sb.Length==0?"Без изменений":sb.ToString();
        }

        bool HasPartner(Piece piece,int d)
        {
            for (int i=0;i<Field.dice.Length;i++)
                if (i!=d && piece.Card.Accepts(Field.dice[d],Field.dice[i])) return true;
            return false;
        }

        Battle checkedField;
        int checkedRevision;
        bool hasMove;
        bool HasMove(Battle b)
        {
            if (checkedField!=b || checkedRevision!=b.revision)
            {
                checkedField=b;
                checkedRevision=b.revision;
                using var choices=b.Choices().GetEnumerator();
                hasMove=choices.MoveNext();
            }
            return hasMove;
        }

        string Preview(Move m)
        {
            string reason=Field.Check(m);
            if (reason!=null) return reason;
            if (!previewKey.HasValue || !previewKey.Value.Equals(m))
            {
                var p=Field.Team[m.Actor].At(m.Slot);
                previewKey=m;
                previewMask=Field.Mask(m) << ((Battle.Offensive(p.Card.Aim)!=Field.enemy)?3:0);
                previewText=Describe(Field,Field.Preview(m),m,true);
            }
            hintMask=previewMask;
            return previewText;
        }

        static Rect SocketRect(Rect r,int index,int count)
        {
            bool tall=r.height>200;
            float side=tall?66:count==2?45:59;
            float x=tall?r.center.x:r.x+(count==2?65:51);
            x+=(index-(count-1)*.5f)*(side+7);
            return new Rect(x-side/2,(tall?r.center.y-4:r.y+94)-side/2,side,side);
        }

        void Equipment(Piece piece,bool enemy)
        {
            var b=Field;
            var card=piece.Card;
            var r=CardRect(piece.slot,card.Size);
            bool tall=r.height>200;
            bool over=r.Contains(pointer) && !enemy;
            int d=Dragging?pressed.id:die;
            bool ready=card.Cost>0 && piece.spent<card.Uses && piece.heals<2;
            bool matches=ready;
            if (!enemy && d>=0)
                matches=b.Check(ForCard(piece.slot,focus,d))==null ||
                    (card.Cost==2 && heldSlot!=piece.slot && ready && HasPartner(piece,d));
            if (!enemy && !b.Done) Add(r,Cmd.Card,piece.slot);
            if (over) r.y-=3;
            Color color=!ready && card.Cost>0?Slate:Dye[(int)card.Owner];
            if ((matches && (d>=0 || over)) || pending==piece.slot || enemy)
                Box(Grow(r,5),Gold,19);
            Panel(r,color,15);
            Fibres(Grow(r,-4));
            Stamp(new Rect(r.x+13,r.y+7,29,29),card.Owner,Cream);
            Glyph(new Rect(r.xMax-43,r.y+5,32,32),card.Id);
            Label(new Rect(r.x+44,r.y+1,r.width-88,40),card.Name,24,Cream,display);
            var body=new Rect(r.x+8,r.y+43,r.width-16,r.height-51);
            Box(body,matches || d<0?Cream:Pale,10);
            Fibres(Grow(body,-3));
            float left=tall?r.x+15:r.x+(card.Cost==2?123:94);
            float width=r.xMax-left-15;
            Label(new Rect(left,r.y+(tall?52:44),width,tall?36:26),card.Target+"   /   "+card.Rule,
                tall?20:16,color,strong);
            for(int i=0;i<card.Cost;i++)
            {
                var socket=SocketRect(r,i,card.Cost);
                Socket(socket,matches?color:Slate);
                if (!enemy && heldSlot==piece.slot && held>=0 && i==0) PipDie(socket,b.dice[held],false,true);
                else if (enemy && aiMove.HasValue && aiStep==3) PipDie(socket,b.dice[i==0?aiMove.Value.Die:aiMove.Value.Other],false);
                else if (over && d>=0 && matches && !Dragging && (card.Cost==1 || i==0 || held>=0))
                    PipDie(Grow(socket,-5),b.dice[d],false);
            }
            if (card.Cost==0)
            {
                Box(new Rect(r.x+21,r.y+64,60,60),color,15);
                Glyph(new Rect(r.x+28,r.y+71,46,46),card.Id);
            }
            var text=tall?new Rect(left,r.center.y+33,width,r.height/2-73):new Rect(left,r.y+69,width,49);
            Label(text,card.Text,tall?21:18,Ink,strong);
            string footer=card.Cost==0?"Каждый ход":!ready?"Использовано":
                card.Charge>0?"Заряд "+piece.charge+" / "+card.Charge+"   ·   Вкладов "+(card.Uses-piece.spent):
                piece.id==Item.Bandage?"Осталось за бой: "+(2-piece.heals):
                "Осталось: "+(card.Uses-piece.spent)+" из "+card.Uses;
            Label(new Rect(left,r.yMax-(tall?42:34),width,tall?32:24),footer,tall?17:15,Slate,strong);
        }

        void DrawEquipped(Figure hero)
        {
            var old=GUI.matrix;
            if (cardOpen>0)
            {
                var from=UnitRect(false,focus,Field.heroes.Length);
                float progress=1-Mathf.Clamp01(cardOpen/.13f);
                var center=new Vector2(720,392);
                var start=new Vector2(from.center.x,from.yMax-32);
                GUI.matrix=old*Matrix4x4.Translate(Vector2.Lerp(start,center,progress))*
                    Matrix4x4.Scale(new Vector3(Mathf.Lerp(.24f,1,progress),Mathf.Lerp(.15f,1,progress),1))*
                    Matrix4x4.Translate(-center);
            }
            for(int slot=0;slot<4;slot++)
            {
                var item=hero.At(slot);
                if (item==null) EmptyCell(CardRect(slot,1),Fade(Ink,.36f));
                else if (item.slot==slot) Equipment(item,false);
            }
            GUI.matrix=old;
        }

        string Hint()
        {
            var b=Field;
            hintMask=0;
            if (b.Done) return b.Won?"Победа!":"Все фигурки смяты";
            if (b.enemy)
            {
                if (aiMove.HasValue)
                {
                    var actor=b.Team[aiMove.Value.Actor];
                    if (aiStep==3) return Preview(aiMove.Value);
                    return actor.Name+" выбирает «"+actor.At(aiMove.Value.Slot).Card.Name+"»";
                }
                return lastAction!=""?lastAction:"Соперники бросают кубики";
            }
            if (pending>=0)
            {
                for(int i=0;i<b.heroes.Length;i++)
                    if (b.heroes[i].Alive && UnitRect(false,i,b.heroes.Length).Contains(pointer))
                        return Preview(ForCard(pending,i,die));
                return "Кому помочь? Нажми на фигурку в отряде.";
            }
            if (focus>=0)
            {
                foreach (var p in b.heroes[focus].kit)
                {
                    if (p.slot<0 || !CardRect(p.slot,p.Card.Size).Contains(pointer)) continue;
                    int d=Dragging?pressed.id:die;
                    if (impact>0 && die<0 && !Dragging) return lastAction;
                    if (d<0 && p.spent<p.Card.Uses && p.heals<2)
                    {
                        if (p.Card.Charge==0 && Battle.Offensive(p.Card.Aim))
                            hintMask=b.Mask(ForCard(p.slot,focus,0))<<3;
                        return p.Card.Text+"   /   "+p.Card.Rule;
                    }
                    if (p.Card.Cost==2 && heldSlot!=p.slot && d>=0 && p.spent<p.Card.Uses)
                        return HasPartner(p,d)?"Добавь вторую кость. "+p.Card.Rule:"Нет пары. Условие — "+p.Card.Rule;
                    if (p.Card.Aim==Aim.Friend && d>=0 && b.Check(ForCard(p.slot,focus,d))==null)
                    {
                        for (int i=0;i<b.heroes.Length;i++) if (b.heroes[i].Alive) hintMask|=1<<i;
                        return "Затем укажи союзника. "+p.Card.Text;
                    }
                    return Preview(ForCard(p.slot,focus,d));
                }
            }
            if (lastAction!="" && impact>0) return lastAction;
            if (b.Left==0) return "Кубики закончились. Заверши ход.";
            if (!HasMove(b)) return b.rerolls>0?"Нет подходящих приёмов. Перебрось кубик или заверши ход.":"Доступных приёмов нет. Заверши ход.";
            if (held>=0) return "Выбери второй кубик и ту же карточку. Отмена — правая кнопка.";
            if (focus<0) return "Нажми на своего героя, чтобы раскрыть приёмы";
            if (die>=0 || Dragging) return "Наведи на карточку, чтобы увидеть результат";
            return "Перетащи кубик на карточку или нажми на них по очереди";
        }

        void DrawBattle()
        {
            var b=Field;
            var hint=Hint();
            Panel(new Rect(26,22,319,56),Ink,14);
            Label(new Rect(26,22,319,56),(b.enemy?"Ход соперника":"Твой ход")+"    /    "+b.round,24,Cream,display);
            Button(new Rect(363,22,114,54),"Правила",Cmd.Manual,0,true,Ink,17);
            Button(new Rect(490,22,100,54),"Пауза",Cmd.Pause,0,true,Ink,17);
            if (b.round>=6)
            {
                Box(new Rect(26,93,561,42),Red,13);
                Label(new Rect(26,93,561,42),b.round==6?"С 7-го раунда бумага рвётся":"В конце раунда всем −"+(b.round-6)+" здоровья",19,Cream,strong);
            }
            if (b.enemy)
            {
                Button(new Rect(1190,312,215,52),fast?"Скорость ×3":"Скорость ×1",Cmd.Speed,0,true,Plum,18);
                if (aiMove.HasValue) Equipment(b.Team[aiMove.Value.Actor].At(aiMove.Value.Slot),true);
            }
            else
            {
                if (focus>=0)
                {
                    DrawEquipped(b.heroes[focus]);
                    if (b.Living(b.heroes)>1)
                    {
                        Button(new Rect(25,381,67,75),"‹",Cmd.Shift,-1,true,Ink,44);
                        Button(new Rect(1348,381,67,75),"›",Cmd.Shift,1,true,Ink,44);
                    }
                    Button(new Rect(26,154,158,53),"Общий вид",Cmd.Overview,0,true,Moss,19);
                    var name=new Rect(199,154,275,53);
                    Box(name,Cream,14);
                    Stamp(new Rect(211,161,36,36),b.heroes[focus].kind,Dye[(int)b.heroes[focus].kind]);
                    Label(new Rect(249,154,216,53),b.heroes[focus].Name,30,Ink,display);
                }
                else
                {
                    Portrait(Kind.Paper,new Rect(113,277,205,246));
                    Label(new Rect(335,306,770,77),Journey.Places[run.stage],49,Ink,display);
                    Label(new Rect(365,384,710,63),b.priority>=0?"Цель: "+b.foes[b.priority].Name:"Цель с наименьшим здоровьем",24,Ink,strong);
                    Label(new Rect(365,443,710,43),"Нажми на врага, чтобы закрепить цель",20,Slate,regular);
                }
                if (b.priority>=0) Button(new Rect(1192,312,208,54),"Снять прицел",Cmd.Target,0,true,Red,18);
                if (pending>=0 || held>=0 || die>=0) Button(new Rect(1225,683,176,53),"Отмена",Cmd.Cancel,0,true,Slate);
                Button(new Rect(1155,805,248,68),"Завершить ход",Cmd.End,0,!b.Done,b.Left==0?Gold:Moss,23);
                Button(new Rect(46,811,227,56),b.rerolls>0?"Перебросить  ·  1":"Переброса нет",Cmd.Reroll,0,b.rerolls>0 && b.Left>0,Ink,19);
            }
            hoverInfo=null;
            Units(true); Units(false);
            if (hoverInfo!=null && !b.Done && impact<=0) hint=hoverInfo;
            var help=new Rect(707,594,692,78);
            Box(help,Fade(Cream,.95f),16);
            Label(Grow(help,-5),hint,hint.Length>105?15:hint.Length>65?17:21,Ink,strong);
            if (!b.enemy && b.Left>0 && b.round==1 && run.stage==0)
                Label(new Rect(704,686,500,58),"1–3 оставляют сгиб. Следующий удар сильнее на 2.",18,Ink,strong);
            for (int i=0;i<b.dice.Length;i++)
            {
                if (b.dice[i]==0) continue;
                var r=DieRect(i);
                if (!b.enemy && !b.Done) Add(r,Cmd.Die,i);
                if ((held==i && focus>=0) || (Dragging && pressed.id==i)) continue;
                bool chosen=b.enemy?aiMove?.Die==i:die==i;
                if (b.enemy && chosen && aiStep>=2)
                {
                    if (aiStep==3) continue;
                    r.center=Vector2.Lerp(r.center,SocketRect(CardRect(0,1),0,1).center,1-aiTime/.29f);
                }
                else if (chosen || (r.Contains(pointer) && !b.enemy)) r.y-=7;
                var prev=GUI.matrix;
                if (rolling>0)
                {
                    r.y-=Mathf.Abs(Mathf.Sin(rolling*20+i))*rolling*94;
                    Pivot(r.center,(i%2==0?1:-1)*rolling*380);
                }
                PipDie(r,rolling>.11f && !chosen && !r.Contains(pointer)?(int)(rolling*30+i)%6+1:b.dice[i],true,chosen);
                GUI.matrix=prev;
            }
            if (Dragging && !b.enemy) PipDie(new Rect(pointer.x-32,pointer.y-32,64,64),b.dice[pressed.id],true,true);
            if (snap>0 && !b.enemy)
            {
                var pt=Vector2.Lerp(snapFrom,snapTo,1-snap/.15f);
                PipDie(new Rect(pt.x-27,pt.y-27,54,54),snapValue,true);
            }
        }
    }
}
