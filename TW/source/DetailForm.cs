namespace Tidewatch;

// Detail view for one result — the HTML app's slide-in drawer as a window:
// header, zoomable wave chart with layer toggles, hypothesis, Elliott rule
// checks, and Fibonacci relationships.
public class DetailForm : Form
{
    readonly WaveChartControl _chart = new();
    readonly List<Label> _wrapLabels = new();
    // The "why" column of a reference table wraps too, but it does not get the whole
    // width — the level and the price sit to its left. Wrapping it at the full width
    // pushes the table past the scroll pane and costs the window a horizontal scrollbar
    // at the 880px minimum, which is exactly where the room is tightest.
    readonly List<Label> _tableWhyLabels = new();
    const int TableWhyInset = 250;
    readonly TableLayoutPanel _stack;
    readonly Panel _scroll;
    YearChart? _year;

    public DetailForm(ScanResult r)
    {
        Text = $"{r.Sym} — Tidewatch";
        Icon = Theme.AppIcon;
        BackColor = Theme.Panel;
        ForeColor = Theme.Txt;
        Font = Theme.Disp(9f);
        StartPosition = FormStartPosition.CenterParent;
        var work = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 800);
        Size = new Size(Math.Min(780, work.Width - 40), Math.Min(860, work.Height - 40));
        MinimumSize = new Size(520, 480);
        KeyPreview = true;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Close(); };

        _scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(18) };
        Controls.Add(_scroll);

        _stack = new TableLayoutPanel
        {
            Location = new Point(18, 18), AutoSize = true, ColumnCount = 1,
            GrowStyle = TableLayoutPanelGrowStyle.AddRows,
        };
        _stack.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _scroll.Controls.Add(_stack);
        _scroll.Resize += (_, _) => ApplyWidth();

        BuildContent(r);
        ApplyWidth();
    }

    // Literal ampersands survive here — "Invalidation & targets", "sub-waves & wave-5
    // projection". See Theme.NoMnemonics.
    protected override void OnLoad(EventArgs e) { base.OnLoad(e); Theme.NoMnemonics(this); }

    void ApplyWidth()
    {
        int w = Math.Max(400, _scroll.ClientSize.Width - 40);
        foreach (var l in _wrapLabels) l.MaximumSize = new Size(w, 0);
        foreach (var l in _tableWhyLabels) l.MaximumSize = new Size(Math.Max(180, w - TableWhyInset), 0);
        // a row of buttons wraps only when it knows how wide it may be; without this its end was cut off
        foreach (var f in _stack.Controls.OfType<FlowLayoutPanel>()) f.MaximumSize = new Size(w, 0);
        _chart.Width = w;
        if (_year != null) _year.Width = w;
    }

    void Add(Control c) => _stack.Controls.Add(c);

    void BuildContent(ScanResult r)
    {
        // --- header ---
        var head = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = new Padding(0, 0, 0, 6) };
        head.Controls.Add(new Label
        {
            Text = r.Sym, Font = Theme.Disp(16f, FontStyle.Bold), ForeColor = Theme.Txt,
            AutoSize = true, Margin = new Padding(0, 0, 10, 0),
        });
        if (r.A != null)
            head.Controls.Add(new Label
            {
                Text = Fmt.Price(r.A.CurrentPrice), Font = Theme.Mono(11f),
                ForeColor = Theme.Muted, AutoSize = true, Margin = new Padding(0, 7, 10, 0),
            });
        string co = Universes.CompanyName(r.Sym);
        if (co.Length > 0)
            head.Controls.Add(new Label
            {
                Text = co, Font = Theme.Disp(9.5f), ForeColor = Theme.Muted,
                AutoSize = true, Margin = new Padding(0, 9, 0, 0),
            });
        Add(head);

        if (r.Error != null || r.A == null || r.Series == null)
        {
            AddText($"Could not analyze: {r.Error ?? "no data"}", Theme.Hold, 10f);
            return;
        }

        var a = r.A;
        if (r.Mom != null) BuildMomentum(r, a);
        Color sc = Theme.SignalColor(a.Signal);
        AddText($"● {a.Signal} · {a.Strength} · fit {Math.Round(a.Confidence * 100)}", sc, 10f, bold: true);

        if (a.Stage == "approaching" && a.W4Date != null)
            AddText($"Wave-4 end · {a.W4Date}" +
                (a.W5TargetOut != null ? $" · projected wave-5 target ~{Fmt.Price(a.W5TargetOut.Value)}" : ""), Theme.Muted, 8.5f);
        if (a.Stage == "complete" && a.W5Date != null)
            AddText($"5th-wave end · {a.W5Date}", Theme.Muted, 8.5f);
        // the live quote, when the option fetched one (since v1.22.0)
        if (r.Quote is { Price: > 0 } lq)
        {
            double chq = (lq.Price - a.CurrentPrice) / a.CurrentPrice * 100;
            string when = lq.Demo ? "demo quote" : lq.AtMs is long ms ? "live " + DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime().ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture) : "live";
            AddText($"{when} · {Fmt.Price(lq.Price)} ({(chq >= 0 ? "+" : "\u2212")}{Fmt.ToFixed(Math.Abs(chq), 2)}% on the last close)" +
                    (r.QuoteRead is { State: not "between" } rd ? $": {rd.Text}." : "."),
                    r.QuoteRead is { State: not "between" } ? Theme.Hold : Theme.Muted, 8.5f);
        }
        // what changed since the last scan of it (since v1.20.0)
        if (r.Since != null)
            AddText($"Since your scan of {r.SinceAt ?? "an earlier day"}: {r.Since.Text}.", Theme.Sub, 8.5f);
        // the one data check that can sink the count gets a line above the chart, not just a section below it
        if (r.Tape is { Jumps.Count: > 0 } tj)
        {
            var j = tj.Jumps[^1];
            AddText($"Data check: {TapeWords.PctMove(j.Ratio)} in one day{(j.Date != null ? $" on {j.Date}" : "")}" +
                    (tj.Jumps.Count > 1 ? $" (and {tj.Jumps.Count - 1} more)" : "") +
                    ". The count may be built across it; see Data check below.", Theme.Hold, 8.5f);
        }

        // --- chart tools ---
        var tools = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = new Padding(0, 8, 0, 4) };
        Button Tool(string text, Action onClick)
        {
            var b = new Button { Text = text, AutoSize = true, Margin = new Padding(0, 0, 6, 0) };
            Theme.StyleButton(b);
            b.Click += (_, _) => onClick();
            tools.Controls.Add(b);
            return b;
        }
        Tool("Fit pattern", () => _chart.FitPattern());
        var zoomOut = Tool("− Zoom out", () => _chart.ZoomAt(1.7));
        Tool("+ Zoom in", () => _chart.ZoomAt(0.6));
        var full = Tool("Full view", () => _chart.FullView());
        tools.Controls.Add(new Label
        {
            Text = "scroll to zoom · drag to pan", ForeColor = Theme.Faint,
            Font = Theme.Disp(8f), AutoSize = true, Margin = new Padding(4, 8, 0, 0),
        });
        Add(tools);
        _chart.ViewChanged += () => { full.Enabled = !_chart.IsFullView; zoomOut.Enabled = !_chart.IsFullView; };

        // --- chart ---
        _chart.Height = 360;
        _chart.Margin = new Padding(0, 0, 0, 4);
        Add(_chart);
        _chart.SetResult(r);

        // --- layer toggles ---
        var toggles = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = new Padding(0, 0, 0, 8) };
        void Layer(string text, Color swatch, Action<bool> apply, bool on = true)
        {
            var cb = new CheckBox
            {
                Text = "■ " + text, Checked = on, AutoSize = true, ForeColor = swatch,
                Font = Theme.Disp(8.5f), Margin = new Padding(0, 0, 14, 0),
            };
            cb.CheckedChanged += (_, _) => { apply(cb.Checked); _chart.Invalidate(); };
            toggles.Controls.Add(cb);
        }
        toggles.Controls.Add(new Label
        {
            Text = "■ price", ForeColor = Theme.Trace, Font = Theme.Disp(8.5f),
            AutoSize = true, Margin = new Padding(0, 3, 14, 0),
        });
        Layer("wave labels 1–5 / 1–4", Theme.Txt, v => _chart.ShowLabels = v);
        Layer("sub-waves & wave-5 projection", Theme.Sub, v => _chart.ShowSubwaves = v);
        Layer("fib retracement", Theme.Hold, v => _chart.ShowFib = v);
        Layer("trend channel (2–4)", Theme.Trace, v => _chart.ShowChannel = v, on: false);
        Add(toggles);

        // --- hypothesis ---
        AddSection("Hypothesis");
        AddText($"{a.WavePosition}.  {a.Rationale}", Theme.Muted, 9f);

        // Two structural facts a count is judged on that the rule checks don't cover,
        // plus the correction's shape when there is one. Chips, because they are labels
        // on the count rather than findings about it.
        var chips = new List<string>();
        if (a.Structure?.Extended != null) chips.Add($"WAVE {a.Structure.Extended} EXTENDED");
        if (a.Structure?.Truncated == true) chips.Add("TRUNCATED FIFTH");
        if (chips.Count > 0) AddChips(chips);

        // --- the measured track record of this kind of setup (since v1.16.0) ---
        // What the strength tier is read from. Worded exactly as the HTML drawer words it.
        if (a.Evidence is { } ev)
        {
            AddSection("Track record");
            string name = SetupNames.TryGetValue(ev.Setup, out var nm) ? nm : ev.Setup;
            string Name = name.Length > 0 ? char.ToUpperInvariant(name[0]) + name[1..] : name;
            static string Pct(double v) => Fmt.ToFixed(v * 100, 1) + "%";
            if (ev.N == 0 || ev.Rate == null)
                AddText($"{Name} never appeared in the test data, so this call carries no measured edge and its strength is low.", Theme.Muted, 9f);
            else
            {
                string verdict = a.Strength == "strong" ? "measurably better than the market by itself, in 2021–23 and in 2024–26 alike"
                               : a.Strength == "moderate" ? (ev.Lo > ev.Base && !ev.Held
                                   ? "better than the market overall, but not in both periods tested (2021–23 and 2024–26)"
                                   : "better than the market by itself, but within the noise")
                               : ev.N < 100 ? "too few to say anything" : "no better than the market by itself";
                AddText($"{Name} moved one swing the right way before one swing against them {Pct(ev.Rate.Value)} of the time " +
                        $"(95% range {Pct(ev.Lo!.Value)}–{Pct(ev.Hi!.Value)}, {ev.N} setups). The market did that by itself " +
                        $"{Pct(ev.Base!.Value)} of the time. That is {verdict}, so this call's strength is {a.Strength}.", Theme.Txt, 9f);
                AddText("Measured walk-forward on 40 US stocks, 2021–26, at the default wave degree. They are survivors and it was a " +
                        "mostly rising market, so treat this as a guide rather than a promise. The fit score says how clean the " +
                        "pattern is; it does not predict the outcome, so it no longer sets the strength.", Theme.Muted, 8.5f);
            }
        }

        // --- data check (since v1.18.0): the HTML drawer's facts, in its words ---
        if (r.Tape is { } t)
        {
            AddSection("Data check");
            bool? adj = TapeWords.Adjusted(r.Src);
            string label = Providers.All.FirstOrDefault(p => p.Key == r.Src)?.Label ?? (r.Src.Length > 0 ? r.Src : "unknown source");
            AddText($"Last bar  {t.LastDate ?? "undated"} · {label}" +
                    (adj == true ? ", split-adjusted" : adj == false ? ", not split-adjusted" : ", synthetic"),
                    adj == false ? Theme.Hold : Theme.Muted, 9f);
            if (t.DollarVol is not double dv)
                AddText("Liquidity  unknown: this source sent no volume, so the liquidity filter lets the chart through.", Theme.Muted, 9f);
            else
                AddText($"Liquidity  {TapeWords.Dollars(dv)} a day, the median of the last {t.VolDays} sessions" +
                        (t.ZeroVol > 0 ? $". {t.ZeroVol} of them traded no shares, a halt or a day with no trades" : "") +
                        (t.Thin ? ". Thin: expect wide spreads, and orders that move the price." : "."),
                        t.Thin ? Theme.Hold : Theme.Muted, 9f);
            if (t.Penny)
                AddText("Penny stock  Under $5. Spreads are wide, share counts get diluted and prices can be pushed around, " +
                        "so size positions for that.", Theme.Hold, 9f);
            if (t.Jumps.Count == 0)
                AddText($"Jumps  None: no one-day move of +40% or \u221229% in the {r.Series.Count} sessions analyzed.", Theme.Muted, 9f);
            else
            {
                foreach (var j in Enumerable.Reverse(t.Jumps.Skip(Math.Max(0, t.Jumps.Count - 3)).ToList()))
                    AddText($"Jump  {TapeWords.PctMove(j.Ratio)} in one day{(j.Date != null ? $" on {j.Date}" : "")}" +
                            (j.Split != null ? $", the size of a {TapeWords.SplitName(j.Split)}" : "") + ". " +
                            (adj == false ? "This source does not adjust for splits, so if one happened that day, this count is built on it."
                             : adj == true ? "This source adjusts for splits, so it is most likely a real move. A count built across a gap like that is fragile."
                             : "A count built across a gap like that is fragile."), Theme.Hold, 9f);
                if (t.Jumps.Count > 3) AddText($"…and {t.Jumps.Count - 3} earlier.", Theme.Muted, 9f);
            }
        }

        // --- invalidation & targets ---
        // The heart of the practitioner layer. The thesis stop and the rule invalidation
        // are kept as SEPARATE rows with separate reasons: conflating them is how an
        // analyst talks themselves out of a stop.
        AddSection("Invalidation & targets");
        var k = a.Risk;
        if (k == null)
        {
            AddText("Levels are read off an actionable setup — waves 1–4 with a fifth pending, or a " +
                    "finished five. Neither is labeled here, so there is no level to defend.", Theme.Faint, 8.5f);
        }
        else
        {
            var rows = new List<(string Level, string Price, string Why, Color C)>();
            if (k.Target != null)
                rows.Add(("Target", Fmt.Price(k.Target.Value), k.TargetLabel, Theme.Sub));
            rows.Add(("Stop · thesis", Fmt.Price(k.Stop), k.StopLabel, Theme.Sell));
            if (k.Invalid != null)
                rows.Add(("Invalidation · by rule", Fmt.Price(k.Invalid.Value), k.InvalidLabel ?? "", Theme.Hold));
            if (a.ChannelTarget != null)
                rows.Add(("Channel rail", Fmt.Price(a.ChannelTarget.Value),
                          "where wave 5 meets the 2–4 channel — a target owing nothing to Fibonacci", Theme.Trace));
            if (k.BelowZero)
                rows.Add(("Reward : risk", "—", "no target, so no ratio", Theme.Muted));
            else if (k.Live && k.Rr != null)
                rows.Add(("Reward : risk", Fmt.ToFixed(k.Rr.Value, 2) + " : 1",
                          $"risk {Fmt.ToFixed(k.RiskPct * 100, 1)}% · reward {Fmt.ToFixed(k.RewardPct * 100, 1)}% from {Fmt.Price(a.CurrentPrice)}", Theme.Sub));
            else
                rows.Add(("Reward : risk", "—", "price already sits outside the setup — no live ratio", Theme.Muted));
            AddTable("Level", "Price", "Why there", rows);

            // The projection ran through zero. Say what happened and what the count still
            // gives you, rather than printing a negative dollar figure in a column headed
            // "Price". See Practitioner.Risk for the full story.
            if (k.BelowZero)
                AddText("The projection runs below zero. A fifth wave is projected as a distance beyond " +
                        $"wave 4, and this one is longer than the price itself ({Fmt.Price(k.Projected ?? 0)}), which is " +
                        "arithmetic rather than a forecast — the move being counted has already taken most of " +
                        "the way to nothing. There is no target to quote and no ratio to compute. The stop and " +
                        "the invalidation are real prices and still hold.", Theme.Hold, 8.5f);
        }

        // --- Elliott rule checks ---
        AddSection("Elliott rule checks");
        if (a.Rules.Count == 0)
            AddText("No impulse labeled at this degree, so structural rules don't apply.", Theme.Faint, 8.5f);
        else
            foreach (var rule in a.Rules)
                AddText((rule.Pass ? "✓  " : "✕  ") + rule.Name, rule.Pass ? Theme.Buy : Theme.Sell, 9f);

        // --- guidelines ---
        // Filled and hollow dots, deliberately NOT the ✓/✕ the rules use. A count that
        // misses a guideline is still legal; a count that misses a rule is not one, and
        // the two must never be readable as the same kind of failure.
        if (a.Guidelines.Count > 0)
        {
            AddSection("Guidelines — tendencies, not rules");
            foreach (var gl in a.Guidelines)
                AddText((gl.Pass ? "●  " : "○  ") + gl.Name + (gl.Note.Length > 0 ? $"   ({gl.Note})" : ""),
                        gl.Pass ? Theme.Muted : Theme.Faint, 8.5f);
        }

        // --- RSI, wave 5 against wave 3 (headed "Momentum" until v1.25.0, when the word came to mean the
        // year's rank and nothing else) ---
        if (a.Momentum != null)
        {
            AddSection("RSI, wave 5 against wave 3");
            var m = a.Momentum;
            AddText($"RSI at wave 3 · {Fmt.ToFixed(m.Rsi3, 1)}      RSI at {m.At} · {Fmt.ToFixed(m.Rsi5, 1)}",
                    Theme.Trace, 9f);
            AddText(m.Diverging
                ? "Price made a new extreme on a weaker RSI than wave 3 — the textbook exhaustion " +
                  "signature, and the oldest confirmation in the practice."
                : m.PriceExtends
                    ? "RSI confirms: price extended and RSI went with it. A fifth wave with RSI behind it is not finished."
                    : "Price has not extended beyond wave 3, so there is no divergence to read yet.",
                Theme.Muted, 8.5f);
        }

        // --- the other count ---
        // No Elliott analyst works with one count. What came second, and by how little,
        // is the difference between a read and a conviction.
        if (a.Alt != null)
        {
            AddSection("The other count");
            string span = a.Alt.From != null && a.Alt.To != null ? $"{a.Alt.From} → {a.Alt.To}" : "an earlier window";
            AddText($"{a.Alt.Direction} impulse over {span} · fit {a.Alt.FibScore:0.00}" +
                    (a.Alt.HardValid ? " · passes all three hard rules" : " · breaks at least one hard rule"),
                    Theme.Sub, 8.5f);
            AddText(a.Alt.Gap != null
                ? $"It scored {Fmt.ToFixed(a.Alt.Gap.Value, 2)} behind the preferred count." +
                  (a.Alt.Gap.Value < 0.15 ? "  That is close enough that the preferred reading is a preference, not a conclusion." : "")
                : "No margin recorded.", Theme.Muted, 8.5f);
        }

        // --- Fibonacci relationships ---
        AddSection("Fibonacci relationships");
        var st = a.DisplayStruct;
        if (st == null)
            AddText("Fibonacci ratios are computed from a labeled impulse; none is active.", Theme.Faint, 8.5f);
        else
        {
            var grid = new TableLayoutPanel
            {
                AutoSize = true, ColumnCount = 3, Margin = new Padding(0, 2, 0, 4),
                GrowStyle = TableLayoutPanelGrowStyle.AddRows,
            };
            void Row(string rel, string observed, string typical, bool header = false, Color? obsColor = null)
            {
                var f = header ? Theme.Disp(8.5f, FontStyle.Bold) : Theme.Disp(8.5f);
                grid.Controls.Add(new Label { Text = rel, Font = f, ForeColor = Theme.Txt, AutoSize = true, Margin = new Padding(0, 2, 18, 2) });
                grid.Controls.Add(new Label { Text = observed, Font = header ? f : Theme.Mono(8.5f), ForeColor = obsColor ?? (header ? Theme.Txt : Theme.Trace), AutoSize = true, Margin = new Padding(0, 2, 18, 2) });
                grid.Controls.Add(new Label { Text = typical, Font = f, ForeColor = header ? Theme.Txt : Theme.Muted, AutoSize = true, Margin = new Padding(0, 2, 0, 2) });
            }
            // a degenerate (zero-magnitude) wave would render as NaN/∞ — say "—" instead
            static string Ratio(double num, double den) =>
                den == 0 || !double.IsFinite(num / den) ? "—" : (num / den).ToString("0.000");
            Row("Relationship", "Observed", "Typical", header: true);
            Row("Wave 2 ÷ Wave 1", Ratio(st.W2, st.W1), ".382 / .5 / .618");
            Row("Wave 3 ÷ Wave 1", Ratio(st.W3, st.W1), "1.618 / 2.618");
            Row("Wave 4 ÷ Wave 3", Ratio(st.W4, st.W3), ".236 / .382");
            if (a.Stage != "approaching")
                Row("Wave 5 ÷ Wave 1", Ratio(st.W5, st.W1), ".618 / 1.0 / 1.618");
            if (a.Stage == "approaching" && a.W5TargetOut != null)
                Row("Projected wave-5 target", Fmt.Price(a.W5TargetOut.Value), "wave 1 / .618×wave 3", obsColor: Theme.Sub);
            Add(grid);
        }

        // --- Fibonacci as PRICES ---
        // "Wave 5 = 0.618 × wave 3" is a fact about the past; "$214.80" is something you
        // can put an order at. Non-positive projections are dropped upstream, which can
        // empty the list — say that plainly rather than blaming a missing impulse.
        AddSection("Fibonacci levels");
        if (a.FibLevels.Count > 0)
        {
            AddTable("Level", "Price", "Note", a.FibLevels
                .Select(f => (f.Name, Fmt.Price(f.Price), f.Note, Theme.Hold))
                .ToList());
        }
        else if (a.Risk?.BelowZero == true)
            AddText("Every projection for this count lands at or below zero, so there is no price to quote. " +
                    "The stop and the invalidation above are real traded levels and still hold.", Theme.Faint, 8.5f);
        else
            AddText("Price projections are read off an actionable setup; none is active here.", Theme.Faint, 8.5f);

        AddText(
            $"Sub-wave count: {a.Subwaves.Count} group(s) found at finer degree. Recursion depth controls how many " +
            "times each leg is re-scanned for its own internal 5-wave structure — the fractal premise of Elliott Wave Theory.",
            Theme.Faint, 8f);
    }

    /// <summary>Momentum first, because "which stocks" comes before "where in the wave" (since v1.25.0):
    /// the HTML drawer's section, in its words, then one line that sets the two readings side by side.</summary>
    void BuildMomentum(ScanResult r, Analysis a)
    {
        var v = r.View;
        AddHalf("Momentum", "which stocks are leading");
        if (v.Rank != null) Add(new MomentumHead(v) { Margin = new Padding(0, 0, 0, 4) });
        AddText(Momentum.Sentence(v), Theme.Txt, 9.5f);
        if (r.Mom!.Bars is { Count: Momentum.Need } bars)
        {
            _year = new YearChart(r.Sym, bars) { Margin = new Padding(0, 6, 0, 4) };
            Add(_year);
        }
        if (v.Ret != null)
        {
            AddText($"Latest month, left out  {Momentum.Pct(v.Last ?? 0, 1)}", Theme.Muted, 9f);
            AddText($"Ranked against  {Momentum.Against(v)}", Theme.Muted, 9f);
            if (r.Mom.Listed) AddText("Prices from  the market list", Theme.Muted, 9f);
            AddText("This says how the stock has done next to others. It doesn\u2019t say where the price goes next.", Theme.Faint, 8.5f);
        }
        AddText(Momentum.Side(v, a.Signal), Theme.Txt, 10f, bold: true);
        AddHalf("Wave count", "where this one stands");
    }

    void AddHalf(string title, string what)
    {
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = new Padding(0, 10, 0, 4) };
        row.Controls.Add(new Label { Text = title, Font = Theme.Disp(13f, FontStyle.Bold), ForeColor = Theme.Txt, AutoSize = true, Margin = new Padding(0, 0, 8, 0) });
        row.Controls.Add(new Label { Text = what, Font = Theme.Disp(9f), ForeColor = Theme.Muted, AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
        Add(row);
    }

    static readonly Dictionary<string, string> SetupNames = new()
    {
        ["approaching long"] = "approaching-wave-5 longs", ["approaching short"] = "approaching-wave-5 shorts",
        ["complete long"] = "longs after a completed five-wave decline", ["complete short"] = "shorts after a completed five-wave advance",
        ["impulse long"] = "unconfirmed end-of-impulse longs", ["impulse short"] = "unconfirmed end-of-impulse shorts",
        ["wave2 long"] = "wave-2-into-3 longs", ["wave2 short"] = "wave-2-into-3 shorts",
        ["abc long"] = "A-B-C pullback longs", ["abc short"] = "A-B-C bounce shorts",
    };

    void AddSection(string title)
    {
        Add(new Label
        {
            Text = title.ToUpperInvariant(), Font = Theme.Disp(8f, FontStyle.Bold),
            ForeColor = Theme.Faint, AutoSize = true, Margin = new Padding(0, 14, 0, 2),
        });
    }

    /// <summary>A three-column reference table: name, value, and the reason it is there.
    /// The "why" column is the point — a level with no reason attached is a number someone
    /// has to take on trust, which is the opposite of what this layer is for.</summary>
    void AddTable(string h1, string h2, string h3, List<(string A, string B, string C, Color Col)> rows)
    {
        var grid = new TableLayoutPanel
        {
            AutoSize = true, ColumnCount = 3, Margin = new Padding(0, 2, 0, 4),
            GrowStyle = TableLayoutPanelGrowStyle.AddRows,
        };
        void Row(string a, string b, string c, Color col, bool header)
        {
            var f = header ? Theme.Disp(8.5f, FontStyle.Bold) : Theme.Disp(8.5f);
            grid.Controls.Add(new Label { Text = a, Font = f, ForeColor = Theme.Txt, AutoSize = true, Margin = new Padding(0, 2, 18, 2) });
            grid.Controls.Add(new Label { Text = b, Font = header ? f : Theme.Mono(8.5f), ForeColor = header ? Theme.Txt : col, AutoSize = true, Margin = new Padding(0, 2, 18, 2) });
            var why = new Label { Text = c, Font = f, ForeColor = header ? Theme.Txt : Theme.Muted, AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            // the reason column is prose and must wrap with the window like the rest,
            // but inside the room the first two columns leave it — see _tableWhyLabels
            if (!header) _tableWhyLabels.Add(why);
            grid.Controls.Add(why);
        }
        Row(h1, h2, h3, Theme.Txt, true);
        foreach (var r in rows) Row(r.A, r.B, r.C, r.Col, false);
        Add(grid);
    }

    /// <summary>Small outlined labels for facts ABOUT the count, kept visually distinct
    /// from findings the count is judged on.</summary>
    void AddChips(List<string> chips)
    {
        var flow = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = new Padding(0, 4, 0, 2) };
        foreach (var c in chips)
            flow.Controls.Add(new Label
            {
                Text = "  " + c + "  ", Font = Theme.Mono(8f), ForeColor = Theme.Muted,
                AutoSize = true, Margin = new Padding(0, 0, 8, 0),
                BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(2),
            });
        Add(flow);
    }

    void AddText(string text, Color color, float size, bool bold = false)
    {
        var l = new Label
        {
            Text = text, Font = Theme.Disp(size, bold ? FontStyle.Bold : FontStyle.Regular),
            ForeColor = color, AutoSize = true, Margin = new Padding(0, 2, 0, 2),
        };
        _wrapLabels.Add(l);
        Add(l);
    }
}
