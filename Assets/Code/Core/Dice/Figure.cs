using System;
using System.Collections.Generic;

namespace Origami.Core.Dice
{
    [Serializable]
    public sealed class Piece
    {
        public Item id;
        // Column-major: 0 above 1 on the left, 2 above 3 on the right.
        public int slot = -1, pocket = -1;
        public int Anchor(int cell) => Card.Size==2 ? cell & ~1 : cell;
        public bool plus;
        public int spent, charge, heals;
        public Card Card => Book.Get(id, plus);
        public Piece(Item id) { this.id = id; }
        public Piece Copy() => (Piece)MemberwiseClone();
    }

    [Serializable]
    public sealed class Figure
    {
        public Kind kind;
        public int work;
        public string nickname = "";
        public int hp, max, xp, level = 1;
        public bool active = true;
        public int pendingXp;
        public int shield, crease, blot, weak, power;
        public PaperStock paper;
        public Sticker stickers;
        // Zero also represents marks loaded from older saves without attribution.
        public int creaseOwner;
        public bool carbonUsed, threadUsed, sealUsed;
        public List<Piece> kit = new List<Piece>();
        public bool Alive => hp > 0;
        public string Name => string.IsNullOrEmpty(nickname) ? Book.Names[(int)kind] : nickname;
        public int Next => Book.Next[level - 1];
        public int Room
        {
            get
            {
                int n = 4;
                foreach (var item in kit) if (item.slot >= 0) n -= item.Card.Size;
                return n;
            }
        }

        public Figure(Kind kind, int extraHealth = 0)
        {
            if (!Book.IsFighter(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
            this.kind = kind;
            max = hp = Book.Health[(int)kind] + extraHealth;
            var lessons = Book.Lessons[(int)kind];
            Learn(lessons[0]);
            if (!IsHero(kind)) Learn(lessons[1]);
        }
        public static bool IsHero(Kind k) =>
            k == Kind.Helper || k == Kind.Frog || k == Kind.Crane || k == Kind.Turtle || k == Kind.Lion;

        public static bool ValidName(string value)
        {
            if (string.IsNullOrEmpty(value)) return true;
            if (value.Length > 12 || value[0] == ' ' || value[value.Length - 1] == ' ') return false;
            bool letter = false;
            foreach (char c in value)
            {
                if (c is >= 'А' and <= 'я' or 'Ё' or 'ё' or >= 'A' and <= 'Z' or >= 'a' and <= 'z')
                    letter = true;
                else if (c != ' ' && c != '-' && (c < '0' || c > '9')) return false;
            }
            return letter;
        }

        public bool CanName => IsHero(kind);

        public bool TryName(string value)
        {
            value = value?.Trim(' ');
            if (!CanName || string.IsNullOrEmpty(value) || !ValidName(value)) return false;
            nickname = value;
            return true;
        }

        public Figure Copy()
        {
            var result = (Figure)MemberwiseClone();
            result.kit = new List<Piece>(kit.Count);
            foreach (var piece in kit) result.kit.Add(piece.Copy());
            return result;
        }

        public Piece At(int slot)
        {
            if (slot < 0 || slot >= 4) return null;
            foreach (var item in kit)
                if (item.slot >= 0 && slot >= item.slot && slot < item.slot + item.Card.Size)
                    return item;
            return null;
        }

        public bool Fits(Piece item, int slot)
        {
            var card = item.Card;
            if (card.Owner != Kind.Any && card.Owner != kind) return false;
            if (slot < 0 || slot >= 4 || slot != item.Anchor(slot)) return false;
            for (int i = slot; i < slot + card.Size; ++i)
            {
                var old = At(i);
                if (old != null && old != item) return false;
            }
            return true;
        }

        public bool Equip(Piece item, int slot)
        {
            if (!kit.Contains(item) || (slot != -1 && !Fits(item, slot))) return false;
            item.slot = slot;
            item.pocket = -1;
            return true;
        }

        public Piece Learn(Item id)
        {
            var card = Book.Get(id);
            if (card.Owner != Kind.Any && card.Owner != kind) throw new ArgumentException("Чужая схема");
            var item = new Piece(id);
            kit.Add(item);
            for (int slot = 0; slot < 4; slot++) if (Equip(item, slot)) break;
            return item;
        }

        public void Gain(int amount)
        {
            if (!IsHero(kind) || amount < 0) throw new ArgumentException();
            if (level >= Book.MaxLevel) return;
            xp += amount;
            while (level < Book.MaxLevel && xp >= Next)
            {
                xp -= Next;
                max += 3;
                hp = max;
                Learn(Book.Lessons[(int)kind][level++]);
            }
            if (level == Book.MaxLevel) xp = 0;
        }

        public bool CanDamage
        {
            get
            {
                foreach (var piece in kit)
                    if (piece.slot >= 0 && Battle.Offensive(piece.Card.Aim)) return true;
                return false;
            }
        }
    }
}
