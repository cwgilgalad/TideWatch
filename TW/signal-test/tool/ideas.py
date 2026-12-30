"""The fourteen ideas and how they are scored. The rules are in ../../PROTOCOL.md (copied here as PROTOCOL-IDEAS.md).
Standard library only. The engine, its settings and the barrier test come unchanged from the first test's files."""
import math, multiprocessing, sys
from collections import defaultdict
import runner, stats

H, LOOK, SKIP, MA, MONTH, MIN_DAY = 40, 252, 21, 200, 21, 20
# one row per stock and sampled day
SYM, DATE, PANEL, SETUP, HIT_UP, HIT_DN, R40, TREND, MKT, MOM5, REV5, HIGH5, CELL, RBAR, B = range(15)

wave = lambda setup, trend=None: (lambda r: r[SETUP] == setup and (trend is None or r[TREND] == trend))
IDEAS = {   # name: (side, wave call or None, rule, words)
    "W1": (1, "abc long", wave("abc long", 1), "A-B-C pullback, long, in an uptrend"),
    "W2": (1, "wave2 long", wave("wave2 long", 1), "Wave 2 to 3, long, in an uptrend"),
    "W3": (1, "complete long", wave("complete long", 1), "Completed impulse, long, in an uptrend"),
    "W4": (1, "impulse long", wave("impulse long", 1), "Unconfirmed impulse, long, in an uptrend"),
    "W5": (-1, "wave2 short", wave("wave2 short", 0), "Wave 2 to 3, short, in a downtrend"),
    "W6": (-1, "complete short", wave("complete short", 0), "Completed impulse, short, in a downtrend"),
    "W7": (1, "wave2 long", wave("wave2 long"), "Wave 2 to 3, long, as it is"),
    "W8": (1, "impulse long", wave("impulse long"), "Unconfirmed impulse, long, as it is"),
    "P1": (1, None, lambda r: r[MOM5] == 4, "Momentum, top fifth, long"),
    "P2": (1, None, lambda r: r[TREND] == 1, "Any stock in an uptrend, long"),
    "P3": (1, None, lambda r: r[HIGH5] == 4, "Near its 52-week high, top fifth, long"),
    "P4": (1, None, lambda r: r[TREND] == 1 and r[REV5] == 0, "Pullback in an uptrend, long"),
    "P5": (1, None, lambda r: r[MKT] == 1, "Any stock while the market is in an uptrend, long"),
    "P6": (-1, None, lambda r: r[MOM5] == 0, "Momentum, bottom fifth, short"),
}

def market_trend(tapes):
    """Equal-weight average of the panel, and for each day whether it is above its own 200-day average."""
    tot, cnt = defaultdict(float), defaultdict(int)
    for t in tapes:
        p, d = t["p"], t["dates"]
        for i in range(1, len(p)): tot[d[i]] += p[i] / p[i-1] - 1; cnt[d[i]] += 1
    level, L, out = 1.0, [], {}
    for d in sorted(tot):
        if cnt[d] < MIN_DAY: continue
        level *= 1 + tot[d] / cnt[d]; L.append(level)
        if len(L) >= MA: out[d] = int(level > sum(L[-MA:]) / MA)
    return out

def build(tapes, panel, floor=2.0, drop_jumps=False, step=5, start=None, workers=None):
    """Rows for one panel. A tape may carry `ok`, the days on which it may be sampled (used by the Tiingo sample)."""
    cal = sorted({d for t in tapes for d in t["dates"]}); grid = set(cal[::step]); mkt = market_trend(tapes)
    keep = lambda t, d: d in grid and (start is None or d >= start) and ("ok" not in t or d in t["ok"])
    jobs = [{"tape": {k: t[k] for k in ("sym", "dates", "p", "ended")}, "opts": {**runner.OPTS, "floor": floor},
             "at": [i for i, d in enumerate(t["dates"]) if i >= LOOK and keep(t, d)]} for t in tapes]
    raw, jumps = [], 0
    for t, r in zip(tapes, runner.run(jobs, workers)):
        assert t["sym"] == r["sym"]
        p, at = t["p"], {d: i for i, d in enumerate(t["dates"])}
        bad = [i for i in range(1, len(p)) if abs(math.log(p[i] / p[i-1])) > math.log(3)] if drop_jumps else []
        for date, setup, b, up, dn, bars, ratio, *_ in r["rows"]:
            i = at[date]; end = min(i + H, len(p) - 1)
            if any(i - LOOK < k <= end for k in bad): jumps += 1; continue
            raw.append((t["sym"], date, setup, up, dn, p[end] / p[i] - 1, int(p[i] > sum(p[i-MA+1:i+1]) / MA),
                        p[i-SKIP] / p[i-LOOK] - 1, p[i] / p[i-MONTH] - 1, p[i] / max(p[i-LOOK+1:i+1]), ratio - 1, b))
    days = defaultdict(list)
    for x in raw: days[x[1]].append(x)
    rows = []
    for d, X in days.items():
        n = len(X)
        if n < MIN_DAY: continue
        def bucket(k, q):
            order = sorted(range(n), key=lambda j: (X[j][k], X[j][0])); out = [0] * n
            for rank, j in enumerate(order): out[j] = rank * q // n
            return out
        m5, r5, h5, m3, r3 = bucket(7, 5), bucket(8, 5), bucket(9, 5), bucket(7, 3), bucket(8, 3)
        for j, x in enumerate(X):
            rows.append((x[0], d, panel, x[2], x[3], x[4], x[5], x[6], mkt.get(d), m5[j], r5[j], h5[j], (m3[j], r3[j], x[6]), x[10], x[11]))
    return rows, jumps

def edge(rows, idea, kind="r40", against="day", keep=None):
    """Average of the idea's rows minus their comparison group, before costs, with each row's influence on it.
    against: day = every stock of that panel and day; plain = same-day stocks like it, without the wave call; all = all days."""
    side, call, rule, _ = IDEAS[idea]
    if keep: rows = [r for r in rows if keep(r)]
    if idea == "P5": rows = [r for r in rows if r[MKT] is not None]; against = "all"
    val = {"r40": lambda r: side * r[R40], "hit": lambda r: r[HIT_UP] if side > 0 else r[HIT_DN], "trade": lambda r: side * r[RBAR]}[kind]
    key = {"day": lambda r: (r[PANEL], r[DATE]), "plain": lambda r: (r[PANEL], r[DATE], r[CELL]), "all": lambda r: r[PANEL]}[against]
    y = [val(r) for r in rows]; S = [bool(rule(r)) for r in rows]; G = [key(r) for r in rows]
    inbase = [against != "plain" or r[SETUP] != call for r in rows]
    N, U = defaultdict(int), defaultdict(float)
    for v, g, b in zip(y, G, inbase):
        if b: N[g] += 1; U[g] += v
    use = [s and N.get(g, 0) > 0 for s, g in zip(S, G)]; n = sum(use)
    if n < 2: return {"n": n}
    ns = defaultdict(int)
    for u, g in zip(use, G): ns[g] += u
    mean = sum(v for v, u in zip(y, use) if u) / n; base = sum(ns[g] * U[g] / N[g] for g in ns if ns[g]) / n; d = mean - base
    psi = []
    for v, u, g, b, r in zip(y, use, G, inbase, rows):
        e = (v - U[g] / N[g] - d) / n if u else 0.0
        if b and ns[g]: e -= ns[g] / n * (v - U[g] / N[g]) / N[g]
        if e or u: psi.append((e, r[SYM], stats.half_year(r[DATE]), u))
    return {"n": n, "mean": mean, "base": base, "diff": d, "psi": psi}

def _se(psi):
    T, S, TS = defaultdict(float), defaultdict(float), defaultdict(float)
    for e, s, h, _ in psi: T[h] += e; S[s] += e; TS[s, h] += e
    g = lambda D: sum(v * v for v in D.values()) * (len(D) / (len(D) - 1) if len(D) > 1 else float("nan"))
    vt, vs, vts = g(T), g(S), g(TS)
    return math.sqrt(max(vt + vs - vts, vt, vs)), len({h for _, _, h, u in psi if u})

def test(E, cost=0.0):
    """One edge with its interval and one-sided p, after `cost`."""
    out = {k: v for k, v in E.items() if k != "psi"}
    if "psi" not in E: return out
    se, G = _se(E["psi"]); out.update(se=se, G=G, diff=E["diff"] - cost)
    if G > 1 and se > 0:
        c = stats.t_crit(G - 1); out.update(lo=out["diff"] - c * se, hi=out["diff"] + c * se, p=stats.t_sf(out["diff"] / se, G - 1))
    return out

def average(E1, E2, c1=0.0, c2=0.0):
    """Two panels counted equally. Half-years they share are clustered together; the degrees of freedom are Welch's."""
    if "psi" not in E1 or "psi" not in E2: return {"n": E1["n"] + E2["n"]}
    (s1, g1), (s2, g2) = _se(E1["psi"]), _se(E2["psi"])
    if g1 < 2 or g2 < 2: return {"n": E1["n"] + E2["n"]}
    se = max(_se([(e / 2, *r) for e, *r in E1["psi"]] + [(e / 2, *r) for e, *r in E2["psi"]])[0], math.sqrt(s1*s1 + s2*s2) / 2)
    df = (s1*s1 + s2*s2) ** 2 / (s1 ** 4 / (g1 - 1) + s2 ** 4 / (g2 - 1)); d = (E1["diff"] - c1 + E2["diff"] - c2) / 2; c = stats.t_crit(df)
    return {"n": E1["n"] + E2["n"], "diff": d, "se": se, "df": df, "lo": d - c * se, "hi": d + c * se, "p": stats.t_sf(d / se, df)}

def _score(rows, k, cost, mid):
    E = edge(rows, k); R = {"words": IDEAS[k][3], "main": test(E, cost), "stress": test(E, .005), "gross": test(E),
         "h1": test(edge(rows, k, keep=lambda r: r[DATE] < mid), cost), "h2": test(edge(rows, k, keep=lambda r: r[DATE] >= mid), cost),
         "hit": test(edge(rows, k, "hit")), "trade": test(edge(rows, k, "trade"), cost)}
    if IDEAS[k][1]: R["plain"] = test(edge(rows, k, against="plain"))
    return R

def _forked(k): return _score(_job[0], k, *_job[1:])

def gate1(rows, cost=0.002, mid=None, names=None, parallel=False):
    """Every idea on one panel, and whether it clears the first gate."""
    global _job
    names = names or list(IDEAS); dates = sorted({r[DATE] for r in rows}); mid = mid or dates[len(dates) // 2]
    if parallel and sys.platform.startswith("linux"):      # shares the rows between processes without copying them
        _job = (rows, cost, mid)
        with multiprocessing.get_context("fork").Pool() as pool: res = dict(zip(names, pool.map(_forked, names, chunksize=1)))
    else: res = {k: _score(rows, k, cost, mid) for k in names}
    for k, a in zip(names, stats.holm([res[k]["main"].get("p", 1.0) for k in names])): res[k]["holm"] = a
    for k in names:
        R = res[k]; m = R["main"]
        why = [w for w, ok in (("too few", m["n"] >= 200), ("not above zero after costs", m.get("p", 1) < .05),
                               ("not in both halves", R["h1"].get("diff", -1) > 0 and R["h2"].get("diff", -1) > 0),
                               ("not right more often", R["hit"].get("diff", -1) > 0),
                               ("adds nothing to plain signals", "plain" not in R or (R["plain"].get("diff", -1) > 0 and R["plain"].get("p", 1) < .05))) if not ok]
        R["why"] = why; R["pass"] = not why
    return {"mid": mid, "first": dates[0], "last": dates[-1], "ideas": res}

def table(ev):
    f = lambda D: f"{D['diff']*100:+.2f}% ({D['lo']*100:+.2f} to {D['hi']*100:+.2f})" if "lo" in D else "-"
    q = lambda D: f"{D['diff']*100:+.1f}" if "diff" in D else "-"
    L = [f"{'':<4}{'idea':<51}{'trades':>8}  {'edge per trade after costs':<27}{'p':>6}{'Holm':>7}  {'halves':<15}{'right':>6} {'edge':>6}  {'against plain signals':<27}gate"]
    for k, R in ev["ideas"].items():
        m, h = R["main"], R["hit"]
        if "lo" not in m: L.append(f"{k:<4}{R['words']:<51}{m['n']:>8}  too few"); continue
        L.append(f"{k:<4}{R['words']:<51}{m['n']:>8,}  {f(m):<27}{m['p']:>6.3f}{R['holm']:>7.3f}  {R['h1'].get('diff',0)*100:+.2f} / {R['h2'].get('diff',0)*100:+.2f}  "
                 f"{h['mean']*100:>6.1f} {q(h):>6}  {f(R['plain']) if 'plain' in R else '':<27}{'PASS' if R['pass'] else 'no: ' + ', '.join(R['why'])}")
    L.append("\nBefore costs, at 50 bp a trade, and with the app's own exit (first swing either way, 20 bp or the panel's cost)")
    for k, R in ev["ideas"].items():
        if "lo" in R["main"]: L.append(f"  {k}  {f(R['gross']):<27}{R['stress']['diff']*100:+.2f}%   {f(R['trade'])}")
    return "\n".join(L)
