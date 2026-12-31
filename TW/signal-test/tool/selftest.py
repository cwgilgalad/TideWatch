#!/usr/bin/env python3
"""Prove the kit where the answer is known. Needs Node.   python selftest.py [reps] [first seed]

1. Random walks: how often does a 5% test call a setup an edge? It should be about 5%.
2. A planted edge: is it found, and in the right setup only?
3. A stock that collapses and stops trading: counted as a loss for a long, not dropped."""
import json, math, subprocess, sys
import freeze, runner, stats

def panel(seed, stocks=60, bars=2600, plant="", drift=0.0):
    _, m = freeze.load_frozen()
    out = subprocess.run(["node", str(runner.HERE / "selftest_gen.js"), str(freeze.ENGINE_DIR / m["file"]), str(seed), str(stocks), str(bars), plant, str(drift)],
                         capture_output=True, text=True, check=True).stdout
    return [json.loads(l) for l in out.splitlines()]

def null(reps, seed0, workers=None):
    hits = {h: [0, 0] for h in ("pooled", "day", "swing")}; conf = 0; two = [0, 0]
    claims = stats.claimed_edges(freeze.load_frozen()[0])
    for k in range(reps):
        rows = runner.sample(panel(seed0 + k), opts={"floor": 0}, workers=workers)
        ev = stats.evaluate(rows, claims, check=False)
        conf += any(ev["setups"][s]["verdict"] == "confirmed" for s in stats.CLAIMED)
        for s in stats.SETUPS:
            for how, D in (("pooled", "D1"), ("day", "D2"), ("swing", "D3")):
                r = ev["setups"][s][D]
                if r["n"] >= 200 and "p" in r:
                    hits[how][0] += r["p"] < .05; hits[how][1] += 1
                    if how == "pooled": two[0] += not (r["lo"] <= 0 <= r["hi"]); two[1] += 1
    return {"reps": reps, "one_sided_5pct": hits, "two_sided_95_misses": two, "panels_with_a_false_confirmation": conf}

def planted(seed=9001, setup="abc long", drift=0.10):
    rows = runner.sample(panel(seed, plant=setup, drift=drift), opts={"floor": 0})
    ev = stats.evaluate(rows, stats.claimed_edges(freeze.load_frozen()[0]), check=False)
    return {s: (ev["setups"][s]["D1"]["n"], round(ev["setups"][s]["D1"].get("diff", 0) * 100, 1), ev["setups"][s]["verdict"]) for s in stats.SETUPS}

def delisting():
    t = panel(77, stocks=1, bars=600)[0]
    k = 401; p = t["p"][:k] + [t["p"][k - 1] * f for f in (.6, .3, .05)]
    dead = {"sym": "DEAD", "dates": t["dates"][:k + 3], "p": p, "ended": True}
    row = [r for r in runner.sample([dead], opts={"floor": 0}, calendar=t["dates"]) if r[stats.DATE] == t["dates"][400]]
    gone = [r for r in runner.sample([{**dead, "ended": False}], opts={"floor": 0}, calendar=t["dates"]) if r[stats.DATE] == t["dates"][400]]
    ok = len(row) == 1 and row[0][stats.UP] == 0 and row[0][stats.DN] == 1 and not gone
    # and a quiet one that is taken over: settled on the sign of its last price
    q = {"sym": "CASH", "dates": t["dates"][:404], "p": t["p"][:401] + [t["p"][400] * 1.001] * 3, "ended": True}
    r2 = [r for r in runner.sample([q], opts={"floor": 0}, calendar=t["dates"]) if r[stats.DATE] == t["dates"][400]]
    return ok and r2[0][stats.UP] == 1

if __name__ == "__main__":
    reps = int(sys.argv[1]) if len(sys.argv) > 1 else 4; seed = int(sys.argv[2]) if len(sys.argv) > 2 else 1000
    if "--null-only" not in sys.argv:
        print("collapse counted as a loss, takeover settled at last price:", delisting())
        for s, v in planted().items(): print("  planted 'abc long':", s, v)
    print(json.dumps(null(reps, seed, 1 if "--null-only" in sys.argv else None)))
