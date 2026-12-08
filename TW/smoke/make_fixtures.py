#!/usr/bin/env python3
"""Capture ground-truth fixtures from the ORIGINAL JavaScript engine.

Loads tidewatch-elliott-scanner.html headless (Edge) and runs
window.EWT.generateDemoSeries + analyze for a list of symbols; writes
fixtures.json that the C# smoke suite replays against the ported engine.
Re-run only if the JS engine itself changes.
"""
import json, pathlib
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
OUT = pathlib.Path(__file__).with_name("fixtures.json")

SYMBOLS = ["AAPL","AMGN","AMZN","AXP","BA","CAT","CRM","CSCO","CVX","DIS","GS","HD",
           "HON","IBM","JNJ","JPM","KO","MCD","MMM","MRK","MSFT","NKE","NVDA","PG",
           "SHW","TRV","UNH","V","VZ","WMT","GOOGL","META","TSLA","PLTR","GME","COIN",
           "SHOP","BRK.B","XOM","UBER"]

JS = """(symbols) => symbols.map(sym => {
  const s = window.EWT.generateDemoSeries(sym);
  const a = window.EWT.analyze(s, {pct: 6, depth: 2});
  return {
    sym,
    seriesLen: s.length,
    priceFirst: s[0].price, priceLast: s[s.length-1].price,
    priceMid: s[Math.floor(s.length/2)].price,
    pivots: a.pivots.map(p => ({i: p.i, price: p.price, type: p.type, prov: !!p.provisional})),
    stage: a.stage, signal: a.signal, strength: a.strength,
    evidenceSetup: a.evidence ? a.evidence.setup : null,
    confidence: a.confidence, wavePosition: a.wavePosition, tentative: !!a.tentative,
    subwaveGroups: a.subwaves.length,
    w5target: a.w5target == null ? null : a.w5target,
    rules: a.rules.map(r => ({name: r.name, pass: r.pass})),
  };
})"""

with sync_playwright() as pw:
    b = launch_browser(pw)
    page = b.new_page()
    page.goto(HTML.resolve().as_uri())
    page.wait_for_function("() => window.EWT && window.EWT.analyze")
    rows = page.evaluate(JS, SYMBOLS)
    b.close()

OUT.write_text(json.dumps(rows, indent=1, ensure_ascii=False), encoding="utf-8")
stages = {}
for r in rows: stages[r["stage"]] = stages.get(r["stage"], 0) + 1
print(f"wrote {len(rows)} fixtures -> {OUT.name}; stages: {stages}")
