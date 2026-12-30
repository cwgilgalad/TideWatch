namespace Tidewatch;

// The app shell: Watchlist / Scan a Universe / Explore a Stock, a settings
// rail, the results grid, and the Explore chart — ported from the HTML app.
public partial class MainForm : Form
{
    // ---- state ----
    readonly Prefs _prefs = Storage.LoadPrefs();
    readonly List<ScanResult> _results = new();
    string _mode = "watchlist";
    CancellationTokenSource? _cts;
    bool _busy;
    bool _loading = true;    // suppress prefs-save while restoring

    static readonly string[] SrcKeys = { "demo", "twelvedata", "massive", "fmp", "alphavantage", "finnhub" };
    static readonly string[] UniKeys = { "dow30", "largecap", "leaders", "penny", "custom" };   // the universe list's order
    string CurrentUni() => UniKeys[Math.Clamp(_universe.SelectedIndex, 0, UniKeys.Length - 1)];
    static readonly Dictionary<string, int> SigRank = new() { ["SELL"] = 0, ["BUY"] = 1, ["HOLD"] = 2 };

    // ---- controls ----
    readonly Button _tabWatch = new(), _tabDiscover = new(), _tabExplore = new();
    readonly Panel _rail = new();
    /// The rail and the results, with a grip between them. Was a Dock=Left rail at a hard 336px
    /// with no way to reclaim the quarter of a 1366-wide laptop it took.
    readonly SplitContainer _split = new();
    MenuStrip _menu;
    readonly ComboBox _src = new();
    readonly Label _srcHelp = new();
    readonly Label _quotaLbl = new();
    readonly TextBox _apiKey = new();
    readonly CheckBox _remKey = new();
    readonly CheckBox _showKey = new();
    readonly Button _forgetKey = new();
    readonly TextBox _tickers = new();
    readonly TextBox _exSym = new();
    readonly DateTimePicker _exFrom = new(), _exTo = new();
    readonly ComboBox _universe = new();
    readonly Label _uniHelp = new();
    readonly TextBox _batch = new(), _offset = new();
    readonly TextBox _customTickers = new();
    readonly TrackBar _thr = new(), _depth = new();
    readonly Label _thrVal = new(), _depthVal = new();
    readonly ComboBox _stage = new();
    readonly DateTimePicker _from = new(), _to = new();
    readonly CheckBox _sigBuy = new(), _sigSell = new(), _sigHold = new();
    readonly CheckBox _strStrong = new(), _strModerate = new(), _strLow = new();
    readonly ComboBox _liq = new();                 // the liquidity filter (since v1.18.0)
    readonly CheckBox _noJumps = new();             // hide charts with a one-day jump
    readonly ComboBox _momAgainst = new();          // what momentum is ranked against (since v1.25.0)
    readonly Label _momHelp = new();
    readonly CheckBox _momTop = new(), _momMid = new(), _momBottom = new(), _momNone = new();
    readonly CheckBox _liveQuotes = new();          // a live quote on each card (since v1.22.0)
    static readonly double[] LiqValues = { 0, 1e5, 2.5e5, 1e6, 1e7 };
    readonly Button _run = new();
    readonly Dictionary<Control, string> _fieldTag = new();   // field panel -> visibility tag
    /// The API-key field. Hidden outright in Demo mode, which is the mode the app
    /// opens in: a field whose own placeholder says "not needed" has no business
    /// being the second most prominent thing on the screen. The HTML app does the
    /// same, in CSS.
    Control? _keyField;
    Panel? _customField;

    readonly Label _scanTitle = new(), _scanMeta = new();
    readonly ComboBox _sortSel = new();
    readonly Button _export = new();
    readonly Panel _progress = new();
    int _progressPct; string _progressText = "";
    readonly FlowLayoutPanel _grid = new();
    readonly Label _empty = new();

    readonly Panel _explorePanel = new();
    readonly Panel _scanbar = new();
    readonly Label _exHead = new(), _exNote = new();
    readonly FlowLayoutPanel _exTools = new(), _exStats = new();
    readonly CandleChartControl _exChart = new();
    readonly CheckBox _exSma20 = new(), _exSma50 = new(), _exLog = new(), _exWaves = new();
    // the call on the Explore window (since v1.19.0): badge, position, data checks, the way in
    readonly FlowLayoutPanel _exWave = new();
    readonly Label _exCall = new(), _exFlags = new();
    readonly Button _exFull = new();
    readonly MomentumStrip _exMom = new();          // momentum, above the call (since v1.25.0)
    ScanResult? _exResult;

    public MainForm()
    {
        Text = $"Tidewatch v{AppInfo.AppVersion} — Momentum and Elliott Wave Scanner";
        Icon = Theme.AppIcon;
        BackColor = Theme.Bg;
        ForeColor = Theme.Txt;
        Font = Theme.Disp(9f);
        MinimumSize = new Size(880, 620);
        // Clamp to the screen we're actually opening on. The old default (1280x820)
        // was taller than a 1366x768 laptop panel, so the bottom of the window —
        // including the run button on a narrow layout — opened off-screen; a size
        // restored from a bigger external monitor did the same.
        var work = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 800);
        Size = new Size(
            Math.Clamp(_prefs.WinW > 0 ? _prefs.WinW : 1280, MinimumSize.Width, Math.Max(MinimumSize.Width, work.Width)),
            Math.Clamp(_prefs.WinH > 0 ? _prefs.WinH : 820, MinimumSize.Height, Math.Max(MinimumSize.Height, work.Height)));
        StartPosition = FormStartPosition.CenterScreen;
        if (_prefs.WinMax) WindowState = FormWindowState.Maximized;
        KeyPreview = true;

        BuildHeader();
        BuildTabs();
        BuildSplit();     // the fill container both halves live in...
        BuildContent();   // ...content on the right...
        BuildRail();      // ...rail on the left
        FixDockOrder();
        _menu = BuildMenu();
        _menu.Dock = DockStyle.Top;
        Controls.Add(_menu);
        MainMenuStrip = _menu;

        LoadPrefsIntoUi();
        _loading = false;
        OnSrcChange();
        SetMode(_mode);

        Shown += (_, _) => FocusPrimaryField();
        FormClosing += (_, _) =>
        {
            try { _cts?.Cancel(); } catch { }
            _prefs.WinMax = WindowState == FormWindowState.Maximized;
            if (WindowState == FormWindowState.Normal) { _prefs.WinW = Width; _prefs.WinH = Height; }
            _prefs.RailHidden = RailHidden;
            if (!RailHidden && _split.SplitterDistance > 0) _prefs.RailW = _split.SplitterDistance;
            SavePrefsFromUi();
            Storage.FlushPrefs();   // prefs writes are debounced — force the last one out
        };
    }

    // ============================================================ layout

    Panel _header = new(), _tabsBar = new(), _content = new();
    /// One tooltip for the whole form. The rail's "? why" toggles and the header's
    /// notice all hang off it rather than minting a ToolTip apiece.
    readonly ToolTip _tips = new() { AutoPopDelay = 15000, InitialDelay = 400 };

    void BuildHeader()
    {
        // 92 -> 46. The disclaimer used to be four sentences of grey text across
        // the full width, permanently, above the product — the same fault the HTML
        // app had. It is one clickable line now, with the whole notice a click
        // away. It stays on every screen: this is a financial tool and the notice
        // is not decoration. It simply no longer opens the app.
        _header = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = Theme.Bg, Padding = new Padding(16, 8, 16, 0) };
        var logo = new Label
        {
            Text = "Tidewatch", Font = Theme.Disp(16f, FontStyle.Bold), ForeColor = Theme.Trace,
            AutoSize = true, Location = new Point(14, 8),
        };
        var tag = new Label
        {
            Text = "// momentum and elliott-wave scanner", Font = Theme.Mono(8.5f), ForeColor = Theme.Faint,
            AutoSize = true, Location = new Point(logo.PreferredWidth + 24, 17),
        };
        var verPill = new Button
        {
            Text = "v" + AppInfo.AppVersion, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Font = Theme.Mono(8f),
        };
        Theme.StyleButton(verPill);
        verPill.TabStop = false;
        verPill.Click += (_, _) => { using var f = new ChangelogForm(); f.ShowDialog(this); };
        var disclaimer = new Label
        {
            Text = "Not investment advice", Font = Theme.Disp(8.2f), ForeColor = Theme.Hold,
            AutoSize = true, Location = new Point(0, 13), Cursor = Cursors.Hand,
            BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(7, 3, 7, 3),
        };
        _tips.SetToolTip(disclaimer, "Click to read the whole notice");
        disclaimer.Click += (_, _) => MessageBox.Show(this, AppInfo.Disclaimer,
            "Tidewatch — what this tool does and does not claim", MessageBoxButtons.OK, MessageBoxIcon.Information);
        _header.Controls.AddRange(new Control[] { logo, tag, verPill, disclaimer });
        _header.Resize += (_, _) =>
        {
            verPill.Location = new Point(_header.ClientSize.Width - verPill.Width - 16, 12);
            // sits to the LEFT of the version pill, so neither can be pushed off a
            // narrow window — the minimum width is 880 and both fit at it
            disclaimer.Location = new Point(Math.Max(tag.Right + 16, verPill.Left - disclaimer.PreferredWidth - 14), 13);
        };
        Controls.Add(_header);
    }

    void BuildTabs()
    {
        _tabsBar = new Panel { Dock = DockStyle.Top, Height = 42, BackColor = Theme.Bg, Padding = new Padding(16, 0, 16, 0) };
        void Tab(Button b, string text, string mode, int x)
        {
            b.Text = text;
            b.Size = new Size(150, 32);
            b.Location = new Point(x, 4);
            Theme.StyleButton(b);
            b.Click += (_, _) => SetMode(mode);
            _tabsBar.Controls.Add(b);
        }
        Tab(_tabWatch, "Watchlist", "watchlist", 16);
        Tab(_tabDiscover, "Scan a Universe", "discover", 172);
        Tab(_tabExplore, "Explore a Stock", "explore", 328);
        Controls.Add(_tabsBar);
    }

    /// <summary>One labelled control in the rail, with an optional one-line gist
    /// under it and an optional essay behind a "?".</summary>
    /// <param name="help">The one-line gist. Always on screen.</param>
    /// <param name="why">The long explanation, shown only when the "?" is pressed.
    /// Before this existed every field carried its essay permanently — the
    /// reversal-threshold field alone ran eighty words — so the rail read as
    /// documentation with inputs embedded in it rather than as a control panel.</param>
    Panel Field(string label, Control input, string? help, string tag, string? why = null)
    {
        var p = new Panel { Width = 300, AutoSize = true, Padding = new Padding(0, 6, 0, 4) };
        int y = 0;
        if (label.Length > 0)
        {
            var l = new Label
            {
                Text = label, Font = Theme.Disp(8f, FontStyle.Bold), ForeColor = Theme.Muted,
                AutoSize = true, Location = new Point(0, y),
            };
            p.Controls.Add(l);
            y += 18;
        }
        input.Location = new Point(0, y);
        if (input.Width < 40 || input is ComboBox or TextBox) input.Width = 296;
        p.Controls.Add(input);
        y += input.Height + 4;
        if (help != null)
        {
            var h = new Label
            {
                Name = "fieldhelp",
                Text = help, Font = Theme.Disp(7.5f), ForeColor = Theme.Faint,
                AutoSize = true, MaximumSize = new Size(296, 0), Location = new Point(0, y),
            };
            p.Controls.Add(h);
            y += h.PreferredHeight + 3;
        }
        if (why != null)
        {
            var body = new Label
            {
                Name = "fieldwhybody",
                Text = why, Font = Theme.Disp(7.5f), ForeColor = Theme.Faint, Visible = false,
                AutoSize = true, MaximumSize = new Size(286, 0), Location = new Point(10, y + 22),
            };
            var toggle = new Label
            {
                Name = "fieldwhy",
                Text = "? why", Font = Theme.Mono(7.5f), ForeColor = Theme.Faint,
                AutoSize = true, Location = new Point(0, y), Cursor = Cursors.Hand,
            };
            _tips.SetToolTip(toggle, "Explain what this control changes");
            toggle.Click += (_, _) =>
            {
                body.Visible = !body.Visible;
                toggle.ForeColor = body.Visible ? Theme.Trace : Theme.Faint;
                // AutoSize on the panel does not re-measure when a child's
                // visibility flips, so the rail is told to lay out again.
                p.PerformLayout();
                (p.Parent as Control)?.PerformLayout();
            };
            p.Controls.Add(toggle);
            p.Controls.Add(body);
        }
        _fieldTag[p] = tag;
        return p;
    }

    // "Data sources & free limits · self-check" is a literal ampersand, not a mnemonic.
    // See Theme.NoMnemonics.
    protected override void OnLoad(EventArgs e) { base.OnLoad(e); Theme.NoMnemonics(this); }

    void BuildRail()
    {
        _rail.Dock = DockStyle.Fill;
        _rail.AutoScroll = true;
        _rail.BackColor = Theme.Panel;
        _rail.Padding = new Padding(12, 8, 4, 16);
        _split.Panel1.Controls.Add(_rail);

        var stack = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true,
            Location = new Point(12, 8),
        };
        _rail.Controls.Add(stack);

        // data source
        Theme.StyleInput(_src);
        _src.Items.AddRange(new object[]
        {
            "Demo — synthetic, offline, unlimited",
            "Twelve Data — free 800/day · 8/min",
            "Massive — free 5/min · end-of-day, 2 years",
            "Financial Modeling Prep — free 250/day",
            "Alpha Vantage — free 25/day · 100 sessions",
            "Finnhub — paid plan needed for history",
        });
        _src.SelectedIndex = 0;
        _src.SelectedIndexChanged += (_, _) => { OnSrcChange(); SavePrefsFromUi(); };
        var srcField = Field("Data source", _src, null, "");
        _srcHelp.Font = Theme.Disp(7.5f); _srcHelp.ForeColor = Theme.Faint;
        _srcHelp.AutoSize = true; _srcHelp.MaximumSize = new Size(296, 0);
        _srcHelp.Location = new Point(0, srcField.Controls[1].Bottom + 4);
        srcField.Controls.Add(_srcHelp);
        _srcHelp.SizeChanged += (_, _) => _quotaLbl.Location = new Point(0, _srcHelp.Bottom + 3);
        _quotaLbl.Font = Theme.Mono(7.5f); _quotaLbl.ForeColor = Theme.Trace;
        _quotaLbl.AutoSize = true; _quotaLbl.MaximumSize = new Size(296, 0);
        _quotaLbl.Location = new Point(0, _srcHelp.Bottom + 3);
        _quotaLbl.Cursor = Cursors.Hand;
        var quotaTip = new ToolTip { AutoPopDelay = 12000, InitialDelay = 400 };
        quotaTip.SetToolTip(_quotaLbl,
            "Tidewatch's own tally of requests sent to this provider since local midnight.\n" +
            "It survives restarts and resets at midnight, so paging a universe across\n" +
            "several runs no longer silently overshoots a free daily cap.\n\n" +
            "Click to reset the tally for this provider (e.g. after a plan upgrade).");
        _quotaLbl.Click += (_, _) =>
        {
            if (CurrentSrc() == "demo") return;
            if (MessageBox.Show(this, $"Reset Tidewatch's request tally for {Providers.Get(CurrentSrc()).Label} back to zero for today?\n\n" +
                    "This only clears Tidewatch's own bookkeeping — it does not change anything at the provider.",
                    "Reset today's tally", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            { Storage.ResetQuota(CurrentSrc()); UpdateQuotaLabel(); }
        };
        srcField.Controls.Add(_quotaLbl);
        stack.Controls.Add(srcField);

        // API key
        Theme.StyleInput(_apiKey);
        _apiKey.UseSystemPasswordChar = true;   // a key is a credential; don't paint it on screen
        var keyField = Field("API key", _apiKey,
            "Sent only to the chosen provider.", "",
            why: "If you tick \"remember\", the key is saved in your Windows profile, encrypted with Windows' own data " +
                 "protection for your account on this PC, and auto-fills when you pick that source.");
        _keyField = keyField;
        _showKey.Text = "Show"; _showKey.Font = Theme.Disp(7.5f); _showKey.ForeColor = Theme.Muted;
        _showKey.AutoSize = true;
        _showKey.CheckedChanged += (_, _) => _apiKey.UseSystemPasswordChar = !_showKey.Checked;
        _remKey.Text = "Remember this key on this device";
        _remKey.Font = Theme.Disp(8f); _remKey.ForeColor = Theme.Muted; _remKey.AutoSize = true;
        _remKey.Location = new Point(0, _apiKey.Bottom + 4);
        _showKey.Location = new Point(232, _apiKey.Bottom + 4);
        _forgetKey.Text = "Forget saved key"; _forgetKey.AutoSize = true; _forgetKey.Visible = false;
        Theme.StyleButton(_forgetKey);
        _forgetKey.Font = Theme.Disp(7.5f);
        _forgetKey.Location = new Point(0, _remKey.Bottom + 26);
        keyField.Controls.Add(_remKey);
        keyField.Controls.Add(_showKey);
        keyField.Controls.Add(_forgetKey);
        // Reflow the help block below the controls added above. Looked up BY NAME:
        // this used to find the label by matching the prose printed on it
        // (l.Text.StartsWith("Keys are")), so rewording the help crashed the app on
        // launch with "Sequence contains no matching element" — which is exactly
        // what happened when this release shortened it.
        _forgetKey.Top = _remKey.Bottom + 2;
        var keyHelp = keyField.Controls.Find("fieldhelp", false).FirstOrDefault();
        var keyWhy = keyField.Controls.Find("fieldwhy", false).FirstOrDefault();
        var keyWhyBody = keyField.Controls.Find("fieldwhybody", false).FirstOrDefault();
        if (keyHelp != null) keyHelp.Top = _forgetKey.Bottom + 4;
        if (keyWhy != null) keyWhy.Top = (keyHelp?.Bottom ?? _forgetKey.Bottom) + 3;
        if (keyWhyBody != null) keyWhyBody.Top = (keyWhy?.Bottom ?? _forgetKey.Bottom) + 3;
        _remKey.CheckedChanged += (_, _) =>
        {
            if (_loading) return;
            string src = CurrentSrc(), key = _apiKey.Text.Trim();
            if (_remKey.Checked) { if (key.Length > 0) Storage.SaveKey(src, key); }
            else Storage.ClearKey(src);
            SyncForgetBtn();
        };
        _apiKey.TextChanged += (_, _) =>
        {
            if (_loading || !_remKey.Checked) return;
            string k = _apiKey.Text.Trim();
            if (k.Length > 0) Storage.SaveKey(CurrentSrc(), k); else Storage.ClearKey(CurrentSrc());
            SyncForgetBtn();
        };
        _forgetKey.Click += (_, _) =>
        {
            Storage.ClearKey(CurrentSrc());
            _apiKey.Text = ""; _remKey.Checked = false; SyncForgetBtn();
        };
        stack.Controls.Add(keyField);

        // a live quote on each card (since v1.22.0, opt in)
        _liveQuotes.Text = "Live quote on each card";
        _liveQuotes.Font = Theme.Disp(8f); _liveQuotes.ForeColor = Theme.Muted; _liveQuotes.AutoSize = true;
        _liveQuotes.CheckedChanged += (_, _) => SavePrefsFromUi();
        stack.Controls.Add(Field("", _liveQuotes, "After a scan, one request per card at your source's pace.", "scan"));

        // watchlist
        Theme.StyleInput(_tickers);
        _tickers.TextChanged += (_, _) => SavePrefsFromUi();
        stack.Controls.Add(Field("Watchlist", _tickers, "Comma- or space-separated tickers.", "watchlist"));

        // explore
        Theme.StyleInput(_exSym);
        _exSym.TextChanged += (_, _) => SavePrefsFromUi();
        stack.Controls.Add(Field("Ticker", _exSym, "One symbol to chart in detail.", "explore"));
        StyleDate(_exFrom); StyleDate(_exTo);
        stack.Controls.Add(Field("From (optional)", _exFrom, "Chart window start.", "explore"));
        stack.Controls.Add(Field("To (optional)", _exTo, "Blank = most recent ~1 year.", "explore"));

        // discover
        Theme.StyleInput(_universe);
        _universe.Items.AddRange(new object[] { "Dow 30 (bundled)", "Large-cap sample (bundled)", "Momentum leaders · top fifth of the US market", "Penny stocks · under $5, liquid (Massive)", "Custom list →" });
        _universe.SelectedIndex = 0;
        _universe.SelectedIndexChanged += (_, _) => { UpdateUniverseHelp(); SavePrefsFromUi(); };
        var uniField = Field("Universe to screen", _universe, null, "discover");
        _uniHelp.Font = Theme.Disp(7.5f); _uniHelp.ForeColor = Theme.Faint;
        _uniHelp.AutoSize = true; _uniHelp.MaximumSize = new Size(296, 0);
        _uniHelp.Location = new Point(0, uniField.Controls[1].Bottom + 4);
        uniField.Controls.Add(_uniHelp);
        stack.Controls.Add(uniField);

        Theme.StyleInput(_batch);
        stack.Controls.Add(Field("Names per batch", _batch, "Auto-matched to your source's per-minute limit.", "discover"));
        Theme.StyleInput(_offset);
        _offset.Text = "0";
        _offset.TextChanged += (_, _) => SavePrefsFromUi();   // the resume cursor must survive a restart
        stack.Controls.Add(Field("Start at index", _offset,
            "Resume paging through a large universe across runs — remembered between sessions.", "discover"));
        Theme.StyleInput(_customTickers);
        _customTickers.Multiline = true; _customTickers.Height = 54;
        _customTickers.TextChanged += (_, _) => { UpdateUniverseHelp(); SavePrefsFromUi(); };
        _customField = Field("Custom universe", _customTickers, "AAPL, MSFT, NVDA … (commas, spaces, or new lines)", "discover");
        stack.Controls.Add(_customField);

        // momentum: which stocks, before how the waves are read (since v1.25.0)
        Theme.StyleInput(_momAgainst);
        _momAgainst.Items.AddRange(new object[] { "The US market", "This scan only" });
        _momAgainst.SelectedIndex = 0;
        _momAgainst.SelectedIndexChanged += (_, _) => RedrawMomentum();
        var momField = Field("Rank momentum against", _momAgainst, null, "scan");
        _momHelp.Font = Theme.Disp(7.5f); _momHelp.ForeColor = Theme.Faint;
        _momHelp.AutoSize = true; _momHelp.MaximumSize = new Size(296, 0);
        _momHelp.Location = new Point(0, momField.Controls[1].Bottom + 4);
        momField.Controls.Add(_momHelp);
        stack.Controls.Add(momField);
        var momRow = new FlowLayoutPanel { AutoSize = false, WrapContents = true, Width = 296, Height = 50 };
        Chip(momRow, _momTop, "Top fifth", Theme.Txt, true);
        Chip(momRow, _momMid, "Middle", Theme.Txt, true);
        Chip(momRow, _momBottom, "Bottom fifth", Theme.Txt, true);
        Chip(momRow, _momNone, "No rank", Theme.Muted, true);
        stack.Controls.Add(Field("Show momentum", momRow, "Applies to the results on screen, with no new scan.", "scan",
            why: "Momentum is the price change over the past year, leaving out the latest month, which often partly reverses. " +
                 "The rank says how many of the stocks it is ahead of. It needs 253 days of prices. It never changes the wave " +
                 "count, the signal or the strength, and there is no combined score: when the two readings disagree, you see " +
                 "both. The US market is the 1,000 most-traded common stocks at $5 or more, from three Massive requests a day."));

        // threshold + depth
        _thr.Minimum = 4; _thr.Maximum = 24; _thr.Value = 12; _thr.TickStyle = TickStyle.None; _thr.AutoSize = false; _thr.Height = 28;
        _thr.ValueChanged += (_, _) => { _thrVal.Text = (_thr.Value / 2.0).ToString("0.0") + "%"; SavePrefsFromUi(); };
        var thrField = Field("Reversal threshold — wave degree", _thr,
            "Higher = coarser waves, fewer flags.", "scan",
            why: "Baseline % swing that counts as a turning point — auto-scaled per symbol by its volatility " +
                 "(×0.5–2), so a calm utility and a volatile growth name are read at a comparable wave degree. " +
                 "Higher = only large moves register → coarser, primary-degree waves and fewer flags. " +
                 "Lower = finer-degree, noisier flags.");
        _thrVal.Text = "6.0%"; _thrVal.Font = Theme.Mono(8.5f); _thrVal.ForeColor = Theme.Trace; _thrVal.AutoSize = true;
        _thr.Width = 240;
        _thrVal.Location = new Point(248, _thr.Top + 4);
        thrField.Controls.Add(_thrVal);
        stack.Controls.Add(thrField);

        _depth.Minimum = 0; _depth.Maximum = 3; _depth.Value = 2; _depth.TickStyle = TickStyle.None; _depth.AutoSize = false; _depth.Height = 28;
        _depth.ValueChanged += (_, _) => { _depthVal.Text = _depth.Value.ToString(); SavePrefsFromUi(); };
        var depthField = Field("Recursion depth", _depth,
            "0 = main waves only; higher = more sub-waves.", "scan",
            why: "How many times each labeled wave is re-scanned for its own internal 5-wave structure — the " +
                 "fractal premise of Elliott Wave. Nested sub-waves are drawn in violet, at more compute.");
        _depthVal.Text = "2"; _depthVal.Font = Theme.Mono(8.5f); _depthVal.ForeColor = Theme.Trace; _depthVal.AutoSize = true;
        _depth.Width = 240;
        _depthVal.Location = new Point(248, _depth.Top + 4);
        depthField.Controls.Add(_depthVal);
        stack.Controls.Add(depthField);

        // stage + date filters
        Theme.StyleInput(_stage);
        _stage.Items.AddRange(new object[] { "Any stage", "Approaching wave 5 (waves 1–4 in place)", "Wave 5 complete" });
        _stage.SelectedIndex = 0;
        _stage.SelectedIndexChanged += (_, _) => SavePrefsFromUi();
        stack.Controls.Add(Field("Pattern stage", _stage, "\"Approaching\" = 1–4 done, 5th wave pending and likely.", "scan"));
        StyleDate(_from); StyleDate(_to);
        stack.Controls.Add(Field("Pattern dated after (optional)", _from, "Filters by wave-5 end (complete) or wave-4 end (approaching).", "scan"));
        stack.Controls.Add(Field("Pattern dated before (optional)", _to, "Pulls deeper history when set.", "scan"));

        // signal + strength chips
        var sigRow = new FlowLayoutPanel { AutoSize = false, WrapContents = true, Width = 296, Height = 26 };
        Chip(sigRow, _sigBuy, "Buy", Theme.Buy, true);
        Chip(sigRow, _sigSell, "Sell", Theme.Sell, true);
        Chip(sigRow, _sigHold, "Hold", Theme.Hold, false);
        stack.Controls.Add(Field("Show signals", sigRow, "Which wave-position calls to surface.", "scan"));
        var strRow = new FlowLayoutPanel { AutoSize = false, WrapContents = true, Width = 296, Height = 26 };
        Chip(strRow, _strStrong, "Strong", Theme.Trace, true);
        Chip(strRow, _strModerate, "Moderate", Theme.Sub, true);
        Chip(strRow, _strLow, "Low", Theme.Muted, true);   // on by default since v1.16.0: Low holds the approaching-wave-5 calls
        stack.Controls.Add(Field("Show strength", strRow, "Strength is how this kind of setup has actually done since 2021, not how clean it looks.", "scan"));

        // liquidity + the jump check (since v1.18.0) — the HTML rail's "Liquidity & data checks"
        Theme.StyleInput(_liq);
        _liq.Items.AddRange(new object[] { "Any liquidity", "$100k a day or more", "$250k a day or more", "$1M a day or more", "$10M a day or more" });
        _liq.SelectedIndex = 2;
        _liq.Width = 296;
        _liq.SelectedIndexChanged += (_, _) => SavePrefsFromUi();
        _noJumps.Text = "Hide charts with a one-day jump";
        _noJumps.Font = Theme.Disp(8f); _noJumps.ForeColor = Theme.Muted; _noJumps.AutoSize = true;
        _noJumps.Location = new Point(0, _liq.Height + 6);
        var liqBox = new Panel { Width = 296 };
        liqBox.Controls.Add(_liq);
        liqBox.Controls.Add(_noJumps);
        liqBox.Height = _liq.Height + 6 + _noJumps.PreferredSize.Height + 2;
        stack.Controls.Add(Field("Liquidity and data checks", liqBox, "Liquidity is the median dollar volume of the last 20 sessions.", "scan",
            why: "Jump: a close-to-close move of +40% or \u221229% in one day. It is a split the data source did not adjust " +
                 "for (Alpha Vantage's free prices are not adjusted), or a real event, and the count is built across it " +
                 "either way. Thin: under $250k a day, or a day in the last 20 with no trades. Penny: under $5. " +
                 "A source that sends no volume is never hidden by liquidity."));

        // reset matches
        var reset = new Button { Text = "Reset matches", AutoSize = true };
        Theme.StyleButton(reset);
        reset.Click += (_, _) => ResetMatches();
        stack.Controls.Add(Field("", reset, "Clears the current results below.", "scan"));

        // run
        _run.Text = "Scan watchlist";
        _run.Size = new Size(296, 40);
        _run.Font = Theme.Disp(10f, FontStyle.Bold);
        Theme.StyleActionButton(_run);
        _run.Click += async (_, _) =>
        {
            if (_busy) { _cts?.Cancel(); return; }
            if (_mode == "explore") await RunExplore();
            else if (_mode == "discover") await RunDiscover();
            else await RunWatchlist();
        };
        new ToolTip { AutoPopDelay = 12000 }.SetToolTip(_run,
            "Run this mode's scan (Enter, F5, or Ctrl+R).  Esc stops a running scan.\n" +
            "Ctrl+1 Watchlist · Ctrl+2 Scan a Universe · Ctrl+3 Explore · Ctrl+E export CSV");
        stack.Controls.Add(Field("", _run,
            "Enter / F5 to run · Esc to stop · Ctrl+1/2/3 switch modes.", ""));
        AcceptButton = _run;   // Enter anywhere runs the current mode's scan

        // sources & self-check
        var sources = new Button { Text = "Data sources & free limits · self-check", AutoSize = true, Font = Theme.Disp(8f) };
        Theme.StyleButton(sources);
        sources.Click += (_, _) =>
        {
            using var f = new SourcesForm(src => src == CurrentSrc() ? _apiKey.Text.Trim() : "");
            f.ShowDialog(this);
        };
        stack.Controls.Add(Field("", sources,
            "Keys stay on this device and are never sent anywhere except the data provider. Free-tier limits and " +
            "endpoints change — verify against each provider's current docs.", ""));

        // who made it: the last line of the rail in every mode, as in the HTML app
        stack.Controls.Add(new Label
        {
            Text = $"Tidewatch by {AppInfo.Author} · MIT License", Font = Theme.Disp(7.5f), ForeColor = Theme.Faint,
            AutoSize = true, MaximumSize = new Size(296, 0), Margin = new Padding(3, 12, 3, 4),
        });
    }

    static void Chip(FlowLayoutPanel row, CheckBox cb, string text, Color color, bool init)
    {
        cb.Text = text; cb.Checked = init; cb.AutoSize = true;
        cb.ForeColor = color; cb.Font = Theme.Disp(8.5f);
        cb.Margin = new Padding(0, 0, 12, 0);
        row.Controls.Add(cb);
    }

    void StyleDate(DateTimePicker dp)
    {
        dp.Format = DateTimePickerFormat.Short;
        dp.ShowCheckBox = true;
        dp.Checked = false;
        dp.CalendarMonthBackground = Theme.Panel;
        dp.Width = 296;
    }

    static string? DateOf(DateTimePicker dp) => dp.Checked ? dp.Value.ToString("yyyy-MM-dd") : null;

    /// <summary>The rail/results grip.
    ///
    /// Geometry is deferred, and that is not a style choice. Setting <c>SplitterDistance</c> or
    /// either <c>PanelNMinSize</c> before the control is docked and laid out throws on a real
    /// Windows render while compiling clean and passing headless — it is one of the two landmines
    /// a sibling project's notes name first, and that project's <c>Split</c> helper
    /// exists for it. So: a one-shot <c>SizeChanged</c>, a width check, a try/catch, and the
    /// moment the user drags the grip we stop touching it.</summary>
    void BuildSplit()
    {
        _split.Dock = DockStyle.Fill;
        _split.Orientation = Orientation.Vertical;
        _split.BackColor = Theme.Hair;
        _split.SplitterWidth = 5;
        _split.FixedPanel = FixedPanel.Panel1;   // a settings column keeps its pixels; results take the growth
        Controls.Add(_split);

        bool applying = false, userMoved = false;
        _split.SplitterMoved += (_, _) =>
        {
            if (applying) return;
            userMoved = true;
            if (!_loading && !RailHidden) { _prefs.RailW = _split.SplitterDistance; Storage.SavePrefs(_prefs); }
        };
        void Seat(object? s, EventArgs e)
        {
            if (userMoved) { _split.SizeChanged -= Seat; return; }
            if (_split.Width < 120) return;                       // not laid out yet
            int p1 = Math.Min(RailMin, _split.Width * 2 / 5);
            int p2 = Math.Min(360, _split.Width * 2 / 5);
            int want = _prefs.RailW > 0 ? _prefs.RailW : 336;
            applying = true;
            try
            {
                _split.Panel1MinSize = p1;
                _split.Panel2MinSize = p2;
                _split.SplitterDistance = Math.Clamp(want, p1, Math.Max(p1, _split.Width - p2));
            }
            catch { return; }                                    // odd intermediate size — retry next resize
            finally { applying = false; }
            _split.SizeChanged -= Seat;
            if (_prefs.RailHidden) SetRailHidden(true);
        }
        _split.SizeChanged += Seat;
    }

    const int RailMin = 250;

    /// <summary>Folded away, rather than merely narrow. Panel1Collapsed is the only honest test:
    /// a rail dragged to its minimum is still a rail the user chose to keep.</summary>
    bool RailHidden => _split.Panel1Collapsed;

    void SetRailHidden(bool hide)
    {
        if (_split.Panel1Collapsed == hide) return;
        _split.Panel1Collapsed = hide;
        if (!_loading) { _prefs.RailHidden = hide; Storage.SavePrefs(_prefs); }
    }

    void ToggleRail() => SetRailHidden(!RailHidden);

    void ResetLayout()
    {
        SetRailHidden(false);
        try
        {
            _split.SplitterDistance = Math.Clamp(336, _split.Panel1MinSize,
                Math.Max(_split.Panel1MinSize, _split.Width - _split.Panel2MinSize));
        }
        catch { }
        _prefs.RailW = 336;
        _prefs.RailHidden = false;
        Storage.SavePrefs(_prefs);
    }

    void BuildContent()
    {
        _content = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Padding = new Padding(12, 4, 12, 8) };
        _split.Panel2.Controls.Add(_content);

        // scan bar
        var scanbar = _scanbar;
        scanbar.Dock = DockStyle.Top;
        scanbar.Height = 36;
        _scanTitle.Text = "Matches"; _scanTitle.Font = Theme.Disp(12f, FontStyle.Bold);
        _scanTitle.ForeColor = Theme.Txt; _scanTitle.AutoSize = true; _scanTitle.Location = new Point(2, 6);
        Theme.StyleInput(_sortSel);
        _sortSel.Items.AddRange(new object[] { "Signal, then pattern fit", "Pattern fit (high → low)",
                                               "Risk / reward (best first)", "Symbol A–Z",
                                               "Track record vs market (best first)", "Momentum rank (high → low)" });
        _sortSel.SelectedIndex = 0;
        _sortSel.Width = 190;
        _sortSel.SelectedIndexChanged += (_, _) => { SavePrefsFromUi(); if (_results.Count > 0) RenderGrid(); };
        _scanMeta.Text = "idle"; _scanMeta.Font = Theme.Mono(8f); _scanMeta.ForeColor = Theme.Muted;
        // Fixed slot between the title and the buttons, right-aligned and ellipsised.
        // As an autosizing label it grew into — and drew over — the Export button
        // whenever the status line got long at a narrow window width.
        _scanMeta.AutoSize = false;
        _scanMeta.AutoEllipsis = true;
        _scanMeta.TextAlign = ContentAlignment.MiddleRight;
        var metaTip = new ToolTip { AutoPopDelay = 20000 };
        _scanMeta.TextChanged += (_, _) => metaTip.SetToolTip(_scanMeta, _scanMeta.Text);
        _export.Text = "Export CSV"; _export.Size = new Size(92, 25); _export.Font = Theme.Disp(8f);
        _export.Enabled = false;
        Theme.StyleButton(_export);
        _export.Click += (_, _) => ExportCsv();
        new ToolTip().SetToolTip(_export, "Save the current matches as a CSV (Ctrl+E) — a scan is otherwise lost when you run the next one.");
        scanbar.Controls.AddRange(new Control[] { _scanTitle, _sortSel, _scanMeta, _export });
        void LayoutScanbar()
        {
            _sortSel.Location = new Point(Math.Max(200, scanbar.ClientSize.Width - _sortSel.Width - 4), 5);
            _export.Location = new Point(_sortSel.Left - _export.Width - 8, 5);
            int left = _scanTitle.Right + 12, right = _export.Left - 10;
            _scanMeta.Bounds = new Rectangle(left, 9, Math.Max(0, right - left), 18);
        }
        scanbar.Resize += (_, _) => LayoutScanbar();
        _content.Controls.Add(scanbar);

        // progress
        _progress.Dock = DockStyle.Top; _progress.Height = 26; _progress.Visible = false;
        _progress.Paint += (_, e) =>
        {
            var g = e.Graphics;
            var barRect = new Rectangle(2, 4, _progress.Width - 4, 6);
            using (var track = new SolidBrush(Theme.Hair)) g.FillRectangle(track, barRect);
            using (var fill = new SolidBrush(Theme.Trace))
                g.FillRectangle(fill, barRect.X, barRect.Y, (int)(barRect.Width * _progressPct / 100.0), barRect.Height);
            using var b = new SolidBrush(Theme.Muted);
            g.DrawString(_progressText, Theme.Mono(7.5f), b, 2, 13);
        };
        _content.Controls.Add(_progress);

        // grid + empty
        _grid.Dock = DockStyle.Fill;
        _grid.AutoScroll = true;
        _grid.Padding = new Padding(0, 4, 0, 0);
        // ClientSizeChanged, not Resize: a scrollbar appearing changes the width the cards
        // have to sit in without changing the panel's Size, and that is exactly the moment
        // the centring goes stale.
        _grid.ClientSizeChanged += (_, _) => CenterGrid();
        _content.Controls.Add(_grid);
        _grid.BringToFront();

        _empty.Dock = DockStyle.Top;
        // 60 was enough for the one sentence it used to hold and clipped the
        // teaching state's three steps clean off the bottom. AutoSize can't be
        // used on a Dock=Top label whose width is the pane's, so the height is
        // measured from the text at the width it will actually be drawn at.
        _empty.Height = 150;
        _empty.Resize += (_, _) => FitEmpty();
        _empty.TextChanged += (_, _) => FitEmpty();
        _empty.Font = Theme.Disp(9f);
        _empty.ForeColor = Theme.Muted;
        _empty.Padding = new Padding(4, 12, 4, 0);
        _content.Controls.Add(_empty);
        _empty.BringToFront();

        // explore panel
        _explorePanel.Dock = DockStyle.Fill;
        _explorePanel.Visible = false;
        _explorePanel.BackColor = Theme.Bg;
        _content.Controls.Add(_explorePanel);

        _exHead.Dock = DockStyle.Top; _exHead.Height = 30; _exHead.Font = Theme.Disp(11f, FontStyle.Bold);
        _exHead.ForeColor = Theme.Txt;
        _exTools.Dock = DockStyle.Top; _exTools.AutoSize = true; _exTools.Visible = false;
        Button ExTool(string text, Action fn)
        {
            var b = new Button { Text = text, AutoSize = true, Margin = new Padding(0, 0, 6, 4), Font = Theme.Disp(8f) };
            Theme.StyleButton(b);
            b.Click += (_, _) => fn();
            _exTools.Controls.Add(b);
            return b;
        }
        ExTool("Fit", () => _exChart.FitRecent());
        var exOut = ExTool("− Zoom out", () => _exChart.ZoomAt(1.7));
        ExTool("+ Zoom in", () => _exChart.ZoomAt(0.6));
        var exFull = ExTool("Full", () => _exChart.FullView());
        _exChart.ViewChanged += () => { exFull.Enabled = !_exChart.IsFullView; exOut.Enabled = !_exChart.IsFullView; };
        void ExToggle(CheckBox cb, string text, bool init, Action<bool> apply)
        {
            cb.Text = text; cb.Checked = init; cb.AutoSize = true;
            cb.ForeColor = Theme.Muted; cb.Font = Theme.Disp(8f);
            cb.Margin = new Padding(8, 4, 0, 0);
            cb.CheckedChanged += (_, _) => { apply(cb.Checked); _exChart.Invalidate(); };
            _exTools.Controls.Add(cb);
        }
        ExToggle(_exWaves, "Waves", true, v => _exChart.ShowWaves = v);
        ExToggle(_exSma20, "SMA 20", true, v => _exChart.Sma20 = v);
        ExToggle(_exSma50, "SMA 50", true, v => _exChart.Sma50 = v);
        ExToggle(_exLog, "Log", false, v => _exChart.LogScale = v);
        _exTools.Controls.Add(new Label
        {
            Text = "scroll to zoom · drag to pan", ForeColor = Theme.Faint, Font = Theme.Disp(7.5f),
            AutoSize = true, Margin = new Padding(10, 7, 0, 0),
        });

        _exWave.Dock = DockStyle.Top; _exWave.AutoSize = true; _exWave.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _exWave.WrapContents = true; _exWave.Visible = false; _exWave.Padding = new Padding(0, 0, 0, 4);
        _exCall.AutoSize = true; _exCall.Font = Theme.Disp(9f, FontStyle.Bold); _exCall.Margin = new Padding(0, 6, 12, 0);
        _exFlags.AutoSize = true; _exFlags.Font = Theme.Mono(7.5f, FontStyle.Bold); _exFlags.ForeColor = Theme.Hold;
        _exFlags.Margin = new Padding(0, 8, 12, 0);
        _exFull.Text = "Full analysis"; _exFull.AutoSize = true; _exFull.Font = Theme.Disp(8f);
        Theme.StyleButton(_exFull);
        _exFull.Click += (_, _) => { if (_exResult != null) { using var f = new DetailForm(_exResult); f.ShowDialog(this); } };
        _exMom.Margin = new Padding(0, 4, 0, 0); _exMom.Visible = false;
        _exWave.Controls.Add(_exMom); _exWave.SetFlowBreak(_exMom, true);
        _exWave.Controls.Add(_exCall); _exWave.Controls.Add(_exFlags); _exWave.Controls.Add(_exFull);

        _exNote.Dock = DockStyle.Bottom; _exNote.Height = 34; _exNote.Font = Theme.Disp(7.5f); _exNote.ForeColor = Theme.Faint;
        // grow to however many rows the tiles wrap into — at a narrow width the last
        // tile used to wrap below the fixed 64px and get clipped in half
        _exStats.Dock = DockStyle.Bottom;
        _exStats.AutoSize = true;
        _exStats.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _exStats.MinimumSize = new Size(0, 56);
        _exChart.Dock = DockStyle.Fill;

        _explorePanel.Controls.Add(_exChart);
        _explorePanel.Controls.Add(_exStats);
        _explorePanel.Controls.Add(_exNote);
        _explorePanel.Controls.Add(_exTools);
        _explorePanel.Controls.Add(_exWave);       // docks under the header, above the tools
        _explorePanel.Controls.Add(_exHead);
        _exChart.BringToFront();
    }

    void FixDockOrder()
    {
        // Dock precedence: the fill split behind the top bars. The rail and the content are
        // each Dock=Fill inside their own panel now, so neither needs ordering against the other —
        // that was the whole reason this method existed.
        _split.SendToBack();
        _tabsBar.SendToBack();
        _header.SendToBack();
    }

    // ============================================================ prefs

    void LoadPrefsIntoUi()
    {
        // Only adopt a saved watchlist that still contains a usable ticker. The HTML
        // app has always guarded this; the port dropped it, so one stray keystroke
        // saved over the watchlist left every later launch starting empty with no
        // way back to the default short of deleting prefs.json by hand.
        if (Universes.ParseTickers(_prefs.Tickers).Count > 0) _tickers.Text = _prefs.Tickers;
        else _prefs.Tickers = _tickers.Text = new Prefs().Tickers;
        _customTickers.Text = _prefs.Custom;
        int si = Array.IndexOf(SrcKeys, _prefs.Src);
        _src.SelectedIndex = si >= 0 ? si : 0;
        _thr.Value = Math.Clamp((int)Math.Round(_prefs.Thr * 2), _thr.Minimum, _thr.Maximum);
        _thrVal.Text = (_thr.Value / 2.0).ToString("0.0") + "%";
        _depth.Value = Math.Clamp(_prefs.Depth, _depth.Minimum, _depth.Maximum);
        _depthVal.Text = _depth.Value.ToString();
        _universe.SelectedIndex = Math.Max(0, Array.IndexOf(UniKeys, _prefs.Universe));
        _stage.SelectedIndex = _prefs.Stage switch { "approaching" => 1, "complete" => 2, _ => 0 };
        _sortSel.SelectedIndex = _prefs.Sort switch { "confidence" => 1, "rr" => 2, "symbol" => 3, "edge" => 4, "momentum" => 5, _ => 0 };
        if (_prefs.Sig.Length == 3) { _sigBuy.Checked = _prefs.Sig[0]; _sigSell.Checked = _prefs.Sig[1]; _sigHold.Checked = _prefs.Sig[2]; }
        // Strength changed meaning in v1.16.0 (measured track record, not fit), and Low now holds
        // the approaching-wave-5 calls. Chips saved under the old meaning are dropped once.
        if (_prefs.Str.Length == 3 && _prefs.StrV == 2) { _strStrong.Checked = _prefs.Str[0]; _strModerate.Checked = _prefs.Str[1]; _strLow.Checked = _prefs.Str[2]; }
        int li = Array.IndexOf(LiqValues, _prefs.MinLiq);
        _liq.SelectedIndex = li >= 0 ? li : 2;
        _noJumps.Checked = _prefs.NoJumps;
        _liveQuotes.Checked = _prefs.LiveQuotes;
        _momAgainst.SelectedIndex = _prefs.MomAgainst == "scan" ? 1 : 0;
        if (_prefs.Mom is { Length: 4 } mb)
            for (int i = 0; i < 4; i++) MomChips[i].Checked = mb[i];
        foreach (var cb in MomChips) cb.CheckedChanged += (_, _) => RedrawMomentum();
        _exSym.Text = _prefs.ExSym;
        _offset.Text = Math.Max(0, _prefs.Offset).ToString();
        foreach (var cb in new[] { _sigBuy, _sigSell, _sigHold, _strStrong, _strModerate, _strLow, _noJumps })
            cb.CheckedChanged += (_, _) => SavePrefsFromUi();
    }

    void SavePrefsFromUi()
    {
        if (_loading) return;
        _prefs.Tickers = _tickers.Text;
        _prefs.Custom = _customTickers.Text;
        _prefs.Src = CurrentSrc();
        _prefs.Thr = _thr.Value / 2.0;
        _prefs.Depth = _depth.Value;
        _prefs.Universe = CurrentUni();
        _prefs.Stage = _stage.SelectedIndex switch { 1 => "approaching", 2 => "complete", _ => "any" };
        _prefs.Sort = _sortSel.SelectedIndex switch { 1 => "confidence", 2 => "rr", 3 => "symbol", 4 => "edge", 5 => "momentum", _ => "signal" };
        _prefs.Sig = new[] { _sigBuy.Checked, _sigSell.Checked, _sigHold.Checked };
        _prefs.Str = new[] { _strStrong.Checked, _strModerate.Checked, _strLow.Checked };
        _prefs.StrV = 2;
        _prefs.MinLiq = LiqValues[Math.Clamp(_liq.SelectedIndex, 0, LiqValues.Length - 1)];
        _prefs.NoJumps = _noJumps.Checked;
        _prefs.LiveQuotes = _liveQuotes.Checked;
        _prefs.MomAgainst = _momAgainst.SelectedIndex == 1 ? "scan" : "market";
        _prefs.Mom = MomChips.Select(c => c.Checked).ToArray();
        _prefs.ExSym = _exSym.Text;
        _prefs.Offset = int.TryParse(_offset.Text, out var ofs) ? Math.Max(0, ofs) : 0;
        Storage.SavePrefs(_prefs);
    }

    // ============================================================ mode & helpers

    string CurrentSrc() => SrcKeys[Math.Max(0, _src.SelectedIndex)];

    void OnSrcChange()
    {
        var p = Providers.Get(CurrentSrc());
        SyncKeyFieldVisibility();
        _srcHelp.Text = p.Help;
        _batch.Text = p.Batch.ToString();
        string saved = Storage.LoadKey(CurrentSrc());
        bool wasLoading = _loading; _loading = true;   // don't re-save the key while auto-filling
        _apiKey.Text = saved;
        _remKey.Checked = saved.Length > 0;
        _loading = wasLoading;
        _apiKey.PlaceholderText = p.NeedsKey ? "paste your API key" : "not needed in Demo mode";
        SyncForgetBtn();
        UpdateQuotaLabel();
        UpdateUniverseHelp();
    }

    void SyncForgetBtn() => _forgetKey.Visible = Storage.HasKey(CurrentSrc());

    // Free tiers meter per calendar day, but the app used to count only within a
    // single run — three scans of the Dow on Alpha Vantage (25/day) blew the cap
    // with no warning anywhere. This tally is persisted and rolls at midnight.
    void UpdateQuotaLabel()
    {
        string src = CurrentSrc();
        var p = Providers.Get(src);
        if (src == "demo") { _quotaLbl.Text = "offline · no request budget to spend"; _quotaLbl.ForeColor = Theme.Faint; return; }
        int used = Storage.QuotaUsedToday(src);
        if (p.Daily == null)
        {
            _quotaLbl.Text = $"≈{used} requests sent today · no daily cap";
            _quotaLbl.ForeColor = Theme.Faint;
            return;
        }
        int left = Math.Max(0, p.Daily.Value - used);
        _quotaLbl.Text = $"≈{used}/{p.Daily} used today · {left} left (resets at midnight)";
        _quotaLbl.ForeColor = left == 0 ? Theme.Sell : left < p.Daily.Value * 0.15 ? Theme.Hold : Theme.Trace;
    }

    /// <summary>Charge <paramref name="n"/> requests to the provider's daily budget and refresh the readout.</summary>
    void Spend(string src, int n)
    {
        Storage.AddQuota(src, n);
        if (src == CurrentSrc()) UpdateQuotaLabel();
    }

    List<string> CurrentUniverse() => CurrentUni() switch
    {
        "largecap" => Universes.LargeCap.ToList(),
        "leaders" => Leaders(CurrentSrc()),
        "penny" => Storage.LoadPenny()?.Tickers.ToList() ?? new List<string>(),
        "custom" => Universes.ParseTickers(_customTickers.Text),
        _ => Universes.Dow30.ToList(),
    };

    /// <summary>Show the API-key field only when the chosen provider actually wants
    /// one. Called on every mode change and every source change.</summary>
    void SyncKeyFieldVisibility()
    {
        if (_keyField == null) return;
        _keyField.Visible = !string.Equals(CurrentSrc(), "demo", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Size the empty-state label to the text it is actually holding.
    /// A fixed height silently truncated the longer teaching copy.</summary>
    void FitEmpty()
    {
        if (_empty.Width <= 8) return;
        // NOT centred to a reading measure, unlike the HTML app's empty state, and that is a
        // deliberate stop rather than an oversight (tried and reverted 2026-08-22). Centring it
        // means padding a Dock=Top Label, and setting Padding on this one collapses its Width to
        // the Label default of 100 -- instrumented, not guessed: `W=100 ... parentW=1030` -- so
        // the height is then measured for a 92px column and the teaching state renders as an
        // 85px ribbon of two-word lines. It would need a container panel, which is more surgery
        // than the problem justifies: the desktop label already wraps at the pane width and reads
        // as a paragraph, where the HTML block was a 640px card stranded in the corner of a pane
        // twice its width. The grid centring above is where the desktop imbalance actually was.
        var sz = TextRenderer.MeasureText(_empty.Text, _empty.Font,
            new Size(_empty.Width - _empty.Padding.Horizontal, int.MaxValue), TextFormatFlags.WordBreak);
        int want = sz.Height + _empty.Padding.Vertical + 8;
        if (Math.Abs(_empty.Height - want) > 2) _empty.Height = want;
    }

    void UpdateUniverseHelp()
    {
        UpdateMomentumHelp();
        if (_customField != null)
            _customField.Visible = _mode == "discover" && CurrentUni() == "custom";
        int n = CurrentUniverse().Count;
        string src = CurrentSrc();
        var p = Providers.Get(src);
        string eta = p.PerMin != null ? $" · ~{Math.Ceiling((double)n / p.PerMin.Value)} min on {p.Label} free"
                   : p.PaceMs > 0 ? $" · ~{Math.Ceiling(n * p.PaceMs / 1000.0)} s" : "";
        // Warn against what's actually LEFT today, not against the headline cap —
        // the cap may already be half spent by earlier runs.
        string over = "";
        if (p.Daily != null)
        {
            int left = Math.Max(0, p.Daily.Value - Storage.QuotaUsedToday(src));
            if (left == 0) over = $"  ⚠ {p.Label} daily budget is spent — resumes after midnight";
            else if (n > left) over = $"  ⚠ only ~{left} requests left today — will page across runs";
        }
        if (CurrentUni() == "penny")
        {
            var pc = Storage.LoadPenny();
            string today = DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            _uniHelp.Text = pc is { Tickers.Count: > 0 }
                ? $"{n} liquid names under $5 from Massive's {pc.Session} session{(pc.Built == today ? "" : ", rebuilt on the next scan")}{eta}{over}"
                : "Built from Massive's grouped daily in one request when you scan: needs a saved Massive key (free).";
            return;
        }
        if (CurrentUni() == "leaders")
        {
            var mk = CachedMarket();
            _uniHelp.Text = src == "demo" ? $"{n} demo names in the top fifth of a made-up market"
                : mk is { } c ? $"Top fifth of the {Momentum.Group(c.List.Names.Count)} most-traded US stocks at $5 or more, {c.List.Session}: {n} names" +
                                $"{(c.Built == LocalDay() ? "" : ", rebuilt on the next scan")}{eta}{over}"
                : "The top fifth of the US market by momentum. Built from Massive when you scan: needs a saved Massive key (free).";
            return;
        }
        string vintage = CurrentUni() is "dow30" or "largecap"
            ? "  ·  bundled list, membership as of mid-2025 — verify before relying on it" : "";
        _uniHelp.Text = $"{n} names{eta}{over}{vintage}";
    }

    void SetMode(string m)
    {
        _mode = m;
        foreach (var (tab, mode) in new[] { (_tabWatch, "watchlist"), (_tabDiscover, "discover"), (_tabExplore, "explore") })
        {
            bool active = mode == m;
            tab.BackColor = active ? Theme.TraceDim : Theme.Panel;
            tab.ForeColor = active ? Theme.Trace : Theme.Muted;
            tab.FlatAppearance.BorderColor = active ? Theme.Trace : Theme.Hair;
        }
        foreach (var (panel, tag) in _fieldTag)
        {
            panel.Visible = tag switch
            {
                "watchlist" => m == "watchlist",
                "discover" => m == "discover",
                "explore" => m == "explore",
                "scan" => m != "explore",
                _ => true,
            };
        }
        SyncKeyFieldVisibility();
        bool explore = m == "explore";
        _explorePanel.Visible = explore;
        _grid.Visible = !explore;
        _scanbar.Visible = !explore;
        _progress.Visible = false;
        if (!_busy)
            _run.Text = explore ? "Load chart" : m == "discover" ? "Scan universe" : "Scan watchlist";
        if (explore) _empty.Visible = false;
        else
        {
            _empty.Visible = _results.Count == 0;
            _empty.Text = m == "discover"
                ? "Nothing scanned yet.\r\n\r\n" + "Tidewatch ranks stocks by momentum and counts their Elliott waves, so you can study both readings together.\r\n\r\n" + "  1.  Pick what to scan \u2014 a watchlist, a universe, or one symbol.\r\n" + "  2.  Press Scan. Demo mode works offline, with no key.\r\n" + "  3.  Open any card for its momentum, the labeled chart, the rule checks and the Fibonacci table."
                : "Nothing scanned yet.\r\n\r\n" + "Tidewatch ranks stocks by momentum and counts their Elliott waves, so you can study both readings together.\r\n\r\n" + "  1.  Pick what to scan \u2014 a watchlist, a universe, or one symbol.\r\n" + "  2.  Press Scan. Demo mode works offline, with no key.\r\n" + "  3.  Open any card for its momentum, the labeled chart, the rule checks and the Fibonacci table.";
            UpdateUniverseHelp();
        }
        FocusPrimaryField();
    }

    // Focusing the run button parked the scrollable settings rail at its bottom on
    // startup, so the app opened on "recursion depth" with the data source, API key,
    // and watchlist scrolled out of sight. Focus the field you'd actually type in
    // first and pin the rail to the top; Enter still runs the scan (AcceptButton).
    void FocusPrimaryField()
    {
        if (!IsHandleCreated) return;
        Control c = _mode switch
        {
            "explore" => _exSym,
            "discover" => CurrentUni() == "custom" ? _customTickers : _universe,
            _ => _tickers,
        };
        try { c.Focus(); } catch { }
        _rail.AutoScrollPosition = Point.Empty;
    }

    void SetBusy(bool b)
    {
        _busy = b;
        _run.Text = b ? "Stop"
            : _mode == "explore" ? "Load chart"
            : _mode == "discover" ? "Scan universe" : "Scan watchlist";
        // The grid is deliberately left flush left while results stream in (see CenterGrid),
        // so the one moment it can be balanced is here, when the scan stops. _busy is already
        // false by this point, which is what lets CenterGrid do its work.
        if (!b && _mode != "explore" && _results.Any(r => r.View.Why == "busy")) RenderGrid();   // the scan's own list is complete now
        if (!b) CenterGrid();
    }

    void Progress(int done, int total, string note)
    {
        _progress.Visible = true;
        _progressPct = total > 0 ? (int)Math.Round(100.0 * done / total) : 0;
        _progressText = $"{done}/{total}{(note.Length > 0 ? " · " + note : "")}";
        _progress.Invalidate();
    }

    void ResetMatches()
    {
        _cts?.Cancel();
        _results.Clear(); _pool.Clear(); _meta = null;
        ClearGrid();
        _scanMeta.Text = "idle";
        _progress.Visible = false;
        if (_mode != "explore")
        {
            _empty.Visible = true;
            _empty.Text = _mode == "discover"
                ? "Nothing scanned yet.\r\n\r\n" + "Tidewatch ranks stocks by momentum and counts their Elliott waves, so you can study both readings together.\r\n\r\n" + "  1.  Pick what to scan \u2014 a watchlist, a universe, or one symbol.\r\n" + "  2.  Press Scan. Demo mode works offline, with no key.\r\n" + "  3.  Open any card for its momentum, the labeled chart, the rule checks and the Fibonacci table."
                : "Nothing scanned yet.\r\n\r\n" + "Tidewatch ranks stocks by momentum and counts their Elliott waves, so you can study both readings together.\r\n\r\n" + "  1.  Pick what to scan \u2014 a watchlist, a universe, or one symbol.\r\n" + "  2.  Press Scan. Demo mode works offline, with no key.\r\n" + "  3.  Open any card for its momentum, the labeled chart, the rule checks and the Fibonacci table.";
        }
    }

    // The desktop half of the fault the HTML app had: a FlowLayoutPanel left-aligns, so a
    // scan that returned one match left a 330px card against the left edge of a pane three
    // times that wide, with the rest of it empty. The HTML fix lets a lone card grow into
    // the space; a CardControl is a fixed 330x196 and cannot, so the row is centred instead
    // -- pad the grid by half of what the row does not use. The column count is capped at
    // the number of cards actually present, which is what makes one card centre rather than
    // sit at the left of a notional four-column row; once a row is genuinely full the
    // padding falls to zero and the grid is flush left, where it belongs.
    void CenterGrid()
    {
        int avail = _grid.ClientSize.Width;
        int n = _grid.Controls.Count;
        int pad = 0;
        // Not while a scan is running. Cards arrive one at a time, and re-centring on each
        // arrival slides the whole grid sideways under the reader -- at 1382 wide it starts
        // 340px in and jumps to 169 when the second result lands. The HTML app had the same
        // fault in its own form and is fixed the same way: balance is a property of a finished
        // scan, and during one, stillness is worth more. SetBusy(false) centres it at the end.
        if (avail > 0 && n > 0 && !_busy)
        {
            // Measured off a real card rather than hardcoded: the card is 330x196 today, but it
            // has been resized three times already (for the sparkline, the risk line, then momentum),
            // and a constant here would have gone quietly wrong the next time it changes.
            var card = _grid.Controls[0];
            int slot = card.Width + card.Margin.Horizontal;
            int cols = Math.Max(1, Math.Min(n, avail / slot));
            pad = Math.Max(0, (avail - cols * slot) / 2);
        }
        // Guarded: setting Padding relayouts, which can add or drop a scrollbar, which fires
        // ClientSizeChanged straight back into here. Without this it is an infinite loop.
        if (_grid.Padding.Left != pad) _grid.Padding = new Padding(pad, 4, 0, 0);
    }

    // WinForms does NOT dispose the controls a collection drops, so every scan used
    // to abandon a grid's worth of handle-backed CardControls to the finalizer queue.
    // Over a long session of repeated scans that walks straight into the per-process
    // USER-handle ceiling and the app starts failing to draw.
    void ClearGrid()
    {
        _grid.SuspendLayout();
        var old = _grid.Controls.Cast<Control>().ToArray();
        _grid.Controls.Clear();
        foreach (var c in old) c.Dispose();
        _grid.ResumeLayout();
        CenterGrid();
        _export.Enabled = false;
    }

    string SortMode() => _sortSel.SelectedIndex switch { 1 => "confidence", 2 => "rr", 3 => "symbol", 4 => "edge", 5 => "momentum", _ => "signal" };

    // Ordering key. The primary and the tie-break are separate slots now rather than
    // packed into one double — the signal mode used to encode both as `rank*10 - conf`,
    // which worked only because ranks differ by 10 and confidence is bounded by 1.
    // Risk/reward has no such bound, so it needs a real second key.
    (int, double, double, string) SortKey(ScanResult r, string mode) => (
        r.Error != null ? 1 : 0,
        r.Error != null ? 0.0 : mode switch
        {
            "confidence" => -r.A!.Confidence,
            "symbol" => 0.0,
            // Screening on risk/reward is how a practitioner triages a scan: a 90% fit
            // with nothing to gain is worth less than a 55% fit paying four to one.
            // Setups without live levels sort last, at -1, exactly as the HTML app does.
            "rr" => -(r.A!.Risk is { Live: true, Rr: not null } k ? k.Rr!.Value : -1),
            // The measured edge of the setup type over the market's own tendency (since
            // v1.16.0). Holds and setups with no track record sort last, as in the HTML app.
            // By the return itself, which orders exactly as the rank does and splits its ties; a stock
            // with no reading sorts last (since v1.25.0).
            "momentum" => -(r.Mom?.Ret ?? -9),
            "edge" => -(r.A!.Evidence is { N: > 0, Rate: double rt, Base: double bs } ? rt - bs : -1),
            _ => SigRank[r.A!.Signal] * 10.0,
        },
        // Pattern fit is the tie-break for every mode EXCEPT symbol, which the HTML app
        // sorts strictly alphabetically — leaving confidence in this slot for symbol mode
        // makes "Symbol A–Z" order by fit and only alphabetize within a tie.
        r.Error != null || mode == "symbol" ? 0.0 : -r.A!.Confidence,
        mode == "symbol" && r.Error == null ? r.Sym : "");

    /// <summary>What the filters hid (since v1.17.0). "10 scanned · 7 matches" used to leave you to
    /// guess that three results existed and were dropped, and by which filter. Each hidden result is
    /// counted once, against the first filter that dropped it — the HTML app's rule and wording.</summary>
    sealed class Hidden
    {
        public int Signal, Strength, Stage, Dates, Liquidity, Jumps, Momentum;
        public void Add(string why)
        {
            switch (why)
            {
                case "signal": Signal++; break;
                case "strength": Strength++; break;
                case "stage": Stage++; break;
                case "dates": Dates++; break;
                case "liquidity": Liquidity++; break;
                case "jumps": Jumps++; break;
            }
        }
        public override string ToString()
        {
            var parts = new List<string>();
            if (Signal > 0) parts.Add($"{Signal} by signal");
            if (Strength > 0) parts.Add($"{Strength} by strength");
            if (Stage > 0) parts.Add($"{Stage} by stage");
            if (Dates > 0) parts.Add($"{Dates} by date range");
            if (Liquidity > 0) parts.Add($"{Liquidity} by liquidity");
            if (Jumps > 0) parts.Add($"{Jumps} by jump check");
            if (Momentum > 0) parts.Add($"{Momentum} by momentum");
            int n = Signal + Strength + Stage + Dates + Liquidity + Jumps + Momentum;
            return n > 0 ? $" · {n} hidden by your filters ({string.Join(", ", parts)})" : "";
        }
    }

    /// <summary>Compare this scan's call with the last one, then remember this one (since v1.20.0).
    /// The HTML app's `remember`.</summary>
    static (ScanDelta? Delta, string? At) Remember(Dictionary<string, ScanRecord> last, string key, Analysis a, List<SeriesPoint> series)
    {
        var rec = ScanMemory.Record(a, series);
        last.TryGetValue(key, out var prev);
        var d = ScanMemory.Delta(prev, rec);
        rec.At = DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        last[key] = rec;
        return (d, d == null ? null : prev?.At ?? "an earlier day");
    }

    /// <summary>Build (at most once a day) the penny-stock universe from Massive's grouped daily: one
    /// request for the whole list, which the scan then pages through on the chosen source.</summary>
    async Task<bool> EnsurePennyUniverse()
    {
        string today = DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        if (Storage.LoadPenny() is { Tickers.Count: > 0 } c && c.Built == today) return true;
        string key = Storage.LoadKey("massive");
        if (key.Length == 0 && CurrentSrc() == "massive") key = _apiKey.Text.Trim();
        if (key.Length == 0)
        {
            _scanMeta.Text = "The Penny stocks universe is built from Massive. Choose Massive as the data source, paste your free key, " +
                             "tick Remember, then scan from any source.";
            return false;
        }
        var ct = NewScanToken();
        SetBusy(true);
        _scanMeta.Text = "building the penny-stock universe from Massive…";
        try
        {
            var u = await Providers.BuildPennyUniverse(key, n => Spend("massive", n), ct);
            Storage.SavePenny(new Storage.PennyCache { Built = today, Session = u.Session, Tickers = u.Tickers, Listed = u.Listed });
            UpdateUniverseHelp();
            return !ct.IsCancellationRequested;
        }
        catch (OperationCanceledException) { _scanMeta.Text = "stopped"; return false; }
        catch (Exception e) { _scanMeta.Text = e.Message; return false; }
        finally { SetBusy(false); }
    }

    // ============================================================ momentum on the results (since v1.25.0)
    //
    // A rank depends on the list it is taken from, and "this scan" is not complete until the scan is. So
    // the rank, the momentum filter and the sort are read when the results are drawn, not when a stock is
    // scanned: changing what to rank against, or a chip, redraws at once and scans nothing again. The
    // HTML app's POOL, momView, shownResults, showMeta and readyMarket.

    readonly List<double> _pool = new();         // the year's return of every stock this scan read, filtered out or not
    string _marketNote = "";                     // why there is no market list, when a scan tried to build one
    sealed record ScanMeta(string Lead, Hidden Hid, bool Plain, string Tail);
    ScanMeta? _meta;                             // the finished scan line, kept in parts so a chip can recount it
    (string Built, Providers.MarketList List)? _market;
    bool _marketRead;
    MarketRef? _marketRef, _demoRef;

    CheckBox[] MomChips => new[] { _momTop, _momMid, _momBottom, _momNone };
    static readonly string[] MomBands = { "top", "middle", "bottom", "none" };
    static string LocalDay() => DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>The saved market list, unless it is over a week old: then it says too little about today.</summary>
    (string Built, Providers.MarketList List)? CachedMarket()
    {
        if (!_marketRead) { _market = Storage.LoadMarket(); _marketRead = true; _marketRef = null; }
        string floor = DateTime.UtcNow.AddDays(-8).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        return _market is { } m && string.CompareOrdinal(m.List.Session, floor) >= 0 ? m : null;
    }

    MarketRef? MarketFor(string src)
    {
        if (src == "demo") return _demoRef ??= new MarketRef(Momentum.DemoMarket(), null, true);
        if (CachedMarket() is not { } m) return null;
        return _marketRef ??= new MarketRef(m.List.Names.Select(r => r.Ret).ToArray(), m.List.Session, false);
    }

    MomentumView ViewOf(MomentumFacts? f, string src, bool explore = false) =>
        Momentum.View(f, _momAgainst.SelectedIndex != 1, MarketFor(src), explore ? null : _pool, _busy);

    /// <summary>The top fifth of the market list, best first: the Momentum leaders universe.</summary>
    List<string> Leaders(string src)
    {
        if (MarketFor(src) is not { } m) return new List<string>();
        var names = src == "demo"
            ? Universes.Dow30.Concat(Universes.LargeCap).Distinct()
                .Select(t => (T: t, Ret: Momentum.Of(Momentum.DemoYear(t).Select(p => p.Price).ToList()).Ret ?? -9)).OrderByDescending(x => x.Ret)
            : CachedMarket()!.Value.List.Names.Select(r => (T: r.Ticker, r.Ret));
        return names.Where(x => Momentum.Rank(x.Ret, m.Returns) >= 80).Select(x => x.T).ToList();
    }

    /// <summary>The results the momentum chips let through; an error has no momentum to filter on.</summary>
    bool Passes(ScanResult r)
    {
        if (r.Error != null || r.View.Why == "busy") return true;
        return MomChips[Array.IndexOf(MomBands, Momentum.Band(r.View))].Checked;
    }
    List<ScanResult> ShownResults() => _results.Where(Passes).ToList();

    void RefreshViews() { foreach (var r in _results) if (r.Error == null) r.View = ViewOf(r.Mom, r.Src); }

    void ShowMeta()
    {
        if (_meta is not { } m) return;
        int all = _results.Count(r => r.Error == null), n = ShownResults().Count(r => r.Error == null);
        m.Hid.Momentum = all - n;
        _scanMeta.Text = $"{m.Lead} · {n} match{(n == 1 ? "" : "es")}{(m.Plain ? "" : ChangedText() + m.Hid)}{m.Tail}{_quoteNote}";
    }

    void UpdateMomentumHelp()
    {
        string src = CurrentSrc();
        _momHelp.Text = _momAgainst.SelectedIndex == 1 ? $"The stocks in one scan, {Momentum.Min} or more."
            : src == "demo" ? "Demo ranks against a made-up market of 1,000 stocks."
            : CachedMarket() is { } m ? $"{Momentum.Group(m.List.Names.Count)} most-traded US stocks at $5 or more, {m.List.Session}."
            : MassiveKey().Length > 0 ? "Built from Massive on your next scan, then kept for the day."
            : "Needs a saved Massive key (free). Until then, stocks are ranked within the scan.";
    }

    void RedrawMomentum()
    {
        if (_loading) return;
        SavePrefsFromUi();
        UpdateMomentumHelp();
        if (_results.Count > 0) { RenderGrid(); ShowMeta(); }
    }

    string MassiveKey()
    {
        string key = Storage.LoadKey("massive");
        return key.Length > 0 ? key : CurrentSrc() == "massive" ? _apiKey.Text.Trim() : "";
    }

    /// <summary>Before a scan: today's market list, when the ranking wants one and a key can build it.
    /// Never fatal to a scan that only wants ranks; the leaders universe has nothing to scan without it,
    /// so there it is. At most once a day; which tickers are common stock, once in 30.</summary>
    async Task<bool> ReadyMarket(string source, string? to, bool must)
    {
        _marketNote = "";
        string today = LocalDay(), key = MassiveKey();
        if (source == "demo" || (!must && (_momAgainst.SelectedIndex == 1 || key.Length == 0
                                           || (to != null && string.CompareOrdinal(to, today) < 0)))) return true;
        if (CachedMarket() is { } c && c.Built == today) return true;
        if (key.Length == 0)
        {
            _scanMeta.Text = "The market list is built from Massive. Choose Massive as the data source, paste your free key, " +
                             "tick Remember, then scan from any source.";
            return false;
        }
        var ct = NewScanToken();
        SetBusy(true);
        void Note(string what) => _scanMeta.Text = $"building today\u2019s market list from Massive · {what}…";
        try
        {
            var saved = Storage.LoadCommon();
            string monthAgo = DateTime.UtcNow.AddDays(-30).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            HashSet<string> common;
            if (saved != null && string.CompareOrdinal(saved.Built, monthAgo) > 0) common = saved.Tickers.Split(',').ToHashSet();
            else
                try
                {
                    common = await Providers.CommonStocks(key, n => Spend("massive", n), Note, ct);
                    Storage.SaveCommon(new Storage.CommonCache
                    {
                        Built = DateTime.UtcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), Tickers = string.Join(",", common),
                    });
                }
                catch (Exception e) when (e is not OperationCanceledException && saved != null) { common = saved.Tickers.Split(',').ToHashSet(); }   // an old list beats none
            var list = await Providers.BuildMarket(key, common, n => Spend("massive", n), Note, ct);
            Storage.SaveMarket(today, list);
            _market = (today, list); _marketRead = true; _marketRef = null;
            UpdateUniverseHelp();
            if (source == "massive") await Sleep(Providers.Get("massive").PaceMs, ct);     // the scan spends from the same 5 a minute
        }
        catch (OperationCanceledException) { }
        catch (Exception e)
        {
            if (must) { _scanMeta.Text = e.Message; return false; }
            _marketNote = $" · no market list today ({(e.Message.Length > 70 ? e.Message[..70] : e.Message)})";
        }
        finally { SetBusy(false); }
        if (ct.IsCancellationRequested) { _scanMeta.Text = "stopped"; return false; }
        return true;
    }

    string _quoteNote = "";

    /// <summary>After a scan, a live quote for each match in the order shown (since v1.22.0, opt in):
    /// one request per card at the source's own pace, charged to the daily ledger. The HTML app's
    /// fetchQuotes.</summary>
    async Task FetchQuotes(string source, string key, CancellationToken ct)
    {
        _quoteNote = "";
        if (!_liveQuotes.Checked || !Providers.QuotesAvailable(source)) return;
        var p = Providers.Get(source);
        string mode = SortMode();
        var list = ShownResults().Where(r => r.Error == null && r.A != null && r.Series is { Count: > 0 })
            .OrderBy(r => SortKey(r, mode), Comparer<(int, double, double, string)>.Create(Cmp)).ToList();
        int done = 0, failed = 0;
        string stopped = "";
        string today = DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        foreach (var r in list)
        {
            if (ct.IsCancellationRequested) break;
            if (source != "demo" && p.Daily != null && Storage.QuotaUsedToday(source) >= p.Daily) { stopped = $" · {p.Label} daily budget spent"; break; }
            Progress(done, list.Count, $"live quotes · {r.Sym}");
            try
            {
                Providers.Quote q;
                if (source == "demo") q = Providers.DemoQuote(r.Sym, r.Series![^1].Price, today);
                else { Spend(source, 1); q = await Task.Run(() => Providers.FetchQuote(source, r.Sym, key, ct), ct); }
                r.Quote = q; r.QuoteError = null;
                r.QuoteRead = LiveQuote.Read(r.A!.Risk, q.Price);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception e) { failed++; r.Quote = null; r.QuoteError = e.Message; }
            done++;
            foreach (Control c in _grid.Controls) if (c is CardControl cc && ReferenceEquals(cc.Result, r)) { cc.RefreshText(); cc.Invalidate(); }
            if (source != "demo" && p.PaceMs > 0 && done < list.Count && !ct.IsCancellationRequested)
                for (int w = (int)Math.Ceiling(p.PaceMs / 1000.0); w > 0 && !ct.IsCancellationRequested; w--)
                {
                    Progress(done, list.Count, $"live quotes · next in {w}s (rate limit)");
                    await Sleep(1000, ct);
                }
        }
        if (done > 0) _quoteNote = $" · live quotes {done - failed}/{list.Count}{(failed > 0 ? $" ({failed} failed)" : "")}{stopped}";
    }

    static string MemKey(string source, double pct, int depth, string sym) =>
        $"{source}|{pct.ToString(System.Globalization.CultureInfo.InvariantCulture)}|{depth}|{sym}";

    string ChangedText()
    {
        int n = _results.Count(r => r.Since != null);
        return n > 0 ? $" · {n} changed since your last scan" : "";
    }

    /// <summary>The filters as one value, read once per scan.</summary>
    sealed record ScanFilter(HashSet<string> Sig, HashSet<string> Str, string Stage, string? From, string? To,
                             double MinLiq, bool NoJumps)
    {
        public bool Ranged => From != null || To != null;
    }

    ScanFilter CurrentFilter(HashSet<string> sig, HashSet<string> str, string stage, string? from, string? to) =>
        new(sig, str, stage, from, to, LiqValues[Math.Clamp(_liq.SelectedIndex, 0, LiqValues.Length - 1)], _noJumps.Checked);

    /// <summary>ONE filter chain for both scan paths (since v1.18.0) — the HTML app's `filterMiss`,
    /// same order, same keys. The watchlist and the universe scan each carried their own copy, and two
    /// copies of a rule are two chances to disagree. Returns the first filter that drops the result,
    /// or null when it passes. A source that sent no volume is never dropped for liquidity.</summary>
    static string? FilterMiss(Analysis a, TapeCheck t, ScanFilter f)
    {
        if (!f.Sig.Contains(a.Signal)) return "signal";
        if (!f.Str.Contains(a.Strength)) return "strength";
        if (f.Stage != "any" && a.Stage != f.Stage) return "stage";
        if (f.Ranged)
        {
            // the stage-defining date: wave-5 end for complete, wave-4 end for approaching
            string? d = a.Stage == "complete" ? a.W5Date : a.Stage == "approaching" ? a.W4Date : null;
            if (d == null || (f.From != null && string.CompareOrdinal(d, f.From) < 0)
                          || (f.To != null && string.CompareOrdinal(d, f.To) > 0)) return "dates";
        }
        if (f.MinLiq > 0 && t.DollarVol is double dv && dv < f.MinLiq) return "liquidity";
        if (f.NoJumps && t.Jumps.Count > 0) return "jumps";
        return null;
    }

    static int Cmp((int, double, double, string) x, (int, double, double, string) y)
    {
        int c = x.Item1.CompareTo(y.Item1); if (c != 0) return c;
        c = x.Item2.CompareTo(y.Item2); if (c != 0) return c;
        c = x.Item3.CompareTo(y.Item3); if (c != 0) return c;
        return string.CompareOrdinal(x.Item4, y.Item4);
    }

    CardControl NewCard(ScanResult r)
    {
        var card = new CardControl(r);
        card.CardClicked += res => { using var f = new DetailForm(res); f.ShowDialog(this); };
        return card;
    }

    // Insert one card in sorted position instead of tearing down and rebuilding the
    // whole grid on every incoming result (which was O(n^2) control churn across a
    // scan, and reset the scroll position under the user's cursor each time).
    void PushAndRender(ScanResult r)
    {
        _results.Add(r);
        if (r.Error == null) r.View = ViewOf(r.Mom, r.Src);
        if (!Passes(r)) { if (_grid.Controls.Count == 0) ShowNoMomentum(); return; }
        string mode = SortMode();
        var key = SortKey(r, mode);
        int at = _grid.Controls.Count;
        for (int i = 0; i < _grid.Controls.Count; i++)
            if (Cmp(SortKey(((CardControl)_grid.Controls[i]).Result, mode), key) > 0) { at = i; break; }
        _grid.SuspendLayout();
        var card = NewCard(r);
        _grid.Controls.Add(card);
        _grid.Controls.SetChildIndex(card, at);
        _grid.ResumeLayout();
        CenterGrid();
        _empty.Visible = false;
        _export.Enabled = _results.Any(x => x.Error == null);
    }

    // Full rebuild — only on an explicit re-sort, not per result.
    void RenderGrid()
    {
        string mode = SortMode();
        RefreshViews();
        var sorted = ShownResults().OrderBy(r => SortKey(r, mode), Comparer<(int, double, double, string)>.Create(Cmp)).ToList();
        var scroll = _grid.AutoScrollPosition;
        _grid.SuspendLayout();
        ClearGrid();
        foreach (var r in sorted) _grid.Controls.Add(NewCard(r));
        _grid.ResumeLayout();
        CenterGrid();
        _grid.AutoScrollPosition = new Point(-scroll.X, -scroll.Y);
        _empty.Visible = _results.Count == 0 && _mode != "explore";
        if (sorted.Count == 0 && _results.Count > 0) ShowNoMomentum();
        _export.Enabled = sorted.Any(x => x.Error == null);
    }

    void ShowNoMomentum()
    {
        _empty.Visible = _mode != "explore";
        _empty.Text = "No matches with those momentum filters. Change them under Show momentum; nothing is scanned again.";
    }

    // A scan is transient — run the next one and the last one is gone. Six months in,
    // that's the difference between a tool you can keep notes from and one you can't.
    void ExportCsv()
    {
        var rows = ShownResults().Where(r => r.Error == null && r.A != null).ToList();
        if (rows.Count == 0) { _scanMeta.Text = "nothing to export"; return; }
        using var dlg = new SaveFileDialog
        {
            Title = "Export matches",
            Filter = "CSV file (*.csv)|*.csv|All files (*.*)|*.*",
            FileName = $"tidewatch-{_mode}-{DateTime.Now:yyyy-MM-dd-HHmm}.csv",
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        static string Q(string? s)
        {
            s ??= "";
            return s.Contains(',') || s.Contains('"') || s.Contains('\n')
                ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
        }
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var sb = new System.Text.StringBuilder();
        // The practitioner columns export too. A scan you keep notes from is one you can
        // check yourself against later, and "what was the stop I'd have taken?" is the
        // question that makes an old scan worth anything. `target` is blank rather than
        // negative when the projection ran below zero — same withholding as the UI.
        sb.AppendLine("symbol,company,price,signal,strength,pattern_fit_pct,stage,tentative,wave_position," +
                      "wave4_end,wave5_end,wave5_target,stop,invalidation,target,risk_reward,live,rationale," +
                      "dollar_volume_20d,thin,penny,jumps,last_jump,changed_since_last_scan,live_price,live_vs_levels," +
                      "momentum_return_pct,momentum_rank,momentum_fifth,momentum_ranked_against");
        string mode = SortMode();
        foreach (var r in rows.OrderBy(r => SortKey(r, mode), Comparer<(int, double, double, string)>.Create(Cmp)))
        {
            var a = r.A!;
            var k = a.Risk;
            sb.AppendLine(string.Join(",", new[]
            {
                Q(r.Sym), Q(Universes.CompanyName(r.Sym)), Fmt.Num(a.CurrentPrice),
                Q(a.Signal), Q(a.Strength), Math.Round(a.Confidence * 100).ToString(inv),
                Q(a.Stage), a.Tentative ? "yes" : "no", Q(a.WavePosition),
                Q(a.W4Date), Q(a.W5Date),
                a.W5TargetOut is double w5t ? Fmt.Num(w5t) : "",
                k != null ? Fmt.Num(k.Stop) : "",
                k?.Invalid is double inv2 ? Fmt.Num(inv2) : "",
                k?.Target is double tgt2 ? Fmt.Num(tgt2) : "",
                k?.Rr is double rr2 ? Fmt.ToFixed(rr2, 2) : "",   // the HTML export's toFixed(2), exactly
                k == null ? "" : k.Live ? "yes" : "no",
                Q(a.Rationale),
                r.Tape?.DollarVol is double dv ? Math.Round(dv, MidpointRounding.AwayFromZero).ToString(inv) : "",
                r.Tape == null ? "" : r.Tape.Thin ? "yes" : "no",
                r.Tape == null ? "" : r.Tape.Penny ? "yes" : "no",
                r.Tape?.Jumps.Count.ToString(inv) ?? "",
                r.Tape is { Jumps.Count: > 0 } tj ? Q($"{tj.Jumps[^1].Date} {TapeWords.PctMove(tj.Jumps[^1].Ratio)}") : "",
                Q(r.Since?.Text),
                r.Quote is { Price: > 0 } lq ? Fmt.Num(lq.Price) : "",
                r.QuoteRead?.State ?? "",
                r.View.Ret is double mr ? Fmt.ToFixed(mr * 100, 1) : "",
                r.View.Rank is int mk ? mk.ToString(inv) : "",
                r.View.Fifth is int mf ? Momentum.Fifths[mf] : "",
                r.View.Rank != null ? Q(Momentum.Against(r.View)) : "",
            }));
        }
        try
        {
            File.WriteAllText(dlg.FileName, sb.ToString(), new System.Text.UTF8Encoding(true));
            _scanMeta.Text = $"exported {rows.Count} match{(rows.Count == 1 ? "" : "es")} → {Path.GetFileName(dlg.FileName)}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not write the file:\n\n{ex.Message}", "Export failed",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    // Keyboard: a scanner that runs for minutes at a time needs Stop and Run under the fingers,
    // and mode switching without hunting for the tab buttons.
    //
    // Dispatched from the ONE table in Menus.cs rather than a switch of its own. It was a switch
    // until 2026-09-02, and the six keys in it appeared nowhere else in the app: not in a menu, not
    // in a tooltip, not in any window. A shortcut nobody can discover is a shortcut nobody uses,
    // and a shortcut listed in one place and handled in another is two places that drift.
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        foreach (var h in Keys_)
        {
            if (keyData != h.Key && keyData != h.Alias) continue;
            if (h.Live != null && !h.Live()) return false;   // Esc only stops a scan that is running
            h.Go();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // One live scan at a time; retire the previous token source rather than leaking it.
    CancellationToken NewScanToken()
    {
        var old = _cts;
        _cts = new CancellationTokenSource();
        old?.Dispose();
        return _cts.Token;
    }

    // abortable sleep
    static async Task Sleep(int ms, CancellationToken ct)
    {
        try { await Task.Delay(ms, ct); } catch (OperationCanceledException) { }
    }

    (HashSet<string> sig, HashSet<string> str, string stage) Filters()
    {
        var sig = new HashSet<string>();
        if (_sigBuy.Checked) sig.Add("BUY");
        if (_sigSell.Checked) sig.Add("SELL");
        if (_sigHold.Checked) sig.Add("HOLD");
        var str = new HashSet<string>();
        if (_strStrong.Checked) str.Add("strong");
        if (_strModerate.Checked) str.Add("moderate");
        if (_strLow.Checked) str.Add("low");
        string stage = _stage.SelectedIndex switch { 1 => "approaching", 2 => "complete", _ => "any" };
        return (sig, str, stage);
    }

    // ============================================================ scans

    async Task RunWatchlist()
    {
        string source = CurrentSrc(), key = _apiKey.Text.Trim();
        var p = Providers.Get(source);
        double pct = _thr.Value / 2.0; int depth = _depth.Value;
        var tickers = Universes.ParseTickers(_tickers.Text);
        string? from = DateOf(_from), to = DateOf(_to);
        bool ranged = from != null || to != null;
        var (selSig, selStr, stageSel) = Filters();
        var F = CurrentFilter(selSig, selStr, stageSel, from, to);

        if (tickers.Count == 0) { _scanMeta.Text = "Add at least one ticker"; return; }
        if (selSig.Count == 0) { _scanMeta.Text = "Select at least one signal (Buy / Sell / Hold)"; return; }
        if (selStr.Count == 0) { _scanMeta.Text = "Select at least one strength tier"; return; }
        if (from != null && to != null && string.CompareOrdinal(from, to) > 0) { _scanMeta.Text = "Pattern \"after\" date is later than \"before\" date"; return; }
        if (p.NeedsKey && key.Length == 0) { _scanMeta.Text = "API key required for live data"; return; }

        string today = DateTime.Today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        string? fetchTo = ranged ? (to ?? today) : null;   // deep history ending at `to`, keep lead-in
        if (!await ReadyMarket(source, to, must: false)) return;
        var ct = NewScanToken();
        SetBusy(true);
        _empty.Visible = false;
        _results.Clear(); _pool.Clear(); _meta = null; ClearGrid();
        int scanned = 0, hits = 0, errStreak = 0;
        var hid = new Hidden();
        var last = Storage.LoadScans();
        string? stoppedWhy = null;

        for (int i = 0; i < tickers.Count && !ct.IsCancellationRequested; i++)
        {
            // stop before spending a request we know the free tier won't honour
            if (p.Daily != null && Storage.QuotaUsedToday(source) >= p.Daily)
            {
                stoppedWhy = $"daily {p.Label} budget spent (~{p.Daily}/day) — resumes after midnight, or switch source";
                break;
            }
            string sym = tickers[i];
            scanned++;
            try
            {
                Spend(source, 1);
                var bars = await Task.Run(() => Providers.FetchSeries(source, sym, key, null, fetchTo, ct), ct);
                var series = Providers.WaveBars(source, bars, ranged);
                if (ct.IsCancellationRequested) break;
                errStreak = 0;
                if (series.Count < 25) PushAndRender(new ScanResult { Sym = sym, Error = $"only {series.Count} sessions (need ~25+)" });
                else
                {
                    Analysis? a = null;
                    try { a = await Task.Run(() => Engine.Analyze(series, pct, depth), ct); } catch { }
                    if (a != null)
                    {
                        var tape = Tape.Check(series);
                        string? why = FilterMiss(a, tape, F);
                        var (since, sinceAt) = Remember(last, MemKey(source, pct, depth, sym), a, series);
                        var mom = Providers.MomentumFor(source, sym, bars, ranged ? to : null, CachedMarket()?.List);
                        if (mom.Ret is double mret) _pool.Add(mret);
                        if (why == null) { hits++; PushAndRender(new ScanResult { Sym = sym, Series = series, A = a, Tape = tape, Src = source, Since = since, SinceAt = sinceAt, Mom = mom }); }
                        else hid.Add(why);
                    }
                }
            }
            catch (OperationCanceledException) { break; }
            catch (Exception err)
            {
                PushAndRender(new ScanResult { Sym = sym, Error = err.Message });
                if (source != "demo" && ++errStreak >= 3)
                {
                    stoppedWhy = $"stopped after {errStreak} consecutive errors — likely key or quota (run the self-check under \"Data sources\")";
                    break;
                }
            }
            Progress(i + 1, tickers.Count, $"{hits} match{(hits == 1 ? "" : "es")} · {p.Label}");
            if (!ct.IsCancellationRequested && p.PaceMs > 0 && i < tickers.Count - 1)
            {
                if (p.PerMin != null && source != "demo")
                    for (int w = (int)Math.Ceiling(p.PaceMs / 1000.0); w > 0 && !ct.IsCancellationRequested; w--)
                    {
                        Progress(i + 1, tickers.Count, $"{hits} match{(hits == 1 ? "" : "es")} · next in {w}s (rate limit)");
                        await Sleep(1000, ct);
                    }
                else await Sleep(p.PaceMs, ct);
            }
        }

        bool aborted = ct.IsCancellationRequested;
        int errs = _results.Count(r => r.Error != null);
        if (_results.Count == 0 && !aborted)
        {
            _empty.Visible = true;
            _empty.Text = ranged || stageSel != "any" || !selSig.Contains("HOLD") || !selStr.Contains("low") || F.MinLiq > 0 || F.NoJumps
                ? "None of your watchlist tickers matched those filters. Loosen the signal/strength/stage filters or clear the dates."
                : "No results — check your tickers and data source.";
        }
        Storage.SaveScans(last);
        _quoteNote = "";
        if (!aborted && stoppedWhy == null) await FetchQuotes(source, key, ct);
        _meta = new ScanMeta($"{Stamp()} · {scanned} scanned", hid, stoppedWhy != null, stoppedWhy != null ? $" · {stoppedWhy}"
            : $"{(errs > 0 ? $" · {errs} error{(errs == 1 ? "" : "s")}" : "")}{(aborted ? " · stopped" : "")}{_marketNote}");
        _progress.Visible = false;
        SetBusy(false);
        ShowMeta();
    }

    // Results on screen can be minutes or hours old; stamp them so a stale grid
    // isn't mistaken for a fresh one.
    static string Stamp() => DateTime.Now.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);

    async Task RunDiscover()
    {
        string source = CurrentSrc(), key = _apiKey.Text.Trim();
        var p = Providers.Get(source);
        double pct = _thr.Value / 2.0; int depth = _depth.Value;
        int batchSize = Math.Max(1, Math.Min(int.TryParse(_batch.Text, out var bz) ? bz : p.Batch, p.PerMin ?? 50));
        if (CurrentUni() == "penny" && !await EnsurePennyUniverse()) return;
        if (p.NeedsKey && key.Length == 0) { _scanMeta.Text = "API key required for live data"; return; }
        if (!await ReadyMarket(source, DateOf(_to), must: CurrentUni() == "leaders")) return;
        var universe = CurrentUniverse();
        string? from = DateOf(_from), to = DateOf(_to);
        bool ranged = from != null || to != null;
        var (selSig, selStr, stageSel) = Filters();
        var F = CurrentFilter(selSig, selStr, stageSel, from, to);

        if (universe.Count == 0) { _scanMeta.Text = "Universe is empty"; return; }
        if (selSig.Count == 0) { _scanMeta.Text = "Select at least one signal (Buy / Sell / Hold)"; return; }
        if (selStr.Count == 0) { _scanMeta.Text = "Select at least one strength tier"; return; }
        if (from != null && to != null && string.CompareOrdinal(from, to) > 0) { _scanMeta.Text = "Pattern \"after\" date is later than \"before\" date"; return; }
        if (p.NeedsKey && key.Length == 0) { _scanMeta.Text = "API key required for live data"; return; }

        bool useTDBatch = source == "twelvedata" && !ranged;
        string today = DateTime.Today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        string? fetchTo = ranged ? (to ?? today) : null;
        int offset = Math.Max(0, int.TryParse(_offset.Text, out var off) ? off : 0);
        if (offset >= universe.Count) offset = 0;   // finished the universe last time — wrap round
        var ct = NewScanToken();
        SetBusy(true);
        _empty.Visible = false;
        _results.Clear(); _pool.Clear(); _meta = null; ClearGrid();
        int scanned = 0, hits = 0, errStreak = 0;
        var hid = new Hidden();
        string? stoppedWhy = null;
        var last = Storage.LoadScans();
        string cap = p.Daily?.ToString() ?? "∞";

        for (int i = offset; i < universe.Count && !ct.IsCancellationRequested; i += batchSize)
        {
            // The daily budget is spent against the calendar day, not this run — so
            // this check reads the persisted tally and picks up where earlier runs
            // (and earlier watchlist scans) left off.
            if (p.Daily != null && Storage.QuotaUsedToday(source) + batchSize > p.Daily)
            {
                stoppedWhy = $"reached the {p.Label} free cap (~{p.Daily}/day, counted across every run since midnight); " +
                             $"resume at index {i} — \"Start at index\" has been set for you";
                _offset.Text = i.ToString();
                break;
            }
            var batch = universe.Skip(i).Take(batchSize).ToList();
            var tBatch = Environment.TickCount64;

            var fetched = new Dictionary<string, (List<SeriesPoint>? Series, string? Error)>();
            if (useTDBatch)
            {
                try { fetched = await Task.Run(() => Providers.FetchTDBatch(batch, key, ct), ct); }
                catch (OperationCanceledException) { break; }
                catch (Exception e) { foreach (var s in batch) fetched[s] = (null, e.Message); }
            }
            else
            {
                int consec = 0;
                for (int k = 0; k < batch.Count && !ct.IsCancellationRequested; k++)
                {
                    Progress(scanned + k, universe.Count - offset, $"{hits} match{(hits == 1 ? "" : "es")} · fetching {batch[k]}…");
                    try
                    {
                        fetched[batch[k]] = (await Task.Run(() => Providers.FetchSeries(source, batch[k], key, null, fetchTo, ct), ct), null);
                        consec = 0;
                    }
                    catch (OperationCanceledException) { break; }
                    catch (Exception e)
                    {
                        fetched[batch[k]] = (null, e.Message);
                        // errors that repeat back-to-back are key/quota — stop pacing through a dead batch
                        if (source != "demo" && ++consec >= 3)
                        {
                            for (int m = k + 1; m < batch.Count; m++) fetched[batch[m]] = (null, "skipped after repeated errors");
                            break;
                        }
                    }
                    if (p.PaceMs > 0 && k < batch.Count - 1) await Sleep(p.PaceMs, ct);
                }
            }
            if (ct.IsCancellationRequested) break;
            // Twelve Data meters batch requests per symbol, not per HTTP call, so
            // symbol count is the right unit for every provider here.
            Spend(source, batch.Count);

            // a fully-failed batch on a live provider is almost always key/quota
            var bErrs = batch.Where(s => fetched.TryGetValue(s, out var f) && f.Error != null).ToList();
            if (source != "demo" && bErrs.Count == batch.Count) errStreak += bErrs.Count; else errStreak = 0;
            if (errStreak >= 3)
            {
                string why = fetched[bErrs[0]].Error ?? "";
                if (why.Length > 70) why = why[..70];
                stoppedWhy = $"stopped after {errStreak} consecutive errors (\"{why}\") — likely key or quota; run the self-check under \"Data sources\"";
                break;
            }

            foreach (var sym in batch)
            {
                scanned++;
                if (!fetched.TryGetValue(sym, out var f) || f.Error != null || f.Series == null || f.Series.Count < 25) continue;
                var series = Providers.WaveBars(source, f.Series, ranged);
                Analysis? a;
                try { a = await Task.Run(() => Engine.Analyze(series, pct, depth), ct); } catch { continue; }
                var tape = Tape.Check(series);
                string? why = FilterMiss(a, tape, F);
                var (since, sinceAt) = Remember(last, MemKey(source, pct, depth, sym), a, series);
                var mom = Providers.MomentumFor(source, sym, f.Series, ranged ? to : null, CachedMarket()?.List);
                if (mom.Ret is double mret) _pool.Add(mret);
                if (why != null) { hid.Add(why); continue; }
                hits++;
                PushAndRender(new ScanResult { Sym = sym, Series = series, A = a, Tape = tape, Src = source, Since = since, SinceAt = sinceAt, Mom = mom });
            }
            Progress(scanned, universe.Count - offset,
                $"{hits} match{(hits == 1 ? "" : "es")} · ~{Storage.QuotaUsedToday(source)}/{cap} reqs today");
            _scanMeta.Text = $"{scanned} screened · {hits} match{(hits == 1 ? "" : "es")}{ChangedText()}{hid}";
            Storage.SaveScans(last);
            // remember how far we got, so a crash or a close mid-scan doesn't lose the place
            _offset.Text = Math.Min(universe.Count, i + batchSize).ToString();

            // cooldown so this batch doesn't exceed perMin, minus time already spent fetching
            if (!ct.IsCancellationRequested && source != "demo" && p.PerMin != null && i + batchSize < universe.Count)
            {
                long budgetMs = (long)Math.Ceiling((double)batchSize / p.PerMin.Value * 60000);
                long wait = Math.Max(0, budgetMs - (Environment.TickCount64 - tBatch));
                for (int w = (int)Math.Ceiling(wait / 1000.0); w > 0 && !ct.IsCancellationRequested; w--)
                {
                    Progress(scanned, universe.Count - offset, $"{hits} match{(hits == 1 ? "" : "es")} · cooling down {w}s (rate limit)");
                    await Sleep(1000, ct);
                }
            }
        }

        bool aborted = ct.IsCancellationRequested;
        if (_results.Count == 0 && !aborted)
        {
            _empty.Visible = true;
            _empty.Text = stoppedWhy != null
                ? "The scan stopped because the data provider kept erroring. Check your key/quota with the connectivity self-check under \"Data sources & free limits\", or switch the source to Demo to confirm the app itself is healthy."
                : ranged || stageSel != "any"
                ? "No stocks in this batch matched those filters. Loosen the signal/strength/stage filters, widen the dates, or scan more of the universe."
                : "No matches for your signal/strength filters in this batch. Loosen the filters or scan more of the universe.";
        }
        Storage.SaveScans(last);
        _quoteNote = "";
        if (!ct.IsCancellationRequested && stoppedWhy == null) await FetchQuotes(source, key, ct);
        _meta = new ScanMeta($"{Stamp()} · {scanned} screened", hid, false, $"{(aborted ? " · stopped" : "")}{(stoppedWhy != null ? " · " + stoppedWhy : "")}{_marketNote}");
        _progress.Visible = false;
        SetBusy(false);
        ShowMeta();
    }

    async Task RunExplore()
    {
        string source = CurrentSrc(), key = _apiKey.Text.Trim();
        var p = Providers.Get(source);
        string sym = Universes.ParseTickers(_exSym.Text).FirstOrDefault() ?? "";
        string? from = DateOf(_exFrom), to = DateOf(_exTo);
        if (sym.Length == 0) { _exHead.Text = "Enter a ticker to chart."; return; }
        if (from != null && to != null && string.CompareOrdinal(from, to) > 0) { _exHead.Text = "\"From\" date is after \"To\" date."; return; }
        if (p.NeedsKey && key.Length == 0) { _exHead.Text = "API key required for live data (or switch to Demo)."; return; }

        var ct = NewScanToken();
        SetBusy(true);
        _exHead.Text = $"{sym} — loading {p.Label} data…";
        _exNote.Text = "";
        try
        {
            Spend(source, 1);
            var data = await Task.Run(() => Providers.FetchOhlc(source, sym, key, from, to, ct), ct);
            if (data.Count < 5) throw new Exception("not enough data returned");
            string co = Universes.CompanyName(sym);
            int n = data.Count;
            var last = data[n - 1]; var prev = n > 1 ? data[n - 2] : last;
            double dayChg = (last.C - prev.C) / (prev.C == 0 ? 1 : prev.C) * 100;
            _exHead.ForeColor = Theme.Txt;
            _exHead.Text = $"{sym}{(co.Length > 0 ? "  ·  " + co : "")}   {Fmt.Price(last.C)}   " +
                $"{(dayChg >= 0 ? "▲ +" : "▼ ")}{dayChg:0.00}% today";
            _exTools.Visible = true;
            _exChart.Synthetic = source == "demo";
            // The count on THIS window (since v1.19.0): the scan's engine and settings, read on
            // Explore's window, so it can differ from a card's 240 sessions. Set before SetData,
            // whose first frame is the count.
            var series = data.Select(d => new SeriesPoint(d.C, d.Date, d.V)).ToList();
            double pct = _thr.Value / 2.0; int depth = _depth.Value;
            Analysis? ana = null;
            try { ana = await Task.Run(() => Engine.Analyze(series, pct, depth), ct); }
            catch (OperationCanceledException) { throw; }
            catch { ana = null; }
            var tape = Tape.Check(series);
            _exChart.Wave = ana; _exChart.Tape = tape;
            var mom = Providers.MomentumFor(source, sym, series, to, CachedMarket()?.List);
            var momView = ViewOf(mom, source, explore: true);
            _exMom.Set(momView);
            _exResult = ana == null ? null : new ScanResult { Sym = sym, Series = series, A = ana, Tape = tape, Src = source, Mom = mom, View = momView };
            ShowExCall(ana, tape);
            _exChart.SetData(data);
            RenderExStats(data);
            string? f0 = data[0].Date, f1 = last.Date;
            _exNote.Text = $"{n} sessions{(f0 != null && f1 != null ? $" · {f0} → {f1}" : "")} · " +
                $"{(source == "demo" ? "synthetic demo candles" : p.Label + " data")}. Daily OHLC; volume in the lower " +
                "panel. The wave count in white is the scan's engine and settings, read on this window. Not investment advice.";
        }
        catch (OperationCanceledException) { _exHead.Text = $"{sym} — stopped"; }
        catch (Exception err)
        {
            _exHead.ForeColor = Theme.Sell;
            _exHead.Text = $"{sym} — {err.Message}";
            _exTools.Visible = false;
            _exWave.Visible = false;
            _exChart.Wave = null; _exChart.Tape = null; _exResult = null;
            _exStats.Controls.Clear();
        }
        SetBusy(false);
    }

    void ShowExCall(Analysis? a, TapeCheck t)
    {
        var flags = CardControl.Flags(new ScanResult { Tape = t });
        _exFlags.Text = string.Join("  ", flags.Select(f => f.Text));
        _exFlags.Visible = flags.Count > 0;
        if (a == null)
        {
            _exCall.Text = "No count: the engine could not read this window.";
            _exCall.ForeColor = Theme.Muted;
            _exFull.Visible = false;
        }
        else
        {
            string when = a.Stage == "approaching" && a.W4Date != null ? $" · wave-4 end {a.W4Date}"
                        : a.W5Date != null ? $" · 5th-wave end {a.W5Date}" : "";
            _exCall.Text = $"● {a.Signal} · {a.Strength}    {a.WavePosition}{when}";
            _exCall.ForeColor = Theme.SignalColor(a.Signal);
            _exFull.Visible = true;
        }
        _exWave.Visible = true;
    }

    void RenderExStats(List<OhlcBar> data)
    {
        int n = data.Count;
        var last = data[n - 1]; var prev = n > 1 ? data[n - 2] : last; var first = data[0];
        double dayChg = (last.C - prev.C) / (prev.C == 0 ? 1 : prev.C) * 100;
        double perChg = (last.C - first.C) / (first.C == 0 ? 1 : first.C) * 100;
        double hi = double.NegativeInfinity, lo = double.PositiveInfinity, vsum = 0;
        foreach (var d in data) { if (d.H > hi) hi = d.H; if (d.L < lo) lo = d.L; vsum += d.V; }

        _exStats.SuspendLayout();
        _exStats.Controls.Clear();
        void Tile(string k, string val, Color? c = null)
        {
            var t = new Panel { Size = new Size(118, 46), BackColor = Theme.Panel, Margin = new Padding(0, 4, 8, 0) };
            t.Controls.Add(new Label { Text = k, Font = Theme.Disp(7f), ForeColor = Theme.Faint, AutoSize = true, Location = new Point(6, 4) });
            t.Controls.Add(new Label { Text = val, Font = Theme.Mono(9f, FontStyle.Bold), ForeColor = c ?? Theme.Txt, AutoSize = true, Location = new Point(6, 20) });
            _exStats.Controls.Add(t);
        }
        Tile("Last close", Fmt.Price(last.C));
        Tile("Day change", (dayChg >= 0 ? "+" : "") + dayChg.ToString("0.00") + "%", dayChg >= 0 ? Theme.Buy : Theme.Sell);
        Tile("Period change", (perChg >= 0 ? "+" : "") + perChg.ToString("0.00") + "%", perChg >= 0 ? Theme.Buy : Theme.Sell);
        Tile("Period high", Fmt.Price(hi));
        Tile("Period low", Fmt.Price(lo));
        Tile("Avg volume", CandleChartControl.FmtVol(Math.Round(vsum / n)));
        Tile("Last volume", CandleChartControl.FmtVol(last.V));
        Tile("Sessions", n.ToString());
        _exStats.ResumeLayout();
    }
}
