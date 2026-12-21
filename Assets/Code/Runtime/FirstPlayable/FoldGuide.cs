using System.Collections.Generic;
using UnityEngine;

namespace Origami.Runtime.FirstPlayable
{
    // One coordinate space for all marks and drag input: screen pixels, with Y pointing down.
    public readonly struct FoldGuideFrame
    {
        public readonly Vector2 Start,Target,CreaseA,CreaseB;
        public readonly List<Vector2[]> GhostPanels,GripPanels;
        public readonly bool IsReverse;
        public FoldGuideFrame(Vector2 start,Vector2 target,Vector2 creaseA,Vector2 creaseB,List<Vector2[]> ghosts,bool reversed,
            List<Vector2[]> grip=null)
        {Start=start;Target=target;CreaseA=creaseA;CreaseB=creaseB;GhostPanels=ghosts;IsReverse=reversed;GripPanels=grip;}
        public Vector2 Direction => (Target-Start).normalized;
        public float Travel => Vector2.Distance(Start,Target);
        internal float GripRadius(float scale)=>Mathf.Clamp(33f*scale,40f,45f);
        public static float CommitThreshold(float travel)=>Mathf.Clamp(1f-28f/Mathf.Max(1f,travel),.70f,.89f);
        public float PointerProgress(Vector2 point) => Mathf.Clamp01(Vector2.Dot(point-Start,Direction)/Mathf.Max(1f,Travel));
        public FoldGuideFrame WithGesture(Vector2 start,Vector2 target) =>
            new FoldGuideFrame(start,target,CreaseA,CreaseB,GhostPanels,IsReverse,GripPanels);
    }

    sealed class FoldGuideRaster
    {
        static readonly Color32 Ink=new Color32(145,62,55,252);
        static readonly Color32 Dark=new Color32(23,49,46,242);
        static readonly Color32 Cream=new Color32(255,246,214,254);
        static readonly Color32 Coral=new Color32(233,79,73,253);
        static readonly Color32 Blue=new Color32(255,215,119,42);
        Texture2D texture;
        Color32[] pixels;
        int left,top,width,height;
        int cachedKey;

        public void Release()
        {
            if(texture)Object.Destroy(texture);
            texture=null;pixels=null;mask=null;
        }

        public void Draw(FoldGuideFrame frame,int w,int h,float progress)
        {
            if(!Prepare(frame,w,h,0f))return;
            if(!texture||texture.width!=width||texture.height!=height)
            {
                if(texture)Object.Destroy(texture);
                texture=new Texture2D(width,height,TextureFormat.RGBA32,false,false)
                {name="Fold guide / screen pixels",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
                texture.SetPixels32(pixels);texture.Apply(false,false);
            }
            else if(uploadPending){texture.SetPixels32(pixels);texture.Apply(false,false);}
            uploadPending=false;
            var before=GUI.matrix;var beforeColor=GUI.color;
            GUI.matrix=Matrix4x4.identity;GUI.color=Color.white;
            GUI.DrawTexture(new Rect(left,top,width,height),texture,ScaleMode.StretchToFill,true);
            // Only the small progress ring moves. Keep the much larger ghost and line texture cached.
            GUI.color=Coral;
            for(int i=0;i<progress*52f;i++){
                float a=i*Mathf.PI/26;
                Vector2 p=frame.Target+new Vector2(Mathf.Sin(a),-Mathf.Cos(a))*15;
                GUI.DrawTexture(new Rect(p.x-2,p.y-2,4,4),Texture2D.whiteTexture);
            }
            GUI.matrix=before;GUI.color=beforeColor;
        }

        public void Composite(FoldGuideFrame frame,Color32[] background,int w,int h,float progress)
        {
            if(!Prepare(frame,w,h,progress))return;
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
            {
                int i=(height-1-y)*width+x;
                int dest=(h-1-(top+y))*w+(left+x);
                background[dest]=Blend(background[dest],pixels[i]);
            }
        }

        bool uploadPending;
        bool Prepare(FoldGuideFrame f,int w,int h,float progress)
        {
            if(w<32||h<32) return false;
            var min=Vector2.Min(Vector2.Min(f.Start,f.Target),Vector2.Min(f.CreaseA,f.CreaseB));
            var max=Vector2.Max(Vector2.Max(f.Start,f.Target),Vector2.Max(f.CreaseA,f.CreaseB));
            int hash=17;
            void In(Vector2 v)
            {
                min=Vector2.Min(min,v);max=Vector2.Max(max,v);
                unchecked{hash=(hash*31+Mathf.RoundToInt(v.x*2))*31+Mathf.RoundToInt(v.y*2);}
            }
            In(f.Start);In(f.Target);In(f.CreaseA);In(f.CreaseB);
            if(f.GhostPanels!=null) foreach(var poly in f.GhostPanels)foreach(var p in poly)In(p);
            if(f.GripPanels!=null)foreach(var poly in f.GripPanels)foreach(var p in poly)In(p);
            unchecked{hash=((hash*31+w)*31+h)*31+(f.IsReverse?300:0)+Mathf.RoundToInt(progress*30);}
            if(hash==cachedKey&&pixels!=null)return true;
            float grasp=f.GripRadius(Mathf.Min(w/1050f,h/710f));
            if(f.GripPanels!=null)
            {
                min=Vector2.Min(min,f.Start-Vector2.one*grasp);
                max=Vector2.Max(max,f.Start+Vector2.one*grasp);
            }
            int x=Mathf.Clamp(Mathf.FloorToInt(min.x-33f),0,w-1),y=Mathf.Clamp(Mathf.FloorToInt(min.y-33f),0,h-1);
            int nextWidth=Mathf.Clamp(Mathf.CeilToInt(max.x+33f),x+1,w)-x;
            int nextHeight=Mathf.Clamp(Mathf.CeilToInt(max.y+33f),y+1,h)-y;
            left=x;top=y;width=nextWidth;height=nextHeight;cachedKey=hash;
            if(pixels==null||pixels.Length!=width*height)pixels=new Color32[width*height];
            else System.Array.Clear(pixels,0,pixels.Length);
            uploadPending=true;

            if(!f.IsReverse&&f.GhostPanels!=null)
                Silhouette(f.GhostPanels,Blue,new Color32(142,90,54,164));

            if(f.GripPanels!=null&&progress<.2f)
            {
                Circle(f.Start,grasp,new Color32(21,190,177,49));
                Arc(f.Start,grasp,1f,4f,Cream);
                Arc(f.Start,grasp,1f,2f,new Color32(0,112,112,241));
                Silhouette(f.GripPanels,new Color32(33,221,202,170),new Color32(4,76,82,232));
            }

            var crease=f.CreaseB-f.CreaseA;float len=crease.magnitude;
            for(float q=0;q<len;q+=13f)
            {
                var a=f.CreaseA+crease*(q/Mathf.Max(1,len));var b=f.CreaseA+crease*(Mathf.Min(len,q+7)/Mathf.Max(1,len));
                Line(a,b,5f,Cream);Line(a,b,2.3f,Dark);
            }
            if(f.IsReverse)return true;

            var d=f.Direction; var right=new Vector2(-d.y,d.x);
            if(f.Travel>27f)
            {
                var tail=f.Start+d*12f; var tip=f.Target-d*17f;
                float shaft=Mathf.Max(1f,Vector2.Dot(tip-tail,d));
                float head=Mathf.Min(17f,shaft*.62f);
                var neck=tip-d*head;var baseRight=right*Mathf.Min(10f,head*.7f);
                Line(tail,neck,8.5f,Cream);
                Triangle(tip+d*2f,neck+baseRight+right*2.7f,neck-baseRight-right*2.7f,Cream);
                Line(tail,neck,4.7f,Ink);
                Triangle(tip,neck+baseRight,neck-baseRight,Ink);
                if(shaft>68f)
                {
                    var c=Vector2.Lerp(tail,neck,.58f);
                    Line(c-d*5f+right*4f,c,2f,Cream);Line(c-d*5f-right*4f,c,2f,Cream);
                }
            }
            Circle(f.Start,13.7f,Cream);
            Circle(f.Start,11.1f,Ink);
            Circle(f.Start,7.8f,Cream);
            Circle(f.Start,3.8f,Coral);

            Circle(f.Target,17.4f,Cream);
            Circle(f.Target,14.4f,Ink);
            Circle(f.Target,11.6f,new Color32(247,237,196,255));
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4f;
                var u=new Vector2(Mathf.Sin(a),-Mathf.Cos(a));
                Line(f.Target+u*7.7f,f.Target+u*8.6f,1.8f,Ink);
            }
            Arc(f.Target,15.2f,Mathf.Clamp01(progress),3.7f,Coral);
            if(progress>=FoldGuideFrame.CommitThreshold(f.Travel))Circle(f.Target,4.5f,Coral);
            return true;
        }

        void Arc(Vector2 c,float r,float progress,float stroke,Color32 color)
        {
            int n=Mathf.FloorToInt(progress*48);
            for(int i=0;i<n;i++)
            {
                float a=i*Mathf.PI/24f,b=(i+1)*Mathf.PI/24f;
                Line(c+new Vector2(Mathf.Sin(a),-Mathf.Cos(a))*r,c+new Vector2(Mathf.Sin(b),-Mathf.Cos(b))*r,stroke,color);
            }
        }
        void Circle(Vector2 c,float radius,Color32 ink)
        {
            int x0=Mathf.Max(left,Mathf.FloorToInt(c.x-radius-1)),x1=Mathf.Min(left+width-1,Mathf.CeilToInt(c.x+radius+1));
            int y0=Mathf.Max(top,Mathf.FloorToInt(c.y-radius-1)),y1=Mathf.Min(top+height-1,Mathf.CeilToInt(c.y+radius+1));
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
            {
                float a=radius+.5f-Vector2.Distance(c,new Vector2(x+.5f,y+.5f));
                if(a>0) Shade(x,y,ink,Mathf.Min(1,a));
            }
        }
        void Line(Vector2 a,Vector2 b,float stroke,Color32 ink)
        {
            float radius=stroke*.5f;
            int x0=Mathf.Max(left,Mathf.FloorToInt(Mathf.Min(a.x,b.x)-radius-1));
            int x1=Mathf.Min(left+width-1,Mathf.CeilToInt(Mathf.Max(a.x,b.x)+radius+1));
            int y0=Mathf.Max(top,Mathf.FloorToInt(Mathf.Min(a.y,b.y)-radius-1));
            int y1=Mathf.Min(top+height-1,Mathf.CeilToInt(Mathf.Max(a.y,b.y)+radius+1));
            var v=b-a; float divisor=Mathf.Max(.0001f,v.sqrMagnitude);
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
            {
                var p=new Vector2(x+.5f,y+.5f);
                float t=Mathf.Clamp01(Vector2.Dot(p-a,v)/divisor);
                float alpha=radius+.5f-Vector2.Distance(p,a+v*t);
                if(alpha>0)Shade(x,y,ink,Mathf.Min(1,alpha));
            }
        }
        // A stack casts one shadow. Trace the union on the existing screen grid
        // so neither triangulation nor the number of hidden plies shows through.
        bool[] mask;
        void Silhouette(List<Vector2[]> panels,Color32 fill,Color32 edge)
        {
            if(panels.Count==0)return;
            if(mask==null||mask.Length!=pixels.Length)mask=new bool[pixels.Length];
            else System.Array.Clear(mask,0,mask.Length);
            foreach(var poly in panels)
                for(int i=1;i<poly.Length-1;i++)
                    Triangle(poly[0],poly[i],poly[i+1],fill,true);
            for(int y=1;y<height-1;y++)
                for(int i=y*width+1;i<(y+1)*width-1;i++)
                {
                    if(!mask[i])continue;
                    bool inside=mask[i-1]&&mask[i+1]&&mask[i-width]&&mask[i+width];
                    pixels[i]=Blend(pixels[i],inside?fill:edge);
                }
        }

        static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        void Triangle(Vector2 a,Vector2 b,Vector2 c,Color32 ink,bool stencil=false)
        {
            float winding=Cross(b-a,c-a);if(Mathf.Abs(winding)<.001f)return;
            int x0=Mathf.Max(left,Mathf.FloorToInt(Mathf.Min(a.x,Mathf.Min(b.x,c.x))));
            int x1=Mathf.Min(left+width-1,Mathf.CeilToInt(Mathf.Max(a.x,Mathf.Max(b.x,c.x))));
            int y0=Mathf.Max(top,Mathf.FloorToInt(Mathf.Min(a.y,Mathf.Min(b.y,c.y))));
            int y1=Mathf.Min(top+height-1,Mathf.CeilToInt(Mathf.Max(a.y,Mathf.Max(b.y,c.y))));
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
            {
                var p=new Vector2(x+.5f,y+.5f);
                if(Cross(b-a,p-a)*winding<0||Cross(c-b,p-b)*winding<0||Cross(a-c,p-c)*winding<0)continue;
                if(stencil)mask[(height-1-(y-top))*width+x-left]=true;
                else Shade(x,y,ink,1f);
            }
        }
        void Shade(int x,int y,Color32 ink,float alpha)
        {
            int index=(height-1-(y-top))*width+(x-left);
            ink.a=(byte)Mathf.RoundToInt(ink.a*alpha);
            pixels[index]=Blend(pixels[index],ink);
        }
        static Color32 Blend(Color32 dst,Color32 src)
        {
            float s=src.a/255f,d=dst.a/255f*(1-s),a=s+d;
            if(a<=0)return default;
            return new Color32((byte)Mathf.RoundToInt((src.r*s+dst.r*d)/a),
                (byte)Mathf.RoundToInt((src.g*s+dst.g*d)/a),(byte)Mathf.RoundToInt((src.b*s+dst.b*d)/a),
                (byte)Mathf.RoundToInt(a*255));
        }
    }
}
