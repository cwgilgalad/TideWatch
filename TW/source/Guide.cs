using System.Text;
using System.Text.RegularExpressions;

namespace Tidewatch;

// The in-app guide's data (since v1.23.0). The chapters themselves are GENERATED into
// GuideContent.cs by docs/guide/make_guide.py from docs/guide/guide.md, the same source the HTML
// app's guide is built from, so the two apps teach the same thing in the same words. This file holds
// only the shapes and the inline-markup reader, and needs no WinForms, so the smoke suite compiles
// it too and checks the content on every build.

public enum BlockKind { Para, Heading, Bullets, Steps, Table, KeyIdea, Caution, Shortcuts }

/// <summary>One block of a chapter. Bullets and Steps hold one item per line; a Table holds one
/// row per line with its cells separated by tabs, the first row being the header.</summary>
public sealed record GuideBlock(BlockKind Kind, string Text);

public sealed record GuideChapter(string Id, string Part, string Title, GuideBlock[] Blocks)
{
    string? _plain;
    /// <summary>The chapter as lower-case plain text, for search.</summary>
    public string Plain => _plain ??= GuideText.Strip(Title + "\n" + string.Join("\n", Blocks.Select(b => b.Text))).ToLowerInvariant();
}

/// <summary>A run of chapter text with its inline style: **bold**, *italic*, `mono`.</summary>
public readonly record struct GuideRun(string Text, bool Bold, bool Italic, bool Mono);

public static class GuideText
{
    static readonly Regex Inline = new(@"\*\*(?<b>.+?)\*\*|`(?<m>[^`]+)`|(?<![\w*])\*(?!\s)(?<i>.+?)(?<!\s)\*(?![\w*])",
                                       RegexOptions.Compiled);

    public static IEnumerable<GuideRun> Runs(string s)
    {
        int at = 0;
        foreach (Match m in Inline.Matches(s))
        {
            if (m.Index > at) yield return new(s[at..m.Index], false, false, false);
            if (m.Groups["b"].Success) yield return new(m.Groups["b"].Value, true, false, false);
            else if (m.Groups["m"].Success) yield return new(m.Groups["m"].Value, false, false, true);
            else yield return new(m.Groups["i"].Value, false, true, false);
            at = m.Index + m.Length;
        }
        if (at < s.Length) yield return new(s[at..], false, false, false);
    }

    public static string Strip(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var r in Runs(s)) sb.Append(r.Text);
        return sb.Replace('\t', ' ').ToString();
    }
}
