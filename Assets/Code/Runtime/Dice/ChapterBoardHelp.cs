using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        const int TriedWheel=32, TriedTray=64;
        const float HintDuration=6.5f, RollDuration=3.4f;
        int boardHint;
        float hintLife,rollLife,zoomLife,manualZoom=-1;
        bool rollingDie,reportStop;
        bool BeforeFirstThrow=>AtLake&&run.page==Page.Map&&run.space==0&&run.travel==0;
        float BoardZoom=>manualZoom>=0?manualZoom:closeView?1:0;

        void BeginBoard()
        {
            mailOpen=rollingDie=false;
            reportStop=AtLake&&run.page is Page.Upgrade or Page.Event or Page.Market;
            boardHint=0;
            hintLife=rollLife=zoomLife=announcing=mailAge=0;
            manualZoom=-1;
            if(BeforeFirstThrow)NextHint();
        }

        void NextHint()
        {
            boardHint=(run.lessons&SkipGuidance)!=0?0:
                (run.lessons&TriedWheel)==0?TriedWheel:(run.lessons&TriedTray)==0?TriedTray:0;
            hintLife=HintDuration;
        }

        void TickBoard()
        {
            if(mailOpen){mailAge+=FrameStep;return;}
            if(moving||photoCamera||pause||settings||manual||wardrobe||planOpen||ShowingLevel)return;
            if(rollingDie)
            {
                rollingDie=false;
                if(run.travel>0)rollLife=RollDuration;
            }
            if(reportStop)
            {
                reportStop=false;
                if(!string.IsNullOrEmpty(run.report) && run.space!=run.Gate)Say(run.report);
            }
            if(boardHint!=0&&approach>.85f)
            {
                hintLife-=FrameStep;
                if(hintLife<=0)
                {
                    run.lessons|=boardHint;
                    NextHint();
                    Save();
                }
            }
            rollLife=Mathf.Max(0,rollLife-FrameStep);
            zoomLife=Mathf.Max(0,zoomLife-FrameStep);
            announcing=Mathf.Max(0,announcing-FrameStep);
        }

        void WheelZoom(float direction)
        {
            if(!ChoosingStop||mailOpen||photoCamera||direction==0)return;
            SetZoom(Mathf.Clamp01(BoardZoom+Mathf.Sign(direction)*.25f));
        }

        void SetZoom(float value)
        {
            zoomLife=1.55f;
            if(Mathf.Approximately(value,BoardZoom))return;
            manualZoom=value;
            if(boardHint!=TriedWheel)return;
            run.lessons|=TriedWheel;
            NextHint();
            Save();
        }

        void MouseGlyph(Vector2 p,float scale,bool active)
        {
            var matrix=GUI.matrix;
            Comic.Turn(p,-6,scale);
            Box(new Rect(p.x-21,p.y-31,42,62),Ink,21);
            Box(new Rect(p.x-17,p.y-27,34,54),Cream,17);
            Box(new Rect(p.x-1.6f,p.y-27,3.2f,25),Ink);
            Box(new Rect(p.x-17,p.y-3,34,3),Ink);
            Box(new Rect(p.x-8,p.y-23,16,24),Ink,8);
            float dy=active?Mathf.Sin(ViewTime*6)*3:0;
            Box(new Rect(p.x-5,p.y-18+dy,10,14),active?Comic.Coral:Gold,5);
            GUI.matrix=matrix;
        }

        void ZoomButton(Rect box)
        {
            bool over=box.Contains(pointer)&&!mailOpen;
            Add(box,Cmd.Look);
            var r=hoverFX.Button(box,true,BoardZoom>.5f,over,over&&pressed.cmd==Cmd.Look);
            MouseGlyph(r.center,.71f,over||zoomLife>0||boardHint==TriedWheel);
            if(!mailOpen&&(over||zoomLife>0))
            {
                var bar=new Rect(box.center.x-89,box.yMax+14,178,42);
                Comic.Plate(bar,Ink);
                Label(new Rect(bar.x+7,bar.y,28,40),"−",22,Cream,strong);
                Label(new Rect(bar.xMax-35,bar.y,28,40),"+",22,Cream,strong);
                SliderTrack(new Rect(bar.x+36,bar.y+14,106,14),lean);
            }
        }

        void SliderTrack(Rect r,float value)
        {
            Comic.Gauge(r,value,Comic.Mint);
            var thumb=new Vector2(r.x+value*r.width,r.center.y);
            Marker(thumb,10,Ink);
            Marker(thumb,7,Gold);
        }

        void TimedCard(Rect r,float life,float duration)
        {
            Comic.Paint(Offset(r,7,5),Comic.Mark.Banner,Comic.Pink);
            Comic.Plate(r,Ink,3,Comic.Mark.Banner);
            Comic.Paint(new Rect(r.x+5,r.y+10,100,r.height-20),Comic.Mark.Halftone,Fade(Cream,.18f));
            Comic.Gauge(new Rect(r.x+26,r.yMax-19,r.width-52,9),life/duration,Gold);
        }

        bool DrawBoardHint()
        {
            if(rollLife>0&&run.travel>0)
            {
                var old=GUI.matrix;
                var r=new Rect(485-45*Mathf.SmoothStep(0,1,announcing/.22f),Viewport.y+24,470,101);
                Comic.Turn(r.center,-1,Comic.Pop(RollDuration-rollLife+.04f));
                TimedCard(r,rollLife,RollDuration);
                PipDie(new Rect(r.x+24,r.y+14,58,58),run.travel,false);
                int steps=run.travel+(run.tailwind?2:0);
                Label(new Rect(r.x+94,r.y+6,344,43),(steps==1?"Выпал ":"Выпало ")+Steps(steps),28,Gold,display);
                string next=run.Reach==run.Gate?"До боя "+Steps(run.Gate-run.space):
                    run.CanLand(run.Reach-1)?"Можно остановиться раньше":"Нажми на подсвеченную клетку";
                if(run.space==0)next="Нажми на подсвеченные мечи";
                Label(new Rect(r.x+90,r.y+46,350,28),run.tailwind?"Попутный ветер  +2":next,17,Cream,strong);
                GUI.matrix=old;
                return true;
            }
            bool zoom=boardHint==TriedWheel;
            if(boardHint==0||approach<.75f||!BeforeFirstThrow)return false;
            var target=TableDie();
            bool visible=Grow(Viewport,-16).Contains(target.center);
            var area=new Rect(452,Viewport.y+27,536,126);
            TimedCard(area,hintLife,HintDuration);
            var icon=new Vector2(area.x+68,area.y+55);
            if(zoom)
            {
                MouseGlyph(icon,1.08f,true);
                float rise=4*Mathf.Sin(ViewTime*6);
                Comic.Arrow(new Rect(icon.x-16,icon.y-44+rise,32,21),-90,Comic.Mint);
                Comic.Arrow(new Rect(icon.x-16,icon.y+25+rise,32,21),90,Gold);
                Label(new Rect(area.x+113,area.y+8,394,36),"1 / 2   Масштаб карты",23,Comic.Mint,display);
                Label(new Rect(area.x+107,area.y+44,406,30),"Вверх — ближе, вниз — дальше",19,Cream,strong);
                SliderTrack(new Rect(area.x+147,area.y+81,322,13),.5f+.45f*Mathf.Sin(ViewTime*3));
            }
            else
            {
                PipDie(new Rect(icon.x-29,icon.y-28,58,58),5,true);
                Label(new Rect(area.x+106,area.y+13,387,38),"2 / 2   Первый бросок",24,Gold,display);
                Label(new Rect(area.x+95,area.y+51,416,46),visible?"Нажми на красный кубик в лотке":
                    "Отдали карту и нажми на красный кубик",19,Cream,strong);
                if(visible)PointToDie(target);
            }
            return true;
        }

        void PointToDie(Rect target)
        {
            float lift=6*Mathf.Sin(ViewTime*5);
            var arrow=new Rect(target.center.x-35,target.y-65+lift,70,50);
            Comic.Arrow(arrow,90,Gold);
            Comic.Paint(new Rect(target.xMax-9,target.y+4,30,37),Comic.Mark.Spark,Cream);
        }
    }
}
