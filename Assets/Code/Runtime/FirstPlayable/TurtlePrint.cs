using UnityEngine;
using static Origami.Runtime.FirstPlayable.TurtleSequence;

namespace Origami.Runtime.FirstPlayable
{
    // Printed before the first fold, below the player's editable pencil and ink.
    static class TurtlePrint
    {
        static readonly Color32 Ink=new(22,51,71,255), Cream=new(255,244,197,255),
            Gold=new(255,185,54,255), Mint=new(121,215,181,255), Jade=new(58,162,149,255),
            Blue=new(54,91,157,255), Sky=new(91,151,210,255), Navy=new(33,62,119,255);

        internal static void Paint(Color32[] front,Color32[] back)
        {
            for(int i=0;i<front.Length;i++)
            {
                float x=(i%PaperInk.Size+.5f)*2/PaperInk.Size-1;
                float y=(i/PaperInk.Size+.5f)*2/PaperInk.Size-1;
                var c=Print(Mathf.Abs(x),y);
                if(y<-Brow&&Mathf.Abs(x)<.16f)
                {
                    float q=.5f/PaperInk.Size;
                    var a=Color32.Lerp(Head(Mathf.Abs(x-q),-y-q),Head(Mathf.Abs(x+q),-y-q),.5f);
                    var b=Color32.Lerp(Head(Mathf.Abs(x-q),-y+q),Head(Mathf.Abs(x+q),-y+q),.5f);
                    c=Color32.Lerp(a,b,.5f);
                }
                front[i]=c;
                back[i]=Color32.Lerp(c,Ink,.35f);
            }
        }

        static Color32 Print(float x,float y)
        {
            float z=Mathf.Abs(y);
            float r=Mathf.Max(x,z), u=Mathf.Min(x,z);
            if((x+z)*.70710678f>r){r=(x+z)*.70710678f;u=Mathf.Abs(x-z)*.70710678f;}
            if(r<Cap-.01f)return Flower(x,z,.13f,Blue);
            if(r<Cap+.005f||Mathf.Abs(r-Ridge)<.006f)return Navy;
            if(r<Ridge)return Flower(u,r-(Cap+Ridge)*.5f,.054f,Sky);
            if(r<Rim)
            {
                if(r>Rim-.032f)return r>Rim-.023f&&r<Rim-.007f?Gold:Navy;
                float v=(r-Ridge)/(Rim-Ridge-.032f);
                var facet=u<Mathf.Abs(.5f-v)*.26f?Blue:Color32.Lerp(Blue,Navy,.19f);
                return Flower(u,r-.402f,.034f,facet);
            }
            if(y<0&&x<z*.414214f)return Head(x,-y);
            if(y>0&&x<.13f)return Jade;
            if(u>.1f)return Jade;
            if(r<Ankle)return Color32.Lerp(Jade,Mint,.24f);
            if(u<.056f&&r>Toe-.071f&&r<Toe-.013f&&
                Mathf.Abs(u-(r-(Toe-.081f))*.34f-.018f)<.007f)return Cream;
            if(u<.007f&&r>Toe-.088f&&r<Toe-.013f)return Cream;
            return u<(r-Ankle)*.45f?Mint:Jade;
        }

        static Color32 Flower(float x,float y,float size,Color32 ground)
        {
            float d=Mathf.Sqrt(x*x+y*y)/size;
            if(d>1)return ground;
            float a=Mathf.Repeat(Mathf.Atan2(y,x)+Mathf.PI/6,Mathf.PI/3)-Mathf.PI/6;
            float edge=d*(Mathf.Cos(a)+1.62f*Mathf.Abs(Mathf.Sin(a)));
            if(edge>1)return ground;
            if(d<.115f)return Cream;
            if(edge>.9f)return new Color32(222,129,36,255);
            return a>0?Gold:new Color32(255,225,123,255);
        }

        static Color32 Head(float x,float r)
        {
            if(r<Neck)return x<.045f?Jade:new Color32(76,188,164,255);
            if(x>.158f)return r<Neck+.05f?Jade:new Color32(89,190,165,255);
            if(r<Brow)return r<Neck+.024f||x>.12f?Mint:new Color32(158,225,182,255);
            float v=r-Brow;
            float dx=x-.072f,dy=v-.065f;
            if(dx*dx+dy*dy*.72f<.00054f)
                return (dx+.005f)*(dx+.005f)+(dy+.008f)*(dy+.008f)<.000047f?Cream:Ink;
            if(x<.035f&&Mathf.Abs(v-.118f+14*x*x)<.006f)return Ink;
            if(v>.092f&&v<.116f&&Mathf.Abs(x-.099f+(v-.105f)*.38f)<.015f)
                return new Color32(248,132,119,255);
            return v<.01f?new Color32(174,235,193,255):new Color32(146,239,196,255);
        }
    }
}
