using System;
using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        static readonly Color Ink = new Color32(48,45,43,255), Cream = new Color32(255,249,239,255),
            Moss = new Color32(75,86,97,255), Red = new Color32(168,63,44,255),
            Gold = new Color32(235,193,107,255), Slate = new Color32(96,89,81,255),
            Plum = new Color32(100,65,84,255), Paper = new Color32(241,228,206,255),
            HealthTrack = new Color32(21,19,18,255), HealthFill = new Color32(87,111,130,255),
            Shadow = new Color32(43,35,29,43), Pale=new Color32(226,219,207,255);
        static readonly Color[] Dye = { new Color32(57,83,70,255),new Color32(53,77,106,255),
            new Color32(135,58,51,255),Plum,new Color32(112,67,84,255),Plum,
            new Color32(121,71,29,255),new Color32(90,58,80,255),Ink,new Color32(86,69,101,255) };
        GUIStyle style;
        readonly GUIContent content=new GUIContent();
        static Rect Grow(Rect r,float n)=>new Rect(r.x-n,r.y-n,r.width+n*2,r.height+n*2);
        static Rect Offset(Rect r,float x,float y)=>new Rect(r.x+x,r.y+y,r.width,r.height);
        static Color Fade(Color c,float alpha) { c.a=alpha;return c; }
        static void Box(Rect r,Color color,float radius=0)
        {
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
        }
        static void Panel(Rect r,Color color,float radius=16)
        {
            radius=Math.Min(12,radius);
            Box(Offset(r,0,3),Shadow,radius);
            Box(r,color,radius);
        }
        static void Line(Vector2 a,Vector2 b,float w,Color color)
        {
            var old=GUI.matrix;
            var delta=b-a;
            Pivot(a,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
            Box(new Rect(a.x,a.y-w*.5f,delta.magnitude,w),color,w*.5f);
            GUI.matrix=old;
        }
        void Label(Rect r,string text,int size,Color color,Font face=null,TextAnchor align=TextAnchor.MiddleCenter)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (style==null) style=new GUIStyle { wordWrap=true,clipping=TextClipping.Clip,richText=false };
            style.font=face?face:regular;
            style.alignment=align;
            style.fontSize=size;
            style.normal.textColor=color;
            content.text=text;
            // Keep one-line captions readable even with a wide, twelve-letter name.
            if (text.Length>6 && r.height<size*2.3f && !text.Contains("\n"))
            {
                float width=style.CalcSize(content).x;
                if (width>r.width) style.fontSize=Mathf.Max(10,Mathf.FloorToInt(size*(r.width-2)/width));
            }
            GUI.Label(r,content,style);
        }

        void Button(Rect r,string text,Cmd cmd,int id=0,bool active=true,int size=20)
        {
            if (active) Add(r,cmd,id);
            bool hover=active && r.Contains(pointer);
            bool down=hover && pressed.cmd==cmd && pressed.id==id;
            bool primary=active && (cmd==Cmd.Throw || cmd==Cmd.Land || cmd==Cmd.ApplyDisplay || cmd==Cmd.Improve || cmd==Cmd.Back || cmd==Cmd.Enter || cmd==Cmd.End ||
                cmd==Cmd.Turtle || (cmd==Cmd.ReturnBoard && !FirstPlan) || (cmd==Cmd.Desk && inviting) || cmd==Cmd.Load || (cmd==Cmd.New && run==null) || (cmd==Cmd.Close && !confirm && !settings) ||
                cmd==Cmd.Yes || cmd==Cmd.Level || cmd==Cmd.Retry || cmd==Cmd.Fold || cmd==Cmd.More);
            bool inParty=active && cmd==Cmd.Toggle && run.party[id].active;
            var box=Offset(r,0,down?2:hover?-1:0);
            if (primary)
            {
                Box(new Rect(box.x,box.yMax-6,box.width-16,9),Shadow,4);
                Box(new Rect(box.x,box.y,box.width-16,box.height),Red,4);
                Box(new Rect(box.xMax-32,box.y,32,box.height-16),Red,4);
                GUI.DrawTexture(new Rect(box.xMax-20,box.yMax-20,20,20),foldCorner);
            }
            else
            {
                float radius=r.height<44?5:8;
                var fill=!active?Pale:inParty?Ink:hover?Paper:Cream;
                Box(box,hover?Ink:Color.Lerp(Paper,Ink,.4f),radius);
                Box(Grow(box,-2),fill,radius-2);
            }
            Label(box,text,size,!active?Slate:primary || inParty?Cream:Ink,strong);
        }

        static Rect UV(Rect r)=>new Rect(r.x/1254,1-r.yMax/1254,r.width/1254,r.height/1254);
        void Portrait(Kind kind,Rect area)
        {
            var custom=Artwork(kind);
            if (custom)
            {
                GUI.DrawTexture(area,custom,ScaleMode.ScaleToFit,true);
                return;
            }
            var r=Cuts[(int)kind];
            float k=Mathf.Min(area.width/r.width,area.height/r.height);
            GUI.DrawTextureWithTexCoords(new Rect(area.center.x-r.width*k/2,area.center.y-r.height*k/2,
                r.width*k,r.height*k),cast,UV(r));
        }

        static void Marker(Vector2 p,float radius,Color color)
        {
            Box(new Rect(p.x-radius,p.y-radius,radius*2,radius*2),color,radius);
        }
        static void Stamp(Rect r,Kind kind,Color color)
        {
            var p=r.center;
            float s=r.width*.36f;
            switch (kind)
            {
                case Kind.Frog:
                    Marker(p+new Vector2(-s*.6f,-s*.37f),s*.5f,color);
                    Marker(p+new Vector2(s*.6f,-s*.37f),s*.5f,color);
                    Box(new Rect(p.x-s,p.y-s*.3f,s*2,s),color,s*.42f);break;
                case Kind.Turtle:
                    Box(new Rect(p.x-s,p.y-s*.8f,s*2,s*1.6f),color,s*.55f);
                    Marker(p+Vector2.right*s,s*.35f,color);break;
                case Kind.Crane:
                    Line(p+new Vector2(-s,-s*.55f),p+Vector2.up*s*.7f,s*.54f,color);
                    Line(p+new Vector2(s,-s*.55f),p+Vector2.up*s*.7f,s*.54f,color);break;
                case Kind.Lion:
                    for(int i=-1;i<=1;i++) Line(p+new Vector2(i*s,-s),p+new Vector2(i*s*.64f,s*.6f),s*.5f,color);
                    Line(p+new Vector2(-s*.68f,s*.6f),p+new Vector2(s*.68f,s*.6f),s*.55f,color);break;
                case Kind.Any:
                    for(int i=-1;i<=1;i++) Line(p+new Vector2(i*s*.78f-s*.28f,s*.74f),
                        p+new Vector2(i*s*.78f+s*.28f,-s*.74f),s*.33f,color);
                    break;
                default:
                    Line(p-new Vector2(s,s),p+new Vector2(s,s),s*.55f,color);
                    Line(p+new Vector2(-s,s),p+new Vector2(s,-s),s*.55f,color); break;
            }
        }

        static void PipDie(Rect r,int value,bool raised,bool selected=false)
        {
            if (selected) Box(Grow(r,5),Gold,15);
            if (raised) Panel(r,Cream,r.width*.21f);
            else Box(r,Cream,r.width*.21f);
            float m=r.width*.235f;
            void Dot(float u,float v)=>Marker(r.center+new Vector2(u*m,v*m),r.width*.078f,Ink);
            if (value%2==1) Dot(0,0);
            if (value>=2) { Dot(1,-1);Dot(-1,1); }
            if (value>=4) { Dot(-1,-1);Dot(1,1); }
            if (value==6) { Dot(-1,0);Dot(1,0); }
        }
        static Rect Cell(Rect grid,int columns,int rows,int slot,int size,float gap)
        {
            float dx=(grid.width+gap)/columns, dy=(grid.height+gap)/rows;
            return new Rect(grid.x+(slot/rows)*dx,grid.y+(slot%rows)*dy,dx-gap,dy*size-gap);
        }

        static Rect Equipped(Rect grid,int slot,int size,float gap) => Cell(grid,2,2,slot,size,gap);

        Rect CardRect(int slot,int size) => Field.enemy ? new Rect(840,210,520,292) :
            Equipped(new Rect(795,153,614,392),slot,size,14);

        static void EmptyCell(Rect r,Color line)
        {
            Box(r,Fade(Cream,.22f),12);
            for (int axis=0;axis<2;axis++)
            {
                float length=(axis==0?r.width:r.height)-22;
                int n=Mathf.Max(1,Mathf.RoundToInt(length/17));
                float delta=length/n;
                for(int j=0;j<n;j++)
                {
                    float pos=11+(j+.14f)*delta;
                    if (axis==0)
                    {
                        Box(new Rect(r.x+pos,r.y+3,.72f*delta,2.5f),line);
                        Box(new Rect(r.x+pos,r.yMax-5,.72f*delta,2.5f),line);
                    }
                    else
                    {
                        Box(new Rect(r.x+3,r.y+pos,2.5f,.72f*delta),line);
                        Box(new Rect(r.xMax-5,r.y+pos,2.5f,.72f*delta),line);
                    }
                }
            }
        }

        void Health(Figure f,Rect r)
        {
            Box(r,HealthTrack,5);
            float w=(r.width-6)*f.hp/f.max;
            if (w>0) Box(new Rect(r.x+3,r.y+3,w,r.height-6),f.hp*3<=f.max?Red:HealthFill,3);
            Label(r,f.Alive?f.hp+" / "+f.max:"Смята",16,Cream,strong);
        }

        string hoverInfo;
        int hintMask;
        void Units(bool foe)
        {
            var row=foe?Field.foes:Field.heroes;
            for(int i=0;i<row.Length;i++)
            {
                int key=foe?i+3:i;
                var r=UnitRect(foe,i,row.Length);
                var actual=row[i];
                var f=impact>.66f && hitBefore!=null ? (foe?hitBefore.foes:hitBefore.heroes)[i] : actual;
                bool target=foe && !Field.enemy && i==Field.priority;
                bool highlight=(hintMask & (1<<key))!=0;
                bool selected=foe?inspecting==i || (Field.enemy && aiMove?.Actor==i):inspecting<0 && focus==i;
                var panel=new Rect(r.center.x-84,r.yMax+2,168,50);
                bool active=!Field.enemy && !Field.Done && actual.Alive;
                var hit=new Rect(r.x+5,r.y,r.width-10,panel.yMax-r.y);
                if (active && inspecting<0) Add(new Rect(hit.x,hit.y,hit.width,foe?hit.height-50:hit.height),foe?Cmd.Foe:Cmd.Ally,i);
                if(target || highlight || selected || (active && hit.Contains(pointer)))
                    Box(Grow(panel,4),target?Red:highlight || selected?Gold:Ink,10);
                Panel(panel,Cream,7);
                if (foe)
                {
                    if (active && inspecting<0) Add(new Rect(panel.x,panel.y,121,50),Cmd.Foe,i);
                    var look=new Rect(panel.xMax-44,panel.y+3,44,44);
                    if (!Field.enemy && !Field.Done)
                    {
                        Add(look,Cmd.InspectFoe,i);
                        Box(look,inspecting==i?Gold:look.Contains(pointer)?Pale:Paper,7);
                        var p=look.center-new Vector2(3,3);
                        Marker(p,11,Ink);
                        Marker(p,7,Cream);
                        Line(p+new Vector2(6,6),p+new Vector2(15,15),4,Ink);
                        if(look.Contains(pointer)) hoverInfo="Осмотреть снаряжение · "+f.Name;
                    }
                    panel.width-=44;
                }
                Label(new Rect(panel.x,panel.y,panel.width,24),f.Name,17,Ink,strong);
                Health(f,new Rect(panel.x+4,panel.y+23,panel.width-8,23));
                if(target || highlight)
                {
                    var v=new Vector2(r.center.x,r.y-17);
                    for(int pass=0;pass<2;pass++)
                    {
                        float w=pass==0?12:7;
                        Color c=pass==0?Cream:foe?Red:Moss;
                        Line(v+new Vector2(-14,-8),v+new Vector2(0,6),w,c);
                        Line(v+new Vector2(0,6),v+new Vector2(14,-8),w,c);
                    }
                }
                if(f.Alive) Flags(f,new Rect(r.x,panel.yMax+4,r.width,28));
                Outcome(r,key);
            }
        }
    }
}
