#!/usr/bin/env python3
"""Build Panels A and B from the CRAN packages qrmdata and huge (GPL). Needs: pip install rdata numpy
    python prepare_public_panels.py path/to/qrmdata path/to/huge outdir"""
import datetime as dt, json, math, pathlib, sys, warnings
import numpy as np, rdata
warnings.filterwarnings("ignore")
from prepare_calibration import CAL
SPLITS = [1/2, 2/3, 1/3, 1/4, 1/5, 8, 10, 5, 4, 3, 2]     # 4:5 and 3:4 shapes are left out: 75 of 79 were real falls
TOL = 0.05          # log distance to a standard split ratio

def panel_a(qrm):
    box = {}
    def keep(o, a): box["v"] = (o, a); return o
    rdata.conversion.convert(rdata.parser.parse_file(f"{qrm}/data/SP500_const.rda"),
                             constructor_dict={**rdata.conversion.DEFAULT_CLASS_MAP, "xts": keep, "zoo": keep})
    o, a = box["v"]; X = np.asarray(o, float); names = [str(x) for x in a["dimnames"][1]]
    D = [(dt.date(1970, 1, 1) + dt.timedelta(days=int(s // 86400))).isoformat() for s in np.asarray(a["index"], float)]
    return X, names, D

def main(qrm, huge, out):
    out = pathlib.Path(out); out.mkdir(parents=True, exist_ok=True)
    X, N, D = panel_a(qrm); A = []
    for j, n in enumerate(N):
        if n in CAL: continue
        k = [i for i in range(len(D)) if D[i] >= "1990-01-01" and np.isfinite(X[i, j])]
        if len(k) > 260: A.append({"sym": n, "dates": [D[i] for i in k], "p": [float(X[i, j]) for i in k], "ended": D[k[-1]] < D[-1]})
    s = rdata.conversion.convert(rdata.parser.parse_file(f"{huge}/data/stockdata.rda"))["stockdata"]
    P = np.asarray(s["data"], float); T = [str(x) for x in np.asarray(s["info"]).reshape(3, -1)[0]]
    dB = [d for d in D if "2003-01-01" <= d < "2008-01-01"]; assert len(dB) == P.shape[0]
    iB = [D.index(d) for d in dB]
    def repair(c):
        c = c.copy(); n = 0
        for i in range(1, len(c)):
            r = c[i] / c[i - 1]
            f = min(SPLITS, key=lambda f: abs(math.log(r / f)))
            if (r < .82 or r > 1.9) and abs(math.log(r / f)) < TOL: c[:i] *= f; n += 1
        return c, n
    # check the repair against Panel A's adjusted series on the shared names
    tp = fp = fn = 0
    for j, t in enumerate(T):
        if t in N:
            a = X[iB, N.index(t)]; b = P[:, j]
            if not np.isfinite(a).all(): continue
            fixed, _ = repair(b)
            true = np.abs(np.diff(np.log(a)) - np.diff(np.log(b))) > .18; did = np.abs(np.diff(np.log(fixed)) - np.diff(np.log(b))) > .18
            tp += int((true & did).sum()); fp += int((did & ~true).sum()); fn += int((true & ~did).sum())
    B = []; reps = 0
    for j, t in enumerate(T):
        if t not in N and t not in CAL:
            c, k = repair(P[:, j]); reps += k
            B.append({"sym": t, "dates": dB, "p": [float(v) for v in c], "ended": False})
    json.dump(A, open(out / "panel_a.json", "w")); json.dump(B, open(out / "panel_b.json", "w"))
    print(f"Panel A: {len(A)} stocks, {sum(len(t['p']) for t in A):,} bars, {A[0]['dates'][0]} to {D[-1]}, ended early: {[t['sym'] for t in A if t['ended']]}")
    print(f"Panel B: {len(B)} stocks, {len(dB)} days, {reps} splits repaired. Repair on shared names: {tp} right, {fp} wrong, {fn} missed")
if __name__ == "__main__": main(*sys.argv[1:4])
