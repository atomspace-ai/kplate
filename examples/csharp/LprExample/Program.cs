// Example: validating OCR output in a C# LPR / parking pipeline with KPlate.
// Run:  dotnet run --project examples/csharp/LprExample
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using KPlate;

Console.OutputEncoding = Encoding.UTF8;

// Candidates as an OCR engine might return them for one vehicle crop (text, confidence).
var frames = new Dictionary<string, (string Text, double Conf)[]>
{
    ["entry-1"] = new[] { ("I23가4S67", 0.93), ("123가4567", 0.90) },
    ["entry-2"] = new[] { ("12카3456", 0.88), ("12가3456", 0.81) },
    ["exit-1"]  = new[] { ("32바1234", 0.95) },
    ["exit-2"]  = new[] { ("1234가5678", 0.97) },
};

foreach (var (camera, candidates) in frames)
{
    Plate? best = null;
    double conf = 0;
    foreach (var c in candidates.OrderByDescending(c => c.Conf))
    {
        var r = KoreanPlate.Validate(c.Text, ocr: true);
        if (r.IsValid) { best = r.Plate; conf = c.Conf; break; }
        Console.WriteLine($"  [{camera}] rejected '{c.Text}': {r.Reason}");
    }

    if (best == null)
    {
        Console.WriteLine($"[{camera}] no valid plate -> send to manual review");
        continue;
    }

    // Emergency vehicles (998/999) can be let through barriers automatically.
    var openGate = best.VehicleClass == "emergency" ? " (emergency: open gate)" : "";
    var review = best.Warnings.Count > 0 ? $" review: {string.Join(",", best.Warnings)}" : "";
    Console.WriteLine($"[{camera}] {best.Text} {best.VehicleClass}/{best.Usage} conf={conf:0.00}{openGate}{review}");
}
