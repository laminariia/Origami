using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        static readonly Color PrintBlack=new Color32(34,32,44,255), Turquoise=new Color32(111,222,207,255);
        Texture2D popArt, typeArt;
        string buildLabel;
        Cmd menuHover;
        float hoverStart;

        Rect Viewport => new Rect(-Margin/Scale,new Vector2(Screen.width,Screen.height)/Scale);

        // Rows are Through The Black, InkVerse and Phorssa. Pixel bounds exclude neighboring prints.
        static void Print(Texture2D plate,Rect destination,Rect source)
        {
            GUI.DrawTextureWithTexCoords(destination,plate,new Rect(source.x/plate.width,1-source.yMax/plate.height,
                source.width/plate.width,source.height/plate.height));
        }

        void PaperBurst(Rect rect,Rect crop,float age)
        {
            float split=Mathf.Clamp01(1-age/.16f);
            if (split>0)
            {
                float shift=rect.width*.056f*split*split;
                GUI.color=new Color32(246,121,86,220);
                Print(popArt,Offset(rect,-shift,shift*.26f),crop);
                GUI.color=new Color32(111,222,207,220);
                Print(popArt,Offset(rect,shift,-shift*.26f),crop);
                GUI.color=Color.white;
            }
            Print(popArt,rect,crop);
        }

        static float PopScale(float age)
        {
            float t=Mathf.Clamp01(age/.23f)-1;
            return 1+.47f*t*t*(3.25f*t+2.25f);
        }

        void DrawCover()
        {
            var screen=Viewport;
            float axis=screen.x+Mathf.Max(433,screen.width*.28f);
            Print(popArt,new Rect(screen.x,screen.y,axis-screen.x+612,screen.height),new Rect(1244,803,760,32));
            float now=ViewTime;
            int beat=Mathf.FloorToInt(now/1.76f);
            float age=now-beat*1.76f;
            bool saved=run!=null || previousRun!=null;
            var center=new Vector2(axis,saved?218:266);
            var matrix=GUI.matrix;
            float angle=-3.5f+Mathf.Sin(now*2)*.7f;
            Pivot(center,angle+Mathf.Sin(age*18)*Mathf.Exp(-age*10)*6,PopScale(age+.036f));
            PaperBurst(new Rect(axis-381,center.y-143,762,286),new Rect(0,0,2048,768),age);
            GUI.matrix=matrix;
            Pivot(center,angle,PopScale(age+.062f)+.012f*Mathf.Sin(age*3.57f));
            Print(typeArt,new Rect(axis-298,center.y-64,596,128),new Rect(0,680*(beat%3),1820,380));
            GUI.matrix=matrix;

            float left=axis-284;
            float top=center.y+152;
            if (saved)
            {
                CoverButton(new Rect(left,top,396,100),"Продолжить",Cmd.Load,new Rect(0,532,800,144));
                CoverButton(new Rect(left,top+110,604,100),"Начать новую игру",Cmd.New,new Rect(800,532,1248,144));
            }
            else CoverButton(new Rect(left,top,416,100),"Начать игру",Cmd.New,new Rect(0,384,920,144));
            float settingsY=top+(saved?220:110);
            CoverButton(new Rect(left,settingsY,372,100),"Настройки",Cmd.Settings,new Rect(920,384,680,144));
            CoverButton(new Rect(left,settingsY+110,244,100),"Выйти",Cmd.Quit,new Rect(1600,384,448,144));

            var version=new Rect(screen.xMax-270,screen.yMax-58,240,34);
            Label(Offset(version,1,2),buildLabel,20,PrintBlack,strong,TextAnchor.MiddleRight);
            Label(version,buildLabel,20,Cream,strong,TextAnchor.MiddleRight);
        }

        void CoverButton(Rect rect,string text,Cmd command,Rect crop)
        {
            Add(rect,command);
            if (!rect.Contains(pointer))
            {
                if (menuHover==command) menuHover=Cmd.None;
                Label(Offset(rect,2,4),text,43,PrintBlack,strong,TextAnchor.MiddleLeft);
                Label(rect,text,43,Cream,strong,TextAnchor.MiddleLeft);
                return;
            }
            if (menuHover!=command) { menuHover=command; hoverStart=ViewTime; }
            float age=ViewTime-hoverStart;
            int beat=Mathf.FloorToInt(age/1.02f);
            float scale=PopScale(age+.028f)*(pressed.cmd==command ? .91f : 1);
            var matrix=GUI.matrix;
            var pivot=new Vector2(rect.x,rect.center.y);
            Pivot(pivot,-1.5f+Mathf.Sin(age*23)*Mathf.Exp(-age*9)*3,scale);
            float phase=age-beat*1.02f;
            PaperBurst(new Rect(rect.x-rect.width*.19f,pivot.y-51,rect.width*1.24f,106),new Rect(0,768,1200,256),phase);
            Pivot(pivot,0,PopScale(phase+.054f));
            crop.y+=680*(beat%3);
            Print(typeArt,new Rect(rect.x-16,pivot.y-32,rect.width*.93f,66),crop);
            GUI.matrix=matrix;
        }
    }
}
