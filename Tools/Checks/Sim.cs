using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.IO;
using Origami.Core.Dice;

static class Sim
{
    public static Figure Build(Kind kind, int level, bool attack = true)
    {
        var f = new Figure(kind);
        while (f.level < level) f.Gain(f.Next);
        if (kind == Kind.Turtle && level < 3) f.Learn(Item.Kite);
        if (level >= 4 && attack)
        {
            if (kind == Kind.Crane) { f.kit[1].slot = -1; f.kit[0].slot = -1; f.Equip(f.kit[3], 0); }
            if (kind == Kind.Turtle) { f.kit[1].slot = -1; f.Equip(f.kit[2], 1); f.Equip(f.kit[3], 2); }
        }
        return f;
    }
    public static readonly Kind[] Line = { Kind.Frog, Kind.Turtle, Kind.Crane };
    public static readonly Kind[] Enemy = { Kind.Broom, Kind.Pin, Kind.Eraser };

    public sealed class Stats
    {
        public int win, turns, dice, spent, hits, hurt, heal, guard, idle, stuck, moves, focused, usefulMoves;
        public int[] by = new int[3];
        static readonly int ItemCount = Enum.GetValues<Item>().Length;
        public int[] equipped = new int[ItemCount], legal = new int[ItemCount], use = new int[ItemCount];
        public override string ToString() => $"win={win} t={turns} dmg={hits} hpLost={hurt} used={spent}/{dice}";
    }
    public static string State(Battle b)
    {
        string Group(Figure[] row) => string.Join(" ", row.Select(f =>
            $"{f.kind}:{f.hp}/{f.max}.{f.shield}.{f.crease}.{f.blot}.{f.weak}.{f.power}[" +
            string.Join(",", f.kit.Where(p => p.slot >= 0).Select(p => $"{p.id}{(p.plus ? "+" : "")}:{p.slot}.{p.spent}.{p.charge}.{p.heals}")) + "]"));
        return $"{b.seed}:{b.round}{(b.enemy ? "E" : "P")}.{b.revision} r{b.rerolls} d{b.draws} " +
            $"{string.Concat(b.dice)} {Group(b.heroes)} | {Group(b.foes)}";
    }

    public static Stats Fight(Battle b, Policy policy = Policy.Plan, TextWriter log = null,
                              Policy opposition = Policy.Plan, int budget = 0)
    {
        var s = new Stats();
        int count = 0;
        while (!b.Done)
        {
            if (++count > 60) throw new Exception("no terminal state: " + State(b));
            bool player = !b.enemy;
            int budgetSize = budget == 4 ? 4 : 1 + b.Living(b.Team);
            if (player && budget != 0)
            {
                for (int i = 0; i < 6; i++) b.dice[i] = i < budgetSize ? 1 + Battle.Roll(b.seed,b.round,b.enemy,i) : 0;
                b.draws = budgetSize;
            }
            int useful = 0, actors = 0, steps = 0;
            Policy tactic = player ? policy : opposition;
            if (player)
            {
                s.turns++; s.dice += b.Left;
                foreach (var f in b.Team.Where(f => f.Alive))
                    foreach (var p in f.kit.Where(p => p.slot >= 0))
                    {
                        int id=(int)p.id;
                        s.equipped[id]++;
                        if (p.Card.Cost==0) { s.legal[id]++;s.use[id]++; }
                    }
            }
            log?.WriteLine(State(b));
            bool any = false;
            var available = new ulong[3];
            int focus = -1;
            if (tactic == Policy.Focus)
            {
                int best = -1;
                for (int i = 0; i < b.Team.Length; i++)
                {
                    if (!b.Team[i].Alive) continue;
                    var copy = b.Copy();
                    int total = 0;
                    for (int k = 0; k < 8 && !copy.Done; k++)
                    {
                        var solo = Tactics.Choose(copy, Policy.Immediate, i);
                        if (!solo.HasValue) break;
                        var next = copy.Preview(solo.Value);
                        var item = copy.Team[i].At(solo.Value.Slot).Card;
                        total += Tactics.Value(copy, solo.Value, next);
                        if (item.Aim == Aim.Random || item.Id == Item.Pinwheel) break;
                        copy = next;
                    }
                    if (total > best) { best = total; focus = i; }
                }
            }
            while (!b.Done && b.Left > 0)
            {
                if (++steps > 32) throw new Exception("activation loop");
                if (log != null) log.WriteLine("legal " + string.Join(" ", b.Choices()));
                if (player)
                    foreach (var m in b.Choices())
                    {
                        any = true;
                        int index = (int)b.Team[m.Actor].At(m.Slot).id;
                        if ((available[m.Actor] & 1UL << index) != 0) continue;
                        s.legal[index]++;
                        available[m.Actor] |= 1UL << index;
                    }
                var choice = Tactics.Choose(b, tactic, focus);
                int low = Tactics.RerollIndex(b);
                if (!choice.HasValue && low >= 0)
                {
                    if (!b.Reroll(low, b.revision)) throw new Exception("invalid reroll");
                    log?.WriteLine("reroll " + low + " => " + State(b));
                    continue;
                }
                if (!choice.HasValue) break;
                var action = choice.Value;
                var gear = b.Team[action.Actor].At(action.Slot).Card;
                int dice = b.Left;
                if (player)
                {
                    s.moves++; s.by[action.Actor] += gear.Cost; s.use[(int)gear.Id]++;
                    actors |= 1 << action.Actor;
                    if (gear.Id == Item.Stamp || gear.Id == Item.Scissors) s.dice++;
                }
                int allyHP = 0, foeHP = 0, shield = 0;
                foreach (var f in b.heroes) { allyHP += f.hp; shield += f.shield; }
                foreach (var f in b.foes) foeHP += f.hp;
                if (!b.Play(action)) throw new Exception("AI made illegal move");
                int generated = gear.Aim != Aim.Dice && gear.Id != Item.Spring ? 0 :
                    gear.Id == Item.Stamp || gear.Id == Item.Scissors ? 2 : 1;
                if (b.Left != dice - gear.Cost + generated) throw new Exception("dice conservation " + gear.Name);
                foreach (var f in b.heroes) { allyHP -= f.hp; shield -= f.shield; }
                foreach (var f in b.foes) foeHP -= f.hp;
                if (allyHP < 0) s.heal -= allyHP; else s.hurt += allyHP;
                if (!player) s.guard += Math.Max(0, shield);
                if (player)
                {
                    s.spent += Math.Max(0, dice - b.Left);
                    if (foeHP > 0 || allyHP < 0 || shield < 0 || gear.Aim == Aim.Dice ||
                        gear.Charge > 0 || gear.Id == Item.Ink || gear.Id == Item.Spring ||
                        gear.Id == Item.Pride || gear.Id == Item.Current) useful++;
                }
                log?.WriteLine($"{action} {gear.Id} => " + State(b));
            }
            if (player)
            {
                s.usefulMoves += useful;
                if (useful == 0) s.idle++;
                if (!any) s.stuck++;
                if (actors != 0 && (actors & (actors - 1)) == 0) s.focused++;
            }
            if (!b.Done)
            {
                int before = b.heroes.Sum(f => f.hp);
                b.End();
                s.hurt += before - b.heroes.Sum(f => f.hp);
            }
        }
        s.win = b.Won ? 1 : 0;
        s.hits = b.foes.Sum(x => x.max - x.hp);
        log?.WriteLine(s);
        return s;
    }

    static string Summary(List<Stats> all)
    {
        double Ratio(int a, int b) => 100.0 * a / Math.Max(1,b);
        int t = all.Sum(s => s.turns);
        var ordered = all.Select(s => s.turns).OrderBy(i => i).ToArray();
        return FormattableString.Invariant($"{all.Count},{100*all.Average(s=>s.win):F1},{all.Average(s=>s.turns):F2},{ordered[ordered.Length/2]},{ordered[ordered.Length*95/100]},{ordered.Last()},{all.Sum(s=>s.hits)/(double)t:F2},{all.Average(s=>s.hurt):F2},{Ratio(all.Sum(s=>s.spent),all.Sum(s=>s.dice)):F1},{Ratio(all.Sum(s=>s.idle),t):F1},{Ratio(all.Sum(s=>s.stuck),t):F1},{all.Average(s=>s.heal):F2},{all.Average(s=>s.guard):F2},{Ratio(all.Sum(s=>s.focused),t):F1},{all.Sum(s=>s.moves)/(double)t:F2},{all.Sum(s=>s.by[0])},{all.Sum(s=>s.by[1])},{all.Sum(s=>s.by[2])},{all.Sum(s=>s.usefulMoves)/(double)t:F2},{(all.Sum(s=>s.dice)-all.Sum(s=>s.spent))/(double)t:F2}");
    }

    public static void Run(string folder, int start, int n)
    {
        var watch = Stopwatch.StartNew();
        Directory.CreateDirectory(folder);
        using var csv = new StreamWriter(Path.Combine(folder,"balance.csv"));
        csv.AutoFlush = true;
        csv.WriteLine("case,policy,n,winPct,turns,p50,p95,max,dmgTurn,taken,usePct,idlePct,noLegalPct,heal,blocked,soloPct,actions,paid1,paid2,paid3,usefulPerTurn,leftPerTurn");
        var opportunities = new List<Stats>();
        bool holdout = start >= 9000;
        void Match(string label, Func<int,Battle> make, Policy tactic = Policy.Plan, int budget = 0, Policy opponent = Policy.Plan)
        {
            var results = new List<Stats>();
            bool saved = false;
            for (int i = start; i < start+n; i++)
            {
                var b = make(i);
                var s = Fight(b, tactic, opposition:opponent, budget:budget);
                results.Add(s);
                if (!saved && s.win == 0)
                {
                    using var replay = new StreamWriter(Path.Combine(folder,label+"-"+tactic+".txt"));
                    Fight(make(i),tactic,replay,opposition:opponent,budget:budget);
                    saved = true;
                }
            }
            if (tactic == Policy.Plan) opportunities.AddRange(results);
            csv.WriteLine(label + "," + tactic + "," + Summary(results));
        }

        for (int stage = 0; stage <= Journey.Last; stage++)
        {
            var team = new Journey(1);
            for(int j = 0; j < stage; j++)
            {
                team.Enter();
                foreach(var e in team.battle.foes) e.hp = 0;
                team.Finish(); team.Visit(0);
            }
            Match("route"+stage, seed => new Battle(team.party.ToArray(),Journey.Encounter(stage,seed),seed ^ (stage*7919)));
        }

        Battle Matrix(int a, int e, int level, int seed)
        {
            var lineup = Line.Take(a).Select(k=>Build(k,level)).ToArray();
            var opponents = Enemy.Take(e).Select(k=>new Figure(k,3)).ToArray();
            if (holdout) Array.Reverse(opponents);
            return new Battle(lineup,opponents,seed);
        }
        for (int a=1; a<=3; a++)
            for (int e=1; e<=3; e++) Match($"{a}v{e}",s=>Matrix(a,e,3,s));
        for (int l=1; l<=5; l++) Match("level"+l,s=>Matrix(3,3,l,s));
        foreach (var p in new[]{Policy.Focus,Policy.Immediate,Policy.Spread,Policy.Plan})
            Match("boss",s=>new Battle(Line.Select(k=>Build(k,4,false)).ToArray(), Journey.Encounter(7,s),s),p);
        foreach (var ai in new[]{Policy.Immediate,Policy.Plan})
            Match("enemy"+ai,s=>new Battle(Line.Select(k=>Build(k,3)).ToArray(),
                Journey.Encounter(7,s),s),Policy.Immediate,opponent:ai);
        foreach (var missing in new[] {Kind.Frog,Kind.Turtle,Kind.Crane,Kind.Lion})
            Match("without"+missing,s=>new Battle(Line.Append(Kind.Lion).Where(k=>k!=missing).Select(k=>Build(k,3)).ToArray(),Journey.Encounter(5,s),s));
        foreach (int fallen in new[]{0,1,2})
            foreach (int budget in new[]{0,1,4})
                Match($"falls{fallen}-budget{budget}",s=>{
                    var b=Matrix(3,2,3,s);
                    for (int i=0;i<fallen;i++) b.heroes[2-i].hp=0;
                    if(fallen>0){b.dice[3]=0; b.draws=3;}
                    return b;
                },budget:budget);
        using var items = new StreamWriter(Path.Combine(folder,"items.csv"));
        items.WriteLine("id,equippedTurns,legalTurns,uses");
        foreach(var id in Enum.GetValues<Item>())
        {
            int i=(int)id;
            items.WriteLine($"{id},{opportunities.Sum(s=>s.equipped[i])},{opportunities.Sum(s=>s.legal[i])},{opportunities.Sum(s=>s.use[i])}");
        }
        Console.WriteLine("Simulation seconds " + watch.Elapsed.TotalSeconds);
    }
}
