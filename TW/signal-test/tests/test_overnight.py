#!/usr/bin/env python3
"""The whole overnight run against a pretend Tiingo, and hand checks of the numbers.   python tests/test_overnight.py"""
import csv, datetime as dt, io, json, math, os, pathlib, random, subprocess, sys, tempfile, threading, zipfile
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
ROOT = pathlib.Path(__file__).resolve().parent.parent; sys.path.insert(0, str(ROOT / "tool")); sys.dont_write_bytecode = True
TMP = pathlib.Path(tempfile.mkdtemp()); KEY = "test-key-123"; r = random.Random(3); fails = []
def check(n, ok): print(("ok    " if ok else "FAIL  ") + n); ok or fails.append(n)
D, d = [], dt.date(2010, 1, 1)
while len(D) < 3500:
    if d.weekday() < 5: D.append(d.isoformat())
    d += dt.timedelta(1)
T = {}
for i in range(40):
    p, c = 50.0, []; n = 1700 if i % 8 == 7 else 3500
    for _ in range(n): p *= math.exp(.02 * r.gauss(.02, 1)); c.append(round(p, 4))
    T["A" + chr(65 + i // 26) + chr(65 + i % 26)] = c
class Hd(BaseHTTPRequestHandler):
    def log_message(self, *a): pass
    def do_GET(self):
        if self.path.endswith(".zip"):
            s = io.StringIO(); w = csv.writer(s); w.writerow("ticker exchange assetType priceCurrency startDate endDate".split())
            for t, c in T.items(): w.writerow([t, "NYSE", "Stock", "USD", D[0], D[len(c) - 1]])
            b = io.BytesIO(); z = zipfile.ZipFile(b, "w"); z.writestr("x.csv", s.getvalue()); z.close(); body = b.getvalue()
        else: body = json.dumps([dict(date=D[i] + "T", close=x, volume=1e6, splitFactor=1) for i, x in enumerate(T[self.path.split("/")[3]])]).encode()
        self.send_response(200); self.end_headers(); self.wfile.write(body)
srv = ThreadingHTTPServer(("127.0.0.1", 0), Hd); threading.Thread(target=srv.serve_forever, daemon=True).start()
env = {**os.environ, "TIINGO_BASE_FOR_TESTS": f"http://127.0.0.1:{srv.server_port}", "TIINGO_API_KEY": KEY, "PANEL_C_DIR": str(TMP / "c"), "PANEL_C_N": "450"}
os.environ.update(env); q = subprocess.run([sys.executable, str(ROOT / "tool" / "overnight.py")], env=env, capture_output=True, text=True)
check("the overnight run ends cleanly", q.returncode == 0) or print(q.stderr[-1500:])
a, b = (TMP / "c" / "results.txt").read_text(), (TMP / "c" / "results-ideas.txt").read_text()
check("both reports are written", "== MAIN" in a and "== MAIN" in b and "W8" in b and "P1" in b); check("the key is nowhere on disk or screen", KEY not in q.stdout and not any(KEY in f.read_text(errors="ignore") for f in TMP.rglob("*") if f.is_file()))
import ideas, tiingo_study as C
s = json.loads((TMP / "c" / "sample.json").read_text()); tapes, _ = C.build(s); rows, _ = ideas.build(tapes, "c", floor=0); by = {t["sym"]: t for t in tapes}
day = rows[len(rows) // 2][ideas.DATE]; X = [x for x in rows if x[ideas.DATE] == day]; at = {x[0]: by[x[0]]["dates"].index(day) for x in X}
mom = {k: by[k]["p"][i-21] / by[k]["p"][i-252] for k, i in at.items()}; top = set(sorted(mom, key=mom.get)[-(len(mom) // 5):])
check("momentum picks the top fifth by hand", top == {x[0] for x in X if x[ideas.MOM5] == 4})
check("returns and trend match by hand", all(abs(x[ideas.R40] - (by[x[0]]["p"][min(at[x[0]] + 40, len(by[x[0]]["p"]) - 1)] / by[x[0]]["p"][at[x[0]]] - 1)) < 1e-12 and x[ideas.TREND] == (by[x[0]]["p"][at[x[0]]] > sum(by[x[0]]["p"][at[x[0]]-199:at[x[0]]+1]) / 200) for x in X))
dead = [x for x in rows if by[x[0]]["ended"] and by[x[0]]["dates"].index(x[ideas.DATE]) + 40 > len(by[x[0]]["p"]) - 1]
check("a stock that stops trading is settled at its last price, not dropped", bool(dead) and all(abs((1 + x[ideas.R40]) * by[x[0]]["p"][by[x[0]]["dates"].index(x[ideas.DATE])] - by[x[0]]["p"][-1]) < 1e-9 for x in dead))
print(f"\n{len(fails)} failed" if fails else "\nall passed"); sys.exit(bool(fails))
