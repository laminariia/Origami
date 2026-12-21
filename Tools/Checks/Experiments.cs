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

    // Compare disjoint plans. Keep the unrestricted score for the separate loadout test.
    static (int best,int solo,int team,int soloDamage,int teamDamage) Best(Battle start)
    {
        int best=0,solo=int.MinValue,team=int.MinValue,soloDamage=-1,teamDamage=-1;
        void Visit(Battle b,int actors,int score)
        {
            best=Math.Max(best,score);
            if (b.Left==0 || b.Done)
            {
                int damage=b.foes.Sum(f=>f.max-f.hp);
                if ((actors & (actors-1))==0)
                {
                    solo=Math.Max(solo,score);
                    soloDamage=Math.Max(soloDamage,damage);
                }
                else
                {
                    team=Math.Max(team,score);
                    teamDamage=Math.Max(teamDamage,damage);
                }
                return;
            }
            foreach(var move in b.Choices())
            {
                var card=b.Team[move.Actor].At(move.Slot).Card;
                if(card.Id==Item.Pinwheel || card.Aim==Aim.Random) continue;
                var after=b.Preview(move);
                Visit(after,actors | (1<<move.Actor),score+Tactics.Value(b,move,after));
            }
        }
        Visit(start,0,0);
        return (best,solo,team,soloDamage,teamDamage);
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
        pairs.WriteLine("partner,foes,condition,kit,combos,team_wins,solo_wins,ties,only_team,only_solo,neither,team_damage,solo_damage,equal_damage,small_wins,large_wins,loadout_ties");
        foreach (var partner in new[]{Kind.Crane,Kind.Turtle})
        for (int foes=1;foes<=2;foes++)
        for (int wound=0;wound<3;wound++)
        {
            var plans=new (int team,int solo,int ties,int onlyTeam,int onlySolo,int neither,int teamHP,int soloHP,int sameHP)[2];
            int small=0,big=0;
            for(int i=0;i<216;i++)
            {
                Battle With(params Item[] kit)
                {
                    var b=Fixture(Kind.Frog,kit,1);
                    if (foes==1) b.foes=new[]{b.foes[0]};
                    if (partner!=Kind.Crane) b.heroes[1]=Sim.Build(partner,3);
                    foreach(var f in b.heroes) f.hp=wound==2?2:f.max-6*wound;
                    b.dice=new[]{i%6+1,i/6%6+1,i/36+1,0,0,0};
                    return b;
                }
                var scores=new[]{Best(With(Item.Hop,Item.Stitch,Item.Bandage)),Best(With(Item.Hop,Item.Kite))};
                for (int k=0;k<2;k++)
                {
                    var a=scores[k];
                    ref var counts=ref plans[k];
                    if (a.solo==int.MinValue && a.team==int.MinValue) counts.neither++;
                    else if (a.solo==int.MinValue) counts.onlyTeam++;
                    else if (a.team==int.MinValue) counts.onlySolo++;
                    else if (a.team>a.solo) counts.team++;
                    else if (a.solo>a.team) counts.solo++;
                    else counts.ties++;
                    if (a.soloDamage<0 || a.teamDamage<0) continue;
                    if (a.soloDamage>a.teamDamage) counts.soloHP++;
                    else if (a.teamDamage>a.soloDamage) counts.teamHP++;
                    else counts.sameHP++;
                }
                if(scores[0].best>scores[1].best) small++;
                else if(scores[0].best<scores[1].best) big++;
            }
            for (int k=0;k<plans.Length;k++)
            {
                var (team,solo,ties,onlyTeam,onlySolo,neither,teamHP,soloHP,sameHP)=plans[k];
                if (team+solo+ties+onlyTeam+onlySolo+neither!=216 || teamHP+soloHP+sameHP!=team+solo+ties)
                    throw new Exception("Incomplete hand comparison");
                pairs.WriteLine($"{partner},{foes},{wound},{k},216,{team},{solo},{ties},{onlyTeam},{onlySolo},{neither},{teamHP},{soloHP},{sameHP},{small},{big},{216-small-big}");
            }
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
