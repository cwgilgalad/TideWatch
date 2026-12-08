using Tidewatch;

// ============================================================
// Planted-structure suite (engine audit, 2026-11-20).
//
// Every other suite here is oracle-free or parity-based: it asks "do the two engines agree?"
// or "does the engine contradict itself?". Neither asks whether the engine FINDS what it says
// it finds. This one plants structures whose answer is known by construction and checks:
//
//  1. Recovery — a textbook five-wave impulse (complete, or waves 1-4 with the turn into 5)
//     must be found at EXACTLY the planted pivot bars, with the right stage.
//  2. Rejection — a structure that breaks a hard rule (wave 4 into wave-1 territory; wave 2
//     past the wave-1 origin) must never be reported as a rule-valid impulse on those bars.
//  3. Scale invariance — the same chart at $0.0001 x or $1000 x its price must analyze
//     identically. The penny-stock question in one line: the engine reasons in ratios, so a
//     $0.05 stock and a $50 stock with the same shape must get the same count.
//
// Legs are drawn so the planted pivots are the true extremes (interior bars stay strictly
// inside each leg's range): this tests the LABELING logic exactly, not robustness to noise.
// ============================================================

static class PlantedSuite
{
    static Engine.Mulberry32 _rng = new(20261120);
    static double U(double a, double b) => a + (b - a) * _rng.Next();
    static double Gauss()
    {
        double u = 0; while (u == 0) u = _rng.Next();
        double v = _rng.Next();
        return Math.Sqrt(-2 * Math.Log(u)) * Math.Cos(2 * Math.PI * v);
    }

    // a leg from a to b over n bars; interior bars stay strictly inside [min(a,b), max(a,b)]
    static IEnumerable<double> Leg(double a, double b, int n, double sigma)
    {
        double lo = Math.Min(a, b), hi = Math.Max(a, b);
        for (int k = 1; k <= n; k++)
        {
            double v = a + (b - a) * k / n;
            if (k < n)
            {
                v *= 1 + sigma * Gauss() * 0.5;
                v = Math.Min(hi - (hi - lo) * 1e-3, Math.Max(lo + (hi - lo) * 1e-3, v));
            }
            yield return v;
        }
    }

    // kind: "complete" | "approach" | "overlap4" (breaks rule 3) | "break2" (breaks rule 1)
    static (List<SeriesPoint> Series, int[] Piv) Plant(string kind, double sigma)
    {
        double p0 = 100, w1, w2, w3, w4, w5;
        while (true)
        {
            w1 = p0 * U(0.20, 0.35); w2 = w1 * U(0.40, 0.75); w3 = w1 * U(1.3, 2.6);
            w4 = w3 * U(0.25, 0.45); w5 = w1 * U(0.7, 1.3);
            double p1 = p0 + w1, p2 = p1 - w2, p3 = p2 + w3, p4 = p3 - w4;
            if (kind == "overlap4")
            {
                w4 = (p3 - p1) + w1 * U(0.15, 0.4);
                if (p3 - w4 > p0 * 1.05 && w4 / p3 > 0.14) break;
                continue;
            }
            if (kind == "break2") { w2 = w1 * U(1.15, 1.4); break; }
            bool ok = p4 > p1 && !(w3 < w1 && w3 < w5) && w2 / p1 > 0.14 && w4 / p3 > 0.14;
            if (ok) break;
        }
        var P = new List<double> { p0 };
        foreach (var d in new[] { w1, -w2, w3, -w4, w5 }) P.Add(P[^1] + d);
        var prices = new List<double>();
        var piv = new List<int>();
        prices.AddRange(Leg(p0 * 1.3, p0, 30, sigma)); piv.Add(prices.Count - 1);   // a real decline INTO p0
        // The partial fifth must clear the reversal threshold, or the wave-4 low is not confirmed and
        // the setup is (correctly) not "approaching" yet. 16% clears the largest threshold the
        // adaptive scaling can produce (2 x 6%) with room for the turn buffer. A draw that rose only
        // 6.19% off a 6.22% threshold is how this test learned that.
        double[] ends = kind == "approach"
            ? new[] { P[1], P[2], P[3], P[4], P[4] + Math.Max(w5 * 0.45, P[4] * 0.16) }
            : new[] { P[1], P[2], P[3], P[4], P[5], P[5] - w5 * 0.6 };
        foreach (var e in ends)
        {
            prices.AddRange(Leg(prices[^1], e, (int)Math.Round(U(12, 35)), sigma));
            piv.Add(prices.Count - 1);
        }
        return (prices.Select(p => new SeriesPoint(p, null)).ToList(), piv.Take(6).ToArray());
    }

    public static bool Run()
    {
        int checks = 0, failures = 0;
        var log = new List<string>();
        void Check(string id, string what, bool ok, string detail = "")
        {
            checks++;
            if (!ok) { failures++; log.Add($"  {id}: {what}" + (detail.Length > 0 ? $" — {detail}" : "")); }
        }

        int planted = 0;
        foreach (double sigma in new[] { 0.002, 0.006, 0.012 })
            foreach (string kind in new[] { "complete", "approach", "overlap4", "break2" })
                for (int it = 0; it < 100; it++)
                {
                    planted++;
                    var (series, piv) = Plant(kind, sigma);
                    string id = $"{kind} σ={sigma * 100:0.0}% #{it}";
                    var a = Engine.Analyze(series, 6, 1);
                    var ds = a.DisplayStruct;
                    if (kind == "complete" || kind == "approach")
                    {
                        int[] want = kind == "approach" ? piv.Take(5).ToArray() : piv;
                        string wantStage = kind == "approach" ? "approaching" : "complete";
                        Check(id, $"planted {kind} found as stage {wantStage}", a.Stage == wantStage, $"got {a.Stage}");
                        Check(id, "found at exactly the planted pivot bars",
                            ds != null && ds.Pivots.Select(p => p.I).SequenceEqual(want),
                            $"got [{string.Join(",", ds?.Pivots.Select(p => p.I) ?? Array.Empty<int>())}] want [{string.Join(",", want)}]");
                    }
                    else
                    {
                        bool falseValid = a.Impulse != null && a.Impulse.HardValid
                                          && a.Impulse.Pivots.Select(p => p.I).SequenceEqual(piv);
                        Check(id, "a rule-breaking plant is never a rule-valid impulse", !falseValid);
                    }

                    // Scale invariance on the same planted chart. The DECISIONS must be identical —
                    // pivots, stage, signal, tier. Confidence is compared to 1e-12, not bit-for-bit:
                    // it is built from ratios of scaled differences, and (k·a − k·b)/(k·c − k·d) is
                    // not guaranteed to round the same as (a − b)/(c − d) in the last place.
                    string Key(Analysis x) => $"{x.Stage}|{x.Signal}|{x.Strength}|" +
                                              string.Join(",", x.Pivots.Select(p => $"{p.I}{p.Type}"));
                    string baseKey = Key(a);
                    foreach (double k in new[] { 0.0001, 0.0137, 7.3, 1000 })
                    {
                        var scaled = series.Select(s => s with { Price = s.Price * k }).ToList();
                        var b = Engine.Analyze(scaled, 6, 1);
                        Check(id, $"same pivots, stage, signal and tier at {k}x the price", Key(b) == baseKey,
                              $"{baseKey}  vs  {Key(b)}");
                        Check(id, $"same confidence at {k}x the price", Math.Abs(b.Confidence - a.Confidence) <= 1e-12,
                              $"{a.Confidence:R} vs {b.Confidence:R}");
                    }
                }

        Console.WriteLine($"Plant: {planted} planted structures, {checks} checks, {failures} failures");
        if (failures > 0)
        {
            Console.WriteLine("PLANTED FAILURES:");
            foreach (var f in log.Take(40)) Console.WriteLine(f);
            if (log.Count > 40) Console.WriteLine($"  ... and {log.Count - 40} more");
            return false;
        }
        return true;
    }
}
