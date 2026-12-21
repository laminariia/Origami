using Origami.Core.Dice;
using Fx = Origami.Runtime.Cue;
using UnityEngine;
using Tool=Origami.Runtime.FirstPlayable.PaperInk.Tool;

namespace Origami.Runtime.FirstPlayable
{
    public sealed partial class FrogWorkshop
    {
        enum Menu { None, Templates, Supplies }
        public enum Lesson { None, Welcome, Select, Fold, Sticker, Marker, Pencil, Eraser, Return, Done, Flip, Front, Eyes, Mouth, Paper, Jump }
        // Batch runs must never consume the player's first visit in the editor.
        public static string VisitKey => Application.isBatchMode
            ? "Origami.Workshop.Tests.Seen" : "Origami.Workshop.InventorSeen";
        public Lesson Cue { get; private set; }
        public Texture2D ColorWheel=>wheel;
        public bool StickerPlaced => stickerPlaced;
        public bool StickerDragging => stickerDrag;
        public int Thickness => widths[(int)tool];
        readonly TemplateInventory inventory=new TemplateInventory();
        readonly int[] widths={1,1,1,1};
        readonly bool[] seenTools=new bool[4];
        readonly Tool[] slots={Tool.Marker,Tool.Pencil,Tool.Eraser};
        Color32 graphite=new Color32(53,50,73,255);
        Color32 PaintColor => tool==Tool.Pencil ? graphite : markerColor;
        Texture2D foil,wheel,paperGrain;
        Menu menu;
        WorkshopTemplate pending;
        WorkshopToolProp[] implements;
        Vector2 cursor;
        bool stickerDrag,stickerPlaced,hoverFold;
        float hintUntil,hoverUntil;
        bool previewVisit, firstOrigami, sizeChosen, colorChosen, wheelTouched;
        Texture2D templatesIcon,decorationsIcon,flipIcon;
        public bool ArrowVisible=>hoverFold&&!dragging&&!snapping;
        public string PullHint=>dragging&&Time.unscaledTime<hintUntil?pull:null;
        string pull,hoverTip;

        void PrepareDesk()
        {
            // A preview run shows the lesson without consuming the local player's visit.
            previewVisit=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-previewWorkshop")>=0;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            previewVisit|=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-chapterProbe")>=0;
#endif
            Cue=!previewVisit&&PlayerPrefs.HasKey(VisitKey)?Lesson.None:Lesson.Welcome;
            visitComplete=Cue==Lesson.None;
            PrepareNotes();
            RestoreAward();
            PrepareWindow();
            bookArt=Resources.Load<Texture2D>("WorkshopJournal");
            labelsArt=Resources.Load<Texture2D>("WorkshopLabels");
            templatesIcon=Resources.Load<Texture2D>("DeskTemplates");
            decorationsIcon=Resources.Load<Texture2D>("DeskDecorations");
            flipIcon=Resources.Load<Texture2D>("DeskFlip");
            foil=Resources.Load<Texture2D>("OrigamiFoil");
            implements=FindObjectsByType<WorkshopToolProp>(FindObjectsSortMode.None);
            paperGrain=paperTemplate?paperTemplate.GetTexture("_Grain") as Texture2D:null;
            wheel=new Texture2D(192,192,TextureFormat.RGBA32,false);
            var pixels=new Color32[192*192];
            for(int y=0;y<192;y++)for(int x=0;x<192;x++)
            {
                var d=new Vector2(x-95.5f,y-95.5f)/95;
                var c=WheelColor(d);
                c.a=Mathf.Clamp01((1-d.magnitude)*95);
                pixels[y*192+x]=c;
            }
            wheel.SetPixels32(pixels);wheel.Apply(false,false);
        }

        static Color WheelColor(Vector2 d) => Color.HSVToRGB(Mathf.Repeat(Mathf.Atan2(d.y,d.x)/(2*Mathf.PI),1),
            Mathf.Clamp01(d.magnitude*1.35f),1-.4f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.7f,1,d.magnitude)));

        void ReleaseDesk(){ReleaseWindow();if(wheel)Destroy(wheel);}

        public void BeginFirstOrigami(string testJournal=null)
        {
            if(started||firstOrigami)return;
            firstOrigami=true;
            if(testJournal!=null)journalTestPath=testJournal;
            // A pending award stays on disk for the next ordinary workshop visit.
            awardName=null;
            focus=default;
            Cue=Lesson.Welcome;
            sheet.gameObject.SetActive(false);
        }

        Journey chapter;
        internal void BeginChapter(Journey journey,string folder,WorkshopTemplate direct,string legacy,System.Func<Journey,bool> commit)
        {
            chapter=journey;
            legacyPortrait=legacy;
            saveChapter=commit;
            inventory.Use(journey);
            BeginFirstOrigami(folder);
            if(direct!=null)Choose(direct);
        }

        bool FoldingFrog=>active==WorkshopTemplates.Frog;
        bool TurtleLesson=>FoldingTurtle&&chapter==null;
        bool FoldingTurtle=>active==WorkshopTemplates.Turtle;

        public void BeginTurtleOrigami(string testJournal=null)
        {
            if(started||firstOrigami)return;
            BeginFirstOrigami(testJournal);
            inventory.Grant(WorkshopTemplates.Turtle.Id);
            Choose(WorkshopTemplates.Turtle);
        }

        void Visit()
        {
            if(Cue!=Lesson.Welcome)return;
            Cue=Lesson.Select;
        }

        void Choose(WorkshopTemplate item)
        {
            if(!inventory.Owns(item))return;
            Visit();
            menu=Menu.None;
            if(started){pending=item;confirmRestart=true;focus=KeepWork;return;}
            active=item;
            if(Cue==Lesson.Select)Cue=Lesson.Fold;
            StartFromTitle();
        }

        void Folded()
        {
            if(Cue==Lesson.Fold&&FoldingFrog)Cue=Lesson.Flip;
        }

        float nextStrokeSound;
        void StrokeSound(Tool used)
        {
            if (Time.unscaledTime<nextStrokeSound) return;
            nextStrokeSound=Time.unscaledTime+.112f;
            Sound(used==Tool.Pencil?Fx.Pencil:used==Tool.Marker?Fx.Marker:Fx.Erase);
        }

        void Drew(Tool used)
        {
            StrokeSound(used);
            if(!sizeChosen||(!colorChosen&&used!=Tool.Eraser))return;
            if(Cue==Lesson.Marker&&used==Tool.Marker)Cue=Lesson.Pencil;
            else if(Cue==Lesson.Pencil&&used==Tool.Pencil)Cue=Lesson.Eraser;
            else if(Cue==Lesson.Eraser&&used==Tool.Eraser)Cue=Lesson.Return;
        }

        void ReturnTool()
        {
            PickTool(Tool.Fold);
            if(Cue==Lesson.Return)Cue=Lesson.Jump;
            ShowLessonTools();
        }

        void CompleteVisit()
        {
            if(Cue!=Lesson.Jump)return;
            Cue=Lesson.Done;
            visitComplete=saveReminder=true;
            if(previewVisit)return;
            PlayerPrefs.SetInt(VisitKey,1);
            PlayerPrefs.Save();
        }

        void NoteHover(Tool next)
        {
            if(Cue!=Lesson.None||next==Tool.Fold||seenTools[(int)next]||tool!=Tool.Fold)return;
            seenTools[(int)next]=true;
            hoverTip=words.pickUp;
            hoverUntil=Time.unscaledTime+2.2f;
        }

        void BeginHint(Vector2 d)
        {
            int k=Mathf.RoundToInt(Mathf.Atan2(d.y,d.x)*4/Mathf.PI);
            pull=words.pull[(k+8)%8];
            hintUntil=Time.unscaledTime+1.25f;
        }

        // The real tray is outside the detail shot. Only reframe for the guided pickup.
        bool NeedsTool => Cue==Lesson.Marker||Cue==Lesson.Pencil||Cue==Lesson.Eraser;
        void ShowLessonTools()
        {
            if(Finished&&NeedsTool)requestedZoom=DetailRatio;
        }

        Rect ToolTarget(Tool kind)
        {
            foreach(var prop in implements)
                if(prop.Tool==kind)
                {
                    var box=prop.GetComponent<BoxCollider>();
                    var axis=box.size.y>box.size.z?Vector3.up:Vector3.forward;
                    if(box.size.x>Mathf.Max(box.size.y,box.size.z))axis=Vector3.right;
                    var half=box.transform.TransformVector(Vector3.Scale(axis,box.size)*.5f);
                    var a=ToGui(deskCamera.WorldToScreenPoint(box.bounds.center+half));
                    var b=ToGui(deskCamera.WorldToScreenPoint(box.bounds.center-half));
                    var p=(a.y<b.y)==(kind==Tool.Eraser)?a:b;
                    return new Rect(p.x-14,p.y-14,28,28);
                }
            return default;
        }

        void UpdateDesk()
        {
            if(Cue==Lesson.Done)Cue=Lesson.None;
            UpdateFoldHover();
            UpdateNotes();
        }

        void UpdateFoldHover()
        {
            hoverFold=false;
            if(!started||menu!=Menu.None||stickerDrag||PresentationBusy||helpOpen||paletteOpen||confirmRestart)return;
            if(!CanFold()||IsViewMoving)return;
            if(firstOrigami){hoverFold=true;return;}
            if(InHud(cursor))return;
            var screen=new Vector2(Origin.x+cursor.x*Scale,Screen.height-Origin.y-cursor.y*Scale);
            if(TryGetFoldGuide(Screen.width,Screen.height,out var frame))
                hoverFold=Vector2.Distance(Origin+cursor*Scale,frame.Start)<=29*Scale ||
                    (Hit(screen,out _,out var panel)&&panel.Moves);
        }

        // Resolve the camera's right/up basis in original sheet coordinates.
        // The decal then follows the same material through rotation and undo.
        void DropSticker(Vector2 screen)
        {
            stickerDrag=false;
            if(InHud(ToGui(screen))||!Hit(screen,out var hit,out var panel)||hit.Edge){Sound(Fx.Reject);return;}
            if(draggedSticker!=Sticker.None)
            {
                var type=draggedSticker;
                var before=ink.Position(type);
                Remember(()=>ink.Place(type,before));
                ink.Place(type,new Vector3(hit.UV.x,hit.UV.y,hit.Front?1:-1));
                Sound(Fx.Sticker);
                return;
            }
            var v=panel.Points;
            var uv=panel.UV;
            var u=(uv[1]-uv[0]).normalized;
            var x=panel.transform.TransformDirection((v[1]-v[0]).normalized);
            var y=Vector3.Cross(hit.Normal,x).normalized;
            var w=new Vector2(-u.y,u.x);
            for(int i=2;i<v.Length/8;i++)
            {
                float side=Vector3.Dot(panel.transform.TransformDirection(v[i]-v[0]),y);
                if(Mathf.Abs(side)<1e-7f)continue;
                if(side*Vector2.Dot(uv[i]-uv[0],w)<0)w=-w;
                break;
            }
            Vector2 Axis(Vector3 direction)=>u*Vector3.Dot(x,direction)+w*Vector3.Dot(y,direction);
            var right=Axis(deskCamera.transform.right).normalized;
            var up=new Vector2(-right.y,right.x);
            if(Vector2.Dot(up,Axis(deskCamera.transform.up))<0)up=-up;
            var material=hit.Front?faceFront:faceBack;
            bool placed=stickerPlaced;
            var front=faceFront.GetVector("_Stamp");
            var back=faceBack.GetVector("_Stamp");
            var axes=material.GetVector("_Axes");
            Remember(()=>
            {
                stickerPlaced=placed;
                faceFront.SetVector("_Stamp",front);
                faceBack.SetVector("_Stamp",back);
                material.SetVector("_Axes",axes);
            });
            (hit.Front?faceBack:faceFront).SetVector("_Stamp",Vector4.zero);
            float width=Finished?.148f:.29f;
            material.SetTexture("_Foil",foil);
            material.SetVector("_Axes",new Vector4(right.x,right.y,up.x,up.y));
            material.SetVector("_Stamp",new Vector4(hit.UV.x,hit.UV.y,width,width*.32f));
            stickerPlaced=true;
            if(Cue==Lesson.Sticker){Cue=Lesson.Marker;ShowLessonTools();}
            Sound(Fx.Sticker);
        }
    }
}
