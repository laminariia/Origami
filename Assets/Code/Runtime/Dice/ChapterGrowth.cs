using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        readonly (int level,int xp,int hp,bool participant)[] beforeGain=new (int,int,int,bool)[Book.HeroCount];
        readonly (Figure actor,int level,Piece unlock)[] openings=new (Figure,int,Piece)[Book.HeroCount*(Book.MaxLevel-1)];
        int openingCount,openingIndex;
        float openedAt;
        bool levelSound;
        bool ShowingLevel => openingCount>0;

        void RememberLevels()
        {
            openingIndex=openingCount=0;
            for(int i=0;i<beforeGain.Length;i++)
            {
                if(i>=run.party.Count){beforeGain[i]=default;continue;}
                var hero=run.party[i];
                beforeGain[i]=(hero.level,hero.xp,hero.hp,AtLake&&InFight&&Field.Won&&hero.active&&hero.Alive);
            }
        }

        // Experience is already settled by Journey. The reveal never grants a second item.
        void ShowLevels()
        {
            for(int i=0;i<run.party.Count;i++)
            {
                var actor=run.party[i];
                int was=beforeGain[i].level;
                if(was==0)continue;
                if(was==actor.level && beforeGain[i].participant)
                    openings[openingCount++]=(actor,was,null);
                int first=actor.kit.Count-(actor.level-was);
                for(int n=0;n<actor.level-was;n++)
                    openings[openingCount++]=(actor,was+1+n,actor.kit[first+n]);
            }
            if(ShowingLevel) OpenLevel();
        }

        void OpenLevel()
        {
            notice=null;
            openedAt=ViewTime;
            levelSound=openings[openingIndex].unlock!=null;
            pressed=default;
            padSpot=-1;
            spots.Clear();
        }

        void NextLevel()
        {
            if(!ShowingLevel) return;
            if(++openingIndex<openingCount) OpenLevel();
            else
            {
                openingIndex=openingCount=0;
                spots.Clear();
                padSpot=-1;
            }
        }
    }
}
