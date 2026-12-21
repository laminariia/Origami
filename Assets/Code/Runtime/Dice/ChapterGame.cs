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
        Texture2D madeFrog, madeTurtle;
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
        string DirectoryPath
        {
            get
            {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                if (Probe) return ProofPath;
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
            popArt=Resources.Load<Texture2D>("OrigamiPop");
            typeArt=Resources.Load<Texture2D>("OrigamiType");
            buildLabel="v"+Application.version;
            BuildStage();
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Probe) firstJournal = Path.Combine(ProofPath, "Journal");
            else
#endif
                StartCoroutine(LoadRoom());
            if (file.Notice != null) Say(file.Notice);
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

        void NewGame(string name)
        {
            if (madeTurtle) Destroy(madeTurtle);
            madeTurtle=null;
            run = new Journey(Environment.TickCount){ tabletop=true };
            run.party[0].TryName(name);
            Save();
            Resume();
        }

        System.Collections.IEnumerator VisitDesk(bool turtle=false)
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
                workshop.ChapterDestination = title ? "В меню" : Awarded ? "К награде" : "К карте";
                workshop.ReturnToChapter = () => StartCoroutine(LeaveDesk(turtle));
                SceneManager.SetActiveScene(workshop.gameObject.scene);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                if (Film) workshop.ReplayMouse=filmMouse;
#endif
                if (turtle) workshop.BeginTurtleOrigami(firstJournal);
                else if (inviting) workshop.BeginFirstOrigami(firstJournal);
            }
            else { lens.gameObject.SetActive(true); Say("Не удалось открыть стол"); }
            loading = false;
            spots.Clear();
        }

        System.Collections.IEnumerator LeaveDesk(bool turtle)
        {
            loading = true;
            string heroName = workshop.FirstHeroName;
            bool take = workshop.Ready && workshop.Finished && (!(inviting || turtle) || heroName != null);
            if (take)
            {
                // Let the workshop apply its last ink changes in LateUpdate before rendering the portrait.
                yield return null;
                if (!TrySavePortrait(workshop,turtle ? heroName : null))
                {
                    loading=false;
                    workshop.RetryChapterReturn();
                    yield break;
                }
            }
            SceneManager.SetActiveScene(gameObject.scene);
            var scene = workshop.gameObject.scene;
            workshop = null;
            yield return SceneManager.UnloadSceneAsync(scene);
            lens.gameObject.SetActive(true);
            loading = false;
            if (take && turtle)
            {
                planOpen=wardrobe=false;
                chosen=null;
                unfolded=0;
                Say("«"+heroName+"» теперь в отряде!");
            }
            if (take && inviting) NewGame(heroName);
            else UpdateStage();
            padSpot=-1;
            spots.Clear();
        }

        bool SaveTurtle(string name)
        {
            if (!run.RecruitTurtle(name)) return false;
            var page=run.page;
            run.ReturnToBoard();
            Save();
            file.Flush();
            if (file.TakeError()==null) return true;
            // Keep the finished sheet on the desk for another attempt.
            run.party.RemoveAt(run.party.Count-1);
            run.page=page;
            return false;
        }

        string TurtlePath => portraitPath+".turtle";

        void ReadPortrait()
        {
            if (madeFrog) Destroy(madeFrog);
            if (madeTurtle) Destroy(madeTurtle);
            madeFrog=LoadPortrait(portraitPath);
            // Old campaigns received an unnamed figurine without a handmade sheet.
            madeTurtle=run?.tabletop==true && run.party.Exists(f=>f.kind==Kind.Turtle && !string.IsNullOrEmpty(f.nickname))
                ? LoadPortrait(TurtlePath) : null;
        }

        Texture2D LoadPortrait(string path)
        {
            try
            {
                if (!File.Exists(path) || new FileInfo(path).Length != 384*384*4) return null;
                var data = File.ReadAllBytes(path);
                var texture = new Texture2D(384,384,TextureFormat.RGBA32,false);
                texture.LoadRawTextureData(data);
                texture.Apply();
                return texture;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            { Say("Портрет не найден"); return null; }
        }

        bool TrySavePortrait(FrogWorkshop desk, string turtleName)
        {
            var cam = desk.GetComponentInChildren<Camera>();
            if (!cam) foreach (var cameraInScene in Camera.allCameras)
                if (cameraInScene.gameObject.scene == desk.gameObject.scene) cam = cameraInScene;
            if (!cam) return false;
            var meshes = desk.PaperTransform.GetComponentsInChildren<MeshRenderer>();
            if (meshes.Length == 0) return false;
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
                SaveArtwork(turtleName!=null ? TurtlePath : portraitPath,tex,desk.InkSurfaces);
                if (turtleName!=null)
                {
                    if (!SaveTurtle(turtleName)) return false;
                    if (madeTurtle) Destroy(madeTurtle);
                    madeTurtle=tex;
                    ClearPaper(turtlePaper);
                }
                else
                {
                    if (madeFrog) Destroy(madeFrog);
                    madeFrog=tex;
                    ClearSheet();
                    RefreshFrog();
                }
                tex = null;
                return true;
            }
            catch (Exception e) { Debug.LogWarning(e.Message); return false; }
            finally
            {
                if (tex) Destroy(tex);
                RenderTexture.active = prev;
                snap.targetTexture = null;
                RenderTexture.ReleaseTemporary(rt);
                Destroy(snap.gameObject);
            }
        }

        // Offline capture has a fixed simulation step even if writing a frame takes longer.
        static float FrameStep => Time.captureFramerate>0 ? Time.deltaTime : Time.unscaledDeltaTime;
        static float ViewTime => Time.captureFramerate>0 ? Time.time : Time.unscaledTime;

        void Update()
        {
            var error = file.TakeError();
            if (error != null) Say(error);
            if (loading || workshop) return;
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
            if (Probe) return;
#endif
            if (TableMoving) return;
            var mouse = Mouse.current;
            if (mouse != null && (padSpot < 0 || mouse.delta.ReadValue() != Vector2.zero || mouse.leftButton.isPressed || mouse.rightButton.isPressed))
            {
                padSpot = -1;
                Pointer(MousePoint(mouse.position.ReadValue()),false,false,mouse.rightButton.wasPressedThisFrame);
                if (!pause && !manual && !settings && mouse.scroll.ReadValue().y != 0 && (wardrobe || (!title && run?.page == Page.Upgrade)))
                    Scroll(mouse.scroll.ReadValue().y > 0 ? -1 : 1);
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
            if (!focused) { pressed = default; CancelAim(); file?.Flush(); }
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
            if (loading)
            {
                Box(new Rect(-2000,-2000,5440,4900),Paper);
                Label(new Rect(420,400,600,90),"Разворачиваем лист…",32,Ink,display);
            }
            else if (!workshop && !Unfolding)
            {
                if (settings) DrawSettings();
                else if (title) DrawTitle();
                else if (ShowingLevel) DrawLevel();
                else if (planOpen) DrawPlan();
                else if (Awarded) DrawVictory();
                else if (wardrobe) DrawPack();
                else if (InFight) DrawBattle();
                else DrawJourney();
                if (!settings && (pause || confirm || manual)) DrawOverlay();
            }
            if (!string.IsNullOrEmpty(notice) && Time.unscaledTime < noticeTime)
            {
                var r = InFight && !pause && !manual ? new Rect(25,82,700,70) : new Rect(340,101,760,31);
                Box(r,Ink,15);
                Label(r,notice,19,Cream,strong);
            }
            if (padSpot >= 0 && padSpot < spots.Count)
            {
                var r = spots[padSpot].rect;
                Box(new Rect(r.x,r.yMax+3,r.width,5),Gold,2);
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
