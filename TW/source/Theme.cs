using System.Drawing.Drawing2D;

namespace Tidewatch;

// The HTML app's palette, translated from its CSS custom properties. Keep these in
// step with the :root block in tidewatch-elliott-scanner.html — the two apps are meant
// to be the same product on two screens, and the palette is the most visible way that
// promise is kept or broken.
//
// Synthwave ground, trading-desk discipline (v1.11.0 / HTML v1.16.0). The rules that
// keep it a tool rather than a toy:
//   1. Neon lives on CHROME only — wordmark, primary action, active tab, chart traces.
//      Never on a number someone reads off a card.
//   2. The ground stays dark and LOW-CHROMA, so the data is the only saturated thing
//      on screen. That is why the data reads.
//   3. Gain/loss stay unmistakable. Neon is the brand accent and is deliberately NOT
//      Sell; Sell is a red that leans coral, so the two never trade places in a glance.
// GDI+ has no cheap text-shadow, so the Windows app carries the palette and the gradient
// on the primary action, and does not attempt the CSS glow. That is the port, by design.
public static class Theme
{
    public static readonly Color Bg = ColorTranslator.FromHtml("#080611");
    public static readonly Color Panel = ColorTranslator.FromHtml("#141024");
    public static readonly Color Panel2 = ColorTranslator.FromHtml("#0e0a1b");   // recessed: inputs, rail
    public static readonly Color Hair = ColorTranslator.FromHtml("#241c3d");
    public static readonly Color Hair2 = ColorTranslator.FromHtml("#342a56");
    public static readonly Color Txt = ColorTranslator.FromHtml("#ece9f7");
    public static readonly Color Muted = ColorTranslator.FromHtml("#9689b8");
    // Was #5d5285 (2.67:1 on a card) until v1.17.0. It carried text the palette rule reserved it from —
    // stop/target, dates, help, notes — so the token itself now passes AA: 4.74:1 on Panel, 5.13:1 on Bg.
    // Mirrors the CSS --faint.
    public static readonly Color Faint = ColorTranslator.FromHtml("#857aa9");
    public static readonly Color Buy = ColorTranslator.FromHtml("#25f0a4");
    public static readonly Color Sell = ColorTranslator.FromHtml("#ff4d63");
    public static readonly Color Hold = ColorTranslator.FromHtml("#ffb534");
    public static readonly Color Trace = ColorTranslator.FromHtml("#2ae0f0");
    public static readonly Color Sub = ColorTranslator.FromHtml("#b98cff");
    public static readonly Color Neon = ColorTranslator.FromHtml("#ff2d8f");     // brand accent, chrome only
    public static readonly Color OnAccent = ColorTranslator.FromHtml("#04161c"); // ink ON a Trace fill
    public static readonly Color TraceDim = ColorTranslator.FromHtml("#0b2a33"); // primary button ground
    public static readonly Color PanelLit = ColorTranslator.FromHtml("#1b1530"); // card under the cursor

    /// <summary>The app's icon at every size (since v1.24.0), or null if it cannot be read: a missing
    /// picture is no reason for a scanner not to start. Shared by every window for the life of the
    /// process, like the fonts below, so callers must NOT dispose it. It is read from a resource and
    /// not from the exe, because ExtractAssociatedIcon hands back one 32px picture, and a title bar
    /// wants 16 and a scaled taskbar 48.</summary>
    public static readonly Icon? AppIcon = LoadIcon();

    static Icon? LoadIcon()
    {
        try
        {
            using var s = typeof(Theme).Assembly.GetManifestResourceStream("Tidewatch.ico");
            return s == null ? null : new Icon(s);
        }
        catch { return null; }
    }

    // Space Grotesk / IBM Plex Mono aren't system fonts; Segoe + Consolas stand in.
    //
    // These are CACHED and shared for the life of the process. A card's OnPaint
    // wants half a dozen fonts, and a grid of 100 cards repaints on every scroll
    // tick — minting fresh Font objects there churned thousands of GDI handles a
    // second. Callers must therefore NOT dispose what they get back: treat the
    // return value as borrowed (no `using`).
    static readonly System.Collections.Concurrent.ConcurrentDictionary<(string, float, FontStyle), Font> FontCache = new();

    static Font Cached(string family, float size, FontStyle style) =>
        FontCache.GetOrAdd((family, size, style), k => new Font(k.Item1, k.Item2, k.Item3));

    public static Font Disp(float size, FontStyle style = FontStyle.Regular) => Cached("Segoe UI", size, style);
    public static Font Mono(float size, FontStyle style = FontStyle.Regular) => Cached("Consolas", size, style);

    // Shared, immutable-by-convention layout formats (also per-paint allocations before).
    public static readonly StringFormat Center = new() { Alignment = StringAlignment.Center };
    public static readonly StringFormat Right = new() { Alignment = StringAlignment.Far };

    public static Color SignalColor(string signal) => signal switch
    {
        "BUY" => Buy, "SELL" => Sell, _ => Hold,
    };

    public static Color WithAlpha(Color c, double opacity) =>
        Color.FromArgb((int)Math.Round(255 * Math.Clamp(opacity, 0, 1)), c);

    public static void StyleButton(Button b, bool primary = false)
    {
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderColor = primary ? Trace : Hair;
        b.FlatAppearance.BorderSize = 1;
        b.BackColor = primary ? TraceDim : Panel;
        b.ForeColor = primary ? Trace : Txt;
        b.Cursor = Cursors.Hand;
        b.UseVisualStyleBackColor = false;
    }

    /// <summary>The cyan-to-magenta rake the HTML app puts on its Scan button, which is the
    /// one place the two neons meet. GDI+ has no cheap text-shadow, so the Windows app does
    /// not chase the CSS glow — but the primary action is the product's signature control and
    /// a flat fill visibly is not it. Owner-drawn because a Button's BackColor cannot hold a
    /// gradient. Disabled state falls back to the flat ground so "busy" still reads.</summary>
    public static void StyleActionButton(Button b)
    {
        StyleButton(b, primary: true);
        b.FlatAppearance.BorderSize = 0;
        b.ForeColor = OnAccent;
        b.Paint += (s, e) =>
        {
            var btn = (Button)s!;
            var r = btn.ClientRectangle;
            if (r.Width <= 0 || r.Height <= 0) return;
            if (btn.Enabled)
            {
                using var brush = new LinearGradientBrush(r, Trace, Neon, LinearGradientMode.Horizontal)
                { InterpolationColors = new ColorBlend { Colors = new[] { Trace, Trace, Neon }, Positions = new[] { 0f, 0.42f, 1f } } };
                e.Graphics.FillRectangle(brush, r);
            }
            else
            {
                using var flat = new SolidBrush(TraceDim);
                e.Graphics.FillRectangle(flat, r);
            }
            TextRenderer.DrawText(e.Graphics, btn.Text, btn.Font, r,
                btn.Enabled ? OnAccent : Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };
    }

    public static void StyleInput(Control c)
    {
        c.BackColor = Panel2;
        c.ForeColor = Txt;
        if (c is TextBoxBase tb) tb.BorderStyle = BorderStyle.FixedSingle;
        if (c is ComboBox cb) { cb.FlatStyle = FlatStyle.Flat; cb.DropDownStyle = ComboBoxStyle.DropDownList; }
    }

    /// <summary>Stop WinForms eating literal ampersands. A Label or a ButtonBase treats
    /// "&amp;" as a mnemonic prefix, so "Invalidation &amp; targets" renders as "Invalidation
    /// targets" and "Procter &amp; Gamble" as "Procter Gamble" — the character silently
    /// vanishes and underlines the letter after it. Nothing in this app declares a mnemonic
    /// (every accelerator is a real shortcut key handled in code), so the whole behavior is
    /// cost with no benefit. Walk the tree once per form, after it is built.</summary>
    public static void NoMnemonics(Control root)
    {
        if (root is Label lb) lb.UseMnemonic = false;
        else if (root is ButtonBase bb) bb.UseMnemonic = false;
        foreach (Control c in root.Controls) NoMnemonics(c);
    }

    public static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        var p = new GraphicsPath();
        float d = radius * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}
