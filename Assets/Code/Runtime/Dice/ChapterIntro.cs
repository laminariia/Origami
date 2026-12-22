using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        const float ImpactAt=33, LeafAt=47.26f, IntroEnd=48;
        const string GentleKey="Origami.Intro.Gentle";
        string introMarker;
        bool introActive, introFailed, introStarted, liftingLeaf, skipIntro, gentle;
        VideoPlayer introPlayer;
        AudioSource[] introTracks;
        GameObject introDesk;
        float introTime, introDeadline, invitationAt;
        double introStart, introWallStart;
        Rect SkipRect=>new Rect(Viewport.x+32,Viewport.y+24,296,58);
        Rect MotionRect=>new Rect(Viewport.xMax-303,Viewport.y+24,271,58);
        bool HasChapterFiles=>run!=null || previousRun!=null || file?.Notice!=null || previousFile?.Notice!=null;

        System.Collections.IEnumerator OpenRoom()
        {
            yield return LoadRoom();
            ShowOpening();
        }

        void ShowOpening()
        {
            if (HasChapterFiles)
            {
                if (!music.isPlaying) music.Play();
                string warning=file?.Notice??previousFile?.Notice;
                if (warning!=null) Say(warning);
            }
            else if (File.Exists(introMarker)) InviteToDesk();
            else BeginIntro();
        }

        void BeginIntro()
        {
            music.Stop();
            pressed=default;
            padSpot=-1;
            spots.Clear();
            inviting=false;
            introActive=true;
            introFailed=introStarted=liftingLeaf=skipIntro=false;
            introTime=0;
        }

        AudioSource IntroTrack(string name,bool muted)
        {
            var track=gameObject.AddComponent<AudioSource>();
            track.playOnAwake=false;
            track.mute=muted;
            track.clip=Resources.Load<AudioClip>("Intro/"+name);
            if (!track.clip || !track.clip.LoadAudioData())
                IntroError(introPlayer,"Не удалось загрузить Intro/"+name);
            return track;
        }

        void PrepareIntro()
        {
            string path=Path.Combine(Application.streamingAssetsPath,"OnOneMap.mp4");
            if (!File.Exists(path)) { IntroError(null,"Нет файла "+path); return; }
            introPlayer=gameObject.AddComponent<VideoPlayer>();
            introPlayer.playOnAwake=false;
            introPlayer.source=VideoSource.Url;
            introPlayer.renderMode=VideoRenderMode.APIOnly;
            introPlayer.audioOutputMode=VideoAudioOutputMode.None;
            introPlayer.timeReference=VideoTimeReference.ExternalTime;
            introPlayer.skipOnDrop=true;
            introPlayer.errorReceived+=IntroError;
            introPlayer.url=path;
            introTracks=new[]{IntroTrack("Score",music.mute),IntroTrack("Foley",quiet),IntroTrack("Voices",quiet)};
            introDeadline=Time.realtimeSinceStartup+12;
            if (!introFailed) introPlayer.Prepare();
        }

        void IntroError(VideoPlayer player,string error)
        {
            Debug.LogWarning("OnOneMap: "+error);
            introFailed=true;
        }

        void SetGentle(bool value)
        {
            gentle=value;
            PlayerPrefs.SetInt(GentleKey,value?1:0);
        }

        void TickIntro()
        {
            var pad=Gamepad.current;
            var touch=Touchscreen.current?.primaryTouch;
            bool tap=touch?.press.wasPressedThisFrame==true;
            if (introFailed) { EndIntro(false); return; }
            if (skipIntro || Keyboard.current?.escapeKey.wasPressedThisFrame==true || pad?.buttonEast.wasPressedThisFrame==true ||
                pad?.startButton.wasPressedThisFrame==true || pad?.buttonSouth.wasPressedThisFrame==true ||
                tap && SkipRect.Contains(MousePoint(touch.position.ReadValue())))
            {
                EndIntro(true);
                return;
            }
            if (Keyboard.current?.mKey.wasPressedThisFrame==true || pad?.buttonNorth.wasPressedThisFrame==true ||
                tap && introTime<4.2f && MotionRect.Contains(MousePoint(touch.position.ReadValue()))) SetGentle(!gentle);
            if (!introPlayer) { PrepareIntro(); return; }
            if (!introStarted)
            {
                if (Time.realtimeSinceStartup>introDeadline)
                {
                    IntroError(introPlayer,"Подготовка видео или звука заняла больше 12 секунд.");
                    return;
                }
                if (!introPlayer.isPrepared) return;
                foreach (var track in introTracks)
                    if (track.clip.loadState!=AudioDataLoadState.Loaded) return;
                introStarted=true;
                introStart=AudioSettings.dspTime;
                introWallStart=Time.unscaledTimeAsDouble;
                introPlayer.externalReferenceTime=0;
                introPlayer.Play();
                // One DSP origin for dialogue, score, foley and the hand-off to the room.
                if (introStart>0)
                {
                    introStart+=.12;
                    foreach (var track in introTracks) track.PlayScheduled(introStart);
                    music.PlayScheduled(introStart+LeafAt);
                }
            }
            // With audio disabled the DSP clock can stay at zero.
            introTime=Mathf.Max(0,(float)(introStart>0?AudioSettings.dspTime-introStart:Time.unscaledTimeAsDouble-introWallStart));
            if (!liftingLeaf)
            {
                if (introTime-introPlayer.time>2 || introTime>2 && !introPlayer.texture)
                {
                    IntroError(introPlayer,"Декодер остановился на "+introPlayer.time.ToString("F2")+" с.");
                    return;
                }
                introPlayer.externalReferenceTime=Math.Min(introTime,LeafAt);
                if (introTime>=LeafAt)
                {
                    liftingLeaf=true;
                    introPlayer.Pause();
                    if (introStart<=0) music.Play();
                }
            }
            if (liftingLeaf) UpdateStage();
            if (introTime>=IntroEnd) EndIntro(true);
        }

        void ReleaseIntro()
        {
            if (introPlayer)
            {
                introPlayer.errorReceived-=IntroError;
                introPlayer.Stop();
                Destroy(introPlayer);
                introPlayer=null;
            }
            if (introTracks==null) return;
            if (introStarted && introStart>0 && AudioSettings.dspTime<introStart+LeafAt) music.Stop();
            foreach (var track in introTracks)
                if (track) { track.Stop(); Destroy(track); }
            introTracks=null;
        }

        void EndIntro(bool watched)
        {
            ReleaseIntro();
            introActive=false;
            liftingLeaf=false;
            if (watched && !introFailed)
            {
                try { File.WriteAllText(introMarker,"1"); }
                catch(Exception e) when (e is IOException || e is UnauthorizedAccessException)
                { Debug.LogWarning(e.Message); }
            }
            InviteToDesk();
        }

        void InviteToDesk()
        {
            if (!music.isPlaying) music.Play();
            inviting=true;
            invitationAt=-1;
            pressed=default;
            padSpot=-1;
            spots.Clear();
            if (roomVisible) UpdateStage();
        }

        // The new campaign doesn't exist until the player names their first figurine.
        void ShowIntroDesk()
        {
            bool visible=title && (inviting || liftingLeaf);
            if (!visible)
            {
                if (introDesk && introDesk.activeSelf) introDesk.SetActive(false);
                return;
            }
            if (!introDesk)
            {
                var art=Resources.Load<GameObject>("Intro/OnDesk");
                if (art)
                {
                    // The FBX was exported from the Blender camera set, looking down +Y.
                    introDesk=Instantiate(art,Vector3.zero,Quaternion.Euler(0,180,0),Route.parent);
                    ApplyCityPaper(introDesk);
                }
            }
            if (introDesk && !introDesk.activeSelf) introDesk.SetActive(true);
            var look=seatedView.LookOffset*.64f;
            lens.transform.SetPositionAndRotation(PlayEye,Quaternion.Euler(30-look.y,look.x,0));
            float aspect=lens.aspect;
            float halfWidth=Mathf.Clamp(Mathf.Tan(29.5f*Mathf.Deg2Rad)*aspect,1.095f,1.22f);
            var shot=Matrix4x4.Perspective(2*Mathf.Atan(halfWidth/aspect)*Mathf.Rad2Deg,aspect,lens.nearClipPlane,lens.farClipPlane);
            shot.m12=-Mathf.Lerp(.09f,.15f,Mathf.InverseLerp(2,2.4f,aspect));
            lens.projectionMatrix=shot;
        }

        void DrawIntro()
        {
            var screen=Viewport;
            var frame=introPlayer ? introPlayer.texture : null;
            if (liftingLeaf)
            {
                float t=Mathf.InverseLerp(LeafAt,IntroEnd,introTime);
                var sheet=Offset(screen,0,Mathf.SmoothStep(0,screen.height+40,t));
                Box(Offset(sheet,0,-18),Fade(Ink,.16f));
                Box(Offset(sheet,0,-7),Fade(Ink,.28f));
                if (frame) GUI.DrawTexture(sheet,frame,ScaleMode.ScaleAndCrop,false);
                else Box(sheet,Comic.Lime);
                return;
            }
            Box(screen,Ink);
            if (frame)
            {
                var matrix=GUI.matrix;
                Pivot(screen.center,0,Mathf.Min(screen.width/1440,screen.height/810));
                var picture=new Rect(0,45,1440,810);
                float zoom=gentle ? 0 : .053f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(30,31.61f,introTime))*
                    (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(31.62f,31.83f,introTime)));
                GUI.DrawTextureWithTexCoords(picture,frame,new Rect(zoom,zoom,1-zoom*2,1-zoom*2),false);
                DrawDialogue(introTime);
                GUI.matrix=matrix;
            }
            var skip=SkipRect;
            Comic.Plate(skip,Ink,3);
            Label(skip,"Esc  ·  Пропустить",24,Cream,strong);
            if (introTime<4.2f)
            {
                Comic.Plate(MotionRect,gentle?Comic.Lime:Ink,3);
                Label(MotionRect,"M  ·  Без рывков",23,gentle?Ink:Cream,strong);
            }
        }

        void DrawDialogue(float t)
        {
            if (t>=ImpactAt && t<43)
            {
                var matrix=GUI.matrix;
                if (t<34.8f)
                {
                    if (t<33.7f)
                    {
                        var boom=new Rect(649,136,575,324);
                        Pivot(boom.center,-8,gentle?1:Comic.Pop(t-ImpactAt+.04f));
                        Comic.Paint(Offset(boom,8,12),Comic.Mark.Burst,Ink);
                        Comic.Paint(boom,Comic.Mark.Burst,Gold);
                        Label(boom,"БУМ!",94,Ink,display);
                        GUI.matrix=matrix;
                    }
                    if (t>=33.32f)
                    {
                        var titleRect=new Rect(552,588,829,122);
                        Pivot(titleRect.center,-3,gentle?1:Comic.Pop(t-33.30f));
                        Comic.Paint(Offset(titleRect,8,11),Comic.Mark.Banner,Comic.Pink);
                        Comic.Plate(titleRect,Ink,4,Comic.Mark.Banner);
                        Label(new Rect(605,605,724,83),"КОРОЛЕВА ОБЕСЦЕНИВАТЕЛЬНИЦА",41,Gold,display);
                    }
                }
                else if (t>=37.83f && t<38.5f || t>=42.1f)
                {
                    bool crush=t<38.5f;
                    var shout=new Rect(928,crush?509:532,427,211);
                    Pivot(shout.center,crush?-6:5,gentle?1:Comic.Pop(t-(crush?37.83f:42.1f)+.05f));
                    Comic.Paint(Offset(Grow(shout,9),9,12),Comic.Mark.Burst,Ink);
                    Comic.Paint(shout,Comic.Mark.Burst,Gold);
                    Label(shout,crush?"СМЯТЬ!":"СТРАЖА!",43,Ink,display);
                }
                else
                {
                    bool first=t<38.5f;
                    var bubble=new Rect(673,first?144:t<39.14f?496:177,708,244);
                    Pivot(bubble.center,first?-2:2,gentle?1:Comic.Pop(t-(first?34.8f:38.5f)+.05f));
                    Comic.Plate(new Rect(606,bubble.y+133,158,80),Cream,4,Comic.Mark.Tail);
                    Comic.Paint(Offset(bubble,9,10),Comic.Mark.Cut,Comic.Pink);
                    Comic.Plate(bubble,Cream,5);
                    Label(new Rect(707,bubble.y+32,635,108),
                        first?"Указ первый! Все бесполезные\nбумажки —":"А без моста как доберёшься,\nПэпер?",34,Ink,strong);
                    Label(new Rect(721,bubble.y+136,595,77),first?"СМЯТЬ!":"СТРАЖА!",50,Red,display);
                }
                GUI.matrix=matrix;
                return;
            }
            string text=t switch
            {
                >=4.3f and <8.5f=>"Пэпер:  Вот наш двор. Ребята… А вот папино окно.",
                >=8.6f and <12.7f=>"Пэпер:  А мы с мамой теперь… во-он где.",
                >=12.85f and <17.1f=>"Мама:  Пэпер, солнышко, как у тебя там с коробками?",
                >=17.15f and <20.1f=>"Пэпер:  Мам, смотри! Мы опять все рядом!",
                >=20.8f and <24.1f=>"Мама:  Хватит играть! Убери эти бесполезные бумажки.",
                >=24.1f and <26=>"Мама:  Разбери хоть одну коробку!",
                >=26.5f and <28.95f=>"Пэпер:  Я с самой важной начала…",
                >=43 and <47.1f=>"Пэпер:  А прыгать вы не запретили, Ваше Величество.",
                _=>null
            };
            if (text==null) return;
            var caption=new Rect(158,726,1124,80);
            Box(caption,Fade(Ink,.94f),9);
            Label(Grow(caption,-12),text,33,Cream,strong);
        }

        void DrawInvitation()
        {
            var screen=Viewport;
            var desk=new Rect(68,screen.yMax-164,501,108);
            var card=new Rect(494,369,687,201);
            var matrix=GUI.matrix;
            Pivot(card.center,1.5f);
            Comic.Plate(new Rect(card.x+13,card.yMax-18,98,52),Cream,4,Comic.Mark.Tail);
            Comic.Plate(card,Cream,4,Comic.Mark.Sheet);
            Label(new Rect(527,390,602,59),"Сложим Лягушку!",43,Red,strong,TextAnchor.MiddleLeft);
            Label(new Rect(527,451,604,96),"Покажем ей, на что способны\n«бесполезные бумажки»!",34,Ink,strong,TextAnchor.MiddleLeft);
            GUI.matrix=matrix;

            if (invitationAt<0) invitationAt=ViewTime;
            float age=gentle?2:ViewTime-invitationAt;
            float offset=age<.25f?Mathf.SmoothStep(-104,0,age/.25f):
                age<.35f?Mathf.SmoothStep(0,20,(age-.25f)/.1f):
                age<.5f?Mathf.SmoothStep(20,0,(age-.35f)/.15f):
                age<1.1f?7*(1-Mathf.Cos((age-.5f)*2*Mathf.PI/.3f)):0;
            var arrow=new Rect(desk.center.x-10-offset*.68f,desk.y-121+offset*.73f,195,102);
            Pivot(arrow.center,144);
            Comic.Paint(Offset(Grow(arrow,11),3,-12),Comic.Mark.Arrow,Comic.Lime);
            Comic.Paint(Grow(arrow,9),Comic.Mark.Arrow,Ink);
            Comic.Paint(Grow(arrow,4),Comic.Mark.Arrow,Cream);
            Comic.Paint(Grow(arrow,-4),Comic.Mark.Arrow,Ink);
            for (int i=0;i<8;i++)
                for(int j=0;j<3;j++)
                    Marker(new Vector2(arrow.x+24+16*i,arrow.y+39+12*j),3.7f,Cream);
            GUI.matrix=matrix;

            Add(desk,Cmd.Desk);
            Pivot(desk.center,-2);
            bool hover=desk.Contains(pointer);
            var plate=Offset(desk,0,pressed.cmd==Cmd.Desk?4:hover?-4:0);
            Comic.Paint(Offset(plate,5,11),Comic.Mark.Sheet,Ink);
            Comic.Plate(plate,hover?Gold:Comic.Lime,5,Comic.Mark.Sheet);
            Comic.Paint(new Rect(plate.x+58,plate.y+26,65,57),Comic.Mark.Crane,Ink);
            Label(new Rect(plate.x+132,plate.y+12,337,84),"МАСТЕРСКАЯ",36,Ink,display);
            GUI.matrix=matrix;
            Button(new Rect(screen.xMax-423,screen.y+31,222,62),"Настройки",Cmd.Settings,size:24);
            Button(new Rect(screen.xMax-183,screen.y+31,150,62),"Выйти",Cmd.Quit,size:24);
            Button(new Rect(screen.x+32,screen.y+31,212,62),"Esc · В меню",Cmd.Title,size:22);
        }
    }
}
