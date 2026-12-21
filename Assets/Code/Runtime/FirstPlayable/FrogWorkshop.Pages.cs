using UnityEngine;
using DiceBook=Origami.Core.Dice.Book;
using Origami.Core.Dice;

namespace Origami.Runtime.FirstPlayable
{
    public sealed partial class FrogWorkshop
    {
        static readonly Color Pen=new Color32(38,52,98,255),BlueInk=new Color32(47,76,126,255);
        static readonly Color PrintPaper=new Color32(255,253,247,255);
        const int Columns=3,VisibleRows=4;
        int MaxFirst=>Mathf.Max(0,(entries.Count+Columns-1)/Columns-VisibleRows);
        Rect NotebookButton=>TurtleLesson?Supplies:new Rect(18,started?136:81,200,46);
        Rect NameCard=>new Rect((W-510)/2,(H-302)/2,510,302);
        Rect NameBox=>new Rect(NameCard.x+30,NameCard.y+100,450,49);
        Rect AcceptName=>new Rect(NameCard.x+30,NameCard.y+218,214,54);
        Rect CancelName=>new Rect(NameCard.x+266,NameCard.y+218,214,54);
        Rect ReturnToDesk=>new Rect(W/2-110,NameCard.yMax+14,220,43);
        GUIStyle entryStyle;
        bool saveFailed;

        void DrawNaming()
        {
            var r=NameCard;
            if(Event.current.type==EventType.Repaint)
            {
                Round(new Rect(0,0,W,H),new Color(.075f,.045f,.17f,.49f),0);
                Card(r);
                Tape(new Vector2(r.xMax-70,r.y),6);
                JournalGlyph(new Rect(r.x+28,r.y+20,36,36));
                Write(new Rect(r.x+76,r.y+14,390,48),firstOrigami?"Новая фигурка":"Сохранить оригами",27,Pen,fontDisplay);
                Write(new Rect(r.x+30,r.y+62,450,33),firstOrigami?active.Title+"   ·   Как зовут фигурку?":"Название фигурки",17,Pen,fontStrong);
                Round(Pad(NameBox,Focused(NameBox)?4:2),Focused(NameBox)?BlueInk:Gray,9);
                Round(NameBox,PrintPaper,7);
                if(firstOrigami)
                {
                    Write(new Rect(r.x+30,r.y+154,450,28),"От 1 до 12 знаков, хотя бы одна буква.",16,ValidHeroName?BlueInk:Berry);
                    if(!saveFailed)Write(new Rect(r.x+30,r.y+180,450,28),"Буквы А–Я и A–Z, цифры, пробел и дефис.",16,ValidHeroName?BlueInk:Berry);
                }
                else Write(new Rect(r.x+30,r.y+159,450,30),"«Отмена» сохранит фигурку как «"+originalName+"».",16,BlueInk);
                string action=chapter==null?firstOrigami?"Добавить в отряд":"ОК":
                    !NewMember?"В блокнот":chapter.Active>=3?"В резерв":"Добавить в отряд";
                Button(AcceptName,action,true,true,19);
                Button(CancelName,firstOrigami?"Назад":"Отмена",false,true,18);
                if(saveFailed)
                {
                    Write(new Rect(r.x+30,r.y+184,450,27),"Не удалось сохранить. Проверь место на диске.",16,Berry,fontStrong);
                    Button(ReturnToDesk,"В мастерскую");
                }
            }
            entryStyle??=new GUIStyle(GUI.skin.label) {
                font=fontText,fontSize=21,alignment=TextAnchor.MiddleLeft,richText=false,
                clipping=TextClipping.Clip,wordWrap=false,padding=new RectOffset(10,10,0,0)
            };
            entryStyle.normal.textColor=entryStyle.focused.textColor=Pen;
            var settings=GUI.skin.settings;
            var previous=settings.selectionColor;
            var caret=settings.cursorColor;
            settings.selectionColor=new Color(.36f,.59f,.9f,.42f);
            settings.cursorColor=Pen;
            GUI.SetNextControlName("OrigamiName");
            editedName=GUI.TextField(NameBox,editedName,entryStyle);
            if(focus!=NameBox)GUIUtility.keyboardControl=0;
            else if(selectName)
            {
                GUI.FocusControl("OrigamiName");
                if(GUIUtility.keyboardControl!=0)
                {
                    var editor=(TextEditor)GUIUtility.GetStateObject(typeof(TextEditor),GUIUtility.keyboardControl);
                    editor.SelectAll();
                    selectName=false;
                }
            }
            settings.selectionColor=previous;
            settings.cursorColor=caret;
        }
        Rect LeaveButton=>new Rect(W-224,!started?18:Finished?120:74,206,42);
        Rect SaveButton=>new Rect((W-254)/2,H-74,254,52);
        bool ShowAstraButton=>editing==null&&Finished&&ReturnToChapter==null;
        Rect AstraButton=>new Rect(W-224,LeaveButton.yMax+10,206,42);
        Rect Spread=>new Rect(W/2-466,H/2-301,932,602);
        Rect CloseBook=>new Rect(Spread.xMax-193,Spread.y-34,166,43);
        Rect BookRow(int index)=>new Rect(Spread.x+44+118*(index%Columns),Spread.y+93+110*(index/Columns),110,102);
        Rect Rail=>new Rect(Spread.x+396,BookRow(0).y,24,110*VisibleRows-8);
        float ThumbHeight=>Mathf.Max(26,Rail.height*VisibleRows/(MaxFirst+VisibleRows));
        float RightPage=>Spread.x+505;
        Rect EditButton=>new Rect(RightPage,Spread.y+444,380,46);
        Rect SquadButton=>new Rect(RightPage,Spread.y+499,218,49);
        Rect Trash=>new Rect(SquadButton.xMax+12,SquadButton.y,150,49);
        Rect CancelDelete=>new Rect(Dialog.x+24,Dialog.y+158,208,54);
        Rect ConfirmDelete=>new Rect(Dialog.xMax-232,Dialog.y+158,208,54);

        void DrawNotebook()
        {
            Round(new Rect(0,0,W,H),new Color(.075f,.045f,.17f,.49f),0);
            var r=Spread;
            GUI.DrawTexture(new Rect(r.x-50,r.y-38,1032,680),bookArt);
            if(paperGrain)GUI.DrawTexture(new Rect(r.x+5,r.y+10,920,565),paperGrain,
                ScaleMode.StretchToFill,true,0,new Color(1,.95f,.95f,.085f),0,8);
            Button(CloseBook,"В мастерскую",false,true,17);
            Write(new Rect(r.x+103,r.y+24,244,56),"Мой блокнот",32,Pen,fontDisplay,true);
            string total=missingWorks>0?$"Работ без доступного листа: {missingWorks}":$"Сохранено фигурок: {entries.Count}";
            Write(new Rect(r.x+64,r.y+530,319,28),total,15,missingWorks>0?Berry:Pen,fontStrong,true);
            if(entries.Count==0)
            {
                Write(new Rect(r.x+45,r.y+196,355,42),"Здесь пока пусто",23,Pen,fontStrong,true);
                Write(new Rect(r.x+45,r.y+242,355,78),firstOrigami?"Сложи фигурку и нажми\n«Дать имя».":"Сложи фигурку и нажми\n«Сохранить оригами».",18,Pen,fontText,true);
                var frame=new Rect(r.x+558,r.y+80,274,213);
                Card(frame,4);
                Round(Pad(frame,-15),Soft,3);
                GUI.DrawTexture(new Rect(frame.center.x-44,frame.center.y-44,88,88),templatesIcon);
                Tape(new Vector2(frame.center.x,frame.y),-6);
            }
            else
            {
                for(int i=0;i<prints.Length&&firstRow*Columns+i<entries.Count;i++)
                    DrawThumbnail(i);
                if(MaxFirst>0)
                {
                    var track=new Rect(Rail.center.x-3,Rail.y,6,Rail.height);
                    Round(track,PrintPaper,3);
                    Round(new Rect(track.x,track.y+(track.height-ThumbHeight)*firstRow/MaxFirst,6,ThumbHeight),BlueInk,3);
                }
                DrawPrint(SelectedPiece);
                if(chapter?.HasTurtle==true&&entries.Count<=2*Columns)
                {
                    var note=new Rect(r.x+44,r.y+334,344,169);
                    Card(note,3);Round(note,Cream,4);
                    Tape(new Vector2(note.center.x,note.y),-4);
                    Write(new Rect(note.x+20,note.y+14,219,36),"Письмо от Яры",21,Pen,fontDisplay);
                    Badge(new Vector2(note.x+276,note.y+32),Sticker.Carbon);
                    Badge(new Vector2(note.x+314,note.y+32),Sticker.Thread);
                    Write(new Rect(note.x+19,note.y+51,308,105),
                        "Попробуй обе наклейки на Гофре.\nКогда удар собьёт последний щит,\nКопирка оставит на враге Сгиб.\nУдарь по нему другим героем, и Нить\nдаст владельцу наклеек +1 силы.",15,Pen);
                }
            }
            if(deletePrompt)
            {
                Round(new Rect(0,0,W,H),new Color(.045f,.09f,.09f,.60f),0);
                Card(Dialog);
                Write(new Rect(Dialog.x+24,Dialog.y+12,444,36),"Удалить фигурку?",24,Ink,fontDisplay);
                Write(new Rect(Dialog.x+24,Dialog.y+47,444,30),SelectedPiece.Name,18,Pen,fontStrong);
                Write(new Rect(Dialog.x+24,Dialog.y+75,444,55),
                    SelectedPiece.InSquad?"Фигурка исчезнет из блокнота и отряда.\nВернуть её не получится.":"Фигурка исчезнет из блокнота навсегда.",17,Ink);
                Button(CancelDelete,"Отмена",true);
                Button(ConfirmDelete,"");
                Write(ConfirmDelete,"Удалить",17,Berry,fontStrong,true);
            }
        }

        void DrawThumbnail(int index)
        {
            int number=firstRow*Columns+index;
            var item=entries[number];
            bool current=number==selected;
            var row=BookRow(index);
            var shadow=row;shadow.y+=3;
            Round(shadow,new Color(.15f,.14f,.34f,.23f),5);
            if(!deletePrompt&&Focused(row))Round(Pad(row,4),Pen,6);
            else if(!deletePrompt&&row.Contains(cursor))Round(Pad(row,2),BlueInk,6);
            Round(row,current?Gold:PrintPaper,4);
            var image=new Rect(row.x+5,row.y+5,row.width-10,71);
            Round(Pad(image,1),current?Pen:Soft,1);
            if(prints[index])GUI.DrawTexture(image,prints[index],ScaleMode.ScaleAndCrop);
            else if(item.LegacyHero)Write(image,item.Scheme.Title,14,Pen,fontStrong,true);
            Write(new Rect(row.x+2,row.y+76,row.width-4,25),item.Name,14,Pen,fontStrong,true);
            if(chapter!=null&&item.Number>0)
            {
                string label="№ "+item.Number;
                float width=label.Length*8+9;
                var tag=new Rect(image.xMax-width,image.y,width,21);
                Round(tag,Pen,4);
                Write(tag,label,13,PrintPaper,fontStrong,true);
            }
            if(item.InSquad)
            {
                var tag=new Rect(image.x-1,image.y+46,78,25);
                Round(tag,Pen,5);
                Write(tag,"В отряде",13,PrintPaper,fontStrong,true);
            }
            if(current)
            {
                var p=image.position+new Vector2(11,11);
                Dot(p,11,Gold);
                Line(p+new Vector2(-5,0),p+new Vector2(-1,4),3,Pen);
                Line(p+new Vector2(-1,4),p+new Vector2(6,-4),3,Pen);
            }
        }

        string measuredName,firstLine,secondLine;
        void DrawName(Rect bounds,string name)
        {
            // Measure only on selection changes, keeping long names out of the photo.
            if(name!=measuredName)
            {
                measuredName=name;
                firstLine=name;
                secondLine=null;
                var style=new GUIStyle {font=fontDisplay,fontSize=18,richText=false};
                caption.text=name;
                if(style.CalcSize(caption).x>bounds.width-3)
                {
                    int take=style.GetCursorStringIndex(new Rect(0,0,10000,40),caption,new Vector2(bounds.width-10,10));
                    take=Mathf.Clamp(take,1,name.Length);
                    int space=name.LastIndexOf(' ',take-1);
                    if(space>take/2)take=space;
                    if(char.IsHighSurrogate(name[take-1]))take--;
                    firstLine=name.Substring(0,take);
                    secondLine=name.Substring(take).TrimStart();
                }
            }
            if(secondLine==null){Write(bounds,firstLine,28,Pen,fontDisplay,true);return;}
            bounds.height=26;
            bounds.y-=4;
            Write(bounds,firstLine,18,Pen,fontDisplay,true);
            bounds.y+=24;
            Write(bounds,secondLine,18,Pen,fontDisplay,true);
        }

        void DrawPrint(SavedOrigami item)
        {
            float x=RightPage,y=Spread.y;
            float t=reduceJournalMotion?1:Mathf.Clamp01((Time.unscaledTime-selectedAt)/.15f);
            DrawName(new Rect(x+24,y+23,332,47),item.Name);
            var frame=new Rect(x+47,y+80+8*(1-t)*(1-t),286,185);
            var matrix=GUI.matrix;
            RotateUI(2,frame.center);
            Card(frame,3);Round(frame,PrintPaper,3);
            var photo=new Rect(frame.x+9,frame.y+9,268,151);
            Round(Pad(photo,1),Pen,1);
            if(portraitTexture)GUI.DrawTexture(photo,portraitTexture);
            else Write(photo,item.LegacyHero?"Старая партия\nОткрой лист через «Изменить»":"Снимок недоступен",16,Cream,fontStrong,true);
            Tape(new Vector2(frame.center.x,frame.y),-6);
            GUI.matrix=matrix;

            var hero=item.Hero;
            string state=hero==null?item.Scheme.Title:!hero.Alive?"Смята":hero.active?"В отряде":"В резерве";
            int hp=hero?.max??DiceBook.Health[(int)item.Scheme.Kind];
            string health=hero==null?hp.ToString():hero.hp+"/"+hp;
            Write(new Rect(x,y+273,198,30),"Здоровье  "+health,18,Pen,fontStrong);
            Write(new Rect(x+207,y+273,173,30),state,18,Pen,fontStrong);
            string moves=hero==null?DiceBook.Get(DiceBook.Lessons[(int)item.Scheme.Kind][0]).Name:
                string.Join(", ",hero.kit.FindAll(p=>p.slot>=0).ConvertAll(p=>p.Card.Name));
            Write(new Rect(x,y+302,380,26),"Приёмы   "+moves,15,Pen);
            string paper=PaperRules.Name(item.Stock)+(item.Stock==PaperStock.Corrugated?"   ·   +2 щита в начале боя":"");
            Write(new Rect(x,y+329,380,27),"Бумага   "+paper,16,Pen);
            string names=item.Stickers==Journey.Pair?"Копирка + Красная нить":PaperRules.Name(item.Stickers);
            Write(new Rect(x,y+356,380,27),names+"    "+PaperRules.Cost(item.Stickers)+" / "+PaperRules.Capacity,16,BlueInk,fontStrong);
            string decor=item.Drawn?"Рисунок":"";
            if(item.Foil)decor+=(decor.Length>0?" и ":"")+"стикер Origami";
            if(item.Eyes||item.Mouth)decor+=(decor.Length>0?", ":"")+"лицо";
            Write(new Rect(x,y+384,380,25),decor.Length==0?"Украшений нет":decor+"   ·   без бонуса",15,Pen);
            var same=chapter?.party.Find(f=>f.kind==item.Scheme.Kind);
            bool swap=hero==null&&same!=null;
            bool preserve=swap&&NeedsOldSheet(item);
            bool canToggle=hero==null?!preserve:chapter.Edit&&hero.Alive&&(hero.active?chapter.Active>1:chapter.Active<3);
            string tip=preserve?"Сначала сохрани старый рисунок через «Изменить».":swap?"Заменит работу «"+same.Name+"». Опыт и раны останутся.":
                hero==null?"":!hero.Alive?"Поможет отдых или письмо.":!canToggle?
                hero.active?"В отряде должен остаться хотя бы один герой.":"Сначала освободи место в отряде.":
                item.Scheme.Title+"   ·   ур. "+hero.level+"   ·   опыт "+hero.xp;
            Write(new Rect(x,y+409,380,27),tip,14,Pen);
            Button(EditButton,"Изменить",true,true,18);
            string squad=swap?"Выбрать фигурку":item.InSquad?chapter==null?"Убрать из отряда":"В резерв":"Добавить в отряд";
            Button(SquadButton,squad,false,canToggle,17);
            if(hero!=null)
            {
                Write(Trash,item.Number>0?"Работа № "+item.Number:"Прежняя партия",16,BlueInk,fontStrong,true);
                return;
            }
            Button(Trash,"");
            var bin=Trash.center+Vector2.left*48;
            Round(new Rect(bin.x-8,bin.y-5,16,16),Berry,3);
            Line(bin+new Vector2(-10,-8),bin+new Vector2(10,-8),3,Berry);
            Line(bin+new Vector2(-4,-11),bin+new Vector2(4,-11),3,Berry);
            for(int i=-1;i<=1;i+=2)
                Line(bin+new Vector2(i*3,-2),bin+new Vector2(i*3,8),2,Cream);
            Write(new Rect(Trash.x+40,Trash.y,99,Trash.height),"Удалить",17,Berry,fontStrong,true);
        }
    }
}
