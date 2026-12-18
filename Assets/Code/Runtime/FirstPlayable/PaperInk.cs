using System;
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
        public bool Lined {get; private set;}
        public void SetLined(bool value)
        {
            if(value==Lined)return;
            Lined=value;
            dirty[0]=dirty[1]=true;
        }

        readonly Color32[][] markerHue={new Color32[Count],new Color32[Count]};
        Color32[][] eyeDecals,mouthDecals;
        public bool EyesEnabled { get; private set; }
        public bool MouthEnabled { get; private set; }
        public bool HasInk { get; private set; }

        public PaperInk()
        {
            for(int side=0;side<2;side++)
            {
                maps[side]=new Texture2D(Size,Size,TextureFormat.RGBA32,false,false) {
                    name=side==0 ? "Mint paper / front" : "Lime paper / reverse",
                    wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear };
                for(int y=0;y<Size;y++) for(int x=0;x<Size;x++)
                {
                    float v=(Noise(x,y)-.5f)*8f+(Mathf.PerlinNoise(x*.064f,y*.19f)-.5f)*10f;
                    var c=side==0 ? new Color32(164,217,88,255) : new Color32(158,220,53,255);
                    baseColors[side][y*Size+x]=new Color32(C(c.r+v),C(c.g+v),C(c.b+v),255);
                }
                dirty[side]=true;
            }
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
                maps[s].SetPixels32(colors);
                maps[s].Apply(false,false);
                dirty[s]=false;
            }
        }

        static int Index(Vector2 at)
        {
            int x=Mathf.Clamp(Mathf.RoundToInt(at.x*(Size-1)),0,Size-1),y=Mathf.Clamp(Mathf.RoundToInt(at.y*(Size-1)),0,Size-1);
            return y*Size+x;
        }
        public Color32 Pixel(bool front,Vector2 at) => pixels[front?0:1][Index(at)];
        Color32 Background(int side,int i)
        {
            if(!Lined)return baseColors[side][i];
            int x=i%Size,y=i/Size;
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

        public void Dispose()
        {
            foreach(var map in maps) if(map) UnityEngine.Object.Destroy(map);
        }
    }
}
