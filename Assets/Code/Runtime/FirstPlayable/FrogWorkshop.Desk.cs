using UnityEngine;
using Tool=Origami.Runtime.FirstPlayable.PaperInk.Tool;

namespace Origami.Runtime.FirstPlayable
{
    public sealed partial class FrogWorkshop
    {
        enum Menu { None, Templates, Supplies }
        public enum Lesson { None, Welcome, Select, Fold, Sticker, Marker, Pencil, Eraser, Return, Done }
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
        float hintUntil,hoverUntil,doneUntil;
        readonly float[] lifts=new float[3];
        public bool ArrowVisible=>hoverFold&&!dragging&&!snapping;
        public string PullHint=>dragging&&Time.unscaledTime<hintUntil?pull:null;
        string pull,hoverTip;

        void PrepareDesk()
        {
            // A preview run shows the lesson without consuming the local player's visit.
            bool previewVisit=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-previewWorkshop")>=0;
            Cue=!previewVisit&&PlayerPrefs.HasKey(VisitKey)?Lesson.None:Lesson.Welcome;
            if(!previewVisit&&Cue==Lesson.Welcome)
            {
                PlayerPrefs.SetInt(VisitKey,1);
                PlayerPrefs.Save();
            }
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

        void ReleaseDesk(){if(wheel)Destroy(wheel);}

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
            if(started){pending=item;confirmRestart=true;return;}
            active=item;
            if(Cue==Lesson.Select)Cue=Lesson.Fold;
            StartFromTitle();
        }

        void Folded()
        {
            if(Cue==Lesson.Fold)Cue=Lesson.Sticker;
        }

        void Drew(Tool used)
        {
            if(Cue==Lesson.Marker&&used==Tool.Marker)Cue=Lesson.Pencil;
            else if(Cue==Lesson.Pencil&&used==Tool.Pencil)Cue=Lesson.Eraser;
            else if(Cue==Lesson.Eraser&&used==Tool.Eraser)Cue=Lesson.Return;
        }

        void ReturnTool()
        {
            PickTool(Tool.Fold);
            if(Cue==Lesson.Return){Cue=Lesson.Done;doneUntil=Time.unscaledTime+3;}
        }

        void NoteHover(Tool next)
        {
            if(next==Tool.Fold||seenTools[(int)next]||tool!=Tool.Fold)return;
            seenTools[(int)next]=true;
            hoverTip="Нажми, чтобы взять";
            hoverUntil=Time.unscaledTime+2.2f;
        }

        void BeginHint(Vector2 d)
        {
            int k=Mathf.RoundToInt(Mathf.Atan2(d.y,d.x)*4/Mathf.PI);
            pull=k switch {
                0=>"Тяни вправо!",1=>"Тяни вправо и вниз!",2=>"Тяни вниз!",3=>"Тяни влево и вниз!",
                -1=>"Тяни вправо и вверх!",-2=>"Тяни вверх!",-3=>"Тяни влево и вверх!",_=>"Тяни влево!"
            };
            hintUntil=Time.unscaledTime+1.25f;
        }

        // At close range the physical tray leaves the camera. Its fold-out case
        // stays in the margin, with the same tool state as the desk objects.
        bool Pocket => started && (Finished || step>=11 || Zoom>1.04f || tool!=Tool.Fold);
        bool OnTray(Vector2 screen)
        {
            if(implements.Length==0)return false;
            var tray=implements[0].transform.parent;
            var ray=deskCamera.ScreenPointToRay(screen);
            if(!new Plane(tray.up,tray.position).Raycast(ray,out var distance))return false;
            var point=tray.InverseTransformPoint(ray.GetPoint(distance));
            return Mathf.Abs(point.x)<.051f&&Mathf.Abs(point.z)<.109f;
        }

        void UpdateDesk()
        {
            if(Cue==Lesson.Done&&Time.unscaledTime>=doneUntil)Cue=Lesson.None;
            for(int i=0;i<slots.Length;i++)
            {
                bool near=Pocket&&tool==Tool.Fold&&Slot(i).Contains(cursor)&&!paletteOpen&&!stickerDrag;
                lifts[i]=Mathf.MoveTowards(lifts[i],near?1:0,Time.unscaledDeltaTime*8);
            }
            UpdateFoldHover();
        }

        void UpdateFoldHover()
        {
            hoverFold=false;
            if(!started||menu!=Menu.None||stickerDrag||PresentationBusy||helpOpen||paletteOpen||confirmRestart)return;
            if(Pocket)
                for(int i=0;i<slots.Length;i++)if(Slot(i).Contains(cursor))NoteHover(slots[i]);
            if(!CanFold()||IsViewMoving||InHud(cursor))return;
            var screen=new Vector2(cursor.x*Scale,Screen.height-cursor.y*Scale);
            if(TryGetFoldGuide(Screen.width,Screen.height,out var frame))
                hoverFold=Vector2.Distance(cursor*Scale,frame.Start)<=29*Scale ||
                    (Hit(screen,out _,out var panel)&&panel.Moves);
        }

        // Resolve the camera's right/up basis in original sheet coordinates.
        // The decal then follows the same material through rotation and undo.
        void DropSticker(Vector2 screen)
        {
            stickerDrag=false;
            if(InHud(ToGui(screen))||!Hit(screen,out var hit,out var panel)||hit.Edge)return;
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
            (hit.Front?faceBack:faceFront).SetVector("_Stamp",Vector4.zero);
            float width=Finished?.148f:.29f;
            material.SetTexture("_Foil",foil);
            material.SetVector("_Axes",new Vector4(right.x,right.y,up.x,up.y));
            material.SetVector("_Stamp",new Vector4(hit.UV.x,hit.UV.y,width,width*.32f));
            stickerPlaced=true;
            if(Cue==Lesson.Sticker)Cue=Lesson.Marker;
            Sound(tick);
        }
    }
}
