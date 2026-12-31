#!/usr/bin/env python3
"""Build Panel A (screening) and the fresh panels (final exam). Needs: pip install rdata numpy
    python prepare_fresh_panels.py path/to/qrmdata path/to/skfolio-datasets outdir

Prints dates and counts only. qrmdata: CRAN, GPL-2 | GPL-3. skfolio-datasets: open repository, for testing and examples."""
import csv, datetime as dt, gzip, json, pathlib, sys, warnings
import numpy as np, rdata
warnings.filterwarnings("ignore")
from prepare_calibration import CAL

def xts(path):
    box = {}
    def keep(o, a): box["v"] = (o, a); return o
    rdata.conversion.convert(rdata.parser.parse_file(path), constructor_dict={**rdata.conversion.DEFAULT_CLASS_MAP, "xts": keep, "zoo": keep})
    o, a = box["v"]
    return np.asarray(o, float), [str(x) for x in a["dimnames"][1]], [(dt.date(1970, 1, 1) + dt.timedelta(days=int(s // 86400))).isoformat() for s in np.asarray(a["index"], float)]

def table(path):
    with gzip.open(path, "rt") as f: R = list(csv.reader(f))
    return np.array([[float(x) if x else np.nan for x in r[1:]] for r in R[1:]]), R[0][1:], [r[0][:10] for r in R[1:]]

def tapes(data, first, skip=(), last="9999"):
    X, N, D = data; out = []; end = max(d for d in D if d <= last)
    for j, n in enumerate(N):
        k = [i for i in range(len(D)) if first <= D[i] <= last and np.isfinite(X[i, j]) and X[i, j] > 0]
        if n not in skip and len(k) > 300:
            out.append({"sym": n, "dates": [D[i] for i in k], "p": [float(X[i, j]) for i in k], "ended": D[k[-1]] < end})
    return out

def main(qrm, skf, out):
    out = pathlib.Path(out); out.mkdir(parents=True, exist_ok=True); q = lambda n: xts(f"{qrm}/data/{n}.rda"); s = lambda n: table(f"{skf}/datasets/{n}_dataset.csv.gz")
    sp = q("SP500_const"); seen = set(sp[1]) | {x.replace("-", ".") for x in sp[1]} | {x.replace(".", "-") for x in sp[1]} | CAL
    P = {"panel_a": tapes(sp, "1990-01-01", CAL), "us": tapes(s("nasdaq"), "2018-01-01", seen),
         "uk": tapes(q("FTSE_const"), "2000-01-01"), "euro": tapes(q("EURSTX_const"), "2000-01-01"), "hk": tapes(q("HSI_const"), "2000-01-01"),
         "uk_late": tapes(s("ftse100"), "2014-10-01")}
    for n, T in P.items():
        (out / f"{n}.json").write_text(json.dumps(T))
        print(f"{n}: {len(T)} stocks, {sum(len(t['p']) for t in T):,} closes, {min(t['dates'][0] for t in T)} to {max(t['dates'][-1] for t in T)}, {sum(t['ended'] for t in T)} stopped early")
if __name__ == "__main__": main(*sys.argv[1:4])
