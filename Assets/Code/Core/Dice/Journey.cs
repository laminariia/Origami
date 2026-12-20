using System;
using System.Collections.Generic;

namespace Origami.Core.Dice
{
    public enum Page { Map, Battle, Prize, Fork, Upgrade, Market, Event, Lost, Crown, Won }
    public enum Tile { Rest, Press, Stall, Letter, Find }

    [Serializable]
    public sealed partial class Journey
    {
        public const int Last = 7;
        public const int Format = 2;
        public int version = Format;
        public int seed, stage, coins, crowns, folds;
        public Page page;
        public string report = "";
        public List<Figure> party = new List<Figure>();
        public List<Piece> box = new List<Piece>();
        public Battle battle;

        public Journey(int seed)
        {
            this.seed = seed;
            party.Add(new Figure(Kind.Frog));
        }

        public static readonly string[] Places = { "Крыльцо", "Переулок", "Площадь", "Старый мост",
            "Почта", "Крыши", "У ворот", "Замок Королевы" };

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
            if (stage == Last)
            {
                page = Page.Crown;
                folds = 0;
                return true;
            }
            if (crowns == 0 && (stage == 0 || stage == 2))
            {
                var join = new Figure(stage == 0 ? Kind.Turtle : Kind.Crane);
                party.Add(join);
                report += "Теперь с нами " + join.Name + "!";
            }
            page = Page.Prize;
            return true;
        }

        public Item Offer(int choice)
        {
            if (stage == 0 && page == Page.Prize) return choice == 0 ? Item.Stitch : Item.Pinwheel;
            int count = stage < 2 ? 4 : stage < 4 ? 8 : Book.Loot.Length;
            int start = Battle.Roll(seed, stage + 10, false, page == Page.Market ? 42 : 24, count);
            return Book.Loot[(start + choice) % count];
        }
        public bool Take(int choice)
        {
            bool shop = page == Page.Market;
            if (page != Page.Prize && !shop) return false;
            if (choice < 0 || choice > 2 || (shop && choice < 2 && coins < 3)) return false;
            if (choice < 2)
            {
                box.Add(new Piece(Offer(choice)));
                if (shop) coins -= 3;
            }
            else if (!shop) coins++;
            if (shop) report=choice<2?"Покупка в рюкзаке. Её можно надеть в мастерской.":"Прошли мимо лавки.";
            if (!shop) stage++;
            page = shop ? Page.Map : Page.Fork;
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
            if (page != Page.Fork || i < 0 || i > 2) return false;
            switch (Path(i))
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
            if (!party.Exists(f => f.kind == Kind.Lion)) party.Add(new Figure(Kind.Lion) { active = false });
            page = Page.Won;
            crowns++;
            return true;
        }

        public bool Continue()
        {
            if (page != Page.Won) return false;
            stage = 3;
            seed = Battle.Roll(seed, crowns, false, 0, int.MaxValue);
            page = Page.Fork;
            return true;
        }
    }
}
