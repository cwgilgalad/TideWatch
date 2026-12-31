using System.Drawing.Imaging;

namespace Tidewatch;

// The Windows app, launched and used in CI (since v1.25.0).
//
// Until now CI built the Windows app and nothing ran it, so a fault that throws only on a real render (a
// SplitContainer's geometry, a font, a control's paint) reached the laptop. This runs the app's own
// windows on the runner: opens the main one, scans the Demo watchlist, changes what momentum is ranked
// against, opens every card's detail at two widths, and loads Explore. Any exception fails it.
//
//   dotnet run --project TW/ui/launch -c Release -- <out dir>
//
// It is not ui_checks.cs, which drives the published exe through UI Automation on the laptop and checks
// far more. A person still has to look: the pictures it saves are for that.
static class LaunchCheck
{
    static int _fails;
    static string _out = "";

    static void Check(string name, bool ok, string detail = "")
    {
        if (!ok) _fails++;
        Console.WriteLine($"  {(ok ? "PASS" : "FAIL")}  {name}{(detail.Length > 0 ? $"  [{detail}]" : "")}");
        if (!ok && Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true")
            Console.WriteLine($"::error title=Windows launch check::{name} [{detail}]");
    }

    static IEnumerable<Control> All(Control root) => root.Controls.Cast<Control>().SelectMany(c => All(c).Prepend(c));

    static async Task<bool> Until(Func<bool> until, int seconds)
    {
        var end = DateTime.UtcNow.AddSeconds(seconds);
        while (DateTime.UtcNow < end)
        {
            if (until()) return true;
            await Task.Delay(15);
        }
        return until();
    }

    static void Shoot(Form f, string name)
    {
        Application.DoEvents();
        using var bmp = new Bitmap(f.Width, f.Height);
        f.DrawToBitmap(bmp, new Rectangle(Point.Empty, f.Size));
        bmp.Save(Path.Combine(_out, name + ".png"), ImageFormat.Png);
    }

    [STAThread]
    static int Main(string[] args)
    {
        _out = Path.GetFullPath(args.Length > 0 ? args[0] : "windows-screens");
        Directory.CreateDirectory(_out);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        ApplicationConfiguration.Initialize();
        try
        {
            Strips();
            // Under the app's own message loop, as Program.cs runs it. Without one, an awaited scan resumes on
            // a pool thread and fails in a way the app never can.
            using var main = new MainForm();
            main.Shown += async (_, _) =>
            {
                try { await Use(main); }
                catch (Exception ex) { Failed(ex); }
                main.Close();
            };
            Application.Run(main);
        }
        catch (Exception ex) { Failed(ex); }
        Console.WriteLine(_fails == 0 ? "PASS — the Windows app opens, scans and draws." : $"{_fails} failed");
        return _fails == 0 ? 0 : 1;
    }

    static void Failed(Exception ex) => Check("no exception", false, ex.ToString().ReplaceLineEndings(" | "));

    static void Strips()
    {
        // the strip's words fit the card at 100%, 125% and 150% scaling, where fonts grow and the card does not
        foreach (int dpi in new[] { 96, 120, 144 })
        {
            using var bmp = new Bitmap(330, 40);
            bmp.SetResolution(dpi, dpi);
            using var g = Graphics.FromImage(bmp);
            var ret = new MomentumFacts { Have = 300, Ret = 11.95, Last = 0.1 };
            var views = new List<MomentumView>
            {
                Momentum.View(ret, true, new MarketRef(new double[1000], null, false), null, false),
                Momentum.View(ret, true, null, null, false), Momentum.View(ret, false, null, new double[3], false),
                Momentum.View(ret, false, null, new double[3], true), Momentum.View(new MomentumFacts { Have = 252 }, true, null, null, false),
                Momentum.View(new MomentumFacts { Have = 100, Unadjusted = true }, true, null, null, false),
            };
            foreach (string k in Engine.Calibration.Setups.Keys)
                Check($"the record fits a card at {dpi} dpi: {k}", CardControl.DrawRecord(g, new Analysis { Evidence = Engine.EvidenceFor(k) }, 16, 1, 318));
            foreach (var v in views)
                Check($"the momentum strip fits a card at {dpi} dpi: {(v.Rank != null ? "rank " + v.Rank : Momentum.Note(v))}", MomentumArt.Strip(g, v, 16, 10, 302));
        }
    }

    static async Task Use(MainForm main)
    {
        Check("the main window opens", await Until(() => main.Visible && All(main).OfType<SplitContainer>().Any(s => s.Panel1.Width > 200), 10), $"{main.Width}x{main.Height}");
        var run = (Button)main.AcceptButton!;
        List<CardControl> Cards() => All(main).OfType<CardControl>().ToList();
        bool Idle() => run.Text != "Stop";

        run.PerformClick();
        Check("a Demo watchlist scan finishes", await Until(() => Idle() && Cards().Count > 0, 60));
        var cards = Cards();
        Check("every card is 330x262 and has a momentum rank", cards.Count > 0 && cards.All(c => c.Size == new Size(330, 262) && c.Result.View.Rank != null),
              string.Join(" ", cards.Select(c => $"{c.Result.Sym}:{c.Result.View.Rank}")));
        Check("every card reads as a pattern, with the longer test beside it", cards.All(c => c.AccessibleName!.Contains(PatternRecord.Word(c.Result.A!.Signal).ToLowerInvariant())
              && c.AccessibleName.Contains("1990 to 2015") == (c.Result.A.Evidence != null)), cards[0].AccessibleName ?? "");
        Shoot(main, "scan");

        var against = All(main).OfType<ComboBox>().Single(c => c.Items.Contains("This scan only"));
        against.SelectedItem = "This scan only";
        Application.DoEvents();
        Check("ranked within ten stocks, no card has a rank", Cards().Count == cards.Count && Cards().All(c => c.Result.View.Why == "few"));
        against.SelectedItem = "The US market";
        var mid = All(main).OfType<CheckBox>().Single(c => c.Text == "Middle");
        mid.Checked = false;
        Application.DoEvents();
        Check("the Middle chip hides the middle three fifths at once", Cards().Count < cards.Count && Cards().All(c => c.Result.View.Fifth is 0 or 4), $"{Cards().Count} of {cards.Count} cards");
        mid.Checked = true;
        var sort = All(main).OfType<ComboBox>().Single(c => c.Items.Contains("Momentum rank (high → low)"));
        sort.SelectedItem = "Momentum rank (high → low)";
        Application.DoEvents();
        var ranks = Cards().Select(c => c.Result.View.Rank ?? -1).ToList();
        Check("sorting by momentum rank orders the cards", ranks.SequenceEqual(ranks.OrderByDescending(r => r)), string.Join(" ", ranks));

        int shot = 0;
        foreach (var r in Cards().Select(c => c.Result).ToList())
            foreach (int width in new[] { 780, 520 })
            {
                using var d = new DetailForm(r) { StartPosition = FormStartPosition.Manual, Location = Point.Empty };
                d.Show();
                d.Width = width;
                Application.DoEvents();
                var pane = All(d).OfType<Panel>().First(p => p.AutoScroll);
                var wide = All(d).Where(c => c.Visible && c is Label or YearChart or MomentumHead)
                    .Where(c => pane.RectangleToClient(c.RectangleToScreen(c.ClientRectangle)).Right > pane.ClientSize.Width + 1).ToList();
                // MomentumHead is as wide as its longest name; what matters is that it starts inside the pane
                wide.RemoveAll(c => c is MomentumHead);
                Check($"{r.Sym}'s detail fits {width} px", wide.Count == 0 && All(d).OfType<YearChart>().Any(), string.Join("; ", wide.Take(3).Select(c => $"{c.GetType().Name} “{c.Text}”")));
                var said = All(d).OfType<Label>().Select(l => l.Text).ToList();
                Check($"{r.Sym}'s detail gives the record and the 200-day trend", said.Any(t => t.StartsWith("1990 to 2015: ")) == (r.A!.Evidence != null)
                      && said.Any(t => t.Contains("200-day") || t.Contains("last 200 closes")));
                if (shot++ < 4) Shoot(d, $"detail-{r.Sym}-{width}");
                d.Close();
            }

        All(main).OfType<Button>().Single(b => b.Text == "Explore a Stock").PerformClick();
        run.PerformClick();
        Check("Explore loads with its momentum line", await Until(() => Idle() && All(main).OfType<MomentumStrip>().Any(s => s.Visible), 30));
        Shoot(main, "explore");
    }
}
