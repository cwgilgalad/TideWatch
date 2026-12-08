#!/usr/bin/env python3
"""Capture PRACTITIONER-LAYER ground truth from the original JavaScript engine.

The other two capture scripts pin the engine: pivots, stage, signal, confidence,
w5target, rules. They were captured before the practitioner layer existed and are
deliberately left alone — their passing unchanged is the proof that the preferred
count did not move when the layer was added. So the layer needs its own file.

It matters because the layer emits TRADED NUMBERS — a stop, a target, a risk/reward
ratio, Fibonacci prices, an RSI reading. Oracle-free invariants (Fuzz.cs) catch an
impossible value; only a capture catches the two apps quietly disagreeing about
which value is right.

Covers both existing corpora, so the layer is exercised on the same inputs the
engine is:
  * the 40 seeded demo symbols (window.EWT.generateDemoSeries)
  * every series already pinned in fuzz_fixtures.json, read straight out of that
    file — this script never regenerates it, so that fixture set stays byte-identical
  * a small EXTRA corpus built here, for the one branch neither of those reaches:
    a projection at or below zero. Both existing corpora floor prices at 1 and none
    of their counts projects through it, so without these the withheld-target branch
    would ship with no cross-engine coverage at all — and that branch is the reason
    the layer was revised in the first place.

Re-run only if the JS practitioner layer itself changes.
"""
import json, math, pathlib
from playwright.sync_api import sync_playwright


def launch_browser(pw):
    """Headless Edge on the Windows laptop, as always. On Linux and in CI set TIDEWATCH_BROWSER=chromium
    (and TIDEWATCH_CHROMIUM=<path> to use an installed Chromium rather than Playwright's own).
    Chromium's V8 is Edge's V8, so what the engine computes is identical either way."""
    import os
    if os.environ.get("TIDEWATCH_BROWSER", "msedge").lower() == "chromium":
        return pw.chromium.launch(headless=True, executable_path=os.environ.get("TIDEWATCH_CHROMIUM") or None)
    return pw.chromium.launch(channel="msedge", headless=True)

ROOT = pathlib.Path(__file__).resolve().parents[2]
HTML = ROOT / "tidewatch-elliott-scanner.html"
FUZZ = pathlib.Path(__file__).with_name("fuzz_fixtures.json")
OUT = pathlib.Path(__file__).with_name("practitioner_fixtures.json")

SYMBOLS = ["AAPL","AMGN","AMZN","AXP","BA","CAT","CRM","CSCO","CVX","DIS","GS","HD",
           "HON","IBM","JNJ","JPM","KO","MCD","MMM","MRK","MSFT","NKE","NVDA","PG",
           "SHW","TRV","UNH","V","VZ","WMT","GOOGL","META","TSLA","PLTR","GME","COIN",
           "SHOP","BRK.B","XOM","UBER"]

# One shared serializer for both corpora. Every optional field is normalized to null
# rather than left undefined: the JS risk read omits belowZero/projected entirely on
# its ordinary branch, and an absent key and an explicit null are not the same thing
# to a comparer.
PICK = """(a) => {
  const R = a.risk, M = a.momentum, S = a.structure, C = a.channel, A = a.altCount;
  return {
    stage: a.stage,
    risk: R ? {
      tradeUp: !!R.tradeUp, stop: R.stop, stopLabel: R.stopLabel,
      invalid: R.invalid == null ? null : R.invalid,
      invalidLabel: R.invalidLabel == null ? null : R.invalidLabel,
      target: R.target == null ? null : R.target, targetLabel: R.targetLabel,
      live: !!R.live, riskPct: R.riskPct, rewardPct: R.rewardPct,
      rr: R.rr == null ? null : R.rr,
      belowZero: !!R.belowZero,
      projected: R.projected == null ? null : R.projected,
    } : null,
    fibLevels: a.fibLevels.map(f => ({name: f.name, price: f.price, note: f.note})),
    guidelines: a.guidelines.map(g => ({name: g.name, pass: !!g.pass, note: g.note})),
    momentum: M ? {rsi3: M.rsi3, rsi5: M.rsi5, at: M.at,
                   priceExtends: !!M.priceExtends, diverging: !!M.diverging} : null,
    structure: S ? {extended: S.extended == null ? null : S.extended, truncated: !!S.truncated} : null,
    channel: C ? {i2: C.i2, p2: C.p2, slope: C.slope, off: C.off} : null,
    channelTarget: a.channelTarget == null ? null : a.channelTarget,
    alt: A ? {direction: A.direction, hardValid: !!A.hardValid, fibScore: A.fibScore,
              gap: A.gap == null ? null : A.gap,
              from: A.from == null ? null : A.from, to: A.to == null ? null : A.to} : null,
  };
}"""

JS_DEMO = """([symbols, pickSrc]) => {
  const pick = eval('(' + pickSrc + ')');
  return symbols.map(sym => {
    const s = window.EWT.generateDemoSeries(sym);
    const a = window.EWT.analyze(s, {pct: 6, depth: 2});
    return Object.assign({sym}, pick(a));
  });
}"""

JS_FUZZ = """([cases, pickSrc]) => {
  const pick = eval('(' + pickSrc + ')');
  return cases.map(c => {
    const series = c.series.map((p, i) => (c.dates ? {price: p, date: c.dates[i]} : {price: p}));
    const a = window.EWT.analyze(series, {pct: c.pct, depth: c.depth});
    return Object.assign({id: c.id, pct: c.pct, depth: c.depth}, pick(a));
  });
}"""

def stepped(pivot_prices, per_bar=0.010):
    """Draw a pivot path as fine multiplicative steps, same helper the fuzz builder uses:
    realized volatility ends up ~per_bar, so the adaptive threshold lands near the app
    default instead of clamping to its ceiling and coarsening the path away."""
    out = [round(pivot_prices[0], 4)]
    for a, b in zip(pivot_prices, pivot_prices[1:]):
        n = max(1, round(abs(math.log(b / a)) / math.log(1 + per_bar)))
        for k in range(1, n + 1):
            out.append(round(a * (b / a) ** (k / n), 4))
    return out


# Bearish 1-through-4 declines whose fifth wave projects through zero. The fifth is
# projected as a DISTANCE beyond wave 4 — max(wave 1, 0.618 x wave 3) — so a name that
# has already fallen most of the way to zero projects below it. Wave 4 stays clear of
# wave-1 territory in both, so these are legal counts, not broken ones: the count is
# right, the arithmetic is right, and there is simply no price there. Real BBAI tape
# did this first (see the note in riskRead); these pin the same shape reproducibly.
EXTRA = [
    {"id": "below_zero_target", "series": stepped([100, 70, 88, 12, 30, 26]), "pct": 6, "depth": 2},
    {"id": "below_zero_target_deep", "series": stepped([120, 80, 100, 9, 24, 20]), "pct": 6, "depth": 2},
]

if not FUZZ.exists():
    raise SystemExit(f"{FUZZ.name} not found — run make_fuzz_fixtures.py first.")
fuzz_cases = [{"id": r["id"], "series": r["series"], "pct": r["pct"], "depth": r["depth"],
               **({"dates": r["dates"]} if "dates" in r else {})}
              for r in json.loads(FUZZ.read_text(encoding="utf-8"))]

with sync_playwright() as pw:
    b = launch_browser(pw)
    page = b.new_page()
    page.goto(HTML.resolve().as_uri())
    page.wait_for_function("() => window.EWT && window.EWT.analyze")
    demo = page.evaluate(JS_DEMO, [SYMBOLS, PICK])
    fuzz = page.evaluate(JS_FUZZ, [fuzz_cases, PICK])
    extra = page.evaluate(JS_FUZZ, [EXTRA, PICK])
    b.close()

# The extra corpus is built here rather than read from a pinned file, so it carries its
# own series — otherwise the replay would have to rebuild it and the two builders could
# drift apart.
for row, case in zip(extra, EXTRA):
    row["series"] = case["series"]

OUT.write_text(json.dumps({"demo": demo, "fuzz": fuzz, "extra": extra}, indent=1, ensure_ascii=False),
               encoding="utf-8")

rows = demo + fuzz + extra
reads = sum(1 for r in rows if r["risk"])
withheld = sum(1 for r in rows if r["risk"] and r["risk"]["belowZero"])
live = sum(1 for r in rows if r["risk"] and r["risk"]["live"])
alts = sum(1 for r in rows if r["alt"])
fibs = sum(len(r["fibLevels"]) for r in rows)
print(f"wrote {len(demo)} demo + {len(fuzz)} fuzz + {len(extra)} extra practitioner fixtures -> {OUT.name}")
print(f"  risk reads: {reads} ({live} live, {withheld} target withheld) · alt counts: {alts} · fib prices: {fibs}")
