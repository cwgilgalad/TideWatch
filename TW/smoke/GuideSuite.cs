using System.Text.RegularExpressions;
using Tidewatch;

// ============================================================
// Guide suite (since v1.23.0). The in-app guide is generated from docs/guide/guide.md into both
// apps by docs/guide/make_guide.py. This checks the Windows copy that the build compiles:
//
//  1. Shape: unique ids, no empty chapter or block, every table rectangular.
//  2. Nothing left unconverted: no {TOKEN}, no [[try:]] button, no @web / @win line marker.
//  3. The two apps have the same chapters, in the same order (read from the HTML's GUIDE block).
//  4. The worked example's numbers are what the engine's formulas and the one price formatter
//     give, so the guide cannot teach a target the app would never print.
//  5. What the guide says each kind of setup did is what Engine.Calibration holds, tier included,
//     and it says in words that approaching wave 5 has no measured edge for as long as that is true.
//     A re-measured calibration fails here until the guide's table is brought up to date.
// ============================================================

static class GuideSuite
{
    public static bool Run(string smokeDir)
    {
        var fails = new List<string>();
        var ch = GuideContent.Chapters;

        // 1. shape
        if (ch.Length < 30) fails.Add($"only {ch.Length} chapters");
        foreach (var g in ch.GroupBy(c => c.Id).Where(g => g.Count() > 1)) fails.Add($"id '{g.Key}' is used twice");
        foreach (var c in ch)
        {
            if (!Regex.IsMatch(c.Id, "^[a-z0-9]+$")) fails.Add($"id '{c.Id}' is not lower-case letters and digits");
            if (c.Blocks.Length == 0) fails.Add($"'{c.Id}' has no text");
            foreach (var b in c.Blocks)
            {
                if (b.Kind != BlockKind.Shortcuts && string.IsNullOrWhiteSpace(b.Text)) fails.Add($"'{c.Id}' has an empty {b.Kind}");
                if (b.Kind == BlockKind.Table)
                {
                    var widths = b.Text.Split('\n').Select(r => r.Split('\t').Length).Distinct().ToArray();
                    if (widths.Length != 1 || widths[0] < 2) fails.Add($"'{c.Id}' has a ragged table");
                }
                // 2. nothing unconverted
                if (Regex.IsMatch(b.Text, @"\{[A-Z]+\}|\[\[|(^|\n)@(web|win) ")) fails.Add($"'{c.Id}' has unconverted markup: {b.Text[..Math.Min(60, b.Text.Length)]}");
            }
        }
        if (!ch.Any(c => c.Blocks.Any(b => b.Kind == BlockKind.Shortcuts))) fails.Add("no chapter prints the shortcut table");
        if (!ch.Any(c => c.Blocks.Any(b => b.Text.Contains("Help ▸ Investing 101 guide")))) fails.Add("the guide never says where it lives");

        // 3. same chapters as the HTML app
        string html = Path.GetFullPath(Path.Combine(smokeDir, "..", "..", "tidewatch-elliott-scanner.html"));
        if (File.Exists(html))
        {
            string page = File.ReadAllText(html);
            var m = Regex.Match(page, @"/\* GUIDE:BEGIN \*/(.*?)/\* GUIDE:END \*/", RegexOptions.Singleline);
            if (!m.Success) fails.Add("the HTML app has no GUIDE block");
            else
            {
                var webIds = Regex.Matches(m.Groups[1].Value, "\"id\":\"([a-z0-9]+)\"").Select(x => x.Groups[1].Value).ToArray();
                var winIds = ch.Select(c => c.Id).ToArray();
                if (!webIds.SequenceEqual(winIds))
                    fails.Add($"the apps' chapters differ (web {webIds.Length}, Windows {winIds.Length}); run docs/guide/make_guide.py");
            }
        }
        else Console.WriteLine("  (guide: the HTML app is not beside TW/, so the cross-app chapter check was skipped)");

        // 4. the worked example: wave 1 $50→$60, wave 2 to $55, wave 3 to $72, wave 4 to $67.50, price $69.
        //    Target = wave 4 ± max(w1, 0.618 × w3), as Core.cs builds W5Target for an approaching count.
        double w1 = 10, w3 = 72 - 55, w4end = 67.5, price = 69;
        double target = w4end + Math.Max(w1, 0.618 * w3);
        double rr = (target - price) / (price - w4end);
        var ex = ch.FirstOrDefault(c => c.Id == "invalidation");
        string exText = ex == null ? "" : string.Join("\n", ex.Blocks.Select(b => b.Text));
        foreach (var want in new[] { Fmt.Price(target), Fmt.Price(w4end), Fmt.Price(60), $"{rr:F1} : 1", Fmt.Price(target - price) })
            if (!exText.Contains(want)) fails.Add($"the worked example does not show {want}");

        // 5. the track-record table against the calibration the engine actually uses
        var strength = ch.FirstOrDefault(c => c.Id == "strength");
        var rows = strength == null ? Array.Empty<string[]>()
            : strength.Blocks.Where(b => b.Kind == BlockKind.Table).SelectMany(b => b.Text.Split('\n')).Select(r => r.Split('\t')).ToArray();
        foreach (var (label, key) in new[]
        {
            ("Approaching wave 5, long", "approaching long"), ("Approaching wave 5, short", "approaching short"),
            ("A-B-C pullback, long", "abc long"), ("A-B-C bounce, short", "abc short"),
            ("Wave 2 into 3, long", "wave2 long"), ("Wave 2 into 3, short", "wave2 short"),
            ("After five waves down, long", "complete long"), ("After five waves up, short", "complete short"),
        })
        {
            var ev = Engine.EvidenceFor(key)!;
            string tier = Engine.StrengthFromEvidence(ev);
            var want = new[] { label, Fmt.ToFixed((ev.Rate ?? 0) * 100, 1) + "%", Fmt.ToFixed((ev.Base ?? 0) * 100, 1) + "%", ev.N.ToString(), char.ToUpperInvariant(tier[0]) + tier[1..] };
            var got = rows.FirstOrDefault(r => r[0] == label);
            if (got == null) fails.Add($"the track-record table has no row for '{label}'");
            else if (!got.SequenceEqual(want)) fails.Add($"the track-record table says {string.Join(" · ", got)}; the calibration says {string.Join(" · ", want)}");
        }
        bool noEdge = new[] { "approaching long", "approaching short" }.All(k => Engine.StrengthFromEvidence(Engine.EvidenceFor(k)) == "low");
        foreach (var id in new[] { "impulse", "strength" })
        {
            bool says = ch.Any(c => c.Id == id && c.Blocks.Any(b => b.Kind == BlockKind.Caution && b.Text.Contains("no measured edge")));
            if (says != noEdge) fails.Add($"'{id}' {(says ? "says" : "does not say")} that approaching wave 5 has no measured edge, and the calibration disagrees");
        }

        Console.WriteLine($"Guide: {ch.Length} chapters, {ch.Sum(c => c.Blocks.Length)} blocks, {fails.Count} failures");
        foreach (var f in fails) Console.WriteLine("  " + f);
        return fails.Count == 0;
    }
}
