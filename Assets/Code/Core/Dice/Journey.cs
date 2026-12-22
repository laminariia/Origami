using System;
using System.Collections.Generic;

namespace Origami.Core.Dice
{
    // Keep Prize at index 2 for saves made before the direct transition to Fork.
    public enum Page { Map, Battle, Prize, Fork, Upgrade, Market, Event, Lost, Crown, Won, Victory }
    public enum Tile { Rest, Press, Stall, Letter, Find }
    public enum StopKind { Start, Coin, Find, Fight, Press, Rest, Letter, Market, Wind, Crown }

    [Serializable]
    public sealed partial class Journey
    {
        public const int Last = 7;
        public const int ShopPrice = 3;
        public const int Format = 2;
        public int version = Format;
        public int seed, stage, coins, crowns, folds;
        public int lessons;
        // A blueprint can still be waiting for its first fold when the pawn returns to start.
        public int clearedBeforeLoss, readPlans;
        public bool tabletop, braked, tailwind;
        public int space, travel;
        public Page page;
        public string report = "";
        public List<Figure> party = new List<Figure>();
        public List<Piece> box = new List<Piece>();
        public Battle battle;

        public Journey(int seed) : this(seed, Kind.Frog) { }
        public static Journey StartTable(int seed) => new Journey(seed, Kind.Helper) { tabletop = true };

        Journey(int seed, Kind starter)
        {
            this.seed = seed;
            party.Add(new Figure(starter));
        }

        public static readonly string[] Places = { "Крыльцо", "Переулок", "Площадь", "Старый мост",
            "Почта", "Крыши", "У ворот", "Замок Королевы" };

        static readonly int[] Gates = { 1, 7, 11, 16, 20, 25, 29, 34 };
        public bool HasPlan(Kind kind)
        {
            if (!tabletop) return kind == Kind.Frog;
            if (!Figure.IsHero(kind)) return false;
            if (crowns > 0 || party.Exists(f => f.kind == kind)) return true;
            int cleared = Math.Max(stage, clearedBeforeLoss);
            return kind switch {
                Kind.Turtle => cleared >= 1,
                Kind.Frog or Kind.Helper => cleared >= 2,
                Kind.Crane => cleared >= 3,
                _ => false
            };
        }

        public Kind RewardPlan => tabletop && page == Page.Victory && crowns == 0 && stage > clearedBeforeLoss ?
            stage switch {
                1 => Kind.Turtle,
                2 => party[0].kind == Kind.Helper ? Kind.Frog : Kind.Helper,
                3 => Kind.Crane,
                _ => Kind.Any
            } : Kind.Any;

        public bool Unread(Kind kind) => HasPlan(kind) &&
            (readPlans & (1 << (int)kind)) == 0 && !party.Exists(f => f.kind == kind);

        public bool ReadPlan(Kind kind)
        {
            if (!Unread(kind)) return false;
            readPlans |= 1 << (int)kind;
            return true;
        }

        public bool RestartRoute()
        {
            if (page != Page.Lost) return false;
            if (tabletop)
            {
                clearedBeforeLoss = Math.Max(clearedBeforeLoss,stage);
                stage = space = travel = folds = 0;
                braked = tailwind = false;
                report = "";
            }
            battle = null;
            page = Page.Map;
            return true;
        }
        public bool HasTurtlePlan => HasPlan(Kind.Turtle);
        public bool HasTurtle => party.Exists(f => f.kind == Kind.Turtle);
        public bool CanFold => tabletop && (page == Page.Map || page == Page.Victory || page == Page.Won);
        public bool CanAssembleTurtle => CanFold && HasTurtlePlan && !HasTurtle;
        public int Gate => Gates[stage];
        public int Reach => travel == 0 ? space : Math.Min(Gate, space + travel + (tailwind ? 2 : 0));

        public static StopKind StopAt(int index) => index switch {
            0 => StopKind.Start,
            3 or 18 => StopKind.Coin,
            2 or 17 or 26 => StopKind.Find,
            4 or 12 or 22 or 28 or 31 => StopKind.Press,
            5 or 10 or 15 or 19 or 24 or 33 => StopKind.Rest,
            6 or 13 or 30 => StopKind.Letter,
            8 or 14 or 21 or 27 or 32 => StopKind.Market,
            9 or 23 => StopKind.Wind,
            34 => StopKind.Crown,
            _ when Array.IndexOf(Gates, index) >= 0 => StopKind.Fight,
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };

        public bool ValidTable()
        {
            const int plans = (1 << (int)Kind.Turtle) | (1 << (int)Kind.Crane) | (1 << (int)Kind.Lion) |
                              (1 << (int)Kind.Frog) | (1 << (int)Kind.Helper);
            if (clearedBeforeLoss < 0 || clearedBeforeLoss > Last || (readPlans & ~plans) != 0) return false;
            if (!tabletop) return page != Page.Victory && space == 0 && travel == 0 && !braked && !tailwind;
            if (stage < 0 || stage > Last || travel < 0 || travel > 6) return false;
            if (stage == 0 && (travel > 1 || braked)) return false;
            int start = stage == 0 ? 0 : Gates[stage - 1];
            if (space < start || space > Gate || (braked && space == start) ||
                (travel != 0 && (page != Page.Map || space == Gate))) return false;
            var stop = StopAt(space);
            if (tailwind != (stop == StopKind.Wind)) return false;
            return page switch {
                Page.Map => true,
                Page.Victory => stage > 0 && space == start,
                Page.Battle or Page.Lost => space == Gate,
                Page.Crown or Page.Won => stop == StopKind.Crown && !braked,
                Page.Upgrade => stop == StopKind.Press,
                Page.Event => stop == StopKind.Letter,
                Page.Market => stop == StopKind.Market,
                _ => false
            };
        }

        public bool RollTravel(int face)
        {
            if (!tabletop || page != Page.Map || travel != 0 || space >= Gate || face < 1 || face > 6)
                return false;
            travel = stage == 0 && space == 0 ? 1 : face;
            return true;
        }

        public bool CanLand(int to) => tabletop && page == Page.Map && travel > 0 &&
            to > space && (to == Reach || (!braked && to < Reach));

        public bool Land(int to)
        {
            if (!CanLand(to)) return false;
            if (to < Reach) braked = true;
            space = to;
            travel = 0;
            tailwind = false;
            report = "";
            switch (StopAt(to))
            {
                case StopKind.Coin:
                    coins++;
                    report = "Нашли монету. +1";
                    break;
                case StopKind.Wind:
                    tailwind = true;
                    report = "Попутный ветер. Следующий ход на две клетки дальше.";
                    break;
                case StopKind.Press:
                    if (!Resolve(Tile.Press)) report = "Все вещи уже улучшены.";
                    break;
                case StopKind.Rest: return Resolve(Tile.Rest);
                case StopKind.Find: return Resolve(Tile.Find);
                case StopKind.Letter: return Resolve(Tile.Letter);
                case StopKind.Market: return Resolve(Tile.Stall);
            }
            return true;
        }

        public static Figure[] Encounter(int stage, int seed, int crowns = 0)
        {
            bool swap = Battle.Roll(seed, stage, false, 111, 2) == 1;
            Kind[] row = stage switch {
                0 => new[] { Kind.Broom },
                1 => new[] { Kind.Pin },
                2 => new[] { Kind.Broom, swap ? Kind.Eraser : Kind.Pin },
                3 => new[] { Kind.Pin, Kind.Eraser },
                4 => new[] { Kind.Broom, Kind.Pin, Kind.Broom },
                5 => new[] { Kind.Eraser, Kind.Pin, swap ? Kind.Broom : Kind.Pin },
                6 => new[] { Kind.Pin, Kind.Broom, Kind.Eraser },
                _ => new[] { Kind.Broom, Kind.Queen, Kind.Pin }
            };
            if (swap) Array.Reverse(row);
            int extra = new[] { 0, 4, 2, 5, 4, 7, 9, 18 }[stage] + Math.Min(crowns, 3) * 2;
            var enemies = new Figure[row.Length];
            for (int i = 0; i < row.Length; i++)
            {
                enemies[i] = new Figure(row[i], extra);
                if (stage == 0) enemies[i].kit.RemoveAt(1);
            }
            return enemies;
        }

        public int Active
        {
            get
            {
                int n = 0;
                foreach (var f in party) if (f.active && f.Alive) n++;
                return n;
            }
        }
        public bool Edit => page == Page.Map || page == Page.Fork || page == Page.Won;
        public bool Toggle(int i)
        {
            if (!Edit || i < 0 || i >= party.Count || !party[i].Alive) return false;
            var f = party[i];
            if (f.active ? Active <= 1 : Active >= 3) return false;
            f.active = !f.active;
            return true;
        }

        public bool Store(int i, Piece p)
        {
            if (!Edit || i < 0 || i >= party.Count || p == null || !party[i].Equip(p, -1)) return false;
            if (p.Card.Owner == Kind.Any)
            {
                party[i].kit.Remove(p);
                box.Add(p);
            }
            return true;
        }

        public bool Place(int i, Piece p, int slot)
        {
            if (!Edit || i < 0 || i >= party.Count || p == null) return false;
            var f = party[i];
            if (!f.Fits(p, slot)) return false;
            if (f.kit.Contains(p)) return f.Equip(p, slot);
            if (!box.Contains(p) || p.Card.Owner != Kind.Any || f.kit.Exists(x => x.id == p.id)) return false;
            box.Remove(p);
            f.kit.Add(p);
            p.slot = slot;
            p.pocket = -1;
            return true;
        }

        public string Blocked()
        {
            if (page != Page.Map) return "Заверши встречу";
            if (tabletop && space != Gate) return "Дойди до клетки боя";
            if (Active < 1 || Active > 3) return "Выбери от одного до трёх героев";
            foreach (var f in party)
                if (f.active && f.Alive && f.CanDamage) return null;
            return "Отряду нужен хотя бы один удар";
        }

        public bool Enter()
        {
            if (Blocked() != null) return false;
            battle = new Battle(party.FindAll(f => f.Alive && f.active).ToArray(),
                Encounter(stage, seed, crowns), seed ^ (stage * 7919 + crowns * 16127));
            page = Page.Battle;
            return true;
        }

        public bool Finish()
        {
            if (page != Page.Battle || !battle.Done) return false;
            if (battle.Lost) { page = Page.Lost; return true; }
            int leader = 1;
            foreach (var f in party) leader = Math.Max(leader, f.level);
            report = "";
            foreach (var participant in battle.heroes)
            {
                var f = party.Find(x => x.kind == participant.kind);
                f.hp = participant.hp;
                int before = f.level;
                int xp = f.level == Book.MaxLevel ? 0 : f.level < leader ? 3 : 2;
                if (!f.Alive)
                {
                    f.active = false;
                    f.pendingXp = xp;
                    report += f.Name + " смята. Поможет отдых или письмо.\n";
                    continue;
                }
                f.Gain(xp);
                if (f.level > before)
                    report += f.Name + "  •  ур. " + f.level + "   + " + f.kit[f.kit.Count - 1].Card.Name + "   •   полное здоровье\n";
                else
                {
                    report += f.Name + "   " + f.hp + "/" + f.max + (xp > 0 ? "   +" + xp + " опыта" : "   •   мастер") + "\n";
                }
            }
            battle = null;
            coins += 2;
            if (tabletop) braked = false;
            if (stage == Last)
            {
                page = Page.Crown;
                folds = 0;
                return true;
            }
            if (!tabletop && crowns == 0 && (stage == 0 || stage == 2))
            {
                var join = new Figure(stage == 0 ? Kind.Turtle : Kind.Crane);
                party.Add(join);
                report += "Теперь с нами " + join.Name + "!";
            }
            stage++;
            page = tabletop ? Page.Victory : Page.Fork;
            return true;
        }

        public bool RecruitTurtle(string name) => Recruit(Kind.Turtle, name);

        public bool Recruit(Kind kind, string name)
        {
            if (!CanFold || !HasPlan(kind) || party.Exists(f => f.kind == kind)) return false;
            var hero = new Figure(kind) { active = Active < 3 };
            if (!hero.TryName(name)) return false;
            party.Add(hero);
            if (kind == Kind.Turtle) OpenTurtleLetter();
            return true;
        }

        public bool ReturnToBoard()
        {
            if (!tabletop || page != Page.Victory) return false;
            page = Page.Map;
            return true;
        }

        public Item Offer(int choice)
        {
            int count = stage < 2 ? 4 : stage < 4 ? 8 : Book.Loot.Length;
            int start = Battle.Roll(seed, stage + 10, false, page == Page.Market ? 42 : 24, count);
            return Book.Loot[(start + choice) % count];
        }
        public bool Take(int choice)
        {
            if (page != Page.Market || choice < 0 || choice > 2) return false;
            if (choice < 2)
            {
                if (coins < ShopPrice) return false;
                box.Add(new Piece(Offer(choice)));
                coins -= ShopPrice;
                report = "Покупка в рюкзаке. Её можно надеть в мастерской.";
            }
            else report = "Прошли мимо лавки.";
            page = Page.Map;
            return true;
        }

        public Tile Path(int i)
        {
            if (i == 0) return Tile.Rest;
            if (i == 1) return Tile.Press;
            return stage % 3 == 0 ? Tile.Stall : stage % 3 == 1 ? Tile.Find : Tile.Letter;
        }
        void Recover(Figure f, int amount)
        {
            bool fallen = !f.Alive;
            f.hp = Math.Min(f.max, f.hp + amount);
            if (!fallen) return;
            f.Gain(f.pendingXp);
            f.pendingXp = 0;
            if (Active < 3) f.active = true;
        }

        public bool Visit(int i)
        {
            if (tabletop || page != Page.Fork || i < 0 || i > 2) return false;
            return Resolve(Path(i));
        }

        bool Resolve(Tile tile)
        {
            switch (tile)
            {
                case Tile.Rest:
                    foreach (var f in party) Recover(f, (f.max + 1) / 2);
                    report = "Расправили сгибы. Все вернули до половины здоровья.";
                    break;
                case Tile.Press:
                    if (!box.Exists(x => !x.plus) && !party.Exists(f => f.kit.Exists(x => !x.plus))) return false;
                    page = Page.Upgrade;
                    return true;
                case Tile.Stall: page = Page.Market; return true;
                case Tile.Letter: page = Page.Event; return true;
                case Tile.Find:
                    var item = new Piece(Offer(2));
                    box.Add(item);
                    report = "В рюкзаке теперь есть " + item.Card.Name + ".";
                    if (tabletop)
                    {
                        var sticker = space == 2 ? Sticker.Carbon : space == 17 ? Sticker.Thread : Sticker.Seal;
                        if ((collected & sticker) == 0) report += " Найдена наклейка «" + PaperRules.Name(sticker) + "».";
                        collected |= sticker;
                    }
                    break;
            }
            page = Page.Map;
            return true;
        }

        public bool Letter(bool help)
        {
            if (page != Page.Event) return false;
            if (help)
            {
                foreach (var f in party) Recover(f, 5);
                report = "Соседи помогли расправить фигурки. Всем +5 здоровья.";
            }
            else
            {
                box.Add(new Piece(Item.Scissors));
                report = "В рюкзаке теперь есть Ножницы.";
            }
            page = Page.Map;
            return true;
        }

        public bool Improve(Piece item)
        {
            if (page != Page.Upgrade || item == null || item.plus ||
                (!box.Contains(item) && !party.Exists(f => f.kit.Contains(item)))) return false;
            item.plus = true;
            report = "В мастерской улучшен предмет «" + item.Card.Name + "».";
            page = Page.Map;
            return true;
        }

        public bool FoldCrown()
        {
            if (page != Page.Crown) return false;
            if (++folds < 3) return true;
            if (!tabletop && !party.Exists(f => f.kind == Kind.Lion)) party.Add(new Figure(Kind.Lion) { active = false });
            page = Page.Won;
            crowns++;
            return true;
        }

        public bool Continue()
        {
            if (page != Page.Won) return false;
            stage = 3;
            seed = Battle.Roll(seed, crowns, false, 0, int.MaxValue);
            if (tabletop) space = Gates[stage - 1];
            page = tabletop ? Page.Map : Page.Fork;
            return true;
        }
    }
}
