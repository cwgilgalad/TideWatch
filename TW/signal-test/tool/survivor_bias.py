#!/usr/bin/env python3
"""How much edge does each idea seem to have when none exists, only because the file holds survivors?
    python survivor_bias.py [reps]        needs numpy. A diagnostic: it decides nothing.

1,500 made-up companies whose daily returns average zero. One that falls 90% in two years goes bust. The panel is the
400 biggest at the end, as with a list of today's index members, so any edge measured in it is the survivor bias."""
import datetime as dt, json, statistics as st, sys
from concurrent.futures import ProcessPoolExecutor
import numpy as np, ideas

def panel(seed, n=1500, bars=3000, keep=250):
    r = np.random.default_rng(seed); d, dates = dt.date(1990, 1, 1), []
    while len(dates) < bars:
        if d.weekday() < 5: dates.append(d.isoformat())
        d += dt.timedelta(days=1)
    lv = np.zeros(bars)
    for i in range(1, bars): lv[i] = .98 * lv[i-1] + .12 * r.normal()
    fat = lambda s: r.normal(size=s) * np.where(r.random(s) < .05, 2.5, .85)
    x = np.clip(.009 * (np.exp(lv) * fat(bars))[:, None] * r.uniform(.5, 1.5, n) + r.uniform(.007, .025, n) * fat((bars, n)), -.8, None)
    x[0] = 0; p = 100 * np.exp(np.cumsum(np.log1p(x), axis=0)); dead = np.zeros(n, bool)
    dead |= (p[500:] < .1 * p[:-500]).any(axis=0)
    size = p[-1] / 100 * np.exp(r.normal(0, 1.2, n)); size[dead] = 0; pick = np.argsort(-size)[:keep]
    return [{"sym": f"S{k}", "dates": dates, "p": p[:, k].tolist(), "ended": False} for k in pick], float(dead.mean())

def one(seed):
    T, dead = panel(seed); rows, _ = ideas.build(T, "s", floor=0, workers=1)
    return {k: ideas.edge(rows, k).get("diff", 0) for k in ideas.IDEAS} | {"dead": dead}

if __name__ == "__main__":
    n = int(sys.argv[1]) if len(sys.argv) > 1 else 12
    with ProcessPoolExecutor(4) as ex: R = list(ex.map(one, range(500, 500 + n)))
    print(f"{n} panels, {st.mean(x['dead'] for x in R):.0%} of companies went bust. False edge per 40-day trade, before costs:")
    for k, v in ideas.IDEAS.items():
        y = [x[k] * 100 for x in R]; print(f"  {k} {v[3]:<51}{st.mean(y):+.2f}%  (give or take {2*st.stdev(y)/n**.5:.2f})")
