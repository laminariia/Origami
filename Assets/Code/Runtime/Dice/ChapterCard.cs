using System.Collections.Generic;
using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        static Rect SocketRect(Rect r,int index,int count)
        {
            float side=r.height>=280?82:r.height>=200?68:58;
            float x=r.center.x+(index-(count-1)*.5f)*(side+82);
            return new Rect(x-side/2,r.y+(r.height>=280?104:r.height>=200?r.height*.26f:37),side,side);
        }

        void Socket(Rect r,Card c,int charge,bool changed)
        {
            bool large=r.width>=66;
            var edge=changed?Gold:Cream;
            if (changed) Comic.Paint(Grow(r,4),Comic.Mark.Sheet,Fade(Gold,.25f));
            Comic.Paint(Grow(r,3),Comic.Mark.Cut,Fade(Ink,.56f));
            bool any=(c.Need==Need.Any && c.Charge==0) || c.Need==Need.Pair;
            if (!any)
            {
                Box(r,Fade(Cream,.08f),6);
                var hatch=Fade(Cream,c.Cost==2 ? .15f : .05f);
                for (int i=1;i<10;i++)
                {
                    float d=i*r.width/5;
                    Line(new Vector2(r.x+Mathf.Max(0,d-r.width),r.y+Mathf.Min(d,r.width)),
                         new Vector2(r.x+Mathf.Min(d,r.width),r.y+Mathf.Max(0,d-r.width)),1.5f,hatch);
                }
            }
            Comic.Paint(r,Comic.Mark.Socket,edge);
            if (c.MinFace==c.MaxFace)
            {
                Label(r,c.MinFace.ToString(),large?36:28,Cream,strong);
                return;
            }
            string cap=c.Charge>0?(charge==0?"СУММА":"ЕЩЁ"):c.MaxFace<6?"МАКС":c.MinFace>1?"МИН":null;
            if (cap!=null)
            {
                int value=c.Charge>0?c.Charge-charge:c.MaxFace<6?c.MaxFace:c.MinFace;
                int size=large?18:15;
                if (WordWidth(cap,size)>r.width-6) size-=2;
                Label(new Rect(r.x,r.y+3,r.width,r.height*.42f),cap,size,Cream,strong);
                Label(new Rect(r.x,r.y+r.height*.33f,r.width,r.height*.61f),value.ToString(),large?30:23,Cream,strong);
            }
            else if (c.Need==Need.Even || c.Need==Need.Odd)
                Label(r,c.Need==Need.Odd?"НЕЧЁТ":"ЧЁТ",large?18:15,Cream,strong);
        }

        readonly Dictionary<string,string[]> words=new Dictionary<string,string[]>();
        float WordWidth(string word,int size)
        {
            style.font=strong;
            style.fontSize=size;
            content.text=word;
            return style.CalcSize(content).x;
        }

        void EffectLine(Rect area,string line,int size,int first,int second)
        {
            if (!words.TryGetValue(line,out var parts)) words[line]=parts=line.Split(' ');
            float total;
            float Span(string word,Sign sign) => sign==Sign.Die?size:
                WordWidth(word,size)+(sign==Sign.None?0:size+3);
            do
            {
                total=(parts.Length-1)*5;
                foreach (var word in parts) total+=Span(word,WordSign(word));
                if (total<=area.width || size<=14) break;
                size--;
            } while (true);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Probe && total>area.width) throw new System.InvalidOperationException("Card text overflow: "+line);
#endif
            float x=area.center.x-total/2;
            int face=first;
            foreach (var word in parts)
            {
                var sign=WordSign(word);
                float span=Span(word,sign);
                var segment=new Rect(x,area.y,span,area.height);
                if (sign!=Sign.None)
                {
                    var icon=new Rect(x,area.center.y-size/2f,size,size);
                    if (sign==Sign.Die && face!=0)
                    {
                        Box(icon,Cream,4);
                        Label(Grow(icon,2),face.ToString(),size-2,Ink,strong);
                    }
                    else SignIcon(icon,sign);
                    if (sign==Sign.Die) face=second;
                    InspectSign(Grow(segment,2),sign);
                    segment.xMin+=size+3;
                }
                if (sign!=Sign.Die) Label(Grow(segment,2),word,size,sign==Sign.None?Cream:SignColor(sign),strong);
                x+=span+5;
            }
        }

        void CardLegend(Rect r,Card card)
        {
            Comic.Plate(r,Ink,1.8f);
            string text=Owner(card)+"   ·   "+(card.Size==2?"2 места":"1 место")+"   ·   "+card.Target;
            Label(r,text,WordWidth(text,17)<=r.width-12?17:15,Cream,strong);
        }

        // All views share the same sockets, effects and live dice. Only a battle supplies a piece.
        void CardFace(Rect r,Card card,Piece live=null,int first=0,int second=0,bool matches=true,bool compare=false)
        {
            var original=compare && card.Plus?Book.Get(card.Id):null;
            bool newSocket=original!=null && (original.Need!=card.Need || original.Charge!=card.Charge);
            bool large=r.height>=200;
            bool spent=live!=null && card.Cost>0 && (live.spent>=card.Uses || live.heals>=2);
            var dye=spent?Slate:Dye[(int)card.Owner];
            var accent=card.Owner==Kind.Any?Comic.Sun:Comic.Accent(card.Owner);
            if(spent||!matches)accent=Color.Lerp(Pale,Slate,.35f);
            var fill=Color.Lerp(dye,Ink,spent||!matches?.62f:.29f);
            float head=large?42:33;
            Comic.Panel(r,fill,3.2f);
            Comic.Paint(new Rect(r.x+5,r.y+4,Mathf.Min(r.width-8,238),Mathf.Min(r.height-8,212)),
                Comic.Mark.Halftone,Fade(Cream,spent?.06f:.13f));
            Fibres(Grow(r,-5));
            var band=new Rect(r.x-3,r.y-2,r.width+6,head+3);
            Comic.Paint(Offset(band,2,3),Comic.Mark.Banner,Ink);
            Comic.Paint(band,Comic.Mark.Banner,accent);
            Stamp(new Rect(r.x+12,r.y+head/2-13,25,25),card.Owner,Ink);
            string badge=spent?"Сыграно":card.Id==Item.Bandage?(2-(live?.heals??0))+" за бой":
                (live!=null && card.Cost>0 || card.Uses>1 || (compare && Book.Get(card.Id,true).Uses>card.Uses))?"×"+(card.Uses-(live?.spent??0)):null;
            var title=new Rect(r.x+44,r.y,r.width-88,head);
            if (badge!=null)
            {
                bool changed=original!=null && original.Uses!=card.Uses;
                float width=badge[0]=='×'?40:65;
                var tab=new Rect(r.xMax-10-width,r.y+head/2-12,width,24);
                title.xMax=tab.x-6;
                Comic.Paint(tab,Comic.Mark.Cut,changed?Gold:Ink);
                Label(tab,badge,WordWidth(badge,15)<=tab.width-4?15:13,changed?Ink:Cream,strong);
            }
            else if (card.Owner!=Kind.Helper)
            {
                Comic.Paint(new Rect(r.xMax-46,r.y+head/2-15,37,30),Comic.Mark.Badge,Ink);
                Glyph(new Rect(r.xMax-40,r.y+head/2-12,24,24),card.Id);
            }
            int font=large?25:22;
            while (font>16 && WordWidth(card.Name,font)>title.width-4) font--;
            Label(title,card.Name,font,Ink,display);
            var socket=SocketRect(r,0,Mathf.Max(1,card.Cost));
            if (card.Owner==Kind.Helper && card.Cost==1)
            {
                float side=Mathf.Min(socket.width*.88f,socket.x-r.x-22);
                var tool=new Rect((r.x+socket.x-side)/2,socket.center.y-side/2,side,side);
                Comic.Paint(Grow(tool,3),Comic.Mark.Badge,accent);
                Comic.Paint(tool,Comic.Mark.Badge,Ink);
                Glyph(Grow(tool,-side*.12f),card.Id);
                var flash=new Rect(r.xMax-(tool.xMax-r.x),tool.y,side,side);
                Comic.Paint(flash,Comic.Mark.Speed,Fade(accent,.24f));
                Comic.Paint(Grow(flash,-side*.2f),Comic.Mark.Spark,accent);
            }
            if (card.Cost==0) Glyph(Grow(socket,-4),card.Id);
            for (int i=0;i<card.Cost;i++)
            {
                var target=SocketRect(r,i,card.Cost);
                int number=i==0?first:second;
                if (number>0) PipDie(target,number,false);
                else Socket(target,card,live?.charge??0,newSocket);
            }
            if (card.Need==Need.Twins || card.Need==Need.Different)
                Label(new Rect(r.center.x-41,socket.y,82,socket.height),card.Need==Need.Twins?"ДУБЛЬ":"РАЗНЫЕ",16,Cream,strong);
            float dy=large?29:22;
            float mid=(socket.yMax+r.yMax-6)*.5f;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Probe && compare && (dy*card.Lines.Length>r.yMax-6-socket.yMax ||
                WordWidth(card.Name,font)>title.width))
                throw new System.InvalidOperationException("Press card overflow: "+card.Name);
#endif
            for (int i=0;i<card.Lines.Length;i++)
            {
                float y=mid+(i-card.Lines.Length*.5f)*dy;
                if (original!=null && (i>=original.Lines.Length || card.Lines[i]!=original.Lines[i]))
                    Comic.Paint(new Rect(r.x+11,y,r.width-22,dy),Comic.Mark.Cut,Fade(Gold,.23f));
                EffectLine(new Rect(r.x+13,y,r.width-26,dy),card.Lines[i],large?22:18,first,second);
            }
        }
    }
}
