using System;

namespace Origami.Core.Dice
{
    public enum PaperStock { Plain, Lined, Corrugated }

    [Flags]
    public enum Sticker { None = 0, Carbon = 1, Thread = 2, Seal = 4 }

    public static class PaperRules
    {
        public const int Capacity = 3;
        public static int Cost(Sticker flags) =>
            ((flags & Sticker.Carbon) != 0 ? 1 : 0) +
            ((flags & Sticker.Thread) != 0 ? 2 : 0) +
            ((flags & Sticker.Seal) != 0 ? 3 : 0);

        public static bool Valid(PaperStock paper, Sticker flags) =>
            (uint)paper <= (uint)PaperStock.Corrugated &&
            (flags & ~(Sticker.Carbon | Sticker.Thread | Sticker.Seal)) == 0 && Cost(flags) <= Capacity;

        public static string Name(Sticker s) => s switch {
            Sticker.Carbon => "Копирка",
            Sticker.Thread => "Красная нить",
            Sticker.Seal => "Печать мастера",
            _ => "Без наклеек"
        };

        public static string Name(PaperStock p) => p switch {
            PaperStock.Corrugated => "Гофра",
            PaperStock.Lined => "В линейку",
            _ => "Обычная"
        };

        public static string Description(PaperStock p) => p == PaperStock.Corrugated
            ? "В начале боя +2 щита владельцу." : "Без боевого бонуса.";

        public static string Description(Sticker s) => s switch {
            Sticker.Carbon => "Раз за раунд, когда удар сбивает последний щит, нападающий получает Сгиб (+2 урона).",
            Sticker.Thread => "Раз за раунд +1 силы, если союзник тратит твой Сгиб. Предел силы 4.",
            Sticker.Seal => "Раз за бой твой удар сохраняет Сгиб на выжившей цели ещё на один удар, если не ставит новый.",
            _ => "Без боевого бонуса."
        };
    }

    public readonly struct PaperEffect
    {
        public readonly int Owner, Target;
        public readonly Sticker Sticker;
        public PaperEffect(int owner, int target, Sticker sticker)
        {
            Owner = owner;
            Target = target;
            Sticker = sticker;
        }

        public string Text => Sticker switch {
            Sticker.Carbon => "Копирка · Сгиб на враге (+2)",
            Sticker.Thread => "Красная нить · +1 силы за Сгиб",
            Sticker.Seal => "Печать мастера · Сгиб остался",
            _ => "Гофра · +2 щита"
        };
    }
}
