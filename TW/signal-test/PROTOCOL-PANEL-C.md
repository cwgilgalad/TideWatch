# Panel C: rules for the test with delisted stocks

Written 2026-12-30, after Panels A and B had been read and before any Tiingo price had been seen by anyone here.
Everything in PROTOCOL.md applies unchanged: the frozen engine, the comparisons, the uncertainty, the pass rules
and the four claims. Only the following is specific to this panel.

- **Sample:** 450 tickers drawn once, with seed 20261230, from every US exchange-listed common-stock ticker in
  Tiingo's public list with more than 350 days of history since 1990, whether or not it still trades. The
  calibration symbols are excluded, and so are five-letter tickers ending in W, R, U or P (mostly warrants,
  rights, units and preferreds). Five-letter tickers ending in Q are kept wherever they are filed, because that is
  where a bankrupt company's history goes. The draw is saved before any price is downloaded.
- **Main reading:** samples up to 2021-10-31, before TideWatch's calibration tape begins. **Side reading:** after it.
- **Eligible days,** judged only from what was known then: every raw close in the 240-bar window at least $2,
  and a 20-day median dollar volume of at least $250,000 (the app's own "thin" line).
- **Prices** are adjusted for splits, not dividends, as in TideWatch.
- **Delisting:** a stock that stops trading inside the 40 bars is settled at its last exchange price. What holders
  later got in bankruptcy or from a buyer is not in the data.
- **Left out and counted:** tickers Tiingo can't find, and those whose dates don't match the list, which means a
  reused ticker. The count says how many of them no longer trade. If more than 15% of the sample, or of its delisted
  stocks, is left out, the result is reported as incomplete.
- **One run.** The test runs only when the whole sample is in. No second draw after seeing results.
- **One added question,** raised by Panel A: wave 2 → 3 longs looked slightly better than the market there (+2.3
  points before costs, though not after). It is tested here once, on D1, one-sided at 5%, apart from the four claims.

A pass on the main reading would be the first real evidence for a claimed signal. A fail together with Panel A's
would be strong evidence against it. "Still open" is a possible result too.

**What it still can't cover.** Companies moved to over-the-counter trading without a Q ticker are not in the draw,
and a reused ticker usually hides the older, dead company. Both make the sample a little healthier than the market was.

*Revised the same day, after an independent check of the code and before any Tiingo price was seen: the download now
stops at the draw date, short-lived delisted stocks are kept, and a company filed under two tickers counts once.*
