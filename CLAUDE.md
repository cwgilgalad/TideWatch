# TideWatch — Project Handoff & Preferences

**Current versions: HTML app v1.30.0 (`APP_VERSION`) · Windows app v1.26.0
(`<Version>` in `TW/source/Tidewatch.csproj` — `AppInfo.AppVersion` reads it off the assembly,
so bump the csproj and nothing else).**
*(Keep this doc updated with every change — version table, CHANGELOG.md, affected sections.)*

TideWatch ranks stocks by momentum and counts their Elliott waves, so the two readings can be studied
together (since v1.29.0 / v1.25.0). It ships in two forms:

- **`tidewatch-elliott-scanner.html`** — the original single self-contained HTML app, the
  **phone-side deliverable**. Began life in a Claude.ai chat on a phone (built
  2026-06-19, v1.0.0→v1.4.0 in one sitting), imported into this repo on 2026-07-13.
- **TideWatch for Windows** (`TW/`) — a native .NET 10 WinForms port for the desktop, added
  2026-07-14. Same engine (verified bit-for-bit against the JS via a fixture suite), same
  three modes, same providers. Run it from `TW\publish\Tidewatch.exe` (self-contained
  single-file build; no .NET install needed — the internal assembly/namespace stayed
  `Tidewatch` for continuity).
- **Open source, MIT (since v1.26.1 / v1.22.1, 2026-11-25).** The public repository
  `cwgilgalad/TideWatch` is canonical once it exists. The private history before its first commit,
  with the pinned tape, becomes `TideWatch-archive`. Four standing rules:
  1. **Never push the archive's history to the public repository.** `docs/make_public_repo.py`
     builds the public first commit and proves nothing private is in it; it lives in the archive
     only.
  2. **A released exe comes only from `.github/workflows/release.yml`.** It signs through SignPath
     Foundation once the repository has `SIGNPATH_ORGANIZATION_ID`. Never attach a laptop build.
  3. **Keep the README's code signing policy, privacy statement and uninstall steps true.**
     SignPath requires them. A change that makes the app send data anywhere new must update the
     privacy statement in the same commit.
  4. **The publisher is Varangian Forge (since v1.22.2, 2026-11-26), and no personal name goes in
     any tracked file.** It is the name in `LICENSE`, in the exe's Company and Copyright, and on
     commits, with the GitHub no-reply address as the email. **It is also the author, wherever an
     author is named (since v1.24.0 / v1.28.0, 2026-12-30):** `AppInfo.Author` in C#, `APP_AUTHOR` in
     JS, the README, the guide. `Smoke.cs` fails if they differ. The README's signing-policy roles
     keep the GitHub account, because SignPath asks who holds them. Write "the author" or "the owner" in
     prose, and `<you>` or `$HOME` in paths. `make_public_repo.py` reads the private names from the
     history at run time and refuses to export a file that contains one, or any
     `X:\Users\<someone>` path.

---

## How I like to work

*(The same standing rules as the author's other projects.)*

- **I work primarily in Claude Code CLI with PowerShell on the Windows laptop now,
  but responsive design stays a priority.** The app is a single HTML file
  precisely so it opens anywhere, phone included — every change should be checked at a small
  viewport (no horizontal scroll, cards reflow, touch-sized controls), not just on desktop.
- **I direct in plain words; you do the whole loop** — edit, verify, hand back, update this doc.
- **Work on session branches, merge on success — every edit, no exceptions.** Before making
  any change in a session (code or docs), create `session/<yyyy-mm-dd>-<short-topic>`. When the
  session's changes verify, merge into `main` with `--no-ff` and delete the branch. The merge is
  what pushes — see the shared conventions at the bottom. If they don't verify, abandon the
  branch. **The branch is not backed up anywhere while you are on it**; the autosync task that
  used to do that pushed half-finished work and was removed on 2026-08-10.
- **Keep the HTML app a single file.** No build step, no external JS dependencies, fonts
  embedded as data URIs (the file's giant lines are the WOFF2 base64 — don't reflow them).
  A strict offline Demo mode must always work with no network and no key — in both apps.
- **The two apps must stay in analytical agreement.** If the engine changes in either, port
  the change to the other, re-capture BOTH fixture sets from the JS
  (`TW/smoke/make_fixtures.py` for the 40 demo symbols, `TW/smoke/make_fuzz_fixtures.py` for
  the random/adversarial cases), and re-run the C# smoke suite until it passes.
- **No signal reaches the app before it has passed both rounds of the test (since 2026-12-30).** A new
  setup type, filter, score, label, ranking or combination may be *shown* as a fact about the chart. It
  may not be called strong, better, likely or an edge, or sorted "best first", until it has:
  1. **a rule written down first**, in its own protocol file, with the pass marks in it;
  2. **round one:** beaten the average stock after costs on Panel A (466 US stocks, 1990–2015);
  3. **round two:** done it again, once, on prices it was not chosen on.

  A fail is reported as a fail, and the app says so where it matters. The kit, the steps and what each
  dataset has already been used for are in **`TW/signal-test/README.md`**. `engine_study.py` is not a
  substitute: it reads the 40 stocks the engine was built with.

## The app — what it is

- **Purpose:** scan a universe of stocks for Elliott Wave impulse structures — find charts
  "approaching wave 5" (waves 1–4 in place) or with wave 5 complete — and present them as
  ranked cards with SVG candle charts, wave labels, and Fibonacci analysis.
- **Three modes** (`data-mode`): **Discover** (scan a universe), **Explore** (single-symbol
  deep dive with zoomable chart), **Watchlist** (track a custom list).
  **Explore draws the count (since v1.23.0 / v1.19.0):** it runs `analyze` on the loaded window,
  with the rail's threshold and depth, and overlays the display structure on the candles. There is a
  call line with **Full analysis** (the detail drawer for that window), a **Waves** toggle, and
  data-check jumps at their own bar. The first view and **Fit** frame the whole count: `exFrame`
  in JS, `FitRecent` in C#. The window is Explore's, so its count can differ from a card's 240
  sessions.
- **Universes:** Dow 30 (bundled), Large-cap sample (bundled), Momentum leaders and Penny stocks
  (both built from Massive), Custom list.
- **Stage filter:** Any stage · Approaching wave 5 · Wave 5 complete. Sort by Direction,
  pattern fit, momentum rank, risk/reward, or Symbol. There is no sort by track record on purpose.
- **Patterns with a record, never a rating (since v1.30.0 / v1.26.0).** On screen the engine's BUY /
  SELL / HOLD read **Bullish / Bearish / No setup** (`patternWord` / `PatternRecord.Word`), and a
  rationale says what wave theory expects next, never what to do. The Strong /
  Moderate / Low labels of v1.29.0 and before are gone from both engines, because the longer test did not find the edges they
  claimed. **Do not bring them back under another name.** Each kind of setup has two records:
  - `CALIBRATION` / `Engine.Calibration`: 40 stocks, 2021–26. **Measured, never tuned**:
    `py TW/smoke/engine_study.py --calibrate` prints both blocks, and every study run says whether they
    are CURRENT or STALE. **Any engine change makes them stale.** Re-measure, paste into both engines,
    re-capture the fixtures.
  - `LONG_RECORD` / `PatternRecord.Long`: 466 stocks, 1990–2015, copied from
    `TW/signal-test/results/panel-a.json`. **An engine change makes this one stale too**: re-freeze the
    kit's engine and re-run `study.py` on Panel A (the kit's README says how).

  Both are shown on the card with "Surviving stocks only", and in full in the detail view. `found` gives
  each kind its own words, because the tests did not end the same way for all ten. Every printed word
  is in the engine and pinned by `record_fixtures.json`. `confidence` is still there, as "Fit", and
  decides nothing.
- **The 200-day trend (since v1.30.0 / v1.26.0) is background only:** `trendOf` / `PatternRecord.Trend`, a
  sentence in the detail view and a CSV column. No filter, sort or colour, and `analyze` never sees it:
  calls that agreed with it were tested and showed no edge.
- **Data providers** (user picks one; API key entered in-app, stored obfuscated in
  localStorage — never baked into the file):
  - Demo — synthetic, offline, unlimited (`generateDemoSeries`, seeded PRNG `mulberry`)
  - Twelve Data — free 800/day · 8/min (incl. batch fetch `fetchTDBatch`)
  - **Massive** (formerly Polygon.io, since v1.26.0 / v1.22.0) — free 5/min, no daily cap,
    end-of-day, 2 years, split-adjusted; key as `apiKey`. Its grouped daily (one request, every US
    stock's day) builds the **Penny stocks · under $5, liquid** universe, cached for the day; the
    scan then runs on any source.
  - Financial Modeling Prep — free 250/day, via its `/stable` API since v1.18.1 / v1.14.1
  - Alpha Vantage — free 25/day; a free key gets the latest 100 sessions, not split-adjusted
  - Finnhub — price history (`/stock/candle`) needs a paid plan; kept for paid keys
- **Live quotes on cards (opt in, since v1.26.0 / v1.22.0).** After a scan, one request per match
  at the source's pace: `QUOTE_URL` / `QUOTE_PARSE` in JS, `Providers.ParseQuote` in C#. The live
  price is read against the count's own levels by `quoteRead` (JS engine) / `LiveQuote.Read`
  (`Core.cs`). Practitioner output: it never feeds the analysis. Massive's free plan has no quotes.
- **Analysis pipeline** (all in the page script): `zigzag` pivot detection →
  `fitPattern`/`evalImpulseWindow` impulse fitting → Elliott rule checks (`rulesHTML`) →
  `fibCloseness` Fibonacci confluence → `signalFromStructure` → confidence-ranked cards.
- **Self-check:** `runSelfCheck` runs the analyzer against generated fixtures in-app —
  the app's own test suite. Run it after any change to the analysis code. It lives in the
  rail's **Sources & self-check** section (moved there in v1.14.0; it had been nested inside
  the Data source section, two disclosure levels deep, which is one too many for a diagnostic).
- **In-app changelog:** the `CHANGELOG` array next to `APP_VERSION`. To record a change:
  bump `APP_VERSION` (semver), prepend a `{v,date,tag:'current',notes:[...]}` entry, and
  drop `tag:'current'` from the prior entry. The header version pill opens the changelog.
  **This is the app's version bookkeeping — keep it in step with this doc's Changelog.**
- **UI:** dark theme, Space Grotesk embedded, mobile viewport, responsive cards.
- **Palette (since v1.16.0 / v1.11.0) — synthwave ground, trading-desk discipline.** Violet-black
  ground `#080611` (it was `#0a0e14`), electric cyan `--trace` and magenta `--neon`. Three rules,
  and they are the reason it stays a tool: (1) **neon lives on chrome only** — wordmark, primary
  action, active tab, focus ring, version pill, chart traces; never on body copy and never on a
  number someone reads off a card; (2) the ground stays dark and **low-chroma**, so the data is the
  only saturated thing on screen; (3) **magenta is the brand accent and is never `--sell`** — sell
  is a red that leans coral, so gain and loss cannot trade places in a glance. Contrast against the
  ground: `--txt` 17.4:1, `--muted` 6.3:1, `--faint` 5.1:1 (4.7:1 on a card). **`--faint` was
  #5d5285 (2.9:1) until v1.21.0 / v1.17.0.** It was meant for axis furniture only, but it ended up
  carrying stops and targets, dates and help text, so the token itself now passes AA. **Any text
  colour must be at least 4.5:1 on `--panel`.**
- **Prices go through ONE formatter (since v1.21.0 / v1.17.0):** `fmtPrice` in the JS engine
  (`money()` in the UI delegates to it) and `Fmt.Price` in `Core.cs`. That means two decimals from
  $1, four below $1, and four significant figures below a cent. **Never `toFixed(2)` or `"0.00"`
  on a price again**, because that is how every sub-cent price printed "$0.00". `Smoke.cs` pins
  C# to the JS strings, and the soak's penny slice fails on "$0.00".
  **C# rounds the way JS does (since v1.18.0): `Fmt.ToFixed` is `toFixed`, exactly.** .NET's `"F"`
  format rounds an exact binary tie to even (11.125 → "11.12"; JS prints "11.13"), and its custom
  formats round a 15-digit approximation (`"0.0"` turns 9.995, really 9.99499…, into "10.00"; JS
  prints "9.99"). So **any C# number whose HTML twin is printed with `toFixed` goes through
  `Fmt.ToFixed`**, never `"F2"` or `"0.0"`.
- **Data checks (since v1.22.0 / v1.18.0): facts about the tape, never inputs to the count.**
  `tapeCheck` in the JS engine and `Tape.Check` in `Core.cs` report:
  - one-day jumps of ×1.4 either way: the size of a split, and what an unadjusted split looks like;
  - the median dollar volume of the last 20 sessions;
  - zero-volume days (halts);
  - the $5 penny line.

  `analyze` never reads them, so **no engine fixture and no calibration count moves with them**.
  They drive the *Jump* / *Thin* / *Penny* badges, the detail's *Data check* section and two filters
  (liquidity, default $250k a day; hide jumps, default off). Both scan paths run **one filter
  chain**: `filterMiss` in JS, `FilterMiss` in C#. **A source that sends no volume is never hidden
  for liquidity.** Every scan fetch keeps volume: `v` in JS, `SeriesPoint.V` in C#, NaN when absent.
  The ×1.4 rule was measured on the pinned tape. It flags 16 of 50,094 real days and catches 99.9% of
  planted unadjusted splits. `TapeSuite.cs` and the soak both pin the 16, so if the rule changes the
  number in both engines' comments changes with it. The C# `Theme`
  class mirrors the CSS `:root` block — **keep the two in step**; GDI+ has no cheap text-shadow, so
  the Windows app carries the palette and the primary button's gradient and does not chase the glow.
- **Momentum (since v1.29.0 / v1.25.0): which stocks, beside the count's where.** The price change
  from 252 to 21 trading days ago, latest month left out, ranked as "ahead of N%" of a list, in
  fifths. In JS the pure part is the momentum block at the end of the engine script (`momentumOf`,
  `momentumView`, the words, the exchange calendar) and the providers' part is `marketFromGrouped`,
  `buildMarket`, `momentumFor`; in C# it is `Momentum` in `Core.cs` and the same names in
  `Providers.cs`. **Standing rules:**
  - `analyze` never sees it, and there is **no combined score**. No engine fixture and no calibration
    count may move with it; if one does, something is wired wrongly.
  - The wave engine reads the last 240 sessions of the 260 a Twelve Data scan loads: `waveBars` /
    `WaveBars`. Anything that calls `analyze` on scan data goes through it.
  - A rank depends on its list, so it is worked out when results are **drawn** (`momView`,
    `RefreshViews`), never stored at scan time. The momentum chips filter the results on screen.
  - Plain ink, one lit block of five. Never `--buy` / `--sell`: a high rank is not a buy.
  - Every printed word is in the engine and pinned by `momentum_fixtures.json`. A wording change means
    re-capturing it and changing both apps.
  - The market list is `tidewatch:market` + `tidewatch:common` in the browser, `market.json` +
    `common.json` on Windows: rebuilt at most daily and every 30 days. Only the cursor of Massive's
    `next_url` is used, never the address, because the key is added to it.
  - An analysis's own `momentum` field is the older RSI reading of wave 5 against wave 3. The UI calls
    it RSI; the field keeps its name because `practitioner_fixtures.json` has it.
- **The practitioner layer (HTML v1.15.0, Windows v1.11.0).** Additive output beside the count:
  a thesis stop and a rule invalidation as separate rows, Fibonacci as prices, RSI at wave 3 vs
  wave 5, Elliott's guidelines as dots (never ✓/✕ — a guideline miss is legal, a rule miss is not),
  the 2–4 trend channel as an opt-in chart layer, the runner-up count, and a target **withheld with
  a reason** when the projection runs at or below zero. **None of it feeds signal,
  confidence, stage or the rule checks, and none of it touches `w5target`** — that is what keeps the
  two apps in analytical agreement and the engine fixtures passing un-recaptured. It lives in
  `Core.cs` (class `Practitioner`) on purpose: `Smoke.csproj` compiles `Core.cs` (and, since
  v1.22.0, `Providers.cs` and `AppInfo.cs` for the provider parsers) and no UI file, so logic parked
  in a UI file is logic no test can reach.
- **Layout (since v1.14.0 / v1.10.0 — the UX revamp).** Both apps are **two-pane**: a control
  rail beside a results pane, each scrolling on its own, so the results are visible while you
  work the controls. The HTML app was one column before this, and the numbers are why it
  changed — the control block ran 698px on a desktop and 1450px on a phone, so results began
  at y=1091/y=1995 and Scan sat at y=858/y=1692. **Keep these four rules when adding controls:**
  (1) a new control goes in one of the rail's titled `<details class="sect">` sections, grouped
  by JOB, never in a flat list; (2) the one-line gist is the `help`, and anything longer goes
  behind the `?` — `<details class="why">` in HTML, the `why:` argument to `Field()` in C#;
  (3) the primary action never enters the scroll (`.rail-act`, and a fixed bottom bar under
  1000px); (4) below 1000px the rail stacks above the results — re-measure the phone viewport,
  don't assume.
  **The rail width is a `clamp()`, not two breakpoints (since v1.16.0):** `clamp(296px,25vw,360px)`
  reproduces the previously measured widths exactly where they were measured — 360 at ≥1440, 320 at
  1280, 296 at ≤1184 — and interpolates between, so dragging a window narrower no longer snaps.
  Below 1140px the section hint (`.sect>summary .sum`) is hidden rather than shrunk: truncated to
  "limits, connectiv…" it told nobody anything, and the words survive inside the open section.
- **Balance: the results grid is capped to what it can honestly fill (since v1.17.0 / v1.12.0).**
  The HTML grid uses **`auto-fit`, never `auto-fill`** — `auto-fill` keeps every column a wide pane
  *could* hold even when nothing is in them, which pinned a sparse result set at its minimum width
  against the left edge and left the rest of the pane empty (measured at 1366×768: 76% dead at one
  match, 50% at two). `renderGrid` sets `--n` to the result count and the grid's `max-width` is
  `calc(var(--n) * var(--cardmax) + gaps)`, so a lone card grows to 340px and the row centres,
  while **at four matches and up the layout is byte-for-byte what it was** — same columns, same
  widths. If you add a render path that fills `#grid`, it must set `--n` too, or a single card will
  stretch the full width of the pane. The empty state is centred (`margin-inline:auto`) for the
  same reason; its 640px cap is a reading measure and stays.
  **`auto-fit` and the cap are load-bearing for each other** — do not remove one and keep the
  other. `auto-fit` collapses the empty tracks; the cap is then the only thing stopping a lone
  card stretching the whole pane. A consequence: they cannot hold a constant card width while the
  count is below a full row, so **while a scan is streaming the grid wears `.streaming`**, which is
  `auto-fill` and uncapped (the pre-v1.17.0 layout, constant width, nothing moving). `renderGrid`
  toggles it from the busy flag and `setBusy(false)` calls `renderGrid` once so the balance lands
  when the count is final. The track size is `--track`, declared once and overridden by the
  breakpoints — do not restate `grid-template-columns` in a breakpoint again. In single-column
  layouts the cap is switched off (`max-width:none`), or a one-match scan draws a narrower card
  than every other scan.
  **The Windows `CenterGrid` mirrors all of it**: it no-ops while `_busy` and is called from
  `SetBusy(false)`, and it measures the card's own `Width + Margin.Horizontal` rather than
  assuming a slot size.
  **The rail is a `SplitContainer` (since v1.13.0), not a `Dock = Left` panel.** It was pinned at
  336px with no way to reclaim it. `FixedPanel.Panel1`, minimums 250 and 360, width and folded
  state in `prefs.json` (`RailW` / `RailHidden`), Ctrl+B to fold, View ▸ Reset the layout to undo.
  **Its geometry is set from a one-shot `SizeChanged`, never at construction** — that is the
  landmine a sibling project's notes name first, it throws on a real render only,
  and that project's `Split` helper is the pattern this follows.
  **The Windows app centres instead of growing**, because a `CardControl` is a fixed 330×262 (196 until v1.26.0):
  `CenterGrid()` pads the `FlowLayoutPanel` by half of what the row does not use, capping the
  column count at the number of cards present, on `ClientSizeChanged` (a scrollbar changes the
  usable width without changing `Size`) and guarded against re-entry. **Its empty state is
  deliberately not centred** — padding a `Dock = Top` Label collapses its Width to 100; see the
  note in `FitEmpty` before trying it again.

## Files

| File | Role |
|---|---|
| **`tidewatch-elliott-scanner.html`** | The HTML app — source and deliverable are the same file (~295 KB, ~3,100 lines; three `<script>` blocks: the engine first — the block containing `EWT ENGINE`, ending `window.EWT = {…}` — then providers + main app). |
| `TW/source/*.cs` + `Tidewatch.csproj` | The Windows app. `Core.cs` = engine (exact JS port, incl. mulberry32 PRNG); `Providers.cs` = the 5 data providers; `Universes.cs`, `Storage.cs` (prefs + obfuscated keys + daily quota ledger + the market list under `%APPDATA%\Tidewatch`, all written atomically with a `.bak` fallback), `Theme.cs` (incl. the process-wide font cache — **fonts from `Theme.Disp`/`Theme.Mono` are borrowed, never dispose them**), `Charts.cs` (wave + candle GDI+ charts, shared `Axis` time-axis helper), `CardControl.cs`, `MainForm.cs`, `DetailForm.cs`, `Dialogs.cs` (changelog + sources/self-check), `AppInfo.cs` (version + changelog), `Program.cs` (global exception handling → `errors.log`). |
| **`TW/source/Menus.cs`** | The menu bar (File / Scan / View / Help) and **the one table every keyboard shortcut is read out of** (2026-09-02). `MainForm` is `partial` for it. The menu items, `ProcessCmdKey` and the Help ▸ Keyboard shortcuts window all read `Keys_`, so a key cannot be handled without being listed or listed without being handled. **`ToolStripMenuItem.ShortcutKeys` throws on any key without a modifier** — bare `Esc`, which is Stop, took the app down on the first real launch with a clean build and 29k green checks behind it; the menu offers the key and prints it as text if WinForms refuses it. |
| `TW/smoke/` | Fixture-based smoke + fuzz suite. `make_fixtures.py` captures ground truth from the JS engine via headless Edge (Playwright) into `fixtures.json` (40 demo symbols); `make_fuzz_fixtures.py` captures ~150 seeded random/adversarial series into `fuzz_fixtures.json`. `Smoke.cs` replays the demo fixtures against `Core.cs`; `Fuzz.cs` replays the fuzz fixtures (cross-engine parity on random inputs) **and** runs oracle-free invariants + a 600-case C# crash-resistance sweep. One `dotnet run` executes every suite — smoke, fuzz, practitioner, planted, format, tape, momentum, record and guide (~80k checks). **Since v1.19.0 the fuzz set ends with 25 DATED cases** (their own RNG, appended so every earlier case stays byte-identical): dates feed the calendar-anchored volatility window, and fixtures record `w5date`/`w4date` — the only cross-engine check dates have. |
| **`TW/smoke/make_practitioner_fixtures.py`** + `practitioner_fixtures.json` + `PractitionerSuite.cs` | **Practitioner-layer parity (2026-08-13).** The two engine fixture sets were captured before the layer existed and are **deliberately never re-captured** — their passing unchanged is the proof that adding the layer did not move the preferred count. So the layer has its own oracle, because it emits numbers a person puts an order at (stop, invalidation, target, R:R, fib prices, RSI) and `Fuzz.cs`'s invariants only catch an *impossible* value, never the two apps disagreeing about which *possible* value is right. Three corpora: the 40 demo symbols, every series already pinned in `fuzz_fixtures.json` (**read out of that file, never regenerated**, so it stays byte-identical), and two hand-built bearish counts that project through zero — the withheld-target branch, which neither other corpus reaches. ~6.8k checks. Re-run the capture only if the **JS practitioner layer** changes. |
| **`TW/smoke/yahoo_soak.py`** | **The real-tape soak** (2026-08-12). The other two suites ask *do the two apps agree?* — this asks *is the engine sound on data nobody generated for it?* Daily closes pulled from Yahoo's public chart endpoint, fed to `window.EWT.analyze` in headless Edge, checked against oracle-free invariants: there is no oracle for "the right Elliott count", but a great deal must hold regardless of what the count turns out to be. It is a **soak, not a fixed suite** — every round takes a fresh random window of each symbol's history and a fresh random parameter set, and it runs until N consecutive rounds find nothing, because a bug needing one particular window is found by running more windows. `--cache-only` re-runs offline on the pinned tape. It earned its keep on its first run (see the v1.15.0 CHANGELOG entry). |
| **`TW/smoke/PlantedSuite.cs`** | **The one suite with a real oracle (2026-11-20).** Plants 1,200 textbook impulses (complete and approaching, three noise levels) and requires each to be found at *exactly* the planted bars; plants rule-breakers (wave 4 into wave-1 territory, wave 2 past the origin) that must never pass; re-analyzes every chart at 0.0001×–1000× its price and requires identical decisions (the property penny-stock support rests on). Runs inside `dotnet run --project TW/smoke`. Legs are drawn so the planted pivots are the true extremes — it tests the labeling logic exactly, not robustness to noise. |
| **`TW/smoke/make_tape_fixtures.py`** + `tape_fixtures.json` + `TapeSuite.cs` | **Data-check parity and oracle (2026-11-23).** The capture builds 91 edge cases from a fixed seed: exact ×1.4 thresholds and a hair either side, halts, invalid and missing volumes, the median's odd and even branches, one-bar series, sub-cent prices. It stores the inputs with the JS `tapeCheck` output, plus the UI's words for a jump, a dollar volume and a split. `TapeSuite.cs` replays them exactly. It then plants 7,600 splits (3:2 to 1:50) into the pinned real tape: each must be flagged at its own bar whenever the rule says so, must raise no flag anywhere else, and must be named by its ratio when the split day's own move is small. It pins the clean tape's 16 flags. Since v1.24.0 it also pins the scan memory (`scanRecord` on real analyses, `scanDelta` on every branch), and since v1.26.0 the provider parsers: 71 replies covering the quotes, Massive bars, penny lists, the URL window, demo quotes and `quoteRead`. Re-run the capture only if `tapeCheck`, the scan memory, a provider parser or their words change. |
| **`TW/smoke/make_momentum_fixtures.py`** + `momentum_fixtures.json` + `MomentumSuite.cs` | **Momentum parity (2026-12-30).** The year's return at the lengths where the rule changes, every reason a stock has no rank, ranks at the edges of the fifths, every sentence both apps print, Demo's made-up year and market, the exchange calendar 2020–2035 (checked against the exchange's own 2024–2027 holidays), the market list built from Massive's reply shapes, and what each source yields. It also proves the count is the same with 260 sessions loaded as with 240. ~6.6k checks. Re-run the capture only if the momentum code or its words change. |
| **`TW/smoke/make_record_fixtures.py`** + `record_fixtures.json` + `RecordSuite.cs` | **What the apps say about a pattern (2026-12-30).** The word for its direction, both records of all ten kinds with every sentence made from them, and the 200-day trend at its edges, captured from the JS and replayed against `PatternRecord` in `Core.cs`. It also holds the longer record to the test's own `panel-a.json`, and fails when a wording does not fit its 95% range. Re-run the capture only if a record, its words or the trend change. |
| **`TW/signal-test/`** | **The two-round test a new idea has to pass (2026-12-30).** The protocols written before each result, the frozen engine (v1.26.2) with its hash, the tools, their tests, and the results of both rounds. Start with its `README.md`. No price data is in it: the public sets are fetched, and Tiingo's stay on the laptop. |
| **`TW/smoke/engine_study.py`** | **A report, not a test (2026-11-20).** Asks whether the output is *worth anything*: base rates on real tape vs zero-drift random walks, walk-forward forward returns by signal/setup type/stage (no look-ahead, per-symbol means then ± s.e. across symbols), trading the practitioner layer's own stop/target, the repaint rate of confirmed pivots, the evidence counts, and (since 2026-11-23) whether labeled waves subdivide any more than noise does. ~9 s on the pinned tape. Re-run after any engine change and compare; read the caveats it prints. |
| `TW/smoke/.yahoo_cache/` | The pinned tape — 40 symbols, ~50k real daily bars, **tracked on purpose**. It is named as a cache because that is what the tool treats it as, but it is kept in git so `--cache-only` reproduces a finding offline: a fresh pull would not necessarily contain the window that produced one. Deliberately mixed — mega-cap, dead-flat utility, meme volatility, a low-priced name where tick size is a large fraction of price, and an index proxy. **Not in the public repository**: Yahoo's terms do not allow redistribution. It is git-ignored there, the checks that need it skip with a message, and `make_public_repo.py --copy-tape` puts a local copy into the public clone. The calibration (`engine_study.py --check`) reproduces only on this exact tape, so keep it. |
| **`TW/ui/ui_checks.cs`** | **The Windows UI driver (2026-11-26).** A file-based C# program: `dotnet run TW\ui\ui_checks.cs -- <path-to-Tidewatch.exe> <out-dir>`. It drives the published exe through UI Automation and posted mouse messages, with no global keystrokes, and checks the handoff's §4a list, screenshotting each step into the out dir. It covers the cards, the detail and its track record, the Changed badge, live demo quotes, the CSV (36 columns, byte-order mark), What's new, the self-check rows, the key help, Explore (including an approaching count), the rail grip at both stops with View ▸ Reset the layout, the 880×620 minimum and the rail fold. **It needs a fresh profile and your hands off the mouse**: back up `%APPDATA%\Tidewatch`, empty it, run, then restore it and compare hashes. The save dialog ignores the typed path, so the driver moves the export out of Documents itself. It lives outside `TW/source` and `TW/smoke` because both csprojs compile every `.cs` under them. It is not in CI, which has no desktop. It reads the UI's wording, so a copy change fails it on purpose. |
| **`TW/ui/launch/`** | **The Windows app, opened in CI (2026-12-30).** `dotnet run --project TW/ui/launch -c Release -- <out dir>` compiles the app's own source with a different `Main`, shows the real windows, scans Demo, works the momentum settings, opens every card's detail at 780 and 520 px, loads Explore and saves pictures. It catches what throws only on a render. It is not `ui_checks.cs`: that drives the published exe, on the laptop, before a release. |
| **`docs/guide/guide.md`** + `make_guide.py` | **The in-app guide (2026-12-29; HTML v1.27.0, Windows v1.23.0).** Investing 101 with Elliott Wave, and every feature, in 34 chapters. `guide.md` is the ONE source; `make_guide.py` writes it into the HTML's `GUIDE` array (between `/* GUIDE:BEGIN */` and `/* GUIDE:END */`) and into `TW/source/GuideContent.cs`. Edit `guide.md`, run `py docs/guide/make_guide.py`, commit all three; CI runs it with `--check`. `@web` / `@win` lines and `{TOKENS}` (top of the script) carry each app's own labels. **When a feature or a label changes, update its chapter in the same commit.** The *Track record and fit* table quotes both records, and `GuideSuite` fails when they differ: after re-measuring, update the table and the sentences round it. **`TW/smoke/guide_layout.py`** measures the guide in headless Edge at 1280×900 and 390×844 (CI too, with screenshots); run it after any change to the guide's markup or styles. Windows: `Guide.cs` (shapes, no WinForms, also compiled by the smoke suite) and `GuideForm.cs` (Help ▸ Investing 101 guide, Shift+F1, modeless). HTML: the Guide pill, the `?` key, and `[data-guide="<chapter id>"]` links, wired by delegation. |
| **`docs/icon/make_icon.py`** | **The icon (2026-12-30; HTML v1.28.0, Windows v1.24.0).** The ONE source of every copy: `TW/source/Tidewatch.ico` (the exe's icon, and embedded for `Theme.AppIcon`, which every form sets), `tidewatch.svg` (README), `tidewatch-512.png`, `preview.png` (the sheet to look at), and the links between `<!-- ICON:BEGIN -->` and `<!-- ICON:END -->` in the HTML app. Edit the shapes in the script, run it, look at the preview, commit the lot; CI runs `--check`. **A new form sets `Icon = Theme.AppIcon`**, or it shows the WinForms default. If the Graphite redesign changes the palette, the colours at the top of the script change with it. |
| `TW/publish/` | Self-contained win-x64 single-file build (`Tidewatch.exe`, ~111 MB since the net10.0 move; git-ignored — rebuild with the publish command below). Genuinely one file now: the net8.0 publish left six native DLLs loose beside it, and the exe copied alone took 17 s to open a window while it unpacked them. |
| `.githooks/post-merge` | Pushes `main` to GitHub after a merge lands there, and does nothing on any other branch. Replaced the 30-minute autosync task on 2026-08-10. Enable per clone: `git config core.hooksPath .githooks`. |
| **`RELEASES.md`** | The release index — every version that ever shipped, with its tag and a
one-line what-it-was. Generated (and merged forward) by `tools/release_index.py` in a sibling repository;
regenerate it whenever a version ships. GitHub's Releases page carries only the current release.
**Check it after every regeneration (2026-11-20):** on 2026-09-02 the tool replaced the intro with
another project's and dropped the HTML v1.17.x rows, probably because the HTML app ships on a page
tagged `tidewatch-win-…`. Both were put right by hand on 2026-11-20. *(This is the archive's index; the public repository starts its own.)* |
| **`docs/AUDIT-2026-11-20.md`** | The 2026-11-20 audit (stockbroker / C# / UX): engine findings with numbers, the provider survey and free replacements, the penny-stock viability study and phased plan, the "Graphite" redesign recommendation (canvas linked inside), and the prioritized roadmap. Read it before planning engine, provider or UI work. |
| **`docs/LAPTOP-HANDOFF.md`** + `laptop-handoff.ps1` + `mirror-check.ps1` + `release-notes-2026-11-20.md` | **Everything the 2026-11-20 → 11-25 cloud session left that is not on the laptop, in the order to do it** *(archive only, except `mirror-check.ps1`)* — including your 2026-11-25 request to mirror the laptop clone and GitHub (`mirror-check.ps1` is read-only: it fetches, compares every branch and tag with `git ls-remote`, and prints the command that would close each difference; never `git push --mirror`). `laptop-handoff.ps1` runs the unattended part: build with warnings as errors, every C# suite, an Edge re-capture that must match the Chromium-made fixtures, the soak, the study, publish, and the launch-and-read-`errors.log` check. It merges, pushes and tags nothing. The doc then covers the manual checks (the Windows UI, real API keys, the phone), the merge, going public (§6), free code signing (§7) and the decisions only you can make. Delete the handoff files once that work has shipped, except `mirror-check.ps1`, which stays useful. |
| **`docs/redesign/`** | **The Graphite redesign's canvas sources** (approved 2026-11-24; the canvas is <https://claude.ai/artifact/2YijfKk4Tk4FNKsgGdd1Fq>). A spec, not app code: inline styles carry every colour, size and spacing. **`PLAN.md`** beside them is the build plan, with the measured tokens, the font recipe and the checkpoints. Delete the folder once the redesign has shipped and the palette and layout sections below describe it. |
| `.github/workflows/ci.yml` | CI, since 2026-11-20: on pushes to `main` and on pull requests, never on a timer. See "CI" under the verification standard. |
| **`.github/workflows/release.yml`** | **The only source of a released exe (since v1.22.1).** A `tidewatch-win-v*` tag builds, tests and publishes on `windows-latest`, checks the exe's version against the tag, signs through SignPath when `vars.SIGNPATH_ORGANIZATION_ID` is set (unsigned until then), and attaches the exe, the HTML app, `LICENSE` and the notices to a DRAFT release for a person to write up and publish. It waits up to an hour for SignPath's manual approval. |
| **`LICENSE`** + **`README.md`** + **`THIRD-PARTY-NOTICES.md`** | MIT, copyright Varangian Forge (the publisher name since v1.22.2). The README is the public front page and holds what SignPath requires. The notices cover the two OFL fonts embedded in the HTML app (licence text in full), the .NET runtime in the exe, and the data the repository does and does not carry. |
| `docs/make_public_repo.py` | **Archive only.** Builds the public repository's first commit from a ref of the archive, under the GitHub no-reply address. It leaves out the tape and the handoff-only files, then proves four things: files byte-identical, nothing excluded included, no private-history email, none of the scrubbed words. It never pushes. Tested end to end on 2026-11-25. |
| `CLAUDE.md` | This handoff doc. |

Build / test / publish (**both projects target `net10.0` since 2026-09-02**; SDK 10.0.400 and
the WindowsDesktop 10 runtime are on this machine):

```
dotnet build TW/source -c Release          # 0 warnings / 0 errors expected
dotnet run --project TW/smoke -c Release   # engine parity (demo + fuzz) + invariants + practitioner parity + planted + format + tape + momentum + record + guide — must PASS (~80k checks)
py docs/guide/make_guide.py --check        # the guide in both apps matches docs/guide/guide.md (drop --check to rebuild them)
py docs/icon/make_icon.py --check          # every copy of the icon is the one the script draws (drop --check to rewrite them)
py TW/smoke/guide_layout.py [folder]       # the web guide in a real browser at 1280x900 and 390x844 (screenshots into the folder)
py TW/smoke/engine_study.py                # report: base rates vs noise, walk-forward edge, repaint (after any engine change)
py TW/smoke/make_fixtures.py               # re-capture demo ground truth (only if the JS engine changed)
py TW/smoke/make_fuzz_fixtures.py          # re-capture fuzz ground truth (only if the JS engine changed)
py TW/smoke/make_practitioner_fixtures.py  # re-capture the practitioner oracle (only if the JS practitioner layer changed)
py TW/smoke/make_tape_fixtures.py          # re-capture the data-check oracle (only if tapeCheck or its words changed)
py TW/smoke/make_momentum_fixtures.py      # re-capture the momentum oracle (only if momentum or its words changed)
py TW/smoke/make_record_fixtures.py        # re-capture the records' words and the trend (only if one of them changed)
py TW/signal-test/tests/test_kit.py        # the signal test's tools on made-up prices (its README has the real runs)
dotnet run --project TW/ui/launch -c Release -- <out dir>   # the Windows windows, opened and used in Demo mode
dotnet publish TW/source -c Release -o TW/publish
```

**The publish switches are in `Tidewatch.csproj`, not on that command line** — self-contained,
win-x64, single file, native libraries included, compression and ReadyToRun both off. They were
command-line-only until 2026-09-02, which meant a publish typed from memory produced a
framework-dependent exe that looks fine and will not start on a machine with no .NET. `-o` is
kept here because `TW/publish/` is what this doc and `.gitignore` name and nothing reads a default
path; **a sibling project is the opposite case** — its `sign.ps1`/`package.ps1` default to the
RID-qualified folder, so `-o` there has already shipped a previous version's exe once.

## Verification standard (run on every change)

**The DOM/JS contract — read before restructuring the body.** The page script reaches the
markup by a small, fixed set of hooks, and the v1.14.0 rebuild only stayed safe because they
were inventoried first. Every `getElementById` id must survive a move. `#sigchips`/`#strchips`/`#momchips`
are queried for their descendant `input`s, so the chips must stay inside them; `.field.customlist`,
`.scanbar`, `.tab[data-mode]` and `.card` are queried by selector. Mode switching is
`setMode`'s `show()`, which writes **inline `display`** onto everything matching
`.watchlist-only` / `.discover-only` / `.explore-only` / `.scan-only` — so those classes must
sit on elements whose stylesheet `display` is the one you want restored, and each rail section
is deliberately mode-coherent so the class can live on the section. `#empty`'s innerHTML is
replaced on every mode change and every finished scan, so anything inside it must be wired by
**delegation**, never bound directly.

**HTML app:**
- Open the file locally (headless Edge via Playwright, or a quick manual launch) — no
  console errors on load.
- **Measure the layout, don't eyeball it.** Record where the results start, where the primary
  action sits, and the total page height at 1280×900 and 390×844. The v1.13 layout looked
  fine in a screenshot of the top of the page and was unusable the moment you needed a result.
- **Demo mode end-to-end:** run a Discover scan in Demo mode — instant, offline, cards render.
- **Self-check green:** run the in-app self-check and confirm all checks pass. Engine, data checks,
  momentum, charts, storage, fonts, the guide and Demo are the eight the app owns; the provider rows warn without a saved key,
  which is the expected reading, not a failure.
- **Soak it on real tape** if the analysis or the practitioner layer changed —
  `py TW/smoke/yahoo_soak.py --cache-only`. Demo data is generated by the same code the engine is
  built around, so it can only ever confirm the engine's own assumptions; real tape is where a
  fifth-wave projection lands at minus two dollars. **Then run `py TW/smoke/engine_study.py`** and
  compare its numbers with the last CHANGELOG entry that quotes them. A change that makes the
  engine more *correct* can still make it less *useful*; only the study shows the second.
- **Measure before you fix (2026-11-20).** Every engine bug the audit fixed was first counted on the
  pinned tape, then written as an invariant that FAILS on the old engine and passes on the new one
  (`Fuzz.cs` for C#, the soak for JS). A fix that arrives without a check that would have caught it
  is a fix that can quietly come undone.
- **No Edge? (a Linux cloud session, or CI.)** Set `TIDEWATCH_BROWSER=chromium` (plus
  `TIDEWATCH_CHROMIUM=<path>` to use an installed Chromium) and every Python tool launches Chromium
  instead of headless Edge. Chromium's V8 is Edge's V8, so captures are byte-identical. On the
  laptop leave it unset; Edge stays the default.
- **CI (`.github/workflows/ci.yml`, since 2026-11-20)** runs on pushes to `main` and on pull
  requests, never on a timer.
  - Linux job: re-captures all six fixture sets and fails on any diff from what is committed,
    runs every C# suite, the signal test's own tests and the soak, and runs `engine_study.py --check`, which fails on a stale
    calibration table. Where the pinned tape is absent (the public repository), the soak and the
    study skip with a notice, and the tape suite skips only its planted splits.
  - Windows job: builds with warnings as errors, then opens the app's windows and runs a Demo scan in
    them (`TW/ui/launch`, since v1.25.0).

  It does not launch the published exe; that stays a laptop step.
- **Responsive check:** render at a phone viewport (~390×844) — no horizontal scroll, cards
  and charts reflow, controls remain tappable. Responsive design is a standing priority.
- `APP_VERSION` bumped + `CHANGELOG` entry added; this doc's version line + Changelog updated.
- The file stays self-contained: no new external URLs beyond the four provider APIs.

**Windows app:**
- Build clean (0/0) and every suite passes (engine changes additionally
  require re-capturing both engine fixture sets from the JS first; a change to the JS practitioner
  layer requires re-capturing `practitioner_fixtures.json`).
- **A change to the practitioner layer in either app is a parity change.** Port it, re-capture
  `practitioner_fixtures.json`, and re-run — the engine fixtures will pass either way, because they
  do not contain a single one of these fields. That is by design and it is also the trap.
- **Literal `&` in a Label or a Button is a mnemonic to WinForms.** `Theme.NoMnemonics(this)` runs
  from each form's `OnLoad` and turns it off; a control created *after* load (the self-check result
  rows) sets `UseMnemonic = false` itself. Any new form needs the same one-line override.
- Launch and screenshot-verify: Demo watchlist scan renders cards, a card opens the detail
  chart, Explore loads a candle chart, self-check is green. **`TW/ui/ui_checks.cs` does all of
  this and the resize check below on the published exe (since 2026-11-26)**. Run it before every
  release and read its screenshots: it checks the words and the geometry, not whether a label sits on
  another.
- **Resize check** (the desktop analogue of the responsive rule): usable at the 880×620
  minimum — cards reflow, charts redraw, rail scrolls, no clipped controls. Since v1.13.0 also
  drag the rail grip to both stops and fold it with Ctrl+B.
- **Launch the published exe, every time.** Build-clean and suite-green is not the same as runs:
  two of this project's own faults are invisible to both. A `SplitContainer` given geometry at
  construction throws only on a real Windows render, and `ToolStripMenuItem.ShortcutKeys` throws
  on a key without a modifier. Start it, wait for a real `MainWindowHandle`, hold it open a few
  seconds, close it, and **read `%APPDATA%\Tidewatch\errors.log`** — `Program.cs` catches and
  logs rather than crashing, so a window that opens is not proof that nothing threw.
- `AppInfo.AppVersion` bumped + `AppInfo.Changelog` entry added; this doc updated.

## Per-app state on disk

- **Windows** — `%APPDATA%\Tidewatch\`: `prefs.json` (settings + window size + Discover
  resume cursor), `keys.json` (API keys under **DPAPI, CurrentUser scope, since v1.17.0**:
  `dpapi:`-prefixed entries; older XOR-obfuscated entries are migrated the first time they are
  read; a file copied to another account or machine reads as "no key"), `scans.json` (the scan
  memory since v1.20.0: each symbol's last call per source, threshold and depth, for the *Changed*
  badge; capped at 2,000), `penny.json` (the penny-stock universe since v1.22.0, rebuilt once a day),
  `quota.json` (per-provider request
  tally for the current local day), `errors.log` (unhandled exceptions, size-bounded).
  Each `.json` has a `.bak` sibling written by the atomic swap. Deleting any of them is
  safe — the app falls back to defaults.
- **HTML** — `localStorage`: `tidewatch:prefs`, `tidewatch:key:<provider>`,
  `tidewatch:quota`, `tidewatch:last` (the scan memory since v1.24.0), `tidewatch:penny` (the
  penny-stock universe since v1.26.0).
- The quota tally is **Tidewatch's own estimate of requests it sent**, not the provider's
  official count; it rolls over at local midnight and can be reset from the UI.

## Roadmap / open threads

- **Start from `docs/AUDIT-2026-11-20.md` §8** — the prioritized roadmap from the 2026-11-20 audit.
  The whole "now" list shipped in v1.21.0 / v1.17.0: the price formatter, contrast, axis
  clipping, visible filters, DPAPI and CI. What could not be done in a cloud session is in
  `docs/LAPTOP-HANDOFF.md`.
- Candidates: more bundled universes, corrective-pattern (ABC) scanning depth, provider
  hardening, saving/sharing scan results; for the Windows app — an installer/shortcut,
  watchlist persistence of results between sessions. (DPAPI key encryption shipped in v1.17.0.)
- **CSV export exists in both apps since v1.25.0 / v1.21.0**: Ctrl+E on Windows, and on the web
  *Export these matches as CSV* under the results. **Keep the columns identical**, and append new
  ones at the end. The HTML button lives under the grid on purpose: in the results bar it wrapped
  the bar at 1280 and scrolled the page sideways at 390.
- **The HTML charts have a readout since v1.23.0**: hover with a mouse, tap with a finger.
  - The charts are SVG strings rebuilt on every zoom and pan, so the readout lives OUTSIDE the SVG
    (`chartReadout`): a line and a chip over the chart's wrap.
  - Each render function fills a `geom` object (viewBox width, plot edges, the bar for a given x),
    and the render path calls `mount()` after each `innerHTML`.
  - A new chart that wants a readout needs both.
- Provider endpoint drift is still the most likely long-run breakage, and it has now happened
  twice: FMP retired `/api/v3` and Alpha Vantage made `outputsize=full` premium. Both are fixed
  in v1.18.1 / v1.14.1 and were re-verified on 2026-11-20 (provider-status note below). When a
  scan starts failing for every symbol, re-check the endpoint against the provider's docs first.
- **What `engine_study.py` says the engine needs next (2026-11-20).** Not bugs, findings. (1) On
  zero-drift random walks the scanner finds "approaching", "complete" and "strong" setups at nearly
  the real-tape rates, so the detector cannot tell market structure from noise. Candidates: require
  internal subdivision (1/3/5 motive, 2/4 corrective), robustness across threshold ±10%, a
  larger-degree context. **Subdivision was measured on 2026-11-23 and rejected** (`engine_study.py`
  section 6). A textbook 5-3-5-3-5 is 0.4% of real setups against 0.0% of noise. Real waves carry
  no more internal swings than random walks, at four degrees. Calls whose wave 3 subdivides did
  worse, 51.4% against 55.9%. Re-run section 6 after any engine change before revisiting it. (2) Done in v1.20.0, and undone in v1.30.0: strength became the setup type's measured track
  record. It showed approaching-wave-5 setups have **no measured edge** in either direction. A-B-C
  pullback longs and wave-2 shorts beat the market in both halves of 2021–26, and neither did on
  466 stocks from 1990 to 2015, so there is no strength any more. Robustness to a ±10% threshold change was measured and
  rejected as a filter. Next: the same test on a sample with delisted stocks (`TW/signal-test/tool/overnight.py`), which needs a free Tiingo key. (3) Repaint: v1.19.0 anchored the volatility window to six complete calendar months,
  which brought confirmed-pivot repaint from 2.18% → 1.51% (growing window) and 6.94% → 6.24%
  (rolling 240-bar window). **It did not end it**: a frozen threshold still repaints 5.3% under a
  rolling window, because the window's start moves daily. That remainder needs saved scans and a
  "count changed since your last scan" marker, not an engine change. **The marker shipped in
  v1.24.0 / v1.20.0**: `scanRecord` / `scanDelta` in JS, `ScanMemory` in C#, a *Changed* badge, and
  the comparison keyed by source, threshold, depth and symbol.
- **Provider status, checked 2026-11-20.** Twelve Data works (8/min, 800/day, split-adjusted by
  default, real-time US on free). **FMP's `/api/v3/historical-price-full` is dead for keys created
  after 2025-08-31** — both apps moved to `/stable/historical-price-eod/full?symbol=` in v1.18.1 /
  v1.14.1. **Alpha Vantage's `outputsize=full` is premium**, so every *ranged* AV request failed on
  a free key; both apps now probe `full` once per session and fall back to `compact` (100
  sessions). `TIME_SERIES_DAILY` is still unadjusted (a split reads as a crash). The source can't be
  fixed, but since v1.22.0 / v1.18.0 a split-sized jump is flagged on the card and can be filtered out. **Finnhub `/stock/candle` is
  premium**; its `/quote` is still free. All four send `Access-Control-Allow-Origin: *`. The full
  survey of free replacements is in the 2026-11-20 audit.
- Engine review follow-ups still open: empty/1-point series aren't guarded (`analyze` indexes
  `series[^1]`; both engines share this — the supported contract is ≥2 points, and providers
  guarantee ~25+, so the fuzz sweep deliberately tests only the ≥2-point domain). Deeper items
  from the review: calibrating the pattern-fit score against realized forward returns (vs. the
  current relabel), and a stronger multiple-comparisons penalty than the coarse one added in
  `labelImpulse`.

---

## Shared tracking conventions (all of the author's repos — keep identical)

Every repo in the author's Git folder is tracked the same way; when one changes,
change them all:

- Branch `main`. Every edit happens on a session branch (`session/<yyyy-mm-dd>-<topic>`),
  merged into `main` with `--no-ff` when verified, then the branch is deleted. Never rewrite
  history on `main`.
- **`CHANGELOG.md`** (separate file, newest first) is the version record. Any commit that
  changes content or behavior adds an entry — and bumps the affected component's version — in
  the same commit. References to "the Changelog" elsewhere in this doc mean `CHANGELOG.md`.
- Version bumps are **tagged** `component-vX.Y[.Z]` at the commit that ships them.
- **The Releases page carries the current release of each component and nothing else
  (settled 2026-08-19, applied here 2026-08-22).** Two components ship out of this repo and each has
  its own line of tags: `tidewatch-html-vX.Y.Z` (the single `tidewatch-elliott-scanner.html`) and
  `tidewatch-win-vX.Y.Z` (`Tidewatch.exe`, the self-contained single-file publish). They ship
  together often enough that **one Release page may carry both** — name both versions in its title
  and attach both files, which is what `tidewatch-win-v1.11.0` does. A tag is still not shipped
  until its build is downloadable from a Release; what changed is that **when a component ships,
  the page the new one supersedes gets deleted** (`gh release delete <tag> --yes`, *never*
  `--cleanup-tag`). The tag stays put, so `git checkout <tag>` still gets that tree exactly as it
  shipped, and `RELEASES.md` — generated by a sibling repository's `tools/release_index.py`, which reads the
  GitHub API *and merges its own last output* — is the index that keeps every version findable:

  ```
  py ../<sibling-repo>/tools/release_index.py --repo cwgilgalad/TideWatch --out RELEASES.md
  ```

  *(This repo had no Releases rule at all until 2026-08-22, and it showed: `tidewatch-html-v1.15.0`
  still had a page carrying no asset, five shipped tags — html v1.12.0/v1.13.0/v1.14.0/v1.16.0 and
  win v1.8.0 — had no row anywhere because their pages were swept before the index tool was ever run
  here, and `RELEASES.md` itself sat untracked on disk. The missing rows were reconstructed from the
  tags and `CHANGELOG.md`; because the tool merges its own output, they now survive every
  regeneration.)*
- **Nothing runs on a timer (2026-08-10).** The `<folder> AutoSync` scheduled task,
  `autosync.ps1` and `register_autosync_task.ps1` are deleted from every repo. That task
  committed **and pushed** the checked-out branch every 30 minutes, so CI ran against work that
  was half-written by definition and the red X it returned was reporting on a state nobody had
  claimed was done. Syncing happens at the one moment the work is declared finished: a tracked
  **`.githooks/post-merge`** hook that pushes when, and only when, a merge lands on `main`. It
  no-ops on any other branch and in any repo with no `origin` -- which is why the one repo that is
  local-only by design deliberately does not carry one at all. Enable once per clone:
  `git config core.hooksPath .githooks`.
- **A merge that had CONFLICTS needs its own hook (2026-08-12).** `post-merge` covers the clean
  case and only the clean case — git's own documentation says it "is not executed if the merge
  failed due to conflicts", and finishing that merge by hand with `git commit` does not run it
  either, because that is a commit and not a merge. So the guarantee "a merge to main reaches
  GitHub" was silently skipping the merges most worth backing up: the ones somebody sat and
  resolved. A tracked **`.githooks/post-commit`** closes it — after any commit, if the commit just
  made is a merge commit (two or more parents) and the branch is `main`, it pushes. The two cases
  are disjoint, so nothing double-pushes: a clean `git merge` writes its own commit and runs
  post-merge, while post-commit runs for `git commit`. Sandbox-proved on four cases: clean merge
  pushes, conflicted merge pushes, an ordinary commit on `main` does not, and a conflicted merge on
  a session branch does not.

- **The ship loop ends with the tag push.** `--follow-tags` in the hook carries tags that
  already exist, and a tag is normally cut *after* the merge, so: merge, tag, then
  `git push --follow-tags origin main`.
- **A session branch now exists only on this laptop until it is merged.** That is the point of
  the change, and it is also the off-machine backup the autosync task used to provide. Nothing
  replaces it.
- **Untrack on `main`, never on a session branch.** `git rm --cached` only touches the index, so
  on a branch the working file survives and looks fine — but the commit records the *path* leaving
  the tree, and merging that into a branch where the path is still tracked performs a real
  working-tree delete. This bit on 2026-07-29 in a sibling repo: six files, `autosync.ps1` among
  them, vanished off the disk at the `--no-ff` merge. Recover with
  `git checkout <pre-merge-sha> -- <paths>` then `git reset -q HEAD -- <paths>`, and check
  `git hash-object` against `git rev-parse <sha>:<path>` — piping `git cat-file blob` into
  PowerShell's `Set-Content` is NOT byte-exact, it rewrites the line endings.
- **One repo is local-only by design** — no remote, never push it to GitHub. Every other
  repo syncs to `github.com/cwgilgalad`.

## Changelog

Moved to [CHANGELOG.md](CHANGELOG.md) on 2026-07-18, when tracking was standardized across
all of the author's repos.
