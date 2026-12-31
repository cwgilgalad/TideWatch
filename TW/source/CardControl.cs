using System.Drawing.Drawing2D;

namespace Tidewatch;

// One result card in the grid: symbol, price, signal badge, wave position,
// pattern-fit bar — or a fetch error. Click (or Enter/Space when focused)
// bubbles up via CardClicked.
public class CardControl : Control
{
    public ScanResult Result;
    public event Action<ScanResult>? CardClicked;
    bool _hover;

    public CardControl(ScanResult r)
    {
        Result = r;
        DoubleBuffered = true;
        BackColor = Theme.Bg;
        // 22px taller than it was, to carry the sparkline. A chart scanner whose
        // result cards had no chart made you open every one to triage it.
        // 22px taller again for the risk line: a triage card that shows the fit but
        // not what the setup pays made you open every one anyway.
        // 24px taller again (v1.25.0) for the momentum strip: which stocks, above where this one stands.
        // 66px taller again (v1.26.0) for the record: both tests of this kind of pattern, and what the
        // longer one found. It used to be one figure squeezed beside the badge, or dropped.
        Size = new Size(330, 262);
        Cursor = Cursors.Hand;
        Margin = new Padding(6);
        TabStop = true;
        SetStyle(ControlStyles.Selectable, true);

        // A grid of cards is the app's primary content; it should be reachable
        // and readable without a mouse.
        AccessibleRole = AccessibleRole.PushButton;
        AccessibleName = NameOf(r);
        AccessibleDescription = "Open the detail view for this result.";
    }

    static string NameOf(ScanResult r) => r.Error != null
            ? $"{r.Sym}: error, {r.Error}"
            : $"{r.Sym}, {PatternRecord.Word(r.A!.Signal).ToLowerInvariant()}, pattern fit {Math.Round(r.A.Confidence * 100)}. {r.A.WavePosition}"
              + (r.Mom != null ? "." + MomentumArt.Spoken(r.View) : "")
              + (r.A.Risk is { Live: true, Rr: not null } k
                 ? $" Stop {Fmt.Num(k.Stop)}, target {Fmt.Num(k.Target!.Value)}, reward to risk {Fmt.ToFixed(k.Rr!.Value, 1)} to 1." : "")
              + (r.A.Evidence is { } ev ? $" {PatternRecord.Found(ev.Setup)}, 1990 to 2015." : "")
              + (Flags(r) is { Count: > 0 } fl ? $" Data check: {string.Join(", ", fl.Select(f => f.Text.ToLowerInvariant()))}." : "");

    /// <summary>The card's flags, in the order the HTML card shows them: CHANGED since the last scan
    /// (since v1.20.0, violet: about the count), then the data checks (since v1.18.0; amber is the
    /// app's caution colour, Penny is a fact and stays muted).</summary>
    internal static List<(string Text, Color Ink)> Flags(ScanResult r)
    {
        var f = new List<(string, Color)>();
        if (r.Since != null) f.Add(("CHANGED", Theme.Sub));
        if (r.Tape is not { } t) return f;
        if (t.Jumps.Count > 0) f.Add(("JUMP", Theme.Hold));
        if (t.Thin) f.Add(("THIN", Theme.Hold));
        if (t.Penny) f.Add(("PENNY", Theme.Muted));
        return f;
    }

    /// <summary>Re-read the accessible text after the result gains a live quote or a new rank.</summary>
    public void RefreshText()
    {
        AccessibleName = NameOf(Result);
        if (Result.Quote is { Price: > 0 } q)
            AccessibleDescription = $"Live quote {Fmt.Num(q.Price)}" + (Result.QuoteRead is { State: not "between" } rd ? $", {rd.Text}." : ".") +
                                    " Open the detail view for this result.";
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Focus(); }
    protected override void OnClick(EventArgs e) { base.OnClick(e); CardClicked?.Invoke(Result); }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Enter or Keys.Space || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Enter or Keys.Space)
        {
            CardClicked?.Invoke(Result);
            e.Handled = true;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = Result;
        Color edge = r.Error != null ? Theme.Hold : Theme.SignalColor(r.A!.Signal);
        bool lit = _hover || Focused;

        var rect = new RectangleF(1, 1, Width - 2, Height - 2);
        using (var path = Theme.RoundedRect(rect, 8))
        {
            using var bg = new SolidBrush(lit ? Theme.PanelLit : Theme.Panel);
            g.FillPath(bg, path);
            using var border = new Pen(Focused ? Theme.Trace : lit ? Theme.Faint : Theme.Hair, Focused ? 1.6f : 1f);
            g.DrawPath(border, path);
        }
        // colored signal edge
        using (var edgeBrush = new SolidBrush(edge))
            g.FillRectangle(edgeBrush, 1, 10, 3, Height - 20);

        // Fonts here are process-wide cached instances (see Theme) — do not dispose.
        var symFont = Theme.Disp(12.5f, FontStyle.Bold);
        var monoFont = Theme.Mono(9.5f);
        var smallFont = Theme.Disp(8.5f);
        using var txtBrush = new SolidBrush(Theme.Txt);
        using var mutedBrush = new SolidBrush(Theme.Muted);

        float x = 16, y = 10;
        if (r.Error != null)
        {
            g.DrawString(r.Sym, symFont, txtBrush, x, y);
            using var holdBrush = new SolidBrush(Theme.Hold);
            var errRect = new RectangleF(x, y + 30, Width - x - 12, Height - y - 40);
            g.DrawString("⚠ " + r.Error, smallFont, holdBrush, errRect);
            return;
        }

        var a = r.A!;
        g.DrawString(r.Sym, symFont, txtBrush, x, y);
        float symW = g.MeasureString(r.Sym, symFont).Width;
        // the price: the last close, or a live quote when the option fetched one (since v1.22.0)
        float priceEnd;
        if (r.Quote is { Price: > 0 } q)
        {
            double last = a.CurrentPrice, ch = (q.Price - last) / last * 100;
            string lp = Fmt.Price(q.Price), lc = (ch >= 0 ? "+" : "\u2212") + Fmt.ToFixed(Math.Abs(ch), 2) + "%";
            using (var dot = new SolidBrush(Theme.Buy)) g.FillEllipse(dot, x + symW + 8, y + 9, 6, 6);
            float px0 = x + symW + 18;
            g.DrawString(lp, monoFont, txtBrush, px0, y + 4);
            float lw = g.MeasureString(lp, monoFont).Width;
            using (var chb = new SolidBrush(ch >= 0 ? Theme.Buy : Theme.Sell)) g.DrawString(lc, monoFont, chb, px0 + lw, y + 4);
            priceEnd = px0 + lw + g.MeasureString(lc, monoFont).Width;
        }
        else
        {
            string priceTxt = Fmt.Price(a.CurrentPrice);
            g.DrawString(priceTxt, monoFont, mutedBrush, x + symW + 8, y + 4);
            priceEnd = x + symW + 8 + g.MeasureString(priceTxt, monoFont).Width;
        }

        // Data-check flags (since v1.18.0), right-aligned on the top row. Amber is the app's caution
        // colour and never a signal here; Penny is a fact, not a warning, so it stays muted.
        float right = Width - 12;
        var flags = Flags(r);
        if (flags.Count > 0)
        {
            var flagFont = Theme.Mono(7f, FontStyle.Bold);
            for (int fi = flags.Count - 1; fi >= 0; fi--)
            {
                var (txt, ink) = flags[fi];
                var fsz = g.MeasureString(txt, flagFont);
                var frect = new RectangleF(right - fsz.Width - 6, y + 3, fsz.Width + 6, 16);
                using var fpath = Theme.RoundedRect(frect, 4);
                using var fpen = new Pen(ink == Theme.Muted ? Theme.Hair2 : Theme.WithAlpha(ink, 0.45));
                using var fbrush = new SolidBrush(ink);
                g.DrawPath(fpen, fpath);
                g.DrawString(txt, flagFont, fbrush, frect.X + 3, frect.Y + 2);
                right = frect.X - 4;
            }
        }

        // company name, right-aligned in what the price and the flags leave — a 100-name screen is
        // a wall of tickers otherwise
        string co = Universes.CompanyName(r.Sym);
        if (co.Length > 0 && right - priceEnd > 30)
        {
            var coFont = Theme.Disp(7.5f);
            using var faintBrush = new SolidBrush(Theme.Faint);
            g.DrawString(co, coFont, faintBrush,
                new RectangleF(priceEnd + 6, y + 1, right - priceEnd - 6, 14),
                new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Far, Trimming = StringTrimming.EllipsisCharacter });
        }

        // momentum, above the count: how the stock has done next to others, then where the count puts it
        MomentumArt.Strip(g, r.View, x, y + 26, Width - x - 12);
        using (var rule = new Pen(Theme.Hair)) g.DrawLine(rule, x, y + 46, Width - 12, y + 46);

        // which way the pattern points
        Color sc = Theme.SignalColor(a.Signal);
        string badge = PatternRecord.Word(a.Signal);
        var badgeFont = Theme.Disp(8.5f, FontStyle.Bold);
        var bs = g.MeasureString(badge, badgeFont);
        var brect = new RectangleF(x, y + 50, bs.Width + 22, 20);
        using (var bpath = Theme.RoundedRect(brect, 10))
        using (var bfill = new SolidBrush(Theme.WithAlpha(sc, 0.14)))
        using (var bpen = new Pen(Theme.WithAlpha(sc, 0.5)))
        using (var bbrush = new SolidBrush(sc))
        {
            g.FillPath(bfill, bpath);
            g.DrawPath(bpen, bpath);
            g.FillEllipse(bbrush, brect.X + 8, brect.Y + 7.5f, 5, 5);
            g.DrawString(badge, badgeFont, bbrush, brect.X + 16, brect.Y + 3);
        }

        // stage chip, next to the badge
        string? stage = a.Stage == "approaching" ? "approaching W5" : a.Stage == "complete" ? "W5 complete" : null;
        if (stage != null)
        {
            var chipFont = Theme.Mono(7.5f);
            var cs = g.MeasureString(stage, chipFont);
            var crect = new RectangleF(brect.Right + 6, y + 51, cs.Width + 12, 18);
            using var cpath = Theme.RoundedRect(crect, 9);
            using var cpen = new Pen(Theme.Hair);
            using var cbrush = new SolidBrush(Theme.Muted);
            g.DrawPath(cpen, cpath);
            g.DrawString(stage, chipFont, cbrush, crect.X + 6, crect.Y + 2);
        }

        // wave position + stage date
        string pos = a.WavePosition;
        string? dateNote = a.Stage == "approaching" && a.W4Date != null ? $" · wave-4 end {a.W4Date}"
                         : a.W5Date != null ? $" · 5th-wave end {a.W5Date}" : null;
        var posRect = new RectangleF(x, y + 76, Width - x - 12, 34);
        g.DrawString(pos + (dateNote ?? ""), smallFont, mutedBrush, posRect);

        // sparkline — the last stretch of closes, in the signal's colour, drawn
        // from the series the result already carries for the detail chart
        // y+112 clears the wave-position block (y+76, 34 tall) and ends at 144. The record takes
        // 149 to 209, which leaves the risk line (Height-44 = 218) and the fit bar (Height-22 = 240)
        // their own rooms — the six do not overlap at 262px.
        DrawSpark(g, r, sc, x, y + 112, Width - x - 12, 22);
        DrawRecord(g, a, x, y + 139, Width - 12);

        // Risk line — only for a live setup that has a ratio, matching the HTML card
        // exactly. A stop and a target are the two numbers that decide whether a match
        // is worth opening, and a ratio you can't compute is not worth a row of chrome.
        // Non-live and withheld-target setups say their piece in the detail view, which
        // has the room to explain WHY there is no ratio.
        var k = a.Risk;
        if (k != null && k.Live && k.Rr != null)
        {
            float riskY = Height - 44;
            using var faint2 = new SolidBrush(Theme.Faint);
            string stopTxt = "stop " + Fmt.Price(k.Stop), tgtTxt = "target " + Fmt.Price(k.Target!.Value);
            // The ratio is the one number here worth reading at a glance, so it gets
            // the readable colour and the right edge to itself.
            var rrFont = Theme.Mono(9.5f, FontStyle.Bold);
            string rrTxt = "R:R " + Fmt.ToFixed(k.Rr.Value, 1);
            float rrW = g.MeasureString(rrTxt, rrFont).Width;
            // The stop and the target step down a size rather than run under the ratio (v1.22.4). The card
            // is a fixed 330 px and these fonts are in points, so at 125% scaling, the Windows default on
            // most laptops, the text grows and the card does not: "target $210.68" lost its last digit to
            // "R:R 0.9". At 100% the 9.5 pt row fits whatever the prices, and nothing moves.
            float room = Width - x - 12 - rrW - 4, stopW = 0, tgtW = 0;
            Font riskFont = monoFont;
            foreach (float pt in new[] { 9.5f, 8.5f, 7.5f, 7f, 6.5f })
            {
                riskFont = Theme.Mono(pt);
                stopW = g.MeasureString(stopTxt, riskFont).Width;
                tgtW = g.MeasureString(tgtTxt, riskFont).Width;
                if (stopW + 10 + tgtW <= room) break;
            }
            // a smaller size sits on the same baseline as the ratio, not on its top edge
            float dy = rrFont.GetHeight(g) - riskFont.GetHeight(g);
            g.DrawString(stopTxt, riskFont, faint2, x, riskY + dy * 0.75f);
            g.DrawString(tgtTxt, riskFont, faint2, x + stopW + 10, riskY + dy * 0.75f);
            g.DrawString(rrTxt, rrFont, txtBrush, new RectangleF(x, riskY, Width - x - 12, 16), Theme.Right);
        }

        // pattern-fit bar (structural fit score, not a probability), coloured by how clean the
        // FIT is and by nothing else.
        int conf = (int)Math.Round(a.Confidence * 100);
        float barY = Height - 22, barW = Width - x - 82;
        Color fit = conf >= 65 ? Theme.Trace : conf >= 40 ? Theme.Sub : Theme.Faint;
        using (var track = new SolidBrush(Theme.Hair))
            g.FillRectangle(track, x, barY, barW, 6);
        using (var fill = new SolidBrush(fit))
            g.FillRectangle(fill, x, barY, barW * conf / 100f, 6);
        using (var fitBrush = new SolidBrush(conf < 40 ? Theme.Muted : fit))
            g.DrawString("Fit " + conf, monoFont, fitBrush, x + barW + 8, barY - 5);
    }

    /// <summary>The record of this kind of pattern (since v1.26.0): how often it went the way it points
    /// first, beside the market, in both tests, and what the longer one found. Plain ink, never a signal
    /// colour. The HTML card's block, in its words. False when something did not fit (the launch check
    /// asks, at every scaling).</summary>
    internal static bool DrawRecord(Graphics g, Analysis a, float x, float y, float right)
    {
        using var rule = new Pen(Theme.Hair);
        g.DrawLine(rule, x, y - 1, right, y - 1);
        using var txt = new SolidBrush(Theme.Txt);
        using var muted = new SolidBrush(Theme.Muted);
        using var faint = new SolidBrush(Theme.Faint);
        var head = Theme.Mono(7f); var body = Theme.Mono(8f); var bold = Theme.Mono(8f, FontStyle.Bold);
        if (a.Evidence is not { } ev)
        {
            g.DrawString("No setup, so there is no record to show.", Theme.Disp(8f), faint, x, y + 2);
            return true;
        }
        var lr = PatternRecord.Long[ev.Setup];
        float mid = right - 74;
        bool fits = true;
        void Row(float ry, string label, string pattern, string market, Font lf, Font pf, Brush lb, Brush pb)
        {
            fits &= g.MeasureString(label, lf).Width + g.MeasureString(pattern, pf).Width <= mid - x
                    && g.MeasureString(market, lf).Width <= right - mid;
            g.DrawString(label, lf, lb, x, ry);
            g.DrawString(pattern, pf, pb, new RectangleF(x, ry, mid - x, 16), Theme.Right);
            g.DrawString(market, lf, lb, new RectangleF(mid, ry, right - mid, 16), Theme.Right);
        }
        Row(y + 1, "Right way first", "pattern", "market", head, head, faint, faint);
        Row(y + 15, "2021–26", ev.N > 0 ? PatternRecord.Pct(ev.Rate!.Value) : "none seen", ev.N > 0 ? PatternRecord.Pct(ev.Base!.Value) : "", body, bold, muted, txt);
        Row(y + 29, "1990–2015", Fmt.ToFixed(lr.Right, 1) + "%", Fmt.ToFixed(lr.Market, 1) + "%", body, bold, muted, txt);
        // the verdict and its limit on one line: it steps down a size rather than lose its end at 125%, and
        // below 7 pt it says the limit in fewer words before it gets any smaller (150%, the longest verdict)
        string found = PatternRecord.Found(ev.Setup) + ", 1990–2015.";
        foreach (var (pt, limit) in new[] { (8f, "Surviving stocks only."), (7.5f, "Surviving stocks only."),
                     (7f, "Surviving stocks only."), (7f, "Survivors only."), (6.5f, "Survivors only."), (6f, "Survivors only.") })
        {
            var f = Theme.Disp(pt);
            float fw = g.MeasureString(found, f).Width;
            bool room = fw + g.MeasureString(limit, f).Width <= right - x;
            if (!room && pt > 6f) continue;
            fits &= room;
            g.DrawString(found, f, txt, x, y + 44);
            g.DrawString(limit, f, muted, x + fw, y + 44);
            break;
        }
        return fits;
    }

    /// <summary>The last ~64 closes as a plain polyline. Silent on a result with no
    /// series or a series too short to make a line, which is what an errored fetch
    /// and a one-point series both look like.</summary>
    static void DrawSpark(Graphics g, ScanResult r, Color color, float x, float y, float w, float h)
    {
        var s = r.Series;
        if (s == null || s.Count < 2 || w <= 4 || h <= 2) return;
        int n = Math.Min(s.Count, 64);
        int from = s.Count - n;
        double lo = double.MaxValue, hi = double.MinValue;
        for (int i = from; i < s.Count; i++)
        {
            double v = s[i].Price;
            if (v < lo) lo = v;
            if (v > hi) hi = v;
        }
        if (double.IsNaN(lo) || double.IsNaN(hi) || lo == double.MaxValue) return;
        if (hi - lo < 1e-9) { lo -= 0.5; hi += 0.5; }   // a dead-flat series still draws a line

        var pts = new PointF[n];
        for (int i = 0; i < n; i++)
        {
            double v = s[from + i].Price;
            pts[i] = new PointF(x + (float)(i / (double)(n - 1)) * w,
                                y + (float)(1 - (v - lo) / (hi - lo)) * h);
        }
        using var pen = new Pen(Theme.WithAlpha(color, 0.85), 1.4f)
        { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLines(pen, pts);
    }
}
