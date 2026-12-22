using System;
using System.Collections.Generic;
using System.IO;
using Origami.Core.Dice;
using Origami.Runtime.Dice;
using UnityEngine;
using Fx=Origami.Runtime.Cue;

namespace Origami.Runtime.FirstPlayable
{
    public sealed partial class FrogWorkshop
    {
        Func<Journey,bool> saveChapter;
        // The chapter owns these textures. Only legacy profiles lack their own saved cutout.
        internal Func<Kind,Texture2D> HeroPortrait;
        Texture2D ProfileImage=>SelectedPiece?.LegacyHero==true?HeroPortrait?.Invoke(SelectedPiece.Scheme.Kind):profileCutout;
        string legacyPortrait,waitingName;
        internal bool Joining {get;private set;}
        bool RetryPiece=>firstPiece!=null||waitingName!=null;
        bool NewMember=>chapter!=null&&(legacyPortrait==null||!chapter.party.Exists(f=>f.kind==active.Kind));
        SavedOrigami editing;
        int missingWorks;
        Sticker parked;
        List<SavedOrigami> LoadBook()=>chapter==null?SavedOrigami.Load(JournalPath):
            SavedOrigami.Album(JournalPath,chapter,legacyPortrait,out missingWorks);

        int NextNumber()
        {
            int highest=0;
            if(chapter!=null)
            {
                foreach(var work in chapter.works)highest=Math.Max(highest,work.number);
            }
            else if(entries.Count>0)highest=entries[0].Number;
            return checked(highest+1);
        }
        Journey Draft()=>ChapterSave.Decode(JsonUtility.ToJson(chapter));

        // The small journey file is the commit point. Until it changes, even
        // the backup and an interrupted save refer to the previous artwork.
        SavedOrigami SavePiece(string name,int number,bool link)
        {
            var front=faceFront.GetVector("_Stamp");
            var back=faceBack.GetVector("_Stamp");
            var axes=(front.z>0?faceFront:faceBack).GetVector("_Axes");
            if(chapter==null)
                return SavedOrigami.Save(JournalPath,number,active,ink,front,back,axes,Photograph(),name,
                    editing?.PendingReward,editing);

            var next=Draft();
            var work=new Work {number=number,kind=active.Kind,edition=Guid.NewGuid().ToString("N"),
                paper=ink.Stock,stickers=ink.Stickers};
            if(!next.SaveWork(work)||link&&!next.LinkWork(number,name))
                throw new InvalidDataException("Проверь, свободны ли наклейки.");
            var hero=next.Owner(number);
            if(link&&NewMember)
            {
                next.ReturnToBoard();
                next.report=name+(hero.active?" теперь в отряде.":" ждёт в резерве.");
                if(active.Kind==Kind.Turtle)next.report+=" Письмо с Копиркой и Красной нитью в «Моих оригами».";
            }
            var portrait=Photograph();
            var image=Cutout();
            SavedOrigami saved;
            try
            {
                saved=SavedOrigami.Save(JournalPath,number,active,ink,front,back,axes,portrait,name,
                    edition:work,cutout:image.GetRawTextureData(),linked:hero!=null);
            }
            finally {Destroy(image);}
            if(!saveChapter(next))
            {
                saved.Delete();
                throw new IOException("Партия осталась без изменений.");
            }
            chapter=next;
            return saved;
        }

        internal bool CommitNamedPiece()
        {
            try
            {
                firstPiece=SavePiece(waitingName,nextNumber,true);
                return true;
            }
            catch(Exception e){JournalError(e);return false;}
        }

        Action<bool> restoreDesk;

        void EditPiece()
        {
            var piece=SelectedPiece;
            PaperInk loaded;
            try {loaded=piece.ReadPaper();}
            catch(Exception e){JournalError(e);return;}

            // A notebook may cover an unfinished sheet. Park its materials and
            // undo history while the selected, independently loaded copy is open.
            var oldInk=ink;var oldFront=faceFront;var oldBack=faceBack;
            parked=chapter!=null&&started?ink.Stickers&chapter.AvailableFor(0):Sticker.None;
            var oldView=viewRotation;bool wasReversed=reversed;
            float oldZoom=Zoom;
            var oldActive=active;var oldCue=Cue;
            int oldStep=step,oldStage=oldestStage;
            var oldEdits=edits.ToArray();
            bool wasStarted=started,wasPreview=Preview,wasVisible=sheet.gameObject.activeSelf,hadStamp=stickerPlaced;
            var position=deskCamera.transform.position;var rotation=deskCamera.transform.rotation;
            restoreDesk=closing=>
            {
                if(closing){oldInk.Dispose();Destroy(oldFront);Destroy(oldBack);return;}
                SetHeldProp(null);
                tool=PaperInk.Tool.Fold;
                CancelGesture();
                ClearControls();
                ink.Dispose();Destroy(faceFront);Destroy(faceBack);
                ink=oldInk;faceFront=oldFront;faceBack=oldBack;
                active=oldActive;started=wasStarted;Cue=oldCue;stickerPlaced=hadStamp;
                edits.Clear();edits.AddRange(oldEdits);oldestStage=oldStage;
                parked=Sticker.None;
                viewRotation=oldView;reversed=wasReversed;
                Zoom=requestedZoom=oldZoom;
                if(wasPreview)PreviewFrog();else RestoreStep(oldStep);
                sheet.gameObject.SetActive(wasVisible);
                deskCamera.transform.SetPositionAndRotation(position,rotation);
                ApplyLens();
            };
            CloseNotebook();
            noticeUntil=0;
            ink=null;faceFront=faceBack=null;
            editing=piece;active=piece.Scheme;
            NewInk(loaded);
            stickerPlaced=piece.Foil;
            if(stickerPlaced)
            {
                var mat=piece.Front.z>0?faceFront:faceBack;
                mat.SetTexture("_Foil",foil);mat.SetVector("_Axes",piece.Axes);
                mat.SetVector("_Stamp",piece.Front.z>0?piece.Front:piece.Back);
            }
            ClearControls();
            started=true;Cue=Lesson.None;menu=Menu.None;
            sheet.gameObject.SetActive(true);
            RestoreStep(sequence.Count);
            oldestStage=step;
            fly=finishCameraTime=1;
            Zoom=requestedZoom=1;
            deskCamera.transform.SetPositionAndRotation(DetailPosition,DetailRotation);
            ApplyLens();
            focus=default;
        }

        void EndEditing(bool save)
        {
            if(editing==null)return;
            int number=editing.Number;
            if(save)
            {
                if(tool!=PaperInk.Tool.Fold)ReturnTool();
                if(editing.LegacyHero)number=NextNumber();
                try {SavePiece(editing.Name,number,editing.LegacyHero);}
                catch(Exception e){JournalError(e);return;}
            }
            menu=Menu.None;
            restoreDesk(false);
            restoreDesk=null;
            editing=null;
            if(save)
            {
                try {entries=LoadBook();}
                catch(Exception e){JournalError(e);return;}
                selected=entries.FindIndex(entry=>entry.Number==number);
            }
            journal=true;
            overlayKeyFrame=Time.frameCount;
            noticeUntil=0;
            SelectPiece(selected);
            focus=EditButton;
            Sound(save?Fx.Equip:Fx.Page);
        }

        internal Texture2D Cutout()
        {
            var cam=deskCamera;
            if (!cam) throw new System.IO.InvalidDataException("Нет изображения фигурки.");
            var meshes = PaperTransform.GetComponentsInChildren<MeshRenderer>();
            if (meshes.Length == 0) throw new System.IO.InvalidDataException("Нет изображения фигурки.");
            var bounds = meshes[0].bounds;
            foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
            var snap = new GameObject("Оттиск").AddComponent<Camera>();
            snap.CopyFrom(cam);
            snap.enabled = false;
            snap.transform.rotation = cam.transform.rotation;
            snap.transform.position = bounds.center - snap.transform.forward * .65f;
            snap.orthographic = true;
            snap.orthographicSize = bounds.extents.magnitude * .98f;
            snap.aspect = 1;
            snap.cullingMask = 1 << meshes[0].gameObject.layer;
            snap.clearFlags = CameraClearFlags.SolidColor;
            snap.backgroundColor = Color.clear;
            snap.allowHDR = false;
            snap.nearClipPlane = .01f;
            snap.farClipPlane = 2;
            var rt = RenderTexture.GetTemporary(384,384,24,RenderTextureFormat.ARGB32);
            var prev = RenderTexture.active;
            Texture2D tex=null;
            try
            {
                snap.targetTexture = rt;
                snap.Render();
                RenderTexture.active = rt;
                tex = new Texture2D(384,384,TextureFormat.RGBA32,false);
                tex.ReadPixels(new Rect(0,0,384,384),0,0);
                tex.Apply();
                return tex;
            }
            catch {if(tex)Destroy(tex);throw;}
            finally
            {
                RenderTexture.active=prev;
                snap.targetTexture=null;
                RenderTexture.ReleaseTemporary(rt);
                Destroy(snap.gameObject);
            }
        }
    }
}
