using System;
using System.Collections.Generic;
using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        void DrawTitle()
        {
            Panel(new Rect(94,216,598,555),Cream,28);
            Label(new Rect(120,243,546,37),"Г Л А В А   1     /     O R I G A M I",18,Moss,strong);
            Label(new Rect(101,278,583,95),"Бумажный город",53,Ink,display);
            Label(new Rect(151,375,484,73),"«Мам, это целый город! Можно я оставлю его на уголке стола?»",23,Ink,regular);
            int y=466;
            if (run!=null)
            {
                Button(new Rect(166,y,454,59),"Продолжить   ·   "+Journey.Places[run.stage],Cmd.Load);
                y+=72;
            }
            Button(new Rect(166,y,454,59),run==null?"Начать путь":"Новая игра",Cmd.New,0,true,run==null?Moss:Ink);
            Button(new Rect(166,y+72,454,55),"Сложить лягушку",Cmd.Desk,0,run==null || run.page==Page.Map,Plum);
            Button(new Rect(166,y+140,216,52),"Как играть",Cmd.Manual,0,true,Ink);
            Button(new Rect(404,y+140,216,52),"Выход",Cmd.Quit,0,true,Ink);
            Portrait(Kind.Paper,new Rect(820,211,401,477));
            Portrait(Kind.Frog,new Rect(719,522,279,240));
            Portrait(Kind.Crane,new Rect(1120,377,244,217));
            Button(new Rect(1210,35,190,50),quiet?"Без звука":"Звук включён",Cmd.Quiet,0,true,Ink,17);
        }

        void Top(string name)
        {
            Panel(new Rect(32,31,569,68),Ink);
            Label(new Rect(52,31,529,68),name,30,Cream,display,TextAnchor.MiddleLeft);
            Button(new Rect(1268,35,138,54),"Пауза",Cmd.Pause,0,true,Ink);
            if (run.Edit && !wardrobe) Button(new Rect(1044,35,206,54),"Рюкзак",Cmd.Team);
            Panel(new Rect(828,35,196,54),Gold);
            Label(new Rect(828,35,196,54),"Монеты   "+run.coins,20,Ink,strong);
        }

        static readonly string[] TileName={"Отдых","Пресс","Лавка","Письмо","Находка"};
        static readonly string[] TileText={
            "Вернуть смятых и восстановить всем половину здоровья",
            "Улучшить один предмет отряда или из рюкзака",
            "Купить предмет за 3 монеты или пройти мимо",
            "Вернуть смятых и всем +5 здоровья или забрать ножницы",
            "Забрать ещё один предмет в рюкзак"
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
                    for (int j=2;j<10;j++) Marker(Vector2.Lerp(prev,pos,j/11f),4,i<=run.stage?Moss:Slate);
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
            if (run.page==Page.Upgrade) { DrawPress();return; }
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
                    Label(new Rect(120,401,1200,48),"Дальше — "+Journey.Places[run.stage],30,Ink,display);
                    Label(new Rect(120,447,1200,38),foeNames,20,Ink,strong);
                    for(int i=0;i<3;i++)
                    {
                        var tile=run.Path(i);
                        float x=119+i*407;
                        var r=new Rect(x,499,377,236);
                        Panel(r,Cream,23);
                        Label(new Rect(x+14,511,349,54),TileName[(int)tile],31,Ink,display);
                        Label(new Rect(x+21,564,335,79),TileText[(int)tile],21,Ink);
                        Button(new Rect(x+40,651,297,59),"Выбрать",Cmd.Fork,i,true,i==1?Plum:Moss);
                    }
                    string summary="";
                    foreach (var f in run.party) summary+=f.Name+"  "+(f.Alive?f.hp+"/"+f.max:"смята")+"      ";
                    Panel(new Rect(205,774,1030,60),Ink);
                    Label(new Rect(205,774,1030,60),summary,21,Cream,strong);
                }
                else
                {
                    Panel(new Rect(87,426,1266,368),Cream,22);
                    Label(new Rect(121,443,665,68),Journey.Places[run.stage],37,Ink,display,TextAnchor.MiddleLeft);
                    var opponents=EncounterPreview();
                    for (int j=0;j<opponents.Length;j++)
                    {
                        var f=opponents[j];
                        float x=112+j*197;
                        Portrait(f.kind,new Rect(x,520,186,117));
                        Label(new Rect(x,639,186,38),f.Name+"  "+f.hp,18,Ink,strong);
                    }
                    string prompt=run.stage==0?"«Убери эти бумажки!»\nПервой налетела Метёлка.":run.stage==7?
                        "«На моём столе должен быть порядок!»": "Перед боем проверь здоровье и снаряжение.";
                    Label(new Rect(719,450,594,82),prompt,23,Ink,strong);
                    for(int i=0;i<run.party.Count;i++)
                    {
                        var f=run.party[i];
                        float x=735+i*143;
                        Portrait(f.kind,new Rect(x,534,133,82));
                        Health(f,new Rect(x,624,128,26));
                        if (!f.active && f.Alive) Label(new Rect(x,650,128,29),"Резерв",15,Slate,strong);
                    }
                    Button(new Rect(125,698,290,61),"Сложить лягушку",Cmd.Desk,0,true,Plum);
                    Button(new Rect(432,698,275,61),"Мастерская",Cmd.Team,0,true,Ink);
                    Button(new Rect(746,698,557,61),"В бой    /    "+(run.stage+1)+" из 8",Cmd.Enter);
                    if (run.report.Length>0 && !run.report.Contains("\n"))
                    {
                        Box(new Rect(252,813,936,48),Cream,17);
                        Label(new Rect(252,813,936,48),run.report,18,Ink,strong);
                    }
                }
                return;
            }
            bool shop=run.page==Page.Market;
            if (run.page==Page.Prize || shop)
            {
                Top(shop?"Лавка у моста":"Победа!    +2 монеты");
                Panel(new Rect(216,156,1008,184),Cream,24);
                Label(new Rect(238,167,964,156),shop?"Выбери одну вещь. Цена — три монеты.":run.report,22,Ink,strong);
                for(int i=0;i<2;i++)
                {
                    var card=Book.Get(run.Offer(i));
                    Info(new Rect(222+i*516,373,480,260),card);
                    Button(new Rect(240+i*516,657,442,62),shop?"Купить за 3":"В рюкзак",Cmd.Pick,i,!shop||run.coins>=3);
                }
                Button(new Rect(450,758,540,55),shop?"Пройти мимо":"Вместо предмета взять монету",Cmd.Pick,2,true,Ink);
                return;
            }
            Panel(new Rect(226,185,988,545),Cream,23);
            switch(run.page)
            {
                case Page.Event:
                    Portrait(Kind.Paper,new Rect(292,253,239,301));
                    Label(new Rect(548,244,590,85),"Письмо от соседей",37,Ink,display);
                    Label(new Rect(572,320,537,194),"«Я помогу тебе расправить игрушки. Или одолжить ножницы для новых поделок?»",25,Ink);
                    Button(new Rect(275,591,433,68),"+5 всем и вернуть смятых",Cmd.Letter,0);
                    Button(new Rect(726,591,433,68),"Забрать ножницы",Cmd.Letter,1,true,Plum);
                    break;
                case Page.Lost:
                    Portrait(Kind.Queen,new Rect(580,207,280,244));
                    Label(new Rect(247,452,940,70),"Отряд смят",41,Ink,display);
                    Label(new Rect(270,525,900,53),"На карте остались прежние здоровье и вещи. Броски повторятся.",20,Ink);
                    Button(new Rect(331,614,372,60),"Изменить отряд",Cmd.Retry);
                    Button(new Rect(737,614,372,60),"В меню",Cmd.Title,0,true,Ink);break;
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
                    Label(new Rect(248,449,944,71),run.folds==0?"Королева расправила корону":run.folds==1?"Уголки сошлись":"Появилась грива",36,Ink,display);
                    Label(new Rect(274,516,890,71),"Из золотого листа получится новая фигурка.",22,Ink);
                    Button(new Rect(420,608,600,70),new[]{"Согнуть уголки","Сложить гриву","Поднять голову льва"}[run.folds],Cmd.Fold);
                    break;
                case Page.Won:
                    Portrait(Kind.Lion,new Rect(275,216,282,238));
                    Label(new Rect(555,222,623,66),"Город останется!",36,Ink,display);
                    Label(new Rect(563,305,612,160),run.report.TrimEnd(),19,Ink,strong);
                    Label(new Rect(275,520,890,61),"«Давай оставим ему этот уголок». Лев ждёт в резерве нового круга.",22,Ink);
                    Button(new Rect(285,611,393,62),"Новый круг",Cmd.More);
                    Button(new Rect(721,611,422,62),"В меню",Cmd.Title,0,true,Ink);break;
            }
        }

        void Info(Rect r,Card card)
        {
            var color=Dye[(int)card.Owner];
            Panel(r,Cream,16);
            Box(new Rect(r.x,r.y,r.width,58),color,13);
            Stamp(new Rect(r.x+17,r.y+11,36,36),card.Owner,Cream);
            Glyph(new Rect(r.xMax-55,r.y+11,36,36),card.Id);
            Fibres(Grow(r,-6));
            Label(new Rect(r.x+55,r.y,r.width-110,58),card.Name,26,Cream,display);
            Label(new Rect(r.x+10,r.y+65,r.width-20,34),Book.Names[(int)card.Owner]+"   /   Ячеек: "+card.Size+"   /   Кубиков: "+card.Cost,17,Ink,strong);
            Label(new Rect(r.x+10,r.y+103,r.width-20,34),card.Target+"   /   "+card.Rule,19,color,strong);
            Label(new Rect(r.x+21,r.y+135,r.width-42,74),card.Text,21,Ink);
            Label(new Rect(r.x+5,r.y+214,r.width-10,32),card.Cost==0?"Каждый ход":"Применений за ход: "+card.Uses,17,Slate,strong);
        }

        readonly List<Piece> inventory = new List<Piece>();
        List<Piece> UpgradeList()
        {
            inventory.Clear();
            foreach (var f in run.party)
                foreach (var p in f.kit) if (!p.plus) inventory.Add(p);
            foreach (var p in run.box) if (!p.plus) inventory.Add(p);
            return inventory;
        }

        void DrawPress()
        {
            Top("Пресс   /   одно улучшение");
            var list=UpgradeList();
            firstRow=Mathf.Clamp(firstRow,0,Math.Max(0,list.Count-6));
            Panel(new Rect(48,149,504,663),Cream,20);
            Label(new Rect(66,167,468,55),"Выбери предмет",32,Ink,display);
            Label(new Rect(69,223,461,63),"Личные и общие, включая надетые",19,Slate,regular);
            if (list.Count==0) Label(new Rect(81,355,438,129),"Все вещи уже улучшены.",21,Slate);
            for(int i=0;i<Math.Min(6,list.Count-firstRow);i++)
            {
                var p=list[i+firstRow];
                float y=296+i*68;
                var r=new Rect(78,y,444,56);
                if (chosen==p) Box(Grow(r,5),Gold,15);
                Button(r,p.Card.Name+"   /   "+p.Card.Size+" яч.",Cmd.Inspect,i,true,Dye[(int)p.Card.Owner],19,p);
                Stamp(new Rect(90,y+11,34,34),p.Card.Owner,Cream);
                Glyph(new Rect(472,y+11,34,34),p.id);
            }
            if (list.Count>6)
            {
                Button(new Rect(81,723,109,51),"Назад",Cmd.Next,-1,firstRow>0,Ink,16);
                Label(new Rect(197,723,200,51),(firstRow+1)+"–"+(firstRow+6)+" из "+list.Count,18,Ink,strong);
                Button(new Rect(401,723,113,51),"Далее",Cmd.Next,1,firstRow+6<list.Count,Ink,16);
            }
            if (chosen==null)
            {
                Panel(new Rect(597,255,777,241),Cream);
                Label(new Rect(620,290,730,170),"Сравни две версии. Изменится только выбранный экземпляр.",28,Ink,display);
            }
            else
            {
                Info(new Rect(590,187,389,261),chosen.Card);
                Info(new Rect(995,187,389,261),Book.Get(chosen.id,true));
                var owner=run.party.Find(x=>x.kit.Contains(chosen));
                Panel(new Rect(611,484,754,94),Cream);
                Label(new Rect(627,488,722,85),owner==null?"Сейчас в рюкзаке":owner.Name+(chosen.slot<0?"   /   в запасе":"   /   ячейка "+(chosen.slot+1)),21,Ink,strong);
                Button(new Rect(743,605,495,69),"Подтвердить улучшение",Cmd.Improve);
            }
            Button(new Rect(829,740,327,56),"К развилке",Cmd.Pack,0,true,Ink);
        }

        void DrawOverlay()
        {
            spots.Clear();
            Box(new Rect(-2000,-2000,5440,4900),Fade(Ink,.56f));
            if (manual)
            {
                Panel(new Rect(206,68,1028,760),Cream,24);
                Label(new Rect(250,93,940,68),"Как играть",40,Ink,display);
                Label(new Rect(265,168,910,537),
                    "Цель — дойти до замка и победить отряд Королевы. В мастерской у каждого героя четыре места. Большая вещь занимает столбец. Переноси вещи между рюкзаком и героем. Полоски отмечают общие вещи.\n\n"+
                    "Выбери героя, перетащи кубик на приём или нажми по очереди. Для пары добавь второй кубик на ту же карту. Для помощи выбери друга. Прицел держится до гибели врага. Без метки цель — самый раненый.\n\n"+
                    "Сгиб добавляет 2 к следующему удару. Щит принимает урон до начала своего хода. Клякса обходит щит, в начале хода наносит свой урон и уменьшается на 1. Слабость отнимает 2 у следующей атаки до конца хода. Сила усиливает следующий удар, по группе максимум на 1.\n\n"+
                    "С 7-го раунда все теряют 1, затем 2, 3 здоровья и так далее. Отдых или письмо вернут смятых вместе с их отложенным опытом.\n\n"+
                    "Q / E — герой, Tab — обзор, 1–6 — кубики, R — переброс, пробел — конец хода, Esc — назад. На геймпаде используй крестовину, A, B и бамперы.",21,Ink,regular,TextAnchor.MiddleLeft);
                Button(new Rect(534,730,372,61),"Понятно",Cmd.Close);
                return;
            }
            Panel(new Rect(441,196,558,506),Cream,22);
            Label(new Rect(474,234,492,79),confirm?"Новый путь?":"Пауза",41,Ink,display);
            if (confirm)
            {
                Label(new Rect(492,325,456,119),"Текущее прохождение будет заменено. Продолжить?",23,Ink);
                Button(new Rect(516,469,408,60),"Начать заново",Cmd.Yes,0,true,Red);
                Button(new Rect(516,552,408,60),"Отмена",Cmd.Close);
            }
            else
            {
                Button(new Rect(516,336,408,60),"Продолжить",Cmd.Close);
                Button(new Rect(516,417,408,60),"Как играть",Cmd.Manual);
                Button(new Rect(516,498,408,60),quiet?"Включить звук":"Выключить звук",Cmd.Quiet,0,true,Ink);
                Button(new Rect(516,579,408,60),"В меню",Cmd.Title,0,true,Ink);
            }
        }
    }
}
