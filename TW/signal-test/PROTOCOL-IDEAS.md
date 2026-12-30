# Better signals: the rules, fixed before any result

Written 2026-12-30, before any idea below was scored on any data. Until now the fresh data in section 2 had been
checked only for dates, gaps, price jumps and symbols. This is evidence about a tool, not advice on what to buy or sell.

## 1. The question

Can TideWatch have a signal that beats simply holding the average stock, after costs? A wave signal is worth keeping
only if it also adds something to plain signals that need no waves.

## 2. Which data is clean

| Data | Used before? | Role here |
|---|---|---|
| **Panel A**: 466 S&P 500 stocks (members in Oct 2015), 1990-2015 | **Yes, for every wave setup.** The two wave ideas below that looked positive were spotted in it. Not used before for the plain signals, though researchers have studied these years heavily. | **Screening only.** Nothing can be proven on it. |
| TideWatch's own 40 symbols, 2021-26 | Yes, the engine was calibrated on them | Not used. Removed from every panel. |
| **Fresh US**: NASDAQ stocks, 2018-2023, minus every Panel A and calibration symbol (about 1,350) | No | **Final exam, part 1.** Other stocks, later years. |
| **Fresh abroad**: FTSE 100, Euro Stoxx 50 and Hang Seng members, 2000-2015, and FTSE 100 stocks, 2016-2023 | No | **Final exam, part 2.** Other countries. |
| Panel A stocks before 1990 | No | **Not used.** Adjusted prices are so small (typically $1 to $2) and rounded to the cent that they are unreliable. |
| FTSE before 2000 | No | **Not used.** Dozens of false jumps in the file. |
| **Tiingo sample with dead companies** | No | **The real final exam**, on the owner's laptop. |

Sources: CRAN package `qrmdata` (GPL-2 | GPL-3) and the open `skfolio-datasets` repository, which offers its files for
testing and examples. Prices are not copied into this folder.

**Every panel here holds survivors only.** Companies that failed or were bought are missing. That flatters anything that
buys weakness (dips, pullbacks, waves 2 and 4), because the dips that never came back are not in the file. It works
against momentum, because yesterday's losers in the file are exactly the ones that recovered. So a pass for a
dip-buying idea is provisional, and a fail for momentum is not the last word.

## 3. The ideas: fourteen variants, no more

"**Uptrend**" is one fixed rule: the last close is above the average of the last 200 closes. "Downtrend" is the
opposite. It is the textbook setting. No other length is tried.

**Wave calls with the bigger picture check** (keep the call only if the bigger trend agrees):

| # | Idea |
|---|---|
| W1 | A-B-C pullback, long, in an uptrend |
| W2 | Wave 2 to 3, long, in an uptrend |
| W3 | Completed impulse, long, in an uptrend |
| W4 | Unconfirmed impulse, long, in an uptrend |
| W5 | Wave 2 to 3, short, in a downtrend |
| W6 | Completed impulse, short, in a downtrend |

**Wave calls as they are,** the two that looked positive in Panel A:

| # | Idea |
|---|---|
| W7 | Wave 2 to 3, long |
| W8 | Unconfirmed impulse, long |

**Plain signals, no waves:**

| # | Idea | Rule |
|---|---|---|
| P1 | Momentum, long | top fifth of the panel that day by return from 252 to 21 trading days ago |
| P2 | Trend following, long | any stock in an uptrend |
| P3 | Near its 52-week high, long | top fifth by price divided by the highest close of the last 252 |
| P4 | Pullback in an uptrend, long | in an uptrend, and in the bottom fifth by return over the last 21 days |
| P5 | Market filter, long | any stock, on days when the panel's equal-weight average is itself in an uptrend |
| P6 | Momentum, short | bottom fifth by the same measure as P1 |

Left out on purpose: waves within waves and the 10% threshold check (already tried in November and rejected), triangles,
diagonals and other complex counts (they add ways to fit noise), other trend lengths, other holding periods, volume (not
in the data), and any mix fitted to the results.

## 4. What the published record says, looked up before testing

- **Momentum** is the best documented. But signals in general lose about 58% of their strength after publication
  (McLean and Pontiff 2016), and one study puts the US momentum factor at about 0.92% a month before mid-2002 and 0.16%
  after. Outside the US, 1993-2020 profits were better. The long side alone earns only part of that.
- **Trend following with moving averages** on stocks mostly lowers risk. Corrected for look-ahead mistakes, it is not
  distinguishable from holding (Zakamulin 2018).
- **52-week high** (George and Hwang 2004): strong in the original US data, "very modest support" abroad.
- **Buying last month's losers** has an effect before costs. In one careful study it loses about 1.3% a month after them
  (Novy-Marx and Velikov 2016). Another finds it can survive in large stocks with careful trading (de Groot et al. 2012).
- **Elliott waves:** I found no sound published evidence of an edge.

So a realistic edge for a plain signal is a few tenths of a percent per 40-day trade, not several percent.

## 5. How each idea is scored

- Sampling every 5th trading day on the panel's own calendar, as in the first test. Each sample sees only prices up to
  and including its day, and needs 253 closes. The engine and its settings are the same frozen v1.26.2.
- **Main number, the size of the edge per trade:** the return over the next 40 trading days, minus the average for all
  eligible stocks of the same panel on the same day, minus costs. For a short, the sign is turned round. For P5, which
  picks days and not stocks, the comparison is with all days.
- **Second number, how often it is right:** the app's own barrier test, against the same-day average.
- **Against plain signals** (wave ideas only): the same 40-day return, compared only with same-day stocks without that
  wave call in the same third by momentum, the same third by last month's return, and the same trend state.
- **Costs per round trip:** 20 basis points for Panel A and abroad, 50 for the fresh NASDAQ stocks, which are smaller.
  Borrowing costs for shorts are left out, which favours shorts. 50 everywhere is a stress case.
- **Uncertainty:** samples overlap and stocks move together, so standard errors are clustered by stock and by half-year,
  with a t distribution, as in the first test.
- **Price floor:** $2 for US panels, as before. None abroad, where units differ. Abroad, a sample is dropped if a one-day
  move of more than threefold falls within its window, since those are file errors; the number dropped is reported.
- A stock whose data ends early is settled at its last price.

## 6. Pass or fail

**Gate 1, screening on Panel A.** An idea goes on only if all hold:
1. at least 200 samples;
2. main number after costs above zero, one-sided p < 0.05 (the Holm-adjusted p for all 14 is shown beside it);
3. main number after costs above zero in each half of the period (split 2003-06-18, as before);
4. right more often than the same-day average;
5. wave ideas only: above zero against plain signals, one-sided p < 0.05.

**Gate 2, the fresh data, run once, finalists only.** Parts 1 and 2 count equally. Passed only if all hold:
1. the average of the two parts, after costs, is above zero with Holm-adjusted p < 0.05 among the finalists;
2. above zero after costs in each part;
3. right more often than the same-day average, on the average of the two parts;
4. wave ideas only: above zero against plain signals, one-sided p < 0.05 on the average of the two parts.

Otherwise: **failed** if the 95% interval of the average lies below the size seen in Panel A, **still open** if not.
If nothing clears gate 1, the fresh data stays closed for a later idea. No second run, no changed rule, no new variant.

**What a pass would mean.** Gate 2's p-values need correcting only for the finalists, because the fresh data played no
part in choosing them. A pass would mean the idea held up on surviving companies in other markets and later years. It
would still have to pass on the sample with dead companies before the app should claim it.

**The delisted-stock kit** (version 2) will carry the finalists, and P1 momentum whatever happens here, as the fixed
yardstick. The rules of the first test in that kit do not change.

## 7. Proving the tool first

Before real data: (a) on random walks with a shared market, the gate passes at about the rate luck predicts; (b) a planted
edge is found; (c) changing prices after the sample day changes no signal; (d) the engine labels match the first test's.
A separate agent then recomputes the numbers with its own code and looks for look-ahead mistakes.
