using System.Collections.Generic;

namespace Origami.Core.Dice
{
    public sealed partial class Journey
    {
        public const int PageSize = 16;

        // Stored personal schemes keep their owner. The common box holds only unassigned gear.
        public IEnumerable<Piece> Backpack()
        {
            foreach (var f in party)
                foreach (var p in f.kit)
                    if (p.slot < 0) yield return p;
            foreach (var p in box) yield return p;
        }

        public Piece PocketAt(int cell)
        {
            if (cell<0) return null;
            foreach (var p in Backpack())
                if (p.pocket>=0 && cell>=p.pocket && cell<p.pocket+p.Card.Size) return p;
            return null;
        }

        public void Pack()
        {
            var used = new HashSet<int>();
            foreach (var p in Backpack())
            {
                int n=p.pocket;
                if (n<0 || n>65535 || p.Anchor(n)!=n || used.Contains(n) || used.Contains(n+p.Card.Size-1))
                {
                    p.pocket=-1;
                    continue;
                }
                used.Add(n);
                used.Add(n+p.Card.Size-1);
            }
            int small=0, large=0;
            foreach (var p in Backpack())
            {
                if (p.pocket>=0) continue;
                if (p.Card.Size==2)
                {
                    while(used.Contains(large) || used.Contains(large+1)) large+=2;
                    p.pocket=large;
                    used.Add(large+1);
                }
                else
                {
                    while(used.Contains(small)) small++;
                    p.pocket=small;
                }
                used.Add(p.pocket);
            }
        }

        public bool MoveGear(int hero,Piece item,int cell,bool toBag)
        {
            if (!Edit || item==null || hero<0 || hero>=party.Count || cell<0 || cell>=(toBag?65536:4))
                return false;
            var f=party[hero];
            bool stored=item.slot<0;
            if (stored ? PocketAt(item.pocket)!=item : !f.kit.Contains(item)) return false;
            int from=stored?item.pocket:item.slot;
            Piece At(int n) => toBag?PocketAt(n):f.At(n);
            var target=At(cell);
            if (target==item) return false;

            if (stored==toBag)
            {
                // Exchanging a tall card moves the opposite column as one unit.
                bool column=item.Card.Size==2 || target?.Card.Size==2;
                if (column) { from &= ~1; cell &= ~1; }
                var a=At(from);
                var b=At(cell);
                var c=column?At(from+1):null;
                var d=column?At(cell+1):null;
                void Set(Piece p,int n)
                {
                    if (p==null) return;
                    if (toBag) p.pocket=n;
                    else p.slot=n;
                }
                Set(a,cell); Set(b,from);
                if (a!=c) Set(c,cell+1);
                if (b!=d) Set(d,from+1);
                return true;
            }

            // Cross-grid moves keep the dragged footprint. A tall item on either
            // side of a drop into the bag exchanges both halves of the column.
            bool pair=item.Card.Size==2 || (toBag && target?.Card.Size==2);
            int slot=stored?cell:from;
            int pocket=stored?from:cell;
            if (pair) { slot &= ~1; pocket &= ~1; }
            var oldTop=f.At(slot);
            var oldBottom=pair?f.At(slot+1):null;
            var newTop=PocketAt(pocket);
            var newBottom=pair?PocketAt(pocket+1):null;
            if (oldTop==oldBottom) oldBottom=null;
            if (newTop==newBottom) newBottom=null;

            bool CanWear(Piece p)
            {
                if (p==null) return true;
                if (p.Card.Owner!=Kind.Any) return p.Card.Owner==f.kind && f.kit.Contains(p);
                return box.Contains(p) && !f.kit.Exists(x=>x.id==p.id && x!=oldTop && x!=oldBottom);
            }
            if (!CanWear(newTop) || !CanWear(newBottom) ||
                (newTop!=null && newBottom!=null && newTop.id==newBottom.id)) return false;

            // Complete validation before detaching anything, including the second half.
            if (oldTop!=null) Store(hero,oldTop);
            if (oldBottom!=null) Store(hero,oldBottom);
            if ((newTop!=null && !Place(hero,newTop,slot)) ||
                (newBottom!=null && !Place(hero,newBottom,slot+1)))
                throw new System.InvalidOperationException("Invalid equipment exchange");
            if (oldTop!=null && (pair || oldTop.Card.Size==1 || PocketAt(pocket^1)==null))
                oldTop.pocket=oldTop.Anchor(pocket);
            if (oldBottom!=null) oldBottom.pocket=pocket+1;
            Pack();
            return true;
        }
    }
}
