using System.Globalization;
using System.Text.Json;
using Tidewatch;

// ============================================================
// Data-check suite (since Windows v1.18.0 / HTML v1.22.0).
//
// The tape checks are facts about the DATA, never inputs to the count, so the engine fixtures cannot
// see them. They still decide what a person is shown and what a filter hides, so this suite holds
// them to two standards:
//
//  1. Parity. tape_fixtures.json was captured from the JS `tapeCheck`. Every jump (bar, date, ratio,
//     split hint), the median dollar volume, the zero-volume count, the thin and penny flags, and
//     the UI's words for them must match the JavaScript exactly. Exactly, not within a tolerance:
//     each number is one IEEE division, product or mean, the same in both languages.
//  2. An oracle. Splits planted into the pinned REAL tape (.yahoo_cache), at every standard ratio,
//     must be flagged at exactly the planted bar whenever the rule says so, must not raise a flag
//     anywhere the clean tape had none, and must be named by the right ratio whenever the split
//     day's own move is small (under 9%, half the gap between 25:1 and 30:1).
//  3. The measurement the rule was chosen on: the clean tape flags exactly 16 days. If the rule or
//     the tape changes this fails, and the number quoted in both engines' comments changes with it.
// ============================================================

static class TapeSuite
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    static string? Str(JsonElement e) => e.ValueKind == JsonValueKind.String ? e.GetString() : null;
    static double? Num(JsonElement e) => e.ValueKind == JsonValueKind.Number ? e.GetDouble() : null;

    /// <summary>True when the last Run found no pinned tape and skipped the real-tape oracle.</summary>
    public static bool TapeSkipped { get; private set; }

    public static bool Run(string fixturePath, string tapeDir)
    {
        int checks = 0, fails = 0;
        var log = new List<string>();
        void Check(bool ok, string what)
        {
            checks++;
            if (ok) return;
            fails++;
            if (log.Count < 60) log.Add("  " + what);
        }

        // ---- 1. parity with the JavaScript
        using var doc = JsonDocument.Parse(File.ReadAllText(fixturePath));
        int cases = 0;
        foreach (var c in doc.RootElement.GetProperty("cases").EnumerateArray())
        {
            cases++;
            string id = c.GetProperty("id").GetString()!;
            var prices = c.GetProperty("prices");
            var vols = c.GetProperty("vols");
            var dates = c.GetProperty("dates");
            var s = new List<SeriesPoint>();
            for (int i = 0; i < prices.GetArrayLength(); i++)
            {
                string? d = dates.ValueKind == JsonValueKind.Array ? dates[i].GetString() : null;
                double v = vols.ValueKind == JsonValueKind.Array && vols[i].ValueKind == JsonValueKind.Number
                    ? vols[i].GetDouble() : double.NaN;
                s.Add(new SeriesPoint(prices[i].GetDouble(), d, v));
            }
            var t = Tape.Check(s);
            var e = c.GetProperty("expect");
            var ej = e.GetProperty("jumps");
            Check(ej.GetArrayLength() == t.Jumps.Count, $"{id}: {t.Jumps.Count} jumps, JS found {ej.GetArrayLength()}");
            for (int k = 0; k < Math.Min(ej.GetArrayLength(), t.Jumps.Count); k++)
            {
                var x = ej[k];
                var y = t.Jumps[k];
                Check(x.GetProperty("i").GetInt32() == y.I, $"{id} jump {k}: bar {y.I}, JS {x.GetProperty("i").GetInt32()}");
                Check(Str(x.GetProperty("date")) == y.Date, $"{id} jump {k}: date {y.Date ?? "null"}, JS {Str(x.GetProperty("date")) ?? "null"}");
                Check(x.GetProperty("ratio").GetDouble() == y.Ratio, $"{id} jump {k}: ratio {y.Ratio:R}, JS {x.GetProperty("ratio").GetDouble():R}");
                Check(Str(x.GetProperty("split")) == y.Split, $"{id} jump {k}: split {y.Split ?? "null"}, JS {Str(x.GetProperty("split")) ?? "null"}");
            }
            Check(Num(e.GetProperty("dollarVol")) == t.DollarVol, $"{id}: dollar volume {t.DollarVol:R}, JS {Num(e.GetProperty("dollarVol")):R}");
            Check(e.GetProperty("zeroVol").GetInt32() == t.ZeroVol, $"{id}: {t.ZeroVol} zero-volume days, JS {e.GetProperty("zeroVol").GetInt32()}");
            Check(e.GetProperty("volDays").GetInt32() == t.VolDays, $"{id}: {t.VolDays} sessions with volume, JS {e.GetProperty("volDays").GetInt32()}");
            Check(Str(e.GetProperty("lastDate")) == t.LastDate, $"{id}: last date {t.LastDate ?? "null"}, JS {Str(e.GetProperty("lastDate")) ?? "null"}");
            Check(Num(e.GetProperty("lastPrice")) == t.LastPrice, $"{id}: last price {t.LastPrice:R}, JS {Num(e.GetProperty("lastPrice")):R}");
            Check(e.GetProperty("thin").GetBoolean() == t.Thin, $"{id}: thin {t.Thin}, JS {e.GetProperty("thin").GetBoolean()}");
            Check(e.GetProperty("penny").GetBoolean() == t.Penny, $"{id}: penny {t.Penny}, JS {e.GetProperty("penny").GetBoolean()}");
        }

        // the words both apps put on a jump, a dollar volume and a split
        var w = doc.RootElement.GetProperty("words");
        int words = 0;
        foreach (var p in w.GetProperty("pct").EnumerateArray())
        {
            words++;
            string got = TapeWords.PctMove(p[0].GetDouble());
            Check(got == p[1].GetString(), $"PctMove({p[0].GetDouble():R}) = {got}, JS printed {p[1].GetString()}");
        }
        foreach (var p in w.GetProperty("dollars").EnumerateArray())
        {
            words++;
            string got = TapeWords.Dollars(p[0].GetDouble());
            Check(got == p[1].GetString(), $"Dollars({p[0].GetDouble():R}) = {got}, JS printed {p[1].GetString()}");
        }
        foreach (var p in w.GetProperty("split").EnumerateArray())
        {
            words++;
            string got = TapeWords.SplitName(p[0].GetString()!);
            Check(got == p[1].GetString(), $"SplitName({p[0].GetString()}) = {got}, JS printed {p[1].GetString()}");
        }

        // the scan memory (since v1.20.0 / v1.24.0): records from real analyses, deltas on every branch
        int scanChecks = 0;
        var scan = doc.RootElement.GetProperty("scan");
        var sdates = scan.GetProperty("dates").EnumerateArray().Select(d => d.GetString()!).ToList();
        foreach (var rr in scan.GetProperty("records").EnumerateArray())
        {
            scanChecks++;
            string sym = rr.GetProperty("sym").GetString()!;
            bool dated = rr.GetProperty("dated").GetBoolean();
            var raw = Engine.GenerateDemoSeries(sym);
            var series = raw.Select((p, i) => new SeriesPoint(p.Price, dated && i < sdates.Count ? sdates[i] : null)).ToList();
            var rec = ScanMemory.Record(Engine.Analyze(series, 6, 2), series);
            var e = rr.GetProperty("record");
            Check(Str(e.GetProperty("d")) == rec.D, $"scanRecord {sym}: d {rec.D ?? "null"}, JS {Str(e.GetProperty("d")) ?? "null"}");
            Check(e.GetProperty("stage").GetString() == rec.Stage, $"scanRecord {sym}: stage {rec.Stage}, JS {e.GetProperty("stage").GetString()}");
            Check(e.GetProperty("signal").GetString() == rec.Signal, $"scanRecord {sym}: signal {rec.Signal}, JS {e.GetProperty("signal").GetString()}");
            Check(e.GetProperty("pos").GetString() == rec.Pos, $"scanRecord {sym}: pos \"{rec.Pos}\", JS \"{e.GetProperty("pos").GetString()}\"");
            string jp = string.Join(",", e.GetProperty("piv").EnumerateArray().Select(x => x.GetString())), cp = string.Join(",", rec.Piv);
            Check(jp == cp, $"scanRecord {sym}: pivots {cp}, JS {jp}");
        }
        static ScanRecord? Rec(JsonElement e) => e.ValueKind != JsonValueKind.Object ? null : new ScanRecord
        {
            D = e.GetProperty("d").GetString(), Stage = e.GetProperty("stage").GetString()!, Signal = e.GetProperty("signal").GetString()!,
            Pos = e.GetProperty("pos").GetString()!, Piv = e.GetProperty("piv").EnumerateArray().Select(x => x.GetString()!).ToList(),
        };
        foreach (var dd in scan.GetProperty("deltas").EnumerateArray())
        {
            scanChecks++;
            string id = dd.GetProperty("id").GetString()!;
            var got = ScanMemory.Delta(Rec(dd.GetProperty("prev")), Rec(dd.GetProperty("cur")));
            var e = dd.GetProperty("expect");
            if (e.ValueKind != JsonValueKind.Object) { Check(got == null, $"scanDelta {id}: {got?.Kind ?? "null"}, JS null"); continue; }
            Check(got != null && got.Kind == e.GetProperty("kind").GetString(), $"scanDelta {id}: kind {got?.Kind ?? "null"}, JS {e.GetProperty("kind").GetString()}");
            Check(got != null && got.Text == e.GetProperty("text").GetString(), $"scanDelta {id}: \"{got?.Text}\", JS \"{e.GetProperty("text").GetString()}\"");
        }

        // the provider parsers (since v1.22.0 / v1.26.0): every reply read as the JS read it, and
        // every failure failing with the same words
        int provChecks = 0;
        if (doc.RootElement.TryGetProperty("providers", out var prov))
        {
            static double? D(JsonElement e) => e.ValueKind == JsonValueKind.Number ? e.GetDouble() : null;
            static bool Ok(JsonElement e) => e.GetProperty("ok").GetBoolean();
            static string Err(JsonElement e) => e.TryGetProperty("error", out var er) ? er.GetString() ?? "" : "";
            void Fails(Exception ex, JsonElement e, string label)
            {
                Check(!Ok(e), $"{label}: C# threw \"{ex.Message}\", the JS parsed it");
                if (!Ok(e)) Check(ex.Message == Err(e), $"{label}: C# said \"{ex.Message}\", the JS \"{Err(e)}\"");
            }
            int qi = 0;
            foreach (var q in prov.GetProperty("quotes").EnumerateArray())
            {
                provChecks++;
                string src = q.GetProperty("src").GetString()!, label = $"quote {src} #{++qi}";
                var e = q.GetProperty("expect");
                Providers.Quote got;
                try { got = Providers.ParseQuote(src, q.GetProperty("reply")); }
                catch (Exception ex) { Fails(ex, e, label); continue; }
                Check(Ok(e), $"{label}: C# parsed it, the JS threw \"{Err(e)}\"");
                if (!Ok(e)) continue;
                Check(D(e.GetProperty("price")) == got.Price, $"{label}: price {got.Price:R}, JS {D(e.GetProperty("price")):R}");
                Check(D(e.GetProperty("prev")) == got.Prev, $"{label}: prev {got.Prev:R}, JS {D(e.GetProperty("prev")):R}");
                Check(D(e.GetProperty("at")) == (double?)got.AtMs, $"{label}: at {got.AtMs}, JS {D(e.GetProperty("at"))}");
            }
            int bi = 0;
            foreach (var bc in prov.GetProperty("bars").EnumerateArray())
            {
                provChecks++;
                string label = $"Massive bars #{++bi}";
                var e = bc.GetProperty("expect");
                List<OhlcBar> got;
                try { got = Providers.ParseMassiveBars(bc.GetProperty("reply")); }
                catch (Exception ex) { Fails(ex, e, label); continue; }
                Check(Ok(e), $"{label}: C# parsed it, the JS threw \"{Err(e)}\"");
                if (!Ok(e)) continue;
                var arr = e.GetProperty("value");
                Check(arr.GetArrayLength() == got.Count, $"{label}: {got.Count} bars, JS {arr.GetArrayLength()}");
                for (int k = 0; k < Math.Min(arr.GetArrayLength(), got.Count); k++)
                {
                    var x = arr[k]; var y = got[k];
                    Check(x.GetProperty("date").GetString() == y.Date, $"{label} bar {k}: date {y.Date}, JS {x.GetProperty("date").GetString()}");
                    Check(D(x.GetProperty("o")) == y.O && D(x.GetProperty("h")) == y.H && D(x.GetProperty("l")) == y.L && D(x.GetProperty("c")) == y.C,
                          $"{label} bar {k}: OHLC differ");
                    var jv = D(x.GetProperty("v"));
                    Check(jv == null ? double.IsNaN(y.V) : jv == y.V, $"{label} bar {k}: volume {y.V:R}, JS {jv:R}");
                }
            }
            int gi = 0;
            foreach (var gc in prov.GetProperty("grouped").EnumerateArray())
            {
                provChecks++;
                string label = $"penny universe #{++gi}";
                var e = gc.GetProperty("expect");
                List<string> got;
                try { got = Providers.PennyFromGrouped(gc.GetProperty("reply")); }
                catch (Exception ex) { Fails(ex, e, label); continue; }
                Check(Ok(e), $"{label}: C# built it, the JS threw \"{Err(e)}\"");
                if (!Ok(e)) continue;
                string jt = string.Join(",", e.GetProperty("value").EnumerateArray().Select(t => t.GetString())), ct2 = string.Join(",", got);
                Check(jt == ct2, $"{label}: [{ct2}], JS [{jt}]");
            }
            foreach (var uc in prov.GetProperty("urls").EnumerateArray())
            {
                provChecks++;
                string? from = uc.GetProperty("from").GetString(), to = uc.GetProperty("to").GetString();
                var now = DateTimeOffset.FromUnixTimeMilliseconds(uc.GetProperty("now").GetInt64()).UtcDateTime;
                string got = Providers.MassiveRangeUrl(uc.GetProperty("sym").GetString()!, "KEY", from, to, now);
                Check(got == uc.GetProperty("expect").GetString(), $"Massive URL: {got}, JS {uc.GetProperty("expect").GetString()}");
            }
            foreach (var dc in prov.GetProperty("demo").EnumerateArray())
            {
                provChecks++;
                var got = Providers.DemoQuote(dc.GetProperty("sym").GetString()!, dc.GetProperty("last").GetDouble(), dc.GetProperty("day").GetString()!);
                var e = dc.GetProperty("expect");
                Check(D(e.GetProperty("price")) == got.Price && D(e.GetProperty("prev")) == got.Prev,
                      $"demo quote {dc.GetProperty("sym").GetString()}: {got.Price:R}, JS {D(e.GetProperty("price")):R}");
            }
            foreach (var rc in prov.GetProperty("reads").EnumerateArray())
            {
                provChecks++;
                var k = rc.GetProperty("risk");
                var risk = new RiskRead
                {
                    TradeUp = k.GetProperty("tradeUp").GetBoolean(), Stop = k.GetProperty("stop").GetDouble(),
                    Invalid = D(k.GetProperty("invalid")), Target = D(k.GetProperty("target")),
                };
                double price = rc.GetProperty("price").GetDouble();
                var got = LiveQuote.Read(risk, price);
                var e = rc.GetProperty("expect");
                string js = e.ValueKind == JsonValueKind.Object ? $"{e.GetProperty("state").GetString()}|{e.GetProperty("text").GetString()}" : "null";
                string cs = got == null ? "null" : $"{got.State}|{got.Text}";
                Check(js == cs, $"quoteRead at {price:R} (up={risk.TradeUp}): C# {cs}, JS {js}");
            }
        }

        // ---- 2 + 3. splits planted into the real tape
        double[] fwd = { 1.5, 2, 3, 4, 5, 10, 20 };                          // N-for-1: the price falls
        double[] rev = { 2, 3, 4, 5, 8, 10, 15, 20, 25, 30, 40, 50 };        // 1-for-N: it rises
        var rng = new Engine.Mulberry32(20261123);
        int planted = 0, found = 0, cleanFlags = 0, syms = 0;
        // The pinned tape is Yahoo's data, and it is not in the public repository (2026-11-25): its terms
        // do not allow redistribution. Without it there is nothing to plant splits into, so this part
        // says so and skips. The parity checks above run in full either way.
        var tapeFiles = Directory.Exists(tapeDir)
            ? Directory.GetFiles(tapeDir, "*.json").OrderBy(x => x, StringComparer.Ordinal).ToArray()
            : Array.Empty<string>();
        TapeSkipped = tapeFiles.Length == 0;
        if (TapeSkipped)
            Console.WriteLine($"Tape:  the real-tape checks are SKIPPED: no pinned tape in {tapeDir}");
        foreach (var f in tapeFiles)
        {
            string sym = Path.GetFileNameWithoutExtension(f);
            syms++;
            using var td = JsonDocument.Parse(File.ReadAllText(f));
            var tape = td.RootElement.EnumerateArray()
                .Select(r => new SeriesPoint(r.GetProperty("price").GetDouble(), r.GetProperty("date").GetString())).ToList();
            var own = Tape.Check(tape).Jumps.Select(j => j.I).ToHashSet();
            cleanFlags += own.Count;
            for (int k = 0; k < 10; k++)
            {
                int d = 1 + (int)(rng.Next() * (tape.Count - 1));
                double g = Math.Log(tape[d].Price / tape[d - 1].Price);
                foreach (var (factor, isRev) in fwd.Select(x => (x, false)).Concat(rev.Select(x => (x, true))))
                {
                    var s = tape.Select((p, i) => i < d ? p with { Price = isRev ? p.Price / factor : p.Price * factor } : p).ToList();
                    var t = Tape.Check(s);
                    planted++;
                    double R = s[d].Price / s[d - 1].Price;
                    bool want = R >= Tape.Jump || R <= 1 / Tape.Jump;
                    var at = t.Jumps.FirstOrDefault(j => j.I == d);
                    if (at != null) found++;
                    string n = factor.ToString(Inv);
                    string code = factor == 1.5 ? "3:2" : isRev ? "1:" + n : n + ":1";
                    Check(want == (at != null), $"{sym}: a {code} split at bar {d} was {(want ? "missed" : "flagged though under the line")}");
                    Check(t.Jumps.All(j => j.I == d || own.Contains(j.I)), $"{sym}: a {code} split at bar {d} raised a flag on another bar");
                    if (at != null && Math.Abs(g) < Math.Log(1.09))
                        Check(at.Split == code, $"{sym}: a {code} split at bar {d} was named {at.Split ?? "nothing"}");
                }
            }
        }
        if (syms == 40)
            Check(cleanFlags == 16, $"the clean tape flags {cleanFlags} days; the rule was measured at 16 (update both engines' comments)");

        Console.WriteLine($"Tape:  {cases} cases + {words} worded values + {scanChecks} scan-memory cases + {provChecks} provider replies + {planted} splits planted in {syms} real tapes, {checks} checks, {fails} failures");
        if (!TapeSkipped)
            Console.WriteLine($"Planted-split recall {(planted == 0 ? 0 : 100.0 * found / planted):0.00}% · clean tape flags {cleanFlags} days");
        if (fails == 0) return true;
        Console.WriteLine("FAILURES:");
        foreach (var l in log) Console.WriteLine(l);
        return false;
    }
}
