namespace Tidewatch;

// Version & changelog window (the header version pill opens this).
public class ChangelogForm : Form
{
    public ChangelogForm()
    {
        Text = "What's new — Tidewatch";
        Icon = Theme.AppIcon;
        BackColor = Theme.Panel;
        ForeColor = Theme.Txt;
        Font = Theme.Disp(9f);
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(680, 640);
        MinimumSize = new Size(440, 360);
        KeyPreview = true;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Close(); };

        var box = new RichTextBox
        {
            Dock = DockStyle.Fill, ReadOnly = true, BorderStyle = BorderStyle.None,
            BackColor = Theme.Panel, ForeColor = Theme.Txt, Font = Theme.Disp(9.5f),
            Margin = new Padding(16),
        };
        Controls.Add(box);

        void Line(string text, Color color, float size, bool bold = false)
        {
            box.SelectionColor = color;
            box.SelectionFont = Theme.Disp(size, bold ? FontStyle.Bold : FontStyle.Regular);
            box.AppendText(text + "\n");
        }

        Line($"What's new — Tidewatch for Windows v{AppInfo.AppVersion}", Theme.Txt, 13f, bold: true);
        Line($"By {AppInfo.Author}. Version history for the desktop app — newest first. The HTML app keeps its own changelog.\n", Theme.Muted, 8.5f);
        foreach (var rel in AppInfo.Changelog)
        {
            Line($"v{rel.V}   {rel.Date}{(rel.Current ? "   — current" : "")}", Theme.Trace, 10.5f, bold: true);
            foreach (var n in rel.Notes) Line("  •  " + n, Theme.Txt, 9f);
            box.AppendText("\n");
        }
        box.SelectionStart = 0;
        box.ScrollToCaret();
    }
}

// "Data sources & free limits" + connectivity self-check, ported from the
// HTML app's collapsible section.
public class SourcesForm : Form
{
    readonly FlowLayoutPanel _results;
    readonly Button _runBtn;
    readonly Panel _prog = new();
    int _progPct; string _progText = "";
    readonly Func<string, string> _liveKeyLookup;   // current in-form key for a source
    // The provider round takes up to ~12s per provider, so the window is very
    // likely to be closed while it's still running. Without this, the check
    // resumed onto a disposed form and took the app down with it.
    readonly CancellationTokenSource _cts = new();

    public SourcesForm(Func<string, string> liveKeyLookup)
    {
        _liveKeyLookup = liveKeyLookup;
        FormClosing += (_, _) => { try { _cts.Cancel(); } catch { } };
        Disposed += (_, _) => _cts.Dispose();
        Text = "Data sources & free limits — Tidewatch";
        Icon = Theme.AppIcon;
        BackColor = Theme.Panel;
        ForeColor = Theme.Txt;
        Font = Theme.Disp(9f);
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(760, 700);
        MinimumSize = new Size(520, 420);
        KeyPreview = true;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Close(); };

        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(16) };
        Controls.Add(scroll);
        var stack = new TableLayoutPanel
        {
            Location = new Point(16, 16), AutoSize = true, ColumnCount = 1,
            GrowStyle = TableLayoutPanelGrowStyle.AddRows,
        };
        scroll.Controls.Add(stack);

        var table = new TableLayoutPanel { AutoSize = true, ColumnCount = 6, GrowStyle = TableLayoutPanelGrowStyle.AddRows };
        void Cell(string t, bool head = false, Color? c = null)
        {
            table.Controls.Add(new Label
            {
                Text = t, AutoSize = true, MaximumSize = new Size(240, 0),
                Font = Theme.Disp(8.5f, head ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = c ?? (head ? Theme.Txt : Theme.Muted),
                Margin = new Padding(0, 3, 14, 3),
            });
        }
        // "Used today" reads the persisted daily ledger, so it reflects every run
        // since local midnight — not just this session.
        string Used(string src, int? cap)
        {
            int n = Storage.QuotaUsedToday(src);
            return cap == null ? $"{n}" : $"{n} / {cap}";
        }
        Cell("Source", true); Cell("Free?", true); Cell("Free daily limit", true); Cell("Rate", true); Cell("Used today", true); Cell("Usable for wave analysis?", true);
        Cell("Demo (built-in)"); Cell("Free", c: Theme.Buy); Cell("Unlimited (offline)"); Cell("—"); Cell("—"); Cell("Synthetic — for trying the tool");
        Cell("Twelve Data"); Cell("Free", c: Theme.Buy); Cell("800 requests/day"); Cell("8/min"); Cell(Used("twelvedata", 800), c: Theme.Trace); Cell("Yes — best for screening a universe; split-adjusted");
        Cell("Massive"); Cell("Free", c: Theme.Buy); Cell("No daily cap"); Cell("5/min"); Cell(Used("massive", null), c: Theme.Trace); Cell("Yes — end-of-day, 2 years, split-adjusted; builds the Penny stocks universe and the market list momentum is ranked against");
        Cell("Financial Modeling Prep"); Cell("Free", c: Theme.Buy); Cell("250 requests/day"); Cell("no fixed/min"); Cell(Used("fmp", 250), c: Theme.Trace); Cell("Yes — ~5 years of end-of-day US history (FMP's /stable API)");
        Cell("Alpha Vantage"); Cell("Partly", c: Theme.Hold); Cell("25 requests/day"); Cell("5/min"); Cell(Used("alphavantage", 25), c: Theme.Trace); Cell("Watchlists only — latest 100 sessions, not split-adjusted");
        Cell("Finnhub"); Cell("Partly", c: Theme.Hold); Cell("60/min, no daily cap"); Cell("60/min"); Cell(Used("finnhub", null), c: Theme.Trace); Cell("No — historical candles are premium (403 on free keys); only quotes are free");
        stack.Controls.Add(table);

        stack.Controls.Add(new Label
        {
            Text = "Limits checked against provider docs and live endpoints, November 2026 — free tiers and endpoints drift, so re-check them " +
                   "against each provider's current docs before trusting a number here. \"Used today\" is Tidewatch's own " +
                   "tally of requests it has sent since local midnight; it resets at midnight and is an estimate, not the " +
                   "provider's official count. For the Discover screener, Twelve Data (800/day) is the practical free " +
                   "choice; FMP (250/day) also works. Alpha Vantage's 25/day and 100-session history suit a short watchlist only.",
            AutoSize = true, MaximumSize = new Size(660, 0), ForeColor = Theme.Faint,
            Font = Theme.Disp(8f), Margin = new Padding(0, 8, 0, 12),
        });

        _runBtn = new Button { Text = "Run connectivity self-check", AutoSize = true, Margin = new Padding(0, 0, 0, 6) };
        Theme.StyleButton(_runBtn, primary: true);
        _runBtn.Click += async (_, _) => await RunSelfCheck();
        stack.Controls.Add(_runBtn);

        stack.Controls.Add(new Label
        {
            Text = "Tests the engine, saved-key storage, and whether each data provider is reachable with your saved key.",
            AutoSize = true, MaximumSize = new Size(660, 0), ForeColor = Theme.Faint,
            Font = Theme.Disp(8f), Margin = new Padding(0, 0, 0, 8),
        });

        // progress — same custom-drawn bar as the main window's scan progress
        _prog.Size = new Size(560, 26); _prog.Margin = new Padding(0, 0, 0, 4); _prog.Visible = false;
        _prog.Paint += (_, e) =>
        {
            var g = e.Graphics;
            var barRect = new Rectangle(2, 4, _prog.Width - 4, 6);
            using (var track = new SolidBrush(Theme.Hair)) g.FillRectangle(track, barRect);
            using (var fill = new SolidBrush(Theme.Trace))
                g.FillRectangle(fill, barRect.X, barRect.Y, (int)(barRect.Width * _progPct / 100.0), barRect.Height);
            using var b = new SolidBrush(Theme.Muted);
            g.DrawString(_progText, Theme.Mono(7.5f), b, 2, 13);
        };
        stack.Controls.Add(_prog);

        _results = new FlowLayoutPanel
        {
            AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false,
            Margin = new Padding(0),
        };
        stack.Controls.Add(_results);
    }

    bool Gone => IsDisposed || Disposing || _cts.IsCancellationRequested;

    void Prog(int done, int total, string note)
    {
        if (Gone) return;
        _prog.Visible = true;
        _progPct = total > 0 ? (int)Math.Round(100.0 * done / total) : 0;
        _progText = $"{done}/{total}{(note.Length > 0 ? " · " + note : "")}";
        _prog.Invalidate();
    }

    void Push(string label, string status, string msg)
    {
        if (Gone) return;
        Color c = status switch { "ok" => Theme.Buy, "warn" => Theme.Hold, "fail" => Theme.Sell, _ => Theme.Muted };
        string icon = status switch { "ok" => "✓", "warn" => "!", "fail" => "✕", _ => "…" };
        _results.Controls.Add(new Label
        {
            Text = $"{icon}  {label} — {msg}", AutoSize = true, MaximumSize = new Size(660, 0),
            ForeColor = c, Font = Theme.Disp(8.5f), Margin = new Padding(0, 2, 0, 2),
            // provider messages quote endpoints and key hints; a stray "&" in one of them
            // would otherwise be eaten as a mnemonic — see Theme.NoMnemonics
            UseMnemonic = false,
        });
    }

    // "Data sources & free limits" is a literal ampersand — see Theme.NoMnemonics.
    protected override void OnLoad(EventArgs e) { base.OnLoad(e); Theme.NoMnemonics(this); }

    async Task RunSelfCheck()
    {
        _results.Controls.Clear();
        _runBtn.Enabled = false;
        string prev = _runBtn.Text;
        _runBtn.Text = "Checking…";
        const int total = 10;   // engine + data checks + momentum + storage + demo + 5 providers
        int done = 0;
        Prog(done, total, "analysis engine…");
        try
        {
            // 1. Analysis engine — run a demo analysis end to end
            try
            {
                var s = Engine.GenerateDemoSeries("AAPL");
                var a = Engine.Analyze(s, 6, 1);
                if (!string.IsNullOrEmpty(a.Signal) && s.Count > 20)
                    Push("Analysis engine", "ok", $"working — sample run read a {PatternRecord.Word(a.Signal).ToLowerInvariant()} pattern");
                else Push("Analysis engine", "warn", "ran but produced an unexpected result");
            }
            catch (Exception ex) { Push("Analysis engine", "fail", $"error: {ex.Message}"); }
            Prog(++done, total, "data checks…");

            // 2. Data checks — a 1-for-10 reverse split planted mid-series must be flagged, at that bar
            try
            {
                var s = Engine.GenerateDemoSeries("AAPL");
                int mid = s.Count / 2;
                var planted = s.Select((p, i) => p with { Price = i < mid ? p.Price / 10 : p.Price }).ToList();
                if (Tape.Check(planted).Jumps.Any(j => j.I == mid && j.Split == "1:10"))
                    Push("Data checks", "ok", "working — a planted 1-for-10 reverse split was flagged");
                else Push("Data checks", "warn", "a planted split was not flagged where it was planted");
            }
            catch (Exception ex) { Push("Data checks", "fail", $"error: {ex.Message}"); }
            Prog(++done, total, "momentum…");

            // Momentum — a planted year must read back exactly, land in the right fifth, and leave the
            // count alone: the extra sessions Twelve Data now sends are cut before the engine sees them
            try
            {
                var c = Enumerable.Repeat(100.0, 300).ToArray();
                c[300 - 253] = 80; c[300 - 22] = 120; c[299] = 126;
                var m = Momentum.Of(c);
                var v = Momentum.View(new MomentumFacts { Have = 300, Ret = m.Ret, Last = m.Last }, true,
                    new MarketRef(Enumerable.Range(0, 1000).Select(i => i / 1000.0).ToArray(), null, false), null, false);
                var year = Momentum.DemoYear("AAPL");
                var cut = Providers.WaveBars("twelvedata", year.GetRange(year.Count - 260, 260), false);
                bool same = cut.Count == 240 && cut[0].Price == year[^240].Price;
                if (Math.Abs(m.Ret!.Value - 0.5) < 1e-9 && Math.Abs(m.Last!.Value - 0.05) < 1e-9 && v.Rank == 50 && v.Fifth == 2 && same)
                    Push("Momentum", "ok", "working — a planted year read back as +50%, in the middle fifth, and the wave count did not see the extra days");
                else Push("Momentum", "warn", "a planted year did not read back as planted");
            }
            catch (Exception ex) { Push("Momentum", "fail", $"error: {ex.Message}"); }
            Prog(++done, total, "saved-key storage…");

            // 2. Saved-key storage
            try
            {
                Storage.SaveKey("selftest", "1");
                bool ok = Storage.LoadKey("selftest") == "1";
                Storage.ClearKey("selftest");
                Push("Saved-key storage", ok ? "ok" : "warn",
                    ok ? "available — remembered keys will persist on this device" : "unexpected read-back");
            }
            catch { Push("Saved-key storage", "warn", "blocked here — keys won't persist"); }
            Prog(++done, total, "demo data…");

            // 3. Demo path
            Push("Demo data (offline)", "ok", "always available — use this source if live providers fail");
            done++;

            // 4. Each live provider: a tiny real request with whatever key we have
            foreach (var src in new[] { "twelvedata", "massive", "fmp", "alphavantage", "finnhub" })
            {
                if (Gone) return;
                var p = Providers.Get(src);
                Prog(done, total, $"testing {p.Label}…");
                string key = Storage.LoadKey(src);
                if (string.IsNullOrEmpty(key)) key = _liveKeyLookup(src);
                if (p.NeedsKey && string.IsNullOrEmpty(key))
                {
                    Push(p.Label, "warn", "no saved key to test — select it, paste a key, tick \"remember\", then re-run");
                    done++;
                    continue;
                }
                try
                {
                    using var cts = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token);
                    cts.CancelAfter(TimeSpan.FromSeconds(12));
                    Storage.AddQuota(src, 1);   // the probe itself spends a request
                    var series = await Providers.FetchSeries(src, "AAPL", key, ct: cts.Token);
                    if (Gone) return;
                    if (series.Count > 20) Push(p.Label, "ok", $"reachable — returned {series.Count} sessions for AAPL");
                    else if (series.Count > 0) Push(p.Label, "warn", $"responded but only {series.Count} points — possible partial data or rate limit");
                    else Push(p.Label, "warn", "responded with no usable data (often a quota or key issue)");
                }
                catch (OperationCanceledException) { Push(p.Label, "fail", "timed out after 12s — host unreachable or blocking requests"); }
                catch (Exception ex)
                {
                    string m = ex.Message;
                    string hint = System.Text.RegularExpressions.Regex.IsMatch(m, "quota|limit|429", System.Text.RegularExpressions.RegexOptions.IgnoreCase) ? " — likely a daily/minute quota"
                        : System.Text.RegularExpressions.Regex.IsMatch(m, "key|apikey|invalid|unauthor", System.Text.RegularExpressions.RegexOptions.IgnoreCase) ? " — likely an invalid or expired key"
                        : System.Text.RegularExpressions.Regex.IsMatch(m, "socket|network|resolve|timed out|connection", System.Text.RegularExpressions.RegexOptions.IgnoreCase) ? " — host unreachable or offline"
                        : "";
                    Push(p.Label, "fail", m + hint);
                }
                done++;
            }

            Push("Summary", "ok", "If Engine + Demo are healthy, the app itself is fine — any provider failures above are about that service or your key, not Tidewatch.");
        }
        finally
        {
            if (!Gone)
            {
                _prog.Visible = false;
                _runBtn.Enabled = true;
                _runBtn.Text = prev;
            }
        }
    }
}
