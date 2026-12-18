#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Origami.Runtime.FirstPlayable;
using UnityEditor.SceneManagement;
using UnityEngine;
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
            Click(84,97);Down(UI(125,355));Up(UI(W*.5f,H*.5f));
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
        public IEnumerator InventorTeachesOnceThroughRealGestures()
        {
            yield return Load();
            Assert.AreEqual(Lesson.Welcome,app.Cue);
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
            Click(90,95);
            Click(180,210);
            Assert.True(app.InkSurfaces.Lined);
            Click(79,222); Click(90,95);
            Assert.False(app.InkSurfaces.Lined);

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
            Assert.AreEqual(Lesson.Sticker,app.Cue);
            Click(84,97);Down(UI(125,355));Up(UI(16,590));
            Assert.False(app.StickerPlaced);
            Assert.AreEqual(Lesson.Sticker,app.Cue);
            var centre=UI(W*.5f,H*.5f);
            Click(84,97);Down(UI(125,355));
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
                Click(W-75,H/2-55+i*62);
                Assert.AreEqual(tools[i],app.SelectedTool);
                Assert.AreEqual(lessons[i],app.Cue);
                for(int j=0;j<3;j++)
                {
                    Click(W-134+j*44,H/2+153);
                    Assert.AreEqual(j,app.Thickness);
                }
                if(i!=2)
                {
                    Click(W-85,H/2+199);
                    Assert.True(app.IsPaletteOpen);
                    Click(W-284+(i==0?52:-52),H/2);
                    Click(W-284,H/2+128);
                    Assert.False(app.IsPaletteOpen);
                }
                Down(centre);app.HandlePointerFrame(centre+Vector2.right*6,false,true);Up(centre);
                Assert.AreEqual(lessons[i+1],app.Cue);
                Assert.AreEqual(tools[i],app.SelectedTool);
                if(i==0)Assert.Greater(app.InkSurfaces.MarkerPixel(hit.Front,hit.UV).a,0);
                if(i==1)Assert.Greater(app.InkSurfaces.PencilPixel(hit.Front,hit.UV),0);
                Click(W-77,H/2);
                Assert.AreEqual(Tool.Fold,app.SelectedTool);
            }
            Assert.AreEqual(0,app.InkSurfaces.MarkerPixel(hit.Front,hit.UV).a);
            Assert.AreEqual(0,app.InkSurfaces.PencilPixel(hit.Front,hit.UV));
            Assert.True(app.StickerPlaced);
            Assert.AreEqual(Lesson.Done,app.Cue);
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
