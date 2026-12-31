"""Feed tapes to the frozen engine. Uses Node if it is installed, otherwise Edge/Chromium through
Playwright, which the TideWatch repo's own studies already use."""
import json, os, pathlib, shutil, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
import freeze

HERE = pathlib.Path(__file__).resolve().parent
OPTS = {"win": 240, "H": 40, "pct": 6, "floor": 2.0}

def _node(jobs, engine_path):
    node = shutil.which("node")
    p = subprocess.run([node, str(HERE / "node_worker.js"), str(engine_path)], input="".join(json.dumps(j) + "\n" for j in jobs),
                       capture_output=True, text=True, encoding="utf-8")
    if p.returncode:
        raise RuntimeError(p.stderr[-2000:])
    return [json.loads(l) for l in p.stdout.splitlines()]

def _browser(jobs, code):
    from playwright.sync_api import sync_playwright
    core = (HERE / "engine_core.js").read_text(encoding="utf-8")
    with sync_playwright() as pw:
        if os.environ.get("TIDEWATCH_BROWSER", "msedge") == "chromium":
            b = pw.chromium.launch(executable_path=os.environ.get("TIDEWATCH_CHROMIUM") or None)
        else:
            b = pw.chromium.launch(channel="msedge")
        page = b.new_page()
        page.add_script_tag(content=core)
        page.evaluate("code => { window.__E = loadEngine(code); }", code)
        out = []
        for j in jobs:
            out.append(page.evaluate("j => j.live ? {sym: j.tape.sym, live: liveRead(window.__E, j.tape, j.opts)}"
                                     " : {sym: j.tape.sym, rows: sampleTape(window.__E, j.tape, j.at, j.opts)}", j))
        b.close()
    return out

def run(jobs, workers=None):
    """jobs: list of {tape, at?, live?, opts}. Returns results in the same order."""
    code, meta = freeze.load_frozen()
    if not jobs:
        return []
    if shutil.which("node") and os.environ.get("TIDEWATCH_RUNNER") != "browser":
        w = workers or max(1, min(os.cpu_count() or 1, 8))
        chunks = [jobs[i::w] for i in range(w)]
        with ThreadPoolExecutor(w) as ex:
            res = list(ex.map(lambda c: _node(c, freeze.ENGINE_DIR / meta["file"]) if c else [], chunks))
        out = [None] * len(jobs)
        for i, r in enumerate(res):
            out[i::w] = r
        return out
    return _browser(jobs, code)

def sample(tapes, step=5, opts=None, calendar=None, workers=None):
    """tapes: list of {sym, dates, p, ended}. Samples every `step`-th day of the shared calendar."""
    cal = calendar or sorted({d for t in tapes for d in t["dates"]})
    grid = set(cal[::step])
    o = {**OPTS, **(opts or {})}
    jobs = [{"tape": t, "at": [i for i, d in enumerate(t["dates"]) if d in grid], "opts": o} for t in tapes]
    rows = []
    for r in run(jobs, workers):
        rows.extend((r["sym"], *x) for x in r["rows"])
    return rows

def preflight():
    """Before a long download: does the engine run on this computer, and does it give the known answers?"""
    import datetime as dt, math
    d = [(dt.date(2010, 1, 1) + dt.timedelta(days=i)).isoformat() for i in range(700)]
    p = [round(100 * math.exp(.25 * math.sin(i / 37) + .12 * math.sin(i / 11 + 1) + .05 * math.sin(i / 3.1)), 4) for i in range(700)]
    try:
        r = run([{"tape": {"sym": "TEST", "dates": d, "p": p, "ended": False}, "at": list(range(239, 660, 20)), "opts": {**OPTS, "floor": 0}}])[0]["rows"]
    except Exception as e:
        raise SystemExit("The engine can't run here yet. Install Node (nodejs.org), or run: pip install playwright\n"
                         f"Then try again. Nothing was downloaded. Details: {str(e)[:300]}")
    got = [[x[1], round(x[2], 6), x[3], x[5]] for x in r]
    if got != json.loads((HERE / "preflight.json").read_text()):
        raise SystemExit("The engine ran but gave different answers from the reference. Nothing was downloaded.")
