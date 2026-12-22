#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Origami.Core.Dice;
using Unity.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        static readonly bool Film = Array.IndexOf(Environment.GetCommandLineArgs(), "-chapterProbe") >= 0 &&
            Array.IndexOf(Environment.GetCommandLineArgs(), "-cityFilm") >= 0;
        Mouse filmMouse;
        bool filmPressed;
        int filmFrame;

        void DrawPointer()
        {
            Marker(pointer,filmPressed?14:10,Ink);
            Marker(pointer,filmPressed?11:7,filmPressed?Gold:Cream);
            Line(pointer+new Vector2(6,7),pointer+new Vector2(15,18),5,Ink);
        }

        static Journey ExampleFight()
        {
            var j=new Journey(164){stage=4};
            j.party.Add(new Figure(Kind.Turtle));
            j.party.Add(new Figure(Kind.Crane));
            j.party[0].Gain(2);
            j.party[0].Learn(Item.Scissors);
            if (!j.Enter()) throw new InvalidOperationException(j.Blocked());
            j.battle.dice=new[]{2,5,3,5,0,0};
            j.battle.foes[1].shield=2;
            return j;
        }

        // Scripted timings use 30 ticks per second. The UI reel samples twice per tick.
        int samplesPerTick=1;
        IEnumerator FilmWait(int frames)
        {
            frames*=samplesPerTick;
            for(int i=0;i<frames;i++) yield return null;
        }

        IEnumerator Glide(Vector2 end,int frames,bool down=false)
        {
            Vector2 start=pointer;
            frames*=samplesPerTick;
            for(int i=1;i<=frames;i++)
            {
                var point=Vector2.Lerp(start,end,Mathf.SmoothStep(0,1,(float)i/frames));
                var pixel=Margin+point*Scale;
                var state=new MouseState{ position=new Vector2(pixel.x,Screen.height-pixel.y) };
                if(down) state=state.WithButton(MouseButton.Left);
                InputSystem.QueueStateEvent(filmMouse,state);
                filmPressed=down;
                yield return null;
                pointer=MousePoint(filmMouse.position.ReadValue());
            }
        }

        Vector2 Where(Cmd cmd,int id=0) => spots.First(s=>s.cmd==cmd && s.id==id).rect.center;
        IEnumerator ClickAt(Cmd cmd,int id=0,int duration=12)
        {
            var at=Where(cmd,id);
            yield return Glide(at,duration);
            yield return Glide(at,3,true);
            yield return Glide(at,2);
            Debug.Log($"FILM {filmFrame} {cmd}/{id} at {at}, focus={focus} die={die} revision={Field?.revision}");
            yield return FilmWait(5);
        }

        IEnumerator Episode()
        {
            run=ExampleFight();
            Resume();
            File.WriteAllText(Path.Combine(ProofPath,"start.json"),JsonUtility.ToJson(run,true));
            yield return FilmWait(30);
            yield return ClickAt(Cmd.Ally);
            yield return FilmWait(15);
            yield return ClickAt(Cmd.Foe,1);
            yield return ClickAt(Cmd.InspectFoe,0);
            yield return FilmWait(26);
            yield return ClickAt(Cmd.Return);
            yield return FilmWait(9);
            var still=(Vector2[])places.Clone();
            int firstFrame=filmFrame;
            checkingDice=still;
            yield return ClickAt(Cmd.Die,1);
            yield return ClickAt(Cmd.Card,2);
            yield return FilmWait(24);
            if(Field.dice[1]!=3 || Field.dice[4]!=2) throw new InvalidOperationException("Split");
            yield return ClickAt(Cmd.Die,1);
            yield return ClickAt(Cmd.Card);
            yield return FilmWait(32);
            checkingDice=null;
            Debug.Log($"CITY stable slots 0/2/3 over movie frames {firstFrame}..{filmFrame-1}");
            if(Field.foes[1].shield!=0 || Field.foes[1].hp!=Field.foes[1].max-1)
                throw new InvalidOperationException("Hit");
            File.WriteAllText(Path.Combine(ProofPath,"end.json"),JsonUtility.ToJson(run,true));
            run=new Journey(164){page=Page.Fork,stage=3,coins=3};
            Resume();
            yield return FilmWait(15);
            yield return ClickAt(Cmd.Fork,2);
            yield return FilmWait(48);
            yield return ClickAt(Cmd.Pick);
            yield return FilmWait(45);
            if(run.coins!=0 || run.box.Count!=1 || run.page!=Page.Map)
                throw new InvalidOperationException("Purchase");
        }

        Vector2[] checkingDice;
        bool recording;
        IEnumerator WriteFrames()
        {
            var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            var pcm=new float[0];
            var bytes=new byte[0];
            var end=new WaitForEndOfFrame();
            int channels=AudioSettings.speakerMode==AudioSpeakerMode.Mono?1:2;
            using var video=File.Create(Path.Combine(ProofPath,"film.rgb"));
            using var sound=File.Create(Path.Combine(ProofPath,"film.f32"));
            Time.captureFramerate=30*samplesPerTick;
            AudioRenderer.Start();
            try
            {
                while(recording && filmFrame<4200*samplesPerTick)
                {
                    yield return end;
                    if(checkingDice!=null)
                        foreach(int i in new[]{0,2,3})
                            if(places[i]!=checkingDice[i] || birth[i]>0 || tumble[i]>0 || Field.dice[i]!=(i==0?2:i==2?3:5))
                                throw new InvalidOperationException($"Unrelated die {i} on frame {filmFrame}");
                    tex.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0,false);
                    var rgb=tex.GetRawTextureData();
                    video.Write(rgb,0,rgb.Length);
                    int n=AudioRenderer.GetSampleCountForCaptureFrame()*channels;
                    using var samples=new NativeArray<float>(n,Allocator.Temp);
                    if(!AudioRenderer.Render(samples)) throw new InvalidOperationException("AudioRenderer");
                    if(pcm.Length!=n) { pcm=new float[n]; bytes=new byte[n*sizeof(float)]; }
                    samples.CopyTo(pcm);
                    Buffer.BlockCopy(pcm,0,bytes,0,bytes.Length);
                    sound.Write(bytes,0,bytes.Length);
                    filmFrame++;
                }
                if(recording) throw new InvalidOperationException("The city recording exceeded 140 seconds");
                Debug.Log($"FILM frames={filmFrame} size={tex.width}x{tex.height} channels={channels} hz={AudioSettings.outputSampleRate} fps={Time.captureFramerate}");
            }
            finally
            {
                AudioRenderer.Stop();
                Time.captureFramerate=0;
                Destroy(tex);
            }
        }

        IEnumerator ResponseEpisode()
        {
            run=ExampleFight();
            var b=Field;
            b.heroes[1].Gain(2);
            b.heroes[0].hp--;
            b.heroes[0].blot=3;
            b.foes[0].shield=1;
            b.foes[1].shield=4;
            b.foes[2].hp=2;
            b.dice=new[]{6,1,3,5,0,0};
            Resume();
            yield return FilmWait(21);
            yield return ClickAt(Cmd.Ally,1);
            yield return ClickAt(Cmd.Die,1);
            yield return ClickAt(Cmd.Card,1);
            yield return ClickAt(Cmd.Ally);
            yield return Shot("mend");
            if(b.heroes[0].hp!=b.heroes[0].max || b.heroes[0].blot!=0 || results[0].hp!=1)
                throw new InvalidOperationException("Healing excess");
            yield return FilmWait(18);
            yield return ClickAt(Cmd.Die,3);
            yield return ClickAt(Cmd.Card);
            yield return ClickAt(Cmd.Ally);
            yield return Shot("guard");
            if(b.heroes[0].shield!=6 || results[0].power!=1) throw new InvalidOperationException("Shield");
            yield return FilmWait(18);
            yield return ClickAt(Cmd.Ally,2);
            yield return ClickAt(Cmd.Die);
            yield return ClickAt(Cmd.Card);
            yield return Shot("group");
            if(results[3].hp!=-3 || results[4].hp!=0 || results[4].shield!=-4 || results[5].hp!=-2)
                throw new InvalidOperationException("Individual outcomes");
            yield return FilmWait(25);
            yield return ClickAt(Cmd.Ally);
            yield return ClickAt(Cmd.Foe,1);
            yield return ClickAt(Cmd.Die,2);
            yield return ClickAt(Cmd.Card);
            yield return Shot("spend");
            if(results[0].power!=-1 || results[4].hp!=-4) throw new InvalidOperationException("Spend power");
            yield return FilmWait(18);
            string expected=null;
            foreach(bool rapid in new[]{false,true})
            {
                fast=rapid;
                run=ExampleFight();
                Resume();
                yield return FilmWait(14);
                yield return ClickAt(Cmd.End);
                yield return new WaitUntil(()=>!Field.enemy || Field.Done);
                yield return FilmWait(20);
                var state=JsonUtility.ToJson(Field);
                if(rapid && expected!=state) throw new InvalidOperationException("Speed changed the battle");
                expected=state;
                Debug.Log($"CITY enemy x{(rapid?3:1)} end={filmFrame} revision={Field.revision}");
            }
        }

        IEnumerator FirstSteps(bool lake=false)
        {
            run=new Journey(608){tabletop=lake};
            Resume();
            if (lake)
            {
                yield return new WaitUntil(()=>!loading);
                yield return FilmWait(30);
                yield return Shot("lake-seated");
                yield return ClickAt(Cmd.Look);
                yield return FilmWait(21);
                yield return Shot("lake-zoom");
                yield return ClickAt(Cmd.Look);
                yield return FilmWait(19);
                for (int step=0;run.space<run.Gate && step<3;step++)
                {
                    yield return ClickAt(Cmd.Throw);
                    yield return new WaitUntil(()=>!TableMoving);
                    yield return FilmWait(20);
                    yield return Shot("lake-roll-"+step);
                    int to=step==0 && run.CanLand(2)?2:run.Reach;
                    yield return ClickAt(Cmd.Land,to);
                    yield return new WaitUntil(()=>!TableMoving);
                    if (run.space!=to) throw new InvalidOperationException("Missed the printed stop");
                    yield return FilmWait(22);
                }
                if (run.space!=run.Gate) throw new InvalidOperationException("Did not reach the gate");
                yield return Shot("lake-ready");
            }
            yield return FilmWait(20);
            yield return ClickAt(Cmd.Enter);
            if (lake)
            {
                yield return FilmWait(11);
                yield return Shot("lake-unfold");
                yield return new WaitUntil(()=>!TableMoving);
                if (!InFight) throw new InvalidOperationException("Missed the city");
            }
            yield return FilmWait(42);
            yield return Shot("lesson-hero");
            yield return ClickAt(Cmd.Ally);
            yield return FilmWait(29);
            yield return Shot("lesson-die");
            int low=Array.FindIndex(Field.dice,v=>v>0 && v<=3);
            if(low<0) throw new InvalidOperationException("No crease example");
            int firstFace=Field.dice[low];
            yield return ClickAt(Cmd.Die,low);
            yield return FilmWait(27);
            yield return Shot("lesson-hop");
            yield return ClickAt(Cmd.Card);
            yield return Shot("lesson-hit");
            yield return FilmWait(35);
            yield return Shot("lesson-crease");
            yield return ClickAt(Cmd.Die,1-low);
            yield return ClickAt(Cmd.Card);
            yield return FilmWait(22);
            if(Field.foes[0].hp!=13-hitBefore.dice[1-low]-2-firstFace)
                throw new InvalidOperationException("Crease damage");
            yield return FilmWait(25);
        }

        IEnumerator LevelEpisode()
        {
            run=new Journey(7){stage=3};
            run.party[0].Learn(Item.Pinwheel);
            run.party[0].Learn(Item.Scissors);
            run.party.Add(new Figure(Kind.Turtle));
            run.Enter();
            Field.foes[0].hp=2;
            Field.foes[1].hp=0;
            Field.dice=new[]{3,4,0,0,0,0};
            Resume();
            yield return FilmWait(18);
            if(madeFrog && pressFrog==null) throw new InvalidOperationException("Folded sheet missing on re-entry");
            yield return ClickAt(Cmd.Ally);
            yield return ClickAt(Cmd.Die);
            yield return ClickAt(Cmd.Card,0);
            yield return FilmWait(65);
            if(!ShowingLevel || openingCount!=2 || openings[0].unlock.slot>=0 || openings[1].unlock.slot<0)
                throw new InvalidOperationException("Two different personal unlock locations expected");
            if(madeFrog && !levelFolded) throw new InvalidOperationException("Folded sheet missing on level up");
            yield return Shot("level-bag");
            yield return ClickAt(Cmd.Level);
            yield return FilmWait(55);
            yield return Shot("level-worn");
            yield return ClickAt(Cmd.Level);
            yield return FilmWait(27);
            if(run.page!=Page.Fork || run.stage!=4 || ShowingLevel) throw new InvalidOperationException("Fork");
        }

        IEnumerator ShopEpisode()
        {
            run=new Journey(5){page=Page.Fork,stage=3,coins=3};
            Resume();
            yield return FilmWait(18);
            yield return ClickAt(Cmd.Fork,2);
            yield return FilmWait(52);
            yield return Shot("showcase");
            yield return ClickAt(Cmd.Pick,1);
            yield return FilmWait(8);
            yield return Shot("flying-card");
            yield return FilmWait(44);
            if(run.box.Count!=1 || run.coins!=0 || run.page!=Page.Map || ShowingShop)
                throw new InvalidOperationException("Checkout");
        }

        IEnumerator CompareShop()
        {
            foreach(var test in new[]{(5,3,3),(8,3,7),(0,6,2),(2,3,0)})
            {
                var (seed,stage,money)=test;
                run=new Journey(seed){page=Page.Market,stage=stage,coins=money};
                Resume();
                yield return FilmWait(12);
                yield return Shot("market-"+money+"-coins");
                int choices=spots.Count(s=>s.cmd==Cmd.Pick && s.id!=2);
                if(choices!=(money<3?0:2)) throw new InvalidOperationException("Unavailable purchase");
                if(money>3)
                {
                    var item=run.Offer(0);
                    yield return Send(Cmd.Pick);
                    yield return FilmWait(8);
                    if(ShopPick(0) || run.coins!=money-3 || run.box.Count!=1 || run.box[0].id!=item)
                        throw new InvalidOperationException("Duplicate purchase");
                }
                yield return Send(Cmd.Pick,2);
                yield return FilmWait(3);
                if(run.page!=Page.Map || run.coins!=(money>3?money-3:money))
                    throw new InvalidOperationException("Incorrect balance");
                Debug.Log($"CITY market start={money} enabled={choices} end={run.coins} items={run.box.Count}");
            }
        }

        IEnumerator PaperPair(string view)
        {
            Time.timeScale=0;
            foreach(int fibres in new[]{0,1})
            {
                pagePaper.SetFloat("_Fibres",fibres);
                foreach(var m in cityPaper.Values) m.SetFloat("_Fibres",fibres);
                foreach(var m in frogPaper) if(m) m.SetFloat("_Fibres",fibres);
                yield return Shot("paper-"+view+"-"+fibres);
            }
            Time.timeScale=1;
        }

        IEnumerator CompareInk()
        {
            Time.timeScale=0;
            var saved=pagePaper.color;
            var normal=damageColor;
            foreach(bool dark in new[]{false,true})
            {
                pagePaper.color=dark?new Color32(56,65,84,255):saved;
                foreach(bool white in new[]{false,true})
                {
                    damageColor=white?Color.white:new Color32(255,118,99,255);
                    yield return Shot("loss-"+(dark?"dark":"light")+(white?"-white":"-red"));
                }
            }
            damageColor=normal;
            pagePaper.color=saved;
            Time.timeScale=1;
        }

        IEnumerator CompareViews()
        {
            quiet=true;
            Time.captureFramerate=30;
            foreach(bool arc in new[]{false,true})
            {
                cityArc=arc;
                foreach(int i in new[]{0,1,2})
                {
                    run=ExampleFight();
                    Resume();
                    yield return FilmWait(18);
                    if(!arc && i==0) yield return PaperPair("wide");
                    yield return Send(Cmd.Foe,2);
                    yield return Send(Cmd.Ally,i);
                    string name=(arc?"arc-":"push-")+i;
                    var socket=SocketRect(CardRect(0,Field.heroes[i].At(0).Card.Size),0,1);
                    var layout=(Vector2[])places.Clone();
                    int lost=0,overlap=0,drift=0,offscreen=0;
                    string hidden="",intersections="";
                    for(int t=0;t<14;t++)
                    {
                        yield return new WaitForEndOfFrame();
                        var target=UnitRect(true,2,3);
                        bool cards=DeckVisible;
                        float xLimit=cards?778:1440;
                        int lastCount=overlap;
                        if(target.xMax>xLimit || target.yMin<72) { lost++; hidden+=t+","; }
                        for(int j=0;j<6;j++)
                        {
                            var r=UnitRect(j>=3,j%3,3);
                            if(r.xMin<0 || r.xMax>xLimit || r.yMin<72 || r.yMax+80>788) offscreen++;
                            for(int k=0;k<j;k++)
                                if(r.Overlaps(UnitRect(k>=3,k%3,3))) overlap++;
                        }
                        if(socket!=SocketRect(CardRect(0,Field.heroes[i].At(0).Card.Size),0,1) || !places.SequenceEqual(layout)) drift++;
                        if(lastCount!=overlap) intersections+=t+",";
                        if(t==1 || t==4 || t==12) CaptureShot(name+"-"+t);
                    }
                    if(!arc && i==0) yield return PaperPair("near");
                    Debug.Log($"CITY camera {name} lost={lost} overlap={overlap} drift={drift} offscreen={offscreen} lostFrames=[{hidden}] overlapFrames=[{intersections}]");
                }
            }
            cityArc=false;
            for(int shield=0;shield<=4;shield+=2)
            {
                run=ExampleFight();
                run.battle.foes[1].shield=shield;
                Resume();
                yield return FilmWait(15);
                yield return Send(Cmd.Foe,1);
                yield return Send(Cmd.Ally);
                yield return FilmWait(10);
                yield return Send(Cmd.Die,2);
                yield return Send(Cmd.Card);
                yield return FilmWait(6);
                yield return Shot("shield-"+shield);
                var target=Field.foes[1];
                Debug.Log($"CITY shield {shield} hp={target.hp-target.max} remaining={target.shield}");
            }
            // The rear rank has houses behind its numbers. Repeat against paper in the front rank.
            run=ExampleFight();
            Field.enemy=true;
            Field.heroes[1].shield=2;
            Resume();
            aiTime=3;
            yield return FilmWait(14);
            ResolveMove(new Move(Field.revision,0,0,3,1));
            yield return FilmWait(8);
            if(results[1].hp!=-2 || results[1].shield!=-2) throw new InvalidOperationException("Ink result");
            yield return CompareInk();

            run=new Journey(608);
            Resume();
            yield return Send(Cmd.Enter);
            yield return FilmWait(22);
            Time.timeScale=0;
            yield return Shot("opening");
            soloFocal=1560;
            yield return Shot("opening-tight");
            soloFocal=1480;
            Time.timeScale=1;
            yield return Send(Cmd.InspectFoe);
            yield return FilmWait(12);
            yield return Shot("broom");
            yield return Send(Cmd.Return);
            yield return Send(Cmd.Ally);
            yield return FilmWait(12);
            yield return Shot("first");
            yield return PaperPair("solo");
            yield return CompareShop();
            Time.captureFramerate=0;
        }

        // Use the rendered controls, including their actual d-pad order and touch hit areas.
        IEnumerator DeviceProbe()
        {
            Time.captureFramerate=30;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            foreach(var device in new[]{"keyboard","gamepad","touch"})
            {
                var keys=device=="keyboard"?InputSystem.AddDevice<Keyboard>():null;
                var pad=device=="gamepad"?InputSystem.AddDevice<Gamepad>():null;
                var touch=device=="touch"?InputSystem.AddDevice<Touchscreen>():null;
                int finger=0;
                IEnumerator Push(GamepadButton button)
                {
                    InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(button));
                    yield return null;
                    Keys(null,pad);
                    InputSystem.QueueStateEvent(pad,new GamepadState());
                    yield return null;
                }
                IEnumerator Choose(Cmd cmd,int id,Key key)
                {
                    yield return new WaitForEndOfFrame();
                    if(keys!=null)
                    {
                        InputSystem.QueueStateEvent(keys,new KeyboardState(key));
                        yield return null;
                        Keys(keys,null);
                        InputSystem.QueueStateEvent(keys,new KeyboardState());
                        yield return null;
                    }
                    else if(pad!=null)
                    {
                        for(int i=0;i<50;i++)
                        {
                            if(padSpot>=0 && padSpot<spots.Count && spots[padSpot].cmd==cmd && spots[padSpot].id==id)
                            {
                                yield return Push(GamepadButton.South);
                                yield break;
                            }
                            yield return Push(GamepadButton.DpadRight);
                        }
                        throw new InvalidOperationException("Pad unreachable "+cmd+"/"+id);
                    }
                    else
                    {
                        var xy=Margin+Where(cmd,id)*Scale;
                        var point=new Vector2(xy.x,Screen.height-xy.y);
                        finger++;
                        foreach(var phase in new[]{UnityEngine.InputSystem.TouchPhase.Began,UnityEngine.InputSystem.TouchPhase.Ended})
                        {
                            InputSystem.QueueStateEvent(touch,new TouchState{touchId=finger,position=point,phase=phase});
                            yield return null;
                            ReadTouch(touch);
                        }
                    }
                }
                try
                {
                    run=new Journey(608){tabletop=true};
                    Resume();
                    yield return new WaitUntil(()=>!loading);
                    yield return FilmWait(8);
                    foreach(var space in tray.spaces)
                        if(BoardPoint(space.position).y>744)
                            throw new InvalidOperationException("Stop under the action bar "+space.name);
                    yield return Choose(Cmd.Throw,0,Key.Space);
                    yield return new WaitUntil(()=>!TableMoving);
                    yield return FilmWait(14);
                    if(run.travel!=1) throw new InvalidOperationException(device+" roll");
                    yield return Choose(Cmd.Land,1,Key.Space);
                    yield return new WaitUntil(()=>!TableMoving);
                    yield return FilmWait(14);
                    if(run.space!=1) throw new InvalidOperationException(device+" move");
                    yield return Choose(Cmd.Enter,0,Key.Space);
                    yield return new WaitUntil(()=>!TableMoving);
                    if(!InFight) throw new InvalidOperationException(device+" enter");
                    Debug.Log("CITY "+device+" roll/move/enter OK");
                    run=ExampleFight();
                    Resume();
                    padSpot=-1;
                    yield return FilmWait(18);
                    yield return Choose(Cmd.Ally,0,Key.E);
                    yield return FilmWait(9);
                    yield return Choose(Cmd.Foe,1,Key.F2);
                    yield return Choose(Cmd.Die,1,Key.Digit2);
                    yield return Choose(Cmd.InspectFoe,1,Key.I);
                    if(inspecting!=1) throw new InvalidOperationException(device+" inspect");
                    yield return Choose(Cmd.Return,0,Key.I);
                    if(inspecting!=-1 || focus!=0 || die!=1 || Field.priority!=1)
                        throw new InvalidOperationException(device+" return");
                    yield return Choose(Cmd.Card,2,Key.S);
                    yield return FilmWait(7);
                    yield return Shot(device+"-cut");
                    if(!Field.dice.SequenceEqual(new[]{2,3,3,5,2,0})) throw new InvalidOperationException(device+" split");
                    yield return Choose(Cmd.Die,1,Key.Digit2);
                    // A second Unity window can take focus during a scripted button sequence.
                    OnApplicationFocus(false);
                    OnApplicationFocus(true);
                    if(die!=1) throw new InvalidOperationException(device+" lost scripted die on focus change");
                    yield return Choose(Cmd.Card,0,Key.A);
                    yield return FilmWait(7);
                    yield return Shot(device+"-strike");
                    if(Field.foes[1].hp!=19 || Field.foes[1].shield!=0 || Field.dice[2]!=3 || Field.dice[1]!=0)
                        throw new InvalidOperationException(device+" strike");
                    run=new Journey(5){page=Page.Market,stage=3,coins=3};
                    Resume();
                    yield return FilmWait(10);
                    yield return Choose(Cmd.Pick,1,Key.Digit2);
                    if(run.coins!=0 || run.box.Count!=1 || run.box[0].id!=Item.Scissors)
                        throw new InvalidOperationException(device+" purchase");
                    yield return FilmWait(36);
                    Debug.Log($"CITY {device} inspection/split/strike/purchase OK {Screen.width}x{Screen.height}");
                }
                finally
                {
                    if(keys!=null) InputSystem.RemoveDevice(keys);
                    if(pad!=null) InputSystem.RemoveDevice(pad);
                    if(touch!=null) InputSystem.RemoveDevice(touch);
                }
            }
            Time.captureFramerate=0;
        }

        IEnumerator FoldAndName(string hero,Kind kind=Kind.Helper)
        {
            var scheme=FirstPlayable.WorkshopTemplates.For(kind);
            bool turtle=kind==Kind.Turtle;
            bool advanced=scheme.Folds is FirstPlayable.PaperSequence;
            string tag=kind==Kind.Helper?"lake":scheme.Id;
            var area=Screen.safeArea;
            float scale=Mathf.Min(area.width/1050f,area.height/710f);
            float w=area.width/scale,h=area.height/scale;
            IEnumerator DeskButton(float x,float y)
            {
                var point=MousePoint(new Vector2(area.xMin+x*scale,area.yMax-y*scale));
                yield return Glide(point,11);
                yield return Glide(point,3,true);
                yield return Glide(point,2);
                yield return FilmWait(10);
            }
            if(kind==Kind.Helper)
            {
                yield return DeskButton(80,40);
                yield return Shot("lake-templates");
                yield return DeskButton(100,230);
            }
            if (!workshop.Ready || workshop.StepIndex!=0) throw new InvalidOperationException("Unfolded "+tag);
            int steps=scheme.Folds.Count;
            bool repeated=false;
            if(advanced && kind!=Kind.Helper)
            {
                var ink=workshop.InkSurfaces;
                ink.Stroke(true,new Vector2(.31f,.57f),new Vector2(.36f,.59f),FirstPlayable.PaperInk.Tool.Marker,Color.cyan);
                ink.Stroke(false,new Vector2(.61f,.38f),new Vector2(.67f,.46f),FirstPlayable.PaperInk.Tool.Marker,Color.magenta);
            }
            for(int step=0;step<steps;step++)
            {
                for(int n=0;n<100 && (!workshop.CanAdjustView||workshop.IsViewMoving);n++) yield return null;
                if(!workshop.TryGetFoldGuide(Screen.width,Screen.height,out var guide))
                    throw new InvalidOperationException("No guide for fold "+step);
                var from=(guide.Start-Margin)/Scale;
                var to=(guide.Target-Margin)/Scale;
                yield return Glide(from,step==0?18:5);
                bool key=guide.GripPanels!=null&&!repeated;
                if(key)
                {
                    int misses=0;
                    for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)
                    {
                        var hit=new Vector2(guide.Start.x+i*28,Screen.height-guide.Start.y+j*28);
                        workshop.HandlePointerFrame(hit,true,true);
                        if(!workshop.IsDragging)misses++;
                        workshop.CancelGesture();
                        workshop.HandlePointerFrame(hit,false,false);
                    }
                    var ring=new Vector2(guide.Target.x,Screen.height-guide.Target.y);
                    workshop.HandlePointerFrame(ring,true,true);
                    bool wrongEnd=workshop.IsDragging;
                    workshop.CancelGesture();
                    workshop.HandlePointerFrame(ring,false,false);
                    Debug.Log($"PROBE {tag} step={step+1} offset misses={misses}/9, start={guide.Start} target={guide.Target} ring={wrongEnd} layers={guide.GripPanels?.Count}");
                    yield return FilmWait(8);
                }
                if(step==0 || step==steps/2 || turtle && step==steps-2 ||
                    kind==Kind.Crane&&new[]{10,17,23,24,38,42,45}.Contains(step) ||
                    kind==Kind.Lion&&new[]{4,7,8,9,16,19,24,28,31,32,34,36}.Contains(step))
                    yield return Shot(tag+"-fold-"+step);
                if(key)yield return Shot(tag+"-handle");
                yield return Glide(from,2,true);
                if(key)
                {
                    yield return Glide(Vector2.Lerp(from,to,.5f),12,true);
                    yield return Shot(tag+"-motion");
                }
                yield return Glide(to,turtle || advanced || step<2?14:7,true);
                yield return Glide(to,2);
                for(int n=0;n<50 && workshop.StepIndex==step;n++) yield return null;
                if(workshop.StepIndex!=step+1) throw new InvalidOperationException("Missed "+tag+" fold "+(step+1));
                if(key)
                {
                    yield return FilmWait(14);
                    yield return Shot(tag+"-result");
                    workshop.UndoStep();
                    if(workshop.StepIndex!=step||kind!=Kind.Helper&&!workshop.InkSurfaces.HasInk)
                        throw new InvalidOperationException("Undo lost the ink");
                    yield return FilmWait(15);
                    yield return Shot(tag+"-undo");
                    repeated=true;
                    step--;
                }
            }
            yield return FilmWait(60);
            if(!workshop.Finished || workshop.ContextNote==null || !workshop.ContextNote.Contains("имя"))
                throw new InvalidOperationException("Missing name prompt after the last fold");
            if(turtle)
            {
                var point=OnSheet(0,0);
                for(int x=-30;x<=30;x+=3)
                    if(!workshop.StrokeAtScreen(point+new Vector2(x,Mathf.Abs(x)*.8f),FirstPlayable.PaperInk.Tool.Marker))
                        throw new InvalidOperationException("Drawing missed the shell");
                yield return FilmWait(12);
            }
            yield return Shot(tag+"-folded");
            if(kind==Kind.Helper)
            {
                yield return DeskButton(w-192,92);
                yield return Glide(new Vector2(1140,554),10);
                yield return FilmWait(45);
                if(workshop.InkSurfaces.LensCount!=1)
                    throw new InvalidOperationException("Single lens");
                yield return Shot("lake-single");
            }
            yield return DeskButton(w/2,h-48);
            if (!workshop.Naming) throw new InvalidOperationException("Name dialog");
            for(int i=1;i<=hero.Length;i++)
            {
                workshop.DraftName=hero.Substring(0,i);
                yield return FilmWait(4);
            }
            yield return Shot(tag+"-name");
            yield return DeskButton(w/2-118,h/2+94);
            yield return new WaitUntil(()=>!loading);
        }

        IEnumerator OpeningGame()
        {
            yield return FilmWait(30);
            yield return Shot("lake-menu");
            yield return ClickAt(Cmd.New);
            yield return FilmWait(38);
            yield return Shot("lake-invitation");
            yield return ClickAt(Cmd.Desk);
            yield return new WaitUntil(()=>!loading);
            yield return FilmWait(35);
            if(!workshop || workshop.Cue!=FirstPlayable.FrogWorkshop.Lesson.Welcome)
                throw new InvalidOperationException("Workshop welcome");
            yield return Shot("lake-workshop");
            const string hero="Винтик";
            yield return FoldAndName(hero);
            if(workshop || !AtLake || run.party[0].Name!=hero || !madeHelper || run.party[0].work<=0 ||
                file.Load()?.party[0].Name!=hero || run.works.Count!=1)
                throw new InvalidOperationException("Named helper not saved");
            using(var paper=FirstPlayable.SavedOrigami.LoadWork(AlbumFolder,run,run.works[0]).ReadPaper())
                if(paper.LensCount!=1)throw new InvalidOperationException("Glasses did not survive reloading");
            yield return FilmWait(36);
            yield return Shot("lake-first-turn");
            if(Hit(TableDie().center).cmd!=Cmd.Throw)throw new InvalidOperationException("The die itself must be clickable");
            yield return ClickAt(Cmd.Throw);
            yield return new WaitUntil(()=>!TableMoving);
            yield return FilmWait(30);
            if(run.travel!=1 || tray.LastRoll!=1) throw new InvalidOperationException("First throw");
            yield return Shot("lake-one");
            yield return ClickAt(Cmd.Land,1);
            yield return new WaitUntil(()=>!TableMoving);
            yield return FilmWait(29);
            yield return Shot("lake-gate");
            yield return ClickAt(Cmd.Enter);
            yield return FilmWait(11);
            yield return Shot("lake-unfold");
            yield return new WaitUntil(()=>!TableMoving);
            yield return FilmWait(39);
            if(!helperPaper[0] || Field.heroes[0].Name!=hero) throw new InvalidOperationException("Folded fighter");
            yield return Shot("lake-tutorial");
            int commands=0;
            while(InFight)
            {
                if (Field.enemy || Field.Done || impact>0 || !DeckVisible && focus>=0)
                { yield return null; continue; }
                if(++commands>25 || string.IsNullOrEmpty(LessonText()))
                    throw new InvalidOperationException("Missing combat hint "+commands);
                var action=suggested;
                // Turn changes clear the old hit map. Wait for the new hand to be painted.
                yield return new WaitForEndOfFrame();
                if(!spots.Exists(s=>s.cmd==action.cmd && s.id==action.id))
                    throw new InvalidOperationException("No control for hint "+action.cmd+"/"+action.id);
                yield return ClickAt(action.cmd,action.id);
                yield return FilmWait(11);
                if(commands==2)
                {
                    yield return Glide(pointer+new Vector2(49,-59),6);
                    yield return Shot("lake-attack");
                }
            }
            if(!ShowingLevel || !FirstPlan || run.party[0].level!=2 || run.coins!=2 || run.party.Count!=1)
                throw new InvalidOperationException("First rewards");
            yield return FilmWait(48);
            yield return Shot("lake-level");
            yield return ClickAt(Cmd.Level);
            yield return FilmWait(33);
            yield return Shot("lake-reward");
            yield return ClickAt(Cmd.Plan);
            yield return FilmWait(44);
            yield return Shot("lake-blueprint");
            yield return ClickAt(Cmd.Plan);
            yield return ClickAt(Cmd.ReturnBoard);
            yield return new WaitUntil(()=>!TableMoving);
            yield return FilmWait(40);
            var saved=file.Load();
            if(saved.page!=Page.Map || saved.space!=1 || !saved.CanAssembleTurtle || saved.party[0].Name!=hero ||
                saved.party[0].level!=2 || tray.Space!=1) throw new InvalidOperationException("Board after reward");
            yield return Shot("lake-back");
            Debug.Log($"PROBE first game complete, folded {FirstPlayable.WorkshopTemplates.Helper.Folds.Count}, commands={commands}, named, level 2, plan, map");
            string deferred=Path.Combine(ProofPath,"deferred.json");
            File.WriteAllText(deferred,JsonUtility.ToJson(saved,true));
            yield return DeferredAlbum();
        }

        Vector2 OnSheet(float x,float y)
        {
            var cam=Camera.allCameras.First(c=>c.gameObject.scene==workshop.gameObject.scene);
            var center=new Vector2(Screen.width*(.5f+x),Screen.height*(.5f+y));
            for(int r=0;r<=300;r+=10)
                for(int n=0;n<12;n++)
                {
                    float angle=n*Mathf.PI/6;
                    var point=center+new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*r;
                    bool clear=true;
                    for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)
                        if(!workshop.TryPickPaper(cam.ScreenPointToRay(point+new Vector2(i*32,j*26)),out var hit)||hit.Edge)clear=false;
                    if(clear)return point;
                }
            throw new InvalidOperationException("No printable panel");
        }

        IEnumerator DeferredAlbum()
        {
            run=new ChapterSave(Path.Combine(ProofPath,"deferred.json")).Load();
            if(run==null||!run.HasTurtlePlan||run.HasTurtle)throw new InvalidOperationException("Missing first reward");
            var hero=run.party[0];
            file=new ChapterSave(Path.Combine(ProofPath,"album.json"));
            Save();
            ReadPortrait();
            if(title)
            {
                yield return FilmWait(20);
                yield return Shot("lake-continue");
                yield return ClickAt(Cmd.Settings);
                yield return ClickAt(Cmd.Music);
                yield return ClickAt(Cmd.Close);
                yield return ClickAt(Cmd.Discard);
                yield return ClickAt(Cmd.Load);
            }
            else Resume();
            yield return FilmWait(21);
            yield return ClickAt(Cmd.Team);
            yield return ClickAt(Cmd.Desk);
            yield return new WaitUntil(()=>!loading);
            yield return FilmWait(32);
            var safe=Screen.safeArea;
            float deskScale=Mathf.Min(safe.width/1050f,safe.height/710f);
            foreach(float y in new[]{41f,309f})
            {
                var button=MousePoint(new Vector2(safe.xMin+112*deskScale,safe.yMax-y*deskScale));
                yield return Glide(button,11);
                yield return Glide(button,3,true);
                yield return Glide(button,2);
                yield return FilmWait(12);
                if(y==41) yield return Shot("lake-schemes");
            }
            if(!workshop.Ready)throw new InvalidOperationException("The earned second scheme is unavailable");
            const string turtle="Капля";
            yield return FoldAndName(turtle,Kind.Turtle);
            var saved=file.Load();
            if(workshop || !AtLake || saved.page!=Page.Map || saved.space!=1 || !saved.HasTurtle ||
                saved.party[1].Name!=turtle || saved.party[0].Name!=hero.Name || saved.Active!=2 ||
                saved.works.Count!=2 || !madeTurtle || !Artwork(hero.kind))
                throw new InvalidOperationException("Named turtle not saved");
            yield return FilmWait(40);
            yield return Shot("turtle-table");
            yield return ClickAt(Cmd.Team);
            yield return ClickAt(Cmd.Desk);
            yield return new WaitUntil(()=>!loading);
            yield return FilmWait(18);
            float w=safe.width/deskScale,h=safe.height/deskScale;
            Vector2 ButtonPoint(float x,float y)=>MousePoint(new Vector2(safe.xMin+x*deskScale,safe.yMax-y*deskScale));
            IEnumerator Tap(float x,float y)
            {
                var point=ButtonPoint(x,y);
                yield return Glide(point,9);
                yield return Glide(point,3,true);
                yield return Glide(point,2);
                yield return FilmWait(8);
            }
            yield return Tap(110,104);
            if(!workshop.NotebookOpen||workshop.SelectedPiece?.Name!=turtle||!workshop.SelectedPiece.Drawn)
                throw new InvalidOperationException("Missing drawing in the album");
            yield return Shot("turtle-notebook");
            yield return Tap(w*.5f+229,h*.5f+166);
            if(!workshop.Finished||!workshop.InkSurfaces.HasInk)throw new InvalidOperationException("No 3D edit");
            yield return Tap(112,95);
            yield return Tap(105,408);
            yield return Shot("turtle-stock");
            for(int i=1;i<=2;i++)
            {
                if(i==2)yield return Tap(112,95);
                yield return Tap(239,227);
                var from=ButtonPoint(122,286+61*i);
                var to=MousePoint(OnSheet(i==1?-.065f:.065f,.036f));
                yield return Glide(from,9);
                yield return FilmWait(8);
                yield return Shot("turtle-sticker-"+i);
                yield return Glide(from,3,true);
                yield return Glide(to,18,true);
                yield return Glide(to,2);
                yield return FilmWait(9);
            }
            if(workshop.InkSurfaces.Stickers!=Journey.Pair||workshop.InkSurfaces.Stock!=PaperStock.Corrugated)
                throw new InvalidOperationException("Could not place both stickers");
            yield return Shot("turtle-edit");
            yield return Tap(w/2,h-48);
            yield return FilmWait(10);
            if(!workshop.NotebookOpen || workshop.SelectedPiece?.Stickers!=Journey.Pair)
                throw new InvalidOperationException("Edit was not committed");
            yield return Shot("turtle-saved");
            yield return Tap(w/2+356,h/2-313);
            yield return Tap(w-120,39);
            yield return new WaitUntil(()=>!loading);
            saved=file.Load();
            if(workshop||saved?.party[1].stickers!=Journey.Pair||saved.party[1].paper!=PaperStock.Corrugated)
                throw new InvalidOperationException("Lost turtle changes");
            yield return FilmWait(23);
            yield return Shot("turtle-map");
            yield return ClickAt(Cmd.Team);
            yield return ClickAt(Cmd.Hero,1);
            yield return FilmWait(35);
            yield return Shot("turtle-squad");
            yield return ClickAt(Cmd.Back);
            yield return FilmWait(35);
            if(!recording)
            {
                run=saved;
                ClearSheet();
                ReadPortrait();
                if(!run.RollTravel(6) || !run.Land(7)) throw new InvalidOperationException("Second gate");
                Resume();
                yield return FilmWait(15);
                yield return ClickAt(Cmd.Enter);
                yield return new WaitUntil(()=>!TableMoving);
                yield return FilmWait(38);
                if(!(hero.kind==Kind.Helper?helperPaper[0]:frogPaper[0]) || !turtlePaper[0] || Field.heroes[1].Name!=turtle)
                    throw new InvalidOperationException("Lost handcrafted party");
                yield return Shot("turtle-battle");
                yield return ClickAt(Cmd.Ally,1);
                yield return FilmWait(31);
                yield return Shot("turtle-cards");
            }
            Debug.Log($"PROBE turtle complete, folded {FirstPlayable.WorkshopTemplates.Turtle.Folds.Count}, named, two in squad");
        }

        IEnumerator RecordEpisode()
        {
            quiet=false;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            filmMouse=InputSystem.AddDevice<Mouse>();
            pointer=new Vector2(625,718);
            var args=Environment.GetCommandLineArgs();
            bool opening=Array.IndexOf(args,"-lakeIntro")>=0;
            bool album=Array.IndexOf(args,"-lakeAlbum")>=0;
            bool folds=Array.IndexOf(args,"-lakeFolds")>=0;
            bool bridge=Array.IndexOf(args,"-lakeBridge")>=0;
            bool tour=Array.IndexOf(args,"-inkTour")>=0;
            bool board=Array.IndexOf(args,"-boardTour")>=0;
            if(opening||album||folds||bridge||tour||board)
            {
                firstJournal=Path.Combine(ProofPath,"Album");
                yield return LoadRoom();
            }
            recording=Array.IndexOf(args,"-stills")<0;
            samplesPerTick=recording&&(tour||board)?2:1;
            var capture=recording?StartCoroutine(WriteFrames()):null;
            if(!recording) Time.captureFramerate=30;
            if(board)yield return BoardTour();
            else if(tour)yield return InkTour();
            else if(opening) yield return OpeningGame();
            else if(album) yield return DeferredAlbum();
            else if(folds) yield return LateSchemes();
            else if(bridge) yield return BridgeAlbum();
            else if(Array.IndexOf(args,"-lakeFilm")>=0) yield return FirstSteps(true);
            else if(Array.IndexOf(args,"-cityLearn")>=0) yield return FirstSteps();
            else if(Array.IndexOf(args,"-cityFold")>=0)
            {
                ReadPortrait();
                if(!madeFrog) throw new InvalidOperationException("Run the workshop probe first");
                yield return LevelEpisode();
            }
            else if(Array.IndexOf(args,"-cityLevels")>=0) yield return LevelEpisode();
            else if(Array.IndexOf(args,"-cityShop")>=0) yield return ShopEpisode();
            else if(Array.IndexOf(args,"-cityEffects")>=0) yield return ResponseEpisode();
            else yield return Episode();
            recording=false;
            if(capture!=null) yield return capture;
            Time.captureFramerate=0;
            InputSystem.RemoveDevice(filmMouse);
        }
    }
}
#endif
