// Dependency-free test runner: checks KPlate against the shared spec/vectors.json.
// Run with:  dotnet run --project dotnet/tests/KPlate.Tests
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using KPlate;

Console.OutputEncoding = Encoding.UTF8;

string FindVectors()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null)
    {
        var p = Path.Combine(dir.FullName, "spec", "vectors.json");
        if (File.Exists(p)) return p;
        dir = dir.Parent;
    }
    throw new FileNotFoundException("spec/vectors.json not found");
}

using var doc = JsonDocument.Parse(File.ReadAllText(FindVectors(), Encoding.UTF8));
var root = doc.RootElement;
int passed = 0, failed = 0;

void Check(bool cond, string name, string detail = "")
{
    if (cond) passed++;
    else { failed++; Console.WriteLine($"FAIL {name} {detail}"); }
}

string? Str(JsonElement e, string key) =>
    e.TryGetProperty(key, out var v) && v.ValueKind != JsonValueKind.Null ? v.GetString() : null;

foreach (var v in root.GetProperty("valid").EnumerateArray())
{
    var input = v.GetProperty("input").GetString()!;
    var r = KoreanPlate.Validate(input);
    if (r.Plate is not { } p) { Check(false, $"valid[{input}]", r.Reason ?? ""); continue; }
    Check(p.Text == Str(v, "text"), $"valid[{input}].text", p.Text);
    Check(p.Format == Str(v, "format"), $"valid[{input}].format", p.Format);
    Check(p.Region == Str(v, "region"), $"valid[{input}].region", p.Region ?? "null");
    Check(p.TypeCode == Str(v, "type_code"), $"valid[{input}].type_code", p.TypeCode);
    Check(p.UsageChar == Str(v, "usage_char"), $"valid[{input}].usage_char", p.UsageChar);
    Check(p.Serial == Str(v, "serial"), $"valid[{input}].serial", p.Serial);
    Check(p.VehicleClass == Str(v, "vehicle_class"), $"valid[{input}].vehicle_class", p.VehicleClass ?? "null");
    Check(p.Usage == Str(v, "usage"), $"valid[{input}].usage", p.Usage);
    var expected = v.TryGetProperty("warnings", out var w) ? w.EnumerateArray().Select(x => x.GetString()).ToArray() : Array.Empty<string>();
    Check(p.Warnings.SequenceEqual(expected), $"valid[{input}].warnings", string.Join(",", p.Warnings));
}

foreach (var v in root.GetProperty("invalid").EnumerateArray())
{
    var input = v.GetProperty("input").GetString()!;
    var r = KoreanPlate.Validate(input);
    Check(!r.IsValid && r.Reason == Str(v, "reason"), $"invalid[{input}]", r.Reason ?? "valid");
}

foreach (var v in root.GetProperty("ocr_fix").EnumerateArray())
{
    var input = v.GetProperty("input").GetString()!;
    Check(KoreanPlate.FixOcr(input) == Str(v, "fixed"), $"ocr_fix[{input}]", KoreanPlate.FixOcr(input));
    Check(KoreanPlate.IsValid(input, ocr: true), $"ocr_valid[{input}]");
}

foreach (var v in root.GetProperty("find_all").EnumerateArray())
{
    var input = v.GetProperty("input").GetString()!;
    var got = KoreanPlate.FindAll(input).Select(p => p.Text).ToArray();
    var exp = v.GetProperty("found").EnumerateArray().Select(x => x.GetString()).ToArray();
    Check(got.SequenceEqual(exp), $"find_all[{input}]", string.Join(",", got));
}

Check(KoreanPlate.TryParse("123가4567", out var tp) && tp!.VehicleClass == "passenger", "TryParse");

Console.WriteLine($"{passed} passed, {failed} failed");
return failed == 0 ? 0 : 1;
