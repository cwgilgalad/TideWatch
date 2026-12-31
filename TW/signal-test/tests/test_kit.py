#!/usr/bin/env python3
"""Offline tests of the two tools that need a key, against a pretend provider on this computer. Needs Node or Edge.
    python tests/test_kit.py"""
import csv, datetime as dt, io, json, math, os, pathlib, random, sys, tempfile, threading, zipfile
from contextlib import redirect_stdout
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
ROOT = pathlib.Path(__file__).resolve().parent.parent; sys.path.insert(0, str(ROOT / "tool")); sys.dont_write_bytecode = True
TMP = pathlib.Path(tempfile.mkdtemp()); KEY = "test-key-123"; fails = []; asked = []
def check(name, ok): print(("ok    " if ok else "FAIL  ") + name); ok or fails.append(name)

rnd = random.Random(5)
def bdays(a, n):
    out, d = [], dt.date.fromisoformat(a)
    while len(out) < n:
        if d.weekday() < 5: out.append(d.isoformat())
        d += dt.timedelta(1)
    return out
def walk(n, v=.02, p=50.0):
    out = []
    for _ in range(n): p *= math.exp(v * rnd.gauss(.02, 1)); out.append(round(p, 4))
    return out
# --- the pretend Tiingo
D = bdays("2010-01-01", 3500); T = {}
def tk(name, a, b, split=None, ex="NYSE", listed=None):
    c = walk(b - a); f = [1.0] * (b - a)
    if split: k, r = split; c = [x * r if i < k else x for i, x in enumerate(c)]; f[k] = r      # raw prices before the split are r times higher
    T[name] = dict(bars=[[D[a + i], c[i], 1e6, f[i]] for i in range(b - a)], ex=ex, listed=listed or (D[a], D[b - 1]))
for i in range(24): tk(f"L{chr(65+i)}", 0, 3500)
tk("SPLT", 0, 3500, (2000, 4.0)); tk("DEAD", 0, 1500); tk("GONEQ", 200, 1900, ex="PINK"); tk("REUSE", 0, 3500, listed=("2010-01-01", "2014-01-01"))
T["MISS"] = dict(bars=None, ex="NYSE", listed=("2010-01-01", D[-1])); tk("AAPL", 0, 3500); tk("ABCDW", 0, 3500); tk("OTCX", 0, 3500, ex="PINK")
limited = {"n": 0}
# --- the pretend Twelve Data
import http_util
class Hd(BaseHTTPRequestHandler):
    def log_message(self, *a): pass
    def out(self, code, body): self.send_response(code); self.end_headers(); self.wfile.write(body)
    def do_GET(self):
        asked.append((self.path, self.headers.get("Authorization")))
        if self.path.endswith("supported_tickers.zip"):
            s = io.StringIO(); w = csv.writer(s); w.writerow("ticker exchange assetType priceCurrency startDate endDate".split())
            for t, v in T.items(): w.writerow([t, v["ex"], "Stock", "USD", *v["listed"]])
            b = io.BytesIO(); z = zipfile.ZipFile(b, "w"); z.writestr("supported_tickers.csv", s.getvalue()); z.close(); return self.out(200, b.getvalue())
        if self.path.startswith("/tiingo/daily/"):
            if self.headers.get("Authorization") != f"Token {KEY}": return self.out(401, b"{}")
            limited["n"] += 1
            if limited["n"] == 5: return self.out(429, b"slow down")
            b = T[self.path.split("/")[3]]["bars"]
            return self.out(404, b"{}") if b is None else self.out(200, json.dumps([dict(date=x[0] + "T00:00:00.000Z", close=x[1], volume=x[2], splitFactor=x[3]) for x in b]).encode())
        if self.path.startswith("/time_series"):
            from urllib.parse import parse_qs, urlparse
            q = {k: v[0] for k, v in parse_qs(urlparse(self.path).query).items()}; s = TD.get(q["symbol"])
            if not s: return self.out(200, json.dumps(dict(code=404, status="error", message="symbol not found")).encode())
            v = [x for x in s if x[0] <= CLOCK["day"]]; v = [x for x in v if x[0] >= q["start_date"]] if "start_date" in q else v[-int(q["outputsize"]):]
            return self.out(200, json.dumps(dict(status="ok", values=[dict(datetime=d, close=str(p)) for d, p in v])).encode())
srv = ThreadingHTTPServer(("127.0.0.1", 0), Hd); threading.Thread(target=srv.serve_forever, daemon=True).start(); U = f"http://127.0.0.1:{srv.server_port}"
os.environ.update(TIINGO_BASE_FOR_TESTS=U, TWELVEDATA_BASE_FOR_TESTS=U, TIINGO_API_KEY=KEY, TWELVEDATA_API_KEY=KEY, PANEL_C_DIR=str(TMP / "c"), SIGNAL_LOG_DIR=str(TMP / "log"), PANEL_C_N="450")
http_util.time.sleep = lambda s: None; http_util.get.__defaults__ = (6, 600, lambda s: None)
import tiingo_study as C, forward_log as F, runner, engine_core_check as X

buf = io.StringIO()
with redirect_stdout(buf): s = C.draw(); C.download(s)
names = {x[0] for x in s["sample"]}
check("sample keeps dead and bankrupt tickers, drops calibration, warrants and plain OTC", {"DEAD", "GONEQ", "SPLT"} <= names and not names & {"AAPL", "ABCDW", "OTCX"})
tapes, drop = C.build(s); by = {t["sym"]: t for t in tapes}
check("missing and reused tickers are counted, not used", drop == {"MISS": "not found", "REUSE": "dates do not match the ticker list"})
p = by["SPLT"]["p"]; check("a 4-for-1 split leaves no jump, and no other price moves", abs(p[2000] / p[1999] - 1) < .15 and p[-1] == T["SPLT"]["bars"][-1][1])
late = {**s, "sample": [["LA", *next(x for x in s["sample"] if x[0] == "LA")[1:]]]}; f0 = TMP / "c/prices/LA.json"; f0.unlink(); extra = [["2099-01-01", 1.0, 1e6, 1.0]]; T["LA"]["bars"] += extra
with redirect_stdout(buf): C.download(late)
T["LA"]["bars"].pop(); check("a stock downloaded weeks after the draw is cut at the draw date", C.build(late)[0][0]["dates"][-1] == s["newest"] and "endDate=" + s["newest"] in asked[-1][0])
check("stopped stocks are marked", {t["sym"] for t in tapes if t["ended"]} == {"DEAD", "GONEQ"})
n = len(asked)
with redirect_stdout(buf): C.download(s); C.run(s)
check("a restart downloads nothing twice", len(asked) == n); check("the panel runs to a written result", "== MAIN" in (TMP / "c" / "results.txt").read_text())
check("the key is nowhere on disk", not any(KEY in f.read_text(errors="ignore") for f in TMP.rglob("*") if f.is_file()))
class Rd(Hd):
    def do_GET(self): self.send_response(302); self.send_header("Location", U + "/leak"); self.end_headers()
r2 = ThreadingHTTPServer(("127.0.0.1", 0), Rd); threading.Thread(target=r2.serve_forever, daemon=True).start()
Hd_get = Hd.do_GET; Hd.do_GET = lambda self: (asked.append((self.path, self.headers.get("Authorization"))), self.out(200, b"x")) if self.path == "/leak" else Hd_get(self)
http_util.get(f"http://127.0.0.1:{r2.server_port}/a", {"Authorization": "Token " + KEY}); check("a redirect does not carry the key along", asked[-1] == ("/leak", None))
check("a provider address off this computer is refused", X.refuses(http_util))

# --- forward log, with a clock we move by hand
days = bdays("2026-01-01", 700); TD = {u: list(zip(days, walk(700))) for u in F.UNIVERSE}; CLOCK = {}
bad = F.UNIVERSE[3]; TD.pop(bad)
def at(i, h=23): CLOCK["day"] = days[i]; t = dt.datetime.fromisoformat(days[i] + f"T{h:02d}:00:00+00:00"); F.now = lambda: t
def go(f):
    b = io.StringIO()
    try:
        with redirect_stdout(b): f()
        return b.getvalue()
    except SystemExit as e: return "EXIT " + str(e)
at(300); r = go(F.scan); L, _ = F.read(F.SIG)
check("a scan records every stock, including the one that failed", len(L) == len(F.UNIVERSE) and next(x for x in L if x["symbol"] == bad).get("skipped"))
check("a record carries setup, direction, entry, barriers and engine hash", all(k in L[0] for k in "date symbol setup direction entry barrier_up barrier_down engine engine_sha256 logged_at".split()))
code, meta = __import__("freeze").load_frozen(); s0 = L[0]["symbol"]; b = [x for x in TD[s0] if x[0] <= days[300]]
ref = runner.run([{"tape": {"sym": s0, "dates": [x[0] for x in TD[s0]], "p": [x[1] for x in TD[s0]], "ended": False}, "at": [300], "opts": {**runner.OPTS, "floor": 0}}])[0]["rows"][0]
check("the log and the big test read the same bar the same way", (L[0]["setup"] or "") == ref[1] and abs(L[0]["b"] - ref[2]) < 1e-12)
check("a second scan in the same week is refused", go(F.scan).startswith("EXIT"))
at(305, 15); go(F.scan); L, _ = F.read(F.SIG); check("an unfinished session is not used", max(x["date"] for x in L) == days[304])
for i in range(310, 340, 5): at(i); go(F.scan)
at(335); check("nothing is scored early", "Nothing is old enough" in go(F.score))
at(344); go(F.score); check("a scan is scored only when all of it has 40 sessions", {o["date"] for o in F.read(F.OUT)[0]} == {days[300]})
dead = F.UNIVERSE[7]; TD[dead] = TD[dead][:320]; sp = F.UNIVERSE[9]; TD[sp] = [(d, x / 2) for d, x in TD[sp]]       # a delisting, and a split restating history
at(400); go(F.score); O, _ = F.read(F.OUT); S = {(x["date"], x["symbol"]): x for x in F.read(F.SIG)[0]}
check("a delisted stock is settled at its last price and marked", any(o["symbol"] == dead and o.get("stopped_trading") for o in O))
R = {(x[1], x[0]): x for x in F.rows()}; ok = True
for sym in F.UNIVERSE[10:25]:
    pr = [x[1] for x in TD[sym]]
    for i in (300, 310, 330):
        ref = runner.run([{"tape": {"sym": sym, "dates": days, "p": pr, "ended": False}, "at": [i], "opts": {**runner.OPTS, "floor": 0}}])[0]["rows"][0]
        x = R[days[i], sym]; ok &= tuple(ref[3:6]) == x[4:7] and abs(ref[6] - x[7]) < 1e-9
check("outcomes equal the big test's barrier test", ok)
i = days.index(next(o["date"] for o in O if o["symbol"] == sp and o["date"] > days[300])); ref = runner.run([{"tape": {"sym": sp, "dates": days, "p": [x[1] for x in TD[sp]], "ended": False}, "at": [i], "opts": {**runner.OPTS, "floor": 0}}])[0]["rows"][0]
check("a later split does not change an outcome", tuple(ref[3:6]) == R[days[i], sp][4:7])
check("the report says when there is too little to judge", "too little to compare" in go(F.report)); check("verify passes on an untouched log", "chain intact" in go(F.verify))
t = F.SIG.read_text().splitlines(); t[5] = t[5].replace('"horizon": 40', '"horizon": 41'); F.SIG.write_text("\n".join(t) + "\n")
check("one changed character is caught, and scanning stops", go(F.verify).startswith("EXIT signals.jsonl line 6") and go(F.scan).startswith("EXIT"))
print(f"\n{len(fails)} failed" if fails else "\nall passed"); sys.exit(bool(fails))
