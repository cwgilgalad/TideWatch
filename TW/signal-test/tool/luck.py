#!/usr/bin/env python3
"""How easily does luck produce a "Strong" label? Added after the main result, so it explains and decides nothing.

Draws 40 random stocks and a random five-year stretch from a panel, many times, and applies the app's own tier
rule to each draw: at least 200 samples, 95% Wilson lower bound above the market, and ahead of it in both halves.
    python luck.py panel.json [draws]"""
import json, math, random, sys
from collections import Counter, defaultdict
import runner, stats

def wilson_lo(k, n):
    z = 1.96; p = k / n
    return ((p + z*z/(2*n)) - z * math.sqrt(p*(1-p)/n + z*z/(4*n*n))) / (1 + z*z/n)

def main(path, draws=1000, seed=20261230):
    rows = runner.sample(json.load(open(path))); by = defaultdict(lambda: defaultdict(lambda: [0, 0]))
    half = lambda d: (int(d[:4]) * 2 + (d[5:7] > "06"))
    span = defaultdict(set)
    for r in rows:
        h = half(r[0+1]); c = by[r[stats.SYM], h]; span[h].add(r[stats.SYM])
        c["base"][0] += 1; c["base"][1] += r[stats.UP]
        if r[stats.SETUP]: a = c[r[stats.SETUP]]; a[0] += 1; a[1] += r[stats.UP] if r[stats.SETUP].endswith("long") else r[stats.DN]
    hs = sorted(span); rnd = random.Random(seed); strong = Counter(); some = two = nsome = 0; edges = defaultdict(list)
    allT = Counter()
    for (s, h), c in by.items():
        for k, (n, y) in c.items(): allT[k, 0] += n; allT[k, 1] += y
    up = allT["base", 1] / allT["base", 0]      # each setup's own edge in the whole panel, taken off for the "pure luck" figure
    own = {s: (allT[s, 1] / allT[s, 0] - (up if s.endswith("long") else 1 - up)) if allT[s, 0] else 0 for s in stats.SETUPS}
    for _ in range(draws):
        i = rnd.randrange(1, len(hs) - 9); H = hs[i:i + 10]
        names = sorted(set.intersection(*(span[h] for h in H))); pick = rnd.sample(names, 40)
        T = [Counter(), Counter()]
        for m, h in enumerate(H):
            for s in pick:
                for k, (n, y) in by[s, h].items(): T[m >= 5][k, 0] += n; T[m >= 5][k, 1] += y
        got = nul = 0
        for s in stats.SETUPS:
            lg = s.endswith("long"); f = lambda t: t["base", 1] / t["base", 0] if lg else 1 - t["base", 1] / t["base", 0]
            tot = T[0] + T[1]; n, k = tot[s, 0], tot[s, 1]
            if n: edges[s].append(k / n - f(tot))
            if n >= 200 and wilson_lo(k, n) > f(tot) and all(t[s, 0] and t[s, 1] / t[s, 0] > f(t) for t in T): strong[s] += 1; got += 1
            g = lambda t: f(t) + own[s]
            if n >= 200 and wilson_lo(k, n) > g(tot) and all(t[s, 0] and t[s, 1] / t[s, 0] > g(t) for t in T): nul += 1
        some += got > 0; two += got > 1; nsome += nul > 0
    print(f"{draws} draws of 40 stocks and 5 years: at least one Strong label in {some/draws:.0%}, two or more in {two/draws:.0%}")
    print(f"with every setup's own panel-wide edge taken off, so only luck is left: at least one in {nsome/draws:.0%}\n(the draws overlap: 25 years hold only about five separate five-year stretches)")
    for s in stats.SETUPS:
        e = sorted(edges[s]); print(f"  {s:<18} Strong in {strong[s]/draws:5.1%}   edge seen, middle 95%: {e[int(.025*len(e))]*100:+.1f} to {e[int(.975*len(e))]*100:+.1f} points")
if __name__ == "__main__": main(sys.argv[1], *(int(x) for x in sys.argv[2:3]))
