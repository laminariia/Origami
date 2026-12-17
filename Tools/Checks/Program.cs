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
