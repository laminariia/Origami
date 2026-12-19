using UnityEngine;

namespace Origami.Runtime.FirstPlayable
{
    public sealed partial class FrogWorkshop
    {
        bool helpOpen;
        float fly=1f, hop=-1f;
        Vector3 launchPoint, cameraFrom;
        Quaternion lookFrom;
        AudioSource sounds;
        AudioClip foldSound, tick, finishSound, land;
        bool PresentationBusy=>fly<1 || hop>=0 || finishCameraTime<1;
        public bool IsJumping=>hop>=0;

        void PreparePresentation()
        {
            if(!deskCamera)return;
            lookFrom=Quaternion.Euler(73,29,0);
            cameraFrom=new Vector3(0,.01f,0)-lookFrom*new Vector3(.055f,0,.232f);
            deskCamera.transform.SetPositionAndRotation(cameraFrom,lookFrom);
            sounds=gameObject.AddComponent<AudioSource>();sounds.playOnAwake=false;
            foldSound=Foley("Шелест",.235f,1);
            tick=Foley("Касание",.056f,0);
            finishSound=Foley("Лягушка",.75f,2);
            land=Foley("Прыжок",.12f,3);
        }

        static AudioClip Foley(string name,float length,int kind)
        {
            const int hz=24000;
            var samples=new float[(int)(hz*length)];
            var random=new System.Random(33+kind);
            float low=0,slow=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)hz,u=t/length,n=(float)random.NextDouble()*2-1;
                low+=(n-low)*.65f;slow+=(low-slow)*.16f;
                float Pulse(float center,float spread)=>Mathf.Exp(-Mathf.Pow((u-center)/spread,2));
                float Note(float start,float tone){
                    float a=t-start;
                    return a<=0?0:Mathf.Sin(a*tone*Mathf.PI*2)*Mathf.Exp(-9*a)*Mathf.Min(1,a*210);
                }
                samples[i]=Mathf.Clamp01(Mathf.Min(t,length-t)*210)*(kind switch{
                    1=>(low-slow)*(.13f*Pulse(.35f,.2f)+.22f*Pulse(.68f,.075f)+.08f*Pulse(.82f,.028f)),
                    2=>.17f*(Note(0,523)+Note(.092f,659)+Note(.19f,784)+Note(.29f,1046)),
                    3=>.32f*slow*Pulse(.2f,.17f)+.12f*Note(0,164),
                    _=>.18f*low*Pulse(.23f,.16f)+.07f*Note(0,580)
                });
            }
            var clip=AudioClip.Create(name,samples.Length,1,hz,false);
            clip.SetData(samples,0);
            return clip;
        }
        void ReleaseSounds()
        {
            if(tick)Destroy(tick);if(land)Destroy(land);
            if(foldSound)Destroy(foldSound);if(finishSound)Destroy(finishSound);
        }
        void Sound(AudioClip clip)
        {
            if(sounds&&clip&&Application.isPlaying)sounds.PlayOneShot(clip,.61f);
        }
        void ToggleHelp()
        {
            if(paletteOpen||confirmRestart||snapping||dragging||PresentationBusy)return;
            helpOpen=!helpOpen;Hover(null);Sound(tick);
        }
        void StartFromTitle()
        {
            if(started||helpOpen)return;
            BeginTemplate(active);fly=0f;
            Sound(foldSound);
            deskCamera.transform.SetPositionAndRotation(cameraFrom,lookFrom);
        }

        void OnStepCommitted()
        {
            if(Finished){
                Folded();
                cameraFrom=deskCamera.transform.position;
                lookFrom=deskCamera.transform.rotation;
                Zoom=requestedZoom=1;ApplyLens();
                ink.SetFace(true,false);
            }
            Sound(Finished?finishSound:foldSound);
        }
        public void UndoStep()
        {
            if(!CanAdjustView||step<1||tool!=PaperInk.Tool.Fold)return;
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
            Sound(foldSound);
        }
        Vector3 WorkingCamera()
        {
            float ratio=sequence.CameraScale(step);
            return Vector3.Lerp(new Vector3(0,.004f,-.006f),seatedCamera,ratio);
        }

        public void Jump()
        {
            if(!Finished||!CanAdjustView)return;
            CompleteVisit();
            StopMotion();hop=0;launchPoint=transform.localPosition;Sound(foldSound);
        }

        // Keep the near foot above the save tab at the default detail zoom.
        static readonly Vector3 DetailPosition=new Vector3(-.022f,.1804f,-.0418f);
        static readonly Quaternion DetailRotation=Quaternion.LookRotation(new Vector3(0,.011f,0)-DetailPosition);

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
            if(last<.405f&&hop>=.405f)Sound(land);
            if(hop>.52f){
                // A smaller rebound returns the paper to its working position.
                float u=Mathf.SmoothStep(0,1,(hop-.52f)/.34f);
                transform.localPosition=Vector3.Lerp(launchPoint+dir*.028f,launchPoint,u)+Vector3.up*(.059f*u*(1-u));
                if(u>=1){hop=-1;CompressFrog(0);PlaceSheet();}
            }
        }
    }
}
