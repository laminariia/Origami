using Origami.Core.Dice;
using UnityEngine;
using Fx=Origami.Runtime.Cue;

namespace Origami.Runtime.FirstPlayable
{
    public sealed partial class FrogWorkshop
    {
        Sticker draggedSticker;
        int supplyIndex;
        int SupplyCount=>stickers?4:3;
        Rect SupplyRow(int index)=>new Rect(32,Page.y+64+index*61,290,56);
        Rect RemoveBadge(int index)=>new Rect(244,SupplyRow(index).y+10,71,36);
        Rect RemoveFoil=>new Rect(72,Tile(0).y+104,121,34);
        bool HasBadge(int index)=>index==0?stickerPlaced:(ink.Stickers&PaperInk.Types[index-1])!=0;
        Sticker FreeStickers=>chapter.AvailableFor(editing?.Number??0);
        static Sticker BadgeType(int index)=>index==0?Sticker.None:PaperInk.Types[index-1];

        string Restriction(Sticker type)
        {
            if(type==Sticker.None)return null;
            if((chapter.collected&type)==0)return type==Sticker.Seal?"Найди на клетке 26 или купи в лавке за 3 монеты.":
                "В письме от Яры, на клетке "+(type==Sticker.Carbon?2:17)+" или в лавке за 3 монеты.";
            if((parked&type)!=0&&(ink.Stickers&type)==0)return "Наклейка на текущем листе. Сначала сними её с него.";
            if((FreeStickers&type)==0)
            {
                var owner=chapter.works.Find(w=>(w.stickers&type)!=0);
                return "Сначала сними с работы № "+owner?.number+".";
            }
            return PaperRules.Cost(ink.Stickers|type)>PaperRules.Capacity?"Не хватает места. Сними другую наклейку.":null;
        }

        void PickSupply(Vector2 point)
        {
            for(int i=0;i<SupplyCount;i++)
            {
                if(!SupplyRow(i).Contains(point))continue;
                supplyIndex=i;
                if(!stickers)
                {
                    var before=ink.Stock;
                    if((int)before!=i)Remember(()=>ink.SetStock(before));
                    ink.SetStock((PaperStock)i);
                    Sound(Fx.Page);
                    if(Cue==Lesson.Paper)Cue=Lesson.Sticker;
                    return;
                }
                if(HasBadge(i)&&RemoveBadge(i).Contains(point)){RemoveSticker(i);return;}
                draggedSticker=BadgeType(i);
                if(Restriction(draggedSticker)!=null){Sound(Fx.Reject);return;}
                stickerDrag=true;
                menu=Menu.None;
                Sound(Fx.Pick);
                return;
            }
        }

        void RemoveSticker(int index)
        {
            if(index==0)
            {
                var mat=faceFront.GetVector("_Stamp").z>0?faceFront:faceBack;
                var stamp=mat.GetVector("_Stamp");
                Remember(()=>{mat.SetVector("_Stamp",stamp);stickerPlaced=true;});
                mat.SetVector("_Stamp",Vector4.zero);stickerPlaced=false;
            }
            else
            {
                var type=BadgeType(index);
                var before=ink.Position(type);
                Remember(()=>ink.Place(type,before));
                ink.Place(type,Vector3.zero);
            }
            Sound(Fx.Clear);
        }

        void Badge(Vector2 p,Sticker type)
        {
            Dot(p,21,Pen);Dot(p,19,Cream);
            Dot(p,16,type==Sticker.Carbon?BlueInk:type==Sticker.Thread?Berry:new Color32(204,104,19,255));
            if(type==Sticker.Carbon)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    var center=p+new Vector2(4*s,-4*s);
                    for(int y=-7;y<=7;y++)Line(center+new Vector2(-7+Mathf.Abs(y),y),center+new Vector2(7-Mathf.Abs(y),y),1.2f,Cream);
                }
            }
            else if(type==Sticker.Thread)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    Line(p+Vector2.left*11,p+new Vector2(-6,6*s),2,Cream);
                    Line(p+new Vector2(-6,6*s),p+new Vector2(6,-6*s),2,Cream);
                    Line(p+new Vector2(6,-6*s),p+Vector2.right*11,2,Cream);
                }
            }
            else
            {
                Dot(p,12,Cream);Dot(p,10,new Color32(204,104,19,255));
                Line(p-Vector2.up*8,p+Vector2.up*8,3,Cream);
                Line(p-Vector2.right*8,p+Vector2.right*8,3,Cream);
                Dot(p,5,Cream);
            }
        }

        GUIStyle supplyText;
        void DrawSupplies()
        {
            for(int i=0;i<SupplyCount;i++)
            {
                var row=SupplyRow(i);
                bool pointed=focus.width==0?row.Contains(cursor):Focused(row)||Focused(RemoveBadge(i));
                if(pointed)supplyIndex=i;
                bool selected=stickers?HasBadge(i):(int)ink.Stock==i;
                var type=BadgeType(i);
                bool locked=stickers&&Restriction(type)!=null;
                if(pointed)Comic.Paint(Pad(row,4),Comic.Mark.Cut,Gold);
                Comic.Plate(row,selected?Ink:locked?Soft:PrintPaper,1.8f);
                var point=new Vector2(row.x+30,row.center.y);
                if(stickers)
                {
                    if(i==0)Foil(new Rect(point.x-23,point.y-18,46,36));
                    else Badge(point,type);
                }
                else
                {
                    var sample=new Rect(point.x-19,point.y-18,38,36);
                    var tone=active.Kind==Kind.Crane?Berry:active.Kind==Kind.Lion?Gold:
                        FoldingTurtle?new Color32(62,126,180,255):new Color32(150,193,118,255);
                    Round(sample,i==0?tone:i==1?Cream:Gold,4);
                    for(int n=1;n<6;n++)
                        if(i==1)Line(sample.position+new Vector2(0,n*6),sample.position+new Vector2(38,n*6),1,BlueInk);
                        else if(i==2)Line(sample.position+new Vector2(n*6,0),sample.position+new Vector2(n*6,36),2,Berry);
                }
                string title=stickers?i==0?"Стикер Origami":PaperRules.Name(type):PaperRules.Name((PaperStock)i);
                string info=stickers?i==0?"Украшение · 0 мест":
                    (i==3?"Редкая":"Обычная")+" · "+PaperRules.Cost(type)+" / 3":
                    i==2?"+2 щита в начале боя":"Без боевого бонуса";
                Write(new Rect(row.x+59,row.y+1,158,29),title,17,selected?Cream:Ink,fontStrong);
                Write(new Rect(row.x+59,row.y+27,158,22),info,14,selected?Cream:Gray);
                if(selected&&stickers)Button(RemoveBadge(i),"Снять",false,true,14);
                else
                {
                    string state=selected?"Здесь":!stickers?"Выбрать":!locked?"Тяни":
                        (chapter.collected&type)==0?"Найти":(FreeStickers&type)==0||(parked&type)!=0?"Занято":"Нет места";
                    Write(RemoveBadge(i),state,14,selected?Gold:BlueInk,fontStrong,true);
                }
            }
            var card=new Rect(32,Page.y+313,290,165);
            Comic.Plate(card,Cream,2,Comic.Mark.Sheet);
            int k=Mathf.Clamp(supplyIndex,0,SupplyCount-1);
            var choice=BadgeType(k);
            int used=PaperRules.Cost(ink.Stickers);
            int after=stickers?PaperRules.Cost(ink.Stickers|choice):used;
            string meter=used==after?$"Занято {used} из 3":$"Занято {used} из 3    →    {after} из 3";
            Write(new Rect(card.x+12,card.y+3,260,32),meter,17,Ink,fontStrong);
            for(int i=0;i<3;i++)Comic.Gauge(new Rect(card.x+12+i*89,card.y+35,81,8),i<after?1:0,i<used?Comic.Mint:Gold);
            string effect=stickers?PaperRules.Description(choice):PaperRules.Description((PaperStock)k);
            string how=stickers?Restriction(choice)??"Перетащи на лист. Повторный перенос меняет место.":
                "Рисунок останется на обеих сторонах. Здоровье не изменится.";
            supplyText??=new GUIStyle(GUI.skin.label){font=fontText,fontSize=15,wordWrap=true,richText=false,padding=new RectOffset()};
            supplyText.normal.textColor=Ink;
            GUI.Label(new Rect(card.x+12,card.y+47,266,63),effect,supplyText);
            supplyText.normal.textColor=BlueInk;
            GUI.Label(new Rect(card.x+12,card.y+110,266,53),how,supplyText);
        }
    }
}
