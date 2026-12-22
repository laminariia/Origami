using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        const float DieSide=72;
        readonly Vector2[] places=new Vector2[6], bornAt=new Vector2[6];
        readonly float[] tumble=new float[6], birth=new float[6], landing=new float[6];
        readonly int[] layers=new int[6];

        void ArrangeHand()
        {
            int shown=Field.Left, k=0;
            for (int i=0;i<places.Length;i++)
            {
                layers[i]=i;
                birth[i]=0;
                tumble[i]=.38f;
                if (Field.dice[i]!=0)
                    places[i]=new Vector2(720+(k++-(shown-1)*.5f)*93,840);
            }
        }

        static Rect DieAt(Vector2 point) => new Rect(point-Vector2.one*(DieSide/2),Vector2.one*DieSide);
        Rect DieRect(int i) => DieAt(places[i]);

        void RaiseDie(int index)
        {
            int k=System.Array.IndexOf(layers,index);
            for(;k<layers.Length-1;k++) layers[k]=layers[k+1];
            layers[k]=index;
        }

        int UnderDie(int i,Vector2 point)
        {
            for(int k=layers.Length-1;k>=0;k--)
            {
                int next=layers[k];
                if (next!=i && Field.dice[next]!=0 && held!=next && DieRect(next).Contains(point)) return next;
            }
            return i;
        }

        void ParkDie(int index,Vector2 center)
        {
            places[index]=new Vector2(Mathf.Clamp(center.x,36,Width-36),Mathf.Clamp(center.y,36,Height-36));
            birth[index]=tumble[index]=0;
            RaiseDie(index);
        }

        void TransformDice(Battle before,int first,Vector2 socket)
        {
            if (Field.dice[first]==0) return;
            int extra=-1;
            for(int i=0;i<places.Length;i++)
                if (before.dice[i]==0 && Field.dice[i]!=0) extra=i;
            if(extra<0)
            {
                tumble[first]=.22f;
                return;
            }

            // Leave both results together below the cards, without displacing parked dice.
            Vector2 best=default;
            float cost=float.PositiveInfinity;
            for(int y=0;y<2;y++)
            for(int x=0;x<6;x++)
            {
                var center=new Vector2(872+x*92,630+y*85);
                float score=Mathf.Abs(center.x-socket.x)+y*110;
                var pair=new Rect(center.x-82,center.y-38,164,76);
                for(int j=0;j<places.Length;j++)
                    if (j!=first && before.dice[j]!=0 && pair.Overlaps(DieRect(j))) score+=1000;
                if(score<cost) { best=center; cost=score; }
            }
            ParkDie(first,best-Vector2.right*43);
            ParkDie(extra,best+Vector2.right*43);
            bornAt[first]=bornAt[extra]=socket;
            birth[first]=birth[extra]=1;
            landing[first]=playedItem==Item.Stamp?.115f:.135f;
            landing[extra]=playedItem==Item.Stamp?.14f:.195f;
        }

        void TickDice(float step)
        {
            for(int i=0;i<places.Length;i++)
            {
                tumble[i]=Mathf.Max(0,tumble[i]-step);
                birth[i]=Mathf.Max(0,birth[i]-step);
            }
        }

        int HoveredDie()=>!InFight||Field.enemy||Field.Done||Dragging||inspecting>=0||
            pause||manual||confirm||settings?-1:UnderDie(-1,pointer);
        bool Hovered(Rect r)=>r.Contains(pointer)&&HoveredDie()<0;

        void DrawHand()
        {
            var b=Field;
            int top=HoveredDie();
            for(int k=0;k<layers.Length;k++)
            {
                int i=layers[k];
                if(b.dice[i]==0 || held==i || (Dragging && pressed.id==i)) continue;
                bool picked=pressed.cmd==Cmd.Die && pressed.id==i;
                var r=picked?pressed.rect:DieRect(i);
                bool chosen=b.enemy?aiMove?.Die==i:die==i || picked;
                if(b.enemy && aiStep==3 && (chosen || aiMove?.Other==i)) continue;
                if(b.enemy && chosen && aiStep==2)
                    r.center=Vector2.Lerp(r.center,SocketRect(CardRect(0,1),0,b.Team[aiMove.Value.Actor].At(aiMove.Value.Slot).Card.Cost).center,1-aiTime/.29f);

                float roll=tumble[i];
                if (birth[i]>0)
                {
                    float t=Mathf.Clamp01((.969f-birth[i])/(landing[i]-.031f));
                    if (t<=0) continue;
                    r.center=Vector2.Lerp(bornAt[i],places[i],1-(1-t)*(1-t))-Vector2.up*(30*Mathf.Sin(t*Mathf.PI));
                    Comic.Paint(Grow(r,13),Comic.Mark.Burst,Fade(Gold,Mathf.Min(1,birth[i]*4)));
                }
                if(roll>0 && !chosen) r.y-=Mathf.Abs(Mathf.Sin(roll*20+i))*roll*94;
                if (!b.enemy && !b.Done && inspecting<0) Add(r,Cmd.Die,i);
                bool hover=i==top&&r.Contains(pointer);
                var prev=GUI.matrix;
                if(roll>0 && !chosen && !hover) Pivot(r.center,(i%2==0?1:-1)*roll*380);
                float age=hoverFX.Age(DieRect(i),hover&&!chosen);
                if(hover&&!chosen)
                {
                    Comic.Turn(r.center,-4,1.054f+(Comic.Pop(age+.038f)-1)*.52f);
                    Comic.Paint(Offset(Grow(r,6),-4,2),Comic.Mark.Badge,Comic.Mint);
                    Comic.Paint(Offset(Grow(r,5),4,-2),Comic.Mark.Badge,Comic.Pink);
                }
                PipDie(r,roll>.11f && !chosen && !hover?(int)(roll*30+i)%6+1:b.dice[i],true,chosen);
                GUI.matrix=prev;
            }
            if (Dragging && !b.enemy) PipDie(DieAt(pointer+grabOffset),b.dice[pressed.id],true,true);
            if (snap>0 && !b.enemy)
            {
                var pt=Vector2.Lerp(snapFrom,snapTo,1-snap/snapDuration);
                PipDie(new Rect(pt.x-27,pt.y-27,54,54),snapValue,true);
            }
        }
    }
}
