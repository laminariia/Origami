using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        Color damageColor=new Color32(255,118,99,255);
        Battle hitBefore;
        int playedSlot;
        Item playedItem;

        const float ResultDuration=.72f;
        readonly float[] resultLife=new float[6];
        readonly (int hp,int shield,int crease,int power,int weak,int blot,bool expired)[] results=
            new (int,int,int,int,int,int,bool)[6];

        // Keep the result at contact even if another move starts or the turn changes.
        void Contact(Battle after)
        {
            bool lost=false, blocked=false, healed=false, protectedAlly=false, fallen=false;
            bool applied=false, spent=false;
            for(int j=0;j<6;j++)
            {
                if((affected & (1<<j))==0) continue;
                var old=(j<3?hitBefore.heroes:hitBefore.foes)[j%3];
                var next=(j<3?after.heroes:after.foes)[j%3];
                resultLife[j]=ResultDuration;
                var d=results[j]=(next.hp-old.hp,next.shield-old.shield,next.crease-old.crease,
                    next.power-old.power,next.weak-old.weak,next.blot-old.blot,actorFx<0);
                lost|=d.hp<0;
                blocked|=!d.expired && d.shield<0;
                healed|=d.hp>0;
                protectedAlly|=d.shield>0;
                fallen|=old.Alive && !next.Alive;
                applied|=d.crease>0 || d.power>0 || d.weak>0 || d.blot>0;
                spent|=d.crease<0 || d.power<0 || d.weak<0 || d.blot<0;
            }
            if (blocked || lost) Sound(blocked?(lost?Cue.Partial:Cue.Block):Cue.Hit);
            if (protectedAlly) Sound(Cue.Guard);
            if (healed) Sound(Cue.Heal);
            if (spent) Sound(Cue.Spend);
            else if (applied) Sound(Cue.Status);
            if (fallen) Sound(Cue.Fall);
        }

        void Outcome(Rect body,int key)
        {
            if(resultLife[key]<=0) return;
            var d=results[key];
            int hp=d.hp,shield=d.shield;
            float y=body.y+Mathf.SmoothStep(-17,5,resultLife[key]/ResultDuration);
            float x=body.center.x;
            if(hp!=0)
            {
                var rect=new Rect(x+(shield==0?0:-44)-44,y,88,54);
                Outline(rect,Signed(hp),38,hp>0?new Color32(139,255,177,255):damageColor);
            }
            if(shield!=0)
            {
                var p=new Vector2(x+(hp==0?0:41),y+27);
                SignIcon(new Rect(p.x-43,p.y-13,26,26),Sign.Shield);
                string delta=shield<0 && d.expired?"0":Signed(shield);
                Outline(new Rect(p.x-20,y,68,54),delta,32,SignColor(Sign.Shield));
            }

            float statusY=y+(hp!=0 || shield!=0?48:4);
            void Change(Sign sign,int value)
            {
                if(value==0) return;
                Outline(new Rect(x-90,statusY,180,30),SignNames[(int)sign]+" "+Signed(value),20,SignColor(sign));
                statusY+=25;
            }
            Change(Sign.Crease,d.crease);
            Change(Sign.Power,d.power);
            Change(Sign.Weak,d.weak);
            Change(Sign.Blot,d.blot);
        }

        static string Signed(int value) => (value<0?"−":"+")+Mathf.Abs(value);

        void Outline(Rect r,string value,int size,Color color)
        {
            float stroke=size>26?2.75f:2;
            for(int x=-1;x<=1;x++)
            for(int y=-1;y<=1;y++)
                if(x!=0 || y!=0) Label(Offset(r,stroke*x,stroke*y),value,size,Ink,strong);
            Label(r,value,size,color,strong);
        }
    }
}
