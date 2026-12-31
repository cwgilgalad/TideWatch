#!/usr/bin/env python3
"""Prove the ideas test where the answer is known.   python selftest_ideas.py [reps]"""
import datetime as dt, json, math, random, sys
from concurrent.futures import ProcessPoolExecutor
import ideas, runner, selftest

def walks(seed, stocks=100, bars=3000, momentum=0.0):
    """Prices with no edge at all: every daily return has mean zero, a shared market, moving volatility and fat tails.
    momentum: extra daily drift given to a stock for as long as its 12-1 month return is among the panel's top fifth."""
    r = random.Random(seed); g = r.gauss; fat = lambda: g(0, 1) * (2.5 if r.random() < .05 else .85)
    d, dates = dt.date(1990, 1, 1), []
    while len(dates) < bars:
        if d.weekday() < 5: dates.append(d.isoformat())
        d += dt.timedelta(days=1)
    beta = [.5 + r.random() for _ in range(stocks)]; iv = [.007 + .018 * r.random() for _ in range(stocks)]
    P = [[100.0] for _ in range(stocks)]; lv = 0; top = set()
    for i in range(1, bars):
        lv = .98 * lv + .12 * g(0, 1); m = .009 * math.exp(lv) * fat()
        if momentum and i > 260 and i % 20 == 0:
            top = set(sorted(range(stocks), key=lambda k: P[k][i-22] / P[k][i-253])[-stocks // 5:])
        for k in range(stocks): P[k].append(P[k][-1] * max(.2, 1 + beta[k] * m + iv[k] * fat() + (momentum if k in top else 0)))
    return [{"sym": f"S{k}", "dates": dates, "p": P[k], "ended": False} for k in range(stocks)]

def one(seed):
    rows, _ = ideas.build(walks(seed), "null", floor=0, workers=1); ev = ideas.gate1(rows, cost=0.0)["ideas"]
    return {k: (R["main"].get("p"), R["plain"].get("p") if "plain" in R else None, R["pass"], R["main"]["n"]) for k, R in ev.items()}

def no_look_ahead(seed=5):
    """Scramble every price after the sampled day: the signals must not move."""
    T = walks(seed, 40, 900); cut = 700; day = T[0]["dates"][cut]; r = random.Random(1)
    U = [{**t, "p": t["p"][:cut+1] + [x * math.exp(r.gauss(0, .3)) for x in t["p"][cut+1:]]} for t in T]
    pick = lambda tapes: sorted((x[ideas.SYM], x[ideas.DATE], x[ideas.SETUP], *x[ideas.TREND:ideas.RBAR]) for x in ideas.build(tapes, "x", floor=0)[0] if x[ideas.DATE] <= day)
    a, b = pick(T), pick(U); return len(a), a == b

if __name__ == "__main__":
    reps = int(sys.argv[1]) if len(sys.argv) > 1 else 40
    print("signals unchanged when every later price is scrambled:", no_look_ahead())
    f = lambda ev: {k: (R["main"]["n"], round(R["main"].get("diff", 0) * 100, 2), "PASS" if R["pass"] else R["why"][0]) for k, R in ev["ideas"].items()}
    print("planted momentum, +0.03% a day:", json.dumps(f(ideas.gate1(ideas.build(walks(77, 200, 5000, .0003), "m", floor=0)[0], cost=0.0))))
    print("planted wave 2 to 3 long:", json.dumps(f(ideas.gate1(ideas.build(selftest.panel(9001, 100, 4000, "wave2 long", .05), "w", floor=0)[0], cost=0.0))))
    with ProcessPoolExecutor() as ex: R = list(ex.map(one, range(100, 100 + reps)))
    for k in ideas.IDEAS:
        p = [x[k][0] for x in R if x[k][0] is not None and x[k][3] >= 200]; q = [x[k][1] for x in R if x[k][1] is not None and x[k][3] >= 200]
        print(f"  {k}: main p<0.05 in {sum(v < .05 for v in p)}/{len(p)}" + (f", against plain p<0.05 in {sum(v < .05 for v in q)}/{len(q)}" if q else "") + f", clears gate 1 in {sum(x[k][2] for x in R)}/{reps}")
    print(f"panels of pure luck where at least one idea clears gate 1 (no costs): {sum(any(v[2] for v in x.values()) for x in R)}/{reps}")
