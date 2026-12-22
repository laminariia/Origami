#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        void OpenAlbumCopy(string name)
        {
            run=new ChapterSave(Path.Combine(ProofPath,"album.json")).Load();
            if(run==null||!run.HasTurtle||run.party[1].stickers!=Journey.Pair)
                throw new InvalidOperationException("Run the lake intro and restore the deferred reward first");
            file=new ChapterSave(Path.Combine(ProofPath,name+".json"));
            ClearSheet();
            ReadPortrait();
        }

        IEnumerator LateSchemes()
        {
            OpenAlbumCopy("late");
            run.stage=3;run.space=11;run.travel=0;run.braked=false;run.tailwind=false;
            run.page=Page.Victory;run.battle=null;
            run.report=run.party[0].Name+" и Капля добрались до Площади.";
            Save();Resume();
            yield return FilmWait(50);
            yield return Shot("crane-reward");
            yield return ClickAt(Cmd.ReturnBoard);
            yield return new WaitUntil(()=>!TableMoving);
            run=file.Load();
            if(!run.HasPlan(Kind.Crane)||run.party.Count!=2)throw new InvalidOperationException("Lost crane plan");
            Resume();
            yield return FilmWait(25);
            yield return ClickAt(Cmd.Inbox);
            yield return FilmWait(9);
            yield return Shot("crane-mail");
            yield return ClickAt(Cmd.OpenPlan,(int)Kind.Crane);
            yield return new WaitUntil(()=>!loading);
            yield return FoldAndName("Ветер",Kind.Crane);
            if(!madeCrane||run.Active!=3)throw new InvalidOperationException("Crane missing");
            yield return FilmWait(30);
            run.stage=Journey.Last;run.space=34;run.page=Page.Crown;run.folds=0;
            run.report="Корона расправлена.";
            Resume();
            yield return FilmWait(18);
            for(int i=0;i<3;i++)yield return ClickAt(Cmd.Fold);
            yield return FilmWait(30);
            yield return Shot("lion-reward");
            if(!run.HasPlan(Kind.Lion)||run.party.Count!=3)throw new InvalidOperationException("Lion joined too early");
            yield return ClickAt(Cmd.Scheme,(int)Kind.Lion);
            yield return new WaitUntil(()=>!loading);
            yield return FoldAndName("Янтарь",Kind.Lion);
            if(!madeLion||run.Active!=3||run.party[3].active)throw new InvalidOperationException("Reserve");
            yield return FilmWait(18);
            yield return ClickAt(Cmd.More);
            yield return new WaitUntil(()=>!TableMoving);
            yield return FilmWait(30);
            yield return Shot("all-map");
            yield return ClickAt(Cmd.Team);
            yield return ClickAt(Cmd.Desk);
            yield return new WaitUntil(()=>!loading);
            yield return FilmWait(20);
            var area=Screen.safeArea;
            float scale=Mathf.Min(area.width/1050f,area.height/710f);
            float w=area.width/scale,h=area.height/scale;
            IEnumerator Tap(float x,float y)
            {
                var pt=MousePoint(new Vector2(area.xMin+x*scale,area.yMax-y*scale));
                yield return Glide(pt,10);yield return Glide(pt,3,true);yield return Glide(pt,2);
                yield return FilmWait(10);
            }
            yield return Tap(110,40);
            yield return Glide(new Vector2(456,219),12);
            yield return Shot("all-schemes");
            yield return Tap(112,102);
            if(!workshop.NotebookOpen||workshop.PieceCount!=4)throw new InvalidOperationException("Four artworks");
            yield return Shot("lion-reserve");
            yield return Tap(w*.5f+229,h*.5f+166);
            if(!workshop.Finished||!workshop.InkSurfaces.HasInk)throw new InvalidOperationException("Lion edit");
            yield return Tap(112,95);
            yield return Tap(105,408);
            yield return Shot("lion-edit");
            yield return Tap(w/2,h-48);
            yield return Tap(w/2+356,h/2-313);
            yield return Tap(w-120,39);
            yield return new WaitUntil(()=>!loading);
            run=file.Load();
            if(run.party[3].paper!=PaperStock.Corrugated||run.party[3].active||
                !run.Toggle(1)||!run.Toggle(3)||!run.RollTravel(5)||!run.Land(16))
                throw new InvalidOperationException("Lion lost in reserve");
            ClearSheet();ReadPortrait();Resume();
            yield return FilmWait(18);
            yield return ClickAt(Cmd.Enter);
            yield return new WaitUntil(()=>!TableMoving);
            yield return FilmWait(42);
            yield return Shot("all-battle");
            if(!cranePaper[0]||!lionPaper[0])throw new InvalidOperationException("Stage has no wings or mane");
            Debug.Log("PROBE Crane and Lion complete, edited reserve and fought on next lap");
        }

        // Replay the four actual saved drawings through the normal menu, desk and combat input.
        IEnumerator InkTour()
        {
            run=new ChapterSave(Path.Combine(ProofPath,"late.json")).Load();
            if(run==null||run.party.Count!=4||run.works.Count!=4)
                throw new InvalidOperationException("Run -lakeFolds first");
            file=new ChapterSave(Path.Combine(ProofPath,"tour.json"));
            run.page=Page.Map; run.battle=null; run.lessons|=SkipGuidance;
            ReadPortrait();
            if(!Artwork(run.party[0].kind)||!madeTurtle||!madeCrane||!madeLion)throw new InvalidOperationException("Missing portrait");
            yield return FilmWait(20);
            yield return Glide(Where(Cmd.Load),15);
            yield return FilmWait(12);
            yield return ClickAt(Cmd.Load,duration:1);
            yield return new WaitUntil(()=>!TableMoving);
            yield return FilmWait(17);
            yield return Shot("ink-map");
            yield return ClickAt(Cmd.Team);
            yield return ClickAt(Cmd.Collection);
            yield return new WaitUntil(()=>!loading);
            yield return FilmWait(15);
            var area=Screen.safeArea;
            float scale=Mathf.Min(area.width/1050f,area.height/710f);
            float w=area.width/scale,h=area.height/scale;
            IEnumerator Tap(float x,float y)
            {
                var point=MousePoint(new Vector2(area.xMin+x*scale,area.yMax-y*scale));
                yield return Glide(point,9);yield return Glide(point,2,true);yield return Glide(point,2);
                yield return FilmWait(11);
            }
            for(int i=0;i<4;i++)
            {
                if(i!=0)yield return Tap(w*.5f-104,h*.5f+263);
                if(workshop.SelectedPiece?.Number!=4-i)throw new InvalidOperationException("Profile navigation");
                yield return Shot("ink-profile-"+(4-i));
                yield return FilmWait(17);
            }
            yield return Tap(w*.5f+356,h*.5f-313);
            yield return Tap(w-120,39);
            yield return new WaitUntil(()=>!loading);
            yield return FilmWait(6);
            yield return ClickAt(Cmd.Team);
            yield return ClickAt(Cmd.Hero,3);
            yield return Shot("ink-team");
            yield return FilmWait(12);
            yield return ClickAt(Cmd.Back);
            yield return ClickAt(Cmd.Enter);
            yield return new WaitUntil(()=>!TableMoving);
            yield return FilmWait(27);
            yield return Shot("ink-fight");
            for(int i=1;i<=2;i++)
            {
                yield return ClickAt(Cmd.Ally,i,8);
                yield return FilmWait(12);
                yield return Shot("ink-actor-"+i);
                int revision=Field.revision;
                yield return ClickAt(Cmd.Die,Array.IndexOf(Field.dice,Field.dice.Max()),10);
                yield return Glide(Where(Cmd.Card),10);
                yield return Shot("ink-aim-"+i);
                yield return ClickAt(Cmd.Card,duration:1);
                yield return FilmWait(3);
                yield return Shot("ink-hit-"+i);
                if(revision==Field.revision)throw new InvalidOperationException("Missing hit");
                yield return FilmWait(12);
            }
            yield return ClickAt(Cmd.End);
            for(int n=0;n<150*samplesPerTick&&quipLife<=0&&Field.enemy;n++)yield return null;
            yield return FilmWait(15);
            if(!CanShowQuip())
                throw new InvalidOperationException("No clear area for enemy speech");
            yield return Shot("ink-quip");
            yield return FilmWait(72);
            if(quipLife>0)throw new InvalidOperationException("Speech did not expire");
            yield return Shot("ink-after");
        }

        IEnumerator BridgeAlbum()
        {
            yield return ReplayBridge(Journey.Pair,"bridge");
            yield return ReplayBridge(Sticker.None,"plain");
            yield return ReplayBridge(Sticker.Seal,"seal");
        }

        IEnumerator ReplayBridge(Sticker stickers,string tag)
        {
            OpenAlbumCopy(tag);
            bool pair=stickers==Journey.Pair,seal=stickers==Sticker.Seal;
            if(seal)
            {
                run.stage=2;run.space=8;run.coins=4;run.page=Page.Market;run.battle=null;
                Resume();
                yield return FilmWait(25);
                yield return Glide(new Vector2(1160,694),10);
                yield return Shot("sticker-shop");
                yield return ClickAt(Cmd.BuySticker,(int)Sticker.Seal);
                yield return FilmWait(25);
                if(run.page!=Page.Map||run.coins!=1||run.collected!=Journey.AllStickers)
                    throw new InvalidOperationException("Sticker purchase");
            }
            run.stage=3;run.space=16;run.seed=1;run.travel=0;run.braked=false;run.tailwind=false;
            run.page=Page.Map;run.battle=null;run.lessons|=SkipGuidance;
            // This comparison specifically exercises Tongue followed by the turtle's shield.
            if(run.party[0].kind==Kind.Helper)
            {
                if(!run.Recruit(Kind.Frog,"Квакша") || !run.Toggle(0))
                    throw new InvalidOperationException("Bridge needs the frog");
                (run.party[0],run.party[2])=(run.party[2],run.party[0]);
            }
            foreach(var hero in run.party)
            {
                while(hero.level<3)hero.Gain(hero.Next);
                hero.hp=hero.max;
            }
            Save();Resume();
            yield return FilmWait(24);
            if(!pair)
            {
                yield return ClickAt(Cmd.Team);
                yield return ClickAt(Cmd.Desk);
                yield return new WaitUntil(()=>!loading);
                yield return FilmWait(18);
                var area=Screen.safeArea;
                float scale=Mathf.Min(area.width/1050f,area.height/710f);
                float w=area.width/scale,h=area.height/scale;
                Vector2 Point(float x,float y)=>MousePoint(new Vector2(area.xMin+x*scale,area.yMax-y*scale));
                IEnumerator Tap(float x,float y)
                {
                    var p=Point(x,y);
                    yield return Glide(p,8);yield return Glide(p,3,true);yield return Glide(p,2);
                    yield return FilmWait(7);
                }
                yield return Tap(110,104);
                yield return Tap(w*.5f+229,h*.5f+166);
                yield return Tap(112,95);yield return Tap(239,227);
                yield return Tap(278,347);yield return Tap(278,408);
                if(seal)
                {
                    var start=Point(125,469);
                    var end=MousePoint(OnSheet(.037f,.032f));
                    yield return Glide(start,8);
                    yield return Shot("seal-preview");
                    yield return Glide(start,3,true);yield return Glide(end,18,true);yield return Glide(end,2);
                }
                yield return Tap(w/2,h-48);
                yield return Shot(tag+"-saved");
                yield return Tap(w/2+356,h/2-313);yield return Tap(w-120,39);
                yield return new WaitUntil(()=>!loading);
                yield return FilmWait(25);
                run=file.Load();
                if(run.party[1].stickers!=stickers||run.party[1].paper!=PaperStock.Corrugated)
                    throw new InvalidOperationException("Bad control loadout");
                Resume();
                yield return FilmWait(15);
            }
            yield return ClickAt(Cmd.Enter);
            yield return new WaitUntil(()=>!TableMoving);
            yield return FilmWait(37);
            yield return Shot(tag+"-paper");
            IEnumerator Play(int actor,int slot,int cube,int target)
            {
                int revision=Field.revision;
                bool friend=Field.heroes[actor].At(slot).Card.Aim==Aim.Friend;
                if(focus!=actor)yield return ClickAt(Cmd.Ally,actor,6);
                yield return FilmWait(11);
                if(!friend&&Field.DefaultTarget!=target)yield return ClickAt(Cmd.Foe,target,6);
                yield return ClickAt(Cmd.Die,cube,6);
                yield return ClickAt(Cmd.Card,slot,6);
                if(friend)yield return ClickAt(Cmd.Ally,target,6);
                yield return Glide(new Vector2(730,705),7);
                yield return FilmWait(12);
                if(Field.revision==revision)throw new InvalidOperationException($"Card {actor}/{slot} not played");
            }
            if(!Field.dice.SequenceEqual(new[]{5,1,5,0,0,0}))throw new InvalidOperationException("Opening dice");
            yield return Play(1,0,0,0);
            yield return Play(0,0,2,0);
            yield return Play(0,0,1,1);
            if(!Field.enemy)yield return ClickAt(Cmd.End);
            for(int n=0;n<800&&pair&&Field.enemy;n++)
            {
                if(Field.Effects.Any(effect=>effect.Sticker==Sticker.Carbon))
                {
                    yield return FilmWait(16);
                    yield return Shot("bridge-carbon");
                    break;
                }
                yield return null;
            }
            yield return new WaitUntil(()=>!Field.enemy);
            yield return FilmWait(15);
            if(!Field.dice.SequenceEqual(new[]{3,4,4,0,0,0})||Field.foes[1].creaseOwner!=(pair?2:1)||
                Field.foes[1].hp!=20||Field.foes[0].hp!=14)
                throw new InvalidOperationException("Second hand or mark owner");
            yield return Play(1,0,1,1);
            string checkpoint=JsonUtility.ToJson(run,true);
            File.WriteAllText(Path.Combine(ProofPath,tag+"-choice.json"),checkpoint);
            yield return Shot(tag+"-choice");
            if(seal)
            {
                yield return Play(1,2,2,1);
                if(!Field.heroes[1].sealUsed||Field.foes[1].crease!=2||Field.foes[1].hp!=8)
                    throw new InvalidOperationException("Seal did not retain the crease");
                yield return Shot("seal-kept");
                yield return Play(0,1,0,1);
                if(Field.foes[1].Alive)throw new InvalidOperationException("Seal follow-up missed");
                yield return Shot("seal-end");
                Debug.Log("PROBE seal shell first, Pin finished by Tongue");
                yield break;
            }
            foreach(int target in new[]{1,0})
            {
                if(target==0)
                {
                    run=ChapterSave.Decode(checkpoint);
                    Resume();
                    yield return FilmWait(45);
                }
                yield return Play(0,1,0,target);
                yield return Shot(tag+"-thread-"+target);
                if(Field.heroes[1].power!=(pair&&target==1?2:1))throw new InvalidOperationException("Thread power");
                yield return Play(1,2,2,target);
                yield return Shot(tag+"-end-"+target);
                Debug.Log($"PROBE {tag} target={target} hp={Field.foes[0].hp}/{Field.foes[1].hp}");
                if(Field.foes[0].hp!=(target==0?0:14)||Field.foes[1].hp!=(target==0?20:pair?0:1))
                    throw new InvalidOperationException("Unexpected hit");
            }
        }
    }
}
#endif
