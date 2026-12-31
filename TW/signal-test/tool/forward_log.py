#!/usr/bin/env python3
"""The forward log: write down what the engine says BEFORE anyone can know the result, then score it later.

    python forward_log.py scan      # record today's read of every stock on the fixed list
    python forward_log.py score     # settle scans that are at least 40 trading days old
    python forward_log.py report    # the same comparison as the big test, on the forward record only
    python forward_log.py verify    # prove no line was changed, removed or reordered

Uses Twelve Data, the source TideWatch recommends (free: 800 requests a day, 8 a minute). Set TWELVEDATA_API_KEY
or type the key when asked. The key is sent only to api.twelvedata.com and is never written to disk.

signals.jsonl and outcomes.jsonl are append-only. Every line carries the hash of the line before it, so an edit
anywhere breaks the chain from there on. That shows tampering or damage; it can't stop someone from rewriting the
whole file, so keep the "last hash" a scan prints somewhere else if that matters.

Every stock on the list is recorded on every scan, call or no call, because the market's own rate is the bar a
signal has to beat. Stocks that fail to load are recorded too, so none can quietly go missing."""
import datetime as dt, hashlib, json, math, os, pathlib, sys, time
import freeze, http_util, runner, stats

DIR = pathlib.Path(os.environ.get("SIGNAL_LOG_DIR") or pathlib.Path(__file__).resolve().parent.parent / "forward-log")
SIG, OUT = DIR / "signals.jsonl", DIR / "outcomes.jsonl"
BASE = http_util.test_base("TWELVEDATA_BASE_FOR_TESTS", "https://api.twelvedata.com")
PACE = 0 if BASE.startswith("http://127.0.0.1") else 7.6
H, GENESIS, FORMAT = runner.OPTS["H"], "0" * 64, 1
# TideWatch's own bundled lists (Dow 30 and large caps, v1.26.2), fixed here so the list can't drift with hindsight
UNIVERSE = sorted(set("""AAPL AMGN AMZN AXP BA CAT CRM CSCO CVX DIS GS HD HON IBM JNJ JPM KO MCD MMM MRK MSFT NKE NVDA PG SHW TRV
UNH V VZ WMT GOOGL META TSLA AVGO BRK.B LLY XOM MA COST ABBV NFLX BAC ORCL AMD PEP TMO ADBE LIN ACN ABT WFC PM DHR GE TXN QCOM NOW
INTU PFE SPGI RTX UBER BKNG UNP LOW T BLK SCHW ELV SYK PLD MS C TJX MDT ADP GILD LMT MMC VRTX CB REGN PGR ETN ISRG BSX SLB MU SO
ZTS BDX CI EOG DUK AON APD ITW CL MO NSC FCX GM F PYPL SBUX PLTR GME COIN SHOP""".split()))

def now(): return dt.datetime.now(dt.timezone.utc)
def digest(rec): return hashlib.sha256(json.dumps({k: v for k, v in rec.items() if k != "hash"}, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

def read(path):
    """Read a log and check its chain. Any break stops everything."""
    recs, prev = [], GENESIS
    if path.exists():
        for i, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
            try: r = json.loads(line)
            except ValueError: raise SystemExit(f"{path.name} line {i} is damaged (cut short or edited). Nothing was written.")
            if r["prev"] != prev or r["hash"] != digest(r):
                raise SystemExit(f"{path.name} line {i} does not match the chain: it, or a line before it, was changed. Nothing was written.")
            prev = r["hash"]; recs.append(r)
    return recs, prev

def append(path, recs, prev):
    DIR.mkdir(parents=True, exist_ok=True); lines = []
    for r in recs:
        r = {**r, "prev": prev}; prev = r["hash"] = digest(r); lines.append(json.dumps(r, sort_keys=True) + "\n")
    with open(path, "a", encoding="utf-8", newline="\n") as f:
        f.write("".join(lines)); f.flush(); os.fsync(f.fileno())
    return prev

def closed(day, at):
    """A US session is over, everywhere and in either clock season, by 22:30 UTC."""
    return at >= dt.datetime.fromisoformat(day + "T22:30:00+00:00")

def fetch(sym, key, start=None):
    q = f"/time_series?symbol={sym}&interval=1day&order=ASC&" + (f"start_date={start}&outputsize=5000" if start else "outputsize=300")
    code, body = http_util.get(BASE + q, {"Authorization": f"apikey {key}"}, wait=61)
    try: j = json.loads(body)
    except ValueError: return None, f"HTTP {code}, not JSON"
    if j.get("code") == 401 or code == 401: raise SystemExit("Twelve Data refused the key. Nothing was written.")
    if j.get("code") == 429: raise SystemExit("Twelve Data's daily limit is used up. Nothing was written; run this again tomorrow.")
    if "values" not in j: return None, str(j.get("message", f"HTTP {code}"))[:120]
    at, seen = now(), {}
    for v in j["values"]:
        d, p = v["datetime"][:10], float(v["close"])
        if closed(d, at) and math.isfinite(p) and p > 0: seen[d] = p
    return sorted(seen.items()), None

def fetch_all(syms, key, start=None):
    got, bad = {}, {}
    for i, s in enumerate(syms):
        if i and PACE: time.sleep(PACE)
        bars, why = fetch(s, key, start.get(s) if start else None)
        if bars: got[s] = bars
        else: bad[s] = why or "no finished bars"
        print(f"\r{i+1}/{len(syms)} {s:<6}", end="", flush=True)
    print()
    return got, bad

def scan():
    old, prev = read(SIG); code, meta = freeze.load_frozen(); runner.preflight()
    last = max((r["date"] for r in old), default="")
    if last and (now().date() - dt.date.fromisoformat(last)).days < 6:
        raise SystemExit(f"The last scan covers {last}. Scans are weekly, so there is nothing to do yet.")
    got, bad = fetch_all(UNIVERSE, http_util.get_key("TWELVEDATA_API_KEY", "Twelve Data"))
    if len(got) < 0.8 * len(UNIVERSE): raise SystemExit(f"Only {len(got)} of {len(UNIVERSE)} stocks loaded, so nothing was written. First problem: {next(iter(bad.items()), '')}")
    days = [b[-1][0] for b in got.values()]; day = max(set(days), key=days.count)
    if day <= last: raise SystemExit("No new session since the last scan.")
    if (now().date() - dt.date.fromisoformat(day)).days > 5: raise SystemExit(f"The newest prices are from {day}, too old to call this a forward record. Nothing was written.")
    jobs = [{"tape": {"sym": s, "dates": [d for d, _ in b], "p": [p for _, p in b]}, "live": True, "opts": runner.OPTS}
            for s, b in got.items() if b[-1][0] == day and len(b) >= runner.OPTS["win"]]
    reads = {r["sym"]: r["live"] for r in runner.run(jobs)}; stamp = now().isoformat(timespec="seconds"); recs = []
    for s in UNIVERSE:
        r = {"format": FORMAT, "logged_at": stamp, "date": day, "symbol": s, "engine": meta["version"], "engine_sha256": meta["sha256"], "source": "twelvedata"}
        L = reads.get(s)
        if not L: r["skipped"] = bad.get(s) or f"last bar {got[s][-1][0]}, {len(got[s])} bars"
        else:
            r.update(setup=L["setup"] or None, direction=("long" if L["setup"].endswith("long") else "short") if L["setup"] else None,
                     entry=L["price"], barrier_up=L["price"] * math.exp(L["b"]), barrier_down=L["price"] * math.exp(-L["b"]), b=L["b"],
                     horizon=H, stage=L["stage"], tentative=L["tentative"], swing=L["swing"])
        recs.append(r)
    head = append(SIG, recs, prev); calls = [r for r in recs if r.get("setup")]
    print(f"Recorded {day}: {len(reads)} stocks, {len(calls)} with a call, {len(recs)-len(reads)} skipped.")
    for r in calls: print(f"  {r['symbol']:<6}{r['setup']:<18}{r['entry']:>10.2f}   up {r['barrier_up']:.2f}, down {r['barrier_down']:.2f}")
    print("last hash", head)

def barrier(p, b):
    """engine_core.js `barrier`, from bar 0 of p."""
    end = min(H, len(p) - 1)
    for j in range(1, end + 1):
        x = p[j] / p[0]
        if x >= math.exp(b): return 1, 0, j, x
        if x <= math.exp(-b): return 0, 1, j, x
    x = p[end] / p[0]
    return int(x > 1), int(x < 1), end, x

def score():
    sig, _ = read(SIG); out, prev = read(OUT); done = {(r["date"], r["symbol"]) for r in out}
    # 40 sessions take at least 56 calendar days; a scan is settled whole, never just its quick winners
    old = {r["date"] for r in sig if (now().date() - dt.date.fromisoformat(r["date"])).days >= 60}
    todo = [r for r in sig if r["date"] in old and "skipped" not in r and (r["date"], r["symbol"]) not in done]
    if not todo: print("Nothing is old enough to settle yet."); return
    start = {}
    for r in todo: start[r["symbol"]] = min(start.get(r["symbol"], "9999"), r["date"])
    got, bad = fetch_all(sorted(start), http_util.get_key("TWELVEDATA_API_KEY", "Twelve Data"), start)
    if len(got) < 0.8 * len(start): raise SystemExit(f"Only {len(got)} of {len(start)} stocks loaded, so nothing was written.")
    latest = max(b[-1][0] for b in got.values()); recs, wait, retry = [], set(), 0
    for r in todo:
        s, d = r["symbol"], r["date"]; base = {"format": FORMAT, "scored_at": now().isoformat(timespec="seconds"), "date": d, "symbol": s, "signal_hash": r["hash"]}
        b = got.get(s, []); i = next((k for k, (x, _) in enumerate(b) if x == d), None)
        if i is None and (now().date() - dt.date.fromisoformat(d)).days < 120: retry += 1; continue    # may be a passing fault
        if i is None: recs.append({**base, "result": "missing", "why": bad.get(s, "the entry day is not in the data any more")}); continue
        p = [x for _, x in b[i:]]
        stopped = (dt.date.fromisoformat(latest) - dt.date.fromisoformat(b[-1][0])).days > 10
        if len(p) <= H and not stopped: wait.add(d); continue
        if len(p) < 2: recs.append({**base, "result": "missing", "why": "no price after the entry day"}); continue
        up, dn, n, x = barrier(p, r["b"])           # ratios within one fetch, so a later split can't distort them
        recs.append({**base, "result": "settled", "up": up, "down": dn, "bars": n, "ratio": x, "stopped_trading": stopped and len(p) <= H,
                     "entry_as_adjusted_now": p[0], "entry_moved": abs(p[0] / r["entry"] - 1) > .02})
    recs = [r for r in recs if r["date"] not in wait]
    if recs: append(OUT, recs, prev)
    miss = sum(r["result"] == "missing" for r in recs)
    print(f"Settled {len(recs)-miss} records, {miss} could not be settled and are logged as missing." + (f" {len(wait)} scan days still need more sessions." if wait else "")
          + (f" {retry} did not load and will be tried again next time." if retry else ""))

def rows():
    sig = {(r["date"], r["symbol"]): r for r in read(SIG)[0] if "skipped" not in r}; R = []
    for o in read(OUT)[0]:
        s = sig[o["date"], o["symbol"]]
        if o["signal_hash"] != s["hash"]: raise SystemExit("an outcome points at a different signal")
        if o["result"] == "settled":
            R.append((s["symbol"], s["date"], s["setup"] or "", s["b"], o["up"], o["down"], o["bars"], o["ratio"], o["up"], o["down"], o["ratio"], s["swing"]))
    return R

def report():
    import study
    R = rows(); out = read(OUT)[0]
    if len({stats.half_year(r[1]) for r in R}) < 4:
        print(f"{len(R):,} settled samples over {len({r[1] for r in R})} scans. That is too little to compare: a fair range needs at least four half-years."); return
    claims = stats.claimed_edges(freeze.load_frozen()[0])
    print(f"{len(R):,} settled, {sum(o['result']=='missing' for o in out)} missing, {sum(bool(o.get('entry_moved')) for o in out)} whose entry price was restated since (a split, or a reused ticker: look at them)\n" + study.table(stats.evaluate(R, claims, check=False), claims))

def verify():
    for p in (SIG, OUT):
        r, h = read(p); print(f"{p.name}: {len(r):,} lines, chain intact, last hash {h}")
    print("Engine: matches its frozen hash", freeze.load_frozen()[1]["sha256"][:16])

if __name__ == "__main__":
    cmds = {"scan": scan, "score": score, "report": report, "verify": verify}
    if len(sys.argv) != 2 or sys.argv[1] not in cmds: raise SystemExit(__doc__)
    cmds[sys.argv[1]]()
