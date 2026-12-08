using System.Text.Json;
using Tidewatch;

// ============================================================
// Fuzz / property suite. Two independent guards on the engine:
//
//  1. Cross-engine parity on RANDOM inputs — replays fuzz_fixtures.json
//     (ground truth captured from the JS engine by make_fuzz_fixtures.py)
//     against the C# port. This is the real defense against a floating-point
//     divergence at a zigzag threshold boundary that the 40 demo symbols
//     never hit.
//
//  2. Invariants that must hold for EVERY analysis regardless of input, checked
//     both on the replayed cases and on a fresh seeded sweep of random +
//     adversarial series generated in C# (no oracle needed — this catches
//     crashes and contract violations).
// ============================================================

static class FuzzSuite
{
    static bool Close(double a, double b)
    {
        if (a == b) return true;
        double scale = Math.Max(Math.Abs(a), Math.Abs(b));
        return Math.Abs(a - b) <= scale * 1e-9;
    }

    // Since v1.16.0 the tier comes from the measured evidence for the call's setup type. The rule
    // is restated here rather than calling the engine's, so the check is not the code checking itself.
    static string ExpectedStrength(Evidence? ev) =>
        ev == null || ev.N < 100 ? "low"
        : ev.N >= 200 && ev.Lo!.Value > ev.Base!.Value && ev.Held ? "strong"
        : ev.Rate!.Value > ev.Base!.Value ? "moderate" : "low";

    // The setup type a call belongs to, re-derived from what the card says and the stage.
    static string? ExpectedSetup(Analysis a) =>
        a.Signal is not ("BUY" or "SELL") ? null
        : (a.Stage == "approaching" ? "approaching" : a.Stage == "complete" ? "complete"
           : a.WavePosition.StartsWith("Maturing A-B-C") ? "abc"
           : a.WavePosition.StartsWith("Completing wave 2") ? "wave2" : "impulse")
          + (a.Signal == "BUY" ? " long" : " short");

    // Properties that must hold for any Analysis on any series of >= 2 points.
    static void CheckInvariants(string id, IReadOnlyList<SeriesPoint> series, Analysis a,
                                Action<string, string, bool, string> check)
    {
        int nMax = series.Count - 1;

        check(id, "confidence in [0.1,0.95]", a.Confidence >= 0.1 - 1e-9 && a.Confidence <= 0.95 + 1e-9,
            $"got {a.Confidence}");
        check(id, "strength matches the measured evidence", a.Strength == ExpectedStrength(a.Evidence),
            $"strength {a.Strength}, evidence {a.Evidence?.Setup} n={a.Evidence?.N} rate={a.Evidence?.Rate} base={a.Evidence?.Base}");
        check(id, "evidence exactly when there is a call", (a.Evidence == null) == (a.Signal == "HOLD"),
            $"signal {a.Signal}, evidence {a.Evidence?.Setup}");
        check(id, "evidence is for the call's own setup type", a.Evidence?.Setup == ExpectedSetup(a),
            $"evidence {a.Evidence?.Setup}, expected {ExpectedSetup(a)} ('{a.WavePosition}', {a.Stage})");
        if (a.Evidence is { N: > 0 } ev)
            check(id, "evidence interval brackets its rate, inside [0,1]",
                ev.Lo >= 0 && ev.Lo <= ev.Rate && ev.Rate <= ev.Hi && ev.Hi <= 1, $"{ev.Lo} {ev.Rate} {ev.Hi}");
        check(id, "signal in {BUY,SELL,HOLD}", a.Signal is "BUY" or "SELL" or "HOLD", a.Signal);
        check(id, "tentative implies actionable", !a.Tentative || a.Signal != "HOLD", "");
        check(id, "w5target iff approaching",
            (a.W5TargetOut != null) == (a.Stage == "approaching"), $"stage {a.Stage}, target {a.W5TargetOut}");

        // --- the engine audit of 2026-11-20 -------------------------------------------
        // Five bug families, each found by measuring the engine on the pinned real tape and each
        // now a contract. Every one of these failed on the engine as it stood before the audit.
        var confirmed = a.Pivots.Where(p => !p.Provisional).ToList();
        if (a.Stage == "complete")
        {
            var ds = a.DisplayStruct;
            check(id, "complete: shows the structure that set the stage",
                ds != null && ds.Pivots.Count >= 6 && confirmed.Count > 0 && ds.Pivots[5].I == confirmed[^1].I,
                $"shown p5 {ds?.Pivots[^1].I}, last confirmed {(confirmed.Count > 0 ? confirmed[^1].I : -1)}");
            check(id, "complete: calls the reversal of its own impulse",
                ds != null && ((ds.Direction == "bullish" && a.Signal == "SELL") || (ds.Direction == "bearish" && a.Signal == "BUY")),
                $"{ds?.Direction} impulse, signal {a.Signal}");
            check(id, "complete: Impulse is the displayed structure", ReferenceEquals(a.Impulse, ds), "");
        }
        if (a.Stage == "approaching" && a.Approaching != null && a.W5TargetOut != null)
        {
            var ap = a.Approaching;
            bool up = ap.Direction == "bullish";
            double q4 = ap.Pivots[4].Price, tgt = a.W5TargetOut.Value;
            bool met = up ? a.CurrentPrice >= tgt : a.CurrentPrice <= tgt;
            check(id, "approaching: no live call once its own target is behind price", !met || a.Signal == "HOLD", $"signal {a.Signal}");
            check(id, "approaching: HOLD only once the target is behind price", met || a.Signal != "HOLD", $"price {a.CurrentPrice}, target {tgt}");
            if (ap.W3 < ap.W1)
            {
                check(id, "approaching: projected wave 5 never makes wave 3 the shortest",
                    Math.Abs(tgt - q4) <= ap.W3 * (1 + 1e-9), $"wave-5 leg {Math.Abs(tgt - q4)} vs wave 3 {ap.W3}");
                check(id, "approaching: no fifth-wave level makes wave 3 the shortest",
                    a.FibLevels.All(f => Math.Abs(f.Price - q4) <= ap.W3 * (1 + 1e-9)),
                    string.Join(", ", a.FibLevels.Where(f => Math.Abs(f.Price - q4) > ap.W3 * (1 + 1e-9)).Select(f => f.Name)));
            }
        }
        check(id, "a HOLD never carries more than 0.30 confidence",
            a.Signal != "HOLD" || a.Confidence <= 0.3 + 1e-12, $"confidence {a.Confidence}");
        // A call is scored by the structure that made it — re-derived here independently of the
        // engine's own bookkeeping: the A-B-C fit from the last four pivots, the wave-2 flat 0.45.
        if (a.WavePosition.StartsWith("Completing wave 2"))
            check(id, "a wave-2 call is scored as a wave-2 count", Math.Abs(a.Confidence - 0.45) < 1e-12, $"confidence {a.Confidence}");
        if (a.WavePosition.StartsWith("Maturing A-B-C") && a.Pivots.Count >= 4)
        {
            var t = a.Pivots.Skip(a.Pivots.Count - 4).ToList();
            double A = Math.Abs(t[1].Price - t[0].Price), B = Math.Abs(t[2].Price - t[1].Price), C = Math.Abs(t[3].Price - t[2].Price);
            double fit = (Engine.FibCloseness(A == 0 ? 0 : B / A, new[] { 0.5, 0.618, 0.786 })
                        + Engine.FibCloseness(A == 0 ? 0 : C / A, new[] { 1.0, 1.618, 0.618 })) / 2;
            double want = Math.Max(0.1, Math.Min(0.95, 0.3 + fit * 0.3));
            check(id, "an A-B-C call is scored by its own correction", Math.Abs(a.Confidence - want) < 1e-12,
                $"confidence {a.Confidence}, correction says {want}");
        }
        // The opening pivot is the extreme of the stretch before the next pivot — not bar 0 by default.
        if (a.Pivots.Count > 0)
        {
            int hi = a.Pivots.Count > 1 ? a.Pivots[1].I : series.Count - 1;
            double mx = double.NegativeInfinity, mn = double.PositiveInfinity;
            for (int j = 0; j <= hi && j < series.Count; j++) { mx = Math.Max(mx, series[j].Price); mn = Math.Min(mn, series[j].Price); }
            var p0 = a.Pivots[0];
            check(id, "the opening pivot is the extreme of its stretch",
                p0.Type == 'H' ? series[p0.I].Price >= mx : series[p0.I].Price <= mn,
                $"{p0.Type} at bar {p0.I} = {series[p0.I].Price}, stretch high {mx} low {mn}");
        }

        // --- practitioner layer -------------------------------------------------
        // Oracle-free, exactly like the rest of this file: there is no oracle for "the
        // right Elliott count", but a great deal must hold regardless of what the count
        // turns out to be. These encode the contract that the negative-target bug broke —
        // a layer whose promise is "something you can put an order at" must never quote
        // an impossible one.
        var risk = a.Risk;
        if (risk != null)
        {
            check(id, "risk target is null or strictly positive",
                risk.Target == null || risk.Target > 0, $"target {risk.Target}");
            check(id, "withheld target is flagged belowZero and never live",
                risk.Target != null || (risk.BelowZero && !risk.Live), $"belowZero {risk.BelowZero}, live {risk.Live}");
            // The whole point of keeping stop and invalidation separate: a withheld target
            // must not take the real, traded levels down with it.
            check(id, "stop survives a withheld target", double.IsFinite(risk.Stop), $"stop {risk.Stop}");
            check(id, "rr non-null only when live", risk.Rr == null || risk.Live, $"rr {risk.Rr}, live {risk.Live}");
            check(id, "rr is finite and non-negative when present",
                risk.Rr == null || (double.IsFinite(risk.Rr.Value) && risk.Rr.Value >= 0), $"rr {risk.Rr}");
            check(id, "a live setup has a target", !risk.Live || risk.Target != null, "");
            check(id, "risk/reward pct are finite and non-negative",
                double.IsFinite(risk.RiskPct) && risk.RiskPct >= 0 && double.IsFinite(risk.RewardPct) && risk.RewardPct >= 0,
                $"riskPct {risk.RiskPct}, rewardPct {risk.RewardPct}");
            check(id, "risk read only exists for a staged setup",
                a.Stage is "approaching" or "complete", $"stage {a.Stage}");
        }
        check(id, "every fib level is a positive finite price",
            a.FibLevels.All(f => double.IsFinite(f.Price) && f.Price > 0),
            string.Join(",", a.FibLevels.Where(f => !(f.Price > 0)).Select(f => f.Price)));
        check(id, "channel target is null or strictly positive",
            a.ChannelTarget == null || a.ChannelTarget > 0, $"{a.ChannelTarget}");
        check(id, "channel target only when approaching",
            a.ChannelTarget == null || a.Stage == "approaching", $"stage {a.Stage}");
        if (a.Alt != null)
        {
            // The runner-up scored no higher than the winner, by construction.
            check(id, "alt gap is non-negative", a.Alt.Gap == null || a.Alt.Gap >= 0, $"gap {a.Alt.Gap}");
            check(id, "alt only exists alongside an impulse", a.Impulse != null, "");
        }
        check(id, "guidelines carry a name", a.Guidelines.All(g => g.Name.Length > 0), "");
        if (a.Momentum != null)
            check(id, "rsi readings in [0,100]",
                a.Momentum.Rsi3 >= 0 && a.Momentum.Rsi3 <= 100 && a.Momentum.Rsi5 >= 0 && a.Momentum.Rsi5 <= 100,
                $"rsi3 {a.Momentum.Rsi3}, rsi5 {a.Momentum.Rsi5}");

        // pivots: strictly increasing index, in range, strictly alternating H/L,
        // and at most one provisional which must be the last.
        bool idxOk = true, altOk = true, provOk = true;
        for (int i = 0; i < a.Pivots.Count; i++)
        {
            var p = a.Pivots[i];
            if (p.I < 0 || p.I > nMax) idxOk = false;
            if (i > 0 && p.I <= a.Pivots[i - 1].I) idxOk = false;
            if (i > 0 && p.Type == a.Pivots[i - 1].Type) altOk = false;
            if (p.Provisional && i != a.Pivots.Count - 1) provOk = false;
        }
        check(id, "pivot indices ordered & in range", idxOk, "");
        check(id, "pivot types alternate H/L", altOk, "");
        check(id, "only last pivot provisional", provOk, "");

        // subwave pivots must also index into the series.
        bool subOk = true;
        foreach (var grp in a.Subwaves)
            foreach (var p in grp.Pivots)
                if (p.I < 0 || p.I > nMax) subOk = false;
        check(id, "subwave indices in range", subOk, "");
    }

    // Dated cases (since 2026-11-20) carry a parallel "dates" array; a null entry is a bar with
    // no date, which is how a provider's date-less point arrives.
    internal static List<SeriesPoint> ToSeries(JsonElement priceArray, JsonElement? dates = null)
    {
        var s = new List<SeriesPoint>(priceArray.GetArrayLength());
        var d = dates is { ValueKind: JsonValueKind.Array } da ? da.EnumerateArray().ToList() : null;
        int k = 0;
        foreach (var v in priceArray.EnumerateArray())
        {
            string? date = d != null && k < d.Count && d[k].ValueKind == JsonValueKind.String ? d[k].GetString() : null;
            s.Add(new SeriesPoint(v.GetDouble(), date));
            k++;
        }
        return s;
    }

    static JsonElement? DatesOf(JsonElement fx) => fx.TryGetProperty("dates", out var d) ? d : null;
    static string? StrOrNull(JsonElement e) => e.ValueKind == JsonValueKind.String ? e.GetString() : null;

    // --- 1 + 2 on the captured random cases ---
    static void ReplayParity(JsonElement fixtures, Action<string, string, bool, string> check, out int cases)
    {
        cases = 0;
        foreach (var fx in fixtures.EnumerateArray())
        {
            cases++;
            string id = fx.GetProperty("id").GetString()!;
            var series = ToSeries(fx.GetProperty("series"), DatesOf(fx));
            int pct = fx.GetProperty("pct").GetInt32(), depth = fx.GetProperty("depth").GetInt32();
            Analysis a;
            try { a = Engine.Analyze(series, pct, depth); }
            catch (Exception ex) { check(id, "analyze threw", false, ex.Message); continue; }

            // parity vs JS oracle
            var fxPivots = fx.GetProperty("pivots");
            check(id, "pivot count", a.Pivots.Count == fxPivots.GetArrayLength(),
                $"got {a.Pivots.Count}, want {fxPivots.GetArrayLength()}");
            if (a.Pivots.Count == fxPivots.GetArrayLength())
            {
                int k = 0;
                foreach (var fp in fxPivots.EnumerateArray())
                {
                    var cp = a.Pivots[k];
                    check(id, $"pivot[{k}].i", cp.I == fp.GetProperty("i").GetInt32(), "");
                    check(id, $"pivot[{k}].price", Close(cp.Price, fp.GetProperty("price").GetDouble()), "");
                    check(id, $"pivot[{k}].type", cp.Type.ToString() == fp.GetProperty("type").GetString(), "");
                    check(id, $"pivot[{k}].prov", cp.Provisional == fp.GetProperty("prov").GetBoolean(), "");
                    k++;
                }
            }
            check(id, "stage", a.Stage == fx.GetProperty("stage").GetString(),
                $"got {a.Stage}, want {fx.GetProperty("stage").GetString()}");
            check(id, "signal", a.Signal == fx.GetProperty("signal").GetString(),
                $"got {a.Signal}, want {fx.GetProperty("signal").GetString()}");
            check(id, "strength", a.Strength == fx.GetProperty("strength").GetString(), "");
            if (fx.TryGetProperty("evidenceSetup", out var evs))
                check(id, "evidence setup", a.Evidence?.Setup == StrOrNull(evs), $"got {a.Evidence?.Setup}, want {StrOrNull(evs)}");
            check(id, "confidence", Close(a.Confidence, fx.GetProperty("confidence").GetDouble()),
                $"got {a.Confidence}, want {fx.GetProperty("confidence").GetDouble()}");
            check(id, "wavePosition", a.WavePosition == fx.GetProperty("wavePosition").GetString(),
                $"got '{a.WavePosition}', want '{fx.GetProperty("wavePosition").GetString()}'");
            check(id, "tentative", a.Tentative == fx.GetProperty("tentative").GetBoolean(), "");
            check(id, "subwaveGroups", a.Subwaves.Count == fx.GetProperty("subwaveGroups").GetInt32(),
                $"got {a.Subwaves.Count}, want {fx.GetProperty("subwaveGroups").GetInt32()}");
            var fxT = fx.GetProperty("w5target");
            if (fxT.ValueKind == JsonValueKind.Null)
                check(id, "w5target null", a.W5TargetOut == null, $"got {a.W5TargetOut}");
            else
                check(id, "w5target", a.W5TargetOut != null && Close(a.W5TargetOut.Value, fxT.GetDouble()), "");
            var fxRules = fx.GetProperty("rules");
            check(id, "rule count", a.Rules.Count == fxRules.GetArrayLength(), "");
            // the stage-defining dates: the first cross-engine check any date has ever had
            if (fx.TryGetProperty("w5date", out var w5d))
                check(id, "w5date", a.W5Date == StrOrNull(w5d), $"got {a.W5Date}, want {StrOrNull(w5d)}");
            if (fx.TryGetProperty("w4date", out var w4d))
                check(id, "w4date", a.W4Date == StrOrNull(w4d), $"got {a.W4Date}, want {StrOrNull(w4d)}");

            // invariants (oracle-free)
            CheckInvariants(id, series, a, check);
        }
    }

    // --- 2 only: a fresh seeded sweep, no oracle — crash-resistance + invariants ---
    static void PropertySweep(Action<string, string, bool, string> check, out int cases)
    {
        var rng = new Random(20260714);
        int[] settings = { 6, 3, 10, 4 };
        int count = 0;
        for (int c = 0; c < 600; c++)
        {
            count++;
            int n = rng.Next(2, 401);
            double p = rng.NextDouble() * 600 + 3;
            double vol = rng.NextDouble() * 0.09 + 0.001, drift = (rng.NextDouble() - 0.5) * 0.02;
            var series = new List<SeriesPoint>(n);
            for (int i = 0; i < n; i++)
            {
                p *= 1 + drift + (rng.NextDouble() - 0.5) * 2 * vol;
                series.Add(new SeriesPoint(Math.Max(1.0, p), null));
            }
            int pct = settings[c % settings.Length], depth = 1 + (c % 3);
            string id = $"sweep{c:000}(n={n},pct={pct},d={depth})";
            try
            {
                var a = Engine.Analyze(series, pct, depth);
                CheckInvariants(id, series, a, check);
            }
            catch (Exception ex) { check(id, "analyze threw", false, ex.Message); }
        }

        // explicit degenerate shapes must not crash and must satisfy invariants
        void Degenerate(string id, double[] prices, int pct = 6, int depth = 2)
        {
            count++;
            var series = prices.Select(x => new SeriesPoint(x, null)).ToList();
            try { CheckInvariants(id, series, Engine.Analyze(series, pct, depth), check); }
            catch (Exception ex) { check(id, "analyze threw", false, ex.Message); }
        }
        Degenerate("const", Enumerable.Repeat(100.0, 50).ToArray());
        Degenerate("two_up", new[] { 100.0, 101.0 });
        Degenerate("two_down", new[] { 100.0, 99.0 });
        Degenerate("ramp", Enumerable.Range(0, 60).Select(k => 50.0 + k).ToArray());
        Degenerate("spike", Enumerable.Repeat(100.0, 20).Append(180.0).Concat(Enumerable.Repeat(100.0, 20)).ToArray());
        cases = count;
    }

    public static bool Run(string fuzzPath)
    {
        int checks = 0, failures = 0;
        var failLog = new List<string>();
        void Check(string id, string what, bool ok, string detail)
        {
            checks++;
            if (!ok) { failures++; failLog.Add($"  {id}: {what}" + (detail.Length > 0 ? $" — {detail}" : "")); }
        }

        int replayCases = 0;
        if (File.Exists(fuzzPath))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(fuzzPath));
            ReplayParity(doc.RootElement, Check, out replayCases);
        }
        else
        {
            Console.Error.WriteLine($"  (fuzz_fixtures.json not found at {Path.GetFullPath(fuzzPath)} — " +
                "run make_fuzz_fixtures.py; skipping cross-engine fuzz parity, running C# invariants only)");
        }

        PropertySweep(Check, out int sweepCases);

        Console.WriteLine($"Fuzz:  {replayCases} replayed + {sweepCases} swept cases, {checks} checks, {failures} failures");
        if (failures > 0)
        {
            Console.WriteLine("FUZZ FAILURES:");
            foreach (var f in failLog.Take(60)) Console.WriteLine(f);
            if (failLog.Count > 60) Console.WriteLine($"  ... and {failLog.Count - 60} more");
            return false;
        }
        return true;
    }
}
