<img src="docs/icon/tidewatch.svg" width="96" height="96" align="right" alt="The TideWatch icon: a five-wave count rising over the tide, its fifth wave in magenta">

# TideWatch

By **Varangian Forge**

**TideWatch ranks stocks by momentum and counts their Elliott waves, so you can study both readings
together.** Momentum says how a stock's past year compares with other stocks. The wave count reads
its chart for Elliott impulse structures: waves 1–4 in place and wave 5 still to come, or wave 5
complete. The two are shown side by side, never blended into one score, and TideWatch says so when
they disagree. It is for research and charting, not a way to beat the market.

It comes in two forms with one engine. The Windows engine is a line-by-line port of the web one, and
a test suite holds the two to the same answers across tens of thousands of checks.

| | What it is | Needs |
|---|---|---|
| **TideWatch for Windows** | A native desktop app: one self-contained `Tidewatch.exe` | Windows 10 or 11 (x64). No .NET install. |
| **TideWatch for the web** | One self-contained file, `tidewatch-elliott-scanner.html`, that runs in a browser on a desktop or a phone | Any modern browser |

> **Not investment advice.** Elliott Wave labelling is subjective and prone to hindsight-fitting.
> TideWatch outputs *pattern-fit hypotheses* about wave structure, not predictions. Its fit score
> measures how cleanly price matches an Elliott template; it is not a probability of any outcome.
> A momentum rank says how a stock has done, not where it goes next.
> Treat every result as a starting point for your own analysis, never as a trade instruction.

## Download

Get both files from the [Releases](../../releases) page.

- **Windows:** download `Tidewatch.exe` and run it. There is no installer.
- **Web:** download `tidewatch-elliott-scanner.html` and open it in a browser. It works offline in
  Demo mode.

## What it does

- **Three modes.**
  - *Universe* screens a list of stocks: the Dow 30, a large-cap sample, momentum leaders, penny
    stocks, or your own list.
  - *Watchlist* scans the tickers you name.
  - *Explore* charts one symbol in detail, with the wave count drawn on the candles.
- **Momentum, ranked against the market.** The price change over the past year, leaving out the
  latest month, ranked against the 1,000 most-traded US common stocks at $5 or more, or within the
  scan. It has its own filter and sort, and *Momentum leaders* scans the top fifth of the market. It
  never changes a wave count.
- **A track record on every pattern, good or bad.** Each kind of wave pattern was tested twice: on 40
  US stocks from 2021 to 2026, and on 466 large US stocks from 1990 to 2015 that the engine had never
  seen. The cards show both beside what the market did by itself. In the longer test **no kind of
  pattern showed an edge worth trading**, and the cards say so. Every stock tested had survived, so
  companies that failed are missing. The rules, the tools and the results are in
  [`TW/signal-test`](TW/signal-test).
- **Patterns, not buys and sells.** A count reads as Bullish, Bearish or No setup: the way the pattern
  points in wave theory. The 200-day trend is given as background. The pattern-fit score is shown, and
  it decides nothing.
- **A practitioner's view of each setup.**
  - a thesis stop and the price at which the count is invalid, as separate levels;
  - Fibonacci levels as prices;
  - RSI at wave 3 against wave 5;
  - Elliott's guidelines as well as its rules;
  - the 2–4 trend channel and the runner-up count.
- **Data checks.** It flags a one-day move the size of a split that a source did not adjust for,
  thin trading, halted days and sub-$5 prices. Each can also be filtered.
- **What changed since your last scan.** It marks a symbol whose call or count moved since you last
  scanned it.
- **Live quotes on cards** (opt in), and **CSV export** of any scan.
- **A built-in guide.** Investing 101 with Elliott Wave theory, and how to use every feature, in
  both apps: the **Guide** button (or the `?` key) on the web, **Help ▸ Investing 101 guide**
  (Shift+F1) on Windows. It is education, not financial advice.

## Data sources and your API keys

Demo mode needs nothing: it generates price series locally and works with no network. For real
prices, pick a source and paste your own free API key.

| Source | Free tier |
|---|---|
| Demo | Built in: synthetic, offline, unlimited |
| [Twelve Data](https://twelvedata.com) | 800 requests a day, 8 a minute |
| [Massive](https://massive.com) (formerly Polygon.io) | 5 a minute, no daily cap, end-of-day, two years. Also builds the penny-stock universe and the market list momentum is ranked against. |
| [Financial Modeling Prep](https://financialmodelingprep.com) | 250 a day |
| [Alpha Vantage](https://www.alphavantage.co) | 25 a day, the latest 100 sessions |
| [Finnhub](https://finnhub.io) | History needs a paid plan; quotes are free |

**Your key stays on your machine.** It is sent only to the source it belongs to, and only when you
ask TideWatch for data.

- The Windows app stores keys encrypted with Windows' own data protection (DPAPI) in
  `%APPDATA%\Tidewatch\keys.json`.
- The web app stores them in your browser's local storage, but only if you tick *Remember*.

## Privacy

This program will not transfer any information to other networked systems unless specifically
requested by the user or the person installing or operating it.

- **No telemetry, analytics, crash reporting or update checks.** Nothing is sent at startup.
- **Network requests go only to the data source you select, and to Massive if you have saved a key
  for it.** They are made when you run a scan, load a chart in Explore, run the self-check or turn
  on live quotes. With a saved Massive key, a scan on any source also asks Massive for the lists
  behind the penny-stock and momentum-leaders universes and the market ranking, at most once a day;
  set *Rank against* to *This scan only* and the ranking asks for nothing. A request carries ticker
  symbols or dates and your API key for that source. Demo mode makes none.
- **Everything TideWatch remembers stays on your machine:** settings, keys, scan history, the
  market list, and its count of requests it has spent.
  - Windows: `%APPDATA%\Tidewatch\`.
  - Web: the browser's local storage, under keys starting `tidewatch:`.

## Uninstall

- **Windows:** delete `Tidewatch.exe`, then the folder `%APPDATA%\Tidewatch`, which holds your
  settings, encrypted keys, scan memory and error log.
- **Web:** delete the HTML file. To clear what it remembered, clear the site data for wherever you
  opened it, or remove the local-storage keys that start with `tidewatch:`.

## Build from source

**The Windows app** needs the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
dotnet build TW/source -c Release                    # 0 warnings, 0 errors expected
dotnet run --project TW/smoke -c Release             # the test suites
dotnet publish TW/source -c Release -o TW/publish    # TW/publish/Tidewatch.exe, self-contained
```

The publish settings live in `TW/source/Tidewatch.csproj`: self-contained win-x64 single file.

**The web app** has no build step: `tidewatch-elliott-scanner.html` is both source and deliverable.

**The tests.**

- `TW/smoke` replays fixtures captured from the JavaScript engine against the C# engine, and adds
  oracle-free invariants, a planted-pattern suite with a real oracle, and checks of price
  formatting, data checks, momentum and the provider parsers.
- `TW/ui/launch` opens the Windows app's own windows and runs a Demo scan in them.
- The capture scripts (`TW/smoke/make_*.py`) need Python and Playwright. They drive headless Edge
  on Windows, or Chromium elsewhere (`TIDEWATCH_BROWSER=chromium`).
- A few checks run on a pinned tape of real daily prices: the real-price soak, the engine study,
  and part of the data-check suite. That tape is **not included** (see
  [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)), so those checks say so and skip.
  `python TW/smoke/yahoo_soak.py` without `--cache-only` builds a local tape for your own use.

CI (`.github/workflows/ci.yml`) re-captures every fixture set and fails on any difference, runs the
suites, builds the Windows app with warnings as errors, and runs it once in Demo mode.

## Code signing policy

Windows releases are built from this repository by GitHub Actions
(`.github/workflows/release.yml`), from a tagged commit, and nowhere else.

**Status:** an application to [SignPath Foundation](https://signpath.org)'s free code signing
program for open-source projects is planned. Until it is approved, `Tidewatch.exe` is unsigned and
Windows SmartScreen will warn on first run.

<!-- Once SignPath approves the project, replace the Status paragraph above with this line:
Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).
-->

- **Author and maintainer:** Varangian Forge, which works on GitHub as the account below
- **Committers and reviewers:** [cwgilgalad](https://github.com/cwgilgalad)
- **Approvers:** [cwgilgalad](https://github.com/cwgilgalad)

How signing works:

- Only `Tidewatch.exe` is signed, and only as built by the release workflow from this repository's
  source. No third-party binary is ever signed.
- An approver approves every signing request by hand.
- Every team member uses multi-factor authentication on GitHub and SignPath.

## Licence

TideWatch is made by Varangian Forge and released under the [MIT License](LICENSE), copyright (c) 2026
Varangian Forge. The fonts embedded in the web app are under
the SIL Open Font License 1.1, and the Windows exe bundles the .NET runtime, which is MIT-licensed.
Details are in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

The change history is in [CHANGELOG.md](CHANGELOG.md).
