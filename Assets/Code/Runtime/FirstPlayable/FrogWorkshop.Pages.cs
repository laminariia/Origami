using UnityEngine;
using DiceBook=Origami.Core.Dice.Book;
using Origami.Core.Dice;

namespace Origami.Runtime.FirstPlayable
{
    public sealed partial class FrogWorkshop
    {
        static readonly Color Pen=Comic.Ink,BlueInk=new Color32(30,75,93,255);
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
                Comic.Paint(new Rect(r.xMax-82,r.y-24,98,68),Comic.Mark.Burst,Ink);
                Comic.Paint(new Rect(r.xMax-75,r.y-18,83,56),Comic.Mark.Burst,Gold);
                Comic.Journal(new Rect(r.x+28,r.y+20,36,36));
                Write(new Rect(r.x+76,r.y+14,390,48),firstOrigami?"Новая фигурка":"Сохранить оригами",27,Pen,fontDisplay);
                Write(new Rect(r.x+30,r.y+62,450,33),firstOrigami?active.Title+"   ·   Как зовут фигурку?":"Название фигурки",17,Pen,fontStrong);
                Comic.Paint(Pad(NameBox,Focused(NameBox)?4:2),Comic.Mark.Sheet,Focused(NameBox)?Ink:Gray);
                Comic.Paint(NameBox,Comic.Mark.Sheet,PrintPaper);
                if(firstOrigami)
                {
                    Write(new Rect(r.x+30,r.y+154,450,28),"От 1 до 12 знаков, хотя бы одна буква.",16,ValidHeroName?BlueInk:Berry);
                    if(!saveFailed)Write(new Rect(r.x+30,r.y+180,450,28),"Буквы А–Я и A–Z, цифры, пробел и дефис.",16,ValidHeroName?BlueInk:Berry);
                }
                else Write(new Rect(r.x+30,r.y+159,450,30),"«Отмена» сохранит фигурку как «"+originalName+"».",16,BlueInk);
                string action=chapter==null?firstOrigami?"Добавить в отряд":"ОК":
                    !NewMember?"В коллекцию":chapter.Active>=3?"В резерв":"Добавить в отряд";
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

        Rect Browse(int direction)=>new Rect(Spread.x+(direction<0?43:337),Spread.y+543,51,42);

        void DrawNotebook()
        {
            var r=Spread;
            var item=SelectedPiece;
            var accent=item==null?Comic.Mint:Comic.Accent(item.Scheme.Kind);
            float age=reduceJournalMotion?1:Time.unscaledTime-selectedAt;
            var m=GUI.matrix;
            Round(new Rect(0,0,W,H),Ink,0);
            Comic.Paint(new Rect(0,0,W*.50f,H*.82f),Comic.Mark.Halftone,Comic.Alpha(Comic.Grape,.31f));
            var field=new Rect(r.x+349,-H*.08f,W-r.x-225,H*1.18f);
            Comic.Paint(Comic.Move(field,-19,4),Comic.Mark.Slash,Comic.Pink);
            Comic.Paint(field,Comic.Mark.Slash,accent);
            Comic.Paint(new Rect(r.x+456,0,660,605),Comic.Mark.Halftone,Comic.Alpha(Ink,.29f));
            Comic.Paint(new Rect(W-300,H-243,404,256),Comic.Mark.Speed,Comic.Alpha(Ink,.24f));
            var header=new Rect(r.x+16,r.y+4,408,67);
            Comic.Paint(Comic.Move(header,-7,-5),Comic.Mark.Banner,Comic.Pink);
            Comic.Paint(header,Comic.Mark.Banner,Cream);
            Comic.Turn(header.center,-2.5f);
            Write(new Rect(header.x+19,header.y,321,67),"МОИ ОРИГАМИ",34,Ink,fontDisplay,true);
            GUI.matrix=m;
            var number=new Rect(r.x+340,r.y-4,83,79);
            Comic.Plate(number,accent,3,Comic.Mark.Badge);
            Write(number,entries.Count.ToString("00"),28,Ink,fontDisplay,true);

            if(entries.Count==0)
            {
                Write(new Rect(r.x+42,r.y+180,362,59),"Здесь пока пусто",27,Cream,fontDisplay,true);
                Write(new Rect(r.x+36,r.y+239,374,88),firstOrigami?"Сложи фигурку и нажми\n«Дать имя».":"Сложи фигурку и нажми\n«Сохранить оригами».",19,Cream,fontStrong,true);
                var frame=new Rect(r.x+537,r.y+143,310,284);
                Comic.Paint(frame,Comic.Mark.Burst,Ink);
                Comic.Paint(Pad(frame,-15),Comic.Mark.Burst,Cream);
                GUI.DrawTexture(Pad(frame,-85),templatesIcon,ScaleMode.ScaleToFit);
            }
            else
            {
                for(int i=0;i<prints.Length&&firstRow*Columns+i<entries.Count;i++)
                    if(firstRow*Columns+i!=selected)DrawThumbnail(i);
                int local=selected-firstRow*Columns;
                if(local>=0&&local<prints.Length)DrawThumbnail(local);
                if(MaxFirst>0)
                {
                    var track=new Rect(Rail.center.x-3,Rail.y,6,Rail.height);
                    Comic.Paint(track,Comic.Mark.Cut,Gray);
                    Comic.Paint(new Rect(track.x-1,track.y+(track.height-ThumbHeight)*firstRow/MaxFirst,8,ThumbHeight),Comic.Mark.Cut,accent);
                }
                if(entries.Count>1)
                {
                    for(int i=-1;i<=1;i+=2)
                    {
                        var arrow=Browse(i);
                        bool hot=!deletePrompt&&arrow.Contains(cursor);
                        Comic.Arrow(Pad(arrow,hot?0:-4),i<0?180:0,hot?Gold:accent);
                    }
                    Write(new Rect(r.x+105,r.y+542,221,43),$"{selected+1}   /   {entries.Count}",21,Cream,fontStrong,true);
                }
                DrawPrint(item,accent,age);
                if(chapter?.HasTurtle==true&&entries.Count<=2*Columns)
                {
                    var note=new Rect(r.x+38,r.y+332,352,174);
                    Comic.Plate(note,Cream,3,Comic.Mark.Sheet);
                    Comic.Paint(new Rect(note.x-4,note.y-5,212,44),Comic.Mark.Banner,Gold);
                    Write(new Rect(note.x+16,note.y-5,181,44),"Письмо от Яры",20,Ink,fontDisplay);
                    Badge(new Vector2(note.x+275,note.y+24),Sticker.Carbon);
                    Badge(new Vector2(note.x+316,note.y+24),Sticker.Thread);
                    Write(new Rect(note.x+15,note.y+46,325,113),
                        "Попробуй обе наклейки на Гофре.\nКогда удар собьёт последний щит,\nКопирка оставит на враге Сгиб.\nУдарь по нему другим героем, и Нить\nдаст владельцу наклеек +1 силы.",15,Ink);
                }
            }
            Button(CloseBook,"В мастерскую",false,true,17);
            if(missingWorks>0)Write(new Rect(r.x+24,r.y+582,383,32),$"Недоступно листов: {missingWorks}",15,Gold,fontStrong,true);
            if(deletePrompt)
            {
                Round(new Rect(0,0,W,H),Comic.Alpha(Ink,.78f),0);
                Card(Dialog);
                Write(new Rect(Dialog.x+24,Dialog.y+12,444,36),"Удалить фигурку?",24,Ink,fontDisplay);
                Write(new Rect(Dialog.x+24,Dialog.y+47,444,30),SelectedPiece.Name,18,Pen,fontStrong);
                Write(new Rect(Dialog.x+24,Dialog.y+75,444,55),
                    SelectedPiece.InSquad?"Фигурка исчезнет из коллекции и отряда.\nВернуть её не получится.":"Фигурка исчезнет из коллекции навсегда.",17,Ink);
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
            var accent=Comic.Accent(item.Scheme.Kind);
            bool hot=!deletePrompt&&row.Contains(cursor);
            var m=GUI.matrix;
            float age=hoverFX.Age(row,hot);
            float pop=reduceJournalMotion?1:Comic.Pop(age+.042f);
            Comic.Turn(row.center,current?-3:hot?3:0,(current||hot?1.035f:1)*pop);
            if(current||hot)
            {
                Comic.Paint(Comic.Move(Pad(row,4),4,2),Comic.Mark.Cut,Comic.Pink);
                Comic.Paint(Pad(row,3),Comic.Mark.Cut,Cream);
            }
            Comic.Paint(row,Comic.Mark.Cut,current||hot?accent:Comic.Steel);
            Comic.Paint(Pad(row,-4),Comic.Mark.Halftone,Comic.Alpha(Ink,.46f));
            var frame=new Rect(row.x+7,row.y+2,row.width-14,73);
            var image=item.LegacyHero?HeroPortrait?.Invoke(item.Scheme.Kind):prints[index];
            if(image)
            {
                if(item.HasCutout||item.LegacyHero)Comic.Cutout(Pad(frame,hot||current?10:4),image);
                else GUI.DrawTexture(Pad(frame,-3),image,ScaleMode.ScaleAndCrop);
            }
            else Write(frame,item.Scheme.Title,14,Cream,fontStrong,true);
            var name=new Rect(row.x-1,row.y+73,row.width+2,29);
            Comic.Paint(name,Comic.Mark.Banner,Ink);
            Write(Pad(name,-4),item.Name,14,Cream,fontStrong,true);
            if(item.InSquad||item.Hero!=null)
            {
                var tag=new Rect(row.x-3,row.y-2,42,25);
                Comic.Plate(tag,item.InSquad?Gold:Cream,1.7f,Comic.Mark.Cut);
                Write(tag,item.Hero==null?"★":"ур."+item.Hero.level,14,Ink,fontStrong,true);
            }
            if(item.Number>0)
            {
                var numberTag=new Rect(row.xMax-36,row.y,34,21);
                Comic.Paint(numberTag,Comic.Mark.Cut,Ink);
                Write(numberTag,"№"+item.Number,13,Cream,fontStrong,true);
            }
            if(current)Comic.Arrow(new Rect(row.xMax-21,row.y+37,32,24),176,Gold);
            GUI.matrix=m;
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
                var style=new GUIStyle {font=fontStrong,fontSize=18,richText=false};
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
            if(secondLine==null){Write(bounds,firstLine,32,Pen,fontDisplay,true);return;}
            bounds.height=26;
            bounds.y-=4;
            Write(bounds,firstLine,18,Pen,fontDisplay,true);
            bounds.y+=24;
            Write(bounds,secondLine,18,Pen,fontDisplay,true);
        }

        void DrawPrint(SavedOrigami item,Color accent,float age)
        {
            float x=RightPage-34,y=Spread.y;
            var hero=item.Hero;
            string state=hero==null?(item.InSquad?"В отряде":"Свободная работа"):
                !hero.Alive?"Смята":hero.active?"В отряде":"В резерве";
            int hp=hero?.max??DiceBook.Health[(int)item.Scheme.Kind];
            var m=GUI.matrix;
            float enter=Ease(age/.25f);
            float drift=reduceJournalMotion?0:Mathf.Sin((Time.unscaledTime-selectedAt)*1.95f);
            var frame=new Rect(x+180+(1-enter)*104,y+10+drift*4,332,322);
            if(enter<1)
            {
                var streak=new Rect(frame.x-133,frame.y+92,530,133);
                Comic.Paint(streak,Comic.Mark.Speed,Comic.Alpha(Ink,1-enter));
                Comic.Paint(Comic.Move(streak,19,-9),Comic.Mark.Speed,Comic.Alpha(Cream,1-enter));
            }
            Comic.Turn(frame.center,-3*drift+13*(1-enter),.82f+.18f*Comic.Pop(age+.02f));
            Comic.Paint(Pad(frame,42),Comic.Mark.Burst,Comic.Alpha(Ink,.92f));
            Comic.Paint(Pad(frame,23),Comic.Mark.Burst,Cream);
            Comic.Paint(Pad(frame,12),Comic.Mark.Burst,Comic.Pink);
            Comic.Paint(Pad(frame,-5),Comic.Mark.Burst,Comic.Alpha(Ink,.93f));
            Comic.Paint(Pad(frame,-30),Comic.Mark.Halftone,Comic.Alpha(accent,.63f));
            var image=ProfileImage;
            if(image)Comic.Cutout(Pad(frame,18),image);
            else if(portraitTexture)
            {
                var photo=new Rect(frame.x+18,frame.y+76,295,166);
                Comic.Plate(Pad(photo,9),Cream);
                GUI.DrawTexture(photo,portraitTexture);
            }
            else Write(new Rect(frame.x+53,frame.y+105,221,92),item.LegacyHero?
                "Прежняя партия\nОткрой лист через «Изменить»":"Снимок недоступен",15,Cream,fontStrong,true);
            GUI.matrix=m;
            var star=new Rect(frame.xMax-42,frame.y+12,49,60);
            Comic.Paint(star,Comic.Mark.Spark,Cream);
            Comic.Paint(Comic.Move(Pad(star,-8),-17,39),Comic.Mark.Spark,Ink);

            var title=new Rect(x-22-(1-enter)*34,y+10,305,61);
            Comic.Turn(title.center,-3);
            Comic.Paint(Comic.Move(title,5,6),Comic.Mark.Banner,Comic.Pink);
            Comic.Plate(title,Cream,3,Comic.Mark.Banner);
            DrawName(new Rect(title.x+15,title.y+6,title.width-30,50),item.Name);
            GUI.matrix=m;
            var kind=new Rect(x-3,y+76,231,31);
            Comic.Plate(kind,Ink,1.5f);
            Write(Pad(kind,-3),item.Scheme.Title+"  /  "+state,16,Cream,fontStrong,true);
            var level=new Rect(x-7,y+112,193,54);
            Comic.Turn(level.center,-2,Comic.Pop(age+.062f));
            Comic.Paint(Comic.Move(level,4,3),Comic.Mark.Banner,Ink);
            Comic.Paint(level,Comic.Mark.Banner,Cream);
            Comic.Paint(new Rect(level.x+7,level.y+5,84,48),Comic.Mark.Halftone,Comic.Alpha(Ink,.21f));
            if(hero!=null)
            {
                Write(new Rect(x+6,level.y+9,76,37),"УР.",24,Ink,fontDisplay,true);
                Write(new Rect(x+76,level.y-10,90,74),hero.level.ToString("00"),50,Ink,fontDisplay,true);
            }
            else Write(level,"Без героя",19,Ink,fontDisplay,true);
            GUI.matrix=m;

            void Meter(float top,string label,string value,float progress,Color color)
            {
                var r=new Rect(x-10+(top>200?6:0),y+top,218,58);
                Comic.Turn(r.center,-1.7f);
                Comic.Plate(r,Ink,2);
                Write(new Rect(r.x+11,r.y+3,100,29),label,16,color,fontStrong);
                Write(new Rect(r.x+106,r.y+2,101,31),value,19,Cream,fontStrong,true);
                Comic.Gauge(new Rect(r.x+11,r.y+34,196,16),progress*enter,color);
                GUI.matrix=m;
            }
            Meter(171,"Здоровье",(hero?.hp??hp)+" / "+hp,(hero?.hp??hp)/(float)hp,Comic.Mint);
            if(hero!=null)Meter(237,"Опыт",hero.Next==0?"Макс.":hero.xp+" / "+hero.Next,
                hero.Next==0?1:hero.xp/(float)hero.Next,Comic.Sun);
            else Meter(237,"Сгибы",item.Scheme.Folds.Count.ToString(),1,Comic.Sun);

            string moves=hero==null?DiceBook.Get(DiceBook.Lessons[(int)item.Scheme.Kind][0]).Name:
                string.Join(", ",hero.kit.FindAll(p=>p.slot>=0).ConvertAll(p=>p.Card.Name));
            string paper=PaperRules.Name(item.Stock)+(item.Stock==PaperStock.Corrugated?"   +2 щита":"");
            string names=item.Stickers==Journey.Pair?"Копирка + Красная нить":PaperRules.Name(item.Stickers);
            string decor=item.Drawn?"Рисунок":"";
            if(item.Foil)decor+=(decor.Length>0?" и ":"")+"стикер Origami";
            if(item.Eyes||item.Mouth)decor+=(decor.Length>0?", ":"")+"лицо";
            var details=new Rect(x-14,y+305,471,103);
            Comic.Panel(details,Cream,2.4f);
            var skill=new Rect(x-18,y+299,475,36);
            Comic.Paint(skill,Comic.Mark.Banner,Ink);
            Write(new Rect(x,y+301,84,30),"ПРИЁМЫ",15,accent,fontStrong);
            Write(new Rect(x+88,y+300,345,31),moves.Length==0?"Нет в снаряжении":moves,17,Cream,fontStrong);
            Write(new Rect(x,y+334,267,24),paper,16,Ink,fontStrong);
            Write(new Rect(x+265,y+334,178,24),hero==null?"Работа № "+item.Number:item.Scheme.StepCount,15,BlueInk,fontStrong,true);
            Write(new Rect(x,y+357,269,23),names,16,Ink,fontStrong);
            int cost=PaperRules.Cost(item.Stickers);
            Write(new Rect(x+267,y+355,78,26),cost+" / "+PaperRules.Capacity,16,Ink,fontStrong,true);
            for(int i=0;i<PaperRules.Capacity;i++)
            {
                var strip=new Rect(x+348+i*26,y+361,21,15);
                Comic.Paint(strip,Comic.Mark.Slash,Ink);
                Comic.Paint(Pad(strip,-2),Comic.Mark.Slash,i<cost?Comic.Mint:Soft);
            }
            Write(new Rect(x,y+380,442,24),decor.Length==0?"Украшений нет":decor+"   ·   без бонуса",15,Gray);
            var same=chapter?.party.Find(f=>f.kind==item.Scheme.Kind);
            bool swap=hero==null&&same!=null;
            bool preserve=swap&&NeedsOldSheet(item);
            bool canToggle=hero==null?!preserve:chapter.Edit&&hero.Alive&&(hero.active?chapter.Active>1:chapter.Active<3);
            string tip=preserve?"Сначала сохрани старый рисунок через «Изменить».":swap?"Заменит работу «"+same.Name+"». Опыт и раны останутся.":
                hero==null?"":!hero.Alive?"Поможет отдых или письмо.":!canToggle?
                hero.active?"В отряде должен остаться хотя бы один герой.":"Сначала освободи место в отряде.":
                "";
            if(tip.Length>0)Write(new Rect(x-22,y+413,493,29),tip,15,Pen,fontStrong,true);
            Button(EditButton,"Изменить",true,true,18);
            string squad=swap?"Выбрать фигурку":item.InSquad?chapter==null?"Убрать из отряда":"В резерв":"Добавить в отряд";
            Button(SquadButton,squad,false,canToggle,17);
            if(hero!=null)
            {
                Comic.Plate(Trash,Ink,2);
                Write(Trash,item.Number>0?"Работа № "+item.Number:"Прежняя партия",16,Cream,fontStrong,true);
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
