# Independent check of gate 1 and of the final-exam code (2026-12-30)
No signal, forward return or edge was computed on us/uk/euro/hk/uk_late; only their dates, gaps and symbol names were read.
Scripts: labels, feat, lib, gate1, w8, match, bias, extra, fresh_dates, power, rehearse (.py, all here). Only wave labels come from the engine.

## Must fix before the exam: nothing in the arithmetic.
Do first: record run_ideas.py's hash again. The hash file from before the first run says 6c327e09..., the file is now 0b4eb41f....
gate1-first.txt was split at 2003-06-04, the rerun at 2003-06-18 (the protocol's date). ideas.py is unchanged. No pass/fail changed. Disclose the rerun.

## 1. Gate 1 recomputed: all 14 ideas identical
Largest difference in any n, edge, SE, interval, p, Holm, half, hit, trade or plain figure: 5e-14. W8 +3.198%, p 0.0026, Holm 0.036; vs plain +2.68%, p 0.0036.

## 2. Look-ahead and bias
- Random future substituted after the sample day: label same in 3,704 of 3,704 (all 704 W8 + 3,000 others).
- Entry at next close: W8 +3.11% (p 0.005); no other idea moves more than 0.06 points.
- $2 floor on back-adjusted prices does depend on later dividends/splits, small effect: W8 floor 0 +3.01, floor 1 +3.10, floor 5 +2.48 (p 0.009).
- Same-day benchmark contains the signal: excluding it, +3.42 vs +3.40 gross. Data-end: 4 samples of 458,113 settle early; 12 lost to the 20-stock rule.
- drop_jumps looks 40 days ahead and removes real crashes (and jumps) from longs abroad. In Panel A it would drop 12 samples, 8 for a jump still ahead (PWR, 2002-07-02, -68%; mean 40-day return of those 8: -80%), none W8. It is in the protocol, so leave it, but treat it as favouring longs. Not applied to US, where one tripling can swing a mean of ~450.
- Overlaps: twin share classes NWS/NWSA, FOX/FOXA; UK holidays are sampled (e.g. 2000-12-25). Negligible.

## 3. W8
- 704 samples = 399 episodes, 253 stocks, 48 half-years. It labels a five-wave DECLINE ending near the running low. Median: 37% below 52w high (all: 9%), 21% below 200-day average, one-year volatility 39% (all: 29%); 98% in downtrend.
- First sample of each episode only: +1.95% (0.08 to 3.82); gap>40 bars: 377, +1.58% (-0.18 to 3.34). Later samples of an episode +5.0% gross vs first +2.2%.
- Eras, net: 1991-99 +1.80 (p .14); 2000-06 +8.85 (n 184); 2007-15 +0.92 (p .24); 2010-15 -0.88 (n 188). Without 2000-06: +1.20 (-0.86 to 3.26).
- Without 2000-02 +2.07 (-0.25 to 4.39); without 2008-09 +2.97; without both +1.44 (-1.13 to 4.02).
- Leave one half-year out +2.67 to +3.58; one year +2.65 to +3.76; one stock +2.97 to +3.38 (max p 0.008). Best 20 trades removed: +1.70. Five half-years give 61% of the total; 2006b alone 18%.
- Yearly clusters +3.20 (0.66 to 5.73), p .008. Half-year bootstrap 1.2 to 5.5.
- Median excess +2.5% gross, 58% positive; winsorised +2.90; log +2.55. Not an outlier effect.
- Matched on drawdown and volatility (20 nearest same-day): +2.75 gross, +2.55 net (p .003); drawdown x vol quintile +2.58 gross. So not explained by "beaten-down volatile stock" alone. Halves 4.2 / 1.8.
- Survivors: about 31 total losses per 1,000 surviving trades cancel +3.20%; 15 cancel the first-of-episode size; 10 cancel the lower bound. At a 50% loss: 61, 30, 19. Panel = members in Oct 2015, so earlier samples were selected harder; the fade towards 2015 fits that, but does not prove it.
- survivor_bias.py on 24 made-up worlds: W8 +0.26 (SE .18). Weak comfort: only 0.5% of its companies die in ~11.5 years.

## 4. Exam code
- average/judge/final rehearsed on random walks and recomputed: max difference 2e-14. Welch df, halved influences, shared half-year clusters, costs, Holm, second-run refusal all right.
- Conservative: SE is never less than independence. With made-up W8-like calls the 5% test rejects 2-2.5% of nulls; full gate passes 0.2%.
- Verdict wording matches section 6. But "failed" only means +3.2% is ruled out, and 3.2 is a selected, probably inflated number: a true +1.0% edge is called failed 36% of the time.
- `seen` is net of 20 bp while the exam average is net of 35 bp: "failed" is 0.15 points easier. Trivial.
- Run-once guard sits in the results folder, so another folder bypasses it.

### Power (Panel A returns as stand-in; calls expected at Panel A's rate: ~445 US, ~247 abroad; US noise 1.6x is my assumption)
| True gross edge | Pass | Failed | Still open |
|---|---|---|---|
| 0 | 0.2% | 64% | 36% |
| +1.0% | 3% | 36% | 61% |
| +1.8% | 12% | 19% | 69% |
| +2.5% | 25% | 7% | 67% |
| +3.4% | 52% (64% if US noise equals Panel A) | 2% | 46% |
Fresh US spans 9 half-years, 1,352 stocks all alive for the whole file. Abroad 2001-2015 shares its calendar with Panel A, so only 2016-23 is new in time.
