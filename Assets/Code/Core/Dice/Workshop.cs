using System;
using System.Collections.Generic;

namespace Origami.Core.Dice
{
    [Serializable]
    public sealed class Work
    {
        public int number;
        public string edition;
        public Kind kind;
        public PaperStock paper;
        public Sticker stickers;
    }

    public sealed partial class Journey
    {
        public List<Work> works = new List<Work>();
        public Sticker collected;
        public const Sticker Pair = Sticker.Carbon | Sticker.Thread;
        public const Sticker AllStickers = Pair | Sticker.Seal;

        public void OpenTurtleLetter()
        {
            if (tabletop && HasTurtle) collected |= Pair;
        }

        public Sticker AvailableFor(int number)
        {
            var free = collected;
            foreach (var piece in works)
                if (piece.number != number) free &= ~piece.stickers;
            foreach (var f in party)
                if (f.work == 0) free &= ~f.stickers;
            return free;
        }

        public Figure Owner(int number) => number > 0 ? party.Find(f => f.work == number) : null;

        public bool BuySticker(Sticker item)
        {
            if (!tabletop || page != Page.Market || coins < ShopPrice ||
                (item != Sticker.Carbon && item != Sticker.Thread && item != Sticker.Seal) ||
                (collected & item) != 0) return false;
            coins -= ShopPrice;
            collected |= item;
            report = "Наклейка «" + PaperRules.Name(item) + "» в коллекции.";
            page = Page.Map;
            return true;
        }

        public bool SaveWork(Work work)
        {
            if (!CanFold || work == null || work.number <= 0 || !HasPlan(work.kind) ||
                !Guid.TryParseExact(work.edition, "N", out _) || works.Exists(w => w.edition == work.edition) ||
                !PaperRules.Valid(work.paper, work.stickers) || (work.stickers & ~AvailableFor(work.number)) != 0)
                return false;
            int index = works.FindIndex(w => w.number == work.number);
            if (index >= 0)
            {
                if (works[index].kind != work.kind) return false;
                works[index] = work;
            }
            else works.Add(work);
            var hero = Owner(work.number);
            if (hero != null) Wear(hero, work);
            return true;
        }

        static void Wear(Figure hero, Work work)
        {
            hero.work = work.number;
            hero.paper = work.paper;
            hero.stickers = work.stickers;
        }

        public bool LinkWork(int number, string name)
        {
            var work = works.Find(w => w.number == number);
            if (!CanFold || work == null || Owner(number) != null) return false;
            var hero = party.Find(f => f.kind == work.kind);
            if (hero == null)
            {
                if (!Recruit(work.kind, name)) return false;
                hero = party[party.Count-1];
            }
            else if (hero.Name != name && !hero.TryName(name)) return false;
            Wear(hero, work);
            return true;
        }

        public bool ForgetWork(int number)
        {
            if (!CanFold || Owner(number) != null) return false;
            return works.RemoveAll(w => w.number == number) > 0;
        }

        public bool ValidWorks()
        {
            if (works == null || (collected & ~AllStickers) != 0 || !tabletop && (collected != 0 || works.Count != 0)) return false;
            var ids = new HashSet<int>();
            var editions = new HashSet<string>();
            var unused = collected;
            foreach (var w in works)
            {
                if (w == null || w.number < 1 || !ids.Add(w.number) || !HasPlan(w.kind) ||
                    !Guid.TryParseExact(w.edition, "N", out _) || !editions.Add(w.edition) ||
                    !PaperRules.Valid(w.paper, w.stickers) || (w.stickers & ~unused) != 0) return false;
                unused &= ~w.stickers;
            }
            foreach (var f in party)
            {
                if (f.work == 0)
                {
                    if ((f.stickers & ~unused) != 0) return false;
                    unused &= ~f.stickers;
                }
                else if (!works.Exists(w => w.number == f.work && w.kind == f.kind &&
                    w.paper == f.paper && w.stickers == f.stickers)) return false;
            }
            return true;
        }
    }
}
