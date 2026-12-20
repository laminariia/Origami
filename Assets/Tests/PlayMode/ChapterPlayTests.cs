using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using Origami.Core.Dice;
using Origami.Runtime.Dice;
using Origami.Runtime.FirstPlayable;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Origami.PlayTests
{
    public sealed class ChapterPlayTests
    {
        ChapterGame game;
        string path;
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        static readonly Type Type = typeof(ChapterGame);

        // Batch mode has no Repaint. Feed the very same pointer recognizer a small hit map.
        object Call(string name, params object[] args) => Type.GetMethod(name,Private).Invoke(game,args);
        T Get<T>(string name) => (T)Type.GetField(name,Private).GetValue(game);
        void Set(string name,object value) => Type.GetField(name,Private).SetValue(game,value);

        void Reset(Journey j)
        {
            Set("run",j);
            Call("Resume");
        }
        void Spot(string name,int index,float x,Piece piece=null)
        {
            var cmd=Enum.Parse(Type.GetNestedType("Cmd",BindingFlags.NonPublic),name);
            Call("Add",new Rect(x-20,50,40,80),cmd,index,piece);
        }
        void Press(float x,bool down=true,bool up=true,bool cancel=false)
        {
            Call("Pointer",new Vector2(x,90),down,up,cancel);
        }
        void Click(string name,int index=0)
        {
            Spot(name,index,400);
            Press(400);
        }
        static Journey Crowd()
        {
            var j=new Journey(87){stage=4};
            j.party.Add(new Figure(Kind.Turtle));
            j.party.Add(new Figure(Kind.Crane));
            j.party[0].Gain(2);
            j.Enter();
            j.battle.dice=new[]{6,1,3,5,0,0};
            return j;
        }

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("PaperChapter");
            game=UnityEngine.Object.FindFirstObjectByType<ChapterGame>();
            Assert.NotNull(game);
            path=Path.Combine(Application.temporaryCachePath,"trial-"+Guid.NewGuid().ToString("N")+".json");
            Set("file",new ChapterSave(path));
            Set("quiet",true);
        }
        [TearDown]
        public void RemoveOwnSaves()
        {
            if (game) game.enabled=false;
            if (path==null) return;
            foreach (var suffix in new[]{"",".tmp",".bak",".rgba"})
                if (File.Exists(path+suffix)) File.Delete(path+suffix);
        }

        [Test]
        public void DisplaySettingsCancelReturnsToTheSameScreen()
        {
            Click("Settings");
            Assert.True(Get<bool>("settings"));
            var sizes=Get<List<Vector2Int>>("sizes");
            Assert.IsNotEmpty(sizes);
            int start=Get<int>("resolutionIndex");
            Click("Resolution",-1);
            Assert.AreEqual((start+sizes.Count-1)%sizes.Count,Get<int>("resolutionIndex"));
            Click("Resolution",1);
            Assert.AreEqual(start,Get<int>("resolutionIndex"));
            Click("Close");
            Assert.True(Get<bool>("title"));
            Assert.False(Get<bool>("settings"));

            var j=Crowd();
            Reset(j);
            string before=JsonUtility.ToJson(j);
            Click("Pause");
            Click("Settings");
            Click("WindowMode",0);
            Assert.False(Get<bool>("draftFullscreen"));
            Click("WindowMode",1);
            Assert.True(Get<bool>("draftFullscreen"));
            Call("Back");
            Assert.False(Get<bool>("settings"));
            Assert.True(Get<bool>("pause"));
            Assert.AreEqual(before,JsonUtility.ToJson(j));
        }

        [Test]
        public void StartOfTurnDamageAndFadingShieldAreVisible()
        {
            var j=Crowd();
            Reset(j);
            var f=j.battle.foes[0];
            f.shield=5;
            f.blot=3;
            int hp=f.hp;
            Call("EndPlayer");
            Assert.AreEqual(hp-3,f.hp);
            Assert.AreEqual(2,f.blot);
            Assert.AreEqual(0,f.shield);
            StringAssert.Contains("−3",Get<string[]>("floats")[3]);
            StringAssert.Contains("Клякса 2",Get<string[]>("floats")[3]);
            Assert.AreEqual(8,Get<int>("affected"));
            Assert.Greater(Get<float>("impact"),0);
        }

        [Test]
        public void ClickingPinnedFoeRestoresAutoTargetWithoutDroppingDie()
        {
            var j=Crowd();
            Reset(j);
            var b=j.battle;
            int weakest=b.DefaultTarget;
            int other=weakest==0?1:0;
            Click("Foe",weakest);
            Assert.AreEqual(weakest,b.priority);
            Click("Ally");
            Click("Die",0);
            Click("Foe",other);
            Assert.AreEqual(other,b.DefaultTarget);
            Click("Foe",other);
            Assert.AreEqual(-1,b.priority);
            Assert.AreEqual(-1,Get<ChapterSave>("file").Load().battle.priority);
            Assert.AreEqual(weakest,b.DefaultTarget);
            int hp=b.foes[weakest].hp;
            Click("Card");
            Assert.AreEqual(hp-6,b.foes[weakest].hp);
        }

        [Test]
        public void DragClickCancelAndSwitchPreserveExactlyOneCommit()
        {
            var j=Crowd();
            Reset(j);
            Click("Foe",1);Click("Ally",0);
            var b=j.battle;
            string before=JsonUtility.ToJson(j);
            Spot("Die",0,100);Spot("Card",1,300);
            Press(100,true,false);Press(300,false,true); // Six does not fit Tongue.
            Assert.AreEqual(before,JsonUtility.ToJson(j));
            Press(100,true,false);Press(120,false,false,true);Press(300,false,true);
            Assert.AreEqual(before,JsonUtility.ToJson(j));
            Click("Die",0);Click("Shift",1);Click("Shift",1);Click("Overview");Click("Ally",0);
            Assert.AreEqual(1,b.priority);
            Assert.AreEqual(0,Get<int>("die"));
            Click("Card");
            string action=JsonUtility.ToJson(j);
            Assert.AreEqual(3,b.Left);
            Assert.AreEqual(b.foes[1].max-6,b.foes[1].hp);
            Click("Card");
            Click("Shift",-1);
            Assert.AreEqual(action,JsonUtility.ToJson(j));
            Assert.AreEqual(action,JsonUtility.ToJson(Get<ChapterSave>("file").Load()));

            var other=ChapterSave.Decode(before);
            Reset(other);
            Click("Ally");
            Spot("Die",0,100);Spot("Card",0,300);
            Press(100,true,false);Press(300,false,true);Press(300,false,true);
            Assert.AreEqual(action,JsonUtility.ToJson(other));
        }

        [Test]
        public void VeryFastMouseDragKeepsItsStartingCell()
        {
            var j=new Journey(72);
            var scissors=new Piece(Item.Scissors);
            j.box.Add(scissors);
            Reset(j);
            Click("Team");
            Spot("Pocket",scissors.pocket,100,scissors);
            Spot("Slot",3,300);
            Mouse mouse=null;
            var settings=InputSystem.settings;
            var focus=settings.editorInputBehaviorInPlayMode;
            var background=settings.backgroundBehavior;
            try
            {
                // A batch editor has no focused Game view. Route the two events to the game.
                settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                mouse=InputSystem.AddDevice<Mouse>();
                float scale=Mathf.Min(Screen.width/1440f,Screen.height/900f);
                Vector2 At(int x) => new Vector2(Screen.width/2f+(x-720)*scale,Screen.height/2f+360*scale);
                InputSystem.QueueStateEvent(mouse,new MouseState {position=At(100)}.WithButton(MouseButton.Left));
                InputSystem.QueueStateEvent(mouse,new MouseState {position=At(300)});
                InputSystem.Update();
                Call("Update");
                Assert.AreSame(scissors,j.party[0].At(2));
                Assert.AreSame(scissors,j.party[0].At(3));
                Assert.IsEmpty(j.box);
            }
            finally
            {
                if (mouse!=null) InputSystem.RemoveDevice(mouse);
                settings.backgroundBehavior=background;
                settings.editorInputBehaviorInPlayMode=focus;
            }
        }

        [Test]
        public void WorkshopDragAndClickPreserveBackpackAndFightLayout()
        {
            var j=new Journey(72);
            var frog=j.party[0];
            j.party.Add(new Figure(Kind.Crane));
            var fan=j.party[1].At(0);
            Assert.True(j.Store(1,fan));
            var compass=new Piece(Item.Compass){plus=true};
            j.box.Add(compass);
            Reset(j);
            Click("Team");
            Spot("Pocket",fan.pocket,100,fan);
            Spot("Slot",3,300);
            Press(100,true,false);
            Press(300,false,true);
            Assert.AreSame(fan,j.PocketAt(0));
            Assert.IsNull(frog.At(2));
            Press(100,false,false,true);
            Assert.IsNull(Get<Piece>("chosen"));

            Spot("Pocket",compass.pocket,100,compass);
            Spot("Slot",3,300);
            Press(100,true,false);
            Press(300,false,true);
            Assert.AreSame(compass,frog.At(2));
            Assert.AreSame(compass,frog.At(3));
            Spot("Slot",0,100,frog.At(0));
            Press(100);
            Click("Pocket",14);
            Assert.AreEqual(Item.Hop,j.PocketAt(14).id);
            Spot("Pocket",14,100,j.PocketAt(14));
            Press(100);
            Click("Slot",1);
            Click("Back");
            Reset(Get<ChapterSave>("file").Load());
            Click("Enter");
            var saved=Get<ChapterSave>("file").Load();
            Assert.AreEqual(Item.Fan,saved.PocketAt(0).id);
            var active=saved.battle.heroes[0];
            Assert.IsNull(active.At(0));
            Assert.AreEqual(Item.Hop,active.At(1).id);
            Assert.IsTrue(active.At(2).plus);
            Assert.AreSame(active.At(2),active.At(3));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PressUpgradesOnlyTheSelectedCopyAndFreesItsLowerCell(bool inBag)
        {
            var j=new Journey(72){page=Page.Fork,stage=2};
            j.party.Add(new Figure(Kind.Turtle));
            var worn=j.party[1].Learn(Item.Kite);
            var stored=new Piece(Item.Kite){pocket=10};
            j.box.Add(stored);
            Reset(j);
            Click("Fork",1);
            Assert.AreEqual(Page.Upgrade,j.page);
            Click("Hero",1);
            if (inBag) Click("PressView");
            Assert.AreEqual(inBag,Get<bool>("pressBag"));
            var target=inBag?stored:worn;
            Spot("Inspect",inBag?stored.pocket:worn.slot,100,target);
            Press(100);
            Assert.AreSame(target,Get<Piece>("chosen"));
            Assert.IsFalse(worn.plus || stored.plus);
            Click("Improve");

            var saved=Get<ChapterSave>("file").Load();
            Assert.AreEqual(Page.Map,saved.page);
            var equipped=saved.party[1].At(2);
            var packed=saved.PocketAt(10);
            Assert.AreEqual(Item.Kite,equipped.id);
            Assert.AreEqual(Item.Kite,packed.id);
            Assert.AreEqual(!inBag,equipped.plus);
            Assert.AreEqual(inBag,packed.plus);
            Assert.AreSame(inBag?equipped:null,saved.party[1].At(3));
            Assert.AreSame(inBag?null:packed,saved.PocketAt(11));
        }

        [Test]
        public void ScrollingWhileHoldingImproveRequiresANewClick()
        {
            var j=new Journey(72){page=Page.Fork,stage=2};
            var first=new Piece(Item.Kite){pocket=0};
            var second=new Piece(Item.Kite){pocket=Journey.PageSize};
            j.box.Add(first);
            j.box.Add(second);
            Reset(j);
            Click("Fork",1);
            Click("PressView");
            Assert.AreSame(first,Get<Piece>("chosen"));
            Spot("Improve",0,400);
            Press(400,true,false);
            Call("Scroll",1);
            Assert.AreSame(second,Get<Piece>("chosen"));
            Spot("Improve",0,400);
            Press(400,false,true);
            Assert.AreEqual(Page.Upgrade,j.page);
            Assert.IsFalse(first.plus || second.plus);

            Click("Improve");
            var saved=Get<ChapterSave>("file").Load();
            Assert.AreEqual(Page.Map,saved.page);
            Assert.IsFalse(saved.PocketAt(0).plus);
            Assert.IsTrue(saved.PocketAt(Journey.PageSize).plus);
        }

        [Test]
        public void LeavingResumedPressKeepsTheForkAndBothItems()
        {
            var j=new Journey(72){page=Page.Upgrade,stage=2};
            var spare=new Piece(Item.Pencil){pocket=5};
            j.box.Add(spare);
            Reset(j);
            Click("PressView");
            Spot("Inspect",spare.pocket,100,spare);
            Press(100);
            Assert.AreSame(spare,Get<Piece>("chosen"));
            Click("Pack");
            var saved=Get<ChapterSave>("file").Load();
            Assert.AreEqual(Page.Fork,saved.page);
            Assert.IsFalse(saved.party[0].At(0).plus);
            Assert.IsFalse(saved.PocketAt(5).plus);
            Assert.True(saved.Visit(1));
        }

        [Test]
        public void LeavingTheSceneCommitsLastMoveToDisk()
        {
            var j=new Journey(179);
            Reset(j);
            Click("Team");
            Spot("Slot",0,100,j.party[0].At(0));
            Press(100);
            Click("Slot",3);
            game.enabled=false;
            var disk=new ChapterSave(path).Load();
            Assert.AreEqual(Item.Hop,disk.party[0].At(3).id);
        }

        [Test]
        public void PendingFriendAndPairAreFreeUntilConfirmed()
        {
            var j=Crowd();
            var b=j.battle;
            b.heroes[0].Learn(Item.Compass);
            b.dice[2]=6;
            Reset(j);
            Click("Ally",1);Click("Die",0);Click("Card");
            Assert.AreEqual(4,b.Left);
            Click("Ally",2);
            Assert.AreEqual(7,b.heroes[2].shield);
            Assert.AreEqual(3,b.Left);
            b.dice[1]=6;
            Click("Ally");Click("Die",1);Click("Card",2);
            Assert.AreEqual(3,b.Left);
            Click("Cancel");
            Assert.AreEqual(3,b.Left);
            Click("Die",1);Click("Card",2);Click("Die",2);Click("Card",2);
            Assert.AreEqual(1,b.Left);
            Assert.AreEqual(1,b.heroes[0].At(2).spent);
        }

        [Test]
        public void BothPlaybackSpeedsResolveTheSameActionsAndReturnToOverview()
        {
            var traces=new List<string>[2];
            for (int speed=0;speed<2;speed++)
            {
                var j=Crowd();
                Reset(j);Set("fast",speed>0);
                Click("Ally",1);Click("End");
                var b=j.battle;
                int revision=b.revision;
                traces[speed]=new List<string>();
                for(int i=0;i<2000 && b.enemy;i++)
                {
                    Call("TickBattle",1f/60);
                    if (b.revision==revision) continue;
                    revision=b.revision;
                    traces[speed].Add(JsonUtility.ToJson(b));
                }
                Assert.Greater(traces[speed].Count,1);
                Assert.AreEqual(2,b.round);
                Assert.IsFalse(b.enemy);
                Assert.AreEqual(-1,Get<int>("focus"));
            }
            CollectionAssert.AreEqual(traces[0],traces[1]);
        }

        [Test]
        public void EnterSaveReloadDefeatAndRetry()
        {
            var j=new Journey(119);
            Reset(j);
            Click("Enter");
            var restored=Get<ChapterSave>("file").Load();
            Assert.AreEqual(Page.Battle,restored.page);
            Assert.AreEqual(JsonUtility.ToJson(j),JsonUtility.ToJson(restored));
            Reset(restored);
            restored.battle.heroes[0].hp=0;
            Call("TickBattle",1f);
            Assert.AreEqual(Page.Lost,restored.page);
            Click("Retry");Click("Enter");
            Assert.AreEqual(JsonUtility.ToJson(j),JsonUtility.ToJson(restored));
        }

        IEnumerator WaitForTransition()
        {
            Assert.True(Get<bool>("loading"),"The desk command did not start");
            float deadline=Time.realtimeSinceStartup+20;
            while (Get<bool>("loading") && Time.realtimeSinceStartup<deadline) yield return null;
            Assert.False(Get<bool>("loading"),"Workshop scene operation timed out");
        }

        static void DeskClick(FrogWorkshop desk,float xFromRight,float y)
        {
            var area=Screen.safeArea;
            float scale=Mathf.Min(area.width/1050f,area.height/710f);
            var point=new Vector2(area.xMax-xFromRight*scale,area.yMax-y*scale);
            desk.HandlePointerFrame(point,true,true);
            desk.HandlePointerFrame(point,false,false);
        }

        [UnityTest]
        public IEnumerator EscapeClosesNotebookBeforeLeavingChapterWorkshop()
        {
            Click("Desk");
            yield return WaitForTransition();
            var desk=UnityEngine.Object.FindFirstObjectByType<FrogWorkshop>();
            var area=Screen.safeArea;
            float scale=Mathf.Min(area.width/1050f,area.height/710f);
            DeskClick(desk,area.width/scale-100,100);
            Assert.True(desk.NotebookOpen);
            var settings=InputSystem.settings;
            var focus=settings.editorInputBehaviorInPlayMode;
            var background=settings.backgroundBehavior;
            Keyboard keyboard=null;
            try
            {
                settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                keyboard=InputSystem.AddDevice<Keyboard>();
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                Assert.False(Get<bool>("loading"));
                Assert.True(desk && !desk.NotebookOpen);
                DeskClick(desk,120,40);
                yield return WaitForTransition();
                Assert.True(Get<bool>("title"));
            }
            finally
            {
                if(keyboard!=null) InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior=background;
                settings.editorInputBehaviorInPlayMode=focus;
            }
        }

        [UnityTest]
        public IEnumerator FinishedFrogReturnsToMapWithPortrait()
        {
            var j=new Journey(72);
            Set("portraitPath",path+".rgba");
            Reset(j); Click("Desk");
            yield return WaitForTransition();
            var desk=UnityEngine.Object.FindFirstObjectByType<FrogWorkshop>();
            desk.StartFrog();
            for(int i=0;i<FrogWorkshop.StepCount;i++)desk.CommitCurrentStepImmediately();
            yield return new WaitForSecondsRealtime(.65f);
            DeskClick(desk,190,90);
            Assert.False(desk.InkSurfaces.EyesEnabled);
            DeskClick(desk,120,193);
            yield return null;
            Assert.True(desk && desk.CanAdjustView,"The standalone table must not replace the chapter");
            DeskClick(desk,120,140);
            yield return WaitForTransition();
            Assert.AreSame(j,Get<Journey>("run"));
            Assert.AreEqual(Page.Map,j.page);
            Assert.IsFalse(SceneManager.GetSceneByName("FrogWorkshop").isLoaded);
            Assert.AreEqual(384*384*4,new FileInfo(path+".rgba").Length);
            Assert.True(Array.Exists(Get<Texture2D>("madeFrog").GetPixels32(),p=>p.a>100));
        }

        [UnityTest]
        public IEnumerator WorkshopReturnsToSameMap()
        {
            var j=new Journey(72);
            Reset(j); Click("Desk");
            yield return WaitForTransition();
            var desk=UnityEngine.Object.FindFirstObjectByType<FrogWorkshop>();
            Assert.NotNull(desk);
            Assert.IsFalse(game.lens.gameObject.activeSelf);
            desk.StartFrog();
            DeskClick(desk,120,94);
            Assert.IsFalse(Get<bool>("loading"));
            Assert.True(desk.CanAdjustView,"The first click must keep the unfinished figure open");
            DeskClick(desk,120,94);
            yield return WaitForTransition();
            Assert.IsTrue(game.lens.gameObject.activeSelf);
            Assert.IsFalse(SceneManager.GetSceneByName("FrogWorkshop").isLoaded);
            Assert.AreSame(j,Get<Journey>("run"));
            Assert.AreEqual(Page.Map,j.page);
        }
    }
}
