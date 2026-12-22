#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using Origami.Core.Dice;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        IEnumerator BoardTour()
        {
            Journey Copy(string key)=>new ChapterSave(Path.Combine(ProofPath,key+".json")).Load()
                ??throw new InvalidOperationException("Run the lake intro and folds first");
            IEnumerator Still(string name,int frames)
            {
                yield return FilmWait(frames);
                yield return Shot("board-"+name);
            }
            IEnumerator Wheel(float delta)
            {
                var pixel=Margin+pointer*Scale;
                InputSystem.QueueStateEvent(filmMouse,new MouseState {
                    position=new Vector2(pixel.x,Screen.height-pixel.y),scroll=Vector2.up*delta });
                yield return FilmWait(12);
            }

            // Reuse a real work on a fresh route. Never write to the source fixtures.
            run=Copy("deferred");
            var starter=run.party[0];
            run.party[0]=new Figure(starter.kind){nickname=starter.nickname,work=starter.work,paper=starter.paper,stickers=starter.stickers};
            run.stage=run.space=run.lessons=run.coins=run.readPlans=0;
            run.report="";
            file=new ChapterSave(Path.Combine(ProofPath,"map-tour.json"));
            ReadPortrait();Resume();Save();
            yield return Still("wheel",40);
            if(boardHint!=TriedWheel)throw new InvalidOperationException("Intro wheel");
            yield return Wheel(120);
            if(boardHint!=TriedTray||BoardZoom<=0)throw new InvalidOperationException("Wheel did not zoom");
            yield return Still("zoom",11);
            yield return Wheel(-120);
            yield return Glide(TableDie().center,17);
            yield return Still("throw",14);
            if(Hit(TableDie().center).cmd!=Cmd.Throw || BoardZoom!=0)throw new InvalidOperationException("Die projection");
            yield return ClickAt(Cmd.Throw,duration:1);
            yield return new WaitUntil(()=>!TableMoving);
            yield return Still("roll",23);
            if(rollLife<=0||run.travel!=1)throw new InvalidOperationException("Roll receipt");
            yield return ClickAt(Cmd.Land,1);
            yield return new WaitUntil(()=>!TableMoving);
            yield return Still("gate",19);
            if(!recording)
            {
                Back();
                yield return Still("pause",12);
                if(spots.Count!=3 || Where(Cmd.Settings).y-Where(Cmd.Close).y!=81 ||
                    Where(Cmd.Title).y-Where(Cmd.Settings).y!=81)
                    throw new InvalidOperationException("Unexpected gap in the pause menu");
                yield return ClickAt(Cmd.Close);
            }
            yield return Glide(new Vector2(Viewport.x+111,Viewport.y+53),14);
            yield return Still("goal",22);
            yield return Glide(Where(Cmd.Photo),16);
            yield return Still("hover",14);
            yield return ClickAt(Cmd.Photo,duration:1);
            if(!photoCamera)throw new InvalidOperationException("Portrait not opened");
            yield return Glide(new Vector2(353,449),14);
            yield return Still("photo",30);
            yield return Glide(pointer,2,true);
            yield return Glide(new Vector2(708,426),29,true);
            yield return Still("back",13);
            yield return Glide(new Vector2(1073,449),32,true);
            yield return Glide(pointer,2);
            if(Mathf.Abs(photoTurn.x)<355)throw new InvalidOperationException("Incomplete photo turn");
            yield return Still("turn",12);
            yield return ClickAt(Cmd.Close);
            if(photoCamera||pause||run.space!=1||run.travel!=0)throw new InvalidOperationException("Inspection changed board");
            yield return ClickAt(Cmd.Enter);
            yield return new WaitUntil(()=>!TableMoving);
            Field.foes[0].hp=1;
            Field.dice=new[]{4,1,0,0,0,0};
            yield return FilmWait(10);
            yield return ClickAt(Cmd.Ally);
            yield return ClickAt(Cmd.Die);
            yield return ClickAt(Cmd.Card);
            yield return FilmWait(39);
            if(!ShowingLevel)throw new InvalidOperationException("Level after first victory");
            yield return Still("level",32);
            yield return ClickAt(Cmd.Level);
            yield return Still("reward",42);
            yield return ClickAt(Cmd.ReturnBoard);
            yield return new WaitUntil(()=>!TableMoving);
            yield return Still("new",22);
            if(announcing<=0||!run.Unread(Kind.Turtle)||run.coins!=2)throw new InvalidOperationException("Missing announcement");
            yield return Still("badge",89);
            if(announcing>0)throw new InvalidOperationException("Stale announcement");
            yield return ClickAt(Cmd.Inbox);
            yield return Still("mail",23);
            yield return TapAt(Where(Cmd.OpenPlan,(int)Kind.Turtle)+Vector2.right*154);
            if(!planOpen||file.Load().Unread(Kind.Turtle))throw new InvalidOperationException("Mail read state");
            yield return Still("plan",17);
            yield return ClickAt(Cmd.Plan);
            run.stage=2;run.space=8;run.page=Page.Market;run.coins=4;
            Save();Resume();
            yield return Still("shop",23);
            yield return Glide(Where(Cmd.BuySticker,(int)Sticker.Seal),14);
            yield return Still("price",19);
            yield return ClickAt(Cmd.BuySticker,(int)Sticker.Seal,duration:1);
            if(run.coins!=1||run.collected!=Sticker.Seal)throw new InvalidOperationException("Stamp price");
            run=Copy("late");
            run.stage=3;run.space=16;run.travel=0;run.page=Page.Map;run.battle=null;
            notice=null;
            ClearSheet();ReadPortrait();Resume();Save();
            yield return Still("squad",28);
            yield return ClickAt(Cmd.Inbox);
            yield return Still("letters",20);
            yield return ClickAt(Cmd.Inbox);
            yield return ClickAt(Cmd.Team);
            yield return Still("pack",27);
            yield return ClickAt(Cmd.Collection);
            yield return new WaitUntil(()=>!loading);
            if(!workshop.NotebookOpen||workshop.PieceCount!=4)throw new InvalidOperationException("All origami");
            yield return Still("collection",25);
            var area=Screen.safeArea;
            float scale=Mathf.Min(area.width/1050f,area.height/710f);
            IEnumerator TapAt(Vector2 point)
            {
                yield return Glide(point,9);yield return Glide(point,2,true);
                yield return Glide(point,2);yield return FilmWait(8);
            }
            yield return TapAt(MousePoint(area.center+new Vector2(356,313)*scale));
            yield return TapAt(MousePoint(area.max-new Vector2(120,39)*scale));
            yield return new WaitUntil(()=>!loading);
            if(workshop||wardrobe)throw new InvalidOperationException("Back from collection");
            yield return ClickAt(Cmd.Enter);
            yield return new WaitUntil(()=>!TableMoving);
            yield return FilmWait(15);
            foreach(var foe in Field.foes)foe.hp=0;
            yield return new WaitUntil(()=>ShowingLevel);
            if(openingCount!=3)throw new InvalidOperationException("Missing participants");
            var settled=JsonUtility.ToJson(run);
            while(ShowingLevel)
            {
                yield return Still("xp-"+openingIndex,35);
                yield return ClickAt(Cmd.Level);
            }
            if(JsonUtility.ToJson(run)!=settled)throw new InvalidOperationException("Duplicate reward");
            yield return Still("coins",35);
            yield return ClickAt(Cmd.ReturnBoard);
            yield return new WaitUntil(()=>!TableMoving);
            run.space=run.Gate;
            RestorePiece();Save();
            yield return FilmWait(20);
            yield return ClickAt(Cmd.Enter);
            yield return new WaitUntil(()=>!TableMoving);
            yield return FilmWait(15);
            foreach(var hero in Field.heroes)hero.hp=0;
            yield return new WaitUntil(()=>run.page==Page.Lost&&!TableMoving);
            yield return Still("lost",38);
            yield return ClickAt(Cmd.Retry);
            yield return Still("home",28);
            if(run.stage!=0||tray.Space!=0||boardHint!=0||file.Load().works.Count!=4)throw new InvalidOperationException("Return home");
            Debug.Log("PROBE map UX complete, wheel/roll/photo/reward/mail/shop/collection/loss");
        }
    }
}
#endif
