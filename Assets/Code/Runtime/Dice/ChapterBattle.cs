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
            if (!next.Alive) return line+" смята";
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
                sb.Append("Грани");
                foreach(int face in next.dice) if(face>0) sb.Append(' ').Append(face);
            }
            for (int j=0;j<6;j++)
            {
                var before=j<3?b.heroes:b.foes;
                var after=j<3?next.heroes:next.foes;
                if (j%3>=before.Length) continue;
                var f=before[j%3];
                string delta=Delta(f,after[j%3]);
                if (delta=="") continue;
                if (sb.Length>0) sb.Append(" · ");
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

        void Equipment(Piece piece,bool enemy)
        {
            var b=Field;
            var card=piece.Card;
            var r=CardRect(piece.slot,card.Size);
            bool over=r.Contains(pointer) && !enemy;
            int d=Dragging?pressed.id:die;
            bool ready=card.Cost>0 && piece.spent<card.Uses && piece.heals<2;
            bool matches=ready;
            if (!enemy && d>=0)
                matches=b.Check(ForCard(piece.slot,focus,d))==null ||
                    (card.Cost==2 && heldSlot!=piece.slot && ready && HasPartner(piece,d));
            if (!enemy && !b.Done) Add(r,Cmd.Card,piece.slot);
            if (over) r.y-=3;
            if ((matches && (d>=0 || over)) || pending==piece.slot || enemy)
                Box(Grow(r,4),Gold,16);
            int first=0,second=0;
            if (enemy && aiMove.HasValue && aiStep==3)
            {
                first=b.dice[aiMove.Value.Die];
                if (card.Cost==2) second=b.dice[aiMove.Value.Other];
            }
            else if (!enemy)
            {
                if (heldSlot==piece.slot && held>=0) first=b.dice[held];
                if ((over || pending==piece.slot) && matches && d>=0)
                {
                    if (first==0) first=b.dice[d];
                    else second=b.dice[d];
                }
            }
            CardFace(r,card,piece,first,second,matches);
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
            if (b.Done) return b.Won?"Победа":"Все фигурки смяты";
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
                return "Выбери союзника, которому хочешь помочь";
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
                        var c=p.Card;
                        if (c.Aim==Aim.Friend)
                        {
                            for (int i=0;i<b.heroes.Length;i++) if (b.heroes[i].Alive) hintMask|=1<<i;
                        }
                        else if (c.Charge==0)
                            hintMask=b.Mask(ForCard(p.slot,focus,0)) << (Battle.Offensive(c.Aim)?3:0);
                        if (c.Charge>0) return "Вноси по одному кубику. Заряд сохраняется между ходами.";
                        if (c.Id==Item.Bandage) return "Помощь союзнику. Один раз за ход, дважды за бой.";
                        return c.Target+" · "+c.Rule+" · "+c.Uses+" за ход";
                    }
                    if (p.Card.Cost==2 && heldSlot!=p.slot && d>=0 && p.spent<p.Card.Uses)
                        return (HasPartner(p,d)?"Добавь второй кубик":"Нет пары")+" · "+p.Card.Rule;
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
            if (held>=0) return "Положи второй кубик на ту же карту";
            if (focus<0) return "Выбери героя, чтобы увидеть его приёмы";
            if (die>=0 || Dragging) return "Наведи на карту, чтобы увидеть результат";
            return "Перетащи кубик на карту или нажми на них по очереди";
        }

        void BattleLink(Rect r,string text,Cmd cmd,int id=0)
        {
            Add(r,cmd,id);
            if (r.Contains(pointer))
                Box(Grow(r,-4),pressed.cmd==cmd && pressed.id==id?Pale:Paper,6);
            Label(r,text,cmd==Cmd.Shift?40:18,Ink,strong);
        }

        void BattleHeader(Battle b)
        {
            bool hero=!b.enemy && focus>=0;
            bool arrows=hero && b.Living(b.heroes)>1;
            float menu=b.enemy || hero?476:332;
            Box(new Rect(24,20,menu+192,80),Cream,8);
            if (arrows)
            {
                BattleLink(new Rect(28,24,48,72),"‹",Cmd.Shift,-1);
                BattleLink(new Rect(280,24,48,72),"›",Cmd.Shift,1);
            }
            if (hero)
            {
                var f=b.heroes[focus];
                Stamp(new Rect(76,29,32,32),f.kind,Dye[(int)f.kind]);
                Label(new Rect(112,24,168,40),f.Name,26,Ink,display,TextAnchor.MiddleLeft);
                Label(new Rect(76,62,204,30),"Твой ход · Раунд "+b.round,18,Slate,strong);
                BattleLink(new Rect(332,24,144,72),"Общий вид",Cmd.Overview);
            }
            else
            {
                Label(new Rect(44,24,268,40),b.enemy?"Ход соперника":"Твой ход",26,Ink,display,TextAnchor.MiddleLeft);
                Label(new Rect(44,62,268,30),"Раунд "+b.round,18,Slate,strong,TextAnchor.MiddleLeft);
                if (b.enemy) BattleLink(new Rect(332,24,144,72),fast?"Скорость ×3":"Скорость ×1",Cmd.Speed);
            }
            Box(new Rect(330,36,2,48),Fade(Ink,.16f));
            BattleLink(new Rect(menu,24,112,72),"Правила",Cmd.Manual);
            BattleLink(new Rect(menu+112,24,100,72),"Пауза",Cmd.Pause);
            if (b.round>=6)
            {
                var warning=new Rect(24,108,500,44);
                Box(warning,Red,6);
                Label(warning,b.round==6?"С 7-го раунда бумага рвётся":"В конце раунда всем −"+(b.round-6)+" здоровья",19,Cream,strong);
            }
        }

        void DrawBattle()
        {
            var b=Field;
            var hint=Hint();
            BattleHeader(b);
            if (b.enemy)
            {
                if (aiMove.HasValue) Equipment(b.Team[aiMove.Value.Actor].At(aiMove.Value.Slot),true);
            }
            else
            {
                if (focus>=0) DrawEquipped(b.heroes[focus]);
                else
                {
                    Portrait(Kind.Paper,new Rect(113,277,205,246));
                    Label(new Rect(335,306,770,77),Journey.Places[run.stage],49,Ink,display);
                    Label(new Rect(364,384,712,52),b.priority>=0?"На прицеле "+b.foes[b.priority].Name:"Отряд бьёт самого раненого",24,Ink,strong);
                    Label(new Rect(364,436,712,44),b.priority>=0?"Нажми на цель ещё раз, чтобы снять прицел":"Нажми на врага, чтобы закрепить цель",20,Ink,regular);
                }
                if (pending>=0 || held>=0 || die>=0) Button(new Rect(1225,683,176,53),"Отмена",Cmd.Cancel);
                Button(new Rect(1155,805,248,68),"Завершить ход",Cmd.End,active:!b.Done,size:23);
                Button(new Rect(44,812,228,56),b.rerolls>0?"Перебросить · "+b.rerolls:"Переброса нет",Cmd.Reroll,active:b.rerolls>0 && b.Left>0,size:19);
            }
            hoverInfo=null;
            Units(true); Units(false);
            if (hoverInfo!=null && !b.Done && impact<=0) hint=hoverInfo;
            bool detailed=hint.Length>65 || hint.Contains("\n");
            var help=new Rect(704,detailed?576:604,696,detailed?100:60);
            Box(help,Fade(Cream,.91f),8);
            Label(Grow(help,-8),hint,detailed?18:21,Ink,regular);
            if (!b.enemy && b.Left>0 && b.round==1 && run.stage==0)
                Label(new Rect(704,686,500,58),"1–3 оставляют сгиб. Следующий удар сильнее на 2.",18,Ink,strong);
            for (int i=0;i<b.dice.Length;i++)
            {
                if (b.dice[i]==0) continue;
                var r=DieRect(i);
                if (!b.enemy && !b.Done) Add(r,Cmd.Die,i);
                if ((held==i && focus>=0) || (Dragging && pressed.id==i)) continue;
                bool chosen=b.enemy?aiMove?.Die==i:die==i;
                if (b.enemy && aiStep==3 && aiMove?.Other==i) continue;
                if (b.enemy && chosen && aiStep>=2)
                {
                    if (aiStep==3) continue;
                    r.center=Vector2.Lerp(r.center,SocketRect(CardRect(0,1),0,b.Team[aiMove.Value.Actor].At(aiMove.Value.Slot).Card.Cost).center,1-aiTime/.29f);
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
