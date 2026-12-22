using UnityEngine;

namespace Origami.Runtime.FirstPlayable
{
    // Print in the folded figure's coordinates once. The result lives on the
    // two paper textures, under the player's pencil, marker and stickers.
    static class MinionPrint
    {
        const int N=PaperInk.Size;
        static Color32[][] Sheets()=>new[]{new Color32[N*N],new Color32[N*N]};
        internal static readonly Color32[][] Paper=Sheets(),Single=Sheets(),Pair=Sheets();
        static readonly Color32 Yellow=new(255,221,15,255),Blue=new(0,128,255,255),
            Black=new(16,18,26,255),White=new(255,255,244,255);

        static MinionPrint()
        {
            var sequence=WorkshopTemplates.Helper.Folds;
            var folded=sequence.Prepare(sequence.Begin(),sequence.Count-1);
            foreach(var part in folded.Parts)
            {
                var frame=part.FrameAt(1);
                var face=part.Start;
                var lo=Vector2.one;
                var hi=Vector2.zero;
                foreach(var v in face.Vertices)
                {
                    lo=Vector2.Min(lo,v.UV);
                    hi=Vector2.Max(hi,v.UV);
                }
                int side=frame.Up.z<0?0:1;
                for(int y=(int)(lo.y*N);y<hi.y*N;y++)
                for(int x=(int)(lo.x*N);x<hi.x*N;x++)
                {
                    var point=new Vector2((x+.5f)*2/N-1,(y+.5f)*2/N-1);
                    if(!face.Contains(point))continue;
                    var p=frame.Point(point);
                    float u=Mathf.Abs(p.x),v=p.y;
                    int i=y*N+x;
                    bool arm=u>.39f&&v>.29f&&v<.49f;
                    var color=arm?(u>.565f?Blue:Yellow):v>.515f?Yellow:Blue;
                    if(u<.39f && Mathf.Abs(v-.182f)<.005f)color=new Color32(0,89,204,255);
                    Paper[0][i]=Paper[1][i]=color;
                    if(v<.515f)continue;
                    Single[side][i]=Glasses(p.x,v,false);
                    Pair[side][i]=Glasses(p.x,v,true);
                }
            }
        }

        static Color32 Glasses(float x,float y,bool pair)
        {
            float dy=y-.736f;
            float dx=x-(pair?Mathf.Sign(x)*.114f:0);
            float r=pair?.124f:.134f;
            float d=Mathf.Sqrt(dx*dx+dy*dy);
            const float aa=2f/N;
            if(d<r-.026f)
            {
                float shine=Mathf.Sqrt((dx+.017f)*(dx+.017f)+(dy-.017f)*(dy-.017f));
                float white=Mathf.Min(d-r*.36f,r-.032f-d);
                return Color32.Lerp(Black,White,.5f+Mathf.Max(white,.011f-shine)/aa);
            }
            float edge=Mathf.Max(r-d,.037f-Mathf.Abs(dy));
            float u=Mathf.Min(Mathf.Abs(x),.080f);
            float smile=new Vector2(Mathf.Abs(x)-u,y-.55f-4.1f*u*u).magnitude;
            var ink=Black;
            ink.a=(byte)(255*Mathf.Clamp01(.5f+Mathf.Max(edge,.013f-smile)/aa));
            return ink;
        }
    }
}
