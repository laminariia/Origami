using System;
using System.Collections.Generic;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        const string DisplayInitialized = "Origami.Display.Initialized";
        readonly List<Vector2Int> sizes = new List<Vector2Int>();
        bool settings, discardSettings, draftFullscreen, draftQuiet, draftMusicOff, draftGentle;
        float soundKnob,musicKnob,motionKnob;
        bool initialFullscreen;
        Vector2Int initialSize;
        int resolutionIndex;
        Vector2Int lastScreen;

        static Vector2Int CurrentSize => new Vector2Int(Screen.width,Screen.height);
        static Vector2Int DesktopSize
        {
            get
            {
                var screen=Screen.mainWindowDisplayInfo;
                return screen.width>0 && screen.height>0
                    ? new Vector2Int(screen.width,screen.height)
                    : new Vector2Int(Display.main.systemWidth,Display.main.systemHeight);
            }
        }

        // Older builds also saved windowed test runs. After this migration Unity remembers the player's choice.
        static void InitializeDisplay()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (Application.isBatchMode || PlayerPrefs.HasKey(DisplayInitialized)) return;
            foreach (string arg in Environment.GetCommandLineArgs())
                if (arg.StartsWith("-screen-",StringComparison.OrdinalIgnoreCase)) return;
            var size=DesktopSize;
            if (size.x<=0 || size.y<=0) return;
            if (Screen.fullScreenMode!=FullScreenMode.FullScreenWindow || CurrentSize!=size)
                Screen.SetResolution(size.x,size.y,FullScreenMode.FullScreenWindow);
            PlayerPrefs.SetInt(DisplayInitialized,1);
            PlayerPrefs.Save();
#endif
        }

        Vector2Int SelectedSize => sizes[resolutionIndex];
        bool CanChangeResolution => sizes.Count>1;
        bool DisplayChanged => draftFullscreen!=initialFullscreen || SelectedSize!=initialSize;
        bool SettingsChanged => DisplayChanged || quiet!=draftQuiet || music.mute!=draftMusicOff || gentle!=draftGentle;
        string ResolutionLabel => SelectedSize.x+" × "+SelectedSize.y;

        void OpenSettings()
        {
            settings=true;
            draftQuiet=quiet;
            draftMusicOff=music.mute;
            draftGentle=gentle;
            motionKnob=gentle?0:1;
            soundKnob=draftQuiet?0:1;
            musicKnob=draftMusicOff?0:1;
            initialFullscreen=Screen.fullScreen;
            initialSize=CurrentSize;
            ChooseMode(initialFullscreen,initialSize);
        }

        void LeaveSettings()
        {
            if (discardSettings) discardSettings=false;
            else if (SettingsChanged) discardSettings=true;
            else settings=false;
        }

        void ChooseMode(bool fullscreen,Vector2Int preferred)
        {
            draftFullscreen=fullscreen;
            sizes.Clear();
            var limit=DesktopSize;
            if (!fullscreen)
            {
                var work=Screen.mainWindowDisplayInfo.workArea;
                if (work.width>0 && work.height>0) limit=work.size;
                limit-=new Vector2Int(24,56);
            }
            void Offer(Vector2Int size)
            {
                if (size.x>=800 && size.y>=540 && size.x<=limit.x && size.y<=limit.y && !sizes.Contains(size))
                    sizes.Add(size);
            }
            foreach (var r in Screen.resolutions) Offer(new Vector2Int(r.width,r.height));
            Offer(new Vector2Int(960,540));
            Offer(new Vector2Int(1024,640));
            Offer(new Vector2Int(1280,720));
            Offer(new Vector2Int(1440,900));
            Offer(new Vector2Int(1600,900));
            Offer(new Vector2Int(1920,1080));
            if (fullscreen) Offer(limit);
            if (fullscreen==initialFullscreen && !sizes.Contains(initialSize)) sizes.Add(initialSize);
            if (sizes.Count==0) sizes.Add(new Vector2Int(Math.Max(1,limit.x),Math.Max(1,limit.y)));
            sizes.Sort((a,b)=>a.x==b.x?a.y.CompareTo(b.y):a.x.CompareTo(b.x));
            resolutionIndex=sizes.IndexOf(preferred);
            if (resolutionIndex<0) resolutionIndex=sizes.Count-1;
        }

        void ApplyDisplay()
        {
            if (!settings || discardSettings) return;
            if (DisplayChanged)
                Screen.SetResolution(SelectedSize.x,SelectedSize.y,draftFullscreen?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
            if (quiet!=draftQuiet) SetQuiet(draftQuiet);
            if (gentle!=draftGentle) SetGentle(draftGentle);
            if (music.mute!=draftMusicOff)
            {
                music.mute=draftMusicOff;
                PlayerPrefs.SetInt(MusicOffKey,music.mute?1:0);
            }
            PlayerPrefs.Save();
            settings=false;
        }

        void DrawSettings()
        {
            var screen=Viewport;
            Box(screen,Fade(PrintBlack,.8f));
            var frame=Grow(screen,-38);
            for (int x=-1;x<=1;x+=2)
            for (int y=-1;y<=1;y+=2)
            {
                var corner=frame.center+new Vector2(x*frame.width,y*frame.height)*.5f;
                Line(corner,corner-Vector2.right*x*94,7,Color.white);
                Line(corner,corner-Vector2.up*y*94,7,Color.white);
            }
            var key=new Rect(frame.x+38,frame.y+38,68,58);
            SettingButton(key,"Esc",Cmd.Close,23);
            Headline(new Rect(419,110,602,100),"Настройки",51,Turquoise);

            void Row(float y,string label)
            {
                Label(new Rect(351,y,322,72),label,30,Color.white,strong,TextAnchor.MiddleLeft);
                if (y<=548) Box(new Rect(351,y+82,738,2),Fade(Color.white,.22f));
            }
            Row(248,"Режим экрана");
            Row(348,"Разрешение");
            Row(448,"Звук");
            Row(548,"Музыка");
            Row(633,"Рывки камеры");
            for (int i=0;i<2;i++)
            {
                var rect=new Rect(691+i*202,254,196,60);
                Add(rect,Cmd.WindowMode,i);
                bool selected=draftFullscreen==(i==1);
                if(selected||rect.Contains(pointer))
                    Comic.Plate(rect,selected?Turquoise:Cream,3,Comic.Mark.Banner);
                Label(rect,i==0?"В окне":"На весь экран",23,
                    selected||rect.Contains(pointer)?PrintBlack:Color.white,strong);
            }
            if (CanChangeResolution)
            {
                for (int side=-1;side<=1;side+=2)
                {
                    var r=new Rect(857+side*168,352,64,64);
                    Add(r,Cmd.Resolution,side);
                    bool hot=r.Contains(pointer);
                    Comic.Arrow(Grow(new Rect(r.x+9,r.y+15,46,34),hot?4:0),side<0?180:0,hot?Turquoise:Color.white);
                }
            }
            Label(new Rect(754,348,270,72),ResolutionLabel,28,Color.white,strong);
            void Toggle(float y,bool off,Cmd cmd,ref float knob)
            {
                var hit=new Rect(821,y,268,72);
                Add(hit,cmd);
                Label(new Rect(821,y,160,72),off?"Выкл.":"Вкл.",26,hit.Contains(pointer)?Turquoise:Color.white,strong);
                var rail=new Rect(992,y+12,94,48);
                if(hit.Contains(pointer))Comic.Paint(Offset(Grow(rail,4),3,1),Comic.Mark.Banner,Comic.Pink);
                knob=Mathf.MoveTowards(knob,off?0:1,FrameStep/.14f);
                float slide=Mathf.SmoothStep(0,1,knob);
                Comic.Plate(rail,Color.Lerp(Slate,Turquoise,slide),3);
                Comic.Paint(new Rect(998+46*slide,y+17,36,37),Comic.Mark.Badge,off?Cream:PrintBlack);
            }
            Toggle(448,draftQuiet,Cmd.Quiet,ref soundKnob);
            Toggle(548,draftMusicOff,Cmd.Music,ref musicKnob);
            Toggle(633,draftGentle,Cmd.Gentle,ref motionKnob);

            var save=new Rect(537,706,366,80);
            SettingButton(save,"Запечатлеть",Cmd.ApplyDisplay,31,true);
            var matrix=GUI.matrix;
            Pivot(new Vector2(595,746),-11);
            Print(popArt,new Rect(572,719,46,54),new Rect(1321,862,130,150));
            GUI.matrix=matrix;

            if (!discardSettings) return;
            spots.Clear();
            Box(screen,Fade(PrintBlack,.72f));
            var dialog=new Rect(342,286,756,328);
            Comic.Paint(Offset(dialog,10,12),Comic.Mark.Sheet,Turquoise);
            Panel(dialog,Cream);
            Fibres(dialog);
            Label(new Rect(372,320,696,70),"Точно хотите выйти из настроек?",34,PrintBlack,strong);
            Label(new Rect(372,392,696,54),"Изменения не сохранятся.",26,Ink,regular);
            SettingButton(new Rect(402,490,252,70),"Да",Cmd.Discard,26);
            SettingButton(new Rect(682,490,356,70),"Вернуться",Cmd.Close,26);
        }

        void SettingButton(Rect rect,string text,Cmd command,int size,bool photo=false)
        {
            Add(rect,command);
            bool hover=rect.Contains(pointer);
            rect=hoverFX.Button(rect,true,photo,hover,hover&&pressed.cmd==command);
            if (photo) rect.xMin+=58;
            Label(rect,text,size,PrintBlack,strong);
        }
    }
}
