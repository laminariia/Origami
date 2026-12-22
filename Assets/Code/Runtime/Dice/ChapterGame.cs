using System;
using System.Collections.Generic;
using System.IO;
using Origami.Core.Dice;
using Origami.Runtime.FirstPlayable;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame : MonoBehaviour
    {
        public Texture2D cast, valley;
        public Font display, strong, regular;
        public Camera lens;

        ChapterSave file, previousFile;
        Journey run, previousRun;
        bool playingPrevious, inviting, planOpen;
        string firstJournal=null;
        Battle Field => run?.battle;
        string portraitPath, previousPortraitPath;
        bool title = true, wardrobe, pause, confirm, quiet, fast, loading, manual;
        int selectedHero;
        Piece chosen;
        FrogWorkshop workshop;
        Texture2D madeFrog, madeTurtle, madeCrane, madeLion, madeHelper;
        string notice;
        float noticeTime;
        readonly List<Spot> spots = new List<Spot>(80);
        Vector2 pointer, origin;
        Spot pressed;
        const float Width = 1440, Height = 900;
        float Scale => Mathf.Min(Screen.width / Width, Screen.height / Height);
        Vector2 Margin => new Vector2((Screen.width - Width * Scale) / 2, (Screen.height - Height * Scale) / 2);
        Vector2 MousePoint(Vector2 p) => (new Vector2(p.x, Screen.height - p.y) - Margin) / Scale;
        bool InFight => !title && run != null && run.page == Page.Battle;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        internal static string profileDirectory;
#endif
        string DirectoryPath
        {
            get
            {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                if (Probe) return ProofPath;
                if (profileDirectory!=null) return profileDirectory;
#endif
                return Application.persistentDataPath;
            }
        }

        void Awake()
        {
            file = new ChapterSave(Path.Combine(DirectoryPath, "paper-lakeside.json"));
            portraitPath = Path.Combine(DirectoryPath, "paper-lakeside.rgba");
            previousPortraitPath = Path.Combine(DirectoryPath, "paper-frog.rgba");
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (!Probe)
#endif
            {
                InitializeDisplay();
                run = file.Load();
                previousFile = new ChapterSave(Path.Combine(DirectoryPath, "paper-journey.json"));
                previousRun = previousFile.Load();
                ReadPortrait();
            }
            quiet = PlayerPrefs.GetInt(PaperSound.QuietKey, 0) != 0;
            fast = PlayerPrefs.GetInt("Origami.Dice.Fast", 0) != 0;
            gentle = PlayerPrefs.GetInt(GentleKey,0)!=0;
            popArt=Resources.Load<Texture2D>("OrigamiPop");
            typeArt=Resources.Load<Texture2D>("OrigamiType");
            buildLabel="v"+Application.version;
            introMarker=Path.Combine(DirectoryPath,"on-one-map.seen");
            BuildStage();
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Probe)
            {
                firstJournal = Path.Combine(ProofPath, "Journal");
                music.Play();
            }
            else
#endif
                StartCoroutine(OpenRoom());
        }

        void Say(string message)
        {
            notice = message;
            noticeTime = Time.unscaledTime + 2.8f;
        }

        void Save()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (measureNoSave) return;
            double timestamp=Time.realtimeSinceStartupAsDouble;
#endif
            file.Queue(run);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Probe) saves.Add(1000*(Time.realtimeSinceStartupAsDouble-timestamp));
#endif
        }

        void Resume()
        {
            title = inviting = planOpen = confirm = pause = manual = wardrobe = false;
            padSpot=-1;
            openingCount=openingIndex=0;
            checkout=0;
            selectedHero = 0;
            chosen = null;
            BeginBoard();
            if (run.tabletop) SitDown();
            if (InFight) StartView();
            if (run?.page==Page.Upgrade) OpenPress();
            spots.Clear();
        }

        void SwitchJournal()
        {
            file.Flush();
            string error=file.TakeError();
            if (error!=null) Say(error);
            (file,previousFile)=(previousFile,file);
            (run,previousRun)=(previousRun,run);
            playingPrevious=!playingPrevious;
            (portraitPath,previousPortraitPath)=(previousPortraitPath,portraitPath);
            ClearSheet();
            ReadPortrait();
            RefreshFrog();
        }

        string AlbumFolder=>firstJournal ?? Path.Combine(DirectoryPath,"PaperAlbum");

        bool CommitAlbum(Journey next)
        {
            file.Flush();
            if(file.TakeError()!=null)return false;
            file.Queue(next);
            file.Flush();
            if(file.TakeError()!=null)return false;
            run=next;
            chosen=null;
            selectedHero=0;
            wardrobe=planOpen=false;
            unfolded=0;
            ClearSheet();
            ReadPortrait();
            RefreshFrog();
            return true;
        }

        System.Collections.IEnumerator VisitDesk(WorkshopTemplate direct=null,bool collection=false)
        {
            loading = true;
            ShowRoom(false);
            lens.gameObject.SetActive(false);
            SetStage(false);
            var operation = SceneManager.LoadSceneAsync("FrogWorkshop", LoadSceneMode.Additive);
            yield return operation;
            workshop = FindFirstObjectByType<FrogWorkshop>();
            if (workshop)
            {
                workshop.ChapterDestination = inviting ? "К карте" : title ? "В меню" : Awarded ? "К награде" : "К карте";
                workshop.ReturnToChapter = () => StartCoroutine(LeaveDesk());
                if(!inviting)workshop.HeroPortrait=Artwork;
                SceneManager.SetActiveScene(workshop.gameObject.scene);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                if (Film) workshop.ReplayMouse=filmMouse;
#endif
                if (inviting || run?.tabletop==true)
                    workshop.BeginChapter(inviting ? Journey.StartTable(Environment.TickCount) : run,
                        AlbumFolder,direct,inviting?null:portraitPath,CommitAlbum);
                if(collection)workshop.ShowCollection();
            }
            else { lens.gameObject.SetActive(true); Say("Не удалось открыть стол"); }
            loading = false;
            spots.Clear();
        }

        System.Collections.IEnumerator LeaveDesk()
        {
            loading=true;
            bool joining=workshop.Joining;
            if(joining || !inviting && run?.tabletop!=true && workshop.Ready && workshop.Finished)
            {
                yield return null;
                if(joining?!workshop.CommitNamedPiece():!SaveClassicPortrait(workshop))
                {
                    loading=false;
                    workshop.RetryChapterReturn();
                    yield break;
                }
            }
            SceneManager.SetActiveScene(gameObject.scene);
            var scene=workshop.gameObject.scene;
            workshop=null;
            yield return SceneManager.UnloadSceneAsync(scene);
            lens.gameObject.SetActive(true);
            loading=false;
            if(joining && inviting) Resume();
            else
            {
                UpdateStage();
                if(joining)Say(run.report);
            }
            padSpot=-1;
            spots.Clear();
        }

        string TurtlePath => portraitPath+".turtle";

        void ReadPortrait()
        {
            ClearPortraits();
            if(run==null)return;
            foreach(var hero in run.party)
            {
                if(hero.work==0)
                {
                    if(hero.kind==Kind.Frog)madeFrog=LoadPortrait(portraitPath);
                    if(hero.kind==Kind.Turtle && !string.IsNullOrEmpty(hero.nickname))madeTurtle=LoadPortrait(TurtlePath);
                    continue;
                }
                try
                {
                    var work=run.works.Find(w=>w.number==hero.work);
                    var piece=SavedOrigami.LoadWork(AlbumFolder,run,work);
                    var image=PortraitFromBytes(piece.Cutout());
                    switch(hero.kind)
                    {
                        case Kind.Frog: madeFrog=image;break;
                        case Kind.Turtle: madeTurtle=image;break;
                        case Kind.Crane: madeCrane=image;break;
                        case Kind.Lion: madeLion=image;break;
                        case Kind.Helper: madeHelper=image;break;
                    }
                }
                catch(Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException || e is FormatException)
                { Say("Портрет не найден. Фигурка осталась в отряде."); }
            }
        }

        void ClearPortraits()
        {
            if(madeFrog)Destroy(madeFrog);
            if(madeTurtle)Destroy(madeTurtle);
            if(madeCrane)Destroy(madeCrane);
            if(madeLion)Destroy(madeLion);
            if(madeHelper)Destroy(madeHelper);
            madeFrog=madeTurtle=madeCrane=madeLion=madeHelper=null;
        }

        static Texture2D PortraitFromBytes(byte[] data)
        {
            var texture=new Texture2D(384,384,TextureFormat.RGBA32,false);
            texture.LoadRawTextureData(data);
            texture.Apply();
            return texture;
        }

        Texture2D LoadPortrait(string path)
        {
            try
            {
                if (!File.Exists(path) || new FileInfo(path).Length != 384*384*4) return null;
                return PortraitFromBytes(File.ReadAllBytes(path));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            { Say("Портрет не найден"); return null; }
        }

        bool SaveClassicPortrait(FrogWorkshop desk)
        {
            Texture2D image=null;
            try
            {
                image=desk.Cutout();
                SaveArtwork(portraitPath,image,desk.InkSurfaces);
                if(madeFrog)Destroy(madeFrog);
                madeFrog=image;
                image=null;
                ClearSheet();
                RefreshFrog();
                return true;
            }
            catch(Exception e){Debug.LogWarning(e.Message);return false;}
            finally {if(image)Destroy(image);}
        }

        // Offline capture has a fixed simulation step even if writing a frame takes longer.
        static float FrameStep => Time.captureFramerate>0 ? Time.deltaTime : Time.unscaledDeltaTime;
        static float ViewTime => Time.captureFramerate>0 ? Time.time : Time.unscaledTime;

        void Update()
        {
            var error = file.TakeError();
            if (error != null) Say(error);
            if (loading || workshop) return;
            if (introActive)
            {
                TickIntro();
                return;
            }
            bool resized=lastScreen!=CurrentSize;
            if (resized)
            {
                lastScreen=CurrentSize;
                pressed=default;
                spots.Clear();
                padSpot=-1;
            }
            bool playing=!pause && !manual && !settings;
            if (playing && InFight && !TableMoving) TickBattle(FrameStep);
            if (playing || resized) UpdateStage();
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Probe)
            {
                if(Film&&filmMouse!=null)
                {
                    WheelZoom(filmMouse.scroll.ReadValue().y);
                    if(photoCamera)PhotoPointer(MousePoint(filmMouse.position.ReadValue()),false,false);
                }
                return;
            }
#endif
            if (TableMoving) return;
            var mouse = Mouse.current;
            if (mouse != null && (padSpot < 0 || mouse.delta.ReadValue() != Vector2.zero || mouse.scroll.ReadValue().y!=0 || mouse.leftButton.isPressed || mouse.rightButton.isPressed))
            {
                padSpot = -1;
                Pointer(MousePoint(mouse.position.ReadValue()),false,false,mouse.rightButton.wasPressedThisFrame);
                float wheel=mouse.scroll.ReadValue().y;
                if(wheel!=0 && !pause && !manual && !settings)
                {
                    if(wardrobe || (!title && run?.page==Page.Upgrade)) Scroll(wheel>0?-1:1);
                    else WheelZoom(wheel);
                }
            }
            ReadTouch(Touchscreen.current);
            Keys(Keyboard.current,Gamepad.current);
        }

        void ReadTouch(Touchscreen screen)
        {
            var touch=screen?.primaryTouch;
            if (touch != null && (touch.press.isPressed || touch.press.wasReleasedThisFrame))
            {
                if (touch.phase.ReadValue()==UnityEngine.InputSystem.TouchPhase.Canceled) pressed=default;
                else
                {
                    if(touch.press.wasPressedThisFrame) Pointer(MousePoint(touch.startPosition.ReadValue()),true,false,false);
                    Pointer(MousePoint(touch.position.ReadValue()),false,touch.press.wasReleasedThisFrame,false);
                }
            }
        }

        // Press and release may share an Update, with different pointer positions.
        InputAction mousePress;

        void OnEnable()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Probe && !Film) return;
#endif
            mousePress = new InputAction(type: InputActionType.PassThrough, binding: "<Mouse>/leftButton");
            mousePress.performed += OnMousePress;
            mousePress.Enable();
        }

        void OnMousePress(InputAction.CallbackContext context)
        {
            if (loading || workshop || TableMoving) return;
            var mouse = (Mouse)context.control.device;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Film && mouse!=filmMouse) return;
#endif
            bool down = context.ReadValueAsButton();
            padSpot = -1;
            Pointer(MousePoint(mouse.position.ReadValue()), down, !down, false);
        }

        void OnDisable()
        {
            mousePress?.Dispose();
            mousePress = null;
            pressed = default;
            file?.Flush();
        }

        void OnApplicationFocus(bool focused)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            // Scripted input belongs to the probe even when another window takes focus.
            if (Probe) return;
#endif
            if (!focused) { pressed = default; photoDragging=false; CancelAim(); file?.Flush(); }
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            var matrix = GUI.matrix;
            var old = GUI.color;
            GUI.matrix = Matrix4x4.TRS(Margin, Quaternion.identity, new Vector3(Scale,Scale,1));
            GUI.color = Color.white;
            spots.Clear();
            tip=Sign.None;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Probe) printed.Clear();
#endif
            if (introActive && !loading) DrawIntro();
            else if (loading)
            {
                Box(new Rect(-2000,-2000,5440,4900),Paper);
                Comic.Paint(new Rect(359,323,733,244),Comic.Mark.Speed,Comic.Mint);
                Headline(new Rect(393,395,654,96),"Разворачиваем лист…",32,Gold);
            }
            else if (!workshop && !Unfolding)
            {
                if (settings) DrawSettings();
                else if (title) DrawTitle();
                else if (photoCamera) DrawPhoto();
                else if (ShowingLevel) DrawLevel();
                else if (planOpen) DrawPlan();
                else if (Awarded) DrawVictory();
                else if (wardrobe) DrawPack();
                else if (InFight) DrawBattle();
                else DrawJourney();
                if (!settings && (pause || confirm || manual)) DrawOverlay();
            }
            if (!introActive && !photoCamera && !mailOpen && !workshop && !string.IsNullOrEmpty(notice) && Time.unscaledTime < noticeTime)
            {
                var r = InFight && !pause && !manual ? new Rect(25,82,700,70) :
                    ChoosingStop ? new Rect(570,Viewport.yMax-116,510,75) : new Rect(340,101,760,31);
                Comic.Plate(r,Ink,2,Comic.Mark.Banner);
                Label(r,notice,19,Cream,strong);
            }
            if (padSpot >= 0 && padSpot < spots.Count)
            {
                var r = spots[padSpot].rect;
                Comic.Paint(new Rect(r.x,r.yMax+3,r.width,6),Comic.Mark.Banner,Gold);
            }
            if (!settings && tip!=Sign.None) DrawTip();
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Film) DrawPointer();
#endif
            GUI.color = old;
            GUI.matrix = matrix;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            NotePaint();
#endif
        }
    }
}
