# The Graphite redesign: the plan

*Moved here on 2026-11-25 from the laptop handoff notes, so that it is published with the code it
is for. The canvas sources are beside it in this folder.*

**Status.** You approved it on 2026-11-24. No code is written yet. This section is the plan, and
everything in it that is a number was measured. The spec is the canvas,
<https://claude.ai/artifact/2YijfKk4Tk4FNKsgGdd1Fq>, whose sources are in `docs/redesign/`:
`Main.dc.html` (desktop), `Phone.dc.html` and `PhoneDetail.dc.html`.

**Recommendation.** Do it after the first public release (HTML v1.26.2 / Windows v1.22.4), as
**HTML v1.27.0 / Windows v1.23.0**, on its own session branch. It touches nearly every rule of the stylesheet and
reorganises the rail, so it deserves its own release and its own before-and-after measurements.

## Tokens

All contrast ratios were computed with the WCAG formula. CLAUDE.md's rule is that any text colour
must reach at least 4.5:1 on its panel.

| Token (proposed) | Hex | Job | On ground / surface / raised |
|---|---|---|---|
| `--bg` | `#0B0D10` | the ground | — |
| `--panel2` | `#0E1114` | chrome: header, rail, detail | — |
| `--panel` | `#111418` | surfaces: cards, table, chart wells | — |
| `--raised` | `#161A20` | segmented tracks, inputs, secondary buttons | — |
| `--hair` / `--hair2` / `--sep` | `#232A33` / `#2E3743` / `#1C2129` | borders / strong borders / row separators | — |
| `--txt` | `#E8ECF2` | body text | 16.4 / 15.6 / 14.7 |
| `--txt2` | `#C9D0DA` | secondary text | 12.5 / 11.9 / 11.2 |
| `--muted` | `#A3ADBB` | labels, meta | 8.6 / 8.1 / 7.7 |
| `--faint` | `#808A99` | axis and furniture | 5.6 / 5.3 / 5.0, but only **4.4 on a bullish pill**, so keep it off pills |
| `--price` | `#8B95A5` | the price line, so the count is the only coloured line | 6.4 / 6.1 / 5.8 |
| `--trace` (accent) | `#4C8DFF` | the wave count, focus ring, selection, links | 6.1 / 5.8 / 5.5 |
| `--primary` | `#2B66E0` | the primary button, with white ink (5.15:1) | — |
| `--buy` | `#3FCF8E` | bullish; pill `#10291D`, border `#1F4D36` | 9.8 / 9.3 / 8.8 |
| `--sell` | `#F2555A` | bearish; pill `#33161A`, border `#5A2427` | 5.8 / 5.5 / 5.2 |
| `--hold` | `#F0C26A` | caution and Demo; pill `#1C1810`, border `#3A3220`, dot `#F0B43C` | 11.7 / 11.1 / 10.5 |
| `--sub` | `#A78BFA` | sub-waves and *Changed*; not in the canvas, it is the canvas's own alternative accent | 7.2 / 6.8 / 6.4 |
| selected row | `#14213A` | the open setup's row | `--muted` 7.1, `--faint` 4.6 |
| invalidation | `#A33A3E` | dotted line on the chart | — |

**No gradients, no glow, no text-shadow.** That removes the header's horizon line, the wordmark
glow, the Scan button's cyan-to-magenta rake, and the version pill and active tab glows. The new
rule for the palette section of CLAUDE.md: colour is data, chrome is grey, and the accent marks
only the count, focus and selection. `Theme.cs` mirrors `:root`, so it changes in the same release.

## Type: one font, Inter, with tabular figures

- **Inter (variable, Latin)** replaces Space Grotesk and the three IBM Plex Mono faces, which are
  lines 19–22 of the HTML. It is about 25 KB smaller in base64. Get it from fontsource, version
  5.2.5, and check the hash:

  ```powershell
  Invoke-WebRequest https://cdn.jsdelivr.net/npm/@fontsource-variable/inter@5.2.5/files/inter-latin-wght-normal.woff2 -OutFile $env:TEMP\inter.woff2
  (Get-FileHash $env:TEMP\inter.woff2 -Algorithm SHA256).Hash
  # F052EE44C3728DFD23ABA8A4567150BC314D23903026FBB6AD089422C2DF56AF   (48,444 bytes)
  [Convert]::ToBase64String([IO.File]::ReadAllBytes("$env:TEMP\inter.woff2")) | Set-Content -NoNewline -Encoding ascii $env:TEMP\inter.b64
  ```

  It is under the SIL Open Font License 1.1, so keep an attribution comment above the
  `@font-face`. Use `font-weight:100 900`, one face for everything. `--mono`, `--disp` and `--body`
  all become Inter, and so do the chart constants `MONO` and `DISP` (the line
  `const MONO=…, DISP=…` just above `chartSVG`).
- **Tabular figures: a measured trap.** The `font:` shorthand **resets `font-feature-settings` to
  `normal`**. That was measured in Chromium with this exact font: under `font:600 14px Inter`, ten
  1s ran 59.2px and ten 0s ran 92.4px. The stylesheet uses the shorthand all over, and so does
  every chart `<text style="font:…">`, so inheriting `tnum` from `body` would leave most numbers
  proportional. **The fix, also measured:**

  ```css
  *{font-feature-settings:'tnum' 1,'cv11' 1!important}
  ```

  With it, both strings run 90.6px, in CSS and in SVG text alike. Nothing can opt out of it, which
  is what the design asks for.
- The self-check's *Fonts* row is a fixed string ("embedded in this file"), so swapping the font
  cannot break it.

## What the canvas specifies

**Desktop, 1440 wide.**

- **Header.** It holds, in order:
  - a wave-mark logo (an SVG path in the accent) and "Tidewatch";
  - a segmented mode control: **Scan | Watchlist | Explore**;
  - a search box, "Search a symbol to explore", with *Ctrl K*;
  - an amber pill, **Demo data · synthetic, offline**;
  - the version;
  - a settings button.
- **Rail, "Scan setup", 236–248px.**
  - *Universe* select.
  - *Price band*, segmented: All, <$5, $5–50, $50+.
  - *Minimum liquidity* select.
  - *Stage*, segmented: Any, Near W5, W5 done.
  - *Bias* chips: Bullish, Bearish, No setup.
  - *Wave degree*, segmented: Minor, Intermed., Primary, with the line "About 6% swings, scaled to
    each stock's own volatility".
  - *More options*, a disclosure for sub-wave depth and the date window.
  - At the bottom: **Run scan** (primary, 44px, *Ctrl ↵*), and a box naming the data source with a
    link to switch it.
- **Results.**
  - "Setups", with a line like "11 of 24 scanned · Large-cap sample · as of the last close".
  - Removable filter chips, then "13 hidden by filters · show all".
  - A **Table | Cards** toggle.
  - The table's columns: Symbol (with the company), Last, Day, Stage, Bias pill, Fit (bar and
    number), R:R, Track record ("48% · −0.07R"), and Count (an 80×24 chart: the price in grey and
    the wave count in the accent).
  - The open setup's row is `#14213A`.
- **Detail, docked on the right, 372–396px.**
  - The header: symbol, company, price and day change, with pills for bias, stage and fit.
  - The chart: grey price; the count in the accent with hollow nodes; target dashed green; stop
    dashed red; invalidation dotted `#A33A3E`; a dashed "5?" projection.
  - **Trade plan**: Target, Last, Stop and Count invalid, each with its price and its % from last.
    Under it: reward : risk and the 2–4 channel target.
  - Two cards, *Rules n/4* (✓) and *Guidelines n/4* (● and ○), then *Momentum* and *Track record*.
  - Two buttons: *Open in Explore* and *Add to watchlist*.

**Phone, 390 wide.**

- The header: logo, Demo pill and a 44px search, with the mode control under it.
- A chip row ending in "Filters · N".
- Compact list rows: symbol, last and day; bias pill, stage and fit; the mini chart; R:R.
- A pinned 48px *Run scan*.
- The detail puts the trade plan first, with 44px touch targets.

## Decisions already made, mapped onto today's code

1. **Keep every id and CLAUDE.md's DOM/JS contract.**
   - The three `.tab[data-mode]` buttons move into the header as the mode control.
     `.tab[data-mode]` still matches them, and `setMode` still toggles `.active`.
   - Relabel "Universe" as **Scan**, but keep `data-mode="discover"`. The order is Scan,
     Watchlist, Explore.
2. **Keep the rail's titled `<details class="sect">` sections** (layout rule 1), regrouped by job:
   - **Scan setup**, open: the mode's own fields, then price band, liquidity, stage, bias and wave
     degree.
   - **More options**: strength chips, the threshold slider, depth, the dates, hide-jumps,
     batch/start-at, and reset.
   - **Data source** and **Sources & self-check**, as now.

   Mode classes then sit on fields, not on whole sections. That is safe because `show()` writes
   `display=''`, which restores `.field`'s flex. **One trap:** `.field.customlist` must also get
   `discover-only`. Otherwise it stays visible when you switch to Explore, because `setMode` calls
   `updateUniverseHelp` only outside Explore.
3. **Segmented controls are proxies for the inputs that exist today.** That way prefs,
   `scanFilters` and both scan loops stay as they are.
   - *Stage* drives `#stagesel` (any, approaching, complete).
   - *Wave degree* sets presets on `#thr`: Minor 3.5, Intermediate 6, Primary 10 are proposed. The
     slider stays under More options, and when it sits between presets, none is pressed.
   - Set the value, dispatch `input`/`change`, and sync `aria-pressed` from the input's own events.
4. **Buy / Sell / Hold become Bullish / Bearish / No setup**, in the UI only: badges, chips, sort,
   validation messages and aria labels. The engine's values and the CSV `signal` column stay
   BUY/SELL/HOLD. HOLD covers a stale impulse, no clean count, and an approaching setup whose target
   is already met, so "No setup" is accurate. Port the words to the Windows badges and chips.
5. **The charts already read tokens**; there is no hex in the scripts. Two real changes:
   - The detail chart's price path, the `stroke:var(--trace)` at the end of `chartSVG`, becomes
     `var(--price)`.
   - Draw the main count as an accent polyline through `st.pivots`, with hollow nodes. In Explore,
     the wave path in `candleSVG` (`stroke:var(--txt)`) becomes the accent.
6. **The results table** is a second render path in `renderGrid`.
   - Keep Table or Cards in prefs; the table is the default from 1000px up, with list rows on a
     phone.
   - It must still set `--n` (CLAUDE.md), and it needs the click and keyboard wiring the cards have.
   - Hide the Count and Track record columns with a container query when the pane is narrow,
     rather than scrolling the table.
7. **Keep-all filtering**, which the design's "13 hidden · show all" needs.
   - Today `filterMiss` runs at scan time and a miss is dropped (`hid[why]++`). Both scan loops
     would push every analysed result instead, and `renderGrid` would filter with the same
     `filterMiss`. Changing a filter after a scan then re-filters for free, which matters on a
     25-a-day source.
   - Knock-on changes: hidden counts and the scan line are built at render time; `fetchQuotes`
     fetches only the visible rows; `sortedResults` and the CSV take only the visible rows; the
     "nothing matched" empty states move to render time.
   - One semantic to state: a date filter changed after a scan re-filters what was loaded. It does
     not re-fetch deeper history.
   - The Windows app keeps scan-time filtering unless this is ported. That is not analytical, so
     parity holds, and the CSV columns do not change.
8. **The price band is a new filter**, in both apps in the same commit: there is one filter chain.
   - Add `band` to `scanFilters` and `filterMiss`, on `currentPrice`, with a `price` key in
     `hiddenCount` and `hiddenText`.
   - Add it to C# `FilterMiss`, with a combo box in the Windows rail.
   - The default is All, so nothing that is shown today gets hidden.
9. **The docked detail, from 1280px up.**
   - Move `<aside id="drawer">` inside `.work`, keeping its id, and give it a third grid column when
     it is open, with no scrim. Below 1280 it stays the overlay it is now.
   - Keep the order `initChart` then `requestAnimationFrame(renderChart)`, because the chart
     measures its wrap after layout.
   - Build the trade plan from the numbers `riskHTML` already has.
10. **Header search.** Enter puts the value in `#exsym`, then calls `setMode('explore')` and
    `runExplore()`. Ctrl+K focuses the search; Ctrl+Enter runs the primary action.
11. **The "Not investment advice" pill stays** in the header, restyled neutral. The comment beside it
    says why: it is a financial tool.
12. **Rail width.** The canvas uses 236–248px; today's `--rail` is `clamp(296px,25vw,360px)`, and
    CLAUDE.md documents it. `clamp(264px,20vw,300px)` is proposed. Re-measure, and rewrite
    CLAUDE.md's layout section with the new numbers.
13. **Massive and live quotes.** The data source box should say "end-of-day only, no live quotes"
    when the source is Massive. Today the app fetches nothing and says nothing.
14. **Windows.**
    - Put the Graphite palette into `Theme`, with the Bullish / Bearish / No setup words and the
      price band.
    - GDI+ keeps Segoe UI, so Inter is not needed there.
    - Settle whether the Windows app stays WinForms or becomes a WebView2 shell around the HTML app
      (`docs/AUDIT-2026-11-20.md`, section 5.6) **before** porting the layout to WinForms.

## Checkpoints

Verify and commit each checkpoint on the session branch:

| | Scope | Verify |
|---|---|---|
| CP1 | Font, tokens, no glow, tabular figures, header with the mode control and search, the regrouped rail with the segmented controls | CLAUDE.md's HTML standard: no console errors; layout measured at 1280×900 and 390×844; a Demo scan; the self-check; no horizontal scroll |
| CP2 | Table and Cards toggle, phone list rows, keep-all filtering, filter chips, "show all" | as CP1, plus a filter change after a scan re-filters without a request; quotes and CSV take the visible rows only |
| CP3 | The docked detail and the trade plan | at 1440, 1280 and 390: the chart fits its wrap, and focus returns on close |
| CP4 | The price band in both apps; the Windows Graphite palette and words | build with warnings as errors; all six C# suites; the Windows checks in CLAUDE.md's verification standard |

Then bump to HTML v1.27.0 / Windows v1.23.0 and update `CHANGELOG.md` and both in-app changelogs.
In CLAUDE.md, rewrite the palette paragraph and the layout numbers. Delete `docs/redesign/` once
CLAUDE.md describes what shipped.

**To start it with Claude Code on the laptop**, paste this:

> Read CLAUDE.md, then docs/redesign/PLAN.md and the canvas sources beside it. On a new
> session branch, implement checkpoint CP1 of the Graphite redesign in
> tidewatch-elliott-scanner.html: the Inter font, the Graphite tokens, no glow or gradients,
> tabular figures with the !important rule, the header with the mode control and search, and the
> regrouped rail with its segmented controls. Keep every id and the DOM/JS contract in CLAUDE.md.
> Verify to CLAUDE.md's HTML standard (console, layout measured at 1280×900 and 390×844, a Demo
> scan, the self-check, no horizontal scroll) and show me screenshots before starting CP2. Don't
> bump versions until the last checkpoint.
