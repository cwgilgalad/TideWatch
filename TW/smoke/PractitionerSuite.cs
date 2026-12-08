using System.Text.Json;
using Tidewatch;

// ============================================================
// Practitioner-layer parity suite.
//
// Smoke.cs and Fuzz.cs pin the ENGINE — pivots, stage, signal, confidence,
// w5target, rules — against fixtures captured before the practitioner layer
// existed. Those two files are deliberately never re-captured: their passing
// unchanged is the proof that adding the layer did not move the preferred count.
//
// This suite covers what that proof cannot. The layer emits numbers a person
// puts an order at — a stop, a rule invalidation, a target, a risk/reward ratio,
// Fibonacci prices, an RSI reading — and until now nothing compared a single one
// of them across the two engines. Fuzz.cs's invariants catch an IMPOSSIBLE value
// (a target below zero, an RSI of 140); only an oracle catches the two apps
// quietly disagreeing about which POSSIBLE value is right, which is the failure
// mode that matters for a scanner whose whole premise is that the phone and the
// desktop say the same thing.
//
// Ground truth: practitioner_fixtures.json, captured from the JS engine by
// make_practitioner_fixtures.py over three corpora — the 40 demo symbols, every
// series already pinned in fuzz_fixtures.json, and two hand-built counts that
// project through zero (the withheld-target branch, which neither of the other
// corpora reaches).
// ============================================================

static class PractitionerSuite
{
    static bool Close(double a, double b)
    {
        if (a == b) return true;
        double scale = Math.Max(Math.Abs(a), Math.Abs(b));
        return Math.Abs(a - b) <= scale * 1e-9;
    }

    static List<SeriesPoint> ToSeries(JsonElement arr)
    {
        var s = new List<SeriesPoint>(arr.GetArrayLength());
        foreach (var p in arr.EnumerateArray()) s.Add(new SeriesPoint(p.GetDouble(), null));
        return s;
    }

    // JSON null vs a value, for the many deliberately-nullable fields in this layer.
    static bool IsNull(JsonElement e) => e.ValueKind == JsonValueKind.Null;

    static void CompareRow(string id, JsonElement fx, Analysis a, Action<string, string, bool, string> check)
    {
        check(id, "stage", a.Stage == fx.GetProperty("stage").GetString(),
            $"got {a.Stage}, want {fx.GetProperty("stage").GetString()}");

        // --- the risk read: two stops, a target that may be withheld, and the ratio ---
        var fr = fx.GetProperty("risk");
        var r = a.Risk;
        if (IsNull(fr))
            check(id, "risk null", r == null, r == null ? "" : "C# produced a risk read where JS produced none");
        else if (r == null)
            check(id, "risk present", false, "JS produced a risk read, C# produced none");
        else
        {
            check(id, "risk.tradeUp", r.TradeUp == fr.GetProperty("tradeUp").GetBoolean(), $"got {r.TradeUp}");
            check(id, "risk.stop", Close(r.Stop, fr.GetProperty("stop").GetDouble()),
                $"got {r.Stop}, want {fr.GetProperty("stop").GetDouble()}");
            check(id, "risk.stopLabel", r.StopLabel == fr.GetProperty("stopLabel").GetString(), r.StopLabel);
            var fi = fr.GetProperty("invalid");
            if (IsNull(fi)) check(id, "risk.invalid null", r.Invalid == null, $"got {r.Invalid}");
            else check(id, "risk.invalid", r.Invalid != null && Close(r.Invalid.Value, fi.GetDouble()),
                $"got {r.Invalid}, want {fi.GetDouble()}");
            var fil = fr.GetProperty("invalidLabel");
            check(id, "risk.invalidLabel", r.InvalidLabel == (IsNull(fil) ? null : fil.GetString()),
                r.InvalidLabel ?? "(null)");
            // The withheld target is the branch this whole layer was revised for: null
            // target, belowZero set, and the projection it refused kept for the reason.
            var ft = fr.GetProperty("target");
            if (IsNull(ft)) check(id, "risk.target withheld", r.Target == null, $"got {r.Target}");
            else check(id, "risk.target", r.Target != null && Close(r.Target.Value, ft.GetDouble()),
                $"got {r.Target}, want {ft.GetDouble()}");
            check(id, "risk.targetLabel", r.TargetLabel == fr.GetProperty("targetLabel").GetString(), r.TargetLabel);
            check(id, "risk.belowZero", r.BelowZero == fr.GetProperty("belowZero").GetBoolean(), $"got {r.BelowZero}");
            var fp = fr.GetProperty("projected");
            if (IsNull(fp)) check(id, "risk.projected null", r.Projected == null, $"got {r.Projected}");
            else check(id, "risk.projected", r.Projected != null && Close(r.Projected.Value, fp.GetDouble()),
                $"got {r.Projected}, want {fp.GetDouble()}");
            check(id, "risk.live", r.Live == fr.GetProperty("live").GetBoolean(), $"got {r.Live}");
            check(id, "risk.riskPct", Close(r.RiskPct, fr.GetProperty("riskPct").GetDouble()),
                $"got {r.RiskPct}, want {fr.GetProperty("riskPct").GetDouble()}");
            check(id, "risk.rewardPct", Close(r.RewardPct, fr.GetProperty("rewardPct").GetDouble()),
                $"got {r.RewardPct}, want {fr.GetProperty("rewardPct").GetDouble()}");
            var frr = fr.GetProperty("rr");
            if (IsNull(frr)) check(id, "risk.rr null", r.Rr == null, $"got {r.Rr}");
            else check(id, "risk.rr", r.Rr != null && Close(r.Rr.Value, frr.GetDouble()),
                $"got {r.Rr}, want {frr.GetDouble()}");
        }

        // --- Fibonacci as prices: the list, in order, including which ones were dropped ---
        var ffl = fx.GetProperty("fibLevels");
        check(id, "fibLevels count", a.FibLevels.Count == ffl.GetArrayLength(),
            $"got {a.FibLevels.Count}, want {ffl.GetArrayLength()}");
        if (a.FibLevels.Count == ffl.GetArrayLength())
        {
            int k = 0;
            foreach (var f in ffl.EnumerateArray())
            {
                check(id, $"fib[{k}].name", a.FibLevels[k].Name == f.GetProperty("name").GetString(),
                    $"got '{a.FibLevels[k].Name}', want '{f.GetProperty("name").GetString()}'");
                check(id, $"fib[{k}].price", Close(a.FibLevels[k].Price, f.GetProperty("price").GetDouble()),
                    $"got {a.FibLevels[k].Price}, want {f.GetProperty("price").GetDouble()}");
                check(id, $"fib[{k}].note", a.FibLevels[k].Note == f.GetProperty("note").GetString(), "");
                k++;
            }
        }

        // --- guidelines: tendencies, kept strictly apart from the three hard rules ---
        var fg = fx.GetProperty("guidelines");
        check(id, "guideline count", a.Guidelines.Count == fg.GetArrayLength(),
            $"got {a.Guidelines.Count}, want {fg.GetArrayLength()}");
        if (a.Guidelines.Count == fg.GetArrayLength())
        {
            int k = 0;
            foreach (var g in fg.EnumerateArray())
            {
                check(id, $"guideline[{k}].name", a.Guidelines[k].Name == g.GetProperty("name").GetString(),
                    $"got '{a.Guidelines[k].Name}'");
                check(id, $"guideline[{k}].pass", a.Guidelines[k].Pass == g.GetProperty("pass").GetBoolean(),
                    $"got {a.Guidelines[k].Pass}");
                // The note carries the observed ratios, formatted — so it also pins the
                // number formatting, which is a real source of drift between the two apps.
                check(id, $"guideline[{k}].note", a.Guidelines[k].Note == g.GetProperty("note").GetString(),
                    $"got '{a.Guidelines[k].Note}', want '{g.GetProperty("note").GetString()}'");
                k++;
            }
        }

        // --- momentum: RSI at wave 3 against RSI at wave 5 ---
        var fm = fx.GetProperty("momentum");
        var m = a.Momentum;
        if (IsNull(fm)) check(id, "momentum null", m == null, m == null ? "" : "C# read momentum, JS did not");
        else if (m == null) check(id, "momentum present", false, "JS read momentum, C# did not");
        else
        {
            check(id, "momentum.rsi3", Close(m.Rsi3, fm.GetProperty("rsi3").GetDouble()),
                $"got {m.Rsi3}, want {fm.GetProperty("rsi3").GetDouble()}");
            check(id, "momentum.rsi5", Close(m.Rsi5, fm.GetProperty("rsi5").GetDouble()),
                $"got {m.Rsi5}, want {fm.GetProperty("rsi5").GetDouble()}");
            check(id, "momentum.at", m.At == fm.GetProperty("at").GetString(), m.At);
            check(id, "momentum.priceExtends", m.PriceExtends == fm.GetProperty("priceExtends").GetBoolean(), "");
            check(id, "momentum.diverging", m.Diverging == fm.GetProperty("diverging").GetBoolean(), "");
        }

        // --- structure: which leg extended, and whether the fifth truncated ---
        var fs = fx.GetProperty("structure");
        var st = a.Structure;
        if (IsNull(fs)) check(id, "structure null", st == null, st == null ? "" : "C# read structure, JS did not");
        else if (st == null) check(id, "structure present", false, "JS read structure, C# did not");
        else
        {
            var fe = fs.GetProperty("extended");
            check(id, "structure.extended", st.Extended == (IsNull(fe) ? null : fe.GetString()),
                $"got '{st.Extended ?? "(null)"}'");
            check(id, "structure.truncated", st.Truncated == fs.GetProperty("truncated").GetBoolean(), "");
        }

        // --- the 2-4 channel: anchors, and the upper rail as a wave-5 target ---
        var fc = fx.GetProperty("channel");
        var ch = a.Channel;
        if (IsNull(fc)) check(id, "channel null", ch == null, ch == null ? "" : "C# read a channel, JS did not");
        else if (ch == null) check(id, "channel present", false, "JS read a channel, C# did not");
        else
        {
            check(id, "channel.i2", ch.I2 == fc.GetProperty("i2").GetInt32(), $"got {ch.I2}");
            check(id, "channel.p2", Close(ch.P2, fc.GetProperty("p2").GetDouble()), $"got {ch.P2}");
            check(id, "channel.slope", Close(ch.Slope, fc.GetProperty("slope").GetDouble()), $"got {ch.Slope}");
            check(id, "channel.off", Close(ch.Off, fc.GetProperty("off").GetDouble()), $"got {ch.Off}");
        }
        var fct = fx.GetProperty("channelTarget");
        if (IsNull(fct)) check(id, "channelTarget null", a.ChannelTarget == null, $"got {a.ChannelTarget}");
        else check(id, "channelTarget", a.ChannelTarget != null && Close(a.ChannelTarget.Value, fct.GetDouble()),
            $"got {a.ChannelTarget}, want {fct.GetDouble()}");

        // --- the runner-up count, and how far behind it scored ---
        var fa = fx.GetProperty("alt");
        var alt = a.Alt;
        if (IsNull(fa)) check(id, "alt null", alt == null, alt == null ? "" : "C# carried an alt count, JS did not");
        else if (alt == null) check(id, "alt present", false, "JS carried an alt count, C# did not");
        else
        {
            check(id, "alt.direction", alt.Direction == fa.GetProperty("direction").GetString(), alt.Direction);
            check(id, "alt.hardValid", alt.HardValid == fa.GetProperty("hardValid").GetBoolean(), "");
            check(id, "alt.fibScore", Close(alt.FibScore, fa.GetProperty("fibScore").GetDouble()),
                $"got {alt.FibScore}, want {fa.GetProperty("fibScore").GetDouble()}");
            var fgp = fa.GetProperty("gap");
            if (IsNull(fgp)) check(id, "alt.gap null", alt.Gap == null, $"got {alt.Gap}");
            else check(id, "alt.gap", alt.Gap != null && Close(alt.Gap.Value, fgp.GetDouble()),
                $"got {alt.Gap}, want {fgp.GetDouble()}");
            var ffrom = fa.GetProperty("from");
            check(id, "alt.from", alt.From == (IsNull(ffrom) ? null : ffrom.GetString()), alt.From ?? "(null)");
            var fto = fa.GetProperty("to");
            check(id, "alt.to", alt.To == (IsNull(fto) ? null : fto.GetString()), alt.To ?? "(null)");
        }
    }

    public static bool Run(string path)
    {
        int checks = 0, failures = 0;
        var failLog = new List<string>();
        void Check(string id, string what, bool ok, string detail)
        {
            checks++;
            if (!ok) { failures++; failLog.Add($"  {id}: {what}" + (detail.Length > 0 ? $" — {detail}" : "")); }
        }

        if (!File.Exists(path))
        {
            Console.Error.WriteLine($"  (practitioner_fixtures.json not found at {Path.GetFullPath(path)} — " +
                "run make_practitioner_fixtures.py; skipping practitioner parity)");
            return true;
        }

        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var root = doc.RootElement;
        int nDemo = 0, nFuzz = 0, nExtra = 0, riskReads = 0, withheld = 0;

        // The demo corpus regenerates its series from the C# PRNG port, exactly as Smoke.cs
        // does — so a divergence in the generator shows up here as a practitioner diff too,
        // which is the honest reading: same symbol, same app, different numbers.
        foreach (var fx in root.GetProperty("demo").EnumerateArray())
        {
            nDemo++;
            string sym = fx.GetProperty("sym").GetString()!;
            var series = Engine.GenerateDemoSeries(sym);
            try
            {
                var a = Engine.Analyze(series, pct: 6, depth: 2);
                if (a.Risk != null) { riskReads++; if (a.Risk.BelowZero) withheld++; }
                CompareRow(sym, fx, a, Check);
            }
            catch (Exception ex) { Check(sym, "analyze threw", false, ex.Message); }
        }

        // The fuzz and extra corpora carry their inputs: fuzz reads its series back out of
        // fuzz_fixtures.json at capture time, extra carries its own.
        void ReplayStored(string corpus, JsonElement rows, ref int count)
        {
            int n = 0;
            JsonElement fuzzSeries = default;
            bool haveFuzzSeries = false;
            if (corpus == "fuzz")
            {
                // fuzz rows are keyed by id and their series live in the sibling fixture file
                string fuzzPath = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, "fuzz_fixtures.json");
                if (File.Exists(fuzzPath))
                {
                    fuzzSeries = JsonDocument.Parse(File.ReadAllText(fuzzPath)).RootElement;
                    haveFuzzSeries = true;
                }
                else
                {
                    Console.Error.WriteLine("  (fuzz_fixtures.json missing — skipping the fuzz half of practitioner parity)");
                    return;
                }
            }
            var byId = new Dictionary<string, JsonElement>();
            if (haveFuzzSeries)
                foreach (var f in fuzzSeries.EnumerateArray()) byId[f.GetProperty("id").GetString()!] = f;

            foreach (var fx in rows.EnumerateArray())
            {
                string id = fx.GetProperty("id").GetString()!;
                JsonElement seriesEl;
                JsonElement? datesEl = null;
                if (corpus == "fuzz")
                {
                    if (!byId.TryGetValue(id, out var src)) { Check(id, "series not found in fuzz_fixtures.json", false, ""); continue; }
                    seriesEl = src.GetProperty("series");
                    if (src.TryGetProperty("dates", out var dd)) datesEl = dd;
                }
                else seriesEl = fx.GetProperty("series");

                n++;
                var series = FuzzSuite.ToSeries(seriesEl, datesEl);
                int pct = fx.GetProperty("pct").GetInt32(), depth = fx.GetProperty("depth").GetInt32();
                try
                {
                    var a = Engine.Analyze(series, pct, depth);
                    if (a.Risk != null) { riskReads++; if (a.Risk.BelowZero) withheld++; }
                    CompareRow(id, fx, a, Check);
                }
                catch (Exception ex) { Check(id, "analyze threw", false, ex.Message); }
            }
            count = n;
        }

        ReplayStored("fuzz", root.GetProperty("fuzz"), ref nFuzz);
        ReplayStored("extra", root.GetProperty("extra"), ref nExtra);

        Console.WriteLine($"Pract: {nDemo} demo + {nFuzz} fuzz + {nExtra} extra cases, {checks} checks, {failures} failures");
        Console.WriteLine($"Layer coverage: {riskReads} risk reads, {withheld} with the target withheld");
        if (failures > 0)
        {
            Console.WriteLine("PRACTITIONER FAILURES:");
            foreach (var f in failLog.Take(60)) Console.WriteLine(f);
            if (failLog.Count > 60) Console.WriteLine($"  ... and {failLog.Count - 60} more");
            return false;
        }
        return true;
    }
}
