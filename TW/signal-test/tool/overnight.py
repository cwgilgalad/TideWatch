#!/usr/bin/env python3
"""One overnight run: the first test on the sample with dead companies, then the two extra ideas on the same prices.

    python overnight.py            # about 9.5 hours, nearly all of it waiting for Tiingo. Stop and restart any time.
    python overnight.py --run-only # rerun the numbers on what is already downloaded

Everything about the key, the limits and the sample is in tiingo_study.py, which this calls unchanged. If you had
already started tiingo_study.py in the older folder, copy its panel-c folder into this one and nothing is downloaded twice."""
import json, pathlib, sys
import freeze, ideas, runner, stats, tiingo_study as C

NAMES, COST = ["W8", "P1"], .005

def verdicts(ev):
    """Gate 1, with the Holm-adjusted p in place of the plain one."""
    for k in NAMES:
        R = ev["ideas"][k]; first = "not above zero after costs"
        if R["holm"] >= .05 and first not in R["why"]: R["why"].insert(0, first)
        R["pass"] = not R["why"]
    return ev

def run(s):
    tapes, _ = C.build(s); rows, _ = ideas.build(tapes, "c", floor=0)
    seen = set(json.loads((pathlib.Path(__file__).with_name("seen_symbols.json")).read_text())); txt, res = [], {}
    txt.append(f"Two extra ideas on Panel C, {COST*1e4:.0f} bp a trade. {len({t['sym'] for t in tapes} & seen)} of its {len(tapes)} tickers were also in Panel A or the fresh US data.")
    for name, keep in ((f"MAIN: to {C.CUT}", lambda d: d <= C.CUT), ("SIDE: since then, decides nothing", lambda d: d > C.CUT)):
        R = [r for r in rows if keep(r[ideas.DATE])]
        if len({stats.half_year(r[ideas.DATE]) for r in R}) < 4: txt.append(f"\n== {name}: too little data"); continue
        ev = verdicts(ideas.gate1(R, cost=COST, names=NAMES)); res[name[:4]] = ev
        txt.append(f"\n== {name}\n{len(R):,} samples, {ev['first']} to {ev['last']}, halves split at {ev['mid']}\n{ideas.table(ev)}")
    out = "\n".join(txt); print("\n" + out); (C.DIR / "results-ideas.txt").write_text(out + "\n", encoding="utf-8"); (C.DIR / "results-ideas.json").write_text(json.dumps(res, indent=1))
    print(f"\nSaved to {C.DIR / 'results.txt'} and {C.DIR / 'results-ideas.txt'}. Send both back.")

if __name__ == "__main__":
    runner.preflight(); s = C.draw()
    if "--run-only" not in sys.argv: C.download(s)
    missing = [x[0] for x in s["sample"] if not (C.DIR / "prices" / f"{x[0]}.json").exists()]
    if missing: raise SystemExit(f"{len(missing)} stocks are still to be downloaded. The test runs once, on the whole sample.")
    C.run(s); run(s)
