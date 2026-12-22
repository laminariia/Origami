using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using Origami.Core.Dice;

static class Rules
{
    static int checks;
    static void Assert(bool valid, string label)
    {
        if (!valid) throw new Exception(label);
        checks++;
    }

    static Battle Arena(params int[] dice)
    {
        var b=new Battle(Sim.Line.Select(k=>new Figure(k)).ToArray(),Sim.Enemy.Select(k=>new Figure(k)).ToArray(),211);
        Array.Clear(b.dice);
        dice.CopyTo(b.dice,0);
        return b;
    }

    static void MarketRoute(int bonus)
    {
        var j=new Journey(9001);
        for(int stage=0;stage<=Journey.Last;stage++)
        {
            Assert(j.stage==stage && j.Enter() && Sim.Fight(j.battle).win==1,"market route fight "+stage);
            Assert(j.Finish() && !j.Finish(),"settle market route once");
            if(stage==Journey.Last) break;
            Assert(j.page==Page.Fork && j.stage==stage+1,"next fork");
            j.coins+=bonus; // Only the seven old prize stops offered a coin.
            switch(j.stage)
            {
                case 1:
                    Assert(j.Visit(1) && j.Improve(j.party[0].At(0)),"improve Hop");
                    break;
                case 2:
                    Assert(j.Visit(2) && j.Letter(false) && j.box.Single().id==Item.Scissors,"letter with scissors");
                    break;
                case 3: case 6:
                    bool first=j.stage==3;
                    int before=(first?6:9)+bonus*j.stage;
                    Assert(j.Visit(2) && j.coins==before && j.Take(first?0:1) && j.coins==before-3 &&
                        j.box.Last().id==(first?Item.Stitch:Item.Bandage),"purchase on route");
                    if(!first)
                    {
                        var frog=j.party[0];
                        var turtle=j.party[1];
                        Assert(frog.level==4 && turtle.level==4 && frog.hp==frog.max && turtle.hp==turtle.max &&
                            frog.kit.Last().id==Item.Splash && turtle.kit.Last().id==Item.Canopy &&
                            frog.kit.Last().slot<0 && turtle.kit.Last().slot<0,"two unlocks without space");
                    }
                    break;
                default:
                    Assert(j.Visit(0),"rest between shops");
                    break;
            }
        }
        Assert(j.page==Page.Crown && j.coins==10+7*bonus && j.box.Count==3,"castle wallet and equipment");
        Assert(j.FoldCrown() && j.FoldCrown() && j.FoldCrown() && j.Continue() && j.Toggle(3) &&
            j.Visit(0) && j.Enter() && j.battle.heroes.Any(f=>f.kind==Kind.Lion),"continue with lion");
    }

    static void DeferredTurtle()
    {
        var j=new Journey(49){tabletop=true};
        Assert(j.RollTravel(1) && j.Land(1) && j.Enter() && Sim.Fight(j.battle).win==1 && j.Finish() &&
            j.ReturnToBoard(),"save assembly for later");
        for(int stage=1;stage<=Journey.Last;stage++)
        {
            Assert(j.RollTravel(6) && j.Land(j.Gate) && j.Enter(),"can defer assembly "+stage);
            Assert(j.battle.heroes.Length==1 && !j.RecruitTurtle("Тина"),"no assembly in battle "+stage);
            if(stage==1) Assert(Sim.Fight(j.battle).win==1,"frog can win the second fight alone");
            else foreach(var foe in j.battle.foes) foe.hp=0;
            Assert(j.Finish() && j.HasTurtlePlan && !j.HasTurtle,"keep unused plan "+stage);
            if(stage<Journey.Last) Assert(j.ReturnToBoard(),"continue without turtle "+stage);
        }
        Assert(!j.HasPlan(Kind.Lion) && j.FoldCrown() && j.FoldCrown() && !j.HasPlan(Kind.Lion) &&
            j.FoldCrown() && j.HasPlan(Kind.Lion) && !j.FoldCrown() && j.party.Count==1,"third crease gives plan, not fighter");
        Assert(j.Continue() && j.HasPlan(Kind.Lion) && j.HasPlan(Kind.Crane) && j.HasTurtlePlan &&
            j.Recruit(Kind.Crane,"Ива") && j.Recruit(Kind.Lion,"Янтарь"),"use deferred plans next lap");
        Assert(j.RollTravel(4) && j.CanAssembleTurtle && j.RecruitTurtle("Тина") &&
            j.party.Count==4 && j.Active==3 && !j.party[3].active && j.party[3].Name=="Тина" &&
            j.space==11 && j.travel==4 && j.ValidTable(),"join reserve without losing the throw");
        Assert(j.HasPlan(Kind.Turtle) && !j.RecruitTurtle("Дубль") && j.Toggle(2) && j.Toggle(3),"keep plan, change team");
        Assert(!new Journey(49){tabletop=true}.HasPlan(Kind.Turtle),"no plan leak into next game");
    }

    static void TableRoute()
    {
        Assert(string.Join(" ",Enumerable.Range(0,35).Select(Journey.StopAt))==
            "Start Fight Find Coin Press Rest Letter Fight Market Wind Rest Fight Press Letter Market Rest Fight "+
            "Find Coin Rest Fight Market Press Wind Rest Fight Find Market Press Fight Letter Press Market Rest Crown",
            "lake board order");
        Assert((int)Page.Won==9 && (int)Page.Victory==10,"saved page numbers");
        var frog=new Figure(Kind.Frog);
        Assert(Figure.ValidName(null) && Figure.ValidName("") && frog.Name==Book.Names[0] &&
            !frog.TryName(null) && !frog.TryName(""),"optional nickname");
        Assert(frog.TryName("  Ёж-Я 42 ёABC  ") && frog.Name=="Ёж-Я 42 ёABC" &&
            frog.Copy().nickname==frog.Name && Figure.ValidName(frog.nickname),"trimmed twelve-character name");
        foreach(string value in new[]{" ","---","-4 9","<b>Я</b>","a\n","\tB","A\rC","Я_1","Я😀","δ","13букв1234567"})
            Assert(!Figure.ValidName(value) && !frog.TryName(value) && frog.Name=="Ёж-Я 42 ёABC","invalid name "+value);
        Assert(!Figure.ValidName(" Ё") && !Figure.ValidName("я ") && frog.TryName("Я"),"normalized name");
        foreach(var kind in Enum.GetValues<Kind>().Where(Book.IsFighter))
            Assert(new Figure(kind).TryName("Ква")==Figure.IsHero(kind),"nameable heroes "+kind);
        for(int face=1;face<=6;face++)
        {
            var start=new Journey(49){tabletop=true};
            Assert(start.RollTravel(face) && start.travel==1 && start.Reach==1 && start.ValidTable() &&
                !start.RollTravel(1) && !start.Land(2) && !start.CanLand(0) && start.Land(1) &&
                !start.braked && !start.RollTravel(1),"first roll "+face);
            Assert(new Journey(49){tabletop=true,travel=face}.ValidTable()==(face==1),"saved first roll "+face);
        }
        var old=new Journey(49);
        var j=new Journey(49){tabletop=true};
        Assert(old.ValidTable() && !old.RollTravel(1) && !old.Land(1) && old.Enter(),"legacy route");
        Assert(j.ValidTable() && !j.Enter() && !j.RollTravel(0) && !j.RollTravel(7) && !j.Land(1),"need a die");
        Assert(!j.HasTurtlePlan && !j.RecruitTurtle("Тина") && j.RollTravel(6) && j.Land(1) && j.Enter(),
            "fight before any rewards");
        Assert(j.ValidTable() && !j.RollTravel(2) && !j.Enter() && Sim.State(j.battle)==Sim.State(old.battle),
            "travel leaves battle RNG alone");
        j.battle.heroes[0].hp=0;
        Assert(j.Finish() && j.page==Page.Lost && j.ValidTable() && j.coins==0 &&
            !j.HasTurtlePlan && !j.Finish() && !j.RollTravel(1) && !j.ReturnToBoard(),"lost on table");

        j=new Journey(9001){tabletop=true};
        Assert(j.party[0].TryName("Ква"),"named frog");
        int[] gates={1,7,11,16,20,25,29,34};
        for(int i=0;i<gates.Length;i++)
        {
            if(i==1)
            {
                Assert(j.RollTravel(1) && j.Land(2) && j.box.Count==1 && !j.Land(2) && !j.braked,"find once");
                Assert(j.RollTravel(1) && j.Land(3) && j.coins==3 && !j.Land(3),"coin once");
                Assert(j.RollTravel(1) && j.Land(4) && j.page==Page.Upgrade && j.ValidTable() &&
                    !j.RollTravel(1) && j.Improve(j.party[0].At(0)),"press");
                j.party[0].hp=1;
                Assert(j.RollTravel(1) && j.Land(5) && j.party[0].hp==1+(j.party[0].max+1)/2,"rest");
                Assert(j.RollTravel(1) && j.Land(6) && j.page==Page.Event && j.ValidTable() &&
                    !j.RecruitTurtle("Тина") && j.Letter(false) && !j.Letter(false),"letter");
                Assert(j.CanAssembleTurtle && j.RecruitTurtle("  Тина ") && j.HasTurtle && j.HasTurtlePlan &&
                    !j.CanAssembleTurtle && !j.RecruitTurtle("Дубль") && j.party.Count==2 && j.Active==2 &&
                    j.party[1].Name=="Тина" && j.party[1].At(0).id==Item.Shell && j.party[1].hp==j.party[1].max &&
                    j.coins==3 && j.space==6 && j.page==Page.Map,"named turtle joins once on the board");
            }
            if(i==2)
            {
                Assert(j.RollTravel(1) && j.Land(8) && j.page==Page.Market && j.ValidTable() && j.Take(2),"market");
                Assert(j.RollTravel(1) && j.Land(9) && j.tailwind && j.Reach==9 && j.RollTravel(1) &&
                    j.travel==1 && j.Reach==11 && j.ValidTable() && j.Land(10) && !j.tailwind && j.braked,"wind once");
            }
            if(i>=3 && Journey.StopAt(j.Gate-1)==StopKind.Rest)
                Assert(j.RollTravel(6) && j.Land(j.Gate-1) && j.braked,"stop to heal "+i);
            Assert(j.page==Page.Map && j.stage==i && j.Gate==gates[i] && !j.Enter() &&
                j.RollTravel(6) && j.Land(gates[i]) && j.ValidTable() && j.Enter(),"mandatory fight "+i);
            if(i==1) Assert(j.battle.heroes[1].Name=="Тина","named turtle in second fight");
            Assert(Sim.Fight(j.battle).win==1,"win on table "+i);
            Assert(j.Finish() && !j.Finish() && j.ValidTable() && !j.braked && j.coins==2*(i+1)+(i>0?1:0) &&
                j.HasTurtlePlan && j.party.Count==(i==0?1:i<=2?2:3),"victory on table "+i);
            if(i==0)
            {
                Assert(j.report.Contains("Ква") && j.party[0].level==2 && j.CanAssembleTurtle,"first victory report");
                foreach(string value in new[]{null,"","  ","<b>Я</b>","123"})
                    Assert(!j.RecruitTurtle(value) && j.party.Count==1,"reject invalid turtle name");
            }
            if(i<Journey.Last)
            {
                using var archive=new MemoryStream();
                var json=new DataContractJsonSerializer(typeof(Journey));
                json.WriteObject(archive,j);
                archive.Position=0;
                var loaded=(Journey)json.ReadObject(archive);
                Assert(loaded.ValidTable() && loaded.page==Page.Victory && !loaded.Finish() && !loaded.Enter() &&
                    loaded.ReturnToBoard() && !loaded.ReturnToBoard() && !loaded.Finish() && !loaded.Enter() &&
                    loaded.coins==j.coins && loaded.stage==j.stage && loaded.space==j.space && loaded.HasTurtlePlan &&
                    loaded.party.Select(f=>(f.kind,f.Name,f.level,f.xp,f.kit.Count)).SequenceEqual(
                        j.party.Select(f=>(f.kind,f.Name,f.level,f.xp,f.kit.Count))),"restored victory pays once "+i);
                if(i==2)
                {
                    Assert(j.HasPlan(Kind.Crane) && !j.party.Any(f=>f.kind==Kind.Crane) &&
                        j.Recruit(Kind.Crane,"Лето") && !j.Recruit(Kind.Crane,"Дубль"),"choose crane after square once");
                }
                if(i==0) Assert(loaded.CanAssembleTurtle && !loaded.HasTurtle,"unspent plan survives reload");
                Assert(j.page==Page.Victory && j.stage==i+1 && j.space==gates[i] && !j.Enter() &&
                    !j.RollTravel(1) && j.ReturnToBoard() && !j.ReturnToBoard() && j.ValidTable() &&
                    j.page==Page.Map,"acknowledge victory once "+i);
            }
        }
        Assert(j.page==Page.Crown && j.FoldCrown() && j.FoldCrown() && j.FoldCrown() &&
            j.ValidTable() && j.Continue() && j.stage==3 && j.space==11 && j.page==Page.Map && j.ValidTable(),
            "second lap after crown");
        foreach(var p in j.party.SelectMany(f=>f.kit).Concat(j.box)) p.plus=true;
        Assert(j.RollTravel(1) && j.Land(12) && j.page==Page.Map && j.RollTravel(1),"nothing to improve");
        j=new Journey(49){tabletop=true,stage=1,space=1};
        Assert(j.RollTravel(6) && j.travel==6 && j.Reach==7 && j.Land(3) && j.braked && j.ValidTable() &&
            j.RollTravel(5) && !j.Land(4) && j.Land(7) && j.ValidTable(),"one brake on second leg");
        Assert(!new Journey(1){space=1}.ValidTable() &&
            !new Journey(1){page=Page.Victory}.ValidTable() &&
            !new Journey(1){tabletop=true,page=Page.Victory}.ValidTable() &&
            !new Journey(1){tabletop=true,stage=1,space=2,page=Page.Victory}.ValidTable() &&
            !new Journey(1){tabletop=true,space=1,braked=true}.ValidTable() &&
            !new Journey(1){tabletop=true,space=4}.ValidTable() &&
            !new Journey(1){tabletop=true,stage=8}.ValidTable() &&
            !new Journey(1){tabletop=true,page=Page.Fork}.ValidTable() &&
            !new Journey(1){tabletop=true,stage=1,space=4,travel=1,page=Page.Upgrade}.ValidTable() &&
            !new Journey(1){tabletop=true,stage=2,space=6}.ValidTable() &&
            !new Journey(1){tabletop=true,space=3,travel=1}.ValidTable() &&
            !new Journey(1){tabletop=true,page=Page.Battle}.ValidTable() &&
            !new Journey(1){tabletop=true,page=Page.Market}.ValidTable() &&
            !new Journey(1){tabletop=true,travel=7}.ValidTable() &&
            !new Journey(1){tabletop=true,tailwind=true}.ValidTable() &&
            !new Journey(1){tabletop=true,braked=true}.ValidTable(),"invalid table saves");
    }

    static void AlbumAndSupply()
    {
        Work Piece(int n,Kind k,Sticker flags=Sticker.None,PaperStock stock=PaperStock.Plain) =>
            new Work{number=n,kind=k,stickers=flags,paper=stock,edition=Guid.NewGuid().ToString("N")};
        var j=new Journey(44){tabletop=true,stage=3,space=11};
        Assert(j.SaveWork(Piece(1,Kind.Frog)) && j.LinkWork(1,"Роса") && j.SaveWork(Piece(2,Kind.Frog)),
            "two distinct frog works");
        Assert(j.SaveWork(Piece(3,Kind.Turtle)) && j.LinkWork(3,"Тина") && j.collected==Journey.Pair &&
            j.SaveWork(Piece(4,Kind.Crane)) && j.LinkWork(4,"Соня") && !j.LinkWork(3,"Тина"),"only one invitation");
        j.OpenTurtleLetter();
        Assert(j.collected==Journey.Pair && j.ValidWorks() && !j.SaveWork(Piece(5,Kind.Lion)),"letter and locked lion");
        var frog=j.Owner(1);
        frog.Gain(3);
        frog.hp=6;
        var kit=frog.kit;
        Assert(j.SaveWork(Piece(1,Kind.Frog,Journey.Pair,PaperStock.Corrugated)) &&
            !j.SaveWork(Piece(2,Kind.Frog,Sticker.Thread)) && j.AvailableFor(3)==0 && j.ValidWorks(),"pair inventory");
        Assert(!j.SaveWork(Piece(1,Kind.Crane)) && !j.ForgetWork(1) && frog.hp==6 && frog.kit==kit &&
            !j.SaveWork(Piece(1,Kind.Frog,Sticker.Seal)),"do not overwrite type, health, kit or use an unearned seal");
        Assert(j.SaveWork(Piece(1,Kind.Frog)) && frog.hp==6 && j.LinkWork(2,"Роса") &&
            j.Owner(1)==null && j.Owner(2)==frog && frog.hp==6 && frog.kit==kit && j.party.Count==3,"switch by id");
        j.page=Page.Market;j.coins=4;
        Assert(!j.BuySticker(Sticker.Thread) && !j.BuySticker(Journey.Pair) && j.BuySticker(Sticker.Seal) &&
            j.coins==1 && !j.BuySticker(Sticker.Seal),"one purchase, no duplicates");
        Assert(j.SaveWork(Piece(2,Kind.Frog,Sticker.Seal)) && !j.SaveWork(Piece(3,Kind.Turtle,Sticker.Seal)) &&
            !j.SaveWork(Piece(2,Kind.Frog,Sticker.Seal|Sticker.Carbon)) && j.ValidWorks(),"one seal, three spaces");
        frog.hp=0;frog.active=false;
        Assert(j.SaveWork(Piece(2,Kind.Frog)) && frog.hp==0 && !frog.active &&
            j.SaveWork(Piece(3,Kind.Turtle,Sticker.Seal)) && j.Owner(3).stickers==Sticker.Seal &&
            j.ValidWorks(),"move seal, never resurrect");
        j.space=j.Gate;
        Assert(j.Enter() && !j.SaveWork(Piece(3,Kind.Turtle)) && !j.LinkWork(1,"Шанс") &&
            !j.ForgetWork(1),"paper frozen until next stop");
        foreach(var (stage,space,flag) in new[]{(1,1,Sticker.Carbon),(4,16,Sticker.Thread),(6,25,Sticker.Seal)})
        {
            var find=new Journey(10){tabletop=true,stage=stage,space=space};
            Assert(find.RollTravel(1) && find.Land(space+1) && find.collected==flag && find.box.Count==1,"pickup "+flag);
        }
    }

    static void CompareLetterAndShop()
    {
        foreach(bool letter in new[]{true,false})
        {
            var run=new Journey(9001){tabletop=true};
            Assert(run.RollTravel(1)&&run.Land(1)&&run.Enter()&&Sim.Fight(run.battle).win==1&&
                run.Finish()&&run.RecruitTurtle("Капля")&&run.ReturnToBoard(),"same first battle");
            // Counterfactual reward only in this test. All movement rolls and enemies stay fixed.
            if(!letter)run.collected=Sticker.Carbon;
            bool pair=(run.collected&Journey.Pair)==Journey.Pair;
            Assert(pair==letter&&run.coins==2&&run.RollTravel(6)&&run.Land(7)&&run.Enter()&&
                Sim.Fight(run.battle).win==1&&run.Finish()&&run.ReturnToBoard(),"same second battle, bank before shop");
            Assert(run.RollTravel(1)&&run.Land(8)&&run.page==Page.Market&&run.coins==4,"reach first shop");
            var offer=run.Offer(0);
            Assert((letter?run.Take(2):run.BuySticker(Sticker.Thread)) && run.collected==Journey.Pair &&
                run.coins==(letter?4:1),"pair before third battle");
            Console.WriteLine($"Reward {(letter?"letter":"shop")}: pair before fight {(pair?2:3)}, cost {4-run.coins}, " +
                $"coins left {run.coins}, first offer {offer}");
        }
    }

    static void RewindAndMail()
    {
        var j=new Journey(165){tabletop=true,stage=3,space=16,braked=true,coins=6};
        Assert(!j.RestartRoute() && j.space==16 && j.Unread(Kind.Turtle) && j.Unread(Kind.Crane),"mail on the bridge");
        Assert(!j.ReadPlan(Kind.Lion) && !j.ReadPlan(Kind.Frog) && j.ReadPlan(Kind.Turtle) &&
            !j.ReadPlan(Kind.Turtle) && !j.Unread(Kind.Turtle) && j.Unread(Kind.Crane),"read only the selected blueprint");
        j.party[0].Gain(2);
        var hero=j.party[0];
        Assert(j.Enter(),"enter before defeat");
        j.battle.heroes[0].hp=0;
        Assert(j.Finish() && j.page==Page.Lost && j.RestartRoute() && !j.RestartRoute(),"one return per defeat");
        Assert(j.ValidTable() && j.battle==null && j.space==0 && j.stage==0 && j.Gate==1 &&
            !j.braked && !j.tailwind && j.travel==0 && j.coins==6 && j.party[0]==hero && hero.level==2,"return to first space, keep collection");
        Assert(j.HasTurtlePlan && !j.Unread(Kind.Turtle) && j.Unread(Kind.Crane) && !j.HasPlan(Kind.Lion),
            "keep unread and read blueprints");
        Assert(j.RollTravel(5) && j.Land(1) && j.Enter(),"move from start after defeat");
        j.battle.foes[0].hp=0;
        Assert(j.Finish() && j.RewardPlan==Kind.Any && j.ReturnToBoard() && j.Unread(Kind.Crane),"repeat without a duplicate");
        var fresh=new Journey(165){tabletop=true,space=1};
        Assert(!fresh.HasTurtlePlan && !fresh.Unread(Kind.Turtle) && fresh.Enter(),"new game has empty inbox");
        fresh.battle.foes[0].hp=0;
        Assert(fresh.Finish() && fresh.RewardPlan==Kind.Turtle && fresh.Unread(Kind.Turtle),"first plan from real victory");
    }

    static void HelperStart()
    {
        Assert((int)Kind.Any==9 && (int)Item.Decree==39 && !Book.IsFighter(Kind.Any) &&
            !Book.IsFighter(Kind.Paper) && !Book.IsFighter((Kind)(-1)), "stable combat IDs");
        var j=Journey.StartTable(9001);
        Assert(j.tabletop && j.party.Single().At(0).id==Item.Wrench && j.HasPlan(Kind.Helper) &&
            !j.Unread(Kind.Helper) && !j.HasPlan(Kind.Frog) && !j.Recruit(Kind.Frog,"Ква"), "helper alone");
        bool Fight() => j.RollTravel(6) && j.Land(j.Gate) && j.Enter() && Sim.Fight(j.battle).win==1 && j.Finish();
        Assert(Fight() && j.RewardPlan==Kind.Turtle && !j.HasPlan(Kind.Frog) &&
            j.party[0].At(1).id==Item.Bolt && j.RecruitTurtle("Тина") && j.ReturnToBoard(), "unlock bolt and turtle");
        Assert(Fight() && j.RewardPlan==Kind.Frog && j.Unread(Kind.Frog) && !j.HasPlan(Kind.Crane) &&
            j.ReturnToBoard() && j.RollTravel(6) && j.Land(j.Gate) && j.Enter(), "defer frog");
        foreach(var hero in j.battle.heroes) hero.hp=0;
        Assert(j.Finish() && j.RestartRoute() && j.Unread(Kind.Frog) && j.ReadPlan(Kind.Frog) &&
            !j.ReadPlan(Kind.Frog) && j.ValidTable(), "keep frog mail after loss");
        Assert(Fight() && j.ReturnToBoard() && Fight() && j.RewardPlan==Kind.Any && !j.Unread(Kind.Frog) &&
            j.Recruit(Kind.Frog,"Ква") && !j.Recruit(Kind.Frog,"Ква"), "no duplicate after replay");
        j=new Journey(9001){tabletop=true};
        Assert(!j.HasPlan(Kind.Helper) && Fight() && j.RecruitTurtle("Тина") && j.ReturnToBoard() &&
            Fight() && j.RewardPlan==Kind.Helper && j.ReadPlan(Kind.Helper) && j.ValidTable() &&
            j.party[0].kind==Kind.Frog, "old starter retained");

        var b=Arena(1,2,4,6);
        var helper=b.heroes[0]=Sim.Build(Kind.Helper,4);
        b.heroes[1].hp-=5;
        Assert(b.Play(new Move(1,0,0,0,0)) && b.foes[0].crease==2 &&
            b.Play(new Move(2,0,2,1)) && b.dice[1]==4 && helper.shield==2 &&
            b.Play(new Move(3,0,1,1,0)) && b.foes[0].hp==5 && b.foes[0].weak==2, "wrench, wind up and bolt");
        Assert(b.Play(new Move(4,0,3,2,1)) && b.heroes[1].hp==b.heroes[1].max-2 &&
            b.heroes[1].shield==3, "repair one ally");
        b=Arena(5,6);
        helper=b.heroes[0]=new Figure(Kind.Helper);
        var wheel=helper.Learn(Item.Flywheel);
        Assert(b.Play(new Move(1,0,wheel.slot,0)) && wheel.charge==5 &&
            b.Play(new Move(2,0,wheel.slot,1)) && b.foes.All(f=>f.hp==f.max-6 && f.crease==2), "flywheel");
    }

    public static void Run()
    {
        HelperStart();
        RewindAndMail();
        TableRoute();
        DeferredTurtle();
        AlbumAndSupply();
        CompareLetterAndShop();
        foreach(int a in Enumerable.Range(1,3))
        foreach(int e in Enumerable.Range(1,3))
        {
            var b=new Battle(Sim.Line.Take(a).Select(k=>new Figure(k)).ToArray(),
                             Sim.Enemy.Take(e).Select(k=>new Figure(k)).ToArray(),41);
            Assert(b.Left==a+1,"start budget");
            b.End();
            Assert(b.Left==e+1,"enemy budget");
            var stats=Sim.Fight(b);
            Assert(b.Done && b.Won!=b.Lost,"size "+a+e);
        }
        var demo=Arena(6);
        demo.foes[1].hp=6;
        demo.priority=1;
        Assert(demo.Play(new Move(1,0,0,0,1)) && !demo.foes[1].Alive && demo.priority==-1 && demo.DefaultTarget==0,"finish priority");
        demo=Arena(6);
        foreach(var target in demo.foes) target.hp=4;
        Assert(demo.Play(new Move(1,2,0,0)) && demo.Won,"fan three");
        demo=Arena(6);
        demo.heroes[0].hp=2;
        Assert(demo.Play(new Move(1,1,0,0,0)) && demo.heroes[0].shield==7 && demo.heroes[0].power==1,"guard");
        demo.End();
        demo.dice[0]=6;
        Assert(demo.Play(new Move(demo.revision,1,0,0,0)) && demo.heroes[0].hp==2 && demo.heroes[0].shield==1,"guard 6");
        demo.End();
        Assert(demo.heroes[0].shield==0,"shield wears off");

        var b1=Arena(1,5);
        b1.priority=2;
        var hop=new Move(1,0,0,0,2);
        Assert(b1.Play(hop) && !b1.Play(hop) && b1.foes[2].hp==14 && b1.foes[2].crease==2,"mark 1");
        Assert(b1.Play(new Move(2,0,0,1,2)) && b1.foes[2].hp==7 && b1.foes[2].crease==0,"follow 5+2");
        b1.End();
        b1.heroes[1].hp=1;b1.heroes[1].blot=3;b1.heroes[1].shield=8;b1.heroes[1].Learn(Item.Foil);
        b1.heroes[2].blot=2;b1.heroes[2].Learn(Item.Foil);
        b1.End();
        Assert(b1.heroes[1].hp==0 && b1.heroes[1].shield==0 && b1.heroes[2].hp==15 &&
            b1.heroes[2].blot==1 && b1.heroes[2].shield==1 && b1.Left==3,"start order");
        Assert(!b1.Play(new Move(b1.revision,1,0,0,0)),"dead actor");
        b1.heroes[0].Learn(Item.Ink);
        b1.foes[1].blot=3;b1.dice[0]=3;
        Assert(b1.Play(new Move(b1.revision,0,1,0,1)) && b1.foes[1].blot==4,"blot cap");
        b1.priority=1;
        b1.foes[1].hp=4;b1.End();
        Assert(b1.foes[1].hp==0 && b1.priority==-1,"blot releases priority");

        var combo=Arena(1,4);
        combo.End();combo.dice=new[]{1,4,0,0,0,0};
        combo.foes[2].hp=0;combo.heroes[0].hp=9;
        var plan=Tactics.Choose(combo);
        var quick=Tactics.Choose(combo,Policy.Immediate);
        Console.WriteLine("AI 1,4 plan="+plan+" greedy="+quick);
        Assert(plan.HasValue && quick.HasValue,"AI alternatives");
        var planned=combo.Copy();
        var immediate=combo.Copy();
        Assert(planned.Team[plan.Value.Actor].At(plan.Value.Slot).id==Item.Dust &&
            immediate.Team[quick.Value.Actor].At(quick.Value.Slot).id==Item.Bite,"AI plans Dust before Bite");
        planned.Play(plan.Value);immediate.Play(quick.Value);
        planned.Play(Tactics.Choose(planned).Value);
        immediate.Play(Tactics.Choose(immediate,Policy.Immediate).Value);
        Assert(planned.Left==0 && immediate.Left==0 && !planned.heroes[0].Alive &&
            immediate.heroes[0].Alive,"setup secures knockout");
        combo.heroes[0].hp=4;
        combo.heroes[1].hp=combo.heroes[2].hp=0;
        var kill=Tactics.Choose(combo);
        Assert(kill.HasValue && combo.Preview(kill.Value).Lost,"finish immediately");

        foreach(var kind in Sim.Line.Append(Kind.Lion).Append(Kind.Helper))
        {
            var hero=new Figure(kind);
            for(int level=1;level<=5;level++)
            {
                Assert(hero.level==level && hero.hp==Book.Health[(int)kind]+3*(level-1) &&
                    hero.kit.Count==level && hero.kit.Last().id==Book.Lessons[(int)kind][level-1],"learn "+kind+level);
                if(level<5){hero.hp=1;hero.Gain(hero.Next);}
            }
        }
        foreach (var id in Enum.GetValues<Item>())
        {
            var c=Book.Get(id);
            if (!Figure.IsHero(c.Owner) && c.Owner!=Kind.Any) continue;
            var press=new Journey(317){page=Page.Upgrade};
            var owner=new Figure(c.Owner==Kind.Any?Kind.Frog:c.Owner);
            press.party.Clear();
            press.party.Add(owner);
            owner.kit.Clear();
            var equipped=owner.Learn(id);
            var expected=Book.Get(id,true);
            int room=owner.Room;
            Assert(press.Improve(equipped) && equipped.Card==expected && equipped.slot==0 &&
                owner.Room==room+c.Size-expected.Size && !press.Improve(equipped),"upgrade preview "+id);
        }
        foreach(Item id in Enum.GetValues<Item>())
        foreach(bool upgraded in new[]{false,true})
        {
            Card c=Book.Get(id,upgraded);
            var actor=new Figure(c.Owner==Kind.Any?Kind.Frog:c.Owner);
            actor.kit.Clear();
            var item=actor.Learn(id);
            item.plus=upgraded;
            if (c.Cost==0) continue;
            int a=c.Need==Need.High?5:c.Need==Need.Even?4:3;
            if (id==Item.Scissors) a=5;
            int second=c.Need==Need.Twins?a:4;
            var b=Arena(a,second,6);
            b.heroes[0]=actor;actor.hp-=4;
            b.foes[0].hp=b.foes[1].hp=25;
            if (c.Charge>0) item.charge=c.Charge-1;
            var action=new Move(b.revision,0,0,0,0,c.Cost==2?1:-1);
            string old=Sim.State(b);
            var preview=b.Preview(action);
            Assert(preview!=null && old==Sim.State(b),"pure preview "+id);
            Assert(b.Play(action) && Sim.State(preview)==Sim.State(b),"resolve "+id);
            Assert(!b.Play(action),"reject replay "+id);
            if (c.Cost==2) Assert(b.Left==1,"pair spent "+id);
            for (int d=1;d<=6;d++)
            for (int other=1;other<=6;other++)
            {
                bool valid=c.Need switch {
                    Need.MaxFive=>d<=5,Need.MinTwo=>d>=2,
                    Need.Low=>d<=3,Need.High=>d>=4,Need.Even=>d%2==0,Need.Odd=>d%2==1,
                    Need.Three=>d==3,Need.Different=>d!=other,Need.Twins=>d==other,_=>true};
                Assert(valid==c.Accepts(d,other),"rule "+id);
            }
        }
        var dice=Arena(3,6,1,1);
        var copy=dice.heroes[0].Learn(Item.Stamp);
        var split=dice.heroes[1].Learn(Item.Scissors);
        var secondCopy=dice.heroes[2].Learn(Item.Stamp);
        Assert(dice.Play(new Move(1,0,copy.slot,0)) && dice.Left==5 && dice.dice.Sum()==14,"copy +3");
        Assert(dice.Play(new Move(2,1,split.slot,1)) && dice.Left==6 && dice.dice.Sum()==14,"split preserves sum");
        Assert(!dice.Play(new Move(3,2,secondCopy.slot,0)) && dice.Left==6 && secondCopy.spent==0,"six cap");
        Assert(!dice.Play(new Move(3,0,copy.slot,0)) && copy.spent==1,"one use");
        Assert(dice.Reroll(1,3) && !dice.Reroll(1,4) && dice.Left==6,"one shared reroll");

        var carry=Arena(6);
        var leap=carry.heroes[0].Learn(Item.Leap);
        Assert(carry.Play(new Move(1,0,leap.slot,0,0)) && leap.charge==6 && carry.foes[0].hp==13,"no partial hit");
        carry.End(); carry.End(); carry.dice[0]=4;
        carry.Play(new Move(carry.revision,0,leap.slot,0,0));
        Assert(leap.charge==0 && leap.spent==3 && !carry.foes[0].Alive,"charge over rounds");
        var loop=Arena(1);
        foreach (var f in loop.heroes.Concat(loop.foes)) f.kit.Clear();
        while(!loop.Done && loop.round<30)
        {
            Assert(!loop.Choices().Any(),"empty hand");
            loop.End();
        }
        Assert(loop.Done,"fatigue ends stalemate");
        var journey=new Journey(121);
        var frog=journey.party[0];
        var turtle=new Figure(Kind.Turtle);
        journey.party.Add(turtle);
        var kit=frog.Learn(Item.Kite);
        var spare=frog.Learn(Item.Pencil);
        Assert(frog.Room==0 && !frog.Equip(kit,3) && !journey.Place(1,frog.kit[0],1),"slot limits");
        Assert(journey.Store(0,kit) && journey.Place(1,kit,2) && !journey.Place(0,kit,1),"transfer");
        journey.page=Page.Upgrade;
        Assert(journey.Improve(kit) && !journey.Improve(kit) && turtle.At(3)==null,"shrink");
        Assert(journey.Place(1,kit,3),"move slot");
        Assert(journey.Store(0,spare) && journey.Place(1,spare,2),"freed slot");

        var outfits=new Journey(60);
        var wearer=outfits.party[0];
        var first=wearer.kit[0];
        var focus=wearer.Learn(Item.Leap);
        var shield=wearer.Learn(Item.Foil);
        Assert(wearer.Room==0 && wearer.At(2)==wearer.At(3) && wearer.At(1)==shield && !wearer.Fits(focus,1),"one large two small");
        Assert(outfits.Store(0,first) && outfits.Store(0,shield) && wearer.Room==2,"stash");
        var wide=wearer.Learn(Item.Scissors);
        Assert(wide.slot==0 && wearer.Room==0 && outfits.Place(0,focus,2) && outfits.Place(0,wide,0),"two large fit side by side");
        Assert(outfits.Store(0,wide) && outfits.Store(0,focus) && outfits.Place(0,first,3),"partial layout");
        foreach(var id in new[]{Item.Ribbon,Item.Pencil,Item.Tongue}) wearer.Learn(id);
        Assert(wearer.Room==0 && wearer.At(3)==first,"four small");
        Assert(outfits.Enter() && !outfits.Store(0,first) && !outfits.Toggle(0),"frozen equipment");
        var bag=new Journey(41);
        var primary=bag.party[0];
        var tiny=primary.Learn(Item.Tongue);
        var large=primary.Learn(Item.Splash);
        var common=new Piece(Item.Pencil);
        bag.box.Add(common);
        var invited=new Figure(Kind.Crane);
        bag.party.Add(invited);
        var special=invited.Learn(Item.PaperCut);
        Assert(bag.Store(1,special),"remove large");
        bag.Pack();
        Assert(bag.PocketAt(special.pocket+1)==special && bag.PocketAt(common.pocket)==common,"shared backpack");
        Assert(!bag.MoveGear(0,special,0,false) && primary.At(0).id==Item.Hop,"wrong owner");
        Assert(bag.MoveGear(0,tiny,0,false) && primary.At(1).id==Item.Hop,"exchange active");
        Assert(bag.MoveGear(0,large,1,false) && primary.At(0)==large && primary.At(1)==large &&
            primary.At(2)==tiny && primary.At(3).id==Item.Hop,"swap column");
        Assert(bag.MoveGear(0,large,9,true) && large.pocket==8 && primary.At(0)==null,"snap bag");
        Assert(bag.MoveGear(0,large,3,false) && primary.At(2)==large && primary.At(3)==large &&
            bag.PocketAt(8)==tiny && bag.PocketAt(9).id==Item.Hop,"exchange with two small");
        Assert(!bag.MoveGear(0,large,special.pocket+1,true) && primary.At(2)==large &&
            bag.PocketAt(special.pocket)==special,"invalid exchange leaves both grids intact");
        Assert(bag.MoveGear(0,large,9,true) && large.pocket==8 && primary.At(2)==tiny &&
            primary.At(3).id==Item.Hop,"reverse exchange with two small");
        Assert(bag.MoveGear(0,large,2,false) && bag.PocketAt(8)==tiny,"reverse exchange restored");
        Assert(bag.DropCell(0,common,3,false)==3 && bag.MoveGear(0,common,3,false) &&
            primary.At(3)==common && primary.At(2)==null && large.slot<0,"small over tall");
        Assert(bag.MoveGear(0,common,15,true) && bag.MoveGear(0,tiny,15,true) && bag.PocketAt(15)==tiny &&
            bag.PocketAt(8)==common,"backpack positions");
        Assert(bag.MoveGear(1,common,3,false) && invited.At(3)==common,"transfer to another hero");
        Assert(bag.MoveGear(0,tiny,3,false) && primary.At(3)==tiny,"sparse layout");
        Assert(bag.Enter() && bag.battle.heroes[0].At(0)==null && bag.battle.heroes[0].At(3).id==Item.Tongue &&
            !bag.MoveGear(0,tiny,0,true),"battle copies grid");
        var masks=Arena(3,3,6);
        masks.heroes[2].Learn(Item.PaperCut);
        var center=new Move(1,2,2,0,1);
        var edge=new Move(1,2,2,0,0);
        Assert(masks.Mask(center)==7 && masks.Mask(edge)==3,"center and edge");
        Assert(masks.Play(center) && masks.foes.Select(f=>f.hp).SequenceEqual(new[]{10,10,12}),"neighbour damage");
        var splash=masks.heroes[0].Learn(Item.Splash);
        Assert(masks.Mask(new Move(2,0,splash.slot,2))==3 && masks.DefaultTarget==0,"weakest tie left");
        masks.heroes[1].Learn(Item.Star);
        var random=new Move(2,1,1,1);
        int prior=masks.draws;
        Assert(masks.Mask(random)==7 && masks.Preview(random)!=null && masks.draws==prior,"uncertain preview");
        Assert(masks.Play(random) && masks.draws==prior+1 && masks.foes.Sum(f=>f.hp)==27,"one random hit");
        var emergency=Arena(2,2,2);
        var tape=emergency.heroes[2].Learn(Item.Bandage);
        emergency.heroes[1].hp=3;
        for(int i=0;i<2;i++)
        {
            emergency.dice[0]=2;
            Assert(emergency.Play(new Move(emergency.revision,2,tape.slot,0,1)),"heal once");
            Assert(!emergency.Play(new Move(emergency.revision,2,tape.slot,1,1)),"heal cooldown");
            emergency.End();emergency.End();
        }
        emergency.dice[0]=2;
        Assert(tape.heals==2 && emergency.heroes[1].hp==9 &&
            !emergency.Play(new Move(emergency.revision,2,tape.slot,0,1)),"heal cap");
        Assert(Journey.PageSize==5*4,"five columns of four pockets");
        for (int face=1;face<=6;face++)
        {
            Assert(Book.Get(Item.Pencil).Accepts(face)==(face<6),"pencil socket");
            Assert(Book.Get(Item.Scissors,true).Accepts(face)==(face>=2),"improved scissors socket");
        }
        var wind=Arena(2);
        var tail=wind.heroes[2].Learn(Item.Tailwind);
        var flip=new Move(wind.revision,2,tail.slot,0);
        Assert(wind.Mask(flip)==4 && wind.Preview(flip).heroes[2].power==1,"tailwind owner preview");
        var swap=new Journey(209);
        var lower=new Piece(Item.Pencil) { pocket=1 };
        var tall=new Piece(Item.Scissors) { pocket=2 };
        swap.box.Add(lower);
        swap.box.Add(tall);
        int lowerCell=swap.DropCell(0,lower,2,true);
        Assert(swap.MoveGear(0,lower,2,true) && lower.pocket==3 && tall.pocket==0 && lowerCell==3,
            "small gear must preview the lower pocket after a column swap");
        var mixed=new Journey(209);
        mixed.party.Add(new Figure(Kind.Turtle));
        mixed.party.Add(new Figure(Kind.Crane));
        foreach(var actor in mixed.party) actor.Gain(16);
        foreach(var id in Book.Loot.Concat(Book.Loot)) mixed.box.Add(new Piece(id));
        mixed.Pack();
        var rng=new Random(mixed.seed);
        var all=mixed.party.SelectMany(f=>f.kit).Concat(mixed.box).ToArray();
        var last=all.Last();
        Assert(last.pocket>=Journey.PageSize && mixed.MoveGear(0,last,1,true) &&
            mixed.PocketAt(1)==last,"swap across backpack pages");
        for(int i=0;i<512;i++)
        {
            var gear=all[rng.Next(all.Length)];
            int owner=gear.slot<0?rng.Next(3):mixed.party.FindIndex(f=>f.kit.Contains(gear));
            bool store=rng.Next(2)==1;
            var before=all.Select(p=>(p.slot,p.pocket)).ToArray();
            int dest=rng.Next(store?48:4);
            int drop=mixed.DropCell(owner,gear,dest,store);
            Assert(before.SequenceEqual(all.Select(p=>(p.slot,p.pocket))),"preview moved gear");
            bool moved=mixed.MoveGear(owner,gear,dest,store);
            Assert(drop==(moved?(store?gear.pocket:gear.slot):-1),"preview and drop disagree 209/"+i);
            bool stable=moved || before.SequenceEqual(all.Select(p=>(p.slot,p.pocket)));
            var items=mixed.party.SelectMany(f=>f.kit).Concat(mixed.box).ToArray();
            bool exact=items.Length==all.Length && items.Distinct().Count()==all.Length && all.All(items.Contains);
            bool worn=mixed.party.All(f=>f.kit.All(p=>p.slot<0 ||
                (p.pocket<0 && p.slot==p.Anchor(p.slot) && f.At(p.slot)==p && f.At(p.slot+p.Card.Size-1)==p &&
                 (p.Card.Owner==f.kind || p.Card.Owner==Kind.Any) && f.kit.Count(q=>q.id==p.id)==1)));
            bool stored=mixed.Backpack().All(p=>p.slot<0 && p.pocket==p.Anchor(p.pocket) &&
                mixed.PocketAt(p.pocket)==p && mixed.PocketAt(p.pocket+p.Card.Size-1)==p);
            Assert(stable && exact && worn && stored,"bag invariant 209/"+i);
        }

        var tide=Arena(1,3);
        var current=tide.heroes[1].Learn(Item.Current);
        foreach(var f in tide.heroes) { f.hp-=6;f.power=3; }
        Assert(tide.Play(new Move(1,1,current.slot,0,-1,1)) &&
            tide.heroes.All(x=>x.hp==x.max-2 && x.power==4),"team heal and boost cap");
        var foil=Arena(6);
        foil.heroes[2].Learn(Item.Foil).plus=true;
        foil.heroes[2].blot=2;
        foil.End();foil.End();
        Assert(foil.heroes[2].hp==15 && foil.heroes[2].shield==2,"foil after ink");
        var flow=new Journey(49);
        flow.Enter();
        flow.battle.foes[0].hp=0;
        Assert(flow.Finish() && !flow.Finish() && flow.coins==2 && flow.stage==1 && flow.page==Page.Fork,"single advance to fork");
        Assert(flow.HasTurtle && !flow.HasTurtlePlan && !flow.RecruitTurtle("Тина"),"automatic legacy turtle");
        Assert(!flow.Take(0) && !flow.Take(2) && flow.coins==2 && flow.box.Count==0,"no post-battle loot");
        Assert(flow.Visit(1) && flow.Improve(flow.party[0].At(0)) && flow.Enter(),"next battle");
        flow.battle.heroes[0].hp=0;flow.battle.foes[0].hp=0;flow.Finish();
        Assert(flow.party[0].hp==0 && flow.party[0].pendingXp>0,"pending XP");
        Assert(flow.Visit(2) && flow.Letter(true),"help from neighbors");
        Assert(flow.party[0].Alive && flow.party[0].pendingXp==0,"letter");
        var stall=new Journey(49){stage=3,page=Page.Fork,coins=2};
        Assert(stall.Visit(2) && !stall.Take(0) && !stall.Take(1) && stall.coins==2 &&
            stall.box.Count==0 && stall.page==Page.Market,"insufficient funds");
        stall.coins=3;
        var offer=stall.Offer(1);
        Assert(stall.Take(1) && !stall.Take(1) && stall.page==Page.Map && stall.coins==0 &&
            stall.box.Single().id==offer && stall.stage==3,"last coins buy one item");
        var skip=new Journey(49){stage=6,page=Page.Fork,coins=3};
        Assert(skip.Visit(2) && skip.Take(2) && skip.page==Page.Map && skip.coins==3 && skip.box.Count==0,"leave stall");
        var find=new Journey(49){stage=1,page=Page.Fork};
        var found=find.Offer(2);
        Assert(find.Visit(2) && find.box.Single().id==found && !find.Visit(2),"find once");
        var loss=new Journey(49);
        loss.Enter();
        loss.battle.heroes[0].hp=0;
        Assert(loss.Finish() && loss.page==Page.Lost && loss.coins==0 && loss.stage==0 && !loss.Finish(),"no reward on defeat");
        int successful=0;
        for(int i=0;i<5;i++)
        {
            var end=new Journey(608+i);
            while(end.stage<=Journey.Last)
            {
                Assert(end.Enter(),"can start");
                Sim.Fight(end.battle);
                Assert(end.Finish(),"can settle");
                if(end.page==Page.Lost) break;
                if(end.page==Page.Crown)
                {
                    successful++;
                    end.FoldCrown();end.FoldCrown();end.FoldCrown();
                    Assert(end.page==Page.Won && !end.FoldCrown() && end.party.Count==4,"crown");
                    Assert(end.Continue() && end.Visit(0) && end.Toggle(0) && end.Toggle(3) && end.Enter(),"lion");
                    break;
                }
                Assert(end.Visit(0),"rest after victory");
            }
        }
        Assert(successful>0,"complete route");
        MarketRoute(0);
        MarketRoute(1);
        Console.WriteLine(checks+" rule checks passed.");
    }
}
