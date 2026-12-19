using System;

namespace Origami.Core.Dice
{
    // Numeric ordering is part of save format 1 and the paper portrait atlas.
    public enum Kind { Frog, Turtle, Crane, Broom, Pin, Eraser, Lion, Queen, Paper, Any }
    public enum Item
    {
        Hop, Tongue, Spring, Splash, Leap,
        Shell, Patch, Bash, Canopy, Current,
        Fan, Tailwind, Beak, PaperCut, Flight,
        Roar, Pride, Claw, Mane, Dawn,
        Pinwheel, Stitch, Pencil, Scissors, Compass, Bandage, Ink, Foil, Stamp, Ribbon, Star, Kite,
        Sweep, Dust, Bite, Clamp, Rub, Tape, Order, Decree
    }
    public enum Need { Any, Low, High, Even, Odd, Three, Twins, Different, Pair, Passive }
    public enum Aim { Enemy, AllEnemies, Adjacent, WeakestPair, Random, Self, Friend, Everyone, Dice }

    public sealed class Card
    {
        public readonly Item Id;
        public readonly Kind Owner;
        public readonly string Name, Text;
        public readonly Aim Aim;
        public readonly Need Need;
        public readonly int Size, Uses, Charge;
        public readonly bool Plus;
        public int Cost => Need == Need.Passive ? 0 :
            Need == Need.Twins || Need == Need.Different || Need == Need.Pair ? 2 : 1;
        public string Rule => Id == Item.Scissors && Plus ? "2–6" : Id == Item.Pencil ? "1–5" : Need switch {
            Need.Low => "1–3", Need.High => "4–6", Need.Even => "Чётное", Need.Odd => "Нечётное",
            Need.Three => "Ровно 3", Need.Twins => "Дубль", Need.Different => "Разные",
            Need.Pair => "Два любых", Need.Passive => "Авто", _ => Charge > 0 ? "Сумма " + Charge : "Любое"
        };
        public string Target => Aim switch {
            Aim.Friend => "Союзник", Aim.Everyone => "Весь отряд", Aim.Self => "Себе",
            Aim.Dice => "Кубик", Aim.WeakestPair => "Двое слабых", Aim.Adjacent => "Цель и соседи",
            Aim.AllEnemies => "Все враги", Aim.Random => "Случайный враг", _ => "Враг"
        };
        public bool Accepts(int a, int b = 0)
        {
            if (a < 1 || a > 6 || Cost == 0 || (Cost == 2 && (b < 1 || b > 6))) return false;
            return Need switch {
                Need.Low => a <= 3, Need.High => a >= 4, Need.Even => a % 2 == 0,
                Need.Odd => a % 2 == 1, Need.Three => a == 3, Need.Twins => a == b,
                Need.Different => a != b, _ => true
            };
        }

        public Card(Item id, Kind owner, string name, Aim target, string text, bool plus,
                    Need need, int size, int uses, int charge)
        {
            Id = id; Owner = owner; Name = name + (plus ? " +" : ""); Aim = target;
            Text = text; Plus = plus; Need = need; Size = size; Uses = uses; Charge = charge;
        }
    }

    public static class Book
    {
        public static readonly string[] Names =
            { "Лягушка", "Черепаха", "Журавль", "Метёлка", "Прищепка", "Ластик", "Лев", "Королева", "Paper", "Общее" };
        public static readonly int[] Health = { 19, 24, 17, 13, 16, 15, 22, 30 };
        public static readonly int[] Next = { 2, 4, 5, 5, 0 };
        public const int MaxLevel = 5;
        public static readonly Item[][] Lessons = {
            new[] { Item.Hop, Item.Tongue, Item.Spring, Item.Splash, Item.Leap },
            new[] { Item.Shell, Item.Patch, Item.Bash, Item.Canopy, Item.Current },
            new[] { Item.Fan, Item.Tailwind, Item.Beak, Item.PaperCut, Item.Flight },
            new[] { Item.Sweep, Item.Dust }, new[] { Item.Bite, Item.Clamp },
            new[] { Item.Rub, Item.Tape },
            new[] { Item.Roar, Item.Pride, Item.Claw, Item.Mane, Item.Dawn },
            new[] { Item.Order, Item.Decree }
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
                Add(Item.Hop, "Пружинка", Aim.Enemy, p ? "Урон по грани +1. На 1–3 даёт сгиб." : "Урон по грани. На 1–3 даёт сгиб.", uses:2);
                Add(Item.Tongue, "Язычок", Aim.Enemy, "4 урона. По сгибу ещё +3.", p ? Need.Any : Need.Low);
                Add(Item.Spring, "Разгон", Aim.Self, p ? "Сила +3. Верни грань на 1 выше." : "Сила +2. Верни грань на 1 выше.", Need.Odd);
                Add(Item.Splash, "Брызги", Aim.WeakestPair, "По 3 урона и сгиб двум слабым.", Need.Even, p ? 1 : 2);
                Add(Item.Leap, "В высоту", Aim.Enemy, "15 урона при полном заряде.", size:2, uses:3, charge:p ? 8 : 10);

                k = Kind.Turtle;
                Add(Item.Shell, "Створки", Aim.Friend, p ? "Щит по грани +2. Дай силу +1." : "Щит по грани +1. Дай силу +1.");
                Add(Item.Patch, "Заплатка", Aim.Friend, p ? "Лечит 5. Снимает кляксу и сгиб." : "Лечит 4. Снимает кляксу.", Need.Low);
                Add(Item.Bash, "Панцирь", Aim.Enemy, "Урон по грани + свой щит, до +6.", p ? Need.Any : Need.Even);
                Add(Item.Canopy, "Под зонтом", Aim.Everyone, p ? "Всем по 4 щита." : "Всем по 3 щита.", Need.High, 2);
                Add(Item.Current, "Волна", Aim.Everyone, "Всем +4 здоровья и +2 силы.", p ? Need.Pair : Need.Different, 2);

                k = Kind.Crane;
                Add(Item.Fan, "Взмах", Aim.AllEnemies, p ? "Всем 2/3/4. На 6 ещё сгиб." : "Всем урон 2. С 3 — 3, на 6 — 4.", size:2);
                Add(Item.Tailwind, "Ветер", Aim.Dice, "Переверни кубик. Сила +1 себе.", uses:p ? 2 : 1);
                Add(Item.Beak, "Клюв", Aim.Enemy, "5 урона и 2 кляксы.", p ? Need.Any : Need.Odd);
                Add(Item.PaperCut, "По кромке", Aim.Adjacent, "Цели 6 урона, соседям по 3.", p ? Need.Low : Need.Three, 2);
                Add(Item.Flight, "Перелёт", Aim.WeakestPair, "Сумма урона каждому из двух.", p ? Need.Pair : Need.Different, 2);

                k = Kind.Lion;
                Add(Item.Roar, "Рык", Aim.Enemy, p ? "Урон по грани. При ране +3." : "Урон по грани. При ране +2.", uses:2);
                Add(Item.Pride, "Прайд", Aim.Everyone, "Сила +2 каждому.", p ? Need.Any : Need.Low);
                Add(Item.Claw, "Коготь", Aim.Enemy, p ? "9 урона. Себе 1 урон." : "9 урона. Себе 3 урона.", Need.High);
                Add(Item.Mane, "Грива", Aim.AllEnemies, "Всем 7 урона при полном заряде.", size:2, uses:3, charge:p ? 9 : 12);
                Add(Item.Dawn, "Рассвет", Aim.Friend, "Лечит 8. Сила +4.", p ? Need.Pair : Need.Twins);

                k = Kind.Any;
                Add(Item.Pinwheel, "Вертушка", Aim.Dice, "Брось этот кубик ещё раз.", uses:p ? 2 : 1);
                Add(Item.Stitch, "Стежок", Aim.Enemy, "3 урона и сгиб.", p ? Need.Any : Need.Odd);
                Add(Item.Pencil, "Карандаш", Aim.Dice, "Повысь грань на 1, до 6.", uses:p ? 2 : 1);
                Add(Item.Scissors, "Ножницы", Aim.Dice, p ? "Раздели 2–6 пополам." : "Раздели 4–6 пополам.", p ? Need.Any : Need.High, 2);
                Add(Item.Compass, "Циркуль", Aim.Enemy, "Урон по сумме +3.", p ? Need.Pair : Need.Twins, 2);
                Add(Item.Bandage, "Скотч", Aim.Friend, p ? "Лечит 4. Дважды за бой." : "Лечит 3. Дважды за бой.", Need.Even);
                Add(Item.Ink, "Чернила", Aim.Enemy, "Клякса 3. Обходит щит.", p ? Need.Low : Need.Three);
                Add(Item.Foil, "Фольга", Aim.Self, p ? "В начале хода +2 щита." : "В начале хода +1 щит.", Need.Passive,uses:0);
                Add(Item.Stamp, "Штамп", Aim.Dice, "Две копии грани вместо одной.", p ? Need.Low : Need.Three, 2);
                Add(Item.Ribbon, "Лента", Aim.Friend, "Сними сгиб и слабость. Щит 3.", p ? Need.Any : Need.Odd);
                Add(Item.Star, "Искра", Aim.Random, p ? "Случайному врагу 6 урона." : "Случайному врагу 5 урона.", Need.Low);
                Add(Item.Kite, "Змей", Aim.Enemy, "Урон по грани +1.", size:p ? 1 : 2);

                k = Kind.Broom;
                Add(Item.Sweep, "Вжух", Aim.Enemy, "Половина грани вверх +1.", uses:2);
                Add(Item.Dust, "Пыль", Aim.Enemy, "1 урон, сгиб и слабость.", Need.Low);
                k = Kind.Pin;
                Add(Item.Bite, "Щелчок", Aim.Enemy, "Урон по грани. По сгибу +2.");
                Add(Item.Clamp, "Зажим", Aim.Friend, "Щит 4.", Need.Even);
                k = Kind.Eraser;
                Add(Item.Rub, "Затирка", Aim.Enemy, "2 урона и 2 кляксы.");
                Add(Item.Tape, "Подклейка", Aim.Friend, "Лечит 4 и убирает сгиб.", Need.High);
                k = Kind.Queen;
                Add(Item.Order, "Уберите!", Aim.AllEnemies, "По 3 урона всем. На 6 — сгиб.");
                Add(Item.Decree, "Указ", Aim.Enemy, "9 урона. Нужна сумма 8.", size:2, uses:3, charge:8);
            }
        }
    }
}
