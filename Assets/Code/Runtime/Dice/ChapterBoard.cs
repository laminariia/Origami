using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        static readonly string[] StopNames = {
            "Старт", "Монета", "Находка", "Бой", "Пресс", "Отдых", "Письмо", "Лавка", "Попутный ветер", "Корона"
        };
        static readonly string[] StopNotes = {
            "Нажми на красный кубик в лотке.",
            "Забери одну монету.",
            "Положи новую вещь в рюкзак.",
            "Здесь останавливаются все. Победа приносит две монеты.",
            "Бесплатно улучши одну вещь из рюкзака или снаряжения.",
            "Верни смятых и восстанови всем половину здоровья.",
            "Выбери ножницы или верни смятых и дай всем 5 здоровья.",
            "Выбери вещь или наклейку за 3 монеты.",
            "К следующему броску прибавятся две клетки.",
            "Победи Королеву и сделай три сгиба короны, чтобы открыть схему Льва."
        };

        void Mark(StopKind kind,Vector2 point,float radius)
        {
            if(kind==StopKind.Coin){Comic.Coin(point,radius);return;}
            if(!boardMarks)boardMarks=Resources.Load<Texture2D>("City/BoardMarks");
            var r=new Rect(point.x-radius,point.y-radius,radius*2,radius*2);
            GUI.DrawTextureWithTexCoords(r,boardMarks,new Rect((int)kind*.1f,0,.1f,1));
        }

        Vector2 BoardPoint(Vector3 p) => MousePoint(lens.WorldToScreenPoint(p));

        int DrawStops()
        {
            int hover=-1;
            float closest=float.MaxValue;
            for (int i=0;i<tray.spaces.Length;i++)
            {
                var cell=tray.spaces[i].position;
                var point=BoardPoint(cell);
                float r=Mathf.Clamp(Vector2.Distance(point,BoardPoint(cell+Route.right*.02f)),16,41);
                float dist=Vector2.Distance(pointer,point);
                if (dist<r*1.14f && dist<closest) { closest=dist; hover=i; }
                if (!run.CanLand(i)) continue;
                bool selected=i==destination || dist<r*1.14f;
                r=Mathf.Max(21,r);
                float rim=r+(selected?6:3)+1.5f*Mathf.Sin(5*ViewTime);
                Marker(point+Vector2.down*2,rim+2,Ink);
                Marker(point,rim,selected?Gold:Cream);
                Mark(Journey.StopAt(i),point,r);
                Add(new Rect(point.x-r,point.y-r,2*r,2*r),Cmd.Land,i);
            }
            if (run.space<run.Gate && run.travel==0)
            {
                var die=TableDie();
                if(die.Overlaps(Viewport))Add(die,Cmd.Throw);
            }
            return hover;
        }

        static string Steps(int count) => count+(count==1?" шаг":count<5?" шага":" шагов");

        Rect TableDie()
        {
            var position=tray.die.worldCenterOfMass;
            var point=BoardPoint(position);
            float side=Mathf.Max(58,Vector2.Distance(point,BoardPoint(position+Route.right*.044f)));
            return new Rect(point.x-side*.6f,point.y-side*.55f,side*1.2f,side*1.1f);
        }

        void Money(Rect r,int count,Color color,int size=24)
        {
            float radius=Mathf.Min(21,r.height*.38f);
            Comic.Coin(new Vector2(r.x+radius,r.center.y),radius);
            r.xMin+=radius*2+5;
            Label(r,count.ToString(),size,color,strong);
        }

        void Wallet(float right,float y)
        {
            var r=new Rect(right-122,y,122,57);
            Comic.Paint(Offset(r,4,4),Comic.Mark.Cut,Comic.Coral);
            Comic.Plate(r,Comic.Mint);
            Money(new Rect(r.x+12,y,98,57),run.coins,Ink,25);
        }

        void DrawTable()
        {
            var screen=Viewport;
            float left=screen.x+28, right=screen.xMax-29, top=screen.y+25;
            bool available=ChoosingStop&&!mailOpen;
            int hover=available?DrawStops():-1;
            var progress=new Rect(left,top,221,59);
            bool goal=available&&progress.Contains(pointer);
            Comic.Paint(Offset(progress,4,4),Comic.Mark.Banner,Comic.Coral);
            Comic.Plate(progress,goal?Gold:Ink,3,Comic.Mark.Banner);
            Mark(Journey.StopAt(run.Gate),new Vector2(left+33,top+29),23);
            Label(new Rect(left+58,top,150,56),"Бой "+(run.stage+1)+" из "+(Journey.Last+1),23,goal?Ink:Cream,display);
            Wallet(right,top);
            float y=screen.yMax-150;
            var team=new Rect(left,y,Mathf.Max(342,run.party.Count*124+32),122);
            bool teamHot=available&&team.Contains(pointer);
            float age=hoverFX.Age(team,teamHot);
            if(teamHot)Comic.Paint(Grow(team,6),Comic.Mark.Banner,Comic.Pink);
            Panel(team,teamHot?Gold:Cream);
            float slot=(team.width-28)/run.party.Count;
            for (int i=0;i<run.party.Count;i++)
            {
                var f=run.party[i];
                float x=team.center.x+(i-(run.party.Count-1)*.5f)*slot;
                var badge=new Rect(x-32,y+4,64,56);
                Avatar(Grow(badge,teamHot?4+(Comic.Pop(age+.04f)-1)*16:0),f.kind,f.active||teamHot);
                if (!f.active && f.Alive) Label(new Rect(x-48,y+65,96,25),"Резерв",16,Slate,strong);
                else Health(f,new Rect(x-47,y+65,94,24));
            }
            Label(new Rect(left+10,y+90,team.width-20,29),"Мастерская",17,Red,strong);
            if (!moving)
            {
                Add(team,Cmd.Team);
                var action=new Rect(right-308,screen.yMax-105,308,75);
                if (run.space==run.Gate) Button(action,"В бой",Cmd.Enter,size:26);
                else if (run.travel==0) Button(action,"Бросить кубик",Cmd.Throw,size:23);
                else Button(action,"Пройти "+Steps(destination-run.space),Cmd.Land,destination,size:23);
            }

            var zoom=new Rect(right-205,top,65,57);
            if(!moving)ZoomButton(zoom);
            if(available)
            {
                bool photo=PhotoTarget();
                bool learning=DrawBoardHint();
                if(goal)
                {
                    var r=new Rect(left,top+76,382,98);
                    Comic.Plate(r,Ink,3,Comic.Mark.Banner);
                    Label(Grow(r,-12),"Пройди все испытания королевы и сразись с ней!",21,Gold,strong);
                }
                else if(!photo&&!teamHot&&!zoom.Contains(pointer))
                {
                    if(!learning && announcing<=0 && hover>=0 && hover!=run.space)
                    {
                        var info=Journey.StopAt(hover);
                        var r=new Rect(405,top+2,590,87);
                        Comic.Plate(r,Ink,3,Comic.Mark.Banner);
                        Mark(info,new Vector2(r.x+48,r.center.y),29);
                        Label(new Rect(r.x+94,r.y+4,475,32),StopNames[(int)info],21,Gold,strong,TextAnchor.MiddleLeft);
                        Label(new Rect(r.x+94,r.y+33,462,47),StopNotes[(int)info],17,Cream,regular,TextAnchor.MiddleLeft);
                    }
                }
            }
            if(!moving)DrawInbox(right,top);
        }

        Texture2D turtlePlan;
        void PlanImage(Rect rect)
        {
            if (!turtlePlan) turtlePlan=Resources.Load<Texture2D>("City/TurtlePlan");
            GUI.DrawTexture(rect,turtlePlan);
            var caption=new Rect(rect.x+rect.width*.58f,rect.y+rect.height*.095f,rect.width*.22f,rect.height*.052f);
            Box(caption,Cream);
            Label(caption,"Схема фигурки",Mathf.RoundToInt(rect.height*.026f),Ink,strong);
        }

        void DrawPlan()
        {
            Box(new Rect(-2000,-2000,5440,4900),Fade(Ink,.73f));
            Panel(new Rect(164,29,1112,842),Cream);
            PlanImage(new Rect(180,45,1080,720));
            Button(new Rect(211,786,265,62),"Назад",Cmd.Plan,size:21);
            if (run.CanAssembleTurtle)
            {
                Label(new Rect(497,785,326,64),"Сложи фигурку и дай ей имя",18,Slate,strong);
                Button(new Rect(844,786,383,62),"Сложить черепаху",Cmd.Turtle,size:22);
            }
            else
            {
                var turtle=run.party.Find(f=>f.kind==Kind.Turtle);
                string status=turtle==null?"Схема открыта":turtle.Name+(turtle.active?" в отряде":turtle.Alive?" в резерве":" ждёт отдыха");
                Label(new Rect(494,786,331,62),status,18,Ink,strong);
                if(run.CanFold)Button(new Rect(844,786,383,62),"Сложить черепаху",Cmd.Scheme,(int)Kind.Turtle,size:22);
            }
        }

        bool FirstPlan => Awarded && run.RewardPlan==Kind.Turtle && run.CanAssembleTurtle;
    }
}
