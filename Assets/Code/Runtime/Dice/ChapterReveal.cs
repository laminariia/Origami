using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        GameObject levelStage;
        Transform levelModel;
        Figure levelHero;
        bool levelFolded;

        void UpdateLevel()
        {
            if (!ShowingLevel)
            {
                if (!levelStage) return;
                levelStage.SetActive(false);
                Destroy(levelStage);
                levelStage=null;
                levelModel=null;
                levelHero=null;
                return;
            }

            SetStage(false);
            if (!levelStage)
            {
                levelStage=Instantiate(Resources.Load<GameObject>("City/Stage/Piazza"),transform);
                ApplyCityPaper(levelStage);
                var light=new GameObject("Свет награды").AddComponent<Light>();
                light.transform.SetParent(levelStage.transform,false);
                light.transform.rotation=Quaternion.Euler(48,35,0);
                light.type=LightType.Directional;
                light.color=new Color(1,.94f,.84f);
                light.intensity=1.12f;
                light.shadows=LightShadows.Soft;
            }

            var hero=openings[openingIndex].actor;
            if (hero!=levelHero)
            {
                if (levelModel)
                {
                    levelModel.gameObject.SetActive(false);
                    Destroy(levelModel.gameObject);
                }
                levelHero=hero;
                var prefab=Resources.Load<GameObject>("City/Cast/"+hero.kind);
                var model=Instantiate(prefab,levelStage.transform);
                ApplyCityPaper(model);
                levelFolded=DressFolded(hero.kind,model)!=null;
                levelModel=model.transform;
                var lit=new MaterialPropertyBlock();
                lit.SetFloat("_Lift",.16f);
                foreach(var mesh in model.GetComponentsInChildren<MeshRenderer>()) mesh.SetPropertyBlock(lit);
            }

            float age=ViewTime-openedAt;
            if(levelSound && age>=.21f)
            {
                Sound(Cue.Level);
                levelSound=false;
            }
            float turn=Mathf.SmoothStep(0,1,age/.48f);
            float spring=Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/.48f));
            var angle=Quaternion.Euler(21,0,0);
            lens.ResetProjectionMatrix();
            lens.orthographic=true;
            lens.orthographicSize=Screen.height/Scale/560f;
            lens.transform.SetPositionAndRotation(new Vector3(0,levelFolded?.20f:.72f,0)-angle*Vector3.forward*8,angle);
            levelModel.SetPositionAndRotation(new Vector3(-1.16f,spring*.14f,0),
                Quaternion.Euler(0,Mathf.Lerp(119,158,turn)+Mathf.Sin(age*1.6f)*5,0));
            levelModel.localScale=Vector3.one*(.84f+.16f*turn+.082f*spring);
        }

        void DrawLevel()
        {
            var (hero,level,piece)=openings[openingIndex];
            var card=piece.Card;
            float age=ViewTime-openedAt;
            float rise=Mathf.SmoothStep(0,1,age/.36f);
            float open=Mathf.SmoothStep(0,1,(age-.21f)/.34f);
            var dye=Dye[(int)hero.kind];
            var banner=new Rect(92,53,606,116);
            var accent=Comic.Accent(hero.kind);
            Comic.Paint(Offset(banner,8,7),Comic.Mark.Banner,accent);
            Comic.Plate(banner,Ink,4,Comic.Mark.Banner);
            Comic.Paint(new Rect(121,64,158,95),Comic.Mark.Halftone,Fade(accent,.54f));
            Label(new Rect(92,56,606,60),hero.Name,44,Cream,display);
            Label(new Rect(222,115,202,41),"Уровень "+(level-1),27,Cream,strong);
            Comic.Arrow(new Rect(429,118,48,33),-6,accent);
            for(int i=0;i<5;i++)
            {
                float phase=age*3.4f+1.6f*i;
                float size=(24+9*Mathf.Sin(phase))*rise;
                var r=new Rect(i%2==0?92:664,217+109*i+13*Mathf.Sin(phase),size,size*1.35f);
                Comic.Paint(Offset(r,3,4),Comic.Mark.Spark,Ink);
                Comic.Paint(r,Comic.Mark.Spark,i%2==0?Gold:Cream);
            }
            Label(new Rect(478,104+(1-rise)*23,63,59),level.ToString(),42,Gold,display);

            var caption=new Rect(132,741,526,89);
            Panel(caption,Cream);
            Comic.Paint(new Rect(193,751,32,28),Comic.Mark.Heart,Comic.Coral);
            Label(new Rect(228,746,381,39),"+3 к максимуму здоровья",25,dye,strong);
            Label(new Rect(135,785,520,35),"Здоровье полностью восстановлено",20,Ink,regular);

            var paper=new Rect(764,53,584,777);
            Panel(paper,Cream);
            Fibres(paper);
            Headline(new Rect(790,74,528,75),"Новый приём",42,accent);
            var face=new Rect(826,card.Size==2?181:228,460,card.Size==2?342:248);
            CardFace(face,card);
            if (open<1)
            {
                float width=face.width*.5f*(1-open);
                Box(new Rect(face.x-1,face.y-1,width+1,face.height+6),Paper);
                Box(new Rect(face.xMax-width,face.y-1,width+1,face.height+6),Paper);
                Line(new Vector2(face.x+width,face.y),new Vector2(face.x+width,face.yMax),3,Gold);
                Line(new Vector2(face.xMax-width,face.y),new Vector2(face.xMax-width,face.yMax),3,Gold);
            }
            string rule=card.Need==Need.Any && card.Charge==0?"Любая грань":card.Rule;
            Label(new Rect(794,539,524,40),rule+"   ·   "+card.Target+"   ·   "+
                (card.Size==2?"2 места":"1 место"),21,Ink,strong);
            Label(new Rect(794,593,524,64),piece.slot<0?"В рюкзаке. Наденьте в мастерской.":"Уже в снаряжении",23,dye,strong);
            Button(new Rect(862,690,388,68),openingIndex+1<openingCount?"Дальше":"Продолжить",Cmd.Level,size:25);
            if (openingCount>1)
                Label(new Rect(798,771,516,38),(openingIndex+1)+" из "+openingCount,19,Slate,strong);
        }
    }
}
