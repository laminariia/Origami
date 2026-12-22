#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Origami.Core.Dice;
using UnityEngine;
using Unity.Profiling;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        static readonly bool Probe = Array.IndexOf(Environment.GetCommandLineArgs(),"-chapterProbe")>=0;
        static string ProofPath => Path.GetFullPath(Path.Combine(Application.dataPath,"..","Proof"));

        static Journey Full()
        {
            var j=new Journey(164);
            j.stage=7;
            j.party.Add(new Figure(Kind.Turtle));
            j.party.Add(new Figure(Kind.Crane));
            foreach (var f in j.party) f.Gain(11);
            j.party[0].Learn(Item.Stitch);
            j.party[1].Learn(Item.Pencil);
            j.party[2].hp=9;
            j.Enter();
            j.battle.dice=new[]{6,3,2,5,0,0};
            return j;
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            CaptureShot(name);
        }

        void CaptureShot(string name)
        {
            int w=Screen.width,h=Screen.height;
            var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,w,h),0,0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(ProofPath,name+"-"+w+"x"+h+".rgb"),tex.GetRawTextureData());
            Destroy(tex);
        }

        bool Tap(Cmd cmd,int id=0)
        {
            foreach(var spot in spots)
            {
                if (spot.cmd!=cmd || spot.id!=id) continue;
                Pointer(spot.rect.center,true,true,false);
                return true;
            }
            Debug.LogError("MISS "+cmd+"/"+id);
            return false;
        }

        IEnumerator Send(Cmd cmd,int id=0)
        {
            yield return new WaitForEndOfFrame();
            if(cmd==Cmd.Card || cmd==Cmd.Return)
                for(int frame=0;!DeckVisible && frame<120;frame++) yield return new WaitForEndOfFrame();
            if (!Tap(cmd,id)) throw new InvalidOperationException("Unavailable input "+cmd);
        }

        IEnumerator WorkshopProbe()
        {
            run=new Journey(608);
            Resume();
            yield return Send(Cmd.Desk);
            while(loading) yield return null;
            yield return Shot("desk");
            workshop.StartFrog();
            foreach(bool front in new[]{true,false})
                for(int stripe=0;stripe<4;stripe++)
                    workshop.InkSurfaces.Stroke(front,new Vector2(0,.1f+stripe*.24f),new Vector2(1,.27f+stripe*.24f),
                        FirstPlayable.PaperInk.Tool.Marker,front?new Color32(27,116,146,255):new Color32(194,74,60,255),2);
            workshop.InkSurfaces.Apply();
            while(!workshop.Finished)
            {
                workshop.CommitCurrentStepImmediately();
                yield return null;
            }
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot("folded");
            var area=Screen.safeArea;
            float scale=Mathf.Min(area.width/1050f,area.height/710f);
            var take=new Vector2(area.xMax-120*scale,area.yMax-140*scale);
            workshop.HandlePointerFrame(take,true,true);
            workshop.HandlePointerFrame(take,false,false);
            while(loading) yield return null;
            yield return new WaitForSecondsRealtime(.45f);
            yield return Shot("handmade");
            int opaque=madeFrog?madeFrog.GetPixels32().Count(p=>p.a>100):0;
            Debug.Log("PROBE workshop pixels="+opaque);
            if (opaque<500 || opaque>=384*384) Debug.LogError("PROBE bad portrait");
            yield return Send(Cmd.Enter);
            yield return new WaitForSecondsRealtime(.65f);
            yield return Shot("handmade-in-battle");
            if(pressFrog==null || !File.Exists(FoldPath)) throw new InvalidOperationException("Workshop drawing lost");
            yield return Send(Cmd.Ally);
            yield return new WaitForSecondsRealtime(.35f);
            yield return Shot("handmade-focus");
            Time.captureFramerate=30;
            Field.foes[0].hp=1;
            yield return Send(Cmd.Die);
            yield return Send(Cmd.Card);
            yield return new WaitUntil(()=>!InFight);
            if(!ShowingLevel || openings[0].actor.kind!=Kind.Frog) throw new InvalidOperationException("Workshop level");
            while(ViewTime-openedAt<.23f) yield return null;
            if(!levelFolded) throw new InvalidOperationException("Workshop level lost the sheet");
            yield return Shot("handmade-rise");
            while(ViewTime-openedAt<.9f) yield return null;
            yield return Shot("handmade-level");
            yield return Send(Cmd.Level);
            run=ExampleFight();
            Resume();
            yield return FilmWait(20);
            yield return Shot("handmade-party");
            yield return Send(Cmd.Foe,2);
            yield return Send(Cmd.Ally);
            yield return FilmWait(15);
            yield return Shot("handmade-party-focus");
            Time.captureFramerate=0;
        }

        IEnumerator RouteShop(int choice,string shot)
        {
            int start=run.coins;
            int items=run.box.Count;
            yield return new WaitForSecondsRealtime(.65f);
            yield return Shot(shot);
            yield return Send(Cmd.Pick,choice);
            if(run.coins!=start-Journey.ShopPrice || run.box.Count!=items+1)
                throw new InvalidOperationException("Purchase "+shot);
            yield return new WaitUntil(()=>!ShowingShop);
        }

        void LakeCheckpoint(string action)
        {
            if (!run.ValidTable() || JsonUtility.ToJson(file.Load())!=JsonUtility.ToJson(run))
                throw new InvalidOperationException($"Lake save {action} space={run.space} page={run.page} die={run.travel}");
        }

        IEnumerator LakeWalk()
        {
            while(run.space<run.Gate)
            {
                yield return Send(Cmd.Throw);
                yield return new WaitUntil(()=>!loading && !TableMoving);
                LakeCheckpoint("roll");
                if(run.travel==0) throw new InvalidOperationException("No travel roll");
                if(run.space==0 || run.space==1) yield return Shot("lake-choices-"+run.space);
                bool wounded=run.party.Any(f=>f.hp<f.max);
                // Save the brake for a rest just before the fight, once it comes into reach.
                bool saveBrake=wounded && run.Reach<run.Gate-1 && Journey.StopAt(run.Gate-1)==StopKind.Rest;
                int to=saveBrake?run.Reach:Enumerable.Range(run.space+1,run.Reach-run.space).Where(run.CanLand)
                    .OrderByDescending(i=>Journey.StopAt(i) switch {
                        StopKind.Rest when wounded=>5,
                        StopKind.Letter when wounded=>4,
                        StopKind.Market when run.coins>=Journey.ShopPrice=>3,
                        StopKind.Press=>2, StopKind.Find=>1, _=>0
                    }).ThenByDescending(i=>i).First();
                Debug.Log($"PROBE lake {run.space} die={run.travel} reach={run.Reach} to={to} {Journey.StopAt(to)}");
                yield return Send(Cmd.Land,to);
                yield return new WaitUntil(()=>!loading && !TableMoving);
                if(run.space!=to || run.travel!=0) throw new InvalidOperationException("Landing "+to);
                LakeCheckpoint("land");
                switch(run.page)
                {
                    case Page.Upgrade:
                        yield return Send(chosen==null?Cmd.Pack:Cmd.Improve);
                        break;
                    case Page.Event:
                        yield return Send(Cmd.Letter);
                        break;
                    case Page.Market:
                        if(run.coins>=Journey.ShopPrice) yield return RouteShop(0,"lake-market-"+to);
                        else yield return Send(Cmd.Pick,2);
                        break;
                }
                yield return new WaitUntil(()=>!loading && !TableMoving);
                while(ShowingLevel) yield return Send(Cmd.Level);
                if(run.page!=Page.Map) throw new InvalidOperationException("Lake event "+to);
                LakeCheckpoint("map");
            }
        }

        IEnumerator RouteProbe(bool lake=false)
        {
            fast=true;
            run=lake?Journey.StartTable(9001):new Journey(9001);
            Resume();Save();
            if(lake)
            {
                yield return new WaitUntil(()=>!loading && !TableMoving);
                yield return Shot("lake-table");
            }
            int commands=0;
            for(int stage=0;stage<=Journey.Last;stage++)
            {
                if(lake) yield return LakeWalk();
                if(lake && stage==Journey.Last)
                {
                    // Equip the Crane's newly unlocked attack before facing the Queen's guards.
                    yield return Send(Cmd.Team);
                    int crane=run.party.FindIndex(f=>f.kind==Kind.Crane);
                    yield return Send(Cmd.Hero,crane);
                    var cut=run.Backpack().Single(p=>p.id==Item.PaperCut);
                    for(int page=0;page<cut.pocket/Journey.PageSize;page++) yield return Send(Cmd.Next,1);
                    yield return Send(Cmd.Pocket,cut.pocket);
                    yield return Send(Cmd.Slot,0);
                    yield return Send(Cmd.Back);
                    if(run.party[crane].At(0)!=cut) throw new InvalidOperationException("Crane loadout");
                    LakeCheckpoint("loadout");
                }
                yield return Send(Cmd.Enter);
                if(lake)
                {
                    yield return new WaitUntil(()=>!loading && !TableMoving);
                    if(!InFight || run.stage!=stage) throw new InvalidOperationException("Lake battle "+stage);
                    if(stage==0 || stage==Journey.Last)
                    {
                        yield return new WaitForSecondsRealtime(.65f);
                        yield return Shot(stage==0?"lake-battle":"lake-queen");
                    }
                }
                while (InFight)
                {
                    var b=Field;
                    if (b.enemy || b.Done) { yield return null;continue; }
                    if (++commands>300) throw new InvalidOperationException("Stalled route");
                    var choice=Tactics.Choose(b);
                    if (!choice.HasValue)
                    {
                        int low=Tactics.RerollIndex(b);
                        if (low>=0)
                        {
                            yield return Send(Cmd.Die,low);
                            yield return Send(Cmd.Reroll);
                        }
                        else yield return Send(Cmd.End);
                        continue;
                    }
                    var m=choice.Value;
                    var prediction=b.Preview(m);
                    var aim=b.heroes[m.Actor].At(m.Slot).Card.Aim;
                    if (aim==Aim.Enemy || aim==Aim.Adjacent)
                    {
                        if (b.priority!=m.Target) yield return Send(Cmd.Foe,m.Target);
                        prediction.priority=Battle.Valid(prediction.foes,m.Target)?m.Target:-1;
                    }
                    yield return Send(Cmd.Ally,m.Actor);
                    yield return Send(Cmd.Die,m.Die);
                    yield return Send(Cmd.Card,m.Slot);
                    if (m.Other>=0)
                    {
                        yield return Send(Cmd.Die,m.Other);
                        yield return Send(Cmd.Card,m.Slot);
                    }
                    if (aim==Aim.Friend) yield return Send(Cmd.Ally,m.Target);
                    if(JsonUtility.ToJson(b)!=JsonUtility.ToJson(prediction))
                        throw new InvalidOperationException("Input differed from preview "+m);
                }
                if(lake) yield return new WaitUntil(()=>!loading && !TableMoving);
                Debug.Log($"PROBE route stage={stage} page={run.page} decisions={commands} coins={run.coins}");
                if (run.page==Page.Lost) throw new InvalidOperationException("Lost at "+stage);
                var settled=JsonUtility.ToJson(run);
                if (JsonUtility.ToJson(file.Load())!=settled) throw new InvalidOperationException("Settled save "+stage);
                while(ShowingLevel)
                {
                    var reveal=openings[openingIndex];
                    Debug.Log($"CITY level {stage} {reveal.actor.kind} {reveal.level} {reveal.unlock?.id} slot={reveal.unlock?.slot}");
                    yield return new WaitForSecondsRealtime(.9f);
                    yield return Shot("level-"+stage+"-"+openingIndex);
                    yield return Send(Cmd.Level);
                    if(JsonUtility.ToJson(run)!=settled) throw new InvalidOperationException("Reveal changed inventory");
                }
                if (stage==Journey.Last) break;
                if(lake)
                {
                    if(run.page!=Page.Victory || run.stage!=stage+1 || run.braked)
                        throw new InvalidOperationException("Lake victory "+stage);
                    if(stage==0)
                    {
                        if(run.coins!=2 || run.party.Count!=1 || run.party[0].kind!=Kind.Helper ||
                            run.party[0].level!=2 || !run.CanAssembleTurtle || run.HasPlan(Kind.Frog))
                            throw new InvalidOperationException("First reward");
                        yield return Shot("lake-victory");
                        yield return Send(Cmd.Plan);
                        yield return Shot("lake-plan");
                        yield return Send(Cmd.Plan);
                    }
                    yield return Send(Cmd.ReturnBoard);
                    if(run.page!=Page.Map) throw new InvalidOperationException("Lake return "+stage);
                    LakeCheckpoint("victory");
                    if(stage==0)
                    {
                        // OpeningGame exercises the actual drags. This probe plays the whole campaign.
                        if(!run.RecruitTurtle("Капля")) throw new InvalidOperationException("Second hero");
                        Save();
                        LakeCheckpoint("squad");
                    }
                    if(stage==1 && !run.HasPlan(Kind.Frog)) throw new InvalidOperationException("Missing frog plan");
                    if(stage==2)
                    {
                        if(run.party.Count!=2||!run.HasPlan(Kind.Crane)||!run.Recruit(Kind.Crane,"Ветер"))
                            throw new InvalidOperationException("Crane must wait for assembly");
                        Save();
                        LakeCheckpoint("crane");
                    }
                    yield return new WaitUntil(()=>!loading && !TableMoving);
                    continue;
                }
                if (run.page!=Page.Fork || run.stage!=stage+1)
                    throw new InvalidOperationException("Fork "+run.stage+" "+run.page);
                if(stage==0)
                {
                    if(run.box.Count!=0 || run.coins!=2) throw new InvalidOperationException("First reward");
                    yield return Shot("first-fork");
                    yield return Send(Cmd.Fork,1);
                    yield return Send(Cmd.Improve);
                }
                else if(stage==1)
                {
                    yield return Send(Cmd.Fork,2);
                    yield return Send(Cmd.Letter,1);
                }
                else if(stage==2 || stage==5)
                {
                    yield return Send(Cmd.Fork,2);
                    yield return RouteShop(stage==2?0:1,"market-"+stage);
                }
                else yield return Send(Cmd.Fork,0);
                if(run.page!=Page.Map) throw new InvalidOperationException("Map "+stage);
                var stored=file.Load();
                if (JsonUtility.ToJson(stored)!=JsonUtility.ToJson(run))
                    throw new InvalidOperationException("Checkpoint "+stage);
                run=stored;
                Resume();
            }
            if(run.page!=Page.Crown || (!lake && run.coins!=10)) throw new InvalidOperationException("Finale");
            Debug.Log("PROBE finale "+run.report.Replace("\n"," / "));
            yield return Shot("crown");
            for(int i=0;i<3;i++) yield return Send(Cmd.Fold);
            yield return Shot("won");
            yield return Send(Cmd.More);
            if(lake)
            {
                yield return new WaitUntil(()=>!loading && !TableMoving);
                if(run.stage!=3 || run.space!=11 || run.page!=Page.Map || run.crowns!=1 ||
                    !run.HasPlan(Kind.Lion)||run.party.Any(f=>f.kind==Kind.Lion))
                    throw new InvalidOperationException("Lake new lap");
                LakeCheckpoint("new lap");
                yield return Shot("lake-next-lap");
                Debug.Log($"PROBE lake route complete with Lion plan, decisions={commands} coins={run.coins}");
                yield break;
            }
            yield return Send(Cmd.Team);
            if (run.Active==3) yield return Send(Cmd.Toggle,run.party.FindIndex(f=>f.active && f.Alive));
            yield return Send(Cmd.Toggle,3);
            yield return Shot("reserve");
            yield return Send(Cmd.Back);
            yield return Send(Cmd.Fork,0);
            if (run.party.Any(f=>!f.Alive)) throw new InvalidOperationException("Rest after castle");
            while(ShowingLevel)
            {
                Debug.Log($"CITY rest {openings[openingIndex].actor.kind} reached {openings[openingIndex].level}");
                yield return Send(Cmd.Level);
            }
            var restored=file.Load();
            if(JsonUtility.ToJson(restored)!=JsonUtility.ToJson(run)) throw new InvalidOperationException("New run save");
            run=restored;
            Resume();
            yield return Send(Cmd.Enter);
            if (Field.heroes.All(f=>f.kind!=Kind.Lion)) throw new InvalidOperationException("Reserve");
            Debug.Log("PROBE route complete with Lion");
        }

        readonly List<(Rect area,Sign sign,int amount,bool onHero)> printed=new List<(Rect,Sign,int,bool)>();

        IEnumerator CheckTip(Sign sign,int value,string name,bool onHero=false)
        {
            yield return new WaitForEndOfFrame();
            var area=printed.First(x=>x.sign==sign && x.amount==value &&
                (value==0 || onHero==x.onHero)).area;
            string before=JsonUtility.ToJson(run);
            foreach (float x in new[]{area.x+7,area.xMax-7})
            {
                Pointer(new Vector2(x,area.center.y),false,false,false);
                yield return new WaitForEndOfFrame();
                if (tip!=sign || tipValue!=value || before!=JsonUtility.ToJson(run))
                    throw new InvalidOperationException("Bad effect hover "+name);
            }
            if (name!=null) yield return Shot(name);
        }

        IEnumerator PressProbe()
        {
            foreach(var id in new[]{Item.Pencil,Item.Kite,Item.Ink,Item.Kite,Item.Scissors,Item.Pinwheel})
                run.box.Add(new Piece(id));
            yield return Send(Cmd.Fork,1);
            yield return Shot("upgrade");
            if (!bookbinder || pressBag || chosen!=run.party[0].At(0)) throw new InvalidOperationException("Press opened");
            yield return CheckTip(Sign.Crease,0,"upgrade-tip");
            yield return Send(Cmd.Hero,2);
            yield return Send(Cmd.Inspect,0);
            yield return Shot("press-fan");
            if (chosen.id!=Item.Fan) throw new InvalidOperationException("Press hero");
            var equipped=spots.First(s=>s.cmd==Cmd.Inspect && s.piece==chosen).rect;
            yield return Send(Cmd.PressView);
            var kite=run.box.First(p=>p.id==Item.Kite);
            int at=kite.pocket;
            yield return Send(Cmd.Inspect,at);
            yield return Shot("press-bag");
            var packed=spots.First(s=>s.cmd==Cmd.Inspect && s.piece==kite).rect;
            if (chosen!=kite || !pressBag || packed.size!=equipped.size) throw new InvalidOperationException("Press bag");
            yield return Send(Cmd.Inspect,run.box.First(p=>p.id==Item.Ink).pocket);
            yield return CheckTip(Sign.Blot,0,"press-bag-tip");
            yield return Send(Cmd.Pack);
            if (run.page!=Page.Fork || kite.plus) throw new InvalidOperationException("Press exit");
            yield return Send(Cmd.Fork,1);
            yield return Send(Cmd.PressView);
            yield return Send(Cmd.Inspect,at);
            yield return Send(Cmd.Improve);
            var stored=file.Load();
            if (stored.page!=Page.Map || !stored.PocketAt(at).plus || stored.PocketAt(at+1)!=null ||
                stored.box.Count(p=>p.plus)!=1) throw new InvalidOperationException("Press wrong copy");
            Debug.Log("PROBE press equipped/bag/preview/exit/confirm/save OK");

            run=new Journey(164) {page=Page.Upgrade};
            foreach (var k in new[]{Kind.Turtle,Kind.Crane,Kind.Lion,Kind.Helper})
                run.party.Add(new Figure(k){active=run.Active<3});
            foreach (var f in run.party)
            {
                f.Gain(16);
                foreach (var p in f.kit) f.Equip(p,-1);
            }
            foreach (var id in Book.Loot) run.box.Add(new Piece(id));
            Resume();
            int previews=0;
            foreach (var p in run.Backpack().OrderBy(p=>p.pocket))
            {
                if (p.pocket/Journey.PageSize!=bagPage) yield return Send(Cmd.Next,1);
                yield return Send(Cmd.Inspect,p.pocket);
                yield return new WaitForEndOfFrame();
                if (chosen!=p || !pressBag || !spots.Any(s=>s.cmd==Cmd.Improve))
                    throw new InvalidOperationException("Press preview "+p.id);
                if (p.id==Item.Compass) yield return Shot("press-pair");
                if (p.id==Item.Pinwheel) yield return Shot("press-uses");
                if (p.Card.Owner==Kind.Helper)
                {
                    yield return Shot("press-"+p.id);
                    yield return new WaitForSecondsRealtime(1.6f);
                }
                previews++;
            }
            if (previews!=Book.HeroCount*Book.MaxLevel+Book.Loot.Length || bagPage<1) throw new InvalidOperationException("Press coverage");
            Debug.Log("PROBE press comparisons "+previews+" across "+bagPages+" pages OK");
        }

        IEnumerator PackProbe()
        {
            run=Full();
            run.battle=null;
            run.page=Page.Map;
            foreach (var id in new[]{Item.Pinwheel,Item.Pencil,Item.Scissors,Item.Bandage,Item.Ink,Item.Foil,Item.Star})
                run.box.Add(new Piece(id));
            Resume();
            yield return Send(Cmd.Team);
            yield return Send(Cmd.Hero,2);
            yield return new WaitForEndOfFrame();
            var capacity=spots.Where(s=>s.cmd==Cmd.Pocket).ToArray();
            var kit=spots.Where(s=>s.cmd==Cmd.Slot).ToArray();
            if (capacity.Length!=20 || kit.Length!=4 ||
                !capacity.Concat(kit).All(s=>s.rect.size==kit[0].rect.size))
                throw new InvalidOperationException("Workshop cell size");
            var from=spots.First(x=>x.cmd==Cmd.Slot && x.id==1).rect.center;
            var to=spots.First(x=>x.cmd==Cmd.Slot && x.id==2).rect.center;
            Pointer(from,true,false,false);
            Pointer(to,false,false,false);
            yield return Shot("pack-drag");
            Pointer(to,false,true,false);
            var hero=run.party[2];
            if (hero.At(2).id!=Item.Fan || hero.At(2)!=hero.At(3) || hero.At(1).id!=Item.Beak)
                throw new InvalidOperationException("Column exchange");
            yield return Send(Cmd.Slot,0);
            yield return Send(Cmd.Slot,1);
            if (hero.At(0).id!=Item.Beak || hero.At(1).id!=Item.Tailwind)
                throw new InvalidOperationException("Small exchange");
            yield return Shot("equipment");
            var scissors=run.box.First(p=>p.id==Item.Scissors);
            int old=scissors.pocket;
            var lower=GearCell(true,old+1,1).center;
            var upper=GearCell(false,0,1).center;
            Pointer(lower,true,false,false);
            Pointer(upper,false,false,false);
            yield return Shot("pack-snap");
            Pointer(upper,false,true,false);
            if (hero.At(0)!=scissors || hero.At(1)!=scissors ||
                run.PocketAt(old).id!=Item.Beak || run.PocketAt(old+1).id!=Item.Tailwind)
                throw new InvalidOperationException("Occupied cross-grid exchange");
            yield return new WaitForEndOfFrame();
            Pointer(upper,true,false,false);
            Pointer(lower,false,true,false);
            if (hero.At(0).id!=Item.Beak || hero.At(1).id!=Item.Tailwind || scissors.pocket!=old)
                throw new InvalidOperationException("Reverse exchange");
            var ink=run.box.First(p=>p.id==Item.Ink);
            yield return Send(Cmd.Pocket,ink.pocket);
            yield return Shot("pack-inspect");
            yield return CheckTip(Sign.Blot,0,"pack-tip");
            if (chosen!=ink) throw new InvalidOperationException("Unpinned details");
            yield return Send(Cmd.Pocket,ink.pocket);
            yield return Send(Cmd.Back);
            run=file.Load();
            Resume();
            yield return Send(Cmd.Team);
            yield return Send(Cmd.Hero,2);
            pointer=KitArea.center+new Vector2(140,-60);
            yield return Shot("pack-crane");
            yield return Send(Cmd.Back);
            yield return Send(Cmd.Enter);
            yield return Send(Cmd.Ally,2);
            for(int n=0;n<4;n++)
                if (Field.heroes[2].At(n).id!=hero.At(n).id) throw new InvalidOperationException("Lost layout");
            pointer=new Vector2(700,10);
            yield return new WaitForSecondsRealtime(.55f);
            yield return Shot("battle-crane");
            Debug.Log("PROBE backpack drag/click/save/battle OK");
        }

        IEnumerator GridProbe()
        {
            // All nine sizes, including a deliberately sparse kit and a full status line.
            for (int allies=1;allies<=3;allies++)
            for (int foes=1;foes<=3;foes++)
            {
                run=Full();
                run.battle=null;
                run.page=Page.Map;
                run.stage=foes==1?1:foes==2?3:7;
                for(int i=allies;i<3;i++) run.party[i].active=false;
                var hero=run.party[0];
                if (allies==1) run.Store(0,hero.At(1));
                Resume();
                yield return Send(Cmd.Enter);
                yield return Send(Cmd.Foe,foes-1);
                yield return Send(Cmd.Ally,0);
                if (allies==2 && foes==3)
                    foreach (var f in Field.heroes.Concat(Field.foes))
                    {
                        f.shield=7; f.power=2; f.blot=3; f.weak=2; f.crease=2;
                    }
                yield return new WaitForSecondsRealtime(.22f);
                yield return new WaitForEndOfFrame();
                foreach (var s in spots)
                {
                    var r=s.rect;
                    if (r.xMin<0 || r.yMin<0 || r.xMax>Width || r.yMax>Height ||
                        spots.Any(x=>x.cmd!=s.cmd && x.rect.Overlaps(r)))
                        throw new InvalidOperationException("Obscured input "+s.cmd+" "+r);
                }
                if (spots.Count(x=>x.cmd==Cmd.Ally)!=allies || spots.Where(x=>x.cmd==Cmd.Foe).Select(x=>x.id).Distinct().Count()!=foes ||
                    spots.Count(x=>x.cmd==Cmd.Card)!=hero.kit.Count(p=>p.slot>=0) ||
                    spots.Count(x=>x.cmd==Cmd.Die)!=Field.Left)
                    throw new InvalidOperationException("Missing spot "+allies+"v"+foes);
                for(int i=0;i<foes;i++)
                    if(units[3+i].yMin-31<=177)
                        throw new InvalidOperationException("Aim under help "+allies+"v"+foes);
                yield return Shot("field-"+allies+"v"+foes);
                if (allies==2 && foes==3)
                {
                    yield return CheckTip(Sign.Crease,0,"battle-tip");
                    yield return CheckTip(Sign.Die,0,null);
                    yield return CheckTip(Sign.Power,0,null);
                    yield return CheckTip(Sign.Shield,7,"hero-tip",true);
                    yield return CheckTip(Sign.Crease,2,null,true);
                    yield return CheckTip(Sign.Weak,2,null);
                    yield return CheckTip(Sign.Power,2,null);
                    yield return CheckTip(Sign.Blot,3,"enemy-tip");
                    int hp=Field.foes[0].hp;
                    fast=false;
                    EndPlayer();
                    yield return new WaitUntil(()=>impact<=.66f && StageOpen<.05f);
                    yield return CheckTip(Sign.Blot,2,"enemy-tick");
                    if (Field.foes[0].hp!=hp-3 || Field.foes[0].shield!=0 || !floats[3].Contains("−3"))
                        throw new InvalidOperationException("Automatic effects");
                    pointer=Vector2.zero;
                }
            }
            Debug.Log("PROBE grid coverage 9 matchups OK");
        }

        IEnumerator CatalogProbe()
        {
            foreach (Sign sign in Enum.GetValues(typeof(Sign)))
                if (SignColor(sign).a<.99f) throw new InvalidOperationException("Invisible sign "+sign);
            run=Full();
            Resume();
            pointer=Vector2.zero;
            Focus(0);
            yield return new WaitForSecondsRealtime(.32f);
            var wearer=Field.heroes[0];
            int cards=0;
            foreach (Item id in Enum.GetValues(typeof(Item)))
            foreach (bool plus in new[]{false,true})
            {
                var c=Book.Get(id,plus);
                if (plus && c.Owner!=Kind.Any && !Figure.IsHero(c.Owner)) continue;
                wearer.kit.Clear();
                wearer.kit.Add(new Piece(id){slot=0,plus=plus});
                yield return new WaitForEndOfFrame();
                if (spots.Count(s=>s.cmd==Cmd.Card)!=1 || printed.Count(x=>x.sign==Sign.Die)!=c.Text.Count(x=>x=='□'))
                    throw new InvalidOperationException("Card render "+c.Name);
                cards++;
            }
            if (cards!=82) throw new InvalidOperationException("Card count "+cards);
            Debug.Log("PROBE card faces "+cards+" and effect hover OK");
        }

        IEnumerator LastSix()
        {
            for(int state=0;state<3;state++)
            {
                run=Full();
                var b=run.battle;
                b.dice=new[]{6,0,0,0,0,0};
                if (state==0) b.foes[0].hp=6;
                if (state==1) foreach(var f in b.foes) f.hp=4;
                if (state==2) b.heroes[2].hp=2;
                Resume();
                int actor=state==0?0:state==1?2:1;
                yield return Send(Cmd.Ally,actor);
                yield return Send(Cmd.Die);
                if (actor==1) yield return Send(Cmd.Card);
                pointer=actor==1?UnitRect(false,2,3).center:CardRect(0,b.heroes[actor].At(0).Card.Size).center;
                yield return new WaitForSecondsRealtime(.42f);
                yield return Shot("six"+state+"-before");
                if (actor==1) yield return Send(Cmd.Ally,2);
                else yield return Send(Cmd.Card);
                yield return new WaitForSecondsRealtime(.2f);
                yield return Shot("six"+state+"-after");
                Debug.Log($"PROBE six={state} left={b.Left} effects={lastAction}");
            }
        }

        IEnumerator DisplayProbe()
        {
            yield return Send(Cmd.Settings);
            yield return Shot("settings");
            yield return Send(Cmd.WindowMode,0);
            yield return Send(Cmd.Resolution,-1);
            var expected=SelectedSize;
            yield return Shot("window");
            yield return Send(Cmd.ApplyDisplay);
            yield return new WaitForSecondsRealtime(.8f);
            if (Screen.fullScreen || CurrentSize!=expected || settings)
                throw new InvalidOperationException("Window "+CurrentSize+" expected "+expected);
            Debug.Log("PROBE window "+CurrentSize);
            run=Full();
            Resume();
            yield return Send(Cmd.Pause);
            yield return Send(Cmd.Settings);
            yield return Send(Cmd.WindowMode,1);
            yield return Shot("settings-paused");
            yield return Send(Cmd.ApplyDisplay);
            yield return new WaitForSecondsRealtime(.8f);
            if (!pause || settings || !Screen.fullScreen || CurrentSize!=DesktopSize)
                throw new InvalidOperationException("Fullscreen "+CurrentSize+" expected "+DesktopSize);
            Debug.Log("PROBE fullscreen "+CurrentSize);
            yield return Send(Cmd.Close);
            yield return Send(Cmd.Ally,0);
            yield return Shot("resumed");
            if (focus!=0 || pause) throw new InvalidOperationException("Resume after resize");
        }

        // Exercise the standalone decoder and the actual button without touching a player's campaign.
        IEnumerator OpeningProbe(string[] args)
        {
            quiet=Array.IndexOf(args,"-silentIntro")>=0;
            AudioListener.volume=0;
            music.mute=quiet;
            gentle=Array.IndexOf(args,"-gentleIntro")>=0;
            Application.targetFrameRate=Array.IndexOf(args,"-intro30")>=0?30:60;
            introMarker=Path.Combine(ProofPath,Guid.NewGuid().ToString("N")+".seen");
            int skip=Array.IndexOf(args,"-skipAt");
            float skipAt=skip<0?float.PositiveInfinity:int.Parse(args[skip+1]);
            yield return OpenRoom();
            if (!introActive) throw new InvalidOperationException("Missing first visit");
            float[] times={1.5f,6.6f,11.3f,14.2f,20.97f,25,27,31.63f,33.52f,34.4f,35.65f,38.17f,38.9f,41.4f,42.84f,44.5f,46.6f,47.23f,47.63f};
            int shot=0;
            var end=new WaitForEndOfFrame();
            float limit=Time.realtimeSinceStartup+80;
            while (introActive && Time.realtimeSinceStartup<limit)
            {
                yield return end;
                if (!introActive || !introStarted) continue;
                if (shot<times.Length && introTime>=times[shot])
                {
                    Debug.Log($"PROBE intro t={introTime:F3} frame={introPlayer.frame} video={introPlayer.time:F3} dsp={AudioSettings.dspTime-introStart:F3}");
                    CaptureShot("intro-"+(shot++).ToString("D2"));
                }
                if (introTime>=skipAt) Pointer(SkipRect.center,true,false,false);
            }
            if (introFailed || !inviting || !introDesk || !introDesk.activeSelf || !File.Exists(introMarker) ||
                introPlayer || introTracks!=null || !music.isPlaying || (skip<0 && (shot!=times.Length || introTime<IntroEnd)))
                throw new InvalidOperationException("Opening hand-off failed at "+introTime);
            Debug.Log($"PROBE opening handed over t={introTime:F3}, silent={quiet}, gentle={gentle}");
            File.Delete(introMarker);
            yield return new WaitForSecondsRealtime(.32f);
            yield return Shot("intro-arrow");
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot("intro-invite");
            if (!Tap(Cmd.Desk)) throw new InvalidOperationException("Missing workshop");
            yield return new WaitWhile(()=>loading);
            yield return new WaitForSecondsRealtime(.5f);
            if (!workshop || workshop.Cue!=FirstPlayable.FrogWorkshop.Lesson.Fold || run!=null)
                throw new InvalidOperationException("First fold");
            yield return Shot("intro-fold");
        }

        IEnumerator Start()
        {
            if (!Probe) yield break;
            Application.runInBackground=true;
            Application.targetFrameRate=90;
            Directory.CreateDirectory(ProofPath);
            file = new ChapterSave(Path.Combine(ProofPath,"probe.json"));
            quiet=true;
            fast=false;
            Debug.Log("PROBE hardware "+SystemInfo.graphicsDeviceName+" "+SystemInfo.processorType+" "+Screen.width+"x"+Screen.height);
            yield return new WaitForSecondsRealtime(.6f);
            var args=Environment.GetCommandLineArgs();
            if (!Film && Array.IndexOf(args,"-introProof")>=0)
            {
                yield return OpeningProbe(args);
                Debug.Log("PROBE completed");
                Application.Quit();
                yield break;
            }
            if(!Film && Array.IndexOf(args,"-lakeRoute")>=0)
            {
                yield return RouteProbe(true);
                Debug.Log("PROBE completed");
                Application.Quit();
                yield break;
            }
            if(Array.IndexOf(args,"-cityDevices")>=0 || Array.IndexOf(args,"-cityAudit")>=0)
            {
                if(Array.IndexOf(args,"-cityDevices")>=0) yield return DeviceProbe();
                else yield return CompareViews();
                Debug.Log("PROBE completed");
                Application.Quit();
                yield break;
            }
            if (Film)
            {
                yield return RecordEpisode();
                Debug.Log("PROBE completed");
                Application.Quit();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-displayProbe")>=0)
            {
                yield return DisplayProbe();
                Debug.Log("PROBE completed");
                Application.Quit();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-desk")>=0)
            {
                yield return WorkshopProbe();
                Debug.Log("PROBE completed");
                Application.Quit();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-route")>=0)
            {
                yield return RouteProbe();
                yield return WorkshopProbe();
                Debug.Log("PROBE completed");
                Application.Quit();
                yield break;
            }
            bool menuProbe=Array.IndexOf(args,"-menuProbe")>=0;
            if (menuProbe) yield return LoadRoom();
            yield return Shot("title");
            if (spots.Count!=3 || spots[0].cmd!=Cmd.New || spots[1].cmd!=Cmd.Settings || spots[2].cmd!=Cmd.Quit)
                throw new InvalidOperationException("Expected Start, Settings and Quit on the title screen");
            pointer=spots[0].rect.center;
            yield return new WaitForSecondsRealtime(.32f);
            yield return Shot("start-hover");
            yield return Send(Cmd.Settings);
            yield return Shot("settings");
            yield return Send(Cmd.Music);
            Back();
            yield return Shot("discard");
            yield return Send(Cmd.Discard);
            if (menuProbe)
            {
                yield return Send(Cmd.New);
                yield return Shot("first-fold");
                yield return Send(Cmd.Title);
                run=Full();
                yield return Shot("continue");
                if (spots.Count!=4 || spots[0].cmd!=Cmd.Load || spots[1].cmd!=Cmd.New || spots[2].cmd!=Cmd.Settings ||
                    spots[3].cmd!=Cmd.Quit || spots.Any(s=>s.rect.x!=spots[0].rect.x))
                    throw new InvalidOperationException("Expected left-aligned Continue, New, Settings and Quit");
                yield return Send(Cmd.New);
                if (!confirm) throw new InvalidOperationException("Missing overwrite confirmation");
                yield return Send(Cmd.Close);
                yield return Send(Cmd.Load);
                if (title || !InFight) throw new InvalidOperationException("Resume from cover");
                Back();
                yield return Send(Cmd.Title);
                yield return new WaitForEndOfFrame();
                pointer=spots.Single(s=>s.cmd==Cmd.Quit).rect.center;
                yield return new WaitForSecondsRealtime(.32f);
                yield return Shot("quit-hover");
                Debug.Log("PROBE completed");
                yield return Send(Cmd.Quit);
                yield break;
            }
            run=Full(); Resume();
            yield return Send(Cmd.Pause);
            yield return Shot("pause");
            yield return Send(Cmd.Close);
            yield return new WaitForSecondsRealtime(.55f);
            yield return Shot("overview");
            yield return Send(Cmd.Foe,1);
            yield return Shot("locked");
            yield return Send(Cmd.Foe,1);
            pointer=Vector2.zero;
            yield return Shot("automatic");
            if (Field.priority!=-1 || file.Load().battle.priority!=-1) throw new InvalidOperationException("Target toggle");
            yield return Send(Cmd.Foe,1);
            yield return null;yield return null;
            Tap(Cmd.Ally,0);
            yield return new WaitForSecondsRealtime(.42f);
            yield return Shot("focus");
            Tap(Cmd.Die,0);
            pointer=CardRect(0,1).center;
            yield return null;
            yield return Shot("preview");
            Tap(Cmd.Shift,1);yield return null;yield return null;
            Tap(Cmd.Shift,1);yield return new WaitForSecondsRealtime(.32f);
            yield return Shot("crane");
            Tap(Cmd.Card,0);
            yield return new WaitForSecondsRealtime(.22f);
            yield return Shot("strike");
            Tap(Cmd.Overview);yield return null;yield return null;
            Tap(Cmd.End);
            yield return new WaitUntil(()=>aiStep==3 || !InFight || !Field.enemy);
            yield return Shot("enemy");
            fast=true;
            yield return new WaitUntil(()=>!InFight || !Field.enemy);
            Debug.Log("PROBE result "+JsonUtility.ToJson(run));
            run=new Journey(817);
            Resume();
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("map");
            run.Enter();StartView();
            yield return new WaitForSecondsRealtime(.45f);
            Focus(0);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("first");
            run=Full();run.battle=null;run.page=Page.Fork;Resume();
            yield return new WaitForSecondsRealtime(.3f);
            yield return Shot("fork");
            yield return PressProbe();
            yield return PackProbe();
            yield return GridProbe();
            yield return CatalogProbe();
            yield return LastSix();
            if (Screen.width>=1500 && Screen.height>=800)
            {
                yield return Measure(.2f,.085f,0);
                yield return Measure(.42f,.085f,1);
                yield return Measure(.2f,.22f,2);
                yield return Measure(.2f,.085f,3);
            }
            Debug.Log("PROBE completed");
            Application.Quit();
        }

        bool measureNoSave;
        double inputTimestamp;
        readonly List<double> paints = new List<double>(12);
        readonly List<double> saves = new List<double>(12);
        void NotePaint()
        {
            if(inputTimestamp<=0) return;
            paints.Add(1000*(Time.realtimeSinceStartupAsDouble-inputTimestamp));
            inputTimestamp=0;
        }

        IEnumerator Measure(float duration,float amount,int pass)
        {
            file.Flush();
            measureNoSave=pass==3;
            viewTime=duration;
            viewAmount=amount;
            var samples=new List<float>(512);
            var cpu=new List<long>(512);
            var gc=new List<long>(512);
            var memory=new List<long>(512);
            using var thread=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread");
            using var alloc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");
            using var heap=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Used Memory");
            int misses=0, wrong=0;
            double toAct=0, startAt=0;
            string spikes="";
            for (int r=0;r<6;r++)
            {
                run=Full();Resume();
                if (r==1) { paints.Clear(); saves.Clear(); }
                for (int n=0;n<70;n++)
                {
                    yield return null;
                    if (n==4) startAt=Time.realtimeSinceStartupAsDouble;
                    if (n==29)
                    {
                        // The slower camera experiment still covers the target at this point.
                        int extra=0;
                        while(!spots.Any(s=>s.cmd==Cmd.Card && s.id==0) && extra++<120) yield return null;
                        if(extra>0) Debug.Log($"CITY camera duration={duration} extraFrames={extra}");
                    }
                    if (n==29 && r>0)
                    {
                        inputTimestamp=Time.realtimeSinceStartupAsDouble;
                        toAct+=inputTimestamp-startAt;
                    }
                    bool ok=n switch {
                        4=>Tap(Cmd.Foe,1),9=>Tap(Cmd.Ally,0),14=>Tap(Cmd.Shift,1),19=>Tap(Cmd.Shift,1),
                        24=>Tap(Cmd.Die,0),29=>Tap(Cmd.Card,0),34=>Tap(Cmd.Overview),_=>true};
                    if(!ok) misses++;
                    if (n==27 && r==0) yield return Shot("distance"+pass);
                    if (n==32 && (Field.priority!=1 || Field.Left!=3 || Field.foes[0].hp!=Field.foes[0].max-4)) wrong++;
                    if (r==0) continue;
                    samples.Add(Time.unscaledDeltaTime*1000);
                    if (Time.unscaledDeltaTime>.033f) spikes+=$" {r}/{n}={Time.unscaledDeltaTime*1000:F1}";
                    if(thread.Valid)cpu.Add(thread.LastValue);
                    if(alloc.Valid)gc.Add(alloc.LastValue);
                    if(heap.Valid)memory.Add(heap.LastValue);
                }
            }
            file.Flush();
            samples.Sort();cpu.Sort();gc.Sort();paints.Sort();saves.Sort();
            Debug.Log($"PROBE pass={pass} n={samples.Count} duration={duration} zoom={amount} misses={misses} errors={wrong} frame_ms={samples.Average():F2}/{samples[175]:F2}/{samples[332]:F2}/{samples.Last():F2} main_ns={cpu.ElementAtOrDefault(175)}/{cpu.ElementAtOrDefault(332)} GC_bytes={gc.ElementAtOrDefault(175)}/{gc.ElementAtOrDefault(332)} heap={memory.FirstOrDefault()}/{memory.LastOrDefault()} toActionMs={toAct*200:F1} inputToPaintMs={paints.ElementAtOrDefault(2):F2}/{paints.LastOrDefault():F2} snapshotMaxMs={saves.LastOrDefault():F2} spikes={spikes}");
            measureNoSave=false;
        }
    }
}
#endif
