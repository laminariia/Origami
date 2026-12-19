#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Origami.Core.Dice;
using UnityEngine;
using Unity.Profiling;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        static readonly bool Probe = Array.IndexOf(Environment.GetCommandLineArgs(),"-chapterProbe")>=0;
        static string ProofPath => Path.GetFullPath(Path.Combine(Application.dataPath,"..","Proof"));

        static Journey Full()
        {
            var j=new Journey(164);
            j.stage=7;
            j.party.Add(new Figure(Kind.Turtle));
            j.party.Add(new Figure(Kind.Crane));
            foreach (var f in j.party) f.Gain(11);
            j.party[0].Learn(Item.Stitch);
            j.party[1].Learn(Item.Pencil);
            j.party[2].hp=9;
            j.Enter();
            j.battle.dice=new[]{6,3,2,5,0,0};
            return j;
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            int w=Screen.width,h=Screen.height;
            var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,w,h),0,0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(ProofPath,name+"-"+w+"x"+h+".rgb"),tex.GetRawTextureData());
            Destroy(tex);
        }

        bool Tap(Cmd cmd,int id=0)
        {
            foreach(var spot in spots)
            {
                if (spot.cmd!=cmd || spot.id!=id) continue;
                Pointer(spot.rect.center,true,true,false);
                return true;
            }
            Debug.LogError("MISS "+cmd+"/"+id);
            return false;
        }

        IEnumerator Send(Cmd cmd,int id=0)
        {
            yield return new WaitForEndOfFrame();
            if (!Tap(cmd,id)) throw new InvalidOperationException("Unavailable input "+cmd);
        }

        IEnumerator WorkshopProbe()
        {
            run=new Journey(608);
            Resume();
            yield return Send(Cmd.Desk);
            while(loading) yield return null;
            yield return Shot("desk");
            workshop.StartFrog();
            while(!workshop.Finished)
            {
                workshop.CommitCurrentStepImmediately();
                yield return null;
            }
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot("folded");
            yield return Send(Cmd.Return);
            while(loading) yield return null;
            yield return new WaitForSecondsRealtime(.45f);
            yield return Shot("handmade");
            int opaque=madeFrog?madeFrog.GetPixels32().Count(p=>p.a>100):0;
            Debug.Log("PROBE workshop pixels="+opaque);
            if (opaque<500 || opaque>=384*384) Debug.LogError("PROBE bad portrait");
            yield return Send(Cmd.Enter);
            yield return new WaitForSecondsRealtime(.65f);
            yield return Shot("handmade-in-battle");
        }

        IEnumerator RouteProbe()
        {
            fast=true;
            run=new Journey(608);
            Resume();Save();
            int commands=0;
            for(int stage=0;stage<=Journey.Last;stage++)
            {
                yield return Send(Cmd.Enter);
                while (InFight)
                {
                    var b=Field;
                    if (b.enemy || b.Done) { yield return null;continue; }
                    if (++commands>300) throw new InvalidOperationException("Stalled route");
                    var choice=Tactics.Choose(b);
                    if (!choice.HasValue)
                    {
                        int low=Tactics.RerollIndex(b);
                        if (low>=0)
                        {
                            yield return Send(Cmd.Die,low);
                            yield return Send(Cmd.Reroll);
                        }
                        else yield return Send(Cmd.End);
                        continue;
                    }
                    var m=choice.Value;
                    var prediction=b.Preview(m);
                    var aim=b.heroes[m.Actor].At(m.Slot).Card.Aim;
                    if (aim==Aim.Enemy || aim==Aim.Adjacent)
                    {
                        yield return Send(Cmd.Foe,m.Target);
                        prediction.priority=Battle.Valid(prediction.foes,m.Target)?m.Target:-1;
                    }
                    yield return Send(Cmd.Ally,m.Actor);
                    yield return Send(Cmd.Die,m.Die);
                    yield return Send(Cmd.Card,m.Slot);
                    if (m.Other>=0)
                    {
                        yield return Send(Cmd.Die,m.Other);
                        yield return Send(Cmd.Card,m.Slot);
                    }
                    if (aim==Aim.Friend) yield return Send(Cmd.Ally,m.Target);
                    if(JsonUtility.ToJson(b)!=JsonUtility.ToJson(prediction))
                        throw new InvalidOperationException("Input differed from preview "+m);
                }
                Debug.Log($"PROBE route stage={stage} page={run.page} decisions={commands} coins={run.coins}");
                if (run.page==Page.Lost) throw new InvalidOperationException("Lost at "+stage);
                if (stage==Journey.Last) break;
                yield return Send(Cmd.Pick,0);
                if (stage==0)
                {
                    yield return Send(Cmd.Team);
                    yield return Send(Cmd.Hero,1);
                    yield return Send(Cmd.Pocket,0);
                    yield return Send(Cmd.Slot,1);
                    yield return Send(Cmd.Back);
                    yield return Send(Cmd.Fork,1);
                    yield return Send(Cmd.Inspect,0);
                    yield return Send(Cmd.Improve);
                }
                else yield return Send(Cmd.Fork,0);
                var stored=file.Load();
                if (JsonUtility.ToJson(stored)!=JsonUtility.ToJson(run))
                    throw new InvalidOperationException("Checkpoint "+stage);
                run=stored;
                Resume();
            }
            Debug.Log("PROBE finale "+run.report.Replace("\n"," / "));
            yield return Shot("crown");
            for(int i=0;i<3;i++) yield return Send(Cmd.Fold);
            yield return Shot("won");
            yield return Send(Cmd.More);
            yield return Send(Cmd.Team);
            if (run.Active==3) yield return Send(Cmd.Toggle,run.party.FindIndex(f=>f.active && f.Alive));
            yield return Send(Cmd.Toggle,3);
            yield return Shot("reserve");
            yield return Send(Cmd.Back);
            yield return Send(Cmd.Fork,0);
            if (run.party.Any(f=>!f.Alive)) throw new InvalidOperationException("Rest after castle");
            yield return Send(Cmd.Enter);
            if (Field.heroes.All(f=>f.kind!=Kind.Lion)) throw new InvalidOperationException("Reserve");
            Debug.Log("PROBE route complete with Lion");
        }

        IEnumerator PackProbe()
        {
            run=Full();
            run.battle=null;
            run.page=Page.Map;
            foreach (var id in new[]{Item.Pinwheel,Item.Pencil,Item.Scissors,Item.Bandage,Item.Ink,Item.Foil,Item.Star})
                run.box.Add(new Piece(id));
            Resume();
            yield return Send(Cmd.Team);
            yield return Send(Cmd.Hero,2);
            yield return new WaitForEndOfFrame();
            var from=spots.First(x=>x.cmd==Cmd.Slot && x.id==1).rect.center;
            var to=spots.First(x=>x.cmd==Cmd.Slot && x.id==2).rect.center;
            Pointer(from,true,false,false);
            Pointer(to,false,false,false);
            yield return Shot("pack-drag");
            Pointer(to,false,true,false);
            var hero=run.party[2];
            if (hero.At(2).id!=Item.Fan || hero.At(2)!=hero.At(3) || hero.At(1).id!=Item.Beak)
                throw new InvalidOperationException("Column exchange");
            yield return Send(Cmd.Slot,0);
            yield return Send(Cmd.Slot,1);
            if (hero.At(0).id!=Item.Beak || hero.At(1).id!=Item.Tailwind)
                throw new InvalidOperationException("Small exchange");
            yield return Shot("equipment");
            yield return Send(Cmd.Back);
            run=file.Load();
            Resume();
            yield return Send(Cmd.Team);
            yield return Send(Cmd.Hero,2);
            pointer=KitArea.center+new Vector2(140,-60);
            yield return Shot("pack-crane");
            yield return Send(Cmd.Back);
            yield return Send(Cmd.Enter);
            yield return Send(Cmd.Ally,2);
            for(int n=0;n<4;n++)
                if (Field.heroes[2].At(n).id!=hero.At(n).id) throw new InvalidOperationException("Lost layout");
            pointer=new Vector2(700,10);
            yield return new WaitForSecondsRealtime(.55f);
            yield return Shot("battle-crane");
            Debug.Log("PROBE backpack drag/click/save/battle OK");
        }

        IEnumerator GridProbe()
        {
            // All nine sizes, including a deliberately sparse kit and a full status line.
            for (int allies=1;allies<=3;allies++)
            for (int foes=1;foes<=3;foes++)
            {
                run=Full();
                run.battle=null;
                run.page=Page.Map;
                run.stage=foes==1?1:foes==2?3:7;
                for(int i=allies;i<3;i++) run.party[i].active=false;
                var hero=run.party[0];
                if (allies==1) run.Store(0,hero.At(1));
                Resume();
                yield return Send(Cmd.Enter);
                yield return Send(Cmd.Foe,foes-1);
                yield return Send(Cmd.Ally,0);
                if (allies==2 && foes==3)
                    foreach (var f in Field.heroes.Concat(Field.foes))
                    {
                        f.shield=7; f.power=2; f.blot=3; f.weak=2; f.crease=2;
                    }
                yield return new WaitForSecondsRealtime(.22f);
                yield return new WaitForEndOfFrame();
                foreach (var s in spots)
                {
                    var r=s.rect;
                    if (r.xMin<0 || r.yMin<0 || r.xMax>Width || r.yMax>Height ||
                        spots.Any(x=>x.cmd!=s.cmd && x.rect.Overlaps(r)))
                        throw new InvalidOperationException("Obscured input "+s.cmd+" "+r);
                }
                if (spots.Count(x=>x.cmd==Cmd.Ally)!=allies || spots.Count(x=>x.cmd==Cmd.Foe)!=foes ||
                    spots.Count(x=>x.cmd==Cmd.Card)!=hero.kit.Count(p=>p.slot>=0) ||
                    spots.Count(x=>x.cmd==Cmd.Die)!=Field.Left)
                    throw new InvalidOperationException("Missing spot "+allies+"v"+foes);
                if (allies!=foes && Math.Max(allies,foes)==3)
                    yield return Shot("field-"+allies+"v"+foes);
            }
            Debug.Log("PROBE grid coverage 9 matchups OK");
        }

        IEnumerator LastSix()
        {
            for(int state=0;state<3;state++)
            {
                run=Full();
                var b=run.battle;
                b.dice=new[]{6,0,0,0,0,0};
                if (state==0) b.foes[0].hp=6;
                if (state==1) foreach(var f in b.foes) f.hp=4;
                if (state==2) b.heroes[2].hp=2;
                Resume();
                int actor=state==0?0:state==1?2:1;
                yield return Send(Cmd.Ally,actor);
                yield return Send(Cmd.Die);
                if (actor==1) yield return Send(Cmd.Card);
                pointer=actor==1?UnitRect(false,2,3).center:CardRect(0,b.heroes[actor].At(0).Card.Size).center;
                yield return new WaitForSecondsRealtime(.42f);
                yield return Shot("six"+state+"-before");
                if (actor==1) yield return Send(Cmd.Ally,2);
                else yield return Send(Cmd.Card);
                yield return new WaitForSecondsRealtime(.2f);
                yield return Shot("six"+state+"-after");
                Debug.Log($"PROBE six={state} left={b.Left} effects={lastAction}");
            }
        }

        IEnumerator Start()
        {
            if (!Probe) yield break;
            Application.runInBackground=true;
            Application.targetFrameRate=90;
            Directory.CreateDirectory(ProofPath);
            file = new ChapterSave(Path.Combine(ProofPath,"probe.json"));
            quiet=true;
            fast=false;
            Debug.Log("PROBE hardware "+SystemInfo.graphicsDeviceName+" "+SystemInfo.processorType+" "+Screen.width+"x"+Screen.height);
            yield return new WaitForSecondsRealtime(.6f);
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-desk")>=0)
            {
                yield return WorkshopProbe();
                Debug.Log("PROBE completed");
                Application.Quit();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-route")>=0)
            {
                yield return RouteProbe();
                yield return WorkshopProbe();
                Debug.Log("PROBE completed");
                Application.Quit();
                yield break;
            }
            yield return Shot("title");
            run=Full(); Resume();
            yield return new WaitForSecondsRealtime(.55f);
            yield return Shot("overview");
            Tap(Cmd.Foe,1);yield return null;yield return null;
            Tap(Cmd.Ally,0);
            yield return new WaitForSecondsRealtime(.42f);
            yield return Shot("focus");
            Tap(Cmd.Die,0);
            pointer=CardRect(0,1).center;
            yield return null;
            yield return Shot("preview");
            Tap(Cmd.Shift,1);yield return null;yield return null;
            Tap(Cmd.Shift,1);yield return new WaitForSecondsRealtime(.32f);
            yield return Shot("crane");
            Tap(Cmd.Card,0);
            yield return new WaitForSecondsRealtime(.22f);
            yield return Shot("strike");
            Tap(Cmd.Overview);yield return null;yield return null;
            Tap(Cmd.End);
            yield return new WaitUntil(()=>aiStep==3 || !InFight || !Field.enemy);
            yield return Shot("enemy");
            fast=true;
            yield return new WaitUntil(()=>!InFight || !Field.enemy);
            Debug.Log("PROBE result "+JsonUtility.ToJson(run));
            run=new Journey(817);
            Resume();
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("map");
            run.Enter();StartView();
            yield return new WaitForSecondsRealtime(.45f);
            Focus(0);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("first");
            run=Full();run.battle=null;run.page=Page.Fork;Resume();
            yield return new WaitForSecondsRealtime(.3f);
            yield return Shot("fork");
            run.Visit(1);
            if (UpgradeList().Count>0) chosen=inventory[0];
            yield return Shot("upgrade");
            yield return PackProbe();
            yield return GridProbe();
            yield return LastSix();
            if (Screen.width>=1500 && Screen.height>=800)
            {
                yield return Measure(.15f,.085f,0);
                yield return Measure(.42f,.22f,1);
                yield return Measure(.15f,.085f,2);
                yield return Measure(.15f,.085f,3);
            }
            Debug.Log("PROBE completed");
            Application.Quit();
        }

        bool measureNoSave;
        double inputTimestamp;
        readonly List<double> paints = new List<double>(12);
        readonly List<double> saves = new List<double>(12);
        void NotePaint()
        {
            if(inputTimestamp<=0) return;
            paints.Add(1000*(Time.realtimeSinceStartupAsDouble-inputTimestamp));
            inputTimestamp=0;
        }

        IEnumerator Measure(float duration,float amount,int pass)
        {
            file.Flush();
            measureNoSave=pass==3;
            viewTime=duration;
            viewAmount=amount;
            var samples=new List<float>(512);
            var cpu=new List<long>(512);
            var gc=new List<long>(512);
            var memory=new List<long>(512);
            using var thread=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread");
            using var alloc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");
            using var heap=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Used Memory");
            int misses=0, wrong=0;
            double toAct=0, startAt=0;
            string spikes="";
            for (int r=0;r<6;r++)
            {
                run=Full();Resume();
                if (r==1) { paints.Clear(); saves.Clear(); }
                for (int n=0;n<70;n++)
                {
                    yield return null;
                    if (n==4) startAt=Time.realtimeSinceStartupAsDouble;
                    if (n==29 && r>0)
                    {
                        inputTimestamp=Time.realtimeSinceStartupAsDouble;
                        toAct+=inputTimestamp-startAt;
                    }
                    bool ok=n switch {
                        4=>Tap(Cmd.Foe,1),9=>Tap(Cmd.Ally,0),14=>Tap(Cmd.Shift,1),19=>Tap(Cmd.Shift,1),
                        24=>Tap(Cmd.Die,0),29=>Tap(Cmd.Card,0),34=>Tap(Cmd.Overview),_=>true};
                    if(!ok) misses++;
                    if (n==27 && r==0) yield return Shot("distance"+pass);
                    if (n==32 && (Field.priority!=1 || Field.Left!=3 || Field.foes[0].hp!=Field.foes[0].max-4)) wrong++;
                    if (r==0) continue;
                    samples.Add(Time.unscaledDeltaTime*1000);
                    if (Time.unscaledDeltaTime>.033f) spikes+=$" {r}/{n}={Time.unscaledDeltaTime*1000:F1}";
                    if(thread.Valid)cpu.Add(thread.LastValue);
                    if(alloc.Valid)gc.Add(alloc.LastValue);
                    if(heap.Valid)memory.Add(heap.LastValue);
                }
            }
            file.Flush();
            samples.Sort();cpu.Sort();gc.Sort();paints.Sort();saves.Sort();
            Debug.Log($"PROBE pass={pass} n={samples.Count} duration={duration} zoom={amount} misses={misses} errors={wrong} frame_ms={samples.Average():F2}/{samples[175]:F2}/{samples[332]:F2}/{samples.Last():F2} main_ns={cpu.ElementAtOrDefault(175)}/{cpu.ElementAtOrDefault(332)} GC_bytes={gc.ElementAtOrDefault(175)}/{gc.ElementAtOrDefault(332)} heap={memory.FirstOrDefault()}/{memory.LastOrDefault()} toActionMs={toAct*200:F1} inputToPaintMs={paints.ElementAtOrDefault(2):F2}/{paints.LastOrDefault():F2} snapshotMaxMs={saves.LastOrDefault():F2} spikes={spikes}");
            measureNoSave=false;
        }
    }
}
#endif
