using System;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.IO;
using Origami.Core.Dice;

static class PaperTests
{
    internal static void Require(bool ok, string step)
    {
        if (!ok) throw new Exception("Paper: " + step);
    }

    static Battle Reload(Battle b)
    {
        var json = new DataContractJsonSerializer(typeof(Battle));
        using var buffer = new MemoryStream();
        json.WriteObject(buffer,b);
        buffer.Position = 0;
        return (Battle)json.ReadObject(buffer);
    }

    static void Hit(Battle b, int actor, int slot, int face, int target = 0)
    {
        b.dice[0] = face;
        Require(b.Play(new Move(b.revision, actor, slot, 0, target)), "illegal action");
    }

    public static void Check()
    {
        const Sticker pair = Sticker.Carbon | Sticker.Thread;
        Require(PaperRules.Valid(PaperStock.Corrugated,pair) && PaperRules.Cost(pair)==3 &&
                PaperRules.Valid(PaperStock.Plain,Sticker.Seal) && !PaperRules.Valid(PaperStock.Lined,Sticker.Seal|Sticker.Carbon) &&
                !PaperRules.Valid((PaperStock)3,Sticker.None) && !PaperRules.Valid(PaperStock.Plain,(Sticker)8), "capacity");
        var frog = new Figure(Kind.Frog);
        var turtle = new Figure(Kind.Turtle) { paper = PaperStock.Corrugated, stickers = pair };
        turtle.Learn(Item.Foil).plus = true;
        turtle.Learn(Item.Stitch);
        var broom = new Figure(Kind.Broom, 90);
        var b = new Battle(new[] { frog,turtle },new[] { broom },4);
        Require(turtle.shield == 0 && b.heroes[1].shield == 4 && b.Effects.Single().Owner == 1, "Foil and paper");
        b = Reload(b);
        Require(b.heroes[1].shield == 4 && b.Effects.Count == 0, "no double paper");
        b.End(); b.End();
        Require(b.heroes[1].shield == 2 && b.foes[0].crease == 0, "expiry is not a hit");
        b.End();
        Hit(b,0,0,1,1);
        Require(b.heroes[1].shield == 0 && b.foes[0].crease == 2 && b.foes[0].creaseOwner == 2 &&
                b.Effects.Single().Sticker == Sticker.Carbon, "exact shield break");
        b = Reload(b);
        b.heroes[1].shield = 1;
        b.foes[0].creaseOwner = 1;
        Hit(b,0,0,2,1);
        Require(b.foes[0].creaseOwner == 1 && b.Effects.Count == 0, "once per round");
        b.End();
        Hit(b,0,0,2);
        Require(!b.heroes[1].threadUsed && b.heroes[1].power == 0, "other mark");
        Hit(b,1,2,1);
        Require(!b.heroes[1].threadUsed && b.foes[0].creaseOwner == 2, "ownership follows fresh mark");
        b.dice[0] = 3;
        var m = new Move(b.revision,0,0,0,0);
        var after = b.Preview(m);
        Require(after.heroes[1].power == 1 && b.heroes[1].power == 0 && b.foes[0].creaseOwner == 2 &&
                after.foes[0].creaseOwner == 1 && after.Effects.Single().Sticker == Sticker.Thread, "old mark before new, isolated preview");
        Require(b.Play(m) && !b.Play(m) && b.heroes[1].power == 1 && b.Effects.Count == 1, "stale input");
        b = Reload(b);
        b.foes[0].creaseOwner = 2;
        b.heroes[0].Learn(Item.Stitch);
        Hit(b,0,1,1);
        Require(b.heroes[1].power == 1 && b.Effects.Count == 0, "thread limit after reload");
        b.End();
        Hit(b,0,0,6,1);
        Require(b.foes[0].creaseOwner == 2 && b.Effects.Single().Sticker == Sticker.Carbon, "refresh and overkill");
        b.End();
        Hit(b,0,0,4);
        Require(b.heroes[1].power == 2 && b.foes[0].creaseOwner == 0, "thread refreshed");

        frog.stickers = Sticker.Seal;
        b = new Battle(new[] { frog,turtle },new[] { broom },4);
        Hit(b,1,2,1);
        Hit(b,0,0,1);
        Require(!b.heroes[0].sealUsed && b.foes[0].creaseOwner == 1 && b.heroes[1].power == 1, "fresh mark needs no seal");
        Hit(b,0,0,5);
        Require(b.heroes[0].sealUsed && b.foes[0].crease == 2 && b.Effects.Single().Sticker == Sticker.Seal, "preserve mark");
        b = Reload(b);
        b.End(); b.End();
        Hit(b,0,0,5);
        Require(b.foes[0].crease == 0 && b.Effects.Count == 0, "seal limit across rounds and reload");
        b = new Battle(new[] { frog },new[] { broom },4);
        b.foes[0].crease = 2;
        b.foes[0].hp = 3;
        Hit(b,0,0,4);
        Require(!b.heroes[0].sealUsed && b.foes[0].crease == 0, "dead target");
        turtle.stickers = Sticker.None;
        turtle.paper = PaperStock.Plain;
        b = new Battle(new[] { turtle },new[] { broom },4);
        b.End();
        Hit(b,0,0,4);
        Require(b.foes[0].crease == 0 && b.Effects.Count == 0, "removed sticker");
        MarkLimits();
        TargetChoice();
        Console.WriteLine("Paper checks passed.");
    }

    static void MarkLimits()
    {
        var source = new Figure(Kind.Turtle) { stickers = Sticker.Thread, power = 4 };
        var crane = new Figure(Kind.Crane) { stickers = Sticker.Seal };
        crane.Learn(Item.Ink);
        var b = new Battle(new[] { source,crane }, new[] { new Figure(Kind.Pin),new Figure(Kind.Eraser) }, 2);
        foreach (var target in b.foes) { target.crease = 2; target.creaseOwner = 1; }
        Hit(b,1,2,3);
        Require(b.foes[0].creaseOwner == 1 && b.foes[0].blot == 3 && !b.heroes[1].sealUsed, "ink is not a hit");
        Hit(b,1,0,6);
        Require(b.heroes[0].power == 4 && !b.heroes[0].threadUsed &&
                b.Effects.Single().Sticker == Sticker.Seal && b.foes[0].creaseOwner == 1 &&
                b.foes[1].crease == 0, "power cap and seal on first eligible target only");
        b.End();
        Hit(b,1,1,5,0);
        Require(b.foes[0].crease == 0 && b.foes[0].creaseOwner == 0, "Tape clears attribution");
        b.End();
        b.foes[0].crease = 2;
        b.heroes[0].power = 0;
        Hit(b,1,0,3);
        Require(b.heroes[0].power == 0 && b.Effects.Count == 0, "legacy mark has no owner");

        source.paper = PaperStock.Corrugated;
        source.stickers = Sticker.Carbon;
        source.Learn(Item.Foil);
        b = new Battle(new[] { source },new[] { new Figure(Kind.Broom) },1);
        Require(b.heroes[0].shield == 3, "ordinary foil");
        b.End();
        Hit(b,0,0,1);
        Require(!b.heroes[0].carbonUsed && b.heroes[0].shield == 1 && b.foes[0].crease == 0, "partial block");
    }

    static void TargetChoice()
    {
        foreach (Sticker badges in new[] { Sticker.None, Sticker.Carbon, Sticker.Thread, Sticker.Carbon|Sticker.Thread, Sticker.Seal })
        {
            var j = new Journey(1) { tabletop = true, stage = 3, space = 16 };
            j.party.Add(new Figure(Kind.Turtle) { paper = PaperStock.Corrugated, stickers = badges });
            foreach (var hero in j.party) hero.Gain(6);
            Require(j.Enter(), "bridge");
            var b = j.battle;
            Require(b.dice.SequenceEqual(new[]{5,1,5,0,0,0}), "first hand");
            Require(b.Play(new Move(b.revision,1,0,0,0)) &&
                    b.Play(new Move(b.revision,0,0,2,0)) &&
                    b.Play(new Move(b.revision,0,0,1,1)) && b.End(), "shield frog and mark pin");
            while (b.Left > 0)
            {
                var attack = Tactics.Choose(b);
                if (attack.HasValue) Require(b.Play(attack.Value),"enemy action");
                else
                {
                    int low = Tactics.RerollIndex(b);
                    if (low < 0) break;
                    Require(b.Reroll(low,b.revision), "enemy reroll");
                }
            }
            Require(b.End() && b.dice.SequenceEqual(new[]{3,4,4,0,0,0}), "second hand");
            Require(b.foes[0].hp==14 && b.foes[1].hp==20 && b.foes[1].crease==2 &&
                    b.foes[1].creaseOwner == ((badges & Sticker.Carbon) != 0 ? 2 : 1), "same HP and mark, different owner");
            Require(b.Play(new Move(b.revision,1,0,1,1)), "shield turtle");
            bool combo = badges == (Sticker.Carbon|Sticker.Thread);
            int Score(int target)
            {
                var next = b.Preview(new Move(b.revision,0,1,0,target));
                int expected = combo && target==1 ? 2 : 1;
                Require(next.heroes[1].power == expected, "power after Tongue");
                var end = next.Preview(new Move(next.revision,1,2,2,target));
                int[] hp = end.foes.Select(f=>f.hp).ToArray();
                Require(hp.SequenceEqual(target==0 ? new[]{0,20} : new[]{14,combo?0:1}), "Bash result");
                int Rank(Battle field) => 100*field.Living(field.foes) + field.foes.Sum(f=>f.hp);
                int best = next.Choices(1).Select(m=>Rank(next.Preview(m))).Min();
                Require(best == Rank(end), "best continuation for turtle");
                Console.WriteLine($"Bridge {badges}, target {b.foes[target].kind}, power {expected}, HP {hp[0]}/{hp[1]}");
                return best;
            }
            int pin = Score(1), eraser = Score(0);
            Require(combo ? pin < eraser : pin > eraser, "target changes only with both stickers");
            var shellFirst = b.Preview(new Move(b.revision,1,2,2,1));
            Require(shellFirst.foes[1].hp==8 && shellFirst.heroes[1].sealUsed==(badges==Sticker.Seal),
                "owner spends mark first");
            Require(shellFirst.Play(new Move(shellFirst.revision,0,1,0,1)) &&
                    shellFirst.foes[1].hp==(badges==Sticker.Seal ? 0 : 4), "reverse order favors seal");
            Console.WriteLine($"Bridge {badges}, Bash then Tongue, Pin HP {shellFirst.foes[1].hp}");
        }
    }
}
