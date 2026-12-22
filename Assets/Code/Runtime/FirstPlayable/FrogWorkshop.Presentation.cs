using Fx = Origami.Runtime.Cue;
using UnityEngine;

namespace Origami.Runtime.FirstPlayable
{
    public sealed partial class FrogWorkshop
    {
        bool helpOpen;
        float fly=1f, hop=-1f;
        Vector3 launchPoint, cameraFrom;
        Quaternion lookFrom;
        PaperSound sounds;
        bool PresentationBusy=>fly<1 || hop>=0 || finishCameraTime<1;
        public bool IsJumping=>hop>=0;

        void PreparePresentation()
        {
            if (Application.isPlaying) sounds=gameObject.AddComponent<PaperSound>();
            if(!deskCamera)return;
            lookFrom=Quaternion.Euler(73,29,0);
            cameraFrom=new Vector3(0,.01f,0)-lookFrom*new Vector3(.055f,0,.232f);
            deskCamera.transform.SetPositionAndRotation(cameraFrom,lookFrom);
        }

        void Sound(Fx cue)
        {
            if (sounds) sounds.Play(cue);
        }

        void ToggleHelp()
        {
            if(paletteOpen||confirmRestart||snapping||dragging||PresentationBusy)return;
            helpOpen=!helpOpen;Hover(null);Sound(Fx.Tap);
        }
        void StartFromTitle()
        {
            if(started||helpOpen)return;
            BeginTemplate(active);fly=0f;
            Sound(Fx.Page);
            deskCamera.transform.SetPositionAndRotation(cameraFrom,lookFrom);
        }

        void OnStepCommitted()
        {
            if(Finished){
                Folded();
                cameraFrom=deskCamera.transform.position;
                lookFrom=deskCamera.transform.rotation;
                Zoom=requestedZoom=1;ApplyLens();
                if(FoldingFrog)ink.SetFace(true,false);
                else if(active==WorkshopTemplates.Helper)ink.SetFace(false,true);
            }
            Sound(Finished?Fx.Finish:Fx.Fold);
        }
        public void UndoStep()
        {
            if(editing!=null||!CanAdjustView||step<1||tool!=PaperInk.Tool.Fold)return;
            StopMotion();tool=PaperInk.Tool.Fold;
            if(Finished){
                if(Cue!=Lesson.None&&Cue!=Lesson.Done)Cue=Lesson.Fold;
                ClearControls();finishCameraTime=1f;
            }
            oldestStage=Mathf.Min(oldestStage,step-1);
            for(int i=edits.Count-1;i>=0&&edits[i].stage==step;i--)
                edits[i]=(step-1,edits[i].restore);
            RestoreStep(step-1);
            deskCamera.transform.SetPositionAndRotation(WorkingCamera(),seatedRotation);
            Sound(Fx.Unfold);
        }
        Bounds stepBounds;

        Vector3 WorkingCamera()
        {
            float ratio=sequence.CameraScale(step);
            var centre=Vector3.zero;
            if(sequence is PaperSequence)
            {
                // Both the starting sheet and the destination must fit before the hand moves.
                centre=stepBounds.center;
                centre.y=0;
                var extent=stepBounds.extents;
                float fit=Mathf.Max(extent.x*.78f,extent.z)/FrogPaper.Radius;
                ratio=Mathf.Clamp(fit,.49f,ratio);
            }
            return centre+Vector3.Lerp(new Vector3(0,.004f,-.006f),seatedCamera,ratio);
        }

        public void Jump()
        {
            if(!Finished||!CanAdjustView||!FoldingFrog)return;
            CompleteVisit();
            StopMotion();hop=0;launchPoint=transform.localPosition;Sound(Fx.Jump);
        }

        // Keep the near foot above the save tab at the default detail zoom.
        Vector3 DetailPosition=>sequence switch {
            HelperSequence _=>new Vector3(-.026f,.082f,-.235f),
            TurtleSequence _=>new Vector3(-.112f,.135f,-.151f),
            CraneSequence _=>new Vector3(-.163f,.193f,-.182f),
            LionSequence _=>new Vector3(.097f,.089f,-.218f),
            _=>new Vector3(-.022f,.1804f,-.0418f)
        };
        Vector3 DetailCenter=>sequence switch {
            HelperSequence _=>new Vector3(0,.050f,0),
            TurtleSequence _=>new Vector3(0,.022f,-.009f),
            CraneSequence _=>new Vector3(0,.043f,0),
            LionSequence _=>new Vector3(0,.04f,0),
            _=>new Vector3(0,.011f,0)
        };
        Quaternion DetailRotation=>Quaternion.LookRotation(DetailCenter-DetailPosition);

        void UpdatePresentation()
        {
            float dt=Time.unscaledDeltaTime;
            if(!started)return;
            if(fly<1||finishCameraTime<1){
                bool title=fly<1;
                float k=title?fly=Mathf.Min(1,fly+dt*1.9f):finishCameraTime=Mathf.Min(1,finishCameraTime+dt*2);
                k=Mathf.SmoothStep(0,1,k);
                var pos=title?seatedCamera:DetailPosition;
                var rot=title?seatedRotation:DetailRotation;
                deskCamera.transform.SetPositionAndRotation(Vector3.Lerp(cameraFrom,pos,k),Quaternion.Slerp(lookFrom,rot,k));
            }
            else if(!Finished&&!dragging&&!snapping&&!orbiting&&!drawing)
            {
                var goal=WorkingCamera();
                var tr=deskCamera.transform;
                if(tr.position!=goal) tr.position=Vector3.MoveTowards(tr.position,goal,dt*.47f);
            }
            if(hop<0)return;
            float last=hop;hop+=dt;
            float f=Mathf.Clamp01((hop-.125f)/.28f);
            float bend=hop<.125f?Mathf.SmoothStep(0,1,hop/.125f):Mathf.Clamp01(1-f*7);
            if(hop>.405f)bend=.43f*Mathf.Clamp01(1-(hop-.405f)/.118f);
            CompressFrog(bend);PlaceSheet();
            float height=4*f*(1-f);
            var dir=Vector3.ProjectOnPlane(sheet.localRotation*Vector3.forward,Vector3.up).normalized;
            transform.localPosition=launchPoint+Vector3.up*(.039f*height)+dir*(.028f*Mathf.SmoothStep(0,1,f));
            if(contact)contact.sharedMaterial.SetFloat("_Density",.38f*Mathf.Exp(-60*transform.localPosition.y+60*homePosition.y));
            if(last<.405f&&hop>=.405f)Sound(Fx.Land);
            if(hop>.52f){
                // A smaller rebound returns the paper to its working position.
                float u=Mathf.SmoothStep(0,1,(hop-.52f)/.34f);
                transform.localPosition=Vector3.Lerp(launchPoint+dir*.028f,launchPoint,u)+Vector3.up*(.059f*u*(1-u));
                if(u>=1){hop=-1;CompressFrog(0);PlaceSheet();}
            }
        }
    }
}
