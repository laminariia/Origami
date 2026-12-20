using System;
using System.Collections.Generic;
using Origami.Core.Dice;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        enum Cmd { None, New, Desk, Return, Load, Pause, Close, Title, Quit, Quiet, Manual, Yes,
            Settings, WindowMode, Resolution, ApplyDisplay,
            Enter, Pick, Fork, Letter, Fold, More, Team, Hero, Toggle, Slot, Pocket, Inspect, Store, Next, Improve, PressView,
            Die, Card, Ally, Foe, Shift, Overview, Reroll, End, Speed, Cancel, Retry, Back, Pack }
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
            return default;
        }
        void Add(Rect rect,Cmd action,int id=0,Piece piece=null) => spots.Add(new Spot(rect,action,id,piece));
        bool Dragging => pressed.cmd==Cmd.Die && Vector2.SqrMagnitude(pointer-origin)>64;
        int pressVersion;
        void Pointer(Vector2 at,bool down,bool up,bool cancel)
        {
            pointer=at;
            if (cancel) { Back(); return; }
            if (down)
            {
                pressed=Hit(at);
                origin=at;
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
                else CancelAim();
                return;
            }
            if (start.cmd==here.cmd && start.id==here.id && start.piece==here.piece) Dispatch(here);
        }

        void Keys()
        {
            var k=Keyboard.current;
            if (workshop)
            {
                if (k?.escapeKey.wasPressedThisFrame==true) ReturnFromDesk();
                return;
            }
            var pad=Gamepad.current;
            if (k?.escapeKey.wasPressedThisFrame==true || pad?.buttonEast.wasPressedThisFrame==true)
            { Back();return; }
            if (pad!=null)
            {
                if (!title && pad.startButton.wasPressedThisFrame) { Back();return; }
                if (pad.dpad.right.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame) Cycle(1);
                if (pad.dpad.left.wasPressedThisFrame || pad.dpad.up.wasPressedThisFrame) Cycle(-1);
                if (pad.buttonSouth.wasPressedThisFrame && padSpot>=0 && padSpot<spots.Count) { Dispatch(spots[padSpot]);return; }
            }
            if (settings || pause || confirm || manual || !InFight || Field.enemy || Field.Done) return;
            if (k?.leftArrowKey.wasPressedThisFrame==true || k?.qKey.wasPressedThisFrame==true || pad?.leftShoulder.wasPressedThisFrame==true) Shift(-1);
            if (k?.rightArrowKey.wasPressedThisFrame==true || k?.eKey.wasPressedThisFrame==true || pad?.rightShoulder.wasPressedThisFrame==true) Shift(1);
            if (k==null) return;
            if (k.tabKey.wasPressedThisFrame) Focus(-1);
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
            if (workshop) return;
            padSpot=-1;
            if (settings) settings=false;
            else if (manual) manual=false;
            else if (pause || confirm) { pause=confirm=false; }
            else if (wardrobe && chosen!=null) chosen=null;
            else if (wardrobe) wardrobe=false;
            else if (!title && run?.page==Page.Upgrade) { Dispatch(new Spot(default,Cmd.Pack));return; }
            else if (InFight && (die>=0 || pending>=0 || held>=0)) CancelAim();
            else if (InFight && focus>=0 && !Field.enemy) Focus(-1);
            else if (!title) pause=true;
            spots.Clear();
        }

        void ReturnFromDesk()
        {
            if (workshop.Ready && !workshop.Finished && Time.unscaledTime>=leaveDeadline)
            {
                leaveDeadline=Time.unscaledTime+3;
                Say("Несохранённые сгибы пропадут. Нажми ещё раз для выхода.");
                return;
            }
            notice=null;
            StartCoroutine(LeaveDesk());
        }

        void Dispatch(Spot hit)
        {
            int i=hit.id;
            bool changed=false;
            Sound(0);
            switch (hit.cmd)
            {
                case Cmd.New:
                    if (run!=null && run.page!=Page.Lost && run.page!=Page.Won) confirm=true;
                    else NewGame();
                    break;
                case Cmd.Yes: NewGame(); break;
                case Cmd.Desk: StartCoroutine(VisitDesk()); break;
                case Cmd.Return: ReturnFromDesk(); break;
                case Cmd.Load: Resume(); break;
                case Cmd.Pause: pause=true; break;
                case Cmd.Settings: OpenSettings(); break;
                case Cmd.WindowMode:
                    if (draftFullscreen!=(i==1))
                        ChooseMode(i==1,i==1?DesktopSize:CurrentSize);
                    break;
                case Cmd.Resolution:
                    resolutionIndex=(resolutionIndex+i+sizes.Count)%sizes.Count;
                    break;
                case Cmd.ApplyDisplay: ApplyDisplay(); break;
                case Cmd.Close:
                    if (settings) settings=false;
                    else pause=manual=confirm=false;
                    break;
                case Cmd.Manual: manual=true; break;
                case Cmd.Title: title=true; pause=wardrobe=manual=false; break;
                case Cmd.Quit: Application.Quit(); break;
                case Cmd.Quiet:
                    quiet=!quiet; PlayerPrefs.SetInt("Origami.Dice.Quiet",quiet?1:0); break;
                case Cmd.Enter:
                    if (run.Enter()) { StartView(); changed=true; }
                    else Say(run.Blocked());
                    break;
                case Cmd.Pick: changed=run.Take(i); break;
                case Cmd.Fork:
                    chosen=null;
                    changed=run.Visit(i);
                    if (!changed) Say("Всё уже улучшено");
                    else if (run.page==Page.Upgrade) OpenPress();
                    break;
                case Cmd.Letter: changed=run.Letter(i==0); break;
                case Cmd.Fold: changed=run.FoldCrown(); Sound(5); break;
                case Cmd.More: changed=run.Continue(); break;
                case Cmd.Team: wardrobe=true; chosen=null; RefreshPack(0); break;
                case Cmd.Hero:
                    if (chosen!=null && chosen.slot>=0 && selectedHero!=i) chosen=null;
                    selectedHero=i;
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
                    if (run.Improve(chosen)) { changed=true; chosen=null; Sound(5); }
                    break;
                case Cmd.Back: wardrobe=false; chosen=null; break;
                case Cmd.Pack: run.page=Page.Fork; chosen=null; changed=true; break;
                case Cmd.Speed: fast=!fast; PlayerPrefs.SetInt("Origami.Dice.Fast",fast?1:0);break;
                case Cmd.Retry:
                    run.battle=null;run.page=Page.Map; chosen=null; changed=true;
                    break;
                case Cmd.Foe:
                    if (Battle.Valid(Field.foes,i))
                    {
                        Field.priority=Field.priority==i?-1:i;
                        previewKey=null;
                        changed=true;
                    }
                    break;
                case Cmd.Ally:
                    if (pending>=0 && Battle.Valid(Field.heroes,i)) Activate(pending,i);
                    else Focus(i);
                    break;
                case Cmd.Shift: Shift(i);break;
                case Cmd.Overview: Focus(-1);break;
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
        void StartView()
        {
            CancelAim();
            focus=-1;
            pressed=default; spots.Clear();
            checkedField=null;
            aiMove=null; aiStep=0; aiTime=0;
            impact=snap=cardOpen=0; rolling=.38f; resultTime=0;
            poolSize=0;
            lastAction="";
            if (!Field.Done) Sound(1);
            if (Field.enemy) aiTime=.56f;
        }
        int focus=-1,die=-1,held=-1,pending=-1,heldSlot=-1;
        float rolling,resultTime,impact,aiTime,cardOpen,snap;
        int actorFx=-1,affected,aiStep;
        Vector2 snapFrom,snapTo;
        int snapValue;
        string lastAction="";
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
            focus=i;cardOpen=.13f;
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
            if (focus<0 && Field.Living(Field.heroes)==1) Shift(1);
        }
        void Reroll()
        {
            if (die>=0 && !Field.enemy && Field.Reroll(die,Field.revision))
            {
                rolling=.26f; Sound(1);CancelAim();Save();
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
                Say("Теперь добавь второй кубик");return;
            }
            var action=ForCard(slot,ally,die);
            string why=Field.Check(action);
            if (why!=null)
            {
                if (piece.Card.Aim==Aim.Friend && ally<0 && Field.Check(ForCard(slot,focus,die))==null)
                { pending=slot; return; }
                Say(why); CancelAim();return;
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
            var savedDie=DieRect(m.Die).center;
            if (!b.Play(m)) return;
            notice=null; CancelAim();
            actorFx=m.Actor+(b.enemy?3:0);
            snapValue=before.dice[m.Die];
            snapFrom=savedDie;
            snapTo=SocketRect(CardRect(m.Slot,c.Size),0,c.Cost).center;
            if (b.dice[m.Die]>0) rolling=.21f;
            snap=.15f;
            ShowChanges(before);
            lastAction=b.Team[m.Actor].Name+"   /   "+c.Name+"     "+Describe(before,b,m,false);
            Sound(Battle.Offensive(c.Aim)?3:c.Aim==Aim.Dice?2:4);
            Save();
        }

        void ShowChanges(Battle before)
        {
            var b=Field;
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
            Field.End();
            StartView();
            actorFx=-1;
            ShowChanges(before);
            Save();
        }

        void TickBattle(float dt)
        {
            var b=Field;
            float step=dt*(b.enemy && fast?3:1);
            rolling=Mathf.Max(0,rolling-step);
            impact=Mathf.Max(0,impact-step*1.9f);
            snap=Mathf.Max(0,snap-step);
            cardOpen=Mathf.Max(0,cardOpen-dt);
            if (b.Done)
            {
                resultTime+=step;
                if (resultTime>=.8f)
                {
                    Sound(b.Won?5:3);
                    run.Finish();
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
                        aiTime=.5f;rolling=.32f;Sound(1);Save();return;
                    }
                    ChangeTurn();
                    return;
                }
                aiStep=1;aiTime=.42f; Sound(0);
            }
            else if (aiStep==1) { aiStep=2;aiTime=.29f;Sound(2); }
            else if (aiStep==2) { aiStep=3;aiTime=.4f; }
            else
            {
                ResolveMove(aiMove.Value);
                aiStep=0;aiTime=.62f;aiMove=null;
            }
        }
    }
}
