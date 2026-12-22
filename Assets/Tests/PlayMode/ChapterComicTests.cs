using NUnit.Framework;
using UnityEngine;

namespace Origami.PlayTests
{
    public sealed partial class ChapterPlayTests
    {
        [Test]
        public void OnlyTheTopDieReactsOverAnAction()
        {
            Reset(Crowd());
            var end=new Rect(1155,805,248,68);
            Set("pointer",end.center);
            Assert.True((bool)Call("Hovered",end));
            Call("ParkDie",0,end.center);
            Call("ParkDie",1,end.center);
            Assert.AreEqual(1,Call("HoveredDie"));
            Assert.False((bool)Call("Hovered",end));
            Call("RaiseDie",0);
            Assert.AreEqual(0,Call("HoveredDie"));
            Set("pause",true);
            Assert.True((bool)Call("Hovered",end));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SpeechStaysVisibleThroughTheEnemyStrike(bool fast)
        {
            var run=Crowd();
            Reset(run);
            Set("fast",fast);
            Click("End");
            for(int i=0;i<180&&Get<object>("aiMove")==null;i++)Call("TickBattle",1f/60);
            int revision=run.battle.revision;
            for(int i=0;i<110&&run.battle.revision==revision;i++)
            {
                Call("TickBattle",1f/60);
                Assert.True((bool)Call("CanShowQuip"),"Реплика прервалась на кадре "+i);
            }
            Assert.Greater(run.battle.revision,revision);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SpeechUsesRealTimeAndYieldsToThePlayer(bool fast)
        {
            var run=Crowd();
            Reset(run);
            Set("fast",fast);
            Click("End");
            for(int i=0;i<180&&Get<object>("aiMove")==null;i++) Call("TickBattle",1f/60);
            Assert.IsNotNull(Get<object>("aiMove"));
            Assert.IsNotEmpty(Get<string>("quip"));
            float duration=Get<float>("quipLife");
            Assert.That(duration,Is.InRange(2f,3.5f));
            bool Free()=>(bool)Call("CanShowQuip");
            Set("paperNotice",null);
            Assert.True(Free());
            var battle=run.battle;
            battle.round=6;
            var area=(Rect)Type.GetProperty("QuipArea",Private).GetValue(game);
            Assert.Greater(area.yMin,65,"Плашка не должна закрывать предупреждение");
            Assert.Less(area.yMax,((Rect)Call("CardRect",0,1)).yMin,"Плашка не должна закрывать карту");
            battle.enemy=false;
            Assert.False(Free());
            battle.round=1;
            Assert.True(Free());
            Set("focus",0);
            Assert.False(Free());
            Set("focus",-1);
            battle.enemy=true;
            Set("pause",true);
            Assert.False(Free());
            Set("pause",false);
            Set("paperNotice","Бонус бумаги");
            Set("paperUntil",float.MaxValue);
            Assert.False(Free());
            Set("paperNotice",null);
            Spot("Die",0,930);
            Assert.False(Free(),"Плашка не должна перекрывать брошенный на стол кубик");
            for(int i=0;i<30;i++) Call("TickBattle",1f/60);
            Assert.AreEqual(duration-.5f,Get<float>("quipLife"),.001f);
            for(int i=0;i<210;i++) Call("TickBattle",1f/60);
            Assert.Zero(Get<float>("quipLife"));
            Reset(Crowd());
            Assert.False(Free());
        }
    }
}
