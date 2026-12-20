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

        ChapterSave file;
        Journey run;
        Battle Field => run?.battle;
        float leaveDeadline;
        bool title = true, wardrobe, pause, confirm, quiet, fast, loading, manual;
        int selectedHero;
        Piece chosen;
        FrogWorkshop workshop;
        Texture2D madeFrog;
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
            file = new ChapterSave(Path.Combine(DirectoryPath, "paper-journey.json"));
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (!Probe)
#endif
            {
                InitializeDisplay();
                run = file.Load();
                ReadPortrait();
            }
            quiet = PlayerPrefs.GetInt("Origami.Dice.Quiet", 0) != 0;
            fast = PlayerPrefs.GetInt("Origami.Dice.Fast", 0) != 0;
            BuildStage();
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
            title = confirm = pause = manual = wardrobe = false;
            selectedHero = 0;
            chosen = null;
            if (InFight) StartView();
            if (run?.page==Page.Upgrade) OpenPress();
            spots.Clear();
        }

        void NewGame()
        {
            run = new Journey(Environment.TickCount);
            Save();
            Resume();
        }

        System.Collections.IEnumerator VisitDesk()
        {
            loading = true;
            leaveDeadline = -1;
            lens.gameObject.SetActive(false);
            SetStage(false);
            var operation = SceneManager.LoadSceneAsync("FrogWorkshop", LoadSceneMode.Additive);
            yield return operation;
            workshop = FindFirstObjectByType<FrogWorkshop>();
            if (workshop) SceneManager.SetActiveScene(workshop.gameObject.scene);
            else { lens.gameObject.SetActive(true); Say("Не удалось открыть стол"); }
            loading = false;
            spots.Clear();
        }

        System.Collections.IEnumerator LeaveDesk()
        {
            loading = true;
            bool take = workshop.Ready && workshop.Finished;
            if (take)
            {
                yield return new WaitForEndOfFrame();
                SavePortrait(workshop);
            }
            SceneManager.SetActiveScene(gameObject.scene);
            var scene = workshop.gameObject.scene;
            workshop = null;
            yield return SceneManager.UnloadSceneAsync(scene);
            lens.gameObject.SetActive(true);
            loading = false;
            if (take && run == null) NewGame();
            else if (take && title) Resume();
            spots.Clear();
        }

        void ReadPortrait()
        {
            string path = Path.Combine(DirectoryPath, "paper-frog.rgba");
            try
            {
                if (!File.Exists(path) || new FileInfo(path).Length != 384*384*4) return;
                var data = File.ReadAllBytes(path);
                madeFrog = new Texture2D(384,384,TextureFormat.RGBA32,false);
                madeFrog.LoadRawTextureData(data);
                madeFrog.Apply();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            { Say("Портрет не найден"); }
        }

        void SavePortrait(FrogWorkshop desk)
        {
            var cam = desk.GetComponentInChildren<Camera>();
            if (!cam) foreach (var cameraInScene in Camera.allCameras)
                if (cameraInScene.gameObject.scene == desk.gameObject.scene) cam = cameraInScene;
            if (!cam) return;
            var meshes = desk.PaperTransform.GetComponentsInChildren<MeshRenderer>();
            if (meshes.Length == 0) return;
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
            try
            {
                snap.targetTexture = rt;
                snap.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(384,384,TextureFormat.RGBA32,false);
                tex.ReadPixels(new Rect(0,0,384,384),0,0);
                tex.Apply();
                if (madeFrog) Destroy(madeFrog);
                madeFrog = tex;
                File.WriteAllBytes(Path.Combine(DirectoryPath,"paper-frog.rgba"),tex.GetRawTextureData());
                RefreshFrog();
            }
            catch (Exception e) { Say("Не удалось сохранить портрет"); Debug.LogWarning(e.Message); }
            finally
            {
                RenderTexture.active = prev;
                snap.targetTexture = null;
                RenderTexture.ReleaseTemporary(rt);
                Destroy(snap.gameObject);
            }
        }

        void Update()
        {
            var error = file.TakeError();
            if (error != null) Say(error);
            if (loading) return;
            bool resized=lastScreen!=CurrentSize;
            if (resized)
            {
                lastScreen=CurrentSize;
                pressed=default;
                spots.Clear();
                padSpot=-1;
            }
            if (!workshop)
            {
                bool playing=!pause && !manual && !settings;
                if (playing && InFight) TickBattle(Time.unscaledDeltaTime);
                if (playing || resized) UpdateStage();
            }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Probe) return;
#endif
            var mouse = Mouse.current;
            if (mouse != null && (padSpot < 0 || mouse.delta.ReadValue() != Vector2.zero || mouse.leftButton.isPressed || mouse.rightButton.isPressed))
            {
                padSpot = -1;
                Pointer(MousePoint(mouse.position.ReadValue()),false,false,mouse.rightButton.wasPressedThisFrame);
                if (!pause && !manual && !settings && mouse.scroll.ReadValue().y != 0 && (wardrobe || (!title && run?.page == Page.Upgrade)))
                    Scroll(mouse.scroll.ReadValue().y > 0 ? -1 : 1);
            }
            var touch = Touchscreen.current?.primaryTouch;
            if (touch != null && (touch.press.isPressed || touch.press.wasReleasedThisFrame))
                Pointer(MousePoint(touch.position.ReadValue()),touch.press.wasPressedThisFrame,touch.press.wasReleasedThisFrame,false);
            Keys();
        }

        // Press and release may share an Update, with different pointer positions.
        InputAction mousePress;

        void OnEnable()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Probe) return;
#endif
            mousePress = new InputAction(type: InputActionType.PassThrough, binding: "<Mouse>/leftButton");
            mousePress.performed += OnMousePress;
            mousePress.Enable();
        }

        void OnMousePress(InputAction.CallbackContext context)
        {
            if (loading) return;
            var mouse = (Mouse)context.control.device;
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
            if (loading) Label(new Rect(420,400,600,90),"Разворачиваем лист…",32,Ink,display);
            else if (workshop)
            {
                string back = title ? "В меню" : "К карте";
                if (workshop.Ready && workshop.Finished) back = "Взять в отряд";
                else if (workshop.Ready && Time.unscaledTime < leaveDeadline) back = "Выйти без фигурки";
                Button(new Rect(24,Height-152,245,53),back,Cmd.Return,size:18);
            }
            else
            {
                if (title) DrawTitle();
                else if (wardrobe) DrawPack();
                else if (InFight) DrawBattle();
                else DrawJourney();
                if (settings) DrawSettings();
                else if (pause || confirm || manual) DrawOverlay();
            }
            if (!string.IsNullOrEmpty(notice) && Time.unscaledTime < noticeTime)
            {
                var r = InFight && !pause && !manual ? new Rect(700,741,697,48) : new Rect(340,101,760,31);
                Box(r,Ink,15);
                Label(r,notice,19,Cream,strong);
            }
            if (padSpot >= 0 && padSpot < spots.Count)
            {
                var r = spots[padSpot].rect;
                Box(new Rect(r.x,r.yMax+3,r.width,5),Gold,2);
            }
            if (!settings && tip!=Sign.None) DrawTip();
            GUI.color = old;
            GUI.matrix = matrix;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            NotePaint();
#endif
        }
    }
}
