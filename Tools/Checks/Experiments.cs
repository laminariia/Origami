using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using Origami.Core.Dice;

static class Experiments
{
    static Battle Fixture(Kind hero,Item[] kit, int seed,int level=3,bool plus=false,int other=0)
    {
        var f=Figure.IsHero(hero)?Sim.Build(hero,level):new Figure(hero);
        f.kit.Clear();
        foreach(var id in kit)
        {
            var item=f.Learn(id);
            item.plus=plus;
            if (item.slot<0 && item.plus)
                for(int j=0;j<4;j++) if (f.Equip(item,j)) break;
            if (item.slot<0) throw new Exception("too many "+id);
        }
        var partner=Sim.Build(hero==Kind.Crane?Kind.Frog:Kind.Crane,3);
        var group=new[]{f,partner};
        if (other==1) group=new[]{partner,f};
        group[0].hp-=5;group[1].hp-=5;
        return new Battle(group,Journey.Encounter(3,seed),seed);
    }

    static int Best(Battle b,int actor=-1)
    {
        int max=0;
        foreach(var move in b.Choices(actor))
        {
            var card=b.Team[move.Actor].At(move.Slot).Card;
            if(card.Id==Item.Pinwheel || card.Aim==Aim.Random) continue;
            var after=b.Preview(move);
            int value=Tactics.Value(b,move,after);
            int score=value+(after.Done?0:Best(after,actor));
            max=Math.Max(max,score);
        }
        return max;
    }

    // Search the full deterministic remainder of a small turn. This deliberately
    // measures damage directly, independently of the two-action policy's score.
    static int MaxDamage(Battle b)
    {
        int best=b.foes.Sum(f=>f.max-f.hp);
        foreach(var action in b.Choices()) best=Math.Max(best,MaxDamage(b.Preview(action)));
        return best;
    }

    static void SetupTurns(string folder)
    {
        using var output=new StreamWriter(Path.Combine(folder,"setup.csv"));
        output.WriteLine("item,hand,without,with,policyDamage");
        foreach (var item in new[]{Item.Stamp,Item.Scissors,Item.Pride})
        {
            var frog=new Figure(Kind.Frog);
            var lion=new Figure(Kind.Lion);
            bool boost=item==Item.Pride;
            if (!boost) frog.Gain(2);
            else { lion.Gain(2); lion.Equip(lion.At(1),-1); }
            var b=new Battle(boost?new[]{frog,lion}:new[]{frog},new[]{new Figure(Kind.Pin)},97);
            b.dice=boost?new[]{1,6,6,0,0,0}:new[]{item==Item.Stamp?3:6,0,0,0,0,0};
            string roll=string.Concat(b.dice.Where(x=>x>0));
            int without=MaxDamage(b);
            if (boost) b.heroes[1].Equip(b.heroes[1].kit[1],1);
            else b.heroes[0].Learn(item);
            int equipped=MaxDamage(b);
            if (equipped!=(boost?16:12) || without>=(boost?16:12)) throw new Exception("Setup "+item);
            while(!b.Done && Tactics.Choose(b) is Move action)
                if (!b.Play(action)) throw new Exception("Plan "+item);
            output.WriteLine($"{item},{roll},{without},{equipped},{b.foes[0].max-b.foes[0].hp}");
        }
    }

    static void Hands(string folder)
    {
        using var output=new StreamWriter(Path.Combine(folder,"hands.csv"));
        output.WriteLine("item,plus,dice,total,legal,meaningful");
        foreach(Item id in Enum.GetValues<Item>())
        foreach(bool plus in new[]{false,true})
        {
            var c=Book.Get(id,plus);
            if (!Figure.IsHero(c.Owner) && c.Owner!=Kind.Any && plus) continue;
            int hand=0;
            for(int n=2;n<=4;n++)
            {
                int legal=0,useful=0;
                hand=(int)Math.Pow(6,n);
                var k=c.Owner==Kind.Any?Kind.Frog:c.Owner;
                var b=Fixture(k,new[]{id},116,3,plus);
                for(int code=0;code<hand;code++)
                {
                    Array.Clear(b.dice);
                    int z=code;
                    for(int j=0;j<n;j++){b.dice[j]=1+z%6;z/=6;}
                    bool any=false,good=false;
                    foreach(var m in b.Choices(0))
                    {
                        any=true;
                        if (Tactics.Value(b,m,b.Preview(m))>0){good=true;break;}
                    }
                    if(any)legal++;
                    if(good)useful++;
                }
                output.WriteLine($"{id},{plus},{n},{hand},{legal},{useful}");
            }
        }
        using var pairs=new StreamWriter(Path.Combine(folder,"pairs.csv"));
        pairs.WriteLine("condition,combos,exact_plan_beats_solo,ties,small_wins,large_wins,loadout_ties");
        for (int wound=0;wound<3;wound++)
        {
            int team=0,small=0,big=0;
            for(int i=0;i<216;i++)
            {
                Battle With(params Item[] kit)
                {
                    var b=Fixture(Kind.Frog,kit,1);
                    b.heroes[0].hp=wound==2?2:b.heroes[0].max-6*wound;
                    b.heroes[1].hp=wound==2?2:b.heroes[1].max-6*wound;
                    b.dice=new[]{i%6+1,i/6%6+1,i/36+1,0,0,0};
                    return b;
                }
                var many=With(Item.Hop,Item.Stitch,Item.Bandage);
                var one=With(Item.Hop,Item.Kite);
                int a=Best(many),z=Best(one);
                if(a>Math.Max(Best(many,0),Best(many,1))) team++;
                if(a>z) small++;else if(a<z)big++;
            }
            pairs.WriteLine($"{wound},{216},{team},{216-team},{small},{big},{216-small-big}");
        }
    }

    public static void Run(string folder,int first,int count)
    {
        Directory.CreateDirectory(folder);
        Hands(folder);
        SetupTurns(folder);
        using var csv=new StreamWriter(Path.Combine(folder,"kit.csv"));
        csv.AutoFlush=true;
        csv.WriteLine("kind,item,upgrade,n,wins,avgTurns,hpLost,healed,blocked,equippedTurns,legalTurns,uses");
        var roles=new[]{Kind.Frog,Kind.Turtle,Kind.Crane,Kind.Lion};
        foreach(var role in roles)
        {
            foreach(var id in Book.Lessons[(int)role].Concat(Book.Loot))
            foreach(bool plus in new[]{false,true})
            {
                var starter=Book.Lessons[(int)role][0];
                var stats=new List<Sim.Stats>();
                for(int seed=first;seed<first+count;seed++)
                {
                    var kit=id==starter?new[]{id}:new[]{starter,id};
                    var f=Fixture(role,kit,seed,5);
                    var hero=f.heroes[0];
                    var card=hero.kit.Last();
                    card.plus=plus;
                    if (hero.Room>=1 && id!=Item.Stitch) hero.Learn(Item.Stitch);
                    if (id==Item.Foil && plus) hero.shield=2;
                    var s=Sim.Fight(f,Policy.Plan);
                    stats.Add(s);
                }
                int i=(int)id;
                csv.WriteLine(FormattableString.Invariant($"{role},{id},{plus},{count},{stats.Sum(x=>x.win)},{stats.Average(x=>x.turns):F2},{stats.Average(x=>x.hurt):F2},{stats.Average(x=>x.heal):F2},{stats.Average(x=>x.guard):F2},{stats.Sum(x=>x.equipped[i])},{stats.Sum(x=>x.legal[i])},{stats.Sum(x=>x.use[i])}"));
            }
        }
    }
}
