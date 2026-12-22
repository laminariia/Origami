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
            var prior=beforeGain[run.party.IndexOf(hero)];
            bool up=piece!=null;
            bool pending=hero.pendingXp>0;
            float age=ViewTime-openedAt;
            float open=Mathf.SmoothStep(0,1,(age-.15f)/.38f);
            var accent=Comic.Accent(hero.kind);
            var old=GUI.matrix;

            var banner=new Rect(68,56,618,118);
            Comic.Turn(banner.center,-3,Comic.Pop(age+.05f));
            Comic.Paint(Offset(banner,8,7),Comic.Mark.Banner,Comic.Pink);
            Comic.Plate(banner,Ink,5,Comic.Mark.Banner);
            Comic.Paint(new Rect(92,64,158,95),Comic.Mark.Halftone,Fade(accent,.54f));
            Label(new Rect(89,56,563,65),hero.Name,46,Cream,display);
            Label(new Rect(up?194:244,118,231,45),"Уровень "+(up?level-1:level),28,accent,strong);
            if(up)
            {
                Comic.Arrow(new Rect(424,118,48,33),-6,accent);
                Label(new Rect(480,95,84,76),level.ToString("00"),50,Gold,display);
            }
            GUI.matrix=old;
            for(int i=0;i<6;i++)
            {
                float phase=age*3.4f+1.6f*i;
                float size=(29+10*Mathf.Sin(phase))*Comic.Pop(age);
                var r=new Rect(i%2==0?83:662,199+83*i+13*Mathf.Sin(phase),size,size*1.35f);
                Comic.Paint(Offset(r,3,4),Comic.Mark.Spark,Ink);
                Comic.Paint(r,Comic.Mark.Spark,i%2==0?Gold:Cream);
            }

            var meters=new Rect(90,656,596,166);
            Comic.Turn(meters.center,-2);
            Comic.Paint(Offset(meters,9,7),Comic.Mark.Cut,accent);
            Comic.Plate(meters,Ink,3);
            Comic.Paint(new Rect(99,665,173,140),Comic.Mark.Halftone,Fade(accent,.38f));
            Comic.Paint(new Rect(119,679,29,25),Comic.Mark.Heart,Comic.Coral);
            Label(new Rect(162,668,252,42),up?"Макс. здоровье +3":"Здоровье",22,Comic.Mint,strong,TextAnchor.MiddleLeft);
            Label(new Rect(442,667,210,43),hero.hp+" / "+hero.max,26,Cream,strong,TextAnchor.MiddleRight);
            float hp=Mathf.Lerp(prior.hp/(float)(hero.max-(level-prior.level)*3),hero.hp/(float)hero.max,open);
            Comic.Gauge(new Rect(123,709,528,19),hp,Comic.Mint);
            int need=Book.Next[prior.level-1];
            int earned=pending?hero.pendingXp:hero.xp-prior.xp;
            for(int i=prior.level;i<hero.level;i++)earned+=Book.Next[i-1];
            Label(new Rect(125,733,308,43),earned>0?"Опыт   +"+earned+(pending?" после отдыха":""):"Опыт",22,Gold,strong,TextAnchor.MiddleLeft);
            Label(new Rect(452,733,200,43),hero.Next==0?"Макс.":hero.xp+" / "+hero.Next,25,Cream,strong,TextAnchor.MiddleRight);
            float xp=hero.Next==0?1:hero.xp/(float)hero.Next;
            float start=need==0?1:prior.xp/(float)need;
            float fill=up&&age<.57f?Mathf.Lerp(start,1,open):up?xp*Mathf.SmoothStep(0,1,(age-.57f)/.25f):Mathf.Lerp(start,xp,open);
            Comic.Gauge(new Rect(123,774,528,19),fill,Gold);
            GUI.matrix=old;

            var paper=new Rect(769,61,578,769);
            Comic.Paint(Offset(Grow(paper,10),11,9),Comic.Mark.Banner,Comic.Pink);
            Comic.Plate(Grow(paper,7),accent,5,Comic.Mark.Banner);
            Comic.Panel(paper,Cream,3);
            Fibres(paper);
            Headline(new Rect(784,65,544,85),up?"Новый приём":!hero.Alive?"Смята":hero.Next==0?"Мастер":"Итоги боя",40,accent);
            if(up)
            {
                var card=piece.Card;
                var face=new Rect(825,card.Size==2?186:225,452,card.Size==2?318:245);
                Comic.Turn(face.center,-2.5f*(1-open),Comic.Pop(age-.07f));
                Comic.Paint(Offset(Grow(face,6),4,7),Comic.Mark.Sheet,accent);
                CardFace(face,card);
                GUI.matrix=old;
                string rule=card.Need==Need.Any&&card.Charge==0?"Любая грань":card.Rule;
                Label(new Rect(796,528,516,42),rule+"   ·   "+card.Target+"   ·   "+
                    (card.Size==2?"2 места":"1 место"),21,Ink,strong);
                Label(new Rect(796,579,516,50),piece.slot<0?"В рюкзаке":"Уже в снаряжении",23,Dye[(int)hero.kind],strong);
            }
            else
            {
                var star=new Rect(869,207,362,288);
                Comic.Turn(star.center,-5+2*Mathf.Sin(age*2),Comic.Pop(age+.02f));
                Comic.Paint(Offset(star,8,7),Comic.Mark.Burst,Comic.Pink);
                Comic.Paint(star,Comic.Mark.Burst,Ink);
                Comic.Paint(Grow(star,-14),Comic.Mark.Burst,accent);
                Comic.Paint(Grow(star,-32),Comic.Mark.Halftone,Fade(Ink,.49f));
                Outline(star,earned>0?"+"+earned:"Ур. "+level,76,Cream);
                GUI.matrix=old;
                string line=!hero.Alive?"Отдых или письмо вернут героя в строй":hero.Next==0?"Все приёмы открыты":
                    "До следующего уровня ещё "+(hero.Next-hero.xp)+" ед. опыта";
                Label(new Rect(800,521,511,48),pending?"Отложенный опыт":earned>0?"Опыт за бой":"Высший уровень",28,Ink,display);
                Label(new Rect(800,579,511,52),line,19,Slate,strong);
            }
            Button(new Rect(858,679,393,71),openingIndex+1<openingCount?"Дальше":"Продолжить",Cmd.Level,size:25);
            if(openingCount>1)
                for(int i=0;i<openingCount;i++)
                    Comic.Paint(new Rect(1052+(i-(openingCount-1)*.5f)*33-12,774,24,13),Comic.Mark.Slash,i==openingIndex?Comic.Pink:Ink);
        }
    }
}
