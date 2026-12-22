using Fx = Origami.Runtime.Cue;
using UnityEngine;
using Tool=Origami.Runtime.FirstPlayable.PaperInk.Tool;

namespace Origami.Runtime.FirstPlayable
{
    public sealed partial class FrogWorkshop
    {
        [SerializeField] Font fontDisplay,fontText,fontStrong;
        static readonly Color Ink=Comic.Ink,Cream=Comic.Snow,Plum=new Color32(78,48,108,255),
            Soft=new Color32(232,228,222,255),Red=new Color32(177,38,64,255),Gray=Comic.Steel;
        readonly Comic.Hover hoverFX=new Comic.Hover();
        Rect Safe=>Screen.safeArea;
        float Scale=>Mathf.Max(.12f,Mathf.Min(Safe.width/1050f,Safe.height/710f));
        float W=>Safe.width/Scale;
        float H=>Safe.height/Scale;
        Vector2 Origin=>new Vector2(Safe.xMin,Screen.height-Safe.yMax);
        Matrix4x4 HudMatrix=>Matrix4x4.TRS(Origin,Quaternion.identity,new Vector3(Scale,Scale,1));
        Vector2 ToGui(Vector2 screen)=>(new Vector2(screen.x,Screen.height-screen.y)-Origin)/Scale;

        Rect GuideSafeArea => new Rect(44,128,W-88,H-174);
        Rect Templates => new Rect(18,18,200,47);
        Rect Supplies => new Rect(18,73,200,47);
        bool AlbumSupplies=>chapter!=null&&menu==Menu.Supplies;
        Rect Page => AlbumSupplies?new Rect(18,194,318,491):
            new Rect(18,started?200:144,243,menu==Menu.Templates?70+inventory.Available.Count*76:378);
        Rect Entry(int i)=>new Rect(32,Page.y+55+76*i,215,68);
        bool stickers;
        float listOffset;
        Rect Tab(int i)=>AlbumSupplies?new Rect(32+i*147,Page.y+14,142,39):new Rect(32+i*109,Page.y+14,104,39);
        Rect ListArea=>new Rect(32,Page.y+64,201,300);
        int TileCount=>stickers?4:2;
        const float TilePitch=155;
        float MaxOffset=>TileCount*TilePitch-10-ListArea.height;
        Rect Tile(int i)=>new Rect(32,ListArea.y+i*TilePitch-listOffset,201,TilePitch-10);
        void SelectTab(bool value){stickers=value;listOffset=0;supplyIndex=value?0:(int)ink.Stock;}
        Rect Brush=>new Rect(W-206,H-(tool==Tool.Eraser?122:174),188,tool==Tool.Eraser?104:156);
        Rect CloseTool=>new Rect(Brush.xMax-41,Brush.y+6,34,32);
        Rect SizeDot(int i)=>new Rect(Brush.x+12+i*56,Brush.y+46,52,44);
        Rect PaintButton=>new Rect(Brush.x+12,Brush.y+98,164,45);
        Rect Circle=>new Rect(W-414,H*.5f-98,196,196);
        Rect BlackSwatch=>new Rect(Circle.xMax+14,Circle.center.y-29,60,58);
        Rect PaletteRect=>new Rect(Circle.x-20,Circle.y-58,310,333);
        Rect PaletteConfirm=>new Rect(Circle.x,Circle.yMax+15,270,46);
        Rect Dialog=>new Rect(W*.5f-246,H*.5f-120,492,240);
        Rect StartOver=>new Rect(Dialog.x+24,Dialog.y+157,212,51);
        Rect KeepWork=>new Rect(Dialog.x+256,Dialog.y+157,212,51);
        Rect Turn=>new Rect(W-180,18,162,47);
        Rect Choice(int i)=>new Rect(W-247+i*117,74,111,36);
        bool InHud(Vector2 p)=>ClaimOpen||naming||journal||leaving||!started||
            (NotebookButton.Contains(p))||LeaveButton.Contains(p)||(Finished&&SaveButton.Contains(p))||(ShowAstraButton&&AstraButton.Contains(p))||
            helpOpen||confirmRestart||paletteOpen||Templates.Contains(p)||Supplies.Contains(p)||
            (menu!=Menu.None&&Page.Contains(p))||Turn.Contains(p)||(ShowFaceButtons&&(Choice(0).Contains(p)||Choice(1).Contains(p)))||
            (tool!=Tool.Fold&&Brush.Contains(p));
        bool ShowFaceButtons=>Finished&&(FoldingFrog||active==WorkshopTemplates.Helper);

        void HandlePalette(Vector2 p,bool press,bool down)
        {
            if(press&&PaletteConfirm.Contains(p)){ApplyMarkerPalette();return;}
            if(press&&!PaletteRect.Contains(p)){CancelMarkerPalette();ReturnTool();return;}
            if(press&&BlackSwatch.Contains(p))
            {
                paletteDrag=-1;wheelTouched=true;
                draftMarkerColor=new Color32(0,0,0,255);
                Sound(Fx.Tap);return;
            }
            var d=(p-Circle.center)/Circle.width*2;
            if(press&&d.magnitude<=1){paletteDrag=0;wheelTouched=true;}
            if(paletteDrag==0)
            {
                d.y=-d.y;
                draftMarkerColor=WheelColor(Vector2.ClampMagnitude(d,1));
                if(!down)paletteDrag=-1;
            }
        }

        bool HandleHud(Vector2 p)
        {
            if(helpOpen){ToggleHelp();return true;}
            if(confirmRestart)
            {
                if(StartOver.Contains(p)){
                    active=pending;Restart();
                    if(Cue!=Lesson.None&&Cue!=Lesson.Done)Cue=Lesson.Fold;
                }
                if(KeepWork.Contains(p))confirmRestart=false;
                return true;
            }
            if(started&&!CanAdjustView)return true;
            if(editing!=null)
            {
                if(LeaveButton.Contains(p)){EndEditing(false);return true;}
                if(NotebookButton.Contains(p)||Templates.Contains(p))return true;
                if(SaveButton.Contains(p)){EndEditing(true);return true;}
            }
            if(LeaveButton.Contains(p)){LeaveWorkshop();return true;}
            if(ShowAstraButton&&AstraButton.Contains(p)){OpenAstraMain();return true;}
            if(Finished&&SaveButton.Contains(p)){OpenNotebook(true);return true;}
            if(NotebookButton.Contains(p)){OpenNotebook(false);return true;}
            if((Templates.Contains(p)||Supplies.Contains(p))&&tool!=Tool.Fold)ReturnTool();
            if(Templates.Contains(p))
            {
                if(TurtleLesson){Choose(active);return true;}
                Visit();menu=menu==Menu.Templates?Menu.None:Menu.Templates; Sound(Fx.Page);return true;
            }
            if(started&&!TurtleLesson&&Supplies.Contains(p))
            {
                SelectTab(false);menu=menu==Menu.Supplies?Menu.None:Menu.Supplies;Sound(Fx.Page);return true;
            }
            if(menu!=Menu.None)
            {
                if(!Page.Contains(p)){menu=Menu.None;return true;}
                if(menu==Menu.Templates)
                {
                    for(int i=0;i<inventory.Available.Count;i++)
                        if(Entry(i).Contains(p)){Choose(inventory.Available[i]);break;}
                }
                else
                {
                    if(Tab(0).Contains(p)||Tab(1).Contains(p))
                    {SelectTab(Tab(1).Contains(p));Sound(Fx.Tap);}
                    if(AlbumSupplies){PickSupply(p);return true;}
                    if(!ListArea.Contains(p))return true;
                    if(!stickers)
                    {
                        for(int i=0;i<2;i++)if(Tile(i).Contains(p))
                        {
                            bool lined=ink.Lined;
                            if(lined!=(i==1))Remember(()=>ink.SetLined(lined));
                            ink.SetLined(i==1);Sound(Fx.Page);
                            if(Cue==Lesson.Paper)Cue=Lesson.Sticker;
                        }
                    }
                    else if(stickerPlaced&&RemoveFoil.Contains(p))RemoveSticker(0);
                    else if(Tile(0).Contains(p)&&tool==Tool.Fold&&foil)
                    {draggedSticker=0;stickerDrag=true;menu=Menu.None;Sound(Fx.Pick);}
                }
                return true;
            }
            if(!started)return true;
            if(tool!=Tool.Fold&&Brush.Contains(p))
            {
                if(CloseTool.Contains(p)){ReturnTool();return true;}
                for(int i=0;i<3;i++)if(SizeDot(i).Contains(p)){sizeChosen=true;widths[(int)tool]=i;Sound(Fx.Tap);}
                if(tool!=Tool.Eraser&&PaintButton.Contains(p))
                {draftMarkerColor=PaintColor;paletteOpen=true;paletteDrag=-1;}
                return true;
            }
            if(Turn.Contains(p)){Flip();return true;}
            if(ShowFaceButtons){
                if(active==WorkshopTemplates.Helper)
                {
                    if(Choice(0).Contains(p)){SetFinishedFace(ink.LensCount!=1,false);return true;}
                    if(Choice(1).Contains(p)){SetFinishedFace(false,ink.LensCount!=2);return true;}
                    return InHud(p);
                }
                if(Choice(0).Contains(p)){if(Cue==Lesson.Eyes)Cue=Lesson.Mouth;SetFinishedFace(!ink.EyesEnabled,ink.MouthEnabled);return true;}
                if(Choice(1).Contains(p)){if(Cue==Lesson.Mouth)Cue=Lesson.Paper;SetFinishedFace(ink.EyesEnabled,!ink.MouthEnabled);return true;}
            }
            return InHud(p);
        }

        GUIStyle label;
        readonly GUIContent caption=new GUIContent();
        void Write(Rect r,string value,int size,Color color,Font face=null,bool center=false)
        {
            label??=new GUIStyle(GUI.skin.label){padding=new RectOffset(),wordWrap=false,clipping=TextClipping.Clip};
            label.richText=false;
            label.font=face==fontDisplay?fontStrong:face?face:fontText;label.fontSize=size;
            label.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            label.normal.textColor=color;
            caption.text=value;
            int min=Mathf.Min(size,size>=24?18:13);
            while(label.fontSize>min&&label.CalcSize(caption).x>r.width-3)label.fontSize--;
            if(label.CalcSize(caption).x>r.width-3)
            {
                int lo=0,hi=value.Length;
                while(hi-lo>1)
                {
                    int mid=(lo+hi)/2;
                    caption.text=value.Substring(0,mid)+"…";
                    if(label.CalcSize(caption).x<=r.width-3)lo=mid;else hi=mid;
                }
                if(lo>0&&char.IsHighSurrogate(value[lo-1]))lo--;
                caption.text=value.Substring(0,lo)+"…";
            }
            var matrix=GUI.matrix;
            if(face==fontDisplay)Comic.Italic(r.center.y);
            GUI.Label(r,caption,label);
            GUI.matrix=matrix;
        }
        static void Round(Rect r,Color color,float radius=10)
        {
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
        }
        void Card(Rect r,float radius=16)
        {
            Comic.Panel(r,Cream,Mathf.Clamp(radius*.29f,2,4));
        }
        void Button(Rect r,string value,bool selected=false,bool enabled=true,int size=16)
        {
            bool blocked=deletePrompt&&r!=CancelDelete&&r!=ConfirmDelete||
                paletteOpen&&r!=PaletteConfirm&&r!=BlackSwatch||helpOpen||
                confirmRestart&&!Dialog.Contains(r.center);
            bool over=enabled&&!blocked&&!stickerDrag&&(r.Contains(cursor)||Focused(r));
            bool keyboard=enabled&&!blocked&&Focused(r);
            if(keyboard)Comic.Paint(Pad(r,5),Comic.Mark.Cut,Comic.Pink);
            var box=hoverFX.Button(r,enabled,selected,over,false,reduceJournalMotion||!r.Contains(cursor),value.Length>0);
            if(value.Length==0)return;
            float margin=box.width>120?box.height*.41f:4;
            box.x+=margin;box.width-=2*margin;
            var old=GUI.matrix;
            if(selected||over)Comic.Italic(box.center.y);
            Write(box,value,size,enabled?Ink:Gray,fontStrong,true);
            GUI.matrix=old;
        }

        // Keep the pivot in logical desk coordinates even at non-unit UI scale.
        static void RotateUI(float angle, Vector2 pivot)
        {
            GUI.matrix=GUI.matrix*Matrix4x4.TRS(pivot,Quaternion.Euler(0,0,angle),Vector3.one)
                *Matrix4x4.Translate(-pivot);
        }
        static void Line(Vector2 a,Vector2 b,float width,Color color)
        {
            var old=GUI.matrix;var delta=b-a;
            RotateUI(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,a);
            Round(new Rect(a.x,a.y-width*.5f,delta.magnitude,width),color,width*.5f);
            GUI.matrix=old;
        }
        void Toolbar(Rect r,Texture2D icon,string text,bool selected)
        {
            bool enabled=!started||CanAdjustView;
            Button(r,"",selected,enabled);
            var badge=new Rect(r.x+10,r.y+5,37,36);
            if(r==NotebookButton)Comic.Journal(badge);
            else if(icon)
            {
                Comic.Paint(Pad(badge,2),Comic.Mark.Badge,selected?Comic.Coral:Comic.Mint);
                GUI.DrawTexture(Pad(badge,-2),icon,ScaleMode.ScaleToFit);
            }
            Write(new Rect(r.x+53,r.y,r.width-87,r.height),text,17,enabled?Ink:Gray,fontStrong);
            if(r==Turn||!enabled)return;
            Comic.Arrow(new Rect(r.xMax-34,r.center.y-7,18,14),selected?90:0,Gold);
        }

        static Color Gold=>Comic.Sun;
        static Color Berry=>new Color32(172,36,64,255);
        static Rect Pad(Rect r,float n)=>new Rect(r.x-n,r.y-n,r.width+2*n,r.height+2*n);
        static void Dot(Vector2 p,float r,Color color)=>Round(new Rect(p.x-r,p.y-r,2*r,2*r),color,r);
        static void Star(Vector2 p,float r,Color c)
        {
            Line(p-Vector2.up*r,p+Vector2.up*r,3,c);
            Line(p-Vector2.right*r,p+Vector2.right*r,3,c);
            Dot(p,r*.4f,c);
        }
        void OnGUI()
        {
            if(!deskCamera||leaving)return;
            if(naming||journal||ClaimOpen)QueueOverlayKey(Event.current);
            if(naming)
            {
                var before=GUI.matrix;
                GUI.matrix=HudMatrix;
                DrawNaming();
                GUI.matrix=before;
                return;
            }
            if(Event.current.type!=EventType.Repaint)return;
            var old=GUI.matrix;
            if(ClaimOpen)
            {
                GUI.matrix=HudMatrix;
                DrawAward();
                GUI.matrix=old;
                return;
            }
            if(journal)
            {
                GUI.matrix=HudMatrix;
                DrawNotebook();
                DrawNotice();
                GUI.matrix=old;
                return;
            }
            if(menu==Menu.None&&!helpOpen&&!confirmRestart&&!paletteOpen&&TryGetFoldGuide(Screen.width,Screen.height,out var guide)&&!guide.IsReverse)
            {
                if(ArrowVisible)guideRaster.Draw(guide,Screen.width,Screen.height,0);
                else if(!snapping)
                {
                    var p=dragging?guide.Target:guide.Start;
                    float radius=Scale*(10+Mathf.Sin(Time.unscaledTime*4)*1.4f);
                    Dot(p,radius+2,Ink);Dot(p,radius,Cream);
                    Dot(p,radius*(dragging?.24f+progress*.62f:.55f),Berry);
                }
            }
            GUI.matrix=HudMatrix;
            Button(LeaveButton,editing==null?LeaveLabel:"Отменить",false,!started||CanAdjustView,15);
            if(RetryPiece)
            {
                Button(SaveButton,FirstAction,true,true,19);
                DrawNotice();
                DrawNotes();
                GUI.matrix=old;
                return;
            }
            if(editing==null)Toolbar(NotebookButton,null,"Мои оригами",false);
            if(Finished)
            {
                if(ShowAstraButton)Button(AstraButton,"К столу",true,CanAdjustView,15);
                if(CanSave)Comic.Paint(Pad(SaveButton,6),Comic.Mark.Banner,Gold);
                Button(SaveButton,editing!=null?"Сохранить изменения":firstOrigami?FirstAction:"Сохранить оригами",true,CanSave,19);
            }
            if(editing!=null)
            {
                Card(Templates,4);
                Write(Templates,"«"+editing.Name+"»",18,Pen,fontStrong,true);
            }
            else Toolbar(Templates,templatesIcon,TurtleLesson?"Начать заново":"Схемы",menu==Menu.Templates);
            if(started)
            {
                if(!TurtleLesson)Toolbar(Supplies,decorationsIcon,"Украшения",menu==Menu.Supplies);
                Toolbar(Turn,flipIcon,"Оборот",reversed);
                if(ShowFaceButtons)
                {
                    Button(Choice(0),FoldingFrog?"Глаза":"Один глаз",FoldingFrog?ink.EyesEnabled:ink.LensCount==1,CanAdjustView);
                    Button(Choice(1),FoldingFrog?"Рот":"Два глаза",FoldingFrog?ink.MouthEnabled:ink.LensCount==2,CanAdjustView);
                }
                if(tool!=Tool.Fold)DrawBrush();
            }

            if(menu!=Menu.None)Book();
            if(paletteOpen||helpOpen||confirmRestart)
            {
                Round(new Rect(0,0,W,H),new Color(.14f,.09f,.18f,.32f),0);
                if(paletteOpen){
                    Card(PaletteRect);
                    Write(new Rect(Circle.x,Circle.y-49,270,36),"Выбери цвет",23,Ink,fontDisplay);
                    bool black=draftMarkerColor.r==0&&draftMarkerColor.g==0&&draftMarkerColor.b==0;
                    Button(BlackSwatch,"",black);
                    Dot(BlackSwatch.center,21,Cream);
                    Dot(BlackSwatch.center,18,Color.black);
                    Write(new Rect(BlackSwatch.x-6,BlackSwatch.yMax+4,72,26),"Чёрный",15,Ink,fontStrong,true);
                    GUI.DrawTexture(Circle,wheel);
                    if(paletteDrag==0)
                    {
                        var spot=Circle.center+Vector2.ClampMagnitude(cursor-Circle.center,Circle.width*.5f);
                        Dot(spot,10,Ink);Dot(spot,8,Cream);Dot(spot,6,draftMarkerColor);
                    }
                    Button(PaletteConfirm,"Готово",true);
                    Dot(PaletteConfirm.center+Vector2.right*101,13,Cream);
                    Dot(PaletteConfirm.center+Vector2.right*101,11,draftMarkerColor);
                }
                else if(helpOpen){
                    DrawHelpNote();
                }
                else {
                    var r=Dialog;Card(r);
                    Write(new Rect(r.x+24,r.y+21,454,54),"Начать с чистого листа?",30,Ink,fontDisplay);
                    Write(new Rect(r.x+26,r.y+88,441,30),FoldingTurtle?"Сгибы и рисунки исчезнут.":"Сгибы, стикер и рисунки исчезнут.",18,Gray);
                    Button(StartOver,"Начать заново");
                    Button(KeepWork,"Оставить работу",true);
                }
            }
            else if(stickerDrag)
            {
                if(draggedSticker==0)Foil(new Rect(cursor.x-78,cursor.y-25,156,50));
                else Badge(cursor,draggedSticker);
            }
            else if(tool!=Tool.Fold&&started&&!InHud(cursor))
            {
                Dot(cursor,5+Thickness*3,Cream);
                Dot(cursor,3+Thickness*3,tool==Tool.Eraser?Berry:(Color)PaintColor);
                ToolIcon(cursor+new Vector2(17,-19),tool,true);
            }
            if(!helpOpen&&!confirmRestart)DrawNotes();
            DrawNotice();
            GUI.matrix=old;
        }

        void DrawNotice()
        {
            if(Time.unscaledTime>=noticeUntil)return;
            var message=new Rect(W/2-270,H-128,540,42);
            Comic.Plate(message,Ink,2,Comic.Mark.Banner);
            Write(message,notice,16,Cream,fontStrong,true);
        }

        void Foil(Rect r)
        {
            GUI.DrawTexture(r,foil,ScaleMode.ScaleToFit);
            var t=Time.unscaledTime*3;
            Star(r.center+new Vector2(r.width*.38f,-r.height*.31f),5+3*Mathf.Sin(t),Color.white);
        }

        void Book()
        {
            var r=Page;
            Comic.Panel(r,Cream);
            if(menu==Menu.Templates)
            {
                Comic.Paint(new Rect(r.x-5,r.y,226,44),Comic.Mark.Banner,Ink);
                Write(new Rect(r.x+13,r.y,196,44),"СХЕМЫ",22,Cream,fontDisplay);
                for(int i=0;i<inventory.Available.Count;i++)
                {
                    var item=inventory.Available[i];var tile=Entry(i);
                    Button(tile,"",false,true);
                    var p=new Vector2(tile.x+35,tile.center.y);
                    Comic.Plate(new Rect(p.x-25,p.y-25,50,50),Ink,2,Comic.Mark.Badge);
                    Comic.Paint(new Rect(p.x-30,p.y-19,50,38),Comic.Mark.Burst,Comic.Alpha(Comic.Accent(item.Kind),.55f));
                    var portrait=HeroPortrait?.Invoke(item.Kind);
                    if(portrait)
                    {
                        bool hot=tile.Contains(cursor)||Focused(tile);
                        var model=new Rect(p.x-27,p.y-27,54,54);
                        Comic.Cutout(Pad(model,hot?6:1),portrait);
                    }
                    else if(item==WorkshopTemplates.Helper)
                        Comic.Helper(new Rect(p.x-23,p.y-23,46,46));
                    else if(item==WorkshopTemplates.Frog)
                    {
                        Dot(p,16,new Color32(167,213,108,255));
                        for(int sign=-1;sign<=1;sign+=2){
                            var eye=p+new Vector2(sign*10,-10);
                            Dot(eye,7,Cream);Dot(eye,4,Ink);
                            Line(p+Vector2.up*6,p+new Vector2(sign*6,4),2,Ink);
                        }
                    }
                    else if(item==WorkshopTemplates.Turtle)
                    {
                        for(int side=-1;side<=1;side+=2)for(int j=-1;j<=1;j+=2)
                            Dot(p+new Vector2(side*12,j*10),5,Cream);
                        Dot(p+Vector2.right*15,7,Cream);
                        Dot(p+new Vector2(17,-2),2,Ink);
                        Dot(p,15,new Color32(83,163,148,255));Dot(p,9,Gold);
                    }
                    else if(item==WorkshopTemplates.Crane)
                    {
                        Line(p+new Vector2(-16,-10),p+new Vector2(0,10),5,Cream);
                        Line(p+new Vector2(0,10),p+new Vector2(16,-10),5,Cream);
                        Line(p,p+new Vector2(7,-14),4,Gold);
                        Line(p+new Vector2(7,-14),p+new Vector2(15,-9),3,Gold);
                        Line(p+new Vector2(-8,8),p+new Vector2(9,8),4,Cream);
                    }
                    else
                    {
                        for(int n=0;n<8;n++)Dot(p+new Vector2(Mathf.Sin(n*.785f),Mathf.Cos(n*.785f))*12,8,Berry);
                        Dot(p,13,Gold);
                        Dot(p+new Vector2(-6,-3),2,Ink);Dot(p+new Vector2(6,-3),2,Ink);
                        Dot(p+new Vector2(0,5),6,Cream);Dot(p+new Vector2(0,2),3,Ink);
                    }
                    Write(new Rect(tile.x+69,tile.y+4,143,35),item.Title,18,Ink,fontStrong);
                    Write(new Rect(tile.x+69,tile.y+34,143,26),started&&active==item?"Сложить заново":item.StepCount,14,Gray);
                }
                return;
            }
            Button(Tab(0),"Бумага",!stickers);
            Button(Tab(1),AlbumSupplies?"Наклейки":"Стикеры",stickers);
            if(AlbumSupplies){DrawSupplies();return;}
            var area=ListArea;

            GUI.BeginGroup(area);
            for(int index=0;index<TileCount;index++)
            {
                var tile=Tile(index);
                bool hot=(area.Contains(cursor)&&tile.Contains(cursor))||Focused(tile);
                tile.position-=area.position;
                bool selected=!stickers&&ink.Lined==(index==1);
                if(hot&&(!stickers||index==0))
                {
                    Comic.Paint(tile,Comic.Mark.Cut,Gold);
                }
                Comic.Plate(Pad(tile,-6),selected?Ink:Soft,2);
                if(!stickers)
                {
                    var swatch=new Rect(tile.x+56,tile.y+12,89,89);
                    Round(Pad(swatch,2),Gray,5);
                    Round(swatch,index==0?new Color32(177,216,100,255):Cream,4);
                    if(paperGrain)GUI.DrawTexture(swatch,paperGrain,ScaleMode.StretchToFill,true,0,new Color(1,1,1,.15f),0,4);
                    if(index==1)for(int j=1;j<10;j++)Round(new Rect(swatch.x,swatch.y+j*9,89,1),new Color(.47f,.66f,.73f),0);
                    Write(new Rect(0,tile.y+102,tile.width,38),index==0?"Зелёная":"В линейку",17,selected?Cream:Ink,fontStrong,true);
                    if(selected)
                    {
                        var check=tile.position+new Vector2(26,25);
                        Dot(check,13,Gold);
                        for(int j=-5;j<=7;j++)Dot(check+new Vector2(j,4-Mathf.Abs(j+1)),1.9f,Pen);
                    }
                    continue;
                }
                if(index==0){
                    Foil(new Rect(tile.x+16,tile.y+16,tile.width-32,90));
                    if(stickerPlaced)Button(new Rect(tile.x+40,tile.y+104,121,34),"Снять");
                    else Write(new Rect(tile.x,tile.y+107,tile.width,36),"Перетащи на фигурку",15,Pen,fontStrong,true);
                    continue;
                }

                var shadow=new Color32(177,178,205,255);
                var p=tile.center-Vector2.up*13;
                int i=index-1;
                if(i==0){Dot(p,43,shadow);Dot(p+new Vector2(18,-13),36,Soft);}
                if(i==1){
                    for(int j=0;j<6;j++)Dot(p+new Vector2(Mathf.Sin(j*1.047f),Mathf.Cos(j*1.047f))*25,20,shadow);
                    Dot(p,17,shadow);
                }
                if(i==2){
                    for(int sign=-1;sign<=1;sign+=2){
                        Dot(p+new Vector2(sign*24,-15),24,shadow);
                        Dot(p+new Vector2(sign*19,20),19,shadow);
                    }
                    Line(p-Vector2.up*26,p+Vector2.up*29,13,shadow);
                }
                Write(new Rect(tile.x,tile.yMax-35,tile.width,28),"Закрыто",15,Gray,fontStrong,true);
                var body=new Rect(tile.xMax-34,tile.yMax-30,18,14);
                Round(new Rect(body.x+2,body.y-9,14,17),Gray,7);
                Round(new Rect(body.x+5,body.y-6,8,11),Soft,4);
                Round(body,Gray,3);Dot(body.center,2,Cream);
            }
            GUI.EndGroup();
            if(MaxOffset<=0)return;
            var rail=new Rect(area.xMax+8,area.y,5,area.height);
            Round(rail,Soft,3);
            float thumb=rail.height*rail.height/(rail.height+MaxOffset);
            Round(new Rect(rail.x,rail.y+listOffset/MaxOffset*(rail.height-thumb),5,thumb),Plum,3);
        }

        void ToolIcon(Vector2 p,Tool kind,bool held)
        {
            var old=GUI.matrix;
            RotateUI(held?41:22,p);
            if(kind==Tool.Eraser)
            {
                Round(new Rect(p.x-9,p.y-16,18,33),new Color32(249,152,119,255),4);
                Round(new Rect(p.x-10,p.y-9,20,19),Plum,2);
                Star(p,4,Cream);
            }
            else
            {
                bool pen=kind==Tool.Marker;
                var tint=pen?markerColor:graphite;
                Line(p-Vector2.up*20,p-Vector2.up*11,5,tint);
                Line(p-Vector2.up*14,p+Vector2.up*17,pen?14:10,pen?Cream:Gold);
                Line(p+Vector2.up*10,p+Vector2.up*17,pen?15:10,pen?(Color)tint:Berry);
                Line(p-Vector2.up*9,p-Vector2.up*4,pen?14:10,pen?(Color)tint:Cream);
                Line(p+new Vector2(-2,0),p+new Vector2(-2,9),2,Color.white);
            }
            GUI.matrix=old;
        }

        void DrawBrush()
        {
            Card(Brush,14);
            Write(new Rect(Brush.x+14,Brush.y+6,128,34),Tools[(int)tool],18,Ink,fontStrong);
            Button(CloseTool,"");
            var p=CloseTool.center;
            for(int sign=-1;sign<=1;sign+=2)
            {
                var diagonal=new Vector2(6,6*sign);
                Line(p-diagonal,p+diagonal,2.6f,Ink);
            }
            for(int i=0;i<3;i++){
                var d=SizeDot(i);Button(d,"",Thickness==i);
                Dot(d.center,3+3*i,Thickness==i?Cream:Ink);
            }
            if(tool!=Tool.Eraser){
                Button(PaintButton,"Цвет");
                Dot(PaintButton.center+Vector2.right*55,13,Cream);
                Dot(PaintButton.center+Vector2.right*55,11,PaintColor);
            }
        }
    }
}
