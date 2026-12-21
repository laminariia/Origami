using System;
using System.IO;
using System.Linq;
using Origami.Runtime;
using static Origami.Runtime.PaperFoley;
using static Origami.Runtime.Cue;

const int ms = Rate / 1000;
var cues = Enum.GetValues<Cue>();
foreach (var cue in cues)
{
    float[] last = null;
    for (int v = 0; v < Variants; v++)
    {
        var pcm = Render(cue, v);
        if (pcm[0] != 0 || pcm[^1] != 0 || pcm.Any(x => !float.IsFinite(x) || Math.Abs(x) > .341)
            || pcm.Max(Math.Abs) < .02 || (last != null && last.SequenceEqual(pcm)))
            throw new Exception($"Invalid {cue} take {v}");
        if (cue == Cut)
            foreach (int t in new[] { 31, 135, 195 })
                if (pcm.Skip(ms * t).Take(ms * 12).Max(Math.Abs) < .065)
                    throw new Exception($"Missing scissors transient at {t} ms");
        last = pcm;
        if (args.Length != 0) Write($"{cue}-{v}", pcm);
    }
}
Console.WriteLine($"{cues.Length} cues x {Variants} takes");
Mix("Battle", (0, Roll), (550, Select), (910, Inspect), (1280, Clear), (1600, Pick),
    (1850, Cut), (2140, Pick), (2410, Card), (2650, Partial), (2670, Status));
Mix("Rapid", (0, Pick), (90, Cut), (310, Pick), (384, Card), (475, Block),
    (580, Select), (714, Socket), (812, Card), (945, Hit), (947, Spend), (1140, Select),
    (1280, Socket), (1377, Card), (1510, Partial), (1530, Fall));
Mix("Stack", (0, Roll), (0, Guard), (0, Heal), (0, Spend), (0, Hit), (0, Status), (0, Fall));
Mix("Outcomes", (0, Hit), (560, Partial), (1120, Block), (1680, Guard), (2240, Heal));
Mix("Shop", (0, Page), (460, Inspect), (1000, Buy), (1750, Drop));
Mix("Desk", (0, Fold), (350, Unfold), (700, Page), (1020, Sticker), (1300, Pencil),
    (1412, Pencil), (1524, Pencil), (1880, Marker), (2220, Erase), (2500, Jump), (2905, Land));

void Mix(string name, params (int time, Cue cue)[] events)
{
    var pcm = new float[(events[^1].time + 760) * ms];
    var take = new int[cues.Length];
    foreach (var (time, cue) in events)
    {
        var clip = Render(cue, take[(int)cue]++ % Variants);
        for (int i = 0; i < clip.Length; i++) pcm[time * ms + i] += clip[i];
    }
    double peak = pcm.Max(Math.Abs);
    Console.WriteLine($"{name}: {20 * Math.Log10(peak):F1} dBFS");
    if (peak > .89) throw new Exception($"Insufficient headroom: {name}");
    if (args.Length != 0) Write(name, pcm);
}

void Write(string name, float[] pcm)
{
    Directory.CreateDirectory(args[0]);
    using var file = new BinaryWriter(File.Create(Path.Combine(args[0], name + ".wav")));
    file.Write("RIFF"u8); file.Write(36 + pcm.Length * 2); file.Write("WAVEfmt "u8);
    file.Write(16); file.Write((short)1); file.Write((short)1);
    file.Write(Rate); file.Write(Rate * 2); file.Write((short)2); file.Write((short)16);
    file.Write("data"u8); file.Write(pcm.Length * 2);
    foreach (var sample in pcm) file.Write((short)Math.Round(sample * 32767));
}
