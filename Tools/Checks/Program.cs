using System;
using Origami.Core;

var fold = new Fold();
foreach (var (input, shown, released) in new[] {
    (-1f, 0f, 0f), (0.49f, 0.49f, 0f), (0.5f, 0.5f, 1f),
    (2f, 1f, 1f), (0f, 0f, 0f)
})
{
    fold.Drag(input);
    if (fold.Progress != shown) throw new Exception($"Drag failed: {input}");
    fold.Release();
    if (fold.Progress != released) throw new Exception($"Release failed: {input}");
}
Console.WriteLine("Fold checks passed.");
if (args.Length == 4 && args[0] == "--balance")
    Sim.Run(args[1], int.Parse(args[2]), int.Parse(args[3]));
Rules.Run();
PaperTests.Check();
if (args.Length == 4 && args[0] == "--stickers")
    PaperTrials.Run(args[1], int.Parse(args[2]), int.Parse(args[3]));
if (args.Length == 4 && args[0] == "--kits")
    Experiments.Run(args[1], int.Parse(args[2]), int.Parse(args[3]));
if (args.Length == 4 && args[0] == "--routes")
    Routes.Run(args[1], int.Parse(args[2]), int.Parse(args[3]));
if (args.Length == 4 && args[0] == "--builds")
    Loadouts.Run(args[1], int.Parse(args[2]), int.Parse(args[3]));
if (args.Length == 2 && args[0] == "--catalog") Catalog.Write(args[1]);
