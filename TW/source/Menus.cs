using System.ComponentModel;

namespace Tidewatch;

// The menu bar, and the one table every keyboard shortcut is read out of.
//
// Tidewatch had no menu at all. Six shortcuts existed and were reachable only by knowing them:
// they were typed into `ProcessCmdKey` and nowhere else, so the app taught nobody anything and a
// key that stopped working would have gone unnoticed until someone pressed it. A sibling app solved
// the same problem in v1.49.0 the same way, and the lesson it wrote down is the one applied here:
// a shortcut listed in one place and handled in another is two places that will disagree.
//
// So `Keys` below is the single table. The menu items take their labels and their
// ShortcutKeys from it, `ProcessCmdKey` dispatches through it, and the Keyboard-shortcuts window
// prints it. Adding a shortcut is one row; there is no second place to forget.
public partial class MainForm
{
    /// <summary>One row of the shortcut table.</summary>
    /// <param name="Menu">Where it appears, as "Top/Item"; null for a key with no menu home.</param>
    /// <param name="Key">The accelerator, or <c>Keys.None</c> for a menu entry with no key.</param>
    /// <param name="Alias">A second accelerator that does the same thing (F5 and Ctrl+R both run).</param>
    /// <param name="Live">Whether the entry is available right now; null means always.</param>
    sealed record Hotkey(string Menu, Keys Key, Action Go, Keys Alias = Keys.None,
                         Func<bool>? Live = null, string? Note = null);

    Hotkey[]? _keys;
    ToolStripMenuItem? _railItem;

    Hotkey[] Keys_ => _keys ??= new[]
    {
        new Hotkey("File/&Export matches as CSV…", System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.E,
            ExportCsv, Live: () => _export.Enabled,
            Note: "Save the matches on screen. A scan is otherwise lost when the next one runs."),
        new Hotkey("File/E&xit", System.Windows.Forms.Keys.None, Close),

        new Hotkey("Scan/&Run the scan", System.Windows.Forms.Keys.F5, () => _run.PerformClick(),
            Alias: System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.R,
            Live: () => !_busy, Note: "Runs whatever the current tab is set up to run."),
        new Hotkey("Scan/&Stop", System.Windows.Forms.Keys.Escape, () => { try { _cts?.Cancel(); } catch { } },
            Live: () => _busy, Note: "A universe scan can run for minutes; this ends it where it stands."),
        new Hotkey("Scan/&Data sources and API keys…", System.Windows.Forms.Keys.None, ShowSources,
            Note: "What each provider gives away free, and whether your key works."),

        new Hotkey("View/&Watchlist", System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.D1,
            () => SetMode("watchlist")),
        new Hotkey("View/Scan a &Universe", System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.D2,
            () => SetMode("discover")),
        new Hotkey("View/&Explore a Stock", System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.D3,
            () => SetMode("explore")),
        new Hotkey("View/&Settings rail", System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.B,
            ToggleRail, Note: "Fold the left column away when the chart or the matches want the room."),
        new Hotkey("View/Reset the &layout", System.Windows.Forms.Keys.None, ResetLayout,
            Note: "Puts the settings rail back to its opening width and unfolds it."),

        new Hotkey("Help/&Investing 101 guide…", System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F1,
            () => ShowGuide(), Note: "Elliott Wave from the ground up, and every feature of Tidewatch. Searchable."),
        new Hotkey("Help/&Keyboard shortcuts", System.Windows.Forms.Keys.F1, ShowShortcuts),
        new Hotkey("Help/&What's new…", System.Windows.Forms.Keys.None,
            () => { using var f = new ChangelogForm(); f.ShowDialog(this); }),
        new Hotkey("Help/What this tool does &not claim…", System.Windows.Forms.Keys.None,
            () => MessageBox.Show(this, AppInfo.Disclaimer,
                "Tidewatch — what this tool does and does not claim",
                MessageBoxButtons.OK, MessageBoxIcon.Information)),
        new Hotkey("Help/&About Tidewatch", System.Windows.Forms.Keys.None, ShowAbout),
    };

    // ============================================================ the bar

    MenuStrip BuildMenu()
    {
        var menu = new MenuStrip
        {
            BackColor = Theme.Panel,
            ForeColor = Theme.Txt,
            Font = Theme.Disp(9f),
            Padding = new Padding(8, 3, 0, 3),
            Renderer = new ToolStripProfessionalRenderer(new MenuColors()),
        };

        foreach (var top in new[] { "File", "Scan", "View", "Help" })
        {
            var head = new ToolStripMenuItem("&" + top) { ForeColor = Theme.Txt };
            foreach (var h in Keys_)
            {
                if (!h.Menu.StartsWith(top + "/", StringComparison.Ordinal)) continue;
                // A separator before Exit, before the mode list, before About, and between the
                // guide and the reference windows: the places the group changes subject.
                string label = h.Menu[(top.Length + 1)..];
                if (label is "E&xit" or "&Settings rail" or "&About Tidewatch" or "&Data sources and API keys…"
                    or "&Keyboard shortcuts")
                    head.DropDownItems.Add(new ToolStripSeparator());

                var it = new ToolStripMenuItem(label) { ForeColor = Theme.Txt };
                // ShortcutKeys will not take every key a form can handle. A ToolStripMenuItem
                // demands a modifier or a function key and THROWS InvalidEnumArgumentException on
                // anything else — bare Esc (27) among them, which is Stop, which is the single most
                // important key in a scanner that runs for minutes. It threw on the first real
                // launch of this menu and was caught only because the app is launch-tested; the
                // build was clean and the engine suite was green.
                //
                // So the key is offered, and if WinForms declines it we print it instead. Either
                // way ProcessCmdKey still dispatches it, because that reads the same table and does
                // not care what a menu is willing to display.
                if (h.Key != System.Windows.Forms.Keys.None)
                {
                    try { it.ShortcutKeys = h.Key; }
                    catch (InvalidEnumArgumentException) { it.ShortcutKeyDisplayString = Pretty(h.Key); }
                }
                // Exit has no accelerator of its own; Alt+F4 is the window manager's and printing
                // it is the honest thing, because that is the key a person will actually use.
                if (label == "E&xit") it.ShortcutKeyDisplayString = "Alt+F4";
                if (h.Note != null) it.ToolTipText = h.Note;
                var go = h.Go;
                it.Click += (_, _) => go();
                if (label == "&Settings rail") { it.CheckOnClick = false; _railItem = it; }
                head.DropDownItems.Add(it);
            }
            // Enabled state is decided when the menu opens rather than tracked: a Stop that greys
            // itself out has to be told every time _busy moves, and every one of those tellings is
            // a place to forget. Asking at open time cannot go stale.
            head.DropDownOpening += (_, _) =>
            {
                foreach (var h in Keys_)
                {
                    if (!h.Menu.StartsWith(top + "/", StringComparison.Ordinal) || h.Live == null) continue;
                    string want = h.Menu[(top.Length + 1)..];
                    foreach (ToolStripItem it in head.DropDownItems)
                        if (it.Text == want) it.Enabled = h.Live();
                }
                if (_railItem != null) _railItem.Checked = !RailHidden;
            };
            menu.Items.Add(head);
        }
        return menu;
    }

    /// <summary>Menu colours, because the default professional renderer paints a light-grey
    /// Office bar that would be the only pale thing on a very dark app.</summary>
    sealed class MenuColors : ProfessionalColorTable
    {
        public override Color MenuStripGradientBegin => Theme.Panel;
        public override Color MenuStripGradientEnd => Theme.Panel;
        public override Color MenuItemSelected => Theme.PanelLit;
        public override Color MenuItemSelectedGradientBegin => Theme.PanelLit;
        public override Color MenuItemSelectedGradientEnd => Theme.PanelLit;
        public override Color MenuItemPressedGradientBegin => Theme.Panel2;
        public override Color MenuItemPressedGradientEnd => Theme.Panel2;
        public override Color MenuItemBorder => Theme.Hair2;
        public override Color MenuBorder => Theme.Hair2;
        public override Color ToolStripDropDownBackground => Theme.Panel;
        public override Color ImageMarginGradientBegin => Theme.Panel;
        public override Color ImageMarginGradientMiddle => Theme.Panel;
        public override Color ImageMarginGradientEnd => Theme.Panel;
        public override Color SeparatorDark => Theme.Hair;
        public override Color SeparatorLight => Theme.Hair;
        public override Color CheckBackground => Theme.TraceDim;
        public override Color CheckSelectedBackground => Theme.TraceDim;
    }

    // ============================================================ what the entries do

    void ShowSources()
    {
        using var f = new SourcesForm(src => src == CurrentSrc() ? _apiKey.Text.Trim() : "");
        f.ShowDialog(this);
    }

    GuideForm? _guide;

    /// <summary>Opens the guide, or brings the open one forward, at a chapter if one is named.</summary>
    void ShowGuide(string? chapter = null)
    {
        if (_guide == null || _guide.IsDisposed)
        {
            _guide = new GuideForm(ShortcutLines) { Owner = this };
            _guide.FormClosed += (_, _) => _guide = null;
            _guide.Show();
        }
        else
        {
            if (_guide.WindowState == FormWindowState.Minimized) _guide.WindowState = FormWindowState.Normal;
            _guide.Activate();
        }
        if (chapter != null) _guide.ShowChapter(chapter);
    }

    void ShowShortcuts() =>
        ShowText("Keyboard shortcuts — Tidewatch", string.Join(Environment.NewLine, ShortcutLines()), 640, 620);

    /// <summary>The shortcut table as printed lines: a capitalised heading per menu, then one
    /// indented line per entry. Read by the Keyboard-shortcuts window and by the guide.</summary>
    IReadOnlyList<string> ShortcutLines()
    {
        var lines = new List<string>();
        string? group = null;
        foreach (var h in Keys_)
        {
            string top = h.Menu[..h.Menu.IndexOf('/')];
            if (top != group) { if (group != null) lines.Add(""); lines.Add(top.ToUpperInvariant()); group = top; }
            string label = h.Menu[(top.Length + 1)..].Replace("&", "").TrimEnd('…');
            string key = h.Key == System.Windows.Forms.Keys.None
                ? (h.Menu.EndsWith("E&xit", StringComparison.Ordinal) ? "Alt+F4" : "—")
                : Pretty(h.Key);
            if (h.Alias != System.Windows.Forms.Keys.None) key += " or " + Pretty(h.Alias);
            lines.Add($"   {key,-18} {label}");
            if (h.Note != null) lines.Add($"   {"",-18} {h.Note}");
        }
        return lines;
    }

    static string Pretty(Keys k)
    {
        var s = k.ToString().Replace("Control", "Ctrl").Replace(", ", "+");
        // Keys.D1 is the "1" along the top of the keyboard; nobody calls it D1.
        return System.Text.RegularExpressions.Regex.Replace(s, @"\bD(\d)\b", "$1");
    }

    void ShowAbout() => ShowText("About Tidewatch",
        $"Tidewatch v{AppInfo.AppVersion}{Environment.NewLine}"
        + $"Momentum and Elliott-wave scanner{Environment.NewLine}"
        + $"By {AppInfo.Author}. MIT License.{Environment.NewLine}{Environment.NewLine}"
        + $"The desktop half of a pair. The browser app and this one run the same engine, and a "
        + $"fixture suite of some 29,000 checks is what keeps that a fact rather than an "
        + $"intention: the C# engine is replayed against ground truth captured from the "
        + $"JavaScript one on every build.{Environment.NewLine}{Environment.NewLine}"
        + $"Built on .NET 10, self-contained: no runtime to install.{Environment.NewLine}{Environment.NewLine}"
        + AppInfo.Disclaimer, 620, 460);

    void ShowText(string title, string body, int w, int h)
    {
        using var f = new Form
        {
            Text = title, Icon = Theme.AppIcon, BackColor = Theme.Panel, ForeColor = Theme.Txt,
            StartPosition = FormStartPosition.CenterParent, Size = new Size(w, h),
            MinimumSize = new Size(420, 320), KeyPreview = true,
            MinimizeBox = false, MaximizeBox = false,
        };
        var box = new TextBox
        {
            Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, WordWrap = true,
            ScrollBars = ScrollBars.Vertical, Text = body, Font = Theme.Mono(9f),
            BackColor = Theme.Panel2, ForeColor = Theme.Txt, BorderStyle = BorderStyle.None,
        };
        // A read-only TextBox keeps the native Cut/Copy/Paste menu, so a reader can lift a line
        // out of this without a line of code. A RichTextBox would inherit nothing, which is the
        // trap a sibling app walked into with eight of them.
        box.Select(0, 0);
        f.Controls.Add(box);
        f.KeyDown += (_, e) => { if (e.KeyCode == System.Windows.Forms.Keys.Escape) f.Close(); };
        f.ShowDialog(this);
    }
}
