using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Tool=Origami.Runtime.FirstPlayable.PaperInk.Tool;

namespace Origami.Runtime.FirstPlayable
{
    public sealed partial class FrogWorkshop
    {
        WorkshopText words;
        Texture2D sheetArt,pinArt,pointArt,medalArt,certificateArt,ticketArt;
        GUIStyle noteType;
        readonly GUIContent measure=new GUIContent();
        readonly List<string> noteLines=new();
        string noteText,noteHeading;
        Rect noteTarget;
        float noteAt,noteEnd,noteWidth;
        int noteStep=-1;
        Lesson noteLesson;
        bool saveReminder;
        public string ContextNote=>noteText!=null&&Time.unscaledTime<noteEnd?noteText:null;

        void PrepareNotes()
        {
            words=WorkshopText.Load();
            sheetArt=Resources.Load<Texture2D>("WorkshopNote");
            pinArt=Resources.Load<Texture2D>("WorkshopPin");
            pointArt=Resources.Load<Texture2D>("WorkshopPointer");
            medalArt=Resources.Load<Texture2D>("WorkshopRosette");
            certificateArt=Resources.Load<Texture2D>("WorkshopCertificate");
            ticketArt=Resources.Load<Texture2D>("WorkshopTicket");
        }

        // Resolve once per frame after input. Layout and time never participate in picking.
        void UpdateNotes()
        {
            if(naming||journal||ClaimOpen||leaving||helpOpen||confirmRestart||PresentationBusy||
                snapping||orbiting||Turning||noticeUntil>Time.unscaledTime||Toast!=null)
            {noteText=null;return;}
            if(dragging)
            {
                if(PullHint==null||Cue==Lesson.None){noteText=null;return;}
                SetNote(pull,default,hintUntil,true);
                return;
            }
            if(RetryPiece)
            {
                SetNote("Нажми «Повторить», чтобы вернуться в игру.",SaveButton,float.PositiveInfinity,false);
                return;
            }
            if(editing!=null){noteText=null;return;}
            if(firstOrigami&&Finished&&menu==Menu.None&&tool==Tool.Fold&&!stickerDrag)
            {
                string note=FoldingTurtle?"Дай черепахе имя и добавь её в отряд.":FoldingFrog?
                    "Дай лягушке имя и добавь её в отряд.":"Дай фигурке имя и добавь её в отряд.";
                if(chapter!=null&&!NewMember)note="Дай имя и сохрани ещё одну работу в блокнот.";
                else if(chapter?.Active>=3)note="В отряде трое. Дай имя и отправь фигурку в резерв.";
                SetNote(note,
                    SaveButton,float.PositiveInfinity,false);
                return;
            }
            if(Cue==Lesson.None)
            {
                if(saveReminder&&Finished&&menu==Menu.None&&tool==Tool.Fold&&!stickerDrag)
                {
                    SetNote(words.save,SaveButton,Time.unscaledTime+7,true);
                    if(Time.unscaledTime>=noteEnd)saveReminder=false;
                }
                else if(hovered&&tool==Tool.Fold&&!stickerDrag&&menu==Menu.None&&Time.unscaledTime<hoverUntil)
                    SetNote(hoverTip,default,hoverUntil,true);
                else noteText=null;
                return;
            }
            // Wait for pen-up before suggesting that the player put the tool away.
            if(drawing&&strokeLesson!=Cue)return;
            if(NeedsTool&&tool==Tool.Fold&&IsViewMoving){noteText=null;return;}
            var text=Hint(out var target);
            SetNote(text,target,firstOrigami&&!Finished?float.PositiveInfinity:Time.unscaledTime+7,false);
        }

        void SetNote(string text,Rect target,float until,bool brief)
        {
            noteTarget=target;
            if(noteText==text&&noteStep==step&&noteLesson==Cue)return;
            noteText=text;
            noteStep=step;
            noteLesson=Cue;
            noteAt=Time.unscaledTime;
            noteEnd=until;
            noteHeading=brief?null:!started?words.workshop:
                tool!=Tool.Fold?Tools[(int)tool]:menu!=Menu.None?words.workshop:
                Finished?sequence is PaperSequence?active.Title+" готов!":words.finished.Replace("{title}",active.Title):
                (!FoldingFrog?active.Title+"   ":"")+(step+1)+" / "+sequence.Count+"   "+partition.Step.Name;
            noteLines.Clear();
        }

        // Resolve the target from the live controls so closing a menu never strands a lesson.
        string Hint(out Rect target)
        {
            target=Templates;
            if(!started)
            {
                if(menu!=Menu.Templates)return words.chooseTemplate;
                target=Entry(0);return inventory.Available.Count>1?"Выбери схему для нового листа.":words.chooseFrog;
            }
            if(paletteOpen)
            {
                target=wheelTouched?PaletteConfirm:Circle;
                return wheelTouched?words.applyColor:words.chooseColor;
            }
            if(menu==Menu.Templates){target=Entry(0);return words.restart;}
            bool decorating=Cue==Lesson.Paper||Cue==Lesson.Sticker;
            if(menu==Menu.Supplies&&(!decorating||tool!=Tool.Fold))
            {
                target=default;
                return stickers?words.stickerFree:words.decorate;
            }
            int slot=Cue switch {Lesson.Marker=>0,Lesson.Pencil=>1,Lesson.Eraser=>2,_=>-1};
            if(tool!=Tool.Fold)
            {
                if(slot<0||tool!=slots[slot]){target=CloseTool;return words.returnTool;}
                if(!sizeChosen){target=SizeDot(1);return words.thickness;}
                if(tool!=Tool.Eraser&&!colorChosen){target=PaintButton;return words.palette;}
            }
            else if(slot>=0)
            {
                target=ToolTarget(slots[slot]);
                if(target.width==0||target.xMin<0||target.xMax>W||target.yMin<0||target.yMax>H)
                {
                    target=default;
                    return words.zoomOut;
                }
                return slot==0?words.marker:slot==1?words.pencil:words.eraser;
            }
            if(Cue==Lesson.Flip){target=Turn;return words.flip;}
            if(Cue==Lesson.Front||reversed&&!Finished)
            {
                target=Turn;
                return reversed?words.flipBack:words.flipAgain;
            }
            if(Cue==Lesson.Eyes){target=Choice(0);return words.eyes;}
            if(Cue==Lesson.Mouth){target=Choice(1);return words.mouth;}
            if(decorating&&!stickerDrag)
            {
                target=Supplies;
                if(menu!=Menu.Supplies)return words.openSupplies;
                if(Cue==Lesson.Paper)
                {
                    if(stickers){target=Tab(0);return words.openPaper;}
                    target=AlbumSupplies?SupplyRow(0):Tile(0);return words.paper;
                }
                if(!stickers){target=Tab(1);return words.openStickers;}
                if(listOffset>68){target=ListArea;return words.scrollSticker;}
                target=AlbumSupplies?SupplyRow(0):Tile(0);return words.placeSticker;
            }
            target=default;
            if(!Finished)
            {
                return wrongWay?words.wrongWay:partition.Step.Instruction;
            }
            return Cue switch {
                Lesson.Sticker=>words.dropSticker,
                Lesson.Marker=>words.drawMarker,
                Lesson.Pencil=>words.drawPencil,
                Lesson.Eraser=>words.rub,
                _=>words.jump
            };
        }


        void SetType(Font font,int size)
        {
            noteType??=new GUIStyle(GUI.skin.label) {
                padding=new RectOffset(),alignment=TextAnchor.MiddleCenter,
                clipping=TextClipping.Clip,wordWrap=false,richText=false
            };
            noteType.font=font;
            noteType.fontSize=size;
        }

        // Measure the actual project font. Even a name with no spaces breaks at
        // text elements, never inside a surrogate pair or a combining sequence.
        void WrapNote(List<string> lines,string text,float width,Font font,int size)
        {
            SetType(font,size);
            lines.Clear();
            foreach(var paragraph in text.Replace("\r","").Split('\n'))
            {
                if(paragraph.Length==0){lines.Add("");continue;}
                var at=StringInfo.ParseCombiningCharacters(paragraph);
                int Index(int n)=>n==at.Length?paragraph.Length:at[n];
                for(int start=0;start<at.Length;)
                {
                    int fit=start+1,limit=Mathf.Min(at.Length,start+128);
                    while(fit<limit)
                    {
                        int n=(fit+limit+1)/2;
                        measure.text=paragraph.Substring(at[start],Index(n)-at[start]);
                        if(noteType.CalcSize(measure).x<=width-4)fit=n;
                        else limit=n-1;
                    }
                    if(fit<at.Length&&!char.IsWhiteSpace(paragraph[at[fit]]))
                        for(int i=fit-1;i>start;i--)
                            if(char.IsWhiteSpace(paragraph[at[i]])){fit=i;break;}
                    lines.Add(paragraph.Substring(at[start],Index(fit)-at[start]));
                    start=fit;
                    while(start<at.Length&&char.IsWhiteSpace(paragraph[at[start]]))start++;
                }
            }
        }

        void WrapBalanced(List<string> lines,string text,float width,Font font,int size)
        {
            SetType(font,size);
            float best=width;
            for(int i=1;i<text.Length-1;i++)
            {
                if(text[i]!=' ')continue;
                measure.text=text.Substring(0,i);
                float left=noteType.CalcSize(measure).x;
                measure.text=text.Substring(i+1);
                float right=noteType.CalcSize(measure).x;
                if(Mathf.Max(left,right)>=best)continue;
                best=Mathf.Max(left,right);
                lines.Clear();
                lines.Add(text.Substring(0,i));
                lines.Add(text.Substring(i+1));
            }
        }

        void Letter(Rect r,string value,Font font,int size,Color color)
        {
            SetType(font,size);
            noteType.normal.textColor=color;
            measure.text=value;
            GUI.Label(r,measure,noteType);
        }

        // Nine slices retain the torn ends, fold and shadow at every note height.
        void PaperNote(Rect r,bool ruled=true)
        {
            var outer=Pad(r,10);
            float cap=Mathf.Min(42,outer.height*.43f);
            for(int j=0;j<3;j++)
            for(int i=0;i<3;i++)
            {
                float x=i==0?0:i==1?56:outer.width-56;
                float y=j==0?0:j==1?cap:outer.height-cap;
                var area=new Rect(outer.x+x,outer.y+y,i==1?outer.width-112:56,j==1?outer.height-2*cap:cap);
                float u=i==0?0:i==1?56:464;
                float v=j==0?82:j==1?42:0;
                // IMGUI snaps individual draws independently at fractional scales.
                if(i==1){area.x-=1/Scale;area.width+=2/Scale;}
                if(j==1){area.y-=1/Scale;area.height+=2/Scale;}
                GUI.DrawTextureWithTexCoords(area,sheetArt,new Rect(u/520,v/124,(i==1?408f:56f)/520,(j==1?40f:42f)/124));
            }
            if(ruled)
                for(float y=r.y+40;y<r.yMax-10;y+=25)
                    Round(new Rect(r.x+9,y,r.width-44,1),new Color(.19f,.44f,.56f,.16f),0);
            GUI.DrawTexture(new Rect(r.x+8,r.y-17,41,49),pinArt);
        }

        static float Ease(float t)=>1-Mathf.Pow(1-Mathf.Clamp01(t),3);

        void DrawNotes()
        {
            bool toast=Toast!=null;
            string body=toast?Toast:ContextNote;
            if(body==null)return;
            bool small=toast||noteHeading==null;
            float age=Time.unscaledTime-(toast?toastAt:noteAt);
            float enter=Ease(age/(toast?.24f:.17f));
            float fade=Mathf.Clamp01(((toast?toastUntil:noteEnd)-Time.unscaledTime)/.15f);
            var prior=GUI.color;
            GUI.color*=new Color(1,1,1,Mathf.Min(enter,fade));
            float width=small&&!toast&&body!=words.save?336:Mathf.Min(504,W-572);
            if(!toast&&(noteLines.Count==0||noteWidth!=width))
            {
                noteWidth=width;
                Font face=small?fontStrong:fontText;
                WrapNote(noteLines,body,width-88,face,18);
                if(noteLines.Count==2)
                    WrapBalanced(noteLines,body,width-88,face,18);
            }
            int count=toast?1:noteLines.Count;
            float height=(small?32:59)+count*25;
            var r=new Rect((W-width)/2,height>105?17:23,width,height);
            if(!toast&&body==hoverTip)
            {
                r.x=Mathf.Clamp(cursor.x-width/2,16,W-width-16);
                r.y=Mathf.Clamp(cursor.y-height-32,26,H-height-18);
            }
            if(!reduceJournalMotion)r.y-=8*(1-enter)+5*(1-fade);
            PaperNote(r);
            Rect line=new Rect(r.x+47,r.y+12,width-88,31);
            if(!small)
            {
                Write(line,noteHeading,20,Pen,fontDisplay,true);
                line.y+=27;
            }
            if(toast)Write(line,body,18,Ink,fontStrong,true);
            else for(int i=0;i<count;i++)
            {
                Letter(line,noteLines[i],small?fontStrong:fontText,18,Ink);
                line.y+=25;
            }
            if(!toast&&noteTarget.width>0)PaperPointer(noteTarget);
            GUI.color=prior;
        }

        void PaperPointer(Rect target)
        {
            // Keep the entire hit area exposed. Adjacent controls use a small
            // underline, and the 3D tools use a marker above the projected tip.
            if(target==Choice(1)||target==Tab(0)||target==Tab(1)||target==SizeDot(1))
            {
                Round(new Rect(target.x+10,target.yMax+2,target.width-20,4),Berry,2);
                return;
            }
            bool fromBottom=target.width==28&&Cue!=Lesson.Eraser;
            bool fromTop=target==SaveButton||target==CloseTool||target.width==28;
            bool left=target.center.x<W*.5f;
            var center=fromTop?new Vector2(target.center.x,fromBottom?target.yMax+16:target.y-16):
                new Vector2(left?target.xMax+20:target.xMin-20,target.center.y);
            center.x=Mathf.Clamp(center.x,20,W-20);
            center.y=Mathf.Clamp(center.y,20,H-20);
            var old=GUI.matrix;
            RotateUI(fromBottom?-90:fromTop?90:left?180:0,center);
            GUI.DrawTexture(new Rect(center.x-18,center.y-14,36,28),pointArt);
            GUI.matrix=old;
        }

        void DrawHelpNote()
        {
            var r=new Rect((W-642)/2,(H-392)/2,642,392);
            PaperNote(r,false);
            Write(new Rect(r.x+55,r.y+17,540,42),words.helpTitle,25,Pen,fontDisplay);
            var help=!FoldingFrog||editing!=null?WorkshopText.TurtleHelp:words.help;
            for(int i=0;i<help.Length;i++)
            {
                float y=r.y+62+i*30;
                Round(new Rect(r.x+36,y+28,574,1),new Color(.19f,.44f,.56f,.22f),0);
                Write(new Rect(r.x+49,y,565,30),help[i],17,Ink);
            }
            Write(new Rect(r.x+49,r.yMax-51,553,32),words.dismissHelp,16,Plum,fontStrong);
        }
    }
}
