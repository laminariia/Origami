using Fx = Origami.Runtime.Cue;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Origami.Runtime.FirstPlayable
{
    public sealed partial class FrogWorkshop
    {
        public const string FirstOrigamiId="first-origami";
        // The journal directory is the profile boundary, including previews and tests.
        string ClaimPath=>Path.Combine(JournalPath,FirstOrigamiId+".claimed");
        public bool AwardUnlocked {get;private set;}
        public bool ClaimOpen=>awardName!=null;
        public string AwardMessage=>ClaimOpen?words.greeting.Replace("{origamiName}",awardName):null;
        public string Toast=>Time.unscaledTime<toastUntil?words.earned:null;

        bool visitComplete,claimFailed,pressingClaim,draggingName;
        float awardAt,toastAt,toastUntil,ignoreClaimUntil,claimPress;
        string awardName;
        readonly List<string> nameLines=new(),greetingLines=new();
        int nameSize,firstNameLine;
        float dragNameFrom;
        Rect AwardCard=>new Rect((W-642)/2,(H-606)/2,642,606);
        Rect ClaimButton=>new Rect(W/2-193,AwardCard.yMax-106,386,64);
        Rect NameArea=>new Rect(AwardCard.x+54,AwardCard.y+357,534,claimFailed?99:132);
        int VisibleNameLines=>claimFailed?3:4;

        void RestoreAward()
        {
            awardName=null;
            toastUntil=0;
            AwardUnlocked=File.Exists(ClaimPath);
            if(AwardUnlocked||!Directory.Exists(JournalPath))return;
            try
            {
                // Older saves have no eligibility record. Never infer one from a
                // visit, the number of journal entries or the name of the frog.
                foreach(var piece in SavedOrigami.Load(JournalPath))
                    if(piece.PendingReward==FirstOrigamiId)
                    {
                        Cue=Lesson.None;
                        visitComplete=true;
                        ShowAward(piece.Name);
                        return;
                    }
            }
            catch(IOException e){JournalError(e);}
            catch(UnauthorizedAccessException e){JournalError(e);}
        }

        void ShowAward(string displayName)
        {
            awardName=displayName;
            nameLines.Clear();
            firstNameLine=0;
            awardAt=Time.unscaledTime;
            claimPress=0;
            claimFailed=pressingClaim=draggingName=false;
            pendingOverlayKey=KeyCode.None;
            overlayKeyFrame=Time.frameCount;
            menu=Menu.None;
            focus=ClaimButton;
            Hover(null);
            Sound(Fx.Level);
        }

        void ClaimAward()
        {
            if(!ClaimOpen||AwardUnlocked)return;
            try
            {
                // Exclusive creation is the commit. The marker is independent of
                // the numbered file, so even deleting the entire collection is safe.
                using(File.Open(ClaimPath,FileMode.CreateNew,FileAccess.Write,FileShare.None)){}
                toastAt=Time.unscaledTime;
                toastUntil=toastAt+3.1f;
                Sound(Fx.Equip);
            }
            catch(Exception e) when(e is IOException||e is UnauthorizedAccessException)
            {
                if(!File.Exists(ClaimPath))
                {
                    Debug.LogWarning("Коллекция: "+e.Message);
                    claimFailed=true;
                    Sound(Fx.Reject);
                    ScrollAward(0);
                    return;
                }
                // A concurrent claim already won. Close silently, with no second toast.
            }
            AwardUnlocked=true;
            awardName=null;
            pressingClaim=draggingName=false;
            pendingOverlayKey=KeyCode.None;
            ignoreClaimUntil=Time.unscaledTime+.36f;
            focus=started?SaveButton:Templates;
        }

        void ScrollAward(float ticks)
        {
            int last=Mathf.Max(0,nameLines.Count-VisibleNameLines);
            firstNameLine=Mathf.RoundToInt(Mathf.Clamp(firstNameLine-ticks,0,last));
        }

        void AwardPointer(Vector2 pos,bool pressed,bool down)
        {
            if(pressed)
            {
                pressingClaim=ClaimButton.Contains(pos);
                draggingName=NameArea.Contains(pos);
                dragNameFrom=pos.y;
            }
            if(draggingName&&Mathf.Abs(pos.y-dragNameFrom)>=22)
            {
                ScrollAward((pos.y-dragNameFrom)/26);
                dragNameFrom=pos.y;
            }
            if(down)return;
            bool confirm=pressingClaim&&ClaimButton.Contains(pos);
            pressingClaim=draggingName=false;
            if(confirm)ClaimAward();
        }

        void DrawAward()
        {
            float age=Time.unscaledTime-awardAt;
            var old=GUI.color;
            var r=AwardCard;
            float enter=Ease(age/.32f);
            Round(new Rect(0,0,W,H),new Color(.075f,.045f,.17f,.52f*enter),0);
            GUI.color=old*new Color(1,1,1,enter);
            if(!reduceJournalMotion)r.y+=10*(1-enter);
            Comic.Paint(Pad(r,29),Comic.Mark.Burst,Comic.Grape);
            Comic.Panel(r,Cream,4);

            float lift=Ease(age/.36f);
            var medal=new Rect(W/2-137,r.y+30,274,250);
            if(!reduceJournalMotion)medal.y-=12*(1-lift);
            Comic.Paint(Pad(medal,23),Comic.Mark.Burst,Ink);
            Comic.Paint(Pad(medal,13),Comic.Mark.Burst,Gold);
            GUI.DrawTexture(medal,medalArt,ScaleMode.ScaleToFit);
            SetType(fontDisplay,23);
            noteType.wordWrap=true;
            noteType.normal.textColor=new Color32(255,239,181,255);
            GUI.Label(new Rect(medal.center.x-70,medal.y+66,140,74),words.medal,noteType);
            noteType.wordWrap=false;

            // The final placeholder gets its own measured lines, always in plain text.
            if(greetingLines.Count==0)
            {
                string message=words.greeting.Replace("{origamiName}","").TrimEnd();
                WrapNote(greetingLines,message,r.width-100,fontStrong,22);
                if(greetingLines.Count==2)WrapBalanced(greetingLines,message,r.width-100,fontStrong,22);
            }
            for(int i=0;i<greetingLines.Count;i++)
                Letter(new Rect(r.x+50,r.y+288+31*i,r.width-100,32),greetingLines[i],fontStrong,22,Ink);
            if(nameLines.Count==0)
            {
                nameSize=26;
                WrapNote(nameLines,awardName,NameArea.width-20,fontDisplay,nameSize);
                if(nameLines.Count>4)
                {
                    nameSize=18;
                    WrapNote(nameLines,awardName,NameArea.width-20,fontDisplay,nameSize);
                }
            }
            var area=NameArea;
            area.y+=r.y-AwardCard.y;
            int visible=Mathf.Min(nameLines.Count,VisibleNameLines);
            float lineY=area.center.y-visible*16.5f-(visible<=2?14:0);
            for(int i=0;i<visible;i++)
            {
                float y=lineY+i*33;
                var line=nameLines[firstNameLine+i];
                SetType(fontDisplay,nameSize);
                measure.text=line;
                float length=visible>1?area.width:Mathf.Clamp(noteType.CalcSize(measure).x+82,268,area.width);
                Round(new Rect(area.center.x-length/2,y+33,length,1),new Color(.19f,.38f,.54f,.32f),0);
                Letter(new Rect(area.x+10,y,area.width-20,33),line,fontDisplay,nameSize,BlueInk);
            }
            if(visible<nameLines.Count)
            {
                var rail=new Rect(area.xMax+4,area.y,5,area.height);
                Round(rail,new Color(.13f,.19f,.35f,.2f),2);
                float thumb=Mathf.Max(14,area.height*visible/nameLines.Count);
                Round(new Rect(rail.x,rail.y+(area.height-thumb)*firstNameLine/(nameLines.Count-visible),5,thumb),BlueInk,2);
            }
            if(claimFailed)Letter(new Rect(r.x+31,r.y+458,r.width-62,36),words.claimFailed,fontStrong,15,Berry);

            float pressed=pressingClaim&&ClaimButton.Contains(cursor)?1:0;
            claimPress=Mathf.MoveTowards(claimPress,pressed,Time.unscaledDeltaTime/.15f);
            var button=ClaimButton;
            float scale=reduceJournalMotion?1:1-.04f*Ease(claimPress);
            button.size*=scale;
            button.center=ClaimButton.center;
            var hot=ClaimButton.Contains(cursor)&&!touchDevice;
            button=hoverFX.Button(button,true,true,hot,pressed>0,reduceJournalMotion);
            Comic.Arrow(new Rect(button.x+15,button.center.y-12,31,24),-7,Gold);
            Write(new Rect(button.x+49,button.y,button.width-90,button.height),words.claim,21,Pen,fontStrong,true);
            GUI.color=old;
        }
    }
}
