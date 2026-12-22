using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Dice;
using Origami.Runtime.Dice;
using UnityEditor;
using UnityEngine;

namespace Origami.Tests
{
    public sealed class ChapterTests
    {
        [Test]
        public void FiveDifferentHeroesSurviveReloadWithTwoInReserve()
        {
            var j=Journey.StartTable(154);
            j.crowns=1;
            foreach(var kind in new[]{Kind.Turtle,Kind.Frog,Kind.Crane,Kind.Lion})
                Assert.True(j.Recruit(kind,Book.Names[(int)kind]));
            j.party[0].Gain(16);
            var saved=ChapterSave.Decode(JsonUtility.ToJson(j));
            Assert.AreEqual(5,saved.party.Count);
            Assert.AreEqual(3,saved.Active);
            Assert.AreEqual(Item.Flywheel,saved.party[0].kit.Last().id);
            Assert.AreEqual(Item.Hop,saved.party[2].At(0).id);
            Assert.True(saved.Toggle(0)&&saved.Toggle(4));
        }

        [Test]
        public void OriginalDeferredSaveAndOldRosterUnlockOnlyTheirOwnPlans()
        {
            var j=ChapterSave.Decode(File.ReadAllText("Docs/Dice/Workshop/Deferred-v2.json"));
            Assert.IsTrue(j.HasPlan(Kind.Frog)&&j.HasTurtlePlan&&!j.HasTurtle);
            Assert.AreEqual(0,j.works.Count);
            Assert.AreEqual(2,j.coins);
            Assert.IsFalse(j.HasPlan(Kind.Crane)||j.HasPlan(Kind.Lion));
            j.party.Add(new Figure(Kind.Crane){hp=3});
            j.party.Add(new Figure(Kind.Lion){active=false});
            j.party.Add(new Figure(Kind.Turtle));
            var old=ChapterSave.Decode(JsonUtility.ToJson(j));
            Assert.True(old.HasPlan(Kind.Lion)&&old.HasPlan(Kind.Crane));
            Assert.AreEqual(3,old.party[1].hp);
            Assert.AreEqual(Journey.Pair,old.collected);
            Assert.IsFalse(old.Recruit(Kind.Lion,"Янтарь"));
            Assert.AreEqual(JsonUtility.ToJson(old),JsonUtility.ToJson(ChapterSave.Decode(JsonUtility.ToJson(old))));
            var other=new Journey(1){tabletop=true};
            Assert.IsFalse(other.HasPlan(Kind.Lion)||other.HasTurtlePlan||other.HasPlan(Kind.Crane));
            Assert.AreEqual(Sticker.None,other.collected);
        }

        [Test]
        public void ChapterRejectsAmbiguousEditionsAndImpossibleAllocations()
        {
            var j=new Journey(88){tabletop=true,stage=3,space=11,collected=Journey.AllStickers};
            Work Piece(int id)=>new Work{number=id,edition=Guid.NewGuid().ToString("N"),kind=Kind.Frog};
            var first=Piece(1);
            first.stickers=Sticker.Seal;
            Assert.True(j.SaveWork(first)&&j.LinkWork(1,"Роса")&&j.SaveWork(Piece(2)));
            var valid=JsonUtility.ToJson(j);
            void Reject(Action<Journey> modify)
            {
                var copy=ChapterSave.Decode(valid);
                modify(copy);
                Assert.Throws<InvalidDataException>(()=>ChapterSave.Decode(JsonUtility.ToJson(copy)));
            }
            Reject(k=>k.works[1].number=1);
            Reject(k=>k.works[1].edition=k.works[0].edition);
            Reject(k=>k.works[0].edition="../folder");
            Reject(k=>k.works[1].stickers=Sticker.Seal);
            Reject(k=>k.works[1].stickers=Journey.AllStickers);
            Reject(k=>k.party[0].stickers=Sticker.None);
            Reject(k=>k.party[0].work=3);
            Reject(k=>k.collected=Journey.Pair);
            Reject(k=>k.works[1].paper=(PaperStock)255);
        }

        [TestCase("bridge",1,2,14,0)]
        [TestCase("bridge",0,1,0,20)]
        [TestCase("plain",1,1,14,1)]
        [TestCase("plain",0,1,0,20)]
        public void ReplayCapturedChoice(string tag,int target,int power,int eraser,int pin)
        {
            var b=ChapterSave.Decode(File.ReadAllText("Docs/Dice/Workshop/"+tag+"-choice.json")).battle;
            Assert.AreEqual(PaperStock.Corrugated,b.heroes[1].paper);
            CollectionAssert.AreEqual(new[]{3,0,4,0,0,0},b.dice);
            Assert.AreEqual(2,b.foes[1].crease);
            Assert.True(b.Play(new Move(b.revision,0,1,0,target)));
            Assert.AreEqual(power,b.heroes[1].power);
            Assert.True(b.Play(new Move(b.revision,1,2,2,target)));
            Assert.AreEqual(eraser,b.foes[0].hp);
            Assert.AreEqual(pin,b.foes[1].hp);
        }

        [Test]
        public void ReplayCapturedSealChoice()
        {
            var b=ChapterSave.Decode(File.ReadAllText("Docs/Dice/Workshop/seal-choice.json")).battle;
            Assert.True(b.Play(new Move(b.revision,1,2,2,1)));
            Assert.AreEqual(8,b.foes[1].hp);
            Assert.AreEqual(2,b.foes[1].crease);
            Assert.True(b.heroes[1].sealUsed);
            Assert.True(b.Play(new Move(b.revision,0,1,0,1)));
            Assert.Zero(b.foes[1].hp);
        }

        [Test]
        public void BattleOrderCannotMoveAMarkOrDuplicateASealOnLoad()
        {
            var j=new Journey(1){tabletop=true,stage=3,space=16,collected=Journey.AllStickers};
            var work=new Work{number=2,edition=Guid.NewGuid().ToString("N"),kind=Kind.Turtle,stickers=Sticker.Seal};
            Assert.True(j.SaveWork(work)&&j.LinkWork(2,"Капля")&&j.Enter());
            j.battle.foes[0].crease=2;
            j.battle.foes[0].creaseOwner=1;
            var heroes=j.battle.heroes;
            heroes[0].hp=0;
            Assert.NotNull(ChapterSave.Decode(JsonUtility.ToJson(j)));
            Array.Reverse(heroes);
            Assert.Throws<InvalidDataException>(()=>ChapterSave.Decode(JsonUtility.ToJson(j)));
            heroes[1]=heroes[0];
            Assert.Throws<InvalidDataException>(()=>ChapterSave.Decode(JsonUtility.ToJson(j)));
        }

        [TestCase(Journey.Pair)]
        [TestCase(Sticker.Seal)]
        public void RealSaveBetweenHitsPreservesOwnerLimitsAndNeverReplaysTheReward(Sticker stickers)
        {
            var j=new Journey(1){tabletop=true,stage=3,space=16,collected=Journey.AllStickers};
            var turtle=new Work{number=2,edition=Guid.NewGuid().ToString("N"),kind=Kind.Turtle,
                stickers=stickers,paper=PaperStock.Corrugated};
            Assert.True(j.SaveWork(turtle)&&j.LinkWork(2,"Капля"));
            foreach(var hero in j.party)hero.Gain(6);
            Assert.True(j.Enter());
            string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".json");
            var save=new ChapterSave(file);
            Battle Reload()
            {
                var before=JsonUtility.ToJson(j);
                save.Queue(j);
                j=save.Load();
                Assert.IsNull(save.TakeError());
                Assert.NotNull(j);
                Assert.AreEqual(before,JsonUtility.ToJson(j));
                Assert.Zero(j.battle.Effects.Count);
                return j.battle;
            }
            try
            {
                Assert.AreEqual(1,j.battle.Effects.Count);
                var b=Reload();
                Assert.AreEqual(2,b.heroes[1].shield);
                Assert.True(b.Play(new Move(b.revision,1,0,0,0))&&b.Play(new Move(b.revision,0,0,2,0))&&
                    b.Play(new Move(b.revision,0,0,1,1))&&b.End());
                while(b.Left>0)
                {
                    var attack=Tactics.Choose(b);
                    if(attack.HasValue)Assert.True(b.Play(attack.Value));
                    else
                    {
                        int low=Tactics.RerollIndex(b);
                        if(low<0)break;
                        Assert.True(b.Reroll(low,b.revision));
                    }
                }
                b=Reload();
                bool pair=stickers==Journey.Pair;
                Assert.AreEqual(pair,b.heroes[1].carbonUsed);
                Assert.AreEqual(pair?2:1,b.foes[1].creaseOwner);
                Assert.True(b.End()&&b.Play(new Move(b.revision,1,0,1,1)));
                Assert.AreEqual(5,b.heroes[1].shield);
                Assert.True(b.Play(pair?new Move(b.revision,0,1,0,1):new Move(b.revision,1,2,2,1)));
                Assert.AreEqual(1,b.Effects.Count);
                b=Reload();
                Assert.AreEqual(pair,b.heroes[1].threadUsed);
                Assert.AreEqual(!pair,b.heroes[1].sealUsed);
                Assert.True(b.Play(pair?new Move(b.revision,1,2,2,1):new Move(b.revision,0,1,0,1)));
                Assert.AreEqual(0,b.foes[1].hp);
                Assert.Zero(b.Effects.Count);
            }
            finally
            {
                save.Flush();
                foreach(string suffix in new[]{"",".tmp",".bak"})if(File.Exists(file+suffix))File.Delete(file+suffix);
            }
        }

        [Test]
        public void BuildStartsAtChapterAndIncludesBothWorkshopsAndTheLake()
        {
            var list = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            CollectionAssert.AreEqual(new[] {"Assets/Scenes/PaperChapter.unity","Assets/Scenes/Workshop.unity",
                "Assets/Scenes/FirstPlayable/FrogWorkshop.unity","Assets/Scenes/AstraMain.unity",
                "Assets/Scenes/AstraFirstPerson.unity"}, list);
        }

        [Test]
        public void PrintedLakeSignsMatchEveryStopInTheJourney()
        {
            string svg=File.ReadAllText("ArtSource/Sunroom/Board/LakeWind.svg");
            string[] symbols={"flag","coin","find","battle","upgrade","rest","letter","shop","wind","crown"};
            var atlas=Resources.Load<Texture2D>("City/BoardMarks");
            Assert.IsNotNull(atlas);
            Assert.AreEqual(StopKind.Start,Journey.StopAt(0));
            Assert.AreEqual(StopKind.Crown,Journey.StopAt(34));
            int from=svg.IndexOf("id=\"step01\"",StringComparison.Ordinal);
            Assert.Greater(from,0);
            for (int i=1;i<=34;i++)
            {
                int next=svg.IndexOf($"id=\"step{i+1:D2}\"",from,StringComparison.Ordinal);
                Assert.Greater(next,from);
                if (i>1)
                {
                    string symbol=symbols[(int)Journey.StopAt(i-1)];
                    StringAssert.Contains($"href=\"#lake-{symbol}\"",svg.Substring(from,next-from),$"Cell {i-1}");
                }
                from=next;
            }
        }

        [Test]
        public void TableRequiresARealStopAndPreservesAnUnspentThrow()
        {
            var j=new Journey(99){tabletop=true,stage=1,space=1};
            Assert.IsTrue(j.RollTravel(6));
            Assert.IsTrue(j.Land(2));
            Assert.IsTrue(j.RollTravel(4));
            var stored=ChapterSave.Decode(JsonUtility.ToJson(j));
            Assert.IsTrue(stored.braked);
            Assert.AreEqual(2,stored.space);
            Assert.AreEqual(4,stored.travel);
            Assert.AreEqual(6,stored.Reach);
            j.space=34;
            Assert.Throws<InvalidDataException>(()=>ChapterSave.Decode(JsonUtility.ToJson(j)));
            j.space=2;
            j.page=Page.Market;
            Assert.Throws<InvalidDataException>(()=>ChapterSave.Decode(JsonUtility.ToJson(j)));
        }

        [Test]
        public void NamedFrogAndPendingRewardSurviveReloadWithoutPayingTwice()
        {
            var j=new Journey(438){tabletop=true};
            Assert.IsTrue(j.party[0].TryName("Тинка"));
            Assert.IsTrue(j.RollTravel(6) && j.Land(1) && j.Enter());
            var reload=ChapterSave.Decode(JsonUtility.ToJson(j));
            Assert.AreEqual("Тинка",reload.battle.heroes[0].Name);
            j.battle.heroes[0].nickname="Иная";
            Assert.Throws<InvalidDataException>(()=>ChapterSave.Decode(JsonUtility.ToJson(j)));
            j.party[0].nickname=j.battle.heroes[0].nickname="<i>подлог</i>";
            Assert.Throws<InvalidDataException>(()=>ChapterSave.Decode(JsonUtility.ToJson(j)));
            reload.battle.foes[0].hp=0;
            Assert.IsTrue(reload.Finish());
            j=ChapterSave.Decode(JsonUtility.ToJson(reload));
            Assert.AreEqual(Page.Victory,j.page);
            Assert.AreEqual("Тинка",j.party[0].Name);
            Assert.AreEqual(2,j.party[0].level);
            Assert.IsTrue(j.HasTurtlePlan);
            Assert.IsFalse(j.HasTurtle);
            Assert.IsTrue(j.CanAssembleTurtle);
            Assert.IsFalse(j.Finish() || j.RollTravel(4));
            Assert.IsTrue(j.RecruitTurtle("Тортилла"));
            j=ChapterSave.Decode(JsonUtility.ToJson(j));
            Assert.AreEqual(Page.Victory,j.page);
            Assert.AreEqual(1,j.space);
            Assert.IsTrue(j.HasTurtle && j.HasTurtlePlan);
            Assert.IsFalse(j.RecruitTurtle("Вторая"));
            Assert.IsTrue(j.ReturnToBoard());
            Assert.IsFalse(j.ReturnToBoard());
            Assert.AreEqual(2,j.coins);
            Assert.AreEqual(2,j.party.Count);
            Assert.IsTrue(j.RollTravel(6) && j.Land(7) && j.Enter());
            j=ChapterSave.Decode(JsonUtility.ToJson(j));
            Assert.AreEqual("Тортилла",j.party[1].Name);
            Assert.AreEqual("Тортилла",j.battle.heroes[1].Name);
            j.battle.heroes[1].nickname="Иная";
            Assert.Throws<InvalidDataException>(()=>ChapterSave.Decode(JsonUtility.ToJson(j)));
            j.party[1].nickname=j.battle.heroes[1].nickname="<i>подлог</i>";
            Assert.Throws<InvalidDataException>(()=>ChapterSave.Decode(JsonUtility.ToJson(j)));
        }

        [Test]
        public void ExistingUnnamedTurtleKeepsItsProgressAndCannotBeRecruitedAgain()
        {
            var old=new Journey(7){tabletop=true,stage=2,space=7};
            old.party.Add(new Figure(Kind.Turtle));
            old.party[1].Gain(2);
            var j=ChapterSave.Decode(JsonUtility.ToJson(old));
            Assert.IsTrue(j.HasTurtlePlan && j.HasTurtle);
            Assert.IsFalse(j.CanAssembleTurtle || j.RecruitTurtle("Дубль"));
            Assert.AreEqual(2,j.party.Count);
            Assert.AreEqual(2,j.party[1].level);
            Assert.AreEqual("Черепаха",j.party[1].Name);
        }

        [TestCase(1,1)] [TestCase(1,2)] [TestCase(1,3)]
        [TestCase(2,1)] [TestCase(2,2)] [TestCase(2,3)]
        [TestCase(3,1)] [TestCase(3,2)] [TestCase(3,3)]
        public void RoundTripAllSides(int allies,int enemies)
        {
            var j = new Journey(201);
            if (allies>1) j.party.Add(new Figure(Kind.Turtle));
            if (allies>2) j.party.Add(new Figure(Kind.Crane));
            j.stage = enemies==1?0:enemies==2?2:7;
            Assert.True(j.Enter());
            j.battle.priority=enemies-1;
            Assert.AreEqual(allies+1,j.battle.Left);
            var move=j.battle.Choices().First();
            var preview=j.battle.Preview(move);
            Assert.True(j.battle.Play(move));
            Assert.False(j.battle.Play(move));
            Assert.AreEqual(JsonUtility.ToJson(preview),JsonUtility.ToJson(j.battle));
            var loaded=ChapterSave.Decode(JsonUtility.ToJson(j));
            Assert.AreEqual(JsonUtility.ToJson(j),JsonUtility.ToJson(loaded));
            Assert.AreEqual(j.battle.End(),loaded.battle.End());
            Assert.AreEqual(enemies+1,loaded.battle.Left);
            Assert.AreEqual(JsonUtility.ToJson(j),JsonUtility.ToJson(loaded));
        }

        [Test]
        public void InterruptedRoutePreservesLevelUpsPurchasesAndMapVisits()
        {
            var original = new Journey(324);
            var loaded = new Journey(324);
            for (int i=0;i<=Journey.Last;i++)
            {
                foreach(var j in new[]{ original,loaded })
                {
                    Assert.True(j.Enter());
                    j.battle.heroes[0].hp-=2;
                    foreach(var e in j.battle.foes) e.hp=0;
                    Assert.True(j.Finish());
                    Assert.False(j.Finish());
                    Assert.AreEqual(i==Journey.Last ? Page.Crown : Page.Fork,j.page);
                    Assert.AreEqual(Math.Min(i+1,Journey.Last),j.stage);
                }
                loaded=ChapterSave.Decode(JsonUtility.ToJson(loaded));
                Assert.AreEqual(JsonUtility.ToJson(original),JsonUtility.ToJson(loaded));
                if (i==Journey.Last) break;
                foreach (var j in new[] {original, loaded})
                {
                    Assert.False(j.Take(0));
                    if (j.Path(2)==Tile.Stall)
                    {
                        Assert.True(j.Visit(2));
                        Assert.True(j.Take(0));
                        Assert.False(j.Take(0));
                    }
                    else
                    {
                        Assert.True(j.Visit(1));
                        var piece=j.party.SelectMany(f=>f.kit).First(p=>!p.plus);
                        Assert.True(j.Improve(piece));
                        Assert.False(j.Improve(piece));
                    }
                    Assert.False(j.Visit(0));
                }
                loaded=ChapterSave.Decode(JsonUtility.ToJson(loaded));
                Assert.AreEqual(JsonUtility.ToJson(original),JsonUtility.ToJson(loaded));
            }
            Assert.AreEqual(Page.Crown,loaded.page);
            Assert.AreEqual(10,loaded.coins);
            Assert.AreEqual(2,loaded.box.Count);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void OldPrizeSaveAdvancesOnceWithoutPayingAgain(int version)
        {
            var old=new Journey(9001){ version=version,page=(Page)2,stage=2,coins=6 };
            old.party[0].Gain(6);
            old.party.Add(new Figure(Kind.Turtle));
            old.party.Add(new Figure(Kind.Crane));
            old.box.Add(new Piece(Item.Scissors));
            var loaded=ChapterSave.Decode(JsonUtility.ToJson(old));
            Assert.AreEqual(Page.Fork,loaded.page);
            Assert.AreEqual(3,loaded.stage);
            Assert.AreEqual(6,loaded.coins);
            Assert.AreEqual(Item.Scissors,loaded.box.Single().id);
            Assert.AreEqual(3,loaded.party.Count);
            Assert.AreEqual(3,loaded.party[0].level);
            Assert.AreEqual(3,loaded.party[0].kit.Count);
            Assert.False(loaded.Finish());
            Assert.False(loaded.Take(0));
            Assert.False(loaded.Take(2));
            string next=JsonUtility.ToJson(loaded);
            Assert.AreEqual(next,JsonUtility.ToJson(ChapterSave.Decode(next)));
            Assert.True(loaded.Visit(2));
            Assert.AreEqual(Page.Market,loaded.page);
            old.stage=Journey.Last;
            Assert.Throws<InvalidDataException>(()=>ChapterSave.Decode(JsonUtility.ToJson(old)));
        }

        [Test]
        public void InvalidPrimaryFallsBackAndNextSaveDoesNotDestroyBackup()
        {
            string path=Path.Combine(Application.temporaryCachePath,Guid.NewGuid().ToString("N")+".json");
            try
            {
                var save = new ChapterSave(path);
                var r=new Journey(160);
                save.Queue(r);
                save.Flush();
                Assert.IsNull(save.TakeError());
                r.Enter();
                save.Queue(r);
                save.Flush();
                Assert.IsNull(save.TakeError());
                File.WriteAllText(path,"{bad");
                var copy=save.Load();
                Assert.NotNull(copy);
                Assert.AreEqual(Page.Map,copy.page);
                Assert.NotNull(save.Notice);
                save.Queue(copy);
                save.Flush();
                Assert.IsNull(save.TakeError());
                Assert.AreEqual(160,ChapterSave.Decode(File.ReadAllText(path+".bak")).seed);
                Assert.AreEqual(160,save.Load().seed);
                Assert.Throws<InvalidDataException>(()=>ChapterSave.Decode("{\"version\":99}"));
            }
            finally
            {
                foreach (var file in Directory.GetFiles(Application.temporaryCachePath,Path.GetFileName(path)+"*"))
                    File.Delete(file);
            }
        }

        [Test]
        public void QuickChangesSaveImmutableSnapshotsInOrderAndReportWriteErrors()
        {
            var path=Path.Combine(Application.temporaryCachePath,Guid.NewGuid().ToString("N")+".json");
            var save=new ChapterSave(path);
            try
            {
                var j=new Journey(350);
                var frog=j.party[0];
                var item=frog.At(0);
                for(int n=0;n<16;n++)
                {
                    j.coins=n;
                    Assert.True(frog.Equip(item,n%4));
                    save.Queue(j);
                }
                j.coins=100;
                frog.Equip(item,0);
                var last=save.Load();
                Assert.IsNull(save.TakeError());
                Assert.AreEqual(15,last.coins);
                Assert.AreEqual(Item.Hop,last.party[0].At(3).id);
                var previous=ChapterSave.Decode(File.ReadAllText(path+".bak"));
                Assert.AreEqual(14,previous.coins);
                Assert.AreEqual(Item.Hop,previous.party[0].At(2).id);
                var bad=new ChapterSave(Path.Combine(path,"missing.json"));
                bad.Queue(j);
                bad.Flush();
                Assert.IsNotNull(bad.TakeError());
                Assert.IsNull(bad.TakeError());
                Assert.AreEqual(15,save.Load().coins);
            }
            finally
            {
                save.Flush();
                foreach(var suffix in new[]{"",".tmp",".bak"}) File.Delete(path+suffix);
            }
        }

        [Test]
        public void BackpackAndBattleKeepExactCellsOnDisk()
        {
            var j=new Journey(971);
            var hero=j.party[0];
            var large=hero.Learn(Item.Leap);
            var small=hero.kit[0];
            j.party.Add(new Figure(Kind.Crane));
            var spare=j.party[1].Learn(Item.PaperCut);
            j.Store(1,spare);
            j.Pack();
            Assert.True(j.MoveGear(0,large,0,false));
            Assert.True(j.MoveGear(0,small,3,false));
            Assert.True(j.MoveGear(0,spare,13,true));
            var roundTrip=ChapterSave.Decode(JsonUtility.ToJson(j));
            Assert.AreEqual(Item.PaperCut,roundTrip.PocketAt(12).id);
            Assert.AreSame(roundTrip.PocketAt(12),roundTrip.PocketAt(13));
            Assert.IsTrue(roundTrip.Enter());
            var b=ChapterSave.Decode(JsonUtility.ToJson(roundTrip)).battle.heroes[0];
            Assert.AreEqual(Item.Leap,b.At(0).id);
            Assert.AreSame(b.At(1),b.At(0));
            Assert.IsNull(b.At(2));
            Assert.AreEqual(Item.Hop,b.At(3).id);
        }

        [Test]
        public void OldFourAcrossSavePreservesAllItemsAndCharge()
        {
            var j=new Journey(114);
            var frog=j.party[0];
            var leap=frog.Learn(Item.Leap);
            var pen=frog.Learn(Item.Pencil);
            leap.slot=1;
            pen.slot=3;
            Assert.True(j.Enter());
            j.battle.heroes[0].At(1).charge=5;
            Assert.Throws<InvalidDataException>(()=>ChapterSave.Decode(JsonUtility.ToJson(j)));
            j.version=1;
            var restored=ChapterSave.Decode(JsonUtility.ToJson(j));
            Assert.AreEqual(Journey.Format,restored.version);
            foreach(var f in new[]{restored.party[0],restored.battle.heroes[0]})
            {
                Assert.AreEqual(Item.Leap,f.At(0).id);
                Assert.AreSame(f.At(0),f.At(1));
                Assert.AreEqual(Item.Hop,f.At(2).id);
                Assert.AreEqual(Item.Pencil,f.At(3).id);
            }
            Assert.AreEqual(5,restored.battle.heroes[0].At(0).charge);
        }

        [Test]
        public void NoRevivalFromXPAndNoLossOfKit()
        {
            var j=new Journey(9){ stage=4 };
            j.party.Add(new Figure(Kind.Crane));
            j.party[0].kit[0].plus=true;
            j.Enter();j.battle.heroes[0].hp=0;
            foreach (var f in j.battle.foes) f.hp=0;
            Assert.True(j.Finish());
            j=ChapterSave.Decode(JsonUtility.ToJson(j));
            Assert.AreEqual(0,j.party[0].hp);
            Assert.AreEqual(1,j.party[0].level);
            Assert.True(j.party[0].kit[0].plus);
            Assert.False(j.Toggle(0));
            j.Visit(0);
            Assert.True(j.party[0].active);
            Assert.AreEqual(2,j.party[0].level);
            Assert.AreEqual(j.party[0].max,j.party[0].hp);
        }
    }
}
