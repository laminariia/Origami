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
        string paperNotice;
        float paperUntil;

        static string EffectLine(Battle field,PaperEffect effect)
        {
            string target=effect.Target<0?"":"   ·   "+field.foes[effect.Target].Name;
            return field.heroes[effect.Owner].Name+"   /   "+effect.Text+target;
        }

        void ReportPaper()
        {
            if(Field.Effects.Count==0)return;
            var text=new StringBuilder();
            foreach(var effect in Field.Effects)
            {
                if(text.Length>0)text.Append("\n");
                text.Append(EffectLine(Field,effect));
            }
            paperNotice=text.ToString();
            paperUntil=ViewTime+3.4f;
        }

        static string Delta(Figure old,Figure next)
        {
            if (!old.Alive) return "";
            string line="";
            if (next.hp!=old.hp) line+=(next.hp<old.hp?"−":"+")+Math.Abs(next.hp-old.hp);
            if (!next.Alive) return line+" смята";
            if (old.shield!=next.shield) line+=" Щит "+Signed(next.shield-old.shield);
            if (next.blot!=old.blot) line+=" Клякса "+Signed(next.blot-old.blot);
            if (next.power!=old.power) line+=" Сила "+Signed(next.power-old.power);
            if (next.crease!=old.crease) line+=" Сгиб "+Signed(next.crease-old.crease);
            if (next.weak!=old.weak) line+=" Слабость "+Signed(next.weak-old.weak);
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
            if(preview)
                foreach(var effect in next.Effects)sb.Append("\n").Append(EffectLine(next,effect));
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
            bool over=!enemy && Hovered(r);
            int d=Dragging?pressed.id:die;
            bool ready=card.Cost>0 && piece.spent<card.Uses && piece.heals<2;
            bool matches=ready;
            if (!enemy && d>=0)
                matches=b.Check(ForCard(piece.slot,focus,d))==null ||
                    (card.Cost==2 && heldSlot!=piece.slot && ready && HasPartner(piece,d));
            if (!enemy && !b.Done) Add(r,Cmd.Card,piece.slot);
            if (impact>.45f && playedSlot==piece.slot && actorFx==(enemy?3+(aiMove?.Actor??(actorFx-3)):focus) && inspecting<0)
            {
                float age=(1-impact)/1.9f;
                float press=playedItem==Item.Scissors?Mathf.Clamp01(1-Mathf.Abs(age-.031f)/(age<.031f?.031f:.111f)):
                    Mathf.Sin(Mathf.Clamp01(age*4)*Mathf.PI);
                r=Grow(r,(playedItem==Item.Scissors?-14:-7)*press);
            }
            int first=0,second=0;
            if (enemy && aiMove.HasValue && aiStep==3)
            {
                first=b.dice[aiMove.Value.Die];
                if (card.Cost==2) second=b.dice[aiMove.Value.Other];
            }
            else if (!enemy)
            {
                if (heldSlot==piece.slot && held>=0) first=b.dice[held];
                bool teaching=AtLake && run.stage==0 && card.Id==Item.Hop && (run.lessons&SkipGuidance)==0;
                if ((over || pending==piece.slot || teaching && !Dragging) && matches && d>=0)
                {
                    if (first==0) first=b.dice[d];
                    else second=b.dice[d];
                }
            }
            bool highlight=!enemy&&((matches&&(d>=0||over))||pending==piece.slot)||enemy&&b.enemy;
            var old=GUI.matrix;
            bool hot=over&&ready&&matches;
            float hoverAge=hoverFX.Age(CardRect(piece.slot,card.Size),hot);
            if(hot)Comic.Turn(r.center,-1.2f,1.016f+(Comic.Pop(hoverAge+.055f)-1)*.16f);
            if(highlight)
            {
                Comic.Paint(Grow(r,7),Comic.Mark.Sheet,hot?Comic.Pink:Gold);
                if(hot)Comic.Paint(Offset(Grow(r,5),-5,-3),Comic.Mark.Sheet,Comic.Mint);
            }
            CardFace(r,card,piece,first,second,matches);
            GUI.matrix=old;
        }

        bool DeckVisible => StageOpen>=.92f;

        void DrawEquipped(Figure wearer)
        {
            if(!DeckVisible) return;
            bool reading=inspecting>=0;
            var old=GUI.color;
            float t=Mathf.SmoothStep(0,1,StageOpen);
            GUI.color=Fade(old,t);
            var deck=new Rect(778,91,648,471);
            var accent=Comic.Accent(wearer.kind);
            float age=reading?1:ViewTime-focusAt;
            float arrive=1-Mathf.SmoothStep(0,1,(age-.05f)/.34f);
            Comic.Panel(deck,Ink);
            var head=new Rect(772,91,431,53);
            var matrix=GUI.matrix;
            Comic.Turn(head.center,-1-arrive*2);
            Comic.Paint(Offset(Grow(head,3),5+arrive*36,3),Comic.Mark.Banner,Comic.Pink);
            Comic.Paint(Offset(Grow(head,3),-3-arrive*24,-2),Comic.Mark.Banner,Cream);
            Comic.Plate(head,accent,2,Comic.Mark.Banner);
            Comic.Paint(new Rect(head.x+5,head.y,163,52),Comic.Mark.Halftone,Fade(Ink,.45f));
            Comic.Paint(new Rect(head.x-19-arrive*54,head.y-6,119+arrive*54,68),Comic.Mark.Speed,Ink);
            var badge=new Rect(781-arrive*17,80,85,66);
            Comic.Turn(badge.center,-5+arrive*8,1+.17f*arrive);
            Avatar(badge,wearer.kind,true);
            GUI.matrix=matrix;
            Label(new Rect(877,90,297,54),reading?"Снаряжение · "+wearer.Name:wearer.Name+"  /  ур. "+wearer.level,25,Ink,display,TextAnchor.MiddleLeft);
            if (reading) Button(new Rect(1221,101,186,42),"Вернуться",Cmd.Return);
            else BattleLink(new Rect(1216,100,191,44),"Общий вид",Cmd.Overview);
            for(int slot=0;slot<4;slot++)
            {
                var item=wearer.At(slot);
                if (item==null) EmptyCell(CardRect(slot,1),Fade(Cream,.32f));
                else if (item.slot==slot) Equipment(item,reading);
            }
            GUI.color=old;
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
                    if (d<0 && impact>0) return lastAction;
                    if (d<0 && p.id==Item.Scissors && Array.Exists(birth,v=>v>0))
                        return "Два новых кубика под картами. Можешь взять любой.";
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
            if(cmd==Cmd.Shift)
            {
                Add(r,cmd,id);
                bool hit=Hovered(r);
                Comic.Arrow(Grow(r,hit?-6:-9),id<0?180:0,hit?Comic.Mint:Gold);
                return;
            }
            Button(Grow(r,-5),text,cmd,id,size:18);
        }

        void BattleHeader(Battle b)
        {
            bool hero=!b.enemy && focus>=0 && inspecting<0;
            bool arrows=hero && b.Living(b.heroes)>1;
            Panel(new Rect(22,16,703,57),Ink,9);
            Comic.Paint(new Rect(26,17,295,54),Comic.Mark.Banner,b.enemy?Comic.Coral:hero?Comic.Accent(b.heroes[focus].kind):Comic.Mint);
            if(arrows)
            {
                BattleLink(new Rect(24,18,44,52),"‹",Cmd.Shift,-1);
                BattleLink(new Rect(277,18,44,52),"›",Cmd.Shift,1);
            }
            string titleText=b.enemy?"Ход соперника":inspecting>=0?"Осмотр":hero?b.heroes[focus].Name:Journey.Places[run.stage];
            Label(new Rect(arrows?70:38,18,arrows?204:275,52),titleText,24,Ink,display);
            Comic.Paint(new Rect(324,28,5,34),Comic.Mark.Slash,Gold);
            Label(new Rect(332,18,138,52),"Раунд "+b.round,19,Cream,strong);
            BattleLink(new Rect(472,18,142,52),"Правила",Cmd.Manual);
            BattleLink(new Rect(615,18,106,52),"Пауза",Cmd.Pause);
            if (b.enemy)
                Button(new Rect(1180,811,221,59),fast?"Скорость ×3":"Скорость ×1",Cmd.Speed);
            if (b.round>=6)
            {
                var warning=new Rect(925,17,489,48);
                Comic.Plate(warning,Red,3,Comic.Mark.Banner);
                Label(warning,b.round==6?"С 7-го раунда бумага рвётся":"В конце раунда всем −"+(b.round-6)+" здоровья",19,Cream,strong);
            }
        }

        void DrawBattle()
        {
            var b=Field;
            hoverInfo=null;
            hintMask=0;
            var hint=inspecting>=0?"Осмотр не меняет прицел и выбранные кубики":Hint();
            Box(new Rect(-Margin.x/Scale,788,Screen.width/Scale,112+Margin.y/Scale),Fade(Ink,.94f));
            Comic.Paint(new Rect(-Margin.x/Scale,783,Screen.width/Scale,10),Comic.Mark.Cut,b.enemy?Comic.Coral:Comic.Mint);
            Comic.Paint(new Rect(0,796,339,104),Comic.Mark.Halftone,Fade(Cream,.18f));
            BattleHeader(b);
            if(paperNotice!=null&&ViewTime<paperUntil)
            {
                int lines=1;
                foreach(char ch in paperNotice)if(ch=='\n')lines++;
                var ribbon=new Rect(744,b.round>=6?66:16,668,22+26*lines);
                Comic.Panel(ribbon,Ink,2);
                Box(new Rect(ribbon.x+7,ribbon.y+7,4,ribbon.height-14),Gold,2);
                Label(Grow(ribbon,-6),paperNotice,18,Cream,strong);
            }
            DrawStrike();
            Units(true);
            Units(false);
            if (b.enemy)
            {
                if (DeckVisible && aiMove.HasValue) Equipment(b.Team[aiMove.Value.Actor].At(aiMove.Value.Slot),true);
                else if(DeckVisible && actorFx>=3 && impact>0) Equipment(b.Team[actorFx-3].At(playedSlot),true);
            }
            else if (inspecting>=0) DrawEquipped(b.foes[inspecting]);
            else
            {
                if (focus>=0) DrawEquipped(b.heroes[focus]);
                if (pending>=0 || held>=0 || die>=0)
                    Button(new Rect(1000,812,128,56),"Отмена",Cmd.Cancel);
                Button(new Rect(1155,805,248,68),"Завершить ход",Cmd.End,active:!b.Done,size:23);
                Button(new Rect(44,812,228,56),b.rerolls>0?"Перебросить · "+b.rerolls:"Переброса нет",Cmd.Reroll,active:b.rerolls>0 && b.Left>0,size:19);
            }
            if (impact>.66f && actorFx>=0 && inspecting<0) hint=windup;
            if (hoverInfo!=null && !b.Done && impact<=0) hint=hoverInfo;
            var instruction=LessonText();
            if(instruction!=null)
            {
                DrawLesson(new Rect(23,83,702,51),instruction);
                DrawQuip();
                return;
            }
            bool detailed=hint.Length>65 || hint.Contains("\n");
            var help=new Rect(23,83,702,detailed?94:51);
            Comic.Panel(help,Fade(Cream,.97f),2.5f);
            Label(Grow(help,-6),hint,detailed?18:20,Ink,strong);
            DrawHand();
            DrawQuip();
        }
    }
}
