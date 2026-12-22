using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using Origami.Core.Dice;
using Origami.Runtime.Dice;
using Origami.Runtime.FirstPlayable;
using Origami.Runtime.Sunroom;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Origami.PlayTests
{
    public sealed partial class ChapterPlayTests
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

        [UnityTest]
        public IEnumerator SecondBattleLightsTheNewFigurinesAfterReturningToTheMap()
        {
            Reset(Crowd());
            yield return null;
            Reset(new Journey(87));
            yield return null;
            Assert.IsFalse(Get<GameObject>("piazza").activeInHierarchy);
            Reset(Crowd());
            yield return null;
            Click("Ally",2);
            yield return new WaitForSecondsRealtime(.25f);
            var crane=Get<Transform[]>("actors")[2];
            var lit=new MaterialPropertyBlock();
            var wings=0;
            foreach(var part in crane.GetComponentsInChildren<MeshRenderer>())
            {
                if(!part.name.StartsWith("wing_")) continue;
                part.GetPropertyBlock(lit);
                Assert.Greater(lit.GetFloat("_Lift"),.4f,part.name);
                wings++;
            }
            Assert.That(wings,Is.GreaterThanOrEqualTo(2));
        }

        [UnityTest]
        public IEnumerator FocusKeepsAimBelowTheLongestHint()
        {
            for(int count=1;count<=3;count++)
            {
                var j=new Journey(164){stage=count==1?0:count==2?3:4};
                if(count>=2) j.party.Add(new Figure(Kind.Turtle));
                if(count>=3) j.party.Add(new Figure(Kind.Crane));
                j.Enter();
                Reset(j);
                yield return null;
                Click("Foe",0);
                Click("Ally",0);
                yield return new WaitForSecondsRealtime(.26f);
                for(int i=0;i<j.battle.foes.Length;i++)
                {
                    float tip=Get<Rect[]>("units")[i+3].yMin-31;
                    Assert.Greater(tip,177,"Target under expanded hint, team size "+count);
                }
            }
        }

        [UnityTest]
        public IEnumerator MousePlaysSplitAndStrikeOnTheThreeByThreeStage()
        {
            var j=Crowd();
            var b=j.battle;
            b.heroes[0].Learn(Item.Scissors);
            b.dice=new[]{2,5,3,5,0,0};
            b.foes[1].shield=2;
            Reset(j);
            yield return null;
            var actors=Get<Transform[]>("actors");
            Assert.False(game.lens.orthographic);
            Assert.AreEqual(6,Array.FindAll(actors,actor=>actor && actor.GetComponentInChildren<MeshRenderer>()).Length);
            var settings=InputSystem.settings;
            var focus=settings.editorInputBehaviorInPlayMode;
            var background=settings.backgroundBehavior;
            Mouse mouse=null;
            try
            {
                settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                mouse=InputSystem.AddDevice<Mouse>();
                void Choose(string cmd,int n,Rect area)
                {
                    var action=Enum.Parse(Type.GetNestedType("Cmd",BindingFlags.NonPublic),cmd);
                    Call("Add",area,action,n,null);
                    float scale=Mathf.Min(Screen.width/1440f,Screen.height/900f);
                    var p=area.center-new Vector2(720,450);
                    var point=new Vector2(Screen.width/2f+p.x*scale,Screen.height/2f-p.y*scale);
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left));
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=point});
                    InputSystem.Update();
                }
                Rect Body(int i)=>Get<Rect[]>("units")[i];
                Rect Die(int i)=>(Rect)Call("DieRect",i);
                Rect Gear(int slot)=>(Rect)Call("CardRect",slot,b.heroes[0].At(slot).Card.Size);
                Choose("Ally",0,Body(0));
                yield return null;
                Choose("Foe",1,Body(4));
                Choose("InspectFoe",0,Body(3));
                Assert.AreEqual(0,Get<int>("inspecting"));
                Choose("Return",0,new Rect(1221,101,186,42));
                Assert.AreEqual(1,b.priority);
                Assert.AreEqual(0,Get<int>("focus"));
                Call("TickBattle",.5f);
                Choose("Die",1,Die(1));
                Choose("Card",2,Gear(2));
                CollectionAssert.AreEqual(new[]{2,3,3,5,2,0},b.dice);
                Call("TickBattle",.4f);
                Choose("Die",1,Die(1));
                Choose("Card",0,Gear(0));
                Assert.AreEqual(0,b.dice[1]);
                Assert.AreEqual(3,b.dice[2]);
                Assert.AreEqual(b.foes[1].max-1,b.foes[1].hp);
                Assert.AreEqual(0,b.foes[1].shield);
                Assert.AreEqual(1,b.priority);
                Assert.AreEqual(JsonUtility.ToJson(j),JsonUtility.ToJson(Get<ChapterSave>("file").Load()));
            }
            finally
            {
                if(mouse!=null) InputSystem.RemoveDevice(mouse);
                settings.backgroundBehavior=background;
                settings.editorInputBehaviorInPlayMode=focus;
            }
        }

        [TestCase(5,3,2)]
        [TestCase(6,3,3)]
        public void ScissorsKeepUnrelatedDiceStillAndTheNewDieIsPlayable(int input,int larger,int smaller)
        {
            var j=Crowd();
            var b=j.battle;
            b.heroes[0].Learn(Item.Scissors);
            b.dice=new[]{2,input,3,5,0,0};
            Reset(j);
            Call("TickBattle",.5f);
            var positions=Get<Vector2[]>("places");
            Spot("Die",0,100);
            Press(100,true,false);
            Press(255,false,true);
            Assert.AreEqual(new Vector2(255,90),positions[0]);
            var before=(Vector2[])positions.Clone();
            Click("Ally",2);Click("Ally",0);
            Click("Die",1);Click("Card",2);
            CollectionAssert.AreEqual(new[]{2,larger,3,5,smaller,0},b.dice);
            foreach(int i in new[]{0,2,3})
            {
                Assert.AreEqual(before[i],positions[i]);
                Assert.Zero(Get<float[]>("tumble")[i]);
                Assert.Zero(Get<float[]>("birth")[i]);
            }
            Assert.Greater(Get<float[]>("birth")[1],0);
            Assert.Greater(Get<float[]>("birth")[4],0);
            Assert.That(Vector2.Distance(positions[1],positions[4]),Is.InRange(73f,110f));
            Click("Die",1);Click("Card");
            Assert.Zero(b.dice[1]);
            Assert.AreEqual(3,b.dice[2]);
            Assert.AreEqual(smaller,b.dice[4]);
        }

        [Test]
        public void InspectingAnotherEnemyKeepsHeroTargetAndPayment()
        {
            var j=Crowd();
            var b=j.battle;
            b.heroes[0].Learn(Item.Compass);
            b.dice[1]=6;
            Reset(j);
            Click("Ally");Click("Foe",2);Click("Die");
            string before=JsonUtility.ToJson(j);
            Click("InspectFoe",1);
            Assert.AreEqual(1,Get<int>("inspecting"));
            Click("Return");
            Assert.AreEqual(0,Get<int>("die"));
            Click("Card",2);Click("Die",1);Click("InspectFoe");
            Call("Back");
            Assert.AreEqual(-1,Get<int>("inspecting"));
            Assert.AreEqual(0,Get<int>("focus"));
            Assert.AreEqual(0,Get<int>("held"));
            Assert.AreEqual(1,Get<int>("die"));
            Assert.AreEqual(2,Get<int>("heldSlot"));
            Assert.AreEqual(2,b.priority);
            Assert.AreEqual(before,JsonUtility.ToJson(j));
            Click("Card",2);
            Assert.AreEqual(2,b.Left);
            Assert.AreEqual(b.foes[2].max-15,b.foes[2].hp);
        }

        [Test]
        public void DiceCanStackAtAnEdgeAndBeRetrievedWithoutSpending()
        {
            var j=Crowd();
            Reset(j);
            var before=JsonUtility.ToJson(j);
            var positions=Get<Vector2[]>("places");
            for(int i=0;i<3;i++)
            {
                Spot("Die",i,100+i*100);
                Press(100+i*100,true,false);
                Press(-80,false,true);
                Assert.AreEqual(new Vector2(36,90),positions[i]);
            }
            foreach(int i in new[]{2,1,0})
            {
                foreach(int d in Get<int[]>("layers")) if (d<3) Spot("Die",d,36);
                Press(36);
                Assert.AreEqual(i,Get<int>("die"));
            }
            Assert.AreEqual(before,JsonUtility.ToJson(j));
        }

        [Test]
        public void AFullHandRefusesSplittingAndRerollMovesOnlyOneDie()
        {
            var j=Crowd();
            var b=j.battle;
            b.heroes[0].Learn(Item.Scissors);
            b.dice=new[]{6,5,3,2,1,1};
            Reset(j);
            Call("TickBattle",.5f);
            var before=JsonUtility.ToJson(j);
            Click("Ally");Click("Die");Click("Card",2);
            Assert.AreEqual(before,JsonUtility.ToJson(j));
            StringAssert.Contains("Нет места",Get<string>("notice"));
            var positions=(Vector2[])Get<Vector2[]>("places").Clone();
            Click("Die",5);Click("Reroll");
            CollectionAssert.AreEqual(positions,Get<Vector2[]>("places"));
            var times=Get<float[]>("tumble");
            for(int i=0;i<5;i++) Assert.Zero(times[i]);
            Assert.Greater(times[5],0);
        }

        [TestCase(0,6,0)]
        [TestCase(2,4,0)]
        [TestCase(8,0,2)]
        public void ContactUsesActualDamageAndRemainingShield(int shield,int lost,int remaining)
        {
            var j=Crowd();
            var b=j.battle;
            b.foes[1].shield=shield;
            Reset(j);
            Click("Ally");Click("Foe",1);Click("Die");Click("Card");
            var old=Get<Battle>("hitBefore").foes[1];
            Assert.AreEqual(shield,old.shield);
            Assert.AreEqual(lost,old.hp-b.foes[1].hp);
            Assert.AreEqual(remaining,b.foes[1].shield);
            Assert.AreEqual(1<<4,Get<int>("affected"));
            if(shield>0) StringAssert.Contains("Щит −"+(shield-remaining),Get<string>("lastAction"));
            Call("TickBattle",.19f);
            Assert.Less(Get<float>("impact"),.66f);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void QuickEndKeepsImpactVisibleAtEitherSpeed(bool rapid)
        {
            var j=Crowd();
            Reset(j);
            Set("fast",rapid);
            Click("Ally");Click("Foe",1);Click("Die");Click("Card");
            Call("EndPlayer");
            Call("TickBattle",.25f);
            var life=Get<float[]>("resultLife");
            Assert.Greater(life[4],0,"The new turn interrupted the hit");
            Assert.Zero(life[3]);
            Reset(Crowd());
            CollectionAssert.AreEqual(new float[6],life);
        }

        [Test]
        public void RapidHitsKeepBothResultsAndExpireInRealTime()
        {
            Reset(Crowd());
            Click("Ally");Click("Foe",1);Click("Die");Click("Card");
            Click("Foe",2);Click("Die",1);Click("Card");
            Call("TickBattle",.21f);
            var life=Get<float[]>("resultLife");
            Assert.Greater(life[4],0);
            Assert.Greater(life[5],life[4]);
            Call("TickBattle",.38f);
            Assert.Greater(life[5],0);
            Call("TickBattle",.55f);
            CollectionAssert.AreEqual(new float[6],life);
        }

        [Test]
        public void PressOnFlyingDieKeepsTheOriginalIndexWhenItLands()
        {
            var j=Crowd();
            var b=j.battle;
            b.heroes[0].Learn(Item.Scissors);
            b.dice=new[]{2,5,3,5,0,0};
            Reset(j);
            Click("Ally");Click("Die",1);Click("Card",2);
            Call("TickBattle",.06f);
            Assert.Greater(Get<float[]>("birth")[1],0);
            Spot("Die",1,180);
            Press(180,true,false);
            Get<IList>("spots").Clear();
            Spot("Die",1,275);
            Spot("Die",4,180);
            Press(180,false,true);
            Assert.AreEqual(1,Get<int>("die"));
            Click("Card");
            CollectionAssert.AreEqual(new[]{2,0,3,5,2,0},b.dice);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void InterruptedOrOutsideTouchCannotBuy(bool interrupted)
        {
            var j=new Journey(5){page=Page.Market,stage=3,coins=3};
            Reset(j);
            Call("Update");
            Spot("Pick",0,400);
            var settings=InputSystem.settings;
            var oldFocus=settings.editorInputBehaviorInPlayMode;
            var background=settings.backgroundBehavior;
            Touchscreen screen=null;
            try
            {
                settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                screen=InputSystem.AddDevice<Touchscreen>();
                float scale=Mathf.Min(Screen.width/1440f,Screen.height/900f);
                var buy=new Vector2(Screen.width/2f-320*scale,Screen.height/2f+360*scale);
                var start=interrupted?buy:buy-100*scale*Vector2.right;
                InputSystem.QueueStateEvent(screen,new TouchState{touchId=1,position=start,phase=UnityEngine.InputSystem.TouchPhase.Began});
                if(interrupted)
                {
                    InputSystem.Update();
                    Call("Update");
                    Assert.True(screen.primaryTouch.press.isPressed);
                    Assert.AreEqual(buy,screen.primaryTouch.position.ReadValue());
                }
                var end=interrupted?UnityEngine.InputSystem.TouchPhase.Canceled:UnityEngine.InputSystem.TouchPhase.Ended;
                InputSystem.QueueStateEvent(screen,new TouchState{touchId=1,position=buy,phase=end});
                InputSystem.Update();
                Call("Update");
                Assert.AreEqual(3,j.coins);
                Assert.IsEmpty(j.box);
                Assert.AreEqual(Page.Market,j.page);
                InputSystem.QueueStateEvent(screen,new TouchState{touchId=2,position=buy,phase=UnityEngine.InputSystem.TouchPhase.Began});
                InputSystem.Update();
                Call("Update");
                Assert.True(screen.primaryTouch.press.wasPressedThisFrame,"Missing intentional tap");
                Assert.AreEqual(1,Get<IList>("spots").Count,"Market hit area lost");
                Assert.That(Get<Vector2>("pointer").x,Is.EqualTo(400).Within(1));
                InputSystem.QueueStateEvent(screen,new TouchState{touchId=2,position=buy,phase=UnityEngine.InputSystem.TouchPhase.Ended});
                InputSystem.Update();
                Call("Update");
                Assert.True(screen.primaryTouch.press.wasReleasedThisFrame);
                Assert.AreEqual(0,j.coins,"A deliberate purchase must still work");
                Assert.AreEqual(1,j.box.Count);
            }
            finally
            {
                if(screen!=null) InputSystem.RemoveDevice(screen);
                settings.backgroundBehavior=background;
                settings.editorInputBehaviorInPlayMode=oldFocus;
            }
        }

        string Lesson() => (string)Call("LessonText");

        [Test]
        public void StepsFollowRealMovesAndCanBeSkippedAndReopened()
        {
            var j=new Journey(608);
            j.Enter();
            j.battle.dice=new[]{2,6,0,0,0,0};
            Reset(j);
            Call("TickBattle",.5f);
            string start=JsonUtility.ToJson(j.battle);
            StringAssert.Contains("Лягушку",Lesson());
            Click("Ally");
            StringAssert.Contains("кубик",Lesson());
            Click("Card");
            Assert.AreEqual(start,JsonUtility.ToJson(j.battle));
            Click("SkipTips");
            Assert.IsNull(Lesson());
            Reset(Get<ChapterSave>("file").Load());
            Assert.IsNull(Lesson());
            Click("Manual");
            Click("ReplayTips");
            Assert.False(Get<bool>("manual"));
            StringAssert.Contains("Лягушку",Lesson());
            Click("Ally");
            Click("Die");
            StringAssert.Contains("Пружинку",Lesson());
            StringAssert.Contains("сгиб",Lesson());
            Click("Card");
            Assert.IsNull(Lesson());
            Call("TickBattle",1f);
            StringAssert.Contains("+2",Lesson());
            Click("Die",1);
            Click("Card");
            Assert.AreEqual(3,Get<Journey>("run").battle.foes[0].hp);
            Assert.IsNull(Lesson());
        }

        [UnityTest]
        public IEnumerator LakeLessonsGuideTwoHighDiceAndTheNextRound()
        {
            var j=new Journey(4){tabletop=true,space=1};
            Assert.IsTrue(j.Enter());
            j.battle.dice=new[]{6,4,0,0,0,0};
            Reset(j);
            yield return new WaitForSecondsRealtime(1.3f);
            string Lesson()=>(string)Call("LessonText");
            Click("Ally");
            Click("Die");
            Click("Card");
            Call("TickBattle",1f);
            StringAssert.Contains("кубик",Lesson());
            Click("Die",1);
            StringAssert.DoesNotContain("сгиб",Lesson());
            Click("Card");
            Call("TickBattle",1f);
            StringAssert.Contains("Завершить ход",Lesson());
            Click("End");
            for(int i=0;j.battle.enemy && i<20;i++) Call("TickBattle",1f);
            Assert.IsFalse(j.battle.enemy);
            StringAssert.Contains("Лягушку",Lesson());
            Click("SkipTips");
            Assert.IsNull(Lesson());
        }

        [Test]
        public void NoFoldOnHighFacesOrTargetHintWithOneFoe()
        {
            var j=new Journey(608);
            j.Enter();
            j.battle.dice=new[]{5,6,0,0,0,0};
            Reset(j);
            Click("Ally");
            Click("Die");
            StringAssert.Contains("Пружинку",Lesson());
            StringAssert.DoesNotContain("сгиб",Lesson());
            Click("Card");
            Call("TickBattle",1f);
            Assert.IsNull(Lesson());
        }

        [Test]
        public void TargetPracticeAndUsableScissorsRespectTheNextChoice()
        {
            var j=Crowd();
            var b=j.battle;
            b.heroes[0].Learn(Item.Scissors);
            b.dice=new[]{2,5,3,5,0,0};
            Reset(j);
            StringAssert.Contains("прицел",Lesson());
            Click("Foe",2);
            Click("Ally");
            Click("Die",1);
            StringAssert.Contains("Ножницы",Lesson());
            Click("Card",2);
            Call("TickBattle",.26f);
            StringAssert.Contains("новый кубик 3",Lesson());
            Click("Die",1);
            Assert.AreEqual(1,Get<int>("die"));
            Click("Card");
            Call("TickBattle",1f);
            Click("Foe",1);
            Assert.AreEqual(1,b.priority);
            Click("Foe",1);
            Assert.AreEqual(-1,b.priority);
            Assert.IsNull(Lesson());

            var next=Get<ChapterSave>("file").Load();
            next.page=Page.Map;
            next.stage++;
            next.Enter();
            Reset(next);
            Assert.IsNull(Lesson(),"Let the player pick and clear a target independently");
            Click("Foe",1);Click("Foe");Click("Foe");
            Assert.AreEqual(-1,next.battle.priority);
        }

        [Test]
        public void ScissorsTipOnlyAppearsWithAFreeSlotAndLegalDie()
        {
            var j=Crowd();
            var b=j.battle;
            b.heroes[0].Learn(Item.Scissors);
            Reset(j);
            Click("Foe");
            Click("Ally");
            b.dice=new[]{6,5,4,5,4,4};
            Assert.IsNull(Lesson());
            b.dice=new[]{1,1,2,3,0,0};
            Click("Die",2);
            StringAssert.DoesNotContain("Ножницы",Lesson()??"");
        }

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            path=Path.Combine(Application.temporaryCachePath,"trial-"+Guid.NewGuid().ToString("N")+".json");
            Directory.CreateDirectory(path+".journal");
            File.WriteAllText(path+".journal/on-one-map.seen","");
            var profile=Type.GetField("profileDirectory",BindingFlags.Static|BindingFlags.NonPublic);
            profile.SetValue(null,path+".journal");
            try { yield return SceneManager.LoadSceneAsync("PaperChapter"); }
            finally { profile.SetValue(null,null); }
            game=UnityEngine.Object.FindFirstObjectByType<ChapterGame>();
            Assert.NotNull(game);
            if (Get<bool>("loading")) yield return WaitForTransition();
            Assert.False(Get<bool>("introActive"));
            Assert.True(Get<bool>("inviting"));
            Call("Back");
            Set("file",new ChapterSave(path));
            Set("portraitPath",path+".rgba");
            Set("firstJournal",path+".journal");
            Set("quiet",true);
        }
        [TearDown]
        public void RemoveOwnSaves()
        {
            if (game) game.enabled=false;
            if (path==null) return;
            if (Directory.Exists(path+".journal")) Directory.Delete(path+".journal",true);
            foreach (var suffix in new[]{"",".tmp",".bak",".replay",".replay.bak",".rgba",".rgba.tmp",".rgba.bak",".rgba.sheet",".rgba.sheet.tmp",
                ".rgba.turtle",".rgba.turtle.tmp",".rgba.turtle.bak",".rgba.turtle.sheet",".rgba.turtle.sheet.tmp"})
                if (File.Exists(path+suffix)) File.Delete(path+suffix);
        }

        [TestCase(Item.Stamp,3)]
        [TestCase(Item.Scissors,6)]
        public void DuplicateThreesAvoidParkedDiceAndIgnoreTheSourceEdge(Item item,int face)
        {
            var j=Crowd();
            var b=j.battle;
            b.heroes[0].Learn(item);
            b.dice=new[]{2,face,3,5,0,0};
            Reset(j);
            Call("TickBattle",.5f);
            Call("ParkDie",1,new Vector2(1440,900));
            Call("ParkDie",3,new Vector2(1197,630));
            var pos=Get<Vector2[]>("places");
            Assert.AreEqual(new Vector2(1404,864),pos[1]);
            Click("Ally");Click("Die",1);Click("Card",2);
            CollectionAssert.AreEqual(new[]{2,3,3,5,3,0},b.dice);
            foreach(int i in new[]{1,4})
            {
                Assert.Greater(Get<float[]>("birth")[i],0);
                Assert.That(pos[i].x,Is.InRange(36,1404));
                Assert.That(pos[i].y,Is.InRange(36,864));
                for(int n=0;n<5;n++) if(n!=i)
                    Assert.False(((Rect)Call("DieRect",i)).Overlaps((Rect)Call("DieRect",n)));
            }
            Assert.Zero(Get<float[]>("birth")[2]);
            Assert.AreEqual(new Vector2(1197,630),pos[3]);
            Click("Die",4);Click("Card");
            CollectionAssert.AreEqual(new[]{2,3,3,5,0,0},b.dice);
        }

        [TestCase(Item.Pencil)]
        [TestCase(Item.Pinwheel)]
        [TestCase(Item.Spring)]
        public void TransformTouchesOnlyItsOriginalSlot(Item item)
        {
            var j=Crowd();
            var b=j.battle;
            b.heroes[0].Learn(item);
            b.dice[0]=3;
            Reset(j);
            Call("TickBattle",.5f);
            Call("ParkDie",0,new Vector2(127,277));
            var pos=(Vector2[])Get<Vector2[]>("places").Clone();
            var expected=b.Preview(new Move(b.revision,0,2,0,b.DefaultTarget));
            Click("Ally");Click("Die");Click("Card",2);
            Assert.AreEqual(JsonUtility.ToJson(expected),JsonUtility.ToJson(b));
            CollectionAssert.AreEqual(pos,Get<Vector2[]>("places"));
            var timers=Get<float[]>("tumble");
            Assert.Greater(timers[0],0);
            for(int i=1;i<6;i++) Assert.Zero(timers[i]);
        }

        [Test]
        public void FeedbackReportsOnlyEffectiveHealingAndIndividualGroupResults()
        {
            var j=Crowd();
            var b=j.battle;
            b.heroes[1].Learn(Item.Patch);
            b.heroes[0].hp--;
            b.heroes[0].blot=3;
            b.foes[0].shield=1;
            b.foes[1].shield=4;
            b.foes[2].hp=2;
            Reset(j);
            Click("Ally",1);Click("Die",1);Click("Card",1);Click("Ally",0);
            Assert.AreEqual(1,Get<int>("affected"));
            StringAssert.StartsWith("+1",Get<string[]>("floats")[0]);
            Assert.AreEqual(0,b.heroes[0].blot);
            Call("TickBattle",.6f);
            Click("Ally",2);Click("Die",0);Click("Card",0);
            Assert.AreEqual(56,Get<int>("affected"));
            var before=Get<Battle>("hitBefore");
            Assert.AreEqual(3,before.foes[0].hp-b.foes[0].hp);
            Assert.AreEqual(0,before.foes[1].hp-b.foes[1].hp);
            Assert.AreEqual(0,b.foes[1].shield);
            Assert.AreEqual(2,before.foes[2].hp-b.foes[2].hp);
        }

        [TestCase("keyboard")]
        [TestCase("gamepad")]
        [TestCase("touch")]
        public void InputDevicesCanInspectReturnSplitAndChooseTheNewDie(string device)
        {
            var j=Crowd();
            var b=j.battle;
            b.heroes[0].Learn(Item.Scissors);
            b.dice=new[]{2,5,3,5,0,0};
            b.foes[1].shield=2;
            Reset(j);
            Call("TickBattle",.5f);
            var settings=InputSystem.settings;
            var focus=settings.editorInputBehaviorInPlayMode;
            var background=settings.backgroundBehavior;
            Call("Update"); // Populate the camera layout before injecting the first hit area.
            Keyboard keys=null;
            Gamepad pad=null;
            Touchscreen screen=null;
            try
            {
                settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                if(device=="keyboard") keys=InputSystem.AddDevice<Keyboard>();
                if(device=="gamepad") pad=InputSystem.AddDevice<Gamepad>();
                if(device=="touch") screen=InputSystem.AddDevice<Touchscreen>();
                void Step()
                {
                    InputSystem.Update();
                    Call("Update");
                }
                void Push(GamepadButton button)
                {
                    InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(button));
                    Step();
                    InputSystem.QueueStateEvent(pad,new GamepadState());
                    Step();
                }
                void Choose(string cmd,int n,Key key)
                {
                    if(keys!=null)
                    {
                        InputSystem.QueueStateEvent(keys,new KeyboardState(key));
                        Step();
                        InputSystem.QueueStateEvent(keys,new KeyboardState());
                        Step();
                    }
                    else
                    {
                        Spot(cmd,n,400);
                        if(pad!=null)
                        {
                            Push(GamepadButton.DpadRight);
                            Push(GamepadButton.South);
                        }
                        else
                        {
                            var scale=Mathf.Min(Screen.width/1440f,Screen.height/900f);
                            var p=new Vector2(Screen.width/2f-320*scale,Screen.height/2f+360*scale);
                            InputSystem.QueueStateEvent(screen,new TouchState{touchId=1,position=p,phase=UnityEngine.InputSystem.TouchPhase.Began});
                            Step();
                            InputSystem.QueueStateEvent(screen,new TouchState{touchId=1,position=p,phase=UnityEngine.InputSystem.TouchPhase.Ended});
                            Step();
                        }
                    }
                }
                Choose("Ally",0,Key.E);
                Assert.AreEqual(0,Get<int>("focus"),device+" hero");
                Choose("Foe",1,Key.F2);
                Assert.AreEqual(1,b.priority,device+" priority");
                Choose("Die",1,Key.Digit2);
                Choose("InspectFoe",1,Key.I);
                Assert.AreEqual(1,Get<int>("inspecting"));
                Choose("Return",0,Key.I);
                Assert.AreEqual(-1,Get<int>("inspecting"));
                Assert.AreEqual(1,Get<int>("die"));
                Choose("Card",2,Key.S);
                CollectionAssert.AreEqual(new[]{2,3,3,5,2,0},b.dice);
                Choose("Die",1,Key.Digit2);
                Choose("Card",0,Key.A);
                CollectionAssert.AreEqual(new[]{2,0,3,5,2,0},b.dice);
                Assert.AreEqual(1,b.priority);
                Assert.AreEqual(b.foes[1].max-1,b.foes[1].hp);
                Assert.Zero(b.foes[1].shield);
            }
            finally
            {
                if(keys!=null) InputSystem.RemoveDevice(keys);
                if(pad!=null) InputSystem.RemoveDevice(pad);
                if(screen!=null) InputSystem.RemoveDevice(screen);
                settings.backgroundBehavior=background;
                settings.editorInputBehaviorInPlayMode=focus;
            }
        }

        [Test]
        public void FocusLossCancelsThePlayersAimWithoutSpendingTheDie()
        {
            var j=Crowd();
            Reset(j);
            Click("Ally");
            Click("Die",1);
            Assert.AreEqual(1,Get<int>("die"));
            var before=JsonUtility.ToJson(j);
            Call("OnApplicationFocus",false);
            Call("OnApplicationFocus",true);
            Assert.AreEqual(-1,Get<int>("die"));
            Assert.AreEqual(before,JsonUtility.ToJson(j));
        }

        [TestCase(3,0)]
        [TestCase(5,1)]
        public void ShopPersistsOnePurchaseAndBlocksDoubleClick(int balance,int choice)
        {
            var j=new Journey(5){page=Page.Market,stage=3,coins=balance};
            Reset(j);
            var expected=j.Offer(choice);
            Click("Pick",choice);
            Assert.AreEqual(balance-3,j.coins);
            Assert.AreEqual(1,j.box.Count);
            Assert.AreEqual(Page.Map,j.page);
            Assert.AreEqual(expected,j.box[0].id);
            Assert.Greater(Get<float>("checkout"),0);
            Click("Pick",choice);
            Click("Pick",1-choice);
            Assert.AreEqual(balance-3,j.coins);
            Assert.AreEqual(1,j.box.Count);
            var loaded=Get<ChapterSave>("file").Load();
            Assert.AreEqual(JsonUtility.ToJson(j),JsonUtility.ToJson(loaded));
            Reset(loaded);
            Assert.Zero(Get<float>("checkout"));
        }

        [Test]
        public void InsufficientFundsAndLeavingTheMarketKeepTheBackpack()
        {
            var j=new Journey(5){page=Page.Market,stage=3,coins=2};
            Reset(j);
            var before=JsonUtility.ToJson(j);
            Click("Pick",1);
            Assert.AreEqual(before,JsonUtility.ToJson(j));
            Click("Pick",2);
            Assert.AreEqual(Page.Map,j.page);
            Assert.AreEqual(2,j.coins);
            Assert.IsEmpty(j.box);
            Assert.AreEqual(3,j.stage);
            Assert.AreEqual(Page.Map,Get<ChapterSave>("file").Load().page);
        }

        [Test]
        public void LevelsWaitForEachHeroAndKeepTheSavedForkWhenSlotsAreFull()
        {
            var j=new Journey(7){stage=3};
            var frog=j.party[0];
            frog.Learn(Item.Pinwheel);
            frog.Learn(Item.Scissors);
            var turtle=new Figure(Kind.Turtle);
            j.party.Add(turtle);
            Assert.True(j.Enter());
            Reset(j);
            foreach(var e in j.battle.foes) e.hp=0;
            Call("TickBattle",.85f);
            Assert.AreEqual(Page.Fork,j.page);
            Assert.AreEqual(4,j.stage);
            Assert.AreEqual(2,j.coins);
            Assert.AreEqual(2,frog.level);
            Assert.AreEqual(2,turtle.level);
            Assert.AreEqual(-1,frog.kit[^1].slot);
            Assert.AreEqual(1,turtle.kit[^1].slot);
            Assert.AreEqual(2,Get<int>("openingCount"));
            Assert.AreEqual(0,Get<int>("openingIndex"));
            string after=JsonUtility.ToJson(j);
            Click("Level");
            Assert.AreEqual(1,Get<int>("openingIndex"));
            Click("Level");
            Assert.Zero(Get<int>("openingCount"));
            Assert.AreEqual(after,JsonUtility.ToJson(Get<ChapterSave>("file").Load()));
            Assert.AreEqual(after,JsonUtility.ToJson(j));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PendingExperienceOpensThePersonalCardOnRecovery(bool letter)
        {
            var j=new Journey(15){stage=2,page=letter?Page.Event:Page.Fork};
            var frog=j.party[0];
            frog.hp=0;
            frog.active=false;
            frog.pendingXp=2;
            j.party.Add(new Figure(Kind.Turtle));
            Reset(j);
            Click(letter?"Letter":"Fork",0);
            Assert.AreEqual(Page.Map,j.page);
            Assert.AreEqual(1,Get<int>("openingCount"));
            Assert.AreEqual(2,frog.level);
            Assert.Zero(frog.pendingXp);
            Assert.AreEqual(Item.Tongue,frog.At(1).id);
            Call("Back");
            Assert.AreEqual(0,Get<int>("openingCount"));
            Assert.False(Get<bool>("pause"));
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
            Assert.AreEqual(!Screen.fullScreen,Get<bool>("discardSettings"));
            if (!Screen.fullScreen) Click("Discard");
            Assert.False(Get<bool>("settings"));
            Assert.True(Get<bool>("pause"));
            Assert.AreEqual(before,JsonUtility.ToJson(j));
        }

        [Test]
        public void SettingsAskOnlyForOutstandingChangesAndKeepDraftOnReturn()
        {
            bool muted=Get<AudioSource>("music").mute;
            Click("Settings");
            Click("Quiet");
            Click("Music");
            Click("Close");
            Assert.True(Get<bool>("discardSettings"));
            Assert.True(Get<bool>("quiet"));
            Assert.AreEqual(muted,Get<AudioSource>("music").mute);
            Call("Back");
            Assert.False(Get<bool>("discardSettings"));
            Assert.False(Get<bool>("draftQuiet"));
            Assert.AreNotEqual(muted,Get<bool>("draftMusicOff"));
            Click("Quiet");
            Click("Music");
            Call("Back");
            Assert.False(Get<bool>("settings"));

            Click("Settings");
            Click("Music");
            Call("Back");
            Assert.True(Get<bool>("discardSettings"));
            Click("Discard");
            Assert.False(Get<bool>("settings"));
            Click("Settings");
            Assert.AreEqual(muted,Get<bool>("draftMusicOff"));
            Click("ApplyDisplay");
            Assert.False(Get<bool>("settings"));
        }

        [Test]
        public void CaptureSavesMusicIndependentlyOfEffects()
        {
            const string key="Origami.Dice.MusicOff";
            bool existed=PlayerPrefs.HasKey(key);
            int before=PlayerPrefs.GetInt(key);
            var source=Get<AudioSource>("music");
            Assert.NotNull(source.clip);
            Assert.True(source.loop);
            try
            {
                Click("Settings");
                Click("Music");
                Click("ApplyDisplay");
                Assert.False(Get<bool>("settings"));
                Assert.AreEqual(before==0,source.mute);
                Assert.AreEqual(source.mute?1:0,PlayerPrefs.GetInt(key,-1));
                Assert.True(Get<bool>("quiet"));
                Click("Settings");
                Assert.AreEqual(source.mute,Get<bool>("draftMusicOff"));
                Call("Back");
                Assert.False(Get<bool>("settings"));
            }
            finally
            {
                if (existed) PlayerPrefs.SetInt(key,before);
                else PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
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
            StringAssert.Contains("Клякса −1",Get<string[]>("floats")[3]);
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

        [TestCase(Page.Won)]
        [TestCase(Page.Lost)]
        public void NewGameConfirmsBeforeReplacingACrownOrRetry(Page page)
        {
            var j=new Journey(7){tabletop=true};
            if(page==Page.Won)
            {
                j.stage=Journey.Last;
                j.space=j.Gate;
                j.page=Page.Crown;
                for(int fold=0;fold<3;fold++) Assert.True(j.FoldCrown());
            }
            else
            {
                j.space=j.Gate;
                Assert.True(j.Enter());
                j.battle.heroes[0].hp=0;
                Assert.True(j.Finish());
            }
            var file=Get<ChapterSave>("file");
            file.Queue(j);
            var saved=file.Load();
            Assert.AreEqual(page,saved.page);
            Set("run",saved);
            Click("New");
            Assert.True(Get<bool>("confirm"));
            Assert.False(Get<bool>("inviting"));
            Click("Close");
            Click("Load");
            Assert.False(Get<bool>("title"));
            Assert.AreSame(saved,Get<Journey>("run"));
            Assert.AreEqual(page,file.Load().page);
            if(page==Page.Won) Assert.True(saved.HasPlan(Kind.Lion));
            else Assert.True(saved.battle.Lost);
        }

        [Test]
        public void UnreadableCampaignNeverLooksLikeAFirstLaunch()
        {
            File.Delete(Get<string>("introMarker"));
            File.WriteAllText(path,"{");
            Set("run",Get<ChapterSave>("file").Load());
            Call("ShowOpening");
            Assert.False(Get<bool>("introActive"));
            Assert.False(Get<bool>("inviting"));
            StringAssert.Contains("Файл оставлен",Get<string>("notice"));
            Click("New");
            Assert.True(Get<bool>("confirm"));
            Assert.AreEqual("{",File.ReadAllText(path));
        }

        [UnityTest]
        public IEnumerator FirstVisitEscapeHandsOverToTheRealTableOnce()
        {
            var marker=Get<string>("introMarker");
            File.Delete(marker);
            Call("ShowOpening");
            Assert.True(Get<bool>("introActive"));
            Assert.False(Get<bool>("inviting"));
            var settings=InputSystem.settings;
            var oldFocus=settings.editorInputBehaviorInPlayMode;
            var oldBackground=settings.backgroundBehavior;
            Keyboard keys=null;
            try
            {
                settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                keys=InputSystem.AddDevice<Keyboard>();
                InputSystem.QueueStateEvent(keys,new KeyboardState(Key.Escape));
                yield return null;
                InputSystem.QueueStateEvent(keys,new KeyboardState());
                yield return null;
                Assert.False(Get<bool>("introActive"));
                Assert.True(Get<bool>("inviting"));
                Assert.False(Get<bool>("loading"));
                Assert.True(File.Exists(marker));
                Assert.That(Vector3.Distance(game.lens.transform.position,new Vector3(.009f,.994f,-.396f)),Is.LessThan(.001f));
                var paper=Get<GameObject>("introDesk");
                Assert.IsTrue(paper && paper.activeInHierarchy);
                var art=paper.GetComponentsInChildren<MeshRenderer>();
                Assert.AreEqual(2,art.Length);
                var sheet=art[0].bounds.size.x>art[1].bounds.size.x?art[0]:art[1];
                var scrap=sheet==art[0]?art[1]:art[0];
                Assert.That(Vector3.Distance(sheet.bounds.center,new Vector3(-.196f,.747f,-.066f)),Is.LessThan(.006f));
                Assert.That(scrap.bounds.center.z,Is.InRange(-.24f,-.19f));
                Call("Back");
                Call("ShowOpening");
                Assert.False(Get<bool>("introActive"));
                Assert.True(Get<bool>("inviting"));
            }
            finally
            {
                if (keys!=null) InputSystem.RemoveDevice(keys);
                settings.editorInputBehaviorInPlayMode=oldFocus;
                settings.backgroundBehavior=oldBackground;
            }
        }

        [Test]
        public void BrokenPlaybackLeavesFirstVisitRetryable()
        {
            var marker=Get<string>("introMarker");
            File.Delete(marker);
            Call("ShowOpening");
            Call("EndIntro",false);
            Assert.False(File.Exists(marker));
            Assert.True(Get<bool>("inviting"));
            Call("Back");
            Call("ShowOpening");
            Assert.True(Get<bool>("introActive"));
        }

        [Test]
        public void ConfirmAndSkipPreservesCampaignAndConsumesThePress()
        {
            var marker=Get<string>("introMarker");
            Assert.AreEqual(Path.Combine(path+".journal","on-one-map.seen"),marker);
            File.Delete(marker);
            var saved=new Journey(43){coins=7};
            var file=Get<ChapterSave>("file");
            file.Queue(saved);
            file.Flush();
            Set("run",saved);
            Click("New");
            Assert.True(Get<bool>("confirm"));
            Assert.False(Get<bool>("introActive"));
            Click("Close");
            Assert.AreSame(saved,Get<Journey>("run"));
            Click("New");
            Click("Yes");
            Assert.True(Get<bool>("introActive"));
            Assert.False(Get<AudioSource>("music").isPlaying);
            Assert.False(File.Exists(marker));
            Spot("Desk",0,400);
            Press(400,true,false);
            Call("Back");
            Press(400,false,true);
            Assert.False(Get<bool>("introActive"));
            Assert.True(Get<bool>("inviting"));
            Assert.False(Get<bool>("loading"));
            Assert.True(File.Exists(marker));
            Assert.AreEqual(7,file.Load().coins);
            Call("Back");
            Click("Load");
            Assert.AreSame(saved,Get<Journey>("run"));
            Assert.False(Get<bool>("title"));
        }

        [UnityTest]
        public IEnumerator TitleKeepsThePreviousChapterSeparateFromTheNewCampaign()
        {
            string previous=path+".previous";
            try
            {
                var old=new Journey(6){coins=9};
                var archive=new ChapterSave(previous);
                archive.Queue(old);
                Set("previousFile",archive);
                Set("previousPortraitPath",previous+".rgba");
                Set("previousRun",old);
                Set("run",null);
                Assert.IsTrue(Get<bool>("title") && Get<bool>("roomVisible"));
                Click("Load");
                Assert.AreSame(old,Get<Journey>("run"));
                Assert.IsNull(Get<Texture2D>("madeFrog"));
                Click("Enter");
                Assert.AreEqual(Page.Battle,old.page);
                Click("Title");
                Assert.IsNull(Get<Journey>("run"));
                Assert.AreEqual(Page.Battle,new ChapterSave(previous).Load().page);
                Click("New");
                Assert.True(Get<bool>("confirm"));
                Click("Yes");
                Assert.True(Get<bool>("introActive"));
                Call("Back");
                Assert.False(Get<bool>("introActive"));
                Assert.IsTrue(Get<bool>("inviting"));
                Assert.IsNull(Get<Journey>("run"));
                Call("Pointer",new Vector2(681,557),true,true,false);
                yield return WaitForTransition();
                var desk=Get<FrogWorkshop>("workshop");
                Assert.True(desk.Ready);
                Assert.Zero(desk.StepIndex);
                var area=Screen.safeArea;
                float scale=Mathf.Min(area.width/1050f,area.height/710f);
                float w=area.width/scale,h=area.height/scale;
                Assert.AreEqual(FrogWorkshop.Lesson.Fold,desk.Cue);
                yield return new WaitForSecondsRealtime(.8f);
                Vector2 ScreenPoint(Vector2 p)=>new Vector2(p.x,Screen.height-p.y);
                for(int i=0;i<WorkshopTemplates.Helper.Folds.Count;i++)
                {
                    float deadline=Time.realtimeSinceStartup+3;
                    while((desk.IsViewMoving || !desk.CanAdjustView) && Time.realtimeSinceStartup<deadline) yield return null;
                    Assert.True(desk.TryGetFoldGuide(Screen.width,Screen.height,out var guide),$"Подсказка {i+1}");
                    desk.HandlePointerFrame(ScreenPoint(guide.Start),true,true);
                    Assert.True(desk.IsDragging,$"Захват {i+1}");
                    desk.HandlePointerFrame(ScreenPoint(guide.Target),false,true);
                    desk.HandlePointerFrame(ScreenPoint(guide.Target),false,false);
                    while(desk.StepIndex==i && Time.realtimeSinceStartup<deadline) yield return null;
                    Assert.AreEqual(i+1,desk.StepIndex);
                }
                yield return new WaitForSecondsRealtime(.8f);
                Assert.IsTrue(desk.Finished);
                Tap(desk,112,95);
                desk.SendMessage("UpdateNotes");
                StringAssert.Contains("Наклейки",desk.ContextNote);
                Tap(desk,239,227);
                desk.HandlePointerFrame(new Vector2(area.xMin+100*scale,area.yMax-286*scale),true,true);
                Assert.True(desk.StickerDragging);
                desk.SendMessage("UpdateNotes");
                StringAssert.Contains("фигурк",desk.ContextNote);
                desk.CancelGesture();
                Assert.AreEqual(2,desk.InkSurfaces.LensCount);
                DeskClick(desk,192,92);
                Assert.AreEqual(1,desk.InkSurfaces.LensCount);
                DeskClick(desk,192,92);
                Assert.Zero(desk.InkSurfaces.LensCount);
                DeskClick(desk,75,92);
                Assert.AreEqual(2,desk.InkSurfaces.LensCount);
                DeskClick(desk,192,92);
                Assert.AreEqual(1,desk.InkSurfaces.LensCount);
                DeskClick(desk,w/2,h-48);
                Assert.IsTrue(desk.Naming);
                desk.DraftName="<>";
                DeskClick(desk,w/2+118,h/2+94);
                Assert.IsTrue(desk.Naming);
                Assert.IsFalse(File.Exists(path));
                desk.DraftName="Винтик";
                DeskClick(desk,w/2+118,h/2+94);
                yield return WaitForTransition();
                var table=Get<Journey>("run");
                Assert.AreEqual(1,Directory.GetFiles(path+".journal","*.squad.fold").Length);
                Assert.AreEqual("Винтик",table.party[0].Name);
                Assert.AreEqual(Kind.Helper,table.party[0].kind);
                Assert.AreEqual(Item.Wrench,table.party[0].At(0).id);
                Assert.IsFalse(table.HasPlan(Kind.Frog));
                Assert.IsTrue(table.party[0].active);
                Assert.IsTrue(Get<Texture2D>("madeHelper"));
                Assert.IsTrue(table.tabletop);
                Click("Title");
                yield return null;
                Click("Load");
                Assert.AreSame(table,Get<Journey>("run"));
                Assert.AreSame(old,Get<Journey>("previousRun"));
                Click("Title");
                Assert.AreSame(table,Get<Journey>("run"));
                Assert.IsTrue(Get<Texture2D>("madeHelper"));
                Assert.AreEqual(Page.Battle,new ChapterSave(previous).Load().page);
                var first=new ChapterSave(path).Load();
                Assert.IsTrue(first.tabletop);
                Assert.AreEqual(Page.Map,first.page);
                Assert.Zero(first.coins);
                Assert.AreEqual("Винтик",first.party[0].Name);
                Assert.AreEqual(Kind.Helper,first.works[0].kind);
                Click("New");
                Click("Yes");
                Call("Back");
                Click("Desk");
                yield return WaitForTransition();
                yield return new WaitForSecondsRealtime(.8f);
                DeskClick(Get<FrogWorkshop>("workshop"),121,95);
                Assert.False(Get<bool>("loading"));
                DeskClick(Get<FrogWorkshop>("workshop"),121,95);
                yield return WaitForTransition();
                Assert.IsTrue(Get<bool>("inviting"));
                Click("Title");
                Click("Load");
                Assert.AreSame(table,Get<Journey>("run"));
                Assert.AreEqual("Винтик",Get<ChapterSave>("file").Load().party[0].Name);
            }
            finally
            {
                foreach (var suffix in new[]{"",".tmp",".bak"})
                    if (File.Exists(previous+suffix)) File.Delete(previous+suffix);
            }
        }

        [UnityTest]
        public IEnumerator TitleUsesTheWideSeatAndGameplayUsesTheCloseSeatWithHands()
        {
            var hands = UnityEngine.Object.FindFirstObjectByType<HandsAtTable>(FindObjectsInactive.Include);
            Assert.NotNull(hands);
            var lens=game.lens;
            var titleEye=lens.transform.position;
            var restingPawn=hands.pawn.position;
            var restingKnight=hands.knight.position;
            Assert.IsFalse(hands.gameObject.activeInHierarchy);
            Assert.Less(lens.WorldToViewportPoint(new Vector3(-1.60f,.74f,.51f)).x,0);
            Assert.Greater(lens.WorldToViewportPoint(new Vector3(1.60f,.74f,.51f)).x,1);
            var campaign = new Journey(412){tabletop=true};
            Assert.IsTrue(campaign.party[0].TryName("Квакша"));
            Set("run",campaign);
            Click("Load");
            yield return new WaitForSecondsRealtime(.9f);
            Assert.Less(lens.transform.position.y,titleEye.y-.08f);
            Assert.Greater(lens.transform.position.z,titleEye.z+.07f);
            Assert.IsTrue(hands.isActiveAndEnabled);
            var tray=Get<TrayRoll>("tray");
            foreach(var p in tray.spaces)
            {
                var cell=lens.WorldToViewportPoint(p.position);
                Assert.That(cell.x,Is.InRange(.01f,.99f),p.name);
                Assert.That(cell.y,Is.InRange(.16f,.89f),p.name);
            }
            Assert.That(lens.WorldToViewportPoint(tray.die.position).x,Is.InRange(.6f,.99f));
            // Animated bounds include the sleeves behind the eye. Test the actual visible skin.
            var pose=new Mesh();
            try
            {
                foreach (var hand in hands.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    hand.BakeMesh(pose);
                    int visible=0;
                    foreach(var vertex in pose.vertices)
                    {
                        var p=lens.WorldToViewportPoint(hand.transform.TransformPoint(vertex));
                        if(p.z>lens.nearClipPlane && p.x>0 && p.x<1 && p.y>.16f && p.y<.6f) visible++;
                    }
                    Assert.Greater(visible,30,hand.name);
                }
            }
            finally { UnityEngine.Object.Destroy(pose); }
            hands.Sample(2f);
            Assert.Greater(hands.pawn.position.y,restingPawn.y+.001f);
            Click("Title");
            yield return null;
            Assert.AreEqual(titleEye,lens.transform.position);
            Assert.IsFalse(hands.gameObject.activeInHierarchy);
            Assert.Less(Vector3.Distance(restingPawn,hands.pawn.position),.0001f);
            Assert.Less(Vector3.Distance(restingKnight,hands.knight.position),.0001f);

            // Returning before the wrists have reached the table must not drag either piece.
            Click("Load");
            yield return null;
            yield return null;
            Assert.IsTrue(hands.isActiveAndEnabled);
            Click("Title");
            yield return null;
            Assert.Less(Vector3.Distance(restingPawn,hands.pawn.position),.0001f);
            Assert.Less(Vector3.Distance(restingKnight,hands.knight.position),.0001f);
        }

        [UnityTest]
        public IEnumerator LakeShopLoadsAloneAndReturnsToTheSameSpaceAfterBuying()
        {
            var j=new Journey(7){tabletop=true,stage=2,space=8,page=Page.Market,coins=3};
            Reset(j);
            yield return null;
            var tray=Get<TrayRoll>("tray");
            Assert.IsFalse(tray.gameObject.activeInHierarchy);
            Assert.AreEqual("PaperChapter",SceneManager.GetActiveScene().name);
            Click("Pick");
            Assert.AreEqual(0,j.coins);
            Assert.AreEqual(1,j.box.Count);
            var end=Time.realtimeSinceStartup+6;
            while(Get<float>("checkout")>0 && Time.realtimeSinceStartup<end) yield return null;
            Assert.IsTrue(tray.isActiveAndEnabled);
            Assert.AreEqual(8,tray.Space);
            Assert.AreEqual("AstraFirstPerson",SceneManager.GetActiveScene().name);
            Assert.AreEqual(Page.Map,Get<ChapterSave>("file").Load().page);
            Assert.AreEqual(1,Camera.allCamerasCount);
        }

        [UnityTest]
        public IEnumerator LakeFirstRollRestoresOneAndOpensTheArenaOnTheBoard()
        {
            var j=new Journey(9001){tabletop=true};
            Assert.True(j.party[0].TryName("Квакша"));
            Reset(j);
            yield return null;
            var tray=UnityEngine.Object.FindFirstObjectByType<TrayRoll>();
            Assert.IsTrue(tray && tray.Guided);
            Click("Throw");
            Assert.IsTrue(tray.Busy);
            Click("Throw");
            float deadline=Time.realtimeSinceStartup+30;
            while (j.travel==0 && Time.realtimeSinceStartup<deadline) yield return null;
            Assert.AreEqual(1,j.travel);
            Assert.AreEqual(1,TrayRoll.UpwardFace(tray.die.rotation));
            Assert.AreEqual(0,tray.Space);
            var held=Get<ChapterSave>("file").Load();
            Assert.AreEqual(j.travel,held.travel);
            Assert.IsTrue(tray.ShowFace(7-j.travel));
            Reset(held);
            yield return null;
            Assert.AreEqual(held.travel,TrayRoll.UpwardFace(tray.die.rotation));
            Click("Land",1);
            while (held.space!=1 && Time.realtimeSinceStartup<deadline) yield return null;
            Assert.AreEqual(1,tray.Space);
            Assert.Zero(held.coins);
            Click("Land",1);
            Assert.IsFalse(tray.Busy);
            Assert.IsFalse(held.RollTravel(6));
            Assert.AreEqual(0,held.travel);
            Click("Enter");
            yield return new WaitForSecondsRealtime(1.6f);
            Assert.AreEqual(Page.Battle,held.page);
            var stage=Get<GameObject>("piazza").transform;
            Assert.IsTrue(stage.gameObject.activeInHierarchy);
            var centre=tray.spaces[0].parent.position;
            Assert.Less(Vector3.Distance(centre,stage.position),.06f);
            Assert.That(stage.lossyScale.x,Is.InRange(.01f,.06f));
            Assert.AreEqual(1,Camera.allCamerasCount);
            Assert.IsTrue(SceneManager.GetSceneByName("AstraFirstPerson").isLoaded);
            Assert.AreEqual(Page.Battle,Get<ChapterSave>("file").Load().page);
            StringAssert.Contains("Квакша",(string)Call("LessonText"));
            held.battle.foes[0].hp=0;
            Call("TickBattle",1f);
            yield return null;
            Assert.AreEqual(Page.Victory,held.page);
            Assert.AreEqual(2,held.party[0].level);
            Assert.IsTrue(held.HasTurtlePlan);
            Assert.AreEqual(1,held.party.Count,"За победу выдаётся только чертёж.");
            Assert.AreEqual(1,Get<ChapterSave>("file").Load().party.Count);
            Click("Level");
            yield return null;
            Assert.IsTrue(stage.gameObject.activeInHierarchy);
            Click("Plan");
            Assert.IsTrue(Get<bool>("planOpen"));
            Call("Back");
            Assert.IsFalse(Get<bool>("planOpen"));
            Assert.AreEqual(Page.Victory,Get<ChapterSave>("file").Load().page);
            Click("ReturnBoard");
            yield return new WaitForSecondsRealtime(.9f);
            Assert.AreEqual(Page.Map,held.page);
            Assert.AreEqual(1,tray.Space);
            Assert.IsFalse(stage.gameObject.activeInHierarchy);
            Assert.IsTrue(held.HasTurtlePlan);
        }

        [UnityTest]
        public IEnumerator DeferredPlanSurvivesRestartAndSecondRowStartsTurtle()
        {
            var j=new Journey(9001){tabletop=true};
            Assert.True(j.RollTravel(1) && j.Land(1) && j.Enter());
            j.battle.foes[0].hp=0;
            Assert.True(j.Finish());
            Reset(j);
            yield return null;
            Click("ReturnBoard");
            yield return new WaitForSecondsRealtime(.9f);
            var file=Get<ChapterSave>("file");
            file.Flush();
            File.Copy(path,path+".replay");
            var copy=new ChapterSave(path+".replay");
            var held=copy.Load();
            Assert.AreEqual(Page.Map,held.page);
            Assert.IsTrue(held.HasTurtlePlan && !held.HasTurtle);
            Assert.AreEqual(2,held.coins);
            Set("file",copy);
            Reset(held);
            yield return null;
            Click("Desk");
            yield return WaitForTransition();
            var desk=Get<FrogWorkshop>("workshop");
            var area=Screen.safeArea;
            float w=area.width/Mathf.Min(area.width/1050f,area.height/710f);
            DeskClick(desk,w-112,41);
            DeskClick(desk,w-116,309);
            Assert.True(desk.Ready,"Схема есть в партии, но вторая строка общей мастерской недоступна");
            for(int i=0;i<WorkshopTemplates.Turtle.Folds.Count;i++) desk.CommitCurrentStepImmediately();
            Assert.True(desk.Finished,"Запустилась другая сборка");
            Assert.AreEqual(1,held.party.Count);
            Assert.AreEqual(2,copy.Load().coins);
        }

        [UnityTest]
        public IEnumerator UnfinishedTurtleLeavesThePlanAndTheRolledDieOnTheTable()
        {
            var j=new Journey(44){tabletop=true};
            Reset(j);
            Click("Turtle");
            Assert.IsFalse(Get<bool>("loading"));
            j.stage=1;
            j.space=1;
            Assert.IsTrue(j.RollTravel(4));
            Reset(j);
            Click("Plan");
            Click("Turtle");
            yield return WaitForTransition();
            var desk=Get<FrogWorkshop>("workshop");
            Assert.IsTrue(desk.Ready);
            Assert.Zero(desk.StepIndex);
            desk.CommitCurrentStepImmediately();
            yield return new WaitForSecondsRealtime(.8f);
            Assert.AreEqual(1,desk.StepIndex);
            DeskClick(desk,120,94);
            DeskClick(desk,120,94);
            yield return WaitForTransition();
            Assert.IsTrue(j.CanAssembleTurtle);
            Assert.AreEqual(1,j.party.Count);
            Assert.IsFalse(File.Exists(path+".rgba.turtle"));
            var tray=Get<TrayRoll>("tray");
            Assert.AreEqual(1,tray.Space);
            Assert.AreEqual(4,TrayRoll.UpwardFace(tray.die.rotation));
            Assert.IsTrue(Get<bool>("planOpen"));
            Call("Back");
            Assert.AreEqual(5,j.Reach);
        }

        [UnityTest]
        public IEnumerator TurtleJoinsOnlyAfterNamingAndSurvivesReloadIntoTheNextFight()
        {
            var j=new Journey(44){tabletop=true,stage=1,space=1,page=Page.Victory,coins=2};
            j.party[0].TryName("Квакша");
            j.party[0].Gain(2);
            var prior=new byte[]{4,5,6};
            File.WriteAllBytes(path+".rgba.sheet",prior);
            Reset(j);
            // The victory scene still owns the frog's paper if the chapter save fails.
            var frogPaper=Get<Material[]>("frogPaper");
            var front=new Material(Get<Shader>("paperShader"));
            frogPaper[0]=front;
            Call("Save");
            var file=Get<ChapterSave>("file");
            file.Flush();
            Click("Turtle");
            yield return WaitForTransition();
            var desk=Get<FrogWorkshop>("workshop");
            int count=WorkshopTemplates.Turtle.Folds.Count;
            for(int i=0;i<count;i++)
            {
                Assert.AreEqual(i,desk.StepIndex);
                Assert.IsFalse(desk.Finished);
                desk.CommitCurrentStepImmediately();
            }
            yield return new WaitForSecondsRealtime(.8f);
            Assert.IsTrue(desk.Finished);
            Assert.IsFalse(j.HasTurtle);
            var area=Screen.safeArea;
            float scale=Mathf.Min(area.width/1050f,area.height/710f);
            float w=area.width/scale,h=area.height/scale;
            DeskClick(desk,w/2,h-48);
            Assert.IsTrue(desk.Naming);
            desk.DraftName="Капля";
            Directory.CreateDirectory(path+".tmp");
            try
            {
                DeskClick(desk,w/2+118,h/2+94);
                yield return WaitForTransition();
                Assert.IsTrue(desk && desk.Finished);
                Assert.IsFalse(j.HasTurtle);
                Assert.AreSame(front,frogPaper[0]);
                Assert.IsNull(desk.FirstHeroName);
                Assert.IsEmpty(Directory.GetFiles(path+".journal","*.squad.fold"));
                Assert.AreEqual(Page.Victory,file.Load().page);
            }
            finally { Directory.Delete(path+".tmp"); }
            DeskClick(desk,w/2,h-48);
            yield return WaitForTransition();
            Assert.IsFalse(SceneManager.GetSceneByName("FrogWorkshop").isLoaded);
            Assert.AreEqual(1,Directory.GetFiles(path+".journal","*.squad.fold").Length);
            CollectionAssert.AreEqual(prior,File.ReadAllBytes(path+".rgba.sheet"));
            Assert.IsTrue(Get<Texture2D>("madeTurtle"));
            var saved=file.Load();
            Assert.AreEqual(Page.Map,saved.page);
            Assert.AreEqual(1,saved.space);
            Assert.AreEqual(2,saved.coins);
            Assert.AreEqual("Квакша",saved.party[0].Name);
            Assert.AreEqual(2,saved.party[0].level);
            Assert.AreEqual(2,saved.Active);
            Assert.AreEqual(Kind.Turtle,saved.party[1].kind);
            Assert.AreEqual("Капля",saved.party[1].Name);
            Reset(saved);
            Click("Turtle");
            Assert.IsFalse(Get<bool>("loading"));
            Assert.IsTrue(saved.RollTravel(6) && saved.Land(7));
            Call("ReadPortrait");
            Click("Enter");
            yield return new WaitForSecondsRealtime(1.6f);
            Assert.AreEqual("Капля",file.Load().battle.heroes[1].Name);
            var folded=Get<Transform[]>("actors")[1].Find("Лист из мастерской");
            Assert.IsTrue(folded && folded.childCount>8);
            Assert.AreEqual(1,Camera.allCamerasCount);
        }

        [UnityTest]
        public IEnumerator LakePressExitReturnsToThisTileAndWorkshopRestoresTheThrow()
        {
            var j=new Journey(1){tabletop=true,stage=1,space=4,page=Page.Upgrade};
            Reset(j);
            yield return null;
            Click("Pack");
            Assert.AreEqual(Page.Map,j.page);
            Assert.IsTrue(j.RollTravel(4));
            Reset(j);
            yield return null;
            Click("Desk");
            yield return WaitForTransition();
            var desk=Get<FrogWorkshop>("workshop");
            desk.StartFrog();
            DeskClick(desk,120,94);
            DeskClick(desk,120,94);
            yield return WaitForTransition();
            yield return null;
            var tray=UnityEngine.Object.FindFirstObjectByType<TrayRoll>();
            Assert.AreEqual(4,tray.Space);
            Assert.AreEqual(j.travel,TrayRoll.UpwardFace(tray.die.rotation));
            Assert.AreEqual(1,Camera.allCamerasCount);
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
            Set("run",null);
            Set("previousRun",null);
            Click("New");
            Assert.True(Get<bool>("inviting"));
            Click("Desk");
            yield return WaitForTransition();
            var desk=UnityEngine.Object.FindFirstObjectByType<FrogWorkshop>();
            var area=Screen.safeArea;
            float scale=Mathf.Min(area.width/1050f,area.height/710f);
            yield return new WaitForSecondsRealtime(.8f);
            DeskClick(desk,area.width/scale-100,159);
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
                DeskClick(desk,120,95);
                Assert.False(Get<bool>("loading"));
                DeskClick(desk,120,95);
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
        public IEnumerator FailedPortraitWriteKeepsTheWorkshopAndPreviousArtwork()
        {
            var j=new Journey(72);
            string portrait=path+".rgba", sheet=portrait+".sheet";
            Set("portraitPath",portrait);
            var prior=new byte[]{4,5,6};
            File.WriteAllBytes(portrait,prior);
            File.WriteAllBytes(sheet,prior);
            var previous=Get<Texture2D>("madeFrog");
            Reset(j); Click("Desk");
            yield return WaitForTransition();
            var desk=UnityEngine.Object.FindFirstObjectByType<FrogWorkshop>();
            desk.StartFrog();
            for(int i=0;i<FrogWorkshop.StepCount;i++) desk.CommitCurrentStepImmediately();
            yield return new WaitForSecondsRealtime(.65f);
            var painted=desk.InkSurfaces.Texture(true).GetRawTextureData();

            foreach(var blocked in new[]{sheet+".tmp",sheet})
            {
                if(blocked==sheet) File.Delete(sheet);
                Directory.CreateDirectory(blocked);
                try
                {
                    DeskClick(desk,120,140);
                    yield return WaitForTransition();
                    Assert.True(desk && desk.Finished,"Keep the finished sheet on the table after an I/O failure");
                    Assert.AreSame(j,Get<Journey>("run"));
                    Assert.AreSame(previous,Get<Texture2D>("madeFrog"));
                    CollectionAssert.AreEqual(prior,File.ReadAllBytes(portrait));
                    if(blocked!=sheet) CollectionAssert.AreEqual(prior,File.ReadAllBytes(sheet));
                    Assert.True(System.Linq.Enumerable.SequenceEqual(painted,desk.InkSurfaces.Texture(true).GetRawTextureData()));
                }
                finally { Directory.Delete(blocked); }
            }

            File.WriteAllBytes(sheet,prior);
            DeskClick(desk,120,140);
            yield return WaitForTransition();
            Assert.IsFalse(SceneManager.GetSceneByName("FrogWorkshop").isLoaded);
            Assert.AreEqual(painted.Length,new FileInfo(portrait).Length);
            Assert.AreEqual(2*painted.Length,new FileInfo(sheet).Length);
            Assert.False(File.Exists(portrait+".tmp") || File.Exists(sheet+".tmp"));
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
            var front=new Color32(226,31,34,255);
            var back=new Color32(30,85,220,255);
            foreach(bool face in new[]{true,false})
                desk.InkSurfaces.Stroke(face,new Vector2(.42f,.5f),new Vector2(.58f,.5f),
                    PaperInk.Tool.Marker,face?front:back,2);
            desk.InkSurfaces.Apply();
            var frontBytes=desk.InkSurfaces.Texture(true).GetPixels32();
            var backBytes=desk.InkSurfaces.Texture(false).GetPixels32();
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
            Assert.AreEqual(4*(frontBytes.Length+backBytes.Length),new FileInfo(path+".rgba.sheet").Length);
            Click("Enter");
            yield return null;
            var materials=Get<Material[]>("frogPaper");
            foreach(int i in new[]{0,1})
            {
                var texture=(Texture2D)materials[i].mainTexture;
                var raw=i==0?frontBytes:backBytes;
                var painted=texture.GetPixels32(0);
                Assert.True(System.Linq.Enumerable.SequenceEqual(raw,painted));
            }
            var actor=Get<Transform[]>("actors")[0];
            var paper=actor.Find("Лист из мастерской");
            Assert.IsTrue(paper && paper.childCount>8);
            Assert.IsEmpty(paper.GetComponentsInChildren<MeshCollider>());
            float lowest=0;
            foreach(var part in paper.GetComponentsInChildren<MeshFilter>())
                foreach(var vertex in part.sharedMesh.vertices)
                {
                    Vector2 screen=game.lens.WorldToScreenPoint(part.transform.TransformPoint(vertex));
                    lowest=Mathf.Max(lowest,((Vector2)Call("MousePoint",screen)).y);
                }
            Assert.That(Get<Rect[]>("units")[0].yMax-lowest,Is.GreaterThan(3),"Leave room for the name highlight under the nearest foot");
            var ply=paper.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size.y;
            Assert.That(ply,Is.EqualTo(FrogPaper.LayerGap).Within(1e-8f),"Gaps between plies shimmer in close-ups");
            var skin=paper.GetComponentInChildren<MeshRenderer>().sharedMaterials;
            Assert.AreSame(skin[2],skin[3],"Both halves of a cut edge show the same paper core");
            Assert.AreNotSame(skin[0],skin[2]);
            Assert.AreNotSame(skin[1],skin[2]);
            var press=Get<Action<float>>("pressFrog");
            var point=paper.GetChild(0);
            var before=point.localRotation;
            press(1);
            press(0);
            Assert.That(Quaternion.Angle(before,point.localRotation),Is.LessThan(.1f));

            Reset(new Journey(72));
            yield return null;
            Reset(Crowd());
            yield return null;
            var again=Get<Transform[]>("actors")[0];
            var folded=again.Find("Лист из мастерской");
            Assert.IsTrue(folded);
            foreach(var part in again.GetComponentsInChildren<MeshRenderer>())
                Assert.True(!part.enabled || part.transform.IsChildOf(folded),"Second battle shows original "+part.name);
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
