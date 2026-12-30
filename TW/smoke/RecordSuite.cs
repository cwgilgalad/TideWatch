using System.Text.Json;
using Tidewatch;

// ============================================================
// Record suite (since Windows v1.26.0 / HTML v1.30.0).
//
// The cards and the detail view say how each kind of pattern did in two tests, and where the price stands
// against its 200-day average. None of it feeds the count, so no engine fixture can see it.
//   1. Parity: record_fixtures.json was captured from the JavaScript, and every figure and every printed
//      word must match it.
//   2. Honesty: the 1990 to 2015 figures must be the ones in the test's own results file, and the words
//      must not claim more than the 95% range allows.
// ============================================================

static class RecordSuite
{
    static double? Num(JsonElement e) => e.ValueKind == JsonValueKind.Number ? e.GetDouble() : null;

    public static bool Run(string fixturePath, string resultsPath)
    {
        int checks = 0;
        var fails = new List<string>();
        void Check(bool ok, string what) { checks++; if (!ok) fails.Add("  " + what); }
        void Same<T>(T got, T want, string what) => Check(EqualityComparer<T>.Default.Equals(got, want), $"{what}: \"{got}\", want \"{want}\"");

        using var doc = JsonDocument.Parse(File.ReadAllText(fixturePath));
        var fx = doc.RootElement;

        foreach (var w in fx.GetProperty("words").EnumerateObject()) Same(PatternRecord.Word(w.Name), w.Value.GetString(), $"word for {w.Name}");
        Same(PatternRecord.Limits, fx.GetProperty("limits").GetString(), "the limits");

        int kinds = 0;
        foreach (var s in fx.GetProperty("setups").EnumerateArray())
        {
            kinds++;
            string k = s.GetProperty("setup").GetString()!;
            var r = PatternRecord.Long[k];
            var j = s.GetProperty("long").EnumerateArray().ToArray();
            Same(r, new LongRecord(j[0].GetInt32(), j[1].GetDouble(), j[2].GetDouble(), j[3].GetDouble(), j[4].GetDouble(), j[5].GetDouble(), j[6].GetString()!), $"{k}: figures");
            Same(PatternRecord.Found(k), s.GetProperty("found").GetString(), $"{k}: card words");
            Same(PatternRecord.Recent(Engine.EvidenceFor(k)!), s.GetProperty("recent").GetString(), $"{k}: 2021 to 2026");
            Same(PatternRecord.LongText(k), s.GetProperty("longText").GetString(), $"{k}: 1990 to 2015");
        }
        Check(kinds == Engine.Calibration.Setups.Count && kinds == PatternRecord.Long.Count, $"{kinds} kinds captured, {Engine.Calibration.Setups.Count} calibrated, {PatternRecord.Long.Count} in the longer record");
        Same(PatternRecord.Recent(new Evidence { Setup = "abc long" }), fx.GetProperty("none").GetString(), "a kind that never came up");
        Same(PatternRecord.Recent(new Evidence { Setup = "abc short", N = 12, Rate = 0.5, Base = 0.457, Lo = 0.25, Hi = 0.75 }), fx.GetProperty("few").GetString(), "a kind with few setups");

        int trends = 0;
        foreach (var t in fx.GetProperty("trends").EnumerateObject())
        {
            trends++;
            var got = PatternRecord.Trend(t.Value.GetProperty("closes").EnumerateArray().Select(x => x.GetDouble()).ToArray());
            var e = t.Value.GetProperty("read");
            Same(got.Have, e.GetProperty("have").GetInt32(), $"trend {t.Name}: closes");
            Same(got.Avg, Num(e.GetProperty("avg")), $"trend {t.Name}: average");
            Same(got.Gap, Num(e.GetProperty("gap")), $"trend {t.Name}: gap");
            Same(got.Up, e.GetProperty("up").ValueKind switch { JsonValueKind.True => true, JsonValueKind.False => false, _ => (bool?)null }, $"trend {t.Name}: up");
            Same(PatternRecord.TrendSentence(got, false), t.Value.GetProperty("text").GetString(), $"trend {t.Name}: words");
        }
        Same(PatternRecord.TrendSentence(PatternRecord.Trend(Array.Empty<double>()), true), fx.GetProperty("unadjusted").GetString(), "trend, prices not split-adjusted");

        // the longer record is the test's own, to the decimal it is printed at
        using var res = JsonDocument.Parse(File.ReadAllText(resultsPath));
        Same(res.RootElement.GetProperty("stocks").GetInt32(), 466, "stocks in the results file");
        foreach (var (k, r) in PatternRecord.Long)
        {
            var d = res.RootElement.GetProperty("setups").GetProperty(k).GetProperty("D1");
            double P(string name) => Math.Round(d.GetProperty(name).GetDouble() * 100, 1) + 0.0;   // + 0.0: no minus zero
            Same((r.N, r.Right, r.Market, r.Diff, r.Lo, r.Hi), (d.GetProperty("n").GetInt32(), P("rate"), P("base"), P("diff"), P("lo"), P("hi")), $"{k}: the app against panel-a.json");
            // "could be luck" only when the range includes zero, and "worse" only when all of it is below
            bool ok = r.Found switch { "none" or "repeat" => r.Lo <= 0 && r.Hi >= 0, "worse" or "below" => r.Hi < 0, "costs" => r.Lo > 0, _ => false };
            Check(ok, $"{k}: '{r.Found}' does not fit a range of {r.Lo} to {r.Hi}");
        }

        Console.WriteLine($"Record: {kinds} kinds of pattern + {trends} trends, {checks} checks, {fails.Count} failures");
        foreach (var l in fails.Take(40)) Console.WriteLine(l);
        if (fails.Count == 0) Console.WriteLine("PASS — both apps give the same two records in the same words, and the longer one is the test's own.");
        return fails.Count == 0;
    }
}
