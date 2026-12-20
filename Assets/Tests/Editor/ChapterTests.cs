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
