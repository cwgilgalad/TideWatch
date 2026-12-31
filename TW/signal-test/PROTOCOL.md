# TideWatch signal test: the rules, fixed before any result

Written 2026-12-30, before the engine was run on any of the data below. Before this was written, that
data had been checked only for dates, gaps, splits and symbols. No signal outcome had been looked at.

## 1. What is frozen

- **Engine:** the first script block of `tidewatch-elliott-scanner.html`, HTML app v1.26.2, commit 01dd2b2.
  SHA-256 `8aa3e3b0dff780c42afe7ef6d8dcf2f0cbf2529729c2627688b0c17c0593d93e` (LF line endings).
  The released v1.26.2 tag has the same hash. The kit refuses to run if it changes.
- **Settings:** the app's defaults, as in `engine_study.py`: 240-bar window, 6% wave degree.
- Nothing in the engine is tuned, and no setup type is added, dropped or redefined after seeing results.

## 2. The question for each setup type

The same barrier test the app's track record uses. From the scan's closing price, did price move one swing
threshold (the engine's own adaptive threshold b, barriers at ±ln(1+b)) in the call's direction before one
swing against it, within 40 bars? If neither, the sign of the 40-bar move decides. Closes only.

**What the app claims** (its CALIBRATION table, 40 stocks, 2021–26):

| Claimed | Right way first | Market | Claimed edge |
|---|---|---|---|
| A-B-C pullback, long (Strong) | 59.5% | 54.3% | +5.2 points |
| Wave 2 → 3, short (Strong) | 52.4% | 45.7% | +6.7 points |
| Completed impulse, long (Moderate) | 58.4% | 54.3% | +4.0 points |
| Completed impulse, short (Moderate) | 52.9% | 45.7% | +7.2 points |

These four are the **confirmatory family**. The other six types, which the app rates Low, are measured and
reported as exploratory.

## 3. Data

- **Panel A, the main test.** S&P 500 members as of 2015-10-12, daily adjusted closes from Yahoo as packaged
  in the CRAN package `qrmdata` (GPL-2 | GPL-3), used from 1990-01-01 to 2015-12-31. The stocks in TideWatch's
  40-symbol calibration set are removed (GOOG and FB too, as the same companies). No date overlaps the
  calibration tape (2021–26).
  **It holds survivors only.** That flatters buying dips, because dips that ended in bankruptcy are missing.
  So a long signal that fails here has failed an easy version of the test, and one that passes still needs
  data with delisted stocks. Prices are rounded to the cent after adjustment, so a window is used only if
  every price in it is at least $2.
- **Panel B, a side check.** 75 stocks that were in the S&P 500 around 2012 but had left it by October 2015
  (from the CRAN package `huge`, GPL-2, 2003–2007). It is small and none of them delisted inside the window,
  so it can support or question Panel A but decides nothing. Splits are repaired by a rule checked against
  Panel A on the stocks the two share.
- **Panel C, the one that would settle it.** A random sample of US common stocks including delisted ones,
  drawn from Tiingo's full ticker list with a fixed seed. It needs the owner's own free key, so it can only
  be run on their computer.

Panels are never pooled.

## 4. Sampling

- Every 5th trading day on one shared calendar, so all stocks are sampled on the same days. (`engine_study.py`
  steps every 5 bars per stock. This is the same density, and it makes same-day comparison possible.)
- Each sample sees only the 240 bars up to and including its day.
- If a stock stops trading inside the 40 bars, the sample is kept and settled at its last price. Samples are
  dropped only when the whole dataset ends inside the 40 bars.

## 5. Comparisons

- **D1, the app's own comparison:** the setup's rate minus the rate for every sample in the panel, same direction.
- **D2, same day:** the setup's outcome minus the average outcome of all stocks sampled that day. It removes
  market timing: does the signal pick better stocks than the market did that day?
- **D3, plain dip (diagnostic):** like D2, but compared only with stocks whose current swing points the same
  way. It asks whether the wave count adds anything to "price has pulled back one swing".

## 6. Uncertainty

- Samples overlap in time and stocks move together, so rows are not independent. Standard errors are clustered
  two ways, by stock and by calendar half-year, with a t distribution on (number of half-years − 1) degrees of
  freedom. If the two-way variance is smaller than either one-way variance, the larger one-way is used.
- Checks: calendar-year clusters, and a block bootstrap over half-years.
- The four confirmatory D1 tests are one-sided and Holm-adjusted at 5% overall.

## 7. Costs

20 basis points per round trip in the main reading (large stocks, spread and slippage), 50 as a stress case.
Borrowing cost for shorts is left out, which favours them. A trade enters at the scan's close and exits at the
first close beyond a barrier, or at bar 40. Entry at the next close is reported as a check.

## 8. Pass or fail

- **Confirmed** needs all three: D1 above zero with Holm-adjusted p < 0.05; D2 above zero with one-sided
  p < 0.05; and D1 above zero in each half of the panel (split at the middle of its date range).
- **Not confirmed, claimed size ruled out:** not confirmed, and the 95% interval for D1 lies below the claimed edge.
- **Not confirmed, still open:** not confirmed, and the 95% interval for D1 still includes the claimed edge.
- **Too few samples:** fewer than 200 samples.
- **Survives costs** is a separate question. For a long: average net return above the average same-day return
  of the same trade on all stocks, one-sided p < 0.05. For a short: average net return above zero, same test.

On Panel A, "confirmed" means confirmed on surviving large companies, 1990–2015, and nothing wider.

## 9. Proving the tool first

Before the real run the kit has to show that (a) it reproduces `engine_study.py`'s own barrier counts exactly on
the same tapes, (b) on random walks with a shared market factor it "confirms" at about the nominal rate, (c) it
finds an edge planted in random walks, and (d) a stock that dies inside the window is counted as a loss for a long.
