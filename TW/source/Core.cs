using System.Text.Json.Serialization;

namespace Tidewatch;

// ============================================================
// Elliott Wave engine — a faithful port of the HTML app's EWT core
// (tidewatch-elliott-scanner.html, script block 1). Kept free of UI
// so the smoke suite can exercise it headless and compare against
// fixtures captured from the original JavaScript engine.
// ============================================================

// V is the session's volume in shares, NaN when the source sent none (since v1.18.0). Only the
// tape checks read it; the engine never does.
public record struct SeriesPoint(double Price, string? Date, double V = double.NaN);

// One price formatter for the whole app (since v1.17.0). Every price used to print with two
// decimals, so anything under a cent printed "$0.00" — price, stop, target and every Fibonacci
// level at once — while the analysis behind them was exactly right (the engine is scale-free).
// Two decimals at $1 and up; four below $1, where US quotes move in $0.0001; four significant
// figures below a cent. The JS `fmtNum` / `fmtPrice` are the same arithmetic, so both apps print
// the same string for the same double. Lives here, not in a UI file, so the suite can reach it.
public static class Fmt
{
    static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;
    public static string Num(double p)
    {
        double a = Math.Abs(p);
        if (!double.IsFinite(a)) return "—";
        if (a >= 1 || a == 0) return ToFixed(a, 2);
        if (a >= 0.01) return ToFixed(a, 4);
        return ToFixed(a, Math.Min(10, 3 - (int)Math.Floor(Math.Log10(a))));
    }

    /// <summary>JavaScript's Number.prototype.toFixed, exactly (since v1.18.0). Both round the EXACT
    /// binary value, so they agree everywhere except an exact tie, where JS takes the larger
    /// neighbour and .NET's "F" format takes the even one: 84.25 prints "84.3" in JS and "84.2" here,
    /// 11.125 prints "11.13" and "11.12". Ties are not exotic for prices: a 50% Fibonacci level is the
    /// mean of two cent prices. .NET's custom formats ("0.0") are no fix: they round a 15-digit
    /// approximation, so 9.995 (really 9.99499…) becomes "10.00" where JS prints "9.99". The tape
    /// suite's word check is what found this.</summary>
    public static string ToFixed(double x, int digits)
    {
        if (!double.IsFinite(x)) return x.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (x < 0) return "-" + ToFixed(-x, digits);
        if (x == 0) x = 0;                                   // no "-0.0": JS drops the sign of a negative zero
        if (!ExactTie(x, digits, out var below)) return x.ToString("F" + digits, Inv);
        string d = (below + 1).ToString(Inv).PadLeft(digits + 1, '0');
        return digits == 0 ? d : d[..^digits] + "." + d[^digits..];
    }

    // True when x * 10^digits is exactly k + 1/2 for an integer k (returned in `below`). x = m * 2^e
    // exactly, so 2 * x * 10^digits = m * 10^digits * 2^(e+1): a tie is that being an odd integer.
    static bool ExactTie(double x, int digits, out System.Numerics.BigInteger below)
    {
        below = 0;
        long bits = BitConverter.DoubleToInt64Bits(x);
        int exp = (int)((bits >> 52) & 0x7FF);
        long man = bits & 0xFFFFFFFFFFFFFL;
        if (exp == 0) exp = 1; else man |= 1L << 52;
        exp -= 1075;                                         // x = man * 2^exp
        if (exp >= 0 || man == 0) return false;              // x * 10^digits is a whole number
        var twice = new System.Numerics.BigInteger(man) * System.Numerics.BigInteger.Pow(10, digits) * 2;
        var q = System.Numerics.BigInteger.DivRem(twice, System.Numerics.BigInteger.One << -exp, out var rem);
        if (!rem.IsZero || q.IsEven) return false;
        below = (q - 1) / 2;
        return true;
    }
    public static string Price(double p) => (p < 0 ? "-$" : "$") + Num(p);
}

public class Pivot
{
    public int I;
    public double Price;
    public char Type;            // 'H' or 'L'
    public bool Provisional;
    public Pivot Clone() => new() { I = I, Price = Price, Type = Type, Provisional = Provisional };
}

public class RuleCheck
{
    public string Name = "";
    public bool Pass;
}

public class WaveStructure
{
    public string Type = "";                 // "impulse" | "approaching" | "correction"
    public string Direction = "";            // "bullish" | "bearish" | "up" | "down"
    public List<Pivot> Pivots = new();
    public double W1, W2, W3, W4, W5;        // wave magnitudes (W5 unused for approaching)
    public List<RuleCheck> Rules = new();
    public bool HardValid;
    public double FibScore;
    public double W5Target;                  // approaching only
    public bool W5Capped;                    // approaching only: target capped at wave 3's length (w3 < w1)
    public int Candidates;                   // impulse only: # of valid windows the best was chosen among

    // The runner-up count, carried on the winner. No Elliott analyst works with a single
    // count; knowing what came second — and by how little — is the difference between a
    // read and a conviction. Never consulted by the scoring, so the preferred count is
    // bit-for-bit what it was before this field existed. Depth is one: a candidate from
    // EvalImpulseWindow never carries an Alt of its own.
    [JsonIgnore] public WaveStructure? Alt;
    [JsonIgnore] public double? AltGap;      // bestScore - altScore; null when there is no runner-up

    // True when this is a finished five-wave impulse (six pivots, W5 meaningful) rather
    // than an "approaching" structure whose fifth wave has not printed. This is the exact
    // C# equivalent of the JS `waves.w5 != null` test the practitioner layer branches on.
    [JsonIgnore] public bool HasW5 => Pivots.Count >= 6;
}

public class SubwaveGroup
{
    public int ParentFrom, ParentTo;
    public List<Pivot> Pivots = new();
    public int Level;
}

public class Analysis
{
    public List<Pivot> Pivots = new();
    public WaveStructure? Impulse;
    public WaveStructure? Approaching;
    public WaveStructure? DisplayStruct;
    public string Stage = "other";           // "complete" | "approaching" | "other"
    public List<SubwaveGroup> Subwaves = new();
    public string Signal = "HOLD";           // "BUY" | "SELL" | "HOLD"; on screen, PatternRecord.Word
    public string WavePosition = "";
    public string Rationale = "";
    public bool Tentative;                   // signal hinges on the still-forming (provisional) last pivot
    public Evidence? Evidence;               // the measured track record of this call's setup type; null on HOLD
    public double Confidence;
    public double CurrentPrice;
    public List<RuleCheck> Rules = new();
    public string? W5Date;                   // stage-defining dates (complete / approaching)
    public string? W4Date;
    public double? W5TargetOut;

    // --- practitioner layer (additive; none of it feeds signal / confidence) ---
    public RiskRead? Risk;
    public List<FibPrice> FibLevels = new();
    public List<Guideline> Guidelines = new();
    public MomentumRead? Momentum;
    public StructureRead? Structure;
    public ChannelRead? Channel;
    public double? ChannelTarget;            // the 2–4 channel's upper rail, positive-only
    public AltCount? Alt;                    // the runner-up count, when there was one
}

// What this kind of setup actually did afterwards on the pinned real tape (see Engine.Calibration):
// it moved one swing the right way before one swing the wrong way Rate of N times, against the
// market's own Base for that direction; Lo–Hi is the 95% Wilson interval. N == 0 (with nulls)
// means the type was never called on the tape.
public class Evidence
{
    public string Setup = "";
    public int N;
    public double? Rate, Base, Lo, Hi;
    public bool Held;                        // beat the market in each half of the history on its own
}

// The runner-up count, flattened for display: enough to say what the second-best
// reading was and how far behind it scored, without carrying a whole structure.
public class AltCount
{
    public string Direction = "";
    public bool HardValid;
    public double FibScore;
    public double? Gap;                      // how far behind the preferred count it scored
    public string? From;
    public string? To;
}

public static class Engine
{
    // --- deterministic PRNG with exact JS semantics (mulberry32) ---
    // JS: a|=0; a=(a+0x6D2B79F5)|0; t=imul(a^(a>>>15),1|a); t=(t+imul(t^(t>>>7),61|t))^t; return ((t^(t>>>14))>>>0)/2^32
    public sealed class Mulberry32
    {
        int _a;
        public Mulberry32(uint seed) { _a = unchecked((int)seed); }
        public double Next()
        {
            unchecked
            {
                _a += 0x6D2B79F5;
                int a = _a;
                int t = (a ^ (int)((uint)a >> 15)) * (1 | a);
                t = (t + ((t ^ (int)((uint)t >> 7)) * (61 | t))) ^ t;
                return ((uint)(t ^ (int)((uint)t >> 14))) / 4294967296.0;
            }
        }
    }

    // FNV-1a-style seed, exact JS port (charCodeAt = UTF-16 code unit)
    public static uint SeedFromString(string s)
    {
        unchecked
        {
            int h = (int)2166136261;
            foreach (char c in s) { h ^= c; h *= 16777619; }
            return (uint)h;
        }
    }

    static readonly string[] PHASES = {
        "up_complete","down_complete","up_approach5","down_approach5",
        "up_forming3","down_forming3","up_abc","down_abc","choppy" };

    // --- demo data: explicit wave pivots -> detectable structure ---
    public static List<SeriesPoint> GenerateDemoSeries(string symbol)
    {
        var rnd = new Mulberry32(SeedFromString(symbol));
        string phase = PHASES[SeedFromString(symbol) % (uint)PHASES.Length];
        double baseP = 40 + rnd.Next() * 160;
        double J() => 0.85 + rnd.Next() * 0.3;

        double[] ImpulseUp(double p0)
        {
            double w1 = p0 * (0.26 * J());
            double p1 = p0 + w1;
            double p2 = p1 - w1 * (0.5 * J());
            double w3 = w1 * (1.7 * J());
            double p3 = p2 + w3;
            double p4 = p3 - w3 * (0.35 * J());
            double p5 = p4 + w1 * (1.05 * J());
            return new[] { p0, p1, p2, p3, p4, p5 };
        }

        int dir = phase.StartsWith("down") ? -1 : 1;
        double[] imp = ImpulseUp(baseP);
        if (dir == -1) imp = imp.Select(v => 2 * baseP - v).ToArray();

        double[] pivotPrices;
        if (phase.Contains("forming3")) pivotPrices = imp.Take(3).ToArray();
        else if (phase.Contains("approach5"))
        {
            double partial = imp[4] + (imp[5] - imp[4]) * 0.5 * J();
            pivotPrices = new[] { imp[0], imp[1], imp[2], imp[3], imp[4], partial };
        }
        else if (phase.Contains("abc"))
        {
            double p5 = imp[5];
            double A = p5 - (imp[5] - imp[4]) * 1.1 * J();
            double B = A + (p5 - A) * 0.55 * J();
            double C = B - (p5 - A) * 1.0 * J();
            pivotPrices = imp.Concat(new[] { A, B, C }).ToArray();
        }
        else if (phase == "choppy")
        {
            pivotPrices = new[] { baseP, baseP * (1 + 0.07 * J()), baseP * (1 - 0.02 * J()),
                                  baseP * (1 + 0.05 * J()), baseP * (1 - 0.04 * J()) };
        }
        else // complete
        {
            double rev = imp[5] - (imp[5] - imp[4]) * 0.55 * J();
            pivotPrices = imp.Concat(new[] { rev }).ToArray();
        }

        // fractal leg expansion — pullback sizes tuned to the detection threshold bands
        double[] LegPivots(double a, double b, double lo, double hi)
        {
            double net = b - a;
            double dirn = Math.Sign(net) == 0 ? 1 : Math.Sign(net);
            if (Math.Abs(net) / Math.Abs(a) < hi * 2.6) return new[] { a, b };
            double f1 = 0.38 + rnd.Next() * 0.12, f2 = 0.72 + rnd.Next() * 0.12;
            double p1 = a + net * f1;
            double p2 = p1 - dirn * Math.Abs(p1) * (lo + rnd.Next() * (hi - lo));
            double p3 = a + net * f2;
            double p4 = p3 - dirn * Math.Abs(p3) * (lo + rnd.Next() * (hi - lo));
            return new[] { a, p1, p2, p3, p4, b };
        }
        var series = new List<SeriesPoint>();
        void DrawSeg(double a, double b)
        {
            int steps = 2 + (int)(rnd.Next() * 3);
            for (int i = 1; i <= steps; i++)
            {
                double v = a + (b - a) * ((double)i / steps);
                v *= 1 + (rnd.Next() - 0.5) * 0.004;
                series.Add(new SeriesPoint(Math.Max(1, v), null));
            }
        }
        void AppendLeg(double a, double b)
        {
            double[] l1 = LegPivots(a, b, 0.032, 0.046);
            for (int i = 1; i < l1.Length; i++)
            {
                double[] l2 = LegPivots(l1[i - 1], l1[i], 0.015, 0.021);
                for (int j = 1; j < l2.Length; j++) DrawSeg(l2[j - 1], l2[j]);
            }
        }
        series.Add(new SeriesPoint(pivotPrices[0], null));
        for (int k = 1; k < pivotPrices.Length; k++) AppendLeg(pivotPrices[k - 1], pivotPrices[k]);
        return series;
    }

    // --- ZigZag pivot detection (percentage reversal) ---
    public static List<Pivot> Zigzag(IReadOnlyList<SeriesPoint> series, double pct)
    {
        double thr = pct / 100.0;
        if (series.Count < 2) return new List<Pivot>();
        var pivots = new List<Pivot>();
        int extIdx = 0; double extPrice = series[0].Price;
        int dir = series[1].Price >= series[0].Price ? 1 : -1;
        for (int i = 1; i < series.Count; i++)
        {
            double p = series[i].Price;
            if (dir == 1)
            {
                if (p >= extPrice) { extPrice = p; extIdx = i; }
                else if (p <= extPrice * (1 - thr))
                { pivots.Add(new Pivot { I = extIdx, Price = extPrice, Type = 'H' }); dir = -1; extPrice = p; extIdx = i; }
            }
            else
            {
                if (p <= extPrice) { extPrice = p; extIdx = i; }
                else if (p >= extPrice * (1 + thr))
                { pivots.Add(new Pivot { I = extIdx, Price = extPrice, Type = 'L' }); dir = 1; extPrice = p; extIdx = i; }
            }
        }
        pivots.Add(new Pivot { I = extIdx, Price = extPrice, Type = dir == 1 ? 'H' : 'L' });
        if (pivots.Count > 0 && pivots[0].I != 0)
        {
            // The opening pivot is the stretch's own extreme, not simply bar 0 — bar 0 is wherever
            // the provider's window happened to start. Seeding there drew an "L" above a lower bar
            // (or an "H" below a higher one) in 32% of real-tape analyses, up to 9.9% off. Strict
            // comparison keeps the earliest bar on ties, so a flat lead-in still seeds at bar 0.
            var first = pivots[0];
            bool wantHigh = first.Type == 'L';
            int si = 0; double sp = series[0].Price;
            for (int k = 1; k < first.I; k++)
            {
                double v = series[k].Price;
                if (wantHigh ? v > sp : v < sp) { sp = v; si = k; }
            }
            pivots.Insert(0, new Pivot { I = si, Price = sp, Type = wantHigh ? 'H' : 'L' });
        }
        var clean = new List<Pivot>();
        foreach (var pv in pivots)
        {
            var prev = clean.Count > 0 ? clean[^1] : null;
            if (prev != null && prev.Type == pv.Type)
            {
                if ((pv.Type == 'H' && pv.Price > prev.Price) || (pv.Type == 'L' && pv.Price < prev.Price))
                    clean[^1] = pv;
            }
            else clean.Add(pv);
        }
        if (clean.Count > 0) { var last = clean[^1].Clone(); last.Provisional = true; clean[^1] = last; }
        return clean;
    }

    static double Fib(double a, double b) => b == 0 ? 0 : a / b;

    public static double FibCloseness(double ratio, double[] targets)
    {
        double best = 0;
        foreach (double t in targets)
        {
            double err = Math.Abs(ratio - t) / t;
            best = Math.Max(best, Math.Max(0, 1 - err * 2.2));
        }
        return best;
    }

    // --- label a 5-wave impulse from a window of 6 pivots ---
    static WaveStructure? EvalImpulseWindow(IReadOnlyList<Pivot> p6)
    {
        Pivot p0 = p6[0], p1 = p6[1], p2 = p6[2], p3 = p6[3], p4 = p6[4], p5 = p6[5];
        bool up = p0.Type == 'L';
        bool seqOK = up
            ? p0.Type == 'L' && p1.Type == 'H' && p2.Type == 'L' && p3.Type == 'H' && p4.Type == 'L' && p5.Type == 'H'
            : p0.Type == 'H' && p1.Type == 'L' && p2.Type == 'H' && p3.Type == 'L' && p4.Type == 'H' && p5.Type == 'L';
        if (!seqOK) return null;
        double w1 = Math.Abs(p1.Price - p0.Price), w2 = Math.Abs(p2.Price - p1.Price), w3 = Math.Abs(p3.Price - p2.Price),
               w4 = Math.Abs(p4.Price - p3.Price), w5 = Math.Abs(p5.Price - p4.Price);
        var rules = new List<RuleCheck>();
        bool r1 = up ? p2.Price > p0.Price : p2.Price < p0.Price;
        rules.Add(new RuleCheck { Name = "Wave 2 holds above wave 1 origin", Pass = r1 });
        bool r2 = !(w3 < w1 && w3 < w5);
        rules.Add(new RuleCheck { Name = "Wave 3 is not the shortest impulse", Pass = r2 });
        bool r3 = up ? p4.Price > p1.Price : p4.Price < p1.Price;
        rules.Add(new RuleCheck { Name = "Wave 4 stays clear of wave 1 territory", Pass = r3 });
        bool hardValid = r1 && r2 && r3;
        double[] g = {
            FibCloseness(Fib(w2, w1), new[]{0.382, 0.5, 0.618}),
            FibCloseness(Fib(w3, w1), new[]{1.618, 2.618, 1.0}),
            FibCloseness(Fib(w4, w3), new[]{0.236, 0.382, 0.5}),
            FibCloseness(Fib(w5, w1), new[]{0.618, 1.0, 1.618}),
        };
        return new WaveStructure
        {
            Type = "impulse", Direction = up ? "bullish" : "bearish",
            Pivots = p6.ToList(), W1 = w1, W2 = w2, W3 = w3, W4 = w4, W5 = w5,
            Rules = rules, HardValid = hardValid, FibScore = g.Sum() / g.Length,
        };
    }

    static WaveStructure? LabelImpulse(IReadOnlyList<Pivot> p)
    {
        if (p.Count < 6) return null;
        WaveStructure? best = null; double bestScore = -1; int candidates = 0;
        WaveStructure? alt = null; double altScore = -1;
        for (int i = 0; i + 6 <= p.Count; i++)
        {
            var cand = EvalImpulseWindow(p.Skip(i).Take(6).ToList());
            if (cand == null) continue;
            candidates++;                    // count valid windows → multiple-comparisons exposure
            double recency = (i + 6) / (double)p.Count;
            double score = (cand.HardValid ? 1 : 0) * 2 + cand.FibScore + recency * 0.6;
            // Two branches, exactly as the JS: a new best demotes the old best to runner-up.
            // `best`/`bestScore` evolve identically to before, which is what keeps the two
            // engines in analytical agreement and the pinned fixtures passing untouched.
            if (score > bestScore) { alt = best; altScore = bestScore; bestScore = score; best = cand; }
            else if (score > altScore) { alt = cand; altScore = score; }
        }
        if (best != null)
        {
            best.Candidates = candidates;
            best.Alt = alt;
            best.AltGap = alt != null ? bestScore - altScore : null;
        }
        return best;
    }

    // A quarter-of-a-pivot reversal beyond the wave-4 pivot is required to call the turn into
    // wave 5 — filters a single-bar tick above/below q4, which is pure noise at this degree.
    // (Kept below one full threshold, so it stays in the "no new pivot has printed yet" regime.)
    const double TurnConfirmFrac = 0.33;

    // --- "approaching wave 5": waves 1-4 confirmed, wave 5 not yet printed ---
    static WaveStructure? LabelApproaching(IReadOnlyList<Pivot> confirmed, double currentPrice, double pct)
    {
        if (confirmed.Count < 5) return null;
        var q = confirmed.Skip(confirmed.Count - 5).ToList();
        Pivot q0 = q[0], q1 = q[1], q2 = q[2], q3 = q[3], q4 = q[4];
        bool up = q0.Type == 'L';
        bool seqOK = up
            ? q0.Type == 'L' && q1.Type == 'H' && q2.Type == 'L' && q3.Type == 'H' && q4.Type == 'L'
            : q0.Type == 'H' && q1.Type == 'L' && q2.Type == 'H' && q3.Type == 'L' && q4.Type == 'H';
        if (!seqOK) return null;
        double w1 = Math.Abs(q1.Price - q0.Price), w2 = Math.Abs(q2.Price - q1.Price),
               w3 = Math.Abs(q3.Price - q2.Price), w4 = Math.Abs(q4.Price - q3.Price);
        var rules = new List<RuleCheck>();
        bool r1 = up ? q2.Price > q0.Price : q2.Price < q0.Price;
        rules.Add(new RuleCheck { Name = "Wave 2 holds above wave 1 origin", Pass = r1 });
        bool r2 = w3 >= w1 * 0.95;
        rules.Add(new RuleCheck { Name = "Wave 3 extended (≥ wave 1)", Pass = r2 });
        bool r3 = up ? q4.Price > q1.Price : q4.Price < q1.Price;
        rules.Add(new RuleCheck { Name = "Wave 4 stays clear of wave 1 territory", Pass = r3 });
        double buf = q4.Price * (pct / 100.0) * TurnConfirmFrac;
        bool turning = up ? currentPrice > q4.Price + buf : currentPrice < q4.Price - buf;
        rules.Add(new RuleCheck { Name = "Price turning into wave 5", Pass = turning });
        if (!(r1 && r2 && r3 && turning)) return null;
        double[] g = {
            FibCloseness(Fib(w2, w1), new[]{0.382, 0.5, 0.618}),
            FibCloseness(Fib(w3, w1), new[]{1.618, 2.618, 1.0}),
            FibCloseness(Fib(w4, w3), new[]{0.236, 0.382, 0.5}),
        };
        double ext = Math.Max(w1, 0.618 * w3);
        // The 0.95 tolerance lets a wave 3 slightly SHORTER than wave 1 through. That count is legal
        // only while wave 5 stays shorter than wave 3, so a projection of max(w1, …) = w1 quoted a
        // target that would invalidate its own count. Cap it at wave 3's length — the boundary is
        // still legal, beyond it is not.
        bool capped = w3 < w1 && ext > w3;
        if (capped) ext = w3;
        return new WaveStructure
        {
            Type = "approaching", Direction = up ? "bullish" : "bearish",
            Pivots = q, W1 = w1, W2 = w2, W3 = w3, W4 = w4,
            Rules = rules, FibScore = g.Sum() / g.Length,
            W5Target = up ? q4.Price + ext : q4.Price - ext,
            W5Capped = capped,
        };
    }

    // --- label an A-B-C correction from the last 4 pivots ---
    static WaveStructure? LabelCorrection(IReadOnlyList<Pivot> p)
    {
        if (p.Count < 4) return null;
        var t = p.Skip(p.Count - 4).ToList();
        Pivot a0 = t[0], a = t[1], b = t[2], c = t[3];
        bool down = a0.Type == 'H' && a.Type == 'L' && b.Type == 'H' && c.Type == 'L';
        bool upC = a0.Type == 'L' && a.Type == 'H' && b.Type == 'L' && c.Type == 'H';
        if (!down && !upC) return null;
        double A = Math.Abs(a.Price - a0.Price);
        double B = Math.Abs(b.Price - a.Price);
        double C = Math.Abs(c.Price - b.Price);
        double bRetrace = FibCloseness(Fib(B, A), new[] { 0.5, 0.618, 0.786 });
        double cRel = FibCloseness(Fib(C, A), new[] { 1.0, 1.618, 0.618 });
        return new WaveStructure
        {
            Type = "correction", Direction = down ? "down" : "up",
            Pivots = t, FibScore = (bRetrace + cRel) / 2,
        };
    }

    // ================= THE RECORD OF EACH KIND OF SETUP =================
    // What each KIND of setup did next, measured twice, and shown as it came out: from the scan's last
    // close, did price move one swing threshold in the call's direction before one swing against it,
    // within 40 bars (log-symmetric barriers, so a random walk scores 50%)? The bar to clear is the
    // market's own tendency (Calibration.Base), not 50%. From v1.16.0 to v1.25.0 the first record was
    // also turned into a Strong / Moderate / Low label; the second one, PatternRecord.Long, did not find the
    // edge those labels claimed, so there is no label. Exact port of the JS block above `CALIBRATION`;
    // the counts are measured by `py TW/smoke/engine_study.py --calibrate`, never tuned.
    public static class Calibration
    {
        // Per half: samples ending before 2024 (N1, K1) and from 2024 on (N2, K2).
        public static readonly (int N1, int K1, int N2, int K2) Base = (2747, 1486, 4919, 2678);
        public static readonly Dictionary<string, (int N1, int K1, int N2, int K2)> Setups = new()
        {
            ["abc long"] = (281, 167, 366, 218),
            ["abc short"] = (333, 153, 573, 239),
            ["approaching long"] = (54, 28, 240, 124),
            ["approaching short"] = (48, 21, 67, 30),
            ["complete long"] = (92, 40, 237, 152),
            ["complete short"] = (51, 19, 212, 120),
            ["impulse long"] = (5, 2, 27, 13),
            ["impulse short"] = (5, 5, 24, 10),
            ["wave2 long"] = (213, 106, 406, 220),
            ["wave2 short"] = (216, 109, 309, 166),
        };
    }

    // The setup a call belongs to, from the structure that MADE it (basis) and the stage.
    public static string? SetupKey(string stage, string signal, string basis)
    {
        if (signal != "BUY" && signal != "SELL") return null;
        string kind = stage == "approaching" ? "approaching" : stage == "complete" ? "complete"
                    : basis == "correction" ? "abc" : basis == "wave2" ? "wave2" : "impulse";
        return kind + (signal == "BUY" ? " long" : " short");
    }

    // Wilson score interval (95%) for k successes in n trials — same arithmetic, same order, as the JS.
    static (double Lo, double Hi) Wilson(int k, int n)
    {
        double z = 1.96, p = (double)k / n, d = 1 + z * z / n, c = p + z * z / (2 * n),
               h = z * Math.Sqrt(p * (1 - p) / n + z * z / (4.0 * n * n));
        return ((c - h) / d, (c + h) / d);
    }

    public static Evidence? EvidenceFor(string? key)
    {
        if (key == null) return null;
        if (!Calibration.Setups.TryGetValue(key, out var e) || !(e.N1 + e.N2 > 0))
            return new Evidence { Setup = key, N = 0 };
        var B = Calibration.Base;
        bool lng = key.EndsWith(" long");
        double DirBase(int n, int k) => lng ? (double)k / n : 1 - (double)k / n;   // the market's own rate, this direction
        int n = e.N1 + e.N2, k = e.K1 + e.K2;
        double bas = DirBase(B.N1 + B.N2, B.K1 + B.K2);
        var (lo, hi) = Wilson(k, n);
        // did it beat the market in EACH half, on that half's own base?
        bool held = e.N1 > 0 && e.N2 > 0 && (double)e.K1 / e.N1 > DirBase(B.N1, B.K1) && (double)e.K2 / e.N2 > DirBase(B.N2, B.K2);
        return new Evidence { Setup = key, N = n, Rate = (double)k / n, Base = bas, Lo = lo, Hi = hi, Held = held };
    }

    // --- structure -> trading signal hypothesis ---
    // BUY / SELL / HOLD are the engine's own values, kept because every fixture is pinned to them. The
    // rationale says what wave theory expects next and never what to do about it.
    // `basis` names the structure that MADE the call — "impulse" | "correction" | "wave2" | "none" —
    // so Analyze can score the call by that structure and not by whichever impulse window won.
    static (string signal, string wavePosition, string rationale, string basis)
        SignalFromStructure(WaveStructure? imp, WaveStructure? corr, IReadOnlyList<Pivot> pivots)
    {
        if (imp != null && imp.HardValid)
        {
            var recent = imp.Pivots[^1];
            int pivotsAfter = pivots.Count(pv => pv.I > recent.I);
            bool fresh = pivotsAfter <= 1;
            if (!fresh)
                return ("HOLD",
                    imp.Direction == "bullish" ? "Past 5-wave advance (stale)" : "Past 5-wave decline (stale)",
                    "A valid five-wave structure exists in this window, but price has printed multiple new swings since it ended. The completed impulse is history, so this count says nothing about what comes next.",
                    "impulse");
            if (imp.Direction == "bullish")
                return ("SELL", "End of impulse wave 5 (up)",
                    "In wave theory a completed five-wave advance gives way to an A-B-C correction, so this pattern points down.",
                    "impulse");
            return ("BUY", "End of impulse wave 5 (down)",
                "In wave theory a completed five-wave decline is followed by a corrective rally, so this pattern points up.",
                "impulse");
        }
        if (imp != null && !imp.HardValid && corr != null && corr.FibScore > 0.45)
            return (corr.Direction == "down" ? "BUY" : "SELL",
                corr.Direction == "down" ? "Maturing A-B-C pullback" : "Maturing A-B-C bounce",
                "The three waves of a correction fit their usual proportions. In wave theory the larger trend resumes once a correction is finished.",
                "correction");
        if (pivots.Count >= 3)
        {
            Pivot a = pivots[^3], b = pivots[^2], c = pivots[^1];
            if (a.Type == 'L' && b.Type == 'H' && c.Type == 'L' && c.Price > a.Price)
                return ("BUY", "Completing wave 2 — wave 3 ahead",
                    "Price held above the wave 1 origin on the pullback. In wave theory the next leg is wave 3, usually the longest of the five, so this pattern points up.",
                    "wave2");
            if (a.Type == 'H' && b.Type == 'L' && c.Type == 'H' && c.Price < a.Price)
                return ("SELL", "Completing wave 2 — wave 3 ahead (down)",
                    "The bounce failed below the prior high. In wave theory the next leg is wave 3 down, usually the longest of the five, so this pattern points down.",
                    "wave2");
        }
        return ("HOLD", "No high-confidence count",
            "Price does not fit a clean Elliott structure at this degree, so there is no pattern to read.",
            "none");
    }

    // --- recursive sub-wave analysis (the fractal core) ---
    static List<SubwaveGroup> Subdivide(IReadOnlyList<SeriesPoint> series, IReadOnlyList<Pivot> pivots,
                                        int depth, double basePct, int level = 1)
    {
        var outp = new List<SubwaveGroup>();
        if (depth <= 0 || pivots.Count < 2) return outp;
        double finer = basePct * 0.45;
        for (int k = 1; k < pivots.Count; k++)
        {
            var a = pivots[k - 1]; var b = pivots[k];
            int len = b.I - a.I + 1;
            if (len < 8) continue;
            var slice = new List<SeriesPoint>(len);
            for (int i = a.I; i <= b.I; i++) slice.Add(series[i]);
            var sub = Zigzag(slice, finer);
            if (sub.Count >= 4)
            {
                var abs = sub.Select(s2 => { var c = s2.Clone(); c.I += a.I; return c; }).ToList();
                outp.Add(new SubwaveGroup { ParentFrom = k - 1, ParentTo = k, Pivots = abs, Level = level });
                if (depth > 1) outp.AddRange(Subdivide(series, abs, depth - 1, finer, level + 1));
            }
        }
        return outp;
    }

    // Volatility-normalized reversal threshold. A flat % threshold detects different-degree waves on
    // a calm utility vs a volatile growth name, so a cross-sectional screen compares apples to oranges.
    // Scale the user's threshold by the square root of the series' per-bar volatility (median |%move|)
    // relative to a reference (~1.1%/bar, the demo median), clamped to [0.5x, 2x] so it stays bounded
    // and a flat series can't drive it to zero. Sqrt is IEEE-754 correctly-rounded → JS/C# bit-identical.
    //
    // WHICH bars it is measured on matters as much as how. Over the whole window the median moved
    // with every new bar, so the threshold moved with it and a pivot confirmed yesterday could
    // vanish today. So the volatility is measured over the last VolMonths COMPLETE calendar months
    // before the latest bar's month, and the threshold changes once a month. A month is complete
    // only when the bar before it is in the window too. Undated series, and spans too short to
    // hold VolMinMonths complete months, fall back to the whole window — exactly the JS volWindow.
    const double RefVol = 0.011;
    const int VolMonths = 6, VolMinMonths = 3, VolMinMoves = 60;

    static (int Lo, int Hi)? VolWindow(IReadOnlyList<SeriesPoint> series)
    {
        int n = series.Count;
        string? Mk(int i) { var d = series[i].Date; return d is { Length: >= 7 } ? d.Substring(0, 7) : null; }
        string? cur = Mk(n - 1);
        if (cur == null) return null;
        int hi = n;
        while (hi > 0 && Mk(hi - 1) == cur) hi--;               // [hi, n) is the current month: left out
        int lo = hi, months = 0;
        while (lo > 0 && months < VolMonths)
        {
            string? m = Mk(lo - 1);
            if (m == null) break;
            int s = lo - 1;
            while (s > 0 && Mk(s - 1) == m) s--;                // [s, lo) is month m
            if (s == 0) break;                                  // runs into the window start: may be torn
            lo = s; months++;
        }
        return months >= VolMinMonths && hi - lo - 1 >= VolMinMoves ? (lo, hi) : null;
    }

    static double AdaptiveThreshold(IReadOnlyList<SeriesPoint> series, double pct)
    {
        if (series.Count < 3) return pct;
        var (lo, hi) = VolWindow(series) ?? (0, series.Count);
        var moves = new List<double>(series.Count);
        for (int i = lo + 1; i < hi; i++)
        {
            double pc = series[i - 1].Price;
            if (pc != 0) moves.Add(Math.Abs(series[i].Price / pc - 1));
        }
        if (moves.Count == 0) return pct;
        moves.Sort();
        double medVol = moves[moves.Count / 2];
        double ratio = Math.Min(2, Math.Max(0.5, Math.Sqrt(medVol / RefVol)));
        return pct * ratio;
    }

    public static Analysis Analyze(IReadOnlyList<SeriesPoint> series, double pct = 6, int depth = 1)
    {
        double effPct = AdaptiveThreshold(series, pct);   // per-symbol, volatility-normalized
        var pivots = Zigzag(series, effPct);
        var confirmed = pivots.Where(p => !p.Provisional).ToList();
        var lastC = confirmed.Count > 0 ? confirmed[^1] : null;
        var imp = LabelImpulse(pivots);
        var corr = LabelCorrection(pivots);
        double currentPrice = series[^1].Price;

        var impC = LabelImpulse(confirmed);
        var apprC = LabelApproaching(confirmed, currentPrice, effPct);
        string stage = "other";
        if (impC != null && impC.HardValid && lastC != null && impC.Pivots[5].I == lastC.I) stage = "complete";
        else if (apprC != null && lastC != null && apprC.Pivots[4].I == lastC.I) stage = "approaching";

        // The structure that SET the stage is the one the card shows, trades and scores. `imp` is
        // the best window over ALL pivots and `impC` over CONFIRMED ones; recency is weighted over
        // pivot count and the two lists differ by one, so they can crown different windows — and
        // then a card read "Wave 5 complete" over an older impulse with a stale HOLD. For a
        // `complete` stage, impC is that structure by definition.
        var coreImp = stage == "complete" ? impC : imp;
        var (signal, wavePosition, rationale, basis) = SignalFromStructure(coreImp, corr, pivots);

        if (stage == "approaching")
        {
            bool up = apprC!.Direction == "bullish";
            basis = "approaching";
            // ...unless wave 5 has already carried price through its own objective: the move the
            // setup pointed at has happened and there is no entry left in it. The structure still
            // stands, so the stage stays `approaching`; the call does not.
            bool met = up ? currentPrice >= apprC.W5Target : currentPrice <= apprC.W5Target;
            if (met)
            {
                signal = "HOLD";
                wavePosition = up ? "Wave 5 up under way — target already reached" : "Wave 5 down under way — target already reached";
                rationale = $"Waves 1–4 are in place and the fifth wave has already carried price through its ~{Fmt.Price(apprC.W5Target)} objective. The move this pattern pointed at has happened. What is left to watch for is the end of the fifth wave.";
            }
            else
            {
                signal = up ? "BUY" : "SELL";
                wavePosition = up ? "Waves 1–4 in place — wave 5 up likely ahead" : "Waves 1–4 in place — wave 5 down likely ahead";
                rationale = up
                    ? $"A valid 1-through-4 structure is complete and price has turned up off the wave-4 low. In wave theory a fifth wave toward ~{Fmt.Price(apprC.W5Target)} comes next."
                    : $"A valid 1-through-4 decline is complete and price has turned down off the wave-4 high. In wave theory a fifth wave toward ~{Fmt.Price(apprC.W5Target)} comes next.";
            }
        }

        // Repaint guard: the call is tentative when it hinges on the still-forming (provisional)
        // last pivot — the same signal computed on CONFIRMED pivots only would differ.
        var corrC = LabelCorrection(confirmed);
        var sigStable = SignalFromStructure(impC, corrC, confirmed);
        bool tentative = signal != "HOLD" && stage != "approaching" && sigStable.signal != signal;
        if (tentative) wavePosition += " · unconfirmed";

        // A call is scored by the structure that MADE it. The A-B-C and wave-2 calls used to fall
        // through to the impulse branch whenever any 6-pivot window existed, inheriting the fit of
        // whichever (usually rule-breaking) window scored best, so their fit described a different
        // structure from the one on the card. These are the formulas the engine already applied to
        // those structures when no impulse window existed.
        double conf = 0.25;
        if (stage == "approaching") conf = 0.4 + apprC!.FibScore * 0.4;
        else if (basis == "correction") conf = 0.3 + corr!.FibScore * 0.3;
        else if (basis == "wave2") conf = 0.45;     // a forming wave-2 count — above baseline
        else if (coreImp != null)
        {
            // data-snooping discount: the impulse is the best of `Candidates` valid windows, so the
            // more windows that qualified, the more likely the winner is a lucky fit. Bonferroni-ish:
            // each doubling of candidates costs 0.05 confidence, capped at 0.15. One candidate → no cost.
            double snoop = Math.Min(0.15, 0.05 * Math.Log2(Math.Max(1, coreImp.Candidates)));
            conf = (coreImp.HardValid ? 0.55 : 0.35) + coreImp.FibScore * 0.4 - snoop;
        }
        else if (corr != null) conf = 0.3 + corr.FibScore * 0.3;
        // Any HOLD — a stale impulse, no count, or a setup whose target is already behind it —
        // must not carry setup-grade confidence. (Approaching was exempt only because it never held.)
        if (signal == "HOLD") conf = Math.Min(conf, 0.3);
        conf = Math.Max(0.1, Math.Min(0.95, conf));
        // the measured record of this kind of setup, shown beside the count and feeding nothing
        var evidence = signal == "HOLD" ? null : EvidenceFor(SetupKey(stage, signal, basis));

        var displayStruct = stage == "approaching" ? apprC : coreImp;
        var subwaves = displayStruct != null
            ? Subdivide(series, displayStruct.Pivots, depth, effPct) : new List<SubwaveGroup>();
        string? DateAt(int idx) => idx >= 0 && idx < series.Count ? series[idx].Date : null;
        var chan = Practitioner.Channel(displayStruct);

        return new Analysis
        {
            Pivots = pivots, Impulse = coreImp,
            Approaching = stage == "approaching" ? apprC : null,
            DisplayStruct = displayStruct, Stage = stage, Subwaves = subwaves,
            Signal = signal, Evidence = evidence,
            WavePosition = wavePosition, Rationale = rationale, Tentative = tentative,
            Confidence = conf, CurrentPrice = currentPrice,
            Rules = displayStruct?.Rules ?? new List<RuleCheck>(),
            W5Date = coreImp != null && coreImp.HardValid ? DateAt(coreImp.Pivots[5].I) : null,
            W4Date = stage == "approaching" ? DateAt(apprC!.Pivots[4].I) : null,
            W5TargetOut = stage == "approaching" ? apprC!.W5Target : null,

            // --- practitioner layer (additive; none of it feeds signal / confidence) ---
            Risk = Practitioner.Risk(stage, displayStruct, currentPrice),
            FibLevels = Practitioner.FibPrices(stage, displayStruct),
            Guidelines = Practitioner.Guidelines(displayStruct),
            Momentum = Practitioner.Momentum(series, displayStruct, stage),
            Structure = Practitioner.Structure(stage, displayStruct),
            Channel = chan,
            // Positive-only, for the same reason the risk target is: a trend channel extended
            // far enough to the right crosses zero, and a rail below zero is a line on a chart
            // rather than a price.
            ChannelTarget = (chan != null && stage == "approaching")
                ? ((Func<double, double?>)(t => double.IsFinite(t) && t > 0 ? t : null))(chan.UpperAt(series.Count - 1))
                : null,
            Alt = (coreImp != null && coreImp.Alt != null) ? new AltCount
            {
                Direction = coreImp.Alt.Direction, HardValid = coreImp.Alt.HardValid, FibScore = coreImp.Alt.FibScore,
                Gap = coreImp.AltGap,
                From = DateAt(coreImp.Alt.Pivots[0].I), To = DateAt(coreImp.Alt.Pivots[5].I),
            } : null,
        };
    }

    // synthetic calendar dates ending today, for demo range filtering (withDemoDates)
    public static List<SeriesPoint> WithDemoDates(List<SeriesPoint> series, DateTime? today = null)
    {
        var t0 = (today ?? DateTime.Today);
        var outp = new List<SeriesPoint>(series.Count);
        // ISO dates, invariant — a non-Gregorian ambient calendar would otherwise
        // emit Hijri/Buddhist years here and break every ordinal date comparison
        for (int i = 0; i < series.Count; i++)
            outp.Add(series[i] with
            {
                Date = t0.AddDays(-(series.Count - 1 - i))
                         .ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)
            });
        return outp;
    }
}

// ============================================================
// The practitioner layer — ported from the HTML app v1.15.0.
//
// A count on its own is an opinion. Beside one, an analyst needs four things the
// engine does not produce: where the idea stops being true, what it pays if it
// holds, whether momentum agrees, and what the second-best reading was.
//
// ALL OF IT IS ADDITIVE, AND THAT IS LOAD-BEARING. Nothing here feeds signal,
// confidence, stage or the rule checks, and nothing here is allowed to
// change W5Target. That is what keeps the two apps in analytical agreement and the
// pinned fixture sets passing without being re-captured.
//
// It lives in Core.cs on purpose: Smoke.csproj compiles Core.cs and nothing else,
// so logic parked in a UI file is logic no test can reach.
// ============================================================

public class MomentumRead
{
    public double Rsi3, Rsi5;
    public string At = "";
    public bool PriceExtends;
    public bool Diverging;
}

public class RiskRead
{
    public bool TradeUp;
    public double Stop;
    public string StopLabel = "";
    public double? Invalid;                  // null on the `complete` branch, deliberately
    public string? InvalidLabel;
    public double? Target;                   // null when withheld — see BelowZero
    public string TargetLabel = "";
    public bool Live;
    public double RiskPct, RewardPct;
    public double? Rr;                       // non-null only when Live
    public bool BelowZero;                   // the projection ran out of road
    public double? Projected;                // what it projected, for the withheld reason
}

public class FibPrice
{
    public string Name = "";
    public double Price;
    public string Note = "";
}

public class Guideline
{
    public string Name = "";
    public bool Pass;
    public string Note = "";
}

public class StructureRead
{
    public string? Extended;                 // "1" | "3" | "5" | null
    public bool Truncated;
}

public class ChannelRead
{
    public int I2;
    public double P2, Slope, Off;
    public double BaseAt(int i) => P2 + Slope * (i - I2);
    public double UpperAt(int i) => BaseAt(i) + Off;
}

public static class Practitioner
{
    static double Fib(double a, double b) => b == 0 ? 0 : a / b;
    static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;

    // Wilder's RSI. Null below the seed period, exactly as the JS returns nulls there.
    public static double?[] RsiSeries(IReadOnlyList<SeriesPoint> series, int period = 14)
    {
        int n = series.Count;
        var outp = new double?[n];
        if (n < period + 1) return outp;
        double ag = 0, al = 0;
        for (int i = 1; i <= period; i++)
        {
            double d = series[i].Price - series[i - 1].Price;
            if (d >= 0) ag += d; else al -= d;
        }
        ag /= period; al /= period;
        outp[period] = al == 0 ? 100 : 100 - 100 / (1 + ag / al);
        for (int i = period + 1; i < n; i++)
        {
            double d = series[i].Price - series[i - 1].Price;
            ag = (ag * (period - 1) + Math.Max(0, d)) / period;
            al = (al * (period - 1) + Math.Max(0, -d)) / period;
            outp[i] = al == 0 ? 100 : 100 - 100 / (1 + ag / al);
        }
        return outp;
    }

    // Momentum divergence between wave 3 and wave 5 — the oldest confirmation in the
    // practice. A fifth wave that makes a new extreme on weaker momentum than the third
    // is the textbook exhaustion signature; one that carries momentum with it is not done.
    public static MomentumRead? Momentum(IReadOnlyList<SeriesPoint> series, WaveStructure? st, string stage)
    {
        if (st == null || st.Pivots.Count < 4) return null;
        var rsi = RsiSeries(series);
        bool up = st.Direction == "bullish";
        int i3 = st.Pivots[3].I;
        int? i5 = stage == "approaching"
            ? series.Count - 1
            : (st.Pivots.Count > 5 ? st.Pivots[5].I : (int?)null);
        if (i5 == null) return null;
        if (i3 < 0 || i3 >= rsi.Length || i5.Value < 0 || i5.Value >= rsi.Length) return null;
        double? r3 = rsi[i3], r5 = rsi[i5.Value];
        if (r3 == null || r5 == null) return null;
        double p3 = series[i3].Price, p5 = series[i5.Value].Price;
        bool priceExtends = up ? p5 > p3 : p5 < p3;
        bool momentumFades = up ? r5 < r3 : r5 > r3;
        return new MomentumRead
        {
            Rsi3 = r3.Value, Rsi5 = r5.Value,
            At = stage == "approaching" ? "the current price" : "the wave-5 extreme",
            PriceExtends = priceExtends,
            Diverging = priceExtends && momentumFades,
        };
    }

    // Where the idea is wrong, and what it pays if it isn't.
    // Two different levels, deliberately: the THESIS stop (this particular setup failed)
    // and the RULE invalidation (the count itself is illegal past here). Conflating them
    // is how an analyst talks themselves out of a stop.
    public static RiskRead? Risk(string stage, WaveStructure? st, double currentPrice)
    {
        if (st == null || st.Pivots.Count == 0) return null;
        var pv = st.Pivots;
        bool up = st.Direction == "bullish";
        double stop, target;
        string stopLabel, targetLabel;
        double? invalid = null; string? invalidLabel = null;
        bool tradeUp;
        if (stage == "approaching")
        {
            if (pv.Count < 5) return null;
            tradeUp = up;
            stop = pv[4].Price;
            stopLabel = "the wave-4 pivot — past it, the turn into wave 5 never happened";
            invalid = pv[1].Price;
            invalidLabel = "wave-1 territory — a fourth wave may not enter it, so the count dies here";
            target = st.W5Target;
            targetLabel = st.W5Capped
                ? "projected fifth-wave objective, capped at wave 3's length — wave 3 is shorter than wave 1, so wave 5 must be shorter still"
                : "projected fifth-wave objective";
        }
        else if (stage == "complete")
        {
            if (pv.Count < 6) return null;
            tradeUp = !up;                               // the call is the reversal, not the impulse
            stop = pv[5].Price;
            stopLabel = "the wave-5 extreme — past it the fifth is still extending, not finished";
            target = pv[4].Price;
            targetLabel = "wave-4 territory — where corrections of one larger degree usually end";
        }
        else return null;
        if (!double.IsFinite(target)) return null;

        // A projected price at or below zero is the model running out of road, not a target.
        // Fibonacci projects a fifth wave as a DISTANCE beyond wave 4, and on a name already
        // most of the way to zero that distance exceeds the price itself. Found by
        // yahoo_soak.py on real BBAI tape: a bearish count off $11.10 with price at $1.74
        // projected a wave-5 objective of −$2.03, reported as a LIVE setup paying 3.77 to 1,
        // which the risk/reward sort would then have ranked first in the whole scan.
        //
        // The levels that ARE real (the stop and the rule invalidation, both pivot prices
        // that actually traded) are still reported; the target is withheld WITH A REASON.
        // Not clamped to a cent — a floor would be an invented target, which is the exact
        // failure this layer exists to avoid. Deliberately not fixed in W5Target, which is
        // engine output both fixture sets are pinned to.
        //
        // Written as !(x > 0) and not (x <= 0) on purpose: that form withholds correctly on
        // null, NaN, zero and negative alike, in C# and in JavaScript. `(double?)null <= 0`
        // is false in C# and true in JS — the negated-greater-than form has no such seam.
        if (!(target > 0) || !(stop > 0))
        {
            return new RiskRead
            {
                TradeUp = tradeUp, Stop = stop, StopLabel = stopLabel,
                Invalid = invalid, InvalidLabel = invalidLabel,
                Target = null, TargetLabel = targetLabel,
                Live = false, RiskPct = 0, RewardPct = 0, Rr = null,
                BelowZero = true, Projected = target,
            };
        }
        double risk = Math.Abs(currentPrice - stop), reward = Math.Abs(target - currentPrice);
        bool live = tradeUp ? (currentPrice > stop && target > currentPrice)
                            : (currentPrice < stop && target < currentPrice);
        return new RiskRead
        {
            TradeUp = tradeUp, Stop = stop, StopLabel = stopLabel,
            Invalid = invalid, InvalidLabel = invalidLabel,
            Target = target, TargetLabel = targetLabel, Live = live,
            RiskPct = currentPrice != 0 ? risk / currentPrice : 0,
            RewardPct = currentPrice != 0 ? reward / currentPrice : 0,
            Rr = (live && risk > 1e-9) ? reward / risk : null,
        };
    }

    // Fibonacci as PRICES, not ratios. "Wave 5 = 0.618 × wave 3" is a fact about the past;
    // "$214.80" is something you can put an order at.
    public static List<FibPrice> FibPrices(string stage, WaveStructure? st)
    {
        var outp = new List<(string Name, double Price, string Note)>();
        if (st == null || st.Pivots.Count == 0) return new List<FibPrice>();
        var pv = st.Pivots;
        double sgn = st.Direction == "bullish" ? 1 : -1;
        if (stage == "approaching")
        {
            if (pv.Count < 5) return new List<FibPrice>();
            double bas = pv[4].Price, net = Math.Abs(pv[3].Price - pv[0].Price);
            outp.Add(("Wave 5 = wave 1 (equality)", bas + sgn * st.W1, "the default when wave 3 extended"));
            outp.Add(("Wave 5 = 0.618 × wave 3", bas + sgn * 0.618 * st.W3, ""));
            outp.Add(("Wave 5 = 1.000 × wave 3", bas + sgn * st.W3, "wave 3 was not the extended one"));
            outp.Add(("Wave 5 = 1.618 × wave 1", bas + sgn * 1.618 * st.W1, "a fifth-wave extension"));
            outp.Add(("0.618 × waves 1–3, off wave 4", bas + sgn * 0.618 * net, "the whole-move projection"));
            // When wave 3 came out shorter than wave 1, wave 5 must stay shorter than wave 3 or the
            // count breaks the one rule it cannot — so a projection past wave 3's length is where
            // this count dies, not a level. Same cap the engine's W5Target honours.
            if (st.W3 < st.W1)
                outp.RemoveAll(t => Math.Abs(t.Price - bas) > st.W3 * (1 + 1e-9));
        }
        else if (st.HasW5)
        {
            double end = pv[5].Price, span = end - pv[0].Price;
            var levels = new (double F, string Note)[]
            {
                (0.236, ""), (0.382, "typical wave-A end"), (0.5, ""),
                (0.618, "typical wave-C end"), (0.786, "deep — count at risk"),
            };
            foreach (var (f, note) in levels)
                outp.Add(($"{(f * 100).ToString("0.0", Inv)}% retracement of waves 1–5", end - span * f, note));
            outp.Add(("Wave-4 territory", pv[4].Price, "the usual floor of a correction"));
        }
        // p > 0 for the same reason the risk read refuses a target below zero: a projection
        // under a zero floor is not a level anybody can work with. On the BBAI window that
        // found this, ALL FIVE fifth-wave projections were negative, so the table would have
        // been five impossible prices presented as orders. Dropping them can empty the list,
        // which the UI says plainly rather than blaming a missing impulse.
        return outp.Where(t => double.IsFinite(t.Price) && t.Price > 0)
                   .Select(t => new FibPrice { Name = t.Name, Price = t.Price, Note = t.Note })
                   .ToList();
    }

    // The guidelines — Elliott's tendencies, kept strictly apart from the three hard RULES.
    // A count that misses guidelines is still legal; a count that misses a rule is not one.
    public static List<Guideline> Guidelines(WaveStructure? st)
    {
        var g = new List<Guideline>();
        if (st == null || st.Pivots.Count == 0) return g;
        double r2 = Fib(st.W2, st.W1), r4 = Fib(st.W4, st.W3);
        double? w5 = st.HasW5 ? st.W5 : (double?)null;
        g.Add(new Guideline
        {
            Name = "Alternation — waves 2 and 4 differ in character",
            Pass = Math.Abs(r2 - r4) >= 0.2,
            Note = $"2 retraced {(r2 * 100).ToString("0", Inv)}% of wave 1 · 4 retraced {(r4 * 100).ToString("0", Inv)}% of wave 3",
        });
        g.Add(new Guideline
        {
            Name = "Wave 3 is the longest impulse",
            Pass = w5 == null ? st.W3 > st.W1 : (st.W3 > st.W1 && st.W3 > w5.Value),
            Note = "the third wave is the extended one in most impulses",
        });
        g.Add(new Guideline
        {
            Name = "Wave 2 retraces 0.5–0.618 of wave 1",
            Pass = r2 >= 0.45 && r2 <= 0.70,
            Note = $"observed {r2.ToString("0.000", Inv)}",
        });
        g.Add(new Guideline
        {
            Name = "Wave 4 retraces ~0.382 of wave 3",
            Pass = r4 >= 0.20 && r4 <= 0.50,
            Note = $"observed {r4.ToString("0.000", Inv)}",
        });
        if (w5 != null && st.W3 >= st.W1 * 1.618)
        {
            double ratio = Fib(w5.Value, st.W1);
            g.Add(new Guideline
            {
                Name = "Waves 1 and 5 tend to equality when 3 extends",
                Pass = Math.Abs(ratio - 1) <= 0.25,
                Note = $"wave 5 ÷ wave 1 = {ratio.ToString("0.000", Inv)}",
            });
        }
        return g;
    }

    // Two structural facts a count is judged on that the rule checks don't cover.
    public static StructureRead? Structure(string stage, WaveStructure? st)
    {
        if (st == null || st.Pivots.Count == 0) return null;
        bool up = st.Direction == "bullish";
        string? extended = null;
        if (st.HasW5)
        {
            // OrderByDescending is stable, matching the JS sort's behaviour on ties.
            var legs = new[] { ("1", st.W1), ("3", st.W3), ("5", st.W5) }
                       .OrderByDescending(l => l.Item2).ToList();
            if (legs[0].Item2 >= legs[1].Item2 * 1.618) extended = legs[0].Item1;
        }
        else if (st.W3 >= st.W1 * 1.618) extended = "3";
        bool truncated = stage == "complete" && st.Pivots.Count >= 6
            && (up ? st.Pivots[5].Price <= st.Pivots[3].Price
                   : st.Pivots[5].Price >= st.Pivots[3].Price);
        return new StructureRead { Extended = extended, Truncated = truncated };
    }

    // Elliott's trend channel: a base line through the wave-2 and wave-4 pivots, a parallel
    // through wave 3. Where the fifth wave meets the parallel is the oldest wave-5 target
    // there is — older than the Fibonacci projections and independent of them, which is
    // exactly why it is worth carrying both.
    public static ChannelRead? Channel(WaveStructure? st)
    {
        if (st == null || st.Pivots.Count < 5) return null;
        var q2 = st.Pivots[2]; var q3 = st.Pivots[3]; var q4 = st.Pivots[4];
        int di = q4.I - q2.I; if (di == 0) di = 1;
        double slope = (q4.Price - q2.Price) / di;
        double bas = q2.Price + slope * (q3.I - q2.I);
        return new ChannelRead { I2 = q2.I, P2 = q2.Price, Slope = slope, Off = q3.Price - bas };
    }
}


// ============================================================
// Tape checks (since v1.18.0). Facts about the DATA, never inputs to the count: Analyze() does not
// read them, so they cannot move a fixture or the calibration table. They decide card badges and
// two filters. An exact port of the JS `tapeCheck`, pinned to it by tape_fixtures.json.
// The jump rule was measured before it was written, on the pinned tape (40 symbols, 50,094 day
// pairs, split-adjusted). A close-to-close move of x1.4 either way (+40% or -28.6%) flags 16 of
// those days, all in AMC, BBAI and GME. Planted back into the same tape as UNADJUSTED splits, it
// catches 99.9% of them from 3:2 to 1:50, and 97.6% when the split day also falls 30%. It flags
// and never "fixes": a halving is a 2-for-1 split or a halving, and only the data source knows.
// ============================================================
public sealed record TapeJump(int I, string? Date, double Ratio, string? Split);

public sealed class TapeCheck
{
    public List<TapeJump> Jumps { get; } = new();
    public double? DollarVol { get; set; }     // median close x volume, last Tape.Days sessions with a volume
    public int ZeroVol { get; set; }           // of those, sessions that traded no shares
    public int VolDays { get; set; }           // sessions that reported a volume at all
    public string? LastDate { get; set; }
    public double? LastPrice { get; set; }
    public bool Thin { get; set; }
    public bool Penny { get; set; }
}

public static class Tape
{
    public const double Jump = 1.4;            // one-day close-to-close ratio, either way
    public const int Days = 20;                // sessions in the liquidity read
    public const double ThinBelow = 250000;    // a median dollar volume under this reads as thin
    public const double PennyBelow = 5;        // the SEC's penny-stock line
    static readonly double[] SplitFactors = { 1.5, 2, 3, 4, 5, 8, 10, 15, 20, 25, 30, 40, 50 };

    /// <summary>The standard split that would explain a move by itself, if one is within 15%:
    /// "10:1" is a 10-for-1 split (the price falls), "1:10" a 1-for-10 reverse split (it rises),
    /// "3:2" the odd one. There is no "2:3": a 2-for-3 reverse split is so rare that naming it would
    /// only mislabel a real +40% to +72% day.</summary>
    public static string? SplitShape(double ratio)
    {
        double x = Math.Abs(Math.Log(ratio));
        double best = 0, gap = double.PositiveInfinity;
        foreach (var f in SplitFactors) { double d = Math.Abs(x - Math.Log(f)); if (d < gap) { gap = d; best = f; } }
        if (!(gap <= Math.Log(1.15))) return null;
        if (best == 1.5) return ratio < 1 ? "3:2" : null;
        string n = best.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return ratio < 1 ? n + ":1" : "1:" + n;
    }

    public static TapeCheck Check(IReadOnlyList<SeriesPoint>? series)
    {
        var t = new TapeCheck();
        int n = series?.Count ?? 0;
        if (series == null || n == 0) return t;
        for (int i = 1; i < n; i++)
        {
            double a = series[i - 1].Price, b = series[i].Price;
            if (!(a > 0 && b > 0)) continue;
            double r = b / a;
            if (r >= Jump || r <= 1 / Jump)
                t.Jumps.Add(new TapeJump(i, string.IsNullOrEmpty(series[i].Date) ? null : series[i].Date, r, SplitShape(r)));
        }
        var dv = new List<double>();
        for (int i = Math.Max(0, n - Days); i < n; i++)
        {
            var p = series[i];
            if (!double.IsFinite(p.V) || p.V < 0 || !(p.Price > 0)) continue;
            dv.Add(p.Price * p.V);
            if (p.V == 0) t.ZeroVol++;
        }
        dv.Sort();
        int m = dv.Count >> 1;
        t.DollarVol = dv.Count == 0 ? null : dv.Count % 2 == 1 ? dv[m] : (dv[m - 1] + dv[m]) / 2;
        t.VolDays = dv.Count;
        t.LastDate = string.IsNullOrEmpty(series[n - 1].Date) ? null : series[n - 1].Date;
        t.LastPrice = series[n - 1].Price;
        t.Thin = t.DollarVol != null && (t.DollarVol < ThinBelow || t.ZeroVol > 0);
        t.Penny = t.LastPrice is > 0 and < PennyBelow;
        return t;
    }
}

/// <summary>The tape checks in words: the JS `pctMove`, `fmtDollars`, `splitName` and
/// `SRC_ADJUSTED`, so the two apps say the same thing. Here rather than in a UI file so the suite
/// can pin the strings.</summary>
public static class TapeWords
{
    static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;
    public static string PctMove(double r) => (r >= 1 ? "+" : "−") + Fmt.ToFixed(Math.Abs((r - 1) * 100), 0) + "%";
    public static string Dollars(double v) => "$" + (
        v >= 999.95e6 ? Fmt.ToFixed(v / 1e9, 1) + "B"
        : v >= 999.5e3 ? Fmt.ToFixed(v / 1e6, 1) + "M"
        : v >= 999.5 ? Math.Round(v / 1e3, MidpointRounding.AwayFromZero).ToString(Inv) + "k"
        : Math.Round(v, MidpointRounding.AwayFromZero).ToString(Inv));
    public static string SplitName(string code)
    {
        var p = code.Split(':');
        int a = int.Parse(p[0], Inv), b = int.Parse(p[1], Inv);
        return a > b ? $"{a}-for-{b} split" : $"{a}-for-{b} reverse split";
    }
    /// <summary>true = split-adjusted, false = not, null = synthetic (Demo).</summary>
    public static bool? Adjusted(string src) => src switch
    {
        "twelvedata" or "massive" or "fmp" or "finnhub" => true,
        "alphavantage" => false,
        _ => null,
    };
}

// ============================================================
// What changed since your last scan (since v1.20.0). engine_study's repaint finding: under a rolling
// window, 5-6% of confirmed pivots still move when one more bar arrives, and no engine change ends
// it, because the window's start moves every day. The cure is to say when it happened. A scan records
// each symbol's call; the next scan of the same symbol, source and settings compares. The JS
// `scanRecord` / `scanDelta`, word for word, pinned by tape_fixtures.json.
// ============================================================
public sealed class ScanRecord
{
    public string? D { get; set; }                 // the last bar's date when it was recorded
    public string Stage { get; set; } = "other";
    public string Signal { get; set; } = "HOLD";
    public string Pos { get; set; } = "";          // the wave position, for the words only
    public List<string> Piv { get; set; } = new(); // the count's pivots by date ("#k" = k bars before the end, undated)
    public string? At { get; set; }                // the local date of the scan that wrote it (storage only)
}

public sealed record ScanDelta(string Kind, string Text);

public static class ScanMemory
{
    public static ScanRecord Record(Analysis a, IReadOnlyList<SeriesPoint> series)
    {
        int n = series.Count;
        string? DateAt(int i) => i >= 0 && i < n && !string.IsNullOrEmpty(series[i].Date) ? series[i].Date : null;
        return new ScanRecord
        {
            D = n > 0 ? DateAt(n - 1) : null, Stage = a.Stage, Signal = a.Signal, Pos = a.WavePosition,
            // the count's identity is its pivots by DATE: a rolling window shifts every index daily
            Piv = a.DisplayStruct?.Pivots
                .Select(p => DateAt(p.I) ?? "#" + (n - 1 - p.I).ToString(System.Globalization.CultureInfo.InvariantCulture))
                .ToList() ?? new List<string>(),
        };
    }

    public static ScanDelta? Delta(ScanRecord? prev, ScanRecord? cur)
    {
        if (prev == null || cur == null) return null;
        if (prev.Stage != cur.Stage || prev.Signal != cur.Signal)
            return new ScanDelta("call", $"was “{prev.Pos} · {PatternRecord.Word(prev.Signal)}”, now “{cur.Pos} · {PatternRecord.Word(cur.Signal)}”");
        if (string.Join("|", prev.Piv ?? new List<string>()) != string.Join("|", cur.Piv ?? new List<string>()))
            return new ScanDelta("redrawn", "same call, but the count was redrawn: its pivots moved");
        return null;
    }
}


/// <summary>A live price against the count's own levels (since v1.22.0): the JS `quoteRead`, word for
/// word. A card's stop, target and invalidation were read off the last daily close; a live quote can
/// already be past one of them. Practitioner output: it never feeds the analysis. The invalidation is
/// tested first because it is the furthest level and the gravest news.</summary>
public sealed record QuoteReading(string State, string Text);

public static class LiveQuote
{
    public static QuoteReading? Read(RiskRead? k, double price)
    {
        if (k == null || !(price > 0)) return null;
        bool up = k.TradeUp;
        if (k.Invalid is double inv && (up ? price <= inv : price >= inv))
            return new QuoteReading("invalid", "past the invalidation level, so by the rules this count is broken");
        if (up ? price <= k.Stop : price >= k.Stop) return new QuoteReading("stopped", "past the stop");
        if (k.Target is double tgt && (up ? price >= tgt : price <= tgt)) return new QuoteReading("target", "at or past the target");
        return new QuoteReading("between", "between the stop and the target");
    }
}

// ============================================================
// What the app says about a kind of pattern (since v1.26.0): the word for the way it points, both test
// records in full, and the 200-day trend as background. The JS block after `CALIBRATION`, function for
// function and word for word, pinned by record_fixtures.json. None of it feeds the analysis.
// ============================================================
public sealed record LongRecord(int N, double Right, double Market, double Diff, double Lo, double Hi, string Found);

public sealed record TrendRead(int Have, double? Last, double? Avg, double? Gap, bool? Up);

public static class PatternRecord
{
    // The same test as Engine.Calibration on 466 large US stocks, 1990 to 2015, 459,015 samples, none of
    // them used to build the engine. Copied from TW/signal-test/results/panel-a.json, and RecordSuite
    // fails when the two differ. What each `Found` means is written beside the JS LONG_RECORD.
    public static readonly Dictionary<string, LongRecord> Long = new()
    {
        ["abc long"] = new(35438, 57.3, 56.7, 0.6, -0.7, 1.9, "none"),
        ["abc short"] = new(72078, 41.8, 43.2, -1.4, -2.6, -0.1, "below"),
        ["approaching long"] = new(21897, 55.6, 56.7, -1.1, -3.0, 0.8, "none"),
        ["approaching short"] = new(5151, 41.6, 43.2, -1.5, -5.3, 2.2, "none"),
        ["complete long"] = new(10954, 52.9, 56.7, -3.9, -7.0, -0.8, "worse"),
        ["complete short"] = new(18357, 41.9, 43.2, -1.3, -3.4, 0.9, "none"),
        ["impulse long"] = new(704, 58.7, 56.7, 1.9, -3.3, 7.1, "repeat"),
        ["impulse short"] = new(2713, 42.1, 43.2, -1.1, -5.0, 2.9, "none"),
        ["wave2 long"] = new(36651, 59.0, 56.7, 2.3, 1.0, 3.6, "costs"),
        ["wave2 short"] = new(31593, 43.2, 43.2, 0.0, -1.6, 1.6, "none"),
    };

    static readonly Dictionary<string, string> Names = new()
    {
        ["approaching long"] = "bullish counts approaching wave 5", ["approaching short"] = "bearish counts approaching wave 5",
        ["complete long"] = "finished five-wave declines", ["complete short"] = "finished five-wave advances",
        ["impulse long"] = "unconfirmed ends of a five-wave decline", ["impulse short"] = "unconfirmed ends of a five-wave advance",
        ["wave2 long"] = "bullish wave-2 pullbacks", ["wave2 short"] = "bearish wave-2 bounces",
        ["abc long"] = "A-B-C pullbacks", ["abc short"] = "A-B-C bounces",
    };

    public static string Word(string signal) => signal == "BUY" ? "Bullish" : signal == "SELL" ? "Bearish" : "No setup";

    public static string Pct(double x) => Fmt.ToFixed(x * 100, 1) + "%";
    static string Signed(double x) => (x < 0 ? "\u2212" : "+") + Fmt.ToFixed(Math.Abs(x), 1);

    /// <summary>The card's few words for what the longer test found.</summary>
    public static string Found(string key) => Long[key].Found switch
    {
        "worse" => "Worse than the market",
        "costs" => "No edge after costs",
        "repeat" => "No lasting edge",
        _ => "No edge found",
    };

    public static string Recent(Evidence ev)
    {
        string name = Names[ev.Setup], cap = char.ToUpperInvariant(name[0]) + name[1..];
        if (ev.N == 0) return $"2021 to 2026: {cap} never came up in the 40 US stocks tested.";
        return $"2021 to 2026: {cap} moved one swing the way they point before one swing against it {Pct(ev.Rate!.Value)} of the time " +
               $"(95% range {Pct(ev.Lo!.Value)} to {Pct(ev.Hi!.Value)}, {ev.N} setups on 40 US stocks). The market did that by itself {Pct(ev.Base!.Value)} of the time." +
               (ev.N < 100 ? " That is too few setups to say anything." : "");
    }

    public static string LongText(string key)
    {
        var r = Long[key];
        string verdict = r.Found switch
        {
            "worse" => "These did worse than the market.",
            "below" => "These did slightly worse than the market, so no edge was found.",
            "costs" => "They were right a little more often, but the gain per trade was smaller than a 0.2% trading cost, so no edge was left.",
            "repeat" => "That could be luck. Their gain over 40 days looked large here, so they were tested again on newer US prices and in " +
                        "three other markets. There it shrank to 0.9% a trade (95% range \u22120.7% to +2.6%), which could be luck too.",
            _ => "That could be luck, so no edge was found.",
        };
        return $"1990 to 2015: The same test on {Momentum.Group(r.N)} setups in 466 large US stocks gave {Fmt.ToFixed(r.Right, 1)}%, and the market {Fmt.ToFixed(r.Market, 1)}%. " +
               $"The difference is {(r.Diff == 0 ? "0.0" : Signed(r.Diff))} points (95% range {Signed(r.Lo)} to {Signed(r.Hi)}). {verdict}";
    }

    public const string Limits = "Every stock in both tests survived to the end of it, so companies that failed are missing. Both used the default wave degree. " +
                                 "The fit score says how clean the pattern is. It does not predict the outcome.";

    // The 200-day trend: a sentence in the detail view and a CSV column, with no filter, no sort and no
    // colour, because keeping only the calls that agreed with it was tested and showed no edge.
    public const int TrendNeed = 200;

    public static TrendRead Trend(IReadOnlyList<double> closes)
    {
        int n = closes.Count;
        double? last = n > 0 ? closes[n - 1] : null;
        if (n < TrendNeed) return new(n, last, null, null, null);
        double sum = 0;
        for (int i = n - TrendNeed; i < n; i++) sum += closes[i];
        double avg = sum / TrendNeed;
        if (!(avg > 0)) return new(n, last, null, null, null);
        return new(n, last, avg, last!.Value / avg - 1, last.Value > avg);
    }

    public static string TrendSentence(TrendRead t, bool unadjusted)
    {
        if (unadjusted) return "This source does not adjust its prices for splits, so a 200-day average read from them could be wrong.";
        if (t.Avg == null) return $"The 200-day trend needs {TrendNeed} closes, and there are {t.Have} here.";
        bool up = t.Up == true;
        return $"The last close, {Fmt.Price(t.Last!.Value)}, is {Fmt.ToFixed(Math.Abs(t.Gap!.Value * 100), 1)}% {(up ? "above" : "below")} the average of the last 200 closes, " +
               $"{Fmt.Price(t.Avg.Value)}, so the longer trend is {(up ? "up" : "down")}. " +
               "This is background only. In the 1990 to 2015 test, six kinds of wave pattern were also tried only when they agreed with this trend, and none showed an edge.";
    }
}

// ============================================================
// Momentum (since v1.25.0): which stocks have been leading, beside the count's reading of where one
// stands. The JS momentum block, function for function and word for word, pinned by
// momentum_fixtures.json. The measure is the standard one: the price change from 252 to 21 trading
// days ago, so the latest month is left out, because it often partly reverses. Price only.
//
// Kept apart from the count on purpose. Engine.Analyze never sees any of it, so it cannot move a
// signal, a fit, a stage, a fixture or the calibration, and there is no combined score.
// (Practitioner.Momentum is the older RSI reading of wave 5 against wave 3. The UI calls it RSI now;
// the field keeps its name because the practitioner fixtures do.)
// ============================================================
public sealed record YearMove(int Have, double? Ret, double? Last);

/// <summary>What one stock's prices, or the market list, say about its year: the JS `momentumFor`.</summary>
public sealed class MomentumFacts
{
    public int Have;
    public double? Ret, Last;
    public bool Unadjusted;              // the source does not adjust for splits, so its year is not read
    public bool Past;                    // the prices were asked to end on a past date
    public string? AsOf;                 // the last bar's date, or the market list's session
    public bool Listed;                  // read off the market list, not off the stock's own bars
    public List<SeriesPoint>? Bars;      // the 253 bars the reading came from, for the chart
}

/// <summary>A list to rank against: today's US market, or Demo's made-up one.</summary>
public sealed record MarketRef(double[] Returns, string? Session, bool Demo);

public sealed class MomentumView
{
    public int Have, N;
    public double? Ret, Last;
    public bool Past;
    public string? AsOf, Session, Scope, Why;
    public int? Rank, Fifth;
}

public static class Momentum
{
    public const int Need = 253, Skip = 21, Min = 20, Top = 1000;
    public const double Floor = 5;
    public static readonly string[] Fifths = { "Bottom fifth", "Second-lowest fifth", "Middle fifth", "Second-highest fifth", "Top fifth" };
    static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;

    public static YearMove Of(IReadOnlyList<double> closes)
    {
        int n = closes.Count;
        if (n < Need) return new YearMove(n, null, null);
        double a = closes[n - Need], b = closes[n - 1 - Skip], c = closes[n - 1];
        if (!(a > 0 && b > 0 && c > 0)) return new YearMove(n, null, null);
        return new YearMove(n, b / a - 1, c / b - 1);
    }

    /// <summary>"Ahead of N% of the list", rounded down so it never claims more than it has.</summary>
    public static int Rank(double ret, IReadOnlyCollection<double> list)
    {
        int below = 0;
        foreach (double x in list) if (x < ret) below++;
        return Math.Min(99, 100 * below / list.Count);
    }

    public static int Fifth(int rank) => Math.Min(4, rank / 20);

    /// <summary>One stock's reading beside the list it is ranked against. A rank against the market
    /// needs today's list; with no list it falls back to the scan, and a scan under Min stocks is not
    /// ranked at all. Why says what is missing when there is no rank.</summary>
    public static MomentumView View(MomentumFacts? m, bool againstMarket, MarketRef? market, IReadOnlyCollection<double>? pool, bool busy)
    {
        var v = new MomentumView
        {
            Have = m?.Have ?? 0, Ret = m?.Ret, Last = m?.Last, Past = m?.Past ?? false,
            AsOf = string.IsNullOrEmpty(m?.AsOf) ? null : m!.AsOf,
        };
        if (m?.Ret is not double ret) { v.Why = m is { Unadjusted: true } ? "unadjusted" : "short"; return v; }
        IReadOnlyCollection<double> list;
        if (againstMarket && market != null)
        {
            if (v.Past) { v.Why = "past"; return v; }
            list = market.Returns; v.Scope = market.Demo ? "demo" : "market"; v.Session = market.Session;
        }
        else
        {
            if (pool == null) { v.Why = "nolist"; return v; }
            if (busy) { v.Why = "busy"; return v; }
            list = pool; v.Scope = "scan";
        }
        v.N = list.Count;
        if (v.N < Min) { v.Why = "few"; return v; }
        v.Rank = Rank(ret, list);
        v.Fifth = Fifth(v.Rank.Value);
        return v;
    }

    /// <summary>The filter chips' four bands: top, middle, bottom, none.</summary>
    public static string Band(MomentumView v) => v.Rank == null ? "none" : v.Fifth == 4 ? "top" : v.Fifth == 0 ? "bottom" : "middle";

    public static string Pct(double x, int digits = 0) => (x >= 0 ? "+" : "\u2212") + Fmt.ToFixed(Math.Abs(x * 100), digits) + "%";
    public static string Group(int n) => n.ToString("N0", Inv);

    /// <summary>The card's few words in place of a rank.</summary>
    public static string Note(MomentumView v) => v.Why switch
    {
        "short" => $"needs {Need} days, has {v.Have}",
        "unadjusted" => "prices not split-adjusted",
        "past" => "no rank, past date",
        "nolist" => "no rank, no market list",
        "busy" => "ranked when the scan ends",
        "few" => "no rank, list too short",
        _ => "",
    };

    public static string Against(MomentumView v) => v.Scope switch
    {
        "market" => "US market" + (v.Session != null ? ", " + v.Session : ""),
        "demo" => "Demo\u2019s made-up market",
        "scan" => $"This scan, {v.N} stocks",
        _ => "Nothing yet",
    };

    /// <summary>The detail view's sentence.</summary>
    public static string Sentence(MomentumView v)
    {
        if (v.Ret is not double ret)
            return v.Why == "unadjusted"
                ? "This source does not adjust its prices for splits, so a year\u2019s change read from them could be wrong. With a saved Massive key, a scan builds the market list, and any stock on it gets its momentum from there."
                : $"Momentum needs {Need} days of prices and there are {v.Have} here. A new listing gets its reading once it has traded that long.";
        string how = $"{(ret >= 0 ? "Up" : "Down")} {Fmt.ToFixed(Math.Abs(ret * 100), 0)}% " +
            (v.Past && v.AsOf != null ? $"over the year to {v.AsOf}, leaving out its latest month." : "over the past year, leaving out the latest month.");
        if (v.Rank is int rank)
            return $"{how} That is ahead of {rank}% of " + v.Scope switch
            {
                "market" => $"the {Group(v.N)} most-traded US stocks.",
                "demo" => $"the {Group(v.N)} stocks in Demo\u2019s made-up market.",
                _ => $"the {Group(v.N)} stocks in this scan.",
            };
        return v.Why switch
        {
            "past" => $"{how} The market list is today\u2019s, so a past date gets no rank.",
            "nolist" => $"{how} There is no market list to rank it against yet. With a saved Massive key, a scan builds one.",
            "few" => $"{how} This scan has {v.N} {(v.N == 1 ? "stock" : "stocks")} with a reading, and it takes {Min} to rank them.",
            _ => how,
        };
    }

    /// <summary>The two readings side by side, and plainly so when they disagree.</summary>
    public static string Side(MomentumView v, string signal)
    {
        if (v.Rank == null) return "There is no momentum rank to set beside this count.";
        string m = v.Fifth == 4 ? "This stock has been leading" : v.Fifth == 0 ? "This stock has been lagging" : "This stock has been in the pack";
        string c = signal == "BUY" ? "the count points up" : signal == "SELL" ? "the count points down" : "there is no clear count";
        bool clash = (v.Fifth == 4 && signal == "SELL") || (v.Fifth == 0 && signal == "BUY");
        return $"{m}, {(clash ? "but" : "and")} {c}." + (clash ? " The two disagree, and Tidewatch shows that instead of averaging it away." : "");
    }

    /// <summary>Demo has 58 to 412 made-up sessions a symbol, often under a year. Its momentum reads a
    /// made-up earlier stretch as well, walked back from the series' first price; the count never sees it.</summary>
    public static List<double> DemoLead(string symbol, double first, int count)
    {
        var rnd = new Engine.Mulberry32(Engine.SeedFromString(symbol + "|year"));
        double drift = (rnd.Next() - 0.5) * 0.005, p = first;
        var outp = new List<double>(Math.Max(0, count));
        for (int i = 0; i < count; i++) { p = Math.Max(0.01, p / (1 + drift + (rnd.Next() - 0.5) * 0.022)); outp.Add(p); }
        outp.Reverse();
        return outp;
    }

    /// <summary>Demo's symbol with its made-up earlier stretch, dated a day a bar like the rest of Demo.</summary>
    public static List<SeriesPoint> DemoYear(string symbol, DateTime? today = null)
    {
        var s = Engine.GenerateDemoSeries(symbol);
        return Engine.WithDemoDates(DemoLead(symbol, s[0].Price, Math.Max(0, 450 - s.Count))
            .Select(p => new SeriesPoint(p, null)).Concat(s).ToList(), today);
    }

    /// <summary>A made-up market of Top stocks to rank against: most near the middle, a long upper tail.</summary>
    public static double[] DemoMarket()
    {
        var rnd = new Engine.Mulberry32(Engine.SeedFromString("TIDEWATCH|MARKET"));
        var outp = new double[Top];
        for (int i = 0; i < Top; i++)
        {
            double z = (rnd.Next() + rnd.Next() + rnd.Next() + rnd.Next() + rnd.Next() + rnd.Next() - 3) * 1.4142;
            outp[i] = Math.Max(-0.95, 0.06 + 0.42 * z + 0.08 * z * z);
        }
        return outp;
    }

    // --- the exchange's calendar ---
    // The market list needs three sessions: the latest, 21 before it and 252 before it. Weekends and ten
    // holidays are rules. A closure nobody planned is not; the fetch finds that day empty and steps back.
    static DateTime D(string iso) => DateTime.ParseExact(iso, "yyyy-MM-dd", Inv);
    static string Iso(DateTime d) => d.ToString("yyyy-MM-dd", Inv);

    public static List<string> Holidays(int y)
    {
        var outp = new List<string>();
        DateTime Nth(int m, int dow, int k) { var f = new DateTime(y, m, 1); return f.AddDays((dow - (int)f.DayOfWeek + 7) % 7 + (k - 1) * 7); }
        // a fixed date moves to Friday from a Saturday and to Monday from a Sunday, except that New
        // Year's Day on a Saturday is not made up for
        void Fixed(int m, int d, bool sat)
        {
            var f = new DateTime(y, m, d);
            if (f.DayOfWeek == DayOfWeek.Saturday) { if (sat) outp.Add(Iso(f.AddDays(-1))); }
            else outp.Add(Iso(f.DayOfWeek == DayOfWeek.Sunday ? f.AddDays(1) : f));
        }
        Fixed(1, 1, false); outp.Add(Iso(Nth(1, 1, 3))); outp.Add(Iso(Nth(2, 1, 3)));
        // Good Friday: two days before Easter (the anonymous Gregorian computus)
        int a = y % 19, b = y / 100, c = y % 100, dd = b / 4, e = b % 4, ff = (b + 8) / 25, g = (b - ff + 1) / 3,
            h = (19 * a + b - dd - g + 15) % 30, i = c / 4, k2 = c % 4, l = (32 + 2 * e + 2 * i - h - k2) % 7,
            q = (a + 11 * h + 22 * l) / 451, r = h + l - 7 * q + 114;
        outp.Add(Iso(new DateTime(y, r / 31, r % 31 + 1).AddDays(-2)));
        var may31 = new DateTime(y, 5, 31);
        outp.Add(Iso(may31.AddDays(-(((int)may31.DayOfWeek + 6) % 7))));       // the last Monday of May
        Fixed(6, 19, true); Fixed(7, 4, true);
        outp.Add(Iso(Nth(9, 1, 1))); outp.Add(Iso(Nth(11, 4, 4))); Fixed(12, 25, true);
        return outp;
    }

    static bool IsSession(DateTime d) => d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && !Holidays(d.Year).Contains(Iso(d));

    /// <summary>The session n sessions before `iso`; n = 0 is `iso` itself, or the last session before it.</summary>
    public static string SessionBack(string iso, int n)
    {
        var d = D(iso);
        while (!IsSession(d)) d = d.AddDays(-1);
        for (int k = 0; k < n; k++) { d = d.AddDays(-1); while (!IsSession(d)) d = d.AddDays(-1); }
        return Iso(d);
    }
}
