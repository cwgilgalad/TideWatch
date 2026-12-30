using System.Drawing.Drawing2D;
using System.Globalization;

namespace Tidewatch;

// A scan result: either an analysis over a fetched series, or a fetch error.
public class ScanResult
{
    public string Sym = "";
    public List<SeriesPoint>? Series;
    public Analysis? A;
    public string? Error;
    public TapeCheck? Tape;       // the data checks (since v1.18.0)
    public ScanDelta? Since;      // what changed since the last scan of it (since v1.20.0)
    public string? SinceAt;       // the date of that scan
    public Providers.Quote? Quote;      // a live quote, when the option is on (since v1.22.0)
    public string? QuoteError;
    public QuoteReading? QuoteRead;     // that quote against the count's own levels
    public string Src = "";       // the provider it came from: the words for a jump depend on it
    public MomentumFacts? Mom;    // the year's change, from the stock's own prices or the market list (since v1.25.0)
    public MomentumView View = new();   // that reading beside the list it is ranked against, as last worked out
}

// Shared chart chrome: ISO-date formatting and the tick spacing both charts use
// for their time axis.
static class Axis
{
    public static string Short(string? iso, bool withYear)
    {
        if (string.IsNullOrEmpty(iso)) return "";
        return DateTime.TryParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d.ToString(withYear ? "MMM yyyy" : "MMM d", CultureInfo.InvariantCulture)
            : iso;
    }

    public static string Long(string? iso)
    {
        if (string.IsNullOrEmpty(iso)) return "";
        return DateTime.TryParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d.ToString("ddd d MMM yyyy", CultureInfo.InvariantCulture)
            : iso;
    }

    /// <summary>Indices to label across [a,b] so labels stay ~<paramref name="minPx"/> apart.</summary>
    public static IEnumerable<int> Ticks(int a, int b, float plotW, float minPx = 86f)
    {
        int span = b - a;
        if (span <= 0 || plotW <= 0) { yield return a; yield break; }
        int want = Math.Max(2, Math.Min(8, (int)(plotW / minPx)));
        int step = Math.Max(1, (int)Math.Round(span / (double)(want - 1)));
        for (int i = a; i <= b; i += step) yield return i;
    }

    /// <summary>Draw a readout chip. Returns the rectangle it occupied.</summary>
    public static void Chip(Graphics g, IReadOnlyList<(string text, Color color, Font font)> lines, float x, float y)
    {
        float w = 0, h = 4;
        foreach (var (text, _, font) in lines)
        {
            var sz = g.MeasureString(text, font);
            w = Math.Max(w, sz.Width);
            h += sz.Height;
        }
        var box = new RectangleF(x, y, w + 14, h + 4);
        using (var path = Theme.RoundedRect(box, 4))
        {
            using var bg = new SolidBrush(Color.FromArgb(238, Theme.Panel));
            using var pen = new Pen(Theme.Hair);
            g.FillPath(bg, path);
            g.DrawPath(pen, path);
        }
        float ty = y + 4;
        foreach (var (text, color, font) in lines)
        {
            using var b = new SolidBrush(color);
            g.DrawString(text, font, b, x + 7, ty);
            ty += g.MeasureString(text, font).Height;
        }
    }
}

// ============================================================
// Momentum (since v1.25.0): the strip a card and Explore carry, the detail's big rank, and the year the
// reading comes from. Five blocks are five fifths of the list, and one is lit. Plain ink, never a signal
// colour: this says how a stock has done next to others, not which way to trade it.
// ============================================================
static class MomentumArt
{
    public static void Ruler(Graphics g, int? fifth, float x, float y, float w, float h, float gap)
    {
        using var off = new SolidBrush(Theme.Hair2);
        using var on = new SolidBrush(Theme.Txt);
        for (int i = 0; i < 5; i++)
        {
            using var path = Theme.RoundedRect(new RectangleF(x + i * (w + gap), y, w, h), Math.Min(3, h / 3));
            g.FillPath(i == fifth ? on : off, path);
        }
    }

    /// <summary>One line, 20 px tall: the word, the lit block, the rank and the year's change; or what is
    /// missing. The text steps down a size where a scaled desktop leaves it no room, as the risk line does. Returns whether it fitted.</summary>
    public static bool Strip(Graphics g, MomentumView v, float x, float y, float w)
    {
        using var muted = new SolidBrush(Theme.Muted);
        using var faint = new SolidBrush(Theme.Faint);
        using var txt = new SolidBrush(Theme.Txt);
        string ret = v.Ret is double r ? Momentum.Pct(r) : "", note = Momentum.Note(v);
        Font f = Theme.Mono(8.5f), bold = Theme.Mono(9.5f, FontStyle.Bold);
        bool fits = false;
        foreach (float pt in new[] { 8.5f, 8f, 7.5f, 7f, 6.5f, 6f, 5.5f })
        {
            f = Theme.Mono(pt);
            float need = v.Rank != null
                ? g.MeasureString("Momentum", f).Width + 72 + g.MeasureString(v.Rank + ret, f).Width + 16
                : g.MeasureString("Momentum" + ret + note, f).Width + 16;
            if (fits = need <= w) break;
        }
        float dy = (bold.GetHeight(g) - f.GetHeight(g)) * 0.75f;
        g.DrawString("Momentum", f, muted, x, y + dy);
        float at = x + g.MeasureString("Momentum", f).Width + 4;
        if (v.Rank is int rank)
        {
            Ruler(g, v.Fifth, at, y + 5, 10, 6, 2);
            at += 5 * 12 + 4;
            g.DrawString(rank.ToString(CultureInfo.InvariantCulture), bold, v.Fifth is 0 or 4 ? txt : muted, at, y);
            g.DrawString(ret, f, muted, new RectangleF(x, y + dy, w, 18), Theme.Right);
        }
        else
        {
            if (ret.Length > 0) g.DrawString(ret, f, muted, at, y + dy);
            g.DrawString(note, f, faint, new RectangleF(x, y + dy, w, 18), Theme.Right);
        }
        return fits;
    }

    public static string Spoken(MomentumView v) => v.Rank is int r ? $" Momentum rank {r} of 100." : " No momentum rank.";
}

/// <summary>The strip by itself, for Explore's header.</summary>
sealed class MomentumStrip : Control
{
    MomentumView? _v;
    public MomentumStrip()
    {
        DoubleBuffered = true; BackColor = Theme.Bg; Size = new Size(330, 22);
        AccessibleRole = AccessibleRole.StaticText;
    }
    public void Set(MomentumView? v)
    {
        _v = v; Visible = v != null;
        AccessibleName = v == null ? "" : Momentum.Sentence(v);
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        if (_v != null) MomentumArt.Strip(e.Graphics, _v, 0, 2, Width - 4);
    }
}

/// <summary>The detail's head: the rank large, its fifth lit and named beside it.</summary>
sealed class MomentumHead : Control
{
    readonly MomentumView _v;
    public MomentumHead(MomentumView v)
    {
        _v = v;
        DoubleBuffered = true; BackColor = Theme.Panel;
        // measured, not fixed: the font is in points, so it grows with the desktop's scaling
        var num = TextRenderer.MeasureText("99", Theme.Disp(30f, FontStyle.Bold));
        Size = new Size(num.Width + 400, num.Height + 2);
        AccessibleRole = AccessibleRole.StaticText;
        AccessibleName = $"Momentum rank {v.Rank} of 100, {Momentum.Fifths[v.Fifth ?? 0].ToLowerInvariant()}";
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        using var txt = new SolidBrush(Theme.Txt);
        using var muted = new SolidBrush(Theme.Muted);
        Font big = Theme.Disp(30f, FontStyle.Bold), small = Theme.Mono(9f), name = Theme.Disp(9.5f, FontStyle.Bold);
        string rank = (_v.Rank ?? 0).ToString(CultureInfo.InvariantCulture);
        g.DrawString(rank, big, txt, -4, 0);
        float x = g.MeasureString(rank, big).Width - 6;
        g.DrawString("of 100", small, muted, x, big.GetHeight(g) - small.GetHeight(g) * 1.6f);
        x += g.MeasureString("of 100", small).Width + 14;
        float mid = Height / 2f;
        MomentumArt.Ruler(g, _v.Fifth, x, mid - 14, 34, 10, 4);
        g.DrawString(Momentum.Fifths[_v.Fifth ?? 0], name, txt, x - 3, mid + 1);
    }
}

/// <summary>The year the reading comes from: the measured stretch solid and shaded, the latest month
/// dashed and marked as left out. The HTML app's yearSVG.</summary>
sealed class YearChart : Control
{
    readonly List<SeriesPoint> _s;
    public YearChart(string sym, List<SeriesPoint> bars)
    {
        _s = bars;
        DoubleBuffered = true; BackColor = Theme.Bg; Size = new Size(600, 190);
        SetStyle(ControlStyles.ResizeRedraw, true);
        AccessibleRole = AccessibleRole.Graphic;
        int end = bars.Count - 1 - Momentum.Skip;
        AccessibleName = $"One year of {sym} prices. Momentum runs from {Fmt.Price(bars[0].Price)} a year ago to {Fmt.Price(bars[end].Price)} a month ago. The latest month is left out.";
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int n = _s.Count, end = n - 1 - Momentum.Skip;
        const float L = 10, R = 10, T = 28, B = 26;
        float w = Width - L - R, h = Height - T - B;
        if (n < 2 || w < 40 || h < 20) return;
        double lo = _s.Min(p => p.Price), hi = _s.Max(p => p.Price), pad = (hi - lo) * 0.1;
        if (pad <= 0) pad = 1;
        lo -= pad * 1.7; hi += pad;                // room under a low start for its price
        float X(int i) => L + (float)(i / (double)(n - 1)) * w;
        float Y(double v) => T + (float)(1 - (v - lo) / (hi - lo)) * h;
        var font = Theme.Mono(8f);
        using var txt = new SolidBrush(Theme.Txt);
        using var muted = new SolidBrush(Theme.Muted);
        using var faint = new SolidBrush(Theme.Faint);
        using (var shade = new SolidBrush(Theme.WithAlpha(Theme.Txt, 0.045))) g.FillRectangle(shade, X(0), T - 6, X(end) - X(0), h + 12);
        using (var grid = new Pen(Theme.Hair))
        {
            float lastRight = float.MinValue;
            foreach (int i in Axis.Ticks(0, n - 1, w))
            {
                string lab = Axis.Short(_s[i].Date, true);
                float lw = g.MeasureString(lab, font).Width, lx = Math.Clamp(X(i) - lw / 2, 0, Width - lw);
                if (lab.Length == 0 || lx < lastRight + 6) continue;
                g.DrawLine(grid, X(i), T - 6, X(i), Height - B + 6);
                g.DrawString(lab, font, faint, lx, Height - B + 8);
                lastRight = lx + lw;
            }
        }
        g.DrawString("measured", font, muted, X(0) + 2, 5);
        g.DrawString("left out", font, faint, new RectangleF(0, 5, Width - R, 18), Theme.Right);
        PointF[] Pts(int a, int z) => Enumerable.Range(a, z - a + 1).Select(i => new PointF(X(i), Y(_s[i].Price))).ToArray();
        using (var dash = new Pen(Theme.Faint, 1.4f) { DashStyle = DashStyle.Dash }) g.DrawLines(dash, Pts(end, n - 1));
        using (var line = new Pen(Theme.Txt, 1.7f) { LineJoin = LineJoin.Round }) g.DrawLines(line, Pts(0, end));
        float y0 = Y(_s[0].Price), y1 = Y(_s[end].Price);
        using (var hole = new SolidBrush(Theme.Bg))
        using (var ring = new Pen(Theme.Txt, 2))
            foreach (var (cx, cy) in new[] { (X(0), y0), (X(end), y1) })
            {
                g.FillEllipse(hole, cx - 4, cy - 4, 8, 8);
                g.DrawEllipse(ring, cx - 4, cy - 4, 8, 8);
            }
        string p0 = Fmt.Price(_s[0].Price), p1 = Fmt.Price(_s[end].Price);
        float th = font.GetHeight(g), pw = g.MeasureString(p1, font).Width;
        g.DrawString(p0, font, txt, X(0) + 7, y1 < y0 ? y0 + 4 : y0 - th - 5);
        // the end price sits clear of the line near it
        var near = _s.Skip(Math.Max(0, end - (int)Math.Ceiling((pw + 12) / w * n))).Take((int)Math.Ceiling((pw + 12) / w * n) + 1).Select(p => Y(p.Price)).ToList();
        float py = y1 < y0 ? Math.Max(T - 4, near.Min() - th - 5) : Math.Min(Height - B - th + 2, near.Max() + 5);
        g.DrawString(p1, font, txt, X(end) - pw - 5, py);
    }
}

// ============================================================
// Wave chart — GDI+ port of the HTML app's chartSVG(): price trace,
// zigzag structure labels 0–5 / 0–4, violet sub-waves, fib retracement,
// wave-5 projection. Wheel to zoom, drag to pan, hover to read off values.
// ============================================================
public class WaveChartControl : Control
{
    ScanResult? _r;
    int _a, _b;
    public bool ShowLabels = true, ShowSubwaves = true, ShowFib = true;
    public bool ShowChannel = false;         // a second opinion — opt in, like the HTML app
    const int MinWin = 8;
    int? _dragX;
    Point? _mouse;

    public WaveChartControl()
    {
        DoubleBuffered = true;
        BackColor = Theme.Bg;
        ResizeRedraw = true;
        Cursor = Cursors.Cross;
    }

    public void SetResult(ScanResult r)
    {
        _r = r;
        FitPattern();
    }

    (int a, int b) FitRange()
    {
        var r = _r!;
        int n = r.Series!.Count;
        var st = r.A!.DisplayStruct;
        if (st == null) return (0, n - 1);
        int a = st.Pivots.Min(p => p.I), b = st.Pivots.Max(p => p.I);
        if (r.A.Stage == "approaching") b = n - 1;   // include the in-progress wave 5
        int pad = Math.Max(3, (int)Math.Round((b - a) * 0.14));
        a = Math.Max(0, a - pad); b = Math.Min(n - 1, b + pad);
        if (b - a < MinWin)
        {
            int c = (a + b) / 2;
            a = Math.Max(0, c - MinWin); b = Math.Min(n - 1, a + 2 * MinWin);
        }
        return (a, b);
    }

    public void FitPattern() { if (_r?.Series == null) return; (_a, _b) = FitRange(); Invalidate(); ViewChanged?.Invoke(); }
    public void FullView() { if (_r?.Series == null) return; SetView(0, _r.Series.Count - 1); }
    public bool IsFullView => _r?.Series != null && _a == 0 && _b == _r.Series.Count - 1;
    public event Action? ViewChanged;

    void SetView(double a, double b)
    {
        if (_r?.Series == null) return;
        int n = _r.Series.Count;
        int ia = Math.Max(0, (int)Math.Round(a)), ib = Math.Min(n - 1, (int)Math.Round(b));
        if (ib - ia < MinWin) { ib = Math.Min(n - 1, ia + MinWin); ia = Math.Max(0, ib - MinWin); }
        _a = ia; _b = ib; Invalidate(); ViewChanged?.Invoke();
    }

    public void ZoomAt(double factor, double centerFrac = 0.5)
    {
        if (_r?.Series == null) return;
        int n = _r.Series.Count, w = _b - _a;
        double nw = Math.Max(MinWin, Math.Min(n - 1, Math.Round(w * factor)));
        double center = _a + centerFrac * w;
        SetView(center - nw * centerFrac, center - nw * centerFrac + nw);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (_r == null || Width < 10) return;
        double frac = Math.Clamp((double)e.X / Width, 0, 1);
        ZoomAt(e.Delta < 0 ? 1.18 : 0.85, frac);
    }

    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _dragX = e.X; }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _dragX = null; }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _mouse = null; Invalidate(); }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        _mouse = e.Location;
        if (_dragX == null || Width < 10) { Invalidate(); return; }
        int dx = e.X - _dragX.Value;
        if (Math.Abs(dx) >= 2)
        {
            int w = _b - _a;
            int shift = (int)Math.Round(-(double)dx / Width * w);
            if (shift != 0) { SetView(_a + shift, _b + shift); _dragX = e.X; }
        }
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (_r?.Series == null || _r.A == null || _r.Series.Count < 2) return;

        var r = _r; var s = r.Series!; int n = s.Count;
        float W = Width, H = Height;
        const float PL = 14, PR = 14, PT = 18, PB = 30;
        int a = Math.Clamp(_a, 0, n - 2), b = Math.Clamp(_b, a + 1, n - 1);

        // Y range from the visible slice → vertical auto-fit as you zoom
        double lo = double.PositiveInfinity, hi = double.NegativeInfinity;
        for (int i = a; i <= b; i++) { double p = s[i].Price; if (p < lo) lo = p; if (p > hi) hi = p; }
        if (r.A.Stage == "approaching" && r.A.W5TargetOut != null && b == n - 1)
        { lo = Math.Min(lo, r.A.W5TargetOut.Value); hi = Math.Max(hi, r.A.W5TargetOut.Value); }
        double pad = (hi - lo) * 0.08; if (pad == 0) pad = 1;
        lo -= pad; hi += pad;
        double span = Math.Max(1, b - a);
        float X(double i) => (float)(PL + (i - a) / span * (W - PL - PR));
        float Y(double v) => (float)(PT + (1 - (v - lo) / (hi - lo)) * (H - PT - PB));
        bool InView(int i) => i >= a && i <= b;

        // grid
        using (var hair = new Pen(Theme.Hair))
            for (int k = 0; k <= 4; k++)
            {
                float gy = PT + k * (H - PT - PB) / 4;
                g.DrawLine(hair, PL, gy, W - PR, gy);
            }

        // --- time axis. A chart without one leaves "when did this happen?"
        // unanswerable without opening the detail text.
        {
            float plotW = W - PL - PR;
            bool withYear = (b - a) > 200;
            using var axisBrush = new SolidBrush(Theme.Faint);
            using var tickPen = new Pen(Theme.Hair);
            var axisFont = Theme.Mono(7f);
            float baseY = H - PB + 4;
            foreach (int i in Axis.Ticks(a, b, plotW))
            {
                if (i > b) break;
                string lbl = Axis.Short(s[i].Date, withYear);
                if (lbl.Length == 0) lbl = "#" + i;      // date-less series (older fixtures)
                float x = X(i);
                g.DrawLine(tickPen, x, H - PB, x, H - PB + 3);
                var sz = g.MeasureString(lbl, axisFont);
                float tx = Math.Clamp(x - sz.Width / 2, PL, W - PR - sz.Width);
                g.DrawString(lbl, axisFont, axisBrush, tx, baseY);
            }
        }

        var st = r.A.DisplayStruct;

        // fib retracement of the active structure
        if (st != null && ShowFib)
        {
            double a0 = st.Pivots[0].Price;
            double b0 = r.A.Stage == "approaching" ? st.Pivots[3].Price : st.Pivots[5].Price;
            using var fibPen = new Pen(Theme.WithAlpha(Theme.Hold, 0.22)) { DashPattern = new float[] { 3, 5 } };
            using var fibBrush = new SolidBrush(Theme.WithAlpha(Theme.Hold, 0.55));
            var fibFont = Theme.Mono(7.5f);
            foreach (double f in new[] { 0, 0.236, 0.382, 0.5, 0.618, 1.0 })
            {
                double lvl = a0 + (b0 - a0) * (1 - f);
                if (lvl < lo || lvl > hi) continue;
                float y = Y(lvl);
                g.DrawLine(fibPen, PL, y, W - PR, y);
                string txt = (f * 100).ToString("0.0") + "%";
                var sz = g.MeasureString(txt, fibFont);
                g.DrawString(txt, fibFont, fibBrush, W - PR - 2 - sz.Width, y - 3 - sz.Height + 4);
            }
        }

        var clip = new RectangleF(PL, PT - 2, W - PL - PR, H - PT - PB + 4);
        var oldClip = g.Clip;
        g.SetClip(clip);

        // price trace (visible window only)
        using (var tracePen = new Pen(Theme.WithAlpha(Theme.Trace, 0.9), 1.6f) { LineJoin = LineJoin.Round })
        {
            var pts = new PointF[b - a + 1];
            for (int i = a; i <= b; i++) pts[i - a] = new PointF(X(i), Y(s[i].Price));
            if (pts.Length > 1) g.DrawLines(tracePen, pts);
        }

        // sub-waves (recursion) — fainter/thinner as level deepens
        string[] roman = { "0", "i", "ii", "iii", "iv", "v", "vi", "vii" };
        SubwaveGroup? biggest = null;
        if (ShowSubwaves)
        {
            foreach (var grp in r.A.Subwaves)
            {
                int lv = Math.Max(1, grp.Level);
                double op = Math.Max(0.25, 0.75 - (lv - 1) * 0.25);
                float wd = Math.Max(0.8f, 1.4f - (lv - 1) * 0.3f);
                using var subPen = new Pen(Theme.WithAlpha(Theme.Sub, op), wd);
                var pts = grp.Pivots.Select(pp => new PointF(X(pp.I), Y(pp.Price))).ToArray();
                if (pts.Length > 1) g.DrawLines(subPen, pts);
                if (lv == 1 && (biggest == null || grp.Pivots.Count > biggest.Pivots.Count)) biggest = grp;
            }
            if (biggest != null)
            {
                using var subBrush = new SolidBrush(Theme.Sub);
                var subFont = Theme.Mono(7.5f);
                for (int i = 0; i < biggest.Pivots.Count; i++)
                {
                    var pp = biggest.Pivots[i];
                    if (!InView(pp.I)) continue;
                    float x = X(pp.I), y = Y(pp.Price);
                    g.FillEllipse(subBrush, x - 2.4f, y - 2.4f, 4.8f, 4.8f);
                    if (i > 0 && i < roman.Length)
                        g.DrawString(roman[i], subFont, subBrush, x, y - 6 - 11, Theme.Center);
                }
            }
        }

        // projected wave 5 (approaching only)
        if (ShowSubwaves && r.A.Stage == "approaching" && st != null && r.A.W5TargetOut != null)
        {
            var p4 = st.Pivots[4];
            double target = r.A.W5TargetOut.Value;
            float x4 = X(p4.I), y4 = Y(p4.Price);
            float xNow = X(n - 1), yNow = Y(r.A.CurrentPrice);
            float yT = Y(Math.Max(lo, Math.Min(hi, target)));
            using (var projPen = new Pen(Theme.WithAlpha(Theme.Sub, 0.9), 1.6f) { DashPattern = new float[] { 2, 3 } })
                g.DrawLine(projPen, x4, y4, xNow, yNow);
            using (var tgtPen = new Pen(Theme.WithAlpha(Theme.Sub, 0.55)) { DashPattern = new float[] { 5, 4 } })
                g.DrawLine(tgtPen, PL, yT, W - PR, yT);
            using var subBrush = new SolidBrush(Theme.Sub);
            g.DrawString($"wave 5 target ~{Fmt.Price(target)}", Theme.Mono(7.5f), subBrush, PL + 4, yT - 4 - 10);
        }

        // Elliott's 2–4 trend channel: a base line through the wave-2 and wave-4 pivots and
        // a parallel through wave 3. Where the fifth wave meets the upper rail is the oldest
        // wave-5 target there is — older than the Fibonacci projections and independent of
        // them, which is exactly why it is worth carrying both. Off by default: it is a
        // second opinion, and a chart that shows every opinion at once shows none of them.
        //
        // Clipped to the plot: the rails are straight lines through two pivots and, extended
        // far enough right, they leave the price range entirely and would otherwise be drawn
        // across the axis furniture.
        if (ShowChannel && r.A.Channel != null)
        {
            var ch = r.A.Channel;
            var plot = new RectangleF(PL, PT, W - PL - PR, H - PT - PB);
            // Save/Restore rather than stashing g.Clip: the property getter hands back a
            // NEW Region every call, so restoring through it would allocate a GDI region
            // on every repaint of a control that repaints on every mouse move.
            var savedState = g.Save();
            g.SetClip(plot);
            using (var chPen = new Pen(Theme.WithAlpha(Theme.Trace, 0.5), 1.2f) { DashPattern = new float[] { 6, 4 } })
            {
                g.DrawLine(chPen, X(a), Y(ch.BaseAt(a)), X(b), Y(ch.BaseAt(b)));
                g.DrawLine(chPen, X(a), Y(ch.UpperAt(a)), X(b), Y(ch.UpperAt(b)));
            }
            g.Restore(savedState);
            if (r.A.ChannelTarget != null)
            {
                double ct = r.A.ChannelTarget.Value;
                float yc = Y(Math.Max(lo, Math.Min(hi, ct)));
                using var ctBrush = new SolidBrush(Theme.WithAlpha(Theme.Trace, 0.75));
                g.DrawString($"channel rail ~{Fmt.Price(ct)}", Theme.Mono(7.5f), ctBrush,
                    new RectangleF(PL, yc - 14, W - PL - PR - 4, 12), Theme.Right);
            }
        }

        // main structure labels 0–5 / 0–4
        if (ShowLabels && st != null)
        {
            string[] labels = r.A.Stage == "approaching"
                ? new[] { "0", "1", "2", "3", "4" }
                : new[] { "0", "1", "2", "3", "4", "5" };
            using var nodeFill = new SolidBrush(Theme.Bg);
            using var nodePen = new Pen(Theme.Txt, 2f);
            using var lblBrush = new SolidBrush(Theme.Txt);
            var lblFont = Theme.Disp(10f, FontStyle.Bold);
            for (int i = 0; i < st.Pivots.Count && i < labels.Length; i++)
            {
                var pp = st.Pivots[i];
                if (!InView(pp.I)) continue;
                float x = X(pp.I), y = Y(pp.Price);
                g.FillEllipse(nodeFill, x - 3.4f, y - 3.4f, 6.8f, 6.8f);
                g.DrawEllipse(nodePen, x - 3.4f, y - 3.4f, 6.8f, 6.8f);
                bool above = pp.Type == 'H';
                g.DrawString(labels[i], lblFont, lblBrush, x, above ? y - 10 - 15 : y + 16 - 13, Theme.Center);
            }
        }

        // --- crosshair + readout
        if (_mouse is { } m && m.X >= PL && m.X <= W - PR && m.Y >= PT && m.Y <= H - PB)
        {
            int idx = Math.Clamp(a + (int)Math.Round((m.X - PL) / (W - PL - PR) * span), a, b);
            float cx = X(idx), cy = Y(s[idx].Price);
            using (var chPen = new Pen(Theme.WithAlpha(Theme.Muted, 0.5)) { DashPattern = new float[] { 3, 3 } })
            {
                g.DrawLine(chPen, cx, PT, cx, H - PB);
                g.DrawLine(chPen, PL, cy, W - PR, cy);
            }
            using (var dot = new SolidBrush(Theme.Trace)) g.FillEllipse(dot, cx - 3, cy - 3, 6, 6);
            g.Clip = oldClip;
            string dstr = Axis.Long(s[idx].Date);
            var lines = new List<(string, Color, Font)>
            {
                (Fmt.Price(s[idx].Price), Theme.Trace, Theme.Mono(8.5f, FontStyle.Bold)),
            };
            if (dstr.Length > 0) lines.Add((dstr, Theme.Muted, Theme.Mono(7.5f)));
            // keep the chip clear of the cursor
            float bx = m.X > W / 2 ? PL + 6 : W - PR - 150;
            Axis.Chip(g, lines, Math.Max(PL + 2, bx), PT + 4);
        }
        else g.Clip = oldClip;
    }
}

// ============================================================
// Explore candlestick chart — GDI+ port of candleSVG(): candles + wicks,
// volume sub-panel, SMA 20/50 overlays, optional log scale, right price axis,
// date axis, and a hover crosshair with an OHLC readout.
// ============================================================
public class CandleChartControl : Control
{
    List<OhlcBar>? _data;
    double?[] _sma20 = Array.Empty<double?>(), _sma50 = Array.Empty<double?>();
    int _a, _b;
    public bool Sma20 = true, Sma50 = true, LogScale = false;
    public bool Synthetic;   // demo candles are modeled from the close series — mark them plainly
    public Analysis? Wave;   // the count on this window (since v1.19.0), set with the data
    public bool ShowWaves = true;
    public TapeCheck? Tape;  // data-check jumps, marked where they happened
    const int MinWin = 10;
    int? _dragX;
    Point? _mouse;

    public CandleChartControl()
    {
        DoubleBuffered = true;
        BackColor = Theme.Bg;
        ResizeRedraw = true;
        Cursor = Cursors.Cross;
    }

    public void SetData(List<OhlcBar> data)
    {
        _data = data;
        // computed once per load, not once per repaint — the crosshair repaints
        // on every mouse move and this used to re-run both passes each time
        _sma20 = Sma(data, 20);
        _sma50 = Sma(data, 50);
        FitRecent();
    }

    /// <summary>The default frame and "Fit": the latest ~120 sessions, widened to take in the whole
    /// count when there is one, since a count that ended in June is invisible in a window that starts
    /// in July. The HTML app's `exFrame`, same arithmetic.</summary>
    public void FitRecent()
    {
        if (_data == null) return;
        int n = _data.Count, a = Math.Max(0, n - 1 - Math.Min(120, n - 1));
        if (ShowWaves && Wave?.DisplayStruct is { Pivots.Count: > 0 } st)
        {
            int f = st.Pivots[0].I;
            a = Math.Max(0, Math.Min(a, f - Math.Max(3, (int)Math.Round((n - 1 - f) * 0.06, MidpointRounding.AwayFromZero))));
        }
        _a = a; _b = n - 1;
        Invalidate(); ViewChanged?.Invoke();
    }

    public void FullView() { if (_data == null) return; SetView(0, _data.Count - 1); }
    public bool IsFullView => _data != null && _a == 0 && _b == _data.Count - 1;
    public event Action? ViewChanged;

    void SetView(double a, double b)
    {
        if (_data == null) return;
        int n = _data.Count;
        int ia = Math.Max(0, (int)Math.Round(a)), ib = Math.Min(n - 1, (int)Math.Round(b));
        if (ib - ia < MinWin) { ib = Math.Min(n - 1, ia + MinWin); ia = Math.Max(0, ib - MinWin); }
        _a = ia; _b = ib; Invalidate(); ViewChanged?.Invoke();
    }

    public void ZoomAt(double factor, double centerFrac = 0.5)
    {
        if (_data == null) return;
        int n = _data.Count, w = _b - _a;
        double nw = Math.Max(MinWin, Math.Min(n - 1, Math.Round(w * factor)));
        double center = _a + centerFrac * w;
        SetView(center - nw * centerFrac, center - nw * centerFrac + nw);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (_data == null || Width < 10) return;
        ZoomAt(e.Delta < 0 ? 1.18 : 0.85, Math.Clamp((double)e.X / Width, 0, 1));
    }

    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _dragX = e.X; }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _dragX = null; }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _mouse = null; Invalidate(); }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        _mouse = e.Location;
        if (_dragX == null || Width < 10) { Invalidate(); return; }
        int dx = e.X - _dragX.Value;
        if (Math.Abs(dx) >= 2)
        {
            int shift = (int)Math.Round(-(double)dx / Width * (_b - _a));
            if (shift != 0) { SetView(_a + shift, _b + shift); _dragX = e.X; }
        }
        Invalidate();
    }

    public static string FmtVol(double v)
    {
        if (v >= 1e9) return (v / 1e9).ToString("0.00") + "B";
        if (v >= 1e6) return (v / 1e6).ToString("0.00") + "M";
        if (v >= 1e3) return (v / 1e3).ToString("0.0") + "K";
        return ((long)v).ToString();
    }

    static double?[] Sma(IReadOnlyList<OhlcBar> data, int p)
    {
        var outp = new double?[data.Count];
        double sum = 0;
        for (int i = 0; i < data.Count; i++)
        {
            sum += data[i].C;
            if (i >= p) sum -= data[i - p].C;
            if (i >= p - 1) outp[i] = sum / p;
        }
        return outp;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (_data == null || _data.Count < 2) return;

        var data = _data; int n = data.Count;
        float W = Width, H = Height;
        float PL = 12, PT = 12, PB = 26, GAP = 14;
        int a = Math.Clamp(_a, 0, n - 2), b = Math.Clamp(_b, a + 1, n - 1);
        float priceH = (H - PT - PB) * 0.74f, volTop = PT + priceH + GAP, volBot = H - PB;

        double lo = double.PositiveInfinity, hi = double.NegativeInfinity, vmax = 0;
        for (int i = a; i <= b; i++)
        {
            if (data[i].L < lo) lo = data[i].L;
            if (data[i].H > hi) hi = data[i].H;
            if (data[i].V > vmax) vmax = data[i].V;
        }
        // the count's wave-5 target joins the range when today is in view, as on the detail chart
        var A = ShowWaves ? Wave : null;
        if (A is { Stage: "approaching", W5TargetOut: double tgt0 } && tgt0 > 0 && b == n - 1)
        {
            lo = Math.Min(lo, tgt0); hi = Math.Max(hi, tgt0);
        }
        double Tv(double v) => LogScale ? Math.Log10(Math.Max(0.0001, v)) : v;
        double plo = Tv(lo), phi = Tv(hi);
        double ppad = (phi - plo) * 0.06; if (ppad == 0) ppad = 1;
        plo -= ppad; phi += ppad;

        var axisFont = Theme.Mono(7.5f);   // borrowed from the Theme cache: never dispose
        var tinyFont = Theme.Mono(7f);
        // The price axis (since v1.22.3, as the HTML app's v1.26.2). Each gridline is labelled with the
        // price it stands at, read off the padded range in both scales: linear used the unpadded high
        // and low, so the top line named a price 6% of the range below where it stood. The gutter is
        // sized to the widest label as this display draws it, the old 40-54px clamp being only its
        // floor: at 125% scaling and up the fonts grow and the clamp does not, and from $1,000 or under
        // a cent the label outgrew it at any scaling.
        var ylab = new string[5];
        float labW = g.MeasureString(FmtVol(vmax), tinyFont).Width;
        for (int k = 0; k <= 4; k++)
        {
            double t = phi - k / 4.0 * (phi - plo);
            ylab[k] = Fmt.Price(LogScale ? Math.Pow(10, t) : t);
            labW = Math.Max(labW, g.MeasureString(ylab[k], axisFont).Width);
        }
        float PR = Math.Max(Math.Min(54, Math.Max(40, W * 0.12f)), MathF.Ceiling(5 + labW + 2));
        float plotW = W - PL - PR; int count = b - a + 1;

        float slot = plotW / count, cw = Math.Max(1, Math.Min(14, slot * 0.64f));
        float Xc(int i) => PL + (i - a + 0.5f) * slot;
        float Yp(double v) => (float)(PT + (1 - (Tv(v) - plo) / (phi - plo)) * priceH);
        float Yv(double v) => (float)(volBot - (vmax > 0 ? v / vmax : 0) * (volBot - volTop));

        using var hair = new Pen(Theme.Hair);
        using var mutedBrush = new SolidBrush(Theme.Muted);
        using var faintBrush = new SolidBrush(Theme.Faint);

        // grid + right price axis
        for (int k = 0; k <= 4; k++)
        {
            float gy = PT + k * priceH / 4;
            g.DrawLine(hair, PL, gy, W - PR, gy);
            g.DrawString(ylab[k], axisFont, mutedBrush, W - PR + 5, gy - 5);
        }
        g.DrawLine(hair, PL, volBot, W - PR, volBot);
        g.DrawString(FmtVol(vmax), tinyFont, faintBrush, W - PR + 5, volTop + 1);
        g.DrawString("Volume", tinyFont, faintBrush, PL + 2, volTop - 13);

        // date axis under the volume panel
        {
            bool withYear = (b - a) > 200;
            foreach (int i in Axis.Ticks(a, b, plotW))
            {
                if (i > b) break;
                string lbl = Axis.Short(data[i].Date, withYear);
                if (lbl.Length == 0) lbl = "#" + i;
                float x = Xc(i);
                g.DrawLine(hair, x, volBot, x, volBot + 3);
                var sz = g.MeasureString(lbl, tinyFont);
                g.DrawString(lbl, tinyFont, faintBrush,
                    Math.Clamp(x - sz.Width / 2, PL, W - PR - sz.Width), volBot + 5);
            }
        }

        var clip = new RectangleF(PL, PT - 2, plotW, priceH + 4);
        var oldClip = g.Clip;
        g.SetClip(clip);

        // candles + (below, unclipped) volume bars
        var volRects = new List<(RectangleF rect, bool up)>();
        for (int i = a; i <= b; i++)
        {
            var d = data[i];
            bool up = d.C >= d.O;
            Color col = up ? Theme.Buy : Theme.Sell;
            float x = Xc(i);
            float yo = Yp(d.O), yc = Yp(d.C), yh = Yp(d.H), yl = Yp(d.L);
            float top = Math.Min(yo, yc), bh = Math.Max(1, Math.Abs(yc - yo));
            using (var wick = new Pen(col)) g.DrawLine(wick, x, yh, x, yl);
            using (var body = new SolidBrush(col)) g.FillRectangle(body, x - cw / 2, top, cw, bh);
            float vy = Yv(d.V);
            volRects.Add((new RectangleF(x - cw / 2, vy, cw, Math.Max(0.5f, volBot - vy)), up));
        }

        // SMA overlays
        void DrawSma(double?[] arr, Color color)
        {
            var pts = new List<PointF>();
            using var pen = new Pen(Theme.WithAlpha(color, 0.9), 1.5f);
            for (int i = a; i <= b; i++)
            {
                if (i >= arr.Length || arr[i] == null)
                {
                    if (pts.Count > 1) g.DrawLines(pen, pts.ToArray());
                    pts.Clear(); continue;
                }
                pts.Add(new PointF(Xc(i), Yp(arr[i]!.Value)));
            }
            if (pts.Count > 1) g.DrawLines(pen, pts.ToArray());
        }
        if (Sma20) DrawSma(_sma20, Theme.Trace);
        if (Sma50) DrawSma(_sma50, Theme.Sub);

        // data-check jumps (since v1.19.0): the day the count may be built across, where it happened
        if (Tape != null)
        {
            using var jpen = new Pen(Theme.WithAlpha(Theme.Hold, 0.7)) { DashPattern = new float[] { 3, 3 } };
            using var jbrush = new SolidBrush(Theme.Hold);
            var jfont = Theme.Mono(7f, FontStyle.Bold);
            foreach (var j in Tape.Jumps)
            {
                if (j.I < a || j.I > b) continue;
                float x = Xc(j.I);
                g.DrawLine(jpen, x, PT, x, PT + priceH);
                string jt = "JUMP " + TapeWords.PctMove(j.Ratio);
                float jw = g.MeasureString(jt, jfont).Width;
                g.DrawString(jt, jfont, jbrush, x + 40 > W - PR ? x - jw - 2 : x + 3, PT + priceH - 14);
            }
        }

        // The count on this window (since v1.19.0): the structure a card would show, drawn on the
        // candles — the HTML candleSVG's overlay, same rules. The engine counts closes, so the path
        // joins closes; a label sits above a high's wick and below a low's, flipped when that side
        // would leave the plot.
        if (A?.DisplayStruct is { Pivots.Count: > 1 } st)
        {
            var piv = st.Pivots;
            string[] names = A.Stage == "approaching" ? new[] { "0", "1", "2", "3", "4" } : new[] { "0", "1", "2", "3", "4", "5" };
            using (var wpen = new Pen(Theme.WithAlpha(Theme.Txt, 0.6), 1.5f) { LineJoin = LineJoin.Round })
                g.DrawLines(wpen, piv.Select(p => new PointF(Xc(p.I), Yp(p.Price))).ToArray());
            if (A.Stage == "approaching" && piv.Count >= 5)
            {
                var p4 = piv[4];
                using (var spen = new Pen(Theme.WithAlpha(Theme.Sub, 0.9), 1.6f) { DashPattern = new float[] { 2, 3 } })
                    g.DrawLine(spen, Xc(p4.I), Yp(p4.Price), Xc(n - 1), Yp(data[n - 1].C));
                if (A.W5TargetOut is double tgt && tgt > 0)
                {
                    float yT = Yp(tgt);
                    if (yT >= PT && yT <= PT + priceH)
                    {
                        using var tpen = new Pen(Theme.WithAlpha(Theme.Sub, 0.6)) { DashPattern = new float[] { 5, 4 } };
                        using var tb = new SolidBrush(Theme.Sub);
                        g.DrawLine(tpen, PL, yT, W - PR, yT);
                        g.DrawString($"wave 5 target ~{Fmt.Price(tgt)}", axisFont, tb, PL + 4, yT - 14);
                    }
                }
            }
            var lblFont = Theme.Disp(10f, FontStyle.Bold);
            using var lblBrush = new SolidBrush(Theme.Txt);
            using var halo = new SolidBrush(Theme.WithAlpha(Theme.Bg, 0.75));   // GDI+ has no cheap text stroke
            using var dotFill = new SolidBrush(Theme.Bg);
            using var dotPen = new Pen(Theme.Txt, 2f);
            for (int k = 0; k < piv.Count && k < names.Length; k++)
            {
                var p = piv[k];
                if (p.I < a || p.I > b || p.I >= n) continue;
                float x = Xc(p.I), y = Yp(p.Price);
                var bar = data[p.I];
                float ly = p.Type == 'H' ? Yp(bar.H) - 8 : Yp(bar.L) + 16;   // a baseline, as in the SVG
                if (ly < PT + 11) ly = Yp(bar.L) + 16; else if (ly > PT + priceH - 2) ly = Yp(bar.H) - 8;
                g.FillEllipse(dotFill, x - 3.4f, y - 3.4f, 6.8f, 6.8f);
                g.DrawEllipse(dotPen, x - 3.4f, y - 3.4f, 6.8f, 6.8f);
                var sz = g.MeasureString(names[k], lblFont);
                float lx = Math.Clamp(x, PL + 5, W - PR - 5) - sz.Width / 2, top = ly - sz.Height + 3;
                g.FillRectangle(halo, lx + 2, top + 2, sz.Width - 4, sz.Height - 4);
                g.DrawString(names[k], lblFont, lblBrush, lx, top);
            }
        }

        g.Clip = oldClip;

        foreach (var (rect, up) in volRects)
            using (var vb = new SolidBrush(Theme.WithAlpha(up ? Theme.Buy : Theme.Sell, 0.5)))
                g.FillRectangle(vb, rect);

        // synthetic-data badge: demo OHLC is fabricated (open/high/low modeled from closes),
        // so the wicks are not real intraday range — say so on the chart itself.
        if (Synthetic)
        {
            var badge = new RectangleF(PL + 4, PT + 4, 112, 18);
            using var badgePath = Theme.RoundedRect(badge, 3);
            using (var bg = new SolidBrush(Theme.WithAlpha(Theme.Hold, 0.16)))
                g.FillPath(bg, badgePath);
            using (var bd = new Pen(Theme.WithAlpha(Theme.Hold, 0.6)))
                g.DrawPath(bd, badgePath);
            using var badgeBrush = new SolidBrush(Theme.Hold);
            g.DrawString("SYNTHETIC DATA", Theme.Mono(8f, FontStyle.Bold), badgeBrush, PL + 9, PT + 5);
        }

        // --- crosshair + OHLC readout
        if (_mouse is { } m && m.X >= PL && m.X <= W - PR && m.Y >= PT && m.Y <= volBot)
        {
            int idx = Math.Clamp(a + (int)Math.Floor((m.X - PL) / slot), a, b);
            var d = data[idx];
            float cx = Xc(idx);
            using (var chPen = new Pen(Theme.WithAlpha(Theme.Muted, 0.5)) { DashPattern = new float[] { 3, 3 } })
            {
                g.DrawLine(chPen, cx, PT, cx, volBot);
                if (m.Y <= PT + priceH) g.DrawLine(chPen, PL, m.Y, W - PR, m.Y);
            }
            // price under the cursor, on the right axis
            if (m.Y <= PT + priceH)
            {
                double cursorPrice = LogScale
                    ? Math.Pow(10, phi - (m.Y - PT) / priceH * (phi - plo))
                    : phi - (m.Y - PT) / priceH * (phi - plo);
                using var tagBrush = new SolidBrush(Theme.Trace);
                g.DrawString(Fmt.Price(cursorPrice), axisFont, tagBrush, W - PR + 5, m.Y - 5);
            }

            double prevC = idx > 0 ? data[idx - 1].C : d.C;
            double chg = prevC == 0 ? 0 : (d.C - prevC) / prevC * 100;
            bool up = d.C >= d.O;
            var lines = new List<(string, Color, Font)>
            {
                (Axis.Long(d.Date) is { Length: > 0 } ds ? ds : $"session #{idx}", Theme.Txt, Theme.Mono(8f, FontStyle.Bold)),
                ($"O {Fmt.Num(d.O)}   H {Fmt.Num(d.H)}", Theme.Muted, Theme.Mono(7.5f)),
                ($"L {Fmt.Num(d.L)}   C {Fmt.Num(d.C)}", up ? Theme.Buy : Theme.Sell, Theme.Mono(7.5f)),
                ($"{(chg >= 0 ? "+" : "")}{chg:0.00}%   vol {FmtVol(d.V)}", Theme.Muted, Theme.Mono(7.5f)),
            };
            // chip goes opposite the cursor; drop it below the synthetic badge when they'd collide
            bool chipLeft = m.X > W / 2;
            float bx = chipLeft ? PL + 6 : W - PR - 170;
            Axis.Chip(g, lines, Math.Max(PL + 2, bx), PT + (Synthetic && chipLeft ? 26 : 4));
        }
    }
}
