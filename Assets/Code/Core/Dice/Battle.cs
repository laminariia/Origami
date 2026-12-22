using System;
using System.Collections.Generic;

namespace Origami.Core.Dice
{
    // Indices refer to one revision. A second submit of the same move is always stale.
    public readonly struct Move
    {
        public readonly int Actor, Slot, Die, Other, Target, Revision;
        public Move(int revision, int actor, int slot, int die, int target = -1, int other = -1)
        {
            Revision = revision; Actor = actor; Slot = slot; Die = die; Target = target; Other = other;
        }
        public override string ToString() => $"{Revision}:{Actor}/{Slot} [{Die},{Other}] > {Target}";
    }

    [Serializable]
    public sealed class Battle
    {
        public Figure[] heroes, foes;
        public int[] dice = new int[6];
        public bool enemy;
        public int seed, round, revision, priority = -1, rerolls, draws;
        [NonSerialized] List<PaperEffect> effects;
        public IReadOnlyList<PaperEffect> Effects => effects ?? (IReadOnlyList<PaperEffect>)Array.Empty<PaperEffect>();

        void Trigger(int owner, int target, Sticker sticker) =>
            (effects ??= new List<PaperEffect>()).Add(new PaperEffect(owner, target, sticker));
        public int Living(Figure[] side)
        {
            int n = 0;
            foreach (var f in side) if (f.Alive) n++;
            return n;
        }
        public Figure[] Team => enemy ? foes : heroes;
        public Figure[] Opponents => enemy ? heroes : foes;
        public bool Lost => Living(heroes) == 0;
        public bool Won => !Lost && Living(foes) == 0;
        public bool Done => Lost || Won;
        public int Left
        {
            get
            {
                int count = 0;
                foreach (int die in dice) if (die > 0) count++;
                return count;
            }
        }
        public static bool Offensive(Aim aim) => aim <= Aim.Random;
        public static bool Valid(Figure[] side, int i) => i >= 0 && i < side.Length && side[i].Alive;
        public static int Lowest(Figure[] side, int except = -1)
        {
            int min = -1;
            for (int i = 0; i < side.Length; i++)
                if (i != except && side[i].Alive && (min < 0 || side[i].hp < side[min].hp)) min = i;
            return min;
        }
        public int DefaultTarget => !enemy && Valid(foes, priority) ? priority : Lowest(Opponents);
        public static int Budget(int entrants, int alive) => alive == 0 ? 0 : Math.Max(alive + 1, Math.Min(entrants + 1, 3));

        public Battle(Figure[] allies, Figure[] enemies, int seed)
        {
            if (allies.Length < 1 || allies.Length > 3 || enemies.Length < 1 || enemies.Length > 3)
                throw new ArgumentOutOfRangeException();
            this.seed = seed;
            heroes = CloneSide(allies);
            foes = CloneSide(enemies);
            Begin();
            for (int i = 0; i < heroes.Length; i++)
                if (heroes[i].Alive && heroes[i].paper == PaperStock.Corrugated)
                {
                    Guard(heroes[i], 2);
                    Trigger(i, -1, Sticker.None);
                }
        }

        static Figure[] CloneSide(Figure[] side)
        {
            var copy = new Figure[side.Length];
            for (int i = 0; i < side.Length; i++) copy[i] = side[i].Copy();
            return copy;
        }

        public Battle Copy()
        {
            var copy = (Battle)MemberwiseClone();
            copy.effects = null;
            copy.heroes = CloneSide(heroes);
            copy.foes = CloneSide(foes);
            copy.dice = (int[])dice.Clone();
            return copy;
        }

        // Address each roll by side, round and draw so earlier actions cannot skew paired runs.
        public static int Roll(int seed, int round, bool enemy, int draw, int bound = 6)
        {
            unchecked
            {
                uint x = (uint)seed ^ ((uint)round * 0x9e3779b9u) ^ ((uint)draw * 0x85ebca6bu)
                         ^ (enemy ? 0x68e31da4u : 0x1b56c4e9u);
                x ^= x >> 16; x *= 0x7feb352du; x ^= x >> 15; x *= 0x846ca68bu; x ^= x >> 16;
                return (int)(((ulong)x * (uint)bound) >> 32);
            }
        }

        int Random(int bound = 6) => Roll(seed, round, enemy, draws++, bound);

        void Begin()
        {
            if (!enemy) round++;
            revision++;
            rerolls = 1;
            draws = 0;
            Array.Clear(dice, 0, dice.Length);
            foreach (var f in Team)
            {
                if (!f.Alive) continue;
                f.shield = 0;
                f.carbonUsed = f.threadUsed = false;
                if (f.blot > 0)
                {
                    f.hp = Math.Max(0, f.hp - f.blot);
                    f.blot--;
                    if (!f.Alive) continue;
                }
                foreach (var piece in f.kit)
                {
                    piece.spent = 0;
                    if (piece.slot >= 0 && piece.id == Item.Foil) f.shield = piece.plus ? 2 : 1;
                }
            }
            if (!Valid(foes, priority)) priority = -1;
            if (Done) return;
            int n = Budget(Team.Length, Living(Team));
            for (int i = 0; i < n; ++i) dice[i] = Random() + 1;
        }

        public bool End()
        {
            if (Done) return false;
            effects?.Clear();
            foreach (var f in Team) f.weak = 0;
            if (enemy && round >= 7)
            {
                foreach (var side in new[] { heroes, foes })
                    foreach (var f in side) f.hp = Math.Max(0, f.hp - (round - 6));
                if (Done) { revision++; return true; }
            }
            enemy = !enemy;
            Begin();
            return true;
        }

        public bool Reroll(int index, int expectedRevision)
        {
            if (Done || revision != expectedRevision || rerolls == 0 || !Die(index)) return false;
            effects?.Clear();
            dice[index] = Random() + 1;
            rerolls--;
            revision++;
            return true;
        }

        bool Die(int i) => i >= 0 && i < dice.Length && dice[i] > 0;
        public string Check(Move m)
        {
            if (Done || m.Revision != revision) return "Ход изменился";
            if (!Valid(Team, m.Actor)) return "Фигурка смята";
            var actor = Team[m.Actor];
            var piece = actor.At(m.Slot);
            if (piece == null || piece.slot != m.Slot) return "Пустая ячейка";
            var card = piece.Card;
            if (card.Cost == 0) return "Срабатывает в начале хода";
            if (piece.spent >= card.Uses) return "Уже использовано в этом ходу";
            if (piece.id == Item.Bandage && piece.heals >= 2) return "Скотч закончился";
            if (!Die(m.Die)) return "Выбери кубик";
            if (card.Cost == 2 && (!Die(m.Other) || m.Die == m.Other)) return "Добавь второй кубик";
            if (card.Cost == 1 && m.Other != -1) return "Нужен один кубик";
            int face = dice[m.Die];
            if (!card.Accepts(face, card.Cost == 2 ? dice[m.Other] : 0)) return "Нужно: " + card.Rule;
            if ((piece.id == Item.Scissors || piece.id == Item.Stamp) && Left == dice.Length)
                return "Нет места для ещё одного кубика";
            if (piece.id == Item.Claw && actor.hp <= (piece.plus ? 1 : 3)) return "Слишком мало здоровья";
            if (card.Aim == Aim.Friend && !Valid(Team, m.Target)) return "Укажи союзника";
            if ((card.Aim == Aim.Enemy || card.Aim == Aim.Adjacent) && !Valid(Opponents, m.Target))
                return "Укажи врага";
            return null;
        }

        public int Mask(Move m) => TargetMask(m, false);

        int TargetMask(Move m, bool revealRandom)
        {
            var piece = Team[m.Actor].At(m.Slot);
            var card = piece.Card;
            if (card.Charge > 0 && piece.charge + dice[m.Die] < card.Charge) return 0;
            var side = Offensive(card.Aim) ? Opponents : Team;
            int mask = 0;
            switch (card.Aim)
            {
                case Aim.Dice: return card.Id == Item.Tailwind ? 1 << m.Actor : 0;
                case Aim.Self: return 1 << m.Actor;
                case Aim.Enemy:
                case Aim.Friend: return 1 << m.Target;
                case Aim.WeakestPair:
                    int a = Lowest(side), b = Lowest(side, a);
                    return (1 << a) | (b < 0 ? 0 : 1 << b);
                case Aim.Random when revealRandom:
                    int pick = Random(Living(side));
                    for (int j = 0; j < side.Length; j++)
                        if (side[j].Alive && pick-- == 0) return 1 << j;
                    break;
            }
            for (int j = 0; j < side.Length; j++)
                if (side[j].Alive && (card.Aim != Aim.Adjacent || Math.Abs(j - m.Target) <= 1))
                    mask |= 1 << j;
            return mask;
        }

        public Battle Preview(Move m)
        {
            if (Check(m) != null) return null;
            var copy = Copy();
            copy.Play(m);
            return copy;
        }

        public bool Play(Move m)
        {
            if (Check(m) != null) return false;
            effects?.Clear();
            var f = Team[m.Actor];
            var piece = f.At(m.Slot);
            var card = piece.Card;
            int a = dice[m.Die], b = m.Other >= 0 ? dice[m.Other] : 0;
            int mask = TargetMask(m, true);
            revision++;
            piece.spent++;
            dice[m.Die] = 0;
            if (m.Other >= 0) dice[m.Other] = 0;
            if (card.Charge > 0)
            {
                piece.charge += a;
                if (piece.charge < card.Charge) return true;
                piece.charge = 0;
                piece.spent = card.Uses;
            }

            switch (card.Id)
            {
                case Item.Pinwheel: dice[m.Die] = Random() + 1; return true;
                case Item.Pencil: dice[m.Die] = a + 1; return true;
                case Item.Tailwind: dice[m.Die] = 7 - a; Boost(f, 1); return true;
                case Item.Spring: dice[m.Die] = a + 1; Boost(f, piece.plus ? 3 : 2); return true;
                case Item.WindUp: dice[m.Die] = a + 2; Guard(f, piece.plus ? 3 : 2); return true;
                case Item.Scissors:
                case Item.Stamp:
                    dice[m.Die] = card.Id == Item.Stamp ? a : (a + 1) / 2;
                    dice[Array.IndexOf(dice, 0)] = card.Id == Item.Stamp ? a : a / 2;
                    return true;
                case Item.Bandage: piece.heals++; break;
                case Item.Claw: f.hp -= piece.plus ? 1 : 3; break;
            }

            bool attack = Offensive(card.Aim);
            var targets = attack ? Opponents : Team;
            for (int j = 0; j < targets.Length; j++)
                if ((mask & (1 << j)) != 0) Resolve(card, m.Actor, j, targets[j], a, b, j == m.Target);
            if (attack && card.Id != Item.Ink) f.power = f.weak = 0;
            if (!Valid(foes, priority)) priority = -1;
            return true;
        }

        static void Boost(Figure f, int n) => f.power = Math.Min(4, f.power + n);
        static void Guard(Figure f, int n) => f.shield = Math.Min(10, f.shield + n);
        static void Heal(Figure f, int n) => f.hp = Math.Min(f.max, f.hp + n);

        void Resolve(Card c, int actor, int target, Figure t, int a, int b, bool primary)
        {
            var f = Team[actor];
            int hit;
            bool mark = false;
            int ink = 0;
            switch (c.Id)
            {
                case Item.Wrench:
                case Item.Hop: hit = a + (c.Plus ? 1 : 0); mark = a <= 3; break;
                case Item.Bolt: hit = c.Plus ? 6 : 5; break;
                case Item.SpareParts: Heal(t, 3); Guard(t, 3); return;
                case Item.Flywheel: hit = 6; mark = true; break;
                case Item.Tongue: hit = t.crease > 0 ? 7 : 4; break;
                case Item.Splash: hit = 3; mark = true; break;
                case Item.Leap: hit = 15; break;
                case Item.Shell: Guard(t, a + (c.Plus ? 2 : 1)); Boost(t, 1); return;
                case Item.Patch: Heal(t, c.Plus ? 5 : 4); t.blot = 0; if (c.Plus) t.crease = t.creaseOwner = 0; return;
                case Item.Bash: hit = a + Math.Min(6, f.shield); break;
                case Item.Canopy: Guard(t, c.Plus ? 4 : 3); return;
                case Item.Current: Heal(t, 4); Boost(t, 2); return;
                case Item.Fan: hit = 2 + a / 3; mark = c.Plus && a == 6; break;
                case Item.Beak: hit = 5; ink = 2; break;
                case Item.PaperCut: hit = primary ? 6 : 3; break;
                case Item.Flight: hit = a + b; break;
                case Item.Roar: hit = a + (f.hp < f.max ? c.Plus ? 3 : 2 : 0); break;
                case Item.Pride: Boost(t, 2); return;
                case Item.Claw: hit = 9; break;
                case Item.Mane: hit = 7; break;
                case Item.Dawn: Heal(t, 8); Boost(t, 4); return;
                case Item.Stitch: hit = 3; mark = true; break;
                case Item.Compass: hit = a + b + 3; break;
                case Item.Bandage: Heal(t, c.Plus ? 4 : 3); return;
                case Item.Ink: t.blot = Math.Min(4, t.blot + 3); return;
                case Item.Ribbon: t.crease = t.creaseOwner = t.weak = 0; Guard(t, 3); return;
                case Item.Star: hit = c.Plus ? 6 : 5; break;
                case Item.Kite: hit = a + 1; break;
                case Item.Sweep: hit = (a + 1) / 2 + 1; break;
                case Item.Dust: hit = 1; mark = true; break;
                case Item.Bite: hit = a + (t.crease > 0 ? 2 : 0); break;
                case Item.Clamp: Guard(t, 4); return;
                case Item.Rub: hit = 2; ink = 2; break;
                case Item.Tape: Heal(t, 4); t.crease = t.creaseOwner = 0; return;
                case Item.Order: hit = 3; mark = a == 6; break;
                case Item.Decree: hit = 9; break;
                default: throw new InvalidOperationException(c.Name);
            }
            int bonus = c.Aim == Aim.AllEnemies || c.Aim == Aim.Adjacent || c.Aim == Aim.WeakestPair
                ? Math.Min(1, f.power) : f.power;
            bool weaken = c.Id == Item.Dust || c.Id == Item.Bolt && t.crease > 0;
            int damage = Math.Max(0, hit + t.crease + bonus - f.weak);
            int blocked = Math.Min(t.shield, damage);
            t.shield -= blocked;
            t.hp = Math.Max(0, t.hp - damage + blocked);
            if (enemy && blocked > 0 && t.shield == 0 && !t.carbonUsed && (t.stickers & Sticker.Carbon) != 0)
            {
                t.carbonUsed = true;
                f.crease = 2;
                f.creaseOwner = target + 1;
                Trigger(target, actor, Sticker.Carbon);
            }
            // Spend the old mark first. A marking hit installs its own mark without using the seal.
            int owner = t.creaseOwner - 1;
            if (!enemy && t.crease > 0 && owner != actor && Valid(heroes, owner))
            {
                var source = heroes[owner];
                if (!source.threadUsed && source.power < 4 && (source.stickers & Sticker.Thread) != 0)
                {
                    source.threadUsed = true;
                    Boost(source, 1);
                    Trigger(owner, target, Sticker.Thread);
                }
            }
            if (!enemy && t.Alive && t.crease > 0 && !mark && !f.sealUsed && (f.stickers & Sticker.Seal) != 0)
            {
                f.sealUsed = true;
                Trigger(actor, target, Sticker.Seal);
            }
            else t.crease = t.creaseOwner = 0;
            if (!t.Alive) return;
            if (mark)
            {
                t.crease = 2;
                t.creaseOwner = enemy ? 0 : actor + 1;
            }
            if (ink > 0) t.blot = Math.Min(4, t.blot + ink);
            if (weaken) t.weak = 2;
        }

        // Equal faces are interchangeable. Only enumerate the first copy of each legal pair.
        public IEnumerable<Move> Choices(int only = -1)
        {
            for (int i = 0; i < Team.Length; i++)
            {
                if (!Team[i].Alive || (only >= 0 && i != only)) continue;
                foreach (var piece in Team[i].kit)
                {
                    var c = piece.Card;
                    if (piece.slot < 0 || piece.spent >= c.Uses) continue;
                    int seen = 0;
                    for (int d = 0; d < dice.Length; d++)
                    {
                        if (!Die(d) || (seen & (1 << dice[d])) != 0) continue;
                        seen |= 1 << dice[d];
                        int seenPair = 0;
                        for (int b = c.Cost == 2 ? 0 : -1; b < (c.Cost == 2 ? dice.Length : 0); b++)
                        {
                            if (b >= 0)
                            {
                                if (b == d || dice[b] < dice[d] || (seenPair & (1 << dice[b])) != 0) continue;
                                seenPair |= 1 << dice[b];
                            }
                            int n = c.Aim == Aim.Friend ? Team.Length :
                                c.Aim == Aim.Enemy || c.Aim == Aim.Adjacent ? Opponents.Length : 0;
                            for (int t = n == 0 ? -1 : 0; t < n; t++)
                            {
                                var move = new Move(revision, i, piece.slot, d, t, b);
                                if (Check(move) == null) yield return move;
                            }
                        }
                    }
                }
            }
        }
    }
}
