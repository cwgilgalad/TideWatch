"""The comparisons and their uncertainty. Standard library only.

A row is (sym, date, setup, b, up, dn, bars, ratio, lagUp, lagDn, lagRatio, swing)."""
import math, random
from collections import defaultdict

SYM, DATE, SETUP, B, UP, DN, BARS, RATIO, LUP, LDN, LRATIO, SWING = range(12)
SETUPS = ["abc long", "wave2 short", "complete long", "complete short",
          "abc short", "wave2 long", "approaching long", "approaching short", "impulse long", "impulse short"]
CLAIMED = SETUPS[:4]

def half_year(d): return d[:4] + ("a" if d[5:7] <= "06" else "b")
def year(d): return d[:4]

# ---- Student t, from the regularised incomplete beta function ----
def _betacf(a, b, x):
    tiny, c, d = 1e-300, 1.0, 1 - (a + b) * x / (a + 1)
    d = 1 / (d if abs(d) > tiny else tiny); h = d
    for m in range(1, 400):
        for num in (m * (b - m) * x / ((a + 2 * m - 1) * (a + 2 * m)),
                    -(a + m) * (a + b + m) * x / ((a + 2 * m) * (a + 2 * m + 1))):
            d = 1 + num * d; d = 1 / (d if abs(d) > tiny else tiny)
            c = 1 + num / c; c = c if abs(c) > tiny else tiny
            h *= d * c
        if abs(d * c - 1) < 1e-13: break
    return h
def _betai(a, b, x):
    if x <= 0: return 0.0
    if x >= 1: return 1.0
    f = math.exp(math.lgamma(a + b) - math.lgamma(a) - math.lgamma(b) + a * math.log(x) + b * math.log(1 - x))
    return f * _betacf(a, b, x) / a if x < (a + 1) / (a + b + 2) else 1 - f * _betacf(b, a, 1 - x) / b
def t_sf(t, df):
    p = 0.5 * _betai(df / 2, 0.5, df / (df + t * t))
    return p if t > 0 else 1 - p
def t_crit(df, q=0.975):
    lo, hi = 0.0, 1000.0
    for _ in range(200):
        mid = (lo + hi) / 2
        if t_sf(mid, df) > 1 - q: lo = mid
        else: hi = mid
    return (lo + hi) / 2

# ---- two-way clustered standard error of a sum of influence values ----
def _twoway(psi, rows, tkey):
    T, S, TS = defaultdict(float), defaultdict(float), defaultdict(float)
    for v, r in zip(psi, rows):
        k = tkey(r[DATE])
        T[k] += v; S[r[SYM]] += v; TS[k, r[SYM]] += v
    g = lambda D: sum(v * v for v in D.values()) * (len(D) / (len(D) - 1) if len(D) > 1 else float("nan"))
    vt, vs, vts = g(T), g(S), g(TS)
    return math.sqrt(max(vt + vs - vts, vt, vs)), len(T)

def outcome(kind, long, cost=0.0):
    """The value a row contributes: hit = right way first, ret = signed net return, lag = entry one bar later."""
    if kind == "hit": return (lambda r: r[UP]) if long else (lambda r: r[DN])
    if kind == "laghit": return (lambda r: r[LUP]) if long else (lambda r: r[LDN])
    if kind == "ret": return (lambda r: r[RATIO] - 1 - cost) if long else (lambda r: 1 - r[RATIO] - cost)
    raise ValueError(kind)

def compare(rows, setup, how="pooled", kind="hit", tkey=half_year, keep=None):
    """Setup minus base. how: pooled (D1), day (D2), swing (D3: same day and same current swing), zero (against 0)."""
    long = setup.endswith("long"); f = outcome(kind, long)
    if keep: rows = [r for r in rows if keep(r)]
    if how == "swing":
        sw = [r[SWING] for r in rows if r[SETUP] == setup]
        if sw:
            m = max(set(sw), key=sw.count)          # the swing this setup is defined on
            rows = [r for r in rows if r[SWING] == m]
    y = [f(r) for r in rows]; isS = [r[SETUP] == setup for r in rows]
    n, N = sum(isS), len(rows)
    out = {"setup": setup, "n": n, "N": N}
    if n < 2: return out
    rate = sum(v for v, s in zip(y, isS) if s) / n
    if how == "pooled":
        base = sum(y) / N
        psi = [((v - rate) / n if s else 0.0) - (v - base) / N for v, s in zip(y, isS)]
    elif how == "zero":
        base = 0.0
        psi = [(v - rate) / n if s else 0.0 for v, s in zip(y, isS)]
    else:
        nd, Nd, Ud = defaultdict(int), defaultdict(int), defaultdict(float)
        for v, s, r in zip(y, isS, rows):
            Nd[r[DATE]] += 1; Ud[r[DATE]] += v; nd[r[DATE]] += s
        bd = {d: Ud[d] / Nd[d] for d in Nd}
        base = sum(nd[d] * bd[d] for d in nd) / n
        diff = rate - base
        psi = [((v - bd[r[DATE]] - diff) / n if s else 0.0) - nd[r[DATE]] / n * (v - bd[r[DATE]]) / Nd[r[DATE]]
               for v, s, r in zip(y, isS, rows)]
    se, G = _twoway(psi, rows, tkey)
    # only half-years in which the setup occurred carry information about it
    G = min(G, len({tkey(r[DATE]) for r, s in zip(rows, isS) if s}))
    d = rate - base
    out.update(rate=rate, base=base, diff=d, se=se, G=G)
    if G > 1 and se > 0:
        c = t_crit(G - 1)
        out.update(lo=d - c * se, hi=d + c * se, p=t_sf(d / se, G - 1))
    return out

def bootstrap(rows, setup, reps=2000, seed=20261230, tkey=half_year):
    """D1 again, resampling whole half-years. A check on the formula above."""
    long = setup.endswith("long"); f = outcome("hit", long); A = defaultdict(lambda: [0, 0, 0, 0])
    for r in rows:
        a, v = A[tkey(r[DATE])], f(r)
        a[2] += v; a[3] += 1
        if r[SETUP] == setup: a[0] += v; a[1] += 1
    B, rnd, D = list(A.values()), random.Random(seed), []
    for _ in range(reps):
        k = [sum(c) for c in zip(*(B[rnd.randrange(len(B))] for _ in B))]
        if k[1]: D.append(k[0] / k[1] - k[2] / k[3])
    D.sort()
    return D[int(.025 * len(D))], D[int(.975 * len(D))]

def holm(ps):
    """Holm-adjusted p-values, same order as given."""
    idx, m, worst, out = sorted(range(len(ps)), key=lambda i: ps[i]), len(ps), 0.0, [1.0] * len(ps)
    for rank, i in enumerate(idx):
        worst = max(worst, min(1.0, (m - rank) * ps[i])); out[i] = worst
    return out

def claimed_edges(engine_code):
    """The app's own claimed edge per setup, read from the frozen engine's CALIBRATION table."""
    import re
    blk = re.search(r"const CALIBRATION = \{(.*?)\n\};", engine_code, re.S).group(1)
    B = list(map(int, re.search(r"base: \[([^\]]+)\]", blk).group(1).split(",")))
    up = (B[1] + B[3]) / (B[0] + B[2]); out = {}
    for k, v in re.findall(r"'([a-z0-9]+ (?:long|short))': \[([^\]]+)\]", blk):
        a = list(map(int, v.split(","))); r = (a[1] + a[3]) / (a[0] + a[2]); b = up if k.endswith("long") else 1 - up
        out[k] = {"n": a[0] + a[2], "rate": r, "base": b, "edge": r - b}
    return out

def evaluate(rows, claims, cost=0.002, check=True):
    """Every number the protocol asks for, and its verdict."""
    dates = sorted({r[DATE] for r in rows}); mid = dates[len(dates) // 2]; res = {}
    for s in SETUPS:
        long = s.endswith("long")
        R = {"D1": compare(rows, s), "D2": compare(rows, s, "day"), "D3": compare(rows, s, "swing"),
             "H1": compare(rows, s, keep=lambda r: r[DATE] < mid), "H2": compare(rows, s, keep=lambda r: r[DATE] >= mid)}
        net = compare(rows, s, "day" if long else "zero", "ret")
        R["gross"] = compare(rows, s, "day", "ret")
        for name, c in (("net", cost), ("net50", 0.005)):
            m = dict(net)
            if "se" in m and m.get("se"):
                m["diff"] = net["diff"] - c; q = t_crit(m["G"] - 1)
                m.update(lo=m["diff"] - q * m["se"], hi=m["diff"] + q * m["se"], p=t_sf(m["diff"] / m["se"], m["G"] - 1))
            R[name] = m
        if check and R["D1"]["n"] >= 2:
            R["D1year"] = compare(rows, s, tkey=year); R["boot"] = bootstrap(rows, s); R["lag"] = compare(rows, s, kind="laghit")
        res[s] = R
    adj = holm([res[s]["D1"].get("p", 1.0) for s in CLAIMED])
    for s, a in zip(CLAIMED, adj): res[s]["holm"] = a
    for s in SETUPS:
        R, D = res[s], res[s]["D1"]
        halves = R["H1"].get("diff", -1) > 0 and R["H2"].get("diff", -1) > 0
        p = R.get("holm", D.get("p", 1.0))
        if D["n"] < 200: v = "too few samples"
        elif p < .05 and R["D2"].get("p", 1) < .05 and halves: v = "confirmed" if s in CLAIMED else "looks positive (exploratory)"
        elif s in CLAIMED: v = "not confirmed, claimed size ruled out" if D["hi"] < claims[s]["edge"] else "not confirmed, still open"
        else: v = "no edge shown (exploratory)"
        R["verdict"] = v; R["survives_costs"] = bool(R["net"].get("p", 1) < .05)
    return {"mid": mid, "first": dates[0], "last": dates[-1], "setups": res}
