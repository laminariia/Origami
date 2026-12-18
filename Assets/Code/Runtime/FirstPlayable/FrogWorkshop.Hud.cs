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
        static readonly Color32[] Swatches={new Color32(221,83,66,255),new Color32(17,136,132,255),new Color32(134,175,48,255),new Color32(244,178,61,255),new Color32(108,96,165,255),new Color32(31,50,53,255),new Color32(255,251,231,255)};
        float Scale=>Mathf.Max(.12f,Mathf.Min(Screen.width/1050f,Screen.height/710f));
        float W=>Screen.width/Scale;
        float H=>Screen.height/Scale;
        Vector2 ToGui(Vector2 screen)=>new Vector2(screen.x,Screen.height-screen.y)/Scale;
        Rect GuideSafeArea=>new Rect(40,128,W-80,H-242);
        Rect Header=>new Rect(22,20,410,96);
        Rect Dock=>new Rect(W*.5f-409,H-83,818,62);
        Rect Command(int i)=>new Rect(W-24-48*(5-i),22,42,42);
        Rect FlipRect=>new Rect(W-385,22,114,42);
        Rect ToolRect(int i)=>new Rect(Dock.x+9+i*131,Dock.y+9,126,44);
        Rect Back=>new Rect(Dock.x+542,Dock.y+9,91,44);
        Rect FoldRect=>new Rect(Dock.x+643,Dock.y+8,166,46);
        Rect ColorRect=>new Rect(W-182,Finished?137:78,158,40);
        Rect Choice(int i)=>new Rect(W-24-(3-i)*100,78,94,42);
        Rect Welcome=>new Rect(66,H*.5f-173,390,346);
        Rect StartRect=>new Rect(Welcome.x+34,Welcome.y+245,322,62);
        Rect Dialog=>new Rect(W*.5f-246,H*.5f-120,492,240);
        Rect Manual=>new Rect(W*.5f-272,H*.5f-202,544,404);
        Rect PaletteRect=>new Rect((W-352)*.5f,(H-320)*.5f,352,320);
        Rect PaletteRow(int i)=>new Rect(PaletteRect.x+71,PaletteRect.y+122+i*40,178,23);
        Rect PaletteMinus(int i)=>new Rect(PaletteRect.x+33,PaletteRow(i).y-3,29,29);
        Rect PalettePlus(int i)=>new Rect(PaletteRect.xMax-49,PaletteRow(i).y-3,29,29);
        Rect PaletteConfirm=>new Rect(PaletteRect.x+18,PaletteRect.yMax-61,154,42);
        Rect PaletteCancel=>new Rect(PaletteRect.x+180,PaletteRect.yMax-61,154,42);
        Rect Swatch(int i)=>new Rect(PaletteRect.x+24+45*i,PaletteRect.y+66,34,34);
        bool InHud(Vector2 p)=>!started||helpOpen||confirmRestart||paletteOpen||Dock.Contains(p)||Header.Contains(p)||
            new Rect(W-395,12,385,61).Contains(p)||(Finished&&new Rect(W-326,77,310,47).Contains(p))||
            (tool==Tool.Marker&&ColorRect.Contains(p));
        byte DraftChannel(int i)=>i==0?draftMarkerColor.r:i==1?draftMarkerColor.g:draftMarkerColor.b;
        void SetDraftChannel(int channel,int value)
        {
            byte n=(byte)Mathf.Clamp(value,0,255);
            if(channel==0)draftMarkerColor.r=n;
            if(channel==1)draftMarkerColor.g=n;
            if(channel==2)draftMarkerColor.b=n;
        }

        void HandlePalette(Vector2 p,bool pressed,bool down)
        {
            if(pressed)
            {
                for(int i=0;i<Swatches.Length;i++)if(Swatch(i).Contains(p)){draftMarkerColor=Swatches[i];return;}
                if(PaletteConfirm.Contains(p)){ApplyMarkerPalette();return;}
                if(PaletteCancel.Contains(p)){CancelMarkerPalette();return;}
                for(int i=0;i<3;i++)
                {
                    if(PaletteMinus(i).Contains(p)){SetDraftChannel(i,DraftChannel(i)-1);return;}
                    if(PalettePlus(i).Contains(p)){SetDraftChannel(i,DraftChannel(i)+1);return;}
                    if(PaletteRow(i).Contains(p)){paletteDrag=i;break;}
                }
            }
            if(!down){paletteDrag=-1;return;}
            if(paletteDrag>=0)
            {
                var rect=PaletteRow(paletteDrag);
                SetDraftChannel(paletteDrag,Mathf.RoundToInt(Mathf.InverseLerp(rect.x,rect.xMax,p.x)*255));
            }
        }

        bool HandleHud(Vector2 p)
        {
            if(helpOpen){ToggleHelp();return true;}
            if(confirmRestart)
            {
                if(new Rect(Dialog.x+24,Dialog.y+157,212,51).Contains(p))Restart();
                if(new Rect(Dialog.x+256,Dialog.y+157,212,51).Contains(p))confirmRestart=false;
                return true;
            }
            if(Command(4).Contains(p)){ToggleHelp();return true;}
            if(Command(3).Contains(p)){muted=!muted;sounds.mute=muted;Sound(tick);return true;}
            if(!started){if(StartRect.Contains(p))StartFromTitle();return true;}
            if(!CanAdjustView)return true;
            if(FlipRect.Contains(p)){Flip();Sound(foldSound);return true;}
            if(Command(0).Contains(p)){ZoomBy(.84f);return true;}
            if(Command(1).Contains(p)){ZoomBy(1.19f);return true;}
            if(Command(2).Contains(p)){ResetView();return true;}
            if(Finished)
            {
                if(Choice(0).Contains(p)){SetFinishedFace(!ink.EyesEnabled,ink.MouthEnabled);return true;}
                if(Choice(1).Contains(p)){SetFinishedFace(ink.EyesEnabled,!ink.MouthEnabled);return true;}
                if(Choice(2).Contains(p)){confirmRestart=true;return true;}
            }
            if(tool==Tool.Marker&&ColorRect.Contains(p)){OpenMarkerPalette();return true;}
            if(Back.Contains(p)){UndoStep();return true;}
            for(int i=0;i<4;i++)if(ToolRect(i).Contains(p)){if(i==2)OpenMarkerPalette();else PickTool((Tool)i);return true;}
            if(FoldRect.Contains(p)){
                if(Finished)Jump();
                else if(reversed)Flip();
                else {if(tool!=Tool.Fold)PickTool(Tool.Fold);AccessibleFold();}
                return true;
            }
            return InHud(p);
        }

        GUIStyle label;
        void Write(Rect r,string value,int size,Color color,Font face=null,bool center=false)
        {
            label??=new GUIStyle(GUI.skin.label){padding=new RectOffset(),wordWrap=false,clipping=TextClipping.Clip};
            label.font=face?face:fontText;label.fontSize=size;
            label.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            label.normal.textColor=color; GUI.Label(r,value,label);
        }
        static void Round(Rect r,Color color,float radius=10)
        {
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
        }
        static void Card(Rect r,float radius=16)
        {
            for(int i=4;i>=1;i--)Round(new Rect(r.x-i*1.6f,r.y+2-i*.37f,r.width+i*3.2f,r.height+i*2.7f),new Color(.06f,.10f,.075f,.055f),radius+i*1.5f);
            Round(r,Cream,radius);
        }
        void Button(Rect r,string value,bool selected=false,bool enabled=true,int size=16)
        {
            bool over=r.Contains(hoverScreen)&&enabled;
            Color bg=enabled?selected?(over?Moss:Ink):(over?new Color32(207,226,194,255):Soft):new Color32(233,227,207,255);
            Round(r,bg,Mathf.Min(12,r.height*.3f));
            Write(r,value,size,enabled?selected?Cream:Ink:Gray,fontStrong,true);
        }
        static void Line(Vector2 a,Vector2 b,float width,Color color)
        {
            var old=GUI.matrix;var delta=b-a;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,a);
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

        void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint||!deskCamera)return;
            if(TryGetFoldGuide(Screen.width,Screen.height,out var guide))
                guideRaster.Draw(guide,Screen.width,Screen.height,progress);
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(Scale,Scale,1));
            if(!started)Title();
            else if(fly>.7f)DeskHud();
            SoundButton();
            if(paletteOpen||helpOpen||confirmRestart){
                Round(new Rect(0,0,W,H),new Color(.03f,.12f,.09f,.43f),0);
                if(paletteOpen)DrawPalette();
                else if(helpOpen)Help();
                else {
                    var r=Dialog;Card(r);
                    Write(new Rect(r.x+24,r.y+21,454,54),"Начать с чистого листа?",30,Ink,fontDisplay);
                    Write(new Rect(r.x+26,r.y+88,441,30),"Сгибы и рисунок на обеих сторонах исчезнут.",18,Gray);
                    Button(new Rect(r.x+24,r.y+157,212,51),"Начать заново",true);
                    Button(new Rect(r.x+256,r.y+157,212,51),"Оставить работу");
                }
            }
            GUI.matrix=old;
        }
        void Title()
        {
            var c=Welcome;
            float x=c.x+34,y=c.y;
            Card(c,19);
            var save=GUI.matrix;
            GUIUtility.RotateAroundPivot(-6,new Vector2(c.center.x,y));
            Round(new Rect(c.center.x-63,y-14,126,31),new Color(.97f,.59f,.27f,.85f),2);
            for(int i=0;i<9;i++)Round(new Rect(c.center.x-55+13*i,y,4,4),Cream,2);
            GUI.matrix=save;
            Write(new Rect(x,y+36,340,26),"МАСТЕРСКАЯ  ОРИГАМИ",15,Moss,fontStrong);
            Write(new Rect(x-3,y+63,345,64),"Прыгающая",44,Ink,fontDisplay);
            Write(new Rect(x-3,y+115,345,67),"лягушка",47,Ink,fontDisplay);
            Write(new Rect(x,y+192,344,32),"Квадрат 21 × 21 см    /    "+StepCount+" шагов",18,Gray);
            var r=StartRect;
            Round(new Rect(r.x,r.y+4,r.width,r.height),Ink,14);
            Round(r,r.Contains(hoverScreen)?Ink:Moss,14);
            Write(new Rect(r.x+22,r.y,228,60),"Собрать лягушку",22,Cream,fontStrong);
            Round(new Rect(r.xMax-77,r.y+15,61,32),new Color(1,1,1,.14f),8);
            Write(new Rect(r.xMax-77,r.y+15,61,32),"Enter",15,Cream,fontStrong,true);
        }
        void DeskHud()
        {
            var h=Header;Card(h);
            float x=h.x+17;
            Write(new Rect(x,h.y+6,200,23),Finished?"ЛЯГУШКА  ГОТОВА":"ШАГ  "+(step+1)+"  /  "+StepCount,14,Moss,fontStrong);
            var bar=new Rect(h.xMax-218,h.y+15,199,6); Round(bar,Soft);
            Round(new Rect(bar.x,bar.y,Mathf.Max(6,bar.width*(step+progress)/StepCount),6),Red);
            var st=FrogPaper.Recipe[Mathf.Min(step,StepCount-1)];
            string title=Finished?"Можно прыгать!":st.Name;
            Write(new Rect(x,h.y+26,380,35),title,title.Length>26?19:22,Ink,fontDisplay);
            string hint=tool!=Tool.Fold?"Рисуй прямо на бумаге. Для сгиба нажми 1.":Finished?"Нажми на лягушку или пробел.":reversed?"Верни лист на лицевую сторону клавишей F.":wrongWay?"Тяни от красной точки к кольцу.":st.Instruction;
            Write(new Rect(x,h.y+60,382,27),hint,15,wrongWay?Red:Gray);
            Button(FlipRect,"Оборот   F",reversed,CanAdjustView,15);
            Button(Command(0),"−",false,true,24);Button(Command(1),"+",false,true,23);
            Button(Command(2),"Вид",false,true,14);
            if(Finished){
                Button(Choice(0),"Глаза",ink.EyesEnabled);Button(Choice(1),"Рот",ink.MouthEnabled);
                Button(Choice(2),"Заново");
            }
            if(tool==Tool.Marker){
                Button(ColorRect,"     #"+Hex(markerColor));
                Round(new Rect(ColorRect.x+11,ColorRect.y+9,22,22),markerColor,11);
            }
            Card(Dock);
            for(int i=0;i<4;i++)Button(ToolRect(i),Tools[i]+"  "+(i+1),i==(int)tool,true,15);
            Button(Back,"Назад",false,step>0&&CanAdjustView);
            Button(FoldRect,Finished?"Прыжок":reversed?"Перевернуть":st.IsTurn?"Повернуть":st.IsFlip?"Перевернуть":"Сделать сгиб",true,CanAdjustView,17);
            if(hovered&&!paletteOpen)
            {
                var r=new Rect(Mathf.Min(hoverScreen.x+15,W-173),Mathf.Max(6,hoverScreen.y-41),152,32);
                Card(r,9);Write(r,hovered.PaintName,15,Ink,fontStrong,true);
            }
            var tip=new Rect((W-400)*.5f,Dock.y-34,400,27);
            if(!dragging&&!snapping&&!Finished&&step==0){
                Round(tip,new Color(.05f,.16f,.14f,.78f),13);
                Write(tip,"ПКМ — вращение     ·     Колесо — масштаб     ·     R — сброс",13,Cream,fontText,true);
            }
        }
        void Help()
        {
            var r=Manual;Card(r);
            Write(new Rect(r.x+26,r.y+13,475,56),"Управление",30,Ink,fontDisplay);
            string[] keys={"Левая кнопка","Правая кнопка","Shift + ПКМ  /  Q, E","Колесо  /  +, −","F  /  R","Пробел","Backspace  /  Esc","Два пальца"};
            string[] actions={"Тяни точку к кольцу или рисуй","Вращай фигурку в 3D","Поворачивай в плоскости экрана","Приближай и отдаляй","Переверни  /  верни исходный вид","Выполни шаг или прыгни","Шаг назад  /  отмени жест","Вращай и меняй масштаб"};
            for(int i=0;i<keys.Length;i++){
                Write(new Rect(r.x+28,r.y+72+33*i,164,29),keys[i],16,Moss,fontStrong);
                Write(new Rect(r.x+197,r.y+72+33*i,330,29),actions[i],16,Ink);
            }
            Button(new Rect(r.x+26,r.yMax-57,r.width-52,39),"Понятно",true);
        }

        static string Hex(Color32 c)=>$"{c.r:X2}{c.g:X2}{c.b:X2}";
        void DrawPalette()
        {
            var r=PaletteRect;Card(r);
            Write(new Rect(r.x+18,r.y+10,212,44),"Цвет чернил",23,Ink,fontDisplay);
            Round(new Rect(r.x+207,r.y+21,23,23),draftMarkerColor,12);
            Write(new Rect(r.x+239,r.y+10,107,44),"#"+Hex(draftMarkerColor),17,Ink,fontStrong);
            for(int i=0;i<Swatches.Length;i++){Round(Swatch(i),Ink,18);var b=Swatch(i);b.x+=2;b.y+=2;b.width-=4;b.height-=4;Round(b,Swatches[i],15);}
            for(int i=0;i<3;i++)
            {
                var row=PaletteRow(i);byte value=DraftChannel(i);
                Write(new Rect(r.x+11,row.y,22,23),"RGB"[i].ToString(),14,Ink,fontStrong);
                Button(PaletteMinus(i),"−");Button(PalettePlus(i),"+");
                Round(new Rect(row.x,row.y+7,row.width,9),Soft);
                Round(new Rect(row.x,row.y+7,row.width*value/255f,9),i==0?Red:i==1?Moss:new Color32(62,115,193,255));
                Round(new Rect(row.x+row.width*value/255f-7,row.y+3,15,17),Ink,7);
                Write(new Rect(row.xMax+9,row.y,40,22),value.ToString(),16,Ink,fontStrong);
            }
            Button(PaletteConfirm,"Готово",true);Button(PaletteCancel,"Отмена");
        }
    }
}
