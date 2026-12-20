#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Origami.Runtime.FirstPlayable;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using InputKey=UnityEngine.InputSystem.Key;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Tool=Origami.Runtime.FirstPlayable.PaperInk.Tool;
using Lesson=Origami.Runtime.FirstPlayable.FrogWorkshop.Lesson;

namespace Origami.Tests.FirstPlayable
{
    public sealed class FirstVisitTests
    {
        static string Key=>FrogWorkshop.VisitKey;
        FrogWorkshop app;
        bool hadVisit;
        int previous;
        float Scale=>Mathf.Max(.12f,Mathf.Min(Screen.width/1050f,Screen.height/710f));
        float W=>Screen.width/Scale;
        float H=>Screen.height/Scale;
        Vector2 UI(float x,float y)=>new Vector2(x*Scale,Screen.height-y*Scale);
        void Down(Vector2 p)=>app.HandlePointerFrame(p,true,true);
        void Up(Vector2 p)=>app.HandlePointerFrame(p,false,false);
        void Click(float x,float y){var p=UI(x,y);Down(p);Up(p);}
        void Capture(string name)
        {
            WorkshopPointerTests.Render(app,name,1440,900);
        }

        void Pick(Tool tool)
        {
            var prop=System.Array.Find(Object.FindObjectsByType<WorkshopToolProp>(FindObjectsSortMode.None),p=>p.Tool==tool);
            Vector2 point=Camera.main.WorldToScreenPoint(prop.GetComponent<BoxCollider>().bounds.center);
            Down(point);Up(point);
            Assert.AreEqual(tool,app.SelectedTool);
        }

        IEnumerator Load()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/FirstPlayable/FrogWorkshop.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            app=Object.FindFirstObjectByType<FrogWorkshop>();
        }

        [SetUp] public void Before()
        {
            hadVisit=PlayerPrefs.HasKey(Key);previous=PlayerPrefs.GetInt(Key);
            PlayerPrefs.DeleteKey(Key);
        }

        [TearDown] public void Restore()
        {
            if(hadVisit)PlayerPrefs.SetInt(Key,previous);else PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator FaceButtonsStayInWorkshopUntilTableIsClicked()
        {
            yield return Load();
            app.StartFrog();
            for(int i=0;i<FrogWorkshop.StepCount;i++)app.CommitCurrentStepImmediately();
            yield return new WaitForSecondsRealtime(.65f);
            Click(W-190,90);
            Assert.False(app.InkSurfaces.EyesEnabled);
            Click(W-70,90);
            Assert.True(app.InkSurfaces.MouthEnabled);
            yield return null;
            Assert.AreEqual("FrogWorkshop",SceneManager.GetActiveScene().name);
            Click(W-120,193);
            yield return null;
            Assert.AreEqual("AstraMain",SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator FinishedZoomReachesTheOriginalDeskAndReturnsToDetail()
        {
            yield return Load();
            app.StartFrog();
            var camera=Camera.main;
            app.ZoomBy(.01f);
            yield return new WaitForSecondsRealtime(.55f);
            var position=camera.transform.position;
            var rotation=camera.transform.rotation;
            float lens=camera.fieldOfView;
            app.ResetView();
            yield return new WaitForSecondsRealtime(.55f);
            for(int i=0;i<FrogWorkshop.StepCount;i++)app.CommitCurrentStepImmediately();
            yield return new WaitForSecondsRealtime(.62f);
            var close=camera.transform.position;
            Assert.Greater(Vector3.Distance(close,position),.2f);
            app.ZoomBy(.01f);
            yield return new WaitForSecondsRealtime(.6f);
            Assert.Less(Vector3.Distance(position,camera.transform.position),.001f);
            Assert.Less(Quaternion.Angle(rotation,camera.transform.rotation),.1f);
            Assert.AreEqual(lens,camera.fieldOfView,.05f);
            Capture("WideDesk");
            app.ResetView();
            yield return new WaitForSecondsRealtime(.6f);
            Assert.Less(Vector3.Distance(close,camera.transform.position),.001f);
            Assert.True(app.Finished);
        }

        [UnityTest]
        public IEnumerator StationaryFoilOnlyChangesWhenLitDifferently()
        {
            yield return Load();
            app.StartFrog();
            for(int i=0;i<FrogWorkshop.StepCount;i++)app.CommitCurrentStepImmediately();
            yield return new WaitForSecondsRealtime(.62f);
            Click(84,97);Click(190,232);Down(UI(125,338));Up(UI(W*.5f,H*.5f));
            Assert.True(app.StickerPlaced);
            Color32[] Frame(string name)=>WorkshopPointerTests.Render(app,name,960,600,true);
            float Difference(Color32[] a,Color32[] b)
            {
                float sum=0;
                for(int y=288;y<312;y++)for(int x=438;x<522;x++){
                    int k=y*960+x;
                    sum+=Mathf.Abs(a[k].r-b[k].r)+Mathf.Abs(a[k].g-b[k].g)+Mathf.Abs(a[k].b-b[k].b);
                }
                return sum/(24*84*3);
            }
            Frame("FoilWarmup");
            yield return null;
            var first=Frame("FoilRest");
            yield return new WaitForSecondsRealtime(.75f);
            float drift=Difference(first,Frame("FoilStill"));
            Light key=null;
            foreach(var lamp in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if(lamp.type==LightType.Directional&&(!key||lamp.intensity>key.intensity))key=lamp;
            Assert.NotNull(key);
            var original=key.transform.rotation;
            try
            {
                key.transform.rotation=Quaternion.AngleAxis(75,Vector3.up)*original;
                yield return null;
                float change=Difference(first,Frame("FoilLight"));
                Debug.Log($"Foil drift {drift:F3}, rotated light {change:F3}");
                Assert.Less(drift,1.5f);
                Assert.Greater(change,3f);
            }
            finally{key.transform.rotation=original;}
            var centre=UI(W*.5f,H*.5f);
            app.HandleOrbitFrame(centre,true,true,false);
            app.HandleOrbitFrame(centre+Vector2.right*120,false,true,false);
            Capture("FoilTurn");
            app.HandleOrbitFrame(centre,false,false,false);
        }

        [UnityTest]
        public IEnumerator InkWidthsAndEraserRequireActualMarks()
        {
            using(var paper=new PaperInk())
            {
                var point=Vector2.one*.5f;
                Assert.False(paper.Stroke(true,point,point,Tool.Eraser));
                int last=0;
                for(int size=0;size<3;size++)
                {
                    Assert.True(paper.Stroke(true,point,point,Tool.Marker,Color.red,size));
                    int count=0;
                    for(int i=0;i<20;i++)
                        if(paper.MarkerPixel(true,point+Vector2.right*(i/383f)).a>0)count++;
                    Assert.Greater(count,last);last=count;
                    Assert.True(paper.Stroke(true,point,point,Tool.Eraser,null,2));
                }
                paper.Stroke(true,point,point,Tool.Pencil,Color.blue,2);
                paper.Apply();
                Assert.Greater(paper.PencilPixel(true,point),0);
                Assert.AreNotEqual(paper.PencilPixel(true,point),paper.PencilPixel(true,point+Vector2.right*.006f));
                Assert.AreEqual(0,paper.MarkerPixel(true,point).a);
                paper.SetLined(true);
                Assert.True(paper.Stroke(true,point,point,Tool.Eraser));
                paper.Apply();
                Assert.AreEqual(paper.BasePixel(true,point),paper.Pixel(true,point));
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator DeskToolsBlackAndUndo()
        {
            yield return Load();
            app.StartFrog();
            var point=UI(W/2,H/2);
            Assert.True(app.TryPickPaper(Camera.main.ScreenPointToRay(point),out var hit));
            var ink=app.InkSurfaces;
            var baseline=ink.Pixel(hit.Front,hit.UV);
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
                Pick(Tool.Pencil);Click(15,H-15);
                Assert.AreEqual(Tool.Fold,app.SelectedTool);
                Pick(Tool.Marker);
                Click(W-105,H-54);Click(W-174,H/2);Click(W-280,H/2+132);
                Assert.AreEqual((Color32)Color.black,app.SelectedMarkerColor);
                Down(point);app.HandlePointerFrame(point+Vector2.right*12,false,true);Up(point+Vector2.right*25);
                yield return null;
                Assert.AreEqual((Color32)Color.black,ink.Pixel(hit.Front,hit.UV));
                yield return Press(InputKey.Escape);
                Assert.AreEqual(Tool.Fold,app.SelectedTool);
                Pick(Tool.Eraser);Down(point);Up(point);
                Click(15,H-15);
                Assert.AreEqual(Tool.Fold,app.SelectedTool);
                yield return null;
                Assert.AreEqual(baseline,ink.Pixel(hit.Front,hit.UV));
                yield return Press(InputKey.LeftCtrl,InputKey.Z);
                Assert.AreEqual((Color32)Color.black,ink.Pixel(hit.Front,hit.UV));
                yield return Press(InputKey.LeftCtrl,InputKey.Z);
                Assert.False(ink.HasInk);
                Assert.AreEqual(baseline,ink.Pixel(hit.Front,hit.UV));
                app.CommitCurrentStepImmediately();
                Click(80,95);Click(110,480);
                Assert.True(ink.Lined);
                Click(80,95);
                yield return Press(InputKey.LeftCtrl,InputKey.Z);
                Assert.False(ink.Lined);
                Assert.AreEqual(1,app.StepIndex);
                yield return Press(InputKey.LeftCtrl,InputKey.Z);
                Assert.AreEqual(0,app.StepIndex);
                Click(80,95);Click(190,232);
                Down(UI(125,338));Up(point);
                Assert.True(app.StickerPlaced);
                yield return Press(InputKey.LeftCtrl,InputKey.Z);
                Assert.False(app.StickerPlaced);
                Click(95,148);
                Assert.True(app.NotebookOpen);
                yield return Press(InputKey.Space);
                Assert.False(app.NotebookOpen);
                Assert.AreEqual(0,app.StepIndex);
                yield return Press(InputKey.Enter);
                Assert.True(app.NotebookOpen);
                yield return Press(InputKey.Escape);
                Assert.False(app.NotebookOpen);
            }
            finally
            {
                if(keyboard!=null)InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior=background;
                InputSystem.settings.editorInputBehaviorInPlayMode=routing;
            }
        }

        [UnityTest]
        public IEnumerator OriginalJournalEntryStillOpensWithoutRewritingIt()
        {
            string folder=System.IO.Path.Combine(Application.temporaryCachePath,"Legacy-"+System.Guid.NewGuid().ToString("N"));
            string path=System.IO.Path.Combine(folder,"17.squad.fold");
            try
            {
                System.IO.Directory.CreateDirectory(folder);
                using(var writer=new System.IO.BinaryWriter(System.IO.File.Create(path)))
                {
                    writer.Write(0x0147524F);
                    writer.Write(17);
                    writer.Write("frog");
                    writer.Write(true);writer.Write(false);writer.Write(true);
                    for(int i=0;i<12;i++)writer.Write(0f);
                    writer.Write(0);
                    writer.Write(new byte[640*360*3]);
                }
                var bytes=System.IO.File.ReadAllBytes(path);
                yield return Load();
                app.JournalTestPath=folder;
                Click(95,94);
                var piece=app.SelectedPiece;
                Assert.AreEqual("Лягушка № 17",piece.Name);
                Assert.True(piece.InSquad&&piece.Lined&&piece.Mouth&&!piece.Eyes);
                Assert.NotNull(app.Portrait);
                using(var paper=piece.ReadPaper())Assert.True(paper.Lined);
                CollectionAssert.AreEqual(bytes,System.IO.File.ReadAllBytes(path));
            }
            finally
            {
                if(System.IO.File.Exists(path))System.IO.File.Delete(path);
                if(System.IO.Directory.Exists(folder))System.IO.Directory.Delete(folder);
            }
        }

        [UnityTest]
        public IEnumerator NamingIsModalAndUsesNumericFiles()
        {
            var folder=System.IO.Path.Combine(Application.temporaryCachePath,"Names-"+System.Guid.NewGuid().ToString("N"));
            var routing=InputSystem.settings.editorInputBehaviorInPlayMode;
            var background=InputSystem.settings.backgroundBehavior;
            Keyboard keyboard=null;
            IEnumerator Press(params InputKey[] keys)
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
            }
            void Open()
            {
                Click(W/2,H-48);
                Assert.True(app.Naming);
                Assert.False(app.NotebookOpen);
            }
            void Check(int number,string expected)
            {
                Assert.False(app.Naming);
                Assert.True(app.NotebookOpen);
                Assert.AreEqual(number,app.SelectedPiece.Number);
                Assert.AreEqual(expected,app.SelectedPiece.Name);
                Assert.AreEqual(number,app.PieceCount);
                Assert.True(System.IO.File.Exists(System.IO.Path.Combine(folder,number+".fold")));
            }
            void Close()=>Click(W/2+365,H/2-310);
            try
            {
                yield return Load();
                app.JournalTestPath=folder;
                app.StartFrog();
                for(int i=0;i<FrogWorkshop.StepCount;i++)app.CommitCurrentStepImmediately();
                yield return new WaitForSecondsRealtime(.7f);
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                keyboard=InputSystem.AddDevice<Keyboard>();
                Open();
                Assert.AreEqual(SavedOrigami.DefaultName(1),app.DraftName);
                var zoom=app.Zoom;
                var point=UI(50,H/2);
                app.HandleWheel(point,-2);
                app.HandleOrbitFrame(point,true,true,false);
                Click(95,40);
                yield return Press(InputKey.F,InputKey.Space,InputKey.Backspace,InputKey.Digit2);
                Assert.True(app.Naming&&app.Finished);
                Assert.False(app.IsOrbiting||app.IsJumping||app.Reversed);
                Assert.AreEqual(Tool.Fold,app.SelectedTool);
                Assert.AreEqual(zoom,app.Zoom);
                string name="Жабка / № 7 «été» — 川! "+new string('ю',115);
                app.DraftName="  "+name+"  ";
                yield return Press(InputKey.Enter);
                Check(1,name);
                Close();Open();
                app.DraftName="  ";
                Click(W/2-110,H/2+92);
                Check(2,SavedOrigami.DefaultName(2));
                Close();Open();
                app.DraftName="Не сохранять это имя";
                Click(W/2+110,H/2+92);
                Check(3,SavedOrigami.DefaultName(3));
                Close();Open();
                app.DraftName="Правка";
                yield return Press(InputKey.Escape);
                Check(4,SavedOrigami.DefaultName(4));
                Close();Open();
                yield return Press(InputKey.Tab);
                yield return Press(InputKey.Enter);
                Check(5,SavedOrigami.DefaultName(5));
                Close();Open();
                app.DraftName="Повтор";
                // Simulate a competing write. A failed submit must retain the design and draft.
                string conflict=System.IO.Path.Combine(folder,"6.fold");
                System.IO.File.WriteAllText(conflict,"busy");
                Click(W/2-110,H/2+92);
                Assert.True(app.Naming&&app.Finished);
                Assert.AreEqual("Повтор",app.DraftName);
                Assert.AreEqual("busy",System.IO.File.ReadAllText(conflict));
                System.IO.File.Delete(conflict);
                Click(W/2-110,H/2+92);
                Check(6,"Повтор");
                yield return Load();
                app.JournalTestPath=folder;
                Click(95,94);
                Check(6,"Повтор");
                yield return Press(InputKey.End);
                Assert.AreEqual(name,app.SelectedPiece.Name);
            }
            finally
            {
                if(keyboard!=null)InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior=background;
                InputSystem.settings.editorInputBehaviorInPlayMode=routing;
                if(System.IO.Directory.Exists(folder))System.IO.Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator JournalRoundTripSquadDeletionAndExit()
        {
            string folder=System.IO.Path.Combine(Application.temporaryCachePath,"Journal-"+System.Guid.NewGuid().ToString("N"));
            try
            {
                yield return Load();
                app.JournalTestPath=folder;
                Click(95,94);
                Assert.True(app.NotebookOpen);
                Assert.IsNull(app.SelectedPiece);
                float left=W/2-454,top=H/2-292;
                void Close()=>Click(left+830,top-12);
                void Save()
                {
                    Click(W/2,H-48);
                    Assert.True(app.Naming);
                    Click(W/2-118,H/2+94);
                    Assert.False(app.Naming);
                }
                void Squad()=>Click(left+522,top+536);
                void Delete()=>Click(left+780,top+536);
                void Confirm()=>Click(W/2+118,H/2+62);
                Close();
                Assert.AreEqual(Lesson.Welcome,app.Cue);
                app.StartFrog();
                for(int i=0;i<FrogWorkshop.StepCount;i++)app.CommitCurrentStepImmediately();
                yield return new WaitForSecondsRealtime(.65f);
                Click(82,96);Click(110,480);Click(190,232);
                Down(UI(125,338));Up(UI(W/2,H/2));
                Assert.True(app.StickerPlaced);
                var ink=app.InkSurfaces;
                app.SetFinishedFace(true,true);
                Vector2 mark=new Vector2(.42f,.64f);
                ink.Stroke(true,mark,mark,Tool.Pencil,Color.magenta);
                ink.Stroke(false,mark,mark,Tool.Marker,Color.black);
                ink.Apply();
                app.Flip();
                yield return new WaitForSecondsRealtime(.4f);
                app.ZoomBy(.01f);
                yield return new WaitForSecondsRealtime(.65f);
                var prop=GameObject.Find("Мастерская").transform.Find("Crane");
                Assert.NotNull(prop);
                Vector2 crane=Camera.main.WorldToScreenPoint(prop.GetComponentInChildren<MeshRenderer>().bounds.center);
                Down(crane);Up(crane);Down(crane);Up(crane);
                Assert.True(app.Reversed,"Clicking desk props cannot reset the pose.");
                app.ZoomBy(.92f/app.Zoom);
                yield return new WaitForSecondsRealtime(.55f);
                var zoom=app.Zoom;
                var home=app.transform.localPosition;
                app.transform.localPosition+=Vector3.right*.003f;
                var point=UI(W*.27f,H*.52f);
                Assert.False(app.TryPickPaper(Camera.main.ScreenPointToRay(point),out _));
                Click(W-190,92);Click(W-190,92);
                Assert.True(app.Reversed);
                Down(point);app.HandlePointerFrame(point+Vector2.right*45,false,true);Up(point);
                Down(point);Up(point);
                Assert.True(app.Reversed,"Drag cannot count as a click");
                Down(point);Up(point);
                Assert.False(app.Reversed,"Double-click the bare mat");
                Assert.Less(Quaternion.Angle(Quaternion.identity,app.PaperTransform.localRotation),.01f);
                Assert.AreEqual(zoom,app.Zoom);
                Assert.AreEqual(home,app.transform.localPosition);
                Assert.True(app.StickerPlaced&&app.Finished&&ink.MouthEnabled);
                Save();
                Assert.True(app.NotebookOpen);
                Assert.AreEqual(1,app.PieceCount);
                var item=app.SelectedPiece;
                Assert.True(item.Foil&&item.Lined&&item.Drawn&&item.Eyes&&item.Mouth);
                var pixels=app.Portrait.GetRawTextureData();
                Assert.Greater(System.Array.FindIndex(pixels,b=>b>100),0);
                var a=ink.Pixel(true,mark);var b=ink.Pixel(false,mark);
                Squad();
                Assert.True(item.InSquad);
                app.HandleWheel(point,-2);
                app.HandleOrbitFrame(point,true,true,false);
                Assert.False(app.IsOrbiting);
                Assert.AreEqual(zoom,app.Zoom);
                yield return Load();
                app.JournalTestPath=folder;
                Click(95,94);
                Assert.True(app.SelectedPiece.InSquad);
                Assert.AreEqual(item.Axes,app.SelectedPiece.Axes);
                Assert.AreEqual(item.Front,app.SelectedPiece.Front);
                Assert.AreEqual(item.Back,app.SelectedPiece.Back);
                CollectionAssert.AreEqual(pixels,app.Portrait.GetRawTextureData());
                using(var restored=app.SelectedPiece.ReadPaper())
                {
                    Assert.True(restored.Lined&&restored.EyesEnabled&&restored.MouthEnabled);
                    Assert.AreEqual(a,restored.Pixel(true,mark));
                    Assert.AreEqual(b,restored.Pixel(false,mark));
                }
                Squad();
                Close();Click(95,94);
                Assert.False(app.SelectedPiece.InSquad);
                Close();
                app.StartFrog();
                for(int i=0;i<FrogWorkshop.StepCount;i++)app.CommitCurrentStepImmediately();
                yield return new WaitForSecondsRealtime(.65f);
                for(int i=2;i<=16;i++)
                {
                    Save();
                    Assert.AreEqual(i,app.SelectedPiece.Number);
                    if(i<16)Close();
                }
                yield return CheckNotebookKeys();
                app.HandleWheel(UI(left+100,top+220),-3);
                Assert.AreEqual(2,app.FirstVisiblePiece);
                Click(left+110,top+130);
                Assert.AreEqual(10,app.SelectedPiece.Number);
                Squad();Delete();
                Assert.True(app.ConfirmingDelete);
                app.HandleWheel(UI(left+100,top+220),3);
                Assert.AreEqual(2,app.FirstVisiblePiece);
                Click(W/2-120,H/2+62);
                Assert.False(app.ConfirmingDelete);
                Assert.True(app.SelectedPiece.InSquad);
                Assert.AreEqual(16,app.PieceCount);
                Delete();Confirm();
                Assert.AreEqual(9,app.SelectedPiece.Number);
                Assert.AreEqual(15,app.PieceCount);
                Assert.IsEmpty(System.IO.Directory.GetFiles(folder,"*.squad.fold"));
                for(int i=0;i<15;i++){Delete();Confirm();}
                Assert.IsNull(app.SelectedPiece);
                Close();Click(100,145);
                Assert.AreEqual(0,app.PieceCount);
                Close();
                Click(W-105,140);
                yield return new WaitForSecondsRealtime(.65f);
                Assert.AreEqual("Main",SceneManager.GetActiveScene().name);
                Assert.IsNull(Object.FindFirstObjectByType<FrogWorkshop>());
            }
            finally
            {
                if(System.IO.Directory.Exists(folder))
                {
                    foreach(var file in System.IO.Directory.GetFiles(folder,"*.fold"))System.IO.File.Delete(file);
                    System.IO.Directory.Delete(folder);
                }
            }
        }

        IEnumerator CheckNotebookKeys()
        {
            var background=InputSystem.settings.backgroundBehavior;
            var routing=InputSystem.settings.editorInputBehaviorInPlayMode;
            Keyboard keyboard=null;
            IEnumerator Press(InputKey key)
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
            }
            try
            {
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                keyboard=InputSystem.AddDevice<Keyboard>();
                yield return Press(InputKey.End);
                Assert.AreEqual(1,app.SelectedPiece.Number);
                yield return Press(InputKey.Home);
                yield return Press(InputKey.DownArrow);
                Assert.AreEqual(13,app.SelectedPiece.Number);
                yield return Press(InputKey.RightArrow);
                Assert.AreEqual(12,app.SelectedPiece.Number);
                yield return Press(InputKey.Tab);
                yield return Press(InputKey.Enter);
                Assert.True(app.SelectedPiece.InSquad);
                yield return Press(InputKey.Enter);
                Assert.False(app.SelectedPiece.InSquad);
                yield return Press(InputKey.Tab);
                yield return Press(InputKey.Enter);
                Assert.True(app.ConfirmingDelete);
                yield return Press(InputKey.LeftArrow);
                Assert.AreEqual(12,app.SelectedPiece.Number);
                yield return Press(InputKey.Escape);
                Assert.False(app.ConfirmingDelete);
                Assert.True(app.NotebookOpen);
                Assert.AreEqual(16,app.PieceCount);
                yield return Press(InputKey.Home);
                Assert.AreEqual(16,app.SelectedPiece.Number);
            }
            finally
            {
                if(keyboard!=null)InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior=background;
                InputSystem.settings.editorInputBehaviorInPlayMode=routing;
            }
        }

        [UnityTest]
        public IEnumerator AlbumScrollAndInterruptedVisit()
        {
            yield return Load();
            Click(80,40);
            yield return Load();
            Assert.AreEqual(Lesson.Welcome,app.Cue);
            app.StartFrog();
            Click(84,97);
            var point=UI(110,345);
            Click(110,345);
            Assert.False(app.InkSurfaces.Lined);
            app.HandleWheel(point,-1);
            Click(110,480);
            Assert.True(app.InkSurfaces.Lined);
            Click(190,232);
            app.HandleWheel(point,-4);
            Down(point);
            Assert.False(app.StickerDragging);
            Up(point);
            app.HandleWheel(point,4);
            Down(point);
            Assert.True(app.StickerDragging);
            Up(UI(15,600));
            Click(84,97);Click(110,270);
            Assert.False(app.InkSurfaces.Lined);
            Click(190,232);Click(75,232);Click(110,480);
            Assert.True(app.InkSurfaces.Lined);
        }

        [UnityTest]
        public IEnumerator LosingFocusCancelsOnlyThePlayersOwnDrag()
        {
            yield return Load();
            app.StartFrog();
            app.RestoreStep(FrogWorkshop.StepCount-2);
            yield return new WaitForSecondsRealtime(.65f);
            Assert.True(app.TryGetFoldGuide(Screen.width,Screen.height,out var guide));
            var start=new Vector2(guide.Start.x,Screen.height-guide.Start.y);
            const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
            var focus=typeof(FrogWorkshop).GetMethod("OnApplicationFocus",flags);
            var replay=typeof(FrogWorkshop).GetProperty("ReplayMouse",flags);
            // A press alone must never start a rollback animation, even at subpixel coordinates.
            for(int i=0;i<16;i++)
            {
                Down(start+new Vector2(i*.11f,-i*.17f));
                Assert.True(app.IsDragging);
                Assert.Zero(app.FoldProgress);
                focus.Invoke(app,new object[]{false});
                Assert.False(app.IsDragging || app.IsSnapping);
            }
            var mouse=InputSystem.AddDevice<Mouse>();
            try
            {
                replay.SetValue(app,mouse);
                Down(start);
                focus.Invoke(app,new object[]{false});
                Assert.True(app.IsDragging);
                Up(new Vector2(guide.Target.x,Screen.height-guide.Target.y));
                yield return new WaitForSecondsRealtime(.31f);
                Assert.AreEqual(FrogWorkshop.StepCount-1,app.StepIndex);
            }
            finally
            {
                replay.SetValue(app,null);
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        public IEnumerator FirstOrigamiReplaysTheLessonWithoutResettingTheVisit()
        {
            PlayerPrefs.SetInt(Key,1);
            yield return Load();
            Assert.AreEqual(Lesson.None,app.Cue);
            app.BeginFirstOrigami();
            yield return null;
            Assert.AreEqual(Lesson.Welcome,app.Cue);
            Assert.IsNotEmpty(app.ContextNote);
            Assert.False(app.PaperTransform.gameObject.activeSelf);
            Click(80,40);
            Assert.AreEqual(Lesson.Select,app.Cue);
            Click(110,220);
            yield return new WaitForSecondsRealtime(.65f);
            Assert.AreEqual(Lesson.Fold,app.Cue);
            Assert.True(app.Ready);
            Assert.Zero(app.StepIndex);
            Assert.True(app.TryGetFoldGuide(Screen.width,Screen.height,out _));
            app.HoverAtScreen(UI(3,3));
            Assert.True(app.ArrowVisible,"The first lesson must work without hover");
            yield return new WaitForSecondsRealtime(7.1f);
            Assert.IsNotEmpty(app.ContextNote,"The player may pause to read");
            Assert.AreEqual(1,PlayerPrefs.GetInt(Key));
            yield return Load();
            Assert.AreEqual(Lesson.None,app.Cue);
        }

        void SetChapterReturn(System.Action leave)
        {
            const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
            typeof(FrogWorkshop).GetField("ChapterDestination",flags).SetValue(app,"К карте");
            typeof(FrogWorkshop).GetField("ReturnToChapter",flags).SetValue(app,leave);
        }

        [UnityTest]
        public IEnumerator TurtleCanLeaveWithoutAddingAHero()
        {
            yield return Load();
            bool left=false;
            SetChapterReturn(()=>left=true);
            app.BeginTurtleOrigami();
            yield return new WaitForSecondsRealtime(.65f);
            Click(W-120,95);
            Assert.False(left);
            Click(W-120,95);
            Assert.True(left);
            Assert.IsNull(app.FirstHeroName);
        }

        [UnityTest]
        public IEnumerator TurtleBlueprintOpensOnlyItsOwnSheetAndReturnsOneNamedHero()
        {
            var folder=System.IO.Path.Combine(Application.temporaryCachePath,"Turtle-"+System.Guid.NewGuid().ToString("N"));
            const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
            int returns=0;
            try
            {
                yield return Load();
                SetChapterReturn(()=>returns++);
                app.BeginTurtleOrigami(folder);
                yield return new WaitForSecondsRealtime(.65f);
                Assert.True(app.Ready);
                Assert.AreEqual(Lesson.Fold,app.Cue);
                Assert.IsNotEmpty(app.ContextNote);
                app.HoverAtScreen(UI(3,3));
                Assert.True(app.ArrowVisible);
                Assert.True(app.TryGetFoldGuide(Screen.width,Screen.height,out _));
                app.CommitCurrentStepImmediately();
                Click(80,40);
                Click(W/2-116,H/2+63);
                Assert.Zero(app.StepIndex);
                app.StartFrog();
                for(int i=0;i<WorkshopTemplates.Turtle.Folds.Count;i++)app.CommitCurrentStepImmediately();
                yield return new WaitForSecondsRealtime(.7f);
                Assert.True(app.Finished);
                StringAssert.Contains("черепахе",app.ContextNote);
                Click(W/2,H-48);
                Assert.AreEqual("Черепаха",app.DraftName);
                app.DraftName="123";
                Click(W/2-118,H/2+94);
                Assert.True(app.Naming);
                Click(W/2+118,H/2+94);
                Assert.False(app.Naming);
                Assert.IsNull(app.FirstHeroName);
                Assert.Zero(returns);
                Click(W/2,H-48);
                app.DraftName="  Тина  ";
                Click(W/2-118,H/2+94);
                Assert.AreEqual("Тина",app.FirstHeroName);
                Assert.AreEqual(1,returns);
                typeof(FrogWorkshop).GetMethod("RetryChapterReturn",flags).Invoke(app,null);
                Click(W/2,H-48);
                Assert.AreEqual(2,returns);
                Assert.AreEqual("Тина",app.FirstHeroName);
                Assert.True(System.IO.File.Exists(System.IO.Path.Combine(folder,"1.squad.fold")));
                typeof(FrogWorkshop).GetMethod("RetryChapterReturn",flags).Invoke(app,null);
                Click(W-120,142);
                Assert.AreEqual(2,returns);
                Click(W-120,142);
                Assert.AreEqual(3,returns);
                Assert.IsNull(app.FirstHeroName);
                Assert.False(PlayerPrefs.HasKey(Key));
                Assert.False(new TemplateInventory().Owns(WorkshopTemplates.Turtle));

                yield return Load();
                app.JournalTestPath=folder;
                Click(95,94);
                Assert.AreEqual(1,app.PieceCount);
                Assert.AreEqual("turtle",app.SelectedPiece.Template);
                Assert.AreEqual("Тина",app.SelectedPiece.Name);
                Assert.False(app.SelectedPiece.InSquad);
                using(var paper=app.SelectedPiece.ReadPaper())Assert.False(paper.Lined);
            }
            finally
            {
                if(System.IO.Directory.Exists(folder))System.IO.Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator FirstFrogNamingAndExitAreSeparateActions()
        {
            yield return Load();
            bool left=false;
            SetChapterReturn(()=>left=true);
            app.BeginFirstOrigami();
            Click(80,40);
            Click(110,220);
            yield return new WaitForSecondsRealtime(.65f);
            for(int i=0;i<FrogWorkshop.StepCount;i++)app.CommitCurrentStepImmediately();
            yield return new WaitForSecondsRealtime(1.6f);
            Assert.True(app.Finished);
            StringAssert.Contains("имя",app.ContextNote);
            Click(W/2,H-48);
            Assert.True(app.Naming);
            yield return null;
            Click(W/2+118,H/2+94);
            Assert.False(app.Naming);
            Assert.IsNull(app.FirstHeroName);
            Click(W-120,142);
            Assert.False(left);
            Assert.False(app.Naming);
            Click(W-120,142);
            Assert.True(left);
        }

        [UnityTest]
        public IEnumerator InventorTeachesOnceThroughRealGestures()
        {
            yield return Load();
            Assert.AreEqual(Lesson.Welcome,app.Cue);
            Assert.IsEmpty(app.GetComponentsInChildren<MeshRenderer>());
            var wheel=app.ColorWheel;
            Assert.Greater(wheel.GetPixel(96,96).a,.99f);
            Assert.Less(wheel.GetPixel(0,0).a,.01f);
            Assert.Greater(wheel.GetPixel(165,96).r,.8f);
            Assert.Greater(wheel.GetPixel(96,32).b,.8f);
            Assert.Less(wheel.GetPixel(96,160).b,.2f);
            Click(80,40);
            Assert.AreEqual(Lesson.Select,app.Cue);
            Click(110,220);
            yield return new WaitForSecondsRealtime(.65f);
            Assert.AreEqual(Lesson.Fold,app.Cue);
            Assert.False(PlayerPrefs.HasKey(Key));

            for(int i=0;i<29;i++)
            {
                Assert.True(app.TryGetFoldGuide(Screen.width,Screen.height,out var guide),"Step "+i);
                var start=new Vector2(guide.Start.x,Screen.height-guide.Start.y);
                if(i==0)
                {
                    app.HoverAtScreen(UI(3,3));
                    Assert.False(app.ArrowVisible);
                    app.HoverAtScreen(start);
                    Assert.True(app.ArrowVisible);
                }
                Down(start);
                Assert.False(app.ArrowVisible);
                Assert.IsNotEmpty(app.PullHint);
                if(i==0)
                {
                    Assert.AreEqual("Тяни вниз!",app.PullHint);
                    yield return new WaitForSecondsRealtime(1.34f);
                    Assert.IsNull(app.PullHint);
                }
                Assert.True(app.IsDragging,"Step "+i);
                Up(new Vector2(guide.Target.x,Screen.height-guide.Target.y));
                yield return new WaitForSecondsRealtime(.26f);
                Assert.AreEqual(i+1,app.StepIndex);
            }
            yield return new WaitForSecondsRealtime(.6f);
            Assert.AreEqual(Lesson.Flip,app.Cue);
            Click(W-90,40);
            yield return new WaitForSecondsRealtime(.6f);
            Assert.AreEqual(Lesson.Front,app.Cue);
            Click(W-90,40);
            yield return new WaitForSecondsRealtime(.6f);
            Assert.AreEqual(Lesson.Eyes,app.Cue);
            Click(W-190,90);Click(W-70,90);
            Assert.AreEqual(Lesson.Paper,app.Cue);
            Click(84,97);Click(120,270);
            yield return null;
            Assert.AreEqual(Lesson.Sticker,app.Cue);
            Click(190,232);
            yield return null;
            Down(UI(125,338));Up(UI(16,590));
            Assert.False(app.StickerPlaced);
            Assert.AreEqual(Lesson.Sticker,app.Cue);
            var centre=UI(W*.5f,H*.5f);
            Click(84,97);Click(190,232);Down(UI(125,338));
            Assert.True(app.StickerDragging);
            app.HandleOrbitFrame(centre,true,true,false);
            Assert.False(app.IsOrbiting);
            Up(centre);
            Assert.True(app.StickerPlaced);
            Capture("Decorated"); yield return null;
            Assert.False(app.InkSurfaces.HasInk);
            Assert.AreEqual(Lesson.Marker,app.Cue);
            Assert.True(app.TryPickPaper(Camera.main.ScreenPointToRay(centre),out var hit));
            bool found=false;
            foreach(var renderer in app.GetComponentsInChildren<MeshRenderer>())
                foreach(var mat in renderer.sharedMaterials)
                    if(mat.HasProperty("_Stamp")&&mat.GetVector("_Stamp").z>0&&mat.GetTexture("_Foil"))found=true;
            Assert.True(found);
            var tools=new[]{Tool.Marker,Tool.Pencil,Tool.Eraser};
            var lessons=new[]{Lesson.Marker,Lesson.Pencil,Lesson.Eraser,Lesson.Return};
            for(int i=0;i<3;i++)
            {
                yield return new WaitForSecondsRealtime(.55f);
                Pick(tools[i]);
                yield return new WaitForSecondsRealtime(.55f);
                Assert.True(app.TryPickPaper(Camera.main.ScreenPointToRay(centre),out hit));
                Assert.AreEqual(tools[i],app.SelectedTool);
                Assert.AreEqual(lessons[i],app.Cue);
                for(int j=0;j<3;j++)
                {
                    Click(W-168+j*56,H-(i==2?54:106));
                    Assert.AreEqual(j,app.Thickness);
                }
                if(i!=2)
                {
                    Click(W-105,H-54);
                    Assert.True(app.IsPaletteOpen);
                    Click(W-316+(i==0?52:-52),H/2);
                    Click(W-284,H/2+128);
                    Assert.False(app.IsPaletteOpen);
                }
                Down(centre);app.HandlePointerFrame(centre+Vector2.right*6,false,true);Up(centre);
                Assert.AreEqual(lessons[i+1],app.Cue);
                Assert.AreEqual(tools[i],app.SelectedTool);
                if(i==0)Assert.Greater(app.InkSurfaces.MarkerPixel(hit.Front,hit.UV).a,0);
                if(i==1)Assert.Greater(app.InkSurfaces.PencilPixel(hit.Front,hit.UV),0);
                Click(W-42,H-(i==2?100:152));
                Assert.AreEqual(Tool.Fold,app.SelectedTool);
            }
            Assert.AreEqual(0,app.InkSurfaces.MarkerPixel(hit.Front,hit.UV).a);
            Assert.AreEqual(0,app.InkSurfaces.PencilPixel(hit.Front,hit.UV));
            Assert.True(app.StickerPlaced);
            Assert.AreEqual(Lesson.Jump,app.Cue);
            Assert.False(PlayerPrefs.HasKey(Key));
            Down(centre);Up(centre);
            Assert.AreEqual(Lesson.Done,app.Cue);
            Assert.True(PlayerPrefs.HasKey(Key));
            yield return Load();
            Assert.AreEqual(Lesson.None,app.Cue);
            Click(80,40);Click(110,220);
            yield return new WaitForSecondsRealtime(.62f);
            Assert.AreEqual(Lesson.None,app.Cue);
            Assert.True(app.TryGetFoldGuide(Screen.width,Screen.height,out _));
        }
    }
}
#endif
