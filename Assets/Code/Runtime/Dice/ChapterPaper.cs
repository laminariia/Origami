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
            GUI.Label(r,content,style);
        }

        void Button(Rect r,string text,Cmd cmd,int id=0,bool active=true,int size=20)
        {
            if (active) Add(r,cmd,id);
            bool hover=active && r.Contains(pointer);
            bool down=hover && pressed.cmd==cmd && pressed.id==id;
            bool primary=active && (cmd==Cmd.ApplyDisplay || cmd==Cmd.Improve || cmd==Cmd.Back || cmd==Cmd.Enter || cmd==Cmd.End ||
                cmd==Cmd.Load || (cmd==Cmd.New && run==null) || (cmd==Cmd.Close && !confirm && !settings) ||
                cmd==Cmd.Yes || cmd==Cmd.Retry || cmd==Cmd.Fold || cmd==Cmd.More);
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
            if (kind==Kind.Frog && madeFrog)
            {
                GUI.DrawTexture(area,madeFrog,ScaleMode.ScaleToFit,true);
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
        int poolSize;
        Rect DieRect(int index)
        {
            int n=Field.dice.Length;
            while (n>0 && Field.dice[n-1]==0) n--;
            poolSize=Math.Max(n,poolSize);
            return new Rect(720+(index-(poolSize-1)*.5f)*93-36,804,72,72);
        }
        static Rect Cell(Rect grid,int columns,int rows,int slot,int size,float gap)
        {
            float dx=(grid.width+gap)/columns, dy=(grid.height+gap)/rows;
            return new Rect(grid.x+(slot/rows)*dx,grid.y+(slot%rows)*dy,dx-gap,dy*size-gap);
        }

        static Rect Equipped(Rect grid,int slot,int size,float gap) => Cell(grid,2,2,slot,size,gap);

        Rect CardRect(int slot,int size) => Field.enemy ? new Rect(544,263,352,252) :
            Equipped(new Rect(378,231,684,318),slot,size,15);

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

        void Mini(Figure f,Rect grid)
        {
            for (int i=0;i<4;i++)
            {
                var p=f.At(i);
                if (p!=null && p.slot!=i) continue;
                var r=Equipped(grid,i,p?.Card.Size??1,3);
                bool ready=p!=null && f.Alive && (p.Card.Cost==0 || (p.spent<p.Card.Uses && p.heals<2));
                Box(r,p==null?Fade(Ink,.13f):ready?Dye[(int)p.Card.Owner]:Slate,5);
                if (p==null) continue;
                Stamp(new Rect(r.center.x-28,r.center.y-10,20,20),p.Card.Owner,Cream);
                Glyph(new Rect(r.center.x+3,r.center.y-11,22,22),p.id);
                if (p.plus) Marker(new Vector2(r.xMax-5,r.y+5),3,Gold);
                if (r.Contains(pointer) && !Field.enemy && !Dragging && pending<0)
                    hoverInfo = p.Card.Name+" · "+p.Card.Rule+"\n"+p.Card.Text;
                if (!ready && p.Card.Cost!=0) Line(new Vector2(r.x+3,r.yMax-3),new Vector2(r.xMax-3,r.y+3),2,Paper);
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
            for (int i=0;i<row.Length;i++)
            {
                var f=row[i];
                var r=UnitRect(foe,i,row.Length);
                int key=foe?i+3:i;
                bool target=foe && !Field.enemy && i==Field.priority;
                bool highlight=(hintMask & (1<<key))!=0;
                if (foe && f.Alive && !Field.enemy && r.Contains(pointer) && pending<0 && !Dragging)
                {
                    hoverInfo=focus<0?"":target?"Цель закреплена. Нажми ещё раз, чтобы снять прицел.\n":
                        "Нажми, чтобы закрепить цель.\n";
                    foreach (var p in f.kit)
                        if (p.slot>=0) hoverInfo+=p.Card.Name+" ("+p.Card.Rule+") · "+p.Card.Text+"\n";
                    hoverInfo=hoverInfo.TrimEnd();
                }
                var panel=new Rect(r.x+4,r.y+(foe?94:84),r.width-8,foe?60:113);
                bool selected=foe?Field.enemy && aiMove?.Actor==i:!Field.enemy && focus==i;
                if (!Field.enemy && !Field.Done && f.Alive)
                    Add(r,foe?Cmd.Foe:Cmd.Ally,i);
                if (target || highlight || selected || (r.Contains(pointer) && f.Alive))
                    Box(Grow(panel,4),target?Red:highlight || selected?Gold:Ink,12);
                Panel(panel,Cream,8);
                Label(new Rect(panel.x,panel.y+1,panel.width,30),f.Name,19,Ink,strong);
                Health(f,new Rect(panel.x+9,panel.y+32,panel.width-18,23));
                if (!foe) Mini(f,new Rect(panel.x+7,panel.y+59,panel.width-14,49));
                if (target || highlight)
                {
                    var v=new Vector2(r.xMax-22,r.y+42);
                    Marker(v,19,foe?Red:Moss); Marker(v,13,Cream); Marker(v,8,foe?Red:Moss);
                    Box(new Rect(v.x-23,v.y-1,46,2),foe?Red:Moss);
                    Box(new Rect(v.x-1,v.y-23,2,46),foe?Red:Moss);
                }
                if (f.Alive) Flags(f,new Rect(r.x,foe?panel.yMax+6:r.y-36,r.width,30));
                if (impact>0 && !string.IsNullOrEmpty(floats[key]))
                {
                    var box=new Rect(r.x,r.y+26*impact,r.width,49);
                    Box(box,Ink,12);
                    Label(box,floats[key],16,Gold,strong);
                }
            }
        }
    }
}
