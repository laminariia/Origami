using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        int resultFrame=-2;
        float resultSince;

        float ResultBackdrop(bool won)
        {
            if(Time.frameCount-resultFrame>1)resultSince=ViewTime;
            resultFrame=Time.frameCount;
            float age=ViewTime-resultSince;
            var accent=won?Comic.Mint:Comic.Coral;
            Box(new Rect(-2000,-2000,5440,4900),Fade(Ink,.71f));
            var matrix=GUI.matrix;
            Comic.Turn(new Vector2(720,440),0,Comic.Pop(age+.04f));
            Comic.Paint(new Rect(115,81,1210,721),Comic.Mark.Blast,won?Gold:Red);
            Comic.Paint(new Rect(167,125,1106,637),Comic.Mark.Blast,accent);
            var card=new Rect(291,153,858,599);
            Comic.Paint(Offset(card,9,10),Comic.Mark.Banner,accent);
            Comic.Paint(card,Comic.Mark.Banner,Ink);
            Comic.Paint(new Rect(349,202,311,283),Comic.Mark.Halftone,Fade(accent,.24f));
            GUI.matrix=matrix;
            Headline(new Rect(416,105,608,118),won?"Победа!":"Поражение",64,won?Gold:Comic.Coral);
            return age;
        }

        void DrawVictory()
        {
            float age=ResultBackdrop(true);
            bool finale=run.page==Page.Won;
            Kind plan=finale&&run.crowns==1?Kind.Lion:run.RewardPlan;
            bool sheet=plan!=Kind.Any;
            var prize=new Rect(370,247,700,390);
            Comic.Plate(prize,Cream,5,Comic.Mark.Cut);
            Comic.Paint(new Rect(385,269,270,240),Comic.Mark.Halftone,Fade(Gold,.52f));
            if(sheet)
            {
                var image=new Rect(417,307,279,186);
                Comic.Paint(Grow(image,31),Comic.Mark.Burst,Comic.Accent(plan));
                if(plan==Kind.Turtle)
                {
                    Add(image,Cmd.Plan);
                    Comic.Plate(Grow(image,Hovered(image)?7:3),Hovered(image)?Gold:Ink);
                    PlanImage(image);
                }
                else Avatar(new Rect(461,314,183,161),plan,true);
                Label(new Rect(718,308,278,57),"Новый чертёж",26,Slate,strong);
                Label(new Rect(704,356,306,67),"«"+PlanName(plan)+"»",38,Ink,display);
                Comic.Plate(new Rect(807,431,100,51),Comic.Accent(plan),2,Comic.Mark.Badge);
                Label(new Rect(807,431,100,51),"×1",30,Ink,strong);
                Line(new Vector2(433,518),new Vector2(1005,509),3,Ink);
            }
            else
            {
                Comic.Paint(new Rect(456,267,528,248),Comic.Mark.Speed,Gold);
                Comic.Paint(new Rect(519,267,402,235),Comic.Mark.Burst,Comic.Coral);
            }
            var coin=sheet?new Vector2(587,563):new Vector2(720,392+4*Mathf.Sin(age*3));
            var old=GUI.matrix;
            Comic.Turn(coin,sheet?0:4*Mathf.Sin(age*2.7f),Comic.Pop(age-.025f));
            Comic.Coin(coin,sheet?31:96);
            GUI.matrix=old;
            Label(sheet?new Rect(638,531,249,63):new Rect(486,502,468,81),"Монета   ×2",sheet?32:46,Ink,display);
            for(int i=0;i<6;i++)
            {
                float s=43+10*Mathf.Sin(age*3+i*2);
                var star=new Rect((i%2==0?342:1098)-s/2,274+i/2*151-s/2,s,s);
                Comic.Paint(Offset(star,4,4),Comic.Mark.Spark,Ink);
                Comic.Paint(star,Comic.Mark.Spark,i%3==0?Gold:Cream);
            }
            if(finale)
            {
                Button(new Rect(351,675,357,77),"Сложить льва",Cmd.Scheme,(int)Kind.Lion,size:24);
                Button(new Rect(729,673,368,80),"Получить",Cmd.More,size:30);
                Label(new Rect(441,776,558,47),"Дальше — новый круг",20,Cream,strong);
            }
            else Button(new Rect(512,674,416,84),"Получить",Cmd.ReturnBoard,size:32);
        }

        void DrawDefeat()
        {
            float age=ResultBackdrop(false);
            var matrix=GUI.matrix;
            Comic.Turn(new Vector2(720,480),0,Comic.Pop(age-.03f));
            Comic.Paint(new Rect(363,252,720,391),Comic.Mark.Blast,Comic.Coral);
            Comic.Paint(new Rect(405,295,649,329),Comic.Mark.Blast,Gold);
            Comic.Paint(new Rect(449,340,509,273),Comic.Mark.Halftone,Fade(Red,.54f));
            Comic.Plate(new Rect(369,482,703,156),Paper,5,Comic.Mark.Smoke);
            Protester(510,583,.81f,-1,age+1);
            Protester(933,586,.87f,1,age+2);
            Protester(717,617,1.31f,-1,age);
            GUI.matrix=matrix;

            var shout=new Rect(323,237,325,157);
            Comic.Turn(shout.center,-9+2*Mathf.Sin(age*4),Comic.Pop(age-.1f));
            Comic.Plate(shout,Gold,5,Comic.Mark.Blast);
            Comic.Italic(shout.center.y);
            Outline(shout,"LOSER!",42,Comic.Coral);
            GUI.matrix=matrix;
            var curse=new Rect(841,245,237,125);
            Comic.Turn(curse.center,8+2*Mathf.Sin(age*4+1),Comic.Pop(age-.14f));
            Comic.Paint(new Rect(911,342,58,66),Comic.Mark.Tail,Ink);
            Comic.Plate(curse,Gold,5,Comic.Mark.Smoke);
            Comic.Paint(new Rect(917,338,42,55),Comic.Mark.Tail,Gold);
            Label(curse,"#@!",48,Ink,display);
            GUI.matrix=matrix;
            Button(new Rect(512,674,416,84),run.tabletop?"На старт":"Ещё раз",Cmd.Retry,size:32);
        }

        static void Protester(float x,float y,float zoom,int side,float age)
        {
            var matrix=GUI.matrix;
            float step=Mathf.Sin(age*8);
            GUI.matrix=matrix*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.Euler(0,0,3*step),
                new Vector3(side*zoom,zoom,1));
            void Stroke(float a,float b,float c,float d,float width,Color color) =>
                Line(new Vector2(a,b),new Vector2(c,d),width,color);
            void Oval(float a,float b,float w,float h) =>
                Comic.Plate(new Rect(a-w/2,b-h/2,w,h),Cream,3,Comic.Mark.Disk);

            float lift=12*Mathf.Max(0,step);
            Stroke(-11,-48,-28,-5,15,Ink);
            Stroke(10,-48,32,-6-lift,15,Ink);
            Oval(-32,-5,31,14);
            Oval(36,-6-lift,34,16);
            float bob=4*Mathf.Abs(step);
            Oval(0,-60-bob,60,67);
            Stroke(-18,-65,-63,-48-bob,14,Ink);
            Oval(-64,-49-bob,31,25);
            Stroke(18,-62,77,-103-bob,21,Ink);
            Stroke(18,-62,77,-103-bob,10,Cream);
            Oval(0,-111-bob,113,99);
            for(int i=-1;i<=1;i+=2)
            {
                Stroke(i*36,-124-bob,i*8,-114-bob,6,Ink);
                Stroke(i*20,-116-bob,i*19,-102-bob,7,Ink);
            }
            Stroke(-18,-83-bob,0,-94-bob,6,Ink);
            Stroke(0,-94-bob,18,-84-bob,6,Ink);

            float fist=-119-9*step;
            Oval(87,fist,68,63);
            for(int i=0;i<3;i++)Oval(66+i*19,fist-17+i*3,23,32);
            Oval(69,fist+6,38,22);
            var anger=new Vector2(39,-157-bob);
            for(int i=0;i<4;i++)
            {
                Comic.Turn(anger,90);
                Stroke(anger.x+4,anger.y-17,anger.x+6,anger.y-6,5,Red);
                Stroke(anger.x+5,anger.y-6,anger.x+17,anger.y-4,5,Red);
            }
            GUI.matrix=matrix;
        }
    }
}
