using UnityEngine;
using Origami.Core.Dice;

namespace Origami.Runtime
{
    // One set of paper cutouts for both the chapter and the folding desk.
    internal static class Comic
    {
        internal static readonly Color Ink=new Color32(27,24,39,255), Snow=new Color32(255,251,238,255),
            Sand=new Color32(242,232,206,255), Mint=new Color32(101,227,208,255),
            Sun=new Color32(255,206,66,255), Coral=new Color32(255,99,88,255),
            Grape=new Color32(187,140,251,255), Pink=new Color32(247,88,146,255),
            Lime=new Color32(203,246,92,255), Steel=new Color32(90,86,106,255);
        internal static Color Accent(Kind kind) => kind switch
        {
            Kind.Frog=>Lime, Kind.Turtle=>Mint, Kind.Crane=>Grape, Kind.Lion=>Sun,
            Kind.Helper=>new Color32(255,222,22,255), _=>Coral
        };
        internal enum Mark { Cut, Banner, Badge, Arrow, Burst, Speed, Spark, Tail, Bolt, Slash, Heart, Halftone, Slot, Sheet, Socket, Warning,
            Plane, Wing, Crane, Disk, Loop, Smoke, Blast, Fold, Bib, Head, Crease, Smile }
        const int Pitch=384, Border=4, Rows=7;
        static Texture2D atlas;

        // Coordinates are percentages from the top left. Rasterize the silhouettes once,
        // with transparent gutters so mip levels cannot bleed into a neighbouring icon.
        static Texture2D MakeAtlas()
        {
            const int size=Pitch*4, height=Pitch*Rows, span=Pitch-Border*2;
            var data=new Color32[size*height];
            System.Array.Fill(data,new Color32(255,255,255,0));
            int Start(Mark mark,int y)=>(height-1-((int)mark/4*Pitch+Border+y))*size+(int)mark%4*Pitch+Border;
            void Shape(Mark mark,params int[] xy)
            {
                var crossings=new float[xy.Length/2];
                for(int y=0;y<span;y++)
                {
                    float v=(y+.5f)*100/span;
                    int count=0,row=Start(mark,y);
                    for(int i=0,k=xy.Length-2;i<xy.Length;k=i,i+=2)
                    {
                        if((xy[i+1]>v)==(xy[k+1]>v))continue;
                        float x=xy[i]+(xy[k]-xy[i])*(v-xy[i+1])/(xy[k+1]-xy[i+1]);
                        crossings[count++]=x*span/100;
                    }
                    System.Array.Sort(crossings,0,count);
                    for(int i=0;i<count;i+=2)
                    {
                        float lo=crossings[i],hi=crossings[i+1];
                        for(int x=(int)lo;x<hi && x<span;x++)
                            data[row+x].a=(byte)(255*(Mathf.Min(x+1,hi)-Mathf.Max(x,lo)));
                    }
                }
            }
            Shape(Mark.Cut, 0,5, 96,0, 100,10, 98,83, 94,96, 6,100, 1,91);
            Shape(Mark.Banner, 0,10, 83,4, 97,0, 95,8, 100,7, 96,83, 98,90, 8,100, 0,83, 4,75);
            Shape(Mark.Badge, 2,15, 69,0, 99,23, 91,83, 29,100, 0,71);
            Shape(Mark.Arrow, 0,25, 54,29, 46,0, 100,45, 87,59, 88,65, 48,100, 57,70, 6,77, 9,64, 4,67);
            Shape(Mark.Burst, 0,30, 28,34, 18,1, 39,23, 45,10, 51,29, 73,1, 67,33, 99,15,
                80,44, 99,50, 75,57, 93,85, 65,71, 66,98, 50,78, 40,91, 36,71, 3,100, 21,62, 1,58, 15,47);
            Shape(Mark.Speed, 0,30, 63,6, 40,23, 100,0, 62,43, 98,30, 72,59, 96,68,
                35,82, 52,72, 0,100, 12,70, 0,74, 30,46);
            Shape(Mark.Spark, 0,60, 38,43, 60,0, 58,41, 100,36, 61,55, 39,100, 41,58);
            Shape(Mark.Tail, 0,0, 100,4, 6,100, 25,34);
            Shape(Mark.Bolt, 0,2, 61,30, 39,51, 100,100, 8,59, 30,37);
            Shape(Mark.Slash, 19,0, 100,0, 81,100, 0,100);
            Shape(Mark.Heart, 3,19, 28,3, 51,19, 75,0, 100,19, 96,50, 50,99, 0,50);
            Shape(Mark.Sheet, 0,1, 96,0, 100,3, 99,95, 96,99, 5,100, 0,96);
            // A whole perforated border costs one draw even on a full page of inventory.
            void Perforate(Mark mark,int count,int thickness)
            {
                for(int x=0;x<span;x++)
                {
                    float t=(x+.5f)*count/span;
                    if(Mathf.Abs(t-Mathf.Floor(t)-.5f)>.325f)continue;
                    for(int i=0;i<thickness;i++)
                    {
                        data[Start(mark,i)+x].a=255;
                        data[Start(mark,span-1-i)+x].a=255;
                        data[Start(mark,x)+i].a=255;
                        data[Start(mark,x)+span-1-i].a=255;
                    }
                }
            }
            Perforate(Mark.Slot,12,4);
            Perforate(Mark.Socket,7,11);
            Shape(Mark.Warning, 0,12, 100,0, 59,67, 25,70);
            Shape(Mark.Plane, 0,38, 100,0, 76,100, 50,73, 33,90, 29,53);
            Shape(Mark.Wing, 29,53, 92,9, 41,62, 33,90);
            Shape(Mark.Crane, 0,5, 48,48, 71,8, 64,49, 85,25, 100,43, 87,39, 68,80, 46,97, 34,75, 12,88, 27,61);
            Shape(Mark.Head, 0,28, 19,0, 81,0, 100,28, 100,100, 0,100);
            Shape(Mark.Bib, 0,0, 100,0, 98,50, 86,100, 65,100, 50,57, 35,100, 14,100, 2,50);
            Shape(Mark.Crease, 0,0, 100,100, 0,100);
            Shape(Mark.Smile, 0,20, 12,0, 32,40, 50,48, 68,40, 88,0, 100,20, 83,70, 65,95, 50,100, 35,95, 17,70);
            Shape(Mark.Fold, 4,10, 64,57, 47,94, 29,60);
            Shape(Mark.Smoke, 4,52, 0,42, 3,29, 11,22, 21,22, 25,12, 35,5, 45,4, 53,9,
                64,0, 78,4, 86,16, 85,24, 96,33, 99,45, 93,57, 98,68, 96,78, 89,86,
                78,87, 71,96, 59,100, 48,94, 44,87, 35,93, 24,94, 17,86, 15,79, 6,76, 1,62);
            Shape(Mark.Blast, 0,41, 12,38, 5,22, 17,28, 15,7, 28,21, 29,2, 38,17, 47,0, 51,17,
                61,4, 63,21, 74,2, 75,24, 91,12, 87,32, 99,30, 93,49, 100,59, 87,64, 94,82,
                82,76, 83,94, 71,81, 65,99, 56,84, 51,100, 43,84, 33,95, 31,81, 19,100,
                19,79, 4,87, 11,68, 0,66, 9,55);
            for(int y=0;y<span;y++)
            {
                int fade=Start(Mark.Halftone,y);
                for(int x=0;x<span;x++)
                {
                    float dx=(x+.5f)*2/span-1,dy=(y+.5f)*2/span-1;
                    float dist=dx*dx+dy*dy;
                    if(dist<=1)data[Start(Mark.Disk,y)+x].a=255;
                    if(dist<=1&&dist>=.50f)data[Start(Mark.Loop,y)+x].a=255;
                    float u=(x+y)/(float)span*10,v=(y-x)/(float)span*10;
                    float a=u-Mathf.Round(u),b=v-Mathf.Round(v);
                    float radius=Mathf.Sqrt(a*a+b*b);
                    data[fade+x].a=(byte)(255*Mathf.Clamp01((.52f*(1-(x+y)/(span*1.25f))-radius)*24));
                }
            }
            var image=new Texture2D(size,height,TextureFormat.RGBA32,true){name="Origami / silhouettes",wrapMode=TextureWrapMode.Clamp};
            image.SetPixels32(data);
            image.Apply(true,true);
            return image;
        }

        internal static void Clear()
        {
            if(atlas) Object.Destroy(atlas);
            atlas=null;
        }
        internal static Color Alpha(Color c,float a){c.a*=a;return c;}
        internal static Rect Pad(Rect r,float margin)=>new Rect(r.x-margin,r.y-margin,r.width+2*margin,r.height+2*margin);
        internal static Rect Move(Rect r,float x,float y)=>new Rect(r.x+x,r.y+y,r.width,r.height);
        internal static void Paint(Rect r,Mark mark,Color color)
        {
            if(r.width<=0 || r.height<=0 || color.a<=0)return;
            if(!atlas)atlas=MakeAtlas();
            const float xEdge=Border/(4f*Pitch), yEdge=Border/(Rows*(float)Pitch);
            var uv=new Rect(((int)mark%4)*.25f+xEdge,1f-((int)mark/4+1f)/Rows+yEdge,.25f-2*xEdge,1f/Rows-2*yEdge);
            var prior=GUI.color;
            GUI.color=prior*color;
            GUI.DrawTextureWithTexCoords(r,atlas,uv);
            GUI.color=prior;
        }
        internal static void Italic(float baseline)
        {
            var skew=Matrix4x4.identity;
            skew.m01=-.115f;
            skew.m03=baseline*.115f;
            GUI.matrix=GUI.matrix*skew;
        }
        internal static void Turn(Vector2 center,float degrees,float zoom=1)
        {
            GUI.matrix=GUI.matrix*Matrix4x4.TRS(center,Quaternion.Euler(0,0,degrees),
                new Vector3(zoom,zoom,1))*Matrix4x4.Translate(-center);
        }
        internal static void Plate(Rect r,Color fill,float weight=3,Mark shape=Mark.Cut)
        {
            Paint(Move(Pad(r,weight),weight*.72f,weight),shape,Ink);
            Paint(Pad(r,weight*.72f),shape,Ink);
            Paint(r,shape,fill);
        }
        internal static void Panel(Rect r,Color fill,float weight=3)
        {
            Plate(r,fill,weight,Mark.Sheet);
            float corner=Mathf.Min(156,Mathf.Min(r.height*.85f,r.width*.45f));
            Paint(new Rect(r.x+3,r.y+3,corner,corner),Mark.Halftone,Alpha(Ink,.10f));
        }

        internal static void Arrow(Rect r,float angle,Color fill)
        {
            var old=GUI.matrix;
            Turn(r.center,angle);
            float line=Mathf.Clamp(r.height*.105f,1.35f,4.6f);
            Paint(Pad(r,line*1.75f),Mark.Arrow,Snow);
            Plate(r,fill,line,Mark.Arrow);
            Paint(new Rect(r.x+r.width*.09f,r.y+r.height*.32f,r.width*.52f,r.height*.36f),Mark.Halftone,Alpha(Ink,.72f));
            if(r.width>=32)
            {
                var slash=new Rect(r.x+r.width*.24f,r.y+r.height*.35f,r.width*.073f,r.height*.31f);
                Paint(slash,Mark.Slash,Snow);
                Paint(Move(slash,r.width*.115f,0),Mark.Slash,Snow);
            }
            GUI.matrix=old;
        }
        internal static void Helper(Rect r)
        {
            var old=GUI.matrix;
            float size=Mathf.Min(r.width,r.height);
            bool stamp=size<=30;
            GUI.matrix*=Matrix4x4.TRS(r.center,Quaternion.Euler(0,0,-5),Vector3.one*(size/(stamp?66:100)));
            if(stamp)GUI.matrix*=Matrix4x4.Translate(new Vector3(0,24,0));
            Color yellow=Accent(Kind.Helper), blue=new Color32(9,124,246,255);
            if(!stamp)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    Plate(new Rect(s*36-11,7,22,13),yellow,1.7f,Mark.Sheet);
                    Paint(new Rect(s*44-3,7,6,13),Mark.Sheet,blue);
                }
                Plate(new Rect(-28,-7,56,51),blue,2,Mark.Bib);
                Paint(new Rect(0,-6,27,25),Mark.Crease,Alpha(Ink,.12f));
                Paint(new Rect(-27,18,54,1.4f),Mark.Sheet,Alpha(Ink,.32f));
            }
            var head=new Rect(-28,-44,56,38);
            Paint(Pad(head,1.8f),Mark.Head,Ink);
            Paint(head,Mark.Head,yellow);
            Paint(new Rect(-29,-29,58,6),Mark.Sheet,Ink);
            for(int s=-1;s<=1;s+=2)
            {
                var rim=new Rect(s*8.6f-10,-36,20,20);
                Paint(rim,Mark.Disk,Ink);
                Paint(Pad(rim,-2.8f),Mark.Disk,Snow);
                Paint(Pad(rim,-6.8f),Mark.Disk,Ink);
                if(size>60)Paint(new Rect(rim.center.x-2,-28,2,2),Mark.Disk,Snow);
            }
            Paint(new Rect(-7,-14,14,5.5f),Mark.Smile,Ink);
            GUI.matrix=old;
        }

        internal static void Journal(Rect r)
        {
            var old=GUI.matrix;
            Turn(r.center,-9);
            Plate(r,Grape,2,Mark.Badge);
            Paint(Pad(r,-r.width*.11f),Mark.Burst,Ink);
            Paint(Pad(r,-r.width*.22f),Mark.Spark,Snow);
            GUI.matrix=old;
        }

        static void Disk(float r,Color color,float y=0)=>Paint(new Rect(-r,y-r,r*2,r*2),Mark.Disk,color);

        internal static void Coin(Vector2 point,float radius)
        {
            var old=GUI.matrix;
            GUI.matrix*=Matrix4x4.TRS(point,Quaternion.identity,Vector3.one*(radius/50));
            Color bronze=new Color32(131,61,24,255),amber=new Color32(244,145,27,255);
            Disk(49,Ink,1);
            Disk(44,bronze,2);
            Disk(44,Sun,-2);
            Disk(35,bronze,-2);
            Disk(31,amber,-2);
            Disk(27,Sun);
            Turn(Vector2.zero,45);
            Paint(new Rect(-14,-14,28,28),Mark.Sheet,bronze);
            Paint(new Rect(-5,-5,10,10),Mark.Sheet,Snow);
            Paint(new Rect(-52,-16,27,33),Mark.Spark,Snow);
            GUI.matrix=old;
        }

        internal static void StickerBadge(Vector2 point,Sticker type,float radius=21)
        {
            Color dye=type==Sticker.Carbon?new Color32(30,75,93,255):
                type==Sticker.Thread?new Color32(172,36,64,255):new Color32(204,104,19,255);
            var old=GUI.matrix;
            Turn(point,0,radius/21f);
            GUI.matrix*=Matrix4x4.Translate(point);
            Disk(21,Ink);
            Disk(19,Snow);
            Disk(16,dye);
            if(type==Sticker.Carbon)
            {
                Turn(Vector2.zero,45);
                Paint(new Rect(-5,-11,10,10),Mark.Sheet,Snow);
                Paint(new Rect(-5,1,10,10),Mark.Sheet,Snow);
            }
            else if(type==Sticker.Thread)
            {
                Paint(new Rect(-13,-6,14,12),Mark.Loop,Snow);
                Paint(new Rect(-1,-6,14,12),Mark.Loop,Snow);
            }
            else
            {
                Disk(12,Snow);
                Disk(10,dye);
                Paint(new Rect(-1.5f,-8,3,16),Mark.Sheet,Snow);
                Paint(new Rect(-8,-1.5f,16,3),Mark.Sheet,Snow);
                Disk(4,Snow);
            }
            GUI.matrix=old;
        }

        internal static void Cutout(Rect r,Texture2D image)
        {
            var color=GUI.color;
            float edge=Mathf.Clamp(r.width*.025f,1.65f,5.5f);
            GUI.color=color*Color.black;
            GUI.DrawTexture(Move(Pad(r,edge),edge,edge),image,ScaleMode.ScaleToFit);
            GUI.color=color;
            GUI.DrawTexture(r,image,ScaleMode.ScaleToFit);
        }
        internal static void Gauge(Rect r,float progress,Color color,float loss=0)
        {
            Paint(Pad(r,1.5f),Mark.Cut,Ink);
            Paint(r,Mark.Cut,Steel);
            var fill=Pad(r,-2);
            if(loss>0)
            {
                Rect tail=fill;
                tail.width*=Mathf.Clamp01(progress+loss);
                Paint(tail,Mark.Cut,Sun);
            }
            fill.width*=Mathf.Clamp01(progress);
            Paint(fill,Mark.Cut,color);
            if(fill.width>10)
            {
                var glint=fill;
                glint.height*=.24f;
                Paint(glint,Mark.Cut,Alpha(Snow,.36f));
            }
        }
        internal static float Pop(float age)
        {
            float t=Mathf.Clamp01(age/.23f)-1;
            return 1+.47f*t*t*(3.25f*t+2.25f);
        }

        // Animation is visual only. All pointer, keyboard and drag tests use the original rect.
        internal sealed class Hover
        {
            Rect current;
            int frame;
            float since;
            internal float Age(Rect rect,bool hot)
            {
                if(!hot)return 1;
                if(current!=rect||Time.frameCount-frame>1){current=rect;since=Time.unscaledTime;}
                frame=Time.frameCount;
                return Time.unscaledTime-since;
            }

            internal Rect Button(Rect r,bool active,bool primary,bool over,bool down,bool still=false,bool ornament=true)
            {
                float age=Age(r,over&&!still);
                float punch=over&&!still?Pop(age+.058f)-1:0;
                var box=Pad(Move(r,0,down?2:over?-2:0),down?-1:over?1+punch*9:0);
                Color fill=!active?new Color32(202,198,200,255):down?Coral:over?Sun:primary?Mint:Snow;
                float line=r.height>=48?3.2f:2.4f;
                if(over)
                {
                    float split=still?0:Mathf.Max(0,1-age/.17f)*10;
                    Paint(Move(Pad(box,line),-5-split,3),Mark.Banner,Mint);
                    Paint(Move(Pad(box,line),5+split,-2),Mark.Banner,Pink);
                }
                Plate(box,fill,line,over?Mark.Banner:Mark.Cut);
                float side=Mathf.Min(box.height*.85f,box.width*.36f);
                Paint(new Rect(box.x+4,box.y+box.height*.09f,side,side),Mark.Halftone,Alpha(Ink,active?.21f:.10f));
                if(ornament&&active&&(primary||over)&&box.width>Mathf.Max(140,box.height*3.1f))
                {
                    float h=box.height*.29f;
                    var slash=new Rect(box.xMax-h*.83f,box.center.y-h*.5f,h*.215f,h);
                    var matrix=GUI.matrix;
                    Turn(slash.center,12);
                    Paint(slash,Mark.Slash,Ink);
                    Paint(Move(slash,-h*.38f,0),Mark.Slash,Ink);
                    GUI.matrix=matrix;
                }
                return box;
            }
        }
    }
}
