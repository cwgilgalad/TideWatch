namespace Tidewatch;

// Version bookkeeping for the Windows app. HOW TO TRACK A CHANGE: bump
// <Version> in Tidewatch.csproj (semver) and PREPEND an entry to Changelog. Keep
// the newest entry tagged Current. The HTML app keeps its own changelog; this one
// starts at the desktop port.
public static class AppInfo
{
    /// <summary>The one version number, read off the assembly — whose value comes from
    /// <c>&lt;Version&gt;</c> in Tidewatch.csproj. It used to be a hand-typed const beside a
    /// csproj nobody remembered to bump, so v1.10.0 shipped with the title bar reading v1.10.0
    /// and the exe's own file properties reading 1.9.0.0. A number quoted in two places is a
    /// number that will eventually disagree with itself; there is one place now.</summary>
    public static readonly string AppVersion =
        typeof(AppInfo).Assembly.GetName().Version is { } v ? $"{v.Major}.{v.Minor}.{v.Build}" : "0.0.0";

    /// <summary>Who makes TideWatch, wherever the app says so. The HTML app's APP_AUTHOR, the exe's
    /// Company and LICENSE carry the same name, and the smoke suite fails if one of them differs.</summary>
    public const string Author = "Varangian Forge";

    public record Release(string V, string Date, bool Current, string[] Notes);

    public static readonly Release[] Changelog =
    {
        new("1.26.0", "2026-12-30", true, new[]
        {
            "Strong, Moderate and Low are gone. They said some kinds of setup did better than the market. That came from 40 " +
            "stocks over five years. On 466 large US stocks from 1990 to 2015, which the engine had never seen, none of those " +
            "edges held up.",
            "Every pattern shows both tests. A card gives how often its kind of pattern went the way it points, beside the " +
            "market, for 2021-26 and for 1990-2015, and says what the longer test found. The detail window adds the ranges, " +
            "the number of examples and the limits. Every stock in both tests survived, so companies that failed are missing. " +
            "Cards are 262px tall where they were 196px.",
            "Patterns, not buys and sells. Buy, Sell and Hold now read Bullish, Bearish and No setup, and the explanations " +
            "say what wave theory expects next, not what to do about it.",
            "The 200-day trend, as background. The detail window says whether the last close is above or below its average " +
            "over the last 200 trading days. It changes nothing: patterns that agreed with it were tested too, and showed no edge.",
            "What this does to your settings: the Show strength filter is gone, so patterns you had hidden with it come back. " +
            "The Track record vs market sort is gone, and if it was your choice, the sort goes back to the first one. In the CSV " +
            "the strength column is now pattern, signal keeps its old values, and six columns are added at the end.",
            "No wave count has changed. The guide is rewritten to match, with the full table of both tests.",
        }),
        new("1.25.0", "2026-12-30", false, new[]
        {
            "Momentum, beside the wave count. Tidewatch now ranks stocks by momentum and counts their Elliott waves, so " +
            "you can study both readings together. Momentum is the price change over the past year, leaving out the latest " +
            "month. Every card shows the rank out of 100, with one of five blocks lit for its fifth of the market. The " +
            "detail window shows the year it was measured on, then the wave count, and one line that says so when the two disagree.",
            "There is no combined score, and no wave count has changed. Momentum never feeds the signal, the strength, the " +
            "fit or the count. In our own test on 466 large US companies from 1991 to 2015, the top fifth did 0.22% better " +
            "per 40-day trade after costs, which is small enough to be luck. The guide has the figures.",
            "Ranked against the US market. With a saved Massive key (free), a scan on any source builds a list of the 1,000 " +
            "most-traded US common stocks at $5 or more, once a day. Without one, stocks are ranked within the scan when it " +
            "has 20 or more. Two new settings in the rail choose between them and filter by fifth, on the results already on screen.",
            "Momentum leaders, a new universe: the top fifth of that market list, about 200 stocks, for the wave count to read.",
            "New sort, Momentum rank, four new columns at the end of the CSV, and the same momentum line in Explore. Twelve " +
            "Data scans load 260 days instead of 240, at the same cost, because a year needs 253; the wave count still " +
            "reads the last 240. Result cards are 196px tall where they were 172px.",
            "The old reading called momentum, which compares RSI at waves 3 and 5, is now called RSI, wave 5 against wave 3, " +
            "so the word means one thing. The guide has a new chapter, Momentum: which stocks are leading.",
            "The detail window's Data check called Massive's prices synthetic. They are real and split-adjusted, and it says so now. " +
            "In a narrow detail window, the row of chart buttons wraps instead of being cut off.",
        }),
        new("1.24.0", "2026-12-30", false, new[]
        {
            "Tidewatch has an icon: waves 1 to 4 in cyan, wave 5 still to come in magenta, and the tide under them. " +
            "It is on the exe, on every window's title bar and on the taskbar.",
            "Made by Varangian Forge. The name was only in the exe's file properties and the licence. It is now at the " +
            "foot of the settings rail, in Help > About, at the top of this list and in the guide.",
        }),
        new("1.23.0", "2026-12-29", false, new[]
        {
            "A built-in guide, Help > Investing 101 guide (Shift+F1): Elliott Wave investing from the ground up, and " +
            "every feature of Tidewatch. Thirty-three chapters in four parts: the basics of stocks, orders and risk " +
            "(position sizing, stops, reward-to-risk), Elliott Wave theory (the five-wave impulse, the three rules, the " +
            "guidelines, corrections, Fibonacci, degree, invalidation with a worked example, momentum, and the honest " +
            "limits), a walk through every control and every section of a result, and a worked session, a practice " +
            "plan and a glossary.",
            "It opens beside the app rather than over it, so you can try what a chapter describes while you read. " +
            "Search as you type marks every match; Ctrl+F jumps to the search box, Alt+Left and Alt+Right turn the page.",
            "The guide says plainly what the measurements found, with the figures: approaching wave 5 has no measured edge, " +
            "and the setups that did better were measured on only 40 stocks that all survived.",
            "The same guide is in the HTML app, word for word apart from each app's own labels. Both are built from " +
            "one source, docs/guide/guide.md, and the smoke suite checks the Windows copy on every build.",
        }),
        new("1.22.4", "2026-12-07", false, new[]
        {
            "A card's target price is readable at 125% display scaling, the Windows default on most laptops. " +
            "The card stays the same size while its text grows with the display, and the reward-to-risk ratio " +
            "was drawn over the target's last digit. The stop and the target now step down a size when they " +
            "would not fit beside the ratio. At 100% nothing has changed.",
        }),
        new("1.22.3", "2026-11-26", false, new[]
        {
            "The Explore chart's price axis tells the truth and fits. In linear scale the top and bottom " +
            "gridlines were labelled with the highest high and the lowest low, but they stand 6% of the range " +
            "beyond them, so the top line read a few dollars below where it really was. Every gridline now " +
            "names its own price, as the log scale always did.",

            "The price labels no longer lose their last digit at 125% display scaling and up, or for prices " +
            "from $1,000 up and under a cent. The axis now widens to fit its longest label.",
        }),
        new("1.22.2", "2026-11-26", false, new[]
        {
            "The publisher is now Varangian Forge. The exe's file properties name it as the company and the " +
            "copyright holder, as does the licence. Nothing about how the app works has changed.",
        }),
        new("1.22.1", "2026-11-25", false, new[]
        {
            "Tidewatch is open source, under the MIT License. The licences of what it bundles (the .NET " +
            "runtime) are in THIRD-PARTY-NOTICES.md beside each release.",

            "The exe's file properties now name the product (TideWatch), its version and its licence. " +
            "Nothing about how the app works has changed.",
        }),
        new("1.22.0", "2026-11-24", false, new[]
        {
            "Massive, a fifth data source. Massive (formerly Polygon.io) gives a free key end-of-day prices, " +
            "two years of history, split-adjusted, at 5 requests a minute with no daily cap.",

            "A penny-stock universe: 'Penny stocks · under $5, liquid' is built from one Massive request that " +
            "returns every US-listed stock's day. OTC is excluded, common stock only, a close under $5 and at " +
            "least $250k traded, the 250 most liquid first. It is built at most once a day and kept in penny.json; " +
            "you can scan it on any source.",

            "Live quotes on cards, if you want them: tick 'Live quote on each card' and, after a scan, each match " +
            "fetches its current price from your source, one request per card at the source's own pace. The card " +
            "shows the live price and its change, and the detail view says when it is already past the stop, the " +
            "target or the count's invalidation level. Massive's free plan is end-of-day only, so it has none.",

            "The API key help no longer says keys are 'lightly obfuscated, not encrypted'. That stopped being " +
            "true in v1.17.0, when keys moved under Windows' own data protection.",
        }),
        new("1.21.0", "2026-11-23", false, new[]
        {
            "The CSV export (Ctrl+E) gains a last column, changed_since_last_scan, and the phone app can now " +
            "export the same file with the same columns. Risk to reward and dollar volume in the export now " +
            "round exactly the way the phone app rounds them.",
        }),
        new("1.20.0", "2026-11-23", false, new[]
        {
            "What changed since your last scan. A wave count can change its mind: when one more day of " +
            "prices arrives, about one confirmed turning point in twenty moves, so a count you saw yesterday " +
            "can be gone today, quietly. Each scan now remembers every symbol's call, and the next scan of " +
            "the same symbol compares. A card whose call changed, or whose count was redrawn, wears a violet " +
            "CHANGED badge, its detail view says what it was and what it is now, and the scan line counts them. " +
            "The comparison is per data source and per threshold and depth, so moving a slider starts afresh. " +
            "The memory is scans.json beside your settings; deleting it only forgets.",
        }),
        new("1.19.0", "2026-11-23", false, new[]
        {
            "Explore draws the wave count on the candles. The deepest view showed candles, volume and " +
            "moving averages, and not the one thing the app is for. It now runs the scan's engine, with " +
            "the scan's settings, on the window you loaded: numbered pivots, the path between them and, for " +
            "a fifth wave still to come, its target. A line under the header gives the call and the data " +
            "checks, and Full analysis opens the detail view for exactly this window. A Waves toggle hides " +
            "it; Fit and the first view frame the whole count, not just the latest 120 sessions.",

            "One-day jumps from the data checks are drawn on the Explore chart where they happened, as a " +
            "dashed amber line, so you can see whether the count runs across one.",
        }),
        new("1.18.0", "2026-11-23", false, new[]
        {
            "Data checks: a split the data did not adjust for no longer passes as a wave. Every scanned " +
            "chart is checked for a one-day move of +40% or \u221229%, the size of a split. Alpha Vantage's free " +
            "prices are not adjusted, so a split there shows up as a fake crash or rally that the count is " +
            "built on. Measured on five years of real prices first: it flags 16 of 50,094 real days, all in " +
            "AMC, BBAI and GME, and catches 99.9% of splits planted into them. Flagged charts wear a JUMP " +
            "badge, and the detail view says when, by how much, and what it means for your source.",

            "Liquidity, halts and the penny line. Scans keep each day's volume now. A new filter hides " +
            "charts trading under $250k a day (the median of the last 20 sessions; raise it or turn it off), " +
            "a THIN badge marks the ones you choose to see, and a day with no trades counts as thin too. " +
            "A PENNY badge marks anything under $5. The CSV export carries all of it.",

            "Numbers that land exactly halfway between two printable values now round the way the phone " +
            "app rounds them. A 50% Fibonacci level of $11.125 printed $11.12 here and $11.13 on the phone; " +
            "both print $11.13 now. The new data-check tests found it.",

            "The strength filter's help line still said \"pattern-fit tier\", which stopped being true in " +
            "v1.16.0. It now says what strength is: how this kind of setup has actually done since 2021.",
        }),
        new("1.17.0", "2026-11-20", false, new[]
        {
            "Your API keys are now encrypted with Windows' own data protection, tied to your Windows " +
            "account on this PC. They used to be lightly scrambled the way the phone app does it, which " +
            "kept them from a glance but not from anyone who opened the file. Keys you had already saved " +
            "are moved over the first time they are read.",

            "Prices under a dollar are printed properly. Anything under a cent used to show $0.00: the " +
            "price, the stop, the target and every Fibonacci level. Prices now show four decimals below " +
            "$1 and four significant figures below a cent, exactly as the phone app shows them.",

            "The faint grey used for small print is readable now (4.7 to 1 contrast, up from 2.7), and " +
            "the scan line says what your filters hid, for example '3 hidden by your filters (3 by signal)'.",
        }),
        new("1.16.0", "2026-11-20", false, new[]
        {
            "Strong, Moderate and Low now mean something you can check. They used to come from the " +
            "pattern-fit score, which, walked forward over five years of real prices, predicted nothing. " +
            "Strength now comes from what each kind of setup actually did next: did price move one swing " +
            "your way before one swing against you, and did that beat what the market did by itself?",

            "Every card shows its track record, for example '59.5% vs 54.3%', and the detail view " +
            "explains it in full. Strong means the setup beat the market in 2021-23 and again in 2024-26. " +
            "Approaching-wave-5 setups have no measured edge and are Low. Low is now switched on by default " +
            "and is reset once for everyone. The fit score now reads 'Fit 77', and there is a new sort, " +
            "Track record vs market.",
        }),
        new("1.15.0", "2026-11-20", false, new[]
        {
            "The wave threshold now changes once a month instead of every day. The swing size that " +
            "counts as a turning point is scaled to each stock's own volatility, and that volatility is " +
            "now measured over the last six complete calendar months instead of the whole window. So a " +
            "new day no longer nudges it, and confirmed pivots redraw less often: 2.2% of days down to " +
            "1.5% as history grows, 6.9% down to 6.2% in a rolling 240-day window. Most of what remains " +
            "comes from the window itself starting a day later every day.",
        }),
        new("1.14.1", "2026-11-20", false, new[]
        {
            "Financial Modeling Prep works again for new keys. FMP switched off its old /api/v3 " +
            "address for any key created after 31 August 2025, so FMP had quietly stopped working " +
            "for every new user. Tidewatch now uses FMP's current /stable address: the same " +
            "split-adjusted daily prices, still free at 250 requests a day.",

            "Alpha Vantage no longer fails whenever a date is set. Full history is now a paid " +
            "feature, so every dated request failed on a free key. Tidewatch asks once and, if the " +
            "answer is 'premium only', uses the latest 100 sessions from then on, which is all a " +
            "free key gets. The sources table is checked again for November 2026.",
        }),
        new("1.14.0", "2026-11-20", false, new[]
        {
            "An audit of the engine found five bugs, and all five are fixed here and in the phone " +
            "app. Each was measured on five years of real daily data for 40 stocks before it was " +
            "touched. Each is now a standing check in the test suite, and each of those checks " +
            "failed against the engine as it was.",

            "A setup whose target was already reached is no longer a Buy or Sell. A quarter of all " +
            "'approaching wave 5' setups had price already through the projected wave-5 target, " +
            "while the card still pointed at it as the next move. They now read 'Wave 5 under way " +
            "-- target already reached' and are a Hold.",

            "The chart's first pivot is the real high or low of its swing, not simply the first bar " +
            "of data. One analysis in three had drawn it at the wrong bar, by up to 9.9%.",

            "'Wave 5 complete' always shows the impulse that completed. The wave-5 target can no " +
            "longer break the rule that wave 3 is never the shortest wave. A-B-C and wave-2 calls " +
            "now get their confidence from their own pattern, not from an unrelated five-wave count " +
            "elsewhere in the window.",
        }),
        new("1.13.0", "2026-09-02", false, new[]
        {
            "Off .NET 8, onto .NET 10. This is the one dated job in the project: .NET 8 leaves " +
            "support in November 2026, and Tidewatch ships self-contained, so the runtime lives " +
            "inside the exe rather than on your machine. After that date every copy anyone is " +
            "running carries an unpatched runtime and no Windows Update reaches it. The exe also " +
            "came down from 146 MB to 111 MB and stopped scattering six native DLLs beside " +
            "itself, so copying Tidewatch.exe on its own now actually works.",

            "A menu bar, which the app had never had. File, Scan, View and Help. Six keyboard " +
            "shortcuts already existed and were reachable only by knowing them -- they were typed " +
            "into one method and appeared nowhere else in the app. They are on the menu now, with " +
            "their keys printed beside them, and Help > Keyboard shortcuts prints the lot.",

            "The settings rail can be dragged, and folded away with Ctrl+B. It was pinned at 336 " +
            "pixels, which on a 1366-wide laptop is a quarter of the window given permanently to " +
            "controls that are mostly idle once a scan is set up. Its width and whether you folded " +
            "it are remembered, beside the window size that was already kept. View > Reset the " +
            "layout puts it back.",
        }),

        new("1.12.1", "2026-08-22", false, new[]
        {
            "The grid no longer slides sideways while a scan is running. v1.12.0 re-centred on every " +
            "arriving result, so at 1382 wide the first card sat 340px in and the whole grid jumped to " +
            "169px the moment the second one landed. Results stream in flush left now, exactly as they " +
            "did before, and the row is centred once -- when the scan stops and the count is final.",

            "The card width used to work the centring out was a hardcoded 342. It is measured off a real " +
            "card now. The card is 330x172 today but has been resized twice already -- once for the " +
            "sparkline and once for the risk line -- and a constant there would have gone quietly wrong " +
            "the next time it changes, with nothing to say so.",
        }),

        new("1.12.0", "2026-08-22", false, new[]
        {
            "The results pane stopped hugging the left edge. A FlowLayoutPanel left-aligns, so a scan that " +
            "returned one match left a single 330px card against the left edge of a pane three times that " +
            "wide, with the rest of it empty -- the same fault the HTML app had, reported as \"everything is " +
            "crowded to the left\". The rows are centred now: the grid is padded by half of what the row does " +
            "not use, with the column count capped at the number of cards actually present, so one match " +
            "centres rather than sitting at the left of a notional four-column row. Once a row is genuinely " +
            "full the padding falls to zero and the grid is flush left, where it belongs.",

            "The centring is recomputed on ClientSizeChanged rather than Resize, because a scrollbar appearing " +
            "changes the width the cards have to sit in without changing the panel's size -- which is exactly " +
            "the moment it would otherwise go stale.",

            "The empty state was deliberately left alone, and the reasoning is recorded in FitEmpty. The HTML " +
            "app centres its teaching block to a 640px reading measure; doing the same here means padding a " +
            "Dock=Top Label, and setting Padding on that control collapses its width to the Label default of " +
            "100, so the copy renders as an 85px ribbon of two-word lines. It was tried, instrumented, and " +
            "reverted. The desktop label already wraps at the pane width and reads as a paragraph.",
        }),

        new("1.11.0", "2026-08-13", false, new[]
        {
            "The practitioner layer, carried across from the HTML app, and a synthwave repaint. A count on its " +
            "own is an opinion. Beside one, an Elliott analyst needs four things this app did not give them: " +
            "where the idea stops being true, what it pays if it holds, whether momentum agrees, and what the " +
            "second-best reading was.",

            "Invalidation and targets are a table, and the thesis stop and the rule invalidation are separate " +
            "rows with separate reasons. Conflating those two is how an analyst talks themselves out of a stop: " +
            "one says this particular setup failed, the other says the count itself is illegal past here.",

            "A target that projects at or below zero is withheld with a reason rather than quoted. A fifth wave " +
            "is projected as a distance beyond wave 4, and on a name already most of the way to zero that " +
            "distance exceeds the price — the arithmetic has run out of road, and a floor would be an invented " +
            "target. The stop and the invalidation are real traded prices and are still reported.",

            "Fibonacci is quoted as prices, not ratios. \"Wave 5 = 0.618 × wave 3\" is a fact about the past; " +
            "\"$214.80\" is something you can put an order at. Non-positive projections are dropped, which can " +
            "empty the list — the app says so plainly rather than blaming a missing impulse.",

            "RSI at wave 3 against RSI at wave 5, the oldest confirmation in the practice; Elliott's guidelines " +
            "as filled and hollow dots, kept visibly apart from the three hard rules, because a count that " +
            "misses a guideline is still legal and one that misses a rule is not; the 2–4 trend channel as an " +
            "opt-in chart layer, whose upper rail is a wave-5 target owing nothing to Fibonacci; and the " +
            "runner-up count with how far behind it scored.",

            "Sort by risk / reward. A 90% fit with nothing to gain is worth less than a 55% fit paying four to " +
            "one. Setups with no live levels sort last. The CSV export carries the stop, invalidation, target " +
            "and ratio too — a scan you keep notes from is one you can check yourself against later.",

            "None of it feeds signal, strength, confidence, stage or the rule checks, and none of it touches " +
            "the wave-5 projection the engine produces. That is what keeps the two apps in analytical " +
            "agreement: both fixture sets still pass, unchanged and un-recaptured.",

            "Ampersands are back. Windows reads an \"&\" in a label or a button as a keyboard-shortcut marker, " +
            "so \"Invalidation & targets\" printed as \"Invalidation targets\" and \"Procter & Gamble\" would " +
            "have printed as \"Procter Gamble\" — the character silently disappeared and underlined the letter " +
            "after it. Nothing in this app declares a shortcut that way, so the behaviour was cost with no benefit.",

            "The palette is synthwave now, on trading-desk discipline: violet-black ground, electric cyan and " +
            "magenta on the chrome only, and every number you actually read left at full contrast. Magenta is " +
            "the brand accent and is deliberately never the sell colour, so gain and loss cannot trade places " +
            "in a glance. Result cards are 172px tall where they were 150px, to carry the risk line.",
        }),

        new("1.10.0", "2026-08-01", false, new[]
        {
            "The presentation pass that the HTML app got, carried across. The layout was already the better of " +
            "the two — a control rail beside the results, which is what the web app has now moved to — so the " +
            "structure is untouched and what changed is everything that was competing with it for attention.",

            "The disclaimer is one clickable line instead of a four-sentence wall. It used to run the full width " +
            "of the header, permanently, above the product; the header is 46px where it was 92px. The whole " +
            "notice is one click away and still on every screen — this is a financial tool and the notice is " +
            "not decoration. It simply no longer opens the app.",

            "The help essays are behind a \"? why\" toggle. Every field carried its full explanation permanently — " +
            "the reversal-threshold field alone ran eighty words — so the rail read as documentation with inputs " +
            "embedded in it. The one-line gist stays on screen; the rest opens when you ask for it.",

            "Result cards carry a sparkline. A chart scanner whose cards had no chart made you open every one to " +
            "triage it; each card now draws the last stretch of closes in the signal's colour, from the series " +
            "the result already carried for the detail chart. Cards are 150px tall where they were 128px.",

            "The pattern-fit bar is coloured by fit tier, not by signal. A 45% fit and an 83% fit were both green " +
            "and read as equally trustworthy; strong, moderate and low are three colours now, the same three the " +
            "strength filter chips use.",

            "The empty state teaches instead of instructing. \"Press Scan to analyze\" became what the tool does, " +
            "the three steps, and where to click next.",

            "The theme is untouched: same palette, same two typefaces, same cyan accent.",
        }),

        new("1.9.0", "2026-07-27", false, new[]
        {
            "Both charts now have a time axis. The wave chart and the Explore candle chart drew price with no " +
            "dates along the bottom at all, so you could see the shape of a structure but not when it happened " +
            "without reading the text below it. Dates are now labelled along the bottom of both, switching to " +
            "month-and-year on long views.",

            "Your provider's daily free budget is now tracked across runs and restarts. The request counter used " +
            "to reset every time you pressed Scan, so several passes over a universe in one day could quietly " +
            "blow a free cap (Alpha Vantage's is 25/day) with nothing in the UI saying so. Tidewatch now keeps a " +
            "per-provider tally that persists and rolls over at local midnight, shows \"used today / left\" under " +
            "the data source, warns against what's actually left rather than the headline cap, and stops before " +
            "spending a request the tier won't honour. Click the readout to reset the tally after a plan change. " +
            "It is Tidewatch's own estimate of what it sent, not the provider's official count.",

            "Settings can no longer be lost to a crash or a kill. prefs.json was rewritten in full on every " +
            "keystroke in the watchlist box and written non-atomically, so an interruption mid-write left a " +
            "truncated file that silently reset every setting to defaults. Writes are now debounced and swapped " +
            "into place atomically, keeping the previous good copy as a fallback that is read if the main file is " +
            "ever unreadable. A saved watchlist that no longer contains a usable ticker is also ignored in favour " +
            "of the default, matching what the HTML app has always done.",

            "The window can no longer open bigger than your screen. The default size (1280x820) was taller than a " +
            "1366x768 laptop panel, and a size remembered from a larger external monitor had the same effect, so " +
            "the bottom of the window opened off-screen. The size is now clamped to the working area on startup.",

            "Unhandled errors are caught, logged, and explained instead of killing the app. A scanner left running " +
            "against flaky third-party APIs will eventually hit one; it now shows a readable message, flushes your " +
            "settings, and writes details to errors.log in the Tidewatch folder rather than dying to the Windows " +
            "crash box. Closing the \"Data sources\" window while its self-check was still running also used to " +
            "take the app down with it — the check is now cancelled cleanly.",

            "Provider failures now say what actually went wrong. A revoked key, a plan that no longer includes an " +
            "endpoint, and a spent daily quota all used to surface as the same \"no data\". HTTP status is now " +
            "read and translated (401 rejected key, 403 not in your plan, 429 rate limited, 5xx provider outage), " +
            "with the provider's own message appended. Timeouts and network failures are named as such.",

            "Export your matches to CSV (Ctrl+E, or the button above the results). A scan used to be lost the " +
            "moment you ran the next one.",

            "Keyboard: Enter / F5 / Ctrl+R runs the current mode's scan, Esc stops one in progress, Ctrl+1/2/3 " +
            "switch between Watchlist, Scan a Universe, and Explore. Result cards are reachable by Tab and open " +
            "with Enter, and carry accessible descriptions.",

            "The API key is masked, with a \"Show\" toggle. It sat on screen in plain text before.",

            "The Discover resume cursor is remembered between sessions and advances as the scan progresses, so " +
            "paging a large universe across several sittings (or after closing the app) picks up where it left " +
            "off instead of restarting at zero.",

            "Results grid fixes: cards are now disposed when the grid is cleared (they were abandoned, leaking a " +
            "window handle each, which degrades a long session of repeated scans), incoming results are inserted " +
            "in sorted position instead of rebuilding the whole grid every time (which also reset your scroll " +
            "position mid-scan), and fonts are cached process-wide rather than allocated on every repaint of " +
            "every card. Cards also show the company name and a stage chip.",

            "Smaller fixes: the settings rail no longer opens scrolled to the bottom with the data source and " +
            "watchlist out of sight; the status line no longer draws over the Export button at narrow widths; the " +
            "Explore stat tiles no longer clip when they wrap; results carry the time they were scanned; dates " +
            "sent to providers are formatted invariantly (a non-Gregorian system calendar would have produced " +
            "unusable dates); a truncated Finnhub response can no longer index out of range; and a degenerate " +
            "wave ratio shows \"—\" instead of NaN.",

            "The analysis engine is untouched — both fixture suites pass unchanged, so this release stays in exact " +
            "analytical agreement with HTML app v1.13.0.",
        }),
        new("1.8.0", "2026-07-14", false, new[]
        {
            "Reversal threshold now adapts to each symbol's volatility. A flat 6% threshold detects a different " +
            "degree of wave on a calm utility than on a volatile growth name, so screening a universe at one fixed " +
            "% compared apples to oranges. The threshold you set is now a baseline scaled per symbol by the square " +
            "root of its per-bar volatility relative to a reference, clamped to x0.5-2. Cross-sectional scans are " +
            "now comparable; the Demo set is essentially unchanged (synthetic volatility sits near the reference). " +
            "Ported in step with HTML app v1.12.0; both fixture sets re-captured.",
        }),
        new("1.7.0", "2026-07-14", false, new[]
        {
            "Data-snooping discount on impulse fit. The impulse label is the best-scoring of every 6-pivot window " +
            "in the series, so the more windows that qualify as valid impulses, the more likely the winner is a " +
            "lucky fit than real structure. Pattern-fit now carries a Bonferroni-style discount that grows with the " +
            "number of qualifying windows (each doubling costs 0.05, capped at 0.15; a lone candidate pays nothing). " +
            "Which structures are detected is unchanged — only the fit score is tempered. Ported in step with HTML " +
            "app v1.11.0; both fixture sets re-captured.",
        }),
        new("1.6.0", "2026-07-14", false, new[]
        {
            "Wave-5 \"turn\" now needs a confirmation buffer. An \"approaching wave 5\" setup previously required " +
            "only that price be a hair past the wave-4 pivot — a single-bar tick sufficed. The turn must now clear " +
            "the wave-4 pivot by about a third of a pivot-sized reversal (~2% at the default 6% threshold), so one " +
            "noisy bar no longer flips a setup to actionable. Genuine turns are unaffected; only marginal ones are " +
            "held back. Ported in step with HTML app v1.10.0; both fixture sets re-captured from the JS engine.",
        }),
        new("1.5.0", "2026-07-14", false, new[]
        {
            "Synthetic-data badge on the Explore candle chart. In Demo mode the candles are fabricated — " +
            "open/high/low are modeled from the close series, so the wicks are not real intraday range. That was " +
            "noted only in the caption below the chart; now an amber \"SYNTHETIC DATA\" badge is drawn on the chart " +
            "itself. Live providers return true OHLC and show no badge. Ported in step with HTML app v1.9.0.",
        }),
        new("1.4.0", "2026-07-14", false, new[]
        {
            "Relabeled \"confidence\" as \"pattern fit\" throughout the UI. The 0–95% score measures how cleanly " +
            "price matches an Elliott template — a structural fit score, not a probability of any outcome — and the " +
            "old name overstated it. Cards and the detail badge now read \"NN% fit\", the sort options and strength " +
            "caption say \"pattern fit\", and the disclaimer spells out that it is not a probability. The underlying " +
            "number and all engine math are unchanged (the internal field stays Confidence), so the fixture suite is " +
            "untouched. Ported in step with HTML app v1.8.0.",
        }),
        new("1.3.0", "2026-07-14", false, new[]
        {
            "Repaint guard on signals. A directional call that hinges on the current, still-forming swing " +
            "(the latest zigzag pivot is always unconfirmed) is now flagged \"· unconfirmed\" on the card, " +
            "backed by a new Tentative flag on the analysis. It is set when the same signal computed on confirmed " +
            "pivots only would differ — so a settled read is distinguishable from one that may revise as new bars " +
            "print. Stage detection already used confirmed pivots; this extends the same discipline to the signal. " +
            "Confidence and structure detection are unchanged. Ported in step with HTML app v1.7.0.",
        }),
        new("1.2.0", "2026-07-14", false, new[]
        {
            "Signal strength and confidence can no longer disagree. The Strong/Moderate/Low label is now " +
            "derived purely from the confidence score (a single conviction value), instead of being authored " +
            "separately in the signal logic. Previously a forming wave-2 entry could read \"Moderate\" at 25% " +
            "confidence — below a \"Low\" HOLD at 30%. Those forming-count directional calls now score a moderate " +
            "45%, so the number matches the label. Detection is otherwise unchanged; the fixture suite passes with " +
            "only the 11 forming-count confidences updated 0.25 -> 0.45. Ported in step with HTML app v1.6.0.",
        }),
        new("1.1.0", "2026-07-14", false, new[]
        {
            "Self-check progress bar. The connectivity self-check in \"Data sources & free limits\" now shows a " +
            "step-by-step progress bar (engine → storage → demo → each provider), so the provider round — up to " +
            "~12s per provider — can be watched instead of guessed at. Same bar styling as the scan progress. " +
            "Ported in step with HTML app v1.5.0; the scan progress bars and Explore's text loading status are unchanged.",
        }),
        new("1.0.0", "2026-07-14", false, new[]
        {
            "First release of Tidewatch for Windows — a native desktop port of the single-file HTML app (v1.4.0).",
            "Analysis engine ported bit-for-bit: zigzag pivots, impulse fitting with the three hard Elliott rules, " +
            "A–B–C corrections, approaching-wave-5 detection, Fibonacci confluence, fractal sub-wave recursion, and " +
            "the seeded demo generator. A 40-symbol fixture suite captured from the JavaScript engine verifies the " +
            "port produces identical pivots, stages, signals, and confidence scores.",
            "All three modes carried over: Watchlist, Scan a Universe (Dow 30 / large-cap sample / custom, with " +
            "batching, rate-limit pacing, resume-by-index, and dead-key fast-stop), and Explore a Stock " +
            "(candlesticks, volume, SMA 20/50, log scale, zoom/pan).",
            "Data providers carried over: Demo (offline), Twelve Data, Financial Modeling Prep, Alpha Vantage, " +
            "and Finnhub. Keys are optional to remember, stored per provider in your Windows profile " +
            "(obfuscated, not encrypted), and sent only to the chosen provider.",
            "Detail view with the recursive wave chart: wave labels, sub-waves, wave-5 projection, and fib " +
            "retracement as toggleable layers; fit-pattern / full / zoom / drag-pan navigation.",
            "Connectivity self-check ported: tests the engine, key storage, and each provider with your saved key.",
        }),
    };

    public const string Disclaimer =
        "Not investment advice. Elliott Wave labeling is inherently subjective and prone to hindsight-fitting. " +
        "Tidewatch outputs pattern-fit hypotheses about wave structure, not predictions. The fit score measures how " +
        "cleanly price matches an Elliott template — a structural score, not a probability of any outcome. Every flag " +
        "is a starting point for your own analysis, never a trade instruction.";
}
