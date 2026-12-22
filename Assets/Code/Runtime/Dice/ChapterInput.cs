using Origami.Runtime.FirstPlayable;
using System;
using System.Collections.Generic;
using Origami.Core.Dice;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        enum Cmd { None, New, Desk, Load, Pause, Close, Title, Quit, Quiet, Music, Discard, Manual, Yes,
            Settings, WindowMode, Resolution, ApplyDisplay, Throw, Land, Look, Inbox, OpenPlan, Photo, Collection, Plan, Turtle, Scheme, BuySticker, ReturnBoard,
            Enter, Pick, Fork, Letter, Fold, More, Team, Hero, Toggle, Slot, Pocket, Inspect, Store, Next, Improve, PressView,
            Die, Card, Ally, Foe, Shift, Overview, InspectFoe, Return, Reroll, End, Speed, Cancel, Retry, Back, Pack, Level, SkipTips, ReplayTips, Gentle }
        readonly struct Spot
        {
            public readonly Rect rect;
            public readonly Cmd cmd;
            public readonly int id;
            public readonly Piece piece;
            public Spot(Rect rect,Cmd cmd,int id=0,Piece piece=null)
            { this.rect=rect; this.cmd=cmd; this.id=id; this.piece=piece; }
        }
        Spot Hit(Vector2 at)
        {
            for (int i=spots.Count-1;i>=0;i--) if (spots[i].rect.Contains(at)) return spots[i];
            if (inviting && !settings && !loading && !workshop && new Rect(0,300,1440,600).Contains(at))
                return new Spot(default,Cmd.Desk);
            return default;
        }
        void Add(Rect rect,Cmd action,int id=0,Piece piece=null) => spots.Add(new Spot(rect,action,id,piece));
        bool Dragging => pressed.cmd==Cmd.Die && Vector2.SqrMagnitude(pointer-origin)>64;
        int pressVersion;
        int inspecting=-1;
        Vector2 grabOffset;
        void Pointer(Vector2 at,bool down,bool up,bool cancel)
        {
            if (introActive)
            {
                if (cancel || down && SkipRect.Contains(at)) skipIntro=true;
                else if (down && introTime<4.2f && MotionRect.Contains(at)) SetGentle(!gentle);
                return;
            }
            pointer=at;
            if (cancel) { Back(); return; }
            if(photoCamera)PhotoPointer(at,down,up);
            if(mailOpen && down && !mailPanel.Contains(at) && Hit(at).cmd==Cmd.None)
            {
                Back();
                return;
            }
            if (down)
            {
                pressed=Hit(at);
                origin=at;
                if (pressed.cmd==Cmd.Die)
                {
                    grabOffset=pressed.rect.center-at;
                    RaiseDie(pressed.id);
                    birth[pressed.id]=tumble[pressed.id]=0;
                    Sound(Cue.Pick);
                }
                pressVersion=Field?.revision??-1;
            }
            if (!up) return;
            var start=pressed;
            bool drag=Dragging, gearDrag=MovingGear;
            pressed=default;
            if (start.cmd==Cmd.None || pressVersion!=(Field?.revision??-1)) return;
            var here=Hit(at);
            if (gearDrag)
            {
                chosen=start.piece;
                if (!GearSpot(here)) chosen=null;
                else if (GearClick(here)) Save();
                spots.Clear();
                padSpot=-1;
                return;
            }
            if (drag)
            {
                if (InFight && !Field.enemy && !Field.Done && here.cmd==Cmd.Card)
                {
                    die=start.id;
                    Activate(here.id,-1,at);
                }
                else if (InFight && here.cmd==Cmd.Reroll) { die=start.id; Reroll(); }
                else if (InFight && !Field.enemy && !Field.Done)
                {
                    ParkDie(start.id,at+grabOffset);
                    die=pending=-1;
                    previewKey=null;
                    Sound(Cue.Drop);
                }
                return;
            }
            // The die may have landed between press and release. Keep its identity.
            if(start.cmd==Cmd.Die)
            {
                if(!InFight || Field.enemy || Field.Done || inspecting>=0 || pause || manual || settings) return;
                here=start;
            }
            else if(start.cmd!=here.cmd || start.id!=here.id || start.piece!=here.piece) return;
            if (start.cmd==Cmd.Die && start.id==die)
            {
                int next=UnderDie(die,at);
                if(next!=die)
                {
                    System.Array.Copy(layers,0,layers,1,layers.Length-1);
                    layers[0]=die;
                    here=new Spot(DieRect(next),Cmd.Die,next);
                }
            }
            Dispatch(here);
        }

        void Keys(Keyboard k,Gamepad pad)
        {
            if (k?.escapeKey.wasPressedThisFrame==true || pad?.buttonEast.wasPressedThisFrame==true)
            { Back();return; }
            if(photoCamera){PhotoKeys(k,pad);return;}
            if(pause&&!settings&&!manual&&k?.f1Key.wasPressedThisFrame==true)
            { Dispatch(new Spot(default,Cmd.Manual));return; }
            if (pad!=null)
            {
                if (!title && pad.startButton.wasPressedThisFrame) { Back();return; }
                if (pad.dpad.right.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame) Cycle(1);
                if (pad.dpad.left.wasPressedThisFrame || pad.dpad.up.wasPressedThisFrame) Cycle(-1);
                if (pad.buttonSouth.wasPressedThisFrame && padSpot>=0 && padSpot<spots.Count) { Dispatch(spots[padSpot]);return; }
            }
            if(ShowingLevel && (k?.spaceKey.wasPressedThisFrame==true || k?.enterKey.wasPressedThisFrame==true))
            { NextLevel(); return; }
            if(ShowingShop && ShopKeys(k)) return;
            if (!mailOpen && ChoosingStop && TableKeys(k,pad)) return;
            if(k!=null)
            {
                if(k.upArrowKey.wasPressedThisFrame) { Cycle(-1); return; }
                if(k.downArrowKey.wasPressedThisFrame || !InFight && k.tabKey.wasPressedThisFrame) { Cycle(1); return; }
                if(k.enterKey.wasPressedThisFrame && padSpot>=0 && padSpot<spots.Count)
                { Dispatch(spots[padSpot]); return; }
            }
            if (settings || pause || confirm || manual || !InFight || Field.enemy || Field.Done) return;
            if (k?.tabKey.wasPressedThisFrame==true) { inspecting=-1; Focus(-1); return; }
            if (k?.iKey.wasPressedThisFrame==true)
            {
                Dispatch(inspecting>=0?new Spot(default,Cmd.Return):new Spot(default,Cmd.InspectFoe,Field.DefaultTarget));
                return;
            }
            if(inspecting>=0)
            {
                int count=Field.foes.Length;
                if(k?.leftArrowKey.wasPressedThisFrame==true || pad?.leftShoulder.wasPressedThisFrame==true)
                    Dispatch(new Spot(default,Cmd.InspectFoe,(inspecting+count-1)%count));
                if(k?.rightArrowKey.wasPressedThisFrame==true || pad?.rightShoulder.wasPressedThisFrame==true)
                    Dispatch(new Spot(default,Cmd.InspectFoe,(inspecting+1)%count));
                return;
            }
            if (k?.leftArrowKey.wasPressedThisFrame==true || k?.qKey.wasPressedThisFrame==true || pad?.leftShoulder.wasPressedThisFrame==true) Shift(-1);
            if (k?.rightArrowKey.wasPressedThisFrame==true || k?.eKey.wasPressedThisFrame==true || pad?.rightShoulder.wasPressedThisFrame==true) Shift(1);
            if (k==null) return;
            for(int i=0;i<Field.foes.Length;i++)
                if(k[(Key)((int)Key.F1+i)].wasPressedThisFrame && Field.foes[i].Alive)
                { Dispatch(new Spot(default,Cmd.Foe,i));return; }
            if(focus>=0)
            {
                int at=k.aKey.wasPressedThisFrame?0:k.zKey.wasPressedThisFrame?1:
                    k.sKey.wasPressedThisFrame?2:k.xKey.wasPressedThisFrame?3:-1;
                if(at>=0)
                {
                    var item=Field.heroes[focus].At(at);
                    if(item!=null) Activate(item.slot);
                    return;
                }
            }
            if (k.spaceKey.wasPressedThisFrame) { EndPlayer();return; }
            if (k.rKey.wasPressedThisFrame) Reroll();
            for (int i=0;i<6;i++)
                if (k[(Key)((int)Key.Digit1+i)].wasPressedThisFrame && Field.dice[i]>0) SelectDie(i);
        }

        int padSpot=-1;
        void Cycle(int step)
        {
            if (spots.Count==0) return;
            padSpot=padSpot<0?(step<0?spots.Count-1:0):(padSpot+step+spots.Count)%spots.Count;
            pointer=spots[padSpot].rect.center;
        }
        void Back()
        {
            pressed=default;
            if (introActive) { EndIntro(true); return; }
            if (workshop || TableMoving) return;
            padSpot=-1;
            if(photoCamera) EndPhoto();
            else if(mailOpen) ToggleMail();
            else if (settings) LeaveSettings();
            else if (planOpen) planOpen=false;
            else if (inviting) inviting=false;
            else if (mapRules) mapRules=false;
            else if (manual) manual=false;
            else if (pause || confirm) { pause=confirm=false; }
            else if (ShowingLevel) NextLevel();
            else if (ShowingShop) { Dispatch(new Spot(default,Cmd.Pick,2));return; }
            else if (wardrobe && chosen!=null) chosen=null;
            else if (wardrobe) wardrobe=false;
            else if (!title && run?.page==Page.Upgrade) { Dispatch(new Spot(default,Cmd.Pack));return; }
            else if (InFight && inspecting>=0) inspecting=-1;
            else if (InFight && (die>=0 || pending>=0 || held>=0)) CancelAim();
            else if (InFight && focus>=0 && !Field.enemy) Focus(-1);
            else if (!title) pause=true;
            spots.Clear();
        }

        void Dispatch(Spot hit)
        {
            if (TableMoving || (photoCamera && hit.cmd!=Cmd.Close) ||
                (mailOpen && hit.cmd!=Cmd.Inbox && hit.cmd!=Cmd.OpenPlan))return;
            int i=hit.id;
            bool changed=false;
            if (hit.cmd!=Cmd.Throw && hit.cmd!=Cmd.Land && hit.cmd!=Cmd.Die && hit.cmd!=Cmd.Card && hit.cmd!=Cmd.Reroll &&
                hit.cmd!=Cmd.InspectFoe && hit.cmd!=Cmd.Foe && hit.cmd!=Cmd.Ally &&
                hit.cmd!=Cmd.Quiet && hit.cmd!=Cmd.Fold && hit.cmd!=Cmd.Enter &&
                hit.cmd!=Cmd.Pick && hit.cmd!=Cmd.Level && hit.cmd!=Cmd.Improve)
                Sound(hit.cmd==Cmd.Fork || hit.cmd==Cmd.Manual || hit.cmd==Cmd.Team || hit.cmd==Cmd.Next?Cue.Page:Cue.Tap);
            switch (hit.cmd)
            {
                case Cmd.New:
                    if (HasChapterFiles) confirm=true;
                    else InviteToDesk();
                    break;
                case Cmd.Yes: confirm=false; BeginIntro(); break;
                case Cmd.Plan: if (run.HasTurtlePlan) planOpen=!planOpen; break;
                case Cmd.ReturnBoard:
                    var reward=run.RewardPlan;
                    changed=run.ReturnToBoard();
                    if (changed){Sound(Cue.Fold); Announce(reward);}
                    break;
                case Cmd.Collection:
                    if(!wardrobe||workshop||loading||!run.CanFold)break;
                    wardrobe=false;
                    chosen=null;
                    StartCoroutine(VisitDesk(null,true));
                    break;
                case Cmd.Desk:
                    if (!workshop && !loading && (inviting || run!=null && (!run.tabletop || run.CanFold)))
                    {
                        wardrobe=false;
                        chosen=null;
                        StartCoroutine(VisitDesk(inviting ? WorkshopTemplates.Helper : null));
                    }
                    break;
                case Cmd.Turtle:
                    if (AtLake && run.CanAssembleTurtle && !workshop && !loading)
                        StartCoroutine(VisitDesk(WorkshopTemplates.Turtle));
                    break;
                case Cmd.Inbox:
                    if(ChoosingStop) ToggleMail();
                    break;
                case Cmd.Photo:
                    if(ChoosingStop)BeginPhoto();
                    break;
                case Cmd.OpenPlan:
                    if(!mailOpen || !run.HasPlan((Kind)i) || (Kind)i==run.party[0].kind)break;
                    ToggleMail();
                    changed=run.ReadPlan((Kind)i);
                    if((Kind)i==Kind.Turtle){planOpen=true;break;}
                    goto case Cmd.Scheme;
                case Cmd.Scheme:
                    var scheme=WorkshopTemplates.For((Kind)i);
                    if(scheme!=null && run.CanFold && run.HasPlan(scheme.Kind) && !workshop && !loading)
                        StartCoroutine(VisitDesk(scheme));
                    break;
                case Cmd.Load:
                    if (run==null && previousRun!=null) SwitchJournal();
                    if (run!=null) Resume();
                    break;
                case Cmd.Throw:
                    ThrowAtTable();
                    if(moving)
                    {
                        manualZoom=-1;
                        rollingDie=true;
                        if(boardHint!=0)run.lessons|=TriedWheel|TriedTray;
                        boardHint=0;
                    }
                    break;
                case Cmd.Land:
                    MoveOnBoard(i);
                    if(moving){manualZoom=-1;rollLife=0;reportStop=true;}
                    break;
                case Cmd.Look:
                    if(ChoosingStop)SetZoom(BoardZoom>.5f?0:1);
                    break;
                case Cmd.Pause: pause=true; break;
                case Cmd.Settings: OpenSettings(); break;
                case Cmd.Quit: Application.Quit(); break;
                case Cmd.WindowMode:
                    bool fullscreen=i==1;
                    if (draftFullscreen!=fullscreen)
                        ChooseMode(fullscreen,fullscreen==initialFullscreen ? initialSize : fullscreen ? DesktopSize : CurrentSize);
                    break;
                case Cmd.Resolution:
                    resolutionIndex=(resolutionIndex+i+sizes.Count)%sizes.Count;
                    break;
                case Cmd.ApplyDisplay: ApplyDisplay(); break;
                case Cmd.Close:
                    if(photoCamera) EndPhoto();
                    else if (settings) LeaveSettings();
                    else pause=manual=confirm=false;
                    break;
                case Cmd.Manual: manual=true; break;
                case Cmd.SkipTips: run.lessons|=SkipGuidance; changed=true; break;
                case Cmd.ReplayTips:
                    if(BeforeFirstThrow)
                    {
                        run.lessons&=~(TriedWheel|TriedTray|SkipGuidance);
                        BeginBoard();
                    }
                    else run.lessons&=~(TriedHop|TriedCrease|TriedAim|TriedCut|SkipGuidance);
                    pause=manual=false;
                    notice=null;
                    changed=true;
                    break;
                case Cmd.Title:
                    title=true;
                    pause=wardrobe=manual=mapRules=planOpen=inviting=false;
                    lean=unfolded=0;
                    closeView=false;
                    if (playingPrevious) SwitchJournal();
                    break;
                case Cmd.Discard: settings=discardSettings=false; break;
                case Cmd.Quiet: draftQuiet=!draftQuiet; break;
                case Cmd.Music: draftMusicOff=!draftMusicOff; break;
                case Cmd.Gentle: draftGentle=!draftGentle; break;
                case Cmd.Enter:
                    if (run.Enter()) { manualZoom=-1; StartView(); ReportPaper(); changed=true; }
                    else Say(run.Blocked());
                    break;
                case Cmd.Pick: changed=ShopPick(i); break;
                case Cmd.BuySticker:
                    changed=run.BuySticker((Sticker)i);
                    if(changed){Sound(Cue.Buy);if(!run.tabletop)Say(run.report);}
                    break;
                case Cmd.Level: NextLevel(); break;
                case Cmd.Fork:
                    chosen=null;
                    RememberLevels();
                    changed=run.Visit(i);
                    if(changed) ShowLevels();
                    if (!changed) Say("Всё уже улучшено");
                    else if (run.page==Page.Upgrade) OpenPress();
                    break;
                case Cmd.Letter:
                    RememberLevels();
                    changed=run.Letter(i==0);
                    if(changed) ShowLevels();
                    break;
                case Cmd.Fold: changed=run.FoldCrown(); Sound(Cue.Fold); break;
                case Cmd.More:
                    changed=run.Continue();
                    if (changed && run.tabletop)
                    {
                        RestorePiece();
                        if(run.crowns==1)Announce(Kind.Lion);
                    }
                    break;
                case Cmd.Team: wardrobe=true; chosen=null; RefreshPack(0); break;
                case Cmd.Hero:
                    if (chosen!=null && chosen.slot>=0 && selectedHero!=i) chosen=null;
                    selectedHero=i;
                    focusAt=ViewTime;
                    if (run.page==Page.Upgrade) SetPressView(false);
                    break;
                case Cmd.Toggle:
                    changed=run.Toggle(i);
                    if (!changed) Say("В отряде от одной до трёх здоровых фигурок");
                    break;
                case Cmd.Pocket:
                case Cmd.Slot: changed=GearClick(hit); break;
                case Cmd.PressView: SetPressView(!pressBag); break;
                case Cmd.Inspect: chosen=hit.piece; break;
                case Cmd.Store:
                    changed=run.Store(selectedHero,chosen);
                    if (changed) RefreshPack(bagPage,chosen);
                    chosen=null;
                    break;
                case Cmd.Next: Scroll(i);break;
                case Cmd.Improve:
                    if (run.Improve(chosen)) { changed=true; chosen=null; Sound(Cue.Equip); }
                    break;
                case Cmd.Back: wardrobe=false; chosen=null; break;
                case Cmd.Pack: run.page=run.tabletop?Page.Map:Page.Fork; chosen=null; changed=true; break;
                case Cmd.Speed: fast=!fast; PlayerPrefs.SetInt("Origami.Dice.Fast",fast?1:0);break;
                case Cmd.Retry:
                    changed=run.RestartRoute();
                    if(changed)
                    {
                        chosen=null;
                        if(run.tabletop)
                        {
                            run.lessons|=TriedWheel|TriedTray;
                            SitDown();
                            BeginBoard();
                        }
                    }
                    break;
                case Cmd.InspectFoe:
                    if (InFight && !Field.enemy && !Field.Done && i>=0 && i<Field.foes.Length)
                    {
                        inspecting=i;
                        notice=null;
                        Sound(Cue.Inspect);
                    }
                    break;
                case Cmd.Return: inspecting=-1; break;
                case Cmd.Foe:
                    if (Battle.Valid(Field.foes,i))
                    {
                        Field.priority=Field.priority==i?-1:i;
                        if(Field.Living(Field.foes)>1) run.lessons|=TriedAim;
                        Sound(Field.priority<0?Cue.Clear:Cue.Target);
                        previewKey=null;
                        changed=true;
                    }
                    break;
                case Cmd.Ally:
                    if (pending>=0 && Battle.Valid(Field.heroes,i)) Activate(pending,i);
                    else Focus(i);
                    break;
                case Cmd.Shift: Shift(i);break;
                case Cmd.Overview: inspecting=-1; Focus(-1);break;
                case Cmd.Die: SelectDie(i);break;
                case Cmd.Card: Activate(i);break;
                case Cmd.Reroll: Reroll();break;
                case Cmd.End: EndPlayer();break;
                case Cmd.Cancel: CancelAim();break;
            }
            if (changed) Save();
            spots.Clear();
            if (hit.cmd!=Cmd.Foe && hit.cmd!=Cmd.Resolution && hit.cmd!=Cmd.WindowMode) padSpot=-1;
        }

        void Scroll(int delta)
        {
            if (wardrobe) { RefreshPack(bagPage+delta); return; }
            if (pressBag && bagPage+delta>=0 && bagPage+delta<bagPages)
            {
                pressed=default;
                RefreshPack(bagPage+delta);
                SetPressView(true);
                spots.Clear();
                padSpot=-1;
            }
        }
        void StartView(bool newBattle=true)
        {
            if(newBattle)
            {
                Array.Clear(resultLife,0,resultLife.Length);
                paperNotice=null;
                quipLife=0;
                quip=null;
            }
            if(newBattle || Field.enemy) spoke=false;
            CancelAim();
            focus=inspecting=splitResult=-1;
            pressed=default; spots.Clear();
            checkedField=null;
            aiMove=null; aiStep=0; aiTime=0;
            impact=snap=resultTime=0;
            ArrangeHand();
            lastAction="";
            if (!Field.Done) Sound(AtLake && unfolded==0?Cue.Unfold:Cue.Roll);
            if (Field.enemy) aiTime=.56f;
        }
        int focus=-1,die=-1,held=-1,pending=-1,heldSlot=-1;
        float resultTime,impact,aiTime,snap,snapDuration;
        int actorFx=-1,affected,aiStep;
        Vector2 snapFrom,snapTo;
        int snapValue;
        string lastAction="",windup="";
        Move? aiMove;
        void CancelAim()
        {
            pending=held=heldSlot=die=-1;
            previewKey=null;
        }
        void Focus(int i)
        {
            if (Field.enemy || Field.Done || (i>=0 && !Battle.Valid(Field.heroes,i))) return;
            if (i==focus) return;
            if (pressed.cmd==Cmd.Card) pressed=default;
            pending=held=heldSlot=-1;
            previewKey=null;
            focus=i;
            focusAt=ViewTime;
            if(i>=0) Sound(Cue.Select);
            notice=null;
        }
        void Shift(int dir)
        {
            var row=Field.heroes;
            int start=focus<0?(dir>0?-1:0):focus;
            for (int n=1;n<=row.Length;n++)
            {
                int i=(start+dir*n+row.Length*2)%row.Length;
                if (row[i].Alive) { Focus(i);return; }
            }
        }
        void SelectDie(int i)
        {
            if (Field.enemy || Field.Done || Field.dice[i]==0) return;
            if (i==held) { CancelAim();return; }
            pending=-1;
            die=die==i?-1:i;
            if(die==splitResult) splitResult=-1;
            if(die>=0) RaiseDie(i);
            if (focus<0 && Field.Living(Field.heroes)==1) Shift(1);
        }
        void Reroll()
        {
            if (die>=0 && !Field.enemy && Field.Reroll(die,Field.revision))
            {
                tumble[die]=.26f; birth[die]=0; Sound(Cue.Reroll);CancelAim();Save();
            }
            else Say("Выбери свободный кубик для переброса");
        }

        Move ForCard(int slot,int ally,int d)
        {
            var c=Field.heroes[focus].At(slot).Card;
            int target=c.Aim==Aim.Friend?ally:Field.DefaultTarget;
            return new Move(Field.revision,focus,slot,heldSlot==slot?held:d,target,heldSlot==slot?d:-1);
        }

        void Activate(int slot,int ally=-1,Vector2? drop=null)
        {
            if (Field.enemy || Field.Done || focus<0) return;
            var piece=Field.heroes[focus].At(slot);
            if (piece==null) return;
            if (die<0) { Say(held>=0?"Выбери второй кубик":"Выбери кубик внизу");return; }
            if (piece.Card.Cost==2 && heldSlot!=slot && piece.spent<piece.Card.Uses)
            {
                if (!HasPartner(piece,die))
                {
                    Say(Field.Left<2?"Нужно два кубика":"Нет пары · "+piece.Card.Rule);
                    CancelAim();return;
                }
                held=die; heldSlot=slot; die=-1; pending=-1;
                Sound(Cue.Socket); Say("Теперь добавь второй кубик");return;
            }
            var action=ForCard(slot,ally,die);
            string why=Field.Check(action);
            if (why!=null)
            {
                if (piece.Card.Aim==Aim.Friend && ally<0 && Field.Check(ForCard(slot,focus,die))==null)
                { pending=slot; return; }
                Sound(Cue.Reject); Say(why); CancelAim();return;
            }
            if (piece.Card.Aim==Aim.Friend && ally<0) return;
            ResolveMove(action);
            if (drop.HasValue) snapFrom=drop.Value;
        }

        readonly string[] floats = new string[6];
        void ResolveMove(Move m)
        {
            var b=Field;
            var c=b.Team[m.Actor].At(m.Slot).Card;
            var before=b.Copy();
            if (!b.Play(m)) return;
            if(impact>.66f) Contact(before);
            notice=null; CancelAim();
            actorFx=m.Actor+(b.enemy?3:0);
            playedSlot=m.Slot;
            playedItem=c.Id;
            if (!b.enemy)
            {
                snapValue=before.dice[m.Die];
                snapFrom=DieRect(m.Die).center;
                snapTo=SocketRect(CardRect(m.Slot,c.Size),0,c.Cost).center;
                snap=snapDuration=c.Id==Item.Scissors?.035f:c.Id==Item.Stamp?.06f:.12f;
                TransformDice(before,m.Die,snapTo);
                NoteLesson(m,c.Id);
            }
            ShowChanges(before);
            ReportPaper();
            windup=before.Team[m.Actor].Name+"  ·  "+c.Name;
            if(affected!=0 && (affected & (affected-1))==0)
            {
                int key=0;
                while((affected & (1<<key))==0) key++;
                windup+="   →   "+(key<3?before.heroes:before.foes)[key%3].Name;
            }
            lastAction=b.Team[m.Actor].Name+"   /   "+c.Name+"     "+Describe(before,b,m,false);
            Sound(c.Id==Item.Scissors?Cue.Cut:c.Id==Item.Stamp?Cue.Stamp:
                c.Id==Item.Pinwheel?Cue.Reroll:c.Charge>0 && b.Team[m.Actor].At(m.Slot).charge>0?Cue.Charge:Cue.Card);
            Save();
        }

        void ShowChanges(Battle before)
        {
            var b=Field;
            StageChanges(before);
            hitBefore=before;
            affected=0;
            for (int j=0;j<6;j++)
            {
                var a=j<3?before.heroes:before.foes;
                var z=j<3?b.heroes:b.foes;
                floats[j]=j%3<a.Length?Delta(a[j%3],z[j%3]):"";
                if (floats[j]!="") affected|=1<<j;
            }
            impact=actorFx>=0 || affected!=0?1:0;
        }

        void EndPlayer()
        {
            if (InFight && !Field.enemy && !Field.Done) ChangeTurn();
        }

        void ChangeTurn()
        {
            var before=Field.Copy();
            if(impact>.66f) Contact(before);
            Field.End();
            StartView(false);
            actorFx=-1;
            ShowChanges(before);
            Save();
        }

        void TickBattle(float dt)
        {
            var b=Field;
            float step=dt*(b.enemy && fast?3:1);
            TickDice(step);
            quipLife=Mathf.Max(0,quipLife-dt);
            for(int i=0;i<resultLife.Length;i++) resultLife[i]=Mathf.Max(0,resultLife[i]-dt);
            float previous=impact;
            impact=Mathf.Max(0,impact-step*1.9f);
            if (previous>.66f && impact<=.66f) Contact(b);
            snap=Mathf.Max(0,snap-step);
            if (b.Done)
            {
                resultTime+=step;
                if (resultTime>=.8f)
                {
                    Sound(b.Won?Cue.Victory:Cue.Defeat);
                    RememberLevels();
                    if(run.Finish() && b.Won)
                    {
                        Sound(Cue.Coins);
                        ShowLevels();
                    }
                    Save();
                    spots.Clear();
                }
                return;
            }
            if (!b.enemy) return;
            aiTime-=step;
            if (aiTime>0) return;
            if (aiStep==0)
            {
                aiMove=Tactics.Choose(b);
                if (aiMove==null)
                {
                    int index=Tactics.RerollIndex(b);
                    if (index>=0)
                    {
                        b.Reroll(index,b.revision);
                        lastAction="Противник перебрасывает кубик";
                        aiTime=.5f;tumble[index]=.32f;Sound(Cue.Reroll);Save();return;
                    }
                    ChangeTurn();
                    return;
                }
                if(!spoke) Speak(b,aiMove.Value);
                aiStep=1;aiTime=.42f; Sound(Cue.Select);
            }
            else if (aiStep==1) { aiStep=2;aiTime=.29f;Sound(Cue.Pick); }
            else if (aiStep==2) { aiStep=3;aiTime=.4f; }
            else
            {
                ResolveMove(aiMove.Value);
                aiStep=0;aiTime=.62f;aiMove=null;
            }
        }
    }
}
