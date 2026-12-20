using System;
using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        static readonly Rect[] Cuts = {
            new Rect(14,22,385,344), new Rect(417,78,392,283), new Rect(820,16,425,361),
            new Rect(18,386,359,398), new Rect(400,454,427,280), new Rect(875,400,324,380),
            new Rect(12,811,399,410), new Rect(423,757,411,484), new Rect(834,805,407,424)
        };
        readonly float[] emphasis = new float[6];
        readonly Sprite[] sprites = new Sprite[9];
        readonly SpriteRenderer[] actors = new SpriteRenderer[6], shadows = new SpriteRenderer[6];
        SpriteRenderer scenery;
        Sprite shade, portrait;
        Texture2D shadowMap;
        AudioSource speaker;
        readonly AudioClip[] clips = new AudioClip[6];
        float zoom, shift, viewTime = .15f, viewAmount = .085f;
        const float WorldUnit = .01f;

        SpriteRenderer Layer(string label, int order)
        {
            var o = new GameObject(label);
            o.transform.SetParent(transform,false);
            var sr = o.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            return sr;
        }

        static Sprite Cut(Texture2D texture, Rect rect)
        {
            return Sprite.Create(texture,rect,Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        }

        void BuildStage()
        {
            MakePlates();
            scenery = Layer("Бумажная долина", -10);
            scenery.sprite = Cut(valley,new Rect(0,0,valley.width,valley.height));
            for (int i=0; i<Cuts.Length; i++)
            {
                var r = Cuts[i];
                float ratio = cast.width / 1254f;
                sprites[i] = Cut(cast,new Rect(Mathf.Round(r.x*ratio),Mathf.Round((1254-r.yMax)*ratio),
                    Mathf.Round(r.width*ratio),Mathf.Round(r.height*ratio)));
            }
            shadowMap = new Texture2D(96,48,TextureFormat.RGBA32,false);
            for (int y=0;y<48;y++) for (int x=0;x<96;x++)
            {
                float u = (x-47.5f)/48, v=(y-23.5f)/24;
                float t = Mathf.Clamp01(1-u*u-v*v);
                shadowMap.SetPixel(x,y,new Color(.22f,.1f,.06f,t*t*.44f));
            }
            shadowMap.Apply();
            shade=Cut(shadowMap,new Rect(0,0,96,48));
            for (int i=0;i<6;i++)
            {
                shadows[i] = Layer("Тень", -2);
                shadows[i].sprite = shade;
                actors[i] = Layer("Фигурка",i);
            }
            speaker = gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake=false;
            var random = new System.Random(210);
            for (int i=0;i<clips.Length;i++)
            {
                const int rate=24000;
                int n = new[] { 1400,6200,3400,5400,7300,11500 }[i];
                var samples = new float[n];
                float rumble = 0;
                for (int j=0;j<n;j++)
                {
                    float t=j/(float)rate;
                    float a=j/(float)n;
                    float env=Mathf.Min(1,t*400)*Mathf.Pow(1-a,3);
                    rumble=.55f*rumble+.45f*((float)random.NextDouble()*2-1);
                    if (i==1) env *= .18f+.82f*Mathf.Pow(Mathf.Abs(Mathf.Cos(t*47)),9);
                    float note = i==0?652:i==1?330:i==2?196:i==3?136:i==4?660:523;
                    float wave=Mathf.Sin(6.283185f*t*(note+(i==3?-52:60)*a));
                    if (i>=4) wave+=Mathf.Sin(6.283185f*t*note*1.5f)*.54f;
                    samples[j]=env*(rumble*(i<4?.7f:.13f)+wave*(i==1?.09f:.29f));
                }
                clips[i]=AudioClip.Create("Бумага "+i,n,1,rate,false);
                clips[i].SetData(samples,0);
            }
            UpdateStage();
        }

        void Sound(int index)
        {
            if (!quiet && speaker) speaker.PlayOneShot(clips[index],.65f);
        }

        void RefreshFrog()
        {
            if (portrait) Destroy(portrait);
            if (madeFrog) portrait=Cut(madeFrog,new Rect(0,0,madeFrog.width,madeFrog.height));
        }

        void SetStage(bool enabled)
        {
            scenery.enabled=enabled;
            if (!enabled) for (int i=0;i<6;i++) actors[i].enabled=shadows[i].enabled=false;
        }

        Rect UnitRect(bool foe,int index,int count)
        {
            float x = (foe ? 1075 : 350) + (index-(count-1)*.5f)*220;
            float y = foe ? 32 : 593;
            return new Rect(x-105,y,210,foe?161:202);
        }

        void UpdateStage()
        {
            if (!lens || !lens.enabled) return;
            bool fight = InFight;
            int actor = fight && Field.enemy ? aiMove?.Actor ?? -1 : focus;
            float ease = Mathf.Min(1,Time.unscaledDeltaTime / Mathf.Max(.01f,viewTime)*4);
            float desired = fight && (actor >= 0 || Field.enemy) ? viewAmount : 0;
            zoom = Mathf.Lerp(zoom,desired,ease);
            shift = Mathf.Lerp(shift,desired == 0 ? 0 : Field.enemy ? 1 : -1,ease);
            lens.orthographicSize = Screen.height / Scale * .005f / (1+zoom);
            lens.transform.position=new Vector3(shift*.28f,shift*.13f,-10);
            scenery.enabled = true;
            float w=Screen.width/Scale, h=Screen.height/Scale;
            scenery.transform.localScale = Vector3.one * Mathf.Max(w/valley.width,h/valley.height)*1.015f;
            scenery.transform.position = new Vector3(0,0,3);
            if (madeFrog && !portrait) RefreshFrog();
            for (int i=0;i<6;i++)
            {
                bool foe = i>=3;
                int index=i%3;
                var row=fight ? (foe?Field.foes:Field.heroes) : null;
                bool shown=fight && index<row.Length;
                actors[i].enabled=shadows[i].enabled=shown;
                if (!shown) { emphasis[i]=0; continue; }
                var f=row[index];
                var r=UnitRect(foe,index,row.Length);
                var sprite = f.kind == Kind.Frog && portrait ? portrait : sprites[(int)f.kind];
                actors[i].sprite=sprite;
                bool chosenUnit = actor==index && foe==Field.enemy;
                emphasis[i]=Mathf.Lerp(emphasis[i],chosenUnit?1:0,ease);
                float amount = 1 + emphasis[i]*(foe?.045f:.11f);
                if (!f.Alive) amount=.65f;
                float height=(foe?104:92)*amount;
                float foot = r.y + (foe?100:90);
                float x=r.center.x, y=foot-height*.5f;
                float phase=Time.unscaledTime*2.5f+i*1.21f;
                float tilt=f.Alive?Mathf.Sin(phase)*1.8f:76;
                float recoil=0;
                if (f.Alive) y+=Mathf.Sin(phase)*2;
                if (impact>0 && (affected & (1<<i))!=0)
                {
                    recoil=Mathf.Sin(impact*32)*impact;
                    x+=recoil*16;
                    tilt+=recoil*9;
                }
                if (i==actorFx && impact>0)
                {
                    float jump=Mathf.Sin((1-impact)*Mathf.PI);
                    x+=jump*(foe?-36:36);
                    y-=jump*(foe?-16:32);
                    tilt+=jump*(foe?14:-14);
                }
                float scale=Mathf.Min(height/sprite.rect.height,184/sprite.rect.width)/(1+zoom);

                var root=actors[i].transform;
                root.localScale=Vector3.one*scale;
                root.localRotation=Quaternion.Euler(0,0,tilt);
                root.position=AtScreen(x,y,0);
                actors[i].color=f.Alive?Color.white:new Color(.52f,.50f,.47f,.52f);
                shadows[i].transform.position=AtScreen(x+6,foot-3,1);
                shadows[i].transform.localScale=new Vector3(amount*1.75f,.68f,1);
            }
        }

        Vector3 AtScreen(float x,float y,float z) => new Vector3(
            lens.transform.position.x+(x-Width/2)*WorldUnit/(1+zoom),
            lens.transform.position.y+(Height/2-y)*WorldUnit/(1+zoom),z);

        void OnDestroy()
        {
            foreach(var sprite in sprites) if(sprite) Destroy(sprite);
            if (portrait) Destroy(portrait);
            if (madeFrog) Destroy(madeFrog);
            if (scenery) Destroy(scenery.sprite);
            if (shade) Destroy(shade);
            if (shadowMap) Destroy(shadowMap);
            if (grain) Destroy(grain);
            if (glyphs) Destroy(glyphs);
            if (foldCorner) Destroy(foldCorner);
            foreach(var clip in clips) if(clip) Destroy(clip);
        }
    }
}
