using Fx = Origami.Runtime.Cue;
using System.Collections.Generic;
using UnityEngine;
using Tool = Origami.Runtime.FirstPlayable.PaperInk.Tool;

namespace Origami.Runtime.FirstPlayable
{
    [DisallowMultipleComponent]
    public sealed partial class FrogWorkshop : MonoBehaviour
    {
        const int PickLayer=2;
        static readonly string[] Tools={"Сгибать","Карандаш","Фломастер","Ластик"};
        [SerializeField] Camera deskCamera;
        [SerializeField] Material paperTemplate;
        Transform sheet, faceRoot;
        Material faceFront,faceBack;
        PaperInk ink;
        int step;
        bool started, reversed, dragging, snapping, completing, drawing, wrongWay, confirmRestart;
        float progress, snapFrom, snapTime;
        float finishCameraTime=1f;
        Vector3 seatedCamera;
        Quaternion seatedRotation;
        Vector2 grabAnchorNormalized, dropAnchorNormalized, lastUV;
        bool gesturePinned,orbiting,paletteOpen,paintingSample;
        int paletteDrag=-1;
        Vector2 lastPaintScreen;
        WorkshopToolProp hovered,heldProp;
        readonly FoldGuideRaster guideRaster=new FoldGuideRaster();
        Panel lastPanel;
        bool lastFront;
        Tool tool;
        Color32 markerColor=new Color32(187,46,87,255);
        Color32 draftMarkerColor;
        public int StepIndex=>step;
        public bool Ready=>started;
        public static int StepCount=>FrogPaper.Recipe.Length;
        WorkshopTemplate active = WorkshopTemplates.Frog;
        IFoldSequence sequence => active.Folds;
        public bool Finished=>step>=sequence.Count;
        public bool IsStanding=>Finished;
        public bool Reversed=>reversed;
        public Tool SelectedTool=>tool;
        public Color32 SelectedMarkerColor=>markerColor;
        public PaperInk InkSurfaces=>ink;
        public float FoldProgress=>progress;
        public bool IsDragging=>dragging;
        public bool IsSnapping=>snapping;
        public Transform PaperTransform=>sheet;
        public bool IsOrbiting=>orbiting;
        public bool IsPaletteOpen=>paletteOpen;

        public void Configure(Camera cam,Material template)
        {
            deskCamera=cam; paperTemplate=template;
        }

        void Awake()
        {
            if(!deskCamera) deskCamera=Camera.main;
            if(deskCamera){seatedCamera=deskCamera.transform.position;seatedRotation=deskCamera.transform.rotation;}
            sheet=new GameObject("Лист • один квадрат 210 мм").transform;
            sheet.SetParent(transform,false);
            var holder=new GameObject("Paper panels");
            faceRoot=holder.transform;
            faceRoot.SetParent(sheet,false);
            InitializeView();
            NewInk();
            PreviewFrog();
            PreparePresentation();
            PrepareDesk();
            if(Cue==Lesson.Welcome)sheet.gameObject.SetActive(false);
        }

        // A fold separates edits made at different stages, even when Backspace
        // explicitly unfolds the model while retaining its decorations.
        readonly List<(int stage,System.Action restore)> edits=new();
        int oldestStage;

        void Remember(System.Action restore)
        {
            if(restore==null)return;
            edits.Add((step,restore));
            // Do not skip over a discarded stroke and unfold the paper underneath it.
            if(edits.Count>64){oldestStage=edits[0].stage;edits.RemoveAt(0);}
        }

        public void UndoEdit()
        {
            if(!CanAdjustView)return;
            StopMotion();
            if(edits.Count==0||edits[^1].stage<step)
            {
                if(step<=oldestStage)return;
                if(tool!=Tool.Fold)ReturnTool();
                UndoStep();
                return;
            }
            edits[^1].restore();
            edits.RemoveAt(edits.Count-1);
            ink.Apply();
            Sound(Fx.Clear);
        }

        void NewInk(PaperInk saved=null)
        {
            edits.Clear();oldestStage=0;
            ink?.Dispose();
            if(faceFront) Destroy(faceFront);
            if(faceBack) Destroy(faceBack);
            ink=saved??new PaperInk(active.Kind);
            faceFront=Material("Mint paper",ink.Texture(true),Color.white);
            faceBack=Material("Lime paper",ink.Texture(false),Color.white);
        }

        Material Material(string label,Texture texture,Color color)
        {
            var m=paperTemplate ? new Material(paperTemplate) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.name=label;
            m.SetColor("_BaseColor",color);
            m.SetTexture("_BaseMap",texture);
            m.SetFloat("_Smoothness",.18f);
            return m;
        }

        public void StartFrog() => BeginTemplate(WorkshopTemplates.Frog);

        void BeginTemplate(WorkshopTemplate item)
        {
            if(started||!inventory.Owns(item))return;
            active=item;
            if(!FoldingFrog)NewInk();
            menu=Menu.None;
            started=true;
            sheet.gameObject.SetActive(true);
            tool=Tool.Fold;
            confirmRestart=false;
            RestoreStep(0);
            deskCamera.transform.SetPositionAndRotation(seatedCamera,seatedRotation);
        }

        void Restart()
        {
            SetHeldProp(null);
            tool=Tool.Fold; confirmRestart=paletteOpen=false;
            ClearControls();
            finishCameraTime=1f;
            deskCamera.transform.SetPositionAndRotation(seatedCamera,seatedRotation);
            NewInk(); stickerPlaced=false; RestoreStep(0);
            Sound(Fx.Page);
        }

        public WorkshopToolProp HoverAtScreen(Vector2 screen,bool leftDown=false)
        {
            var gui=ToGui(screen);cursor=gui;
            UpdateFoldHover();
            if(started&&!stickerDrag&&!snapping&&!dragging&&!drawing&&!orbiting&&!leftDown&&!InHud(gui)&&TryPickTool(screen,out var prop))
                Hover(prop);
            else Hover(null);
            return hovered;
        }

        void Hover(WorkshopToolProp prop)
        {
            if(hovered==prop)return;
            if(hovered)hovered.SetHover(false);
            hovered=prop;
            if(hovered){hovered.SetHover(true);NoteHover(hovered.Tool);}
        }

        void LateUpdate() { ink?.Apply(); UpdateDesk(); }

        void SetHeldProp(WorkshopToolProp prop)
        {
            if(heldProp && heldProp.Visual)heldProp.Visual.gameObject.SetActive(true);
            heldProp=prop;
            if(heldProp && heldProp.Visual)heldProp.Visual.gameObject.SetActive(false);
        }

        void PickTool(Tool next, WorkshopToolProp prop=null)
        {
            if(stickerDrag||dragging||snapping||orbiting||confirmRestart) return;
            if(!prop && next!=Tool.Fold)
                foreach(var candidate in implements)
                    if(candidate.Tool==next){prop=candidate;break;}
            if(next!=Tool.Fold&&Finished&&NeedsTool)requestedZoom=1;
            if(tool!=next)sizeChosen=colorChosen=wheelTouched=false;
            SetHeldProp(prop);
            drawing=false; lastPanel=null;paintingSample=false; wrongWay=false; tool=next; Sound(next==Tool.Fold?Fx.Drop:Fx.Pick); menu=Menu.None;
        }

        bool Hit(Vector2 screen,out PaperRayPick.Surface hit,out Panel panel)
            => Hit(deskCamera.ScreenPointToRay(screen),out hit,out panel);

        bool Hit(Ray ray,out PaperRayPick.Surface hit,out Panel nearest)
        {
            hit=default;nearest=null;float best=1.5f;
            foreach(var p in panels)
            {
                if(!p||!p.isActiveAndEnabled)continue;
                var tr=p.transform;
                var local=new Ray(tr.InverseTransformPoint(ray.origin),tr.InverseTransformDirection(ray.direction));
                // Geometry is metre-scaled by design. Bounds reject panels before triangle traversal.
                if(!p.Mesh.bounds.IntersectRay(local))continue;
                var points=p.Points;var ix=p.Triangles;
                for(int i=0;i<ix.Length;i+=3)
                {
                    int ia=ix[i],ib=ix[i+1],ic=ix[i+2];
                    var a=points[ia];var b=points[ib];var c=points[ic];
                    if(!PaperRayPick.IntersectFacing(local,a,b,c,out var length,out var weights))continue;
                    var actual=tr.TransformPoint(local.GetPoint(length));
                    var distance=Vector3.Dot(actual-ray.origin,ray.direction);
                    if(distance>=best||distance<=0)continue;
                    bool edge=i>=p.TopIndexCount+p.BottomIndexCount;
                    bool top=edge?i<p.TopIndexCount+p.BottomIndexCount+p.UpperEdgeIndexCount:i<p.TopIndexCount;
                    // Sub-millimetre rims fall below Vector3.Normalize's area threshold.
                    // Each flat triangle has a unit normal stored on its own vertices.
                    var norm=tr.TransformDirection(p.Normals[ia]);
                    var uv=p.UV[ia]*weights.x+p.UV[ib]*weights.y+p.UV[ic]*weights.z;
                    hit=new PaperRayPick.Surface(actual,norm,uv,distance,top==p.FrontUp,edge);
                    nearest=p;best=distance;
                }
            }
            return nearest!=null;
        }

        public bool TryPickPaper(Ray ray,out PaperRayPick.Surface hit) => Hit(ray,out hit,out _);

        bool TryPickTool(Vector2 screen,out WorkshopToolProp prop)
        {
            prop=null;
            var ray=deskCamera.ScreenPointToRay(screen);
            if(!Physics.Raycast(ray,out var item,1.5f,1<<WorkshopToolProp.PickLayer))return false;
            if(Hit(ray,out var paper,out _)&&paper.Distance+0.0005f<item.distance)return false;
            prop=item.collider.GetComponent<WorkshopToolProp>();return prop!=null;
        }

        public bool TakeToolAtScreen(Vector2 screen)
        {
            if(!started||stickerDrag||drawing||dragging||snapping||orbiting||confirmRestart||paletteOpen||!TryPickTool(screen,out var prop))return false;
            if(prop==heldProp){ReturnTool();return true;}
            PickTool(prop.Tool,prop);
            if(prop.Tool==Tool.Marker)markerColor=prop.Ink;
            Hover(null);
            return true;
        }

        public bool StrokeAtScreen(Vector2 screen,Tool selected)
        {
            if(stickerDrag||dragging||snapping||paletteOpen||orbiting||!Hit(screen,out var hit,out _)) return false;
            ink.BeginStroke();
            if (ink.Stroke(hit.Front,hit.UV,hit.UV,selected,selected==Tool.Pencil?graphite:markerColor,widths[(int)selected]))
                StrokeSound(selected);
            Remember(ink.EndStroke());
            ink.Apply();return true;
        }

        void Paint(Vector2 screen)
        {
            var from=paintingSample?lastPaintScreen:screen;
            if(paintingSample&&(screen-from).sqrMagnitude<.36f)return;
            int samples=Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(from,screen)/4f),1,18);
            for(int j=1;j<=samples;j++)
            {
                var point=Vector2.Lerp(from,screen,j/(float)samples);
                if(InHud(ToGui(point))||!Hit(point,out var hit,out var panel))
                {lastPanel=null;continue;}
                bool continuous=lastPanel&&lastFront==hit.Front&&(lastUV-hit.UV).sqrMagnitude<.004f;
                if(!continuous||(lastUV-hit.UV).sqrMagnitude>.0000004f)
                {
                    if(ink.Stroke(hit.Front,continuous?lastUV:hit.UV,hit.UV,tool,PaintColor,widths[(int)tool]))
                        Drew(tool);
                }
                lastUV=hit.UV;lastPanel=panel;lastFront=hit.Front;
            }
            lastPaintScreen=screen;paintingSample=true;
        }

        public void OpenMarkerPalette()
        {
            if(!started||stickerDrag||dragging||drawing||snapping||orbiting||confirmRestart||paletteOpen)return;
            PickTool(Tool.Marker);
            draftMarkerColor=markerColor;paletteOpen=true;paletteDrag=-1;Hover(null);
        }

        public void SetDraftMarkerRgb(byte r,byte g,byte b)
        {
            if(paletteOpen)draftMarkerColor=new Color32(r,g,b,255);
        }

        public void ApplyMarkerPalette()
        {
            if(!paletteOpen)return;
            if(wheelTouched&&sizeChosen)colorChosen=true;
            if(tool==Tool.Pencil)graphite=draftMarkerColor;else markerColor=draftMarkerColor;
            CancelMarkerPalette();
            Sound(Fx.Tap);
        }

        public void CancelMarkerPalette()
        {
            wheelTouched=false;paletteOpen=false;paletteDrag=-1;
        }

        public void SetFinishedFace(bool eyes,bool mouth)
        {
            if(!Finished||!FoldingFrog||dragging||drawing||orbiting||paletteOpen)return;
            bool oldEyes=ink.EyesEnabled,oldMouth=ink.MouthEnabled;
            if(oldEyes==eyes&&oldMouth==mouth)return;
            Remember(()=>ink.SetFace(oldEyes,oldMouth));
            ink.SetFace(eyes,mouth);
            Sound(Fx.Tap);
        }

        void OnDestroy()
        {
            SetHeldProp(null);
            restoreDesk?.Invoke(true);
            ReleaseDesk();
            ink?.Dispose();
            if(portraitTexture)Destroy(portraitTexture);
            if(profileCutout)Destroy(profileCutout);
            if(ReturnToChapter==null)Comic.Clear();
            foreach(var photo in prints)if(photo)Destroy(photo);
            guideRaster.Release();
            if(faceFront) Destroy(faceFront);
            if(faceBack) Destroy(faceBack);
        }
    }
}
