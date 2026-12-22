using System;
using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        static readonly Color Ink=Comic.Ink, Cream=Comic.Snow, Paper=Comic.Sand, Gold=Comic.Sun,
            Moss=new Color32(32,84,88,255), Red=new Color32(177,38,64,255),
            Slate=Comic.Steel, Plum=new Color32(90,49,135,255),
            Shadow=new Color32(27,24,39,74), Pale=new Color32(219,217,222,255);
        static readonly Color[] Dye={new Color32(33,88,74,255),new Color32(27,79,100,255),Plum,
            new Color32(142,71,26,255),Red,new Color32(102,45,91,255),new Color32(122,63,38,255),
            new Color32(85,51,87,255),Ink,new Color32(75,55,115,255),new Color32(15,76,164,255)};
        readonly Comic.Hover hoverFX=new Comic.Hover();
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
            Comic.Panel(r,color,Mathf.Clamp(radius*.29f,2,4));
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
            style.font=face==display?strong:face?face:regular;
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
            var matrix=GUI.matrix;
            if(face==display && size>=22) Comic.Italic(r.center.y);
            GUI.Label(r,content,style);
            GUI.matrix=matrix;
        }

        string lastHeading,headingText;
        int headingFrame;
        float headingSince;
        void Headline(Rect r,string title,int size,Color accent)
        {
            if(lastHeading!=title||Time.frameCount-headingFrame>1)
            {
                lastHeading=title;
                headingText=title.ToUpperInvariant();
                headingSince=ViewTime;
            }
            headingFrame=Time.frameCount;
            float age=ViewTime-headingSince;
            float split=1-Mathf.SmoothStep(0,1,age/.2f);
            var matrix=GUI.matrix;
            Comic.Turn(r.center,-1+split*2,.68f+.32f*Comic.Pop(age+.038f));
            if(split>0)Comic.Paint(Offset(r,-split*22,0),Comic.Mark.Banner,Comic.Mint);
            Comic.Paint(Offset(r,7+split*23,5),Comic.Mark.Banner,Comic.Pink);
            Comic.Plate(r,Ink,3,Comic.Mark.Banner);
            float h=r.height;
            Comic.Paint(new Rect(r.x+r.width*.06f,r.y+4,h,h*.85f),Comic.Mark.Halftone,Fade(accent,.48f));
            var glint=new Rect(r.xMax-h*.65f,r.y-h*.1f,h*.59f,h*.7f);
            Comic.Paint(Offset(glint,3,2),Comic.Mark.Spark,Ink);
            Comic.Paint(glint,Comic.Mark.Spark,accent);
            var text=r;
            text.xMin+=r.width*.09f;
            text.xMax-=r.width*.09f;
            Label(text,headingText,size,accent,display);
            GUI.matrix=matrix;
        }

        void Button(Rect r,string text,Cmd cmd,int id=0,bool active=true,int size=20)
        {
            if (active) Add(r,cmd,id);
            bool hover=active && Hovered(r);
            bool down=hover && pressed.cmd==cmd && pressed.id==id;
            bool primary=active && (cmd==Cmd.Throw || cmd==Cmd.Land || cmd==Cmd.ApplyDisplay || cmd==Cmd.Improve || cmd==Cmd.Back || cmd==Cmd.Enter || cmd==Cmd.End ||
                cmd==Cmd.Turtle || cmd==Cmd.ReturnBoard || cmd==Cmd.More || (cmd==Cmd.Desk && inviting) || cmd==Cmd.Load || (cmd==Cmd.New && run==null) || (cmd==Cmd.Close && !confirm && !settings) ||
                cmd==Cmd.Yes || cmd==Cmd.Level || cmd==Cmd.Retry || cmd==Cmd.Fold);
            bool inParty=active && cmd==Cmd.Toggle && run.party[id].active;
            var box=hoverFX.Button(r,active,primary||inParty,hover,down);
            if(text=="‹"||text=="›")
            {
                Comic.Arrow(Grow(box,-box.height*.22f),text=="‹"?180:0,active?Gold:Pale);
                return;
            }
            float inset=box.width>120?Mathf.Max(9,box.height*.41f):5;
            box.x+=inset; box.width-=inset*2;
            var matrix=GUI.matrix;
            if(primary||hover)Comic.Italic(box.center.y);
            Label(box,text,size,active?Ink:Slate,strong);
            GUI.matrix=matrix;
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
            if(kind==Kind.Helper){Comic.Helper(area);return;}
            var r=Cuts[(int)kind];
            float k=Mathf.Min(area.width/r.width,area.height/r.height);
            GUI.DrawTextureWithTexCoords(new Rect(area.center.x-r.width*k/2,area.center.y-r.height*k/2,
                r.width*k,r.height*k),cast,UV(r));
        }

        void Avatar(Rect r,Kind kind,bool active)
        {
            var old=GUI.matrix;
            Comic.Turn(r.center,active?-4:1,active?1.055f:1);
            Comic.Plate(r,active?Comic.Accent(kind):Paper,2.8f,Comic.Mark.Badge);
            Comic.Paint(Grow(r,-6),Comic.Mark.Halftone,Fade(Ink,.27f));
            var art=Artwork(kind);
            var image=Grow(r,active?5:1);
            if(art)Comic.Cutout(image,art);
            else Portrait(kind,image);
            GUI.matrix=old;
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
                case Kind.Helper: Comic.Helper(r);break;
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
            if(selected)Comic.Paint(Grow(r,8),Comic.Mark.Badge,Gold);
            Box(Offset(Grow(r,2),1,raised?3:1),Ink,r.width*.21f);
            Box(r,selected?Comic.Sun:Cream,r.width*.18f);
            if(raised)Comic.Paint(new Rect(r.x+5,r.y+4,r.width*.6f,r.width*.6f),Comic.Mark.Halftone,Fade(Ink,.17f));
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
            Comic.Paint(r,Comic.Mark.Sheet,Fade(Cream,.15f));
            Comic.Paint(Grow(r,-4),Comic.Mark.Slot,line);
        }

        void Health(Figure f,Rect r,float loss=0)
        {
            Comic.Gauge(r,(float)f.hp/f.max,f.hp*3<=f.max?Comic.Coral:Comic.Mint,loss/f.max);
            Outline(r,f.Alive?f.hp+" / "+f.max:"Смята",16,Cream);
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
                if(!foe&&selected&&ViewTime-focusAt<.4f)
                {
                    float t=Mathf.Clamp01((ViewTime-focusAt)/.4f);
                    for(int side=-1;side<=1;side+=2)
                    {
                        float size=33*Mathf.Sin(t*Mathf.PI);
                        var star=new Rect(r.center.x+side*(42+38*t)-size/2,r.center.y-49*t,size,size*1.3f);
                        Comic.Paint(Offset(star,2,3),Comic.Mark.Spark,Ink);
                        Comic.Paint(star,Comic.Mark.Spark,side>0?Comic.Accent(f.kind):Cream);
                    }
                }
                bool active=!Field.enemy && !Field.Done && actual.Alive;
                var hit=new Rect(r.x+5,r.y,r.width-10,panel.yMax-r.y);
                if (active && inspecting<0) Add(new Rect(hit.x,hit.y,hit.width,foe?hit.height-50:hit.height),foe?Cmd.Foe:Cmd.Ally,i);
                bool hot=active && Hovered(hit);
                bool lit=target||highlight||selected||hot;
                var accent=Comic.Accent(f.kind);
                if(lit)
                {
                    var baseRect=Grow(panel,6);
                    Comic.Paint(Offset(baseRect,3,3),Comic.Mark.Banner,foe?Comic.Coral:accent);
                    if(selected||hot) Comic.Paint(Offset(baseRect,-5,-3),Comic.Mark.Banner,Gold);
                }
                Comic.Plate(panel,lit?accent:Cream,2.4f);
                if(!foe)
                {
                    float age=selected?ViewTime-focusAt:hoverFX.Age(hit,hot);
                    var matrix=GUI.matrix;
                    var token=new Rect(panel.x-6,panel.y-3,57,54);
                    Comic.Turn(token.center,0,(lit?1.07f:1)*Comic.Pop(age+.05f));
                    Avatar(token,f.kind,lit);
                    GUI.matrix=matrix;
                    panel.xMin+=50;
                }
                if (foe)
                {
                    if (active && inspecting<0) Add(new Rect(panel.x,panel.y,121,50),Cmd.Foe,i);
                    var look=new Rect(panel.xMax-44,panel.y+3,44,44);
                    if (!Field.enemy && !Field.Done)
                    {
                        Add(look,Cmd.InspectFoe,i);
                        Comic.Plate(Grow(look,-3),inspecting==i?Gold:Hovered(look)?Comic.Mint:Paper,2,Comic.Mark.Badge);
                        var p=look.center-new Vector2(3,3);
                        Marker(p,11,Ink);
                        Marker(p,7,Cream);
                        Line(p+new Vector2(6,6),p+new Vector2(15,15),4,Ink);
                        if(Hovered(look)) hoverInfo="Осмотреть снаряжение · "+f.Name;
                    }
                    if(!Field.enemy&&!Field.Done)panel.width-=44;
                }
                Label(new Rect(panel.x,panel.y,panel.width,24),f.Name,17,Ink,strong);
                float loss=-results[key].hp*Mathf.SmoothStep(0,1,(resultLife[key]-.2f)/.46f);
                Health(f,new Rect(panel.x+4,panel.y+23,panel.width-8,23),loss);
                if(target || highlight || selected && !foe)
                {
                    float w=target?42:36;
                    if(foe)w=Mathf.Min(w,Mathf.Max(25,r.y-193));
                    float top=Mathf.Max(187,r.y-w-6+3*Mathf.Sin(ViewTime*6));
                    Comic.Arrow(new Rect(r.center.x-w*.5f,top,w,w*.79f),92,foe?Comic.Coral:Comic.Mint);
                }
                if(f.Alive) Flags(f,new Rect(r.x,panel.yMax+4,r.width,28));
                Outcome(r,key);
            }
        }
    }
}
