using System;

namespace Origami.Core.Dice
{
    // Numeric ordering is part of save format 1 and the paper portrait atlas.
    public enum Kind { Frog, Turtle, Crane, Broom, Pin, Eraser, Lion, Queen, Paper, Any, Helper }
    public enum Item
    {
        Hop, Tongue, Spring, Splash, Leap,
        Shell, Patch, Bash, Canopy, Current,
        Fan, Tailwind, Beak, PaperCut, Flight,
        Roar, Pride, Claw, Mane, Dawn,
        Pinwheel, Stitch, Pencil, Scissors, Compass, Bandage, Ink, Foil, Stamp, Ribbon, Star, Kite,
        Sweep, Dust, Bite, Clamp, Rub, Tape, Order, Decree,
        Wrench, Bolt, WindUp, SpareParts, Flywheel
    }
    public enum Need { Any, Low, High, Even, Odd, Three, Twins, Different, Pair, Passive, MaxFive, MinTwo }
    public enum Aim { Enemy, AllEnemies, Adjacent, WeakestPair, Random, Self, Friend, Everyone, Dice }

    public sealed class Card
    {
        public readonly Item Id;
        public readonly Kind Owner;
        public readonly string Name, Text;
        public readonly string[] Lines;
        public readonly Aim Aim;
        public readonly Need Need;
        public readonly int Size, Uses, Charge;
        public readonly bool Plus;
        public int Cost => Need == Need.Passive ? 0 :
            Need == Need.Twins || Need == Need.Different || Need == Need.Pair ? 2 : 1;
        public int MinFace => Need switch { Need.High => 4, Need.MinTwo => 2, Need.Three => 3, _ => 1 };
        public int MaxFace => Need switch { Need.Low or Need.Three => 3, Need.MaxFive => 5, _ => 6 };
        public string Rule => Need switch {
            Need.Low or Need.High or Need.MaxFive or Need.MinTwo => MinFace + "–" + MaxFace,
            Need.Even => "Чётное", Need.Odd => "Нечётное",
            Need.Three => "Ровно " + MinFace, Need.Twins => "Дубль", Need.Different => "Разные",
            Need.Pair => "Два любых", Need.Passive => "Авто", _ => Charge > 0 ? "Сумма " + Charge : "Любое"
        };
        public string Target => Aim switch {
            Aim.Friend => "Союзник", Aim.Everyone => "Весь отряд", Aim.Self => "Себе",
            Aim.Dice => "Кубик", Aim.WeakestPair => "Двое слабых", Aim.Adjacent => "Цель и соседи",
            Aim.AllEnemies => "Все враги", Aim.Random => "Случайный враг", _ => "Враг"
        };
        public bool Accepts(int a, int b = 0)
        {
            if (a < MinFace || a > MaxFace || Cost == 0 || (Cost == 2 && (b < 1 || b > 6))) return false;
            return Need switch {
                Need.Even => a % 2 == 0, Need.Odd => a % 2 == 1, Need.Twins => a == b,
                Need.Different => a != b, _ => true
            };
        }

        public Card(Item id, Kind owner, string name, Aim target, string text, bool plus,
                    Need need, int size, int uses, int charge)
        {
            Id = id; Owner = owner; Name = name + (plus ? " +" : ""); Aim = target;
            Lines = text.Split('\n');
            Text = text.Replace("\n", ". "); Plus = plus; Need = need; Size = size; Uses = uses; Charge = charge;
        }
    }

    public static class Book
    {
        public static readonly string[] Names =
            { "Лягушка", "Черепаха", "Журавль", "Метёлка", "Прищепка", "Ластик", "Лев", "Королева", "Paper", "Общее", "Миньон" };
        public static readonly int[] Health = { 19, 24, 17, 13, 16, 15, 22, 30, 0, 0, 19 };
        public static bool IsFighter(Kind kind) => (uint)kind < Health.Length && Health[(int)kind] > 0;
        public static readonly int[] Next = { 2, 4, 5, 5, 0 };
        public const int MaxLevel = 5;
        public const int HeroCount = 5;
        public static readonly Item[][] Lessons = {
            new[] { Item.Hop, Item.Tongue, Item.Spring, Item.Splash, Item.Leap },
            new[] { Item.Shell, Item.Patch, Item.Bash, Item.Canopy, Item.Current },
            new[] { Item.Fan, Item.Tailwind, Item.Beak, Item.PaperCut, Item.Flight },
            new[] { Item.Sweep, Item.Dust }, new[] { Item.Bite, Item.Clamp },
            new[] { Item.Rub, Item.Tape },
            new[] { Item.Roar, Item.Pride, Item.Claw, Item.Mane, Item.Dawn },
            new[] { Item.Order, Item.Decree },
            Array.Empty<Item>(), Array.Empty<Item>(),
            new[] { Item.Wrench, Item.Bolt, Item.WindUp, Item.SpareParts, Item.Flywheel }
        };
        public static readonly Item[] Loot = { Item.Pinwheel, Item.Stitch, Item.Pencil, Item.Scissors,
            Item.Compass, Item.Bandage, Item.Ink, Item.Foil, Item.Stamp, Item.Ribbon, Item.Star, Item.Kite };
        static readonly Card[,] Catalog = new Card[Enum.GetValues(typeof(Item)).Length, 2];
        public static Card Get(Item id, bool plus = false) => Catalog[(int)id, plus ? 1 : 0];

        static Book()
        {
            for (int i = 0; i < 2; i++)
            {
                bool p = i == 1;
                Kind k = Kind.Frog;
                void Add(Item id, string name, Aim aim, string text, Need rule = Need.Any,
                         int size = 1, int uses = 1, int charge = 0)
                {
                    Catalog[(int)id, i] = new Card(id, k, name, aim, text, p, rule, size, uses, charge);
                }
                string starter = p ? "Нанести □ + 1 урона\nСгиб на 1, 2 или 3" : "Нанести □ урона\nСгиб на 1, 2 или 3";
                Add(Item.Hop, "Пружинка", Aim.Enemy, starter, uses:2);
                Add(Item.Tongue, "Язычок", Aim.Enemy, "Нанести 4 урона\n+3 по сгибу", p ? Need.Any : Need.Low);
                Add(Item.Spring, "Разгон", Aim.Self, p ? "Вернуть □ + 1\nСила +3 себе" : "Вернуть □ + 1\nСила +2 себе", Need.Odd);
                Add(Item.Splash, "Брызги", Aim.WeakestPair, "Двум слабейшим врагам\nпо 3 урона и сгиб", Need.Even, p ? 1 : 2);
                Add(Item.Leap, "В высоту", Aim.Enemy, "Нанести 15 урона", size:2, uses:3, charge:p ? 8 : 10);

                k = Kind.Helper;
                Add(Item.Wrench, "Ключ", Aim.Enemy, starter, uses:2);
                Add(Item.Bolt, "Болтик", Aim.Enemy, p ? "Нанести 6 урона\nСлабость по сгибу" : "Нанести 5 урона\nСлабость по сгибу", Need.Even);
                Add(Item.WindUp, "Завод", Aim.Self, p ? "Вернуть □ + 2\nЩит 3 себе" : "Вернуть □ + 2\nЩит 2 себе", Need.Low);
                Add(Item.SpareParts, "Запас деталей", Aim.Friend, "Лечение 3\nЩит 3 союзнику", p ? Need.Any : Need.High);
                Add(Item.Flywheel, "Маховик", Aim.AllEnemies, "Всем врагам по 6 урона\nНаложить сгиб", size:2, uses:3, charge:p ? 9 : 11);

                k = Kind.Turtle;
                Add(Item.Shell, "Створки", Aim.Friend, p ? "Щит □ + 2 союзнику\nСила +1" : "Щит □ + 1 союзнику\nСила +1");
                Add(Item.Patch, "Заплатка", Aim.Friend, p ? "Лечение 5\nСнять кляксы и сгиб" : "Лечение 4\nСнять все кляксы", Need.Low);
                Add(Item.Bash, "Панцирь", Aim.Enemy, "Урон = □ + свой щит\nБонус до +6", p ? Need.Any : Need.Even);
                Add(Item.Canopy, "Под зонтом", Aim.Everyone, p ? "Щит 4 всему отряду" : "Щит 3 всему отряду", Need.High, 2);
                Add(Item.Current, "Волна", Aim.Everyone, "Всему отряду\nЛечение 4 и сила +2", p ? Need.Pair : Need.Different, 2);

                k = Kind.Crane;
                Add(Item.Fan, "Взмах", Aim.AllEnemies, p ? "Всем врагам по 2 урона\nНа 3, 4 или 5 по 3\nНа 6 по 4 и сгиб" : "Всем врагам по 2 урона\nНа 3, 4 или 5 по 3\nНа 6 по 4", size:2);
                Add(Item.Tailwind, "Ветер", Aim.Dice, "Перевернуть кубик\nСила +1 себе", uses:p ? 2 : 1);
                Add(Item.Beak, "Клюв", Aim.Enemy, "Нанести 5 урона\nКлякса +2", p ? Need.Any : Need.Odd);
                Add(Item.PaperCut, "По кромке", Aim.Adjacent, "Цели 6 урона\nСоседям по 3", p ? Need.Low : Need.Three, 2);
                Add(Item.Flight, "Перелёт", Aim.WeakestPair, "Двум слабейшим врагам\nпо □ + □ урона", p ? Need.Pair : Need.Different, 2);

                k = Kind.Lion;
                Add(Item.Roar, "Рык", Aim.Enemy, p ? "Нанести □ урона\n+3, если Лев ранен" : "Нанести □ урона\n+2, если Лев ранен", uses:2);
                Add(Item.Pride, "Прайд", Aim.Everyone, "Сила +2 всему отряду", p ? Need.Any : Need.Low);
                Add(Item.Claw, "Коготь", Aim.Enemy, p ? "Нанести 9 урона\nПотерять 1 ед. здоровья" : "Нанести 9 урона\nПотерять 3 ед. здоровья", Need.High);
                Add(Item.Mane, "Грива", Aim.AllEnemies, "Всем врагам по 7 урона", size:2, uses:3, charge:p ? 9 : 12);
                Add(Item.Dawn, "Рассвет", Aim.Friend, "Лечение 8 союзнику\nСила +4", p ? Need.Pair : Need.Twins);

                k = Kind.Any;
                Add(Item.Pinwheel, "Вертушка", Aim.Dice, "Перебросить кубик", uses:p ? 2 : 1);
                Add(Item.Stitch, "Стежок", Aim.Enemy, "Нанести 3 урона\nНаложить сгиб", p ? Need.Any : Need.Odd);
                Add(Item.Pencil, "Карандаш", Aim.Dice, "Вернуть □ + 1", Need.MaxFive, uses:p ? 2 : 1);
                Add(Item.Scissors, "Ножницы", Aim.Dice, "Разделить кубик пополам\nИз 5 выйдут 3 и 2", p ? Need.MinTwo : Need.High, 2);
                Add(Item.Compass, "Циркуль", Aim.Enemy, "Нанести □ + □ + 3 урона", p ? Need.Pair : Need.Twins, 2);
                Add(Item.Bandage, "Скотч", Aim.Friend, p ? "Лечение 4 союзнику" : "Лечение 3 союзнику", Need.Even);
                Add(Item.Ink, "Чернила", Aim.Enemy, "Клякса +3\nСквозь щит", p ? Need.Low : Need.Three);
                Add(Item.Foil, "Фольга", Aim.Self, p ? "В начале хода\nЩит 2 себе" : "В начале хода\nЩит 1 себе", Need.Passive,uses:0);
                Add(Item.Stamp, "Штамп", Aim.Dice, "Скопировать кубик\nВернуть оба", p ? Need.Low : Need.Three, 2);
                Add(Item.Ribbon, "Лента", Aim.Friend, "Щит 3 союзнику\nСнять сгиб и слабость", p ? Need.Any : Need.Odd);
                Add(Item.Star, "Искра", Aim.Random, p ? "Случайному врагу\n6 урона" : "Случайному врагу\n5 урона", Need.Low);
                Add(Item.Kite, "Змей", Aim.Enemy, "Нанести □ + 1 урона", size:p ? 1 : 2);

                k = Kind.Broom;
                Add(Item.Sweep, "Вжух", Aim.Enemy, "Урон = □ / 2 + 1\nОкруглить вверх", uses:2);
                Add(Item.Dust, "Пыль", Aim.Enemy, "Нанести 1 урон\nСгиб и слабость", Need.Low);
                k = Kind.Pin;
                Add(Item.Bite, "Щелчок", Aim.Enemy, "Нанести □ урона\n+2 по сгибу");
                Add(Item.Clamp, "Зажим", Aim.Friend, "Щит 4 союзнику", Need.Even);
                k = Kind.Eraser;
                Add(Item.Rub, "Затирка", Aim.Enemy, "Нанести 2 урона\nКлякса +2");
                Add(Item.Tape, "Подклейка", Aim.Friend, "Лечение 4\nСнять сгиб", Need.High);
                k = Kind.Queen;
                Add(Item.Order, "Уберите!", Aim.AllEnemies, "Всем врагам по 3 урона\nСгиб на 6");
                Add(Item.Decree, "Указ", Aim.Enemy, "Нанести 9 урона", size:2, uses:3, charge:8);
            }
        }
    }
}
