using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        readonly int[] previousLevels=new int[4];
        readonly (Figure actor,int level,Piece unlock)[] openings=new (Figure,int,Piece)[4*(Book.MaxLevel-1)];
        int openingCount,openingIndex;
        float openedAt;
        bool levelSound;
        bool ShowingLevel => openingCount>0;

        void RememberLevels()
        {
            openingIndex=openingCount=0;
            for(int i=0;i<previousLevels.Length;i++)
                previousLevels[i]=i<run.party.Count?run.party[i].level:0;
        }

        // Experience is already settled by Journey. The reveal never grants a second item.
        void ShowLevels()
        {
            for(int i=0;i<run.party.Count;i++)
            {
                var actor=run.party[i];
                int was=previousLevels[i];
                if(was==0 || was>=actor.level) continue;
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
            levelSound=true;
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
