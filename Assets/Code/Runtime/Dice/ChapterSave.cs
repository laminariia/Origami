using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed class ChapterSave
    {
        readonly string path;
        public string Notice { get; private set; }
        public ChapterSave(string path) { this.path = path; }

        static bool Valid(Figure f, bool legacy)
        {
            if (f == null || !Book.IsFighter(f.kind) || f.kit == null ||
                !Figure.ValidName(f.nickname) || (!f.CanName && !string.IsNullOrEmpty(f.nickname)) ||
                !PaperRules.Valid(f.paper,f.stickers) || f.work < 0 || f.creaseOwner < 0 ||
                (f.crease == 0 && f.creaseOwner != 0) ||
                f.pendingXp < 0 || f.pendingXp > 3 || f.max > 1000 ||
                f.max < 1 || f.hp < 0 || f.hp > f.max || f.level < 1 || f.level > Book.MaxLevel ||
                f.xp < 0 || f.xp >= Math.Max(1, f.Next) || f.shield < 0 || f.shield > 10 ||
                f.blot < 0 || f.blot > 4 || f.power < 0 || f.power > 4 ||
                f.crease < 0 || f.crease > 2 || f.weak < 0 || f.weak > 2) return false;
            int occupied = 0;
            foreach (var p in f.kit)
            {
                if (p == null || !Enum.IsDefined(typeof(Item), p.id) ||
                    (p.Card.Owner != Kind.Any && p.Card.Owner != f.kind) ||
                    p.slot < -1 || p.slot > 4 - p.Card.Size ||
                    (!legacy && p.slot >= 0 && p.slot != p.Anchor(p.slot)) ||
                    p.spent < 0 || p.spent > p.Card.Uses || p.charge < 0 ||
                    p.charge >= Math.Max(1,p.Card.Charge) || p.heals < 0 || p.heals > 2) return false;
                if (p.slot < 0) continue;
                int used = ((1 << p.Card.Size) - 1) << p.slot;
                if ((occupied & used) != 0) return false;
                occupied |= used;
            }
            return true;
        }

        public static Journey Decode(string text)
        {
            var r = JsonUtility.FromJson<Journey>(text);
            bool legacy = r != null && r.version == 1;
            if (legacy) r.version = Journey.Format;
            if (r != null && r.works == null) r.works = new System.Collections.Generic.List<Work>();
            Validate(r, legacy);
            r.OpenTurtleLetter();
            if (r.page == Page.Prize)
            {
                // Finish already paid coins and XP and added any new hero.
                if (r.stage == Journey.Last) throw new InvalidDataException("После замка нет развилки");
                r.stage++;
                r.page = Page.Fork;
            }
            if (r.page != Page.Battle && r.page != Page.Lost) r.battle = null;
            if (legacy)
            {
                foreach (var f in r.party) MigrateGrid(f);
                foreach (var p in r.box) p.pocket = -1;
                if (r.battle != null)
                {
                    foreach (var f in r.battle.heroes) MigrateGrid(f);
                    foreach (var f in r.battle.foes) MigrateGrid(f);
                }
                r.Pack();
                Validate(r);
            }
            return r;
        }

        static void MigrateGrid(Figure f)
        {
            foreach (var p in f.kit) p.pocket = -1;
            var middle = f.At(1);
            if (middle == null || middle.slot != 1 || middle.Card.Size != 2) return;
            // The old strip allowed 1–2. Swap its first cell with 0 and keep slot 3 intact.
            var first = f.At(0);
            if (first != null) first.slot = 2;
            middle.slot = 0;
        }

        static void Validate(Journey r, bool legacy = false)
        {
            if (r == null || r.version != Journey.Format || r.party == null || r.box == null ||
                r.stage < 0 || r.stage > Journey.Last || !Enum.IsDefined(typeof(Page),r.page) || !r.ValidTable() ||
                r.coins < 0 || r.crowns < 0 || r.folds < 0 || r.folds > 3 ||
                (r.page == Page.Crown && r.folds == 3) || r.report == null ||
                r.party.Count < 1 || r.party.Count > Book.HeroCount || r.party.Exists(f => !Valid(f,legacy) || !Figure.IsHero(f.kind)) ||
                r.Active < 1 || r.Active > 3 || !r.ValidWorks() ||
                r.box.Exists(p => p == null || !Enum.IsDefined(typeof(Item),p.id) || p.slot != -1 || p.Card.Owner != Kind.Any))
                throw new InvalidDataException("Некорректный лист пути");
            foreach (var f in r.party)
                if (r.party.FindAll(x => x.kind == f.kind).Count != 1) throw new InvalidDataException("Повтор героя");
            if (r.page == Page.Battle || r.page == Page.Lost)
            {
                var b = r.battle;
                if (b == null || b.dice == null || b.dice.Length != 6 ||
                    Array.Exists(b.dice, x => x < 0 || x > 6) || b.heroes == null || b.foes == null ||
                    b.heroes.Length != r.Active || b.foes.Length < 1 || b.foes.Length > 3 ||
                    b.priority < -1 || b.priority >= b.foes.Length || b.draws < 0 || b.revision < 1 ||
                    b.round < 1 || b.round > 100 || b.rerolls < 0 || b.rerolls > 1 ||
                    Array.Exists(b.heroes, f => !Valid(f,legacy) || f.creaseOwner!=0) ||
                    Array.Exists(b.foes, f => !Valid(f,legacy) || Figure.IsHero(f.kind) || f.work != 0 ||
                        f.stickers != Sticker.None || f.paper != PaperStock.Plain || f.creaseOwner > b.heroes.Length))
                    throw new InvalidDataException("Некорректное поле");
                // Mark owners are indices into the original lineup, including heroes downed during this fight.
                int index=0;
                foreach(var hero in r.party)
                {
                    if(!hero.active||!hero.Alive)continue;
                    var actor=b.heroes[index++];
                    if(actor.kind!=hero.kind||actor.Name!=hero.Name||actor.work!=hero.work||
                        actor.paper!=hero.paper||actor.stickers!=hero.stickers)
                        throw new InvalidDataException("Состав боя не совпадает с отрядом");
                }
            }

        }

        public Journey Load()
        {
            Flush();
            Notice = null;
            foreach (string name in new[] { path, path + ".bak" })
            {
                if (!File.Exists(name)) continue;
                try
                {
                    var run = Decode(File.ReadAllText(name));
                    if (name != path) Notice = "Открыта резервная копия";
                    return run;
                }
                catch (Exception ex) when (ex is IOException || ex is ArgumentException ||
                                           ex is InvalidDataException || ex is UnauthorizedAccessException)
                {
                    Notice = "Не удалось открыть сохранение. Файл оставлен на диске.";
                }
            }
            return null;
        }

        Task pending = Task.CompletedTask;
        string error;
        public string TakeError() => Interlocked.Exchange(ref error, null);
        public void Flush() => pending.GetAwaiter().GetResult();

        // Capture mutable game state on the main thread. Only immutable snapshots
        // reach the worker. A later checkpoint must never overtake an earlier one.
        public void Queue(Journey run)
        {
            try
            {
                Validate(run);
                string text = JsonUtility.ToJson(run);
                pending = pending.ContinueWith(_ => Commit(text), TaskScheduler.Default);
            }
            catch (Exception ex) when (ex is InvalidDataException || ex is ArgumentException)
            {
                Interlocked.Exchange(ref error, "Не удалось сохранить ход. Предыдущая запись осталась на диске.");
            }
        }

        void Commit(string text)
        {
            try
            {
                string temp = path + ".tmp";
                using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    var data = Encoding.UTF8.GetBytes(text);
                    stream.Write(data, 0, data.Length);
                    stream.Flush(true);
                }
                if (File.Exists(path))
                {
                    string backup = Notice != null ? path + "." + DateTime.UtcNow.Ticks + ".old" : path + ".bak";
                    File.Replace(temp, path, backup);
                }
                else File.Move(temp, path);
                Notice = null;
            }
            catch (Exception ex) when (ex is IOException || ex is ArgumentException ||
                                       ex is UnauthorizedAccessException || ex is NotSupportedException)
            {
                Notice = "Сохранить не удалось. Проверь свободное место и права на запись.";
                Interlocked.Exchange(ref error, Notice);
            }
        }
    }
}
