using System.Text.Json;
using Tidewatch;

// ============================================================
// Smoke suite: replay fixtures.json (ground truth captured from
// the original JavaScript engine via make_fixtures.py) against
// the C# port and require agreement on every field.
// ============================================================

int checks = 0, failures = 0;
var failLog = new List<string>();

void Check(string sym, string what, bool ok, string detail = "")
{
    checks++;
    if (!ok)
    {
        failures++;
        failLog.Add($"  {sym}: {what}" + (detail.Length > 0 ? $" — {detail}" : ""));
    }
}

bool Close(double a, double b)
{
    if (a == b) return true;
    double scale = Math.Max(Math.Abs(a), Math.Abs(b));
    return Math.Abs(a - b) <= scale * 1e-9;
}

string fixturesPath = args.Length > 0 ? args[0]
    : Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "fixtures.json");
if (!File.Exists(fixturesPath))
{
    Console.Error.WriteLine($"fixtures.json not found at {Path.GetFullPath(fixturesPath)}");
    Console.Error.WriteLine("Run make_fixtures.py first, or pass the path as the first argument.");
    return 2;
}

using var doc = JsonDocument.Parse(File.ReadAllText(fixturesPath));
var fixtures = doc.RootElement;
int n = 0;
var stageCounts = new Dictionary<string, int>();

foreach (var fx in fixtures.EnumerateArray())
{
    n++;
    string sym = fx.GetProperty("sym").GetString()!;
    var series = Engine.GenerateDemoSeries(sym);
    var a = Engine.Analyze(series, pct: 6, depth: 2);

    // --- demo series generation (PRNG + seed + leg expansion) ---
    Check(sym, "seriesLen", series.Count == fx.GetProperty("seriesLen").GetInt32(),
        $"got {series.Count}, want {fx.GetProperty("seriesLen").GetInt32()}");
    Check(sym, "priceFirst", Close(series[0].Price, fx.GetProperty("priceFirst").GetDouble()));
    Check(sym, "priceLast", Close(series[^1].Price, fx.GetProperty("priceLast").GetDouble()));
    Check(sym, "priceMid", Close(series[series.Count / 2].Price, fx.GetProperty("priceMid").GetDouble()));

    // --- zigzag pivots ---
    var fxPivots = fx.GetProperty("pivots");
    Check(sym, "pivot count", a.Pivots.Count == fxPivots.GetArrayLength(),
        $"got {a.Pivots.Count}, want {fxPivots.GetArrayLength()}");
    if (a.Pivots.Count == fxPivots.GetArrayLength())
    {
        int k = 0;
        foreach (var fp in fxPivots.EnumerateArray())
        {
            var cp = a.Pivots[k];
            Check(sym, $"pivot[{k}].i", cp.I == fp.GetProperty("i").GetInt32());
            Check(sym, $"pivot[{k}].price", Close(cp.Price, fp.GetProperty("price").GetDouble()));
            Check(sym, $"pivot[{k}].type", cp.Type.ToString() == fp.GetProperty("type").GetString());
            Check(sym, $"pivot[{k}].prov", cp.Provisional == fp.GetProperty("prov").GetBoolean());
            k++;
        }
    }

    // --- staging, signal, confidence ---
    string fxStage = fx.GetProperty("stage").GetString()!;
    stageCounts[fxStage] = stageCounts.GetValueOrDefault(fxStage) + 1;
    Check(sym, "stage", a.Stage == fxStage, $"got {a.Stage}, want {fxStage}");
    Check(sym, "signal", a.Signal == fx.GetProperty("signal").GetString(),
        $"got {a.Signal}, want {fx.GetProperty("signal").GetString()}");
    if (fx.TryGetProperty("evidenceSetup", out var evs))
        Check(sym, "evidence setup", a.Evidence?.Setup == (evs.ValueKind == JsonValueKind.String ? evs.GetString() : null),
            $"got {a.Evidence?.Setup}, want {evs}");
    Check(sym, "confidence", Close(a.Confidence, fx.GetProperty("confidence").GetDouble()),
        $"got {a.Confidence}, want {fx.GetProperty("confidence").GetDouble()}");
    Check(sym, "wavePosition", a.WavePosition == fx.GetProperty("wavePosition").GetString(),
        $"got '{a.WavePosition}', want '{fx.GetProperty("wavePosition").GetString()}'");
    Check(sym, "tentative", a.Tentative == fx.GetProperty("tentative").GetBoolean(),
        $"got {a.Tentative}, want {fx.GetProperty("tentative").GetBoolean()}");

    // --- subwaves (fractal recursion) ---
    Check(sym, "subwaveGroups", a.Subwaves.Count == fx.GetProperty("subwaveGroups").GetInt32(),
        $"got {a.Subwaves.Count}, want {fx.GetProperty("subwaveGroups").GetInt32()}");

    // --- wave-5 target ---
    var fxT = fx.GetProperty("w5target");
    if (fxT.ValueKind == JsonValueKind.Null)
        Check(sym, "w5target null", a.W5TargetOut == null, $"got {a.W5TargetOut}");
    else
        Check(sym, "w5target", a.W5TargetOut != null && Close(a.W5TargetOut.Value, fxT.GetDouble()),
            $"got {a.W5TargetOut}, want {fxT.GetDouble()}");

    // --- rule checks ---
    var fxRules = fx.GetProperty("rules");
    Check(sym, "rule count", a.Rules.Count == fxRules.GetArrayLength(),
        $"got {a.Rules.Count}, want {fxRules.GetArrayLength()}");
    if (a.Rules.Count == fxRules.GetArrayLength())
    {
        int k = 0;
        foreach (var fr in fxRules.EnumerateArray())
        {
            Check(sym, $"rule[{k}].name", a.Rules[k].Name == fr.GetProperty("name").GetString(),
                $"got '{a.Rules[k].Name}', want '{fr.GetProperty("name").GetString()}'");
            Check(sym, $"rule[{k}].pass", a.Rules[k].Pass == fr.GetProperty("pass").GetBoolean());
            k++;
        }
    }
}

Console.WriteLine($"Smoke: {n} symbols, {checks} checks, {failures} failures");
Console.WriteLine($"Stage coverage: {string.Join(", ", stageCounts.Select(kv => $"{kv.Key}={kv.Value}"))}");
if (failures > 0)
{
    Console.WriteLine("FAILURES:");
    foreach (var f in failLog.Take(60)) Console.WriteLine(f);
    if (failLog.Count > 60) Console.WriteLine($"  ... and {failLog.Count - 60} more");
    return 1;
}
Console.WriteLine("PASS — C# engine matches the JavaScript engine on all demo fixtures.");

// Fuzz / property suite: cross-engine parity on random inputs + oracle-free invariants.
string smokeDir = Path.GetDirectoryName(Path.GetFullPath(fixturesPath))!;
string fuzzPath = Path.Combine(smokeDir, "fuzz_fixtures.json");
bool fuzzOk = FuzzSuite.Run(fuzzPath);
if (!fuzzOk) return 1;
Console.WriteLine("PASS — parity holds on random inputs and all engine invariants hold.");

// Practitioner-layer parity: the traded numbers the two apps put in front of a person.
// The engine fixtures above predate the layer and are deliberately never re-captured, so
// this is the only thing comparing a stop, a target or a ratio across the two engines.
if (!PractitionerSuite.Run(Path.Combine(smokeDir, "practitioner_fixtures.json"))) return 1;
Console.WriteLine("PASS — the practitioner layer agrees with the JavaScript engine.");

// Planted structures: the one suite with a real oracle. A textbook impulse planted at known
// bars must be found at exactly those bars; a rule-breaking one must never pass; and the
// same chart at any price scale must analyze identically (the penny-stock property).
if (!PlantedSuite.Run()) return 1;
Console.WriteLine("PASS — planted impulses recovered exactly, rule-breakers rejected, scale-invariant.");

// The one price formatter (since v1.17.0 / v1.21.0). Every pair is what the JS fmtPrice printed for
// that double, so the two apps cannot drift into quoting the same level differently. Before it,
// any price under a cent printed "$0.00" in both apps.
var fmtCases = new (double V, string Js)[]
{
    (230.333, "$230.33"), (1, "$1.00"), (0.99996, "$1.0000"), (0.7312, "$0.7312"), (0.05, "$0.0500"),
    (0.01, "$0.0100"), (0.009999, "$0.009999"), (0.000731, "$0.0007310"), (0.0012, "$0.001200"),
    (0.00000123, "$0.000001230"), (0, "$0.00"), (-2.03, "-$2.03"), (-0.0451, "-$0.0451"),
    (1234567.891, "$1234567.89"), (9.995, "$9.99"),
    // exact binary ties, where .NET's "F" rounds to even and JS rounds up (found 2026-11-23)
    (11.125, "$11.13"), (1.125, "$1.13"), (0.03125, "$0.0313"), (-11.125, "-$11.13"), (2.375, "$2.38"),
};
int fmtFail = 0;
foreach (var (v, js) in fmtCases)
    if (Fmt.Price(v) != js) { fmtFail++; Console.WriteLine($"  Fmt.Price({v:R}) = {Fmt.Price(v)}, JS printed {js}"); }
Console.WriteLine($"Format: {fmtCases.Length} prices, {fmtFail} failures");
if (fmtFail > 0) return 1;
Console.WriteLine("PASS — both apps print every price the same way, sub-cent included.");

// The data checks (since v1.18.0 / v1.22.0): split-shaped jumps, liquidity, the penny line. Facts
// about the data that decide badges and filters, never the count. Parity against the JS capture,
// and an oracle: splits planted into the real tape must be flagged at the planted bar, nowhere new.
if (!TapeSuite.Run(Path.Combine(smokeDir, "tape_fixtures.json"), Path.Combine(smokeDir, ".yahoo_cache"))) return 1;
Console.WriteLine(TapeSuite.TapeSkipped
    ? "PASS — both apps flag the same data. (The planted-split oracle needs the pinned tape, which is absent here.)"
    : "PASS — both apps flag the same data, and every planted split is found where the rule says.");

// Momentum (since v1.25.0): beside the count, never in it; both apps must read it alike.
if (!MomentumSuite.Run(Path.Combine(smokeDir, "momentum_fixtures.json"))) return 1;

// What the app says about a kind of pattern (since v1.26.0): both test records and the 200-day trend, word
// for word, and the longer record against the test's own results file.
if (!RecordSuite.Run(Path.Combine(smokeDir, "record_fixtures.json"), Path.Combine(smokeDir, "..", "signal-test", "results", "panel-a.json"))) return 1;

// The in-app guide (since v1.23.0): well formed, the same chapters in both apps, and a worked example
// whose prices are the ones the engine and the formatter would print.
if (!GuideSuite.Run(smokeDir)) return 1;
Console.WriteLine("PASS — the guide is complete, matches the HTML app chapter for chapter, and its worked example adds up.");

// One author, everywhere (since v1.24.0): the name both apps print, the exe's Company and the licence.
string root = Path.GetFullPath(Path.Combine(smokeDir, "..", ".."));
var credits = new (string File, string Must)[]
{
    ("LICENSE", $"Copyright (c) 2026 {AppInfo.Author}"),
    ("README.md", $"By **{AppInfo.Author}**"),
    ("TW/source/Tidewatch.csproj", $"<Company>{AppInfo.Author}</Company>"),
    ("tidewatch-elliott-scanner.html", $"const APP_AUTHOR='{AppInfo.Author}';"),
    ("tidewatch-elliott-scanner.html", $"<meta name=\"author\" content=\"{AppInfo.Author}\">"),
};
var uncredited = credits.Where(c => !File.ReadAllText(Path.Combine(root, c.File)).Contains(c.Must)).ToArray();
foreach (var c in uncredited) Console.WriteLine($"  {c.File} does not say: {c.Must}");
if (uncredited.Length > 0) return 1;
Console.WriteLine($"PASS — both apps, the exe, the licence and the README name {AppInfo.Author}.");
return 0;
