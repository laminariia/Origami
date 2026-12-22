using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        Color damageColor=new Color32(255,118,99,255);
        Battle hitBefore;
        float focusAt=-1,quipLife;
        bool spoke;
        string quip;
        Kind speaker;
        const float QuipDuration=2.65f;

        void Speak(Battle battle,Move move)
        {
            var foe=battle.Team[move.Actor];
            speaker=foe.kind;
            bool next=(battle.round&1)==0;
            quip=foe.At(move.Slot).id switch
            {
                Item.Dust=>next?"Глотай пыль!":"Сейчас тут всё запылится!",
                Item.Clamp=>next?"А ну, стоять!":"Попался! Не дёргайся.",
                Item.Tape=>next?"Скотч всё чинит!":"А я ещё подлатаюсь!",
                Item.Decree=>next?"Лови королевскую ульту!":"Моя ульта. На колени!",
                _=>speaker switch
                {
                    Kind.Broom=>next?"Готовься к уборке!":"Смету за один взмах!",
                    Kind.Eraser=>next?"Сотру в труху!":"А где твой рисунок?",
                    Kind.Pin=>next?"Щёлк! И всё.":"Ну всё, сейчас зажму!",
                    Kind.Queen=>next?"Я ещё не закончила!":"Корона будет моей!",
                    _=>"Твой ход был последним!"
                }
            };
            spoke=true;
            quipLife=QuipDuration;
        }

        // Late rounds reserve the top edge for the end-of-turn damage warning.
        Rect QuipArea=>Field.round>=6?new Rect(836,76,536,120):new Rect(830,2,548,88);

        bool CanShowQuip()
        {
            if(quipLife<=0 || Field.Done || pause || manual || settings || confirm ||
               !Field.enemy&&(Field.round>=6||focus>=0) ||
               Dragging || snap>0 || tip!=Sign.None || inspecting>=0 ||
               (paperNotice!=null && ViewTime<paperUntil))return false;
            var area=QuipArea;
            foreach(var spot in spots)if(area.Overlaps(spot.rect))return false;
            return true;
        }

        void DrawQuip()
        {
            if(!CanShowQuip())return;
            var safe=QuipArea;
            float age=QuipDuration-quipLife;
            var old=GUI.matrix;
            var tint=GUI.color;
            var r=new Rect(safe.center.x-207,safe.center.y-24,414,47);
            GUI.color=Fade(tint,Mathf.Clamp01(quipLife*6));
            Comic.Turn(r.center,-1.4f,Mathf.Min(1.04f,Comic.Pop(age+.025f))*Mathf.Lerp(.91f,1,Mathf.Clamp01(quipLife*6)));
            Comic.Paint(Offset(r,7,5),Comic.Mark.Banner,Comic.Pink);
            Comic.Plate(r,Cream,3,Comic.Mark.Banner);
            Comic.Paint(new Rect(r.x+69,r.yMax-3,35,16),Comic.Mark.Tail,Ink);
            Comic.Paint(new Rect(r.x+75,r.yMax-6,21,13),Comic.Mark.Tail,Cream);
            Avatar(new Rect(r.x-12,r.y-7,66,61),speaker,true);
            Label(new Rect(r.x+59,r.y+1,333,43),quip,21,Ink,strong);
            Comic.Paint(new Rect(r.xMax-24,r.y-4,38,34),Comic.Mark.Spark,Comic.Coral);
            GUI.color=tint;
            GUI.matrix=old;
        }

        void DrawStrike()
        {
            if(!striking||actorFx<0||impact<=.5f)return;
            var from=units[actorFx].center;
            var to=units[strikeAt].center;
            var vector=to-from;
            var matrix=GUI.matrix;
            Comic.Turn(from,Mathf.Atan2(vector.y,vector.x)*Mathf.Rad2Deg);
            var team=actorFx<3?Field.heroes:Field.foes;
            var color=Comic.Accent(team[actorFx%3].kind);
            float travel=Mathf.Clamp01((1-impact)/.34f);
            float reach=vector.magnitude*Mathf.SmoothStep(0,1,travel);
            float strength=Mathf.Sin(Mathf.PI*(1-impact)*2);
            float length=Mathf.Min(reach,vector.magnitude*.51f*strength);
            var swish=new Rect(from.x+reach-length,from.y-10,length,20);
            Comic.Paint(Offset(swish,-5,4),Comic.Mark.Speed,Fade(Ink,.7f*strength));
            Comic.Paint(swish,Comic.Mark.Speed,color);
            Comic.Paint(new Rect(swish.x-8,swish.y-6,length*.74f,5),Comic.Mark.Slash,Cream);
            Comic.Paint(new Rect(swish.x+16,swish.yMax+2,length*.6f,6),Comic.Mark.Slash,color);
            GUI.matrix=matrix;
        }

        // All timing follows contact, independently of whether a new die is already moving.
        static void ImpactBurst(Vector2 center,float progress,bool positive,bool heavy,int key)
        {
            if(progress>=.74f)return;
            var old=GUI.matrix;
            float t=progress/.74f;
            float outTime=1-t;
            float energy=Mathf.Min(1,outTime*2.7f);
            float size=(heavy?95:76)*Comic.Pop(t*.50f+.042f)*(1-.19f*t);
            var color=positive?Comic.Mint:heavy?Comic.Lime:Comic.Sun;
            var under=positive?Comic.Grape:Comic.Pink;
            Comic.Turn(center,(key%2==0?-12:9)+t*8);
            var star=new Rect(center.x-size,center.y-size*.72f,size*2,size*1.44f);
            Comic.Paint(Offset(star,7,5),Comic.Mark.Burst,Comic.Alpha(under,energy));
            Comic.Paint(star,Comic.Mark.Burst,Comic.Alpha(Ink,energy));
            Comic.Paint(Grow(star,-8),Comic.Mark.Burst,Comic.Alpha(color,energy));
            Comic.Paint(Grow(star,-16),Comic.Mark.Halftone,Comic.Alpha(Ink,.33f*energy));
            if(heavy)
            {
                Comic.Paint(new Rect(center.x-93,center.y-41,56,16),Comic.Mark.Speed,Comic.Alpha(Comic.Lime,energy));
                Comic.Paint(new Rect(center.x+38,center.y+35,67,13),Comic.Mark.Speed,Comic.Alpha(Comic.Pink,energy));
            }
            for(int i=0;i<7;i++)
            {
                float a=i*360f/7+key*19;
                GUI.matrix=old;
                Comic.Turn(center,a);
                float distance=size*(.52f+.59f*(1-outTime*outTime))+(i%3)*6;
                float side=(i%2==0?25:16)*energy;
                var chip=new Rect(center.x+distance,center.y-side/2,side,side);
                Comic.Paint(chip,i%2==0?Comic.Mark.Bolt:Comic.Mark.Spark,i%3==0?under:color);
            }
            GUI.matrix=old;
        }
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
            if(hp!=0 || shield!=0 && !d.expired)
                ImpactBurst(new Vector2(x,y+24),1-resultLife[key]/ResultDuration,
                    hp>0 || hp==0&&shield>0,hp<=-6 || shield<0&&hp<0,key);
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
            float stroke=size>26?2.75f:size<=16?1.35f:2;
            for(int x=-1;x<=1;x++)
            for(int y=-1;y<=1;y++)
                if(x!=0 || y!=0) Label(Offset(r,stroke*x,stroke*y),value,size,Ink,strong);
            Label(r,value,size,color,strong);
        }
    }
}
