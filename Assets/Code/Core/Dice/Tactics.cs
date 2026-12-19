using System;

namespace Origami.Core.Dice
{
    public enum Policy { Immediate, Plan, Spread, Focus }

    public static class Tactics
    {
        // Payoffs in tenths of an HP. No future rolls, rerolls or random targets are read.
        public static int Value(Battle field, Move move, Battle after)
        {
            var piece = field.Team[move.Actor].At(move.Slot);
            var card = piece.Card;
            int value = -field.dice[move.Die] - (move.Other < 0 ? 0 : field.dice[move.Other]);
            if (card.Id == Item.Pinwheel) return field.dice[move.Die] <= 2 ? 2 : -1;
            if (card.Aim == Aim.Random) return (card.Plus ? 60 : 50) + value;
            if (after.Living(after.Opponents) == 0) return 5000 + value;
            for (int i = 0; i < field.Opponents.Length; i++)
            {
                var old = field.Opponents[i];
                var now = after.Opponents[i];
                if (!old.Alive) continue;
                value += (old.hp - now.hp) * 10 + (old.shield - now.shield) * 5;
                if (!now.Alive) value += 37;
                else value += (now.crease - old.crease) * 4 + (now.weak - old.weak) * 4
                            + (now.blot - old.blot) * 9;
            }
            for (int i = 0; i < field.Team.Length; i++)
            {
                var old = field.Team[i];
                var now = after.Team[i];
                int care = old.hp <= 6 ? 14 : 7;
                value += (now.hp - old.hp) * care + (now.shield - old.shield) * (old.hp <= 6 ? 10 : 3)
                    + (now.power - old.power) * 4 + (old.blot - now.blot) * 10
                    + (old.crease - now.crease + old.weak - now.weak) * 3;
            }
            if (card.Charge > 0 && after.Team[move.Actor].At(move.Slot).charge > 0)
                value += field.dice[move.Die] * 8;
            if (card.Aim == Aim.Dice) value += 5;
            if (card.Id == Item.Clamp && move.Target != move.Actor) value += 3;
            if (card.Id == Item.Tape && after.Team[move.Target].hp > field.Team[move.Target].hp) value += 5;
            if (card.Id == Item.Dust && field.Opponents[move.Target].crease == 0) value += 4;
            return value;
        }

        public static Move? Choose(Battle field, Policy policy = Policy.Plan, int only = -1)
        {
            int best = 0;
            Move? winner = null;
            foreach (var move in field.Choices(only))
            {
                var after = field.Preview(move);
                int score = Value(field, move, after);
                var piece = field.Team[move.Actor].At(move.Slot);
                if (policy == Policy.Plan && !after.Done && after.Left > 0 &&
                    piece.id != Item.Pinwheel && piece.Card.Aim != Aim.Random)
                {
                    int follow = 0;
                    foreach (var next in after.Choices(only))
                        follow = Math.Max(follow, Value(after, next, after.Preview(next)));
                    score += follow * 8 / 10;
                }
                if (policy == Policy.Spread && score > 0)
                {
                    bool used = false;
                    foreach (var x in field.Team[move.Actor].kit) if (x.spent > 0) used = true;
                    if (!used) score += 90;
                }
                if (score > best) { best = score; winner = move; }
            }
            return winner;
        }

        public static int RerollIndex(Battle field)
        {
            if (field.rerolls == 0 || field.Done) return -1;
            int index = -1;
            for (int i = 0; i < field.dice.Length; i++)
                if (field.dice[i] > 0 && (index < 0 || field.dice[i] < field.dice[index])) index = i;
            return index >= 0 && field.dice[index] <= 2 ? index : -1;
        }
    }
}
