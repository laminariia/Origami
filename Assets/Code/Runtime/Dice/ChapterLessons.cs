using System;
using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        const int TriedHop=1, TriedCrease=2, TriedAim=4, TriedCut=8, SkipGuidance=16;
        int splitResult=-1;
        Spot suggested;

        static bool StarterAttack(Item id)=>id==Item.Wrench || id==Item.Hop;

        void NoteLesson(Move move,Item item)
        {
            splitResult=-1;
            if(StarterAttack(item))
            {
                run.lessons|=TriedHop;
                if(Battle.Valid(Field.foes,move.Target) && Field.foes[move.Target].crease>0) run.lessons|=TriedCrease;
            }
            if(item==Item.Scissors)
            {
                if((run.lessons&TriedCut)==0) splitResult=move.Die;
                run.lessons|=TriedCut;
            }
        }

        string LessonText()
        {
            var b=Field;
            suggested=default;
            if(b==null || b.enemy || b.Done || inspecting>=0 || pending>=0 ||
               held>=0 || (run.lessons&SkipGuidance)!=0) return null;
            string Point(Cmd cmd,int id,string text)
            {
                suggested=new Spot(default,cmd,id);
                return text;
            }
            if (b.Left==0) return AtLake && run.stage==0 ? Point(Cmd.End,0,"Кубики закончились. Нажми «Завершить ход»") : null;
            int d=Dragging?pressed.id:die;
            if(splitResult>=0 && d<0 && b.dice[splitResult]>0 && birth[splitResult]<.79f)
                return Point(Cmd.Die,splitResult,"Возьми новый кубик "+b.dice[splitResult]+" под картами");
            if(impact>0) return null;
            if((run.lessons&TriedAim)==0 && b.Living(b.foes)>1 && b.priority<0 && d<0)
                return Point(Cmd.Foe,b.DefaultTarget,"Выбери врага, чтобы поставить прицел");
            bool first=run.stage==0 && (AtLake || (run.lessons&TriedHop)==0);
            if(focus<0)
            {
                var hero=b.heroes[0];
                if(first && hero.kit.Exists(p=>StarterAttack(p.id) && p.slot>=0))
                    return Point(Cmd.Ally,0,hero.kind==Kind.Frog && string.IsNullOrEmpty(hero.nickname)?
                        "Выбери Лягушку":"Выбери фигурку «"+hero.Name+"»");
                return null;
            }
            var actor=b.heroes[focus];
            if((run.lessons&TriedCut)==0 && b.Left<b.dice.Length)
            {
                var cut=actor.kit.Find(p=>p.id==Item.Scissors && p.slot>=0);
                if(cut!=null && cut.spent<cut.Card.Uses)
                {
                    if(d>=0 && cut.Card.Accepts(b.dice[d]))
                        return Point(Cmd.Card,cut.slot,"Раздели кубик. Нажми «Ножницы»");
                    if(d<0)
                        for(int i=0;i<b.dice.Length;i++)
                            if(b.dice[i]>0 && cut.Card.Accepts(b.dice[i]))
                                return Point(Cmd.Die,i,"Возьми кубик "+b.dice[i]+" для «Ножниц»");
                }
            }
            var attack=actor.kit.Find(p=>StarterAttack(p.id) && p.slot>=0);
            if(attack==null || attack.spent>=attack.Card.Uses) return null;
            string name=attack.id==Item.Hop?"«Пружинку»":"«Ключ»";
            bool fold=(run.lessons&TriedCrease)==0;
            int target=b.DefaultTarget;
            if(run.stage==0 && b.foes[target].crease>0)
            {
                if(d<0) return Point(Cmd.Die,Array.FindIndex(b.dice,x=>x>0),"Сгиб даст +2 урона. Возьми ещё кубик");
                return Point(Cmd.Card,attack.slot,"Примени "+name+" по сгибу. Урон +2");
            }
            if(!first && !fold) return null;
            if(d>=0)
            {
                if(fold && b.dice[d]<=3) return Point(Cmd.Card,attack.slot,"Примени "+name+" для сгиба");
                return first?Point(Cmd.Card,attack.slot,"Положи кубик в "+name):null;
            }
            int next=Array.FindIndex(b.dice,x=>x>0 && x<=3);
            if(next<0 && !first) return null;
            if(next<0) next=Array.FindIndex(b.dice,x=>x>0);
            return Point(Cmd.Die,next,"Возьми кубик "+b.dice[next]+(first?"":" для сгиба"));
        }

        void DrawLesson(Rect help,string text)
        {
            var skip=new Rect(help.xMax-153,help.y+4,149,43);
            Comic.Panel(help,Cream,2.5f);
            Box(new Rect(help.x+1,help.y+2,8,help.height-4),Gold,4);
            Label(new Rect(help.x+14,help.y,help.width-176,help.height),text,19,Ink,strong);
            Button(skip,"Пропустить",Cmd.SkipTips,size:17);
            DrawHand();
            foreach(var spot in spots)
            {
                if(spot.cmd!=suggested.cmd || spot.id!=suggested.id) continue;
                var r=spot.rect;
                if(spot.cmd==Cmd.Ally || spot.cmd==Cmd.Foe)
                {
                    var unit=units[spot.id+(spot.cmd==Cmd.Foe?3:0)];
                    r=new Rect(unit.center.x-84,unit.yMax+2,168,50);
                }
                float bounce=3*Mathf.Sin(ViewTime*6);
                if(spot.cmd!=Cmd.Foe && (spot.cmd!=Cmd.Ally||focus!=spot.id))
                {
                    bool above=r.y>610;
                    var arrow=above?new Rect(r.center.x-24,r.y-50+bounce,48,36):
                        new Rect(r.x-36+bounce,r.center.y-18,44,36);
                    if(arrow.x<0)arrow.x=0;
                    Comic.Arrow(arrow,above?90:-8,Gold);
                }
                break;
            }
        }
    }
}
