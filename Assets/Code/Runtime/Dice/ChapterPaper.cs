using System;
using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        static readonly Color Ink = new Color32(26,58,54,255), Cream = new Color32(255,249,230,255),
            Moss = new Color32(30,95,77,255), Red = new Color32(179,53,47,255),
            Gold = new Color32(249,189,68,255), Slate = new Color32(88,100,96,255),
            Plum = new Color32(104,57,94,255), Paper = new Color32(250,232,193,255),
            Shadow = new Color(0.14f,.065f,.02f,.26f), Pale=new Color32(222,228,205,255);
        static readonly Color[] Dye = { new Color32(38,109,73,255),new Color32(43,81,136,255),
            new Color32(178,61,53,255),Plum,Red,Plum,new Color32(146,73,26,255),Plum,Ink,
            new Color32(91,70,108,255) };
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
            Box(Offset(r,2,7),Shadow,radius);
            Box(Offset(r,0,3),Color.Lerp(color,Ink,.24f),radius);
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

        void Button(Rect r,string text,Cmd cmd,int id=0,bool active=true,Color? tint=null,int size=20,Piece p=null)
        {
            bool hover=active && r.Contains(pointer);
            var color=active?tint??Moss:Slate;
            if (hover) color=Color.Lerp(color,Color.white,.10f);
            if (active) Add(r,cmd,id,p);
            var box=Offset(r,0,hover?(pressed.cmd==cmd?2:-2):0);
            Panel(box,color,Math.Min(15,r.height/2));
            Label(box,text,size,active && tint==Gold?Ink:Cream,strong);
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
        static void Socket(Rect r,Color c)
        {
            Box(r,c,10);
            Box(Grow(r,-3),Ink,8);
            for (int i=0;i<3;i++)
            {
                float start=r.width*(.16f+i*.25f);
                Box(new Rect(r.x+start,r.y+6,r.width*.16f,2),Cream);
                Box(new Rect(r.x+start,r.yMax-8,r.width*.16f,2),Cream);
                Box(new Rect(r.x+6,r.y+start,2,r.width*.16f),Cream);
                Box(new Rect(r.xMax-8,r.y+start,2,r.width*.16f),Cream);
            }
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

        Rect CardRect(int slot,int size) => Field.enemy ? new Rect(527,271,386,262) :
            Equipped(new Rect(339,235,762,315),slot,size,15);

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
                    hoverInfo = p.Card.Name+"  ·  "+p.Card.Rule+"  /  "+p.Card.Text;
                if (!ready && p.Card.Cost!=0) Line(new Vector2(r.x+3,r.yMax-3),new Vector2(r.xMax-3,r.y+3),2,Paper);
            }
        }

        static string Flags(Figure f) =>
            (f.shield>0?"Щит "+f.shield+"  ":"")+(f.crease>0?"Сгиб  ":"")+
            (f.blot>0?"Клякса "+f.blot+"  ":"")+(f.power>0?"Сила "+f.power+"  ":"")+
            (f.weak>0?"Слабость":"");
        void Health(Figure f,Rect r)
        {
            Box(r,Ink,9);
            float w=(r.width-6)*f.hp/f.max;
            if (w>0) Box(new Rect(r.x+3,r.y+3,w,r.height-6),f.hp*3<=f.max?Red:Moss,7);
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
                bool target=foe && !Field.enemy && i==Field.DefaultTarget;
                bool highlight=(hintMask & (1<<key))!=0;
                if (foe && f.Alive && !Field.enemy && r.Contains(pointer) && pending<0 && !Dragging)
                {
                    hoverInfo="";
                    foreach (var p in f.kit)
                        if (p.slot>=0) hoverInfo+=p.Card.Name+" ("+p.Card.Rule+")  "+p.Card.Text+"\n";
                    hoverInfo=hoverInfo.TrimEnd();
                }
                var panel=new Rect(r.x+4,r.y+(foe?94:84),r.width-8,foe?60:113);
                bool selected=foe?Field.enemy && aiMove?.Actor==i:!Field.enemy && focus==i;
                if (!Field.enemy && !Field.Done && f.Alive)
                    Add(r,foe?Cmd.Foe:Cmd.Ally,i);
                if (target || highlight || selected || (r.Contains(pointer) && f.Alive))
                    Box(Grow(panel,5),target?Red:highlight?Gold:Ink,17);
                Panel(panel,Cream,12);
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
                string flags=Flags(f);
                if (flags!="" && f.Alive)
                {
                    var flag=new Rect(r.x,foe?panel.yMax+5:r.y-35,r.width,30);
                    Box(flag,Ink,10);
                    Label(flag,flags,flags.Length>20?13:15,Cream,strong);
                }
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
