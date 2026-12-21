using System;
using System.IO;
using System.Linq;
using Origami.Core.Dice;
using static PaperTests;

static class PaperTrials
{
    const Sticker Pair = Sticker.Carbon | Sticker.Thread;
    static readonly (PaperStock paper, Sticker badges)[] Variants = {
        (PaperStock.Plain, Sticker.None), (PaperStock.Lined, Sticker.None),
        (PaperStock.Corrugated, Sticker.None), (PaperStock.Corrugated, Sticker.Carbon),
        (PaperStock.Corrugated, Sticker.Thread), (PaperStock.Corrugated, Pair), (PaperStock.Corrugated, Sticker.Seal)
    };

    sealed class Count
    {
        public int wins, turns, lost, idle, spent, dice, used, thread, seal, carbon;
    }

    static Battle Setup(int stage, int seed, bool reverse, int owner, PaperStock paper, Sticker stickers)
    {
        int level = stage == 7 ? 4 : 3;
        var party = Sim.Line.Take(stage == 7 ? 3 : 2).Select(k => Sim.Build(k,level,false)).ToArray();
        foreach (var f in party) f.hp -= stage == 7 ? 0 : stage == 3 ? 12 : 6;
        if (stage == 5) party[1].Learn(Item.Stitch);
        party[owner].paper = paper;
        party[owner].stickers = stickers;
        if (paper == PaperStock.Lined) party[owner].TryName("Капля");
        var foes = Journey.Encounter(stage,seed);
        if (reverse) Array.Reverse(foes);
        return new Battle(party,foes,seed ^ (stage * 7919));
    }

    // Count only a bonus that changes a later hit, excluding overkill, cleansed marks and wasted power.
    static void Fight(Battle b, int owner, Count c, TextWriter replay)
    {
        int marks = 0;
        bool boosted = false;

        while (!b.Done)
        {
            Require(b.round <= 30, "battle timeout");
            bool idle = true;
            if (!b.enemy) { c.turns++; c.dice += b.Left; }
            replay?.WriteLine(Sim.State(b));
            while (!b.Done && b.Left > 0)
            {
                var choice = Tactics.Choose(b);
                if (!choice.HasValue)
                {
                    int low = Tactics.RerollIndex(b);
                    if (low < 0) break;
                    Require(b.Reroll(low,b.revision), "reroll");
                    replay?.WriteLine("reroll " + low + " " + Sim.State(b));
                    continue;
                }
                var m = choice.Value;
                var card = b.Team[m.Actor].At(m.Slot).Card;
                bool direct = !b.enemy && Battle.Offensive(card.Aim) && card.Id != Item.Ink;
                int hitMarks = direct ? b.Mask(m) & marks : 0;
                bool boostedHit = direct && boosted && m.Actor == owner;
                int oldMarks = 0;
                for (int j = 0; j < b.foes.Length; j++) if (b.foes[j].crease > 0) oldMarks |= 1 << j;
                int before = b.heroes.Sum(f => f.hp);
                int hand = b.Left;
                Battle comparison = null;
                if (hitMarks != 0 || boostedHit)
                {
                    comparison = b.Copy();
                    for (int j = 0; j < b.foes.Length; j++)
                        if ((hitMarks & (1 << j)) != 0) comparison.foes[j].crease = comparison.foes[j].creaseOwner = 0;
                    if (boostedHit) comparison.heroes[owner].power--;
                    Require(comparison.Play(m), "counterfactual");
                }
                Require(b.Play(m), "planned move");
                if (!b.enemy) { idle = false; c.spent += Math.Max(0,hand - b.Left); }
                if (comparison != null && comparison.foes.Sum(f => f.hp+f.shield) > b.foes.Sum(f => f.hp+f.shield))
                    c.used++;
                marks &= ~hitMarks;
                for (int j = 0; j < b.foes.Length; j++) if (b.foes[j].crease == 0) marks &= ~(1 << j);
                if (boostedHit) boosted = false;
                c.lost += Math.Max(0, before - b.heroes.Sum(f => f.hp));
                foreach (var e in b.Effects)
                {
                    switch (e.Sticker)
                    {
                        case Sticker.Carbon: c.carbon++; marks |= (1 << e.Target) & ~oldMarks; break;
                        case Sticker.Seal: c.seal++; marks |= 1 << e.Target; break;
                        case Sticker.Thread: c.thread++; boosted = true; break;
                    }
                }
                replay?.WriteLine(m + " " + Sim.State(b));
            }
            if (idle && !b.enemy) c.idle++;
            if (!b.Done)
            {
                int before = b.heroes.Sum(f => f.hp);
                b.End();
                c.lost += before - b.heroes.Sum(f => f.hp);
            }
        }
        if (b.Won) c.wins++;
    }

    public static void Run(string folder, int from, int samples)
    {
        Directory.CreateDirectory(folder);
        using var output = new StreamWriter(Path.Combine(folder,"paired.csv"));
        using var raw = new StreamWriter(Path.Combine(folder,"fights.csv"));
        raw.WriteLine("stage,owner,seed,enemies,paper,stickers,won,turns,hpLost,useful");
        output.WriteLine("stage,owner,paper,stickers,win%,turns,hpLost,idle%,spent%,carbon,thread,seal,useful,flipsFor,flipsAgainst");
        double Avg(int n) => (double)n / samples;
        foreach (int stage in new[]{3,5,7})
        foreach (int owner in new[]{1,0})
        {
            var sums = Variants.Select(_ => new Count()).ToArray();
            int[] gain = new int[sums.Length], loss = new int[sums.Length];
            for (int seed=from; seed<from+samples; seed++)
            {
                bool control = false;
                string baseline = null;
                for (int i=0; i<Variants.Length; i++)
                {
                    var (paper,badges) = Variants[i];
                    var b = Setup(stage,seed,from>=9001,owner,paper,badges);
                    var s = sums[i];
                    var state = (s.turns,s.lost,s.used);
                    using var log = i<2 ? new StringWriter() : null;
                    Fight(b,owner,s,log);
                    if (i==0) baseline = log.ToString();
                    if (i==1) Require(baseline == log.ToString(), "cosmetic replay differs");
                    if (i==2) control = b.Won;
                    if (i>2 && b.Won != control)
                    {
                        if (b.Won) gain[i]++; else loss[i]++;
                    }
                    raw.WriteLine($"{stage},{b.heroes[owner].kind},{seed},{string.Join("/",b.foes.Select(f=>f.kind))},{paper},{(int)badges},{(b.Won?1:0)},{s.turns-state.turns},{s.lost-state.lost},{s.used-state.used}");
                }
            }
            for (int i=0; i<sums.Length; i++)
            {
                var c = sums[i];
                var (paper,stickers) = Variants[i];
                string row = FormattableString.Invariant($"{stage},{Sim.Line[owner]},{paper},{(int)stickers},{Avg(c.wins)*100:F2},{Avg(c.turns):F2},{Avg(c.lost):F2},{100.0*c.idle/c.turns:F2},{100.0*c.spent/c.dice:F2},{c.carbon},{c.thread},{c.seal},{c.used},{gain[i]},{loss[i]}");
                output.WriteLine(row);
                Console.WriteLine(row);
            }
        }
    }
}
