using System.Collections;
using NUnit.Framework;
using Origami.Core.Dice;
using Origami.Runtime.Dice;
using Origami.Runtime.FirstPlayable;
using Origami.Runtime.Sunroom;
using UnityEngine;
using UnityEngine.TestTools;

namespace Origami.PlayTests
{
    public sealed partial class ChapterPlayTests
    {
        [UnityTest]
        public IEnumerator HelperTeachesTheWrenchAndFrogLetterStartsFolding()
        {
            var j=Journey.StartTable(79);
            j.space=1;
            Assert.True(j.Enter());
            j.battle.dice=new[]{2,6,0,0,0,0};
            Reset(j);
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.IsNotEmpty(Get<Transform[]>("actors")[0].GetComponentsInChildren<MeshRenderer>());
            StringAssert.Contains("Миньон",(string)Call("LessonText"));
            Click("Ally");
            Click("Die");
            StringAssert.Contains("Ключ",(string)Call("LessonText"));
            Click("Card");
            Call("TickBattle",1f);
            StringAssert.Contains("+2",(string)Call("LessonText"));

            var second=Journey.StartTable(80);
            second.stage=2;
            second.space=7;
            second.page=Page.Victory;
            Reset(second);
            yield return null;
            Click("ReturnBoard");
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.IsTrue(second.Unread(Kind.Frog));
            Click("Inbox");
            Click("OpenPlan",(int)Kind.Frog);
            yield return WaitForTransition();
            var desk=Get<FrogWorkshop>("workshop");
            Assert.True(desk.Ready);
            Assert.False(Get<ChapterSave>("file").Load().Unread(Kind.Frog));
            for(int i=1;i<FrogWorkshop.StepCount;i++)desk.CommitCurrentStepImmediately();
            Assert.False(desk.Finished);
            desk.CommitCurrentStepImmediately();
            Assert.True(desk.Finished);
            game.StartCoroutine((IEnumerator)Call("LeaveDesk"));
            yield return WaitForTransition();
        }

        [UnityTest]
        public IEnumerator LosingOnBridgeRestoresHomeAndDeferredMail()
        {
            var j=new Journey(21){tabletop=true,stage=3,space=16,coins=5,braked=true};
            j.party[0].Gain(2);
            j.ReadPlan(Kind.Turtle);
            Assert.True(j.Enter());
            j.battle.heroes[0].hp=0;
            Assert.True(j.Finish());
            Reset(j);
            yield return null;
            Assert.AreEqual(16,Get<TrayRoll>("tray").Space);
            Click("Retry");
            var saved=Get<ChapterSave>("file").Load();
            Assert.AreEqual(0,Get<TrayRoll>("tray").Space);
            Assert.AreEqual(0,saved.stage);
            Assert.Zero(Get<int>("boardHint"));
            Reset(saved);
            Assert.Zero(Get<int>("boardHint"));
            Assert.AreEqual(0,saved.space);
            Assert.AreEqual(Page.Map,saved.page);
            Assert.AreEqual(5,saved.coins);
            Assert.AreEqual(2,saved.party[0].level);
            Assert.True(saved.Unread(Kind.Crane));
            Assert.True(saved.HasTurtlePlan&&!saved.Unread(Kind.Turtle));
            Assert.IsFalse(saved.HasPlan(Kind.Lion));
        }

        [UnityTest]
        public IEnumerator MapHintsRequireZoomOrVisibleTime()
        {
            var j=new Journey(349){tabletop=true};
            Reset(j);
            yield return null;
            Set("approach",1f);
            int wheel=Get<int>("boardHint");
            Assert.AreNotEqual(0,wheel);
            Call("WheelZoom",-1f);
            Assert.AreEqual(wheel,Get<int>("boardHint"));
            Click("Inbox");
            Set("hintLife",0f);
            Call("TickBoard");
            Assert.AreEqual(wheel,Get<int>("boardHint"));
            Call("Back");
            Call("WheelZoom",1f);
            int tray=Get<int>("boardHint");
            Assert.AreNotEqual(0,tray);
            Assert.AreNotEqual(wheel,tray);
            Set("hintLife",0f);
            Call("TickBoard");
            Assert.Zero(Get<int>("boardHint"));
            Reset(Get<ChapterSave>("file").Load());
            Assert.Zero(Get<int>("boardHint"));
            Call("Back");
            Click("ReplayTips");
            Assert.AreEqual(wheel,Get<int>("boardHint"));
        }

        [UnityTest]
        public IEnumerator RestoredLetterReportsTheChoiceOnce()
        {
            var j=new Journey(56){tabletop=true,space=6,stage=1,page=Page.Event};
            Reset(j);
            yield return null;
            Click("Letter",1);
            Assert.AreEqual(Page.Map,j.page);
            Call("TickBoard");
            Assert.AreEqual(j.report,Get<string>("notice"));
            Set("notice",null);
            Call("TickBoard");
            Assert.IsNull(Get<string>("notice"));
        }

        [UnityTest]
        public IEnumerator InboxAndWheelCannotPlayThroughAnOverlay()
        {
            var j=new Journey(122){tabletop=true,stage=3,space=11};
            Reset(j);
            yield return null;
            Call("WheelZoom",1f);
            float first=Get<float>("manualZoom");
            Assert.That(first,Is.InRange(.01f,.99f));
            Click("Inbox");
            Assert.True(Get<bool>("mailOpen"));
            Call("WheelZoom",-1f);
            Click("Throw");
            Assert.IsFalse(Get<TrayRoll>("tray").Busy);
            Assert.AreEqual(first,Get<float>("manualZoom"));
            Assert.True(j.Unread(Kind.Crane)&&j.Unread(Kind.Turtle));
            Click("OpenPlan",(int)Kind.Turtle);
            Assert.True(Get<bool>("planOpen")&&!Get<bool>("mailOpen"));
            Call("Back");
            var copy=Get<ChapterSave>("file").Load();
            Assert.True(copy.Unread(Kind.Crane)&&!copy.Unread(Kind.Turtle));
            Click("Inbox");
            Press(206);
            Assert.False(Get<bool>("mailOpen"));
            Click("Inbox");
            Call("Back");
            Assert.False(Get<bool>("mailOpen")||Get<bool>("pause"));
            Call("WheelZoom",-1f);
            Assert.Zero(Get<float>("manualZoom"));
            Call("Back");
            Assert.True(Get<bool>("pause"));
            Call("WheelZoom",1f);
            Assert.Zero(Get<float>("manualZoom"));
        }

        [UnityTest]
        public IEnumerator RotateAugustWithoutMovingThePawn()
        {
            var j=new Journey(36){tabletop=true,space=1,stage=1};
            Reset(j);
            yield return null;
            var fp=Get<TrayRoll>("tray");
            var start=JsonUtility.ToJson(j);
            var view=game.lens;
            var before=view.transform.position;
            Assert.Greater(((Rect)Call("PhotoBounds")).width,45f);
            Click("Photo");
            yield return null;
            Assert.NotNull(Get<Camera>("photoCamera"));
            for(int i=0;i<2;i++)
            {
                Call("Pointer",new Vector2(365,440),true,false,false);
                Call("Pointer",new Vector2(1065,440),false,false,false);
                Call("Pointer",new Vector2(1065,440),false,true,false);
            }
            Assert.Greater(Mathf.Abs(Get<Vector2>("photoTurn").x),360);
            Click("Throw");
            Call("WheelZoom",1f);
            Assert.False(fp.Busy);
            Assert.AreEqual(1,fp.Space);
            Assert.AreEqual(before,view.transform.position);
            Call("Back");
            yield return null;
            Assert.IsNull(Get<Camera>("photoCamera"));
            Assert.False(Get<bool>("pause"));
            Assert.AreEqual(start,JsonUtility.ToJson(j));
        }

        [UnityTest]
        public IEnumerator CollectionShortcutOpensAnActualProfile()
        {
            var j=new Journey(18){tabletop=true,stage=1,space=1};
            Reset(j);
            yield return null;
            Click("Team");
            Click("Collection");
            yield return WaitForTransition();
            var desk=Get<FrogWorkshop>("workshop");
            Assert.True(desk.NotebookOpen);
            Assert.IsNotNull(desk.SelectedPiece);
            Assert.False(Get<bool>("wardrobe"));
            game.StartCoroutine((IEnumerator)Call("LeaveDesk"));
            yield return WaitForTransition();
            Assert.AreEqual(Page.Map,j.page);
            Assert.False(Get<bool>("wardrobe"));
        }

        [Test]
        public void VictoryCanShowProgressWithoutAnotherLevel()
        {
            var j=new Journey(62){tabletop=true,stage=1,space=7};
            j.party[0].Gain(2);
            j.party.Add(new Figure(Kind.Turtle));
            Assert.True(j.Enter());
            Reset(j);
            foreach(var enemy in j.battle.foes)enemy.hp=0;
            Call("TickBattle",1f);
            Assert.AreEqual(Page.Victory,j.page);
            Assert.AreEqual(2,Get<int>("openingCount"));
            Assert.AreEqual(2,j.party[0].level);
            Assert.AreEqual(2,j.party[0].xp);
            var saved=JsonUtility.ToJson(j);
            Click("Level");
            Click("Level");
            Assert.AreEqual(saved,JsonUtility.ToJson(j));
            Click("ReturnBoard");
            Click("ReturnBoard");
            Assert.AreEqual(2,j.coins);
            Assert.AreEqual(Page.Map,j.page);
        }
    }
}
