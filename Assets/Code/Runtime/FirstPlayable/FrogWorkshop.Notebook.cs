using Fx = Origami.Runtime.Cue;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Tool=Origami.Runtime.FirstPlayable.PaperInk.Tool;

namespace Origami.Runtime.FirstPlayable
{
    public sealed partial class FrogWorkshop
    {
        [SerializeField] bool reduceJournalMotion;
        List<SavedOrigami> entries=new();
        int selected=-1,firstRow;
        bool journal,deletePrompt,leaving,dragRail,openedBySave;
        float selectedAt,noticeUntil;
        string notice;
        Texture2D portraitTexture,profileCutout;
        readonly Texture2D[] prints=new Texture2D[Columns*VisibleRows];
        readonly SavedOrigami[] printed=new SavedOrigami[Columns*VisibleRows];
        public bool NotebookOpen=>journal;
        public bool ConfirmingDelete=>deletePrompt;
        public SavedOrigami SelectedPiece=>selected<0?null:entries[selected];
        public int PieceCount=>entries.Count;
        public int FirstVisiblePiece=>firstRow;
        public Texture2D Portrait=>portraitTexture;
        public static string NotebookFolder=>Path.Combine(Application.persistentDataPath,
            Application.isBatchMode?"TestJournal": "Journal");
        string journalTestPath;
#if UNITY_EDITOR
        public string JournalTestPath
        {
            get=>journalTestPath;
            set {journalTestPath=value; RestoreAward();}
        }
#endif
        string JournalPath=>journalTestPath??DefaultPath;
        string DefaultPath=>previewVisit?Path.Combine(Application.temporaryCachePath,"PreviewJournal"):NotebookFolder;

        bool CanSave=>Finished&&CanAdjustView&&!journal&&!naming;
        bool naming,submitting,selectName;
        int nextNumber;
        string originalName,editedName;
        SavedOrigami firstPiece;
        public string FirstHeroName=>firstPiece?.InSquad==true?firstPiece.Name:null;
        bool ValidHeroName=>!string.IsNullOrWhiteSpace(editedName)&&Origami.Core.Dice.Figure.ValidName(editedName.Trim(' '));
        public bool Naming=>naming;
        public string DraftName
        {
            get=>editedName;
            set {if(naming)editedName=value??string.Empty;}
        }
        int overlayKeyFrame=-1;
        KeyCode pendingOverlayKey;
        bool pendingShift;

        internal void ShowCollection()=>OpenNotebook(false);

        void OpenNotebook(bool save)
        {
            if(ClaimOpen||naming||journal||(save&&!CanSave))return;
            StopMotion();
            if(tool!=Tool.Fold)ReturnTool();
            try
            {
                entries=LoadBook();
                menu=Menu.None;
                if(save)
                {
                    nextNumber=NextNumber();
                    originalName=editedName=firstOrigami?active.Title:SavedOrigami.DefaultName(nextNumber);
                    saveFailed=false;
                    saveReminder=false;
                    naming=selectName=true;
                    overlayKeyFrame=Time.frameCount;
                    pendingOverlayKey=KeyCode.None;
                    focus=NameBox;
                    Sound(Fx.Tap);
                    return;
                }
                ShowEntries(false);
            }
            catch(Exception e){JournalError(e);}
        }

        void SubmitName(bool useDefault)
        {
            if(!naming||submitting)return;
            if(firstOrigami&&useDefault){CloseNaming();return;}
            if(firstOrigami&&!ValidHeroName){focus=NameBox;Sound(Fx.Reject);return;}
            if(chapter!=null&&(ink.Stickers&~chapter.AvailableFor(0))!=0)
            {
                CloseNaming();
                notice="Эта наклейка уже на другой работе. Сними её в «Украшениях».";
                noticeUntil=Time.unscaledTime+5;
                return;
            }
            submitting=true;
            try
            {
                if(chapter!=null)
                {
                    waitingName=editedName.Trim(' ');
                    if(NewMember)
                    {
                        CloseNaming();
                        LeaveWorkshop(addPiece:true);
                    }
                    else
                    {
                        SavePiece(waitingName,nextNumber,false);
                        CloseNaming();
                        entries=LoadBook();
                        ShowEntries(true);
                    }
                    return;
                }
                var front=faceFront.GetVector("_Stamp");
                var back=faceBack.GetVector("_Stamp");
                var axes=(front.z>0?faceFront:faceBack).GetVector("_Axes");
                bool eligible=!firstOrigami&&visitComplete&&!AwardUnlocked;
                var piece=SavedOrigami.Save(JournalPath,nextNumber,active,ink,front,back,axes,
                    Photograph(),useDefault?originalName:editedName,eligible?FirstOrigamiId:null);
                CloseNaming();
                noticeUntil=0;
                entries.Insert(0,piece);
                if(firstOrigami){firstPiece=piece;LeaveWorkshop(addPiece:true);}
                else if(eligible)ShowAward(piece.Name);
                else ShowEntries(true);
            }
            catch(Exception e){JournalError(e);}
            finally{submitting=false;if(!Joining)waitingName=null;}
        }

        void CloseNaming()
        {
            naming=selectName=false;
            GUIUtility.keyboardControl=0;
            focus=SaveButton;
        }

        void ShowEntries(bool saved)
        {
            openedBySave=saved;
            journal=true;
            overlayKeyFrame=Time.frameCount;
            pendingOverlayKey=KeyCode.None;
            firstRow=0;
            SelectPiece(entries.Count==0?-1:0);
            focus=selected<0?CloseBook:BookRow(0);
            Sound(saved?Fx.Equip:Fx.Page);
        }

        void NamingKeys(KeyCode action,bool back)
        {
            if(action==KeyCode.Escape){SubmitName(true);return;}
            if(action==KeyCode.Tab)
            {
                if(focus==NameBox)focus=back?(saveFailed?ReturnToDesk:CancelName):AcceptName;
                else if(focus==AcceptName)focus=back?NameBox:CancelName;
                else if(focus==CancelName)focus=back?AcceptName:(saveFailed?ReturnToDesk:NameBox);
                else focus=back?CancelName:NameBox;
                selectName=focus==NameBox;
                return;
            }
            if(focus==ReturnToDesk)NamingClick(ReturnToDesk.center);
            else SubmitName(focus==CancelName);
        }

        void NamingClick(Vector2 point)
        {
            if(AcceptName.Contains(point))SubmitName(false);
            else if(CancelName.Contains(point))SubmitName(true);
            else if(NameBox.Contains(point))focus=NameBox;
            else if(saveFailed&&ReturnToDesk.Contains(point))CloseNaming();
        }

        // Render just the workbench, at a repeatable framing, before drawing any IMGUI.
        // Preserve the player's chosen side and rotation, even for an underside sticker.
        byte[] Photograph()
        {
            ink.Apply();
            var camera=deskCamera;
            var tr=camera.transform;
            var position=tr.position;var rotation=tr.rotation;
            float lens=camera.fieldOfView;
            var previous=RenderTexture.active;
            const int w=SavedOrigami.Width,h=SavedOrigami.Height;
            var target=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            try
            {
                tr.SetPositionAndRotation(DetailPosition,DetailRotation);
                camera.aspect=w/(float)h;
                float extent=0;
                foreach(var panel in panels)
                    foreach(var vertex in panel.Points)
                    {
                        var v=tr.InverseTransformPoint(panel.transform.TransformPoint(vertex));
                        extent=Mathf.Max(extent,Mathf.Max(Mathf.Abs(v.y),Mathf.Abs(v.x)/camera.aspect)/v.z);
                    }
                camera.fieldOfView=2*Mathf.Atan(extent*1.14f)*Mathf.Rad2Deg;
                RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest{destination=target});
                RenderTexture.active=target;
                EnsurePrint();
                portraitTexture.ReadPixels(new Rect(0,0,w,h),0,0);
                portraitTexture.Apply(false,false);
                return portraitTexture.GetRawTextureData();
            }
            finally
            {
                tr.SetPositionAndRotation(position,rotation);
                camera.ResetAspect();camera.fieldOfView=lens;
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        void EnsurePrint()
        {
            if(!portraitTexture)portraitTexture=new Texture2D(SavedOrigami.Width,SavedOrigami.Height,TextureFormat.RGB24,false);
        }

        static void SetCutout(ref Texture2D texture,SavedOrigami item,Texture2D source=null)
        {
            if(!texture)texture=new Texture2D(384,384,TextureFormat.RGBA32,true);
            if(source)texture.SetPixelData(source.GetPixelData<byte>(0),0);
            else texture.SetPixelData(item.Cutout(),0);
            texture.Apply();
        }

        void LoadVisiblePrints()
        {
            // Keep at most one spread of photos in memory regardless of collection size.
            for(int i=0;i<prints.Length;i++)
            {
                int index=firstRow*Columns+i;
                var entry=index<entries.Count?entries[index]:null;
                if(printed[i]==entry)continue;
                printed[i]=entry;
                if(entry==null||entry.LegacyHero)
                {
                    if(prints[i])Destroy(prints[i]);
                    prints[i]=null;
                    continue;
                }
                try
                {
                    if(prints[i] && (prints[i].format==TextureFormat.RGBA32)!=entry.HasCutout)
                    {
                        Destroy(prints[i]);
                        prints[i]=null;
                    }
                    if(entry.HasCutout)SetCutout(ref prints[i],entry);
                    else
                    {
                        if(!prints[i])prints[i]=new Texture2D(SavedOrigami.Width,SavedOrigami.Height,TextureFormat.RGB24,true);
                        entry.LoadPrint(prints[i]);
                    }
                }
                catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
                {
                    if(prints[i])Destroy(prints[i]);
                    prints[i]=null;
                    JournalError(e);
                }
            }
        }

        void SelectPiece(int index)
        {
            selected=index;
            selectedAt=Time.unscaledTime;
            if(SelectedPiece?.HasCutout!=true&&profileCutout)
            {
                Destroy(profileCutout);
                profileCutout=null;
            }
            if(index<0)
            {
                firstRow=0;
                LoadVisiblePrints();
                if(portraitTexture)Destroy(portraitTexture);
                portraitTexture=null;
                return;
            }
            int row=index/Columns;
            firstRow=Mathf.Clamp(firstRow,Mathf.Max(0,row-VisibleRows+1),Mathf.Min(row,MaxFirst));
            LoadVisiblePrints();
            if(SelectedPiece.LegacyHero)
            {
                if(portraitTexture)Destroy(portraitTexture);
                portraitTexture=null;
                return;
            }
            EnsurePrint();
            // The selected work may scroll off the visible grid. Keep its exact edition.
            try
            {
                SelectedPiece.LoadPrint(portraitTexture);
                if(SelectedPiece.HasCutout)SetCutout(ref profileCutout,SelectedPiece,prints[selected-firstRow*Columns]);
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
            {
                if(profileCutout)Destroy(profileCutout);
                profileCutout=null;
                Destroy(portraitTexture);
                portraitTexture=null;
                JournalError(e);
            }
        }

        void JournalError(Exception error)
        {
            Sound(Fx.Reject);
            Debug.LogWarning("Коллекция: "+error.Message);
            if(naming){saveFailed=true;return;}
            notice="Не удалось обновить коллекцию. Проверь место на диске.";
            noticeUntil=Time.unscaledTime+5;
        }

        void CloseNotebook()
        {
            journal=deletePrompt=dragRail=false;
            Sound(Fx.Page);
            focus=openedBySave?SaveButton:NotebookButton;
            Hover(null);
        }

        bool NeedsOldSheet(SavedOrigami item)=>item.Hero==null&&entries.Exists(other=>
            other.Scheme==item.Scheme&&other.HasLegacyDrawing);

        void JournalClick(Vector2 point)
        {
            if(deletePrompt)
            {
                focus=CancelDelete;
                if(CancelDelete.Contains(point)){deletePrompt=false;focus=Trash;}
                else if(ConfirmDelete.Contains(point))
                {
                    try
                    {
                        if(chapter==null)SelectedPiece.Delete();
                        else
                        {
                            var next=Draft();
                            if(!next.ForgetWork(SelectedPiece.Number)||!saveChapter(next))
                                throw new IOException("Не удалось удалить работу.");
                            chapter=next;
                        }
                    }
                    catch(IOException e){JournalError(e);return;}
                    catch(UnauthorizedAccessException e){JournalError(e);return;}
                    deletePrompt=false;
                    entries.RemoveAt(selected);
                    SelectPiece(Mathf.Min(selected,entries.Count-1));
                    focus=selected<0?CloseBook:BookRow(selected-firstRow*Columns);
                    Sound(Fx.Clear);
                }
                return;
            }
            if(CloseBook.Contains(point)){CloseNotebook();return;}
            if(entries.Count>1 && (Browse(-1).Contains(point)||Browse(1).Contains(point)))
            {
                int delta=Browse(-1).Contains(point)?-1:1;
                SelectPiece((selected+delta+entries.Count)%entries.Count);
                focus=BookRow(selected-firstRow*Columns);
                Sound(Fx.Page);
                return;
            }
            if(MaxFirst>0&&Rail.Contains(point)){dragRail=true;ScrollRail(point);return;}
            for(int i=0;i<prints.Length&&firstRow*Columns+i<entries.Count;i++)
                if(BookRow(i).Contains(point)){SelectPiece(firstRow*Columns+i);focus=BookRow(i);Sound(Fx.Tap);return;}
            if(selected<0)return;
            if(EditButton.Contains(point)){EditPiece();return;}
            if(Trash.Contains(point)&&SelectedPiece.Hero==null){deletePrompt=true;focus=CancelDelete;return;}
            if(!SquadButton.Contains(point)||NeedsOldSheet(SelectedPiece))return;
            try
            {
                if(chapter==null)SelectedPiece.ToggleSquad();
                else
                {
                    var next=Draft();
                    int index=next.party.FindIndex(f=>f.kind==SelectedPiece.Scheme.Kind);
                    bool ok=SelectedPiece.Hero==null?next.LinkWork(SelectedPiece.Number,SelectedPiece.Name):next.Toggle(index);
                    if(!ok){Sound(Fx.Reject);return;}
                    if(!saveChapter(next))throw new IOException("Не удалось сохранить состав.");
                    chapter=next;
                    entries=LoadBook();
                    SelectPiece(selected);
                }
                Sound(Fx.Equip);focus=SquadButton;
            }
            catch(IOException e){JournalError(e);}
            catch(UnauthorizedAccessException e){JournalError(e);}
        }

        void ScrollRail(Vector2 p)
        {
            firstRow=Mathf.RoundToInt(MaxFirst*Mathf.InverseLerp(Rail.y+ThumbHeight/2,Rail.yMax-ThumbHeight/2,p.y));
            LoadVisiblePrints();
            focus=default;
        }

        // Some desktop navigation arrives as native IMGUI events. Merge these
        // with Input System events once per update, outside the render callback.
        void QueueOverlayKey(Event e)
        {
            if(e.type!=EventType.KeyDown)return;
            // Do not let OS key repeat claim a reward while the naming Enter is held.
            if(ClaimOpen&&Keyboard.current!=null){e.Use();return;}
            switch(e.keyCode)
            {
                case KeyCode.Tab: case KeyCode.Escape: case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    break;
                case KeyCode.Space:
                    if(naming&&focus==NameBox)return;
                    break;
                case KeyCode.UpArrow: case KeyCode.DownArrow:
                case KeyCode.LeftArrow: case KeyCode.RightArrow:
                case KeyCode.Home: case KeyCode.End:
                    if(naming)return;
                    break;
                default:return;
            }
            if(overlayKeyFrame!=Time.frameCount)
            {
                pendingOverlayKey=e.keyCode;
                pendingShift=e.shift;
            }
            e.Use();
        }

        void OverlayKeys(Keyboard key)
        {
            var action=pendingOverlayKey;
            bool back=pendingShift;
            pendingOverlayKey=KeyCode.None;
            if(key!=null)
            {
                if(key.escapeKey.wasPressedThisFrame)action=KeyCode.Escape;
                else if(key.tabKey.wasPressedThisFrame){action=KeyCode.Tab;back=key.shiftKey.isPressed;}
                else if(key.enterKey.wasPressedThisFrame||key.numpadEnterKey.wasPressedThisFrame)action=KeyCode.Return;
                else if(key.spaceKey.wasPressedThisFrame&&(!naming||focus!=NameBox))action=KeyCode.Space;
                else if(!naming)
                {
                    if(key.upArrowKey.wasPressedThisFrame)action=KeyCode.UpArrow;
                    else if(key.downArrowKey.wasPressedThisFrame)action=KeyCode.DownArrow;
                    else if(key.leftArrowKey.wasPressedThisFrame)action=KeyCode.LeftArrow;
                    else if(key.rightArrowKey.wasPressedThisFrame)action=KeyCode.RightArrow;
                    else if(key.homeKey.wasPressedThisFrame)action=KeyCode.Home;
                    else if(key.endKey.wasPressedThisFrame)action=KeyCode.End;
                }
            }
            if(action==KeyCode.None)return;
            overlayKeyFrame=Time.frameCount;
            if(ClaimOpen)
            {
                if(action==KeyCode.Return||action==KeyCode.KeypadEnter||action==KeyCode.Space)
                    ClaimAward();
                else if(action==KeyCode.UpArrow||action==KeyCode.DownArrow)
                    ScrollAward(action==KeyCode.UpArrow?1:-1);
                else if(action==KeyCode.Home||action==KeyCode.End)
                    ScrollAward(action==KeyCode.Home?float.MaxValue:float.MinValue);
                return;
            }
            if(naming){NamingKeys(action,back);return;}
            if(action==KeyCode.Escape)
            {
                if(deletePrompt){deletePrompt=false;focus=Trash;}
                else CloseNotebook();
                return;
            }
            if(!deletePrompt&&selected>=0)
            {
                int next=action switch {
                    KeyCode.UpArrow=>selected-Columns,KeyCode.DownArrow=>selected+Columns,
                    KeyCode.LeftArrow=>selected-1,KeyCode.RightArrow=>selected+1,
                    KeyCode.Home=>0,KeyCode.End=>entries.Count-1,_=>selected
                };
                if(next!=selected)
                {
                    SelectPiece(Mathf.Clamp(next,0,entries.Count-1));
                    focus=BookRow(selected-firstRow*Columns);
                    return;
                }
            }
            if(action==KeyCode.Tab)
            {
                if(deletePrompt){focus=focus==CancelDelete?ConfirmDelete:CancelDelete;return;}
                if(selected<0){focus=CloseBook;return;}
                var row=BookRow(selected-firstRow*Columns);
                if(focus==default)focus=back?CloseBook:row;
                else if(focus==SquadButton)focus=back?row:SelectedPiece.Hero==null?Trash:EditButton;
                else if(focus==Trash)focus=back?SquadButton:EditButton;
                else if(focus==EditButton)focus=back?(SelectedPiece.Hero==null?Trash:SquadButton):CloseBook;
                else if(focus==CloseBook)focus=back?EditButton:row;
                else focus=back?CloseBook:SquadButton;
                if(focus==row){SelectPiece(selected);focus=BookRow(selected-firstRow*Columns);}
                return;
            }
            if(focus.width>0&&(action==KeyCode.Return||action==KeyCode.KeypadEnter||action==KeyCode.Space))
                JournalClick(focus.center);
        }

        internal Action ReturnToChapter;
        internal string ChapterDestination;
        float leaveDeadline;
        bool TakeOnExit=>Finished&&!firstOrigami;
        string LeaveLabel => ReturnToChapter==null ? "Выйти из мастерской" :
            TakeOnExit ? "Взять в отряд" :
            Time.unscaledTime<leaveDeadline ? "Выйти без фигурки" : ChapterDestination;
        string FirstAction=>RetryPiece?"Повторить":"Дать имя";

        bool SetJournalSquad(bool add)
        {
            if(firstPiece==null || firstPiece.InSquad==add)return true;
            try {firstPiece.ToggleSquad();return true;}
            catch(IOException e){JournalError(e);}
            catch(UnauthorizedAccessException e){JournalError(e);}
            return false;
        }

        internal void RetryChapterReturn()
        {
            leaving=false;
            if(!SetJournalSquad(false))return;
            notice="Не удалось сохранить фигурку. Попробуй ещё раз.";
            noticeUntil=Time.unscaledTime+5;
        }

        void LeaveWorkshop(bool addPiece=false)
        {
            if(leaving)return;
            if(ReturnToChapter!=null && started && !TakeOnExit && !addPiece && Time.unscaledTime>=leaveDeadline)
            {
                notice=firstPiece==null?"Несохранённые сгибы пропадут. Нажми ещё раз для выхода.":
                    "Фигурка останется в коллекции. Нажми ещё раз для выхода.";
                leaveDeadline=noticeUntil=Time.unscaledTime+3;
                return;
            }
            leaveDeadline=0;
            if(!SetJournalSquad(addPiece))return;
            Joining=addPiece&&waitingName!=null;
            leaving=true;
            if(ReturnToChapter!=null){ReturnToChapter();return;}
            const string main="Assets/Scenes/Main.unity";
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(main,new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadSceneAsync(main,LoadSceneMode.Single);
#endif
        }
    }
}
