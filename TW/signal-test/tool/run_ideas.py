#!/usr/bin/env python3
"""Gate 1 on Panel A, then the fresh data once, for the finalists only.
    python run_ideas.py gate1 panelsdir resultsdir
    python run_ideas.py final panelsdir resultsdir      (refuses to run twice, or without finalists)"""
import hashlib, json, pathlib, sys, time
import ideas, stats

def load(d, n): return json.loads((d / f"{n}.json").read_text())
def strip(o): return {k: strip(v) for k, v in o.items() if k != "psi"} if isinstance(o, dict) else o

def gate1(P, R):
    rows, _ = ideas.build(load(P, "panel_a"), "a"); ev = ideas.gate1(rows, cost=.002, mid="2003-06-18", parallel=True)
    txt = f"Gate 1: Panel A, {len({r[0] for r in rows})} stocks, {len(rows):,} samples, {ev['first']} to {ev['last']}, halves split at {ev['mid']}, 20 bp a trade\n\n" + ideas.table(ev)
    fin = [k for k, v in ev["ideas"].items() if v["pass"]]; txt += f"\n\nFinalists: {', '.join(fin) or 'none'}"
    print(txt); (R / "gate1.txt").write_text(txt + "\n"); (R / "gate1.json").write_text(json.dumps(strip(ev), indent=1))

def fresh(P):
    us, _ = ideas.build(load(P, "us"), "us"); ab, dropped = [], {}
    for n, start in (("uk", None), ("euro", None), ("hk", None), ("uk_late", "2016-01-01")):
        r, j = ideas.build(load(P, n), n, floor=0, drop_jumps=True, start=start); ab += r; dropped[n] = j
    return us, ab, dropped

def judge(us, ab, names, seen, c_us=.005, c_ab=.002):
    """Section 6, gate 2."""
    out = {}
    for k in names:
        A = lambda kind, against, a=0.0, b=0.0: (ideas.edge(us, k, kind, against), ideas.edge(ab, k, kind, against), a, b)
        def pack(kind, against, a=0.0, b=0.0):
            e1, e2, *_ = A(kind, against); return {"avg": ideas.average(e1, e2, a, b), "us": ideas.test(e1, a), "abroad": ideas.test(e2, b)}
        out[k] = {"words": ideas.IDEAS[k][3], "main": pack("r40", "day", c_us, c_ab), "gross": pack("r40", "day"), "hit": pack("hit", "day"), "trade": pack("trade", "day", c_us, c_ab)}
        if ideas.IDEAS[k][1]: out[k]["plain"] = pack("r40", "plain")
    for k, a in zip(names, stats.holm([out[k]["main"]["avg"].get("p", 1.0) for k in names])): out[k]["holm"] = a
    for k in names:
        R = out[k]; m = R["main"]
        why = [w for w, ok in (("not above zero after costs", R["holm"] < .05), ("not in both parts", m["us"].get("diff", -1) > 0 and m["abroad"].get("diff", -1) > 0),
                               ("not right more often", R["hit"]["avg"].get("diff", -1) > 0),
                               ("adds nothing to plain signals", "plain" not in R or (R["plain"]["avg"].get("diff", -1) > 0 and R["plain"]["avg"].get("p", 1) < .05))) if not ok]
        R["why"] = why; R["seen"] = seen[k]
        R["verdict"] = "passed" if not why else "failed" if m["avg"].get("hi", 9) < seen[k] else "still open"
    return out

def final(P, R):
    if (R / "final.json").exists(): raise SystemExit("the fresh data has been used; it is not run twice")
    g = json.loads((R / "gate1.json").read_text())["ideas"]; fin = [k for k in g if g[k]["pass"]]
    if not fin: raise SystemExit("nothing cleared gate 1, so the fresh data stays closed")
    us, ab, dropped = fresh(P); out = judge(us, ab, fin, {k: g[k]["main"]["diff"] for k in fin})
    f = lambda D: f"{D['diff']*100:+.2f}% ({D['lo']*100:+.2f} to {D['hi']*100:+.2f}), p {D['p']:.3f}, {D['n']:,} trades" if "lo" in D else f"too few ({D['n']})"
    L = [f"Final exam: fresh US {len(us):,} samples, {len({r[0] for r in us})} stocks; abroad {len(ab):,} samples, {len({r[0] for r in ab})} stocks. Dropped for file errors: {dropped}"]
    for k, r in out.items():
        L.append(f"\n{k} {r['words']}: {r['verdict'].upper()}" + (f" ({', '.join(r['why'])})" if r["why"] else "") + f"   Holm p {r['holm']:.3f}, size in Panel A {r['seen']*100:+.2f}%")
        for name in ("main", "gross", "hit", "trade", "plain"):
            if name in r: L += [f"  {name:<6}{w:<8}{f(r[name][w])}" for w in ("avg", "us", "abroad")]
    print("\n".join(L)); (R / "final.txt").write_text("\n".join(L) + "\n"); (R / "final.json").write_text(json.dumps(strip(out), indent=1))

if __name__ == "__main__":
    {"gate1": gate1, "final": final}[sys.argv[1]](pathlib.Path(sys.argv[2]), pathlib.Path(sys.argv[3]))
