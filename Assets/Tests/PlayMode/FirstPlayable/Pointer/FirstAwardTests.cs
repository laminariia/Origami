#if UNITY_EDITOR
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Origami.Runtime.FirstPlayable;
using Tool=Origami.Runtime.FirstPlayable.PaperInk.Tool;
using Lesson=Origami.Runtime.FirstPlayable.FrogWorkshop.Lesson;

namespace Origami.Tests.FirstPlayable
{
    public sealed class FirstAwardTests
    {
        FrogWorkshop app;
        string folder;
        int previous;
        bool visited;
        float Scale=>Mathf.Min(Screen.safeArea.width/1050,Screen.safeArea.height/710);
        float W=>Screen.safeArea.width/Scale;
        float H=>Screen.safeArea.height/Scale;
        Vector2 UI(float x,float y)=>new Vector2(Screen.safeArea.xMin+x*Scale,Screen.safeArea.yMax-y*Scale);
        Vector2 Centre=>UI(W/2,H/2);
        void Down(Vector2 p)=>app.HandlePointerFrame(p,true,true);
        void Up(Vector2 p)=>app.HandlePointerFrame(p,false,false);
        void Click(float x,float y){var p=UI(x,y);Down(p);Up(p);}

        [SetUp]
        public void FreshProfile()
        {
            folder=Path.Combine(Application.temporaryCachePath,"FirstAward-"+System.Guid.NewGuid().ToString("N"));
            visited=PlayerPrefs.HasKey(FrogWorkshop.VisitKey);
            previous=PlayerPrefs.GetInt(FrogWorkshop.VisitKey);
            PlayerPrefs.DeleteKey(FrogWorkshop.VisitKey);
        }

        [TearDown]
        public void Restore()
        {
            if(visited)PlayerPrefs.SetInt(FrogWorkshop.VisitKey,previous);
            else PlayerPrefs.DeleteKey(FrogWorkshop.VisitKey);
            PlayerPrefs.Save();
            if(Directory.Exists(folder))Directory.Delete(folder,true);
        }

        IEnumerator Load()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/FirstPlayable/FrogWorkshop.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            app=Object.FindFirstObjectByType<FrogWorkshop>();
            app.JournalTestPath=folder;
            yield return null;
        }

        IEnumerator FirstVisit()
        {
            yield return Load();
            Assert.AreEqual(Lesson.Welcome,app.Cue);
            Click(80,40);Click(110,220);
            yield return new WaitForSecondsRealtime(.65f);
            for(int i=0;i<FrogWorkshop.StepCount;i++)
            {
                Assert.AreEqual(i,app.StepIndex);
                // The fold commits in Update, then LateUpdate publishes the next instruction.
                yield return null;
                Assert.That(app.ContextNote,Is.Not.Null.And.Not.Empty,"Instruction "+i);
                Assert.True(app.TryGetFoldGuide(Screen.width,Screen.height,out var guide));
                Vector2 Point(Vector2 p)=>new Vector2(p.x,Screen.height-p.y);
                Down(Point(guide.Start));
                Assert.True(app.IsDragging);
                if(i==0)
                {
                    yield return null;
                    Assert.AreEqual("Тяни вниз!",app.ContextNote);
                    yield return new WaitForSecondsRealtime(1.34f);
                    Assert.IsNull(app.ContextNote);
                    Assert.True(app.IsDragging);
                }
                Up(Point(guide.Target));
                yield return new WaitForSecondsRealtime(.31f);
            }
            yield return new WaitForSecondsRealtime(.4f);
            Assert.AreEqual(Lesson.Flip,app.Cue);
            Click(W-90,40);
            yield return new WaitForSecondsRealtime(.4f);
            Click(W-90,40);
            yield return new WaitForSecondsRealtime(.4f);
            Click(W-190,90);Click(W-70,90);
            Assert.AreEqual(Lesson.Paper,app.Cue);
            Click(84,97);Click(120,270);Click(190,232);
            Down(UI(125,338));
            yield return null;
            Assert.True(app.StickerDragging);
            Assert.IsNotEmpty(app.ContextNote);
            Up(Centre);
            Assert.True(app.StickerPlaced);
            foreach(var tool in new[]{Tool.Marker,Tool.Pencil,Tool.Eraser})
            {
                yield return new WaitForSecondsRealtime(.6f);
                var prop=System.Array.Find(Object.FindObjectsByType<WorkshopToolProp>(FindObjectsSortMode.None),p=>p.Tool==tool);
                Vector2 p=Camera.main.WorldToScreenPoint(prop.GetComponent<BoxCollider>().bounds.center);
                Down(p);Up(p);
                Assert.AreEqual(tool,app.SelectedTool);
                yield return new WaitForSecondsRealtime(.56f);
                Click(W-56,H-(tool==Tool.Eraser?54:106));
                if(tool!=Tool.Eraser)
                {
                    Click(W-105,H-54);Click(W-174,H/2);Click(W-280,H/2+132);
                }
                yield return null;
                string instruction=app.ContextNote;
                Assert.IsNotEmpty(instruction);
                Down(Centre);
                app.HandlePointerFrame(Centre+Vector2.right*6,false,true);
                yield return null;
                Assert.AreEqual(instruction,app.ContextNote);
                Up(Centre);
                if(tool==Tool.Marker)Assert.True(app.InkSurfaces.HasInk);
                Click(W-42,H-(tool==Tool.Eraser?100:152));
            }
            Assert.AreEqual(Lesson.Jump,app.Cue);
            Down(Centre);Up(Centre);
            Assert.False(app.ClaimOpen||app.AwardUnlocked);
            yield return new WaitForSecondsRealtime(1.3f);
            Click(W/2,H-50);
            Assert.True(app.Naming);
        }

        void Pending(string name)
        {
            Assert.True(app.ClaimOpen);
            Assert.False(app.Naming||app.NotebookOpen||app.AwardUnlocked);
            Assert.AreEqual("Поздравляю с приобретением твоего нового друга "+name,app.AwardMessage);
            Assert.IsNull(app.Toast);
            var zoom=app.Zoom;
            app.HandleWheel(Centre,-1);
            app.HandleOrbitFrame(Centre,true,true,false);
            Click(80,148);
            Click(W/2,H/2);
            Assert.True(app.ClaimOpen);
            Assert.False(app.NotebookOpen||app.IsOrbiting||app.IsJumping);
            Assert.AreEqual(zoom,app.Zoom);
        }

        void Claim()
        {
            Click(W/2,H/2+240);
            Click(W/2,H/2+240);
            Assert.False(app.NotebookOpen||app.ClaimOpen||app.Naming||app.IsJumping);
            Assert.True(app.AwardUnlocked);
            Assert.AreEqual("Достижение \"Первое оригами\" получено!",app.Toast);
            Assert.True(File.Exists(Path.Combine(folder,FrogWorkshop.FirstOrigamiId+".claimed")));
        }

        [UnityTest]
        public IEnumerator CustomNameSaveFailureAndRecovery()
        {
            yield return FirstVisit();
            string name="Оля <b>Ёжик</b> "+new string('Щ',132);
            app.DraftName="  "+name+"  ";
            var collision=Path.Combine(folder,"1.fold");
            Directory.CreateDirectory(collision);
            Click(W/2-110,H/2+92);
            Assert.True(app.Naming);
            Assert.False(app.ClaimOpen||app.AwardUnlocked);
            Assert.IsNull(app.Toast);
            Directory.Delete(collision);
            Click(W/2-110,H/2+92);
            Pending(name);
            yield return Load();
            Pending(name);
            var blocked=Path.Combine(folder,FrogWorkshop.FirstOrigamiId+".claimed");
            Directory.CreateDirectory(blocked);
            Click(W/2,H/2+240);
            Pending(name);
            Directory.Delete(blocked);
            Claim();
            yield return Load();
            Assert.True(app.AwardUnlocked);
            Assert.False(app.ClaimOpen);
            Assert.IsNull(app.Toast);
            Click(80,96);
            Assert.True(app.NotebookOpen);
            Assert.AreEqual(name,app.SelectedPiece.Name);
            Click(W/2+340,H/2+217);Click(W/2+110,H/2+65);
            Assert.AreEqual(0,app.PieceCount);
            yield return Load();
            Assert.True(app.AwardUnlocked);
            Assert.False(app.ClaimOpen);
            Assert.IsNull(app.Toast);
            app.StartFrog();
            for(int i=0;i<FrogWorkshop.StepCount;i++)app.CommitCurrentStepImmediately();
            yield return new WaitForSecondsRealtime(.7f);
            Click(W/2,H-50);Click(W/2-110,H/2+92);
            Assert.True(app.NotebookOpen);
            Assert.False(app.ClaimOpen);
            Assert.IsNull(app.Toast);
        }

        [UnityTest]
        public IEnumerator SkipUsesSavedDefaultAndToastDoesNotBlock()
        {
            yield return FirstVisit();
            app.DraftName="Отброшенное имя";
            Click(W/2+110,H/2+92);
            Pending(SavedOrigami.DefaultName(1));
            Claim();
            Click(W-90,40);
            Assert.True(app.Reversed);
            Assert.IsNotNull(app.Toast);
            yield return new WaitForSecondsRealtime(3.3f);
            Assert.IsNull(app.Toast);
            Click(80,148);
            Assert.AreEqual(SavedOrigami.DefaultName(1),app.SelectedPiece.Name);
        }

        [UnityTest]
        public IEnumerator ConfirmingNameDoesNotAlsoClaimAndModalKeepsKeyboardFocus()
        {
            PlayerPrefs.SetInt(FrogWorkshop.VisitKey,1);
            yield return Load();
            app.StartFrog();
            for(int i=0;i<FrogWorkshop.StepCount;i++)app.CommitCurrentStepImmediately();
            yield return new WaitForSecondsRealtime(.7f);
            Click(W/2,H-50);
            Assert.True(app.Naming);
            const string name="Василиса";
            app.DraftName=name;

            var background=InputSystem.settings.backgroundBehavior;
            var routing=InputSystem.settings.editorInputBehaviorInPlayMode;
            Keyboard keyboard=null;
            IEnumerator Press(params Key[] keys)
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
            }
            try
            {
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                keyboard=InputSystem.AddDevice<Keyboard>();
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Enter));
                yield return new WaitForSecondsRealtime(.55f);
                Pending(name);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                yield return Press(Key.Escape);
                yield return Press(Key.Tab);
                yield return Press(Key.F,Key.Backspace);
                Pending(name);
                Assert.True(app.Finished);
                Assert.False(app.Reversed);
                yield return Press(Key.Enter);
                Assert.True(app.AwardUnlocked);
                Assert.False(app.ClaimOpen||app.NotebookOpen||app.Naming);
                Assert.AreEqual("Достижение \"Первое оригами\" получено!",app.Toast);
            }
            finally
            {
                if(keyboard!=null)InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior=background;
                InputSystem.settings.editorInputBehaviorInPlayMode=routing;
            }
        }

        [UnityTest]
        public IEnumerator BlankNameAndIndependentProfiles()
        {
            PlayerPrefs.SetInt(FrogWorkshop.VisitKey,1);
            yield return Load();
            app.StartFrog();
            for(int i=0;i<FrogWorkshop.StepCount;i++)app.CommitCurrentStepImmediately();
            yield return new WaitForSecondsRealtime(.7f);
            Click(W/2,H-50);
            app.DraftName="   ";
            Click(W/2-110,H/2+92);
            Pending(SavedOrigami.DefaultName(1));
            Claim();
            app.JournalTestPath=Path.Combine(folder,"Separate");
            Assert.False(app.AwardUnlocked||app.ClaimOpen);
            Assert.IsNull(app.Toast);
        }
    }
}
#endif
