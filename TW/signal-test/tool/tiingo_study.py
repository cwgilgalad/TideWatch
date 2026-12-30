#!/usr/bin/env python3
"""Panel C: the same frozen test on a random sample of US stocks, delisted ones included.

    python tiingo_study.py            # draw the sample, download it, run the test. Stop and restart any time.
    python tiingo_study.py --run-only # rerun the numbers on what is already downloaded

Needs your own free Tiingo key (tiingo.com). Type it when asked, or set TIINGO_API_KEY. It is sent only to
api.tiingo.com and never written to disk. The free plan allows 50 requests an hour and 500 symbols a month, so
450 stocks take about 9.5 hours; leave it running overnight. Tiingo's free data is for your own use: keep the
panel-c folder off GitHub and don't pass it on. The results may be shared; the prices may not.

The rules for this panel are in PROTOCOL-PANEL-C.md and were written before anyone ran it."""
import csv, datetime as dt, hashlib, io, json, os, pathlib, random, re, statistics, sys, time, zipfile
import freeze, http_util, runner, stats, study
from prepare_calibration import CAL

DIR = pathlib.Path(os.environ.get("PANEL_C_DIR") or pathlib.Path(__file__).resolve().parent.parent / "panel-c")
API = http_util.test_base("TIINGO_BASE_FOR_TESTS", "https://api.tiingo.com")
LIST = http_util.test_base("TIINGO_BASE_FOR_TESTS", "https://apimedia.tiingo.com") + "/docs/tiingo/daily/supported_tickers.zip"
LOCAL = API.startswith("http://127.0.0.1"); PACE = 0 if LOCAL else 73
N, SEED, FIRST, CUT = int(os.environ.get("PANEL_C_N", 450)) if LOCAL else 450, 20261230, "1990-01-01", "2021-10-31"
EXCH = {"NYSE", "NASDAQ", "AMEX", "NYSE MKT", "NYSE ARCA", "BATS"}
FLOOR, DOLLAR_VOL = 2.0, 250_000

def draw():
    """Fix the sample before any price is seen. Drawn once; later runs reuse it."""
    f = DIR / "sample.json"
    if f.exists(): return json.loads(f.read_text())
    code, body = http_util.get(LIST, {})
    if code != 200: raise SystemExit(f"could not get Tiingo's ticker list (HTTP {code})")
    z = zipfile.ZipFile(io.BytesIO(body)); rows = list(csv.DictReader(io.TextIOWrapper(z.open(z.namelist()[0]), "utf-8")))
    ok = []
    for r in rows:
        t = r["ticker"].strip().upper()
        # a company in bankruptcy keeps its history under a five-letter ticker ending in Q, filed as over-the-counter
        listed = (r["exchange"] in EXCH and not re.fullmatch(r"[A-Z]{4}[WRUPQ]", t)) or re.fullmatch(r"[A-Z]{4}Q", t)
        if (listed and r["assetType"] == "Stock" and r["priceCurrency"] == "USD" and r["startDate"] and r["endDate"]
                and re.fullmatch(r"[A-Z]{1,5}", t) and t not in CAL
                and (dt.date.fromisoformat(r["endDate"]) - dt.date.fromisoformat(max(r["startDate"], FIRST))).days > 350):
            ok.append([t, r["startDate"], r["endDate"]])
    ok.sort(); newest = max(x[2] for x in ok); pick = random.Random(SEED).sample(ok, min(N, len(ok))); DIR.mkdir(parents=True, exist_ok=True)
    s = {"drawn_at": dt.datetime.now(dt.timezone.utc).isoformat(timespec="seconds"), "list_sha256": hashlib.sha256(body).hexdigest(),
         "eligible": len(ok), "newest": newest, "seed": SEED, "sample": pick}
    f.write_text(json.dumps(s, indent=1)); return s

def download(s):
    todo = [x for x in s["sample"] if not (DIR / "prices" / f"{x[0]}.json").exists()]
    if not todo: return
    key = http_util.get_key("TIINGO_API_KEY", "Tiingo"); (DIR / "prices").mkdir(exist_ok=True)
    print(f"{len(todo)} stocks to download, about {len(todo)*PACE/3600:.1f} hours")
    for i, (t, a, b) in enumerate(todo):
        if i: time.sleep(PACE)
        code, body = http_util.get(f"{API}/tiingo/daily/{t}/prices?startDate={FIRST}&endDate={s['newest']}&format=json", {"Authorization": f"Token {key}"}, wait=900)
        if code in (401, 403): raise SystemExit("Tiingo refused the key. Run this again with the right one.")
        if code == 404: rec = {"error": "not found"}
        elif code != 200: raise SystemExit(f"Tiingo answered HTTP {code} for {t}: {body[:200]!r}. Run this again later.")
        else:
            j = json.loads(body)
            if not isinstance(j, list): raise SystemExit(f"Tiingo sent something unexpected for {t}: {str(j)[:200]}")
            rec = {"bars": [[x["date"][:10], x["close"], x["volume"], x["splitFactor"]] for x in j if x["date"][:10] <= s["newest"]]}
        tmp = DIR / "prices" / f"{t}.tmp"; tmp.write_text(json.dumps(rec)); tmp.replace(DIR / "prices" / f"{t}.json")
        print(f"\r{i+1}/{len(todo)} {t:<6}", end="", flush=True)
    print()

def build(s):
    """Split-adjusted tapes, and for each the days on which it was liquid enough to trade, judged only from the past."""
    newest = dt.date.fromisoformat(s["newest"]); tapes, drop, seen = [], {}, {}
    gone = lambda b: (newest - dt.date.fromisoformat(b)).days > 30
    for t, a, b in s["sample"]:
        r = json.loads((DIR / "prices" / f"{t}.json").read_text()); bars = [x for x in r.get("bars", []) if x[1] and x[1] > 0]
        if len(bars) < (241 if gone(b) else 281): drop[t] = r.get("error") or "too short"; continue
        # a reused ticker can return another company's prices: the dates have to match the list the sample came from
        off = lambda x, y: abs((dt.date.fromisoformat(x) - dt.date.fromisoformat(y)).days)
        if off(bars[-1][0], b) > 10 or off(bars[0][0], max(a, FIRST)) > 10: drop[t] = "dates do not match the ticker list"; continue
        sig = tuple(tuple(x[:3]) for x in bars[:5])       # one company filed under two tickers counts once
        if sig in seen: drop[t] = "same company as another ticker drawn"; continue
        seen[sig] = t
        f, p = 1.0, [0.0] * len(bars)
        for i in range(len(bars) - 1, -1, -1):
            p[i] = bars[i][1] * f                    # everything before a split is divided by its factor
            f /= bars[i][3] or 1.0
        raw = [x[1] for x in bars]; dv = [x[1] * (x[2] or 0) for x in bars]
        ok = {bars[i][0] for i in range(239, len(bars)) if min(raw[i-239:i+1]) >= FLOOR and statistics.median(dv[i-19:i+1]) >= DOLLAR_VOL}
        tapes.append({"sym": t, "dates": [x[0] for x in bars], "p": p, "ended": gone(b), "ok": ok})
    return tapes, drop

def run(s):
    code, meta = freeze.load_frozen(); claims = stats.claimed_edges(code); tapes, drop = build(s)
    cal = sorted({d for t in tapes for d in t["dates"]}); grid = set(cal[::5])
    jobs = [{"tape": {k: t[k] for k in ("sym", "dates", "p", "ended")}, "at": [i for i, d in enumerate(t["dates"]) if d in grid and d in t["ok"]],
             "opts": {**runner.OPTS, "floor": 0}} for t in tapes]
    rows = [(r["sym"], *x) for r in runner.run(jobs) for x in r["rows"]]; dead = sum(t["ended"] for t in tapes)
    newest = dt.date.fromisoformat(s["newest"]); left_dead = sum((newest - dt.date.fromisoformat(x[2])).days > 30 for x in s["sample"] if x[0] in drop)
    why = {w: sum(v == w for v in drop.values()) for w in set(drop.values())}
    txt = [f"Panel C: {len(tapes)} of {len(s['sample'])} sampled stocks used, {dead} of them no longer trading. Left out: {len(drop)} ({left_dead} of them no longer trading) {why or ''}",
           f"engine {meta['version']} {meta['sha256'][:16]}, sample drawn {s['drawn_at']} from {s['eligible']:,} eligible tickers"]
    if len(drop) > .15 * len(s["sample"]) or left_dead > .15 * max(1, dead + left_dead):
        txt.append("INCOMPLETE: more than 15% of the sample, or of its delisted stocks, was left out, so read this as provisional.")
    res = {"used": len(tapes), "stopped": dead, "left_out": drop, "engine": meta}
    for name, keep in ((f"MAIN: to {CUT}, before TideWatch's calibration data begins", lambda d: d <= CUT), ("SIDE: since then, same years as the calibration data but other stocks", lambda d: d > CUT)):
        R = [r for r in rows if keep(r[stats.DATE])]
        if len({stats.half_year(r[stats.DATE]) for r in R}) < 4: txt.append(f"\n== {name}: too little data"); continue
        ev = stats.evaluate(R, claims); res[name[:4]] = ev
        w = ev["setups"]["wave2 long"]["D1"]
        extra = f"\n\nThe added question, wave 2 to 3 longs against the market (D1, one-sided): p = {w['p']:.3f}" if name[:4] == "MAIN" and "p" in w else ""
        txt.append(f"\n== {name}\n{len(R):,} samples from {len({r[0] for r in R})} stocks, {ev['first']} to {ev['last']}\n{study.table(ev, claims)}{extra}")
    out = "\n".join(txt); print(out); (DIR / "results.txt").write_text(out + "\n", encoding="utf-8"); (DIR / "results.json").write_text(json.dumps(res, indent=1))
    print(f"\nSaved to {DIR / 'results.txt'}")

if __name__ == "__main__":
    runner.preflight()
    s = draw()
    if "--run-only" not in sys.argv: download(s)
    missing = [x[0] for x in s["sample"] if not (DIR / "prices" / f"{x[0]}.json").exists()]
    if missing: raise SystemExit(f"{len(missing)} stocks are still to be downloaded. The test runs once, on the whole sample.")
    run(s)
