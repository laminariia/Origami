using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Dice;
using Origami.Runtime.Dice;
using Origami.Runtime.FirstPlayable;
using UnityEngine;
using UnityEngine.TestTools;

namespace Origami.PlayTests
{
    public sealed partial class ChapterPlayTests
    {
        static float DeskScale=>Mathf.Min(Screen.safeArea.width/1050f,Screen.safeArea.height/710f);
        static float DeskW=>Screen.safeArea.width/DeskScale;
        static float DeskH=>Screen.safeArea.height/DeskScale;
        static void Tap(FrogWorkshop desk,float x,float y)=>DeskClick(desk,DeskW-x,y);

        static void DragBadge(FrogWorkshop desk,int row)
        {
            var a=Screen.safeArea;
            var at=new Vector2(a.xMin+100*DeskScale,a.yMax-(286+61*row)*DeskScale);
            desk.HandlePointerFrame(at,true,true);
            Assert.True(desk.StickerDragging);
            var camera=Camera.allCameras.First(cam=>cam.gameObject.scene==desk.gameObject.scene);
            for(int radius=0;radius<a.width/4;radius+=10)
                for(int i=0;i<8;i++)
                {
                    var screen=a.center+new Vector2(Mathf.Sin(i*.785f),Mathf.Cos(i*.785f))*radius;
                    if(!desk.TryPickPaper(camera.ScreenPointToRay(screen),out var hit)||hit.Edge)continue;
                    desk.HandlePointerFrame(screen,false,false);
                    Assert.False(desk.StickerDragging);
                    return;
                }
            Assert.Fail("Нет видимой грани для наклейки");
        }

        [UnityTest]
        public IEnumerator ReturningThroughTheMenuDoesNotAnnounceOrGrantStartingShieldsTwice()
        {
            var run=new Journey(1){tabletop=true,space=1};
            run.party[0].paper=PaperStock.Corrugated;
            Reset(run);Click("Enter");
            yield return new WaitForSecondsRealtime(1.7f);
            StringAssert.Contains("Гофра",Get<string>("paperNotice"));
            Assert.AreEqual(2,run.battle.heroes[0].shield);
            Click("Pause");Click("Title");
            Assert.True(Get<bool>("title"));
            Click("Load");
            Assert.False(Get<bool>("title"));
            Assert.IsNull(Get<string>("paperNotice"));
            Assert.AreEqual(2,run.battle.heroes[0].shield);
        }

        [UnityTest]
        public IEnumerator BothFacesAndLayerGripSurviveUndoAndReopeningInReserve()
        {
            var j=new Journey(7){tabletop=true,crowns=1,stage=3,space=11};
            j.party.Add(new Figure(Kind.Turtle));
            j.OpenTurtleLetter();
            Reset(j);
            var a=new Vector2(.31f,.57f);
            var b=new Vector2(.65f,.43f);
            void Check(PaperInk ink)
            {
                var front=ink.MarkerPixel(true,a);
                var back=ink.MarkerPixel(false,b);
                Assert.True(front.g>front.r&&front.a>0);
                Assert.True(back.r>back.g&&back.a>0);
                Assert.Zero(ink.MarkerPixel(true,b).a);
                Assert.Zero(ink.MarkerPixel(false,a).a);
            }
            foreach(var template in new[]{WorkshopTemplates.Crane,WorkshopTemplates.Lion})
            {
                Click("Scheme",(int)template.Kind);
                yield return WaitForTransition();
                var desk=Get<FrogWorkshop>("workshop");
                yield return new WaitForSecondsRealtime(.8f);
                var ink=desk.InkSurfaces;
                ink.Stroke(true,a,a,PaperInk.Tool.Marker,Color.cyan);
                desk.Flip();
                yield return new WaitForSecondsRealtime(.65f);
                Assert.True(desk.TryGetFoldGuide(Screen.width,Screen.height,out var back)&&back.IsReverse);
                ink.Stroke(false,b,b,PaperInk.Tool.Marker,Color.magenta);
                desk.Flip();
                yield return new WaitForSecondsRealtime(.65f);
                int grips=0;
                for(int step=0;step<template.Folds.Count;step++)
                {
                    Assert.AreEqual(step,desk.StepIndex);
                    Check(ink);
                    float limit=Time.realtimeSinceStartup+2;
                    while(desk.IsViewMoving&&Time.realtimeSinceStartup<limit)yield return null;
                    Assert.True(desk.TryGetFoldGuide(Screen.width,Screen.height,out var guide),
                        $"{template.Title}, шаг {step+1}, камера в движении {desk.IsViewMoving}");
                    if(template.Kind==Kind.Lion&&step==template.Folds.Count-1)
                    {
                        // Extra hidden plies must neither darken the ghost nor draw internal seams.
                        var one=new Color32[Screen.width*Screen.height];
                        var two=new Color32[one.Length];
                        desk.CompositeFoldGuide(one,Screen.width,Screen.height);
                        Assert.IsNotEmpty(guide.GhostPanels);
                        guide.GhostPanels.AddRange(guide.GhostPanels.ToArray());
                        desk.CompositeFoldGuide(two,Screen.width,Screen.height);
                        Assert.True(one.SequenceEqual(two),"Пачка слоёв должна давать один контур");
                    }
                    if(guide.GripPanels==null){desk.CommitCurrentStepImmediately();continue;}
                    grips++;
                    yield return new WaitForSecondsRealtime(.45f);
                    Assert.True(desk.TryGetFoldGuide(Screen.width,Screen.height,out guide));
                    Assert.IsNotEmpty(guide.GripPanels);
                    Vector2 ScreenPoint(Vector2 point)=>new Vector2(point.x,Screen.height-point.y);
                    desk.HandlePointerFrame(ScreenPoint(guide.Target),true,true);
                    Assert.False(desk.IsDragging);
                    desk.HandlePointerFrame(ScreenPoint(guide.Target),false,false);
                    var from=ScreenPoint(guide.Start);
                    var to=ScreenPoint(guide.Target);
                    foreach(int x in new[]{-28,0,28})
                    foreach(int y in new[]{-28,0,28})
                    {
                        var test=from+new Vector2(x,y);
                        if(Vector2.Distance(test,to)<=18)continue;
                        desk.HandlePointerFrame(test,true,true);
                        Assert.True(desk.IsDragging,$"{template.Title} {step+1} {x}/{y}");
                        desk.CancelGesture();
                        desk.HandlePointerFrame(test,false,false);
                    }
                    desk.HandlePointerFrame(from,true,true);
                    Assert.True(desk.IsDragging);
                    desk.HandlePointerFrame(from-(to-from)*.42f,false,false);
                    Assert.AreEqual(step,desk.StepIndex);
                    for(int attempt=0;attempt<2;attempt++)
                    {
                        desk.HandlePointerFrame(from+Vector2.right*18,true,true);
                        Assert.True(desk.IsDragging);
                        desk.HandlePointerFrame(to,false,true);
                        desk.HandlePointerFrame(to,false,false);
                        yield return new WaitForSecondsRealtime(.42f);
                        Assert.AreEqual(step+1,desk.StepIndex);
                        Check(desk.InkSurfaces);
                        if(attempt==0){desk.UndoStep();Assert.AreEqual(step,desk.StepIndex);}
                    }
                }
                Assert.GreaterOrEqual(grips,template.Kind==Kind.Crane?1:2);
                Assert.True(desk.Finished);
                yield return new WaitForSecondsRealtime(.7f);
                Tap(desk,DeskW/2,DeskH-48);
                desk.DraftName=template.Kind==Kind.Crane?"Ветер":"Янтарь";
                Tap(desk,DeskW/2-118,DeskH/2+94);
                yield return WaitForTransition();
            }
            var saved=new ChapterSave(path).Load();
            Assert.AreEqual(4,saved.party.Count);
            Assert.False(saved.party[3].active);
            Reset(saved);Click("Desk");
            yield return WaitForTransition();
            var album=Get<FrogWorkshop>("workshop");
            Tap(album,110,104);
            for(int i=0;i<2;i++)
            {
                Tap(album,DeskW/2-367+118*i,DeskH/2-157);
                Assert.AreEqual(i==0?Kind.Lion:Kind.Crane,album.SelectedPiece.Scheme.Kind);
                Tap(album,DeskW/2+229,DeskH/2+166);
                Assert.True(album.Finished);
                Check(album.InkSurfaces);
                album.InkSurfaces.Stroke(true,a,a,PaperInk.Tool.Eraser);
                album.InkSurfaces.SetStock(PaperStock.Corrugated);
                Tap(album,DeskW/2,DeskH-48);
                Assert.True(album.NotebookOpen);
                using var paper=album.SelectedPiece.ReadPaper();
                Assert.AreEqual(PaperStock.Corrugated,paper.Stock);
                Assert.Zero(paper.MarkerPixel(true,a).a);
                Assert.Greater(paper.MarkerPixel(false,b).a,0);
            }
            saved=new ChapterSave(path).Load();
            Assert.False(saved.party[3].active);
            Assert.AreEqual(PaperStock.Corrugated,saved.party[2].paper);
            Assert.AreEqual(PaperStock.Corrugated,saved.party[3].paper);
        }

        [UnityTest]
        public IEnumerator MissingFileDoesNotHideLegacySheetsAndOneSealCanMoveBetweenHeroes()
        {
            var j=new Journey(44){tabletop=true,stage=1,space=1,collected=Sticker.Seal};
            j.party.Add(new Figure(Kind.Turtle));
            j.OpenTurtleLetter();
            Assert.True(j.SaveWork(new Work{number=7,kind=Kind.Frog,edition=Guid.NewGuid().ToString("N")}));
            var at=new Vector2(.51f,.27f);
            using(var paper=new PaperInk())
            {
                paper.Stroke(false,at,at,PaperInk.Tool.Marker);
                paper.Apply();
                var sheet=paper.Texture(true).GetRawTextureData().Concat(paper.Texture(false).GetRawTextureData()).ToArray();
                File.WriteAllBytes(path+".rgba.sheet",sheet);
                File.WriteAllBytes(path+".rgba.turtle.sheet",sheet);
            }
            File.WriteAllBytes(path+".rgba",new byte[384*384*4]);
            Reset(j);
            Call("ReadPortrait");
            Click("Desk");
            yield return WaitForTransition();
            var desk=Get<FrogWorkshop>("workshop");
            Tap(desk,110,104);
            Assert.AreEqual(2,desk.PieceCount);
            var image=typeof(FrogWorkshop).GetProperty("ProfileImage",Private);
            Assert.NotNull(Get<Texture2D>("madeFrog"));
            Assert.AreSame(Get<Texture2D>("madeFrog"),image.GetValue(desk));
            void Edit()=>Tap(desk,DeskW/2+229,DeskH/2+166);
            void Save()=>Tap(desk,DeskW/2,DeskH-48);
            void Stickers(){Tap(desk,112,95);Tap(desk,239,227);}
            void Choose(int n)=>Tap(desk,DeskW/2-367+118*n,DeskH/2-157);
            Edit();
            Assert.Greater(desk.InkSurfaces.MarkerPixel(false,at).a,0);
            Stickers();DragBadge(desk,3);Save();
            Assert.AreEqual(8,desk.SelectedPiece.Number);
            Assert.AreEqual(Sticker.Seal,Get<Journey>("run").party[0].stickers);
            Choose(1);
            Assert.IsNull(image.GetValue(desk),"An automatic turtle cannot inherit a stray portrait");
            Edit();
            Assert.False(desk.InkSurfaces.HasInk,"An automatic turtle cannot inherit a stray old sheet");
            Stickers();Tap(desk,100,469);
            Assert.False(desk.StickerDragging);
            Assert.AreEqual(Sticker.None,desk.InkSurfaces.Stickers);
            DeskClick(desk,110,141);
            Choose(0);Edit();Stickers();Tap(desk,280,469);
            Assert.AreEqual(Sticker.None,desk.InkSurfaces.Stickers);
            Save();
            Assert.AreEqual(Sticker.Seal,Get<Journey>("run").AvailableFor(0)&Sticker.Seal);
            Choose(1);Edit();Stickers();DragBadge(desk,3);Save();
            Assert.AreEqual(9,desk.SelectedPiece.Number);
            var saved=new ChapterSave(path).Load();
            Assert.True(saved.ValidWorks());
            Assert.AreEqual(3,saved.works.Count);
            Assert.AreEqual(Sticker.None,saved.party[0].stickers);
            Assert.AreEqual(Sticker.Seal,saved.party[1].stickers);
            Assert.AreEqual(1,saved.works.Count(w=>w.stickers==Sticker.Seal));
            Choose(1);
            using(var paper=desk.SelectedPiece.ReadPaper())
                Assert.Greater(paper.MarkerPixel(false,at).a,0);
        }

        [UnityTest]
        public IEnumerator ReplacingALegacyFrogKeepsItsOldDrawingInTheAlbum()
        {
            var j=new Journey(44){tabletop=true,stage=1,space=1};
            j.party[0].TryName("Листик");
            var point=new Vector2(.27f,.64f);
            using(var paper=new PaperInk())
            {
                paper.Stroke(false,point,point,PaperInk.Tool.Marker);
                paper.Apply();
                File.WriteAllBytes(path+".rgba.sheet",
                    paper.Texture(true).GetRawTextureData().Concat(paper.Texture(false).GetRawTextureData()).ToArray());
            }
            Reset(j);
            Click("Desk");
            yield return WaitForTransition();
            var desk=Get<FrogWorkshop>("workshop");
            desk.StartFrog();
            while(!desk.Finished)desk.CommitCurrentStepImmediately();
            yield return new WaitForSecondsRealtime(.8f);
            Tap(desk,DeskW/2,DeskH-48);
            desk.DraftName="Трава";
            Tap(desk,DeskW/2-118,DeskH/2+94);
            Assert.AreEqual(2,desk.PieceCount);
            void Swap()=>Tap(desk,DeskW/2+148,DeskH/2+222);
            void Second()=>Tap(desk,DeskW/2-249,DeskH/2-157);
            Swap();
            Assert.Zero(Get<Journey>("run").party[0].work);
            Second();
            Assert.AreEqual("Листик",desk.SelectedPiece.Name);
            Tap(desk,DeskW/2+229,DeskH/2+166);
            Tap(desk,DeskW/2,DeskH-48);
            Assert.AreEqual(2,Get<Journey>("run").party[0].work);
            Second();
            Swap();
            var saved=new ChapterSave(path).Load();
            Assert.AreEqual(1,saved.party.Single().work);
            Assert.AreEqual("Трава",saved.party[0].Name);
            Tap(desk,DeskW/2-367,DeskH/2-157);
            using(var paper=desk.SelectedPiece.ReadPaper())
                Assert.Greater(paper.MarkerPixel(false,point).a,0);
        }

        [UnityTest]
        public IEnumerator UnfinishedSheetKeepsItsStickerWhenOpeningAnotherWork()
        {
            var j=new Journey(9){tabletop=true,stage=1,space=1,collected=Sticker.Seal};
            Reset(j);Click("Turtle");
            yield return WaitForTransition();
            var desk=Get<FrogWorkshop>("workshop");
            while(!desk.Finished)desk.CommitCurrentStepImmediately();
            yield return new WaitForSecondsRealtime(.8f);
            Tap(desk,112,95);Tap(desk,239,227);DragBadge(desk,3);
            Tap(desk,110,159);
            Assert.True(desk.NotebookOpen);
            Tap(desk,DeskW/2+229,DeskH/2+166);
            Tap(desk,112,95);Tap(desk,239,227);Tap(desk,100,469);
            Assert.False(desk.StickerDragging);
            Assert.AreEqual(Sticker.None,desk.InkSurfaces.Stickers);
            DeskClick(desk,110,141);
            Tap(desk,DeskW/2+356,DeskH/2-313);
            Assert.True(desk.Finished);
            Assert.AreEqual(Sticker.Seal,desk.InkSurfaces.Stickers);
            Tap(desk,DeskW/2,DeskH-48);
            desk.DraftName="Капля";
            Tap(desk,DeskW/2-118,DeskH/2+94);
            yield return WaitForTransition();
            var saved=new ChapterSave(path).Load();
            Assert.AreEqual(Sticker.Seal,saved.party[1].stickers);
            Assert.AreEqual(Sticker.None,saved.party[0].stickers);
        }

        [UnityTest]
        public IEnumerator SameNameEditsOnlyLinkedDrawingAfterCancelWriteFailureAndRestart()
        {
            var initial=new Journey(44){tabletop=true,stage=1,space=1,collected=Sticker.Seal};
            initial.party[0].TryName("Роса");
            initial.party[0].Gain(6);
            initial.party[0].At(0).plus=true;
            Reset(initial);
            Click("Desk");
            yield return WaitForTransition();
            var desk=Get<FrogWorkshop>("workshop");
            desk.StartFrog();
            while(!desk.Finished)desk.CommitCurrentStepImmediately();
            yield return new WaitForSecondsRealtime(.8f);
            var a=new Vector2(.27f,.64f);
            var b=new Vector2(.78f,.21f);
            var c=new Vector2(.43f,.50f);
            void Name()
            {
                Tap(desk,DeskW/2,DeskH-48);
                Assert.True(desk.Naming);
                desk.DraftName="Роса";
                Tap(desk,DeskW/2-118,DeskH/2+94);
                Assert.True(desk.NotebookOpen);
            }
            desk.InkSurfaces.Stroke(true,a,a,PaperInk.Tool.Marker);
            desk.InkSurfaces.Stroke(false,b,b,PaperInk.Tool.Pencil);
            Name();
            Assert.AreEqual(1,desk.SelectedPiece.Number);
            Tap(desk,DeskW/2+148,DeskH/2+222);
            Assert.AreEqual(1,Get<Journey>("run").party[0].work);
            Tap(desk,DeskW/2+356,DeskH/2-313);
            desk.InkSurfaces.Stroke(true,c,c,PaperInk.Tool.Marker);
            Name();
            Assert.AreEqual(2,desk.PieceCount);
            Assert.AreEqual(2,desk.SelectedPiece.Number);
            using(var paper=desk.SelectedPiece.ReadPaper())
                Assert.Greater(paper.MarkerPixel(true,c).a,0);
            Tap(desk,DeskW/2+356,DeskH/2-313);
            DeskClick(desk,113,141);DeskClick(desk,113,141);
            yield return WaitForTransition();

            var file=Get<ChapterSave>("file");
            var run=file.Load();
            Assert.AreEqual(1,run.party.Count);
            Assert.True(run.RollTravel(6)&&run.Land(7)&&run.Enter());
            var battle=run.battle;
            Assert.True(battle.End());
            int start=battle.heroes[0].hp;
            for(int n=0;n<10&&battle.heroes[0].hp==start;n++)
            {
                var move=Tactics.Choose(battle);
                if(move.HasValue)battle.Play(move.Value);
                else battle.End();
            }
            Assert.Less(battle.heroes[0].hp,start,"Enemy must hit the linked frog");
            foreach(var foe in battle.foes)foe.hp=0;
            Assert.True(run.Finish()&&run.ReturnToBoard());
            int hp=run.party[0].hp;
            Assert.Less(hp,run.party[0].max);
            var oldHero=JsonUtility.ToJson(run.party[0]);
            string oldId=run.works[0].edition,other=run.works[1].edition;
            var otherBytes=File.ReadAllBytes(Path.Combine(path+".journal",other+".fold"));
            Reset(run);
            Call("Save");file.Flush();
            var before=File.ReadAllText(path);
            Call("ReadPortrait");
            byte[] oldCutout=Get<Texture2D>("madeFrog").GetRawTextureData();
            Click("Desk");
            yield return WaitForTransition();
            desk=Get<FrogWorkshop>("workshop");
            Tap(desk,110,104);
            Assert.AreEqual(2,desk.PieceCount);
            Tap(desk,DeskW/2-249,DeskH/2-157);
            Assert.AreEqual(1,desk.SelectedPiece.Number);
            byte[] oldPhoto=desk.Portrait.GetRawTextureData();
            var profile=typeof(FrogWorkshop).GetField("profileCutout",Private);
            byte[] ProfilePixels()=>((Texture2D)profile.GetValue(desk)).GetRawTextureData();
            Assert.True(ProfilePixels().Take(oldCutout.Length).SequenceEqual(oldCutout));
            Tap(desk,DeskW/2-104,DeskH/2+263);
            Assert.AreEqual(2,desk.SelectedPiece.Number);
            int startOfSecond=otherBytes.Length-oldCutout.Length-SavedOrigami.Width*SavedOrigami.Height*3;
            var second=otherBytes.Skip(startOfSecond).Take(oldCutout.Length);
            Assert.True(ProfilePixels().Take(oldCutout.Length).SequenceEqual(second));
            Tap(desk,DeskW/2-398,DeskH/2+263);
            Assert.AreEqual(1,desk.SelectedPiece.Number);
            Assert.True(ProfilePixels().Take(oldCutout.Length).SequenceEqual(oldCutout));
            void Modify()
            {
                Tap(desk,DeskW/2+229,DeskH/2+166);
                Assert.True(desk.Finished&&!desk.NotebookOpen);
                Assert.Greater(desk.InkSurfaces.MarkerPixel(true,a).a,0);
                Assert.Greater(desk.InkSurfaces.PencilPixel(false,b),0);
                Assert.Zero(desk.InkSurfaces.MarkerPixel(true,c).a);
                desk.UndoStep();
                Assert.True(desk.Finished);
                Tap(desk,112,95);Tap(desk,105,408);
                Assert.AreEqual(PaperStock.Corrugated,desk.InkSurfaces.Stock);
                Tap(desk,239,227);
                DragBadge(desk,3);
                Assert.AreEqual(Sticker.Seal,desk.InkSurfaces.Stickers);
            }
            Modify();
            DeskClick(desk,110,141);
            Assert.True(desk.NotebookOpen);
            Assert.AreEqual(before,File.ReadAllText(path));
            Assert.AreEqual(oldHero,JsonUtility.ToJson(Get<Journey>("run").party[0]));
            Assert.AreEqual(Sticker.Seal,Get<Journey>("run").AvailableFor(2));
            CollectionAssert.AreEqual(oldPhoto,desk.Portrait.GetRawTextureData());
            Modify();
            Directory.CreateDirectory(path+".tmp");
            try
            {
                Tap(desk,DeskW/2,DeskH-48);
                Assert.False(desk.NotebookOpen);
                Assert.AreEqual(Sticker.Seal,desk.InkSurfaces.Stickers);
                Assert.AreEqual(before,File.ReadAllText(path));
                Assert.AreEqual(oldId,Get<Journey>("run").works[0].edition);
                Assert.AreEqual(oldHero,JsonUtility.ToJson(Get<Journey>("run").party[0]));
                Assert.AreEqual(Sticker.Seal,Get<Journey>("run").AvailableFor(2));
                CollectionAssert.AreEqual(oldCutout,Get<Texture2D>("madeFrog").GetRawTextureData());
                Assert.AreEqual(2,Directory.GetFiles(path+".journal","*.fold").Length);
            }
            finally {Directory.Delete(path+".tmp");}
            Tap(desk,DeskW/2,DeskH-48);
            Assert.True(desk.NotebookOpen);
            Assert.AreEqual(1,desk.SelectedPiece.Number);
            CollectionAssert.AreNotEqual(oldPhoto,desk.Portrait.GetRawTextureData());
            using(var paper=desk.SelectedPiece.ReadPaper())
            {
                Assert.Greater(paper.MarkerPixel(true,a).a,0);
                Assert.Greater(paper.PencilPixel(false,b),0);
                Assert.Zero(paper.MarkerPixel(true,c).a);
                Assert.AreEqual(Sticker.Seal,paper.Stickers);
            }
            Tap(desk,DeskW/2+356,DeskH/2-313);
            DeskClick(desk,110,39);
            yield return WaitForTransition();
            var after=new ChapterSave(path).Load();
            Assert.AreEqual(2,after.works.Count);
            Assert.AreNotEqual(oldId,after.works[0].edition);
            Assert.AreEqual(other,after.works[1].edition);
            CollectionAssert.AreEqual(otherBytes,File.ReadAllBytes(Path.Combine(path+".journal",other+".fold")));
            Assert.AreEqual(0,(int)after.AvailableFor(2));
            var updated=after.party[0];
            Assert.AreEqual(hp,updated.hp);
            Assert.AreEqual(1,updated.work);
            Assert.AreEqual(Sticker.Seal,updated.stickers);
            Assert.AreEqual(PaperStock.Corrugated,updated.paper);
            var expected=run.party[0];
            expected.stickers=Sticker.Seal;
            expected.paper=PaperStock.Corrugated;
            Assert.AreEqual(JsonUtility.ToJson(expected),JsonUtility.ToJson(updated));
            Reset(after);Call("ReadPortrait");
            CollectionAssert.AreNotEqual(oldCutout,Get<Texture2D>("madeFrog").GetRawTextureData());
            Assert.True(after.RollTravel(4)&&after.Land(11));
            Click("Enter");
            yield return new WaitForSecondsRealtime(1.7f);
            Assert.AreEqual(Sticker.Seal,after.battle.heroes[0].stickers);
            Assert.AreEqual(2,after.battle.heroes[0].shield);
            Assert.AreEqual(hp,after.battle.heroes[0].hp);
            Assert.True(Get<Transform[]>("actors")[0].Find("Лист из мастерской"));
        }
    }
}
