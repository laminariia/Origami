using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Origami.Core.Dice;

static class Loadouts
{
    static readonly Dictionary<Kind,Item[][]> Options = new()
    {
        [Kind.Frog] = new[]
        {
            new[]{Item.Hop,Item.Tongue,Item.Spring,Item.Ink},
            new[]{Item.Hop,Item.Leap,Item.Pencil},
            new[]{Item.Splash,Item.Tongue,Item.Hop}
        },
        [Kind.Turtle] = new[]
        {
            new[]{Item.Shell,Item.Bash,Item.Kite},
            new[]{Item.Patch,Item.Shell,Item.Canopy},
            new[]{Item.Shell,Item.Current,Item.Bash}
        },
        [Kind.Crane] = new[]
        {
            new[]{Item.Fan,Item.Tailwind,Item.Beak},
            new[]{Item.PaperCut,Item.Beak,Item.Pencil},
            new[]{Item.Flight,Item.Tailwind,Item.Beak}
        },
        [Kind.Lion] = new[]
        {
            new[]{Item.Roar,Item.Claw,Item.Pride,Item.Bandage},
            new[]{Item.Roar,Item.Pride,Item.Mane},
            new[]{Item.Roar,Item.Dawn,Item.Pride,Item.Pencil}
        }
    };

    static Figure Equip(Kind hero,params Item[] ids)
    {
        var f=Sim.Build(hero,5,false);
        f.kit.Clear();
        foreach(var id in ids)
            if (f.Learn(id).slot<0) throw new Exception("Footprint "+id);
        f.hp-=6;
        return f;
    }

    static void Record(TextWriter writer,string name,Kind k,int first,int count,
                       Func<int,Battle> encounter,Item tracked)
    {
        var results=new List<Sim.Stats>();
        for(int seed=first;seed<first+count;seed++) results.Add(Sim.Fight(encounter(seed)));
        int slot=(int)tracked;
        writer.WriteLine(FormattableString.Invariant($"{name},{k},{tracked},{count},{results.Sum(x=>x.win)},{results.Average(x=>x.turns):F2},{results.Average(x=>x.hurt):F2},{results.Average(x=>x.heal):F2},{results.Average(x=>x.guard):F2},{results.Sum(x=>x.legal[slot])},{results.Sum(x=>x.use[slot])},{results.Sum(x=>x.by[0])},{results.Sum(x=>x.by[1])},{results.Sum(x=>x.by[2])}"));
    }

    public static void Run(string folder,int first,int count)
    {
        Directory.CreateDirectory(folder);
        using var csv=new StreamWriter(Path.Combine(folder,"builds.csv"));
        csv.WriteLine("case,hero,watch,n,wins,turns,taken,healed,blocked,legalTurns,uses,paid1,paid2,paid3");
        using var turns=new StreamWriter(Path.Combine(folder,"turns.txt"));
        foreach(var (kind,options) in Options)
        {
            Kind partner=kind==Kind.Frog?Kind.Lion:Kind.Frog;
            foreach(var (kit,index) in options.Select((k,i)=>(k,i)))
            {
                Battle Fight(int seed)
                {
                    var pair=new[]{Equip(kind,kit),Equip(partner,Options[partner][0])};
                    return new Battle(pair,Journey.Encounter(5,seed),seed);
                }
                Record(csv,"build"+index,kind,first,count,Fight,kit[1]);
                foreach(bool injured in new[]{false,true})
                {
                    var b=Fight(first);
                    b.dice=injured?new[]{1,1,6,0,0,0}:new[]{3,3,6,0,0,0};
                    if (injured) b.heroes[1].hp=2;
                    turns.Write($"{kind}/{index} {string.Concat(b.dice.Take(3))} {partner}={b.heroes[1].hp} vs {string.Join('/',b.foes.Select(f=>f.kind))}  ");
                    while(!b.Done && Tactics.Choose(b) is Move m)
                    {
                        turns.Write($"{b.Team[m.Actor].kind}.{b.Team[m.Actor].At(m.Slot).id}({b.dice[m.Die]}{(m.Other>=0?","+b.dice[m.Other]:"")})>{m.Target} ");
                        if(!b.Play(m)) throw new Exception("Invalid demonstration");
                    }
                    turns.WriteLine("end="+Sim.State(b));
                }
            }
        }
        foreach(var firstHero in new[]{Kind.Frog,Kind.Lion})
        {
            var row=new[]{firstHero,Kind.Turtle,Kind.Crane};
            foreach(int carrier in new[]{-1,0,1,2})
                Record(csv,"transfer"+firstHero,carrier<0?Kind.Any:row[carrier],first,count,seed=>
                {
                    var team=row.Select((k,i)=>i==carrier?
                        Equip(k,Book.Lessons[(int)k][0],Item.Stitch):
                        Equip(k,Book.Lessons[(int)k][0])).ToArray();
                    return new Battle(team,Journey.Encounter(5,seed),seed);
                },Item.Stitch);
            foreach(int common in new[]{0,1,2})
                Record(csv,"package"+common,firstHero,first,count,seed=>
                {
                    var team=row.Select(k=>common==0 ? Equip(k,Options[k][0]) :
                        common==1 ? Equip(k,Book.Lessons[(int)k][0],Item.Stitch,Item.Bandage) :
                        Equip(k,Item.Kite,Item.Stitch,Item.Bandage)).ToArray();
                    return new Battle(team,Journey.Encounter(7,seed),seed);
                },common==0?Book.Lessons[(int)firstHero][0]:Item.Stitch);
        }
    }
}
