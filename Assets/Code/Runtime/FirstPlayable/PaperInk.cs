using System;
using Origami.Core.Dice;
using System.Collections.Generic;
using UnityEngine;

namespace Origami.Runtime.FirstPlayable
{
    public sealed class PaperInk : IDisposable
    {
        public enum Tool { Fold, Pencil, Marker, Eraser }
        public const int Size=384;
        const int Count=Size*Size;
        readonly Texture2D[] maps=new Texture2D[2];
        readonly Color32[][] baseColors={new Color32[Count],new Color32[Count]};
        readonly Color32[][] pixels={new Color32[Count],new Color32[Count]};
        readonly byte[][] pencil={new byte[Count],new byte[Count]}, marker={new byte[Count],new byte[Count]};
        readonly bool[] dirty=new bool[2];
        readonly Color32[][] pencilHue={new Color32[Count],new Color32[Count]};
        public PaperStock Stock {get;private set;}
        public bool Lined=>Stock==PaperStock.Lined;
        public void SetLined(bool value)=>SetStock(value?PaperStock.Lined:PaperStock.Plain);
        public void SetStock(PaperStock stock)
        {
            if(stock==Stock)return;
            Stock=stock;
            dirty[0]=dirty[1]=true;
        }

        // Original sheet coordinates and side survive every fold and camera turn.
        internal static readonly Sticker[] Types={Sticker.Carbon,Sticker.Thread,Sticker.Seal};
        readonly Vector3[] badges=new Vector3[3];
        public Sticker Stickers {get;private set;}
        internal Vector3 Position(Sticker type)=>badges[Array.IndexOf(Types,type)];
        internal void Place(Sticker type,Vector3 position)
        {
            int i=Array.IndexOf(Types,type);
            bool remove=position==Vector3.zero;
            Sticker next=remove?Stickers&~type:Stickers|type;
            if(i<0||!PaperRules.Valid(Stock,next)||!remove&&
                (!(position.x>=0&&position.x<=1&&position.y>=0&&position.y<=1)||Mathf.Abs(position.z)!=1))
                throw new System.IO.InvalidDataException("Проверь место для наклейки.");
            badges[i]=position;
            Stickers=next;
            dirty[0]=dirty[1]=true;
        }

        readonly Color32[][] markerHue={new Color32[Count],new Color32[Count]};
        Color32[][] eyeDecals,mouthDecals;
        public bool EyesEnabled { get; private set; }
        public bool MouthEnabled { get; private set; }
        readonly bool minion;
        public int LensCount=>!minion?0:EyesEnabled?1:MouthEnabled?2:0;
        public bool HasInk { get; private set; }

        // Capture each affected texel once per gesture, including both layers under the eraser.
        readonly Dictionary<int,(Color32 pencil,Color32 marker)> original=new();
        bool recording,hadInk;

        internal void BeginStroke()
        {
            original.Clear();
            recording=true;
            hadInk=HasInk;
        }

        (Color32 pencil,Color32 marker) Layers(int side,int i)
        {
            var a=pencilHue[side][i];a.a=pencil[side][i];
            var b=markerHue[side][i];b.a=marker[side][i];
            return (a,b);
        }

        void RestoreLayers(int side,int i,Color32 a,Color32 b)
        {
            // Coverage is stored separately. Applying it to the hue too makes the paper translucent.
            pencil[side][i]=a.a;marker[side][i]=b.a;
            a.a=b.a=255;
            pencilHue[side][i]=a;markerHue[side][i]=b;
        }

        internal Action EndStroke()
        {
            if(!recording)return null;
            recording=false;
            var changes=new List<(int key,Color32 pencil,Color32 marker)>();
            foreach(var pair in original)
            {
                var current=Layers(pair.Key/Count,pair.Key%Count);
                var old=pair.Value;
                if(!current.pencil.Equals(old.pencil)||!current.marker.Equals(old.marker))
                    changes.Add((pair.Key,old.pencil,old.marker));
            }
            original.Clear();
            if(changes.Count==0)return null;
            bool before=hadInk;
            return () =>
            {
                foreach(var item in changes)
                {
                    int side=item.key/Count,i=item.key%Count;
                    RestoreLayers(side,i,item.pencil,item.marker);
                    dirty[side]=true;
                }
                HasInk=before;
            };
        }

        public PaperInk():this(Kind.Frog){}

        internal PaperInk(Kind kind)
        {
            for(int side=0;side<2;side++)
            {
                maps[side]=new Texture2D(Size,Size,TextureFormat.RGBA32,false,false) {
                    name=side==0 ? "Mint paper / front" : "Lime paper / reverse",
                    wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear };
                for(int y=0;y<Size;y++) for(int x=0;x<Size;x++)
                {
                    float v=(Noise(x,y)-.5f)*8f+(Mathf.PerlinNoise(x*.064f,y*.19f)-.5f)*10f;
                    var c=kind switch {
                        Kind.Helper=>MinionPrint.Paper[side][y*Size+x],
                        Kind.Crane=>side==0?new Color32(199,55,65,255):new Color32(245,127,98,255),
                        Kind.Lion=>side==0?new Color32(247,173,60,255):new Color32(255,244,215,255),
                        _=>side==0 ? new Color32(164,217,88,255) : new Color32(158,220,53,255)
                    };
                    baseColors[side][y*Size+x]=new Color32(C(c.r+v),C(c.g+v),C(c.b+v),255);
                }
                dirty[side]=true;
            }
            // Minions use the two existing face slots for mutually exclusive glasses.
            minion=kind==Kind.Helper;
            if(minion){eyeDecals=MinionPrint.Single;mouthDecals=MinionPrint.Pair;}
            if(kind==Kind.Turtle)PrintTurtle();
            else Apply();
        }

        internal void PrintTurtle()
        {
            TurtlePrint.Paint(baseColors[0],baseColors[1]);
            dirty[0]=dirty[1]=true;
            Apply();
        }

        static byte C(float x) => (byte)Mathf.Clamp(Mathf.RoundToInt(x),0,255);
        static float Noise(int x,int y)
        {
            unchecked { uint q=(uint)(x*374761393+y*668265263); q=(q^(q>>13))*1274126177u; return (q&65535u)/65535f; }
        }

        public Texture2D Texture(bool front) => maps[front ? 0 : 1];

        public bool Stroke(bool front,Vector2 before,Vector2 after,Tool tool,Color32? markerColor=null,int thickness=1)
        {
            if(tool==Tool.Fold) return false;
            bool changed=false;
            int side=front ? 0 : 1;
            float radius=tool==Tool.Pencil ? 2.45f : tool==Tool.Marker ? 6.7f : 12f;
            radius*=thickness==0?.53f:thickness==2?1.72f:1f;
            var a=before*(Size-1); var b=after*(Size-1);
            int steps=Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(a,b)/Mathf.Max(1f,radius*.55f)),1,160);
            var color=markerColor??(tool==Tool.Pencil?new Color32(37,44,55,255):new Color32(187,46,87,255));
            for(int j=0;j<=steps;j++) changed|=Dab(side,Vector2.Lerp(a,b,j/(float)steps),radius,tool,color);
            if(tool!=Tool.Eraser) HasInk=true;
            dirty[side]|=changed;
            return changed;
        }

        bool Dab(int side,Vector2 p,float r,Tool tool,Color32 tint)
        {
            bool changed=false;
            int x0=Mathf.Max(0,Mathf.FloorToInt(p.x-r)), x1=Mathf.Min(Size-1,Mathf.CeilToInt(p.x+r));
            int y0=Mathf.Max(0,Mathf.FloorToInt(p.y-r)), y1=Mathf.Min(Size-1,Mathf.CeilToInt(p.y+r));
            for(int y=y0;y<=y1;y++) for(int x=x0;x<=x1;x++)
            {
                float d=Vector2.Distance(p,new Vector2(x,y))/r;
                if(d>1f) continue;
                int i=y*Size+x;
                if(recording)original.TryAdd(side*Count+i,Layers(side,i));
                if(tool==Tool.Eraser){ changed|=pencil[side][i]!=0||marker[side][i]!=0; pencil[side][i]=0; marker[side][i]=0; }
                else if(tool==Tool.Pencil)
                {
                    byte value=C((1f-d)*(.24f+.76f*Noise(x,y))*235f);
                    if(value==0)continue;
                    changed=true;
                    pencilHue[side][i]=tint;
                    pencil[side][i]=(byte)Mathf.Max(pencil[side][i],value);
                }
                else
                {
                    byte value=C(Mathf.Clamp01((1.05f-d)*7f)*255f);
                    if(value==0)continue;
                    changed=true;
                    float a=value/255f;
                    float remain=marker[side][i]/255f*(1-a);
                    var previous=markerHue[side][i];
                    float mix=a/(a+remain);
                    markerHue[side][i]=new Color32(C(Mathf.Lerp(previous.r,tint.r,mix)),C(Mathf.Lerp(previous.g,tint.g,mix)),
                        C(Mathf.Lerp(previous.b,tint.b,mix)),255);
                    marker[side][i]=C((a+remain)*255f);
                }
            }
            return changed;
        }

        public void SetFace(bool eyes,bool mouth)
        {
            if(EyesEnabled==eyes&&MouthEnabled==mouth)return;
            EyesEnabled=eyes;MouthEnabled=mouth;
            if(eyes||mouth)MakeDecals();
            dirty[0]=dirty[1]=true;
        }

        void MakeDecals()
        {
            if(eyeDecals!=null)return;
            eyeDecals=new[]{new Color32[Count],new Color32[Count]};
            mouthDecals=new[]{new Color32[Count],new Color32[Count]};
            // The broad back panel is the reverse of the original lower
            // half. Keep the decals on that patch only, just like the ink.
            Vector2 Back(float x,float y)=>new Vector2(.5f+.5f*y,.25f+.5f*x);
            foreach(float side in new[]{-1f,1f})
            {
                var p=Back(side*.100f,.319f);
                PrintDot(eyeDecals[1],p,.017f,new Color32(252,251,226,255));
                PrintDot(eyeDecals[1],p,.0093f,new Color32(23,43,37,255));
                PrintDot(eyeDecals[1],p+new Vector2(.0038f,-.0032f),.0032f,new Color32(255,255,248,255));
                PrintDot(mouthDecals[1],Back(side*.138f,.216f),.009f,new Color32(232,131,106,255));
            }
            for(int i=0;i<=48;i++)
            {
                float t=Mathf.Lerp(-1f,1f,i/48f);
                PrintDot(mouthDecals[1],Back(t*.089f,.192f+.041f*t*t),.0042f,new Color32(33,84,66,255));
            }
        }

        static void PrintDot(Color32[] decals,Vector2 center,float radius,Color32 ink)
        {
            Vector2 p=center*(Size-1); float r=radius*(Size-1);
            for(int y=Mathf.Max(0,(int)(p.y-r));y<Mathf.Min(Size,(int)(p.y+r+1));y++)
            for(int x=Mathf.Max(0,(int)(p.x-r));x<Mathf.Min(Size,(int)(p.x+r+1));x++)
            {
                float a=Mathf.Clamp01(r-Vector2.Distance(p,new Vector2(x,y)));
                int i=y*Size+x;
                if(a>0)
                {
                    var previous=decals[i];var old=previous.a/255f*(1-a);float weight=a/(a+old);
                    var c=Color32.Lerp(previous,ink,weight);c.a=C((a+old)*255f);decals[i]=c;
                }
            }
        }

        public void Apply()
        {
            for(int s=0;s<2;s++)
            {
                if(!dirty[s]) continue;
                var colors=pixels[s]; var pc=pencil[s]; var mk=marker[s]; var bg=baseColors[s];
                var eyes=EyesEnabled?eyeDecals[s]:null;var mouth=MouthEnabled?mouthDecals[s]:null;
                for(int i=0;i<Count;i++)
                {
                    var c=Background(s,i);
                    if(eyes!=null&&eyes[i].a>0)c=Color32.Lerp(c,eyes[i],eyes[i].a/255f);
                    if(mouth!=null&&mouth[i].a>0)c=Color32.Lerp(c,mouth[i],mouth[i].a/255f);
                    if(mk[i]>0) c=Color32.Lerp(c,markerHue[s][i],mk[i]/255f);
                    if(pc[i]>0) c=Color32.Lerp(c,pencilHue[s][i],pc[i]/255f);
                    colors[i]=c;
                }
                for(int k=0;k<Types.Length;k++)
                    if(badges[k].z==(s==0?1:-1))PaintBadge(colors,badges[k],Types[k]);
                maps[s].SetPixels32(colors);
                maps[s].Apply(false,false);
                dirty[s]=false;
            }
        }

        static void PaintBadge(Color32[] colors,Vector2 uv,Sticker type)
        {
            int cx=Mathf.RoundToInt(uv.x*(Size-1)),cy=Mathf.RoundToInt(uv.y*(Size-1));
            var cream=new Color32(255,247,212,255);
            var border=new Color32(61,42,62,255);
            var color=type==Sticker.Carbon?new Color32(24,78,143,255):
                type==Sticker.Thread?new Color32(183,22,44,255):new Color32(204,104,19,255);
            for(int y=-17;y<=17;y++)for(int x=-17;x<=17;x++)
            {
                if(cx+x<0||cy+y<0||cx+x>=Size||cy+y>=Size)continue;
                int r=x*x+y*y,ax=Math.Abs(x),ay=Math.Abs(y);
                if(r>289)continue;
                bool sign=type switch {
                    Sticker.Carbon=>Math.Abs(x+3)+Math.Abs(y+3)<=6||Math.Abs(x-3)+Math.Abs(y-3)<=6,
                    Sticker.Thread=>ax<10&&Math.Abs(ay-(6-Math.Abs(ax-5)))<=1,
                    _=>r<18||ax+ay<10&&Math.Min(ax,ay)<2||r>=94&&r<=120
                };
                colors[(cy+y)*Size+cx+x]=r>=256?border:r>=190||sign?cream:color;
            }
        }

        internal void ImportFlat(byte[] rgba)
        {
            if(rgba.Length!=2*Count*4)throw new System.IO.InvalidDataException();
            int ruled=0;
            for(int i=0;i<Count;i+=19*Size)
                if(rgba[4*i]==142&&rgba[4*i+1]==175&&rgba[4*i+2]==195)ruled++;
            SetLined(ruled>10);
            Apply();
            for(int s=0;s<2;s++)
            for(int i=0;i<Count;i++)
            {
                int j=4*(s*Count+i);
                var color=new Color32(rgba[j],rgba[j+1],rgba[j+2],255);
                if(color.Equals(pixels[s][i]))continue;
                markerHue[s][i]=color;
                marker[s][i]=255;
                HasInk=dirty[s]=true;
            }
            Apply();
        }

        static int Index(Vector2 at)
        {
            int x=Mathf.Clamp(Mathf.RoundToInt(at.x*(Size-1)),0,Size-1),y=Mathf.Clamp(Mathf.RoundToInt(at.y*(Size-1)),0,Size-1);
            return y*Size+x;
        }
        public Color32 Pixel(bool front,Vector2 at) => pixels[front?0:1][Index(at)];
        Color32 Background(int side,int i)
        {
            int x=i%Size,y=i/Size;
            if(Stock==PaperStock.Corrugated)
            {
                var baseColor=baseColors[side][i];
                int band=(x+y/5)%12;
                float light=band<3?-42:band<6?23:0;
                return new Color32(C(baseColor.r*.7f+67+light),C(baseColor.g*.7f+42+light),C(baseColor.b*.7f+18+light),255);
            }
            if(!Lined)return baseColors[side][i];
            if(x==42)return new Color32(209,116,111,255);
            if(y%19==0)return new Color32(142,175,195,255);
            byte n=(byte)(Noise(x,y)*8);
            return new Color32((byte)(241+n),(byte)(229+n),(byte)(203+n),255);
        }
        public Color32 BasePixel(bool front,Vector2 at) => Background(front?0:1,Index(at));
        public Color32 MarkerPixel(bool front,Vector2 at)
        {
            int s=front?0:1,i=Index(at);
            var pixel=markerHue[s][i];pixel.a=marker[s][i];return pixel;
        }
        public byte PencilPixel(bool front,Vector2 at) => pencil[front?0:1][Index(at)];

        // Sparse source layers preserve pencil texture, opacity and both sides of the sheet.
        internal int WriteDrawing(System.IO.BinaryWriter writer)
        {
            int count=0;
            for(int side=0;side<2;side++)
            for(int i=0;i<Count;i++)
            {
                if(pencil[side][i]==0&&marker[side][i]==0)continue;
                writer.Write(side*Count+i);
                var layers=Layers(side,i);
                Write(layers.pencil);
                Write(layers.marker);
                count++;
            }
            return count;

            void Write(Color32 c){writer.Write(c.r);writer.Write(c.g);writer.Write(c.b);writer.Write(c.a);}
        }

        internal void ReadDrawing(System.IO.BinaryReader reader,int count)
        {
            Color32 Read()=>new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());
            for(int j=0;j<count;j++)
            {
                int key=reader.ReadInt32();
                if(key<0||key>=Count*2)throw new System.IO.InvalidDataException();
                int side=key/Count,i=key%Count;
                var a=Read();var b=Read();
                RestoreLayers(side,i,a,b);
                dirty[side]=true;
            }
            HasInk=count!=0;
            Apply();
        }

        public void Dispose()
        {
            foreach(var map in maps) if(map) UnityEngine.Object.Destroy(map);
        }
    }
}
