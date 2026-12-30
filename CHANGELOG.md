# Changelog — TideWatch

TideWatch is by Varangian Forge. All notable changes to the HTML app and the Windows (C#) app, newest first. Any commit that
changes content or behavior adds an entry here — and bumps the affected app's version — in
the same commit; the HTML app's in-app `CHANGELOG` array and the Windows app's
`AppInfo.Changelog` stay in step with this file. Version bumps are tagged `component-vX.Y.Z`
at the commit that ships them. (Moved out of CLAUDE.md on 2026-07-18 when tracking was
standardized across all of the author's repos.)

---

- **2026-12-30 — No more Strong and Moderate: patterns, with both test records (HTML app v1.30.0,
  Windows app v1.26.0).**

  Asked for on 2026-12-30, after the signal test and the search for better signals. Both are now in
  `TW/signal-test/`.
  - **Why.** The labels came from 40 stocks, 2021–26. The same frozen engine on 466 large US stocks,
    1990–2015 (459,015 samples), confirmed none of the four edges they claimed: A-B-C pullback long
    +0.6 points where +5.2 was claimed, wave 2 into 3 short 0.0 against +6.7, completed impulse long
    −3.9 against +4.0, completed impulse short −1.3 against +7.2. The old rule for Strong is met by
    luck alone in 56% of random draws of 40 stocks and five years.
  - **The labels are gone from both engines,** not hidden: `strength` and `strengthFromEvidence` no
    longer exist. `evidence` stays, as the first record.
  - **Both records on every pattern.** `LONG_RECORD` (JS) and `PatternRecord.Long` (C#) hold the second
    one. Each kind of setup has its own words, because the tests did not end the same way for all ten:
    *No edge found* for seven, *Worse than the market* for a completed five-wave decline, *No edge
    after costs* for wave 2 into 3 long, and *No lasting edge* for the unconfirmed impulse long, whose
    40-day gain shrank to 0.9% (−0.7% to +2.6%) on fresh prices. "Surviving stocks only" stands beside
    them on the card, and the limits in full in the detail view. On a Windows screen scaled to 150%, where
    the longest verdict ran out of room, the card says "Survivors only".
  - **Bullish / Bearish / No setup** on badges, chips, sort, messages and aria labels: the words the
    approved redesign plan already had (`docs/redesign/PLAN.md`, decision 4). The engine's values stay
    BUY / SELL / HOLD, because every fixture is pinned to them. The rationales now say what wave theory
    expects next. "A favorable entry", "favors taking profit" and "the higher-probability path" are gone.
  - **The 200-day trend is a sentence, and nothing else.** No filter, no sort, no colour, no input to
    anything. It includes the last close, as the test did. A source that is not split-adjusted gets no
    reading.
  - **What used the labels.** The *Show strength* filter and its saved ticks: gone, so what they hid
    comes back. The *Track record vs market* sort: gone, because it put the least trustworthy figures
    first; a saved choice of it falls back to *Direction, then pattern fit*. The fit bar kept its three
    colours, which were always about fit. CSV: `strength` became `pattern` in the same place, `signal`
    is unchanged so old and new files line up, and six columns are added at the end (36 now).
  - **No count moved.** The demo and fuzz fixtures re-captured with one difference: the `strength` line
    is gone from each of the 219 cases. Pivots, stage, signal, setup type, fit, position, target and
    rules are byte for byte what they were. The practitioner and momentum fixtures did not change at
    all. Two scan-memory sentences changed their words.
  - **Checks.** `make_record_fixtures.py` and `RecordSuite.cs` are new: the two apps print the same
    figures in the same words, the longer record equals the test's own `panel-a.json`, and no wording
    claims more than its 95% range. `GuideSuite` ties the guide's table to both records and fails if a
    chapter says BUY, SELL or HOLD. The launch check draws every record at 96, 120 and 144 dpi.
  - **The rule from here on** is in CLAUDE.md under *How I like to work*: a new idea passes both rounds
    of `TW/signal-test` before the app may claim anything for it. CI runs the kit's own tests.
  - **Not covered yet:** stocks that were delisted. That run needs a Tiingo key and the author's laptop.
  - **Not yet checked by a person:** the taller Windows cards on a real desktop.

- **2026-12-30 — Momentum beside the wave count (HTML app v1.29.0, Windows app v1.25.0).**

  Asked for on 2026-12-30: build momentum measuring in, and present the program as a package of the
  two methods in a coherent way. A design was shown first and approved the same day.
  - **The sentence that ties it together:** TideWatch ranks stocks by momentum and counts their Elliott
    waves, so you can study both readings together. Momentum says *which stocks*, the count says *where
    one stands*. The header, the README, the guide and the first screen all say it that way.
  - **The measure.** The price change from 252 to 21 trading days ago, so the latest month is left out;
    that month is shown on its own line. It needs 253 closes, and says how many it has when there are
    fewer. Price only, no dividends.
  - **No combined score, and nothing fed to the engine.** `analyze` never sees momentum. All four
    existing fixture sets re-capture byte for byte, which is the proof that no count moved. When a
    leading stock's count points down, or a lagging one's points up, the detail view says the two
    disagree.
  - **The list it is ranked against.** The 1,000 most-traded US common stocks at $5 or more, from
    Massive's grouped daily for three sessions (the latest, 21 before, 252 before): three requests a
    day. Funds are left out using Massive's own ticker list, about six requests, kept 30 days. The
    three sessions are named by an exchange calendar in the engine; a closure nobody planned comes back
    empty and the build steps back a day. Without a Massive key, or with *This scan only*, stocks are
    ranked within the scan, from 20 up. A filter ending on a past date gets the return and no market
    rank. Failing to build the list never stops a scan.
  - **On screen.** A strip on every card (five blocks, one lit, in plain ink so it is never read as a
    signal), a *Momentum* section in the rail, a *Momentum rank* sort, the *Momentum leaders* universe,
    a momentum half above the wave half in the detail view, a line in Explore, and four CSV columns at
    the end. The filter works on the results on screen: the rank depends on the list, so it is read
    when results are drawn, not when a stock is scanned.
  - **Sources.** Twelve Data scans ask for 260 sessions, not 240, at the same one credit; the wave
    engine still reads the last 240. Alpha Vantage's prices are not split-adjusted, so its stocks get
    momentum from the market list or say why there is none. Demo gets a made-up earlier year and a
    made-up market, offline.
  - **One word, one meaning.** The RSI comparison that used to be headed *Momentum* is now *RSI, wave 5
    against wave 3*, in both apps and the guide.
  - **What the evidence says.** The guide's new chapter gives this project's own test: on 466 large US
    companies, 1991 to 2015, the top fifth did +0.22% per 40-day trade after costs (−0.54% to +0.97%),
    better in the first half of those years and worse in the second. That could be luck, and the
    chapter says so. The two methods together are untested, and it says that too. The Strong / Moderate
    / Low labels are untouched.
  - **Checks.** `make_momentum_fixtures.py` and `MomentumSuite.cs` hold the two apps to the same ranks
    and the same words (6,556 checks), and CI re-captures them. `TW/ui/launch` is new: CI now opens the
    Windows app's windows, runs a Demo scan, and checks that every detail view fits at two widths, where
    it used to stop at building. `guide_layout.py` measures the cards and the detail panel too.
  - **Fixed on the way.** The Windows detail view's *Data check* called Massive's prices synthetic.
    In a narrow detail window the row of chart buttons was cut off at the right; it wraps now. The new
    launch check found that one.
  - **Not yet checked by a person:** the Windows cards and detail window on a real desktop, and a live
    build of the market list with a real Massive key.

- **2026-12-30 — An icon, and Varangian Forge named as the author everywhere (HTML app v1.28.0,
  Windows app v1.24.0).**

  Asked for on 2026-12-30: an icon for the program, and Varangian Forge listed as the author
  everywhere in the program and on GitHub, the main page included.
  - **The mark** is what the program looks for: waves 1 to 4 in cyan, wave 5 still to come in magenta,
    and the tide under them, on the app's violet-black ground. It carries its own dark tile, so it
    reads the same on a light and a dark taskbar. Sizes under 40 px have their own heavier cut, and
    16 px is placed on the pixel grid by hand, because the large drawing turns to mush there.
  - **One source.** `docs/icon/make_icon.py` (standard-library Python) draws every copy: the `.ico`
    (nine sizes, 16 to 256), the SVG and PNG, `preview.png`, and the ones inside the HTML app. CI runs
    it with `--check`, comparing pixels.
  - **Windows app.** The exe's icon (Explorer, shortcuts, the taskbar) and every window's title bar.
    CI reads the icon and the company name back off the built exe.
  - **HTML app.** Browser tab and bookmark icons, and one for a phone's home screen, embedded in the
    file (about 50 KB). No new network address.
  - **The name.** Until now it was in `LICENSE`, the exe's file properties and one old release note.
    It is now the last line of the settings rail in both apps, on the *What's new* list, in the guide,
    in **Help ▸ About** on Windows, in the HTML page's details, and in the README, the notices, this
    file and the draft notes a release starts from. The smoke suite fails if the two apps, the exe's
    Company, `LICENSE` or the README stop agreeing on it.
  - **Left alone on purpose.** The font and .NET credits belong to their own authors. The README's
    *Code signing policy* still names the GitHub account in each role, because SignPath asks for the
    people who hold them; the author's name is a line above.
  - **Not yet checked by a person:** the title bar and taskbar on a real Windows desktop, and adding
    the page to a phone's home screen.

- **2026-12-29 — A built-in guide: Investing 101 with Elliott Wave theory, and every feature
  (HTML app v1.27.0, Windows app v1.23.0).**

  Asked for on 2026-12-14: a beginner's guide to investing with Elliott Wave that uses every feature
  of the app, built into both programs as help.
  - **What it covers.** 33 chapters in four parts. *Investing 101:* stocks, orders, long and short,
    diversification; risk first (the drawdown table, the 1% habit, position size, risk / reward,
    expectancy, paper trading); reading a chart. *Elliott Wave:* the big idea and degrees, the
    impulse wave by wave, the three rules as the engine checks them, the guidelines with the
    engine's own tolerances, corrections and how the app names their shape, Fibonacci and the app's
    wave-5 projection, threshold and depth, stops versus rule invalidation with a worked example,
    momentum, and the honest limits. *Using TideWatch:* a screen tour and every control and result
    section. *Putting it together:* a worked session, a practice plan with a pre-trade checklist,
    and a glossary. Every figure the guide quotes (tolerances, thresholds, limits, the signal table)
    was read from the engine and the UI, not from memory.
  - **What it says about the evidence.** The guide gives the calibration's own figures, setup by setup,
    in *Strength and fit*, and says in the first chapter, the impulse chapter, the limits chapter and
    the worked session that **approaching wave 5 has no measured edge** (51.7% against 54.3% long,
    44.3% against 45.7% short). It says as plainly that the better rows were measured on 40 stocks that
    all survived to 2026, in a mostly rising market, with overlapping samples and no trading costs.
  - **One source.** `docs/guide/guide.md`, turned into both apps by `docs/guide/make_guide.py`
    (standard-library Python). `@web` / `@win` lines and a few tokens carry each app's own labels
    ("Universe" / "Scan a Universe" and the like). CI runs the script with `--check`.
  - **HTML app.** A **Guide** pill in the header and the `?` key open a dialog with contents,
    search-as-you-type that marks matches, Previous / Next, and a chapter menu on a phone. Links
    into it from the first screen, the detail panel ("How to read this view"), the Explore tools and
    the Sources section. Three chapters carry a button that does what they describe in Demo mode
    (run a demo scan, open a demo chart, open the Sources section); none of them stops a scan that is
    running. Escape closes only the guide, even over the detail panel. The self-check gains a
    **Guide** row. No new network address.
  - **Windows app.** **Help ▸ Investing 101 guide** (Shift+F1; F1 stays Keyboard shortcuts) opens
    `GuideForm`: a themed contents tree, search with highlighting (Ctrl+F), Previous / Next
    (Alt+Left / Alt+Right), tables laid out in columns where they fit and as short paragraphs where
    they do not. It is modeless, so you can try what a chapter says while you read; one instance is
    kept. Its Keyboard chapter prints the live shortcut table (`ShortcutLines()`, split out of
    `ShowShortcuts`).
  - **Checks.** The smoke suite gains `GuideSuite`: unique ids, no empty or ragged block, nothing
    left unconverted, the same chapters as the HTML app, and the worked example's target, stop,
    invalidation and ratio equal to what the engine's formula and `Fmt.Price` produce (it fails if
    the target is edited to a wrong price). It also holds the guide's track-record table to
    `Engine.Calibration`, tier by tier, so **a re-measured calibration fails the suite until the guide
    is brought up to date**. The HTML side was checked headless in jsdom: 34 checks,
    including a demo scan started from the guide, Escape over the drawer, `?` ignored in a text box,
    and the self-check row.
  - **Measured in a real browser.** `TW/smoke/guide_layout.py` opens the guide in headless Edge or
    Chromium at 1280×900 and 390×844, turns every page, and fails on anything that scrolls sideways,
    leaves the screen or is too small to touch on a phone; it also works the pill, the keys, search,
    the demo button and Escape over the detail panel. CI runs it and keeps its screenshots. The phone
    layout's guide buttons, search box and chapter menu were 34px tall and are now 44px, like the rest
    of the phone controls.
  - **Not yet checked by a person:** the Windows guide window on a desktop (it was compiled, not
    launched).

- **2026-12-07 — A card's target price is readable at 125% display scaling, and the Windows checks
  run themselves (Windows app v1.22.4; the HTML app is unchanged at v1.26.2).**

  Found by the new UI driver, run on a scratch build that draws every font a quarter larger, which
  is what 125% scaling does to this app.
  - **The fault.** A card is a fixed 330×172 pixels and its fonts are in points. At 125%, the
    Windows default on most laptops, the text grows and the card does not, so "R:R 0.9" was drawn
    over the last digit of "target $210.68".
  - **The fix.** The stop and the target step down a size, from 9.5 pt to as little as 6.5 pt,
    until they fit beside the ratio. The ratio keeps its size and the right edge. At 100% the row
    fits at its old size, so nothing there moves.
  - **The HTML app is not affected.** Its card is laid out by CSS.
  - **`TW/ui/ui_checks.cs`** drives the published exe through the handoff's §4a list with UI
    Automation and posted clicks, and screenshots every step. Since its first version it also finds
    and captures an "approaching wave 5" count on Explore, drags the rail grip to both stops,
    checks the saved width and checks View ▸ Reset the layout. It waits for `prefs.json`'s
    debounced write, which lands 900 ms after the last change. It drags in 3 px steps because a
    SplitContainer ignores a move past its limit rather than clamping it. On the v1.22.4 exe it ran
    44 checks with 0 failures, and 44 with 0 failures again on the 125% build. Neither run wrote
    `errors.log`, and the profile came back with matching hashes both times.
  - **Left for later:**
    - at 125%, the rail's field labels cover a few pixels of the top border of the control under
      them;
    - on Demo, the "wave 5 target" label of an approaching Explore count sits on the SYNTHETIC
      DATA badge, as the "0" and "2" labels do.
  - All six C# suites pass (73,050 checks), and the build is clean with warnings as errors.
  - The first public release is now HTML v1.26.2 / Windows v1.22.4. The handoff's tag commands, its
    merge message and the release notes say so.

- **2026-11-26 — The candle chart's price axis names the right prices and fits (HTML app v1.26.2 /
  Windows app v1.22.3).**

  Found while automating the handoff's phone checks (§4c). Two faults in the Explore chart's price
  axis, the same in both apps. Neither touches the engine, so no fixture or calibration count moves.
  - **The labels were wrong in linear scale.** The price range is padded by 6% at each end, and the
    gridlines are spaced across the padded range. But the linear labels were spaced across the
    *unpadded* high and low, so the top line carried the highest high while standing 6% of the
    range above it. On Demo NVDA the top line read $142.79 and stood at about $148.74. The log scale
    already used the padded range. Both scales now read each label off the line it labels.
  - **The labels were clipped.** The right gutter was a 40–54px clamp, fixed whatever it had to
    hold. In the HTML app at 390px, 25 of 30 Explore charts lost a digit, by 6px each. Prices from
    $1,000 up and under a cent were cut at every width. In the Windows app the fonts scale with the
    display and the clamp did not, so 125% scaling and up cut labels the same way.
    - The gutter is now sized to its widest label, with the old clamp as its floor, so a chart that
      fitted before is drawn exactly as before.
    - HTML costs each glyph at a whole pixel, because Edge on Windows rounds IBM Plex Mono's 5.7px
      advance up to 6px. At 0.6em the costing came out 12 problems short in Edge and none in WebKit.
    - Windows measures each label with `MeasureString` in the font it is drawn in.
  - **The HTML self-check has a Charts row (now 11 rows), measured first.** It draws the chart
    offscreen for five prices from $0.0012345 to $612,345, at 300, 390 and 920px, linear and log.
    Every label must sit inside the chart, and the top and bottom labels must lie beyond the
    highest high and lowest low. On the old code it reported 35 problems in Edge and WebKit. On the
    new code it reports none.
  - **Measured after the fix:** 0 clipped labels across 30 Explore charts and every detail chart at
    390, 768 and 1280px, where there had been 25 at 390. All six C# suites pass (73,050 checks), and
    the build is clean.
  - **Left for later:**
    - a wave-0 marker half cut by the plot's clip;
    - the "5" label cut at the top of a detail chart;
    - the 0.0% Fibonacci tag touching the "5" on a phone;
    - `aria-hidden` not reset when the detail closes;
    - touch targets that pass WCAG 2.2 AA (24px) but are under Apple's 44pt.
  - The first public release is now HTML v1.26.2 / Windows v1.22.3. The handoff's tag commands, its
    merge message and the release notes say so.

- **2026-11-26 — The publisher is Varangian Forge, and no personal name is left in the repository
  (Windows app v1.22.2; the HTML app is unchanged at v1.26.1).**

  You asked for the publisher name to be Varangian Forge and for your real name to be removed from
  the app and the repository.
  - **The name.** `LICENSE` reads "Copyright (c) 2026 Varangian Forge". The exe's file properties
    give Varangian Forge as the company (it was "TideWatch") and as the copyright holder. The HTML
    app named no copyright holder, so it does not change. Nothing reads these fields at run time,
    so nothing about how either app works has changed.
  - **Commits.** This repository's own git identity is now Varangian Forge with the GitHub no-reply
    address, and the public repository's first commit is made under the same identity. The older
    commits here keep their author, because `main`'s history is never rewritten. They stay in the
    private archive and are never published.
  - **Two old paths.** The 2026-07-14 entries below quoted a retired machine's user folder. It now
    reads `C:\Users\<old account>\`. The export's word list had not known about it.
  - **The export proves more (`docs/make_public_repo.py`, archive only).**
    - The names to keep out are no longer typed into the script. It reads them at run time: every
      author or committer name in the history that went with a private email, and this machine's
      user folder. The repository no longer has to hold a name in order to check for it.
    - A fifth proof stops on any `X:\Users\<someone>` path in a published file. This is the check
      that would have caught the two old paths.
    - The export refuses a commit name that appears in the private history.
  - `CLAUDE.md` gains a fourth open-source rule: Varangian Forge is the publisher, and no personal
    name goes in a tracked file. The handoff's §10 item 1 is decided, and its tag commands, release
    notes and redesign plan now name Windows v1.22.2 as the first public release.

- **2026-11-25 — TideWatch is open source: MIT, notices, a release workflow ready for free code
  signing, and a tested export to a fresh public repository (HTML app v1.26.1 / Windows app
  v1.22.1).**

  You asked to make TideWatch public so that the Windows app can be signed for free as an
  open-source program. You chose:
  - the MIT License;
  - a **fresh public repository** whose history starts with one commit, so the author email on this
    repository's commits and the pinned Yahoo tape in its history are never published;
  - real-tape checks that skip where the tape is absent;
  - scrubbing the mentions of other projects and folders.

  The cloud session cannot create a repository or change visibility, so it prepared everything and
  wrote the steps (`docs/LAPTOP-HANDOFF.md`, sections 6 and 7).
  - **What a public, signable repository needs.**
    - `LICENSE` (MIT).
    - `THIRD-PARTY-NOTICES.md`: the HTML app's two embedded fonts, under the SIL Open Font
      License, reproduced in full; the .NET runtime bundled in the exe; and the data the repository
      does and does not carry.
    - A `README.md` with the three sections SignPath Foundation's terms ask for: a code signing
      policy with team roles, the privacy statement, and uninstall steps.
    - The privacy statement was checked against the code first: both apps reach the network only
      through their provider code, and only from something the user does. Nothing runs at startup.
  - **`.github/workflows/release.yml`.** A `tidewatch-win-v*` tag:
    - builds the exe on GitHub Actions and runs the suites;
    - checks the exe's version against the tag;
    - signs the exe through `signpath/github-action-submit-signing-request@v3`, once the repository
      has `SIGNPATH_ORGANIZATION_ID` and `SIGNPATH_API_TOKEN`; until then it stays unsigned;
    - attaches it, with the HTML app, `LICENSE` and the notices, to a draft release.
  - **The pinned tape is optional.**
    - `TapeSuite` skips its planted-split oracle when the tape is absent, and says so in words
      instead of reporting a 0% recall.
    - CI skips the soak and the calibration check with a notice.
    - `.gitignore` keeps a local copy out of the public repository. In this repository it stays
      tracked, because an ignore rule does not untrack a tracked file.
  - **`docs/make_public_repo.py`** builds the public repository's first commit from a ref of this
    one. It leaves out the tape and the handoff-only notes, and commits under the GitHub no-reply
    address. It then proves four things:
    - every file is byte-identical to the source;
    - nothing excluded got in;
    - no email from this repository's history is in any file;
    - none of the scrubbed words is in any file.

    It never pushes.
  - **Scrubbed**, in `CLAUDE.md`, this file, a git-hook comment and three C# comments: the names of
    the author's other projects, a local-only repository, the folder paths, and the phone and Drive
    workflow. CLAUDE.md's shared-conventions section now differs slightly from the other repos'
    copies.
  - **The redesign plan** moved from the handoff to `docs/redesign/PLAN.md`, so that it is published
    with the code it is for.
  - **The exe's file properties** name the product (TideWatch), its version and its licence, which
    SignPath's metadata rules read. The HTML file credits its fonts at the top.
  - Removed `liq_390.png`, a test screenshot committed by mistake in v1.26.0.

  Verified in the cloud:
  - Windows builds 0/0 with warnings as errors.
  - This repository: all six suites, **73,070 checks, 0 failures**, unchanged.
  - The exported public tree: **50,329 checks, 0 failures**, with the real-tape part skipped.
  - All four fixture sets re-capture byte-identical.
  - The export was run end to end against a stand-in remote.
  - Both workflow files parse.

  Not verifiable there: `release.yml` (it first runs on the public repository) and SignPath (it
  needs your application).

- **2026-11-24 — Massive, a penny-stock universe, and live quotes on cards (HTML app v1.26.0 /
  Windows app v1.22.0).**

  You asked for all three: a free Massive key, an option for live quotes, and the Graphite redesign
  (which follows separately).
  - **Massive (formerly Polygon.io) as a fifth provider.**
    - Daily bars from `/v2/aggs/ticker/{T}/range/1/day/{from}/{to}`, split-adjusted, with the key as
      `apiKey`.
    - The free Stocks Basic plan is end-of-day, two years and 5 requests a minute, so pacing is
      12.5 s. An unranged pull asks for about 400 days, and a ranged one never reaches past two
      years.
    - Checked against the live host without a key: CORS echoes any origin, `null` included (a page
      opened from disk), and errors read `{"status":"ERROR","error":"API Key was not provided"}`.
      Response shapes come from Massive's own docs.
  - **The penny-stock universe** comes from `/v2/aggs/grouped/locale/us/market/stocks/{date}`, which
    returns every US-listed stock's session in one request.
    - Kept: common-stock tickers (one to five capitals, not a five-letter warrant, unit or right),
      OTC excluded, a close under $5, at least $250k traded, the top 250 by dollar volume, ties by
      ticker.
    - Built at most once a day (localStorage `tidewatch:penny`, Windows `penny.json`). It steps back
      over weekends, because the free plan publishes a session after midnight ET. The scan itself
      runs on whatever source is chosen.
  - **Live quotes on cards**, opt in under Data source.
    - After a scan, one request per match at the source's pace, charged to the daily ledger.
    - Parsers for Twelve Data `/quote`, FMP `/stable/quote`, Alpha Vantage `GLOBAL_QUOTE` and
      Finnhub `/quote`. The Twelve Data and Alpha Vantage shapes are real replies to their published
      demo keys. Demo gives a labelled synthetic quote; Massive's free plan has no live quote.
    - `quoteRead` in the JS engine and `LiveQuote.Read` in `Core.cs` say when the live price is past
      the invalidation level (tested first, the gravest news), the stop, or the target.
    - The CSV gains `live_price` and `live_vs_levels` at the end.
  - **Tests.** The data-check capture now records 71 provider replies (quotes, Massive bars, penny
    lists, the URL window, demo quotes, quote reads), and `TapeSuite.cs` replays them against the C#
    parsers: successes exactly, failures with the same words. `Smoke.csproj` now compiles
    `Providers.cs` and `AppInfo.cs` beside `Core.cs` for that. In the browser, a mocked run covers
    the whole path: a Massive scan, the penny universe built over a faked non-session day, and quotes
    after a scan. That test caught one bug before it shipped: the penny build ran before the scan was
    busy, so a stale Stop could have skipped it.
  - **Fixed:** the Windows key help still said keys were "lightly obfuscated, not encrypted", untrue
    since DPAPI in v1.17.0. `FirstMsg` no longer throws on a JSON array.

  C# suites: 73,070 checks, 0 failures. Engine fixtures unchanged, the HTML layout measured identical
  at 1280×900 and 390×844, Windows builds 0/0. The live check with a real Massive key is in the
  laptop handoff.

- **2026-11-23 — The HTML app exports CSV, and both exports gain a column (HTML app v1.25.0 /
  Windows app v1.21.0).**

  CLAUDE.md's open thread: "CSV export exists on the Windows app only". The HTML app now has
  **Export these matches as CSV** under the results.
  - **Same file.** The columns and their order match the Windows Ctrl+E export, and the matches come
    in the order the grid shows them (`sortedResults`, now shared with `renderGrid`). CRLF line
    endings and a byte-order mark, so Excel reads it as UTF-8. On an iPhone, Safari should offer to
    download it into Files; that is a laptop-handoff check, untested here.
  - **Both exports gain `changed_since_last_scan`**, at the end, so every existing column keeps its
    place. The Windows export's risk to reward and dollar volume now go through `Fmt.ToFixed` and
    away-from-zero rounding, so the two files agree digit for digit.
  - **Placement was measured, not guessed.** The first try put the button in the bar above the
    results. At 1280 that pushed the first card down 36px, and at 390 it scrolled the page sideways.
    Under the results, the top layout is identical to before at both widths. The button is reachable
    above the phone's fixed Scan bar, and it is hidden while there is nothing to export or in Explore.

  Verified: a real download in headless Chromium has 24 columns and 7 rows in the on-screen order,
  every row the same width. The Windows app builds 0/0.

- **2026-11-23 — What changed since your last scan (HTML app v1.24.0 / Windows app v1.20.0).**

  The repaint finding (`engine_study.py` section 4): under a rolling window, 5–6% of confirmed
  pivots still move when one more bar arrives. v1.19.0's monthly threshold could not end it, because
  the window's start moves every day. The audit's remedy was to tell the user when it happened.
  - **`scanRecord` / `scanDelta` (JS engine) and `ScanMemory` (`Core.cs`).** A record is the call
    (stage, signal, wave position) and the count's identity: its pivots **by date**, because a
    rolling window shifts every index daily. Undated series fall back to "k bars before the end".
    The delta is either *call* ("was … · BUY, now … · HOLD") or *redrawn* (same call, but the
    pivots moved). Like the data checks, it never feeds the analysis.
  - **The memory.**
    - HTML: localStorage `tidewatch:last`. Windows: `%APPDATA%\Tidewatch\scans.json`, written
      atomically with a `.bak`, like the other files.
    - Keyed by source, threshold, depth and symbol, so moving a slider or switching provider starts
      a fresh comparison instead of flagging every card. Capped at the newest 2,000.
    - Every analyzed symbol is recorded, hidden ones too, so a card that becomes visible later still
      has something to compare against.
  - **On screen.** A violet *Changed* badge; violet because the palette uses it for facts about the
    count. A line under the detail view's badge: "Since your scan of 2026-11-20: was …, now …". The
    scan line adds "· N changed since your last scan".
  - **Tests.** The data-check capture gains the scan memory: records from eight demo symbols run
    through the real `analyze`, dated and undated, and deltas on every branch, words included.
    `TapeSuite.cs` replays them: 24,749 checks. In the browser:
    - a first scan and an identical re-scan flag nothing;
    - a doctored memory flags exactly the doctored visible card, with the right words;
    - a different threshold starts afresh.

  C# suites: 72,960 checks, 0 failures. The engine fixtures re-capture unchanged, the soak passes,
  and the calibration is CURRENT. The Windows app builds 0/0 with warnings as errors.

- **2026-11-23 — Subdivision measured, and not adopted (study tool and docs only; no app
  change).**

  The audit's open engine recommendation was to require that waves subdivide: waves 1, 3 and 5 into
  five, waves 2 and 4 into three. The aim was "structure noise cannot fake". `engine_study.py`
  gains a section 6 that measures it. Each wave of every labeled setup is re-read at the engine's
  next degree (0.45× the threshold, the factor `subdivide` uses), on the pinned tape and on the
  zero-drift walks of section 1:
  - **A textbook 5-3-5-3-5: 0.4% of real setups, 0.0% of noise.** At 0.382×, 0.3× and 0.2×, too,
    it stays near zero in both.
  - **A wave 3 in five or more: 56.6% against 52.0%.** Mean internal legs per wave are about the
    same on real tape and noise; complete impulses on noise have *more*.
  - **Calls whose wave 3 subdivides moved the right way first 51.4% of the time; the rest 55.9%.**

  At this resolution, on daily closes, subdivision does not tell structure from noise and does not
  improve outcomes, so the engine does not require it. Larger-degree context is still open. The
  calibration still reads CURRENT.

- **2026-11-23 — Explore draws the wave count on the candles, and the HTML charts get a
  readout (HTML app v1.23.0 / Windows app v1.19.0).**

  Roadmap item 14.

  - **The count on the Explore window.** Explore showed candles, volume and moving averages, and not
    the one thing the app is for. It now runs `analyze`, with the rail's threshold and depth, on the
    loaded window, then draws the display structure on the candles:
    - the path joins closes, because the engine counts closes;
    - a label sits above a high's wick or below a low's, and flips when that side would leave the
      plot;
    - for an approaching fifth wave, a dashed wave 5 so far and the target line. The target joins
      the price range when today is in view, as on the detail chart.

    The window is Explore's (about a year by default), not a card's 240 sessions, so the count can
    differ from the card's for the same symbol. The note under the chart says so.
  - **A call line and a way in.** Under the header: the signal badge, the wave position and its
    date, the data-check flags, and **Full analysis**. That opens the usual detail view for exactly
    the window on screen; in HTML it gets the analyzed range as well. A **Waves** toggle hides the
    overlay.
  - **Framing.** The first view and **Fit** cover the latest ~120 sessions, widened to take in the
    whole count. Before, a count that ended in June sat off the left edge of a window that started in
    July, and the demo NVDA chart showed no labels at all. `exFrame` (JS) and `FitRecent` (C#) do the
    same arithmetic.
  - **Jumps on the chart.** The data checks' one-day jumps are drawn at their own bar: a dashed amber
    line with its size.
  - **The HTML readout.** CLAUDE.md said a hover readout needed "a different approach", because the
    charts are SVG strings rebuilt on every zoom and pan. That approach: the readout lives outside the
    SVG, as a dashed line and a chip positioned over the chart's wrap and re-attached after each
    render. Each chart leaves its geometry in `geom` as it draws, and the pointer maps back to a bar
    through it.
    - A mouse shows it on hover. A finger shows it on a tap that ends where it began, so dragging
      still pans.
    - Explore reads open, high, low, close, change and volume, like the Windows chip. The detail
      chart reads the close and the change, and names the wave when the bar is a pivot.
    - The chip sits opposite the pointer, below the synthetic-data badge.

  No engine change: `analyze` and `tapeCheck` are untouched, the four fixture sets re-capture byte for
  byte, and the calibration is CURRENT. Verified in headless Chromium at 1280×900 (mouse) and 390×844
  (touch): labels 0–5 drawn on the demo NVDA chart, both readouts, the toggle, and Full analysis
  opening the drawer with the analyzed range. No console errors and no sideways scroll. The Windows
  side builds 0/0; its paint code cannot run on Linux, so the laptop handoff has the visual check.

- **2026-11-23 — Data checks: split-sized jumps, liquidity, halts and the penny line, in both apps,
  and C# now rounds the way JavaScript does (HTML app v1.22.0 / Windows app v1.18.0).**

  Penny-stock phase 2 from the audit (§7), and roadmap item 13.

  - **`tapeCheck` (JS engine) and `Tape.Check` (`Core.cs`) report facts about the data, never inputs to
    the count.** `analyze` does not read them, so no engine fixture moved: all three sets re-captured
    byte for byte, and `engine_study.py --check` still reads the calibration as CURRENT. What they
    report:
    - one-day jumps of ×1.4 either way, each with the standard split that would explain it;
    - the median dollar volume of the last 20 sessions;
    - zero-volume days, which are usually halts;
    - the $5 penny line.
  - **The jump rule was measured before it was written.** On the pinned tape (40 symbols, 50,094 day
    pairs, split-adjusted), ×1.4 flags 16 days, all in AMC, BBAI and GME. ×1.3 would have flagged 37
    across nine names, including ordinary earnings gaps in META and INTC. Splits were then planted
    back into the same prices, unadjusted, at every standard ratio from 3:2 to 1:50:
    - ×1.4 catches 99.9% of them;
    - it still catches 97.6% when the split day also falls 30%, the usual shape of a distressed
      reverse split. Only 1:2 reverse splits slip through.
  - **It flags and never "fixes".** A halving is a 2-for-1 split or a halving, and only the source
    knows which. The badge says *Jump*. The detail view's words depend on the source: Alpha Vantage
    does not adjust for splits, so there the count may be built on one; the other sources do adjust,
    so there it is most likely a real move. A line above the chart says so as well, because the
    section itself sits below the fold.
  - **Volume is kept on every scan path.** `v` in JS and `SeriesPoint.V` in C#, NaN when a source
    sends none. That covers Twelve Data (single and batch), FMP, Alpha Vantage and Finnhub. The
    demo's volume is the Explore tab's synthetic volume, so the two tabs agree.
  - **Two filters and three badges.**
    - Liquidity: default $250k a day, adjustable or off. A source with no volume is never hidden.
    - Hide charts with a one-day jump: default off.
    - Badges: *Jump* and *Thin* in amber, *Penny* muted.
    - The CSV export gains five columns, at the end so every existing column keeps its place.
  - **One filter chain.** The watchlist and the universe scan carried two copies of the filters.
    They now share `filterMiss` / `FilterMiss`, which applies the filters in the old order, appends
    the new ones, and attributes each hidden result to the first filter that dropped it. Demo scans
    are unchanged: 7 and 18 matches, same hidden counts.
  - **Tests.**
    - `make_tape_fixtures.py` captures 91 edge cases from the JS into `tape_fixtures.json`: exact
      thresholds, a hair either side, halts, invalid volumes, the median's odd and even branches,
      one-bar series, sub-cent prices. It also captures the words.
    - `TapeSuite.cs` replays them exactly and plants 7,600 splits into the real tape. Each must be
      flagged at exactly its bar whenever the rule says so, must not raise a flag anywhere else, and
      must be named correctly when the split day's own move is small. It also pins the 16.
    - The soak runs the same planted pass in JS.
    - The self-check in both apps gains a *Data checks* row, which plants a split and finds it.
  - **A parity bug the new word check found, and fixed.** .NET's `"F"` format rounds an exact binary
    tie to even, while JavaScript's `toFixed` rounds it up. So $84.25M printed "$84.2M" in C# and
    "$84.3M" in JS. The same was true of every price: a 50% Fibonacci level of $11.125 printed $11.12
    on Windows and $11.13 on the phone. .NET's custom formats are no fix: `"0.0"` rounds a 15-digit
    approximation, so 9.995 (really 9.99499…) becomes "10.00" where JS prints "9.99".
    `Fmt.ToFixed` is `toFixed` exactly; it finds ties with BigInteger arithmetic on the double's
    bits. `Fmt.Num`, the data-check words, and the card and detail percentages and ratios now use
    it. Five tie cases were added to the format check; on the old formatter they fail.
  - **Windows:** the strength filter's help line still said "Pattern-fit tier of the hypothesis",
    which stopped being true in v1.16.0. It now matches the HTML app.

  C# suites: **72,910 checks** across six suites (the new tape suite is 24,699 of them). Soak PASS,
  calibration CURRENT. HTML verified at 1280×900 and 390×844 with no console errors and no sideways
  scroll. Windows builds 0/0 with warnings as errors; launching it is in `docs/LAPTOP-HANDOFF.md`.

- **2026-11-20 — The roadmap's "now" list: penny-safe prices, readable small print, visible
  filters, DPAPI keys, and CI (HTML app v1.21.0 / Windows app v1.17.0).**

  - **One price formatter per app** (`fmtNum`/`fmtPrice` in the JS engine, `Fmt` in `Core.cs`):
    - $1 and up: two decimals;
    - below $1: four, the step sub-dollar US quotes move in;
    - below a cent: four significant figures.

    Every price site now goes through it: 15 in the HTML app and about 30 in C#. That covers card
    prices, stops and targets, Fibonacci levels, chart axes, the crosshair, the OHLC readout,
    Explore tiles, the rationale text and the CSV export. Before this, the same BBAI chart at
    1/1000th of its price got an identical analysis and printed "$0.00" for all of it. **Pinned
    two ways.** `Smoke.cs` checks that C# prints 15 prices exactly as the JS printed them, sub-cent
    and negative values included. The soak now adds a penny-scaled slice of every tape, and its
    render probe fails on "$0.00" for a positive price. Run against the previous commit, that probe
    failed on the first slices (AMC, NIO, BBAI). This is penny-stock phase 1 from the audit.
  - **Contrast.** `--faint` / `Theme.Faint` went from #5d5285 (2.67:1 on a card) to **#857aa9
    (4.74:1 on a card, 5.13:1 on the ground)**. The palette rule reserved it for axis furniture,
    but it was carrying stops and targets, dates, help text and section hints. Raising the token
    fixes every one of those at once, and it stays dimmer than `--muted` (5.82:1).
  - **The scan says what the filters hid**: "10 scanned · 7 matches · 3 hidden by your filters
    (3 by signal)". Each hidden result counts once, against the first filter that dropped it.
    Same rule and wording in both apps.
  - **Chart edges** (HTML). The first and last time-axis labels anchor inward instead of hanging
    off ("ar 2026", "Nov 202"). A wave label whose natural side would leave the plot flips to the
    other side. A browser check finds no text crossing the chart edge at 1280 or 390 wide. The C#
    axis already clamped its labels.
  - **API keys under DPAPI** (Windows): `ProtectedData`, CurrentUser scope, with an app-specific
    entropy. The old XOR obfuscation stopped a glance, not a reader. Entries saved before are
    decoded the old way once and re-saved under DPAPI, so nobody re-enters a key. A key copied to
    another account or machine reads as "no key" rather than crashing. Untested here, because DPAPI
    is Windows-only: the in-app self-check's "Saved-key storage" row exercises it.
  - **CI** (`.github/workflows/ci.yml`). It runs on pushes to `main` and on pull requests, never on
    a timer and never on a session branch.
    - Linux job: re-captures all three fixture sets and fails if they differ from what is committed
      (the "changed the JS, forgot to re-capture" trap). It also runs every C# suite, the soak, and
      `engine_study.py --check`, which fails when the calibration table is stale.
    - Windows job: builds with warnings as errors.
  - **`TIDEWATCH_BROWSER=chromium`** (and `TIDEWATCH_CHROMIUM=<path>`) switches every Python tool
    from headless Edge to Chromium. It replaces the shim this session used, and it is what CI uses.
    On the laptop nothing changes: Edge is still the default.

  C# suites: 48,206 checks (now including Format). Soak PASS with the penny slices. HTML verified
  at desktop and phone, no console errors. Windows app builds 0/0 with warnings as errors.

- **2026-11-20 — Strength is the measured track record of the setup type, not the fit (HTML app
  v1.20.0 / Windows app v1.16.0).**

  **Why.** `confidence`, a hand-blended pattern-fit score, used to decide Strong / Moderate / Low.
  Walked forward, it predicted nothing. With a log-symmetric barrier test (did price move one swing
  threshold the right way before one swing against, within 40 bars?), short calls with fit ≥ 0.65
  were the **worst** group (42.2%) and fit bands showed no order at all. So the tier now comes from
  what each kind of setup actually did next, against what the market did by itself. Price went one
  swing up before one swing down 54.3% of the time, so a long call has to beat 54.3% and a short
  call 45.7%, not 50%.

  **The rule** (`strengthFromEvidence` / `StrengthFromEvidence`):
  - **strong**: the 95% Wilson lower bound beats the base, on at least 200 samples, **and** the
    type beat the market in each half of the history on its own (before 2024 and from 2024);
  - **moderate**: the rate beats the base, on at least 100 samples;
  - **low**: anything else.

  The each-half condition was added after an out-of-sample check, and it matters. Completed
  five-wave reversals beat the market handsomely from 2024 (longs 64.1% against 54.4%, shorts
  56.6% against 45.6%) and **lost to it before 2024** (43.5% and 37.3%). Without the condition
  they would have been Strong on the strength of one regime.

  | setup type | n | right way first | market | before 2024 · from 2024 | tier |
  |---|---|---|---|---|---|
  | A-B-C pullback, long | 647 | 59.5% | 54.3% | 59.4% · 59.6% | **strong** |
  | wave 2 → 3, short | 525 | 52.4% | 45.7% | 50.5% · 53.7% | **strong** |
  | completed impulse, long | 329 | 58.4% | 54.3% | 43.5% · 64.1% | moderate |
  | completed impulse, short | 263 | 52.9% | 45.7% | 37.3% · 56.6% | moderate |
  | approaching wave 5, long | 294 | 51.7% | 54.3% | 51.9% · 51.7% | low |
  | approaching wave 5, short | 115 | 44.3% | 45.7% | 43.8% · 44.8% | low |
  | wave 2 → 3, long · A-B-C, short · unconfirmed impulses | | at or below the market | | | low |

  **The honest headline is the approaching-wave-5 rows.** They are the app's namesake setup, and
  they have no measured edge in either direction. That is also where the audit's recommended
  "demote bearish approaching setups" ended up: they are Low, and so are the bullish ones. **Low
  is now checked by default in both apps**, and strength chips saved under the old meaning are
  reset once (`strv` in localStorage, `StrV` in prefs.json), so nobody's headline setups are hidden
  by a choice made about something else.

  **Measured, never tuned.** `CALIBRATION` (JS) and `Engine.Calibration` (C#) hold raw counts per
  half. `py TW/smoke/engine_study.py --calibrate` measures them and prints both blocks to paste,
  and every study run reports whether the embedded table is CURRENT or STALE. Re-run it after any
  engine change, because the counts describe the engine that produced them. Each analysis carries
  `evidence` / `Evidence` (`setup, n, rate, base, lo, hi, held`).

  **What changed on screen.**
  - Cards show "Track record 59.5% · market 54.3%" (HTML) or "59.5% vs 54.3%" (Windows, on the
    badge row).
  - The detail view gains a *Track record* section with the range, the count and the verdict.
  - The fit now reads "Fit 77", not "77% fit", and its bar is coloured by fit level.
  - A new sort, *Track record vs market*.

  **Tested.** The C# fuzz invariants and the soak re-derive the setup type from the card text and
  the tier from the evidence numbers independently, rather than calling the engine's rule. They
  also check that evidence is present exactly when there is a call and that the interval brackets
  the rate. Fixtures now record `evidenceSetup`. C# suites: **48,191 checks**. Soak PASS.
  Calibration CURRENT. Robustness to a ±10% threshold change was also measured, and **rejected**
  as a filter: robust counts were only slightly more common on real tape than on random walks
  (37.5% against 31.7%) and their outcomes were not consistently better.

  **Caveats, printed by the study every run.** The data is 40 survivor stocks, mostly one rising
  market, with overlapping samples. The tiers are calibrated on this same tape, so treat them as a
  measured guide, and re-measure on survivorship-free data (Massive grouped-daily) when there is a
  key to do it with.

- **2026-11-20 — The wave threshold moves monthly, not daily, and dates finally have a
  cross-engine check (HTML app v1.19.0 / Windows app v1.15.0).**

  The audit recommended recomputing the adaptive threshold monthly and predicted it "would end"
  threshold-driven repaint. **It doesn't, and the measurement shows why.** `adaptiveThreshold` now
  measures volatility over the last **six complete calendar months** before the latest bar's month
  (`volWindow` / `VolWindow`). A month counts as complete only when the bar before it is in the
  window too, so a window that starts mid-month never contributes its torn first month. Undated
  series and spans with fewer than three complete months fall back to the whole window, which was
  the old behaviour.

  | One more bar arrives (pinned real tape) | before | after | threshold frozen (for scale) |
  |---|---|---|---|
  | confirmed pivots changed, growing window | 2.18% | **1.51%** | 0.00% |
  | confirmed pivots changed, rolling 240-bar window | 6.94% | **6.24%** | 5.29% |
  | stage or signal changed day to day | 5.01% | 4.96% | 4.67% |

  The daily nudges are gone, but each monthly step is a bigger one, and it redraws history when it
  lands. More importantly, **the rolling window repaints 5.3% even with the threshold frozen.**
  That part comes from where "the latest 240 bars" starts, which moves every day. Dropping the
  window's torn first month did not help either (6.25%): it trades many small redraws for one
  large monthly one. So the honest fix for what remains is not in the engine. It is a "count
  changed since your last scan" marker, which needs saved scans; that is on the roadmap.

  **Dates now have a cross-engine check, for the first time.** No fixture had carried a date, so
  `w5date`, `w4date` and the runner-up's span had never been compared between the apps.
  `make_fuzz_fixtures.py` appends **25 dated cases** with business-day calendars and their own
  RNG. They cover random walks from $0.37 to $410, the first bar of a month, a span too short for
  the window, a series starting on a month's first bar, a date-less bar mid-series, a penny copy,
  and textbook approaching and complete structures. Fixtures now record `w5date`/`w4date`, and
  `Fuzz.cs` and `PractitionerSuite.cs` read the dates back. **Every one of the 154 original fuzz
  cases, all 40 demo fixtures and every original practitioner row came out byte-identical**, which
  proves the dated path changed nothing undated. Dates move the threshold in 23 of the 25 dated
  cases and the analysis itself in 4, and C# matches every one. C# suites: **46,203 checks**,
  0 failures. The soak passes.

  **A note for whoever calibrates next.** One small threshold change moved the subgroup results a
  lot: completed-impulse shorts went from +0.17R to +0.03R, and longs from +0.19R to +0.35R, on
  about 110–130 trades each. At that sample size a subgroup "edge" is noise until shown otherwise.

- **2026-11-20 — Two of the four providers were broken for free users, and both work again (HTML
  app v1.18.1 / Windows app v1.14.1).**

  The audit's provider check went beyond reading docs: each endpoint was called exactly as the apps
  call it, with the providers' public demo keys where they exist, and the CORS headers were
  read. All four still send `Access-Control-Allow-Origin: *`, so nothing is browser-blocked.
  What broke was what the endpoints *will serve*:
  - **FMP retired `/api/v3`** for every key created after 2025-08-31. Those keys get 403 "Legacy
    Endpoint" (FMP changelog; reproduced in public issue trackers). So FMP did not work for any
    new user. Both apps now call `/stable/historical-price-eod/full?symbol=…&from=…&to=…`. It
    returns the same split-adjusted bars as a flat, newest-first array, which both parsers already
    accepted. It has no `timeseries=N`, so an unranged pull asks for the last 400 calendar days
    (≈260 sessions); a pull with only `to` still asks for everything before it.
  - **Alpha Vantage made `outputsize=full` premium** (official docs: compact "is available to both
    free and premium API keys", full "to premium keys"). The apps asked for `full` on every ranged
    request, meaning a date filter or an Explore range, so all of those failed on a free key with
    a 200 and an "Information" notice. They now probe `full` once per session. On the premium
    notice they remember it and serve `compact` (the latest 100 sessions) from then on. The HTML
    app charges the probe to the daily ledger. The C# app does not, because there the ledger lives
    on the UI thread and the fetch runs off it; that is one uncounted request per session.
  - Copy corrected in both apps: provider help, the source table (re-dated November 2026), and
    the picker labels. Alpha Vantage is now "Partly": 100 sessions and **unadjusted** prices.
    Finnhub's history needs a paid plan. Stooq issues keys behind a CAPTCHA; Yahoo blocks
    browsers.

  **Verified without keys** by running the real page in Chromium and answering its requests with
  route interception: the free and premium Alpha Vantage paths, the probe charged once, FMP's URL
  shapes, newest-first rows coming back oldest-first, OHLC mapping, and the legacy 403 message
  reaching the user. **Not verified against a live FMP key**, because none was available in this
  session. Run the in-app self-check with a real key before tagging.

- **2026-11-20 — An engine audit: five bugs fixed in both engines, a suite with a real oracle,
  and a study that asks whether the output is worth anything (HTML app v1.18.0 / Windows app
  v1.14.0).**

  **How it was found matters more than any one fix.** Every suite this project had asked one of
  two questions: *do the two engines agree?* (fixtures, fuzz, practitioner parity) or *does the
  engine contradict itself?* (the invariants, the real-tape soak). Neither can see a bug both
  engines share, and none of them checks the engine against a known answer. The audit
  added both: **measure on the pinned real tape first** (40 symbols, 50,134 bars, the app's own
  240-bar window and 6% threshold), and **plant structures whose answer is known**. Five bug
  families came out of the measuring. Each was counted before it was touched, and each is now a
  contract in `Fuzz.cs` and `yahoo_soak.py`. **Every one of those contracts fails on the engine as it
  was:** 250 failures in the C# suite, 194 in a single round of the soak.

  | Bug | Measured on the real tape | Fix |
  |---|---|---|
  | "Approaching wave 5 … toward ~$X" with price already past $X | **25% of approaching setups** | a Hold that says so; the stage stands |
  | Opening pivot seeded at bar 0, not at the swing's extreme | 32% of analyses, median 1.4%, max 9.9% off | seed at the extreme of the leading stretch |
  | Projected wave 5 that would make wave 3 the shortest | 1.6% of approaching setups | cap the projection at wave 3's length; drop the illegal fib levels |
  | "Wave 5 complete" over an older impulse with a stale Hold | 0.6% of complete stages | the structure that sets the stage drives the card |
  | A-B-C and wave-2 calls scored by an unrelated impulse window | 35% of analyses | scored by their own structure |

  - **The target-already-reached case is the one a person would have traded.** The card said BUY
    and pointed at a price that was already behind it. The risk read already knew, because it
    reported the setup as not live. Walked forward, those setups earned slightly less than the
    market did. They are a Hold now, with their confidence capped like every other Hold. The
    stage stays `approaching`, because the structure is real; there is just no entry left in it.
  - **The opening pivot.** `zigzag` committed to a direction on bar 1 and seeded its first pivot at
    bar 0 regardless of where the stretch's real extreme was. The first five-wave window always
    starts there, so the rules were checked against a price that was not the swing's end. Only
    the opening pivot moves: 25 fuzz fixtures changed and **every one of them changed at pivot
    #0 and nowhere else**. Interior pivots can still sit up to the threshold squared (≤0.74%)
    short of the swing's true extreme. That is deliberate and now documented: fixing it would let
    a *confirmed* pivot move later, and confirmed pivots not moving is worth more to a trader.
  - **Wave 3 shorter than wave 1.** The approaching rule tolerates a wave 3 down to 0.95 of wave 1,
    and the projection then aimed wave 5 at wave 1's length, i.e. at a count that breaks the one
    rule nothing survives. The target is capped at wave 3's length and the risk read's label says
    why.
  - **`coreImp`.** `imp` is the best window over all pivots, `impC` over confirmed ones. Recency
    is weighted over the pivot count and the two lists differ by one, so they can pick different
    windows. When the stage is `complete`, the structure that set it (`impC`) is now the one
    shown, traded, dated and scored. A side effect in the demo fixtures: the 7 complete stages
    gained +0.05 confidence, because the multiple-comparisons discount now counts the windows that
    structure was actually chosen from.
  - **Confidence attribution.** `signalFromStructure` now returns a `basis`. The A-B-C and
    wave-2 branches use the formulas the engine already applied to those structures when no
    impulse window existed. No new tuning; the fix just stops borrowing.

  **Re-captured:** all three fixture sets, from the fixed JS through headless Chromium.
  `make_fuzz_fixtures.py` reproduced its inputs byte-for-byte; only outputs moved, and only in
  the ways listed above. All four C# suites pass: **42,493 checks**.

  **New: `PlantedSuite.cs`, the first suite with a real oracle.** It plants 1,200 textbook impulses,
  complete and approaching, at three noise levels. Each must be found at exactly the planted
  bars. It also plants rule-breakers (wave 4 overlapping wave 1, wave 2 past the origin), which
  must never pass. Every chart is then re-analyzed at 0.0001× to 1000× its price, and the
  decisions must match exactly. **They do: the engine is scale-free**, which is the property that
  makes penny stocks viable at all. Its first run found a fault in its own construction: a planted
  fifth wave that rose 6.19% against a 6.22% threshold is correctly *not* a confirmed turn yet.

  **New: `engine_study.py`, a report rather than a test.** It runs in about nine seconds on the
  pinned tape. Its findings are the honest part of this entry:
  - **Zero-drift random walks produce "approaching", "complete" and "strong" setups at almost
    the same rates as real stocks** (6.1/6.0/7.6% against 7.0/7.9/7.9%). The detector does not
    tell market structure from noise.
  - **Walked forward with no look-ahead, BUY beat buy-and-hold within the noise** (+2.94% against
    +1.83% over 20 bars, ±1.30%). "Strong" did not beat "Moderate". Bearish approaching setups were
    **anti-predictive**: price *rose* 7.7% over the next 20 bars.
  - **Trading the app's own stop and target:** approaching-wave-5 trades lost (−0.07R long, −0.28R
    short). Completed-impulse reversals were the one positive group (about 60% wins, +0.17 to
    +0.19R).
  - **Confirmed pivots repaint:** on 2.2% of days when one bar is added, 6.9% under the app's
    rolling 240-bar window. The adaptive threshold is re-derived from the whole window every
    day. Rounding it to a grid barely helps; recomputing it monthly would.

  None of the study's findings is fixed here, because none of them is a bug in the
  code. They are what the next round of engine work should be measured against. The suite is
  survivors-only, covers one regime, and samples overlap; the tool prints those caveats every
  time.

- **2026-09-02 — Off .NET 8, and the desktop app gets a menu and a rail you can move
  (Windows app v1.13.0).**

  **The deadline first, because it is the only real one in this project.** .NET 8 leaves support
  in **November 2026**. Tidewatch ships **self-contained** — the runtime is inside the exe rather
  than on the user's machine — so after that date every copy anyone is running carries an
  unpatched runtime, and no Windows Update will ever reach it. Both projects target `net10.0`
  now, and the `RollForward=Major` workaround came off with its comment, which said *"machine has
  the .NET 9 runtime only"* and had stopped being true.

  The move paid for itself before a single setting was touched, measured on this laptop rather
  than assumed from a sibling app's numbers:

  | | net8.0 | net10.0 |
  |---|---|---|
  | shipped payload | 161,854,721 bytes | **116,304,016** |
  | files you must copy | exe **+ six native DLLs** | the exe |
  | first launch, fresh copy | 11.6 s | **3.6 s** |
  | every launch after | 0.70 s | 0.86 s |

  Warm launch is a wash and the rest is not. The six loose DLLs are the part worth naming:
  `D3DCompiler_47_cor3`, `PresentationNative_cor3`, `wpfgfx_cor3`, `PenImc_cor3` and
  `vcruntime140_cor3` sat beside a "single-file" publish, 8.2 MB of them, and anyone who copied
  just the exe got an app that took seventeen seconds to open a window while it unpacked them.
  `IncludeNativeLibrariesForSelfExtract` is on now and .NET 10 maps them out of the bundle in
  place, so there is nothing to unpack and nothing to leave behind.

  **The publish switches moved into the csproj.** They lived on a command line in `CLAUDE.md`
  alone, so a publish typed from memory still succeeds and still produces an exe — it just
  produces a framework-dependent one that will not start on the machine this app exists for. A
  silent regression that looks like a successful build is the worst failure available to a
  project that ships this way.

  **A menu bar, which the app had never had.** File, Scan, View, Help. Six keyboard shortcuts
  already existed and were reachable only by knowing them: they were typed into `ProcessCmdKey`
  and appeared nowhere else — not in a menu, not in a tooltip, not in any window. They are on the
  menu with their keys printed beside them, `Help ▸ Keyboard shortcuts` prints the lot, and all
  three read **one table**, so a key that works cannot fail to be listed and a key that is listed
  cannot fail to work.

  That table earned its keep on the first real launch. `ToolStripMenuItem.ShortcutKeys` refuses
  any key without a modifier and **throws** on it, and the key it threw on was bare `Esc` — which
  is Stop, which is the most important key in a scanner that runs for minutes at a time. The
  build was clean and all 29,301 engine checks were green. Only launching the exe found it. The
  menu now offers the key and prints it as text if WinForms declines, while `ProcessCmdKey` goes
  on dispatching it either way.

  **The settings rail can be dragged, and folded away with Ctrl+B.** It was `Dock = Left` at a
  hard 336 pixels, which on a 1366-wide laptop is a quarter of the window given permanently to
  controls that are mostly idle once a scan is set up, with no splitter, no fold, and no menu to
  find either in. Its width and its folded state are remembered in `prefs.json` beside the window
  size that was already kept there, and `View ▸ Reset the layout` puts it back.

  The seating is deferred on purpose, following a sibling app's `Split` helper: **a `SplitContainer`
  given geometry at construction time throws on a real Windows render** while compiling clean and
  passing headless. That is one of the two landmines a sibling project's notes name
  first, and it is why the geometry is set from a one-shot `SizeChanged`, inside a
  try/catch, and left alone the moment the user drags the grip.

  Engine untouched: 1,718 + 20,802 + 6,781 checks, 0 failures, and no fixture re-captured.

- **2026-08-22 — A logic pass over the balance work, and it found two things
  (HTML app v1.17.1 / Windows app v1.12.1).**

  **The cards resized while the scan was still running.** `renderGrid` runs on *every* arriving
  result — that is what `pushAndRender` does — and v1.17.0 sized the grid to the count so far. So
  the first four matches of a scan drew at **340px, 340, 321, 238** on a 1366 screen: two resizes,
  one of them a 26% shrink, on cards someone is reading. The same fault in its own form on the
  desktop, where the card is a fixed size so the whole grid *translated* instead: **340px of left
  padding at one result, 169 the moment the second landed.**

  The first attempt at a fix was wrong and the measurement caught it. Dropping the width cap
  during a scan looks like it should restore the old constant-width layout — it does not, because
  **`auto-fit` and the cap are load-bearing for each other**. `auto-fit` collapses the empty
  tracks, and the cap is then the only thing stopping a single card stretching the full width of
  the pane. Removing it made the churn worse, not better: **981px, 486, 321, 238**. There is no
  arrangement of `auto-fit` that holds a constant card width while the count is below a full row;
  the two properties are in direct tension, so the streaming phase needs the *other* algorithm.
  It gets it: while results arrive the grid is `auto-fill` and uncapped — the exact layout this
  file had before v1.17.0, every card the same width, nothing moving — and the balance is applied
  once, when the scan finishes. Verified by driving the real `renderGrid`/`setBusy` path rather
  than a mock: **238px flat across the whole scan**, settling to a centred 340px only when a scan
  ends with a single match.

  Doing that tidily also removed a duplication that was already there: the grid's track size was
  written out four times, once in the base rule and once in each of three breakpoints, because
  each breakpoint restated the whole `grid-template-columns`. There is one `--track` now and the
  breakpoints set only that. **Proved behaviour-preserving by measuring the settled layout of the
  old file and the new one side by side across 7 viewports × 5 result counts — 35 cases, every one
  identical** except the single intended fix below.

  **A one-match scan drew a narrower card on a phone.** 340px against every other scan's 358px —
  the same card at two widths, decided by how many happened to match. The cap exists to stop a
  lone card stretching across a wide pane; in a single-column layout there is no wide pane and
  nothing to balance, so it no longer applies there.

  **And one latent trap on the desktop:** `CenterGrid` did its arithmetic on a hardcoded `342`
  (card 330 + margins). The card has already been resized twice — once for the sparkline, once for
  the risk line — so that constant would have gone quietly wrong the next time, with nothing to
  say so. It is measured off a real card now.

  Verified: 0/0 build, **29,301 smoke + fuzz + practitioner checks, 0 failures**, self-check green,
  no console or page errors at any viewport, and the full lopsidedness sweep still 0px everywhere.

- **2026-08-22 — The same imbalance on the desktop, and one fix that was tried and put back
  (Windows app v1.12.0).**

  The desktop had the HTML app's fault for the same reason in a different layout engine: a
  `FlowLayoutPanel` left-aligns, so a scan returning one match left a single 330px card against
  the left edge of a pane three times that wide. The HTML fix lets a lone card grow into the
  space; a `CardControl` is a fixed 330×172 and cannot, so **the row is centred instead** — the
  grid is padded by half of what the row does not use, with the column count capped at the number
  of cards actually present. That cap is the whole trick: it is what makes one match centre rather
  than sit at the left of a notional four-column row, and once a row is genuinely full the padding
  falls to zero and the grid is flush left, where it belongs. Recomputed on `ClientSizeChanged`
  rather than `Resize`, because a scrollbar appearing changes the width the cards sit in without
  changing the panel's `Size`, and that is precisely when the centring would go stale. The setter
  is guarded against its own event, or it is an infinite loop.

  **The empty state was left as it was, on purpose.** The plan was to give it the same 640px
  reading measure the HTML block has. Centring a `Dock = Top` Label means padding it, and setting
  `Padding` on that control **collapses its Width to the Label default of 100** — so the height is
  then measured for a 92px column and the teaching state renders as an 85px ribbon of two-word
  lines. That was not deduced; two attempts failed first, and the third step was to instrument
  `FitEmpty` and read the numbers back: `W=100 textw=560 side=223 parentW=1030`. Fixing it
  properly needs a container panel, which is more surgery than the problem justifies — the desktop
  label already wraps at the pane width and reads as a paragraph, where the HTML block was a 640px
  card stranded in the corner of a pane twice its width. The reasoning is recorded in `FitEmpty`
  so the next session does not spend the same hour rediscovering it.

  **The keyboard needed nothing.** The desktop was already ahead of the phone here: cards carry
  `AccessibleRole.PushButton`, a spoken name built from symbol, signal, fit and levels, and
  Enter/Space activation, and `AcceptButton = _run` has always run the scan from anywhere. It was
  the HTML app that was behind, and v1.17.0 brought it level.

  Verified: build 0 warnings / 0 errors; smoke + fuzz + practitioner suites **29,301 checks, 0
  failures** (unchanged, as expected — this is UI code and `Smoke.csproj` compiles `Core.cs` and
  nothing else); screenshot-verified centred at 1366 wide and at the 880-wide minimum, where it
  falls to one centred column with everything reflowed and nothing clipped.

- **2026-08-22 — The interface stopped hugging the left edge, and the keyboard reaches the results
  (HTML app v1.17.0).**

  Reported as "everything is crowded to the left, the right side reads empty." It was, and the
  cause was one CSS keyword. The results grid used `repeat(auto-fill, minmax(Npx,1fr))`, and
  **`auto-fill` keeps every column a wide pane *could* hold even when nothing is in them** — the
  tracks exist, they take their share of the width, and the cards that do exist stay pinned at
  their minimum against the left edge. Measured at **1366×768, the screen this is actually used
  on**: one match left **76% of the results pane dead**, two or three left 50%, and the empty
  state on first load left 35% (50% at 1680). Nothing was misaligned; there was simply a third to
  three-quarters of the pane with nothing in it, always on the right.

  Four candidates were built and measured rather than argued about, which was worth doing because
  the two obvious ones are both wrong. **`auto-fill` + `justify-content:center` changes nothing**
  — the phantom tracks consume the leftover space, so there is nothing left to centre. **`auto-fit`
  alone overshoots**: it collapses the empty tracks, but then a single match stretches into one
  981px-wide card. Capping the track at `minmax(224px,340px)` fixes that and **costs two columns at
  eight matches** — four across became two, which would have undone the short-screen density work
  the height breakpoints exist for.

  What shipped is `auto-fit` plus a grid capped at what the actual number of matches can honestly
  fill: `--n`, set by `renderGrid`, drives `max-width:calc(var(--n) * var(--cardmax) + gaps)`. One
  match grows to a readable 340px and centres; two centre as a pair; **at four and up nothing moved
  at all** — same columns, same card widths, same row count as before, verified at 1366/1280/1680
  and 390. Every layout is now symmetric to the pixel: **lopsidedness 0px at every viewport and
  every result count**, where it had been up to 1032px. The empty state is centred for the same
  reason — 640px is a reading measure and stays one, it just should not sit in the corner of a pane
  twice its width.

  **The keyboard could not reach a result at all.** Cards were `<div>`s with a click listener, so
  the detail chart — the entire point of a match — was mouse-only. They are buttons now: `role`,
  `tabindex`, an `aria-label` naming the symbol, signal and fit, and Enter/Space activation.
  Enter in the ticker and Explore-symbol boxes runs the scan (Ctrl/Cmd+Enter in the multi-line
  custom list, so a plain Enter still adds a line). Closing the detail chart or the changelog now
  returns focus to whatever opened it, instead of dropping it on the document and making a keyboard
  user tab through the whole rail to reach the next card.

  Verified: no console or page errors at any of the four viewports, no horizontal scroll at 390,
  in-app self-check green (engine, storage, fonts and Demo all ok; the four provider rows warn
  without a saved key, which is the expected reading), and the card-open, focus-restore and
  Enter-to-scan paths each asserted in the browser rather than eyeballed.

- **2026-08-13 — The practitioner layer reaches the desktop, and the parity claim gets tested
  (Windows app v1.11.0 / HTML app v1.16.0).**

  **The port.** Everything the HTML app grew in v1.15.0 is now in the Windows app: the thesis stop
  and the rule invalidation as separate rows with separate reasons, Fibonacci quoted as prices
  rather than ratios, RSI at wave 3 against RSI at wave 5, Elliott's guidelines as filled and
  hollow dots kept visibly apart from the three hard rules, the 2–4 trend channel as an opt-in
  chart layer, the runner-up count with how far behind it scored, and a target withheld with a
  reason when the projection runs below zero. Cards carry a stop, a target and the ratio, and
  grew from 150px to 172px to hold them. Sort by risk / reward, and the CSV export carries stop,
  invalidation, target and ratio too.

  **The part that was missing.** The layer emits numbers a person puts an order at, and nothing
  compared a single one of them across the two engines. `Smoke.cs` and `Fuzz.cs` pin the engine
  against fixtures captured *before* the layer existed, and those two files are deliberately never
  re-captured — their passing unchanged is the proof that adding the layer did not move the
  preferred count. The invariants added to `Fuzz.cs` catch an *impossible* value; only an oracle
  catches the two apps quietly disagreeing about which *possible* value is right, which is the
  failure that matters for a scanner whose whole premise is that the phone and the desktop say
  the same thing.

  So the layer got its own fixture set: `make_practitioner_fixtures.py` → `practitioner_fixtures.json`
  → `PractitionerSuite.cs`, over three corpora — the 40 demo symbols, every series already pinned in
  `fuzz_fixtures.json` (read out of that file, never regenerated), and two hand-built bearish counts
  that project through zero, because neither existing corpus reaches the withheld-target branch and
  that branch is the reason the layer was revised. **6,781 checks, 0 failures, 31 risk reads, 2 with
  the target withheld.** The claim "the two apps agree" is now tested rather than asserted.

  **Two bugs found by looking, one by measuring.** *Symbol A–Z had stopped sorting alphabetically:*
  the new risk/reward mode needed a real second sort key, and threading pattern fit into that slot
  for every mode made "Symbol A–Z" order by fit and only alphabetize within a tie. *Literal
  ampersands were vanishing app-wide:* WinForms reads `&` in a Label or Button as a mnemonic
  prefix, so "Invalidation & targets" rendered as "Invalidation targets", "sub-waves & wave-5
  projection" lost its `&`, and "Procter & Gamble" would have read "Procter Gamble" — pre-existing,
  and `Theme.NoMnemonics` now walks each form once and turns it off. *And the chart's new channel
  layer* stashed `Graphics.Clip` to restore it, which allocates a GDI region on every repaint of a
  control that repaints on every mouse move; `Save`/`Restore` does not.

  **The repaint.** Synthwave ground on trading-desk discipline, in both apps. Violet-black ground,
  electric cyan and magenta — but the neon lives on the chrome only: the wordmark, the Scan button,
  the active tab, the one-pixel horizon under the header, the chart traces. Every number you read
  off a card stays at full contrast and no glow touches body copy. Magenta is the brand accent and
  is deliberately **not** the sell colour; sell is a red that leans coral, so gain and loss cannot
  trade places in a glance. Measured against the new ground: body text 17.4:1, muted text 6.3:1,
  axis furniture above what it carried on the old palette. GDI+ has no cheap text-shadow, so the
  Windows app carries the palette and the button gradient and does not chase the CSS glow.

  **Two layout fixes in the HTML app.** The control rail scales continuously instead of jumping at
  two breakpoints — `clamp(296px, 25vw, 360px)` reproduces the old measured widths where they were
  measured (359px at ≥1440, 319px at 1280, 295px at ≤1184, all measured headlessly) and interpolates
  between, so dragging a window narrower no longer snaps the layout. And section labels no longer
  break mid-word: "SOURCES & SELF-CHECK" was splitting at its hyphen onto two lines and pushing that
  row from 44px to 60px; the hint on the right truncates first and gives up its space entirely below
  1140px rather than showing four useless characters.

  Verified: build 0/0; 1,718 + 20,802 + 6,781 checks across the three suites, 0 failures; HTML app
  loads with a clean console, demo Discover scan renders 18 cards, in-app self-check green on all
  four checks the app owns; no horizontal overflow at 1600/1440/1280/1184/1100/1024/390px; Windows
  app scans, opens a detail view with every new section rendering in order, and reflows at the
  880×620 minimum.

- **2026-08-12 — Sync-on-merge had a hole: the merge that had conflicts (infrastructure).**
  `post-merge` fires for a clean merge and never for a conflicted one. Git does not run it when
  conflicts stop the merge, and completing the merge with `git commit` is a commit rather than a
  merge, so nothing ran there either. The guarantee added on 2026-08-10 — that landing on `main`
  is what reaches GitHub — was therefore skipping exactly the merges most worth backing up.

  Found in earnest rather than by reading: the TideWatch v1.15.0 merge conflicted on `CHANGELOG.md`,
  was resolved and committed, and sat unpushed until it was noticed by hand. Then reproduced in a
  sandbox (bare origin + clone, the real hooks): clean merge pushed, conflicted merge did not.

  A tracked **`.githooks/post-commit`** closes it — on `main`, after a commit with two or more
  parents, push. Nothing double-pushes, because a clean `git merge` writes its own commit and runs
  post-merge while post-commit only runs for `git commit`. Sandbox-verified on four cases: clean
  merge pushes · conflicted merge pushes · an ordinary commit on `main` does not · a conflicted
  merge on a session branch does not. Deployed to all five repos that have an `origin`; the one
  repo that is local-only by design still carries no sync hook at all.

- **2026-08-12 — The practitioner layer, density as the other axis of responsive, and a target
  below zero (HTML app v1.15.0).**

  **What the layer is.** A count on its own is an opinion. Beside one, an Elliott analyst needs
  four things the app did not give them: where the idea stops being true, what it pays if it holds,
  whether momentum agrees, and what the second-best reading was. So: a thesis stop and a rule
  invalidation kept as separate rows with separate reasons (conflating them is how a analyst talks
  themselves out of a stop); Fibonacci projections quoted as *prices* rather than ratios; RSI at
  wave 3 against RSI at wave 5, the oldest confirmation in the practice; the runner-up count with
  how far behind it scored; Elliott's guidelines rendered as filled/hollow dots so they can never
  be mistaken for the three hard rules; the 2–4 trend channel, whose upper rail is a wave-5 target
  owing nothing to Fibonacci; correction classification (zigzag / flat / expanded flat) read off
  the two ratios already computed; and a risk/reward sort, because a 90% fit with nothing to gain
  is worth less than a 55% fit paying four to one.

  **All of it is additive and that is load-bearing.** Nothing here feeds signal, strength,
  confidence, stage or the rule checks. `labelImpulse` now keeps the runner-up, but `best` and
  `bestScore` evolve exactly as before. That is what keeps the two apps in analytical agreement:
  the C# port still matches on all 40 demo fixtures and 154 fuzz cases without either fixture set
  being re-captured — 17,493 checks, 0 failures.

  **The bug the new harness found on its first run.** `TW/smoke/yahoo_soak.py` soaks the JS engine
  against *real* market tape — Yahoo daily closes, random windows, random parameters, running until
  N consecutive rounds find nothing — and asserts oracle-free invariants. The existing suites ask
  "do the two apps agree?"; this asks "is the engine sound on data nobody generated for it?" Real
  tape has gaps, splits, halts, flat stretches and dead penny-stock prices that the demo generator
  never produces.

  It found this: a fifth wave is projected as a **distance** beyond wave 4, and on a name already
  most of the way to zero that distance exceeds the price. On BigBear.ai — a bearish count off
  $11.10 with price at $1.74, wave 3 having fallen 7.72 — the 0.618 projection landed at
  **−$2.03**. On `main` that was a nonsense chart label a human discounts. The practitioner layer
  turned it into `target: −$2.03`, `live: true`, **`rr: 3.77`** and five negative Fibonacci
  "prices" — and the new risk/reward sort would have ranked it **first in the whole scan**. A layer
  whose stated promise is "something you can put an order at" was quoting an impossible one.

  Fixed in the presentation layer, deliberately, and **not** in `w5target`: that is engine output
  the C# port and both fixture sets are pinned to, and the projection is not wrong arithmetic — it
  is arithmetic that has run out of road. Non-positive targets and levels are now *withheld with a
  reason* rather than quoted, and never clamped to a cent, since a floor would be an invented
  target. The stop and the rule invalidation are real traded prices and are still reported. The
  soak's own invariants were tightened to encode the new contract, including that `null <= 0` is
  true in JavaScript and would have masked it. Re-soaked clean: 2,200 analyses of 50,134 real daily
  bars across 40 symbols, five consecutive quiet rounds. The pinned tape lives in
  `TW/smoke/.yahoo_cache/` **on purpose** — `--cache-only` reproduces the finding offline, and a
  fresh pull would not necessarily contain that window again.

  **Density.** The v1.14 revamp answered *width*; a laptop is short before it is narrow. Measured
  at 1280×720, header and scanbar spent 88px of chrome and every card 206px, so a seven-match scan
  ran 87px past the fold — beside a rail with 200px of empty space in it that no amount of
  scrolling could lend the results. The grid now trades card width for rows as the viewport
  shortens: four columns at 1280×600 where there were three, three at 1280×720, two at 1024×768.
  Ornament shrinks before content does, and the one line spent last is the reassurance note that is
  read once and already hidden on a phone. Nothing moves an element, renames a class or touches an
  id — the whole change is CSS, so the DOM/JS contract survives it untouched.

  **The phone.** Below 1000px the rail stacks above the results, so pressing Scan left you looking
  at the controls while the answer arrived off-screen: measured at 390×844, the first card sat
  2,485px down. A scan now carries the view to the results pane the moment it starts — first card
  at 366px, three cards in view, and still zero horizontal scroll.

  *This work reached `main` through a review, not a merge.* It arrived as a single
  `autosync(session/2026-08-08-scroll-density)` commit — 762 lines that a 30-minute timer decided
  were finished and that nobody had declared done. Reviewing it found the negative target, and
  found that the version bookkeeping the project requires in the same commit had never been done:
  no `APP_VERSION` bump, no in-app changelog entry, no entry here. Both are why the timer was
  removed on 2026-08-10.

- **2026-08-10 — Nothing runs on a timer; syncing happens on merge (infrastructure).**
  The `<folder> AutoSync` scheduled task, `autosync.ps1` and `register_autosync_task.ps1` are
  deleted. That task auto-committed **and pushed** the checked-out branch every 30 minutes, so
  CI ran against work that was half-written by definition and the red X it returned was
  reporting on a state nobody had claimed was finished.

  Syncing now happens at the one moment the work is declared finished: a tracked
  **`.githooks/post-merge`** hook that pushes when, and only when, a merge lands on `main`. It
  no-ops on any other branch and in any repo with no `origin`, and a failed push is not fatal —
  the merge has already happened and working offline stays legal. Enable once per clone:
  `git config core.hooksPath .githooks`. Sandbox-tested against a local bare origin before
  rollout: merge-to-main pushes, merge-into-a-branch does not, no-origin no-ops, and an
  unreachable origin leaves the merge standing with a warning.

  **Said plainly: a session branch now exists only on this laptop until it is merged.** That is
  the intent, and it is also the loss of an off-machine backup that nothing else replaces.

  `.gitattributes` pins `.githooks/*` to LF. Hooks have no extension, so the default rules hand
  them CRLF on a Windows checkout, which is a bad-interpreter error anywhere less forgiving than
  Git Bash.

  This repo carries a live example of the problem. `session/2026-08-08-scroll-density` holds
  exactly one commit — `autosync(session/2026-08-08-scroll-density): 2026-08-08 22:34` — and
  it contains ~730 lines of real work (the `yahoo_soak.py` harness, its cached fixtures, and
  the HTML app's scroll-density changes). Nobody wrote that commit message and nobody said
  that work was done; a timer decided at 22:34 that it was. The branch stays as it is until
  the work is finished and reviewed properly.

- **2026-08-01 — The version number had two homes and they disagreed (Windows v1.10.0).**
  No functional change; v1.10.0's own release shipped with the title bar reading v1.10.0 and
  the exe's file properties reading **1.9.0.0**, because the number lived in two places that
  had to be bumped by hand and only one was. `AppInfo.AppVersion` was a typed const; the
  assembly's version came from `<Version>` in `Tidewatch.csproj`.

  `<Version>` is now the single source and `AppInfo.AppVersion` reads it back off the
  assembly, so the two cannot drift again — the same shape a sibling app already uses. Every
  consumer was runtime string interpolation, so `const` → `static readonly` costs nothing.
  The release asset was rebuilt and replaced.

- **2026-08-01 — The UX revamp: a workspace instead of a form with results underneath it
  (HTML v1.14.0 · Windows v1.10.0).** User-requested: *"I like the theme, but I don't like
  the layout or presentation."* So the theme is untouched — same palette, same two
  typefaces, same cyan accent, not one colour changed — and everything around it moved.
  **The analysis engine was deliberately not touched**: both fixture suites (demo + fuzz,
  17,493 checks) pass unchanged, so the two apps remain in exact analytical agreement.

  *The diagnosis, measured rather than asserted.* The HTML app was one column: a control
  block that ran **698px on a desktop and 1450px on a phone**, with the results beginning at
  **y=1091 / y=1995** and the Scan button at **y=858 / y=1692**. On a 900px-tall screen that
  meant pressing Scan changed nothing you could see — the screenshot before and the
  screenshot after were pixel-identical, because every result card was below the fold. On a
  390-wide phone it meant scrolling past two full screens of form to reach the one control
  the app exists for.

  *The HTML app — structural.*
  - **Two panes.** Controls live in their own column beside the results, each scrolling
    independently. Results are on screen while you set the controls and the moment a scan
    lands. Desktop results now begin at **y=120** and the page is exactly one viewport tall.
  - **Scan never scrolls away** — pinned to the foot of the control column, and on a phone
    to the foot of the screen. Reachable from anywhere at any scroll position.
  - **Five titled sections instead of one slab of fourteen fields**, grouped by job — what to
    scan · data source · sources & self-check · wave tuning · filters — each collapsed by
    default with a one-line summary of its own state. The control column is **390px on a
    phone where it was 1450px**.
  - **The help essays moved behind a "?"**. Every field carried a permanent paragraph; the
    reversal-threshold field alone ran eighty words, so the rail read as documentation with
    inputs embedded in it. The one-line gist stays; the essay opens on request.
  - **The API-key field is gone entirely in Demo mode** — the mode the app opens in — rather
    than sitting there as the second most prominent thing on screen saying it is not needed.
    Done in CSS (`body:has(#src option[value="demo"]:checked)`), no JavaScript.
  - **Cards carry a sparkline** of the last ~64 closes in the signal's colour, drawn from the
    series each result already carried for its detail chart. A chart scanner whose result
    cards had no chart made you open every one to triage it.
  - **The fit bar is coloured by fit tier, not by signal.** A 45% fit and an 83% fit were both
    green and read as equally trustworthy; strong / moderate / low are three colours now, the
    same three the strength chips use.
  - **The disclaimer is one line with the full text a tap away.** Four sentences of legal copy
    were the first thing on the page, above the product, taking half a phone screen. It is
    still on every screen — this is a financial tool — but it no longer opens the app.
  - **The empty state teaches**: what the tool does, three steps, and a one-tap *Run a demo
    scan* that needs no key and no network.

  *The Windows app — presentation only.* Its layout was already the better of the two (a
  control rail beside the results, which is what the HTML app has now moved to), so the
  structure is untouched and what changed is everything that was competing with it: the same
  one-line disclaimer (header **92px → 46px**), the same `? why` collapse on the help essays,
  the same sparkline and tier-coloured fit bar on the cards (**128px → 150px** tall), the same
  teaching empty state, and the key field hidden in Demo.

  *Bugs the pass turned up.*
  - **`hidden` never hid anything.** The attribute only sets `display:none` at browser weight,
    so any class setting `display` beat it — `#progress`, `#scprog` and `#extools` were all
    `display:flex`. The scan progress bar stayed on screen after a scan finished and the
    Explore chart tools showed before there was a chart. Long-standing, and invisible unless
    you look at a screenshot of a *finished* scan. One `[hidden]{display:none!important}`.
  - **A label looked up by the words printed on it.** The Windows key field found its help
    label with `First(c => c is Label l && l.Text.StartsWith("Keys are"))`, so rewording that
    help crashed the app on launch with *Sequence contains no matching element* — which is
    exactly what happened here. The parts `Field()` builds are named now and looked up by name.
  - **The Windows empty state was clipped** to a fixed 60px, which fitted the one sentence it
    used to hold and cut the teaching copy off. It measures its own text now.

  Verified: both script blocks pass `node --check`; the in-app self-check is green (0
  failures); Demo scans run end-to-end in all three modes with zero console errors; no
  horizontal scroll at 390×844; C# builds 0 warnings / 0 errors; the smoke + fuzz suites pass
  17,493 checks; the Windows app is usable at its 880×620 minimum.

- **2026-07-27 — Code audit: durability, provider diagnostics, and chart/UI gaps
  (HTML v1.13.0 · Windows v1.9.0).** A full read-through of both apps as a maintenance
  review, with the changes it turned up. **The analysis engine was deliberately not
  touched** — both fixture suites (demo + fuzz, ~17.5k checks) pass unchanged, so the two
  apps remain in exact analytical agreement.

  *Correctness / durability (Windows).*
  - Settings could be lost outright: `prefs.json` was rewritten in full on every keystroke
    in the watchlist box, non-atomically, so an interruption mid-write left a truncated
    file that silently reset every setting to defaults. Writes are now **debounced** and
    swapped in **atomically** (`File.Replace`), keeping the previous good copy as a `.bak`
    that is read back if the main file is unreadable. `keys.json` gets the same treatment
    and is cached rather than re-parsed per keystroke.
  - A saved watchlist containing no usable ticker is now ignored in favour of the default —
    the HTML app has always guarded this; the port had dropped it, so one stray keystroke
    over the watchlist left every later launch starting empty.
  - **No global exception handler**: any unhandled error killed the app to the Windows crash
    box. Now caught, logged to `errors.log` (size-bounded) under `%APPDATA%\Tidewatch`, and
    explained in a dialog, with settings flushed first.
  - Closing the "Data sources" window during its self-check resumed onto a disposed form and
    crashed the app; the check is now cancellation-aware.
  - Default window size (1280×820) exceeded a 1366×768 laptop panel, opening the bottom of
    the window off-screen; the size (and any restored from a larger monitor) is now clamped
    to the working area.
  - `CancellationTokenSource` per scan was never disposed.

  *Six-month operational problems.*
  - **Free-tier quotas are metered per calendar day, but the request counter reset on every
    Scan** — several passes over a universe in one day could blow a cap (Alpha Vantage: 25/day)
    with nothing in the UI saying so. Both apps now keep a **persisted per-provider daily
    tally** that rolls over at local midnight, display "used today / left" under the data
    source, warn against what's actually left rather than the headline cap, stop before
    spending a request the tier won't honour, and count the self-check probe. Click/tap the
    readout to reset it after a plan change.
  - **The Discover resume cursor is now persisted** and advances as the scan runs, so paging a
    large universe across sittings resumes instead of restarting at zero; an index past the
    end of the universe wraps.
  - **Provider failures now name themselves.** A revoked key, a plan that no longer covers an
    endpoint, and a spent quota all surfaced as the same "no data". HTTP status is now read
    and translated (401/403/429/5xx) with the provider's own message appended; timeouts and
    network errors are distinguished. Response objects are disposed and a `User-Agent` is
    sent.
  - Bundled Dow 30 / large-cap lists are now labelled as point-in-time membership.

  *Resource leaks / churn (Windows).* Card controls were never disposed when the grid was
  cleared (a leaked window handle each, which degrades a long session of repeated scans); the
  entire grid was rebuilt on every incoming result (O(n²) control churn that also reset the
  scroll position mid-scan) — results are now inserted in sorted position; fonts were minted
  per repaint per card and are now cached process-wide; the Explore SMAs were recomputed on
  every repaint and are now computed once per load.

  *UI.*
  - **Neither chart had a time axis at all.** Both apps' wave chart and candle chart now label
    dates along the bottom, switching to month-and-year on long views.
  - Windows: crosshair with a price/date readout on the wave chart and an OHLC/volume/%-change
    readout on the candle chart; **CSV export** of matches (Ctrl+E) — a scan was previously
    lost the moment the next one ran; keyboard shortcuts (Enter/F5/Ctrl+R run, Esc stop,
    Ctrl+1/2/3 modes, Ctrl+E export); focusable, screen-reader-labelled result cards; company
    name and stage chip on cards; last-scan timestamp.
  - **API key masked** with a Show toggle in both apps (it was plain text on screen).
  - Windows layout: the settings rail no longer opens scrolled to the bottom with the data
    source and watchlist out of sight; the status line no longer draws over the Export button
    at narrow widths; Explore stat tiles no longer clip when they wrap.

  *Correctness details.* Dates sent to providers and compared ordinally are now formatted
  invariantly (a non-Gregorian system calendar would otherwise emit unusable years); Finnhub's
  parallel arrays are walked to their shortest length rather than the close array's; a
  degenerate wave ratio renders "—" instead of `NaN`. Done on
  `session/2026-07-27-code-audit`.

- **2026-07-18 — Tracking standardized across all of the author's repos (infrastructure).**
  Changelog moved from CLAUDE.md into this file; current versions tagged at HEAD
  (`tidewatch-html-v1.12.0`, `tidewatch-win-v1.8.0`); canonical `autosync.ps1` /
  `register_autosync_task.ps1` installed (identical in every repo: auto-commit always, push
  only when an `origin` remote exists). Shared conventions documented in CLAUDE.md. No app
  changes; versions unchanged.

- **2026-07-15 — Relocated under `Desktop\Git\` (infrastructure).** Per a user request to gather
  all local git repos into one `Git` folder on the desktop, the repo moved from
  `%USERPROFILE%\Desktop\TideWatch` to **`%USERPROFILE%\Desktop\Git\TideWatch`** (alongside
  the author's other projects). `autosync.ps1` and `register_autosync_task.ps1`
  already self-locate via `$PSScriptRoot`, so no script change was needed; only the `/session-start`
  command's path was updated. The "TideWatch AutoSync" scheduled task stores an absolute path to
  `autosync.ps1`, so it must be **re-registered from an elevated shell** to point at the new
  location: `pwsh -File "%USERPROFILE%\Desktop\Git\TideWatch\register_autosync_task.ps1"`. Git repo,
  remote, and history are unaffected. No app changes; versions unchanged (HTML v1.12.0 · Windows
  v1.8.0). Done on `session/2026-07-15-relocate-under-git`.

- **2026-07-14 — Volatility-normalized reversal threshold (HTML v1.12.0 · Windows v1.8.0).**
  Review finding #3: a flat 6% zigzag threshold detects a different wave *degree* on a calm
  utility than on a volatile name, so a universe scan compared apples to oranges. New
  `adaptiveThreshold(series, pct)` scales the user's baseline by `sqrt(medianPerBarVol / 0.011)`,
  clamped to [0.5×, 2×], and `effPct` is threaded through `zigzag`, `labelApproaching`, and
  `subdivide` in both engines. `sqrt` is IEEE-754 correctly-rounded (unlike `log`), so JS/C#
  stay bit-identical; the median-vol readout is order-independent. Reference 0.011 (~1.1%/bar)
  was calibrated to the demo median, so the demo is preserved: effThr varies 5.3–6.8% across
  demo symbols yet the only demo fixture change is `subwaveGroups 20→19` on two symbols (stages,
  signals, pivots, confidence all identical). Fuzz stages shifted as intended (real vol
  differences). The `marginal_turn` fix-#4 case was rebuilt as a finely-stepped (~1%/bar) series
  so it still lands at ~5.7% effThr and exercises the turn buffer. Both fixture sets re-captured;
  build 0/0; smoke+fuzz 40 + 154 + 605 cases, 0 failures. Branch
  `session/2026-07-14-vol-normalize`.
- **2026-07-14 — Data-snooping discount on impulse fit (HTML v1.11.0 · Windows v1.7.0).**
  Review finding #6: `labelImpulse` returns the best-scoring of all 6-pivot windows with no
  penalty for how many were searched (best-of-N selection bias → false positives). The chosen
  impulse now carries `Candidates` (count of *valid* windows it beat), and the impulse-branch
  pattern-fit is discounted by `min(0.15, 0.05·log2(Candidates))` — Bonferroni-flavored, zero
  for a lone candidate. Which structures are detected is unchanged; only fit is tempered. In the
  demo set the 7 completed-impulse cases each had 2 valid windows, so their fit dropped exactly
  0.05 (all still "strong"). `Math.Log2`/`Math.log2` agree to full precision here (log2(2)=1);
  both fixture sets re-captured; build 0/0; smoke+fuzz 40 + 154 + 605 cases, 0 failures. Branch
  `session/2026-07-14-snoop-penalty`.
- **2026-07-14 — Wave-5 turn confirmation buffer (HTML v1.10.0 · Windows v1.6.0).** Review
  finding #4: `labelApproaching` accepted the turn into wave 5 on a single tick past the wave-4
  pivot (`currentPrice > q4`). It now requires the move to clear q4 by `q4 · (pct/100) · 0.33`
  — about a third of a pivot-sized reversal (~2% at the default 6% threshold), which stays
  inside the "no new pivot printed yet" regime. `pct` is threaded into `labelApproaching` in
  both engines. No demo symbol sits in that margin, so demo behavior is unchanged (the demo
  fixture diff is only the one-time `ensure_ascii=False` character normalization); a new crafted
  fuzz case `marginal_turn` (wave-4 low confirmed by a +7% rebound, then a pullback to +1% above
  q4) exercises the buffer — it now stages "other", not "approaching". Both fixture sets
  re-captured; build 0/0; smoke+fuzz 40 + 154 + 605 cases, 0 failures. Branch
  `session/2026-07-14-turn-buffer`.
- **2026-07-14 — Fuzz / property parity harness (test infra; no app version change).** Review
  finding #2: engine parity was verified only on the 40 demo symbols, so a floating-point
  divergence at a zigzag threshold boundary on some other input could go unnoticed. Added
  `make_fuzz_fixtures.py` (≈150 seeded random walks across a wide volatility range + adversarial
  shapes — constant, 2-point, monotonic ramp, spike, sawtooth, near-threshold oscillation —
  captured from the JS engine) and `Fuzz.cs`, which (1) replays them against `Core.cs` for
  cross-engine parity on random inputs and (2) checks oracle-free invariants (fit ∈ [0.1,0.95],
  strength matches fit, signal ∈ {BUY,SELL,HOLD}, pivots ordered/in-range/alternating,
  only-last-provisional, subwave indices in range, w5target iff approaching) on both the
  replayed cases and a fresh 600-case C# random+degenerate sweep for crash-resistance. `dotnet
  run --project TW/smoke` now runs both suites: 40 demo symbols + 153 fuzz + 605 swept cases,
  ~22k checks, 0 failures — no degenerate input crashed. Also set `ensure_ascii=False` on the
  capture scripts so regenerated fixtures diff cleanly. Engine untouched. Branch
  `session/2026-07-14-fuzz-parity`.
- **2026-07-14 — Synthetic-data badge on the Explore chart (HTML v1.9.0 · Windows v1.5.0).**
  Review finding #7 (corrected scope): only Demo mode synthesizes OHLC — `ohlcFromCloses` /
  `OhlcFromCloses` model open/high/low from the close series, so the wicks aren't real intraday
  range. Live providers (Twelve Data, FMP, Alpha Vantage, Finnhub) return true OHLC, so there
  are no close-only *real* providers feeding fabricated wicks (my original review overstated
  that). The synthetic case was disclosed only in the small caption; both apps now draw a
  prominent amber "SYNTHETIC DATA" badge on the candle chart in Demo mode. Verified: C# build
  0/0; smoke unaffected (engine untouched); headless Edge screenshot confirms the HTML badge
  renders top-left without overlapping the candles. Branch `session/2026-07-14-synthetic-ohlc`.
- **2026-07-14 — "Confidence" relabeled "pattern fit" in both apps (HTML v1.8.0 · Windows
  v1.4.0).** Review finding #1: the 0–95% score is a structural fit score (how cleanly price
  matches an Elliott template), not a calibrated probability, and the name "confidence"
  overstated it. Relabeled everywhere user-facing — cards and detail badge read "NN% fit", the
  sort options and strength caption say "pattern fit", and both disclaimers now state it is not
  a probability (added a tooltip on the fit bar/badge in the HTML). The score and all engine
  math are unchanged: the internal field stays `confidence`/`Confidence`, so the fixture suite
  is untouched (build 0/0; smoke 40 symbols / 1,718 checks / 0 failures; a headless Edge load
  confirms the page still analyzes and renders). Branch `session/2026-07-14-relabel-fit`.
- **2026-07-14 — AutoSync fixed to run on this machine; scripts made path-portable.** This
  laptop (`%USERPROFILE%\Desktop\TideWatch`) is now the only machine used for the project; the
  other one is retired. `autosync.ps1` had the retired machine's repo path hardcoded
  (`C:\Users\<old account>\…`), so the scheduled task fired but the script died at `Set-Location`
  (an error `LastTaskResult`). Both `autosync.ps1` and `register_autosync_task.ps1` now derive
  the repo root from `$PSScriptRoot` (the script's own folder), so they self-configure wherever
  the repo lives — no machine-specific paths left to drift. The existing "TideWatch AutoSync"
  task here already targets the correct `autosync.ps1`, so no re-registration was needed
  (a non-elevated overwrite is denied anyway — re-run `register_autosync_task.ps1` from an
  elevated shell only when setting up fresh). Verified by running `autosync.ps1` directly: it
  resolves the repo, commits, and pushes the current branch. No app changes; versions unchanged
  (HTML v1.7.0 · Windows v1.3.0). Branch `session/2026-07-14-autosync-thismachine`.
- **2026-07-14 — Repaint guard on signals (HTML v1.7.0 · Windows v1.3.0).** The zigzag's last
  pivot is always provisional (it moves as new bars print), yet the actionable signal was
  computed on all pivots including it — so a call could silently repaint. Added a `tentative`
  flag (`Tentative` in C#), set when the same signal computed on **confirmed** pivots only
  would differ from the all-pivots signal; when set, `wavePosition` is suffixed "· unconfirmed"
  so the card shows it. Stage detection already used confirmed pivots; this extends the same
  discipline to the signal. Confidence and structure detection are unchanged. In the demo set
  the 11 tentative symbols are exactly the 11 forming-count (wave-2, conf 0.45) calls — the
  reads that inherently lean on the current swing. Verified: build 0/0; smoke 40 symbols /
  1,718 checks / 0 failures (the `tentative` field was captured from the JS engine via a
  headless Edge pixel-grid run — see the v1.6.0 note on fixture capture without Playwright);
  a headless HTML run
  confirms the "· unconfirmed" marker appears iff `tentative`. Branch
  `session/2026-07-14-repaint-guard`.
- **2026-07-14 — Signal strength and confidence unified (HTML v1.6.0 · Windows v1.2.0).**
  Fixed a case where the qualitative strength label and the numeric confidence could
  contradict each other — a forming wave-2 entry read "Moderate" at 0.25 confidence, *below* a
  "Low" HOLD at 0.30. `strength` is now derived purely from `confidence` in both apps
  (`strengthFromConfidence` / `StrengthFromConfidence`; thresholds 0.65 / 0.40, chosen in the
  confidence gaps so the label distribution is unchanged), and forming-count directional calls
  now score a moderate 0.45 instead of the 0.25 baseline. Structure detection and
  impulse/approaching confidence are unchanged. Both engines still agree: the C# smoke suite
  passes (40 symbols, 1,678 checks) with only the 11 forming-count confidences updated
  0.25→0.45, and a headless run of the HTML engine confirms `strength == bucket(confidence)`
  for all 40 demo symbols. Branch `session/2026-07-14-unify-conviction`.
  *(Fixtures were regenerated analytically rather than via Playwright — Python/Playwright isn't
  installed on this machine — which is exact here because the only changed output is a pure
  function of the unchanged, already parity-verified confidence. Re-run `make_fixtures.py` on a
  box with Playwright to reconfirm from the browser.)*
- **2026-07-14 — Renamed folder `tide-watch` → `TideWatch`; workflow paths fixed.** Renamed
  the on-disk folder to `TideWatch` and corrected the stale `%USERPROFILE%\Desktop\TideWatch`
  paths in `autosync.ps1` and `register_autosync_task.ps1` to the real location
  `C:\Users\<old account>\Desktop\Scripts\TideWatch` (the "TideWatch AutoSync" task must be
  re-registered with this corrected path). **The GitHub repo is still named `tide-watch`
  (remote unchanged) — renaming it is deferred for now.** Separately, the parent `Scripts`
  folder was placed under its own **local-only** git workflow (each script in its own folder,
  same session-branch + autosync pattern); TideWatch remains its own independent repo. No app
  changes; versions unchanged (HTML v1.5.0 · Windows v1.1.0).
- **2026-07-14 — Self-check progress bars in both apps (HTML v1.5.0 · Windows v1.1.0).**
  Surveyed both apps for long operations without progress feedback (branch
  `session/2026-07-14-progress-bars`). The Discover and Watchlist scans already had progress
  bars in both apps; the gap was the connectivity self-check, which probes 4 live providers
  at up to ~12s each with no indication of where it is. Both self-checks now show a
  step-counted progress bar (`k/N · current step`) reusing each app's existing scan-bar
  styling (HTML `.pbar`; Windows custom-drawn panel matching `MainForm`). Explore's single
  chart fetch was evaluated and deliberately left with its text "loading…" status — one
  indeterminate request has no measurable fraction. Engine untouched; smoke suite passes
  unchanged.
- **2026-07-14 — Tidewatch for Windows v1.0.0 (C# port).** Ported the whole app to a native
  .NET 8 WinForms desktop app under `TW/` (branch `session/2026-07-13-csharp-port`). Engine
  ported bit-for-bit — a 40-symbol fixture suite captured from the JS engine (1,678 checks:
  pivots, stages, signals, confidence, sub-waves, rules) passes with 0 failures. All three
  modes, five providers, detail wave chart with layer toggles, Explore candles + SMA/log,
  changelog dialog, connectivity self-check, prefs + obfuscated key storage in
  `%APPDATA%\Tidewatch`. Verified by launch + screenshot at 1280×800 and the 880×620
  minimum size. The HTML app is untouched at v1.4.0 and remains the phone deliverable.
- **2026-07-13 — Imported to the Windows machine & put under version control.** Copied
  v1.4.0, initialized git + private GitHub repo (`tide-watch`), added the
  branch-aware autosync task ("TideWatch AutoSync", every 30 min + at logon), adopted the
  session-branch workflow, and wrote this handoff doc from a read of the file. No app
  changes; the in-app CHANGELOG still ends at v1.4.0 (2026-06-19).

*Current as of 2026-07-14. Versions: **HTML v1.12.0 · Windows v1.8.0.***
