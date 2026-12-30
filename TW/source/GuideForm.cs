namespace Tidewatch;

// Help ▸ Investing 101 guide (since v1.23.0): Elliott Wave from the ground up and every feature of
// the app, in the same words as the HTML app's guide. The text is GuideContent.cs, generated from
// docs/guide/guide.md; this window only lays it out.
//
// Modeless, unlike the app's other windows, on purpose: a guide is read beside the thing it
// explains, and a modal one would make you close it to try what it just said. MainForm keeps one
// instance and brings it forward rather than stacking copies.
public sealed class GuideForm : Form
{
    readonly GuideChapter[] _chapters = GuideContent.Chapters;
    readonly Func<IReadOnlyList<string>> _shortcutLines;
    readonly TextBox _search = new();
    readonly Label _found = new();
    readonly TreeView _toc = new();
    readonly RichTextBox _page = new();
    readonly Button _prev = new(), _next = new();
    readonly Label _pos = new();
    int _at;
    bool _filling;

    /// <param name="shortcutLines">The Keyboard-shortcuts table as printed lines, read from
    /// MainForm's one shortcut table so this window can never list a key the app does not have.</param>
    public GuideForm(Func<IReadOnlyList<string>> shortcutLines)
    {
        _shortcutLines = shortcutLines;
        Text = "Investing 101 guide — Tidewatch";
        Icon = Theme.AppIcon;
        BackColor = Theme.Panel;
        ForeColor = Theme.Txt;
        Font = Theme.Disp(9f);
        StartPosition = FormStartPosition.Manual;
        Size = new Size(980, 720);
        MinimumSize = new Size(640, 440);
        KeyPreview = true;
        ShowInTaskbar = false;

        // ---- left: search and contents
        Theme.StyleInput(_search);
        _search.Dock = DockStyle.Top;
        _search.Font = Theme.Disp(9.5f);
        _search.PlaceholderText = "Search the guide  (Ctrl+F)";
        _search.AccessibleName = "Search the guide";
        _search.TextChanged += (_, _) => OnSearch();

        _found.Dock = DockStyle.Top;
        _found.Height = 22;
        _found.ForeColor = Theme.Muted;
        _found.Font = Theme.Disp(8.5f);
        _found.Padding = new Padding(2, 4, 0, 0);

        _toc.Dock = DockStyle.Fill;
        _toc.BackColor = Theme.Panel2;
        _toc.ForeColor = Theme.Txt;
        _toc.BorderStyle = BorderStyle.None;
        _toc.Font = Theme.Disp(9.5f);
        _toc.FullRowSelect = true;
        _toc.HideSelection = false;
        _toc.ShowLines = false;
        _toc.ShowPlusMinus = false;
        _toc.ShowRootLines = false;
        _toc.ItemHeight = 24;
        _toc.Indent = 12;
        _toc.AccessibleName = "Chapters";
        // The default selection is the system's bright blue, the one pale thing in a dark window.
        _toc.DrawMode = TreeViewDrawMode.OwnerDrawText;
        _toc.DrawNode += DrawTocNode;
        _toc.AfterSelect += (_, e) => { if (!_filling && e.Node?.Tag is int i) GoTo(i, fromToc: true); };
        // Parts are headings, not destinations: clicking one opens its first chapter.
        _toc.BeforeSelect += (_, e) =>
        {
            if (e.Node?.Tag is not int && e.Node?.Nodes.Count > 0) { e.Cancel = true; _toc.SelectedNode = e.Node.Nodes[0]; }
        };
        _toc.BeforeCollapse += (_, e) => e.Cancel = true;

        var left = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 10, 6, 10), BackColor = Theme.Panel2 };
        left.Controls.Add(_toc);
        left.Controls.Add(_found);
        left.Controls.Add(_search);

        // ---- right: the page
        _page.Dock = DockStyle.Fill;
        _page.ReadOnly = true;
        _page.BorderStyle = BorderStyle.None;
        _page.BackColor = Theme.Panel;
        _page.ForeColor = Theme.Txt;
        _page.Font = Theme.Disp(10f);
        _page.DetectUrls = false;
        _page.ShortcutsEnabled = true;   // Ctrl+C on a selection still works
        _page.AccessibleName = "Chapter text";
        var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(22, 14, 14, 6), BackColor = Theme.Panel };
        right.Controls.Add(_page);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill, BackColor = Theme.Hair, SplitterWidth = 1,
            FixedPanel = FixedPanel.Panel1, Panel1MinSize = 180,
        };
        split.Panel1.Controls.Add(left);
        split.Panel2.Controls.Add(right);

        // ---- bottom: previous / where you are / next
        _prev.Text = "← Previous";
        _next.Text = "Next →";
        foreach (var b in new[] { _prev, _next })
        {
            Theme.StyleButton(b);
            b.AutoSize = true;
            b.MinimumSize = new Size(110, 32);
            b.Font = Theme.Disp(9f);
        }
        _prev.Click += (_, _) => GoTo(_at - 1);
        _next.Click += (_, _) => GoTo(_at + 1);
        _pos.AutoSize = true;
        _pos.ForeColor = Theme.Muted;
        _pos.Font = Theme.Mono(8.5f);
        _pos.Anchor = AnchorStyles.None;

        var foot = new TableLayoutPanel
        {
            Dock = DockStyle.Bottom, Height = 48, ColumnCount = 3, RowCount = 1,
            BackColor = Theme.Panel, Padding = new Padding(10, 7, 10, 7),
        };
        foot.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        foot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foot.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        foot.Controls.Add(_prev, 0, 0);
        foot.Controls.Add(_pos, 1, 0);
        foot.Controls.Add(_next, 2, 0);
        var rule = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Theme.Hair };

        Controls.Add(split);
        Controls.Add(rule);
        Controls.Add(foot);

        KeyDown += OnKey;
        Load += (_, _) =>
        {
            split.SplitterDistance = 270;
            if (Owner != null)
                Location = new Point(Owner.Left + Math.Max(0, (Owner.Width - Width) / 2),
                                     Owner.Top + Math.Max(0, (Owner.Height - Height) / 2));
        };

        FillToc(null);
        GoTo(0);
    }

    // A literal "&" in a chapter title ("Self-check, privacy & your data") must not turn into an
    // underline. See Theme.NoMnemonics.
    protected override void OnLoad(EventArgs e) { base.OnLoad(e); Theme.NoMnemonics(this); }

    /// <summary>Opens the chapter with this id, if there is one.</summary>
    public void ShowChapter(string id)
    {
        int i = Array.FindIndex(_chapters, c => c.Id == id);
        if (i >= 0) GoTo(i);
    }

    void OnKey(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            // First Esc clears a search you are in; the next one closes the window.
            if (_search.Focused && _search.TextLength > 0) _search.Clear();
            else Close();
            e.Handled = e.SuppressKeyPress = true;
        }
        else if (e.KeyData == (Keys.Control | Keys.F))
        {
            _search.Focus(); _search.SelectAll();
            e.Handled = e.SuppressKeyPress = true;
        }
        else if (e.KeyData == (Keys.Alt | Keys.Right) || (e.KeyCode == Keys.PageDown && e.Control))
        {
            GoTo(_at + 1); e.Handled = e.SuppressKeyPress = true;
        }
        else if (e.KeyData == (Keys.Alt | Keys.Left) || (e.KeyCode == Keys.PageUp && e.Control))
        {
            GoTo(_at - 1); e.Handled = e.SuppressKeyPress = true;
        }
    }

    // ============================================================ contents and search

    string[] Words => _search.Text.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);

    void FillToc(HashSet<int>? only)
    {
        _filling = true;
        _toc.BeginUpdate();
        _toc.Nodes.Clear();
        TreeNode? part = null;
        for (int i = 0; i < _chapters.Length; i++)
        {
            var c = _chapters[i];
            if (only != null && !only.Contains(i)) continue;
            if (part == null || (string)part.Text != c.Part)
            {
                part = new TreeNode(c.Part) { ForeColor = Theme.Muted, NodeFont = Theme.Disp(8.5f, FontStyle.Bold) };
                _toc.Nodes.Add(part);
            }
            var n = new TreeNode(c.Title) { Tag = i };
            part.Nodes.Add(n);
            if (i == _at) _toc.SelectedNode = n;
        }
        _toc.ExpandAll();
        _toc.EndUpdate();
        _filling = false;
    }

    void OnSearch()
    {
        var words = Words;
        if (words.Length == 0)
        {
            _found.Text = "";
            FillToc(null);
            GoTo(_at, fromToc: true);
            return;
        }
        var hits = new HashSet<int>();
        for (int i = 0; i < _chapters.Length; i++)
            if (words.All(w => _chapters[i].Plain.Contains(w))) hits.Add(i);
        string q = _search.Text.Trim();
        _found.Text = hits.Count == 0 ? $"Nothing mentions “{q}”"
            : $"{hits.Count} chapter{(hits.Count == 1 ? "" : "s")} mention “{q}”";
        if (hits.Count > 0 && !hits.Contains(_at)) _at = hits.Min();
        FillToc(hits);
        if (hits.Count > 0) GoTo(_at, fromToc: true);
    }

    void DrawTocNode(object? sender, DrawTreeNodeEventArgs e)
    {
        if (e.Node == null || e.Bounds.IsEmpty) return;
        bool sel = (e.State & TreeNodeStates.Selected) != 0 && e.Node.Tag is int;
        var row = new Rectangle(0, e.Bounds.Top, _toc.ClientSize.Width, e.Bounds.Height);
        using (var bg = new SolidBrush(sel ? Theme.TraceDim : Theme.Panel2)) e.Graphics.FillRectangle(bg, row);
        if (sel) using (var bar = new SolidBrush(Theme.Trace)) e.Graphics.FillRectangle(bar, 0, row.Top, 2, row.Height);
        var font = e.Node.NodeFont ?? _toc.Font;
        var color = e.Node.Tag is int ? Theme.Txt : Theme.Muted;
        string text = e.Node.Tag is int ? e.Node.Text : e.Node.Text.ToUpperInvariant();
        TextRenderer.DrawText(e.Graphics, text, font, new Rectangle(e.Bounds.Left, row.Top, row.Width - e.Bounds.Left, row.Height),
            color, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    // ============================================================ the page

    void GoTo(int i, bool fromToc = false)
    {
        if (i < 0 || i >= _chapters.Length) return;
        _at = i;
        Render(_chapters[i]);
        _prev.Enabled = i > 0;
        _next.Enabled = i < _chapters.Length - 1;
        _pos.Text = $"{i + 1} of {_chapters.Length}";
        if (!fromToc)
        {
            // Moving with Previous / Next walks the whole guide, so a search filter would hide where you are.
            if (_search.TextLength > 0 && !Words.All(w => _chapters[i].Plain.Contains(w))) { _search.Clear(); return; }
            _filling = true;
            foreach (TreeNode p in _toc.Nodes)
                foreach (TreeNode n in p.Nodes)
                    if (n.Tag is int k && k == i) _toc.SelectedNode = n;
            _filling = false;
        }
    }

    void Render(GuideChapter c)
    {
        var box = _page;
        box.SuspendLayout();
        box.Clear();
        box.SelectionIndent = 0; box.SelectionHangingIndent = 0; box.SelectionRightIndent = 8;

        void Runs(string text, float size, Color color, bool bold = false)
        {
            foreach (var r in GuideText.Runs(text))
            {
                box.SelectionColor = color;
                box.SelectionFont = r.Mono ? Theme.Mono(size - 0.5f)
                    : Theme.Disp(size, (bold || r.Bold ? FontStyle.Bold : FontStyle.Regular) | (r.Italic ? FontStyle.Italic : FontStyle.Regular));
                box.AppendText(r.Text);
            }
        }
        void Line(string text, float size, Color color, bool bold = false) { Runs(text, size, color, bold); box.AppendText("\n"); }
        void Indent(int left, int hang) { box.SelectionIndent = left; box.SelectionHangingIndent = hang; }

        Line(c.Part.ToUpperInvariant(), 8f, Theme.Muted, bold: true);
        Line(c.Title, 15f, Theme.Txt, bold: true);
        box.AppendText("\n");

        foreach (var b in c.Blocks)
        {
            switch (b.Kind)
            {
                case BlockKind.Heading:
                    Indent(0, 0);
                    box.AppendText("\n");
                    Line(b.Text, 11.5f, Theme.Txt, bold: true);
                    break;
                case BlockKind.Para:
                    Indent(0, 0);
                    Line(b.Text, 10f, Theme.Txt);
                    box.AppendText("\n");
                    break;
                case BlockKind.Bullets:
                case BlockKind.Steps:
                {
                    var items = b.Text.Split('\n');
                    for (int k = 0; k < items.Length; k++)
                    {
                        Indent(14, 18);
                        box.SelectionColor = Theme.Muted;
                        box.SelectionFont = Theme.Disp(10f);
                        box.AppendText(b.Kind == BlockKind.Steps ? $"{k + 1}.\t" : "•\t");
                        Line(items[k], 10f, Theme.Txt);
                    }
                    Indent(0, 0);
                    box.AppendText("\n");
                    break;
                }
                case BlockKind.Table:
                    Table(b.Text, Runs, Line, Indent);
                    break;
                case BlockKind.KeyIdea:
                case BlockKind.Caution:
                    Indent(14, 0);
                    Line(b.Kind == BlockKind.KeyIdea ? "KEY IDEA" : "CAUTION", 8f,
                         b.Kind == BlockKind.KeyIdea ? Theme.Trace : Theme.Hold, bold: true);
                    Line(b.Text, 10f, Theme.Txt);
                    Indent(0, 0);
                    box.AppendText("\n");
                    break;
                case BlockKind.Shortcuts:
                    Indent(0, 0);
                    foreach (var l in _shortcutLines())
                    {
                        box.SelectionColor = l.Length > 0 && !l.StartsWith(' ') ? Theme.Muted : Theme.Txt;
                        box.SelectionFont = Theme.Mono(9f);
                        box.AppendText(l + "\n");
                    }
                    box.AppendText("\n");
                    break;
            }
        }
        Indent(0, 0);
        Line("Education, not financial advice.", 8.5f, Theme.Muted);

        int first = Highlight();
        box.SelectionStart = first >= 0 ? first : 0;
        box.SelectionLength = 0;
        box.ScrollToCaret();
        box.ResumeLayout();
    }

    // A table is printed as aligned columns when it fits the page, and otherwise as one short
    // paragraph per row, so nothing ever wraps into a jumble.
    void Table(string text, Action<string, float, Color, bool> runs, Action<string, float, Color, bool> line, Action<int, int> indent)
    {
        var rows = text.Split('\n').Select(r => r.Split('\t').Select(GuideText.Strip).ToArray()).ToList();
        var raw = text.Split('\n').Select(r => r.Split('\t')).ToList();
        int cols = rows[0].Length;
        var w = Enumerable.Range(0, cols).Select(k => rows.Max(r => r[k].Length)).ToArray();
        int total = w.Sum() + 3 * (cols - 1);
        int fits = Math.Max(40, (int)(_page.ClientSize.Width / TextRenderer.MeasureText("0", Theme.Mono(9f)).Width) - 6);
        indent(14, 0);
        if (total <= fits)
        {
            for (int r = 0; r < rows.Count; r++)
            {
                var cells = rows[r].Select((s, k) => k == cols - 1 ? s : s.PadRight(w[k])).ToArray();
                _page.SelectionColor = r == 0 ? Theme.Muted : Theme.Txt;
                _page.SelectionFont = Theme.Mono(9f, r == 0 ? FontStyle.Bold : FontStyle.Regular);
                _page.AppendText(string.Join("   ", cells) + "\n");
            }
        }
        else
        {
            var head = rows[0];
            for (int r = 1; r < rows.Count; r++)
            {
                indent(14, 0);
                runs(raw[r][0], 10f, Theme.Txt, true);
                _page.AppendText("\n");
                indent(30, 0);
                for (int k = 1; k < cols; k++)
                {
                    if (raw[r][k].Length == 0) continue;
                    runs(head[k] + ": ", 9.5f, Theme.Muted, false);
                    line(raw[r][k], 9.5f, Theme.Txt, false);
                }
            }
        }
        indent(0, 0);
        _page.AppendText("\n");
    }

    /// <summary>Marks every search word on the page; returns where the first one is, or -1.</summary>
    int Highlight()
    {
        var words = Words.Where(x => x.Length > 1).ToArray();
        if (words.Length == 0) return -1;
        string all = _page.Text;
        int first = -1;
        foreach (var w in words)
        {
            for (int at = all.IndexOf(w, StringComparison.OrdinalIgnoreCase); at >= 0;
                 at = all.IndexOf(w, at + w.Length, StringComparison.OrdinalIgnoreCase))
            {
                _page.Select(at, w.Length);
                _page.SelectionBackColor = Theme.TraceDim;
                _page.SelectionColor = Theme.Trace;
                if (first < 0 || at < first) first = at;
            }
        }
        return first;
    }
}
