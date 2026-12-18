using UnityEngine;
using Tool=Origami.Runtime.FirstPlayable.PaperInk.Tool;

namespace Origami.Runtime.FirstPlayable
{
    public sealed partial class FrogWorkshop
    {
        [SerializeField] Font fontDisplay,fontText,fontStrong;
        static readonly Color Ink=new Color32(27,65,58,255), Cream=new Color32(255,249,230,255);
        static readonly Color Moss=new Color32(30,93,76,255), Soft=new Color32(231,233,208,255);
        static readonly Color Red=new Color32(204,73,47,255), Gray=new Color32(86,102,90,255);
        float Scale=>Mathf.Max(.12f,Mathf.Min(Screen.width/1050f,Screen.height/710f));
        float W=>Screen.width/Scale;
        float H=>Screen.height/Scale;
        Vector2 ToGui(Vector2 screen)=>new Vector2(screen.x,Screen.height-screen.y)/Scale;

        Rect GuideSafeArea => new Rect(44,118,W- (Pocket?200:88),H-164);
        Rect Templates => new Rect(18,18,162,47);
        Rect Supplies => new Rect(18,73,162,47);
        Rect Page => new Rect(18,130,243,menu==Menu.Templates?70+WorkshopTemplates.All.Count*76:345);
        Rect Entry(int i)=>new Rect(32,185+76*i,215,68);
        Rect Sheet(int i)=>new Rect(37+i*107,182,98,94);
        Rect Sticker=>new Rect(38,325,199,71);
        Rect Case=>new Rect(W-143,H*.5f-121,125,242);
        Rect Slot(int i)=>new Rect(Case.x+9,Case.y+39+i*62,107,55);
        Rect Brush=>new Rect(Case.x-18,Case.yMax+9,143,tool==Tool.Eraser?49:99);
        Rect SizeDot(int i)=>new Rect(Brush.x+7+i*44,Brush.y+6,40,37);
        Rect PaintButton=>new Rect(Brush.x+9,Brush.y+49,125,41);
        Rect Circle=>new Rect(W-382,H*.5f-98,196,196);
        Rect PaletteRect=>new Rect(Circle.x-19,Circle.y-55,234,319);
        Rect PaletteConfirm=>new Rect(Circle.x,Circle.yMax+12,196,42);
        Rect Dialog=>new Rect(W*.5f-246,H*.5f-120,492,240);
        Rect Command(int i)=>new Rect(W-19-47*(5-i),18,42,42);
        Rect Back=>new Rect(W-254,70,111,39);
        Rect Turn=>new Rect(W-138,70,114,39);
        Rect Choice(int i)=>new Rect(W-254+i*117,115,111,36);
        bool InHud(Vector2 p)=>!started||helpOpen||confirmRestart||paletteOpen||Templates.Contains(p)||Supplies.Contains(p)||
            (menu!=Menu.None&&Page.Contains(p))||new Rect(W-258,15,244,Finished?138:97).Contains(p)||
            (Pocket&&Case.Contains(p))||(tool!=Tool.Fold&&Brush.Contains(p));

        void HandlePalette(Vector2 p,bool press,bool down)
        {
            if(press&&PaletteConfirm.Contains(p)){ApplyMarkerPalette();return;}
            if(press&&!PaletteRect.Contains(p))return;
            var d=(p-Circle.center)/Circle.width*2;
            if(press&&d.magnitude<=1)paletteDrag=0;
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
                if(new Rect(Dialog.x+24,Dialog.y+157,212,51).Contains(p)){
                    active=pending;Restart();
                    if(Cue!=Lesson.None&&Cue!=Lesson.Done)Cue=Lesson.Fold;
                }
                if(new Rect(Dialog.x+256,Dialog.y+157,212,51).Contains(p))confirmRestart=false;
                return true;
            }
            if(Command(4).Contains(p)){ToggleHelp();return true;}
            if(Command(3).Contains(p)){muted=!muted;sounds.mute=muted;Sound(tick);return true;}
            if(started&&!CanAdjustView)return true;
            if(Templates.Contains(p))
            {
                Visit();menu=menu==Menu.Templates?Menu.None:Menu.Templates; Sound(tick);return true;
            }
            if(started&&Supplies.Contains(p))
            {
                menu=menu==Menu.Supplies?Menu.None:Menu.Supplies;Sound(tick);return true;
            }
            if(menu!=Menu.None)
            {
                if(!Page.Contains(p)){menu=Menu.None;return true;}
                if(menu==Menu.Templates)
                {
                    for(int i=0;i<WorkshopTemplates.All.Count;i++)
                        if(Entry(i).Contains(p)){Choose(WorkshopTemplates.All[i]);break;}
                }
                else
                {
                    for(int i=0;i<2;i++)if(Sheet(i).Contains(p)){ink.SetLined(i==1);Sound(tick);}
                    if(Sticker.Contains(p)&&tool==Tool.Fold&&foil)
                    {stickerDrag=true;menu=Menu.None;Sound(tick);}
                }
                return true;
            }
            if(!started)return true;
            if(Pocket&&Case.Contains(p))
            {
                if(tool!=Tool.Fold)ReturnTool();
                else for(int i=0;i<3;i++)if(Slot(i).Contains(p))PickTool(slots[i]);
                return true;
            }
            if(tool!=Tool.Fold&&Brush.Contains(p))
            {
                for(int i=0;i<3;i++)if(SizeDot(i).Contains(p)){widths[(int)tool]=i;Sound(tick);}
                if(tool!=Tool.Eraser&&PaintButton.Contains(p))
                {draftMarkerColor=PaintColor;paletteOpen=true;paletteDrag=-1;}
                return true;
            }
            if(Command(0).Contains(p)){ZoomBy(.84f);return true;}
            if(Command(1).Contains(p)){ZoomBy(1.19f);return true;}
            if(Command(2).Contains(p)){ResetView();return true;}
            if(Back.Contains(p)){UndoStep();return true;}
            if(Turn.Contains(p)){Flip();return true;}
            if(Finished){
                if(Choice(0).Contains(p)){SetFinishedFace(!ink.EyesEnabled,ink.MouthEnabled);return true;}
                if(Choice(1).Contains(p)){SetFinishedFace(ink.EyesEnabled,!ink.MouthEnabled);return true;}
            }
            return InHud(p);
        }

        GUIStyle label;
        readonly GUIContent caption=new GUIContent();
        void Write(Rect r,string value,int size,Color color,Font face=null,bool center=false)
        {
            label??=new GUIStyle(GUI.skin.label){padding=new RectOffset(),wordWrap=false,clipping=TextClipping.Clip};
            label.font=face?face:fontText;label.fontSize=size;
            label.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            label.normal.textColor=color;
            caption.text=value;
            while(label.fontSize>11 && label.CalcSize(caption).x>r.width-3)label.fontSize--;
            GUI.Label(r,caption,label);
        }
        static void Round(Rect r,Color color,float radius=10)
        {
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
        }
        void Card(Rect r,float radius=16)
        {
            for(int i=4;i>=1;i--)Round(new Rect(r.x-i*1.6f,r.y+2-i*.37f,r.width+i*3.2f,r.height+i*2.7f),new Color(.06f,.10f,.075f,.055f),radius+i*1.5f);
            Round(r,Cream,radius);
            if(paperGrain)GUI.DrawTexture(r,paperGrain,ScaleMode.StretchToFill,true,0,new Color(1,.83f,.52f,.095f),0,radius);
        }
        void Button(Rect r,string value,bool selected=false,bool enabled=true,int size=16)
        {
            bool over=r.Contains(cursor)&&enabled&&!stickerDrag;
            if(over){r.y-=3;Round(Pad(r,3),Gold,14);}
            Color bg=enabled?selected?(over?Moss:Ink):(over?new Color32(207,226,194,255):Soft):new Color32(233,227,207,255);
            Round(r,bg,Mathf.Min(12,r.height*.3f));
            Write(r,value,size,enabled?selected?Cream:Ink:Gray,fontStrong,true);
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
        void SoundButton()
        {
            var r=Command(3);
            Button(r,"");
            var p=r.center;
            for(int i=0;i<4;i++)Round(new Rect(p.x-10+i*2.5f,p.y-4-i*1.65f,3.8f,8+i*3.3f),Ink,1);
            for(int i=-1;i<=1;i++)Line(p+new Vector2(5,i*4),p+new Vector2(10,i*7),2.3f,Ink);
            if(muted)Line(p+new Vector2(-11,11),p+new Vector2(11,-11),3,Red);
            Button(Command(4),"?",false,true,22);
        }


        static Color Gold=>new Color32(255,201,112,255);
        static Color Berry=>new Color32(166,73,65,255);
        static Rect Pad(Rect r,float n)=>new Rect(r.x-n,r.y-n,r.width+2*n,r.height+2*n);
        static void Dot(Vector2 p,float r,Color color)=>Round(new Rect(p.x-r,p.y-r,2*r,2*r),color,r);
        static void Star(Vector2 p,float r,Color c)
        {
            Line(p-Vector2.up*r,p+Vector2.up*r,3,c);
            Line(p-Vector2.right*r,p+Vector2.right*r,3,c);
            Dot(p,r*.4f,c);
        }
        void FloatTip(string text,Vector2 point)
        {
            var r=new Rect(Mathf.Clamp(point.x-100,10,W-216),Mathf.Clamp(point.y-57,8,H-52),206,38);
            Round(r,Ink,14);Write(r,text,15,Cream,fontStrong,true);
        }

        void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint||!deskCamera)return;
            var old=GUI.matrix;
            if(TryGetFoldGuide(Screen.width,Screen.height,out var guide)&&!guide.IsReverse)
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
            GUI.matrix=Matrix4x4.Scale(new Vector3(Scale,Scale,1));
            Button(Templates,"Шаблоны",menu==Menu.Templates||!started,true,19);
            if(started)
            {
                Button(Supplies,"Бумага и стикеры",menu==Menu.Supplies||Cue==Lesson.Sticker,true,15);
                Button(Command(0),"−",false,true,24);Button(Command(1),"+",false,true,24);
                Button(Command(2),"Вид",false,true,14);
                Button(Back,"Назад",false,tool==Tool.Fold&&step>0);
                Button(Turn,"Оборот",reversed);
                if(Finished){Button(Choice(0),"Глаза",ink.EyesEnabled);Button(Choice(1),"Рот",ink.MouthEnabled);}
                if(Pocket)DrawCase();
                else if(hovered&&Time.unscaledTime<hoverUntil)FloatTip(hoverTip,cursor);
            }
            SoundButton();
            Banner();
            if(menu!=Menu.None)Book();
            if(paletteOpen||helpOpen||confirmRestart)
            {
                Round(new Rect(0,0,W,H),new Color(.14f,.09f,.18f,.32f),0);
                if(paletteOpen){
                    Card(PaletteRect);
                    Write(new Rect(Circle.x,Circle.y-45,196,35),"Выбери цвет",20,Ink,fontDisplay,true);
                    GUI.DrawTexture(Circle,wheel);
                    if(paletteDrag==0)
                    {
                        var spot=Circle.center+Vector2.ClampMagnitude(cursor-Circle.center,Circle.width*.5f);
                        Dot(spot,10,Ink);Dot(spot,8,Cream);Dot(spot,6,draftMarkerColor);
                    }
                    Button(PaletteConfirm,"Готово",true);
                    Dot(PaletteConfirm.center+Vector2.right*68,13,Cream);
                    Dot(PaletteConfirm.center+Vector2.right*68,11,draftMarkerColor);
                }
                else if(helpOpen){
                    var r=Pad(Dialog,27); Card(r);
                    Write(new Rect(r.x+24,r.y+15,490,40),"Записки изобретателя",24,Ink,fontDisplay);
                    string[] rows={"Тяни красную бусину к колечку. Пробел выполнит шаг.",
                        "Правая кнопка вращает, колесо приближает. R вернёт вид.",
                        "F перевернёт лист. Backspace отменит последний шаг.",
                        "Перетяни стикер из альбома на бумагу без инструмента.",
                        "Возьми инструмент и рисуй с зажатой левой кнопкой.",
                        "Нажми на пенал, чтобы вернуть инструмент.",
                        "Нажми на готовую лягушку, и она прыгнет!"};
                    for(int i=0;i<rows.Length;i++)Write(new Rect(r.x+24,r.y+59+i*28,505,28),rows[i],16,Ink);
                    Write(new Rect(r.x+24,r.yMax-39,490,30),"Нажми в любом месте, чтобы закрыть",14,Moss,fontStrong);
                }
                else {
                    var r=Dialog;Card(r);
                    Write(new Rect(r.x+24,r.y+21,454,54),"Начать с чистого листа?",30,Ink,fontDisplay);
                    Write(new Rect(r.x+26,r.y+88,441,30),"Сгибы, стикер и рисунки исчезнут.",18,Gray);
                    Button(new Rect(r.x+24,r.y+157,212,51),"Начать заново",true);
                    Button(new Rect(r.x+256,r.y+157,212,51),"Оставить работу");
                }
            }
            else if(stickerDrag)Foil(new Rect(cursor.x-78,cursor.y-25,156,50));
            else if(tool!=Tool.Fold&&started&&!InHud(cursor))
            {
                Dot(cursor,5+Thickness*3,Cream);
                Dot(cursor,3+Thickness*3,tool==Tool.Eraser?Berry:(Color)PaintColor);
                ToolIcon(cursor+new Vector2(17,-19),tool,true);
            }
            GUI.matrix=old;
        }

        string Story()
        {
            if(!started)return Cue switch {
                Lesson.Welcome=>"Добро пожаловать, юный умелец!\nОткрой «Шаблоны» слева вверху.",
                Lesson.Select when menu!=Menu.Templates=>"Загляни в «Шаблоны» слева вверху.",
                Lesson.Select=>"Моя прыгучая выдумка ждёт!\nВыбери лягушку в альбоме.",
                _=>"Выбери шаблон"
            };
            if(tool!=Tool.Fold)
            {
                if(Cue==Lesson.Marker&&tool==Tool.Marker)return "Нарисуй фломастером волшебную полоску.";
                if(Cue==Lesson.Pencil&&tool==Tool.Pencil)return "Добавь карандашом усы или веснушки!";
                if(Cue==Lesson.Eraser&&tool==Tool.Eraser)return "Потри ластиком свой рисунок.";
                if(Cue==Lesson.Return)return "Последний фокус! Верни ластик в пенал.";
                return "Нажми на пенал, чтобы вернуть инструмент.";
            }
            if(!Finished)
            {
                if(reversed)return "Верни лист на лицевую сторону клавишей F.";
                if(wrongWay)return "Потяни бусину к колечку.";
                if(Cue==Lesson.Fold&&step==0)return "Разбудим бумагу! Наведи на бусину\nи потяни её к колечку.";
                return partition.Step.Instruction;
            }
            return Cue switch {
                Lesson.Sticker=>menu==Menu.Supplies||stickerDrag?"Перетащи «Origami» на спинку лягушки.":"В «Бумаге и стикерах» спрятана радуга!",
                Lesson.Marker=>"Пора колдовать! Возьми фломастер.",
                Lesson.Pencil=>"Теперь возьми карандаш из пенала.",
                Lesson.Eraser=>"Возьми ластик. Он умеет прятать следы!",
                Lesson.Done=>"Чудо удалось! Нажми на лягушку.",
                _=>"Нажми на лягушку, чтобы она прыгнула."
            };
        }

        static void Tape(Vector2 p,float angle)
        {
            var matrix=GUI.matrix;
            RotateUI(angle,p);
            Round(new Rect(p.x-38,p.y-8,76,16),new Color(.97f,.61f,.26f,.84f),2);
            for(int i=-3;i<=3;i++)Dot(p+Vector2.right*(i*10),1.7f,Cream);
            GUI.matrix=matrix;
        }

        void Banner()
        {
            bool hint=PullHint!=null;
            if(dragging&&!hint)return;
            if(!started&&menu==Menu.None)
            {
                var note=new Rect(54,H*.5f-92+2*Mathf.Sin(Time.unscaledTime*1.6f),395,180);
                Card(note,16);
                Tape(new Vector2(note.center.x,note.y),-5);
                Write(new Rect(note.x+24,note.y+23,350,48),"Берлога изобретателя",28,Ink,fontDisplay);
                Write(new Rect(note.x+25,note.y+77,348,69),Story(),18,Gray,fontText);
                Star(new Vector2(note.xMax-33,note.yMax-26),8,Gold);
                return;
            }
            var size=hint?264:Mathf.Min(475,W-544);
            var r=new Rect(W*.5f-size*.5f-24,18,size,hint?47:88);
            var color=GUI.color;
            if(hint){
                float left=hintUntil-Time.unscaledTime;
                r.y+=12*Mathf.Exp(-16*(1.25f-left));
                GUI.color=new Color(1,1,1,Mathf.Clamp01(left*5));
                Round(r,Ink,20);Write(r,pull,19,Cream,fontStrong,true);
            }
            else{
                Card(r);
                var title=!started?"Мастерская чудес":Finished?active.Title+" готова!":(step+1)+" / "+sequence.Count+"   "+partition.Step.Name;
                if(tool!=Tool.Fold)title=Tools[(int)tool];
                Write(new Rect(r.x+5,r.y+4,r.width-10,32),title,title.Length>29?17:20,Ink,fontDisplay,true);
                Write(new Rect(r.x+6,r.y+33,r.width-12,47),Story(),16,Gray,fontText,true);
                Stars(r);
            }
            GUI.color=color;
        }

        static void Stars(Rect r)
        {
            Star(new Vector2(r.x+17,r.y+16),6,Gold);
            Star(new Vector2(r.xMax-16,r.y+18),5,Gold);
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
            Round(Pad(r,5),Moss,19);Card(r,14);
            Tape(new Vector2(r.xMax-48,r.y+4),8);
            for(int i=1;i<=3;i++){
                float y=r.y+r.height*i/4;
                Dot(new Vector2(r.x+5,y),5,Ink);
                Round(new Rect(r.x-9,y-3,17,6),Gold,3);
            }
            Write(new Rect(r.x+19,r.y+8,213,38),menu==Menu.Templates?"Мои шаблоны":"Бумага",21,Ink,fontDisplay);
            if(menu==Menu.Templates)
            {
                for(int i=0;i<WorkshopTemplates.All.Count;i++)
                {
                    var item=WorkshopTemplates.All[i];var tile=Entry(i);
                    bool owned=inventory.Owns(item);
                    Button(tile,"",false,owned);
                    var p=new Vector2(tile.x+35,tile.center.y);
                    Dot(p,24,owned?Moss:Gray);
                    if(item==WorkshopTemplates.Frog)
                    {
                        Dot(p,16,new Color32(167,213,108,255));
                        for(int sign=-1;sign<=1;sign+=2){
                            var eye=p+new Vector2(sign*10,-10);
                            Dot(eye,7,Cream);Dot(eye,4,Ink);
                            Line(p+Vector2.up*6,p+new Vector2(sign*6,4),2,Ink);
                        }
                    }
                    Write(new Rect(tile.x+69,tile.y+4,143,35),owned?item.Title:"Секрет",18,Ink,fontStrong);
                    Write(new Rect(tile.x+69,tile.y+34,143,26),owned?"Шагов: "+item.Folds.Count:"Пока закрыто",14,Gray);
                }
                return;
            }
            for(int i=0;i<2;i++)
            {
                var tile=Sheet(i);
                Button(tile,"",ink.Lined==(i==1));
                var swatch=new Rect(tile.x+20,tile.y+9,57,51);
                Round(swatch,i==0?new Color32(177,216,100,255):Cream,4);
                if(i==1)for(int j=1;j<6;j++)Round(new Rect(swatch.x,swatch.y+j*8,57,1),new Color(.47f,.66f,.73f),0);
                Write(new Rect(tile.x,tile.y+62,tile.width,28),i==0?"Зелёная":"В линейку",14,ink.Lined==(i==1)?Cream:Ink,fontStrong,true);
            }
            Write(new Rect(r.x+18,r.y+152,210,39),"Стикеры",21,Ink,fontDisplay);
            Button(Sticker,"",false,tool==Tool.Fold);Foil(Pad(Sticker,-7));
            var shadow=new Color32(105,96,98,255);
            for(int i=0;i<3;i++)
            {
                var tile=new Rect(38+i*69,405,61,52);Round(tile,new Color32(225,213,185,255),9);
                var p=tile.center;
                if(i==0){Dot(p,17,shadow);Dot(p+new Vector2(7,-5),14,new Color32(225,213,185,255));}
                if(i==1){
                    for(int j=0;j<6;j++)Dot(p+new Vector2(Mathf.Sin(j*1.047f),Mathf.Cos(j*1.047f))*10,8,shadow);
                    Dot(p,7,shadow);
                }
                if(i==2){
                    for(int sign=-1;sign<=1;sign+=2){
                        Dot(p+new Vector2(sign*10,-6),10,shadow);
                        Dot(p+new Vector2(sign*8,8),8,shadow);
                    }
                    Line(p-Vector2.up*9,p+Vector2.up*12,6,shadow);
                }
            }
        }

        void ToolIcon(Vector2 p,Tool kind,bool held)
        {
            var old=GUI.matrix;
            RotateUI(held?41:22,p);
            if(kind==Tool.Eraser)
            {
                Round(new Rect(p.x-9,p.y-16,18,33),new Color32(249,152,119,255),4);
                Round(new Rect(p.x-10,p.y-9,20,19),Moss,2);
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

        void DrawCase()
        {
            var r=Case;
            bool holding=tool!=Tool.Fold;
            Round(Pad(r,4),holding&&r.Contains(cursor)?Gold:Ink,19);
            Round(r,new Color32(43,99,97,255),16);
            Write(new Rect(r.x,r.y+2,r.width,35),holding?"Вернуть":"Пенал",17,Cream,fontStrong,true);
            for(int i=0;i<3;i++)
            {
                var slot=Slot(i);
                bool hot=slot.Contains(cursor)&&!holding;
                slot.y-=Mathf.SmoothStep(0,5,lifts[i]);
                if(hot)Round(Pad(slot,2),Gold,11);
                Round(slot,hot?Cream:Soft,10);
                var p=new Vector2(slot.x+19,slot.center.y);
                if(slots[i]!=tool)ToolIcon(p,slots[i],false);
                else Dot(p,5,Moss);
                Write(new Rect(slot.x+32,slot.y,74,55),Tools[(int)slots[i]],13,Ink,fontStrong,true);
            }
            if(!holding){
                if(Time.unscaledTime<hoverUntil&&(r.Contains(cursor)||hovered))FloatTip(hoverTip,cursor);
                return;
            }
            Card(Brush,12);
            for(int i=0;i<3;i++){
                var d=SizeDot(i);Button(d,"",Thickness==i);
                Dot(d.center,3+3*i,Thickness==i?Cream:Ink);
            }
            if(tool!=Tool.Eraser){
                Button(PaintButton,"Цвет");
                Dot(PaintButton.center+Vector2.right*43,11,PaintColor);
            }
            if(r.Contains(cursor)||OnTray(new Vector2(cursor.x*Scale,Screen.height-cursor.y*Scale)))
                FloatTip("Нажми, чтобы вернуть",cursor);
        }
    }
}
