using System;
using System.Collections.Generic;
using Origami.Core.Dice;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        static readonly Rect[] Cuts = {
            new Rect(14,22,385,344), new Rect(417,78,392,283), new Rect(820,16,425,361),
            new Rect(18,386,359,398), new Rect(400,454,427,280), new Rect(875,400,324,380),
            new Rect(12,811,399,410), new Rect(423,757,411,484), new Rect(834,805,407,424)
        };
        readonly Sprite[] sprites = new Sprite[9];
        SpriteRenderer scenery;
        Sprite portrait;
        GameObject piazza;
        Shader paperShader;
        readonly Dictionary<string,Material> cityPaper = new Dictionary<string,Material>();
        readonly Transform[] actors = new Transform[6];
        readonly Vector3[] bases = new Vector3[6];
        readonly Rect[] units = new Rect[6];
        readonly float[] emphasis = new float[6];
        readonly Vector4[] footprints = new Vector4[6];
        Material pagePaper;
        MeshRenderer[] skyline;
        MeshRenderer stageSheet;
        MaterialPropertyBlock floorInk;
        UniversalAdditionalCameraData artCamera;
        Battle staged;
        bool cityArc;
        float viewTime = .2f, viewAmount = .085f;
        float StageOpen { get; set; }
        float focusSide,soloFocal=1480;

        static Sprite Cut(Texture2D texture, Rect rect)
        {
            return Sprite.Create(texture,rect,Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        }

        void BuildStage()
        {
            MakePlates();
            var backdrop = new GameObject("Бумажная долина");
            backdrop.transform.SetParent(transform,false);
            scenery = backdrop.AddComponent<SpriteRenderer>();
            scenery.sprite = Cut(valley,new Rect(0,0,valley.width,valley.height));
            for (int i=0; i<Cuts.Length; i++)
            {
                var r = Cuts[i];
                float ratio = cast.width / 1254f;
                sprites[i] = Cut(cast,new Rect(Mathf.Round(r.x*ratio),Mathf.Round((1254-r.yMax)*ratio),
                    Mathf.Round(r.width*ratio),Mathf.Round(r.height*ratio)));
            }
            cityArc = Array.IndexOf(Environment.GetCommandLineArgs(), "-cityArc") >= 0;
            artCamera = lens.GetUniversalAdditionalCameraData();
            spotlight = new MaterialPropertyBlock();
            artCamera.antialiasingQuality = AntialiasingQuality.High;
            paperShader = Resources.Load<Shader>("City/Stage/CityPaper");
            InitSound();
            UpdateStage();
        }

        void ApplyCityPaper(GameObject model)
        {
            foreach (var mesh in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var slots = mesh.sharedMaterials;
                for (int i=0; i<slots.Length; i++)
                {
                    if (!slots[i]) continue;
                    string name = slots[i].name;
                    if (!name.StartsWith("City_",StringComparison.Ordinal) || name.Length<11) continue;
                    if (!cityPaper.TryGetValue(name,out var mat))
                    {
                        if (!ColorUtility.TryParseHtmlString("#"+name.Substring(5,6),out var color)) continue;
                        mat = new Material(paperShader) { name=name, color=color };
                        cityPaper.Add(name,mat);
                    }
                    slots[i]=mat;
                }
                mesh.sharedMaterials=slots;
            }
        }

        void RefreshFrog()
        {
            if (portrait) Destroy(portrait);
            portrait=madeFrog?Cut(madeFrog,new Rect(0,0,madeFrog.width,madeFrog.height)):null;
            staged=null;
        }

        void SetStage(bool enabled)
        {
            scenery.enabled=enabled && !InFight;
            if (piazza) piazza.SetActive(enabled && InFight);
        }

        GameObject CastModel(Kind kind,Transform parent,out Action<float> folded)
        {
            GameObject model;
            if(kind==Kind.Helper)
            {
                model=new GameObject(Book.Names[(int)kind]);
                model.transform.SetParent(parent,false);
            }
            else
            {
                string asset=kind==Kind.Pin?"Clip":kind.ToString();
                model=Instantiate(Resources.Load<GameObject>("City/Cast/"+asset),parent);
                ApplyCityPaper(model);
            }
            folded=DressFolded(kind,model);
            return model;
        }

        void SetCast()
        {
            if (!piazza)
            {
                piazza = Instantiate(Resources.Load<GameObject>("City/Stage/Piazza"),transform);
                ApplyCityPaper(piazza);
                skyline = piazza.GetComponentsInChildren<MeshRenderer>(true);
                stageSheet = piazza.transform.Find("Page").GetComponent<MeshRenderer>();
                pagePaper = stageSheet.material;
                floorInk = new MaterialPropertyBlock();
                var light = new GameObject("Свет из окна").AddComponent<Light>();
                light.transform.SetParent(piazza.transform,false);
                light.transform.rotation = Quaternion.Euler(55,51,0);
                light.type = LightType.Directional;
                light.color = new Color(1,.956f,.88f);
                light.intensity = 1;
                light.shadows = LightShadows.Soft;
                light.shadowStrength = .7f;
                light.shadowBias = .045f;
                light.shadowNormalBias = .12f;
            }
            PreparePiazza();
            var size=stageSheet.transform.localScale;
            floorInk.SetVector("_Board",new Vector4(size.x,size.z,0,0));
            staged=Field;
            pressFrog=null;
            StageOpen=focusSide=0;
            int count=Math.Max(Field.heroes.Length,Field.foes.Length);
            for (int i=0; i<6; i++)
            {
                if (actors[i]) Destroy(actors[i].gameObject);
                if (rigs[i]!=null)
                {
                    Destroy(rigs[i].response.gameObject);
                    rigs[i]=null;
                }
                emphasis[i]=0;
                footprints[i]=Vector4.zero;
                bool foe=i>=3;
                var row=foe?Field.foes:Field.heroes;
                int j=i%3;
                if (j>=row.Length) continue;
                var kind=row[j].kind;
                var model=CastModel(kind,piazza.transform,out var folded);
                if (kind==Kind.Frog) pressFrog=folded;
                actors[i]=model.transform;
                BindMotion(i,model);
                float slot=j-(row.Length-1)*.5f;
                float x=count==1 ? (foe?.85f:-.85f) : slot*(foe?2.36f:1.84f);
                float depth=count==1?1.95f:2.46f;
                bases[i]=new Vector3(x,0,(foe?1:-1)*(depth-.17f*Mathf.Abs(slot)));
            }
        }

        Rect UnitRect(bool foe,int index,int count) => units[(foe?3:0)+index];

        void FrameCast(int count,float heel)
        {
            bool open=focus>=0 || inspecting>=0 || Field.enemy && (aiMove.HasValue || actorFx>=3 && impact>0);
            float dt=FrameStep/Mathf.Max(.01f,viewTime);
            StageOpen=Mathf.MoveTowards(StageOpen,open?1:0,dt*(open?1:1.65f));
            float t=Mathf.SmoothStep(0,1,StageOpen);
            float side=inspecting>=0 ? inspecting-(Field.foes.Length-1)*.5f :
                focus>=0 ? focus-(Field.heroes.Length-1)*.5f : 0;
            focusSide=Mathf.MoveTowards(focusSide,side,dt*2);
            float pitch=(count==1?28:34)-t*3;
            float yaw=(count==1?-17:-5)+(cityArc?t*(-14+focusSide*10):0);
            float distance=(count==1?10:count==2?13.5f:14.8f)*(1-viewAmount*t);
            var rot=Quaternion.Euler(pitch,yaw,0);
            var pivot=new Vector3(t*focusSide*.16f,.33f,0);
            lens.transform.SetPositionAndRotation(pivot-rot*Vector3.forward*distance,rot);
            lens.orthographic=false;
            float focal=count==1?Mathf.Lerp(soloFocal,1480,t):1540;
            float left=float.MaxValue, right=float.MinValue, bottom=float.MinValue, top=float.MinValue;
            for (int i=0; i<6; i++)
            {
                if (i%3 >= (i<3?Field.heroes:Field.foes).Length) continue;
                var p=lens.transform.InverseTransformPoint(bases[i]);
                left=Mathf.Min(left,p.x/p.z);
                right=Mathf.Max(right,p.x/p.z);
                bottom=Mathf.Max(bottom,-p.y/p.z);
                if (i>=3)
                {
                    var head=lens.transform.InverseTransformPoint(bases[i]+Vector3.up*(1.35f*1.08f));
                    top=Mathf.Max(top,head.y/head.z);
                }
            }
            // Leave room between the expanded hint (177) and the enemy for the aim arrow.
            float baseline=628-heel;
            focal=Mathf.Min(focal,Mathf.Min(536/(right-left),(baseline-210)/(top+bottom)));
            float height=Screen.height/Scale;
            lens.fieldOfView=2*Mathf.Atan(height/(2*focal))*Mathf.Rad2Deg;
            var projection=Matrix4x4.Perspective(lens.fieldOfView,lens.aspect,lens.nearClipPlane,lens.farClipPlane);
            float cx=Mathf.Lerp(Width/2,389,t)-focal*(left+right)*.5f;
            float cy=baseline-focal*bottom;
            projection.m02=(Width-2*cx)*Scale/Screen.width;
            projection.m12=(2*cy-Height)*Scale/Screen.height;
            lens.projectionMatrix=projection;
        }

        void UpdateStage()
        {
            if (!lens || !lens.isActiveAndEnabled) return;
            if(photoCamera){TickPhoto();return;}
            if (madeFrog && !portrait) RefreshFrog();
            bool atTable=AtLake || title && tray;
            artCamera.renderPostProcessing=atTable || InFight || ShowingShop || ShowingLevel;
            artCamera.antialiasing=artCamera.renderPostProcessing ?
                AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None;
            if (roomVisible && AtLake && !InFight && !Awarded && unfolded>0)
            {
                unfolded=Mathf.MoveTowards(unfolded,0,FrameStep/.58f);
                if (unfolded>0) { OpenCity(); return; }
                if (ShowingLevel) OpenLevel();
            }
            UpdateLevel();
            if (!ShowingLevel) UpdateShop();
            ShowRoom(atTable && !ShowingShop && !ShowingLevel);
            if (!roomVisible && !Awarded) unfolded=0;
            if (ShowingShop || ShowingLevel) return;
            if (Awarded && unfolded>0)
            {
                piazza.SetActive(true);
                OpenCity();
                return;
            }
            if (roomVisible && !InFight)
            {
                if (landmarks) landmarks.gameObject.SetActive(true);
                SetStage(false);
                if(AtLake&&run.page==Page.Map)TickBoard();
                lean=Mathf.MoveTowards(lean,BoardZoom,FrameStep*3.1f);
                FrameBoard();
                ShowIntroDesk();
                return;
            }
            SetStage(true);
            if (!InFight)
            {
                lens.ResetProjectionMatrix();
                lens.orthographic=true;
                lens.orthographicSize=Screen.height/Scale*.005f;
                lens.transform.SetPositionAndRotation(new Vector3(0,0,-10),Quaternion.identity);
                float w=Screen.width/Scale, h=Screen.height/Scale;
                scenery.transform.localScale=Vector3.one*Mathf.Max(w/valley.width,h/valley.height)*1.015f;
                scenery.transform.position=new Vector3(0,0,3);
                return;
            }
            if (staged!=Field) SetCast();
            int count=Math.Max(Field.heroes.Length,Field.foes.Length);
            float heel=pressFrog==null ? 0 : count==1 ? 32 : 14;
            FrameCast(count,heel);
            if (roomVisible)
            {
                bool opening=unfolded<1;
                unfolded=Mathf.MoveTowards(unfolded,1,FrameStep/.97f);
                OpenCity();
                if (opening && unfolded==1 && !Field.Done) Sound(Cue.Roll);
            }
            int active = inspecting>=0 ? 3+inspecting :
                Field.enemy ? (aiMove.HasValue?3+aiMove.Value.Actor:impact>0?actorFx:-1) : focus;
            for (int i=0; i<6; i++)
            {
                bool foe=i>=3;
                var row=foe?Field.foes:Field.heroes;
                if (i%3>=row.Length) continue;
                var figure=row[i%3];
                float scale=foe?1.08f:.88f;
                var foot=MousePoint(lens.WorldToScreenPoint(piazza.transform.TransformPoint(bases[i])));
                var head=MousePoint(lens.WorldToScreenPoint(piazza.transform.TransformPoint(bases[i]+Vector3.up*1.35f*scale)));
                float clearance=(foe?.3f:.63f)*(head.y<foot.y?foot.y-head.y:0);
                float gap=Mathf.Min(65,clearance)+(figure.kind==Kind.Frog?heel:0);
                units[i]=new Rect(foot.x-90,head.y,180,foot.y-head.y+gap);
                emphasis[i]=Mathf.MoveTowards(emphasis[i],active==i?1:0,FrameStep*7);
                Pose(i,figure,scale);
            }
            floorInk.SetVectorArray("_Footprints",footprints);
            stageSheet.SetPropertyBlock(floorInk);
        }

        void OnDestroy()
        {
            ReleaseIntro();
            if (introDesk) Destroy(introDesk);
            EndPhoto();
            ClearSheet();
            if (pagePaper) Destroy(pagePaper);
            foreach(var sprite in sprites) if(sprite) Destroy(sprite);
            if (portrait) Destroy(portrait);
            ClearPortraits();
            if (scenery) Destroy(scenery.sprite);
            if (grain) Destroy(grain);
            if (glyphs) Destroy(glyphs);
            Comic.Clear();
            foreach (var material in cityPaper.Values) Destroy(material);
        }
    }
}
