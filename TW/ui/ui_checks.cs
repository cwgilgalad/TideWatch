#:property TargetFramework=net10.0-windows
#:property UseWPF=true
#:property UseWindowsForms=true
#:property ImplicitUsings=disable
#:property Nullable=disable
#:property PublishAot=false
#:property PublishTrimmed=false
// The Windows app's launch-and-click checks, automated (2026-12-02). Drives the PUBLISHED Tidewatch.exe
// through the Demo checks a person used to do by hand: the rail's defaults, two watchlist scans and the
// Changed badge, a card's detail and track record, live demo quotes, the CSV export, What's new, the
// self-check, the API key help, the penny universe, Explore with Full analysis, the 880x620 minimum and
// folding the rail. Prints PASS/FAIL per check, saves screenshots to <out dir>, exits 1 on any FAIL.
//
//   dotnet run TW\ui\ui_checks.cs -- TW\publish\Tidewatch.exe <out dir>
//
// - It needs a desktop session (no CI) and two to six minutes. Do not touch the app's windows meanwhile,
//   and keep the mouse pointer off them: clicks are posted to the controls' own windows and the main window
//   is lifted topmost for each one, but an open drop-down list or menu still follows the real pointer.
// - It expects a FRESH profile, because it checks the defaults. Back up %APPDATA%\Tidewatch, empty it,
//   run, then put the backup back. The run writes prefs.json and scans.json there.
// - No global keystrokes and no real mouse: UIA patterns, plus clicks POSTED to a control's own window.
//   UIA's Invoke runs a click handler inside the UIA call, and a modal file dialog opened there stalls
//   the app, so menu items and buttons that open dialogs are clicked by posted messages instead.
// - Screenshots use PrintWindow, so another window on top does not spoil them.
// - It lives outside TW/source and TW/smoke on purpose: both csprojs compile every .cs under them.
// - What it cannot judge stays a person's check: whether small text reads well, Excel itself, 125%
//   display scaling, dragging the rail grip, and whether a chart label sits on another.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using D = System.Drawing;

W.SetProcessDpiAwarenessContext(new IntPtr(-4));
Console.OutputEncoding = Encoding.UTF8;
string exe = Path.GetFullPath(args[0]);
string outDir = Path.GetFullPath(args[1]);
Directory.CreateDirectory(outDir);
// the version the exe says it is ("1.22.3+<commit>" → "1.22.3"): What's new must open on it
string exeVersion = (FileVersionInfo.GetVersionInfo(exe).ProductVersion ?? "").Split('+')[0];
Console.WriteLine($"  ....  {Path.GetFileName(exe)} reads v{exeVersion}");
var checks = new List<(string name, bool ok, string detail)>();
void Check(string name, bool ok, string detail = "")
{
    checks.Add((name, ok, detail));
    Console.WriteLine($"  {(ok ? "PASS" : "FAIL")}  {name}" + (detail.Length > 0 ? $"  [{detail}]" : ""));
}
void Note(string s) => Console.WriteLine("  ....  " + s);

var proc = Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe) });
int pid = proc.Id;
U.Pid = pid;
var sw = Stopwatch.StartNew();
while (proc.MainWindowHandle == IntPtr.Zero && sw.ElapsedMilliseconds < 60000) { Thread.Sleep(250); proc.Refresh(); }
IntPtr hMain = proc.MainWindowHandle;
Check("the exe opens a window", hMain != IntPtr.Zero, $"{sw.ElapsedMilliseconds} ms");
if (hMain == IntPtr.Zero) { proc.Kill(); return 1; }
var main = AutomationElement.FromHandle(hMain);

try
{
    var run = U.Wait(() => U.ByName(main, "Scan watchlist", ControlType.Button), 20000);
    Check("the run button reads 'Scan watchlist' on the Watchlist tab", run != null);
    Thread.Sleep(800);
    U.Shot(hMain, Path.Combine(outDir, "01-launch.png"));

    // --- rail contents at launch (fresh profile = defaults)
    U.Step = "rail combos";
    // real combo boxes only: a DateTimePicker is a ComboBox to UIA too, and dropping its calendar down blocks the form
    var combos = U.All(main, ControlType.ComboBox).Where(c => c.Current.ClassName.ToUpperInvariant().Contains("COMBOBOX")).ToList();
    // A combo's items show only while its list is dropped down, and a dropped-down list follows the REAL mouse
    // pointer: closing it commits the item under the pointer. So read every value before any list opens, open
    // each list once, and put back anything that moved (on 2026-12-02 one run's source slipped off Demo this way).
    var valueAtLaunch = combos.ToDictionary(c => c, c => U.Val(c));
    var itemsOf = combos.ToDictionary(c => c, c => U.Items(c).Select(i => i.Current.Name).ToList());
    foreach (var c in combos) Note($"combo '{c.Current.Name}' = '{valueAtLaunch[c]}': {string.Join(" | ", itemsOf[c])}");
    foreach (var c in combos.Where(c => U.Val(c) != valueAtLaunch[c]))
    {
        Note($"combo '{c.Current.Name}' moved to '{U.Val(c)}' while its list was open (the mouse pointer was over it); putting it back");
        U.Pick(c, valueAtLaunch[c]);
    }
    var srcCombo = combos.FirstOrDefault(c => itemsOf[c].Any(n => n.StartsWith("Demo")));
    var srcItems = srcCombo != null ? itemsOf[srcCombo] : new List<string>();
    Check("the source list has Massive", srcItems.Any(n => n.Contains("Massive")), string.Join(" | ", srcItems));
    Check("a fresh profile starts on Demo", srcCombo != null && valueAtLaunch[srcCombo].StartsWith("Demo"), srcCombo != null ? valueAtLaunch[srcCombo] : "no source field");
    var sortCombo = combos.FirstOrDefault(c => itemsOf[c].Any(n => n.StartsWith("Risk / reward")));
    var sortItems = sortCombo != null ? itemsOf[sortCombo] : new List<string>();
    Check("Sort has five items, direction first and no track record",
        sortItems.Count == 5 && sortItems[0] == "Direction, then pattern fit" && !sortItems.Any(n => n.StartsWith("Track record")), string.Join(" | ", sortItems));
    var liqCombo = combos.FirstOrDefault(c => itemsOf[c].Contains("$250k a day or more"));
    Check("liquidity reads '$250k a day or more'", liqCombo != null && valueAtLaunch[liqCombo] == "$250k a day or more", liqCombo != null ? valueAtLaunch[liqCombo] : "no liquidity field");
    if (srcCombo != null && !U.Val(srcCombo).StartsWith("Demo")) { Note($"source reads '{U.Val(srcCombo)}' before the first scan; setting Demo"); U.Pick(srcCombo, "Demo"); }
    Check("the pattern chips are Bullish, Bearish and No setup, and there are no strength chips",
        new[] { "Bullish", "Bearish", "No setup" }.All(n => U.ByName(main, n, ControlType.CheckBox) != null)
        && new[] { "Strong", "Moderate", "Low" }.All(n => U.ByName(main, n, ControlType.CheckBox) == null));
    var jumps = U.ByName(main, "Hide charts with a one-day jump", ControlType.CheckBox);
    Check("'Hide charts with a one-day jump' is unticked", jumps != null && U.Toggle(jumps) == ToggleState.Off, jumps == null ? "missing" : U.Toggle(jumps).ToString());
    var live = U.ByName(main, "Live quote on each card", ControlType.CheckBox);
    Check("there is a 'Live quote on each card' checkbox", live != null);

    // --- scan 1 and 2
    string ScanMeta() => U.All(main, ControlType.Text).Select(t => t.Current.Name).FirstOrDefault(n => Regex.IsMatch(n, @"^\d{1,2}:\d{2} · \d+ scanned")) ?? "";
    List<AutomationElement> Cards() => U.All(main, ControlType.Button)
        .Where(b => Regex.IsMatch(b.Current.Name, @"^[A-Z][A-Z0-9.\-]*, ") && b.Current.BoundingRectangle.Width > 250).ToList();
    void RunScan(string label)
    {
        U.Step = "scan " + label;
        string before = ScanMeta();
        var go = U.Wait(() => U.ByName(main, "Scan watchlist", ControlType.Button), 5000);
        if (go == null)
        {
            Note("buttons now: " + string.Join(" | ", U.All(main, ControlType.Button).Select(b => b.Current.Name).Take(30)));
            U.Shot(hMain, Path.Combine(outDir, $"debug-scan{label}.png"));
        }
        U.Invoke(go);
        Thread.Sleep(1500);
        U.Wait(() => U.ByName(main, "Scan watchlist", ControlType.Button) != null && ScanMeta().Length > 0 ? "ok" : null, 60000);
        U.Wait(() => ScanMeta() != before ? "ok" : null, 4000);   // the same line twice in one minute is fine
        Thread.Sleep(700);
    }
    RunScan("1");
    string meta1 = ScanMeta();
    var cards1 = Cards();
    Check("Demo watchlist scan renders cards", cards1.Count > 0, $"{cards1.Count} cards; scan line: {meta1}");
    Check("the scan line ends '· 3 hidden by your filters (3 by direction)'", meta1.EndsWith("· 3 hidden by your filters (3 by direction)"), meta1);
    Check("no card says CHANGED on the first scan", cards1.All(c => !c.Current.Name.ToLowerInvariant().Contains("changed")));
    Note("card names: " + string.Join(" || ", cards1.Take(3).Select(c => c.Current.Name)));
    U.Shot(hMain, Path.Combine(outDir, "02-scan1.png"));
    string scans = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Tidewatch", "scans.json");
    Check("scans.json exists after a scan", File.Exists(scans), scans.Replace(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "$HOME"));
    RunScan("2");
    var cards2 = Cards();
    Check("the second identical scan shows no CHANGED", cards2.Count == cards1.Count && cards2.All(c => !c.Current.Name.ToLowerInvariant().Contains("changed")),
        $"{cards2.Count} cards; {string.Join(", ", cards2.Where(c => c.Current.Name.ToLowerInvariant().Contains("changed")).Select(c => c.Current.Name.Split(',')[0]))}");
    U.Shot(hMain, Path.Combine(outDir, "03-scan2.png"));

    // --- open a card
    var detail = cards2.Count > 0 ? U.OpenCard(pid, hMain, cards2[0], "scan 2") : null;
    if (detail != null)
    {
        Thread.Sleep(900);
        string dt = U.Texts(detail);
        Check("a card's detail view has a Track record section", dt.ToLowerInvariant().Contains("track record"), detail.Current.Name);
        // the numbers are the measured records, so check the sentences DetailForm writes, not the values
        var trm = Regex.Match(dt, @"(\d+\.\d)% of the time \(95% range (\d+\.\d)% to (\d+\.\d)%, (\d+) setups on 40 US stocks\)\. The market did that by itself (\d+\.\d)% of the time");
        Check("the detail gives the 1990 to 2015 test and the 200-day trend", dt.Contains("1990 to 2015: The same test on") && dt.Contains("last 200 closes"));
        Check("the track record gives the setup's rate, its 95% range, the setups and the market's rate", trm.Success,
            trm.Success ? $"{trm.Groups[1].Value}% ({trm.Groups[2].Value}–{trm.Groups[3].Value}%, {trm.Groups[4].Value} setups) vs the market's {trm.Groups[5].Value}%" : "sentence not found");
        Note("detail texts: " + U.Trim(dt, 600));
        U.Shot(new IntPtr(detail.Current.NativeWindowHandle), Path.Combine(outDir, "04-detail.png"));
        U.Close(detail);
    }
    else Check("a card opens the detail view", false, "no window");

    // --- live quotes (Demo) and scan 3
    U.SetToggle(live, true);
    RunScan("3");
    U.Wait(() => ScanMeta().Contains("live quotes") ? "ok" : null, 30000);
    string meta3 = ScanMeta();
    var m = Regex.Match(meta3, @"live quotes (\d+)/(\d+)");
    Check("with live quotes on, the scan line ends 'live quotes N/N'", m.Success && m.Groups[1].Value == m.Groups[2].Value, meta3);
    var cards3 = Cards();
    var detail3 = cards3.Count > 0 ? U.OpenCard(pid, hMain, cards3[0], "scan 3") : null;
    if (detail3 != null)
    {
        Thread.Sleep(900);
        Check("on Demo the detail view calls it a 'demo quote'", U.Texts(detail3).Contains("demo quote"));
        U.Shot(new IntPtr(detail3.Current.NativeWindowHandle), Path.Combine(outDir, "05-detail-demo-quote.png"));
        U.Close(detail3);
    }
    else Check("a card from the live-quote scan opens the detail view", false, $"{cards3.Count} cards");
    U.Shot(hMain, Path.Combine(outDir, "06-scan3-live.png"));

    // --- Ctrl+E's menu item: export CSV through the save dialog
    string csv = Path.Combine(outDir, "export-test.csv");
    if (File.Exists(csv)) File.Delete(csv);
    var swDlg = Stopwatch.StartNew();
    var dlg = U.OpenModal(pid, hMain, () => U.Menu(main, "File", "Export matches as CSV"), "#32770");
    Note($"save dialog: {(dlg == null ? "none" : "open")} after {swDlg.ElapsedMilliseconds} ms");
    if (dlg == null) { U.Diag(pid, hMain, "after File > Export"); U.Shot(hMain, Path.Combine(outDir, "debug-export.png")); }
    if (dlg != null)
    {
        U.Step = "save dialog";
        try
        {
            var nameBox = U.Wait(() => dlg.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.AutomationIdProperty, "1001"),
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit))), 20000);
            // Neither UIA's SetValue nor WM_SETTEXT reliably changes what the dialog saves to: on 2026-12-02 the box
            // showed this path and the file still took the app's default name in Documents. The fallback below finds it.
            var hName = new IntPtr(nameBox.Current.NativeWindowHandle);
            if (hName != IntPtr.Zero) W.SendMessage(hName, 0x000C, IntPtr.Zero, csv);
            else ((ValuePattern)nameBox.GetCurrentPattern(ValuePattern.Pattern)).SetValue(csv);
            Thread.Sleep(300);
            Note("filename box now: " + U.Val(nameBox));
            var save = dlg.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.AutomationIdProperty, "1"),
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button)));
            U.InvokeNoWait(save);
        }
        catch (ElementNotAvailableException) { Note("the save dialog closed under the driver"); }
        U.Wait(() => File.Exists(csv) ? "ok" : null, 10000);
        Thread.Sleep(800);
        foreach (var h in U.Dialogs(pid).Where(h => h != hMain)) { Note("closing a dialog left open: " + U.ClassOf(h)); U.Close(AutomationElement.FromHandle(h)); }
    }
    if (!File.Exists(csv))
    {
        // the dialog may have kept its own default name and folder: take that file, and do not leave it behind
        var docs = new DirectoryInfo(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
        var stray = docs.GetFiles("tidewatch-*.csv").Where(f => f.LastWriteTime > DateTime.Now.AddMinutes(-3)).OrderByDescending(f => f.LastWriteTime).FirstOrDefault();
        if (stray != null) { Note("the export went to Documents as " + stray.Name + "; moved into the out dir"); File.Move(stray.FullName, csv); }
    }
    if (File.Exists(csv))
    {
        byte[] raw = File.ReadAllBytes(csv);
        var rows = U.Csv(Encoding.UTF8.GetString(raw).TrimStart('﻿'));
        var head = rows[0]; var body = rows.Skip(1).Where(r => r.Count > 1).ToList();
        Check("the CSV has 36 columns: four for momentum, then the records and the trend",
            head.Count == 36 && head[4] == "pattern" && head.Skip(25).SequenceEqual(new[] { "live_vs_levels", "momentum_return_pct", "momentum_rank", "momentum_fifth", "momentum_ranked_against",
                "right_first_2021_2026_pct", "market_2021_2026_pct", "right_first_1990_2015_pct", "market_1990_2015_pct", "record_1990_2015", "trend_200d" }),
            $"{head.Count} columns, last eleven {string.Join(", ", head.Skip(Math.Max(0, head.Count - 11)))}");
        Check("a CSV row per card, each with 36 cells", body.Count == cards3.Count && body.All(r => r.Count == 36), $"{body.Count} rows for {cards3.Count} cards");
        Check("the CSV's live_price is filled on every row", body.Count > 0 && body.All(r => r[24].Length > 0), $"{body.Count(r => r[24].Length > 0)}/{body.Count}");
        Check("the CSV's momentum_rank is filled on every row (Demo always has a market)", body.Count > 0 && body.All(r => r[27].Length > 0), $"{body.Count(r => r[27].Length > 0)}/{body.Count}");
        Check("the CSV is UTF-8 with a byte-order mark (Excel reads it ungarbled)", raw.Length > 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF);
        Check("the scan line reports the export", ScanMeta().Length >= 0 && U.All(main, ControlType.Text).Any(t => t.Current.Name.StartsWith("exported ")),
            U.All(main, ControlType.Text).Select(t => t.Current.Name).FirstOrDefault(n => n.StartsWith("exported ")) ?? "");
    }
    else Check("Export matches as CSV writes a file", false, "no file");

    // --- Help > What's new
    var cl = U.OpenModal(pid, hMain, () => U.Menu(main, "Help", "What's new"));
    if (cl != null)
    {
        Thread.Sleep(700);
        var doc = cl.FindFirst(TreeScope.Descendants, new OrCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document),
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit)));
        string txt = doc == null ? "" : doc.TryGetCurrentPattern(TextPattern.Pattern, out var tp)
            ? ((TextPattern)tp).DocumentRange.GetText(4000) : U.Val(doc);
        Note("what's new starts: " + U.Trim(txt.Replace("\n", " ").Replace("\r", ""), 120));
        var vers = Regex.Matches(txt, @"(?<![\d.])1\.\d+\.\d+(?![\d.])").Select(x => x.Value).ToList();
        Check($"Help > What's new shows v{exeVersion} on top", vers.Count > 0 && vers[0] == exeVersion, $"{cl.Current.Name}: first versions {string.Join(", ", vers.Take(3))}");
        U.Shot(new IntPtr(cl.Current.NativeWindowHandle), Path.Combine(outDir, "07-whats-new.png"));
        U.Close(cl);
    }
    else Check("Help > What's new opens", false);

    // --- Data sources dialog: the self-check (engine, data checks, DPAPI round trip)
    var srcDlg = U.OpenModal(pid, hMain, () => U.Menu(main, "Scan", "Data sources and API keys"));
    if (srcDlg != null)
    {
        var go = U.Wait(() => U.ByName(srcDlg, "Run connectivity self-check", ControlType.Button), 5000);
        if (!U.Click(go)) U.InvokeNoWait(go);
        List<string> Rows() => U.All(srcDlg, ControlType.Text).Select(t => t.Current.Name).Where(n => n.Contains(" — ") && n.Length > 4 && "✓✕!…".Contains(n[0])).ToList();
        // four the app owns (engine, data checks, key storage, Demo), five providers, then the Summary
        U.Wait(() => Rows().Count >= 10 && U.ByName(srcDlg, "Run connectivity self-check", ControlType.Button) != null ? "ok" : null, 120000);
        Thread.Sleep(800);
        var rows = Rows();
        foreach (var r in rows) Note("self-check: " + r);
        Check("the self-check finishes all ten rows, Summary last", rows.Count == 10 && rows[^1].Contains("Summary"), $"{rows.Count} rows");
        Check("no self-check row fails", !rows.Any(r => r.StartsWith("✕")));
        foreach (var want in new[] { "Analysis engine", "Data checks", "Saved-key storage" })
        {
            var row = rows.FirstOrDefault(r => r.Contains(want));
            Check($"self-check row '{want}' is green", row != null && row.StartsWith("✓"), row ?? "missing");
        }
        U.Shot(new IntPtr(srcDlg.Current.NativeWindowHandle), Path.Combine(outDir, "08-self-check.png"));
        U.Close(srcDlg);
    }
    else Check("the Data sources dialog opens", false);

    // --- the API key's help, on a keyed source
    U.Step = "API key help";
    if (srcCombo != null && U.Pick(srcCombo, "Twelve Data"))
    {
        Thread.Sleep(700);
        Note("source now: " + U.Val(srcCombo));
        var whys = U.All(main, ControlType.Text).Where(t => t.Current.AutomationId == "fieldwhy").ToList();
        foreach (var w in whys) { U.Click(w); Thread.Sleep(150); }
        Thread.Sleep(500);
        var all = U.All(main, ControlType.Text).Select(t => t.Current.Name).ToList();
        string keyWhy = all.FirstOrDefault(n => n.Contains("Windows' own data protection")) ?? "";
        Check("the API key help talks about Windows data protection", keyWhy.Length > 0, U.Trim(keyWhy, 160));
        Check("no visible text says 'obfuscated'", !all.Any(n => n.ToLowerInvariant().Contains("obfuscat")));
        U.Shot(hMain, Path.Combine(outDir, "09-key-help.png"));
        foreach (var w in U.All(main, ControlType.Text).Where(t => t.Current.AutomationId == "fieldwhy")) { U.Click(w); Thread.Sleep(100); }
        U.Pick(srcCombo, "Demo");
        Thread.Sleep(500);
        Check("the source goes back to Demo", U.Val(srcCombo).StartsWith("Demo"), U.Val(srcCombo));
    }
    else Check("Twelve Data is in the source list", false);

    // --- Scan a Universe: the penny universe
    U.Invoke(U.ByName(main, "Scan a Universe", ControlType.Button));
    Thread.Sleep(700);
    List<string> Items(AutomationElement c) => U.Items(c).Select(i => i.Current.Name).ToList();
    var uniCombo = U.All(main, ControlType.ComboBox)
        .Where(c => c.Current.ClassName.ToUpperInvariant().Contains("COMBOBOX") && U.Val(c).StartsWith("Dow"))
        .FirstOrDefault()    // the universe field opens on Dow 30, so its list is the only one that needs to drop down
        ?? U.All(main, ControlType.ComboBox).Where(c => c.Current.ClassName.ToUpperInvariant().Contains("COMBOBOX"))
            .FirstOrDefault(c => Items(c).Any(n => n.StartsWith("Dow")));
    var uniItems = uniCombo != null ? Items(uniCombo) : new List<string>();
    Check("the universe list has 'Penny stocks · under $5, liquid (Massive)'", uniItems.Contains("Penny stocks · under $5, liquid (Massive)"), string.Join(" | ", uniItems));

    // --- Explore
    U.Invoke(U.ByName(main, "Explore a Stock", ControlType.Button));
    Thread.Sleep(700);
    AutomationElement Ticker() => U.All(main, ControlType.Edit).FirstOrDefault(e => !e.Current.IsPassword && !e.Current.IsOffscreen);
    string CallLine() => string.Join(" | ", U.All(main, ControlType.Text).Select(t => t.Current.Name)
        .Where(n => Regex.IsMatch(n, @"^● (Bullish|Bearish|No setup)\b")));
    bool Load(string sym)
    {
        var t = Ticker();
        if (t == null) return false;
        ((ValuePattern)t.GetCurrentPattern(ValuePattern.Pattern)).SetValue(sym);
        U.Invoke(U.Wait(() => U.ByName(main, "Load chart", ControlType.Button), 5000));
        Thread.Sleep(1500);
        U.Wait(() => U.ByName(main, "Load chart", ControlType.Button) != null && U.ByName(main, "Full analysis", ControlType.Button) != null ? "ok" : null, 30000);
        Thread.Sleep(900);
        return U.ByName(main, "Full analysis", ControlType.Button) != null;
    }
    bool nv = Load("NVDA");
    Note("NVDA call line: " + CallLine());
    Check("Explore loads NVDA with a call line and Full analysis", nv && CallLine().Length > 0, CallLine());
    U.Shot(hMain, Path.Combine(outDir, "10-explore-nvda.png"));
    var waves = U.ByName(main, "Waves", ControlType.CheckBox);
    U.SetToggle(waves, false); Thread.Sleep(500);
    U.Shot(hMain, Path.Combine(outDir, "11-explore-nvda-nowaves.png"));
    U.SetToggle(waves, true);
    var logBox = U.ByName(main, "Log", ControlType.CheckBox);
    U.SetToggle(logBox, true); Thread.Sleep(500);
    U.Shot(hMain, Path.Combine(outDir, "12-explore-nvda-log.png"));
    U.SetToggle(logBox, false);
    U.Invoke(U.ByName(main, "Fit", ControlType.Button)); Thread.Sleep(400);
    var full = U.OpenModal(pid, hMain, () => U.Click(U.ByName(main, "Full analysis", ControlType.Button)));
    Check("Full analysis opens the detail view", full != null, full?.Current.Name ?? "");
    if (full != null) { Thread.Sleep(900); U.Shot(new IntPtr(full.Current.NativeWindowHandle), Path.Combine(outDir, "13-explore-full.png")); U.Close(full); }
    // The engine never prints the word "approaching": that stage's call line reads "Waves 1–4 in place —
    // wave 5 … likely ahead", or "Wave 5 … under way — target already reached" once the target is met.
    string approaching = null;
    int tried = 0;
    foreach (var s in new[] { "AAPL", "TSLA", "MSFT", "GME", "AMZN", "F", "PLTR", "KO", "XOM", "META", "GOOGL", "AMD", "JPM", "WMT",
                              "AVGO", "LLY", "V", "UNH", "MA", "COST", "HD", "PG", "JNJ", "ABBV", "NFLX", "CRM", "BAC", "ORCL",
                              "CVX", "PEP", "MRK", "TMO", "ADBE", "LIN", "ACN", "CSCO", "MCD", "ABT", "WFC", "PM", "DHR", "IBM" })
    {
        if (!Load(s)) continue;
        tried++;
        string c = CallLine();
        if (Regex.IsMatch(c, @"Waves 1–4 in place|Wave 5 (up|down) under way")) { approaching = s; Note($"{s} call line: {c}"); break; }
    }
    if (approaching != null) U.Shot(hMain, Path.Combine(outDir, $"14-explore-approaching-{approaching}.png"));
    else Note($"no 'approaching wave 5' count among the {tried} symbols tried");
    // a sub-dollar and a four-figure price: the axis gutter must hold them
    foreach (var s in new[] { "NVDA" }) Load(s);

    // --- the rail grip, dragged to both stops. A SplitContainer drags on the mouse messages it is sent, so
    // posted messages move it without the real pointer. Its stops: 250 px of rail, 360 px of results.
    U.Step = "rail drag";
    IntPtr split = IntPtr.Zero, panel1 = IntPtr.Zero;
    var tick = Ticker();
    if (tick != null)
    {
        for (var h = new IntPtr(tick.Current.NativeWindowHandle); h != IntPtr.Zero && h != hMain; h = W.GetParent(h))
        {
            var up = W.GetParent(h);
            if (up == hMain) { split = h; break; }
            panel1 = h;
        }
    }
    int Width(IntPtr h) { W.GetWindowRect(h, out var r); return r.R - r.L; }
    string prefsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Tidewatch", "prefs.json");
    // prefs.json is written 900 ms after the last change (Storage.DebounceMs), so wait for the value, up to 3 s.
    int SavedRailW(int want)
    {
        int got = -1;
        for (int t = 0; t < 30; t++)
        {
            try { var m = Regex.Match(File.ReadAllText(prefsPath), "\"RailW\"\\s*:\\s*(\\d+)"); got = m.Success ? int.Parse(m.Groups[1].Value) : -1; }
            catch { got = -1; }
            if (got == want) break;
            Thread.Sleep(100);
        }
        return got;
    }
    // 3 px steps, like a real pointer: past its limit a SplitContainer ignores a move rather than clamping it,
    // so the grip rests where the last move inside the limit put it. Coarse steps stopped it 23 px short.
    void Drag(int toX)
    {
        W.GetWindowRect(split, out var sr);
        int y = (sr.B - sr.T) / 2, x0 = Width(panel1) + 2;
        IntPtr At(int x) => new IntPtr((y << 16) | (x & 0xFFFF));
        W.SetWindowPos(hMain, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
        Thread.Sleep(150);
        W.PostMessage(split, 0x0200, IntPtr.Zero, At(x0)); Thread.Sleep(60);
        W.PostMessage(split, 0x0201, new IntPtr(1), At(x0)); Thread.Sleep(60);
        int dir = Math.Sign(toX - x0);
        for (int x = x0 + 3 * dir; dir * (toX - x) > 0; x += 3 * dir) { W.PostMessage(split, 0x0200, new IntPtr(1), At(x)); Thread.Sleep(4); }
        W.PostMessage(split, 0x0200, new IntPtr(1), At(toX)); Thread.Sleep(60);
        W.PostMessage(split, 0x0202, IntPtr.Zero, At(toX));
        Thread.Sleep(700);
        W.SetWindowPos(hMain, new IntPtr(-2), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
    }
    if (split == IntPtr.Zero || panel1 == IntPtr.Zero) Check("the rail grip drags to both stops", false, "could not find the split container");
    else
    {
        int splitW = Width(split), opening = Width(panel1);
        Drag(10);
        int atMin = Width(panel1);
        U.Shot(hMain, Path.Combine(outDir, "14b-rail-at-min.png"));
        Check("dragging the rail grip left stops at 250 px of rail", atMin == 250, $"{opening} → {atMin} px");
        int savedMin = SavedRailW(atMin);
        Check("and saves that width", savedMin == atMin, $"prefs RailW {savedMin}");
        Drag(splitW - 10);
        int atMax = Width(panel1), left = splitW - 5 - atMax;
        U.Shot(hMain, Path.Combine(outDir, "14c-rail-at-max.png"));
        // within one 3 px step of the stop, and never past it
        Check("dragging it right stops with 360 px left for the results", left >= 360 && left <= 363, $"rail {atMax} px of {splitW}, results {left}");
        int savedMax = SavedRailW(atMax);
        Check("and saves that width", savedMax == atMax, $"prefs RailW {savedMax}");
        U.Menu(main, "View", "Reset the layout");
        Thread.Sleep(800);
        int savedReset = SavedRailW(336);
        Check("View > Reset the layout puts the rail back to 336 px and saves it", Width(panel1) == 336 && savedReset == 336, $"{Width(panel1)} px, prefs RailW {savedReset}");
    }

    // --- 880x620 and the rail fold
    W.ShowWindow(hMain, 9);
    Thread.Sleep(400);
    W.SetWindowPos(hMain, IntPtr.Zero, 30, 30, 880, 620, 0x0004 | 0x0010);
    Thread.Sleep(900);
    W.GetWindowRect(hMain, out var rc);
    Check("the window resizes to the 880x620 minimum", rc.R - rc.L == 880 && rc.B - rc.T == 620, $"{rc.R - rc.L}x{rc.B - rc.T}");
    U.Shot(hMain, Path.Combine(outDir, "15-880-explore.png"));
    U.Invoke(U.ByName(main, "Watchlist", ControlType.Button));
    Thread.Sleep(500);
    RunScan("4");
    U.Shot(hMain, Path.Combine(outDir, "16-880-watchlist.png"));
    var railBefore = U.All(main, ControlType.CheckBox).Count(c => !c.Current.IsOffscreen);
    U.Menu(main, "View", "Settings rail");
    Thread.Sleep(800);
    U.Shot(hMain, Path.Combine(outDir, "17-880-rail-folded.png"));
    var low2 = U.ByName(main, "Low", ControlType.CheckBox);
    Check("View > Settings rail folds the rail", low2 == null || low2.Current.IsOffscreen || low2.Current.BoundingRectangle.Width == 0);
    U.Menu(main, "View", "Settings rail");
    Thread.Sleep(800);
    var low3 = U.ByName(main, "Low", ControlType.CheckBox);
    Check("and unfolds it again", low3 != null && !low3.Current.IsOffscreen);
    U.Shot(hMain, Path.Combine(outDir, "18-880-rail-back.png"));
}
catch (Exception ex)
{
    Check("the driver ran to the end", false, $"step '{U.Step}': " + ex.GetType().Name + ": " + ex.Message + " @ " +
        string.Join(" < ", (ex.StackTrace ?? "").Split('\n').Select(l => l.Trim()).Where(l => l.Contains("Program") || l.Contains(" U.")).Take(3)));
}
finally
{
    try { foreach (var w in U.Windows(pid).Where(w => w.Current.NativeWindowHandle != hMain.ToInt32())) U.Close(w); } catch { }
    try { ((WindowPattern)main.GetCurrentPattern(WindowPattern.Pattern)).Close(); } catch { }
    bool exited = proc.WaitForExit(15000);
    Check("the app closes when asked", exited);
    if (!exited) proc.Kill();
}
int fails = checks.Count(c => !c.ok);
Console.WriteLine($"{checks.Count} checks, {fails} failure(s)");
return fails == 0 ? 0 : 1;

static class W
{
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint f);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr v);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint f);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] public static extern bool ScreenToClient(IntPtr h, ref POINT p);
    public delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc f, IntPtr l);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint flags);
    [DllImport("user32.dll")] public static extern IntPtr GetParent(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll")] public static extern bool IsWindowEnabled(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessage(IntPtr h, uint m, IntPtr w, string l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
}

static class U
{
    public static int Pid;
    public static string Step = "";
    // A WinForms combo's items show up in UIA once its list has been dropped down.
    public static List<AutomationElement> Items(AutomationElement c)
    {
        var l = All(c, ControlType.ListItem);
        if (l.Count > 0 || !c.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out var p)) return l;
        var ec = (ExpandCollapsePattern)p;
        try { ec.Expand(); Thread.Sleep(350); l = All(c, ControlType.ListItem); }
        catch { }
        finally { try { ec.Collapse(); } catch { } Thread.Sleep(150); }
        return l;
    }
    public static bool Pick(AutomationElement c, string startsWith)
    {
        var ec = c.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out var p) ? (ExpandCollapsePattern)p : null;
        for (int attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                ec?.Expand(); Thread.Sleep(350);
                var it = All(c, ControlType.ListItem).FirstOrDefault(i => i.Current.Name.StartsWith(startsWith));
                if (it == null) return false;
                ((SelectionItemPattern)it.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
                Thread.Sleep(200);
            }
            finally { try { ec?.Collapse(); } catch { } Thread.Sleep(200); }
            // closing the list commits the item under the real mouse pointer, which can undo the Select
            if (Val(c).StartsWith(startsWith)) return true;
        }
        return false;
    }
    public static T Wait<T>(Func<T> f, int ms) where T : class
    {
        var sw = Stopwatch.StartNew();
        do { try { var v = f(); if (v != null) return v; } catch { } Thread.Sleep(200); } while (sw.ElapsedMilliseconds < ms);
        return null;
    }
    public static List<AutomationElement> All(AutomationElement root, ControlType t) =>
        root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, t)).Cast<AutomationElement>().ToList();
    static string Plain(string s) => (s ?? "").Replace("&", "").Replace("…", "").Trim();
    public static AutomationElement ByName(AutomationElement root, string name, ControlType t) =>
        All(root, t).FirstOrDefault(e => Plain(e.Current.Name) == Plain(name));
    public static string Texts(AutomationElement root) => string.Join(" ¦ ", All(root, ControlType.Text).Select(e => e.Current.Name));
    public static string Trim(string s, int n) => s.Length <= n ? s : s[..n] + "…";
    public static string Val(AutomationElement e) =>
        e.TryGetCurrentPattern(ValuePattern.Pattern, out var p) ? ((ValuePattern)p).Current.Value
        : e.TryGetCurrentPattern(SelectionPattern.Pattern, out var s) ? string.Join(",", ((SelectionPattern)s).Current.GetSelection().Select(x => x.Current.Name)) : "";
    public static ToggleState Toggle(AutomationElement e) => ((TogglePattern)e.GetCurrentPattern(TogglePattern.Pattern)).Current.ToggleState;
    public static void SetToggle(AutomationElement e, bool on)
    {
        if (e == null) return;
        var p = (TogglePattern)e.GetCurrentPattern(TogglePattern.Pattern);
        for (int i = 0; i < 3 && (p.Current.ToggleState == ToggleState.On) != on; i++) { p.Toggle(); Thread.Sleep(150); }
    }
    public static void Invoke(AutomationElement e) => ((InvokePattern)e.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
    public static void InvokeNoWait(AutomationElement e) => Task.Run(() => { try { Invoke(e); } catch { } });
    // A click POSTED to the element's own window (or, for a windowless item such as a menu entry, the nearest
    // window above it). Returns false when there is no window to post to.
    public static bool Click(AutomationElement e)
    {
        var h = HwndOf(e);
        if (h == IntPtr.Zero) return false;
        var r = e.Current.BoundingRectangle;
        var pt = new W.POINT { X = (int)(r.Left + Math.Min(r.Width / 2, 40)), Y = (int)(r.Top + r.Height / 2) };
        W.ScreenToClient(h, ref pt);
        var lp = new IntPtr((pt.Y << 16) | (pt.X & 0xFFFF));
        // WinForms raises Click only if the control is the window under that point on screen, so lift the
        // app above whatever else is open (without taking focus) for the length of the click.
        var top = W.GetAncestor(h, 2);
        bool wasTop = (W.GetWindowLong(top, -20) & 0x8) != 0;
        if (!wasTop) W.SetWindowPos(top, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
        Thread.Sleep(150);
        W.PostMessage(h, 0x0200, IntPtr.Zero, lp);
        Thread.Sleep(60);
        W.PostMessage(h, 0x0201, new IntPtr(1), lp);
        W.PostMessage(h, 0x0202, IntPtr.Zero, lp);
        Thread.Sleep(400);
        if (!wasTop && W.IsWindow(top)) W.SetWindowPos(top, new IntPtr(-2), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
        return true;
    }
    public static void Menu(AutomationElement main, string top, string item)
    {
        Step = $"menu {top} > {item}";
        // look under the top item, then in the process's own top-level windows (the drop-down), never the desktop
        AutomationElement Find(AutomationElement root) => root.FindAll(TreeScope.Descendants,
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.MenuItem)).Cast<AutomationElement>()
            .FirstOrDefault(e => Plain(e.Current.Name).StartsWith(Plain(item)));
        AutomationElement it = null;
        // An open menu tracks the REAL mouse pointer: one passing over the menu bar switches which drop-down is
        // open (on 2026-12-02 one run found Help's drop-down gone). So close whatever is open and look again.
        for (int attempt = 0; attempt < 3 && it == null; attempt++)
        {
            if (attempt > 0)
            {
                Console.WriteLine($"  ....  menu {top} > {item}: not found, closing the menus and trying again");
                foreach (var m in All(main, ControlType.MenuItem))
                    try { if (m.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out var mp)) ((ExpandCollapsePattern)mp).Collapse(); } catch { }
                Thread.Sleep(600);
            }
            var t = Wait(() => ByName(main, top, ControlType.MenuItem), 5000);
            try { ((ExpandCollapsePattern)t.GetCurrentPattern(ExpandCollapsePattern.Pattern)).Expand(); }
            catch (Exception e) when (e is InvalidOperationException || e is ElementNotAvailableException) { continue; }
            Thread.Sleep(400);
            it = Wait(() => Find(t) ?? AutomationElement.RootElement.FindAll(TreeScope.Children,
                    new PropertyCondition(AutomationElement.ProcessIdProperty, Pid)).Cast<AutomationElement>()
                .Select(Find).FirstOrDefault(x => x != null), 5000);
        }
        if (it == null) throw new InvalidOperationException($"no menu item '{item}' under '{top}'");
        // A posted click, not UIA Invoke: Invoke runs the handler inside the automation call, and a common
        // file dialog (COM) opened from in there stalls the app's UI thread for a minute.
        if (!Click(it)) InvokeNoWait(it);
    }
    static IntPtr HwndOf(AutomationElement e)
    {
        var w = TreeWalker.RawViewWalker;
        for (var x = e; x != null && x != AutomationElement.RootElement; x = w.GetParent(x))
            if (x.Current.NativeWindowHandle != 0) return new IntPtr(x.Current.NativeWindowHandle);
        return IntPtr.Zero;
    }
    // A card opens its detail on a click or on Space. Try the click; if nothing opens, say what the app
    // has on screen, then post Space to the card itself (no dependence on what is under the pointer).
    public static AutomationElement OpenCard(int pid, IntPtr hMain, AutomationElement card, string tag)
    {
        Step = "open card " + tag;
        var d = OpenModal(pid, hMain, () => Click(card), null, 8000);
        if (d != null) { Console.WriteLine("  ....  card " + tag + ": opened by click"); return d; }
        Diag(pid, hMain, "after click " + tag);
        var h = new IntPtr(card.Current.NativeWindowHandle);
        d = OpenModal(pid, hMain, () => { W.PostMessage(h, 0x0100, new IntPtr(0x20), new IntPtr(0x00390001)); W.PostMessage(h, 0x0101, new IntPtr(0x20), unchecked(new IntPtr((int)0xC0390001))); }, null, 8000);
        Console.WriteLine("  ....  card " + tag + ": " + (d != null ? "opened by Space" : "Space did not open it either"));
        if (d == null) Diag(pid, hMain, "after Space " + tag);
        return d;
    }
    public static void Diag(int pid, IntPtr hMain, string when)
    {
        Console.WriteLine($"  ....  windows {when}: main enabled={W.IsWindowEnabled(hMain)}");
        W.EnumWindows((h, _) =>
        {
            W.GetWindowThreadProcessId(h, out uint p);
            if (p != pid) return true;
            var sb = new StringBuilder(256); W.GetWindowText(h, sb, 256);
            Console.WriteLine($"  ....    {h.ToInt64():X} class={ClassOf(h)} title='{sb}' visible={W.IsWindowVisible(h)} style={W.GetWindowLong(h, -16):X8} owner={(W.GetWindow(h, 4) == hMain ? "main" : W.GetWindow(h, 4).ToInt64().ToString("X"))}");
            return true;
        }, IntPtr.Zero);
    }
    public static AutomationElement OpenModal(int pid, IntPtr hMain, Action open, string cls = null, int ms = 30000)
    {
        var before = Dialogs(pid).ToHashSet();
        open();
        var h = Wait(() => Dialogs(pid).Where(x => !before.Contains(x) && x != hMain && (cls == null || ClassOf(x) == cls))
            .Select(x => (object)x).FirstOrDefault(), ms);
        if (h == null) return null;
        Thread.Sleep(600);   // let a common dialog finish building before anyone reads it
        // a dialog still filling itself in can time a UIA call out; Wait retries through that
        return Wait(() => W.IsWindowVisible((IntPtr)h) ? AutomationElement.FromHandle((IntPtr)h) : null, 20000);
    }
    public static string ClassOf(IntPtr h) { var sb = new StringBuilder(256); W.GetClassName(h, sb, sb.Capacity); return sb.ToString(); }
    // The process's own visible, captioned top-level windows, found with Win32: no UIA call to anyone else's window.
    // A captioned window is a form or a dialog; a menu drop-down or a combo's list has no caption.
    public static List<IntPtr> Dialogs(int pid)
    {
        var found = new List<IntPtr>();
        W.EnumWindows((h, _) =>
        {
            W.GetWindowThreadProcessId(h, out uint p);
            if (p == pid && W.IsWindowVisible(h) && (W.GetWindowLong(h, -16) & 0x00C00000) == 0x00C00000) found.Add(h);
            return true;
        }, IntPtr.Zero);
        return found;
    }
    public static List<AutomationElement> Windows(int pid) => Dialogs(pid).Select(h => AutomationElement.FromHandle(h)).ToList();
    public static void Close(AutomationElement w)
    {
        try { ((WindowPattern)w.GetCurrentPattern(WindowPattern.Pattern)).Close(); } catch { }
        Thread.Sleep(500);
    }
    public static void Shot(IntPtr h, string path)
    {
        W.GetWindowRect(h, out var r);
        using var bmp = new D.Bitmap(Math.Max(1, r.R - r.L), Math.Max(1, r.B - r.T));
        using (var g = D.Graphics.FromImage(bmp)) { var hdc = g.GetHdc(); W.PrintWindow(h, hdc, 2); g.ReleaseHdc(hdc); }
        bmp.Save(path, D.Imaging.ImageFormat.Png);
    }
    public static List<List<string>> Csv(string text)
    {
        var rows = new List<List<string>>(); var row = new List<string>(); var cell = new StringBuilder(); bool q = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (q) { if (c == '"') { if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; } else q = false; } else cell.Append(c); }
            else if (c == '"') q = true;
            else if (c == ',') { row.Add(cell.ToString()); cell.Clear(); }
            else if (c == '\n') { row.Add(cell.ToString().TrimEnd('\r')); cell.Clear(); rows.Add(row); row = new List<string>(); }
            else cell.Append(c);
        }
        if (cell.Length > 0 || row.Count > 0) { row.Add(cell.ToString()); rows.Add(row); }
        return rows;
    }
}
