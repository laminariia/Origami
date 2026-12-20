using System;
using System.Collections.Generic;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        const string DisplayInitialized = "Origami.Display.Initialized";
        readonly List<Vector2Int> sizes = new List<Vector2Int>();
        bool settings, draftFullscreen;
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
        bool DisplayChanged => draftFullscreen!=Screen.fullScreen || SelectedSize!=CurrentSize;
        string ResolutionLabel => SelectedSize.x+" × "+SelectedSize.y;

        void OpenSettings()
        {
            settings=true;
            ChooseMode(Screen.fullScreen,CurrentSize);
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
            if (fullscreen==Screen.fullScreen) Offer(CurrentSize);
            if (sizes.Count==0) sizes.Add(new Vector2Int(Math.Max(1,limit.x),Math.Max(1,limit.y)));
            sizes.Sort((a,b)=>a.x==b.x?a.y.CompareTo(b.y):a.x.CompareTo(b.x));
            resolutionIndex=sizes.IndexOf(preferred);
            if (resolutionIndex<0) resolutionIndex=sizes.Count-1;
        }

        void ApplyDisplay()
        {
            if (!settings || !DisplayChanged) return;
            var size=SelectedSize;
            Screen.SetResolution(size.x,size.y,draftFullscreen?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
            settings=false;
        }
    }
}
