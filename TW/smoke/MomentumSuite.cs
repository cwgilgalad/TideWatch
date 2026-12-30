using System.Globalization;
using System.Text.Json;
using Tidewatch;

// ============================================================
// Momentum suite (since Windows v1.25.0 / HTML v1.29.0).
//
// Momentum is shown beside the wave count and never feeds it, so no engine fixture can see it. This
// suite holds the two apps to the same reading, exactly: momentum_fixtures.json was captured from the
// JavaScript, and every return, rank, fifth, reason and printed word must match it.
//
// Then what needs no fixture: the engine's answer must be the same whether or not the extra sessions
// a scan now loads were ever there, and the exchange calendar must name the sessions that were held.
// ============================================================

static class MomentumSuite
{
    static string? Str(JsonElement e) => e.ValueKind == JsonValueKind.String ? e.GetString() : null;
    static double? Num(JsonElement e) => e.ValueKind == JsonValueKind.Number ? e.GetDouble() : null;
    static int? Int(JsonElement e) => e.ValueKind == JsonValueKind.Number ? e.GetInt32() : null;
    static bool Flag(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;
    static double[] Doubles(JsonElement e) => e.EnumerateArray().Select(x => x.GetDouble()).ToArray();

    public static bool Run(string fixturePath)
    {
        int checks = 0, fails = 0;
        var log = new List<string>();
        void Check(bool ok, string what)
        {
            checks++;
            if (ok) return;
            fails++;
            if (log.Count < 40) log.Add("  " + what);
        }
        void Same<T>(T got, T want, string what) => Check(EqualityComparer<T>.Default.Equals(got, want), $"{what}: \"{got}\", JS \"{want}\"");

        using var doc = JsonDocument.Parse(File.ReadAllText(fixturePath));
        JsonElement I = doc.RootElement.GetProperty("inputs"), E = doc.RootElement.GetProperty("expect");

        // the year's return, at the lengths where the rule changes
        var closes = I.GetProperty("closes").EnumerateArray().Select(Doubles).ToList();
        for (int k = 0; k < closes.Count; k++)
        {
            var m = Momentum.Of(closes[k]);
            var e = E.GetProperty("of")[k];
            Same(m.Have, e.GetProperty("have").GetInt32(), $"closes {k} have");
            Same(m.Ret, Num(e.GetProperty("ret")), $"closes {k} ret");
            Same(m.Last, Num(e.GetProperty("last")), $"closes {k} last");
        }

        // every reading against every list: the rank, the reason there is none, and all the words
        int worded = 0;
        var ctxs = I.GetProperty("contexts").EnumerateArray().ToList();
        for (int c = 0; c < ctxs.Count; c++)
        {
            var cx = ctxs[c];
            var mk = cx.GetProperty("market");
            MarketRef? market = mk.ValueKind != JsonValueKind.Object ? null
                : new MarketRef(Doubles(mk.GetProperty("returns")), Str(mk.GetProperty("session")), Flag(mk, "demo"));
            double[]? pool = cx.GetProperty("pool").ValueKind == JsonValueKind.Array ? Doubles(cx.GetProperty("pool")) : null;
            int r = 0;
            foreach (var x in I.GetProperty("readings").EnumerateArray())
            {
                MomentumFacts? f = x.ValueKind != JsonValueKind.Object ? null : new MomentumFacts
                {
                    Have = x.GetProperty("have").GetInt32(), Ret = Num(x.GetProperty("ret")), Last = Num(x.GetProperty("last")),
                    Unadjusted = Flag(x, "unadj"), Past = Flag(x, "past"), AsOf = Str(x.GetProperty("asOf")),
                };
                var v = Momentum.View(f, cx.GetProperty("against").GetString() == "market", market, pool, Flag(cx, "busy"));
                var e = E.GetProperty("views")[c][r];
                string at = $"list {c}, reading {r}";
                worded++;
                Same(v.Have, e.GetProperty("have").GetInt32(), at + " have");
                Same(v.Ret, Num(e.GetProperty("ret")), at + " ret");
                Same(v.Last, Num(e.GetProperty("last")), at + " last");
                Same(v.Rank, Int(e.GetProperty("rank")), at + " rank");
                Same(v.Fifth, Int(e.GetProperty("fifth")), at + " fifth");
                Same(v.Scope, Str(e.GetProperty("scope")), at + " scope");
                Same(v.N, e.GetProperty("n").GetInt32(), at + " n");
                Same(v.Session, Str(e.GetProperty("session")), at + " session");
                Same(v.Why, Str(e.GetProperty("why")), at + " why");
                Same(Momentum.Band(v), e.GetProperty("band").GetString()!, at + " band");
                Same(Momentum.Note(v), e.GetProperty("note").GetString()!, at + " note");
                Same(Momentum.Against(v), e.GetProperty("against").GetString()!, at + " against");
                Same(Momentum.Sentence(v), e.GetProperty("sentence").GetString()!, at + " sentence");
                int s = 0;
                foreach (string sig in new[] { "BUY", "SELL", "HOLD" })
                    Same(Momentum.Side(v, sig), e.GetProperty("side")[s++].GetString()!, $"{at} beside {sig}");
                r++;
            }
        }

        foreach (var x in E.GetProperty("ranks").EnumerateArray())
        {
            int below = x[0].GetInt32(), n = x[1].GetInt32();
            int rank = Momentum.Rank(1, Enumerable.Range(0, n).Select(i => i < below ? 0.0 : 1.0).ToArray());
            Same(rank, x[2].GetInt32(), $"{below} of {n} below");
            Same(Momentum.Fifth(rank), x[3].GetInt32(), $"{below} of {n} below, fifth");
        }
        foreach (var x in E.GetProperty("pct").EnumerateArray())
            Same(Momentum.Pct(x[0].GetDouble(), x[1].GetInt32()), x[2].GetString()!, $"Pct({x[0]}, {x[1]})");
        foreach (var x in E.GetProperty("group").EnumerateArray())
            Same(Momentum.Group(x[0].GetInt32()), x[1].GetString()!, $"Group({x[0]})");
        Same(string.Join("|", Momentum.Fifths), string.Join("|", E.GetProperty("fifths").EnumerateArray().Select(f => f.GetString())), "the fifths' names");
        Same(string.Join("|", new double[] { Momentum.Need, Momentum.Skip, Momentum.Min, Momentum.Top, Momentum.Floor }.Select(d => d.ToString(CultureInfo.InvariantCulture))),
             string.Join("|", E.GetProperty("limits").EnumerateArray().Select(l => l.GetRawText())), "the limits");

        // Demo's made-up market and earlier year: arithmetic only, so equal to the last bit
        double[] market0 = Momentum.DemoMarket(), marketJs = Doubles(E.GetProperty("demoMarket"));
        Check(market0.SequenceEqual(marketJs), "Demo's made-up market differs");
        foreach (var x in E.GetProperty("demo").EnumerateArray())
        {
            string sym = x.GetProperty("sym").GetString()!;
            var y = Momentum.DemoYear(sym);
            var m = Momentum.Of(y.Select(p => p.Price).ToList());
            Same(y.Count, x.GetProperty("bars").GetInt32(), $"demo {sym} bars");
            Same(y[0].Price, x.GetProperty("first").GetDouble(), $"demo {sym} first price");
            Check(Momentum.DemoLead(sym, 50, 5).SequenceEqual(Doubles(x.GetProperty("lead"))), $"demo {sym}: the earlier stretch differs");
            Same(m.Ret, Num(x.GetProperty("ret")), $"demo {sym} ret");
            Same(m.Last, Num(x.GetProperty("last")), $"demo {sym} last");
            Same(Momentum.Rank(m.Ret!.Value, market0), x.GetProperty("rank").GetInt32(), $"demo {sym} rank");
        }

        // the exchange calendar, in both apps and against what the exchange published
        foreach (var x in E.GetProperty("holidays").EnumerateArray())
            Same(string.Join(" ", Momentum.Holidays(x[0].GetInt32())), string.Join(" ", x[1].EnumerateArray().Select(d => d.GetString())), $"holidays {x[0]}");
        foreach (var x in E.GetProperty("back").EnumerateArray())
            Same(Momentum.SessionBack(x[0].GetString()!, x[1].GetInt32()), x[2].GetString()!, $"{x[1]} sessions before {x[0]}");
        var published = new Dictionary<int, string>
        {
            [2024] = "2024-01-01 2024-01-15 2024-02-19 2024-03-29 2024-05-27 2024-06-19 2024-07-04 2024-09-02 2024-11-28 2024-12-25",
            [2025] = "2025-01-01 2025-01-20 2025-02-17 2025-04-18 2025-05-26 2025-06-19 2025-07-04 2025-09-01 2025-11-27 2025-12-25",
            [2026] = "2026-01-01 2026-01-19 2026-02-16 2026-04-03 2026-05-25 2026-06-19 2026-07-03 2026-09-07 2026-11-26 2026-12-25",
            [2027] = "2027-01-01 2027-01-18 2027-02-15 2027-03-26 2027-05-31 2027-06-18 2027-07-05 2027-09-06 2027-11-25 2027-12-24",
        };
        foreach (var (y, days) in published) Same(string.Join(" ", Momentum.Holidays(y)), days, $"the exchange's own {y} holidays");

        // the market list, and the ticker list's pages
        int k2 = 0;
        foreach (var m in I.GetProperty("markets").EnumerateArray())
        {
            var e = E.GetProperty("markets")[k2++];
            var common = m.GetProperty("common").EnumerateArray().Select(t => t.GetString()!).ToHashSet();
            try
            {
                var got = Providers.MarketFromGrouped(m.GetProperty("latest"), m.GetProperty("mid"), m.GetProperty("year"), common);
                if (!Flag(e, "ok")) { Check(false, $"market {k2}: no error, JS \"{Str(e.GetProperty("error"))}\""); continue; }
                var want = e.GetProperty("value");
                Same(got.Count, want.GetArrayLength(), $"market {k2} size");
                for (int i = 0; i < Math.Min(got.Count, want.GetArrayLength()); i++)
                    Check(got[i].Ticker == want[i][0].GetString() && got[i].Ret == want[i][1].GetDouble() && got[i].Last == want[i][2].GetDouble(),
                          $"market {k2} row {i}: {got[i]}, JS {want[i].GetRawText()}");
            }
            catch (Exception ex) { Same(ex.Message, Str(e.TryGetProperty("error", out var er) ? er : default) ?? "(no error)", $"market {k2} error"); }
        }
        k2 = 0;
        foreach (var p in I.GetProperty("pages").EnumerateArray())
        {
            var e = E.GetProperty("pages")[k2++];
            try
            {
                var (tickers, next) = Providers.CommonFromPage(p);
                var want = e.GetProperty("value");
                Same(string.Join(" ", tickers), string.Join(" ", want.GetProperty("tickers").EnumerateArray().Select(t => t.GetString())), $"page {k2} tickers");
                Same(next, Str(want.GetProperty("next")), $"page {k2} cursor");
            }
            catch (Exception ex) { Same(ex.Message, Str(e.TryGetProperty("error", out var er) ? er : default) ?? "(no error)", $"page {k2} error"); }
        }

        // one stock's reading, by source: its own bars, the market list instead, or neither
        var bars = Doubles(I.GetProperty("bars"));
        var L = I.GetProperty("listed");
        var list = new Providers.MarketList(L.GetProperty("session").GetString()!, "", "",
            L.GetProperty("names").EnumerateArray().Select(r => new Providers.MarketRow(r[0].GetString()!, r[1].GetDouble(), r[2].GetDouble())).ToList());
        foreach (var x in E.GetProperty("one").EnumerateArray())
        {
            string src = x[0].GetString()!, sym = x[1].GetString()!, to = x[3].GetString()!, at = $"{src} {sym} {x[2]} bars to \"{to}\"";
            var s = bars.Skip(bars.Length - x[2].GetInt32()).Select((p, i) => new SeriesPoint(p, "d" + i.ToString(CultureInfo.InvariantCulture))).ToList();
            var f = Providers.MomentumFor(src, sym, s, to, list);
            var e = x[4];
            Same(f.Have, e.GetProperty("have").GetInt32(), at + " have");
            Same(f.Ret, Num(e.GetProperty("ret")), at + " ret");
            Same(f.Last, Num(e.GetProperty("last")), at + " last");
            Same(f.Past, Flag(e, "past"), at + " past");
            Same(f.Unadjusted, Flag(e, "unadj"), at + " unadjusted");
            Same(f.Listed, Flag(e, "listed"), at + " listed");
            Same(f.AsOf, Str(e.GetProperty("asOf")), at + " as of");
            var eb = e.GetProperty("bars");
            Same(f.Bars == null ? "none" : $"{f.Bars.Count} from {f.Bars[0].Date}", eb.ValueKind != JsonValueKind.Array ? "none" : $"{eb[0]} from {eb[1]}", at + " bars");
        }

        // the count reads exactly the sessions it read before a scan loaded more of them
        foreach (var x in E.GetProperty("wave").EnumerateArray())
        {
            var s = bars.Take(x[1].GetInt32()).Select(p => new SeriesPoint(p, null)).ToList();
            var w = Providers.WaveBars(x[0].GetString()!, s, x[2].GetBoolean());
            Same(w.Count, x[3].GetInt32(), $"wave bars {x[0]} {x[1]} {x[2]}");
            Same(w[0].Price, x[4].GetDouble(), $"first wave bar {x[0]} {x[1]} {x[2]}");
        }
        foreach (string sym in new[] { "AAPL", "TSLA", "NVDA", "KO", "GME", "PLTR", "XOM", "MSFT" })
        {
            var year = Momentum.DemoYear(sym);
            var loaded = year.GetRange(year.Count - Providers.TdAsk, Providers.TdAsk);
            var before = year.GetRange(year.Count - Providers.TdWave, Providers.TdWave);
            static string Call(List<SeriesPoint> s)
            {
                var a = Engine.Analyze(s, 6, 2);
                return $"{a.Stage} {a.Signal} {a.Strength} {a.Confidence:R} {a.WavePosition} {string.Join(",", a.Pivots.Select(p => p.I))}";
            }
            Same(Call(Providers.WaveBars("twelvedata", loaded, false)), Call(before), $"{sym}: the count with 260 sessions loaded");
        }

        Console.WriteLine($"Mom:   {closes.Count} price runs + {worded} worded readings + {k2} ticker pages + 16 years of sessions, {checks} checks, {fails} failures");
        foreach (var l in log) Console.WriteLine(l);
        if (fails == 0) Console.WriteLine("PASS — both apps rank momentum the same way, in the same words, and the wave count never sees it.");
        return fails == 0;
    }
}
