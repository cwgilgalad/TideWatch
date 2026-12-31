#!/usr/bin/env python3
"""The signal test. Runs the frozen engine over a panel file and prints the protocol's numbers.

    python study.py panel.json --name "Panel A" [--out results.json] [--floor 2]

A panel is a JSON list of {sym, dates[], p[], ended}. `ended` is true for a stock that stopped trading
before the data did, so its last trades are settled instead of dropped."""
import argparse, json, pathlib, sys, time
import freeze, runner, stats

def pc(x): return "" if x is None else f"{x*100:5.1f}"
def table(ev, claims):
    L = [f"{'setup':<18}{'n':>7}  {'right':>6} {'market':>6}  {'edge (95% range)':<22}{'claim':>6} {'Holm p':>7}  {'same-day edge':<20}{'vs plain swing':<20}{'halves':<14}verdict"]
    r3 = lambda D: f"{D['diff']*100:+.1f} ({D['lo']*100:+.1f} to {D['hi']*100:+.1f})" if "lo" in D else "-"
    for s, R in ev["setups"].items():
        D = R["D1"]
        if "lo" not in D: L.append(f"{s:<18}{D['n']:>7}  too few"); continue
        L.append(f"{s:<18}{D['n']:>7,}  {pc(D['rate']):>6} {pc(D['base']):>6}  {r3(D):<22}{claims[s]['edge']*100:+6.1f} "
                 f"{format(R['holm'], '.3f') if 'holm' in R else '':>7}  {r3(R['D2']):<20}{r3(R['D3']):<20}"
                 f"{R['H1'].get('diff',0)*100:+.1f} / {R['H2'].get('diff',0)*100:+.1f}".ljust(14) + f"  {R['verdict']}")
    L.append("\nPer trade, after costs (20 bp; 50 bp in brackets). Longs: above the same trade on the average stock that day. Shorts: above zero.")
    for s, R in ev["setups"].items():
        if "lo" in R["net"]:
            a, b = R["net"], R["net50"]
            L.append(f"  {s:<18}{a['diff']*100:+.2f}% ({a['lo']*100:+.2f} to {a['hi']*100:+.2f})   [{b['diff']*100:+.2f}%]   survives: {'yes' if R['survives_costs'] else 'no'}")
    L.append("\nPer trade before costs, against the same trade on the average stock that day (longs and shorts alike).")
    for s, R in ev["setups"].items():
        if "lo" in R["gross"]: g = R["gross"]; L.append(f"  {s:<18}{g['diff']*100:+.2f}% ({g['lo']*100:+.2f} to {g['hi']*100:+.2f})")
    L.append("\nChecks on the edge: yearly clusters · half-year bootstrap · entry one day later")
    for s, R in ev["setups"].items():
        if "boot" in R and "lo" in R.get("D1year", {}):
            y, b, l = R["D1year"], R["boot"], R["lag"]
            L.append(f"  {s:<18}{y['lo']*100:+.1f} to {y['hi']*100:+.1f} · {b[0]*100:+.1f} to {b[1]*100:+.1f} · {l['diff']*100:+.1f}")
    return "\n".join(L)

def main():
    ap = argparse.ArgumentParser(); ap.add_argument("panel"); ap.add_argument("--name", default="panel"); ap.add_argument("--out")
    ap.add_argument("--floor", type=float, default=2.0); a = ap.parse_args()
    code, meta = freeze.load_frozen(); claims = stats.claimed_edges(code); t0 = time.time()
    tapes = json.loads(pathlib.Path(a.panel).read_text())
    rows = runner.sample(tapes, opts={"floor": a.floor})
    ev = stats.evaluate(rows, claims)
    dead = sum(1 for t in tapes if t["ended"])
    head = (f"{a.name}: {len(tapes)} stocks ({dead} stopped trading before the data ends), {len(rows):,} samples, "
            f"{ev['first']} to {ev['last']}, halves split at {ev['mid']}\nengine {meta['version']} {meta['sha256'][:16]}, prices at least ${a.floor:g}\n")
    txt = head + "\n" + table(ev, claims); print(txt); print(f"\n{time.time()-t0:.0f} s", file=sys.stderr)
    if a.out:
        pathlib.Path(a.out + ".json").write_text(json.dumps({"name": a.name, "engine": meta, "stocks": len(tapes), "stopped": dead, "samples": len(rows), "floor": a.floor, **ev}, indent=1))
        pathlib.Path(a.out + ".txt").write_text(txt + "\n")
if __name__ == "__main__": main()
