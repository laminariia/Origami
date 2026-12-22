using System;
using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        void DrawTitle()
        {
            if (inviting)
            {
                Box(new Rect(-2000,-2000,5440,4900),Fade(Ink,.38f));
                Panel(new Rect(313,215,814,470),Cream);
                Headline(new Rect(361,232,718,83),"Первое оригами",45,Comic.Lime);
                Comic.Paint(new Rect(338,318,295,225),Comic.Mark.Burst,Comic.Lime);
                Portrait(Kind.Frog,new Rect(361,340,248,180));
                Label(new Rect(642,342,424,166),
                    "Сложи лягушку по подсказкам в мастерской. Дай ей имя и возьми в отряд. Вместе вы отправитесь в Бумажный город.",24,Ink,regular,TextAnchor.MiddleLeft);
                Button(new Rect(600,565,472,68),"Сложить лягушку",Cmd.Desk,size:23);
                Button(new Rect(368,565,210,68),"В меню",Cmd.Title,size:20);
                return;
            }

            DrawCover();
        }

        void Top(string name)
        {
            Comic.Plate(new Rect(32,24,1376,76),Ink,4,Comic.Mark.Sheet);
            Label(new Rect(56,24,564,76),name,30,Gold,display,TextAnchor.MiddleLeft);
            bool fork=!wardrobe && run.page==Page.Fork;
            string detail=wardrobe?"В отряде  "+run.Active+" из 3":
                fork || run.page==Page.Map?"Бой "+(run.stage+1)+" из "+(Journey.Last+1):null;
            Label(new Rect(624,24,240,76),detail,20,Cream,strong,TextAnchor.MiddleLeft);
            Label(new Rect(fork?872:1072,24,152,76),"Монеты  "+run.coins,20,Comic.Mint,strong,TextAnchor.MiddleRight);
            if (fork) Button(new Rect(1052,38,184,48),"Мастерская",Cmd.Team,size:18);
            Button(new Rect(1248,38,144,48),"Пауза",Cmd.Pause,size:18);
        }

        static readonly string[] TileAction={"Отдохнуть","К прессу","Зайти в лавку","Прочитать письмо","Забрать находку"};
        static readonly string[] TileText={
            "Смятые вернутся. Все восстановят половину здоровья.",
            "Бобр улучшит одну вещь из рюкзака или снаряжения героя.",
            "Купи одну вещь за 3 монеты или пройди мимо.",
            "Возьми ножницы или верни смятых и восстанови всем 5 здоровья.",
            "В рюкзак попадёт ещё одна вещь."
        };

        void DrawPath()
        {
            Vector2 prev=default;
            for (int i=0;i<=Journey.Last;i++)
            {
                var pos=new Vector2(138+166*i,318+Mathf.Sin(i*1.7f)*50);
                Color color=i<run.stage?Moss:i==run.stage?Red:i<=run.stage+3?Plum:Slate;
                if (i>0)
                {
                    for (int j=3;j<=8;j++) Marker(Vector2.Lerp(prev,pos,j/11f),4,i<=run.stage?Moss:Slate);
                }
                Marker(pos+new Vector2(2,5),36,Shadow);
                Marker(pos,36,Cream);
                Marker(pos,31,color);
                Label(new Rect(pos.x-28,pos.y-25,56,50),i<=run.stage+3?(i+1).ToString():"?",23,Cream,strong);
                if (i==run.stage) Portrait(Kind.Paper,new Rect(pos.x-45,pos.y-131,90,102));
                if (i==Journey.Last && i!=run.stage) Portrait(Kind.Queen,new Rect(pos.x-51,pos.y-143,102,116));
                prev=pos;
            }
        }

        Figure[] upcoming;
        int seenStage=-1,seenSeed,seenCrowns;
        Figure[] EncounterPreview()
        {
            if (seenStage!=run.stage || seenSeed!=run.seed || seenCrowns!=run.crowns)
            {
                seenStage=run.stage;
                seenSeed=run.seed;
                seenCrowns=run.crowns;
                upcoming=Journey.Encounter(seenStage,seenSeed,seenCrowns);
            }
            return upcoming;
        }

        void DrawJourney()
        {
            if (ShowingShop) { DrawShop();return; }
            if (run.page==Page.Upgrade) { DrawPress();return; }
            if (run.tabletop && run.page==Page.Map) { DrawTable(); return; }
            if (run.page==Page.Map || run.page==Page.Fork)
            {
                bool fork=run.page==Page.Fork;
                Top(fork?"Развилка":"Путь к Королеве");
                DrawPath();
                if (fork)
                {
                    var next=EncounterPreview();
                    string foeNames=next[0].Name;
                    for(int j=1;j<next.Length;j++) foeNames+=", "+next[j].Name;
                    Panel(new Rect(88,428,1264,412),Cream);
                    Label(new Rect(120,444,544,56),Journey.Places[run.stage],32,Ink,display,TextAnchor.MiddleLeft);
                    Label(new Rect(676,444,644,56),foeNames,21,Slate,strong,TextAnchor.MiddleRight);
                    Box(new Rect(120,516,1200,2),Pale);
                    for(int i=0;i<3;i++)
                    {
                        int tile=(int)run.Path(i);
                        float x=120+i*408;
                        if (i>0) Box(new Rect(x-13,544,2,152),Pale);
                        Label(new Rect(x+12,532,360,96),TileText[tile],21,Ink);
                        Button(new Rect(x+24,644,336,56),TileAction[tile],Cmd.Fork,i,size:21);
                    }
                    Box(new Rect(120,728,1200,2),Pale);
                    for(int i=0;i<run.party.Count;i++)
                    {
                        var f=run.party[i];
                        float x=720+(i-run.party.Count*.5f)*284;
                        Avatar(new Rect(x+22,749,75,65),f.kind,f.active);
                        Label(new Rect(x+116,748,144,32),f.Name,19,Ink,strong);
                        Health(f,new Rect(x+116,784,144,24));
                    }
                }
                else
                {
                    Panel(new Rect(87,426,1266,368),Cream,22);
                    Label(new Rect(120,444,584,68),Journey.Places[run.stage],37,Ink,display);
                    Box(new Rect(719,460,2,296),Pale);
                    var opponents=EncounterPreview();
                    for (int j=0;j<opponents.Length;j++)
                    {
                        var f=opponents[j];
                        float x=412+(j-(opponents.Length-1)*.5f)*196-93;
                        Portrait(f.kind,new Rect(x,520,186,117));
                        Label(new Rect(x,639,186,38),f.Name+"  "+f.hp,18,Ink,strong);
                    }
                    string prompt=run.stage==0?"«Убери эти бумажки!»\nПервой налетела Метёлка.":run.stage==Journey.Last?
                        "«На моём столе должен быть порядок!»":"Наш отряд";
                    Label(new Rect(736,444,584,76),prompt,23,Ink,strong);
                    for(int i=0;i<run.party.Count;i++)
                    {
                        var f=run.party[i];
                        float x=1028+(i-(run.party.Count-1)*.5f)*144-64;
                        Avatar(new Rect(x+21,534,91,77),f.kind,f.active);
                        Health(f,new Rect(x,624,128,26));
                        if (!f.active && f.Alive) Label(new Rect(x,650,128,29),"Резерв",15,Slate,strong);
                    }
                    Button(new Rect(120,696,284,64),"Сложить оригами",Cmd.Desk);
                    Button(new Rect(420,696,284,64),"Мастерская",Cmd.Team);
                    Button(new Rect(736,696,584,64),"В бой",Cmd.Enter,size:24);
                    if (run.report.Length>0 && !run.report.Contains("\n"))
                    {
                        Box(new Rect(252,813,936,48),Cream,17);
                        Label(new Rect(252,813,936,48),run.report,18,Ink,strong);
                    }
                }
                return;
            }
            Panel(new Rect(226,185,988,545),Cream,23);
            switch(run.page)
            {
                case Page.Event:
                    Portrait(Kind.Paper,new Rect(292,253,239,301));
                    Headline(new Rect(548,242,594,74),"Письмо от соседей",36,Gold);
                    Label(new Rect(572,320,537,194),"«Помочь тебе расправить фигурки? Или дать ножницы для новых поделок?»",25,Ink);
                    Button(new Rect(275,591,433,68),"+5 всем и вернуть смятых",Cmd.Letter,0);
                    Button(new Rect(726,591,433,68),"Забрать ножницы",Cmd.Letter,1);
                    break;
                case Page.Lost:
                    Portrait(Kind.Queen,new Rect(580,207,280,244));
                    Headline(new Rect(424,449,592,68),"Отряд смят",39,Comic.Coral);
                    Label(new Rect(270,525,900,53),"На карте остались прежние здоровье и вещи. Броски повторятся.",20,Ink);
                    Button(new Rect(331,614,372,60),"Изменить отряд",Cmd.Retry);
                    Button(new Rect(737,614,372,60),"В меню",Cmd.Title);break;
                case Page.Crown:
                    if (run.folds==0) Portrait(Kind.Queen,new Rect(580,206,275,235));
                    else
                    {
                        var previous=GUI.matrix;
                        Pivot(new Vector2(720,333),run.folds==1?45:0);
                        Panel(new Rect(632,245,176,176),Gold,3);
                        Fibres(new Rect(632,245,176,176));
                        Line(new Vector2(632,245),new Vector2(808,421),3,Cream);
                        Line(new Vector2(808,245),new Vector2(632,421),3,Cream);
                        GUI.matrix=previous;
                        if (run.folds==2) Portrait(Kind.Lion,new Rect(648,251,144,165));
                    }
                    Headline(new Rect(281,442,878,66),run.folds==0?"Королева расправила корону":run.folds==1?"Уголки сошлись":"Появилась грива",35,Gold);
                    Label(new Rect(274,516,890,71),"Из золотого листа получится новая фигурка.",22,Ink);
                    Button(new Rect(420,608,600,70),new[]{"Согнуть уголки","Сложить гриву","Поднять голову льва"}[run.folds],Cmd.Fold);
                    break;
                case Page.Won:
                    Portrait(Kind.Lion,new Rect(275,216,282,238));
                    Headline(new Rect(555,222,623,66),"Город останется!",36,Gold);
                    Label(new Rect(563,305,612,160),run.report.TrimEnd(),19,Ink,strong);
                    if(run.tabletop)
                    {
                        string message=run.party.Exists(f=>f.kind==Kind.Lion)?"Схема Льва останется в мастерской.":
                            "Открыта схема Льва. Её можно сложить и на следующем круге.";
                        Label(new Rect(253,499,910,72),message,22,Ink);
                        Button(new Rect(272,611,278,62),"Новый круг",Cmd.More,size:21);
                        Button(new Rect(566,611,326,62),"Сложить льва",Cmd.Scheme,(int)Kind.Lion,size:21);
                        Button(new Rect(908,611,248,62),"В меню",Cmd.Title,size:21);
                        break;
                    }
                    Label(new Rect(275,520,890,61),"Лев ждёт в резерве нового круга.",22,Ink);
                    Button(new Rect(285,611,393,62),"Новый круг",Cmd.More);
                    Button(new Rect(721,611,422,62),"В меню",Cmd.Title);break;
            }
        }

        void Info(Rect r,Card card)
        {
            CardFace(new Rect(r.x,r.y,r.width,r.height-45),card);
            CardLegend(new Rect(r.x,r.yMax-36,r.width,36),card);
        }

        void DrawOverlay()
        {
            spots.Clear();
            Box(new Rect(-2000,-2000,5440,4900),Fade(Ink,.56f));
            if (manual)
            {
                Panel(new Rect(164,48,1112,804),Cream);
                Headline(new Rect(201,68,335,66),"Как играть",34,Comic.Mint);
                Label(new Rect(540,72,688,64),"Доберись до замка и победи отряд Королевы.",21,Slate,strong,TextAnchor.MiddleRight);
                void Row(int y,string heading,string body)
                {
                    Box(new Rect(212,y,1016,2),Pale);
                    Label(new Rect(212,y+16,204,44),heading,24,Ink,display,TextAnchor.MiddleLeft);
                    Label(new Rect(432,y+16,796,88),body,20,Ink,regular,TextAnchor.UpperLeft);
                }
                Row(156,"Мастерская","У героя четыре места. Большая вещь занимает столбец. Перетащи вещь из рюкзака или нажми на неё, затем на место. Три полоски означают, что вещь подходит всем.");
                Row(272,"Кубики","Кубик можно положить на поле или на карту. Нажми по очереди на кубик и карту, чтобы сделать то же без перетаскивания. Для пары повтори. Повторный клик по верхнему кубику открывает нижний.");
                Row(388,"Прицел","Нажми на врага для прицела. Нажми ещё раз, чтобы снова бить самого раненого. Лупа у имени покажет карты врага. Осмотр сохраняет прицел и выбранные кубики.");
                Row(504,"В бою","Наведи курсор на значок на карточке или фигурке, чтобы узнать его эффект. С 7-го раунда все теряют здоровье. Сначала по 1, потом по 2, по 3 и так далее. Отдых или письмо вернут смятых и их опыт.");
                Row(620,"Управление","Q/E — герои, Tab — обзор, F1–F3 — прицел, I — осмотр. 1–6 — кубики, R — переброс, A/Z и S/X — карты. Пробел завершает ход. Стрелки ↑/↓ и Enter выбирают кнопки. На геймпаде — крестовина, A, B и бамперы.");
                if(InFight) Button(new Rect(323,756,389,60),"Подсказки заново",Cmd.ReplayTips);
                Button(new Rect(InFight?742:536,756,368,60),"Понятно",Cmd.Close);
                return;
            }
            Panel(new Rect(441,196,558,506),Cream,22);
            Headline(new Rect(471,218,498,79),confirm?"Новый путь?":"Пауза",41,Gold);
            if (confirm)
            {
                Label(new Rect(492,325,456,119),"Прежняя игра будет заменена, когда первая фигурка войдёт в отряд.",23,Ink);
                Button(new Rect(516,469,408,60),"Начать заново",Cmd.Yes);
                Button(new Rect(516,552,408,60),"Отмена",Cmd.Close);
            }
            else
            {
                Button(new Rect(516,336,408,60),"Продолжить",Cmd.Close);
                Button(new Rect(516,417,408,60),"Как играть",Cmd.Manual);
                Button(new Rect(516,498,408,60),"Настройки",Cmd.Settings);
                Button(new Rect(516,579,408,60),"В меню",Cmd.Title);
            }
        }
    }
}
