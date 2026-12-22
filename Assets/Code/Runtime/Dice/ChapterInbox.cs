using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        static readonly Kind[] Letters={Kind.Lion,Kind.Crane,Kind.Frog,Kind.Helper,Kind.Turtle};
        static string PlanName(Kind kind)=>Book.Names[(int)kind];
        bool mailOpen;
        float mailAge,announcing;
        Rect mailPanel;

        void Announce(Kind kind)
        {
            if(!run.Unread(kind))return;
            announcing=3.45f;
            Sound(Cue.Page);
        }

        void ToggleMail()
        {
            mailOpen=!mailOpen;
            mailAge=announcing=0;
        }

        void UnreadBadge(Vector2 point,int count=0)
        {
            float side=count==0?25:38;
            var r=new Rect(point.x-side*.5f,point.y-side*.5f,side,side);
            Comic.Paint(Grow(r,3),Comic.Mark.Badge,Ink);
            Comic.Paint(Grow(r,1),Comic.Mark.Badge,Cream);
            Comic.Paint(Grow(r,-1),Comic.Mark.Badge,Red);
            Label(r,count==0?"!":count.ToString(),count==0?16:21,Cream,strong);
        }

        void DrawInbox(float right,float top)
        {
            int all=0,unread=0;
            foreach(var kind in Letters)
            {
                if(kind==run.party[0].kind)continue;
                if(run.HasPlan(kind))all++;
                if(run.Unread(kind))unread++;
            }
            if(mailOpen)spots.Clear();
            float reveal=Mathf.SmoothStep(0,1,Mathf.Min(announcing,3.45f-announcing)/.22f);
            float extra=194*reveal;
            var button=new Rect(right-288-extra,top,65+extra,57);
            bool hot=button.Contains(pointer);
            bool alert=unread>0;
            var matrix=GUI.matrix;
            if(announcing>0)Comic.Turn(button.center,0,Comic.Pop(3.49f-announcing));
            Add(button,Cmd.Inbox);
            var box=hoverFX.Button(button,true,mailOpen,hot,hot&&pressed.cmd==Cmd.Inbox,ornament:false);
            var glyph=new Rect(box.x+11,box.y+10,41,37);
            float hop=alert&&!mailOpen?Mathf.Sin(ViewTime*4)*2:0;
            glyph.y+=hop;
            Comic.Turn(glyph.center,-4+hop,hot?1.13f:1);
            Comic.Paint(Grow(glyph,2),Comic.Mark.Plane,Ink);
            Comic.Paint(Grow(glyph,-2),Comic.Mark.Plane,alert?Comic.Mint:Cream);
            Comic.Paint(glyph,Comic.Mark.Wing,Ink);
            GUI.matrix=matrix;
            if(reveal>.65f)
                Label(new Rect(button.x+52,top,extra-4,56),"Новый чертёж",21,Ink,display);
            if(alert)UnreadBadge(new Vector2(button.xMax-3,top+3),unread);

            if(!mailOpen)
            {
                if(hot&&announcing<=0)
                {
                    var tag=new Rect(button.center.x-115,button.yMax+14,230,42);
                    Comic.Plate(tag,Ink);
                    Label(tag,"Уведомления",18,Cream,strong);
                }
                return;
            }

            float slide=1-Mathf.SmoothStep(0,1,mailAge/.16f);
            var panel=new Rect(right-435,top+84-14*slide,435,92+Mathf.Max(1,all)*90);
            mailPanel=panel;
            Comic.Paint(Offset(panel,8,7),Comic.Mark.Sheet,Comic.Pink);
            Panel(panel,Ink,16);
            Headline(new Rect(panel.x+9,panel.y+4,408,61),"Уведомления",29,Comic.Mint);
            if(all==0)Label(new Rect(panel.x+30,panel.y+68,375,80),"Здесь появятся чертежи,\nкоторые ты выиграешь в бою.",18,Cream,strong);
            int index=0;
            foreach(var kind in Letters)
            {
                if(kind==run.party[0].kind || !run.HasPlan(kind))continue;
                var row=new Rect(panel.x+16,panel.y+72+90*index++,401,79);
                var arrow=new Rect(row.xMax-78,row.y+10,65,57);
                bool selected=row.Contains(pointer);
                bool fresh=run.Unread(kind);
                Comic.Plate(row,selected?Gold:Cream,2);
                Avatar(new Rect(row.x+9,row.y+9,69,60),kind,fresh||selected);
                if(fresh)UnreadBadge(new Vector2(row.x+68,row.y+11));
                Label(new Rect(row.x+98,row.y+8,213,24),fresh?"Новый чертёж":"Чертёж",16,fresh?Red:Slate,strong,TextAnchor.MiddleLeft);
                Label(new Rect(row.x+98,row.y+29,218,43),PlanName(kind),25,Ink,display,TextAnchor.MiddleLeft);
                Comic.Plate(arrow,Ink,2,Comic.Mark.Badge);
                Comic.Arrow(Grow(arrow,selected?-9:-12),-8,selected?Comic.Mint:Gold);
                Add(row,Cmd.OpenPlan,(int)kind);
            }
        }
    }
}
