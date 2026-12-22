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
            "Нажми на красный кубик в лотке или на кнопку броска.",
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
                var felt=tray.felt;
                var centre=BoardPoint(felt.transform.TransformPoint(felt.center));
                float w=Vector2.Distance(centre,BoardPoint(felt.transform.TransformPoint(felt.center+Vector3.right*.08f)));
                Add(new Rect(centre.x-w,centre.y-w*.73f,w*2,w*1.46f),Cmd.Throw);
            }
            return hover;
        }

        static string Steps(int count) => count+(count==1?" шаг":count<5?" шага":" шагов");

        void DrawTable()
        {
            if (mapRules) { DrawMapRules();return; }
            bool fight=run.space==run.Gate;
            int hover=moving?-1:DrawStops();
            bool rolled=run.travel>0;
            int at=rolled?destination:run.space;
            bool cleared=!fight && !rolled && run.space>0 && Journey.StopAt(run.space)==StopKind.Fight;
            var kind=Journey.StopAt(at);

            Comic.Paint(new Rect(27,24,354,90),Comic.Mark.Banner,Gold);
            Comic.Plate(new Rect(24,22,348,85),Ink);
            Comic.Paint(new Rect(29,25,87,75),Comic.Mark.Halftone,Fade(Cream,.33f));
            Mark(Journey.StopAt(run.Gate),new Vector2(70,64),31);
            string distance=fight?"":"   ·   "+Steps(run.Gate-run.space);
            Label(new Rect(116,28,246,30),"Бой "+(run.stage+1)+" из "+(Journey.Last+1)+distance,17,Gold,strong,TextAnchor.MiddleLeft);
            Label(new Rect(116,50,246,50),Journey.Places[run.stage],26,Cream,display,TextAnchor.MiddleLeft);

            Comic.Plate(new Rect(390,32,110,62),Comic.Mint);
            Mark(StopKind.Coin,new Vector2(425,63),21);
            Label(new Rect(449,34,41,58),run.coins.ToString(),22,Ink,strong);
            if (!moving)
            {
                var shortcut=new Rect(519,35,198,52);
                if(run.HasPlan(Kind.Lion)&&!run.party.Exists(f=>f.kind==Kind.Lion))
                    Button(shortcut,"Сложить льва",Cmd.Scheme,(int)Kind.Lion,size:18);
                else if(run.HasPlan(Kind.Crane)&&!run.party.Exists(f=>f.kind==Kind.Crane))
                    Button(shortcut,"Сложить журавля",Cmd.Scheme,(int)Kind.Crane,size:18);
                else if(run.HasTurtlePlan)Button(shortcut,"Схема черепахи",Cmd.Plan,size:18);
                Button(new Rect(735,35,162,52),closeView?"Отдалить":"Приблизить",Cmd.Look,size:18);
                Button(new Rect(907,35,215,52),"Сложить оригами",Cmd.Desk,size:18);
                Button(new Rect(1132,35,149,52),"Правила",Cmd.Rules,size:18);
                Button(new Rect(1291,35,125,52),"Пауза",Cmd.Pause,size:18);
            }

            var team=new Rect(24,756,342,122);
            bool teamHot=!moving&&team.Contains(pointer);
            float age=hoverFX.Age(team,teamHot);
            if(teamHot)Comic.Paint(Grow(team,6),Comic.Mark.Banner,Comic.Pink);
            Panel(team,teamHot?Gold:Cream);
            float slot=320f/run.party.Count;
            for (int i=0;i<run.party.Count;i++)
            {
                var f=run.party[i];
                float x=195+(i-(run.party.Count-1)*.5f)*slot;
                var badge=new Rect(x-32,760,64,56);
                Avatar(Grow(badge,teamHot?4+(Comic.Pop(age+.04f)-1)*16:0),f.kind,f.active||teamHot);
                if (!f.active && f.Alive) Label(new Rect(x-42,821,84,25),"Резерв",15,Slate,strong);
                else Health(f,new Rect(x-39,821,78,24));
            }
            Label(new Rect(36,846,318,29),"Мастерская",17,Red,strong);
            if (!moving) Add(team,Cmd.Team);

            if (moving) return;
            Panel(new Rect(386,756,1030,122),Cream);
            Comic.Paint(new Rect(1040,757,367,120),Comic.Mark.Banner,Ink);
            Comic.Paint(new Rect(1047,771,111,85),Comic.Mark.Halftone,Fade(Comic.Mint,.75f));
            string heading=StopNames[(int)kind];
            string body=StopNotes[(int)kind];
            var left=TextAnchor.MiddleLeft;
            if (rolled)
            {
                string roll=run.travel+(run.tailwind?" + 2":"");
                if (kind==StopKind.Fight || kind==StopKind.Crown) body="Мимо боя пройти нельзя. За победу дадут 2 монеты.";
                heading="Выпало "+roll+"   ·   "+heading;
                if (at!=run.Reach) heading+="   ·   остановка";
                Box(new Rect(407,784,66,66),Pale,12);
                PipDie(new Rect(410,787,60,60),run.travel,false);
                if (run.CanLand(run.Reach-1))
                {
                    Comic.Plate(new Rect(424,684,592,56),Ink,3,Comic.Mark.Banner);
                    Label(new Rect(436,684,568,56),"Раз между боями можно остановиться раньше.",19,Cream,strong);
                }
            }
            else
            {
                if (!fight) Mark(kind,new Vector2(442,817),37);
                if (cleared)
                {
                    heading="Победа   ·   +2 монеты";
                    body=run.report.Contains("Теперь с нами") ?
                        run.report.Substring(run.report.IndexOf("Теперь с нами",System.StringComparison.Ordinal)) :
                        "До следующего боя снова можно остановиться раньше.";
                    if (run.stage==1 && !run.HasTurtle) body="Открой схему черепахи и сложи её в мастерской.";
                    else if(run.stage==1 && run.HasTurtle)body="Яра подарила Копирку и Красную нить. Ищи их в коллекции.";
                    else if(run.stage==3&&!run.party.Exists(f=>f.kind==Kind.Crane))body="Схема Журавля ждёт в мастерской.";
                }
                else if (fight)
                {
                    var next=EncounterPreview();
                    Avatar(new Rect(402,778,78,76),next[0].kind,true);
                    heading=next.Length==1?"Соперник":"Соперники";
                    body=next[0].Name+"  "+next[0].hp;
                    for (int i=1;i<next.Length;i++) body+="     "+next[i].Name+"  "+next[i].hp;
                }
                else if (run.report.Length>0) body=run.report;
                else if (kind!=StopKind.Start) body="Можно бросать кубик и идти дальше.";
            }
            if (run.space==0)
            {
                heading=rolled?"Выпало 1   ·   Первый бой":"Первый ход   ·   "+run.party[0].Name;
                body=rolled?"Нажми на подсвеченные мечи, чтобы пройти одну клетку.":
                    "Брось красный кубик в лотке. В первый раз выпадет единица.";
            }
            else if (fight && run.stage==0)
            {
                heading="Первый бой   ·   "+EncounterPreview()[0].Name;
                body="Нажми «В бой». Научимся атаковать с помощью кубиков.";
            }
            Label(new Rect(494,765,558,47),heading,26,Ink,display,left);
            Label(new Rect(494,808,558,58),body,19,Slate,strong,left);
            if (fight) Button(new Rect(1074,781,318,72),"В бой",Cmd.Enter,size:25);
            else if (!rolled) Button(new Rect(1074,781,318,72),"Бросить кубик",Cmd.Throw,size:23);
            else
            {
                int steps=destination-run.space;
                Button(new Rect(1074,781,318,72),"Пройти "+Steps(steps),
                    Cmd.Land,destination,size:22);
            }
            if (hover>=0 && hover!=at)
            {
                var info=Journey.StopAt(hover);
                Comic.Plate(new Rect(410,110,620,91),Ink);
                Mark(info,new Vector2(462,156),30);
                Label(new Rect(512,116,499,33),StopNames[(int)info],21,Gold,strong,left);
                Label(new Rect(512,147,499,48),StopNotes[(int)info],17,Cream,regular,left);
            }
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

        bool FirstPlan => Awarded && run.stage==1 && run.CanAssembleTurtle;

        void DrawVictory()
        {
            Box(new Rect(-2000,-2000,5440,4900),Fade(Ink,.44f));
            Panel(new Rect(210,150,1020,600),Cream);
            Comic.Paint(new Rect(375,117,675,159),Comic.Mark.Speed,Comic.Sun);
            Headline(new Rect(446,161,548,81),"Победа!",52,Gold);
            Label(new Rect(260,249,920,37),Journey.Places[run.stage-1]+"    ·    +2 монеты",21,Red,strong);
            Box(new Rect(268,303,904,2),Pale);
            if (run.stage==1 && run.crowns==0 && run.HasTurtlePlan)
            {
                var hero=run.party[0];
                Avatar(new Rect(404,316,150,122),hero.kind,true);
                Label(new Rect(258,452,442,44),hero.Name+"   ·   Уровень "+hero.level,25,Ink,display);
                Label(new Rect(265,505,428,64),"Новый приём «"+hero.kit[hero.kit.Count-1].Card.Name+"»\nЗдоровье восстановлено",19,Slate,strong);
                Box(new Rect(719,340,2,225),Pale);
                var sheet=new Rect(813,327,294,196);
                PlanImage(sheet);
                Add(sheet,Cmd.Plan);
                Button(new Rect(761,540,398,51),FirstPlan?"Новая схема «Черепаха»":"Схема «Черепаха»",Cmd.Plan,size:19);
            }
            else if(run.stage==3 && run.crowns==0)
            {
                Label(new Rect(254,318,520,260),run.report.Trim(),20,Ink,strong);
                Box(new Rect(795,340,2,225),Pale);
                Avatar(new Rect(891,326,179,156),Kind.Crane,true);
                Label(new Rect(796,505,379,60),"Новая схема «Журавль»",23,Ink,display);
            }
            else Label(new Rect(265,327,910,262),run.report.Trim(),24,Ink,strong);
            if (FirstPlan || run.stage==3&&run.crowns==0)
            {
                Button(new Rect(281,632,398,69),"Вернуться на карту",Cmd.ReturnBoard,size:21);
                if(FirstPlan)Button(new Rect(761,632,398,69),"Сложить черепаху",Cmd.Turtle,size:23);
                else Button(new Rect(761,632,398,69),"Сложить журавля",Cmd.Scheme,(int)Kind.Crane,size:23);
            }
            else Button(new Rect(497,632,446,69),"Вернуться на карту",Cmd.ReturnBoard,size:23);
        }

        void DrawMapRules()
        {
            Box(new Rect(-2000,-2000,5440,4900),Fade(Ink,.49f));
            Panel(new Rect(138,58,1164,784),Cream);
            Headline(new Rect(371,79,698,73),"Ветер с озера",41,Comic.Mint);
            Label(new Rect(196,165,1048,81),
                "Брось кубик и нажми на подсвеченную клетку. Раз между боями можно остановиться раньше. Мечи и корону пропустить нельзя. Событие срабатывает только там, где ты остановишься.",21,Ink);
            for (int i=0;i<10;i++)
            {
                float x=182+(i/5)*548;
                float y=267+(i%5)*88;
                Box(new Rect(x,y,520,2),Pale);
                Mark((StopKind)i,new Vector2(x+35,y+46),30);
                Label(new Rect(x+84,y+4,435,35),StopNames[i],21,Ink,strong,TextAnchor.MiddleLeft);
                Label(new Rect(x+84,y+36,435,48),StopNotes[i],17,Slate,regular,TextAnchor.UpperLeft);
            }
            Label(new Rect(184,736,700,62),"← / →   выбор остановки      Пробел   бросок или ход",18,Slate,strong,TextAnchor.MiddleLeft);
            Button(new Rect(917,735,335,62),"Вернуться к полю",Cmd.Rules,size:20);
        }
    }
}
